using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace ProjectVI;

public partial class MainWindow : Window
{
    private const string Host = "projectvi.local";
    private const string Home = "https://" + Host + "/index.html";
    private readonly LauncherStore _store;
    private readonly LauncherSettings _settings;
    private readonly GameLaunch _runtime;
    private CoreWebView2? _web;
    private bool _running;
    private int _musicRevision, _backgroundRevision;
    private FileSystemWatcher? _musicWatcher;
    private DispatcherTimer? _musicDebounce;
    private bool _closed;

    internal MainWindow(LauncherStore store)
    {
        _store = store;
        _settings = store.Read();
        _runtime = new GameLaunch(store);
        InitializeComponent();
        Browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 12, 8, 22);
        Loaded += Initialize;
        Activated += (_, _) => { if (_web != null) DiscoverMusic(); };
        StateChanged += (_, _) => Post(new { type = "window", minimized = WindowState == WindowState.Minimized });
        SourceInitialized += (_, _) =>
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(RespectTaskbar);
    }

    private async void Initialize(object sender, RoutedEventArgs e)
    {
        Loaded -= Initialize;
        try
        {
            WatchLocalMusic();
            DiscoverMusic();
            var directory = await Task.Run(() => WebFiles.Install(_store.DirectoryPath, _settings.ClassicMedia));
            var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(_store.DirectoryPath, "webview"), options);
            await Browser.EnsureCoreWebView2Async(env);
            if (_closed) return;
            _web = Browser.CoreWebView2;
            _web.Settings.AreHostObjectsAllowed = false;
            _web.Settings.AreDefaultContextMenusEnabled = false;
            _web.Settings.AreDevToolsEnabled = false;
            _web.Settings.IsStatusBarEnabled = false;
            _web.Settings.IsZoomControlEnabled = false;
            _web.Settings.IsNonClientRegionSupportEnabled = true;
            _web.IsDocumentPlayingAudioChanged += (_, _) =>
            {
                _store.Log("browser_audio_output active=" + _web.IsDocumentPlayingAudio);
            };
            _web.SetVirtualHostNameToFolderMapping(Host, directory, CoreWebView2HostResourceAccessKind.DenyCors);
            _web.AddWebResourceRequestedFilter(Home.Replace("index.html", "media/*"), CoreWebView2WebResourceContext.All);
            _web.WebResourceRequested += (_, request) => RedirectPublicMedia(directory, env, request);
            _web.WebMessageReceived += MessageReceived;
            _web.NavigationStarting += (_, nav) => { if (nav.Uri != Home && nav.Uri != "about:blank") nav.Cancel = true; };
            _web.NewWindowRequested += (_, popup) =>
            {
                popup.Handled = true;
                if (popup.IsUserInitiated && Uri.TryCreate(popup.Uri, UriKind.Absolute, out var link) && link.Scheme == "https" &&
                    (link.Host == "bandcamp.com" || link.Host.EndsWith(".bandcamp.com", StringComparison.OrdinalIgnoreCase)))
                    OpenExternal(link.AbsoluteUri);
            };
            _web.PermissionRequested += (_, request) => request.State = CoreWebView2PermissionState.Deny;
            _web.Navigate(Home);
            _store.Log($"launcher_started version={typeof(MainWindow).Assembly.GetName().Version} runtime={env.BrowserVersionString}");
        }
        catch (Exception ex)
        {
            _store.Log("webview_error " + ex);
            Browser.Visibility = Visibility.Collapsed;
            StartupStatus.Text = T("Не удалось открыть интерфейс Project IV.", "The Project IV interface could not start.") + "\n" + ex.Message;
        }
    }

    private async void MessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (e.Source != Home) return;
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var message = doc.RootElement;
            string type = Text(message, "type");
            switch (type)
            {
                case "ready": SendState(); break;
                case "localMedia": ShareSelectedFile(Text(message, "kind"), message.GetProperty("request").GetInt32()); break;
                case "pickWork": PickFolder(); break;
                case "classicMedia": PickClassicMedia(); break;
                case "installDlss": await StartRuntime(fetchDlss: true); break;
                case "gameSettings": SetGameSettings(message); break;
                case "uiLanguage": _settings.UiLanguage = Text(message, "value") == "ru" ? "ru" : "en"; SaveAndSend(); break;
                case "bindings": _runtime.PrepareBindings(); OpenExternal(_runtime.BindingsPath); break;
                case "projectLink":
                    var link = Text(message, "site") switch
                    {
                        "donationalerts" => "https://www.donationalerts.com/r/genrythefoxmax",
                        "donatepay" => "https://donatepay.ru/don/1411886",
                        "patreon" => "https://www.patreon.com/GenryTheFox",
                        "wiki" => "https://github.com/GenryTheFox0/Project-IV/wiki",
                        _ => ""
                    };
                    if (link.Length != 0) OpenExternal(link);
                    break;
                case "pickMusic": PickFile("music"); break;
                case "pickSong": PickFile("song"); break;
                case "dropMusic":
                    if (e.AdditionalObjects?.OfType<CoreWebView2File>().FirstOrDefault() is { } dropped)
                        SetLocalMusic(dropped.Path, LocalMusic.IsSingle(dropped.Path));
                    else PickFile("song");
                    break;
                case "musicFolder":
                    Directory.CreateDirectory(LocalMusic.SidecarDirectory);
                    OpenExternal(LocalMusic.SidecarDirectory); break;
                case "pickBackground": PickFile("background"); break;
                case "resetBackground": _settings.BackgroundFile = ""; SaveAndSend(); break;
                case "preferences": SetPreferences(message); break;
                case "play": await StartRuntime(); break;
                case "openFolder":
                    if (GameLaunch.HasBuild(_settings.GameDirectory)) OpenExternal(_settings.GameDirectory);
                    else Notify("Укажи рабочую папку сборки."); break;
                case "log": Directory.CreateDirectory(_store.DirectoryPath); OpenExternal(_store.DirectoryPath); break;
                case "official":
                    OpenExternal(Text(message, "site") switch
                    {
                        "music" => "https://justice.church/pages/gtavi",
                        "bandcamp" => "https://etjusticepourtous.bandcamp.com/album/flower-in-a-hurricane-feat-tame-impala-sza-king-gizzard-the-lizard-wizard-from-gtavi",
                        "youtube" => "https://www.youtube.com/watch?v=JWxoRY7AFSw",
                        _ => "https://www.rockstargames.com/VI/media/videos"
                    }); break;
                case "photo": await Capture(); break;
                case "min": WindowState = WindowState.Minimized; break;
                case "max": WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; break;
                case "close": Close(); break;
                case "mediaEvent":
                    var entry = Text(message, "detail").Replace('\n',' ').Replace('\r',' ');
                    _store.Log("media " + entry[..Math.Min(entry.Length, 400)]); break;
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or UnauthorizedAccessException or Win32Exception or JsonException or KeyNotFoundException)
        {
            _store.Log("action_error " + ex.Message);
            Notify(ex.Message);
        }
    }

    private static string Text(JsonElement item, string name) =>
        item.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() ?? "" : "";

    private void SetPreferences(JsonElement m)
    {
        if (m.TryGetProperty("volume", out var v) && v.TryGetInt32(out var volume)) _settings.Volume = Math.Clamp(volume, 0, 100);
        if (m.TryGetProperty("sound", out var sound)) _settings.ButtonSounds = sound.GetBoolean();
        if (m.TryGetProperty("music", out var music)) _settings.MusicEnabled = music.GetBoolean();
        if (m.TryGetProperty("live", out var live)) _settings.LiveBackground = live.GetBoolean();
        if (m.TryGetProperty("auto", out var cycle)) _settings.AutoScenes = cycle.GetBoolean();
        if (m.TryGetProperty("intro", out var intro)) _settings.IntroEnabled = intro.GetBoolean();
        var scene = Text(m, "scene");
        if (scene is "duo" or "lucia" or "jason") _settings.Scene = scene;
        var mode = Text(m, "mode");
        if (mode is "studio" or "file") _settings.MusicMode = mode;
        if (m.TryGetProperty("youtubeCue", out var yc) && yc.TryGetDouble(out var hook)) _settings.YoutubeCue = Math.Clamp(hook, 0, 224);
        if (m.TryGetProperty("trailerCue", out var tc) && tc.TryGetDouble(out var seconds)) _settings.TrailerCue = Math.Clamp(seconds, 0, 88);
        if (m.TryGetProperty("fileCue", out var fc) && fc.TryGetDouble(out var local)) _settings.FileCue = Math.Clamp(local, 0, 86400);
        _store.Save(_settings);
    }

    private void SendState()
    {
        Post(new
        {
            type = "state", running = _running,
            gameDirectory = _settings.GameDirectory, hasBuild = GameLaunch.HasBuild(_settings.GameDirectory),
            sdkReady = _runtime.SdkReady, runtimeReady = File.Exists(_runtime.RuntimePath),
            locales = GameLaunch.Languages(_settings.GameDirectory).Select(item => new { code = item.Code, name = item.Name }),
            locale = _settings.GameLocale, controls = _settings.Controls, capture = _settings.MouseCapture,
            frameGeneration = _settings.FrameGeneration, uiLanguage = _settings.UiLanguage, classicMedia = _settings.ClassicMedia.Length != 0,
            scene = _settings.Scene, auto = _settings.AutoScenes, live = _settings.LiveBackground,
            intro = _settings.IntroEnabled, volume = _settings.Volume, music = _settings.MusicEnabled,
            sound = _settings.ButtonSounds, mode = _settings.MusicMode,
            trailerCue = _settings.TrailerCue, fileCue = _settings.FileCue, youtubeCue = _settings.YoutubeCue,
            musicFile = Path.GetFileName(_settings.MusicFile), hasMusic = File.Exists(_settings.MusicFile),
            requestedRecording = _settings.RequestedRecording,
            musicRevision = _musicRevision, backgroundRevision = _backgroundRevision,
            background = Path.GetFileName(_settings.BackgroundFile), hasBackground = File.Exists(_settings.BackgroundFile)
        });
    }

    private void SaveAndSend() { _store.Save(_settings); SendState(); }
    private void Notify(string text) => Post(new { type = "notice", text });
    private void Post(object data) { if (!_closed) _web?.PostWebMessageAsJson(JsonSerializer.Serialize(data)); }

    private void ShareSelectedFile(string kind, int request)
    {
        if (_web == null || _web.Source != Home) return;
        var path = kind switch { "music" => _settings.MusicFile, "background" => _settings.BackgroundFile, _ => "" };
        if (!File.Exists(path)) { Post(new { type = "localMedia", request, error = "Файл недоступен." }); return; }
        try
        {
            var handle = _web.Environment.CreateWebFileSystemFileHandle(Path.GetFullPath(path), CoreWebView2FileSystemHandlePermission.ReadOnly);
            if (_web.Source == Home)
                _web.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "localMedia", request }), [handle]);
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            Post(new { type = "localMedia", request, error = ex.Message });
        }
    }

    private void PickFolder()
    {
        var picker = new OpenFolderDialog { Title = T("Папка Xbox Series 1.0.2.1", "Xbox Series 1.0.2.1 folder") };
        if (picker.ShowDialog(this) != true) return;
        if (!GameLaunch.HasBuild(picker.FolderName))
            throw new ArgumentException(T("Нужна папка с game_scarlett_master.exe и appdata0.rpf.", "The folder must contain game_scarlett_master.exe and appdata0.rpf."));
        _settings.GameDirectory = picker.FolderName;
        if (!GameLaunch.Languages(_settings.GameDirectory).Any(item => item.Code == _settings.GameLocale)) _settings.GameLocale = "";
        SaveAndSend();
    }

    private void PickClassicMedia()
    {
        var picker = new OpenFolderDialog { Title = T("Папка оформления старого лаунчера с media и cast", "Original launcher media folder containing media and cast") };
        if (picker.ShowDialog(this) != true) return;
        if (!Directory.Exists(Path.Combine(picker.FolderName, "media")) || !Directory.Exists(Path.Combine(picker.FolderName, "cast")))
            throw new ArgumentException(T("Нужна папка, в которой есть media и cast.", "Choose the folder containing media and cast."));
        _settings.ClassicMedia = picker.FolderName;
        SaveAndSend();
        Notify(T("Оформление применится при следующем запуске лаунчера.", "The original media will load when you reopen the launcher."));
    }

    private void SetGameSettings(JsonElement message)
    {
        _settings.GameLocale = GameLaunch.ValidateLocale(_settings.GameDirectory, Text(message, "locale"));
        var mode = Text(message, "controls");
        _settings.Controls = mode is "auto" or "keyboard" or "gamepad" or "dualsense" ? mode : "auto";
        _settings.MouseCapture = message.GetProperty("capture").GetBoolean();
        var frames = message.GetProperty("multiplier").GetInt32();
        _settings.FrameGeneration = frames is >= 2 and <= 6 ? frames : 0;
        SaveAndSend();
    }

    private void PickFile(string kind)
    {
        var picker = new OpenFileDialog { CheckFileExists = true };
        (picker.Title, picker.Filter) = kind switch
        {
            "music" or "song" => (kind == "song" ? "Выбери свою запись Flower in a Hurricane" : "Выбери аудиодорожку",
                "Музыка и видео со звуковой дорожкой|*.mp3;*.wav;*.m4a;*.aac;*.ogg;*.opus;*.flac;*.mp4;*.webm"),
            "background" => ("Свой видеофон или фото", "Кино и фото|*.mp4;*.m4v;*.webm;*.jpg;*.jpeg;*.png;*.webp;*.bmp"),
            _ => throw new ArgumentException("Unsupported picker.")
        };
        if (picker.ShowDialog(this) != true) return;
        if (kind is "music" or "song") { SetLocalMusic(picker.FileName, kind == "song" || LocalMusic.IsSingle(picker.FileName)); return; }
        _backgroundRevision++;
        _settings.BackgroundFile = picker.FileName;
        SaveAndSend();
        Notify(T("Файл выбран.", "File selected."));
    }

    private void SetLocalMusic(string path, bool requested)
    {
        if (!File.Exists(path) || !LocalMusic.Playable(path)) { Notify("Выбери MP3, M4A, FLAC, WAV или другой аудиофайл."); return; }
        if (!string.Equals(path, _settings.MusicFile, StringComparison.OrdinalIgnoreCase)) _settings.FileCue = requested ? 65.28 : 0;
        _settings.MusicFile = Path.GetFullPath(path);
        _musicRevision++;
        _settings.MusicMode = "file";
        _settings.RequestedRecording = requested;
        _settings.MusicEnabled = true;
        SaveAndSend();
        Notify("Локальная дорожка подключена.");
    }

    private void DiscoverMusic()
    {
        if (File.Exists(_settings.MusicFile) || _settings.MusicMode != "file") return;
        var file = LocalMusic.FindSingle();
        if (file == null) return;
        _settings.MusicFile = file;
        _musicRevision++;
        _settings.RequestedRecording = true;
        _settings.FileCue = 65.28;
        SaveAndSend();
        _store.Log("music_discovered " + Path.GetFileName(file));
    }

    private void WatchLocalMusic()
    {
        try
        {
            Directory.CreateDirectory(LocalMusic.SidecarDirectory);
            _musicDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(950) };
            _musicDebounce.Tick += (_, _) => { _musicDebounce.Stop(); DiscoverMusic(); };
            _musicWatcher = new FileSystemWatcher(LocalMusic.SidecarDirectory) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
            FileSystemEventHandler changed = (_, args) =>
            {
                if (_closed || !LocalMusic.Playable(args.FullPath)) return;
                _ = Dispatcher.InvokeAsync(() => { _musicDebounce.Stop(); _musicDebounce.Start(); });
            };
            _musicWatcher.Created += changed;
            _musicWatcher.Changed += changed;
            _musicWatcher.Renamed += (s, e) => changed(s, e);
            _musicWatcher.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { _store.Log("music_watch_unavailable " + ex.Message); }
    }

    private async Task StartRuntime(bool fetchDlss = false)
    {
        if (_running) return;
        if (!fetchDlss && !GameLaunch.HasBuild(_settings.GameDirectory)) { PickFolder(); return; }
        if (!fetchDlss && !_runtime.SdkReady)
        {
            Notify(T("Установи DLSS на вкладке «Сборка».", "Use Install DLSS on the Build tab."));
            return;
        }
        var command = fetchDlss ? _runtime.Command("get-dlss") : _runtime.Plan(_settings.GameDirectory, _settings.GameLocale,
            _settings.FrameGeneration, _settings.Controls, _settings.MouseCapture);
        _running = true;
        SendState();
        Notify(fetchDlss ? T("Загружаю библиотеки NVIDIA…", "Downloading NVIDIA libraries…") : T("Открываю игру…", "Launching the game…"));
        try
        {
            int code = await _runtime.RunAsync(command);
            _store.Log($"runtime_exited code={code}");
            Notify(code == 0 ? T("Готово.", "Done.") : T($"Код выхода {code}. Проверь журнал.", $"Exit code {code}. See the log."));
        }
        finally
        {
            _running = false;
            if (!_closed) SendState();
        }
    }

    private static void RedirectPublicMedia(string directory, CoreWebView2Environment environment, CoreWebView2WebResourceRequestedEventArgs request)
    {
        if (!Uri.TryCreate(request.Request.Uri, UriKind.Absolute, out var url) || url.Host != Host) return;
        var path = url.AbsolutePath;
        if (File.Exists(Path.Combine(directory, "media", Path.GetFileName(path)))) return;
        string? target = path switch
        {
            "/media/duo.webm" or "/media/launch-trailer.webm" => "https://media-rockstargames-com.akamaized.net/VI/downloads/videos/GTAVI_Launch_Trailer/GTAVI_Launch_Trailer.mp4",
            "/media/lucia.webm" => "https://www.rockstargames.com/VI/_next/static/media/Lucia_Caminos_Video_Clip.0g8.3fx84ixw..mp4",
            "/media/jason.webm" => "https://www.rockstargames.com/VI/_next/static/media/Jason_Duval_Video_Clip.10.gc09c9y-j9.mp4",
            "/media/duo.jpg" or "/media/lucia.jpg" or "/media/jason.jpg" => "https://www.rockstargames.com/VI/_next/static/media/meta.0t8ty~nlmxq2s.jpg?JlKaxhkyL1Vt2oq-rwlYO",
            "/media/logo-vi.png" or "/media/justice-cover.jpg" => "https://projectvi.local/media/avatar.png",
            "/media/logo.png" => "https://www.rockstargames.com/VI/_next/static/media/poster_logo.0m-7c805zusl7.png",
            _ => null
        };
        if (target != null)
            request.Response = environment.CreateWebResourceResponse(null, 302, "Found", "Location: " + target);
    }

    private string T(string russian, string english) => _settings.UiLanguage == "ru" ? russian : english;

    private static void OpenExternal(string value) => Process.Start(new ProcessStartInfo(value) { UseShellExecute = true })?.Dispose();

    private async Task Capture()
    {
        if (_web == null) return;
        var dir = Path.Combine(_store.DirectoryPath, "screenshots");
        Directory.CreateDirectory(dir);
        var name = Path.Combine(dir, $"Project-VI-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
        using (var file = File.Create(name)) await _web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, file);
        _store.Log("screenshot " + name);
        Notify("Снимок сохранён · " + name);
    }

    private static IntPtr RespectTaskbar(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != 0x24) return IntPtr.Zero;
        var monitor = MonitorFromWindow(window, 2);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return IntPtr.Zero;
        var bounds = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        bounds.MaxPosition = new NativePoint(info.Work.Left - info.Monitor.Left, info.Work.Top - info.Monitor.Top);
        bounds.MaxSize = new NativePoint(info.Work.Right - info.Work.Left, info.Work.Bottom - info.Work.Top);
        Marshal.StructureToPtr(bounds, lParam, false);
        handled = true;
        return IntPtr.Zero;
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint(int x, int y) { public int X = x, Y = y; }
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect Monitor, Work; public int Flags; }
    [StructLayout(LayoutKind.Sequential)] private struct MinMaxInfo { public NativePoint Reserved, MaxSize, MaxPosition, MinTrack, MaxTrack; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
    [DllImport("user32.dll", CharSet=CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        _musicDebounce?.Stop();
        _musicWatcher?.Dispose();
        Browser.Dispose();
        base.OnClosed(e);
    }
}

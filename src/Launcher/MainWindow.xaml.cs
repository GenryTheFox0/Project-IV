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
    private readonly SessionConsole _console = new();
    private CoreWebView2? _web;
    private Process? _game;
    private PlaybackMeter? _meter;
    private DispatcherTimer? _meterTimer;
    private long _nextMeterScan;
    private int _musicRevision, _backgroundRevision;
    private FileSystemWatcher? _musicWatcher;
    private DispatcherTimer? _musicDebounce;
    private bool _closed, _warming;
    private int _revision;
    private long _nextRefresh;
    private string? _lastSnapshot;
    private readonly DispatcherTimer _prefs = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private static readonly string[] Names = ["XCL · DirectX 12", "Leonida · Vulkan", "Тестовая", "VIctory · DirectX 12", "CGBJ · DirectX 12", "ScarlettPort · Stable", "ScarlettPort · Look NVIDIA"];
    private bool Managed => _settings.ActiveProfile >= VodkaProfile.Classic;

    private readonly string? _preview;
    private SessionReport? _report;
    private StreamWriter? _log;
    private readonly object _logGate=new();
    internal MainWindow(LauncherStore store,string? preview=null)
    {
        _store = store;
        _preview=preview;
        _settings = store.Read();
        InitializeComponent();
        if(preview!=null){
            ShowActivated=false;ShowInTaskbar=false;
            WindowStartupLocation=WindowStartupLocation.Manual;Left=-24000;Top=10;
        }
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Browser.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        Loaded += Initialize;
        _prefs.Tick += (_,_) => { _prefs.Stop(); try { _store.Save(_settings); } catch (Exception err) { Notify(err.Message); } };
        Activated += (_, _) =>
        {
            if (_web == null || _lastSnapshot == null || Environment.TickCount64 < _nextRefresh) return;
            _nextRefresh = Environment.TickCount64 + 2400;
            if (Managed && _game == null) SendState(true);
        };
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
            if(_settings.MusicMode=="file" && !File.Exists(_settings.MusicFile))_settings.MusicMode="trailer";
            var directory = await Task.Run(() => WebFiles.Install(_store.DirectoryPath));
            // Only our embedded browser is affected. The game's graphics device is independent.
            var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"+(_settings.HardwareMenu?"":" --disable-gpu"));
            _console.Add("Отрисовка меню  ·  "+(_settings.HardwareMenu?"видеокарта":"процессор"));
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
                if (_web.IsDocumentPlayingAudio) _nextMeterScan = 0;
            };
            _web.SetVirtualHostNameToFolderMapping(Host, directory, CoreWebView2HostResourceAccessKind.DenyCors);
            _web.SetVirtualHostNameToFolderMapping("radio.projectvi.local", Path.Combine(directory, "radio"), CoreWebView2HostResourceAccessKind.DenyCors);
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
            EnableMeter(env);
            _store.Log($"launcher_started version={typeof(MainWindow).Assembly.GetName().Version} runtime={env.BrowserVersionString}");
        }
        catch (Exception ex)
        {
            _store.Log("webview_error " + ex.Message);
            Browser.Visibility = Visibility.Collapsed;
            StartupStatus.Text = "Не удалось открыть интерфейс Project IV.\n" + ex.Message;
        }
    }

    private void EnableMeter(CoreWebView2Environment env)
    {
        try { _meter = new PlaybackMeter(); }
        catch (COMException ex) { _store.Log("meter_unavailable " + ex.Message); return; }
        _meterTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(95) };
        _meterTimer.Tick += (_, _) =>
        {
            if (_closed || _web == null || WindowState == WindowState.Minimized || _settings.MusicMode is not ("youtube" or "studio")) return;
            try
            {
                if (Environment.TickCount64 >= _nextMeterScan)
                {
                    _nextMeterScan = Environment.TickCount64 + 4500;
                    var ids = env.GetProcessInfos().Select(p => (uint)p.ProcessId).ToHashSet();
                    ids.Add((uint)Environment.ProcessId);
                    _meter.Refresh(ids);
                }
                Post(new { type = "outputMeter", peak = _meter.Peak() });
            }
            catch (Exception ex) when (ex is COMException or InvalidOperationException or NotSupportedException)
            {
                _store.Log("meter_unavailable " + ex.Message);
                _meterTimer.Stop();
            }
        };
        _meterTimer.Start();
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
                case "ready":
                    BootArt.Visibility = Visibility.Collapsed;
                    _store.Log("interface_ready");
                    _console.Add("Project IV Prime  ·  " + typeof(MainWindow).Assembly.GetName().Version?.ToString(3));
                    ReportProfile();
                    SendState();
                    if(_preview!=null)await PublicCheck.Capture(_web!,_preview);
                    break;
                case "achievements": VodkaProfile.Achievements();break;
                case "console":
                    if (_console.Since(message.GetProperty("after").GetInt64()) is { } lines) Post(lines);
                    break;
                case "copyConsole":
                    var copy = Text(message, "text");
                    if (copy.Length > 0 && copy.Length < 1600000)
                    {
                        Clipboard.SetText(copy);
                        Notify("Строки скопированы");
                    }
                    break;
                case "localMedia": ShareSelectedFile(Text(message, "kind"), message.GetProperty("request").GetInt32()); break;
                case "mods": OpenMods(); break;
                case "camera":
                    if(!Managed || _game!=null) return;
                    _settings.CameraKeys=message.GetProperty("value").GetBoolean();
                    SaveAndSend(); break;
                case "kit": await Service(message); break;
                case "prewarm": if(Managed) await Launch(true); break;
                case "profile":
                    if (_servicing) { Notify("Дождись завершения проверки."); break; }
                    if (_game != null) return;
                    _settings.ActiveProfile = VodkaProfile.Current;
                    ReportProfile();
                    SaveAndSend(); break;
                case "graphics":
                    if (!Managed || _game != null || message.GetProperty("index").GetInt32() != _settings.ActiveProfile) return;
                    VodkaProfile.Load(_settings.ActiveProfile).SetOptions(_settings, message.GetProperty("options"));
                    SaveAndSend();
                    Notify("Графика сохранена для выбранной сборки");
                    break;
                case "resetGraphics":
                    if (!Managed || _game != null || message.GetProperty("index").GetInt32() != _settings.ActiveProfile) return;
                    _settings.Graphics.Remove(_settings.ActiveProfile);
                    SaveAndSend();
                    Notify("Загружены настройки Project IV");
                    break;
                case "assignKey":
                    if (!Managed || message.GetProperty("index").GetInt32() != _settings.ActiveProfile) return;
                    if (_game != null || Process.GetProcessesByName("vodka").Any())
                        throw new InvalidOperationException("Сначала выйди из игры.");
                    var target = VodkaProfile.Load(_settings.ActiveProfile);
                    if (!target.Ready) throw new InvalidOperationException(target.Error);
                    KeyBindingEditor.Change(target.Bindings, Text(message, "action"), Text(message, "previous"), Text(message, "key"));
                    SendState();
                    Notify("Клавиша сохранена в раскладке Project IV");
                    break;
                case "openProfileFile":
                    OpenProfileFile(Text(message, "item")); break;
                case "saveProfile":
                    if (Managed || _game != null) return;
                    _settings.Active.Executable = Text(message, "exe").Trim().Trim('"');
                    _settings.Active.WorkingDirectory = Text(message, "work").Trim().Trim('"');
                    _settings.Active.Arguments = Text(message, "args");
                    SaveAndSend(); Notify("Профиль сохранён."); break;
                case "pickExe": if (!Managed && _game == null) PickFile("exe"); break;
                case "pickWork": if (_game == null && !_servicing) PickFolder(); break;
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
                case "play": await Launch(); break;
                case "openFolder":
                    if (Managed) OpenProfileFile("folder");
                    else if (Directory.Exists(_settings.Active.EffectiveWorkingDirectory)) OpenExternal(_settings.Active.EffectiveWorkingDirectory);
                    else Notify("Укажи рабочую папку сборки."); break;
                case "log": if (File.Exists(_store.LogPath)) OpenExternal(_store.LogPath); break;
                case "official":
                    OpenExternal(Text(message, "site") switch
                    {
                        "telegram" => "https://t.me/neoteamgenrythefox",
                        "github" => "https://github.com/GenryTheFox0",
                        "boosty" => "https://boosty.to/genrythefox",
                        "patreon" => "https://www.patreon.com/cw/GenryTheFox",
                        "alerts" => "https://www.donationalerts.com/r/genrythefoxmax",
                        "pay" => "https://donatepay.ru/don/1411886",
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
        catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or UnauthorizedAccessException or Win32Exception or JsonException or KeyNotFoundException or COMException)
        {
            _store.Log("action_error " + ex.Message);
            if (Managed && _game == null) SendState();
            _console.Add(ex.Message, "error");
            Notify(ex.Message);
        }
    }

    private void ReportProfile()
    {
        if (!Managed)
        {
            _console.Add("Профиль  ·  " + Names[_settings.ActiveProfile]);
            return;
        }
        var build = VodkaProfile.Load(_settings.ActiveProfile);
        _console.Add($"Профиль  ·  {build.Name}  ·  {(_settings.CameraKeys && build.HasCamera ? build.CameraExe : build.Exe)}");
        if (!build.Ready) { _console.Add(build.Error, "warn"); return; }
        var options = build.Effective(_settings);
        _console.Add($"Экран  ·  {options["console"]}  /  {options["resolution"]}  /  {options["upscaler"]} {options["upscaler_mode"]}  /  FG {options["frame_generation"]}");
        _console.Add("Кэш  ·  " + build.Cache);
        _console.Add("Данные  ·  " + build.Data);
        _console.Add("Клавиши  ·  " + build.Bindings);
    }

    private static string Text(JsonElement item, string name) =>
        item.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() ?? "" : "";

    private void SetPreferences(JsonElement m)
    {
        var controls = Text(m, "controls");
        if (controls is "auto" or "keyboard" or "gamepad" or "dualsense") _settings.Controls = controls;
        if(m.TryGetProperty("capture",out var capture))_settings.MouseCapture=capture.GetBoolean();
        if (m.TryGetProperty("volume", out var v) && v.TryGetInt32(out var volume)) _settings.Volume = Math.Clamp(volume, 0, 100);
        if (m.TryGetProperty("sound", out var sound)) _settings.ButtonSounds = sound.GetBoolean();
        if (m.TryGetProperty("music", out var music)) _settings.MusicEnabled = music.GetBoolean();
        if (m.TryGetProperty("live", out var live)) _settings.LiveBackground = live.GetBoolean();
        if (m.TryGetProperty("effects", out var effects)) _settings.InterfaceMotion = effects.GetBoolean();
        if (m.TryGetProperty("hardwareMenu", out var hw)) _settings.HardwareMenu=hw.GetBoolean();
        if (m.TryGetProperty("auto", out var cycle)) _settings.AutoScenes = cycle.GetBoolean();
        if (m.TryGetProperty("intro", out var intro)) _settings.IntroEnabled = intro.GetBoolean();
        var backdrop = Text(m, "backdrop");
        if (backdrop is "city" or "boulevard" or "keys" or "motel" or "airport" or "cinema")
            _settings.Backdrop = backdrop;
        var scene = Text(m, "scene");
        if (scene is "duo" or "lucia" or "jason") _settings.Scene = scene;
        var mode = Text(m, "mode");
        if (mode is "trailer" or "studio" or "file" or "youtube") _settings.MusicMode = mode;
        if (m.TryGetProperty("youtubeCue", out var yc) && yc.TryGetDouble(out var hook)) _settings.YoutubeCue = Math.Clamp(hook, 0, 224);
        if (m.TryGetProperty("trailerCue", out var tc) && tc.TryGetDouble(out var seconds)) _settings.TrailerCue = Math.Clamp(seconds, 0, 88);
        if (m.TryGetProperty("fileCue", out var fc) && fc.TryGetDouble(out var local)) _settings.FileCue = Math.Clamp(local, 0, 86400);
        _prefs.Stop();
        _prefs.Start();
    }

    private static bool HasExe(LaunchProfile profile)
    {
        if (!File.Exists(profile.Executable) || !string.Equals(Path.GetExtension(profile.Executable), ".exe", StringComparison.OrdinalIgnoreCase))
            return false;
        if (!Path.GetFileName(profile.Executable).Equals("powershell.exe", StringComparison.OrdinalIgnoreCase)) return true;
        var file = System.Text.RegularExpressions.Regex.Match(profile.Arguments ?? "", @"(?i)-File\s+""([^""]+)""");
        return !file.Success || File.Exists(file.Groups[1].Value);
    }

    private void OpenProfileFile(string item)
    {
        if (!Managed) return;
        var profile = VodkaProfile.Load(_settings.ActiveProfile);
        var path = item switch
        {
            "folder" => profile.DirectoryPath,
            "cache" => profile.Cache,
            "data" => profile.Data,
            "settings" => profile.Launcher,
            "keys" => profile.Bindings,
            _ => ""
        };
        if (item == "keys" && File.Exists(path))
        {
            var editor = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe"));
            editor.ArgumentList.Add(path);
            Process.Start(editor)?.Dispose();
        }
        else if (item == "settings" && File.Exists(path))
        {
            Process.Start(new ProcessStartInfo(path) { WorkingDirectory = profile.DirectoryPath })?.Dispose();
        }
        else if (Directory.Exists(path)) OpenExternal(path);
        else Notify("Путь недоступен. Проверь сборку.");
    }

    private async void SendState(bool onlyChanged = false)
    {
        int rev=++_revision, musicRevision=_musicRevision, backgroundRevision=_backgroundRevision;
        bool running=_game!=null, warming=_warming;
        var snapshot=JsonSerializer.Serialize(_settings);
        try
        {
            var json=await Task.Run(()=>
            {
                var model=JsonSerializer.Deserialize<LauncherSettings>(snapshot)!;
                var profiles = new Dictionary<int,object>();
                const int index=VodkaProfile.Current;
                {
                    var build = VodkaProfile.Load(index);
                    profiles.Add(index,new
                    {
                        name = build.Name, managed = true, ready = build.Ready, error = build.Error,
                        exe = model.CameraKeys && build.HasCamera ? build.CameraExe : build.Exe,
                        work = build.DirectoryPath, game = build.Game, cache = build.Cache, data = build.Data, keys = build.Keys,
                        options = build.Effective(model), defaults = build.Defaults, hasLauncher = File.Exists(build.Launcher),
                        camera = model.CameraKeys && build.HasCamera, canCamera = build.HasCamera
                    });
                }
                return JsonSerializer.Serialize(new
                {
                    type = "state", profiles, active = model.ActiveProfile, running, warming,
                    required=PublicCheck.Required.Select(p=>p.id), corePresent=PublicCheck.Required.All(p=>p.members.All(m=>File.Exists(Path.Combine(VodkaProfile.Root,p.folder,m.name)))),
                    backdrop = model.Backdrop, version = VodkaProfile.Release,
                    controls = model.Controls, capture=model.MouseCapture, hardwareMenu=model.HardwareMenu,
                    scene = model.Scene, auto = model.AutoScenes, live = model.LiveBackground,
                    intro = model.IntroEnabled, effects = model.InterfaceMotion, volume = model.Volume, music = model.MusicEnabled,
                    sound = model.ButtonSounds, mode = model.MusicMode,
                    trailerCue = model.TrailerCue, fileCue = model.FileCue, youtubeCue = model.YoutubeCue,
                    musicFile = Path.GetFileName(model.MusicFile), hasMusic = File.Exists(model.MusicFile),
                    requestedRecording = model.RequestedRecording,
                    musicRevision, backgroundRevision,
                    background = Path.GetFileName(model.BackgroundFile), hasBackground = File.Exists(model.BackgroundFile)
                });
            });
            if (_closed || rev!=_revision) return;
            if (snapshot!=JsonSerializer.Serialize(_settings)) { SendState(onlyChanged); return; }
            if (onlyChanged && json==_lastSnapshot) return;
            _lastSnapshot=json;
            _web?.PostWebMessageAsJson(json);
        }
        catch (Exception ex) { _console.Add(ex.Message,"error"); Notify(ex.Message); }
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
        var picker = new OpenFolderDialog { Title = "Выбери папку с game_scarlett_master.exe и appdata0.rpf" };
        if (picker.ShowDialog(this) != true) return;
        if(!VodkaProfile.HasGame(picker.FolderName))throw new IOException("Проверь папку игры. Нужны game_scarlett_master.exe и appdata0.rpf.");
        _settings.GameDirectory=picker.FolderName;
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
            _ => ($"Исполняемый файл · {Names[_settings.ActiveProfile]}", "Приложения Windows|*.exe")
        };
        if (picker.ShowDialog(this) != true) return;
        if (kind is "music" or "song") { SetLocalMusic(picker.FileName, kind == "song" || LocalMusic.IsSingle(picker.FileName)); return; }
        else if (kind == "background") { _backgroundRevision++; _settings.BackgroundFile = picker.FileName; }
        else _settings.Active.Executable = picker.FileName;
        SaveAndSend();
        Notify(kind == "exe" ? "Сборка подключена." : "Файл выбран.");
    }

    private void SetLocalMusic(string path, bool requested)
    {
        if (!File.Exists(path) || !LocalMusic.Playable(path)) { Notify("Выбери MP3, M4A, FLAC, WAV или другой аудиофайл."); return; }
        if (!string.Equals(path, _settings.MusicFile, StringComparison.OrdinalIgnoreCase)) _settings.FileCue = requested ? 64.93 : 0;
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
        if (File.Exists(_settings.MusicFile) || _settings.MusicMode is not ("file" or "trailer")) return;
        var file = LocalMusic.FindSingle();
        if (file == null) return;
        _settings.MusicFile = file;
        _settings.MusicMode="file";
        _musicRevision++;
        _settings.RequestedRecording = true;
        _settings.FileCue = 64.93;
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

    private ProcessStartInfo PlanClassic()
    {
        var profile = _settings.Active;
        if (!HasExe(profile)) throw new InvalidOperationException("Проверь EXE и скрипт запуска в разделе «Сборки».");
        var exe = Path.GetFullPath(profile.Executable);
        if (string.Equals(exe, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("В профиле выбран лаунчер. Нужен EXE сборки.");
        var work = profile.EffectiveWorkingDirectory;
        if (!Directory.Exists(work)) throw new InvalidOperationException("Проверь рабочую папку в разделе «Сборки».");
        var plan = new ProcessStartInfo(exe)
        {
            WorkingDirectory = Path.GetFullPath(work), Arguments = profile.Arguments ?? "", UseShellExecute = false
        };
        plan.Environment["PROJECT_IV_CONTROLS"] = _settings.Controls;
        return plan;
    }

    private bool _launching;
    private async Task Launch(bool warm=false)
    {
        if (_game != null || _launching) return;
        if (_servicing) throw new InvalidOperationException("Сначала дождись завершения проверки.");
        if (RuntimeKit.Busy())
            throw new InvalidOperationException("Игра уже запущена.");
        VodkaProfile? build=null;
        ProcessStartInfo plan;
        if(Managed)
        {
            _launching=true;
            try
            {
                var saved=JsonSerializer.Serialize(_settings);
                var copy=JsonSerializer.Deserialize<LauncherSettings>(saved)!;
                _console.Add("Проверяю файлы рантайма…");
                Post(new {type="preparing",active=true});
                (build,plan)=await Task.Run(()=>{
                    var target=VodkaProfile.Load(copy.ActiveProfile);
                    var plan=target.Plan(copy);
                    if(!PublicCheck.Installed)throw new IOException("Открой Система → Компоненты и установи файлы DirectX 12, SDL3, DLSS и Streamline.");
                    return (target,plan);
                });
                if(_closed)return;
                if(_settings.ActiveProfile!=copy.ActiveProfile || _settings.CameraKeys!=copy.CameraKeys || _servicing || RuntimeKit.Busy())
                    throw new InvalidOperationException("Профиль занят или изменился. Повтори запуск.");
            }
            finally { _launching=false; Post(new {type="preparing",active=false}); }
        }
        else plan=PlanClassic();
        if(warm && build!=null)
        {
            plan.ArgumentList.Clear();
            plan.ArgumentList.Add("prepare-shaders");
            plan.ArgumentList.Add(build.Game);
            plan.ArgumentList.Add("--pipelines");
        }
        var process = new Process { StartInfo = plan, EnableRaisingEvents = true };
        var name = build?.Name ?? Names[_settings.ActiveProfile];
        if (build != null)
        {
            process.OutputDataReceived += RecordGameMessage;
            process.ErrorDataReceived += RecordGameMessage;
        }
        process.Exited += (_, _) => Task.Run(() => { process.WaitForExit(); Dispatcher.InvokeAsync(() =>
        {
            var code = process.ExitCode;
            lock(_logGate){
                try{
                    if(_log?.BaseStream is FileStream file){
                        var raw=file.Name;
                        _log.Dispose();
                        _report?.Write(Path.Combine(Path.GetDirectoryName(raw)!,"summary.txt"),raw,code);
                    }
                }catch(Exception err){_store.Log("report_error "+err.Message);}
                finally{_log=null;_report=null;}
            }
            _store.Log($"game_exited pid={process.Id} code={code}");
            _console.Add((warm?"Подготовка шейдеров":"Игра") + $"  ·  код завершения {code}", code == 0 ? "info" : "error");
            _warming=false;
            _game = null;
            SetLauncherMemoryTarget(false);
            process.Dispose();
            if (!_closed)
            {
                SendState();
                if (code != 0) Notify($"Код завершения {code}. Подробности в консоли.");
                else if(warm) Notify("Подготовка шейдеров завершена");
            }
        }); });
        try
        {
            if (!process.Start()) throw new InvalidOperationException("Windows не запустила процесс.");
        }
        catch { process.Dispose(); throw; }
        _warming=warm;
        _game = process;
        SetLauncherMemoryTarget(true);
        _console.Add((warm?"Подготовка шейдеров":"Запуск") + $"  ·  {name}  ·  PID {process.Id}");
        _console.Add("EXE  ·  "+plan.FileName);
        if (!warm && build!=null)
            _console.Add(plan.Environment.ContainsKey("LARP_WEATHER_FIX")?"Смена погоды  ·  запрошено исправление, жду подтверждения рантайма":"Смена погоды  ·  стандартная");
        _store.Log($"game_started profile={name} pid={process.Id} path={plan.FileName} work={plan.WorkingDirectory}");
        SendState();
        if (build != null)
        {
            if(!warm){
                try{
                    var logs=Path.Combine(VodkaProfile.Pc,"Logs");
                    Directory.CreateDirectory(logs);
                    _log=new StreamWriter(Path.Combine(logs,DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+"-play.log"),false){AutoFlush=true};
                    _report=new SessionReport();
                }catch(IOException ex){_store.Log("log_error "+ex.Message);}
                try{VodkaProfile.Achievements(process.Id);}
                catch(Exception ex){_store.Log("awards_error "+ex.Message);}
            }
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
    }

    private void RecordGameMessage(object sender, DataReceivedEventArgs eventArgs)
    {
        if (eventArgs.Data is not { } line || _closed) return;
        lock(_logGate){
            if(_log!=null)try{
                _report?.Observe(line);
                if(_log.BaseStream.Length < 64L*1024*1024)_log.WriteLine(line);
            }catch(IOException){_log.Dispose();_log=null;}
        }
        _console.Add(line);
        if (line.Contains("weather: dynamic weather & season fixes installed"))
            _console.Add("Погода  ·  исправление цикла и сезонов подключено");
        if (line.Contains("weather: released orphaned lock"))
            _console.Add("Погода  ·  снята зависшая блокировка прогноза");
        if(line.Contains("weather:") || line.Contains("Project IV weather clock=")) _store.Log(line);
        string? status = line.Contains("the title gets its input") ? "Игра запущена"
            : line.Contains("pipelines: those of the title") ? "Прогрев конвейеров"
            : line.Contains("pipeline warm manifest: loaded") ? "Чтение кэша" : null;
        if (status != null || line.Contains(" ERROR ") || line.Contains("VODKA-BUILD-ID") || line.StartsWith("settings "))
            _store.Log(line);
        if (status != null)
            Dispatcher.InvokeAsync(() =>
            {
                if (ReferenceEquals(_game, sender)) Post(new { type = "launchStatus", status });
            });
    }

    private void SetLauncherMemoryTarget(bool gameRunning)
    {
        if (_closed || _web == null) return;
        try
        {
            _web.MemoryUsageTargetLevel = gameRunning
                ? CoreWebView2MemoryUsageTargetLevel.Low
                : CoreWebView2MemoryUsageTargetLevel.Normal;
        }
        catch (Exception ex) when (ex is COMException or NotImplementedException or InvalidOperationException)
        {
            _store.Log("webview_memory_target_unavailable " + ex.Message);
        }
    }

    private static void OpenExternal(string value) => Process.Start(new ProcessStartInfo(value) { UseShellExecute = true })?.Dispose();

    private async Task Capture()
    {
        if (_web == null) return;
        var dir = Path.Combine(_store.DirectoryPath, "screenshots");
        Directory.CreateDirectory(dir);
        var name = Path.Combine(dir, $"Project-IV-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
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
        if(_prefs.IsEnabled) { _prefs.Stop(); try { _store.Save(_settings); } catch(Exception e2){ _store.Log(e2.Message); } }
        _meterTimer?.Stop();
        _meter?.Dispose();
        _musicDebounce?.Stop();
        _musicWatcher?.Dispose();
        Browser.Dispose();
        base.OnClosed(e);
    }
}

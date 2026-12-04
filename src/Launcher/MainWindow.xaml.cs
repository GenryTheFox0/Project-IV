using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace ProjectVI;

public partial class MainWindow : Window
{
    private const string Host = "projectiv.local";
    private const string Home = "https://" + Host + "/index.html";
    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".mp3", ".m4a", ".aac", ".wav", ".ogg", ".opus", ".flac" };
    private static readonly IReadOnlyDictionary<string, string> Links = new Dictionary<string, string>
    {
        ["track"] = "https://justice.church/pages/gtavi",
        ["donationalerts"] = "https://www.donationalerts.com/r/genrythefoxmax",
        ["donatepay"] = "https://donatepay.ru/don/1411886",
        ["patreon"] = "https://www.patreon.com/GenryTheFox"
    };

    private readonly LauncherStore _store;
    private readonly LauncherSettings _settings;
    private readonly GameLaunch _game;
    private CoreWebView2? _web;
    private IReadOnlyList<Language> _languages = [];
    private bool _busy;
    private bool _closed;

    internal MainWindow(LauncherStore store)
    {
        _store = store;
        _settings = store.Read();
        _game = new GameLaunch(store);
        RefreshLanguages();
        InitializeComponent();
        Browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 12, 8, 22);
        Loaded += Initialize;
        Closed += (_, _) => { _closed = true; Browser.Dispose(); };
    }

    private async void Initialize(object sender, RoutedEventArgs args)
    {
        Loaded -= Initialize;
        try
        {
            var directory = await Task.Run(() => WebFiles.Install(_store.DirectoryPath));
            var environment = await CoreWebView2Environment.CreateAsync(null, Path.Combine(_store.DirectoryPath, "webview"));
            await Browser.EnsureCoreWebView2Async(environment);
            if (_closed) return;
            _web = Browser.CoreWebView2;
            _web.Settings.AreHostObjectsAllowed = false;
            _web.Settings.AreDefaultContextMenusEnabled = false;
            _web.Settings.AreDevToolsEnabled = false;
            _web.Settings.IsStatusBarEnabled = false;
            _web.Settings.IsNonClientRegionSupportEnabled = true;
            _web.SetVirtualHostNameToFolderMapping(Host, directory, CoreWebView2HostResourceAccessKind.DenyCors);
            _web.WebMessageReceived += MessageReceived;
            _web.NavigationStarting += (_, navigation) => { if (navigation.Uri != Home) navigation.Cancel = true; };
            _web.NewWindowRequested += (_, popup) => popup.Handled = true;
            _web.PermissionRequested += (_, request) => request.State = CoreWebView2PermissionState.Deny;
            _web.Navigate(Home);
            _store.Log("launcher_started " + environment.BrowserVersionString);
        }
        catch (Exception ex)
        {
            if (_closed) return;
            _store.Log(ex.ToString());
            Browser.Visibility = Visibility.Collapsed;
            StartupStatus.Text = "Не удалось открыть интерфейс Project IV. Проверь установку Microsoft Edge WebView2.\n" + ex.Message;
        }
    }

    private async void MessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (_closed || args.Source != Home) return;
        try
        {
            using var document = JsonDocument.Parse(args.WebMessageAsJson);
            var message = document.RootElement;
            switch (message.GetProperty("type").GetString())
            {
                case "ready": SendState(); break;
                case "build": PickBuild(); break;
                case "locale":
                    _settings.GameLocale = GameLaunch.ValidateLocale(_settings.GameDirectory, message.GetProperty("value").GetString() ?? "");
                    Save(); break;
                case "multiplier":
                    int multiplier = message.GetProperty("value").GetInt32();
                    _settings.FrameGeneration = multiplier is >= 2 and <= 6 ? multiplier : 0;
                    Save(); break;
                case "play": await Run(false); break;
                case "sdk": await Run(true); break;
                case "music": PickMusic(); break;
                case "localAudio": ShareAudio(); break;
                case "volume":
                    _settings.Volume = Math.Clamp(message.GetProperty("value").GetInt32(), 0, 100);
                    _store.Save(_settings); break;
                case "link":
                    if (Links.TryGetValue(message.GetProperty("value").GetString() ?? "", out string? url)) OpenExternal(url);
                    break;
                case "logs": Directory.CreateDirectory(_store.DirectoryPath); OpenExternal(_store.DirectoryPath); break;
                case "min": WindowState = WindowState.Minimized; break;
                case "max": WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; break;
                case "close": Close(); break;
            }
        }
        catch (Exception ex)
        {
            _store.Log(ex.ToString());
            Post(new { type = "notice", text = ex.Message });
        }
    }

    private void PickBuild()
    {
        var picker = new OpenFolderDialog { Title = "Папка Xbox Series с game_scarlett_master.exe" };
        if (Directory.Exists(_settings.GameDirectory)) picker.InitialDirectory = _settings.GameDirectory;
        if (picker.ShowDialog(this) != true) return;
        if (!GameLaunch.HasBuild(picker.FolderName))
            throw new ArgumentException("В папке нужны game_scarlett_master.exe и appdata0.rpf.");
        _settings.GameDirectory = picker.FolderName;
        RefreshLanguages();
        Save();
    }

    private void RefreshLanguages()
    {
        _languages = GameLaunch.Languages(_settings.GameDirectory);
        if (!_languages.Any(language => language.Code == _settings.GameLocale)) _settings.GameLocale = "";
    }

    private void PickMusic()
    {
        var picker = new OpenFileDialog { Title = "Выбери свой аудиофайл", Filter = "Аудио|*.mp3;*.m4a;*.aac;*.wav;*.ogg;*.opus;*.flac" };
        if (picker.ShowDialog(this) != true) return;
        if (!AudioExtensions.Contains(Path.GetExtension(picker.FileName))) throw new ArgumentException("Этот аудиоформат не поддерживается.");
        _settings.MusicFile = picker.FileName;
        Save();
        ShareAudio();
    }

    private void ShareAudio()
    {
        if (_web == null || _web.Source != Home || !AudioExtensions.Contains(Path.GetExtension(_settings.MusicFile)) || !File.Exists(_settings.MusicFile)) return;
        var handle = _web.Environment.CreateWebFileSystemFileHandle(_settings.MusicFile, CoreWebView2FileSystemHandlePermission.ReadOnly);
        _web.PostWebMessageAsJson("{\"type\":\"audio\"}", [handle]);
    }

    private async Task Run(bool fetchSdk)
    {
        if (_busy) return;
        if (!fetchSdk && !_game.SdkReady)
        {
            Post(new { type = "notice", text = "Сначала установи DLSS из официального SDK NVIDIA." });
            return;
        }
        var command = fetchSdk ? _game.Command("get-dlss") : _game.Plan(_settings.GameDirectory, _settings.GameLocale, _settings.FrameGeneration);
        _busy = true;
        SendState();
        Post(new { type = "notice", text = fetchSdk ? "Загружаю библиотеки с GitHub NVIDIA…" : "Открываю игру…" });
        try
        {
            if (!fetchSdk) Post(new { type = "pauseAudio" });
            int exit = await _game.RunAsync(command);
            Post(new { type = "notice", text = exit == 0 ? (fetchSdk ? "Загрузка завершена." : "Игра закрыта.") : $"Рантайм завершился с кодом {exit}. Журналы доступны в лаунчере." });
        }
        finally
        {
            _busy = false;
            SendState();
        }
    }

    private void Save() { _store.Save(_settings); SendState(); }
    private void SendState() => Post(new
    {
        type = "state", directory = _settings.GameDirectory,
        hasBuild = GameLaunch.HasBuild(_settings.GameDirectory), runtimeReady = File.Exists(_game.RuntimePath),
        sdkReady = _game.SdkReady, languages = _languages.Select(language => new { code = language.Code, name = language.Name }),
        locale = _settings.GameLocale, multiplier = _settings.FrameGeneration, busy = _busy,
        music = File.Exists(_settings.MusicFile) ? Path.GetFileName(_settings.MusicFile) : "", volume = _settings.Volume
    });
    private void Post(object message) { if (!_closed) _web?.PostWebMessageAsJson(JsonSerializer.Serialize(message)); }
    private static void OpenExternal(string value) => Process.Start(new ProcessStartInfo(value) { UseShellExecute = true })?.Dispose();
}

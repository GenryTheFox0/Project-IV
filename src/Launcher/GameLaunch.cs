using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ProjectVI;

internal sealed record Language(string Code, string Name);

internal sealed class GameLaunch(LauncherStore store)
{
    private const string TitleFile = "game_scarlett_master.exe";
    private static readonly string[] ManifestNames = ["MicrosoftGame.Config", "appxmanifest.xml"];
    private static readonly Regex LocaleTag = new("^[a-z]{2,3}(-[a-z0-9]{2,8}){1,3}$", RegexOptions.IgnoreCase);
    private static readonly string[] StreamlineFiles = ["sl.interposer.dll", "sl.dlss.dll", "sl.dlss_g.dll", "nvngx_dlss.dll", "nvngx_dlssg.dll"];

    public string RuntimePath => Path.Combine(AppContext.BaseDirectory, "Runtime", "victory.exe");
    public string Home => Path.Combine(store.DirectoryPath, "game-home");
    public string LastRunLog => Path.Combine(store.DirectoryPath, "runtime-last.log");
    public string BindingsPath => Path.Combine(store.DirectoryPath, "bindings.ini");
    private string DefaultBindings => Path.Combine(AppContext.BaseDirectory, "Runtime", "bindings.ini");
    public string Streamline => Path.Combine(Home, "nvidia-sdk", "Streamline", "bin", "x64");
    public bool SdkReady => StreamlineFiles.All(file => File.Exists(Path.Combine(Streamline, file)));

    public static bool HasBuild(string directory) => Directory.Exists(directory) &&
        File.Exists(Path.Combine(directory, TitleFile)) && File.Exists(Path.Combine(directory, "appdata0.rpf"));

    public static IReadOnlyList<Language> Languages(string directory)
    {
        if (!HasBuild(directory)) return [];
        foreach (var manifest in ManifestNames)
        {
            var path = Path.Combine(directory, manifest);
            if (!File.Exists(path)) continue;
            try
            {
                using var reader = XmlReader.Create(path, new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = 2_000_000
                });
                var codes = XDocument.Load(reader).Descendants()
                    .Where(node => node.Name.LocalName == "Resource")
                    .Select(node => (string?)node.Attribute("Language"))
                    .OfType<string>()
                    .Where(code => LocaleTag.IsMatch(code))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(code => code, StringComparer.OrdinalIgnoreCase)
                    .Select(code => new Language(code, LanguageName(code)))
                    .ToArray();
                if (codes.Length != 0) return codes;
            }
            catch (XmlException) { }
        }
        return [];
    }

    private static string LanguageName(string code)
    {
        try { return CultureInfo.GetCultureInfo(code).NativeName; }
        catch (CultureNotFoundException) { return code; }
    }

    public static string ValidateLocale(string directory, string locale) => locale.Length == 0 ? "" :
        Languages(directory).FirstOrDefault(language => language.Code.Equals(locale, StringComparison.OrdinalIgnoreCase))?.Code
        ?? throw new ArgumentException("Выбранный язык отсутствует в манифесте Xbox-билда.");

    public ProcessStartInfo Plan(string directory, string locale, int multiplier, string controls = "auto", bool mouseCapture = true)
    {
        if (!File.Exists(RuntimePath)) throw new FileNotFoundException("Отсутствует Runtime\\victory.exe.");
        if (!HasBuild(directory)) throw new ArgumentException("Выбери папку с game_scarlett_master.exe и appdata0.rpf.");
        if (multiplier != 0 && (multiplier < 2 || multiplier > 6)) throw new ArgumentException("FG должен быть выключен или задан от 2× до 6×.");
        if (controls is not ("auto" or "keyboard" or "gamepad" or "dualsense")) throw new ArgumentException("Unknown controller profile.");
        locale = ValidateLocale(directory, locale);
        var process = Command("play", Path.GetFullPath(Path.Combine(directory, TitleFile)), "--res", "1080",
            "--dlss", "dlaa", "--fg-type", "dlss", "--fps", "30");
        if (multiplier != 0)
        {
            process.ArgumentList.Add("--framegen");
            process.ArgumentList.Add(multiplier.ToString(CultureInfo.InvariantCulture));
        }

        using var defaults = typeof(GameLaunch).Assembly.GetManifestResourceStream("profile-1080.txt")
            ?? throw new InvalidOperationException("Отсутствуют настройки Project IV 1080p.");
        using var profile = new StreamReader(defaults);
        while (profile.ReadLine() is { } setting)
            if (setting.Length != 0) Set(process, setting);

        Set(process, "VICTORY_FIRST_START_PRELOAD=0");
        Set(process, "VICTORY_CONTROLS=" + controls);
        Set(process, "VICTORY_MOUSE_CAPTURE=" + (mouseCapture ? "1" : "0"));
        Set(process, "VICTORY_MNK_BINDINGS=" + (File.Exists(BindingsPath) ? BindingsPath : DefaultBindings));
        if (locale.Length != 0) Set(process, "VICTORY_GAME_LOCALE=" + locale);
        return process;
    }

    public void PrepareBindings()
    {
        Directory.CreateDirectory(store.DirectoryPath);
        if (File.Exists(BindingsPath)) return;
        try { File.Copy(DefaultBindings, BindingsPath); }
        catch (IOException) when (File.Exists(BindingsPath)) { }
    }

    private static void Set(ProcessStartInfo process, string setting)
    {
        process.ArgumentList.Add("--set");
        process.ArgumentList.Add(setting);
    }

    public ProcessStartInfo Command(params string[] args)
    {
        var process = new ProcessStartInfo(RuntimePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var key in process.Environment.Keys.Where(key => key.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)).ToArray())
            process.Environment.Remove(key);
        foreach (var arg in args) process.ArgumentList.Add(arg);
        process.Environment["PROJECT_IV_WINDOW"] = "1";
        process.Environment["PROJECT_IV_ICON"] = Path.Combine(AppContext.BaseDirectory, "ProjectIV.ico");
        process.Environment["VICTORY_HOME"] = Home;
        process.Environment["VICTORY_CACHE_DIR"] = Path.Combine(store.DirectoryPath, "shader-cache");
        process.Environment["VICTORY_DATA_DIR"] = Path.Combine(store.DirectoryPath, "game-data");
        process.Environment["VICTORY_LOG"] = "warn,victory_gpu::host=info,victory_gpu::streamline=info,victory_hle::modules::xpackage=info";
        process.Environment["LOCALAPPDATA"] = Path.Combine(store.DirectoryPath, "local");
        process.Environment["APPDATA"] = Path.Combine(store.DirectoryPath, "roaming");
        process.Environment["TEMP"] = process.Environment["TMP"] = Path.Combine(store.DirectoryPath, "temp");
        return process;
    }

    public async Task<int> RunAsync(ProcessStartInfo start)
    {
        foreach (var key in new[] { "VICTORY_HOME", "VICTORY_CACHE_DIR", "VICTORY_DATA_DIR", "LOCALAPPDATA", "APPDATA", "TEMP" })
            Directory.CreateDirectory(start.Environment[key]!);
        using var output = new FileStream(LastRunLog, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var errors = new FileStream(Path.Combine(store.DirectoryPath, "runtime-last.errors.log"), FileMode.Create, FileAccess.Write, FileShare.Read);
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Рантайм не запустился.");
        await Task.WhenAll(child.StandardOutput.BaseStream.CopyToAsync(output), child.StandardError.BaseStream.CopyToAsync(errors), child.WaitForExitAsync());
        return child.ExitCode;
    }
}

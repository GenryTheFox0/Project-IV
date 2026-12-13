using System.IO;
using System.Text.Json;

namespace ProjectVI;

public sealed class LaunchProfile
{
    internal static LaunchProfile Bundled(string script, string option) => new()
    {
        Executable = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
        WorkingDirectory = AppContext.BaseDirectory,
        Arguments = $"-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -File \"{script}\" {option}".TrimEnd()
    };

    public string Executable { get; set; } = "";
    public string WorkingDirectory { get; set; } = "";
    public string Arguments { get; set; } = "";

    internal string EffectiveWorkingDirectory => string.IsNullOrWhiteSpace(WorkingDirectory)
        ? Path.GetDirectoryName(Executable) ?? ""
        : WorkingDirectory;
}

public sealed class LauncherSettings
{
    public int ActiveProfile { get; set; } = VodkaProfile.Current;
    public string GameDirectory { get; set; } = "";
    public string SetupLanguage { get; set; } = "";
    public string UiLanguage { get; set; } = "ru";
    public bool MouseCapture { get; set; } = true;
    public Dictionary<int, Dictionary<string, string>> Graphics { get; set; } = new();
    public string Backdrop { get; set; } = "city";
    public LaunchProfile Direct3D { get; set; } = new();
    public LaunchProfile Vulkan { get; set; } = new();
    public LaunchProfile Test { get; set; } = new();
    public LaunchProfile Victory { get; set; } = new();
    public LaunchProfile Cgbj { get; set; } = new();
    public LaunchProfile Scarlett { get; set; } = new();
    public LaunchProfile ScarlettLook { get; set; } = new();
    public int EngineProfilesVersion { get; set; }
    public string Controls { get; set; } = "auto";
    public bool CameraKeys { get; set; } = true;
    public bool HardwareMenu { get; set; }
    public string MusicFile { get; set; } = "";
    public string BackgroundFile { get; set; } = "";
    public int Volume { get; set; } = 30;
    public bool MusicEnabled { get; set; } = true;
    public bool ButtonSounds { get; set; } = true;
    public bool LiveBackground { get; set; } = true;
    public bool InterfaceMotion { get; set; } = true;
    public string Scene { get; set; } = "duo";
    public bool AutoScenes { get; set; } = true;
    public bool IntroEnabled { get; set; } = true;
    public int MediaVersion { get; set; }
    public string MusicMode { get; set; } = "file";
    public bool RequestedRecording { get; set; }
    public double YoutubeCue { get; set; } = 65.28;
    public double TrailerCue { get; set; } = 30.22;
    public double FileCue { get; set; }

    internal LaunchProfile Active => ActiveProfile switch
    {
        1 => Vulkan,
        2 => Test,
        3 => Victory,
        4 => Cgbj,
        5 => Scarlett,
        6 => ScarlettLook,
        _ => Direct3D
    };
}

internal sealed class LauncherStore(string settingsPath)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string DirectoryPath { get; } = Path.GetDirectoryName(settingsPath)!;
    public string LogPath => Path.Combine(DirectoryPath, "launch.log");

    public LauncherSettings Read()
    {
        if (!File.Exists(settingsPath))
            return new LauncherSettings { MediaVersion = 3 };

        try
        {
            var settingsJson = File.ReadAllText(settingsPath);
            var value = JsonSerializer.Deserialize<LauncherSettings>(settingsJson, JsonOptions) ?? new LauncherSettings();
            value.Direct3D ??= new LaunchProfile();
            value.Vulkan ??= new LaunchProfile();
            value.Test ??= new LaunchProfile();
            value.Victory ??= new LaunchProfile();
            value.Cgbj ??= new LaunchProfile();
            value.Scarlett ??= new LaunchProfile();
            value.ScarlettLook ??= new LaunchProfile();
            value.MusicFile ??= "";
            value.BackgroundFile ??= "";
            value.ActiveProfile=VodkaProfile.Current;
            value.GameDirectory??="";
            value.CameraKeys=true;
            value.Graphics ??= new();
            if (value.Backdrop is not ("city" or "boulevard" or "keys" or "motel" or "airport" or "cinema"))
                value.Backdrop = "city";
            if (value.Controls is not ("auto" or "keyboard" or "gamepad" or "dualsense")) value.Controls = "auto";
            value.Volume = Math.Clamp(value.Volume, 0, 100);
            if (value.Scene is not ("duo" or "lucia" or "jason")) value.Scene = "duo";
            if (value.MediaVersion < 3)
            {
                value.MusicMode = "file";
                value.MediaVersion = 3;
                value.RequestedRecording = LocalMusic.IsSingle(value.MusicFile);
                if (value.RequestedRecording && value.FileCue == 0) value.FileCue = 65.28;
            }
            if (value.MusicMode is not ("file" or "trailer")) value.MusicMode = "file";
            return value;
        }
        catch (JsonException exception)
        {
            Log("settings_read_error " + exception.Message);
            return new LauncherSettings();
        }
    }

    public void Save(LauncherSettings value)
    {
        Directory.CreateDirectory(DirectoryPath);
        var temporary = settingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value, JsonOptions));
            File.Move(temporary, settingsPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    public void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.AppendAllText(LogPath, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

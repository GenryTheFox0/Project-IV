using System.IO;
using System.Text.Json;

namespace ProjectVI;

public sealed class LauncherSettings
{
    public string GameDirectory { get; set; } = "";
    public string GameLocale { get; set; } = "";
    public int FrameGeneration { get; set; }
    public string Controls { get; set; } = "auto";
    public bool MouseCapture { get; set; } = true;
    public string UiLanguage { get; set; } = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? "ru" : "en";
    public string ClassicMedia { get; set; } = "";
    public string MusicFile { get; set; } = "";
    public string BackgroundFile { get; set; } = "";
    public int Volume { get; set; } = 30;
    public bool MusicEnabled { get; set; } = true;
    public bool ButtonSounds { get; set; } = true;
    public bool LiveBackground { get; set; } = true;
    public string Scene { get; set; } = "duo";
    public bool AutoScenes { get; set; } = true;
    public bool IntroEnabled { get; set; } = true;
    public int MediaVersion { get; set; }
    public string MusicMode { get; set; } = "studio";
    public bool RequestedRecording { get; set; }
    public double YoutubeCue { get; set; } = 65.28;
    public double TrailerCue { get; set; } = 30.22;
    public double FileCue { get; set; }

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
            value.GameDirectory ??= "";
            value.GameLocale ??= "";
            value.ClassicMedia ??= "";
            value.MusicFile ??= "";
            value.BackgroundFile ??= "";
            if (value.FrameGeneration is < 2 or > 6) value.FrameGeneration = 0;
            if (value.Controls is not ("auto" or "keyboard" or "gamepad" or "dualsense")) value.Controls = "auto";
            if (value.UiLanguage is not ("ru" or "en")) value.UiLanguage = "en";
            value.Volume = Math.Clamp(value.Volume, 0, 100);
            if (value.Scene is not ("duo" or "lucia" or "jason")) value.Scene = "duo";
            if (value.MediaVersion < 3)
            {
                value.MusicMode = File.Exists(value.MusicFile) ? "file" : "studio";
                value.MediaVersion = 3;
                value.RequestedRecording = LocalMusic.IsSingle(value.MusicFile);
                if (value.RequestedRecording && value.FileCue == 0) value.FileCue = 65.28;
            }
            if (value.MusicMode != "file" || !File.Exists(value.MusicFile)) value.MusicMode = "studio";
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

using System.IO;
using System.Text.Json;

namespace ProjectVI;

internal sealed class LauncherSettings
{
    public string GameDirectory { get; set; } = "";
    public string GameLocale { get; set; } = "";
    public int FrameGeneration { get; set; }
    public string MusicFile { get; set; } = "";
    public int Volume { get; set; } = 30;
}

internal sealed class LauncherStore(string settingsPath)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string DirectoryPath { get; } = Path.GetDirectoryName(settingsPath)!;
    public string LogPath => Path.Combine(DirectoryPath, "launcher.log");

    public LauncherSettings Read()
    {
        if (!File.Exists(settingsPath)) return new();
        try
        {
            var value = JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(settingsPath)) ?? new();
            value.GameDirectory ??= "";
            value.GameLocale ??= "";
            value.MusicFile ??= "";
            value.Volume = Math.Clamp(value.Volume, 0, 100);
            if (value.FrameGeneration is < 2 or > 6) value.FrameGeneration = 0;
            return value;
        }
        catch (JsonException ex)
        {
            Log("settings_read_error " + ex.Message);
            return new();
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
            if (File.Exists(temporary)) File.Delete(temporary);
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

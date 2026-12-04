using System.IO;

namespace ProjectVI;

internal static class LocalMusic
{
    public static string SidecarDirectory => Path.Combine(AppContext.BaseDirectory, "Music");
    public static bool Playable(string path) => Path.GetExtension(path).ToLowerInvariant() is
        ".mp3" or ".m4a" or ".aac" or ".wav" or ".flac" or ".ogg" or ".opus" or ".mp4" or ".webm";

    public static bool IsSingle(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        return name.Contains("JWxoRY7AFSw", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("flower", StringComparison.OrdinalIgnoreCase) && name.Contains("hurricane", StringComparison.OrdinalIgnoreCase);
    }

    public static string? FindSingle()
    {
        string[] folders = [SidecarDirectory, AppContext.BaseDirectory, Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")];
        foreach (var folder in folders.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(folder)) continue;
            try
            {
                var files = Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly)
                    .Where(file => Playable(file) && IsSingle(file))
                    .OrderByDescending(file => Path.GetFileName(file).Contains("JWxoRY7AFSw", StringComparison.OrdinalIgnoreCase))
                    .ThenBy(file => file, StringComparer.OrdinalIgnoreCase);
                foreach (var file in files)
                {
                    using var stream = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read);
                    if (stream.Length > 4096) return file;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }
}

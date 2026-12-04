using System.IO;

namespace ProjectVI;

internal static class WebFiles
{
    public static string Install(string directory, string classicMedia = "")
    {
        var assembly = typeof(WebFiles).Assembly;
        var version = assembly.ManifestModule.ModuleVersionId.ToString("N");
        if (classicMedia.Length != 0)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(classicMedia);
            version += "-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))[..12];
        }
        var destination = Path.Combine(directory, "cinema", version);
        Directory.CreateDirectory(destination);
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("cinema/", StringComparison.Ordinal)))
        {
            var target = Path.Combine(destination, name["cinema/".Length..].Replace('/', Path.DirectorySeparatorChar));
            using var original = assembly.GetManifestResourceStream(name)!;
            if (File.Exists(target) && new FileInfo(target).Length == original.Length) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var file = File.Create(temporary)) original.CopyTo(file);
                File.Move(temporary, target, true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        if (!File.Exists(Path.Combine(destination, "index.html")))
            throw new FileNotFoundException("Страница лаунчера отсутствует в сборке.");
        foreach (var group in new[] { "media", "cast" })
        {
            var source = Path.Combine(classicMedia, group);
            if (classicMedia.Length == 0 || !Directory.Exists(source)) continue;
            var target = Path.Combine(destination, group);
            Directory.CreateDirectory(target);
            foreach (var file in Directory.EnumerateFiles(source))
            {
                if (Path.GetExtension(file).ToLowerInvariant() is not (".png" or ".jpg" or ".webm" or ".mp4")) continue;
                var name = Path.GetFileName(file);
                if (name is "avatar.png" or "cover.png" or "launch-trailer.webm") continue;
                var output = Path.Combine(target, name);
                var original = new FileInfo(file);
                if (!File.Exists(output) || new FileInfo(output).Length != original.Length)
                    File.Copy(file, output, overwrite: true);
            }
        }
        return destination;
    }
}

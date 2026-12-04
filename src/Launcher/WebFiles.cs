using System.IO;

namespace ProjectVI;

internal static class WebFiles
{
    public static string Install(string directory)
    {
        var assembly = typeof(WebFiles).Assembly;
        var destination = Path.Combine(directory, "cinema", assembly.ManifestModule.ModuleVersionId.ToString("N"));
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
        return destination;
    }
}

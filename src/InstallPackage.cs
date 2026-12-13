using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

internal enum InstallKind { New, Empty, Update }
internal enum InstallPhase { Download, Verify, Extract, Apply }

internal sealed class InstallProgress
{
    internal readonly InstallPhase Phase;
    internal readonly int Percent;
    internal readonly string File;
    internal readonly long DoneBytes;
    internal readonly long TotalBytes;

    internal InstallProgress(InstallPhase phase, int percent, string file = "", long doneBytes = 0, long totalBytes = 0)
    {
        Phase = phase;
        Percent = percent;
        File = file;
        DoneBytes = doneBytes;
        TotalBytes = totalBytes;
    }
}

internal sealed class InstallDestination
{
    internal readonly string Path;
    internal readonly InstallKind Kind;
    internal readonly long? Available;
    internal readonly long Required;

    internal InstallDestination(string path, InstallKind kind, long? available, long required)
    {
        Path = path;
        Kind = kind;
        Available = available;
        Required = required;
    }
}

internal sealed class InstallResult
{
    internal readonly string Destination;
    internal readonly string Backup;
    internal readonly string SettingsWarning;
    internal string Launcher { get { return Path.Combine(Destination, InstallPackage.LauncherFile); } }

    internal InstallResult(string destination, string backup, string settingsWarning)
    {
        Destination = destination;
        Backup = backup;
        SettingsWarning = settingsWarning;
    }
}

internal sealed class InstallPackage
{
    internal const string LauncherFile = "Project IV.exe";
    private const string RuntimeFile = "Runtime\\vodka.exe";
    private const string LegacyRuntime = "Runtime\\victory.exe";
    private const string Marker = ".project-iv-installed";
    private static readonly string[] Preserved = { "State", "Music" };
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
    private readonly string _sha256;
    internal readonly string Version;
    internal readonly long Size;
    internal readonly long DownloadSize;
    internal readonly string ArchiveName;
    internal readonly Uri DownloadUri;
    internal string AdjacentArchive { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ArchiveName); } }

    internal InstallPackage()
    {
        string[] manifest;
        using (var reader = new StreamReader(OpenResource("ProjectIV.Package")))
            manifest = reader.ReadToEnd().Trim().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        long packed, expanded;
        Uri uri;
        if (manifest.Length != 6 || manifest[1].Length != 64 || manifest[2] != Path.GetFileName(manifest[2]) ||
            !Int64.TryParse(manifest[3], NumberStyles.None, CultureInfo.InvariantCulture, out packed) || packed <= 0 ||
            !Int64.TryParse(manifest[4], NumberStyles.None, CultureInfo.InvariantCulture, out expanded) || expanded <= 0 ||
            !Uri.TryCreate(manifest[5], UriKind.Absolute, out uri) || (uri.Scheme != "https" && !(uri.IsLoopback && uri.Scheme == "http")))
            throw new InvalidDataException("Invalid Project IV package manifest.");
        Version = manifest[0];
        _sha256 = manifest[1];
        ArchiveName = manifest[2];
        DownloadSize = packed;
        Size = expanded;
        DownloadUri = uri;
    }

    internal string LocalArchive(string selected, bool forceOnline)
    {
        if (!String.IsNullOrEmpty(selected)) return Path.GetFullPath(selected);
        return !forceOnline && File.Exists(AdjacentArchive) ? AdjacentArchive : "";
    }

    internal static Stream OpenResource(string name)
    {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream == null) throw new InvalidDataException("Missing setup resource: " + name);
        return stream;
    }

    internal InstallDestination Inspect(string input, bool english, bool download = false)
    {
        var target = AbsoluteFolder(input);
        var parent = Path.GetDirectoryName(target);
        if (String.IsNullOrEmpty(parent))
            throw new IOException(L(english, "Выбери папку на диске для Project IV.", "Choose a folder for Project IV on a drive."));
        if (File.Exists(target) || IsGameFolder(target))
            throw new IOException(L(english, "Укажи отдельную папку программы Project IV.", "Choose a separate folder for the Project IV program."));

        var kind = InstallKind.New;
        if (Directory.Exists(target))
        {
            if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0)
                throw new IOException(L(english, "Выбери фактическую папку установки, на которую ведёт ссылка.",
                    "Select the actual installation folder instead of its link."));
            if (!Directory.EnumerateFileSystemEntries(target).Any()) kind = InstallKind.Empty;
            else if (IsProjectIv(target)) kind = InstallKind.Update;
            else throw new IOException(L(english, "Выбери пустую папку или папку установленного Project IV.",
                "Choose an empty folder or an existing Project IV installation."));
        }
        long? free = AvailableBytes(parent);
        long required = Size + (download ? PayloadDownload.Remaining(DownloadFolder(target), ArchiveName, DownloadSize) : 0);
        if (free.HasValue && free.Value < required)
            throw new IOException(L(english, "На диске недостаточно места для распаковки.", "There is not enough space to unpack the release."));
        return new InstallDestination(target, kind, free, required);
    }

    private static string AbsoluteFolder(string input)
    {
        var value = input.Trim().Trim('"');
        if (value.Length == 0) throw new ArgumentException("Укажи папку. Enter a folder path.");
        var path = Path.GetFullPath(value);
        return path.Length > Path.GetPathRoot(path).Length ? path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : path;
    }

    internal static string GameFolder(string input, bool english, bool lookInside)
    {
        if (String.IsNullOrWhiteSpace(input)) return "";
        var folder = AbsoluteFolder(input);
        if (IsGameFolder(folder)) return folder;
        if (lookInside && Directory.Exists(folder))
        {
            var matches = Directory.EnumerateDirectories(folder).Where(IsGameFolder).Take(2).ToArray();
            if (matches.Length == 1) return matches[0];
        }
        throw new IOException(L(english, "Нужна папка с game_scarlett_master.exe и appdata0.rpf.",
            "Choose the folder containing game_scarlett_master.exe and appdata0.rpf."));
    }

    private static bool IsGameFolder(string folder)
    {
        return File.Exists(Path.Combine(folder, "game_scarlett_master.exe")) && File.Exists(Path.Combine(folder, "appdata0.rpf"));
    }

    private static bool IsProjectIv(string folder)
    {
        return File.Exists(Path.Combine(folder, LauncherFile)) && (File.Exists(Path.Combine(folder, RuntimeFile)) || File.Exists(Path.Combine(folder, LegacyRuntime))) &&
            (File.Exists(Path.Combine(folder, Marker)) ||
             (File.Exists(Path.Combine(folder, "ProjectIV.ico")) && File.Exists(Path.Combine(folder, "Runtime", "bindings.ini"))));
    }

    private static long? AvailableBytes(string folder)
    {
        try { return new DriveInfo(Path.GetPathRoot(folder)).AvailableFreeSpace; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
    }

    internal InstallResult Install(string input, string game, bool english, CancellationToken cancellation, IProgress<InstallProgress> progress,
                                   string selectedArchive = "", bool forceOnline = false)
    {
        string archivePath = LocalArchive(selectedArchive, forceOnline);
        bool download = archivePath.Length == 0;
        var plan = Inspect(input, english, download);
        game = GameFolder(game, english, false);
        var parent = Path.GetDirectoryName(plan.Path);
        Directory.CreateDirectory(parent);
        var lockPath = Path.Combine(parent, "." + Path.GetFileName(plan.Path) + ".project-iv-setup.lock");
        using (new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose))
        {
            plan = Inspect(plan.Path, english, download);
            var staging = Path.Combine(parent, ".project-iv-stage-" + Guid.NewGuid().ToString("N"));
            var backup = "";
            var retainStaging = false;
            Directory.CreateDirectory(staging);
            try
            {
                if (download)
                {
                    archivePath = PayloadDownload.Fetch(DownloadUri, DownloadFolder(plan.Path), ArchiveName, DownloadSize, cancellation, progress);
                }
                try { Extract(archivePath, staging, english, cancellation, progress); }
                catch (PackageVerificationException)
                {
                    if (download) File.Delete(archivePath);
                    throw;
                }
                File.WriteAllText(Path.Combine(staging, Marker), Version, Utf8);
                cancellation.ThrowIfCancellationRequested();
                Report(progress, new InstallProgress(InstallPhase.Apply, 100));

                if (plan.Kind == InstallKind.Update)
                {
                    RequireClosed(plan.Path, english);
                    backup = plan.Path + ".previous-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                    Directory.Move(plan.Path, backup);
                    TransferPersonalFolders(backup, staging);
                }
                else if (plan.Kind == InstallKind.Empty) Directory.Delete(plan.Path, false);

                Directory.Move(staging, plan.Path);
            }
            catch
            {
                if (backup.Length > 0 && Directory.Exists(backup))
                {
                    try
                    {
                        TransferPersonalFolders(staging, backup);
                        Directory.Move(backup, plan.Path);
                    }
                    catch (Exception error)
                    {
                        retainStaging = true;
                        throw new IOException(L(english, "Восстановление прервалось. Файлы остались в папках ",
                            "Rollback stopped. The files are still in ") + backup + " / " + staging, error);
                    }
                }
                else if (plan.Kind == InstallKind.Empty && !Directory.Exists(plan.Path)) Directory.CreateDirectory(plan.Path);
                throw;
            }
            finally
            {
                if (!retainStaging && Directory.Exists(staging)) Directory.Delete(staging, true);
            }

            string warning = "";
            try { WriteSettings(plan.Path, game, english); }
            catch (Exception error)
            {
                if (!(error is IOException || error is InvalidDataException || error is UnauthorizedAccessException ||
                      error is ArgumentException || error is InvalidOperationException)) throw;
                warning = L(english, "Установка готова. Укажи папку Xbox в лаунчере.",
                    "Installation is complete. Select the Xbox folder in the launcher.");
            }
            return new InstallResult(plan.Path, backup, warning);
        }
    }

    private void Extract(string archivePath, string target, bool english, CancellationToken cancellation, IProgress<InstallProgress> progress)
    {
        Report(progress, new InstallProgress(InstallPhase.Verify, 0));
        var prefix = target + Path.DirectorySeparatorChar;
        using (var payload = File.OpenRead(archivePath))
        {
            if (payload.Length != DownloadSize) throw VerificationError(english);
            using (var digest = SHA256.Create())
            {
                var actual = BitConverter.ToString(digest.ComputeHash(payload)).Replace("-", "");
                if (!String.Equals(actual, _sha256, StringComparison.OrdinalIgnoreCase))
                    throw VerificationError(english);
            }
            payload.Position = 0;
            using (var archive = new ZipArchive(payload, ZipArchiveMode.Read))
            {
                var buffer = new byte[1024 * 1024];
                long extracted = 0;
                int lastPercent = -1;
                foreach (var entry in archive.Entries)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var file = Path.GetFullPath(Path.Combine(target, entry.FullName));
                    if (!file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || entry.FullName.Contains(":"))
                        throw new InvalidDataException("Invalid path in Project IV package.");
                    if (entry.Name.Length == 0)
                    {
                        Directory.CreateDirectory(file);
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    using (var source = entry.Open())
                    using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        int count;
                        while ((count = source.Read(buffer, 0, buffer.Length)) != 0)
                        {
                            cancellation.ThrowIfCancellationRequested();
                            output.Write(buffer, 0, count);
                            extracted += count;
                            var percent = (int)(extracted * 100 / Math.Max(1L, Size));
                            if (percent == lastPercent) continue;
                            lastPercent = percent;
                            Report(progress, new InstallProgress(InstallPhase.Extract, percent, entry.Name));
                        }
                    }
                }
            }
        }

        if (!File.Exists(Path.Combine(target, LauncherFile)) || !File.Exists(Path.Combine(target, RuntimeFile))
            || !File.Exists(Path.Combine(target, "Project IV Mods.exe"))
            || !File.Exists(Path.Combine(target, "Project IV Line.exe"))
            || !File.Exists(Path.Combine(target, "Achievements 2.1","Project IV Achievements.exe"))
            || !File.Exists(Path.Combine(target, "Achievements 2.1","Assets", "catalog.txt")) || !File.Exists(Path.Combine(target, "Runtime", "bindings.ini"))
            || !Directory.Exists(Path.Combine(target, "Runtime", "shader-replace")))
            throw new InvalidDataException("The package must contain the launcher and runtime.");
    }

    private static PackageVerificationException VerificationError(bool english)
    {
        return new PackageVerificationException(L(english, "Неверная контрольная сумма ZIP. Выбери пакет этой версии или запусти скачивание.",
            "ZIP checksum mismatch. Choose the package for this version or download it again."));
    }

    private static string DownloadFolder(string target)
    {
        return Path.Combine(Path.GetDirectoryName(target), "." + Path.GetFileName(target) + ".project-iv-downloads");
    }

    private static void RequireClosed(string target, bool english)
    {
        foreach (var name in new[] { LauncherFile, RuntimeFile, LegacyRuntime, "Project IV Mods.exe", "Project IV Line.exe", "Achievements 2.1\\Project IV Achievements.exe" })
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(name)))
        using (process)
        {
            string path;
            try { path = process.MainModule.FileName; }
            catch (Win32Exception) { continue; }
            catch (InvalidOperationException) { continue; }
            if (String.Equals(path, Path.Combine(target, name), StringComparison.OrdinalIgnoreCase))
                throw new IOException(L(english, "Закрой эту установленную версию Project IV и повтори обновление.",
                    "Close this installation of Project IV and retry the update."));
        }
    }

    private static void TransferPersonalFolders(string from, string to)
    {
        foreach (var name in Preserved)
        {
            var source = Path.Combine(from, name);
            if (Directory.Exists(source)) Directory.Move(source, Path.Combine(to, name));
        }
    }

    private static void WriteSettings(string target, string game, bool english)
    {
        var directory = Path.Combine(target, "State");
        var file = Path.Combine(directory, "launcher.json");
        
        Directory.CreateDirectory(directory);
        var json = new JavaScriptSerializer();
        var settings = File.Exists(file)
            ? json.Deserialize<Dictionary<string, object>>(File.ReadAllText(file))
            : new Dictionary<string, object> { { "UiLanguage", english ? "en" : "ru" } };
        if (settings == null) throw new InvalidDataException("Invalid launcher settings.");
        settings["SetupLanguage"] = SetupLanguage.Code;
        settings["UiLanguage"] = english ? "en" : "ru";
        if (game.Length > 0) settings["GameDirectory"] = game;
        var temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, json.Serialize(settings), Utf8);
            if (File.Exists(file)) File.Replace(temporary, file, null);
            else File.Move(temporary, file);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static void Report(IProgress<InstallProgress> progress, InstallProgress value)
    {
        if (progress != null) progress.Report(value);
    }

    internal static string L(bool english, string russian, string translation)
    {
        return SetupLanguage.Translate(english,russian,translation);
    }
}

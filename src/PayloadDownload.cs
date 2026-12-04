using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;

internal sealed class PackageVerificationException : IOException
{
    internal PackageVerificationException(string message) : base(message) { }
}

internal static class PayloadDownload
{
    internal static long Remaining(string directory, string name, long size)
    {
        var archive = new FileInfo(Path.Combine(directory, name));
        if (archive.Exists && archive.Length == size) return 0;
        var partial = new FileInfo(archive.FullName + ".part");
        return partial.Exists && partial.Length <= size ? size - partial.Length : size;
    }

    internal static string Fetch(Uri uri, string directory, string name, long size, CancellationToken cancel,
                                 IProgress<InstallProgress> progress)
    {
        Directory.CreateDirectory(directory);
        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Choose an installation folder with a local download cache.");
        var archive = Path.Combine(directory, name);
        var partial = archive + ".part";
        if (File.Exists(archive) && new FileInfo(archive).Length == size) return archive;
        if (File.Exists(archive)) File.Delete(archive);

        long offset = File.Exists(partial) ? new FileInfo(partial).Length : 0;
        if (offset > size) offset = 0;
        if (offset != size)
        {
            try { DownloadWithHttpClient(uri, partial, name, size, offset, cancel, progress); }
            catch (HttpRequestException)
            {
                var curl = Path.Combine(Environment.SystemDirectory, "curl.exe");
                if (uri.Scheme != Uri.UriSchemeHttps || !File.Exists(curl)) throw;
                cancel.ThrowIfCancellationRequested();
                DownloadWithWindowsTool(curl, uri, partial, name, size, cancel, progress);
            }
        }

        cancel.ThrowIfCancellationRequested();
        if (new FileInfo(partial).Length != size) throw new IOException("Download incomplete. Retry to resume it.");
        File.Move(partial, archive);
        return archive;
    }

    private static void DownloadWithHttpClient(Uri uri, string partial, string name, long size, long offset,
                                               CancellationToken cancel, IProgress<InstallProgress> progress)
    {
        // The standalone Framework build uses the Windows TLS policy for HTTPS.
        if (uri.Scheme == Uri.UriSchemeHttps) ServicePointManager.SecurityProtocol = SecurityProtocolType.SystemDefault;
        using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(45) })
        using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
        {
            request.Headers.UserAgent.ParseAdd("Project-IV-Setup/0.1");
            if (offset != 0) request.Headers.Range = new RangeHeaderValue(offset, null);
            Report(progress, name, offset, size);

            using (var response = client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel).GetAwaiter().GetResult())
            {
                response.EnsureSuccessStatusCode();
                if (response.StatusCode == HttpStatusCode.PartialContent)
                {
                    var range = response.Content.Headers.ContentRange;
                    if (range == null || range.From != offset || range.To != size - 1 || range.Length != size)
                        throw new IOException("The download server returned an unexpected byte range.");
                }
                else if (response.StatusCode == HttpStatusCode.OK) offset = 0;
                else throw new IOException("The download server returned unexpected content.");

                var length = response.Content.Headers.ContentLength;
                if (length.HasValue && length.Value != size - offset)
                    throw new IOException("The download size differs from the release package.");

                using (var source = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                using (var target = new FileStream(partial, offset == 0 ? FileMode.Create : FileMode.Append, FileAccess.Write, FileShare.Read))
                {
                    if (target.Position != offset) throw new IOException("The partial download changed. Try again.");
                    var buffer = new byte[128 * 1024];
                    var done = offset;
                    var lastPercent = -1;
                    while (done < size)
                    {
                        int count;
                        using (var readTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancel))
                        {
                            readTimeout.CancelAfter(TimeSpan.FromSeconds(35));
                            try
                            {
                                count = source.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, size - done), readTimeout.Token).GetAwaiter().GetResult();
                            }
                            catch (OperationCanceledException)
                            {
                                cancel.ThrowIfCancellationRequested();
                                throw new IOException("The download stalled. Retry to resume it.");
                            }
                        }
                        if (count == 0) throw new IOException("The connection ended early. Retry to resume the download.");
                        target.Write(buffer, 0, count);
                        done += count;
                        var percent = (int)(done * 100 / size);
                        if (percent == lastPercent) continue;
                        lastPercent = percent;
                        Report(progress, name, done, size);
                    }
                }
            }
        }
    }

    private static void DownloadWithWindowsTool(string curl, Uri uri, string partial, string name, long size,
                                                 CancellationToken cancel, IProgress<InstallProgress> progress)
    {
        var existing = new FileInfo(partial);
        long offset = existing.Exists ? existing.Length : 0;
        if (offset == size) return;
        bool resume = offset > 0 && offset < size;
        int exit = RunWindowsDownload(curl, uri, partial, name, size, resume, cancel, progress);
        if (resume && exit == 33) exit = RunWindowsDownload(curl, uri, partial, name, size, false, cancel, progress);
        if (exit != 0)
            throw new IOException("GitHub download failed (Windows curl code " + exit + "). Retry to resume it.");
    }

    private static int RunWindowsDownload(string curl, Uri uri, string partial, string name, long size, bool resume,
                                          CancellationToken cancel, IProgress<InstallProgress> progress)
    {
        var arguments = "--disable --fail --location --silent --show-error --proto \"=https\" --proto-redir \"=https\"" +
            " --connect-timeout 15 --speed-limit 1024 --speed-time 45";
        var systemProxy = WebRequest.GetSystemWebProxy();
        if (!systemProxy.IsBypassed(uri))
        {
            var proxy = systemProxy.GetProxy(uri);
            if (proxy != null && proxy != uri)
                arguments += " --proxy \"" + proxy.GetComponents(UriComponents.SchemeAndServer, UriFormat.UriEscaped) + "\"";
        }
        if (resume) arguments += " --continue-at -";
        arguments += " --output \"" + partial + "\" \"" + uri.AbsoluteUri + "\"";

        using (var child = Process.Start(new ProcessStartInfo(curl, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        }))
        {
            if (child == null) throw new IOException("The Windows downloader did not start.");
            var drain = child.StandardError.ReadToEndAsync();
            while (!child.WaitForExit(200))
            {
                if (cancel.IsCancellationRequested)
                {
                    try { child.Kill(); } catch (InvalidOperationException) { }
                    child.WaitForExit();
                    cancel.ThrowIfCancellationRequested();
                }
                var file = new FileInfo(partial);
                if (file.Exists) Report(progress, name, Math.Min(size, file.Length), size);
            }
            drain.GetAwaiter().GetResult();
            cancel.ThrowIfCancellationRequested();
            return child.ExitCode;
        }
    }

    private static void Report(IProgress<InstallProgress> progress, string name, long done, long total)
    {
        if (progress != null) progress.Report(new InstallProgress(InstallPhase.Download, (int)(done * 100 / total), name, done, total));
    }
}

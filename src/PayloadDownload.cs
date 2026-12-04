using System;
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

        cancel.ThrowIfCancellationRequested();
        File.Move(partial, archive);
        return archive;
    }

    private static void Report(IProgress<InstallProgress> progress, string name, long done, long total)
    {
        if (progress != null) progress.Report(new InstallProgress(InstallPhase.Download, (int)(done * 100 / total), name, done, total));
    }
}

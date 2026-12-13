namespace ProjectVI;

/// Only the last lines are kept in memory. The UI requests deltas while visible.
internal sealed class SessionConsole
{
    private const int Capacity = 600;
    private readonly Queue<Line> lines = new(Capacity);
    private long sequence;

    private record Line(long Id, string Time, string Kind, string Text);

    public void Add(string text, string? kind = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        kind ??= text.Contains("ERROR", StringComparison.OrdinalIgnoreCase) || text.Contains("panic", StringComparison.OrdinalIgnoreCase)
            ? "error" : text.Contains("WARN", StringComparison.OrdinalIgnoreCase) ? "warn" : "info";
        var line = text.Trim();
        if (line.Length > 2400) line = line[..2400] + "…";
        lock (lines)
        {
            if (lines.Count >= Capacity) lines.Dequeue();
            lines.Enqueue(new Line(++sequence, DateTime.Now.ToString("HH:mm:ss"), kind, line));
        }
    }

    public object? Since(long after)
    {
        lock (lines)
        {
            if (after >= sequence) return null;
            return new
            {
                type = "consoleLines",
                cursor = sequence,
                lines = lines.Where(row => row.Id > after).Select(row => new
                {
                    time = row.Time, kind = row.Kind, text = row.Text
                }).ToArray()
            };
        }
    }
}

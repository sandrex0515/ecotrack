namespace PowerUsageTrayApp;

/// <summary>One row in the idle-apps list UI.</summary>
public sealed class IdleAppListItem
{
    public int Index { get; init; }
    public string ProcessName { get; init; } = "";
    public string WindowTitle { get; init; } = "";
    public string IdleTimeDisplay { get; init; } = "";

    /// <summary>
    /// Formats a TimeSpan into a human-readable string (e.g., "1h 23m", "45m", "5m 30s").
    /// </summary>
    public static string FormatIdleTime(TimeSpan idleTime)
    {
        if (idleTime.TotalHours >= 1)
        {
            return $"{(int)idleTime.TotalHours}h {idleTime.Minutes}m";
        }
        else if (idleTime.TotalMinutes >= 1)
        {
            return $"{(int)idleTime.TotalMinutes}m {idleTime.Seconds}s";
        }
        else
        {
            return $"{(int)idleTime.TotalSeconds}s";
        }
    }

    /// <summary>Parses scanner lines formatted as <c>ProcessName (window title)</c>.</summary>
    public static IdleAppListItem FromScanLine(string line, int oneBasedIndex, TimeSpan idleTime)
    {
        string proc;
        string title;
        int open = line.IndexOf(" (", StringComparison.Ordinal);
        if (open <= 0)
        {
            proc = line.Trim();
            title = string.Empty;
        }
        else
        {
            proc = line[..open].Trim();
            string tail = line[(open + 2)..];
            if (tail.Length > 0 && tail[^1] == ')')
            {
                tail = tail[..^1];
            }

            title = tail.Trim();
        }

        return new IdleAppListItem
        {
            Index = oneBasedIndex,
            ProcessName = proc,
            WindowTitle = title,
            IdleTimeDisplay = FormatIdleTime(idleTime)
        };
    }
}

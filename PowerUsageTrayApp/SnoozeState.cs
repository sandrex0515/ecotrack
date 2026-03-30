namespace PowerUsageTrayApp;

/// <summary>
/// Suppresses idle energy warnings until the chosen snooze duration expires.
/// </summary>
public static class SnoozeState
{
    private static readonly object Lock = new();
    private static DateTime? _snoozeUntilUtc;

    public static void Snooze(TimeSpan duration)
    {
        lock (Lock)
        {
            _snoozeUntilUtc = DateTime.UtcNow.Add(duration);
        }
    }

    public static bool IsSnoozed()
    {
        lock (Lock)
        {
            if (_snoozeUntilUtc == null)
            {
                return false;
            }

            if (DateTime.UtcNow >= _snoozeUntilUtc.Value)
            {
                _snoozeUntilUtc = null;
                return false;
            }

            return true;
        }
    }

    /// <summary>For UI / debugging.</summary>
    public static DateTime? SnoozeUntilUtc
    {
        get
        {
            lock (Lock)
            {
                return _snoozeUntilUtc;
            }
        }
    }
}

using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace PowerUsageTrayApp;

/// <summary>
/// Detects user idle time and non-foreground windowed applications that may still consume power.
/// </summary>
public static class IdleApplicationScanner
{
    public sealed record ScanResult(TimeSpan UserIdleTime, IReadOnlyList<string> BackgroundApps);

    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;

    public static ScanResult Scan()
    {
        TimeSpan idle = GetUserIdleTime();
        uint foregroundPid = GetForegroundProcessId();
        var seen = new HashSet<(uint Pid, string Label)>();

        EnumWindows(
            (hWnd, _) =>
            {
                if (hWnd == IntPtr.Zero || !IsWindowVisible(hWnd))
                {
                    return true;
                }

                if (GetWindow(hWnd, GwOwner) != IntPtr.Zero)
                {
                    return true;
                }

                int exStyle = GetWindowLong(hWnd, GwlExStyle);
                if ((exStyle & WsExToolWindow) != 0)
                {
                    return true;
                }

                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid == 0 || pid == foregroundPid)
                {
                    return true;
                }

                string title = GetWindowTitle(hWnd);
                if (string.IsNullOrWhiteSpace(title))
                {
                    return true;
                }

                try
                {
                    using Process proc = Process.GetProcessById((int)pid);
                    string name = proc.ProcessName;
                    if (ShouldSkipProcess(name))
                    {
                        return true;
                    }

                    string label = $"{name} ({Truncate(title, 48)})";
                    seen.Add((pid, label));
                }
                catch
                {
                    // ignore processes we cannot open
                }

                return true;
            },
            IntPtr.Zero);

        List<string> list = seen.Select(s => s.Label).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
        return new ScanResult(idle, list);
    }

    /// <summary>
    /// Whether the hourly check should notify the user (reduces noise while they are actively working).
    /// </summary>
    public static bool ShouldWarn(ScanResult result)
    {
        if (result.BackgroundApps.Count == 0)
        {
            return false;
        }

        if (result.BackgroundApps.Count >= 3)
        {
            return true;
        }

        return result.UserIdleTime.TotalMinutes >= 2;
    }

    private static string Truncate(string s, int maxLen)
    {
        if (s.Length <= maxLen)
        {
            return s;
        }

        return s[..(maxLen - 1)] + "…";
    }

    private static bool ShouldSkipProcess(string processName)
    {
        string n = processName.ToLowerInvariant();
        return n is "explorer"
            or "dwm"
            or "shellexperiencehost"
            or "searchhost"
            or "startmenuexperiencehost"
            or "textinputhost"
            or "systemsettings"
            or "lockapp"
            or "ctfmon"
            or "taskhostw"
            or "runtimebroker"
            or "shellhost"
            or "searchapp"
            or "shelldesktop"
            or "powerusagetrayapp";
    }

    private static TimeSpan GetUserIdleTime()
    {
        var lii = new LastInputInfo { CbSize = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref lii))
        {
            return TimeSpan.Zero;
        }

        uint idleMs = (uint)Environment.TickCount - lii.DwTime;
        return TimeSpan.FromMilliseconds(idleMs);
    }

    private static uint GetForegroundProcessId()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero)
        {
            return 0;
        }

        GetWindowThreadProcessId(fg, out uint pid);
        return pid;
    }

    private static string GetWindowTitle(IntPtr hWnd)
    {
        int len = GetWindowTextLength(hWnd);
        if (len <= 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(len + 1);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString().Trim();
    }

    private const int GwOwner = 4;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint CbSize;
        public uint DwTime;
    }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInputInfo plii);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    private static int GetWindowLong(IntPtr hWnd, int nIndex)
    {
        return IntPtr.Size == 8
            ? (int)GetWindowLongPtr64(hWnd, nIndex)
            : GetWindowLong32(hWnd, nIndex);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);
}

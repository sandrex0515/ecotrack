using System;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Timers;

namespace PowerUsageTrayApp
{
    public static class TrayIconManager
    {
        /// <summary>TESTING: 15 seconds. For production, set to 1 hour (e.g. TimeSpan.FromHours(1)).</summary>
        private static readonly TimeSpan IdleCheckInterval = TimeSpan.FromSeconds(15);

        private static NotifyIcon? trayIcon;
        private static System.Timers.Timer? powerTrayTimer;
        private static System.Timers.Timer? idleCheckTimer;
        private static Icon? normalIcon;
        private static Icon? warningIcon;
        private static DateTime _lastIdleHistoryUtc = DateTime.MinValue;

        public static void InitializeTrayIcon()
        {
            normalIcon = new Icon("Resources/tree.ico");
            warningIcon = new Icon("Resources/dead-wood.ico");

            trayIcon = new NotifyIcon
            {
                Icon = normalIcon,
                Visible = true,
                Text = "EcoFootprint Desk"
            };

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Open", null, (s, e) => App.OpenMainWindow());
            menu.Items.Add("View History", null, (s, e) => App.OpenHistoryWindow());
            menu.Items.Add("Exit", null, (s, e) => Application.Exit());
            trayIcon.ContextMenuStrip = menu;

            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    App.OpenMainWindow();
                }
            };

            powerTrayTimer = new System.Timers.Timer(15000);
            powerTrayTimer.Elapsed += (_, _) => UpdatePowerTrayState();
            powerTrayTimer.Start();

            idleCheckTimer = new System.Timers.Timer(IdleCheckInterval.TotalMilliseconds);
            idleCheckTimer.Elapsed += (_, _) => RunIdleAppCheck();
            idleCheckTimer.Start();

            UpdatePowerTrayState();
        }

        /// <summary>
        /// Hourly (and on startup): scan for background/idle applications and notify when appropriate.
        /// </summary>
        public static void RunIdleAppCheck()
        {
            if (SnoozeState.IsSnoozed())
            {
                return;
            }

            IdleApplicationScanner.ScanResult scan = IdleApplicationScanner.Scan();
            bool warn = IdleApplicationScanner.ShouldWarn(scan);

            AppendIdleHistoryThrottled(
                new IdleScanRecord
                {
                    Timestamp = DateTime.Now,
                    UserIdleMinutes = (int)Math.Round(scan.UserIdleTime.TotalMinutes),
                    Apps = scan.BackgroundApps.ToList(),
                    WarningShown = warn
                },
                warn);

            if (!warn)
            {
                return;
            }

            string intro =
                "Warning: some applications are in the background or look unused and may waste energy. Consider closing what you don't need.";

            string detail = scan.BackgroundApps.Count == 0
                ? string.Empty
                : string.Join(Environment.NewLine, scan.BackgroundApps.Take(12));
            if (scan.BackgroundApps.Count > 12)
            {
                detail += Environment.NewLine + $"… and {scan.BackgroundApps.Count - 12} more (open the app for the full list).";
            }

            string balloon = $"{intro}{Environment.NewLine}{Environment.NewLine}{detail}";
            if (balloon.Length > 1020)
            {
                balloon = balloon[..1017] + "…";
            }

            ShowWarningNotification(balloon);

            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                if (trayIcon != null && warningIcon != null && normalIcon != null)
                {
                    trayIcon.Icon = warningIcon;
                }

                App.OpenMainWindow(requiresSnoozeDismissal: true);
            });
        }

        /// <summary>
        /// With a 15s test interval, avoid flooding history unless there is a warning or a minute has passed.
        /// </summary>
        private static void AppendIdleHistoryThrottled(IdleScanRecord record, bool warn)
        {
            DateTime now = DateTime.UtcNow;
            if (!warn && (now - _lastIdleHistoryUtc).TotalSeconds < 60)
            {
                return;
            }

            _lastIdleHistoryUtc = now;
            IdleScanHistoryStorage.Append(record);
        }

        public static void UpdatePowerTrayState()
        {
            PowerStatus powerStatus = SystemInformation.PowerStatus;
            bool isPluggedIn = powerStatus.PowerLineStatus == PowerLineStatus.Online;
            bool isFullyCharged = powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.High);
            bool hasBattery = !powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.NoSystemBattery);

            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                if (trayIcon == null || normalIcon == null || warningIcon == null)
                {
                    return;
                }

                if (hasBattery && isFullyCharged && isPluggedIn)
                {
                    trayIcon.Icon = warningIcon;
                    App.OpenMainWindow();
                }
                else
                {
                    trayIcon.Icon = normalIcon;
                    App.HideMainWindow();
                }
            });
        }

        public static void ShowNotification(string message)
        {
            trayIcon?.ShowBalloonTip(5000, "EcoFootprint Desk", message, ToolTipIcon.Info);
        }

        public static void ShowWarningNotification(string message)
        {
            trayIcon?.ShowBalloonTip(10000, "Idle apps — energy warning", message, ToolTipIcon.Warning);
        }

        /// <summary>
        /// Refreshes main window content from a fresh local scan (no network).
        /// </summary>
        public static IdleApplicationScanner.ScanResult GetLatestScanForDisplay()
        {
            return IdleApplicationScanner.Scan();
        }
    }
}

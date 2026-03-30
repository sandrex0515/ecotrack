using System.Linq;
using System.Windows;
using System.Windows.Forms;
using Application = System.Windows.Application;

namespace PowerUsageTrayApp
{
    public partial class App : Application
    {
        private System.Timers.Timer? _powerCheckTimer;
        private bool _lastPluggedState;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            TrayIconManager.InitializeTrayIcon();

            _powerCheckTimer = new System.Timers.Timer(10000);
            _powerCheckTimer.Elapsed += CheckPowerStatus;
            _powerCheckTimer.Start();

            CheckPowerStatus(null, null);
        }

        private void CheckPowerStatus(object? sender, EventArgs? e)
        {
            PowerStatus powerStatus = SystemInformation.PowerStatus;
            bool isPluggedIn = powerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
            bool hasBattery = !powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.NoSystemBattery);

            if (!hasBattery)
            {
                if (isPluggedIn && !_lastPluggedState)
                {
                    TrayIconManager.ShowNotification("Your PC is plugged in. Consider unplugging if not needed.");
                }
            }
            else
            {
                bool isFullyCharged = powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.High);
                if (isPluggedIn && isFullyCharged)
                {
                    TrayIconManager.ShowNotification("Your laptop is fully charged. Unplug the charger to save energy.");
                }
            }

            TrayIconManager.UpdatePowerTrayState();

            _lastPluggedState = isPluggedIn;
        }

        /// <summary>Opens the main popup for casual viewing (tray, etc.). User is not forced to snooze.</summary>
        public static void OpenMainWindow()
        {
            OpenMainWindow(requiresSnoozeDismissal: false);
        }

        /// <summary>
        /// Opens the main popup. When <paramref name="requiresSnoozeDismissal"/> is true (idle energy warning),
        /// the window stays until snooze is chosen or the maximum display time elapses.
        /// </summary>
        public static void OpenMainWindow(bool requiresSnoozeDismissal)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                MainWindow window = GetOrCreateMainWindow();
                if (requiresSnoozeDismissal)
                {
                    window.BeginEnergyWarningPresentation();
                }

                window.Show();
                window.Activate();
            });
        }

        private static MainWindow GetOrCreateMainWindow()
        {
            MainWindow? existing = System.Windows.Application.Current.Windows.OfType<MainWindow>().FirstOrDefault();
            if (existing != null)
            {
                return existing;
            }

            return new MainWindow
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = SystemParameters.WorkArea.Right - 420,
                Top = SystemParameters.WorkArea.Bottom - 520
            };
        }

        public static void HideMainWindow()
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                MainWindow? mw = System.Windows.Application.Current.Windows.OfType<MainWindow>().FirstOrDefault();
                if (mw == null)
                {
                    return;
                }

                if (!mw.CanAutoHide())
                {
                    return;
                }

                mw.Hide();
            });
        }

        public static void OpenHistoryWindow()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (Application.Current.Windows.OfType<HistoryWindow>().Any(w => w.IsVisible))
                {
                    return;
                }

                HistoryWindow historyWindow = new HistoryWindow();
                historyWindow.Show();
            });
        }
    }
}

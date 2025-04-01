using System;
using System.Windows;
using System.Windows.Forms;
using Application = System.Windows.Application;

namespace PowerUsageTrayApp
{
    public partial class App : Application
    {
        private System.Timers.Timer? _powerCheckTimer;
        private bool _lastPluggedState = false;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Initialize tray icon through TrayIconManager
            TrayIconManager.InitializeTrayIcon();

            // Start checking power status every 10 secs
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

            if (!hasBattery) // No battery (Desktop mode)
            {
                if (isPluggedIn && !_lastPluggedState)
                {
                    TrayIconManager.ShowNotification("Charger Connected", "Your PC is plugged in. Consider unplugging if not needed.");
                }
            }
            else // Laptop mode
            {
                bool isFullyCharged = powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.High);
                if (isPluggedIn && isFullyCharged)
                {
                    TrayIconManager.ShowNotification("Unplug Charger", "Your laptop is fully charged. Unplug the charger to save energy.");
                }
            }

            // Call the SwitchIcon method to update the tray icon based on the power status
            TrayIconManager.SwitchIcon(null, null);

            _lastPluggedState = isPluggedIn;
        }

        public static void OpenMainWindow()
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                if (System.Windows.Application.Current.MainWindow == null)
                {
                    MainWindow window = new MainWindow
                    {
                        WindowStartupLocation = WindowStartupLocation.Manual,
                        Left = SystemParameters.WorkArea.Right - 300,
                        Top = SystemParameters.WorkArea.Bottom - 200
                    };
                    window.Show();
                }
                else
                {
                    // If the window is hidden, show it again
                    if (!System.Windows.Application.Current.MainWindow.IsVisible)
                    {
                        System.Windows.Application.Current.MainWindow.Show();
                    }

                    // Bring the window to the front
                    System.Windows.Application.Current.MainWindow.Activate();
                }
            });
        }

        public static void HideMainWindow()
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                if (System.Windows.Application.Current.MainWindow != null)
                {
                    System.Windows.Application.Current.MainWindow.Hide();
                }
            });
        }

        public static void OpenHistoryWindow()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (Application.Current.Windows.OfType<HistoryWindow>().Any(w => w.IsVisible))
                {
                    return; // Don't open if already visible
                }

                HistoryWindow historyWindow = new HistoryWindow();
                historyWindow.Show();
            });
        }
    }
}

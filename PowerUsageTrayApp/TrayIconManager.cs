using System;
using System.Windows;
using System.Windows.Forms;
using System.Drawing;
using System.Timers;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Management;

namespace PowerUsageTrayApp
{
    public static class TrayIconManager
    {
        private static NotifyIcon trayIcon;
        private static System.Timers.Timer switchIconTimer;
        private static Icon normalIcon;
        private static Icon warningIcon;
        private static bool isWarningIcon = false;
        private static readonly HttpClient httpClient = new HttpClient();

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
            menu.Items.Add("Exit", null, (s, e) => System.Windows.Application.Current.Shutdown());
            trayIcon.ContextMenuStrip = menu;

            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    App.OpenMainWindow();
                }
            };

            switchIconTimer = new System.Timers.Timer(5000);
            switchIconTimer.Elapsed += SwitchIcon;
            switchIconTimer.Start();
        }

        private static void SwitchIcon(object sender, ElapsedEventArgs e)
        {
            PowerStatus powerStatus = SystemInformation.PowerStatus;
            bool isPluggedIn = powerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
            bool hasBattery = !powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.NoSystemBattery);

            if (hasBattery && isPluggedIn)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    isWarningIcon = !isWarningIcon;
                    trayIcon.Icon = isWarningIcon ? warningIcon : normalIcon;

                    if (isWarningIcon)
                    {
                        double chargingEnergy = GetChargingEnergy();
                        double wastedEnergy = GetWastedEnergy();
                        double carbonEmissionFromCharging = chargingEnergy * 0.92;
                        double carbonEmissionFromWastedEnergy = wastedEnergy * 0.92;
                        string deviceName = GetDeviceName();
                        string userId = Environment.UserName;

                        WriteData(deviceName, userId, carbonEmissionFromCharging, carbonEmissionFromWastedEnergy, wastedEnergy, chargingEnergy);
                        App.OpenMainWindow();
                    }
                    else
                    {
                        App.HideMainWindow();
                    }
                });
            }
            else
            {
                return; // Exit early if battery is not fully charged and plugged in
            }
        }

        public static void ShowNotification(string title, string message)
        {
            trayIcon?.ShowBalloonTip(5000, title, message, ToolTipIcon.Info);
        }

        private static async void WriteData(string deviceName, string userId, double carbonEmissionFromCharging, double carbonEmissionFromWastedEnergy, double wastedEnergy, double chargingEnergy)
        {
            var requestBody = new
            {
                device = deviceName,
                id = userId,
                deviceData = new[]
                {
                    new
                    {
                        timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                        chargingEnergy,
                        wastedEnergy,
                        carbonEmissionFromWastedEnergy,
                        carbonEmissionFromCharging
                    }
                }
            };

            string json = JsonSerializer.Serialize(requestBody);
            HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                HttpResponseMessage response = await httpClient.PostAsync("https://udieu1gatf.execute-api.ap-southeast-1.amazonaws.com/log-battery-charge-time", content);
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Failed to send data: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending data: {ex.Message}");
            }
        }

        private static string GetDeviceName()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["Name"].ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting device name: {ex.Message}");
            }
            return "UnknownDevice";
        }

        private static double GetChargingEnergy()
        {
            // Replace with actual hardware sensor reading logic
            return 0.2;
        }

        private static double GetWastedEnergy()
        {
            // Replace with actual hardware sensor reading logic
            return 0.1;
        }
    }
}
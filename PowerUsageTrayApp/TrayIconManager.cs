using System;
using System.IO;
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
        private static string lastRecordedDate = "";
        private static readonly string dataFilePath = "lastRecordedDate.txt";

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

            LoadLastRecordedDate();

            switchIconTimer = new System.Timers.Timer(30000);
            switchIconTimer.Elapsed += SwitchIcon;
            switchIconTimer.Start();
        }

        public static void SwitchIcon(object sender, ElapsedEventArgs e)
        {

            double chargingEnergy;
            double wastedEnergy;

            PowerStatus powerStatus = SystemInformation.PowerStatus;
            bool isPluggedIn = powerStatus.PowerLineStatus == PowerLineStatus.Online;
            bool isFullyCharged = powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.High);
            bool hasBattery = powerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.NoSystemBattery);

            if (hasBattery && isFullyCharged && isPluggedIn)
            {
                chargingEnergy = GetChargingEnergy();
                wastedEnergy = GetWastedEnergy();
            }
            else
            {
                chargingEnergy = EstimatePCPowerUsage();
                wastedEnergy = EstimatePCIdleWastedEnergy();
            }

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string currentDate = DateTime.Now.ToString("yyyy-MM-dd");
            double carbonEmissionFromCharging = chargingEnergy * 0.92;
            double carbonEmissionFromWastedEnergy = wastedEnergy * 0.92;
            string deviceName = GetDeviceName();
            string userId = Environment.UserName;

            if (currentDate == lastRecordedDate)
            {
                UpdateData(timestamp, chargingEnergy, wastedEnergy, carbonEmissionFromCharging, carbonEmissionFromWastedEnergy, userId);
            }
            else
            {
                WriteData(deviceName, userId, timestamp, chargingEnergy, wastedEnergy, carbonEmissionFromCharging, carbonEmissionFromWastedEnergy);
                SaveLastRecordedDate(currentDate);
            }

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                if (hasBattery && isFullyCharged && isPluggedIn)
                {
                    trayIcon.Icon = warningIcon; // Show warning icon if still charging at 100%
                    App.OpenMainWindow();
                }
                else
                {
                    trayIcon.Icon = normalIcon; // Reset when unplugged or not fully charged
                    App.HideMainWindow();
                }
            });

        }

        private static double EstimatePCPowerUsage()
        {
            double pcPowerConsumptionWatts = 100; // Average desktop PC power draw in watts
            double uptimeHours = GetSystemUptimeHours();
            return uptimeHours * (pcPowerConsumptionWatts / 1000); // Convert to kWh
        }

        private static double EstimatePCIdleWastedEnergy()
        {
            double idlePowerLossFactor = 0.05; // 5% idle power waste
            return EstimatePCPowerUsage() * idlePowerLossFactor;
        }

        private static double GetSystemUptimeHours()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT SystemUpTime FROM Win32_PerfFormattedData_PerfOS_System"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return Convert.ToDouble(obj["SystemUpTime"]) / 3600; // Convert seconds to hours
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting system uptime: {ex.Message}");
            }
            return 0;
        }

        private static async void WriteData(string deviceName, string userId, string timestamp, double chargingEnergy, double wastedEnergy, double carbonEmissionFromCharging, double carbonEmissionFromWastedEnergy)
        {
            var requestBody = new
            {
                device = deviceName,
                id = userId,
                deviceData = new[]
                {
                    new
                    {
                        timestamp,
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
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Data posted successfully.");
                }
                else
                {
                    Console.WriteLine($"Failed to post data: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending POST data: {ex.Message}");
            }
        }

        private static async void UpdateData(string timestamp, double chargingEnergy, double wastedEnergy, double carbonEmissionFromCharging, double carbonEmissionFromWastedEnergy, string userId)
        {
            var requestBody = new
            {
                timestamp,
                chargingEnergy,
                wastedEnergy,
                carbonEmissionFromWastedEnergy,
                carbonEmissionFromCharging
            };

            string json = JsonSerializer.Serialize(requestBody);
            HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                HttpResponseMessage response = await httpClient.PatchAsync($"https://udieu1gatf.execute-api.ap-southeast-1.amazonaws.com/{userId}", content);
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Data patched successfully.");
                }
                else
                {
                    Console.WriteLine($"Failed to patch data: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending PATCH data: {ex.Message}");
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

        private static double GetChargingEnergy() => 0.2;
        private static double GetWastedEnergy() => 0.1;

        public static void ShowNotification(string title, string message)
        {
            trayIcon?.ShowBalloonTip(5000, "EcoFootprint Desk", message, ToolTipIcon.Info);
        }

        private static void LoadLastRecordedDate()
        {
            if (File.Exists(dataFilePath))
            {
                try
                {
                    lastRecordedDate = File.ReadAllText(dataFilePath);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error reading last recorded date: {ex.Message}");
                }
            }
        }

        private static void SaveLastRecordedDate(string date)
        {
            try
            {
                File.WriteAllText(dataFilePath, date);
                lastRecordedDate = date;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving last recorded date: {ex.Message}");
            }
        }
    }
}

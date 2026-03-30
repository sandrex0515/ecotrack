using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace PowerUsageTrayApp
{
    public partial class HistoryWindow : Window
    {
        // Constants for energy calculations
        // Average desktop PC idle power consumption: ~50-100W
        // Average background app power usage: ~5-15W per app
        private const double AverageBackgroundAppPowerWatts = 10.0; // Watts per background app
        private const double AverageCarbonIntensityKgPerKwh = 0.42; // Average global carbon intensity (~420g CO2/kWh)
        
        public HistoryWindow()
        {
            InitializeComponent();
            _ = LoadStatisticsAsync();
        }

        private void DisplayEnergySavings()
        {
            var (savedEnergy, savedCarbon, closedApps, savingsSessions) = EnergySavingsStorage.GetTotalSavings();
            EnergySavedText.Text = FormatEnergy(savedEnergy);
            CarbonSavedText.Text = FormatCarbon(savedCarbon);
            
            if (savingsSessions == 0)
            {
                SavingsDetailText.Text = "Click 'Save Energy' to close idle apps and track your savings!";
            }
            else
            {
                int avgAppsPerSession = closedApps / savingsSessions;
                SavingsDetailText.Text = $"{closedApps} apps closed in {savingsSessions} session(s) · avg {avgAppsPerSession} apps/session";
            }
        }

        private Task LoadStatisticsAsync()
        {
            try
            {
                List<IdleScanRecord> raw = IdleScanHistoryStorage.LoadAll();
                
                // Always display energy savings first
                DisplayEnergySavings();
                
                if (raw.Count == 0)
                {
                    TotalIdleTimeText.Text = "0h 0m";
                    IdleTimeDetailText.Text = "No scans recorded yet";
                    WastedEnergyText.Text = "0 Wh";
                    EnergyDetailText.Text = "Start using the app to track statistics";
                    CarbonFootprintText.Text = "0 g";
                    CarbonDetailText.Text = "No data available";
                    TotalScansText.Text = "0";
                    TotalWarningsText.Text = "0";
                    DateRangeText.Text = "No data available";
                    return Task.CompletedTask;
                }

                // Calculate total idle time
                int totalIdleMinutes = raw.Sum(r => r.UserIdleMinutes);
                TimeSpan totalIdleTime = TimeSpan.FromMinutes(totalIdleMinutes);
                TotalIdleTimeText.Text = FormatTotalTime(totalIdleTime);
                
                // Calculate date range
                var earliestDate = raw.Min(r => r.Timestamp);
                var latestDate = raw.Max(r => r.Timestamp);
                if (earliestDate.Date == latestDate.Date)
                {
                    DateRangeText.Text = $"Data from {earliestDate:MMMM d, yyyy}";
                }
                else
                {
                    DateRangeText.Text = $"Data from {earliestDate:MMM d} - {latestDate:MMM d, yyyy}";
                }

                // Count total apps across all scans
                int totalAppsCount = raw.Sum(r => r.Apps.Count);
                
                // Calculate total scan count and warnings
                int totalScans = raw.Count;
                int totalWarnings = raw.Count(r => r.WarningShown);
                
                TotalScansText.Text = totalScans.ToString();
                TotalWarningsText.Text = totalWarnings.ToString();

                // Calculate wasted energy
                // Energy = Power (W) × Time (h) = Watt-hours
                // Each app uses AverageBackgroundAppPowerWatts for each scan interval (1 hour)
                // But we can be more accurate: estimate based on idle time percentage
                double totalHoursWithBackgroundApps = 0;
                foreach (var record in raw)
                {
                    if (record.Apps.Count > 0)
                    {
                        // For each scan, assume the apps were running for ~1 hour before the scan
                        // and the user was idle for part of that time
                        double idleHours = record.UserIdleMinutes / 60.0;
                        double appHours = Math.Max(0.5, idleHours); // At least 30 min of background activity
                        totalHoursWithBackgroundApps += appHours * record.Apps.Count;
                    }
                }
                
                double wastedWattHours = totalHoursWithBackgroundApps * AverageBackgroundAppPowerWatts;
                double wastedKilowattHours = wastedWattHours / 1000.0;
                
                WastedEnergyText.Text = FormatEnergy(wastedWattHours);
                EnergyDetailText.Text = $"{totalAppsCount} app detections across {totalScans} scans";

                // Calculate carbon footprint
                // CO2 = Energy (kWh) × Carbon Intensity (kg CO2/kWh)
                double carbonKg = wastedKilowattHours * AverageCarbonIntensityKgPerKwh;
                double carbonGrams = carbonKg * 1000;
                
                CarbonFootprintText.Text = FormatCarbon(carbonGrams);
                CarbonDetailText.Text = $"Based on average carbon intensity of {AverageCarbonIntensityKgPerKwh * 1000:F0}g CO₂/kWh";

                // Idle time details
                int scanDays = (latestDate.Date - earliestDate.Date).Days + 1;
                double avgIdlePerDay = totalIdleMinutes / (double)Math.Max(1, scanDays);
                double avgIdlePerScan = totalIdleMinutes / (double)totalScans;
                IdleTimeDetailText.Text = $"Averaged {avgIdlePerDay / 60:F1}h/day · {avgIdlePerScan:F0}m per scan across {scanDays} day(s)";
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error loading statistics: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return Task.CompletedTask;
        }

        private string FormatTotalTime(TimeSpan time)
        {
            if (time.TotalDays >= 1)
            {
                return $"{(int)time.TotalDays}d {time.Hours}h";
            }
            else if (time.TotalHours >= 1)
            {
                return $"{(int)time.TotalHours}h {time.Minutes}m";
            }
            else if (time.TotalMinutes >= 1)
            {
                return $"{(int)time.TotalMinutes}m {time.Seconds}s";
            }
            else
            {
                return $"{(int)time.TotalSeconds}s";
            }
        }

        private string FormatEnergy(double wattHours)
        {
            if (wattHours >= 1000)
            {
                return $"{wattHours / 1000:F2} kWh";
            }
            else if (wattHours >= 1)
            {
                return $"{wattHours:F1} Wh";
            }
            else
            {
                return $"{wattHours * 1000:F0} mWh";
            }
        }

        private string FormatCarbon(double grams)
        {
            if (grams >= 1000)
            {
                return $"{grams / 1000:F2} kg";
            }
            else if (grams >= 1)
            {
                return $"{grams:F1} g";
            }
            else
            {
                return $"{grams * 1000:F0} mg";
            }
        }

        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            IdleScanHistoryStorage.ClearHistory();
            _ = LoadStatisticsAsync();
        }
    }
}

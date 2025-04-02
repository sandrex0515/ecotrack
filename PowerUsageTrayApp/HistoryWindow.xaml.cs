using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using LiveCharts;
using LiveCharts.Wpf;

namespace PowerUsageTrayApp
{
    public partial class HistoryWindow : Window
    {
        private string ApiUrl = $"https://udieu1gatf.execute-api.ap-southeast-1.amazonaws.com/{Environment.UserName}";

        public ChartValues<double> ChargingValues { get; set; }
        public ChartValues<double> WastedValues { get; set; }
        public ChartValues<double> CarbonWastedValues { get; set; }
        public ChartValues<double> CarbonChargingValues { get; set; }
        public List<string> XLabels { get; set; }

        public HistoryWindow()
        {
            InitializeComponent();
            _ = LoadGraphDataAsync(); // Fire & forget async load
        }

        private async Task LoadGraphDataAsync()
        {
            try
            {
                var rawData = await FetchDataFromApi();
                if (rawData.Count == 0) return;

                // Convert and Group by Date
                var groupedData = rawData
                    .Select(d => new
                    {
                        Date = DateTime.ParseExact(d.Timestamp, "yyyy-MM-dd HH:mm:ss", null).Date,
                        d.ChargingEnergy,
                        d.WastedEnergy,
                        d.CarbonEmissionFromWastedEnergy,
                        d.CarbonEmissionFromCharging
                    })
                    .GroupBy(d => d.Date)
                    .Select(g => new
                    {
                        Date = g.Key,
                        TotalChargingEnergy = g.Sum(d => d.ChargingEnergy),
                        TotalWastedEnergy = g.Sum(d => d.WastedEnergy),
                        TotalCarbonWasted = g.Sum(d => d.CarbonEmissionFromWastedEnergy),
                        TotalCarbonCharging = g.Sum(d => d.CarbonEmissionFromCharging)
                    })
                    .OrderBy(g => g.Date)
                    .ToList();

                // Prepare Data for Graph
                XLabels = groupedData.Select(g => g.Date.ToShortDateString()).ToList();
                ChargingValues = new ChartValues<double>(groupedData.Select(g => Math.Round(g.TotalChargingEnergy, 2)));
                WastedValues = new ChartValues<double>(groupedData.Select(g => Math.Round(g.TotalWastedEnergy, 2)));
                CarbonWastedValues = new ChartValues<double>(groupedData.Select(g => Math.Round(g.TotalCarbonWasted, 2)));
                CarbonChargingValues = new ChartValues<double>(groupedData.Select(g => Math.Round(g.TotalCarbonCharging, 2)));

                // Generate Report for Wasted Energy
                double totalWastedEnergy = groupedData.Sum(g => g.TotalWastedEnergy);
                double totalChargingEnergy = groupedData.Sum(g => g.TotalChargingEnergy);
                string reportMessage = GetReport(totalWastedEnergy, totalChargingEnergy);

                // Display the Report
                ReportText.Text = reportMessage;

                // Bind Data to UI
                DataContext = this;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error loading data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetReport(double totalWastedEnergy, double totalChargingEnergy)
        {

            if (totalWastedEnergy < 2)
            {
                return $"Your wasted energy is relatively low ({totalWastedEnergy:F2} kW). Keep unplugging the laptop charger when fully charged to save energy and reduce CO2";
            }
            else if (totalWastedEnergy < 5)
            {
                return $"Your wasted energy is moderate ({totalWastedEnergy:F2} kW). Consider unplugging the laptop charger to save energy and reduce CO2.";
            }
            else
            {
                return $"Your wasted energy is high ({totalWastedEnergy:F2} kW). It's a good idea to unplug the laptop charger to save energy and reduce CO2";
            }
        }

        private async Task<List<DeviceData>> FetchDataFromApi()
        {
            using var client = new HttpClient();
            var response = await client.GetStringAsync(ApiUrl);

            var result = JsonSerializer.Deserialize<ApiResponse>(response, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return result?.DeviceData ?? new List<DeviceData>();
        }

        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            DataStorage.ClearHistory();
            _ = LoadGraphDataAsync(); // Refresh UI
        }
    }

    public class ApiResponse
    {
        public List<DeviceData> DeviceData { get; set; }
    }

    public class DeviceData
    {
        public double CarbonEmissionFromWastedEnergy { get; set; }
        public double CarbonEmissionFromCharging { get; set; }
        public double ChargingEnergy { get; set; }
        public string Timestamp { get; set; } // Keep as string for manual parsing
        public double WastedEnergy { get; set; }
    }
}

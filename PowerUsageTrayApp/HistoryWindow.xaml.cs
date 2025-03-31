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

                // Bind Data to UI
                DataContext = this;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error loading data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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

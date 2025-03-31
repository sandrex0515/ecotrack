using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using LiveCharts;
using LiveCharts.Wpf;

namespace PowerUsageTrayApp
{
    public partial class HistoryWindow : Window
    {
        public ChartValues<double> ChargingValues { get; set; }
        public ChartValues<double> WastedValues { get; set; }
        public ChartValues<double> CarbonValues { get; set; }
        public List<string> XLabels { get; set; }

        public HistoryWindow()
        {
            InitializeComponent();
            LoadGraphData();
        }

        private void LoadGraphData()
        {
            var history = DataStorage.LoadData();
            if (history.Count == 0) return;

            // 📊 Extract Data for Graph
            XLabels = history.Select(h => h.Timestamp.ToShortDateString()).ToList();
            ChargingValues = new ChartValues<double>(history.Select(h => h.ChargingEnergy));
            WastedValues = new ChartValues<double>(history.Select(h => h.WastedEnergy));
            CarbonValues = new ChartValues<double>(history.Select(h => h.CarbonEmission));

            // 🔹 Bind Data to UI
            DataContext = this;
        }

        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            DataStorage.ClearHistory();
            LoadGraphData(); // Refresh UI
        }
    }
}

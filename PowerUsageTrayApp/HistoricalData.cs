using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace PowerUsageTrayApp
{
    public class HistoricalData
    {
        public DateTime Timestamp { get; set; }
        public double ChargingEnergy { get; set; } // Energy used to charge fully
        public double WastedEnergy { get; set; }   // Energy wasted after full charge
        public double CarbonEmission { get; set; } // CO2 emissions from wasted energy
    }

    public static class DataStorage
    {
        private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "power_usage_history.json");
        private static readonly object fileLock = new object(); // Ensure thread safety

        public static void SaveData(HistoricalData data)
        {
            lock (fileLock)
            {
                try
                {
                    List<HistoricalData> history = LoadData();
                    history.Add(data);

                    string json = JsonConvert.SerializeObject(history, Newtonsoft.Json.Formatting.Indented);
                    File.WriteAllText(FilePath, json);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error saving data: {ex.Message}");
                }
            }
        }

        public static List<HistoricalData> LoadData()
        {
            lock (fileLock)
            {
                try
                {
                    if (!File.Exists(FilePath)) return new List<HistoricalData>();

                    string json = File.ReadAllText(FilePath);
                    return JsonConvert.DeserializeObject<List<HistoricalData>>(json) ?? new List<HistoricalData>();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error loading data: {ex.Message}");
                    return new List<HistoricalData>();
                }
            }
        }

        public static void ClearHistory()
        {
            lock (fileLock)
            {
                try
                {
                    File.WriteAllText(FilePath, "[]");  // Overwrite with empty JSON array
                    Console.WriteLine("[🗑] Historical data cleared.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error clearing data: {ex.Message}");
                }
            }
        }
    }
}

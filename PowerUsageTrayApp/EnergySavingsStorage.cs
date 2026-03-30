using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace PowerUsageTrayApp;

public sealed class EnergySavingsRecord
{
    public DateTime Timestamp { get; set; }
    public int AppsClosedCount { get; set; }
    public double EstimatedEnergySavedWh { get; set; }
    public double EstimatedCarbonSavedGrams { get; set; }
    public List<string> ClosedApps { get; set; } = new();
}

public static class EnergySavingsStorage
{
    private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "energy_savings_history.json");
    private static readonly object FileLock = new();

    // Constants for energy calculations
    private const double AverageBackgroundAppPowerWatts = 10.0; // Watts per background app
    private const double AverageCarbonIntensityKgPerKwh = 0.42; // ~420g CO2/kWh
    private const double EstimatedHoursSavedPerApp = 2.0; // Assume each closed app would have run 2 more hours

    public static void RecordSavings(List<string> closedApps)
    {
        if (closedApps.Count == 0) return;

        lock (FileLock)
        {
            try
            {
                // Calculate estimated savings
                // Each app would consume ~10W for ~2 hours if not closed
                double energySavedWh = closedApps.Count * AverageBackgroundAppPowerWatts * EstimatedHoursSavedPerApp;
                double carbonSavedGrams = (energySavedWh / 1000.0) * AverageCarbonIntensityKgPerKwh * 1000;

                var record = new EnergySavingsRecord
                {
                    Timestamp = DateTime.Now,
                    AppsClosedCount = closedApps.Count,
                    EstimatedEnergySavedWh = energySavedWh,
                    EstimatedCarbonSavedGrams = carbonSavedGrams,
                    ClosedApps = closedApps
                };

                List<EnergySavingsRecord> history = LoadAll();
                history.Add(record);
                string json = JsonConvert.SerializeObject(history, Formatting.Indented);
                File.WriteAllText(FilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving energy savings: {ex.Message}");
            }
        }
    }

    public static List<EnergySavingsRecord> LoadAll()
    {
        lock (FileLock)
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return new List<EnergySavingsRecord>();
                }

                string json = File.ReadAllText(FilePath);
                return JsonConvert.DeserializeObject<List<EnergySavingsRecord>>(json) ?? new List<EnergySavingsRecord>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading energy savings: {ex.Message}");
                return new List<EnergySavingsRecord>();
            }
        }
    }

    public static (double TotalEnergySavedWh, double TotalCarbonSavedGrams, int TotalAppsClosed, int TotalSessions) GetTotalSavings()
    {
        List<EnergySavingsRecord> history = LoadAll();
        
        double totalEnergy = history.Sum(r => r.EstimatedEnergySavedWh);
        double totalCarbon = history.Sum(r => r.EstimatedCarbonSavedGrams);
        int totalApps = history.Sum(r => r.AppsClosedCount);
        int totalSessions = history.Count;
        
        return (totalEnergy, totalCarbon, totalApps, totalSessions);
    }

    public static void ClearHistory()
    {
        lock (FileLock)
        {
            try
            {
                File.WriteAllText(FilePath, "[]");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error clearing energy savings: {ex.Message}");
            }
        }
    }
}

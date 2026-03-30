using System.IO;
using Newtonsoft.Json;

namespace PowerUsageTrayApp;

public sealed class IdleScanRecord
{
    public DateTime Timestamp { get; set; }
    public int UserIdleMinutes { get; set; }
    public List<string> Apps { get; set; } = new();
    public bool WarningShown { get; set; }
}

public static class IdleScanHistoryStorage
{
    private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "idle_scan_history.json");
    private static readonly object FileLock = new();

    public static void Append(IdleScanRecord record)
    {
        lock (FileLock)
        {
            try
            {
                List<IdleScanRecord> history = LoadAll();
                history.Add(record);
                string json = JsonConvert.SerializeObject(history, Formatting.Indented);
                File.WriteAllText(FilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving idle scan history: {ex.Message}");
            }
        }
    }

    public static List<IdleScanRecord> LoadAll()
    {
        lock (FileLock)
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return new List<IdleScanRecord>();
                }

                string json = File.ReadAllText(FilePath);
                return JsonConvert.DeserializeObject<List<IdleScanRecord>>(json) ?? new List<IdleScanRecord>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading idle scan history: {ex.Message}");
                return new List<IdleScanRecord>();
            }
        }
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
                Console.WriteLine($"Error clearing idle scan history: {ex.Message}");
            }
        }
    }
}

using System.IO;
using System.Text.Json;

namespace NightScreen;

public sealed class Settings
{
    public double NightLevel { get; set; } = 30;
    public double Warmth { get; set; } = 50;
    public bool TimerEnabled { get; set; } = true;
    public TimeOnly On { get; set; } = new(21, 0);
    public TimeOnly Off { get; set; } = new(7, 0);

    static string FilePath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    public static Settings Load()
    {
        try
        {
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
            s.NightLevel = Math.Clamp(s.NightLevel, 0, 100);
            s.Warmth = Math.Clamp(s.Warmth, 0, 100);
            return s;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}

using System.Text.Json;

namespace RentCar.WinForms.Helpers;

/// <summary>Per-user preferences stored in %LocalAppData%\RentCar\settings.json</summary>
public class LocalSettings
{
    public string? LastEmail { get; set; }
    public bool SidebarCollapsed { get; set; }

    static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RentCar", "settings.json");

    public static LocalSettings Load()
    {
        try { if (File.Exists(FilePath)) return JsonSerializer.Deserialize<LocalSettings>(File.ReadAllText(FilePath)) ?? new(); }
        catch { }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch { }
    }
}

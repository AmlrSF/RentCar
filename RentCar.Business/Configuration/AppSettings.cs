using System.Text.Json;

namespace RentCar.Business.Configuration;

public class GoogleSettings
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) && !ClientId.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Loaded once at start-up from appsettings.json (next to the .exe).</summary>
public class AppSettings
{
    public string ConnectionString { get; set; } =
        @"Server=(localdb)\MSSQLLocalDB;Database=RentCarPro;Trusted_Connection=True;TrustServerCertificate=True;";
    public string CompanyName { get; set; } = "RentCar";
    public string Currency { get; set; } = "TND";
    public string DefaultLocation { get; set; } = "Main agency";
    public int MinimumDriverAge { get; set; } = 21;
    /// <summary>Late fee = daily rate x multiplier x late days.</summary>
    public decimal LateFeeMultiplier { get; set; } = 1.5m;
    /// <summary>Insert demo cars, clients, rentals and payments on first run.</summary>
    public bool SeedDemoData { get; set; } = true;
    /// <summary>Show the quick-login demo buttons on the login screen.</summary>
    public bool ShowDemoHint { get; set; } = true;
    public GoogleSettings Google { get; set; } = new();

    public static AppSettings Current { get; private set; } = new();

    public static AppSettings Load(string? path = null)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var s = new AppSettings();
        try
        {
            if (File.Exists(path))
            {
                var opt = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                };
                s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), opt) ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error(ex, "Could not read appsettings.json, using defaults");
        }
        // deployment override without editing files
        var env = Environment.GetEnvironmentVariable("RENTCAR_CONNECTION");
        if (!string.IsNullOrWhiteSpace(env)) s.ConnectionString = env;
        Current = s;
        return s;
    }
}

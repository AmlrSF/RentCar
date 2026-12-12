namespace RentCar.Business.Helpers;

/// <summary>Tiny file logger: %LocalAppData%\RentCar\logs\yyyy-MM-dd.log</summary>
public static class AppLogger
{
    static readonly object Gate = new();
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RentCar", "logs");

    public static void Info(string message) => Write("INFO ", message);

    public static void Error(Exception ex, string? context = null) =>
        Write("ERROR", (context != null ? context + " | " : "") + ex);

    static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(Path.Combine(Folder, $"{DateTime.Now:yyyy-MM-dd}.log"),
                    $"{DateTime.Now:HH:mm:ss} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch { /* logging must never crash the app */ }
    }
}

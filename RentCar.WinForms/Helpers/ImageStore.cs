namespace RentCar.WinForms.Helpers;

/// <summary>Car pictures live in %LocalAppData%\RentCar\images; the database stores only the file name.</summary>
public static class ImageStore
{
    static readonly Dictionary<string, Image> Cache = new();
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RentCar", "images");

    /// <summary>Copies the picked file into the image folder and returns the stored file name.</summary>
    public static string Import(string sourcePath)
    {
        Directory.CreateDirectory(Folder);
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(sourcePath).ToLowerInvariant();
        File.Copy(sourcePath, Path.Combine(Folder, name), true);
        return name;
    }

    public static Image? Load(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        lock (Cache)
        {
            if (Cache.TryGetValue(name, out var cached)) return cached;
            try
            {
                var path = Path.IsPathRooted(name) ? name : Path.Combine(Folder, name);
                if (!File.Exists(path)) return null;
                using var ms = new MemoryStream(File.ReadAllBytes(path));   // do not lock the file
                var img = Image.FromStream(ms);
                var copy = new Bitmap(img);
                img.Dispose();
                if (Cache.Count > 120) Cache.Clear();
                Cache[name] = copy;
                return copy;
            }
            catch { return null; }
        }
    }

    /// <summary>Draws the image scaled to fill the rectangle (like CSS object-fit: cover).</summary>
    public static void DrawCover(Graphics g, Image img, Rectangle target)
    {
        var scale = Math.Max(target.Width / (float)img.Width, target.Height / (float)img.Height);
        var sw = target.Width / scale;
        var sh = target.Height / scale;
        var src = new RectangleF((img.Width - sw) / 2f, (img.Height - sh) / 2f, sw, sh);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(img, target, src, GraphicsUnit.Pixel);
    }
}

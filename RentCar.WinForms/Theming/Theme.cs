namespace RentCar.WinForms.Theming;

/// <summary>Ocean-blue palette + shared drawing helpers.</summary>
public static class Theme
{
    public static readonly Color Navy   = ColorTranslator.FromHtml("#03045E");
    public static readonly Color Deep   = ColorTranslator.FromHtml("#023E7D");
    public static readonly Color Blue   = ColorTranslator.FromHtml("#0077B6");
    public static readonly Color Azure  = ColorTranslator.FromHtml("#0096C7");
    public static readonly Color Cyan   = ColorTranslator.FromHtml("#00B4D8");
    public static readonly Color Sky    = ColorTranslator.FromHtml("#48CAE4");
    public static readonly Color Light  = ColorTranslator.FromHtml("#90E0EF");
    public static readonly Color Mist   = ColorTranslator.FromHtml("#ADE8F4");
    public static readonly Color Pale   = ColorTranslator.FromHtml("#CAF0F8");

    public static readonly Color Bg      = ColorTranslator.FromHtml("#F4F8FC");
    public static readonly Color Border  = ColorTranslator.FromHtml("#E1E9F3");
    public static readonly Color InputBorder = ColorTranslator.FromHtml("#CFDBE9");
    public static readonly Color Text    = ColorTranslator.FromHtml("#10213A");
    public static readonly Color Muted   = ColorTranslator.FromHtml("#6B7C93");
    public static readonly Color Success = ColorTranslator.FromHtml("#12B886");
    public static readonly Color Warning = ColorTranslator.FromHtml("#F59F00");
    public static readonly Color Danger  = ColorTranslator.FromHtml("#F03E5E");
    public static readonly Color Purple  = ColorTranslator.FromHtml("#6F42C1");

    // ---- fonts (cached: never dispose these)
    static readonly Dictionary<(float, FontStyle), Font> FontCache = new();
    public static Font Font(float size = 10f, FontStyle style = FontStyle.Regular)
    {
        lock (FontCache)
        {
            if (!FontCache.TryGetValue((size, style), out var f))
                FontCache[(size, style)] = f = new Font("Segoe UI", size, style, GraphicsUnit.Point);
            return f;
        }
    }
    static readonly Dictionary<float, Font> EmojiCache = new();
    public static Font Emoji(float size)
    {
        lock (EmojiCache)
        {
            if (!EmojiCache.TryGetValue(size, out var f))
                EmojiCache[size] = f = new Font("Segoe UI Emoji", size, FontStyle.Regular, GraphicsUnit.Point);
            return f;
        }
    }

    // ---- status / role colours for pills
    public static Color PillColor(string text) => (text ?? "").Trim().ToLowerInvariant() switch
    {
        "available" or "completed" or "done" or "enabled" or "payment" or "good standing" => Success,
        "rented" or "pending" or "in workshop" or "scheduled" => Warning,
        "confirmed" or "active" or "renter" or "card" => Blue,
        "maintenance" or "cancelled" or "disabled" or "refund" or "blacklisted" or "overdue" => Danger,
        "admin" => Purple,
        "client" => Azure,
        _ => Muted
    };

    public static Color StatusColor(CarStatus s) => s switch
    {
        CarStatus.Available => Success, CarStatus.Rented => Warning, _ => Danger
    };

    public static Color AlertColor(AlertLevel l) => l switch
    {
        AlertLevel.Danger => Danger, AlertLevel.Warning => Warning, _ => Blue
    };

    /// <summary>First opaque BackColor up the parent chain (Transparent cannot be used to clear a buffer).</summary>
    public static Color Backdrop(Control? c)
    {
        while (c != null) { if (c.BackColor.A == 255) return c.BackColor; c = c.Parent; }
        return Bg;
    }

    // ---- drawing helpers
    public static GraphicsPath Round(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        var d = Math.Max(1, radius * 2);
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Only the top corners rounded (for images at the top of a card).</summary>
    public static GraphicsPath RoundTop(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        var d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
        p.CloseFigure();
        return p;
    }

    public static void DrawPill(Graphics g, Rectangle r, string text, Color color, float fontSize = 8.5f)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Round(r, r.Height / 2);
        using var fill = new SolidBrush(Color.FromArgb(32, color));
        g.FillPath(fill, path);
        TextRenderer.DrawText(g, text, Font(fontSize, FontStyle.Bold), r, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    public static void DrawAvatar(Graphics g, Rectangle r, string initials, Color? back = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var br = new LinearGradientBrush(r, Blue, Cyan, 45f);
        g.FillEllipse(br, r);
        TextRenderer.DrawText(g, initials, Font(Math.Max(8f, r.Height / 3.2f), FontStyle.Bold), r, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

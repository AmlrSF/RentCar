namespace RentCar.WinForms.Controls;

/// <summary>Vehicle tile: photo, status, specs, price and a Book button.</summary>
public class CarCard : Control
{
    public Car Car { get; }
    public event Action<Car>? Selected;
    public event Action<Car>? BookRequested;

    bool hover, hoverBook;
    Rectangle bookRect;

    public CarCard(Car car)
    {
        Car = car;
        Size = new Size(296, 348);
        Margin = new Padding(10);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; hoverBook = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var over = !bookRect.IsEmpty && bookRect.Contains(e.Location);
        if (over != hoverBook) { hoverBook = over; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (!bookRect.IsEmpty && bookRect.Contains(e.Location)) BookRequested?.Invoke(Car);
        else Selected?.Invoke(Car);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Backdrop(Parent));

        var r = new Rectangle(4, 4, Width - 9, Height - 9);

        // soft shadow
        for (var i = 4; i >= 1; i--)
        {
            var sr = new Rectangle(r.X - i + 1, r.Y - i + 3, r.Width + (i - 1) * 2, r.Height + (i - 1) * 2);
            using var sp = Theme.Round(sr, 16 + i);
            using var sb = new SolidBrush(Color.FromArgb(hover ? 14 : 8, 3, 4, 94));
            g.FillPath(sb, sp);
        }

        using (var path = Theme.Round(r, 16))
        {
            g.FillPath(Brushes.White, path);
            using var pen = new Pen(hover ? Theme.Cyan : Theme.Border, hover ? 2f : 1f);
            g.DrawPath(pen, path);
        }

        // ---- image
        var ir = new Rectangle(r.X + 1, r.Y + 1, r.Width - 1, 150);
        using (var clip = Theme.RoundTop(ir, 15))
        {
            var state = g.Save();
            g.SetClip(clip);
            var img = ImageStore.Load(Car.ImagePath);
            if (img != null) ImageStore.DrawCover(g, img, ir);
            else
            {
                using var br = new LinearGradientBrush(ir, Theme.Deep, Theme.Cyan, 35f);
                g.FillRectangle(br, ir);
                using var shine = new SolidBrush(Color.FromArgb(22, 255, 255, 255));
                g.FillEllipse(shine, ir.Right - 120, ir.Y - 60, 220, 220);
                TextRenderer.DrawText(g, "🚗", Theme.Emoji(44), ir, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            g.Restore(state);
        }

        // status + category chips on the image
        var statusText = Car.Status.ToText();
        var sw = TextRenderer.MeasureText(statusText, Theme.Font(8.5f, FontStyle.Bold)).Width + 26;
        var pill = new Rectangle(r.X + 12, r.Y + 12, sw, 24);
        using (var pb = Theme.Round(pill, 12)) using (var wb = new SolidBrush(Color.FromArgb(240, 255, 255, 255))) g.FillPath(wb, pb);
        Theme.DrawPill(g, pill, statusText, Theme.StatusColor(Car.Status));

        var cat = Car.CategoryText;
        var cw = TextRenderer.MeasureText(cat, Theme.Font(8.5f, FontStyle.Bold)).Width + 22;
        var chip = new Rectangle(r.Right - cw - 12, r.Y + 12, cw, 24);
        using (var cb = Theme.Round(chip, 12)) using (var db = new SolidBrush(Color.FromArgb(150, 3, 4, 94))) g.FillPath(db, cb);
        TextRenderer.DrawText(g, cat, Theme.Font(8.5f, FontStyle.Bold), chip, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // ---- text
        var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, Car.Title, Theme.Font(12.5f, FontStyle.Bold), new Rectangle(r.X + 16, r.Y + 162, r.Width - 32, 24), Theme.Navy, flags);
        var sub = AppSession.IsStaff
            ? $"{Car.Year} · {Car.Color} · {Car.Plate}" : $"{Car.Year} · {Car.Color}";
        TextRenderer.DrawText(g, sub, Theme.Font(9f), new Rectangle(r.X + 16, r.Y + 188, r.Width - 32, 18), Theme.Muted, flags);

        // specs
        DrawSpec(g, "⚙", Car.Transmission.ToText(), r.X + 16, r.Y + 218);
        DrawSpec(g, "⛽", Car.FuelType.ToText(), r.X + 118, r.Y + 218);
        DrawSpec(g, "👥", $"{Car.Seats} seats", r.X + 206, r.Y + 218);

        using (var line = new Pen(Color.FromArgb(238, 243, 249))) g.DrawLine(line, r.X + 16, r.Y + 252, r.Right - 16, r.Y + 252);

        // price
        var price = Car.DailyPrice.ToString("N0");
        var pf = Theme.Font(16f, FontStyle.Bold);
        TextRenderer.DrawText(g, price, pf, new Point(r.X + 14, r.Y + 266), Theme.Blue, TextFormatFlags.NoPadding);
        var pw = TextRenderer.MeasureText(price, pf, new Size(200, 40), TextFormatFlags.NoPadding).Width;
        TextRenderer.DrawText(g, $"{AppSettings.Current.Currency} / day", Theme.Font(8.75f), new Point(r.X + 16 + pw, r.Y + 273), Theme.Muted, TextFormatFlags.NoPadding);

        // book button
        if (Car.Status != CarStatus.Maintenance)
        {
            bookRect = new Rectangle(r.Right - 108, r.Y + 262, 92, 36);
            using var bp = Theme.Round(bookRect, 10);
            using var bb = new LinearGradientBrush(bookRect, hoverBook ? Theme.Azure : Theme.Blue, hoverBook ? Theme.Sky : Theme.Cyan, 0f);
            g.FillPath(bb, bp);
            TextRenderer.DrawText(g, "Book now", Theme.Font(9.25f, FontStyle.Bold), bookRect, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        else
        {
            bookRect = Rectangle.Empty;
            TextRenderer.DrawText(g, "In workshop", Theme.Font(9f, FontStyle.Bold), new Rectangle(r.Right - 112, r.Y + 262, 100, 36),
                Theme.Danger, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    static void DrawSpec(Graphics g, string icon, string text, int x, int y)
    {
        TextRenderer.DrawText(g, icon, Theme.Emoji(9), new Point(x, y), Theme.Muted, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, text, Theme.Font(8.75f), new Point(x + 20, y + 1), Theme.Text, TextFormatFlags.NoPadding);
    }
}

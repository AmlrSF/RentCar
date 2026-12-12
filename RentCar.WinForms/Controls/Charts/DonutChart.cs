namespace RentCar.WinForms.Controls.Charts;

public record DonutSlice(string Label, decimal Value, Color Color);

/// <summary>Donut with centre total and a legend on the right.</summary>
public class DonutChart : Control
{
    List<DonutSlice> slices = new();

    public List<DonutSlice> Slices { get => slices; set { slices = value ?? new(); Invalidate(); } }
    public string CenterCaption { get; set; } = "total";

    public DonutChart()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var total = slices.Sum(s => s.Value);
        var size = Math.Min(Height - 10, (int)(Width * 0.55f));
        if (size < 60) return;
        var thick = Math.Max(16, size / 5);
        var ring = new Rectangle(8 + thick / 2, (Height - size) / 2 + thick / 2, size - thick, size - thick);

        // background ring
        using (var bg = new Pen(Color.FromArgb(238, 243, 249), thick)) g.DrawEllipse(bg, ring);

        if (total > 0)
        {
            float angle = -90;
            var visible = slices.Where(s => s.Value > 0).ToList();
            foreach (var s in visible)
            {
                var sweep = (float)(s.Value / total) * 360f;
                using var pen = new Pen(s.Color, thick) { StartCap = LineCap.Flat, EndCap = LineCap.Flat };
                var gap = visible.Count > 1 ? 2f : 0f;
                g.DrawArc(pen, ring, angle + gap / 2, Math.Max(0.5f, sweep - gap));
                angle += sweep;
            }
        }

        // centre text
        var centre = new Rectangle(ring.X, ring.Y + ring.Height / 2 - 28, ring.Width, 56);
        TextRenderer.DrawText(g, total.ToString("0"), Theme.Font(20f, FontStyle.Bold), new Rectangle(centre.X, centre.Y, centre.Width, 34),
            Theme.Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, CenterCaption, Theme.Font(8.75f), new Rectangle(centre.X, centre.Y + 34, centre.Width, 18),
            Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);

        // legend
        var lx = size + 28;
        var rowH = 38;
        var ly = (Height - slices.Count * rowH) / 2;
        foreach (var s in slices)
        {
            using (var br = new SolidBrush(s.Color)) g.FillEllipse(br, lx, ly + 12, 12, 12);
            TextRenderer.DrawText(g, s.Label, Theme.Font(9.5f), new Rectangle(lx + 20, ly + 2, Width - lx - 24, 18), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var pct = total > 0 ? s.Value / total * 100m : 0;
            TextRenderer.DrawText(g, $"{s.Value:0}  ·  {pct:0}%", Theme.Font(8.5f), new Rectangle(lx + 20, ly + 20, Width - lx - 24, 16),
                Theme.Muted, TextFormatFlags.Left | TextFormatFlags.NoPadding);
            ly += rowH;
        }
    }
}

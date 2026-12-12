namespace RentCar.WinForms.Controls.Charts;

/// <summary>Horizontal bars with labels and values (e.g. top cars by revenue).</summary>
public class BarListChart : Control
{
    List<LabelValue> data = new();
    public List<LabelValue> Data { get => data; set { data = value ?? new(); Invalidate(); } }
    public bool ShowMoney { get; set; } = true;

    public BarListChart()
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

        if (data.Count == 0)
        {
            TextRenderer.DrawText(g, "No rentals yet", Theme.Font(10f), ClientRectangle, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var max = data.Max(d => d.Value);
        if (max <= 0) max = 1;
        var rowH = Math.Min(58, Height / data.Count);
        var y = 0;
        var palette = new[] { Theme.Blue, Theme.Azure, Theme.Cyan, Theme.Sky, Theme.Light };

        for (var i = 0; i < data.Count; i++)
        {
            var d = data[i];
            TextRenderer.DrawText(g, d.Label, Theme.Font(9.5f, FontStyle.Bold), new Rectangle(0, y + 2, Width - 90, 20), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, ShowMoney ? Fmt.Compact(d.Value) + " " + AppSettings.Current.Currency : d.Value.ToString("0"),
                Theme.Font(9f, FontStyle.Bold), new Rectangle(Width - 90, y + 2, 90, 20), Theme.Muted,
                TextFormatFlags.Right | TextFormatFlags.NoPadding);

            var track = new Rectangle(0, y + 26, Width, 10);
            using (var tp = Theme.Round(track, 5)) using (var tb = new SolidBrush(Color.FromArgb(238, 243, 249))) g.FillPath(tb, tp);
            var w = Math.Max(10, (int)(track.Width * (double)(d.Value / max)));
            var bar = new Rectangle(0, track.Y, w, track.Height);
            using (var bp = Theme.Round(bar, 5))
            using (var bb = new LinearGradientBrush(bar, palette[Math.Min(i, palette.Length - 1)], Theme.Cyan, 0f))
                g.FillPath(bb, bp);
            y += rowH;
        }
    }
}

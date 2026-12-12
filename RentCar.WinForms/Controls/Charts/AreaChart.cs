namespace RentCar.WinForms.Controls.Charts;

/// <summary>Smooth gradient area chart with hover tooltip. No external chart library needed.</summary>
public class AreaChart : Control
{
    List<LabelValue> data = new();
    int hover = -1;

    public List<LabelValue> Data { get => data; set { data = value ?? new(); hover = -1; Invalidate(); } }
    public Color Accent { get; set; } = Theme.Blue;

    public AreaChart()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    Rectangle Plot => new(48, 14, Math.Max(10, Width - 48 - 20), Math.Max(10, Height - 14 - 30));

    PointF[] Points(decimal yMax)
    {
        var p = Plot;
        var n = data.Count;
        var pts = new PointF[n];
        for (var i = 0; i < n; i++)
        {
            var x = n == 1 ? p.X + p.Width / 2f : p.X + i * (p.Width / (float)(n - 1));
            var y = p.Bottom - (float)(data[i].Value / yMax) * p.Height;
            pts[i] = new PointF(x, Math.Min(p.Bottom, y));
        }
        return pts;
    }

    static decimal NiceMax(decimal max)
    {
        if (max <= 0) return 4;
        var raw = max / 4m;
        var pow = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)raw)));
        var norm = raw / pow;
        var step = norm <= 1 ? 1 : norm <= 2 ? 2 : norm <= 2.5m ? 2.5m : norm <= 5 ? 5 : 10;
        return step * pow * 4m;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (data.Count == 0) return;
        var yMax = NiceMax(data.Max(d => d.Value));
        var pts = Points(yMax);
        var best = 0;
        for (var i = 1; i < pts.Length; i++)
            if (Math.Abs(pts[i].X - e.X) < Math.Abs(pts[best].X - e.X)) best = i;
        if (best != hover) { hover = best; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        var p = Plot;

        if (data.Count == 0)
        {
            TextRenderer.DrawText(g, "No data yet", Theme.Font(10f), ClientRectangle, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var yMax = NiceMax(data.Max(d => d.Value));

        // grid + y labels
        using (var grid = new Pen(Color.FromArgb(236, 241, 247)) { DashStyle = DashStyle.Dash })
            for (var i = 0; i <= 4; i++)
            {
                var y = p.Bottom - i * p.Height / 4f;
                g.DrawLine(grid, p.X, y, p.Right, y);
                TextRenderer.DrawText(g, Fmt.Compact(yMax * i / 4m), Theme.Font(8.25f),
                    new Rectangle(0, (int)y - 9, p.X - 8, 18), Theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

        var pts = Points(yMax);

        // x labels
        for (var i = 0; i < pts.Length; i++)
            TextRenderer.DrawText(g, data[i].Label, Theme.Font(8.25f, i == hover ? FontStyle.Bold : FontStyle.Regular),
                new Rectangle((int)pts[i].X - 34, p.Bottom + 8, 68, 18), i == hover ? Theme.Navy : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);

        if (pts.Length >= 2)
        {
            using var area = new GraphicsPath();
            area.AddCurve(pts, 0.4f);
            area.AddLine(pts[^1].X, pts[^1].Y, pts[^1].X, p.Bottom);
            area.AddLine(pts[^1].X, p.Bottom, pts[0].X, p.Bottom);
            area.CloseFigure();
            using (var fill = new LinearGradientBrush(new Rectangle(p.X, p.Y - 1, p.Width, p.Height + 2),
                       Color.FromArgb(120, Accent), Color.FromArgb(6, Accent), 90f))
                g.FillPath(fill, area);

            using var line = new Pen(Accent, 3f) { LineJoin = LineJoin.Round };
            g.DrawCurve(line, pts, 0.4f);
        }

        // points
        for (var i = 0; i < pts.Length; i++)
        {
            var big = i == hover;
            var rad = big ? 6 : 4;
            using var white = new SolidBrush(Color.White);
            using var ring = new Pen(Accent, big ? 3f : 2f);
            g.FillEllipse(white, pts[i].X - rad, pts[i].Y - rad, rad * 2, rad * 2);
            g.DrawEllipse(ring, pts[i].X - rad, pts[i].Y - rad, rad * 2, rad * 2);
        }

        // tooltip
        if (hover >= 0 && hover < pts.Length)
        {
            using var guide = new Pen(Color.FromArgb(120, Accent)) { DashStyle = DashStyle.Dot };
            g.DrawLine(guide, pts[hover].X, p.Y, pts[hover].X, p.Bottom);

            var text = Fmt.Money(data[hover].Value);
            var head = data[hover].Label;
            var tw = Math.Max(TextRenderer.MeasureText(text, Theme.Font(9.5f, FontStyle.Bold)).Width,
                              TextRenderer.MeasureText(head, Theme.Font(8.5f)).Width) + 24;
            var box = new Rectangle((int)pts[hover].X - tw / 2, (int)pts[hover].Y - 58, tw, 44);
            box.X = Math.Clamp(box.X, 2, Width - tw - 2);
            if (box.Y < 2) box.Y = (int)pts[hover].Y + 14;
            using var bp = Theme.Round(box, 8);
            using var bb = new SolidBrush(Theme.Navy);
            g.FillPath(bb, bp);
            TextRenderer.DrawText(g, head, Theme.Font(8.5f), new Rectangle(box.X, box.Y + 5, box.Width, 16), Theme.Light,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, text, Theme.Font(9.5f, FontStyle.Bold), new Rectangle(box.X, box.Y + 22, box.Width, 18), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        }
    }
}

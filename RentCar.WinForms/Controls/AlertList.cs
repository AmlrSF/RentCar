namespace RentCar.WinForms.Controls;

/// <summary>Scrollable list of dashboard alerts (coloured dot, title, detail).</summary>
public class AlertList : Control
{
    const int RowHeight = 58;
    int offset;
    List<DashboardAlert> items = new();

    public List<DashboardAlert> Items { get => items; set { items = value; offset = 0; Invalidate(); } }

    public AlertList()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var max = Math.Max(0, items.Count * RowHeight - Height);
        offset = Math.Clamp(offset - Math.Sign(e.Delta) * 30, 0, max);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        if (items.Count == 0)
        {
            TextRenderer.DrawText(g, "All clear — nothing needs your attention", Theme.Font(10f), ClientRectangle,
                Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        for (var i = 0; i < items.Count; i++)
        {
            var y = i * RowHeight - offset;
            if (y + RowHeight < 0 || y > Height) continue;
            var a = items[i];
            var col = Theme.AlertColor(a.Level);

            var dot = new Rectangle(0, y + 10, 36, 36);
            using (var br = new SolidBrush(Color.FromArgb(30, col))) g.FillEllipse(br, dot);
            var glyph = a.Level == AlertLevel.Danger ? "!" : a.Level == AlertLevel.Warning ? "⏰" : "i";
            TextRenderer.DrawText(g, glyph, a.Level == AlertLevel.Warning ? Theme.Emoji(11) : Theme.Font(12f, FontStyle.Bold), dot, col,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(g, a.Title, Theme.Font(9.5f, FontStyle.Bold), new Rectangle(48, y + 9, Width - 52, 20), Theme.Text, flags);
            TextRenderer.DrawText(g, a.Detail, Theme.Font(8.75f), new Rectangle(48, y + 30, Width - 52, 18), Theme.Muted, flags);

            using var pen = new Pen(Color.FromArgb(238, 243, 249));
            g.DrawLine(pen, 48, y + RowHeight - 1, Width, y + RowHeight - 1);
        }
    }
}

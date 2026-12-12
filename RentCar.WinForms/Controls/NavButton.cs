namespace RentCar.WinForms.Controls;

/// <summary>Sidebar entry: emoji icon + title, highlighted when active.</summary>
public class NavButton : Control
{
    bool hover, active, collapsed;

    public string Key { get; init; } = "";
    public string Icon { get; init; } = "";
    public string Title { get; init; } = "";

    public bool Active { get => active; set { active = value; Invalidate(); } }
    public bool Collapsed { get => collapsed; set { collapsed = value; Invalidate(); } }

    public NavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Height = 50;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(12, 4, Width - 24, Height - 8);

        if (active)
        {
            using var path = Theme.Round(r, 12);
            using var br = new LinearGradientBrush(r, Theme.Blue, Theme.Azure, 0f);
            g.FillPath(br, path);
            using var bar = new SolidBrush(Theme.Cyan);
            g.FillRectangle(bar, 0, 12, 4, Height - 24);
        }
        else if (hover)
        {
            using var path = Theme.Round(r, 12);
            using var br = new SolidBrush(Color.FromArgb(28, 255, 255, 255));
            g.FillPath(br, path);
        }

        var color = active ? Color.White : hover ? Color.White : Theme.Mist;
        var iconRect = collapsed ? r : new Rectangle(r.X + 6, r.Y, 36, r.Height);
        TextRenderer.DrawText(g, Icon, Theme.Emoji(13), iconRect, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        if (!collapsed)
            TextRenderer.DrawText(g, Title, Theme.Font(10.5f, active ? FontStyle.Bold : FontStyle.Regular),
                new Rectangle(r.X + 48, r.Y, r.Width - 52, r.Height), color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}

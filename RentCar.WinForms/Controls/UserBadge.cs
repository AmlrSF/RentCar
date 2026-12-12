namespace RentCar.WinForms.Controls;

/// <summary>Avatar + name + role in the top bar. Raise Click to open the user menu.</summary>
public class UserBadge : Control
{
    bool hover;

    public UserBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Size = new Size(250, 72);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var u = AppSession.CurrentUser;
        if (u == null) return;

        var box = new Rectangle(4, 12, Width - 12, Height - 24);
        if (hover)
        {
            using var p = Theme.Round(box, 12);
            using var b = new SolidBrush(Color.FromArgb(244, 248, 252));
            g.FillPath(b, p);
        }
        Theme.DrawAvatar(g, new Rectangle(box.X + 8, box.Y + 5, 38, 38), u.Initials);
        var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, u.FullName, Theme.Font(9.75f, FontStyle.Bold), new Rectangle(box.X + 56, box.Y + 6, box.Width - 90, 20), Theme.Text, flags);
        TextRenderer.DrawText(g, u.RoleText, Theme.Font(8.5f), new Rectangle(box.X + 56, box.Y + 26, box.Width - 90, 16), Theme.PillColor(u.RoleText), flags);
        TextRenderer.DrawText(g, "▾", Theme.Font(9f), new Rectangle(box.Right - 28, box.Y, 24, box.Height), Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

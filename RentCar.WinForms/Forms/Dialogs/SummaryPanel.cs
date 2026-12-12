namespace RentCar.WinForms.Forms.Dialogs;

/// <summary>Tinted box with a small line and a big highlighted line (price summaries).</summary>
public class SummaryPanel : Panel
{
    string line1 = "", line2 = "", line3 = "";

    public SummaryPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void Set(string small, string big, string extra = "")
    {
        line1 = small; line2 = big; line3 = extra; Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Theme.Backdrop(Parent));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.Round(r, 12);
        using var br = new LinearGradientBrush(r, Color.FromArgb(235, 248, 253), Color.FromArgb(214, 242, 250), 0f);
        g.FillPath(br, path);
        using var pen = new Pen(Theme.Mist);
        g.DrawPath(pen, path);

        var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, line1, Theme.Font(9.5f), new Rectangle(18, 12, Width - 36, 20), Theme.Muted, flags);
        TextRenderer.DrawText(g, line2, Theme.Font(16f, FontStyle.Bold), new Rectangle(18, 32, Width - 36, 32), Theme.Deep, flags);
        if (line3.Length > 0)
            TextRenderer.DrawText(g, line3, Theme.Font(9f, FontStyle.Bold), new Rectangle(18, 66, Width - 36, 18), Theme.Blue, flags);
    }
}

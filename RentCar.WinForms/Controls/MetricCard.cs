namespace RentCar.WinForms.Controls;

/// <summary>KPI tile: icon, caption, big number and a small sub line.</summary>
public class MetricCard : Card
{
    string caption = "", value = "", icon = "", subText = "";
    Color accent = Theme.Blue, subColor = Theme.Muted;

    public string Caption { get => caption; set { caption = value; Invalidate(); } }
    public string Value { get => value; set { this.value = value; Invalidate(); } }
    public string Icon { get => icon; set { icon = value; Invalidate(); } }
    public string SubText { get => subText; set { subText = value; Invalidate(); } }
    public Color Accent { get => accent; set { accent = value; Invalidate(); } }
    public Color SubColor { get => subColor; set { subColor = value; Invalidate(); } }

    public MetricCard()
    {
        Body.Visible = false;
        Padding = Padding.Empty;
        MinimumSize = new Size(150, 110);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var circle = new Rectangle(18, 18, 46, 46);
        using (var br = new SolidBrush(Color.FromArgb(30, accent))) g.FillEllipse(br, circle);
        TextRenderer.DrawText(g, icon, Theme.Emoji(15), circle, accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var flags = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        TextRenderer.DrawText(g, caption, Theme.Font(9.25f), new Rectangle(76, 18, Width - 88, 20), Theme.Muted, flags);
        TextRenderer.DrawText(g, value, Theme.Font(19f, FontStyle.Bold), new Rectangle(76, 36, Width - 88, 34), Theme.Navy, flags);
        if (subText.Length > 0)
            TextRenderer.DrawText(g, subText, Theme.Font(8.75f, FontStyle.Bold), new Rectangle(18, Height - 34, Width - 30, 20), subColor, flags);
    }
}

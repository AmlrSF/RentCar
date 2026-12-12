namespace RentCar.WinForms.Controls;

public enum ButtonKind { Primary, Outline, Soft, Danger, Ghost }

/// <summary>Flat rounded button. Set Text first, then Width if you want a fixed width.</summary>
public class ModernButton : Button
{
    bool hover, down;
    ButtonKind kind = ButtonKind.Primary;

    public ButtonKind Kind { get => kind; set { kind = value; Invalidate(); } }

    public ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Theme.Font(9.75f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        Height = 40;
        Margin = new Padding(0, 0, 10, 0);
        FitWidth();
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); FitWidth(); Invalidate(); }

    void FitWidth()
    {
        var w = TextRenderer.MeasureText(Text ?? "", Theme.Font(9.75f, FontStyle.Bold)).Width + 40;
        Width = Math.Max(96, w);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Backdrop(Parent));
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.Round(r, 10);
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        Color textColor;

        if (!Enabled)
        {
            using var b = new SolidBrush(Color.FromArgb(235, 240, 246));
            g.FillPath(b, path);
            textColor = Color.FromArgb(160, 172, 190);
        }
        else
        {
            switch (kind)
            {
                case ButtonKind.Primary:
                {
                    var c1 = down ? Theme.Deep : hover ? Theme.Azure : Theme.Blue;
                    var c2 = down ? Theme.Blue : hover ? Theme.Sky : Theme.Cyan;
                    using var br = new LinearGradientBrush(r, c1, c2, 0f);
                    g.FillPath(br, path);
                    textColor = Color.White;
                    break;
                }
                case ButtonKind.Danger:
                {
                    using var br = new SolidBrush(down ? Color.FromArgb(190, 30, 60) : hover ? Color.FromArgb(225, 50, 80) : Theme.Danger);
                    g.FillPath(br, path);
                    textColor = Color.White;
                    break;
                }
                case ButtonKind.Soft:
                {
                    using var br = new SolidBrush(hover ? Theme.Mist : Theme.Pale);
                    g.FillPath(br, path);
                    textColor = Theme.Deep;
                    break;
                }
                case ButtonKind.Outline:
                {
                    if (hover) { using var br = new SolidBrush(Color.FromArgb(24, Theme.Blue)); g.FillPath(br, path); }
                    using var pen = new Pen(Theme.Blue, 1.5f);
                    g.DrawPath(pen, path);
                    textColor = Theme.Blue;
                    break;
                }
                default: // Ghost
                {
                    if (hover) { using var br = new SolidBrush(Color.FromArgb(22, Theme.Blue)); g.FillPath(br, path); }
                    textColor = Theme.Blue;
                    break;
                }
            }
        }
        TextRenderer.DrawText(g, Text, Font, r, textColor, flags);
    }
}

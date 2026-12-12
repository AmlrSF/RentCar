namespace RentCar.WinForms.Controls;

/// <summary>Rounded border + focus ring around a standard input control.</summary>
public abstract class InputChrome : Panel
{
    Control? inner;
    bool focused;

    protected InputChrome()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 44;
        BackColor = Color.White;
    }

    protected void Attach(Control c)
    {
        inner = c;
        c.BackColor = Color.White;
        c.ForeColor = Theme.Text;
        c.Enter += (_, _) => { focused = true; Invalidate(); };
        c.Leave += (_, _) => { focused = false; Invalidate(); };
        Controls.Add(c);
        PositionInner();
    }

    protected void PositionInner()
    {
        if (inner == null) return;
        if (inner is TextBox { Multiline: true })
            inner.SetBounds(12, 10, Math.Max(10, Width - 24), Math.Max(10, Height - 20));
        else
            inner.SetBounds(12, Math.Max(0, (Height - inner.Height) / 2), Math.Max(10, Width - 24), inner.Height);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); PositionInner(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Theme.Backdrop(Parent));

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var fillColor = Enabled ? Color.White : Color.FromArgb(244, 247, 251);
        if (inner != null) inner.BackColor = fillColor;
        using var path = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 10);
        using var fill = new SolidBrush(fillColor);
        using var pen = new Pen(focused ? Theme.Cyan : Theme.InputBorder, focused ? 2f : 1.2f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(pen, path);
    }
}

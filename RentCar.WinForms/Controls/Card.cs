namespace RentCar.WinForms.Controls;

/// <summary>White rounded panel with a soft border and an optional title.</summary>
public class Card : Panel
{
    readonly Label titleLabel = new()
    {
        Dock = DockStyle.Top, Height = 36, Visible = false, ForeColor = Theme.Navy, UseMnemonic = false,
        Font = Theme.Font(11.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft
    };

    public int Radius { get; set; } = 16;
    /// <summary>Put your content in here.</summary>
    public Panel Body { get; } = new() { Dock = DockStyle.Fill, BackColor = Color.White };

    public string Title
    {
        get => titleLabel.Text;
        set { titleLabel.Text = value; titleLabel.Visible = !string.IsNullOrEmpty(value); }
    }

    public Card()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
        Padding = new Padding(18);
        Margin = new Padding(8);
        Controls.Add(Body);          // fill first, title docks on top of it
        Controls.Add(titleLabel);
    }

    protected override void OnPaintBackground(PaintEventArgs e) =>
        e.Graphics.Clear(Theme.Backdrop(Parent));

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.Round(r, Radius);
        using var fill = new SolidBrush(Color.White);
        using var pen = new Pen(Theme.Border);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(pen, path);
    }
}

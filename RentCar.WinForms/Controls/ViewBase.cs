namespace RentCar.WinForms.Controls;

/// <summary>Page shell: title + subtitle + action buttons on top, content area below.</summary>
public abstract class ViewBase : UserControl
{
    protected readonly Panel Header = new() { Dock = DockStyle.Top, Height = 94, BackColor = Theme.Bg };
    protected readonly Panel Body = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(20, 0, 20, 16) };
    protected readonly FlowLayoutPanel Actions = new()
    {
        Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Theme.Bg,
        FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 28, 28, 0)
    };
    readonly Label subtitleLabel;

    protected ViewBase(string title, string subtitle)
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Bg;
        DoubleBuffered = true;

        var left = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        var t = UI.Text(title, 20f, true, Theme.Navy);
        t.Location = new Point(28, 16);
        subtitleLabel = UI.Text(subtitle, 10f, false, Theme.Muted);
        subtitleLabel.Location = new Point(30, 56);
        left.Controls.Add(t);
        left.Controls.Add(subtitleLabel);

        Header.Controls.Add(left);       // fill first
        Header.Controls.Add(Actions);    // then right-docked actions
        Controls.Add(Body);
        Controls.Add(Header);
    }

    protected void SetSubtitle(string text) => subtitleLabel.Text = text;
    protected void AddAction(Control button) => Actions.Controls.Add(button);

    /// <summary>Row for search box + filters (place it above the content, added after the content).</summary>
    protected static FlowLayoutPanel NewFilterBar() => new()
    {
        Dock = DockStyle.Top, Height = 62, WrapContents = false, BackColor = Theme.Bg,
        Padding = new Padding(8, 8, 8, 6)
    };

    /// <summary>Runs reload 300 ms after the user stops typing.</summary>
    protected static void Debounce(ModernTextBox box, Action reload)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) => { timer.Stop(); reload(); };
        box.TextChanged += (_, _) => { timer.Stop(); timer.Start(); };
        box.Disposed += (_, _) => timer.Dispose();
    }

    protected static Control FilterItem(Control c, int width)
    {
        c.Width = width;
        c.Margin = new Padding(0, 0, 12, 0);
        return c;
    }
}

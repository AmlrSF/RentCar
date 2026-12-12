namespace RentCar.WinForms.Helpers;

/// <summary>Small factory + message helpers used by every form.</summary>
public static class UI
{
    public static Label Text(string text, float size = 10f, bool bold = false, Color? color = null,
        ContentAlignment align = ContentAlignment.MiddleLeft)
    {
        return new Label
        {
            Text = text, AutoSize = true, BackColor = Color.Transparent, TextAlign = align, UseMnemonic = false,
            Font = Theme.Font(size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color ?? Theme.Text
        };
    }

    /// <summary>Caption above an input, used to build forms.</summary>
    public static Control Field(string caption, Control input)
    {
        var p = new Panel { Height = 22 + input.Height + 10, Dock = DockStyle.Fill, Margin = new Padding(8, 0, 8, 4), BackColor = Color.Transparent };
        var cap = new Label
        {
            Text = caption, Dock = DockStyle.Top, Height = 22, ForeColor = Theme.Muted, UseMnemonic = false,
            Font = Theme.Font(9f, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft
        };
        input.Dock = DockStyle.Top;
        p.Controls.Add(input);
        p.Controls.Add(cap);
        return p;
    }

    public static CheckBox Check(string text, bool value = false) => new()
    {
        Text = text, Checked = value, Font = Theme.Font(10f), ForeColor = Theme.Text,
        AutoSize = true, BackColor = Color.Transparent, Cursor = Cursors.Hand
    };

    // ------------------------------------------------------------ messages
    public static void Info(IWin32Window? owner, string message, string title = "RentCar") =>
        MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Warn(IWin32Window? owner, string message, string title = "RentCar") =>
        MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Confirm(IWin32Window? owner, string message, string title = "Please confirm") =>
        MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>
    /// Runs an action and shows friendly errors. Returns true when it succeeded.
    /// Business rule errors are shown as warnings, unexpected errors are logged.
    /// </summary>
    public static bool Try(IWin32Window? owner, Action action)
    {
        try { action(); return true; }
        catch (RentCarException ex) { Warn(owner, ex.Message); }
        catch (Exception ex)
        {
            AppLogger.Error(ex);
            MessageBox.Show(owner, "Something went wrong:\n" + ex.Message + "\n\nDetails were saved to the log file.",
                "RentCar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        return false;
    }
}

namespace RentCar.WinForms.Controls;

/// <summary>
/// Base for every dialog: gradient header, scrolling two-column field grid and a footer with Save / Cancel.
/// Derived forms add fields in their constructor and override <see cref="OnSave"/>.
/// </summary>
public abstract class FormDialog : Form
{
    readonly Panel header = new() { Dock = DockStyle.Top, Height = 88 };
    readonly Panel footer = new() { Dock = DockStyle.Bottom, Height = 74, BackColor = Color.FromArgb(247, 250, 253) };
    readonly Panel scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
    readonly Label errorLabel = new()
    {
        Dock = DockStyle.Fill, ForeColor = Theme.Danger, Font = Theme.Font(9.5f, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(24, 0, 8, 0)
    };
    readonly FlowLayoutPanel buttons = new()
    {
        Dock = DockStyle.Right, AutoSize = true, WrapContents = false,
        FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 16, 20, 0)
    };
    int col, row;

    protected TableLayoutPanel Grid { get; } = new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 2, Padding = new Padding(16, 10, 16, 10), BackColor = Color.White
    };
    protected ModernButton? SaveButton { get; }
    protected ModernButton CancelBtn { get; }

    protected FormDialog(string title, string subtitle = "", int width = 760, string? saveText = "Save",
        string cancelText = "Cancel")
    {
        Text = title;
        Font = Theme.Font(10f);
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(width, 600);

        // header
        header.Paint += (s, e) =>
        {
            using var br = new LinearGradientBrush(header.ClientRectangle, Theme.Navy, Theme.Blue, 0f);
            e.Graphics.FillRectangle(br, header.ClientRectangle);
            using var glow = new SolidBrush(Color.FromArgb(24, Theme.Light));
            e.Graphics.FillEllipse(glow, header.Width - 140, -60, 220, 220);
        };
        var titleLabel = new Label { Text = title, UseMnemonic = false, AutoSize = true, ForeColor = Color.White, BackColor = Color.Transparent,
            Font = Theme.Font(16f, FontStyle.Bold), Location = new Point(24, 16) };
        var subLabel = new Label { Text = subtitle, UseMnemonic = false, AutoSize = true, ForeColor = Theme.Pale, BackColor = Color.Transparent,
            Font = Theme.Font(9.5f), Location = new Point(26, 52) };
        header.Controls.Add(titleLabel);
        header.Controls.Add(subLabel);

        // footer
        footer.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawLine(p, 0, 0, footer.Width, 0); };
        CancelBtn = new ModernButton { Text = cancelText, Kind = ButtonKind.Outline, Margin = new Padding(10, 0, 0, 0) };
        CancelBtn.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        if (saveText != null)
        {
            SaveButton = new ModernButton { Text = saveText, Margin = new Padding(10, 0, 0, 0) };
            SaveButton.Click += (_, _) => SaveClicked();
            buttons.Controls.Add(SaveButton);
            AcceptButton = SaveButton;
        }
        buttons.Controls.Add(CancelBtn);
        CancelButton = CancelBtn;
        footer.Controls.Add(errorLabel);     // fill first
        footer.Controls.Add(buttons);

        scroll.Controls.Add(Grid);
        Controls.Add(scroll);
        Controls.Add(footer);
        Controls.Add(header);
    }

    // ------------------------------------------------------------ building blocks
    protected void AddField(string caption, Control input, bool full = false)
    {
        var field = UI.Field(caption, input);
        if (full && col == 1) { col = 0; row++; }
        Place(field, full ? 0 : col, row, full ? 2 : 1);
        if (full) { col = 0; row++; }
        else if (++col == 2) { col = 0; row++; }
    }

    protected void AddSection(string text)
    {
        if (col == 1) { col = 0; row++; }
        var l = new Label
        {
            Text = text.ToUpper(), UseMnemonic = false, Dock = DockStyle.Fill, Height = 42, ForeColor = Theme.Blue,
            Font = Theme.Font(9f, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft, Margin = new Padding(8, 6, 8, 4)
        };
        Place(l, 0, row, 2);
        row++;
    }

    /// <summary>Full-width custom control (summary panel, grid, picture...).</summary>
    protected void AddFull(Control c, int height)
    {
        if (col == 1) { col = 0; row++; }
        c.Height = height;
        c.Dock = DockStyle.Fill;
        c.Margin = new Padding(8, 4, 8, 6);
        Place(c, 0, row, 2);
        row++;
    }

    /// <summary>Read-only "caption: value" pair.</summary>
    protected void AddInfo(string caption, string value, bool full = false)
    {
        var v = new Label
        {
            Text = string.IsNullOrWhiteSpace(value) ? "—" : value, Height = 40, AutoSize = false,
            Font = Theme.Font(10.5f, FontStyle.Bold), ForeColor = Theme.Navy, TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        AddField(caption, v, full);
    }

    void Place(Control c, int column, int r, int span)
    {
        while (Grid.RowStyles.Count <= r) Grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Grid.RowCount = Math.Max(Grid.RowCount, r + 1);
        while (Grid.ColumnStyles.Count < 2) Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Grid.Controls.Add(c, column, r);
        if (span > 1) Grid.SetColumnSpan(c, span);
    }

    protected void AddFooterButton(ModernButton b) => buttons.Controls.Add(b);
    protected void ShowError(string message) => errorLabel.Text = message;

    // ------------------------------------------------------------ behaviour
    /// <summary>Validate and save. Return true to close the dialog, false (or throw) to stay open.</summary>
    protected virtual bool OnSave() => true;

    void SaveClicked()
    {
        ShowError("");
        ValidateChildren();
        try
        {
            if (OnSave()) { DialogResult = DialogResult.OK; Close(); }
        }
        catch (RentCarException ex) { ShowError(ex.Message); }
        catch (Exception ex)
        {
            AppLogger.Error(ex);
            ShowError("Unexpected error: " + ex.Message);
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var content = Grid.GetPreferredSize(new Size(ClientSize.Width, 0)).Height + 24;
        var wanted = header.Height + footer.Height + Math.Max(160, content);
        var max = (int)(Screen.FromControl(this).WorkingArea.Height * 0.92);
        ClientSize = new Size(ClientSize.Width, Math.Min(wanted, max));
        if (Owner != null || Parent != null) CenterToParent(); else CenterToScreen();
    }
}

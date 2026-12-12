namespace RentCar.WinForms.Views;

/// <summary>Own profile: personal details and password change (all roles).</summary>
public class ProfileView : ViewBase
{
    readonly IAuthService auth = new AuthService();
    readonly User user = AppSession.CurrentUser!;

    readonly ModernTextBox name = new();
    readonly ModernTextBox email = new() { ReadOnly = true };
    readonly ModernTextBox phone = new() { Placeholder = "+212 6xx xxx xxx" };
    readonly ModernTextBox current = new() { Password = true, Placeholder = "Current password" };
    readonly ModernTextBox newPass = new() { Password = true, Placeholder = "New password" };
    readonly ModernTextBox confirm = new() { Password = true, Placeholder = "Repeat new password" };

    public ProfileView() : base("My profile", "Your account details and security")
    {
        name.Text = user.FullName; email.Text = user.Email; phone.Text = user.Phone ?? "";

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Bg };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 820, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // ---- identity card
        var identity = new Card { Dock = DockStyle.Fill };
        var paint = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Color.White };
        paint.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var cx = paint.Width / 2;
            Theme.DrawAvatar(g, new Rectangle(cx - 52, 24, 104, 104), user.Initials);
            var center = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, user.FullName, Theme.Font(16f, FontStyle.Bold), new Rectangle(0, 148, paint.Width, 30), Theme.Navy, center);
            Theme.DrawPill(g, new Rectangle(cx - 50, 186, 100, 28), user.RoleText, Theme.PillColor(user.RoleText), 9f);
            TextRenderer.DrawText(g, user.Email, Theme.Font(10f), new Rectangle(0, 232, paint.Width, 20), Theme.Muted, center);
            if (!string.IsNullOrEmpty(user.Phone))
                TextRenderer.DrawText(g, user.Phone, Theme.Font(10f), new Rectangle(0, 256, paint.Width, 20), Theme.Muted, center);
            TextRenderer.DrawText(g, "Member since " + user.CreatedAt.ToString("MMMM yyyy"), Theme.Font(9.5f),
                new Rectangle(0, 300, paint.Width, 20), Theme.Muted, center);
            if (!string.IsNullOrEmpty(user.GoogleId))
                TextRenderer.DrawText(g, "✔ Google account linked", Theme.Font(9.5f, FontStyle.Bold),
                    new Rectangle(0, 328, paint.Width, 20), Theme.Success, center);
        };
        identity.Body.Controls.Add(paint);

        // ---- right column
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Bg };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var info = new Card { Dock = DockStyle.Fill, Title = "Personal information", Margin = new Padding(8, 8, 8, 8) };
        var saveInfo = new ModernButton { Text = "Save changes" };
        saveInfo.Click += (_, _) => SaveProfile();
        info.Body.Controls.Add(Stack(
            UI.Field("Full name", name), UI.Field("Email (cannot be changed)", email), UI.Field("Phone", phone), ButtonRow(saveInfo)));

        var security = new Card { Dock = DockStyle.Fill, Title = user.HasPassword ? "Change password" : "Set a password", Margin = new Padding(8, 8, 8, 8) };
        var savePass = new ModernButton { Text = "Update password" };
        savePass.Click += (_, _) => ChangePassword();
        var fields = new List<Control>();
        if (user.HasPassword) fields.Add(UI.Field("Current password", current));
        fields.Add(UI.Field("New password", newPass));
        fields.Add(UI.Field("Confirm new password", confirm));
        fields.Add(ButtonRow(savePass));
        security.Body.Controls.Add(Stack(fields.ToArray()));

        right.Controls.Add(info, 0, 0);
        right.Controls.Add(security, 0, 1);
        layout.Controls.Add(identity, 0, 0);
        layout.Controls.Add(right, 1, 0);

        scroll.Controls.Add(layout);
        Body.Controls.Add(scroll);
    }

    static Control ButtonRow(Control button)
    {
        var p = new Panel { Height = 54, Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(8, 6, 8, 0) };
        button.Location = new Point(0, 8);
        p.Controls.Add(button);
        return p;
    }

    static TableLayoutPanel Stack(params Control[] rows)
    {
        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, BackColor = Color.White
        };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var r in rows)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(r, 0, t.RowCount++);
        }
        return t;
    }

    void SaveProfile()
    {
        if (!UI.Try(this, () => auth.UpdateProfile(user.Id, name.Text, phone.Text))) return;
        user.FullName = AppSession.CurrentUser!.FullName;
        user.Phone = AppSession.CurrentUser.Phone;
        MainForm.Current?.RefreshUser();
        UI.Info(this, "Your profile was updated.");
        Invalidate(true);
    }

    void ChangePassword()
    {
        if (newPass.Text != confirm.Text) { UI.Warn(this, "The two passwords do not match."); return; }
        if (!UI.Try(this, () => auth.ChangePassword(user.Id, current.Text, newPass.Text))) return;
        current.Text = newPass.Text = confirm.Text = "";
        UI.Info(this, "Your password was changed.");
    }
}

namespace RentCar.WinForms.Views;

public class UsersView : ViewBase
{
    readonly IUserService svc = new UserService();
    readonly ModernGrid grid = new() { EmptyText = "No users found" };
    readonly ModernTextBox search = new() { Placeholder = "🔍  Search name or email..." };
    readonly ModernSelect role = ModernSelect.ForEnum<UserRole>("All roles");
    readonly ModernButton btnEdit = new() { Text = "Edit", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnReset = new() { Text = "Reset password", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnToggle = new() { Text = "Disable", Kind = ButtonKind.Outline, Height = 38 };

    public UsersView() : base("Users", "Accounts and roles: Admin, Renter and Client")
    {
        var add = new ModernButton { Text = "＋  New user" };
        add.Click += (_, _) =>
        {
            using var dlg = new UserEditForm();
            if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
        };
        AddAction(add);

        grid.AddText(nameof(User.FullName), "Name", 20);
        grid.AddText(nameof(User.Email), "Email", 24);
        grid.AddText(nameof(User.Phone), "Phone", 14);
        grid.AddPill(nameof(User.RoleText), "Role", 12);
        grid.AddPill(nameof(User.StatusText), "Status", 12);
        grid.AddText(nameof(User.LastLoginText), "Last sign-in", 16);
        grid.AddText(nameof(User.CreatedText), "Created", 12);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(2) };
        card.Body.Controls.Add(grid);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, WrapContents = false, Padding = new Padding(8, 4, 8, 4), BackColor = Theme.Bg };
        actions.Controls.AddRange(new Control[] { btnEdit, btnReset, btnToggle });

        var bar = NewFilterBar();
        bar.Controls.Add(FilterItem(search, 340));
        bar.Controls.Add(FilterItem(role, 200));

        Body.Controls.Add(card);
        Body.Controls.Add(actions);
        Body.Controls.Add(bar);

        Debounce(search, Reload);
        role.SelectionChanged += (_, _) => Reload();
        grid.SelectionChanged += (_, _) => UpdateButtons();
        grid.DoubleClick += (_, _) => Edit();
        btnEdit.Click += (_, _) => Edit();
        btnReset.Click += (_, _) =>
        {
            var u = grid.Selected<User>();
            if (u == null) return;
            using var dlg = new PasswordPromptForm(u.FullName);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            if (UI.Try(this, () => svc.ResetPassword(u.Id, dlg.NewPassword)))
                UI.Info(this, "Password updated.");
        };
        btnToggle.Click += (_, _) =>
        {
            var u = grid.Selected<User>();
            if (u == null) return;
            if (UI.Try(this, () => svc.SetActive(u.Id, !u.IsActive))) Reload();
        };
        Reload();
    }

    void Edit()
    {
        var u = grid.Selected<User>();
        if (u == null) return;
        using var dlg = new UserEditForm(u);
        if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
    }

    void Reload()
    {
        List<User> list = new();
        if (!UI.Try(this, () => list = svc.Search(search.Text, role.EnumValue<UserRole>()))) return;
        grid.Bind(list);
        UpdateButtons();
    }

    void UpdateButtons()
    {
        var u = grid.Selected<User>();
        btnEdit.Enabled = btnReset.Enabled = btnToggle.Enabled = u != null;
        btnToggle.Text = u?.IsActive == false ? "Enable" : "Disable";
    }
}

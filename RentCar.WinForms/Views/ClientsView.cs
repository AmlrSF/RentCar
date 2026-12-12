namespace RentCar.WinForms.Views;

public class ClientsView : ViewBase
{
    readonly IClientService svc = new ClientService();
    readonly ModernGrid grid = new() { EmptyText = "No clients found" };
    readonly ModernTextBox search = new() { Placeholder = "🔍  Search name, phone, email, ID, licence..." };
    readonly ModernSelect filter = new();
    readonly ModernButton btnEdit = new() { Text = "Edit", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnBlacklist = new() { Text = "Blacklist", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnDelete = new() { Text = "Delete", Kind = ButtonKind.Outline, Height = 38 };
    readonly ModernButton btnRent = new() { Text = "Book a car", Kind = ButtonKind.Soft, Height = 38 };

    public ClientsView() : base("Clients", "Customers, driving licences and rental history")
    {
        var add = new ModernButton { Text = "＋  New client" };
        add.Click += (_, _) =>
        {
            using var dlg = new ClientEditForm();
            if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
        };
        AddAction(add);

        grid.AddText(nameof(ClientListItem.FullName), "Name", 17);
        grid.AddText(nameof(ClientListItem.Phone), "Phone", 13);
        grid.AddText(nameof(ClientListItem.City), "City", 9);
        grid.AddText(nameof(ClientListItem.NationalId), "ID number", 11);
        grid.AddText(nameof(ClientListItem.LicenseNumber), "Licence", 12);
        grid.AddText(nameof(ClientListItem.LicenseExpiryText), "Licence expiry", 11);
        grid.AddText(nameof(ClientListItem.RentalsCount), "Rentals", 7, null, true);
        grid.AddMoney(nameof(ClientListItem.TotalSpent), "Total paid", 12);
        grid.AddPill(nameof(ClientListItem.StandingText), "Standing", 13);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(2) };
        card.Body.Controls.Add(grid);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, WrapContents = false, Padding = new Padding(8, 4, 8, 4), BackColor = Theme.Bg };
        actions.Controls.AddRange(new Control[] { btnEdit, btnRent, btnBlacklist });
        if (AppSession.Can(Permission.ManageUsers)) actions.Controls.Add(btnDelete);

        filter.SetOptions(new[] { new Option("All clients", false), new Option("Blacklisted only", true) });
        var bar = NewFilterBar();
        bar.Controls.Add(FilterItem(search, 380));
        bar.Controls.Add(FilterItem(filter, 200));

        Body.Controls.Add(card);
        Body.Controls.Add(actions);
        Body.Controls.Add(bar);

        Debounce(search, () => Reload());
        filter.SelectionChanged += (_, _) => Reload();
        grid.SelectionChanged += (_, _) => UpdateButtons();
        grid.DoubleClick += (_, _) => Edit();
        btnEdit.Click += (_, _) => Edit();
        btnRent.Click += (_, _) =>
        {
            using var dlg = new RentalEditForm();
            if (dlg.ShowDialog(this) == DialogResult.OK) MainForm.GoTo("rentals");
        };
        btnBlacklist.Click += (_, _) =>
        {
            var c = grid.Selected<ClientListItem>();
            if (c == null) return;
            var make = !c.IsBlacklisted;
            if (make && !UI.Confirm(this, $"Blacklist {c.FullName}? They will not be able to rent cars.")) return;
            if (UI.Try(this, () => svc.SetBlacklisted(c.Id, make))) Reload();
        };
        btnDelete.Click += (_, _) =>
        {
            var c = grid.Selected<ClientListItem>();
            if (c == null || !UI.Confirm(this, $"Delete {c.FullName}? This cannot be undone.")) return;
            if (UI.Try(this, () => svc.Delete(c.Id))) Reload();
        };
        Reload();
    }

    void Edit()
    {
        var c = grid.Selected<ClientListItem>();
        if (c == null) return;
        using var dlg = new ClientEditForm(c);
        if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
    }

    void Reload()
    {
        List<ClientListItem> list = new();
        if (!UI.Try(this, () => list = svc.Search(search.Text, filter.Value is true))) return;
        grid.Bind(list);
        UpdateButtons();
    }

    void UpdateButtons()
    {
        var c = grid.Selected<ClientListItem>();
        btnEdit.Enabled = btnDelete.Enabled = btnBlacklist.Enabled = btnRent.Enabled = c != null;
        btnBlacklist.Text = c?.IsBlacklisted == true ? "Remove blacklist" : "Blacklist";
    }
}

namespace RentCar.WinForms.Views;

public class MaintenanceView : ViewBase
{
    readonly IMaintenanceService svc = new MaintenanceService();
    readonly bool canManage = AppSession.Can(Permission.ManageMaintenance);
    readonly ModernGrid grid = new() { EmptyText = "No maintenance records" };
    readonly ModernTextBox search = new() { Placeholder = "🔍  Search car, plate, workshop..." };
    readonly ModernSelect filter = new();
    readonly ModernButton btnEdit = new() { Text = "Edit", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnDone = new() { Text = "Mark as done", Kind = ButtonKind.Soft, Height = 38 };

    public MaintenanceView() : base("Maintenance", "Workshop visits, services and costs")
    {
        if (canManage)
        {
            var add = new ModernButton { Text = "＋  New record" };
            add.Click += (_, _) =>
            {
                using var dlg = new MaintenanceForm();
                if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
            };
            AddAction(add);
        }

        grid.AddText(nameof(MaintenanceListItem.ServiceText), "Date", 12);
        grid.AddText(nameof(MaintenanceListItem.CarTitle), "Car", 16);
        grid.AddText(nameof(MaintenanceListItem.Plate), "Plate", 11);
        grid.AddText(nameof(MaintenanceListItem.TypeText), "Type", 11);
        grid.AddText(nameof(MaintenanceListItem.Description), "Description", 22);
        grid.AddMoney(nameof(MaintenanceListItem.Cost), "Cost", 11);
        grid.AddText(nameof(MaintenanceListItem.Workshop), "Workshop", 12);
        grid.AddText(nameof(MaintenanceListItem.NextDueText), "Next due", 11);
        grid.AddPill(nameof(MaintenanceListItem.StatusText), "Status", 13);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(2) };
        card.Body.Controls.Add(grid);

        filter.SetOptions(new[] { new Option("All records", null), new Option("In workshop", false), new Option("Completed", true) });
        var bar = NewFilterBar();
        bar.Controls.Add(FilterItem(search, 340));
        bar.Controls.Add(FilterItem(filter, 200));

        Body.Controls.Add(card);
        if (canManage)
        {
            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, WrapContents = false, Padding = new Padding(8, 4, 8, 4), BackColor = Theme.Bg };
            actions.Controls.AddRange(new Control[] { btnEdit, btnDone });
            Body.Controls.Add(actions);
        }
        Body.Controls.Add(bar);

        Debounce(search, Reload);
        filter.SelectionChanged += (_, _) => Reload();
        grid.SelectionChanged += (_, _) => UpdateButtons();
        if (canManage) grid.DoubleClick += (_, _) => Edit();
        btnEdit.Click += (_, _) => Edit();
        btnDone.Click += (_, _) =>
        {
            var m = grid.Selected<MaintenanceListItem>();
            if (m != null && UI.Try(this, () => svc.Complete(m.Id))) Reload();
        };
        Reload();
    }

    void Edit()
    {
        var m = grid.Selected<MaintenanceListItem>();
        if (m == null) return;
        MaintenanceRecord? rec = null;
        if (!UI.Try(this, () => rec = svc.GetById(m.Id)) || rec == null) return;
        using var dlg = new MaintenanceForm(rec);
        if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
    }

    void Reload()
    {
        List<MaintenanceListItem> list = new();
        if (!UI.Try(this, () => list = svc.Search(search.Text, filter.Value as bool?))) return;
        grid.Bind(list);
        UpdateButtons();
    }

    void UpdateButtons()
    {
        var m = grid.Selected<MaintenanceListItem>();
        btnEdit.Enabled = m != null;
        btnDone.Enabled = m is { IsCompleted: false };
    }
}

namespace RentCar.WinForms.Views;

/// <summary>All rentals (staff) or "my bookings" (client) with the booking workflow buttons.</summary>
public class RentalsView : ViewBase
{
    readonly IRentalService svc = new RentalService();
    readonly bool staff = AppSession.Can(Permission.ManageRentals);

    readonly ModernGrid grid = new() { EmptyText = "No bookings found" };
    readonly ModernTextBox search = new() { Placeholder = "🔍  Search client, car, plate, reference..." };
    readonly ModernSelect status = ModernSelect.ForEnum<RentalStatus>("All statuses");
    readonly ModernButton btnDetails = new() { Text = "Details", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnConfirm = new() { Text = "Confirm", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnPickup = new() { Text = "Pick-up", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnReturn = new() { Text = "Return", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnPayment = new() { Text = "Payment", Kind = ButtonKind.Soft, Height = 38 };
    readonly ModernButton btnCancel = new() { Text = "Cancel booking", Kind = ButtonKind.Outline, Height = 38 };

    public RentalsView()
        : base(AppSession.Can(Permission.ManageRentals) ? "Rentals" : "My bookings",
               AppSession.Can(Permission.ManageRentals) ? "Bookings, pick-ups and returns" : "Follow your bookings and payments")
    {
        var add = new ModernButton { Text = "＋  New booking" };
        add.Click += (_, _) =>
        {
            using var dlg = new RentalEditForm();
            if (dlg.ShowDialog(this) == DialogResult.OK) Reload(dlg.CreatedRental?.Id);
        };
        AddAction(add);

        grid.RowTemplate.Height = 52;
        grid.AddText(nameof(RentalListItem.Reference), "Ref", 11);
        grid.AddText(nameof(RentalListItem.CarTitle), "Car", 18);
        if (staff) grid.AddText(nameof(RentalListItem.ClientName), "Client", 18);
        grid.AddText(nameof(RentalListItem.Period), "Period", 24);
        grid.AddText(nameof(RentalListItem.Days), "Days", 7);
        grid.AddMoney(nameof(RentalListItem.TotalPrice), "Total", 14);
        grid.AddMoney(nameof(RentalListItem.Balance), "Balance", 14);
        grid.AddPill(nameof(RentalListItem.StatusText), "Status", 15);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(2) };
        card.Body.Controls.Add(grid);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, WrapContents = false, Padding = new Padding(8, 4, 8, 4), BackColor = Theme.Bg };
        actions.Controls.Add(btnDetails);
        if (staff) actions.Controls.AddRange(new Control[] { btnConfirm, btnPickup, btnReturn, btnPayment });
        actions.Controls.Add(btnCancel);

        var bar = NewFilterBar();
        bar.Controls.Add(FilterItem(search, 340));
        bar.Controls.Add(FilterItem(status, 200));

        Body.Controls.Add(card);       // fill first
        Body.Controls.Add(actions);
        Body.Controls.Add(bar);

        Debounce(search, () => Reload());
        status.SelectionChanged += (_, _) => Reload();
        grid.SelectionChanged += (_, _) => UpdateButtons();
        grid.DoubleClick += (_, _) => ShowDetails();

        btnDetails.Click += (_, _) => ShowDetails();
        btnConfirm.Click += (_, _) => Act(r => svc.Confirm(r.Id));
        btnPickup.Click += (_, _) =>
        {
            var r = grid.Selected<RentalListItem>();
            if (r != null && UI.Confirm(this, $"Hand over {r.CarTitle} to {r.ClientName} now?", "Pick-up"))
                Act(x => svc.Start(x.Id));
        };
        btnReturn.Click += (_, _) =>
        {
            var r = grid.Selected<RentalListItem>();
            if (r == null) return;
            using var dlg = new ReturnRentalForm(r);
            if (dlg.ShowDialog(this) == DialogResult.OK) Reload(r.Id);
        };
        btnPayment.Click += (_, _) =>
        {
            var r = grid.Selected<RentalListItem>();
            if (r == null) return;
            using var dlg = new PaymentForm(r.Id);
            if (dlg.ShowDialog(this) == DialogResult.OK) Reload(r.Id);
        };
        btnCancel.Click += (_, _) =>
        {
            var r = grid.Selected<RentalListItem>();
            if (r != null && UI.Confirm(this, $"Cancel booking {r.Reference} ({r.CarTitle})?", "Cancel booking"))
                Act(x => svc.Cancel(x.Id, null));
        };

        Reload();
    }

    void Act(Action<RentalListItem> action)
    {
        var r = grid.Selected<RentalListItem>();
        if (r == null) return;
        if (UI.Try(this, () => action(r))) Reload(r.Id);
    }

    void ShowDetails()
    {
        var r = grid.Selected<RentalListItem>();
        if (r == null) return;
        using var dlg = new RentalDetailsForm(r);
        dlg.ShowDialog(this);
    }

    void Reload(int? selectId = null)
    {
        var keep = selectId ?? grid.Selected<RentalListItem>()?.Id;
        List<RentalListItem> list = new();
        if (!UI.Try(this, () => list = svc.Search(new RentalFilter { Keyword = search.Text, Status = status.EnumValue<RentalStatus>() })))
            return;
        grid.Bind(list);
        if (keep.HasValue)
            foreach (DataGridViewRow row in grid.Rows)
                if ((row.DataBoundItem as RentalListItem)?.Id == keep) { grid.ClearSelection(); row.Selected = true; grid.CurrentCell = row.Cells[0]; break; }
        UpdateButtons();
    }

    void UpdateButtons()
    {
        var r = grid.Selected<RentalListItem>();
        btnDetails.Enabled = r != null;
        btnConfirm.Enabled = r?.Status == RentalStatus.Pending;
        btnPickup.Enabled = r?.Status == RentalStatus.Confirmed;
        btnReturn.Enabled = r?.Status == RentalStatus.Active;
        btnPayment.Enabled = r != null && r.Status != RentalStatus.Cancelled;
        btnCancel.Enabled = r?.Status is RentalStatus.Pending or RentalStatus.Confirmed;
    }
}

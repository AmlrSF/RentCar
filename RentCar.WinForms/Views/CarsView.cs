namespace RentCar.WinForms.Views;

/// <summary>Fleet browser with filters. Admin can add / edit, everyone can open details and book.</summary>
public class CarsView : ViewBase
{
    readonly ICarService svc = new CarService();
    readonly FlowLayoutPanel flow = new()
    {
        Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Bg, Padding = new Padding(0, 4, 0, 0)
    };
    readonly ModernTextBox search = new() { Placeholder = "🔍  Search brand, model, plate..." };
    readonly ModernSelect category = ModernSelect.ForEnum<CarCategory>("All categories");
    readonly ModernSelect status = ModernSelect.ForEnum<CarStatus>("Any status");
    readonly ModernSelect transmission = ModernSelect.ForEnum<TransmissionType>("Any gearbox");
    readonly Label count = UI.Text("", 9.5f, true, Theme.Muted);

    public CarsView()
        : base("Cars", AppSession.Can(Permission.ManageCars) ? "Manage your fleet" : "Find the perfect car for your trip")
    {
        if (AppSession.Can(Permission.ManageCars))
        {
            var add = new ModernButton { Text = "＋  Add car" };
            add.Click += (_, _) =>
            {
                using var dlg = new CarEditForm();
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadCars();
            };
            AddAction(add);
        }

        var bar = NewFilterBar();
        bar.Controls.Add(FilterItem(search, 300));
        bar.Controls.Add(FilterItem(category, 190));
        bar.Controls.Add(FilterItem(status, 170));
        bar.Controls.Add(FilterItem(transmission, 170));
        count.Margin = new Padding(6, 14, 0, 0);
        bar.Controls.Add(count);

        Body.Controls.Add(flow);     // fill first
        Body.Controls.Add(bar);

        Debounce(search, LoadCars);
        category.SelectionChanged += (_, _) => LoadCars();
        status.SelectionChanged += (_, _) => LoadCars();
        transmission.SelectionChanged += (_, _) => LoadCars();
        LoadCars();
    }

    void LoadCars()
    {
        List<Car> list = new();
        var ok = UI.Try(this, () => list = svc.Search(new CarSearchFilter
        {
            Keyword = search.Text,
            Category = category.EnumValue<CarCategory>(),
            Status = status.EnumValue<CarStatus>(),
            Transmission = transmission.EnumValue<TransmissionType>()
        }));
        if (!ok) return;

        flow.SuspendLayout();
        foreach (var old in flow.Controls.Cast<Control>().ToList()) { flow.Controls.Remove(old); old.Dispose(); }

        // reload after the dialog closes (do not dispose the card that raised the event while inside its handler)
        void Refresh() => BeginInvoke(new Action(LoadCars));

        foreach (var car in list)
        {
            var card = new CarCard(car);
            card.Selected += c => CarFlow.Details(this, c, Refresh);
            card.BookRequested += c => CarFlow.Book(this, c, Refresh);
            flow.Controls.Add(card);
        }
        if (list.Count == 0)
            flow.Controls.Add(UI.Text("No cars match your filters.", 11f, false, Theme.Muted));

        count.Text = $"{list.Count} vehicle{(list.Count == 1 ? "" : "s")}";
        flow.ResumeLayout();
    }
}

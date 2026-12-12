namespace RentCar.WinForms.Views;

/// <summary>Admin / renter home: KPIs, revenue chart, fleet status, recent rentals and alerts.</summary>
public class DashboardView : ViewBase
{
    public DashboardView()
        : base($"{Fmt.Greeting()}, {AppSession.CurrentUser!.FullName.Split(' ')[0]} 👋",
               "Here is what is happening with your fleet today")
    {
        var newBooking = new ModernButton { Text = "＋  New booking" };
        newBooking.Click += (_, _) =>
        {
            using var dlg = new RentalEditForm();
            if (dlg.ShowDialog(this) == DialogResult.OK) MainForm.GoTo("rentals");
        };
        AddAction(newBooking);
        Build();
    }

    static TableLayoutPanel Row(int height, params float[] widths)
    {
        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = height, ColumnCount = widths.Length, RowCount = 1, BackColor = Theme.Bg
        };
        foreach (var w in widths) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, w));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        return t;
    }

    void Build()
    {
        var s = new DashboardService().GetStaffStats();
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Bg };

        // ---- row 1: KPIs
        var kpi = Row(126, 20, 20, 20, 20, 20);
        var change = s.RevenueChangePercent;
        kpi.Controls.Add(new MetricCard
        {
            Dock = DockStyle.Fill, Caption = "Total fleet", Value = s.TotalCars.ToString(), Icon = "🚗", Accent = Theme.Blue,
            SubText = $"{s.MaintenanceCars} in maintenance", SubColor = s.MaintenanceCars > 0 ? Theme.Warning : Theme.Muted
        }, 0, 0);
        kpi.Controls.Add(new MetricCard
        {
            Dock = DockStyle.Fill, Caption = "Available now", Value = s.AvailableCars.ToString(), Icon = "✅", Accent = Theme.Success,
            SubText = $"{s.Utilization:0}% of the fleet on the road", SubColor = Theme.Muted
        }, 1, 0);
        kpi.Controls.Add(new MetricCard
        {
            Dock = DockStyle.Fill, Caption = "Active rentals", Value = s.ActiveRentals.ToString(), Icon = "🔑", Accent = Theme.Warning,
            SubText = s.PendingBookings > 0 ? $"{s.PendingBookings} awaiting confirmation" : "No pending bookings",
            SubColor = s.PendingBookings > 0 ? Theme.Warning : Theme.Muted
        }, 2, 0);
        kpi.Controls.Add(new MetricCard
        {
            Dock = DockStyle.Fill, Caption = "Revenue this month", Value = Fmt.Money(s.MonthRevenue), Icon = "💰", Accent = Theme.Cyan,
            SubText = $"{(change >= 0 ? "▲" : "▼")} {Math.Abs(change):0}% vs last month",
            SubColor = change >= 0 ? Theme.Success : Theme.Danger
        }, 3, 0);
        kpi.Controls.Add(new MetricCard
        {
            Dock = DockStyle.Fill, Caption = "Outstanding balance", Value = Fmt.Money(s.Outstanding), Icon = "💳", Accent = Theme.Danger,
            SubText = "to collect from clients", SubColor = Theme.Muted
        }, 4, 0);

        // ---- row 2: revenue + fleet
        var charts = Row(350, 62, 38);
        var revenue = new Card { Dock = DockStyle.Fill, Title = "Revenue · last 6 months" };
        revenue.Body.Controls.Add(new AreaChart { Dock = DockStyle.Fill, Data = s.RevenueByMonth });
        var fleet = new Card { Dock = DockStyle.Fill, Title = "Fleet status" };
        fleet.Body.Controls.Add(new DonutChart
        {
            Dock = DockStyle.Fill, CenterCaption = "vehicles",
            Slices = new List<DonutSlice>
            {
                new("Available", s.AvailableCars, Theme.Success),
                new("Rented", s.RentedCars, Theme.Warning),
                new("Maintenance", s.MaintenanceCars, Theme.Danger)
            }
        });
        charts.Controls.Add(revenue, 0, 0);
        charts.Controls.Add(fleet, 1, 0);

        // ---- row 3: recent rentals, top cars, alerts
        var lower = Row(380, 42, 29, 29);
        var recent = new Card { Dock = DockStyle.Fill, Title = "Recent rentals" };
        recent.Padding = new Padding(14, 18, 14, 10);
        var grid = new ModernGrid { EmptyText = "No rentals yet" };
        grid.RowTemplate.Height = 44;
        grid.ColumnHeadersHeight = 38;
        grid.AddText(nameof(RentalListItem.Reference), "Ref", 22);
        grid.AddText(nameof(RentalListItem.CarTitle), "Car", 36);
        grid.AddText(nameof(RentalListItem.ClientName), "Client", 36);
        grid.AddPill(nameof(RentalListItem.StatusText), "Status", 34);
        grid.Bind(s.RecentRentals);
        recent.Body.Controls.Add(grid);
        grid.DoubleClick += (_, _) => MainForm.GoTo("rentals");

        var top = new Card { Dock = DockStyle.Fill, Title = "Top cars by revenue" };
        top.Body.Controls.Add(new BarListChart { Dock = DockStyle.Fill, Data = s.TopCars });

        var alerts = new Card { Dock = DockStyle.Fill, Title = "Needs attention" };
        alerts.Body.Controls.Add(new AlertList { Dock = DockStyle.Fill, Items = s.Alerts });

        lower.Controls.Add(recent, 0, 0);
        lower.Controls.Add(top, 1, 0);
        lower.Controls.Add(alerts, 2, 0);

        // Dock.Top: last added is on top
        scroll.Controls.Add(lower);
        scroll.Controls.Add(charts);
        scroll.Controls.Add(kpi);
        Body.Controls.Add(scroll);
    }
}

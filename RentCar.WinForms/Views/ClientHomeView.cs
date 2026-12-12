namespace RentCar.WinForms.Views;

/// <summary>Home page for the Client role: welcome banner, personal figures, bookings and suggested cars.</summary>
public class ClientHomeView : ViewBase
{
    public ClientHomeView()
        : base($"{Fmt.Greeting()}, {AppSession.CurrentUser!.FullName.Split(' ')[0]} 👋", "Your rentals at a glance")
    {
        var s = new DashboardService().GetClientStats();
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Bg };

        // ---- hero
        var hero = new BufferedPanel { Dock = DockStyle.Fill, Margin = new Padding(8) };
        hero.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, hero.Width - 1, hero.Height - 1);
            using var path = Theme.Round(r, 18);
            using var br = new LinearGradientBrush(r, Theme.Navy, Theme.Azure, 0f);
            g.FillPath(br, path);
            using var c1 = new SolidBrush(Color.FromArgb(24, Color.White));
            g.FillEllipse(c1, r.Right - 260, -80, 340, 340);
            g.FillEllipse(c1, r.Right - 120, r.Bottom - 130, 200, 200);
            TextRenderer.DrawText(g, "Ready for your next trip?", Theme.Font(22f, FontStyle.Bold), new Point(36, 30), Color.White, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "Choose a car, pick your dates and we take care of the rest.", Theme.Font(11f), new Point(38, 74), Theme.Pale, TextFormatFlags.NoPadding);
            using (var bp = Theme.Round(new Rectangle(38, 116, 180, 44), 10)) using (var bb = new SolidBrush(Color.White)) g.FillPath(bb, bp);
            TextRenderer.DrawText(g, "Browse cars  →", Theme.Font(10.5f, FontStyle.Bold), new Rectangle(38, 116, 180, 44), Theme.Deep,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        };
        var browseRect = new Rectangle(38, 116, 180, 44);
        hero.Cursor = Cursors.Default;
        hero.MouseMove += (_, e) => hero.Cursor = browseRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
        hero.MouseClick += (_, e) => { if (browseRect.Contains(e.Location)) MainForm.GoTo("cars"); };
        var heroRow = Row(190, 100);
        heroRow.Controls.Add(hero, 0, 0);

        // ---- metrics
        var kpi = Row(126, 25, 25, 25, 25);
        kpi.Controls.Add(new MetricCard { Dock = DockStyle.Fill, Caption = "Active rentals", Value = s.ActiveBookings.ToString(), Icon = "🔑", Accent = Theme.Blue, SubText = "cars with you right now" }, 0, 0);
        kpi.Controls.Add(new MetricCard { Dock = DockStyle.Fill, Caption = "Upcoming bookings", Value = s.UpcomingBookings.ToString(), Icon = "📅", Accent = Theme.Warning, SubText = "pending or confirmed" }, 1, 0);
        kpi.Controls.Add(new MetricCard { Dock = DockStyle.Fill, Caption = "Total paid", Value = Fmt.Money(s.TotalSpent), Icon = "✅", Accent = Theme.Success, SubText = "since you joined" }, 2, 0);
        kpi.Controls.Add(new MetricCard
        {
            Dock = DockStyle.Fill, Caption = "Balance due", Value = Fmt.Money(s.BalanceDue), Icon = "💳", Accent = Theme.Danger,
            SubText = s.BalanceDue > 0 ? "to pay at the agency" : "nothing to pay", SubColor = s.BalanceDue > 0 ? Theme.Danger : Theme.Success
        }, 3, 0);

        // ---- bookings
        var bookRow = Row(330, 100);
        var bookings = new Card { Dock = DockStyle.Fill, Title = "My latest bookings" };
        bookings.Padding = new Padding(14, 18, 14, 10);
        var grid = new ModernGrid { EmptyText = "You have no bookings yet — pick a car below!" };
        grid.RowTemplate.Height = 46;
        grid.ColumnHeadersHeight = 38;
        grid.AddText(nameof(RentalListItem.Reference), "Reference", 16);
        grid.AddText(nameof(RentalListItem.CarTitle), "Car", 28);
        grid.AddText(nameof(RentalListItem.Period), "Period", 36);
        grid.AddMoney(nameof(RentalListItem.TotalPrice), "Total", 18);
        grid.AddPill(nameof(RentalListItem.StatusText), "Status", 20);
        grid.Bind(s.LatestBookings);
        grid.DoubleClick += (_, _) => MainForm.GoTo("rentals");
        bookings.Body.Controls.Add(grid);
        bookRow.Controls.Add(bookings, 0, 0);

        // ---- suggested cars
        var carRow = Row(470, 100);
        var cars = new Card { Dock = DockStyle.Fill, Title = "Available cars you may like" };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Color.White, AutoScroll = true };
        foreach (var car in s.FeaturedCars)
        {
            var card = new CarCard(car);
            card.Selected += c => CarFlow.Details(this, c);
            card.BookRequested += c => CarFlow.Book(this, c);
            flow.Controls.Add(card);
        }
        if (s.FeaturedCars.Count == 0)
            flow.Controls.Add(UI.Text("No cars are available at the moment — please check back soon.", 10.5f, false, Theme.Muted));
        cars.Body.Controls.Add(flow);
        carRow.Controls.Add(cars, 0, 0);

        scroll.Controls.Add(carRow);
        scroll.Controls.Add(bookRow);
        scroll.Controls.Add(kpi);
        scroll.Controls.Add(heroRow);
        Body.Controls.Add(scroll);
    }

    static TableLayoutPanel Row(int height, params float[] widths)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Top, Height = height, ColumnCount = widths.Length, RowCount = 1, BackColor = Theme.Bg };
        foreach (var w in widths) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, w));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        return t;
    }
}

namespace RentCar.Business.Services;

public class DashboardService : IDashboardService
{
    class MonthRow { public int Y { get; set; } public int M { get; set; } public decimal Amount { get; set; } }
    class FleetRow { public int Status { get; set; } public int N { get; set; } }
    class LabelRow { public string Label { get; set; } = ""; public decimal Value { get; set; } }
    class DueRow { public int Id { get; set; } public string Car { get; set; } = ""; public string Client { get; set; } = ""; public DateTime EndDate { get; set; } }

    public DashboardStats GetStaffStats()
    {
        AppSession.Require(Permission.ViewDashboard);
        using var c = Db.Open();
        var s = new DashboardStats
        {
            TotalClients = c.ExecuteScalar<int>("SELECT COUNT(*) FROM Clients WHERE IsBlacklisted=0"),
            ActiveRentals = c.ExecuteScalar<int>("SELECT COUNT(*) FROM Rentals WHERE Status=@s", new { s = RentalStatus.Active }),
            PendingBookings = c.ExecuteScalar<int>("SELECT COUNT(*) FROM Rentals WHERE Status=@s", new { s = RentalStatus.Pending })
        };

        // ---- fleet
        var fleet = c.Query<FleetRow>("SELECT Status, COUNT(*) AS N FROM Cars WHERE IsActive=1 GROUP BY Status").ToList();
        int Count(CarStatus st) => fleet.Where(x => x.Status == (int)st).Sum(x => x.N);
        s.AvailableCars = Count(CarStatus.Available);
        s.RentedCars = Count(CarStatus.Rented);
        s.MaintenanceCars = Count(CarStatus.Maintenance);
        s.TotalCars = s.AvailableCars + s.RentedCars + s.MaintenanceCars;
        s.FleetStatus = new()
        {
            new(CarStatus.Available.ToText(), s.AvailableCars),
            new(CarStatus.Rented.ToText(), s.RentedCars),
            new(CarStatus.Maintenance.ToText(), s.MaintenanceCars)
        };

        // ---- revenue: last 6 months (zero-filled)
        var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var rows = c.Query<MonthRow>(
            $@"SELECT YEAR(PaidAt) AS Y, MONTH(PaidAt) AS M, SUM({SqlConst.PaidExpr}) AS Amount
               FROM Payments WHERE PaidAt >= @first GROUP BY YEAR(PaidAt), MONTH(PaidAt)", new { first }).ToList();
        for (var i = 0; i < 6; i++)
        {
            var m = first.AddMonths(i);
            var amount = rows.FirstOrDefault(r => r.Y == m.Year && r.M == m.Month)?.Amount ?? 0m;
            s.RevenueByMonth.Add(new(m.ToString("MMM yy"), amount));
        }
        s.MonthRevenue = s.RevenueByMonth[5].Value;
        s.PreviousMonthRevenue = s.RevenueByMonth[4].Value;

        // ---- outstanding balance
        s.Outstanding = c.ExecuteScalar<decimal>(
            $@"SELECT ISNULL(SUM(CASE WHEN x.Due > 0 THEN x.Due ELSE 0 END),0)
               FROM (SELECT r.TotalPrice - ISNULL(p.Paid,0) AS Due
                     FROM Rentals r
                     OUTER APPLY (SELECT SUM({SqlConst.PaidExpr}) AS Paid FROM Payments WHERE RentalId=r.Id) p
                     WHERE r.Status IN {SqlConst.BillableRentals}) x");

        // ---- top cars by revenue
        s.TopCars = c.Query<LabelRow>(
            $@"SELECT TOP 5 c.Brand + ' ' + c.Model AS Label, SUM(r.TotalPrice) AS Value
               FROM Rentals r JOIN Cars c ON c.Id=r.CarId
               WHERE r.Status IN ({(int)RentalStatus.Active},{(int)RentalStatus.Completed})
               GROUP BY c.Id, c.Brand, c.Model ORDER BY SUM(r.TotalPrice) DESC")
            .Select(x => new LabelValue(x.Label, x.Value)).ToList();

        // ---- recent rentals
        s.RecentRentals = new RentalService().Search(new RentalFilter()).Take(7).ToList();

        // ---- alerts
        s.Alerts = BuildAlerts(c);
        return s;
    }

    static List<DashboardAlert> BuildAlerts(Microsoft.Data.SqlClient.SqlConnection c)
    {
        var list = new List<DashboardAlert>();
        var today = DateTime.Today;

        foreach (var r in c.Query<DueRow>(
            @"SELECT r.Id, c.Brand+' '+c.Model AS Car, cl.FullName AS Client, r.EndDate
              FROM Rentals r JOIN Cars c ON c.Id=r.CarId JOIN Clients cl ON cl.Id=r.ClientId
              WHERE r.Status=@a AND r.EndDate<@today ORDER BY r.EndDate", new { a = RentalStatus.Active, today }))
            list.Add(new() { Level = AlertLevel.Danger, Title = $"Overdue: {r.Car}",
                Detail = $"{r.Client} · was due {r.EndDate:dd MMM} · RC-{r.Id:D5}" });

        foreach (var r in c.Query<DueRow>(
            @"SELECT r.Id, c.Brand+' '+c.Model AS Car, cl.FullName AS Client, r.EndDate
              FROM Rentals r JOIN Cars c ON c.Id=r.CarId JOIN Clients cl ON cl.Id=r.ClientId
              WHERE r.Status=@a AND r.EndDate>=@today AND r.EndDate<=@soon ORDER BY r.EndDate",
              new { a = RentalStatus.Active, today, soon = today.AddDays(1) }))
            list.Add(new() { Level = AlertLevel.Warning, Title = $"Return due {(r.EndDate.Date == today ? "today" : "tomorrow")}: {r.Car}",
                Detail = $"{r.Client} · RC-{r.Id:D5}" });

        var pending = c.ExecuteScalar<int>("SELECT COUNT(*) FROM Rentals WHERE Status=@s", new { s = RentalStatus.Pending });
        if (pending > 0)
            list.Add(new() { Level = AlertLevel.Info, Title = $"{pending} booking(s) waiting for confirmation",
                Detail = "Open Rentals and confirm or cancel them" });

        foreach (var car in c.Query<Car>(
            @"SELECT * FROM Cars WHERE IsActive=1 AND
                (InsuranceExpiry<=@soon OR InspectionExpiry<=@soon OR NextMaintenanceDate<=@soon)", new { soon = today.AddDays(30) }))
        {
            if (car.InsuranceExpiringSoon) list.Add(new() { Level = car.InsuranceExpiry!.Value.Date < today ? AlertLevel.Danger : AlertLevel.Warning,
                Title = $"Insurance {(car.InsuranceExpiry.Value.Date < today ? "expired" : "expires")}: {car.Title}", Detail = $"{car.Plate} · {car.InsuranceExpiry:dd MMM yyyy}" });
            if (car.InspectionExpiringSoon) list.Add(new() { Level = car.InspectionExpiry!.Value.Date < today ? AlertLevel.Danger : AlertLevel.Warning,
                Title = $"Inspection {(car.InspectionExpiry.Value.Date < today ? "expired" : "due")}: {car.Title}", Detail = $"{car.Plate} · {car.InspectionExpiry:dd MMM yyyy}" });
            if (car.NextMaintenanceDate.HasValue && car.NextMaintenanceDate.Value.Date <= today.AddDays(30))
                list.Add(new() { Level = AlertLevel.Info, Title = $"Service due: {car.Title}", Detail = $"{car.Plate} · {car.NextMaintenanceDate:dd MMM yyyy}" });
        }
        return list.OrderByDescending(a => a.Level).Take(12).ToList();
    }

    public ClientDashboardStats GetClientStats()
    {
        AppSession.Require(Permission.ViewClientHome);
        var rentals = new RentalService().Search(new RentalFilter());
        var stats = new ClientDashboardStats
        {
            ActiveBookings = rentals.Count(r => r.Status == RentalStatus.Active),
            UpcomingBookings = rentals.Count(r => r.Status is RentalStatus.Pending or RentalStatus.Confirmed),
            TotalSpent = rentals.Where(r => r.Status != RentalStatus.Cancelled).Sum(r => r.PaidAmount),
            BalanceDue = rentals.Where(r => r.Status is RentalStatus.Confirmed or RentalStatus.Active or RentalStatus.Completed)
                                .Sum(r => Math.Max(0, r.Balance)),
            LatestBookings = rentals.Take(6).ToList()
        };
        using var c = Db.Open();
        stats.FeaturedCars = c.Query<Car>(
            "SELECT TOP 3 * FROM Cars WHERE IsActive=1 AND Status=@s ORDER BY DailyPrice DESC", new { s = CarStatus.Available }).ToList();
        return stats;
    }
}

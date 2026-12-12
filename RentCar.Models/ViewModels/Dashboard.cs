using RentCar.Models.Common;
using RentCar.Models.Entities;
using RentCar.Models.Enums;

namespace RentCar.Models.ViewModels;

public class DashboardAlert
{
    public AlertLevel Level { get; set; }
    public string Title { get; set; } = "";
    public string Detail { get; set; } = "";
}

public class DashboardStats
{
    public int TotalCars { get; set; }
    public int AvailableCars { get; set; }
    public int RentedCars { get; set; }
    public int MaintenanceCars { get; set; }
    public int ActiveRentals { get; set; }
    public int PendingBookings { get; set; }
    public int TotalClients { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal PreviousMonthRevenue { get; set; }
    public decimal Outstanding { get; set; }

    public double RevenueChangePercent =>
        PreviousMonthRevenue == 0 ? (MonthRevenue > 0 ? 100 : 0)
        : (double)((MonthRevenue - PreviousMonthRevenue) / PreviousMonthRevenue * 100m);
    public double Utilization => TotalCars == 0 ? 0 : RentedCars * 100.0 / TotalCars;

    public List<LabelValue> RevenueByMonth { get; set; } = new();
    public List<LabelValue> FleetStatus { get; set; } = new();
    public List<LabelValue> TopCars { get; set; } = new();
    public List<RentalListItem> RecentRentals { get; set; } = new();
    public List<DashboardAlert> Alerts { get; set; } = new();
}

public class ClientDashboardStats
{
    public int ActiveBookings { get; set; }
    public int UpcomingBookings { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal BalanceDue { get; set; }
    public List<RentalListItem> LatestBookings { get; set; } = new();
    public List<Car> FeaturedCars { get; set; } = new();
}

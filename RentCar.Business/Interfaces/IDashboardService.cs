namespace RentCar.Business.Interfaces;

public interface IDashboardService
{
    DashboardStats GetStaffStats();
    ClientDashboardStats GetClientStats();
}

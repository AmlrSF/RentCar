namespace RentCar.Models.Enums;

public enum Permission
{
    ViewDashboard,      // staff dashboard
    ViewClientHome,     // client home
    ViewCars,
    ManageCars,
    BookCar,
    ManageClients,
    ViewAllRentals,     // staff see every rental, clients only their own
    ManageRentals,      // confirm / pick-up / return
    ViewPayments,
    ManagePayments,
    ViewMaintenance,
    ManageMaintenance,
    ManageUsers
}

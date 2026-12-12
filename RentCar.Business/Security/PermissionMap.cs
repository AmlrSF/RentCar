namespace RentCar.Business.Security;

/// <summary>Single place that defines what each role can do.</summary>
public static class PermissionMap
{
    static readonly Dictionary<UserRole, HashSet<Permission>> Map = new()
    {
        [UserRole.Admin] = new(Enum.GetValues<Permission>().Where(p => p != Permission.ViewClientHome)),

        [UserRole.Renter] = new()
        {
            Permission.ViewDashboard, Permission.ViewCars, Permission.BookCar,
            Permission.ManageClients, Permission.ViewAllRentals, Permission.ManageRentals,
            Permission.ViewPayments, Permission.ManagePayments, Permission.ViewMaintenance
        },

        [UserRole.Client] = new()
        {
            Permission.ViewClientHome, Permission.ViewCars, Permission.BookCar, Permission.ViewPayments
        }
    };

    public static bool Can(UserRole role, Permission permission) => Map[role].Contains(permission);
}

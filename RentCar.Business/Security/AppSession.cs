namespace RentCar.Business.Security;

/// <summary>The signed-in user for this running app.</summary>
public static class AppSession
{
    public static User? CurrentUser { get; private set; }
    /// <summary>Client record linked to the current user (Client role).</summary>
    public static int? ClientId { get; private set; }

    public static bool IsAuthenticated => CurrentUser != null;
    public static UserRole Role => CurrentUser?.Role ?? UserRole.Client;
    public static bool IsStaff => IsAuthenticated && Role != UserRole.Client;

    public static void SignIn(User user, int? clientId) { CurrentUser = user; ClientId = clientId; }
    public static void SignOut() { CurrentUser = null; ClientId = null; }
    public static void Refresh(User user) => CurrentUser = user;

    public static bool Can(Permission p) => IsAuthenticated && PermissionMap.Can(Role, p);

    public static void Require(Permission p)
    {
        if (!IsAuthenticated) throw new PermissionDeniedException("Please sign in first.");
        if (!PermissionMap.Can(Role, p))
            throw new PermissionDeniedException("You do not have permission to do this.");
    }

    public static int RequireUserId() =>
        CurrentUser?.Id ?? throw new PermissionDeniedException("Please sign in first.");
}

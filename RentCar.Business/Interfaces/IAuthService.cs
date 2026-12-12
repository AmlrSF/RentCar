namespace RentCar.Business.Interfaces;

public interface IAuthService
{
    User Register(RegisterRequest request);
    User Login(string email, string password);
    User LoginWithGoogle(string googleId, string email, string name);
    /// <summary>Stores the user in <see cref="AppSession"/> (call after Login/Register/Google).</summary>
    void StartSession(User user);
    void ChangePassword(int userId, string? currentPassword, string newPassword);
    User UpdateProfile(int userId, string fullName, string? phone);
}

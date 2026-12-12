namespace RentCar.Business.Interfaces;

public interface IUserService
{
    List<User> Search(string? keyword, UserRole? role);
    User Save(User user, string? newPassword);
    void SetActive(int userId, bool active);
    void ResetPassword(int userId, string newPassword);
}

namespace RentCar.Business.Services;

public class UserService : IUserService
{
    public List<User> Search(string? keyword, UserRole? role)
    {
        AppSession.Require(Permission.ManageUsers);
        using var c = Db.Open();
        return c.Query<User>(
            @"SELECT * FROM Users
              WHERE (@k IS NULL OR FullName LIKE '%'+@k+'%' OR Email LIKE '%'+@k+'%')
                AND (@role IS NULL OR Role=@role)
              ORDER BY CreatedAt DESC",
            new { k = Guard.Optional(keyword), role = (int?)role }).ToList();
    }

    public User Save(User user, string? newPassword)
    {
        AppSession.Require(Permission.ManageUsers);
        var name = Guard.Required(user.FullName, "Full name");
        var email = Guard.Email(user.Email);
        var phone = Guard.Phone(user.Phone);

        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        if (c.ExecuteScalar<int>("SELECT COUNT(*) FROM Users WHERE Email=@email AND Id<>@Id",
                new { email, user.Id }, tx) > 0)
            throw new DuplicateException("Another user already uses this email.");

        if (user.Id == 0)
        {
            PasswordHasher.EnsureStrong(newPassword);
            user.Id = c.ExecuteScalar<int>(
                @"INSERT INTO Users(FullName,Email,Phone,PasswordHash,Role,IsActive)
                  OUTPUT INSERTED.Id VALUES(@name,@email,@phone,@hash,@Role,@IsActive)",
                new { name, email, phone, hash = PasswordHasher.Hash(newPassword!), user.Role, user.IsActive }, tx);
        }
        else
        {
            GuardLastAdmin(c, tx, user.Id, user.Role, user.IsActive);
            c.Execute(@"UPDATE Users SET FullName=@name, Phone=@phone, Role=@Role, IsActive=@IsActive WHERE Id=@Id",
                new { name, phone, user.Role, user.IsActive, user.Id }, tx);
        }
        if (user.Role == UserRole.Client)
            ClientService.EnsureClientForUser(c, tx, user.Id, name, email, phone);
        tx.Commit();
        return c.QuerySingle<User>("SELECT * FROM Users WHERE Id=@Id", new { user.Id });
    }

    public void SetActive(int userId, bool active)
    {
        AppSession.Require(Permission.ManageUsers);
        using var c = Db.Open();
        var u = c.QueryFirstOrDefault<User>("SELECT * FROM Users WHERE Id=@userId", new { userId })
                ?? throw new NotFoundException("User not found.");
        GuardLastAdmin(c, null, userId, u.Role, active);
        c.Execute("UPDATE Users SET IsActive=@active WHERE Id=@userId", new { active, userId });
    }

    public void ResetPassword(int userId, string newPassword)
    {
        AppSession.Require(Permission.ManageUsers);
        PasswordHasher.EnsureStrong(newPassword);
        using var c = Db.Open();
        c.Execute("UPDATE Users SET PasswordHash=@h, FailedLoginCount=0, LockedUntil=NULL WHERE Id=@userId",
            new { h = PasswordHasher.Hash(newPassword), userId });
    }

    /// <summary>Never let the system end up without an active administrator (or lock yourself out).</summary>
    static void GuardLastAdmin(System.Data.IDbConnection c, System.Data.IDbTransaction? tx, int userId, UserRole newRole, bool newActive)
    {
        if (userId == AppSession.CurrentUser?.Id && (newRole != UserRole.Admin || !newActive))
            throw new BusinessRuleException("You cannot remove your own administrator access.");
        var stillAdmin = newRole == UserRole.Admin && newActive;
        if (stillAdmin) return;
        var otherAdmins = c.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM Users WHERE Role=@admin AND IsActive=1 AND Id<>@userId",
            new { admin = UserRole.Admin, userId }, tx);
        var wasAdmin = c.ExecuteScalar<int>("SELECT COUNT(*) FROM Users WHERE Id=@userId AND Role=@admin AND IsActive=1",
            new { admin = UserRole.Admin, userId }, tx) > 0;
        if (wasAdmin && otherAdmins == 0)
            throw new BusinessRuleException("At least one active administrator is required.");
    }
}

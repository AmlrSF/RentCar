namespace RentCar.Business.Services;

public class AuthService : IAuthService
{
    const int MaxFailedAttempts = 5;
    static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(10);

    public User Register(RegisterRequest r)
    {
        var name = Guard.Required(r.FullName, "Full name");
        var email = Guard.Email(r.Email);
        var phone = Guard.Phone(r.Phone);
        PasswordHasher.EnsureStrong(r.Password);

        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        if (c.ExecuteScalar<int>("SELECT COUNT(*) FROM Users WHERE Email=@email", new { email }, tx) > 0)
            throw new DuplicateException("This email is already registered.");

        var id = c.ExecuteScalar<int>(
            @"INSERT INTO Users(FullName,Email,Phone,PasswordHash,Role)
              OUTPUT INSERTED.Id VALUES(@name,@email,@phone,@hash,@role)",
            new { name, email, phone, hash = PasswordHasher.Hash(r.Password), role = UserRole.Client }, tx);
        ClientService.EnsureClientForUser(c, tx, id, name, email, phone);
        tx.Commit();
        return c.QuerySingle<User>("SELECT * FROM Users WHERE Id=@id", new { id });
    }

    public User Login(string email, string password)
    {
        email = (email ?? "").Trim().ToLowerInvariant();
        using var c = Db.Open();
        var u = c.QueryFirstOrDefault<User>("SELECT * FROM Users WHERE Email=@email", new { email });
        if (u == null || u.PasswordHash == null) throw new AuthException("Wrong email or password.");
        if (!u.IsActive) throw new AuthException("This account is disabled. Please contact an administrator.");
        if (u.LockedUntil.HasValue && u.LockedUntil > DateTime.Now)
            throw new AuthException($"Too many failed attempts. Try again after {u.LockedUntil:HH:mm}.");

        if (!PasswordHasher.Verify(password ?? "", u.PasswordHash))
        {
            var failed = u.FailedLoginCount + 1;
            DateTime? lockUntil = failed >= MaxFailedAttempts ? DateTime.Now.Add(LockDuration) : null;
            c.Execute("UPDATE Users SET FailedLoginCount=@f, LockedUntil=@l WHERE Id=@Id",
                new { f = lockUntil.HasValue ? 0 : failed, l = lockUntil, u.Id });
            throw new AuthException("Wrong email or password.");
        }

        c.Execute("UPDATE Users SET FailedLoginCount=0, LockedUntil=NULL, LastLoginAt=SYSDATETIME() WHERE Id=@Id", new { u.Id });
        return u;
    }

    public User LoginWithGoogle(string googleId, string email, string name)
    {
        email = Guard.Email(email);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        var u = c.QueryFirstOrDefault<User>(
            "SELECT * FROM Users WHERE GoogleId=@googleId OR Email=@email", new { googleId, email }, tx);
        if (u != null)
        {
            if (!u.IsActive) throw new AuthException("This account is disabled. Please contact an administrator.");
            c.Execute("UPDATE Users SET GoogleId=@googleId, LastLoginAt=SYSDATETIME() WHERE Id=@Id", new { googleId, u.Id }, tx);
        }
        else
        {
            var fullName = string.IsNullOrWhiteSpace(name) ? email : name.Trim();
            var id = c.ExecuteScalar<int>(
                @"INSERT INTO Users(FullName,Email,GoogleId,Role,LastLoginAt)
                  OUTPUT INSERTED.Id VALUES(@fullName,@email,@googleId,@role,SYSDATETIME())",
                new { fullName, email, googleId, role = UserRole.Client }, tx);
            ClientService.EnsureClientForUser(c, tx, id, fullName, email, null);
            u = new User { Id = id };
        }
        tx.Commit();
        return c.QuerySingle<User>("SELECT * FROM Users WHERE Id=@Id", new { u.Id });
    }

    public void StartSession(User user)
    {
        int? clientId = null;
        if (user.Role == UserRole.Client)
            clientId = new ClientService().GetClientIdForUser(user.Id);
        AppSession.SignIn(user, clientId);
        AppLogger.Info($"Signed in: {user.Email} ({user.Role})");
    }

    public void ChangePassword(int userId, string? currentPassword, string newPassword)
    {
        PasswordHasher.EnsureStrong(newPassword);
        using var c = Db.Open();
        var hash = c.QueryFirstOrDefault<string?>("SELECT PasswordHash FROM Users WHERE Id=@userId", new { userId });
        if (!string.IsNullOrEmpty(hash) && !PasswordHasher.Verify(currentPassword ?? "", hash))
            throw new AuthException("Current password is incorrect.");
        c.Execute("UPDATE Users SET PasswordHash=@h WHERE Id=@userId", new { h = PasswordHasher.Hash(newPassword), userId });
    }

    public User UpdateProfile(int userId, string fullName, string? phone)
    {
        var name = Guard.Required(fullName, "Full name");
        var ph = Guard.Phone(phone);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        c.Execute("UPDATE Users SET FullName=@name, Phone=@ph WHERE Id=@userId", new { name, ph, userId }, tx);
        c.Execute("UPDATE Clients SET FullName=@name, Phone=@ph WHERE UserId=@userId", new { name, ph, userId }, tx);
        tx.Commit();
        var u = c.QuerySingle<User>("SELECT * FROM Users WHERE Id=@userId", new { userId });
        AppSession.Refresh(u);
        return u;
    }
}

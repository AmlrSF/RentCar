namespace RentCar.Business.Services;

public class ClientService : IClientService
{
    public List<ClientListItem> Search(string? keyword, bool blacklistedOnly = false)
    {
        AppSession.Require(Permission.ManageClients);
        using var c = Db.Open();
        return c.Query<ClientListItem>($@"
            SELECT cl.*,
                   (SELECT COUNT(*) FROM Rentals r WHERE r.ClientId=cl.Id AND r.Status IN {SqlConst.BillableRentals}) AS RentalsCount,
                   ISNULL((SELECT SUM({SqlConst.PaidExpr}) FROM Payments p JOIN Rentals r ON r.Id=p.RentalId WHERE r.ClientId=cl.Id),0) AS TotalSpent
            FROM Clients cl
            WHERE (@k IS NULL OR cl.FullName LIKE '%'+@k+'%' OR cl.Phone LIKE '%'+@k+'%' OR cl.Email LIKE '%'+@k+'%'
                   OR cl.NationalId LIKE '%'+@k+'%' OR cl.LicenseNumber LIKE '%'+@k+'%')
              AND (@bl = 0 OR cl.IsBlacklisted = 1)
            ORDER BY cl.FullName",
            new { k = Guard.Optional(keyword), bl = blacklistedOnly }).ToList();
    }

    public Client? GetById(int id)
    {
        using var c = Db.Open();
        return c.QueryFirstOrDefault<Client>("SELECT * FROM Clients WHERE Id=@id", new { id });
    }

    public int? GetClientIdForUser(int userId)
    {
        using var c = Db.Open();
        return c.QueryFirstOrDefault<int?>("SELECT TOP 1 Id FROM Clients WHERE UserId=@userId", new { userId });
    }

    public Client Save(Client client)
    {
        AppSession.Require(Permission.ManageClients);
        client.FullName = Guard.Required(client.FullName, "Full name");
        client.Phone = Guard.Phone(client.Phone);
        client.Email = Guard.OptionalEmail(client.Email);
        client.NationalId = Guard.Optional(client.NationalId);
        client.LicenseNumber = Guard.Optional(client.LicenseNumber);
        if (client.DateOfBirth.HasValue && client.DateOfBirth.Value.Date > DateTime.Today.AddYears(-16))
            throw new InvalidInputException("Date of birth is not valid.");

        using var c = Db.Open();
        if (client.LicenseNumber != null &&
            c.ExecuteScalar<int>("SELECT COUNT(*) FROM Clients WHERE LicenseNumber=@LicenseNumber AND Id<>@Id", client) > 0)
            throw new DuplicateException("A client with this licence number already exists.");
        if (client.NationalId != null &&
            c.ExecuteScalar<int>("SELECT COUNT(*) FROM Clients WHERE NationalId=@NationalId AND Id<>@Id", client) > 0)
            throw new DuplicateException("A client with this ID number already exists.");

        if (client.Id == 0)
            client.Id = c.ExecuteScalar<int>(
                @"INSERT INTO Clients(FullName,Phone,Email,NationalId,LicenseNumber,LicenseExpiry,DateOfBirth,Address,City,Country,Notes,IsBlacklisted)
                  OUTPUT INSERTED.Id
                  VALUES(@FullName,@Phone,@Email,@NationalId,@LicenseNumber,@LicenseExpiry,@DateOfBirth,@Address,@City,@Country,@Notes,@IsBlacklisted)", client);
        else
            c.Execute(
                @"UPDATE Clients SET FullName=@FullName,Phone=@Phone,Email=@Email,NationalId=@NationalId,
                      LicenseNumber=@LicenseNumber,LicenseExpiry=@LicenseExpiry,DateOfBirth=@DateOfBirth,
                      Address=@Address,City=@City,Country=@Country,Notes=@Notes,IsBlacklisted=@IsBlacklisted
                  WHERE Id=@Id", client);
        return client;
    }

    public void SetBlacklisted(int clientId, bool value)
    {
        AppSession.Require(Permission.ManageClients);
        using var c = Db.Open();
        c.Execute("UPDATE Clients SET IsBlacklisted=@value WHERE Id=@clientId", new { value, clientId });
    }

    public void Delete(int clientId)
    {
        AppSession.Require(Permission.ManageUsers); // admin only
        using var c = Db.Open();
        if (c.ExecuteScalar<int>("SELECT COUNT(*) FROM Rentals WHERE ClientId=@clientId", new { clientId }) > 0)
            throw new BusinessRuleException("This client has rentals and cannot be deleted. Blacklist the client instead.");
        c.Execute("DELETE FROM Clients WHERE Id=@clientId", new { clientId });
    }

    /// <summary>Makes sure a login account has a matching client record (used by register / Google / admin).</summary>
    public static void EnsureClientForUser(System.Data.IDbConnection c, System.Data.IDbTransaction tx,
        int userId, string name, string? email, string? phone)
    {
        if (c.ExecuteScalar<int>("SELECT COUNT(*) FROM Clients WHERE UserId=@userId", new { userId }, tx) > 0) return;
        var existing = c.QueryFirstOrDefault<int?>(
            "SELECT TOP 1 Id FROM Clients WHERE UserId IS NULL AND Email=@email", new { email }, tx);
        if (existing.HasValue)
            c.Execute("UPDATE Clients SET UserId=@userId WHERE Id=@id", new { userId, id = existing.Value }, tx);
        else
            c.Execute("INSERT INTO Clients(FullName,Email,Phone,UserId) VALUES(@name,@email,@phone,@userId)",
                new { name, email, phone, userId }, tx);
    }
}

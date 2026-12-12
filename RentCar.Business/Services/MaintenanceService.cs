namespace RentCar.Business.Services;

public class MaintenanceService : IMaintenanceService
{
    public List<MaintenanceListItem> Search(string? keyword, bool? completed)
    {
        AppSession.Require(Permission.ViewMaintenance);
        using var c = Db.Open();
        return c.Query<MaintenanceListItem>(
            @"SELECT m.Id, m.CarId, c.Brand + ' ' + c.Model AS CarTitle, c.Plate, m.Type, m.Description, m.Cost,
                     m.ServiceDate, m.Mileage, m.Workshop, m.NextDueDate, m.IsCompleted
              FROM MaintenanceRecords m JOIN Cars c ON c.Id = m.CarId
              WHERE (@k IS NULL OR c.Brand LIKE '%'+@k+'%' OR c.Model LIKE '%'+@k+'%' OR c.Plate LIKE '%'+@k+'%'
                     OR m.Description LIKE '%'+@k+'%' OR m.Workshop LIKE '%'+@k+'%')
                AND (@done IS NULL OR m.IsCompleted=@done)
              ORDER BY m.IsCompleted, m.ServiceDate DESC",
            new { k = Guard.Optional(keyword), done = completed }).ToList();
    }

    public MaintenanceRecord? GetById(int id)
    {
        using var c = Db.Open();
        return c.QueryFirstOrDefault<MaintenanceRecord>("SELECT * FROM MaintenanceRecords WHERE Id=@id", new { id });
    }

    public MaintenanceRecord Save(MaintenanceRecord m)
    {
        AppSession.Require(Permission.ManageMaintenance);
        if (m.CarId == 0) throw new InvalidInputException("Please select a car.");
        if (m.Cost < 0) throw new InvalidInputException("Cost cannot be negative.");
        m.Description = Guard.Optional(m.Description);
        m.Workshop = Guard.Optional(m.Workshop);
        if (m.NextDueDate.HasValue && m.NextDueDate.Value.Date < m.ServiceDate.Date)
            throw new InvalidInputException("Next due date cannot be before the service date.");

        using var c = Db.Open();
        using var tx = c.BeginTransaction();

        if (!m.IsCompleted)
        {
            // putting a car in the workshop: it must not be rented right now
            var car = c.QuerySingle<Car>("SELECT * FROM Cars WITH (UPDLOCK) WHERE Id=@CarId", new { m.CarId }, tx);
            if (car.Status == CarStatus.Rented)
                throw new BusinessRuleException("This car is currently rented. Wait for the return before sending it to the workshop.");
            c.Execute("UPDATE Cars SET Status=@s WHERE Id=@CarId", new { s = CarStatus.Maintenance, m.CarId }, tx);
        }

        if (m.Id == 0)
            m.Id = c.ExecuteScalar<int>(
                @"INSERT INTO MaintenanceRecords(CarId,Type,Description,Cost,ServiceDate,Mileage,Workshop,NextDueDate,IsCompleted)
                  OUTPUT INSERTED.Id VALUES(@CarId,@Type,@Description,@Cost,@ServiceDate,@Mileage,@Workshop,@NextDueDate,@IsCompleted)", m, tx);
        else
            c.Execute(
                @"UPDATE MaintenanceRecords SET CarId=@CarId,Type=@Type,Description=@Description,Cost=@Cost,ServiceDate=@ServiceDate,
                      Mileage=@Mileage,Workshop=@Workshop,NextDueDate=@NextDueDate,IsCompleted=@IsCompleted WHERE Id=@Id", m, tx);

        if (m.IsCompleted) FinishCar(c, tx, m);
        tx.Commit();
        return m;
    }

    public void Complete(int id)
    {
        AppSession.Require(Permission.ManageMaintenance);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        var m = c.QueryFirstOrDefault<MaintenanceRecord>("SELECT * FROM MaintenanceRecords WHERE Id=@id", new { id }, tx)
                ?? throw new NotFoundException("Record not found.");
        if (m.IsCompleted) return;
        c.Execute("UPDATE MaintenanceRecords SET IsCompleted=1 WHERE Id=@id", new { id }, tx);
        m.IsCompleted = true;
        FinishCar(c, tx, m);
        tx.Commit();
    }

    public void Delete(int id)
    {
        AppSession.Require(Permission.ManageMaintenance);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        var m = c.QueryFirstOrDefault<MaintenanceRecord>("SELECT * FROM MaintenanceRecords WHERE Id=@id", new { id }, tx);
        if (m == null) return;
        c.Execute("DELETE FROM MaintenanceRecords WHERE Id=@id", new { id }, tx);
        m.IsCompleted = true;               // record is gone: release the car if nothing else is open
        FinishCar(c, tx, m);
        tx.Commit();
    }

    /// <summary>Release the car if there is no other open workshop record, and store the next due date.</summary>
    static void FinishCar(Microsoft.Data.SqlClient.SqlConnection c, Microsoft.Data.SqlClient.SqlTransaction tx, MaintenanceRecord m)
    {
        var stillOpen = c.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM MaintenanceRecords WHERE CarId=@CarId AND IsCompleted=0 AND Id<>@Id", m, tx) > 0;
        if (!stillOpen)
            c.Execute("UPDATE Cars SET Status=@s WHERE Id=@CarId AND Status=@maint",
                new { s = CarStatus.Available, m.CarId, maint = CarStatus.Maintenance }, tx);
        if (m.NextDueDate.HasValue)
            c.Execute("UPDATE Cars SET NextMaintenanceDate=@d WHERE Id=@CarId", new { d = m.NextDueDate, m.CarId }, tx);
        if (m.Mileage.HasValue)
            c.Execute("UPDATE Cars SET Mileage=@km WHERE Id=@CarId AND Mileage<@km", new { km = m.Mileage, m.CarId }, tx);
    }
}

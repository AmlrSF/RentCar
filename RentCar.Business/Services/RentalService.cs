using Microsoft.Data.SqlClient;

namespace RentCar.Business.Services;

public class RentalService : IRentalService
{
    static readonly string Select = $@"
        SELECT r.Id, r.CarId, r.ClientId, c.Brand + ' ' + c.Model AS CarTitle, c.Plate, cl.FullName AS ClientName,
               r.StartDate, r.EndDate, r.ActualReturnDate, r.Days, r.DailyRate, r.Discount, r.ExtraFees, r.TotalPrice,
               r.Deposit, ISNULL(pay.Paid,0) AS PaidAmount, r.PickupLocation, r.ReturnLocation,
               r.StartMileage, r.EndMileage, r.Notes, r.Status, r.CreatedAt
        FROM Rentals r
        JOIN Cars c     ON c.Id  = r.CarId
        JOIN Clients cl ON cl.Id = r.ClientId
        OUTER APPLY (SELECT SUM({SqlConst.PaidExpr}) AS Paid FROM Payments WHERE RentalId = r.Id) pay";

    // ------------------------------------------------------------ queries
    public List<RentalListItem> Search(RentalFilter f)
    {
        AppSession.Require(Permission.BookCar);
        using var c = Db.Open();
        return c.Query<RentalListItem>(Select + @"
            WHERE (@k IS NULL OR cl.FullName LIKE '%'+@k+'%' OR c.Brand LIKE '%'+@k+'%' OR c.Model LIKE '%'+@k+'%'
                   OR c.Plate LIKE '%'+@k+'%' OR CAST(r.Id AS NVARCHAR(12)) LIKE '%'+@k+'%')
              AND (@st IS NULL OR r.Status=@st)
              AND (@cid IS NULL OR r.ClientId=@cid)
            ORDER BY r.CreatedAt DESC, r.Id DESC",
            new { k = Guard.Optional(f.Keyword), st = (int?)f.Status, cid = ScopeClientId() }).ToList();
    }

    public RentalListItem? GetById(int id)
    {
        AppSession.Require(Permission.BookCar);
        using var c = Db.Open();
        return c.QueryFirstOrDefault<RentalListItem>(Select + " WHERE r.Id=@id AND (@cid IS NULL OR r.ClientId=@cid)",
            new { id, cid = ScopeClientId() });
    }

    // ------------------------------------------------------------ create
    public Rental Create(CreateRentalRequest r)
    {
        AppSession.Require(Permission.BookCar);
        var staff = AppSession.Can(Permission.ManageRentals);
        var start = r.StartDate.Date;
        var end = r.EndDate.Date;

        if (end <= start) throw new InvalidInputException("The return date must be after the pickup date.");
        if (start < DateTime.Today.AddDays(staff ? -7 : 0))
            throw new InvalidInputException("The pickup date cannot be in the past.");
        if ((end - start).Days > 90) throw new InvalidInputException("A rental cannot be longer than 90 days.");

        var clientId = staff ? r.ClientId : (AppSession.ClientId
            ?? throw new PermissionDeniedException("No client profile is linked to this account."));

        using var c = Db.Open();
        using var tx = c.BeginTransaction();

        var client = c.QueryFirstOrDefault<Client>("SELECT * FROM Clients WHERE Id=@clientId", new { clientId }, tx)
                     ?? throw new NotFoundException("Please select a client.");
        if (client.IsBlacklisted)
            throw new BusinessRuleException("This client is blacklisted and cannot rent a car.");
        var minAge = AppSettings.Current.MinimumDriverAge;
        if (client.DateOfBirth.HasValue && client.DateOfBirth.Value.Date.AddYears(minAge) > start)
            throw new BusinessRuleException($"The driver must be at least {minAge} years old.");
        if (client.LicenseExpiry.HasValue && client.LicenseExpiry.Value.Date < end)
            throw new BusinessRuleException("The driving licence expires before the end of the rental.");

        // lock the car row so two people cannot book the same car at the same time
        var car = c.QueryFirstOrDefault<Car>(
            "SELECT * FROM Cars WITH (UPDLOCK, HOLDLOCK) WHERE Id=@CarId AND IsActive=1", new { r.CarId }, tx)
            ?? throw new NotFoundException("Please select a car.");
        if (car.Status == CarStatus.Maintenance) throw new CarNotAvailableException();
        var overlap = c.ExecuteScalar<int>(
            $"SELECT COUNT(*) FROM Rentals WHERE CarId=@CarId AND Status IN {SqlConst.OpenRentals} AND StartDate<@end AND EndDate>@start",
            new { r.CarId, start, end }, tx);
        if (overlap > 0) throw new CarNotAvailableException();

        var days = Pricing.Days(start, end);
        var subtotal = days * car.DailyPrice;
        var discount = staff ? Math.Clamp(r.Discount, 0, subtotal) : 0m;
        var total = subtotal - discount;
        var deposit = staff ? Math.Max(0, r.Deposit) : 0m;
        var status = staff ? RentalStatus.Confirmed : RentalStatus.Pending;
        var pickup = Guard.Optional(r.PickupLocation) ?? AppSettings.Current.DefaultLocation;
        var ret = Guard.Optional(r.ReturnLocation) ?? pickup;

        var id = c.ExecuteScalar<int>(
            @"INSERT INTO Rentals(CarId,ClientId,CreatedByUserId,StartDate,EndDate,Days,DailyRate,Discount,TotalPrice,Deposit,
                                  PickupLocation,ReturnLocation,Status,Notes)
              OUTPUT INSERTED.Id
              VALUES(@CarId,@clientId,@uid,@start,@end,@days,@rate,@discount,@total,@deposit,@pickup,@ret,@status,@notes)",
            new { r.CarId, clientId, uid = AppSession.RequireUserId(), start, end, days, rate = car.DailyPrice,
                  discount, total, deposit, pickup, ret, status, notes = Guard.Optional(r.Notes) }, tx);
        tx.Commit();

        return c.QuerySingle<Rental>("SELECT * FROM Rentals WHERE Id=@id", new { id });
    }

    // ------------------------------------------------------------ workflow
    public void Confirm(int rentalId)
    {
        AppSession.Require(Permission.ManageRentals);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        var rental = Load(c, tx, rentalId);
        if (rental.Status != RentalStatus.Pending)
            throw new BusinessRuleException("Only pending bookings can be confirmed.");
        c.Execute("UPDATE Rentals SET Status=@s WHERE Id=@rentalId", new { s = RentalStatus.Confirmed, rentalId }, tx);
        tx.Commit();
    }

    public void Start(int rentalId)
    {
        AppSession.Require(Permission.ManageRentals);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        var rental = Load(c, tx, rentalId);
        if (rental.Status != RentalStatus.Confirmed)
            throw new BusinessRuleException("Only confirmed bookings can be picked up. Confirm the booking first.");

        var car = c.QuerySingle<Car>("SELECT * FROM Cars WITH (UPDLOCK) WHERE Id=@CarId", new { rental.CarId }, tx);
        if (car.Status != CarStatus.Available)
            throw new BusinessRuleException($"The car is currently '{car.Status.ToText()}' and cannot be handed over.");

        c.Execute("UPDATE Rentals SET Status=@s, StartMileage=@km WHERE Id=@rentalId",
            new { s = RentalStatus.Active, km = car.Mileage, rentalId }, tx);
        c.Execute("UPDATE Cars SET Status=@s WHERE Id=@CarId", new { s = CarStatus.Rented, rental.CarId }, tx);
        tx.Commit();
    }

    public void Return(ReturnRentalRequest r)
    {
        AppSession.Require(Permission.ManageRentals);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        var rental = Load(c, tx, r.RentalId);
        if (rental.Status != RentalStatus.Active)
            throw new BusinessRuleException("Only active rentals can be returned.");
        if (r.ActualReturnDate.Date < rental.StartDate.Date)
            throw new InvalidInputException("The return date cannot be before the pickup date.");
        if (r.ExtraFees < 0) throw new InvalidInputException("Extra fees cannot be negative.");
        if (r.EndMileage.HasValue && rental.StartMileage.HasValue && r.EndMileage < rental.StartMileage)
            throw new InvalidInputException("End mileage cannot be lower than the start mileage.");

        var lateFee = Pricing.LateFee(rental.DailyRate, Pricing.LateDays(rental.EndDate, r.ActualReturnDate));
        var extra = rental.ExtraFees + lateFee + r.ExtraFees;
        var total = rental.Subtotal - rental.Discount + extra;
        var notes = string.Join(" | ", new[] { rental.Notes, Guard.Optional(r.Notes) }.Where(x => !string.IsNullOrEmpty(x)));

        c.Execute(
            @"UPDATE Rentals SET Status=@s, ActualReturnDate=@ret, EndMileage=@km, ExtraFees=@extra,
                                 TotalPrice=@total, Notes=@notes WHERE Id=@RentalId",
            new { s = RentalStatus.Completed, ret = r.ActualReturnDate.Date, km = r.EndMileage, extra, total, notes, r.RentalId }, tx);
        c.Execute("UPDATE Cars SET Status=@s, Mileage=CASE WHEN @km IS NULL THEN Mileage ELSE @km END WHERE Id=@CarId",
            new { s = CarStatus.Available, km = r.EndMileage, rental.CarId }, tx);

        if (r.PayNowAmount > 0)
        {
            var alreadyPaid = c.ExecuteScalar<decimal?>(
                $"SELECT SUM({SqlConst.PaidExpr}) FROM Payments WHERE RentalId=@RentalId", new { r.RentalId }, tx) ?? 0m;
            if (r.PayNowAmount > total - alreadyPaid + 0.001m)
                throw new BusinessRuleException($"The payment is higher than the balance ({total - alreadyPaid:N2}).");
        }
        if (r.PayNowAmount > 0)
            PaymentService.InsertPayment(c, tx, r.RentalId, r.PayNowAmount, r.PayMethod, PaymentKind.Payment, null, "Collected at return");
        tx.Commit();
    }

    public void Cancel(int rentalId, string? reason)
    {
        AppSession.Require(Permission.BookCar);
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        var rental = Load(c, tx, rentalId);
        var staff = AppSession.Can(Permission.ManageRentals);
        if (!staff && rental.ClientId != AppSession.ClientId)
            throw new PermissionDeniedException("You can only cancel your own bookings.");
        if (rental.Status is not (RentalStatus.Pending or RentalStatus.Confirmed))
            throw new BusinessRuleException("Only pending or confirmed bookings can be cancelled. Active rentals must be returned.");

        var note = string.Join(" | ", new[]
        {
            rental.Notes,
            $"Cancelled by {AppSession.CurrentUser?.FullName}{(string.IsNullOrWhiteSpace(reason) ? "" : ": " + reason.Trim())}"
        }.Where(x => !string.IsNullOrEmpty(x)));
        c.Execute("UPDATE Rentals SET Status=@s, Notes=@note WHERE Id=@rentalId",
            new { s = RentalStatus.Cancelled, note, rentalId }, tx);
        tx.Commit();
    }

    // ------------------------------------------------------------ helpers
    static Rental Load(SqlConnection c, SqlTransaction tx, int id) =>
        c.QueryFirstOrDefault<Rental>("SELECT * FROM Rentals WITH (UPDLOCK) WHERE Id=@id", new { id }, tx)
        ?? throw new NotFoundException("Rental not found.");

    /// <summary>Staff see everything (null), a client only their own rentals.</summary>
    static int? ScopeClientId() =>
        AppSession.Can(Permission.ViewAllRentals) ? null
        : AppSession.ClientId ?? throw new PermissionDeniedException("No client profile is linked to this account.");
}

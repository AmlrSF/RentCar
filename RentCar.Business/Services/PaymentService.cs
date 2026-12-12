using Microsoft.Data.SqlClient;

namespace RentCar.Business.Services;

public class PaymentService : IPaymentService
{
    const string Select = @"
        SELECT p.Id, p.RentalId, c.Brand + ' ' + c.Model AS CarTitle, cl.FullName AS ClientName,
               p.Amount, p.Method, p.Kind, p.Reference, u.FullName AS ReceivedBy, p.PaidAt
        FROM Payments p
        JOIN Rentals r  ON r.Id = p.RentalId
        JOIN Cars c     ON c.Id = r.CarId
        JOIN Clients cl ON cl.Id = r.ClientId
        LEFT JOIN Users u ON u.Id = p.ReceivedByUserId";

    public List<PaymentListItem> Search(PaymentFilter f)
    {
        AppSession.Require(Permission.ViewPayments);
        using var c = Db.Open();
        var sql = Select + @"
            WHERE (@k IS NULL OR cl.FullName LIKE '%'+@k+'%' OR c.Brand LIKE '%'+@k+'%' OR c.Model LIKE '%'+@k+'%'
                   OR CAST(r.Id AS NVARCHAR(12)) LIKE '%'+@k+'%' OR p.Reference LIKE '%'+@k+'%')
              AND (@m IS NULL OR p.Method=@m)
              AND (@cid IS NULL OR r.ClientId=@cid)
            ORDER BY p.PaidAt DESC";
        return c.Query<PaymentListItem>(sql, new
        {
            k = Guard.Optional(f.Keyword),
            m = (int?)f.Method,
            cid = ScopeClientId()
        }).ToList();
    }

    public List<PaymentListItem> GetByRental(int rentalId)
    {
        AppSession.Require(Permission.ViewPayments);
        using var c = Db.Open();
        return c.Query<PaymentListItem>(Select + " WHERE p.RentalId=@rentalId AND (@cid IS NULL OR r.ClientId=@cid) ORDER BY p.PaidAt DESC",
            new { rentalId, cid = ScopeClientId() }).ToList();
    }

    public Payment Add(PaymentRequest r)
    {
        AppSession.Require(Permission.ManagePayments);
        Guard.Positive(r.Amount, "Amount");
        using var c = Db.Open();
        using var tx = c.BeginTransaction();

        var rental = c.QueryFirstOrDefault<Rental>("SELECT * FROM Rentals WHERE Id=@RentalId", r, tx)
                     ?? throw new NotFoundException("Rental not found.");
        var paid = c.ExecuteScalar<decimal?>(
            $"SELECT SUM({SqlConst.PaidExpr}) FROM Payments WHERE RentalId=@RentalId", r, tx) ?? 0m;

        if (r.Kind == PaymentKind.Payment)
        {
            if (rental.Status == RentalStatus.Cancelled)
                throw new BusinessRuleException("This rental is cancelled. Use a refund instead.");
            if (r.Amount > rental.TotalPrice - paid + 0.001m)
                throw new BusinessRuleException($"Amount is higher than the balance ({rental.TotalPrice - paid:N2}).");
        }
        else if (r.Amount > paid + 0.001m)
            throw new BusinessRuleException($"Refund is higher than the amount paid ({paid:N2}).");

        var p = InsertPayment(c, tx, r.RentalId, r.Amount, r.Method, r.Kind, r.Reference, r.Notes);
        tx.Commit();
        return p;
    }

    internal static Payment InsertPayment(SqlConnection c, SqlTransaction tx, int rentalId, decimal amount,
        PaymentMethod method, PaymentKind kind, string? reference, string? notes)
    {
        var p = new Payment
        {
            RentalId = rentalId, Amount = Math.Round(amount, 2), Method = method, Kind = kind,
            Reference = Guard.Optional(reference), Notes = Guard.Optional(notes),
            ReceivedByUserId = AppSession.CurrentUser?.Id, PaidAt = DateTime.Now
        };
        p.Id = c.ExecuteScalar<int>(
            @"INSERT INTO Payments(RentalId,Amount,Method,Kind,Reference,Notes,ReceivedByUserId,PaidAt)
              OUTPUT INSERTED.Id VALUES(@RentalId,@Amount,@Method,@Kind,@Reference,@Notes,@ReceivedByUserId,@PaidAt)", p, tx);
        return p;
    }

    static int? ScopeClientId() =>
        AppSession.Can(Permission.ManagePayments) ? null
        : AppSession.ClientId ?? throw new PermissionDeniedException("No client profile is linked to this account.");
}

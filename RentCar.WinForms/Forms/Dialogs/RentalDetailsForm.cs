namespace RentCar.WinForms.Forms.Dialogs;

public class RentalDetailsForm : FormDialog
{
    public RentalDetailsForm(RentalListItem r)
        : base($"Rental {r.Reference}", $"{r.CarTitle} · {r.ClientName}", 820, null, "Close")
    {
        AddInfo("Status", r.StatusText);
        AddInfo("Created", r.CreatedAt.ToString("dd MMM yyyy HH:mm"));

        AddSection("Trip");
        AddInfo("Pickup", $"{r.StartText} · {r.PickupLocation}");
        AddInfo("Return (planned)", $"{r.EndText} · {r.ReturnLocation}");
        AddInfo("Returned on", Fmt.Date(r.ActualReturnDate));
        AddInfo("Days", r.Days.ToString());
        AddInfo("Mileage", r.StartMileage.HasValue ? $"{r.StartMileage:N0} → {(r.EndMileage.HasValue ? r.EndMileage.Value.ToString("N0") : "…")} km" : "—");
        AddInfo("Car plate", r.Plate);

        AddSection("Money");
        AddInfo("Daily rate", Fmt.Money(r.DailyRate));
        AddInfo("Discount", Fmt.Money(r.Discount));
        AddInfo("Extra fees", Fmt.Money(r.ExtraFees));
        AddInfo("Deposit held", Fmt.Money(r.Deposit));
        AddInfo("Total", Fmt.Money(r.TotalPrice));
        AddInfo("Paid / balance", $"{Fmt.Money(r.PaidAmount)}  /  {Fmt.Money(r.Balance)}");

        AddSection("Payments");
        var grid = new ModernGrid { EmptyText = "No payments recorded" };
        grid.RowTemplate.Height = 40;
        grid.AddText(nameof(PaymentListItem.PaidText), "Date", 120);
        grid.AddText(nameof(PaymentListItem.MethodText), "Method", 90);
        grid.AddPill(nameof(PaymentListItem.KindText), "Type", 80);
        grid.AddMoney(nameof(PaymentListItem.SignedAmount), "Amount", 90);
        UI.Try(this, () => grid.Bind(new PaymentService().GetByRental(r.Id)));
        AddFull(grid, 170);

        if (!string.IsNullOrWhiteSpace(r.Notes))
        {
            AddSection("Notes");
            AddFull(new Label { Text = r.Notes, Font = Theme.Font(10f), ForeColor = Theme.Text, AutoSize = false }, 60);
        }
    }
}

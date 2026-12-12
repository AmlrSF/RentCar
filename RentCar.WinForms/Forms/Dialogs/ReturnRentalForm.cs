namespace RentCar.WinForms.Forms.Dialogs;

/// <summary>Vehicle check-in: late fee, extra fees and an optional payment.</summary>
public class ReturnRentalForm : FormDialog
{
    readonly RentalListItem rental;
    readonly IRentalService svc = new RentalService();

    readonly ModernDate returnDate = new();
    readonly ModernNumber endKm = new();
    readonly ModernNumber extra = new(2);
    readonly ModernNumber payNow = new(2);
    readonly ModernSelect method = ModernSelect.ForEnum<PaymentMethod>();
    readonly ModernTextBox notes = new() { Multiline = true, Height = 64, Placeholder = "Condition of the car, damages..." };
    readonly SummaryPanel summary = new();

    public ReturnRentalForm(RentalListItem rental)
        : base("Return vehicle", $"{rental.Reference} · {rental.CarTitle} · {rental.ClientName}", 760, "Complete return")
    {
        this.rental = rental;
        returnDate.Picker.MinDate = rental.StartDate.Date;
        returnDate.Value = DateTime.Today < rental.StartDate.Date ? rental.StartDate.Date : DateTime.Today;
        endKm.Minimum = 0; endKm.Maximum = 2_000_000; endKm.Value = rental.StartMileage ?? 0;

        AddInfo("Planned period", rental.Period);
        AddInfo("Daily rate", Fmt.Money(rental.DailyRate));
        AddInfo("Total so far", Fmt.Money(rental.TotalPrice));
        AddInfo("Already paid", Fmt.Money(rental.PaidAmount));

        AddSection("Return");
        AddField("Actual return date", returnDate);
        AddField($"End mileage (start: {rental.StartMileage?.ToString("N0") ?? "—"} km)", endKm);
        AddField("Extra fees (damage, fuel, cleaning)", extra);
        AddField("Collect payment now", payNow);
        AddField("Payment method", method);
        AddField("Notes", notes, true);
        AddFull(summary, 92);

        returnDate.ValueChanged += (_, _) => Recalc();
        extra.ValueChanged += (_, _) => Recalc();
        Recalc(setPayment: true);
    }

    void Recalc(bool setPayment = false)
    {
        var lateDays = Pricing.LateDays(rental.EndDate, returnDate.Date);
        var lateFee = Pricing.LateFee(rental.DailyRate, lateDays);
        var total = rental.TotalPrice + lateFee + extra.Value;
        var balance = Math.Max(0, total - rental.PaidAmount);
        if (setPayment || payNow.Value > balance) payNow.Value = balance;

        summary.Set(
            lateDays > 0 ? $"{lateDays} day(s) late · late fee {Fmt.Money(lateFee)}" : "Returned on time — no late fee",
            "New total: " + Fmt.Money(total),
            "Balance after return: " + Fmt.Money(balance));
    }

    protected override bool OnSave()
    {
        svc.Return(new ReturnRentalRequest
        {
            RentalId = rental.Id,
            ActualReturnDate = returnDate.Date,
            EndMileage = endKm.IntValue > 0 ? endKm.IntValue : null,
            ExtraFees = extra.Value,
            Notes = notes.Text,
            PayNowAmount = payNow.Value,
            PayMethod = method.EnumValue<PaymentMethod>() ?? PaymentMethod.Cash
        });
        return true;
    }
}

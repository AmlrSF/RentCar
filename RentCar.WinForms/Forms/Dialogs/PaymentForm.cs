namespace RentCar.WinForms.Forms.Dialogs;

public class PaymentForm : FormDialog
{
    readonly IPaymentService svc = new PaymentService();
    readonly List<RentalListItem> all;
    readonly int? fixedRentalId;

    readonly ModernSelect rental = new();
    readonly ModernSelect kind = ModernSelect.ForEnum<PaymentKind>();
    readonly ModernNumber amount = new(2) { Minimum = 0 };
    readonly ModernSelect method = ModernSelect.ForEnum<PaymentMethod>();
    readonly ModernTextBox reference = new() { Placeholder = "Receipt / cheque / transfer number (optional)" };
    readonly ModernTextBox notes = new() { Multiline = true, Height = 64, Placeholder = "Optional" };
    readonly SummaryPanel summary = new();

    public PaymentForm(int? rentalId = null)
        : base("Record payment", "Cash, card, transfer or cheque received from the client", 740, "Save payment")
    {
        fixedRentalId = rentalId;
        all = new RentalService().Search(new RentalFilter());

        AddField("Rental", rental, true);
        AddField("Type", kind); AddField("Amount (" + AppSettings.Current.Currency + ")", amount);
        AddField("Method", method); AddField("Reference", reference);
        AddField("Notes", notes, true);
        AddFull(summary, 92);

        kind.SelectionChanged += (_, _) => { Rebuild(); };
        rental.SelectionChanged += (_, _) => { SetDefaultAmount(); Recalc(); };
        amount.ValueChanged += (_, _) => Recalc();

        Rebuild();
        if (fixedRentalId.HasValue) rental.Enabled = false;
    }

    PaymentKind Kind => kind.EnumValue<PaymentKind>() ?? PaymentKind.Payment;
    RentalListItem? Selected => rental.Value as RentalListItem;

    void Rebuild()
    {
        var keep = fixedRentalId ?? Selected?.Id;
        var list = Kind == PaymentKind.Payment
            ? all.Where(r => r.Status != RentalStatus.Cancelled && r.Balance > 0 || r.Id == fixedRentalId)
            : all.Where(r => r.PaidAmount > 0 || r.Id == fixedRentalId);
        rental.SetOptions(list.Select(r => new Option(
            $"{r.Reference}  ·  {r.CarTitle}  ·  {r.ClientName}  ·  balance {Fmt.Money(r.Balance)}", r)).ToList());
        var match = list.FirstOrDefault(r => r.Id == keep);
        if (match != null) rental.SelectValue(match);
        SetDefaultAmount(); Recalc();
    }

    void SetDefaultAmount()
    {
        var r = Selected;
        amount.Value = r == null ? 0 : Kind == PaymentKind.Payment ? Math.Max(0, r.Balance) : Math.Max(0, r.PaidAmount);
    }

    void Recalc()
    {
        var r = Selected;
        if (r == null) { summary.Set("No rental selected", "—"); return; }
        var after = Kind == PaymentKind.Payment ? r.Balance - amount.Value : r.Balance + amount.Value;
        summary.Set($"Total {Fmt.Money(r.TotalPrice)}  ·  paid {Fmt.Money(r.PaidAmount)}",
            (Kind == PaymentKind.Payment ? "Received: " : "Refund: ") + Fmt.Money(amount.Value),
            "Balance after: " + Fmt.Money(after));
    }

    protected override bool OnSave()
    {
        var r = Selected ?? throw new InvalidInputException("Please select a rental.");
        svc.Add(new PaymentRequest
        {
            RentalId = r.Id, Amount = amount.Value, Kind = Kind,
            Method = method.EnumValue<PaymentMethod>() ?? PaymentMethod.Cash,
            Reference = reference.Text, Notes = notes.Text
        });
        return true;
    }
}

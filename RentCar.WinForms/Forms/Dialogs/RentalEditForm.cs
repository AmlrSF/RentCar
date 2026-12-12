namespace RentCar.WinForms.Forms.Dialogs;

/// <summary>New booking. Staff book for any client and are confirmed at once; clients send a request.</summary>
public class RentalEditForm : FormDialog
{
    readonly ICarService cars = new CarService();
    readonly IRentalService rentals = new RentalService();
    readonly bool staff = AppSession.Can(Permission.ManageRentals);
    readonly Car? preselect;

    readonly ModernSelect client = new();
    readonly ModernTextBox ownName = new() { ReadOnly = true };
    readonly ModernSelect car = new();
    readonly ModernDate start = new();
    readonly ModernDate end = new();
    readonly ModernTextBox pickup = new();
    readonly ModernTextBox ret = new();
    readonly ModernNumber discount = new(2);
    readonly ModernNumber deposit = new(2);
    readonly ModernTextBox notes = new() { Multiline = true, Height = 64, Placeholder = "Optional notes" };
    readonly SummaryPanel summary = new();
    bool loading;

    public Rental? CreatedRental { get; private set; }

    public RentalEditForm(Car? preselected = null)
        : base("New booking",
               AppSession.Can(Permission.ManageRentals) ? "Choose a client, a car and the dates" : "Pick your dates and car — we will confirm shortly",
               780, AppSession.Can(Permission.ManageRentals) ? "Confirm booking" : "Request booking")
    {
        preselect = preselected;

        var minDate = DateTime.Today.AddDays(staff ? -7 : 0);
        start.Picker.MinDate = minDate; end.Picker.MinDate = minDate;
        start.Value = DateTime.Today; end.Value = DateTime.Today.AddDays(1);
        pickup.Text = AppSettings.Current.DefaultLocation; ret.Text = AppSettings.Current.DefaultLocation;

        AddSection("Who");
        if (staff)
        {
            var list = new ClientService().Search(null).Select(c =>
                new Option($"{c.FullName}  ·  {c.Phone}{(c.IsBlacklisted ? "  (blacklisted)" : "")}", c.Id)).ToList();
            client.SetOptions(list);
            AddField("Client", client, true);
        }
        else
        {
            ownName.Text = AppSession.CurrentUser?.FullName ?? "";
            AddField("Booking for", ownName, true);
        }

        AddSection("When");
        AddField("Pickup date", start); AddField("Return date", end);
        AddField("Pickup location", pickup); AddField("Return location", ret);

        AddSection("Which car");
        AddField("Available cars for these dates", car, true);

        if (staff)
        {
            AddSection("Terms");
            AddField("Discount (" + AppSettings.Current.Currency + ")", discount);
            AddField("Deposit held (" + AppSettings.Current.Currency + ")", deposit);
        }
        AddField("Notes", notes, true);
        AddFull(summary, 92);

        start.ValueChanged += (_, _) =>
        {
            if (loading) return;
            if (end.Date <= start.Date) { loading = true; end.Value = start.Date.AddDays(1); loading = false; }
            ReloadCars();
        };
        end.ValueChanged += (_, _) => { if (!loading) ReloadCars(); };
        car.SelectionChanged += (_, _) => Recalc();
        discount.ValueChanged += (_, _) => Recalc();

        ReloadCars();
    }

    Car? SelectedCar => car.Value as Car;

    void ReloadCars()
    {
        ShowError("");
        if (end.Date <= start.Date)
        {
            car.SetOptions(Array.Empty<Option>());
            ShowError("The return date must be after the pickup date.");
            Recalc();
            return;
        }

        var keepId = SelectedCar?.Id ?? preselect?.Id;
        var available = cars.GetAvailable(start.Date, end.Date);
        car.SetOptions(available.Select(c => new Option($"{c.Title}  ·  {c.CategoryText}  ·  {Fmt.Money(c.DailyPrice)} / day", c)).ToList());

        var match = available.FirstOrDefault(c => c.Id == keepId);
        if (match != null) car.SelectValue(match);
        else if (preselect != null && SelectedCar?.Id != preselect.Id)
            ShowError($"{preselect.Title} is not available for these dates. Change the dates or choose another car.");
        Recalc();
    }

    void Recalc()
    {
        var c = SelectedCar;
        if (c == null) { summary.Set("No car selected", "—"); return; }
        var days = Pricing.Days(start.Date, end.Date);
        var sub = days * c.DailyPrice;
        var disc = staff ? Math.Min(discount.Value, sub) : 0;
        var line = $"{days} day{(days > 1 ? "s" : "")} × {Fmt.Money(c.DailyPrice)} = {Fmt.Money(sub)}" +
                   (disc > 0 ? $"   −   discount {Fmt.Money(disc)}" : "");
        summary.Set(line, "Total: " + Fmt.Money(sub - disc),
            staff ? "" : "Payment is collected at the agency. Your booking is confirmed by our team.");
    }

    protected override bool OnSave()
    {
        var c = SelectedCar ?? throw new InvalidInputException("Please select a car.");
        var clientId = 0;
        if (staff) clientId = client.IntValue ?? throw new InvalidInputException("Please select a client.");

        CreatedRental = rentals.Create(new CreateRentalRequest
        {
            CarId = c.Id, ClientId = clientId,
            StartDate = start.Date, EndDate = end.Date,
            PickupLocation = pickup.Text, ReturnLocation = ret.Text,
            Discount = staff ? discount.Value : 0, Deposit = staff ? deposit.Value : 0,
            Notes = notes.Text
        });
        return true;
    }
}

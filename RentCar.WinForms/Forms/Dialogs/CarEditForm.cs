namespace RentCar.WinForms.Forms.Dialogs;

public class CarEditForm : FormDialog
{
    readonly Car car;
    readonly ICarService svc = new CarService();

    readonly ModernTextBox brand = new() { Placeholder = "e.g. Audi" };
    readonly ModernTextBox model = new() { Placeholder = "e.g. A4" };
    readonly ModernTextBox plate = new() { Placeholder = "12345-A-1" };
    readonly ModernTextBox vin = new() { Placeholder = "Optional" };
    readonly ModernTextBox color = new() { Placeholder = "e.g. Black" };
    readonly ModernTextBox features = new() { Placeholder = "GPS, Bluetooth, Leather seats...", Multiline = true, Height = 70 };
    readonly ModernTextBox description = new() { Placeholder = "Short description shown to clients", Multiline = true, Height = 70 };
    readonly ModernTextBox imageBox = new() { ReadOnly = true, Placeholder = "No picture selected" };
    readonly ModernNumber year = new() { Minimum = 1990, Maximum = 2100 };
    readonly ModernNumber seats = new() { Minimum = 1, Maximum = 20 };
    readonly ModernNumber doors = new() { Minimum = 2, Maximum = 6 };
    readonly ModernNumber mileage = new() { Maximum = 2_000_000 };
    readonly ModernNumber price = new(2) { Minimum = 0, Maximum = 1_000_000 };
    readonly ModernSelect category = ModernSelect.ForEnum<CarCategory>();
    readonly ModernSelect transmission = ModernSelect.ForEnum<TransmissionType>();
    readonly ModernSelect fuel = ModernSelect.ForEnum<FuelType>();
    readonly ModernSelect status = ModernSelect.ForEnum<CarStatus>();
    readonly ModernDate insurance = new(true);
    readonly ModernDate inspection = new(true);
    readonly ModernDate nextService = new(true);
    string? pickedImage;

    public CarEditForm(Car? existing = null)
        : base(existing == null ? "Add a car" : "Edit car",
               existing == null ? "Enter the vehicle details" : existing.Title + " · " + existing.Plate, 800)
    {
        car = existing ?? new Car();

        // load
        brand.Text = car.Brand; model.Text = car.Model; plate.Text = car.Plate; vin.Text = car.Vin ?? "";
        color.Text = car.Color ?? ""; features.Text = car.Features ?? ""; description.Text = car.Description ?? "";
        imageBox.Text = car.ImagePath ?? "";
        year.Value = car.Year; seats.Value = car.Seats; doors.Value = car.Doors; mileage.Value = car.Mileage; price.Value = car.DailyPrice;
        category.SelectValue(car.Category); transmission.SelectValue(car.Transmission);
        fuel.SelectValue(car.FuelType); status.SelectValue(car.Status);
        insurance.Value = car.InsuranceExpiry; inspection.Value = car.InspectionExpiry; nextService.Value = car.NextMaintenanceDate;

        AddSection("Identity");
        AddField("Brand", brand); AddField("Model", model);
        AddField("Year", year); AddField("Plate number", plate);
        AddField("Category", category); AddField("Color", color);
        AddSection("Specifications");
        AddField("Transmission", transmission); AddField("Fuel", fuel);
        AddField("Seats", seats); AddField("Doors", doors);
        AddField("Mileage (km)", mileage); AddField("VIN (optional)", vin);
        AddSection("Pricing & availability");
        AddField("Daily price (" + AppSettings.Current.Currency + ")", price); AddField("Status", status);
        AddSection("Documents & service");
        AddField("Insurance expiry", insurance); AddField("Technical inspection expiry", inspection);
        AddField("Next maintenance", nextService);

        var browse = new ModernButton { Text = "Browse...", Kind = ButtonKind.Soft, Width = 110, Height = 44, Dock = DockStyle.Right };
        browse.Click += (_, _) => PickImage();
        var imgRow = new Panel { Height = 44 };
        imageBox.Dock = DockStyle.Fill;
        imgRow.Controls.Add(imageBox);
        imgRow.Controls.Add(browse);
        AddField("Picture", imgRow);

        AddSection("Description");
        AddField("Features (comma separated)", features, true);
        AddField("Description", description, true);

        if (car.Id != 0)
        {
            var del = new ModernButton { Text = "Delete", Kind = ButtonKind.Danger };
            del.Click += (_, _) =>
            {
                if (!UI.Confirm(this, $"Remove {car.Title} from the fleet?\nRentals history is kept.")) return;
                if (UI.Try(this, () => svc.Delete(car.Id))) { DialogResult = DialogResult.OK; Close(); }
            };
            AddFooterButton(del);
        }
    }

    void PickImage()
    {
        using var dlg = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.webp|All files|*.*", Title = "Choose a car picture" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        pickedImage = dlg.FileName;
        imageBox.Text = Path.GetFileName(dlg.FileName);
    }

    protected override bool OnSave()
    {
        car.Brand = brand.Text; car.Model = model.Text; car.Plate = plate.Text; car.Vin = vin.Text; car.Color = color.Text;
        car.Features = features.Text; car.Description = description.Text;
        car.Year = year.IntValue; car.Seats = seats.IntValue; car.Doors = doors.IntValue; car.Mileage = mileage.IntValue;
        car.DailyPrice = price.Value;
        car.Category = category.EnumValue<CarCategory>() ?? CarCategory.Sedan;
        car.Transmission = transmission.EnumValue<TransmissionType>() ?? TransmissionType.Manual;
        car.FuelType = fuel.EnumValue<FuelType>() ?? FuelType.Diesel;
        car.Status = status.EnumValue<CarStatus>() ?? CarStatus.Available;
        car.InsuranceExpiry = insurance.Value; car.InspectionExpiry = inspection.Value; car.NextMaintenanceDate = nextService.Value;
        if (pickedImage != null) car.ImagePath = ImageStore.Import(pickedImage);
        svc.Save(car);
        return true;
    }
}

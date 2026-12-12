namespace RentCar.WinForms.Forms.Dialogs;

public class MaintenanceForm : FormDialog
{
    readonly MaintenanceRecord record;
    readonly IMaintenanceService svc = new MaintenanceService();

    readonly ModernSelect car = new();
    readonly ModernSelect type = ModernSelect.ForEnum<MaintenanceType>();
    readonly ModernDate serviceDate = new();
    readonly ModernNumber cost = new(2);
    readonly ModernNumber mileage = new() { Maximum = 2_000_000 };
    readonly ModernTextBox workshop = new() { Placeholder = "Garage / workshop name" };
    readonly ModernDate nextDue = new(true);
    readonly ModernTextBox description = new() { Multiline = true, Height = 70, Placeholder = "What was done / what is wrong" };
    readonly CheckBox completed = UI.Check("Work is finished (car goes back to Available)");

    public MaintenanceForm(MaintenanceRecord? existing = null, int? carId = null)
        : base(existing == null ? "New maintenance record" : "Edit maintenance record",
               "A car with an open record is marked as In maintenance and cannot be booked", 780)
    {
        record = existing ?? new MaintenanceRecord { CarId = carId ?? 0 };

        var cars = new CarService().Search(new CarSearchFilter());
        car.SetOptions(cars.Select(c => new Option($"{c.Title}  ·  {c.Plate}", c.Id)).ToList(), record.CarId == 0 ? null : record.CarId);
        type.SelectValue(record.Type);
        serviceDate.Value = record.ServiceDate;
        cost.Value = record.Cost; mileage.Value = record.Mileage ?? 0;
        workshop.Text = record.Workshop ?? ""; nextDue.Value = record.NextDueDate;
        description.Text = record.Description ?? ""; completed.Checked = record.IsCompleted;

        AddField("Car", car, true);
        AddField("Type", type); AddField("Service date", serviceDate);
        AddField("Cost (" + AppSettings.Current.Currency + ")", cost); AddField("Mileage (km)", mileage);
        AddField("Workshop", workshop); AddField("Next service due", nextDue);
        AddField("Description", description, true);
        AddField("Status", completed, true);

        if (record.Id != 0)
        {
            var del = new ModernButton { Text = "Delete", Kind = ButtonKind.Danger };
            del.Click += (_, _) =>
            {
                if (!UI.Confirm(this, "Delete this maintenance record?")) return;
                if (UI.Try(this, () => svc.Delete(record.Id))) { DialogResult = DialogResult.OK; Close(); }
            };
            AddFooterButton(del);
        }
    }

    protected override bool OnSave()
    {
        record.CarId = car.IntValue ?? 0;
        record.Type = type.EnumValue<MaintenanceType>() ?? MaintenanceType.Other;
        record.ServiceDate = serviceDate.Date;
        record.Cost = cost.Value;
        record.Mileage = mileage.IntValue > 0 ? mileage.IntValue : null;
        record.Workshop = workshop.Text; record.NextDueDate = nextDue.Value;
        record.Description = description.Text; record.IsCompleted = completed.Checked;
        svc.Save(record);
        return true;
    }
}

namespace RentCar.WinForms.Forms.Dialogs;

public enum CarDetailsAction { None, Edit, Book }

/// <summary>Read-only vehicle sheet with Book / Edit shortcuts.</summary>
public class CarDetailsForm : FormDialog
{
    public CarDetailsAction Action { get; private set; } = CarDetailsAction.None;

    public CarDetailsForm(Car car)
        : base(car.Title, $"{car.CategoryText} · {car.Year} · {car.StatusText}", 760, null, "Close")
    {
        // picture
        var pic = new Panel { BackColor = Color.White };
        pic.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, pic.Width - 1, pic.Height - 1);
            using var path = Theme.Round(r, 14);
            var state = g.Save();
            g.SetClip(path);
            var img = ImageStore.Load(car.ImagePath);
            if (img != null) ImageStore.DrawCover(g, img, r);
            else
            {
                using var br = new LinearGradientBrush(r, Theme.Deep, Theme.Cyan, 25f);
                g.FillRectangle(br, r);
                TextRenderer.DrawText(g, "🚗", Theme.Emoji(54), r, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            g.Restore(state);
        };
        AddFull(pic, 210);

        AddInfo("Daily price", Fmt.Money(car.DailyPrice));
        AddInfo("Status", car.StatusText);
        AddInfo("Transmission", car.Transmission.ToText());
        AddInfo("Fuel", car.FuelType.ToText());
        AddInfo("Seats / doors", $"{car.Seats} seats · {car.Doors} doors");
        AddInfo("Color", car.Color ?? "");
        AddInfo("Mileage", $"{car.Mileage:N0} km");
        AddInfo("Year", car.Year.ToString());

        if (AppSession.IsStaff)
        {
            AddSection("Fleet information");
            AddInfo("Plate number", car.Plate);
            AddInfo("VIN", car.Vin ?? "");
            AddInfo("Insurance expiry", Fmt.Date(car.InsuranceExpiry));
            AddInfo("Inspection expiry", Fmt.Date(car.InspectionExpiry));
            AddInfo("Next maintenance", Fmt.Date(car.NextMaintenanceDate));
        }

        var features = string.Join("  ·  ", car.FeatureList);
        if (features.Length > 0 || !string.IsNullOrWhiteSpace(car.Description))
        {
            AddSection("About this car");
            var about = new Label
            {
                Text = (features.Length > 0 ? features + "\n\n" : "") + (car.Description ?? ""),
                Font = Theme.Font(10f), ForeColor = Theme.Text, AutoSize = false
            };
            AddFull(about, features.Length > 0 && !string.IsNullOrWhiteSpace(car.Description) ? 90 : 56);
        }

        if (AppSession.Can(Permission.BookCar) && car.Status != CarStatus.Maintenance)
        {
            var book = new ModernButton { Text = "Book this car" };
            book.Click += (_, _) => { Action = CarDetailsAction.Book; DialogResult = DialogResult.OK; Close(); };
            AddFooterButton(book);
        }
        if (AppSession.Can(Permission.ManageCars))
        {
            var edit = new ModernButton { Text = "Edit", Kind = ButtonKind.Soft };
            edit.Click += (_, _) => { Action = CarDetailsAction.Edit; DialogResult = DialogResult.OK; Close(); };
            AddFooterButton(edit);
        }
    }
}

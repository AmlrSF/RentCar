namespace RentCar.WinForms.Helpers;

/// <summary>Shared "open details / book / edit" flow used by the Cars page and the client home.</summary>
public static class CarFlow
{
    public static void Details(IWin32Window owner, Car car, Action? onChanged = null)
    {
        using var dlg = new CarDetailsForm(car);
        if (dlg.ShowDialog(owner) != DialogResult.OK) return;
        switch (dlg.Action)
        {
            case CarDetailsAction.Book: Book(owner, car, onChanged); break;
            case CarDetailsAction.Edit:
                using (var edit = new CarEditForm(car))
                    if (edit.ShowDialog(owner) == DialogResult.OK) onChanged?.Invoke();
                break;
        }
    }

    public static void Book(IWin32Window owner, Car car, Action? onChanged = null)
    {
        using var dlg = new RentalEditForm(car);
        if (dlg.ShowDialog(owner) != DialogResult.OK) return;
        UI.Info(owner, AppSession.Can(Permission.ManageRentals)
            ? "Booking confirmed."
            : "Your booking request was sent. Our team will confirm it shortly.");
        onChanged?.Invoke();
        MainForm.GoTo("rentals");
    }
}

namespace RentCar.WinForms.Forms.Dialogs;

public class ClientEditForm : FormDialog
{
    readonly Client client;
    readonly IClientService svc = new ClientService();

    readonly ModernTextBox name = new() { Placeholder = "First and last name" };
    readonly ModernTextBox phone = new() { Placeholder = "+212 6xx xxx xxx" };
    readonly ModernTextBox email = new() { Placeholder = "name@example.com" };
    readonly ModernTextBox nationalId = new() { Placeholder = "ID card / passport number" };
    readonly ModernTextBox licence = new() { Placeholder = "Driving licence number" };
    readonly ModernDate licenceExpiry = new(true);
    readonly ModernDate birth = new(true);
    readonly ModernTextBox city = new();
    readonly ModernTextBox country = new();
    readonly ModernTextBox address = new() { Placeholder = "Street, number, district" };
    readonly ModernTextBox notes = new() { Multiline = true, Height = 70, Placeholder = "Internal notes" };
    readonly CheckBox blacklisted = UI.Check("Blacklisted (this client cannot rent cars)");

    public ClientEditForm(Client? existing = null)
        : base(existing == null ? "New client" : "Edit client",
               existing == null ? "Identity and driving licence information" : existing.FullName, 800)
    {
        client = existing ?? new Client();
        name.Text = client.FullName; phone.Text = client.Phone ?? ""; email.Text = client.Email ?? "";
        nationalId.Text = client.NationalId ?? ""; licence.Text = client.LicenseNumber ?? "";
        licenceExpiry.Value = client.LicenseExpiry; birth.Value = client.DateOfBirth;
        city.Text = client.City ?? ""; country.Text = client.Country ?? ""; address.Text = client.Address ?? "";
        notes.Text = client.Notes ?? ""; blacklisted.Checked = client.IsBlacklisted;

        AddSection("Contact");
        AddField("Full name", name); AddField("Phone", phone);
        AddField("Email", email, true);
        AddSection("Identity & licence");
        AddField("ID / passport number", nationalId); AddField("Date of birth", birth);
        AddField("Driving licence number", licence); AddField("Licence expiry", licenceExpiry);
        AddSection("Address");
        AddField("City", city); AddField("Country", country);
        AddField("Address", address, true);
        AddSection("Other");
        AddField("Notes", notes, true);
        if (AppSession.Can(Permission.ManageClients)) AddField("Standing", blacklisted, true);
    }

    protected override bool OnSave()
    {
        client.FullName = name.Text; client.Phone = phone.Text; client.Email = email.Text;
        client.NationalId = nationalId.Text; client.LicenseNumber = licence.Text;
        client.LicenseExpiry = licenceExpiry.Value; client.DateOfBirth = birth.Value;
        client.City = city.Text; client.Country = country.Text; client.Address = address.Text;
        client.Notes = notes.Text; client.IsBlacklisted = blacklisted.Checked;
        svc.Save(client);
        return true;
    }
}

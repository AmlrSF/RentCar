namespace RentCar.WinForms.Forms.Dialogs;

public class UserEditForm : FormDialog
{
    readonly User user;
    readonly bool isNew;
    readonly IUserService svc = new UserService();

    readonly ModernTextBox name = new() { Placeholder = "Full name" };
    readonly ModernTextBox email = new() { Placeholder = "name@company.com" };
    readonly ModernTextBox phone = new() { Placeholder = "Optional" };
    readonly ModernSelect role = ModernSelect.ForEnum<UserRole>();
    readonly ModernTextBox password = new() { Placeholder = "Min. 8 characters, letters and numbers", Password = true };
    readonly ModernTextBox confirm = new() { Placeholder = "Repeat password", Password = true };
    readonly CheckBox enabled = UI.Check("Account is enabled", true);

    public UserEditForm(User? existing = null)
        : base(existing == null ? "New user" : "Edit user",
               existing == null ? "Create an account and choose its role" : existing.Email, 720)
    {
        user = existing ?? new User();
        isNew = existing == null;

        name.Text = user.FullName; email.Text = user.Email; phone.Text = user.Phone ?? "";
        role.SelectValue(user.Role); enabled.Checked = user.IsActive;
        email.ReadOnly = !isNew;

        AddField("Full name", name); AddField("Email", email);
        AddField("Phone", phone); AddField("Role", role);
        AddInfo("Admin", "Everything: fleet, users, maintenance, payments", true);
        AddInfo("Renter", "Rental desk: clients, bookings, payments", true);
        AddInfo("Client", "Customer: browses cars and manages own bookings", true);
        if (isNew)
        {
            AddSection("Password");
            AddField("Password", password); AddField("Confirm password", confirm);
        }
        AddField("Status", enabled, true);
    }

    protected override bool OnSave()
    {
        if (isNew && password.Text != confirm.Text) throw new InvalidInputException("The two passwords do not match.");
        user.FullName = name.Text; user.Email = email.Text; user.Phone = phone.Text;
        user.Role = role.EnumValue<UserRole>() ?? UserRole.Client;
        user.IsActive = enabled.Checked;
        svc.Save(user, isNew ? password.Text : null);
        return true;
    }
}

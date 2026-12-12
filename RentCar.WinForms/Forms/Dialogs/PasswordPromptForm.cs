namespace RentCar.WinForms.Forms.Dialogs;

/// <summary>Asks an admin for a new password for another user.</summary>
public class PasswordPromptForm : FormDialog
{
    readonly ModernTextBox password = new() { Password = true, Placeholder = "New password" };
    readonly ModernTextBox confirm = new() { Password = true, Placeholder = "Repeat password" };
    public string NewPassword => password.Text;

    public PasswordPromptForm(string userName)
        : base("Reset password", "Set a new password for " + userName, 560, "Reset password")
    {
        AddField("New password", password, true);
        AddField("Confirm password", confirm, true);
    }

    protected override bool OnSave()
    {
        if (password.Text != confirm.Text) throw new InvalidInputException("The two passwords do not match.");
        PasswordHasher.EnsureStrong(password.Text);
        return true;
    }
}

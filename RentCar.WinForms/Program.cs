namespace RentCar.WinForms;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.ThreadException += (_, e) => HandleCrash(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => HandleCrash(e.ExceptionObject as Exception);

        AppSettings.Load();
        try
        {
            DbInitializer.Initialize();        // creates database + tables + first admin on first start
        }
        catch (Exception ex)
        {
            AppLogger.Error(ex, "Database initialisation failed");
            MessageBox.Show(
                "RentCar could not connect to the database.\n\n" + ex.Message +
                "\n\nCheck 'ConnectionString' in appsettings.json and make sure SQL Server / LocalDB is running." +
                "\n\nLog folder: " + AppLogger.Folder,
                "RentCar - database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) break;

            var main = new MainForm();
            Application.Run(main);
            if (!main.LoggedOut) break;       // window closed = exit, logout = back to login
        }
    }

    static void HandleCrash(Exception? ex)
    {
        if (ex == null) return;
        AppLogger.Error(ex, "Unhandled exception");
        MessageBox.Show("An unexpected error occurred:\n" + ex.Message + "\n\nThe details were saved to:\n" + AppLogger.Folder,
            "RentCar", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

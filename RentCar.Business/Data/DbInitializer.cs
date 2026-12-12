using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace RentCar.Business.Data;

/// <summary>Creates the database + tables on first start, so there is nothing to install by hand.</summary>
public static class DbInitializer
{
    public const string DefaultAdminEmail = "admin@rentcar.com";
    public const string DefaultAdminPassword = "Admin@123";

    public static void Initialize()
    {
        var settings = AppSettings.Current;
        var csb = new SqlConnectionStringBuilder(settings.ConnectionString);
        var dbName = csb.InitialCatalog;
        if (string.IsNullOrWhiteSpace(dbName))
            throw new InvalidOperationException("The connection string must contain 'Database=...'.");

        // 1) create the database if missing
        csb.InitialCatalog = "master";
        using (var master = new SqlConnection(csb.ConnectionString))
        {
            master.Open();
            master.Execute("IF DB_ID(@n) IS NULL EXEC('CREATE DATABASE [' + @n + ']')",
                new { n = dbName.Replace("]", "]]") });
        }

        // 2) create the tables if missing
        using var c = Db.Open();
        var hasSchema = c.ExecuteScalar<int>("SELECT CASE WHEN OBJECT_ID('dbo.SchemaInfo','U') IS NULL THEN 0 ELSE 1 END") == 1;
        if (!hasSchema)
        {
            var hasOldTables = c.ExecuteScalar<int>("SELECT CASE WHEN OBJECT_ID('dbo.Users','U') IS NULL THEN 0 ELSE 1 END") == 1;
            if (hasOldTables)
                throw new InvalidOperationException(
                    $"The database '{dbName}' already contains tables from an older version of RentCar.\n" +
                    "Change 'Database=' in appsettings.json to a new name (for example RentCarPro), or drop the old database.");
            RunSchemaScript(c);
            AppLogger.Info("Database schema created.");
        }

        // 3) seed
        using var tx = c.BeginTransaction();
        if (c.ExecuteScalar<int>("SELECT COUNT(*) FROM Users", transaction: tx) == 0)
        {
            c.Execute("INSERT INTO Users(FullName,Email,PasswordHash,Role) VALUES(@n,@e,@h,@r)",
                new { n = "Administrator", e = DefaultAdminEmail, h = PasswordHasher.Hash(DefaultAdminPassword), r = UserRole.Admin }, tx);
            if (settings.SeedDemoData) DemoSeeder.Seed(c, tx);
            AppLogger.Info("Initial data created.");
        }
        tx.Commit();
    }

    static void RunSchemaScript(SqlConnection c)
    {
        var asm = Assembly.GetExecutingAssembly();
        var name = asm.GetManifestResourceNames().First(n => n.EndsWith("schema.sql", StringComparison.OrdinalIgnoreCase));
        using var reader = new StreamReader(asm.GetManifestResourceStream(name)!);
        var script = reader.ReadToEnd();

        using var tx = c.BeginTransaction();
        foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(batch)) c.Execute(batch, transaction: tx);
        tx.Commit();
    }
}

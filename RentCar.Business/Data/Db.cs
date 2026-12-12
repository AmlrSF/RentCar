using Microsoft.Data.SqlClient;

namespace RentCar.Business.Data;

public static class Db
{
    public static SqlConnection Open()
    {
        var c = new SqlConnection(AppSettings.Current.ConnectionString);
        c.Open();
        return c;
    }
}

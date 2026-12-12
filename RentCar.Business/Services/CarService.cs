namespace RentCar.Business.Services;

public class CarService : ICarService
{
    public List<Car> Search(CarSearchFilter f)
    {
        AppSession.Require(Permission.ViewCars);
        using var c = Db.Open();
        return c.Query<Car>(
            @"SELECT * FROM Cars
              WHERE IsActive=1
                AND (@k IS NULL OR Brand LIKE '%'+@k+'%' OR Model LIKE '%'+@k+'%' OR Plate LIKE '%'+@k+'%' OR Color LIKE '%'+@k+'%')
                AND (@cat IS NULL OR Category=@cat)
                AND (@st  IS NULL OR Status=@st)
                AND (@tr  IS NULL OR Transmission=@tr)
                AND (@fu  IS NULL OR FuelType=@fu)
              ORDER BY Brand, Model",
            new
            {
                k = Guard.Optional(f.Keyword),
                cat = (int?)f.Category,
                st = (int?)f.Status,
                tr = (int?)f.Transmission,
                fu = (int?)f.Fuel
            }).ToList();
    }

    public Car? GetById(int id)
    {
        using var c = Db.Open();
        return c.QueryFirstOrDefault<Car>("SELECT * FROM Cars WHERE Id=@id", new { id });
    }

    public Car Save(Car car)
    {
        AppSession.Require(Permission.ManageCars);
        car.Brand = Guard.Required(car.Brand, "Brand");
        car.Model = Guard.Required(car.Model, "Model");
        car.Plate = Guard.Required(car.Plate, "Plate").ToUpperInvariant();
        car.Vin = Guard.Optional(car.Vin);
        car.Color = Guard.Optional(car.Color);
        car.Description = Guard.Optional(car.Description);
        car.Features = Guard.Optional(car.Features);
        Guard.Range(car.Year, 1990, DateTime.Today.Year + 1, "Year");
        Guard.Range(car.Seats, 1, 20, "Seats");
        Guard.Range(car.Doors, 2, 6, "Doors");
        Guard.Range(car.Mileage, 0, 2_000_000, "Mileage");
        Guard.Positive(car.DailyPrice, "Daily price");

        using var c = Db.Open();
        if (c.ExecuteScalar<int>("SELECT COUNT(*) FROM Cars WHERE Plate=@Plate AND IsActive=1 AND Id<>@Id", car) > 0)
            throw new DuplicateException("A car with this plate already exists.");

        if (car.Id == 0)
            car.Id = c.ExecuteScalar<int>(
                @"INSERT INTO Cars(Brand,Model,[Year],Plate,Vin,Category,Color,Transmission,FuelType,Seats,Doors,Mileage,
                                   DailyPrice,Status,ImagePath,Description,Features,InsuranceExpiry,InspectionExpiry,NextMaintenanceDate)
                  OUTPUT INSERTED.Id
                  VALUES(@Brand,@Model,@Year,@Plate,@Vin,@Category,@Color,@Transmission,@FuelType,@Seats,@Doors,@Mileage,
                         @DailyPrice,@Status,@ImagePath,@Description,@Features,@InsuranceExpiry,@InspectionExpiry,@NextMaintenanceDate)", car);
        else
            c.Execute(
                @"UPDATE Cars SET Brand=@Brand,Model=@Model,[Year]=@Year,Plate=@Plate,Vin=@Vin,Category=@Category,Color=@Color,
                      Transmission=@Transmission,FuelType=@FuelType,Seats=@Seats,Doors=@Doors,Mileage=@Mileage,
                      DailyPrice=@DailyPrice,Status=@Status,ImagePath=@ImagePath,Description=@Description,Features=@Features,
                      InsuranceExpiry=@InsuranceExpiry,InspectionExpiry=@InspectionExpiry,NextMaintenanceDate=@NextMaintenanceDate
                  WHERE Id=@Id", car);
        return car;
    }

    public void Delete(int id)
    {
        AppSession.Require(Permission.ManageCars);
        using var c = Db.Open();
        if (c.ExecuteScalar<int>($"SELECT COUNT(*) FROM Rentals WHERE CarId=@id AND Status IN {SqlConst.OpenRentals}", new { id }) > 0)
            throw new BusinessRuleException("This car has pending, confirmed or active rentals and cannot be removed.");

        var hasHistory = c.ExecuteScalar<int>(
            "SELECT (SELECT COUNT(*) FROM Rentals WHERE CarId=@id) + (SELECT COUNT(*) FROM MaintenanceRecords WHERE CarId=@id)",
            new { id }) > 0;
        if (hasHistory) c.Execute("UPDATE Cars SET IsActive=0 WHERE Id=@id", new { id });   // keep history
        else c.Execute("DELETE FROM Cars WHERE Id=@id", new { id });
    }

    public List<Car> GetAvailable(DateTime start, DateTime end, int? excludeRentalId = null)
    {
        using var c = Db.Open();
        return c.Query<Car>(
            $@"SELECT * FROM Cars car
               WHERE car.IsActive=1 AND car.Status<>@maint
                 AND NOT EXISTS (SELECT 1 FROM Rentals r
                                 WHERE r.CarId=car.Id AND r.Status IN {SqlConst.OpenRentals}
                                   AND r.StartDate<@end AND r.EndDate>@start
                                   AND (@ex IS NULL OR r.Id<>@ex))
               ORDER BY car.Brand, car.Model",
            new { maint = CarStatus.Maintenance, start = start.Date, end = end.Date, ex = excludeRentalId }).ToList();
    }

    public bool IsAvailable(int carId, DateTime start, DateTime end, int? excludeRentalId = null) =>
        GetAvailable(start, end, excludeRentalId).Any(x => x.Id == carId);
}

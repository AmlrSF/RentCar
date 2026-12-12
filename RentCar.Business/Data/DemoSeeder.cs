using Microsoft.Data.SqlClient;

namespace RentCar.Business.Data;

/// <summary>Demo cars, clients, rentals and payments so the dashboard looks alive on first run.</summary>
internal static class DemoSeeder
{
    record CarSeed(string Brand, string Model, int Year, string Plate, CarCategory Cat, string Color,
        TransmissionType Tr, FuelType Fuel, int Seats, int Doors, int Km, decimal Price, CarStatus Status,
        string Features, string Desc);

    record ClientSeed(string Name, string Phone, string Email, string Cin, string Lic, string City, int BirthYear);

    public static void Seed(SqlConnection c, SqlTransaction tx)
    {
        var rnd = new Random(2026);
        var today = DateTime.Today;

        // ---- demo staff + client accounts
        var staffId = c.ExecuteScalar<int>(
            "INSERT INTO Users(FullName,Email,Phone,PasswordHash,Role) OUTPUT INSERTED.Id VALUES(@n,@e,@p,@h,@r)",
            new { n = "Sara Rental Desk", e = "staff@rentcar.com", p = "+212 600 111 222", h = PasswordHasher.Hash("Staff@123"), r = UserRole.Renter }, tx);
        var adminId = c.ExecuteScalar<int>("SELECT TOP 1 Id FROM Users WHERE Role=@r", new { r = UserRole.Admin }, tx);
        var demoClientUserId = c.ExecuteScalar<int>(
            "INSERT INTO Users(FullName,Email,Phone,PasswordHash,Role) OUTPUT INSERTED.Id VALUES(@n,@e,@p,@h,@r)",
            new { n = "Youssef Benali", e = "client@rentcar.com", p = "+212 661 234 567", h = PasswordHasher.Hash("Client@123"), r = UserRole.Client }, tx);

        // ---- cars
        var cars = new List<CarSeed>
        {
            new("Audi","A4",2022,"12345-A-1",CarCategory.Sedan,"Black",TransmissionType.Automatic,FuelType.Diesel,5,4,38200,520,CarStatus.Available,"Leather seats, GPS, Bluetooth, Parking sensors","Comfortable executive sedan, ideal for business trips."),
            new("Mazda","CX-5",2021,"22345-B-6",CarCategory.SUV,"Red",TransmissionType.Automatic,FuelType.Petrol,5,5,51200,480,CarStatus.Available,"Reversing camera, Apple CarPlay, Cruise control","Sporty compact SUV with a spacious boot."),
            new("Cadillac","Escalade",2023,"32345-C-7",CarCategory.Luxury,"White",TransmissionType.Automatic,FuelType.Petrol,7,5,12800,1100,CarStatus.Available,"7 seats, Premium audio, Sunroof, Leather","Full-size luxury SUV for groups and VIP transfers."),
            new("Tesla","Model 3",2023,"42345-D-8",CarCategory.Electric,"Blue",TransmissionType.Automatic,FuelType.Electric,5,4,9600,850,CarStatus.Available,"Autopilot, 500 km range, Glass roof","Zero-emission sedan with instant acceleration."),
            new("Opel","Insignia",2020,"52345-E-9",CarCategory.Sedan,"Grey",TransmissionType.Manual,FuelType.Diesel,5,4,88900,380,CarStatus.Maintenance,"GPS, Bluetooth, Cruise control","Reliable family sedan."),
            new("Honda","Civic",2022,"62345-F-1",CarCategory.Compact,"Silver",TransmissionType.Automatic,FuelType.Petrol,5,4,27400,350,CarStatus.Available,"Bluetooth, Lane assist, USB-C","Efficient and fun to drive."),
            new("Dacia","Duster",2022,"72345-G-2",CarCategory.SUV,"Orange",TransmissionType.Manual,FuelType.Diesel,5,5,44100,300,CarStatus.Available,"4x4, Air conditioning, Bluetooth","Best value SUV for road trips."),
            new("Renault","Clio 5",2023,"82345-H-3",CarCategory.Economy,"Yellow",TransmissionType.Manual,FuelType.Petrol,5,5,15300,220,CarStatus.Available,"Air conditioning, Bluetooth","Perfect city car, very low consumption."),
            new("Peugeot","208",2023,"92345-J-4",CarCategory.Economy,"White",TransmissionType.Manual,FuelType.Diesel,5,5,18700,240,CarStatus.Available,"Touch screen, Air conditioning","Stylish and economical."),
            new("Toyota","Corolla Hybrid",2023,"10345-K-5",CarCategory.Compact,"Grey",TransmissionType.Automatic,FuelType.Hybrid,5,4,21000,420,CarStatus.Available,"Hybrid, Lane assist, Adaptive cruise","Smooth hybrid with excellent fuel economy."),
            new("Mercedes-Benz","C-Class",2022,"11345-L-6",CarCategory.Luxury,"Black",TransmissionType.Automatic,FuelType.Diesel,5,4,33500,950,CarStatus.Available,"Burmester audio, Ambient light, Leather","Refined luxury sedan."),
            new("BMW","X3",2022,"12445-M-7",CarCategory.SUV,"Blue",TransmissionType.Automatic,FuelType.Diesel,5,5,40200,880,CarStatus.Available,"xDrive, Panoramic roof, Head-up display","Premium SUV, sporty and practical."),
            new("Volkswagen","Golf 8",2023,"13445-N-8",CarCategory.Compact,"Green",TransmissionType.Manual,FuelType.Petrol,5,5,17800,330,CarStatus.Available,"Digital cockpit, CarPlay","The reference compact."),
            new("Ford","Mustang GT",2021,"14445-P-9",CarCategory.Sport,"Red",TransmissionType.Automatic,FuelType.Petrol,4,2,22100,1300,CarStatus.Available,"V8, Sport exhaust, Leather","Iconic American muscle car."),
        };

        var carRows = new List<(int Id, decimal Price, CarStatus Status)>();
        for (var i = 0; i < cars.Count; i++)
        {
            var s = cars[i];
            // a few cars have documents that expire soon so the alerts panel has something to show
            var insurance = i switch { 3 => today.AddDays(12), 5 => today.AddDays(-4), _ => today.AddDays(rnd.Next(70, 330)) };
            var inspection = i == 7 ? today.AddDays(20) : today.AddDays(rnd.Next(60, 300));
            var nextService = i == 1 ? today.AddDays(9) : today.AddDays(rnd.Next(40, 200));
            var id = c.ExecuteScalar<int>(
                @"INSERT INTO Cars(Brand,Model,[Year],Plate,Category,Color,Transmission,FuelType,Seats,Doors,Mileage,DailyPrice,Status,
                                   Description,Features,InsuranceExpiry,InspectionExpiry,NextMaintenanceDate)
                  OUTPUT INSERTED.Id
                  VALUES(@Brand,@Model,@Year,@Plate,@Cat,@Color,@Tr,@Fuel,@Seats,@Doors,@Km,@Price,@Status,@Desc,@Features,@ins,@insp,@next)",
                new { s.Brand, s.Model, s.Year, s.Plate, s.Cat, s.Color, s.Tr, s.Fuel, s.Seats, s.Doors, s.Km, s.Price,
                      s.Status, s.Desc, s.Features, ins = insurance, insp = inspection, next = nextService }, tx);
            carRows.Add((id, s.Price, s.Status));
        }

        // ---- clients
        var clients = new List<ClientSeed>
        {
            new("Youssef Benali","+212 661 234 567","client@rentcar.com","BK123456","L-2019-4412","Casablanca",1990),
            new("Salma El Idrissi","+212 662 345 678","salma.idrissi@example.com","AB654321","L-2018-1180","Rabat",1993),
            new("Karim Alaoui","+212 663 456 789","karim.alaoui@example.com","CD112233","L-2020-7731","Marrakech",1985),
            new("Nadia Tazi","+212 664 567 890","nadia.tazi@example.com","EF445566","L-2017-5509","Tangier",1992),
            new("Omar Bennani","+212 665 678 901","omar.bennani@example.com","GH778899","L-2021-3302","Fes",1988),
            new("Imane Chraibi","+212 666 789 012","imane.chraibi@example.com","JK990011","L-2019-9921","Casablanca",1995),
            new("Hamza Fassi","+212 667 890 123","hamza.fassi@example.com","LM223344","L-2016-2204","Agadir",1987),
            new("Lina Berrada","+212 668 901 234","lina.berrada@example.com","NP556677","L-2022-6618","Rabat",1998),
        };
        var clientIds = new List<int>();
        foreach (var cl in clients)
        {
            var id = c.ExecuteScalar<int>(
                @"INSERT INTO Clients(FullName,Phone,Email,NationalId,LicenseNumber,LicenseExpiry,DateOfBirth,City,Country,UserId)
                  OUTPUT INSERTED.Id VALUES(@Name,@Phone,@Email,@Cin,@Lic,@exp,@dob,@City,'Morocco',@uid)",
                new { cl.Name, cl.Phone, cl.Email, cl.Cin, cl.Lic, cl.City,
                      exp = today.AddYears(rnd.Next(2, 8)), dob = new DateTime(cl.BirthYear, rnd.Next(1, 13), rnd.Next(1, 28)),
                      uid = cl.Email == "client@rentcar.com" ? demoClientUserId : (int?)null }, tx);
            clientIds.Add(id);
        }

        // ---- rentals + payments: walk each car's timeline so rentals never overlap
        var methods = new[] { PaymentMethod.Cash, PaymentMethod.Card, PaymentMethod.Card, PaymentMethod.BankTransfer };
        var rentedNow = new HashSet<int>();
        var futureCounter = 0;

        foreach (var car in carRows)
        {
            if (car.Status == CarStatus.Maintenance) continue;
            var cursor = today.AddDays(-165 + rnd.Next(0, 10));
            while (true)
            {
                var start = cursor.AddDays(rnd.Next(0, 7));
                if (start > today.AddDays(12)) break;
                var days = rnd.Next(1, 9);
                var end = start.AddDays(days);
                cursor = end;

                var clientId = clientIds[rnd.Next(clientIds.Count)];
                var total = days * car.Price;
                var extra = 0m;
                DateTime? actual = null;
                RentalStatus status;

                if (end < today)
                {
                    status = rnd.NextDouble() < 0.06 ? RentalStatus.Cancelled : RentalStatus.Completed;
                    if (status == RentalStatus.Completed)
                    {
                        actual = end;
                        if (rnd.NextDouble() < 0.1) { actual = end.AddDays(1); extra = Pricing.LateFee(car.Price, 1); total += extra; }
                    }
                }
                else if (start <= today) { status = RentalStatus.Active; rentedNow.Add(car.Id); }
                else status = (++futureCounter % 4 == 0) ? RentalStatus.Pending : RentalStatus.Confirmed;

                var rentalId = c.ExecuteScalar<int>(
                    @"INSERT INTO Rentals(CarId,ClientId,CreatedByUserId,StartDate,EndDate,ActualReturnDate,Days,DailyRate,ExtraFees,TotalPrice,
                                          Deposit,PickupLocation,ReturnLocation,Status,CreatedAt)
                      OUTPUT INSERTED.Id
                      VALUES(@CarId,@clientId,@uid,@start,@end,@actual,@days,@rate,@extra,@total,@dep,'Main agency','Main agency',@status,@created)",
                    new { CarId = car.Id, clientId, uid = rnd.Next(2) == 0 ? adminId : staffId, start, end, actual, days,
                          rate = car.Price, extra, total, dep = rnd.Next(3) == 0 ? 2000m : 0m, status,
                          created = start.AddDays(-rnd.Next(1, 6)).AddHours(rnd.Next(8, 18)) }, tx);

                void Pay(decimal amount, DateTime when) =>
                    c.Execute(@"INSERT INTO Payments(RentalId,Amount,Method,Kind,ReceivedByUserId,PaidAt)
                                VALUES(@rentalId,@amount,@m,@k,@uid,@when)",
                        new { rentalId, amount = Math.Round(amount, 2), m = methods[rnd.Next(methods.Length)],
                              k = PaymentKind.Payment, uid = staffId, when = when.Date.AddHours(rnd.Next(9, 18)) }, tx);

                if (status == RentalStatus.Completed)
                {
                    var half = Math.Round(total / 2, 0);
                    Pay(half, start);
                    Pay(total - half, actual ?? end);
                }
                else if (status == RentalStatus.Active) Pay(Math.Round(total / 2, 0), start);
                else if (status == RentalStatus.Confirmed && rnd.Next(2) == 0) Pay(Math.Round(total * 0.3m, 0), today);
            }
        }

        foreach (var id in rentedNow)
            c.Execute("UPDATE Cars SET Status=@s WHERE Id=@id", new { s = CarStatus.Rented, id }, tx);

        // ---- maintenance history + one car currently in the workshop
        var types = new[] { MaintenanceType.OilChange, MaintenanceType.Tires, MaintenanceType.Brakes, MaintenanceType.Inspection };
        for (var i = 0; i < 7; i++)
        {
            var car = carRows[rnd.Next(carRows.Count)];
            var date = today.AddDays(-rnd.Next(10, 150));
            c.Execute(
                @"INSERT INTO MaintenanceRecords(CarId,Type,Description,Cost,ServiceDate,Workshop,NextDueDate,IsCompleted)
                  VALUES(@id,@t,'Scheduled service',@cost,@date,'Garage Atlas',@next,1)",
                new { id = car.Id, t = types[rnd.Next(types.Length)], cost = rnd.Next(4, 30) * 100m, date, next = date.AddDays(180) }, tx);
        }
        var inWorkshop = carRows.First(x => x.Status == CarStatus.Maintenance);
        c.Execute(
            @"INSERT INTO MaintenanceRecords(CarId,Type,Description,Cost,ServiceDate,Workshop,NextDueDate,IsCompleted)
              VALUES(@id,@t,'Gearbox noise - diagnosis and repair',2800,@date,'Garage Atlas',@next,0)",
            new { id = inWorkshop.Id, t = MaintenanceType.Repair, date = today.AddDays(-3), next = today.AddDays(180) }, tx);
    }
}

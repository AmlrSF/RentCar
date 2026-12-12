# RentCar — Car Rental Management (WinForms · .NET 10 · SQL Server)

```
RentCar.sln(x)
├── RentCar.Models      Entities, Enums, Exceptions, Requests (inputs/filters), ViewModels (read models)
├── RentCar.Business    Configuration, Data (Db, schema.sql, initializer, demo seed), Security, Services + Interfaces, Helpers
└── RentCar.WinForms    Theming, Controls (+ Charts), Forms (Login, Main, Dialogs), Views (pages), Helpers
```

## Run it (3 steps)
1. Open `RentCar.slnx` in Visual Studio 2022/2026 and set **RentCar.WinForms** as startup project.
2. Press **F5**. The database **RentCarPro** and all tables are created automatically on first start (LocalDB).
3. Sign in (demo data is on by default):

| Role | Email | Password |
|---|---|---|
| Admin | admin@rentcar.com | Admin@123 |
| Renter (staff) | staff@rentcar.com | Staff@123 |
| Client | client@rentcar.com | Client@123 |

New people who click **Create an account** on the login screen become **Client**. Admins can create Renter/Admin users in **Users**.

## Roles
| | Admin | Renter | Client |
|---|:-:|:-:|:-:|
| Dashboard (KPIs, charts, alerts) | ✔ | ✔ | – (own home page) |
| Browse cars / book | ✔ | ✔ | ✔ |
| Add / edit / delete cars | ✔ | – | – |
| Clients (CRUD, blacklist) | ✔ | ✔ | – |
| Rentals: confirm, pick-up, return, cancel | ✔ | ✔ | cancel own |
| Payments (record, refund) | ✔ | ✔ | view own |
| Maintenance | ✔ | view | – |
| Users & roles | ✔ | – | – |

Booking flow: Client requests → **Pending** → staff **Confirm** → **Confirmed** → **Pick-up** → **Active** → **Return** → **Completed** (late fee + extra fees + payment at return). Bookings made by staff start as Confirmed.

## Configuration — `RentCar.WinForms/appsettings.json`
* `ConnectionString` — LocalDB by default. For SQL Server: `Server=MYSERVER\SQLEXPRESS;Database=RentCarPro;User Id=...;Password=...;TrustServerCertificate=True;`
  (or set the environment variable `RENTCAR_CONNECTION`).
* `Currency`, `CompanyName`, `MinimumDriverAge`, `LateFeeMultiplier`, `DefaultLocation`.
* `SeedDemoData` / `ShowDemoHint` — set **false** for production.
* `Google.ClientId / ClientSecret` — see below.

> If you used the earlier version of this project, the old `RentCarDb` is not touched; this version uses a new database `RentCarPro`.

## Google sign-in
1. https://console.cloud.google.com → create a project → *APIs & Services → OAuth consent screen* (External, add yourself as test user).
2. *Credentials → Create credentials → OAuth client ID → **Desktop app***.
3. Paste Client ID and Secret into `appsettings.json`. The "Continue with Google" button then opens the browser; new Google users become **Client**.

## Deploy
```powershell
dotnet publish RentCar.WinForms -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```
Copy the `publish` folder to the PC (needs the .NET 10 Desktop Runtime, or use `--self-contained true`). Edit `appsettings.json` next to the .exe.
Before going live: set `SeedDemoData=false`, `ShowDemoHint=false`, **sign in as admin@rentcar.com and change the default password** (My profile).

Logs: `%LocalAppData%\RentCar\logs`. Car pictures: `%LocalAppData%\RentCar\images`.

## Security notes
PBKDF2-SHA256 password hashing (100k iterations) · account lock for 10 min after 5 wrong passwords · role checks are enforced in the Business layer (not only hidden buttons) · parameterised SQL everywhere · bookings use row locks so a car can't be double-booked.

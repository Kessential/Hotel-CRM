# Hotel-CRM

Customer care management for a hotel: support tickets, customers, bookings, satisfaction surveys and reports.
C# / .NET 10, ASP.NET Core Razor Pages (runs locally, opened in a browser), SQLite, xUnit tests.

## Run

```
dotnet build HotelCRM.sln
dotnet test HotelCRM.sln
dotnet run --project src/HotelCRM.GUI
```

Then open `http://localhost:5080`. On the first run the app creates `hotel.db` next to the program
from `Database/schema.sql` and `Database/seed.sql`. To start again from the sample data, stop the app,
delete `hotel.db` and run it again.

## Sample accounts

These accounts exist only in the sample data (`Database/seed.sql`). Usernames ignore case.

| Username | Password | Role | Name | Department |
|---|---|---|---|---|
| `admin` | `Admin@123` | Administrator (Quản trị) | Phạm Quốc Huy | Quan hệ khách hàng |
| `quanly` | `QuanLy@123` | Manager (Quản lý) | Trần Thị Mai | Quan hệ khách hàng |
| `letan` | `LeTan@123` | Receptionist (Lễ tân) | Hoàng Thu Hà | Quan hệ khách hàng |
| `an` | `An@12345` | Agent (Nhân viên CSKH) | Nguyễn Văn An | Quan hệ khách hàng |
| `binh` | `Binh@123` | Agent (Nhân viên CSKH) | Trần Văn Bình | Buồng phòng |

The `letan` account cannot be loaded yet: the `Receptionist` class is still to come.

Passwords are stored as salted PBKDF2-SHA256 hashes. To create the hash for a new account, run from the repository root:

```
dotnet run tools/HashPassword.cs -- <password>
```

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

## Run the published app (no .NET needed)

The published app is self-contained: the .NET runtime, the native SQLite library, `wwwroot` (Bootstrap,
icons, fonts) and `Database/*.sql` are all in one folder, so the target machine needs no .NET and no
internet. Build it from the repository root, for Windows or Linux:

```
dotnet publish src/HotelCRM.GUI -c Release -r win-x64 --self-contained
dotnet publish src/HotelCRM.GUI -c Release -r linux-x64 --self-contained
```

The folder is `src/HotelCRM.GUI/bin/Release/net10.0/<win-x64|linux-x64>/publish/` (about 120 MB);
add `-o <folder>` to put it somewhere else. Then:

1. Copy the whole `publish` folder to the other machine.
2. Run `HotelCRM.GUI.exe` (Windows) or `./HotelCRM.GUI` (Linux). It can be started from any current
   directory: it finds its files next to itself.
3. Open `http://localhost:5080` and log in with a sample account below.

On the first run the app creates `hotel.db` (and `logs/` on the first error) next to the program.
Delete `hotel.db` while the app is stopped to get the sample data back.

Linux needs the ICU library (`libicu`), which desktop distributions already have; a minimal system
may need it installed (Debian/Ubuntu: the `libicuNN` package, for example `apt install libicu76` on
Debian 13). Windows needs nothing.

## Sample accounts

These accounts exist only in the sample data (`Database/seed.sql`). Usernames ignore case.

| Username | Password | Role | Name | Department |
|---|---|---|---|---|
| `admin` | `Admin@123` | Administrator (Quản trị) | Phạm Quốc Huy | Quan hệ khách hàng |
| `quanly` | `QuanLy@123` | Manager (Quản lý) | Trần Thị Mai | Quan hệ khách hàng |
| `letan` | `LeTan@123` | Receptionist (Lễ tân) | Hoàng Thu Hà | Quan hệ khách hàng |
| `an` | `An@12345` | Agent (Nhân viên CSKH) | Nguyễn Văn An | Quan hệ khách hàng |
| `binh` | `Binh@123` | Agent (Nhân viên CSKH) | Trần Văn Bình | Buồng phòng |
| `cuong` | `Cuong@123` | Agent (Nhân viên CSKH) | Lê Văn Cường | Kỹ thuật |
| `dung` | `Dung@123` | Agent (Nhân viên CSKH) | Phạm Thị Dung | Quan hệ khách hàng |
| `hanh` | `Hanh@123` | Agent (Nhân viên CSKH) | Đỗ Thị Hạnh | Buồng phòng |
| `khoa` | `Khoa@123` | Agent (Nhân viên CSKH), locked: cannot sign in | Vũ Đăng Khoa | Kỹ thuật |

Passwords are stored as salted PBKDF2-SHA256 hashes. To create the hash for a new account, run from the repository root:

```
dotnet run tools/HashPassword.cs -- <password>
```

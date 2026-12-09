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

## Sample data

`Database/seed.sql` has 840 rows in 19 tables, written as a hotel would look around 03/12/2026. The app uses the
real clock, so on a later day the stays in progress show as overdue and the future bookings come closer.

Customers, stays, hotel services, points and care campaigns:

| Data | Rows | What is in it |
|---|---|---|
| Customers | 30 | all four tiers: 3 VIP, 5 Gold, 8 Silver, 14 Standard; some refuse marketing messages |
| Room types and rooms | 4 and 50 | rooms 101-605 on six floors; the price of "Deluxe đôi" went up on 01/11/2026, older bookings keep the old price |
| Bookings | 67 | check-in dates from April 2026 to January 2027: 53 checked out, 5 checked in, 5 reserved, 4 cancelled |
| Hotel services and usages | 9 and 10 | four categories, one service is no longer offered; usages recorded on 7 stays |
| Point ledger | 95 | 53 stay lines, 28 goodwill lines (one per closed ticket), 14 redemption and refund lines |
| Interactions | 97 | 69 front desk, phone and email entries, 28 written by the system when a ticket was closed |
| Rewards and redemptions | 7 and 12 | one reward is out of stock, one is no longer offered; 2 redemptions are cancelled |
| Care campaigns and targets | 3 and 11 | one ended on 31/10, two run into December; some targets have not answered |

The other tables belong to staff, tickets and surveys: 3 departments, 9 employees, 40 tickets (28 closed, 3
resolved, 4 in progress, 5 open) with 173 log lines, 5 survey criteria, and 40 surveys (35 answered, 5 waiting)
with 175 answers.

Rows that are handy to try:

- Customer "Nguyễn Văn An" (id 12): Standard with 920 points. A stay worth 500 points moves this customer to Silver.
- Customer "Kiều Thị Thảo" (id 23): Standard with 960 points, checked in to room 402; checking out adds 500 points.
- Room 305 has no booking from 03/12/2026 on, so it can be booked and checked in at once.
- Booking 58 is checked in and has three service lines (1,710,000 đ), to see on the stay detail.

## Customer reports

Page "Báo cáo & dashboard 360" (`/frm207_bc_customer_360`), for `admin` and `quanly` only. It has one tab per
report, each with its own filters, a total line and "Xuất Excel".

| Tab | Report | Filters | Figures |
|---|---|---|---|
| "Theo hạng" | customers by tier, with two charts | check-out date range | customers, spending, points earned, points redeemed |
| "Chương trình" | effect of the care campaigns | start date range | targets, answers, interested, booked, answer rate, booking rate |
| "Khách hàng 360" | one line per customer | name, phone or email; tier | stays, spending, tickets, complaints, average survey score |

How the figures are counted:

- Spending counts checked-out bookings only: nights x the price per night fixed when the room was booked.
- The date range of "Theo hạng" limits spending and points. The number of customers is the number in each tier today.
- Points earned are the stay and goodwill lines of the ledger. Points redeemed are the redemptions not cancelled,
  dated by the day of the redemption.
- The answer rate counts every answer, a refusal included, over all targets of the campaign.
- The average survey score of a customer is the mean of their answered surveys; it stays empty without one.

"Xuất Excel" downloads an `.xlsx` file with every row of the current filters (not only the page on screen), the
export date and the total line. Numbers and money stay numbers in the file, so they can be summed and sorted.

# Task P2 — Hạ tầng (1–4/12/2026)

Giai đoạn P2 của `docs/PLAN.md` (mục 6.3). Mục tiêu: chuyển nền code v1 (WinForms, JSON) sang nền web + SQLite để P3 hai người làm phân hệ song song.

**Mốc kiểm cuối P2 (PLAN 6.3):** đăng nhập được 4 vai trò trên SQLite qua trình duyệt; bản publish self-contained chạy trên máy sạch (4/12); TV2 có 10 unit test xanh.

File này viết theo khuôn `docs/tasks/v2-p1-analysis.md`. Phần TV1 viết chi tiết; phần TV2 chỉ là khung lấy từ PLAN 6.5, đánh dấu **[TV2]** để TV2 tự xác nhận hoặc sửa khi review. Chỗ nào file này không nói thì theo `CLAUDE.md` và `docs/PLAN.md`; chỗ còn phải quyết nằm ở mục 7 (câu hỏi), chưa có câu trả lời thì làm theo plan.

Viết ngày 29/11 (TV1), trên `v2` lúc có PR #16. PR #9 (TV2) và PR #17 (TV1, slide P1) chưa merge; file này không dựa vào nội dung hai PR đó.

## 0. Điểm xuất phát (code trên `v2` ngày 29/11)
Code vẫn là bản v1, trừ khung web của TV2 (PR #10). Những điểm ảnh hưởng tới cách chia module:

| Hiện trạng | Hệ quả cho P2 |
|---|---|
| `HotelCRM.sln` có 6 project: `Domain`, `Business`, `Data`, `WinForms`, `GUI`, `Tests` | đổi tên `Business` → `BLL`, `Data` → `DAL`; xóa `WinForms` |
| `dotnet build HotelCRM.sln` **lỗi trên máy Linux của TV1**: `HotelCRM.WinForms` nhắm `net10.0-windows` (NETSDK1100) | phải xóa `WinForms` **trước** commit đổi tên, để mọi commit của P2-M1 build được trên máy TV1 (mục 3.1) |
| `HotelCRM.GUI` (TV2) chỉ có Razor Pages, `_Layout`, `AppMenu`, `frm001_main` giữ chỗ; chưa tham chiếu `BLL`/`DAL`; chưa có toast | TV1 thêm tham chiếu project, đăng nhập, `ErrorHandler` lên khung này (mục 1.2) |
| `Domain.csproj` có `InternalsVisibleTo HotelCRM.Data`; `Tests.csproj` tham chiếu `Business`, `Data` | sửa trong commit đổi tên (chỉ sửa `.csproj`) |
| `tools/HashPassword.cs` có `#:project ../src/HotelCRM.Business/...` và `using HotelCRM.Business.Security` | sửa đường dẫn sau khi đổi tên (P2-M1, commit 3) |
| Test của TV1 dùng `InMemoryRepository`, `IAssignmentStrategy` (`TicketServiceTests`) | giữ hai thứ này tới khi viết lại `TicketService` ở P3; P2 chỉ xóa 3 strategy cụ thể |
| `IRepository<T>`, `RepositoryExtensions` còn được `CustomerDirectory`, `StayLookup`, 2 observer của TV2 dùng | chưa xóa ở P2; thứ tự bỏ đã chốt ở `07-thiet-ke-lop.md` mục 2.4 (sau khi TV2 chuyển sang interface repository mới) |
| `Employee`, `EmployeeRole` nằm ở `Domain/Common`; chỉ có `Agent`, `Manager`; 3 hàm quyền; câu lỗi tiếng Anh | P2-M4 viết lại theo `07` mục 2.1, 2.2 |
| `.claude/rules/business.md`, `data.md` có `paths: src/HotelCRM.Business/**`, `src/HotelCRM.Data/**`; còn `winforms.md` | sau khi đổi tên, hai file rules không còn tự nạp: sửa rules ngay sau P2-M1 (P2-M2) |
| Chưa có `Database/`, `Resource/`, `.gitattributes`. Mọi file văn bản trong git đã là LF (`git ls-files --eol`: 240 `i/lf`, 0 `i/crlf`) | thêm `.gitattributes` không làm đổi dòng nào, không ảnh hưởng `git blame` |

## 1. Quy ước chung cho P2

### 1.1 Nhánh, PR, tiến độ
- Mỗi module một nhánh tạo từ `v2`: `tv1/p2-m1-doi-ten`, `tv1/p2-m3-ngoai-le`, … (tên nhánh ở mục 2.2). Mỗi module một commit, message tiếng Anh, không `Co-Authored-By`; PR vào `v2`; người kia review trong 24 giờ (đọc, chạy thử, comment rồi mới merge).
- Ngoại lệ "một commit": **P2-M1 có 3 commit**, vì commit đổi tên phải chỉ có `git mv` và sửa `.sln`/`.csproj` (`CLAUDE.md`, mục Git), và trước đó phải xóa `WinForms` để build được trên máy TV1 (mục 3.1).
- **Nhánh xếp chồng.** Module sau cần code của module trước mà PR trước chưa merge (ví dụ P2-M5 cần `Employee` của P2-M4): tạo nhánh từ nhánh trước, mở PR với base là nhánh trước để diff chỉ có module mới; khi PR trước merge và nhánh của nó bị xóa, GitHub tự đổi base sang `v2`. Ghi rõ trong mô tả PR: "phụ thuộc PR #…, merge sau".
- Trong PR của mình: đánh dấu `[x]` dòng của mình ở `docs/PROGRESS.md` (mục 3 hoặc 4), sửa trạng thái ở mục 1, thêm một dòng nhật ký. Lệch khỏi PLAN thì thêm dòng ở mục 8.
- **Báo trước khi merge P2-M1.** Đổi tên thư mục làm nhánh đang mở của TV2 phải merge lại `v2`. TV1 nhắn TV2 trước khi merge; trong lúc chờ, TV2 không tạo file mới dưới `src/HotelCRM.Business/`, `src/HotelCRM.Data/`.

### 1.2 File dùng chung, không giẫm chân nhau
Nguyên tắc: mỗi người chỉ thêm dòng trong khối của mình; muốn sửa dòng người kia viết thì comment trong PR, không sửa hộ. Ai mở PR thì tự rebase và giải xung đột trong phần của mình.

| File | Chủ file | TV1 thêm gì (module) | TV2 thêm gì | Quy ước |
|---|---|---|---|---|
| `src/HotelCRM.GUI/Program.cs` | TV2 (khung, PR #10) | P2-M3: đọc cấu hình, `BusinessSettings`, `SystemClock`, `UseExceptionHandler`. P2-M5: `UnitOfWork` theo request, `DatabaseInitializer` lúc khởi động, repository TV1. P2-M6: cookie, `AuthorizeFolder`, `UseAuthentication`/`UseAuthorization`, `AuthService` | service, repository, segment, observer của TV2 (P3) | chia khối bằng dòng chú thích `// --- [TV1] … ---`, `// --- [TV2] … ---` theo thứ tự dựng ở `07-thiet-ke-lop.md` mục 5.2; dòng middleware (`UseExceptionHandler` → `UseRouting` → `UseAuthentication` → `UseAuthorization` → `Map…`) do TV1 đặt, vì là phần nền (câu hỏi 7.3) |
| `src/HotelCRM.GUI/appsettings.json` | TV2 tạo (`Urls`, `Logging`); TV1 giữ nội dung cấu hình (PLAN 6.4) | P2-M3: khối `Database`, `Business` | khóa của phân hệ mình (số ngày "lâu chưa quay lại") trong khối riêng | không đổi `Urls` |
| `src/HotelCRM.GUI/HotelCRM.GUI.csproj` | TV2 | P2-M3: `ProjectReference` tới `BLL`. P2-M5: tới `DAL`; `Content` chép `Database/*.sql` ra thư mục chạy. P2-M7: `ApplicationIcon` (nếu chốt câu hỏi 7.11) | — | mỗi lần một `ItemGroup`, ghi chú một dòng vì sao |
| `src/HotelCRM.GUI/Navigation/MenuItem.cs`, `AppMenu.cs`, `Pages/Shared/_Layout.cshtml` | TV2 | P2-M6: tham số quyền ở `MenuItem` (mặc định: mọi vai trò), quyền cho dòng `001`, `101`–`106`; sửa vòng `foreach` của `_Layout` để lọc | quyền cho dòng `201`–`207`; thanh trên (họ tên, bộ phận, vai trò, Đăng xuất) | **cần TV2 đồng ý** (câu hỏi 7.4): lọc menu là việc TV1, file là của TV2 |
| `src/HotelCRM.GUI/Pages/frm001_main.cshtml` | TV2 tạo trang giữ chỗ | P2-M6: lời chào, ngày, vai trò; P3: khối số liệu CSKH | P3: khối số liệu khách | PLAN 3.1: frm001 chỉ ghép khối, mỗi người viết khối mình (partial riêng) |
| `Database/schema.sql`, `Database/seed.sql` | TV1 tạo khung (P2-M1) | khối `[TV1]` 7 bảng (P2-M5) | khối `[TV2]` 10 bảng | mỗi file có hai khối đánh dấu bằng chú thích; chỉ sửa khối mình. `seed.sql` chạy trong một giao dịch có `PRAGMA defer_foreign_keys = ON`, nên thứ tự hai khối không ảnh hưởng khóa ngoại nối hai phân hệ (mục 3.5) |
| `HotelCRM.sln`, `tests/HotelCRM.Tests/HotelCRM.Tests.csproj` | TV1 | P2-M1: đổi tên, xóa `WinForms` | TV2 thêm gói cho hạ tầng integration test nếu cần (chỉ `Microsoft.Data.Sqlite`) | |
| `.gitignore`, `README.md` | TV1 | P2-M5: bỏ qua `*.db`, `*.db-wal`, `*.db-shm`; bảng tài khoản mẫu | P4: phần dữ liệu mẫu, báo cáo trong README | |
| `docs/PROGRESS.md` | chung | dòng của TV1 | dòng của TV2 | như P1 |

### 1.3 Giữ `git blame`
- **Commit đổi tên chỉ có `git mv` và sửa `.sln`/`.csproj`.** Không sửa `namespace`/`using` trong commit đó. Sau đó mỗi người tự đổi `namespace HotelCRM.Business…` → `HotelCRM.BLL…` (và `Data` → `DAL`) trong file của mình, lúc nào cũng được (`namespace` không cần trùng tên assembly nên build vẫn qua).
- Không chạy định dạng hay refactor hàng loạt (`dotnet format`, đổi tên hàng loạt, sắp xếp `using`) lên file của người kia. `.editorconfig` mới (P2-M2) chỉ áp khi chính người viết sửa file của mình.
- `.gitattributes` (`* text=auto eol=lf`) không làm đổi dòng nào vì mọi file đã là LF (mục 0); không chạy `git add --renormalize` lên file của người kia.
- File v1 ai viết thì người đó xóa (PLAN 3.1 việc 2). Xóa cả project `WinForms` là việc TV1 theo PLAN 6.4; trong đó có vài dòng TV2 sửa ngày 26/11 (`MainForm`, `SurveyForm`, `Program.cs`), **TV2 đã đồng ý 29/11** (review PR #18, câu hỏi 7.14).
- Không sửa vặt để lấy dòng. Mỗi dòng mình commit phải giải thích được khi tắt AI.

### 1.4 Điều kiện xong một module (`CLAUDE.md`, PLAN 8)
- `dotnet build HotelCRM.sln`: 0 lỗi, 0 warning (`TreatWarningsAsErrors` bật ở `Directory.Build.props`).
- `dotnet test HotelCRM.sln` xanh 100%; unit test chạy không cần CSDL.
- `docs/PROGRESS.md` cập nhật trong PR của mình.
- Trang của module đã bấm thử trên trình duyệt (`dotnet run --project src/HotelCRM.GUI`, mở `http://localhost:5080`); PR ghi trang nào người review cần mở và bấm gì.
- PR đã được người kia review và merge. Dừng sau mỗi module: tóm tắt thiết kế và điểm cần nhớ khi vấn đáp, chờ duyệt rồi làm tiếp.

## 2. Bảng việc P2

### 2.1 Thứ tự đề xuất và lý do
Thứ tự gốc (yêu cầu ngày 29/11): (1) đổi tên + xóa v1 + `Database/`, `Resource/`; (2) ngoại lệ, `IClock`, cấu hình, `ErrorHandler`; (3) nền SQLite + repository mẫu; (4) `Employee` + schema/seed 7 bảng + tài khoản; (5) đăng nhập, lọc menu, frm001, trang lỗi chung; (6) `.editorconfig`, `.gitattributes`, rules; (7) publish. Thứ tự gốc vướng phụ thuộc ở 4 chỗ, nên đổi như sau:

| Việc gốc | Module | Đổi gì | Lý do |
|---|---|---|---|
| (1) | P2-M1 | `Resource/` dời sang P2-M7 | git không lưu thư mục rỗng; thứ đầu tiên thật sự đặt vào `Resource/` là icon của file chạy, gắn với publish (câu hỏi 7.11). `Database/` vẫn tạo ở P2-M1 (khung `schema.sql`, `seed.sql`) để TV2 có chỗ viết khối của mình |
| (6) | P2-M2 | **lên ngay sau P2-M1** | rules tự nạp theo đường dẫn: sau khi đổi tên, `business.md` (`src/HotelCRM.Business/**`) và `data.md` không còn khớp file nào, nên từ P2-M3 trở đi code BLL/DAL viết mà không có rules. `web.md` cần có trước khi tạo `ErrorHandler` (P2-M3) và `Pages/frm000_login` (P2-M6). Đây là PR tài liệu cần cả hai duyệt, mở sớm để TV2 có đủ 24 giờ |
| (2) + trang lỗi chung của (5) | P2-M3 | trang lỗi chung chuyển từ (5) sang đây | `ErrorHandler` chuyển ngoại lệ lạ sang trang lỗi, và `UseExceptionHandler` cũng trỏ tới trang đó: hai thứ là một khối, kiểm cùng lúc |
| (4) phần Domain | P2-M4 | tách `Employee` ra, làm **trước** SQLite | repository mẫu chính là `EmployeeRepository` (đăng nhập cần nó), nên lớp Domain `Employee` phải có trước. `Employee` không cần CSDL nên PR được ngay 1/12, để TV2 viết `Receptionist` (13 hàm quyền) trong 2/12 |
| (3) + (4) phần CSDL | P2-M5 | gộp nền SQLite với schema/seed 7 bảng TV1 và tài khoản | `DatabaseInitializer` cần `schema.sql` thật để chạy thử; tài khoản cần bảng `employees`; repository mẫu đọc `employees` JOIN `departments` |
| (5) | P2-M6 | giữ, cần P2-M3, M4, M5 | đăng nhập đọc tài khoản từ SQLite và báo lỗi qua `ErrorHandler` |
| (7) | P2-M7 | thêm `Resource/` | như trên |

Hạn "đăng nhập, `IUnitOfWork` và repository mẫu **trước 2/12**" (PLAN 3.1) từng khác với PLAN 6.7 (`UnitOfWork` + repository mẫu 4/12). Chốt mốc chặt hơn: P2-M3 … P2-M6 **mở PR muộn nhất trong ngày 2/12**; PLAN 6.7 sửa theo trong PR này (câu hỏi 7.6). Vì vậy 1/12 dồn P2-M1 … P2-M4; ngày 3/12 để trống làm đệm.

### 2.2 Bảng việc TV1
| Module | Người | Hạn mở PR | Phụ thuộc | Nhánh dự kiến | Sản phẩm | Cách kiểm tra |
|---|---|---|---|---|---|---|
| P2-M1 Đổi tên project, xóa code v1, khung `Database/` | TV1 | 1/12 (sáng) | báo TV2 trước khi merge (1.1) | `tv1/p2-m1-doi-ten` | 3 commit: xóa `WinForms`, JSON, 3 strategy, `UserSession`; `git mv` sang `HotelCRM.BLL`, `HotelCRM.DAL`; đổi `namespace` file TV1 + `tools/HashPassword.cs` + `Database/schema.sql`, `seed.sql` khung | build 0 warning **ở cả 3 commit** (`git rebase -x "dotnet build HotelCRM.sln" v2`); test xanh; `git show --stat` commit 2 chỉ có rename + `.sln`/`.csproj`; `git log --follow` một file BLL vẫn thấy lịch sử cũ |
| P2-M2 Quy ước repo: `.editorconfig`, `.gitattributes`, rules v2 | TV1 (PR cần **cả hai** duyệt) | 1/12 | P2-M1 (đường dẫn mới) | `tv1/p2-m2-quy-uoc` | `.gitattributes`; khối `Pages/` trong `.editorconfig`; `.claude/rules/` theo v2 (`winforms.md` → `web.md`, `business.md` → `bll.md`, `data.md` → `dal.md`, sửa `domain.md`, `tests.md`) | `git ls-files --eol` không đổi; mỗi rules có `paths:` khớp thư mục thật; không còn trỏ PLAN v1 |
| P2-M3 Ngoại lệ, `IClock`, cấu hình, `ErrorHandler`, trang lỗi chung | TV1 | 1/12 | P2-M1; `ToastKeys` và toast của TV2 lên `v2` (1/12, 7.5) | `tv1/p2-m3-ngoai-le` | `AuthorizationException`, `DataAccessException`; câu lỗi tiếng Việt cho `Person`, `BusinessSettings`; `IClock` + `SystemClock`; `appsettings.json` (không có file mẫu, 7.10); `ErrorHandler`; `Pages/Error` | build, test; chạy app, tạm ném ngoại lệ ở `frm001` trên máy (không commit): thấy trang lỗi, không lộ stack trace, `logs/error.log` có dòng mới; xóa khóa `Business` khỏi `appsettings.json` thì app báo lỗi ngay lúc khởi động |
| P2-M4 `Employee` + `Administrator`, `Manager`, `Agent` | TV1 | 1/12 (tối) | P2-M3 (`AuthorizationException`) | `tv1/p2-m4-nhan-vien` | `Employee`, `EmployeeRole` chuyển sang `Domain/Staff`; 13 hàm `Can…`/`EnsureCan…`; `IsActive`; `Administrator` mới; `EnsureLoginValid` tiếng Việt + tài khoản khóa | build, test (sửa 1 test có sẵn, đã duyệt 29/11, 7.1); `grep -rn "^using HotelCRM" src/HotelCRM.Domain` không còn vòng `Common` ↔ `Staff` |
| P2-M5 Nền SQLite, schema/seed 7 bảng TV1, tài khoản, repository mẫu | TV1 | 2/12 (sáng) | P2-M3, P2-M4 | `tv1/p2-m5-sqlite` | gói `Microsoft.Data.Sqlite`; `UnitOfWork`; `DatabaseInitializer`; `IEmployeeRepository` + `EmployeeRepository`; khối `[TV1]` của `schema.sql` (7 bảng), `seed.sql` (phòng ban, nhân viên 4 vai trò, 5 tiêu chí khảo sát); `UnitOfWork` theo request ở `Program.cs`; README tài khoản mẫu | xóa `hotel.db`, chạy app: tạo file mới; `sqlite3 hotel.db "PRAGMA journal_mode; PRAGMA foreign_key_check; SELECT Username, Role FROM employees;"` ra `wal`, không dòng lỗi, đủ tài khoản; chạy lần hai không tạo lại |
| P2-M6 Đăng nhập cookie (frm000), `actor`, lọc menu, frm001 | TV1 | 2/12 (chiều) | P2-M3, M4, M5; TV2 đồng ý cách sửa menu (7.4) | `tv1/p2-m6-dang-nhap` | `Pages/frm000_login`; `AuthService` v2; cookie chỉ chứa mã nhân viên; nạp `actor` mỗi request; `[Authorize]` mọi trang trừ frm000, Error; menu lọc theo `Can…()`; `frm001` lời chào | bấm thử mục 3.6; đăng nhập 3 vai trò TV1 (Admin, Quản lý, CSKH), lễ tân sau khi có `Receptionist` |
| P2-M7 Publish self-contained, máy sạch, `Resource/` | TV1 | 4/12 | P2-M6 merge; khối `[TV2]` của `schema.sql` nếu đã có | `tv1/p2-m7-publish` | `Resource/` (icon file chạy, 7.11); lệnh publish trong README; kết quả thử máy sạch ghi ở PROGRESS | mục 3.7 |

Ngày 3/12 (đệm): sửa theo review; khi PR `Receptionist` của TV2 merge thì thêm một nhánh `case EmployeeRole.Receptionist` vào `EmployeeRepository` (một commit nhỏ, nhánh `tv1/p2-m5-le-tan`); đo `git blame` thử (mục 4).

### 2.3 Việc P2 của TV2 (khung lấy từ PLAN 6.5 và `docs/PROGRESS.md` mục 4)
**[TV2] TV2 tự xác nhận, sửa hạn hoặc tách module khi review file này. TV1 không viết chi tiết thay.**

| Mã đề xuất | Việc (PLAN 6.5) | Hạn theo PLAN | Phụ thuộc vào TV1 |
|---|---|---|---|
| P2-T2a | Toast đọc `TempData` cho thông báo lưu và lỗi từ `ErrorHandler`; hằng `ToastKeys.Error`, `ToastKeys.Success` | 1/12 (TV2 xác nhận 29/11) | tên khóa `TempData` (7.5) |
| P2-T2b | `Receptionist` (13 hàm quyền theo `07` mục 2.2, cột Lễ tân); sửa `using` sau khi `Employee` chuyển sang `Domain/Staff` | P2 (đề xuất 2/12) | P2-M4 |
| P2-T2c | Đổi `namespace` file của TV2 sang `HotelCRM.BLL…`/`HotelCRM.DAL…` (`Segments`, `Observers`, `CustomerDirectory`, `StayLookup` v1) | khi tiện, sau P2-M1 | P2-M1 |
| P2-T2d | Khối `[TV2]` của `schema.sql` (10 bảng) | P2 (PLAN 6.5) | khung `Database/` (P2-M1); `DatabaseInitializer` (P2-M5) để chạy thử |
| P2-T2e | Thanh trên: họ tên, bộ phận, vai trò, nút Đăng xuất (gửi POST tới `/frm000_login?handler=Logout`) | sau 2/12 | P2-M6 (`actor` trong `_Layout`) |
| P2-T2f | Quyền xem menu cho dòng `201`–`207` | sau P2-M6 | tham số quyền ở `MenuItem` (P2-M6) |
| P2-T2g | Khai báo `ISurveyScheduler`, `ICustomerCareStats` (7.7); `FakeSurveyScheduler`, `FakeCustomerCareStats`; 10 unit test xanh (mốc P2) | 4/12 | — |
| P2-T2h | Hạ tầng integration test dùng chung: CSDL SQLite tạm từ `schema.sql` + `seed.sql`, `FixedClock` | sau `DatabaseInitializer` | P2-M5 (chữ ký `DatabaseInitializer`, 7.9) |

**TV2 xác nhận 29/11** (review PR #18): đồng ý bảng; P2-T2a lên `v2` ngày 1/12; P2-T2g thêm việc khai báo hai interface. `FakeTicketQuery` không nằm trong P2: bản v1 đã có, TV2 sửa theo `ITicketQuery` mới ngày 5/12 (P3).

### 2.4 Điểm hai người phải khớp (PLAN 6.7, chi tiết cho P2)
| Cần gì | Ai → ai | Hạn đưa lên | Nếu chưa có |
|---|---|---|---|
| `ToastKeys.Error`, `ToastKeys.Success` (khóa `TempData` của toast; chốt 29/11, 7.5) | TV2 → TV1 (`ErrorHandler` dùng) | 1/12, trước P2-M3 | P2-M3 chờ; không tự khai báo khóa |
| `Employee` 13 hàm quyền, `EmployeeRole` 4 giá trị, namespace `Domain.Staff` | TV1 → TV2 | 1/12 (P2-M4) | TV2 làm Fake, unit test trước |
| `Receptionist` | TV2 → TV1 | 2/12 | `EmployeeRepository` dựng 3 vai trò; lễ tân chưa đăng nhập được; mốc "4 vai trò" dời tới khi có, muộn nhất 4/12 |
| Đăng nhập cookie, `ErrorHandler`, cách lấy `actor` trong trang và `_Layout` | TV1 → TV2 | 2/12 (P2-M3, P2-M6) | TV2 làm Domain, service + Fake, phần dùng chung trước |
| `UnitOfWork` + repository mẫu + `schema.sql` chạy được | TV1 → TV2 | 2/12 (P2-M5) | TV2 làm Domain + unit test trước |
| `DatabaseInitializer` (tạo CSDL từ các file `.sql`) | TV1 → TV2 (hạ tầng integration test) | 2/12 (P2-M5) | TV2 viết unit test dùng Fake trước |
| Tài khoản 4 vai trò trong seed (mật khẩu ghi ở README) | TV1 → cả hai | 2/12 (P2-M5) | — |
| Tham số quyền của `MenuItem` | TV1 → TV2 | 2/12 (P2-M6) | mục menu của TV2 hiện cho mọi vai trò (mặc định) |
| Khối `[TV2]` của `schema.sql` | TV2 → cả hai | 4/12 | bản publish 4/12 chỉ có bảng TV1; thử lại ở P4 |
| `ISurveyScheduler`, `ICustomerCareStats` (file `.cs` theo biên bản M6, chưa lớp nào cài) | TV2 → TV1 | trước 4/12 (7.7) | TV1 chưa cần ở P2 (cài ở P3) |
| File `.cs` của interface ranh giới đã có lớp cài v1 | cả hai | đầu P3, 5/12 (7.7) | dùng interface v1 + Fake |

### 2.5 Lịch theo ngày (TV1)
| Ngày | Việc |
|---|---|
| 30/11 | nộp slide P1; review PR của TV2 |
| 1/12 | P2-M1 (sáng, nhắn TV2 trước khi merge) → P2-M2 (PR tài liệu) → P2-M3 → P2-M4 (PR tối); gửi câu hỏi `.cshtml` cho thầy (mục 4.2) |
| 2/12 | P2-M5 (sáng) → P2-M6 (chiều); hai PR lên trong ngày |
| 3/12 | đệm: sửa theo review, ghép `Receptionist`, đo `git blame` thử |
| 4/12 | P2-M7 publish + máy sạch; đo `git blame` mốc 4/12; cập nhật PROGRESS |

## 3. Chi tiết từng module TV1

### 3.1 P2-M1 — Đổi tên project, xóa code v1, khung `Database/` (1/12)
**Commit 1 — `Remove the v1 WinForms app, JSON storage and old assignment strategies`**
- Xóa `src/HotelCRM.WinForms/` (cả `ErrorHandler.cs`, `UiNotificationObserver.cs`, `Data/*.json`) và dòng của nó trong `HotelCRM.sln`.
- Xóa ở `src/HotelCRM.Data/`: `JsonRepository.cs`, `IMapper.cs`, `Mappers/`, `Records/`, `AppConfig.cs` (Singleton cấu hình). Giữ `InMemoryRepository.cs` (test TV1 còn dùng tới P3).
- Xóa ở `src/HotelCRM.Business/`: `Assignment/DepartmentMatchStrategy.cs`, `LeastLoadedStrategy.cs`, `RoundRobinStrategy.cs`, `Security/UserSession.cs`. Giữ `IAssignmentStrategy`, `AgentWorkload` (`TicketService` v1 và `TicketServiceTests` còn dùng; bỏ khi viết lại `TicketService` ở P3, phân công theo Q2 ở `07` mục 3).
- Sửa `AuthService`: bỏ `UserSession.Start/End` và hàm `Logout` (đăng xuất là xóa cookie ở P2-M6); `Login` vẫn trả `Employee`.
- Commit này build được trên Linux (không còn project `net10.0-windows`).

**Commit 2 — `Rename HotelCRM.Business to HotelCRM.BLL and HotelCRM.Data to HotelCRM.DAL`** (chỉ `git mv` + `.sln`/`.csproj`)
```bash
git mv src/HotelCRM.Business src/HotelCRM.BLL
git mv src/HotelCRM.BLL/HotelCRM.Business.csproj src/HotelCRM.BLL/HotelCRM.BLL.csproj
git mv src/HotelCRM.Data src/HotelCRM.DAL
git mv src/HotelCRM.DAL/HotelCRM.Data.csproj src/HotelCRM.DAL/HotelCRM.DAL.csproj
```
- `HotelCRM.sln`: tên và đường dẫn hai project (giữ GUID).
- `HotelCRM.Domain.csproj`: `InternalsVisibleTo Include="HotelCRM.DAL"` (tên assembly đổi; thiếu dòng này thì DAL không gọi được `Restore(...)` nội bộ).
- `HotelCRM.Tests.csproj`: hai `ProjectReference`.
- Không đụng `namespace`, `using`, `tools/`.

**Commit 3 — `Move TV1 code to the BLL and DAL namespaces and add the Database folder`**
- Đổi `namespace`/`using` trong file của TV1: `Factories/**`, `Services/**` (trừ phần TV2 nếu có), `Queries/TicketQuery.cs`, `Security/PasswordHasher.cs`, `Assignment/IAssignmentStrategy.cs`, `AgentWorkload.cs`, `InMemoryRepository.cs`. Không đụng `Segments/`, `Observers/`, `Queries/CustomerDirectory.cs`, `StayLookup.cs` (TV2, P2-T2c).
- Dòng `using` trong test của TV1 đổi theo, không đổi nội dung kiểm (đã duyệt 29/11, câu hỏi 7.1).
- `tools/HashPassword.cs`: `#:project ../src/HotelCRM.BLL/HotelCRM.BLL.csproj`, `using HotelCRM.BLL.Security`; sửa câu "paste into employees.json" thành `Database/seed.sql`.
- `Database/schema.sql`, `Database/seed.sql`: chú thích đầu file (SQLite, ai viết khối nào, chạy bởi `DatabaseInitializer`), hai khối đánh dấu `-- ===== [TV1] … =====` và `-- ===== [TV2] … =====`, chưa có câu lệnh.

**Test thuộc P2:** không thêm test; test có sẵn phải xanh sau mỗi commit.
**Bấm thử:** `dotnet run --project src/HotelCRM.GUI`, mở `http://localhost:5080`: khung web của TV2 vẫn chạy như trước.

**Câu hỏi vấn đáp có thể gặp**
- Vì sao commit đổi tên không sửa `namespace` luôn? (`git blame` tính theo dòng; sửa dòng `namespace` của file TV2 thì dòng đó thành của TV1. Tách commit cũng giúp git nhận ra đây là rename, `git log --follow` vẫn thấy lịch sử.)
- Vì sao xóa `WinForms` trước khi đổi tên? (`net10.0-windows` không build trên Linux; mỗi commit phải build được để `git bisect` và review từng commit.)
- `namespace` khác tên assembly có sao không? (Không: `namespace` chỉ là tên trong code; `InternalsVisibleTo` mới dùng tên assembly.)

### 3.2 P2-M2 — `.editorconfig`, `.gitattributes`, rules v2 (1/12; PR cần cả hai duyệt)
- `.gitattributes`: `* text=auto eol=lf`; khai `binary` cho `*.png`, `*.ico`, `*.woff2`, `*.jar`, `*.xlsx` để git không đoán sai.
- `.editorconfig`: thêm khối `[src/HotelCRM.GUI/Pages/**.cs]` tắt quy tắc tên kiểu PascalCase (lớp `frm000_loginModel` theo khung tên của HuongdanXDHTTTQL, PLAN 3.1 việc 12); thêm `[*.cshtml]`, `[*.{js,css}]` (thụt 4, LF) nếu TV2 đồng ý, vì đây là file của TV2.
- `.claude/rules/`:
  - `winforms.md` → `web.md` (`paths: src/HotelCRM.GUI/**`): PageModel không có SQL/quy tắc; `ErrorHandler.Run` bọc mọi handler; InputModel; antiforgery; không `Html.Raw` với dữ liệu nhập; `[Authorize]` là lớp thứ hai; tên trang theo PLAN 5.1; giao diện theo PLAN 5.1 (chỉ giao diện sáng, ≥1280px, modal "Thực hiện"/"Hủy bỏ", bảng dùng chung).
  - `business.md` → `bll.md` (`src/HotelCRM.BLL/**`), `data.md` → `dal.md` (`src/HotelCRM.DAL/**`): theo `CLAUDE.md` mục Kiến trúc (SQL có tham số, `UnitOfWork`, `DataAccessException`, không N+1, không nạp hết vào bộ nhớ).
  - `domain.md`, `tests.md`: bỏ chỗ trỏ PLAN v1, JSON; thêm `IClock`, `FixedClock`, CSDL tạm.
  - Dùng `git mv` cho các file đổi tên.
- Không đổi khung đã chốt; chỗ rules nói khác `CLAUDE.md` thì theo `CLAUDE.md`.

**Kiểm tra:** `git ls-files --eol` trước và sau giống nhau; mỗi `paths:` khớp ít nhất một file thật.
**Câu hỏi vấn đáp:** vì sao dùng `.gitattributes` (máy Windows của TV2 và máy Linux của TV1 không làm đổi cả file vì CRLF/LF, giữ `git blame`).

### 3.3 P2-M3 — Ngoại lệ, `IClock`, cấu hình, `ErrorHandler`, trang lỗi chung (1/12)
**File (theo cấu trúc đích ở `CLAUDE.md`)**
| File | Việc |
|---|---|
| `src/HotelCRM.Domain/Common/AuthorizationException.cs` | mới, kế thừa `DomainException` |
| `src/HotelCRM.Domain/Common/DataAccessException.cs` | mới, kế thừa thẳng `Exception` (`07` mục 2.1: người dùng không tự sửa được) |
| `src/HotelCRM.Domain/Common/Person.cs`, `BusinessSettings.cs` | câu lỗi tiếng Việt theo `04-quy-tac.md` mục 2 |
| `src/HotelCRM.Domain/Interfaces/IClock.cs` | mới, đúng chữ ký `07` mục 6.1.5 |
| `src/HotelCRM.GUI/SystemClock.cs` | mới (`07` mục 6.1.6: chỉ GUI biết đồng hồ thật) |
| `src/HotelCRM.GUI/ErrorHandler.cs` | mới |
| `src/HotelCRM.GUI/Pages/Error.cshtml` (+ `.cs`) | mới: "Đã xảy ra lỗi", câu chung ở `09` mục 2.3, nút "Về trang chủ" |
| `src/HotelCRM.GUI/appsettings.json` | thêm `Database:Path` (`hotel.db`, tính từ thư mục chạy), `Business:MaxActiveTickets` (5), `Business:ReopenDays` (7) |
| `src/HotelCRM.GUI/Program.cs` | đọc cấu hình một lần → `BusinessSettings`; `AddSingleton<IClock>(new SystemClock())`; `UseExceptionHandler("/Error")` cho mọi môi trường |
| `src/HotelCRM.GUI/HotelCRM.GUI.csproj` | `ProjectReference` tới `HotelCRM.BLL` |

**Chữ ký public chính**
```csharp
namespace HotelCRM.Domain.Common;
public sealed class AuthorizationException : DomainException { public AuthorizationException(string message); }
public sealed class DataAccessException : Exception { public DataAccessException(string message, Exception innerException); }

namespace HotelCRM.Domain.Interfaces;
public interface IClock { DateTime Now { get; } }

namespace HotelCRM.GUI;
public sealed class SystemClock : IClock { public DateTime Now => DateTime.Now; }

public static class ErrorHandler
{
    // Mọi handler (OnGet…, OnPost…) trả IActionResult và gọi hàm này; không còn bản `void`.
    public static IActionResult Run(PageModel page, Func<IActionResult> handler,
        Func<IActionResult>? onRefused = null);   // null = page.Page()
    public static void Log(Exception exception);  // ghi logs/error.log; trang Error dùng
}
```
- Khóa toast dùng `ToastKeys.Error` của TV2 (GUI, TV2 đưa lên `v2` ngày 1/12 cùng toast, trước P2-M3; câu hỏi 7.5). `ErrorHandler` không khai báo khóa riêng.
- **Bị từ chối** (`DomainException` và 3 loại con; `DataAccessException`): đặt câu lỗi vào `TempData[ToastKeys.Error]` rồi trả `onRefused()`. Sau `OnPost…` thì `OnGet` không chạy, nên trả thẳng `page.Page()` sẽ dựng trang thiếu dữ liệu (danh sách rỗng, view lỗi null); vì vậy trang tự nói phải làm gì:
  - `OnPost…`: `onRefused` nạp lại dữ liệu trang cần rồi `Page()` (giữ ô đã nhập), ví dụ `() => { LoadTickets(); return Page(); }`. Trang không có dữ liệu nạp (frm000) để mặc định.
  - `OnGet…`: **luôn truyền** `onRefused` chuyển hướng về trang cha (danh sách, hoặc `frm001_main`), ví dụ `() => RedirectToPage("/frm103_nv_ticket_search")`. Lý do: `OnGet` bị từ chối ("Không tìm thấy …", thiếu quyền) nghĩa là chính dữ liệu của trang không có. `TempData` còn sau một lần chuyển hướng nên toast vẫn hiện ở trang cha.
- Lỗi cạnh ô do trang kiểm bằng InputModel; ở P2, `ValidationException` từ Domain hiện bằng toast (ghép vào ô cụ thể làm khi trang đầu tiên cần, P3).
- `DataAccessException`: câu chung ở `04-quy-tac.md` mục 2.1 (không hiện thông điệp gốc) + `Log`.
- Ngoại lệ khác (lỗi lập trình): `Run` không bắt; `UseExceptionHandler("/Error")` đưa sang trang lỗi chung, trang này gọi `Log` và trả mã 500 (không chuyển hướng 302), nên log chỉ ghi một lần. Không `catch {}` rỗng; không đưa `exception.ToString()` lên trang.
- `logs/error.log` nằm ở thư mục chạy (`AppContext.BaseDirectory`), ghi thời điểm, đường dẫn, loại, thông điệp, stack trace; không thêm gói log (chỉ `File.AppendAllText` trong `lock`).

**Test thuộc P2:** không có ca TC1 (`ErrorHandler` ở GUI, project test không tham chiếu GUI). Test có sẵn phải xanh.
**Bấm thử:** mục "Cách kiểm tra" ở 2.2. Toast hiện được khi P2-T2a của TV2 merge.

**Câu hỏi vấn đáp có thể gặp**
- Vì sao `DataAccessException` ở Domain mà không ở DAL? (GUI chỉ được tham chiếu DAL ở `Program.cs`; `ErrorHandler` phải nhận ra lỗi này, nên lớp nằm ở project mọi tầng đều thấy.)
- Vì sao `DataAccessException` không kế thừa `DomainException`? (Lỗi CSDL người dùng không tự sửa được; hiện câu chung, không hiện thông điệp gốc.)
- Bỏ Singleton `AppConfig` thì cấu hình đến service bằng cách nào? (Đọc một lần ở `Program.cs`, truyền `BusinessSettings` qua constructor; test tự tạo `BusinessSettings` với số mình muốn.)
- Sai cấu hình (thiếu khóa) thì sao? (`GetValue<int>` trả 0, `BusinessSettings` ném ngay lúc khởi động, không chạy với giá trị sai.)
- Vì sao `IClock`? (BVA thời gian như mở lại đúng 10:00 / 10:01 chỉ kiểm được khi "bây giờ" cố định, `FixedClock`.)

### 3.4 P2-M4 — `Employee` + `Administrator`, `Manager`, `Agent` (1/12)
**File**
- `git mv src/HotelCRM.Domain/Common/Employee.cs src/HotelCRM.Domain/Staff/Employee.cs`, tương tự `EmployeeRole.cs`; `namespace HotelCRM.Domain.Staff` (đã chốt ở `07` mục 2.4; hết vòng `Common` ↔ `Staff`).
- `src/HotelCRM.Domain/Staff/Administrator.cs` mới; sửa `Manager.cs`, `Agent.cs`, `Department.cs`.
- Bỏ `Department.Agents`, `AddAgent` (giữ hết trong bộ nhớ là cách v1; `07` mục 2.4) nếu không còn code nào dùng sau P2-M1; còn `TicketService` v1 dùng thì để tới P3 và ghi lại.

**Chữ ký public chính** (bảng quyền ở `07` mục 2.2, câu lỗi ở `04-quy-tac.md` mục 1.2)
```csharp
namespace HotelCRM.Domain.Staff;
public enum EmployeeRole { Administrator, Manager, Receptionist, Agent }

public abstract class Employee : Person
{
    protected Employee(int id, string fullName, string phone, string email, string username,
        string passwordHash, string salt, Department department, bool isActive = true);
    public string Username { get; }
    public string PasswordHash { get; }
    public string Salt { get; }
    public Department Department { get; }
    public bool IsActive { get; }
    public abstract EmployeeRole Role { get; }

    public abstract bool CanManageStaff();      // … 13 hàm, đúng tên ở 07 mục 2.2
    public abstract bool CanWorkOn(int? assignedAgentId);
    public void EnsureCanManageStaff();         // … 13 hàm, không ảo; sai thì AuthorizationException
    public void EnsureCanWorkOn(int? assignedAgentId);

    public static Employee EnsureLoginValid(Employee? account, bool passwordMatches);
}
public sealed class Administrator : Employee { /* 13 hàm đều true */ }
```
- `isActive` là tham số cuối, mặc định `true` (nhân viên mới tạo luôn đang hoạt động), nên `TicketTestData` không phải sửa.
- `EnsureLoginValid`: sai tên hoặc sai mật khẩu → `BusinessRuleException` "Tên đăng nhập hoặc mật khẩu không đúng."; đúng mật khẩu nhưng `IsActive = false` → "Tài khoản đã bị khóa. Liên hệ quản trị hệ thống." (`09` mục 2.1). Xét khóa **sau** khi mật khẩu đúng, để người không biết mật khẩu không dò được tài khoản nào bị khóa.
- Câu lỗi của `Employee` tiếng Việt.

**Test thuộc P2:** chưa có ca TC1 hoàn chỉnh; P2-M4 là nền cho TC1-14 (RBAC, P4) và TC1-05 (a) (`Agent.CanTake`, đã có). `TicketServiceTests.Close_ByAgent_ThrowsBusinessRule` sẽ đỏ vì quyền nay ném `AuthorizationException`: đổi kỳ vọng sang `AuthorizationException` và đổi tên thành `Close_ByAgent_ThrowsAuthorization` trong cùng commit P2-M4 (đã duyệt 29/11, câu hỏi 7.1; `10-kiem-thu.md` mục 2.3 đã ghi).
**Bấm thử:** không có trang.

**Câu hỏi vấn đáp có thể gặp**
- Vì sao `Can…()` trừu tượng ở lớp cha, còn `EnsureCan…()` viết một lần? (Đa hình thay `if (role == …)`; thêm quyền mới thì trình biên dịch bắt cả 4 lớp con trả lời, kể cả `Receptionist` của TV2.)
- LSP: `Receptionist` đi qua `TicketService` dưới kiểu `Employee` mà không cần `is`/`as`.
- Vì sao Admin có mọi quyền mà không dùng cờ `IsAdmin`? (Admin là một lớp con trả `true` cho mọi hàm; không có nhánh đặc biệt trong service.)
- Vì sao sai tên và sai mật khẩu chung một câu?

### 3.5 P2-M5 — Nền SQLite, schema/seed 7 bảng TV1, tài khoản, repository mẫu (2/12)
**File**
| File | Việc |
|---|---|
| `src/HotelCRM.DAL/HotelCRM.DAL.csproj` | `PackageReference Microsoft.Data.Sqlite` (bản 10.0.x khớp .NET 10; gói đã được phép ở `CLAUDE.md`) |
| `src/HotelCRM.Domain/Interfaces/IUnitOfWork.cs` | mới, đúng chữ ký `07` mục 6.1.5 |
| `src/HotelCRM.DAL/Sqlite/UnitOfWork.cs` | mới |
| `src/HotelCRM.DAL/Sqlite/DatabaseInitializer.cs` | mới |
| `src/HotelCRM.Domain/Staff/IEmployeeRepository.cs` | mới (mỗi aggregate một interface, trong thư mục Domain của người giữ bảng; `07` mục 2.4) |
| `src/HotelCRM.DAL/Repositories/EmployeeRepository.cs` | mới: **repository mẫu cho TV2** |
| `Database/schema.sql` khối `[TV1]` | 7 bảng `departments`, `employees`, `tickets`, `ticket_logs`, `survey_criteria`, `surveys`, `survey_answers` đúng `06-erd.md` mục 2 (cột, kiểu, CHECK, ON DELETE, index cột khóa ngoại) |
| `Database/seed.sql` khối `[TV1]` | 3 phòng ban (`GUEST`, `HOUSE`, `ENG`); nhân viên: 1 Admin, 1 Quản lý, 1 Lễ tân, 2 CSKH (An, Bình, dùng ở TC1-14); 5 tiêu chí khảo sát. Phiếu, nhật ký, khảo sát mẫu làm ở P3 |
| `src/HotelCRM.GUI/Program.cs` | `DatabaseInitializer.CreateIfMissing(...)` lúc khởi động; `UnitOfWork` và repository theo request |
| `src/HotelCRM.GUI/HotelCRM.GUI.csproj` | `ProjectReference` tới DAL; `Content` chép `Database/*.sql` vào thư mục chạy |
| `.gitignore`, `README.md` | bỏ qua `*.db*`; bảng tài khoản mẫu (mật khẩu sinh bằng `tools/HashPassword.cs`) |

**Chữ ký public chính**
```csharp
namespace HotelCRM.DAL.Sqlite;
public sealed class UnitOfWork : IUnitOfWork, IDisposable
{
    public UnitOfWork(string connectionString);
    public void Execute(Action work);           // lời gọi lồng nhau tham gia giao dịch ngoài; chỉ lớp ngoài cùng commit/rollback
    public T Execute<T>(Func<T> work);
    internal SqliteCommand CreateCommand(string sql);  // repository trong DAL dùng; tự gắn giao dịch đang mở
    public void Dispose();                       // hết request: đóng kết nối, giao dịch chưa commit thì rollback
}

public static class DatabaseInitializer
{
    public static void CreateIfMissing(string databasePath, params string[] scriptPaths);  // app: chỉ tạo khi chưa có file
    public static void Create(string databasePath, params string[] scriptPaths);           // test của TV2: CSDL tạm (7.9)
}

namespace HotelCRM.Domain.Staff;
public interface IEmployeeRepository
{
    Employee? FindById(int id);
    Employee? FindByUsername(string username);   // không phân biệt hoa thường
}
```
- **Mỗi kết nối:** mở xong chạy `PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;`. `journal_mode = WAL` đặt một lần lúc tạo CSDL (lưu trong file).
- **Lỗi SQLite:** `UnitOfWork` và hàm chạy lệnh bắt `SqliteException`, ném `DataAccessException` kèm ngoại lệ gốc. Không bắt rồi nuốt.
- **Tạo CSDL:** chạy các script theo thứ tự trong **một giao dịch** có `PRAGMA defer_foreign_keys = ON` (khóa ngoại kiểm lúc commit, nên khối TV1, TV2 viết theo thứ tự nào cũng được); lỗi giữa chừng thì xóa file dở và ném `DataAccessException`.
  - Kết nối khởi tạo mở với `Pooling=False`: `Microsoft.Data.Sqlite` mặc định giữ kết nối trong pool, nên trên Windows file `.db` còn bị khóa sau khi đóng và không xóa được file dở. Hạ tầng test của TV2 gọi `SqliteConnection.ClearAllPools()` trước khi xóa CSDL tạm (kết nối của `UnitOfWork` vẫn dùng pool).
  - File đã có: `CreateIfMissing` không làm gì (giữ dữ liệu người dùng). `Create` xóa file cũ cùng `-wal`, `-shm` rồi tạo mới; chỉ test gọi, với đường dẫn tạm.
- **`EmployeeRepository`** (mẫu cho TV2 làm theo ở P3): một câu `SELECT … FROM employees e JOIN departments d …` có tham số `$username`; đọc `SqliteDataReader` theo tên cột; dựng đúng lớp con bằng `switch` trên `EmployeeRole`. Tên cột `PascalCase` trùng thuộc tính (`07` mục 5.3).
- **`Program.cs` theo request** (`07` mục 5.2): mọi `new` viết tay, container chỉ giữ đối tượng theo request:
  ```csharp
  builder.Services.AddScoped(_ => new UnitOfWork(connectionString));
  builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
  builder.Services.AddScoped<IEmployeeRepository>(sp => new EmployeeRepository(sp.GetRequiredService<UnitOfWork>()));
  ```
- Lệnh ghi (`INSERT … RETURNING Id`, `UPDATE`) chưa có ở P2 vì chưa có chức năng nào ghi bảng TV1; mẫu ghi có ở đầu P3 cùng frm101, đưa lên sớm trong ngày 5/12 (câu hỏi 7.8, TV2 đồng ý).

**Test thuộc P2:** không có ca TC1 hoàn chỉnh; P2-M5 là nền cho TC1-11, TC1-12 (L2, rollback), TC1-13, TC1-14 (P3–P4), chạy trên hạ tầng integration của TV2 (P2-T2h). Thêm 2 test integration nhỏ cho `UnitOfWork` (lời gọi lồng nhau tham gia giao dịch ngoài; ngoại lệ thì rollback cả hai lớp), viết sau khi hạ tầng integration của TV2 merge, không tính vào 14 ca TC1 (đã duyệt 29/11, câu hỏi 7.13).
**Bấm thử:** xem "Cách kiểm tra" ở 2.2; thêm: mở hai tab cùng lúc tải trang không lỗi "database is locked".

**Câu hỏi vấn đáp có thể gặp**
- Vì sao mỗi request một `UnitOfWork`, không dùng chung? (`UnitOfWork` giữ giao dịch đang mở; hai request dùng chung thì lẫn giao dịch của nhau.)
- Lời gọi lồng nhau tham gia giao dịch ngoài nghĩa là gì; L2 rollback cả việc đóng phiếu ra sao (`08-hanh-vi.md` mục 1)?
- Vì sao WAL và `busy_timeout`? (Nhiều request cùng lúc: WAL cho đọc trong lúc ghi; `busy_timeout` cho ghi chờ thay vì lỗi ngay.)
- Vì sao `PRAGMA foreign_keys` phải bật mỗi kết nối? (SQLite mặc định tắt, và thiết lập này không lưu trong file.)
- Ở đây có `switch` theo vai trò, sao phiếu yêu cầu lại cấm `switch`? (4 vai trò cố định bởi CHECK của cột `Role` và ma trận quyền; thêm vai trò là đổi thiết kế, không phải điểm mở rộng. Loại phiếu là điểm mở rộng của Live OCP nên dùng bảng đăng ký.)
- Vì sao `defer_foreign_keys` khi nạp seed?
- SQL injection: mọi giá trị qua tham số `$…`.

### 3.6 P2-M6 — Đăng nhập cookie (frm000), `actor`, lọc menu, frm001 (2/12)
**File**
| File | Việc |
|---|---|
| `src/HotelCRM.BLL/Services/AuthService.cs` | viết lại: dùng `IEmployeeRepository`, `PasswordHasher`, `Employee.EnsureLoginValid` |
| `src/HotelCRM.GUI/Pages/frm000_login.cshtml` (+ `.cs`, `.cshtml.css`) | trang đăng nhập theo `09` mục 2.1; `Layout = null`; CSS riêng của trang (CSS isolation) để không sửa `site.css` của TV2 |
| `src/HotelCRM.GUI/ActorExtensions.cs` | lấy `actor` của request |
| `src/HotelCRM.GUI/Program.cs` | cookie, quy ước `[Authorize]`, `AuthService` theo request |
| `src/HotelCRM.GUI/Navigation/MenuItem.cs`, `AppMenu.cs`, `Pages/Shared/_Layout.cshtml` | lọc menu (cần TV2 đồng ý, 7.4) |
| `src/HotelCRM.GUI/Pages/frm001_main.cshtml` (+ `.cs`) | lời chào theo giờ của `IClock` ("Chào buổi sáng/chiều/tối, {họ tên}"), ngày `dd/MM/yyyy`, vai trò. Khối số liệu CSKH làm ở P3 |

**Chữ ký public chính**
```csharp
namespace HotelCRM.BLL.Services;
public sealed class AuthService
{
    public AuthService(IEmployeeRepository employees);
    public Employee Login(string username, string password);   // BusinessRuleException theo 09 mục 2.1
}

namespace HotelCRM.GUI;
public static class ActorExtensions
{
    public static Employee GetActor(this HttpContext context);    // trang có [Authorize]
    public static Employee? FindActor(this HttpContext context);  // _Layout, trang Error
}

namespace HotelCRM.GUI.Navigation;
public sealed record MenuItem(string Path, string Title, string Group, string Icon,
    Func<Employee, bool>? VisibleTo = null)                     // null = mọi vai trò
{
    public bool IsVisibleTo(Employee actor);
}
```
- **Cookie** chỉ chứa mã nhân viên (claim `NameIdentifier`); `HttpOnly`, `SameSite=Strict`, hết hạn trượt 8 giờ; `LoginPath = "/frm000_login"`. Chạy HTTP tại localhost nên không bật `Secure`.
- **Nạp `actor` mỗi request:** sự kiện `OnValidatePrincipal` của cookie đọc mã, gọi `IEmployeeRepository.FindById`; không còn hoặc `IsActive = false` thì từ chối cookie (đăng nhập lại; `04-quy-tac.md` mục 1.3); có thì để `Employee` trong `HttpContext.Items`. Không biến tĩnh kiểu `UserSession`.
- **`[Authorize]`:** `AuthorizeFolder("/")`, `AllowAnonymousToPage("/frm000_login")`, `AllowAnonymousToPage("/Error")`. Đây là lớp chặn thứ hai; service vẫn gọi `actor.EnsureCan…()`.
- **Handler** (`09` mục 2.1), mọi handler bọc `ErrorHandler.Run`: `OnGet` (đã đăng nhập thì sang frm001), `OnPostLogin` (`ReturnUrl` chỉ nhận đường dẫn trong ứng dụng, `Url.IsLocalUrl`), `OnPostLogout` (POST có antiforgery, xóa cookie).
- **Lọc menu:** quyền xem theo `09` mục 3.2: `101` → `CanViewStaff()`, `106` → `CanViewReports()`, còn lại mọi vai trò. Lọc danh sách **trước** vòng `foreach` (rồi mới nhóm), để nhóm không còn mục nào thì không vẽ tiêu đề nhóm rỗng.
- `_Layout` phải chạy được khi `FindActor` trả `null` (trang Error, cookie hết hạn giữa chừng): không vẽ mục menu nào và không vẽ phần người dùng ở thanh trên, không ném lỗi.
- Đổi mật khẩu (F1.1.2) **dời sang P3**: modal dùng khung modal chung của TV2 (xong 7/12) và cần lệnh ghi `employees` (câu hỏi 7.12).

**Test thuộc P2:** không có ca TC1 (TC1-14 RBAC ở P4 kiểm quyền ở service, không ở trang).
**Trang cần bấm thử** (ghi vào mô tả PR để TV2 bấm lại)
1. Mở `/frm103_nv_ticket_search` khi chưa đăng nhập → về `/frm000_login?ReturnUrl=…`.
2. Bỏ trống hai ô → lỗi cạnh ô "Nhập tên đăng nhập.", "Nhập mật khẩu.".
3. Sai mật khẩu; tên không có → cùng một câu "Tên đăng nhập hoặc mật khẩu không đúng.".
4. Đăng nhập Admin, Quản lý, CSKH (lễ tân khi có `Receptionist`) → frm001 có lời chào đúng tên; CSKH không thấy `101`, `106` trên menu; Admin, Quản lý thấy đủ. (Gõ thẳng đường dẫn trang bị ẩn vẫn tới được handler; chặn thật là `EnsureCan…()` trong service, kiểm ở P3 khi có trang.)
5. Đăng nhập thành công với `ReturnUrl` ở bước 1 → quay lại đúng trang; `ReturnUrl=https://example.com` → về frm001.
6. Khóa tài khoản trong CSDL (`UPDATE employees SET IsActive = 0 …`) khi đang đăng nhập → tải lại trang thì phải đăng nhập lại; đăng nhập lại báo "Tài khoản đã bị khóa…".
7. Đăng xuất (sau khi TV2 có nút ở thanh trên) → về frm000; nút Back không vào lại được.
8. Xem mã nguồn trang: cookie không chứa tên, vai trò; form có `__RequestVerificationToken`.

**Câu hỏi vấn đáp có thể gặp**
- Vì sao cookie chỉ chứa mã nhân viên, nạp lại `Employee` mỗi request? (Vai trò, khóa tài khoản đổi là có hiệu lực ngay; cookie không mang quyền.)
- Ẩn menu rồi sao vẫn phải kiểm quyền ở service? (Gõ thẳng đường dẫn hoặc gửi POST tay vẫn tới được handler.)
- Antiforgery chặn gì; vì sao Đăng xuất phải là POST?
- Open redirect: vì sao kiểm `ReturnUrl`?
- Đặt breakpoint ở `OnPostLogin` rồi đọc Call Stack tới `AuthService.Login` → `EmployeeRepository.FindByUsername`.

### 3.7 P2-M7 — Publish self-contained, máy sạch, `Resource/` (4/12)
**Việc**
- `Resource/`: icon file chạy (`ApplicationIcon` trong `HotelCRM.GUI.csproj`) và logo nguồn (câu hỏi 7.11).
- Lệnh (đã ghi ở `CLAUDE.md`):
  ```bash
  dotnet publish src/HotelCRM.GUI -c Release -r win-x64 --self-contained
  ```
  ```bash
  dotnet publish src/HotelCRM.GUI -c Release -r linux-x64 --self-contained
  ```
- README: mục chạy bản publish (chép thư mục, chạy file thực thi, mở `http://localhost:5080`, tài khoản mẫu).

**Cách kiểm tra (bản rút gọn của PLAN 8, phần P4)**
1. Chép thư mục publish sang chỗ khác không có `src/`, trên máy không cài .NET: TV1 thử `linux-x64` trong container sạch; TV2 thử `win-x64` trong Windows Sandbox, không bật được thì mượn máy (câu hỏi 7.12).
2. Không có `hotel.db` → chạy file thực thi → file `hotel.db` được tạo cạnh file chạy, có `wwwroot`, `Database/*.sql`.
3. Mở trình duyệt, đăng nhập đủ vai trò đang có; font và icon hiện đúng khi máy không có mạng.
4. Chạy từ thư mục khác (`cd /tmp && /duong/dan/HotelCRM.GUI`) vẫn tìm thấy `wwwroot`, `Database/` (ContentRoot = `AppContext.BaseDirectory`, PLAN 3.1 việc 8).
5. Ghi kết quả (máy, hệ điều hành, thời gian từ chép tới đăng nhập được) vào PROGRESS.

**Câu hỏi vấn đáp:** self-contained là gì; vì sao không cần cài .NET; thư viện SQLite gốc (`e_sqlite3`) nằm ở đâu trong bản publish; vì sao chỉ nghe localhost và chạy HTTP.

## 4. Mốc đo `git blame` 4/12 và câu hỏi gửi thầy về `.cshtml`

### 4.1 Đo `git blame` ngày 4/12
Phạm vi (PLAN 3.1): `.cs`, `.cshtml`, `.js`, `.css`; bỏ `wwwroot/lib`, `*.Designer.cs` và tài liệu. Đo trên `origin/v2` (PR chưa merge không tính, nên merge xong trước tối 4/12). Hai người dùng cùng một lệnh (TV2 xác nhận khi review):
```bash
git fetch origin && rev=$(git rev-list -1 --first-parent --before="2026-12-04 23:59" origin/v2) && git ls-tree -r --name-only "$rev" -- src tests | grep -E '\.(cs|cshtml|js|css)$' | grep -v '/wwwroot/lib/' | grep -v '\.Designer\.cs$' | while read -r f; do git blame -w --line-porcelain "$rev" -- "$f"; done | sed -n 's/^author //p' | sort | uniq -c
```
- `--first-parent` để lấy đúng đầu `v2` lúc đó: thiếu nó, `rev-list` chọn commit mới nhất theo ngày kể cả commit trên nhánh lúc đó chưa merge (ví dụ `--before="2026-11-29 12:00"` ra `dc5a174` của M7, 16:02 mới vào `v2`, thay vì `c434f86`; TV2 phát hiện khi review PR #18).
- `Kessential` = TV1, `munn8726` = TV2. Ghi kết quả (số dòng, %) vào nhật ký PROGRESS.
- Dự kiến: P2-M1 xóa phần lớn code v1 (hầu hết do TV1 viết), nên tỷ lệ của TV1 giảm ngay sau P2-M1. Đo thử trước và sau P2-M1 (3/12) để biết. PLAN 3.1: 4/12 lệch về TV1 khoảng 60/40 là bình thường; ngưỡng hành động là 6/12 (TV2 dưới 43%).

### 4.2 Hỏi thầy: có tính `.cshtml` vào `git blame` không (`docs/PROGRESS.md` mục 7)
- **Ai, khi nào:** TV1 hỏi, gửi ngày 1/12, để có câu trả lời trước lần đo 4/12.
- **Nội dung:** "Nhóm em làm giao diện web bằng Razor Pages, phần giao diện nằm trong file `.cshtml` (HTML + Razor), `.css`, `.js`. Khi xét tỷ lệ code của từng thành viên bằng `git blame`, thầy tính cả các file này hay chỉ file `.cs`?"
- **Theo câu trả lời:** tính cả → giữ cách đo 4.1. Chỉ `.cs` → đo thêm một bản chỉ `.cs`; phần dùng chung của TV2 phần lớn là `.cshtml`/`.css`/`.js` nên dễ lệch: áp phương án PLAN 3.1 (TV2 nhận thêm việc `.cs` có ích trong phân hệ mình), ghi vào PROGRESS mục 8.
- Ghi câu trả lời vào PROGRESS mục 7 (gạch dòng, ghi ngày).

## 5. Kiểm tra cuối P2 (PLAN 6.3, 8)
- Đăng nhập được 4 vai trò trên SQLite qua trình duyệt (lễ tân cần `Receptionist` của TV2).
- Bản publish self-contained chạy trên máy sạch (4/12).
- TV2 có 10 unit test xanh.
- `dotnet build HotelCRM.sln` 0 warning; `dotnet test` xanh; không còn project `WinForms`, file JSON, `UserSession`, `AppConfig`.
- `Database/schema.sql` chạy được với khối của cả hai (khối TV2 khi có).
- Đã đo `git blame` 4/12 và ghi kết quả.

## 6. Việc P2 không làm (để khỏi làm thừa)
- Domain phiếu yêu cầu, khảo sát, repository 6 bảng còn lại, service CSKH, trang frm101–frm106, seed phiếu: P3 (PLAN 6.4).
- Bỏ `IRepository<T>`, `RepositoryExtensions`, `InMemoryRepository`, `IAssignmentStrategy`: P3, theo thứ tự ở `07` mục 2.4.
- Đổi mật khẩu (F1.1.2): P3 (câu hỏi 7.12).
- Lệnh "tạo lại CSDL mẫu" của Admin (PLAN 5.2): bỏ, không làm ở giai đoạn nào (câu hỏi 7.15). Muốn có lại dữ liệu mẫu thì xóa `hotel.db` rồi chạy lại; PLAN 5.2 đã sửa trong PR này.

## 7. Câu hỏi cần duyệt
Chưa có câu trả lời thì làm theo PLAN; câu nào đổi khung đã chốt thì ghi vào PROGRESS mục 8 sau khi duyệt.

| # | Câu hỏi | Ai duyệt | Đề xuất của TV1 |
|---|---|---|---|
| 7.1 | Sửa test có sẵn của TV1: (a) dòng `using` do đổi namespace (P2-M1 commit 3, P2-M4), không đổi nội dung kiểm; (b) `TicketServiceTests.Close_ByAgent_ThrowsBusinessRule` đổi kỳ vọng sang `AuthorizationException` (P2-M4) | TV1 (người dùng phiên) | **Đã duyệt 29/11 (TV1):** đồng ý cả hai; (b) đổi tên test thành `Close_ByAgent_ThrowsAuthorization` |
| 7.2 | Thứ tự module ở mục 2.1 (rules lên đầu, tách `Employee` khỏi SQLite, trang lỗi chung vào P2-M3, `Resource/` sang P2-M7) | TV2 | như mục 2.1. **TV2 đồng ý 29/11** (review PR #18) |
| 7.3 | Quy ước khối chú thích `[TV1]`/`[TV2]` trong `Program.cs`; dòng middleware do TV1 đặt | TV2 | như mục 1.2. **TV2 đồng ý 29/11** (review PR #18) |
| 7.4 | Lọc menu: TV1 thêm tham số `VisibleTo` vào `MenuItem` (TV2 viết), điền quyền dòng `001`, `101`–`106`, sửa vòng `foreach` của `_Layout`; TV2 điền dòng `201`–`207` | TV2 | như mục 3.6; nếu TV2 muốn tự sửa `_Layout` thì TV1 chỉ đưa `MenuItem.IsVisibleTo` và `FindActor`. **TV2 đồng ý 29/11:** TV1 sửa `MenuItem` và vòng `foreach`; TV2 điền `201`–`207` |
| 7.5 | Tên khóa `TempData` cho toast | TV2 (chủ toast) | `TempData["ToastError"]`, `TempData["ToastSuccess"]`. **TV2 đồng ý 29/11**, đặt trong hằng `ToastKeys.Error`, `ToastKeys.Success` của GUI (nhánh `tv2/frm201`), đưa lên `v2` ngày 1/12; `ErrorHandler` dùng `ToastKeys.Error` (mục 3.3) |
| 7.6 | "Trước 2/12" (PLAN 3.1) và 4/12 (PLAN 6.7) cho `UnitOfWork` + repository mẫu | TV1 + TV2 | **TV1 + TV2 đồng ý 29/11:** mở PR P2-M3 … P2-M6 trong ngày 2/12; PLAN 6.7 đã sửa trong PR này (3 dòng: `UnitOfWork` + repository mẫu, `DatabaseInitializer`, tài khoản 4 vai trò → 2/12) |
| 7.7 | File `.cs` của interface ranh giới theo biên bản M6 (`07` mục 6.3). File task P1 mục 3.5 ghi "viết ở P2", nhưng đổi chữ ký sẽ làm hỏng build ở lớp cài v1 của người kia (`ICustomerDirectory`, `IStayLookup`, `ITicketObserver` → `CustomerDirectory`, `StayLookup`, 2 observer của TV2; `ITicketQuery` → `TicketQuery` của TV1) và ở `SupportTicket`/`TicketService` v1 | TV1 + TV2 | dời sang **module đầu P3 (5/12)**, làm cùng lúc: mỗi bên xóa lớp cài v1 của mình trước (đằng nào cũng viết lại ở P3), rồi bên khai báo đưa file interface mới; P2 chỉ thêm interface mới không đụng ai (`IUnitOfWork`, `IClock`). **TV2 đồng ý 29/11**, thêm: `ISurveyScheduler`, `ICustomerCareStats`, `IEmployeeDirectory`, `IReportExporter` chưa có trên `v2` và chưa lớp nào cài nên được thêm ở P2; TV2 đưa hai cái đầu trước 4/12 để viết Fake (P2-T2g) |
| 7.8 | Repository mẫu ở P2 chỉ có đọc (`FindById`, `FindByUsername`); mẫu ghi (`INSERT … RETURNING Id`, `UPDATE`, lỗi UNIQUE) có ở đầu P3 cùng frm101 | TV2 | đủ cho P2, vì repository của TV2 bắt đầu ở P3; thêm hàm ghi lúc chưa ai dùng là code chết. **TV2 đồng ý 29/11**, với điều kiện mẫu ghi lên sớm trong ngày 5/12 |
| 7.9 | Chữ ký `DatabaseInitializer.Create(databasePath, params string[] scriptPaths)` cho hạ tầng integration test (TC1-13 chỉ nạp `schema.sql` + bộ dữ liệu riêng, không nạp `seed.sql`) | TV2 | như mục 3.5. **TV2 đồng ý 29/11**, kèm góp ý `Pooling=False` (đã đưa vào mục 3.5) |
| 7.10 | `appsettings.example.json` (PLAN 5.6, `CLAUDE.md`): `appsettings.json` đã commit và không có bí mật, file mẫu sẽ trùng nội dung | TV1 + TV2 (`CLAUDE.md` cần cả hai duyệt) | **TV1 chọn (b) ngày 29/11, TV2 đồng ý 29/11:** không làm file mẫu; `CLAUDE.md` mục Kiến trúc, PLAN 5.6, 6.4 đã sửa trong PR này. (Phương án (a) là giữ file mẫu có đủ khóa theo PLAN.) |
| 7.11 | `Resource/` chứa gì | TV1 + TV2 | icon file chạy (`ApplicationIcon`, một dòng trong `GUI.csproj` của TV2) và logo nguồn; trang web vẫn lấy ảnh từ `wwwroot`. **TV2 đồng ý 29/11** |
| 7.12 | (a) Máy sạch ngày 4/12: Windows của ai, hay máy ảo; Linux dùng container không có .NET? (b) Đổi mật khẩu dời sang P3 | TV1 + TV2 | (a) TV1 thử `linux-x64` trong container sạch; `win-x64` trên máy Windows không cài .NET (TV2 hoặc máy mượn); (b) đồng ý. **TV2 đồng ý 29/11:** (a) TV2 thử `win-x64` trong Windows Sandbox, không bật được thì mượn máy; (b) đồng ý |
| 7.13 | Thêm test riêng cho `UnitOfWork` (lồng nhau, rollback) ngoài 14 ca TC1, hay chỉ dựa vào TC1-11, TC1-12 ở P3–P4 | TV1 | **Đã duyệt 29/11 (TV1):** thêm 2 test integration nhỏ sau khi có hạ tầng của TV2; không tính vào 14 ca |
| 7.14 | Xóa cả project `WinForms`, trong đó có vài dòng TV2 sửa ngày 26/11 (`MainForm`, `SurveyForm`, `Program.cs`) | TV2 | PLAN 6.4 ghi `WinForms` là việc của TV1. **TV2 đồng ý 29/11** (review PR #18) |
| 7.15 | Lệnh "tạo lại CSDL mẫu" của Admin (PLAN 5.2) làm ở giai đoạn nào, trang nào | TV1 + TV2 | P4, một nút chỉ Admin thấy; hoặc bỏ nếu không phục vụ tiêu chí nào. **TV2 đề xuất bỏ 29/11, TV1 đồng ý 30/11:** xóa `hotel.db` rồi chạy lại là có CSDL mẫu; sửa PLAN 5.2 và `01-khao-sat.md` mục 6 dòng 3 trong PR này |

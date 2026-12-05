# Task P3 — Phân hệ CSKH của TV1 (2–10/12/2026)

Giai đoạn P3 của `docs/PLAN.md` (mục 6.3, 6.4), phần của TV1. Mục tiêu: viết lại phân hệ chăm sóc khách hàng (phiếu yêu cầu, khảo sát) trên nền web + SQLite của P2, cài 4 interface TV2 cần, làm 6 trang frm101–frm106, R1, R2 và seed 7 bảng.

**Mốc kiểm cuối P3 (PLAN 6.3), phần TV1:** đủ 6 trang frm101–frm106 (3 Master-Detail: frm101, frm104, frm105); R1, R2 xuất Excel; seed 7 bảng TV1 đủ 3 loại phiếu, đủ trạng thái, có phiếu quá hạn SLA, có nhật ký, có phiếu khảo sát Chờ và Đã khảo sát; `TicketQuery`, `SurveyScheduler`, `CustomerCareStats`, `EmployeeDirectory` thật đưa TV2 trước 8/12.

File này viết theo khuôn `docs/tasks/v2-p2-infrastructure.md`. Chỉ có phần TV1; việc P3 của TV2 do TV2 tự chia (PLAN 6.5). Chỗ hai người phải khớp ở mục 2.4, câu hỏi ở mục 7. Chỗ nào file này không nói thì theo `CLAUDE.md` và `docs/PLAN.md`; câu hỏi chưa có trả lời thì làm theo plan.

Viết ngày 02/12 (TV1), trên `origin/v2` `938c1c1` (sau PR #26, #28). Lúc viết: PR #25 (đăng nhập), #27 (publish), #29 (`ErrorHandler.Run`) của TV1 chờ TV2 review; nhánh `tv1/p2-m6-run` xếp chồng trên #25 và #29. PR #30–#33 của TV2 đã được TV1 approve, **chưa merge** (`FixedClock` ở #32, `ISurveyScheduler`, `ICustomerCareStats` ở #33).

## 0. Điểm xuất phát (code trên `origin/v2` ngày 02/12)

### 0.1 Code v1 của TV1: giữ gì, viết lại gì
| File (v1) | Hiện trạng | Việc ở P3 | Module |
|---|---|---|---|
| `Domain/Tickets/SupportTicket.cs` | giữ `Agent? AssignedAgent` (cả đối tượng), có `UpdatedAt`, không có `CreatedById`; `Reopen(now, reopenDays)` không xét tải; `IsOverdue` dùng `(ResolvedAt ?? now) > DueAt`; `EnsureAssignedTo` ném `BusinessRuleException`; câu lỗi tiếng Anh | **viết lại** theo `07` mục 3.1, 3.3: `AssignedAgentId`, `CreatedById`, `RoomId : int?` lên lớp cha, bỏ `UpdatedAt`, bỏ `EnsureAssignedTo` (thay bằng `actor.EnsureCanWorkOn`), `Reopen(now, reopenDays, agent, activeCount, maxActive)`, `IsOverdue` theo trạng thái hiện tại, câu lỗi theo `04` | P3-M1 |
| `Domain/Tickets/ComplaintTicket.cs`, `ServiceRequestTicket.cs`, `MaintenanceTicket.cs` | constructor nhận `id`; `MaintenanceTicket.RoomId : int`; câu lỗi tiếng Anh | **sửa**: bỏ `id`, thêm `createdById`, `roomId`; giữ `TypeKey`, `BaseSlaHours`, `HandlingDepartmentCode`, `GoodwillPoints`, `Validate` | P3-M1 |
| `Domain/Tickets/States/*.cs` (5 file) | đúng mẫu State; `FromName` dùng `switch`; không có `DisplayName`; câu từ chối tiếng Anh | **giữ khung**, sửa: bảng đăng ký thay `switch`, thêm `DisplayName`, câu từ chối theo mẫu Q1, `ResolvedState.Reopen` kiểm tải | P3-M1 |
| `Domain/Tickets/TicketSnapshot.cs` | `internal`, giữ `Agent`, có `UpdatedAt`, thiếu `RoomId`, `CreatedById` | **sửa**: `public` (factory ở BLL và repository ở DAL cùng dùng), khớp cột `tickets` | P3-M1 |
| `Domain/Tickets/TicketPriority.cs` | đúng | **giữ** | – |
| `Domain/Customers/SatisfactionSurvey.cs` | khảo sát theo phiếu yêu cầu, một điểm, `EnsureAllowed` là `NotImplementedException`; nằm ở thư mục của TV2 nhưng do TV1 viết (blame 100% TV1) | **xóa**, viết mới ở `Domain/Surveys` theo lưu trú, chấm theo tiêu chí (`07` mục 3.3) | P3-M1 |
| `BLL/Factories/*.cs` (4 file) | `Create(id, …)`, chưa có `TypeKey`, `DisplayName`, `Restore` | **viết lại** theo `07` mục 7.1 | P3-M1 (câu 7.2) |
| `BLL/Services/TicketService.cs` + `Assignment/IAssignmentStrategy.cs`, `AgentWorkload.cs` | dùng `IRepository<T>`, `InMemoryRepository`, strategy phân công, nhận `now` từ trang | **xóa** ở P3-M1 (không còn build được với Domain mới), **viết mới** ở P3-M4 theo `07` mục 3.2 | P3-M1, P3-M4 |
| `BLL/Services/SurveyService.cs` | dùng `Customers.SatisfactionSurvey` v1, mọi hàm `NotImplementedException` | **xóa** ở P3-M1, viết mới ở P3-M5 | P3-M1, P3-M5 |
| `BLL/Services/ReportService.cs`, `AgentPerformanceRow.cs`, `DepartmentReportRow.cs` | R1 v1 trên `ITicketQuery` v1 | **xóa** khi viết `CustomerCareReportService` (hoặc ở P3-M1 nếu không còn build được) | P3-M10 |
| `BLL/Queries/TicketQuery.cs` | cài `ITicketQuery` v1 (trả `SupportTicket`, đọc hết bảng trong bộ nhớ) | **xóa** ở P3-M2 để TV2 đưa `ITicketQuery` v2 (câu 7.7 file task P2); viết mới ở P3-M6 | P3-M2, P3-M6 |
| `DAL/InMemoryRepository.cs` | chỉ còn `TicketServiceTests` dùng | **xóa** cùng `TicketService` v1 (P3-M1) | P3-M1 |
| `Domain/Interfaces/ITicketObserver.cs`, `ICustomerDirectory.cs`, `IStayLookup.cs` (TV1 khai báo) | chữ ký v1; TV2 còn 4 lớp cài v1 (`LoyaltyObserver`, `InteractionLogger` rỗng; `CustomerDirectory`, `StayLookup` trên `IRepository<T>`) | **đổi sang chữ ký đã chốt** ở `07` mục 6.1 (biên bản 6.3), sau khi TV2 xóa lớp cài v1 (câu 7.7 file task P2) | P3-M2 |
| `Domain/Interfaces/IRepository.cs`, `RepositoryExtensions.cs` | TV2 còn dùng | **xóa** khi TV2 chuyển hết sang repository riêng (thứ tự ở `07` mục 2.4) | sau P3-M2, khi TV2 báo |
| `tests/…/Tickets/TicketStateTests.cs`, `TicketRuleTests.cs`, `TicketFactoryTests.cs`, `TicketTestData.cs` | 9 test v1 theo chữ ký cũ | **sửa** theo chữ ký mới và mở rộng thành TC1-01…06, TC1-10 (đã ghi ở `10` mục 2.3; câu 7.1) | P3-M1 |
| `tests/…/Tickets/TicketServiceTests.cs` | 2 test trên `TicketService` v1 + `InMemoryRepository` | **xóa** ở P3-M1, viết lại thành TC1-07, TC1-08 ở P3-M4 (câu 7.1) | P3-M1, P3-M4 |
| `tests/…/Fakes/FakeCustomerDirectory.cs`, `FakeStayLookup.cs` | theo interface v1 | sửa theo interface v2 | P3-M2 |

Phần nền P2 dùng lại nguyên: `Employee` + 4 lớp con, `Agent.CanTake`/`EnsureCanTake` (câu lỗi Q2 đã tiếng Việt), cây ngoại lệ, `BusinessSettings`, `IClock`, `IUnitOfWork` + `UnitOfWork`, `DatabaseInitializer`, `EmployeeRepository` (mẫu đọc), `schema.sql` khối `[TV1]` 7 bảng.

### 0.2 Hệ quả cho cách chia module
- **Domain mới làm vỡ build của code v1 TV1** (`TicketService`, `SurveyService`, `TicketServiceTests`): xóa trong cùng commit P3-M1, để mọi commit build được. Không có trang nào dùng các lớp này (GUI chưa tham chiếu), nên không mất chức năng.
- **Domain mới không làm vỡ code TV2**, với điều kiện P3-M1 **chưa đổi** `ITicketObserver`: hai observer v1 của TV2 chỉ cài hàm `OnStateChanged(SupportTicket, TicketState, TicketState)` rỗng. Vì vậy đổi 3 interface ranh giới tách thành P3-M2, làm cùng TV2 theo thỏa thuận câu 7.7 của file task P2 ("đầu P3, mỗi bên xóa lớp cài v1 của mình trước").
- **Unit test Domain không cần `FixedClock`:** hàm Domain nhận `now` qua tham số, test khai báo giá trị `now` (rules `tests.md` cho phép). `FixedClock` (PR #32) chỉ cần từ P3-M4 (service lấy giờ từ `IClock`). Nếu #32 chưa merge lúc đó thì viết tạm một lớp giả trong file test và ghi chú, thay bằng `FixedClock` khi #32 vào.
- **Trang frm101–frm106 chờ PR #25** (cookie, `actor`, `[Authorize]`, lọc menu) và **#29** (`ErrorHandler.Run`), và chờ thành phần giao diện chung của TV2 (hạn 7/12). Domain, repository, service không chờ PR nào.

## 1. Quy ước chung cho P3
Giữ nguyên mục 1 của file task P2 (nhánh, PR xếp chồng, file dùng chung, giữ `git blame`, điều kiện xong một module). Thêm:

- **Nhánh:** `tv1/p3-m1-domain`, `tv1/p3-m2-ranh-gioi`, … (mục 2.2), tạo từ `v2`; module cần code của PR chưa merge thì xếp chồng và ghi "phụ thuộc PR #…, merge sau" trong mô tả PR. File task này nằm trên nhánh `tv1/p3-task`.
- **Mỗi module một commit**, message tiếng Anh, không `Co-Authored-By`. Không commit, push, mở PR khi người dùng phiên chưa đồng ý.
- **Chỉ sửa file của TV1** (`CLAUDE.md`, mục Phân công). File dùng chung (`Program.cs`, `schema.sql`, `seed.sql`, `PROGRESS.md`) chỉ thêm vào khối `[TV1]`. Thấy cần sửa file của TV2 (ví dụ `FakeTicketQuery`, observer v1) thì comment trong PR của TV2 hoặc hỏi ở mục 7, không sửa hộ.
- **Test có sẵn:** sửa hoặc xóa test v1 của TV1 chỉ theo câu 7.1 đã duyệt. Mỗi test mới gắn `[Trait("TC", "TC1-xx")]` (`10` mục 1).
- **Câu lỗi** chép đúng bản chuẩn ở `04-quy-tac.md` mục 2.4 và Q1–Q6; ngày giờ trong câu theo `dd/MM/yyyy HH:mm` với `CultureInfo.InvariantCulture` (không phụ thuộc máy).

## 2. Bảng việc P3 (TV1)

### 2.1 Thứ tự và lý do
PLAN 6.4 liệt kê việc P3 theo tầng (Domain → repository → service → cài cho TV2 → trang → báo cáo → seed). Thứ tự dưới đây giữ chiều đó, đổi ở 4 chỗ:

| Đổi gì | Lý do |
|---|---|
| Làm Domain (P3-M1) **từ 2/12**, trước mốc 5/12 | không cần PR nào đang mở; cho TV2 sớm có `TicketStateChange` và tên trạng thái/loại phiếu để làm observer, hồ sơ 360 |
| Tách **interface ranh giới v2** thành P3-M2 riêng, ngày 5/12 | đổi chữ ký làm vỡ lớp cài v1 của TV2; câu 7.7 file task P2 đã chốt làm ở đầu P3, hai bên cùng lúc |
| 3 factory vào P3-M1 thay vì đi cùng `TicketService` | constructor phiếu đổi thì factory v1 không build; factory chỉ là `new` + `Restore`, kiểm bằng TC1-10 là test không cần CSDL (câu 7.2) |
| Seed 7 bảng (P3-M7) **trước** các trang | trang cần dữ liệu để bấm thử; khóa ngoại sang `customers`, `rooms`, `bookings` cần mã cố định của TV2 (câu 7.9) |

Hạn của TV2 phụ thuộc: phần dùng chung giao diện xong 7/12 → trang frm101–frm106 làm từ 8/12. Hạn TV1 phải giữ: `SurveyScheduler`, `CustomerCareStats` (và `TicketQuery`, `EmployeeDirectory`) **8/12**.

### 2.2 Bảng module TV1
| Module | Hạn mở PR | Phụ thuộc | Nhánh dự kiến | Sản phẩm | Cách kiểm tra |
|---|---|---|---|---|---|
| P3-M1 Domain phiếu yêu cầu + khảo sát, 3 factory | 3/12 | – | `tv1/p3-m1-domain` | mục 3.1 | build 0 warning; TC1-01…06, 09, 10 xanh; `TicketState.FromName` không còn `switch` (chỉ còn `switch` theo mức ưu tiên trong `PriorityMultiplier`: 4 mức cố định, không phải điểm mở rộng) |
| P3-M2 Interface ranh giới v2 | 5/12 (sáng) | TV2 xóa `LoyaltyObserver`, `InteractionLogger`, `CustomerDirectory`, `StayLookup` v1 (câu 7.3) | `tv1/p3-m2-ranh-gioi` | `ITicketObserver` + `TicketStateChange`; `ICustomerDirectory` (+`FindIds`, `GetSummaries`); `IStayLookup` (+`GetRoomNumbers`, `GetStays`, `StaySummary`); `SupportTicket.MoveTo` phát `TicketStateChange`; 2 Fake v2; xóa `TicketQuery` v1 | build; test xanh; file `.cs` khớp từng chữ ký ở `07` mục 6.1 |
| P3-M3 Repository 7 bảng + mẫu ghi cho TV2 | 5/12 (trong ngày, câu 7.8 file task P2) | P3-M1 | `tv1/p3-m3-repository` | `ITicketRepository` + `TicketRepository` (thêm `INSERT … RETURNING Id`, sửa, nạp lại, đếm phiếu đang mở theo nhân viên bằng một `GROUP BY`), nhật ký, `ISurveyRepository`, `ISurveyCriterionRepository`, `IDepartmentRepository`; 2 test integration `UnitOfWork` (câu 7.13 file task P2) | integration trên `TestDatabase` của TV2 (#32); mọi SQL có tham số; không truy vấn trong vòng lặp |
| P3-M4 `TicketService` | 6/12 | P3-M1, M2, M3 | `tv1/p3-m4-ticket-service` | 12 hàm ở `07` mục 3.2; ghi một dòng `ticket_logs` mỗi thao tác; gắn observer; quyền trước khi mở giao dịch; TC1-07, TC1-08 (unit), TC1-14 (integration RBAC) | test; tiêm lỗi TC1-07, 08, 14 (`10` mục 6) |
| P3-M5 `SurveyService`, `SurveyScheduler` | 7/12 | P3-M1, M3; #33 (`ISurveyScheduler`) | `tv1/p3-m5-survey` | `GetPending`, `GetCriteria`, `GetHomeStats`, `Complete`; `ScheduleFor` (lỗi "Đặt phòng 15 đã có phiếu khảo sát.") | test; TV2 thay `FakeSurveyScheduler` bằng lớp thật trong TC2-11 |
| P3-M6 `TicketQuery`, `CustomerCareStats`, `EmployeeDirectory` | 8/12 | P3-M3; `ITicketQuery` v2, `IEmployeeDirectory` do TV2 đưa (câu 7.4); #33 | `tv1/p3-m6-cho-tv2` | 3 lớp cài, mỗi hàm một truy vấn; `GetTicketCounts` bỏ khách không có phiếu (không trả `(0, 0)`, TV1 chốt 02/12) | integration ngắn cho mỗi lớp; TV2 chạy lại TC2-09, 10, 13 với lớp thật |
| P3-M7 Seed 7 bảng | 7/12 | P3-M3; mã khách/phòng/booking của TV2 (câu 7.9) | `tv1/p3-m7-seed` | khối `[TV1]` của `seed.sql` (mục 3.7) | xóa `hotel.db`, chạy app: tạo được; `PRAGMA foreign_key_check` rỗng; đếm dòng đạt mục 3.7 |
| P3-M8 frm101 + `EmployeeService`, đổi mật khẩu | 8/12 | #25, #29 merge; thành phần chung TV2 (7/12) | `tv1/p3-m8-frm101` | `frm101_dm_staff` (Master-Detail phòng ban → nhân viên, số phiếu đang giữ); `EmployeeRepository` thêm/sửa; `AuthService.ChangePassword` (dời từ P2, câu 7.12 file task P2) | bấm thử theo `09` mục 3.3 |
| P3-M9 frm102, frm103, frm104 | 9/12 | P3-M4, M7, M8 (khung trang) | `tv1/p3-m9-ticket-pages` | lập phiếu (hạn SLA dự kiến), tra cứu + phân công, xử lý phiếu (Master-Detail phiếu → nhật ký) | bấm thử theo `09` mục 3.4–3.6; đóng phiếu chạy L2 |
| P3-M10 frm105, frm106, khối CSKH frm001; R1, R2, Excel | 10/12 | P3-M5, M9; `IReportExporter` của TV2 | `tv1/p3-m10-survey-report` | `frm105_nv_survey` (Master-Detail), `frm106_bc_customer_care` (Chart.js), `CustomerCareReportService`, truy vấn R1, R2; 3 ô số liệu frm001; TC1-13 | TC1-13 khớp bảng tính tay `10` mục 4; mở file Excel kiểm tiêu đề, ngày xuất, dòng tổng |

TC1-11, TC1-12 (L2 đầy đủ, rollback) viết ở P4 khi có observer thật của TV2 (PLAN 6.7: 9/12); P3-M4 chỉ kiểm phát sự kiện bằng một observer ghi lại trong test.

### 2.3 Lịch theo ngày (TV1)
| Ngày | Việc |
|---|---|
| 2/12 (tối) | file task này (duyệt); bắt đầu P3-M1 |
| 3/12 | P3-M1 xong, PR; sửa #25, #27, #29 theo review TV2 (đệm của P2) |
| 4/12 | P2-M7 chạy lại máy sạch nếu #27 cần; đo `git blame` mốc 4/12; viết P3-M3 (repository) trên nhánh xếp chồng P3-M1 |
| 5/12 | P3-M2 (sáng, cùng TV2); P3-M3 PR trong ngày (mẫu ghi cho TV2) |
| 6/12 | P3-M4 `TicketService`; đo `git blame` mốc 6/12 (ngưỡng hành động: TV2 dưới 43%) |
| 7/12 | P3-M5 khảo sát + `SurveyScheduler`; P3-M7 seed |
| 8/12 | P3-M6 (hạn 8/12); P3-M8 frm101 |
| 9/12 | P3-M9 frm102–frm104; đo `git blame` mốc 9/12 |
| 10/12 | P3-M10 frm105, frm106, frm001, R1, R2; cập nhật PROGRESS mốc P3 |

Trễ thì giữ thứ tự ưu tiên: (1) thứ TV2 chờ (P3-M2, M3 mẫu ghi, M5 `SurveyScheduler`, M6), (2) seed và trang nghiệp vụ, (3) báo cáo. Không dời P3-M6 quá 8/12.

### 2.4 Điểm hai người phải khớp (PLAN 6.7, chi tiết cho P3)
| Cần gì | Ai → ai | Hạn | Nếu chưa có |
|---|---|---|---|
| Review, merge #25, #27, #29 | TV2 → TV1 | 3/12 | trang frm101–frm106 chưa làm được; P3-M1…M7 không bị chặn |
| Merge #30–#33 (đã approve) | TV2 | 3/12 | P3-M4 dùng đồng hồ giả tạm thay `FixedClock`; P3-M5, M6 chờ `ISurveyScheduler`, `ICustomerCareStats` |
| Xóa 4 lớp cài v1 (`LoyaltyObserver`, `InteractionLogger`, `CustomerDirectory`, `StayLookup`) | TV2 | trước P3-M2 (5/12 sáng) | P3-M2 chưa đổi được 3 interface; P3-M3, M4 dùng interface v1 + Fake |
| `ICustomerDirectory`, `IStayLookup`, `ITicketObserver` v2 | TV1 → TV2 | 5/12 (P3-M2) | TV2 viết lớp cài theo chữ ký ở `07` mục 6.1 |
| `ITicketQuery` v2 (sau khi TV1 xóa `TicketQuery` v1 ở P3-M2), `IEmployeeDirectory` | TV2 → TV1 | 6/12 | P3-M6 không làm được; TV1 làm M7–M8 trước |
| Mẫu ghi (`INSERT … RETURNING Id`, `UPDATE`, ghi hai bảng trong một `Execute`) | TV1 → TV2 | 5/12 (P3-M3) | TV2 làm theo `EmployeeRepository` (mẫu đọc) |
| Mã khách, phòng, booking cố định trong seed `[TV2]` để seed `[TV1]` trỏ tới | TV2 → TV1 | 6/12 | P3-M7 chờ; trang TV1 bấm thử với CSDL ít dữ liệu |
| Thành phần giao diện chung (bảng, thanh lọc, modal, lỗi cạnh ô, nhãn trạng thái, ô số liệu, hàm định dạng, hàm vẽ Chart.js), `IReportExporter` + `ExcelReportExporter` | TV2 → TV1 | 7/12 | TV1 làm trang bằng class Bootstrap có sẵn rồi thay sau (PLAN 6.7) |
| `SurveyScheduler`, `CustomerCareStats`, `TicketQuery`, `EmployeeDirectory` thật | TV1 → TV2 | 8/12 | TV2 dùng Fake |
| `CustomerDirectory`, `StayLookup` thật | TV2 → TV1 | 8/12 | TV1 dùng Fake |
| 2 observer thật | TV2 → TV1 | 9/12 | TC1-11, 12 dời sang P4 |

## 3. Chi tiết từng module TV1

### 3.1 P3-M1 — Domain phiếu yêu cầu + khảo sát, 3 factory (2–3/12)
Căn cứ: `07` mục 3.1, 3.3, 7.1, 8.1; `08` mục 2; `04` Q1–Q5, mục 2.4; `06` mục 2.4–2.8.

**File**
| File | Việc |
|---|---|
| `Domain/Tickets/SupportTicket.cs` | viết lại (chữ ký dưới) |
| `Domain/Tickets/ComplaintTicket.cs`, `ServiceRequestTicket.cs`, `MaintenanceTicket.cs` | sửa constructor, `Restore`, câu lỗi |
| `Domain/Tickets/TicketSnapshot.cs` | `public`, khớp cột `tickets` |
| `Domain/Tickets/States/TicketState.cs` + 4 lớp con | `DisplayName`, bảng đăng ký, câu từ chối chung, `ResolvedState.Reopen` kiểm tải |
| `Domain/Tickets/TicketLog.cs`, `TicketAction.cs` | mới |
| `Domain/Surveys/SatisfactionSurvey.cs`, `SurveyAnswer.cs`, `SurveyCriterion.cs`, `SurveyStatus.cs` | mới |
| `Domain/Customers/SatisfactionSurvey.cs` | xóa (v1, TV1 viết) |
| `BLL/Factories/TicketFactory.cs` + 3 factory | viết lại |
| `BLL/Services/TicketService.cs`, `SurveyService.cs`, `Assignment/*`, `DAL/InMemoryRepository.cs` | xóa (v1, không còn build; viết mới ở M4, M5). `ReportService` + 2 `…Row` xóa luôn nếu không còn build |
| `tests/…/Tickets/*` | sửa theo câu 7.1; thêm `tests/…/Surveys/SatisfactionSurveyTests.cs` |

**Chữ ký public chính**
```csharp
namespace HotelCRM.Domain.Tickets;
public abstract class SupportTicket : IEntity
{
    protected SupportTicket(int customerId, int? roomId, string title, string description,
        TicketPriority requestedPriority, CustomerSlaProfile slaProfile, int createdById, DateTime createdAt);
    private protected SupportTicket(TicketSnapshot snapshot);
    public int Id { get; }                       // 0 tới khi repository lưu (cách gán Id chốt ở P3-M3)
    public int CustomerId { get; }  public int? RoomId { get; }
    public string Title { get; }    public string Description { get; }
    public TicketPriority Priority { get; }      // đã nâng theo hạng (Q3)
    public TicketState State { get; }
    public int? AssignedAgentId { get; }         public int CreatedById { get; }
    public DateTime CreatedAt { get; }  public DateTime DueAt { get; }
    public DateTime? ResolvedAt { get; }  public string? ResolutionNote { get; }  public DateTime? ClosedAt { get; }
    public abstract string TypeName { get; }  public abstract int BaseSlaHours { get; }
    public abstract string HandlingDepartmentCode { get; }  public virtual int GoodwillPoints => 10;
    public DateTime CalculateDueAt(double slaFactor);
    public bool IsOverdue(DateTime now);         // Mới/Đang xử lý: now > DueAt; Đã giải quyết/Đã đóng: ResolvedAt > DueAt
    public virtual void Validate(bool roomInActiveStay);
    public void AssignTo(Agent agent, int activeCount, int maxActive);
    public void Start(DateTime now);  public void Resolve(string note, DateTime now);  public void Close(DateTime now);
    public void Reopen(DateTime now, int reopenDays, Agent agent, int activeCount, int maxActive);
    public void Attach(ITicketObserver observer);
    internal void MoveTo(TicketState next, DateTime now);  // P3-M1 vẫn gọi ITicketObserver v1; P3-M2 đổi sang TicketStateChange
}
public sealed record TicketSnapshot(int Id, int CustomerId, int? RoomId, string Title, string Description,
    TicketPriority Priority, TicketState State, int? AssignedAgentId, int CreatedById,
    DateTime CreatedAt, DateTime DueAt, DateTime? ResolvedAt, string? ResolutionNote, DateTime? ClosedAt);

public sealed class TicketLog : IEntity
{
    public TicketLog(int ticketId, int employeeId, TicketAction action, TicketState? fromState,
        TicketState toState, string note, DateTime at);   // Resolve phải có ghi chú; FromState null ⇔ Create
}
public enum TicketAction { Create, Assign, Start, Resolve, Close, Reopen }

namespace HotelCRM.Domain.Tickets.States;
public abstract class TicketState
{
    public abstract string Name { get; }         // Open, InProgress, Resolved, Closed (cột tickets.State)
    public abstract string DisplayName { get; }  // Mới, Đang xử lý, Đã giải quyết, Đã đóng
    public abstract bool IsActive { get; }  public abstract bool IsClosed { get; }
    public static TicketState FromName(string name);   // tra bảng đăng ký, không switch (câu 7.5)
}

namespace HotelCRM.Domain.Surveys;
public sealed class SatisfactionSurvey : IEntity
{
    public static SatisfactionSurvey CreatePending(int bookingId, DateTime createdAt);
    public void Complete(IReadOnlyList<SurveyAnswer> answers, IReadOnlyList<SurveyCriterion> activeCriteria,
        string comment, int recordedById, DateTime now);   // kiểm hết rồi mới gán (Q5)
    public decimal? AverageScore { get; }        // tính khi đọc, không lưu
    public IReadOnlyList<SurveyAnswer> Answers { get; }
}
public sealed record SurveyAnswer(int CriterionId, int Score);   // điểm kiểm ở Complete vì câu lỗi cần tên tiêu chí
public sealed class SurveyCriterion { public int Id { get; } public string Name { get; } public bool IsActive { get; } }
public enum SurveyStatus { Pending, Completed }

namespace HotelCRM.BLL.Factories;
public abstract class TicketFactory
{
    public abstract string TypeKey { get; }  public abstract string DisplayName { get; }
    public abstract SupportTicket Create(int customerId, string title, string description, TicketPriority priority,
        CustomerSlaProfile slaProfile, int createdById, DateTime now, int? roomId);
    public abstract SupportTicket Restore(TicketSnapshot snapshot);
    public static TicketFactory Find(IReadOnlyDictionary<string, TicketFactory> factories, string typeKey);
        // không có → BusinessRuleException "Không tìm thấy loại phiếu yêu cầu đã chọn."
}
```

**Điểm thiết kế**
- **Câu từ chối viết một lần** ở `TicketState` (hàm `internal` dựng `BusinessRuleException` "Phiếu yêu cầu {Id} đang ở trạng thái {DisplayName}, không thể {thao tác}."); `SupportTicket.AssignTo` dùng lại hàm đó cho "… không thể phân công.". Tên thao tác: "bắt đầu xử lý", "giải quyết", "đóng", "mở lại", "phân công".
- **`ResolvedState.Reopen`:** kiểm `now ≤ ResolvedAt + reopenDays` → `agent.EnsureCanTake(activeCount, maxActive)` → gán người → `MoveTo(InProgress)`. Kiểm hết rồi mới gán (TC1-05 c: lỗi thì vẫn giao An).
- **Ghi chú giải quyết** cắt khoảng trắng hai đầu rồi mới lưu và kiểm (TC1-02).
- **`IsOverdue`** sửa lỗi v1: phiếu mở lại đang xử lý quá hạn là trễ (TC1-06 d).
- **Khảo sát:** thứ tự kiểm trong `Complete`: phiếu còn Chờ (`BusinessRuleException`) → từng điểm: tiêu chí lạ hoặc đã ngưng, chấm hai lần, điểm ngoài 1–5 (`ValidationException`) → thiếu tiêu chí đang dùng (liệt kê theo thứ tự tiêu chí, nối bằng ", "). Điểm TB kiểu `decimal` (khớp `ICustomerCareStats.GetSurveyAverages`).
- `Restore` của 3 lớp phiếu `public` (câu 7.6); `SatisfactionSurvey.Restore` `internal` như các lớp khác. `SurveyCriterion`, `TicketLog` không có `Restore`: constructor chỉ kiểm điều CSDL đã CHECK, nên DAL dựng bằng constructor (thêm `Restore` khi P3-M3 cần).
- **Làm khi viết (02/12):** `Domain.csproj` thêm `InternalsVisibleTo HotelCRM.Tests`, để test dựng phiếu khảo sát có số và trạng thái cho trước bằng `Restore` như DAL (TC1-09 e cần câu "Phiếu khảo sát 7 …"). `ReportService` v1 + 2 lớp `…Row` xóa ở P3-M1 vì dùng `SatisfactionSurvey` v1. `.claude/rules/domain.md`, `tests.md`, `dal.md`, `bll.md` sửa dòng `Restore`, `InMemoryRepository`, `IAssignmentStrategy` cho khớp (cần TV2 duyệt trong PR).

**Test thuộc P3-M1** (theo `10` mục 2; giá trị kỳ vọng chép từ bảng tính tay, không tính lại bằng công thức)
| TC | Lớp test | Ghi chú |
|---|---|---|
| TC1-01, 02, 03, 04 | `TicketStateTests` | gộp 6 test v1 vào (a)–(c); TC1-03 thêm đủ 5 thao tác; TC1-04 thêm 09:59, 10:00 |
| TC1-05, 06 | `TicketRuleTests` | `Agent.CanTake` 4/5; `AssignTo`, `Reopen` 4/5; 6 phiếu ví dụ Q3 + `IsOverdue` (b), (c), (d) |
| TC1-09 | `Surveys/SatisfactionSurveyTests` | (a)–(e); điểm TB 4,2 |
| TC1-10 | `TicketFactoryTests` | 3 lớp con, giờ chuẩn, bộ phận, điểm thiện chí; `LostItem` chưa đăng ký |

**Bấm thử:** không có trang. **Kiểm thêm:** `dotnet test --filter TC=TC1-04` chạy riêng được; tiêm 2 lỗi đầu của `10` mục 6 (TC1-04 `<=` → `<`, TC1-09 `score < 1` → `< 0`) thấy đỏ rồi bỏ.

**Câu hỏi vấn đáp có thể gặp**
- Vì sao `ClosedState` không có dòng code nào mà vẫn chặn được mọi thao tác? (Lớp cha từ chối mặc định.)
- Bảng đăng ký trạng thái khác bảng đăng ký loại phiếu ở đâu; vì sao một cái ở Domain, một cái ở `Program.cs`? (Trạng thái là quy tắc Q1, có CHECK; loại phiếu là điểm mở rộng Live OCP.)
- Vì sao `SurveyAnswer` không tự kiểm điểm 1–5? (Câu lỗi phải nêu tên tiêu chí, chỉ `Complete` có danh sách tiêu chí.)
- Vì sao hạn SLA không tính lại khi khách lên hạng? (Q3: hạn chốt lúc lập; R2 chạy lại phải ra cùng số.)

### 3.2 P3-M2 — Interface ranh giới v2 (5/12 sáng)
- Thứ tự cùng ngày (câu 7.7 file task P2): TV2 xóa 4 lớp cài v1 → TV1 đưa 3 interface v2 + 2 record + 2 Fake v2, sửa `SupportTicket.MoveTo` tạo `TicketStateChange(Id, CustomerId, Title, from.Name, to.Name, now, GoodwillPoints)`, xóa `TicketQuery` v1 → TV2 đưa `ITicketQuery` v2.
- Chữ ký chép đúng `07` mục 6.1.2–6.1.4; không đổi gì so với biên bản 6.3.
- Một PR; ghi trong mô tả: "phụ thuộc PR xóa lớp cài v1 của TV2".

### 3.3 P3-M3 — Repository 7 bảng + mẫu ghi (4–5/12)
- Interface repository trong `Domain/Tickets`, `Domain/Surveys`, `Domain/Staff` (mỗi aggregate một interface, `07` mục 2.4); lớp cài ở `DAL/Repositories`.
- **Dựng phiếu từ CSDL mà DAL không tham chiếu BLL:** `TicketRepository` nhận qua constructor một bảng `TypeKey → Func<TicketSnapshot, SupportTicket>` do `Program.cs` dựng từ danh sách factory (`f => f.Restore`). Gặp `Type` lạ: `BusinessRuleException` "Không tìm thấy loại phiếu yêu cầu đã chọn." như TC1-10.
- **Gán Id sau `INSERT … RETURNING Id`:** chốt một trong hai cách khi viết (hàm `internal` gán Id cho DAL gọi, hoặc service nạp lại phiếu sau khi thêm) và ghi lý do vào mô tả PR.
- Đếm tải Q2: một truy vấn `GROUP BY AssignedAgentId` trên phiếu `Open`, `InProgress` của các CSKH đang hoạt động trong một bộ phận.
- Lỗi UNIQUE (`surveys.BookingId`): Domain/service kiểm trước bằng truy vấn tồn tại; UNIQUE của CSDL là lớp chặn cuối → `DataAccessException`.
- 2 test integration `UnitOfWork` (lồng nhau; rollback cả hai lớp) trên `TestDatabase` của #32.

### 3.4 P3-M4 — `TicketService` (6/12)
- 12 hàm và phụ thuộc ở `07` mục 3.2; mô tả XML liệt kê các bước theo thứ tự `07` mục 2.3 (quyền → tra cứu → Domain → ghi).
- Phân công tự động theo Q2 (ít phiếu nhất, bằng nhau thì mã nhỏ hơn); không còn ứng viên → "Bộ phận Kỹ thuật không còn nhân viên nào nhận thêm được phiếu yêu cầu." Câu này cần tên bộ phận nên lớp Domain quyết định là `Department` (hàm `EnsureHasCandidate`, chốt khi viết).
- Unit test dùng Fake: `FakeCustomerDirectory`, `FakeStayLookup` (TV1), thêm repository giả và `IUnitOfWork` giả của TV1 trong `tests/…/Fakes/` (chỉ chạy `work()`), `FixedClock` của TV2.
- TC1-14 (RBAC) chạy trên CSDL tạm có seed tài khoản P2.

### 3.5 P3-M5 — `SurveyService`, `SurveyScheduler` (7/12)
- `SurveyScheduler.ScheduleFor(bookingId, checkedOutAt)`: chạy trong giao dịch của `StayService.CheckOut` (TV2), không tự mở `Execute` riêng (nếu gọi thì tham gia giao dịch ngoài). Booking đã có phiếu → `BusinessRuleException` "Đặt phòng 15 đã có phiếu khảo sát.".
- `GetPending` gọi `IStayLookup.GetStays` một lần cho cả trang.

### 3.6 P3-M6 — `TicketQuery`, `CustomerCareStats`, `EmployeeDirectory` (8/12)
- Mỗi hàm một truy vấn trên bảng TV1; danh sách Id rỗng thì trả rỗng, không truy vấn.
- `GetTicketCounts`: khách không có phiếu thì không có trong kết quả (TV1 chốt 02/12; TV2 coi thiếu khóa là 0).
- `GetCustomerTickets`: `TypeName` lấy `TicketFactory.DisplayName`, `StateName` lấy `TicketState.DisplayName` (`07` mục 6.1.1 d), nên `TicketQuery` nhận bảng factory qua constructor.

### 3.7 P3-M7 — Seed 7 bảng (7/12)
- Khối `[TV1]` của `seed.sql`, tháng 9–11/2026: ≥ 30 phiếu đủ 3 loại và 4 trạng thái, ≥ 3 phiếu quá hạn SLA, ≥ 1 phiếu mở lại; nhật ký đủ cho mọi phiếu (mỗi phiếu có dòng Lập); ≥ 10 phiếu khảo sát (Chờ và Đã khảo sát, đủ 5 tiêu chí). Hạn SLA và mức ưu tiên tính tay theo Q3 với hạng của khách trong seed TV2.
- Mã khách, phòng, booking lấy theo danh sách TV2 đưa (câu 7.9).

### 3.8 P3-M8 … P3-M10 — Trang và báo cáo (8–10/12)
Làm theo `09-giao-dien.md` mục 3.3–3.8 và `.claude/rules/web.md`; chi tiết từng trang viết vào mô tả PR khi bắt đầu module (lúc đó mới có thành phần chung của TV2). Mỗi PR ghi trang nào người review cần mở và bấm gì.

## 4. Mốc đo `git blame` trong P3
Lệnh như file task P2 mục 4.1, mốc 4/12, 6/12, 9/12. P3-M1 xóa nhiều code v1 do TV1 viết và viết lại phần lớn Domain CSKH nên tỷ lệ TV1 gần như không đổi; P3-M8…M10 thêm nhiều `.cshtml` của TV1. Ngưỡng hành động 6/12: TV2 dưới 43% (PLAN 3.1).

## 5. Kiểm tra cuối P3 (phần TV1)
- `dotnet build HotelCRM.sln` 0 warning; `dotnet test` xanh; có đủ TC1-01…10, TC1-13, TC1-14.
- Không còn `IAssignmentStrategy`, `InMemoryRepository`, `TicketService` v1, `Customers/SatisfactionSurvey`, `switch` trong `Domain/Tickets`.
- 6 trang frm101–frm106 bấm thử được với seed; R1, R2 xuất Excel mở được.
- 4 lớp cài cho TV2 đã merge trước 8/12.

## 6. Việc P3 không làm
- ~~TC1-11, TC1-12 (L2 với observer thật): P4.~~ Làm sớm ở P3-M9 (05/12) vì observer thật của TV2 đã merge (PR #69).
- Bỏ `IRepository<T>`, `RepositoryExtensions`: khi TV2 báo đã chuyển hết (thứ tự `07` mục 2.4), không chủ động trong P3.
- Chuông báo SLA: không làm (PLAN 3.1).

## 7. Câu hỏi cần duyệt
| # | Câu hỏi | Ai duyệt | Đề xuất của TV1 |
|---|---|---|---|
| 7.1 | Sửa/xóa test có sẵn của TV1 ở P3-M1: (a) `TicketStateTests`, `TicketRuleTests`, `TicketFactoryTests`, `TicketTestData` sửa theo chữ ký mới và mở rộng thành TC1-01…06, 10 (`10` mục 2.3 đã ghi); (b) xóa `TicketServiceTests` (2 test) cùng `TicketService` v1 và `InMemoryRepository`, viết lại thành TC1-07, 08 ở P3-M4 và TC1-14 | TV1 | đồng ý cả hai: test cũ kiểm đúng hành vi cũ (giữ `Agent`, `Reopen` không xét tải) nên giữ nguyên thì không build; trong khoảng 3/12–6/12 thiếu 2 ca service, bù lại ở P3-M4 |
| 7.2 | Đưa 3 factory vào P3-M1 (Domain) thay vì đi cùng `TicketService` | TV1 | đồng ý (mục 2.1) |
| 7.3 | TV2 xóa `LoyaltyObserver`, `InteractionLogger` (rỗng), `CustomerDirectory`, `StayLookup` v1 trước 5/12 sáng để TV1 đổi 3 interface ở P3-M2 | TV2 | một PR nhỏ của TV2 ngày 4/12; nếu TV2 muốn giữ để viết lại tại chỗ thì TV2 đổi chữ ký trong cùng ngày, sau PR P3-M2 |
| 7.4 | Ngày TV2 đưa `ITicketQuery` v2 và `IEmployeeDirectory` (`07` mục 6.2) | TV2 | 5/12, ngay sau P3-M2 (TV1 xóa `TicketQuery` v1 trong P3-M2) |
| 7.5 | Bảng đăng ký trạng thái: PLAN 5.4 ghi "bảng đăng ký dựng ở Composition Root" cho cả `TicketState.FromName` và việc dựng phiếu. Đề xuất: trạng thái tra từ bảng tĩnh 4 dòng **trong Domain** (`TicketState`); chỉ loại phiếu dùng bảng dựng ở `Program.cs` | TV1 + TV2 (lệch PLAN 5.4, ghi PROGRESS mục 8) | trạng thái không phải điểm mở rộng (`06` mục 2.1: CHECK `State`, `07` mục 7.1: thêm trạng thái là sửa trạng thái cũ); bảng ở `Program.cs` chỉ thêm dòng khởi tạo mà không thêm khả năng mở rộng nào |
| 7.6 | `Restore(TicketSnapshot)` của 3 lớp phiếu: factory ở BLL phải gọi được, mà `domain.md` ghi `Restore` là `internal` chỉ DAL gọi (`InternalsVisibleTo HotelCRM.DAL`) | TV1 + TV2 (`.claude/rules/domain.md` cần cả hai duyệt) | để `public static` riêng cho lớp phiếu (bài Live OCP gọi `LostItemTicket.Restore` từ factory, `07` mục 7.1), ghi ngoại lệ này vào `domain.md`. Không thêm `InternalsVisibleTo HotelCRM.BLL`, vì như vậy BLL gọi được cả `MoveTo`, `RecordResolution` và bỏ qua mẫu State |
| 7.7 | `IReportExporter`, `ReportTable` (`07` mục 6.2) chưa có trên `v2`: TV2 đưa ngày nào | TV2 | cùng phần dùng chung 7/12 |
| 7.8 | Mẫu ghi cho TV2 ngày 5/12 (câu 7.8 file task P2) là `TicketRepository` (thêm phiếu + dòng nhật ký trong một `Execute`), thay cho `EmployeeRepository` như dự định | TV2 | đồng ý: `EmployeeRepository` đang bị #25 sửa, ghi vào đó trước khi #25 merge sẽ xung đột; lệnh ghi `employees` làm ở P3-M8 cùng frm101 |
| 7.9 | Seed: TV1 cần mã cố định của ≥ 15 khách (đủ 4 hạng), ≥ 3 phòng đang có khách ở, ≥ 10 booking đã trả phòng (cho phiếu khảo sát) trong khối `[TV2]` | TV2 | TV2 ghi danh sách (Id, hạng, phòng, ngày) vào PR seed của TV2 trước 6/12; seed TV1 chỉ trỏ tới các mã đó |
| 7.10 | Nhãn trạng thái dùng chung: TV1 cần 4 trạng thái phiếu (Mới, Đang xử lý, Đã giải quyết, Đã đóng), 4 mức ưu tiên, 2 trạng thái khảo sát | TV2 | thành phần nhận tên hiển thị + một khóa màu; TV1 tự ánh xạ trạng thái → khóa màu trong trang của mình |

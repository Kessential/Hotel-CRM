# 06. Sơ đồ thực thể liên kết và CSDL

Module M5 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.4). Sơ đồ: `diagrams/erd.puml` (TV1) `!include` `erd-tv1.iuml` và `erd-tv2.iuml`. Khóa ngoại xuất phát từ bảng của ai thì người đó vẽ.

## 1. ERD tổng (ảnh) [Chung – TV1]
![ERD tổng Hotel CRM v2](diagrams/erd.png)

Xuất lại ảnh sau khi sửa `erd.puml`, `erd-tv1.iuml` hoặc `erd-tv2.iuml`: `java -jar tools/plantuml.jar -tpng docs/analysis/diagrams/erd.puml` (PlantUML 1.2026.10; ảnh 2391 × 1098 px).

- **Nguồn:** `diagrams/erd.puml` (TV1) ghép `erd-tv1.iuml` (7 bảng TV1) và `erd-tv2.iuml` (12 bảng TV2). Mỗi phân hệ là một khung; đường đi qua hai khung là khóa ngoại nối hai phân hệ (mục 4).
- **Thứ tự ghép:** cả hai file đều vẽ đường sang bảng của file kia. PlantUML gặp một tên chưa khai báo sẽ tự tạo một lớp thường, nên mọi bảng phải khai báo trước mọi đường. `erd-tv1.iuml` vì vậy chia hai khối: `ENTITIES` (ghép trước file TV2) và `LINKS` (ghép sau cùng).
- **Ký hiệu (chân chim):** `||` đúng một, `|o` không hoặc một, `o{` không hoặc nhiều, `|{` một hoặc nhiều. Trong bảng: `*` là NOT NULL, `<<PK>>` khóa chính, `<<FK>>` khóa ngoại, `<<UQ>>` UNIQUE. CHECK và ON DELETE không vẽ trên ERD, ghi ở mục 2 và 3.
- **Số liệu:** 19 bảng (TV1 7, TV2 12); 3 bảng danh mục ở TV2 (`room_types`, `rewards`, `hotel_services`) và 2 ở TV1; 5 bảng n–n có thuộc tính; 5 khóa ngoại nghiệp vụ nối hai phân hệ, cộng 6 cột ghi người làm của TV2 trỏ về `employees`. Đối chiếu định mức ở mục 7.

## 2. Bảng phân hệ CSKH (7 bảng) [TV1]
Sơ đồ: `diagrams/erd-tv1.iuml`. Tên, kiểu và ON DELETE theo quy ước ở mục 3.1 (TV1 đồng ý ở PR #3): cột `PascalCase` trùng thuộc tính C#; thời điểm `TEXT 'yyyy-MM-dd HH:mm:ss'`; đúng/sai `INTEGER` 0/1; trạng thái, loại, vai trò là `TEXT` mang tên hằng trong code (`OpenState.StateName`, `ComplaintTicket.TypeKey`, tên enum), giao diện đổi sang tiếng Việt khi hiển thị. Cột "Ô biểu mẫu" nối với bảng trường của BM1–BM3 (`01-khao-sat.md` mục 4.1).

| Bảng | Loại | Lớp Domain (v2) | Kho DFD | Biểu mẫu | Ghi chú |
|---|---|---|---|---|---|
| `departments` | **danh mục** | `Department` | D1 Nhân viên & phòng ban | BM1 (bộ phận xử lý) | |
| `employees` | thực thể | `Employee` (trừu tượng) + `Administrator`, `Manager`, `Receptionist`, `Agent` | D1 Nhân viên & phòng ban | BM1–BM3 (người lập, người làm, người ghi) | một bảng cho 4 lớp con, phân biệt bằng `Role` |
| `tickets` | giao dịch | `SupportTicket` (trừu tượng) + `ComplaintTicket`, `ServiceRequestTicket`, `MaintenanceTicket` | D2 Phiếu yêu cầu | BM1, đầu phiếu BM2 | một bảng cho 3 lớp con, phân biệt bằng `Type`; 2 khóa nối sang TV2 |
| `ticket_logs` | **n–n** phiếu–nhân viên, có thuộc tính | `TicketLog` | D3 Nhật ký xử lý | các dòng của BM2 | |
| `survey_criteria` | **danh mục** | `SurveyCriterion` | D4 Khảo sát | BM3 (tên tiêu chí) | |
| `surveys` | giao dịch | `SatisfactionSurvey` | D4 Khảo sát | đầu phiếu BM3 | khóa nối sang TV2 (`BookingId`) |
| `survey_answers` | **n–n** phiếu–tiêu chí, có thuộc tính | `SurveyAnswer` | D4 Khảo sát | điểm từng tiêu chí của BM3 | khóa ghép |

Tên và bảng của kho D1–D4 theo `05-dfd.md` mục 1.5.

### 2.1 Một bảng cho mỗi cây kế thừa
- **`tickets`:** 3 lớp con khác nhau ở hành vi (giờ chuẩn SLA, bộ phận xử lý, điểm thiện chí, `Validate`), không khác nhau về cột, trừ `RoomId`. Vì vậy dùng một bảng với cột phân biệt `Type`. Repository đọc `Type` rồi tra bảng factory đăng ký ở `Program.cs` để tạo đúng lớp con, không `switch`.
- **`tickets.Type` không có CHECK, có chủ đích.** Loại phiếu là điểm mở rộng (Factory Method): thêm loại mới chỉ cần thêm lớp và một dòng đăng ký. Nếu có `CHECK (Type IN (…))` thì mỗi lần thêm loại phải sửa cả `schema.sql`. Tập giá trị hợp lệ do bảng đăng ký factory giữ; gặp `Type` lạ thì factory báo lỗi khi đọc. Cách làm giống `campaigns.SegmentCode` của TV2 (mục 3.2).
- **`tickets.State` thì có CHECK.** 4 trạng thái là chính quy tắc Q1, không phải điểm mở rộng: thêm trạng thái là đổi vòng đời phiếu.
- **`employees`:** `Role` chọn lớp con. Quyền là hàm đa hình của lớp con (Q6), nên CSDL không có cột quyền nào.
- **Cách đã loại:** mỗi lớp con một bảng (`complaint_tickets`, …). Các bảng gần như trùng cột, và danh sách phiếu, R1, R2 đều phải `UNION` ba bảng.

### 2.2 `departments` (danh mục)

| Cột | Kiểu | Ràng buộc | Ý nghĩa | Ô biểu mẫu |
|---|---|---|---|---|
| Id | INTEGER | PK | | |
| Code | TEXT | NOT NULL, UNIQUE | mã ngắn để chuyển phiếu: `GUEST` (Quan hệ khách hàng), `HOUSE` (Buồng phòng), `ENG` (Kỹ thuật), `FRONT` (Lễ tân) | BM1 "Chuyển cho bộ phận" (suy từ loại phiếu) |
| Name | TEXT | NOT NULL, UNIQUE | tên hiển thị | |

Lớp con của `SupportTicket` trả mã bộ phận (`HandlingDepartmentCode`), không trả `Id`, vì `Id` do CSDL cấp và có thể khác giữa hai lần nạp seed; `Code` thì cố định.

### 2.3 `employees`

| Cột | Kiểu | Ràng buộc | Ý nghĩa | Ô biểu mẫu |
|---|---|---|---|---|
| Id | INTEGER | PK | | |
| Username | TEXT | NOT NULL, UNIQUE `COLLATE NOCASE` | tên đăng nhập; không phân biệt hoa thường, khớp `Employee.Username` | |
| PasswordHash | TEXT | NOT NULL | PBKDF2-SHA256, Base64; không lưu mật khẩu | |
| Salt | TEXT | NOT NULL | 16 byte ngẫu nhiên của từng tài khoản, Base64 | |
| FullName | TEXT | NOT NULL | họ tên | BM1 "Người nhận", BM2 "Người thực hiện" (hiển thị) |
| Phone | TEXT | NOT NULL, `CHECK (length(Phone) = 10)` | SĐT; định dạng đầy đủ kiểm ở `Person` | |
| Email | TEXT | NOT NULL | | |
| Role | TEXT | NOT NULL, `CHECK (Role IN ('Administrator', 'Manager', 'Receptionist', 'Agent'))` | vai trò = tên lớp con | |
| DepartmentId | INTEGER | NOT NULL, FK → `departments` RESTRICT | bộ phận; phân công tự động chỉ chọn CSKH của bộ phận xử lý loại phiếu (Q2) | |
| IsActive | INTEGER | NOT NULL DEFAULT 1, `CHECK (IsActive IN (0, 1))` | 0 = đã khóa: không đăng nhập, không được phân công | |

Index: `DepartmentId`.

**Vì sao khóa tài khoản bằng `IsActive` mà không xóa dòng:** 10 cột khóa ngoại trỏ về `employees`, đều RESTRICT: 4 của TV1 (`tickets.AssignedAgentId`, `tickets.CreatedById`, `ticket_logs.EmployeeId`, `surveys.RecordedById`) và 6 của TV2 (mục 4). Nhân viên đã từng làm việc thì không xóa được, và cũng không nên xóa, vì nhật ký và báo cáo cần biết ai đã làm.

### 2.4 `tickets` (giao dịch)

| Cột | Kiểu | Ràng buộc | Ý nghĩa | Ô biểu mẫu |
|---|---|---|---|---|
| Id | INTEGER | PK | số phiếu | BM1 "Số" |
| Type | TEXT | NOT NULL (không CHECK, mục 2.1) | `Complaint`, `ServiceRequest`, `Maintenance` | BM1 "Loại" |
| CustomerId | INTEGER | NOT NULL, FK → `customers` RESTRICT | khách (mục 4) | BM1 "Khách hàng, SĐT" |
| RoomId | INTEGER | NULL, FK → `rooms` RESTRICT; `CHECK (Type <> 'Maintenance' OR RoomId IS NOT NULL)` | phòng; bắt buộc với phiếu sửa chữa (mục 4) | BM1 "Phòng" |
| Title | TEXT | NOT NULL | tiêu đề | BM1 "Tiêu đề" |
| Description | TEXT | NOT NULL DEFAULT '' | nội dung; bắt buộc với khiếu nại (`ComplaintTicket.Validate`) | BM1 "Nội dung" |
| Priority | TEXT | NOT NULL, `CHECK (Priority IN ('Low', 'Medium', 'High', 'Urgent'))` | mức ưu tiên **đã nâng** theo hạng khách (Q3) | BM1 "Mức độ" |
| State | TEXT | NOT NULL DEFAULT 'Open', `CHECK (State IN ('Open', 'InProgress', 'Resolved', 'Closed'))` | trạng thái hiện tại (Q1) | BM2 "Trạng thái hiện tại" |
| AssignedAgentId | INTEGER | NULL, FK → `employees` RESTRICT; `CHECK (State = 'Open' OR AssignedAgentId IS NOT NULL)` | người được giao; chỉ phiếu Mới được để trống (Q1). Sửa được khi phân công, phân công lại (phiếu Mới, Đang xử lý) và khi mở lại (Quản lý giữ người cũ hoặc chọn người khác; Q1, Q2) | BM1, BM2 "Người được giao" |
| CreatedById | INTEGER | NOT NULL, FK → `employees` RESTRICT | người lập (`actor`) | BM1 "Người nhận" |
| CreatedAt | TEXT | NOT NULL | lúc lập (`IClock`) | BM1 "Ngày giờ nhận" |
| DueAt | TEXT | NOT NULL, `CHECK (DueAt > CreatedAt)` | hạn SLA, **chốt** lúc lập: khách lên hạng hay phiếu được mở lại đều không đổi hạn (Q3, mục 5.7) | BM1, BM2 "Hạn xử lý" |
| ResolvedAt | TEXT | NULL; `CHECK (State NOT IN ('Resolved', 'Closed') OR ResolvedAt IS NOT NULL)` | lần giải quyết gần nhất; giữ lại khi mở lại | BM2 "Xong lúc" |
| ResolutionNote | TEXT | NULL; `CHECK ((ResolvedAt IS NULL) = (ResolutionNote IS NULL))` | kết quả xử lý; bắt buộc khi giải quyết (Q1) | BM2 "Kết quả cuối cùng" |
| ClosedAt | TEXT | NULL; `CHECK ((State = 'Closed') = (ClosedAt IS NOT NULL))` | lúc đóng | BM2 "Trưởng bộ phận xác nhận đóng" |

Index: `CustomerId`, `RoomId`, `AssignedAgentId`, `CreatedById`.

Các quy tắc không viết được bằng CHECK vì liên quan nhiều dòng hoặc nhiều bảng; Domain kiểm trong cùng giao dịch với lệnh ghi:
- Q2: một CSKH giữ không quá `MaxActiveTickets` (5) phiếu đang mở, tính cả lúc phân công lẫn lúc mở lại (đếm nhiều dòng; `Agent.EnsureCanTake`).
- Q4: phòng của phiếu sửa chữa phải là phòng khách đang ở (đọc `bookings` của TV2 qua `IStayLookup`; `MaintenanceTicket.Validate`).
- `AssignedAgentId` phải là nhân viên CSKH (`Agent`) đang hoạt động (`employees.IsActive = 1`, Q2): khóa ngoại chỉ biết dòng có tồn tại, không biết vai trò hay trạng thái. Code chặn vai trò bằng kiểu tham số (`SupportTicket.AssignTo(Agent …)`, `Reopen(…, agent, …)`), service chỉ đưa ra ứng viên đang hoạt động.

### 2.5 `ticket_logs` (n–n phiếu–nhân viên, có thuộc tính)

| Cột | Kiểu | Ràng buộc | Ý nghĩa | Ô biểu mẫu |
|---|---|---|---|---|
| Id | INTEGER | PK (một cặp phiếu–nhân viên lặp lại nhiều lần nên không dùng khóa ghép, mục 5.6) | | một dòng của BM2 |
| TicketId | INTEGER | NOT NULL, FK → `tickets` **CASCADE** (hợp thành) | phiếu | BM2 "Kèm phiếu yêu cầu số" |
| EmployeeId | INTEGER | NOT NULL, FK → `employees` RESTRICT | người thao tác (`actor`) | BM2 "Người thực hiện" |
| Action | TEXT | NOT NULL, `CHECK (Action IN ('Create', 'Assign', 'Start', 'Resolve', 'Close', 'Reopen'))` | thao tác: Lập, Phân công, Bắt đầu, Giải quyết, Đóng, Mở lại (enum `TicketAction`, chốt ở M6) | BM2 "Việc đã làm" |
| FromState | TEXT | NULL, CHECK 4 trạng thái như `tickets.State`; `CHECK ((Action = 'Create') = (FromState IS NULL))` | trạng thái trước; chỉ dòng Lập để trống, vì phiếu chưa có trạng thái nào trước đó | BM2 "Trạng thái trước → sau" |
| ToState | TEXT | NOT NULL, CHECK 4 trạng thái | trạng thái sau | BM2 "Trạng thái trước → sau" |
| Note | TEXT | NOT NULL DEFAULT ''; `CHECK (Action <> 'Resolve' OR Note <> '')` | ghi chú; bắt buộc khi giải quyết | BM2 "Kết quả, ghi chú" |
| At | TEXT | NOT NULL | thời điểm (`IClock`) | BM2 "Ngày giờ" |

Index: `TicketId`, `EmployeeId`.

Sáu thao tác và dòng nhật ký tương ứng (khớp bảng chuyển trạng thái của Q1, `04-quy-tac.md`):

| Thao tác | `Action` | `FromState` → `ToState` | `Note` |
|---|---|---|---|
| Lập | `Create` | NULL → `Open` | |
| Phân công, phân công lại | `Assign` | giữ nguyên (`Open` → `Open` hoặc `InProgress` → `InProgress`) | tên người được giao |
| Bắt đầu | `Start` | `Open` → `InProgress` | |
| Giải quyết | `Resolve` | `InProgress` → `Resolved` | cách giải quyết (bắt buộc) |
| Đóng | `Close` | `Resolved` → `Closed` | |
| Mở lại | `Reopen` | `Resolved` → `InProgress` | lý do, kèm tên người được giao nếu đổi người |

- Mỗi thao tác thành công, kể cả lập phiếu và phân công, `TicketService` ghi đúng một dòng, cùng giao dịch với lệnh sửa `tickets` (Q1). Phiếu nào cũng có dòng Lập, nên bản số là 1 – 1..n.
- `EmployeeId` là người thao tác, không phải người được giao: dòng Phân công ghi Quản lý; Admin làm thay thì ghi Admin (`04-quy-tac.md` mục 1), nên vẫn truy được ai làm.
- Bảng chỉ CHECK được từng cột và cặp (`Action`, `FromState`) của dòng Lập. Cặp trạng thái hợp lệ của các thao tác còn lại do các lớp `*State` quyết định (Q1); viết lại cả bảng chuyển trạng thái vào CHECK thì cùng một quy tắc nằm hai nơi.
- CASCADE thể hiện quan hệ hợp thành: nhật ký là một phần của phiếu. Hệ thống không có chức năng xóa phiếu (Q1: đã đóng thì không đổi; Q13: không xóa khách có phiếu), nên CASCADE không chạy trong nghiệp vụ; nó giữ CSDL đúng với sơ đồ lớp.

### 2.6 `survey_criteria` (danh mục)

| Cột | Kiểu | Ràng buộc | Ý nghĩa | Ô biểu mẫu |
|---|---|---|---|---|
| Id | INTEGER | PK | | |
| Name | TEXT | NOT NULL, UNIQUE | Sạch sẽ, Thái độ phục vụ, Tiện nghi phòng, Ăn uống, Giá trị so với giá tiền | BM3 tên tiêu chí |
| IsActive | INTEGER | NOT NULL DEFAULT 1, `CHECK (IsActive IN (0, 1))` | 0 = ngừng dùng: phiếu mới không hỏi tiêu chí này | |

- 5 tiêu chí đúng như các dòng của BM3 (`01-khao-sat.md` mục 4.1), nạp từ dữ liệu mẫu; không có trang sửa (`05-dfd.md` mục 1.5).
- Q5 "chấm đủ mọi tiêu chí đang dùng tại lúc ghi" đọc cột `IsActive`. Ngừng dùng chứ không xóa: `survey_answers.CriterionId` là RESTRICT, điểm cũ của tiêu chí vẫn phải giữ cho R5.

### 2.7 `surveys` (giao dịch)

| Cột | Kiểu | Ràng buộc | Ý nghĩa | Ô biểu mẫu |
|---|---|---|---|---|
| Id | INTEGER | PK | số phiếu | BM3 "Số phiếu" |
| BookingId | INTEGER | NOT NULL, **UNIQUE**, FK → `bookings` RESTRICT | lần ở được khảo sát; UNIQUE = mỗi lưu trú một phiếu (Q5) | BM3 "Phòng, ngày nhận, ngày trả" (đọc từ booking) |
| Status | TEXT | NOT NULL DEFAULT 'Pending', `CHECK (Status IN ('Pending', 'Completed'))` | Chờ / Đã khảo sát | BM3 "Trạng thái" |
| CreatedAt | TEXT | NOT NULL | lúc trả phòng (L3) | BM3 "Ngày tạo phiếu" |
| CompletedAt | TEXT | NULL; `CHECK ((Status = 'Completed') = (CompletedAt IS NOT NULL))` | lúc ghi kết quả | BM3 "Ngày khảo sát" |
| RecordedById | INTEGER | NULL, FK → `employees` RESTRICT; `CHECK ((Status = 'Completed') = (RecordedById IS NOT NULL))` | người ghi kết quả vào hệ thống | BM3 "Người ghi" |
| Comment | TEXT | NOT NULL DEFAULT '' | ý kiến khác | BM3 "Ý kiến khác" |

Index: `RecordedById` (`BookingId` đã có index nhờ UNIQUE).

- Phiếu Chờ do `SurveyScheduler` (cài `ISurveyScheduler` của TV2) tạo, bên trong giao dịch trả phòng của TV2 (L3). Vì vậy bảng không có cột người lập: người làm thủ tục trả phòng đã được ghi ở phía TV2.
- "Chỉ tạo phiếu cho booking đã trả phòng" đọc bảng của TV2 nên không viết được bằng CHECK; điều này đúng vì chỉ L3 gọi `ScheduleFor`.

### 2.8 `survey_answers` (n–n phiếu–tiêu chí, có thuộc tính)

| Cột | Kiểu | Ràng buộc | Ý nghĩa | Ô biểu mẫu |
|---|---|---|---|---|
| SurveyId | INTEGER | PK (ghép), FK → `surveys` **CASCADE** (hợp thành) | phiếu | |
| CriterionId | INTEGER | PK (ghép), FK → `survey_criteria` RESTRICT | tiêu chí | BM3 dòng tiêu chí |
| Score | INTEGER | NOT NULL, `CHECK (Score BETWEEN 1 AND 5)` | điểm (Q5) | BM3 ô điểm 1–5 |

Index: `CriterionId` (`SurveyId` đứng đầu khóa chính nên đã có index).

Khóa ghép `(SurveyId, CriterionId)` chính là quy tắc "mỗi tiêu chí chấm một lần trên một phiếu". Các dòng chỉ được ghi khi phiếu chuyển sang Đã khảo sát, cùng giao dịch, và phải đủ mọi tiêu chí đang dùng (Q5, `SatisfactionSurvey.Complete`); hai điều này liên quan nhiều dòng nên Domain kiểm.

### 2.9 Quan hệ trong phân hệ

| Quan hệ | Bản số | UML | ON DELETE |
|---|---|---|---|
| `departments` – `employees` | 1 – 0..n | kết hợp | RESTRICT |
| `employees` – `tickets` (người được giao) | 0..1 – 0..n | kết hợp | RESTRICT |
| `employees` – `tickets` (người lập) | 1 – 0..n | kết hợp | RESTRICT |
| `tickets` – `ticket_logs` | 1 – 1..n | **hợp thành ◆** | **CASCADE** |
| `employees` – `ticket_logs` | 1 – 0..n | kết hợp | RESTRICT |
| `surveys` – `survey_answers` | 1 – 0..n (Chờ: 0; Đã khảo sát: bằng số tiêu chí đang dùng lúc ghi) | **hợp thành ◆** | **CASCADE** |
| `survey_criteria` – `survey_answers` | 1 – 0..n | kết hợp | RESTRICT |
| `employees` – `surveys` (người ghi) | 0..1 – 0..n | kết hợp | RESTRICT |

### 2.10 Đối chiếu với code hiện tại (v1)
Code Domain phần TV1 trong repo vẫn là v1 (lưu JSON); các bảng trên viết theo PLAN v2 mục 5.2 và Q1–Q6 (`04-quy-tac.md`). Phần code phải sửa ở P2 để khớp bảng:
- `EmployeeRole` có 2 giá trị (`Agent`, `Manager`) → 4 giá trị; thêm lớp `Administrator` (TV1), `Receptionist` (TV2); `Employee` thêm `IsActive`.
- `SupportTicket` thêm `CreatedById` và bỏ `UpdatedAt` (chốt 29/11, mục 5.4). Chờ chốt ở M6: chuyển `RoomId` từ `MaintenanceTicket` lên `SupportTicket` (kiểu `int?`, vì BM1 cho ghi phòng với mọi loại phiếu).
- `SatisfactionSurvey` v1 (thư mục `Customers/`, gắn `TicketId`, một điểm) viết lại theo bảng `surveys` + `survey_answers` trong thư mục `Surveys/`; thêm `TicketLog`, `SurveyCriterion`, `SurveyAnswer`.

## 3. Bảng phân hệ quan hệ khách hàng (12 bảng) [TV2]
Sơ đồ: `diagrams/erd-tv2.iuml`.

| Bảng | Loại | Lớp Domain | Ghi chú |
|---|---|---|---|
| `customers` | thực thể | `Customer` | |
| `interactions` | giao dịch | `Interaction` | nối sang TV1 (`TicketId`) |
| `room_types` | **danh mục** | `RoomType` | |
| `rooms` | thực thể | `Room` | TV1 trỏ tới (`tickets.RoomId`) |
| `bookings` | giao dịch | `Booking` | TV1 trỏ tới (`surveys.BookingId`) |
| `point_transactions` | giao dịch | `PointTransaction` | nối sang TV1 (`TicketId`) |
| `rewards` | **danh mục** | `Reward` | |
| `reward_redemptions` | **n–n** khách–quà, có thuộc tính | `RewardRedemption` | |
| `campaigns` | giao dịch | `Campaign` | |
| `campaign_targets` | **n–n** chương trình–khách, có thuộc tính | `CampaignTarget` | khóa ghép |
| `hotel_services` | **danh mục** | `HotelService` | dịch vụ khách sạn (giặt ủi, spa, ăn uống, đưa đón); thêm 07/12 |
| `service_usages` | **n–n** đặt phòng–dịch vụ, có thuộc tính | `ServiceUsage` | lượt khách dùng dịch vụ khi đang ở; thêm 07/12 |

### 3.1 Quy ước tên và kiểu (TV2 đề xuất, TV1 chốt khi viết khung `schema.sql`)
- **Tên:** bảng là danh từ số nhiều, `snake_case` (`room_types`); cột là `PascalCase` trùng tên thuộc tính C# (`RatePerNight`). Khóa chính `Id INTEGER PRIMARY KEY` (tự tăng), trừ bảng n–n mà mỗi cặp chỉ có một dòng (`campaign_targets`, `survey_answers`) thì dùng khóa ghép.
- **Kiểu SQLite:**
  - Tiền VND: `INTEGER` (đồng, không có phần lẻ; C# đọc thành `decimal`).
  - Ngày: `TEXT 'yyyy-MM-dd'`. Thời điểm: `TEXT 'yyyy-MM-dd HH:mm:ss'`.
  - Đúng/sai: `INTEGER` 0/1 có `CHECK`.
  - Trạng thái, hạng, lý do: `TEXT` có `CHECK (… IN (…))`, giá trị là tên hằng trong code (`GoldTier.TierName`, tên enum).
- **Khóa ngoại:** bật `PRAGMA foreign_keys = ON` mỗi kết nối; mỗi cột khóa ngoại có index. `ON DELETE` khớp UML: hợp thành (◆) → `CASCADE`; còn lại → `RESTRICT`.

### 3.2 Chi tiết cột và ràng buộc

**`customers`**

| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INTEGER | PK |
| FullName | TEXT | NOT NULL |
| Phone | TEXT | NOT NULL, UNIQUE, `CHECK (length(Phone) = 10)` |
| Email | TEXT | NOT NULL, UNIQUE |
| IdentityNumber | TEXT | NOT NULL, UNIQUE |
| Nationality | TEXT | NOT NULL |
| DateOfBirth | TEXT | NULL |
| MarketingConsent | INTEGER | NOT NULL DEFAULT 0, `CHECK (MarketingConsent IN (0, 1))` |
| Tier | TEXT | NOT NULL DEFAULT 'Standard', `CHECK (Tier IN ('Standard', 'Silver', 'Gold', 'VIP'))` |
| Notes | TEXT | NOT NULL DEFAULT '' |
| CreatedAt | TEXT | NOT NULL |

Định dạng chi tiết của Q7 (CCCD theo quốc tịch, email) kiểm ở Domain; CSDL chỉ giữ ràng buộc đơn giản làm lớp chặn thứ hai.

**`interactions`**

| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INTEGER | PK |
| CustomerId | INTEGER | NOT NULL, FK → `customers` RESTRICT |
| OccurredAt | TEXT | NOT NULL |
| Channel | TEXT | NOT NULL, `CHECK (Channel IN ('FrontDesk', 'Phone', 'Email', 'System'))` |
| Summary | TEXT | NOT NULL |
| EmployeeId | INTEGER | NULL, FK → `employees` RESTRICT; NULL = hệ thống tự ghi (observer); `CHECK ((Channel = 'System') = (EmployeeId IS NULL))`, khớp constructor `Interaction` |
| TicketId | INTEGER | NULL, FK → `tickets` RESTRICT; có khi tương tác do đóng phiếu yêu cầu (Q12) |

**`room_types`**: Id PK; Name TEXT NOT NULL UNIQUE; PricePerNight INTEGER NOT NULL `CHECK (> 0)`; Capacity INTEGER NOT NULL `CHECK (> 0)`.

**`rooms`**: Id PK; Number TEXT NOT NULL UNIQUE; Floor INTEGER NOT NULL `CHECK (> 0)`; RoomTypeId INTEGER NOT NULL FK → `room_types` RESTRICT.

**`bookings`**

| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INTEGER | PK |
| CustomerId | INTEGER | NOT NULL, FK → `customers` RESTRICT |
| RoomId | INTEGER | NOT NULL, FK → `rooms` RESTRICT |
| CheckInDate | TEXT | NOT NULL |
| CheckOutDate | TEXT | NOT NULL, `CHECK (CheckOutDate > CheckInDate)` |
| RatePerNight | INTEGER | NOT NULL, `CHECK (RatePerNight > 0)`; **thuộc tính lịch sử** |
| Status | TEXT | NOT NULL, `CHECK (Status IN ('Reserved', 'CheckedIn', 'CheckedOut', 'Cancelled'))` |
| CreatedById | INTEGER | NOT NULL, FK → `employees` RESTRICT |
| CreatedAt | TEXT | NOT NULL |
| CheckedInAt | TEXT | NULL; `CHECK ((Status IN ('CheckedIn', 'CheckedOut')) = (CheckedInAt IS NOT NULL))` |
| CheckedOutAt | TEXT | NULL; `CHECK ((Status = 'CheckedOut') = (CheckedOutAt IS NOT NULL))` |

So sánh ngày dạng `TEXT 'yyyy-MM-dd'` đúng theo thứ tự thời gian. Quy tắc "không trùng lịch" (Q8) liên quan nhiều dòng nên không viết được bằng `CHECK`; Domain kiểm tra trong cùng giao dịch với lệnh ghi.

**`point_transactions`**

| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INTEGER | PK |
| CustomerId | INTEGER | NOT NULL, FK → `customers` RESTRICT |
| Points | INTEGER | NOT NULL, `CHECK (Points <> 0)` |
| Reason | TEXT | NOT NULL, `CHECK (Reason IN ('Stay', 'Goodwill', 'Redemption'))` |
| BookingId | INTEGER | NULL, FK → `bookings` RESTRICT |
| TicketId | INTEGER | NULL, FK → `tickets` RESTRICT |
| RedemptionId | INTEGER | NULL, FK → `reward_redemptions` RESTRICT |
| CreatedAt | TEXT | NOT NULL |

Ràng buộc thêm, khớp với các hàm `For…` của `PointTransaction`:
```sql
CHECK (
     (Reason = 'Stay'       AND Points > 0 AND BookingId IS NOT NULL AND TicketId IS NULL     AND RedemptionId IS NULL)
  OR (Reason = 'Goodwill'   AND Points > 0 AND TicketId IS NOT NULL  AND BookingId IS NULL    AND RedemptionId IS NULL)
  OR (Reason = 'Redemption'                AND RedemptionId IS NOT NULL AND BookingId IS NULL AND TicketId IS NULL)
)
CREATE UNIQUE INDEX ux_points_stay     ON point_transactions(BookingId) WHERE Reason = 'Stay';      -- mỗi lần ở cộng điểm một lần (Q9)
CREATE UNIQUE INDEX ux_points_goodwill ON point_transactions(TicketId)  WHERE Reason = 'Goodwill';  -- mỗi phiếu yêu cầu một lần (Q12)
```

**`rewards`**: Id PK; Name TEXT NOT NULL UNIQUE; PointsCost INTEGER NOT NULL `CHECK (> 0)`; MinTier TEXT NOT NULL `CHECK (IN ('Standard', 'Silver', 'Gold', 'VIP'))`; Quantity INTEGER NOT NULL `CHECK (Quantity >= 0)` (Q10, chặn hai người cùng đổi món cuối); IsActive INTEGER NOT NULL `CHECK (IN (0, 1))`.

**`reward_redemptions`**

| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INTEGER | PK (khách đổi một món nhiều lần nên không dùng khóa ghép) |
| CustomerId | INTEGER | NOT NULL, FK → `customers` RESTRICT |
| RewardId | INTEGER | NOT NULL, FK → `rewards` RESTRICT |
| PointsSpent | INTEGER | NOT NULL, `CHECK (PointsSpent > 0)`; **thuộc tính lịch sử** |
| RedeemedAt | TEXT | NOT NULL |
| Status | TEXT | NOT NULL, `CHECK (Status IN ('Completed', 'Cancelled'))` |
| ProcessedById | INTEGER | NOT NULL, FK → `employees` RESTRICT |

**`campaigns`**: Id PK; Name TEXT NOT NULL; SegmentCode TEXT NOT NULL; Offer TEXT NOT NULL; StartDate TEXT NOT NULL; EndDate TEXT NOT NULL `CHECK (EndDate >= StartDate)`; CreatedById INTEGER NOT NULL FK → `employees` RESTRICT; CreatedAt TEXT NOT NULL.

`SegmentCode` không có khóa ngoại: phân khúc là lớp Strategy trong code (`ISegmentStrategy.Code`), không phải dữ liệu, nên không có bảng `segments`. Thêm phân khúc là thêm lớp, không thêm dòng.

**`campaign_targets`**

| Cột | Kiểu | Ràng buộc |
|---|---|---|
| CampaignId | INTEGER | PK (ghép), FK → `campaigns` **CASCADE** (hợp thành) |
| CustomerId | INTEGER | PK (ghép), FK → `customers` RESTRICT |
| Channel | TEXT | NOT NULL, `CHECK (Channel IN ('FrontDesk', 'Phone', 'Email', 'System'))` |
| SentAt | TEXT | NOT NULL |
| Response | TEXT | NULL, `CHECK (Response IN ('Interested', 'Booked', 'Declined'))` |
| RespondedAt | TEXT | NULL; `CHECK ((Response IS NULL) = (RespondedAt IS NULL))` |
| RecordedById | INTEGER | NULL, FK → `employees` RESTRICT; `CHECK ((Response IS NULL) = (RecordedById IS NULL))` |

Khóa ghép `(CampaignId, CustomerId)` chính là quy tắc "mỗi khách một lần trong một chương trình" (Q11), lớp chặn thứ hai sau `Campaign.AddTarget`.

**`hotel_services`** (danh mục dịch vụ khách sạn, thêm 07/12): Id PK; Name TEXT NOT NULL UNIQUE; Category TEXT NOT NULL (nhóm: Giặt ủi, Spa, Ăn uống, Đưa đón); Price INTEGER NOT NULL `CHECK (Price > 0)` (VND); IsActive INTEGER NOT NULL `CHECK (IsActive IN (0, 1))`. Dịch vụ cũ được tắt bằng `IsActive`, không xóa, vì `service_usages` còn trỏ tới.

**`service_usages`** (n–n đặt phòng–dịch vụ, có thuộc tính)

| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INTEGER | PK (một dịch vụ dùng nhiều lần trong một lần ở nên không dùng khóa ghép) |
| BookingId | INTEGER | NOT NULL, FK → `bookings` RESTRICT |
| ServiceId | INTEGER | NOT NULL, FK → `hotel_services` RESTRICT |
| Quantity | INTEGER | NOT NULL, `CHECK (Quantity > 0)` |
| UnitPrice | INTEGER | NOT NULL, `CHECK (UnitPrice > 0)`; **thuộc tính lịch sử** |
| UsedAt | TEXT | NOT NULL |
| RecordedById | INTEGER | NOT NULL, FK → `employees` RESTRICT |

Mỗi lượt dùng có đúng một nhân viên ghi nhận qua `service_usages.RecordedById`. Một nhân viên có thể ghi từ 0 đến nhiều lượt. Khóa ngoại này tham chiếu `employees.Id` và chặn xóa nhân viên đã ghi lượt dùng.

Chỉ thêm dòng, không sửa, không xóa. Quy tắc "chỉ ghi nhận cho khách đang ở" (Q14, `04-quy-tac.md`) nằm ở `HotelService.RecordUsage`; bảng chỉ giữ các CHECK của chính dòng.

### 3.3 Quan hệ trong phân hệ

| Quan hệ | Bản số | UML | ON DELETE |
|---|---|---|---|
| `customers` – `bookings`, `interactions`, `point_transactions`, `reward_redemptions`, `campaign_targets` | 1 – 0..n | kết hợp | RESTRICT (Q13) |
| `room_types` – `rooms` | 1 – 0..n | kết tập ◇ | RESTRICT |
| `rooms` – `bookings` | 1 – 0..n | kết hợp | RESTRICT |
| `rewards` – `reward_redemptions` | 1 – 0..n | kết hợp | RESTRICT |
| `bookings` – `service_usages` | 1 – 0..n | kết hợp | RESTRICT |
| `hotel_services` – `service_usages` | 1 – 0..n | kết hợp | RESTRICT |
| `campaigns` – `campaign_targets` | 1 – 1..n | **hợp thành ◆** | **CASCADE** |
| `bookings` – `point_transactions` (Lưu trú) | 1 – 0..1 | kết hợp | RESTRICT |
| `reward_redemptions` – `point_transactions` | 1 – 1..2 (trừ, hoàn) | kết hợp | RESTRICT |

### 3.4 Chuẩn hóa các bảng TV2
- **1NF:** mọi cột là giá trị đơn. Lịch sử tương tác, các lần ở, các giao dịch điểm, danh sách khách của chương trình đều tách thành bảng riêng, không gộp vào một cột của `customers`.
- **2NF:** chỉ `campaign_targets` có khóa ghép. `Channel`, `SentAt`, `Response`, `RespondedAt`, `RecordedById` phụ thuộc vào cả cặp (chương trình, khách), không phụ thuộc vào một nửa khóa.
- **3NF:**
  - Số đêm, thành tiền: không lưu, tính từ ngày và `RatePerNight`.
  - Số dư điểm, điểm đã tích: không lưu, tính bằng tổng `point_transactions`.
  - Tỷ lệ phản hồi của chương trình: không lưu, tính từ `campaign_targets`.
  - Loại phòng của booking: lấy qua `rooms`, không chép vào `bookings`.
- **Dữ liệu dẫn xuất được lưu có chủ đích: `customers.Tier`.**
  - Hạng tính được từ điểm đã tích, nhưng được lưu vì quy tắc "hạng không bao giờ hạ" (Q9). Nếu sau này đổi ngưỡng hạng, khách đã lên hạng vẫn giữ hạng; tức hạng là một sự kiện đã xảy ra, không chỉ là kết quả tính.
  - Ngoài ra, phân hệ TV1 hỏi hạng theo lô để tính SLA (`ICustomerDirectory`). Có cột `Tier` thì không phải tính tổng sổ điểm cho từng khách.
  - Cột chỉ được ghi ở một chỗ: `Customer.EarnPoints`, sau khi cộng điểm.

### 3.5 Quyết định đã chốt với TV1 (PR #3, 26/11)
1. **Xóa khách chỉ có trong chương trình chăm sóc.** Bản đầu của Q13 chỉ chặn khách có lưu trú hoặc phiếu yêu cầu. Khách chưa ở lần nào vẫn có thể nằm trong chương trình "Sinh nhật trong tháng". Khi xóa khách này, khóa ngoại `campaign_targets.CustomerId` (RESTRICT) sẽ chặn ở CSDL với một lỗi khó hiểu.
   - **Đã chốt:** mở rộng Q13 thành "không xóa khách đã có lưu trú, phiếu yêu cầu hoặc đã nằm trong chương trình chăm sóc" (`04-quy-tac.md` Q13), để Domain báo lỗi rõ ràng: `Customer.EnsureCanBeDeleted(hasStays, hasTickets, inCampaigns)`. Ngày 04/12 thêm tham số `hasInteractions`, vì khóa ngoại `interactions.CustomerId` cũng chặn theo cách đó.
   - **Cách đã loại:** dùng `CASCADE` cho cột này, vì như vậy làm mất số liệu của báo cáo R4.
2. **Quy ước kiểu dữ liệu ở mục 3.1** (tiền `INTEGER`, ngày `TEXT 'yyyy-MM-dd'`, thời điểm `TEXT 'yyyy-MM-dd HH:mm:ss'`, trạng thái `TEXT` + `CHECK`): TV1 đồng ý, áp dụng khi viết khung `schema.sql`.
3. **`point_transactions.Reason` chỉ có 3 giá trị** (`Stay`, `Goodwill`, `Redemption`), bỏ "Điều chỉnh" của PLAN 5.2, vì không UC, trang hay quyền nào cho phép chỉnh điểm tay. Hoàn điểm khi hủy lượt đổi dùng chung `Redemption` (dòng dương, cùng `RedemptionId` với dòng âm). Vì vậy R3 tính:
   - **Điểm đã tích** = `SUM(Points)` của các dòng `Stay` và `Goodwill`.
   - **Điểm đã đổi** = `SUM(PointsSpent)` của các lượt đổi chưa hủy trong `reward_redemptions`, lọc theo `RedeemedAt`. Không cộng ròng các dòng `Redemption` theo ngày ghi: kỳ chỉ chứa dòng hoàn điểm sẽ ra số âm (`10-kiem-thu.md` mục 5.5).

## 4. Khóa ngoại nối hai phân hệ [Chung – TV1 + TV2]

### Khóa đi từ bảng TV2 (TV2 vẽ trong `erd-tv2.iuml`)

| Khóa ngoại | Trỏ tới | NULL? | ON DELETE | Ý nghĩa |
|---|---|---|---|---|
| `interactions.TicketId` | `tickets` | có | RESTRICT | tương tác sinh ra khi đóng phiếu yêu cầu (Q12, L2) |
| `point_transactions.TicketId` | `tickets` | có | RESTRICT | dòng điểm thiện chí của phiếu yêu cầu (Q12, L2) |
| `interactions.EmployeeId`, `bookings.CreatedById`, `reward_redemptions.ProcessedById`, `campaigns.CreatedById`, `campaign_targets.RecordedById`, `service_usages.RecordedById` | `employees` | theo bảng ở mục 3.2 | RESTRICT | nhân viên đã làm (ghi người làm) |

Các khóa này chỉ tồn tại ở CSDL. Trong code, hai phân hệ vẫn chỉ giữ Id và nói chuyện qua interface; repository của TV2 không đọc bảng `tickets`, `employees`.

### Khóa đi từ bảng TV1
TV1 vẽ trong `erd-tv1.iuml` (khối `LINKS`).

| Khóa ngoại | Trỏ tới | NULL? | Bản số | ON DELETE | Ý nghĩa |
|---|---|---|---|---|---|
| `tickets.CustomerId` | `customers` | không | 1 – 0..n | RESTRICT | khách của phiếu. Hạng khách lấy qua `ICustomerDirectory` để nâng ưu tiên, tính hạn SLA (Q3, L1). Q13: không xóa khách có phiếu; `Customer.EnsureCanBeDeleted` báo lỗi trước (TV2 hỏi `ITicketQuery.HasAnyTicket`), khóa ngoại là lớp chặn thứ hai |
| `tickets.RoomId` | `rooms` | có; bắt buộc với phiếu sửa chữa | 0..1 – 0..n | RESTRICT | phòng của phiếu; phiếu sửa chữa phải đúng phòng khách đang ở (Q4, `IStayLookup`, L1) |
| `surveys.BookingId` | `bookings` | không; UNIQUE | 1 – 0..1 | RESTRICT | lần ở được khảo sát; phiếu Chờ tạo lúc trả phòng qua `ISurveyScheduler` (L3), trong giao dịch của TV2 |

- **Vì sao cả ba đều RESTRICT:** không có quan hệ hợp thành nào vượt ranh giới phân hệ. Nếu dùng CASCADE, một lệnh xóa ở bảng TV2 sẽ âm thầm xóa phiếu yêu cầu, nhật ký hoặc phiếu khảo sát mà service TV1 không hề biết, và R1, R2, R5 mất số liệu. Trong nghiệp vụ, khách có phiếu không bị xóa (Q13), booking chỉ đổi trạng thái (hủy) chứ không xóa, phòng đã có lưu trú cũng không xóa được (RESTRICT từ `bookings.RoomId` của TV2).
- **Không có khóa ghép `(CustomerId, RoomId)` → `bookings`:** phiếu không gắn với một booking cụ thể (khách phản ánh khi đã trả phòng, phiếu khiếu nại không cần phòng). "Khách đang ở phòng này" là điều kiện theo thời điểm, không phải quan hệ lưu trữ, nên kiểm bằng `IStayLookup` lúc lập phiếu.
- Như các khóa của TV2, ba khóa này chỉ tồn tại ở CSDL. Trong code, phân hệ TV1 chỉ giữ Id (`SupportTicket.CustomerId`, `RoomId`, `SatisfactionSurvey.BookingId`); repository TV1 không đọc bảng `customers`, `rooms`, `bookings`, thông tin của khách và phòng lấy qua interface ranh giới.

## 5. Chuẩn hóa 3NF [Chung – TV1]
Mục này nêu cách kiểm 3NF chung cho cả 19 bảng và chi tiết cho 7 bảng TV1. Chi tiết 12 bảng TV2 ở mục 3.4 và mục 6.

### 5.1 Ba dạng chuẩn dùng để kiểm
- **1NF:** mọi cột chứa một giá trị đơn; không có nhóm lặp.
- **2NF:** đạt 1NF, và mọi cột không khóa phụ thuộc vào **cả** khóa chính (chỉ cần xét bảng có khóa ghép).
- **3NF:** đạt 2NF, và không có cột không khóa nào phụ thuộc bắc cầu vào khóa chính (khóa → cột A → cột B, với A không phải khóa).
- Kiểm theo cách: với mỗi cột, hỏi "cột này là sự thật về cái gì?". Nếu là sự thật về một thứ khác khóa của bảng thì nó thuộc bảng khác.

### 5.2 1NF
- **Điểm từng tiêu chí** tách thành `survey_answers`, không để 5 cột `Score1` … `Score5` trong `surveys`. Năm cột là một nhóm lặp; thêm hoặc ngừng một tiêu chí sẽ phải sửa cấu trúc bảng, và tên tiêu chí bị "mã hóa" vào tên cột.
- **Lịch sử xử lý** tách thành `ticket_logs`, không ghi nối vào một cột văn bản của `tickets`. Một cột văn bản dài không lọc, đếm hay JOIN được (số bước xử lý, R1).
- Các bảng TV2: mục 3.4.

### 5.3 2NF
- Bảng TV1 có khóa ghép: `survey_answers (SurveyId, CriterionId)`. Cột duy nhất `Score` phụ thuộc vào cả cặp: cùng tiêu chí, phiếu khác điểm khác; cùng phiếu, tiêu chí khác điểm khác. Tên tiêu chí chỉ phụ thuộc `CriterionId` nên nằm ở `survey_criteria`; ngày khảo sát, người ghi chỉ phụ thuộc `SurveyId` nên nằm ở `surveys`.
- 6 bảng TV1 còn lại có khóa đơn `Id` nên đạt 2NF ngay khi đạt 1NF. Bảng TV2 có khóa ghép: `campaign_targets` (mục 3.4).

### 5.4 3NF: những gì không lưu
| Không lưu ở | Giá trị | Vì sao (phụ thuộc bắc cầu hoặc dẫn xuất) | Lấy từ đâu |
|---|---|---|---|
| `tickets` | tên, SĐT, hạng khách | `Id → CustomerId → tên…` | `customers` qua `ICustomerDirectory` |
| `tickets` | số phòng | `Id → RoomId → Number` | `rooms` qua `IStayLookup` |
| `tickets` | bộ phận xử lý, giờ chuẩn SLA, điểm thiện chí | `Id → Type → bộ phận…`; quy tắc của loại phiếu nằm trong lớp con | `HandlingDepartmentCode`, `BaseSlaHours`, `GoodwillPoints` |
| `tickets` | thời gian xử lý | tính từ `ResolvedAt − CreatedAt` | tính khi đọc (R1, `frm104`) |
| `tickets` | cờ trễ SLA | Q3: phiếu Mới, Đang xử lý so thời điểm hỏi với `DueAt`; phiếu Đã giải quyết, Đã đóng so `ResolvedAt` với `DueAt`. Kết quả đổi theo thời điểm hỏi nên không lưu được | `SupportTicket.IsOverdue(now)`, R1, R2 |
| `tickets` | số bước xử lý | đếm dòng nhật ký | `COUNT(ticket_logs)` |
| `tickets` | `UpdatedAt` (code v1 có; bỏ, chốt 29/11) | = thời điểm của dòng nhật ký mới nhất; không quy tắc, báo cáo hay trang nào dùng | `MAX(ticket_logs.At)` |
| `employees`, `ticket_logs` | tên phòng ban, tên nhân viên | `DepartmentId → Name`, `EmployeeId → FullName` | JOIN trong cùng phân hệ |
| `surveys` | điểm trung bình | tính từ các dòng điểm | `AVG(survey_answers.Score)` (R5, `ICustomerCareStats`) |
| `surveys` | `CustomerId` | xem mục 5.5 | `bookings.CustomerId` |

### 5.5 Vì sao `surveys` không lưu `CustomerId`
- Phiếu đã có `BookingId`, và mỗi booking thuộc đúng một khách (`bookings.CustomerId`). Thêm `surveys.CustomerId` nghĩa là sự thật "lần ở B là của khách C" được ghi ở hai nơi. Trong lược đồ chung, `SurveyId → BookingId → CustomerId` là phụ thuộc bắc cầu: khách là thuộc tính của lần ở, không phải của phiếu khảo sát.
- **Nói cho chính xác khi vấn đáp:** xét riêng bảng `surveys`, `BookingId` là NOT NULL + UNIQUE nên là một khóa ứng viên, do đó `BookingId → CustomerId` không làm riêng bảng này vi phạm định nghĩa 3NF. Cái sai là **dư thừa giữa hai bảng**: nếu Lễ tân sửa khách của một booking (chọn nhầm khách rồi sửa), `surveys.CustomerId` vẫn giữ khách cũ, và dashboard 360 (R5) tính điểm hài lòng cho sai người. SQLite không có CHECK nào giữ hai cột ở hai bảng bằng nhau; muốn giữ phải viết trigger, tức là thêm việc chỉ để chữa một thiết kế dư thừa.
- **Ranh giới phân hệ:** khách của một lần ở là dữ liệu của TV2. Lưu bản sao ở bảng TV1 là để TV1 giữ một sự thật của TV2. Khi cần điểm khảo sát theo khách, TV2 (đã biết các booking của khách) gửi danh sách `BookingId`, TV1 trả điểm trung bình theo từng booking: `ICustomerCareStats.GetSurveyAverages(bookingIds)` (`07-thiet-ke-lop.md` mục 6.2).
- **So với `tickets.CustomerId`:** phiếu yêu cầu thì phải lưu `CustomerId`, vì phiếu không gắn với một booking (`RoomId` có thể trống, khách có thể phản ánh sau khi đã trả phòng). Không có cột nào khác trong `tickets` suy ra được khách, nên `CustomerId` không dư thừa.

### 5.6 `ticket_logs`, `survey_answers` là quan hệ n–n có thuộc tính
Trên ERD khái niệm, một liên kết n–n giữa hai thực thể khi chuyển sang bảng trở thành một bảng trung gian có hai khóa ngoại. Liên kết có thuộc tính riêng (thuộc về cặp, không thuộc về bên nào) thì thuộc tính đó nằm ở bảng trung gian.

| Bảng | Hai thực thể | Vì sao là n–n | Thuộc tính của liên kết | Khóa chính |
|---|---|---|---|---|
| `ticket_logs` | `tickets` – `employees` | Một phiếu được nhiều nhân viên thao tác (Quản lý phân công, CSKH bắt đầu và giải quyết, Quản lý đóng). Một nhân viên thao tác trên nhiều phiếu. | `Action`, `FromState`, `ToState`, `Note`, `At`: mô tả **một lần thao tác** của một người trên một phiếu, không phải của phiếu hay của người | `Id` thay thế: cùng một cặp (phiếu, nhân viên) xuất hiện nhiều lần (CSKH bắt đầu rồi giải quyết; phiếu mở lại). Khóa ghép phải thêm `At`, và hai thao tác có thể cùng một giây. Cùng lý do với `reward_redemptions` của TV2 |
| `survey_answers` | `surveys` – `survey_criteria` | Một phiếu chấm nhiều tiêu chí. Một tiêu chí có mặt trên nhiều phiếu. | `Score`: điểm của **một tiêu chí trên một phiếu** | ghép `(SurveyId, CriterionId)`: mỗi cặp đúng một lần, khóa ghép chính là quy tắc |

- `ticket_logs` khác cột `tickets.AssignedAgentId`: `AssignedAgentId` là quan hệ 1–n "ai đang giữ phiếu bây giờ"; `ticket_logs` là quan hệ n–n "ai đã làm gì, lúc nào".
- Hai bảng này cùng với `reward_redemptions`, `campaign_targets`, `service_usages` của TV2 cho 5 bảng n–n có thuộc tính (mục 7).

### 5.7 Dữ liệu được lưu có chủ đích ở bảng TV1
Giống `customers.Tier` của TV2 (mục 3.4), một số cột của `tickets` trùng thông tin có ở nơi khác hoặc là kết quả tính toán. Chúng được giữ vì có quy tắc hoặc báo cáo cần, và chỉ một chỗ trong code được ghi.

| Cột | Trùng với / tính từ | Vì sao vẫn lưu | Ai ghi |
|---|---|---|---|
| `State` | `ToState` của dòng nhật ký mới nhất | trạng thái hiện tại là một phần của đối tượng `SupportTicket`: State pattern cần nó để biết thao tác nào hợp lệ (Q1). Danh sách, R1, R2 lọc theo trạng thái mà không phải tìm dòng nhật ký mới nhất của từng phiếu | các lớp `*State`; `TicketService` ghi dòng nhật ký trong cùng giao dịch |
| `ResolvedAt`, `ResolutionNote` | dòng nhật ký `Resolve` mới nhất | Q1 (mở lại trong `ReopenDays` ngày tính từ `ResolvedAt`), R1 (thời gian xử lý), R2 (trễ SLA) | `SupportTicket.RecordResolution` |
| `ClosedAt` | dòng nhật ký `Close` | R2, L2 | `SupportTicket.RecordClosure` |
| `Priority` | mức khách yêu cầu nâng theo hạng | lưu mức **đã nâng**: hạng khách đổi về sau thì mức của phiếu cũ không đổi | constructor `SupportTicket` (Q3) |
| `DueAt` | `CreatedAt`, `Type`, `Priority` và hệ số hạng của khách **lúc lập** | không suy lại được: hệ số hạng lúc lập không lưu, khách có thể đã lên hạng. Hạn SLA là lời hẹn với khách lúc nhận phản ánh, R1, R2 phải ra cùng một kết quả mỗi lần chạy. Cùng ý với thuộc tính lịch sử ở mục 6 (giá trị chốt lúc giao dịch, giữ nguyên dù dữ liệu gốc đổi); không phải phụ thuộc bắc cầu vì không cột nào trong dòng quyết định được nó | constructor `SupportTicket` (Q3) |

`UpdatedAt` thì không giữ (mục 5.4): nó cũng trùng nhật ký nhưng không quy tắc hay báo cáo nào đọc, nên lưu chỉ thêm một chỗ có thể lệch.

## 6. Thuộc tính lịch sử [TV2]
Thuộc tính lịch sử là giá trị được **chép** từ bảng khác vào lúc giao dịch xảy ra và giữ nguyên về sau, dù giá trị gốc thay đổi.

| Cột | Chép từ | Lúc | Vì sao không đọc thẳng giá trị gốc |
|---|---|---|---|
| `bookings.RatePerNight` | `room_types.PricePerNight` | đặt phòng | Giá phòng đổi theo mùa. Đọc giá hiện tại thì thành tiền, điểm đã cộng (Q9) và báo cáo chi tiêu (R3, R5) của các lần ở cũ đều sai. Biểu mẫu BM5 ghi đơn giá trên phiếu. |
| `service_usages.UnitPrice` | `hotel_services.Price` | ghi nhận dịch vụ | Giá dịch vụ đổi theo thời gian. Đọc giá hiện tại thì tiền dịch vụ của các lần ở cũ đổi theo, cùng lý do với `bookings.RatePerNight`. |
| `reward_redemptions.PointsSpent` | `rewards.PointsCost` | đổi quà | Quà có thể tăng hoặc giảm giá điểm. Đọc giá hiện tại thì không giải thích được số dư của khách, và khi hủy lượt đổi sẽ hoàn sai số điểm (Q10). Code chốt trong `Reward.Redeem`. |

**Đây không phải vi phạm 3NF.** 3NF cấm thuộc tính không khóa phụ thuộc bắc cầu vào khóa chính. `RatePerNight` phụ thuộc vào chính booking ("giá đã thỏa thuận cho lần đặt này"), không phụ thuộc vào `RoomId` → `RoomTypeId` → `PricePerNight`. Bằng chứng: cùng một phòng, hai booking ở hai thời điểm có thể có hai giá khác nhau. Phụ thuộc bắc cầu thì không thể như vậy.

## 7. Đối chiếu định mức (PLAN 5.10) [Chung – TV1]
Dòng "Bảng 3NF" của PLAN 5.10 và điều kiện xong M5 (`docs/tasks/v2-p1-analysis.md` mục 3.4).

| Hạng mục | Định mức N2 | TV1 | TV2 | Tổng | Đạt |
|---|---|---|---|---|---|
| Số bảng đạt 3NF | ≥ 11 | 7 | 12 | 19 | đạt |
| Bảng n–n có thuộc tính | ≥ 3 | 2: `ticket_logs`, `survey_answers` | 3: `reward_redemptions`, `campaign_targets`, `service_usages` | 5 | đạt |
| Khóa ngoại nối hai phân hệ | ≥ 2 | 3: `tickets.CustomerId`, `tickets.RoomId`, `surveys.BookingId` | 2: `interactions.TicketId`, `point_transactions.TicketId` | 5 (chưa tính 6 cột ghi người làm của TV2 trỏ về `employees`) | đạt |
| Tỷ lệ bảng danh mục | ≤ 40% | 2: `departments`, `survey_criteria` | 3: `room_types`, `rewards`, `hotel_services` | 5/19 ≈ 26% | đạt |
| Giá trị chốt lúc giao dịch | có giải thích | `tickets.DueAt`, `tickets.Priority` (mục 5.7) | `bookings.RatePerNight`, `reward_redemptions.PointsSpent`, `service_usages.UnitPrice` (thuộc tính lịch sử, mục 6) | 5 cột | đạt |
| Ràng buộc trong CSDL | PK, FK, UNIQUE, CHECK, ON DELETE theo UML, index cột khóa ngoại | mục 2 | mục 3.2, 3.3 | `PRAGMA foreign_keys = ON` mỗi kết nối | đạt (trên tài liệu) |
| ERD một ảnh tổng | có | `erd.puml`, `erd-tv1.iuml` | `erd-tv2.iuml` | `erd.png` (mục 1) | đạt |

Các phần còn lại của CSDL làm ở P2, không thuộc M5: `Database/schema.sql` (mỗi người viết bảng của mình theo mục 2 và 3), `Database/seed.sql` (≥ 150 dòng, 19 bảng, tháng 9–11/2026, PLAN 5.9).

# 07. Thiết kế lớp

Module M6 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.5). Sơ đồ: `diagrams/class.puml` (TV1) `!include` `class-common.iuml`, `class-tv1.iuml`, `class-tv2.iuml`; `diagrams/package.puml` (TV1).

## 1. Sơ đồ lớp tổng (ảnh) [Chung – TV1]
![Sơ đồ lớp tổng Hotel CRM v2](diagrams/class.png)

**Cách ghép.** `diagrams/class.puml` (TV1) ghép ba file, mỗi người chỉ sửa file của mình:

| File | Người vẽ | Nội dung |
|---|---|---|
| `class-common.iuml` | TV1 | `Person`, `Employee` + `Administrator`, `Manager`, `Agent`, `Department`, cây ngoại lệ, `IEntity`, `IClock`, `IUnitOfWork` (mục 2) |
| `class-tv1.iuml` | TV1 | phiếu yêu cầu, 4 trạng thái, khảo sát, 3 factory, 3 interface TV1 khai báo, service TV1 (mục 3) |
| `class-tv2.iuml` | TV2 | khách hàng, hạng, phòng, lưu trú, sổ điểm, quà, chương trình chăm sóc, `Receptionist`, phân khúc, service TV2 (mục 4) |

- `class-tv1.iuml` chia hai khối `!startsub`: `CLASSES` ghép **trước** file của TV2, `RELATIONS` ghép **sau**. Lý do: `TicketQuery`, `SurveyScheduler`, `CustomerCareStats` (TV1) cài 3 interface do TV2 khai báo trong `class-tv2.iuml`. Nếu quan hệ cài đặt đứng trước khai báo, PlantUML tự tạo 3 interface đó ở ngoài package của TV2.
- Xuất ảnh: `PLANTUML_LIMIT_SIZE=16384 java -jar tools/plantuml.jar -tpng docs/analysis/diagrams/class.puml`. Ảnh rộng 7561 px (bản 27/12); giới hạn mặc định của PlantUML là 4096 px, không nâng thì ảnh bị cắt mất phần bên phải.
- Nhãn trên lớp: «đã có» = code hiện tại đúng như vẽ; «sửa P2» = đã có code, P2 sửa thành như vẽ (chỗ sửa ghi ở mục 2.4, 3.3); «P2», «P3» = viết ở giai đoạn đó. Thành viên trên sơ đồ là thiết kế v2 chốt ở M6, không phải bản v1.
- Số lớp thực chất (có thuộc tính hoặc hành vi riêng, không tính enum, record, ngoại lệ): phần chung + TV1 là 33 lớp (`Person`, `Employee`, 3 vai trò, `Department`, `BusinessSettings`; `SupportTicket` + 3, `TicketState` + 4, `TicketLog`, `SatisfactionSurvey`, `SurveyAnswer`, `SurveyCriterion`; `TicketFactory` + 3; `TicketService`, `SurveyService`, `AuthService`, `EmployeeService`, `CustomerCareReportService`, `TicketQuery`, `SurveyScheduler`, `CustomerCareStats`, `EmployeeDirectory`; bản 16/12 vẽ thêm `AuthService`, `EmployeeService` và lớp tĩnh `PasswordHasher`). Cộng phần TV2, sơ đồ tổng vượt xa mức ≥20 lớp của điều kiện xong M6.

**Đủ 6 loại quan hệ** (ví dụ lấy ở phần chung và TV1):

| Quan hệ | Ký hiệu | Ví dụ | Trong code |
|---|---|---|---|
| Kế thừa | `A <\|-- B` | `SupportTicket` ← `ComplaintTicket`, `ServiceRequestTicket`, `MaintenanceTicket`; `TicketState` ← 4 trạng thái; `Employee` ← `Administrator`, `Manager`, `Agent`; `TicketFactory` ← 3 factory | lớp con override hàm trừu tượng (`BaseSlaHours`, `Close`, `CanAssign`, `Create`) |
| Cài đặt | `I <\|.. C` | `TicketQuery` cài `ITicketQuery`, `SurveyScheduler` cài `ISurveyScheduler`, `CustomerCareStats` cài `ICustomerCareStats` (3 interface của TV2); `SupportTicket`, `Person` cài `IEntity` | `class TicketQuery : ITicketQuery` |
| Kết hợp | `A --> B` | `SupportTicket` → `TicketState` (trạng thái hiện tại); `SupportTicket` → `Agent` (qua `AssignedAgentId`); `SurveyAnswer` → `SurveyCriterion`; `TicketService` → `ICustomerDirectory`, `IStayLookup`, `IUnitOfWork`, `IClock` | thuộc tính giữ đối tượng hoặc Id; giữa hai aggregate chỉ giữ Id (PLAN 5.6) |
| Kết tập | `A o-- B` | `SupportTicket` ◇— `ITicketObserver` | phiếu giữ danh sách observer, nhưng observer do `Program.cs` tạo, dùng chung cho mọi phiếu và vẫn sống khi phiếu bị bỏ |
| Hợp thành | `A *-- B` | `SupportTicket` ◆— `TicketLog`; `SatisfactionSurvey` ◆— `SurveyAnswer` | dòng con không có nghĩa khi không có cha; khóa ngoại `ON DELETE CASCADE` (`06-erd.md`) |
| Phụ thuộc | `A ..> B` | `ComplaintTicketFactory` ..> `ComplaintTicket` «create»; `TicketState` ..> `SupportTicket` (tham số); `Employee` ..> `AuthorizationException` «throw»; `AuthService` ..> `PasswordHasher` (gọi hàm static) | chỉ dùng trong thân hàm hoặc tham số, không giữ lại |

## 2. Lớp phần chung [Chung – TV1]
Sơ đồ: `diagrams/class-common.iuml`. Phần chung do TV1 viết; `Receptionist` là lớp con của `Employee` nhưng do TV2 viết (mục 4).

### 2.1 Danh sách lớp
| Lớp | Thư mục | Vai trò | Hành vi chính | Code |
|---|---|---|---|---|
| `Person` (abstract) | `Domain/Common` | lớp cha của nhân viên và khách: họ tên, SĐT, email | kiểm họ tên không rỗng, SĐT 10 số bắt đầu bằng 0, email hợp lệ; `ChangeContact` kiểm hết rồi mới gán | đã có |
| `Employee` (abstract) | `Domain/Staff` (chuyển từ `Domain/Common` ở P2, mục 2.4) | nhân viên đăng nhập được: tài khoản, mật khẩu băm + muối, phòng ban, đang hoạt động | 13 hàm quyền `Can…()` trừu tượng (mục 2.2) và 13 hàm `EnsureCan…()` viết một lần ở lớp cha; tài khoản (F1.1, F1.2): `EnsureLoginValid(account, passwordMatches)` và `EnsureValidNewPassword(password)` (tĩnh), `ChangePassword`, `WithChangedPassword` (đổi trên bản sao, `actor` của request giữ nguyên), `SetActive(isActive, actorId)` (không tự khóa mình), `EnsureUsernameFree(sameUsername)`, `EnsureContactFree(phoneTaken, emailTaken)`, `EnsureCanChangeRoleTo(newRole, activeTicketCount, actorId)` | sửa P2 |
| `Administrator`, `Manager`, `Agent` | `Domain/Staff` | 3 vai trò của TV1 (vai trò thứ 4 `Receptionist` của TV2) | trả `true`/`false` cho từng quyền; `Agent` thêm `CanTake`/`EnsureCanTake` (Q2: còn dưới `MaxActiveTickets`) | `Manager`, `Agent` đã có; `Administrator` P2 |
| `Department` | `Domain/Staff` | phòng ban: mã (`GUEST`, `HOUSE`, `ENG`), tên | kiểm mã, tên không rỗng; `Rename(name)` (mã không đổi được vì phiếu chọn phòng ban theo mã); `EnsureUnique(sameCode, sameName)`; `PickAssignee`/`FindAssignee(agents, activeCounts, maxActive, holderId)` chọn nhân viên CSKH ít phiếu nhất cho phân công tự động (Q2) | sửa P2 |
| enum `EmployeeRole` | `Domain/Staff` | giá trị cột `employees.Role`; DAL đọc để dựng đúng lớp con | | sửa P2 (thêm `Administrator`, `Receptionist`) |
| `BusinessSettings` | `Domain/Common` | `MaxActiveTickets` (5), `ReopenDays` (7), đọc từ `appsettings.json` một lần ở `Program.cs` rồi truyền qua constructor | kiểm > 0 | đã có |
| `DomainException` (abstract) + `ValidationException`, `BusinessRuleException`, `AuthorizationException` | `Domain/Common` | lỗi người dùng tự sửa được; thông báo tiếng Việt hiện thẳng lên trang (`04-quy-tac.md` mục 2) | | 3 lớp đầu đã có; `AuthorizationException` P2 |
| `DataAccessException` | `Domain/Common` | DAL bọc `SqliteException`; kế thừa thẳng `Exception` vì người dùng không tự sửa được | | P2 |
| `IEntity` | `Domain/Interfaces` | mọi thực thể có `Id` | | đã có |
| `IClock` | `Domain/Interfaces` | "bây giờ" cho Domain và service; test dùng `FixedClock` | mục 6.1 | P2 |
| `IUnitOfWork` | `Domain/Interfaces` | một connection + một transaction cho cả thao tác; L2, L3 | mục 6.1 | P2 |

**Chốt `DataAccessException` ở `Domain/Common`** (đề xuất ở `04-quy-tac.md` mục 2.3, chốt tại M6): DAL ném, `ErrorHandler` (GUI) bắt. GUI chỉ được tham chiếu DAL để khởi tạo trong `Program.cs`, nên lớp ngoại lệ phải nằm ở project mà mọi tầng đều thấy: Domain.

### 2.2 Hàm quyền của `Employee` (hợp đồng với `Receptionist` của TV2)
Trả lời câu hỏi mở ở mục 4.3 của TV2. Tên hàm theo ma trận quyền `04-quy-tac.md` mục 1.2. Cột "Lễ tân" là giá trị `Receptionist` (TV2) phải trả theo ma trận; TV2 viết lớp đó.

| Hàm (trừu tượng ở `Employee`) | Admin | Quản lý | Lễ tân | CSKH (`Agent`) | Service gọi `EnsureCan…` |
|---|---|---|---|---|---|
| `CanManageStaff()` | true | false | false | false | `EmployeeService` (thêm, sửa, khóa) |
| `CanViewStaff()` | true | true | false | false | `EmployeeService` (danh sách) |
| `CanManageCatalogs()` | true | false | false | false | dịch vụ danh mục phòng, quà (TV2) |
| `CanEditCustomers()` | true | true | true | false | `CustomerService` (TV2) |
| `CanDeleteCustomers()` | true | true | false | false | `CustomerService` (TV2) |
| `CanManageStays()` | true | true | true | false | `StayService` (TV2) |
| `CanRedeemRewards()` | true | true | true | false | `LoyaltyService` (TV2) |
| `CanCreateCampaigns()` | true | true | false | false | `CampaignService` (TV2) |
| `CanAssign()` | true | true | false | false | `TicketService.AutoAssign`, `AssignManually` |
| `CanClose()` | true | true | false | false | `TicketService.Close` |
| `CanReopen()` | true | true | false | false | `TicketService.Reopen` |
| `CanWorkOn(int? assignedAgentId)` | true | false | false | `assignedAgentId == Id` | `TicketService.Start`, `Resolve` |
| `CanViewReports()` | true | true | false | false | `CustomerCareReportService` (TV1), `CustomerReportService`, `DashboardService` (TV2) |

- `EnsureCan…()` không ảo, viết một lần ở `Employee`: gọi `Can…()`, sai thì ném `AuthorizationException` với câu ở `04-quy-tac.md` mục 1.2. Lớp con chỉ trả lời `Can…()`, không tự ném.
- Lập phiếu yêu cầu, ghi khảo sát, ghi phản hồi chương trình chăm sóc: mọi vai trò làm được, nên không có hàm quyền (thêm một hàm luôn trả `true` là code chết).
- Trang hỏi cùng các hàm `Can…()` để ẩn nút và lọc menu, nên bảng quyền chỉ viết một lần, trong Domain.
- Thêm quyền mới = thêm một hàm trừu tượng; trình biên dịch bắt cả 4 lớp con trả lời, kể cả `Receptionist`. Vì vậy đổi bảng này phải qua PR có cả hai duyệt (ghi ở biên bản 6.3).

### 2.3 Thứ tự kiểm trong một thao tác
Quyền (`actor.EnsureCan…()`, trước khi mở transaction; riêng `TicketService.Start`, `Resolve` nạp phiếu trước vì quyền phụ thuộc người được giao) → tra cứu (repository, interface của phân hệ kia) → quy tắc ở lớp Domain (`ValidationException`, `BusinessRuleException`) → ghi CSDL (`DataAccessException`). Chi tiết ở `04-quy-tac.md` mục 1.3, 2.2.

### 2.4 Chỗ code hiện tại khác thiết kế (phần chung, sửa ở P2)
| Code hiện tại (v1) | Thiết kế v2 | Căn cứ |
|---|---|---|
| `EmployeeRole` có 2 giá trị; chỉ có `Agent`, `Manager`; `Employee` có 3 hàm quyền phiếu | 4 giá trị, thêm `Administrator` (TV1) và `Receptionist` (TV2); 13 hàm quyền; thêm `IsActive` | PLAN 4.1, `04-quy-tac.md` mục 1 |
| `EnsureCanAssign`, `EnsureCanClose`, `EnsureCanReopen` ném `BusinessRuleException`, câu tiếng Anh | ném `AuthorizationException`, câu tiếng Việt | `04-quy-tac.md` mục 1.2, 2.1 |
| Chưa có `AuthorizationException`, `DataAccessException` | thêm, cả hai ở `Domain/Common` | mục 2.1 |
| `Department.Agents` + `AddAgent` (constructor của `Agent` tự thêm mình vào danh sách của phòng ban, kiểu giữ hết trong bộ nhớ của v1) | bỏ; trang `frm101_dm_staff` lấy nhân viên theo phòng ban bằng một truy vấn | PLAN 5.6: repository đọc CSDL khi cần |
| `IRepository<T>` chung (`GetAll`, `NextId`) và `RepositoryExtensions.GetRequired` (ném "X does not exist") | mỗi aggregate một interface repository, khai báo trong thư mục Domain của người giữ bảng (ví dụ `Domain/Tickets/ITicketRepository`), Id do SQLite cấp; service tự ném "Không tìm thấy phiếu yêu cầu 99." | PLAN 5.6; `04-quy-tac.md` mục 2.2 (thông báo phải nêu tên đối tượng). Chữ ký chốt khi TV1 đưa repository mẫu lên (trước 2/12). Thứ tự (chốt với TV2 ở review PR #15): TV1 đưa repository mẫu lên và báo TV2 → TV2 chuyển `CustomerDirectory`, `StayLookup`, hai observer và dữ liệu mẫu của các trang sang interface repository mới → TV1 mới bỏ `IRepository<T>`, `RepositoryExtensions` |
| Thông báo lỗi của `Person`, `Employee`, `BusinessSettings` tiếng Anh | tiếng Việt | CLAUDE.md, mục Ngôn ngữ |
| `Employee`, `EmployeeRole` nằm ở `Domain/Common`, còn `Agent`, `Manager`, `Department` ở `Domain/Staff`: hai thư mục tham chiếu lẫn nhau (`Employee` → `Department`, `Agent` → `Employee`) | chuyển `Employee`, `EmployeeRole` sang `Domain/Staff` ở P2 để hết vòng giữa hai thư mục; tới lúc đó package diagram gộp `Common` + `Staff` thành một module "Chung" nên không có vòng giữa các module (mục 5) | **đã chốt** (TV2 đồng ý ở review PR #15, 29/11): chuyển `Employee`, `EmployeeRole` sang `Domain/Staff` ở P2; TV2 sửa `using` trong `Receptionist`. Đã làm ở P2-M4 |

**"Không tìm thấy" là lỗi service tự ném** (chốt với TV2 ở review PR #15; hai ngoại lệ có sau đó ghi ở cuối đoạn). Quy tắc chung vẫn là service tra cứu, lớp Domain quyết định. Nhưng khi Id không có trong CSDL thì không có đối tượng Domain nào để hỏi, nên service (hoặc lớp cài interface ranh giới, ví dụ `CustomerDirectory.GetSummary`) ném `BusinessRuleException` "Không tìm thấy <đối tượng> <mã>.". `CLAUDE.md` (mục Kiến trúc) ghi thêm ngoại lệ này. Hai chỗ khác service cũng tự ném: `StayService.EnsurePointCapacity` (hạn mức điểm, tính trên mọi lượt đang ở của khách, mục 4) và `EmployeeService` khi vai trò gửi lên không có trong enum (`ValidationException` "Cần chọn vai trò.").

## 3. Lớp phân hệ CSKH [TV1]
Sơ đồ: `diagrams/class-tv1.iuml`. Phân hệ CSKH gồm hai cụm: phiếu yêu cầu (Q1–Q4, UC02–UC04) và khảo sát hài lòng (Q5, UC05).

### 3.1 Lớp Domain
| Lớp | Vai trò | Hành vi chính (quy tắc nào) | Code |
|---|---|---|---|
| `SupportTicket` (abstract) | phiếu yêu cầu; Context của mẫu State; Subject của mẫu Observer; `RoomId : int?` dùng chung cho mọi loại (BM1 cho ghi phòng với mọi loại phiếu) | constructor nâng mức ưu tiên theo hạng và tính hạn SLA (Q3); `AssignTo(agent, activeCount, maxActive)` (Q2); `Start`, `Resolve`, `Close`, `Reopen` chuyển cho trạng thái hiện tại (Q1); `IsOverdue(now)` (Q3); `Validate(roomInActiveStay)` ảo (Q4); `Attach` + `MoveTo` phát sự kiện (L2) | sửa P2 |
| `ComplaintTicket`, `ServiceRequestTicket`, `MaintenanceTicket` | 3 loại phiếu | override `BaseSlaHours` (24, 8, 12), `HandlingDepartmentCode` (`GUEST`, `HOUSE`, `ENG`), `GoodwillPoints` (khiếu nại 50, còn lại 10), `Validate` (khiếu nại phải có mô tả; sửa chữa phải đúng phòng khách đang ở); constructor của `MaintenanceTicket` bắt buộc có `RoomId`, hai loại kia để trống được và không kiểm Q4 | `ComplaintTicket`, `ServiceRequestTicket` đã có; `MaintenanceTicket` sửa P2 (`RoomId` lên lớp cha) |
| `TicketState` (abstract) + `OpenState`, `InProgressState`, `ResolvedState`, `ClosedState` | trạng thái của phiếu (mẫu State, mục 7.1) | lớp cha từ chối mọi thao tác bằng `BusinessRuleException`; mỗi lớp con chỉ override thao tác hợp lệ; `IsActive` (tính tải Q2), `IsClosed`, `DisplayName` (Mới, Đang xử lý, Đã giải quyết, Đã đóng); `FromName(name)` tra bảng 4 trạng thái theo hằng `StateName` khi DAL đọc cột `State` | sửa P2 |
| `TicketLog` + enum `TicketAction` | một dòng nhật ký xử lý (BM2) | constructor kiểm: giải quyết phải có ghi chú; dòng Lập không có trạng thái trước (`06-erd.md` mục 2.5) | P2 |
| enum `TicketPriority` | Thấp, Trung bình, Cao, Khẩn | | đã có |
| `SatisfactionSurvey` | phiếu khảo sát của một lưu trú (BM3); gốc của nhóm, giữ các `SurveyAnswer` | `EnsureNoSurveyYet(bookingId, hasSurvey)` và `CreatePending(bookingId, createdAt)` (L3, `SurveyScheduler` gọi); `Complete(answers, activeCriteria, comment, recordedById, now)` kiểm hết rồi mới gán: còn Chờ, đủ mọi tiêu chí đang dùng, không tiêu chí lạ hay chấm hai lần, điểm 1–5 (Q5); `AverageScore` tính khi đọc, không lưu | P2 (viết lại) |
| `SurveyAnswer` | điểm một tiêu chí: `CriterionId`, `Score` | | P2 |
| `SurveyCriterion` | tiêu chí khảo sát (danh mục): tên, đang dùng | | P2 |
| enum `SurveyStatus` | Chờ (`Pending`), Đã khảo sát (`Completed`) | | P2 |

### 3.2 Lớp BLL
| Lớp | Vai trò | Hàm public (tên chốt ở M6) | Phụ thuộc (qua constructor) |
|---|---|---|---|
| `TicketService` | UC02 lập phiếu, UC03 tra cứu & phân công, UC04 xử lý | `CreateTicket(actor, NewTicketRequest request) : int` (record `NewTicketRequest(TypeKey, CustomerId, RoomId, Title, Description, Priority)` ở BLL, trang chép từ InputModel sang), `FindCustomers(keyword)` (bọc `ICustomerDirectory.Search`), `Search(actor, filter, page) : TicketSearchResult<TicketRow>` (`page` là `PageRequest` của bảng dùng chung: số trang, cỡ trang, khóa và chiều sắp xếp), `GetDetail(actor, ticketId)`, `GetTodoList(actor) : IReadOnlyList<TodoTicketRow>`, `GetHomeStats(actor)` (frm001), `AutoAssign(actor, ticketId)`, `AssignManually(actor, ticketId, agentId)`, `Start(actor, ticketId)`, `Resolve(actor, ticketId, note)`, `Close(actor, ticketId)`, `Reopen(actor, ticketId, agentId, reason)`. Thêm ở P3-M9 (05/12, TV1 duyệt) cho frm102, frm103: `GetTicketTypes() : IReadOnlyList<TicketFactory>`, `GetActiveRooms(customerId)` (bọc `IStayLookup.GetActiveRooms`), `GetCustomer(customerId)` (bọc `ICustomerDirectory.GetSummary`; giữ khách đã chọn khi ô tìm bị xóa, thêm 08/12 theo review PR #84), `PreviewDueAt(typeKey, customerId, priority) : DueAtPreview` (Q3 bằng hai hàm tĩnh `SupportTicket.RaisePriority`, `SupportTicket.CalculateDueAt(createdAt, baseSlaHours, priority, slaFactor)` mà constructor phiếu cũng gọi; `TicketFactory.BaseSlaHours`), `GetAgentLoads()`; `TicketDetail` thêm `ReopenDeadline` (`SupportTicket.ReopenDeadline(reopenDays)`, `ResolvedState` cũng dùng). Thêm 23/12 cho frm103: `GetLockedHolders()` (người đã khóa mà còn giữ phiếu; `GetAgentLoads` không trả họ vì không giao thêm được). Thêm ở P4-M6 (PR #104) cho frm104: `PreviewAutoAssign(actor, ticketId) : AutoAssignPreview` (record ở BLL: tên phòng ban xử lý, tên nhân viên sẽ nhận hoặc null), chọn bằng `Department.FindAssignee(agents, activeCounts, maxActive, holderId)`, hàm mà `PickAssignee` cũng gọi rồi ném `BusinessRuleException` khi trả null | repository phiếu, nhật ký, nhân viên; danh sách `TicketFactory`; danh sách `ITicketObserver`; `ICustomerDirectory`, `IStayLookup`; `IUnitOfWork`, `IClock`, `BusinessSettings` |
| `SurveyService` | UC05 ghi khảo sát | `GetPending(actor, filter) : IReadOnlyList<SurveyRow>` (danh sách frm105, cả phiếu đã khảo sát khi bộ lọc chọn; không phân trang), `GetHomeStats(actor)` (frm001), `Complete(actor, surveyId, answers, comment)`. Thêm ở P3-M10 (06/12, TV1 duyệt): `GetDetail(actor, surveyId) : SurveyDetail` (frm105 `?id=`; record `SurveyDetail(Survey, Stay, TierName, CustomerPhone, Criteria, RecorderName)` ở `Domain/Surveys`) | repository khảo sát, tiêu chí; `IStayLookup` (khách, phòng, ngày của cả trang, theo lô); `ICustomerDirectory` (hạng, trang chi tiết); repository nhân viên (tên người ghi); `IUnitOfWork`, `IClock` |
| `AuthService`, `EmployeeService` | đăng nhập cookie, nạp `actor`; UC01 nhân viên, phòng ban | `AuthService.Login(username, password)`, `ChangePassword(actor, currentPassword, newPassword)`; `EmployeeService.GetDepartments(actor)`, `GetEmployees(actor, departmentId) : DepartmentStaff`, `SaveDepartment(actor, id, code, name) : Department`, `SaveEmployee(actor, EmployeeDraft draft) : int`, `SetActive(actor, employeeId, isActive) : Employee` | repository nhân viên, phòng ban (đổi mật khẩu ghi bằng `IEmployeeRepository.TryUpdatePassword`: chỉ sửa mật khẩu băm và muối, khi tài khoản còn hoạt động và mật khẩu chưa bị ai đổi; PR #150); `PasswordHasher` |
| `CustomerCareReportService` | R1, R2, xuất Excel | `GetAgentPerformance(actor, from, to) : IReadOnlyList<AgentPerformanceRow>` (R1), `GetTicketSla(actor, from, to) : TicketSlaReport` (R2: `ByType`, `ByMonth`, `ByTier`, `Total`, mỗi dòng `SlaGroupRow` giữ 4 số đếm) | `ICustomerCareReportQuery` (`Domain/Tickets`, DAL `CustomerCareReportQuery`: `GetAgentPerformance`, `GetSlaCounts` một truy vấn theo loại × tháng lập × khách); `ICustomerDirectory.GetSummaries` (hạng theo lô cho R2); danh sách `TicketFactory` (tên, thứ tự loại); `IClock`. Trang gọi `IReportExporter` (TV2) |
| `TicketFactory` (abstract) + 3 factory | Factory Method (mục 7.1) | `TypeKey`, `DisplayName`, `HandlingDepartmentCode`, `BaseSlaHours`, `Create(...)`, `Restore(snapshot)`; tĩnh `Find(factories, typeKey)` (loại lạ → `BusinessRuleException`); `RequiresDescription`, `RequiresRoom` (mặc định false; `ComplaintTicketFactory`, `MaintenanceTicketFactory` override thành true; frm102 đánh dấu "(bắt buộc)" và báo lỗi cạnh ô, thêm P4-M6) | – |
| `TicketQuery` | cài `ITicketQuery` cho TV2 (L4, L5, hồ sơ 360) | 3 hàm ở mục 6.2 | truy vấn trên `tickets` |
| `SurveyScheduler` | cài `ISurveyScheduler` cho TV2 (L3) | `ScheduleFor(bookingId, checkedOutAt)` | repository khảo sát |
| `CustomerCareStats` | cài `ICustomerCareStats` cho TV2 (L6) | `GetTicketCounts`, `GetSurveyAverages` | truy vấn trên `tickets`, `surveys`, `survey_answers` |
| `EmployeeDirectory` | cài `IEmployeeDirectory` cho TV2 (cột "Nhân viên" của `frm201`, "Người ghi" của `frm206`) | `GetNames(employeeIds)` | một truy vấn trên `employees` |

- Hàm bị giới hạn vai trò nhận `Employee actor` và gọi `actor.EnsureCan…()` ở dòng đầu; `Start`, `Resolve` nạp phiếu rồi mới kiểm (Q6, `04-quy-tac.md` mục 1.3). Thời điểm lấy từ `IClock` bên trong service, trang không truyền `now`.
- Record của các danh sách khai báo ở Domain: `Domain/Tickets` có `TicketFilter`, `TicketMatch` (repository trả: phiếu + tên người được giao), `TicketRow` (service trả: thêm loại, khách, số phòng), `TicketSearchResult<TRow>` (một trang + số phiếu trễ trong mọi phiếu khớp lọc), `TodoTicketRow` + `TodoReason`; `Domain/Surveys` có `SurveyFilter`, `SurveyRow`.
- Service tra cứu, lớp Domain quyết định: `TicketService.Reopen` đếm số phiếu đang mở của người được chọn rồi truyền vào `SupportTicket.Reopen(now, reopenDays, agent, activeCount, maxActive)`; `TicketService.CreateTicket` hỏi `IStayLookup.IsRoomInActiveStay` rồi truyền kết quả vào `ticket.Validate(...)`.
- Mỗi thao tác chạy trong một `IUnitOfWork.Execute`: nạp lại phiếu, gắn observer, gọi hàm Domain, lưu phiếu, ghi một dòng `TicketLog`. Đóng phiếu (L2) là một transaction cả phần của TV2.

### 3.3 Chỗ code hiện tại khác thiết kế (phân hệ CSKH, sửa ở P2–P3)
| Code hiện tại (v1) | Thiết kế v2 | Căn cứ |
|---|---|---|
| `SupportTicket.AssignedAgent : Agent?` (giữ cả đối tượng) | `AssignedAgentId : int?`; `AssignTo` vẫn nhận `Agent` để gọi `EnsureCanTake` | PLAN 5.6 (giữa các aggregate tham chiếu bằng Id); `04-quy-tac.md` Q6 `EnsureCanWorkOn(assignedAgentId)` |
| `SupportTicket.EnsureAssignedTo(actor)` ném `BusinessRuleException` | bỏ; service gọi `actor.EnsureCanWorkOn(ticket.AssignedAgentId)`, ném `AuthorizationException`, Admin được miễn | `04-quy-tac.md` Q6; `03-use-case.md` UC04 E1 |
| `Reopen(now, reopenDays)`: giữ người cũ, không xét tải | `Reopen(now, reopenDays, agent, activeCount, maxActive)` | `04-quy-tac.md` Q1, Q2 |
| `IsOverdue` dùng `(ResolvedAt ?? now) > DueAt` | xét theo trạng thái hiện tại (phiếu mở lại đang trễ thì là trễ) | `04-quy-tac.md` Q3 |
| có `UpdatedAt`; `ResolvedState.Reopen` lấy `ResolvedAt ?? UpdatedAt` | bỏ `UpdatedAt`: bảng `tickets` không có cột này (bản M5); phiếu ở Đã giải quyết luôn có `ResolvedAt`; mốc thời gian từng thao tác nằm ở `ticket_logs.At` | `06-erd.md` mục 2.4, 2.10 (PR #13); `04-quy-tac.md` Q1 (PR #12, đã bỏ `UpdatedAt` khỏi hậu điều kiện) |
| không có `CreatedById` | thêm (người lập phiếu) | PLAN 5.2 |
| `TicketState` không có tên tiếng Việt; `FromName` dùng `switch` | thêm `DisplayName` (cho thông báo Q1 và `CustomerTicket.StateName`); `switch` của `FromName` và `TicketMapper` thay bằng bảng đăng ký | PLAN 5.4 |
| `TicketFactory.Create(id, …)`, chỉ có `Create` | thêm `TypeKey`, `DisplayName` (danh sách loại trên `frm102`), `Restore(snapshot)` (DAL dựng lại đúng lớp con từ cột `Type`); bỏ tham số `id` (SQLite cấp); `createdById` thay cho `id` | PLAN 5.4; `06-erd.md` mục 2.1 (`tickets.Type` không CHECK) |
| `MaintenanceTicket.RoomId : int` (chỉ phiếu sửa chữa có phòng) | `SupportTicket.RoomId : int?` cho mọi loại; `MaintenanceTicket` bắt buộc khác null, vẫn kiểm Q4 ở `Validate` | khớp cột `tickets.RoomId` NULL (`06-erd.md` mục 2.4); `04-quy-tac.md` Q4 (hai loại kia không bắt buộc chọn phòng); câu hỏi M5 để lại ở `06-erd.md` mục 2.10, chốt 29/11 |
| `TicketService.CreateTicket(actor, typeKey, customerId, …)` nhiều tham số rời | `CreateTicket(actor, NewTicketRequest request)` | giữ tên của code v1 và `04-quy-tac.md` Q3, Q4; `09-giao-dien.md` (PR #14) đang ghi `Create(actor, input)`, sửa theo tên này |
| `TicketSnapshot` `internal`, không có `RoomId` | `public` + `RoomId`, vì `TicketFactory.Restore` (BLL) và repository (DAL) cần dựng phiếu | mục 7.1 |
| `ITicketObserver.OnStateChanged(SupportTicket, TicketState, TicketState)` | `OnStateChanged(TicketStateChange change)` | đề xuất (b) của TV2, mục 6.1 |
| `ITicketQuery` v1 trả `SupportTicket` (`GetByCustomer`, `GetAll`) | bản của TV2 ở mục 6.2: chỉ Id, bool và record nhỏ | đề xuất (a), (d) của TV2 |
| `SatisfactionSurvey` ở `Domain/Customers`, theo phiếu yêu cầu, một điểm, `EnsureAllowed` chưa viết (`NotImplementedException`) | xoá, viết lại ở `Domain/Surveys` theo lưu trú, chấm theo tiêu chí | PLAN 5.2, 5.5; `04-quy-tac.md` Q5 |
| `TicketService` nhận `now` từ trang | lấy từ `IClock` | PLAN 5.6 |
| 3 strategy phân công (`Assignment/`) | bỏ; một quy tắc phân công cố định ở `Department.PickAssignee`, `TicketService.AutoAssign` gọi | PLAN 3.1 việc 2; `04-quy-tac.md` Q2 |

## 4. Lớp phân hệ quan hệ khách hàng [TV2]
Sơ đồ [lớp TV2](diagrams/class-tv2.iuml) dùng `+` cho thành viên public và `~` cho internal. Tham số theo thứ tự khai báo trong C#. Các hàm `Restore` dựng lại trạng thái đã lưu. Chẳng hạn, `Booking.Restore` giữ đơn giá và mốc nhận, trả phòng của lượt cũ.

Trong `Domain.Hotel`, `HotelService` giữ giá danh mục. Khi ghi nhận dịch vụ (F6.3, Q14), `HotelService.RecordUsage` kiểm tra trạng thái lưu trú và dịch vụ rồi tạo `ServiceUsage`. Constructor của `ServiceUsage` kiểm tra số lượng và giữ đơn giá, thời điểm, mã nhân viên. `Total` bằng `Quantity × UnitPrice`.

### 4.1 Lớp Domain
| Lớp | Vai trò | Hành vi chính (quyết định quy tắc) | Trạng thái |
|---|---|---|---|
| `Customer` : `Person` | hồ sơ khách | `UpdateProfile`, `EnsureUnique` (Q7), `EnsureCanBeDeleted(hasStays, hasTickets, inCampaigns, hasInteractions)` (Q13), `EarnPoints` (Q9: cộng điểm đã tích, nâng hạng bằng `Next()`, trả `true` nếu lên hạng) | đã có |
| `MembershipTier` (abstract) + `StandardTier`, `SilverTier`, `GoldTier`, `VipTier` | hạng, mỗi hạng tự trả số liệu của mình | `PointsFor`, `IsAtLeast`, `Next`; `FromName` đi dọc chuỗi `Next()` nên thêm hạng không phải sửa nó | đã có |
| `Interaction` | một lần liên hệ với khách | nội dung không rỗng; kênh `System` ⇔ không có nhân viên | đã có |
| `RoomType`, `Room` | danh mục phòng (kết tập ◇) | `Room.EnsureVacant` (Q8, từ chối nhận phòng khi phòng còn khách Đang ở); `Room.EnsureAvailable` (Q8, nêu ngày của booking đang giữ phòng; khách quá hạn giữ phòng hết đêm nay qua `Booking.HoldsRoomUntil(today)`); `Room.PriceFor` (tiền phòng dự kiến trước khi đặt); `RoomType.EnsureNameUnique`, `Room.EnsureNumberUnique` (không trùng tên loại, số phòng) | đã có |
| `Booking` | một lần đặt/ở | constructor chốt `RatePerNight` (Q8); `EnsureValidDates(from, to)` (static, constructor và tìm phòng trống dùng chung); `CheckIn(now)`, `CheckOut(now)`, `Cancel()`; `Nights`, `TotalAmount` | đã có |
| `PointTransaction` | một dòng sổ điểm | 4 hàm `For…` bảo đảm đúng liên kết theo lý do | đã có |
| `HotelService`, `ServiceUsage` | danh mục dịch vụ khách sạn, lượt khách dùng (thêm 07/12) | `HotelService.RecordUsage(booking, quantity, now, recordedById)` (Q14: booking Đang ở, dịch vụ còn cung cấp, số lượng > 0, chép giá lúc dùng); `HotelService.EnsureNameUnique`; `ServiceUsage.Total`; `ServiceUsage` chỉ tạo qua `RecordUsage`, DAL không dựng lại, đọc dạng `ServiceUsageRow` | đã có |
| `Reward`, `RewardRedemption` | quà, lượt đổi | `EnsureCanRedeem`, `Redeem`, `CancelRedemption` (Q10); `Reward.EnsureNameUnique` (không trùng tên quà) | đã có |
| `Campaign`, `CampaignTarget` (hợp thành ◆) | chương trình chăm sóc, khách nhận | `IsEligible`, `AddTarget`, `EnsureHasTargets`, `RecordResponse` (Q11) | đã có |
| `Receptionist` : `Employee` | vai trò Lễ tân | override các hàm quyền mà TV1 khai báo ở `Employee` | đã có |
| enum `ContactChannel`, `BookingStatus`, `PointReason`, `RedemptionStatus`, `CampaignResponse` | | | |

Một chỗ lệch so với PLAN 5.3 (ghi ở `docs/PROGRESS.md` mục 8, TV1 + TV2 duyệt trong PR #3) và một ghi chú thiết kế:
- **Không có `Customer.SpendPoints`.** Quy tắc đổi quà (Q10) đã do `Reward.EnsureCanRedeem(tier, balance)` quyết định. Số dư là tổng sổ điểm (không lưu, mục 3.4 của `06-erd.md`), nên `Customer` không giữ số dư để trừ.
- **`Customer.LifetimePoints`** (điểm đã tích) không phải cột CSDL. Repository tính bằng tổng các dòng Lưu trú và Thiện chí khi nạp khách. `EarnPoints` cộng vào con số này rồi xét hạng.

### 4.2 Lớp BLL

| Lớp | Vai trò | Phụ thuộc (qua constructor) |
|---|---|---|
| `ISegmentStrategy` + `VipSegment`, `LapsedGuestSegment`, `BirthdayMonthSegment`, `SegmentCandidate` | Strategy chọn khách (đã có) | – |
| `CustomerService` | UC07 | repository khách, booking, chương trình (Q13), tương tác (`AddInteraction`, F5.2.5; Q13), sổ điểm (tab Sổ điểm, số dư); `ITicketQuery` (L5; danh sách phiếu cho hồ sơ 360, mục 6.2); `IEmployeeDirectory` (tên nhân viên ở tab Tương tác) |
| `StayService` | UC08 | repository phòng, booking, khách, sổ điểm, tương tác; `ISurveyScheduler` (L3); `IUnitOfWork`; `IClock` |
| `HotelServiceService` | UC08 (mở rộng, F6.3) | repository dịch vụ, booking; `IUnitOfWork`; `IClock`. `GetCatalog`, `GetUsages` mọi vai trò đọc; `SaveService` cần `CanManageCatalogs`; `RecordUsage` cần `CanManageStays` |
| `LoyaltyService` | UC09 | repository quà, lượt đổi, sổ điểm, khách; `IUnitOfWork`; `IClock` |
| `CampaignService` | UC10, Context của Strategy | danh sách `ISegmentStrategy`; repository chương trình, khách; `ITicketQuery` (L4); `IEmployeeDirectory` (cột "Người ghi"); `IUnitOfWork`; `IClock` |
| `CustomerReportService` | R3, R4 | `ICustomerReportQuery` (R3), repository chương trình (R4, `GetReport`); cài ở DAL |
| `DashboardService` | R5 | truy vấn báo cáo; `ICustomerCareStats` (L6) |
| `CustomerDirectory`, `StayLookup` | cài `ICustomerDirectory`, `IStayLookup` cho TV1 | repository khách, booking |
| `GoodwillPointsObserver`, `InteractionLogger` | cài `ITicketObserver` cho TV1 (Q12) | repository sổ điểm, khách, tương tác |
| `ExcelReportExporter` | cài `IReportExporter` (ClosedXML), dùng chung | – |

Hàm ghi bị giới hạn vai trò nhận `Employee actor` và gọi kiểm quyền trước (Q6); `CampaignService.RecordResponse` không kiểm vì mọi vai trò được ghi phản hồi. Service không tự ném lỗi nghiệp vụ, trừ hai trường hợp: lỗi "Không tìm thấy …" khi repository trả về rỗng, do service hoặc lớp cài interface ranh giới ném `BusinessRuleException` (chốt 29/11, PR #15); và `StayService.EnsurePointCapacity` từ chối đặt hoặc nhận phòng khi điểm của các lượt đang ở sẽ vượt giới hạn tích lũy. Trường hợp sau lệch nguyên tắc "Domain quyết định": phép tính gộp nhiều lượt đang ở của một khách nên đang đặt ở service; chuyển vào `Customer`, nhận danh sách lưu trú qua tham số, thì đúng nguyên tắc hơn.

### 4.3 Điểm đã chốt
Tên hàm quyền ở `Employee` v2 để `Receptionist` override: `Can…()` và `EnsureCan…()`, ma trận ở `04-quy-tac.md` mục 1.2 (chốt 29/11, PR #12).

Đã chốt với TV1 (PR #3, 26/11): Q13 mở rộng sang khách đã nằm trong chương trình chăm sóc (`06-erd.md` mục 3.5), nên hàm là `Customer.EnsureCanBeDeleted(hasStays, hasTickets, inCampaigns, hasInteractions)` (tham số cuối thêm 04/12). `CustomerService` tra cứu bốn giá trị, `Customer` quyết định và ném `BusinessRuleException`.

## 5. Package diagram và chiều phụ thuộc [Chung – TV1]
![Sơ đồ package Hotel CRM v2](diagrams/package.png)

Sơ đồ: `diagrams/package.puml`. Khung là project của solution (PLAN 5.6), thư mục bên trong là module của từng người. Mũi tên nét đứt là "phụ thuộc vào" (tham chiếu project hoặc `using`).

### 5.1 Quy tắc phụ thuộc
| Từ | Được phụ thuộc vào | Không được | Ai bắt lỗi |
|---|---|---|---|
| GUI | BLL; Domain (`Employee actor`, ngoại lệ); DAL **chỉ ở `Program.cs`** để `new` repository, `UnitOfWork` | SQL hay quy tắc nghiệp vụ trong PageModel | review PR |
| BLL | Domain | DAL (không có tham chiếu project), `HttpContext` | trình biên dịch (thiếu tham chiếu); review |
| Domain | không project nào | mọi project khác | trình biên dịch |
| DAL | Domain | BLL, GUI | trình biên dịch |
| Tests | Domain, BLL, DAL | GUI | – |
| Module TV1 | module Chung, Interfaces, Reporting (dùng chung) | module TV2 cùng tầng: service, lớp Domain hay bảng của TV2 | review PR (cùng project nên trình biên dịch không chặn) |
| Module TV2 | module Chung, Interfaces, Reporting | module TV1 cùng tầng | review PR |

- **Không có vòng.** Giữa các project: GUI → BLL → Domain ← DAL; trình biên dịch không cho tham chiếu project vòng. Trong Domain: TV1 và TV2 cùng trỏ về Chung và Interfaces; Chung chỉ trỏ về Interfaces (`IEntity`); Interfaces không trỏ đi đâu, vì mọi kiểu trong hợp đồng là kiểu .NET hoặc record khai báo ngay trong `Domain/Interfaces`. Chú thích `<exception cref>` tới ngoại lệ của Chung viết tên đầy đủ (`HotelCRM.Domain.Common.BusinessRuleException`), không thêm `using`; đây chỉ là chú thích, không có kiểu nào của Chung trong chữ ký.
- **Hai phân hệ chỉ gặp nhau qua Interfaces**, tiêm qua constructor ở `Program.cs`. Ví dụ `TicketService` (BLL TV1) cần hạng khách thì gọi `ICustomerDirectory`; lớp cài đặt `CustomerDirectory` (BLL TV2) do `Program.cs` tạo và đưa vào.
- **Vòng ở code v1, bỏ ở P2:**
  1. `Domain/Interfaces` ↔ `Domain/Tickets`: `ITicketObserver`, `ITicketQuery` v1 dùng `SupportTicket`, còn `SupportTicket` dùng `ITicketObserver`, `CustomerSlaProfile`. Hết vòng khi hợp đồng chỉ truyền Id, số và record (đề xuất (a), (b) của TV2, mục 6.1).
  2. `Domain/Interfaces` ↔ `Domain/Common`: `Person` cài `IEntity`, còn `RepositoryExtensions` ném `BusinessRuleException`. Hết vòng khi bỏ `RepositoryExtensions` (mục 2.4); đã xóa ở P4-M3 (09/12).
  3. `Domain/Common` ↔ `Domain/Staff` (`Employee` → `Department`, `Agent` → `Employee`): nằm trong cùng module Chung của TV1, sơ đồ gộp làm một. Hết vòng khi chuyển `Employee`, `EmployeeRole` sang `Domain/Staff` ở P2 (mục 2.4, đã chốt).
- Kiểm tra lại ở P2: tham chiếu project xem trong `.csproj`; vòng giữa thư mục trong cùng project thì trình biên dịch không bắt, rà bằng `grep -rn "^using HotelCRM" src/HotelCRM.Domain`.

### 5.2 `Program.cs`: Composition Root theo từng request
Thứ tự dựng (chi tiết viết ở P2, PLAN 3.1 việc 3):
1. Một lần khi chạy: đọc `appsettings.json` → `BusinessSettings`, chuỗi kết nối; `SystemClock` (cài `IClock`); danh sách `TicketFactory` (3 dòng, mỗi loại phiếu một dòng); danh sách `ISegmentStrategy` (TV2).
2. Mỗi request: `UnitOfWork` (mở connection khi cần) → repository của hai người (cùng `UnitOfWork`) → lớp cài interface của TV2 (`CustomerDirectory`, `StayLookup`, `GoodwillPointsObserver`, `InteractionLogger`) và của TV1 (`TicketQuery`, `SurveyScheduler`, `CustomerCareStats`, `EmployeeDirectory`) → service.
3. Container có sẵn của ASP.NET Core chỉ giao các đối tượng đã tạo cho trang (`AddScoped(sp => …)`), không tự dựng.

Để thêm một loại phiếu, tạo một lớp con của `SupportTicket` và một lớp con của `TicketFactory`, rồi đăng ký factory ở bước 1. Với phân khúc hoặc observer mới, chỉ cần thêm một lớp và đăng ký ở bước 1 (phân khúc) hoặc bước 2 (observer). Xem bài tập Live OCP ở mục 7.1 và 7.2.

### 5.3 Quy ước đặt tên (đối chiếu HuongdanXDHTTTQL)
Slide 24–25 của HuongdanXDHTTTQL cho phép tên tiếng Anh hoặc tiếng Việt, miễn "đủ dài, dễ hiểu, tránh nhầm lẫn". Nhóm chốt ngày 27/11 (PLAN 3.1): giữ khung tên trang và thư mục `Database/`, `Resource/`; tên trong code theo chuẩn .NET; bỏ tên solution kèm phiên bản, thư mục `Dlllib`, tên bảng viết hoa.

| Đối tượng | HuongdanXDHTTTQL | Hotel CRM v2 | Lý do |
|---|---|---|---|
| Solution | tên kèm phiên bản, ví dụ `QuanLyDiemv2012.05.02` | `HotelCRM.sln` | phiên bản do git (nhánh, tag) giữ; đổi tên solution mỗi bản làm hỏng lịch sử và đường dẫn |
| Thư mục solution | `Database`, `Dlllib`, `Resource` | `Database/` (`schema.sql`, `seed.sql`), `Resource/` (icon, logo); không có `Dlllib` | thư viện lấy qua NuGet (`Microsoft.Data.Sqlite`, `ClosedXML`) và file tĩnh trong `wwwroot/lib` |
| Tầng | Giao diện / xử lý / CSDL (slide 22) | `HotelCRM.GUI`, `HotelCRM.BLL`, `HotelCRM.DAL` + `HotelCRM.Domain` | thêm Domain để lớp nghiệp vụ không phụ thuộc CSDL hay web (mục 5.1) |
| Form | `frm` + số + `_dm_`/`_nv_` + tên, ví dụ `frm000_dang_nhap`, `frm001_dm_sinh_vien` | trang `frm000_login`, `frm101_dm_staff`, `frm104_nv_ticket_process`, `frm106_bc_customer_care`: file `Pages/frm101_dm_staff.cshtml`, lớp `frm101_dm_staffModel`, đường dẫn `/frm101_dm_staff` | giữ khung; số đầu cho biết người viết (0 chung, 1 TV1, 2 TV2); thêm `_bc_` cho trang báo cáo; tên tiếng Anh như phần còn lại của code (PLAN 5.1) |
| Biến | `vùng_kiểu_tên` chữ thường, ví dụ `m_dc_asset_id` | chuẩn .NET: biến cục bộ, tham số `camelCase` (`activeCount`); field private `_camelCase` (`_observers`); thuộc tính, hàm `PascalCase` (`DueAt`, `CalculateDueAt`) | C# có kiểu tĩnh và IDE hiện kiểu, tiền tố kiểu (`dc`, `str`) là lặp lại; `.editorconfig` kiểm tự động |
| Control | `m_kiểu_tên`, ví dụ `m_txt_contract_name`, `m_cbo_…` | ô nhập gắn vào thuộc tính của InputModel bằng tag helper: `asp-for="Input.Title"` sinh `id="Input_Title"`, `name="Input.Title"` | Razor Pages gắn dữ liệu theo tên thuộc tính; đặt tên tay dễ lệch với InputModel |
| Lớp, interface | – | `PascalCase`, danh từ; interface có tiền tố `I` (`ITicketObserver`); lớp trừu tượng không thêm hậu tố (`SupportTicket`, `TicketState`) | chuẩn .NET |
| Bảng | VIẾT HOA `PHÂNHỆ_MỤCĐÍCH_TÊN`, ví dụ `BVDT_CM_DEP_CONTRACT` | `snake_case` số nhiều: `tickets`, `ticket_logs`, `survey_answers` | SQLite không phân biệt hoa thường; bảng thuộc phân hệ nào ghi ở PLAN 5.2 và `06-erd.md` |
| Cột | – | `PascalCase` trùng tên thuộc tính: `CustomerId`, `DueAt` | đọc ADO.NET gán thẳng vào thuộc tính, ít chỗ sai |
| DataSet, USObject | `DS_TABLE_NAME`, `US_TABLE_NAME` | không dùng DataSet; lớp Domain và record đọc lưới (`…Row`, ví dụ `SurveyRow`) | ADO.NET đọc bằng `SqliteDataReader`, không cần DataSet |
| Ngoại lệ | – | hậu tố `Exception` | chuẩn .NET |

## 6. Hợp đồng interface giữa hai phân hệ

### 6.1 Interface TV1 khai báo [TV1]
Bên dùng khai báo, bên kia cài (PLAN 4.5). Cùng nguyên tắc với mục 6.2 của TV2: hợp đồng chỉ truyền Id, số, chuỗi và record nhỏ khai báo ngay trong `Domain/Interfaces`, **không truyền lớp Domain của phân hệ kia**. Hàm đọc nhiều dòng thì nhận cả danh sách Id và chạy **một** truy vấn (không N+1). File `.cs` viết ở P2, đúng như dưới đây.

#### 6.1.1 Trả lời đề xuất của TV2 (mục 6.2)
TV1 đã đồng ý (a), (b), (c) khi approve PR #3 (26/11); bảng dưới ghi lý do. (d) TV2 đề xuất ở PR #9 (28/11).

| # | Đề xuất của TV2 | Trả lời | Lý do |
|---|---|---|---|
| (a) | `ITicketQuery` không trả `SupportTicket` (v1 có `GetByCustomer`, `GetAll` trả `SupportTicket`), chỉ trả Id và bool | **Đồng ý** | Trả `SupportTicket` thì code TV2 phải `using HotelCRM.Domain.Tickets`, tức `Domain/Customers` phụ thuộc `Domain/Tickets`, mà `Domain/Tickets` đã phụ thuộc `Domain/Interfaces`: thành vòng (mục 5.1). TV2 còn có thể gọi `ticket.Close(...)` ngoài `TicketService`, bỏ qua kiểm quyền và nhật ký. Hai câu hỏi của L4, L5 chỉ cần bool và tập Id. |
| (b) | `ITicketObserver` nhận một record thay cho `SupportTicket` | **Đồng ý**, record `TicketStateChange` ở 6.1.4, **bỏ `EmployeeId`** | Cùng lý do (a): observer của TV2 không cần biết lớp phiếu hay lớp trạng thái. Bỏ `EmployeeId` vì không bên nào dùng: `PointTransaction.ForGoodwill` của TV2 không có tham số nhân viên; `InteractionLogger` ghi kênh `System`, mà `Interaction` bắt buộc kênh `System` thì không có nhân viên. Giữ `EmployeeId` thì `Start`, `Resolve`, `Close`, `Reopen` của `SupportTicket` và 4 hàm của `TicketState` phải nhận thêm `actorId` chỉ để chuyển qua sự kiện. Người đóng phiếu vẫn tra được ở `ticket_logs`. Cần lại thì thêm cột vào record, qua PR có cả hai duyệt. |
| (c) | `ICustomerCareStats.GetSurveyAverages` hỏi điểm khảo sát theo booking, không theo khách | **Đồng ý** | `surveys` chỉ có `BookingId` (3NF, `06-erd.md` mục 2.7). Hỏi theo khách thì TV1 phải JOIN sang `bookings` của TV2, trái luật ranh giới. TV2 có sẵn danh sách booking của khách nên tự gom; định nghĩa điểm TB theo khách do TV2 ghi ở 6.2 (dùng cho bảng tính tay R5). |
| (d) | `ITicketQuery.GetCustomerTickets(customerId)` trả `IReadOnlyList<CustomerTicket>` cho tab Phiếu yêu cầu ở `frm201_dm_customer` | **Đồng ý như đề xuất** | Vẫn chỉ là record nhỏ, không lộ lớp Domain; TV2 không được đọc `tickets` nên phải hỏi qua interface. TV1 cài: `TypeName` = `TicketFactory.DisplayName` (Khiếu nại, Yêu cầu dịch vụ, Sửa chữa), `StateName` = `TicketState.DisplayName` (Mới, …, Đã đóng), mới nhất trước, một truy vấn. Khách không có phiếu thì trả danh sách rỗng. |

#### 6.1.2 `ICustomerDirectory` (TV1 khai báo, TV2 cài `CustomerDirectory`)
```csharp
namespace HotelCRM.Domain.Interfaces;

/// <summary>What the customer care subsystem needs to know about customers. Implemented by TV2 (CustomerDirectory).</summary>
public interface ICustomerDirectory
{
    /// <summary>
    /// frm102: customers whose name, phone or email contains <paramref name="keyword"/>, ordered by name, at most 20.
    /// An empty keyword returns an empty list.
    /// </summary>
    IReadOnlyList<CustomerSummary> Search(string keyword);

    /// <summary>
    /// frm103 filter by customer: ids of every customer whose name, phone or email contains <paramref name="keyword"/>,
    /// with no limit, so that no ticket is left out. An empty keyword returns an empty set.
    /// </summary>
    IReadOnlyCollection<int> FindIds(string keyword);

    /// <summary>frm104 header, TicketService: one customer.</summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No customer has this id ("Không tìm thấy khách hàng 31.").</exception>
    CustomerSummary GetSummary(int customerId);

    /// <summary>L1, Q3: SLA factor and priority boost of the customer's current tier.</summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No customer has this id ("Không tìm thấy khách hàng 31.").</exception>
    CustomerSlaProfile GetSlaProfile(int customerId);

    /// <summary>
    /// frm103 grid, R2: many customers in one query (tier = current tier). Ids with no customer are left out.
    /// An empty list returns an empty dictionary without querying.
    /// </summary>
    IReadOnlyDictionary<int, CustomerSummary> GetSummaries(IReadOnlyCollection<int> customerIds);
}

/// <summary>A customer as the customer care pages show it. TierName is MembershipTier.Name (Standard, Silver, Gold, VIP).</summary>
public sealed record CustomerSummary(int Id, string FullName, string Phone, string TierName);

/// <summary>Q3 figures of a tier: due time multiplier and number of priority steps added.</summary>
public sealed record CustomerSlaProfile(double SlaFactor, int PriorityBoost);
```

#### 6.1.3 `IStayLookup` (TV1 khai báo, TV2 cài `StayLookup`)
```csharp
namespace HotelCRM.Domain.Interfaces;

/// <summary>What the customer care subsystem needs to know about stays. Implemented by TV2 (StayLookup).</summary>
public interface IStayLookup
{
    /// <summary>L1, Q4: whether <paramref name="roomId"/> belongs to a booking of the customer that is checked in now.</summary>
    bool IsRoomInActiveStay(int customerId, int roomId);

    /// <summary>frm102: rooms of the customer's checked-in bookings, room id → room number, ordered by number. Empty if none.</summary>
    IReadOnlyDictionary<int, string> GetActiveRooms(int customerId);

    /// <summary>frm104 header of a ticket that names a room: the room number.</summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No room has this id ("Không tìm thấy phòng 99.").</exception>
    string GetRoomNumber(int roomId);

    /// <summary>
    /// frm103 grid: room numbers of many rooms in one query (tickets keep only RoomId).
    /// Ids with no room are left out. An empty list returns an empty dictionary without querying.
    /// </summary>
    IReadOnlyDictionary<int, string> GetRoomNumbers(IReadOnlyCollection<int> roomIds);

    /// <summary>
    /// frm105: customer, room and dates of many bookings in one query (surveys keep only BookingId).
    /// Ids with no booking are left out. An empty list returns an empty dictionary without querying.
    /// </summary>
    IReadOnlyDictionary<int, StaySummary> GetStays(IReadOnlyCollection<int> bookingIds);
}

/// <summary>One stay as the survey page shows it. Dates are the booked check-in and check-out dates.</summary>
public sealed record StaySummary(
    int BookingId, int CustomerId, string CustomerName, string RoomNumber, DateTime CheckInDate, DateTime CheckOutDate);
```

#### 6.1.4 `ITicketObserver` (TV1 khai báo, TV2 cài `GoodwillPointsObserver`, `InteractionLogger`)
```csharp
namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// Receives every state change of a ticket (Observer). Called inside the caller's IUnitOfWork.Execute of TicketService;
/// an exception thrown here rolls back the whole operation, the ticket change included (L2, Q12).
/// </summary>
public interface ITicketObserver
{
    void OnStateChanged(TicketStateChange change);
}

/// <summary>
/// One state change of a ticket. FromState and ToState are the values of tickets.State:
/// Open, InProgress, Resolved, Closed. GoodwillPoints depends on the ticket type (complaint 50, others 10).
/// </summary>
public sealed record TicketStateChange(
    int TicketId,
    int CustomerId,
    string Title,
    string FromState,
    string ToState,
    DateTime ChangedAt,
    int GoodwillPoints)
{
    /// <summary>Q12: the change that closes the ticket; the two TV2 observers act only on this one.</summary>
    public bool IsClosing => ToState == "Closed";
}
```

#### 6.1.5 `IUnitOfWork`, `IClock` (TV1 khai báo, TV1 cài; dùng chung)
```csharp
namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// One connection and one transaction for a whole operation. Implemented by TV1 (UnitOfWork, DAL/Sqlite); one per request.
/// A nested call joins the outer transaction: only the outermost call commits or rolls back.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Runs <paramref name="work"/> in the transaction; on any exception rolls back and rethrows the same exception.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">SQLite failed to begin or commit.</exception>
    void Execute(Action work);

    /// <inheritdoc cref="Execute(Action)"/>
    T Execute<T>(Func<T> work);
}

/// <summary>The current local time. Implemented by TV1 (SystemClock); tests use TV2's FixedClock.</summary>
public interface IClock
{
    DateTime Now { get; }
}
```

#### 6.1.6 Bảng hợp đồng phía TV1
Mọi hàm đọc CSDL còn có thể ném `DataAccessException` (DAL bọc lỗi SQLite); không ghi lại ở từng dòng.

| Interface | Hàm | Trả về | Ngoại lệ | Ai gọi | Ai cài |
|---|---|---|---|---|---|
| `ICustomerDirectory` | `Search(keyword)` | ≤ 20 khách khớp tên, SĐT hoặc email, theo tên; từ khóa rỗng → rỗng | – | `TicketService` (frm102) | TV2 `CustomerDirectory` |
| | `FindIds(keyword)` | mã mọi khách khớp tên, SĐT hoặc email, không giới hạn; từ khóa rỗng → rỗng | – | `TicketService.Search` (lọc theo khách ở frm103) | |
| | `GetSummary(customerId)` | một khách | `BusinessRuleException` không tìm thấy | `TicketService` (frm104) | |
| | `GetSlaProfile(customerId)` | hệ số SLA, số bậc nâng | `BusinessRuleException` không tìm thấy | `TicketService.CreateTicket` (L1, Q3) | |
| | `GetSummaries(customerIds)` | Id → khách; Id không có thì bỏ qua | – | `TicketService.Search` (frm103), `CustomerCareReportService` (R2) | |
| `IStayLookup` | `IsRoomInActiveStay(customerId, roomId)` | `true` nếu phòng thuộc lưu trú Đang ở của khách | – | `TicketService.CreateTicket` (L1, Q4) | TV2 `StayLookup` |
| | `GetActiveRooms(customerId)` | Id phòng → số phòng | – | `TicketService` (frm102) | |
| | `GetRoomNumber(roomId)` | số phòng | `BusinessRuleException` không tìm thấy | `TicketService.GetDetail` (frm104) | |
| | `GetRoomNumbers(roomIds)` | Id phòng → số phòng; Id không có thì bỏ qua | – | `TicketService.Search` (cột "Phòng" của frm103) | |
| | `GetStays(bookingIds)` | Id booking → khách, phòng, ngày | – | `SurveyService.GetPending` (frm105) | |
| `ITicketObserver` | `OnStateChanged(change)` | – | bất kỳ; làm rollback cả thao tác | `SupportTicket.MoveTo` (trong `TicketService.Start`, `Resolve`, `Close`, `Reopen`) | TV2 `GoodwillPointsObserver`, `InteractionLogger` |
| `IUnitOfWork` | `Execute(work)`, `Execute<T>(work)` | kết quả của `work` | ném lại đúng ngoại lệ của `work` sau rollback; `DataAccessException` khi mở/commit lỗi, hoặc khi chính rollback lỗi (giữ cả lỗi của `work` lẫn lỗi rollback, review 16/12) | mọi service ghi của hai người (`TicketService`, `SurveyService`, `EmployeeService`, `StayService`, `LoyaltyService`, `CampaignService`, `CustomerService`) | TV1 `UnitOfWork` (DAL/Sqlite) |
| `IClock` | `Now` | giờ địa phương | – | mọi service | TV1 `SystemClock` (GUI, cạnh `ErrorHandler`; chỉ GUI biết đồng hồ thật); test: TV2 `FixedClock` |

- `TicketService.Search` (frm103) lấy phiếu bằng một truy vấn trên `tickets`, rồi gọi `GetSummaries` **một lần** với các `CustomerId` của trang và `GetRoomNumbers` **một lần** với các `RoomId` của trang: ba truy vấn cho cả lưới, không N+1, và không JOIN sang bảng của TV2.
- Lọc theo khách trên frm103: gọi `FindIds(từ khóa)` một lần rồi lọc `tickets.CustomerId` theo các mã đó. Không dùng `Search`, vì `Search` chỉ trả 20 khách cho ô chọn khách của frm102: từ khóa khớp hơn 20 khách thì phiếu của các khách còn lại bị bỏ mà không báo.
- `SurveyService.GetPending` cũng vậy với `GetStays`. Lọc theo tên khách trên `frm105` làm trong bộ nhớ sau khi có tên: số phiếu Chờ nhỏ (mỗi lưu trú một phiếu, phiếu rời danh sách khi đã ghi). Giới hạn: chọn "Đã khảo sát" hoặc "Tất cả" mà không chọn ngày thì `GetPending` đọc mọi phiếu, số này tăng dần theo thời gian, nên `frm105` đặt khoảng ngày trả phòng mặc định cho hai lựa chọn đó.
- Tìm theo từ khóa trên `frm103` và lọc tên trên `frm105` đều bỏ qua dấu và hoa/thường ("chau" khớp "Châu"): cả hai đưa chữ về cùng dạng bằng `SearchText.Fold`, `frm103` gọi nó trong SQL qua hàm `hc_fold`.
- Hạng trong R2 là hạng **hiện tại** của khách (không lưu lịch sử hạng); ghi chú này đưa vào bảng tính tay R2 ở M8.
- So với code v1: `ICustomerDirectory` thêm `FindIds`, `GetSummaries`; `IStayLookup` thêm `GetRoomNumbers`, `GetStays`; `ITicketObserver` đổi chữ ký; 3 record `CustomerSummary`, `CustomerSlaProfile` giữ nguyên, thêm `StaySummary`, `TicketStateChange`; `IUnitOfWork`, `IClock` mới.

### 6.2 Interface TV2 khai báo [TV2]
Bên **dùng** khai báo, bên kia cài. Hợp đồng chỉ truyền Id, số và record nhỏ, **không truyền lớp Domain của phân hệ kia**. v1 đang trả `SupportTicket` qua `ITicketQuery`; v2 bỏ cách đó để `Domain/Customers` không phụ thuộc `Domain/Tickets`.

```csharp
namespace HotelCRM.Domain.Interfaces;

/// <summary>Questions the customer subsystem asks about tickets. Implemented by TV1 (TicketQuery).</summary>
public interface ITicketQuery
{
    /// <summary>L5, Q13: whether the customer has at least one ticket, in any state.</summary>
    bool HasAnyTicket(int customerId);

    /// <summary>
    /// L4, Q11: the customers among <paramref name="customerIds"/> who have a complaint ticket that is not closed.
    /// One query for the whole list.
    /// </summary>
    IReadOnlySet<int> GetCustomersWithOpenComplaints(IReadOnlyCollection<int> customerIds);

    /// <summary>Proposed 28/11, accepted by TV1 29/11: the tickets of one customer for the 360 profile, newest first.</summary>
    IReadOnlyList<CustomerTicket> GetCustomerTickets(int customerId);
}

/// <summary>One ticket as the customer profile shows it. TypeName and StateName are Vietnamese display names.</summary>
public sealed record CustomerTicket(
    int TicketId, string TypeName, string Title, string StateName, DateTime CreatedAt);

/// <summary>Creates pending satisfaction surveys. Implemented by TV1 (SurveyScheduler).</summary>
public interface ISurveyScheduler
{
    /// <summary>
    /// L3: creates the pending survey of a booking that has just been checked out. Runs inside the caller's
    /// transaction; an exception makes the caller roll back the check-out.
    /// </summary>
    void ScheduleFor(int bookingId, DateTime checkedOutAt);
}

/// <summary>Customer care figures for the 360 dashboard. Implemented by TV1 (CustomerCareStats).</summary>
public interface ICustomerCareStats
{
    /// <summary>
    /// L6: number of tickets and of complaint tickets per customer, for the given customers only.
    /// Customers without any ticket are left out; the caller reads them as 0.
    /// </summary>
    IReadOnlyDictionary<int, TicketCounts> GetTicketCounts(IReadOnlyCollection<int> customerIds);

    /// <summary>
    /// L6: average score (1-5) of each completed survey, for the given bookings only.
    /// Bookings without a completed survey are left out.
    /// </summary>
    IReadOnlyDictionary<int, decimal> GetSurveyAverages(IReadOnlyCollection<int> bookingIds);
}

/// <summary>Ticket figures of one customer.</summary>
public sealed record TicketCounts(int Total, int Complaints);

/// <summary>Agreed 29/11 (PR #15): names of employees for the customer pages.
/// Implemented by TV1 (EmployeeDirectory).</summary>
public interface IEmployeeDirectory
{
    /// <summary>Full names by employee id, one query for the whole list. Unknown ids are left out.</summary>
    IReadOnlyDictionary<int, string> GetNames(IReadOnlyCollection<int> employeeIds);
}
```

Vì sao `ICustomerCareStats` hỏi điểm khảo sát **theo booking** mà không theo khách:
- Bảng `surveys` chỉ có `BookingId`, không có `CustomerId` (giữ 3NF).
- Muốn biết khách thì phải JOIN sang `bookings`, mà đó là bảng của TV2. TV1 không được đọc bảng của TV2.
- Vì vậy TV2 đưa danh sách booking của khách, TV1 trả điểm của từng phiếu, rồi TV2 tự tính trung bình theo khách.
- **Định nghĩa (dùng cho bảng tính tay R5):** điểm hài lòng TB của khách = trung bình cộng điểm TB của các phiếu đã khảo sát của khách đó; khách chưa có phiếu nào thì để trống.

```csharp
namespace HotelCRM.BLL.Reporting;

/// <summary>Writes report tables to a stream. Implemented by TV2 (ExcelReportExporter, ClosedXML); used by both.
/// Changed 29/11 for the web UI (agreed in PR #15): the page returns the stream as a download.</summary>
public interface IReportExporter
{
    /// <summary>
    /// Writes one worksheet per table (title, subtitle, export time, column headers, rows, total row)
    /// to <paramref name="output"/>. R2 passes three tables.
    /// </summary>
    void Export(IReadOnlyList<ReportTable> tables, Stream output);
}

/// <summary>A report ready to export. Column kinds decide the cell format (VND #,##0 right aligned, dd/MM/yyyy).</summary>
public sealed record ReportTable(
    string Title,
    string? Subtitle,   // for example the date range of the filter
    DateTime ExportedAt,
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    IReadOnlyList<object?>? TotalRow);

/// <summary>One column of a report.</summary>
public sealed record ReportColumn(string Header, ReportColumnKind Kind);

/// <summary>How a column is formatted.</summary>
public enum ReportColumnKind { Text, Number, Money, Date, Percent }
```

`ISegmentStrategy` không phải interface ranh giới (cả Strategy lẫn các lớp cài đều của TV2), nhưng là chỗ mở rộng của phân hệ (bài Live OCP, mục 7.2). Chữ ký như code PR #2; namespace đổi từ `HotelCRM.Business.Segments` sang `HotelCRM.BLL.Segments` khi TV1 đổi tên project ở P2.

```csharp
namespace HotelCRM.BLL.Segments;

/// <summary>One way of choosing the customers of a care campaign (Strategy). Context: CampaignService.</summary>
public interface ISegmentStrategy
{
    /// <summary>Short code stored in campaigns.SegmentCode. Unique among the registered strategies.</summary>
    string Code { get; }

    /// <summary>Name shown in the segment list of the campaign form.</summary>
    string DisplayName { get; }

    /// <summary>Whether the customer belongs to this segment on <paramref name="referenceDate"/> (campaign start date).</summary>
    bool Includes(SegmentCandidate customer, DateTime referenceDate);
}

/// <summary>What a strategy may look at for one customer; filled by CampaignService in one query.</summary>
public sealed record SegmentCandidate(
    int CustomerId,
    MembershipTier Tier,
    DateTime? DateOfBirth,
    IReadOnlyList<DateTime> StayCheckOutDates);
```

#### Bảng hợp đồng đang sử dụng
Trạng thái: **TV1 đã đồng ý ba điểm (a), (b), (c) dưới đây khi duyệt PR #3** (26/11); chữ ký chính thức ghi ở biên bản 6.3. Sau khi chốt, đổi chữ ký phải được cả hai duyệt trong PR.

| Interface | Khai báo | Cài đặt | Hàm | Luồng | Test dùng Fake |
|---|---|---|---|---|---|
| `ITicketQuery` | TV2 | TV1 `TicketQuery` | `HasAnyTicket`, `GetCustomersWithOpenComplaints`; `GetCustomerTickets` (TV1 đồng ý 29/11) | L4, L5; hồ sơ 360 | TV2: `FakeTicketQuery` (TC2-09, TC2-10) |
| `ISurveyScheduler` | TV2 | TV1 `SurveyScheduler` | `ScheduleFor` | L3 | TV2: `FakeSurveyScheduler` (TC2-12) |
| `ICustomerCareStats` | TV2 | TV1 `CustomerCareStats` | `GetTicketCounts`, `GetSurveyAverages` | L6 | TV2: `FakeCustomerCareStats` (TC2-13) |
| `ICustomerDirectory` | TV1 | TV2 `CustomerDirectory` | `Search`, `FindIds`, `GetSummary`, `GetSlaProfile`, `GetSummaries` | L1, R2 | TV1: `FakeCustomerDirectory` |
| `IStayLookup` | TV1 | TV2 `StayLookup` | `IsRoomInActiveStay`, `GetActiveRooms`, `GetRoomNumber`, `GetRoomNumbers`, `GetStays` | L1 (Q4), UC05 | TV1: `FakeStayLookup` |
| `ITicketObserver` | TV1 | TV2 `GoodwillPointsObserver`, `InteractionLogger` | `OnStateChanged(TicketStateChange change)` | L2 | – (integration TV1) |
| `IReportExporter` | TV2 | TV2 `ExcelReportExporter` | `Export(tables, output)` (đổi 29/11, đã chốt) | R1–R5 | – |
| `IEmployeeDirectory` | TV2 | TV1 `EmployeeDirectory` | `GetNames` (chốt 29/11) | frm201, frm206 | – |
| `IUnitOfWork`, `IClock` | TV1 | TV1 | `Execute(Action work)`, `Execute<T>(Func<T> work)`, `DateTime Now` | L2, L3 | – |

#### Ba interface do TV1 khai báo và TV2 triển khai
Các lớp triển khai cung cấp dữ liệu và xử lý sự kiện như sau.
- **`ICustomerDirectory`:**
  - Tìm khách theo từ khóa: trả Id, tên, SĐT, tên hạng.
  - Hồ sơ SLA của một khách: `SlaFactor`, `PriorityBoost`.
  - Tên hạng **theo lô** cho R2. TV2 cài bằng một truy vấn.
- **`IStayLookup`:**
  - Khách có đang ở phòng này không (Q4).
  - Các phòng khách đang ở: Id → số phòng, để TV1 nạp danh sách chọn phòng của phiếu sửa chữa.
- **`ITicketObserver`** nhận một record thay cho cả đối tượng `SupportTicket`, để observer của TV2 không phụ thuộc `Domain/Tickets`. Record gồm:
  - `TicketId`, `CustomerId`, `FromState`, `ToState`, `ChangedAt`;
  - `GoodwillPoints` (TV1 tính theo loại phiếu);
  - `Title` (tiêu đề phiếu ghi vào tương tác).
- **Giao dịch:** observer chạy bên trong `IUnitOfWork.Execute` của TV1. Observer ném lỗi thì TV1 rollback cả việc đóng phiếu (Q12).

Ba điểm TV1 đã đồng ý (PR #3): (a) bỏ việc trả `SupportTicket` qua `ITicketQuery`; (b) `ITicketObserver` nhận record thay cho `SupportTicket`; (c) `ICustomerCareStats` hỏi điểm khảo sát theo booking.

**Bổ sung (đề xuất 28/11, TV1 đồng ý 29/11):** `ITicketQuery.GetCustomerTickets` cho tab Phiếu yêu cầu ở `frm201_dm_customer` (PLAN 5.1 bản web).
- TV2 không được đọc bảng `tickets`, nên phải hỏi qua interface.
- Khi duyệt PR #3, điểm (a) được hiểu là `ITicketQuery` chỉ trả Id và bool. Hàm này trả thêm một record nhỏ, vẫn không truyền lớp Domain của phân hệ kia.
- `CustomerService` gọi `ITicketQuery.GetCustomerTickets(int customerId)`. Lớp `TicketQuery` trả `IReadOnlyList<CustomerTicket>` cho tab Phiếu yêu cầu của hồ sơ 360.

### 6.3 Biên bản chốt (27/11) [Chung – TV1 + TV2]
**Trạng thái: ĐÃ CHỐT ngày 29/11/2026** (TV2 approve PR #15 `tv1/m6-lop-hop-dong`). Hạn chốt gốc 27/11; buổi chốt không họp được đúng hạn, nên chốt bằng review PR. Cột "TV2" ghi theo các review của TV2 ngày 29/11.

- **Ngày:** soạn và chốt 29/11/2026 (TV2 approve PR #15).
- **Căn cứ:** 6.1 (TV1), 6.2 (TV2, bản trên `v2` và đề xuất `GetCustomerTickets` trong PR #9), 3 điểm (a), (b), (c) TV1 đã đồng ý khi approve PR #3 (26/11).
- **Hiệu lực:** file `.cs` của interface viết ở P2 bởi bên khai báo, khớp đúng bảng dưới. Đổi sau ngày chốt phải qua PR có cả hai duyệt (PLAN 4.5).

| Interface / lớp | Khai báo | Cài đặt | Chữ ký đã chốt | Luồng | TV1 | TV2 |
|---|---|---|---|---|---|---|
| `ICustomerDirectory` | TV1 | TV2 `CustomerDirectory` | `Search(string) : IReadOnlyList<CustomerSummary>` (≤ 20, tên/SĐT/email); `FindIds(string) : IReadOnlyCollection<int>` (không giới hạn); `GetSummary(int) : CustomerSummary`; `GetSlaProfile(int) : CustomerSlaProfile`; `GetSummaries(IReadOnlyCollection<int>) : IReadOnlyDictionary<int, CustomerSummary>`; record `CustomerSummary(Id, FullName, Phone, TierName)`, `CustomerSlaProfile(SlaFactor, PriorityBoost)` | L1, R2, frm103 | đồng ý | đồng ý (review PR #15, 29/11; cả `FindIds` và tìm theo email) |
| `IStayLookup` | TV1 | TV2 `StayLookup` | `IsRoomInActiveStay(int, int) : bool`; `GetActiveRooms(int) : IReadOnlyDictionary<int, string>`; `GetRoomNumber(int) : string`; `GetRoomNumbers(IReadOnlyCollection<int>) : IReadOnlyDictionary<int, string>`; `GetStays(IReadOnlyCollection<int>) : IReadOnlyDictionary<int, StaySummary>`; record `StaySummary(BookingId, CustomerId, CustomerName, RoomNumber, CheckInDate, CheckOutDate)` | L1 (Q4), frm103, frm104, frm105 | đồng ý | đồng ý (review PR #15, 29/11; cả `GetRoomNumbers`) |
| `ITicketObserver` | TV1 | TV2 `GoodwillPointsObserver`, `InteractionLogger` | `OnStateChanged(TicketStateChange)`; record `TicketStateChange(TicketId, CustomerId, Title, FromState, ToState, ChangedAt, GoodwillPoints)` + `IsClosing`; chạy trong transaction của `TicketService`, ném lỗi thì rollback | L2 (Q12) | đồng ý | đồng ý (review 29/11; cả việc bỏ `EmployeeId`) |
| `ITicketQuery` | TV2 | TV1 `TicketQuery` | `HasAnyTicket(int) : bool`; `GetCustomersWithOpenComplaints(IReadOnlyCollection<int>) : IReadOnlySet<int>`; `GetCustomerTickets(int) : IReadOnlyList<CustomerTicket>`; record `CustomerTicket(TicketId, TypeName, Title, StateName, CreatedAt)` | L4, L5, frm201 | đồng ý (cả (d)) | đồng ý (review 29/11) |
| `ISurveyScheduler` | TV2 | TV1 `SurveyScheduler` | `ScheduleFor(int bookingId, DateTime checkedOutAt)`; chạy trong transaction của `StayService.CheckOut`; booking đã có phiếu → `BusinessRuleException` "Đặt phòng 15 đã có phiếu khảo sát." | L3 (Q5) | đồng ý | đồng ý chữ ký (review 29/11); câu lỗi đã đổi "Lưu trú 15" thành "Đặt phòng 15" theo PR #12 |
| `ICustomerCareStats` | TV2 | TV1 `CustomerCareStats` | `GetTicketCounts(IReadOnlyCollection<int>) : IReadOnlyDictionary<int, TicketCounts>`; `GetSurveyAverages(IReadOnlyCollection<int> bookingIds) : IReadOnlyDictionary<int, decimal>`; record `TicketCounts(Total, Complaints)` | L6 (R5) | đồng ý | đồng ý (review 29/11) |
| `IReportExporter` | TV2 | TV2 `ExcelReportExporter` | `Export(IReadOnlyList<ReportTable> tables, Stream output)`: mỗi bảng một trang tính (R2 có 3); record `ReportTable` thêm `Subtitle` (khoảng ngày lọc), `ReportColumn`, enum `ReportColumnKind` (namespace `HotelCRM.BLL.Reporting`); trang trả file từ `Stream`, không ghi file tạm | R1–R5 | đồng ý | đồng ý (TV2 đề xuất ở review PR #14, #15; khai báo ở 6.2 TV2 sửa trong PR #9) |
| `IEmployeeDirectory` | TV2 | TV1 `EmployeeDirectory` | `GetNames(IReadOnlyCollection<int> employeeIds) : IReadOnlyDictionary<int, string>`; Id không có thì bỏ qua; danh sách rỗng trả rỗng, không truy vấn | frm201 (cột "Nhân viên"), frm206 ("Người ghi") | đồng ý | đồng ý (TV2 đề xuất ở PR #9 và review PR #15; khai báo ở 6.2 do TV2 viết) |
| `IUnitOfWork` | TV1 | TV1 `UnitOfWork` | `Execute(Action)`; `Execute<T>(Func<T>) : T`; lồng nhau tham gia transaction ngoài | L2, L3 | đồng ý | đồng ý (review 29/11) |
| `IClock` | TV1 | TV1 `SystemClock`; test TV2 `FixedClock` | `Now : DateTime` | mọi service | đồng ý | đồng ý (review 29/11) |
| `Employee` (hàm quyền) | TV1 | TV1 3 vai trò; TV2 `Receptionist` | 13 hàm `Can…()` trừu tượng và `EnsureCan…()` ở mục 2.2; `Receptionist` trả theo cột "Lễ tân" | Q6 | đồng ý | đồng ý (review 29/11) |

Việc TV2 cần làm khi review PR M6: xác nhận từng dòng cột "TV2" (đổi thành "đồng ý" hoặc comment chỗ muốn sửa). `ISegmentStrategy` không phải interface ranh giới (cả khai báo lẫn cài đều của TV2) nên không nằm trong biên bản.

## 7. Mẫu GoF

### 7.1 State, Factory Method [TV1]

#### State (nhóm hành vi): vòng đời phiếu yêu cầu, Q1
| Vai trò trong mẫu | Lớp | Làm gì |
|---|---|---|
| Context | `SupportTicket` | giữ trạng thái hiện tại (`State`); `Start`, `Resolve`, `Close`, `Reopen` không tự xét trạng thái mà chuyển cho `State` (ví dụ `Close(now)` gọi `State.Close(this, now)`); `MoveTo(next, now)` (internal) đổi trạng thái rồi báo observer |
| State | `TicketState` (abstract) | khai báo 4 thao tác; bản mặc định ở lớp cha **từ chối** bằng `BusinessRuleException` "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể mở lại."; `IsActive` (có tính vào tải Q2 không), `IsClosed`, `Name` (giá trị cột `tickets.State`), `DisplayName` |
| ConcreteState | `OpenState` | override `Start`: phải có người được giao, rồi `MoveTo(InProgressState)` |
| | `InProgressState` | override `Resolve`: ghi chú không rỗng, lưu ghi chú và thời điểm, `MoveTo(ResolvedState)` |
| | `ResolvedState` | override `Close` (`MoveTo(ClosedState)`) và `Reopen` (kiểm hạn `ReopenDays`, gọi `agent.EnsureCanTake`, gán người, `MoveTo(InProgressState)`) |
| | `ClosedState` | không override gì: mọi thao tác dùng bản từ chối của lớp cha, nên Đã đóng là trạng thái cuối mà không cần viết dòng nào |
| Client | `TicketService` | nạp phiếu, kiểm quyền, gọi `ticket.Close(now)`; không có `if (ticket.State == …)` |

**Vấn đề giải quyết:** không có State thì mỗi hàm của `SupportTicket` là một chuỗi `if`/`switch` theo trạng thái, và quy tắc "Đã đóng không đổi được nữa" phải lặp ở cả 4 hàm. Với State, bảng chuyển trạng thái của Q1 nằm đúng một chỗ mỗi ô: thao tác hợp lệ là một override, thao tác không hợp lệ là bản mặc định. Đọc `ResolvedState` là biết từ Đã giải quyết làm được gì.

**Live OCP:** không dùng State cho bài tập (PLAN 5.4). Thêm trạng thái mới, ví dụ "Tạm hoãn", thì phải sửa trạng thái cũ (`InProgressState` cần thêm thao tác chuyển sang Tạm hoãn), sửa CHECK của `tickets.State` và bảng chuyển trạng thái Q1. Đó chính là nhược điểm 1 dưới đây.

**Nhược điểm:**
1. **Không mở cho trạng thái mới.** State mở cho việc đổi hành vi của một trạng thái, nhưng thêm trạng thái hay thêm thao tác thì phải sửa nhiều lớp đã có: thêm thao tác "Hủy phiếu" là thêm một hàm ảo vào `TicketState` và override ở các trạng thái cho phép.
2. **Vòng đời bị rải ra 5 file.** Muốn thấy toàn cảnh phải mở cả 5 lớp hoặc xem sơ đồ trạng thái (`08-hanh-vi.md` mục 2). Với 4 trạng thái thì một `switch` cũng đọc được; mẫu chỉ đáng khi quy tắc mỗi trạng thái đủ nhiều.
3. **Nới đóng gói.** State phải sửa được dữ liệu của Context (`MoveTo`, `RecordResolution`, `RecordClosure`), nên các hàm này để `internal` thay vì `private`: code khác trong project Domain cũng gọi được.
4. **Lưu CSDL phải đổi tên ↔ lớp.** Cột `tickets.State` là chuỗi; đọc lên phải dựng lại đúng lớp trạng thái (bảng đăng ký thay `switch` của `TicketState.FromName`, PLAN 5.4).

#### Factory Method (nhóm khởi tạo): tạo đúng loại phiếu, Q3
| Vai trò trong mẫu | Lớp | Làm gì |
|---|---|---|
| Creator | `TicketFactory` (abstract, BLL) | `TypeKey` (giá trị cột `tickets.Type`), `DisplayName` (tên trên danh sách loại của `frm102`), `HandlingDepartmentCode`, `BaseSlaHours` (bộ phận và giờ chuẩn, trùng với lớp phiếu), `Create(customerId, title, description, priority, slaProfile, createdById, now, roomId)`, `Restore(snapshot)` |
| ConcreteCreator | `ComplaintTicketFactory`, `ServiceRequestTicketFactory`, `MaintenanceTicketFactory` | mỗi lớp `new` đúng một lớp phiếu |
| Product | `SupportTicket` (abstract) | kiểu mà service và repository làm việc |
| ConcreteProduct | `ComplaintTicket`, `ServiceRequestTicket`, `MaintenanceTicket` | giờ chuẩn SLA, bộ phận, điểm thiện chí, `Validate` riêng |
| Client | `TicketService.CreateTicket` (tạo mới), repository phiếu (dựng lại khi đọc), `Program.cs` (bảng đăng ký) | tra factory theo `TypeKey` trong bảng đăng ký; không biết lớp phiếu cụ thể |

**Vấn đề giải quyết:** service không `new` lớp phiếu cụ thể và không `switch (type)`. Danh sách loại phiếu trên `frm102`, việc tạo phiếu và việc dựng lại phiếu từ CSDL đều đọc cùng một bảng đăng ký dựng ở `Program.cs`. Cột `tickets.Type` không có CHECK (`06-erd.md` mục 2.1): tập giá trị hợp lệ do bảng đăng ký giữ.

**Live OCP (bài tập khi tắt AI): thêm `LostItemTicket` (phiếu tìm đồ thất lạc)**
1. `Domain/Tickets/LostItemTicket.cs`: `sealed class LostItemTicket : SupportTicket`, ba hằng `TypeKey = "LostItem"`, `SlaHours = 4` (ví dụ), `DepartmentCode = "HOUSE"` (buồng phòng tìm đồ); override đủ ba thuộc tính abstract của `SupportTicket`: `TypeName => TypeKey`, `BaseSlaHours => SlaHours`, `HandlingDepartmentCode => DepartmentCode`; `GoodwillPoints` và `Validate` dùng bản của lớp cha. Một constructor tạo mới, một constructor `private` nhận `TicketSnapshot` và hàm tĩnh `Restore(snapshot)` gọi nó.
2. `BLL/Factories/LostItemTicketFactory.cs`: `sealed class LostItemTicketFactory : TicketFactory`, override đủ sáu thành viên abstract: `TypeKey => LostItemTicket.TypeKey`, `DisplayName => "Tìm đồ thất lạc"`, `HandlingDepartmentCode => LostItemTicket.DepartmentCode`, `BaseSlaHours => LostItemTicket.SlaHours`, `Create` trả `new LostItemTicket(...)`, `Restore` trả `LostItemTicket.Restore(snapshot)`. `RequiresDescription`, `RequiresRoom` dùng bản của lớp cha (`false`).
3. `Program.cs`: thêm **một dòng** `new LostItemTicketFactory()` vào danh sách factory.

Không sửa: `TicketService`, `SupportTicket`, 3 factory cũ, repository phiếu, trang `frm102` (danh sách loại tự có thêm dòng), `schema.sql` (không CHECK `Type`), R2 (nhóm theo `Type`, tên lấy từ `DisplayName`). Phiếu mới tự đi qua cả State lẫn Observer: đóng phiếu tìm đồ cũng cộng 10 điểm thiện chí. Kiểm lại: chạy test cũ vẫn xanh; thêm một test "factory trả đúng lớp con" cho `LostItem`.

**Nhược điểm:**
1. **Hai cây lớp song song.** Mỗi loại phiếu cần hai lớp (phiếu + factory). Với 3 loại, một hàm tạo có bảng đăng ký kiểu `Dictionary<string, Func<…>>` ngắn hơn; Factory Method có ích khi factory làm thêm việc (ở đây: `DisplayName`, `Restore`).
2. **Tham số `Create` chung cho mọi loại.** Mọi loại nhận cùng bộ tham số; khác nhau chỉ ở chỗ phiếu sửa chữa bắt buộc có `roomId`, quy tắc đó phải viết trong constructor của lớp con chứ chữ ký không nói lên được. Loại mới cần dữ liệu riêng (ví dụ "nơi để quên đồ") thì phải đổi chữ ký `Create` của mọi factory, thêm cột vào `tickets`: lúc đó OCP không còn giữ được.
3. **Khóa là chuỗi, lỗi chỉ thấy lúc chạy.** Hai factory trùng `TypeKey`, hay CSDL có `Type` không còn factory nào, trình biên dịch không bắt được. Giảm rủi ro: `Program.cs` dựng bảng bằng `ToDictionary` (trùng khóa thì ném ngay khi khởi động); gặp `Type` lạ (CSDL hoặc request gửi tay) thì ném `BusinessRuleException` "Không tìm thấy loại phiếu yêu cầu đã chọn." (`04-quy-tac.md` mục 2.4).

### 7.2 Strategy [TV2]

| Vai trò trong mẫu | Lớp |
|---|---|
| Strategy | `ISegmentStrategy` (`Code`, `DisplayName`, `Includes`) |
| ConcreteStrategy | `VipSegment` (hạng ≥ VIP, so bằng `MembershipTier.IsAtLeast`), `LapsedGuestSegment` (lần trả phòng gần nhất cách ngày bắt đầu ≥ N ngày, N = 180 đọc từ `appsettings.json`), `BirthdayMonthSegment` (tháng sinh = tháng bắt đầu chương trình) |
| Context | `CampaignService`: nhận danh sách `ISegmentStrategy` qua constructor; `GetSegments` trả danh sách phân khúc cho ô chọn trên trang `frm206_nv_campaign`; `PreviewTargets` tìm Strategy theo `Code` người dùng chọn rồi gọi `Includes` cho từng `SegmentCandidate` |
| Client | `Program.cs` tạo 3 Strategy và đưa vào `CampaignService`; `frm206` cho Quản lý chọn phân khúc lúc chạy |

**Vấn đề giải quyết:** mỗi đợt ưu đãi chọn khách theo một cách khác. Không có Strategy thì `CampaignService` phải `switch (segmentCode)` và mỗi phân khúc mới là một lần sửa service đang chạy đúng. Có Strategy thì service chỉ biết interface, còn mỗi cách chọn khách là một lớp nhỏ test riêng được (`SegmentStrategyTests`, 11 trường hợp, không cần CSDL).

**Live OCP (bài tập khi tắt AI):** thêm `FrequentGuestSegment` (khách có ≥ 3 lần trả phòng trong 365 ngày trước ngày bắt đầu): một lớp mới cài `ISegmentStrategy`, dùng `SegmentCandidate.StayCheckOutDates`, và một dòng đăng ký trong `Program.cs`. Không sửa `CampaignService`, `frm206` hay lớp phân khúc nào đã có; ô chọn phân khúc tự có thêm dòng mới.

**Nhược điểm:**
1. **`SegmentCandidate` phải đủ dữ liệu cho mọi Strategy.** Phân khúc mới cần dữ liệu chưa có (ví dụ tổng chi tiêu) thì phải sửa cả `SegmentCandidate` lẫn truy vấn nạp nó trong `CampaignService`. Tính "mở để mở rộng" chỉ giữ được khi dữ liệu đã đủ.
2. **Lọc trong bộ nhớ.** Service nạp mọi khách rồi gọi `Includes` cho từng khách. Với vài trăm khách của bài thì nhanh; với hàng trăm nghìn khách thì nên đẩy điều kiện xuống SQL, khi đó mỗi Strategy phải sinh điều kiện `WHERE` và mất tính đơn giản.
3. **`Code` phải ổn định.** `campaigns.SegmentCode` lưu `Code` của Strategy; đổi `Code` hoặc gỡ một Strategy thì chương trình cũ không còn tên phân khúc để hiển thị (R4 chỉ còn mã).

### 7.3 Observer (cầu nối) [Chung – TV1 phát, TV2 nhận]

#### Phía phát sự kiện [TV1]
| Vai trò trong mẫu | Lớp | Làm gì |
|---|---|---|
| Subject | `SupportTicket` | giữ danh sách observer (`Attach`); `MoveTo` đổi trạng thái rồi gọi `OnStateChanged` của từng observer với một `TicketStateChange` |
| Observer | `ITicketObserver` (TV1 khai báo, `Domain/Interfaces`) | một hàm `OnStateChanged(TicketStateChange)` (mục 6.1.4) |
| ConcreteObserver | `GoodwillPointsObserver`, `InteractionLogger` (TV2) | phía nhận, mục dưới |
| Client | `Program.cs` tạo 2 observer cho mỗi request và đưa danh sách vào `TicketService`; `TicketService` gắn danh sách đó vào mỗi phiếu vừa nạp, trước khi gọi `Start`/`Resolve`/`Close`/`Reopen` | |

- **Vì sao Subject là `SupportTicket`** (giữ như code v1, khớp `05-dfd.md` mục 4): mọi lần đổi trạng thái đều đi qua `MoveTo`, nên không thao tác nào quên phát sự kiện. Nếu `TicketService` tự phát thì 4 hàm của service phải nhớ gọi.
- **Phát khi nào:** mỗi lần đổi trạng thái (Bắt đầu, Giải quyết, Đóng, Mở lại), kèm trạng thái cũ và mới. Lập phiếu và phân công không đổi trạng thái nên không phát. Theo Q12, observer của TV2 chỉ ghi dữ liệu khi `change.IsClosing`; phát ở mọi lần để observer sau này (ví dụ gửi tin cho khách khi phiếu được giải quyết) không phải sửa phía phát.
- **Giao dịch (L2):** `TicketService.Close` chạy trong `IUnitOfWork.Execute`: nạp phiếu → gắn observer → `ticket.Close(now)` (bên trong: `ResolvedState.Close` → `MoveTo` → 2 observer ghi sổ điểm, tương tác) → lưu phiếu → ghi dòng nhật ký "Đóng" → commit. Observer chạy **trước** khi phiếu và nhật ký được lưu, nhưng cả ba nằm trong một transaction nên thứ tự không đổi kết quả: lỗi ở bước nào cũng rollback hết, phiếu vẫn Đã giải quyết. (Đặc tả UC04 luồng C ở `03-use-case.md` đang ghi thứ tự "lưu phiếu, ghi nhật ký, phát sự kiện": sửa cho khớp ở PR M3.)
- **Phía phát không biết TV2 làm gì:** `TicketService` không nhắc tên `GoodwillPointsObserver`; Domain TV1 không tham chiếu Domain TV2.
- **Nhược điểm (nhìn từ phía phát):**
  1. Observer phải được gắn lại mỗi lần nạp phiếu (đối tượng sống theo request). Quên gắn thì phiếu vẫn đóng được nhưng khách không có điểm, và không có lỗi nào báo. Giảm rủi ro: `TicketService` nạp phiếu qua đúng một hàm riêng có gắn observer, và integration test L2 (TC1-11) kiểm có dòng điểm thiện chí.
  2. Gọi đồng bộ trong transaction: observer chậm làm chậm việc đóng phiếu, và giữ khóa ghi của SQLite lâu hơn (các request khác chờ `busy_timeout`).
  3. Sự kiện phát giữa chừng, trước khi phiếu được lưu. Observer nào đọc lại phiếu từ CSDL sẽ thấy trạng thái cũ; vì vậy record mang đủ dữ liệu observer cần, để observer không phải đọc bảng `tickets`.

#### Phía nhận sự kiện [TV2]
- **Observer:** `GoodwillPointsObserver` và `InteractionLogger` cài `ITicketObserver` (TV1 khai báo). `Program.cs` đăng ký hai observer vào phía phiếu yêu cầu của TV1; thêm observer mới chỉ cần một lớp và một dòng đăng ký.
- **`GoodwillPointsObserver`:** chỉ làm khi trạng thái mới là Đã đóng; ghi `PointTransaction.ForGoodwill` (điểm theo loại phiếu do TV1 tính) và gọi `Customer.EarnPoints` (có thể lên hạng; Q9, Q12).
- **`InteractionLogger`:** ghi một `Interaction` gắn `TicketId` khi phiếu được đóng, nội dung là "Đã đóng phiếu yêu cầu" kèm mã và tiêu đề phiếu.
- **Giao dịch:** cả hai chạy bên trong `IUnitOfWork.Execute` của `TicketService`; observer ném ngoại lệ thì TV1 rollback cả việc đóng phiếu (L2).
- **Không phụ thuộc ngược:** observer nhận một record (`TicketId`, `CustomerId`, trạng thái, `GoodwillPoints`, tiêu đề) chứ không nhận `SupportTicket`, nên `Domain/Customers` và `Domain/Loyalty` không tham chiếu `Domain/Tickets` (đề xuất ở 6.2, chốt ở 6.3).
- **Nhược điểm (nhìn từ phía nhận):**
  1. Thứ tự gọi observer phụ thuộc thứ tự đăng ký. Hai observer của TV2 độc lập nhau nên không sao, nhưng nếu sau này có observer cần kết quả của observer trước thì phải sửa cách đăng ký.
  2. Lỗi ở observer làm hỏng việc chính (đóng phiếu bị rollback). Ở L2 đó là chủ đích (điểm thiện chí phải đi cùng việc đóng), nhưng với một observer chỉ ghi log thì cách này quá chặt.
  3. Khó lần theo luồng khi đọc code: `TicketService` không gọi tên `GoodwillPointsObserver` ở đâu cả; phải xem `Program.cs` hoặc đặt breakpoint mới thấy ai nhận sự kiện.

## 8. Cây kế thừa và LSP

### 8.1 Cây `Employee`, `SupportTicket`, `TicketState` [TV1]
LSP: chỗ nào dùng kiểu cha thì thay bằng bất kỳ lớp con nào cũng chạy đúng, không ép kiểu, không `is`/`as`. Mỗi cây dưới đây nêu hợp đồng của lớp cha mà mọi lớp con phải giữ.

| Cây | Lớp con | Nơi dùng kiểu cha | Hợp đồng lớp con phải giữ |
|---|---|---|---|
| `Employee` (abstract) | `Administrator`, `Manager`, `Agent` (TV1), `Receptionist` (TV2) | tham số `Employee actor` của mọi service; trang hỏi `actor.Can…()` để ẩn nút, lọc menu | `Can…()` trả `true`/`false`, không ném, không đổi dữ liệu, cùng đầu vào thì cùng kết quả; không lớp con nào override `EnsureCan…()` (không ảo) |
| `SupportTicket` (abstract) | `ComplaintTicket`, `ServiceRequestTicket`, `MaintenanceTicket` | `TicketService`, repository, R1, R2 chỉ biết `SupportTicket`; `ticket.Validate(roomInActiveStay)`, `BaseSlaHours`, `GoodwillPoints` gọi đa hình | `BaseSlaHours` > 0; `Validate` chỉ ném `ValidationException`/`BusinessRuleException` khi phiếu sai quy tắc của loại đó (hợp đồng ghi ở lớp cha), không đổi dữ liệu |
| `TicketState` (abstract) | `OpenState`, `InProgressState`, `ResolvedState`, `ClosedState` | `SupportTicket.State`; `IsActive` khi đếm tải (Q2) | thao tác hoặc chuyển trạng thái đúng bảng Q1, hoặc từ chối bằng `BusinessRuleException` (bản của lớp cha); không ném loại khác |

**LSP xuyên phân hệ: `Receptionist` đi qua `TicketService` dưới kiểu `Employee`**
- Lễ tân lập phiếu: `TicketService.CreateTicket(actor, …)` nhận `Employee`; lập phiếu không cần quyền riêng, `CreatedById = actor.Id`. `TicketService` không biết có lớp `Receptionist`.
- Lễ tân phân công phiếu (gửi POST bằng tay, vì nút đã ẩn): `TicketService.AssignManually` gọi `actor.EnsureCanAssign()` → `Receptionist.CanAssign()` (TV2 viết) trả `false` → `Employee.EnsureCanAssign` ném `AuthorizationException` "Bạn không có quyền phân công phiếu yêu cầu.". Không có `if (actor is Receptionist)` ở đâu; đây là ca đầu của TC1-14. Đóng, mở lại phiếu đi cùng đường với `CanClose`, `CanReopen`.
- Lễ tân bắt đầu xử lý phiếu: `actor.EnsureCanWorkOn(ticket.AssignedAgentId)` → `false` với mọi phiếu.
- Vì quyền là hàm trừu tượng, thêm một quyền mới làm `Receptionist` của TV2 không biên dịch được tới khi TV2 trả lời quyền đó: lỗi lộ ra lúc build, không phải lúc chạy.

**Câu hỏi hay gặp khi vấn đáp**
- *`ComplaintTicket.Validate` ném lỗi khi thiếu mô tả, còn bản của lớp cha không ném: có phải lớp con đòi hỏi hơn (vi phạm LSP)?* Không, vì hợp đồng của `SupportTicket.Validate` đã ghi "ném khi phiếu sai quy tắc của loại"; service luôn gọi `Validate` và xử lý ngoại lệ như nhau với mọi loại. Vi phạm sẽ là lớp con ném một loại ngoại lệ khác, hay đòi service gọi thêm một hàm riêng.
- *`Manager.CanWorkOn` luôn `false`, có phải lớp con "từ chối" hành vi của lớp cha?* Không: `CanWorkOn` là câu hỏi, câu trả lời `false` nằm trong hợp đồng. Lớp con vi phạm LSP khi override rồi ném `NotSupportedException`.
- *Sao `Administrator` không kế thừa `Manager`?* Quyền của Admin không phải "Quản lý cộng thêm": Admin bắt đầu, giải quyết được phiếu, Quản lý thì không. Kế thừa `Manager` rồi override ngược lại làm cây khó đọc; 4 vai trò ngang hàng dưới `Employee` thì mỗi lớp đọc một lần là đủ.

### 8.2 Cây `MembershipTier` [TV2]
- `MembershipTier` (abstract) có 4 lớp con `StandardTier`, `SilverTier`, `GoldTier`, `VipTier`. Mỗi lớp con chỉ trả số liệu của mình (`Name`, `MinPoints`, `EarnRate`, `SlaFactor`, `PriorityBoost`) và hạng kế tiếp (`Next()`); phép tính dùng chung nằm ở lớp cha (`PointsFor`, `IsAtLeast`).
- **LSP:** mọi nơi dùng kiểu cha và không ép kiểu: `Customer.Tier`, `Reward.MinTier`, `SegmentCandidate.Tier`, `VipSegment` (gọi `IsAtLeast`, không `is VipTier`), `CustomerDirectory` trả `SlaFactor`/`PriorityBoost` cho TV1. Thay một hạng bằng hạng khác thì mọi hàm vẫn giữ hợp đồng: `PointsFor` không âm, `Next()` của `VipTier` trả `null` (hạng cao nhất).
- `ISegmentStrategy` có 3 lớp cài đặt; `CampaignService` chỉ biết interface.
- **LSP xuyên phân hệ:** `Receptionist` (TV2) đi qua `TicketService` (TV1) dưới kiểu `Employee`, không bị ép kiểu.

# 10. Kiểm thử

Module M8 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.7). Mã ca test: TV1 `TC1-01…TC1-14`, TV2 `TC2-01…TC2-14` (01–10 unit, 11–14 integration).

## 1. Chiến lược (unit / integration, Fake, IClock, tiêm lỗi) [Chung – TV1]
Nguồn: `docs/PLAN.md` mục 5.8; luật test ở `CLAUDE.md` ("Luật làm việc"). Mục này áp cho cả hai người.

**Số lượng.** 28 ca = mỗi người 10 unit + 4 integration. Mã `TCx-01`…`TCx-10` là unit, `TCx-11`…`TCx-14` là integration. Một mã TC là một ý cần chứng minh; trong code một mã có thể gồm vài `[Fact]` hoặc một `[Theory]` nhiều dòng `[InlineData]` (mỗi giá trị biên một dòng). Đếm định mức theo mã TC.

**Hai mức test.**
| | Unit | Integration |
|---|---|---|
| Kiểm cái gì | quy tắc trong lớp Domain; service với phân hệ kia thay bằng Fake | luồng qua nhiều bảng và nhiều lớp: transaction, rollback, truy vấn báo cáo, kiểm quyền ở service |
| CSDL | không | SQLite tạm: một file mới cho mỗi lớp test, tạo từ `Database/schema.sql` (+ `seed.sql` hoặc bộ dữ liệu riêng của ca), xóa khi xong |
| Phân hệ kia | Fake viết tay | lớp thật nếu đã có; trước đó Fake |
| Thời gian | `FixedClock` | `FixedClock` |
| Chạy | `dotnet test HotelCRM.sln`, vài giây | cùng lệnh |

**Fake.** Viết tay trong `tests/HotelCRM.Tests/Fakes/`, không dùng thư viện mock (gói NuGet chỉ có bộ xUnit mặc định). Fake chỉ trả dữ liệu mà test khai báo trước, không chứa quy tắc, nên test đỏ thì lỗi nằm ở code đang test, không ở Fake. Bên dùng interface viết Fake của interface do người kia cài: TV1 viết `FakeCustomerDirectory`, `FakeStayLookup` (đã có từ v1); TV2 viết `FakeTicketQuery` (đã có), `FakeSurveyScheduler`, `FakeCustomerCareStats`. Mỗi người có ít nhất 2 ca dùng Fake của interface người kia cài; lớp cài thật của người kia được kiểm lại trong integration khi đã có.

**`IClock`.** Mọi quy tắc theo thời gian (hạn SLA, mở lại trong `ReopenDays`, quá hạn, ngày nhận phòng, phân khúc theo ngày) lấy "bây giờ" từ `IClock`. Test dùng `FixedClock` đặt giờ cụ thể, nên ca biên như "đúng 17/11/2026 10:00" và "10:01" chạy ra cùng kết quả ở mọi máy, mọi ngày. `FixedClock` thuộc hạ tầng test dùng chung của TV2 (PLAN 3.1).

**Integration.** Hạ tầng dùng chung do TV2 viết sau khi TV1 có `DatabaseInitializer` (PLAN 3.1): tạo file SQLite tạm, chạy `schema.sql` rồi nạp dữ liệu, bật `PRAGMA foreign_keys=ON`. Kết quả kiểm bằng cách **đọc lại CSDL qua một kết nối mới**, không tin đối tượng còn trong bộ nhớ; với ca rollback đây là cách duy nhất biết dữ liệu thật sự không bị ghi. Ca báo cáo (R2, R5) nạp bộ dữ liệu nhỏ ở mục 4, 5 thay cho `seed.sql`, để mỗi ô kỳ vọng tính tay được.

**Kỹ thuật chọn ca.**
- **EP** (phân lớp tương đương): mỗi lớp giá trị hợp lệ, không hợp lệ lấy một đại diện (mỗi loại phiếu, mỗi hạng khách, mỗi vai trò).
- **BVA** (giá trị biên): lấy đúng ngưỡng và hai bên ngưỡng. Ngưỡng chính của TV1: `ReopenDays` = 7 ngày, `MaxActiveTickets` = 5 phiếu, điểm 1–5, hạn SLA (đúng bằng hạn là kịp).
- **State** (chuyển trạng thái): đi hết vòng đời hợp lệ và thử thao tác ở trạng thái không cho phép.
- **Ngoại lệ:** kiểm đúng loại (`ValidationException`, `BusinessRuleException`, `AuthorizationException`) và đúng câu thông báo bản chuẩn ở `04-quy-tac.md`.
- **RBAC:** gọi thẳng service (không qua trang) với từng vai trò; bị chặn thì CSDL không đổi.
- **Rollback:** cho một bước giữa giao dịch ném ngoại lệ, đọc lại CSDL: không bước nào được ghi.
- **Tính tay:** so với bảng tính tay (Q3 ở `04-quy-tac.md`, mục 4 và 5 file này).

**Giá trị kỳ vọng lấy từ bảng tính tay**, không chép công thức của code vào test: nếu test tính lại bằng đúng công thức đó thì code sai, test cũng sai theo và vẫn xanh.

**Tên test** theo kiểu v1 `Hàm_ĐiềuKiện_KếtQuả` (ví dụ `Reopen_AfterReopenDays_ThrowsBusinessRule`). Mỗi test gắn `[Trait("TC", "TC1-04")]` (có sẵn trong xUnit) để chạy riêng một ca khi vấn đáp: `dotnet test --filter TC=TC1-04`.

**Tiêm lỗi.** Mỗi người tự tiêm lỗi vào code của mình theo bảng ở mục 6: tiêm từng lỗi một, chạy test, ca tương ứng phải đỏ; bỏ lỗi thì xanh lại. Ca không đỏ là test hình thức và phải sửa. Làm khi code xong (P3–P4), ghi kết quả vào mục 6.

**Ngoài test tự động.** Trang Razor bấm thử bằng tay theo luồng của UC (mỗi trang ở `09-giao-dien.md` mục 2–4); file Excel xuất ra mở bằng Excel/LibreOffice để kiểm tiêu đề, ngày xuất, dòng tổng.

## 2. Ma trận ca test TC1-01…TC1-14 [TV1]
Danh sách ca theo cột TV1 của `docs/PLAN.md` mục 5.8, đánh mã theo đúng thứ tự ở đó; mã và quy tắc khớp cột "Ca test" của `04-quy-tac.md` mục 3 (PR #12). Câu thông báo là bản chuẩn ở `04-quy-tac.md`. Cột cuối ghi tên lớp test dự kiến; tên lớp, hàm Domain và service chốt theo M6 (`07-thiet-ke-lop.md` mục 3, PR #15). Ngưỡng dùng trong mọi ca: `ReopenDays` = 7, `MaxActiveTickets` = 5 (đọc từ `appsettings.json`, test truyền thẳng giá trị). Lỗi tiêm thử của từng ca ở mục 6.

| TC | Loại | Kỹ thuật | Q/UC/R/L | Dữ liệu vào | Kết quả mong đợi | Fake | Lớp test dự kiến (chốt theo M6) |
|---|---|---|---|---|---|---|---|
| TC1-01 | Unit | State | Q1, UC04 (A, B, C) | Phiếu Khiếu nại 12 ở trạng thái Mới, đã giao An; `FixedClock` 20/11/2026 08:00. (a) `Start` → `Resolve("Đã đổi phòng cho khách")` lúc 10:00 → `Close` lúc 11:00. (b) Phiếu Mới chưa giao gọi `Start`. (c) Phiếu Mới gọi `Resolve` (bỏ bước) | (a) Mới → Đang xử lý → Đã giải quyết → Đã đóng; `ResolvedAt` = 20/11/2026 10:00, `ResolutionNote` đúng câu đã nhập, `ClosedAt` = 11:00. (b) `BusinessRuleException` "Phiếu yêu cầu 12 chưa được phân công, không thể bắt đầu xử lý.", vẫn Mới. (c) `BusinessRuleException` "Phiếu yêu cầu 12 đang ở trạng thái Mới, không thể giải quyết.", vẫn Mới | – | `TicketStateTests` |
| TC1-02 | Unit | BVA chuỗi, Ngoại lệ | Q1, UC04 (B, E4) | Phiếu Đang xử lý; `Resolve` với ghi chú `null` / `""` / `"   "` / `"x"` | ba ca đầu → `ValidationException` "Cần nhập ghi chú cách giải quyết.", phiếu vẫn Đang xử lý, `ResolvedAt` và `ResolutionNote` vẫn trống; `"x"` → Đã giải quyết | – | `TicketStateTests` |
| TC1-03 | Unit | State, Ngoại lệ | Q1, UC04 (E7) | Phiếu 12 Đã đóng (giao An); gọi lần lượt `Start`, `Resolve`, `Close`, `Reopen`, `AssignTo(Bình)` | cả 5 → `BusinessRuleException` theo mẫu "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể {thao tác}.", ví dụ "… không thể mở lại."; `State`, `ClosedAt`, `AssignedAgentId` không đổi | – | `TicketStateTests` |
| TC1-04 | Unit | BVA thời gian | Q1, UC04 (D, E6) | Phiếu 12 giải quyết lúc 10/11/2026 10:00; mở lại giao cho An (đang giữ 0 phiếu) lúc 17/11/2026 09:59 / 10:00 / 10:01 | 09:59 và 10:00 → Đang xử lý, `ResolvedAt` và `ResolutionNote` cũ giữ nguyên; 10:01 → `BusinessRuleException` "Phiếu yêu cầu 12 chỉ mở lại được trong 7 ngày sau khi giải quyết (đến 17/11/2026 10:00).", vẫn Đã giải quyết | – | `TicketStateTests` |
| TC1-05 | Unit | BVA số đếm | Q2, Q1, UC03, UC04 (D, E8) | (a) `Agent.CanTake(activeCount, 5)` với 4 / 5. (b) Phiếu Mới `AssignTo(Trần Văn Bình, activeCount: 4 / 5, max: 5)`. (c) Phiếu Đã giải quyết (đang giao An) `Reopen(…, agent: Bình, activeCount: 4 / 5, max: 5)` trong hạn mở lại | (a) `true` / `false`. (b) 4 → giao cho Bình; 5 → `BusinessRuleException` "Nhân viên Trần Văn Bình đang giữ 5 phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa 5 phiếu.", phiếu vẫn chưa giao. (c) 4 → Đang xử lý, giao Bình; 5 → cùng câu lỗi, phiếu vẫn Đã giải quyết và vẫn giao An | – | `TicketRuleTests` |
| TC1-06 | Unit | Tính tay, BVA thời điểm | Q3, R2 | (a) 6 phiếu ví dụ của Q3 (`04-quy-tac.md`), lập 20/11/2026 08:00, hệ số hạng truyền thẳng vào hàm. (b) Phiếu 1 (hạn 20/11/2026 17:00): giải quyết lúc 17:00 / 17:01. (c) Phiếu 1 còn Mới, xem lúc 17:00 / 17:01. (d) **Phiếu mở lại:** phiếu 1 giải quyết 16:00, mở lại 16:30, xem lúc 17:30 khi đang xử lý | (a) `Priority` và `DueAt` khớp bảng Q3: Cao 17:00; Trung bình 21/11 05:36; Khẩn 09:00; Thấp 21/11 08:00; Cao 14:00; Khẩn 10:15. (b) `IsOverdue` = `false` / `true`. (c) `false` / `true`. (d) `IsOverdue` = `true` (code v1 trả `false` vì xét `ResolvedAt` cũ, lỗi ghi ở Q3) | – | `TicketRuleTests` |
| TC1-07 | Unit | EP, Ngoại lệ | Q4, UC02, L1 | `FakeStayLookup`: khách 5 đang ở phòng 305. `TicketService.CreateTicket` phiếu Sửa chữa của khách 5: phòng 305 / phòng 306 / không chọn phòng; phiếu Khiếu nại của khách 5 không chọn phòng | 305 → lập được, `RoomId` = 305; 306 → `BusinessRuleException` "Phòng đã chọn không thuộc lượt lưu trú đang ở của khách này."; không phòng → `ValidationException` "Phiếu sửa chữa phải chọn phòng cần sửa."; Khiếu nại không phòng → lập được. Ca lỗi: repository không nhận phiếu nào | `FakeStayLookup`, `FakeCustomerDirectory` | `TicketServiceTests` |
| TC1-08 | Unit | EP theo hạng, BVA mức trần | Q3, UC02, L1 | `FakeCustomerDirectory` trả hồ sơ SLA của 4 khách: Standard (1,0; +0), Silver (0,9; +0), Gold (0,75; +1), VIP (0,5; +2). `FixedClock` 20/11/2026 08:00. Lập phiếu Khiếu nại mức chọn Trung bình cho cả 4 khách; VIP chọn Cao; Gold chọn Khẩn; khách 31 (Fake không có) | mức lưu / hạn: Standard Trung bình / 21/11 08:00; Silver Trung bình / 21/11 05:36; Gold Cao / 20/11 17:00; VIP Khẩn / 20/11 11:00; VIP chọn Cao → Khẩn (dừng ở Khẩn, không lỗi) / 11:00; Gold chọn Khẩn → Khẩn / 12:30. Khách 31 → `BusinessRuleException` "Không tìm thấy khách hàng 31.", không phiếu nào được lưu | `FakeCustomerDirectory` | `TicketServiceTests` |
| TC1-09 | Unit | BVA điểm, EP tiêu chí, State | Q5, UC05 | Phiếu khảo sát 7 đang Chờ; 5 tiêu chí đang dùng (Sạch sẽ, Thái độ phục vụ, Tiện nghi phòng, Ăn uống, Giá trị so với giá tiền). (a) chấm 5, 4, 4, 3, 5. (b) "Sạch sẽ" = 0 / 1 / 5 / 6, các tiêu chí khác = 3. (c) chỉ chấm 4 tiêu chí (thiếu Ăn uống). (d) thêm tiêu chí 9 (đã ngưng). (e) ghi lần hai cho phiếu đã khảo sát | (a) Đã khảo sát, `CompletedAt` = giờ `FixedClock`, 5 điểm, điểm TB 4,2. (b) 1 và 5 → được; 0 và 6 → `ValidationException` "Điểm tiêu chí "Sạch sẽ" phải từ 1 đến 5.". (c) `ValidationException` "Chưa chấm điểm tiêu chí: Ăn uống.". (d) `ValidationException` "Tiêu chí 9 không còn dùng trong phiếu khảo sát.". (e) `BusinessRuleException` "Phiếu khảo sát 7 đã được ghi ngày 20/11/2026, không ghi lại được.". Mọi ca lỗi: phiếu vẫn Chờ, không có điểm nào | – | `SatisfactionSurveyTests` |
| TC1-10 | Unit | EP (mỗi loại một lớp) | Q3, UC02 (Factory Method) | Bảng đăng ký 3 factory như ở `Program.cs`; tạo phiếu loại `Complaint`, `ServiceRequest`, `Maintenance`; loại `LostItem` chưa đăng ký | đúng lớp con `ComplaintTicket`, `ServiceRequestTicket`, `MaintenanceTicket`; `BaseSlaHours` 24 / 8 / 12; bộ phận `GUEST` / `HOUSE` / `ENG`; `GoodwillPoints` 50 / 10 / 10. `LostItem` → `BusinessRuleException` "Không tìm thấy loại phiếu yêu cầu đã chọn." (`04-quy-tac.md` mục 2.4) | – | `TicketFactoryTests` |
| TC1-11 | Integration | Luồng đầy đủ | L2, Q1, Q12, UC04 (C) | CSDL tạm từ `schema.sql` + `seed.sql`; phiếu Khiếu nại 30 của khách 5, Đã giải quyết 24/11/2026 10:00, 4 dòng nhật ký, chưa có dòng điểm hay tương tác gắn phiếu (phiếu 12 không dùng nữa: seed của TV2, PR #82, đã có dòng Thiện chí cho phiếu 12); `FixedClock` 25/11/2026 09:00; Quản lý (nhân viên 2) gọi `TicketService.Close(quanLy, 30)`; `CustomerDirectory`, `StayLookup` và hai observer thật của TV2 đăng ký như `Program.cs` (điểm trước, tương tác sau) | đọc lại CSDL qua kết nối mới: `tickets` 30 Đã đóng, `ClosedAt` = 25/11/2026 09:00; `ticket_logs` của phiếu 30 thành 5 dòng, dòng mới: Đóng, Đã giải quyết → Đã đóng, nhân viên 2, lúc 25/11/2026 09:00; `point_transactions` có 1 dòng khách 5, Thiện chí +50, `TicketId` = 30, lúc 25/11/2026 09:00; `interactions` có 1 dòng khách 5, kênh Hệ thống, `TicketId` = 30, không có nhân viên | – (observer thật của TV2) | `TicketServiceIntegrationTests` |
| TC1-12 | Integration | Rollback | L2, UC04 (E10) | Như TC1-11; đăng ký thêm, giữa `GoodwillPointsObserver` và `InteractionLogger`, một observer ném ngoại lệ (`ThrowingTicketObserver`, lớp chỉ có trong test) | ngoại lệ tới người gọi; đọc lại CSDL qua kết nối mới: phiếu 30 vẫn Đã giải quyết, `ClosedAt` trống; số dòng `ticket_logs`, `point_transactions`, `interactions` bằng trước khi gọi (dòng điểm thiện chí đã ghi trong giao dịch cũng mất) | `ThrowingTicketObserver` | `TicketServiceIntegrationTests` |
| TC1-13 | Integration | Tính tay | R2, Q3, UC06 | CSDL tạm từ `schema.sql` + bộ dữ liệu mục 4.2 (không nạp `seed.sql`); `FixedClock` 25/11/2026 12:00; Quản lý gọi `CustomerCareReportService.GetTicketSla(quanLy, 01/10/2026, 30/11/2026)` | ba bảng nhóm và bảng chéo khớp từng ô của mục 4.3, kể cả dòng tổng; phiếu 10 (lập 30/09) không có mặt | `FakeCustomerDirectory` (hạng theo lô) tới khi `CustomerDirectory` của TV2 xong | `CustomerCareReportIntegrationTests` |
| TC1-14 | Integration | RBAC | Q6, Q2, UC03, UC04 (E1, E2) | CSDL tạm có seed; tài khoản 4 vai trò; An giữ 4 phiếu đang mở + 3 phiếu Đã giải quyết. (a) Lễ tân `AssignManually(phiếu Mới, An)`. (b) CSKH Bình `Start` phiếu đang giao An. (c) CSKH An `Close` phiếu Đã giải quyết. (d) Admin làm lại (a) và (b). (e) Admin `Start` phiếu Mới chưa giao ai | (a) `AuthorizationException` "Bạn không có quyền phân công phiếu yêu cầu."; (b) "Chỉ nhân viên được giao mới bắt đầu, giải quyết được phiếu yêu cầu này."; (c) "Bạn không có quyền đóng phiếu yêu cầu."; ba ca này CSDL không đổi. (d) thành công: An giữ 5 phiếu (phiếu Đã giải quyết không tính, Q2); nhật ký ghi Admin là người làm. (e) `BusinessRuleException` "… chưa được phân công, không thể bắt đầu xử lý." (qua quyền, bị quy tắc chặn) | – | `TicketRbacIntegrationTests` |

### 2.1 Giá trị biên và vì sao chọn
| Biến | Ngưỡng | Giá trị thử | Ca | Vì sao chọn |
|---|---|---|---|---|
| Thời điểm mở lại | giải quyết + `ReopenDays` (17/11/2026 10:00) | 09:59 · 10:00 · 10:01 | TC1-04 | quy tắc là "≤": đúng mốc phải được, quá một phút phải bị chặn. Bắt lỗi `<` thay `<=`, lỗi so theo ngày (bỏ giờ) và lỗi lấy `ClosedAt` hay `CreatedAt` làm mốc |
| Số phiếu đang mở khi phân công | `MaxActiveTickets` = 5 | 4 · 5 | TC1-05 (b) | 4 là giá trị cuối còn nhận (thành 5), 5 là giá trị đầu bị chặn; bắt lỗi `>` thay `>=` |
| Số phiếu đang mở khi mở lại | 5 | 4 · 5 | TC1-05 (c), TC1-14 (d) | mở lại cũng là giao việc (Q1, Q2); bắt lỗi quên kiểm tải ở `ResolvedState.Reopen` (cách của v1). TC1-14 thêm 3 phiếu Đã giải quyết để bắt lỗi đếm cả phiếu không còn mở |
| Điểm tiêu chí | 1–5 | 0 · 1 · 5 · 6 | TC1-09 (b) | hai biên trong (1, 5) phải được, hai giá trị ngay ngoài (0, 6) phải lỗi; bắt lỗi `< 0` thay `< 1`, `> 6` thay `> 5` |
| Số tiêu chí đã chấm | 5 tiêu chí đang dùng | 4 · 5 | TC1-09 (a), (c) | thiếu một tiêu chí là ca biên của "chấm đủ"; bắt lỗi chỉ kiểm các điểm được gửi lên |
| Ghi chú giải quyết | không rỗng sau khi cắt khoảng trắng | `null` · `""` · `"   "` · `"x"` | TC1-02 | `"   "` bắt lỗi chỉ kiểm `null` hoặc rỗng; `"x"` là chuỗi hợp lệ ngắn nhất |
| Thời điểm giải quyết so với hạn SLA | `DueAt` (đúng bằng hạn là kịp) | 17:00 · 17:01 | TC1-06 (b), (c); R2 phiếu 1 | bắt lỗi `>=` thay `>` |
| Mức ưu tiên sau khi nâng | trần Khẩn | VIP chọn Cao (Cao + 2 bậc); Gold chọn Khẩn | TC1-08 | cộng bậc vượt quá mức cuối phải dừng ở Khẩn, không lỗi chỉ số |
| Ngày lập so với khoảng lọc R2 | 01/10/2026 00:00 | phiếu lập 30/09/2026 23:30 | TC1-13 | bắt lỗi lọc theo ngày giải quyết hoặc quên lọc |

### 2.2 Ca dùng Fake của interface TV2 cài
- **TC1-07:** `FakeStayLookup` (Q4) và `FakeCustomerDirectory` (để `Create` tính được hạn).
- **TC1-08:** `FakeCustomerDirectory` (hệ số SLA, số bậc nâng theo hạng; khách không tồn tại).
- **TC1-13:** `FakeCustomerDirectory` trả hạng theo lô, tới khi `CustomerDirectory` của TV2 xong (PLAN: 8/12).
- Ca Q4 theo trạng thái booking (Đã đặt, Đang ở, Đã trả phòng; `04-quy-tac.md` Q4 "Giá trị biên") do `StayLookup` của TV2 quyết định; Fake chỉ trả `true`/`false`, nên TC1-07 không kiểm được phần này.

### 2.3 Trạng thái so với code
Test v1 của TV1 (`tests/HotelCRM.Tests/Tickets/`) dùng lại và sửa theo v2 ở P2:

| Test v1 | Thuộc ca | Việc ở P2 |
|---|---|---|
| `TicketStateTests.Start_OpenTicketWithAgent_MovesToInProgress`, `Resolve_InProgressWithNote_MovesToResolved`, `Close_ResolvedTicket_MovesToClosed`, `Start_WithoutAgent_ThrowsBusinessRule` | TC1-01 | gộp thành luồng (a), (b); thêm (c) |
| `TicketStateTests.Resolve_ClosedTicket_ThrowsBusinessRule` | TC1-03 | mở rộng ra cả 5 thao tác |
| `TicketStateTests.Reopen_AfterReopenDays_ThrowsBusinessRule` | TC1-04 | thêm hai mốc 09:59, 10:00; thêm người được giao theo chữ ký mới của `Reopen` |
| `TicketRuleTests.AssignTo_AgentAtMaxActive_ThrowsBusinessRule` | TC1-05 | thêm ca 4 phiếu và ca mở lại |
| `TicketRuleTests.CalculateDueAt_ComplaintBoostedToHighFactor075_Returns9Hours` | TC1-06 | chính là phiếu 1 của bảng Q3; thêm 5 phiếu còn lại và `IsOverdue` |
| `TicketServiceTests.CreateTicket_MaintenanceRoomNotInActiveStay_ThrowsBusinessRule` | TC1-07 | thêm ca đúng phòng, không chọn phòng |
| `TicketServiceTests.Close_ByAgent_ThrowsBusinessRule` | TC1-14 (c) | v2 chặn quyền bằng `AuthorizationException`, không còn `BusinessRuleException`; đổi kỳ vọng là sửa test có sẵn, hỏi trước khi sửa |
| `TicketFactoryTests.Create_EachFactory_ReturnsMatchingSubclass` | TC1-10 | thêm giờ chuẩn, bộ phận, điểm thiện chí, loại chưa đăng ký |

Bảng trên là việc làm ở P2 (để tra lịch sử). Trạng thái rà ngày 09/12/2026 (P4-M2) trên `v2` = `8974702`: đủ 14 ca, mỗi hàm test gắn `[Trait("TC", "TC1-xx")]`. `dotnet test --filter "TC~TC1"` chạy 43 hàm (74 ca, tính mỗi dòng `InlineData`), xanh hết; cả bộ 542 test xanh. 10 ca unit (thư mục `tests/HotelCRM.Tests/Tickets/`, `Surveys/`) không chạm CSDL; 4 ca integration (`Integration/`) chạy trên CSDL SQLite tạm (`TestDatabase`).

| TC | Lớp test (file) | Số hàm / số ca | Ghi chú |
|---|---|---|---|
| TC1-01 | `TicketStateTests` (`Tickets/TicketStateTests.cs`) | 3 / 3 | (a) `Lifecycle_…`, (b) `Start_UnassignedTicket_…`, (c) `Resolve_OpenTicket_…` |
| TC1-02 | `TicketStateTests` | 2 / 4 | `null`, `""`, `"   "` là ba dòng của một `Theory`; `"x"` một hàm riêng |
| TC1-03 | `TicketStateTests` | 1 / 5 | một `Theory`, 5 thao tác |
| TC1-04 | `TicketStateTests` | 2 / 3 | 09:59, 10:00 một `Theory`; 10:01 một hàm |
| TC1-05 | `TicketRuleTests` (`Tickets/TicketRuleTests.cs`) | 5 / 6 | (a) `CanTake_…`; (b) `AssignTo_AgentHolding4/5_…`; (c) `Reopen_ToAgentHolding4/5_…` |
| TC1-06 | `TicketRuleTests` | 4 / 11 | (a) 6 phiếu bảng Q3; (b), (c) hai mốc 17:00, 17:01; (d) phiếu mở lại |
| TC1-07 | `TicketServiceTests` (`Tickets/TicketServiceTests.cs`) | 4 / 4 | `FakeStayLookup`, `FakeCustomerDirectory` |
| TC1-08 | `TicketServiceTests` (4 hàm), `TicketRuleTests.RaisePriority_…` (1 hàm) | 5 / 17 | `FakeCustomerDirectory`; thêm hai hàm `PreviewDueAt_…` (thẻ xem trước hạn ở frm102 khớp phiếu đã lưu) và `RaisePriority_…` (trần Khẩn) |
| TC1-09 | `SatisfactionSurveyTests` (`Surveys/SatisfactionSurveyTests.cs`) | 7 / 9 | thêm ca chấm một tiêu chí hai lần |
| TC1-10 | `TicketFactoryTests` (`Tickets/TicketFactoryTests.cs`) | 2 / 4 | |
| TC1-11 | `TicketServiceIntegrationTests` (`Integration/TicketServiceIntegrationTests.cs`) | 1 / 1 | phiếu 30, observer thật của TV2 (P3-M9) |
| TC1-12 | `TicketServiceIntegrationTests` | 1 / 1 | `ThrowingTicketObserver` (`Fakes/`) |
| TC1-13 | `CustomerCareReportIntegrationTests` (`Integration/CustomerCareReportIntegrationTests.cs`) | 1 / 1 | dùng `CustomerDirectory` thật của TV2 thay `FakeCustomerDirectory` (TV2 đã xong, P3-M10) |
| TC1-14 | `TicketRbacIntegrationTests` (`Integration/TicketRbacIntegrationTests.cs`) | 5 / 5 | (a), (b), (c), (d), (e) mỗi ca một hàm |

Các hàm test khác của TV1 không gắn mã TC (ví dụ `TicketServiceTests.Reopen_ForAnotherAgent_…`, `CustomerCareReportIntegrationTests.GetAgentPerformance_…` cho R1, `UnitOfWorkTests`): là test bổ sung, không thuộc ma trận 14 ca.

## 3. Ma trận ca test TC2-01…TC2-14 [TV2]
Unit test không cần CSDL, dùng Fake cho interface của phân hệ TV1 và `IClock` cố định; integration test chạy trên CSDL SQLite tạm có seed. Giá trị kỳ vọng lấy từ bảng tính tay. Lỗi tiêm thử của từng ca ở mục 6.

| TC | Loại | Kỹ thuật | Q/UC/R/L | Dữ liệu vào | Kết quả mong đợi | Fake | Lớp test dự kiến |
|---|---|---|---|---|---|---|---|
| TC2-01 | Unit | BVA độ dài, EP | Q7, UC07 | SĐT 9 / 10 / 11 số, SĐT không bắt đầu bằng 0; CCCD (Việt Nam) 11 / 12 / 13 số; hộ chiếu (Nhật) 5 / 6 / 9 / 10 ký tự; email thiếu `@` | SĐT 10 số, CCCD 12 số, hộ chiếu 6 và 9 ký tự → được; các giá trị còn lại → `ValidationException` | – | `CustomerTests` |
| TC2-02 | Unit | EP | Q7, UC07 | khách B đổi SĐT trùng khách A; khách A sửa hồ sơ giữ nguyên SĐT của mình | B → `BusinessRuleException`; A → được | – | `CustomerTests` |
| TC2-03 | Unit | BVA ngày | Q8, UC08 | phòng có booking 10–12; đặt 11–13; đặt 12–14; booking 10–12 đã hủy rồi đặt 10–12 | 11–13 → `BusinessRuleException`; 12–14 → được; 10–12 sau khi hủy → được | – | `RoomTests` |
| TC2-04 | Unit | BVA thời điểm, chuyển trạng thái | Q8, UC08 | booking Đã đặt 10–12; nhận phòng lúc 09/xx 23:59, 10/xx 00:00, 12/xx 00:00 | 10/xx 00:00 → Đang ở; hai mốc còn lại → `BusinessRuleException`, trạng thái giữ nguyên | – | `BookingTests` |
| TC2-05 | Unit | tính tay | Q9, UC08 | khách Standard 900 điểm đã tích, thành tiền 42.000.000đ; khách Silver, thành tiền 2.500.000đ | +4.200 → 5.100 điểm → Gold (lên 2 bậc); khách Silver +300 điểm | – | `MembershipTierTests`, `CustomerTests` |
| TC2-06 | Unit | tính tay | Q9, Q10, UC09 | khách Gold 5.100 điểm đã tích, số dư 5.100; đổi quà 600 điểm | số dư 4.500; điểm đã tích 5.100; vẫn Gold | – | `LoyaltyServiceTests` |
| TC2-07 | Unit | BVA số dư, EP | Q10, UC09 | quà 500 điểm: số dư 500 / 499; khách Silver đổi quà hạng Gold; quà số lượng 0; quà ngừng áp dụng | số dư 500 → được; còn lại → `BusinessRuleException`, số lượng quà không đổi | – | `RewardTests`, `PointTransactionTests` |
| TC2-08 | Unit | BVA ngày | Q11, UC10 | chương trình bắt đầu 01/12; lần trả phòng gần nhất cách 180 / 179 ngày; sinh 01/12, 31/12, 30/11; khách hạng Gold, VIP | lâu chưa quay lại: 180 có, 179 không; sinh nhật: 01/12 và 31/12 có, 30/11 không; VIP: chỉ khách VIP | – | `SegmentStrategyTests` |
| TC2-09 | Unit | EP | Q11, UC10, L4 | 4 khách thuộc phân khúc: 1 không đồng ý ưu đãi, 1 đang khiếu nại (Fake trả về), 2 hợp lệ; phân khúc không có khách nào hợp lệ | xem trước còn 2 khách, báo loại 1 + 1; danh sách rỗng → `BusinessRuleException` khi lưu | `FakeTicketQuery` | `CampaignTests`, `CampaignServiceTests` |
| TC2-10 | Unit | EP | Q13, UC07, L5 | khách có 1 phiếu yêu cầu đã đóng (Fake); khách có 1 booking đã hủy; khách chỉ nằm trong 1 chương trình chăm sóc, chưa phản hồi (chưa ở, không có phiếu); khách chỉ có 1 tương tác ghi tay; khách không có gì | bốn khách đầu → `BusinessRuleException`; khách cuối → xóa được | `FakeTicketQuery` | `CustomerServiceTests` |
| TC2-11 | Integration | luồng đầy đủ | L3, Q8, Q9, UC08 | CSDL tạm; khách Standard 900 điểm; booking Đang ở 2 đêm × 2.500.000đ; `StayService.CheckOut(lễ tân, booking)` | booking Đã trả phòng; 1 dòng sổ điểm Lưu trú +500; hạng Silver (1.400 điểm); 1 tương tác; 1 phiếu khảo sát Chờ của booking | `SurveyScheduler` thật của TV1 | `StayServiceIntegrationTests` |
| TC2-12 | Integration | Rollback | L3, UC08 | như TC2-11, `ISurveyScheduler` là Fake ném ngoại lệ | ngoại lệ tới người gọi; đọc lại CSDL: booking vẫn Đang ở, 0 dòng sổ điểm mới, hạng Standard, 0 tương tác mới | `FakeSurveyScheduler` | `StayServiceIntegrationTests` |
| TC2-13 | Integration | tính tay | R5, L6, UC11 | bộ dữ liệu ở mục 5.2; `DashboardService.GetDashboard(Employee actor, string? keyword, string? tierName)` | từng dòng và dòng tổng khớp bảng 5.3 | `FakeCustomerCareStats` để cô lập dữ liệu tính tay của R5 | `DashboardServiceIntegrationTests` |
| TC2-14 | Integration | RBAC | Q6, Q10, Q11 | tài khoản 4 vai trò; CSKH gọi `LoyaltyService.Redeem`; Lễ tân gọi `CampaignService.Create`; Admin gọi cả hai | CSKH, Lễ tân → `AuthorizationException`, CSDL không đổi; Admin → thành công | – | `RbacIntegrationTests` |

**Trạng thái so với code:**
- Đã có test trong PR #2: TC2-05 (phần `MembershipTierTests`, 11 trường hợp), TC2-07 (`RewardTests` 6, `PointTransactionTests` 3), TC2-08 (`SegmentStrategyTests` 11), phần Domain của TC2-09 (`CampaignTests` 10).
- Đợt 2 (nhánh `tv2/domain-2`, viết lại thay test v1): TC2-01 và TC2-02 (`CustomerTests`), phần `CustomerTests` của TC2-05, TC2-03 (`RoomTests`), TC2-04 (`BookingTests`), phần Domain của TC2-10 (`CustomerTests`, có ca "chỉ nằm trong chiến dịch"). Thêm `InteractionTests`.
- C-09 (22/12), kiểm thử bổ sung trong `StayPointSafetyTests` và `StayPointLimitTests`. Khách VIP 1 ở phòng 502 được nhận 2.146.468 đêm, từ chối thêm một đêm. Kiểm tra cả hai lượt đồng thời, hai lượt nối tiếp, lên hạng, rollback, khôi phục trên CSDL tạm và R3 với 2,4 tỷ điểm tích, 2,2 tỷ điểm đổi khi đọc lại Excel.
- P3 (04–05/12): phần service của TC2-10 (`CustomerServiceTests`), TC2-11 và TC2-12 (`StayServiceIntegrationTests`), TC2-06 (`LoyaltyServiceTests`).
- 05/12: phần service của TC2-09 (`CampaignServiceTests`), TC2-14 (`RbacIntegrationTests`).
- 05/12: TC2-13 (`DashboardServiceIntegrationTests`, với `FakeCustomerCareStats`). 14 mã TC2 đều đã có test.
- Ngoài 14 mã trên, PR #2 có thêm test hỗ trợ (`PointTransactionTests`, phần `CampaignTests` về ngày kết thúc và tỷ lệ phản hồi). Đếm theo định mức thì tính 14 mã TC2.
- Ca dùng Fake interface của TV1: TC2-09, TC2-10 (`FakeTicketQuery`), TC2-12 (`FakeSurveyScheduler`), TC2-13 (`FakeCustomerCareStats`).
- Rà ngày 13/12/2026 trên `v2` = `9b4318b`: đủ 14 mã gắn `[Trait("TC", "TC2-xx")]`; `dotnet test --filter "TC~TC2"` chạy 51 hàm (75 ca, tính mỗi dòng `InlineData`), xanh hết; cả bộ 575 test xanh (313 unit, 262 integration). TC2-11 chạy với `SurveyScheduler` thật của TV1; TC2-13 giữ `FakeCustomerCareStats` để cô lập bộ dữ liệu tính tay mục 5.2 (phần cài thật `CustomerCareStats` của TV1 đã kiểm riêng ở `CustomerCareStatsTests` và trên ứng dụng).

### 3.1 Kiểm thử bổ sung F6.3, Q14 (UC08) [TV2]

Các lớp sau kiểm tra dịch vụ khách sạn ngoài 14 mã TC2.

| Phạm vi | Lớp kiểm thử | Kết quả mong đợi |
|---|---|---|
| Danh mục ở frm208 | `HotelServiceServiceTests` | Admin thêm và đổi giá được. Quản lý không được lưu. Tên trùng bị từ chối. |
| Ghi lượt ở frm203 | `HotelServiceTests`, `HotelServiceServiceTests` | Chỉ ghi cho khách Đang ở, dịch vụ còn cung cấp và số lượng dương. CSKH không được ghi. |
| Giá chốt và liên kết | `HotelServiceRepositoryTests` | Đổi giá và ngừng cung cấp vẫn giữ đơn giá cũ. Khóa ngoại chặn lượt dùng trỏ tới booking không tồn tại. |

**Đối chiếu bằng tay.** Booking 58 có 3 lượt, tổng 1.710.000 đồng. Lễ tân ghi thêm 2 đơn vị dịch vụ mã 2, mỗi đơn vị 60.000 đồng. Chi tiết phải có 4 lượt với tổng 1.830.000 đồng. Kiểm tra trong `RecordUsage_ReceptionistForGuestInTheHouse_StoresUsageAtCurrentPriceAndClockTime`.

**Kiểm tra gửi lại biểu mẫu cũ (D8, #129).** Mở cùng chi tiết ở hai tab. Ghi ở tab đầu, sau đó gửi biểu mẫu cũ ở tab thứ hai. Lần gửi thứ hai không tăng số lượt và hiển thị “Danh sách dịch vụ đã thay đổi. Đóng hộp thoại, kiểm tra danh sách rồi ghi lại nếu cần.” Đóng hộp thoại, kiểm tra danh sách rồi mở lại để ghi thêm cùng dịch vụ. Lần ghi mới phải thành công.

### 3.2 Kết quả kiểm tra bản nộp

| Ngày | Phiên bản và môi trường | Kết quả |
|---|---|---|
| 26/12/2026 | `26decdc`, Windows 11 Sandbox, bản `win-x64` tự chứa, tắt mạng | Đạt 41/41 kiểm tra, gồm đăng nhập, phân quyền, L2, ghi dịch vụ, L3 và xuất Excel R1–R5. Chi tiết ở [nhật ký mục 9](../PROGRESS.md). |
| 27/12/2026 | `main` tại `9e6a320`, Windows, .NET 10 | `dotnet build -p:NuGetAudit=false` không có lỗi hoặc cảnh báo. `dotnet test --no-build` đạt 664/664 ca toàn hệ thống, không bỏ qua ca nào. |

## 4. Bảng tính tay R2 [TV1]
Đáp án cho TC1-13 (integration) và cho trang `frm106_bc_customer_care` (`09-giao-dien.md` mục 3.8). Cột theo `docs/PLAN.md` mục 5.2 (`tickets`: `Id`, `Type`, `CustomerId`, `RoomId`, `Priority`, `State`, `AssignedAgentId`, `CreatedAt`, `DueAt`, `ResolvedAt`, `ResolutionNote`, `ClosedAt`). Đã đối chiếu với `06-erd.md` mục 2.4 (PR #13): khớp cột và mọi `CHECK` (phiếu 8 Mới chưa giao; phiếu 6 mở lại vẫn giữ `ResolvedAt`, `ResolutionNote`).

### 4.1 Định nghĩa
- **Phiếu tính vào R2:** phiếu có ngày lập (`CreatedAt`) trong khoảng lọc, kể cả hai đầu ([từ 00:00, đến 23:59]). Mọi trạng thái đều tính. Phiếu yêu cầu không có trạng thái hủy.
- **Tháng:** tháng của ngày lập (`MM/yyyy`), không phải tháng giải quyết hay tháng hết hạn.
- **Hạng:** hạng **hiện tại** của khách lúc chạy báo cáo, lấy theo lô qua `ICustomerDirectory` (một lời gọi cho mọi khách). `tickets` không lưu hạng (phân hệ TV1 không giữ dữ liệu của TV2); vì vậy phiếu lập khi khách còn Silver, nay khách là Gold, nằm ở dòng Gold.
- **Hạn SLA (`DueAt`):** đọc từ CSDL, đã chốt lúc lập theo Q3; báo cáo **không tính lại** hạn theo hạng hiện tại.
- **Trễ SLA** (Q3, đúng bằng hạn là kịp):
  - phiếu Đã giải quyết hoặc Đã đóng: trễ khi `ResolvedAt` > `DueAt`;
  - phiếu Mới hoặc Đang xử lý (kể cả phiếu đã mở lại, dù vẫn còn `ResolvedAt` của lần giải quyết trước): trễ khi bây giờ > `DueAt`.
- **Bốn nhóm của bảng theo loại:** Giải quyết đúng hạn, Giải quyết trễ (phiếu Đã giải quyết/Đã đóng), Đang mở còn hạn, Đang mở quá hạn (phiếu Mới/Đang xử lý). **Trễ SLA** = Giải quyết trễ + Đang mở quá hạn.
- **Tỷ lệ trễ** = Trễ SLA / Số phiếu, định dạng `0.0%`. Dòng tổng: tổng Trễ SLA / tổng Số phiếu (không lấy trung bình các dòng).
- **Bây giờ** (`IClock`): **25/11/2026 12:00**. Khoảng lọc: **01/10/2026 – 30/11/2026**.

### 4.2 Dữ liệu
Hệ số dùng để tính hạn (Q3): giờ chuẩn Khiếu nại 24, Yêu cầu dịch vụ 8, Sửa chữa 12; hệ số ưu tiên Thấp 2,0 · Trung bình 1,0 · Cao 0,5 · Khẩn 0,25; hệ số hạng Standard 1,0 · Silver 0,9 · Gold 0,75 · VIP 0,5; nâng ưu tiên Gold +1 bậc, VIP +2 bậc.

**Khách** (dữ liệu của TV2, test chỉ nạp các cột cần cho khóa ngoại và hạng):

| Khách | Hạng hiện tại | Ghi chú |
|---|---|---|
| KH1 Hà | Standard | |
| KH2 Khoa | Silver | đang ở phòng 305 |
| KH3 Lan | Gold | đang ở phòng 1203 |
| KH4 Minh | VIP | |
| KH5 Nga | Gold | lên Gold ngày 10/11/2026; lúc lập phiếu 5 (03/11) còn Silver |

**Phiếu yêu cầu** (năm 2026; "Mức chọn" là mức nhân viên chọn, "Mức lưu" là `tickets.Priority` sau khi nâng; hạn tính theo hạng **lúc lập**):

| Id | Loại | Khách (hạng lúc lập) | Mức chọn → mức lưu | Lập lúc (`CreatedAt`) | Phép tính số giờ | Hạn (`DueAt`) | Trạng thái | Giải quyết lúc (`ResolvedAt`) |
|---|---|---|---|---|---|---|---|---|
| 1 | Khiếu nại | KH1 (Standard) | Trung bình → Trung bình | 05/10 09:00 | 24 × 1,0 × 1,0 = 24 | 06/10 09:00 | Đã đóng | 06/10 09:00 |
| 2 | Yêu cầu dịch vụ | KH2 (Silver) | Trung bình → Trung bình | 12/10 14:00 | 8 × 1,0 × 0,9 = 7,2 (7 giờ 12 phút) | 12/10 21:12 | Đã đóng | 12/10 21:13 |
| 3 | Sửa chữa, phòng 1203 | KH3 (Gold) | Cao → Khẩn | 20/10 22:00 | 12 × 0,25 × 0,75 = 2,25 (2 giờ 15 phút) | 21/10 00:15 | Đã đóng | 20/10 23:50 |
| 4 | Khiếu nại | KH4 (VIP) | Thấp → Cao | 31/10 20:00 | 24 × 0,5 × 0,5 = 6 | 01/11 02:00 | Đã đóng | 01/11 03:00 |
| 5 | Khiếu nại | KH5 (Silver) | Trung bình → Trung bình | 03/11 08:00 | 24 × 1,0 × 0,9 = 21,6 (21 giờ 36 phút) | 04/11 05:36 | Đã đóng | 04/11 05:00 |
| 6 | Yêu cầu dịch vụ | KH1 (Standard) | Thấp → Thấp | 10/11 08:00 | 8 × 2,0 × 1,0 = 16 | 11/11 00:00 | Đang xử lý (giải quyết 10/11 15:00, mở lại 13/11 10:00) | 10/11 15:00 (lần trước, còn giữ) |
| 7 | Sửa chữa, phòng 305 | KH2 (Silver) | Khẩn → Khẩn | 18/11 07:00 | 12 × 0,25 × 0,9 = 2,7 (2 giờ 42 phút) | 18/11 09:42 | Đang xử lý | – |
| 8 | Khiếu nại | KH3 (Gold) | Trung bình → Cao | 25/11 08:00 | 24 × 0,5 × 0,75 = 9 | 25/11 17:00 | Mới (chưa giao) | – |
| 9 | Yêu cầu dịch vụ | KH4 (VIP) | Trung bình → Khẩn | 22/11 10:00 | 8 × 0,25 × 0,5 = 1 | 22/11 11:00 | Đã giải quyết | 22/11 10:40 |
| 10 | Khiếu nại | KH2 (Silver) | Trung bình → Trung bình | 30/09 23:30 | 24 × 1,0 × 0,9 = 21,6 (21 giờ 36 phút) | 01/10 21:06 | Đã đóng | 02/10 08:00 |

Phiếu 6 mở lại hợp lệ: 13/11 10:00 ≤ 10/11 15:00 + 7 ngày = 17/11 15:00 (Q1). Phiếu đang giao: 1, 4, 5, 10 cho An (CSKH, Quan hệ khách hàng); 2, 6, 9 cho Bình (Buồng phòng); 3, 7 cho Cường (Kỹ thuật); phiếu 8 chưa giao. Bộ dữ liệu cần thêm 2 phòng (305, 1203) và các nhân viên trên để thỏa khóa ngoại.

**Xét trễ từng phiếu** (bây giờ = 25/11 12:00):

| Id | Xét | So sánh | Kết quả | Nhóm |
|---|---|---|---|---|
| 1 | giải quyết | 06/10 09:00 > 06/10 09:00? không (bằng hạn) | kịp | Giải quyết đúng hạn |
| 2 | giải quyết | 12/10 21:13 > 12/10 21:12? có | **trễ** | Giải quyết trễ |
| 3 | giải quyết | 20/10 23:50 > 21/10 00:15? không | kịp | Giải quyết đúng hạn |
| 4 | giải quyết | 01/11 03:00 > 01/11 02:00? có | **trễ** | Giải quyết trễ |
| 5 | giải quyết | 04/11 05:00 > 04/11 05:36? không | kịp | Giải quyết đúng hạn |
| 6 | đang mở | 25/11 12:00 > 11/11 00:00? có | **trễ** | Đang mở quá hạn |
| 7 | đang mở | 25/11 12:00 > 18/11 09:42? có | **trễ** | Đang mở quá hạn |
| 8 | đang mở | 25/11 12:00 > 25/11 17:00? không | kịp | Đang mở còn hạn |
| 9 | giải quyết | 22/11 10:40 > 22/11 11:00? không | kịp | Giải quyết đúng hạn |
| 10 | – | lập 30/09, ngoài khoảng lọc | không tính | – |

### 4.3 Kết quả kỳ vọng
Khoảng 01/10/2026 – 30/11/2026, bây giờ 25/11/2026 12:00: **9 phiếu** (1–9), **4 phiếu trễ SLA** (2, 4, 6, 7).

**Theo loại:**

| Loại | Phiếu | Số phiếu | Giải quyết đúng hạn | Giải quyết trễ | Đang mở, còn hạn | Đang mở, quá hạn | Trễ SLA | Tỷ lệ trễ |
|---|---|---|---|---|---|---|---|---|
| Khiếu nại | 1, 4, 5, 8 | 4 | 2 | 1 | 1 | 0 | 1 | 25,0% |
| Yêu cầu dịch vụ | 2, 6, 9 | 3 | 1 | 1 | 0 | 1 | 2 | 66,7% |
| Sửa chữa | 3, 7 | 2 | 1 | 0 | 0 | 1 | 1 | 50,0% |
| **Tổng** | | **9** | **4** | **2** | **1** | **2** | **4** | **44,4%** |

**Theo tháng lập:**

| Tháng | Phiếu | Số phiếu | Trễ SLA | Tỷ lệ trễ |
|---|---|---|---|---|
| 10/2026 | 1, 2, 3, 4 | 4 | 2 (2, 4) | 50,0% |
| 11/2026 | 5, 6, 7, 8, 9 | 5 | 2 (6, 7) | 40,0% |
| **Tổng** | | **9** | **4** | **44,4%** |

**Theo hạng khách (hạng hiện tại):**

| Hạng | Phiếu | Số phiếu | Trễ SLA | Tỷ lệ trễ |
|---|---|---|---|---|
| Standard | 1, 6 | 2 | 1 (6) | 50,0% |
| Silver | 2, 7 | 2 | 2 (2, 7) | 100,0% |
| Gold | 3, 5, 8 | 3 | 0 | 0,0% |
| VIP | 4, 9 | 2 | 1 (4) | 50,0% |
| **Tổng** | | **9** | **4** | **44,4%** |

**Bảng chéo loại × tháng** (số phiếu / trễ SLA; dữ liệu của biểu đồ nếu vẽ theo tháng):

| Loại | 10/2026 | 11/2026 | Tổng |
|---|---|---|---|
| Khiếu nại | 2 / 1 | 2 / 0 | 4 / 1 |
| Yêu cầu dịch vụ | 1 / 1 | 2 / 1 | 3 / 2 |
| Sửa chữa | 1 / 0 | 1 / 1 | 2 / 1 |
| **Tổng** | **4 / 2** | **5 / 2** | **9 / 4** |

Kiểm chéo: tổng ba bảng nhóm cùng ra 9 / 4; 4 + 2 + 1 + 2 = 9 phiếu ở bảng theo loại.

### 4.4 Những sai lầm bảng này bắt được
Mỗi dòng là một cách cài sai và con số nó làm lệch; TC1-13 đỏ ở ô in đậm.

| Cách cài sai | Phiếu làm lệch | Kết quả sai | Đúng |
|---|---|---|---|
| Xét trễ theo cách v1 `(ResolvedAt ?? now) > DueAt` | 6 (mở lại, còn `ResolvedAt` 10/11 15:00 trước hạn) | Trễ SLA tổng **3**; Yêu cầu dịch vụ 1; tháng 11 1; Standard 0 | 4; 2; 2; 1 |
| So `>=` thay `>` (bằng hạn tính là trễ) | 1 | Trễ SLA tổng **5**; Khiếu nại 2; tháng 10 3; Standard 2 | 4; 1; 2; 1 |
| Tính lại hạn theo hạng hiện tại thay vì đọc `DueAt` đã chốt | 5 (nay Gold: Trung bình → Cao, 24 × 0,5 × 0,75 = 9 giờ, hạn 03/11 17:00 → giải quyết 04/11 05:00 thành trễ) | Trễ SLA tổng **5**; Khiếu nại 2; tháng 11 3; Gold 1 | 4; 1; 2; 0 |
| Nhóm tháng theo ngày hết hạn hoặc ngày giải quyết thay vì ngày lập | 4 (lập 31/10, hết hạn và giải quyết 01/11) | tháng 10: **3** phiếu / 1 trễ; tháng 11: 6 / 3 | 4 / 2; 5 / 2 |
| Quên lọc khoảng ngày | 10 (lập 30/09, trễ) | Số phiếu **10**, trễ 5; Silver 3 / 3; Khiếu nại 5 / 2 | 9 / 4; 2 / 2; 4 / 1 |
| Lọc khoảng ngày theo ngày giải quyết thay vì ngày lập | 7, 8 (chưa giải quyết) mất; 10 (giải quyết 02/10) vào | Số phiếu **8**; Đang mở còn hạn 0; Silver 2 / 2 nhưng gồm phiếu 2, 10 thay vì 2, 7 | 9; 1; phiếu 2, 7 |
| Coi phiếu đang mở là chưa trễ (chỉ xét `ResolvedAt`) | 6, 7 | Trễ SLA tổng **2**; Đang mở quá hạn 0 | 4; 2 |
| Dòng tổng lấy trung bình tỷ lệ các dòng | – | bảng theo hạng: (50,0 + 100,0 + 0,0 + 50,0) / 4 = **50,0%** | 44,4% |
| Bỏ dòng hạng không có phiếu trễ | Gold | thiếu dòng Gold (3 phiếu, 0 trễ) | có dòng Gold 3 / 0 / 0,0% |

## 5. Bảng tính tay R5 – Dashboard 360 [TV2]

### 5.1 Định nghĩa
- **Số lần ở:** số booking Đã trả phòng của khách.
- **Tổng chi tiêu:** Σ (số đêm × `RatePerNight`) của các booking Đã trả phòng. Không tính Đã đặt, Đang ở, Đã hủy.
- **Số phiếu yêu cầu, số khiếu nại:** lấy từ `ICustomerCareStats.GetTicketCounts` (TV1), mọi trạng thái.
- **Điểm hài lòng TB của khách:** trung bình cộng điểm TB các phiếu đã khảo sát của khách. Điểm TB một phiếu = trung bình điểm các tiêu chí. Khách chưa có phiếu nào → để trống. Làm tròn 2 chữ số khi hiển thị.
- **Dòng tổng:** cộng các cột đếm và tiền. Cột điểm hài lòng = trung bình điểm TB của **mọi phiếu** đã khảo sát, không phải trung bình các dòng.

### 5.2 Dữ liệu
Loại phòng Deluxe đổi giá từ 1.200.000đ lên 1.500.000đ giữa B1 và B2; giá hiện tại 1.500.000đ.

| Booking | Khách | Phòng | Số đêm | Giá/đêm chốt (đ) | Trạng thái | Phiếu khảo sát (5 tiêu chí) |
|---|---|---|---|---|---|---|
| B1 | KH1 An | 305 Deluxe | 3 | 1.200.000 | Đã trả phòng | 5, 4, 5, 4, 5 |
| B2 | KH1 An | 306 Deluxe | 2 | 1.500.000 | Đã trả phòng | 4, 4, 3, 4, 5 |
| B3 | KH1 An | 305 Deluxe | 2 | 1.200.000 | Đã hủy | – |
| B4 | KH2 Bình | 201 Standard | 1 | 800.000 | Đã trả phòng | Chờ (chưa khảo sát) |
| B5 | KH2 Bình | 201 Standard | 2 | 800.000 | Đang ở | – |
| B6 | KH2 Bình | 202 Standard | 1 | 800.000 | Đã trả phòng | 3, 3, 3, 3, 3 |
| – | KH3 Chi | – | – | – | không có booking | – |

Phiếu yêu cầu (số liệu `ICustomerCareStats` trả về): KH1 3 phiếu, 1 khiếu nại; KH2 2 phiếu, 2 khiếu nại; KH3 0 phiếu.

### 5.3 Kết quả kỳ vọng

Điểm TB từng phiếu: B1 = 23 / 5 = 4,60; B2 = 20 / 5 = 4,00; B6 = 15 / 5 = 3,00.

| Mã KH | Họ tên | Số lần ở | Tổng chi tiêu (đ) | Số phiếu yêu cầu | Số khiếu nại | Điểm hài lòng TB |
|---|---|---|---|---|---|---|
| KH1 | An | 2 (B1, B2) | 3 × 1.200.000 + 2 × 1.500.000 = **6.600.000** | 3 | 1 | (4,60 + 4,00) / 2 = **4,30** |
| KH2 | Bình | 2 (B4, B6) | 800.000 + 800.000 = **1.600.000** | 2 | 2 | 3,00 / 1 = **3,00** |
| KH3 | Chi | 0 | **0** | 0 | 0 | (trống) |
| **Tổng** | | **4** | **8.200.000** | **5** | **3** | (4,60 + 4,00 + 3,00) / 3 = 3,8667 → **3,87** |

### 5.4 Những sai lầm bảng này bắt được
- **Tính chi tiêu theo giá hiện tại của loại phòng:** KH1 thành 5 × 1.500.000 = 7.500.000 (sai 900.000). Đây là lý do cần thuộc tính lịch sử `RatePerNight`.
- **Tính cả booking Đã hủy hoặc Đang ở:** KH1 thêm 2.400.000 (B3), KH2 thêm 1.600.000 (B5).
- **Tính phiếu Chờ thành 0 điểm:** KH2 thành (0 + 3,00) / 2 = 1,50.
- **Dòng tổng lấy trung bình các dòng:** (4,30 + 3,00) / 2 = 3,65 thay vì 3,87.
- **Đếm khách không có booking thành lỗi hoặc bỏ mất dòng:** KH3 phải có dòng toàn số 0 và điểm trống.

### 5.5 Bảng tính tay R3, R4 [TV2]
Dùng lại bộ dữ liệu 5.2 (An hạng Gold, Bình Silver, Chi Standard; trả phòng B1 04/10, B2 12/11, B4 02/11, B6 21/11), thêm sổ điểm và chương trình. Test: `CustomerReportQueryTests` (dữ liệu ở `CustomerReportTestData`).

**Định nghĩa R3 (TV2 chọn 04/12; cột "Điểm đã đổi" sửa theo review PR #57 của TV1):**
- Mỗi hạng một dòng, đủ 4 hạng theo thứ tự Standard → VIP, hạng không có khách vẫn có dòng 0.
- Số khách: khách đang ở hạng đó (hạng lưu trong `customers.Tier`), **không** lọc theo khoảng ngày. Hạng không có lịch sử theo kỳ (chỉ lên, không xuống), nên không biết được "khách hạng Gold trong tháng 10".
- Tổng chi tiêu: số đêm × `RatePerNight` của booking Đã trả phòng có **ngày trả thật** (`CheckedOutAt`) trong khoảng lọc, tính cả ngày cuối.
- Điểm đã tích: tổng dòng sổ điểm Lưu trú + Thiện chí ghi trong khoảng.
- Điểm đã đổi: tổng `PointsSpent` của lượt đổi **chưa hủy** (`reward_redemptions`) có **ngày đổi** (`RedeemedAt`) trong khoảng. Số không bao giờ âm; đổi lại, hủy muộn làm giảm số của kỳ có lượt đổi. Không cộng ròng sổ điểm theo ngày ghi, vì kỳ chỉ chứa dòng hoàn điểm sẽ ra số âm.

Sổ điểm thêm: An +360 (B1, 04/10), +300 (B2, 12/11), −200 (đổi Voucher spa, 15/11); Bình +80 (B4, 02/11), +80 (B6, 21/11), −100 (đổi Nước uống, 22/11 10:00), +100 (hủy lượt đổi đó, 23/11).

Bảng 1 – R3 không lọc ngày:

| Hạng | Số khách | Tổng chi tiêu (đ) | Điểm đã tích | Điểm đã đổi |
|---|---|---|---|---|
| Standard | 1 (Chi) | 0 | 0 | 0 |
| Silver | 1 (Bình) | 800.000 + 800.000 = **1.600.000** (B5 Đang ở không tính) | 80 + 80 = **160** | lượt đổi 22/11 đã hủy → **0** |
| Gold | 1 (An) | 3 × 1.200.000 + 2 × 1.500.000 = **6.600.000** (B3 Đã hủy không tính) | 360 + 300 = **660** | **200** |
| VIP | 0 | 0 | 0 | 0 |

Bảng 2 – R3 lọc 01/11/2026 – 22/11/2026:

| Hạng | Số khách | Tổng chi tiêu (đ) | Điểm đã tích | Điểm đã đổi |
|---|---|---|---|---|
| Standard | 1 | 0 | 0 | 0 |
| Silver | 1 | B4 + B6 = **1.600.000** | **160** | lượt đổi 22/11 đã hủy ngày 23/11 (ngoài khoảng) vẫn → **0** |
| Gold | 1 (vẫn đếm dù B1 ngoài khoảng) | chỉ B2 = **3.000.000** | chỉ 300 → **300** | **200** |
| VIP | 0 | 0 | 0 | 0 |

Kỳ một ngày: lọc 23/11 (chỉ có dòng hoàn điểm) → mọi hạng chi tiêu, điểm đã tích, điểm đã đổi đều **0**, số khách giữ nguyên. Lọc 15/11 → Gold đã đổi **200** (lượt đổi 10:00). Lọc 21/11 → Silver chi tiêu **800.000**, đã tích **80** (trả phòng B6 lúc 11:00).

**R4:** Số khách, Số phản hồi (mọi phản hồi, kể cả Từ chối), Quan tâm, Đặt phòng (đếm theo phản hồi); Tỷ lệ phản hồi = số phản hồi / số khách; Tỷ lệ đặt phòng = Đặt phòng / số khách; chương trình không có khách → tỷ lệ 0. Lọc theo ngày bắt đầu, tính cả hai đầu.

Bảng 3 – R4 không lọc ngày (mới bắt đầu trước):

| Chương trình | Bắt đầu | Phản hồi của từng khách | Số khách | Số phản hồi | Quan tâm | Đặt phòng | Tỷ lệ phản hồi | Tỷ lệ đặt phòng |
|---|---|---|---|---|---|---|---|---|
| 3 Mời khách cũ | 01/12 | – | 0 | 0 | 0 | 0 | **0** | **0** |
| 2 Tri ân VIP | 20/11 | An Từ chối | 1 | 1 | 0 | 0 | 1 / 1 = **100%** | **0** |
| 1 Sinh nhật tháng 10 | 01/10 | An Đặt phòng, Bình Quan tâm, Chi chưa trả lời | 3 | 2 | 1 | 1 | 2 / 3 = **66,7%** | 1 / 3 = **33,3%** |

Lọc ngày bắt đầu 02/10 – 20/11: chỉ chương trình 2 (20/11 tính cả ngày cuối; chương trình 1 bắt đầu 01/10, chương trình 3 bắt đầu 01/12).

**Những sai lầm các bảng này bắt được** (đã tiêm thử, đều đỏ): JOIN thẳng `bookings` vào khách khi cộng điểm (mỗi dòng điểm lặp theo số booking, số liệu bị nhân lên); so `CreatedAt` với ngày cuối dạng chuỗi (`'2026-11-21 11:00:00' > '2026-11-21'`, mất trọn ngày cuối); cộng ròng sổ điểm cho "Điểm đã đổi" (kỳ chỉ có dòng hoàn ra số âm); đếm cả lượt đổi đã hủy; đếm mọi phản hồi là đặt phòng; chia cho 0 khi chương trình không có khách.

## 6. Kế hoạch tiêm lỗi [mỗi người dòng của mình]
Tiêm từng lỗi vào code, chạy test: ca tương ứng phải chuyển đỏ; bỏ lỗi thì xanh lại. Ca nào không đỏ thì ca đó là "test hình thức" và phải sửa.

| TC | Lỗi tiêm thử | Nơi tiêm | Người |
|---|---|---|---|
| TC1-01 | bỏ kiểm "đã có người được giao" trong `OpenState.Start` → ca (b) đỏ; `InProgressState.Resolve` chuyển thẳng sang Đã đóng → ca (a) đỏ | `OpenState`, `InProgressState` | TV1 |
| TC1-02 | kiểm `note == null` thay cho "rỗng sau khi cắt khoảng trắng" → ca `""`, `"   "` đỏ | `InProgressState.Resolve` / `SupportTicket.Resolve` | TV1 |
| TC1-03 | cho `ClosedState` override `Reopen` (chép từ `ResolvedState`) → ca mở lại phiếu đã đóng đỏ | `ClosedState` | TV1 |
| TC1-04 | đổi `<=` thành `<` khi so với mốc mở lại → ca 10:00 đỏ; so theo ngày (bỏ phần giờ) → ca 10:01 đỏ | `ResolvedState.Reopen` | TV1 |
| TC1-05 | đổi `activeCount >= maxActive` thành `>` → ca 5 phiếu (b), (c) đỏ; bỏ lời gọi `EnsureCanTake` khi mở lại (cách v1) → ca (c) 5 phiếu đỏ | `Agent.EnsureCanTake`, `ResolvedState.Reopen` | TV1 |
| TC1-06 | dùng lại `(ResolvedAt ?? now) > DueAt` của v1 → ca (d) phiếu mở lại đỏ; nhân hệ số của mức chọn thay vì mức đã nâng → phiếu 1, 3, 5 của (a) đỏ | `SupportTicket.IsOverdue`, `SupportTicket.CalculateDueAt` | TV1 |
| TC1-07 | bỏ lời gọi `IStayLookup.IsRoomInActiveStay` (coi như luôn đúng phòng) → ca phòng 306 đỏ | `TicketService.CreateTicket` | TV1 |
| TC1-08 | bỏ cộng `PriorityBoost` → ca Gold, VIP đỏ; bỏ chặn trần Khẩn → ca VIP chọn Cao ném lỗi chỉ số, đỏ | constructor `SupportTicket`, `SupportTicket.RaisePriority` | TV1 |
| TC1-09 | đổi `score < 1` thành `score < 0` → ca điểm 0 đỏ; chỉ kiểm các điểm được gửi, không so với danh sách tiêu chí đang dùng → ca thiếu "Ăn uống" đỏ | `SatisfactionSurvey.Complete` | TV1 |
| TC1-10 | đổi `BaseSlaHours` của `ServiceRequestTicket` từ 8 thành 12; đăng ký nhầm `MaintenanceTicketFactory` cho loại `ServiceRequest` → đỏ | `ServiceRequestTicket`, bảng đăng ký factory | TV1 |
| TC1-11 | bỏ vòng phát sự kiện tới `ITicketObserver` → không có dòng điểm thiện chí, tương tác, đỏ (TC1-12 cũng đỏ: không còn ngoại lệ); bỏ ghi `ticket_logs` khi đóng → đỏ (5 dòng nhật ký thành 4). Đã tiêm 09/12 (P4-M1), đúng như kỳ vọng | `TicketService.Close` / `SupportTicket.MoveTo` | TV1 |
| TC1-12 | bỏ `IUnitOfWork.Execute` (mỗi lệnh tự commit) → dòng điểm thiện chí còn lại sau lỗi, đỏ (phiếu vẫn Đã giải quyết vì observer ném trước bước lưu phiếu); `UnitOfWork.Execute` bắt ngoại lệ rồi `Commit` thay cho `Rollback` → đỏ; nuốt ngoại lệ (commit, không ném lại) → đỏ. Chỉ xóa dòng `transaction.Rollback()` mà vẫn ném lại thì **vẫn xanh**: `finally` gọi `transaction.Dispose()`, mà hủy một giao dịch chưa commit thì Microsoft.Data.Sqlite rollback; dòng `Rollback()` là cách viết tường minh, không phải chốt chặn duy nhất. Từ khi có `UnitOfWorkRollbackTests` (chính lệnh rollback lỗi thì phải giữ cả hai lỗi), xóa dòng này làm đỏ đúng ca đó; TC1-12 vẫn xanh (thử lại 27/12). Đã tiêm 09/12 (P4-M1) | `TicketService.Close`, `UnitOfWork.Execute` | TV1 |
| TC1-13 | bốn lỗi đầu ở bảng mục 4.4 (cách xét trễ của v1, `>=`, tính lại hạn theo hạng hiện tại, nhóm tháng sai ngày) → ô in đậm tương ứng đỏ | truy vấn R2 (DAL) / `CustomerCareReportService.GetTicketSla` | TV1 |
| TC1-14 | bỏ dòng `actor.EnsureCanAssign()` → ca (a) đỏ; `Agent.CanWorkOn` trả `true` với mọi phiếu → ca (b) đỏ; đếm tải tính cả phiếu Đã giải quyết → ca (d) đỏ | `TicketService.AssignManually`, `Agent`, truy vấn đếm phiếu đang mở | TV1 |
| TC2-01 | đổi `== 12` thành `>= 12` khi kiểm tra CCCD | `Customer` | TV2 |
| TC2-02 | bỏ điều kiện "khác chính khách đó" khi so trùng | `CustomerService` / `Customer.EnsureUnique` | TV2 |
| TC2-03 | đổi `start < b.HoldsRoomUntil(today)` thành `<=`; `HoldsRoomUntil` trả thẳng `CheckOutDate` (khách quá hạn không giữ phòng) → ca khách quá hạn đỏ | `Room.EnsureAvailable`, `Booking.HoldsRoomUntil` | TV2 |
| TC2-04 | bỏ kiểm tra `now.Date < CheckInDate` | `Booking.CheckIn` | TV2 |
| TC2-05 | bỏ vòng lặp `Next()` (chỉ lên 1 bậc) | `Customer.EarnPoints` | TV2 |
| TC2-06 | tính hạng theo số dư thay vì điểm đã tích | `Customer` / `LoyaltyService` | TV2 |
| TC2-07 | đổi `<` thành `<=` khi so số dư; trừ kho trước khi kiểm tra | `Reward.EnsureCanRedeem`, `Reward.Redeem` | TV2 |
| TC2-08 | đổi `>=` thành `>` | `LapsedGuestSegment.Includes` | TV2 |
| TC2-09 | bỏ lời gọi `ITicketQuery` | `CampaignService.PreviewTargets` | TV2 |
| TC2-10 | chỉ xét phiếu yêu cầu chưa đóng (cách của v1) | `Customer.EnsureCanBeDeleted` | TV2 |
| TC2-11 | bỏ lời gọi `ScheduleFor` | `StayService.CheckOut` | TV2 |
| TC2-12 | bỏ `IUnitOfWork.Execute` (ghi từng bước) | `StayService.CheckOut` | TV2 |
| TC2-13 | tính chi tiêu theo giá hiện tại của loại phòng; tính cả booking chưa trả phòng | truy vấn R5 (DAL) / `DashboardService` | TV2 |
| TC2-14 | bỏ dòng kiểm quyền | `LoyaltyService.Redeem`, `CampaignService.Create` | TV2 |

### 6.1 Kết quả tiêm lỗi TC1 [TV1]
Làm ngày 09/12/2026 (P4-M2) trên `v2` = `8974702`: mỗi lỗi sửa một chỗ trong code, chạy `dotnet test --filter "TC~TC1"` (74 ca), ghi ca đỏ, rồi hoàn nguyên file (không commit lỗi nào). TC1-11, TC1-12 đã tiêm ở P4-M1, ghi trong bảng trên. Cả 24 lỗi dưới đều làm đỏ ca đúng như kỳ vọng; không có ca "test hình thức".

| TC | Lỗi đã tiêm (nơi tiêm) | Ca đỏ |
|---|---|---|
| TC1-01 | `OpenState.Start` bỏ kiểm `AssignedAgentId is null` | (b) `Start_UnassignedTicket_…`; cả TC1-14 (e) |
| TC1-01 | `InProgressState.Resolve` chuyển sang `ClosedState` | (a) `Lifecycle_…`; cả TC1-02 ca `"x"` |
| TC1-02 | `InProgressState.Resolve`: `string.IsNullOrWhiteSpace(note)` → `note == null` | 2 ca `""`, `"   "` (ca `null` vẫn xanh, đúng) |
| TC1-03 | `ClosedState` override `Reopen` (gán người, chuyển Đang xử lý) | ca "mở lại" của `AnyAction_ClosedTicket_…` |
| TC1-04 | `ResolvedState.Reopen`: `now > deadline` → `now >= deadline` (tức `<=` thành `<`) | ca 10:00 |
| TC1-04 | so theo ngày: `now.Date > deadline.Date` | ca 10:01 |
| TC1-05 | `Agent.CanTake`: `activeCount < maxActive` → `<=` (tức `>=` thành `>`) | (a) ca 5, (b) ca 5, (c) ca 5 |
| TC1-05 | `ResolvedState.Reopen` bỏ `agent.EnsureCanTake(…)` (cách v1) | (c) ca 5 |
| TC1-06 | `SupportTicket.IsOverdue` dùng `ResolvedAt ?? now` (cách v1) | (d) phiếu mở lại |
| TC1-06 | hạn tính theo mức chọn, không theo mức đã nâng (constructor `SupportTicket`) | (a) các phiếu được nâng bậc; cả TC1-08 (7 ca đỏ) |
| TC1-07 | `TicketService.CreateTicket` bỏ lời gọi `IStayLookup.IsRoomInActiveStay` (coi như luôn đúng phòng) | ca phòng 306 |
| TC1-08 | constructor `SupportTicket`: `RaisePriority(…, 0)` (bỏ `PriorityBoost`) | ca Gold, VIP (và TC1-06 (a) phiếu đã nâng) |
| TC1-08 | `RaisePriority` bỏ chặn trần Khẩn | các ca cộng bậc vượt Khẩn (`ArgumentOutOfRangeException` trong `PriorityMultiplier`), `RaisePriority_…` (6 ca đỏ) |
| TC1-09 | `SatisfactionSurvey.Complete`: `Score < MinScore` → `Score < MinScore - 1` | (b) ca điểm 0 |
| TC1-09 | bỏ kiểm "chưa chấm tiêu chí đang dùng" (`missing.Count > 0` không bao giờ đúng) | (c) thiếu "Ăn uống" |
| TC1-10 | `ServiceRequestTicket.SlaHours` 8 → 12 | `Create_RegisteredType_…` ca `ServiceRequest`; cả TC1-06 (a) phiếu 2, TC1-08 `PreviewDueAt_…` |
| TC1-10 | `ServiceRequestTicketFactory.Create` tạo `MaintenanceTicket` (thay cho đăng ký nhầm factory: test dựng bảng factory riêng ở `TicketTestData`, không đọc `Program.cs`) | `Create_RegisteredType_…` ca `ServiceRequest`; cả TC1-06 (a) |
| TC1-13 | truy vấn R2 (`CustomerCareReportQuery`): phiếu đang mở xét trễ theo `COALESCE(ResolvedAt, $now) > DueAt` (cách v1) | `GetTicketSla_HandDataSet_…` |
| TC1-13 | `ResolvedAt <= DueAt` → `<`, `ResolvedAt > DueAt` → `>=` (bằng hạn tính là trễ) | `GetTicketSla_HandDataSet_…` |
| TC1-13 | nhóm tháng theo `DueAt` thay cho `CreatedAt` | `GetTicketSla_HandDataSet_…` |
| TC1-13 | bỏ lọc khoảng ngày (dòng 5 của bảng 4.4) | `GetTicketSla_HandDataSet_…` |
| TC1-14 | `TicketService.AssignManually` bỏ `actor.EnsureCanAssign()` | (a) |
| TC1-14 | `Agent.CanWorkOn` trả `true` với mọi phiếu | (b) |
| TC1-14 | truy vấn đếm tải (`TicketRepository`, `CountActiveByAgent`) tính cả phiếu Đã giải quyết | (d) |

Không tiêm được: dòng 3 của bảng 4.4 ("tính lại hạn theo hạng hiện tại") với TC1-13. Code đọc `DueAt` đã lưu, không có chỗ nào tính lại hạn để làm sai bằng một chỗ sửa; muốn thử phải viết thêm cả một phép tính hạn mới trong truy vấn. Thay bằng dòng 5 (quên lọc khoảng ngày).

### 6.2 Kết quả tiêm lỗi TC2 [TV2]
Làm ngày 13/12/2026 trên `v2` = `9b4318b`: mỗi lượt chỉ tiêm một lỗi vào code trên worktree tạm, chạy `dotnet test` theo bộ lọc của ca tương ứng (`TC~TC2` có 51 hàm, 75 ca), ghi nhận ca chuyển đỏ rồi hoàn nguyên ngay bằng `git checkout` (không commit lỗi nào, không sửa test). Cả 22 lỗi dưới đây đều biên dịch sạch và làm đỏ đúng ca kiểm thử mục tiêu; không có ca "test hình thức".

| TC | Lỗi đã tiêm (nơi tiêm) | Ca đỏ |
|---|---|---|
| TC2-01 | `Customer.ValidateProfile`: `cleanIdentity.Length != CitizenIdLength` → `< CitizenIdLength` (đổi điều kiện hợp lệ `== 12` thành `>= 12`) | `CustomerTests.Constructor_VietnameseWithInvalidCitizenId_ThrowsValidation("0012030045678")` |
| TC2-02 | `Customer.EnsureUnique`: bỏ nhánh kiểm `phoneTaken` | `CustomerTests.EnsureUnique_AnyFieldTaken_ThrowsBusinessRule(true, false, false)`; `CustomerServiceTests.Create_PhoneAlreadyUsed_…` |
| TC2-02 | `CustomerRepository.SelectDuplicates`: bỏ `AND Id <> $id` (bỏ điều kiện "khác chính khách đó" khi sửa hồ sơ) | `CustomerRepositoryWriteTests.FindDuplicates_SavedCustomerUnchanged_DoesNotClashWithItself` |
| TC2-03 | `Room.FindConflict`: `start < b.HoldsRoomUntil(today)` → `start <= b.HoldsRoomUntil(today)` | `RoomTests.EnsureAvailable_StartingOnCheckOutDay_…`, `IsAvailable_GuestDueOutToday_…`, `IsAvailable_GuestPastCheckOutDay_…` (3 ca) |
| TC2-03 | `Booking.HoldsRoomUntil`: trả thẳng `CheckOutDate` (khách quá hạn không giữ phòng) | `RoomTests.EnsureAvailable_GuestPastCheckOutDayStillInTheRoom_…`; 3 ca của `OverdueStayHoldTests` |
| TC2-04 | `Booking.CheckIn`: bỏ điều kiện `now.Date < CheckInDate` | `BookingTests.CheckIn_OutsideStay_…(2026, 12, 9, 23, 59)` |
| TC2-04 | `Booking.CheckIn`: đổi `now.Date >= CheckOutDate` thành `>` | `BookingTests.CheckIn_OutsideStay_…(2026, 12, 12, 0, 0)` |
| TC2-05 | `Customer.EarnPoints`: đổi vòng lặp `while` lên hạng thành `if` (chỉ lên tối đa 1 bậc) | `CustomerTests.EarnPoints_From900To5100_SkipsSilverAndBecomesGold` |
| TC2-06 | `LoyaltyService.Redeem` + `Customer`: tính lại điểm xét hạng và `Tier` theo số dư còn lại sau khi đổi quà | `LoyaltyServiceTests.Redeem_GoldCustomer_SpendsBalanceAndKeepsLifetimePointsAndTier` |
| TC2-06 | `CustomerRepository.SelectCustomer`: bỏ `AND p.Reason IN ($stay, $goodwill)` (tính `LifetimePoints` bằng tổng cả sổ điểm = số dư) | `CustomerRepositoryTests.FindById_CustomerWhoRedeemedRewards_LifetimePointsLeaveRedemptionsOut`, `FindByIds_…` |
| TC2-07 | `Reward.FindRedeemBlock`: `pointBalance < PointsCost` → `pointBalance <= PointsCost` | `RewardTests.Redeem_BalanceEqualToCost_…`, `CancelRedemption_SecondTime_…` |
| TC2-07 | `Reward.Redeem`: đưa `Quantity--` lên trước `EnsureCanRedeem(…)` (trừ kho trước khi kiểm tra) | `RewardTests.Redeem_BalanceOneBelowCost_ThrowsBusinessRuleAndKeepsStock`, `Redeem_OutOfStock_…` |
| TC2-08 | `LapsedGuestSegment.Includes`: đổi `>= _lapsedDays` thành `> _lapsedDays` | `SegmentStrategyTests.LapsedGuestSegment_DaysSinceLastCheckOut_IncludesFromLimit(180, true)` |
| TC2-09 | `CampaignService.PreviewTargets`: bỏ lời gọi `ITicketQuery` (`FindComplaining` trả tập rỗng) | `CampaignServiceTests.PreviewTargets_OneWithoutConsentAndOneComplaining_ShowsTheTwoOthers` |
| TC2-10 | `CustomerService.Delete`: chỉ xét khiếu nại chưa đóng (`GetCustomersWithOpenComplaints`) thay cho `HasAnyTicket` (cách v1) | `CustomerServiceTests.Delete_CustomerWithClosedTicket_ThrowsBusinessRuleAndKeepsCustomer` |
| TC2-10 | `Customer.EnsureCanBeDeleted`: bỏ kiểm `inCampaigns` | `CustomerTests.EnsureCanBeDeleted_AnyHistory_…(false, false, true, false)`; `CustomerServiceTests.Delete_CustomerOnlyInACampaign_…` |
| TC2-11 | `StayService.CheckOut`: bỏ lời gọi `_surveys.ScheduleFor(booking.Id, now)` | `StayServiceIntegrationTests.CheckOut_CheckedInBooking_AddsPointsUpgradesAndSchedulesSurvey` |
| TC2-12 | `StayService.CheckOut`: bỏ bọc `_unitOfWork.Execute` (mỗi lệnh ghi tự commit riêng) | `StayServiceIntegrationTests.CheckOut_SurveySchedulerFails_RollsBackEverything` (booking bị giữ ở `CheckedOut`) |
| TC2-13 | `CustomerReportQuery.SelectCustomerSpending`: bỏ `AND b.Status = $checkedOut` (tính cả booking chưa trả phòng/đã hủy) | `DashboardServiceIntegrationTests.GetDashboard_HandTableR5_RowsAndTotalLine` |
| TC2-13 | `CustomerReportQuery.SelectCustomerSpending`: nhân `rt.PricePerNight` hiện tại của loại phòng thay vì `b.RatePerNight` chốt lúc đặt | `DashboardServiceIntegrationTests.GetDashboard_HandTableR5_RowsAndTotalLine` |
| TC2-14 | `LoyaltyService.Redeem`: bỏ dòng `actor.EnsureCanRedeemRewards()` | `RbacIntegrationTests.Redeem_ByAgent_ThrowsAuthorizationAndLeavesDatabaseUnchanged` |
| TC2-14 | `CampaignService.Create`: bỏ dòng `actor.EnsureCanCreateCampaigns()` | `RbacIntegrationTests.CreateCampaign_ByReceptionist_ThrowsAuthorizationAndLeavesDatabaseUnchanged` |

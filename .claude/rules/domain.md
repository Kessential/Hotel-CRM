---
paths:
  - "src/HotelCRM.Domain/**"
---

# Quy ước tầng Domain

Nguồn: `CLAUDE.md` (Kiến trúc), `docs/analysis/04-quy-tac.md`, `docs/analysis/07-thiet-ke-lop.md` mục 2, 7, 8. Chỗ nào khác `CLAUDE.md` thì theo `CLAUDE.md`.

- Project này không tham chiếu project nào và không dùng gói NuGet nào.
- Mỗi file một lớp/interface/enum; namespace khớp thư mục (`HotelCRM.Domain.Tickets`, ...).
- Trạng thái của thực thể chỉ đổi qua phương thức của chính nó: thuộc tính dùng `private set` hoặc field `private`; tập hợp lộ ra ngoài dưới dạng `IReadOnlyList<T>`.
- Constructor public và phương thức public kiểm tra dữ liệu. Không để thực thể tồn tại ở trạng thái sai.
- Dựng lại từ CSDL dùng hàm `static Restore(...)`: gán trạng thái đã lưu, không chạy lại quy tắc nghiệp vụ. Hàm `internal` chỉ DAL (và test) gọi được (`InternalsVisibleTo HotelCRM.DAL`, `HotelCRM.Tests`). Ngoại lệ: `Restore(TicketSnapshot)` của các lớp phiếu yêu cầu là `public`, vì factory ở BLL cũng dựng lại phiếu (Factory Method, `07` mục 7.1); không thêm `InternalsVisibleTo HotelCRM.BLL`. Riêng định dạng tên/SĐT/email trong `Person` luôn được kiểm tra, kể cả khi `Restore`.
- Giữa các aggregate tham chiếu bằng Id (`CustomerId`, `RoomId`, `AssignedAgentId`), không giữ cả đối tượng hay danh sách con nạp sẵn.
- Quy tắc cần dữ liệu của nhiều đối tượng viết thành phương thức nhận kết quả tra cứu làm tham số, ví dụ `Agent.EnsureCanTake(activeCount, maxActive)`, `Customer.EnsureCanBeDeleted(hasStays, hasTickets, inCampaigns, hasInteractions)`. Lớp Domain quyết định và ném ngoại lệ; service chỉ tra cứu.
- Hàm tên `EnsureXxx` ném ngoại lệ khi điều kiện sai; hàm `CanXxx`/`IsXxx` chỉ trả `bool`.
- Quyền: các hàm `Can…()` trừu tượng ở `Employee`, 4 lớp con (`Administrator`, `Manager`, `Receptionist`, `Agent`) override; `EnsureCan…()` viết một lần ở `Employee`, sai thì ném `AuthorizationException`. Tên hàm theo `07` mục 2.2. Không `is`/`as` hay `switch` theo vai trò.
- Loại ngoại lệ (`04-quy-tac.md` mục 2):
  - `DomainException` → `ValidationException` (dữ liệu một đối tượng sai), `BusinessRuleException` (sai quy tắc giữa các đối tượng hoặc sai trạng thái), `AuthorizationException` (sai quyền).
  - `DataAccessException` nằm ở `Domain/Common`, kế thừa thẳng `Exception`; chỉ DAL ném.
  - Không ném `Exception`, `ArgumentException`, `InvalidOperationException` cho lỗi nghiệp vụ.
  - Thông báo lỗi tiếng Việt, theo câu chuẩn ở `04-quy-tac.md`, đủ rõ để hiện thẳng lên giao diện.
- Thời gian: không gọi `DateTime.Now`/`DateTime.UtcNow`; thời điểm đi vào qua tham số `now` (service lấy từ `IClock`). `IClock` khai báo ở `Domain/Interfaces`; GUI cài `SystemClock`, test dùng `FixedClock`.
- Không đọc cấu hình: giới hạn như `MaxActiveTickets`, `ReopenDays` đi vào qua tham số hoặc `BusinessSettings`.
- Không có SQL, ADO.NET hay code đọc/ghi file. Việc lưu trữ thuộc DAL.
- Con số và định nghĩa nghiệp vụ lấy từ `04-quy-tac.md` (PLAN 5.3); đặt thành hằng số hoặc thuộc tính `override` trong chính lớp liên quan.
- Đa hình thay cho `switch` theo kiểu: hành vi khác nhau giữa các lớp con đặt trong thành viên `abstract`/`virtual` được `override`.
- State pattern: `SupportTicket` ủy quyền hành động cho `TicketState` hiện tại; chỉ lớp State quyết định trạng thái kế, qua `ticket.MoveTo(next, now)`. Lớp cha `TicketState` từ chối mọi hành động; lớp con chỉ override hành động hợp lệ. Nơi khác hỏi trạng thái bằng `State.IsActive`/`State.IsClosed`/`State.Name`, không dùng `is OpenState`.
- Tên dùng để lưu và tra bảng là hằng số của chính lớp: `OpenState.StateName`, `GoldTier.TierName`, `ComplaintTicket.TypeKey`.
- Ranh giới hai phân hệ: `Domain/Tickets`, `Domain/Surveys` (TV1) không dùng lớp nào của `Domain/Customers`, `Hotel`, `Loyalty`, `Campaigns` (TV2), và ngược lại. Hai bên chỉ gặp nhau qua `Domain/Interfaces`, chỉ truyền Id, số và record.
- Mọi thành viên public có chú thích XML `<summary>`; phương thức ném ngoại lệ có thêm `<exception>`.

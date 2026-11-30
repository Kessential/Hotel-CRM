---
paths:
  - "src/HotelCRM.BLL/**"
---

# Quy ước tầng nghiệp vụ (BLL)

Nguồn: `CLAUDE.md` (Kiến trúc; Ranh giới hai phân hệ), `docs/analysis/07-thiet-ke-lop.md` mục 2.3, 3.2, 4.2, 5. Chỗ nào khác `CLAUDE.md` thì theo `CLAUDE.md`.

- Chỉ tham chiếu project `Domain`. Không tham chiếu DAL hay GUI, không dùng `HttpContext` hay kiểu của ASP.NET Core.
- Service nhận mọi phụ thuộc qua constructor: interface repository, interface ranh giới, `IUnitOfWork`, `IClock`, `BusinessSettings`, danh sách factory/observer/strategy. Không tự `new` repository, không đọc cấu hình.
- Tên hàm public theo chữ ký đã chốt ở `07` mục 3.2 (TV1), 4.2 (TV2). Chú thích XML của hàm service liệt kê các bước theo thứ tự; thân hàm làm đúng các bước đó.
- **Service tra cứu, lớp Domain quyết định và ném ngoại lệ.** Lỗi duy nhất service (hoặc lớp cài interface ranh giới) tự ném là "không tìm thấy" khi Id không có trong CSDL: `BusinessRuleException` "Không tìm thấy <đối tượng> <mã>." (`04-quy-tac.md` mục 2).
- Thứ tự trong một thao tác: quyền → tra cứu → quy tắc ở lớp Domain → ghi CSDL (`07` mục 2.3).
- Phân quyền: hàm cần quyền nhận `Employee actor` và gọi `actor.EnsureCan…()` ở dòng đầu, trước khi mở giao dịch. Không `is`/`as` hay `switch` theo vai trò.
- Ghi nhiều bảng trong một `IUnitOfWork.Execute(...)`. L2 (đóng phiếu) và L3 (trả phòng) chạy trọn trong một giao dịch; lời gọi lồng nhau tham gia giao dịch ngoài.
- Thời điểm lấy từ `IClock.Now` bên trong service; không gọi `DateTime.Now`.
- Ranh giới hai phân hệ: service của phân hệ này không gọi service hay bảng của phân hệ kia; chỉ đi qua interface trong `Domain/Interfaces`.
- Factory Method: `TicketService.CreateTicket` lấy factory từ bảng tra `TypeKey → TicketFactory` nhận qua constructor; không `new ComplaintTicket(...)` trực tiếp, không `switch` theo loại.
- Observer: chạy sau khi trạng thái đã đổi, trong cùng giao dịch; không nuốt lỗi (lỗi thì rollback cả thao tác).
- Kiểu trả về cho trang: thực thể của chính phân hệ hoặc record nhỏ (`…Row`, `…Summary`). Trang của phân hệ này không nhận thực thể của phân hệ kia.
- Code v1 còn lại (`IRepository<T>`, `RepositoryExtensions.GetRequired`, `IAssignmentStrategy`) chỉ giữ cho code cũ tới khi thay theo `07` mục 2.4, 3.3; code mới không dùng.

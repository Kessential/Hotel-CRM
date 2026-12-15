---
paths:
  - "src/HotelCRM.DAL/**"
---

# Quy ước tầng dữ liệu (DAL)

Nguồn: `CLAUDE.md` (Kiến trúc), `docs/analysis/06-erd.md`, `docs/analysis/07-thiet-ke-lop.md` mục 2.4, 5.3. Chỗ nào khác `CLAUDE.md` thì theo `CLAUDE.md`.

- Chỉ tham chiếu project `Domain`. Gói NuGet duy nhất: `Microsoft.Data.Sqlite` (ADO.NET).
- Mọi câu SQL có tham số (`$username`); không ghép giá trị vào chuỗi SQL. Cột sắp xếp lấy từ danh sách cho phép.
- Mỗi kết nối mở xong chạy `PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;`. `journal_mode = WAL` đặt một lần lúc tạo CSDL.
- `UnitOfWork`: mỗi request một đối tượng, một connection, một transaction. `Execute` lồng nhau tham gia giao dịch ngoài; chỉ lớp ngoài cùng commit/rollback. Repository lấy lệnh qua `UnitOfWork.CreateCommand(sql)` (tự gắn giao dịch đang mở).
- Lỗi SQLite: bắt `SqliteException`, ném `DataAccessException` kèm ngoại lệ gốc. Không nuốt lỗi, không `catch {}` rỗng.
- Repository: mỗi aggregate một interface, khai báo trong thư mục Domain của người giữ bảng (ví dụ `Domain/Staff/IEmployeeRepository`); lớp cài ở `Repositories/`. Mẫu: `EmployeeRepository`.
- Đọc CSDL khi cần; không nạp cả bảng vào bộ nhớ, không giữ bản sao. Id do SQLite cấp. Giữa các aggregate tham chiếu bằng Id.
- Lưới và báo cáo: một truy vấn JOIN, không N+1 (không truy vấn trong vòng lặp). Record đọc mà service trả ra (`…Row`, `…Stats`) khai báo ở Domain, cạnh interface repository (ví dụ `Domain/Tickets/TicketLogRow`), vì BLL chỉ tham chiếu Domain.
- Đọc `SqliteDataReader` theo tên cột. Tên bảng `snake_case` số nhiều; tên cột `PascalCase` trùng tên thuộc tính.
- Lớp Domain có hàm `Restore(...)` thì dựng lại bằng hàm đó (không chạy lại quy tắc nghiệp vụ).
- Tạo CSDL (`Sqlite/DatabaseInitializer`): chạy `Database/schema.sql` rồi `seed.sql` trong một giao dịch có `PRAGMA defer_foreign_keys = ON`, kết nối `Pooling=False`; lỗi giữa chừng thì xóa file dở và ném `DataAccessException`. `CreateIfMissing` không đụng CSDL đã có; `Create` chỉ test gọi, với đường dẫn tạm.
- Đường dẫn CSDL lấy từ cấu hình, tính từ thư mục chạy (`AppContext.BaseDirectory`); không gán cứng đường dẫn tuyệt đối.
- `schema.sql`, `seed.sql`: mỗi người chỉ sửa khối `[TV1]`/`[TV2]` của mình. Mật khẩu mẫu sinh bằng `dotnet run tools/HashPassword.cs -- <mật khẩu>`, không gõ tay.

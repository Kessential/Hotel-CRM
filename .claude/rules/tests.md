---
paths:
  - "tests/**"
---

# Quy ước kiểm thử

Nguồn: `CLAUDE.md` (Luật làm việc), `docs/PLAN.md` mục 5.8, `docs/analysis/10-kiem-thu.md`. Chỗ nào khác `CLAUDE.md` thì theo `CLAUDE.md`.

- xUnit. Project test tham chiếu `Domain`, `BLL`, `DAL`; không tham chiếu GUI, không test trang.
- Danh sách test: PLAN mục 5.8 (mỗi người 10 unit + 4 integration); ca TC1-xx, TC2-xx ở `docs/analysis/10-kiem-thu.md`.
- Unit test chạy không cần CSDL, dùng Fake. Integration test chạy trên CSDL SQLite tạm tạo từ `Database/schema.sql` + `seed.sql` (hạ tầng của TV2), không dùng `hotel.db` của app.
- Lớp giả viết tay đặt trong `Fakes/`: `FakeCustomerDirectory`, `FakeStayLookup` (TV1); `FakeTicketQuery`, `FakeSurveyScheduler`, `FakeCustomerCareStats` (TV2). Không thêm thư viện mock.
- Giá trị cố định và hàm dựng đối tượng dùng chung: `Tickets/TicketTestData` (TV1), `Customers/CustomerTestData` (TV2). Hai người không dùng lớp trợ giúp của nhau. Test của TV1 không dùng lớp nào của Domain TV2, và ngược lại.
- Thời gian cố định: `FixedClock` hoặc giá trị `now` khai báo trong test; không dùng `DateTime.Now`.
- Giá trị kỳ vọng lấy từ bảng tính tay, không chép công thức của code.
- **Không sửa, xóa hay bỏ qua (`Skip`) test có sẵn mà không hỏi; không bao giờ sửa test của người kia.** Tin rằng test sai thì dừng, ghi lý do vào `docs/PROGRESS.md` và hỏi.
- Tên hàm test: `Method_Condition_Expected`. Tên lớp test: `<Chủ đề>Tests`.
- Mỗi test theo bố cục Arrange / Act / Assert, kiểm tra một hành vi.
- Kiểm tra ngoại lệ bằng `Assert.Throws<…>` đúng loại mà quy tắc quy định (`ValidationException`, `BusinessRuleException`, `AuthorizationException`).
- Test về đa hình khai báo biến bằng kiểu cha (`SupportTicket`, `MembershipTier`, `Employee`) và gán đối tượng lớp con.
- Test được gọi hàm `internal static Restore(...)` của Domain (`InternalsVisibleTo HotelCRM.Tests`) để dựng thực thể có Id và trạng thái cho trước, như DAL; không gọi hàm `internal` nào khác.

# 11. Tự đánh giá L2 (sheet "Nhóm 02 người")

Module M9 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.8). Cột "Minh chứng" của `docs/slides/Checklist_BTL_HTTTQL_v2026_TuDanhGia_L2.xlsx` điền theo mục 2 và 3 của file này, mỗi người một tiền tố [TV1] / [TV2]. Điểm chữ do hai người chấm chung.

## 1. Tự kê khai khối lượng [Chung – TV1]
_[Chung – TV1] chưa điền._

## 2. Minh chứng tiêu chí phần TV1 [TV1]
_[TV1] chưa điền._

## 3. Minh chứng tiêu chí phần TV2 [TV2]
Số đo ngày 28/11. "Tr." là số trang của bộ slide L2 bản 28/11 (41 trang); khi TV1 điền slide của mình thì số trang phải rà lại (bộ slide đã sắp xếp lại ngày 29/11). Tài liệu `01`–`10` nằm trong `docs/analysis/`.

### 3.1 Hiện trạng đo được

| Số đo | Trên `v2` (đã merge) | Trên `tv2/domain-2` (PR #5, chưa merge) |
|---|---|---|
| Build | 0 lỗi, 0 warning | 0 lỗi, 0 warning |
| Test cả giải pháp | 63 ca: 61 đạt, 2 đỏ | 109 ca: 107 đạt, 2 đỏ |
| Ca test phân hệ TV2 | 50 đạt (gồm ca v1) | 95 đạt (không tính 1 ca v1 còn lại) |
| Domain phân hệ TV2 | – | 15 lớp, 5 enum |
| `git blame` TV2 (file `.cs` trong `src/`, `tests/`, bỏ Designer) | 2.269 / 8.065 dòng = 28,1% | 2.319 / 7.305 dòng = 31,7% |

- 2 ca đỏ ở cả hai nhánh là `SurveyServiceTests` của v1 (khảo sát nay thuộc TV1); PR #7 xóa file này.
- Git (mọi nhánh trên GitHub, không tính merge): TV2 55 commit (16–28/11), TV1 33 commit (15–27/11).
- PR của TV2: #1 (vào `develop`), #2, #3 (vào `v2`) đã merge; #5, #7, #9 đang mở. TV2 đã review PR #4 (approve), #6 và #8 (đề nghị sửa).

### 3.2 Minh chứng theo tiêu chí

| Mã | Minh chứng (tệp, slide, chỉ số) | Còn thiếu |
|---|---|---|
| 1.1 | 4 nhánh F5–F8, 9 chức năng cấp 3, 34 chức năng cấp 4, tên động từ (`02` §2.2–2.3; tr.14). 5 UC: UC07–UC11, 3 phức hợp, 4 liên phân hệ (`03` §3.2; tr.15). 7 trang thiết kế, 4 vai trò (`09` §4; tr.40) | Chưa code trang và service |
| 1.2 | 4 trang Master-Detail: frm201, frm202, frm205, frm206 (`09` §4.1). Lọc nhiều điều kiện ở frm201, frm203. R3 (biểu đồ), R4, R5 liên phân hệ, xuất Excel (`09` §4.9; tr.40) | Chưa code; chữ ký `IReportExporter` cho web chưa chốt |
| 1.3 | Dữ liệu kịch bản demo (`03` §6.2) và bộ dữ liệu tính tay R5 (`10` §5; tr.41) | Chưa có `schema.sql`, `seed.sql` |
| 1.4 | PR, review và commit ở mục 3.1; `git blame` 28,1% trên `v2`, 31,7% trên PR #5 | Chưa đạt 40–60%; lịch sử mới 2 tuần (cần ≥ 3); chưa có gói chạy, video |
| 2.1 | Quy ước giao diện web dùng chung: bố cục, màu, chữ, bảng, hộp thoại, định dạng tiền và ngày, kiểm tra hai lớp (`09` §1) | Chưa code (hạn 7/12) |
| 2.2 | Domain ném `ValidationException`, `BusinessRuleException`, thông báo tiếng Việt (PR #2, #5). Thiết kế L3 một giao dịch, rollback toàn bộ (`08` §3; tr.24); `CHECK`, unique index (`06` §3.2) | Chưa có SQLite, giao dịch, đăng nhập; thông báo trong code còn "chiến dịch", "ticket" |
| 2.3 | Thiết kế hỏi theo lô qua `ITicketQuery`, `ICustomerCareStats`; dữ liệu phân khúc nạp một truy vấn (`07` §6.2); phân trang, sắp xếp ở server (`09` §1) | Chưa code, chưa đo thời gian |
| 2.4 | Lớp Domain `sealed` (trừ lớp cha hạng), không có setter công khai, có XML doc; build 0 warning; PR #5, #7 xóa code và test v1 không còn dùng; tên trang theo khung `frm…_dm_/_nv_/_bc_` (`09` §4) | PR #5, #7 chưa merge; `Database/`, `Resource/` làm ở P2 |
| 3.1 | Khảo sát tài liệu công bố (`01` §3.2; tr.7–9); BM4–BM7: ô → cột → trang, truy vết ngược (`01` §4.2; tr.33); đặc tả UC08–UC10, kịch bản demo (`03` §5–6; tr.27) | Biểu mẫu dựng lại, chưa có bản thật; chưa phỏng vấn trực tiếp |
| 3.2 | ERD 10 bảng, 2 bảng n–n có thuộc tính, thuộc tính lịch sử `RatePerNight`, `PointsSpent` (`06` §3, §6; tr.17, 37); 15 lớp Domain có test (PR #5) | PR #5 chưa merge; chưa có `schema.sql` |
| 3.3 | Q7–Q13 có tiền, hậu điều kiện, ngoại lệ (`04` §4; tr.16); Q7–Q11, Q13 có code Domain và test (PR #2, #5); 3 quy tắc liên phân hệ Q11, Q12, Q13; DFD mức 1 F7 (`05` §5; tr.36) | Q12 (observer) và kiểm quyền ở service chưa code |
| 4.1 | `class-tv2.iuml`: tên hàm Domain có trong code PR #5, trừ `Receptionist` (tr.22); `erd-tv2.iuml` 10 bảng, khóa nối sang TV1 `interactions.TicketId`, `point_transactions.TicketId` (`06` §4; tr.17) | Sơ đồ chưa xuất ảnh; chưa có `schema.sql` |
| 4.2 | Tuần tự L3 có khung rollback, máy trạng thái booking, Call Stack dự kiến (`08` §3–4; tr.24, 39); `Booking.CheckIn/CheckOut/Cancel` có code, test (PR #5) | Sơ đồ chưa xuất ảnh; Call Stack chưa kiểm trên web |
| 4.3 | Hợp đồng chỉ truyền Id, số, record nhỏ (`07` §6.2; tr.38); Domain phân hệ TV2 không tham chiếu `Domain/Tickets` (PR #5) | `ITicketQuery` v1 còn trả `SupportTicket`, đổi ở P2; chưa tạo project theo tầng mới |
| 4.4 | `MembershipTier` và 4 lớp con, so hạng bằng `IsAtLeast`, không `is`/`as`/`switch` (`07` §8.2) | `Receptionist` chờ `Employee` v2; LSP xuyên phân hệ chưa có code |
| 4.5 | Thiết kế 4 interface TV2 khai báo, phụ thuộc qua constructor (`07` §4.2, §6.2) | Chưa có file `.cs` v2; biên bản 6.3 chưa điền; `GetCustomerTickets` chờ TV1 |
| 4.6 | Strategy `ISegmentStrategy` và 3 phân khúc, code cùng 11 test (PR #2); Observer phía nhận (thiết kế); nhược điểm, bài Live OCP `FrequentGuestSegment` (`07` §7.2–7.3; tr.23) | Observer chưa code; chưa tập Live OCP |
| 5.1 | Ma trận TC2-01…14 và lỗi tiêm thử (`10` §3, §6; tr.26); 95 ca phân hệ TV2 đạt (PR #5); phần Domain đủ TC2-01, 03, 04, 05, 07, 08 | TC2-02, 09, 10 mới có phần Domain; TC2-06 chưa có; Fake theo interface mới chưa viết |
| 5.2 | Thiết kế TC2-11…14: L3, L3 rollback, R5, phân quyền (`10` §3; tr.41) | Chưa code; chưa có seed |
| 5.3 | Lỗi tiêm thử cho từng ca (`10` §6); chỗ đặt breakpoint và Call Stack (`08` §3.3, §4.4) | Chưa tập tiêm lỗi, debug, Live OCP |

## 4. Điểm tự chấm và việc còn thiếu [Chung – TV1 + TV2]
_[Chung – TV1 + TV2] chưa điền._

# 11. Tự đánh giá L2 (sheet "Nhóm 02 người")

Module M9 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.8). Cột "Minh chứng" của `docs/slides/Checklist_BTL_HTTTQL_v2026_TuDanhGia_L2.xlsx` điền theo mục 2 và 3 của file này, mỗi người một tiền tố [TV1] / [TV2]. Điểm chữ do hai người chấm chung.

## 1. Tự kê khai khối lượng [Chung – TV1]
_[Chung – TV1] chưa điền._

## 2. Minh chứng tiêu chí phần TV1 [TV1]
_[TV1] chưa điền._

## 3. Minh chứng tiêu chí phần TV2 [TV2]
Số đo ngày 29/11. "Tr." là số trang của bộ slide L2 bản 29/11 đã có phần TV1 (PR #17, 51 trang, gồm phụ lục); sắp xếp lại slide thì số trang phải rà lại. Tài liệu `01`–`10` nằm trong `docs/analysis/`.

### 3.1 Hiện trạng đo được

| Số đo | Trên `v2` (commit `c434f86`) |
|---|---|
| Build | 0 lỗi, 0 warning |
| Test cả giải pháp | 106 ca, đạt cả 106 |
| Ca test phân hệ TV2 | 95 đạt (11 ca còn lại là phiếu yêu cầu của TV1) |
| Domain phân hệ TV2 | 15 lớp, 5 enum |
| `git blame` TV2: `.cs`, `.cshtml`, `.js`, `.css`, bỏ `wwwroot/lib`, `*.Designer.cs` | 2.843 / 7.857 dòng = 36,2% |
| `git blame` TV2: chỉ `.cs` | 2.311 / 7.325 dòng = 31,5% |

- Git (mọi nhánh trên GitHub, không tính merge, đếm 29/11 lúc 20:00, gồm commit cập nhật số liệu này): TV2 72 commit (16–29/11), TV1 59 commit (15–29/11).
- PR của TV2: #1 (vào `develop`), #2, #3, #5, #7, #10 (vào `v2`) đã merge; #9 đang mở, TV1 approve 29/11 kèm yêu cầu sửa trước khi merge.
- TV2 review PR của TV1: approve #4, #6, #8, #11–#16 (#6, #8, #12, #15, #16 sau khi đề nghị sửa); #17 yêu cầu sửa.

### 3.2 Minh chứng theo tiêu chí

| Mã | Minh chứng (tệp, slide, chỉ số) | Còn thiếu |
|---|---|---|
| 1.1 | Nhánh F5–F8 và nhánh chung "Quản lý danh mục": 9 chức năng cấp 3, 34 chức năng cấp 4, tên động từ (`02` §2.2–2.3; tr.12). 5 UC: UC07–UC11, 3 phức hợp, 4 liên phân hệ (`03` §3.2). 7 trang thiết kế, 4 vai trò (`09` §4; tr.18, 48) | Chưa có service; trang nghiệp vụ mới chạy dữ liệu mẫu trên máy TV2, chưa push |
| 1.2 | 4 trang Master-Detail: frm201, frm202, frm205, frm206 (`09` §4.1). Lọc nhiều điều kiện ở frm201, frm203. R3 (biểu đồ), R4, R5 liên phân hệ, xuất Excel (`09` §4.9; tr.48, 49) | Chưa nối CSDL, chưa xuất Excel |
| 1.3 | Dữ liệu kịch bản demo (`03` §6.2; tr.22) và bộ dữ liệu tính tay R5 (`10` §5; tr.49) | Chưa có `schema.sql`, `seed.sql` |
| 1.4 | PR, review, commit và `git blame` ở mục 3.1 (TV2 36,2% trên `v2`) | Chưa đạt 40–60%; lịch sử mới 2 tuần (cần ≥ 3); chưa có gói chạy, video |
| 2.1 | Quy ước giao diện web dùng chung: bố cục, màu, chữ, bảng, hộp thoại, định dạng tiền và ngày, kiểm tra hai lớp (`09` §1). Khung web có code: menu, thanh bên, giao diện chung (PR #10) | Thành phần giao diện dùng chung và trang nghiệp vụ chưa có trên `v2` (hạn 7/12) |
| 2.2 | Domain ném `ValidationException`, `BusinessRuleException`, thông báo tiếng Việt (PR #2, #5). Thiết kế L3 một giao dịch, rollback toàn bộ (`08` §3; tr.39); `CHECK`, unique index (`06` §3.2) | Chưa có SQLite, giao dịch, đăng nhập; thông báo trong code còn "chiến dịch", "ticket" |
| 2.3 | Thiết kế hỏi theo lô qua `ITicketQuery`, `ICustomerCareStats`; dữ liệu phân khúc nạp một truy vấn (`07` §6.2); phân trang, sắp xếp ở server (`09` §1) | Chưa code, chưa đo thời gian |
| 2.4 | Lớp Domain `sealed` (trừ lớp cha hạng), không có setter công khai, có XML doc; build 0 warning; code và test v1 không còn dùng đã xóa (PR #5, #7); tên trang theo khung `frm…_dm_/_nv_/_bc_` (`09` §4) | `Database/`, `Resource/` làm ở P2 |
| 3.1 | Khảo sát tài liệu công bố, chấm 5 hệ thống do AI đề xuất, nhóm kiểm lại (`01` §3.2; tr.7–9, 36, 37, 40); BM4–BM7: ô → cột → trang, truy vết ngược (`01` §4.2; tr.41); đặc tả UC08–UC10, kịch bản demo (`03` §5–6; tr.22) | Biểu mẫu dựng lại, chưa có bản thật; chưa phỏng vấn trực tiếp |
| 3.2 | ERD 10 bảng, 2 bảng n–n có thuộc tính, thuộc tính lịch sử `RatePerNight`, `PointsSpent` (`06` §3, §6; tr.13, 45); 15 lớp Domain có test (PR #5) | Chưa có `schema.sql` |
| 3.3 | Q7–Q13 có tiền, hậu điều kiện, ngoại lệ (`04` §4; tr.38); Q7–Q11, Q13 có code Domain và test (PR #2, #5); 3 quy tắc liên phân hệ Q11, Q12, Q13; DFD mức 1 F7 (`05` §5; tr.44) | Q12 (observer) và kiểm quyền ở service chưa code |
| 4.1 | `class-tv2.iuml`: tên hàm Domain có trong code, trừ `Receptionist` (tr.14); `erd-tv2.iuml` 10 bảng, khóa nối sang TV1 `interactions.TicketId`, `point_transactions.TicketId` (`06` §4; tr.13); ảnh sơ đồ tổng `erd.png`, `class.png` đã có trên `v2` (PR #13, #15) | `class.png` chưa vẽ lại theo `class-tv2.iuml` bản mới ở PR #9; chưa có `schema.sql` |
| 4.2 | Tuần tự L3 có khung rollback, máy trạng thái booking, Call Stack dự kiến (`08` §3–4; tr.39, 47); `Booking.CheckIn/CheckOut/Cancel` có code, test (PR #5) | `seq-l3-checkout`, `state-booking` chưa có ảnh trong repo; Call Stack chưa kiểm trên web |
| 4.3 | Hợp đồng chỉ truyền Id, số, record nhỏ (`07` §6.2; tr.46); Domain phân hệ TV2 không tham chiếu `Domain/Tickets` (PR #5) | `ITicketQuery` v1 còn trả `SupportTicket`, đổi ở P2; chưa tạo project theo tầng mới |
| 4.4 | `MembershipTier` và 4 lớp con, so hạng bằng `IsAtLeast`, không `is`/`as`/`switch` (`07` §8.2) | `Receptionist` chờ `Employee` v2; LSP xuyên phân hệ chưa có code |
| 4.5 | Thiết kế 5 interface TV2 khai báo (`ITicketQuery`, `ISurveyScheduler`, `ICustomerCareStats`, `IReportExporter`, `IEmployeeDirectory`), phụ thuộc qua constructor (`07` §4.2, §6.2; tr.46); biên bản 6.3 chốt 29/11 (TV2 approve PR #15) | Chưa có file `.cs` v2 |
| 4.6 | Strategy `ISegmentStrategy` và 3 phân khúc, code cùng 11 test (PR #2); Observer phía nhận (thiết kế); nhược điểm, bài Live OCP `FrequentGuestSegment` (`07` §7.2–7.3; tr.19) | Observer chưa code; chưa tập Live OCP |
| 5.1 | Ma trận TC2-01…14 và lỗi tiêm thử (`10` §3, §6; tr.21); 95 ca phân hệ TV2 đạt; phần Domain đủ TC2-01, 03, 04, 05, 07, 08 | TC2-02, 09, 10 mới có phần Domain; TC2-06 chưa có; `FakeSurveyScheduler`, `FakeCustomerCareStats` chưa viết, `FakeTicketQuery` còn theo interface v1 |
| 5.2 | Thiết kế TC2-11…14: L3, L3 rollback, R5, phân quyền (`10` §3; tr.49) | Chưa code; chưa có seed |
| 5.3 | Lỗi tiêm thử cho từng ca (`10` §6); chỗ đặt breakpoint và Call Stack (`08` §3.3, §4.4) | Chưa tập tiêm lỗi, debug, Live OCP |

## 4. Điểm tự chấm và việc còn thiếu [Chung – TV1 + TV2]
_[Chung – TV1 + TV2] chưa điền._

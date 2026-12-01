# 11. Tự đánh giá L2 (sheet "Nhóm 02 người")

Module M9 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.8). Cột "Minh chứng" của `docs/slides/Checklist_BTL_HTTTQL_v2026_TuDanhGia_L2.xlsx` điền theo mục 2 và 3 của file này, mỗi người một tiền tố [TV1] / [TV2]. Điểm chữ do hai người chấm chung.

## 1. Tự kê khai khối lượng [Chung – TV1]
Đo ngày 29/11/2026. Cột "Thiết kế" là con số của tài liệu P1 (đối chiếu `docs/PLAN.md` mục 5.10); cột "Có code 29/11" là phần đã chạy được trên nhánh `v2`. Sản phẩm v2 làm ở P2–P4 (1–12/12), nên đa số hạng mục mới có ở thiết kế. "Tr." là số trang của bộ slide L2 bản 29/11 (51 trang, gồm phụ lục; đánh lại sau review #17 lần hai). Tài liệu `01`–`10` nằm trong `docs/analysis/`.

### 1.1 Khối lượng theo người

| Hạng mục | Định mức N2 | TV1 | TV2 | Tổng (thiết kế) | Có code 29/11 | Nguồn |
|---|---|---|---|---|---|---|
| Nhánh BFD cấp 2 | ≥ 6, ≥ 3/TV | 4 (F1–F4) | 5 (Quản lý danh mục, F5–F8) | 10 = 3 nhánh chung + 7 nghiệp vụ; Báo cáo thống kê chung hai người | – | `02` mục 1 (PR #11); tr.10, 12 |
| Chức năng cấp 3 / cấp 4 | – | 7 / 27 | 9 / 34 (theo mục 3) | 16 / 61 | – | `02` mục 2 |
| Use Case | ≥ 8, ≥ 4/TV, ≥ 4 phức hợp, ≥ 2 liên PH | 6 (UC01–UC06); 2 phức hợp (UC04, UC05); 4 liên PH (UC02, UC04, UC05, UC06) | 5 (UC07–UC11); 3 phức hợp; 4 liên PH | 11; 5 phức hợp; 8 liên PH | – | `03` mục 2, 3 (PR #11, đã merge); slide L2 không trình bày Use Case |
| Trang nghiệp vụ (Form) | ≥ 9, ≥ 4/TV, ≤ 40% danh mục | 6 (frm101–frm106) + `frm000`, `frm001` | 7 (frm201–frm207) | 13; danh mục 3/13 = 23% | khung web (TV2, PR #10); trang TV2 chạy dữ liệu mẫu trên nhánh riêng; trang TV1 mới có bản mẫu 27/11 | `09` mục 3, 4 (PR #14); tr.34, 18 |
| Master-Detail | ≥ 4, ≥ 2/TV | 3 (frm101, frm104, frm105) | 4 (frm201, frm202, frm205, frm206) | 7 | – | `09` mục 3.1, 4.1 |
| Báo cáo | ≥ 5, ≥ 2/TV, ≥ 1 tổng hợp, ≥ 1 biểu đồ | 2 (R1, R2 có biểu đồ) | 3 (R3 có biểu đồ, R4, R5) | 5; 2 biểu đồ; 2 liên PH (R2, R5) | – | PLAN 5.7; `10` mục 4, 5 |
| Vai trò | ≥ 3 | `Administrator`, `Manager`, `Agent` | `Receptionist` | 4 | v1 có `Agent`, `Manager` | `04` mục 1 (PR #12); tr.4 |
| Bảng 3NF | ≥ 11, ≥ 3 n–n, ≥ 2 khóa nối | 7; 2 n–n (`ticket_logs`, `survey_answers`); 3 khóa sang TV2 | 10; 2 n–n; 2 khóa sang TV1 | 17; 4 n–n; 5 khóa nối nghiệp vụ (+ 5 cột người làm trỏ `employees`); 4 danh mục = 24% | chưa có `schema.sql` (P2) | `06` mục 2, 4, 7 (PR #13); tr.11, 13 |
| Lớp Domain / UML | ≥ 13 / ≥ 20 | 29 lớp thực chất (chung + TV1) | 15 lớp Domain, 5 enum (mục 3.1) | > 40 | TV1: lớp v1 (phiếu, 4 trạng thái, 3 factory, `Agent`, `Manager`, `Person`); TV2: 15 lớp (PR #2, #5) | `07` mục 1 (PR #15); tr.14, 15 |
| Quy tắc nghiệp vụ | ≥ 8, ≥ 4/TV, ≥ 2 liên PH | Q1–Q5 + Q6 (chung, TV1 viết nền) | Q7–Q13 | 13; 6 liên PH (Q3, Q4, Q5, Q11, Q12, Q13) | TV1: Q1–Q4 bản v1; TV2: Q7–Q11, Q13 phần Domain | `04` mục 3, 4; tr.11, 27, 38 |
| Mẫu GoF | ≥ 3, ≥ 2 nhóm, mỗi TV ≥ 1, ≥ 1 cầu nối | State (hành vi), Factory Method (khởi tạo) | Strategy (hành vi) | 4 với Observer cầu nối (TV1 phát, TV2 nhận) | State, Factory Method (v1, còn `switch`); Strategy (PR #2) | `07` mục 7; tr.16, 19 |
| Sơ đồ Sequence/State | ≥ 4, ≥ 2/TV, ≥ 1 xuyên PH | tuần tự L2 + trạng thái phiếu yêu cầu | tuần tự L3 + trạng thái booking | 4; 2 xuyên PH | – | `08` (PR #16 của TV1, đã merge; PR #3); tr.17, 31, 39, 47 |
| Unit / Integration | ≥ 18 (≥ 9/TV) / ≥ 8; tổng ≥ 26 | 10 / 4 (TC1-01…14) | 10 / 4 (TC2-01…14) | 20 / 8 / 28 | 106 ca xanh: TV1 11 ca v1, TV2 95 ca; chưa có integration | `10` mục 2, 3 (PR #14); tr.20, 21 |
| Seed | ≥ 120 dòng, ≥ 11 bảng, 2–3 tháng | phần 7 bảng | phần 10 bảng | ≥ 150 dòng, 17 bảng, 9–11/2026 | chưa có `seed.sql` (P2–P3) | PLAN 5.9 |

Dòng tự kê khai (ô A5 của sheet, theo thiết kế): BFD cấp 2: 10 nhánh (TV1: 4 / TV2: 5, 1 nhánh chung) | UC: 11 (8 liên PH) | Form NV: 13 (7 M-D) | Báo cáo: 5 | Entity/UML: 15 + 29 lớp (TV2 + chung/TV1) | Bảng 3NF: 17 (5 FK nối) | Quy tắc: 13 | GoF: 4 mẫu (cầu nối: Observer) | Seed: 0 dòng (thiết kế ≥ 150) | Tests: 20 Unit + 8 Int (thiết kế; đang chạy 106 ca) | Git: 129 commits (TV1: 63,8% / TV2: 36,2% `git blame`).

### 1.2 Git và `git blame`
- **Commit** (mọi nhánh đã push lên GitHub, không tính merge, đếm lại 29/11 lúc 16:10, sau khi #16 merge): TV1 58, TV2 71; đo lại lần cuối ngay trước khi nộp và sửa cùng lúc với slide Git; từ 15/11 đến 29/11 (2 tuần, chưa đủ ≥ 3 tuần của checklist).
- **PR:** đã merge #1 (vào `develop`), #2–#8, #10–#16 (#12–#16 là M4–M8 của TV1, TV2 approve rồi merge 29/11 theo thứ tự #12 → #13, #14 → #15 → #16). Đang mở: #9 (TV2, slide và tài liệu; TV1 approve 29/11), #17 (TV1, slide, vào nhánh của #9; TV2 yêu cầu sửa, TV1 đã sửa, chờ TV2 xem lại). TV1 đã review và approve #2, #3, #5, #7, #9, #10 của TV2.
- **`git blame`** trên `origin/v2` (đo lại 29/11 chiều ở commit `74374bd`, sau khi #11 merge; số dòng không đổi so với lần đo ở `c434f86` và tới `1ec1a18` (sau #16) vì các PR merge sau đó chỉ có tài liệu). Phạm vi: file `.cs`, `.cshtml`, `.js`, `.css` đang có trên `v2`, bỏ `wwwroot/lib` và `*.Designer.cs`; 128 file.

| Phạm vi | TV1 | TV2 | Tổng dòng |
|---|---|---|---|
| Toàn bộ | 5.014 (63,8%) | 2.843 (36,2%) | 7.857 |
| Chỉ `.cs` | 5.014 (68,5%) | 2.311 (31,5%) | 7.325 |
| Bỏ `src/HotelCRM.WinForms` (xóa ở P2) | 3.922 (58,0%) | 2.836 (42,0%) | 6.758 |

- Số dòng của TV1 gồm code v1: `HotelCRM.WinForms` 1.092 dòng, `HotelCRM.Data` (JSON) 575 dòng, và 475 dòng v1 còn lại trong `Domain/Customers`, `Domain/Hotel` (phân hệ TV2, đã viết lại phần lớn ở PR #5). Phần lớn số này bị xóa hoặc viết lại ở P2, nên tỷ lệ hiện tại chưa phản ánh phân công v2. Các mốc đo tiếp theo: 4/12, 6/12, 9/12, 13/12; mục tiêu mỗi người 40–60%.
- Lệnh đo: với mỗi file trong `git ls-tree -r --name-only origin/v2` khớp đuôi trên, chạy `git blame --line-porcelain origin/v2 -- <file>` và đếm dòng `author-mail` theo người.

## 2. Minh chứng tiêu chí phần TV1 [TV1]
Mỗi dòng ghi tệp/mục, slide (tr.) và PR. Tài liệu phần TV1 đã vào `v2` qua #11 (`02`, `03`), #12 (`04`, `05`), #13 (`06`), #14 (`09`, `10`), #15 (`07`), #16 (`08`), merge 29/11. Cột "Còn thiếu" ghi cả việc chưa có code: tới 29/11 phân hệ TV1 chỉ có code v1 (WinForms, JSON) và 11 ca test v1.

| Mã | Minh chứng (tệp, slide, chỉ số) | Còn thiếu |
|---|---|---|
| 1.1 | 4 nhánh F1–F4, 7 chức năng cấp 3, 27 cấp 4, tên động từ; cây 3 nhánh chung theo góp ý của thầy (`02` mục 1, 2.1, 3; tr.10). 6 UC, 2 phức hợp (UC04, UC05), 4 liên phân hệ; tác nhân và tổng quát hóa (`03` mục 1–3; slide L2 không trình bày Use Case). 6 trang TV1 + `frm000`, `frm001` (`09` mục 2, 3; tr.34, 35). 4 vai trò, ma trận quyền 13 hàm (`04` mục 1; tr.4) | Chưa code trang, service v2; đăng nhập 4 vai trò chưa chạy |
| 1.2 | 3 trang Master-Detail: frm101, frm104, frm105, có khối tổng tính khi tải trang (`09` mục 3.3, 3.6, 3.7). Lọc 7 điều kiện + "Xóa lọc" ở frm103 (`09` mục 3.5). R1, R2 (biểu đồ; R2 lấy hạng khách theo lô qua `ICustomerDirectory`), xuất Excel (`09` mục 3.8; tr.35) | Chưa code; chữ ký `IReportExporter` (ghi ra `Stream`, nhiều trang tính) đã chốt ở biên bản 6.3 (PR #15), file `.cs` viết ở P2 |
| 1.3 | Bộ dữ liệu tính tay R2: 10 phiếu, 5 khách 4 hạng, đủ trạng thái (mở lại, quá hạn, ngoài khoảng lọc) (`10` mục 4.2; tr.33). Ước lượng seed 7 bảng TV1 (PLAN 5.9) | Chưa có `schema.sql`, `seed.sql`; chưa có tài khoản mẫu 4 vai trò trên SQLite |
| 1.4 | Git, PR, `git blame` ở mục 1.2. TV1 63,8% trên `v2` (58,0% nếu bỏ WinForms); 58 commit; PR #4, #6, #8, #11–#16 đã merge; review chéo 5 PR của TV2 | Phần lớn dòng của TV1 là code v1 sẽ xóa; lịch sử mới 2 tuần; chưa có gói publish v2, README v2, video |
| 2.1 | Bản mẫu web 27/11 do TV1 dựng (bố cục, màu, chữ, modal "Thực hiện"/"Hủy bỏ", WCAG 2.1 AA) làm chuẩn giao diện chung (PLAN 5.1); trang TV1 theo quy ước chung (`09` mục 2, 3; tr.34). Kiểm tra hai lớp: InputModel ở trang, Domain quyết định, CSDL chặn lớp cuối (`04` mục 2.2) | Chưa code trang TV1; khung web và thành phần dùng chung là phần của TV2 (PR #10, hạn 7/12) |
| 2.2 | Cây ngoại lệ 4 loại, 3 chỗ bắt, không `catch {}` rỗng, câu thông báo bản chuẩn (`04` mục 2; tr.27). L2 một giao dịch, lỗi ở observer của TV2 rollback cả việc đóng phiếu (`03` mục 5.1 E10; `07` mục 7.3; tr.17, 31). Mật khẩu PBKDF2 + salt (`PasswordHasher`, `tools/HashPassword.cs`, có code v1) | Chưa có SQLite, `UnitOfWork`, `AuthorizationException`, `DataAccessException`; ngoại lệ v1 còn tiếng Anh |
| 2.3 | Hợp đồng đọc theo lô `GetSummaries`, `GetRoomNumbers`, `GetStays`: lưới frm103 ba truy vấn, không N+1, không JOIN sang bảng TV2 (`07` mục 6.1.6; tr.29). Một `appsettings.json`, `BusinessSettings` truyền qua constructor (có code v1), `IClock` (`07` mục 2.1). Yêu cầu ≤ 2 giây (`01` mục 6 dòng 18) | Chưa code, chưa đo; TV2 chỉ ra cột "Phòng" của frm103 thành N+1; đã thêm `GetRoomNumbers` (PR #15, `ee17478`), lưới frm103 còn ba truy vấn |
| 2.4 | Tên trang theo khung `frm…_dm_/_nv_/_bc_`, số theo người; bảng đối chiếu HuongdanXDHTTTQL (`09` mục 5; `07` mục 5.3; tr.5). Review chéo mọi PR | Project còn tên v1 (`Business`, `Data`, `WinForms`), chưa có `Database/`, `Resource/` (P2, 1/12) |
| 3.1 | 4W+1H toàn hệ thống (`01` mục 2; tr.3); hiện trạng có nguồn công bố, nhược điểm → yêu cầu (`01` mục 3.1; tr.6); BM1–BM3 ô → cột → trang, truy vết ngược trang → biểu mẫu (`01` mục 4.1; tr.6, 28); chức năng cấp 3 → trang → UC → service (`02` mục 2.1; slide tr.10 ghi chức năng → trang); đặc tả UC04, UC05 (`03` mục 5.1, 5.2). PR #8 đã merge | BM1–BM3 là mẫu dựng lại; chưa phỏng vấn trực tiếp; câu hỏi Δ "đổi bước duyệt" chưa tập |
| 3.2 | ERD 7 bảng TV1, 2 n–n có thuộc tính, 3 khóa nối sang TV2, lý do RESTRICT; 3NF và dữ liệu lưu có chủ đích (`DueAt` chốt, `State`) (`06` mục 2, 4, 5; tr.11). 29 lớp chung + TV1 khớp bảng (`07` mục 1, 3.1) | `schema.sql` chưa viết (P2) |
| 3.3 | Q1–Q6 có tiền, hậu điều kiện, ngoại lệ, lớp quyết định, ca test (`04` mục 3; tr.11, 27); liên phân hệ Q3, Q4 (L1), Q5 (L3); quyền là hàm đa hình ở `Employee`, kiểm ở service, Admin vượt quyền nhưng không vượt quy tắc (`04` mục 1.3; tr.4). DFD ngữ cảnh, mức 0, mức 1 F3 cân bằng (`05` mục 2–4; tr.25, 26). Code v1: Q1–Q4 trong `SupportTicket`, 4 lớp trạng thái, `Agent.EnsureCanTake` | Q5, Q6 bản v2 chưa code; DFD còn thiếu luồng 5.0 → D6 (ghi tương tác, F5.2.5), thêm sau khi #9 merge |
| 4.1 | Sơ đồ lớp tổng `class.puml` ghép 3 file, đủ 6 loại quan hệ, nhãn «đã có»/«sửa P2»/«P2» (`07` mục 1; tr.15, 30); ERD tổng 17 bảng (`06` mục 1) | Nhiều lớp còn «sửa P2»; mũi tên `IEmployeeDirectory <|.. EmployeeDirectory` thêm sau khi #9 merge |
| 4.2 | Tuần tự L2 (đóng phiếu xuyên phân hệ: khung `break` kiểm quyền trước giao dịch, `loop` gắn observer, `alt` COMMIT/ROLLBACK) và máy trạng thái phiếu (4 trạng thái, guard Q1, Q2) ở `08` mục 1, 2 (PR #16; tr.17 bản rút gọn, tr.31, 32 bản đầy đủ). Call Stack dự kiến khi đặt breakpoint ở `GoodwillPointsObserver.OnStateChanged` (`08` mục 1.3; tr.31). State Guard có code v1 (lớp cha từ chối, `ClosedState` không override gì) | Chưa đặt breakpoint, đọc Call Stack trên bản web (chưa có code v2) |
| 4.3 | Package diagram 4 tầng, module TV1/TV2/Chung, quy tắc phụ thuộc, 3 vòng của code v1 và cách bỏ (`07` mục 5; tr.5) | Chưa tạo project theo tầng mới; vòng v1 còn trong code tới P2 |
| 4.4 | 3 cây kế thừa TV1: `Employee` (4), `SupportTicket` (3), `TicketState` (4), hợp đồng lớp cha; LSP xuyên phân hệ: `Receptionist` của TV2 đi qua `TicketService` dưới kiểu `Employee`, không `is`/`as` (`07` mục 8.1; tr.30) | `Receptionist`, `Administrator` chưa có; `Employee` v1 mới có 3 quyền |
| 4.5 | 3 interface TV1 khai báo + 4 lớp TV1 cài cho TV2 (thêm `EmployeeDirectory`); hợp đồng chỉ truyền Id, số, record nhỏ; Composition Root theo request (`07` mục 5.2, 6.1; tr.15, 29). Biên bản 6.3 **đã chốt 29/11** (TV2 approve PR #15): đồng ý cả 10 dòng, sau khi TV1 sửa 4 điểm TV2 yêu cầu (`FindIds`, `GetRoomNumbers`, `IReportExporter` ghi `Stream`, thêm `IEmployeeDirectory`) | File `.cs` v2 chưa viết (P2); v1 còn `ITicketObserver(SupportTicket, …)` |
| 4.6 | State và Factory Method: vai trò từng lớp, vấn đề giải quyết, 4 + 3 nhược điểm, Live OCP `LostItemTicket` (2 lớp + 1 dòng đăng ký); Observer phía phát và nhược điểm (`07` mục 7.1, 7.3; tr.16). Code v1 có 4 trạng thái, 3 factory | Bảng đăng ký thay `switch` (P2); chưa tập Live OCP khi tắt AI (≥ 2 lần, P5) |
| 5.1 | Ma trận TC1-01…10: kỹ thuật, dữ liệu, kỳ vọng tính tay, giá trị biên và lý do chọn, lỗi tiêm thử (`10` mục 2, 2.1, 6; tr.20); Fake chéo `FakeStayLookup`, `FakeCustomerDirectory` (TC1-07, 08, 13). 11 ca v1 của TV1 xanh (106/106 cả giải pháp, build 0 warning) | TC1-02, 08, 09 chưa có; các ca còn lại phải sửa theo v2 ở P2 (TC1-14 (c) đổi kỳ vọng sang `AuthorizationException`, cần hỏi trước khi sửa test có sẵn) |
| 5.2 | Thiết kế TC1-11 (L2 đủ luồng), TC1-12 (L2 rollback, đọc lại qua kết nối mới), TC1-13 (R2 khớp tính tay), TC1-14 (RBAC 4 vai trò, gọi thẳng service); bảng tính tay R2 kèm 9 cách cài sai và số lệch (`10` mục 2, 4; tr.20, 33). TV2 đã tính lại bảng R2, khớp (review PR #14) | Chưa code; chưa có hạ tầng integration test và seed |
| 5.3 | Kế hoạch tiêm lỗi cho cả 14 ca, nơi tiêm, ca phải đỏ (`10` mục 6); chỗ đặt breakpoint theo tuần tự L2 (`08`, PR #16) | Chưa tập tiêm lỗi, debug xuyên phân hệ; chưa trả lời thử câu hỏi chéo phần TV2 |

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
Thang 10 cho 5 khía cạnh của slide tr.23, trọng số theo sheet "Nhóm 02 người". Chấm theo minh chứng có thật tới 29/11: thiết kế P1 đã đủ, code v2 chưa có (Cổng sản phẩm hiện là FAIL_RUN, P2 xử lý). Điểm chữ từng tiêu chí ở `Checklist_BTL_HTTTQL_v2026_TuDanhGia_L2.xlsx`.

### 4.1 Điểm TV1 [TV1]
| Khía cạnh (trọng số) | Tiêu chí (mục 2) | TV1 /10 | Việc còn thiếu chính |
|---|---|---|---|
| 1. Khối lượng, hoàn thiện chức năng (2,0) | 1.1–1.4 | 6 | trang frm000, frm001, frm101–frm106 và service v2; seed 7 bảng TV1; gói publish, README v2 |
| 2. Chất lượng, độ tin cậy (2,0) | 2.1–2.4 | 6 | SQLite, `UnitOfWork`, `AuthorizationException`, `DataAccessException`; đổi tên project; đo thời gian lưới frm103 |
| 3. Hiểu sâu phân tích (1,5) | 3.1–3.3 | 7 | phỏng vấn trực tiếp; `schema.sql`; Q5, Q6 bản v2; luồng 5.0 → D6 trên DFD |
| 4. Hiểu sâu thiết kế (3,0) | 4.1–4.6 | 7 | file `.cs` interface v2; bảng đăng ký thay `switch`; tập Live OCP khi tắt AI; đọc Call Stack L2 trên bản web |
| 5. Kiểm thử (1,5) | 5.1–5.3 | 6 | TC1-02, 08, 09 và 4 ca integration; tập tiêm lỗi, debug xuyên phân hệ |

### 4.2 Điểm TV2 và điểm chốt chung [TV2]
| Khía cạnh (trọng số) | Tiêu chí (mục 3.2) | TV2 /10 | Việc còn thiếu chính |
|---|---|---|---|
| 1. Khối lượng, hoàn thiện chức năng (2,0) | 1.1–1.4 | 4 | service và trang frm201–frm207 trên `v2` (hiện chỉ chạy dữ liệu mẫu trên máy TV2); seed 10 bảng TV2; xuất Excel; `git blame` TV2 mới 36,2% |
| 2. Chất lượng, độ tin cậy (2,0) | 2.1–2.4 | 4 | thành phần giao diện dùng chung trên `v2` (hạn 7/12); SQLite, L3 một giao dịch có rollback; kiểm quyền ở service; đo thời gian lưới frm201 |
| 3. Hiểu sâu phân tích (1,5) | 3.1–3.3 | 7 | ảnh biểu mẫu thật BM4–BM7; phỏng vấn trực tiếp; Q12 (observer) có code |
| 4. Hiểu sâu thiết kế (3,0) | 4.1–4.6 | 7 | `schema.sql` 10 bảng; file `.cs` 5 interface TV2 khai báo; vẽ lại `class.png`; ảnh `seq-l3-checkout`, `state-booking`; tập Live OCP `FrequentGuestSegment` |
| 5. Kiểm thử (1,5) | 5.1–5.3 | 6 | TC2-02, 06, 09, 10 đủ phần service; `FakeSurveyScheduler`, `FakeCustomerCareStats`, `FakeTicketQuery` theo interface v2; 4 ca integration TC2-11…14; tập tiêm lỗi, debug |

Điểm có trọng số (tổng trọng số 10): TV2 = (4×2 + 4×2 + 7×1,5 + 7×3 + 6×1,5) / 10 = 56,5 / 10 ≈ **5,7**; TV1 (mục 4.1) = 64,5 / 10 ≈ **6,5**.

**Điểm chốt chung: 7,2 / 10** (TV1 và TV2 chốt ngày 01/12, ghi trên slide phụ lục "Rà soát checklist và tự đánh giá" của bộ slide gộp `docs/slides/l2/HotelCRM_L2_gop.tex`, PR #26). Điểm từng khía cạnh do TV2 đề xuất, TV1 xác nhận trong PR #20:
- Khía cạnh 1, 2 chấm chung một mức 6: tới 01/12 cả hai phân hệ đều chưa có trang và CSDL v2 chạy được (Cổng sản phẩm FAIL_RUN), nhưng nền P2 (đổi tên project, cây ngoại lệ, phân quyền, SQLite) đã có PR.
- Khía cạnh 3–5 chấm 8: phân tích, thiết kế và kế hoạch kiểm thử bản v2 đã đủ cho cả hai phân hệ; bảng rà soát định mức nhóm 2 người trên slide đạt 9/10 dòng (dòng test mới đạt một phần vì chưa có ca integration).
- Điểm hai bên chấm riêng ngày 30/11 (cột TV1, TV2) và đề xuất cũ 6,1 chấm theo minh chứng tới 29/11, giữ lại để đối chiếu.

| Khía cạnh | TV1 (30/11) | TV2 (30/11) | Chốt chung (01/12) |
|---|---|---|---|
| 1. Khối lượng, hoàn thiện chức năng (2,0) | 6 | 4 | 6 |
| 2. Chất lượng, độ tin cậy (2,0) | 6 | 4 | 6 |
| 3. Hiểu sâu phân tích (1,5) | 7 | 7 | 8 |
| 4. Hiểu sâu thiết kế (3,0) | 7 | 7 | 8 |
| 5. Kiểm thử (1,5) | 6 | 6 | 8 |
| **Có trọng số** | 6,5 | 5,7 | **7,2** (72 / 10) |

Cách tính điểm chốt: (6×2 + 6×2 + 8×1,5 + 8×3 + 8×1,5) / 10 = (12 + 12 + 12 + 24 + 12) / 10 = 7,2.

Việc ưu tiên trước lần đánh giá sau (chung): đưa code v2 chạy trên SQLite để qua Cổng sản phẩm (P2, 4/12); đưa `git blame` mỗi người vào khoảng 40–60%; viết đủ 8 ca integration.

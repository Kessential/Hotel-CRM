# 02. Sơ đồ phân cấp chức năng (BFD)

Module M3 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.2). Sơ đồ: `diagrams/bfd.puml` (TV1) lấy từng khối bằng `!includesub` từ `bfd-tv1.iuml` và `bfd-tv2.iuml`; mỗi người chỉ sửa file `.iuml` của mình.

## 1. Cây BFD (ảnh) [Chung – TV1]

![Cây BFD của hệ thống CRM khách sạn](diagrams/bfd.png)

Nguồn: `diagrams/bfd.puml` (khung, TV1) lấy từng khối chức năng bằng `!includesub` từ `bfd-tv1.iuml` (TV1: khối `QTHT`, `NGHIEPVU`, `BAOCAO`) và `bfd-tv2.iuml` (TV2: khối `DANHMUC`, `NGHIEPVU`, `BAOCAO`); mỗi người chỉ sửa file `.iuml` của mình. Xuất ảnh: `java -jar tools/plantuml.jar -tpng docs/analysis/diagrams/bfd.puml`. Ảnh `bfd.png` xuất được khi `bfd-tv2.iuml` đã chia thành ba khối trên (TV2 sửa trong PR #9); trước đó PlantUML báo lỗi vì chưa có khối `DANHMUC`.

Cây dựng theo góp ý của thầy (chốt 29/11, thay cách chia 8 nhánh theo phân hệ của ngày 27/11): **3 nhánh chung** (Quản trị hệ thống, Quản lý danh mục, Báo cáo thống kê) cộng **các nhánh nghiệp vụ riêng** của từng phân hệ; mọi tên là cụm động từ; cây chỉ ghi chức năng, không ghi dữ liệu hay tên trang; phân rã tới cấp 4.
- **Cấp 1 (gốc):** Hệ thống CRM khách sạn.
- **Cấp 2:** 10 nhánh = 3 nhánh chung + 7 nhánh nghiệp vụ (TV1: F2, F3, F4; TV2: F5, F6, F7, F8).
- **Cấp 3:** 16 chức năng (TV1 7, TV2 9). Mỗi chức năng cấp 3 người dùng mở từ menu và ứng với một trang ở `docs/PLAN.md` mục 5.1; riêng F7.3 chạy tự động khi đóng phiếu yêu cầu, không có trang.
- **Cấp 4:** chức năng con; bảng ở mục 2.1 (F1–F4) và phần của TV2 (F5–F8).

| Nhánh cấp 2 | Loại | Chức năng cấp 3 | Trang | Người |
|---|---|---|---|---|
| F1 Quản trị hệ thống | chung | F1.1 Đăng nhập, đổi mật khẩu · F1.2 Cập nhật phòng ban, nhân viên, tài khoản | `frm000_login`, `frm101_dm_staff` | TV1 |
| Quản lý danh mục | chung | F6.1 Cập nhật danh mục loại phòng và phòng · F7.1 Cập nhật danh mục quà tặng | `frm202_dm_room`, `frm204_dm_reward` | TV2 |
| F2 Tiếp nhận yêu cầu | nghiệp vụ CSKH | F2.1 Lập phiếu yêu cầu | `frm102_nv_ticket_create` | TV1 |
| F3 Điều phối và xử lý phiếu yêu cầu | nghiệp vụ CSKH | F3.1 Tra cứu và phân công phiếu yêu cầu · F3.2 Xử lý phiếu yêu cầu và ghi nhật ký | `frm103_nv_ticket_search`, `frm104_nv_ticket_process` | TV1 |
| F4 Đánh giá hài lòng | nghiệp vụ CSKH | F4.1 Ghi phiếu khảo sát | `frm105_nv_survey` | TV1 |
| F5 Quản lý hồ sơ khách hàng | nghiệp vụ quan hệ KH | F5.1 Cập nhật hồ sơ khách · F5.2 Tra cứu hồ sơ 360 của khách | `frm201_dm_customer` | TV2 |
| F6 Quản lý lưu trú | nghiệp vụ quan hệ KH | F6.2 Đặt phòng, nhận phòng, trả phòng | `frm203_nv_stay` | TV2 |
| F7 Quản lý khách hàng thân thiết | nghiệp vụ quan hệ KH | F7.2 Theo dõi sổ điểm và đổi quà · F7.3 Cộng điểm thiện chí (tự động) | `frm205_nv_loyalty`; F7.3 không có trang | TV2 |
| F8 Chăm sóc khách hàng theo chương trình | nghiệp vụ quan hệ KH | F8.1 Lập và theo dõi chương trình chăm sóc | `frm206_nv_campaign` | TV2 |
| Báo cáo thống kê | chung | F4.2 Lập báo cáo CSKH (R1, R2) · F8.2 Lập báo cáo khách hàng và dashboard 360 (R3, R4, R5) | `frm106_bc_customer_care`, `frm207_bc_customer_360` | TV1 + TV2 |

**Mã chức năng giữ như cũ.** Mã F1.1–F8.2 đã dùng ở `01-khao-sat.md`, ở cột "Nút BFD" của Use Case, trang và DFD, nên không đánh số lại. Mã F đánh theo nhóm nghiệp vụ của từng phân hệ (trùng tiến trình 1.0–8.0 của DFD mức 0); cây gom các chức năng đó theo chuẩn 3 nhánh chung. Vì vậy F6.1, F7.1 nằm dưới "Quản lý danh mục", F4.2, F8.2 nằm dưới "Báo cáo thống kê", và hai nhánh chung này không có mã F riêng. Nhánh F1 đổi tên "Hệ thống & nhân sự" thành "Quản trị hệ thống", nội dung không đổi.

Tên nhánh, tên chức năng theo `docs/PLAN.md` mục 4.2 (sửa 29/11). Trang chủ `frm001_main` không có trên cây: nó chỉ ghép các khối số liệu và "Việc cần làm" của hai phân hệ, không có chức năng riêng.

Đối chiếu định mức nhóm 2 người (`docs/PLAN.md` mục 5.10): nhánh cấp 2 ≥ 6 và ≥ 3 mỗi người → đạt 10. TV1 có 4 nhánh chỉ gồm chức năng của mình (F1, F2, F3, F4), TV2 có 5 (Quản lý danh mục, F5, F6, F7, F8); nhánh Báo cáo thống kê có chức năng của cả hai.

## 2. Nút lá ↔ Form ↔ UC ↔ Service

### 2.1 F1–F4 [TV1]
File sơ đồ: `diagrams/bfd-tv1.iuml` (khối `QTHT`: nhánh F1; khối `NGHIEPVU`: nhánh F2, F3, F4; khối `BAOCAO`: F4.2 dưới nhánh chung "Báo cáo thống kê"). Tên chức năng theo `docs/PLAN.md` mục 4.2, tên trang theo mục 5.1, UC theo mục 4.3; mỗi chức năng cấp 3 ứng với đúng một trang.

| Nhánh cấp 2 | Chức năng cấp 3 | Mô tả | Trang | UC | Service | Hàm (dự kiến) | Lớp Domain quyết định |
|---|---|---|---|---|---|---|---|
| F1 Quản trị hệ thống | F1.1 Đăng nhập, đổi mật khẩu | Đăng nhập bằng tên đăng nhập và mật khẩu; menu hiện theo vai trò; đổi mật khẩu của mình; đăng xuất | `frm000_login` | UC01 | `AuthService` | `Login`, `ChangePassword` | `Employee` (sai mật khẩu, tài khoản bị khóa); băm PBKDF2 ở `PasswordHasher` (BLL) |
| | F1.2 Cập nhật phòng ban, nhân viên, tài khoản | Master-Detail phòng ban → nhân viên (số phiếu đang giữ). Thêm, sửa phòng ban; thêm, sửa nhân viên và tài khoản (vai trò, bộ phận, khóa/mở) | `frm101_dm_staff` | UC01 | `EmployeeService` | `GetDepartments`, `SaveDepartment`, `GetEmployees`, `SaveEmployee`, `SetActive` | `Department`, `Employee` + 4 lớp con (Q6) |
| F2 Tiếp nhận yêu cầu | F2.1 Lập phiếu yêu cầu | Chọn loại phiếu (khiếu nại, yêu cầu dịch vụ, sửa chữa), tìm khách, chọn phòng (bắt buộc với phiếu sửa chữa), nhập tiêu đề, nội dung, mức ưu tiên; hiện hạn SLA dự kiến trước khi lưu | `frm102_nv_ticket_create` | UC02 | `TicketService` | `FindCustomers`, `GetActiveRooms`, `PreviewDueAt`, `CreateTicket` | `TicketFactory` + 3 factory (tạo đúng lớp con), `SupportTicket` (Q3), `MaintenanceTicket` (Q4); hỏi TV2 qua `ICustomerDirectory`, `IStayLookup` (L1) |
| F3 Điều phối và xử lý phiếu yêu cầu | F3.1 Tra cứu và phân công phiếu yêu cầu | Lọc theo trạng thái, ưu tiên, loại, nhân viên, khoảng ngày, từ khóa, chỉ phiếu trễ SLA; nút "Xóa lọc"; phân công cho một nhân viên hoặc phân công tự động | `frm103_nv_ticket_search` | UC03 | `TicketService` | `Search`, `AssignManually`, `AutoAssign` | `Employee.EnsureCanAssign` (Q6), `SupportTicket.AssignTo`, `Agent.EnsureCanTake` (Q2) |
| | F3.2 Xử lý phiếu yêu cầu và ghi nhật ký | Master-Detail phiếu → nhật ký xử lý (số bước, thời gian xử lý). Bắt đầu, giải quyết, đóng, mở lại; mỗi lần đổi trạng thái ghi một dòng nhật ký | `frm104_nv_ticket_process` | UC04 | `TicketService` | `GetDetail`, `Start`, `Resolve`, `Close`, `Reopen` | `SupportTicket` + `TicketState` và 4 trạng thái (Q1), `TicketLog`; phát sự kiện qua `ITicketObserver` (L2, Q12) |
| F4 Đánh giá hài lòng | F4.1 Ghi phiếu khảo sát | Master-Detail phiếu khảo sát Chờ → điểm 1–5 từng tiêu chí (điểm trung bình tính ngay); ý kiến khác | `frm105_nv_survey` | UC05 | `SurveyService` | `GetPending`, `GetCriteria`, `Complete` | `SatisfactionSurvey` (Q5), `SurveyAnswer`, `SurveyCriterion` |
| Báo cáo thống kê (chung) | F4.2 Lập báo cáo CSKH | R1 hiệu suất nhân viên CSKH; R2 phiếu yêu cầu & SLA theo loại, tháng, hạng khách (biểu đồ); lọc khoảng ngày; xuất Excel | `frm106_bc_customer_care` | UC06 | `CustomerCareReportService` | `GetAgentPerformance` (R1), `GetTicketSla` (R2); xuất qua `IReportExporter` | – (chỉ đọc); hạng khách lấy theo lô qua `ICustomerDirectory` |

**Phân rã đến cấp 4** (tên động từ, chỉ ghi chức năng; cùng nội dung với `bfd-tv1.iuml`):

| Nhánh cấp 2 | Cấp 3 | Cấp 4 |
|---|---|---|
| F1 Quản trị hệ thống | F1.1 Đăng nhập, đổi mật khẩu | F1.1.1 Đăng nhập · F1.1.2 Đổi mật khẩu · F1.1.3 Đăng xuất |
| | F1.2 Cập nhật phòng ban, nhân viên, tài khoản | F1.2.1 Thêm, sửa phòng ban · F1.2.2 Thêm, sửa nhân viên và tài khoản · F1.2.3 Khóa, mở tài khoản · F1.2.4 Xem nhân viên theo phòng ban |
| F2 Tiếp nhận yêu cầu | F2.1 Lập phiếu yêu cầu | F2.1.1 Tìm khách · F2.1.2 Kiểm tra phòng khách đang ở (phiếu sửa chữa, Q4) · F2.1.3 Tính hạn SLA dự kiến (nâng ưu tiên theo hạng khách, Q3) · F2.1.4 Lưu phiếu yêu cầu |
| F3 Điều phối và xử lý phiếu yêu cầu | F3.1 Tra cứu và phân công phiếu yêu cầu | F3.1.1 Tìm và lọc phiếu yêu cầu · F3.1.2 Phân công thủ công · F3.1.3 Phân công tự động (người ít việc nhất, Q2) |
| | F3.2 Xử lý phiếu yêu cầu và ghi nhật ký | F3.2.1 Bắt đầu xử lý · F3.2.2 Giải quyết phiếu · F3.2.3 Đóng phiếu (L2) · F3.2.4 Mở lại phiếu · F3.2.5 Xem nhật ký xử lý |
| F4 Đánh giá hài lòng | F4.1 Ghi phiếu khảo sát | F4.1.1 Tạo phiếu khảo sát chờ (tự động khi khách trả phòng, L3) · F4.1.2 Tìm phiếu khảo sát chờ · F4.1.3 Chấm điểm từng tiêu chí · F4.1.4 Lưu phiếu khảo sát · F4.1.5 Xem lại phiếu đã khảo sát |
| Báo cáo thống kê | F4.2 Lập báo cáo CSKH | F4.2.1 Lập báo cáo hiệu suất nhân viên CSKH (R1) · F4.2.2 Lập báo cáo phiếu yêu cầu và SLA (R2) · F4.2.3 Xuất báo cáo ra Excel |

- Tên hàm service chốt ở M6 (`07-thiet-ke-lop.md` mục 3.2 và 6.1, PR #15). Mọi hàm ghi dữ liệu nhận `actor` và gọi `actor.EnsureCan…()` trước khi làm (Q6).
- F1.1 và F1.2 cùng thuộc UC01 (PLAN 4.3) nhưng là hai trang, hai service: `frm000` ai cũng dùng, `frm101` chỉ Admin sửa (Quản lý xem).
- F4.1.1 là chức năng cấp 4 tự động: `SurveyScheduler` (BLL của TV1) tạo phiếu khi phân hệ TV2 gọi `ISurveyScheduler` lúc trả phòng. Nó nằm dưới F4.1 vì phiếu Chờ là đầu vào của trang `frm105`. Hai lớp còn lại TV1 cài cho TV2 gọi, `TicketQuery` và `CustomerCareStats` (L4–L6, `03-use-case.md` mục 4), chỉ trả lời câu hỏi của phân hệ kia nên không thành chức năng trên cây.
- Lớp đã có code từ v1, dùng lại và sửa theo v2: `SupportTicket` + 3 lớp con, `TicketState` + 4 trạng thái, 3 factory, `Agent.EnsureCanTake`, `Employee.EnsureCan…`, `AuthService.Login`, `PasswordHasher`.

### 2.2 F5–F8 [TV2]
File sơ đồ: `diagrams/bfd-tv2.iuml` (nhánh cấp 2 F5–F8 và nút lá cấp 3). Tên nhánh cấp 2 trùng PLAN 4.2 và tên tiến trình 5.0–8.0 của DFD mức 0; tên nút lá là cụm động từ, mỗi nút lá ứng với một Form.

| Cấp 2 | Nút lá (cấp 3) | Mô tả | Form | UC | Service | Hàm (dự kiến) | Lớp Domain quyết định |
|---|---|---|---|---|---|---|---|
| F5 Hồ sơ khách hàng 360 | F5.1 Cập nhật hồ sơ khách | Thêm, sửa, xóa, tìm khách; lọc theo từ khóa, hạng, quốc tịch, đồng ý ưu đãi | frm201_dm_khach_hang | UC07 | `CustomerService` | `Search`, `Create`, `Update`, `Delete` | `Customer` (Q7, Q13) |
| | F5.2 Tra cứu hồ sơ 360 của khách | Xem lưu trú, tương tác, giao dịch điểm của khách đang chọn; tổng chi tiêu, số lần ở, số dư | frm201 (phần chi tiết) | UC07 | `CustomerService` | `GetProfile` | – (chỉ đọc) |
| F6 Lưu trú | F6.1 Cập nhật danh mục loại phòng và phòng | Loại phòng (giá/đêm, sức chứa) và các phòng thuộc loại đó | frm202_dm_phong | UC08 | `StayService` | `GetRoomTypes`, `SaveRoomType`, `SaveRoom` | `RoomType`, `Room` |
| | F6.2 Đặt phòng, nhận phòng, trả phòng | Đặt, nhận, trả, hủy; trả phòng cộng điểm và sinh phiếu khảo sát chờ | frm203_nv_luu_tru | UC08 | `StayService` | `FindAvailableRooms`, `Book`, `CheckIn`, `CheckOut`, `Cancel`, `Search` | `Booking`, `Room` (Q8), `MembershipTier`, `Customer` (Q9) |
| F7 Khách hàng thân thiết | F7.1 Cập nhật danh mục quà tặng | Quà, điểm quy đổi, hạng tối thiểu, số lượng | frm204_dm_qua_tang | UC09 | `LoyaltyService` | `GetRewards`, `SaveReward` | `Reward` |
| | F7.2 Theo dõi sổ điểm và đổi quà | Xem sổ điểm, đổi quà, hủy lượt đổi | frm205_nv_doi_qua | UC09 | `LoyaltyService` | `GetLedger`, `Redeem`, `CancelRedemption` | `Reward`, `RewardRedemption`, `PointTransaction` (Q10) |
| F8 Chiến dịch & báo cáo khách hàng | F8.1 Lập và theo dõi chiến dịch chăm sóc | Chọn phân khúc, lập danh sách, ghi phản hồi | frm206_nv_chien_dich | UC10 | `CampaignService` | `GetSegments`, `PreviewTargets`, `Create`, `RecordResponse` | `Campaign` (Q11), `ISegmentStrategy` |
| | F8.2 Lập báo cáo khách hàng và dashboard 360 | R3, R4, R5, xuất Excel | frm207_bc_khach_hang | UC11 | `CustomerReportService`, `DashboardService` | `GetTierReport` (R3), `GetCampaignReport` (R4), `GetDashboard` (R5) | – (chỉ đọc) |

- Tên hàm service là dự kiến, chốt ở M6 (`07-thiet-ke-lop.md` mục 4). Mọi hàm ghi dữ liệu nhận `actor` để kiểm quyền (Q6).
- F5.1 và F5.2 cùng nằm trên frm201 (PLAN 5.1) vì đây là Form Master-Detail: lưới khách là Master (F5.1), các tab lưu trú/tương tác/sổ điểm là Detail (F5.2). Hai nút lá vẫn là hai chức năng riêng với hai nhóm hàm service khác nhau (sửa dữ liệu và chỉ đọc).
- Lớp Domain đã có code (PR #2): `MembershipTier` (`EarnRate`, `PointsFor`, `IsAtLeast`), `Reward`, `RewardRedemption`, `PointTransaction`, `Campaign`, `CampaignTarget`; `ISegmentStrategy` + 3 phân khúc (ở BLL).

## 3. Đối chiếu HuongdanXDHTTTQL [Chung – TV1]

**Hướng dẫn và góp ý của thầy:**
1. Slide BFD của HuongdanXDHTTTQL: BFD vẽ **chức năng chương trình**, không vẽ chức năng nghiệp vụ; mỗi chức năng dưới gốc ứng với một form; nhóm chức năng hợp lý và cân đối; thường có 3 nhánh chung (Quản trị hệ thống, Quản lý thông tin danh mục, Báo cáo thống kê) và các nhánh nghiệp vụ đặc thù.
2. Góp ý của thầy cho nhóm (TV2 ghi lại trong PR #9: `02-bfd.md` mục 2.3–2.4 và `docs/PROGRESS.md` mục 8 của nhánh `tv2/m9-slides`): hệ thống nào cũng có 3 nhánh chung, cộng các nhánh nghiệp vụ riêng nếu có; mọi tên chức năng là động từ; sơ đồ thể hiện tất cả chức năng chương trình có; chỉ trình bày chức năng, không ghi dữ liệu.

Ngày 27/11 nhóm định giữ 8 nhánh theo phân hệ (lý do cũ: hướng dẫn chỉ ghi "thông thường"). Sau góp ý của thầy, ngày 29/11 nhóm đổi sang cây ở mục 1.

| Điểm của hướng dẫn / góp ý | Cây của nhóm | Kết quả |
|---|---|---|
| 3 nhánh chung | F1 Quản trị hệ thống; Quản lý danh mục (F6.1, F7.1); Báo cáo thống kê (F4.2, F8.2) | đạt |
| Nhánh nghiệp vụ riêng | 7 nhánh: TV1 F2, F3, F4 (chăm sóc & hỗ trợ khách hàng); TV2 F5, F6, F7, F8 (quan hệ khách hàng & khách hàng thân thiết) | đạt |
| Tên là động từ, chỉ ghi chức năng | mọi nút từ cấp 2 trở xuống là cụm động từ; không ghi bảng, cột hay tên trang trên cây | đạt |
| Thể hiện đủ chức năng | 16 chức năng cấp 3, phân rã cấp 4 (mục 2.1 và phần của TV2); gồm cả chức năng tự động (F4.1.1 tạo phiếu khảo sát chờ, F7.3 cộng điểm thiện chí) | đạt |
| Chức năng chương trình, mỗi chức năng ↔ một form | mỗi chức năng cấp 3 ↔ một trang web. Ngoại lệ: F5.1 và F5.2 cùng trang Master-Detail `frm201` (lý do ở mục 2.2); F7.3 chạy tự động, không có trang | đạt, có 2 trường hợp ghi rõ |
| Hợp lý và cân đối | mỗi nhánh 1–2 chức năng cấp 3; mỗi chức năng cấp 3 có 2–6 chức năng cấp 4, trừ F7.3 (tự động); TV1 7 chức năng cấp 3, TV2 9 | đạt |
| Checklist nhóm 2 người: ≥ 6 nhánh cấp 2, ≥ 3 nhánh mỗi người | 10 nhánh; TV1 4, TV2 5 nhánh chỉ gồm chức năng của mình | đạt |

**Những điểm cần nói khi vấn đáp:**
1. **Vì sao vẫn tách nhánh nghiệp vụ theo phân hệ.** Nếu chỉ có một nhánh "Nghiệp vụ" cho mỗi phân hệ thì cây có 5 nhánh, không đạt định mức ≥ 6 nhánh cấp 2 và ≥ 3 nhánh mỗi người của checklist. Mỗi nhóm nghiệp vụ (tiếp nhận, điều phối, khảo sát; hồ sơ, lưu trú, khách hàng thân thiết, chương trình chăm sóc) là một nhánh, trùng một tiến trình của DFD mức 0.
2. **Vì sao giữ mã F cũ.** Mã F gắn với trang, Use Case, DFD và các tài liệu đã duyệt. Đánh số lại theo vị trí trên cây thì phải sửa mọi tài liệu mà không thêm thông tin nào. Hai nhánh chung "Quản lý danh mục", "Báo cáo thống kê" chỉ gom chức năng đã có mã nên không có mã riêng.
3. **Nhánh chung trộn chức năng của hai người có làm khó chia phần không.** Không: mỗi chức năng cấp 3 vẫn thuộc trọn một người (cột "Người" ở mục 1), và mỗi người chỉ sửa khối của mình trong file `.iuml` của mình.
4. **Danh mục nào không có trang.** Danh mục tiêu chí khảo sát (`survey_criteria`) nạp sẵn 5 tiêu chí từ `seed.sql`, không có trang sửa (`docs/PLAN.md` mục 5.1, 5.2), nên nhánh "Quản lý danh mục" không có chức năng của TV1.

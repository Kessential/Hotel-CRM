# 05. Sơ đồ luồng dữ liệu (DFD)

Module M4 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.3). Ký hiệu Gane–Sarson cho cả nhóm; tác nhân, tiến trình mức 0 và kho D1–D11 lấy đúng danh mục ở mục 1.5 của file task.

## 1. Ký hiệu, tác nhân, kho dữ liệu [Chung – TV1]

### 1.1 Ký hiệu
Cả nhóm dùng Gane–Sarson, vẽ bằng PlantUML theo đúng cách TV2 đã vẽ ở `diagrams/dfd-level1-f7.puml` (mục 5). Ảnh PNG cùng tên nằm cạnh file `.puml`: `java -jar tools/plantuml.jar -tpng docs/analysis/diagrams/dfd-*.puml`.

| Thành phần | Gane–Sarson | Trong file `.puml` |
|---|---|---|
| Tác nhân ngoài | hình chữ nhật tô đậm | `rectangle "tên" as X #EEEEEE;line.bold` |
| Tiến trình | hình chữ nhật bo góc; ô trên ghi số hiệu, ô dưới ghi tên | `rectangle "3.1\n──────────\ntên"` với `skinparam roundCorner 20` |
| Tiến trình của nhánh khác (chỉ ở mức 1, để thấy nguồn dữ liệu) | như tiến trình | thêm `line.dashed` |
| Kho dữ liệu | hình chữ nhật hở cạnh phải, ô trái ghi mã | `rectangle "Dn │ tên" #F5F5F5`; PlantUML không để hở được cạnh phải |
| Luồng dữ liệu | mũi tên có nhãn | `A --> B : nhãn` |
| Tiến trình vừa đọc vừa ghi cùng một kho | hai mũi tên, hoặc một mũi tên hai đầu | chỉ dùng ở DFD mức 0 cho đỡ rối: `P <--> D : đọc / ghi` |

DFD mức 0 xếp ba cột: tác nhân bên trái, tiến trình ở giữa, kho bên phải; nhãn trên ảnh là bản rút gọn, nội dung đủ ở bảng mục 3.2.

### 1.2 Quy ước vẽ
- **Nhãn luồng là danh từ** chỉ dữ liệu đi qua (ví dụ "phiếu yêu cầu mới"), không phải động từ.
- **Nội dung do khách cung cấp vẽ từ Khách hàng**, dù trên thực tế lễ tân hay nhân viên gõ vào máy (phản ánh, thông tin cá nhân, điểm khảo sát, yêu cầu đổi quà). Luồng từ một tác nhân nhân viên là quyết định hay thao tác của chính người đó (phân công, đóng phiếu, ghi chú giải quyết). Vì vậy Lễ tân ít luồng vào: phần lớn việc của lễ tân là chuyển lời khách.
- **Admin** làm được mọi việc (`04-quy-tac.md` mục 1) nhưng sơ đồ chỉ vẽ luồng của việc riêng Admin (tài khoản, danh mục phòng, dịch vụ, quà). Việc Admin làm thay vai trò khác không vẽ lại.
- **Đăng nhập:** mọi tác nhân nhân viên gửi "đăng nhập" tới 1.0. Vai trò đăng nhập quyết định luồng nào được phép (Q6); việc kiểm quyền không vẽ thành luồng riêng.
- **Luồng liên phân hệ:** vẽ từ tiến trình đang chạy giao dịch tới kho của phân hệ kia (ghi), hoặc từ kho đó tới tiến trình (đọc); nhãn ghi tên interface và mã L. Trong code, tiến trình không đụng bảng của phân hệ kia mà gọi interface; bên kia cài interface và đọc/ghi bảng của mình. Cách này khớp với sơ đồ F7 của TV2 (luồng 3.0 → D9, 6.0 → D9).
- **Tên:** tác nhân, tiến trình, kho theo `docs/tasks/v2-p1-analysis.md` mục 1.5 (bản sửa 29/11); chữ theo mục 1.6 ("phiếu yêu cầu", "chương trình chăm sóc").
- **Tác nhân "Admin":** từ 29/11 tiến trình 1.0 tên "Quản trị hệ thống" (nhánh F1 của cây BFD mới). Để tác nhân không trùng tên tiến trình, DFD ghi tác nhân là "Admin" (mục 1.5 ghi "Quản trị hệ thống (Admin)").

### 1.3 Tác nhân ngoài
| Tác nhân | Là ai | Luồng chính |
|---|---|---|
| Khách hàng | khách của khách sạn; không đăng nhập hệ thống | đưa phản ánh, thông tin cá nhân, yêu cầu lưu trú, dùng dịch vụ, đổi quà, điểm khảo sát, phản hồi ưu đãi; nhận mã phiếu và hạn xử lý, kết quả giải quyết, xác nhận lưu trú, sổ điểm, ưu đãi |
| Admin | vai trò Admin | tài khoản, phòng ban, nhân viên; loại phòng, phòng, dịch vụ khách sạn, quà |
| Quản lý | trưởng bộ phận | phân công, đóng, mở lại phiếu; xóa khách; lập chương trình chăm sóc; nhận báo cáo R1–R5 |
| Lễ tân | nhân viên quầy | ghi nội dung tương tác với khách; nhận danh sách đặt phòng, hồ sơ khách 360, phiếu khảo sát chờ |
| Nhân viên CSKH | nhân viên bộ phận Quan hệ khách hàng, Buồng phòng, Kỹ thuật | bắt đầu xử lý, ghi chú giải quyết; nhận phiếu được giao, danh sách khách cần chăm sóc |

### 1.4 Tiến trình mức 0
Tám tiến trình là 8 nhóm nghiệp vụ, trùng mã F1–F8 của BFD. Từ 29/11 cây BFD gom chức năng theo 3 nhánh chung (Quản trị hệ thống, Quản lý danh mục, Báo cáo thống kê) và các nhánh nghiệp vụ (`docs/PLAN.md` mục 4.2, `02-bfd.md`). Mã F không đổi, nên một tiến trình DFD gồm mọi chức năng cùng mã dù chúng nằm ở nhánh nào trên cây: F6.1, F7.1 nằm dưới "Quản lý danh mục", F4.2, F8.2 nằm dưới "Báo cáo thống kê", nhưng vẫn thuộc tiến trình 6.0, 7.0, 4.0, 8.0. DFD chia theo dữ liệu đi qua, cây BFD chia theo cách người dùng tìm chức năng; hai cách gom khác nhau là bình thường.

| Mã | Tiến trình | Chức năng (mã F) | Chủ | Trang | UC |
|---|---|---|---|---|---|
| 1.0 | Quản trị hệ thống | F1.1, F1.2 | TV1 | `frm000_login`, `frm101_dm_staff` | UC01 |
| 2.0 | Tiếp nhận yêu cầu | F2.1 | TV1 | `frm102_nv_ticket_create` | UC02 |
| 3.0 | Điều phối & xử lý | F3.1, F3.2 | TV1 | `frm103_nv_ticket_search`, `frm104_nv_ticket_process` | UC03, UC04 |
| 4.0 | Đánh giá hài lòng | F4.1; F4.2 (nhánh Báo cáo thống kê) | TV1 | `frm105_nv_survey`, `frm106_bc_customer_care` | UC05, UC06 |
| 5.0 | Hồ sơ khách hàng 360 | F5.1, F5.2 | TV2 | `frm201_dm_customer` | UC07 |
| 6.0 | Lưu trú | F6.1 (nhánh Quản lý danh mục); F6.2; F6.3 | TV2 | `frm202_dm_room`, `frm203_nv_stay`, `frm208_dm_service` | UC08 |
| 7.0 | Khách hàng thân thiết | F7.1 (nhánh Quản lý danh mục); F7.2; F7.3 | TV2 | `frm204_dm_reward`, `frm205_nv_loyalty` | UC09 |
| 8.0 | Chương trình chăm sóc & báo cáo khách hàng | F8.1; F8.2 (nhánh Báo cáo thống kê) | TV2 | `frm206_nv_campaign`, `frm207_bc_customer_360` | UC10, UC11 |

F7.3 "Cộng điểm thiện chí" (TV2) không có trang: nó chạy bên trong giao dịch đóng phiếu của 3.0, qua `ITicketObserver`. Vì vậy DFD vẽ luồng ghi điểm thiện chí từ 3.0 sang D9 (giống sơ đồ F7 của TV2), không vẽ 3.0 → 7.0.

### 1.5 Kho dữ liệu
Mỗi kho ứng với bảng ở `docs/PLAN.md` mục 5.2. Hai cột cuối lấy từ DFD mức 0 (mục 3); mã L đánh dấu luồng đi qua interface ranh giới.

| Mã | Kho | Bảng | Chủ | Tiến trình ghi | Tiến trình đọc |
|---|---|---|---|---|---|
| D1 | Nhân viên & phòng ban | `departments`, `employees` | TV1 | 1.0 | 1.0, 3.0, 4.0, 5.0, 8.0 |
| D2 | Phiếu yêu cầu | `tickets` | TV1 | 2.0, 3.0 | 1.0, 3.0, 4.0, 5.0 (L5, hồ sơ 360), 8.0 (L4, L6) |
| D3 | Nhật ký xử lý | `ticket_logs` | TV1 | 2.0, 3.0 | 3.0 |
| D4 | Khảo sát | `survey_criteria`, `surveys`, `survey_answers` | TV1 | 4.0, 6.0 (L3) | 4.0, 8.0 (L6) |
| D5 | Khách hàng | `customers` | TV2 | 5.0, 6.0, 3.0 (L2) | 2.0 (L1), 3.0, 4.0, 5.0, 6.0, 7.0, 8.0 |
| D6 | Tương tác | `interactions` | TV2 | 3.0 (L2), 5.0, 6.0 | 5.0 |
| D7 | Phòng & dịch vụ | `room_types`, `rooms`, `hotel_services` | TV2 | 6.0 | 2.0 (L1), 3.0, 4.0, 5.0, 6.0 |
| D8 | Lưu trú | `bookings`, `service_usages` | TV2 | 6.0 | 2.0 (L1), 3.0, 4.0, 5.0, 6.0, 8.0 |
| D9 | Sổ điểm | `point_transactions` | TV2 | 3.0 (L2), 6.0, 7.0 | 3.0 (L2), 5.0, 6.0, 7.0, 8.0 |
| D10 | Quà tặng & lượt đổi | `rewards`, `reward_redemptions` | TV2 | 7.0 | 7.0, 8.0 (R3) |
| D11 | Chương trình chăm sóc | `campaigns`, `campaign_targets` | TV2 | 8.0 | 5.0, 8.0 |

Kho nào cũng có ít nhất một tiến trình ghi và một tiến trình đọc. `survey_criteria` (5 tiêu chí) nạp từ dữ liệu mẫu, không có trang sửa, nên không có luồng ghi riêng.

## 2. DFD ngữ cảnh [Chung – TV1]
Sơ đồ: `diagrams/dfd-context.puml`. Cả hệ thống là một tiến trình "0 Hệ thống CRM khách sạn", xung quanh là 5 tác nhân ngoài; không vẽ kho.

| Tác nhân | Vào hệ thống | Ra khỏi hệ thống |
|---|---|---|
| Khách hàng | phản ánh, yêu cầu (BM1); điểm khảo sát, góp ý (BM3); thông tin cá nhân (BM4); yêu cầu đặt, nhận, trả, hủy phòng (BM5), dùng dịch vụ; yêu cầu xem điểm, đổi quà, hủy đổi (BM6); phản hồi ưu đãi | mã phiếu, hạn xử lý dự kiến; kết quả giải quyết; xác nhận đặt, nhận, trả phòng; sổ điểm, phiếu đổi quà, thông báo từ chối; ưu đãi chương trình chăm sóc |
| Admin | đăng nhập; tài khoản, phòng ban, nhân viên; loại phòng, phòng, dịch vụ; thông tin quà | danh sách nhân viên |
| Quản lý | đăng nhập, đổi mật khẩu; điều kiện tra cứu, quyết định phân công, đóng, mở lại phiếu yêu cầu; yêu cầu xóa khách; chương trình chăm sóc; kỳ báo cáo | danh sách nhân viên; danh sách phiếu yêu cầu, nhật ký xử lý; báo cáo R1–R5, dashboard 360, file Excel |
| Lễ tân | đăng nhập, đổi mật khẩu; nội dung tương tác với khách | phiếu khảo sát chờ; hồ sơ khách 360; danh sách đặt phòng, phòng trống, dịch vụ đã dùng |
| Nhân viên CSKH | đăng nhập, đổi mật khẩu; bắt đầu xử lý, ghi chú giải quyết | phiếu được giao; danh sách khách cần chăm sóc (BM7) |

Mỗi luồng ở bảng trên là hợp của các luồng cùng tác nhân ở DFD mức 0 (mục 3.3).

## 3. DFD mức 0 [Chung – TV1]
Sơ đồ: `diagrams/dfd-level0.puml`. Tám tiến trình 1.0–8.0 (mục 1.4), 11 kho D1–D11 (mục 1.5), 5 tác nhân (mục 1.3). Sơ đồ xếp ba cột (tác nhân, tiến trình, kho); nhãn trên ảnh rút gọn, cặp đọc/ghi cùng kho gộp thành một mũi tên hai đầu (mục 1.1). Bảng ở mục 3.2 là danh sách đầy đủ; mỗi dòng của bảng có trên ảnh.

### 3.1 Tóm tắt
| Tiến trình | Chủ | Nhận gì | Làm gì | Ghi vào |
|---|---|---|---|---|
| 1.0 Quản trị hệ thống | TV1 | đăng nhập; tài khoản, phòng ban, nhân viên | đăng nhập, đổi mật khẩu (PBKDF2); quản lý phòng ban, nhân viên, tài khoản | D1 |
| 2.0 Tiếp nhận yêu cầu | TV1 | phản ánh của khách; hạng khách (L1); phòng đang ở (L1) | lập phiếu, nâng ưu tiên, tính hạn SLA (Q3), kiểm phòng (Q4) | D2, D3 |
| 3.0 Điều phối & xử lý | TV1 | quyết định của quản lý; thao tác của CSKH | tra cứu, phân công (Q2), đổi trạng thái (Q1), ghi nhật ký; đóng phiếu thì cộng điểm thiện chí, ghi tương tác (L2) | D2, D3; D5, D6, D9 qua `ITicketObserver` |
| 4.0 Đánh giá hài lòng | TV1 | điểm khảo sát của khách; kỳ báo cáo | ghi phiếu khảo sát (Q5); báo cáo R1, R2 | D4 |
| 5.0 Hồ sơ khách hàng 360 | TV2 | thông tin cá nhân; nội dung tương tác; yêu cầu xóa khách | thêm, sửa, xóa hồ sơ (Q7, Q13); xem hồ sơ 360; ghi tương tác | D5, D6 |
| 6.0 Lưu trú | TV2 | yêu cầu đặt, nhận, trả, hủy phòng, dùng dịch vụ; danh mục phòng, dịch vụ | đặt, nhận, trả, hủy (Q8); ghi nhận dịch vụ (Q14); trả phòng thì cộng điểm, xét hạng (Q9), ghi tương tác, tạo phiếu khảo sát chờ (L3) | D7, D8, D5, D6, D9; D4 qua `ISurveyScheduler` |
| 7.0 Khách hàng thân thiết | TV2 | thông tin quà; yêu cầu đổi quà | danh mục quà; sổ điểm, đổi quà, hủy đổi (Q10) | D9, D10 |
| 8.0 Chương trình chăm sóc & báo cáo khách hàng | TV2 | chương trình chăm sóc; phản hồi; kỳ báo cáo | chọn khách theo phân khúc (Q11, L4); ghi phản hồi; báo cáo R3, R4, R5 (L6) | D11 |

### 3.2 Luồng dữ liệu
| Từ | Đến | Luồng | Ghi chú |
|---|---|---|---|
| **1.0** | | | |
| Admin | 1.0 | đăng nhập; tài khoản, phòng ban, nhân viên | |
| Quản lý, Lễ tân, Nhân viên CSKH | 1.0 | đăng nhập, đổi mật khẩu | 3 mũi tên |
| 1.0 | Admin, Quản lý | danh sách nhân viên | Quản lý chỉ xem (Q6) |
| D1 | 1.0 | tài khoản (mật khẩu băm, muối), phòng ban | |
| 1.0 | D1 | tài khoản, phòng ban, nhân viên mới / đã sửa; mật khẩu mới | |
| D2 | 1.0 | số phiếu đang giữ của từng nhân viên | `frm101_dm_staff` phần chi tiết |
| **2.0** | | | |
| Khách hàng | 2.0 | phản ánh, yêu cầu (BM1) | loại, nội dung, phòng, mức khẩn |
| 2.0 | Khách hàng | mã phiếu, hạn xử lý dự kiến | Q3 |
| D5 | 2.0 | khách, hệ số SLA, mức nâng ưu tiên | `ICustomerDirectory`, L1 |
| D8 | 2.0 | phòng khách đang ở | `IStayLookup`, L1, Q4 |
| D7 | 2.0 | số phòng của phòng đang ở | `IStayLookup`, L1 |
| 2.0 | D2 | phiếu yêu cầu mới (ưu tiên đã nâng, hạn SLA) | |
| 2.0 | D3 | dòng nhật ký Lập phiếu | Q1 |
| **3.0** | | | chi tiết ở mức 1 (mục 4) |
| Quản lý | 3.0 | điều kiện tra cứu; quyết định phân công, đóng, mở lại | |
| 3.0 | Quản lý | danh sách phiếu yêu cầu (trễ SLA), nhật ký xử lý | |
| Nhân viên CSKH | 3.0 | bắt đầu xử lý, ghi chú giải quyết | |
| 3.0 | Nhân viên CSKH | phiếu được giao | |
| 3.0 | Khách hàng | kết quả giải quyết | |
| D1 | 3.0 | nhân viên CSKH theo bộ phận | Q2 (phân công, mở lại) |
| D2 | 3.0 | phiếu yêu cầu, số phiếu đang mở | |
| 3.0 | D2 | người được giao, trạng thái mới | Q1, Q2 |
| D3 | 3.0 | nhật ký xử lý | |
| 3.0 | D3 | dòng nhật ký | Q1 |
| D5 | 3.0 | tên khách | `ICustomerDirectory` |
| D7 | 3.0 | số phòng của phiếu | `IStayLookup` |
| D8 | 3.0 | phòng khách đang ở | `IStayLookup`, tab Khách hàng của `frm104` |
| D9 | 3.0 | điểm đã tích của khách | `ITicketObserver`, L2, Q9 (xét hạng sau khi cộng điểm) |
| 3.0 | D9 | dòng +điểm thiện chí | `ITicketObserver`, L2, Q12 |
| 3.0 | D5 | hạng mới | `ITicketObserver`, L2, Q9 |
| 3.0 | D6 | tương tác | `ITicketObserver`, L2 |
| **4.0** | | | |
| Khách hàng | 4.0 | điểm từng tiêu chí, góp ý (BM3) | Q5 |
| 4.0 | Lễ tân | phiếu khảo sát chờ | mọi vai trò ghi được; vẽ tới Lễ tân vì lễ tân hỏi khách lúc trả phòng |
| Quản lý | 4.0 | kỳ báo cáo CSKH | |
| 4.0 | Quản lý | báo cáo R1, R2, biểu đồ, file Excel | |
| D4 | 4.0 | phiếu chờ, tiêu chí đang dùng | |
| 4.0 | D4 | điểm từng tiêu chí, phiếu Đã khảo sát | Q5 |
| D8 | 4.0 | lưu trú của phiếu (khách, phòng, ngày) | `IStayLookup`, hàm theo lô chốt ở M6; xem ghi chú dưới bảng |
| D7 | 4.0 | số phòng của lưu trú | `IStayLookup` |
| D1 | 4.0 | nhân viên CSKH; tên người ghi khảo sát | R1; chi tiết `frm105` |
| D2 | 4.0 | phiếu yêu cầu | R1, R2 |
| D5 | 4.0 | tên khách, hạng theo lô | `ICustomerDirectory`, R2 |
| **5.0** | | | |
| Khách hàng | 5.0 | thông tin cá nhân (BM4) | Q7 |
| Lễ tân | 5.0 | nội dung tương tác với khách | F5.2.5 |
| Quản lý | 5.0 | yêu cầu xóa khách | Q13 |
| 5.0 | Lễ tân | hồ sơ khách 360 | |
| D5 | 5.0 | hồ sơ khách | |
| 5.0 | D5 | hồ sơ mới / đã sửa / đã xóa | |
| 5.0 | D6 | tương tác nhân viên ghi tay | F5.2.5 |
| D1 | 5.0 | tên nhân viên ghi tương tác | `IEmployeeDirectory` |
| D7 | 5.0 | số phòng, loại phòng của lưu trú | hồ sơ 360 |
| D6, D8, D9 | 5.0 | tương tác; lưu trú; giao dịch điểm | hồ sơ 360 |
| D2 | 5.0 | khách có phiếu yêu cầu không; danh sách phiếu của khách | `ITicketQuery`: L5, Q13; `GetCustomerTickets` cho hồ sơ 360 |
| D11 | 5.0 | khách đã nằm trong chương trình chăm sóc | Q13 |
| **6.0** | | | |
| Admin | 6.0 | loại phòng, phòng, dịch vụ khách sạn | F6.1, F6.3 (frm202, frm208) |
| Khách hàng | 6.0 | yêu cầu đặt, nhận, trả, hủy phòng (BM5); yêu cầu dùng dịch vụ | Q8, Q14. Admin, Quản lý hoặc Lễ tân ghi mã đặt phòng, dịch vụ và số lượng tại frm203. |
| 6.0 | Khách hàng | xác nhận đặt, nhận, trả phòng | |
| 6.0 | Lễ tân | danh sách đặt phòng, phòng trống, dịch vụ đã dùng | |
| D7 | 6.0 | loại phòng, phòng, giá/đêm; dịch vụ, đơn giá | |
| 6.0 | D7 | loại phòng, phòng, dịch vụ mới / đã sửa, trạng thái cung cấp | |
| D8 | 6.0 | đặt phòng, lượt dùng dịch vụ và đơn giá đã chốt | Q14 |
| 6.0 | D8 | đặt phòng mới, trạng thái mới; lượt dùng dịch vụ (số lượng, đơn giá, thời điểm, người ghi) | Q8, Q14 |
| D5 | 6.0 | khách, hạng | |
| D9 | 6.0 | điểm đã tích của khách | Q9 (xét hạng sau khi cộng điểm) |
| 6.0 | D9 | dòng +điểm lưu trú | Q9 |
| 6.0 | D5 | hạng mới | Q9 |
| 6.0 | D6 | tương tác | |
| 6.0 | D4 | phiếu khảo sát chờ | `ISurveyScheduler`, L3, Q5 |
| **7.0** | | | khớp mục 5.4 của TV2 |
| Admin | 7.0 | thông tin quà | |
| Khách hàng | 7.0 | yêu cầu xem điểm, đổi quà, hủy đổi | |
| 7.0 | Khách hàng | sổ điểm, phiếu đổi quà, thông báo từ chối | BM6 |
| D5 | 7.0 | hạng khách | Q10 |
| D9 | 7.0 | các giao dịch điểm | |
| 7.0 | D9 | dòng −điểm đổi quà / +điểm hoàn | |
| D10 | 7.0 | quà, số lượng còn | |
| 7.0 | D10 | quà mới / đã sửa; lượt đổi, số lượng | |
| **8.0** | | | |
| Quản lý | 8.0 | chương trình chăm sóc (phân khúc, ưu đãi, ngày); kỳ báo cáo | Q11 |
| 8.0 | Quản lý | báo cáo R3, R4, R5, dashboard 360, file Excel | |
| 8.0 | Nhân viên CSKH | danh sách khách cần chăm sóc (BM7) | |
| 8.0 | Khách hàng | ưu đãi | |
| Khách hàng | 8.0 | phản hồi ưu đãi | |
| D5 | 8.0 | khách, hạng, đồng ý ưu đãi, ngày sinh | phân khúc |
| D8 | 8.0 | lưu trú (lần ở cuối, chi tiêu) | phân khúc, R5 |
| D9 | 8.0 | điểm đã tích | R3 |
| D10 | 8.0 | điểm của các lượt đổi chưa hủy | R3 |
| D1 | 8.0 | tên người ghi phản hồi | `IEmployeeDirectory` |
| D2 | 8.0 | khiếu nại chưa đóng; số phiếu theo khách | `ITicketQuery` (L4); `ICustomerCareStats` (L6) |
| D4 | 8.0 | điểm hài lòng theo lưu trú | `ICustomerCareStats`, L6 |
| D11 | 8.0 | chương trình, danh sách khách, phản hồi | |
| 8.0 | D11 | chương trình mới, danh sách khách, phản hồi | Q11 |

Luồng D8 → 4.0: trang `frm105_nv_survey` cần biết phiếu chờ thuộc khách nào, phòng nào, ngày nào, mà `surveys` chỉ có `BookingId` và TV1 không đọc bảng `bookings` của TV2. Thông tin này lấy qua `IStayLookup` (TV1 khai báo, TV2 cài) bằng một hàm theo lô cho cả trang, như UC05 đã ghi (`03-use-case.md` mục 5.2); chữ ký chốt ở M6.

### 3.3 Kiểm tra
- **Mỗi tiến trình có vào và ra:** cả 8 tiến trình có ít nhất một luồng vào từ tác nhân hoặc kho và một luồng ra (bảng 3.2).
- **Mỗi kho có vào và ra:** xem hai cột cuối của bảng ở mục 1.5.
- **Cân bằng với DFD ngữ cảnh:** gộp các luồng cùng tác nhân ở bảng 3.2 thì ra đúng bảng ở mục 2.

  | Tác nhân | Luồng vào ở mức 0 tới | Luồng ra ở mức 0 từ |
  |---|---|---|
  | Khách hàng | 2.0, 4.0, 5.0, 6.0, 7.0, 8.0 | 2.0, 3.0, 6.0, 7.0, 8.0 |
  | Admin | 1.0, 6.0, 7.0 | 1.0 |
  | Quản lý | 1.0, 3.0, 4.0, 5.0, 8.0 | 1.0, 3.0, 4.0, 8.0 |
  | Lễ tân | 1.0, 5.0 | 4.0, 5.0, 6.0 |
  | Nhân viên CSKH | 1.0, 3.0 | 3.0, 8.0 |

- **Khớp DFD mức 1 F7 của TV2 (mục 5.4):** bốn luồng của 7.0 mà TV2 liệt kê đều có ở mức 0: Admin → 7.0 (thông tin quà), Khách hàng → 7.0 (yêu cầu đổi quà), 7.0 → Khách hàng (phiếu đổi quà, sổ điểm), 7.0 với D5 (chỉ đọc), D9, D10 (đọc và ghi). Hai luồng 3.0 ↔ D9, 3.0 → D5 và 6.0 ↔ D9, 6.0 → D5 mà TV2 vẽ thêm ở mức 1 F7 cũng có ở mức 0, thuộc tiến trình 3.0 và 6.0 (D9 hai chiều vì xét hạng theo điểm đã tích, Q9).
- **Khớp DFD mức 1 F3:** mục 4.4.

## 4. DFD mức 1 — F3 Điều phối & xử lý [TV1]
Sơ đồ: `diagrams/dfd-level1-f3.puml` (tách tiến trình 3.0 của DFD mức 0 thành hai tiến trình, đúng hai chức năng cấp 3 F3.1, F3.2 của nhánh "Điều phối và xử lý phiếu yêu cầu" trên cây BFD; tên tiến trình lấy đúng tên chức năng).

### 4.1 Thành phần
| Loại | Tên | Ghi chú |
|---|---|---|
| Tác nhân ngoài | Quản lý | tra cứu; phân công, đóng, mở lại phiếu |
| Tác nhân ngoài | Nhân viên CSKH | bắt đầu xử lý, ghi chú giải quyết; nhận phiếu được giao |
| Tác nhân ngoài | Khách hàng | nhận kết quả giải quyết |
| Tiến trình | 3.1 Tra cứu và phân công phiếu yêu cầu | chức năng F3.1, `frm103_nv_ticket_search`, UC03; Q2, Q3 (lọc phiếu trễ SLA), Q6 |
| Tiến trình | 3.2 Xử lý phiếu yêu cầu và ghi nhật ký | chức năng F3.2, `frm104_nv_ticket_process`, UC04; Q1, Q2 (mở lại), Q6; L2 (Q12 của TV2) |
| Kho | D1 Nhân viên & phòng ban | `departments`, `employees` |
| Kho | D2 Phiếu yêu cầu | `tickets` |
| Kho | D3 Nhật ký xử lý | `ticket_logs` |
| Kho của TV2 | D5 Khách hàng, D6 Tương tác, D7 Phòng & dịch vụ, D8 Lưu trú, D9 Sổ điểm | chỉ tới được qua `ICustomerDirectory` (đọc tên khách), `IStayLookup` (đọc số phòng, phòng đang ở) và `ITicketObserver` (khi đóng phiếu: đọc điểm đã tích, ghi điểm, hạng, tương tác) |

### 4.2 Luồng dữ liệu
| Từ | Đến | Luồng | Nội dung |
|---|---|---|---|
| Quản lý | 3.1 | điều kiện tra cứu | trạng thái, ưu tiên, loại, nhân viên, khoảng ngày, từ khóa, chỉ phiếu trễ SLA |
| Quản lý | 3.1 | quyết định phân công | tự động, hoặc chọn một nhân viên CSKH |
| 3.1 | Quản lý | danh sách phiếu yêu cầu | có cột hạn SLA và nhãn trễ SLA; phân trang, sắp xếp ở server |
| 3.1 | Nhân viên CSKH | phiếu được giao | tra cứu lọc theo nhân viên đang đăng nhập |
| D1 | 3.1 | nhân viên CSKH theo bộ phận | ứng viên phân công (Q2) |
| D2 | 3.1 | phiếu yêu cầu; số phiếu đang mở của từng người | một truy vấn `GROUP BY` |
| D5 | 3.1 | tên khách | `ICustomerDirectory` |
| D7 | 3.1 | số phòng của phiếu | `IStayLookup`, một lần cho cả trang |
| 3.1 | D2 | người được giao | `AssignedAgentId` |
| 3.1 | D3 | dòng nhật ký Phân công | |
| Nhân viên CSKH | 3.2 | bắt đầu xử lý, ghi chú giải quyết | chỉ phiếu của mình (Q6) |
| Quản lý | 3.2 | quyết định đóng; quyết định mở lại (lý do, người được giao) | Q1, Q2 |
| 3.2 | Quản lý | nhật ký xử lý | trang chi tiết: số bước, thời gian xử lý |
| 3.2 | Khách hàng | kết quả giải quyết | ghi chú giải quyết |
| D1 | 3.2 | nhân viên CSKH | danh sách cho ô "Giao cho" khi mở lại |
| D2 | 3.2 | phiếu yêu cầu; số phiếu đang mở của người sẽ được giao | Q2 khi mở lại |
| 3.2 | D2 | trạng thái mới, ghi chú, thời điểm giải quyết / đóng; người được giao khi mở lại | Q1, Q2 |
| D3 | 3.2 | nhật ký xử lý | |
| 3.2 | D3 | dòng nhật ký Bắt đầu, Giải quyết, Đóng, Mở lại | Q1 |
| D5 | 3.2 | tên khách | `ICustomerDirectory` |
| D7 | 3.2 | số phòng của phiếu | `IStayLookup` |
| D8 | 3.2 | phòng khách đang ở | `IStayLookup`, tab Khách hàng |
| D9 | 3.2 | điểm đã tích của khách | khi đóng phiếu; `GoodwillPointsObserver` (TV2) đọc để xét hạng, L2, Q9 |
| 3.2 | D9 | dòng +điểm thiện chí | khi đóng phiếu; `ITicketObserver` → `GoodwillPointsObserver` (TV2), L2, Q12 |
| 3.2 | D5 | hạng mới | cùng observer, Q9 |
| 3.2 | D6 | tương tác | `ITicketObserver` → `InteractionLogger` (TV2), L2 |

Hai tiến trình không trao đổi trực tiếp; 3.1 ghi người được giao vào D2, 3.2 đọc lại từ D2.

### 4.3 Phân rã và đối chiếu với code
Mỗi bước trùng một chức năng cấp 4 của `02-bfd.md` (bước 3.1.1 ↔ F3.1.1, …, 3.2.5 ↔ F3.2.5).

| Bước | Việc | Đọc | Ghi | Code (service → Domain) |
|---|---|---|---|---|
| 3.1.1 | Tìm và lọc phiếu yêu cầu | D1, D2, D5, D7 | – | `TicketService.Search` + truy vấn JOIN trong repository ở `DAL/Repositories` (P3) |
| 3.1.2 | Phân công thủ công | D1, D2 | D2, D3 | `TicketService.AssignManually` → `SupportTicket.AssignTo` → `Agent.EnsureCanTake` |
| 3.1.3 | Phân công tự động | D1, D2 | D2, D3 | `TicketService.AutoAssign` → `Department.PickAssignee` → `SupportTicket.AssignTo` → `Agent.EnsureCanTake` |
| 3.2.1 | Bắt đầu xử lý | D2 | D2, D3 | `TicketService.Start` → `actor.EnsureCanWorkOn` → `SupportTicket.Start` → `OpenState.Start` |
| 3.2.2 | Giải quyết phiếu | D2 | D2, D3 | `TicketService.Resolve` → `SupportTicket.Resolve` → `InProgressState.Resolve` |
| 3.2.3 | Đóng phiếu (L2) | D2, D5, D9 | D2, D3, D5, D6, D9 | `TicketService.Close` → `SupportTicket.Close` → `ResolvedState.Close` → `SupportTicket.MoveTo` → từng `ITicketObserver` |
| 3.2.4 | Mở lại phiếu | D1, D2 | D2, D3 | `TicketService.Reopen` → `SupportTicket.Reopen` → `ResolvedState.Reopen` → `Agent.EnsureCanTake` (Q2) |
| 3.2.5 | Xem nhật ký xử lý | D1, D2, D3, D5, D7, D8 | – | `TicketService.GetDetail` (Master-Detail: phiếu → nhật ký) |

Mỗi bước có ghi (3.1.2 → 3.2.4) chạy trong một `IUnitOfWork.Execute`; quyền kiểm trước đó, riêng 3.2.1 và 3.2.2 kiểm ngay sau khi nạp phiếu (Q6). Thứ tự bên trong: nạp phiếu → hàm Domain → lưu phiếu → ghi nhật ký → commit. Ở bước 3.2.3, hai observer của TV2 ghi D5, D6, D9 trong cùng giao dịch đó; observer lỗi thì rollback cả việc đóng phiếu (luồng L2; sơ đồ tuần tự ở `08-hanh-vi.md` mục 1).

### 4.4 Kiểm tra cân bằng với mức 0
Mọi luồng vào/ra tiến trình 3.0 ở mức 0 đều có ở mức 1:

| Luồng ở mức 0 | Ở mức 1 |
|---|---|
| Quản lý → 3.0: điều kiện tra cứu; quyết định phân công, đóng, mở lại | tra cứu, phân công vào 3.1; đóng, mở lại vào 3.2 |
| 3.0 → Quản lý: danh sách phiếu yêu cầu (trễ SLA), nhật ký xử lý | danh sách ra từ 3.1; nhật ký ra từ 3.2 |
| Nhân viên CSKH → 3.0: bắt đầu xử lý, ghi chú giải quyết | vào 3.2 |
| 3.0 → Nhân viên CSKH: phiếu được giao | ra từ 3.1 |
| 3.0 → Khách hàng: kết quả giải quyết | ra từ 3.2 |
| D1 → 3.0 | vào 3.1 (phân công) và 3.2 (mở lại) |
| D2 ↔ 3.0 | 3.1 đọc, ghi người được giao; 3.2 đọc, ghi trạng thái |
| D3 ↔ 3.0 | 3.1 ghi; 3.2 đọc và ghi |
| D5 → 3.0: tên khách | vào 3.1 và 3.2 |
| D7 → 3.0: số phòng (`IStayLookup`) | vào 3.1 và 3.2 |
| D8 → 3.0: phòng khách đang ở (`IStayLookup`) | vào 3.2 |
| D9 → 3.0: điểm đã tích (`ITicketObserver`, L2) | vào 3.2 |
| 3.0 → D9, D5, D6 (`ITicketObserver`, L2) | ra từ 3.2 |

Không có luồng mới nào ở mức 1 mà mức 0 không có.

## 5. DFD mức 1 — F7 Khách hàng thân thiết [TV2]
Sơ đồ: `diagrams/dfd-level1-f7.puml` (tách tiến trình 7.0 của DFD mức 0).

Cách vẽ Gane–Sarson trong PlantUML: tác nhân ngoài là hộp nền xám viền đậm; tiến trình là hộp bo góc, số hiệu ở trên, tên ở dưới vạch ngang; tiến trình của nhánh khác (3.0, 6.0) viền nét đứt; kho là hộp "Dn │ tên". PlantUML không vẽ được cạnh phải để hở của kho Gane–Sarson; nếu TV1 làm bộ ký hiệu chung ở mục 1 thì sơ đồ này đổi theo.

### 5.1 Thành phần

| Loại | Tên | Ghi chú |
|---|---|---|
| Tác nhân ngoài | Khách hàng | yêu cầu xem điểm, đổi quà, hủy đổi; nhận phiếu đổi quà (giao tiếp qua lễ tân) |
| Tác nhân ngoài | Admin | cung cấp thông tin quà |
| Tiến trình nhánh khác | 3.0 Điều phối & xử lý (TV1), 6.0 Lưu trú (TV2) | đọc và ghi kho D9, ghi D5; vẽ để thấy nguồn của điểm |
| Tiến trình | 7.1 Danh mục quà tặng | chức năng F7.1, frm204 |
| Tiến trình | 7.2 Sổ điểm & đổi quà | chức năng F7.2, frm205 |
| Kho | D5 Khách hàng | bảng `customers` (hạng) |
| Kho | D9 Sổ điểm | bảng `point_transactions` |
| Kho | D10 Quà tặng & lượt đổi | bảng `rewards`, `reward_redemptions` |

### 5.2 Luồng dữ liệu

| Từ | Đến | Luồng | Nội dung |
|---|---|---|---|
| Admin | 7.1 | thông tin quà | tên, điểm quy đổi, hạng tối thiểu, số lượng, còn áp dụng |
| 7.1 | D10 | quà mới / quà đã sửa | |
| D10 | 7.1 | quà hiện có | để sửa |
| Khách hàng | 7.2 | yêu cầu xem điểm, đổi quà, hủy đổi | mã khách, mã quà hoặc mã lượt đổi |
| D5 | 7.2 | hạng khách | so với hạng tối thiểu (Q10) |
| D9 | 7.2 | các giao dịch điểm | tính số dư = tổng mọi dòng |
| D10 | 7.2 | điểm quy đổi, hạng tối thiểu, số lượng còn | kiểm tra Q10 |
| 7.2 | D10 | lượt đổi (điểm chốt) / trạng thái hủy; số lượng −1 / +1 | điểm quy đổi chốt lúc đổi |
| 7.2 | D9 | dòng −điểm đổi quà / +điểm hoàn | sổ điểm chỉ ghi thêm |
| 7.2 | Khách hàng | sổ điểm, số dư, phiếu đổi quà, thông báo từ chối | BM6 |
| D9 | 3.0, 6.0 | điểm đã tích (tổng dòng Lưu trú và Thiện chí) | để xét hạng sau khi cộng điểm (Q9) |
| 6.0 | D9, D5 | dòng +điểm lưu trú, hạng mới | Q9, luồng L3 |
| 3.0 | D9, D5 | dòng +điểm thiện chí, hạng mới | Q12, luồng L2 (qua `ITicketObserver`) |

### 5.3 Phân rã tiến trình 7.2 (đối chiếu với code)

| Bước | Việc | Đọc | Ghi | Code |
|---|---|---|---|---|
| 7.2.1 | Tra cứu sổ điểm và số dư | D5, D9 | – | `LoyaltyService.GetLedger` (P3) |
| 7.2.2 | Kiểm tra điều kiện đổi quà | D5, D9, D10 | – | `Reward.EnsureCanRedeem` |
| 7.2.3 | Ghi nhận đổi quà | – | D10, D9 | `Reward.Redeem`, `PointTransaction.ForRedemption` |
| 7.2.4 | Hủy lượt đổi, hoàn điểm | D10 | D10, D9 | `Reward.CancelRedemption`, `PointTransaction.ForRefund` |

Các bước 7.2.2 và 7.2.3 chạy trong cùng một giao dịch CSDL, nên không có hai lượt đổi cùng lấy món quà cuối.

### 5.4 Kiểm tra cân bằng với mức 0
Mọi luồng vào/ra tiến trình 7.0 ở mức 0 phải xuất hiện ở mức 1:

| Luồng ở mức 0 | Ở mức 1 |
|---|---|
| Admin → 7.0: thông tin quà | vào 7.1 |
| Khách hàng → 7.0: yêu cầu đổi quà | vào 7.2 |
| 7.0 → Khách hàng: phiếu đổi quà, sổ điểm | ra từ 7.2 |
| 7.0 ↔ D5, D9, D10 | 7.1 dùng D10; 7.2 dùng D5, D9, D10 |

Luồng 3.0, 6.0 đọc D9 và ghi D9, D5 thuộc tiến trình 3.0, 6.0 ở mức 0, không phải luồng của 7.0; mức 1 vẽ lại chỉ để thấy nguồn điểm. TV1 đối chiếu bảng này khi vẽ mức 0.

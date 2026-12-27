# 03. Use Case

Module M3 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.2). Sơ đồ: `diagrams/use-case.puml` (TV1, khai báo 4 tác nhân) `!include` `use-case-tv1.iuml` và `use-case-tv2.iuml`.

## 1. Tác nhân [Chung – TV1]
Người dùng hệ thống là nhân viên khách sạn; mỗi tài khoản có đúng một trong 4 vai trò (`docs/PLAN.md` mục 4.1). Khách hàng không đăng nhập: khách là tác nhân ngoài của DFD (`05-dfd.md`), không phải tác nhân Use Case.

| Tác nhân | Alias trên sơ đồ | Trong khách sạn | Lớp trong code | Use Case chính |
|---|---|---|---|---|
| Quản trị hệ thống (Admin) | `ADM` | quản trị hệ thống | `Administrator` | mọi Use Case; riêng Admin: quản lý phòng ban, nhân viên, tài khoản (UC01), danh mục phòng (UC08), danh mục quà (UC09) |
| Quản lý | `QL` | trưởng bộ phận | `Manager` | phân công (UC03), đóng/mở lại phiếu yêu cầu (UC04), báo cáo (UC06, UC11), tạo chương trình chăm sóc (UC10), hồ sơ khách (UC07), lưu trú (UC08), đổi quà (UC09) |
| Lễ tân | `LT` | nhân viên quầy | `Receptionist` (TV2 viết) | hồ sơ khách (UC07), đặt/nhận/trả phòng (UC08), đổi quà (UC09), lập phiếu yêu cầu (UC02), ghi khảo sát (UC05) |
| Nhân viên CSKH | `CSKH` | nhân viên chăm sóc khách, kỹ thuật, buồng phòng | `Agent` | bắt đầu, giải quyết phiếu yêu cầu được giao (UC04), ghi khảo sát (UC05), ghi phản hồi chương trình chăm sóc (UC10) |
| Nhân viên (trừu tượng) | `NV` | không phải vai trò thứ 5, không có tài khoản loại này | `Employee` (abstract) | những Use Case mọi vai trò đều dùng: UC01 (đăng nhập, đổi mật khẩu), UC02, UC03 (xem), UC05 |

**Tổng quát hóa tác nhân** (khai báo ở `diagrams/use-case.puml`):
- `Quản lý`, `Lễ tân`, `Nhân viên CSKH` kế thừa tác nhân trừu tượng `Nhân viên`. Một đường nối tới `Nhân viên` nghĩa là mọi vai trò dùng được Use Case đó, nên sơ đồ không phải vẽ 3–4 đường giống nhau.
- `Admin` kế thừa cả `Quản lý`, `Lễ tân`, `Nhân viên CSKH`: Admin làm được mọi việc của ba vai trò đó (PLAN 4.1: "toàn quyền"), nên sơ đồ chỉ nối riêng Admin với Use Case mà chỉ Admin làm.
- Khác với lớp trong code: ở code `Administrator` là lớp anh em của `Manager`, `Receptionist`, `Agent` (cùng kế thừa `Employee`), mỗi lớp override hàm quyền `CanAssign()`, `CanClose()`… (đa hình, không `is`/`as`). Tổng quát hóa tác nhân chỉ nói "Admin làm được những gì các vai trò kia làm", không phải cây kế thừa lớp.
- Quy tắc nghiệp vụ vẫn áp cho Admin (tải tối đa, trạng thái phiếu); Admin chỉ vượt được quy tắc quyền, kể cả "chỉ người được giao mới xử lý phiếu" (Q6), và mọi thao tác vẫn ghi người làm vào nhật ký.

Phân hệ kia không phải tác nhân: hai phân hệ gọi nhau bên trong hệ thống qua interface, nên các lời gọi này ghi thành luồng liên phân hệ L1–L6 (mục 4), không vẽ thành tác nhân.

## 2. Sơ đồ Use Case tổng (ảnh) [Chung – TV1]

![Sơ đồ Use Case tổng](diagrams/use-case.png)

Nguồn: `diagrams/use-case.puml` (TV1: khai báo tác nhân và tổng quát hóa) `!include` `use-case-tv1.iuml` (TV1: UC01–UC06) và `use-case-tv2.iuml` (TV2: UC07–UC11). Xuất ảnh: `java -jar tools/plantuml.jar -tpng docs/analysis/diagrams/use-case.puml` (PlantUML 1.2026.10).

Cách đọc sơ đồ:
- Hai khung chữ nhật là hai phân hệ: "Chăm sóc & hỗ trợ khách hàng (TV1)" chứa UC01–UC06, "Quan hệ khách hàng & khách hàng thân thiết (TV2)" chứa UC07–UC11. Tác nhân đứng ngoài, dùng chung cho cả hai khung.
- Use Case mở rộng `<<extend>>` của TV1: "Quản lý phòng ban, nhân viên, tài khoản" mở rộng UC01 (chỉ Admin sửa, Quản lý xem); "Phân công phiếu yêu cầu" mở rộng UC03 (Quản lý; mọi vai trò chỉ tra cứu).
- Nhãn trên đường nối ghi phần việc khi một Use Case chia quyền theo thao tác: UC04 "bắt đầu, giải quyết" cho CSKH (phiếu được giao), "đóng, mở lại" cho Quản lý.
- Dòng chữ nhỏ thứ hai trong UC02, UC04, UC05 chỉ chỗ Use Case đi sang phân hệ kia (L1, L2, L3).

| Chỉ số (PLAN 5.10) | Định mức nhóm 2 người | Sơ đồ |
|---|---|---|
| Số Use Case | ≥ 8, ≥ 4 mỗi người | 11 (TV1 6, TV2 5) |
| Use Case phức hợp | ≥ 4 | 5: UC04, UC05 (TV1); UC08, UC09, UC10 (TV2) |
| Use Case liên phân hệ | ≥ 2 | 8 Use Case có cột "Liên PH" ở PLAN 4.3: UC02, UC04, UC05, UC06 (TV1); UC07, UC08, UC10, UC11 (TV2) |
| Tác nhân (vai trò) | ≥ 3 | 4 vai trò + 1 tác nhân trừu tượng |

## 3. Danh sách Use Case

### 3.1 UC01–UC06 [TV1]
Phần TV1 của sơ đồ: `diagrams/use-case-tv1.iuml`. Tên Use Case, tác nhân, trang theo `docs/PLAN.md` mục 4.3 và 5.1; Admin làm được mọi Use Case (tổng quát hóa tác nhân, mục 1) nên chỉ ghi khi Use Case dành riêng cho Admin.

| UC | Tên | Tác nhân | Nút BFD | Trang | Service | Phức hợp | Liên phân hệ |
|---|---|---|---|---|---|---|---|
| UC01 | Đăng nhập, đổi mật khẩu, quản lý tài khoản | đăng nhập, đổi mật khẩu: mọi vai trò; phòng ban, nhân viên, tài khoản (mở rộng): Admin sửa, Quản lý xem | F1.1, F1.2 | `frm000_login`, `frm101_dm_staff` | `AuthService`, `EmployeeService` | | |
| UC02 | Lập phiếu yêu cầu | mọi vai trò | F2.1 | `frm102_nv_ticket_create` | `TicketService` | | L1: hỏi `ICustomerDirectory` (hệ số SLA, số bậc nâng ưu tiên theo hạng khách) và `IStayLookup` (phiếu sửa chữa: khách có đang ở phòng đó không) |
| UC03 | Tra cứu & phân công phiếu yêu cầu | tra cứu: mọi vai trò; phân công (mở rộng): Quản lý | F3.1 | `frm103_nv_ticket_search` | `TicketService` | | |
| UC04 | Xử lý phiếu yêu cầu (bắt đầu, giải quyết, đóng, mở lại) | bắt đầu, giải quyết: CSKH được giao; đóng, mở lại: Quản lý | F3.2 | `frm104_nv_ticket_process` | `TicketService` | ✓ (phiếu + nhật ký + điểm thiện chí + tương tác) | L2: đóng phiếu phát sự kiện qua `ITicketObserver`, TV2 cộng điểm và ghi tương tác trong cùng một giao dịch |
| UC05 | Ghi khảo sát hài lòng | mọi vai trò | F4.1 | `frm105_nv_survey` | `SurveyService` | ✓ (phiếu + điểm từng tiêu chí) | phiếu Chờ do L3 tạo (`ISurveyScheduler`, TV1 cài); thông tin lần ở hỏi TV2 qua `IStayLookup` |
| UC06 | Báo cáo CSKH | Quản lý | F4.2 | `frm106_bc_customer_care` | `CustomerCareReportService` | | R2 lấy hạng khách theo lô qua `ICustomerDirectory` |

Đặc tả đầy đủ của hai Use Case phức hợp UC04, UC05 ở mục 5.1, 5.2. Bốn Use Case còn lại chỉ ghi một đối tượng mỗi lần hoặc chỉ đọc, mô tả ở bảng chức năng `01-khao-sat.md` mục 5.1 và `02-bfd.md` mục 2.1.

### 3.2 UC07–UC11 [TV2]
Phần TV2 của sơ đồ: `diagrams/use-case-tv2.iuml`. Sơ đồ dùng alias tác nhân `ADM`, `QL`, `LT`, `CSKH` do `use-case.puml` khai báo; Admin tổng quát hóa ba vai trò còn lại nên làm được mọi Use Case và không ghi lại ở từng dòng.

| UC | Tên | Tác nhân | Trang | Phức hợp | Liên phân hệ |
|---|---|---|---|---|---|
| UC07 | Quản lý hồ sơ khách 360 | Lễ tân, Quản lý; CSKH chỉ xem | `frm201_dm_customer` | | L5: hỏi `ITicketQuery` trước khi xóa |
| UC08 | Đặt phòng & lưu trú (mở rộng: danh mục phòng, dịch vụ khách sạn; bao gồm: trả phòng) | Lễ tân, Quản lý | `frm202_dm_room`, `frm203_nv_stay`, `frm208_dm_service` | ✓ | L3: trả phòng gọi `ISurveyScheduler` |
| UC09 | Đổi quà (mở rộng: danh mục quà) | Lễ tân, Quản lý | `frm204_dm_reward`, `frm205_nv_loyalty` | ✓ | |
| UC10 | Chương trình chăm sóc (mở rộng: ghi phản hồi) | tạo: Quản lý; ghi phản hồi: Lễ tân, CSKH, Quản lý | `frm206_nv_campaign` | ✓ | L4: hỏi `ITicketQuery` khiếu nại chưa đóng |
| UC11 | Báo cáo khách hàng & dashboard 360 | Quản lý | `frm207_bc_customer_360` | | L6: hỏi `ICustomerCareStats` |

## 4. Luồng liên phân hệ L1–L6 [Chung – TV1]
Hai phân hệ chỉ gọi nhau qua interface trong `Domain/Interfaces`, tiêm qua constructor (`docs/PLAN.md` mục 4.5); service của phân hệ này không gọi service hay đọc bảng của phân hệ kia. Bảng dưới theo `docs/PLAN.md` mục 4.4, thêm cột UC. Chữ ký hàm của interface chốt ở M6 (`07-thiet-ke-lop.md` mục 6.1, biên bản 6.3; PR #15).

| Luồng | Chiều | Diễn biến | Interface (khai báo → cài) | UC | Ai viết | Test |
|---|---|---|---|---|---|---|
| L1 Tạo phiếu yêu cầu | TV1 hỏi TV2 | `TicketService` lấy hệ số SLA và số bậc nâng ưu tiên theo hạng khách để nâng mức ưu tiên và tính hạn SLA (Q3); phiếu sửa chữa hỏi khách có đang ở đúng phòng ghi trên phiếu không (Q4) | `ICustomerDirectory`, `IStayLookup` (TV1 → TV2) | UC02 | TV1 gọi, TV2 cài 2 interface | unit TV1 (`FakeCustomerDirectory`, `FakeStayLookup`) |
| L2 Đóng phiếu yêu cầu | TV1 → TV2, **một giao dịch** | phiếu → Đã đóng → phát sự kiện tới từng `ITicketObserver` → `GoodwillPointsObserver` (TV2) cộng điểm thiện chí vào sổ điểm (Q12), `InteractionLogger` (TV2) ghi tương tác → lưu phiếu, ghi `ticket_logs` → commit. Lỗi ở bước TV2 → rollback cả việc đóng phiếu | `ITicketObserver` (TV1 → TV2) | UC04 | TV1: đóng + phát sự kiện; TV2: 2 observer | integration TV1: luồng đầy đủ + rollback |
| L3 Trả phòng | TV2 → TV1, **một giao dịch** | booking → Đã trả phòng → cộng điểm lưu trú, nâng hạng → ghi tương tác → `ISurveyScheduler` (TV1) tạo phiếu khảo sát Chờ → commit. Lỗi ở bước TV1 → rollback cả việc trả phòng | `ISurveyScheduler` (TV2 → TV1) | UC08 (tạo phiếu); UC05 (dùng phiếu) | TV2: trả phòng; TV1: `SurveyScheduler` | integration TV2: luồng đầy đủ + rollback |
| L4 Chọn khách cho chương trình chăm sóc | TV2 hỏi TV1 | phân khúc (Strategy) → bỏ khách không đồng ý nhận ưu đãi → bỏ khách đang có khiếu nại chưa đóng | `ITicketQuery` (TV2 → TV1) | UC10 | TV2 gọi, TV1 cài | unit TV2 (`FakeTicketQuery`) |
| L5 Xóa khách | TV2 hỏi TV1 | chặn nếu khách có phiếu yêu cầu, có lưu trú, có tương tác hoặc đã nằm trong chương trình chăm sóc (Q13) | `ITicketQuery` (TV2 → TV1) | UC07 | TV2 gọi, TV1 cài | unit TV2 (`FakeTicketQuery`) |
| L6 Dashboard 360 | TV2 hỏi TV1 | số phiếu yêu cầu, số khiếu nại, điểm hài lòng trung bình theo khách (lấy theo lô) | `ICustomerCareStats` (TV2 → TV1) | UC11 | TV2 gọi, TV1 cài | integration TV2 (báo cáo R5) |

- **Một giao dịch (L2, L3):** bên bắt đầu gọi `IUnitOfWork.Execute(...)`; mọi repository và lời gọi interface bên trong (kể cả observer hoặc scheduler của phân hệ kia) dùng chung một connection, một transaction. Lời gọi lồng nhau tham gia transaction ngoài, không mở transaction mới. Bất kỳ bước nào ném ngoại lệ thì rollback toàn bộ, ngoại lệ được ném lại cho `ErrorHandler` hiện thông báo tiếng Việt.
- **Đọc theo lô:** L4, L6 và R2 hỏi một lần cho cả danh sách (không hỏi từng khách) để không thành N+1.
- **Ngoài 6 luồng có mã:** UC06 (R2) lấy hạng khách theo lô qua `ICustomerDirectory`; UC05 lấy thông tin lần ở (khách, phòng, ngày trả phòng) của các phiếu Chờ qua `IStayLookup`; UC07 (hồ sơ 360) lấy danh sách phiếu yêu cầu của khách qua `ITicketQuery.GetCustomerTickets`. Ba lời gọi này chỉ đọc, không đặt mã L riêng (PLAN 4.4 chỉ có L1–L6).
- Sơ đồ tuần tự của L2 và L3 ở `08-hanh-vi.md` (M7).

## 5. Đặc tả Use Case phức hợp

### 5.1 UC04 Xử lý ticket [TV1]

| Mục | Nội dung |
|---|---|
| Mã, tên | UC04 – Xử lý phiếu yêu cầu (bắt đầu, giải quyết, đóng, mở lại) |
| Tác nhân | Nhân viên CSKH được giao phiếu (bắt đầu, giải quyết); Quản lý (đóng, mở lại); Admin làm được cả bốn thao tác, kể cả trên phiếu giao cho người khác. Mọi vai trò xem được phiếu và nhật ký |
| Mô tả ngắn | Đưa một phiếu yêu cầu đi hết vòng đời Mới → Đang xử lý → Đã giải quyết → Đã đóng, cho mở lại phiếu đã giải quyết trong thời hạn, ghi nhật ký mọi lần đổi trạng thái. Khi đóng phiếu, khách được cộng điểm thiện chí và hồ sơ khách có thêm một tương tác, cùng một giao dịch với việc đóng |
| Tiền điều kiện | Người dùng đã đăng nhập; phiếu đã được lập (UC02). Bắt đầu: phiếu đã được phân công (UC03). Đóng, mở lại: phiếu đang "Đã giải quyết" |
| Hậu điều kiện | Bắt đầu: phiếu "Đang xử lý". Giải quyết: phiếu "Đã giải quyết", có ghi chú giải quyết và thời điểm giải quyết. Đóng: phiếu "Đã đóng" (không đổi được nữa), có thời điểm đóng; sổ điểm của khách có thêm một dòng Thiện chí (khiếu nại 50, loại khác 10), hạng khách đã xét lại, hồ sơ khách có thêm một tương tác. Mở lại: phiếu về "Đang xử lý", giữ ghi chú và thời điểm giải quyết cũ. Mỗi thao tác thành công ghi đúng một dòng `ticket_logs` (người làm, thao tác, trạng thái cũ → mới, ghi chú, thời điểm) |
| Quy tắc | Q1 (vòng đời, ghi chú bắt buộc khi giải quyết, mở lại trong `ReopenDays` = 7 ngày, Đã đóng bất biến, ghi nhật ký), Q2 (mở lại: người được giao không vượt `MaxActiveTickets` = 5 phiếu đang mở), Q6 (quyền theo thao tác; chỉ người được giao hoặc Admin được bắt đầu, giải quyết), Q12 (điểm thiện chí khi đóng, TV2 cài) |
| Bảng dữ liệu | đọc `tickets`, `ticket_logs`, `employees` (người được giao, đếm phiếu đang mở); ghi `tickets` (`State`, `ResolvedAt`, `ResolutionNote`, `ClosedAt`, `AssignedAgentId` khi mở lại giao người khác), `ticket_logs`; qua TV2 khi đóng (L2): `point_transactions`, `customers.Tier`, `interactions` |
| Trang | `frm104_nv_ticket_process` (Master-Detail: phiếu → nhật ký xử lý; trang chi tiết `?id=`) |
| Biểu mẫu | BM2 Phiếu theo dõi xử lý |
| Liên phân hệ | L2: đóng phiếu phát sự kiện tới `ITicketObserver` (TV1 khai báo; TV2 cài `GoodwillPointsObserver`, `InteractionLogger`), chạy trong giao dịch `IUnitOfWork.Execute` của `TicketService.Close` |
| Service | `TicketService` (`GetDetail`, `Start`, `Resolve`, `Close`, `Reopen`; `07-thiet-ke-lop.md` mục 3.2) |

Trang chỉ hiện nút hợp lệ với vai trò và trạng thái hiện tại (nút bị khoá có một dòng nêu lý do). Đây là lớp chặn thứ hai; service vẫn kiểm quyền và lớp trạng thái vẫn kiểm thao tác, vì người dùng có thể gửi request mà không bấm nút.

Cả bốn thao tác đều chạy trong một giao dịch `IUnitOfWork.Execute`: nạp lại phiếu từ CSDL và gắn các `ITicketObserver`, gọi hàm của `SupportTicket` (trạng thái hiện tại của mẫu State quyết định thao tác có hợp lệ không; khi đổi trạng thái, phiếu phát sự kiện tới từng observer ngay trong lời gọi này), lưu phiếu, ghi một dòng nhật ký, commit. Observer chạy trước khi phiếu được lưu, nhưng cùng một giao dịch nên lỗi ở bất kỳ bước nào cũng rollback hết (`07-thiet-ke-lop.md` mục 7.3). Sự kiện được phát ở mọi lần đổi trạng thái (kèm trạng thái cũ và mới); theo Q12, hai observer của TV2 chỉ ghi dữ liệu khi trạng thái mới là Đã đóng.

**Xem phiếu (mọi vai trò)**
1. Người dùng mở phiếu từ trang Tra cứu & phân công (`frm103`) hoặc từ "Việc cần làm" ở trang chủ.
2. Hệ thống hiện đầu phiếu (số phiếu, loại, khách, phòng, tiêu đề, nội dung, mức ưu tiên, người được giao, trạng thái, hạn SLA, nhãn trễ SLA nếu có) và bảng nhật ký (thời điểm, người làm, thao tác, từ → đến, ghi chú). Khối tổng tính khi tải trang: số bước xử lý, thời gian xử lý (giờ, từ lúc lập tới lần giải quyết gần nhất).

**Luồng chính A – Bắt đầu xử lý (CSKH được giao)**
1. Nhân viên CSKH mở phiếu "Mới" được giao cho mình, bấm "Bắt đầu xử lý".
2. Hệ thống kiểm tra người thao tác là người được giao hoặc Admin (Q6).
3. Phiếu chuyển "Mới" → "Đang xử lý" (Q1: phải có người được giao); ghi nhật ký; commit.
4. Toast "Đã bắt đầu xử lý phiếu yêu cầu 12."

**Luồng chính B – Giải quyết (CSKH được giao)**
1. Nhân viên CSKH mở phiếu "Đang xử lý" của mình, bấm "Đã giải quyết"; modal hiện ô ghi chú giải quyết (bắt buộc).
2. Nhân viên nhập việc đã làm, bấm "Thực hiện".
3. Hệ thống kiểm tra quyền như A2; phiếu chuyển "Đang xử lý" → "Đã giải quyết" (Q1: phải có ghi chú), lưu ghi chú và thời điểm giải quyết; ghi nhật ký kèm ghi chú; commit.
4. Toast "Đã giải quyết phiếu yêu cầu 12; chờ Quản lý đóng."

**Luồng chính C – Đóng phiếu (Quản lý; luồng L2, một giao dịch)**
1. Quản lý mở phiếu "Đã giải quyết", đọc ghi chú giải quyết, bấm "Đóng phiếu". Modal hỏi "Đóng phiếu yêu cầu 12?" và ghi số điểm thiện chí khách sẽ được cộng (khiếu nại 50, loại khác 10).
2. Quản lý bấm "Thực hiện". Hệ thống kiểm tra quyền đóng (Q6), mở một giao dịch và lần lượt:
   1. nạp lại phiếu, gắn các `ITicketObserver` đã đăng ký ở `Program.cs`;
   2. chuyển "Đã giải quyết" → "Đã đóng", ghi thời điểm đóng (Q1); ngay khi đổi trạng thái, phiếu phát sự kiện tới từng observer:
      - `GoodwillPointsObserver` (TV2) ghi một dòng sổ điểm lý do Thiện chí gắn với phiếu, số điểm theo loại phiếu (Q12), xét lại hạng khách;
      - `InteractionLogger` (TV2) ghi một tương tác của khách gắn với phiếu;
   3. lưu phiếu, ghi một dòng nhật ký "Đóng";
   4. commit.
3. Toast "Đã đóng phiếu yêu cầu 12; khách được cộng 50 điểm thiện chí."

**Luồng chính D – Mở lại (Quản lý)**
1. Khách phản ánh việc chưa xong. Quản lý mở phiếu "Đã giải quyết", bấm "Mở lại". Modal có ô lý do (không bắt buộc) và ô "Giao cho", mặc định là người đang được giao.
2. Quản lý bấm "Thực hiện". Hệ thống kiểm tra quyền mở lại (Q6) và trong một giao dịch:
   1. kiểm tra thời điểm hiện tại ≤ thời điểm giải quyết + `ReopenDays` ngày (Q1);
   2. đếm phiếu "Mới" và "Đang xử lý" của người sẽ được giao, kiểm tra còn dưới `MaxActiveTickets` (Q2);
   3. phiếu chuyển "Đã giải quyết" → "Đang xử lý", giữ (hoặc đổi) người được giao; ghi nhật ký kèm lý do; commit.
3. Toast "Đã mở lại phiếu yêu cầu 12."

**Luồng phụ**
- A1a. Phiếu "Mới" chưa được phân công: nút "Bắt đầu xử lý" bị khoá, dòng lý do "Phiếu chưa được phân công; Quản lý phân công ở trang Tra cứu & phân công." (UC03).
- A1b. Admin bắt đầu hoặc giải quyết phiếu giao cho người khác (giám sát can thiệp): được phép; người được giao giữ nguyên, nhật ký ghi Admin là người làm.
- D1a. Người đang được giao đã giữ đủ `MaxActiveTickets` phiếu đang mở: Quản lý chọn người khác ở ô "Giao cho" rồi bấm lại "Thực hiện"; hệ thống kiểm tra Q2 với người mới.
- D1b. Quá hạn mở lại hoặc phiếu đã đóng: khách phản ánh lại thì lập phiếu mới (UC02), ghi số phiếu cũ trong nội dung.
- X. Hai người cùng thao tác trên một phiếu (ví dụ hai Quản lý cùng bấm "Đóng phiếu"): người sau bị chặn vì service nạp lại phiếu trong giao dịch và trạng thái đã đổi (E5, E7).

**Luồng ngoại lệ** (mọi ngoại lệ ném ra trong giao dịch làm rollback toàn bộ; phiếu, nhật ký, sổ điểm, tương tác giữ nguyên như trước khi bấm. `ErrorHandler` hiện thông báo tiếng Việt bằng toast lỗi; thông báo dưới đây lấy đúng bản chuẩn ở `04-quy-tac.md` mục 1.2, 2, 3; sửa thì sửa ở đó trước)

| Mã | Tình huống | Ngoại lệ | Thông báo |
|---|---|---|---|
| E1 | CSKH bắt đầu hoặc giải quyết phiếu không giao cho mình (gửi request thẳng, Q6) | `AuthorizationException` | "Chỉ nhân viên được giao mới bắt đầu, giải quyết được phiếu yêu cầu này." |
| E2 | Lễ tân hoặc CSKH đóng, mở lại phiếu (Q6) | `AuthorizationException` | "Bạn không có quyền đóng phiếu yêu cầu." / "Bạn không có quyền mở lại phiếu yêu cầu." |
| E3 | Bắt đầu phiếu chưa được phân công (A1a, Q1) | `BusinessRuleException` | "Phiếu yêu cầu 12 chưa được phân công, không thể bắt đầu xử lý." |
| E4 | Giải quyết khi ghi chú trống (B2, Q1) | `ValidationException` | "Cần nhập ghi chú cách giải quyết." (hiện cạnh ô ghi chú trong modal) |
| E5 | Thao tác sai trạng thái: bắt đầu phiếu không ở "Mới", giải quyết phiếu không "Đang xử lý", đóng hoặc mở lại phiếu không "Đã giải quyết" (Q1) | `BusinessRuleException` | "Phiếu yêu cầu 12 đang ở trạng thái Đang xử lý, không thể đóng." |
| E6 | Mở lại quá `ReopenDays` ngày (D2.1, Q1) | `BusinessRuleException` | "Phiếu yêu cầu 12 chỉ mở lại được trong 7 ngày sau khi giải quyết (đến 17/11/2026 10:00)." |
| E7 | Mọi thao tác trên phiếu "Đã đóng" (Q1) | `BusinessRuleException` | cùng mẫu với E5, ví dụ "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể mở lại." (`ClosedState` không override thao tác nào, nên dùng câu mặc định của `TicketState`) |
| E8 | Mở lại và giao cho người đã giữ đủ tải (D2.2, Q2) | `BusinessRuleException` | "Nhân viên Trần Văn Bình đang giữ 5 phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa 5 phiếu." Quản lý chọn người khác ở ô "Giao cho" (D1a). |
| E9 | Phiếu không tồn tại (sửa `?id=` trên đường dẫn) | `BusinessRuleException` | "Không tìm thấy phiếu yêu cầu 99." |
| E10 | Bước C2.2 của phân hệ TV2 lỗi (observer ném ngoại lệ) hoặc lỗi CSDL ở bất kỳ bước nào | ngoại lệ của bước lỗi (do TV2 ném, hoặc `DataAccessException`) được ném lại sau khi **rollback toàn bộ** | thông báo của ngoại lệ gốc; với `DataAccessException`: "Không ghi được dữ liệu. Vui lòng thử lại; nếu lỗi lặp lại, báo quản trị hệ thống." Phiếu vẫn "Đã giải quyết", không có dòng nhật ký "Đóng", không có điểm thiện chí, không có tương tác; lỗi không lường trước ghi `logs/error.log` |

Ghi chú cho M4, M6: v1 ném `BusinessRuleException` khi người không được giao xử lý phiếu (`SupportTicket.EnsureAssignedTo`). v2 xếp trường hợp này vào Q6 (quyền), nên đổi thành `AuthorizationException` (E1); Admin được miễn kiểm tra này.

### 5.2 UC05 Ghi khảo sát hài lòng [TV1]

| Mục | Nội dung |
|---|---|
| Mã, tên | UC05 – Ghi khảo sát hài lòng |
| Tác nhân | mọi vai trò (thường là Lễ tân hoặc Nhân viên CSKH nhận phiếu giấy từ khách) |
| Mô tả ngắn | Ghi vào hệ thống phiếu khảo sát giấy (BM3) khách đã chấm sau một lần ở: chấm 1–5 cho từng tiêu chí đang dùng và ý kiến khác. Hệ thống đã tạo sẵn phiếu "Chờ" khi khách trả phòng, nên mỗi lần ở có đúng một phiếu và không ghi khảo sát cho lần ở không có thật |
| Tiền điều kiện | Người dùng đã đăng nhập; lần ở đã trả phòng nên có phiếu khảo sát "Chờ" (tạo ở L3); danh mục tiêu chí có ít nhất một tiêu chí đang dùng (seed có 5: sạch sẽ, thái độ, tiện nghi, ăn uống, giá trị; `docs/PLAN.md` mục 5.2) |
| Hậu điều kiện | Phiếu chuyển "Đã khảo sát", ghi thời điểm hoàn thành, người ghi, ý kiến khác; mỗi tiêu chí đang dùng có đúng một dòng điểm 1–5. Phiếu đã khảo sát không sửa được. Điểm trung bình của phiếu dùng cho dashboard 360 của TV2 (L6, `ICustomerCareStats`) |
| Quy tắc | Q5 (chỉ ghi cho phiếu đang Chờ; mỗi lần ở một phiếu; chấm đủ mọi tiêu chí đang dùng; điểm 1–5), Q6 (mọi vai trò được ghi khảo sát) |
| Bảng dữ liệu | đọc `surveys`, `survey_criteria`; ghi `surveys` (`Status`, `CompletedAt`, `RecordedById`, `Comment`), `survey_answers`; qua TV2 (chỉ đọc): khách, phòng, ngày trả phòng của lần ở, lấy theo lô qua `IStayLookup` |
| Trang | `frm105_nv_survey` (Master-Detail: danh sách phiếu Chờ → điểm từng tiêu chí, điểm trung bình tính ngay; trang chi tiết `?id=`) |
| Biểu mẫu | BM3 Phiếu khảo sát hài lòng |
| Liên phân hệ | Phiếu "Chờ" do L3 tạo: `StayService.CheckOut` (TV2) gọi `ISurveyScheduler.ScheduleFor(bookingId, checkedOutAt)` (TV2 khai báo, TV1 cài `SurveyScheduler`) trong giao dịch trả phòng. Danh sách phiếu Chờ hỏi thông tin lần ở qua `IStayLookup` (TV1 khai báo, TV2 cài; hàm theo lô `GetStays`, `07-thiet-ke-lop.md` mục 6.1.3). Kết quả được đọc lại ở L6 |
| Service | `SurveyService` (`GetPending`, `GetDetail`, `Complete`; `07-thiet-ke-lop.md` mục 3.2) |

**Luồng chính**
1. Nhân viên mở trang "Phiếu khảo sát". Hệ thống hiện danh sách phiếu "Chờ": số phiếu, khách, phòng, ngày trả phòng, số ngày đã chờ; lọc theo tên khách và khoảng ngày trả phòng. Thông tin khách và phòng lấy một lần cho cả trang qua `IStayLookup`, không hỏi từng dòng.
2. Nhân viên chọn phiếu ứng với phiếu giấy của khách. Trang chi tiết hiện đầu phiếu (khách, phòng, ngày nhận, ngày trả) và mỗi tiêu chí đang dùng một dòng với 5 mức điểm 1–5, cùng ô ý kiến khác.
3. Nhân viên chọn điểm cho từng tiêu chí; điểm trung bình hiện ngay trên trang (tính ở trình duyệt, chưa lưu).
4. Nhân viên bấm "Lưu khảo sát" (mọi vai trò được ghi, Q6). Trong một giao dịch, hệ thống:
   1. nạp lại phiếu và danh sách tiêu chí đang dùng;
   2. `SatisfactionSurvey` kiểm tra phiếu còn "Chờ", có đúng một điểm cho mỗi tiêu chí đang dùng, không có tiêu chí lạ, mỗi điểm trong 1–5 (Q5);
   3. phiếu chuyển "Đã khảo sát", ghi thời điểm hoàn thành và người ghi; lưu phiếu và các dòng điểm;
   4. commit.
5. Toast "Đã ghi phiếu khảo sát 7, điểm trung bình 4,2." Phiếu rời khỏi danh sách Chờ.

**Luồng phụ**
- 1a. Không có phiếu Chờ: bảng rỗng hiện câu "Chưa có phiếu khảo sát chờ. Phiếu được tạo tự động khi khách trả phòng."
- 1b. Xem lại phiếu đã khảo sát: lọc trạng thái "Đã khảo sát"; trang chi tiết chỉ đọc (điểm từng tiêu chí, điểm trung bình, người ghi, thời điểm).
- 2a. Khách không trả phiếu giấy hoặc bỏ trống tiêu chí: không lưu được một phần (Q5 đòi đủ tiêu chí); phiếu giữ "Chờ", cột "số ngày đã chờ" giúp lọc phiếu cần nhắc khách.
- 4a. Hai người cùng ghi một phiếu: người sau bị chặn vì phiếu đã nạp lại không còn "Chờ" (E1); khóa chính (`SurveyId`, `CriterionId`) của `survey_answers` là lớp chặn thứ hai ở CSDL.
- L3 (phía tạo phiếu, TV1 cài): nếu lần ở đã có phiếu (gọi `ScheduleFor` hai lần), `SurveyScheduler` ném `BusinessRuleException` "Đặt phòng 15 đã có phiếu khảo sát." và việc trả phòng của TV2 rollback; cột `surveys.BookingId` UNIQUE là lớp chặn thứ hai.

**Luồng ngoại lệ** (mọi ngoại lệ làm rollback; phiếu giữ "Chờ", không có dòng điểm nào được ghi. Không có ngoại lệ quyền vì mọi vai trò được ghi khảo sát; chưa đăng nhập thì trang chuyển về `frm000_login`)

| Mã | Tình huống | Ngoại lệ | Thông báo |
|---|---|---|---|
| E1 | Phiếu không còn "Chờ" (đã có người ghi, hoặc gửi lại form của phiếu đã khảo sát) (Q5) | `BusinessRuleException` | "Phiếu khảo sát 7 đã được ghi ngày 20/11/2026, không ghi lại được." |
| E2 | Chưa chấm đủ tiêu chí đang dùng (Q5) | `ValidationException` | "Chưa chấm điểm tiêu chí: Ăn uống, Giá trị so với giá tiền." |
| E3 | Điểm ngoài 1–5, ví dụ 0 hoặc 6 khi gửi request thẳng (Q5) | `ValidationException` | "Điểm tiêu chí "Sạch sẽ" phải từ 1 đến 5." |
| E4 | Tiêu chí không có, đã ngừng dùng, hoặc chấm hai lần một tiêu chí (Q5) | `ValidationException` | "Tiêu chí 9 không còn dùng trong phiếu khảo sát." / "Tiêu chí "Sạch sẽ" được chấm hai lần." |
| E5 | Phiếu không tồn tại (sửa `?id=` trên đường dẫn) | `BusinessRuleException` | "Không tìm thấy phiếu khảo sát 99." |
| E6 | Lỗi CSDL khi lưu | `DataAccessException` (DAL bọc lỗi SQLite), ném lại sau rollback | "Không ghi được dữ liệu. Vui lòng thử lại; nếu lỗi lặp lại, báo quản trị hệ thống." (ghi `logs/error.log`) |

Lỗi E2–E4 cũng được kiểm ở trang (báo lỗi cạnh ô, con trỏ nhảy tới tiêu chí chưa chấm đầu tiên) trước khi gửi; kiểm ở `SatisfactionSurvey` là lớp quyết định.

### 5.3 UC08 Đặt phòng & lưu trú [TV2]

| Mục | Nội dung |
|---|---|
| Mã, tên | UC08 – Đặt phòng & lưu trú |
| Tác nhân | Lễ tân; Quản lý, Admin cũng làm được. Admin quản lý danh mục phòng (UC08a) và dịch vụ (UC08c). Cả ba vai trò được ghi nhận dịch vụ đã dùng (UC08d, Q14) khi khách đang ở |
| Mô tả ngắn | Giữ phòng cho khách theo khoảng ngày với giá chốt; ghi nhận khách nhận phòng, sử dụng dịch vụ và trả phòng; khi trả phòng thì tích điểm cho khách và chuyển lần ở sang khảo sát hài lòng |
| Tiền điều kiện | Người dùng đã đăng nhập với vai trò Lễ tân, Quản lý hoặc Admin; khách đã có hồ sơ (UC07) |
| Hậu điều kiện | Đặt phòng: có booking "Đã đặt" với giá/đêm đã chốt. Nhận phòng: booking "Đang ở". Trả phòng: booking "Đã trả phòng", sổ điểm có thêm một dòng Lưu trú, hạng khách đã xét lại, có một tương tác và một phiếu khảo sát "Chờ". Hủy: booking "Đã hủy" |
| Quy tắc | Q6 (quyền), Q8 (ngày, trùng lịch, giá chốt, trạng thái), Q9 (tích điểm, nâng hạng), Q14 (ghi nhận dịch vụ khách sạn) |
| Bảng dữ liệu | đọc `customers`, `rooms`, `room_types`, `hotel_services`; ghi `bookings`, `point_transactions`, `customers.Tier`, `interactions`, `service_usages`; qua TV1: `surveys` |
| Trang | `frm203_nv_stay` (mở rộng: `frm202_dm_room`, `frm208_dm_service`) |
| Biểu mẫu | BM5 Phiếu đặt phòng / nhận–trả phòng |
| Liên phân hệ | L3: `ISurveyScheduler.ScheduleFor` (TV1 cài), chạy trong giao dịch của `StayService.CheckOut` |
| Ngoại lệ C-09 | Kiểm tra hạn mức điểm khi đặt và kiểm lại khi nhận (Q9). Nếu vượt, báo lý do, không tạo đơn mới hoặc giữ đơn hiện có ở trạng thái Đã đặt để lễ tân có thể hủy. |
| Service | `StayService`; `HotelServiceService` (dịch vụ khách sạn) |

**Luồng chính A – Đặt phòng**
1. Lễ tân chọn khách (tìm theo tên hoặc SĐT), chọn ngày nhận, ngày trả.
2. Hệ thống kiểm tra ngày trả > ngày nhận (Q8), rồi hiện các phòng còn trống trong khoảng đó, kèm loại phòng và giá/đêm hiện tại.
3. Lễ tân chọn phòng và bấm Đặt phòng.
4. Hệ thống kiểm tra quyền (Q6), kiểm tra lại phòng còn trống (Q8; người khác có thể vừa đặt), tạo booking "Đã đặt", chốt `RatePerNight` bằng giá/đêm hiện tại của loại phòng, ghi người lập và thời điểm.
5. Hệ thống hiện booking mới trên bảng: số đêm, giá/đêm, thành tiền.

**Luồng chính B – Nhận phòng**
1. Lễ tân lọc booking theo ngày hoặc khách, chọn booking "Đã đặt", bấm Nhận phòng.
2. Hệ thống kiểm tra hôm nay nằm trong [ngày nhận, ngày trả) và phòng không còn khách Đang ở (Q8), chuyển booking sang "Đang ở", ghi giờ nhận phòng thực tế.

**Luồng chính C – Trả phòng (luồng L3, một giao dịch CSDL)**
1. Lễ tân chọn booking "Đang ở", bấm Trả phòng.
2. Hệ thống mở một giao dịch và lần lượt:
   1. chuyển booking sang "Đã trả phòng", ghi giờ trả phòng thực tế;
   2. tính điểm = thành tiền / 10.000đ × hệ số tích điểm của hạng khách đang có **trước khi** trả phòng, làm tròn xuống (Q9; `MembershipTier.PointsFor`); hạng mới (nếu lên hạng ở bước 3) áp dụng từ lần ở sau (quyết định ở `docs/PROGRESS.md` mục 8);
   3. cộng điểm đã tích và xét lại hạng (`Customer.EarnPoints`); có thể lên nhiều bậc, không bao giờ hạ (Q9);
   4. lưu booking; nếu có điểm thì ghi một dòng sổ điểm lý do Lưu trú gắn với booking (`PointTransaction.ForStay`) và lưu khách;
   5. ghi một tương tác "Trả phòng, cộng N điểm";
   6. gọi `ISurveyScheduler` (phân hệ TV1) để tạo phiếu khảo sát "Chờ" cho booking này;
   7. commit.
3. Hệ thống báo số điểm vừa cộng; nếu khách lên hạng thì báo hạng mới.

**Luồng phụ**
- A2a. Không còn phòng trống trong khoảng ngày: hệ thống báo, lễ tân đổi ngày hoặc phòng.
- D. Hủy: lễ tân chọn booking "Đã đặt", bấm Hủy; hệ thống chuyển sang "Đã hủy". Booking đã hủy không chặn phòng và không tính vào báo cáo.
- F. Ghi nhận dịch vụ khách sạn (mở rộng, F6.3, Q14): tại `frm203_nv_stay`, Admin, Quản lý hoặc Lễ tân chọn booking "Đang ở", bấm Ghi nhận dịch vụ, chọn dịch vụ còn cung cấp và nhập số lượng; hệ thống kiểm tra quyền và Q14, chép giá hiện tại của dịch vụ vào lượt dùng, rồi hiện lượt dùng cùng tổng tiền dịch vụ của lần ở. Ở `frm208_dm_service`, mọi vai trò được xem danh mục. Chỉ Admin được thêm, sửa hoặc ngừng cung cấp dịch vụ. Tiền dịch vụ không gộp vào hóa đơn trả phòng (L3 không đổi).
- E. Danh mục phòng (mở rộng, frm202, Admin): thêm/sửa loại phòng (tên, giá/đêm > 0, sức chứa > 0) và phòng (số phòng, tầng > 0, loại). Đổi giá/đêm của loại phòng không làm đổi giá của các booking đã đặt.

**Luồng ngoại lệ** (loại ngoại lệ → thông báo tiếng Việt; dữ liệu giữ nguyên)

| Mã | Tình huống | Ngoại lệ | Thông báo (ví dụ) |
|---|---|---|---|
| E1 | CSKH gọi thao tác lưu trú (nút đã ẩn nhưng service vẫn kiểm tra, Q6) | `AuthorizationException` | "Bạn không có quyền thao tác đặt phòng, nhận phòng, trả phòng." |
| E2 | Ngày trả ≤ ngày nhận (bước A2) | `ValidationException` | "Ngày trả phòng phải sau ngày nhận phòng." |
| E3 | Phòng vừa bị người khác đặt chồng khoảng ngày (bước A4) | `BusinessRuleException` | "Phòng 305 đã có đặt phòng từ 10/12/2026 đến 12/12/2026." |
| E4 | Nhận phòng trước ngày nhận hoặc từ ngày trả trở đi (bước B2) | `BusinessRuleException` | "Đặt phòng 15 chỉ nhận phòng được từ 10/12/2026 đến trước 12/12/2026." |
| E4a | Phòng còn khách Đang ở khi nhận phòng (bước B2) | `BusinessRuleException` | "Phòng 305 còn khách đang ở (đặt phòng 14). Trả phòng cho khách này trước." |
| E5 | Nhận, trả hoặc hủy sai trạng thái | `BusinessRuleException` | "Đặt phòng 15 đang ở trạng thái Đã hủy, không thể nhận phòng." |
| E6 | Một bước trong C2 lỗi, kể cả bước C2.6 của phân hệ TV1 | ngoại lệ của bước lỗi (do TV1 ném, hoặc `DataAccessException`) được ném lại sau khi **rollback toàn bộ** | thông báo của ngoại lệ gốc qua `ErrorHandler`; booking vẫn "Đang ở", không có dòng sổ điểm, hạng và tương tác không đổi; lễ tân thử lại sau |

### 5.4 UC09 Đổi quà [TV2]

| Mục | Nội dung |
|---|---|
| Mã, tên | UC09 – Đổi quà |
| Tác nhân | Lễ tân; Quản lý, Admin cũng làm được. Danh mục quà (mở rộng): Admin |
| Mô tả ngắn | Cho khách dùng điểm đã tích để đổi lấy quà, đúng hạng và còn hàng; hủy được lượt đổi nhầm |
| Tiền điều kiện | Đăng nhập với vai trò Lễ tân, Quản lý hoặc Admin; khách có hồ sơ |
| Hậu điều kiện | Có một lượt đổi "Đã đổi" với điểm quy đổi đã chốt; sổ điểm có một dòng âm bằng đúng số điểm đó; kho quà giảm 1; hạng khách không đổi |
| Quy tắc | Q6, Q10 |
| Bảng dữ liệu | đọc `customers`, `point_transactions`, `rewards`; ghi `reward_redemptions`, `point_transactions`, `rewards.Quantity` |
| Trang | `frm205_nv_loyalty` (mở rộng: `frm204_dm_reward`) |
| Biểu mẫu | BM6 Phiếu đổi quà |
| Liên phân hệ | không |
| Service | `LoyaltyService` |

Số dư điểm = tổng mọi dòng sổ điểm của khách. Điểm đã tích (dùng xét hạng) = tổng các dòng Lưu trú và Thiện chí. Vì vậy đổi quà làm giảm số dư nhưng không làm giảm điểm đã tích, nên không làm tụt hạng.

**Luồng chính**
1. Lễ tân chọn khách. Hệ thống hiện hạng, số dư và sổ điểm (từng dòng: ngày, lý do, +/− điểm), tính số dư ngay trên trang.
2. Hệ thống hiện danh sách quà đang áp dụng: điểm quy đổi, hạng tối thiểu, số lượng còn; đánh dấu quà khách chưa đổi được (thiếu điểm hoặc chưa đủ hạng).
3. Lễ tân chọn quà, bấm Đổi quà; hệ thống hiện số dư sau khi đổi để xác nhận.
4. Hệ thống mở một giao dịch: kiểm tra quyền (Q6); đọc lại số dư, hạng và số lượng quà; kiểm tra quà còn áp dụng, còn hàng, hạng khách ≥ hạng tối thiểu, số dư ≥ điểm quy đổi (Q10, `Reward.Redeem`); tạo lượt đổi, chốt `PointsSpent`; giảm số lượng quà; ghi dòng sổ điểm âm (`PointTransaction.ForRedemption`); commit.
5. Hệ thống cập nhật số dư và bảng lượt đổi.

**Luồng phụ**
- A. Hủy lượt đổi: lễ tân chọn lượt đổi "Đã đổi", bấm Hủy. Trong một giao dịch: lượt đổi chuyển "Đã hủy", quà trả về kho (`Reward.CancelRedemption`), ghi một dòng sổ điểm dương bằng đúng điểm đã đổi (`PointTransaction.ForRefund`). Dòng âm cũ được giữ lại: sổ điểm chỉ ghi thêm, không sửa hay xóa.
- B. Danh mục quà (mở rộng, frm204, Admin): thêm/sửa quà (tên, điểm quy đổi > 0, hạng tối thiểu, số lượng ≥ 0, còn áp dụng). Đổi điểm quy đổi không làm đổi các lượt đổi cũ.

**Luồng ngoại lệ** (không có gì được ghi, kho quà giữ nguyên; thông báo của `ValidationException`, `BusinessRuleException` lấy đúng từ code PR #2, thông báo của `AuthorizationException` là ví dụ, TV1 chốt khi viết `Employee`)

| Mã | Tình huống | Ngoại lệ | Thông báo |
|---|---|---|---|
| E1 | Quà đã ngừng áp dụng | `BusinessRuleException` | "Quà "Bữa tối cho hai người" đã ngừng áp dụng." |
| E2 | Quà đã hết, kể cả khi hai lễ tân cùng đổi món cuối (bước 4 đọc lại số lượng trong giao dịch; CSDL có thêm `CHECK (Quantity >= 0)`) | `BusinessRuleException` | "Quà "Bữa tối cho hai người" đã hết." |
| E3 | Chưa đủ hạng | `BusinessRuleException` | "Quà "Bữa tối cho hai người" dành cho hạng Gold trở lên; khách đang ở hạng Silver." |
| E4 | Thiếu điểm | `BusinessRuleException` | "Quà "Bữa tối cho hai người" cần 500 điểm; khách chỉ còn 499 điểm." |
| E5 | Hủy một lượt đã hủy | `BusinessRuleException` | "Lượt đổi quà 8 đã bị hủy trước đó." |
| E6 | CSKH đổi quà (Q6) | `AuthorizationException` | "Bạn không có quyền đổi quà." |
| E7 | Danh mục quà nhập sai (luồng B) | `ValidationException` | "Điểm quy đổi phải lớn hơn 0." / "Số lượng quà không được âm." |

### 5.5 UC10 Chương trình chăm sóc [TV2]

| Mục | Nội dung |
|---|---|
| Mã, tên | UC10 – Chương trình chăm sóc |
| Tác nhân | Quản lý (tạo chương trình); Lễ tân, CSKH, Quản lý (ghi phản hồi); Admin làm được cả hai |
| Mô tả ngắn | Gửi một ưu đãi tới đúng nhóm khách (phân khúc chọn lúc chạy), không làm phiền khách không đồng ý hoặc đang khiếu nại, và đo được phản hồi |
| Tiền điều kiện | Đăng nhập; tạo chương trình cần vai trò Quản lý hoặc Admin |
| Hậu điều kiện | Có một chương trình và danh sách khách nhận (ít nhất một khách), mỗi khách một dòng, đã ghi kênh và ngày gửi |
| Quy tắc | Q6, Q11 |
| Bảng dữ liệu | đọc `customers`, `bookings`; qua TV1: phiếu khiếu nại chưa đóng; ghi `campaigns`, `campaign_targets` |
| Trang | `frm206_nv_campaign` (Master: chương trình; Detail: khách nhận) |
| Biểu mẫu | BM7 Danh sách chăm sóc theo chương trình |
| Liên phân hệ | L4: `ITicketQuery.GetCustomersWithOpenComplaints` (TV1 cài), hỏi một lần cho cả danh sách |
| Service | `CampaignService` (Context của Strategy `ISegmentStrategy`) |

**Luồng chính A – Tạo chương trình**
1. Quản lý nhập tên, nội dung ưu đãi, ngày bắt đầu, ngày kết thúc, chọn kênh gửi và phân khúc trong danh sách (VIP, Lâu chưa quay lại, Sinh nhật trong tháng). Danh sách phân khúc lấy từ các Strategy đã đăng ký.
2. Quản lý bấm Xem trước. Hệ thống:
   1. đọc dữ liệu tất cả khách trong một truy vấn (hạng, ngày sinh, các ngày trả phòng) thành `SegmentCandidate`;
   2. giữ khách mà Strategy đã chọn trả lời "thuộc phân khúc" theo ngày bắt đầu chương trình;
   3. bỏ khách không đồng ý nhận ưu đãi;
   4. hỏi phân hệ TV1 qua `ITicketQuery` một lần cho cả danh sách: bỏ khách đang có khiếu nại chưa đóng (luồng L4).
3. Hệ thống hiện danh sách và số khách bị loại ở từng bước (không đồng ý, đang khiếu nại).
4. Quản lý bấm Lưu. Trong một giao dịch: kiểm tra quyền (Q6), tạo chương trình, thêm từng khách vào danh sách (`Campaign.AddTarget`: kiểm tra lại đồng ý, khiếu nại, không trùng khách), kiểm tra danh sách không rỗng (`Campaign.EnsureHasTargets`), commit.

**Luồng chính B – Ghi phản hồi (mở rộng)**
1. Nhân viên mở chương trình, chọn một khách trong danh sách, chọn phản hồi: Quan tâm, Đã đặt phòng, Từ chối.
2. Hệ thống kiểm tra chương trình chưa kết thúc (Q11; ghi được tới hết ngày kết thúc), ghi phản hồi, thời điểm và người ghi. Ghi lại lần sau thì thay phản hồi cũ (ví dụ Quan tâm → Đã đặt phòng).
3. Hệ thống cập nhật ngay số phản hồi và tỷ lệ phản hồi ở cuối danh sách.

**Luồng phụ**
- A3a. Danh sách rỗng: hệ thống báo không có khách phù hợp và không cho lưu (Q11: chương trình phải có ít nhất một khách; quyết định ở `docs/PROGRESS.md` mục 8); quản lý đổi phân khúc hoặc ngày.
- A3b. Quản lý đổi phân khúc rồi Xem trước lại: danh sách được tính lại từ đầu.
- A4a. Giữa lúc xem trước và lúc lưu, có khách vừa mở khiếu nại hoặc vừa rút đồng ý nhận ưu đãi: bước A4 kiểm tra lại, loại khách đó, vẫn lưu các khách còn lại và báo rõ khách nào bị loại, vì sao. Nếu loại xong danh sách rỗng thì áp dụng A3a.

**Luồng ngoại lệ** (thông báo của `ValidationException`, `BusinessRuleException` lấy đúng từ code PR #2; thông báo của `AuthorizationException` là ví dụ, TV1 chốt khi viết `Employee`)

| Mã | Tình huống | Ngoại lệ | Thông báo |
|---|---|---|---|
| E1 | Lễ tân hoặc CSKH tạo chương trình (Q6) | `AuthorizationException` | "Bạn không có quyền tạo chương trình chăm sóc." |
| E2 | Thiếu tên, ưu đãi hoặc phân khúc | `ValidationException` | "Tên chương trình không được để trống." / "Nội dung ưu đãi không được để trống." / "Phải chọn phân khúc khách hàng." |
| E3 | Ngày kết thúc trước ngày bắt đầu | `ValidationException` | "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu." |
| E4 | Danh sách rỗng khi lưu (A3a) | `BusinessRuleException` | "Chương trình "Tri ân cuối năm" chưa có khách nào phù hợp; hãy đổi phân khúc hoặc khoảng ngày." |
| E5 | Ghi phản hồi sau ngày kết thúc | `BusinessRuleException` | "Chương trình "Tri ân cuối năm" đã kết thúc ngày 31/12/2026." |
| E6 | Ghi phản hồi cho khách không có trong danh sách | `BusinessRuleException` | "Khách 12 không có trong danh sách của chương trình này." |

Các thông báo ở E2, E4–E6 chép nguyên từ `Campaign` (đổi sang chữ "chương trình" ngày 05/12).

Trong A4a, `CampaignService` không để `Campaign.AddTarget` ném lỗi cho khách bị loại mà hỏi `Campaign.IsEligible` trước, gom các khách bị loại vào kết quả trả về để trang báo lại.

## 6. Kịch bản demo và rà soát chức năng phân hệ TV2 [TV2]
Theo góp ý của thầy: có kịch bản demo nêu người dùng mong muốn gì, đi qua quy trình theo từng bước, và chỉ ra quy trình còn thiếu chức năng gì. Kịch bản được dựng với sự hỗ trợ của AI (Claude) từ prompt ở `02-bfd.md` mục 2.5; TV2 đối chiếu từng bước với BFD và quyết định.

### 6.1 Người dùng mong muốn gì
| Vai trò | Mong muốn | Chức năng đáp ứng |
|---|---|---|
| Lễ tân | Khách quay lại thì tìm thấy đúng một hồ sơ và thấy toàn bộ lịch sử | F5.1.4, F5.2 |
| Lễ tân | Trả phòng xong không phải tự cộng điểm, tự xét hạng | F6.2.4 (Q9, L3) |
| Lễ tân | Đổi quà thì hệ thống tự chặn khi thiếu điểm, thiếu hạng, hết quà | F7.2.2 (Q10) |
| Quản lý | Gửi ưu đãi đúng nhóm khách, không làm phiền khách đang khiếu nại, đo được hiệu quả | F8.1 (Q11, L4), F8.2.2 (R4) |
| Quản lý | Xem toàn cảnh một khách: chi tiêu, số phiếu yêu cầu, mức hài lòng | F8.2.3 (R5, L6) |

### 6.2 Kịch bản demo (khoảng 4 phút)
Dữ liệu chuẩn bị: khách Nguyễn Văn An hạng Standard, 920 điểm đã tích (900 điểm lưu trú, 20 điểm thiện chí); phòng 305 loại Deluxe đôi 1.250.000đ/đêm, chưa ai đặt từ ngày N đến N+4 (N là ngày demo, để bước 3 nhận được phòng ngay, Q8); quà "Voucher spa" 800 điểm và quà "Đêm phòng miễn phí" 2.000 điểm, cả hai hạng tối thiểu Standard.

| Bước | Ai | Thao tác | Kết quả phải thấy | Chức năng, quy tắc |
|---|---|---|---|---|
| 1 | Lễ tân | Thêm khách mới quốc tịch Việt Nam, nhập CCCD 11 số, rồi sửa thành 12 số | Lần đầu báo "Số CCCD phải gồm đúng 12 chữ số.", lần sau lưu được, hạng Standard | F5.1.1, Q7 |
| 2 | Lễ tân | Đặt phòng 305 cho khách An từ ngày N đến N+4, sau đó đặt thử N+1 đến N+3 cho khách khác | Booking Đã đặt, giá/đêm 1.250.000đ được chốt; lần đặt thứ hai bị chặn, thông báo nêu ngày đang bị giữ | F6.2.2, Q8 |
| 3 | Lễ tân | Nhận phòng, rồi trả phòng ngay trong buổi demo (Q8: trả sớm được, vẫn tính đủ 4 đêm đã đặt) | 4 đêm × 1.250.000 = 5.000.000đ → +500 điểm → 1.420 điểm, lên Silver; bên TV1 có phiếu khảo sát Chờ | F6.2.3, F6.2.4, Q9, L3 |
| 4 | Lễ tân | Đổi "Đêm phòng miễn phí" (2.000 điểm, thiếu điểm), rồi đổi Voucher spa, rồi hủy lượt đổi | Lần đầu bị chặn; lần hai số dư 620; hủy thì số dư về 1.420, hạng vẫn Silver | F7.2.2–F7.2.4, Q10 |
| 5 | Quản lý | Tạo chương trình "Sinh nhật tháng 12", Xem trước | Danh sách bỏ khách không đồng ý và khách đang có khiếu nại chưa đóng (hỏi phân hệ TV1) | F8.1.1–F8.1.3, Q11, L4 |
| 6 | CSKH | Ghi phản hồi "Đã đặt phòng" cho một khách | Tỷ lệ phản hồi ở cuối danh sách tăng ngay | F8.1.4 |
| 7 | Quản lý | Mở báo cáo hiệu quả chương trình, dashboard 360, xuất Excel | Số liệu khớp các bước trên; file .xlsx mở được | F8.2.2–F8.2.4 |
| 8 | Lễ tân | Thử tạo chương trình chăm sóc | Bị chặn: "Bạn không có quyền tạo chương trình chăm sóc." | Q6 |

### 6.3 Quy trình còn thiếu chức năng gì (so với hệ thống tham khảo)
| Chức năng hệ thống tham khảo có | Có ở | Phân hệ hiện tại | Quyết định |
|---|---|---|---|
| Ghi tương tác thủ công (khách gọi điện, gửi email) | HubSpot, OPERA | hồ sơ 360 chỉ có tương tác do hệ thống ghi (trả phòng, đóng phiếu yêu cầu) | **làm** (chốt 29/11): F5.2.5 "Ghi tương tác với khách" trên frm201 (`Interaction` đã hỗ trợ kênh có nhân viên); code ở P3 |
| Gộp hai hồ sơ trùng của một khách | OPERA | Q7 chặn trùng SĐT, email, giấy tờ ngay lúc nhập | không làm: chặn từ đầu thay cho gộp về sau |
| Điểm hết hạn khi không hoạt động | Marriott Bonvoy, Hilton Honors | điểm không hết hạn | ngoài phạm vi; ghi ở hướng phát triển |
| Gửi email/SMS tự động | HubSpot | hệ thống lập danh sách; CSKH gửi tay, ghi kênh và phản hồi | ngoài phạm vi (cần dịch vụ gửi tin bên ngoài) |
| Khách tự xem điểm, tự đổi quà | Marriott Bonvoy, Hilton Honors | khách không đăng nhập (4W+1H) | ngoài phạm vi: app nội bộ cho nhân viên |

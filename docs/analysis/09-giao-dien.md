# 09. Thiết kế giao diện

Module M8 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.7). Giao diện là web ASP.NET Core Razor Pages, chạy tại máy (chốt 27/11). Tên trang theo `docs/PLAN.md` mục 5.1 (đối chiếu HuongdanXDHTTTQL ở mục 5).

## 1. Quy ước giao diện chung [Chung – TV2]
Hai phân hệ dùng chung bố cục, bảng, thanh lọc, hộp thoại, nhãn trạng thái, cách định dạng số và ngày. TV2 phụ trách các thành phần này cùng _Layout và khung khởi động ứng dụng. TV1 phụ trách đăng nhập, menu theo vai trò và xử lý lỗi.

- **Bố cục:** thanh bên trái nhóm theo phân hệ, thu gọn còn icon (nhớ bằng localStorage); thanh trên có tên trang, ô tìm khách, bộ phận và vai trò người dùng, số phiên bản, Đăng xuất. Chỉ giao diện sáng, chỉ máy tính (từ 1280px), mật độ vừa (cỡ mặc định của Bootstrap 5); hiệu ứng khoảng 150 ms, tắt khi máy đặt giảm chuyển động.
- **Màu và chữ:** tông Navy & đồng thau (thanh bên `#16213a`, màu chính `#1f3a68`, màu nhấn `#b08d57`, nền `#f2f4f8`) ghi đè biến `--bs-*` trong `site.css`. Cormorant Garamond cho tiêu đề trang, tên khách, trang đăng nhập; Be Vietnam Pro cho mọi chữ khác (mã như `KH001` dùng chữ không chân). Icon Bootstrap Icons. Thư viện và font là file tĩnh trong `wwwroot/lib`.
- **Chữ trên giao diện:** tiêu đề trang, nhãn, tiêu đề cột, thông báo đều bằng tiếng Việt; dùng "phiếu yêu cầu", "chương trình chăm sóc". Trang có `lang="vi"`.
- **Tên:** file `Pages/frm201_dm_customer.cshtml`, lớp `frm201_dm_customerModel`, đường dẫn `/frm201_dm_customer`, trang chi tiết thêm `?id=`. Ô nhập là thuộc tính của lớp InputModel (`Input.FullName`), không gắn thẳng vào Entity; handler tên `OnGet…`, `OnPost…`. Không dùng tiền tố control kiểu `txt`, `m_txt_`; bảng đối chiếu quy ước đặt tên ở `07-thiet-ke-lop.md` (TV1).
- **Bảng dùng chung:** phân trang và sắp xếp ở server (`?p=&sort=`, `LIMIT/OFFSET`; tham số số trang là `p` vì `page` là tên Razor Pages dành cho đường dẫn của trang; cột sắp xếp chỉ lấy từ danh sách cho phép, không ghép chuỗi SQL), chọn cột (JS + localStorage), tiêu đề đứng yên khi cuộn (`position: sticky`), tiêu đề cột có `aria-sort`. Trang có trang chi tiết thì mã hoặc tên là liên kết tới đó. Khi bảng rỗng, thông báo tùy theo bộ lọc hoặc tab đang xem.
- **Thanh lọc** dùng _FilterActions. “Lọc” áp dụng điều kiện cho tab hiện tại. “Xóa lọc” đưa trang về bộ lọc và thứ tự mặc định, giữ tab. “Cột” xuất hiện khi trang truyền mã bảng. Ô ngày cho phép nhập ngày hoặc chọn trên lịch và gửi giá trị yyyy-MM-dd. Ô chọn cho phép gõ để thu hẹp danh sách.
- **Thêm, sửa, xóa:** Bootstrap modal chứa form gửi về handler của trang; nút "Thực hiện" / "Hủy bỏ". Modal xác nhận xóa, hủy hoặc khóa có tiêu đề dạng câu hỏi; nút xác nhận màu đỏ ghi đúng hành động ("Hủy đặt phòng", "Khóa tài khoản"), nút đóng ghi "Quay lại" (sửa 09/12, PLAN 5.1). Server báo lỗi thì mở lại modal kèm lỗi. Modal giữ focus bên trong; đóng thì focus về nút đã mở.
- **Trang chi tiết** có liên kết quay lại danh sách, thẻ tiêu đề gồm tên, nhãn trạng thái và thao tác được phép. Dải số liệu hiển thị kết quả tính khi tải trang. Các tab bên dưới chia lịch sử theo loại.
- **Định dạng:**
  - Tiền VND: `#,##0`, căn phải, không có chữ "đ" trong ô (tiêu đề cột ghi "(đ)").
  - Ngày: `dd/MM/yyyy`. Thời điểm: `dd/MM/yyyy HH:mm`.
  - Số: căn phải. Tỷ lệ: `0.0%`.
  - Một bộ hàm định dạng dùng chung cho cả hai phân hệ.
- **Kiểm tra dữ liệu hai lớp:**
  - Trang báo lỗi cạnh ô (`is-invalid` + `invalid-feedback`, gắn `aria-describedby`); con trỏ nhảy tới ô lỗi đầu tiên.
  - Domain/Service kiểm tra lại và là nơi quyết định.
- **Thông báo và xử lý lỗi:** lưu thành công thì toast ở góc (đọc `TempData`); toast lỗi không tự tắt, có nút đóng, `role="alert"`. Mọi handler bọc `ErrorHandler.Run`; PageModel không `try/catch`, không SQL, không quy tắc nghiệp vụ. Lỗi không lường trước: trang lỗi chung, ghi `logs/error.log`, không lộ stack trace.
- **Phân quyền** ẩn trang và thao tác ngoài quyền của vai trò. Khi một thao tác thuộc quyền nhưng chưa đủ điều kiện, trang có thể vô hiệu hóa nút và giải thích ngay bên cạnh. Service kiểm tra lại quyền và điều kiện khi nhận yêu cầu (Q6).
- **Bảo mật:** giữ antiforgery mặc định cho form POST; không dùng `Html.Raw` với dữ liệu người dùng nhập.
- **Tiếp cận:** tương phản đạt WCAG 2.1 AA (chữ ≥ 4,5:1; viền ô nhập và vòng focus ≥ 3:1); nhãn trạng thái đọc được bằng chữ, không chỉ bằng màu.
- **Biểu đồ và xuất file:** Chart.js (PageModel trả dữ liệu, trình duyệt vẽ); nút "Xuất Excel" tải file `.xlsx` về máy.

## 2. Đăng nhập và màn hình chính (frm000, frm001) [Chung – TV1]
Ảnh ở mục 2 và 3 chụp ngày 23/12/2026 từ app với dữ liệu mẫu, sau khi làm lại giao diện, để trong thư mục `giao-dien/`. Mã phiếu trên trang là mã số (`tickets.Id`, `surveys.Id`), viết như "Phiếu yêu cầu 12". Bản mẫu web của TV1 (27/11, link trong bản kế hoạch chuyển đổi) dựng trước khi chốt UC04 và Q1–Q6 (28–29/11), nên mỗi trang có dòng **Khác bản mẫu**; chỗ nào hai bên khác nhau thì theo tài liệu này.

Câu báo lỗi lấy đúng bản chuẩn ở `04-quy-tac.md` mục 1.2, 2, 3 (câu ngoài Q1–Q6 ở mục 2.4; PR #12); câu báo thành công lấy ở `03-use-case.md` mục 5.1, 5.2 (PR #11). Tên hàm service theo `02-bfd.md` mục 2.1, chốt ở M6 (`07-thiet-ke-lop.md` mục 3.2, PR #15).

### 2.1 frm000_login – Đăng nhập
- **Đường dẫn:** `/frm000_login`. Chưa đăng nhập mà mở trang khác thì chuyển về đây kèm `ReturnUrl`.
- **Nút BFD / UC / loại:** F1.1 (F1.1.1 Đăng nhập, F1.1.2 Đổi mật khẩu, F1.1.3 Đăng xuất) / UC01 / trang hệ thống, không Master-Detail. Không có biểu mẫu giấy.

![frm000_login](giao-dien/frm000.png)

- **Bố cục:** bên trái là dải tên hệ thống (nền màu thanh bên; chữ "Hotel CRM" dùng Cormorant Garamond); bên phải là thẻ đăng nhập.
- **Ô nhập (lớp `LoginInput` ở GUI):** `Input.Username` (Tên đăng nhập), `Input.Password` (Mật khẩu, `type="password"`).
- **Kiểm tra ở trang:** hai ô bắt buộc, lỗi cạnh ô, con trỏ nhảy tới ô lỗi đầu tiên: "Nhập tên đăng nhập.", "Nhập mật khẩu.".
- **Kiểm tra ở Service:** `AuthService.Login` tìm tài khoản theo tên, băm mật khẩu nhập vào bằng PBKDF2 với `Salt` của tài khoản rồi so với `PasswordHash`.
  - Sai tên đăng nhập hoặc sai mật khẩu: một câu chung, không nói ô nào sai, để người ngoài không dò được tên đăng nhập nào có thật: "Tên đăng nhập hoặc mật khẩu không đúng.".
  - Tài khoản bị khóa (`employees.IsActive = 0`): "Tài khoản đã bị khóa. Liên hệ quản trị hệ thống.".
  - Hai lỗi này hiện ở dòng lỗi trên thẻ đăng nhập. Loại ngoại lệ là `BusinessRuleException` (cần tra CSDL mới biết sai; `04-quy-tac.md` mục 2.1, 2.4).
- **Đổi mật khẩu (F1.1.2):** bấm tên mình trên thanh trên → modal "Đổi mật khẩu" gồm `Input.CurrentPassword`, `Input.NewPassword`, `Input.ConfirmPassword`, nút "Thực hiện" / "Hủy bỏ".
  - Trang kiểm: ba ô bắt buộc; mật khẩu mới ít nhất 8 ký tự; ô nhập lại khớp ô mới.
  - Service kiểm mật khẩu hiện tại đúng rồi băm mật khẩu mới với `Salt` mới. Sai mật khẩu hiện tại thì modal mở lại, câu báo nằm ngay dưới ô "Mật khẩu hiện tại" (sửa 23/12). Tài khoản bị khóa hoặc được đặt lại mật khẩu đúng lúc đó thì không ghi gì và báo lỗi (`04-quy-tac.md` mục 2.4).
  - Modal là partial `_ChangePasswordModal` do TV1 viết; `_Layout` (TV2) gọi nó bằng một dòng `<partial>`. Form gửi về `/frm000_login?handler=ChangePassword`, để F1.1 ứng với đúng một trang.
- **Đăng xuất (F1.1.3):** nút trên thanh trên gửi POST có antiforgery tới `OnPostLogout`, xóa cookie, về trang đăng nhập.
- **Nút ↔ vai trò:** mọi vai trò; trang có `[AllowAnonymous]`, các trang khác có `[Authorize]`.
- **Handler → Service:**
  - `OnGet`: đã đăng nhập thì chuyển sang `frm001_main`.
  - `OnPostLogin` → `AuthService.Login(username, password)` trả về `Employee` → tạo cookie chỉ chứa mã nhân viên → chuyển tới `ReturnUrl` (chỉ nhận đường dẫn trong ứng dụng) hoặc `frm001_main`.
  - `OnPostChangePassword` → `AuthService.ChangePassword(actor, currentPassword, newPassword)`; toast "Đã đổi mật khẩu.".
  - `OnPostLogout` → xóa cookie.
  - Mỗi request sau đó đọc mã nhân viên từ cookie và nạp lại `Employee` từ bảng `employees` để làm `actor`; tài khoản vừa bị khóa thì phải đăng nhập lại (`04-quy-tac.md` mục 1.3). Không có biến tĩnh kiểu `UserSession`.
- **Khác bản mẫu:** bỏ ô "Vai trò dùng thử" (chỉ để xem bản mẫu theo từng vai trò) và câu "Sai 5 lần thì khoá tạm" (không có trong F1.1 hay quy tắc nào, không làm).

### 2.2 frm001_main – Trang chủ
- **Đường dẫn:** `/frm001_main`; `/` chuyển về đây.
- **Nút BFD / UC / loại:** không có trên cây BFD (trang chỉ ghép khối số liệu và "Việc cần làm" của hai phân hệ, `02-bfd.md` mục 1) / – / trang hệ thống.

![frm001_main, vai trò Quản lý](giao-dien/frm001.png)

- **Bố cục (sửa 23/12):** một khung đầu trang gồm lời chào "Chào buổi …, {họ tên}", dòng thứ, ngày và vai trò, nút "Lập phiếu yêu cầu" bên phải, dải 4 số liệu ở dưới. Hai hàng tiếp theo xếp theo vai trò, để không hàng nào trống một nửa:
  - Quản lý, Admin: "Việc cần làm" cạnh "Lưu trú cần làm"; hàng dưới là sinh nhật và hai biểu đồ.
  - Lễ tân (không có phiếu nào cần làm): sinh nhật nằm ngay dưới "Việc cần làm", cạnh "Lưu trú cần làm"; hàng dưới là hai biểu đồ.
  - CSKH (không có khung lưu trú): "Việc cần làm" cạnh sinh nhật; hàng dưới là hai biểu đồ.
- **Khối và người viết:** PageModel chỉ ghép khối (PLAN 3.1); mỗi người viết khối của phân hệ mình (View Component hoặc partial).

  | Khối | Nội dung | Người viết | Lấy từ (tên theo `07-thiet-ke-lop.md` mục 3.2) |
  |---|---|---|---|
  | Ô "Khách đang lưu trú" | số booking Đang ở | TV2 | service của TV2 |
  | Ô "Phiếu yêu cầu chưa đóng" | số phiếu Mới, Đang xử lý, Đã giải quyết; dòng phụ "n phiếu quá hạn SLA", tô đỏ khi n > 0 | TV1 | `TicketService.GetHomeStats(actor)` |
  | Ô "Đạt SLA" | phiếu giải quyết trong 30 ngày gần nhất: số phiếu có lần giải quyết gần nhất ≤ hạn SLA / số phiếu đã giải quyết, dạng `0%`; dòng phụ "từ n phiếu đã giải quyết" | TV1 | như trên |
  | Ô "Hài lòng trung bình" | trung bình điểm TB của các phiếu khảo sát ghi trong 30 ngày gần nhất, dạng `4,1/5`; chưa có phiếu thì "—" | TV1 | `SurveyService.GetHomeStats(actor)` |
  | Việc cần làm | CSKH: phiếu của tôi đang Mới hoặc Đang xử lý, kèm nhãn SLA. Quản lý, Admin: phiếu Mới chưa phân công, phiếu quá hạn SLA, phiếu Đã giải quyết chờ đóng. Mọi vai trò: "n phiếu khảo sát đang chờ". Mỗi dòng mở `frm104_nv_ticket_process?id=` hoặc `frm105_nv_survey`. Mỗi phiếu một dòng (vừa chưa phân công vừa quá hạn thì ghi "Chưa phân công"), xếp theo nhóm rồi hạn SLA tăng dần | TV1 | `TicketService.GetTodoList(actor)`, `SurveyService` |
  | Việc cần làm (phần lưu trú) | Lễ tân, Quản lý, Admin: khách cần trả phòng (trả hôm nay hoặc quá hạn, ngày trả sớm nhất trước; thêm 08/12), khách nhận phòng hôm nay, khách đang ở | TV2 | service của TV2 |
  | Sinh nhật 30 ngày tới | khách có sinh nhật trong 30 ngày tới, nút gọi điện, gửi email | TV2 | service của TV2 |
  | Biểu đồ "Phiếu yêu cầu theo loại" | biểu đồ vành khuyên, số phiếu mỗi loại (mọi trạng thái) | TV1 | `TicketService.GetHomeStats(actor)` |
  | Biểu đồ "Khách theo hạng thành viên" | biểu đồ cột, số khách mỗi hạng | TV2 | service của TV2 |

- **Vì sao mọi vai trò xem được ô số liệu:** đây không phải báo cáo R1–R5 (không lọc, không xuất Excel), chỉ là số đếm để biết việc trong ngày; quyền "Báo cáo, dashboard, xuất Excel" của Q6 áp cho `frm106`, `frm207`.
- **Nút ↔ vai trò:** "Lập phiếu yêu cầu" mọi vai trò. Không có nút bị khóa.
- **Kiểm tra ở trang:** không có ô nhập.
- **Handler → Service:** chỉ có `OnGet`; mỗi khối gọi service của phân hệ mình, tính khi tải trang, không lưu CSDL. Thời điểm "bây giờ" (lời chào, 30 ngày, quá hạn) lấy từ `IClock`.
- **Khác bản mẫu:** bản mẫu tính "Đạt SLA" và "Hài lòng trung bình" trên toàn bộ phiếu; trang thật chỉ lấy 30 ngày gần nhất để số liệu phản ánh tình hình hiện tại.

### 2.3 Phần TV1 viết trên khung web của TV2
Khung web (`_Layout`, thanh bên, thanh trên, menu `Navigation/AppMenu.cs`, toast, `site.js`) là của TV2 (PR #10). TV1 viết ba phần gắn với `actor` và xử lý lỗi:
- **Lọc menu theo vai trò:** mỗi mục menu khai báo kèm câu hỏi quyền (`actor.Can…()`, `04-quy-tac.md` mục 1.3); thanh bên chỉ hiện mục vai trò được mở (bảng ở mục 3.2 và 4.2). Ẩn menu chỉ là lớp chặn thứ hai.
- **`ErrorHandler.Run`** bọc mọi handler `OnGet…`, `OnPost…`:
  - `DomainException` (cả 3 loại con): đặt thông báo của ngoại lệ vào `TempData` để toast lỗi của TV2 hiện (không tự tắt, có nút đóng); handler POST từ modal thì mở lại modal kèm lỗi; `ValidationException` biết ô nào sai thì hiện cạnh ô.
  - `DataAccessException`: câu chung ở `04-quy-tac.md` mục 2.1, ghi `logs/error.log`. Ngoại lệ khác thì `ErrorHandler` không bắt: `UseExceptionHandler` chuyển sang trang lỗi chung `/Error`, trang này ghi log.
- **Trang lỗi chung** (`/Error`): tiêu đề "Đã xảy ra lỗi", câu "Đã xảy ra lỗi ngoài dự kiến. Vui lòng thử lại hoặc báo quản trị hệ thống.", nút "Về trang chủ"; không lộ stack trace.

## 3. Form phân hệ CSKH (frm101–frm106) [TV1]
Cách ghi theo mẫu một trang ở `docs/tasks/v2-p1-analysis.md` mục 3.7; quy ước chung (bảng, thanh lọc, modal, toast, định dạng) ở mục 1, ở đây chỉ ghi phần riêng của từng trang. Ảnh và câu thông báo theo ghi chú đầu mục 2.

### 3.1 Tổng hợp

| Trang | Nút BFD | UC | Biểu mẫu | Loại | Master → Detail (tổng tính động) | Service |
|---|---|---|---|---|---|---|
| `frm101_dm_staff` | F1.2 | UC01 | – | danh mục | phòng ban → nhân viên (số nhân viên, số phiếu đang giữ) | `EmployeeService` |
| `frm102_nv_ticket_create` | F2.1 | UC02 | BM1 | nghiệp vụ | – | `TicketService` |
| `frm103_nv_ticket_search` | F3.1 | UC03 | (cột lấy từ BM1) | nghiệp vụ | – | `TicketService` |
| `frm104_nv_ticket_process` | F3.2 | UC04 | BM2 | nghiệp vụ | phiếu → nhật ký xử lý (số bước, thời gian xử lý) | `TicketService` |
| `frm105_nv_survey` | F4.1 | UC05 | BM3 | nghiệp vụ | phiếu khảo sát → điểm từng tiêu chí (điểm TB, số tiêu chí đã chấm) | `SurveyService` |
| `frm106_bc_customer_care` | F4.2 | UC06 | – | báo cáo | – | `CustomerCareReportService` |

6 trang; 3 trang Master-Detail (frm101, frm104, frm105); 1 trang danh mục (frm101, có Detail). Trang chi tiết của Master-Detail mở bằng `?id=`.

**Dữ liệu của phân hệ TV2 trên các trang này** (tên khách, SĐT, hạng, phòng đang ở) chỉ lấy qua `ICustomerDirectory` và `IStayLookup`, không JOIN bảng `customers`, `bookings`. Trang danh sách hỏi **một lần cho cả trang** (danh sách mã khách của các dòng đang hiện), không hỏi từng dòng, nên không thành N+1. Hệ quả: bảng phiếu không sắp xếp được theo tên khách; tìm theo khách thì hỏi `ICustomerDirectory.FindIds(từ khóa)` lấy mã của **mọi** khách khớp tên, SĐT hoặc email, rồi lọc `tickets.CustomerId` theo danh sách đó. Không dùng `Search` ở đây: `Search` chỉ trả 20 khách cho ô chọn khách của `frm102`, từ khóa khớp nhiều hơn thì phiếu của các khách còn lại bị bỏ mà không báo (hợp đồng M6, `07-thiet-ke-lop.md` mục 6.1.2).

### 3.2 Quyền theo vai trò

| Trang | Admin | Quản lý | Lễ tân | CSKH |
|---|---|---|---|---|
| frm101 | thêm, sửa, khóa | xem | không mở | không mở |
| frm102 | lập phiếu | lập phiếu | lập phiếu | lập phiếu |
| frm103 | xem, phân công | xem, phân công | xem | xem |
| frm104 | phân công, bốn thao tác, kể cả phiếu giao cho người khác | phân công, đóng, mở lại | xem (mở từ frm103; không có trên menu) | bắt đầu, giải quyết phiếu giao cho mình |
| frm105 | ghi khảo sát | ghi khảo sát | ghi khảo sát | ghi khảo sát |
| frm106 | xem, xuất Excel | xem, xuất Excel | không mở | không mở |

"Không mở": thanh bên không hiện trang; gõ thẳng đường dẫn thì service chặn bằng `AuthorizationException` ("Bạn không có quyền xem danh sách nhân viên.", "Bạn không có quyền xem báo cáo."). Vai trò không có quyền thì không thấy nút; có quyền nhưng quy tắc chưa cho thì nút mờ và có một dòng nêu lý do (`docs/PLAN.md` mục 5.1, sửa 23/12). Hàm kiểm quyền từng việc: `04-quy-tac.md` mục 1.2.

### 3.3 frm101_dm_staff – Phòng ban và nhân viên (Master-Detail)
- **Nút BFD / UC / loại:** F1.2 (F1.2.1–F1.2.4) / UC01 (phần mở rộng của Admin) / danh mục, Master-Detail.
- **Đường dẫn:** `/frm101_dm_staff` (mở phòng ban đầu tiên), `/frm101_dm_staff?id=3` (một phòng ban). Danh sách phòng ban và chi tiết nằm cạnh nhau trên một trang (sửa 23/12), nên đổi phòng ban không phải quay lại.

| Quản lý: chỉ xem | Admin, phòng ban Kỹ thuật |
|---|---|
| ![frm101 danh sách](giao-dien/frm101-list.png) | ![frm101 chi tiết](giao-dien/frm101-detail.png) |

- **Danh sách phòng ban (Master, cột trái):** mỗi phòng một ô gồm tên, loại phiếu xử lý (suy từ `SupportTicket.HandlingDepartmentCode` của 3 lớp con: Khiếu nại → `GUEST`, Yêu cầu dịch vụ → `HOUSE`, Sửa chữa → `ENG`; phòng ban khác ghi "Không xử lý loại phiếu nào"), số nhân viên và số phiếu đang giữ (tổng phiếu Mới và Đang xử lý của nhân viên trong phòng). Phòng đang xem tô màu chính.
- **Chi tiết (cột phải):** tên phòng ban, dòng "Mã …, n nhân viên đang hoạt động", nút "Sửa phòng ban", "Thêm nhân viên"; hai tab, nút "Cột" ở cuối hàng tab (chỉ hiện ở tab Nhân viên):
  - **Nhân viên (n):** Mã (ẩn mặc định) · Họ tên, dưới là tên đăng nhập · Vai trò · SĐT (ẩn mặc định) · Email (ẩn mặc định) · Trạng thái (Hoạt động / Đã khóa) · Đang giữ / tối đa ("3 / 5" kèm thanh nhỏ, chỉ nhân viên CSKH; vai trò khác "—") · nút "Sửa", "Khóa" hoặc "Mở khóa" trên dòng (chỉ Admin).
  - **Phiếu đang giữ (n):** Mã · Tiêu đề · Người xử lý · Trạng thái · Hạn SLA (nhãn); bấm dòng mở `frm104_nv_ticket_process?id=`.
- **Modal "Thêm phòng ban", modal "Sửa phòng ban"** (hai modal, chung handler): `DepartmentForm.Code`, `DepartmentForm.Name`. Khi sửa, mã chỉ hiện để đọc, vì mã dùng để chuyển phiếu tới bộ phận xử lý (Q2).
- **Modal "Thêm nhân viên" / "Sửa nhân viên":** `EmployeeForm.FullName`, `Username`, `Password` (bắt buộc khi thêm; khi sửa để trống là giữ mật khẩu cũ), `Phone`, `Email`, `Role` (Admin, Quản lý, Lễ tân, Nhân viên CSKH), `DepartmentId`.
- **Modal "Khóa tài khoản {họ tên}?":** nút "Khóa tài khoản" màu đỏ, nút "Quay lại" (sửa 09/12; tag helper modal đặt được nhãn nút bằng `hc-modal-submit-text`); câu phụ "Phiếu đang giao cho người này giữ nguyên; Quản lý phân công lại ở trang Tra cứu & phân công." Mở khóa dùng modal thường.
- **Kiểm tra ở trang:** mã, tên phòng ban; họ tên, tên đăng nhập, vai trò, bộ phận bắt buộc; mật khẩu bắt buộc khi thêm; SĐT 10 chữ số bắt đầu bằng 0, email đúng dạng (cùng quy tắc của lớp `Person`, Q7). Domain kiểm lại; trùng tên đăng nhập: "Tên đăng nhập {tên} đã được dùng."; trùng SĐT hoặc email với nhân viên khác, kể cả người đã khóa: "Đã có nhân viên khác dùng số điện thoại, email này." (chỉ nêu ô bị trùng; thêm 23/12, `Employee.EnsureContactFree`).
- **Nút ↔ vai trò:** "Thêm phòng ban", "Sửa", "Thêm nhân viên", "Khóa"/"Mở khóa": chỉ Admin. Quản lý chỉ xem, không thấy nút nào; service vẫn chặn bằng "Bạn không có quyền thêm, sửa tài khoản, phòng ban, nhân viên.". Lễ tân, CSKH không mở trang.
- **Handler → Service:** `OnGet` → `EmployeeService.GetDepartments(actor)` (cột trái) và `GetEmployees(actor, departmentId)` (cột phải); `OnPostSaveDepartment` → `SaveDepartment`; `OnPostSaveEmployee` → `SaveEmployee`; `OnPostSetActive` → `SetActive(actor, employeeId, isActive)`.
- **Tổng tính động:** số nhân viên, số đang hoạt động, phiếu đang giữ của từng người và của phòng ban; đếm bằng một truy vấn `GROUP BY AssignedAgentId` khi tải trang, không lưu CSDL.
- **Khác bản mẫu:** bản mẫu chỉ có nút "Thêm nhân viên"; thiếu "Thêm/Sửa phòng ban", "Sửa", "Khóa/Mở khóa" trên dòng và cột "Trạng thái". Bản mẫu gọi bộ phận xử lý yêu cầu dịch vụ là "Dịch vụ phòng"; trang thật dùng "Buồng phòng" (`HOUSE`) như Q2.

### 3.4 frm102_nv_ticket_create – Lập phiếu yêu cầu
- **Nút BFD / UC / loại:** F2.1 (F2.1.1–F2.1.4) / UC02 / nghiệp vụ, không Master-Detail. Biểu mẫu BM1.
- **Đường dẫn:** `/frm102_nv_ticket_create`.

![frm102 – phiếu Sửa chữa của khách VIP, vai trò Lễ tân](giao-dien/frm102.png)

- **Bố cục:** trái là thẻ gồm các ô nhập; phải là thẻ "Hạn xử lý dự kiến" tính lại mỗi khi đổi loại, khách hoặc mức ưu tiên, kèm nút "Lập phiếu", "Làm lại".
- **Ô ↔ BM1** (đầy đủ ở `01-khao-sat.md` mục 4.1):

  | Ô trên trang | Ô trên BM1 | Cột | Ghi chú |
  |---|---|---|---|
  | `Input.TypeKey`: 3 thẻ chọn Khiếu nại / Sửa chữa / Yêu cầu dịch vụ, có biểu tượng, ghi giờ chuẩn 24 / 12 / 8 | Loại | `tickets.Type` | quyết định factory tạo lớp con nào (Factory Method) |
  | `Input.CustomerId`: một ô, gõ tên, SĐT hoặc email (từ 2 ký tự) thì danh sách xổ ngay bên dưới (họ tên · SĐT · nhãn hạng); chọn xong ô đổi thành tên, hạng, SĐT, phòng đang ở và nút "Đổi" | Khách hàng, SĐT | `tickets.CustomerId` | tìm qua `ICustomerDirectory` (L1), không cần gõ dấu (sửa 23/12) |
  | `Input.RoomId`: ô chọn, chỉ gồm phòng khách đang ở | Phòng | `tickets.RoomId` | bắt buộc với Sửa chữa (Q4); danh sách lấy từ `IStayLookup.GetActiveRooms`; khách không ở phòng nào thì cạnh SĐT ghi "không lưu trú"; khách ở đúng một phòng thì chọn sẵn phòng đó |
  | `Input.Title` | Tiêu đề | `tickets.Title` | bắt buộc |
  | `Input.Description` | Nội dung | `tickets.Description` | bắt buộc với Khiếu nại |
  | `Input.Priority`: Thấp / Trung bình / Cao / Khẩn | Mức độ | `tickets.Priority` | lưu mức đã nâng theo hạng (Q3) |
  | Người lập (chỉ đọc) | Người nhận | `tickets.CreatedById` | `actor` |
  | Thẻ "Hạn xử lý dự kiến": số giờ; hạn `dd/MM/yyyy HH:mm`; giờ chuẩn; ưu tiên chọn → ưu tiên sau khi nâng; hệ số hạng | Hạn xử lý (ô mới) | `tickets.DueAt` | tính bằng đúng hàm Domain lúc lưu, không có công thức thứ hai ở trang |

- **Kiểm tra ở trang** (lỗi cạnh ô): chưa chọn loại; chưa chọn khách; tiêu đề trống. Ô bắt buộc riêng của từng loại (Sửa chữa cần phòng, Khiếu nại cần mô tả) trang hỏi factory của loại đó (`RequiresRoom`, `RequiresDescription`), hiện chữ "(bắt buộc)" cạnh nhãn và báo lỗi cạnh ô; không `switch` theo loại nên thêm loại phiếu mới không phải sửa trang. Domain (`Validate` của lớp con) kiểm lại.
- **Kiểm tra ở Domain/Service** (toast lỗi hoặc cạnh ô): "Cần nhập tiêu đề phiếu yêu cầu.", "Phiếu khiếu nại phải mô tả sự việc.", "Phiếu sửa chữa phải chọn phòng cần sửa." (`ValidationException`); "Phòng đã chọn không thuộc lượt lưu trú đang ở của khách này.", "Không tìm thấy khách hàng 31." (`BusinessRuleException`).
- **Nút ↔ vai trò:** "Làm lại", "Lập phiếu": mọi vai trò. Không có nút bị khóa. "Về danh sách phiếu" mở `frm103`.
- **Handler → Service:**
  - `OnGet`: form trống, chưa chọn loại, mức Trung bình.
  - `OnGetCustomers(keyword)` → `TicketService.FindCustomers(keyword)` (qua `ICustomerDirectory.Search`); `OnGetActiveRooms(customerId)` → `GetActiveRooms`; `OnGetPreview(type, customerId, priority)` → `PreviewDueAt`. Ba handler trả JSON cho ô tìm khách, ô chọn phòng và thẻ hạn SLA (`wwwroot/js/frm102.js` gọi `fetch`). Mỗi lần hỏi mang một số thứ tự, câu trả lời của lần hỏi cũ bị bỏ. Ba thẻ chọn loại lấy từ bảng factory (`TicketService.GetTicketTypes`).
  - `OnPostCreate` → `TicketService.CreateTicket(actor, request)` (trang chép InputModel sang record `NewTicketRequest` của BLL; `07-thiet-ke-lop.md` mục 3.2): factory theo loại → nâng ưu tiên, tính hạn (Q3) → `Validate` (Q4, mô tả khiếu nại) → lưu phiếu + một dòng nhật ký "Lập phiếu". Toast "Đã lập phiếu yêu cầu 12, hạn SLA 20/11/2026 17:00.", rồi chuyển sang `frm104_nv_ticket_process?id=12`.
- **Tổng tính động:** thẻ hạn SLA dự kiến (không lưu tới khi bấm "Lập phiếu").
- **Khác bản mẫu:** ô Phòng của bản mẫu là ô gõ tự do và ô Khách là danh sách thả; trang thật dùng ô chọn phòng (chỉ phòng khách đang ở, lớp chặn ở trang của Q4) và ô tìm khách. Bản mẫu chuyển Lễ tân sang `frm103` sau khi lập; trang thật chuyển mọi vai trò sang `frm104` (Lễ tân xem chỉ đọc).

### 3.5 frm103_nv_ticket_search – Tra cứu và phân công phiếu yêu cầu
- **Nút BFD / UC / loại:** F3.1 (F3.1.1–F3.1.3) / UC03 / nghiệp vụ, không Master-Detail (bấm dòng mở `frm104`).
- **Đường dẫn:** `/frm103_nv_ticket_search?state=&priority=&type=&agent=&from=&to=&q=&late=&p=&sort=`. Bộ lọc nằm trên đường dẫn (GET) nên quay lại hay gửi link vẫn giữ kết quả.

![frm103, vai trò Lễ tân: chỉ xem, không có nút Phân công](giao-dien/frm103.png)

- **Thanh lọc (7 bộ lọc), nút "Lọc" và "Xóa lọc":**

  | # | Bộ lọc | Ô | Mặc định | Lọc trên |
  |---|---|---|---|---|
  | 1 | Trạng thái | chọn: Tất cả, Chưa xong (Mới, Đang xử lý), Mới, Đang xử lý, Đã giải quyết, Đã đóng | Tất cả | `tickets.State` |
  | 2 | Ưu tiên | chọn: Tất cả, Thấp, Trung bình, Cao, Khẩn | Tất cả | `tickets.Priority` (mức đã nâng) |
  | 3 | Loại | chọn: Tất cả, Khiếu nại, Yêu cầu dịch vụ, Sửa chữa | Tất cả | `tickets.Type` |
  | 4 | Nhân viên | chọn: Tất cả, Chưa giao, từng nhân viên CSKH đang hoạt động; thêm người đã khóa mà còn giữ phiếu chưa xong, ghi "(đã khóa)", để Quản lý tìm và giao lại (sửa 23/12) | Tất cả | `tickets.AssignedAgentId` |
  | 5 | Khoảng ngày lập | hai ô ngày "Từ ngày", "Đến ngày" | trống | `tickets.CreatedAt` trong [từ 00:00, đến 23:59] |
  | 6 | Từ khóa | ô chữ: mã phiếu, tiêu đề, tên, SĐT hoặc email khách; tiêu đề và tên không phân biệt hoa thường, dấu (sửa 23/12) | trống | `Id`, `Title`; khách qua `ICustomerDirectory.FindIds` |
  | 7 | Chỉ phiếu trễ SLA | ô đánh dấu | bỏ trống | định nghĩa trễ ở Q3: phiếu Mới, Đang xử lý có bây giờ > hạn; phiếu Đã giải quyết, Đã đóng có lần giải quyết gần nhất > hạn |

  "Xóa lọc" là liên kết về `/frm103_nv_ticket_search` (mọi ô về mặc định, trang 1). Kiểm tra ở trang: "Đến ngày" trước "Từ ngày" → lỗi cạnh ô "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.".
- **Bảng phiếu ↔ BM1:** Mã (Số phiếu; liên kết sang `frm104`) · Ngày lập (Ngày giờ nhận, ẩn mặc định) · Loại (ẩn mặc định) · Khách + nhãn hạng (Khách hàng) · Phòng (ẩn mặc định) · Tiêu đề · Ưu tiên (Mức độ; mức đã nâng theo hạng, Q3; không có dòng phụ "nâng từ …" vì `tickets` chỉ lưu mức sau khi nâng, chốt 05/12 ở P3-M9) · Trạng thái (nhãn) · Người xử lý (Người được giao; "Chưa giao") · Hạn SLA (nhãn "Còn 3 giờ" / "Còn 40 phút" khi dưới 4 giờ / "Quá hạn 2 giờ" / "Đạt SLA" / "Trễ 2 giờ 4 phút", dòng phụ là hạn `dd/MM/yyyy HH:mm`) · Thao tác (nút "Phân công").
  - Cột sắp xếp được (danh sách cho phép): Mã, Ngày lập, Ưu tiên, Trạng thái, Hạn SLA (khóa `id`, `created`, `priority`, `state`, `due`); mặc định Ngày lập giảm dần. Khách, tiêu đề không sắp xếp.
  - Dòng đếm ở chân bảng: "Dòng 1–10 / 40, 13 phiếu trễ SLA". Nút "Cột" ở cuối thanh lọc.
  - Bảng rỗng: "Không có phiếu nào khớp bộ lọc. Bấm "Xóa lọc" để xem tất cả phiếu."
- **Modal "Phân công phiếu yêu cầu 12"** (mở từ nút "Phân công" trên dòng phiếu Mới hoặc Đang xử lý):
  - Đầu modal: loại phiếu, bộ phận xử lý, người đang được giao (nếu có).
  - Ô `Input.AgentId` "Giao cho": dòng đầu "Tự động: người ít phiếu nhất của bộ phận xử lý loại phiếu này" (Q2; trang thật không đoán trước tên người sẽ nhận, vì chọn người là việc của `Department.PickAssignee` lúc lưu; loại phiếu và người đang giữ ghi ở tiêu đề modal); các dòng sau là nhân viên CSKH đang hoạt động của mọi bộ phận, ghi "họ tên · bộ phận · đang giữ n/5"; người đã giữ 5 phiếu vẫn hiện nhưng không chọn được, ghi "đủ 5 phiếu".
  - "Thực hiện" / "Hủy bỏ". Lỗi từ server (ví dụ người được chọn vừa đủ 5 phiếu do người khác vừa giao) thì mở lại modal kèm lỗi.
- **Nút ↔ vai trò:** "Phân công": Quản lý, Admin; Lễ tân và CSKH không thấy nút này. Phiếu Đã giải quyết, Đã đóng không có nút "Phân công" (Q2 chỉ phân công phiếu Mới, Đang xử lý). "Lập phiếu yêu cầu" (đầu trang): mọi vai trò.
- **Thông báo lỗi:** "Bạn không có quyền phân công phiếu yêu cầu." (gửi request thẳng); "Nhân viên Trần Văn Bình đang giữ 5 phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa 5 phiếu."; "Bộ phận Kỹ thuật không còn nhân viên nào nhận thêm được phiếu yêu cầu."; "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể phân công.".
- **Handler → Service:**
  - `OnGet` → `TicketService.Search(actor, filter, page)`: một truy vấn có `LIMIT/OFFSET` trên `tickets`, rồi một lời gọi `ICustomerDirectory.GetSummaries` lấy tên, hạng của các khách trên trang và một lời gọi `IStayLookup.GetRoomNumbers` lấy số phòng của các phiếu có phòng: ba truy vấn cho cả trang.
  - `OnPostAssign(ticketId)`: `Input.AgentId` trống (chọn "Tự động") → `AutoAssign(actor, ticketId)`; có giá trị → `AssignManually(actor, ticketId, agentId)`. Toast "Đã giao phiếu yêu cầu 12 cho Trần Văn Bình.".
- **Tổng tính động:** số dòng khớp lọc, số phiếu trễ hoặc quá hạn; nhãn hạn SLA tính lúc tải trang theo `IClock`.
- **Khác bản mẫu:** bản mẫu có 6 bộ lọc (thiếu khoảng ngày lập) và lọc ngay khi đổi ô; trang thật có đủ 7 bộ lọc và nút "Lọc". Bản mẫu có nút "Phân công tự động" ở đầu trang (giao mọi phiếu Mới một lượt) và phân công ở `frm104`; trang thật phân công từng phiếu ở đây hoặc ở `frm104`, "Tự động" là một lựa chọn trong modal, vì `AutoAssign(actor, ticketId)` làm trên một phiếu, mỗi lần là một giao dịch, và BM1 ghi "Người được giao" ở `frm103`.

### 3.6 frm104_nv_ticket_process – Xử lý phiếu yêu cầu (Master-Detail)
- **Nút BFD / UC / loại:** F3.2 (F3.2.1–F3.2.5) / UC04 (đặc tả `03-use-case.md` mục 5.1) / nghiệp vụ, Master-Detail: phiếu (Master) → nhật ký xử lý (Detail). Biểu mẫu BM2.
- **Đường dẫn:** `/frm104_nv_ticket_process?id=12`. Không có `?id=` (bấm menu) thì hiện danh sách việc của người dùng, lấy từ `TicketService.GetTodoList(actor)` như trang chủ (sửa 23/12): Quản lý, Admin có ba tab Chờ đóng, Chưa phân công, Quá hạn; CSKH có tab Phiếu của tôi. Tab đầu tiên có phiếu được mở sẵn. Cột: Mã · Khách, dưới là hạng · Tiêu đề · Trạng thái · Người xử lý · Hạn SLA · nút "Mở phiếu".

| CSKH được giao, phiếu Đang xử lý | Quản lý, phiếu Đã giải quyết | Tab Nhật ký |
|---|---|---|
| ![frm104 xử lý](giao-dien/frm104-xu-ly.png) | ![frm104 đóng, mở lại](giao-dien/frm104-dong-mo-lai.png) | ![frm104 nhật ký](giao-dien/frm104-nhat-ky.png) |

- **Đầu trang (Master, ↔ BM1 và đầu BM2):** link "‹ Tra cứu & phân công"; khung đầu trang: tiêu đề phiếu và nhãn trạng thái, dòng "Phiếu n, loại, lập lúc …", các nút bên phải; lưới thông tin: Khách (+ nhãn hạng), Số điện thoại, Phòng, Người xử lý, Ưu tiên (mức đã nâng; không có dòng phụ "nâng từ …", xem mục 3.5), Hạn xử lý (nhãn SLA + thời điểm). Ngay dưới khung là một dòng ghi chú: phiếu đang chờ ai, hoặc vì sao nút bị mờ.
- **Số liệu tính động, không lưu:** số bước xử lý (số dòng nhật ký) ở tên tab "Nhật ký (n)"; thời gian xử lý (giờ, từ lúc lập tới lần giải quyết gần nhất, một chữ số thập phân) ở dòng "Giải quyết lúc …, sau … giờ"; hạn SLA còn lại / quá hạn ở lưới thông tin.
- **Ba tab:**
  - **Nội dung xử lý:** nội dung khách phản ánh; "Cách giải quyết" và "Giải quyết lúc" khi đã giải quyết. Phiếu được mở lại hiện thêm lý do mở lại và lần giải quyết trước.
  - **Nhật ký (n) (Detail, ↔ dòng BM2):** Thời điểm (`ticket_logs.At`) · Người thực hiện (`EmployeeId` → họ tên) · Thao tác (`Action`: Lập phiếu, Phân công, Bắt đầu, Giải quyết, Đóng, Mở lại) · Trạng thái trước → sau (`FromState`, `ToState`) · Ghi chú (`Note`). Mới nhất ở trên.
  - **Khách hàng:** phòng đang ở, hệ số SLA và số bậc nâng ưu tiên của hạng (lấy qua `ICustomerDirectory`, `IStayLookup`); nút "Mở hồ sơ khách" sang `frm201_dm_customer?id=`.
- **Nút theo trạng thái và vai trò:**

  | Trạng thái | Nút | Ai thấy nút | Nút mờ khi |
  |---|---|---|---|
  | Mới, Đang xử lý | Phân công (mở modal như mục 3.5) | Quản lý, Admin | – |
  | Mới | Bắt đầu xử lý | người được giao, Admin | phiếu chưa phân công (chỉ gặp ở Admin) |
  | Đang xử lý | Giải quyết phiếu (mở modal) | người được giao, Admin | – |
  | Đã giải quyết | Đóng phiếu (mở modal) | Quản lý, Admin | – |
  | | Mở lại (mở modal) | Quản lý, Admin | đã quá `ReopenDays` |
  | Đã đóng | không có nút | – | – |

  Dòng ghi chú dưới khung đầu trang theo trạng thái:
  - Mới, chưa giao: Quản lý, Admin thấy "Phiếu chưa được phân công; bấm "Phân công" để giao cho nhân viên."; vai trò khác thấy "Phiếu chưa được phân công; Quản lý sẽ giao cho nhân viên xử lý.".
  - Mới, Đang xử lý, người xem không xử lý được: "{họ tên} đang giữ phiếu và sẽ xử lý.".
  - Đã giải quyết: Quản lý, Admin thấy "Mở lại được đến 17/11/2026 10:00." hoặc "Đã quá 7 ngày sau khi giải quyết (hạn 17/11/2026 10:00) nên không mở lại được. Khách phản ánh lại thì lập phiếu mới."; vai trò khác thấy "Đã giải quyết, chờ Quản lý đóng phiếu.".
  - Đã đóng: "Phiếu đã đóng, không thay đổi được nữa.".

  Admin bấm được cả trên phiếu giao cho người khác (giám sát can thiệp); nhật ký ghi tên Admin.
- **Modal "Giải quyết phiếu yêu cầu 12"** (UC04 luồng B): ô `Input.Note` "Cách giải quyết" (bắt buộc, ghi vào "Kết quả cuối cùng" của BM2). Trống hoặc chỉ có khoảng trắng → lỗi cạnh ô "Cần nhập ghi chú cách giải quyết.", modal giữ nguyên.
- **Modal "Đóng phiếu yêu cầu 12?"** (UC04 luồng C, L2): câu "Khách Trần Minh Đức sẽ được cộng 50 điểm thiện chí." (khiếu nại 50, loại khác 10, lấy từ `SupportTicket.GoodwillPoints`); "Thực hiện" / "Hủy bỏ".
- **Modal "Mở lại phiếu yêu cầu 12?"** (UC04 luồng D, Q1, Q2):
  - `Input.Note` "Lý do mở lại": không bắt buộc, ghi vào nhật ký.
  - `Input.AgentId` "Giao cho": bắt buộc, mặc định là người đang được giao; danh sách nhân viên CSKH đang hoạt động, mỗi dòng "họ tên · bộ phận · đang giữ n/5". Người đã giữ 5 phiếu vẫn hiện nhưng không chọn được, ghi "đủ 5 phiếu" (lớp chặn ở trang của Q2; service vẫn kiểm).
  - Dòng nhắc: "Mở lại được đến 17/11/2026 10:00. Phiếu quay về Đang xử lý và tính vào số phiếu đang giữ của người được giao."
  - Server báo lỗi E8 (người được chọn đủ 5 phiếu) thì mở lại modal kèm lỗi để Quản lý chọn người khác (luồng D1a).
- **Kiểm tra ở trang:** ghi chú giải quyết không trống (sau khi cắt khoảng trắng); ô "Giao cho" của modal mở lại đã chọn.
- **Thông báo:** thành công (toast): "Đã bắt đầu xử lý phiếu yêu cầu 12.", "Đã giải quyết phiếu yêu cầu 12; chờ Quản lý đóng.", "Đã đóng phiếu yêu cầu 12; khách được cộng 50 điểm thiện chí.", "Đã mở lại phiếu yêu cầu 12.". Lỗi: E1–E10 ở `03-use-case.md` mục 5.1, ví dụ "Phiếu yêu cầu 12 đang ở trạng thái Đang xử lý, không thể đóng.", "Phiếu yêu cầu 12 chỉ mở lại được trong 7 ngày sau khi giải quyết (đến 17/11/2026 10:00).", "Không tìm thấy phiếu yêu cầu 99.".
- **Handler → Service:** `OnGet(id)` → `TicketService.GetDetail(actor, id)` (phiếu, nhật ký, khách qua `ICustomerDirectory`, phòng qua `IStayLookup`, danh sách CSKH kèm số phiếu đang giữ cho ô "Giao cho"); `OnPostStart(id)` → `Start`; `OnPostResolve(id)` → `Resolve(actor, id, note)`; `OnPostClose(id)` → `Close` (L2: đóng + nhật ký + observer của TV2 trong một giao dịch); `OnPostReopen(id)` → `Reopen(actor, id, agentId, reason)`; `OnPostAssign(id)` → `AutoAssign` hoặc `AssignManually` như mục 3.5. Mọi handler bọc `ErrorHandler.Run`; xong thì chuyển lại `?id=` (Post/Redirect/Get) để bấm F5 không gửi lại.
- **Tổng tính động:** số bước, thời gian xử lý, hạn SLA còn lại; tính khi tải trang.
- **Khác bản mẫu:**
  - Bản mẫu có ô "Giao cho" + nút "Phân công" ở tab Xử lý khi phiếu Mới; trang thật phân công bằng modal, ở `frm103` (UC03) hoặc ngay trên đầu trang này.
  - "Giải quyết" của bản mẫu nhập ghi chú ngay trên tab; trang thật dùng modal (UC04 luồng B).
  - "Mở lại" của bản mẫu không có modal và xóa thời điểm giải quyết; trang thật có modal lý do + "Giao cho" và giữ ghi chú, thời điểm giải quyết cũ tới lần giải quyết sau (Q1).
  - Tab Khách hàng của bản mẫu có "Số dư điểm"; trang thật bỏ, vì `ICustomerDirectory` không trả số dư (xem ở `frm201`).
  - Bản mẫu đặt số bước, thời gian xử lý ở đầu tab Nhật ký; trang thật ghi số bước ở tên tab, thời gian xử lý ở tab Nội dung xử lý.

### 3.7 frm105_nv_survey – Phiếu khảo sát (Master-Detail)
- **Nút BFD / UC / loại:** F4.1 (F4.1.2–F4.1.5; F4.1.1 chạy tự động lúc trả phòng) / UC05 (đặc tả `03-use-case.md` mục 5.2) / nghiệp vụ, Master-Detail: phiếu khảo sát (Master) → điểm từng tiêu chí (Detail). Biểu mẫu BM3.
- **Đường dẫn:** `/frm105_nv_survey?status=&q=&from=&to=` (danh sách), `/frm105_nv_survey?id=7` (chi tiết).

| Danh sách phiếu | Chấm điểm phiếu Chờ |
|---|---|
| ![frm105 danh sách](giao-dien/frm105-list.png) | ![frm105 chi tiết](giao-dien/frm105-detail.png) |

- **Thanh lọc:** Trạng thái (ô chọn Tất cả / Chờ / Đã khảo sát, mặc định Chờ) · Tên khách (không phân biệt hoa thường, dấu; sửa 23/12) · Khoảng ngày trả phòng (Từ–Đến) · "Lọc", "Xóa lọc". Dòng nhắc: "Phiếu Chờ được tạo tự động khi khách trả phòng. "Đã khảo sát" và "Tất cả" mặc định lấy 30 ngày trả phòng gần nhất."
- **Bảng phiếu ↔ BM3:** Mã phiếu (Số phiếu; liên kết) · Khách (Họ tên khách) · Phòng · Ngày trả phòng (Ngày trả; lúc trả phòng thật, `surveys.CreatedAt`, bộ lọc và sắp xếp cũng theo giá trị này; đầu trang chi tiết ghi thêm ngày đã đặt) · Số ngày đã chờ (ô mới: bây giờ − ngày tạo phiếu, chỉ phiếu Chờ) · Trạng thái (nhãn Chờ / Đã khảo sát) · Điểm TB (phiếu Đã khảo sát, một chữ số thập phân). Mặc định sắp xếp ngày trả phòng giảm dần. Khách, phòng, ngày trả lấy một lần cho cả trang qua `IStayLookup` (hàm theo lô chốt ở M6). Bảng rỗng: "Chưa có phiếu khảo sát khớp bộ lọc. Phiếu được tạo tự động khi khách trả phòng; bấm "Xóa lọc" để xem phiếu Chờ."
- **Trang chi tiết (sửa 23/12, bỏ hai tab):** link "‹ Phiếu khảo sát"; khung đầu trang có "Khảo sát của {tên khách}", nhãn trạng thái, dòng "Phiếu n, đặt phòng m, trả phòng …" và lưới thông tin lưu trú: hạng khách, điện thoại, phòng, ngày nhận, ngày trả đã đặt, số đêm (lấy qua `IStayLookup`, `ICustomerDirectory`; `surveys` chỉ có `BookingId`). Bên dưới:
  - **Điểm tiêu chí (Detail):** mỗi tiêu chí đang dùng (`survey_criteria.IsActive`) một dòng: tên tiêu chí, nhóm 5 nút chọn 1–5 (`Input.Scores[criterionId]`, nhóm radio có nhãn là tên tiêu chí), cuối thẻ là ô `Input.Comment` "Ý kiến khác" (không bắt buộc).
  - **Thẻ bên phải:** "Điểm trung bình" dạng `4,2 / 5` tính ngay khi chọn điểm, "Đã chấm n trên 5 tiêu chí", nút "Lưu khảo sát".
  - Phiếu Đã khảo sát: chỉ đọc (thanh điểm từng tiêu chí, điểm TB, người ghi, thời điểm ghi, ý kiến); không có nút lưu.
- **Kiểm tra ở trang:** mỗi tiêu chí phải chọn đúng một điểm; tiêu chí chưa chấm có lỗi cạnh nhóm nút và con trỏ nhảy tới tiêu chí chưa chấm đầu tiên.
- **Kiểm tra ở Domain** (`SatisfactionSurvey.Complete`, Q5): "Chưa chấm điểm tiêu chí: Ăn uống, Giá trị so với giá tiền."; "Điểm tiêu chí "Sạch sẽ" phải từ 1 đến 5."; "Tiêu chí 9 không còn dùng trong phiếu khảo sát."; "Tiêu chí "Sạch sẽ" được chấm hai lần." (`ValidationException`); "Phiếu khảo sát 7 đã được ghi ngày 20/11/2026, không ghi lại được."; "Không tìm thấy phiếu khảo sát 99." (`BusinessRuleException`).
- **Nút ↔ vai trò:** "Lưu khảo sát": mọi vai trò (Q6 không chặn); không có nút bị khóa theo vai trò.
- **Handler → Service:** `OnGet` → `SurveyService.GetPending(actor, filter)` (danh sách) hoặc `GetDetail(actor, id)` (chi tiết phiếu kèm tiêu chí đang dùng, `?id=`); `OnPostComplete(id)` → `Complete(actor, id, answers, comment)`; toast "Đã ghi phiếu khảo sát 7, điểm trung bình 4,2." rồi về danh sách (phiếu rời khỏi danh sách Chờ).
- **Tổng tính động:** điểm TB (tính ở trình duyệt khi chọn điểm; khi đọc phiếu đã ghi thì server tính từ `survey_answers`), "Đã chấm n trên 5 tiêu chí", "Số ngày đã chờ".
- **Khác bản mẫu:** bản mẫu chỉ lọc theo trạng thái, thiếu lọc tên khách, khoảng ngày trả phòng và cột "Số ngày đã chờ"; lỗi chưa chấm hiện một dòng dưới cùng, trang thật hiện cạnh từng tiêu chí.

### 3.8 frm106_bc_customer_care – Báo cáo CSKH (R1, R2)
- **Nút BFD / UC / loại:** F4.2 (F4.2.1–F4.2.3) / UC06 / báo cáo.
- **Đường dẫn:** `/frm106_bc_customer_care?from=&to=`.

![frm106, vai trò Quản lý](giao-dien/frm106.png)

- **Thanh lọc:** khoảng ngày lập phiếu "Từ ngày" – "Đến ngày" (mặc định từ ngày 1 của tháng trước tới hôm nay) · "Lọc", "Xóa lọc". Kiểm tra ở trang: "Đến ngày" trước "Từ ngày" → lỗi cạnh ô "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.".
- **R1 – Hiệu suất nhân viên CSKH** (bảng dùng chung, dòng tổng):

  | Cột | Cách tính (phiếu lập trong khoảng lọc) |
  |---|---|
  | Nhân viên · Phòng ban | nhân viên CSKH, kể cả người đã khóa nếu có phiếu trong khoảng |
  | Được giao | số phiếu đang giao cho người này (`AssignedAgentId`), mọi trạng thái |
  | Đã giải quyết | số phiếu Đã giải quyết hoặc Đã đóng |
  | Giờ xử lý TB | trung bình (lần giải quyết gần nhất − lúc lập) của các phiếu đã giải quyết, giờ, một chữ số thập phân; không có thì "—" |
  | Trễ SLA | số phiếu trễ theo định nghĩa Q3 (như bộ lọc 7 của frm103) |

- **R2 – Phiếu yêu cầu và SLA theo loại, tháng, hạng khách:** ba bảng nhóm, mỗi bảng có dòng tổng, và một biểu đồ. Định nghĩa từng cột và bảng tính tay ở `10-kiem-thu.md` mục 4.
  - **Theo loại:** Loại · Số phiếu · Giải quyết đúng hạn · Giải quyết trễ · Đang mở, còn hạn · Đang mở, quá hạn · Trễ SLA · Tỷ lệ trễ (`0.0%`).
  - **Theo tháng** (tháng của ngày lập, `MM/yyyy`): Tháng · Số phiếu · Trễ SLA · Tỷ lệ trễ.
  - **Theo hạng khách:** Hạng (nhãn) · Số phiếu · Trễ SLA · Tỷ lệ trễ. Hạng là hạng hiện tại của khách, lấy theo lô qua `ICustomerDirectory` (một lời gọi cho mọi khách trong kết quả).
  - **Biểu đồ** (Chart.js, hàm vẽ dùng chung của TV2; nằm bên trái, bảng theo tháng và bảng theo hạng xếp chồng bên phải, sửa 23/12): cột chồng theo loại phiếu, 4 phần Đúng hạn / Trễ / Đang mở còn hạn / Đang mở quá hạn; chú thích bằng chữ dưới biểu đồ, không chỉ dựa vào màu.
  - Dòng tổng tính trên toàn bộ kết quả lọc; tỷ lệ trễ ở dòng tổng = tổng trễ / tổng phiếu, không phải trung bình các dòng.
- **Xuất Excel:** nút "Xuất Excel hiệu suất" (R1), "Xuất Excel SLA" (R2) → trình duyệt tải file `.xlsx` (tiêu đề báo cáo, khoảng ngày lọc, ngày xuất, dòng tổng; tiền và số căn phải). File R2 có 3 trang tính ứng với 3 bảng.
- **Nút ↔ vai trò:** trang và hai nút xuất: Quản lý, Admin. Lễ tân, CSKH không mở trang; gửi request thẳng thì "Bạn không có quyền xem báo cáo.".
- **Handler → Service:** `OnGet` → `CustomerCareReportService.GetAgentPerformance(actor, from, to)` (R1), `GetTicketSla(actor, from, to)` (R2; một truy vấn `GROUP BY` loại, tháng lập, khách trên `tickets`, service gộp thành ba bảng, cộng một lời gọi `ICustomerDirectory` cho hạng; đổi 06/12, `PROGRESS.md` mục 8); `OnGetExportR1`, `OnGetExportR2` → cùng hàm trên → `IReportExporter.Export(tables, output)` (TV2 cài `ExcelReportExporter`): R1 một bảng, R2 ba bảng thành ba trang tính, `Subtitle` ghi khoảng ngày lọc; trang ghi vào `MemoryStream` rồi trả file `.xlsx` cho trình duyệt tải về, không ghi file tạm (hợp đồng M6, `07-thiet-ke-lop.md` mục 6.3).
- **Tổng tính động:** mọi số tính khi tải trang theo khoảng lọc và `IClock` (phiếu đang mở quá hạn phụ thuộc thời điểm xem).
- **Khác bản mẫu:** bản mẫu không có bộ lọc khoảng ngày và bảng theo tháng; bảng theo hạng hiện "Đạt SLA %" thay vì "Trễ SLA", "Tỷ lệ trễ". Dòng phụ "không tính phiếu đã hủy" của bản mẫu sai (phiếu yêu cầu không có trạng thái hủy); trang thật ghi "theo ngày lập phiếu trong khoảng lọc".

## 4. Trang phân hệ quan hệ khách hàng (frm201–frm208) [TV2]

Ảnh ở mục 4.3–4.10 chụp ngày 27/12/2026 trên Chrome, cửa sổ 1440 × 960, bằng tài khoản Admin với dữ liệu mẫu của bản `9e6a320`. Quyền của các vai trò khác ghi ở mục 4.2.

### 4.1 Tổng hợp

| Trang | Nút BFD | UC | Biểu mẫu | Loại | Master → Detail | Service |
|---|---|---|---|---|---|---|
| `frm201_dm_customer` | F5.1, F5.2 | UC07 | BM4 | danh mục | khách → lưu trú, tương tác, giao dịch điểm, phiếu yêu cầu | `CustomerService` |
| `frm202_dm_room` | F6.1 | UC08 | – | danh mục | loại phòng → phòng | `StayService` |
| `frm203_nv_stay` | F6.2, F6.3.3, F6.3.4 | UC08 | BM5 | nghiệp vụ | đặt phòng → lượt dùng dịch vụ | `StayService`, `HotelServiceService` |
| `frm204_dm_reward` | F7.1 | UC09 | – | danh mục | – | `LoyaltyService` |
| `frm205_nv_loyalty` | F7.2 | UC09 | BM6 | nghiệp vụ | khách → giao dịch điểm, lượt đổi | `LoyaltyService` |
| `frm206_nv_campaign` | F8.1 | UC10 | BM7 | nghiệp vụ | chương trình → khách nhận | `CampaignService` |
| `frm207_bc_customer_360` | F8.2 | UC11 | – | báo cáo | – | `CustomerReportService`, `DashboardService` |
| `frm208_dm_service` | F6.3.1, F6.3.2 | UC08 | – | danh mục | – | `HotelServiceService` |

Phân hệ có 8 trang. Năm trang có Master-Detail (frm201, frm202, frm203, frm205, frm206). Trong 4 trang danh mục (frm201, frm202, frm204, frm208), frm204 và frm208 là danh mục một bảng.

### 4.2 Quyền theo vai trò

| Trang | Admin | Quản lý | Lễ tân | CSKH |
|---|---|---|---|---|
| frm201 | sửa, xóa | sửa, xóa | sửa | chỉ xem |
| frm202 | sửa | xem | xem | xem |
| frm203 | thao tác | thao tác | thao tác | không mở |
| frm204 | sửa | xem | xem | xem |
| frm205 | đổi, hủy | đổi, hủy | đổi, hủy | không mở |
| frm206 | tạo, ghi phản hồi | tạo, ghi phản hồi | ghi phản hồi | ghi phản hồi |
| frm207 | xem, xuất | xem, xuất | không mở | không mở |
| frm208 | thêm, sửa, ngừng cung cấp | chỉ xem | chỉ xem | chỉ xem |

Ô "không mở": thanh bên không hiện trang đó cho vai trò này; gõ thẳng đường dẫn thì service vẫn chặn (Q6). Nút không được phép thì ẩn theo quy ước ở mục 1.

### 4.3 frm201_dm_customer – Hồ sơ khách 360 (Master-Detail)

![frm201 – Danh sách khách và bộ lọc](giao-dien/frm201-list.png)

![frm201 – Hồ sơ khách 360 và lịch sử lưu trú](giao-dien/frm201-detail.png)

- **Nút BFD / UC / loại:** F5.1, F5.2 / UC07 / danh mục, Master-Detail.
- **Đường dẫn:** `/frm201_dm_customer` (danh sách), `/frm201_dm_customer?id=…` (chi tiết).
- **Bố cục:**
```
Danh sách
┌ Lọc [Từ khóa] [Hạng] [Quốc tịch] [☐ Đồng ý ưu đãi]      (Lọc) (Xóa lọc) (Cột ▾) ┐
│ (Thêm khách)                                                                    │
│ Bảng khách                                                                      │
└ ‹ 1 2 3 ›                                                                       ┘
Chi tiết ?id=
┌ ‹ Danh sách khách                                (Ghi tương tác) (Sửa) (Xóa) ┐
│ Thẻ khách: Họ tên · hạng · SĐT · email · giấy tờ · quốc tịch · ngày sinh        │
│ [Số lần ở] [Tổng chi tiêu (đ)] [Điểm đã tích] [Điểm còn dùng được] [Phiếu yêu cầu]        │
│ [ Lưu trú | Tương tác | Sổ điểm | Phiếu yêu cầu ]                               │
└ Bảng của tab đang chọn                                                          ┘
```
- **Lọc:** từ khóa (tên có dấu hoặc không dấu, SĐT, email, giấy tờ), hạng (Tất cả + 4 hạng), quốc tịch, chỉ khách đồng ý ưu đãi.
- **Bảng khách:** Mã KH · Họ tên (liên kết, sửa 08/12: mắt tìm theo tên, và cột mã có thể ẩn) · SĐT · Email · Quốc tịch · Hạng · Đồng ý ưu đãi. Mỗi cột ↔ một ô của BM4 (`01-khao-sat.md` mục 4.2).
- **Modal thêm/sửa (BM4):** `Input.FullName`, `Input.Phone`, `Input.Email`, `Input.IdentityNumber`, `Input.Nationality`, `Input.DateOfBirth` (không bắt buộc), `Input.MarketingConsent`, `Input.Notes`. Modal xóa hỏi "Xóa khách …?".
- **Modal ghi tương tác (F5.2.5):** `InteractionForm.Channel` (Tại quầy, Điện thoại, Email; không có kênh Hệ thống), `InteractionForm.Summary` (bắt buộc). Thời điểm lấy từ `IClock`, nhân viên là người đang đăng nhập.
- **Kiểm tra nhập liệu** gồm các ô bắt buộc, SĐT 10 chữ số và ngày sinh không sau hôm nay. Chọn Việt Nam để nhập CCCD 12 chữ số. Quốc tịch khác dùng hộ chiếu 6–9 chữ cái Latin không dấu hoặc chữ số. Khi sửa, danh sách giữ cả quốc tịch cũ ngoài danh mục.
- **Tab (trang chi tiết):**
  - Lưu trú: Mã ĐP · Phòng · Ngày ở · Số đêm · Giá/đêm (đ) · Thành tiền (đ) · Trạng thái.
  - Tương tác: Thời điểm · Kênh · Nội dung · Nhân viên · Phiếu yêu cầu.
  - Sổ điểm: Ngày · Lý do · Điểm (+/−) · Liên kết (mã booking, phiếu hoặc lượt đổi).
  - Phiếu yêu cầu (mới nhất trước): Mã phiếu · Ngày lập · Loại · Tiêu đề · Trạng thái.
- **Tổng tính động:** số lần ở (booking Đã trả phòng), tổng chi tiêu (thành tiền các booking Đã trả phòng), điểm đã tích, số dư, số phiếu yêu cầu (đếm từ danh sách phiếu).
- **Nút ↔ vai trò:** Thêm, Sửa, Ghi tương tác: Admin, Quản lý, Lễ tân; Xóa: Admin, Quản lý; CSKH chỉ xem.
- **Handler → Service:** `OnGet` → `CustomerService.Search` (danh sách), `GetProfile` (chi tiết, F5.2; lấy phiếu qua `ITicketQuery.GetCustomerTickets`); `OnPostCreate`, `OnPostUpdate`, `OnPostDelete` → `Create`, `Update`, `Delete` (F5.1); `OnPostAddInteraction` → `AddInteraction` (F5.2.5).
- **Đã chốt (29/11):** (a) tab Phiếu yêu cầu lấy qua `ITicketQuery.GetCustomerTickets`; (b) cột "Nhân viên" lấy tên qua `IEmployeeDirectory.GetNames` (`07-thiet-ke-lop.md` mục 6.2; cả hai ghi ở biên bản M6, PR #15); (c) ghi tương tác dùng chung quyền sửa hồ sơ (Admin, Quản lý, Lễ tân), không đổi ma trận quyền: CSKH liên hệ khách qua phiếu yêu cầu, và việc đó được ghi tự động khi đóng phiếu.

### 4.4 frm202_dm_room – Loại phòng và phòng (Master-Detail)

![frm202 – Sơ đồ phòng và danh sách loại phòng](giao-dien/frm202-list.png)

![frm202 – Các phòng của loại Tiêu chuẩn](giao-dien/frm202-detail.png)

- **Nút BFD / UC / loại:** F6.1 / UC08 (mở rộng) / danh mục, Master-Detail.
- **Đường dẫn:** `/frm202_dm_room` (loại phòng), `/frm202_dm_room?id=…` (phòng của một loại).
- **Bố cục:**
```
Danh sách:  Sơ đồ phòng hôm nay: mỗi tầng một hàng, mỗi phòng một ô (số phòng, trạng thái, "trả dd/MM" hoặc "đến dd/MM")
            (Thêm loại phòng)   Bảng loại phòng … mỗi dòng (Sửa)
Chi tiết:   ‹ Loại phòng        Thẻ loại phòng: tên · giá/đêm · sức chứa · số phòng
            (Thêm phòng)        Bảng phòng của loại … mỗi dòng (Sửa)
```
- **Sơ đồ phòng (thêm 07/12):** đầu trang danh sách, cả khách sạn trên một màn hình. Tầng cao nhất ở trên, như tòa nhà. Mỗi ô là một nút: số phòng, trạng thái (Trống, Đang ở, Đã đặt; chữ luôn ghi rõ, màu chỉ nhắc lại) và một dòng ngày ("trả dd/MM" với phòng đang ở, "đến dd/MM" với phòng đã đặt). Hộp thông tin hiện loại phòng và trạng thái. Nếu có đặt phòng, hộp hiện thêm khách, ngày đến và đi, số đêm và liên kết xem đặt phòng cho người có quyền. Phần chú thích đếm số phòng theo trạng thái.
- **Quá hạn và thao tác trên ô (sửa 08/12):** khách Đang ở mà ngày trả trước hôm nay thì ô ghi "Quá hạn", tô đỏ (`RoomMapRow.IsOverdue`); chú thích đếm riêng, nên tổng các mục bằng số phòng. Với người được thao tác đặt phòng (Admin, Quản lý, Lễ tân): ô Đang ở hay Quá hạn mở modal "Trả phòng 402 · khách (02/12 → 04/12)?", ô Đã đặt đã tới ngày nhận (`IsArrivalDue`) mở "Nhận phòng …?"; "Thực hiện" gọi `StayService.CheckOut`/`CheckIn` như frm203 rồi quay về sơ đồ kèm toast. Ô Trống (sửa 08/12) là liên kết sang frm203 (`?room=`): trang mở sẵn cửa sổ "Đặt phòng" đã chọn phòng đó, ngày nhận hôm nay, ngày trả ngày mai; người dùng chỉ còn tìm khách. Các ô khác, và mọi ô với CSKH, mở cửa sổ chỉ đọc như trên.
- **Trạng thái một phòng hôm nay:** có booking Đang ở thì Đang ở; nếu không, có booking Đã đặt có ngày trả sau hôm nay (ngày đến sớm nhất, gồm cả khách đến muộn chưa nhận phòng) thì Đã đặt; còn lại Trống. Ô chỉ nêu một booking; chống trùng lịch vẫn do Q8 ở frm203.
- **Bảng loại phòng:** Tên loại (liên kết) · Giá/đêm (đ) · Sức chứa · Số phòng (tính).
- **Bảng phòng:** Số phòng · Tầng.
- **Modal:** loại phòng: `RoomTypeForm.Name`, `RoomTypeForm.PricePerNight`, `RoomTypeForm.Capacity`; phòng: `RoomForm.Number`, `RoomForm.Floor`. Dưới ô giá có dòng nhắc "Đổi giá chỉ áp dụng cho đặt phòng mới".
- **Kiểm tra ở trang:** tên, số phòng trống; giá/đêm, sức chứa, tầng phải > 0.
- **Tổng tính động:** số phòng của loại.
- **Nút ↔ vai trò:** thêm, sửa chỉ Admin; vai trò khác chỉ xem.
- **Handler → Service:** `OnGet` → `StayService.GetRoomTypes`, `GetRoomMap` (một câu JOIN, ngày lấy từ `IClock`); `OnPostSaveRoomType` → `SaveRoomType`; `OnPostSaveRoom` → `SaveRoom`; `OnPostCheckIn`, `OnPostCheckOut` (L3) → `CheckIn`, `CheckOut`.

### 4.5 frm203_nv_stay – Đặt phòng, nhận/trả phòng

![frm203 – Danh sách đặt phòng và thao tác theo trạng thái](giao-dien/frm203-list.png)

![frm203 – Hộp thoại đặt phòng](giao-dien/frm203-booking.png)

![frm203 – Đặt phòng 64 và các lượt sử dụng dịch vụ](giao-dien/frm203-detail.png)

- **Nút BFD / UC / loại:** F6.2 và F6.3 / UC08 / nghiệp vụ, Master-Detail.
- **Bố cục:**
```
┌ Lọc: [Từ ngày]–[Đến ngày] [Trạng thái] [Khách]          (Lọc) (Xóa lọc) (Cột ▾) ┐
│ (Đặt phòng)                                                                     │
│ [Tất cả] [Cần nhận phòng hôm nay] [Đang ở]                                      │
│ Bảng đặt phòng            … mỗi dòng chỉ các nút trạng thái cho phép            │
└ ‹ 1 2 3 ›                                                                       ┘
Modal Đặt phòng: 1. Khách  [Tìm theo tên/SĐT, gợi ý khi gõ] → thẻ khách (Đổi khách)
                 2. Phòng  [Ngày nhận] [Ngày trả]
                           [Phòng trống: 305 – Deluxe đôi – 1.250.000]
                           Số đêm × giá = tiền phòng dự kiến         (Thực hiện) (Hủy bỏ)
```
- **Lọc:** từ ngày, đến ngày (khoảng ngày lưu trú giao nhau), trạng thái, từ khóa khách. Nếu ngày kết thúc trước ngày bắt đầu, trang báo lỗi ngay dưới ô ngày kết thúc.
- **Xem nhanh (thêm 08/12):** tab “Tất cả” và hai tab lọc sẵn. "Cần nhận phòng hôm nay" = trạng thái "Đã đặt", từ ngày = đến ngày = hôm nay (gồm cả khách đến trễ chưa nhận). "Đang ở" = trạng thái "Đang ở", sắp theo ngày trả tăng dần (khách quá hạn lên đầu). Khách Đang ở đã quá ngày trả có nhãn đỏ "Quá hạn" cạnh ngày trả (`BookingRow.IsOverdue`). Tab đang xem được đánh dấu, xem nhanh không có dòng nào thì báo "Không có đặt phòng nào ở mục …", không bảo xóa lọc.
- **Bảng:** Mã ĐP · Khách · Phòng · Loại phòng · Ngày nhận · Ngày trả · Số đêm · Giá/đêm (đ) · Thành tiền (đ) · Trạng thái. Cột ↔ ô của BM5 (`01-khao-sat.md` mục 4.2); "Giá/đêm" là giá đã chốt. "Loại phòng", "Số đêm" và "Giá/đêm" ẩn mặc định (bật lại ở "Cột") để bảng vừa 1280px. Sắp xếp mặc định giữ mã mới nhất trước, để sau khi đặt phòng dòng đầu là đặt phòng vừa tạo.
- **Modal đặt phòng (BM5, sửa 07/12):** `Input.CustomerKeyword` gợi ý tối đa 8 khách khi gõ từ 2 ký tự (theo tên không cần dấu, SĐT, email, CCCD); không có ai thì báo "Không tìm thấy khách …" kèm liên kết sang hồ sơ khách. Chọn một gợi ý đặt `Input.CustomerId` và hiện thẻ khách có nút "Đổi khách". Đặt đủ `Input.CheckInDate`, `Input.CheckOutDate` thì ô `Input.RoomId` tự nạp phòng trống; chọn phòng hiện dòng "ngày → ngày: số đêm × giá = tiền phòng dự kiến" (`Room.PriceFor`, tính ở server). "Thực hiện" đặt phòng. Script `wwwroot/js/booking.js` chỉ hiển thị câu trả lời của server. Mở từ ô Trống của sơ đồ phòng frm202 (`?room=`, sửa 08/12) thì modal mở cùng trang, đã chọn phòng đó cho đêm nay (hôm nay → ngày mai); trang chuyển ngay về địa chỉ không có `?room=` (phòng đi qua `TempData`), nên F5, sắp xếp, phân trang không mở lại modal.
- **Kiểm tra ở trang:** chưa chọn khách hoặc phòng; ngày trả ≤ ngày nhận.
- **Thao tác theo dòng (sửa 08/12):** mỗi dòng chỉ hiện nút trạng thái cho phép (bảng 4.1 của `08-hanh-vi.md`): "Đã đặt" → "Nhận phòng", "Hủy" (modal "Hủy đặt phòng …?"); "Đang ở" → "Trả phòng"; "Đã trả phòng", "Đã hủy" không có nút. Không dùng nút khóa và dòng lý do ở bảng này: ba nút mỗi dòng, hai nút luôn khóa, làm bảng tràn 1366px. Service vẫn kiểm trạng thái.
- Trả phòng xong có toast "Đã trả phòng, cộng N điểm", kèm "Khách lên hạng …" nếu có.
- **Chi tiết lưu trú (thêm 07/12, F6.3):** mã đặt phòng trên bảng là liên kết tới `/frm203_nv_stay?id=…`. Trang chi tiết có `‹ Đặt phòng & lưu trú`, thẻ (khách, phòng, ngày nhận, ngày trả, số đêm, giá mỗi đêm, tiền phòng, trạng thái), bảng "Dịch vụ đã dùng" (thời điểm, dịch vụ, nhóm, số lượng, đơn giá, thành tiền) có dòng "Tổng dịch vụ", và nút "Ghi nhận dịch vụ". Nút mở modal `ServiceForm.ServiceId` (chỉ dịch vụ còn cung cấp), `ServiceForm.Quantity` (mặc định 1); chỉ bật khi booking "Đang ở", ngược lại khóa kèm dòng "Chỉ ghi nhận dịch vụ khi khách đang ở". Tiền dịch vụ chỉ hiện ở đây, không gộp vào thành tiền phòng hay hóa đơn trả phòng (Q14).
- **Ghi nhận dịch vụ** — `OnPostRecordService` gọi `HotelServiceService.RecordUsage`. Trang đọc các lượt qua `GetUsages`. Xem danh mục và quản lý giá tại `frm208_dm_service` (mục 4.10).
- **Nút ↔ vai trò:** mọi nút cho Admin, Quản lý, Lễ tân; CSKH không mở trang.
- **Handler → Service:** `OnGet` (lưới, hoặc chi tiết khi có `?id=`) → `StayService.Search`, `FindStay`, `HotelServiceService.GetUsages`, `GetCatalog`; `OnPostRecordService` → `HotelServiceService.RecordUsage`; `OnGetCustomers` → `SearchCustomers`, `OnGetFreeRooms` → `FindAvailableRooms` (trả JSON, kiểm quyền đặt phòng); `OnPostBook`, `OnPostCheckIn`, `OnPostCheckOut` (L3), `OnPostCancel` → `Book`, `CheckIn`, `CheckOut`, `Cancel`.

### 4.6 frm204_dm_reward – Danh mục quà

![frm204 – Danh mục quà và điều kiện đổi](giao-dien/frm204.png)

- **Nút BFD / UC / loại:** F7.1 / UC09 (mở rộng) / danh mục một bảng.
- **Bố cục:**
```
(Thêm quà)                                   (Cột ▾)
Bảng quà                         … mỗi dòng (Sửa)
```
- **Bảng:** Tên quà · Điểm quy đổi · Hạng tối thiểu · Số lượng còn · Trạng thái (nhãn "Còn áp dụng", "Hết quà" khi còn áp dụng mà số lượng 0, "Ngừng áp dụng"; sửa 08/12).
- **Modal thêm/sửa:** `Input.Name`, `Input.PointsCost`, `Input.MinTier`, `Input.Quantity`, `Input.IsActive`.
- **Kiểm tra ở trang:** tên trống; điểm quy đổi ≤ 0; số lượng < 0.
- **Nút ↔ vai trò:** thêm, sửa chỉ Admin.
- **Handler → Service:** `OnGet` → `LoyaltyService.GetRewards`; `OnPostSave` → `SaveReward`.

### 4.7 frm205_nv_loyalty – Sổ điểm và đổi quà (Master-Detail)

![frm205 – Sổ giao dịch và điểm còn dùng được](giao-dien/frm205-detail.png)

![frm205 – Quà đủ điều kiện đổi và lý do chưa thể đổi](giao-dien/frm205-redeem.png)

- **Nút BFD / UC / loại:** F7.2 / UC09 / nghiệp vụ, Master-Detail.
- **Đường dẫn:** `/frm205_nv_loyalty` (chọn khách), `/frm205_nv_loyalty?id=…` (sổ điểm của khách).
- **Bố cục:**
```
Danh sách:  Lọc [Từ khóa] (Lọc) (Xóa lọc)    Bảng khách
Chi tiết    ‹ Chọn khách     Tên · hạng · điểm còn dùng được · tiến độ lên hạng
            [ Sổ điểm | Đổi quà | Lượt đổi ]
            Bảng của tab đang chọn
Modal đổi quà: "Đổi quà …?  Số dư sau khi đổi: N"        (Thực hiện) (Hủy bỏ)
```
- **Bảng khách:** Mã KH (liên kết) · Họ tên · SĐT · Hạng.
- **Tab Sổ điểm:** Ngày · Lý do · Điểm (+/−) · Số dư sau giao dịch (lũy kế, tính trên toàn bộ sổ trước khi phân trang). Số dư hiện tại là số dư sau giao dịch mới nhất.
- **Tab Đổi quà** gồm tên quà, điểm quy đổi, hạng tối thiểu, số lượng còn và thao tác. Nếu chưa đổi được, vị trí nút hiển thị số điểm còn thiếu, hạng cần đạt hoặc thông báo hết quà. Thanh tiến độ tính từ mốc hạng hiện tại đến mốc kế tiếp và đầy ở hạng cao nhất.
- **Tab Lượt đổi:** Mã · Ngày · Quà · Điểm đã đổi · Trạng thái · (Hủy lượt đổi, modal xác nhận). Cột ↔ ô của BM6 (`01-khao-sat.md` mục 4.2); "Điểm đã đổi" là điểm đã chốt.
- **Kiểm tra ở trang:** yêu cầu đổi quà thiếu mã khách hoặc mã quà.
- **Tổng tính động:** số dư, số dư sau khi đổi, cột số dư lũy kế.
- **Nút ↔ vai trò:** đổi, hủy cho Admin, Quản lý, Lễ tân; CSKH không mở trang.
- **Handler → Service:** `OnGet` → `LoyaltyService.SearchCustomers` (danh sách), `LoyaltyService.GetLedger`, `GetRewards` (chi tiết); `OnPostRedeem` → `Redeem`; `OnPostCancelRedemption` → `CancelRedemption`.

### 4.8 frm206_nv_campaign – Chương trình chăm sóc (Master-Detail)

![frm206 – Danh sách chương trình chăm sóc](giao-dien/frm206-list.png)

![frm206 – Khách nhận ưu đãi và phản hồi](giao-dien/frm206-detail.png)

- **Nút BFD / UC / loại:** F8.1 / UC10 / nghiệp vụ, Master-Detail.
- **Đường dẫn:** `/frm206_nv_campaign` (danh sách), `/frm206_nv_campaign?id=…` (khách nhận).
- **Bố cục:**
```
Danh sách:  (Tạo chương trình)               Bảng chương trình
Chi tiết:   ‹ Chương trình    Thẻ: tên · ưu đãi · phân khúc · từ–đến · trạng thái
            [Số khách] [Số phản hồi] [Tỷ lệ phản hồi]
            Bảng khách nhận                  … mỗi dòng (Ghi phản hồi)
Modal Tạo:  Tên, Ưu đãi, Từ ngày, Đến ngày, [Phân khúc] [Kênh]  (Xem trước)
            N khách · loại X · loại Y                (Thực hiện) (Hủy bỏ)
```
- **Bảng chương trình:** Tên (liên kết) · Phân khúc · Từ ngày · Đến ngày · Số khách · Tỷ lệ phản hồi · Trạng thái (Đang chạy / Đã kết thúc).
- **Modal tạo (BM7 phần đầu):** `Input.Name`, `Input.Offer`, `Input.StartDate`, `Input.EndDate`, `Input.SegmentCode` (nạp từ các Strategy đã đăng ký), `Input.Channel`. Khung xem trước liệt kê tên và hạng từng khách, tổng số người nhận và số khách bị loại theo lý do. Đổi phân khúc hoặc ngày bắt đầu sẽ xóa kết quả cũ và khóa nút “Thực hiện” cho tới khi xem trước lại và có người nhận.
- **Bảng khách nhận:** Khách · SĐT · Kênh · Ngày gửi · Phản hồi · Ngày phản hồi · Người ghi. Cột ↔ dòng của BM7.
- **Ghi phản hồi:** modal chọn `Input.Response`. Chương trình đã kết thúc thì không hiện nút "Ghi phản hồi" (sửa 08/12, như frm203 chỉ hiện nút được phép); dòng "Chương trình đã kết thúc ngày …, không ghi được phản hồi nữa" nêu lý do.
- **Kiểm tra ở trang:** tên, ưu đãi trống; chưa chọn phân khúc; ngày kết thúc trước ngày bắt đầu.
- **Tổng tính động:** số khách, số phản hồi, tỷ lệ phản hồi.
- **Nút ↔ vai trò:** xem trước, tạo cho Admin, Quản lý; ghi phản hồi cho mọi vai trò.
- **Handler → Service:** `CampaignService.GetSegments`; `OnPostPreview` → `PreviewTargets` (L4); `OnPostCreate` → `Create`; `OnPostRecordResponse` → `RecordResponse`.
- Cột "Người ghi" lấy tên nhân viên qua `IEmployeeDirectory.GetNames` (chốt 29/11, xem mục 4.3).
- **Hai bước trong một modal:** mã các khách đã xem trước đi theo form trong ô ẩn, kèm phân khúc và ngày bắt đầu đã dùng; đổi một trong hai thì trang yêu cầu "Xem trước" lại. Khách không còn đủ điều kiện lúc lưu được nêu trong toast (UC10 A4a).

### 4.9 frm207_bc_customer_360 – Báo cáo khách hàng và dashboard 360

![frm207 – R3 – Số khách và tổng chi tiêu theo hạng](giao-dien/frm207-report.png)

![frm207 – R4 – Hiệu quả chương trình chăm sóc](giao-dien/frm207-campaign.png)

![frm207 – R5 – Báo cáo khách hàng 360](giao-dien/frm207-dashboard.png)

- **Nút BFD / UC / loại:** F8.2 / UC11 / báo cáo.
- **Bố cục** gồm ba tab. Mỗi tab đặt bộ lọc và bảng trong cùng một khung, với nút viền “Xuất Excel”. Khi khoảng ngày sai, trang chỉ hiện tab và bộ lọc kèm lỗi. Hai biểu đồ của R3 nằm dưới bảng.
- Nút "Xuất Excel" gọi `IReportExporter` rồi trả file cho trình duyệt tải về. File có tiêu đề, ngày xuất, dòng tổng, định dạng như trên bảng. Dòng tổng tính trên toàn bộ kết quả lọc, không chỉ trang đang xem.

| Tab | Báo cáo | Lọc | Cột | Biểu đồ |
|---|---|---|---|---|
| Theo hạng | R3 Phân khúc khách theo hạng | khoảng ngày trả phòng | Hạng · Số khách · Tổng chi tiêu (đ) · Điểm đã tích · Điểm đã đổi | cột: số khách và tổng chi tiêu theo hạng (Chart.js) |
| Chương trình | R4 Hiệu quả chương trình chăm sóc | khoảng ngày bắt đầu | Chương trình · Phân khúc · Số khách · Số phản hồi · Quan tâm · Đặt phòng · Tỷ lệ phản hồi · Tỷ lệ đặt phòng | – |
| Khách hàng 360 | R5 Dashboard 360 | từ khóa, hạng | Mã KH · Họ tên · Hạng · Số lần ở · Tổng chi tiêu (đ) · Số phiếu yêu cầu · Số khiếu nại · Điểm hài lòng TB | – |

- **Kiểm tra ở trang:** ngày "đến" trước ngày "từ".
- **Tab và bộ lọc:** nằm trên địa chỉ (`?tab=tier|campaign|customer`), mỗi lần chỉ nạp báo cáo của tab đang mở; "Xóa lọc" giữ nguyên tab; "Xuất Excel" dùng đúng bộ lọc trên địa chỉ. Bảng R5 phân trang, sắp xếp (trừ cột Hạng) và chọn cột; dòng tổng của R4 tính tỷ lệ trên tổng số khách nhận của các chương trình.
- **Nút ↔ vai trò:** trang và xuất Excel chỉ cho Admin, Quản lý.
- **Handler → Service:** `OnGet` → `CustomerReportService.GetTierReport` (R3), `GetCampaignReport` (R4), `DashboardService.GetDashboard` (R5, L6); `OnGetExport` → `IReportExporter.Export`.
- Chữ ký `IReportExporter.Export(tables, output)` (`07-thiet-ke-lop.md` mục 6.2; chốt 29/11, biên bản M6 ở PR #15): trang ghi vào `MemoryStream` rồi trả file.

Mọi báo cáo bỏ qua booking Đã hủy; chi tiêu chỉ tính booking Đã trả phòng, theo giá/đêm đã chốt. Định nghĩa đầy đủ và bảng tính tay R5 ở `10-kiem-thu.md` mục 5.

### 4.10 frm208_dm_service – Dịch vụ khách sạn (thêm 07/12)

![frm208 – Danh mục dịch vụ, đơn giá và trạng thái cung cấp](giao-dien/frm208.png)

- **Nút BFD / UC / loại:** F6.3 / UC08 (mở rộng) / danh mục một bảng.
- **Bố cục:**
```
(Thêm dịch vụ)                               (Cột ▾)
Bảng dịch vụ                     … mỗi dòng (Sửa)
```
- **Bảng** gồm tên dịch vụ, nhóm, giá (đ) và nhãn “Đang cung cấp” hoặc “Ngừng cung cấp”. Bỏ chọn “Còn cung cấp” để ngừng dịch vụ và giữ lịch sử sử dụng.
- **Modal:** `Input.Name`, `Input.Category` (gợi ý các nhóm đang có), `Input.Price`, `Input.IsActive`. Dưới ô giá có dòng nhắc "Đổi giá chỉ áp dụng cho lượt dùng mới".
- **Kiểm tra ở trang:** tên, nhóm không trống; giá > 0.
- **Quyền thao tác** chỉ cho Admin thấy nút thêm và sửa. Các vai trò khác được xem danh mục.
- **Handler → Service:** `OnGet` → `HotelServiceService.GetCatalog`; `OnPostSave` → `SaveService`.

## 5. Đối chiếu tên Form với HuongdanXDHTTTQL [Chung – TV1]
Nguồn: slide HuongdanXDHTTTQL (file của giảng viên, không đưa lên repo) và câu trả lời của thầy ngày 26/11 ("tên trang theo HuongdanXDHTTTQL"). Quyết định chốt ngày 27/11 ở `docs/PLAN.md` mục 3.1 và 5.1.

### 5.1 Slide quy định gì
| Slide | Nội dung | Ví dụ trên slide |
|---|---|---|
| 24 – Solution Convention | tên Form = `frm` + 3 chữ số đánh liên tiếp + loại (`_dm_` danh mục, `_nv_` nghiệp vụ) + tên; thư mục `Database`, `Resource`, `Dlllib`; tên solution kèm phiên bản | `frm000_dang_nhap`, `frm001_dm_sinh_vien`, `frm002_nv_sinh_vien` |
| 25 – Naming Convention | tên Form = `f` + số theo vùng/người + tên; tên "đủ dài, dễ hiểu", tiếng Anh hay tiếng Việt đều được; biến, control, bảng có tiền tố riêng | `f801dm_contract_type`; `m_txt_contract_name`; `BVDT_CM_DEP_CONTRACT` |
| 18 – Form danh mục Master–Detail | Master: lọc ở trên, lưới, nút Thêm/Sửa/Xóa; Detail: một bản ghi, nút "Thực hiện" / "Hủy bỏ"; tiêu đề là tên đầy đủ tiếng Việt | – |
| 20 – Form nghiệp vụ | thanh menu, danh sách chức năng bên trái, thanh trạng thái có bộ phận, người dùng, ngày, phiên bản | ví dụ là phần mềm khách sạn |

Checklist mục 2.4 chỉ nêu tên `Database`, `Resource`, `frm_dm_`, `frm_nv_`.

### 5.2 Nhóm làm theo thế nào
| Quy ước của slide | Nhóm làm | Vì sao |
|---|---|---|
| `frm` + 3 chữ số | giữ | đúng khung slide 24 |
| số đánh liên tiếp (slide 24) | đánh **theo người**: `0xx` trang hệ thống, `1xx` TV1, `2xx` TV2 | đúng ý "số theo vùng/người" của slide 25; nhìn tên trang là biết ai viết, khớp phân công và đo `git blame` |
| loại `_dm_`, `_nv_` | giữ; thêm `_bc_` cho 2 trang báo cáo | báo cáo không phải danh mục hay nghiệp vụ; cùng một khung |
| trang hệ thống không ghi loại | giữ: `frm000_login`, `frm001_main` | như `frm000_dang_nhap` của slide 24 |
| tên tiếng Việt không dấu (ví dụ slide 24) | tên **tiếng Anh** | slide 25 cho phép; tên trang là tên file, tên lớp C# và đường dẫn, mà code toàn tiếng Anh |
| tiêu đề Form tiếng Việt đầy đủ (slide 18) | giữ: tiêu đề trang, menu tiếng Việt | chữ trên giao diện tiếng Việt |
| Detail có "Thực hiện" / "Hủy bỏ" (slide 18) | giữ cho modal thêm/sửa (Detail); modal xác nhận xóa, hủy, khóa ghi đúng hành động và "Quay lại" (sửa 09/12) | mục 1; nút đỏ "Thực hiện" cạnh "Hủy bỏ" trong modal "Hủy đặt phòng …?" dễ bấm nhầm |
| thanh trạng thái có bộ phận, người dùng, phiên bản (slide 20) | thanh trên có bộ phận, vai trò, họ tên, số phiên bản | mục 1 |
| `Database`, `Resource` | giữ | checklist 2.4 |
| `Dlllib`, tên solution kèm phiên bản, tên bảng viết hoa, tiền tố `m_txt_`, `m_dc_` | **không làm** | thư viện lấy qua NuGet và `wwwroot/lib`; phiên bản ghi trong `.csproj`; tên bảng, biến theo chuẩn .NET và SQLite (bảng đối chiếu ở `07-thiet-ke-lop.md`) |

**Trên web "Form" là trang Razor.** Mỗi tên trang dùng ở ba chỗ: file `Pages/frm104_nv_ticket_process.cshtml`, lớp `frm104_nv_ticket_processModel`, đường dẫn `/frm104_nv_ticket_process` (trang chi tiết thêm `?id=`). Detail của slide 18 thành modal hoặc trang chi tiết `?id=`; không thêm trang `frm` riêng cho Detail.

### 5.3 Bảng tên trang qua các lần đổi
Tên WinForms v1 lấy ở commit `fd7b7e4`; tên ngày 26/11 là bản đầu của PLAN v2 (commit `8039f21`, tiếng Việt không dấu); tên chốt 27/11 ở `docs/PLAN.md` mục 5.1.

| Trang | WinForms v1 | Tên 26/11 | Tên chốt 27/11 | Tiêu đề trên trang và menu | TV |
|---|---|---|---|---|---|
| frm000 | `LoginForm` | `frm000_dang_nhap` | `frm000_login` | Đăng nhập | 1 |
| frm001 | `MainForm` | `frm001_man_hinh_chinh` | `frm001_main` | Trang chủ | 1 |
| frm101 | – (mới) | `frm101_dm_nhan_vien` | `frm101_dm_staff` | Phòng ban & nhân viên | 1 |
| frm102 | `TicketEditForm` | `frm102_nv_tao_ticket` | `frm102_nv_ticket_create` | Lập phiếu yêu cầu | 1 |
| frm103 | `TicketListForm` | `frm103_nv_tra_cuu_ticket` | `frm103_nv_ticket_search` | Tra cứu & phân công | 1 |
| frm104 | `TicketDetailForm` | `frm104_nv_xu_ly_ticket` | `frm104_nv_ticket_process` | Xử lý phiếu yêu cầu | 1 |
| frm105 | `SurveyForm` | `frm105_nv_khao_sat` | `frm105_nv_survey` | Phiếu khảo sát | 1 |
| frm106 | `ReportForm` | `frm106_bc_cskh` | `frm106_bc_customer_care` | Báo cáo CSKH | 1 |
| frm201 | `CustomerListForm`, `CustomerEditForm`, `CustomerHistoryForm` | `frm201_dm_khach_hang` | `frm201_dm_customer` | Hồ sơ khách 360 | 2 |
| frm202 | – (mới) | `frm202_dm_phong` | `frm202_dm_room` | Loại phòng & phòng | 2 |
| frm203 | `BookingForm` | `frm203_nv_luu_tru` | `frm203_nv_stay` | Đặt phòng & lưu trú | 2 |
| frm204 | – (mới) | `frm204_dm_qua_tang` | `frm204_dm_reward` | Danh mục quà | 2 |
| frm205 | – (mới) | `frm205_nv_doi_qua` | `frm205_nv_loyalty` | Sổ điểm & đổi quà | 2 |
| frm206 | – (mới) | `frm206_nv_chien_dich` | `frm206_nv_campaign` | Chương trình chăm sóc | 2 |
| frm207 | – (mới) | `frm207_bc_khach_hang` | `frm207_bc_customer_360` | Báo cáo & dashboard 360 | 2 |
| frm208 | – (mới) | – | `frm208_dm_service` (bổ sung 07/12) | Dịch vụ khách sạn | 2 |

Tên v1 không theo khung `frm…` vì v1 dựng trước khi có slide HuongdanXDHTTTQL. Ba Form khách hàng của v1 gộp thành một trang Master-Detail `frm201` (danh sách → chi tiết có tab).

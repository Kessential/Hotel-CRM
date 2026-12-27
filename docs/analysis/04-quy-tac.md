# 04. Quy tắc nghiệp vụ và phân quyền

Module M4 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.3).

## 1. Vai trò và ma trận quyền [Chung – TV1]
Nguồn: `docs/PLAN.md` mục 4.1 (bản chốt 27/11). Ma trận này chính là quy tắc Q6 (mục 3).

### 1.1 Vai trò
| Vai trò | Trong khách sạn | Lớp (`Domain/Staff`) | Người viết lớp |
|---|---|---|---|
| Admin (Quản trị hệ thống) | quản trị hệ thống | `Administrator` | TV1 |
| Quản lý | trưởng bộ phận | `Manager` | TV1 |
| Lễ tân | nhân viên quầy | `Receptionist` | TV2 |
| Nhân viên CSKH | nhân viên các bộ phận Quan hệ khách hàng, Buồng phòng, Kỹ thuật | `Agent` | TV1 |

Bốn lớp kế thừa `Employee` (abstract, TV1). Cột `employees.Role` lưu tên vai trò (CHECK 4 giá trị) để DAL dựng đúng lớp con khi đọc.

### 1.2 Ma trận quyền
✓ = được làm; "xem" = chỉ đọc; – = không vào được. Cột "Hàm kiểm quyền" là tên dự kiến, chốt ở M6 (`07-thiet-ke-lop.md`). `EnsureCanManageStays` lấy đúng tên TV2 đã dùng ở `diagrams/seq-l3-checkout.puml`; ba hàm phiếu yêu cầu giữ tên của code v1.

| Việc | Admin | Quản lý | Lễ tân | CSKH | Hàm kiểm quyền | Trang |
|---|---|---|---|---|---|---|
| Tài khoản, phòng ban, nhân viên | ✓ | xem | – | – | `EnsureCanManageStaff()` (thêm/sửa), `EnsureCanViewStaff()` (xem) | `frm101_dm_staff` |
| Danh mục phòng, quà tặng, dịch vụ | ✓ | xem | xem | xem | `EnsureCanManageCatalogs()` | `frm202_dm_room`, `frm204_dm_reward`, `frm208_dm_service` |
| Thêm/sửa hồ sơ khách | ✓ | ✓ | ✓ | xem | `EnsureCanEditCustomers()` | `frm201_dm_customer` |
| Xóa khách | ✓ | ✓ | – | – | `EnsureCanDeleteCustomers()` | `frm201_dm_customer` |
| Đặt phòng, nhận phòng, trả phòng; ghi nhận dịch vụ | ✓ | ✓ | ✓ | – | `EnsureCanManageStays()` | `frm203_nv_stay` |
| Đổi quà | ✓ | ✓ | ✓ | – | `EnsureCanRedeemRewards()` | `frm205_nv_loyalty` |
| Tạo chương trình chăm sóc | ✓ | ✓ | – | – | `EnsureCanCreateCampaigns()` | `frm206_nv_campaign` |
| Ghi phản hồi chương trình chăm sóc | ✓ | ✓ | ✓ | ✓ | không cần (chỉ cần đăng nhập) | `frm206_nv_campaign` |
| Lập phiếu yêu cầu | ✓ | ✓ | ✓ | ✓ | không cần | `frm102_nv_ticket_create` |
| Phân công, đóng, mở lại phiếu yêu cầu | ✓ | ✓ | – | – | `EnsureCanAssign()`, `EnsureCanClose()`, `EnsureCanReopen()` | `frm103_nv_ticket_search`, `frm104_nv_ticket_process` |
| Bắt đầu, giải quyết phiếu yêu cầu | ✓ | – | – | ✓ (phiếu của mình) | `EnsureCanWorkOn(assignedAgentId)` | `frm104_nv_ticket_process` |
| Ghi khảo sát | ✓ | ✓ | ✓ | ✓ | không cần | `frm105_nv_survey` |
| Báo cáo, dashboard, xuất Excel | ✓ | ✓ | – | – | `EnsureCanViewReports()` | `frm106_bc_customer_care`, `frm207_bc_customer_360` |

Việc "xem" không ghi trong bảng (tra cứu phiếu yêu cầu, xem hồ sơ khách, xem danh mục) mở cho mọi vai trò đã đăng nhập.

Thông báo khi bị chặn (`AuthorizationException`) theo một mẫu: "Bạn không có quyền …". Ba câu TV2 đã dùng ở `03-use-case.md` giữ nguyên ý.

| Hàm | Thông báo |
|---|---|
| `EnsureCanManageStaff` | "Bạn không có quyền thêm, sửa tài khoản, phòng ban, nhân viên." |
| `EnsureCanViewStaff` | "Bạn không có quyền xem danh sách nhân viên." |
| `EnsureCanManageCatalogs` | "Bạn không có quyền sửa danh mục phòng, quà tặng, dịch vụ." |
| `EnsureCanEditCustomers` | "Bạn không có quyền thêm, sửa hồ sơ khách." |
| `EnsureCanDeleteCustomers` | "Bạn không có quyền xóa khách." |
| `EnsureCanManageStays` | "Bạn không có quyền thao tác đặt phòng, nhận phòng, trả phòng." |
| `EnsureCanRedeemRewards` | "Bạn không có quyền đổi quà." |
| `EnsureCanCreateCampaigns` | "Bạn không có quyền tạo chương trình chăm sóc." |
| `EnsureCanAssign` | "Bạn không có quyền phân công phiếu yêu cầu." |
| `EnsureCanClose` | "Bạn không có quyền đóng phiếu yêu cầu." |
| `EnsureCanReopen` | "Bạn không có quyền mở lại phiếu yêu cầu." |
| `EnsureCanWorkOn` | "Chỉ nhân viên được giao mới bắt đầu, giải quyết được phiếu yêu cầu này." |
| `EnsureCanViewReports` | "Bạn không có quyền xem báo cáo." |

### 1.3 Kiểm quyền ở đâu
1. **Lớp chặn chính: tầng Service.** Hàm nào của service bị giới hạn vai trò thì nhận `Employee actor` và gọi `actor.EnsureCan…()` ở dòng đầu, trước khi tra cứu và trước khi mở transaction. Ngoại lệ: `TicketService.Start` và `Resolve` nạp phiếu trong transaction rồi mới gọi `actor.EnsureCanWorkOn(…)`, vì quyền phụ thuộc người đang được giao phiếu đó; bị chặn thì vẫn chưa ghi gì. Việc mà mọi vai trò được làm (lập phiếu, ghi khảo sát, ghi phản hồi chương trình, đổi mật khẩu của mình) không gọi `EnsureCan…()`. `actor` do trang dựng mỗi request: đọc mã nhân viên từ cookie đăng nhập, nạp lại `Employee` từ bảng `employees` (tài khoản bị khóa thì phải đăng nhập lại).
2. **Lớp chặn thứ hai: trang web.** `_Layout` chỉ hiện menu của vai trò; nút không được bấm thì ẩn hoặc khoá, kèm một dòng nêu lý do; trang có `[Authorize]` để bắt đăng nhập. Trang hỏi chính các hàm `actor.Can…()` nên bảng quyền chỉ viết một lần, trong Domain. Lớp này chỉ để giao diện gọn: ai gửi POST bằng tay, bỏ qua nút, vẫn bị service chặn. Vì vậy test RBAC (TC1-14, TC2-14) gọi thẳng service, không đi qua trang.
3. **Đa hình, không `is`/`as`:** `Employee` khai báo các hàm `Can…()` trừu tượng; `EnsureCan…()` viết một lần ở `Employee`, gọi `Can…()` rồi ném `AuthorizationException`. Mỗi lớp con trả `true`/`false` cho từng quyền; `Administrator` trả `true` cho mọi quyền. Không có `switch` theo `Role` trong service hay trang. Thêm một quyền mới là thêm một hàm trừu tượng: trình biên dịch bắt cả 4 lớp con (kể cả `Receptionist` của TV2) phải trả lời, nên đổi này đi qua PR có cả hai duyệt.
4. **Admin vượt quyền có chủ đích.** Admin bắt đầu, giải quyết được cả phiếu đang giao cho người khác (giám sát can thiệp khi nhân viên vắng). Nhật ký ghi `EmployeeId` của Admin nên vẫn truy được ai làm. Admin chỉ vượt **quyền**, không vượt **quy tắc nghiệp vụ**: phiếu phải có người được giao mới bắt đầu (Q1), không phân công quá `MaxActiveTickets` (Q2), Đã đóng không mở lại (Q1), không xóa khách đã có lưu trú (Q13), đổi quà phải đủ điểm (Q10).
5. **Phân biệt quyền và quy tắc:** sai "ai được làm" → `AuthorizationException`; đúng người nhưng sai điều kiện dữ liệu hoặc trạng thái → `BusinessRuleException`. Service kiểm quyền trước, quy tắc sau.

**Chia việc:** TV1 viết `Employee`, `Administrator`, `Manager`, `Agent`, `AuthorizationException` và các hàm `Can…`/`EnsureCan…`; kiểm quyền trong `EmployeeService`, `TicketService`, `CustomerCareReportService` (`AuthService`, `SurveyService` mở cho mọi vai trò). TV2 viết `Receptionist` (override cùng các hàm) và gọi `actor.EnsureCan…()` trong service của mình. `TicketService` nhận `Employee`, nên Lễ tân lập phiếu được mà không cần ép kiểu (LSP xuyên phân hệ).

**So với code v1:** v1 chỉ có `Agent`, `Manager` và ba quyền phiếu yêu cầu, bị chặn thì ném `BusinessRuleException`; kiểm "chỉ người được giao" nằm ở `SupportTicket.EnsureAssignedTo` (cũng `BusinessRuleException`). P2 thêm `Administrator`, `Receptionist`, `AuthorizationException`, các quyền còn lại và chuyển kiểm "người được giao" sang `EnsureCanWorkOn`.

## 2. Loại ngoại lệ [Chung – TV1]
Nguồn: `docs/PLAN.md` mục 5.3, 5.6. Nguyên tắc: **service tra cứu, lớp Domain quyết định và ném ngoại lệ.**

### 2.1 Cây ngoại lệ
```
Exception
├── DomainException (abstract)      thông báo tiếng Việt, hiện thẳng cho người dùng
│   ├── ValidationException         sai dữ liệu của một đối tượng
│   ├── BusinessRuleException       sai quy tắc giữa nhiều đối tượng, hoặc sai trạng thái
│   └── AuthorizationException      người thao tác không có quyền (Q6)
└── DataAccessException             DAL bọc lỗi SQLite
```

| Loại | Khi nào | Ai ném | Ví dụ thông báo | Trang hiển thị | Ghi `logs/error.log` |
|---|---|---|---|---|---|
| `ValidationException` | thiếu trường bắt buộc, sai định dạng, ngoài khoảng cho phép; chỉ cần nhìn một đối tượng là biết sai | constructor và hàm của lớp Domain | "Cần nhập ghi chú cách giải quyết." | lỗi cạnh ô nếu biết ô nào sai, còn lại toast lỗi; modal thêm/sửa mở lại kèm lỗi | không |
| `BusinessRuleException` | cần dữ liệu khác hoặc trạng thái hiện tại mới biết sai: sai trạng thái, vượt ngưỡng, trùng, không đủ điểm | lớp Domain, với dữ liệu service đã tra cứu truyền vào | "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể mở lại." | toast lỗi không tự tắt; dữ liệu trên trang giữ nguyên | không |
| `AuthorizationException` | vai trò không có quyền làm việc đó | `Employee.EnsureCan…()`, do service gọi | "Bạn không có quyền phân công phiếu yêu cầu." | toast lỗi (bình thường nút đã ẩn, nên lỗi này chỉ hiện khi có ai gửi yêu cầu bằng tay) | có, mức cảnh báo, kèm request và mã nhân viên (cookie chỉ chứa mã; `ErrorHandler` không đọc CSDL lúc xử lý lỗi, vì chính lỗi đó có thể là lỗi CSDL) |
| `DataAccessException` | lỗi khi đọc/ghi SQLite: vi phạm khóa ngoại, UNIQUE, CHECK; CSDL bận quá `busy_timeout`; không mở được file | repository và `UnitOfWork` trong DAL bọc `SqliteException` | "Không ghi được dữ liệu. Vui lòng thử lại; nếu lỗi lặp lại, báo quản trị hệ thống." | trang lỗi chung hoặc toast lỗi | có, kèm lỗi gốc (`InnerException`) |
| ngoại lệ khác (lỗi lập trình) | không lường trước | bất kỳ đâu | "Đã xảy ra lỗi ngoài dự kiến. Vui lòng thử lại hoặc báo quản trị hệ thống." | trang lỗi chung, không lộ stack trace | có, đủ stack trace |

### 2.2 Quy ước
- **Kiểm hết rồi mới gán.** Hàm Domain kiểm tra mọi điều kiện trước khi đổi bất kỳ thuộc tính nào, để lỗi giữa chừng không để lại đối tượng sửa dở.
- **Kiểm hai lần dữ liệu nhập.** Trang kiểm trên InputModel (bắt buộc, độ dài, định dạng) để báo lỗi cạnh ô mà không gọi service. Domain kiểm lại toàn bộ; đây mới là lớp chặn thật. CSDL có CHECK, UNIQUE, khóa ngoại là lớp chặn cuối; nếu tới được lớp này thì thành `DataAccessException`.
- **Thông báo** là câu tiếng Việt có số liệu cụ thể (mã phiếu, trạng thái hiện tại, ngưỡng, hạn chót `dd/MM/yyyy HH:mm`), không có tên lớp, tên bảng hay chữ tiếng Anh. Mã viết ngay sau tên đối tượng, không thêm chữ "số": "Phiếu yêu cầu 12", "Phiếu khảo sát 8", "Đặt phòng 15". Câu trong mục này, mục 2.4 và mục 3 là bản chuẩn; đặc tả Use Case (`03-use-case.md`) và toast thành công dùng đúng câu này.
- **Không tìm thấy** (ví dụ sửa `?id=` trên đường dẫn): `BusinessRuleException` theo mẫu "Không tìm thấy {đối tượng} {mã}.", ví dụ "Không tìm thấy phiếu yêu cầu 99.", "Không tìm thấy phiếu khảo sát 99.". Service ném khi repository trả về rỗng.
- **Ba chỗ chính bắt ngoại lệ**, không chỗ nào `catch {}` rỗng:
  1. `UnitOfWork.Execute`: bắt mọi ngoại lệ → rollback → `throw;` (ném lại đúng ngoại lệ gốc, không bọc). Riêng khi chính lệnh rollback lỗi thì ném `DataAccessException` giữ cả hai lỗi. Lời gọi lồng nhau không tự commit hay rollback; chỉ lời gọi ngoài cùng làm. Nhờ vậy lỗi ở observer của TV2 (L2) hay ở `SurveyScheduler` của TV1 (L3) làm hỏng cả giao dịch.
  2. DAL: bắt `SqliteException` → ném `DataAccessException` có thông báo chung và lỗi gốc bên trong.
  3. `ErrorHandler` (GUI): bọc mọi handler `OnGet…`/`OnPost…`; `DomainException` → hiện thông báo của nó (`AuthorizationException` thì ghi thêm một dòng cảnh báo vào log); `DataAccessException` → thông báo chung + ghi log. `ErrorHandler` không bắt loại khác: lỗi không lường trước đi tới `UseExceptionHandler("/Error")` trong `Program.cs`, trang `/Error` ghi log và hiện câu chung.
- **Thứ tự kiểm trong một thao tác:** quyền (`AuthorizationException`; riêng `Start`, `Resolve` nạp phiếu trước, mục 1.3) → tra cứu → quy tắc Domain (`ValidationException`, `BusinessRuleException`) → ghi CSDL (`DataAccessException`).

### 2.3 Đặt lớp ở đâu
- `DomainException`, `ValidationException`, `BusinessRuleException`, `AuthorizationException`: `Domain/Common` (TV1).
- `DataAccessException`: đề xuất **khai báo ở `Domain/Common`, chỉ DAL ném**, kế thừa thẳng `Exception` (không phải `DomainException`, vì người dùng không tự sửa được lỗi này). Lý do: `ErrorHandler` ở GUI và service ở BLL cần nhận ra loại lỗi này, mà GUI chỉ được tham chiếu DAL để khởi tạo trong `Program.cs`. Chốt ở M6.

**So với code v1:** v1 có `DomainException`, `ValidationException`, `BusinessRuleException`; lỗi phân quyền ném `BusinessRuleException`; thông báo tiếng Anh; `ErrorHandler` hiện `MessageBox`. P2 thêm `AuthorizationException`, `DataAccessException`, dịch thông báo sang tiếng Việt, và `ErrorHandler` chuyển sang toast + trang lỗi chung.

### 2.4 Câu thông báo ngoài Q1–Q6 (phân hệ CSKH và phần chung)
Các câu dưới đây dùng trên trang của TV1 (`09-giao-dien.md` mục 2, 3) mà không thuộc quy tắc nào ở mục 3. Ghi ở đây để file này vẫn là bản chuẩn duy nhất.

| Tình huống | Nơi kiểm | Loại | Thông báo |
|---|---|---|---|
| Đăng nhập thiếu tên đăng nhập / mật khẩu | trang `frm000_login` | lỗi cạnh ô | "Nhập tên đăng nhập." / "Nhập mật khẩu." |
| Sai tên đăng nhập hoặc mật khẩu (một câu chung, không nói ô nào sai, để không dò được tên đăng nhập có thật) | `AuthService.Login` | `BusinessRuleException` | "Tên đăng nhập hoặc mật khẩu không đúng." |
| Tài khoản bị khóa | `AuthService.Login` | `BusinessRuleException` | "Tài khoản đã bị khóa. Liên hệ quản trị hệ thống." |
| Đổi mật khẩu: mật khẩu hiện tại sai | `AuthService.ChangePassword` | `BusinessRuleException` | "Mật khẩu hiện tại không đúng." |
| Đổi mật khẩu: tài khoản vừa bị khóa hoặc mật khẩu vừa được đặt lại trong lúc đang đổi | `AuthService.ChangePassword` (`TryUpdatePassword` không ghi được dòng nào) | `BusinessRuleException` | "Tài khoản đã thay đổi hoặc bị khóa. Vui lòng đăng nhập lại." |
| Đổi mật khẩu: mật khẩu mới dưới 8 ký tự | trang + `AuthService.ChangePassword` | `ValidationException` | "Mật khẩu mới phải có ít nhất 8 ký tự." |
| Đổi mật khẩu: ô nhập lại không khớp | trang | lỗi cạnh ô | "Mật khẩu nhập lại không khớp." |
| Thêm, sửa nhân viên trùng tên đăng nhập | `EmployeeService.SaveEmployee` | `BusinessRuleException` | "Tên đăng nhập mai.bn đã được dùng." |
| Thêm, sửa nhân viên trùng số điện thoại hoặc email với nhân viên khác, kể cả người đã khóa (email không phân biệt hoa/thường) | `Employee.EnsureContactFree` | `BusinessRuleException` | "Đã có nhân viên khác dùng số điện thoại, email này." (chỉ nêu ô bị trùng) [TV1, 23/12] |
| Thêm nhân viên không nhập mật khẩu (frm101) | trang + `Employee.EnsureValidNewPassword` | lỗi cạnh ô / `ValidationException` | "Nhập mật khẩu." (trang) / "Cần nhập mật khẩu." (Domain); mật khẩu dưới 8 ký tự dùng câu "Mật khẩu mới phải có ít nhất 8 ký tự." như đổi mật khẩu [TV1, P3-M8] |
| Đổi vai trò nhân viên CSKH đang giữ phiếu Mới hoặc Đang xử lý | `Employee.EnsureCanChangeRoleTo` | `BusinessRuleException` | "Nhân viên Nguyễn Văn An đang giữ 2 phiếu yêu cầu chưa xong; phân công lại trước khi đổi vai trò." Chuyển phòng ban thì không chặn: Quản lý được giao tay phiếu cho nhân viên CSKH ở bộ phận bất kỳ (Q2), phiếu đi theo người giữ. [TV1, P3-M8] |
| Đổi vai trò của chính tài khoản đang đăng nhập (Admin tự hạ quyền thì không còn ai quản lý tài khoản) | `Employee.EnsureCanChangeRoleTo` | `BusinessRuleException` | "Không thể đổi vai trò của tài khoản đang đăng nhập." [TV1, P3-M8] |
| Admin khóa chính tài khoản đang đăng nhập | `Employee.SetActive` | `BusinessRuleException` | "Không thể khóa tài khoản đang đăng nhập." [TV1, P3-M8] |
| Thêm, sửa phòng ban trùng mã hoặc tên (mã lưu chữ hoa; sửa phòng ban không đổi mã) | `Department.EnsureUnique` | `BusinessRuleException` | "Mã phòng ban FRONT đã được dùng." / "Tên phòng ban Kỹ thuật đã được dùng." [TV1, P3-M8] |
| Thêm, sửa loại phòng trùng tên (không phân biệt hoa/thường) | `RoomType.EnsureNameUnique` | `BusinessRuleException` | "Tên loại phòng Suite đã được dùng." [TV2] |
| Thêm, sửa phòng trùng số phòng | `Room.EnsureNumberUnique` | `BusinessRuleException` | "Số phòng 305 đã được dùng." [TV2] |
| Thêm, sửa quà trùng tên (không phân biệt hoa/thường) | `Reward.EnsureNameUnique` | `BusinessRuleException` | "Tên quà Voucher spa đã được dùng." [TV2] |
| Bộ lọc khoảng ngày: đến ngày trước từ ngày | trang `frm103`, `frm105`, `frm106` | lỗi cạnh ô | "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu." |
| Loại phiếu không có trong bảng đăng ký factory (gửi request bằng tay, hoặc CSDL có `tickets.Type` lạ) | `TicketFactory` | `BusinessRuleException` | "Không tìm thấy loại phiếu yêu cầu đã chọn." (theo mẫu "Không tìm thấy …" ở mục 2.2; mã loại như `LostItem` là chữ tiếng Anh nên không đưa vào câu) |

Toast thành công (cùng quy ước với `03-use-case.md` mục 5.1, 5.2): "Đã lập phiếu yêu cầu 12, hạn SLA 20/11/2026 17:00."; "Đã giao phiếu yêu cầu 12 cho Trần Văn Bình."; "Đã đổi mật khẩu."; frm101 (P3-M8): "Đã thêm phòng ban FRONT.", "Đã lưu phòng ban Tiền sảnh.", "Đã thêm nhân viên Lê Thị Mai.", "Đã lưu nhân viên Lê Thị Mai.", "Đã khóa tài khoản Nguyễn Văn An.", "Đã mở khóa tài khoản Nguyễn Văn An.".

## 3. Quy tắc phân hệ CSKH Q1–Q6 [TV1]
Thông báo lỗi dưới đây là bản tiếng Việt đề xuất: code v1 còn thông báo tiếng Anh, dịch ở P2. Tên trạng thái trên giao diện: Mới (`Open`), Đang xử lý (`InProgress`), Đã giải quyết (`Resolved`), Đã đóng (`Closed`); mức ưu tiên: Thấp, Trung bình, Cao, Khẩn; loại phiếu: Khiếu nại (`ComplaintTicket`), Yêu cầu dịch vụ (`ServiceRequestTicket`), Sửa chữa (`MaintenanceTicket`).

Cách cài: service kiểm quyền (Q6), tra cứu dữ liệu (kể cả hỏi phân hệ TV2 qua interface), rồi truyền kết quả vào hàm Domain; hàm Domain quyết định và ném ngoại lệ. Ví dụ `MaintenanceTicket.Validate(roomInActiveStay)` nhận kết quả của `IStayLookup`, `SupportTicket.AssignTo(agent, activeCount, maxActive)` nhận số phiếu service đã đếm. Hai ngưỡng `MaxActiveTickets` (5) và `ReopenDays` (7) đọc từ `appsettings.json` một lần ở `Program.cs`, đi vào `BusinessSettings` rồi truyền qua tham số; lớp Domain không tự đọc cấu hình. Thời điểm "bây giờ" lấy từ `IClock`.

Mã ca test đánh theo thứ tự danh sách test TV1 ở `docs/PLAN.md` mục 5.8; M8 chốt ở `10-kiem-thu.md` mục 2 (PR #14), không đổi mã nào. Cột "Code" cho biết lớp/hàm đã có ở v1 hay viết ở P2/P3.

| Mã | Quy tắc | Liên phân hệ | Lớp quyết định | Code | Ca test |
|---|---|---|---|---|---|
| Q1 | Vòng đời phiếu yêu cầu, mở lại trong hạn, nhật ký | (L2 khi đóng) | `SupportTicket`, `TicketState` + 4 trạng thái | có (v1); nhật ký `TicketLog` ở P2 | TC1-01, TC1-02, TC1-03, TC1-04, TC1-05, TC1-11, TC1-12 |
| Q2 | Tải tối đa mỗi nhân viên; phân công tự động | | `Agent`, `Department.PickAssignee`, `SupportTicket.AssignTo` | `EnsureCanTake` có; chọn theo bộ phận ở P2 | TC1-05, TC1-14 |
| Q3 | Hạn SLA và nâng mức ưu tiên theo hạng | ✓ L1 (`ICustomerDirectory`) | `SupportTicket` + 3 lớp con | có (v1) | TC1-06, TC1-08, TC1-10, TC1-13 |
| Q4 | Phiếu sửa chữa gắn đúng phòng khách đang ở | ✓ L1 (`IStayLookup`) | `MaintenanceTicket` | có (v1) | TC1-07 |
| Q5 | Ghi khảo sát cho phiếu Chờ, đủ tiêu chí, điểm 1–5 | ✓ L3 (`ISurveyScheduler`), L6 | `SatisfactionSurvey`, `SurveyAnswer` | viết lại ở P2 | TC1-09 |
| Q6 | Phân quyền theo ma trận ở tầng Service | chung (`Receptionist` của TV2) | `Employee` + 4 lớp con | v1 có 2 vai trò; P2 thêm | TC1-14 |

Code v1 đánh số quy tắc theo bản cũ trong comment (`rule 1`…`rule 11`). Đối chiếu để đổi comment ở P2: rule 1, 2 → Q1; rule 3 → Q2; rule 4 → Q3; rule 5 → Q4; rule 9 → Q5; rule 11 → Q6; rule 10 → `ITicketQuery` (dùng cho Q11, Q13 của TV2).

### Q1 – Vòng đời phiếu yêu cầu
- **Phát biểu:**
  - Phiếu mới lập ở trạng thái Mới. Các bước chuyển hợp lệ:

    | Thao tác | Từ | Sang | Điều kiện | Ai được làm (Q6) |
    |---|---|---|---|---|
    | Phân công, phân công lại | Mới, Đang xử lý | giữ nguyên | Q2 | Quản lý, Admin |
    | Bắt đầu | Mới | Đang xử lý | đã có người được giao | người được giao, Admin |
    | Giải quyết | Đang xử lý | Đã giải quyết | có ghi chú (sau khi cắt khoảng trắng hai đầu) | người được giao, Admin |
    | Đóng | Đã giải quyết | Đã đóng | – | Quản lý, Admin |
    | Mở lại | Đã giải quyết | Đang xử lý | bây giờ ≤ thời điểm giải quyết + `ReopenDays` ngày; người sẽ được giao còn dưới ngưỡng (Q2) | Quản lý, Admin |

  - Mọi thao tác khác bị từ chối. Đã đóng là trạng thái cuối: không thao tác nào làm phiếu đổi nữa.
  - Mở lại: Quản lý giữ người đang được giao hoặc chọn người khác (ô "Giao cho" trên trang, mặc định là người đang được giao). Phiếu quay về Đang xử lý nên được tính lại vào tải của người được giao; người đó phải còn dưới `MaxActiveTickets` (Q2). Ghi chú và thời điểm giải quyết cũ giữ tới lần giải quyết sau.
  - Mỗi thao tác thành công (kể cả lập phiếu và phân công) ghi đúng một dòng `ticket_logs`: người làm, thao tác, trạng thái trước, trạng thái sau, ghi chú, thời điểm. Dòng nhật ký nằm cùng transaction với thay đổi của phiếu.
- **Tiền điều kiện:** phiếu tồn tại; người thao tác có quyền (Q6).
- **Hậu điều kiện:** phiếu ở trạng thái mới; giải quyết thì lưu `ResolvedAt`, `ResolutionNote`; đóng thì lưu `ClosedAt`; mở lại thì `AssignedAgentId` là người được chọn; có thêm một dòng nhật ký (mở lại: ghi chú là lý do, kèm tên người được giao nếu đổi); thời điểm thay đổi gần nhất là `At` của dòng nhật ký này, phiếu không lưu riêng (`06-erd.md` mục 5.4). Chuyển sang Đã đóng thì phát sự kiện `ITicketObserver` bên trong cùng transaction (L2, Q12 của TV2).
- **Vi phạm:**
  - Thao tác không hợp lệ ở trạng thái hiện tại → `BusinessRuleException`, mẫu "Phiếu yêu cầu {mã} đang ở trạng thái {trạng thái}, không thể {thao tác}.", ví dụ "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể mở lại."
  - Bắt đầu khi chưa có người được giao → `BusinessRuleException` "Phiếu yêu cầu 12 chưa được phân công, không thể bắt đầu xử lý."
  - Giải quyết không có ghi chú → `ValidationException` "Cần nhập ghi chú cách giải quyết."
  - Mở lại quá hạn → `BusinessRuleException` "Phiếu yêu cầu 12 chỉ mở lại được trong 7 ngày sau khi giải quyết (đến 17/11/2026 10:00)."
  - Mở lại mà người sẽ được giao đã giữ đủ 5 phiếu → `BusinessRuleException`, cùng câu với Q2: "Nhân viên Trần Văn Bình đang giữ 5 phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa 5 phiếu." Quản lý chọn người khác rồi làm lại.
- **Lớp/hàm:** mẫu State. Context `SupportTicket` có `Start`, `Resolve`, `Close`, `Reopen`, mỗi hàm chuyển cho trạng thái hiện tại. `TicketState` (abstract) mặc định từ chối mọi thao tác; `OpenState.Start`, `InProgressState.Resolve`, `ResolvedState.Close`, `ResolvedState.Reopen` override đúng thao tác hợp lệ; `ClosedState` không override gì nên mọi thao tác đều bị từ chối. `SupportTicket.MoveTo` đổi trạng thái rồi báo observer. Mở lại nhận thêm người được giao và số phiếu đang mở của người đó, ví dụ `Reopen(now, reopenDays, agent, activeCount, maxActive)` (chữ ký chốt ở M6): `ResolvedState.Reopen` kiểm hạn mở lại, rồi `agent.EnsureCanTake(activeCount, maxActive)`, kiểm hết rồi mới gán người và chuyển trạng thái. `TicketService.Reopen` đếm số phiếu đang mở của người được chọn (người đang giữ phiếu thì phiếu này chưa được tính, vì đang Đã giải quyết). Nhật ký: `TicketLog` + enum `TicketAction` (P2); `TicketService` ghi dòng nhật ký sau mỗi thao tác thành công, trong cùng `IUnitOfWork.Execute`.
- **Liên phân hệ:** chuyển sang Đã đóng kích hoạt L2: `GoodwillPointsObserver`, `InteractionLogger` (TV2) chạy trong cùng transaction; observer lỗi thì rollback cả việc đóng, phiếu vẫn Đã giải quyết.
- **Ca test:** TC1-01 (chuyển trạng thái hợp lệ), TC1-02 (giải quyết thiếu ghi chú), TC1-03 (Đã đóng bất biến), TC1-04 (mở lại đúng mốc / quá mốc), TC1-05 (mở lại cho người đủ tải); nhật ký và L2: TC1-11, TC1-12.
- **Giá trị biên:** `ReopenDays` = 7, giải quyết lúc 10/11/2026 10:00 → mở lại lúc 17/11/2026 10:00 được, 17/11/2026 10:01 bị từ chối. Ghi chú chỉ có khoảng trắng → lỗi như không có ghi chú. Mở lại giao cho người đang giữ 4 phiếu → được (thành 5); 5 phiếu → lỗi, phiếu vẫn Đã giải quyết.
- **So với code v1:** v1 mở lại luôn giữ người cũ và không xét ngưỡng (`Reopen(now, reopenDays)`). P2 thêm người được giao và kiểm Q2 như trên, khớp UC04 luồng D (`03-use-case.md` mục 5.1).

### Q2 – Tải tối đa và phân công
- **Phát biểu:**
  - Phiếu đang mở của một nhân viên = phiếu đang giao cho người đó ở trạng thái Mới hoặc Đang xử lý (`TicketState.IsActive`). Phiếu Đã giải quyết, Đã đóng không tính.
  - Mỗi nhân viên CSKH giữ tối đa `MaxActiveTickets` = 5 phiếu đang mở. Phân công thêm cho người đang giữ 5 phiếu bị từ chối.
  - Chỉ phân công, phân công lại phiếu Mới hoặc Đang xử lý; người nhận phải là nhân viên CSKH (`Agent`) đang hoạt động.
  - **Phân công tự động:** ứng viên là nhân viên CSKH đang hoạt động của bộ phận xử lý loại phiếu đó (Khiếu nại → Quan hệ khách hàng `GUEST`; Yêu cầu dịch vụ → Buồng phòng `HOUSE`; Sửa chữa → Kỹ thuật `ENG`) và đang giữ ít hơn 5 phiếu. Người đang giữ phiếu không phải ứng viên, nên phân công tự động luôn chuyển phiếu sang người khác. Chọn người giữ ít phiếu đang mở nhất; bằng nhau thì chọn người có mã nhỏ hơn, để cùng dữ liệu luôn ra cùng một người (test được).
  - **Phân công tay:** Quản lý chọn một nhân viên CSKH bất kỳ, kể cả ở bộ phận khác (điều người khi bộ phận quá tải); ngưỡng 5 phiếu vẫn áp dụng.
  - **Mở lại phiếu** (Q1) cũng là một lần giao việc: phiếu Đã giải quyết quay về Đang xử lý nên được tính lại vào tải. Người sẽ được giao (người cũ hoặc người Quản lý chọn) phải còn dưới 5 phiếu. Nhờ vậy không lúc nào có nhân viên giữ quá 5 phiếu đang mở.
- **Tiền điều kiện:** người thao tác là Quản lý hoặc Admin (Q6); phiếu ở trạng thái Mới hoặc Đang xử lý (phân công), hoặc Đã giải quyết (mở lại, Q1).
- **Hậu điều kiện:** `tickets.AssignedAgentId` = người được chọn; trạng thái không đổi; một dòng nhật ký "Phân công" (trạng thái trước = trạng thái sau).
- **Vi phạm:**
  - Người nhận đã giữ đủ 5 phiếu → `BusinessRuleException` "Nhân viên Trần Văn Bình đang giữ 5 phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa 5 phiếu."
  - Phân công tự động không có ứng viên → `BusinessRuleException` "Bộ phận Kỹ thuật không còn nhân viên nào nhận thêm được phiếu yêu cầu."; nếu phiếu đang có người giữ thì câu là "… không còn nhân viên nào khác nhận thêm được phiếu yêu cầu."
  - Phiếu Đã giải quyết hoặc Đã đóng → `BusinessRuleException` theo mẫu ở Q1, ví dụ "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể phân công."
  - Phân công lại cho chính người đang giữ phiếu → `BusinessRuleException` "Phiếu yêu cầu 12 đã giao cho Trần Văn Bình." Kiểm trước ngưỡng 5 phiếu, vì số phiếu đang mở của người đó đã tính cả phiếu này (sửa theo review PR #48, câu lỗi ghi tên theo review PR #51, 04/12).
- **Lớp/hàm:** `Agent.CanTake(activeCount, maxActive)` (lọc ứng viên), `Agent.EnsureCanTake(activeCount, maxActive)` (chặn), `SupportTicket.AssignTo(agent, activeCount, maxActive)` (kiểm trạng thái, kiểm người đang giữ rồi gọi `EnsureCanTake`), `SupportTicket.HandlingDepartmentCode` (override ở 3 lớp con). `TicketService.AutoAssign(actor, ticketId)` lấy danh sách ứng viên kèm số phiếu đang mở bằng **một** truy vấn `GROUP BY` (không N+1), để `Department.PickAssignee` chọn người theo quy tắc trên rồi gọi `AssignTo`; `TicketService.AssignManually(actor, ticketId, agentId)`.
- **Liên phân hệ:** không.
- **Ca test:** TC1-05 (ngưỡng 4 / 5 phiếu, khi phân công và khi mở lại); TC1-14 (Lễ tân phân công bị chặn, thuộc Q6).
- **Giá trị biên:** đang giữ 4 phiếu → được (thành 5); đang giữ 5 → lỗi. Giữ 4 phiếu đang mở + 3 phiếu Đã giải quyết → vẫn nhận được. Mở lại cho người đang giữ 5 phiếu → lỗi.
- **Ví dụ phân công tự động:** phiếu Sửa chữa; bộ phận Kỹ thuật có An (mã 7, 2 phiếu đang mở), Bình (mã 8, 1 phiếu), Cường (mã 9, 1 phiếu), Dũng (mã 10, 5 phiếu). Dũng bị loại vì đủ 5; Bình và Cường cùng 1 phiếu → chọn **Bình** (mã nhỏ hơn).
- **So với code v1:** v1 có 3 strategy phân công chọn theo cấu hình (`LeastLoaded` không xét bộ phận). Bản web bỏ 3 strategy (`docs/PLAN.md` mục 3.1), chỉ giữ một quy tắc cố định ở trên.

### Q3 – Hạn SLA và nâng mức ưu tiên theo hạng
- **Phát biểu:** lúc lập phiếu, theo thứ tự:
  1. **Nâng mức ưu tiên:** mức lưu = mức nhân viên chọn + số bậc nâng của hạng khách, tối đa là Khẩn.
  2. **Hạn SLA** = thời điểm lập + giờ chuẩn của loại phiếu × hệ số của mức ưu tiên **đã nâng** × hệ số SLA của hạng khách.

  | Loại phiếu | Giờ chuẩn | Bộ phận xử lý (Q2) |
  |---|---|---|
  | Khiếu nại | 24 | Quan hệ khách hàng |
  | Yêu cầu dịch vụ | 8 | Buồng phòng |
  | Sửa chữa | 12 | Kỹ thuật |

  | Mức ưu tiên | Thấp | Trung bình | Cao | Khẩn |
  |---|---|---|---|---|
  | Hệ số | 2,0 | 1,0 | 0,5 | 0,25 |

  | Hạng khách | Standard | Silver | Gold | VIP |
  |---|---|---|---|---|
  | Hệ số SLA | 1,0 | 0,9 | 0,75 | 0,5 |
  | Nâng ưu tiên | 0 bậc | 0 bậc | 1 bậc | 2 bậc |

  - Hệ số SLA và số bậc nâng thuộc hạng thành viên, do TV2 giữ (`MembershipTier.SlaFactor`, `PriorityBoost`; `01-khao-sat.md` mục 5.2). TV1 chỉ nhận hai con số qua `ICustomerDirectory`.
  - Mức ưu tiên và hạn SLA **chốt lúc lập**: khách lên hạng sau đó, hay phiếu được mở lại, đều không đổi hạn. Hạn là lời hẹn với khách lúc nhận phản ánh, và R2 chạy lại phải ra cùng số.
  - **Trễ SLA:** phiếu Mới hoặc Đang xử lý (kể cả phiếu đã mở lại) trễ khi bây giờ > hạn; phiếu Đã giải quyết hoặc Đã đóng trễ khi thời điểm giải quyết gần nhất > hạn. Đúng bằng hạn là kịp.
- **Tiền điều kiện:** khách tồn tại; loại phiếu có trong bảng đăng ký factory ở `Program.cs`.
- **Hậu điều kiện:** `tickets.Priority` (đã nâng) và `tickets.DueAt` được lưu. `frm102_nv_ticket_create` hiện hạn dự kiến trước khi lưu, tính bằng cùng hàm Domain.
- **Vi phạm:**
  - Khách không tồn tại → `BusinessRuleException` "Không tìm thấy khách hàng 31." (do `CustomerDirectory` của TV2 ném).
  - Thiếu tiêu đề → `ValidationException` "Cần nhập tiêu đề phiếu yêu cầu."
  - Phiếu Khiếu nại không có mô tả → `ValidationException` "Phiếu khiếu nại phải mô tả sự việc." (kiểm cùng lúc lập phiếu, trong `ComplaintTicket.Validate`).
- **Lớp/hàm:** constructor `SupportTicket` gọi `RaisePriority` (nâng mức) rồi `CalculateDueAt`; `SupportTicket.CalculateDueAt(slaFactor)`: `CreatedAt.AddHours(BaseSlaHours × PriorityMultiplier(Priority) × slaFactor)`; `BaseSlaHours` override ở 3 lớp con; `SupportTicket.IsOverdue(now)`. Lớp con do `TicketFactory` và 3 factory con tạo (Factory Method), nên service không `new` lớp phiếu cụ thể. Hạng lấy qua `ICustomerDirectory.GetSlaProfile(customerId)` → `CustomerSlaProfile(SlaFactor, PriorityBoost)`.
- **Liên phân hệ (L1):** `TicketService.CreateTicket` hỏi `ICustomerDirectory` (TV1 khai báo, TV2 cài `CustomerDirectory`). R2 lấy hạng theo lô cũng qua interface này.
- **Ca test:** TC1-06 (hạn SLA khớp bảng tính tay dưới), TC1-08 (nâng ưu tiên theo hạng, Fake `ICustomerDirectory`), TC1-10 (factory tạo đúng lớp con nên đúng giờ chuẩn), TC1-13 (R2 đếm phiếu trễ SLA).
- **Ví dụ tính tay** (cả 6 phiếu lập lúc 20/11/2026 08:00; đã chạy thử bằng đúng công thức của `SupportTicket.CalculateDueAt`, ra cùng kết quả):

  | # | Loại | Hạng | Mức chọn | Mức lưu | Phép tính | Số giờ | Hạn SLA |
  |---|---|---|---|---|---|---|---|
  | 1 | Khiếu nại | Gold | Trung bình | Cao | 24 × 0,5 × 0,75 | 9 | 20/11/2026 17:00 |
  | 2 | Khiếu nại | Silver | Trung bình | Trung bình | 24 × 1,0 × 0,9 | 21,6 (21 giờ 36 phút) | 21/11/2026 05:36 |
  | 3 | Yêu cầu dịch vụ | VIP | Cao | Khẩn (Cao + 2 bậc, chặn ở Khẩn) | 8 × 0,25 × 0,5 | 1 | 20/11/2026 09:00 |
  | 4 | Sửa chữa | Standard | Thấp | Thấp | 12 × 2,0 × 1,0 | 24 | 21/11/2026 08:00 |
  | 5 | Khiếu nại | VIP | Thấp | Cao | 24 × 0,5 × 0,5 | 6 | 20/11/2026 14:00 |
  | 6 | Sửa chữa | Gold | Khẩn | Khẩn | 12 × 0,25 × 0,75 | 2,25 (2 giờ 15 phút) | 20/11/2026 10:15 |

  Khách hạng cao được lợi hai lần: mức ưu tiên được nâng (hệ số nhỏ hơn) và còn nhân hệ số SLA của hạng. Đây là chủ đích: so phiếu 5 (VIP, chọn Thấp) với phiếu cùng loại của khách Standard chọn Thấp: 6 giờ so với 48 giờ.
- **Giá trị biên:** phiếu 1 (hạn 20/11/2026 17:00): giải quyết lúc 17:00 → không trễ; 17:01 → trễ. Mức nâng không vượt Khẩn (phiếu 3, phiếu 6).
- **So với code v1:** công thức hạn và nâng ưu tiên giữ nguyên. `IsOverdue` của v1 dùng `(ResolvedAt ?? now) > DueAt`, nên phiếu đã giải quyết kịp hạn rồi bị mở lại vẫn được coi là không trễ dù đang xử lý quá hạn. P2 sửa theo phát biểu ở trên (xét theo trạng thái hiện tại) và thêm một trường hợp vào TC1-06.

### Q4 – Phiếu sửa chữa gắn đúng phòng khách đang ở
- **Phát biểu:**
  - Phiếu Sửa chữa phải chọn một phòng, và phòng đó thuộc một lưu trú đang ở (booking trạng thái Đang ở) của chính khách ghi trên phiếu.
  - Phiếu Khiếu nại, Yêu cầu dịch vụ không bắt buộc chọn phòng.
  - Chỉ xét lúc lập phiếu: khách trả phòng sau đó thì phiếu vẫn được xử lý tiếp.
- **Tiền điều kiện:** đã chọn khách. Ô chọn phòng trên `frm102_nv_ticket_create` chỉ liệt kê các phòng khách đang ở (`IStayLookup.GetActiveRooms`); đây là lớp chặn ở trang.
- **Hậu điều kiện:** `tickets.RoomId` = phòng đã kiểm.
- **Vi phạm:**
  - Không chọn phòng → `ValidationException` "Phiếu sửa chữa phải chọn phòng cần sửa."
  - Phòng không thuộc lưu trú đang ở của khách → `BusinessRuleException` "Phòng đã chọn không thuộc lượt lưu trú đang ở của khách này."
- **Lớp/hàm:** constructor `MaintenanceTicket` (bắt buộc có phòng); `MaintenanceTicket.Validate(roomInActiveStay)` override `SupportTicket.Validate`. `TicketService.CreateTicket` hỏi `IStayLookup.IsRoomInActiveStay(customerId, roomId)` rồi gọi `ticket.Validate(...)` mà không biết lớp con là gì (đa hình; `ComplaintTicket.Validate` kiểm mô tả, `ServiceRequestTicket` dùng bản mặc định của lớp cha).
- **Liên phân hệ (L1):** `IStayLookup` (TV1 khai báo, TV2 cài `StayLookup`, đọc `bookings` trạng thái Đang ở).
- **Ca test:** TC1-07 (Fake `IStayLookup` trả `false` → lỗi; trả `true` → lập được).
- **Giá trị biên:** khách có booking phòng 305: Đang ở → được; Đã đặt (chưa nhận phòng) → lỗi; Đã trả phòng → lỗi. Phòng 305 đang có khách khác ở → lỗi. Các ca theo trạng thái booking này do `StayLookup` của TV2 quyết định (đọc `bookings`); TC1-07 dùng `FakeStayLookup` chỉ trả `true`/`false` nên không kiểm được, chúng thuộc test của phía cài đặt.

### Q5 – Ghi khảo sát hài lòng
- **Phát biểu:**
  - Phiếu khảo sát được hệ thống tạo ở trạng thái Chờ khi trả phòng (L3); nhân viên không tạo phiếu bằng tay. Mỗi lưu trú có tối đa một phiếu (`surveys.BookingId` UNIQUE).
  - Chỉ ghi kết quả cho phiếu đang Chờ. Ghi xong phiếu chuyển Đã khảo sát và không sửa lại.
  - Phải chấm đủ mọi tiêu chí đang dùng (`survey_criteria.IsActive`) tại lúc ghi, mỗi tiêu chí đúng một điểm; không chấm tiêu chí đã ngưng hoặc không tồn tại.
  - Điểm mỗi tiêu chí là số nguyên từ 1 đến 5. Góp ý không bắt buộc.
  - Điểm trung bình của phiếu = trung bình cộng điểm các tiêu chí; tính khi đọc, không lưu.
- **Tiền điều kiện:** phiếu tồn tại và đang Chờ; người thao tác thuộc vai trò bất kỳ (Q6).
- **Hậu điều kiện:** `surveys.Status` = Đã khảo sát, `CompletedAt` = bây giờ, `RecordedById` = người ghi, `Comment`; N dòng `survey_answers` (N = số tiêu chí đang dùng). Tất cả trong một transaction.
- **Vi phạm:**
  - Phiếu không còn Chờ → `BusinessRuleException` "Phiếu khảo sát 8 đã được ghi ngày 20/11/2026, không ghi lại được."
  - Thiếu tiêu chí → `ValidationException` "Chưa chấm điểm tiêu chí: Sạch sẽ, Ăn uống."
  - Điểm ngoài 1–5 → `ValidationException` "Điểm tiêu chí "Thái độ phục vụ" phải từ 1 đến 5."
  - Tiêu chí đã ngưng hoặc không tồn tại → `ValidationException` "Tiêu chí 9 không còn dùng trong phiếu khảo sát."
  - Một tiêu chí được chấm hai lần (gửi request bằng tay) → `ValidationException` "Tiêu chí "Sạch sẽ" được chấm hai lần."
  - (L3) Tạo phiếu Chờ cho lưu trú đã có phiếu → `BusinessRuleException` "Đặt phòng 15 đã có phiếu khảo sát."; ngoại lệ này làm `StayService.CheckOut` của TV2 rollback.
- **Lớp/hàm:** `SatisfactionSurvey` (gốc, giữ danh sách `SurveyAnswer`), `SatisfactionSurvey.Complete(...)` kiểm hết rồi mới gán; `SurveyCriterion`; enum `SurveyStatus`. `SurveyService` (ghi kết quả) và `SurveyScheduler` (cài `ISurveyScheduler.ScheduleFor(bookingId, checkedOutAt)`, tạo phiếu Chờ). Chữ ký chốt ở M6.
- **Liên phân hệ:** L3: phiếu Chờ do `StayService.CheckOut` (TV2) tạo qua `ISurveyScheduler` (TV2 khai báo, TV1 cài), cùng transaction với việc trả phòng. L6: điểm trung bình từng phiếu đi sang dashboard 360 qua `ICustomerCareStats.GetSurveyAverages`.
- **Ca test:** TC1-09 (thiếu tiêu chí; điểm 0 / 1 / 5 / 6). Luồng L3 do TV2 test (TC2-11, TC2-12).
- **Giá trị biên:** điểm 0 (lỗi) / 1 (được) / 5 (được) / 6 (lỗi). Có 5 tiêu chí đang dùng: chấm 4 (lỗi) / chấm 5 (được). Ghi lần thứ hai cho cùng phiếu → lỗi.
- **Ví dụ:** 5 tiêu chí chấm 5, 4, 4, 3, 5 → điểm trung bình (5 + 4 + 4 + 3 + 5) / 5 = **4,2**.
- **So với code v1:** v1 khảo sát theo phiếu yêu cầu, một điểm duy nhất, lớp nằm ở `Domain/Customers`. v2 viết lại theo lưu trú, chấm theo tiêu chí, chuyển sang `Domain/Surveys` (TV1).

### Q6 – Phân quyền theo ma trận ở tầng Service
- **Phát biểu:**
  - Quyền của từng vai trò theo ma trận ở mục 1.2. Service kiểm quyền trước khi ghi dữ liệu, và trước cả khi tra cứu trừ `Start`, `Resolve` (mục 1.3).
  - Admin vượt mọi quyền nhưng vẫn theo mọi quy tắc nghiệp vụ (mục 1.3).
  - Bắt đầu, giải quyết phiếu yêu cầu: chỉ nhân viên CSKH đang được giao phiếu đó, hoặc Admin. Quản lý và Lễ tân không làm hai việc này.
  - Quy tắc này dùng chung: TV1 viết nền (`Employee` + 3 lớp con) và quyền của phân hệ CSKH; TV2 viết `Receptionist` và kiểm quyền trong service của mình.
- **Tiền điều kiện:** người thao tác đã đăng nhập (cookie hợp lệ, tài khoản đang hoạt động).
- **Hậu điều kiện:** không đổi dữ liệu; chỉ cho phép hoặc chặn. Bị chặn thì không có gì được ghi (kiểm trước mọi lệnh ghi).
- **Vi phạm:** `AuthorizationException` với thông báo ở mục 1.2, ví dụ "Bạn không có quyền phân công phiếu yêu cầu.", "Chỉ nhân viên được giao mới bắt đầu, giải quyết được phiếu yêu cầu này."
- **Lớp/hàm:** `Employee` (abstract): các hàm `Can…()` trừu tượng và `EnsureCan…()`; `Administrator`, `Manager`, `Agent` (TV1), `Receptionist` (TV2) override. Bắt đầu, giải quyết: `actor.EnsureCanWorkOn(ticket.AssignedAgentId)`, trong đó `Agent` trả `true` khi mã người được giao bằng mã của mình, `Administrator` luôn `true`, `Manager` và `Receptionist` luôn `false`.
- **Liên phân hệ:** `Receptionist` (TV2) đi qua `TicketService` (TV1) dưới kiểu `Employee`, không ép kiểu (LSP).
- **Ca test:** TC1-14 (Lễ tân phân công bị chặn; CSKH bắt đầu phiếu của người khác bị chặn; Admin làm được cả hai). Phía TV2: TC2-14.
- **Giá trị biên:** nhân viên CSKH An bắt đầu phiếu giao cho An → được; phiếu giao cho Bình → `AuthorizationException`; phiếu chưa giao cho ai → `AuthorizationException` (An không phải người được giao). Admin bắt đầu phiếu chưa giao cho ai → qua Q6 nhưng bị Q1 chặn (`BusinessRuleException` "chưa được phân công"): ví dụ rõ nhất cho thứ tự "quyền trước, quy tắc sau".

## 4. Quy tắc phân hệ quan hệ khách hàng Q7–Q14 [TV2]
Thông báo lỗi lấy đúng từ code: `Reward`, `Campaign`, `MembershipTier` (PR #2); `Customer`, `Interaction`, `Booking`, `Room` (đợt 2, PR #5). Thông báo chép từ code còn chữ "chiến dịch", "ticket" được giữ nguyên tới khi code đổi sang "chương trình chăm sóc", "phiếu yêu cầu".

Cách cài: service tra cứu dữ liệu và kiểm quyền; lớp Domain quyết định và ném ngoại lệ. Quy tắc cần dữ liệu của nhiều đối tượng được viết thành hàm Domain nhận kết quả tra cứu làm tham số (ví dụ `Reward.EnsureCanRedeem(tier, balance)`). Mã ca test TC2-xx khớp ma trận ở `10-kiem-thu.md` mục 3. Cột "Code" ghi tình trạng triển khai của từng quy tắc.

| Mã | Quy tắc | Liên phân hệ | Lớp quyết định | Code | Ca test |
|---|---|---|---|---|---|
| Q7 | Hồ sơ khách hợp lệ và không trùng | | `Person`, `Customer` | có | TC2-01, TC2-02 |
| Q8 | Đặt phòng, nhận, trả, hủy đúng ngày và trạng thái | | `Booking`, `Room` | có | TC2-03, TC2-04 |
| Q9 | Tích điểm theo hạng, nâng hạng không bao giờ hạ | (L2 qua Q12) | `MembershipTier`, `Customer` | có | TC2-05, TC2-06, TC2-11 |
| Q10 | Đổi quà đúng điều kiện, điểm chốt lúc đổi | | `Reward`, `RewardRedemption`, `PointTransaction` | có | TC2-06, TC2-07, TC2-14 |
| Q11 | Chọn khách cho chương trình chăm sóc, ghi phản hồi đúng hạn | ✓ L4 (`ITicketQuery`) | `Campaign`, `ISegmentStrategy` | có | TC2-08, TC2-09, TC2-14 |
| Q12 | Đóng phiếu yêu cầu → điểm thiện chí, cùng giao dịch | ✓ L2 (`ITicketObserver`) | `GoodwillPointsObserver`, `PointTransaction` | đã có `ForGoodwill` và observer | integration L2 của TV1 |
| Q13 | Không xóa khách đã có lưu trú, phiếu yêu cầu, tương tác hoặc đã nằm trong chương trình chăm sóc | ✓ L5 (`ITicketQuery`) | `Customer` | có | TC2-10 |
| Q14 | Ghi nhận dịch vụ khách sạn chỉ cho khách đang ở, dịch vụ còn cung cấp, giá chốt lúc dùng | | `HotelService`, `ServiceUsage` | có | ngoài 14 mã TC2, xem mục 3.1 của `10-kiem-thu.md` |

### Q7 – Hồ sơ khách hợp lệ và không trùng
- **Phát biểu:**
  - Họ tên bắt buộc.
  - SĐT đúng 10 chữ số, bắt đầu bằng 0.
  - Email có đúng một `@`, có dấu chấm sau `@`, không có khoảng trắng.
  - Quốc tịch bắt buộc. Quốc tịch "Việt Nam" thì số giấy tờ là CCCD đúng 12 chữ số; quốc tịch khác thì là hộ chiếu 6–9 ký tự chữ (A–Z) và số (quyết định ở `docs/PROGRESS.md` mục 8).
  - Ngày sinh không bắt buộc; nếu nhập thì không sau ngày hiện tại.
  - Không hai khách nào trùng SĐT, email hoặc số giấy tờ.
- **Tiền điều kiện:** người thao tác là Lễ tân, Quản lý hoặc Admin (Q6).
- **Hậu điều kiện:** hồ sơ được lưu với giá trị đã cắt khoảng trắng hai đầu. Khách mới có hạng Standard.
- **Vi phạm:**
  - Sai định dạng hoặc thiếu trường → `ValidationException`, ví dụ "Số CCCD phải gồm đúng 12 chữ số.", "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."
  - Trùng → `BusinessRuleException`, ví dụ "Đã có khách khác dùng số điện thoại này."
  - Khi sửa hồ sơ thì không so trùng với chính khách đó.
- **Lớp/hàm:**
  - SĐT, email: `Person`.
  - Giấy tờ theo quốc tịch, ngày sinh: constructor và `UpdateProfile` của `Customer`. Kiểm tra hết rồi mới gán, để lỗi giữa chừng không để lại hồ sơ sửa dở.
  - Không trùng: `Customer.EnsureUnique(phoneTaken, emailTaken, identityTaken)`; `CustomerService` tra ba giá trị rồi truyền vào.
- **Liên phân hệ:** không.
- **Ca test:** TC2-01, TC2-02.
- **Giá trị biên:** SĐT 9 / 10 / 11 chữ số; CCCD 11 / 12 / 13 chữ số; hộ chiếu 5 / 6 / 9 / 10 ký tự; ngày sinh = hôm nay (được) / hôm nay + 1 (lỗi).

### Q8 – Đặt phòng, nhận phòng, trả phòng, hủy
- **Phát biểu:**
  - Khi đặt hoặc nhận phòng, kiểm tra hạn mức điểm theo Q9 trong cùng giao dịch. Từ chối nhận thì booking vẫn ở trạng thái Đã đặt và có thể hủy.
  - Ngày trả > ngày nhận; chỉ xét phần ngày.
  - Một phòng không có hai booking chưa hủy (Đã đặt hoặc Đang ở) chồng khoảng ngày. Khoảng ngày là nửa mở [nhận, trả): booking trả ngày 10 và booking nhận ngày 10 không chồng nhau.
  - Khách Đang ở đã qua ngày trả mà chưa trả phòng ("Quá hạn") vẫn giữ phòng hết đêm nay: khoảng của booking đó kéo tới [nhận, hôm nay + 1) cho tới khi lễ tân trả phòng (sửa 08/12). Đêm mai không bị giữ, vì khách quá hạn thường trả phòng trong ngày. Booking Đã đặt mà khách không đến thì không giữ phòng sau ngày trả.
  - Giá/đêm chốt bằng giá của loại phòng lúc đặt, không đổi theo bảng giá về sau.
  - Chỉ nhận phòng khi booking Đã đặt và hôm nay nằm trong [ngày nhận, ngày trả).
  - Chỉ trả phòng khi booking Đang ở. Trả sớm được và vẫn tính đủ số đêm đã đặt.
  - Chỉ hủy booking Đã đặt.
- **Tiền điều kiện:** người thao tác là Lễ tân, Quản lý hoặc Admin.
- **Hậu điều kiện:** booking ở trạng thái mới, có thời điểm và người làm. Máy trạng thái booking ở `08-hanh-vi.md` mục 4.
- **Vi phạm:**
  - Ngày sai → `ValidationException`, ví dụ "Ngày trả phòng phải sau ngày nhận phòng."
  - Trùng lịch, sai ngày nhận phòng, sai trạng thái → `BusinessRuleException`. Thông báo nêu số phòng hoặc mã booking và trạng thái hiện tại, ví dụ "Phòng 305 đã có đặt phòng từ 10/12/2026 đến 12/12/2026.", "Đặt phòng 15 đang ở trạng thái Đã hủy, không thể nhận phòng."
  - Phòng còn khách quá hạn → `BusinessRuleException` "Phòng 402 còn khách ở quá ngày trả phòng 04/12/2026 (đặt phòng 64). Trả phòng cho khách này trước." (ngày đã đặt của khách quá hạn đã qua, nên không dùng câu "đã có đặt phòng từ … đến …").
  - Nhận phòng khi phòng còn khách Đang ở → `BusinessRuleException` "Phòng 305 còn khách đang ở (đặt phòng 14). Trả phòng cho khách này trước."
- **Lớp/hàm:** constructor `Booking`, `Room.EnsureAvailable(from, to, bookings, today)` (hôm nay lấy từ `IClock` ở `StayService`), `Booking.HoldsRoomUntil(today)`, `IsOverdue(today)`, `Booking.CheckIn(now)`, `Room.EnsureVacant(bookings)` (nhận phòng bị từ chối khi phòng còn khách Đang ở), `CheckOut(now)`, `Cancel()`.
- **Liên phân hệ:** không (phiếu khảo sát khi trả phòng thuộc L3, xem UC08).
- **Ca test:** TC2-03, TC2-04.
- **Giá trị biên:** booking 10–12: đặt 11–13 (chồng, lỗi), 12–14 (nối tiếp, được); nhận phòng lúc 09/xx 23:59 (lỗi), 10/xx 00:00 (được), 12/xx 00:00 (lỗi). Khách Đang ở 02–04 chưa trả phòng: hôm nay 08 đặt 08–09 (lỗi), 09–10 (được); hôm nay 04 đặt 04–05 (được, khách đến hạn trả chứ chưa quá hạn).

### Q9 – Tích điểm và hạng thành viên
- **Phát biểu:**
  - Khi đặt và nhận, cộng điểm đã tích với điểm dự kiến của lượt mới và mọi lượt Đang ở của khách. Dùng giá đã chốt, hệ số VIP 2,0 và làm tròn xuống từng lượt. Tổng không được vượt 2.146.483.647 để dành 1.000.000 điểm thiện chí. Không tính các lượt Đã đặt khác.
  - Khi trả, kiểm lại điểm thực nhận và tổng tích lũy với giới hạn 2.147.483.647. Nếu vượt thì hoàn tác giao dịch.
  - Khi trả phòng, điểm = thành tiền / 10.000đ × hệ số tích điểm của hạng khách đang có trước khi trả phòng, làm tròn xuống (quyết định ở `docs/PROGRESS.md` mục 8).
  - Điểm đã tích = tổng các dòng sổ điểm lý do Lưu trú và Thiện chí. Điểm đã đổi quà không bị trừ khỏi con số này.
  - Hạng = hạng cao nhất có ngưỡng ≤ điểm đã tích (Standard 0, Silver 1.000, Gold 5.000, VIP 15.000). Một lần cộng điểm có thể lên nhiều bậc. Hạng không bao giờ hạ.
  - Hệ số tích điểm: Standard 1,0 · Silver 1,2 · Gold 1,5 · VIP 2,0.
- **Tiền điều kiện:** booking vừa chuyển sang Đã trả phòng (UC08 C2), hoặc phiếu yêu cầu vừa đóng (Q12).
- **Hậu điều kiện:** có đúng một dòng sổ điểm lý do Lưu trú gắn với booking; hạng khách đã được xét lại.
- **Vi phạm:** số tiền âm → `ValidationException` ("Số tiền tính điểm không được âm."). Điểm tính ra bằng 0 thì không ghi dòng sổ điểm (dòng sổ điểm phải khác 0); không coi là lỗi.
- **Lớp/hàm:**
  - `MembershipTier.PointsFor(amountVnd)` (đã có), `EarnRate` của 4 lớp hạng (đã có).
  - `Customer.EarnPoints(points)`: cộng điểm đã tích, xét hạng bằng `Next()`, trả `true` nếu lên hạng (đã có).
  - `PointTransaction.ForStay` (đã có).
- **Liên phân hệ:** không trực tiếp; điểm thiện chí từ L2 đi qua Q12 rồi dùng chung `Customer.EarnPoints`.
- **Ca test:** `MembershipTierTests` (đã có, 11 trường hợp); TC2-05, TC2-06, TC2-11.
- **Giá trị biên:** điểm đã tích 999 / 1.000 (Silver), 4.999 / 5.000 (Gold), 14.999 / 15.000 (VIP).
- **Ví dụ tính tay:** khách Silver ở 2 đêm × 1.250.000đ = 2.500.000đ → 250 × 1,2 = **300 điểm**. Khách Standard có 900 điểm đã tích, ở 1 đêm 5.000.000đ → +500 điểm → 1.400 điểm → lên Silver. Nếu lần ở đó là 42.000.000đ (+4.200 điểm) thì có 5.100 điểm → lên thẳng Gold, bỏ qua Silver.

### Q10 – Đổi quà
- **Phát biểu:**
  - Chỉ đổi được khi: quà còn áp dụng; còn hàng; hạng khách ≥ hạng tối thiểu của quà; số dư ≥ điểm quy đổi.
  - Điểm quy đổi chốt vào lượt đổi tại lúc đổi.
  - Số dư (tổng mọi dòng sổ điểm) không bao giờ âm.
  - Hủy lượt đổi: trả quà về kho và ghi một dòng hoàn điểm bằng đúng điểm đã đổi. Mỗi lượt chỉ hủy được một lần.
- **Tiền điều kiện:** người thao tác là Lễ tân, Quản lý hoặc Admin. Trong giao dịch, service đọc lại số dư, hạng và số lượng quà.
- **Hậu điều kiện:** lượt đổi Đã đổi; kho quà giảm 1; sổ điểm có thêm dòng −điểm quy đổi; hạng không đổi.
- **Vi phạm:** mọi điều kiện trên sai → `BusinessRuleException`, kiểm tra theo thứ tự còn áp dụng → còn hàng → hạng → điểm; kiểm tra xong mới trừ kho. Thông báo (từ code PR #2): "Quà "…" đã ngừng áp dụng.", "Quà "…" đã hết.", "Quà "…" dành cho hạng Gold trở lên; khách đang ở hạng Silver.", "Quà "…" cần 500 điểm; khách chỉ còn 499 điểm.", "Lượt đổi quà 8 đã bị hủy trước đó."
- **Lớp/hàm:** `Reward.EnsureCanRedeem`, `Reward.Redeem`, `Reward.CancelRedemption`, `RewardRedemption` (constructor `internal`, chỉ `Reward` tạo), `PointTransaction.ForRedemption`, `ForRefund`. Tất cả đã có. CSDL thêm `CHECK (Quantity >= 0)`.
- **Liên phân hệ:** không.
- **Ca test:** `RewardTests` (6), `PointTransactionTests` (3) đã có; TC2-06, TC2-07; RBAC ở TC2-14.
- **Giá trị biên:** số dư = điểm quy đổi (được) / điểm quy đổi − 1 (lỗi); số lượng còn 1 (được) / 0 (lỗi).

### Q11 – Chương trình chăm sóc
- **Phát biểu:**
  - Danh sách khách = khách thuộc phân khúc đã chọn (Strategy, tính theo ngày bắt đầu) ∩ khách đồng ý nhận ưu đãi − khách đang có khiếu nại chưa đóng.
  - Mỗi khách xuất hiện một lần trong một chương trình. Chương trình phải có ít nhất một khách.
  - Ngày kết thúc ≥ ngày bắt đầu.
  - Phản hồi ghi được tới hết ngày kết thúc; ghi lại thì thay phản hồi cũ.
  - Phản hồi ghi được cả trước ngày bắt đầu: ưu đãi được gửi ngay khi lưu chương trình, nên khách nhận được là trả lời được (TV1 góp ý ở PR #2, TV2 giữ có chủ ý).
  - "Tỷ lệ phản hồi" cuối BM7/frm206 (`Campaign.ResponseRate`) đếm mọi phản hồi, kể cả Từ chối. Tỷ lệ quan tâm và tỷ lệ đặt phòng của R4 do truy vấn báo cáo đếm từ `campaign_targets`.
  - Lúc lưu, khách nào vừa trở nên không đủ điều kiện thì bị loại, các khách còn lại vẫn được lưu và hệ thống báo khách bị loại.
  - Hai điểm "ít nhất một khách" và "loại khách lúc lưu" là quyết định ở `docs/PROGRESS.md` mục 8.
- **Tiền điều kiện:** tạo chương trình cần Quản lý hoặc Admin; ghi phản hồi thì mọi vai trò làm được (Q6).
- **Hậu điều kiện:** chương trình và danh sách khách được lưu trong một giao dịch; mỗi dòng có kênh và ngày gửi.
- **Vi phạm:**
  - Thiếu tên, ưu đãi hoặc phân khúc; ngày sai → `ValidationException` ("Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.").
  - Khách không đồng ý, đang khiếu nại, đã có trong danh sách; danh sách rỗng; ghi phản hồi sau ngày kết thúc hoặc cho khách ngoài danh sách → `BusinessRuleException` ("Khách 12 đang có khiếu nại chưa đóng.", "Chương trình "…" đã kết thúc ngày 31/12/2026.").
- **Lớp/hàm:**
  - Đã có: `Campaign.IsEligible`, `Campaign.AddTarget`, `Campaign.EnsureHasTargets`, `Campaign.RecordResponse`, `ISegmentStrategy` + `VipSegment`, `LapsedGuestSegment`, `BirthdayMonthSegment`.
  - Context: `CampaignService` (P3).
- **Liên phân hệ (L4):** "khách đang có khiếu nại chưa đóng" lấy từ phân hệ TV1 qua `ITicketQuery.GetCustomersWithOpenComplaints`, hỏi một lần cho cả danh sách. Chữ ký chốt ở M6.
- **Ca test:** `CampaignTests` (10), `SegmentStrategyTests` (11) đã có; TC2-08, TC2-09; RBAC ở TC2-14.
- **Giá trị biên:** lâu chưa quay lại: 180 ngày (có) / 179 ngày (không); sinh nhật với chương trình bắt đầu 01/12: sinh 01/12 và 31/12 (có), 30/11 (không); ghi phản hồi đúng ngày kết thúc (được) / ngày sau (lỗi).

### Q12 – Điểm thiện chí khi đóng phiếu yêu cầu
- **Phát biểu:**
  - Khi một phiếu yêu cầu chuyển sang Đã đóng, khách của phiếu được cộng điểm thiện chí theo loại phiếu (khiếu nại 50, loại khác 10) và được ghi một tương tác gắn với phiếu.
  - Hai việc này nằm trong cùng giao dịch với việc đóng phiếu.
  - Khi đóng phiếu, chỉ cộng điểm đã tích và điểm thiện chí sắp cấp, không tính điểm dự kiến của các lượt Đang ở. Nếu tổng vượt 2.147.483.647, hủy toàn bộ giao dịch đóng phiếu. Nếu khách dùng hết dự phòng 1.000.000 điểm và việc trả phòng làm vượt giới hạn, hủy toàn bộ giao dịch trả phòng (Q9).
  - Phiếu Đã đóng không mở lại được (Q1), nên mỗi phiếu cho điểm thiện chí tối đa một lần.
- **Tiền điều kiện:** phân hệ TV1 đã đổi trạng thái phiếu và phát sự kiện `ITicketObserver` bên trong giao dịch.
- **Hậu điều kiện:** sổ điểm có một dòng lý do Thiện chí gắn `TicketId`; điểm đã tích tăng nên hạng có thể được nâng (Q9); có một tương tác.
- **Vi phạm:** bước của TV2 lỗi → ngoại lệ (`DomainException` hoặc `DataAccessException`) đi ngược lên `TicketService`, **rollback cả việc đóng phiếu** (luồng L2). Phiếu vẫn Đã giải quyết, quản lý đóng lại sau.
- **Lớp/hàm:**
  - TV2: `GoodwillPointsObserver`, `InteractionLogger` (P3), `PointTransaction.ForGoodwill` (đã có).
  - TV1: `SupportTicket.GoodwillPoints` (số điểm theo loại phiếu).
  - Observer chỉ làm việc khi trạng thái mới là Đã đóng.
  - Tương tác do observer ghi có kênh Hệ thống (`System`) và không gắn nhân viên. `Interaction` bắt buộc: kênh `System` ⇔ không có `EmployeeId`; tương tác ghi tay (Lễ tân, Điện thoại, Email) phải có nhân viên ghi nhận (`ValidationException`).
- **Liên phân hệ (L2):** nhận sự kiện qua `ITicketObserver` (TV1 khai báo, TV2 cài).
- **Ca test:** integration của TV1 cho luồng L2 (đầy đủ và rollback).
- **Giá trị biên:** không có.

### Q13 – Không xóa khách đã có lưu trú, phiếu yêu cầu, tương tác hoặc đã nằm trong chương trình chăm sóc
- **Phát biểu:**
  - Không xóa khách đã có ít nhất một booking (mọi trạng thái, kể cả Đã hủy), ít nhất một phiếu yêu cầu (mọi trạng thái), ít nhất một tương tác (kể cả ghi tay), hoặc đã nằm trong ít nhất một chương trình chăm sóc (mọi phản hồi, kể cả chưa phản hồi).
  - Lý do: các bảng `bookings`, `tickets`, `point_transactions`, `interactions`, `campaign_targets` trỏ tới khách; xóa khách làm mất lịch sử CRM và số liệu báo cáo R4.
  - PLAN 5.3 chỉ ghi "lưu trú hoặc ticket". Phần "đã nằm trong chương trình" thêm vào để khách chưa ở lần nào nhưng đã được chọn vào chương trình (ví dụ "Sinh nhật trong tháng") bị Domain chặn với thông báo rõ ràng, thay vì lỗi khóa ngoại của CSDL (`06-erd.md` mục 3.5; TV1 + TV2 duyệt ở PR #3).
  - Phần "đã có tương tác" thêm ngày 04/12 vì cùng lý do: khách mới chỉ được ghi tương tác tay (F5.2.5) cũng bị khóa ngoại `interactions.CustomerId` chặn (`docs/PROGRESS.md` mục 8).
- **Tiền điều kiện:** người thao tác là Quản lý hoặc Admin (Q6).
- **Hậu điều kiện:** khách bị xóa, hoặc không có gì thay đổi.
- **Vi phạm:** còn booking, phiếu yêu cầu, tương tác hoặc chương trình → `BusinessRuleException` nêu lý do, ví dụ "Không xóa được khách Nguyễn Văn An vì đã có phiếu yêu cầu, đã nằm trong chương trình chăm sóc."; thiếu quyền → `AuthorizationException`. Khóa ngoại `ON DELETE RESTRICT` là lớp chặn thứ hai ở CSDL.
- **Lớp/hàm:** `Customer.EnsureCanBeDeleted(hasStays, hasTickets, inCampaigns, hasInteractions)` (đã có; bản v1 chỉ xét phiếu yêu cầu chưa đóng). `CustomerService` tra cứu bốn giá trị rồi gọi hàm này; `hasStays`, `inCampaigns`, `hasInteractions` đọc từ bảng của TV2 (`bookings`, `campaign_targets`, `interactions`).
- **Liên phân hệ (L5):** "khách có phiếu yêu cầu không" hỏi phân hệ TV1 qua `ITicketQuery.HasAnyTicket`.
- **Ca test:** TC2-10.
- **Giá trị biên:** không có booking, phiếu yêu cầu, chương trình (xóa được) / 1 booking Đã hủy (lỗi) / 1 phiếu Đã đóng (lỗi) / chỉ nằm trong 1 chương trình, chưa phản hồi (lỗi) / chỉ có 1 tương tác ghi tay (lỗi).

### Q14 – Ghi nhận dịch vụ khách sạn (F6.3, UC08)
- **Trang áp dụng** — Admin quản lý danh mục tại `frm208_dm_service`. Admin, Quản lý và Lễ tân ghi lượt dùng tại chi tiết `frm203_nv_stay`.
- **Phát biểu:**
  - Nhân viên ghi nhận khách đã dùng một dịch vụ của khách sạn (giặt ủi, spa, ăn uống, đưa đón) trong lần ở của họ. Chỉ ghi nhận khi booking đang ở trạng thái Đang ở, dịch vụ còn cung cấp và số lượng lớn hơn 0.
  - Giá một đơn vị được chép từ danh mục vào lượt dùng (`service_usages.UnitPrice`) và giữ nguyên, nên đổi giá danh mục không làm đổi tiền dịch vụ của các lần ở cũ (`06-erd.md` mục 6).
  - Phạm vi: chỉ ghi nhận và hiện tổng tiền dịch vụ ở chi tiết lưu trú. Không gộp vào hóa đơn trả phòng, không đụng luồng L3 (việc thu tiền vẫn ngoài phạm vi, `01-khao-sat.md` mục 7).
- **Tiền điều kiện:** ghi nhận do Admin, Quản lý hoặc Lễ tân (`CanManageStays`); thêm, sửa danh mục dịch vụ do Admin (`CanManageCatalogs`), cùng quyền với danh mục phòng và quà (Q6). Dùng lại hai quyền sẵn có nên không thêm hàm quyền cho `Employee`.
- **Hậu điều kiện:** có thêm một dòng `service_usages`, hoặc không có gì thay đổi. Mỗi lượt lưu mã nhân viên thao tác (`RecordedById`) và thời điểm ghi (`UsedAt`). Lượt dùng chỉ được thêm, không sửa, không xóa. Khách có thể dùng lại cùng dịch vụ trong một lần ở.
- **Kiểm tra khi gửi lại (D8)** — Trong giao dịch ghi, hệ thống đối chiếu số lượt dịch vụ trên biểu mẫu với số lượt hiện tại của đặt phòng trong CSDL. Nếu hai số khác nhau, hệ thống từ chối ghi và yêu cầu đóng hộp thoại, kiểm tra danh sách rồi ghi lại nếu cần.
- **Vi phạm:**
  - Booking chưa nhận phòng hoặc đã trả phòng → `BusinessRuleException` "Chỉ ghi nhận dịch vụ cho khách đang ở khách sạn."
  - Dịch vụ đã ngừng cung cấp → `BusinessRuleException` "Dịch vụ {tên} đã ngừng cung cấp."
  - Số lượng không dương → `ValidationException` "Số lượng dịch vụ phải lớn hơn 0."
  - Không có booking hoặc dịch vụ với mã này → `BusinessRuleException` "Không tìm thấy đặt phòng {mã}." / "Không tìm thấy dịch vụ {mã}."
  - Trùng tên dịch vụ khi lưu danh mục → `BusinessRuleException` "Tên dịch vụ {tên} đã được dùng."
- **Lớp/hàm:** `HotelService.RecordUsage(booking, quantity, now, recordedById)` quyết định và tạo `ServiceUsage`; `HotelService.EnsureNameUnique(nameTaken)`. `HotelServiceService.RecordUsage` kiểm quyền, tra cứu booking và dịch vụ rồi gọi hàm Domain, trong một transaction (`IUnitOfWork.Execute`).
- **Liên phân hệ:** không. Booking và dịch vụ cùng của phân hệ TV2.
- **Ca test:** ngoài 14 ca của PLAN 5.8: `HotelServiceTests` (unit, 15 test), `HotelServiceRepositoryTests`, `HotelServiceServiceTests` (integration, 20 test).
- **Giá trị biên:** số lượng 0 / 1 (hợp lệ); booking Đã đặt / Đang ở / Đã trả; dịch vụ còn / ngừng; giá danh mục đổi sau khi ghi nhận (lượt cũ giữ giá cũ).

### Việc phát sinh cho code [TV2]
- ~~Đợt 2 (`Customer`, `Booking`): cài Q7 theo quốc tịch, Q9 `EarnPoints`, Q13 theo `hasStays`/`hasTickets`/`inCampaigns`, `Booking.CheckOut(now)`.~~ Xong 26/11 (nhánh `tv2/domain-2`); còn `Receptionist`, chờ TV1 viết lại `Employee`.

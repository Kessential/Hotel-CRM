---
paths:
  - "src/HotelCRM.GUI/**"
---

# Quy ước tầng giao diện web (GUI)

Nguồn: `CLAUDE.md` (Kiến trúc; Ngôn ngữ và định dạng), `docs/PLAN.md` mục 5.1, `docs/analysis/07-thiet-ke-lop.md` mục 5. Chỗ nào khác `CLAUDE.md` thì theo `CLAUDE.md`.

## Trang (PageModel)
- Trang chỉ gọi service của BLL. Không có SQL, không có quy tắc nghiệp vụ, không dùng repository hay `UnitOfWork`.
- GUI chỉ tham chiếu DAL ở `Program.cs` (để `new` repository, `UnitOfWork`).
- Mọi handler (`OnGet…`, `OnPost…`) trả `IActionResult` và bọc trong `ErrorHandler.Run(this, () => …, onRefused)`. Không tự viết `try/catch` trong trang, không `catch {}` rỗng, không đưa `exception.ToString()` lên trang.
  - `OnGet…`: luôn truyền `onRefused` chuyển về trang cha (danh sách hoặc `frm001_main`).
  - `OnPost…`: trang có dữ liệu nạp thì `onRefused` nạp lại dữ liệu rồi `Page()`; trang không có dữ liệu nạp để mặc định.
- Ô nhập gắn vào lớp InputModel của GUI (`[BindProperty] Input`, `asp-for="Input.Title"`), không gắn thẳng vào Entity. Lỗi cạnh ô: `is-invalid` + `invalid-feedback`, gắn `aria-describedby`.
- Thời điểm "bây giờ": chỉ `SystemClock` (cài `IClock`) gọi `DateTime.Now`. Trang không truyền `now` cho service.

## Đăng nhập, quyền, bảo mật
- Cookie chỉ chứa mã nhân viên; mỗi request nạp `Employee` và truyền làm `actor` cho service. Không biến tĩnh giữ người đăng nhập.
- `[Authorize]`, ẩn hay khóa nút chỉ là lớp chặn thứ hai; service vẫn gọi `actor.EnsureCan…()`.
- Giữ antiforgery mặc định của Razor Pages (form POST dùng tag helper `<form method="post">`).
- Không `Html.Raw` với dữ liệu người dùng nhập. Cột sắp xếp lấy từ danh sách cho phép.

## `Program.cs` (Composition Root)
- Tự `new` từng đối tượng; dựng theo request (mỗi request một `UnitOfWork`). Container của ASP.NET Core chỉ giao đối tượng đã tạo (`AddScoped(sp => …)`). Không thêm thư viện DI, không Singleton cấu hình.
- Cấu hình đọc một lần từ `appsettings.json` rồi truyền qua constructor (`BusinessSettings`).
- Thêm loại phiếu, phân khúc, observer = thêm một lớp + một dòng đăng ký; không `switch` theo tên.
- Mỗi người chỉ thêm dòng trong khối chú thích của mình (`// --- [TV1] … ---`, `// --- [TV2] … ---`).

## Tên trang và giao diện (PLAN 5.1)
- Tên trang `frm` + 3 số + `_dm_`/`_nv_`/`_bc_` + tên tiếng Anh; 0xx chung, 1xx TV1, 2xx TV2. File `Pages/frm201_dm_customer.cshtml`, lớp `frm201_dm_customerModel`, đường dẫn `/frm201_dm_customer`; trang chi tiết dùng `?id=`. `.editorconfig` tắt quy tắc PascalCase cho lớp trong `Pages/`.
- Chữ trên giao diện, thông báo tiếng Việt; dùng "Phiếu yêu cầu" (code `SupportTicket`), "Chương trình chăm sóc" (code `Campaign`). Tiền `#,##0` căn phải; ngày `dd/MM/yyyy`.
- Chỉ giao diện sáng, chỉ máy tính (từ 1280px), tông Navy & đồng thau.
- Thêm/sửa bằng Bootstrap modal, nút "Thực hiện" / "Hủy bỏ"; server báo lỗi thì mở lại modal kèm lỗi.
- Modal xác nhận xóa, hủy hoặc khóa: tiêu đề dạng câu hỏi, nút đỏ ghi đúng hành động ("Khóa tài khoản", "Hủy đặt phòng"), nút đóng ghi "Quay lại". Thao tác theo trạng thái của từng dòng trong bảng chỉ hiện nút mà trạng thái cho phép.
- Bảng dùng chung một thành phần (của TV2); thông báo qua toast đọc `TempData`.
- Thư viện giao diện là file tĩnh trong `wwwroot/lib`, không dùng npm.

## Sau khi thêm hoặc sửa trang
- Chạy `dotnet run --project src/HotelCRM.GUI`, mở `http://localhost:5080`, bấm thử; báo người dùng trang nào cần mở và bấm gì.

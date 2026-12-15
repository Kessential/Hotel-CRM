# Hotel-CRM

Phần mềm quản lý dịch vụ chăm sóc khách hàng cho khách sạn: phiếu yêu cầu, khách hàng, đặt phòng, khảo sát hài lòng
và báo cáo. Viết bằng C# / .NET 10, ASP.NET Core Razor Pages (chạy tại máy, mở bằng trình duyệt), SQLite, test xUnit.

## Chạy từ mã nguồn

Cần .NET 10 SDK.

```
dotnet build HotelCRM.sln
dotnet test HotelCRM.sln
dotnet run --project src/HotelCRM.GUI
```

Sau đó mở `http://localhost:5080`. Lần chạy đầu, app tạo `hotel.db` cạnh file chạy từ `Database/schema.sql` và
`Database/seed.sql`. Muốn quay lại dữ liệu mẫu ban đầu thì tắt app, xóa `hotel.db` rồi chạy lại.

## Chạy bản đóng gói (không cần cài .NET)

Bản đóng gói có sẵn mọi thứ trong một thư mục: .NET runtime, thư viện SQLite, `wwwroot` (Bootstrap, icon, font) và
`Database/*.sql`. Máy chạy không cần cài .NET và không cần Internet. Đóng gói từ thư mục gốc của repo, cho Windows
hoặc Linux:

```
dotnet publish src/HotelCRM.GUI -c Release -r win-x64 --self-contained
dotnet publish src/HotelCRM.GUI -c Release -r linux-x64 --self-contained
```

Kết quả nằm ở `src/HotelCRM.GUI/bin/Release/net10.0/<win-x64|linux-x64>/publish/` (khoảng 120 MB); thêm
`-o <thư mục>` để đặt ở chỗ khác. Các bước chạy:

1. Chép cả thư mục `publish` sang máy cần chạy.
2. Chạy `HotelCRM.GUI.exe` (Windows) hoặc `./HotelCRM.GUI` (Linux). Đứng ở thư mục nào để chạy cũng được, vì app tự
   tìm các file nằm cạnh nó.
3. Mở `http://localhost:5080` và đăng nhập bằng một tài khoản mẫu ở dưới.

Lần chạy đầu, app tạo `hotel.db` cạnh file chạy; thư mục `logs/` được tạo khi có lỗi đầu tiên. Muốn quay lại dữ liệu
mẫu ban đầu thì tắt app rồi xóa `hotel.db`.

Linux cần thư viện ICU (`libicu`). Các bản Linux có giao diện đồ họa đã có sẵn; bản tối giản có thể phải cài thêm
(Debian/Ubuntu: gói `libicuNN`, ví dụ `apt install libicu76` trên Debian 13). Windows không cần cài gì.

## Chạy test

```
dotnet test HotelCRM.sln
```

575 test chạy trong vài giây và chỉ cần .NET 10 SDK: không phải cài CSDL, không phải bật app, không phải cấu hình.

- Unit test (313) dùng các lớp giả viết tay và đồng hồ cố định, không mở CSDL.
- Integration test (262) chạy trên file SQLite tạm, tạo từ `Database/schema.sql` rồi nạp `Database/seed.sql` hoặc một
  bộ dữ liệu nhỏ của riêng test, chạy xong thì xóa. Không đụng tới `hotel.db` của app.

28 ca kiểm thử trong bản thiết kế được gắn mã `TC1-01` đến `TC1-14` (chăm sóc và hỗ trợ khách hàng) và `TC2-01` đến
`TC2-14` (quan hệ khách hàng). `docs/analysis/10-kiem-thu.md` ghi mỗi ca kiểm gì và giá trị kỳ vọng lấy từ đâu. Một ca
có thể gồm nhiều test.

```
dotnet test HotelCRM.sln --filter "TC=TC1-11"
dotnet test HotelCRM.sln --filter "TC~TC"
dotnet test HotelCRM.sln --filter "FullyQualifiedName!~Integration"
```

Lệnh thứ nhất chạy một ca (đóng phiếu yêu cầu với các observer thật), lệnh thứ hai chạy cả 28 ca, lệnh thứ ba chỉ chạy
unit test.

## Tài khoản mẫu

Các tài khoản này chỉ có trong dữ liệu mẫu (`Database/seed.sql`). Tên đăng nhập không phân biệt chữ hoa, chữ thường.

| Tên đăng nhập | Mật khẩu | Vai trò | Họ tên | Phòng ban |
|---|---|---|---|---|
| `admin` | `Admin@123` | Quản trị hệ thống | Phạm Quốc Huy | Quan hệ khách hàng |
| `quanly` | `QuanLy@123` | Quản lý | Trần Thị Mai | Quan hệ khách hàng |
| `letan` | `LeTan@123` | Lễ tân | Hoàng Thu Hà | Quan hệ khách hàng |
| `an` | `An@12345` | Nhân viên CSKH | Nguyễn Văn An | Quan hệ khách hàng |
| `binh` | `Binh@123` | Nhân viên CSKH | Trần Văn Bình | Buồng phòng |
| `cuong` | `Cuong@123` | Nhân viên CSKH | Lê Văn Cường | Kỹ thuật |
| `dung` | `Dung@123` | Nhân viên CSKH | Phạm Thị Dung | Quan hệ khách hàng |
| `hanh` | `Hanh@123` | Nhân viên CSKH | Đỗ Thị Hạnh | Buồng phòng |
| `khoa` | `Khoa@123` | Nhân viên CSKH, đã khóa: không đăng nhập được | Vũ Đăng Khoa | Kỹ thuật |

Mật khẩu lưu dưới dạng hash PBKDF2-SHA256 có salt. Muốn tạo hash cho tài khoản mới, chạy từ thư mục gốc của repo:

```
dotnet run tools/HashPassword.cs -- <mật khẩu>
```

## Dữ liệu mẫu

`Database/seed.sql` có 840 dòng trong 19 bảng, viết theo tình hình một khách sạn vào khoảng ngày 03/12/2026. App dùng
đồng hồ thật, nên chạy vào ngày muộn hơn thì các lưu trú đang ở sẽ hiện quá hạn và các đặt phòng sắp tới sẽ gần lại.

Khách hàng, lưu trú, dịch vụ khách sạn, điểm và chương trình chăm sóc:

| Dữ liệu | Số dòng | Nội dung |
|---|---|---|
| Khách hàng | 30 | đủ bốn hạng: 3 VIP, 5 Gold, 8 Silver, 14 Standard; một số khách không đồng ý nhận tin tiếp thị |
| Loại phòng và phòng | 4 và 50 | phòng 101-605 trên sáu tầng; giá "Deluxe đôi" tăng từ 01/11/2026, các đặt phòng cũ giữ giá cũ |
| Đặt phòng | 67 | ngày nhận phòng từ tháng 4/2026 đến tháng 1/2027: 53 đã trả phòng, 5 đang ở, 5 đã đặt, 4 đã hủy |
| Dịch vụ khách sạn và lượt dùng | 9 và 10 | bốn nhóm, một dịch vụ đã ngừng; lượt dùng ghi ở 7 lưu trú |
| Sổ điểm | 95 | 53 dòng lưu trú, 28 dòng thiện chí (mỗi phiếu đã đóng một dòng), 14 dòng đổi quà và hoàn điểm |
| Tương tác | 97 | 69 dòng tại quầy, điện thoại và email, 28 dòng do hệ thống ghi khi đóng phiếu |
| Quà và lượt đổi | 7 và 12 | một quà đã hết, một quà đã ngừng; 2 lượt đổi đã hủy |
| Chương trình chăm sóc và khách nhận | 3 và 11 | một chương trình kết thúc ngày 31/10, hai chương trình kéo sang tháng 12; một số khách chưa phản hồi |

Các bảng còn lại là nhân viên, phiếu yêu cầu và khảo sát: 3 phòng ban, 9 nhân viên, 40 phiếu yêu cầu (28 đã đóng, 3 đã
giải quyết, 4 đang xử lý, 5 mới) với 173 dòng nhật ký, 5 tiêu chí khảo sát và 40 phiếu khảo sát (35 đã trả lời, 5 đang
chờ) với 175 câu trả lời.

Những dòng tiện để thử:

- Khách "Nguyễn Văn An" (mã 12): hạng Standard, 920 điểm. Thêm một lưu trú được 500 điểm là khách lên hạng Silver.
- Khách "Kiều Thị Thảo" (mã 23): hạng Standard, 960 điểm, đang ở phòng 402; trả phòng thì được cộng 500 điểm.
- Phòng 305 không có đặt phòng nào từ 03/12/2026 trở đi, nên đặt và nhận phòng được ngay.
- Đặt phòng 58 đang ở và có ba dòng dịch vụ (1.710.000 đ), xem ở trang chi tiết lưu trú.

## Các trang chăm sóc và hỗ trợ khách hàng

| Trang | Dùng để làm gì | Ai được làm |
|---|---|---|
| `/frm101_dm_staff` "Phòng ban & nhân viên" | phòng ban, nhân viên và phiếu mỗi người đang giữ; khóa tài khoản | `admin` thêm, sửa; `quanly` xem |
| `/frm102_nv_ticket_create` "Lập phiếu yêu cầu" | lập phiếu; thấy mức ưu tiên và hạn xử lý trước khi lưu | mọi vai trò |
| `/frm103_nv_ticket_search` "Tra cứu & phân công" | tìm phiếu; giao phiếu cho nhân viên hoặc để app tự chọn | mọi vai trò tìm được; `admin`, `quanly` phân công |
| `/frm104_nv_ticket_process` "Xử lý phiếu yêu cầu" | bắt đầu, giải quyết, đóng, mở lại; nhật ký của phiếu | người đang giữ phiếu bắt đầu và giải quyết; `quanly` đóng và mở lại; `admin` làm được cả hai |
| `/frm105_nv_survey` "Phiếu khảo sát" | nhập điểm khách chấm sau khi trả phòng | mọi vai trò |
| `/frm106_bc_customer_care` "Báo cáo CSKH" | báo cáo R1, R2, xuất Excel | `admin`, `quanly` |

Quyền không chỉ chặn bằng cách ẩn menu hay nút: service từ chối mọi thao tác mà vai trò đó không được làm, kể cả khi
yêu cầu được gửi bằng tay.

Hạn xử lý của một phiếu bằng giờ chuẩn theo loại (Khiếu nại 24 giờ, Yêu cầu dịch vụ 8 giờ, Sửa chữa 12 giờ) nhân với
hệ số của mức ưu tiên và hệ số của hạng khách. Khách Gold được nâng một mức ưu tiên, khách VIP được nâng hai mức. Mức
ưu tiên và hạn được chốt lúc lập phiếu, khách đổi hạng về sau cũng không làm chúng thay đổi.

Thử nhanh: đăng nhập `quanly`, mở phiếu 30 (Khiếu nại, đã giải quyết) ở `/frm104_nv_ticket_process?id=30` rồi đóng
phiếu. Khách được cộng 50 điểm thiện chí và có thêm một dòng tương tác, xem được ở trang hồ sơ khách.

## Báo cáo chăm sóc khách hàng

Trang "Báo cáo CSKH" (`/frm106_bc_customer_care`), chỉ dành cho `admin` và `quanly`. Khoảng ngày lọc theo ngày lập
phiếu, tính cả hai đầu. Để trống thì lấy từ ngày đầu tháng trước đến hôm nay.

| Báo cáo | Mỗi dòng là | Số liệu | Nút xuất Excel |
|---|---|---|---|
| R1 "Hiệu suất nhân viên CSKH" | một nhân viên CSKH | số phiếu được giao, đã giải quyết, giờ xử lý trung bình, trễ SLA | "Xuất Excel hiệu suất" |
| R2 "Phiếu yêu cầu và SLA" | một loại phiếu, một tháng hoặc một hạng khách (ba bảng), kèm biểu đồ theo loại | số phiếu, số phiếu trễ, tỷ lệ trễ; bảng theo loại tách thêm đúng hạn hay trễ, đã giải quyết hay còn mở | "Xuất Excel SLA" |

Cách đếm:

- Phiếu trễ là phiếu giải quyết sau hạn, hoặc phiếu còn mở mà đã quá hạn. Giải quyết đúng thời điểm hết hạn là kịp.
  Phiếu mở lại được tính là còn mở.
- Phiếu còn mở được xét trễ tại thời điểm tải trang, nên số liệu thay đổi trong ngày.
- Giờ xử lý tính từ lúc lập phiếu đến lần giải quyết gần nhất. Dòng tổng lấy trung bình trên mọi phiếu đã giải quyết,
  không phải trung bình của các nhân viên.
- R1 chỉ đếm phiếu đã giao cho nhân viên CSKH. R2 đếm mọi phiếu, nên tổng có thể lớn hơn.
- Hạng khách trong R2 là hạng hiện tại, không phải hạng lúc lập phiếu.

Mỗi nút tải về một file `.xlsx` theo khoảng ngày đang xem, có tiêu đề, khoảng ngày, ngày xuất và dòng tổng. File R2 có
mỗi bảng một sheet.

## Báo cáo khách hàng

Trang "Báo cáo & dashboard 360" (`/frm207_bc_customer_360`), chỉ dành cho `admin` và `quanly`. Mỗi báo cáo một tab, có
bộ lọc riêng, dòng tổng và nút "Xuất Excel".

| Tab | Báo cáo | Bộ lọc | Số liệu |
|---|---|---|---|
| "Theo hạng" | khách hàng theo hạng, kèm hai biểu đồ | khoảng ngày trả phòng | số khách, tổng chi tiêu, điểm đã tích, điểm đã đổi |
| "Chương trình" | hiệu quả chương trình chăm sóc | khoảng ngày bắt đầu | số khách nhận, số phản hồi, quan tâm, đặt phòng, tỷ lệ phản hồi, tỷ lệ đặt phòng |
| "Khách hàng 360" | mỗi khách một dòng | tên, số điện thoại hoặc email; hạng | số lần ở, tổng chi tiêu, số phiếu yêu cầu, số khiếu nại, điểm khảo sát trung bình |

Cách đếm:

- Chi tiêu chỉ tính đặt phòng đã trả phòng: số đêm x giá mỗi đêm đã chốt lúc đặt.
- Khoảng ngày của tab "Theo hạng" giới hạn chi tiêu và điểm. Số khách là số khách hiện đang ở từng hạng.
- Điểm đã tích là các dòng lưu trú và thiện chí trong sổ điểm. Điểm đã đổi là các lượt đổi chưa hủy, tính theo ngày
  đổi.
- Tỷ lệ phản hồi tính mọi phản hồi, kể cả từ chối, trên tổng số khách nhận của chương trình.
- Điểm khảo sát trung bình của một khách là trung bình các phiếu khảo sát khách đã trả lời; chưa có phiếu nào thì để
  trống.

"Xuất Excel" tải về file `.xlsx` gồm mọi dòng theo bộ lọc đang dùng (không chỉ trang đang xem), có ngày xuất và dòng
tổng. Số lượng và tiền vẫn là kiểu số trong file, nên cộng và sắp xếp được.

## Việc dùng AI

Nhóm dùng Claude (Claude Code của Anthropic) trong suốt quá trình làm project: trao đổi về thiết kế, soạn và sửa code,
test, tài liệu, và review pull request của nhau. Mỗi người tự điều khiển phần việc của phân hệ mình, đọc và thử kết quả
trước khi commit bằng tài khoản của mình, và chịu trách nhiệm giải thích phần đó. Mọi thay đổi đều đi qua pull request
có người kia đọc.

# Task P4 — Ghép & đóng gói, phần của TV1 (11–12/12/2026)

Giai đoạn P4 của `docs/PLAN.md` (mục 6.3, 6.4 "Đóng gói", 6.6, 8 dòng P4), phần của TV1. Mục tiêu: chạy luồng liên phân hệ L2 trọn vẹn với code thật của hai bên, đủ 14 ca test TV1, bản publish chạy trên máy sạch theo README trong ≤ 3 phút, README phần TV1, giao diện hai phân hệ thống nhất, kịch bản demo phần TV1 và số đo `git blame` mốc 13/12.

**Mốc kiểm cuối P4 (PLAN 6.3):** 28 test xanh; chạy trên máy sạch ≤ 3 phút theo README (có bước mở trình duyệt); video quay trên trình duyệt. Phần TV1: TC1-01…TC1-14 có trên `v2` và xanh; bản `linux-x64` qua bài kiểm PLAN 8 dòng P4 trên container sạch; README có phần TV1; kịch bản demo phần TV1 quay thử được.

File này viết theo khuôn `docs/tasks/v2-p3-cskh.md`. Chỉ có phần TV1; việc P4 của TV2 (dashboard R5, L3, README phần dữ liệu và báo cáo, PLAN 6.5) do TV2 tự chia, ở đây chỉ ghi là phụ thuộc (mục 2.4). Chỗ nào file này không nói thì theo `CLAUDE.md` và `docs/PLAN.md`; câu hỏi chưa có trả lời thì làm theo plan.

Viết ngày 07/12 (TV1), trên `origin/v2` `802cccf` (sau PR #83). Lúc viết, P3 của TV1 chưa xong: PR #84, #85, #88 của TV1 đang mở, chưa có review. Mọi chỗ ghi "cần kiểm" là việc chưa đo hoặc chưa chạy lúc viết.

**Cập nhật 08/12 theo review PR #89 của TV2:** #86, #87, #90 đã merge (08/12); #91 (tham số số trang `page` → `p`) đã được TV1 approve; L3 (TC2-11, TC2-12) và dashboard R5 (TC2-13) đã có trên `v2`; số blame đo lại (mục 4); câu trả lời của TV2 cho 7.3–7.7 ghi ở mục 7.

## 0. Điểm xuất phát (ngày 07/12)

### 0.1 Code trên `origin/v2` (`802cccf`)
| Mục | Hiện trạng | Nguồn |
|---|---|---|
| Trang TV1 | có frm000, frm001 (lời chào + phần đã có), frm101; **chưa có** frm102–frm106 trên `v2` | `src/HotelCRM.GUI/Pages` |
| Trang TV2 | frm201–frm207 có trên `v2` (frm207 = dashboard 360, README đã mô tả R3, R4, R5) | `Pages/`, README mục "Customer reports" |
| Interface ranh giới | đủ 7 lớp cài thật: TV1 `TicketQuery`, `SurveyScheduler`, `CustomerCareStats`, `EmployeeDirectory`; TV2 `CustomerDirectory`, `StayLookup`, `GoodwillPointsObserver` + `InteractionLogger` (đăng ký ở `Program.cs` khối [TV2], PR ngày 05/12) | PROGRESS mục 3, nhật ký 05/12 |
| Test TV1 có trait `TC` trên `v2` | TC1-01…TC1-10, TC1-14. **Thiếu** TC1-11, TC1-12 (ở PR #84), TC1-13 (ở PR #85). Trên nhánh của #85 có đủ TC1-01…TC1-14 | `git grep 'Trait("TC"'` |
| Test TV2 có chuỗi `TC2-xx` trên `v2` | thấy TC2-01…06, 09…14; **không thấy** TC2-07, TC2-08 (có thể đặt tên khác); trait `[Trait("TC", …)]` chỉ có ở TC2-06, 09, 10, 13, 14. Phần của TV2, cần kiểm cùng TV2 (câu 7.6) | `git grep 'TC2-'` |
| Code v1 còn lại của TV1 | `Domain/Interfaces/IRepository.cs` (32 dòng), `RepositoryExtensions.cs` (24 dòng), blame 100% TV1, **không còn file nào dùng** (chỉ một comment trong `IEntity.cs` nhắc `IRepository{T}.NextId`) | `git grep` trên `v2` |
| README | đã có (tiếng Anh): chạy bằng `dotnet`, chạy bản publish 3 bước, tài khoản mẫu (9 tài khoản), dữ liệu mẫu và báo cáo khách hàng (TV2, PR #83). **Chưa có:** mục chạy test, trang và báo cáo CSKH (frm101–frm106, R1, R2), dòng nêu việc dùng Claude (`CLAUDE.md` mục Git) | `README.md` |
| Bản publish | P2-M7: `linux-x64` chạy trên container Debian 13 sạch (01/12); `win-x64` TV2 chạy trong Windows Sandbox 04/12, 2,9 s tới trang đăng nhập (dựng từ `v2` = `e9a73d6`). Từ đó tới nay `v2` thêm nhiều trang, bảng, seed: **chưa chạy lại** | PROGRESS mục 7 |
| `git blame` (`.cs`, `.cshtml`, `.js`, `.css`, lệnh file task P2 mục 4.1) trên `802cccf` | `Kessential` 12.214 dòng, `munn8726` 17.738 dòng: **TV1 40,8%**, sát ngưỡng dưới 40% | đo 07/12 khi viết file này |

### 0.2 PR đang mở lúc viết
| PR | Của | Nội dung | Trạng thái 07/12 | Ảnh hưởng P4 |
|---|---|---|---|---|
| #84 `tv1/p3-m9-ticket-pages` | TV1 | frm102–frm104, TC1-11, TC1-12 (L2 với observer thật, phiếu 30) | mở 05/12, chưa review | P4-M1, M2 cần #84 trên `v2` |
| #85 `tv1/p3-m10-survey-report` | TV1 | frm105, frm106, R1, R2, Excel, 3 ô frm001, TC1-13; xếp chồng trên #84 | mở 05/12, chưa review | P4-M2, M4 (xuất Excel), M7 cần #85 |
| #88 `tv1/p3-m10-frm001` | TV1 | frm001 hoàn thiện ("Việc cần làm", biểu đồ loại phiếu, gắn 4 khối khách của TV2); base là nhánh #85 | mở 07/12, chưa review | P4-M6, M7 |
| #86 `tv2/progress-update` | TV2 | cập nhật PROGRESS phần TV2 | **đã merge 08/12** | không |
| #87 `tv2/room-map` | TV2 | sơ đồ 50 phòng (frm202), danh mục dịch vụ frm208, 2 bảng mới | **đã merge 08/12** | thêm bảng và trang: P4-M4 chạy máy sạch trên `v2` đã có #87; P4-M6 rà cả frm208 |
| #90 `tv2/booking-modal` | TV2 | cửa sổ "Đặt phòng" frm203 (gợi ý khách, phòng trống theo ngày, giá) | **đã merge 08/12** | P4-M6 rà frm203 |
| #91 `tv2/fix-page-key` | TV2 | tham số số trang của bảng dùng chung `page` → `p` (form ở trang 2 mất địa chỉ) | TV1 approve 08/12 | P4-M1, M6: phân công thử một phiếu ở trang 2 của frm103 |

Ước tính blame sau khi #84, #85, #88 merge: số đo lại ngày 08/12 ở mục 4.

### 0.3 Việc dời sang P4 và việc còn treo
| Việc | Nguồn | Xử lý ở P4 |
|---|---|---|
| TC1-11, TC1-12 (L2 với observer thật) | file task P3 mục 2.2, 6 | đã viết ở #84; P4-M1 kiểm lại trên `v2` sau khi mọi PR P3 vào, tiêm lỗi theo `10` mục 6 |
| Bỏ `IRepository<T>`, `RepositoryExtensions` "khi TV2 báo đã chuyển hết" | file task P3 mục 6 | `v2` không còn chỗ dùng → xóa ở P4-M3 (câu 7.3) |
| Thử lại máy sạch "ở P4" | PLAN 3.1 kỹ thuật 8, mục 9 | P4-M4 |
| Ảnh biểu mẫu thật BM1–BM3 | PROGRESS mục 7 (quá hạn từ 23/11) | không phải code; không nằm trong module P4, ghi lại ở câu 7.8 |
| Thầy có tính `.cshtml` vào `git blame` không | PROGRESS mục 7 (chưa hỏi) | câu 7.7; trước mốc 13/12 |
| Mẫu báo cáo cuối của thầy; ngày vấn đáp | PROGRESS mục 7 | không thuộc P4; theo dõi ở PROGRESS |

### 0.4 Cập nhật ngày 11/12 (theo review #89 của TV2)
Mục 0.1–0.3 giữ nguyên hiện trạng lúc viết (07–08/12). Từ đó tới 11/12:
- #84, #85, #88 đã merge 09/12: `v2` có đủ frm101–frm106 và TC1-01…TC1-14.
- #91, #93 đã merge 08/12: bảng dùng chung dùng `p`; `v2` có trait đủ TC2-01…TC2-14.
- PR P4 của TV1 đang mở: #89 (file này), #97 (M2 + M3), #98 (M1), #99 (quy ước modal xác nhận, Q8), #100 → #104 (M6).
- PR của TV2 đang mở: #94, #95 → #101, #102, #96 → #103, #105. #99 nhắc `Booking.HoldsRoomUntil` của #96, nên merge #96 trước hoặc cùng đợt với #99.

## 1. Quy ước chung cho P4
Giữ mục 1 của file task P2 và P3 (nhánh, PR xếp chồng, file dùng chung, giữ `git blame`, điều kiện xong một module). Thêm:

- **Nhánh:** `tv1/p4-m1-l2`, `tv1/p4-m3-cleanup`, … (mục 2.2), tạo từ `v2` **sau khi** #84, #85, #88 đã merge; module chỉ ghi tài liệu hoặc số đo (M2 phần bảng 5.10, M8) có thể gộp vào PR của module khác nếu cùng ngày. File task này nằm trên nhánh `tv1/p4-task`.
- **Mỗi module một commit**, message tiếng Anh, không `Co-Authored-By`. Không commit, push, mở PR khi người dùng phiên chưa đồng ý.
- **Chỉ sửa file của TV1.** Rà chéo (M1 phía L3, M6 giao diện) thấy lỗi ở file TV2 thì comment trong PR của TV2 hoặc ghi vào PROGRESS mục 7 dòng "TV2", không sửa hộ. `README.md` là file chung: TV1 chỉ thêm mục của mình, không sửa mục TV2 đã viết.
- **Không thêm tính năng mới ở P4.** Chỉ sửa lỗi tìm thấy khi ghép, dọn code v1, tài liệu, đóng gói. Thêm chức năng để lấy dòng blame là trái luật PLAN 3.1 ("không sửa vặt để lấy dòng").
- **Test có sẵn:** không sửa test có sẵn khi chưa hỏi; tiêm lỗi chỉ làm trên máy, không commit.

## 2. Bảng việc P4 (TV1)

### 2.1 Thứ tự và lý do
PLAN 6.4 chỉ ghi hai việc P4 cho TV1 (publish + máy sạch, README); PLAN 6.6 thêm rà bảng 5.10, đồng bộ giao diện (12/12), đo blame 13/12; PLAN 8 dòng P4 ghi bài kiểm máy sạch và tiêm lỗi. Thứ tự dưới đây:

| Thứ tự | Lý do |
|---|---|
| L2 (M1) và rà test (M2) **trước** publish | publish phải dựng từ `v2` đã đủ code và test xanh; lỗi ghép tìm ra ở M1 làm đổi code |
| Dọn code v1 (M3) trước publish | bản publish và bản nộp không còn code chết (`CLAUDE.md`: không code chết) |
| Publish (M4) sau khi #87 của TV2 vào `v2` | #87 thêm 2 bảng, đổi seed; chạy máy sạch trước đó thì phải chạy lại |
| README (M5) cùng ngày với M4 | các bước README được kiểm bằng chính lần chạy máy sạch (đo ≤ 3 phút theo README) |
| Đồng bộ giao diện (M6), kịch bản demo (M7) ngày 12/12 | cần đủ trang của hai bên trên `v2`; PLAN 6.6 hạn 12/12 |
| Blame (M8) cuối cùng | đo trên `v2` sau khi mọi PR P4 đã merge; mốc 13/12 |

Nếu P3 xong sớm (các PR P3 merge trước 10/12) thì M1–M3 làm từ 10/12.

### 2.2 Bảng module TV1
| Module | Hạn mở PR | Phụ thuộc | Nhánh dự kiến | Sản phẩm | Cách kiểm tra |
|---|---|---|---|---|---|
| P4-M1 Rà L2 đầu–cuối với observer thật | 11/12 (sáng) | #84, #85, #88, #91 merge; observer TV2 (đã trên `v2`) | `tv1/p4-m1-l2` (chỉ mở PR nếu phải sửa code) | TC1-11, TC1-12 xanh trên `v2`; bấm L2 trên trình duyệt (mục 3.1); bảng Call Stack L2 cho vấn đáp; sửa lỗi ghép nếu có | tiêm 4 lỗi của `10` mục 6 dòng TC1-11, TC1-12 thấy đỏ rồi bỏ; bấm thử theo mục 3.1 |
| P4-M2 Rà test TV1 và bảng 5.10 phần TV1 | 11/12 | P4-M1 | gộp vào PR của M3 | đủ 10 unit + 4 integration có trait `TC1-xx`; `10` mục 2.3 cập nhật trạng thái so với code; bảng 5.10 phần TV1 đếm từ code thật (mục 3.2) | `dotnet test --filter "TC~TC1"` liệt kê đủ 14 mã; tiêm lỗi theo `10` mục 6 cho từng TC1 (PLAN 8) |
| P4-M3 Dọn code v1 còn lại của TV1 | 11/12 | – | `tv1/p4-m3-cleanup` | xóa `IRepository.cs`, `RepositoryExtensions.cs`, sửa comment `IEntity`; rà câu hiện cho người dùng còn tiếng Anh trong file TV1 (cần kiểm) | build 0 warning; test xanh; `git grep IRepository` rỗng |
| P4-M4 Publish `linux-x64` + `win-x64`, máy sạch ≤ 3 phút | 11/12 (tối) | M1–M3 merge; #87 vào `v2` (hoặc chốt commit, câu 7.4) | `tv1/p4-m4-publish` (chỉ ghi kết quả; sửa code nếu máy sạch lộ lỗi) | hai thư mục publish dựng từ cùng một commit `v2`; kết quả bài kiểm PLAN 8 dòng P4 trên container sạch, có thời gian đo | mục 3.4 |
| P4-M5 README phần TV1 | 12/12 (sáng) | M4 | cùng PR M4 | mục "Tests", "Customer care pages and reports (R1, R2)", dòng dùng Claude (câu 7.5); bước chạy khớp lần đo M4 | người đọc README làm lại được trên máy sạch trong ≤ 3 phút |
| P4-M6 Đồng bộ giao diện hai phân hệ | 12/12 | M1; đủ trang hai bên trên `v2`; #91 | `tv1/p4-m6-ui` (chỉ trang TV1) | bảng rà theo PLAN 5.1 (mục 3.6) cho frm000, frm001, frm101–frm106; sửa trang TV1; lệch ở trang TV2 → comment PR / PROGRESS | rà ở màn 1280px với 4 vai trò; thao tác ở trang 2 của mỗi lưới (#91) |
| P4-M7 Kịch bản demo + quay thử phần TV1 | 12/12 | M1, M6 | cùng PR M6 | kịch bản phần TV1 (mục 3.7), quay thử một lần trên trình duyệt, ghi thời lượng | quay thử chạy hết kịch bản không lỗi trên CSDL seed mới |
| P4-M8 Đo `git blame` mốc 13/12, cập nhật PROGRESS mốc P4 | 12/12 (tối) / 13/12 | mọi PR P4 merge | gộp vào PR cuối của TV1 | số dòng, % mỗi người; số commit, PR, tuần (dòng Git của bảng 5.10) | lệnh mục 4, cùng lệnh với TV2 |

### 2.3 Lịch theo ngày (TV1)
| Ngày | Việc |
|---|---|
| 7/12 | file task này (duyệt) |
| 8–10/12 | P3 (file task P3): sửa #84, #85, #88 theo review TV2 (lần 2 đã push 08/12); #87, #90 đã merge 08/12 |
| 10/12 (tối) | nếu P3 đã merge: bắt đầu P4-M1, M3 |
| 11/12 | M1 (sáng), M2, M3 (PR trong ngày); M4 khi M1–M3 và #87 đã vào `v2` |
| 12/12 | M5 (sáng), M6, M7 (cùng TV2 rà giao diện); M8 tối 12/12 sau khi PR cuối merge |
| 13/12 | số đo blame mốc 13/12 vào PROGRESS (nếu chưa ghi tối 12/12) |

Trễ thì giữ thứ tự ưu tiên: (1) 28 test xanh trên `v2` (M1, M2), (2) bản publish qua máy sạch + README (M4, M5), (3) giao diện, kịch bản demo (M6, M7). Không cắt: test, rollback, máy sạch (PLAN 9 "Không cắt").

### 2.4 Điểm hai người phải khớp (PLAN 6.7, chi tiết cho P4)
Phần TV2 chỉ ghi là việc TV1 chờ hoặc cần biết; TV2 tự chia việc của mình.

| Cần gì | Ai → ai | Hạn | Nếu chưa có |
|---|---|---|---|
| Review, merge #84, #85, #88 | TV2 → TV1 | xong (merge 09/12) | – |
| Sửa #87 theo comment, merge | TV2 | xong (merge 08/12) | – |
| Merge #86 (đã approve) | TV2 | xong (merge 08/12) | – |
| Merge #91 (TV1 đã approve) | TV2 | xong (merge 08/12) | – |
| L3 trả phòng với `SurveyScheduler` thật, TC2-11, TC2-12 | TV2 | xong (đã trên `v2`) | – |
| Dashboard R5 (frm207), TC2-13 | TV2 | xong (đã trên `v2`) | – |
| Trait `TC2-xx` cho đủ 14 ca (để `dotnet test --filter` đếm được 28) | TV2 | xong (#93 merge 08/12) | – |
| Thử bản `win-x64` mới trong Windows Sandbox (máy TV1 không có Windows) | TV2 | 12/12 | máy sạch chỉ kiểm `linux-x64`; ghi rõ trong PROGRESS |
| Rà giao diện chung (PLAN 6.6: cả hai, 12/12) | TV1 + TV2 | 12/12 | mỗi người rà trang mình theo bảng mục 3.6 |
| Cùng lệnh đo blame mốc 13/12 | TV1 + TV2 | 13/12 | – |
| Kịch bản demo TV2 (đã có ở `03-use-case.md` mục 6), thứ tự ghép video | TV2 | P5 | video ghép ở P5; P4 chỉ quay thử phần mình |

## 3. Chi tiết từng module TV1

### 3.1 P4-M1 — Rà L2 đầu–cuối với observer thật (11/12)
Căn cứ: `08-hanh-vi.md` (tuần tự L2), `10` TC1-11, TC1-12 và mục 6; PLAN 4.4.

- **Chạy test:** sau khi #84, #85, #88 vào `v2`: `dotnet test --filter "TC=TC1-11|TC=TC1-12"` xanh. Tiêm 4 lỗi của `10` mục 6: bỏ vòng phát sự kiện, bỏ ghi `ticket_logs` khi đóng, bỏ `IUnitOfWork.Execute`, `UnitOfWork.Execute` bắt lỗi mà không rollback → đỏ; bỏ hết.
- **Bấm L2 trên trình duyệt** (xóa `hotel.db`, chạy lại): `quanly` mở frm104 phiếu 30 (Đã giải quyết, khách 5) → "Đóng" → toast thành công, nhật ký thêm dòng Đóng. `admin` mở frm201 khách 5: sổ điểm có dòng Thiện chí +50 gắn phiếu 30, tương tác kênh Hệ thống. Số liệu frm001 (phiếu chưa đóng) giảm đúng.
- **Phía L1 và L3 (TV1 là bên dùng/bên cài):** frm102 lập phiếu Sửa chữa cho khách không ở phòng đó → bị chặn (Q4, `StayLookup` thật); TV2 trả phòng ở frm203 → frm105 có phiếu khảo sát Chờ mới (`SurveyScheduler` thật; L3 đã có trên `v2`). Lỗi thấy ở phía TV2 thì comment, không sửa.
- **Trang 2 của lưới (#91):** frm103 chuyển sang trang 2, phân công một phiếu → toast thành công, quay về đúng trang 2 với bộ lọc cũ.
- **Call Stack cho vấn đáp** (PLAN 6.4 P5): ghi một bảng breakpoint L2: `frm104_nv_ticket_processModel.OnPostClose` → `TicketService.Close` → `SupportTicket.Close` → `TicketState`/`MoveTo` → `GoodwillPointsObserver`, `InteractionLogger` → `UnitOfWork.Execute` (commit/rollback). Tên hàm chép từ code khi rà, không ghi theo trí nhớ. Để ở `08-hanh-vi.md` cạnh sơ đồ L2 (câu 7.2).
- Không có lỗi thì M1 không có PR code; kết quả ghi vào PR của M3.

### 3.2 P4-M2 — Rà test TV1 và bảng 5.10 phần TV1 (11/12)
- **Đếm:** `dotnet test --list-tests` hoặc `--filter "TC~TC1"` liệt kê đủ TC1-01…TC1-14; 10 unit không chạm CSDL, 4 integration chạy trên CSDL tạm (`10` mục 1). Ghi số test tổng (lúc viết: 471–483 trên các nhánh TV1, **cần kiểm** trên `v2` sau khi merge).
- **Tiêm lỗi** (PLAN 8 dòng P4): mỗi dòng TC1 của `10` mục 6 thử một lần; ghi kết quả (đỏ/không đỏ) vào mô tả PR. Có dòng không đỏ → dừng, báo, không sửa test có sẵn khi chưa hỏi.
- **`10` mục 2.3** (trạng thái so với code): bỏ câu "Chưa có: TC1-02, …, TC1-11…TC1-14" đã cũ; mỗi TC1 ghi lớp test, file.
- **Bảng 5.10 phần TV1**, đếm từ code thật (không chép số kế hoạch): trang nghiệp vụ (frm101–frm106: 6), Master-Detail (frm101, frm104, frm105: 3), báo cáo (R1, R2: 2, có biểu đồ, xuất Excel), quy tắc (Q1–Q5 + Q6), GoF (State, Factory Method), sơ đồ hành vi (2), unit/integration (10/4), test dùng Fake của TV2 interface (TC1-07, TC1-08: ≥ 2). Ô nào không đạt thì dừng và báo. Ghi vào đâu: câu 7.1.

### 3.3 P4-M3 — Dọn code v1 còn lại của TV1 (11/12)
- Xóa `src/HotelCRM.Domain/Interfaces/IRepository.cs`, `RepositoryExtensions.cs` (TV1 viết, không còn chỗ dùng trên `v2` ngày 07/12; kiểm lại bằng `git grep` lúc làm vì #87 có thể thêm chỗ dùng). Sửa comment `IEntity.Id` (đang trỏ `IRepository{T}.NextId`).
- Rà chữ hiện cho người dùng trong file TV1 (`Domain/Tickets`, `Domain/Surveys`, `Domain/Staff`, `BLL` phần TV1, `Pages/frm0*`, `frm1*`): câu lỗi nghiệp vụ phải tiếng Việt. `ArgumentException` cho lỗi lập trình (ví dụ `TicketLog`: "Only the Create line has no state before.") không hiện cho người dùng, giữ tiếng Anh. **Cần kiểm** cả file, chưa rà hết.
- `CLAUDE.md` mục "Giai đoạn chuyển tiếp" còn câu về `IRepository<T>`, `InMemoryRepository`, câu lỗi tiếng Anh: sửa cần cả hai duyệt → đề xuất trong PR này, ghi rõ trong mô tả (câu 7.3).
- Ảnh hưởng blame: −56 dòng TV1 (khoảng −0,1 điểm %).

### 3.4 P4-M4 — Publish và máy sạch ≤ 3 phút (11/12)
Căn cứ: PLAN 3.1 kỹ thuật 8, PLAN 8 dòng P4, PLAN 9 (dòng "Web không chạy được trên máy chấm", "TV1 làm trên Linux"), file task P2 mục P2-M7.

- **Dựng** cả hai bản từ cùng một commit `v2` (ghi mã commit): `dotnet publish src/HotelCRM.GUI -c Release -r linux-x64 --self-contained` và `-r win-x64`. Ghi kích thước thư mục.
- **Máy sạch Linux:** ảnh podman `hcrm-clean:debian13` (Debian 13 + `libicu`, không có .NET), mạng `--internal` (không ra Internet). Chép thư mục `publish` (không có `src/`, không có `hotel.db`), chạy `./HotelCRM.GUI`, mở `http://localhost:5080` từ trình duyệt máy chủ qua cổng chuyển tiếp. Lệnh chạy container viết vào mô tả PR, không đưa vào README (README cho máy chấm).
- **Bài kiểm PLAN 8 dòng P4** (ghi từng dòng đạt/không, thời gian):
  1. Từ lúc có thư mục publish tới lúc thấy trang đăng nhập, làm theo README: ≤ 3 phút (bấm giờ).
  2. Đăng nhập đủ 4 vai trò (`admin`, `quanly`, `letan`, `an`), `khoa` bị chặn.
  3. Một giao dịch Master-Detail: frm104 (L2, mục 3.1) hoặc frm105 (chấm khảo sát).
  4. Mở frm106, xuất Excel R1, R2; mở file `.xlsx` (LibreOffice trên máy TV1), chữ tiếng Việt đúng, có tiêu đề, ngày xuất, dòng tổng. Rủi ro PLAN 9: ClosedXML trên Linux cần font — xuất được trong container không có font là đạt; lỗi thì ghi lại và báo.
  5. `logs/error.log` không có lỗi lạ; `hotel.db` tạo cạnh file chạy.
- **Windows:** chờ TV2 (mục 2.4). Máy TV1 không có Windows nên không tự kiểm `win-x64`; chỉ dựng và đưa cho TV2.
- **Bản nộp:** nén thư mục publish hay không, nộp ở đâu: câu 7.4.

### 3.5 P4-M5 — README phần TV1 (12/12)
README hiện viết tiếng Anh (cả hai bên); giữ tiếng Anh, giữ các mục TV2 đã viết. TV1 thêm:
- **Quick start cho máy chấm:** 3 bước (giải nén / chạy / mở `http://localhost:5080`) đặt đầu README, trỏ xuống mục "Run the published app" đã có. Chỉ thêm nếu M4 cho thấy người đọc mất thời gian tìm bước; không lặp lại nội dung.
- **Tests:** lệnh `dotnet test HotelCRM.sln`; số test; 28 ca theo checklist có trait `TC` (`dotnet test --filter "TC=TC1-11"`); unit không cần CSDL, integration tạo CSDL SQLite tạm từ `schema.sql` + `seed.sql`; không cần cài gì thêm.
- **Customer care pages and reports:** frm101–frm106 làm gì, vai trò nào thấy; R1, R2 (cách tính ngắn, nguồn: `10` mục 4); xuất Excel.
- **Dùng Claude** (`CLAUDE.md` mục Git: "việc dùng Claude được nêu trong README và báo cáo"): một đoạn ngắn; ai viết, nội dung gì: câu 7.5.

### 3.6 P4-M6 — Đồng bộ giao diện hai phân hệ (12/12)
Căn cứ: PLAN 5.1 (quy ước giao diện), `09-giao-dien.md` mục 1, `.claude/rules/web.md`. TV1 rà trang của mình theo bảng; cùng bảng gửi TV2 để TV2 tự rà trang mình.

| Điểm rà | Quy ước |
|---|---|
| Thêm/sửa | modal, hai nút "Thực hiện" / "Hủy bỏ" |
| Bảng | thành phần bảng dùng chung (phân trang, sắp xếp, chọn cột, tiêu đề cố định); thanh lọc có "Xóa lọc" |
| Lỗi nhập | `is-invalid` + `invalid-feedback` cạnh ô; lỗi Domain/Service ra toast |
| Định dạng | tiền `#,##0` căn phải; ngày `dd/MM/yyyy` |
| Nhãn | nhãn trạng thái dùng chung; chữ "Phiếu yêu cầu", "Chương trình chăm sóc" |
| Tiêu đề, menu | tên trang khớp BFD/UC và menu; đầu trang chi tiết dùng `hc-dtop`, `hc-dcard` |
| Khung | chỉ giao diện sáng, rộng từ 1280px, tông Navy & đồng thau |

- Rà ở 1280px với `admin`, `quanly`, `letan`, `an`; ghi lệch theo trang. Sửa trang TV1 trong PR này; lệch ở trang TV2 (frm201–frm208) ghi vào comment PR TV2 hoặc PROGRESS mục 7 dòng TV2.
- Không đổi thành phần dùng chung của TV2 (`table.js`, `site.css`, `_Layout`): thấy cần thì hỏi.

### 3.7 P4-M7 — Kịch bản demo + quay thử phần TV1 (12/12)
Video chung 3–5 phút quay trên trình duyệt (PLAN 6.6, mốc P4); ghép và quay bản cuối ở P5. Phần TV1 khoảng 2 phút, đi theo L2 và F3–F4:
1. `letan`: frm102 lập phiếu Sửa chữa cho khách đang ở phòng → thẻ hạn SLA đổi theo hạng (Q3).
2. `quanly`: frm103 lọc phiếu Mới, phân công tự động (Q2).
3. `cuong` (CSKH Kỹ thuật) hoặc người được giao: frm104 Bắt đầu → Giải quyết (thiếu ghi chú bị chặn: lỗi cạnh ô/toast).
4. `quanly`: Đóng (L2) → frm201 khách có điểm Thiện chí và tương tác Hệ thống (phần TV2, chỉ mở xem).
5. frm105 chấm khảo sát; frm106 R1, R2, biểu đồ, xuất Excel.
6. (tùy thời lượng) frm101 khóa nhân viên; Lễ tân không mở được frm106 (RBAC).

Quay thử một lần trên CSDL seed mới (xóa `hotel.db`); ghi thời lượng và chỗ vấp. Kịch bản để ở đâu: câu 7.2. Không bịa thao tác: bước nào trang chưa làm được thì bỏ khỏi kịch bản và ghi lại.

### 3.8 P4-M8 — `git blame` mốc 13/12 (12–13/12)
Xem mục 4. Ghi vào PROGRESS nhật ký: số dòng, %, commit `v2` đo; cùng dòng Git của bảng 5.10: số commit trên `v2` (≥ 24), số PR được merge của mỗi người (≥ 2), số tuần có commit (≥ 3). Cập nhật PROGRESS mục 1 dòng P4 (phần TV1) và mục 3 phần "Đóng gói".

## 4. Mốc đo `git blame` trong P4
Lệnh như file task P2 mục 4.1, đổi ngày:
```bash
git fetch origin && rev=$(git rev-list -1 --first-parent --before="2026-12-13 23:59" origin/v2) && git ls-tree -r --name-only "$rev" -- src tests | grep -E '\.(cs|cshtml|js|css)$' | grep -v '/wwwroot/lib/' | grep -v '\.Designer\.cs$' | while read -r f; do git blame -w --line-porcelain "$rev" -- "$f"; done | sed -n 's/^author //p' | sort | uniq -c
```
- Mốc 9/12 (P3) và 13/12 (P4). Số đã có:
  - 07/12, `802cccf`: TV1 40,8% (12.214 / 29.952 dòng).
  - 08/12, `v2` = `28537fd` (sau #86, #87, #90): **TV1 37,8%** (12.214 / 32.306), dưới ngưỡng 40%.
  - 08/12, đầu nhánh #88 `0dd1430` (= `v2` + #84, #85, #88): TV1 43,9% (15.750 / 35.842); TV2 đo 43,8% (review PR #89).
- Rủi ro lúc này ngược với PLAN 3.1 (PLAN lo TV2 dưới 43%): **TV1 dưới 40% trên `v2`**. #84, #85, #88 là phần lớn code TV1 còn lại; ưu tiên số 1 là các PR này vào `v2` **trước mốc đo 9/12** (TV2 góp ý ở review PR #89). Sau khi merge, đo lại; nếu TV1 vẫn dưới 42%: không thêm code để lấy dòng (PLAN 3.1), báo TV2 và hỏi cách xử lý (câu 7.7).
- P4-M3 làm TV1 giảm 56 dòng; không vì blame mà giữ code chết.

## 5. Kiểm tra cuối P4 (phần TV1)
- `dotnet build HotelCRM.sln` 0 warning; `dotnet test HotelCRM.sln` xanh; có đủ TC1-01…TC1-14 trên `v2`; cùng TV2 đếm đủ 28.
- Tiêm lỗi: mỗi TC1 có ít nhất một lỗi làm đỏ (kết quả trong PR M2).
- Bản `linux-x64` qua 5 dòng của mục 3.4 trên container sạch, ≤ 3 phút theo README; bản `win-x64` đã đưa TV2 (kết quả của TV2 ghi ở PROGRESS).
- README có mục Tests, trang/báo cáo CSKH, dòng dùng Claude.
- Không còn `IRepository`, `RepositoryExtensions` trên `v2`.
- Trang TV1 qua bảng mục 3.6; kịch bản demo phần TV1 quay thử được.
- PROGRESS: mục 1 dòng P4, mục 3 "Đóng gói", số blame 13/12.

## 6. Việc P4 không làm
- Tính năng mới, trang mới, báo cáo mới (kể cả tiện ích phụ để tăng dòng blame).
- Sửa trang, test hay thành phần dùng chung của TV2 (chỉ comment).
- Video bản cuối, báo cáo cuối, tập Live OCP `LostItemTicket`, tập breakpoint: P5.
- Chuông báo SLA: không làm (PLAN 3.1).
- Chạy thử `win-x64` trên máy TV1 (không có Windows): TV2 làm.
- Ảnh biểu mẫu thật BM1–BM3: không phải code; theo dõi ở PROGRESS mục 7 (câu 7.8).

## 7. Câu hỏi cần duyệt
| # | Câu hỏi | Ai duyệt | Đề xuất của TV1 |
|---|---|---|---|
| 7.1 | Bảng đối chiếu 5.10 phần TV1 (đếm từ code) ghi ở đâu | TV1 | mô tả PR M3 + một dòng nhật ký PROGRESS; không tạo file mới. Bảng chung đủ hai cột để TV2 điền: `11-tu-danh-gia-l2.md` nếu cả hai muốn dùng lại cho tự đánh giá cuối |
| 7.2 | Kịch bản demo và bảng Call Stack L2 để ở đâu | TV1 (+ TV2 nếu chung file) | Call Stack: `08-hanh-vi.md`, mục L2 [TV1]. Kịch bản: `03-use-case.md` mục 6 thêm tiểu mục [TV1] cạnh kịch bản 8 bước của TV2 (file chung, chỉ thêm phần mình) |
| 7.3 | Xóa `IRepository.cs`, `RepositoryExtensions.cs` ở P4-M3 (file task P3 ghi "khi TV2 báo"), và sửa đoạn "Giai đoạn chuyển tiếp" của `CLAUDE.md` cho hết nhắc code v1 | TV1 (xóa); TV1 + TV2 (`CLAUDE.md`) | đồng ý xóa: `v2` không còn chỗ dùng, code chết trái `CLAUDE.md`; `CLAUDE.md` sửa trong cùng PR, TV2 duyệt. **TV2 (08/12): đồng ý**, sửa `CLAUDE.md` trong cùng PR |
| 7.4 | Máy sạch chạy trên commit nào nếu #87 chưa vào `v2` ngày 11/12; bản nộp có nén thư mục publish không | TV1 + TV2 | chạy trên `v2` lúc đó, ghi commit; chạy lại một lần khi #87 vào. Nén: hỏi khi có mẫu nộp của thầy; P4 chỉ ghi kích thước. **TV2 (08/12):** #87 đã vào; chạy trên `v2` sau khi #84, #85, #88, #91 vào, ghi mã commit; TV2 chạy `win-x64` trên cùng commit; nén để khi có mẫu nộp |
| 7.5 | Đoạn "dùng Claude" trong README: ai viết, mức chi tiết | TV1 + TV2 | TV1 viết một đoạn chung ngắn (dùng để hỏi, nháp, review; code ai commit người đó giải thích được, PLAN 7), TV2 duyệt trong PR M5. **TV2 (08/12): đồng ý** |
| 7.6 | TC2-07, TC2-08 không thấy trên `v2` theo chuỗi `TC2-`; trait `TC` chỉ có ở 5 ca TV2 | TV2 | TV1 chỉ hỏi để đếm 28 ở mốc P4; TV2 tự quyết cách gắn. **TV2 (08/12):** gắn `[Trait("TC", …)]` đủ TC2-01…14 trước 11/12 (PR #93) |
| 7.7 | `git blame`: (a) hỏi thầy có tính `.cshtml` không (treo từ 4/12); (b) nếu sau khi #84, #85, #88 merge TV1 vẫn dưới 42% thì làm gì | TV1 (a); TV1 + TV2 (b) | (a) hỏi trước 13/12; (b) không thêm code để lấy dòng; xét lại phần việc còn lại của P4–P5 cùng TV2. **TV2 (08/12): đồng ý** không thêm code để lấy dòng; TV1 hỏi thầy về `.cshtml` trước 13/12 |
| 7.8 | Ảnh biểu mẫu thật BM1–BM3 (quá hạn từ 23/11): làm trong P4 hay bỏ và ghi rõ là bản dựng lại | TV1 | ghi rõ trong báo cáo là bản dựng lại từ tài liệu công bố (`01` mục 4.1); làm bản thật chỉ khi còn thời gian ở P5 |

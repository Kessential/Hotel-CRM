# PROGRESS — Hotel CRM v2

Kế hoạch: `docs/PLAN.md` (v2). Việc chi tiết từng giai đoạn: P1 `docs/tasks/v2-p1-analysis.md`, P2 `docs/tasks/v2-p2-infrastructure.md`. Tiến độ v1 (15–21/11) chỉ còn trong lịch sử git: `git show fd7b7e4:docs/PROGRESS.md`.

Cách cập nhật: mỗi người sửa dòng/ô của mình trong PR của mình, sau mỗi module (đánh dấu `[x]`, đổi cột trạng thái, thêm một dòng nhật ký). Không sửa dòng của người kia.

Cập nhật lần cuối: 30/11/2026 (nhánh `tv1/p2-task`, TV1).

## 1. Trạng thái giai đoạn
| Giai đoạn | Thời gian (plan) | Trạng thái | Mốc kiểm cuối giai đoạn |
|---|---|---|---|
| P1 Phân tích thiết kế | 22–29/11, nộp slide 30/11 | **Đang làm**: phần TV2 xong (PR #3); phần TV1 làm dồn 27–29/11 (chốt 27/11) | mọi `.puml` xuất ảnh; bảng 5.10 đạt; slide biên dịch được |
| P2 Hạ tầng | 1–4/12 | **Đang làm**: P2-M1 của TV1 xong trên nhánh `tv1/p2-m1-doi-ten` (29/11), PR #19 (TV2 đã làm Domain sớm: PR #2 đã merge, đợt 2 trên `tv2/domain-2`). TV1: file task `docs/tasks/v2-p2-infrastructure.md` viết 29/11 (nhánh `tv1/p2-task`), chia P2-M1…P2-M7; TV2 đồng ý thứ tự, việc P2 của TV2 (mục 2.3) và câu 7.2–7.15 (review PR #18, 29/11) | đăng nhập 4 vai trò trên SQLite qua trình duyệt; bản publish chạy trên máy sạch (4/12); TV2 có 10 unit test xanh |
| P3 Phân hệ | 5–10/12 | Chưa làm | đủ 13 trang, R1–R4, seed ≥150 dòng |
| P4 Ghép & đóng gói | 11–12/12 | Chưa làm | 28 test xanh; chạy máy sạch ≤3 phút |
| P5 Vấn đáp | 13/12 → 30/12 | Chưa làm | buổi vấn đáp; nộp cuối 30/12 |

## 2. Trạng thái module P1
| Module | Hạn | TV1 | TV2 | Trạng thái (27/11) |
|---|---|---|---|---|
| M1 Chuẩn bị | 22/11 | **Xong 25/11** (trễ 3 ngày): `CLAUDE.md`, `docs/PLAN.md` v2, file này, `docs/tasks/v2-p1-analysis.md`, xóa tài liệu v1 khỏi cây thư mục, dọn đồ v1 | PR #1 đã merge (25/11); xác nhận phân công khi approve PR #4 (25/11) | **Xong 25/11**: PR #4 (`tv1/m1-setup` → `v2`) đã được TV2 approve và merge |
| M2 Khảo sát | 23/11 | Đã viết 27/11 (PR #8 `tv1/m2-khao-sat`; TV2 yêu cầu sửa 27/11, đã sửa 28/11; TV2 approve 28/11); BM1–BM3 là mẫu dựng lại, chưa có bản thật; nguồn khảo sát mục 3.1 là tài liệu đã công bố (khóa luận về khách sạn Lạc Long – Hải Phòng, OPERA 5.6, Oxmaint), chưa phỏng vấn trực tiếp | Đã viết (PR #3, TV1 approve 26/11); ảnh BM4–BM7 thật chưa có | **Xong 28/11** (PR #3, PR #8); còn ảnh biểu mẫu thật (mục 7) |
| M3 BFD + UC | 24/11 | Đã viết 27/11, sửa cây BFD 29/11 theo góp ý của thầy (PR `tv1/m3-bfd-uc`, chờ TV2 review); ảnh `use-case.png` đã xuất, `bfd.png` chờ TV2 tách khối trong `bfd-tv2.iuml` | Đã viết (PR #3, TV1 approve 26/11) | **Xong 29/11** (PR #3, #11) |
| M4 Quy tắc, quyền, DFD | 25/11 | Đã viết 29/11 (PR `tv1/m4-quy-tac-dfd`, chờ TV2 review; merge sau PR #11 vì dùng cây BFD mới); ảnh `dfd-context.png`, `dfd-level0.png`, `dfd-level1-f3.png` đã xuất | Đã viết (PR #3, TV1 approve 26/11) | **Xong 29/11** (PR #3, #12) |
| M5 ERD + CSDL | 26/11 | Đã viết 29/11 (PR `tv1/m5-erd`, chờ TV2 review); ảnh `erd.png` đã xuất (17 bảng) | Đã viết (PR #3, TV1 approve 26/11) | **Xong 29/11** (PR #3, #13) |
| M6 Lớp + package + hợp đồng | 27/11 | Đã viết 29/11 (nhánh `tv1/m6-lop-hop-dong`): `class.puml` + `class-common.iuml` + `class-tv1.iuml`, `package.puml`, ảnh PNG; `07` mục 1, 2, 3, 5 (kèm quy ước đặt tên), 6.1, 7.1, 7.3 phía phát, 8.1; biên bản 6.3 đã chốt 29/11 (TV2 approve PR #15) | Đã viết (PR #3, TV1 approve 26/11); còn chốt hợp đồng 27/11; code Domain trong PR #2 | **Xong 29/11** (PR #3, #15) |
| M7 Hành vi | 28/11 | Đã viết 29/11 (PR #16 `tv1/m7-hanh-vi`, TV2 approve 29/11): `08-hanh-vi.md` mục 1, 2; `seq-l2-close-ticket.puml`, `state-ticket.puml` + ảnh PNG | Đã viết (PR #3, TV1 approve 26/11) | **Xong 29/11** (PR #3, #16) |
| M8 Giao diện + test | 28/11 | Đã viết 29/11 (PR #14, TV2 approve 29/11); ảnh 12 màn hình chụp từ bản mẫu web (`docs/analysis/giao-dien/`); mã TC1 khớp `04-quy-tac.md` (PR #12) | Đã viết (PR #3, TV1 approve 26/11); `09-giao-dien.md` mục 1, 4 và tên trang đã sửa theo web (PR #9) | **Xong 29/11** (PR #3, #14) |
| M9 Slide + tự đánh giá L2 | 29/11 | Phần TV1 xong 29/11 (PR #17 vào `tv2/m9-slides`, TV2 review 29/11): slide phần chung + TV1 (`v2/s0`–`s4-*-tv1.tex`, phụ lục `v2/a-phuluc-tv1.tex`), `11-tu-danh-gia-l2.md` mục 1, 2; biên dịch thử được (xelatex, 51 trang sau khi thêm phụ lục máy trạng thái cỡ lớn); slide tuần tự L2 + máy trạng thái dùng ảnh M7 (PR #16) | Đã làm 28/11 (PR #9): slide phần TV2, `11-tu-danh-gia-l2.md` mục 3, minh chứng [TV2] trong file `.xlsx` | Chưa tới hạn; slide nộp **30/11 (không dời)** |

Lịch: giữ hạn slide 30/11, TV1 làm dồn phần mình của M2–M8 trong 27–29/11 (chốt 27/11, mục 8; lịch từng module ở `docs/tasks/v2-p1-analysis.md` mục 2).

## 3. Việc của TV1 (sao từ PLAN mục 6.4)
**Tài liệu & sơ đồ (P1)**
- [x] M1: `CLAUDE.md`, `docs/PLAN.md` v2, `docs/PROGRESS.md` v2, file task P1, nhánh `v2` (22/11) — xong 25/11
- [x] 4W+1H toàn hệ thống; yêu cầu phi chức năng; biểu mẫu BM1 Phiếu yêu cầu/khiếu nại, BM2 Phiếu theo dõi xử lý, BM3 Phiếu khảo sát (23/11) — PR `tv1/m2-khao-sat` (27/11); ảnh biểu mẫu thật chưa có (mục 7)
- [x] Cây BFD tổng (3 nhánh chung + nhánh nghiệp vụ), chức năng F1–F4 đến cấp 4; sơ đồ Use Case tổng; đặc tả UC04, UC05 (24/11) — PR `tv1/m3-bfd-uc` (29/11)
- [x] Q1–Q6 với tiền/hậu điều kiện và ngoại lệ; ma trận quyền; DFD ngữ cảnh, mức 0, mức 1 của F3 (25/11) — PR `tv1/m4-quy-tac-dfd` (29/11)
- [x] Khung `erd.puml` + 7 bảng TV1; giải thích 3NF (26/11) — PR `tv1/m5-erd` (29/11)
- [x] Sơ đồ lớp phần chung + TV1; package diagram; khai báo `ICustomerDirectory`, `IStayLookup`, `ITicketObserver`; chốt hợp đồng với TV2 (27/11) — nhánh `tv1/m6-lop-hop-dong` (29/11); chữ ký ở `07` mục 6.1, biên bản nháp mục 6.3 chờ TV2 xác nhận
- [x] Sơ đồ tuần tự L2 (đóng ticket, có khung alt rollback); máy trạng thái ticket (28/11) — PR #16 `tv1/m7-hanh-vi` (29/11)
- [x] Bảng Form F1–F4; ma trận test TC1-xx; bảng tính tay R2 (28/11) — nhánh `tv1/m8-giao-dien-kiem-thu` (29/11)
- [x] Slide phần chung + TV1 + 1 slide kiến trúc web (29/11) — nhánh `tv1/m9-slides` (29/11): 10 slide chính + 11 slide phụ lục; `11-tu-danh-gia-l2.md` mục 1, 2; PR #17 (vào nhánh của PR #9)
- [x] Đưa quyết định chuyển sang web vào `CLAUDE.md`, `docs/PLAN.md`, `docs/PROGRESS.md`, file task P1 (27/11) — PR `tv1/web-plan`, chờ TV2 review

**Nền chung (P2, 1–4/12)** — chia module ở `docs/tasks/v2-p2-infrastructure.md` (thứ tự đổi so với danh sách dưới, lý do ở mục 2.1 của file)
- [x] Đổi tên project thành `HotelCRM.BLL`, `HotelCRM.DAL` bằng commit chỉ có `git mv`; xoá code v1 không còn dùng của TV1 (WinForms, JSON, 3 strategy phân công cũ, `UserSession`, `UiNotificationObserver`); thêm `Database/`, `Resource/` (1/12) — P2-M1, nhánh `tv1/p2-m1-doi-ten` (29/11, 3 commit), PR #19; `Resource/` dời sang P2-M7
- [ ] Trên khung web của TV2: đăng nhập cookie (frm000), lọc menu theo vai trò, nội dung trang chủ (frm001), trang lỗi chung; đưa lên trước 2/12 — P2-M6 (2/12); trang lỗi chung ở P2-M3
- [ ] SQLite: kết nối, `UnitOfWork` theo từng request, WAL + `busy_timeout`, tạo CSDL từ `schema.sql` + nạp `seed.sql`; một repository mẫu để TV2 làm theo — P2-M5 (2/12)
- [ ] Cây ngoại lệ, `ErrorHandler` tiếng Việt, `appsettings.json` (có `Urls`; bỏ file mẫu, mục 8), bỏ Singleton, `IClock` — P2-M3 (1/12)
- [ ] `Employee` + `Administrator`, `Manager`, `Agent` — P2-M4 (1/12)
- [ ] `schema.sql` 7 bảng TV1; seed tài khoản 4 vai trò; `.editorconfig` (khối `Pages/`), `.gitattributes`; sửa `.claude/rules/*` theo v2 (`winforms.md` → `web.md`) — schema, seed, tài khoản ở P2-M5; `.editorconfig`, `.gitattributes`, rules ở P2-M2 (1/12)
- [ ] Publish self-contained và chạy thử trên máy sạch (4/12) — P2-M7

**Phân hệ CSKH (P3, 5–10/12)**
- [ ] Domain: `SupportTicket` + 3 loại ticket, 4 state (bảng đăng ký thay `switch`), `TicketLog`, `SatisfactionSurvey`, `SurveyAnswer`, `SurveyCriterion`
- [ ] Repository + truy vấn báo cáo cho 7 bảng TV1
- [ ] `TicketService` (tạo, phân công, xử lý, nhật ký, phát sự kiện), 3 factory, `SurveyService`
- [ ] Cài cho TV2 dùng: `TicketQuery`, `SurveyScheduler`, `CustomerCareStats` (8/12)
- [ ] Trang frm101–frm106 (Master-Detail: frm101, frm104, frm105) dùng thành phần chung của TV2; báo lỗi cạnh ô; tiền/ngày đúng định dạng; khối số liệu CSKH trên frm001
- [ ] R1, R2 (Chart.js), xuất Excel (tải file)
- [ ] Seed 7 bảng: đủ 3 loại ticket, đủ trạng thái, có ticket quá hạn SLA, nhật ký, phiếu khảo sát chờ/đã làm

**Test (P2–P4)**
- [ ] `FakeCustomerDirectory`, `FakeStayLookup`
- [ ] 10 unit test (PLAN mục 5.8)
- [ ] 4 integration: R2 khớp tính tay; RBAC; L2 luồng đầy đủ; L2 rollback

**Đóng gói (P4, 11–12/12)**
- [ ] Publish self-contained, chạy thử lại trên máy sạch
- [ ] README: cài đặt, mở trình duyệt, tài khoản demo, lệnh chạy test

**Vấn đáp (P5)**
- [ ] Live OCP khi tắt AI: thêm `LostItemTicket` + factory, đăng ký 1 dòng (tập ≥2 lần)
- [ ] Đặt breakpoint theo sơ đồ L2 (của mình) và L3 (của TV2) khi app chạy dạng web, đọc Call Stack
- [ ] Trả lời câu hỏi chéo phần TV2: Strategy phân khúc, sổ điểm, vì sao hạng không hạ, rollback L3
- [ ] Nêu ≥2 nhược điểm của State và Factory Method
- [ ] Demo phần mình trong video; chương báo cáo phân hệ TV1 + chương kiến trúc

## 4. Việc của TV2 (sao từ PLAN mục 6.5)
Các dòng dưới chưa sửa theo quyết định chuyển sang web (phần dùng chung mở rộng, "Form" → trang, bỏ `ErrorProvider`); TV2 sửa dòng của mình trong PR của TV2, theo `docs/PLAN.md` mục 6.5.

**Tài liệu & sơ đồ (P1)**
- [x] Đọc plan, xác nhận phân công; cùng merge PR #1 (22/11) — PR #1 đã merge 25/11; xác nhận phân công khi approve PR #4 (25/11)
- [x] Hiện trạng phần khách hàng, lưu trú, điểm, chiến dịch; biểu mẫu BM4 Phiếu đăng ký thành viên, BM5 Phiếu đặt phòng/nhận–trả phòng, BM6 Phiếu đổi quà, BM7 Danh sách chăm sóc theo chiến dịch; yêu cầu chức năng F5–F8 (23/11) — PR #3; ảnh biểu mẫu thật chưa có (mục 7)
- [x] Lá BFD F5–F8; đặc tả UC08, UC09, UC10 (24/11) — PR #3
- [x] Q7–Q13 với tiền/hậu điều kiện và ngoại lệ; DFD mức 1 của F7 (25/11) — PR #3
- [x] Phần ERD 10 bảng TV2; giải thích thuộc tính lịch sử (giá/đêm chốt, điểm quy đổi chốt) (26/11) — PR #3
- [ ] Sơ đồ lớp TV2; khai báo `ITicketQuery`, `ISurveyScheduler`, `ICustomerCareStats`; chốt hợp đồng với TV1 (27/11) — sơ đồ lớp và khai báo đã viết (PR #3); còn chốt hợp đồng 27/11
- [x] Sơ đồ tuần tự L3 (trả phòng, có khung alt rollback); máy trạng thái booking (28/11) — PR #3
- [x] Bảng Form F5–F8; ma trận test TC2-xx; bảng tính tay R5 (28/11) — PR #3
- [x] Slide phần TV2; biên dịch PDF cả bộ (29/11) — PR #9 (28/11); bản PDF còn khung trống phần TV1

**Khung web (28/11)**
- [ ] Project `HotelCRM.GUI`, khung `Program.cs`, `_Layout` (thanh bên, thanh trên), menu `Navigation/AppMenu.cs`, `site.css`, `site.js` (28/11) — PR #10, chờ merge
- [x] Toast đọc `TempData` cho thông báo lưu và lỗi từ `ErrorHandler` (trước 2/12) — P2-T2a, nhánh `tv2/toast` (30/11): `Ui/ToastKeys` (`Success`, `Error`), khối toast trong `_Layout`, dòng hiện toast trong `site.js`, kiểu `.hc-toast` trong `site.css`
- [ ] Thanh trên: bộ phận, vai trò người đăng nhập, nút Đăng xuất (sau khi TV1 có đăng nhập cookie, 2/12)

**Domain (P2, 1–4/12, chưa cần CSDL)**
- [x] Sửa `Customer` (CCCD, ngày sinh, đồng ý nhận ưu đãi), `MembershipTier` (hệ số tích điểm), `Booking` (giá/đêm chốt) — `MembershipTier` ở PR #2; `Customer`, `Interaction`, `Booking`, `Room` viết lại ở `tv2/domain-2` (26/11)
- [ ] Thêm `PointTransaction`, `Reward`, `RewardRedemption`, `Campaign`, `CampaignTarget`, `Receptionist` — đã có trừ `Receptionist` (chờ TV1 viết lại `Employee`)
- [x] `ISegmentStrategy` + `VipSegment`, `LapsedGuestSegment`, `BirthdayMonthSegment` — PR #2
- [ ] `schema.sql` 10 bảng TV2

**Phân hệ quan hệ khách hàng (P3, 5–10/12)**
- [ ] Repository + truy vấn báo cáo cho 10 bảng TV2 (theo repository mẫu của TV1)
- [ ] `CustomerService`, `StayService`, `LoyaltyService`, `CampaignService`, có kiểm quyền trong từng service
- [ ] Cài cho TV1 dùng: `CustomerDirectory`, `StayLookup` (8/12); `GoodwillPointsObserver`, `InteractionLogger` (9/12)
- [ ] Phần dùng chung: `ExcelReportExporter`, hàm định dạng tiền/ngày + căn phải + `ErrorProvider`, hàm vẽ biểu đồ (7/12, để TV1 dùng)
- [ ] Form frm201–frm207 (Master-Detail: frm201, frm202, frm205, frm206)
- [ ] R3 (có biểu đồ), R4, xuất Excel
- [ ] Seed 10 bảng: khách đủ 4 hạng, booking đủ trạng thái, giao dịch điểm, lượt đổi (có lượt hủy), chiến dịch đã kết thúc

**Test (P2–P4)**
- [ ] `FakeTicketQuery`, `FakeSurveyScheduler`, `FakeCustomerCareStats`
- [ ] 10 unit test (PLAN mục 5.8) — phần Domain đã có cho TC2-01…05, 07, 08 và một phần TC2-09, 10; còn TC2-06 và phần service (P3)
- [ ] 4 integration: R5 khớp tính tay; RBAC; L3 luồng đầy đủ; L3 rollback

**Ghép (P4, 11–12/12)**
- [ ] Dashboard R5 (frm207)
- [ ] README: dữ liệu mẫu, báo cáo

**Vấn đáp (P5)**
- [ ] Live OCP khi tắt AI: thêm `FrequentGuestSegment`, đăng ký 1 dòng (tập ≥2 lần)
- [ ] Đặt breakpoint theo sơ đồ L3 (của mình) và L2 (của TV1), đọc Call Stack
- [ ] Trả lời câu hỏi chéo phần TV1: State, Factory Method, cách tính hạn SLA, rollback L2
- [ ] Nêu ≥2 nhược điểm của Strategy và Observer
- [ ] Demo phần mình trong video; chương báo cáo phân hệ TV2

## 5. Việc cả hai cùng làm (sao từ PLAN mục 6.6)
- [x] Merge PR #1 vào `develop` (22/11) — merge 25/11 (`fd7b7e4`)
- [x] Chốt chữ ký interface ở PLAN mục 4.5 (27/11) — biên bản `07-thiet-ke-lop.md` mục 6.3, chốt 29/11 (TV2 approve PR #15)
- [ ] Điền tự đánh giá L2 (29/11)
- [ ] Review PR của nhau trong 24 giờ; mỗi người ≥2 PR được merge trên GitHub
- [ ] Cập nhật `docs/PROGRESS.md` trong PR của mình sau mỗi module
- [ ] Đo tỷ lệ `git blame` ở các mốc 28/11, 4/12, 6/12, 9/12, 13/12, rà tiến độ
- [ ] Rà bảng 5.10, đồng bộ giao diện hai phân hệ (12/12)
- [ ] Quay video 3–5 phút trên trình duyệt; tập vấn đáp chéo (P5)
- [ ] Ghép báo cáo cuối, nộp (30/12)

## 6. Việc đang dở
| Việc | Ai | Trạng thái |
|---|---|---|
| PR #2 `tv2/domain` → `v2` (Domain P2 đợt 1: hệ số tích điểm, sổ điểm, đổi quà, chiến dịch, 3 phân khúc + test) | TV2 mở 25/11, TV1 review | ~~chờ merge~~ đã merge 26/11 (`45f9df8`); 5 góp ý của TV1 xử lý ở `tv2/domain-2` |
| PR #3 `tv2/p1-analysis` → `v2` (M2–M8 phần TV2) | TV2 mở 25/11, TV1 review | ~~chờ merge~~ đã merge 26/11 (`e6264a3`) sau khi sửa 3 việc TV1 yêu cầu |
| PR `tv1/web-plan` → `v2` (đưa quyết định chuyển sang web vào `CLAUDE.md`, `docs/PLAN.md`, `docs/PROGRESS.md`, file task P1) | TV1 mở 27/11, TV2 review | TV2 yêu cầu sửa 3 việc + 3 góp ý nhỏ (27/11); TV1 đã sửa (28/11), chờ TV2 duyệt lại |
| Nhánh `tv2/domain-2` → `v2` (Domain đợt 2: bỏ JSON phần TV2; `Customer`, `Interaction`, `Booking`, `Room` v2; góp ý PR #2) | TV2 làm 26/11, TV1 review | PR #5, TV1 approve 28/11; đã merge 28/11 (`0beaddf`). Từ lúc merge tới khi có repository SQLite (P3), app không có khách và phòng: frm "New Ticket" của TV1 có danh sách khách rỗng |
| M2 Khảo sát (`docs/analysis/01-khao-sat.md`) | TV1 + TV2 | TV2: phần mình nằm trong PR #3 (M2–M8); TV1: PR #8, TV2 approve 28/11 |
| Sửa tài liệu P1 phần TV2 theo web: `09-giao-dien.md` mục 1 (16 lựa chọn giao diện) và tên trang frm201–frm207; `08-hanh-vi.md` mục 3.3 (Call Stack `OnPostCheckOut`); cột Form của BM6, BM7 trong `01-khao-sat.md`; F8 "chiến dịch" → "chương trình chăm sóc"; boundary `frm203_nv_stay` trong `seq-l3-checkout.puml` | TV2 | trước slide 30/11 |
| Sửa đường dẫn trong slide: `sec1`, `sec3`, `sec5`, `sec6` còn trỏ `docs/PLAN.md` (v1), `docs/PROGRESS.md` (v1), `docs/tasks/stage-*.md` — các file này đã xóa (bản v1 chỉ còn trong lịch sử git, `fd7b7e4`) | TV2 | làm ở M9 |
| PR `tv2/web-shell` → `v2`: khung web `HotelCRM.GUI` (thanh bên thu gọn, thanh trên, tông Navy & đồng thau, chạy ở `http://localhost:5080`) | TV2 mở 28/11, TV1 review | TV1 yêu cầu sửa 3 việc (28/11); TV2 đã sửa, chờ TV1 duyệt lại |

## 7. Việc chờ người
| Việc | Ai | Hạn | Trạng thái |
|---|---|---|---|
| Ảnh/bản mẫu biểu mẫu thật BM1–BM3 | TV1 | 23/11 | quá hạn, chưa có |
| Ảnh/bản mẫu biểu mẫu thật BM4–BM7 | TV2 | 23/11 | quá hạn, chưa có |
| ~~Tải `plantuml.jar` vào `tools/` / dùng công cụ khác / để TV2 xuất ảnh~~ | TV1 + TV2 | 28/11 | xong 29/11: TV1 tải PlantUML 1.2026.10 (bản phát hành chính thức, đã kiểm SHA-256) vào `tools/plantuml.jar` trên máy mình; file 28 MB nên không commit, ai cần thì tải bản cùng phiên bản |
| ~~Cài Java~~ | TV1 | 28/11 | xong: máy TV1 (Fedora) có OpenJDK 25 |
| Thầy có tính file `.cshtml` vào `git blame` không | TV1 hỏi thầy | trước 4/12 | chưa hỏi; trong lúc chờ, nhóm tự đo cả `.cshtml`, `.js`, `.css` (PLAN 3.1) |
| ~~Dời lịch M2–M9 hay giữ~~ | TV1 + TV2 | 26/11 | xong 27/11: giữ hạn slide 30/11, TV1 làm dồn M2–M8 trong 27–29/11 |
| ~~Đối chiếu HuongdanXDHTTTQL: cây BFD 3 nhánh chung hay 8 nhánh theo phân hệ~~ | TV1 + TV2 | M3 | 27/11 chốt giữ 8 nhánh; 29/11 đổi theo góp ý của thầy: 3 nhánh chung + 7 nhánh nghiệp vụ (`docs/PLAN.md` mục 4.2, `02-bfd.md` mục 3); chờ TV2 duyệt trong PR `tv1/m3-bfd-uc` |
| ~~Đối chiếu HuongdanXDHTTTQL: tên Form đánh số liên tiếp hay theo người~~ | TV1 + TV2 | M8 | xong 27/11: theo người, tên tiếng Anh (`docs/PLAN.md` mục 5.1) |
| ~~Đối chiếu HuongdanXDHTTTQL: `Dlllib`, tên solution kèm phiên bản~~ | TV1 | P2 | xong 27/11: không làm |
| Mẫu báo cáo cuối của thầy (Word/LaTeX) | ai có | 10/12 | chưa có |
| Ngày vấn đáp cụ thể của nhóm | cả hai | khi có lịch | chưa có |
| ~~Merge PR #1 vào `develop`~~ | TV1/TV2 | 22/11 | xong 25/11 (`fd7b7e4`) |
| ~~Xác nhận phân công v2 (PLAN mục 6.2)~~ | TV2 | 22/11 | xong 25/11 (review approve PR #4) |
| ~~File HuongdanXDHTTTQL~~ | ai có | 26/11 | xong 25/11: `docs/slide_checklist/HuongdanXDHTTTQLv1_1.pdf`, file ngoài repo, mỗi người tự giữ bản |
| ~~File checklist chấm điểm~~ | ai có | — | xong: `docs/slide_checklist/Checklist_BTL_HTTTQL_v2026.xlsx`, sheet "Nhóm 02 người"; file ngoài repo, mỗi người tự giữ bản |

## 8. Quyết định lệch khỏi plan
Khi lệch: ghi ngày, ai đề xuất, lệch gì so với mục nào của `docs/PLAN.md`, lý do, ai đã duyệt.

| Ngày | Ai | Lệch gì (mục PLAN) | Lý do | Ai duyệt |
|---|---|---|---|---|
| 25/11 | TV2 | Q7 (PLAN 5.3): quốc tịch Việt Nam → CCCD đúng 12 chữ số; quốc tịch khác → hộ chiếu 6–9 ký tự chữ và số. PLAN chỉ ghi "CCCD 12 số" | khách nước ngoài không có CCCD | TV1 + TV2 (PR #3 `3ccc924`, PR #4) |
| 25/11 | TV2 | Q9 (PLAN 5.3): điểm khi trả phòng tính theo hạng khách đang có **trước khi** trả phòng; hạng mới (nếu lên hạng) áp dụng từ lần ở sau | một cách tính duy nhất để bảng tính tay R5 và test khớp nhau | TV1 + TV2 (PR #3 `3ccc924`, PR #4) |
| 25/11 | TV2 | Q11 (PLAN 5.3): chiến dịch phải có ít nhất một khách; khách trở nên không đủ điều kiện giữa lúc xem trước và lúc lưu thì bị loại, các khách còn lại vẫn được lưu và được báo rõ khách nào bị loại | PLAN chưa nói trường hợp danh sách rỗng và khách đổi điều kiện giữa chừng (UC10 A3a, E3) | TV1 + TV2 (PR #3 `3ccc924`, PR #4) |
| 25/11 | TV1 | Bản kế hoạch gốc (mục 8 "Bước làm ngay", bước 3) định chuyển tài liệu v1 vào `docs/archive/`; M1 xóa hẳn khỏi cây thư mục (bản v1 vẫn còn trong lịch sử git, `fd7b7e4`) | tránh giữ hai bộ tài liệu song song trong repo | TV1 + TV2 (PR #4) |
| 25/11 | TV1 + TV2 | File checklist và HuongdanXDHTTTQL (PLAN mục 0) không đưa lên repo; mỗi người tự giữ bản ở `docs/slide_checklist/` (đã `.gitignore`) | repo public, đây là tài liệu của giảng viên | TV1 (TV2 đề nghị có file hoặc ghi rõ là file ngoài repo, PR #4) |
| 25/11 | TV2 | Q10 (PLAN 5.3, cột "Cài ở đâu"): bỏ `Customer.SpendPoints`; điều kiện đổi quà do `Reward.EnsureCanRedeem(tier, balance)` quyết định, số dư là tổng sổ điểm và không lưu (`07-thiet-ke-lop.md` mục 4.1) | `Customer` không giữ số dư nên không có gì để trừ; tránh hai nơi cùng giữ số dư | TV1 + TV2 (PR #3) |
| 25/11 | TV2 | File task mục 1.1 ("mỗi người, mỗi module một nhánh"): P1 của TV2 nằm trên một nhánh `tv2/p1-analysis` (PR #3), mỗi module một commit | PR #3 mở trước khi có file task; tách lại thì mất lịch sử review | TV1 + TV2 (PR #3) |
| 26/11 | TV2 | Q13 (PLAN 5.3): không xóa khách đã có lưu trú, ticket **hoặc đã nằm trong chiến dịch**; `Customer.EnsureCanBeDeleted(hasStays, hasTickets, inCampaigns)`. PLAN chỉ ghi "lưu trú hoặc ticket" | khách chưa ở lần nào vẫn có thể nằm trong chiến dịch; xóa khách này thì khóa ngoại `campaign_targets.CustomerId` (RESTRICT) chặn với lỗi khó hiểu, còn `CASCADE` làm mất số liệu R4 (`06-erd.md` mục 3.5) | TV1 + TV2 (PR #3) |
| 26/11 | TV2 | PLAN 5.2 (`point_transactions.Reason`): bỏ giá trị "Điều chỉnh", chỉ còn `Stay`, `Goodwill`, `Redemption`; hoàn điểm khi hủy lượt đổi dùng chung `Redemption` (dòng dương cùng `RedemptionId`). R3: điểm đã tích = tổng dòng `Stay` + `Goodwill`; điểm đã đổi = −tổng dòng `Redemption` (ròng, lượt đã hủy góp 0) | không UC, Form hay quyền nào cho phép chỉnh điểm tay; thêm giá trị thì thành code chết | TV1 + TV2 (PR #3) |
| 26/11 | TV2 | PLAN 4.2 (tên nhánh BFD): F5–F8 đổi sang động từ (F5 Quản lý hồ sơ khách hàng, F6 Quản lý lưu trú, F7 Quản lý khách hàng thân thiết, F8 Chăm sóc khách hàng theo chương trình, đổi chữ "chiến dịch" ngày 28/11 theo chốt 27/11); thêm F7.3 Cộng điểm thiện chí (tự động); phân rã F5–F8 đến cấp 4 (`02-bfd.md` mục 2.3). Mã F giữ nguyên | góp ý của thầy: mọi chức năng là động từ, BFD thể hiện đủ mọi chức năng | TV2 approve PR #11 (29/11), TV1 sửa PLAN 4.2 ở đó; tên tiến trình 5.0–8.0 của DFD mức 0 chưa đổi |
| 29/11 | TV2 | Cây chức năng (PLAN 4.2, cấp 4) thêm F5.2.5 Ghi tương tác với khách, F5.2.6 Xem phiếu yêu cầu, F6.1.3 Xem phòng theo loại; ghi tương tác dùng quyền sửa hồ sơ khách (Admin, Quản lý, Lễ tân), không đổi ma trận quyền | thầy yêu cầu cây thể hiện mọi chức năng; hồ sơ 360 cần ghi được cuộc gọi, email của khách | TV2; chờ TV1 (PR #9) |
| 29/11 | TV2 | Hợp đồng M6 (`07` mục 6.2): đề xuất `IReportExporter.Export(tables, Stream)` và `ReportTable.Subtitle`; đề xuất `IEmployeeDirectory.GetNames` (TV2 khai báo, TV1 cài; PLAN 4.5 và `CLAUDE.md` chưa sửa, chờ cả hai duyệt); đề xuất cho service ném lỗi "Không tìm thấy …" | bản web trả file cho trình duyệt, R2 ba trang tính; hồ sơ 360 và chương trình chăm sóc cần tên nhân viên | TV2; chờ TV1 (PR #15, #9) |
| 26/11 | TV2 | PLAN 4.2 (cấu trúc cây): đề xuất cây tổng theo chuẩn 3 nhánh chung (Quản trị hệ thống, Quản lý danh mục, Báo cáo thống kê) + nhánh nghiệp vụ; F6.1, F7.1 xếp vào Quản lý danh mục, F8.2 vào Báo cáo thống kê (`02-bfd.md` mục 2.4) | góp ý của thầy; checklist ghi chuẩn "3 nhánh chung + nhánh riêng" | TV1 dựng cây tổng ở PR #11, TV2 approve (29/11): F5–F8 giữ thành bốn nhánh nghiệp vụ riêng |
| 26/11 | TV2 | PLAN 6.4 (nền chung P2 của TV1: "bỏ JSON"): TV2 bỏ trước phần JSON của phân hệ mình (mapper, record, 4 file dữ liệu khách/booking/phòng/loại phòng), service và Form v1 của khách/đặt phòng; `Program.cs` dùng `InMemoryRepository` rỗng cho khách, booking, phòng tới P3. Sửa kèm file của TV1: `MainForm` (bỏ menu khách/đặt phòng), `SurveyForm` (bỏ tham số `CustomerService` chưa dùng) | viết lại `Customer`/`Booking` theo v2 không cần chờ P2, và không phải viết mapper tạm sẽ bỏ ngay ở P3 | TV1 + TV2 (TV1 đồng ý trước khi làm, 26/11; xác nhận khi approve PR #5, 28/11) |
| 27/11 | TV1 | Giao diện đổi từ WinForms sang web: ASP.NET Core Razor Pages + Bootstrap 5 + Bootstrap Icons + Chart.js, bỏ `ScottPlot.WinForms`; chạy tại `http://localhost:5080`; đăng nhập cookie; `Program.cs` dựng đối tượng theo từng request (PLAN 3, 5.6, mục mới 3.1) | thầy yêu cầu ngày 26/11; thầy trả lời: chạy localhost là đủ, không bắt buộc công nghệ, tên trang theo HuongdanXDHTTTQL, mục checklist WinForms chấm theo phần tương đương, hạn không đổi | TV1 + TV2 (bản kế hoạch chuyển đổi, 27/11) |
| 27/11 | TV1 | Tên trang chốt tiếng Anh theo khung slide: `frm000_login` … `frm207_bc_customer_360`; giữ BFD 8 nhánh; bỏ `Dlllib`, tên solution kèm phiên bản, tên bảng viết hoa (PLAN 5.1, 5.6) | slide cho phép tiếng Anh; code đã toàn tiếng Anh | TV1 + TV2 (27/11) |
| 27/11 | TV1 | Chữ trên giao diện và tài liệu: "Phiếu yêu cầu" (code `SupportTicket`), "Chương trình chăm sóc" (code `Campaign`); đổi tên nút lá BFD và UC theo (PLAN 4.2, 4.3) | khớp menu với BFD/UC (tiêu chí 3.1) | TV1 + TV2 (27/11) |
| 27/11 | TV1 | TV2 nhận thêm phần dùng chung giao diện và hạ tầng integration test, hạn 7/12 (PLAN 6.2, 6.5) | cân `git blame`; hai phân hệ trông như một | TV1 + TV2 (27/11) |
| 27/11 | TV1 | Mốc đo `git blame`: 28/11, 4/12, 6/12, 9/12, 13/12 thay cho mỗi Chủ nhật; đo trên `.cs`, `.cshtml`, `.js`, `.css`, bỏ `wwwroot/lib`, `*.Designer.cs` và tài liệu; luật giữ blame (PLAN 3.1, 6.6, 7) | phát hiện lệch sớm hơn; phần dùng chung của TV2 phần lớn là `.cshtml`/`.css`/`.js` (TV2 đề nghị ở review PR #6) | TV1 + TV2 (27/11) |
| 27/11 | TV1 + TV2 | Tông màu Navy & đồng thau; font Cormorant Garamond + Be Vietnam Pro; không làm chuông báo SLA; giữ hạn P1, TV1 làm dồn M2–M8 trong 27–29/11 (PLAN 3.1, 6.3) | hai người chọn | TV1 + TV2 (27/11) |
| 28/11 | TV2 | Khung web (bản đầu của PR #6 giao TV1 làm `_Layout`, menu, khung `Program.cs`): TV2 làm project `HotelCRM.GUI`, `_Layout` (thanh bên, thanh trên), menu, toast, `site.css`, `site.js` và khung `Program.cs`. TV1 giữ đăng nhập cookie, lọc menu theo vai trò, `ErrorHandler`, nền SQLite và nội dung trang chủ | cần trang chạy thật cho slide và buổi trình bày 30/11 | TV1 + TV2: đã ghi vào PR #6 (TV2 approve 28/11); TV1 xác nhận thêm khi approve PR #10 |
| 29/11 | TV1 | PLAN 4.2 (cây BFD; thay quyết định "giữ 8 nhánh" ngày 27/11 ở PLAN 3.1): 3 nhánh chung (F1 Quản trị hệ thống, Quản lý danh mục, Báo cáo thống kê) + 7 nhánh nghiệp vụ (F2–F8); tên động từ (F5–F8 lấy tên TV2 đề xuất ở PR #8, PR #9), phân rã tới cấp 4, thêm F7.3 (tự động, không có trang) và F4.1.1 (tạo phiếu khảo sát chờ, tự động); giữ mã F cũ; F1 đổi tên "Hệ thống & nhân sự" → "Quản trị hệ thống"; `bfd.puml` lấy khối bằng `!includesub` | góp ý của thầy (TV2 ghi ở PR #9); vẫn đạt ≥ 6 nhánh, ≥ 3 nhánh/TV | TV1; chờ TV2 duyệt (PR `tv1/m3-bfd-uc`) |
| 29/11 | TV1 | Q1, Q2 (PLAN 5.3): mở lại phiếu yêu cầu cũng kiểm `MaxActiveTickets` với người sẽ được giao; Quản lý giữ người cũ hoặc chọn người khác (ô "Giao cho"). PLAN không nói mở lại có xét tải không | không lúc nào có nhân viên giữ quá 5 phiếu đang mở; khớp UC04 luồng D (`03-use-case.md`, `04-quy-tac.md` Q1, Q2) | TV1; chờ TV2 (PR M4) |
| 29/11 | TV1 | `DataAccessException` (PLAN 5.6 chỉ ghi "DAL bọc lỗi SQLite"): khai báo ở `Domain/Common`, kế thừa `Exception`, chỉ DAL ném (`04-quy-tac.md` mục 2.3) | `ErrorHandler` ở GUI phải nhận ra lỗi này mà GUI chỉ tham chiếu DAL trong `Program.cs` | TV1; chốt ở M6 |
| 29/11 | TV1 | `IStayLookup` (PLAN 4.5) cần thêm một hàm trả thông tin lưu trú (khách, phòng, ngày) theo lô cho phiếu khảo sát chờ (`05-dfd.md` mục 3.2, UC05) | `surveys` chỉ có `BookingId`, TV1 không đọc `bookings` | TV1; chốt chữ ký với TV2 ở M6 |
| 29/11 | TV1 | File task mục 1.5 (tác nhân "Quản trị hệ thống (Admin)"): trên DFD tác nhân ghi là "Admin" (`05-dfd.md` mục 1.2) | từ 29/11 tiến trình 1.0 tên "Quản trị hệ thống", trùng tên tác nhân | TV1; chờ TV2 (sơ đồ F7 đổi theo) |
| 29/11 | TV1 | PLAN 4.1 (ma trận quyền, dòng "Báo cáo, dashboard, xuất Excel": chỉ Admin, Quản lý): 3 ô số liệu CSKH trên trang chủ `frm001_main` (phiếu chưa đóng, đạt SLA, hài lòng trung bình) hiện cho mọi vai trò; dòng đó hiểu là `frm106`, `frm207` (`09-giao-dien.md` mục 2.2) | ô số liệu chỉ là số đếm để biết việc trong ngày, không lọc, không xuất Excel; bản mẫu 27/11 đã hiện cho mọi vai trò | TV1; chờ TV2 (PR M8) |
| 29/11 | TV1 | PLAN 4.5 (cột "Dùng cho"): `ICustomerDirectory` thêm `GetSummaries` (tên, hạng theo lô; dùng cho lưới frm103 ngoài R2); `IStayLookup` thêm `GetStays` (khách, phòng, ngày của nhiều booking; dùng cho frm105 ngoài Q4); `ITicketQuery` thêm `GetCustomerTickets` cho hồ sơ 360 (đề xuất của TV2, PR #9) | `surveys` chỉ có `BookingId`, `tickets` chỉ có `CustomerId`, và mỗi bên không đọc bảng của bên kia: hai trang cần một hàm theo lô để không N+1 (`07` mục 6.1) | TV1; chờ TV2 (PR M6) |
| 29/11 | TV1 | File task mục 2, 3.5 ("họp chốt hợp đồng interface 27/11"): chốt bằng biên bản nháp trong PR M6, TV2 xác nhận khi review, thay cho buổi họp 27/11 | phần TV1 của M6 làm dồn 29/11 | TV1; chờ TV2 (PR M6) |
| 29/11 | TV1 + TV2 | Hợp đồng M6 sửa theo review PR #15: thêm `ICustomerDirectory.FindIds`, `IStayLookup.GetRoomNumbers`, interface mới `IEmployeeDirectory` (TV2 khai báo, TV1 cài); `IReportExporter.Export(IReadOnlyList<ReportTable>, Stream)`; "không tìm thấy" là lỗi service tự ném (`CLAUDE.md`, mục Kiến trúc) | `Search` giới hạn 20 làm frm103 thiếu phiếu; cột "Phòng" frm103 và cột tên nhân viên frm201, frm206 cần hàm theo lô; R2 cần 3 trang tính | TV2 đề xuất (review PR #14, #15); TV1 đồng ý, chờ TV2 approve PR #15 |
| 29/11 | TV1 | PLAN 5.6, `CLAUDE.md` (mục Kiến trúc), PLAN 6.4: bỏ `appsettings.example.json`, chỉ có `appsettings.json` | file không chứa bí mật và đã nằm trong repo, file mẫu chỉ trùng nội dung (file task P2 câu hỏi 7.10) | TV1 + TV2 (review PR #18, 29/11) |
| 30/11 | TV1 + TV2 | PLAN 5.2: bỏ lệnh "tạo lại CSDL mẫu" của Admin; muốn có lại dữ liệu mẫu thì xóa `hotel.db` rồi chạy lại (sửa cả `01-khao-sat.md` mục 6 dòng 3) | không phục vụ tiêu chí nào của checklist; app đã tự tạo CSDL khi chưa có file (file task P2 câu hỏi 7.15) | TV2 đề xuất (review PR #18, 29/11), TV1 đồng ý 30/11 |
| 30/11 | TV1 + TV2 | File task P1 mục 3.5 (file `.cs` interface ranh giới "viết ở P2"): interface đã có lớp cài v1 dời sang đầu P3 (5/12); 4 interface chưa ai cài (`ISurveyScheduler`, `ICustomerCareStats`, `IEmployeeDirectory`, `IReportExporter`) được thêm ở P2 | đổi chữ ký ở P2 làm hỏng build ở lớp cài v1 của người kia (file task P2 câu hỏi 7.7) | TV1 đề xuất, TV2 đồng ý (review PR #18, 29/11) |
| 29/11 | TV1 | PLAN 6.7: `UnitOfWork` + repository mẫu + `schema.sql`, `DatabaseInitializer`, tài khoản 4 vai trò đưa lên 2/12 thay cho 4/12 | khớp PLAN 3.1 ("trước 2/12"); TV2 có nền CSDL sớm hơn 2 ngày (file task P2 câu hỏi 7.6) | TV1 + TV2 (review PR #18, 29/11) |

## 9. Nhật ký
| Ngày | Ai | Việc |
|---|---|---|
| 22/11 | TV1 + TV2 | Chốt kế hoạch v2 (file ngoài repo; nội dung đưa vào `docs/PLAN.md` ở M1) |
| 25/11 | TV1 | Merge PR #1 (`feature/b-customer` → `develop`, `fd7b7e4`) |
| 25/11 | TV2 | Tạo nhánh `v2` từ `develop` và đẩy lên GitHub kèm commit `96149d4` "Rewrite CLAUDE.md for the v2 plan" (đẩy thẳng, không qua PR). Mở PR #2 `tv2/domain` → `v2` |
| 25/11 | TV1 | **M1** trên nhánh `tv1/m1-setup` (tách từ `v2` = `96149d4`, để `v2` không phải force-push): viết lại `CLAUDE.md` từ bản `96149d4` (bỏ đoạn "dừng nếu PLAN còn v1", thêm ghi chú rules v1 → PLAN v1 trong lịch sử git, bỏ nhắc patch/`local/b-work`, thêm cột "Dùng cho" của interface, interface khai báo theo người); xóa tài liệu v1 khỏi cây thư mục (`docs/PLAN.md`, `docs/PROGRESS.md` bản v1 và 5 file `docs/tasks/stage-*.md`; vẫn xem được bằng `git show fd7b7e4:<đường dẫn>`); không đưa bản kế hoạch gốc vào repo; viết `docs/PLAN.md` v2, `docs/PROGRESS.md` v2, `docs/tasks/v2-p1-analysis.md` |
| 25/11 | TV1 | Dọn đồ v1 (chỉ ở máy TV1, không đụng GitHub): xóa `docs/TEAM-BRIEF.md` và thư mục `handoff/` (patch 01–09 kèm `.msg.txt`, `README.txt`, `export-patch-SKILL.draft.md`, `stage3-notes.md`; cả hai đều bị `.gitignore`, không có trong git); bỏ 2 mục `handoff/` và `docs/TEAM-BRIEF.md` khỏi `.gitignore`; xóa worktree `.claude/worktrees/b-work` (sạch); xóa nhánh cục bộ `local/b-work` (`d837bb1`, chưa từng push) và `feature/a-ticket` (`2d06e0b`, đã merge vào `develop`) |
| 25/11 | TV2 | Review PR #4: approve, xác nhận phân công v2; đề nghị ghi các quyết định lệch vào mục 8 và xử lý `docs/slide_checklist/`; nhận sửa PR #3 theo file task |
| 25/11 | TV1 | Sửa PR #4 theo review (mục 8, `docs/slide_checklist/` ngoài repo + `.gitignore`), merge PR #4 vào `v2` |
| 25/11 | TV2 | Rebase PR #3 lên `v2` (`37884a0`; commit "Record the three decisions agreed with TV1" đổi mã từ `284ee92` thành `3ccc924`). Sửa 10 file `docs/analysis/` theo khung của file task (mục của TV1 và mục chung TV1 để dòng chờ); bỏ mã YC tự đặt, dùng mã F; ảnh biểu mẫu vào `docs/analysis/bieu-mau/`; đổi tên `use-case-tv2.iuml`, `dfd-level1-f7.puml`; DFD F7 theo Gane–Sarson với kho D5, D9, D10; mã test TC2-11…TC2-14; thêm loại ngoại lệ + thông báo cho UC08–UC10, Strategy (7.2), Observer phía nhận (7.3), cây `MembershipTier` (8.2), phác thảo bố cục 7 Form, kế hoạch tiêm lỗi |
| 26/11 | TV2 | Sửa PR #3 theo review approve của TV1 (26/11): mục 8 đổi 2 dòng sang "TV1 + TV2", thêm dòng Q13 mở rộng và dòng bỏ "Điều chỉnh" của `PointReason` (kèm cách R3 tính điểm đã đổi); Q13 mở rộng ở `04`, `06` mục 3.5, `07` mục 4.1/4.3, `class-tv2.iuml`; thêm ca "khách chỉ nằm trong chiến dịch" vào TC2-10; sửa tiêu đề, mô tả PR |
| 26/11 | TV2 | Merge PR #2 (`45f9df8`) và PR #3 (`e6264a3`) vào `v2`. Nhánh `tv2/domain-2` (Domain đợt 2, 5 commit): (1) bỏ JSON, service, Form và test service v1 của phân hệ TV2 (TV1 đồng ý trước); (2) viết lại `Customer` (Q7 giấy tờ theo quốc tịch, ngày sinh, đồng ý ưu đãi; Q9 `EarnPoints`; Q13 `EnsureCanBeDeleted(hasStays, hasTickets, inCampaigns)`) và `Interaction` thành thực thể riêng, bỏ `InteractionHistory`; (3) viết lại `Booking` (tham chiếu bằng Id, `RatePerNight` chốt, `CheckOut(now)`) và `Room` (Q8, thông báo nêu ngày booking đang giữ phòng); (4) xử lý góp ý PR #2 (`ForRedemption` kiểm trạng thái, `MembershipTier.FromName` đi dọc `Next()`, giữ `ResponseRate` và ghi phản hồi trước ngày bắt đầu có chủ ý); (5) tài liệu. Test 107/109 xanh (2 đỏ là `SurveyServiceTests`, đỏ sẵn trên `v2`) |
| 26/11 | TV1 + TV2 | Thầy yêu cầu chuyển giao diện sang web và trả lời 5 câu hỏi (chạy localhost là đủ, không bắt buộc công nghệ, tên trang theo HuongdanXDHTTTQL, mục WinForms chấm theo phần tương đương, hạn không đổi) |
| 26/11 | TV2 | Theo góp ý của thầy: thêm "Khảo sát cái gì, tham khảo hệ thống nào" (OPERA Cloud, Marriott Bonvoy, Hilton Honors, HubSpot/Salesforce; phần chung/riêng) vào `01-khao-sat.md`; phân rã F5–F8 đến cấp 4, tên động từ, đề xuất xếp vào 3 nhánh chung, prompt + mẫu phân rã cho AI (`02-bfd.md` mục 2.3–2.5, `bfd-tv2.iuml`); kịch bản demo 8 bước và bảng "quy trình còn thiếu chức năng gì" (`03-use-case.md` mục 6). Rút slide phần TV2 cho buổi trình bày 15–20 phút, chi tiết chuyển sang phụ lục |
| 27/11 | TV2 | Đồng ý (miệng, 27/11) toàn bộ bản kế hoạch chuyển giao diện sang web của TV1; cùng chọn tông Navy & đồng thau, font Cormorant Garamond + Be Vietnam Pro, không làm chuông SLA, giữ hạn P1. Góp ý trong review PR #6: đo `git blame` tính cả `.cshtml`, `.js`, `.css` (bỏ `wwwroot/lib`, `*.Designer.cs`); test v1 của TV2 do TV2 tự xóa |
| 27/11 | TV2 | Xóa 2 file test v1 do TV2 viết: `Assignment/AssignmentStrategyTests.cs` (3 strategy phân công cũ, TV1 xóa phần code ở P2) và `Customers/SurveyServiceTests.cs` (khảo sát nay thuộc TV1, TV1 viết test mới). Build 0 warning, 60 test xanh |
| 27/11 | TV1 | Mở PR `tv1/web-plan`: đưa quyết định chuyển sang web vào `CLAUDE.md`, `docs/PLAN.md` (mục mới 3.1, sửa 0, 3, 4.2, 4.3, 5.1, 5.6, 6, 7, 8, 9), file này, `docs/tasks/v2-p1-analysis.md` |
| 27/11 | TV1 | **M2** trên nhánh `tv1/m2-khao-sat` (từ `v2`): điền phần TV1 của `docs/analysis/01-khao-sat.md`, chỉ thay 7 dòng chờ, không sửa phần TV2: mục 1 (đặt vấn đề, ý nghĩa, đối chiếu khung "Khảo sát" của HuongdanXDHTTTQL slide 4–7), mục 2 (4W+1H toàn hệ thống + bảng đầu ra BM1–BM7, R1–R5, D1–D11, L1–L6), mục 3.1 (hiện trạng, 9 nhược điểm → Q/F), mục 4.1 (BM1–BM3 dựng lại, ô → cột → trang), mục 5.1 (F1.1–F4.2 + số liệu nghiệp vụ), mục 6 (21 yêu cầu phi chức năng theo bản web), mục 7 (phạm vi). Góp ý phần TV2 ghi trong PR |
| 28/11 | TV1 | Sửa PR #6 theo review TV2 (27/11): phạm vi đo `git blame` (`.cs`, `.cshtml`, `.js`, `.css`, bỏ `wwwroot/lib`) ở `CLAUDE.md` và PLAN 3.1; file v1 ai viết người đó xoá (PLAN 3.1 việc 2); bỏ dòng nhật ký 27/11 của TV2; thêm "3 strategy phân công cũ" vào danh sách xoá (PLAN 6.4, mục 3), dòng `DatabaseInitializer` ở PLAN 6.7, ContentRoot = `AppContext.BaseDirectory` (PLAN 3.1 việc 8). Theo PR #10: khung web (`HotelCRM.GUI`, `_Layout`, menu, toast, khung `Program.cs`) chuyển sang TV2; lọc menu theo vai trò giữ ở TV1 (theo đề xuất của TV2 ngày 28/11) (`CLAUDE.md` Phân công, PLAN 3.1, 5.6, 6.2–6.5, 6.7, 9). Theo PR #8: "chiến dịch", "Ticket" → "chương trình chăm sóc", "phiếu yêu cầu" ở tên BM7 (PLAN 5.1, 6.5) và danh mục chung (file task mục 1.5) |
| 28/11 | TV2 | Dựng khung web trên nhánh `tv2/web-shell`: project `HotelCRM.GUI` (Razor Pages, `net10.0`) trong `HotelCRM.sln`; font và Bootstrap Icons để trong `wwwroot/lib` để chạy không cần mạng; mở PR vào `v2` |
| 28/11 | TV2 | Sửa PR #10 theo review TV1: bỏ jQuery, jquery-validation, jquery-validation-unobtrusive và `_ValidationScriptsPartial` (ngoài danh sách thư viện đã chốt); thẻ nền trắng, chữ phụ dùng màu của tông (tương phản 6,53:1 trên thẻ); content root đặt là thư mục chứa file chạy, đã thử `dotnet run`, DLL và bản publish chạy từ thư mục khác. Thêm việc khung web vào mục 4 |
| 28/11 | TV1 | Sửa PR #8 theo review TV2 (27/11), `01-khao-sat.md`: mục 3.1 trích đủ khóa luận (lễ tân "tiếp nhận, giải quyết" phàn nàn, mục 1.1.5, 2.2.6; "lễ tân không xử lý" ghi là quyết định thiết kế), ghi rõ phần nào là kịch bản nhóm dựng (thêm cột "Căn cứ"), câu Oxmaint về trạng thái; mục 2 ô When (chỉ mở lại từ Đã giải quyết); mục 6 dòng 12 (giao dịch nghiệp vụ, liệt kê cột người làm), dòng 18 (≤ 2 giây trên máy của nhóm), dòng 19 (hai lớp + một dòng đăng ký; không `CHECK` trên `tickets.Type`) |
| 28/11 | TV1 | Sửa PR #8 theo review approve của TV2 (28/11): ý "nhân viên kỹ thuật giúp" dẫn mục 2.2.10 của khóa luận (không phải 2.2.6); mục 6 dòng 12 nói rõ 4 bảng không lưu người sửa, nhận/trả phòng chỉ lưu thời điểm; mục 3.1 ghi việc lễ tân làm tại quầy nằm trong ghi chú giải quyết (Q6). Merge PR #8 |
| 28/11 | TV2 | Sửa phần TV2 của `01-khao-sat.md` theo góp ý trong PR #8: bản web ở ô Where, tên trang mới, cột "Trên trang" với ô InputModel thay tên control, cột có lưu đổi "Tính" → "Tự ghi" (cả dòng khách của BM7), "phiếu yêu cầu", "chương trình chăm sóc". Tên chức năng giữ dạng động từ, đề nghị TV1 sửa PLAN 4.2 |
| 28/11 | TV2 | Đồng bộ `02-bfd.md`, `03-use-case.md`, `bfd-tv2.iuml`, `use-case-tv2.iuml`: tên trang mới, "chương trình chăm sóc", tên chức năng F5–F8 trùng với `01-khao-sat.md` mục 5.2 |
| 28/11 | TV2 | Rà phần TV2 theo bản web: từ ngữ mới ở `04`, `06`, `07`, `08`, `10`, sơ đồ L3 và DFD F7, slide phần TV2; viết lại `09-giao-dien.md` mục 1 và 4 cho trang web; đổi Call Stack ở `08` sang handler `OnPost…`; ghi ở `07` mục 6.2 việc TV1 đã đồng ý (a)–(c) ở PR #3 |
| 28/11 | TV2 | Đề xuất thêm `ITicketQuery.GetCustomerTickets` (record `CustomerTicket`) cho tab Phiếu yêu cầu ở `frm201`: PLAN 5.1 bản web có tab này nhưng hợp đồng chỉ trả số lượng, TV2 không đọc bảng `tickets`. Ghi ở `07` mục 6.2, `09` mục 4.3, slide phụ lục; chờ TV1 duyệt, chưa viết code |
| 28/11 | TV2 | Điền bảng "Nguồn khảo sát" mục 3.2 của `01` bằng tài liệu công bố (khóa luận khách sạn Lạc Long, OPERA Cloud, Marriott Bonvoy, HubSpot, Salesforce), tra cứu với AI; chỉ giữ ở bảng so sánh những chức năng nguồn có nêu; ghi rõ phần "Cách làm hiện tại" là kịch bản nhóm dựng; chưa phỏng vấn trực tiếp |
| 28/11 | TV2 | Mở PR #9 (`tv2/m9-slides` → `v2`). Tạo `11-tu-danh-gia-l2.md` (khung và mục 3), điền lại minh chứng [TV2] cột H của file tự đánh giá L2 theo số đo cùng ngày (test, `git blame`, commit); file `.xlsx` chưa đưa lên repo, chờ TV1 quyết |
| 29/11 | TV1 | **M3** trên nhánh `tv1/m3-bfd-uc` (từ `v2`): `02-bfd.md` mục 1 (cây tổng), 2.1 (F1–F4 ↔ trang ↔ UC ↔ Service, bảng cấp 4), 3 (đối chiếu Huongdan và góp ý của thầy); `03-use-case.md` mục 1 (tác nhân, có tác nhân trừu tượng "Nhân viên"), 2, 3.1, 4 (L1–L6 kèm UC), 5.1 (UC04), 5.2 (UC05); `bfd.puml`, `bfd-tv1.iuml`, `use-case.puml`, `use-case-tv1.iuml`; sửa PLAN 4.2, 5.10 và file task theo cây mới; xuất `use-case.png`. `bfd.png` xuất được khi `bfd-tv2.iuml` có khối `DANHMUC`, `NGHIEPVU`, `BAOCAO` |
| 29/11 | TV1 | Sửa PR #11 theo review approve của TV2 (29/11): `02-bfd.md` câu mở đầu ghi `!includesub`; tiêu chí "Hợp lý và cân đối" tính theo chức năng cấp 3 (2–6 chức năng cấp 4, trừ F7.3 tự động); PLAN 5.10 Use Case liên PH 7 → 8; `03-use-case.md` mục 4 thêm UC07 lấy phiếu của khách qua `ITicketQuery.GetCustomerTickets`. `bfd.png`, `use-case.png` xuất lại sau khi PR #9 merge |
| 29/11 | TV1 | Sửa M3 cho khớp M6 (PR #15): UC04 (đoạn chung và luồng C) và L2 ghi đúng thứ tự "đổi trạng thái → observer chạy ngay trong lời gọi → lưu phiếu, ghi nhật ký → commit", E10 trỏ bước C2.2; F2.1 dùng `CreateTicket`, ô phòng bắt buộc với phiếu sửa chữa (`RoomId` có ở mọi loại); các câu "chốt ở M6" trỏ về `07-thiet-ke-lop.md` |
| 29/11 | TV1 | **M4** trên nhánh `tv1/m4-quy-tac-dfd` (từ `v2`), chỉ thay 7 dòng chờ, không sửa phần TV2: `04-quy-tac.md` mục 1 (vai trò, ma trận quyền kèm hàm `EnsureCan…` và thông báo, kiểm quyền ở Service), mục 2 (cây ngoại lệ, quy ước thông báo; file này là bản chuẩn câu báo lỗi), mục 3 (Q1–Q6; Q3 có 6 ví dụ SLA tính tay, đã chạy thử đúng công thức `CalculateDueAt`; mở lại phiếu kiểm Q2 theo UC04); `05-dfd.md` mục 1–4 (ký hiệu, tác nhân, kho D1–D11, DFD ngữ cảnh, mức 0, mức 1 F3, kiểm cân bằng); sơ đồ `dfd-context`, `dfd-level0`, `dfd-level1-f3` (`.puml` + `.png`). Phát hiện kèm: `IsOverdue` của v1 sai với phiếu mở lại (sửa ở P2). Cùng ngày sửa câu thông báo UC04, UC05 trong PR #11 cho khớp `04-quy-tac.md` |
| 29/11 | TV1 | Sửa PR #12 theo review TV2 (29/11): DFD mức 0 vẽ D9 hai chiều với 3.0 và 6.0 (xét hạng theo điểm đã tích, Q9), nhãn D2 → 5.0 thêm phiếu của khách (`GetCustomerTickets`); DFD mức 1 F3 thêm D9 → 3.2; bảng 1.5, 3.2, 4.1–4.4 của `05-dfd.md` theo; xuất lại `dfd-level0.png`, `dfd-level1-f3.png`. `04-quy-tac.md`: "Lưu trú 15" → "Đặt phòng 15"; câu ngày kết thúc theo câu trong `Campaign` ("bằng hoặc sau") |
| 29/11 | TV1 | **M5** trên nhánh `tv1/m5-erd` (bản viết 27/11 đưa lên `v2` mới, đổi sang LF), chỉ thay 5 dòng chờ của `docs/analysis/06-erd.md`, không sửa phần TV2: mục 1 (ảnh ERD tổng, ký hiệu, thứ tự ghép), mục 2 (7 bảng TV1: cột, kiểu, ràng buộc, index, ô BM1–BM3, kho D1–D4; một bảng cho mỗi cây kế thừa; `ticket_logs` 6 thao tác, `FromState` NULL ở dòng Lập; `AssignedAgentId` đổi khi phân công lại và mở lại theo Q1, Q2), phần TV1 mục 4 (3 khóa nối sang TV2, đều RESTRICT), mục 5 (3NF; `surveys` không lưu `CustomerId`; 2 bảng n–n có thuộc tính; cột lưu có chủ đích), mục 7 (17 bảng, 4 n–n, 5 khóa nối, danh mục 4/17). Sơ đồ `erd.puml` (ghép `erd-tv1.iuml` bằng `!includesub` trước và sau `erd-tv2.iuml`), `erd-tv1.iuml`, `erd.png`. Chốt bỏ `tickets.UpdatedAt` (thời điểm đổi gần nhất lấy từ `ticket_logs.At`); câu hậu điều kiện Q1 ở `04-quy-tac.md` sửa theo trong PR `tv1/m4-quy-tac-dfd` |
| 29/11 | TV1 | **M8** trên nhánh `tv1/m8-giao-dien-kiem-thu` (từ `v2`), chỉ thay 7 dòng chờ, không sửa phần TV2: `09-giao-dien.md` mục 2 (frm000, frm001, phần TV1 trên khung web của TV2), mục 3 (frm101–frm106 theo mẫu một trang; Master-Detail frm101, frm104, frm105; frm103 đủ 7 bộ lọc + "Xóa lọc", phân công từng phiếu bằng modal; frm104 modal mở lại có lý do và "Giao cho"; frm106 R1, R2 ba bảng + biểu đồ + xuất Excel; mỗi trang ghi chỗ khác bản mẫu), mục 5 (đối chiếu slide 18, 20, 24, 25 của HuongdanXDHTTTQL, bảng tên trang v1 → 26/11 → 27/11); 12 ảnh chụp bản mẫu web vào `docs/analysis/giao-dien/`. `10-kiem-thu.md` mục 1 (chiến lược chung), mục 2 (TC1-01…TC1-14, bảng giá trị biên, ca dùng Fake, đối chiếu test v1), mục 4 (bảng tính tay R2: 10 phiếu, 9 trong khoảng, 4 trễ; 8 cách cài sai bảng bắt được), dòng TV1 mục 6 |
| 29/11 | TV1 | Sửa M8 cho khớp M6 (PR #15): `TicketService.Create(actor, input)` → `CreateTicket(actor, request)` (record `NewTicketRequest`) ở `09` frm102 và `10` TC1-07; `SurveyService.Complete(actor, id, answers, comment)`; các câu "chốt ở M6" trỏ về `07-thiet-ke-lop.md` mục 3 |
| 29/11 | TV1 | `09-giao-dien.md` theo hợp đồng M6 đã sửa ở PR #15 (`ee17478`): lọc theo khách ở `frm103` dùng `ICustomerDirectory.FindIds` thay cho `Search` (không bỏ sót phiếu khi khớp hơn 20 khách); cột "Phòng" lấy theo lô qua `IStayLookup.GetRoomNumbers`; xuất Excel `frm106` theo `IReportExporter.Export(tables, Stream)` (R2 ba trang tính); câu lỗi khoảng ngày ở `frm103`, `frm106` theo câu chuẩn mới của `04` (PR #12): "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu." |
| 29/11 | TV1 | **M6** trên nhánh `tv1/m6-lop-hop-dong` (từ `v2`): sơ đồ `class.puml` (ghép `class-common.iuml`, `class-tv1.iuml` hai khối `!startsub` CLASSES/RELATIONS quanh `class-tv2.iuml`; đủ 6 loại quan hệ), `package.puml` (4 project, module TV1/TV2/chung, không vòng), xuất PNG (`class.png` cần `PLANTUML_LIMIT_SIZE=16384`). `07-thiet-ke-lop.md`: mục 1, 2 (13 hàm quyền của `Employee` cho `Receptionist`; `DataAccessException` ở `Domain/Common`), 3 (chỗ code v1 khác thiết kế), 5 (quy tắc phụ thuộc, `Program.cs`, bảng quy ước đặt tên đối chiếu HuongdanXDHTTTQL), 6.1 (chữ ký C# 5 interface; trả lời (a)–(d) của TV2: đồng ý cả bốn, record sự kiện bỏ `EmployeeId`), 6.3 (biên bản nháp, chờ TV2), 7.1, 7.3 phía phát, 8.1. Chỉ thay dòng chờ của TV1, không sửa phần TV2 |
| 29/11 | TV1 | M6 đối chiếu lại với PR #12, #13, #14 mới đẩy: `RoomId` chuyển lên `SupportTicket` (`int?`, câu hỏi M5 để lại ở `06-erd.md` mục 2.10); chốt `TicketService.CreateTicket(actor, NewTicketRequest)` (M8 đang ghi `Create`); tên hàm service ở `07` mục 3.2 theo M8 (`GetHomeStats`, `GetTodoList`, `FindCustomers`, `GetAgentPerformance`, `GetTicketSla`, `Login`, `ChangePassword`); bỏ ghi chú lệch `UpdatedAt` (M4 đã sửa); câu lỗi loại phiếu lạ theo `04` mục 2.4; xuất lại `class.png` |
| 29/11 | TV1 | Sửa PR #15 theo review TV2 (29/11), `07` mục 6.3 và chỗ liên quan: `ICustomerDirectory` thêm `FindIds` (lọc frm103 không giới hạn 20), `Search` khớp tên/SĐT/email; `IStayLookup` thêm `GetRoomNumbers` (cột "Phòng" frm103, hết N+1); dòng `IReportExporter` theo bản `Stream` + nhiều bảng + `Subtitle`; thêm dòng `IEmployeeDirectory` (TV2 khai báo, TV1 cài `EmployeeDirectory`) vào biên bản, `CLAUDE.md`, PLAN 4.5, 6.2, `class-tv1.iuml`, `package.puml`; "không tìm thấy" do service ném (mục 2.4, `CLAUDE.md`); thứ tự bỏ `IRepository` (mục 2.4); `cref` viết tên đầy đủ (mục 5.1); câu lỗi `ISurveyScheduler` dùng "Đặt phòng 15"; cột TV2 ghi theo review. Xuất lại `class.png`, `package.png` |
| 29/11 | TV1 | Sửa PR #15 theo review approve của TV2 (29/11): biên bản `07` mục 6.3 đổi trạng thái thành đã chốt 29/11, hai ô "chờ" của `ICustomerDirectory`, `IStayLookup` thành "đồng ý"; mục 2.4 và 5.1 ý 3 ghi đã chốt chuyển `Employee`, `EmployeeRole` sang `Domain/Staff` ở P2 (TV2 sửa `using` trong `Receptionist`) |
| 29/11 | TV1 | **M7** trên nhánh `tv1/m7-hanh-vi` (từ `v2`): `diagrams/seq-l2-close-ticket.puml` (L2 theo M6: `EnsureCanClose` ngoài giao dịch, khung `break` cho E2; nạp phiếu → `Attach` → `SupportTicket.Close` → `ResolvedState.Close` → `RecordClosure`, `MoveTo` → 2 observer TV2 → lưu phiếu, `ticket_logs` → commit; khung `alt` rollback E10), `diagrams/state-ticket.puml` (4 trạng thái kèm lớp State, guard Q1/Q2, phân công là chuyển trong, Đã đóng là trạng thái cuối), xuất 2 ảnh PNG; `08-hanh-vi.md` mục 1 (các bước, vì sao rollback cả việc đóng phiếu, Call Stack và breakpoint), mục 2 (bảng chuyển trạng thái, ca test TC1-01…05, TC1-11, TC1-12). Không sửa phần TV2 |
| 29/11 | TV1 | Sửa PR #16 theo review TV2 (29/11): sơ đồ L2 vẽ `GoodwillPointsObserver` đọc khách kèm tổng sổ điểm trước, rồi ghi dòng Thiện chí, `Customer.EarnPoints`, cập nhật `customers.Tier` (bảng không có cột điểm); ghi chú `IsClosing` gắn cả `InteractionLogger`; bước 8 bảng 1.1 theo thứ tự này; mục 1.3 thử rollback chỉ bằng TC1-12 (ngoại lệ ném từ Immediate Window không gây rollback); tiêu đề mục 1, 2 dùng "phiếu yêu cầu"; xuất lại `seq-l2-close-ticket.png` |
| 29/11 | TV2 | Theo yêu cầu ở PR #11: chia `bfd-tv2.iuml` thành ba khối `DANHMUC`, `NGHIEPVU`, `BAOCAO` (giữ nguyên chức năng cấp 3–4), sửa `02-bfd.md` mục 2.2, 2.4; xuất thử với `bfd.puml`, `bfd-tv1.iuml` của PR #11 bằng PlantUML 1.2026.10 được ảnh 10 nhánh |
| 29/11 | TV2 | Gộp `v2` vào `tv2/m9-slides` (giải xung đột ở file này, `04-quy-tac.md`, `06-erd.md`; sau khi gộp build 0 warning, 106 test xanh). Cập nhật slide L2 theo cây BFD mới và số đo 29/11 (`git blame`, commit, PR, test); bỏ Use Case khỏi slide phần TV2 và slide tự đánh giá vì yêu cầu bài trình bày không có mục này (tài liệu `03-use-case.md` giữ nguyên) |
| 29/11 | TV2 | Theo ghi chú của thầy và giới hạn 15 phút: thêm F5.2.5, F5.2.6, F6.1.3 vào cây chức năng và tài liệu; thêm đối tượng khảo sát, bảng chấm 5 hệ thống (AI đề xuất theo tài liệu công bố) vào `01` mục 3.2; sắp xếp lại slide phần TV2, chuyển Q7–Q13, tuần tự L3 và hai slide tự đánh giá phụ xuống phụ lục; thêm ảnh trang web chụp từ nhánh `tv2/frm201` (dữ liệu mẫu) |
| 29/11 | TV2 | Review PR #11–#15. Sửa theo review: DFD F7 (tác nhân "Admin", 3.0 và 6.0 đọc sổ điểm, xuất `dfd-level1-f7.png`), `class-tv2.iuml`, `07` mục 4.2 và 6.2, `09` mục 1, 4.3, 4.9, câu khóa ghép ở `06`; bỏ qua file `.xlsx` tự đánh giá L2 trong `.gitignore` |
| 29/11 | TV2 | Sửa theo góp ý M7 của TV1 (PR #16): `seq-l3-checkout.puml` bỏ `GetRequired`, ghi rõ đọc sổ điểm trước khi ghi dòng mới; `08-hanh-vi.md` dùng `EnsureCanManageStays`, đổi cách thử rollback (tên trang và handler đã đổi theo web từ 28/11) |
| 29/11 | TV1 | M9: điền slide phần chung + TV1 trên khung của TV2 (`v2/s0`–`s4-*-tv1.tex`, thêm `v2/a-phuluc-tv1.tex` và một dòng `\input` sau `\appendix`), 17 ảnh `img/v2/tv1-*.png` lấy từ nhánh M3–M8 (ERD, sơ đồ lớp, sơ đồ trạng thái cắt phần cần dùng); `11-tu-danh-gia-l2.md` mục 1 (số đo `git blame` trên `origin/v2` `c434f86`, đo 29/11: TV1 63,8%, TV2 36,2%) và mục 2. Biên dịch thử bằng xelatex trên máy TV1: 51 trang, không lỗi. Biên bản 6.3 ghi đúng trạng thái: TV2 yêu cầu sửa 4 điểm ở PR #15, chưa chốt |
| 29/11 | TV1 | Sửa PR #17 theo review TV2 (29/11): bỏ Use Case khỏi slide (chân tr.3, cột UC ở tr.10, slide phụ lục UC; xóa ảnh `tv1-use-case.png`, tài liệu `03` giữ nguyên); slide L2 dùng sơ đồ rút gọn `seq-l2-close-ticket-slide.puml`, bản đầy đủ ở phụ lục; ảnh ERD tr.11 không còn đè khối 3NF; slide giao diện F1–F4 chuyển xuống phụ lục; biên bản 6.3 ghi TV2 đồng ý 7/10 dòng; `11` mục 1, 2: số trang theo bộ 50 trang, commit đo lại (TV1 56, TV2 68), trạng thái PR |
| 29/11 | TV1 | Sửa PR #17 theo review lần hai của TV2 (29/11): biên bản 6.3 trên slide ghi đã chốt (tr.15, phụ lục hợp đồng) vì #15 đã merge; tr.3 ghi 7 interface (thêm `IEmployeeDirectory`); thêm phụ lục máy trạng thái phiếu cỡ lớn (ảnh `state-ticket.png` của #16), bộ slide 51 trang; ô "Thử rollback" theo `08` mục 1.3 (chạy TC1-12 trong debugger); `11` mục 1, 2 cập nhật trạng thái PR (#11–#16 đã merge), số commit đo lại (TV1 58, TV2 71) và số trang |
| 29/11 | TV1 | File task P2 `docs/tasks/v2-p2-infrastructure.md` trên nhánh `tv1/p2-task` (từ `v2`): điểm xuất phát của code (WinForms không build trên Linux nên xóa trước commit đổi tên), quy ước nhánh/PR và file dùng chung, luật giữ `git blame`, bảng việc P2-M1…P2-M7 (thứ tự đổi: rules lên ngay sau đổi tên, `Employee` tách khỏi SQLite, trang lỗi chung vào P2-M3, `Resource/` sang P2-M7), khung việc P2 của TV2 để TV2 xác nhận, điểm hai người phải khớp, chi tiết từng module TV1, lệnh đo `git blame` 4/12, câu hỏi gửi thầy về `.cshtml`, 15 câu hỏi cần duyệt. Chỉ tài liệu, chưa viết code |
| 29/11 | TV1 | Duyệt câu hỏi 7.1 và 7.13 của file task P2: được sửa test có sẵn của TV1 (dòng `using` khi đổi namespace; `Close_ByAgent_ThrowsBusinessRule` → `Close_ByAgent_ThrowsAuthorization`); thêm 2 test integration cho `UnitOfWork` ngoài 14 ca TC1, viết sau khi có hạ tầng integration của TV2 |
| 29/11 | TV1 | Trả lời câu 7.6 (đồng ý: PR P2-M3…M6 lên trong 2/12; sửa 3 dòng PLAN 6.7 sang 2/12) và 7.10 (bỏ `appsettings.example.json`; sửa `CLAUDE.md`, PLAN 5.6, 6.4) của file task P2; thêm 2 dòng mục 8, chờ TV2 duyệt ở PR #18 |
| 29/11 | TV1 | **P2-M1** trên nhánh `tv1/p2-m1-doi-ten` (từ `v2`), 3 commit: (1) xóa project `HotelCRM.WinForms` (cả `ErrorHandler`, `UiNotificationObserver`, `Data/*.json`), `JsonRepository`, `IMapper`, `Mappers/`, `Records/`, `AppConfig`, 3 strategy phân công, `UserSession`; `AuthService` bỏ `UserSession` và `Logout`; (2) `git mv` `HotelCRM.Business` → `HotelCRM.BLL`, `HotelCRM.Data` → `HotelCRM.DAL`, chỉ sửa `.sln`/`.csproj` (`InternalsVisibleTo HotelCRM.DAL`); (3) đổi `namespace`/`using` file TV1 và dòng `using` trong test TV1 (câu hỏi 7.1), `tools/HashPassword.cs`, khung `Database/schema.sql`, `seed.sql` (hai khối `[TV1]`, `[TV2]`, ghi quy ước `06-erd.md` mục 3.1). File TV2 (`Segments/`, `Observers/`, `CustomerDirectory`, `StayLookup`) giữ `namespace HotelCRM.Business.*` để TV2 tự đổi. Mỗi commit build 0 warning, 106 test xanh |
| 30/11 | TV1 | M9 (PR #17): điền điểm TV1 ở slide tự đánh giá L2 (tr.23, cột "TV1 /10": 6, 6, 7, 7, 6) và `11-tu-danh-gia-l2.md` mục 4.1 (điểm, việc còn thiếu theo 5 khía cạnh); mục 4.2 để TV2 điền |
| 30/11 | TV2 | **P2-T2a** toast trên nhánh `tv2/toast` (từ `v2`), 1 commit: `Ui/ToastKeys` (`ToastKeys.Success` = `"ToastSuccess"`, `ToastKeys.Error` = `"ToastError"`, theo câu 7.5 file task P2); `_Layout` đọc hai khóa `TempData` và hiện toast góc trên phải (thành công tự ẩn sau 5 giây; lỗi có tiêu đề "Không thực hiện được", nút đóng, không tự ẩn); `site.js` bật toast khi tải trang; `site.css` kiểu `.hc-toast`, `.hc-toast-bad`. Tách từ nhánh `tv2/frm201` (cùng nội dung, commit `61d07af`) để TV1 dùng `ToastKeys.Error` trong `ErrorHandler.Run` mà không chờ PR giao diện. Build 0 warning; chạy thử bằng trang tạm (không commit) ghi `TempData` rồi chuyển hướng về `/`: toast thành công và toast lỗi đều hiện, tải lại trang thì không còn |
| 30/11 | TV1 | Sửa PR #18 theo review TV2 (29/11), file task P2: lệnh đo `git blame` (mục 4.1) thêm `--first-parent`; `ErrorHandler` (mục 3.3) còn một hàm `Run(page, handler, onRefused)`, `OnPost…` nạp lại dữ liệu rồi `Page()`, `OnGet…` chuyển hướng về trang cha; dùng `ToastKeys.Error` của TV2 thay `ErrorKey`; P2-M5 mở kết nối khởi tạo với `Pooling=False`, ghi rõ `Create`/`CreateIfMissing` khi file đã có; P2-M6 lọc menu trước `foreach`, `_Layout` chạy được khi chưa có `actor`; ghi câu trả lời 7.2–7.6 của TV2 |
| 30/11 | TV1 | File task P2: ghi câu trả lời 7.7–7.15 của TV2 (review PR #18, 29/11) vào mục 7 và chỗ liên quan (2.3 xác nhận việc TV2, P2-T2g thêm khai báo `ISurveyScheduler`, `ICustomerCareStats`; 2.4 tách dòng interface; 3.5 mẫu ghi 5/12; 3.7 máy sạch; mục 6); TV1 đồng ý bỏ lệnh tạo lại CSDL mẫu (7.15), sửa PLAN 5.2, `01-khao-sat.md` mục 6; thêm 2 dòng mục 8 |

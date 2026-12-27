# 08. Sơ đồ hành vi

Module M7 của P1 (`docs/tasks/v2-p1-analysis.md` mục 3.6). Định mức N2: ≥ 4 sơ đồ, ≥ 2 mỗi người, ≥ 1 xuyên phân hệ; nhóm có 4 sơ đồ, 2 sơ đồ xuyên phân hệ (L2, L3). Tên lớp/hàm khớp `07-thiet-ke-lop.md`.

## 1. Tuần tự L2 — Đóng phiếu yêu cầu (xuyên phân hệ) [TV1]
Sơ đồ: `diagrams/seq-l2-close-ticket.puml` (ảnh `diagrams/seq-l2-close-ticket.png`). Đặc tả: UC04 luồng C, E2, E5, E7, E9, E10 (`03-use-case.md` mục 5.1). Quy tắc: Q1, Q6, Q12. Tên lớp/hàm: `07-thiet-ke-lop.md` mục 3.1, 3.2, 6.1.4, 6.1.5, 7.1, 7.3.

![L2 – Đóng phiếu yêu cầu](diagrams/seq-l2-close-ticket.png)

### 1.1 Các bước

| # | Đối tượng | Việc | Quy tắc / ghi chú |
|---|---|---|---|
| 1 | `frm104_nv_ticket_process` → `ErrorHandler.Run` | Quản lý bấm "Đóng phiếu" → "Thực hiện"; handler `OnPostClose` bọc trong `ErrorHandler.Run`, gọi `TicketService.Close(actor, ticketId)` | `actor` là nhân viên nạp từ cookie cho request này; trang không có quy tắc, không `try/catch` |
| 2 | `actor.EnsureCanClose()` | gọi `CanClose()` đa hình: `Manager`, `Administrator` trả `true`; `Agent`, `Receptionist` trả `false` → `AuthorizationException` "Bạn không có quyền đóng phiếu yêu cầu." | Q6, E2; khung `break` trên sơ đồ. Kiểm **trước** khi mở giao dịch: bị chặn thì không đụng CSDL (TC1-14 c) |
| 3 | `IUnitOfWork.Execute(work)` | mở một connection + một giao dịch (`BEGIN`) | mọi bước 4–9 nằm trong giao dịch này |
| 4 | `ITicketRepository` | nạp lại phiếu từ CSDL; dựng đúng lớp con qua `TicketFactory.Restore` | không có → `BusinessRuleException` "Không tìm thấy phiếu yêu cầu 99." (E9). Nạp lại trong giao dịch nên hai Quản lý cùng bấm thì người sau thấy Đã đóng (UC04 luồng X) |
| 5 | `ticket.Attach(observer)` | gắn từng `ITicketObserver` mà `Program.cs` đã tạo cho request (`GoodwillPointsObserver`, `InteractionLogger`) | `TicketService` không biết tên lớp của TV2 |
| 6 | `SupportTicket.Close(now)` → `ResolvedState.Close(ticket, now)` | `now` lấy từ `IClock`. Phiếu chuyển việc cho trạng thái hiện tại; `ResolvedState` gọi `RecordClosure(now)` (ghi `ClosedAt`) rồi `MoveTo(ClosedState, now)` | Q1. Trạng thái khác Đã giải quyết dùng bản mặc định của `TicketState` → `BusinessRuleException` (E5, E7) |
| 7 | `SupportTicket.MoveTo` → `ITicketObserver.OnStateChanged(change)` | đổi `State`, tạo `TicketStateChange(Id, CustomerId, Title, "Resolved", "Closed", now, GoodwillPoints)`, gọi từng observer theo thứ tự đăng ký | **xuyên phân hệ** (L2). `change.IsClosing = true` |
| 8 | `GoodwillPointsObserver`, `InteractionLogger` (**TV2**) | `GoodwillPointsObserver`: đọc khách kèm tổng sổ điểm (điểm đã tích) **trước** khi ghi; ghi `point_transactions` (Thiện chí, +`GoodwillPoints`: khiếu nại 50, loại khác 10, gắn `TicketId`); `Customer.EarnPoints` cộng điểm, xét hạng; cập nhật `customers.Tier` (bảng `customers` không có cột điểm, `06-erd.md` mục 3). `InteractionLogger`: ghi `interactions` (kênh `System`, gắn `TicketId`). Cả hai chỉ ghi khi `change.IsClosing` | Q12, Q9. Đọc trước khi ghi để dòng mới không bị cộng hai lần khi xét hạng. Sơ đồ vẽ tới mức bảng được đọc, ghi; chi tiết bên trong là phần TV2 |
| 9 | `TicketService.Save` → `ITicketRepository.Update`, `ITicketRepository.AddLog` | lưu phiếu (`State = Closed`, `ClosedAt`); thêm một `TicketLog` (`Action = Close`, `Resolved → Closed`, `EmployeeId = actor.Id`, `At = now`) | Q1 (mỗi thao tác đúng một dòng nhật ký) |
| 10 | `IUnitOfWork` | **COMMIT** nếu mọi bước thành công; **ROLLBACK** và ném lại đúng ngoại lệ đó nếu một bước lỗi | khung `alt` trên sơ đồ (E10) |
| 11 | `ErrorHandler` → trang | thành công: toast "Đã đóng phiếu yêu cầu 12; khách được cộng 50 điểm thiện chí."; lỗi: toast lỗi tiếng Việt; lỗi không lường trước ra trang `/Error` và ghi `logs/error.log` | `09-giao-dien.md` mục 2 |

Observer chạy **trước** khi phiếu và nhật ký được lưu (bước 7–8 trước bước 9). Thứ tự này không đổi kết quả, vì cả ba nằm trong một giao dịch. Hệ quả cần nhớ: trong lúc observer chạy, bảng `tickets` vẫn ghi Đã giải quyết, nên `TicketStateChange` mang sẵn mọi dữ liệu observer cần (observer không đọc lại `tickets`; `07-thiet-ke-lop.md` mục 7.3, nhược điểm 3).

### 1.2 Vì sao rollback cả việc đóng phiếu
Giả sử bước 8 (phân hệ TV2) lỗi mà phần đóng phiếu vẫn được commit:
- Phiếu đã Đã đóng, mà Đã đóng là trạng thái cuối (Q1): không thao tác nào đưa phiếu về được để chạy lại observer.
- Khách mất điểm thiện chí vĩnh viễn, hồ sơ khách thiếu tương tác, và không ai biết, vì trang đã báo "Đã đóng".
- Ngược lại, nếu điểm được commit còn việc đóng phiếu thì không, Quản lý bấm lại sẽ cộng điểm lần hai. Q12 ("mỗi phiếu cho điểm thiện chí tối đa một lần") dựa đúng vào việc đóng phiếu và cộng điểm đi cùng nhau.

Rollback đưa mọi thứ về như trước khi bấm: phiếu vẫn Đã giải quyết, không có dòng nhật ký "Đóng", không có điểm, không có tương tác. Quản lý chỉ việc bấm lại. Kiểm bằng integration test TC1-12 (`ThrowingTicketObserver` ném sau `GoodwillPointsObserver`: dòng điểm đã ghi trong giao dịch cũng mất).

Hai điểm thiết kế đi kèm:
- **Kiểm quyền ngoài giao dịch** (bước 2): bị chặn thì chưa mở giao dịch, không giữ khóa ghi của SQLite, không có gì để rollback (`07-thiet-ke-lop.md` mục 2.3).
- **Lời gọi lồng nhau tham gia giao dịch ngoài** (`IUnitOfWork`, mục 6.1.5): nếu observer của TV2 tự gọi `Execute`, lời gọi đó không commit riêng; chỉ lần gọi ngoài cùng của `TicketService.Close` mới commit hoặc rollback.

Đánh đổi (đã nêu ở `07-thiet-ke-lop.md` mục 7.3): observer chỉ ghi log mà lỗi cũng chặn việc đóng phiếu; observer chậm giữ khóa ghi lâu hơn, request khác phải chờ `busy_timeout`.

### 1.3 Đặt breakpoint theo sơ đồ (chuẩn bị vấn đáp)
Đặt breakpoint ở dòng đầu của `GoodwillPointsObserver.OnStateChanged` (lớp của TV2), chạy `dotnet run --project src/HotelCRM.GUI` ở chế độ Debug, đăng nhập Quản lý, mở một phiếu Đã giải quyết trên `frm104_nv_ticket_process?id=…`, bấm "Đóng phiếu" → "Thực hiện". Cửa sổ Call Stack (khung đang dừng ở trên cùng, người gọi ở dưới):

```
GoodwillPointsObserver.OnStateChanged(change)       ← dừng ở đây, đã sang phân hệ TV2
SupportTicket.MoveTo(next, now)                     SupportTicket.cs:307   (vòng phát sự kiện)
ResolvedState.Close(ticket, now)                    ResolvedState.cs:29
SupportTicket.Close(now)                            SupportTicket.cs:264
TicketService.<>c__DisplayClass…<Close>b__0()       TicketService.cs:427   (lambda truyền vào Execute)
UnitOfWork.<>c__DisplayClass…<Execute>b__0()        UnitOfWork.cs:35       (Execute(Action) bọc lại thành Func)
UnitOfWork.Execute<T>(work)                         UnitOfWork.cs:54       (mở giao dịch, chờ commit)
UnitOfWork.Execute(work)                            UnitOfWork.cs:33
TicketService.Close(actor, ticketId)                TicketService.cs:421
frm104_nv_ticket_processModel.OnPostClose lambda    (lambda truyền vào ErrorHandler.Run)
ErrorHandler.Run(page, handler, onRefused)
frm104_nv_ticket_processModel.OnPostClose(id)
[External Code]                                     (ASP.NET Core; ẩn khi bật Just My Code)
```

Chín khung trên cùng (tới `TicketService.Close`) chép từ `Environment.StackTrace` lấy trong một observer thử gắn vào `TicketService` trên CSDL seed (P4-M1, 09/12), số dòng dò lại ngày 27/12 trên `v2` = `fea24d0`; ba khung của trang theo code `frm104_nv_ticket_process.cshtml.cs`. Visual Studio/Rider hiện lambda là `TicketService.Close.AnonymousMethod__0` thay cho tên `<>c__DisplayClass…` của trình biên dịch. `UnitOfWork.Execute` có ba khung vì bản `Execute(Action)` gọi bản `Execute<T>(Func<T>)`: chỉ bản `Execute<T>` mở, commit, rollback giao dịch.

Đọc Call Stack theo sơ đồ, từ dưới lên: trang → `ErrorHandler` → `TicketService` → giao dịch → Context của State (`SupportTicket.Close`) → ConcreteState (`ResolvedState.Close`) → Subject phát sự kiện (`MoveTo`) → Observer. `TicketService` không gọi tên `GoodwillPointsObserver` ở đâu cả: chỉ Call Stack (hoặc `Program.cs`) cho thấy ai nhận sự kiện.

**Bảng breakpoint L2** (số dòng theo `v2` = `fea24d0`; đổi code thì dò lại bằng tên hàm):

| # | Đặt breakpoint ở | Bước 1.1 | Thấy gì khi dừng |
|---|---|---|---|
| 1 | `frm104_nv_ticket_process.cshtml.cs:133` `_tickets.Close(actor, id)` trong `OnPostClose` | 1 | `actor` là `Manager` (Trần Thị Mai, Id 2) nạp từ cookie; `id` = 30 |
| 2 | `Employee.cs:173` `EnsureCanClose` | 2 | `Manager.CanClose()` (`Manager.cs:86`) trả `true`; đăng nhập `an` (Agent) thì ném `AuthorizationException`, Call Stack không có `UnitOfWork.Execute` |
| 3 | `UnitOfWork.cs:41` `Execute<T>` | 3 | `_transaction` đang `null` → mở giao dịch mới (`BEGIN IMMEDIATE`); lời gọi lồng nhau thì đi nhánh `return work()` |
| 4 | `TicketService.cs:470` `Load` và `:476` `ticket.Attach(observer)` | 4, 5 | `_observers` có 2 phần tử theo thứ tự `Program.cs`: `GoodwillPointsObserver`, `InteractionLogger` |
| 5 | `ResolvedState.cs:28` `RecordClosure(now)` | 6 | `ticket.State` là `ResolvedState`; phiếu ở trạng thái khác không tới đây (`TicketState.Close` mặc định ném lỗi) |
| 6 | `SupportTicket.cs:307` `observer.OnStateChanged(change)` | 7 | `change`: `FromState = "Resolved"`, `ToState = "Closed"`, `GoodwillPoints = 50`; `State` đã là `ClosedState` |
| 7 | `GoodwillPointsObserver.cs:43` `_points.Add(...)`, `InteractionLogger.cs:34` `_interactions.Add(...)` (lớp TV2, chỉ đặt breakpoint, không sửa) | 8 | ghi `point_transactions` +50 (Goodwill, `TicketId = 30`), `interactions` kênh `System`; kết nối khác (`sqlite3`) chưa thấy hai dòng này vì chưa commit |
| 8 | `TicketService.cs:530` `_tickets.Update`, `:531` `_tickets.AddLog` | 9 | dòng nhật ký `Close`, `Resolved → Closed`, `EmployeeId = 2` |
| 9 | `UnitOfWork.cs:55` `Commit(transaction)` / `:62` `transaction.Rollback()` | 10 | đường thành công dừng ở `:55`; chạy TC1-12 trong debugger thì dừng ở `:62` sau khi `ThrowingTicketObserver` ném |

Xem thêm khi đang dừng:
- Locals: `change.FromState = "Resolved"`, `change.ToState = "Closed"`, `change.IsClosing = true`, `change.GoodwillPoints = 50` với phiếu khiếu nại.
- Mở file CSDL bằng một kết nối khác (ví dụ `sqlite3`): `tickets.State` của phiếu vẫn là `Resolved`, vì bước 9 chưa chạy và giao dịch chưa commit.

**Thử rollback:**
- Cách làm: chạy TC1-12 trong debugger (`dotnet test --filter TC=TC1-12`): test đăng ký thêm `ThrowingTicketObserver` sau `GoodwillPointsObserver`, nên ngoại lệ xảy ra khi dòng điểm thiện chí đã ghi trong giao dịch. Không ném ngoại lệ từ Immediate Window: ngoại lệ ném ở đó không lan vào luồng đang chạy nên không gây rollback.
- Kỳ vọng sau khi tiếp tục: toast lỗi; phiếu vẫn Đã giải quyết, `ClosedAt` trống; số dòng `ticket_logs`, `point_transactions`, `interactions` không đổi.
- Breakpoint nên đặt thêm: `Employee.EnsureCanClose` (đăng nhập CSKH để thấy nhánh `break`, Call Stack không có `UnitOfWork.Execute`), `ResolvedState.Close`, `UnitOfWork.Execute` (dòng commit và dòng rollback).

## 2. Máy trạng thái phiếu yêu cầu [TV1]
Sơ đồ: `diagrams/state-ticket.puml` (ảnh `diagrams/state-ticket.png`). Quy tắc: Q1, Q2 (`04-quy-tac.md`). Cài bằng mẫu State (`07-thiet-ke-lop.md` mục 7.1): mỗi trạng thái là một lớp con của `TicketState`.

![Máy trạng thái phiếu yêu cầu](diagrams/state-ticket.png)

### 2.1 Bảng chuyển trạng thái

| Trạng thái \ Thao tác | `Start(now)` | `Resolve(note, now)` | `Close(now)` | `Reopen(now, reopenDays, agent, activeCount, maxActive)` | `AssignTo(agent, activeCount, maxActive)` |
|---|---|---|---|---|---|
| **Mới** (`OpenState`, `Open`) | → Đang xử lý, nếu đã có người được giao | từ chối | từ chối | từ chối | giữ Mới, nếu người nhận dưới `MaxActiveTickets` |
| **Đang xử lý** (`InProgressState`, `InProgress`) | từ chối | → Đã giải quyết, nếu ghi chú không rỗng sau khi cắt khoảng trắng; lưu `ResolvedAt`, `ResolutionNote` | từ chối | từ chối | giữ Đang xử lý, nếu người nhận dưới `MaxActiveTickets` |
| **Đã giải quyết** (`ResolvedState`, `Resolved`) | từ chối | từ chối | → Đã đóng; lưu `ClosedAt`; luồng L2 | → Đang xử lý, nếu `now ≤ ResolvedAt + ReopenDays` **và** người sẽ được giao dưới `MaxActiveTickets`; giữ `ResolvedAt`, `ResolutionNote` cũ | từ chối |
| **Đã đóng** (`ClosedState`, `Closed`) | từ chối | từ chối | từ chối | từ chối | từ chối |

- **"Từ chối"** ở 4 cột đầu = bản mặc định của lớp cha `TicketState`: `BusinessRuleException` "Phiếu yêu cầu {mã} đang ở trạng thái {DisplayName}, không thể {thao tác}.", trạng thái giữ nguyên. Mỗi lớp con chỉ override ô hợp lệ của dòng mình; `ClosedState` không override gì, nên Đã đóng là trạng thái cuối mà không cần viết dòng code nào.
- **Cột `AssignTo`** không phải thao tác của `TicketState`: phân công không đổi trạng thái (chuyển trong, trên sơ đồ ghi trong ô trạng thái). `SupportTicket.AssignTo` tự kiểm phiếu còn Mới hoặc Đang xử lý và từ chối với cùng mẫu câu ("… không thể phân công."), rồi gọi `agent.EnsureCanTake(activeCount, maxActive)` (Q2).
- **Guard sai** (ô hợp lệ nhưng điều kiện không đạt), trạng thái giữ nguyên:
  - `Start` chưa có người được giao: `BusinessRuleException` "Phiếu yêu cầu 12 chưa được phân công, không thể bắt đầu xử lý."
  - `Resolve` ghi chú trống: `ValidationException` "Cần nhập ghi chú cách giải quyết."
  - `Reopen` quá hạn: `BusinessRuleException` "Phiếu yêu cầu 12 chỉ mở lại được trong 7 ngày sau khi giải quyết (đến 17/11/2026 10:00)."
  - `Reopen`, `AssignTo` cho người đã giữ 5 phiếu đang mở: `BusinessRuleException` "Nhân viên Trần Văn Bình đang giữ 5 phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa 5 phiếu."
- **Mỗi lần chuyển thành công:** `SupportTicket.MoveTo` phát `TicketStateChange` tới các `ITicketObserver` (mọi lần chuyển, không chỉ Đóng; observer của TV2 chỉ ghi khi `IsClosing`), và `TicketService` ghi một dòng `ticket_logs` trong cùng giao dịch (`06-erd.md` mục 2.5).
- **Tải Q2:** `IsActive` = `true` ở Mới và Đang xử lý, `false` ở Đã giải quyết và Đã đóng. Mở lại đưa phiếu về Đang xử lý, nên được tính lại vào tải; vì vậy `Reopen` có guard `MaxActiveTickets`.

### 2.2 Ca test theo từng ô của bảng (mã theo `10-kiem-thu.md`)

| Mã | Loại | Ô / guard của bảng 2.1 được kiểm | Kỳ vọng chính |
|---|---|---|---|
| TC1-01 | Unit | (a) Mới → Đang xử lý → Đã giải quyết → Đã đóng; (b) guard của `Start` (chưa giao); (c) ô "từ chối" Mới × `Resolve` | (a) đủ 3 lần chuyển, `ResolvedAt`, `ResolutionNote`, `ClosedAt` đúng; (b), (c) `BusinessRuleException`, vẫn Mới |
| TC1-02 | Unit | guard của `Resolve`: ghi chú `null` / `""` / `"   "` / `"x"` | ba ca đầu `ValidationException`, vẫn Đang xử lý; `"x"` → Đã giải quyết |
| TC1-03 | Unit | cả dòng Đã đóng: `Start`, `Resolve`, `Close`, `Reopen`, `AssignTo` | 5 lần `BusinessRuleException` "… đang ở trạng thái Đã đóng, không thể {thao tác}."; dữ liệu không đổi |
| TC1-04 | Unit | guard thời gian của `Reopen`: 09:59 / 10:00 / 10:01 so với mốc 17/11/2026 10:00 | hai mốc đầu → Đang xử lý (giữ `ResolvedAt`, `ResolutionNote`); 10:01 → `BusinessRuleException`, vẫn Đã giải quyết |
| TC1-05 | Unit | guard tải của `AssignTo` và `Reopen`: 4 / 5 phiếu đang mở | 4 → được; 5 → `BusinessRuleException`, trạng thái và người được giao không đổi |
| TC1-11 | Integration | ô Đã giải quyết × `Close` chạy hết luồng L2 trên CSDL tạm | `tickets` Đã đóng; đúng 1 dòng `ticket_logs` Đóng; 1 dòng điểm Thiện chí +50; 1 tương tác kênh Hệ thống |
| TC1-12 | Integration | cùng ô, observer thứ hai ném ngoại lệ | rollback: phiếu vẫn Đã giải quyết, số dòng 3 bảng bằng trước khi gọi |

### 2.3 Đặt breakpoint theo sơ đồ (chuẩn bị vấn đáp)
Mỗi mũi tên của sơ đồ là một override trong một lớp `*State`; mỗi ô "từ chối" là bản mặc định của `TicketState`. Breakpoint đặt theo câu hỏi:
- "Vì sao phiếu đã đóng không mở lại được?" → breakpoint ở dòng `throw` trong bản mặc định `TicketState.Reopen`, chạy TC1-03 trong debugger (`dotnet test --filter TC=TC1-03`). Call Stack:

  ```
  TicketState.Reopen              ← dừng ở đây; this là ClosedState (không override Reopen)
  SupportTicket.Reopen
  TicketStateTests.<tên test của TC1-03>
  ```
  Locals: `this` có kiểu `ClosedState`. Đây là câu trả lời: không có `if (State == Closed)` nào, ô bị từ chối vì `ClosedState` không override.
- "Guard mở lại nằm ở đâu?" → breakpoint ở dòng đầu `ResolvedState.Reopen`, chạy TC1-04; bước qua (F10) phép so `now ≤ ResolvedAt + ReopenDays` với ca 10:01 thì thấy `BusinessRuleException` được ném trước khi `MoveTo` chạy, nên trạng thái giữ nguyên.
- Trên web: đặt breakpoint ở `ResolvedState.Close`, đóng một phiếu trên `frm104_nv_ticket_process`; Call Stack là phần dưới của Call Stack ở mục 1.3.

Vì sao phiếu yêu cầu dùng State còn booking (mục 4.2) thì không: phiếu có 4 thao tác, có vòng (Mở lại) và guard khác nhau theo từng ô, nên mỗi lớp trạng thái gánh đúng phần quy tắc của mình. Nhược điểm (vòng đời rải ra 5 file, phải nới `internal` cho `MoveTo`, `RecordResolution`, `RecordClosure`) đã ghi ở `07-thiet-ke-lop.md` mục 7.1; sơ đồ trạng thái này là chỗ xem toàn cảnh.

## 3. Tuần tự L3 — Trả phòng (xuyên phân hệ) [TV2]
![L3 – Trả phòng](diagrams/seq-l3-checkout.png)

Đặc tả: UC08 luồng C (`03-use-case.md` mục 5.3). Quy tắc: Q6, Q8, Q9.

### 3.1 Các bước

| # | Đối tượng | Việc | Quy tắc / ghi chú |
|---|---|---|---|
| 1 | `frm203_nv_stay.OnPostCheckOut` → `ErrorHandler.Run` | handler của nút Trả phòng bọc trong `ErrorHandler.Run` | trang không có quy tắc, không `try/catch` |
| 2 | `StayService.CheckOut(actor, bookingId)` | kiểm quyền: `actor.EnsureCanManageStays()` | Q6; ẩn nút chỉ là lớp chặn thứ hai |
| 3 | `IUnitOfWork.Execute` | mở một connection + một giao dịch | mọi bước 4–10 nằm trong giao dịch này |
| 4 | `Booking.CheckOut(now)` | Đang ở → Đã trả phòng, ghi `CheckedOutAt` | Q8; sai trạng thái → `BusinessRuleException` |
| 5 | `MembershipTier.PointsFor(TotalAmount)` | điểm theo hạng **trước** khi trả phòng | Q9; `TotalAmount` = số đêm × `RatePerNight` đã chốt |
| 6 | `Customer.EarnPoints(points)` | cộng điểm đã tích, nâng hạng (có thể nhiều bậc); sau đó lưu booking | Q9; hạng không bao giờ hạ; 0 điểm thì bỏ qua `EarnPoints`, nhưng booking luôn được lưu |
| 7 | `PointTransaction.ForStay` | ghi dòng sổ điểm Lưu trú gắn booking, rồi lưu khách (hạng mới) | bỏ qua nếu 0 điểm; unique index chặn cộng hai lần |
| 8 | `Interaction` | ghi tương tác "Trả phòng, cộng N điểm" | |
| 9 | `ISurveyScheduler.ScheduleFor` (**TV1**) | tạo phiếu khảo sát "Chờ" cho booking | xuyên phân hệ; tham gia cùng giao dịch |
| 10 | `IUnitOfWork` | **COMMIT** nếu mọi bước thành công; **ROLLBACK** và ném lại nếu một bước lỗi | khung `alt` trên sơ đồ |
| 11 | `StayService` → trang | trả `CheckOutResult(points, tierName, upgraded)`; trang báo điểm và hạng mới bằng toast | |

### 3.2 Vì sao một giao dịch
Nếu bước 9 (phân hệ TV1) lỗi mà không có rollback:
- booking đã Đã trả phòng và điểm đã cộng;
- nhưng không có phiếu khảo sát; lễ tân bấm lại thì bị từ chối vì booking không còn Đang ở;
- lần ở đó không bao giờ được khảo sát, và số liệu R5 lệch.

Rollback đưa mọi thứ về như trước khi bấm, nên lễ tân chỉ việc thử lại.

Hai lớp chặn trùng ngoài giao dịch:
- unique index `ux_points_stay`: mỗi booking chỉ có một dòng điểm Lưu trú;
- `surveys.BookingId` UNIQUE (bảng của TV1): mỗi booking chỉ có một phiếu khảo sát.

### 3.3 Đặt breakpoint theo sơ đồ (chuẩn bị vấn đáp)
Đặt breakpoint ở `SurveyScheduler.ScheduleFor`, chạy web ở chế độ debug rồi bấm Trả phòng trên trang `/frm203_nv_stay`. Cửa sổ Call Stack của Visual Studio hiện khung đang dừng ở trên cùng, người gọi ở dưới:

```
SurveyScheduler.ScheduleFor                        ← dừng ở đây, đã sang phân hệ TV1
StayService.CheckOut.AnonymousMethod               (thân lambda truyền vào Execute)
UnitOfWork.Execute
StayService.CheckOut
StayActions.CheckOut                               (gọi service, soạn câu toast)
frm203_nv_stayModel.OnPostCheckOut.AnonymousMethod (bookingId => StayActions.CheckOut(…))
frm203_nv_stayModel.RunRowAction.AnonymousMethod   (thân lambda truyền vào ErrorHandler.Run)
ErrorHandler.Run
frm203_nv_stayModel.RunRowAction
frm203_nv_stayModel.OnPostCheckOut
… (các khung của ASP.NET Core)
```

Thứ tự khung dò theo code `v2` = `fea24d0`. `RunRowAction` là hàm chung của ba nút trên một dòng: Nhận phòng, Trả phòng, Hủy. Trả phòng từ sơ đồ phòng `frm202_dm_room` đi cùng đường, chỉ thay `RunRowAction` bằng `RunStayAction`.

**Thử rollback:**
- Cách làm: chạy integration test TC2-12 trong debugger (`FakeSurveyScheduler` ném ngoại lệ), hoặc khi debug web thì sửa tạm `SurveyScheduler.ScheduleFor` cho ném ngoại lệ rồi chạy lại.
- Kỳ vọng sau khi tiếp tục: booking vẫn Đang ở, sổ điểm và hạng không đổi (`10-kiem-thu.md`, TC2-12).
- Breakpoint nên đặt thêm: `Booking.CheckOut`, `MembershipTier.PointsFor`, `Customer.EarnPoints`.

## 4. Máy trạng thái booking [TV2]
![Máy trạng thái booking](diagrams/state-booking.png)

Quy tắc: Q8.

### 4.1 Bảng chuyển trạng thái

| Trạng thái \ Sự kiện | `CheckIn(now)` | `CheckOut(now)` | `Cancel()` |
|---|---|---|---|
| **Đã đặt** (Reserved) | → Đang ở, nếu ngày nhận ≤ hôm nay < ngày trả; ngoài khoảng: lỗi | lỗi | → Đã hủy |
| **Đang ở** (CheckedIn) | lỗi | → Đã trả phòng (+ luồng L3) | lỗi |
| **Đã trả phòng** (CheckedOut) | lỗi | lỗi | lỗi |
| **Đã hủy** (Cancelled) | lỗi | lỗi | lỗi |

"Lỗi" = `BusinessRuleException`, thông báo nêu mã booking và trạng thái hiện tại; trạng thái giữ nguyên. Đã trả phòng và Đã hủy là trạng thái cuối.

Trạng thái nào giữ phòng: Đã đặt và Đang ở (`BlocksRoom`). Chỉ hai trạng thái này được tính khi kiểm tra trùng lịch (Q8).

**Ghi nhận dịch vụ khi Đang ở (UC08, F6.3, Q14).** Thao tác này giữ nguyên trạng thái booking. Từ chi tiết `frm203_nv_stay`, `OnPostRecordService` gọi `HotelServiceService.RecordUsage`. Sau khi kiểm quyền, service đọc lại booking và dịch vụ trong cùng giao dịch, gọi `HotelService.RecordUsage` rồi lưu bằng `AddUsage`. Nếu khách đã trả phòng hoặc Admin vừa ngừng cung cấp dịch vụ tại `frm208_dm_service`, hệ thống từ chối và không thêm lượt. L3 chỉ tính điểm trên tiền phòng.

### 4.2 Vì sao booking không dùng mẫu State (câu hỏi đánh đổi)
Phiếu yêu cầu của TV1 dùng State. Booking dùng enum `BookingStatus` và điều kiện trong từng hàm của `Booking`, vì:
- Chỉ có 3 chuyển trạng thái, không có vòng lặp (phiếu yêu cầu có Mở lại).
- Mỗi chuyển có đúng một điều kiện.
- Dùng State sẽ thêm 4 lớp và một lớp cha mà không bớt được `if` nào đáng kể.
- Nếu sau này thêm trạng thái có hành vi riêng (ví dụ "Không đến", "Gia hạn") thì đó là lúc chuyển sang State. Lúc ấy chỉ `Booking` đổi, không đổi service hay trang, vì bên ngoài chỉ gọi `CheckIn`, `CheckOut`, `Cancel`.

### 4.3 Hạn chế đã biết
- **Khách đã quá ngày trả mà chưa trả phòng** (vẫn Đang ở): khách sau không nhận được phòng đó cho tới khi khách quá hạn trả phòng, dù đã tới ngày nhận của mình (`Room.EnsureVacant`, Q8). Hệ thống không tự trả phòng hay tự chuyển phòng; lễ tân trả phòng cho khách trước, hoặc hủy và đặt phòng khác cho khách sau.
- **Booking Đã đặt mà quá ngày trả** (khách không đến) không tự hủy. Lễ tân hủy tay; nhận phòng lúc đó bị chặn (Q8).

### 4.4 Đặt breakpoint theo sơ đồ (chuẩn bị vấn đáp)
Mỗi mũi tên của sơ đồ là một hàm của `Booking`: `CheckIn(now)`, `CheckOut(now)`, `Cancel()`. Điều kiện chặn (guard) nằm ngay đầu hàm, nên breakpoint đặt ở dòng đầu của hàm cho thấy trạng thái trước khi chuyển.

Ví dụ: đặt breakpoint ở `Booking.CheckIn`, trên trang `/frm203_nv_stay` bấm Nhận phòng ở một booking Đã đặt có ngày nhận là ngày mai (nút vẫn bật vì khóa nút chỉ xét trạng thái; ngày do Domain kiểm). Call Stack:

```
Booking.CheckIn                                   ← dừng ở đây; Status = Reserved, now.Date < CheckInDate
StayService.CheckIn.AnonymousMethod               (thân lambda truyền vào Execute)
UnitOfWork.Execute.AnonymousMethod                (Execute(Action) bọc lại thành Func)
UnitOfWork.Execute<T>
UnitOfWork.Execute
StayService.CheckIn
StayActions.CheckIn                               (gọi service, soạn câu toast)
frm203_nv_stayModel.OnPostCheckIn.AnonymousMethod (bookingId => StayActions.CheckIn(…))
frm203_nv_stayModel.RunRowAction.AnonymousMethod  (thân lambda truyền vào ErrorHandler.Run)
ErrorHandler.Run
frm203_nv_stayModel.RunRowAction
frm203_nv_stayModel.OnPostCheckIn
```

Bước qua (F10) thì `BusinessRuleException` được ném; trong cửa sổ Locals `Status` vẫn là `Reserved`, đúng với "lỗi thì trạng thái giữ nguyên" ở bảng 4.1. Kiểm thử tương ứng: TC2-04.

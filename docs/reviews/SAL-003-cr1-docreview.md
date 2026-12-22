# Doc review — SAL-003 CR-1: Sales tiêu thụ `CodAdjustmentConfirmedEto` (`Order.CapNhatCodTheoVanDon`, mã `eCommerce:Order:0013`)

**VERDICT: DOC-OK** (vòng 1 của CR-1 — **0 P1 · 1 P2 · 4 P3**; P2 duy nhất là **nợ có sẵn** của `sal-003` từ trước CR, không do CR sinh ra)

> CR-1 là **additive** và chép đúng nghĩa `shp-003` §7.1 khối `D-117` mục 1–3, 5: âm ⇒ `0011` (dùng lại mã của `DatVanChuyen`), tiền tệ lệch / `CodAmount = null` / `CodAmount ≠ codCu` ⇒ `0013`,
> không ghi `OrderStatusHistory`, không đổi trục, không phát lại ETO COD; khoá idempotency `CodAdjustConfirmed:{tenantId}:{adjustmentId}` khớp `shp-003` §7.1 và `D-626` (3).
> Mã `0013` **đúng là kế tiếp** trong dải `OrderErrorCodes` (đo: `0001`…`0012`, hằng cuối `KhongTimThayDon = Nhom + "0012"` :62) và không tài liệu nào khác giữ chỗ `Order:0013`.
> Ánh xạ `TC-35`…`TC-39` khớp nội dung các ca trong `shp-003` §14.1. Không BR nào của `SAL-003` bị nới. P3: lệch "map Host `0013`" với arch/`D-626` (3), chữ "khuôn
> `OrderPaymentStatusHandler`" + "danh sách ngoại lệ" không có thật, thiếu yêu cầu dấu vết (mục 4), chưa nói cách dựng `Money` từ `Order.Currency` kiểu `string`.

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-003-state-machine-4-truc.md` (1121 dòng) — **chỉ CR-1**: header dòng 11, §6.2 dòng 619, §7.4 dòng 668, §7.5 dòng 670–713, §15.4 dòng 1060 (`git diff HEAD~3 HEAD`, +50/−1) |
| Ngày · vòng | 22/12/2026 · vòng 1 (F2b `W28-1`, nhánh `feat/gd3-wp28-cod`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của BA) |
| Đã đọc | `sal-003` dòng 1–12, 612–627, 660–715, 1055–1062 + diff `HEAD~3`; `shp-003` §7.1 dòng 850–873 (khối `D-117` mục 1–5), `TC-35`…`TC-39` dòng 1199–1203; `decisions.md` dòng 654 (`D-626`); `SHP-003-arch.md` §1.2 :71, §2.1 :101, §2.2 :115, §6 :347, §7.2 :394; code `OrderErrorCodes.cs:1-63`, `Order.cs:121`, `:153`, `:292-334`, `OrderStatusHistory.cs:18-31`, `Money.cs:23-144`, `SalesModuleKienTrucTests.cs:24`, `:79-83` |
| Máy | `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/sales/sal-003-state-machine-4-truc.md -WP14` → **exit 1** (2 lỗi: `3/22 BR chua co test o 14: BR-SAL-003-019, BR-SAL-003-021, BR-SAL-003-022`; `thieu muc "Doi chieu mo hinh Nhanh"`) — **đỏ sẵn có trước CR**: diff CR không chạm §1 (BR), §14 hay cuối tệp, nên hai lỗi này không do CR (xem #1). `npm --prefix tools run check:mermaid` → 215 khối, 0 lỗi (CR không thêm Mermaid) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Header :11, §6.2 :619, §7.4 :668, §7.5 :670-713, §15.4 :1060 nói cùng một điều: hàm `CapNhatCodTheoVanDon(Money codCu, Money codMoi, Guid adjustmentId)`, `0013` = `409`, âm ⇒ `0011`, không thấy đơn ⇒ `0012`, CR "chờ DOCREV + tạm duyệt M2, chưa duyệt" ✓. Bảng kiểm §7.5 :682-688 đúng thứ tự (âm → tiền tệ → `null` → lệch → đặt) ✓. "Cửa **duy nhất** đổi `CodAmount` theo vận đơn" :674 vs N1 :713 (`DatVanChuyen` vẫn ghi đè tự do) — đã tự ghi nợ, không mâu thuẫn ẩn ✓ | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | **`shp-003` §7.1 `D-117` mục 1–5 ↔ CR:** mục 1 (handler, `requiresNew`, guard, NÉM, Sales chỉ tham chiếu Contracts) ✓ trừ chữ "khuôn" (#3); mục 2 (âm NÉM như `DatVanChuyen`, tiền tệ ≠ `Order.Currency` NÉM, so-và-đặt bằng `Money`, `null` ≠ `0` ⇒ NÉM, mã cuối dải `0013`) ✓; mục 3 (NÉM ⇒ inbox thử lại → DLQ, sai thứ tự tự lành, không thấy đơn ⇒ NÉM) ✓; mục 4 (dấu vết: log `Information` có `AdjustmentId`, `OrderId` + audit) **thiếu** (#4); mục 5 (không đổi trạng thái, không phát ETO COD, `Generation` mới đọc COD từ đơn) ✓. **Mã `0013`:** `OrderErrorCodes.cs` dải `0001` (:18) … `0012` (:62), không có `0013` ⇒ kế tiếp thật ✓; grep `Order:00(1[2-9]\|2\d)` toàn repo ⇒ `0013` chỉ ở CR, `shp-003`, `SHP-003-arch` (không ai giữ chỗ khác) ✓; trích `OrderErrorCodes.cs:18-62` đúng ✓. **Âm dùng lại `0011`:** `Order.cs:300-305` NÉM `DuLieuDonKhongHopLe` (= `0011`, `OrderErrorCodes.cs:55`) khi `codAmount < 0` ✓; `Money` cho phép số âm (`Money.cs:29-33`, `IsNegative` :45) ⇒ kiểm #1 chạy được, không bị `Money` chặn trước ✓. **`0012`** `KhongTimThayDon` có sẵn :62 ✓. **`OrderStatusHistory.cs:24-31`** = `Axis`/`FromStatus`/`ToStatus` kiểu trục trạng thái ✓. **Host:** grep `OrderErrorCodes\|eCommerce:Order` trong `src/eCommerce.HttpApi.Host` ⇒ 0 `options.Map` cho `OrderErrorCodes` (chỉ `SalesErrorCodes` :571, :573) — câu :696 đúng; nhưng lệch arch/`D-626` (3) về việc thêm map (#2). **`D-626`:** (2) CR additive, mã cuối dải, ánh xạ `TC-35`…`TC-39` ✓; (4) nợ đường bắt kịp chặn release :712 ✓; (5) N1 giữ cho BA `SAL-003` :713 ✓. **Kiểu dữ liệu:** `Order.CodAmount` là `decimal?` (:121), `Order.Currency` là `string` có `set` công khai (:153) (#5) | 3 P3 (#2, #4, #5) |
| D3 cơ chế thực thi | "So-và-đặt" #4 ⇐ `TC-35` (a); âm ⇐ `TC-35` (b) `0011`; tiền tệ ⇐ (c); `null` ⇐ (d); ca thuận + 0 `OrderStatusHistory` ⇐ (e) ✓. Idempotent + sai thứ tự + không thấy đơn ⇐ `TC-36` (a)(b)(c) ✓. "Không phát lại ETO COD / không đổi trạng thái" ⇐ `TC-39` (quét) ✓. "≥ 1 handler" ⇐ `TC-38` ✓. Ghi đồng thời với thao tác khác trên `Order`: `Order : FullAuditedAggregateRoot<Guid>` (`Order.cs:11`) có `ConcurrencyStamp` của ABP ⇒ xung đột ném, inbox thử lại (không mất ghi im lặng) ✓. "Test kiến trúc ngoại lệ của Sales" :699 — không có danh sách ngoại lệ để ghi vào (#3) | 1 P3 (#3) |
| D4 SQL chạy được | CR không có khối `sql`/`powershell`/`bash`; khối `csharp` :676-680 là chữ ký hàm (kế hoạch) | không có khối sql — 0 phát hiện |
| D5 test/probe/tệp có thật | `Order.cs:300-305`, `:292-334`, `:330` ✓ · `OrderStatusHistory.cs:24-31` ✓ · `OrderErrorCodes.cs:18-62` ✓ · `TC-35`…`TC-39` có trong `shp-003` §14.1 :1199-1203 ✓ · "test kiến trúc ngoại lệ của Sales": `SalesModuleKienTrucTests.cs:79-83` chỉ cấm `*.Domain` của 5 module, không danh sách ngoại lệ (#3) | gộp vào #3 |
| D6 nhãn tin cậy | CR ghi "⬜ kế hoạch, chưa có trong code" :672; nợ bắt kịp 🔶 có chủ :712; N1 ⬜ :713; không ✅ mới | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: mỗi hàng bảng §7.5 một mã ✓ · #4/#5 chống trùng: inbox + `IIdempotencyGuard` khoá ổn định theo `AdjustmentId` (§7.4 :668) ✓ · #7 tiền: so bằng `Money`, cấm `==` trên `decimal` ✓ · BR không nới: grep `CodAmount` trong `sal-003` ⇒ chỉ ở CR; 22 BR (§1 :101) nói về **chuyển trạng thái**, CR không chuyển trạng thái ⇒ không BR nào bị nới hay trái ✓. Mục "Đối chiếu mô hình Nhanh" thiếu — nợ có sẵn (#1) | 1 P2 có sẵn (#1) |

graph: `codegraph_explore "OrderErrorCodes Order.DatVanChuyen CodAmount Currency"` → `OrderErrorCodes` :13 ở `src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs`, 35 bên gọi (Sales Domain/Application); `DatVanChuyen` :292-334 NÉM `DuLieuDonKhongHopLe` khi COD âm :300-305, gán `CodAmount = codAmount` :330. `Read OrderErrorCodes.cs` (63 dòng) xác nhận dải `0001`–`0012`, `0013` chưa dùng.
graph: `codegraph_explore "Money Cua Vnd CompareTo constructor negative amount; Order Currency property CodAmount"` → `Money.Cua(decimal, Currency)` :36 không chặn số âm; `CompareTo` :112-121 ném `CurrencyMismatch` khi khác loại tiền ⇒ CR phải so tiền tệ (#2) **trước** so số (#4) — đúng thứ tự CR ghi.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | toàn tệp `sal-003` (§1 BR, §14, cuối tệp) — **nợ có sẵn, không do CR** | `check-feature-doc.ps1 -WP14` exit 1: `BR-SAL-003-019`, `-021`, `-022` không có ở cột "Phủ" §14; thiếu mục "Đối chiếu mô hình Nhanh". Diff CR (`HEAD~3`) không chạm §1/§14/cuối tệp ⇒ đỏ từ trước CR. ORCH gọi đây là nợ `SAL-003-Q8`; grep `SAL-003-Q8` trong `docs/` ⇒ **0** dòng — chưa có chỗ ghi nợ trong repo. **Không** tính vào CR, không chặn tạm duyệt CR | ORCH/BA `SAL-003` ghi nợ thành dòng có mã (§15.1 của `sal-003` hoặc hàng đợi xem lại) và xử lý ở lượt đối chiếu WP-14 của `SAL-003`; không sửa trong CR-1 |
| 2 | P3 | §7.5 ghi chú "Map HTTP" (:696) ↔ `SHP-003-arch.md` §2.2 :115, §6 :347, §7.2 :394; `D-626` (3) | CR: "CR **không** bắt buộc thêm map" (đúng hiện trạng host: 0 `options.Map` cho `OrderErrorCodes`); arch + `D-626` (3) giao lát `W28-2f` "map Host `0013` ⇒ `409`" + ca test map. `be` đọc hai nơi nhận hai yêu cầu khác nhau. Không sai tiền (mã chỉ ném trong handler, không có route) | Chọn một: CR ghi "lát `W28-2f` thêm `options.Map(OrderErrorCodes.CodKhongKhopVanDon, 409)` theo arch §6" **hoặc** arch bỏ map + ca test và ghi lý do của CR |
| 3 | P3 | §7.5 đoạn **Handler** (:699) | "(khuôn `OrderPaymentStatusHandler`)" không kèm cảnh báo mà `shp-003` §7.1 mục 1 :863 và arch §1.2 :71 đã thêm: lớp đó **nuốt lỗi** (`LogWarning`/`LogError` + `return`), không `Begin(requiresNew)`, không guard. Và "ghi **đích danh** vào test kiến trúc **ngoại lệ** của Sales": `SalesModuleKienTrucTests.cs:79-83` không có danh sách ngoại lệ — arch §2.1 :101 đã đổi thành "test kiến trúc **mới**" | Chép câu của `shp-003` §7.1 mục 1 ("khuôn **chỉ** ở cấu trúc lớp; **khác**: NÉM, `requiresNew`, guard"); đổi "test kiến trúc ngoại lệ" thành "test kiến trúc mới (arch §2.1: `ProjectReference` ⊆ Contracts, `using` ⊆ `eCommerce.ShippingHub.Events`)" |
| 4 | P3 | §7.5 bảng kiểm hàng #5 (:688); chữ ký :679 | CR nói chép "nguyên nghĩa mục 1–5" nhưng thiếu mục 4 của `shp-003` §7.1 :866: dấu vết = log `Information` có `AdjustmentId`, `OrderId` + audit ABP của `Order`. Tham số `adjustmentId` của hàm không được nói dùng vào đâu | Thêm vào hàng #5: "log `Information` (`AdjustmentId`, `OrderId`, số cũ/mới); `adjustmentId` chỉ dùng cho dấu vết/log, không lưu cột mới" (hoặc nêu cột nếu có) |
| 5 | P3 | §7.5 bảng kiểm hàng #2, #4 (:685, :687) | `Order.Currency` là `string` có `set` công khai (`Order.cs:153`), `Order.CodAmount` là `decimal?` (`:121`); CR so "bằng `Money`" mà không nói dựng `Money` của đơn thế nào. Dựng bằng `Currency.FromCode(Order.Currency)` với mã lạ sẽ ném `eCommerce:Money:*` (`Currency.cs:74-75`) thay vì `0013` ⇒ mã lỗi khác TC-35 (c) kỳ vọng | Ghi: so tiền tệ bằng `Currency.TryFromCode(Order.Currency)` + so `Code` với `codCu.Currency`/`codMoi.Currency`; không đổi được ⇒ `0013`; sau đó `Money.Cua(CodAmount.Value, currency).CompareTo(codCu)` |

## Không kiểm được

- **Phần `sal-003` ngoài CR-1** (§0–§6.1, §8–§14, §16): không đọc theo lời gọi ORCH; chỉ dựa vào kết quả máy cho #1.
- **D4:** CR không có lệnh/SQL.
- **Hành vi inbox → DLQ** của ABP cho `IDistributedEventHandler` (số lần thử, chỗ ghi DLQ): CR dẫn lại `shp-003`/`D-628`, không đo ở vòng này.
- **HTTP thực tế của mã `Order` không map ở host** (ABP mặc định cho `BusinessException` chưa map) — ngoài CR; CR đã ghi "chỉ có nghĩa nếu sau này có route".
- **Tạm duyệt M2** của CR: việc của người/ORCH, docrev không duyệt.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

| # | Trạng thái | Ghi chú |
|---|---|---|
| — | không có | Bản docreview đầu tiên cho CR-1 của `SAL-003` |

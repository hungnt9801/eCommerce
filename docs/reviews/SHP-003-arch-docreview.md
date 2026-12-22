# Doc review — «SHP-003-arch» Kiến trúc phần code WP-28 (COD: thu hộ, đổi COD)

**VERDICT: DOC-OK** (vòng 2 của bản kiểm này, trên arch **vòng 3** — **0 P1 · 0 P2 · 2 P3**; vòng 1: P2 #1 + 11/11 P3 **đã đóng**)

> Arch vòng 3 gắn SRS v0.15 và áp S13: §5.1 bước 2 chỉ còn kiểm đầu vào/cấu hình (mục 4, 6, 7 ghi "dời vào bước 9"); bước 9 giành `CodAdjustment` → guard → (a) tra `IdempotencyKey`
> mọi trạng thái → (b) `0313` → đọc `Shipment` một lần trong khoá → (c) `0302` → (d) trần `0304` → (e) `New = Old` `0308` → (f) `CodApprovalPolicy` → (g) INSERT — khớp SRS
> §1 bước 3 (a)–(d) và bước 4. §3.6 (`0302`, `0304`), §3.7 (bảng khoá + thứ tự giành có `TriggerReconcileAsync`), §6 (cột cỡ diff, `W28-2b` > 600 ⇒ tách `2b1`/`2b2`),
> §7.2 (`TC-58` (c)(d)), §9.1 S13 nhất quán. Hai P3 mới: dòng `0308` ở §3.6 còn ghi "ở **đầu** bước 3", và §2.2 mô tả `CodApprovalPolicy` là "trần → ngưỡng" trong khi §5.1 tách trần ra (d).

| | |
|---|---|
| Tài liệu | `docs/features/shipping/SHP-003-arch.md` — **461** dòng (arch **vòng 3**, gắn SRS v0.15, commit `5f187de0`) · hàng `W28-1` (F2b vòng cuối), nhánh `feat/gd3-wp28-cod`, phiên N285 |
| Ngày · vòng | 22/12/2026 · **vòng 2** của bản docreview (vòng 1 = arch vòng 2). Phạm vi do ORCH giao: **chỉ phần đổi** (`git diff HEAD~1 HEAD`, 94 dòng đổi) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của arch/BA) |
| Đã đọc | arch dòng 63–152 (§1.2, §1.3, §2.1–§2.3, §3.1, §3.2), 185–289 (§3.6, §3.7, §4, §4.1, §5.1), 290–461 (§5.2–§10); diff `HEAD~1` (grep dòng `+`/`-` quanh `0302`/`0304`/`0308`/`bước 2`); SRS v0.15 §1 bước 2–4 (dòng 90) để đối chiếu |
| Máy | `check-feature-doc.ps1 -WP14` **không áp dụng** (`-arch` ngoài 16 mục) · arch 0 khối `sql`/`mermaid` · `npm --prefix tools run check:mermaid` → 215 khối, 0 lỗi |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | **§5.1 ↔ §3.6:** `0302` :190 "bước 3 trong `xuLy`, **sau** tra phát lại — S13" ✓; `0304` :192 "bước 3 trong `xuLy`, **sau** tra phát lại" ✓; `0308` :196 "số mới = số hiện tại **ở đầu bước 3** trong `xuLy`" — trái §5.1 9 (e) :284 (sau (c) `0302`, (d) `0304`) (#13). **§5.1 ↔ §2.2:** `CodApprovalPolicy` "(hàm thuần: trần → ngưỡng, §5.1)" :109 ↔ §5.1 9 (d) trần ném riêng, 9 (f) policy chỉ quyết `PendingApproval` (#14). **Đếm chéo** (các P3 vòng 1): 8 method §1.2 :68 = §3.1 :132 = §3.2 :154 ✓; 3 khoá §2.2 :109 = §3.7 :213 ✓; TC theo lát §6 :342-347 ↔ §7.2 :391-396 (`TC-27` ở `2b`, `TC-28` ở `2c`, `TC-58` (a)–(d) ở `2b`) ✓ | 2 P3 (#13, #14) |
| D2 chéo tài liệu / code / D-xx | §5.1 ↔ SRS v0.15 §1 bước 2–3: cùng tập kiểm bước 2 (`0315`, `0301`, `0101`, số tiền (i)–(iii) + tiền tệ, `Reason`), cùng thứ tự bước 3, `Old` đọc một lần trong khoá ✓. §9.1 S13 :438 khớp §15.4 v0.15 của SRS ✓. §3.7 bảng khoá :216-220 khớp SRS §8.2 :968-972 (cột "Chờ giành / giữ") ✓. **Code:** `IdempotencyGuard.ThucThiAsync` giành khoá riêng của guard (chờ 5 s) bên trong `CodAdjustment` ⇒ thứ tự §3.7 :222 "`CodAdjustment` → khoá guard" không lồng cùng tên ✓; `OrderErrorCodes` ở `src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs` (§2.2 :115, §6 :347) ✓; `SalesModuleKienTrucTests.cs:79-83` chỉ cấm `*.Domain` của 5 module, không danh sách ngoại lệ ⇒ §2.1 :101 "test kiến trúc MỚI" đúng ✓ | 0 phát hiện |
| D3 cơ chế thực thi | S13 ⇐ `TC-58` (c)(d) §7.2 :396 "đỏ khi kiểm trần/trạng thái đặt trước bước 9 (a)" ✓. `23505` `…_AttemptNo` ⇒ `0313` (9 (g) :286) ✓. Thứ tự (c)/(d)/(e) giữa các lỗi: chưa có ca ghép (đã ghi ở `SHP-003-docreview.md` #31 — phía SRS) | 0 phát hiện mới |
| D4 SQL / lệnh | Arch 0 khối `sql`; §4 :246 và R5 :408 nay ghi đúng số đo bảng tạm PG 17.12 của vòng 1 | không có khối sql — 0 phát hiện |
| D5 tên test / tệp / dòng | `PostgreSqlShippingHubShp002SchemaTests.cs:797` `15 → 25`, `:256` không đổi (§4 :245) ✓; `OrderPaymentStatusHandler.cs:155-163`, `:168-187` (§1.2 :71) — đo ở vòng 1 ✓; `ShippingHubLat2f2Tests.cs:61`/`:63` (§3.2 :154) ✓ | 0 phát hiện |
| D6 nhãn tin cậy | Cỡ diff §6 ghi "**ước đoán**" ✓; R5 đổi từ "chưa chạy" sang số đo bảng tạm + "`TC-60` (d) trên migration thật vẫn là bằng chứng" ✓; seed quyền/khuôn gauge/lease Redis vẫn "chưa đối chiếu" | 0 phát hiện |
| D7 14 quy tắc | #3 guard sai làm gì: 9 (c)–(e) mỗi bước một mã, 0 dòng ✓ · #4/#5 chống trùng: guard + `UX_ShpCodAdjustments_TenantId_IdempotencyKey` + 3 nhánh `23505` theo tên ✓ · #6 tên khoá: 3 khoá + thứ tự giành 4 luồng (§3.7 :222) ✓ · #7 tiền: `QuyDong(New) == QuyDong(Old)` so `long` ✓ · lát ≤ ~600 (cột ước đoán; `2b` tách) ✓ | 0 phát hiện |

graph: `codegraph_explore "IIdempotencyGuard ThucThiAsync IdempotencyOutcome TraVeKetQuaCu DangXuLy XungDotPayload DaThucThi"` → `IdempotencyGuard.cs:94-100` guard tự giành khoá `key.KhoaLock()` chờ `ChoKhoaToiDa` = 5 s (khác tên `shipping:cod-adjust`), `:124-126` `ThatBai ⇒ ThuLai` chạy lại `xuLy` ⇒ bước 9 (a) là nơi duy nhất trả dòng đã ghi sau lần ném — đúng giả định §5.2 :305.
graph: `codegraph_explore "OrderErrorCodes Order.DatVanChuyen CodAmount Currency"` → `OrderErrorCodes` :13 ở `src/eCommerce.Domain.Shared/Orders/`, dải `0001`–`0012` (:18-62) ⇒ §2.2/§6 trỏ đúng tệp.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 13 | P3 | §3.6 dòng `0308` (:196) | "số mới = số hiện tại **ở đầu bước 3** trong `xuLy`" — chữ còn từ vòng 2; sau S13 kiểm này ở 9 (e), **sau** (c) `0302` và (d) `0304` (§5.1 :282-284). `be` đọc bảng mã có thể đặt so `New = Old` trước trần ⇒ ca "đủ trần + số không đổi" ra `0308` thay vì `0304` (`D-625` (3)); không sai tiền (đều 0 dòng) | Đổi thành "bước 9 (e) trong `xuLy`, sau tra phát lại, `0302` và `0304` (S13)" |
| 14 | P3 | §2.2 hàng `Domain` (:109); §7.1 BR-07 (:367) | `CodApprovalPolicy` mô tả "hàm thuần: **trần → ngưỡng**, §5.1", nhưng §5.1 tách trần thành bước ném riêng 9 (d) và policy ở 9 (f) chỉ chọn `ZeroAmount`/`ThresholdUnset`/`DailyCapUnset`/`AboveThreshold` ⇒ không rõ policy có tự đếm trần hay chỉ nhận "trần trống" | Ghi một câu: policy **không** ném và **không** đếm; bước 9 (d) (app service, hàm thuần tính `[startUtc, endUtc)` — R6) đếm và ném `0304` trước khi gọi policy |

## Không kiểm được

- **`check-feature-doc.ps1 -WP14`:** không áp dụng cho tài liệu `-arch`.
- **Phần không đổi ở vòng 3** (§1.1, §4 bảng DDL, §5.2–§5.6): không đọc lại theo lời gọi ORCH ngoài các dòng đối chiếu P3 vòng 1.
- **D4:** migration EF thật chưa sinh (`W28-2a`) ⇒ chưa đo `Up()`/`Down()` thật, `pg_index.indnullsnotdistinct` của 4 index.
- **Cỡ diff thực tế** từng lát: arch ghi "ước đoán", không đo được trước khi code.
- **CR-1 `sal-003` §7.5:** kiểm riêng ở `docs/reviews/SAL-003-cr1-docreview.md` (gồm điểm lệch "map Host `0013`" giữa arch §6/§7.2 và CR).

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 1 (22/12/2026, arch vòng 2 gắn SRS v0.14): DOC-OK, 0 P1 · 1 P2 · 11 P3. Kiểm lại trên arch vòng 3

| # vòng 1 | Trạng thái (arch vòng 3) | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 1 | **đã đóng** | P2 | §5.1 :265-288: mục 4, 6, 7 "dời vào bước 9"; 9 (a) tra `IdempotencyKey` + (b) `0313` **trước** (c) `0302`, (d) `0304`, (e) `0308`, (f) duyệt; §3.6 `0302`/`0304` "sau tra phát lại — S13"; §7.2 :396 `TC-58` (c)(d); §9.1 S13 :438 ✅ đã áp SRS v0.15 |
| 2 | đã đóng | P3 | §1.2 :68 "8 method"; §3.1 :132 "8 method"; §3.2 :154 "`IShipmentCodAppService` = `8` method" |
| 3 | đã đóng | P3 | §2.2 :109 "3 hàm khoá mới … (`CodAdjustment`, `CodReconcileRun`, `CodAdjustRetry` — §3.7)" |
| 4 | đã đóng | P3 | §4 :245 "`PostgreSqlShippingHubShp002SchemaTests.cs:797` (`15 → 25`, đếm mọi `CK_Shp%`); `:256` **không** đổi" |
| 5 | đã đóng | P3 | §2.1 :101 "`be` viết test kiến trúc MỚI ở lát `W28-2f`: (i) `ProjectReference` … (ii) `using eCommerce.ShippingHub*` …" |
| 6 | đã đóng | P3 | §1.2 mục 7 :71 "khuôn `OrderPaymentStatusHandler` **chỉ** ở cấu trúc lớp … handler COD **NÉM**"; §2.2 :115 "handler NÉM (không nuốt lỗi …)" |
| 7 | đã đóng | P3 | §2.2 :115, §6 :347 trỏ `src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs` (thay đổi chéo) |
| 8 | đã đóng | P3 | §6 :343 `TC-27` ở `W28-2b`; :344 `TC-28` ở `W28-2c` |
| 9 | đã đóng | P3 | §3.7 :222 "**Đối soát tay `TriggerReconcileAsync`:** `CodAdjustment` (chờ `LockWaitSeconds`; hết ⇒ `Lock:0001`) → `ReconcileCoreAsync`" |
| 10 | đã đóng | P3 | §6 cột "Cỡ diff (**ước đoán**)": `2a` ~500, `2b` ~750 ⇒ tách `2b1` ~350 + `2b2` ~400, `2c` ~550, `2d` ~550, `2e` ~300, `2f` ~250 |
| 11 | đã đóng | P3 | §4 :246 và R5 :408 ghi số đo bảng tạm PG 17.12 (`BEGIN…ROLLBACK`), `TC-60` (d) vẫn là bằng chứng |
| 12 | đã đóng | P3 | §5.1 9 (g) :286 "`…_AttemptNo` ⇒ `0313` (… khoá Redis hết lease giữa chừng, R8)" |

### Vòng 1 — bảng "Đã kiểm" (tóm tắt, arch vòng 2)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Đếm chéo số method, khoá, index/CHECK, 15 mã, TC theo lát; thứ tự kiểm §5.1 ↔ D6/BR-012 | 1 P2 (#1) · 3 P3 (#2, #3, #8) |
| D2 chéo tài liệu / code / D-xx | csproj (không chu trình), mã lỗi ↔ SRS §6.2 (15/15), `D-626`…`D-630`, AQ4, `OrderErrorCodes`, `OrderPaymentStatusHandler` | 2 P3 (#6, #7) |
| D3 cơ chế thực thi | BR-022 + `23505` theo tên; fail-closed `0101`; `D-628` TC-38; test kiến trúc Sales; thứ tự khoá | 3 P3 (#5, #9, #12) |
| D4 SQL / lệnh | Backfill `ON CONFLICT` trên index NND, bảng tạm PG 17.12, `ROLLBACK`: lần 1 `INSERT 0 2`, lần 2 `INSERT 0 0` | 1 P3 (#11) |
| D5 tên test / tệp / dòng | §1.1 đo lại từng mốc `file:dòng` | 1 P3 (#4) |
| D6 nhãn tin cậy | "chưa đối chiếu" ở chỗ chưa mở; R5 | 0 phát hiện mới ngoài #11 |
| D7 14 quy tắc | #3, #4, #5, #6, #7, #8, #10, #11–#14; lát + cỡ diff | 1 P3 (#10) |

# Doc review — SHP-002 Webhook trạng thái vận đơn & đối soát

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (v0.4.2, 14/12/2026; 1201 dòng) |
| Ngày · vòng | 14/12/2026 · **vòng kiểm nhanh** sau vòng 2 (vòng 2 ngày 20/11/2026 trên v0.3: `DOC-OK`, 0 P1 · 2 P2 · 6 P3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | Phạm vi kiểm nhanh theo ORCH, không đọc lại toàn văn. Đã đọc: toàn bộ `git diff` của tệp (16 dòng thêm, 13 dòng xoá: header dòng 17, §1 dòng 93–95, §8.2 #1 dòng 790, §11 dòng 887, §12 dòng 900/917/925, §14 dòng 989–990/1028/1097/1102, §15.4 dòng 1181, mục đối chiếu dòng 1201). Đọc thêm: dòng 246–285 (sơ đồ tuần tự), 874–889 (§11), 1090–1109 (§14.2–§14.3). Grep cả tệp theo `23505`, `requiresNew`, `25P02`, `backfill`, `Pull`, `TC-41`, `40/41 test`, `ON CONFLICT`, `UX_Shp`; đọc từng dòng trúng (92–95, 201, 265, 446, 448, 457, 465, 637, 790, 887, 900, 917, 925, 989–990, 1025, 1028, 1097, 1102, 1178, 1181, 1201) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0, KẾT QUẢ: ĐẠT (16/16 heading, 14/14 BR có test, mục đối chiếu ở dòng 1185, 6 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → exit 0, 4 khối của tệp PASS (104, 158, 248, 291) · đếm hàng `\| **TC-NN** \|` ở §14: **41** mã, 0 trùng |

Kết quả vòng kiểm nhanh: **0 P1, 0 P2, 10 P3**. Hai P2 của vòng 2 (#1, #2) **đã đóng** và đã đo trên PostgreSQL thật. 6 P3 cũ (#3–#8) BA chưa sửa vì nằm ngoài phạm vi v0.4.2, nên vẫn **còn** và được chép lại lên bảng dưới. Có thêm 4 P3 mới, đều là mốc dòng hoặc chi tiết thiếu trong phần vừa sửa.

Các điểm ORCH yêu cầu kiểm:
- **#1 (backfill `StatusSource = Pull` trái CHECK BR-004): đã đóng.** §11 dòng 887 chọn phương án (b) và bỏ hẳn backfill. Lý do được code xác nhận:
  - `Shipment.Status`/`StatusSource` là `private set` (`Shipment.cs:34-35`).
  - Chỉ 5 chỗ trong entity gán trạng thái (`Shipment.cs:120-121`, `:164-165`, `:184-185`, `:206-207`, `:239-240`), mọi chỗ đều gán `Command`. Bảng cạnh có đúng 6 cạnh (`ShipmentStateMachine.cs:17-25`).
  - Grep `ExecuteUpdate|ExecuteSqlRaw|ExecuteSqlInterpolated` trong `modules/ShippingHub` cho 0 dòng.
  - Vì vậy `SHP-001` không thể sinh `Delivered`/`Returned`.
  - Dòng 887 không còn chỗ nào bảo ghi `Pull`. Chữ `Pull` chỉ còn ở cột "Tài liệu cũ nói" của dòng đối chiếu 1201.
  - Có TC-41 (dòng 1028) đỏ khi vi phạm.
- **#2 (`23505` ⇒ `25P02` trong cùng giao dịch): đã đóng.** Cơ chế viết **giống nhau** ở 5 chỗ:
  - §1 bước 4 (dòng 93): INSERT `requiresNew: true, isTransactional: true`, đọc hash ở UoW `requiresNew: true, isTransactional: false`.
  - A1/E8 (dòng 94–95): "đọc ở UoW mới (bước 4)".
  - §8.2 #1 (dòng 790): như bước 4.
  - §12 bảng lỗi (dòng 900, 917): "đọc hash ở UoW mới (B1 bên dưới)".
  - §12 B1 (dòng 925): đủ chi tiết, có lý do chọn cách này thay vì `ON CONFLICT`.

  Không còn chỗ nào nói đọc hash trong cùng UoW. Khuôn được dẫn có thật: `ShipmentAppService.cs:217` mở UoW `requiresNew` transactional, `:247` `InsertAsync(autoSave: true)`, `:251` `catch … when (ShippingHubViPhamRangBuoc.LaTrungVanDonCuaDon(ex))`, `:255` `Begin(requiresNew: true, isTransactional: false)`. `using var uow` nằm trong `try`, nên UoW lỗi được dispose (rollback) trước khi vào `catch`. Điều này đúng với câu "để UoW dispose (rollback), rồi đọc…" ở dòng 925.
- **Đo thật (D4):** chạy trên `ecommerce-postgres` (docker compose), trong `BEGIN … ROLLBACK`.
  - `INSERT` trùng khoá ⇒ `ERROR: 23505`. Lệnh kế tiếp ⇒ `ERROR: 25P02: current transaction is aborted…`. Khẳng định ở dòng 925 **đúng**.
  - `pg_get_constraintdef` của `CK_ShpShipments_BR004` = `CHECK ((("Status" <> ALL (ARRAY[7, 8])) OR (("ConfirmedAtUtc" IS NOT NULL) AND ("StatusSource" = 1))))`. Khớp `ShippingHubDbContextModelCreatingExtensions.cs:202-203`.
  - Ca SQL thô của TC-41: chèn một dòng `Created` có phí + mã hãng, rồi `UPDATE … SET "Status" = 7, "StatusSource" = 3` ⇒ `ERROR: 23514 … check constraint "CK_ShpShipments_BR004"`. Không có CHECK nào khác đỏ trước, nên kết quả mong đợi của TC-41 **đúng**.
  - Migration `20261213021124_Added_ShippingHub_CarriersAndShipments` có trong `__EFMigrationsHistory`. `ShpShipments` của DB dev có 0 dòng.
- **TC-41 và số đếm:** §14 có đúng 41 mã TC-01…TC-41, không trùng. §14.2 (dòng 1097) đã thêm TC-41 vào danh sách Integration. §14.3 (dòng 1102) ghi "41 test case". §15.4 (dòng 1181) ghi "14 BR · 41 test case". Dòng v0.3 (1178) vẫn ghi "40 test case", đúng vì đó là lịch sử. Hàm `TC41_migration_SHP002_…` chưa có trong `test/**`; đó là kế hoạch, vì `SHP-002` chưa code, nên không phải phát hiện D5.
- **Đồ thị:**
  - `graph: codegraph_explore "ShipmentAppService ShippingHubViPhamRangBuoc LaTrungTheoTen ShipmentStateMachine"` → `ShipmentAppService.cs:212-265` (`InsertDraftOrFindExistingAsync`: 217 Begin, 247 InsertAsync, 251 catch, 255 Begin non-tx).
  - `graph: codegraph_explore "ShippingHubViPhamRangBuoc LaTrungTheoTen LaTrungVanDonCuaDon ShipmentStateMachine Edges Shipment ApplyCreateSucceeded ApplyCancel StatusSource"` → `ShippingHubViPhamRangBuoc.cs:13-28` (`LaTrungTheoTen`) ✓, `ShipmentStateMachine.cs:17-25` (6 cạnh) ✓, `Shipment.cs:121/165/185/207/240` (`StatusSource = Command`) ✓.
  - `graph: codegraph_explore "ShipmentStatusSource ShipmentStatus ShipmentEnums ShippingHubConsts CK_ShpShipments_BR004 …"` → `ShipmentEnums.cs:33-40` (`Pull = 3`, `Reconciliation = 1`, `Command = 4`) ✓, `ShippingHubConsts.cs:108` (`ShipmentBr004 = "CK_ShpShipments_BR004"`) ✓, `ShippingHubDbContextModelCreatingExtensions.cs:118-121` (`Status`/`StatusSource`/`PendingConfirmStatus`).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep toàn tệp `23505` (13 dòng), `requiresNew` (4 dòng), `25P02` (5 dòng), `backfill`/`Pull`, `ON CONFLICT`. So cơ chế đọc hash ở §1/A1/E8/§3.2 #15/§8.2 #1/§12/sơ đồ. So luật "cấm đọc trong giao dịch đã huỷ" (dòng 925) với `ShpDiscrepancies` (dòng 465) | 0 mâu thuẫn mới. Sơ đồ dòng 266 thiếu chi tiết UoW mới (#12, P3). Dòng 465 vẫn bắt `23505` trong cùng UoW (#3 cũ, còn) |
| D2 chéo tài liệu / code / D-xx | Bảng code ở phần mở đầu (3 truy vấn đồ thị + `Read` `ShippingHubDbContextModelCreatingExtensions.cs:160-219`) · `decisions.md` grep `ON CONFLICT\|requiresNew\|25P02` và `SHP-002`: `D-515` (AQ3, `[UnitOfWork(isTransactional: false)]` ở action) không trái với "không chạy trong UoW mặc định của request" (dòng 925) | 2 phát hiện mốc dòng (#9, #10) |
| D3 cơ chế thực thi | §11 "cấm suy `Status` từ đơn Sales" ⇒ CHECK `23514` (đã đo) + TC-41 · B1 "nhận theo tên" ⇒ cần tên index đích danh | 1 phát hiện (#11) |
| D4 SQL chạy được | Không có khối ```` ```sql ````. Đã chạy 3 lượt `psql` trong `BEGIN … ROLLBACK` trên `ecommerce-postgres`: định nghĩa CHECK BR-004, ca `UPDATE` của TC-41 (⇒ `23514`), chuỗi `23505` ⇒ `25P02` | 0 phát hiện (đo: đúng như tài liệu) |
| D5 test/probe/tệp có thật | Tất cả mốc mới: `ShipmentStateMachine.cs:17-25` ✓ · `Shipment.cs:121,165,185,207,240` ✓ · `ShippingHubConsts.cs:108` ✓ · `ShippingHubDbContextModelCreatingExtensions.cs:202-203` ✓, `:119-121` lệch một phần · `ShippingHubViPhamRangBuoc.cs:13-28` ✓ · `ShipmentAppService.cs:217` (là `Begin`, không phải INSERT), `:247` ✓, `:251-259` ✓ · migration `20261213021124_…` có tệp + có trong `__EFMigrationsHistory` ✓ | 2 phát hiện (#9, #10) |
| D6 nhãn tin cậy | Đoạn mới không thêm ✅. Câu "đối chiếu code 14/12/2026" ở dòng 887 đã được kiểm lại bằng đồ thị + grep | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #5 index idempotency: B1 giữ UNIQUE dòng 457 · #3 guard sai làm gì: tên/SqlState khác ⇒ ném lại (dòng 925) · #11–#14: mermaid PASS · Mục đối chiếu dòng 1201: thêm dòng "docreview vòng 2", thân đã sửa đúng (đã kiểm ở D1) | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 3 | P3 | §5.2 bảng index dòng 465; BR-013 dòng 96 | (còn, từ vòng 2) *"`23505` ⇒ coi là 'đã có' và chỉ cập nhật `LastSeenAtUtc`"* vẫn đọc/ghi tiếp trong UoW B3 vừa bị PostgreSQL huỷ. Đây đúng là điều dòng 925 nay **cấm** cho B1 (đã đo: lệnh sau `23505` ⇒ `25P02`). Chỉ xảy ra khi có đua; TC-38 sẽ đỏ nên không lỗi im lặng | Ghi như B1: đọc trước rồi chèn; nếu `23505` (ca đua) thì cập nhật `LastSeenAtUtc` ở UoW `requiresNew` mới, **hoặc** `INSERT … ON CONFLICT … WHERE "ResolvedAtUtc" IS NULL DO UPDATE` |
| 4 | P3 | D10 dòng 77; §3.1 ghi chú; §3.2 #16 | (còn, từ vòng 2) "Tiến = đến được" không phân biệt tiến/lùi trong chu trình `OutForDelivery → DeliveryFailed → Redelivery → OutForDelivery`. Grep `chỉ dựa vào #14` cho 0 dòng | Như vòng 2 |
| 5 | P3 | §7.1 dòng ~698 | (còn, từ vòng 2) Nợ `SAL-003` không nêu consumer `ShipmentDeliveredEto`/`ShipmentReturnedEto` | Như vòng 2 |
| 6 | P3 | §8.2 #7; TC-40 | (còn, từ vòng 2) Cảnh báo "số dòng tồn" khi Redis chết lại nằm sau bước giành khoá Redis | Như vòng 2 |
| 7 | P3 | BR-005 dòng 96; §5.2 dòng ~403–406 | (còn, từ vòng 2) Ba danh sách cột bất biến khác nhau; trigger không bảo vệ các cột bằng chứng | Như vòng 2 |
| 8 | P3 | Header dòng 13 | (còn, từ vòng 2) Vẫn ghi `implementation-plan.md:113`, thực tế 115 | Sửa mốc dòng |
| 9 | P3 | §12 B1 dòng 925 | Viết *"`ShipmentAppService.cs:217` (INSERT)"*, nhưng dòng 217 là `UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true)`. INSERT nằm ở `:247`; cùng câu đó cũng dẫn đúng `:247` | Ghi "`:217` (mở UoW `requiresNew`) + `:247` (INSERT)" |
| 10 | P3 | §11 dòng 887 | *"các cột trên … (`ShippingHubDbContextModelCreatingExtensions.cs:119-121`)"*: dòng 119 là chú thích, 120 là `StatusSource`, 121 là `PendingConfirmStatus`. `Status` nằm ở `:118`. `ConfirmedAtUtc` không cấu hình tường minh (theo quy ước, khai ở `Shipment.cs:36`) | Ghi `:118-121` + `Shipment.cs:34-36` |
| 11 | P3 | §12 B1 dòng 925; §5.2 dòng 457 | B1 bắt `23505` "theo **tên** unique `(TenantId, ProviderCode, ProviderEventId)`" (`LaTrungTheoTen` so tên `Ordinal`), nhưng §5.2 không đặt tên index này. Grep `UX_Shp` cho 0 dòng, và `ShippingHubConsts.IndexNames` chưa có hằng. Nếu tên ở model khác tên dùng khi bắt, mọi webhook trùng sẽ bị ném lại thành `500`. TC-02 sẽ đỏ nên không lỗi im lặng | Ghi tên đích danh ở §5.2 (vd `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId`, ≤ 63 ký tự) + "thêm hằng vào `ShippingHubConsts.IndexNames`, dùng chung cho `HasDatabaseName` và B1" |
| 12 | P3 | §4 sơ đồ tuần tự dòng 264–266 | Nhánh `«23505 - trùng ProviderEventId»` viết `DB-->>API: «so PayloadHash …»` mà không thể hiện UoW mới. Không trái với văn bản, nhưng người chỉ đọc sơ đồ dễ hiểu là đọc trong cùng giao dịch | Thêm `API->>DB: «UoW mới requiresNew - đọc PayloadHash dòng gốc»` trước bước so |

## Không kiểm được

- Vòng kiểm nhanh **không** đọc lại toàn văn. Các mục ngoài danh sách ORCH chỉ được kiểm qua grep theo từ khoá ở bảng "Đã kiểm".
- Hành vi ABP `UnitOfWorkManager.Begin(requiresNew: true, …)` lồng trong UoW của request (DbContext/kết nối riêng) chưa đo cho webhook, vì chưa có code `SHP-002`. Cùng khuôn đó đã chạy ở `ShipmentAppService.InsertDraftOrFindExistingAsync`, có integration test `ShippingHub*HostTests`. TC-02/TC-03 trên PostgreSQL thật là nơi chứng minh.
- Như vòng 2: sự thật NCC (Q1/Q2) chưa xác minh; `XC-002`/`XC-005` chưa mở lại.

## Vòng trước (chỉ vòng 2)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 2 (20/11/2026, v0.3): `DOC-OK`, 0 P1 · 2 P2 · 6 P3. Kiểm lại trên v0.4.2

| # vòng 2 | Trạng thái | Mức lúc đó | Bằng chứng (v0.4.2) |
|---|---|---|---|
| 1 | đã đóng | P2 | §11 dòng 887: không backfill. Code: `ShipmentStateMachine.cs:17-25`, `Shipment.cs:34-35` `private set`, 5 chỗ gán `Command`. TC-41 dòng 1028. Đo: ca `UPDATE` 7/3 ⇒ `23514 CK_ShpShipments_BR004` |
| 2 | đã đóng | P2 | Dòng 93–95, 790, 900, 917, 925: INSERT trong UoW `requiresNew` transactional, đọc hash ở UoW `requiresNew` non-tx. TC-02/TC-03 có "0 lỗi `25P02`/`500`". Đo: `23505` ⇒ lệnh sau `25P02` |
| 3 | còn (đã chép lên bảng Phát hiện) | P3 | Dòng 465 không đổi |
| 4 | còn (đã chép lên bảng Phát hiện) | P3 | D10 không đổi |
| 5 | còn (đã chép lên bảng Phát hiện) | P3 | §7.1 không đổi |
| 6 | còn (đã chép lên bảng Phát hiện) | P3 | §8.2 #7/TC-40 không đổi |
| 7 | còn (đã chép lên bảng Phát hiện) | P3 | BR-005/§5.2 không đổi |
| 8 | còn (đã chép lên bảng Phát hiện) | P3 | Header dòng 13 vẫn `:113` |

### Vòng 1 (20/11/2026, v0.2): `DOC-CHANGES`, 1 P1 · 11 P2 · 17 P3. Đã kiểm ở vòng 2: 29/29 đã đóng

| # vòng 1 | Trạng thái | Mức lúc đó | Bằng chứng đóng (v0.3) |
|---|---|---|---|
| 1 | đã đóng | P1 | §3.2 #16 + bảng đến-được (dòng 202–214) · TC-30, TC-33…TC-36 · `D-119` |
| 2 | đã đóng | P2 | Hậu điều kiện dòng 92, A1, §3.3 bỏ cạnh `Received → Duplicate`, `Duplicate = 2` giữ chỗ |
| 3 | đã đóng | P2 | B1 so `PayloadHash` khi `23505` (TC-03). Cách đọc trong giao dịch: vòng 2 #2, nay đã đóng |
| 4 | đã đóng | P2 | E7 giữ `Received` + `AttemptCount++`, TC-12 |
| 5 | đã đóng | P2 | §7.1: một event duy nhất · TC-37 |
| 6 | đã đóng | P2 | `Money.Equals`; `ToMinorUnits` chỉ còn ở câu phủ định/lịch sử |
| 7 | đã đóng | P2 | `ShipmentDiscrepancyFoundEto` ở bảng ETO |
| 8 | đã đóng | P2 | Partial unique + `LastSeenAtUtc` + BR-013 + TC-38 |
| 9 | đã đóng | P2 | "thất bại liên tiếp", TC-39 |
| 10 | đã đóng | P2 | Trigger append-only, TC-06 |
| 11 | đã đóng | P2 | Q9 `Đã chốt — D-114` |
| 12 | đã đóng | P2 | Redis chết: "nhận và ghi vết, B2 dừng" + TC-40 |
| 13 | đã đóng | P3 | "nội bộ, đã ACK `200`" |
| 14 | đã đóng | P3 | Mốc dòng đã sửa |
| 15 | đã đóng | P3 | `:295` 🟠 vừa |
| 16 | đã đóng | P3 | §5.1: 4 sơ đồ |
| 17 | đã đóng | P3 | Dòng 415 khớp 459 |
| 18 | đã đóng | P3 | NFR-009 = §13 |
| 19 | đã đóng | P3 | NFR-011/012 ở §1 |
| 20 | đã đóng | P3 | Tên TC-09/TC-08 |
| 21 | đã đóng | P3 | `403`/`404` |
| 22 | đã đóng | P3 | TC-04, TC-09 |
| 23 | đã đóng | P3 | BR-002 lý do bỏ guard cho sửa tay |
| 24 | đã đóng | P3 | CHECK có `StatusSource = 1`; hệ quả backfill: vòng 2 #1, nay đã đóng |
| 25 | đã đóng | P3 | D2 dòng 69 |
| 26 | đã đóng | P3 | Mục đối chiếu (`D-116`) |
| 27 | đã đóng | P3 | `0208` chỉ cho `OverrideStatusAsync` |
| 28 | đã đóng | P3 | §6.1: 6 nhãn |
| 29 | đã đóng | P3 | `IdempotencyKey.Cua(scope, value)` |

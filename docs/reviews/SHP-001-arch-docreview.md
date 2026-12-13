# Doc review — «SHP-001-arch» Kiến trúc phần code WP-20 (adapter GHN · tính phí · vận đơn)

**VERDICT: DOC-CHANGES** (vòng 2 — **0 P1 · 1 P2 · 2 P3** mở; vòng 1: 2 P1 · 7 P2 · 15 P3 — **24/24 đã đóng**)

> Lý do `DOC-CHANGES` dù 0 P1 và < 3 P2: điều phối đặt ngưỡng vòng này là "0 P1 **và 0 P2 chưa đóng**". P2 còn lại (#25) là chỗ **mới**
> sinh ra từ CHECK `CK_ShpShipments_PhiKhiCoTrangThaiHang` (G3) thêm ở vòng này — không phải mục vòng 1 sửa thiếu.

| | |
|---|---|
| Tài liệu | `docs/features/shipping/SHP-001-arch.md` — **485** dòng (vòng 1: 391), thiết kế mới (0 code ShippingHub, 0 migration), hàng `W20-1`, nhánh `feat/gd3-wp20-ghn` |
| Ngày · vòng | 13/12/2026 · vòng 2 (kiểm nhanh) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của arch/BA) |
| Đã đọc | dòng **1–485** (toàn văn). Đối chiếu: `decisions.md` `D-514`…`D-517` (:542-545, nguyên văn); `shp-002-…md` :340-377 (bảng cột + bảng số `ShipmentStatus`), :440-455 (index/CHECK); `shp-001-…md` :369 (`ProviderTrackingCode varchar(64)`), :544-560 (`CarrierCreateShipmentResult`), :969 (A1 "mã đơn đã tồn tại"), TC-06 :1064 |
| Máy | `check-feature-doc.ps1 -WP14` **không áp dụng** (`-arch` ngoài 16 mục — header dòng 13) · tài liệu **0** khối Mermaid · 0 khối `sql`/`powershell`/`bash` (2 khối `csharp` là chữ ký, không chạy) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Đọc lại toàn văn; với ràng buộc cấm "không NÉM sau `Submitting`", "chỉ `Success` đủ trường ⇒ `Created`", "`ShpShipments.ProviderTrackingCode` chỉ gán ở `Submitting → Created`", "CẤM cắt mã", "WP-21 không `ALTER`" — grep các chỗ còn lại của §3.1/§3.5/§3.6/§4/§5.1/§5.2/§8/§9/§10; đếm index (8 UX + 6 IX + 3 FK: dòng 302-313 ↔ dòng 298, 325, 404) và CHECK (dòng 277-290 ↔ §4.1 G3/G6, §10); đếm 17 tệp (dòng 413) | 1 P3 (#27); §3.5/§3.6/§5.1 sau `D-517` **nhất quán** (mapper toàn phần, mã S11 chỉ ở attempt, `ShpShipments` mã chỉ khi `Created`, > 64 ⇒ "không mã" khớp `varchar(64)` của `shp-002` :348 / `shp-001` :369) |
| D2 chéo tài liệu / code / D-xx | §2 B2, §3.1, §3.3, §3.5, §3.6, §4, §4.1, §9.2 ↔ `D-514` (1)-(5), `D-515` (1)-(3), `D-516` (1)-(2) G1–G5, `D-517` (1)-(6); §4 bảng đối chiếu cột ↔ `shp-002` §5.2 :340-368; bảng số enum ↔ `shp-002` :370-377; §5.1 bước 7 ↔ SRS A1 :969 / TC-06 :1064 / record :550-560. SRS-delta S1–S16 ở §9.1 là có chủ, gán BA trước `migrations add` (cổng G1–G6) — **không tính lỗi** | 1 P2 (#25), 1 P3 (#26) |
| D3 cơ chế thực thi | `D-517`: CHECK attempt + test mapper mã 65 ký tự + unit Pha 3; `D-516` (2): CHECK BR-004 với `StatusSource = 4`; G3: CHECK phí; §3.1 test đồng bộ UoW controller↔app service; §3.6 test ánh xạ trường→cột | 0 phát hiện mới (cơ chế đỏ có cho mọi BR vừa thêm; đo D4 bên dưới) |
| D4 SQL / lệnh | Tài liệu 0 khối lệnh. Đã chạy **thiết kế** CHECK/index mới của vòng này trên `ecommerce-postgres` (**PostgreSQL 17.12**) trong **một** `BEGIN … ROLLBACK` (bảng tạm `s`/`a`, hàm `pg_temp`) — 19 ca, **tất cả đúng như tài liệu mô tả** (chi tiết dưới bảng) | 0 phát hiện |
| D5 tên test / tệp / dòng | Đồ thị (dòng `graph:` dưới) + kết quả vòng 1: `CarrierAddressMapping.cs:158` (chữ hoa), `AddressDirectory.cs:398-405` (`Change(null)`), `LoyaltyDbContextModelCreatingExtensions.cs:48` hằng `"Npgsql:NullsDistinct"`; dòng host `:101`/`:247`/`:556-570`/`:510-533`, outbox `:92-93`, `PostgreSqlSchemaTests.cs:244` lấy từ vòng 1 (docrev đã đo) | 0 phát hiện (tài liệu dẫn `:42-48` cho khối Loyalty — hằng ở `:48`, cấu hình ở sau; chấp nhận) |
| D6 nhãn tin cậy | Chỗ "chưa đo" còn lại: gói retry (`Directory.Packages.props`), TTL khoá ABP 10.7 (§3.7), "giả định cần kiểm (R3-2)" cho payload GHN — đều có nhãn; các nhãn "giả định" vòng 1 (#11, #15, #17) đã gỡ kèm dẫn dòng | 0 phát hiện |
| D7 14 quy tắc | #3 guard sai làm gì: thêm nhánh `IdempotencyOutcome` (§5.1 bước 6), Pha 0 cho `0110`/`0111`/`0112` · #4/#5 chống trùng + index đích danh (§4, §6) · #6 tên khoá (§5.1 bước 2, §5.4) · #7 tiền `decimal` + cấm mặc định `0` (G3) · #8 không hard-code endpoint (§3.4) · #11-#14 Mermaid: không có khối | 0 phát hiện riêng (#25 đã tính ở D2) |

graph: `codegraph_explore "IOrderExistenceProbe CarrierAddressMapping.TaoMoi AddressDirectory.DocDanhMucAsync PostgreSqlSchemaTests LoyaltyDbContextModelCreatingExtensions NullsDistinct"` → `CarrierAddressMapping.cs:158` `CarrierCode = carrierCode.Trim().ToUpperInvariant()` (cơ sở #5 — khớp §1.1 dòng 28, §3.2 dòng 154); `AddressDirectory.cs:398-405` `using (_tenantHienTai.Change(null))` (khớp §1.1 dòng 33, §3.2 dòng 155); `LoyaltyDbContextModelCreatingExtensions.cs:48` `NullsDistinctAnnotation = "Npgsql:NullsDistinct"` (khớp §1.1 dòng 50, §4 dòng 315); hằng `0501`…`0510` `CarrierAddressMapping.cs:11-59` (khớp dòng 28).

**D4 — kết quả đo** (`docker exec ecommerce-postgres psql … -c 'BEGIN; … ROLLBACK;'`, bảng tạm đúng cột/CHECK/index §4 dòng 277-313):

| Ca | Kỳ vọng theo tài liệu | Đo |
|---|---|---|
| `ShpShipments` `Status = 0` có mã, `ShippingFee NULL` | đỏ `PhiKhiCoTrangThaiHang` | **23514** `CK_ShpShipments_PhiKhiCoTrangThaiHang` |
| `Status = 0` có phí, `ShippingFeeCurrency NULL` | đỏ | **23514** cùng CHECK |
| `Status = 12` / `10` / `9`, không mã, không phí | lọt (G3 miễn) | **LOT** ×3 |
| `Status = 0`, phí `0` + `VND` | lọt (mô phỏng §3.4) | **LOT** |
| `Status = 7`, `ConfirmedAtUtc` có, `StatusSource = 4` | đỏ BR-004 (`D-516` (2)) | **23514** `CK_ShpShipments_BR004` |
| `Status = 7`, `ConfirmedAtUtc` có, `StatusSource = 1` | lọt | **LOT** |
| `Draft` `ShippingFee = -1` · `CodAmount = -1` + `ShippingFee NULL` | đỏ `TienKhongAm` | **23514** ×2 |
| `ShippingFeeCurrency = 'vnd'` | đỏ | **23514** `CK_ShpShipments_ShippingFeeCurrency` |
| mã hãng 65 ký tự vào `varchar(64)` | lỗi DB ⇒ lý do của luật "> 64 ⇒ không mã" (§3.5) | **22001** |
| attempt `Result = 0`, mã `NULL` | đỏ (`D-517` (2)) | **23514** `CK_ShpShipmentCreateAttempts_Created_TrackingCode` |
| attempt `Result = 2` có mã / không mã · `Result = 3` không mã | lọt | **LOT** ×3 |
| 2 attempt `Result = 0` cùng `ShipmentId`, `TenantId NULL` | đỏ partial NND | **23505** `UX_…_Result_Created` |
| trùng `AttemptNo`, `TenantId NULL` | đỏ NND | **23505** `UX_…_AttemptNo` |
| 2 index thường **cùng cột** `(TenantId, ProviderCode, LastReconciledAtUtc)`, một partial `WHERE "PendingConfirmStatus" IS NOT NULL` | tạo được | tạo được |
| độ dài tên (`pg_indexes`) | khớp cột "độ dài" §4 | 57 · 60 · 43 · 58 · **63** · 43 · 53 · 58 — **khớp**, 0 NOTICE cắt tên |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 25 | P2 | §3.5 dòng 206 (`ShipmentFailureMapper`); §5.1 bước 7 dòng 344; §4 dòng 255, 281 | Mapper "toàn phần" không định nghĩa nhánh `AlreadyExisted = true` (SRS record :552, A1 :969, TC-06 :1064 "`Status = Created`; attempt `DuplicateIgnored`"), trong khi luật duy nhất của nó là "chỉ `Success` đủ trường ⇒ `Created`" và CHECK mới `CK_ShpShipments_PhiKhiCoTrangThaiHang` (đo: `Status = 0` + phí `NULL` ⇒ **23514**) bắt `Created` phải có phí. Đường lỗi: job thử lại `SubmitFailed` cùng `ClientOrderCode` (chính kịch bản R6) ⇒ GHN báo "đã tồn tại", không kèm phí (GHN không có API tra — "tra lại vận đơn" của A1 không làm được) ⇒ BE theo TC-06 gán `Created` ⇒ CHECK đỏ ⇒ UoW #3 rollback ⇒ **kẹt `Submitting`** (đúng dạng P1 #2 vòng 1); hoặc BE theo §3.5 ⇒ `SubmitFailed`/`0103`, trái TC-06 và trái "Không phải lỗi … `200`" của A1. Kèm: dòng 255 "mọi kết cục khác ⇒ `NULL`" khiến attempt `DuplicateIgnored` không lưu mã hãng trả. Không phải P1: đường thật nằm sau `EnableLiveCalls = false` + R3-2 (chặn release) | Ghi nhánh `AlreadyExisted` vào mapper §3.5: (a) có mã + phí/tiền tệ hợp lệ ⇒ `Created`, attempt `DuplicateIgnored`, attempt lưu mã; (b) thiếu mã hoặc phí ⇒ cùng nhánh S11 (`TransientFailure` + `0103`, mã — nếu có — vào attempt, **không** `Created`) hoặc nhánh khác do DEC chọn — **không** gán `Created` thiếu phí. Thêm SRS-delta (S17) sửa A1 :969 / TC-06 cho khớp, và ca unit mapper `AlreadyExisted` có/không phí |
| 26 | P3 | header dòng 4 | "sửa theo … `D-514`, `D-515`, `D-516`" — thiếu `D-517` (dòng 8 và thân đã áp `D-517`) | Thêm `D-517` |
| 27 | P3 | §10 dòng 482; §5.1 bước 7 dòng 344 | §10 "Không còn chỗ NÉM sau `Submitting`" trong khi bước 7 vẫn "0 dòng ⇒ NÉM `0105`" và NÉM `0103` sau commit. Cả hai không làm kẹt `Submitting` (0 dòng = người khác đã chuyển trạng thái; `0103` ném **sau** commit) nên đúng ý `D-131`, nhưng câu tự kiểm nói tuyệt đối | Viết "Không NÉM **trước khi commit Pha 3** sau `Submitting` (trừ `0105` khi dòng đã rời `Submitting`)" |

## Không kiểm được

- **`check-feature-doc.ps1 -WP14`:** không áp dụng cho `-arch`.
- **D4:** CHECK/index chạy trên bảng tạm dựng theo §4 — chưa chạy được migration EF thật (chưa sinh, cổng G1–G6). Các CHECK nguyên SRS §5.2 ngoài danh sách §4 (arch "không chép lại") chưa chạy.
- **D5 dòng host** (`eCommerceHttpApiHostModule.cs:101`/`:247`/`:510-533`/`:556-570`, `PostgreSqlSchemaTests.cs:244`) và `LoyaltyController.cs:86-88`: dùng kết quả đo vòng 1, không mở lại ở vòng kiểm nhanh này.
- **Ước dòng diff** `W20-2a…2h`: không có cơ sở đo (như vòng 1).
- SRS-delta S1–S16 (§9.1): kiểm là **có liệt kê + có chủ (BA) + trước `migrations add`**; nội dung sửa vào SRS là việc G5/G6 — DOCREV kiểm khi BA sửa `shp-001`/`shp-002`.

## Vòng trước (chỉ vòng 2)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

| # vòng 1 | Trạng thái vòng 2 | Mức lúc đó | Bằng chứng đã sửa trong **thân** (dòng vòng 2) |
|---|---|---|---|
| 1 | đã đóng | P1 | §3.1 dòng 126: `[UnitOfWork(isTransactional: false)]` ở action `Create`/`Cancel` + test reflection đồng bộ controller↔app service; §5.1 dòng 332, §5.2 dòng 346, §7 `W20-2f` dòng 407, R4; `D-515` (1) |
| 2 | đã đóng | P1 | §3.5 dòng 206: kiểm đủ mã/phí/tiền tệ ở `ShipmentFailureMapper` trước Pha 3 ⇒ `TransientFailure` + `0103` + `SubmitFailed`, NÉM sau commit; dòng 212 `ShipmentEtoFactory` 0 nhánh NÉM nghiệp vụ; §3.6 dòng 221-222; §5.1 bước 7; S1/S11. Đo D4: `Created` thiếu phí bị CHECK chặn ⇒ mapper phải chặn trước — nhất quán |
| 3 | đã đóng | P2 | §1.1 dòng 40; §2 dòng 82, 97, B2 dòng 106 (kiểm **kiểu dùng**, khuôn `D-490` (2)(ii)), dòng 113; `D-514` (3) |
| 4 | đã đóng | P2 | §3.3 dòng 163-164 namespace `eCommerce.Sales`, tệp ở gốc project; B2 "0 `using eCommerce.Orders`"; `D-514` (1) |
| 5 | đã đóng | P2 | §3.2 dòng 154: `Trim().ToUpperInvariant()` + `ChuanHoaMa` trước lọc SQL; dòng 158 ca `ghn` chữ thường; §7 `W20-2a` |
| 6 | đã đóng | P2 | §4.1 dòng 321: F2/F7/F8/F11 **đã đạt**, cổng G1–G5; §4 dòng 294 số enum đích danh từ `shp-002` (đối chiếu :370-377 — khớp); S9 viết lại (dòng 446); §9.2 AQ5 đóng bởi `D-516` (1) |
| 7 | đã đóng | P2 | §4 bảng đối chiếu cột dòng 257-271 (có `PendingConfirmStatus` dòng 264); index dòng 311-312 (khớp `shp-002` :447/:449); CHECK BR-004/tiền dòng 279-282; "không `ALTER`" giữ có cơ sở (dòng 254) |
| 8 | đã đóng | P2 | §5.1 bước 0 dòng 334: `0111`/`0110`/`0112` ở Pha 0 (0 `Shipment`); bước 4 dòng 338; §3.5 dòng 208-209; S13 |
| 9 | đã đóng | P2 | §3.8 dòng 235-241: mã của TA + `SchemaVersion`, đi cửa mã; khoá options; thiếu ⇒ `0101` Pha 0, tra không ra ⇒ `0102`; S12 |
| 10 | đã đóng | P3 | §1.1 dòng 43, 44, 47: `:92-93`, `:101`, `:247` |
| 11 | đã đóng | P3 | §1.1 dòng 50 + §4 dòng 315: chốt khuôn Loyalty, bỏ nhãn giả định |
| 12 | đã đóng | P3 | §4 dòng 298-313: mọi tên ≤ 63, có cột độ dài (đo D4: khớp) |
| 13 | đã đóng | P3 | §4 dòng 298, 313: thêm 3 index FK EF |
| 14 | đã đóng | P3 | §4 dòng 315 + §7 `W20-2c`: 127 → 135 cùng PR |
| 15 | đã đóng | P3 | §7 dòng 413: **17** tệp (đếm lại: khớp danh sách) |
| 16 | đã đóng | P3 | §7 dòng 411: `2a`, `2b` tiền đề cứng của `2f` |
| 17 | đã đóng | P3 | §1.1 dòng 45-46, §3.1 dòng 125, §3.7 dòng 229: dẫn dòng, bỏ "giả định" |
| 18 | đã đóng | P3 | §1.1 dòng 49, B2 dòng 106 "0 `eCommerce.Messaging.EventCoverage`"; `D-515` (2) |
| 19 | đã đóng | P3 | §3.7 dòng 232: "chưa có cơ chế", không khai setting, BE đo ở `W20-2f` |
| 20 | đã đóng | P3 | §1.1 dòng 27, §3.2 dòng 155 (`ICurrentTenant.Change(null)`); phạm vi test (a)–(f) thống nhất §3.2 dòng 158 ↔ §7 dòng 402 |
| 21 | đã đóng | P3 | §3.2 dòng 142-143, §3.5 dòng 211: thêm `Address:0002` |
| 22 | đã đóng | P3 | §1.1 dòng 52, §3.4 dòng 196: `Dictionary<string, Type>` + `IServiceProvider`; `TryGetLookup` vào S6 |
| 23 | đã đóng | P3 | §5.1 bước 6 dòng 340-343: nhánh `LaPhatLai` / `DangXuLy` / `XungDotPayload`; S14 |
| 24 | đã đóng | P3 | §2 dòng 85, 88: `shared/eCommerce.Kernel` (`INotificationEvent`) |

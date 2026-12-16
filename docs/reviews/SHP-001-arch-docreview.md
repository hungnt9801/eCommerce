# Doc review — «SHP-001-arch» Kiến trúc phần code WP-20 (adapter GHN · tính phí · vận đơn)

**VERDICT: DOC-OK** (vòng 3 hẹp — **0 P1 · 0 P2 · 1 P3** mở; vòng 2: 0 P1 · 1 P2 · 2 P3 — **3/3 đã đóng**; vòng 1: 24/24 đã đóng)

> Ngưỡng điều phối vòng này: DOC-OK chỉ khi 0 P1 **và** 0 P2 mở — đạt. P3 mới (#28) không chặn.
> SRS-delta S1…S17 đã áp vào SRS được kiểm riêng ở [`SHP-001-srs-delta-docreview.md`](./SHP-001-srs-delta-docreview.md) (cổng G5 của `D-516`).

| | |
|---|---|
| Tài liệu | `docs/features/shipping/SHP-001-arch.md` — **491** dòng (vòng 2: 485), hàng `W20-1`, nhánh `feat/gd3-wp20-ghn` |
| Ngày · vòng | 13/12/2026 · vòng 3 (kiểm nhanh, phiên N234) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của arch/BA) |
| Đã đọc | `git diff` toàn bộ tệp (8 hunk: dòng 1-8, 204-210, 219-225, 253-259, 284-296, 346-352, 407-413, 456-462, 485-491) + dòng 140-187 (§3.2/§3.3, đối chiếu SRS) + grep §9.1 S1…S17 (dòng 443-459). Phần không đổi: dựa kết quả đọc toàn văn vòng 2 (1-485) |
| Máy | `check-feature-doc.ps1 -WP14` **không áp dụng** (`-arch` ngoài 16 mục) · `kiem-link-tai-lieu.ps1` → **PASS 0 tham chiếu chết** (592 tệp, 1637 link, 3825 đường dẫn) · `check:mermaid` → **215 khối, 0 lỗi** · tài liệu 0 khối `sql` |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Với ràng buộc cấm "**không bao giờ** `Created` thiếu phí", "`ShpShipments.ProviderTrackingCode` chỉ gán ở `Submitting → Created`", "không NÉM trước khi commit Pha 3" — grep từng chỗ nhắc `AlreadyExisted`/`DuplicateIgnored`/`0105`/`0103` ở §3.5 (dòng 207), §3.6 (222), §4 (256, 287, 293, 295), §5.1 bước 7 (349), §7 `W20-2d` (410), §9.1 S17 (459), §10 (488) | 0 phát hiện — 6 chỗ cùng một luật: (a) đủ mã + phí + tiền tệ ⇒ `DuplicateIgnored` + `Created` + `ShipmentCreatedEto` + `200`; (b) thiếu ⇒ nhánh S11 `TransientFailure` + `0103` + `SubmitFailed`, NÉM sau commit; metric tăng cả hai |
| D2 chéo tài liệu / code / D-xx | §3.5/§5.1 ↔ CHECK `CK_ShpShipments_PhiKhiCoTrangThaiHang` (G3) và `CK_ShpShipmentCreateAttempts_Created_TrackingCode` (`D-517` (2)); `DuplicateIgnored = 3` ↔ bảng số enum §4; `D-517` (3) (mã chỉ ở `Created`) ↔ nhánh (a) gán mã khi `Created`; §9.1 S17 ↔ SRS v0.5.8 đã áp (A1, §3.2 #9, §5.2 `Result`, §6.1, TC-06 — xem báo cáo SRS) | 1 P3 (#28) |
| D3 cơ chế thực thi | Bất biến mới "attempt `DuplicateIgnored` luôn có mã": dòng 295 nói rõ **không** thêm CHECK, giữ ở mapper + unit `W20-2d` (dòng 410 liệt kê 4 ca: có phí / thiếu phí / thiếu mã / `Success = false`); "không `Created` thiếu phí": CHECK G3 đỏ ở DB (đo D4) | 0 phát hiện |
| D4 SQL / lệnh | Tài liệu 0 khối lệnh. Đã chạy lại thiết kế 2 CHECK trên `ecommerce-postgres` (**PostgreSQL 17.12**) trong một `BEGIN … ROLLBACK` (bảng tạm): `Status = 0` phí `NULL` ⇒ **23514** `CK_ShpShipments_PhiKhiCoTrangThaiHang`; `Status` 9/10/11/12 không phí ⇒ lọt ×4; attempt `Result = 0` mã `NULL` ⇒ **23514**; `Result = 3` có mã / không mã, `Result = 2` có mã ⇒ lọt | 0 phát hiện — khớp dòng 287, 295 |
| D5 tên test / tệp / dòng | `LoyaltyDbContextModelCreatingExtensions.cs:42-48` (dòng 51, 320) — đồ thị: hằng `:48`, chú thích `:42-47`; metric `shipping_shipment_duplicate_ignored_total` có ở SRS §13 (tên SRS dùng ở A1/TC-06) | 0 phát hiện |
| D6 nhãn tin cậy | Câu "docreview arch vòng 2 đã đo: `Result = 3` có mã/không mã ⇒ LOT" (dòng 295) — có số đo vòng 2 + đo lại vòng 3 | 0 phát hiện |
| D7 14 quy tắc | #3 guard sai làm gì: nhánh `AlreadyExisted` (b) có kết cục định nghĩa, không NÉM trước commit · #5 index idempotency không đổi · #7 tiền: CHECK phí giữ "cấm mặc định 0" · #11–#14: 0 khối Mermaid | 0 phát hiện |

graph: `codegraph_explore "LoyaltyDbContextModelCreatingExtensions NullsDistinctAnnotation LoyaltyConsts IndexNames AddressErrorCodes 0005"` → `LoyaltyDbContextModelCreatingExtensions.cs:48` `NullsDistinctAnnotation = "Npgsql:NullsDistinct"` (khớp dòng 51, 320); `LoyaltyConsts.cs:34-41` lớp `IndexNames` (khớp "khuôn `LoyaltyConsts.IndexNames`" dòng 320); `AddressErrorCodes.cs:25` `PhienBanKhongHopLe = "eCommerce:Address:0005"` (khớp §3.2 dòng 144). Bổ sung: `codegraph_explore "ConfigureLoyalty … HasAnnotation"` → `:63-66`, `:139-148` dùng annotation trên cả unique **có bộ lọc**; migration `20261212003706_Added_Loyalty_Points.cs:262-276` có `.Annotation("Npgsql:NullsDistinct", false)` trên 2 index partial (EF sinh) ⇒ khuôn §4 dòng 320 làm được cho index partial.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 28 | P3 | header dòng 6; §9.1 dòng 441-459 | Header vẫn "SRS … bản gắn **v0.5.7** — `D-513`" và bảng S1…S17 không có cột/ghi chú trạng thái, trong khi SRS đã áp cả 17 mục ở v0.5.8 (`shp-001` dòng 27, 1389) — người đọc arch sau không biết delta đã vào SRS hay chưa | Thêm một câu dưới §9.1: "Đã áp vào `shp-001` v0.5.8 / `shp-002` v0.4 / `addr-002` v0.8 / `sal-002` v0.3 (N234); S15 phần `sal-003` còn nợ" |

## Không kiểm được

- **`check-feature-doc.ps1 -WP14`:** không áp dụng cho `-arch`.
- **Phần thân không đổi** (ngoài 8 hunk): không đọc lại toàn văn ở vòng hẹp này — dựa kết quả đọc toàn văn vòng 2 (1-485).
- **D4:** CHECK chạy trên bảng tạm dựng theo §4 — migration EF thật chưa sinh (cổng G1–G6).
- **D5 dòng host** (`eCommerceHttpApiHostModule.cs:101`/`:247`/`:510-533`/`:556-570`, `PostgreSqlSchemaTests.cs:244`): kết quả đo vòng 1, không mở lại.

## Vòng trước (vòng 2 — 3 mục)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

| # vòng 2 | Trạng thái vòng 3 | Mức lúc đó | Bằng chứng đã sửa trong **thân** (dòng vòng 3) |
|---|---|---|---|
| 25 | đã đóng | P2 | §3.5 dòng 207: nhánh `AlreadyExisted = true` xét **trước** `Success`, (a) đủ mã + phí `>= 0` + tiền tệ `^[A-Z]{3}$` ⇒ `DuplicateIgnored`/`Created`, (b) thiếu ⇒ S11, "**không bao giờ** `Created` khi thiếu phí"; §4 dòng 256 attempt `DuplicateIgnored` lưu mã; dòng 287 + 295 hai CHECK không đổi (đo lại D4: khớp); §5.1 bước 7 dòng 349 ghi rõ `SET` của (a)/(b) + ETO + NÉM; §7 `W20-2d` dòng 410 bốn ca unit; §9.1 S17 dòng 459 sửa A1/§3.2 #9/§5.2/§6.1/TC-06 — đã vào SRS v0.5.8 (A1, TC-06 ba biến thể (a)(b)(c)) |
| 26 | đã đóng | P3 | header dòng 4: "`D-514`, `D-515`, `D-516`, `D-517`" |
| 27 | đã đóng | P3 | §10 dòng 488 và §3.6 dòng 222: "Không NÉM **trước khi commit Pha 3** sau `Submitting` (trừ `0105` khi dòng đã rời `Submitting`)"; `0103` chỉ NÉM sau commit |

### Vòng 1 (24 mục) — đã đóng ở vòng 2

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 1 | Trạng thái | Mức lúc đó | Ghi chú |
|---|---|---|---|
| 1–2 | đã đóng | P1 | bằng chứng: bản vòng 2 của tệp này (commit `c41d611d`) |
| 3–9 | đã đóng | P2 | như trên |
| 10–24 | đã đóng | P3 | như trên |

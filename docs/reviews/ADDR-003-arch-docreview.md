# Doc review — ADDR-003-arch: kiến trúc phần code WP-19 (`W19-1`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/address/ADDR-003-arch.md` (cây làm việc, chưa commit, trên `018c337`) |
| Ngày · vòng | 11/12/2026 · vòng 2 (kiểm nhanh phần ARCH đã vá sau vòng 1, phiên N213) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | **Vòng này:** mọi dòng +/− của `git diff -- docs/features/address/ADDR-003-arch.md` (9 hunk: 83, 105, 204-205, 283, 289, 291, 302, 312, 363), cùng các hunk SRS tương ứng để kiểm khớp hai tài liệu. **Vòng 1:** toàn văn 1–424 |
| Máy | `check-feature-doc.ps1` không áp (tệp `-arch`). Không có khối Mermaid |

Kết quả vòng 2: **0 P1, 0 P2, 0 P3** còn mở. Verdict `DOC-OK`.

- Đóng cả 2 P2 (#1 namespace Messaging, #2 phân loại "nguồn thô") và 5 P3 (#3–#7). Không có phát hiện mới.
- SRS đã được BA sửa khớp với các điểm này (xem [`ADDR-003-docreview.md`](./ADDR-003-docreview.md)).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Bước 2 §5.1 (:283) và B2 (:83) cùng một hướng: NÉM `outcome.ErrorCode`, **không** `MessagingErrorCodes`, **không** `DependsOn(MessagingDomainModule)`. Bước 8 (:289) "phân loại theo `Address.TrangThai` như §5.3" ↔ §5.3 (:302) ↔ S5 (:363): cùng luật. Bước 8 (UoW `requiresNew` bên trong `xuLy`) ↔ bước 10 (:291, bắt `23505` quanh `CompleteAsync`, đọc lại bằng UoW mới): khớp nhau. §3.1 `Level` ở cuối (:105) ↔ SRS §6.1 sau khi sửa (`…LegalBasis, int Level`) ↔ ví dụ jsonb SRS (`"level": 2` ở cuối): khớp | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | graph (vòng 1): `codegraph_explore "MessagingErrorCodes MessagingDomainModule …"` ⇒ `MessagingErrorCodes.cs:1` `namespace eCommerce.Messaging;`; guard trả `ErrorCode` chuỗi (`IdempotencyGuard.cs:97-121`) ⇒ `throw new BusinessException(outcome.ErrorCode!)` không cần namespace ngoài allowlist, đúng `D-455` ✅. `Address.ChuanHoa` NÉM `0102` khi khác `ChuaChuanHoa` (`Address.cs:153-158`) ⇒ phân loại theo `TrangThai` tránh được lỗi ✅. Thứ tự tham số chốt theo `D-462` ① ✅. SRS TC-27 thêm quét token `MessagingErrorCodes`; TC-29 thêm ca đồng thời; TC-31/32 thêm ca "chứa lại cặp vừa tắt"; TC-43 thêm vế địa chỉ thô — khớp S4/S5 của arch | 0 phát hiện |
| D3 cơ chế thực thi | #1 ⇒ TC-27 quét `MessagingErrorCodes` (đỏ được). #2 ⇒ vế TC-43 + negative control "phân loại theo `InputSnapshot` ⇒ `0102`". #3 ⇒ vế đồng thời TC-29 ("0 lần 500"). #7 ⇒ ca TC-31/32. Có đủ thứ để đỏ | 0 phát hiện |
| D4 SQL chạy được | **Đã chạy** CHECK mới của §4.2 trên `ecommerce-postgres` — `SELECT version()` ⇒ **PostgreSQL 17.12** — trong `BEGIN … ROLLBACK`, bảng `TEMP`: `CK_AddrUnitMappings_Level`, `_FromCode`, `_ToCode`. C1: 3 dòng hợp lệ (1→1 `01`→`79`, 2→2 `00001`→`10001`, 3→2 `760`→`26734`) ⇒ nhận ✅. C2: xã 3 chữ số ⇒ `23514` ✅. C3: `ToLevel = 3` ⇒ `23514` ✅. C4: mã có chữ ⇒ `23514` ✅. C5: mã tỉnh 1 chữ số ⇒ `23514` ✅. Các CHECK/unique còn lại đã chạy ở vòng 1 (16 ca) | 0 phát hiện |
| D5 test/probe/tệp có thật | Tệp/dòng mới được dẫn: `IdempotencyGuard.cs:97-121` (đã mở ở vòng 1) ✅. TC-29/31/32/43 có ở SRS §14.1 ✅ | 0 phát hiện |
| D6 nhãn tin cậy | Phần vá không thêm nhãn ✅ nào chưa đo | 0 phát hiện |
| D7 14 quy tắc | #4/#5 chống trùng: bước 10 nay có cách bắt `23505` cụ thể và TC ✅. Các mục khác không đổi so với vòng 1 | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| — | — | — | Không còn phát hiện mở ở vòng 2 | — |

## Không kiểm được

- Vòng 2 chỉ kiểm các dòng đã đổi và chỗ khớp với SRS; phần không đổi giữ kết quả vòng 1.
- Chưa mở `tools/route-check.ps1`, `PromotionOptions.JobPeriodMinutes`, khối map HTTP của Host (giữ từ vòng 1).

## Vòng trước (vòng 1, 11/12/2026)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

Vòng 1: 0 P1, 2 P2, 5 P3 (`DOC-OK`).

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | **đã đóng**: §5.1 bước 2 NÉM `outcome.ErrorCode`; B2 bỏ `DependsOn`; TC-27 quét `MessagingErrorCodes` | P2 |
| 2 | **đã đóng**: §5.1 bước 8 + §5.3 phân loại theo `Address.TrangThai` lúc quyết định; vế TC-43 + negative control; SRS §6.2/§12 khớp | P2 |
| 3 | **đã đóng**: bước 8 UoW `requiresNew` trong `xuLy`; bước 10 bắt `PostgresException` 23505 đúng tên, đọc lại bằng UoW mới; TC-29 ca đồng thời | P3 |
| 4 | **đã đóng**: §4.2 có biểu thức `CK_AddrUnitMappings_Level/_FromCode/_ToCode` (đã chạy) | P3 |
| 5 | **đã đóng**: B2 "Không thêm `DependsOn`" | P3 |
| 6 | **đã đóng**: `Level` ở cuối theo `D-462`, SRS §6.1 sửa theo | P3 |
| 7 | **đã đóng**: §5.4 bước 4 `SaveChangesAsync()` tường minh trước khi chèn; TC-31/32 thêm ca | P3 |

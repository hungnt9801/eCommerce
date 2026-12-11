# Doc review — ADDR-003 Chuẩn hoá địa chỉ khách hàng: convert 3 cấp ↔ 2 cấp, xử lý ca sáp nhập tỉnh

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md` (cây làm việc, chưa commit, trên `018c337`) |
| Ngày · vòng | 11/12/2026 · lượt kiểm nhanh thứ hai của phiên N213 (BA vá theo docreview arch + lượt thứ nhất N213) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | **Lượt này:** mọi dòng +/− của `git diff -- docs/features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md` (hunk 178, 400-404, 479-485, 529-531, 593-598, 717-719, 731-740, 829-833, 886-916). **Lượt trước N213:** mọi hunk `88567e1..018c337` |
| Máy | Lượt trước: `check-feature-doc.ps1 -WP14` → DAT. Lượt này không đổi heading/BR/§14 cấu trúc |

Kết quả lượt này: **0 P1, 0 P2, 27 P3**. Verdict `DOC-OK`.

- Đóng 8 P3 của lượt trước: #2 (`_CXN_Huyen`), #3 (TC-17 đủ 5 tên), #8 (khoá `:Invalid` ở §8), #21 (`btrim("LegalBasis")`), #32 (TC-27 quét `MessagingErrorCodes`), #33 ("nguồn thô" theo `TrangThai`), #34 (`Level` cuối), #35 (`eCommerceConsts.cs:414`).
- Không có phát hiện mới. SRS và `ADDR-003-arch` khớp nhau ở mọi điểm đã vá (xem [`ADDR-003-arch-docreview.md`](./ADDR-003-arch-docreview.md) vòng 2).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Chỉ các dòng đã đổi. (a) `AddressCandidateDto` §6.1 (`…LegalBasis, int Level`) ↔ ví dụ jsonb (`"level": 2` cuối) ↔ chú thích "Level ở CUỐI (D-462 ①)": khớp. (b) "Nguồn thô = `TrangThai = ChuaChuanHoa` lúc quyết định": §6.2 `ConfirmAsync` ↔ §12 hàng mới ↔ TC-43 vế mới; không còn chỗ dùng nguồn gốc làm tiêu chí. (c) Bảng index §5.3 (`_CXN_*`, CHECK `btrim`, `_FromCode`/`_ToCode`) ↔ TC-17 (5 tên): khớp | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | So từng điểm với arch đã vá: CHECK §4.2, index §4.3, khoá §6.3, thứ tự `Level` (`D-462`), cách NÉM mã Messaging (`D-455`, `MessagingErrorCodes.cs:1` — graph vòng 1), phân loại theo `TrangThai` (`Address.cs:153-158`). `eCommerceConsts.cs:414` khớp vị trí lớp `Permissions.Addresses` (graph vòng 1) | 0 phát hiện |
| D3 cơ chế thực thi | TC-27 quét token `MessagingErrorCodes`; TC-29 ca đồng thời "0 lần 500"; TC-31/32 ca "chứa lại cặp vừa tắt"; TC-43 vế thô + negative control | 0 phát hiện |
| D4 SQL chạy được | CHECK mới `CK_AddrUnitMappings_FromCode`/`_ToCode` (và `_Level` của arch) **đã chạy** trên PostgreSQL 17.12, `BEGIN … ROLLBACK`: 3 dòng hợp lệ nhận, 4 dòng sai ⇒ `23514`. `btrim("LegalBasis")` đã chạy ở vòng 1 arch (T5 cùng dạng) | 0 phát hiện |
| D5 test/probe/tệp có thật | TC-17/27/29/31/32/43 có thật ở §14.1; không nhắc tệp mới ngoài `eCommerceConsts.cs:414` | 0 phát hiện |
| D6 nhãn tin cậy | Không thêm nhãn ✅ mới | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Các mục lượt trước báo "arch §9 bảo chép mà SRS chưa có" nay đã có đủ 4 | 0 phát hiện mới |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §3.1 hàng 7 vế (1) (180) | *(lượt trước #1, còn)* Vế (1) chưa có `ResultAddressId ?? SourceEntityId` | Chép công thức arch §5.5 |
| 2 | P3 | §5.2 `InputHash` ↔ Q21 | *(lượt trước #4, còn)* SHA-256 không muối, giữ vĩnh viễn | Ghi vào Q21 |
| 3 | P3 | §3.1 hàng 7 ↔ Q23 | *(lượt trước #5, còn)* Hàng 7 không trỏ Q23 | Thêm "giới hạn: Q23" |
| 4 | P3 | Mục đối chiếu hàng `D-101` | *(lượt trước #6, còn)* "`freeText` duy nhất chứa PII" | Thêm "(thay bởi `D-105`)" |
| 5 | P3 | §3.1 hàng 7 cột Guard | *(lượt trước #7, còn)* "resolver thấy 1 dòng ⇒ tự động tới C" | "lượt chuẩn hoá mới ⇒ tự động; địa chỉ đã `DaChuanHoa` ⇒ review" |
| 6 | P3 | §6.2 `GetReviewQueueAsync` ↔ §10.1 | *(lượt trước #9, còn)* Tập gốc `TrangThai` | Dòng `NeedsReview` mới nhất |
| 7 | P3 | §10.2 nhãn trạng thái | *(lượt trước #10, còn)* "đang chờ xác nhận" sau khi review kết thúc | Nhãn theo review `Pending` |
| 8 | P3 | §3.1 hàng 4 (177) | *(lượt trước #11, còn)* "suy lại từ input" | "NÉM mã của lượt kiểm hiện tại" |
| 9 | P3 | §3.1 hàng 7 vế (1) ↔ Q23 | *(lượt trước #12, còn một phần)* `DaXacMinh` ở vế (1) | Mở rộng Q23 hoặc ghi lý do |
| 10 | P3 | §0 Phạm vi | *(lượt trước #13, còn)* "✅ Value object `Address`" | "entity `Address` + ledger" |
| 11 | P3 | §15.2 F5; §15.3 giả định 2 | *(lượt trước #14, còn)* `DatasetVersionId` NOT NULL | `SchemaVersion` |
| 12 | P3 | §13 NFR-08; §11 | *(lượt trước #15, còn)* "assembly `AddressHub`" | `eCommerce.Address.*` |
| 13 | P3 | §14.2 fixture TC-03 | *(lượt trước #16, còn)* `Assert.NotEqual("79", …)` | `Assert.Equal` |
| 14 | P3 | §14.2 fixture TC-09 | *(lượt trước #17, còn)* `.Value with { LegacyDistrictCode… }` | Viết lại theo `D-96` (6) |
| 15 | P3 | §6.2 `[Authorize]` | *(lượt trước #18, còn)* `ChannelAppService.cs:27` (thật `:28`) | Sửa số dòng |
| 16 | P3 | §15.2 F4 | *(lượt trước #19, còn)* `Order.cs:10-52` không tồn tại | `modules/Sales/eCommerce.Sales.Domain/Order.cs:11` |
| 17 | P3 | §14.3 DoD | *(lượt trước #20, còn)* NFR-01/06/09 không có TC | Ghi 🔶, giao `qa` `W19-4` |
| 18 | P3 | §8.2 #5 | *(lượt trước #22, còn)* "ghim id lô một lần" | "đọc nhóm `IsActive` trong một truy vấn" |
| 19 | P3 | Mục đối chiếu hàng `D-96` | *(lượt trước #23, còn)* "TC-09 sửa theo" | Sửa fixture hoặc ghi "chỉ §14.1" |
| 20 | P3 | §15.2 F7 | *(lượt trước #24, còn)* `eCommerceHttpApiHostModule.cs:127`, `eCommerceConsts.cs:104` | Cập nhật; đo lại |
| 21 | P3 | §14.2 fixture TC-17 | *(lượt trước #25, còn)* Fixture chưa có câu đếm `AddrUnitMappingImports`; tên test `ledger_va_review` | Đồng bộ fixture với TC-17 (5 tên) |
| 22 | P3 | §13 NFR-06; §1 | *(lượt trước #26, còn)* "100 % / đúng một bản ghi" | Nêu hai ngoại lệ |
| 23 | P3 | §3.1 sơ đồ + bảng | *(lượt trước #27, còn)* Thiếu hàng "nguồn có mã v1 ⇒ v2" | Thêm hàng |
| 24 | P3 | §6.2 `GetReviewQueueAsync` | *(lượt trước #28, còn)* Input lọc nhưng là `PagedAndSortedResultRequestDto` | `GetAddressReviewQueueInput` như arch §3.1 |
| 25 | P3 | §3.1 hàng 2/5; §12 ↔ §7.1 | *(lượt trước #29, còn)* Quan hệ hai ETO | Chép câu arch §3.5 |
| 26 | P3 | §6.3 thông điệp `0001` | *(lượt trước #30, còn một phần)* `{dataset}` | `{schemaVersion}` |
| 27 | P3 | Header (11) | *(lượt trước #31, còn một phần)* Header vẫn `v0.1 — 13/10/2026` | Cập nhật header |

## Không kiểm được

- Lượt này chỉ kiểm các dòng đổi chưa commit và chỗ khớp với arch; 27 P3 còn lại chép nguyên, không dò lại nội dung.
- Chưa chạy lại `check-feature-doc.ps1` và `check:mermaid` cho cây làm việc (diff không đổi heading, BR hay khối Mermaid). ORCH chạy trước commit.
- Vẫn chưa chạy: câu SQL fixture TC-17; index partial trên dữ liệu thật.

## Vòng trước (lượt kiểm nhanh thứ nhất N213, 11/12/2026)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở đã chép lên bảng "Phát hiện". -->

Lượt trước: 0 P1, 0 P2, 35 P3 (`DOC-OK`). Lượt đó đã đóng #1, #2, #4, #7, #8, #12 của lượt thứ hai N212 (bảng lịch sử N212 nằm ở các commit trước `018c337` của tệp này).

| # lượt trước | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn (chép lên #1) | P3 |
| 2 | **đã đóng** (`_CXN_Huyen` ở bảng index §5.3) | P3 |
| 3 | **đã đóng** (TC-17 liệt kê đích danh 5 tên) | P3 |
| 4, 5, 6, 7 | còn (chép lên #2, #3, #4, #5) | P3 |
| 8 | **đã đóng** (§8 có khoá `…:Invalid`) | P3 |
| 9, 10, 11 | còn (chép lên #6, #7, #8) | P3 |
| 12 | còn một phần (chép lên #9) | P3 |
| 13–20 | còn (chép lên #10–#17) | P3 |
| 21 | **đã đóng** (`btrim("LegalBasis")` cho cả hai bảng) | P3 |
| 22–29 | còn (chép lên #18–#25) | P3 |
| 30, 31 | còn một phần (chép lên #26, #27) | P3 |
| 32 | **đã đóng** (TC-27 quét `MessagingErrorCodes`) | P3 |
| 33 | **đã đóng** (§6.2, §12 hàng mới, TC-43 vế thô) | P3 |
| 34 | **đã đóng** (`Level` cuối record + ví dụ jsonb) | P3 |
| 35 | **đã đóng** (`eCommerceConsts.cs:414` ở :734, :740) | P3 |

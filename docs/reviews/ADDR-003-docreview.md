# Doc review — ADDR-003 Chuẩn hoá địa chỉ khách hàng: convert 3 cấp ↔ 2 cấp, xử lý ca sáp nhập tỉnh

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md` |
| Ngày · vòng | 11/12/2026 · lượt kiểm nhanh thứ hai trong phiên N212 (WP-19). BA đã sửa theo P2 #1 và P3 #2–#5 của lượt trước; vẫn cùng tệp |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | **Lượt này:** các dòng đã đổi giữa hai lượt, gồm 92 (A3), 178-180 (§3.1 hàng 5/6/7), 241 (§4.2 bước 5), 354 (§5.2 `ReviewLedgerId`), 431 (§6.1), 887 (TC-38), 989 (§14.4), 1062 (§15.4), 1082 (câu dẫn mục đối chiếu). Cách đọc: `sed -n` đọc nguyên dòng, `grep -o` lấy đoạn trong dòng dài 180/887. **Lượt trước trong N212:** toàn văn dòng 1–1108, cùng `decisions.md` dòng 121, 125, 480, 481 |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (KET QUA: DAT; mục đối chiếu ở dòng 1080, 12 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → 215 khối, 0 lỗi |

Kết quả lượt này: **0 P1, 0 P2, 37 P3**. Verdict `DOC-OK`.

- **Đóng P2 #1 (dòng quyết định review)**, cụ thể:
  - Hàng 5 (178) và §5.2 `ReviewLedgerId` (354) nay ghi: dòng quyết định chép `InputSnapshot`, `FromSchemaVersion`/`From*Code`, `SourceLedgerId`/`HasFreeText` từ dòng `NeedsReview` mà nó kết thúc, với `InputHash = NULL`. Hàng 6 (179) ghi "nội dung chép như hàng 5".
  - A3 (92) và §4.2 bước 5 (241) chỉ dùng đường "`Address` nguồn" khi `SchemaVersion = 1`.
  - TC-38 (887) có thêm "vế sau xác nhận": `ToThreeLevelAsync(C)` phải trả `Legacy*` của X. Vế này đỏ nếu trả mã V2 (do đọc `From*` hoặc dùng B mà không kiểm `SchemaVersion`), và cũng đỏ nếu ra `0305`.
- **Đóng P3 #2–#5:**
  - #2: §6.1 (431) ghi "KHÔNG đọc `From*Code`".
  - #3: vế (3) của hàng 7 ghi "**cũng** `ReasonCode = MappingSuperseded`" và viện dẫn CHECK.
  - #4: §14.4 (989) có Q24 → `D-452`, Q25 → `D-453`.
  - #5: câu dẫn (1082) có "`D-452`, `D-453` (11/12/2026) đọc nguyên văn".
- **Một P3 mới (#1):** hàng 5 nay liệt kê các cột chép sang dòng quyết định, nhưng không có `MappingImportId`.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | **Chỉ kiểm các dòng đã đổi** (13 hunk `git diff`; số dòng không đổi so với lượt trước) và mâu thuẫn chéo do chúng sinh ra. (a) Grep `dòng quyết định` (9 chỗ: 92, 178, 346, 354, 355, 404, 887×2, 1062). Hàng 5 ↔ §5.2 :346 (`InputHash` `NULL`) ↔ :354 ↔ :355 (`D-453`) ↔ CHECK :404 ↔ TC-38: khớp nhau. (b) A3 (92) ↔ §4.2 (241) ↔ §6.1 (431): cả ba ghi "`SchemaVersion = 1`" và "không đọc `From*Code`". (c) Vế (3) có `ReasonCode = 5` ⇒ khớp CHECK :404 (đã chạy thật ở lượt trước: `(sid,NULL,5)` hợp lệ). (d) Dòng quyết định có `From*` = mã V2 (vế (2)) và có thể làm dòng gốc vế (1) ở lô sau. Khi đó bước tra dùng `From*` = B, đúng nhóm. Nhưng `MappingImportId` của dòng quyết định không có trong danh sách chép (#1) | 1 phát hiện mới (#1) |
| D2 chéo tài liệu / code / D-xx | `D-453` (1) chỉ quy định `SourceLedgerId`/`HasFreeText` cho dòng quyết định. Tài liệu chép thêm `InputSnapshot`/`From*`; phần này **mở rộng**, không trái `D-453`, `D-96` (3)/(6), `D-107` ② (ledger giữ mã/snapshot cũ; không thêm cột, enum hay mã lỗi). Điều kiện `SchemaVersion = 1` khớp chữ "v1" của `D-96` (6). graph: codegraph_explore "AddressDirectory TaoHoacLayAsync ContentHash CoDungDuoc AddrNormalizationLedger SourceLedgerId" (lượt trước, cùng phiên N212) ⇒ `AddressDirectory.cs:79-98` gộp theo `ContentHash` có `SchemaVersion`, nên B (v2) và X (v1) là hai bản ghi khác nhau. `AddrNormalizationLedger` chưa có trong mã ⇒ nhãn ⬜ đúng. Các dòng đã đổi không trích thêm `file:dòng` mới | 0 phát hiện mới |
| D3 cơ chế thực thi | "Dòng quyết định chép nội dung" ⇒ TC-38 "vế sau xác nhận" kiểm `InputSnapshot`/`FromWardCode`/`SourceLedgerId`/`HasFreeText` + `InputHash = NULL` ✅. "Chỉ dùng `Address` nguồn khi `SchemaVersion = 1`" ⇒ TC-38 đỏ khi dùng B ✅. "Vế (3) `ReasonCode = 5`" ⇒ CHECK `23514` (to tiếng) ✅. `MappingImportId` của dòng quyết định không có gì ép (#1) | 1 phát hiện mới (#1, cùng mục với D1) |
| D4 SQL chạy được | Không có khối `sql`/`powershell`/`bash` mới; các dòng đã đổi không thêm CHECK/index. Không cần chạy lại: CHECK `SourceLedgerId`, unique `(TenantId, LedgerId)` `NULLS NOT DISTINCT`, CHECK `Outcome`/`MappingKind`/chuỗi đã chạy ở lượt trước (3 lượt `psql` trong `BEGIN…ROLLBACK`, PG 17.12) | 0 phát hiện |
| D5 test/probe/tệp có thật | Các dòng đã đổi không nhắc thêm test/probe/tệp nào. TC-38 vẫn là một TC (DoD "47 test case" giữ nguyên) | 0 phát hiện |
| D6 nhãn tin cậy | §14.4 (989): "Q22 → `D-111`, Q24 → `D-452`, Q25 → `D-453` (TẠM CHỐT)" khớp cột trạng thái `decisions.md:480-481` | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #1 BR kiểm chứng được: vế TC-38 mới đỏ được (đối chứng nêu rõ hai cách sai) ✅. Câu dẫn mục đối chiếu (1082) đã đủ `D-452`/`D-453`. §15.4 (1062) ghi đủ các sửa sau docreview. Header (11) vẫn ghi `v0.1 — 13/10/2026` và đối chiếu 18/11 (#37, còn). Mermaid: 0 lỗi | 0 phát hiện mới |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §3.1 hàng 5 cột Hành động (178), §5.2 `ReviewLedgerId` (354) ↔ §5.2 `MappingImportId` (350), hàng 7 vế (1) (180) | Danh sách cột của dòng quyết định (`InputSnapshot`, `From*`, `SourceLedgerId`/`HasFreeText`) không có `MappingImportId`. Vế (1) của hàng 7 tìm địa chỉ qua `MappingImportId` của dòng ledger, còn vế (2) chỉ khớp theo mã kết quả = `FromCode` của nhóm. Hệ quả có thể xảy ra: địa chỉ C được xác nhận từ ứng viên của nhóm B→C; lô sau thay B→C bằng B→D; nếu dòng quyết định để `MappingImportId` rỗng thì C không vào vế (1) (và vế (2) cũng không khớp, vì C ≠ B). Nghĩa chung ở :350 ("id lô đã dùng để suy ra kết quả") đã ngầm trả lời câu này, nên hạ xuống P3 | Ghi ở hàng 5: `MappingImportId` của dòng quyết định = `ImportId` của dòng ánh xạ đã sinh ứng viên được chọn (`NULL` với `NameOnlyInput`). Thêm vế "lô sau thay nhóm của ứng viên đã xác nhận ⇒ job mở review" vào TC-43 hoặc TC-38 |
| 2 | P3 | §3.1 hàng 7 vế (3) (180) ↔ hàng 6 (179), `D-96` (5), §6.2 `GetReviewQueueAsync` (513) | *(lượt trước #6, còn)* Dòng `NeedsReview` cũ không có dòng kết thúc, nên một địa chỉ có hai review `Pending`. `RejectAsync` trên `ReviewLedgerId` cũ vẫn qua guard hàng 6. `TotalCount` có thể bị đếm đôi | Review `Pending` = dòng `NeedsReview` **mới nhất** chưa có dòng kết thúc; quyết trên dòng cũ ⇒ NÉM. Thêm vế này vào TC-43/TC-44 |
| 3 | P3 | §3.1 hàng 7 vế (1) (180) ↔ vế (2) "`ResultAddressId ?? SourceEntityId`", câu "Giới hạn" (180), TC-38 (i) (887) | *(lượt trước #7, còn một phần)* Địa chỉ của vế (1) mới chỉ được **ngầm** hiểu là `Address` v2 gộp. Định nghĩa vế (1) vẫn ghi "địa chỉ `DaChuanHoa` có ledger `MappingImportId`…" (grep lượt này) | Ghi ở vế (1): địa chỉ = `ResultAddressId ?? SourceEntityId` |
| 4 | P3 | TC-47 (896); hàng 7 vế (2) cấp tỉnh (180) ↔ `AddressCandidateDto` (474-477), `ConfirmAsync(ChosenWardCode)` (515) | *(lượt trước #8, còn)* `Candidates = [C]` của nhóm cấp tỉnh không có xã | Ghi luật ghép xã; sửa Expected của TC-47 |
| 5 | P3 | §5.2 index vế (3) (398) | *(lượt trước #9, còn)* Không có `FromDistrictCode` | Thêm cột, hoặc ghi rõ cấp 3 không cần index |
| 6 | P3 | TC-17 (866), fixture (959-968) ↔ unique `AddrNormalizationInputTexts` (405) | *(lượt trước #10, còn)* Unique `(TenantId, LedgerId)` không nằm trong danh sách đếm của TC-17 | Thêm vào TC-17 hoặc thêm ca `TenantId = NULL` vào TC-36 |
| 7 | P3 | §5.2 CHECK chuỗi (377, 406) ↔ `StreetLine` không nullable (460), `HasFreeText` (356) | *(lượt trước #11, còn; đã đo)* CHECK nhận `('', '')`, nên `HasFreeText` có thể luôn `true` | Chuỗi trắng ⇒ `NULL`; CHECK `btrim(…) <> ''` |
| 8 | P3 | §5.2 `RawText` (375) | *(lượt trước #12, còn)* `Address.cs:256-260` dẫn sai; guard 512 ở `:282-286` | Sửa số dòng |
| 9 | P3 | §5.2 `InputHash` (346) ↔ Q21 (1024) | *(lượt trước #13, còn)* SHA-256 không muối, giữ vĩnh viễn | Ghi vào Q21 |
| 10 | P3 | §3.1 hàng 7 (180) ↔ Q23 (1026) | *(lượt trước #14, còn)* Hàng 7 không trỏ Q23 (grep dòng 180 lượt này: chỉ có Q22, Q24) | Thêm "giới hạn: Q23" |
| 11 | P3 | Mục đối chiếu hàng `D-101` (1095) | *(lượt trước #15, còn)* "`freeText` duy nhất chứa PII" | Thêm "(thay bởi `D-105`)" |
| 12 | P3 | §6.3 (591, 606) ↔ §5.2 `IsActive` (332) | *(lượt trước #16, còn)* Thiếu hàng mã NÉM của `NgungHieuLuc` | Thêm hàng hoặc ấn định số |
| 13 | P3 | §3.1 hàng 7 cột Guard (180) | *(lượt trước #17, còn)* "resolver thấy **1** dòng ⇒ **tự động** tới C" vẫn còn (grep lượt này: 1 chỗ) | "lượt chuẩn hoá **mới** của mã A ⇒ tự động; địa chỉ đã `DaChuanHoa` ⇒ review" |
| 14 | P3 | §8 bảng idempotency key (696-704) | *(lượt trước #18, còn)* Thiếu khoá `…:{inputHash}:Invalid` | Thêm hàng |
| 15 | P3 | §6.2 `GetReviewQueueAsync` (513) ↔ §10.1 bộ lọc (744) | *(lượt trước #19, còn)* Tập gốc `TrangThai` làm lọc `Confirmed` thiếu dòng | Tập gốc = dòng `NeedsReview` mới nhất |
| 16 | P3 | §10.2 nhãn trạng thái (758) | *(lượt trước #20, còn)* "đang chờ xác nhận" sau khi review đã kết thúc | Nhãn theo review `Pending` |
| 17 | P3 | §3.1 hàng 4 (177) | *(lượt trước #21, còn)* Không suy ra được `0001` | "NÉM lại mã của lượt kiểm hiện tại"; vế TC-37 |
| 18 | P3 | §3.1 hàng 7 vế (1) (180) ↔ Q23 (1026) | *(lượt trước #22, còn một phần)* `DaXacMinh` ở vế (1) | Mở rộng Q23 hoặc ghi lý do |
| 19 | P3 | §0 Phạm vi (40) | *(lượt trước #23, còn)* "✅ Value object `Address`" | "entity `Address` + ledger giữ đầu vào 3 cấp" |
| 20 | P3 | §15.2 F5 (1039); §15.3 giả định 2 (1049) | *(lượt trước #24, còn)* `DatasetVersionId` NOT NULL | Đổi sang `SchemaVersion` |
| 21 | P3 | §13 NFR-08 (838); §11 (778) | *(lượt trước #25, còn)* "assembly `AddressHub`", `IRepository<AddrWard, Guid>` | `eCommerce.Address.*`; `IRepository<AddrNormalizationLedger, Guid>` |
| 22 | P3 | §14.2 fixture TC-03 (943) | *(lượt trước #26, còn)* `Assert.NotEqual("79", …)` | `Assert.Equal` |
| 23 | P3 | §14.2 fixture TC-09 (926-929) | *(lượt trước #27, còn)* `.Value with { LegacyDistrictCode… }` | Viết lại theo `D-96` (6) |
| 24 | P3 | §6.2 `[Authorize]` (508) | *(lượt trước #28, còn)* `ChannelAppService.cs:27`; dòng thật là `:28` | Sửa số dòng |
| 25 | P3 | §15.2 F4 (1038) | *(lượt trước #29, còn)* `src/eCommerce.Domain/Entities/Orders/Order.cs:10-52` không tồn tại | `modules/Sales/eCommerce.Sales.Domain/Order.cs:11` |
| 26 | P3 | §14.3 DoD (974) | *(lượt trước #30, còn)* "10 NFR" nhưng NFR-01/06/09 không có TC | Thêm TC hoặc ghi 🔶 |
| 27 | P3 | §5.2 CHECK (400); §8.1 #4 (663) | *(lượt trước #31, còn)* `LegalBasis <> ''` cho qua chuỗi trắng | `btrim("LegalBasis") <> ''` |
| 28 | P3 | §8.2 #5 (679) | *(lượt trước #32, còn)* "ghim id lô ánh xạ một lần" | Đọc nhóm `IsActive` trong một truy vấn |
| 29 | P3 | Mục đối chiếu hàng `D-96` (1090) | *(lượt trước #33, còn)* "TC-09 sửa theo" nhưng fixture chưa sửa (#23) | Sửa fixture hoặc ghi "chỉ §14.1" |
| 30 | P3 | §15.2 F7 (1041) | *(lượt trước #34, còn)* `eCommerceHttpApiHostModule.cs:127`, `eCommerceConsts.cs:104` | Cập nhật `:222,237`; đo lại |
| 31 | P3 | §14.2 fixture TC-17 (959-968) | *(lượt trước #35, còn)* Không có câu đếm `AddrUnitMappingImports`; tên test `ledger_va_review` | Thêm câu đếm; đổi tên (xem #6) |
| 32 | P3 | §13 NFR-06 (836); §1 NFR-06 (95), Post-Condition (90) | *(lượt trước #36, còn)* "100 % / đúng một bản ghi" trái `Strict` và hàng 3 | Nêu hai ngoại lệ |
| 33 | P3 | §3.1 sơ đồ (158-166) + bảng (174-182) | *(lượt trước #37, còn)* Thiếu hàng "nguồn có mã v1, ánh xạ duy nhất ⇒ v2" | Thêm hàng + nhãn |
| 34 | P3 | §6.2 `GetReviewQueueAsync` (513) | *(lượt trước #38, còn)* Input `PagedAndSortedResultRequestDto` mà lọc `ReasonCode`/ngày/`Status` | DTO riêng |
| 35 | P3 | §3.1 hàng 2/5 (175, 178); §12 (811) ↔ §7.1 (620) | *(lượt trước #39, còn)* Hai ETO cho một thay đổi | Ghi quan hệ hai ETO |
| 36 | P3 | §6.3 thông điệp `0001` (596) | *(lượt trước #40, còn một phần)* `{dataset}` | `{schemaVersion}` |
| 37 | P3 | §15.4 (1055-1062); header (11) | *(lượt trước #41, còn một phần)* Thiếu dòng 18/11 (`D-92`…`D-103`); header vẫn `v0.1 — 13/10/2026`, đối chiếu 18/11 | Thêm dòng 18/11; cập nhật header |

## Không kiểm được

- D4: không có khối mới, nên không chạy lại. Lượt trước trong N212 đã chạy CHECK/unique trên bảng `TEMP`, trong `BEGIN…ROLLBACK`, với PG 17.12. Vẫn **chưa chạy**:
  - 2 index partial với dữ liệu thật;
  - câu SQL trong fixture TC-17.
- Phạm vi lượt này: chỉ các dòng ORCH báo đã đổi và mâu thuẫn chéo do chúng sinh ra. Các dòng đó là:
  - A3, §3.1 hàng 5/6/7, §4.2 bước 5, §5.2 `ReviewLedgerId`;
  - §6.1, TC-38, §14.4, §15.4, câu dẫn mục đối chiếu.

  P3 còn mở được chép lại. Lượt này chỉ dò lại #3, #10, #13 bằng grep dòng 180; các mục khác không kiểm lại nội dung (số dòng không đổi).
- Ngoài phạm vi: `addr-004` §6.1, nguồn pháp lý §15.5/Q21 (không tra web).

## Vòng trước (lượt kiểm nhanh thứ nhất của N212, 11/12/2026)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Lượt trước có 0 P1, 1 P2, 40 P3 (verdict `DOC-OK`). Lượt đó đã đóng P2 #1, #2 và P3 #3 của lượt kiểm 19/11/2026. Các vòng 1–3 và lượt 19/11: mọi P1/P2 đã đóng.

| # lượt trước | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | **đã đóng**: dòng quyết định chép `InputSnapshot`/`From*`/`SourceLedgerId`/`HasFreeText` (hàng 5/6, §5.2 :354), A3/§4.2 chỉ dùng `Address` nguồn khi `SchemaVersion = 1`, TC-38 có "vế sau xác nhận". Phần sinh mới (`MappingImportId`) ghi thành #1 (P3) | P2 |
| 2 | **đã đóng**: §6.1 :431 "KHÔNG đọc `From*Code`" | P3 |
| 3 | **đã đóng**: vế (3) "cũng `ReasonCode = MappingSuperseded`" | P3 |
| 4 | **đã đóng**: §14.4 :989 có Q24/Q25 | P3 |
| 5 | **đã đóng**: câu dẫn :1082 có `D-452`/`D-453` (ngày ở header chuyển sang #37) | P3 |
| 6 | còn (chép lên #2) | P3 |
| 7 | còn một phần (chép lên #3) | P3 |
| 8 | còn (chép lên #4) | P3 |
| 9 | còn (chép lên #5) | P3 |
| 10 | còn (chép lên #6) | P3 |
| 11 | còn, đã đo (chép lên #7) | P3 |
| 12 | còn (chép lên #8) | P3 |
| 13 | còn (chép lên #9) | P3 |
| 14 | còn (chép lên #10) | P3 |
| 15 | còn (chép lên #11) | P3 |
| 16 | còn (chép lên #12) | P3 |
| 17 | còn (chép lên #13) | P3 |
| 18 | còn (chép lên #14) | P3 |
| 19 | còn (chép lên #15) | P3 |
| 20 | còn (chép lên #16) | P3 |
| 21 | còn (chép lên #17) | P3 |
| 22 | còn một phần (chép lên #18) | P3 |
| 23 | còn (chép lên #19) | P3 |
| 24 | còn (chép lên #20) | P3 |
| 25 | còn (chép lên #21) | P3 |
| 26 | còn (chép lên #22) | P3 |
| 27 | còn (chép lên #23) | P3 |
| 28 | còn (chép lên #24) | P3 |
| 29 | còn (chép lên #25) | P3 |
| 30 | còn (chép lên #26) | P3 |
| 31 | còn (chép lên #27) | P3 |
| 32 | còn (chép lên #28) | P3 |
| 33 | còn (chép lên #29) | P3 |
| 34 | còn (chép lên #30) | P3 |
| 35 | còn (chép lên #31) | P3 |
| 36 | còn (chép lên #32) | P3 |
| 37 | còn (chép lên #33) | P3 |
| 38 | còn (chép lên #34) | P3 |
| 39 | còn (chép lên #35) | P3 |
| 40 | còn một phần (chép lên #36) | P3 |
| 41 | còn một phần (chép lên #37) | P3 |

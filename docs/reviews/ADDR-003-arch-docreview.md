# Doc review — ADDR-003-arch: kiến trúc phần code WP-19 (`W19-1`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/address/ADDR-003-arch.md` tại `f79e369` (nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`) |
| Ngày · vòng | 11/12/2026 · vòng 3 (kiểm nhanh lượt đồng bộ as-built N217, `D-464…D-483`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | **Vòng này:** mọi dòng +/− của `git diff --word-diff 4d701fc HEAD -- docs/features/address/ADDR-003-arch.md` (hunk :13, :26, :45, :70-87, :105-140, :214, :285-337, :373-377, :424), đối chiếu với các hunk SRS tương ứng (xem [`ADDR-003-docreview.md`](./ADDR-003-docreview.md)). **Vòng 1:** toàn văn 1–424 |
| Máy | `check-feature-doc.ps1` không áp (tệp `-arch`). Diff không đổi khối Mermaid |

Kết quả vòng 3: **0 P1, 0 P2, 2 P3**. Verdict `DOC-OK`.

- Mọi `file:dòng` mới của arch mà lượt này mở đều **đúng** (arch chính xác hơn SRS về số dòng — lệch SRS ghi ở `ADDR-003-docreview.md` #1–#3).
- Hành vi mô tả ở §3.2, §5.1 bước 4/7/8, §5.3, §5.4, §5.5, §6.1 khớp code và khớp SRS §3.1/§6.1–§6.3/§9/§10.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | (a) Hai bề mặt HTTP §3.2 ↔ bảng §3.2 ↔ §6.1 ↔ §8: `normalize` chỉ `/api/app`, v1 8 route, 0 route v1 cần header. (b) `0308`/`0103` §5.3 ↔ §6.1 dòng confirm: cùng `D-474`. (c) `CanNhapSoNhaDuong` §3.1 ↔ §5.1 bước 8 ↔ §5.3 ↔ §8: cùng hàm `ThieuSoNhaKhiChuanHoaTaiCho`. (d) `MappingImportId` dòng soát lại §5.1 câu cuối ↔ §5.5: cùng `D-476`. (e) Side quyền §3.2 (cột Side "tenant") ↔ §3.3 (`Both`) | 1 P3 (#1) |
| D2 chéo tài liệu / code / D-xx | graph: `codegraph_explore "AddressNormalizationContracts.cs ConfirmAddressReviewDto ReviewWardDto AddressReviewDto ImportUnitMappingsDto NormalizeAddressDto"` ⇒ `:55-114`, `:67-87`, `:135-155`, `:158-178`, `:210-250`, `:260`, `:289-290`, `:371` **đúng**. graph: `codegraph_explore "UnitMappingResolver PhanGiai ViTriNhomDuocChon ChonDichAsync DungTuSoAsync"` ⇒ `DungTuSoAsync` :556-564 (gọi ở :106, :143, :341 — `Grep`), `ViTriNhomDuocChon` dùng ở `AddressReviewService.cs:318`, guard `0312` :321-324 và :342-345, `Strict` trên dòng kết thúc ⇒ `0302` (:582-586) **đúng**. graph: `codegraph_explore "AddressNormalizationController ThieuSoNhaKhiChuanHoaTaiCho GanKetQuaHaiCapAsync XaChonDuoc DungDtoAsync"` ⇒ `GanKetQuaHaiCapAsync` :208-270, `ThieuSoNhaKhiChuanHoaTaiCho` :196-197 gọi ở :217, `GetWardsAsync`/`XaChonDuoc` :126-154, `DungDtoAsync` :432-491, `ConfirmAsync` :164, 174-184 **đúng**. `Read` controller: `[Route]` :18, `[Authorize]` :19, 8 action :27-109, chỉ gọi `IAddressNormalizationAppService`. `Grep`: `AddressNormalizationAppService.cs:27` `[Authorize]` trần, :39 `IAddressIdempotencyKeyAccessor`, `virtual` ở `NormalizeAsync` :77, `ConfirmAsync` :128, `RejectAsync` :132, `ImportUnitMappingsAsync` :142 (đọc không `virtual`) ⇒ khớp `D-475`; provider :189-196; `UnitMappingImporter.KiemDichAsync` :130; `AddressRenormalizeJob.cs:371-381` truyền `phanGiai.MappingImportId`, `KetQuaKhac` :511-530 nhánh lô :520 | 0 phát hiện |
| D3 cơ chế thực thi | `D-471` test reflection (SRS TC-55, `AddressNormalizationV1SurfaceTests.cs:45`); `D-474` TC-23 ép đua; `D-483` `D483-NC-1…3` đỏ → xanh (`docs/tests/ADDR-003-testplan.md:84-86`) | 0 phát hiện |
| D4 SQL chạy được | Phần đổi không có khối `sql` | chưa chạy (không có khối `sql` mới) |
| D5 test/probe/tệp có thật | Tệp được nhắc mới (`AddressNormalizationController.cs`, `AddressReviewService.cs`, `AddressNormalizer.cs`, `UnitMappingImporter.cs`, `eCommercePermissionDefinitionProvider.cs`) đều có, dòng đã mở như D2. Migration `20261211032958_Add_Addr003_ChuanHoaDiaChi` (S2 `63fc840` — `git cat-file` ✅) | 0 phát hiện |
| D6 nhãn tin cậy | Đoạn mở đầu + §11 ghi rõ cách đọc `file:dòng` (graph + `Read`/`Grep`) và phần chưa đối chiếu (FE `W19-3`) | 0 phát hiện |
| D7 14 quy tắc | #4/#5 chống trùng §6.1: v1 confirm/reject không header, dựa unique khoá quyết định — có ghi tên khoá. #3 guard sai: `0105` "trước mọi ghi, 0 dòng ledger". §6.1 dòng confirm thiếu hai mã có thể trả | 1 P3 (#2) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §3.2 bảng method, cột "Side" ↔ §3.3 | Cột Side vẫn ghi `tenant` cho `NormalizeAsync` và 5 method review, trong khi §3.3 nay ghi side quyền `Both` (as-built, khớp SRS §9). Hai chữ "Side" khác nghĩa (dữ liệu vs quyền) mà không nói | Đổi tiêu đề cột §3.2 thành "Ngữ cảnh dữ liệu", hoặc ghi `Both` + "dữ liệu tenant" |
| 2 | P3 | §6.1 dòng `POST confirm` / `reject`, cột mã lỗi | Liệt kê `0103, 0308, 0309, 0312, 0105` nhưng thiếu `0101` (không đọc được `Address` nguồn — chính §5.3 nói `TrangThaiDiaChiNguon = null` ⇒ `ConfirmAsync` `0101`) và `0006` (đích đóng ở cửa ghi cuối, SRS §12) | Thêm `0101` (404), `0006` (400) |

## Không kiểm được

- Chỉ kiểm các dòng đổi; phần không đổi giữ kết quả vòng 1/2.
- Không in route `/api/app/address-normalization/candidates/{reviewLedgerId}` bằng `tools/route-check.ps1` — §3.2 khẳng định theo `ConventionalRouteBuilder` của ABP và tự ghi "in route thật trước khi dựa vào".
- Không mở `AddressDbContextModelCreatingExtensions.cs:392` và migration `:216` (index `IX_AddrUnitMappings_ImportId` do EF sinh theo FK — không có `HasDatabaseName` tường minh để `Grep`); tên index đã được TC-17 đo (`PostgreSqlAddressNormalizationSchemaTests.cs:328`).
- Không mở `AddressNormalizationLedgerEntry.GhiSoatLai` (vế "rỗng ⇒ L" của `D-476`).

## Vòng trước (vòng 2, 11/12/2026)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

Vòng 2: 0 P1, 0 P2, 0 P3 còn mở (`DOC-OK`) — đã đóng cả 2 P2 + 5 P3 của vòng 1 (namespace Messaging, phân loại "nguồn thô", UoW/`23505`, CHECK `_Level/_FromCode/_ToCode`, `DependsOn`, thứ tự `Level`, `SaveChangesAsync`).

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| — | không có phát hiện mở để theo dõi | — |

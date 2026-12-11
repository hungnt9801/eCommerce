# Doc review — «LOY-001» «Điểm thưởng»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/loyalty/loy-001-diem-thuong.md` (header vẫn v0.8 — bản sửa theo DOCREV vòng 4, chưa commit) |
| Ngày · vòng | 12/12/2026 · vòng 5 — **kiểm nhanh** (chỉ mục đã đổi: §1, §5.2, §6.1, §7.0, §7.1, §11, §15.1, §15.2, bảng "Đối chiếu mô hình Nhanh"; mục không đổi giữ kết luận vòng 4) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `git diff -U0` (10 hunk: dòng 133–134, 336, 414, 458, 476, 482, 634, 883, 897, 943) + đọc nguyên văn dòng 121–140, 326–340, 393–417, 444–497, 625–643, 770–777, 834–943; `docs/nhanh/decisions.md` dòng 182 (`D-168`) |
| Máy | `check-feature-doc.ps1 -Path docs/features/loyalty/loy-001-diem-thuong.md -WP14` → exit 0 (KET QUA: DAT; 16/16 heading, 24/24 BR có test, mục đối chiếu Nhanh ở dòng 925); `npm --prefix tools run check:mermaid` → 215 khối, **0** lỗi |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đối chiếu chéo các câu đổi: §5.2 hàng 4 (dòng 336) ⇔ §11 (dòng 634) ⇔ §7.1 hàng `Pos` (dòng 482) ⇔ §14 `TC-49`/`TC-52`/`TC-53` (dòng 773/776/777) ⇔ §14.3 DoD (dòng 836/839/845) ⇔ §15.1 Q12 (dòng 883) ⇔ §15.2 `G9` (dòng 897) ⇔ bảng đối chiếu hàng `D-168` (dòng 943); đếm hàng bảng "NHẬN VÀO" §7.1 (dòng 480–486) | 0 phát hiện — 5 unique có `TenantId` ở §5.2 = 5 ở §11, mọi chỗ trích `PosDtos.cs` dùng cùng bộ `:119,:122,:312`; bảng §7.1 đúng **7** hàng |
| D2 chéo tài liệu / code / D-xx | `graph: codegraph_explore "PosDtos.cs CreateRetailBillDto PointsUsed PointsEarned CreateRetailReturnDto PointsReversed"` → `CreateRetailBillDto` ở `PosDtos.cs:98`, `PointsUsed` :119, `PointsEarned` :122; `graph: codegraph_explore "RetailReturnDto PointsReversed CreateRetailReturnDto"` → `RetailReturnDto` :264 (DTO đọc), `CreateRetailReturnDto` :303, `PointsReversed` :312 nằm trong `CreateRetailReturnDto`; `Grep PointsReversed\|PointsUsed\|PointsEarned` trên `PosDtos.cs` xác nhận lại: 33/35 (`RetailBillDto`), 119/122, 285 (`RetailReturnDto`), 312; đọc `D-168` (`decisions.md`:182) nguyên văn | 1 phát hiện (#2 — `D-168` (3) còn trích `:35`/`:285` là DTO đọc; tài liệu đã đúng) |
| D3 cơ chế thực thi | `D-168` (4) unique `(TenantId, RetailBillId) WHERE RetailBillId IS NOT NULL` `NULLS NOT DISTINCT` nay có trong danh sách **bắt buộc** §11 (sinh bằng SQL thô trong migration tạo bảng) + DoD §14.3 dòng 845 "`NULLS NOT DISTINCT` chạy được trên PostgreSQL thật" | 0 phát hiện mới (xem "Không kiểm được" về TC đích danh cho từng unique) |
| D4 SQL chạy được | các hunk đổi không thêm code fence; tài liệu vẫn chỉ có 5 `mermaid` + 1 `csharp` skeleton | 0 phát hiện (không có khối sql) |
| D5 test/probe/tệp có thật | mở đúng dòng `PosDtos.cs` 119/122/312 (qua đồ thị + Grep); `TC-52`/`TC-53` có trong §14.1 (dòng 776–777); module `Loyalty` vẫn **kế hoạch** | 0 phát hiện |
| D6 nhãn tin cậy | các hunk đổi không thêm ✅ mới; `G9` (dòng 897) ✅ "Đã quyết `D-168`" là nhãn quyết định, không phải số đo | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | mục "Đối chiếu mô hình Nhanh" (dòng 925) hàng `D-168` đã đổi trích dẫn theo thân; mermaid 0 lỗi; §15.4 lịch sử thay đổi (dòng 910–921) | 1 phát hiện (#1 — §15.4/header chưa ghi đợt sửa này) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §15.4 dòng 921 · header dòng 11 | Đợt sửa này (§11 thêm 2 unique `OrderId`/`RetailBillId`, §7.1 "6"→"7", 8 chỗ trích `PosDtos.cs`) **không** có dòng lịch sử; header và §15.4 vẫn dừng ở v0.8 — bằng chứng: `git diff -U0` không có hunk ở dòng 11 hay 910–922. | Thêm dòng v0.9 (hoặc ghi bổ sung v0.8) "đóng DOCREV vòng 4: P2 #1 §11, P3 #2 §7.1, P3 #3 `PosDtos.cs:119,122,312`" và nâng header. |
| 2 | P3 | bảng "Đối chiếu" hàng `D-168` dòng 943 ↔ `decisions.md`:182 (`D-168` (3)) | Tài liệu nay trích đúng `PosDtos.cs:119,122,312` (DTO đầu vào), nhưng `D-168` (3) vẫn ghi "`CreateRetailBillDto.PointsEarned`/`PointsUsed` (`PosDtos.cs:35,122`) và `CreateRetailReturnDto.PointsReversed` (`:285`)" — `:35` là `RetailBillDto.PointsEarned`, `:285` là `RetailReturnDto.PointsReversed` (DTO **đọc**). Hai nguồn lệch số dòng; người làm CR POS đọc `D-168` sẽ mở nhầm DTO đọc. | Ghi một câu ở hàng `D-168` của bảng đối chiếu: "`D-168` (3) trích `:35`/`:285` là DTO đọc; DTO đầu vào là `:119`/`:122`/`:312` (đã kiểm 12/12/2026)"; ORCH/DEC cân nhắc thêm chú thích vào dòng `D-168` (đang `TẠM CHỐT`). |

## Không kiểm được

- **D4:** tài liệu **không có** khối `sql`/`powershell`/`bash` ⇒ không có câu SQL để chạy `psql BEGIN…ROLLBACK`; 5 unique index + trigger `LoyLedgerEntries_AppendOnly` + `CHECK`/`EXCLUDE` **chưa chạy** (module `Loyalty` chưa có trong code).
- **D3 (ghi nhận, ngoài mục đổi):** §11 hàng "Kiểm chứng" (dòng 640) yêu cầu test chèn trùng khi `TenantId IS NULL`, nhưng §14 không gán mã TC đích danh cho từng unique (kể cả `RetailBillId`/`OrderId`); DoD dòng 845 phủ chung. Mục §14 không đổi ở vòng này ⇒ giữ kết luận vòng 4, không lập phát hiện.
- **D5 (một phần):** module `Loyalty` **chưa tồn tại** ⇒ `TC-49`/`TC-52`/`TC-53`, unique index, trigger là **kế hoạch**; không mở lại `RetailBillAppService.cs:262-268,323-329` / `RetailReturnAppService.cs:183-188` (trích dẫn không đổi, đã kiểm vòng 3–4).

## Vòng trước

> Cột 2 là "Trạng thái" (không phải "Mức") để `check-agent-artifact.ps1` không đếm trùng.

### Vòng 4 (24/11/2026, `DOC-OK`) — đã đóng cả 3

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | **đã đóng** — §11 dòng 634 nay liệt kê **5** unique có `TenantId` "khớp §5.2": thêm `LoyRedemptions(TenantId, OrderId) WHERE OrderId IS NOT NULL` (Sales) và `LoyRedemptions(TenantId, RetailBillId) WHERE RetailBillId IS NOT NULL` (POS — `D-168` (4)), cùng mệnh đề `NULLS NOT DISTINCT` bắt buộc; §5.2 hàng 4 (dòng 336) nay ghi `NULLS NOT DISTINCT` cho **cả** `OrderId` và `RetailBillId`; khớp `D-168` (4) | P2 |
| 2 | **đã đóng** — §7.1 dòng 476 "(**7** biên vào …)", bảng dòng 480–486 đúng 7 hàng | P3 |
| 3 | **đã đóng** — 8 chỗ trích đổi sang `PosDtos.cs:119` `PointsUsed`, `:122` `PointsEarned` (`CreateRetailBillDto`), `:312` `PointsReversed` (`CreateRetailReturnDto`) ở §1 3b/A6, §6.1, §7.0, §7.1, Q12, `G9`, bảng đối chiếu; khớp code (đồ thị + Grep). Vết còn: `D-168` vẫn trích số cũ ⇒ phát hiện #2 mới | P3 |

### Vòng 3 (24/11/2026, `DOC-CHANGES`) — đã đóng cả 3

| # vòng 3 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | **đã đóng (trong tài liệu v0.8)** — POS bán/huỷ/trả đi **cổng** `ILoyaltyEarnGateway` cùng UoW, `modules/Pos/**` **0** lời gọi `ICustomerLedger`; §8.1 #2/#12 ghi POS là một nguồn; §14 thêm `TC-52`/`TC-53` + mở rộng `TC-49`; Q12 ⇒ `Closed (D-168)`; §15.2 `G9` | P1 |
| 2 | **đã đóng** — `D-167` (`decisions.md`:181) đã cập nhật 24/11/2026: thêm `noGiam` (8 tham số `GhiNhanDaoDiemTraHangAsync`), trạng thái giữ `TẠM CHỐT` | P2 |
| 3 | **đã đóng** — §10 tách `balance` = `Customer.Points` ("điểm tích luỹ") với "số dư khả dụng" = `preview.maxRedeemable` | P2 |

### Vòng 2 (24/11/2026) — lịch sử

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | **đã đóng (trong tài liệu)** — cổng 8 tham số có `noGiam`; Loyalty chuyển nguyên xuống `ICustomerLedger.GhiNhanTraHangAsync`; "đã viết trong SAL-006" đổi thành CR chéo bắt buộc | P1 |
| 2 | **đã đóng** (qua #1/#3 vòng 3) — "số dư khả dụng" và `pointsFromLots == Customer.Points` mọi thời điểm | P2 |
| 3–8 | **đã đóng ở v0.8** — Basic Flow 6 tham số; `StockLedger` 260–262; `0015` đủ 3 điều kiện; `KeyPrefix` 222/237; §9 19 nhóm; `Forbidden` 219–222 | P3 |

### Vòng 1 — lịch sử

> **Vòng 1:** 9 mục; #1–#6 đã đóng ở v0.5, #7–#9 chuyển thành #6–#8 vòng 2 và đã đóng ở v0.8.

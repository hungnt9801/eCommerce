# TẠM DUYỆT (DEC, uỷ quyền D-115) — chưa phải biên bản duyệt của người; không merge `main`

> **Đợt B của WP-14 (GĐ3)** · ngày 24/11/2026 · phiên `N55` · hàng `P-13` (`duyet-dec`) · quyết định [D-169](nhanh/decisions.md).
> Căn cứ: [hồ sơ uỷ quyền](agents/uy-quyen-chu-du-an.md) §2 M2 + M4 + §2.1 (danh sách đỏ), `D-115`, `D-71`. Đầu vào: [nháp biên bản đợt B](agents/nhap-bien-ban-gd3-b.md) (N54).
>
> - "Tạm duyệt" chỉ cho phép **code trên nhánh WP**, và chỉ khi các điều kiện "trước WP code" của dòng đó đã đạt.
> - Tạm duyệt áp cho bản đầu tiên **sau khi sửa** mà DOCREV kiểm nhanh ra `DOC-OK` và đóng đúng các P2 đã nêu.
> - DOCREV ra `DOC-CHANGES`, hoặc tài liệu đổi mà không qua DOCREV ⇒ tạm duyệt của dòng đó **tự mất hiệu lực**.
> - Merge `main` vẫn cần biên bản **người ký** `docs/bien-ban-duyet-gd3-b-<ngày>.md` (`implementation-plan.md` §A.5).
> - Cổng máy "merge `main` khi biên bản chưa ký ⇒ đỏ" (`D-115` ⑤) **chưa có** — OPS phải dựng trước khi code dựa trên tạm duyệt chạm `main`.
> - Kế toán (= chủ dự án, `R3-3`) **duyệt lô M4 trước release** cho mọi phần chạm tiền/VAT — yêu cầu này **không** biến tài liệu thành "chưa".
> - Xem lại từng dòng ở [hàng đợi xem lại](agents/hang-doi-xem-lai.md) (D-169).

| # | MÃ | Tài liệu | DOCREV | Kết luận DEC | Lý do | Điều kiện (trước WP code / trước release) | Người review bắt buộc còn thiếu |
|---|---|---|---|---|---|---|---|
| 1 | PRO-001 | [pro-001](features/promotions/pro-001-voucher-coupon.md) | [DOC-OK vòng 5](reviews/PRO-001-docreview.md) · 0 P1 · 1 P2 (#29) · 1 P3 (#30) | **Tạm duyệt** — điều kiện (a)(b) của `D-169` **đã đạt** 27/11/2026 (N99/W25-0): P2 #20 đóng; `DOC-OK` vòng 5, 0 P1; `D-295` trần thử 5; `D-296` `0109` theo as-built | Ngoài danh sách đỏ (§2.1 "tạm duyệt được"); `DOC-OK` 0 P1 | Trước WP code: (a) BA sửa **P2 #20** đúng hướng DEC chốt — bước 7 / `BR-04` / §5.2 (:385) ghi "`MaxUsagePerCustomer = NULL` ⇒ **không có trần theo khách**; vẫn cấp `UsageSequence` = số nhỏ nhất chưa bị lượt còn hiệu lực giữ trong `[1, ∞)` (lượt `Released` nhả số), giữ index `(TenantId, PromotionId, CustomerId, UsageSequence)` làm lưới, `23505` do đua ⇒ thử lại số kế tiếp có trần; **cấm** gán `1` cho mọi lượt"; thêm TC "cùng khách, `MaxUsagePerCustomer = NULL`, giữ 3 lượt ⇒ cả 3 thành công, 0 `0104`". Hướng khác (bỏ cấp số / cột nullable / đổi `CHECK`) ⇒ phải có `D-xx` thay thế. (b) DOCREV kiểm nhanh bản sau sửa ⇒ `DOC-OK` (0 P1, đóng #20). P3 (#21–#25, #12) sửa **cùng WP code**. M4 **trước release**: `D-143`, `D-148`, `D-149`, `D-152`, `D-158`. P10: **không** `[AllowAnonymous]` (`D-146`) — phát sinh sau ⇒ ngoài tạm duyệt. Q2/Q6/Q7/Q9/Q11 theo mốc "trước WP code / trước release" (nháp §3.1) | **Kiến trúc trưởng** · **kế toán** · BA |
| 2 | PRO-002 | [pro-002](features/promotions/pro-002-cay-dieu-kien-engine-khuyen-mai.md) | [DOC-OK vòng 4](reviews/PRO-002-docreview.md) · 0 P1 · 0 P2 · 2 P3 | **Tạm duyệt có điều kiện** | Ngoài danh sách đỏ; điều kiện §2.1 "(sau P3)" **đã đạt** nhờ `D-152`/`D-155`/`D-158`/`D-160`; **kiến trúc engine được DEC xác nhận ở mức thiết kế** (xem §2) | 2 P3 (#1 DoD 54⇒55; #2 trích số dòng cũ ở delta `pro-001` :467/:469) sửa **cùng WP code**. **Q8** chỉ chặn nhánh code điều kiện địa chỉ — GHTK chưa xác minh 2 cấp (R3-1) ⇒ **không** code bằng suy đoán. Q1/Q2/Q5/Q9/Q26/Q28/Q29 theo mốc "trước WP code / `migrations add` / release" (nháp §3.1). M4 **trước release**: `D-158`, `D-160`, `D-161`, `D-162`, `D-163` + phần flash `D-156` | **Kiến trúc trưởng** · BA · **kế toán** |
| 3 | LOY-001 | [loy-001](features/loyalty/loy-001-diem-thuong.md) | [DOC-OK vòng 5](reviews/LOY-001-docreview.md) · 0 P1 · 0 P2 · 2 P3 → vòng 7 `DOC-OK` (v0.10) | **Tạm duyệt có điều kiện** · gia hạn sang v0.10 ([D-495](nhanh/decisions.md)) — đường mở khoá của `D-169` **đã đạt** 12/12/2026 (N221/`W31-0`, [D-489](nhanh/decisions.md)): người duyệt P13 (hàng 👤 `W31-0n`, commit `a462390`); BA đóng P2 §11; DOCREV vòng 5 `DOC-OK` 0 P1/0 P2. Bản gắn: bản `DOC-OK` vòng 5 trên `HEAD 3da19e7` + commit đóng `W31-0` của nhánh `feat/gd3-wp31-diem-thuong` (SHA ghi ở handover N221) | Đỏ có điều kiện (§2.1) — điều kiện "chốt P13 được người duyệt" **đã đạt**; M2/`D-115`; `D-424` (người) định đường `W31-0n` → BA → DOCREV → DEC | **Trước WP code: đã đạt** — `migrations add` bảng `Loy*` được (P2 §11 đã đóng: 5 unique `NULLS NOT DISTINCT`); áp DB theo V3/`D-75`. 2 P3 vòng 5 (#1 ô dòng 11 + dòng lịch sử v0.9 ở §15.4; #2 một câu ở hàng `D-168` bảng đối chiếu, xem `D-489` ①(3)) sửa **cùng WP code**, chỉ trong các hunk đó. **Trước release:** M4 kế toán `D-164…D-168`; Setting P1 `LOY-001-Q6` (trống = luôn cần duyệt); P13 `Q3/Q4/Q5` `reviewBefore = release`; CR POS `D-168` merge trước/cùng migration Loyalty đầu tiên. ARCH tạm duyệt `D-495` (mục 5) | Kiến trúc trưởng · **kế toán** (P13 chủ dự án **đã duyệt** 12/12/2026) |

## 1. Tóm tắt

- Tạm duyệt có điều kiện: **3/3** (`PRO-001`, `PRO-002`; `LOY-001` từ 12/12/2026 theo [D-489](nhanh/decisions.md) — điều kiện release: M4 kế toán, Setting P1, P13 `Q3/Q4/Q5`, CR POS). Chưa: **0/3**.
- **0/3** có chữ ký người. Lùi: xoá tệp này + một dòng `D-xx (thay thế D-169)`; riêng `LOY-001`: dòng `D-xx (thay thế D-489)` + trả dòng #3 về "Chưa".
- Không dòng nào của 3 tài liệu thuộc **vùng cấm §6** (không `[AllowAnonymous]`, không secret, không NCC/API production, không dữ liệu thật).

## 2. Xác nhận kiến trúc engine điều kiện (`PRO-002`) — DEC, phương án (a)

WP-14 bước ④ đòi "review kiến trúc cho engine điều kiện". DEC **không** dựng bước review riêng chặn tạm duyệt; xác nhận kiến trúc **ở mức thiết kế** vì engine **chưa có trong code** (`codegraph_explore` không thấy `PromotionEvaluationService`/`EvaluateAsync`/`PromotionRuleContext`), việc DOCREV D1–D7 đã soát thiết kế (0 P1 / 0 P2) và `D-151…D-163` đã chốt từng cơ chế. Các vế đã đối chiếu:

| # | Vế kiến trúc | Căn cứ |
|---|---|---|
| i | Cây điều kiện bất biến từ `Approved`; `SaveTreeAsync` chỉ `Draft`; `TreeVersion` đóng băng; unique một gốc/promotion; không trigger DB v1 | `D-159`, Q2 |
| ii | `evaluate` **chỉ đọc** — không `IIdempotencyGuard`, không khoá; mọi **ghi** qua `ReserveAsync`/`CommitAsync` | `D-159` (đính chính CR-7 của `D-151`) |
| iii | Ghép tham lam: mã trước rồi `Priority DESC, Id`; nhận khi cả cái đã nhận `IsCumulative = true`; lý do loại `SupersededByVoucher = 8` / `ExcludedByNonCumulative = 10` (cuối enum); tiền → trần | `D-160`, `D-158` |
| iv | Ngân sách `MaxNodes = 64`, `MaxDepth = 8`, `LeafVisitBudget = 512`; vi phạm ⇒ `0001`; giá trị giữ đề xuất, đo lại khi có dữ liệu | Q1 (người kiến trúc) |
| v | Unique một lượt voucher/đơn + một lượt tự động/đơn, `NULLS NOT DISTINCT` | `D-157` |
| vi | Mọi phép tiền qua `Money`, phân bổ qua `MoneyAllocator.PhanBo` (9 caller ở `Pricing/TinhTienDon.cs`) | `D-155` |
| vii | Fail-closed: `CustomerId` NULL ⇒ lá `CustomerGroup`/`FirstOrderOnly` = `false`; tự động có trần/khách + vãng lai ⇒ bỏ qua `CustomerRequired = 11`; "đơn đầu" đếm cả đơn huỷ/trả | `D-162`, `D-161`, `D-163` |

Bản review kiến trúc do **người** viết (nếu chủ dự án muốn) là phần của **biên bản người ký** trước merge `main` — **không** phải điều kiện của tạm duyệt.

## 3. Tạm duyệt tài liệu ARCH của `PRO-002` — hàng `W24-1` (phiên `N93`, 27/11/2026) · [D-277](nhanh/decisions.md)

| # | MÃ | Tài liệu | DOCREV | Kết luận DEC | Lý do | Điều kiện (trước release) | Người review bắt buộc còn thiếu |
|---|---|---|---|---|---|---|---|
| 1 | PRO-002 (ARCH) | [PRO-002-arch](features/promotions/PRO-002-arch.md) v0.3 | [DOC-OK vòng 3](reviews/PRO-002-arch-docreview.md) · 0 P1 · 0 P2 · 1 P3 | **Tạm duyệt (M2)** — chỉ để code **F3 trên nhánh WP** | Ngoài danh sách đỏ §2.1; điều kiện "(sau P3)" của dòng `PRO-002` **đã đạt** ở `D-169` (3) | P3 còn lại (thu hẹp allowlist test `eCommerce.Messaging.EventCoverage` + nêu tên test) sửa **cùng `W24-2`**; **5 `docDeviation` D1–D5** giữ theo SRS/ARCH, BA ghi rõ ở `W24-2`; **D6** guard `CheckoutInput.OrderDiscount ≠ 0 ⇒ NÉM` (`D-143` (2)) **bắt buộc** `W24-2`; **Q8/AQ10** (`D-282`) vẫn **chuyển người** (R3-1, GHTK) — **không** chặn WP. M4 **trước release**: `D-158`, `D-160`, `D-161`, `D-162`, `D-163` + phần flash `D-156` | **Kiến trúc trưởng** · BA · **kế toán** (trước release) |

## 4. Tạm duyệt tài liệu ARCH của `PRO-001` — hàng `W25-1` (phiên `N100`, 27/11/2026) · [D-297](nhanh/decisions.md)

| # | MÃ | Tài liệu | DOCREV | Kết luận DEC | Lý do | Điều kiện (trước release) | Người review bắt buộc còn thiếu |
|---|---|---|---|---|---|---|---|
| 1 | PRO-001 (ARCH) | [PRO-001-arch](features/promotions/PRO-001-arch.md) v0.3 | [DOC-OK vòng 2](reviews/PRO-001-arch-docreview.md) · 0 P1 · 0 P2 · 1 P3 | **Tạm duyệt (M2)** — chỉ để code **F3 trên nhánh WP** | Ngoài danh sách đỏ §2.1; `D-297`: DOCREV **`DOC-OK` 0 P1** trên bản chốt sau `D-298`…`D-302` (đã đạt) | P3 còn lại ("14 dòng map" §1.2/§7.6 — sửa thành "map đủ `0101…0119` trừ `0109`/`0113`") chỉnh **cùng `W25-2`**; **`D13` docDeviation**: `ba` ở `W25-2` cập nhật SRS §6.1 `ReserveVoucherDto`/`CommitVoucherDto` theo `D-298`/`D-302`; **`D-300`** migration `Add_Voucher_Status_Check` do **`PRO-002` sở hữu** (chủ migration); **`D-299`** `AbpAuditLogActions.Parameters` chưa đo ⇒ `W25-4` test integration (rỗng thì mở lại); M4 **trước release**: `D-143`, `D-148`, `D-149`, `D-152`, `D-158` + lô `D-297`…`D-302` | **Kiến trúc trưởng** · BA · **kế toán** (trước release) |

## 5. Tạm duyệt tài liệu ARCH của `LOY-001` — hàng `W31-1` (phiên `N222`, 12/12/2026) · [D-495](nhanh/decisions.md)

| # | MÃ | Tài liệu | DOCREV | Kết luận DEC | Lý do | Điều kiện (trước release) | Người review bắt buộc còn thiếu |
|---|---|---|---|---|---|---|---|
| 1 | LOY-001 (ARCH) | [LOY-001-arch](features/loyalty/LOY-001-arch.md) lượt sửa 2 (bản gắn: commit `bd42aa8`) | [DOC-OK vòng 7](reviews/LOY-001-docreview.md) · 0 P1 · 1 P2 · 6 P3 | **Tạm duyệt có điều kiện (M2)** — chỉ để code **F3 trên nhánh WP** | `LOY-001` đỏ có điều kiện §2.1, điều kiện P13 đã đạt (`D-489`); thay đổi liên module đều additive (`ICustomerLedger` thêm method, probe chỉ đọc), không phá huỷ contract | P2 #1 thi công theo `RetailReturnIds` (`D-495` (4)(a)); `arch` sửa chữ đầu `W31-2a`, chỉ các hunk của (4)(b); P3 #5/#6 cùng as-built S6 trước `W31-4`; trước release: M4 `D-164…D-168` (gồm tỉ lệ 1 điểm = 1.000 đ), Setting P1, seed P13 production, CR POS, nợ WP-30/WP-34/`Pos` | **Kiến trúc trưởng** · BA · **kế toán** (trước release) |

> Đây **không** phải biên bản duyệt của người: `main` vẫn cần biên bản **người ký**. Tạm duyệt mất hiệu lực nếu DOCREV ra `DOC-CHANGES` hoặc tài liệu đổi mà không qua DOCREV (`D-169` (1)).

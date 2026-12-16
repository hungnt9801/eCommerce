# Doc review — «LOY-001» «Điểm thưởng» (vòng 10, kiểm lại nhanh các điểm sửa của vòng 9: SRS v0.12 + `LOY-001-arch.md` theo `D-503`/`D-504`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | (1) `docs/features/loyalty/loy-001-diem-thuong.md` (header `v0.12 — 12/12/2026`; §15.4 dòng 945 ghi sửa theo docreview vòng 9); (2) `docs/features/loyalty/LOY-001-arch.md`. Phạm vi: đúng các điểm sửa của 3 P2 + P3 #4–#11 vòng 9, và tính nhất quán SRS ↔ arch ↔ `D-503`/`D-504` |
| Ngày · vòng | 12/12/2026 · vòng 10 (phiên N229, hàng `W31-4` vòng sửa REV) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | SRS nguyên văn dòng 223, 240, 374, 376, 432, 438, 447, 491, 523, 641, 646, 667, 668, 795, 945, 993 (+ `Grep` toàn tệp các mẫu `schema.sql`/`SQL thô`/`ngay trong migration`/`hôm nay`/`HasIndex`/`CreateIndex`/`:504`/`A2/A3`); arch dòng 33, 62, 236, 248, 260–269, 280–282, 391–392, 443 (+ `Grep` toàn tệp các mẫu trên); `decisions.md` dòng 531–532 (vòng 9) |
| Máy | `check-feature-doc.ps1 -Path docs/features/loyalty/loy-001-diem-thuong.md -WP14` → `KET QUA: DAT` · `npm --prefix tools run check:mermaid` → 215 khối, **0** lỗi · `pwsh -File tools/kiem-link-tai-lieu.ps1` → `PASS - 0 tham chieu chet` |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | SRS §11 dòng 646: nay tách rõ "**5 chỉ mục đầu** (trong `20261212003706`, as-built 3 bằng annotation + 2 SQL thô) … viết ngay trong migration tạo bảng" và "**Chỉ mục thứ 6** … migration **mới**, EF `HasIndex` + annotation NND, **không** SQL thô, **không** sửa `20261212003706`". Khớp dòng 641 (hàng Migration) và arch §4 dòng 248/260/269. `Grep "ngay trong migration"` còn ở §15.1 Q8 dòng 899: đó là quyết định lịch sử cho 5 index đầu, không trái. `0010`: dòng 438 có câu về `from` ở lưới 2, dòng 667 (§12) giữ `from` = trạng thái lô cũ cho lưới 1 — không trái | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | graph: dùng lại kết quả `codegraph_explore` của vòng 9 (`LoyaltyRedemptionWriter.RedeemTrongGiaoDichAsync …`, `BoLocViPhamRangBuocDb.OnExceptionAsync`) — code không đổi giữa hai vòng (`git status`: chỉ tài liệu đổi). `Read` các trích dẫn mới: `LoyaltyDbContextModelCreatingExtensions.cs:62-65` (`HasIndex(TenantId, CustomerId).IsUnique().HasAnnotation(NullsDistinctAnnotation, false)`, đúng khuôn SRS dòng 646 dẫn); `PostgreSqlSchemaFixture.cs:33-37` (đọc `Assets/schema.sql` rồi `ExecuteNonQueryAsync`); `schema.sql:5124-5126` (dòng `__EFMigrationsHistory` của `20261212003706_Added_Loyalty_Points`, tệp kết thúc ở migration này); `eCommerceDbContext.cs:514,517` (arch dòng 248, 33). Lệch còn lại: `D-503` ⑥ (vii) vẫn ghi NC "gỡ `HasIndex` unique ⇒ (iv)/(vi) đỏ", trái SRS `TC-57` dòng 795 + arch §4.1 dòng 281 (cả hai đã ghi NC đúng và nói rõ vì sao không dùng "gỡ `HasIndex`") ⇒ #1 (P3, theo chỉ dẫn ORCH: dòng `D-xx` TẠM CHỐT, tài liệu đã đúng) | 1 phát hiện (#1) |
| D3 cơ chế thực thi | NC `TC-57` mới (xoá `CreateIndex` khỏi migration 2 **và** sinh lại `schema.sql`): DB test không có index ⇒ (a) insert lần 2 thành công, tạo yêu cầu mới khác `Id` ⇒ đỏ; (c) đếm 126 ≠ 127 ⇒ đỏ. Cơ chế đỏ được. Bước sinh lại `schema.sql` có ở SRS §11 dòng 641, "Trạng thái triển khai" dòng 993, arch §4.1 dòng 281 (kèm kiểm chuỗi index + dòng `__EFMigrationsHistory`), arch R11 dòng 392 | 0 phát hiện |
| D4 SQL chạy được | Không có khối ```` ```sql ````. Vòng này không thêm câu SQL mới; câu `SELECT` kiểm trùng + DDL thử đã chạy ở vòng 9 (`BEGIN…ROLLBACK` trên `ecommerce-postgres`: 0 nhóm trùng, NND 126 → 127) | 0 phát hiện |
| D5 test/probe/tệp có thật | `PostgreSqlSchemaFixture.cs`, `Assets/schema.sql`, `RangBuocDbChuaAnhXaTests` (SRS dòng 641), `PostgreSqlSchemaTests`, `BoLocViPhamRangBuocDb` (SRS dòng 438) đều có thật; link checker 0 chết | 0 phát hiện |
| D6 nhãn tin cậy | "Hôm nay" ở SRS dòng 438/667 nay ghi "không có mã Loyalty — `403` `eCommerce:Db:0001` hoặc `500`, **chưa đo**" — nhãn đúng | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Mermaid 0 lỗi; ô bảng sửa không có `|` trần; §7.3 dòng 523 ghi tiêu chí so nội dung tường minh (`decimal.Compare(Amount) == 0` ∧ `Reason.Trim()` `Ordinal`) và nói rõ chỗ khác guard | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | `docs/nhanh/decisions.md` dòng 531 (`D-503` ⑥ (vii): "gỡ `HasIndex` unique ⇒ (iv)/(vi) đỏ") | Dòng `D-xx` (TẠM CHỐT) vẫn mô tả NC không đỏ được (DB test dựng từ `schema.sql`). SRS `TC-57` dòng 795 và arch §4.1 dòng 281 đã ghi NC đúng (xoá `CreateIndex` + sinh lại `schema.sql`), nên `qa` làm theo tài liệu feature sẽ đúng. Rủi ro còn lại: ai đọc `D-503` thay vì SRS sẽ làm NC sai. | ORCH/`decider` thêm một dòng `D-xx` đính chính ⑥ (vii) (không sửa dòng `D-503`), hoặc ghi chú trong testplan `W31-4` rằng NC theo SRS `TC-57` |

## Không kiểm được

- Cách sinh `schema.sql` mà arch §4.1 dòng 281 ghi (`dotnet ef migrations script`, "cùng khuôn lần trước"): vai chỉ đọc, không chạy lệnh sinh. Đầu tệp hiện có (`CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory"` … `COMMIT;`) giống đầu ra của `migrations script --idempotent`; tham số chính xác do `be` đối chiếu lần sinh trước.
- Hành vi HTTP thật hôm nay của `redeem` trùng `orderId`: tài liệu đã ghi "chưa đo"; vai không khởi động Host.

## Vòng trước

> Cột 2 là "Trạng thái" để `check-agent-artifact.ps1` không đếm trùng.

### Vòng 9 (12/12/2026, `DOC-CHANGES`, 0 P1 · 3 P2 · 8 P3)

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | **đã đóng** — SRS §11 dòng 646 tách 5 index cũ (as-built annotation/SQL thô, trong migration tạo bảng) và index thứ 6 (migration mới, EF `HasIndex` + annotation NND, không SQL thô, không sửa migration cũ); khớp dòng 641 + arch §4 | P2 |
| 2 | **đã đóng** — bước sinh lại `Assets/schema.sql` cùng commit: SRS §11 dòng 641, "Trạng thái triển khai" dòng 993, arch §4.1 dòng 281 (+ kiểm chuỗi index + dòng `__EFMigrationsHistory`), arch R9/R11 dòng 391–392 | P2 |
| 3 | **đã đóng** — NC `TC-57` = xoá `CreateIndex` + sinh lại `schema.sql` (SRS dòng 795, arch dòng 281); phần còn lệch ở `D-503` ⑥ (vii) ⇒ chép lên #1 dưới dạng P3 | P2 |
| 4 | **đã đóng** — SRS dòng 438/667: "hôm nay không có mã Loyalty — `403` `eCommerce:Db:0001` hoặc `500`, chưa đo" | P3 |
| 5 | **đã đóng** — SRS §6.2 dòng 447 thêm nguồn thứ hai `LoyaltyConsts.MaXungDotPayloadMessaging` (`D-504`) | P3 |
| 6 | **đã đóng** — SRS §6.2 dòng 432 thêm `adjust` (`LoyaltyAdjustmentWriter.cs:177-178`) | P3 |
| 7 | **đã đóng** — SRS §6.2 dòng 438: `from` ở lưới 2 có thể không xác định (arch §3.8 (c) 2) | P3 |
| 8 | **đã đóng** — SRS §7.3 dòng 523: tiêu chí `decimal.Compare` + `Reason.Trim()` `Ordinal`, nêu rõ khác guard (`LoyaltyAdjustmentWriter.cs:135`), cả hai nhánh 0 bút toán mới | P3 |
| 9 | **đã đóng** — arch §4 dòng 248: as-built `eCommerceDbContext.cs:517`, cạnh `ConfigurePromotions` `:514`; arch §1.1 dòng 33 ghi kèm số as-built | P3 |
| 10 | **đã đóng** — SRS dòng 223, 240, 374, 376 ghi "POS A2/A3 của arch §3.1 — §1 A6" | P3 |
| 11 | **đã đóng** — SRS §7.1 dòng 491 dùng `GhiNhanTraHangCoKetQuaAsync` ở cả đầu và cuối ô | P3 |

### Vòng 1–8 — lịch sử

> Vòng 8 (`DOC-OK`, 0 P1 · 1 P2 · 7 P3), vòng 7 (`DOC-OK`, 0 P1 · 1 P2 · 5 P3), vòng 6 (`DOC-CHANGES`, 4 P1 · 4 P2 · 8 P3), vòng 5 (`DOC-OK`), vòng 4 (`DOC-OK`), vòng 3 (`DOC-CHANGES`), vòng 2, vòng 1: chi tiết trong lịch sử git của tệp này.

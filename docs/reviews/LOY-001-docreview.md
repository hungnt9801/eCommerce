# Doc review — «LOY-001» «Điểm thưởng» (vòng 7, kiểm nhanh cuối: `LOY-001-arch.md` lượt sửa 2 + diff SRS v0.10)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | (1) `docs/features/loyalty/LOY-001-arch.md` (lượt sửa 2, 407 dòng, chưa commit) — xác nhận đóng phát hiện vòng 6; (2) `docs/features/loyalty/loy-001-diem-thuong.md` v0.10 — kiểm nhanh các hunk mới so với vòng 6, theo `D-494` (k)–(p) |
| Ngày · vòng | 12/12/2026 · vòng 7 (phiên N222, hàng `W31-1`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | arch dòng 1–407 (toàn văn); `git diff -U0` SRS (29 hunk so với `HEAD 6a63819`; 7 hunk **mới** so với vòng 6: dòng 225, 232, 437, 483, 766, 779–780, 842, 926, 953 + phần thêm trong ô 133–136 và hàng `approve` 408); SRS nguyên văn dòng 224–233, 436–437, 482–483, 765–766, 778–780, 840–842, 924–953; `decisions.md` dòng 522 (`D-494`) |
| Máy | `check-feature-doc.ps1 -Path docs/features/loyalty/loy-001-diem-thuong.md -WP14` → `KET QUA: DAT` (16/16 heading, 24/24 BR có test, mục đối chiếu ở dòng 930) · `npm --prefix tools run check:mermaid` → 215 khối, **0** lỗi · `pwsh -File tools/kiem-link-tai-lieu.ps1` → `PASS - 0 tham chieu chet` (575 tệp, 1.614 link, 3.688 đường dẫn backtick), exit 0 |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | arch §3.1 A1/A2/A3/B2 ↔ "quy tắc chung" (dòng 142–144) ↔ §5.2/§5.3 ↔ §9.1 S1–S6; SRS v0.10 các ô sửa ↔ arch §9.1 (S1 ↔ (k) bước 2/3b/`BR-003`; S2 ↔ (l) A2/§6.2 `0015`/§7.1; S3 ↔ (m) A6/`TC-53` (c)(g); S4 ↔ (n) §3 dòng 225/232, §6.1 `approve`, `TC-39` (c); S5 ↔ (o) `TC-52`/DoD `D-168`; S6 hoãn theo `D-494` (3)) | 0 mâu thuẫn hành vi; 1 phát hiện nhãn cũ (#2) |
| D2 chéo tài liệu / code / D-xx | `graph: codegraph_explore "StockReservationGateway class CustomerDirectory CustomerDtoTuEntity ConfigureCustomers NULLS NOT DISTINCT"` → `StockReservationGateway : IStockReservationGateway, ITransientDependency` (`StockReservationGateway.cs:11`, chú thích "không `[Authorize]`" `:9`); `CustomerDirectory : ICustomerDirectory, ITransientDependency` (`:28`, chú thích `:16-17`); `TimTheoIdAsync` `:39-44` → `ChuyenDto` `:90` → `CustomerDtoTuEntity.Tu` `:100-116` **không** gán `Points` — khớp arch §1.1 dòng 36 và §3.3 B. `CustomerLedger : ICustomerLedger, ITransientDependency` (`CustomerLedger.cs:21`, đã đọc ở vòng 6). `CustomerDtos.cs:36-59` có đủ các trường WP-07 arch liệt kê. `AreNullsDistinct(false)`: `Grep` tệp XML của gói `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 (`Directory.Packages.props:116`) → `NpgsqlIndexBuilderExtensions.AreNullsDistinct(IndexBuilder, bool)` có thật (`…PostgreSQL.xml:11657`); repo chưa dùng (chú thích cũ `CustomersDbContextModelCreatingExtensions.cs:87-88`, `Add_Addr002_CarrierSyncRuns.cs:88` nói "EF không diễn đạt được") — arch đã ghi "chưa có tiền lệ, BE kiểm migration sinh ra, không có ⇒ SQL thô". Bộ lọc + NND: chú thích `CustomersDbContextModelCreatingExtensions.cs:72-73` đúng như arch trích. `IVoucherRedemptionService.cs:12` `[RemoteService(IsEnabled = false)]` (đã đọc ở vòng 6). `IdempotencyModels.cs:106-109` (đã đọc ở vòng 6) | 1 phát hiện (#1) |
| D3 cơ chế thực thi | cổng không route: hiện thực `ITransientDependency` + `[RemoteService(IsEnabled=false)]` + test reflection mọi `IRemoteService` của `Loyalty.Application`/`Pos.Application` + route-check (§3.1 dòng 120–122); sổ khách luôn 1 lần: ca unit (a)–(d) dòng 143 + `TC-53` (e)(f)(g); NND: test `indnullsnotdistinct` 5 tên (dòng 233); `TC-52` nay quét mọi member `ICustomerLedger` (SRS dòng 779, DoD 842) | 0 phát hiện |
| D4 SQL chạy được | arch không có khối ```` ```sql ````; chạy lại trên container `ecommerce-postgres` (`docker exec … psql -c "BEGIN" … -c "ROLLBACK"`, bảng `TEMP`) biểu thức mới dòng 220: `EXCLUDE … WHERE ("IsActive" AND NOT "IsDeleted")` — rule đã xoá mềm **không** chặn rule mới chồng khung, hai rule hiệu lực chồng khung `TenantId NULL` ⇒ `ERROR: conflicting key value violates exclusion constraint` (đúng ý). Các biểu thức khác không đổi so với vòng 6 (đã chạy) | 0 phát hiện |
| D5 test/probe/tệp có thật | `Grep`/`Glob`: `20261125193330_Add_Addr002_CarrierSyncRuns.cs` có SQL thô NND dòng 88–93 (arch dẫn 87–93); `tools/route-check.ps1` có; link checker 0 chết | 0 phát hiện |
| D6 nhãn tin cậy | arch đánh dấu "theo docreview vòng 6, chưa đọc thân" cho `SaoChep :1227` và `IVoucherRedemptionService.cs:12` — đúng nhãn (DOCREV đã đọc cả hai ở vòng 6) | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | L6 tên khoá: arch §6.2 bảng 6 chuỗi đầy đủ; Mermaid 0 lỗi; ô bảng GFM có `|`: SRS hunk mới dùng `\|` (A6 dòng 134, `TC-53` dòng 780) — đúng cú pháp GFM (pipe thoát trong ô, cả trong code span, hiển thị `|`); arch dòng 130, 379 có `|` **không thoát** trong ô bảng; SRS dòng 229–230 (`|amount|`, có từ trước) cũng vậy; bảng "Đối chiếu" hàng `D-494` (dòng 953) | 4 phát hiện (#3, #4, #5, #6) |

### Kiểm nhanh diff SRS v0.10 (`D-494` (k)–(p))

| Hunk mới (dòng) | Mục `D-494` | Kết luận |
|---|---|---|
| 133 bước 2 + bước 3b; 136 `BR-003` | (k) | thêm "`diemTich <= 0` ⇒ 0 `Earn`, 0 lô, `GhiNhanBanHang…` vẫn gọi đúng 1 lần" — đúng phạm vi, khớp arch A1 |
| 780 `TC-53` (e) | (k) | đúng phạm vi |
| 134 A2; 437 §6.2 `0015`; 483 §7.1 hàng Sales | (l) | "no-op **phần điểm** … cổng vẫn gọi `GhiNhanTraHangCoKetQuaAsync(tienHangTra, 0, noGiam, nguon)`" — đúng phạm vi, khớp arch B2 |
| 780 `TC-53` (f) | (l) | đúng phạm vi |
| 134 A6; 780 `TC-53` (c) + (g) | (m) | `Reversal = −E_còn`, `E_còn = E − Σ\|AmountDelta\|`; "Σ lô = trạng thái trước hoá đơn khi không có kẹp `0`" — đúng phạm vi |
| 225 (câu đầu bảng §3); 232 (hàng 4); 408 (§6.1 `approve`); 766 `TC-39` (c) | (n) | đúng phạm vi |
| 779 `TC-52`; 842 DoD `D-168` | (o) | "bất kỳ member … gồm 2 method `…CoKetQuaAsync` … 0 field/tham số ctor" — đúng phạm vi, đóng #12 vòng 6 |
| 11 (`v0.10`); 926 (§15.4); 953 (hàng `D-494`) | (p) | đúng phạm vi; 53 TC / 24 BR giữ nguyên (script xác nhận 24/24) |

Kết luận: **0 hunk ngoài** (a)–(j) của `D-493` (đã qua vòng 6) và (k)–(p) của `D-494`. S6 (trích dẫn cũ) hoãn có chủ — không tính.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | arch §3.1 A2 dòng 130 ("`E_còn = E − Σ |AmountDelta|` của các `Reversal(ReferenceType = RetailReturn)` thuộc hoá đơn"); SRS A6 dòng 134, `TC-53` (g) | Dữ liệu để tính `E_còn` không với tới được theo đúng thiết kế: bút toán `Reversal` của phiếu trả POS có `ReferenceId = retailReturnId` (A3, unique `(…, RetailReturn, retailReturnId, Reversal)`), `LoyLedgerEntries` không có cột trỏ về hoá đơn (§4 dòng 216), `HuyDiemBanLeInput` (§3.2 #3) chỉ có `customerId, billId, tienHang, noGiam, nguon`, và B2 cấm `Loyalty` đọc bảng `Pos*`. BE `W31-2b` sẽ phải tự chọn: đọc bảng Pos (vi phạm B2), thêm cột (sau khi migration `W31-2a` đã chốt), hoặc đổi hợp đồng — không có đường nào trong tài liệu. | §3.1 A2 + §3.2 #3: thêm vào `HuyDiemBanLeInput` danh sách `IReadOnlyCollection<Guid> RetailReturnIds` (Pos tự đọc `PosRetailReturns` theo `RetailBillId` — dữ liệu của chính Pos); cổng cộng `|AmountDelta|` của các `Reversal(RetailReturn, id ∈ RetailReturnIds)`. 0 schema, 0 SRS-delta (SRS chỉ nói công thức). Thêm vào ca unit (d) dòng 143 |
| 2 | P3 | arch header dòng 4 ("SRS, v0.9"); §3.1 dòng 144 và §5.3 dòng 262 ("SRS-delta (không sửa SRS ở lượt này)"); §9.1 dòng 371–373 ("chờ lượt BA kế") | Sau `D-494` SRS đã là v0.10 và S1–S5 đã áp; các câu "chờ" nay lỗi thời (§8.2 #10 lại ghi "đã qua BA + DOCREV" như điều kiện release). | Cập nhật header v0.10; đổi §9.1 thành "S1–S5 đã áp ở SRS v0.10 (`D-494`), S6 hoãn — nợ có chủ BA trước `W31-4`"; bỏ ghi chú "SRS-delta chờ" ở dòng 144, 262 |
| 3 | P3 | arch §3.1 hàng A2 dòng 130 (`Σ |AmountDelta|`); §9.1 hàng S3 dòng 379 (`Σ|Reversal|`) | Dấu `|` không thoát trong ô bảng GFM ⇒ GitHub tách ô: hàng A2 thành 7 ô (2 ô thừa bị bỏ khi hiển thị — mất phần cuối cột "Trong cổng" và cả cột "Trả"), hàng S3 mất phần "(§3.1 A2)". Bản thô (agent đọc) vẫn đúng. | Viết `\|` như SRS đã làm (A6 dòng 134) |
| 4 | P3 | SRS §7.1 hàng Sales dòng 483 ("khoá nghiệp vụ `Loyalty:{tenantId}:{customerId}:Reverse:{orderId}:{returnId}`") ↔ arch §6.2 dòng 296 (`loyalty:reverse:{t}:{customerId}:{documentId}:{returnId}`) | Arch dòng 300 giải thích literal `Void` của SRS là khoá idempotency phía Sales, nhưng **không** giải thích literal `Reverse` (SRS gọi rõ là "khoá nghiệp vụ") — hai chuỗi khác hoa/thường và thứ tự. Chỉ một chủ (Loyalty) giành khoá này nên không gây đua; dễ làm QA/REV hỏi lại. | Đưa vào lượt đồng bộ SRS as-built (S6) hoặc thêm một câu ở arch dòng 300: "literal SRS `Reverse` ⇒ dùng chuỗi bảng §6.2" |
| 5 | P3 | SRS §7.1 hàng Sales dòng 483 (đầu ô: "gọi `ICustomerLedger.GhiNhanTraHangAsync(tienHangTra = V−V_trước, …)`"); `BR-003`/`BR-009` dòng 136 | Cùng một ô dòng 483 nay vừa gọi `GhiNhanTraHangAsync` (đầu ô) vừa `GhiNhanTraHangCoKetQuaAsync` (cuối ô, hunk (l)); `BR-003`/`BR-009` vẫn liệt kê method cũ. Không đổi hành vi (2 method cũ còn, gọi method mới). | Gom vào lượt đồng bộ SRS as-built trước `W31-4` (cùng S6, qua DOCREV kiểm nhanh) — **không** sửa bây giờ (ngoài (k)–(p)) |
| 6 | P3 | SRS §3 bảng `LoyaltyAdjustmentRequest` dòng 229–230 (`` `|amount|` ``, có từ trước v0.9) | `|` trong code span không thoát ⇒ hàng 1–2 bảng chuyển trạng thái hiển thị sai trên GitHub. Không trong hunk được phép. | Gom vào lượt as-built (`\|amount\|`) |

## Không kiểm được

- **Route thật** của `CustomerReturnGateway`/`PosStockGateway` (nợ ngoài phạm vi, arch §3.1 dòng 123 và §8.2 #9): vai chỉ đọc, chưa chạy `tools/route-check.ps1`.
- **`AreNullsDistinct(false)` sinh SQL gì trên EF 10/Npgsql 10.0.3:** chỉ xác nhận API có trong gói; chưa sinh migration thử (vai không chạy `dotnet ef`). Arch đã đặt lưới: BE kiểm migration sinh ra + test `indnullsnotdistinct` cho 5 tên.
- **Ngữ nghĩa `E_còn` khi phiếu trả bị kẹp** (`DiemDaDao < diemThuHoi`): trừ số thực (`|AmountDelta|`) thì lần huỷ sau sẽ thu nốt phần hụt — gần với BR-017 "phần hụt không thu lại ở phiếu sau" nhưng huỷ không phải "phiếu sau". Ca hiếm (kẹp chỉ xảy ra khi khách đã tiêu hết điểm); không lập phát hiện, ghi để QA biết khi viết `TC-53` (g).

## Vòng trước

> Cột 2 là "Trạng thái" để `check-agent-artifact.ps1` không đếm trùng.

### Vòng 6 (12/12/2026, `DOC-CHANGES`, 4 P1 · 4 P2 · 8 P3) — 15 đóng, 1 hoãn có chủ

| # vòng 6 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | **đã đóng** — §1.1 dòng 45 đổi khuôn sang `StockReservationGateway`/`CustomerLedger`/`CustomerDirectory` (`ITransientDependency`, đã xác nhận bằng đồ thị), `CustomerReturnGateway` thành phản khuôn; §3.1 dòng 120–122: `ITransientDependency` + `[RemoteService(IsEnabled=false)]` + test reflection `IRemoteService` + route-check | P1 |
| 2 | **đã đóng** — §1.1 dòng 36 ghi hiện trạng thật; §3.3 B: `CustomerDtoTuEntity.Tu` gán `Points` + trường WP-07 ở `W31-2b`, unit directory; §7 `W31-2b` có việc này | P1 |
| 3 | **đã đóng** — A1 dòng 129: `DiemTich <= 0` ⇒ 0 `Earn`/0 lô, sổ khách vẫn 1 lần; ca unit (a)(b); SRS (k) | P1 |
| 4 | **đã đóng** — B2 dòng 133 tách phần điểm/phần sổ khách, A3 "như B2 (gồm tách…)", `E = 0` khi không có `Earn`; §5.2; ca unit (c); SRS (l) | P1 |
| 5 | **đã đóng về thiết kế** (A2 dòng 130 dùng `E_còn`; SRS (m)) — cách lấy dữ liệu chưa đủ ⇒ phát hiện #1 mới (P2) | P2 |
| 6 | **đã đóng** — bảng 5 unique NND dòng 223–231 (3 qua `AreNullsDistinct(false)` có lưới, 2 SQL thô có lọc) | P2 |
| 7 | **đã đóng** — §5.3: `AmountDelta = −DiemDaDao`, `DiemDaDao = 0` ⇒ `Applied`, 0 bút toán, `Warning`; ca unit; SRS (n) | P2 |
| 8 | **đã đóng** — §7 `W31-4` + §8.2 #8: `TC-43…TC-47` nợ có chủ WP-34 `ACC-001` | P2 |
| 9 | **còn một phần** — dòng 7 đã cập nhật; dòng 4 vẫn "v0.9" (nay v0.10) ⇒ chép lên #2 | P3 |
| 10 | **đã đóng** — §3.2 #4: chụp sau `:70`, trước `foreach :97`; `V` sau `:142` | P3 |
| 11 | **đã đóng** — §6.2 bảng 6 chuỗi đầy đủ; ghi chú literal `Void` của SRS (literal `Reverse` chưa giải thích ⇒ #4 mới) | P3 |
| 12 | **đã đóng** — SRS v0.10 `TC-52` + DoD `D-168` quét mọi member `ICustomerLedger` (`D-494` (o)) | P3 |
| 13 | **hoãn có chủ** — S6, `D-494` (3): lượt đồng bộ SRS as-built trước `W31-4` | P3 |
| 14 | **đã đóng** — §3.6: cấm `using eCommerce.Messaging`, lấy `IdempotencyOutcome.ErrorCode` | P3 |
| 15 | **đã đóng** — dòng 233: 8 tên (7 unique + 1 exclude) liệt kê đích danh | P3 |
| 16 | **đã đóng** — dòng 220 `WHERE ("IsActive" AND NOT "IsDeleted")`; đã chạy trên PG (vòng 7, D4) | P3 |

### Vòng 1–5 — lịch sử

> Vòng 5 (`DOC-OK`, 2 P3 — đóng ở SRS v0.9), vòng 4 (`DOC-OK`), vòng 3 (`DOC-CHANGES`), vòng 2, vòng 1: mọi mục **đã đóng** (chi tiết trong lịch sử git của tệp này).

# Doc review — «SHP-001 SRS-delta» Áp S1…S17 của `SHP-001-arch.md` §9.1 vào 4 SRS (cổng G5 của `D-516`)

**VERDICT: DOC-OK** (vòng 2 kiểm nhanh — **0 P1 · 0 P2 · 1 P3** mở; vòng 1: 0 P1 · 3 P2 · 1 P3 — 3 P2 **đã đóng**, P3 #4 đóng một phần, còn mở)

> Ngưỡng điều phối: DOC-OK chỉ khi 0 P1 **và** 0 P2 mở — đạt. P3 #4 còn lại là câu chữ ở một ô bảng, thân §3.2/§6.1/TC-06 đã đúng — không chặn.

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (**v0.5.8**) · `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (**v0.4**) · `docs/features/address/addr-002-dong-bo-ma-dia-chi-theo-hang-van-chuyen.md` (**v0.8**) · `docs/features/sales/sal-002-checkout-va-dat-hang.md` (**v0.3**) |
| Ngày · vòng | 13/12/2026 · vòng 2 (kiểm nhanh **chỉ** 4 mục BA sửa, phiên N234, hàng `W20-1`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của BA) |
| Đã đọc | Vòng 2: addr-002 dòng 759, 1018 + đếm hàng `TC-` §14.1; sal-002 dòng 906 + đếm hàng `TC-`; shp-002 grep toàn tệp `ShipmentStatusChangedEto` / `ShipmentCancelledEto` / `Command` (dòng 49, 188, 216, 280, 307, 354, 695, 700, 710, 712, 857, 909, 922, 1012-1020, 1174, 1182); shp-001 dòng 397 (nguyên ô). Vòng 1: `git diff -U0` cả 4 tệp + grep đối chiếu (giữ nguyên kết quả) |
| Máy | Vòng 1: `check-feature-doc.ps1 -WP14` shp-001/shp-002/addr-002 **DAT**, sal-002 **KHONG DAT 2 lỗi** (nợ có trước — 5 BR thiếu test, thiếu mục Nhanh; không do v0.3) · `kiem-link-tai-lieu.ps1` **PASS 0 chết** · `check:mermaid` **215 khối, 0 lỗi**. Vòng 2: chỉ sửa câu chữ/số đếm, 0 khối Mermaid/link mới trong các dòng đổi |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Số đếm DoD ⇔ đếm thật: addr-002 :759 "31 (TC-01…TC-31)", :1018 "31 (TC-01…TC-31)" ⇔ `grep -c '^\| \*\*TC-'` = **31**; sal-002 :906 "30" ⇔ **30**; shp-001 :1261 "69" ⇔ 69; shp-002 :1097 "40" ⇔ 40. Ràng buộc "huỷ của `SHP-001` **không** phát `ShipmentStatusChangedEto`" (shp-002 :188, :695) — grep toàn shp-002 tìm chỗ nói ngược: :49/:280/:307/:922 là đường webhook/đối soát của `SHP-002`; :216, :354 chỉ nói dòng do `SHP-001` ghi mang `Command`, không nói phát ETO; câu cũ "vd huỷ `Created → Cancelled` do `SHP-001`" **không còn** | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | shp-002 :188/:695 ⇔ arch §3.6 :217 (3 ETO) ⇔ shp-001 §7.1 :777 `ShipmentCancelledEto` — nhất quán. S1…S17 → mục SRS: giữ kết quả vòng 1 (17/17 đúng mục; bảng ở vòng trước) | 1 P3 còn (#4) |
| D3 cơ chế thực thi | Không đổi so vòng 1 (CHECK G3 + TC-68, CHECK attempt, TC-69, shp-002 TC-29, addr-002 TC-30/31, sal-002 TC-30) | 0 phát hiện |
| D4 SQL / lệnh | Vòng 1: biểu thức CHECK chạy trên `ecommerce-postgres` PostgreSQL 17.12 trong `BEGIN … ROLLBACK` — mọi ca khớp TC-68 (a)–(e). Vòng 2: không có SQL đổi | 0 phát hiện |
| D5 tên test / tệp / dòng | Vòng 1 (đồ thị dưới). Vòng 2: `shp-001-adapter-ghn-tinh-phi-van-don.md` §7.1 mà shp-002 :695 dẫn có thật (dòng 777) | 0 phát hiện |
| D6 nhãn tin cậy | Vòng 2: TC-30/31 addr-002 và TC-30 sal-002 ghi ⬜ `W20-2a`/`W20-2b` — đúng (chưa có code) | 0 phát hiện |
| D7 14 quy tắc | Không đổi so vòng 1 | 0 phát hiện |

graph: (vòng 1) `codegraph_explore "LoyaltyDbContextModelCreatingExtensions NullsDistinctAnnotation LoyaltyConsts IndexNames AddressErrorCodes 0005"` → `LoyaltyDbContextModelCreatingExtensions.cs:48` hằng `"Npgsql:NullsDistinct"`, `:63-66` annotation trên unique; `LoyaltyConsts.cs:34-41` `IndexNames`; `AddressErrorCodes.cs:25` `eCommerce:Address:0005` — khớp shp-001 :438 và E2/§6.3. Vòng 2 không có khẳng định code mới (chỉ câu chữ tài liệu).

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 4 | P3 | `shp-001` §5.2 bảng `ShpShipmentCreateAttempts`, cột `Result` dòng 397 | Đã sửa vế "`None` ⇒ `Created` (khi đủ mã + phí + tiền tệ)", nhưng "`None`/`AlreadyExisted` ⇒ `DuplicateIgnored`" vẫn đọc được là chỉ áp khi `FailureKind = None`, trong khi TC-06 :1093 dùng `AlreadyExisted = true` + `Success = false` và §6.1 :557 ghi `AlreadyExisted` xét **trước** `Success`. Thân §3.2/§6.1/TC đúng ⇒ không đổi hành vi | Viết "`AlreadyExisted = true` (xét trước `Success`/`FailureKind`) ⇒ `DuplicateIgnored` khi đủ mã + phí + tiền tệ, thiếu ⇒ `TransientFailure` + `0103`" |

## Không kiểm được

- **Toàn văn 4 SRS:** không đọc (kiểm nhanh delta, vòng 2 chỉ 4 mục được giao).
- **D4:** migration EF thật chưa sinh; `pg_index.indnullsnotdistinct` 2 index partial ShippingHub chỉ đo được sau `migrations add` (`W20-2c`).
- **sal-002** 5 BR thiếu test + thiếu mục "Đối chiếu Nhanh"; **S15 phần `sal-003`**: nợ có trước / có chủ, ngoài phạm vi.

## Vòng trước (vòng 1 — 4 mục)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

| # vòng 1 | Trạng thái vòng 2 | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 1 | đã đóng | P2 | addr-002 :759 "31 test case ở §14.1 pass (TC-01…TC-31; TC-30/TC-31 = cửa mã `D-110`, ⬜ `W20-2a`)"; :1018 "Toàn bộ **31 test case** §14.1 (TC-01…TC-31)"; đếm = 31 |
| 2 | đã đóng | P2 | sal-002 :906 "**30 test case** ở §14.1 pass (TC-30 = `IOrderShippingDirectory`, ⬜ `W20-2b`)"; đếm = 30 |
| 3 | đã đóng | P2 | shp-002 §3.2 #2 :188 "(nhánh `SHP-001` phát `ShipmentCancelledEto`, **không** phát `ShipmentStatusChangedEto` — §7.1)"; §7.1 :695 "huỷ do `SHP-001` phát `ShipmentCancelledEto` (…§7.1), **không** phát ETO này"; grep toàn tệp: 0 câu nói ngược |
| 4 | còn (đã chép lên bảng Phát hiện) | P3 | sửa một phần — xem bảng Phát hiện |

### Ánh xạ S1…S17 → mục SRS (vòng 1, không đổi)

<!-- Cột 2 KHÔNG phải "Mức". -->

| S | Mục SRS (dòng) | Kết luận |
|---|---|---|
| S1 | shp-001 :776 | đúng |
| S2 | shp-001 :693, E2, :989, :762 | đúng |
| S3 | shp-001 :203, :276, :1019 | đúng |
| S4 | shp-001 :371, :377, :379, :383, :423 | đúng |
| S5 | shp-001 :22, :966 | đúng |
| S6 | shp-001 :591-603, :816 | đúng |
| S7 | shp-001 :711-712, :724 | đúng |
| S8 | shp-001 :704, :996 | đúng |
| S9 | shp-002 :188, :216, :354, :364, :368, :370, :453-455, :695, :857, :1012 | đúng |
| S10 | addr-002 :36, :373, :394-399, TC-30/31; sal-002 :543-553, TC-30; shp-001 :763-764, :1354 | đúng |
| S11 | shp-001 :205, :555-557, :994 | đúng |
| S12 | shp-001 :732-734 | đúng |
| S13 | shp-001 :244, :275, :540-541, :984, :990 | đúng |
| S14 | shp-001 :675, :998 | đúng |
| S15 | shp-001 :794 (`sal-003` nợ có chủ) | đúng phần shp-001 |
| S16 | shp-001 :205, :398, :407, :430, :677, :1099 | đúng |
| S17 | shp-001 A1, :211, :397, :557/:560, :694, :997, :1093 | đúng (#4 câu chữ :397) |

# Doc review — SHP-002 Webhook trạng thái vận đơn & đối soát

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` **v0.4.21** (1468 dòng) + 2 câu sửa ở `docs/features/shipping/SHP-002-arch.md` (§4, §5.6), tại `932f8643` |
| Ngày · vòng | 26/12/2026 · **vòng 8** — kiểm phần đổi v0.4.20–v0.4.21 (`D-567` (4)(5), `D-610`), WP-32 `W32-1`, phiên N311. Vòng trước (vòng 7, v0.4.15): `DOC-OK`, 0 P1 · 1 P2 · 7 P3 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | Toàn bộ `git diff origin/tich-hop/gd3-3` của hai tệp. `shp-002` dòng 240–479, 750–880 nguyên văn; 17–68, 1012–1020, 1186–1240, 1418–1468 (cắt cuối dòng dài); phần còn lại chỉ `Grep`. `REP-002-arch.md` dòng 49–152, 219–300, 430–488, 504–648. `decisions.md`: `D-567`, `D-610`, `D-683`, `D-686` nguyên văn. **Không** đọc lại toàn văn `shp-002` ở vòng này |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0, ĐẠT (16/16 heading, 14/14 BR có test) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` → 215 khối, 0 lỗi |

Kết quả vòng 8: **0 P1 · 0 P2 · 10 P3** (#51–#60). Thiết kế cột, CHECK, hai index và cổng đọc khớp `D-567`, `D-610` và code. Câu sửa về consumer của Sales đúng với code.
Không phát hiện nào chặn việc người ký lại `SHP-002` ở `W32-n`. Nên sửa #51–#54 trước khi `be` làm lát 2a.

## Đối chiếu với `D-567` và `D-610`

| Điểm của quyết định | Tài liệu | Kết quả |
|---|---|---|
| Mốc giao = mốc hãng đã kẹp, của lần đối soát xác nhận | §5.2 `:357` | Khớp; đúng biến `mocSuKien` (`Shipment.cs:302`) |
| Thiếu mốc hãng, hoặc `ConfirmFromReconciliation` ⇒ `ConfirmedAtUtc` | §5.2 `:357`, TC-58 (b)(g) | Khớp |
| Mốc hãng < `CreatedAtUtc` ⇒ dùng `ConfirmedAtUtc` + `Warning` | §5.2 `:357`, §12 `:1048`, TC-58 (d) | Khớp về nghĩa: ghi `NULL`, bên đọc lấy `ConfirmedAtUtc` |
| Webhook, `Pull`, `Returned` không tạo mốc | §5.2 `:357`, TC-58 (e)(f) | Khớp |
| Mốc giao ≤ `ConfirmedAtUtc` | CHECK `:464`, §8.1 #13 | Khớp; đã đo trên PostgreSQL |
| Cột nullable, expand-only, không backfill | §11 `:1012` | Khớp |
| Cổng đọc ở `Application.Contracts`, không app service, không `[Authorize]` | §7.4 | Khớp; cùng khuôn `ICodLedgerReader` |
| Không đổi nghĩa `ShipmentDeliveredEto.DeliveredAtUtc` | §5.2 `:357`, §7.1 `:756`, TC-58 | Khớp `ShipmentEtoFactory.cs:145-167` |
| `D-610`: người ký lại trước `W32-2` | Header `:17`, §15.4 `:1416` | Khớp |

## Đồ thị và đo

- graph: `codegraph_explore "modules/ShippingHub/…/Shipment.cs:300-366"` và `"Shipment.cs XacNhanDoiSoat ConfirmFromReconciliation …"` → `XacNhanDoiSoat` (`Shipment.cs:486-492`) là nơi duy nhất gán `ConfirmedAtUtc`, có 2 bên gọi (`:353`, `:392`). `OverrideStatus` từ chối vận đơn đã hấp thụ (`:470`), nên không đường nào đưa vận đơn ra khỏi `Delivered` mà để sót mốc giao và vi phạm CHECK.
- graph: `codegraph_explore "…/ShipmentReconciler.cs:305-470"` → `:389` truyền cùng một `now` cho `receivedAtUtc` và `nowUtc`; `occurred` đã quy về UTC (`:330`).
- graph: `codegraph_explore "ShipmentDeliveredEto consumers IDistributedEventHandler …"` + `Grep` `IDistributedEventHandler<Shipment` → consumer duy nhất của `ShipmentDeliveredEto` là `ShipmentCodRecordHandlers.cs:69`. Sales chỉ có `OrderShipmentReturnedHandler.cs:28`.
- `Grep` `ChuyenAsync(`: 3 nơi gọi. `DonHangAppService.cs:202` chỉ sang `Confirmed`; đường hàng hoàn không đi qua `Delivered`. Vậy câu "đơn chỉ sang `Delivered` bằng thao tác tay" đúng.
- `gitnexus context`/`impact` không tìm thấy `ShipmentDeliveredEto`, `XacNhanDoiSoat`; kết luận trên dựa vào `codegraph` và `Grep`.
- `psql` trong `BEGIN … ROLLBACK` (`ecommerce-postgres`, bảng tạm chép từ `ShpShipments`): thêm cột, CHECK và hai index chạy được; tên index dài 46 và 54 ký tự. CHECK nhận mốc trước, bằng `ConfirmedAtUtc` và `NULL`; mốc sau `ConfirmedAtUtc`, vận đơn `Returned`, vận đơn chưa giao đều `23514`.
- `EXPLAIN` câu lọc của `GetPageAsync` trên bảng tạm 200.000 dòng: `BitmapOr` dùng cả hai index mới, rồi sort.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | `Grep` `ConfirmedAtUtc`, `ShipmentDeliveredEto`, `Sales`, `59 test` trên cả tệp | #55, #57 |
| D2 chéo tài liệu / code / D-xx | Bảng `D-567`/`D-610` ở trên; §7.4 so với `REP-002-arch` §3.2 và `rep-002` §7.2; code qua đồ thị | #51, #52, #60 |
| D3 cơ chế thực thi | §8.1 #13: một cửa ghi + CHECK + TC-58, TC-59 | Đủ cơ chế; thiếu ca ở #53, #54 |
| D4 SQL chạy được | Tệp có 0 khối `sql`. Đã chạy định nghĩa CHECK và hai index, kèm 6 dòng thử và 1 `EXPLAIN` | 0 phát hiện |
| D5 test/probe/tệp có thật | `ShipmentCodRecordHandlers.cs:69`, `OrderStatusAppService.cs:59-88`, `OrderShipmentReturnedHandler.cs:28`, `ShipmentReconciler.cs:389` đã mở | Đúng cả 4 |
| D6 nhãn tin cậy | Mọi phần mới có nhãn ⬜ kế hoạch `W32-2` | #56 (nhãn cũ ở đoạn liền kề) |
| D7 14 quy tắc + đối chiếu Nhanh | Guard mốc sai có xử lý (§12); index nêu tên; 0 khối Mermaid mới; mục đối chiếu `:1421` | #58, #59 |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 51 | P3 | §7.4 `:836-877` | Thiếu hai luật chỉ có ở `REP-002-arch` §3.2 `:148`, `:150`, trong khi `REP-002-arch` §11 `:584` nói "bản `shp-002` thắng": (i) một đơn có thể trả nhiều vận đơn đã giao, bên gọi phải chọn một; (ii) lọc bằng `OR` trên hai cột, không `COALESCE`. `REP-003` chỉ đọc §7.4 có thể cộng đơn hai lần. Khó xảy ra: `ShipmentAttempts.cs:77-82` chỉ cho tạo vận đơn mới sau `Cancelled`/`SubmitFailed` | Chép hai hàng đó vào bảng §7.4 |
| 52 | P3 | §5.2 `:357`; `SHP-002-arch.md` §5.6 `:429` | `REP-002-arch` §3.1 `:82` kẹp mốc thêm một lần với `nowUtc`; hai chỗ này chỉ ghi `mocSuKien`. Làm theo `shp-002` thì khi `receivedAtUtc > nowUtc` CHECK sẽ từ chối. Production không gặp vì `ShipmentReconciler.cs:389` truyền cùng `now` | Thêm "kẹp tiếp với `nowUtc`" vào hai chỗ |
| 53 | P3 | §14.1 TC-58 `:1187` | Không có ca webhook trung gian mốc 10:05 đã áp rồi đối soát `Delivered` mốc 10:00 (`D-551` C2). `D-567` đã loại cách lấy `LastProviderEventAtUtc`, nhưng code ghi nhầm trường đó vẫn qua cả (a)–(g) | Thêm ca: mốc giao = 10:00, `LastProviderEventAtUtc` giữ 10:05; negative control là lấy `LastProviderEventAtUtc` ⇒ đỏ |
| 54 | P3 | §7.4 `:845`; TC-59 `:1188` | "1..1000, không trùng" không nói danh sách có `OrderId` trùng thì ném hay tự bỏ trùng. TC-59 cũng thiếu ca trùng, ca rỗng và ca `FromUtc ≥ ToUtc` | Ghi "trùng ⇒ `ArgumentException`" như `ICodLedgerReader`; thêm ba ca |
| 55 | P3 | §11 `:1012-1013` | Dòng "Bảng tạo mới" còn nói migration `SHP-001` tạo "đủ cột ở §5.2 này", không còn đúng với cột mới. Dòng `v0.4.20` không nhắc hai chỗ test đang ghim: `RangBuocChuaAnhXa.txt` (mọi CHECK của `ShpShipments`) và `ShippingHubModelTests.cs:260-269` (đúng 34 index) | Thêm "trừ `ProviderDeliveredAtUtc`"; thêm hai chỗ test vào dòng `v0.4.20` |
| 56 | P3 | §5.2 `:360`, `:426`; §12 `:1046`; `SHP-002-arch.md` `:367`, `:397`, `:427`, `:429` | Còn ghi `D-550`/`D-551` là ⬜ kế hoạch và "as-built chưa kẹp". Code đã có kẹp và ngoại lệ (`Shipment.cs:294-312`, `5e50f07e`), cờ xác nhận (`ShipmentReconciler.cs:369-376`). Mốc `Shipment.cs:341-342` nay là `:361-362`. Người ký lại sẽ tưởng nền của mốc giao chưa có | Đổi sang ✅ kèm mốc dòng mới |
| 57 | P3 | §7.1 `:755` | Hàng `ShipmentStatusChangedEto` ghi Sales là bên tiêu thụ mà không có nhãn ⬜, trong khi `:760`, `:762` nói chưa có. Cùng loại lỗi v0.4.21 vừa sửa ở `:756` | Thêm "⬜ kế hoạch `SAL-003`" vào hàng này |
| 58 | P3 | Mục đối chiếu `:1421-1452` | Không có dòng cho `D-567`/`D-610`, dù mọi lần áp quyết định trước đều có | Thêm một dòng: §5.2, §7.4, §8.1 #13, TC-58, TC-59, ⬜ `W32-2` |
| 59 | P3 | `SHP-002-arch.md` header `:3`, `:10`, `:13` | Đã sửa §4 và §5.6 nhưng header vẫn "Vòng 8 (hiện hành) — gắn SRS v0.4.19", danh sách quyết định dừng ở `D-553` | `arch` thêm vòng 9: gắn v0.4.21, `D-567`, `D-610` |
| 60 | P3 | `ICodLedgerReader.cs:6` (chú thích code) | Chú thích nói đây là "cửa đọc DUY NHẤT của module khác vào `ShpShipments`/`ShpCodRecords`". Cổng mới cũng đọc `ShpShipments`. `BR-SHP-003-023` không bị trái, vì luật đó nói về sổ COD | `be` sửa chú thích ở lát 2a: duy nhất cho **sổ COD** |

## Không kiểm được

- Code `W32-2` chưa có: TC-58, TC-59 chỉ kiểm được trên giấy.
- Độ đúng của mốc thời gian hãng gửi (GHN/GHTK) chưa xác minh được, như các vòng trước.
- `EXPLAIN` chạy trên dữ liệu tạo ra, không phải phân bố thật.
- Không chạy bộ test nào ở vòng này.

---

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Phần này giữ kết luận và bảng phát hiện của mọi vòng. Nội dung đầy đủ của vòng 1–7 (phần phân tích, số đo, bảng "Đã kiểm") nằm trong git:
`git show 4de49a91:docs/reviews/SHP-002-docreview.md`

## Vòng 7 — kiểm nhanh v0.4.13–0.4.15 + arch vòng 6 (N255)

14/12/2026 · Kết luận: `DOC-OK`, 0 P1 · 1 P2 · 7 P3. Kiểm lại trên v0.4.21 và arch vòng 8: 8/8 đã đóng.

| # | Trạng thái (v0.4.21) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó | Bằng chứng đóng |
|---|---|---|---|---|---|
| 43 | đã đóng | P2 | SRS §14.1 dòng 1138, 1141 | Ca đã chạy ở N255 vẫn ghi ⬜, che 4 khe thật còn mở | §14.1 có "Đã phủ ở N255", "Đã phủ ở N257", "Còn mở" tách riêng |
| 44 | đã đóng | P3 | SRS §6.1, §12 | Nhãn "chờ test `qa`", "chưa commit" đã cũ | `Grep` "chờ test `qa`" = 0 trong thân |
| 45 | đã đóng | P3 | Header, "Trạng thái triển khai", đối chiếu | Thiếu SHA `d6b6d55a` | Hàng `W21-2e` ghi SHA code + 4 commit test |
| 46 | đã đóng | P3 | SRS §6.1, §12; arch | Mốc dòng `ShipmentReconciler.cs`, `ShipmentEnums.cs` trôi | v0.4.16 và arch vòng 7 sửa. Mốc trôi mới do `5e50f07e` ⇒ #56 |
| 47 | đã đóng | P3 | §5.2 `ReconcileAttemptCount`; §6.2 `0204` | Thiếu ngoại lệ `D-547` | §5.2 `:362` có ngoại lệ; phần §6.2 theo changelog v0.4.16 |
| 48 | đã đóng | P3 | arch §7 `W21-2e` | Ca Q14 trỏ sai tệp | arch `:455` trỏ `ShippingHubW212eHostTests.cs` |
| 49 | đã đóng | P3 | arch §5.3 bước 1b | Nhãn ⬜ dù đã có code | arch §5.3 bảng outcome: ✅ `d6b6d55a` |
| 50 | đã đóng | P3 | arch header, §3.5 | Chưa nhắc `D-548`, khoá `DiscrepancyResolve` | arch header `:8`, `:13` |

## Vòng 6 — kiểm nhanh S25 + v0.4.9–0.4.12 + arch vòng 5 (N254)

14/12/2026 · Kết luận: `DOC-OK`, 0 P1 · 1 P2 · 9 P3. Kiểm lại trên v0.4.15 (vòng 7): 10/10 đã đóng.

| # | Trạng thái (v0.4.15) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó |
|---|---|---|---|---|
| 33 | đã đóng | P3 | arch §5.3 hàng `NotEligible` | Bỏ sót hai đường `NotEligible` muộn, một đường xảy ra sau khi đã gọi hãng |
| 34 | đã đóng | P2 | SRS §14.1 dòng 1121, 1123 | TC-53 (f)(g) ghi "đã phủ" dù mới phủ phần vị từ |
| 35 | đã đóng | P3 | arch §7 `W21-2e` | Negative control "reader bị gọi" không bao giờ đỏ |
| 36 | đã đóng | P3 | arch §5.3 bước 1b | Không nêu hàm vị từ phải gọi |
| 37 | đã đóng | P3 | arch header | Ghi sai phiên bản SRS đang gắn |
| 38 | đã đóng | P3 | arch §9.1 | S25 đã áp mà vẫn ghi "chờ áp" |
| 39 | đã đóng | P3 | SRS §11 | Ghi "chưa có trong code", thiếu trigger `TRUNCATE` |
| 40 | đã đóng | P3 | SRS §11, §14.2 | Ghi "máy dev không có Docker" dù đã đo |
| 41 | đã đóng | P3 | arch §5.3; SRS §12 | `ReconcileAttemptCount++` không nêu ngoại lệ (`D-547`) |
| 42 | đã đóng | P3 | SRS mục đối chiếu | Thiếu dòng `D-542` (4)(b) / S25 |

## Vòng 5 — v0.4.7 (N247)

14/12/2026 · Kết luận: `DOC-OK`, 0 P1 · 0 P2 · 2 P3. Kiểm lại trên v0.4.12 (vòng 6): 2/2 đã đóng.

| # | Trạng thái (v0.4.12) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó |
|---|---|---|---|---|
| 31 | đã đóng | P3 | §6.2 `0205` | Cột HTTP thiếu `409` của đường Web Admin |
| 32 | đã đóng | P3 | §5.2 dòng 410 | Câu đầu mô tả hai trigger theo kiểu cũ |

## Vòng 4 — v0.4.5 (N247)

14/12/2026 · Kết luận: `DOC-OK`, 0 P1 · 1 P2 · 6 P3. Kiểm lại trên v0.4.7 (vòng 5): 7/7 đã đóng.

| # | Trạng thái (v0.4.7) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó |
|---|---|---|---|---|
| 24 | đã đóng | P2 | §7.1 | Nợ "đường bắt kịp" chỉ giao Sales; ACC-001/EINV-001 không có chủ (`D-538`) |
| 25 | đã đóng | P3 | §1 bước 6 | "(b)–(d) trong `xuLy`" trong khi (b) chạy trước guard |
| 26 | đã đóng | P3 | BR-009 | Allowlist IP xếp vào options/dữ liệu |
| 27 | đã đóng | P3 | §6.3 | Setting động theo hãng chưa nói định nghĩa cho hãng nào |
| 28 | đã đóng | P3 | §8.2 | Tên khoá `shipping:webhook-allowlist:*` lệch hàm `ProviderConfig` |
| 29 | đã đóng | P3 | `shp-001` §8.2 #10 | "Hôm nay huỷ không khoá" đã lỗi thời |
| 30 | đã đóng | P3 | `shp-001` §8.2 #6 | Ràng buộc chuyển WP-21 để ngỏ |

## Vòng 3 — G1, v0.4.3 (N247)

14/12/2026 · Kết luận: `DOC-OK`, 0 P1 · 0 P2 · 11 P3. Kiểm lại trên v0.4.5 (vòng 4): 11/11 đã đóng.

| # | Trạng thái (v0.4.5) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó |
|---|---|---|---|---|
| 13 | đã đóng | P3 | §12 B3; BR-013 | Phục hồi `23505` chỉ viết cho job; ở B2 guard che `23505` bằng `25P02` |
| 14 | đã đóng | P3 | §12 B3; §5.2 | `23505` từ `…_RunId` thì không có dòng mở |
| 15 | đã đóng | P3 | §12 B3 | "Hoặc lô nhỏ"; UoW không ghi `requiresNew` |
| 16 | đã đóng | P3 | §14 TC-38 | Không TC phủ rollback phần đổi trạng thái |
| 17 | đã đóng | P3 | §6.3; NFR-005; §14.3; §15.3 | Điều kiện bật cờ chỉ ở §6.3 |
| 18 | đã đóng | P3 | §6.3 | Thiếu điều kiện R6 của `D-534` (4) |
| 19 | đã đóng | P3 | §6.3 | "3 ca `BR023_*`" mơ hồ |
| 20 | đã đóng | P3 | §14.1 | Hành vi cờ không có TC |
| 21 | đã đóng | P3 | §9 | Hằng permission đặt khác as-built |
| 22 | đã đóng | P3 | `SHP-001` §6.4 | "3 ca `BR023_*`" mơ hồ |
| 23 | đã đóng | P3 | `SHP-001-arch.md` §3.7, §5.4 | Arch chưa sửa theo `D-534`/`D-535` |

## Vòng kiểm nhanh — v0.4.2 (N246)

14/12/2026 · Kết luận: `DOC-OK`, 0 P1 · 0 P2 · 10 P3. Kiểm lại trên v0.4.3 (vòng 3): 10/10 đã đóng.

| # | Trạng thái (v0.4.3) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó |
|---|---|---|---|---|
| 3 | đã đóng | P3 | §5.2; BR-013 | `23505` ở `ShpDiscrepancies` rồi đọc/ghi tiếp trong UoW đã huỷ |
| 4 | đã đóng | P3 | D10; §3.1; §3.2 #16 | Chu trình giao lại không phân biệt tiến/lùi |
| 5 | đã đóng | P3 | §7.1 | Nợ `SAL-003` không nêu consumer |
| 6 | đã đóng | P3 | §8.2 #7; TC-40 | Cảnh báo Redis chết nằm sau bước giành khoá |
| 7 | đã đóng | P3 | BR-005; §5.2 | Ba danh sách cột bất biến khác nhau |
| 8 | đã đóng | P3 | Header | Sai mốc `implementation-plan.md:113` |
| 9 | đã đóng | P3 | §12 B1 | `:217` ghi là INSERT |
| 10 | đã đóng | P3 | §11 | `:119-121` thiếu `Status`, `ConfirmedAtUtc` |
| 11 | đã đóng | P3 | §12 B1; §5.2 | Index chưa có tên mà B1 bắt theo tên |
| 12 | đã đóng | P3 | §4 sơ đồ | Nhánh `23505` không thể hiện UoW mới |

## Vòng 2 — v0.3

20/11/2026 · Kết luận: `DOC-OK`, 0 P1 · 2 P2 · 6 P3. Đã đóng 8/8 (kiểm lại trên v0.4.2, v0.4.3).

| # vòng 2 | Trạng thái | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 1 | đã đóng | P2 | §11: không backfill. Code: `ShipmentStateMachine.cs:17-25`, `Shipment.cs:34-35` `private set`, 5 chỗ gán `Command`. TC-41. Đo: ca `UPDATE` 7/3 ⇒ `23514 CK_ShpShipments_BR004` |
| 2 | đã đóng | P2 | INSERT trong UoW `requiresNew` transactional, đọc hash ở UoW `requiresNew` non-tx. TC-02/TC-03 có "0 lỗi `25P02`/`500`". Đo: `23505` ⇒ lệnh sau `25P02` |
| 3–8 | đã đóng (v0.4.3) | P3 | Xem vòng kiểm nhanh, cùng số |

## Vòng 1 — v0.2

20/11/2026 · Kết luận: `DOC-CHANGES`, 1 P1 · 11 P2 · 17 P3. Đã kiểm ở vòng 2: 29/29 đã đóng.

| # vòng 1 | Trạng thái | Mức lúc đó | Bằng chứng đóng (v0.3) |
|---|---|---|---|
| 1 | đã đóng | P1 | §3.2 #16 + bảng đến-được · TC-30, TC-33…TC-36 · `D-119` |
| 2 | đã đóng | P2 | Hậu điều kiện, A1, §3.3 bỏ cạnh `Received → Duplicate`, `Duplicate = 2` giữ chỗ |
| 3 | đã đóng | P2 | B1 so `PayloadHash` khi `23505` (TC-03). Cách đọc trong giao dịch: vòng 2 #2 |
| 4 | đã đóng | P2 | E7 giữ `Received` + `AttemptCount++`, TC-12 |
| 5 | đã đóng | P2 | §7.1: một event duy nhất · TC-37 |
| 6 | đã đóng | P2 | `Money.Equals`; `ToMinorUnits` chỉ còn ở câu phủ định/lịch sử |
| 7 | đã đóng | P2 | `ShipmentDiscrepancyFoundEto` ở bảng ETO |
| 8 | đã đóng | P2 | Partial unique + `LastSeenAtUtc` + BR-013 + TC-38 |
| 9 | đã đóng | P2 | "Thất bại liên tiếp", TC-39 |
| 10 | đã đóng | P2 | Trigger append-only, TC-06 |
| 11 | đã đóng | P2 | Q9 `Đã chốt — D-114` |
| 12 | đã đóng | P2 | Redis chết: "nhận và ghi vết, B2 dừng" + TC-40 |
| 13 | đã đóng | P3 | "Nội bộ, đã ACK `200`" |
| 14 | đã đóng | P3 | Mốc dòng đã sửa |
| 15 | đã đóng | P3 | `:295` 🟠 vừa |
| 16 | đã đóng | P3 | §5.1: 4 sơ đồ |
| 17 | đã đóng | P3 | Dòng 415 khớp 459 |
| 18 | đã đóng | P3 | NFR-009 = §13 |
| 19 | đã đóng | P3 | NFR-011/012 ở §1 |
| 20 | đã đóng | P3 | Tên TC-09/TC-08 |
| 21 | đã đóng | P3 | `403`/`404` |
| 22 | đã đóng | P3 | TC-04, TC-09 |
| 23 | đã đóng | P3 | BR-002 lý do bỏ guard cho sửa tay |
| 24 | đã đóng | P3 | CHECK có `StatusSource = 1`; hệ quả backfill: vòng 2 #1 |
| 25 | đã đóng | P3 | D2 dòng 69 |
| 26 | đã đóng | P3 | Mục đối chiếu (`D-116`) |
| 27 | đã đóng | P3 | `0208` chỉ cho `OverrideStatusAsync` |
| 28 | đã đóng | P3 | §5.1: 4 sơ đồ |
| 29 | đã đóng | P3 | `IdempotencyKey.Cua(scope, value)` |

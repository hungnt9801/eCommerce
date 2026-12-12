# Doc review — SHP-001 Adapter GHN: tính phí và tạo vận đơn

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (v0.5.7; header dòng 27 khớp changelog dòng 1357; 1382 dòng) |
| Ngày · vòng | 13/12/2026 · vòng kiểm nhanh sau v0.5.7 (sửa #49, #50 của vòng v0.5.6) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | Chỉ các mục ORCH giao: 27 (header), 115-116 (§1 E3, BR-026, BR-027), 203-207 (§3.2 #1–#5), 394-397 (§5.2 `Result`/`FailureCode`), 671-674 (§6.3 `0101`–`0104`), 962-969 (§12), 1068-1070 (TC-10…TC-12), 1116-1121 (TC-58…TC-63), 1355-1357 (§15.4 v0.5.5–v0.5.7). Đối chiếu nguyên văn `decisions.md` 143-145 (`D-129`/`D-130`/`D-131`), 539 (`D-511`) đã đọc ở vòng v0.5.6, cùng ngày |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (KET QUA: DAT, 0 dòng `LOI`, mục đối chiếu ở dòng 1361) · `npm --prefix tools run check:mermaid` → exit 0 · `grep -c '^\| \*\*TC-'` = **67** · `grep -c '\|\| \*\*TC-'` = **0** |
| Đồ thị | Vòng này không có kết luận mới về code thật: các mục đổi chỉ là tài liệu của ShippingHub. Theo truy vấn của vòng v0.5.6, ShippingHub có **0** ký hiệu: graph: `mcp__codegraph__codegraph_explore "ShippingHubErrorCodes IShippingCarrierProvider CarrierFeeResult CarrierCreateShipmentRequest ShipmentAppService"` → 0 ký hiệu. #55/#56 dựa trên graph: `codegraph_explore "ResolveCarrierAddressCodeByCodeAsync … CarrierAddressResolver …"` và `"AddressErrorCodes CarrierAddressMappingResolver.TraNguoc"` (cùng ngày) |

Kết quả: **0 P1, 0 P2, 25 P3**. Bản v0.5.7 đóng #49 (P2) và #50 (P2). Phát sinh 2 P3 mới (#59, #60), cả hai liên quan tới cách sửa #49.

Các điểm orchestrator yêu cầu kiểm:

- **#49 đóng.** Ca "`Success = true` mà không có mã vận đơn" nay có **một** ánh xạ, giống nhau ở mọi mục đổi: Pha 3 ghi `SubmitFailed`, attempt `TransientFailure (2)`, `FailureCode = 0103`, log `Error`; chỉ **sau** commit mới NÉM `0103`.
  - Các chỗ đã ghi ánh xạ này:
    - E3 (115);
    - BR-026 (116);
    - §3.2 #3 (205) và #4 (206; cạnh #4 nay có vế "hoặc `Success = true` mà không có mã");
    - §5.2 `Result` (396: "riêng `None` mà không có mã vận đơn ⇒ `TransientFailure` + `0103`");
    - §6.3 `0103` (673: "attempt `TransientFailure` — hãng có thể đã tạo");
    - §12 (966);
    - TC-12 (1070).
  - **Không còn chỗ nào nói ngược:**
    - Grep các dòng có cả `0103` và `Rejected` ⇒ 115, 116, 205, 206, 277, 396, 673, 966, 1070, 1120, 1357. Ở mọi dòng, `Rejected` chỉ gắn với nhánh "mã rỗng/lạ" của `Success = false`, hoặc là câu "**không** `Rejected`" của ca này. Dòng 277 (§4.2, ngoài các mục đổi) chỉ nói `Business`/`Configuration` + mã rỗng, và trỏ BR-026.
    - "NÉM trước commit": không còn chỗ nào.
    - `500` cho ca này: chỉ còn chữ "bản trước ghi `500`" ở 966 (ghi lịch sử, HTTP hiện hành là `400`).
  - **Khớp quyết định:**
    - `D-109` (4): attempt `TransientFailure` ⇒ §3.2 #1 không coi là "mọi attempt `Rejected`", nên không mở `Generation + 1`. Vận đơn vượt trần mà chưa tra được thì NÉM `VanDonCuChuaRoKetQua` (205, 966; TC-12 phần hai).
    - `D-130`: tiêu đề giữ `0103` cho ca này; không thêm giá trị enum.
    - `D-131` / BR-027: không NÉM sau commit `Submitting` trừ lỗi hạ tầng của Pha 3, ở đây NÉM **sau** commit Pha 3.
    - `D-511` (a′): vị từ "mọi attempt `Rejected`" trả về sai, nên job vẫn nhặt và lần sau đi đường tra theo `ClientOrderCode` (A2). Không mâu thuẫn với hành vi (b) đang giữ.
  - TC-12 nay đỏ ở cả hai cách làm sai của vòng trước. Kẹt `Submitting`: TC-12 đòi "0 `Shipment` còn `Submitting`", đọc bằng kết nối khác. Ghi `Rejected`: TC-12 đòi attempt "**không** `Rejected`", và lần gọi sau phải NÉM `VanDonCuChuaRoKetQua` với 0 `Generation + 1`.
- **#50 đóng.** TC-60 (1118) và TC-61 (1119) nay là hai dòng riêng. `grep -c '^\| \*\*TC-'` = 67, `grep -c '\|\| \*\*TC-'` = 0.
- **Không có mâu thuẫn mới mức P1/P2** giữa các mục đổi. Có hai điểm nhỏ:
  - BR-026 có thêm vế mới nhưng câu "Vi phạm ⇒ `TC-61`…`TC-63` đỏ" không kèm TC-12 (#59).
  - ETO thất bại mang `FailureKind` "nguyên văn" sẽ là `None` cho ca này, lệch với attempt `TransientFailure` (#60).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Ràng buộc mới "ca không mã ⇒ không `Rejected`, NÉM sau commit": grep `0103` + `Rejected`, grep `` `500` ``, rồi đọc 115, 116, 205, 206, 396, 673, 966, 1070 (kết quả ở trên).<br>E3 ↔ §3.2 #3 ↔ #4 ↔ §5.2 ↔ §6.3 ↔ §12 ↔ TC-12 khớp nhau.<br>§7.1 `ShipmentCreationFailedEto` "`FailureKind` nguyên văn" ↔ attempt `TransientFailure` cho ca `None` (#60) | 1 mới (#60, P3) |
| D2 chéo tài liệu / code / D-xx | So với `D-109` (4), `D-130` (tiêu đề, (1), (2)), `D-131` (5), `D-511` (1) và (a′) (xem trên): khớp. Changelog v0.5.7 (1357) ghi đúng các mục đã sửa | 0 mới |
| D3 cơ chế thực thi | Vế mới của BR-026 có TC-12 đỏ khi vi phạm (Phủ của TC-12 có BR-026, BR-027, BR-022). Câu "Vi phạm ⇒" của BR-026 chưa nêu TC-12 (#59). TC-61 nay là một hàng bảng thật | 1 mới (#59, P3) |
| D4 SQL chạy được | Diff v0.5.7 không thêm khối `sql`/`bash`/`powershell` | không có khối sql mới; `psql` không có trên máy (chưa chạy) |
| D5 test/probe/tệp có thật | TC-12, TC-61, TC-62, TC-63 có hàng ở 1070, 1119-1121. `VanDonCuChuaRoKetQua` có ở §6.3 (0108) | 0 mới |
| D6 nhãn tin cậy | Mục đổi không thêm nhãn ✅ mới | 0 mới |
| D7 14 quy tắc + đối chiếu Nhanh | #3 (guard sai thì làm gì): §3.2 #3 nay ghi đủ trạng thái đích, attempt, mã, thời điểm NÉM. #11–#14: Mermaid exit 0. Header v0.5.7 khớp changelog. Mục đối chiếu không cần hàng mới (không có `D-xx` mới) | 0 mới |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 59 | P3 | BR-026 (116) | Vế mới "`Success = true` mà không có mã vận đơn ⇒ `TransientFailure` + `0103`" do TC-12 đo, nhưng câu "Vi phạm ⇒ `TC-61`…`TC-63` đỏ" không kèm TC-12 | Thêm `TC-12` vào câu "Vi phạm ⇒" của BR-026 |
| 60 | P3 | §7.1 `ShipmentCreationFailedEto` (750) ↔ §3.2 #3 (205), §5.2 (396) | ETO mang `FailureKind` "**nguyên văn** từ adapter". Với ca không mã, adapter trả `FailureKind = None`, nên ETO mang `None` trong khi attempt là `TransientFailure` và `FailureCode = 0103`. Consumer (CSKH/REP-001) phân loại theo `FailureKind` sẽ thấy "None" cho một lần thất bại | Ghi ở §7.1: ca §3.2 #3 thì ETO mang `FailureKind = Transient` (khớp attempt), hoặc ghi rõ consumer phải phân loại theo `FailureCode` |
| 51 | P3 | TC-58 (c) (1116) | Ca "`VND` vs `VN` + `D`" không phải ca va của ghép trần (hai trường không kề nhau) | Dùng hai trường kề nhau, vd (`FromWardCode = "12"`, `ToProvinceCode = "3"`) vs (`"1"`, `"23"`) |
| 52 | P3 | §8.2 #9 (846) | "(§6.1 — ghép trần cho hai đơn khác cân cùng khoá)" thiếu vị ngữ | "ghép trần **sẽ** cho … — cấm" |
| 53 | P3 | Q7/Q7b (~1293), §11 bước 8 (938) | Còn ghi "`0101`–`0112`" trong khi đã có `0113` | Đổi thành `0101`–`0113` |
| 54 | P3 | §12 "Hãng timeout / 5xx" (968) | Phản hồi vẫn là "`202` hoặc lỗi có mã (tùy chọn)" dù `0113` có HTTP `502` | Chọn một, ghi vào 968 và E4 |
| 55 | P3 | §6.5 (738), F5 (~1318), hàng `D-89` mục đối chiếu (~1370) | Ghi `ResolveCarrierAddressCodeAsync` (`D-89`) "Chưa có". Đồ thị: có `ICarrierAddressResolver` (`CarrierAddressResolverContracts.cs:19-29`, `D-232`); cửa mã `D-110` vẫn 0 ký hiệu | Tách `D-89` ✅ có / `D-110` ⬜ chưa có |
| 56 | P3 | §6.3 `0102` (672), BR-020, E2, §12 (961) | Danh sách mã của cửa mã thiếu `0505`, và mã riêng `0510` của ca "> 1 `DaXacMinh`" (đồ thị: `TraNguoc` `CarrierAddressMappingResolver.cs:121-197`) | Ghi "mọi `BusinessException` của cửa mã ⇒ `0102`" + liệt kê `0505`, `0510` |
| 57 | P3 | §3.2 #1 (203) | "mọi attempt là `Rejected`" thiếu "có ≥ 1 attempt" như hàm (1) của `D-511` (⑥ (iii): rỗng ⇒ sai) | Thêm "có ≥ 1 attempt **và**" |
| 58 | P3 | §4.2 P2 (276), §12 Pha 2 (990) | `WHERE Status = Draft` không phủ đường job `SubmitFailed → Submitting` | `WHERE Status = @expected` |
| 38 | P3 | §6.3 ghi chú (666), §7.2 (779), F12(d) | Vẫn nói `SHP-002` ở dải cũ (`0001`–`0011`, "`0004`") | Sửa theo dải `02xx` |
| 44 | P3 | §6.4 ghi chú (688) ↔ jsonc | ABP Setting hay `ShippingHubOptions` — không rõ nguồn nào thắng | Ghi thứ tự ưu tiên |
| 16 | P3 | §12 (981), §9, §0 | `PaymentTransaction.cs:147`; BR-012 ghi `:313` | Đổi thành `:313` |
| 17 | P3 | F1 (~1314) | Mẫu grep có `Carrier`, khớp `modules/Address/**` | Bỏ `Carrier` |
| 18 | P3 | nhiều dòng | Trích dẫn dòng sang tài liệu khác bị trôi | Cập nhật số dòng |
| 19 | P3 | §3.2 #6 (208) ↔ #8 (210) | `Created → Cancelled` khai hai lần | Xoá hàng #8 |
| 21 | P3 | TC-38 (1096) | "0 lời gọi `ResolveCarrierAddressCodeAsync`" luôn đúng ở đường theo đơn | Đổi sang cửa mã `ByCode` |
| 22 | P3 | §1 NFR (117) ↔ §14.3 | §1 có 10 NFR; §14.3 ghi 12 | Thêm NFR-011/012 vào §1 |
| 23 | P3 | TC-04, TC-27, TC-28 | Gắn sai BR ở cột "Phủ" | TC-04 → BR-020/ADR-06; TC-27 → NFR-007; TC-28 → ADR-08 |
| 25 | P3 | §13 ghi chú, TC-29 | Kiểm theo `Forbidden`, nhưng `Forbidden` không có ba nhãn cần chặn | Kiểm theo whitelist `Allowed` |
| 26 | P3 | §11 bước 7 | Thiếu hằng `ShippingHubPermissions` ở module | Ghi rõ |
| 31 | P3 | §6.4 (701), §8.2 cột TTL | Không có chỗ áp TTL theo từng khoá | Ghi TTL là tham số toàn cục, hoặc bỏ cột |
| 33 | P3 | TC-50 ↔ Q20 | Input của TC-50 không ghi `TenantId = NULL` | Thêm vào Input |
| 35 | P3 | F5, hàng `D-89` mục đối chiếu | F5 bỏ sót cửa mã `D-110` + `IOrderShippingDirectory` (và sai thêm theo #55) | Sửa cùng #55 |
| 46 | P3 | TC-19 bảng ↔ mẫu §14.2 | Mẫu chỉ quét interface, thiếu `Otp`; `Cod` khớp cả `Code` | Quét cả class, thêm `Otp`, so theo ranh giới từ |

## Không kiểm được

- **Chỉ đọc các mục ORCH giao** cho v0.5.7. Số dòng của các P3 cũ sau dòng 1118 dời +1, sau 1357 dời +2 (ghi "~"). Các P3 này không đọc lại, chỉ chép trạng thái "còn" của vòng v0.5.6.
- **D4:** không có khối SQL mới; `psql` không có.
- **Code ShippingHub chưa tồn tại:** mọi ánh xạ vừa sửa là kế hoạch, chưa đối chiếu được với code.
- **§4.1 sơ đồ** (ngoài các mục đổi) không vẽ nhánh "thành công mà không có mã". Không đọc lại để xét.

## Vòng trước (vòng kiểm nhanh 13/12/2026, v0.5.6)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Các vòng trước đó: vòng 1 (5 P1, 11 P2), vòng 2 (2 P2), v0.5.3 (#37), v0.5.4 (#45 P2; P3 #20, #27, #42, #47, #48) — đã đóng. Bảng dưới là trạng thái các phát hiện của vòng v0.5.6, sau bản v0.5.7.

| # trước | Trạng thái | Mức lúc đó | Cách xác nhận (v0.5.7) |
|---|---|---|---|
| 49 | đã đóng | P2 | E3 115, BR-026 116, §3.2 #3/#4 205-206, §5.2 396, §6.3 673, §12 966, TC-12 1070: `SubmitFailed` + `TransientFailure` + `0103`, NÉM sau commit; grep `0103`+`Rejected` / `500` không còn chỗ nói ngược |
| 50 | đã đóng | P2 | TC-60 1118, TC-61 1119 tách dòng; `grep -c '^\| \*\*TC-'` = 67; `'\|\| \*\*TC-'` = 0 |
| 51 | còn (đã chép lên bảng "Phát hiện") | P3 | 1116 không đổi |
| 52 | còn (đã chép lên bảng "Phát hiện") | P3 | ngoài mục đổi |
| 53 | còn (đã chép lên bảng "Phát hiện") | P3 | ngoài mục đổi |
| 54 | còn (đã chép lên bảng "Phát hiện") | P3 | 968 không đổi |
| 55 | còn (đã chép lên bảng "Phát hiện") | P3 | ngoài mục đổi |
| 56 | còn (đã chép lên bảng "Phát hiện") | P3 | 672 không đổi |
| 57 | còn (đã chép lên bảng "Phát hiện") | P3 | 203 không đổi |
| 58 | còn (đã chép lên bảng "Phát hiện") | P3 | ngoài mục đổi |
| 38, 44, 16, 17, 18, 19, 21, 22, 23, 25, 26, 31, 33, 35, 46 | còn (đã chép lên bảng "Phát hiện") | P3 | ngoài mục đổi, không đọc lại |

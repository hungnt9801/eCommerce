# Doc review — SHP-001 Adapter GHN: tính phí và tạo vận đơn

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (v0.5.25; 1607 dòng; header dòng 27 khớp changelog dòng 1565-1566) · `docs/features/shipping/SHP-001-arch.md` (vòng 12; 606 dòng) |
| Ngày · vòng | 15/12/2026 · vòng kiểm nhanh phần sửa theo `D-511` (a′) / `D-555` ① / `D-559` (N262, hàng `W20-p`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | **Không đọc toàn văn.** ORCH giao kiểm nhanh, nên chỉ đọc các hunk của `git diff` và mục được nêu. SRS: 20-31, 101-120 (§1), 173-218 (§3), 381, 418 (§5.2), 761, 765 (§6.3), 890 (§7.3), 1083-1166 (§12, §13), 1221, 1242, 1250, 1270, 1272, 1280, 1292, 1300-1305 (§14), 1409-1411 (§14.3), 1457 (§14.4), 1488 (Q21), 1565-1566 (§15.4), 1587-1590 (đối chiếu Nhanh), 1606 (trạng thái triển khai). Arch: 1-22, 400-481 (§5.4-§6), 526-606 (§8-§10). `decisions.md`: dòng 539 (`D-511`), 583 (`D-555`), 587 (`D-559`), đọc nguyên văn |
| Máy | `check-feature-doc.ps1 -WP14` → KET QUA: DAT (16/16 heading, 28/28 BR có test ở §14, mục đối chiếu ở dòng 1570, 0 dòng `LOI`) · `npm --prefix tools run check:mermaid` → 215 khối, lỗi: 0 · `grep -c '^\| \*\*TC-'` = **99**, không có mã TC trùng |
| Đồ thị | graph: `mcp__codegraph__codegraph_explore "ShipmentAttempts ChacChanHangChuaTao JobDuocNhat SubmitFailedLaHapThu ShipmentSubmitRetryJob"`. Kết quả: `ShipmentAttempts.cs` 81 dòng; `ChacChanHangChuaTao` :18-31; `JobDuocNhat` :37-45 (biểu thức (b) ở :44); `SubmitFailedLaHapThu` :52-60 (biểu thức (b) ở :59); `ChoPhepTaoGenerationMoi` :67-80. `JobDuocNhat` có **3** chỗ gọi trong job: `XuLyTenantAsync` :180, `XuLyDongAsync` :265, `ThuLaiAsync` :323. Nhánh log `[SHP-RETRY-VUOT-TRAN]` + `0104` ở :265-271, chú thích ở :267 · graph: `codegraph_explore "ShipmentAppService ChoPhepTaoGenerationMoi VanDonCuChuaRoKetQua CreateShipmentAsync Pha 1 generation"`. Kết quả: `QuyetDinhVoiVanDonMoiNhatAsync` :273-291, gọi `ChoPhepTaoGenerationMoi` ở :280 (`traHangXacNhanKhongCo: false`), NÉM `0108` ở :283-288, trả hiện có ở :290; `InsertDraftOrFindExistingAsync` :212, gọi ở :222 và :258 · graph: `codegraph_explore "Shipment.ApplyCreateSubmitting SubmitAttemptsExceeded InvalidStatusTransition"`. Kết quả: `ApplyCreateSubmitting` :151; có test `E5_Submitting_tu_SubmitFailed_da_cham_tran_NEM_0104_duoi_tran_thi_di_tiep`; `0104` = `SubmitAttemptsExceeded`, `0105` = `InvalidStatusTransition`. Số dòng test đo lại bằng `sed`: `ShipmentAttemptsTests.cs` (177 dòng), `ShippingHubLat2hTests.cs` :418-494, `ShippingHubLat2f1Tests.cs` :540-556 |

Kết quả: **0 P1 · 0 P2 · 29 P3**. Trong đó 9 P3 mới (#61-#69) và 20 P3 cũ còn mở. Đóng 5 P3 cũ (#54, #56, #57, #58, #60).

Các điểm ORCH yêu cầu kiểm:

- **Vị từ "mọi attempt `Rejected`"** khớp nhau ở 3 nơi: SRS, arch và code đích.
  - Định nghĩa giống nhau: "≥ 1 attempt **và mọi** attempt `Rejected`", rỗng ⇒ sai, cấm xét "attempt cuối". Có ở BR-028 (116), §3.2 #1 (203), §3.2 #5 (207), Q21 (1488), arch §5.5 (425-443) và `ShipmentAttempts.cs:18-31`. Code hàm (1) đã đúng.
  - Biểu thức đích (a′) giống nhau ở arch §5.5 #2/#3, SRS §3.2 #1/#5 và `D-555` ①:
    - `JobDuocNhat = SubmitFailed ∧ count < max ∧ ¬ChacChan`;
    - `SubmitFailedLaHapThu = ChacChan ∨ (vượt trần ∧ tra hãng không có)`.
  - Tự tính lại đủ 5 ca của TC-95 (b) và 5 ca của TC-95 (c) theo biểu thức đích: khớp cột kỳ vọng.
- **Bảng chỗ sửa §5.5 của arch khớp code thật.** Mọi `file:dòng` ở các dòng #1-#5 và ở các mục "Không sửa" và "Điểm BE" đều đúng với cây hiện tại. Riêng arch ghi `ShipmentAppService.cs` **không** đổi; điều này đúng: `:280` uỷ quyền qua `ChoPhepTaoGenerationMoi`, và nhánh `0108` ở `:283` chỉ chạm khi vế hấp thụ sai. Code đo được vẫn ở (b) (`:44`, `:59`), khớp nhãn "Code đo N262 vẫn (b)" (arch 420, SRS 1590, 1606).
- **`D-559`** đã áp đủ 4 chỗ mà dòng quyết định yêu cầu:
  - SRS §12 "Vượt trần thử" (1110);
  - TC-96 (1303): thêm 4 vế log và negative control cho nhánh tách;
  - arch §5.5 dòng #5 và điểm BE #2 (445, 456);
  - arch §9.2/§9.3: đóng AQ9 (579, 586).

  §13 không đổi, đúng với `D-559` (3). Nhãn `[SHP-RETRY-TOAN-REJECTED]` và `[SHP-RETRY-VUOT-TRAN]` chỉ xuất hiện ở các chỗ này và ở changelog, và không chỗ nào gán ngược hai nhãn. Có một điểm lệch nhỏ với §1 E5 / §3.2 #5 (#61).
- **Không còn câu (b) ở dạng hiện hành.** Đã grep "vượt trần mới", "mọi `SubmitFailed`", "dưới trần bất kể", "chỉ sau vượt trần", "đang code", "code (b)", "vẫn (b)", "attempt cuối". Các chỗ còn chữ đều là chữ lịch sử hoặc nhãn "code hôm nay":
  - câu hỏi gốc Q21 (1488) — đã `Closed`;
  - cột "tài liệu cũ nói" ở dòng đối chiếu 1590 (v0.5.23);
  - dòng 1589 ("đóng v0.5.24");
  - nhãn "code hôm nay vẫn (b)" ở 1590, 1606 và arch 420;
  - danh sách test (b) cần lật ở arch 460.
- **§14.3:** "99 test case (97 phải pass + TC-01b + TC-87)" khớp 99 hàng TC; "28 BR" khớp máy (28/28). TC-14, 63, 65, 73 và 85 đã loại fixture toàn `Rejected`, nên không còn ca nào khoá hành vi (b).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Ràng buộc cấm "cấm xét attempt cuối", "cấm viết lại điều kiện `Rejected` ở app service/job/SQL": grep `attempt cuối`, `JobDuocNhat`, `SubmitFailedLaHapThu`, `dưới trần`, `vượt trần`, `0104` trên SRS, rồi đọc từng dòng trúng (115, 116, 183, 188, 203, 207, 381, 418, 761, 765, 890, 1099-1110, 1137, 1166, 1221, 1242, 1250, 1270-1305, 1411, 1488, 1590, 1606). Không chỗ nào yêu cầu "attempt cuối" hay đặt vị từ ngoài `ShipmentAttempts`. Còn một lệch: E5 / §3.2 #5 "vượt trần ⇒ `0104` + cảnh báo" ↔ §12 "kể cả đã vượt trần ⇒ `Information`, không `0104`" (#61) | 1 mới (#61) |
| D2 chéo tài liệu / code / D-xx | Đối chiếu `D-511` ①(1)-(4) ⑥(i)-(vi), `D-555` ①, `D-559` (1)-(3) với SRS và arch: khớp. Ánh xạ ca test của arch 460 khớp SRS (ii)=TC-63, (iii)=TC-95, (iv)=TC-96, (v)=TC-97, (vi)=TC-98. Bảng §5.5 khớp code qua 3 truy vấn đồ thị (xem dòng "Đồ thị"). Lệch số dòng: #63, #64, #67, #68. TC-35 lệch mã lỗi với aggregate (#69, ngoài mục đổi) | 5 mới (#63, #64, #67, #68, #69) |
| D3 cơ chế thực thi | BR-028 có TC-95…TC-98 (máy: 28/28) và có test quét "chỗ duy nhất" (`ShipmentAttemptsTests.cs:147`, `ShippingHubLat2f1Tests.cs:547`, đã mở đúng dòng). Hành vi mới của `D-559` có TC-96 bảo vệ ở ca dưới trần. Ca "toàn `Rejected` **đã** vượt trần ⇒ `Information`" thì không ca nào đỏ (#62) | 1 mới (#62) |
| D4 SQL chạy được | Diff v0.5.24/v0.5.25 và arch vòng 11/12 không thêm khối `sql`/`bash`/`powershell` | không có khối sql mới (chưa chạy psql) |
| D5 test/probe/tệp có thật | Đã mở đúng dòng các tham chiếu sau. Tất cả có thật và đúng tên:<br>• `ShipmentAttemptsTests.cs`: :21-42, :69-75, :97-107, :106, :134, :146-176, :147;<br>• `ShippingHubLat2hTests.cs`: :422-437, :435-436, :482-492, :488, :492;<br>• `ShippingHubLat2f1Tests.cs`: :547.<br>Ca `TC73_Vuot_tran_0104__…` dùng attempts rỗng (`Assert.Empty(bo.Attempts.TatCa)`), nên đúng là nhánh cũ của `D-559`. Có một lệch: TC-96 ghi `:425-437` (#63) | 0 mới (đã tính ở D2) |
| D6 nhãn tin cậy | TC-95 🔶: phần (a), (d) ✅ có tệp:dòng thật; (b), (c) ⬜. TC-96/97/98 ⬜ `qa` `W20-p`. Hàm (1) ✅ ở 1590/1606 đúng code. Arch §10 (605) khẳng định "không dời số dòng ở tệp khác", nhưng điều này đã sai sau `D-559` (#65) | 1 mới (#65) |
| D7 14 quy tắc + đối chiếu Nhanh | #3 (guard sai thì làm gì): §3.2 #1 (i)/(ii) và #5 ghi đủ nhánh. #11-#14: Mermaid 0 lỗi; cạnh 183/188 không có `;` hay `<…>`. Mục đối chiếu có hàng `D-511 / D-555 / D-559` (1590). Header v0.5.25 khớp changelog. Đường lùi A8 của arch chưa nhắc nhánh log (#66) | 1 mới (#66) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 61 | P3 | SRS §1 E5 (115), §3.2 #5 cột "Nếu vi phạm" (207) ↔ §12 "Vượt trần thử" (1110) | E5 và §3.2 #5 vẫn ghi vô điều kiện "vượt trần ⇒ `0104` + cảnh báo". Trong khi đó §12 và `D-559` (1) ghi vận đơn toàn `Rejected` **kể cả đã vượt trần** ⇒ log `Information` `[SHP-RETRY-TOAN-REJECTED]`, **không** `0104`. BE đọc §3.2 #5 có thể xét vượt trần trước, làm nhánh mới chỉ chạy dưới trần | Thêm vào E5 và §3.2 #5 cột "Nếu vi phạm": "(trừ vận đơn mọi attempt `Rejected` — `Information` `[SHP-RETRY-TOAN-REJECTED]`, không `0104`; §12, `D-559`)" |
| 62 | P3 | SRS TC-96 (1303) ↔ §12 (1110), arch §5.5 BE #2 (456) | Hành vi "toàn `Rejected` **đã** vượt trần ⇒ `Information`, không `0104`" (dữ liệu ghi dưới (b)) không có ca nào đỏ. TC-96 chỉ gieo `SubmitAttemptCount = 1`, còn ca `TC73_Vuot_tran_0104__…` gieo attempts rỗng. Cài sai thứ tự (xét `count ≥ max` trước) vẫn xanh | Thêm một biến thể Input vào TC-96 (không thêm ca, đúng `D-559` (2)): `SubmitAttemptCount = 5 = Max`, attempts `[Rejected ×5]` ⇒ cùng 4 assert log |
| 63 | P3 | SRS TC-96 (1303) ↔ arch §5.5 BE #2 (456) | Tham chiếu ca vượt trần lệch nhau: SRS ghi `ShippingHubLat2hTests.cs:425-437`, arch ghi `:422-437`. Đã đo bằng `sed`: `[Fact]` ở :422, tên ca ở :423, assert `Warning` ở :435-436 | Thống nhất là `:422-437` |
| 64 | P3 | SRS "Trạng thái triển khai" hàng `W20-p` (1606) | Ghi "job gọi vị từ ở `ShipmentSubmitRetryJob.cs:180`, `:323`", thiếu `:265`. Đồ thị cho thấy 3 chỗ gọi `JobDuocNhat` (`XuLyTenantAsync` :180, `XuLyDongAsync` :265, `ThuLaiAsync` :323), và arch 451 cũng liệt kê 3 chỗ | Thêm `:265` |
| 65 | P3 | Arch §10 gạch "Vòng 11" (605) | Câu "`W20-p` đổi 2 biểu thức ở `ShipmentAttempts.cs` **không** dời số dòng ở tệp khác" sai sau `D-559`. `W20-p` còn thêm khối `if` vào `ShipmentSubmitRetryJob.cs:265-271`, nên mọi số dòng job sau :271 sẽ dời: :322-324, :323, :334-370, :338, :356-358, :360-370, :381 ở §5.5 | Sửa câu: "số dòng `ShipmentSubmitRetryJob.cs` sau :271 dời theo khối `if` của `D-559`; `rev` đo lại" |
| 66 | P3 | Arch §5.5 "Đường lùi (A8)" (462) | Ghi "revert commit `W20-p` (2 biểu thức + test)", thiếu nhánh log `D-559` (dòng #5 của bảng). Đường lùi riêng có ở 456, nhưng A8 là câu tổng | Đổi thành "(2 biểu thức + nhánh log #5 + test)" |
| 67 | P3 | Arch §5.4 as-built (410-416), §6 (477) | Số dòng `ShipmentSubmitRetryJob.cs` lệch +1 so với cây hiện tại (commit `fe69c14c`, N255, đã thêm dòng). Cụ thể, tài liệu ghi → thực tế:<br>• class `:38` → :39;<br>• `ChayAsync` `:121` → :122;<br>• `XuLyDongAsync` `:253` → :254;<br>• `MaxThuLaiMoiNhip` `:46`/`:273` → :47/:274;<br>• so tuổi `:279` → :280;<br>• `XuLySubmittingMoCoiAsync` `:436` → :437;<br>• `DungPipeline` `:498` → :499;<br>• metric `:415`/`:420`/`:427`/`:432`/`:455` → :416/:421/:428/:433/:456.<br>Dòng 477 có sửa ở vòng 11 nhưng giữ số cũ | Đo lại sau khi `W20-p` xong (vì #65 cũng làm dời số dòng) |
| 68 | P3 | SRS §1 E8 (115), §13 `shipping_fee_discrepancy_total` (1164), TC-85 (1292) | Tham chiếu khối so lệch phí ở job ghi `ShipmentSubmitRetryJob.cs:417` / `:417-420`. Thực tế: :417 là dòng trống, khối nằm ở :418-422 | Đổi thành `:418-422` (đo lại sau `W20-p`) |
| 69 | P3 | SRS TC-35 (1242), ngoài mục đổi | Kỳ vọng "`SubmitFailed` (đã vượt trần) → `BeginSubmit` ⇒ `0105`". Theo đồ thị, aggregate NÉM `0104` (test `E5_Submitting_tu_SubmitFailed_da_cham_tran_NEM_0104_duoi_tran_thi_di_tiep`; arch 450 ghi `Shipment.cs:159-164`) | Tách TC-35: `Cancelled` ⇒ `0105`; `SubmitFailed` vượt trần ⇒ `0104` (E5) |
| 59 | P3 | BR-026 (116) | Câu "Vi phạm ⇒ `TC-61`…`TC-63` đỏ" vẫn không kèm TC-12 | Thêm `TC-12` |
| 51 | P3 | TC-58 (c) | Ca "`VND` vs `VN` + `D`" không phải ca va của ghép trần | Dùng hai trường kề nhau |
| 52 | P3 | §8.2 #9 | "(§6.1 — ghép trần cho hai đơn khác cân cùng khoá)" thiếu vị ngữ | "ghép trần **sẽ** cho … — cấm" |
| 53 | P3 | Q7/Q7b (1474) | Còn ghi "`0101`–`0112`" trong khi đã có `0113` (grep 15/12) | Đổi thành `0101`–`0113` |
| 55 | P3 | §6.5, F5, hàng `D-89` mục đối chiếu | `D-89` ghi "Chưa có", trong khi `ICarrierAddressResolver` đã có (không đọc lại vòng này) | Tách `D-89` ✅ / `D-110` |
| 38 | P3 | §6.3 ghi chú (751), §7.2, F12(d) | Vẫn ghi dải `SHP-002` cũ `0001`–`0011` (grep 15/12, dòng 751) | Sửa theo dải `02xx` |
| 44 | P3 | §6.4 ghi chú ↔ jsonc | Không rõ Setting hay options thắng (không đọc lại) | Ghi thứ tự ưu tiên |
| 16 | P3 | §12 (1124) | `PaymentTransaction.cs:147`, trong khi BR-012 ghi `:313` (grep 15/12) | Đổi thành `:313` |
| 17 | P3 | F1 | Mẫu grep có `Carrier`, khớp cả `modules/Address/**` (không đọc lại) | Bỏ `Carrier` |
| 18 | P3 | nhiều dòng | Trích dẫn dòng sang tài liệu khác bị trôi (không đọc lại) | Cập nhật số dòng |
| 19 | P3 | §3.2 #6 (208) ↔ #8 (210) | `Created → Cancelled` khai hai lần (đọc 15/12, vẫn còn) | Xoá hàng #8 |
| 21 | P3 | TC-38 | "0 lời gọi `ResolveCarrierAddressCodeAsync`" luôn đúng (không đọc lại) | Đổi sang cửa mã `ByCode` |
| 22 | P3 | §1 NFR (117) ↔ §13/§14.3 | §1 có 10 NFR; §13 và §14.3 có 12 (đọc 15/12, vẫn còn) | Thêm NFR-011/012 vào §1 |
| 23 | P3 | TC-04, TC-27, TC-28 | Gắn sai BR ở cột "Phủ" (không đọc lại) | TC-04 → BR-020/ADR-06; TC-27 → NFR-007; TC-28 → ADR-08 |
| 25 | P3 | §13 ghi chú, TC-29 | Kiểm theo `Forbidden` thay vì `Allowed` (không đọc lại) | Kiểm theo whitelist `Allowed` |
| 26 | P3 | §11 bước 7 | Thiếu hằng `ShippingHubPermissions` ở module (không đọc lại) | Ghi rõ |
| 31 | P3 | §6.4, §8.2 cột TTL | Không có chỗ áp TTL theo từng khoá (không đọc lại) | Ghi TTL toàn cục, hoặc bỏ cột |
| 33 | P3 | TC-50 ↔ Q20 | Input không ghi `TenantId = NULL` (không đọc lại) | Thêm vào Input |
| 35 | P3 | F5, hàng `D-89` | Bỏ sót cửa mã `D-110` + `IOrderShippingDirectory` (không đọc lại) | Sửa cùng #55 |
| 46 | P3 | TC-19 ↔ mẫu §14.2 | Mẫu chỉ quét interface, thiếu `Otp`; `Cod` khớp cả `Code` (không đọc lại) | Quét cả class, so theo ranh giới từ |

## Không kiểm được

- **Không đọc toàn văn** (ORCH giao kiểm nhanh): danh sách dòng đã đọc ở bảng đầu. Các mục ngoài diff (§0, §2, §4, §6.1-§6.2, §6.4-§6.5, §8, §9, §10, §11, §14.2 ngoài dòng grep, §15.1 trừ Q21, §15.2-§15.3; arch §1-§5.3, §7) không đọc lại. Các P3 cũ ghi "không đọc lại" chỉ được chép trạng thái "còn".
- **D4:** không có khối SQL mới; không chạy psql.
- **Code (a′) chưa có:** `JobDuocNhat` và `SubmitFailedLaHapThu` còn (b), nhánh log `D-559` chưa có. TC-96…TC-98 ⬜. Vì vậy chưa đo được hành vi thật; chỉ đối chiếu được chỗ sửa với code hiện tại.
- `Shipment.cs:151-169` (arch 450): chỉ có kết quả đồ thị (tên phương thức, tên test `0104`), chưa mở từng dòng :159-164.

## Vòng trước (vòng kiểm nhanh 13/12/2026, v0.5.7)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Vòng v0.5.7 có 0 P1 · 0 P2 · 25 P3. Các vòng trước đó (vòng 1: 5 P1, 11 P2; vòng 2: 2 P2; v0.5.3; v0.5.4; v0.5.6 với #49, #50 P2) đã đóng.

| # trước | Trạng thái | Mức lúc đó | Cách xác nhận (v0.5.25) |
|---|---|---|---|
| 54 | đã đóng | P3 | §12 "Hãng timeout / 5xx" (1107) nay ghi `502` (mã `0113`); grep "`202` hoặc" = 0 |
| 56 | đã đóng | P3 | §12 (1098) và BR-020 (116) liệt kê `0505`, `0510` và "mọi `BusinessException` của cửa mã" |
| 57 | đã đóng | P3 | §3.2 #1 (203) ghi "có ≥ 1 attempt **và mọi** attempt là `Rejected`" |
| 58 | đã đóng | P3 | §12 Pha 2 (1133) ghi `WHERE Status = @expected`. `WHERE Status = Draft` còn ở 967 và 1136, nhưng chỉ cho đường huỷ từ `Draft` (đúng) |
| 60 | đã đóng | P3 | §7.1 (853): `ShipmentCreationFailedEto.FailureKind` suy từ `ShipmentFailureMapper` (`D-130` (3)(4)) |
| 59 | còn (đã chép lên bảng "Phát hiện") | P3 | 116 vẫn ghi "Vi phạm ⇒ `TC-61`…`TC-63`" |
| 53, 38, 16, 19, 22 | còn (đã chép lên bảng "Phát hiện") | P3 | grep/đọc 15/12 vẫn thấy |
| 51, 52, 55, 44, 17, 18, 21, 23, 25, 26, 31, 33, 35, 46 | còn (đã chép lên bảng "Phát hiện") | P3 | ngoài mục đổi, không đọc lại |

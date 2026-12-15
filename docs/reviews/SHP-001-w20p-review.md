# Review code `SHP-001` hàng `W20-p` (WP-20, phiên N262) — 16/12/2026

- Nhánh: `feat/gd3-wp20-va-d511` · phạm vi **duy nhất** `git diff f85201d9..HEAD` · head `dab4f6ca`
- Diff: 6 tệp, `+548/−34` (≈ 582 dòng; 0 migration) — 2 tệp mã (`ShipmentAttempts.cs` Domain, `ShipmentSubmitRetryJob.cs` Application), 3 tệp test, 1 testplan. Trong trần K-04.
- Hợp đồng đối chiếu: `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (BR-SHP-001-028, TC-63, TC-95…TC-98), `SHP-001-arch.md` §5.5,
  `D-511`, `D-555` ①, `D-559` (dòng 539/583/587 của `docs/nhanh/decisions.md`).
- graph: codegraph_explore "ShipmentAttempts ChacChanHangChuaTao SubmitFailedLaHapThu JobDuocNhat callers" -> hàng đợi bận (timeout 45s); xác nhận thay bằng `Grep` toàn `modules/ShippingHub` + `Read` đúng dòng (ghi ở cột bằng chứng).

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | **Đúng (a′).** `ShipmentAttempts.cs:45-47` `JobDuocNhat = SubmitFailed && count < max && !ChacChanHangChuaTao` ; `:62` `SubmitFailedLaHapThu = ChacChanHangChuaTao \|\| (vuotTran && traHangXacNhanKhongCo)` — khớp `D-555` ① (nới vế vượt trần chỉ cho toàn `Rejected`, phần còn lại `D-109` (4) giữ). `ChacChanHangChuaTao` (`:19-32`) **không đổi**: rỗng ⇒ false, xét **mọi** attempt (không "attempt cuối") ⇒ lịch sử lẫn `[Transient, Rejected]` luôn false ⇒ guard chỉ cho `Generation + 1` khi vượt trần **và** tra hãng xác nhận không có (GHN không có lookup ⇒ `traHangXacNhanKhongCo: false` cứng ở `ShipmentAppService.cs:280`) ⇒ ném `0108` (`:283-288`). **Một chỗ** nhắc `ShipmentAttemptResult.Rejected`: `Grep` toàn `modules/ShippingHub` ⇒ chỉ `ShipmentAttempts.cs:27` (+ `ShipmentFailureMapper.cs:74` được phép) — job chỉ gọi hàm thuần (`ShipmentSubmitRetryJob.cs:180, 265, 269, 332`). |
| A. T3 — nguy cơ hai vận đơn thật | **Không có đường.** Dưới trần, `JobDuocNhat` và `SubmitFailedLaHapThu` là **phủ định đúng của nhau** theo `ChacChanHangChuaTao` ⇒ không tồn tại trạng thái mà job vừa được nhặt Gen N vừa cho người tạo Gen N+1 (khoá bằng `TC95_BR028_nhat_quan_giua_ba_ham…`). Hai đường cùng giữ khoá `ShippingHubLockKeys.ShipmentCreate(tenant, orderId)` (`ShipmentAppService.cs:134`, job `ShipmentSubmitRetryJob.cs:321`), job **đọc lại dưới khoá** và xét lại `JobDuocNhat` (`:331-333`). Attempt append-only ⇒ một khi đã có `TransientFailure` thì không bao giờ thành "toàn Rejected". |
| A. Nhánh log `D-559` | `ShipmentSubmitRetryJob.cs:265-281`: chỉ tách **log** trong nhánh `!JobDuocNhat` — cả hai nhánh `continue`, không gọi hãng/không xin khoá/không đổi đếm ⇒ **0 đổi hành vi**. Toàn Rejected ⇒ `LogInformation` `[SHP-RETRY-TOAN-REJECTED]`, **không** truyền `SubmitAttemptsExceeded` (0104). Còn lại ⇒ `LogWarning` `[SHP-RETRY-VUOT-TRAN]` + 0104 **nguyên văn** (so với dòng `-` của diff: template, tham số giống từng ký tự). Áp cả toàn Rejected đã vượt trần — đúng `D-559` ①. Gauge `:180` dùng chung `JobDuocNhat` ⇒ tự loại vận đơn toàn Rejected — đúng `D-559` (0 metric mới). |
| A. Máy trạng thái / mã lỗi | 0 mã lỗi mới, 0 nhánh trạng thái mới; `0108` vẫn ném ở nhánh vượt trần không hấp thụ. |
| B. Tiền, tồn kho, dữ liệu | Không chạm tiền/tồn. **0 migration, 0 cột, 0 enum** (diff không có tệp `Migrations/`, `*Configuration*`, enum). Thay đổi dữ liệu-hành vi có chủ đích: vận đơn `SubmitFailed` toàn Rejected dưới trần (dữ liệu cũ ghi dưới (b)) thôi được job thử lại — đúng `D-555` ①. |
| C. Bảo mật & multi-tenant | Không đổi app service/controller/`[Authorize]`/permission; không `IgnoreQueryFilters` mới. Log mới chỉ chứa `ShipmentId`, đếm, trần — không token/PII. Test tích hợp đặt `ApiToken = "tok-bi-mat-qa"` giả, không secret thật. |
| D. Test | Ca lật còn đòi **đúng ngữ nghĩa (a′)**, không nới: `TC73_D511_a` giờ đòi 0 lời gọi hãng/đếm 1/1 attempt (trước: 1 lời gọi/`Created`); `TC95_c_D511_a` đòi true **và** thêm assert lẫn/rỗng dưới trần vẫn false kể cả `traHangKhongCo = true`; `BR022…(2,5,true,true)` false⇒true + 2 dòng đối chứng. Bảng chân trị `TC95_b` ×9/`TC95_c` ×6 phủ đủ fixture TC-95 SRS (b)(c). `TC96` (soLan 1 và 5) đòi đủ assert `D-559` + 0 đọc đơn/0 cửa mã (cửa mã giả **ném** nếu bị gọi)/0 khoá/gauge 0; đối chứng Transient + nhánh còn lại giữ Warning+0104. `TC98_b/c` chặn đột biến "attempt cuối". Đếm unit: +18 (`ShipmentAttemptsTests`) +6 (`ShippingHubLat2hTests`) = **+24** ⇒ 5174 → 5198 khớp testplan; không ca nào bị xoá/skip. Test tích hợp `ShippingHubW20pHostTests`: mỗi ca `orderId = Guid.NewGuid()` ⇒ dữ liệu cô lập; `DatCarrierAsync` là `UPDATE` cùng giá trị ⇒ idempotent, chạy lại được; app service THẬT (khoá Redis, idempotency, UoW `isTransactional: false` như controller), provider kịch bản đếm lời gọi, không "allow all". |
| D. Negative control | Testplan §4: NC-a…NC-d đỏ ở **assert** (log ghi 0 `error CS`), NC-a chạy lại bằng script chính thức sau commit (`N262-NC-a-orch`, 6/25 đỏ → 25/25 xanh). NC-d (vị từ "attempt cuối") làm đỏ cả unit lẫn integration — đúng mối lo T3. |
| D. Testplan khớp thực tế | Bảng BR→test, số ca, 6 ca lật, tên ca khớp diff (đã đối chiếu tên method từng ca). |
| D. REV tự chạy | `dotnet test test/eCommerce.Tests --nologo --filter "FullyQualifiedName~ShipmentAttemptsTests\|FullyQualifiedName~ShippingHubLat2hTests"` ⇒ exit 0, `Failed: 0, Passed: 88, Total: 88`. |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P3 | `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md:1302-1305` | Cột trạng thái TC-95 (b)(c), TC-96, TC-97, TC-98 vẫn ghi `⬜ qa W20-p` dù code + test đã có ở diff này. | `Grep "TC-95"` SRS dòng 1302: "(b), (c) ⬜ `qa` `W20-p`"; TC-96/97 "⬜ `qa` `W20-p`". | `ba` đánh dấu ✅ + `file:dòng` test ở bước đóng hàng/đóng phiên (ngoài diff code, không chặn). |
| 2 | P3 | `test/eCommerce.IntegrationTests/ShippingHubW20pHostTests.cs` (ca `TC97_TC63…(soLan: 5)`) | SRS TC-63 mô tả fixture "các attempt đều `Rejected`, **một dòng mang `0402`**" (D-130 (iv): mã cấu hình/xác thực vẫn là Rejected); ca tích hợp chỉ gieo một attempt `Rejected(0102)`. Vị từ không xét mã lỗi nên không sai hành vi, nhưng chưa khoá đúng điểm "kể cả mã cấu hình/xác thực". | diff: `GieoSubmitFailedAsync(orderId, soLan, (Rejected, Ma0102))`; SRS dòng 1270. | Thêm một attempt `Rejected` mang `eCommerce:Shipping:0402` vào fixture `soLan: 5` (hoặc ghi rõ ca unit nào đã phủ `0402`). |
| 3 | P3 | `test/eCommerce.Tests/ShippingHub/ShippingHubLat2hTests.cs` (`TC96…` Theory, `TC96_doi_chung`, `TC96_nhanh_con_lai`) | `D-559` (2) ghi "không thêm ca mới — mở rộng assert TC-96 (số ca không đổi)"; QA thêm 4 ca TC-96 (Theory ×2 + 2 đối chứng). Có lợi (số ca chỉ tăng, ca `soLan: 5` theo docreview P3 #62), nhưng lệch chữ của dòng DEC mà không ghi dẫn chiếu. | testplan §4 dẫn "P3 #62 của docreview" nhưng `D-559` không được bổ sung. | Ghi một câu ở testplan/handover rằng việc thêm ca là vượt yêu cầu `D-559` (2), không phải trái; không cần sửa code. |
| 4 | P3 | `docs/tests/SHP-001-testplan.md` §4 | NC-b, NC-c, NC-d chỉ có bằng chứng chạy **thủ công** (`artifacts/n262-nc/*.log`, ngoài git); chỉ NC-a được ORCH chạy lại bằng `negative-control.ps1` (dòng `N262-NC-a-orch`). | testplan dòng 85 (chỉ NC-a) + §4 "làm THỦ CÔNG". | ORCH chạy lại NC-b (guard về (b)) và NC-d ("attempt cuối") bằng script chính thức trước G5 — hai đột biến này là bằng chứng trực tiếp cho T3. |

Không có P1, không có P2.

## Chưa kiểm

- Không tự chạy `dotnet build eCommerce.slnx --no-incremental`, toàn bộ unit (5198) và integration `ShippingHubW20pHostTests` (cần Docker) — dựa số đo testplan §5 + dòng NC của ORCH; ORCH chạy lại ở cổng.
- Không rà các đường **thủ công** khác có thể gửi lại một vận đơn `SubmitFailed` cũ không phải mới nhất (`ShipmentManualReconcileService`, `ShipmentOverrideService`) — không đổi trong diff này, đã review ở chuỗi trước.
- Không kiểm phần còn lại của WP-20 (ngoài `f85201d9..HEAD`) theo giao việc.

## Kết luận

Hai vị từ đổi đúng một biểu thức mỗi hàm theo (a′); điều kiện `Rejected` vẫn ở **một chỗ**; lịch sử lẫn không thể bị coi là "chắc chắn hãng chưa tạo" (hàm (1) không đổi, khoá + đọc lại dưới khoá giữ nguyên) ⇒ không có đường sinh hai vận đơn thật. Nhánh log `D-559` không đổi hành vi, Warning cũ giữ nguyên văn. Test lật đúng nghĩa, số ca tăng +24, NC đỏ ở assert.

VERDICT: PASS

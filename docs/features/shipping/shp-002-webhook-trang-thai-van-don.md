# `SHP-002` — Webhook trạng thái vận đơn & đối soát

> ⚠️ **CẢNH BÁO BẢO MẬT ĐÃ BIẾT (đọc trước mọi mục khác):** webhook của **GHTK KHÔNG có HMAC**.
> Bằng chứng trong repo: `docs/business-modules-proposal.md:549` — *"Webhook GHTK không có HMAC được tài liệu hoá (chỉ `hash` trên URL) — yếu hơn GHN"*;
> `docs/implementation-plan.md:202` và `docs/implementation-plan.md:295` (bảng rủi ro, mức 🟠 **vừa**) cùng ghi nhận.
> `docs/templates/feature-design-template.md:289` cũng yêu cầu: nếu NCC không có chữ ký thì **phải nêu biện pháp bù**.
> ⇒ Toàn bộ thiết kế ở tài liệu này được xây theo nguyên tắc **"webhook là GỢI Ý, không phải SỰ THẬT"** (xem §0.1 D1/D2).

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `SHP-002` |
| **Module** | **ShippingHub** — dự kiến tạo mới `modules/ShippingHub/eCommerce.ShippingHub.{Domain, EntityFrameworkCore, Application.Contracts, Application}` (hiện **chưa tồn tại** — xem §15.2 F1) |
| **Giai đoạn** | **GĐ3** theo lộ trình chính `05` + `07` (`D-69`; trước đây GĐ2 — `docs/implementation-plan.md:115` là lịch sử). Thuộc 18 tài liệu cổng `WP-14` (`D-71`) |
| **Ưu tiên** | **Must have** (không có nó thì đơn giao xong **không bao giờ** được đóng, COD không bao giờ được ghi nhận) |
| **Trạng thái** | 🟡 `Draft` — chờ review |
| **Người viết / người review** | *(điền)* / **Kiến trúc trưởng + người đã liên hệ GHN/GHTK** |
| **Phiên bản / ngày** | `v0.4.23 — 26/12/2026` (v0.4.23 sửa docreview `REP-002-arch` #12, #13; §15.4); `v0.4.22 — 26/12/2026` (v0.4.22 sửa docreview vòng 8 #51–#58; §15.4); `v0.4.21 — 26/12/2026` (v0.4.21 sửa chữ §7.1: Sales chưa có consumer `ShipmentDeliveredEto`; §15.4); `v0.4.20 — 26/12/2026` (v0.4.20 áp `D-567` (4)(5), `D-610`: cột `ShpShipments.ProviderDeliveredAtUtc`, cổng đọc `IDeliveredShipmentReader` — chờ người ký lại trước `W32-2`; §15.4); `v0.4.19 — 15/12/2026` (v0.4.19 áp `D-550`/`D-551`/`D-552` — tài liệu trước code: cờ `IsConfirmedByCarrier` chặn xác nhận ở đối soát, ngoại lệ + kẹp mốc #14, masker duyệt cây JSON, nợ chặn đầu hàng job nhặt lại; TC-54…TC-57, §15.4); `v0.4.18 — 15/12/2026` (v0.4.18 áp `D-549` — §14.1 TC-20 Integration + giới hạn, khe N257 ✅, "Còn mở" TC-27/TC-40 container; §6.1/TC-53 chữ `NotEligible` muộn `IsReplay`, §15.4); `v0.4.17 — 15/12/2026` (v0.4.17 chữ as-built FE `W21-3` `48a648a0` — §10 nhãn nguồn + timeline chỉ đọc, `D-537`, §15.4); `v0.4.16 — 15/12/2026` (v0.4.16 sửa hẹp N255/WP-21: docreview vòng 7 #43–#47 — §14.1 phủ `W21-2e` + 4 khe còn mở, nhãn as-built `d6b6d55a` + test N255, mốc dòng theo HEAD, ngoại lệ `D-547` ở §5.2/§6.2 — §15.4); `v0.4.15 — 14/12/2026` (v0.4.15 áp `D-548` — 8 DTO, Resolve idempotent + khoá, 2 chặn `400` ánh xạ, audit `D-530`; code `W21-2e` ở `d6b6d55a` — §15.4); `v0.4.14 — 14/12/2026` (v0.4.14 áp `D-547` — Q14 gọi hãng thất bại khi hấp thụ giữa chừng ⇒ `CarrierFailed`, §15.4); `v0.4.13 — 14/12/2026` (v0.4.13 sửa hẹp N254/WP-21: docreview vòng 6 #34 P2 phủ TC-53 (f)(g), #33 `NotEligible` muộn, #41, #39/#40, #42 — §15.4); `v0.4.12 — 14/12/2026` (v0.4.12 chữ as-built `W21-2d` `938239a0` — `D-546`, §15.4); `v0.4.11 — 14/12/2026` (v0.4.11 chữ trạng thái as-built `W21-2d0` `8bbc6b71` — `D-545` Q13, §15.4); `v0.4.10 — 14/12/2026` (v0.4.10 áp `D-545` Q12/Q13 + SRS-delta S25 — N252/WP-21 `W21-2`, §15.4); `v0.4.9 — 14/12/2026` (v0.4.9 sửa chữ as-built N252/WP-21 `W21-2b`/`2c2` — §15.4); `v0.4.8 — 14/12/2026` (v0.4.8 sửa hẹp N248/WP-21: docreview vòng 5 P3 #31 §6.2 `0205` thêm `409` đường Web Admin, #32 §5.2 câu đầu trigger theo hành vi); `v0.4.7 — 14/12/2026` (v0.4.7 sửa hẹp N247/W21-1: áp SRS-delta S14–S24 của `SHP-002-arch.md` §9.1 theo `D-539`/`D-540`/`D-541` — `Rejected` `0210`, sửa tay `Cancelled` ⇒ `0206`, guard đường tay + `ReconcileResultDto`, hai trigger — chờ DOCREV); `v0.4.6 — 14/12/2026` (v0.4.6 sửa hẹp N247/W21-1: docreview vòng 4 #24 theo `D-538` — đường bắt kịp mọi consumer tiền/chứng từ/trạng thái ở §7.1 + §15.1 Q11; P3 #25–#28; #29/#30 ở `shp-001` v0.5.23 — chờ DOCREV); `v0.4.5 — 14/12/2026` (v0.4.5 sửa hẹp N247/W21-1 lượt 3: áp SRS-delta S1–S13 của `SHP-002-arch.md` §9.1 + `D-536` (AQ1–AQ4) + `D-537` — khoá `shipment-create` ở B2/B3/sửa tay khi `Created`, phân loại ETO, mã tenant `host`, `UnmatchedEvent` giữ chỗ, `ShipmentEventDto`, TC-44…TC-53 — chờ DOCREV G1); `v0.4.4 — 14/12/2026` (v0.4.4 sửa hẹp N247/W21-1 vòng 2: P3 #13–#22 của docreview vòng 3 — phục hồi `23505` ở `ShpDiscrepancies` cho job và B2, UoW mỗi vận đơn, TC-42/TC-43, điều kiện cờ + R6, quyền vào `eCommerceConsts.Permissions.Shipping`); `v0.4.3 — 14/12/2026` (v0.4.3 sửa hẹp N247/W21-1: cờ `ShippingHub:Workers:Enabled` `D-534`, P3 #3/#8–#12 của docreview kiểm nhanh, `D-533` (6) — chờ DOCREV G1); `v0.4.2 — 14/12/2026` (v0.4.2 sửa docreview vòng 2 #1/#2 — N246, W21-0); `v0.4.1 — 13/12/2026` (v0.4.1 áp `D-525` — route `/api/v1/shipping`; v0.4 áp SRS-delta S9 của `SHP-001-arch.md` — sửa sau tạm duyệt, chờ DOCREV kiểm nhanh `D-141`, `D-513` (1)); trước đó `v0.3 — 20/11/2026` (đối chiếu mô hình Nhanh, `WP-14` ①; sửa theo docreview vòng 1) |
| **Tài liệu liên quan** | `SHP-001` (adapter GHN: tính phí, tạo vận đơn) · `SHP-003` (COD, ⚠️ GHN đổi COD cần OTP) · `SHP-004` (adapter GHTK) · `SHP-001` §5.2 (cùng bảng `ShpShipments`, `D-108`/`D-109`) · `SAL-006` (RMA đơn giao vận, `D-70`) · `XC-001` (Money) · `XC-002` (outbox/inbox, idempotency) · `XC-003` (khoá phân tán) · `XC-004` (phân quyền/tenant) · `XC-005` (log/metric) · `XC-006` (thuế) · `SAL-003` (state machine 4 trục) · `REC-003` (đối soát COD) · `ACC-001` (xuất liệu kế toán) · `REP-001` (read-model) |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `SHP-002` chốt **cách hệ thống tiếp nhận trạng thái vận đơn từ hãng vận chuyển** (webhook),
**cách chuyển nó thành trạng thái vận đơn nội bộ** (state machine **ném lỗi** khi chuyển sai), và
**cách phát hiện khi webhook nói dối hoặc biến mất** (job đối soát chủ động).

**Vì sao tài liệu này phải tồn tại (không phải thủ tục):** webhook vận đơn là **biên vào duy nhất** mà
một bên thứ ba **có thể giả mạo** trong luồng bán hàng. Với GHTK, **không có HMAC** (xem cảnh báo đầu tài liệu).
Nếu ta tin webhook một cách ngây thơ thì hậu quả **không dừng ở dữ liệu sai**:

| Nếu tin webhook vô điều kiện | Hệ quả thật |
|---|---|
| Webhook giả `Delivered` cho đơn **chưa giao** | Trục thực hiện của đơn sang `FulfillmentStatus.Delivered` ⇒ `Order.Status` suy ra `Completed` (`modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs:304`, `D-08`) ⇒ **doanh thu được ghi nhận** trong báo cáo và **có thể sinh hoá đơn** (`EINV-001`) ⇒ sai lệch **sổ sách và thuế** |
| Webhook giả `Returned` | Đơn sang `ReturnConfirmed` (`OrderStateMachine.cs:159`) rồi kích hoạt hoàn tiền (**RMA** — `SAL-006`) cho hàng chưa về ⇒ **mất tiền**. Kho chỉ nhập hàng hoàn khi kho đếm nhận (`Returned`, `OrderStateMachine.cs:107`, `D-39`) nên bút toán kho **không** do một webhook sinh ra |
| Webhook giả `Delivered` cho đơn **COD** | `CodRecord` được ghi "đã thu tiền" ⇒ **đối soát COD** (`REC-003`) đối chiếu với tiền thật trong tài khoản ⇒ phát hiện muộn và **không biết mất ở đâu** |

⇒ Vì vậy thiết kế ở đây **không** dựa vào chữ ký. Nó dựa vào **3 lớp** (§0.1 D1): (1) nhiều lớp xác thực
**không dùng HMAC** (IP allowlist + token trong URL + tenant tách theo đường dẫn), (2) **idempotency + ghi vết**
mọi lần nhận, và (3) **đối soát chủ động với hãng** làm **nguồn sự thật** trước khi chạm tới tiền/kho/sổ sách.

**Phạm vi:**
- ✅ Nhận webhook trạng thái vận đơn của **mọi hãng** qua một hợp đồng chung (`IShipmentWebhookVerifier`) — hãng chỉ khác ở phần xác thực.
- ✅ **Chuẩn hoá mã trạng thái của hãng** → trạng thái nội bộ; **giữ nguyên mã thô** để tra cứu.
- ✅ **State machine vận đơn** + bảng guard; chuyển sai ⇒ **NÉM LỖI có mã**; sự kiện đến **sai thứ tự** ⇒ xử lý tường minh.
- ✅ **Idempotency ở mọi biên vào** (webhook, và cả job đối soát) theo hợp đồng `XC-002` (`IIdempotencyGuard`).
- ✅ **Đối soát chủ động**: job định kỳ hỏi hãng trạng thái thật cho các vận đơn **quá hạn SLA**, ghi `Discrepancy`.
- ✅ **Sổ theo dõi append-only** (`ShipmentEvent`) — bất biến của tài liệu này.
- ✅ Phát `ShipmentStatusChangedEto` qua **outbox** để Sales/Notifications/REC tiêu thụ.
- ✅ Metric + log + `CorrelationId` theo `XC-005`.
- ✅ Tiền (`COD`, phí ship) theo `XC-001`: `decimal` + `Money`, **cấm so `==` trên tiền**.

**Không nằm trong phạm vi:**
- ❌ **Tính phí & tạo vận đơn** (gọi API ra ngoài) — thuộc `SHP-001`. Tài liệu này **chỉ nhận** trạng thái và **đọc** trạng thái từ hãng.
- ❌ **Nghiệp vụ COD**: thu hộ, **đổi COD (⚠️ GHN bắt buộc OTP)** — thuộc `SHP-003`.
- ❌ **Adapter GHTK** (địa chỉ 2 cấp/3 cấp, ⚠️ chưa xác minh) — thuộc `SHP-004`. Tài liệu này chỉ **định nghĩa** phần webhook mà `SHP-004` phải cài.
- ❌ **Import file đối soát COD theo "phiên"** — thuộc `REC-003` (`docs/implementation-plan.md:203`: *"COD không có API — bảng kê là file Excel tải thủ công theo phiên"*). Tài liệu này **tạo ra `Discrepancy`** để `REC-003` dùng.
- ❌ **Sửa state machine 4 trục của đơn hàng** (`FulfillmentStatus` 18 giá trị, `D-08`) — thuộc `SAL-003`, đã có code (`OrderStateMachine.cs`). Ta **phát ETO**, Sales tự quyết định (bảng ánh xạ đề xuất ở §7.1).
- ❌ **Ghi điểm / tiền tích luỹ / công nợ khách** — một cửa `ICustomerLedger` (`D-45`); việc của consumer Sales/`REC-003`, tài liệu này **không** gọi.
- ❌ **Bút toán tồn kho** (vector 9 chiều, `D-27`) — Sales ghi khi đơn vào `Confirmed`/`Returned` (`OrderStateMachine.cs:104-109`, `D-39`); ShippingHub **không** gọi `Inventory`.
- ❌ **Read-model/báo cáo** — thuộc `REP-001` (`docs/implementation-plan.md:216`: *"Không báo cáo nào query trực tiếp trên bảng giao dịch"*).
- ❌ **Retry/backoff tầng hạ tầng** (DLQ, phát lại) — dùng lại `XC-002`, không định nghĩa lại.

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **D1** | **Webhook là GỢI Ý, không phải SỰ THẬT**: mọi chuyển trạng thái **ảnh hưởng tiền/kho/sổ sách** (`Delivered`, `Returned`) **phải** được **đối soát chủ động** xác nhận | (a) tin webhook · (b) **webhook + đối soát chủ động** · (c) chỉ poll, bỏ webhook | GHTK **không có HMAC** ⇒ webhook **có thể bị giả mạo** (bảng ở §0). Chọn (c) thì mất tính thời gian thực và tốn quota API. Chọn (b): webhook cho **độ trễ thấp**, đối soát cho **tính đúng** | Có **2 tốc độ**: UI cập nhật ngay (nhanh), còn **đóng đơn/hoàn tiền/bút toán** chỉ khi đã xác nhận. ⚠️ Đây là **ràng buộc cứng cho `EINV-001`/`ACC-001`** (§7.3) |
| **D2** | **Không dùng chữ ký làm hàng rào duy nhất** — dùng **3 lớp**: (1) IP allowlist + `HashToken` trong URL + tenant theo path · (2) 3 mã lỗi chống giả mạo (`0201/0202/0203`) + giới hạn kích thước · (3) webhook đơn thuần (`Source = Webhook`, chưa có `ConfirmedAtUtc`) **không được** chuyển sang trạng thái ảnh hưởng tiền | (a) chỉ IP allowlist · (b) chỉ token URL · (c) **cả hai + state machine chặn** | IP allowlist **bị vượt** khi hãng dùng hạ tầng cloud/CDN dùng chung; token URL **bị lộ** qua log/proxy/referrer. Không lớp nào đủ một mình — nhưng **cùng nhau + state machine chặn** thì tạo được vùng an toàn | Phải **duy trì** allowlist IP của từng hãng (việc vận hành, có mục §15 Q2). Phải chấp nhận **độ trễ đối soát** trước khi đơn được đóng |
| **D3** | **Idempotency 2 tầng**: (t1) **transport** — unique `(TenantId, ProviderCode, ProviderEventId)` trên `ShipmentEvents`; (t2) **nghiệp vụ** — `IIdempotencyGuard` của `XC-002` với khoá ổn định `IdempotencyKey.Cua("shipping:webhook:{ProviderCode}", ProviderEventId)` (§7.3) | (a) chỉ unique index · (b) chỉ guard · (c) **cả hai** | `XC-002` D3 đã chứng minh tầng transport **không đủ** (`AbpEventInbox.MessageId` **non-unique** + đổi mỗi lần phát lại). Nhưng với webhook HTTP, unique index trên `ProviderEventId` là **hàng rào DB** cần thiết (D2 của `XC-003`: *"bỏ lock đi, DB có chặn không?"*) | Phải **bắt buộc** hãng cung cấp `ProviderEventId` **ổn định**; nếu hãng không có ⇒ dùng khoá tổng hợp và **ghi rõ rủi ro mất sự kiện** (§15 Q1) |
| **D4** | **Trả `200 OK` cho mọi webhook ĐÃ XÁC THỰC**, kể cả trùng lặp / đã áp dụng / đến sai thứ tự; **chỉ** trả `4xx` cho lỗi xác thực và payload sai | (a) trả `4xx` khi trùng · (b) trả `2xx` khi trùng | `4xx` ⇒ hãng **retry vô hạn** ⇒ tăng tải mà **không bao giờ thành công** (vì bản ghi đã tồn tại). Hãng cũng có thể **tắt webhook** sau N lần lỗi | Việc "không áp dụng được" **phải** để lại dấu vết: `ShipmentEvents.Status = IgnoredStale`/`Rejected`, hoặc — với webhook trùng — log + metric `result="duplicate"` (không có dòng riêng, A1) (nếu không ⇒ vi phạm quy ước *"guard sai phải ném lỗi **hoặc** ghi log có cấu trúc"*) |
| **D5** | **Ghi raw payload TRƯỚC khi ACK**, xử lý sau | (a) xử lý rồi mới ACK · (b) **ghi trước, ACK, xử lý sau** | Nếu xử lý trước rồi mới ACK thì sự cố giữa đường làm hãng retry ⇒ phải làm lại việc nặng. Nếu ta **chết sau khi ACK**, bản ghi `Received` còn trong DB ⇒ **job đối soát nhặt lại** — không mất sự kiện | Cần job quét `Status = Received` quá N phút (§4.2). Payload **bắt buộc đi qua hàm che dữ liệu** trước khi lưu (kế thừa `XC-005` Q6 + `PaymentTransaction.MaskSensitiveData`) |
| **D6** | **Chuẩn hoá trạng thái, KHÔNG dịch ngược**: lưu **cả** `ProviderStatusCode` (thô) **và** `Status` (nội bộ) | (a) chỉ lưu nội bộ · (b) **lưu cả hai** | Bảng mã trạng thái của hãng **thay đổi theo phiên bản API** và ta **chưa kiểm chứng** được toàn bộ (xem §15.1). Nếu chỉ lưu nội bộ và map sai một mã ⇒ **không có cách nào phát hiện lại** | Cần bảng ánh xạ là **dữ liệu** (không hard-code) + audit khi sửa; xem API `MapStatusCode` ở §6.1 |
| **D7** | **Không khoá ở B1** (đường HTTP, trước ACK). **B2/B3 lấy khoá `shipment-create` chờ 0, sửa tay chờ `LockWaitSeconds` — chỉ khi vận đơn `Created`** (`D-536` AQ1, ràng buộc `D-532` #3); job định kỳ có khoá job riêng (D9) | (a) khoá mỗi webhook theo vận đơn ở B1 · (b) **không khoá B1; khoá `shipment-create` ở B2/B3/sửa tay khi `Created`** · (c) không khoá ở đâu, chấp nhận nhánh lệch `D-532` #3 | Nếu khoá ở B1 thì webhook thứ 3 trở đi **hết timeout** và bị hãng coi là lỗi ⇒ mất trạng thái — lý do này **chỉ** áp đường HTTP; B2 chạy **sau** ACK và chờ 0 ⇒ không chậm phản hồi hãng. Khi `Created`, huỷ (`SHP-001`) đang có thể gọi hãng: B2/B3/sửa tay ghi `Shipment` giữa lời gọi huỷ và `CommitCancelAsync` ⇒ `xmin` lệch ⇒ nhánh "hãng ĐÃ huỷ, ghi DB thất bại" — (b) chặn ở nguồn. Ngoài `Created`, tranh chấp giữa các webhook vẫn chặn ở **DB** (D3 của `XC-003`: DB là hàng rào cuối) | Ghi trạng thái **bắt buộc** "so-sánh-rồi-ghi" qua entity + `xmin` (khuôn `ShipmentSubmitPipeline.cs:75-90`, tương đương `UPDATE … WHERE Status = @expected` + `RowVersion`); lệch ⇒ **NÉM LỖI** (kế thừa `XC-002` BR-008). Khoá bận ở B2/B3 ⇒ giữ `Received`/bỏ vận đơn ở nhịp này, **không** tăng đếm; sửa tay bận ⇒ `eCommerce:Lock:0001` (§8.2 #5, #6, #9) |
| **D8** | **Tenant lấy theo ĐƯỜNG DẪN URL** webhook: `POST /api/shipping/webhooks/{providerCode}/{tenantCode}` | (a) 1 URL + tra tenant từ payload · (b) **tenant trong path** · (c) 1 URL/tenant cấu hình ở hãng | (a) buộc phải **tin** payload để biết ghi vào tenant nào — **không thể**, vì payload chưa xác thực. (c) phụ thuộc UI cấu hình của hãng (nhiều hãng chỉ cho 1 URL). (b) cho phép xác định tenant **trước khi** parse payload | URL chứa `tenantCode` ⇒ **không** phải secret (khác `HashToken`). **Mã dành riêng `host`** (so không phân biệt hoa/thường) ⇒ `TenantId = NULL` (triển khai một tenant — `SHP-001-Q20` (a)); mã khác ⇒ `ITenantStore` theo tên. **Chống mơ hồ:** có tenant tên `host` ⇒ mã `host` bị từ chối `0207` + log `Error` (fail-closed — `D-536` AQ3); hằng `"host"` một chỗ dùng chung với `ShippingHubLockKeys` (`ShippingHubLockKeys.cs:9`, ⬜ `be` `W21-2` đưa ra hằng công khai). Endpoint **bắt buộc** nằm trong allowlist `[AllowAnonymous]` (test `test/eCommerce.Tests/Authorization/AllowlistCongKhaiTests.cs:42`, khai theo tên controller + lý do) **và** — `D-114` P10 — chỉ mở khi có rate limit + người duyệt từng endpoint (§15 Q10) |
| **D9** | **Job đối soát dùng `IAbpDistributedLock` + chế độ `SkipIfBusy`** (bỏ qua nhịp, **có log + metric**) | (a) chạy không khoá · (b) khoá và **ném lỗi** khi bận · (c) khoá + `SkipIfBusy` | Đúng `XC-003` D10 + A1: job định kỳ bỏ qua nhịp là **hợp lý** (nhịp sau chạy lại), còn HTTP thì phải ném lỗi. `XC-003` cũng cấm acquire lồng **cùng tên khoá** (D6); khoá khác tên (`shipment-create` trong khoá job) theo thứ tự cố định §8.2 | Job **phải** log + tăng `lock_skipped_total{module="shipping"}` — nếu không ⇒ vi phạm `XC-003` BR-010 |
| **D10** | **Sự kiện đến sai thứ tự ⇒ KHÔNG ném lỗi** nếu nó **cũ hơn** trạng thái đã áp dụng — **bỏ qua có ghi vết**; **nhưng** chuyển trạng thái **ngược chiều** (ví dụ `Returned → InTransit`) **phải NÉM LỖI**. **"Tiến/lùi" định nghĩa theo đồ thị §3.1** (`T` *đến được* từ `S` ⇒ tiến, kể cả nhảy nhiều bước — §3.2 #16, `D-119`), **cấm** so số enum `ShipmentStatus` (số không xếp theo tiến độ, §5.2); trong chu trình giao lại chỉ dựa vào #14 (§3.1 ghi chú) | (a) ném lỗi mọi trường hợp sai thứ tự · (b) bỏ qua im lặng mọi trường hợp · (c) **phân biệt 2 loại** | (a) sai nghiệp vụ: webhook **vốn** không đảm bảo thứ tự (`XC-002` §7.4), ném lỗi sẽ đẩy sự kiện **hợp lệ** vào DLQ. (b) vi phạm quy ước *"guard sai phải ném lỗi"* và làm mất dấu vết lỗi thật. (c) giữ được cả hai: an toàn mà vẫn quan sát được | **Bắt buộc** có trường so sánh thời gian (`ProviderOccurredAtUtc` ↔ `Shipment.LastProviderEventAtUtc`); **không** có `AggregateVersion` ở v1 (`D-114` R0 `SHP-002-Q8`); nếu hãng **không** gửi thời gian ⇒ ghi `null`, dùng `ReceivedAtUtc` làm mốc và **luôn** xử lý theo state machine chỉ-tiến (`D-114` R2 `SHP-002-Q3`), có metric đếm (§15 Q3) |

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `SHP-002` |
| **Use Case Name** | Nhận trạng thái vận đơn từ hãng vận chuyển, cập nhật an toàn & đối soát khi lệch |
| **Description** | *"Là hệ thống bán hàng, tôi muốn nhận trạng thái giao hàng từ hãng để đơn hàng và tiền COD được cập nhật kịp thời — nhưng tôi KHÔNG muốn một webhook giả mạo làm đơn được đóng, hàng được nhập lại kho hay tiền được ghi nhận."* |
| **Actor(s)** | **Hãng vận chuyển** (GHN/GHTK/ViettelPost… — hệ thống ngoài) · **Job đối soát** (hệ thống) · **Nhân viên CSKH** (tra cứu + sửa tay có kiểm soát) · **Kế toán** (đọc `Discrepancy`) · **Quản trị** (cấu hình allowlist/token + bảng ánh xạ mã trạng thái) |
| **Priority** | **Must have** |
| **Trigger** | (a) hãng gọi webhook khi trạng thái vận đơn đổi; (b) job đối soát chạy theo nhịp; (c) job nhặt lại sự kiện `Received` chưa xử lý; (d) CSKH sửa trạng thái thủ công |
| **Pre-Condition(s)** | • **Vận đơn đã tồn tại** trong `Shipments` (do `SHP-001` tạo) **và** `ProviderTrackingCode` đã được hãng cấp — nếu chưa, webhook bị `eCommerce:Shipping:0204`.<br>• **Tenant** được giải từ `{tenantCode}` trong URL (D8) — `ChannelCode` lấy từ `Shipment.ChannelCode` (đơn sàn), **không** từ payload.<br>• **Hãng đã được cấu hình**: IP allowlist + `HashToken` + bảng ánh xạ mã trạng thái (§6.3). Thiếu cấu hình ⇒ **từ chối** (fail-closed), **không** chấp nhận mặc định.<br>• `CorrelationId` được sinh/đọc theo `XC-005` (A2: webhook **không** có `X-Correlation-Id` ⇒ sinh mới + ghi lại mã giao dịch của hãng để tra chéo). |
| **Post-Condition(s)** | • **Mỗi webhook đã xác thực và không trùng** có **đúng 1** dòng `ShipmentEvents` (append-only) — kể cả khi bị bỏ qua (`IgnoredStale`) hoặc từ chối (`Rejected`). Webhook **trùng** (cùng `ProviderEventId`) **không** có dòng riêng: B1 bắt `23505` ⇒ giữ dòng gốc, trả `200`, log + metric `result="duplicate"` (A1).<br>• `Shipment.Status` chỉ đổi theo **guard** ở §3; mọi lần đổi có dòng `ShipmentEvents` + `UpdatedAtUtc`.<br>• Mọi lần **không** đổi được trạng thái đều có **dấu vết**: exception có mã **hoặc** log `Warning` + metric (D4/D10).<br>• Webhook đến từ IP ngoài allowlist / sai token / vượt kích thước ⇒ **không** tạo dòng nào, **có** log `Warning` + metric `shipping_webhook_rejected_total{provider,reason}`.<br>• `ShipmentStatusChangedEto` nằm trong **outbox cùng transaction** với lần đổi trạng thái (`XC-002` BR-001). |
| **Basic Flow** | 1. Hãng gọi `POST /api/shipping/webhooks/{providerCode}/{tenantCode}` (D8).<br>2. Lớp xác thực kiểm **4 điều**: IP nguồn ∈ allowlist · `HashToken` khớp · `tenantCode` hợp lệ và đang hoạt động · kích thước body ≤ ngưỡng cấu hình. Thiếu bất kỳ điều nào ⇒ §12 (từ chối) + metric, **không** parse payload.<br>3. Đọc `ProviderEventId` (hoặc khoá tổng hợp), `ProviderTrackingCode`, `ProviderStatusCode`, `ProviderOccurredAtUtc`, số tiền COD (nếu có).<br>4. **B1 — ghi `ShipmentEvents`** (`Status = Received`) **trước** khi ACK (D5); payload thô **đã che** dữ liệu nhạy cảm. `INSERT` chạy trong UoW **riêng** `requiresNew: true, isTransactional: true` (§12 "Chiến lược transaction"); gặp `23505` (UNIQUE `(TenantId, ProviderCode, ProviderEventId)`) ⇒ giao dịch đó đã hỏng (PostgreSQL trả `25P02` cho mọi lệnh sau tới khi rollback) nên đọc `PayloadHash` của dòng sẵn có ở **UoW mới** `requiresNew: true, isTransactional: false` — **bằng** ⇒ webhook trùng (A1); **khác** ⇒ xung đột khoá (E8). Cả hai nhánh **không** ghi dòng mới, **không** ghi đè dòng gốc, vẫn trả `200` (bước 5).<br>5. Trả `200 OK` ngay (D4).<br>6. **B2 — xử lý** (sau ACK): (b0) **trước** guard (a): tra `Shipment` theo `(TenantId, ProviderCode, ProviderTrackingCode)` ở UoW **không** transaction; vận đơn đang `Created` ⇒ `TryAcquire` khoá `shipment-create` chờ 0, bận ⇒ B2 thoát, dòng **giữ `Received`**, **không** tăng `AttemptCount` (D7, `D-536` AQ1); giành được ⇒ (a)–(e) chạy trong khoá (thứ tự `shipment-create` → guard, §8.2); (a) `IIdempotencyGuard.ThucThiAsync(key, payloadJson, xuLy)` với `key = IdempotencyKey.Cua("shipping:webhook:{ProviderCode}", ProviderEventId)` (`modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyModels.cs:32`; guard: `IdempotencyGuard.cs:27-34`; các bước (b)–(d) chạy **trong** `xuLy` — **không** gồm (b0); kết quả `TraVeKetQuaCu` ⇒ luồng khác đã xử lý xong dòng này: B2 kết thúc, **không** ghi gì, metric `result="duplicate"`; `DangXuLy` ⇒ giữ `Received` cho job nhặt lại; `XungDotPayload` ⇒ dòng `Rejected` + `FailureCode = eCommerce:Messaging:0001` + log `Error`); (b) đọc lại `Shipment` trong UoW **mới có transaction** — as-built đặt **trước** (a), ngay sau khi đọc lại dòng sự kiện, **không** trong `xuLy` (không thấy ⇒ A4, **0** bản ghi guard; thoát từ trong `xuLy` sẽ làm guard ghi `HoanThanh` ⇒ `TraVeKetQuaCu` mãi — `ShipmentEventProcessor.cs:238-246`); (c) gọi `Shipment.ApplyProviderEvent(...)` — máy trạng thái **ném** `0205` nếu chuyển sai, B2 bắt **trong** `xuLy` và commit dòng `Rejected` (E6); (d) ghi outbox `ShipmentStatusChangedEto`; (e) commit.<br>7. Cập nhật `ShipmentEvents.Status` = `Applied` / `IgnoredStale` / `PendingConfirmation` / `Rejected` / `Unmatched`; tăng metric tương ứng. |
| **Alternative Flow** | **A1: Webhook gửi trùng (at-least-once)** — unique `(TenantId, ProviderCode, ProviderEventId)` **chặn** dòng thứ hai: B1 bắt `23505`, đọc ở UoW mới (bước 4) thấy `PayloadHash` **giống** dòng gốc ⇒ trả `200`, **không** ghi dòng mới, giữ nguyên dòng gốc, log `Information` + metric `shipping_webhook_received_total{result="duplicate"}`. **Không** phải lỗi. `Duplicate = 2` của enum `ShipmentEventStatus` (§5.2) chỉ **giữ chỗ** (`D-17`), v1 **không** ghi dòng nào ở trạng thái này.<br>**A2: Sự kiện đến MUỘN (cũ hơn trạng thái đã áp dụng)** — `ProviderOccurredAtUtc` < mốc đã áp dụng ⇒ **bỏ qua**, `Status = IgnoredStale`, log `Information` + metric. **Không** phải lỗi (D10).<br>**A3: Job đối soát xác nhận trạng thái khác webhook** — ghi `Discrepancy` (`Source = ` webhook/poll, `ExpectedStatus` vs `ActualStatus`) và **áp trạng thái từ đối soát** (đối soát là **nguồn sự thật theo D1**), kèm log `Warning` + `shipping_reconcile_discrepancy_total{provider,kind}`.<br>**A4: Vận đơn chưa tồn tại** (webhook đến trước khi `SHP-001` kịp lưu mã vận đơn) — **giữ** dòng `ShipmentEvents` ở `Status = Received`, **không** tăng `AttemptCount`; job nhặt lại thử lại; `ReceivedAtUtc` quá `UnmatchedEventWarnMinutes` ⇒ job đánh `Status = Unmatched` (`0204`) + **cảnh báo** (⚠️ **không** được xoá — đây là dấu vết duy nhất). v1 **không** ghi `Discrepancy` cho sự kiện không khớp (`D-536` AQ4); tra = `ShpShipmentEvents.Status = Unmatched`.<br>**A5: CSKH sửa tay** — **chỉ** cho phép sửa sang trạng thái **không** ảnh hưởng tiền/kho (**không** bao giờ sang `Delivered`/`Returned` — `D-114` P4); dòng sổ `Source = Manual`, **bắt buộc** `Reason` + permission riêng + audit; sửa sang `Delivered`/`Returned` ⇒ `eCommerce:Shipping:0206`. |
| **Exception Flow** | **E1:** IP ngoài allowlist ⇒ `eCommerce:Shipping:0201` (log `Warning` + metric), trả `403`.<br>**E2:** `HashToken` sai/thiếu ⇒ `eCommerce:Shipping:0202`, trả `403`.<br>**E3:** payload sai định dạng / thiếu trường bắt buộc ⇒ `eCommerce:Shipping:0203`, trả `400`.<br>**E4:** body vượt ngưỡng kích thước ⇒ `eCommerce:Shipping:0209`, trả `413`.<br>**E5:** không tìm thấy vận đơn (sau N phút thử lại) ⇒ `eCommerce:Shipping:0204`, `Unmatched` + cảnh báo, trả `200` (D4: **không** để hãng retry vô hạn).<br>**E6:** chuyển trạng thái **không hợp lệ** (ví dụ `Returned → InTransit`) ⇒ máy trạng thái ném `eCommerce:Shipping:0205`, B2 bắt **trong** `xuLy`: ghi `ShipmentEvents.Status = Rejected` (`FailureCode = 0205`) + log `Error`, dòng `Rejected` commit, `ProcessAsync` trả `Outcome = Rejected` (**không** ném ra bên gọi — `ShipmentEventProcessor.cs:334-354`), trả `200` (đã nhận, nhưng **không** áp dụng).<br>**E7:** `UPDATE … WHERE Status = @expected` ảnh hưởng **0 dòng** (luồng khác vừa đổi) ⇒ **NÉM LỖI** `eCommerce:Shipping:0205` **trong UoW của B2** (rollback) — **cấm** coi là thành công (`XC-002` BR-008). Dòng sự kiện **giữ `Received`** (**không** `Rejected`, vì sự kiện có thể hợp lệ với trạng thái mới): `AttemptCount++` ở UoW riêng, job nhặt lại xử lý lần nữa theo trạng thái vừa đọc lại; `AttemptCount` (sau khi tăng) **`≥`** `MaxEventProcessAttempts` ⇒ `Rejected` (`FailureCode = 0205`) + log `Error` + `result="rejected"`, `ProcessAsync` trả `RejectedExhausted` (không ném); chưa chạm trần ⇒ **NÉM** `0205` (`reason = ConcurrencyConflict`, `InnerException` = lỗi gốc `xmin`) (`ShipmentEventProcessor.cs:215-225`, `:450-478`). Hãng đã nhận `200` ở bước 5 nên **không** thấy lỗi này.<br>**E8:** cùng `ProviderEventId` nhưng `PayloadHash` **khác** (chỉ xảy ra khi hãng **có** cấp `ProviderEventId`; khi không cấp, khoá = `"h:" + PayloadHash` nên payload khác ⇒ khoá khác) — B1 bắt `23505`, đọc hash dòng gốc ở UoW mới (bước 4), so thấy khác ⇒ `eCommerce:Messaging:0001` của `XC-002` (`PayloadConflict` — **xung đột khoá**, phải điều tra thủ công; `MessagingErrorCodes.cs:14`) dùng làm `ErrorCode` của log `Error` (kèm **hash cũ/mới**, **không** kèm payload — BR-006) + metric `shipping_webhook_received_total{result="payload_conflict"}`; **cấm** ghi đè dòng gốc; payload thứ hai **không** được lưu (không có dòng); vẫn trả `200` (D4 — đã ACK, không để hãng retry vô hạn).<br>**E9:** job đối soát không giành được khoá ⇒ **bỏ qua nhịp** + log + metric `lock_skipped_total{module="shipping"}` (`XC-003` A1) — **không** ném lỗi.<br>**E10:** API hãng lỗi/timeout khi đối soát ⇒ vận đơn vẫn `InTransit`, ghi `FailureReason`, **thử lại nhịp sau**; **không** rollback dữ liệu đã ghi. |
| **Business Rules** | • **BR-SHP-002-001**: Mọi webhook **phải** đi qua 4 lớp kiểm ở Basic Flow bước 2 **trước khi** parse payload; **cấm** nhận webhook chưa xác thực.<br>• **BR-SHP-002-002**: **Idempotency ở MỌI biên vào** (webhook, job đối soát, đường tay `TriggerReconcileAsync` — guard `shipping:reconcile-manual:*` §7.3, `D-540`, S17): `IIdempotencyGuard` (`XC-002`) **+** unique index ở DB. Khoá chống trùng **ổn định** qua các lần retry; **cấm** `Guid.NewGuid()`. **Sửa tay** (`OverrideStatusAsync`) **không** dùng guard idempotency: thao tác người dùng, tần suất thấp, chống trùng bằng khoá `shipping:shipment:{tenantId}:{shipmentId}` (§8.2 #6; vận đơn `Created` lấy thêm `shipment-create` — `D-536` AQ1) + `UPDATE … WHERE Status = @expected` — gửi lại lần hai thì trạng thái đã đổi ⇒ 0 dòng ⇒ `0205`, không đổi gì thêm. Vi phạm ⇒ đỏ: TC-02/TC-21/TC-46/TC-53.<br>• **BR-SHP-002-003**: **Cấm** chuyển trạng thái vận đơn bằng gán trực tiếp; **mọi** chuyển trạng thái **phải** qua guard ở §3 (cạnh trực tiếp #1–#10 **hoặc** chuyển tiến nhiều bước #16 — `D-119`), guard sai ⇒ **NÉM LỖI có mã** `eCommerce:Shipping:0205`. Vi phạm ⇒ đỏ: TC-09, TC-11, TC-33…TC-36.<br>• **BR-SHP-002-004**: **Webhook KHÔNG đủ** để chuyển sang trạng thái **ảnh hưởng tiền/kho/sổ sách** (`Delivered`, `Returned`) — **bắt buộc** có xác nhận từ **đối soát chủ động** (D1). Chỉ `Source = Reconciliation` **mới** đặt được `ConfirmedAtUtc` và được coi là "đã xác nhận"; `Manual` **không** (`D-114` P4 — "ghi nhận khi Delivered đã đối soát"). Đối soát chỉ xác nhận khi mã hãng có cờ `IsConfirmedByCarrier = true` (`D-550`). Vi phạm ⇒ đỏ: CHECK DB (§5.2) + TC-04/TC-28/TC-29/TC-54/TC-55.<br>• **BR-SHP-002-005**: **Sổ theo dõi vận đơn là APPEND-ONLY** (`ShipmentEvents`): **cấm** `UPDATE`/`DELETE` payload hay trạng thái của bản ghi đã ghi; chỉ được đổi **5 cột xử lý** (`Status`, `AttemptCount`, `ProcessedAtUtc`, `FailureCode`, `MappedStatus`) và chỉ khi `Status = Received` (§5.2). Cơ chế: **trigger DB** `BEFORE UPDATE`/`BEFORE DELETE` trên `ShpShipmentEvents` (§5.2 bảng index/ràng buộc, §11). Vi phạm ⇒ đỏ: TC-06.<br>• **BR-SHP-002-006**: Raw payload **phải** được **che dữ liệu nhạy cảm** trước khi lưu **và** trước khi log (kế thừa `XC-005` Q6; dùng lại cách tiếp cận `PaymentTransaction.MaskSensitiveData`). **Cấm** log payload thô.<br>• **BR-SHP-002-007**: Tiền (`CodAmount`, `ShippingFee`) là `decimal` + `Money`; **cấm** so sánh tiền bằng `==` trên cột/biến `decimal` trần — so qua `Money.Equals` cùng `Currency` (`shared/eCommerce.Kernel/Money/Money.cs:123`); `Money` **chưa có** `ToMinorUnits()` (grep `Money.cs`, 19/11/2026), hàm đổi số nguyên VND chờ `SHP-001` Q17. Sai lệch tiền ⇒ ghi `Discrepancy`, **cấm** tự sửa số của hãng; dung sai mặc định 0 (`D-114` P1). Vi phạm ⇒ đỏ: TC-08.<br>• **BR-SHP-002-008**: Mã lỗi **phải** theo khuôn `eCommerce:Shipping:02NN` (dải `0201`–`0210`) và **do module sở hữu** (`ShippingHubErrorCodes`) — **cấm** khai ở `eCommerceConsts.ErrorCodes` (kế thừa `XC-003` F2 và cách làm của `TaxErrorCodes`).<br>• **BR-SHP-002-009**: **Cấm** hard-code endpoint / mã trạng thái / allowlist IP của hãng trong code nghiệp vụ — mọi thứ thuộc **cấu hình** (`ShippingHubOptions`), **ABP Setting** `ShippingHub.*` (vd allowlist IP — §6.3) hoặc **dữ liệu** (`CarrierStatusMappings`) có audit.<br>• **BR-SHP-002-010**: Webhook `200` **cấm** dùng để kết luận "đã xử lý xong" — `ShipmentEvents.Status` là **nguồn sự thật** về việc đã xử lý hay chưa.<br>• **BR-SHP-002-011**: **Cách ly tenant**: dữ liệu tenant A **không** đọc/ghi được từ tenant B; `ShipmentEvents`/`Discrepancies` là `IMultiTenant`; handler **phải** `ICurrentTenant.Change(tenantId)` theo `{tenantCode}`.<br>• **BR-SHP-002-012**: Mọi `[Authorize]` ở **cấp class**; endpoint webhook là `[AllowAnonymous]` **có chủ ý** và **phải** nằm trong `Allowlist` của `AllowlistCongKhaiTests.cs:42` (tên controller) **kèm lý do**; mở ra production chỉ sau rate limit + người duyệt (`D-114` P10). Vi phạm ⇒ đỏ: TC-23 (thiếu khai báo ⇒ test allowlist đỏ).<br>• **BR-SHP-002-013**: Job đối soát **phải** chịu được **chạy lại** cùng kỳ (idempotent theo `(RunId, ShipmentId)`) và **phải** log + metric khi bỏ qua nhịp. **Qua nhiều kỳ**: đã có `Discrepancy` **chưa xử lý** (`ResolvedAtUtc IS NULL`) cùng `(TenantId, ShipmentId, Kind)` thì **không** ghi dòng mới và **không** phát `ShipmentDiscrepancyFoundEto` lần nữa — chỉ cập nhật `LastSeenAtUtc` (§5.2). Cách ghi theo khuôn B1 (§12): **đọc** dòng mở trước rồi mới chèn; ca đua `23505` ⇒ **cấm** đọc/ghi tiếp trong UoW đó (PostgreSQL đã huỷ giao dịch, lệnh sau ⇒ `25P02`), cập nhật `LastSeenAtUtc` ở UoW `requiresNew` mới (không thấy dòng mở ⇒ log `Information` + bỏ qua); phục hồi: job ⇒ nhịp sau đối soát lại, B2 ⇒ bắt `23505` **trong** `xuLy` trước khi tới guard, dòng sự kiện giữ `Received`, job nhặt lại (§12 "Chiến lược transaction" B3). Vi phạm ⇒ đỏ: TC-21 (cùng kỳ), TC-38 (hai kỳ liên tiếp + ca đua), TC-42 (ca đua kèm đổi trạng thái), TC-45 (khoá `shipment-create` bận ⇒ bỏ vận đơn, không tăng đếm), TC-53 (khoá guard có tenant, `RunId` đường tay) + partial unique ở DB.<br>• **BR-SHP-002-014**: **Cấm** dùng số liệu metric để quyết định nghiệp vụ (`XC-005`: metric có thể mất/trễ) — quyết định **chỉ** dựa trên dữ liệu DB. Vi phạm ⇒ đỏ: TC-31 (tắt/ném lỗi ở lớp metric mà kết quả DB đổi). |
| **Non-Functional Requirement** | • **NFR-SHP-002-001**: Webhook trả `200` với p95 **< 200 ms** (ghi 1 dòng + ACK; **không** chờ gọi hãng).<br>• **NFR-SHP-002-002**: **Idempotent 100 %**: gửi cùng webhook **1.000 lần** ⇒ **đúng 1** dòng `ShipmentEvents` (999 lần trùng không có dòng riêng), **0** lần đổi trạng thái thêm.<br>• **NFR-SHP-002-003**: **0** dòng `ShipmentEvents` bị `UPDATE`/`DELETE` ngoài cột xử lý (test quét + test DB).<br>• **NFR-SHP-002-004**: **0** payload lưu vào DB/log chứa mẫu dữ liệu nhạy cảm (quét tự động, kế thừa `XC-005` TC-05).<br>• **NFR-SHP-002-005**: Độ trễ **phát hiện lệch** (khi `ShippingHub:Workers:Enabled = true` — §6.3, `D-534`; cờ tắt ⇒ không có job, NFR này không áp, §15.3 #9): vận đơn quá hạn SLA ⇒ có `Discrepancy` trong **≤ 1 nhịp job** (nhịp đề xuất **15 phút**).<br>• **NFR-SHP-002-006**: `CorrelationId` hiện diện trong **100 %** log của luồng webhook (kế thừa `XC-005` NFR-002).<br>• **NFR-SHP-002-007**: **Đúng 1** khoá phân tán cấp job cho mỗi job định kỳ; **0** acquire lồng **cùng tên khoá** (khoá `shipment-create` theo vận đơn lấy trong khoá job theo thứ tự cố định §8.2); **0** acquire thiếu timeout (`XC-003` BR-004/BR-005).<br>• **NFR-SHP-002-008**: Cách ly tenant: **0** bản ghi tenant khác lọt vào truy vấn (integration test 2 tenant — ⚠️ **cần PostgreSQL**, xem `XC-004` F1).<br>• **NFR-SHP-002-009**: Job đối soát chạy khi **rỗng** ⇒ **< 10** dòng log/nhịp (đo bằng `XC-005` TC-09; `XC-005` BR-004) — chỉ log khi **có việc thật**.<br>• **NFR-SHP-002-010**: Mọi mã trạng thái thô nhận được **phải** có ánh xạ hoặc **đi vào `Discrepancy`** — **cấm** im lặng coi là "không đổi".<br>• **NFR-SHP-002-011**: **0** metric phát ra ngoài `eCommerceMetricNames` (`MetricsTests.TC06`, §13).<br>• **NFR-SHP-002-012**: **0** literal URL/mã trạng thái của hãng trong code nghiệp vụ (test grep trong CI, §13). |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    HV(("🚚<br/>Hãng vận chuyển<br/>GHN · GHTK"))
    JOB(("⚙️<br/>Job đối soát"))
    CS(("👤<br/>CSKH"))
    KT(("👤<br/>Kế toán"))

    subgraph SHP["📦 Trạng thái vận đơn"]
        direction TB
        UC1(["«xác thực webhook 4 lớp»"])
        UC2(["«ghi vết sự kiện thô»"])
        UC3(["«chuẩn hoá mã trạng thái»"])
        UC4(["«chuyển trạng thái có guard»"])
        UC5(["«đối soát chủ động với hãng»"])
        UC6(["«ghi Discrepancy khi lệch»"])
        UC7(["«tra cứu vận đơn & sự kiện»"])
        class UC1,UC2,UC3,UC4,UC5,UC6,UC7 usecase;
    end

    N1["<b>Nguyên tắc (D1):</b><br/>«webhook là GỢI Ý»<br/>«đối soát là SỰ THẬT»"]
    class N1 note;

    HV --- UC1
    JOB --- UC5
    CS --- UC7
    KT --- UC6

    UC1 -. "«include»" .-> UC2
    UC2 -. "«include»" .-> UC3
    UC3 -. "«include»" .-> UC4
    UC5 -. "«include»" .-> UC6
    UC4 -.- N1
    UC5 -.- N1
```

**Chú giải:**

| Ký hiệu | Ý nghĩa |
|---|---|
| ⭕ Xanh lá | Actor (hãng vận chuyển, job, CSKH, kế toán) |
| 🟦 Bầu dục xanh dương | Use case |
| 🟨 Khung vàng | Note (nguyên tắc thiết kế) |
| `-.«include».->` | Quan hệ bao hàm |

---

## 3. Sơ đồ trạng thái (state machine)

### 3.1 Trạng thái vận đơn

```mermaid
stateDiagram-v2
    [*] --> Created : «SHP-001 tạo vận đơn»
    Created --> PickedUp : «hãng lấy hàng»
    Created --> Cancelled : «huỷ trước khi lấy»
    PickedUp --> InTransit : «đang luân chuyển»
    PickedUp --> DeliveryFailed : «giao không thành công»
    InTransit --> OutForDelivery : «đang giao»
    InTransit --> DeliveryFailed : «giao không thành công»
    OutForDelivery --> Delivered : «giao thành công + DOI SOAT xac nhan»
    OutForDelivery --> DeliveryFailed : «khách từ chối / không nhận»
    DeliveryFailed --> Redelivery : «hẹn giao lại»
    Redelivery --> OutForDelivery : «giao lại»
    Redelivery --> Returning : «hết lượt giao»
    DeliveryFailed --> Returning : «chuyển hoàn»
    Returning --> Returned : «hãng đã trả hàng + DOI SOAT xac nhan»
    Delivered --> [*]
    Returned --> [*]
    Cancelled --> [*]
```

> 📌 **Enum dùng chung với `SHP-001`** (`shp-001-…md` §3.1): `SHP-001` ghi `Draft`/`Submitting`/`SubmitFailed`/`Created` (+ `Cancelled` trước lấy hàng); `SHP-002` chỉ chuyển **từ `Created` trở đi**. Giá trị số: bảng ở §5.2 (`D-17`: chỉ thêm ở cuối).
> "`PendingDeliveryConfirmation`" trong tài liệu này **không** phải giá trị enum: là điều kiện `Shipment.PendingConfirmStatus IS NOT NULL` (§5.2) — webhook đã báo `Delivered`/`Returned` nhưng đối soát chưa xác nhận; `Status` **giữ nguyên**.
>
> 📌 **Chuyển tiến nhiều bước (`D-119`):** các mũi tên trên là cạnh **trực tiếp**. Hãng có thể bỏ/mất một webhook trung gian (§15.3 #1), nên hệ thống **cũng** chấp nhận nhảy từ `S` tới mọi `T` **đến được** từ `S` theo đồ thị này (§3.2 #16). "Tiến" = *đến được trên đồ thị*, **không** = số enum lớn hơn (§5.2). `Cancelled` **không** nhảy tới được: chỉ cạnh trực tiếp `Created → Cancelled`. **Không** sinh sự kiện trung gian cho các bước bị bỏ qua.
> **Chu trình giao lại** `OutForDelivery → DeliveryFailed → Redelivery → OutForDelivery`: ba trạng thái đến được lẫn nhau ⇒ đồ thị **không** phân biệt tiến/lùi bên trong chu trình; sự kiện cũ trong chu trình **chỉ dựa vào #14** (so mốc đã kẹp `min(ProviderOccurredAtUtc, ReceivedAtUtc)` với `LastProviderEventAtUtc`, kiểm **trước** #1–#10/#16 — `D-551`; ngoại lệ #14 của đối soát chỉ cho đích `Delivered`/`Returned` nên **không** chạm chu trình). Hãng không gửi thời gian (mốc = `ReceivedAtUtc`, D10/Q3) ⇒ #14 không bắt được sự kiện muộn trong chu trình — giới hạn đã biết; không trạng thái nào của chu trình chạm tiền/kho, `Delivered` vẫn cần đối soát (BR-004).

### 3.2 Bảng chuyển trạng thái & guard — **mọi chuyển sai PHẢI NÉM LỖI, không im lặng**

| # | Từ | Sang | Guard | Ai được phép chuyển | Nếu vi phạm |
|---|---|---|---|---|---|
| 1 | `Created` | `PickedUp` | `ProviderStatusCode` ánh xạ tới `PickedUp` | webhook · đối soát | `eCommerce:Shipping:0205` |
| 2 | `Created` | `Cancelled` | Hãng báo huỷ **hoặc** `SHP-001` huỷ trước khi lấy (nhánh `SHP-001` phát `ShipmentCancelledEto`, **không** phát `ShipmentStatusChangedEto` — §7.1) | webhook · đối soát (hãng đã huỷ, mất webhook ⇒ lấy lại qua `Source = Reconciliation` — `D-541` #3, S15) · API nội bộ. **Không** sửa tay (`0206`) | `eCommerce:Shipping:0205` |
| 3 | `PickedUp` | `InTransit` | ánh xạ hợp lệ | webhook · đối soát | `eCommerce:Shipping:0205` |
| 4 | `PickedUp`/`InTransit`/`OutForDelivery` | `DeliveryFailed` | ánh xạ hợp lệ **và** có `Reason` từ hãng | webhook · đối soát | `eCommerce:Shipping:0205` (`reason = MissingCarrierReason`) — dòng `Rejected`, **không** ghi `Discrepancy` (lỗi dữ liệu, không phải lệch trạng thái). ⚠️ **As-built WP-21:** B1 không lưu lý do hãng ở cột nào; B2 đọc `Reason` qua `ParseAsync` của verifier trên `RawPayloadMasked` (`ShipmentEventProcessor.cs:430-445`; không có verifier / lỗi parse ⇒ `false` ⇒ `0205`). 0 verifier thật ⇒ B1 từ chối `not_configured` **trước** khi ghi dòng (`ShipmentWebhookReceiver.cs:100-102`) ⇒ ở WP-21 **0** webhook tới B2; nhánh `Rejected` `0205` này chỉ chạy với verifier giả trong test. Verifier thật phải parse được thân đã che (§6.1, `D-545` Q12). **Đối soát (as-built `W21-2d`, `D-546` (1)(3)):** cờ lý do = `CarrierShipmentStatusResult.Reason` không rỗng — **chỉ trong bộ nhớ** (không lưu cột, không log, không vào `RawPayloadMasked`/ETO/DTO); `null`/khoảng trắng ⇒ `0205` `MissingCarrierReason`, dòng sổ `Rejected`, **0** lệch, outcome `Unchanged` (trừ khi cùng lượt có lệch khác ⇒ `DiscrepancyFound`), `ReconcileResultDto.FailureCode = null` (`ShipmentReconciler.cs:333`, `:368-376`). Reader trạng thái thật đầu tiên phải có ca hợp đồng "mẫu `DeliveryFailed` sandbox ⇒ `Reason` không rỗng" (§15.1 Q12) |
| 5 | `InTransit` | `OutForDelivery` | ánh xạ hợp lệ | webhook · đối soát | `eCommerce:Shipping:0205` |
| 6 | `OutForDelivery` | `Delivered` | 🚨 **`Source = Reconciliation`** **và** dòng ánh xạ hiệu lực của mã hãng có `IsConfirmedByCarrier = true` (`D-550`) — xem **BR-004** (`D-114` P4) | **đối soát** (job · `TriggerReconcileAsync`) | Webhook đơn thuần ⇒ **KHÔNG** chuyển; đặt `PendingConfirmStatus = Delivered`, event `PendingConfirmation` + metric (**không** ném lỗi — chờ đối soát). Đối soát với cờ `false` ⇒ đi **như `Pull`** (chỉ `PendingConfirmStatus`, **0** `ConfirmedAtUtc`, **0** ETO `Delivered`, log `Warning`). Sửa tay sang `Delivered` ⇒ `0206` |
| 7 | `DeliveryFailed` | `Redelivery` | ánh xạ hợp lệ | webhook · đối soát | `eCommerce:Shipping:0205` |
| 8 | `Redelivery` | `OutForDelivery` | ánh xạ hợp lệ | webhook · đối soát | `eCommerce:Shipping:0205` |
| 9 | `Redelivery`/`DeliveryFailed` | `Returning` | ánh xạ hợp lệ **hoặc** hết số lần giao | webhook · đối soát | `eCommerce:Shipping:0205` |
| 10 | `Returning` | `Returned` | 🚨 **`Source = Reconciliation`** + cờ `IsConfirmedByCarrier = true` (`D-550`) + `ConfirmedAtUtc` | **đối soát** | Như #6 (`PendingConfirmStatus = Returned`; cờ `false` ⇒ như `Pull`) |
| 11 | `Delivered` | **BẤT KỲ** | — | **KHÔNG AI** (trạng thái **hấp thụ**) | `eCommerce:Shipping:0205` + log `Error` (**cấm** sửa; nếu hãng báo khác ⇒ `Discrepancy`) |
| 12 | `Returned` | **BẤT KỲ** | — | **KHÔNG AI** (trạng thái **hấp thụ**) | `eCommerce:Shipping:0205` |
| 13 | `Cancelled` | **BẤT KỲ** | — | **KHÔNG AI** (trạng thái **hấp thụ**) | `eCommerce:Shipping:0205` |
| 14 | Bất kỳ (trừ hấp thụ) | *(không đổi)* | **Mốc sự kiện** `min(ProviderOccurredAtUtc, ReceivedAtUtc)` (thiếu `ProviderOccurredAtUtc` ⇒ `ReceivedAtUtc`; sự kiện không thể xảy ra sau lúc ta nhận — kẹp mốc tương lai, `D-551` A2) **cũ hơn** `LastProviderEventAtUtc`. Một trong `providerOccurredAtUtc`/`receivedAtUtc`/`nowUtc` có `Kind = Local` ⇒ `ArgumentException`. **Ngoại lệ (`D-551` C2):** `Source = Reconciliation` ∧ đích `Delivered`/`Returned` (đã qua cờ `D-550`) ∧ vận đơn **chưa** hấp thụ ⇒ **không** chịu #14 (trạng thái kết thúc hãng trả qua API là trạng thái hiện tại; đi tiếp kiểm `T == S` → đồ thị → xác nhận). Đối soát đi `Pull` (cờ `false`) và webhook **vẫn** chịu #14 | — | **Bỏ qua có ghi vết**: `IgnoredStale` + log `Information` + metric (**D10** — đây **không** phải lỗi). Bên gọi (B2, đối soát) log `Warning` khi `ProviderOccurredAtUtc > ReceivedAtUtc + 5 phút` (hằng, chỉ quan sát, 0 metric mới); cột `ShpShipmentEvents.ProviderOccurredAtUtc` vẫn lưu **nguyên** giá trị hãng (✅ kẹp và ngoại lệ `Shipment.cs:300-313`; `Warning` `ShipmentReconciler.cs:379`, `ShipmentEventProcessor.cs:335`) |
| 15 | Bất kỳ | *(không đổi)* | `ProviderEventId` đã tồn tại, `PayloadHash` giống | — | **Bỏ qua có ghi vết**: xử lý ở **B1** (bắt `23505`), **không** có dòng `ShipmentEvents` mới; log `Information` + metric `result="duplicate"` (**A1**). `PayloadHash` khác ⇒ E8 |
| 16 | mọi `S` ∉ {`Delivered`, `Returned`, `Cancelled`} | `T ≠ S`, `T` **đến được** từ `S` trên đồ thị §3.1 (bảng bên dưới), **không** có cạnh trực tiếp #1–#10, `T ≠ Cancelled` (`D-119`) | **Guard của cạnh vào `T`**: `T ∈ {Delivered, Returned}` ⇒ chỉ `Source = Reconciliation` + cờ `IsConfirmedByCarrier = true` (`D-550`) + `ConfirmedAtUtc` (BR-004); cờ `false` ⇒ như `Pull`; webhook ⇒ đặt `PendingConfirmStatus = T`, dòng `PendingConfirmation`, `Status` giữ nguyên (như #6/#10). `T = DeliveryFailed` ⇒ vẫn cần `Reason` (#4). `T` còn lại ⇒ ánh xạ hợp lệ | webhook · đối soát (`Manual` **không** — A5 chỉ dùng cạnh #1–#10) | `T` **không** đến được từ `S` (vd `Returning → Delivered`, `InTransit → PickedUp`, `DeliveryFailed → InTransit`; mọi chuyển sang `Cancelled` từ `S ≠ Created`) ⇒ `eCommerce:Shipping:0205` + `Rejected` + `Discrepancy` (D10). Áp được ⇒ **đúng 1** `ShipmentStatusChangedEto` với `FromStatus` = trạng thái thật trước đó (có thể cách nhiều bước), log `Warning` (`from`, `to`) + metric `shipping_status_skipped_total{provider,from,to}` (chỉ quan sát — BR-014) |

**Bảng đến-được** (sinh từ danh sách cạnh §3.1 — **một nguồn** cho #1–#10 và #16; cài đặt phải sinh bảng hằng từ danh sách cạnh, không viết tay hai nơi). Cột phải: `T` đến được **và không** có cạnh trực tiếp (hợp lệ theo #16):

| Từ `S` | `T` hợp lệ theo #16 |
|---|---|
| `Created` | `InTransit` · `OutForDelivery` · `DeliveryFailed` · `Redelivery` · `Returning` · `Delivered` · `Returned` |
| `PickedUp` | `OutForDelivery` · `Redelivery` · `Returning` · `Delivered` · `Returned` |
| `InTransit` | `Redelivery` · `Returning` · `Delivered` · `Returned` |
| `OutForDelivery` | `Redelivery` · `Returning` · `Returned` |
| `DeliveryFailed` | `OutForDelivery` · `Delivered` · `Returned` |
| `Redelivery` | `DeliveryFailed` · `Delivered` · `Returned` |
| `Returning` | *(không có — chỉ cạnh trực tiếp #10 sang `Returned`)* |

> 📌 **`StatusSource = Command (4)` = "chưa có nguồn hãng" (S9, `D-516` (2)):** dòng `SHP-001` vừa ghi (`Created` sau Pha 3, hoặc huỷ) mang `Command`; guard ở bảng trên **không** coi `Command` là bằng chứng của hãng — sự kiện hãng đầu tiên (webhook/đối soát) áp theo cạnh #1–#10/#16 như thường và ghi `StatusSource` của chính nó; `Command` **không** đặt `ConfirmedAtUtc`, **không** thoả BR-004 (#6/#10/#16).
>
> 📌 **Thứ tự kiểm khi xử lý một sự kiện (B2):** #15 `Duplicate` (đã chặn ở B1) → #14 `IgnoredStale` (mốc đã kẹp; **bỏ qua** cho đối soát `Delivered`/`Returned` cờ `true` khi chưa hấp thụ — `D-551`) → `T == S` ⇒ `Unchanged` (`D-543` Q1; arch §5.6 gọi là "#17") → #11–#13 hấp thụ → cạnh trực tiếp #1–#10 → #16 → còn lại ⇒ `0205`. Đối soát: cờ `IsConfirmedByCarrier` đọc **trước** khi gọi `ApplyProviderEvent` (cờ `false` ⇒ gọi với `Source = Pull`, `D-550`). Metric `shipping_status_skipped_total` (6 → 7 metric, §13) và `shipping_webhook_missing_total` (§12) chỉ để quan sát.

> ⚠️ **Trạng thái hấp thụ (absorbing):** `Delivered`, `Returned`, `Cancelled`. Sau khi vào các trạng thái này,
> **mọi** chuyển trạng thái khác đều **NÉM LỖI** — kể cả khi hãng báo ngược lại. Lý do: đây là các trạng thái
> **đã chạm tới tiền/kho/sổ sách**; sửa ngược phải là **quy trình nghiệp vụ có người duyệt** (RMA/điều chỉnh),
> **không** phải một webhook.
>
> 📌 **Bài học kế thừa (ghi trong `XC-006` §3):** guard **phải ném lỗi**, không được "im lặng bỏ qua"
> (EShop `SetPaidStatus()` chỉ hành động khi `StockConfirmed`, còn lại no-op ⇒ sự kiện rơi **không để lại dấu vết**).
> Ngoại lệ duy nhất được phép "im lặng" là **#14 và #15** — và cả hai **bắt buộc** ghi vết + metric.

### 3.3 Trạng thái xử lý của một dòng `ShipmentEvents`

| Từ | Sang | Guard | Nếu vi phạm |
|---|---|---|---|
| `Received` | `Applied` | Guard §3.2 thoả (#1–#10 hoặc #16), đã ghi outbox | — |
| `Received` | `IgnoredStale` | Sự kiện cũ hơn mốc đã áp dụng (#14) | — |
| `Received` | `PendingConfirmation` | Webhook báo `Delivered`/`Returned` mà `Source ≠ Reconciliation` (#6/#10, hoặc #16 từ bất kỳ `S` đến được) ⇒ đã đặt `PendingConfirmStatus`. Dòng sổ đối soát `reconcile:*` cũng ở trạng thái này khi mã hãng có cờ `IsConfirmedByCarrier = false` (đi như `Pull`, `MappedStatus` = đích — `D-550`) | Thiếu dòng này ⇒ job đối soát không biết vận đơn nào chờ xác nhận (TC-04, TC-35) |
| `Received` | `Rejected` | Guard §3.2 **không** thoả (`T` **không đến được** từ `S` theo đồ thị §3.1, hoặc `S` hấp thụ) ⇒ đã ném `0205` và đã log; **hoặc** guard idempotency trả `XungDotPayload`; **hoặc** `AttemptCount` (sau khi tăng) `≥ MaxEventProcessAttempts` (E7, `FailureCode = 0205`); **hoặc** không ánh xạ được `ProviderStatusCode` (`FailureCode = 0210`, `MappedStatus = null` + `Discrepancy(UnmappedStatusCode)` — `D-541` #9, S14) | Thiếu log ⇒ vi phạm BR-003 |
| `Received` | `Unmatched` | Job nhặt lại: không tìm thấy vận đơn **và** `ReceivedAtUtc` quá `UnmatchedEventWarnMinutes` ⇒ `FailureCode = 0204` | Phải **cảnh báo** (A4); **0** dòng `ShpDiscrepancies` (`D-536` AQ4) |
| `Received` | *(giữ `Received`)* | `UPDATE … WHERE Status = @expected` trên `Shipment` 0 dòng (E7) ⇒ UoW B2 rollback, `AttemptCount++` | **Không** `Rejected`: job nhặt lại xử lý theo trạng thái mới |
| `Received` | *(giữ `Received`, `AttemptCount` **không** đổi)* | B2 chưa tìm thấy vận đơn (A4, chưa quá tuổi) **hoặc** vận đơn `Created` mà khoá `shipment-create` bận (`D-536` AQ1) | Bận khoá / chưa khớp **không** phải lỗi xử lý ⇒ tăng đếm sẽ đẩy sự kiện hợp lệ tới `Rejected` qua `MaxEventProcessAttempts` (TC-44) |
| `Applied`/`IgnoredStale`/`Rejected`/`Unmatched`/`PendingConfirmation` *(và `Duplicate = 2` — giữ chỗ, v1 không ghi)* | *(bất kỳ)* | — | **Cấm** — đây là trạng thái **hấp thụ** của dòng; trigger DB (§5.2) từ chối `UPDATE`/`DELETE`, và `UPDATE … WHERE Status = 'Received'` ảnh hưởng **0 dòng** ⇒ **NÉM LỖI** (`XC-002` E7) |

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Webhook đến từ hãng — xác thực, ghi vết, ACK nhanh, xử lý sau

```mermaid
sequenceDiagram
    participant HV as Hãng vận chuyển
    participant API as HttpApi (AllowAnonymous)
    participant GUARD as IShipmentWebhookVerifier
    participant IDEM as IIdempotencyGuard (XC-002)
    participant DOM as Shipment (aggregate)
    participant DB as PostgreSQL
    participant BUS as Outbox (XC-002)

    HV->>API: «POST webhooks prov tenantCode + payload»
    API->>GUARD: «xác thực 4 lớp»
    alt «IP ngoài allowlist / token sai / quá lớn»
        GUARD-->>API: «từ chối»
        API-->>HV: «403 hoặc 413 + metric shipping_webhook_rejected_total»
    else «hợp lệ»
        GUARD-->>API: «chấp nhận + payload đã che»
        API->>DB: «B1 - INSERT ShipmentEvents Status Received»
        alt «23505 - trùng ProviderEventId»
            API->>DB: «UoW mới requiresNew - đọc PayloadHash dòng gốc»
            DB-->>API: «so PayloadHash - giống là duplicate - khác là xung đột khoá Messaging 0001 - cả hai KHÔNG ghi dòng mới»
            API-->>HV: «200 OK - log + metric»
        else «INSERT thành công»
            API-->>HV: «200 OK (ACK ngay - D4/D5)»
            Note over API,DB: «B2 bước đầu - đọc Shipment ngoài transaction - nếu Created thì TryAcquire shipment-create chờ 0 - bận thì thoát, giữ Received, không tăng AttemptCount, lock_skipped_total - D-536»
            API->>DB: «B2 - UoW transactional - đọc lại dòng sự kiện + tra lại Shipment theo provider + trackingCode - TRƯỚC guard»
            alt «không tìm thấy»
                API->>DB: «giữ Received, không tăng AttemptCount, 0 bản ghi guard - job nhặt lại đánh Unmatched khi quá UnmatchedEventWarnMinutes»
            else «tìm thấy»
                API->>IDEM: «ThucThiAsync shipping:webhook:prov + eventId - các bước dưới chạy trong xuLy»
                alt «TraVeKetQuaCu»
                    IDEM-->>API: «luồng khác đã xử lý xong - không side effect»
                else «DaThucThi»
                    API->>DOM: «ApplyProviderEvent - NÉM 0205 nếu sai - bắt trong xuLy, dòng Rejected commit»
                    DOM->>DB: «cập nhật entity + xmin, flush trong xuLy - lệch thì ném 0205, dòng sự kiện giữ Received»
                    API->>BUS: «ShipmentStatusChangedEto (cùng transaction)»
                    API->>DB: «ShipmentEvents Status Applied»
                end
            end
        end
    end
```

### 4.2 DFD — vì sao **webhook không đủ** để chạm tới tiền/kho/sổ sách

```mermaid
graph LR
    classDef proc fill:#cce5ff,stroke:#004085,stroke-width:2px;
    classDef warn fill:#f8d7da,stroke:#721c24,stroke-width:2px;
    classDef ok fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef store fill:#e2e3e5,stroke:#383d41,stroke-width:2px;

    WH["«Webhook hãng»<br/>KHONG co HMAC o GHTK"] --> A["«Xác thực 4 lớp»"]
    A --> B["«Ghi ShipmentEvents»<br/>append-only"]
    B --> C["«Chuyển trạng thái có guard»"]
    C --> D{"«Hai trạng thái ảnh hưởng tiền/kho?»"}
    D -- "«không»" --> E["«Áp dụng ngay»<br/>PickedUp InTransit OutForDelivery"]
    D -- "«có»" --> F["«Chờ xác nhận»<br/>PendingDeliveryConfirmation"]
    F --> G["«Job đối soát gọi API hãng»"]
    G --> H{"«Hãng xác nhận?»"}
    H -- "«có»" --> I["«Delivered hoặc Returned»<br/>Source = Reconciliation"]
    H -- "«không hoặc khác»" --> J["«Ghi Discrepancy»<br/>KHONG tự sửa số của hãng"]
    I --> K["«Outbox: ShipmentStatusChangedEto»"]
    K --> L["«Sales đóng đơn · REC-003 · EINV-001 · ACC-001»"]

    class A,B,C,E,F,G proc;
    class WH,J warn;
    class I,K,L ok;
    E --> M[("PostgreSQL<br/>Shipments · ShipmentEvents · Discrepancies")]
    class M store;
```

> 🔴 **Ghi rõ cho tài liệu khác:** nhánh `F → G → I` là **điều kiện tiên quyết** để `EINV-001` (hoá đơn)
> và `ACC-001` (xuất liệu kế toán) được phép ghi nhận doanh thu/hoàn tiền. Một đơn ở trạng thái
> `PendingDeliveryConfirmation` **chưa** được coi là đã giao. Đây là **ràng buộc bắt buộc**, không phải gợi ý —
> vì GHTK **không có HMAC** nên webhook một mình **không đủ** chứng cứ để lập chứng từ kế toán.

---

## 5. Mô hình dữ liệu

### 5.1 ERD

**Không áp dụng** — tệp đã có 4 sơ đồ Mermaid (§2, §3.1, §4.1, §4.2) và 4 bảng cùng module; thay thế bằng **Data Dictionary** ở §5.2 (đầy đủ cột + index + ràng buộc).

### 5.2 Bảng & cột (Data Dictionary)

> ⚠️ **Hiện trạng (đối chiếu 14/12/2026):** `ShpShipments` **đã có** — do `SHP-001` dựng (migration `20261213021124_Added_ShippingHub_CarriersAndShipments`, TC-41; cột `SHP-002` đã có sẵn — §11).
> **3 bảng còn lại** (`ShpShipmentEvents`, `ShpCarrierStatusMappings`, `ShpDiscrepancies`) **đã có** từ `W21-2b` (N249): migration `src/eCommerce.EntityFrameworkCore/Migrations/20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies.cs` (+ hàm + 2 trigger append-only).
> (Bản v0.1–v0.3 ghi "chưa có bảng nào", đúng ở thời điểm 19/11/2026.)
> 📌 **`ShpShipments` dùng chung với `SHP-001`** (ADR-09 của `SHP-001`): bảng do migration `SHP-001` tạo (`shp-001-…md:880-881`); mọi cột mới của `SHP-001` **phải** được ghi ở đây trước (`D-108` (6), `D-109`).

**Bảng `ShpShipments`** — vận đơn, do `SHP-001` tạo, `SHP-002` cập nhật trạng thái

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant sở hữu | `IMultiTenant`; ⚠️ `NULL` = 1 tenant (xem `XC-004` F1) |
| `OrderId` | `uuid` | ✖ | đơn hàng liên quan | tham chiếu mềm sang Sales (**cấm** module gọi app: đây là **id**, không phải navigation) |
| `OrderNumber` | `varchar(64)` | ✔ | số đơn (bản chụp, để hiển thị/grep) | do `SHP-001` ghi (Pha 1) |
| `Generation` | `int` | ✖ | thứ tự `Shipment` của đơn (`D-109`): `1 + max` của mọi `Shipment` cùng `(TenantId, OrderId)`; chỉ tăng khi tạo `Shipment` **mới** | `SHP-001` ghi (Pha 1); **bất biến**; CHECK `Generation >= 1` |
| `ChannelCode` | `varchar(32)` | ✔ | kênh bán phát sinh đơn | `null` với đơn website — **lấy từ đơn, KHÔNG từ payload webhook** |
| `ProviderCode` | `varchar(32)` | ✖ | mã hãng: `ghn`, `ghtk`, `viettelpost`… | khớp `Provider` trong log `XC-005` §5.2 |
| `ProviderTrackingCode` | `varchar(64)` | ✔ | **mã vận đơn do hãng cấp** — khoá đối chiếu quan trọng nhất | `null` tới khi hãng trả mã (`SHP-001` P3); unique **partial** (xem index) |
| `ClientOrderCode` | `varchar(64)` | ✖ | mã đơn phía ta gửi hãng = `"{orderId:N}-{generation}"` (`D-109`, hàm thuần ở `ShippingHub.Domain`) | sinh một lần ở Pha 1, **bất biến**. ⚠️ **Giới hạn v1** (SRS-delta S13): `ShpShipmentEvents` **không** có cột `ClientOrderCode`/`ShipmentId` ⇒ webhook thiếu `ProviderTrackingCode` bị `0203` ở `ParseAsync` (`SHP-002-arch.md` §3.2), **chưa** có đường tra theo cột này |
| `Status` | `int` | ✖ | trạng thái nội bộ (§3.1) — enum dùng chung `SHP-001` | mặc định `Draft` (xem bảng số bên dưới) |
| `StatusSource` | `int` | ✖ | `Webhook=0` · `Reconciliation=1` · `Manual=2` · `Pull=3` · `Command=4` (thêm ở cuối — `D-17`, `D-516` (2), S9) | ⭐ **căn cứ của BR-004**: chỉ `Reconciliation` đặt được `ConfirmedAtUtc`. `Command = 4` = trạng thái do **lệnh của ta** (`SHP-001`: tạo `Draft`/`Submitting`/`Created`/`SubmitFailed`, huỷ) — "**chưa có nguồn hãng**" (§3.2); `Command` ≠ 1 ⇒ CHECK BR-004 chặn `Delivered`/`Returned` |
| `ConfirmedAtUtc` | `timestamptz` | ✔ | thời điểm trạng thái **ảnh hưởng tiền** được **đối soát xác nhận** | `Delivered`/`Returned` **bắt buộc** có; `null` ⇒ **chưa** được lập chứng từ |
| `ProviderDeliveredAtUtc` | `timestamptz` | ✔ | **mốc giao**: thời điểm sự kiện `Delivered` của hãng, đã kẹp `min(ProviderOccurredAtUtc ?? ReceivedAtUtc, ReceivedAtUtc)`, của **lần đối soát xác nhận** (`D-567`), rồi kẹp tiếp với `nowUtc` của lần đó (cũng là `ConfirmedAtUtc`) để không bao giờ trái CHECK. ⬜ kế hoạch `W32-2` | chỉ ghi khi đích `Delivered` + `Source = Reconciliation`, cùng cửa với `ConfirmedAtUtc`; luôn ≤ `ConfirmedAtUtc`; xác nhận không kèm mốc hãng (`ConfirmFromReconciliation`) ⇒ ghi bằng `ConfirmedAtUtc`; mốc < `CreatedAtUtc` ⇒ ghi `NULL` + log `Warning`. `NULL` ⇒ bên đọc dùng `ConfirmedAtUtc`. `Returned`/webhook/`Pull`/sửa tay **không** ghi. **Khác** `ShipmentDeliveredEto.DeliveredAtUtc` (= `ConfirmedAtUtc`, không đổi) |
| `PendingConfirmStatus` | `int` | ✔ | trạng thái `Delivered`/`Returned` mà webhook đã báo nhưng **chưa** được đối soát xác nhận | `null` = không chờ; job đối soát ưu tiên các dòng `IS NOT NULL`; xoá về `null` khi đối soát xác nhận hoặc ghi `Discrepancy` |
| `ProviderStatusCode` | `varchar(64)` | ✔ | mã trạng thái **thô** của hãng (D6) | giữ để đối soát & phát hiện map sai |
| `LastProviderEventAtUtc` | `timestamptz` | ✔ | **mốc đã kẹp** `min(ProviderOccurredAtUtc, ReceivedAtUtc)` **lớn nhất** đã áp dụng (`D-551` A2) | dùng cho guard #14 (sai thứ tự); chỉ tiến khi mốc mới lớn hơn (✅ `Shipment.cs:302`, `:361-362`) — kể cả ở ngoại lệ #14 của đối soát `Delivered`/`Returned` (mốc cũ hơn ⇒ giữ giá trị cũ) |
| `SlaDueAtUtc` | `timestamptz` | ✔ | hạn giao dự kiến | job đối soát chọn vận đơn **quá hạn** theo cột này |
| `ReconcileAttemptCount` | `int` | ✖ | số lần gọi API hãng **thất bại liên tiếp** | mặc định `0`; `++` khi gọi thất bại (trừ vận đơn bị webhook đưa về hấp thụ trong lúc gọi hãng — §12, `D-547`), **reset về `0`** khi gọi thành công (kể cả khi hãng trả "chưa đổi"); job **bỏ qua** vận đơn có giá trị `≥ MaxReconcileAttempts` (trần tránh gọi vô hạn) tới khi `TriggerReconcileAsync` thành công (TC-39) |
| `LastReconciledAtUtc` | `timestamptz` | ✔ | lần đối soát gần nhất | |
| `CodAmount` | `numeric(18,4)` | ✖ | **số tiền thu hộ** | ⚠️ `decimal`, **không bao giờ** `double` (`XC-001` BR-008) |
| `CodCurrency` | `char(3)` | ✖ | ISO-4217, mặc định `VND` | theo `XC-001` §5.2 |
| `ShippingFee` / `ShippingFeeCurrency` | `numeric(18,4)` / `char(3)` | ✔ / ✔ | phí vận chuyển **hãng báo** | `SHP-001` ghi (Pha 3); **nullable** (G3, `D-516` (1), S9): `Draft`/`Submitting`/`SubmitFailed`/`Cancelled`-từ-`Draft` chưa có phí, **cấm** mặc định `0`; CHECK `ShippingFeeCurrency ~ '^[A-Z]{3}$'` (`NULL` ⇒ thoả) + `CK_ShpShipments_PhiKhiCoTrangThaiHang` (index & ràng buộc dưới) |
| `EstimatedShippingFee` | `numeric(18,4)` | ✔ | phí **ước tính** đã hiển thị cho khách | `SHP-001` ghi — để phát hiện lệch phí |
| `SubmitAttemptCount` | `int` | ✖ | số lần đã gọi hãng tạo vận đơn | `SHP-001` ghi; mặc định `0` |
| `TotalWeightGrams` | `int` | ✔ | tổng cân nặng đã gửi hãng (gram) | `SHP-001` ghi |
| *(nhóm cột snapshot giao — tên + kiểu: xem `shp-001-adapter-ghn-tinh-phi-van-don.md` §5.2, G1/S9)* | text / `int` (nullable) | ✔ | **bản sao** địa chỉ đã gửi hãng: tên + SĐT người nhận, `SchemaVersion`, mã/tên tỉnh-huyện-xã, `SoNhaDuong`, `DiaChiDayDu` (`D-108` (6), `D-77`) | `SHP-001` ghi (Pha 1), bất biến; **một nguồn** định nghĩa tên/kiểu là `SHP-001` §5.2 (không chép lại ở đây); là PII ⇒ thuộc nợ ẩn danh `ADDR-004` ADR-11 (`D-108` N3); **không** dựng lại từ `AddrCarrierMappings` |
| `FailureCode` / `FailureReason` | `varchar(64)` / `varchar(2048)` | ✔ / ✔ | lỗi gần nhất (tạo vận đơn hoặc đối soát) | **đã che** dữ liệu nhạy cảm |
| `CreatedAtUtc` | `timestamptz` | ✖ | thời điểm tạo bản ghi | `SHP-001` ghi (Pha 1); dòng thêm để khớp `SHP-001` §5.2 (G4, S9) |
| `RowVersion` | `xmin` (ánh xạ `uint`) | ✖ | optimistic concurrency | `IsRowVersion()` ⇒ cột hệ thống `xmin`, không thêm cột thật (`XC-002` §5.2.3) |

**Giá trị số `ShipmentStatus`** (✅ đã chốt theo `SHP-001-Q16` (a) — `D-114` R0, giữ số bảng này; §15 Q9; `D-17`: đã lưu DB thì **không** đổi, chỉ thêm ở cuối). ⚠️ Số **không** xếp theo tiến độ (`DeliveryFailed = 4`, `Redelivery = 5` quay về `OutForDelivery = 3`) ⇒ "tiến/lùi" **không** so số (§3.2 #16, `D-119`)

| Giá trị | Số | Giá trị | Số | Giá trị | Số |
|---|---|---|---|---|---|
| `Created` | 0 | `DeliveryFailed` | 4 | `Returned` | 8 |
| `PickedUp` | 1 | `Redelivery` | 5 | `Cancelled` | 9 |
| `InTransit` | 2 | `Returning` | 6 | `Draft` *(SHP-001)* | 10 |
| `OutForDelivery` | 3 | `Delivered` | 7 | `Submitting` · `SubmitFailed` *(SHP-001)* | 11 · 12 |

**Bảng `ShpShipmentEvents`** — ⭐ **SỔ THEO DÕI APPEND-ONLY** (bất biến của tài liệu này)

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant | `IMultiTenant` + query filter; ✔ nullable vì 1 tenant ⇒ `NULL` (khớp `ShpShipments`, `SHP-001-Q20` (a)) — unique bên dưới dùng `NULLS NOT DISTINCT` |
| `ProviderCode` | `varchar(32)` | ✖ | mã hãng | **lấy từ URL**, không từ payload (D8) |
| `ProviderEventId` | `varchar(128)` | ✖ | ID sự kiện **do hãng cấp**; hãng không cấp ⇒ `"h:" + PayloadHash` (`D-114` R2 `SHP-002-Q1`); dòng do đối soát: `"reconcile:{runId}:{shipmentId:N}"` (`ShipmentEventKeys.Reconcile`, `ShipmentEventKeys.cs:33-39`) | ⭐ **khoá chống trùng tầng transport** (D3). ⚠️ **chưa kiểm chứng** hãng nào cấp (xem §15 Q1) |
| `ProviderTrackingCode` | `varchar(64)` | ✔ | mã vận đơn trong payload | |
| `ProviderStatusCode` | `varchar(64)` | ✔ | mã trạng thái thô | |
| `MappedStatus` | `int` | ✔ | trạng thái nội bộ sau ánh xạ | `null` = **không ánh xạ được** ⇒ **bắt buộc** `Discrepancy` (NFR-010) |
| `ProviderOccurredAtUtc` | `timestamptz` | ✔ | thời điểm hãng báo sự kiện xảy ra | `null` nếu hãng không gửi ⇒ xem D10/§15 Q3 |
| `ReceivedAtUtc` | `timestamptz` | ✖ | thời điểm ta nhận | |
| `ProcessedAtUtc` | `timestamptz` | ✔ | thời điểm xử lý xong | |
| `Status` | `int` | ✖ | `Received=0` · `Applied=1` · `Duplicate=2` *(giữ chỗ — v1 không ghi, webhook trùng không có dòng riêng: A1)* · `IgnoredStale=3` · `Rejected=4` · `Unmatched=5` · `PendingConfirmation=6` | §3.3; chỉ thêm ở cuối (`D-17`) |
| `AttemptCount` | `int` | ✖ | số lần xử lý | mặc định `0` |
| `PayloadHash` | `char(64)` | ✖ | **SHA-256** payload **canonical** (dòng đối soát: `CanonicalJsonHasher.Bam` của JSON tối thiểu — `ShipmentReconciler.cs:344`) | phát hiện **xung đột khoá** (E8, `XC-002` BR-006) |
| `PayloadHashVersion` | `int` | ✖ | phiên bản thuật toán hash | mặc định `1` (`XC-002` Q9) |
| `RawPayloadMasked` | `text` | ✖ | raw payload **ĐÃ CHE**; dòng đối soát: JSON tối thiểu `{source, providerStatusCode, providerOccurredAtUtc, codAmount, codCurrency, hasCarrierReason}` qua `ShipmentWebhookPayloadMasker.Apply` — **không** mã vận đơn, **không** văn bản lý do (`D-546` (4), `ShipmentReconciler.cs:346`, `:518-527`) | ⚠️ **cấm** lưu payload thô (BR-006). Cách che (`D-552` A1, ✅ `ShipmentWebhookPayloadMasker.cs:77-171`): thân bắt đầu bằng `{`/`[` và `JsonNode.Parse` được ⇒ **duyệt cây**: thuộc tính có tên khớp trọn tập khoá nhạy cảm (`:34-43`, không phân biệt hoa/thường; nhóm tên nhận cả dạng số nhiều `names`, `full_names`/`fullNames`, `{to\|from\|receiver\|recipient\|customer\|sender\|buyer\|contact\|shipper}_names` và camelCase — `D-553`; `phones`/`emails`/`addresses` đã phủ sẵn) ⇒ **cả giá trị bất kể kiểu** (chuỗi/số/object/array/bool) thành `"***"`; chuỗi còn lại qua Email → SĐT VN → 12–19 chữ số; ghi lại bằng `ToJsonString()` (JSON hợp lệ; `PayloadHash` băm thân gốc). Không parse được / không phải JSON ⇒ đường regex dự phòng. Hàm thuần, **không** ném |
| `SourceIp` | `varchar(64)` | ✔ | IP nguồn đã kiểm allowlist; dòng đối soát: `NULL` (không có IP nguồn — `ShipmentReconciler.cs:347`) | phục vụ điều tra |
| `FailureCode` | `varchar(64)` | ✔ | mã lỗi nghiệp vụ nếu bị từ chối | ví dụ `eCommerce:Shipping:0205` |
| `CorrelationId` | `varchar(64)` | ✔ | truy vết end-to-end | `XC-005` |
| `RowVersion` | `xmin` | ✖ | optimistic concurrency | chống 2 luồng cùng xử lý 1 sự kiện |

> 🔒 **APPEND-ONLY (BR-005):** **danh sách trắng** — chỉ **5 cột xử lý** (`Status`, `AttemptCount`, `ProcessedAtUtc`, `FailureCode`, `MappedStatus`)
> được đổi, và **chỉ** khi `Status = Received` (`UPDATE … WHERE Status = 0`) — `0` dòng ⇒ **NÉM LỖI**. **Mọi** cột khác là bất biến
> (payload/bằng chứng: `Id`, `TenantId`, `ProviderCode`, `ProviderEventId`, `ProviderTrackingCode`, `ProviderStatusCode`, `ProviderOccurredAtUtc`, `ReceivedAtUtc`, `PayloadHash`, `PayloadHashVersion`, `RawPayloadMasked`, `SourceIp`, `CorrelationId`); cột thêm sau mặc định bất biến.
> **Cơ chế ở DB (không chỉ review):** `UPDATE` bị từ chối khi `OLD."Status" <> 0` **hoặc** khi bất kỳ cột nào **ngoài** 5 cột xử lý đổi giá trị (so theo danh sách trắng, không liệt kê cột cấm); `DELETE` và `TRUNCATE` bị từ chối mọi dòng. **Hai trigger, một hàm** `shp_shipment_events_append_only()` (`ERRCODE '23001'`, `D-541` #10, S24): `TR_ShpShipmentEvents_AppendOnly` = `BEFORE UPDATE OR DELETE … FOR EACH ROW`, `TR_ShpShipmentEvents_NoTruncate` = `BEFORE TRUNCATE … FOR EACH STATEMENT`; tên là hằng trong `ShippingHubConsts`; `Down()` `DROP TRIGGER` cả hai rồi `DROP FUNCTION` (⬜ kế hoạch `W21-2`). Tạo bằng SQL thô trong migration (§11). Xoá theo chính sách lưu trữ dữ liệu **ngoài phạm vi v1** — nếu cần phải qua migration có người duyệt (TC-06).

> 🔎 **Tra sự kiện của một vận đơn (SRS-delta S13):** bảng **không** có `ShipmentId`/`ClientOrderCode` ⇒ `GetEventsAsync` lọc theo `(ProviderCode, ProviderTrackingCode)` của vận đơn
> (index `(TenantId, ProviderTrackingCode, ProviderOccurredAtUtc)`); vận đơn chưa có mã hãng ⇒ timeline rỗng. Dòng do đối soát/sửa tay mang mã hãng của vận đơn. Sự kiện không khớp tra bằng
> `Status = Unmatched` (index `(TenantId, Status, ReceivedAtUtc)` — `D-536` AQ4). Thêm cột `ShipmentId` = đổi BR-005 (danh sách cột) ⇒ ngoài v1.

**Bảng `ShpCarrierStatusMappings`** — ánh xạ mã trạng thái hãng → nội bộ (**DỮ LIỆU, không hard-code** — D6/BR-009)

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | `null` = dùng chung (mặc định của hãng) | |
| `ProviderCode` | `varchar(32)` | ✖ | mã hãng | |
| `ProviderStatusCode` | `varchar(64)` | ✖ | mã thô của hãng | unique theo `(TenantId, ProviderCode, ProviderStatusCode, EffectiveFrom)` (bảng index bên dưới) — cho phép nhiều khung hiệu lực của cùng một mã |
| `InternalStatus` | `int` | ✖ | trạng thái nội bộ | |
| `IsConfirmedByCarrier` | `bool` | ✖ | mã này có được coi là **xác nhận cuối** không | ⚠️ mặc định **`false`** — bật `true` cần **kế toán + kiến trúc trưởng** duyệt (vì ảnh hưởng tiền). **Có hiệu lực ở đối soát (`D-550`):** mapper trả `InternalStatus` **và** cờ của **cùng một** dòng hiệu lực; đích `Delivered`/`Returned` chỉ được xác nhận khi cờ `true`, cờ `false` ⇒ đi như `Pull` (§3.2 #6/#10/#16) + log `Warning`; đích khác không đọc cờ; webhook **không** đọc cờ (cờ `true` vẫn chỉ `PendingConfirmation`). ✅ `CarrierStatusMapper.cs:59-69`, `ShipmentReconciler.cs:369-376`. **Điều kiện release:** kế toán (M4) duyệt cờ `true` cho từng mã `Delivered`/`Returned` của từng hãng sau khi có mã thật (Q1, R3-2) — chưa duyệt ⇒ mọi vận đơn dừng ở "chờ xác nhận" |
| `Note` | `varchar(512)` | ✔ | ghi chú | |
| `EffectiveFrom` / `EffectiveTo` | `date` / `date` | ✖ / ✔ | khung hiệu lực | kế thừa khuôn `XC-006` (**cấm** sửa đè bản ghi đang hiệu lực). So với **ngày UTC** của `ProviderOccurredAtUtc ?? ReceivedAtUtc`: `EffectiveFrom ≤ ngày < EffectiveTo` (`EffectiveTo` `NULL` = không hạn). Tra: dòng của tenant hiện tại **trước**; không có ⇒ dòng dùng chung (`TenantId NULL`) đọc trong `ICurrentTenant.Change(null)` — query filter `IMultiTenant` ẩn dòng `NULL` khi đang ở tenant (SRS-delta S11, TC-52) |
| `ApprovedBy` / `ApprovedAtUtc` | `uuid` / `timestamptz` | ✔ | người duyệt | có **audit** |

**Bảng `ShpDiscrepancies`** — lệch phát hiện khi đối soát

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant | nullable như `ShpShipments`; unique bên dưới `NULLS NOT DISTINCT` |
| `ShipmentId` | `uuid` | ✖ | vận đơn | **NOT NULL** giữ (`D-536` AQ4): nullable sẽ làm hai unique `NULLS NOT DISTINCT` gộp mọi lệch không có vận đơn vào một dòng; FK `Restrict` → `ShpShipments` |
| `RunId` | `varchar(40)` | ✖ | khoá chạy lại: job = `yyyyMMddHHmm` của kỳ (§7.3); `TriggerReconcileAsync` = `"man:" + yyyyMMddHHmm` (SRS-delta S10); phát hiện ở luồng webhook = `"evt:" + ShipmentEvents.Id` | ⭐ chống ghi lệch trùng khi job chạy lại cùng kỳ (BR-013) — `DetectedAtUtc` **đổi mỗi lần chạy** nên không thể làm khoá |
| `Kind` | `int` | ✖ | `StatusMismatch=0` · `StuckInTransit=1` · `WebhookOnly=2` · `AmountMismatch=3` · `UnmappedStatusCode=4` · `UnmatchedEvent=5` *(giữ chỗ — v1 **không** ghi, `D-536` AQ4)* | chỉ thêm ở cuối, không xoá/đổi số (`D-17`); sự kiện không khớp chỉ có dòng `ShpShipmentEvents.Status = Unmatched` + log + metric (TC-50). **`StuckInTransit`** = "không xác nhận được tiến triển từ hãng" (`D-546` (2)): (i) chạm `MaxReconcileAttempts` (gọi hãng thất bại / `Found = false` liên tiếp — `ShipmentReconciler.cs:223-227`) **hoặc** (ii) job: reconcile trả `Unchanged` (không phải phát lại) ∧ vận đơn còn đủ điều kiện ∧ **quá hạn** — có `SlaDueAtUtc` thì `SlaDueAtUtc < now`, không có thì `(LastProviderEventAtUtc ?? CreatedAtUtc)` cũ hơn `StuckInTransitHours` (`ShipmentReconcileJob.cs:286-288`, `:311-340`); `ExpectedStatus = Status`, `ActualStatus` `NULL`, `Amount*` `NULL` |
| `ExpectedStatus` / `ActualStatus` | `int` | ✖ / **✔** | trạng thái ta đang giữ (`WebhookOnly`: `PendingConfirmStatus` vừa xoá) / trạng thái hãng **đã ánh xạ** | `ActualStatus` `NULL` = không biết trạng thái hãng (hãng không báo / không ánh xạ được — `UnmappedStatusCode` luôn `NULL`); **bắt buộc** có với `StatusMismatch`/`WebhookOnly` (`D-544` Q4; cấm giá trị giả). As-built: chặn ở Domain `ShipmentDiscrepancy.cs:79-82` + CHECK DB `CK_ShpDiscrepancies_ActualStatus` ✅ (bảng ràng buộc dưới) |
| `ExpectedAmount` / `ActualAmount` | `numeric(18,4)` | ✔ / ✔ | tiền COD ta đang giữ / hãng báo | ⚠️ so qua `Money.Equals` (**BR-007**), **cấm** `==`; khác loại tiền ⇒ `AmountMismatch`, **không** quy đổi (`D-544` Q5) |
| `Currency` | `char(3)` | ✔ | ISO-4217 — loại tiền của `ExpectedAmount` (ta) | có `ExpectedAmount` ⇒ bắt buộc (`ShipmentDiscrepancy.cs:83-84`) |
| `ActualCurrency` | `char(3)` | ✔ | ISO-4217 — loại tiền của `ActualAmount` (hãng) | `D-544` Q5: có `ActualAmount` ⇒ bắt buộc, **không** mượn `Currency` (`ShipmentDiscrepancy.cs:85-86`, `GetActualMoney()` `:122`); migration `20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies.cs:49` |
| `DetectedAtUtc` | `timestamptz` | ✖ | thời điểm phát hiện **lần đầu** | |
| `LastSeenAtUtc` | `timestamptz` | ✖ | lần gần nhất job/webhook **thấy lại** đúng lệch này | = `DetectedAtUtc` khi tạo; cập nhật mỗi kỳ khi lệch còn đó (BR-013) — **không** tạo dòng mới |
| `ResolvedAtUtc` | `timestamptz` | ✔ | thời điểm xử lý xong | `NULL` = chưa xử lý |
| `ResolutionNote` | `varchar(2048)` | ✔ | cách xử lý | **đã che** dữ liệu nhạy cảm |

**Index & ràng buộc** *(phần hay bị bỏ sót nhất — theo `docs/templates/feature-design-template.md:216`)*

| Bảng | Loại | Cột | Mục đích |
|---|---|---|---|
| `ShpShipments` | **UNIQUE** `NULLS NOT DISTINCT`, **partial** `WHERE "ProviderTrackingCode" IS NOT NULL` | `(TenantId, ProviderCode, ProviderTrackingCode)` | tra vận đơn từ webhook — **hàng rào chống tạo 2 vận đơn cho 1 mã hãng**. 📌 Không partial thì mọi `Shipment` thứ hai chưa có mã (`NULL`) bị `23505` oan (`SHP-001` F11) |
| `ShpShipments` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ProviderCode, ClientOrderCode)` | chống 2 vận đơn cho 1 mã phía ta (`SHP-001` BR-003); tra từ webhook không kèm mã hãng **chưa** có đường ở v1 (S13 — xem cột `ClientOrderCode`) |
| `ShpShipments` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, OrderId, Generation)` | `D-109`: mỗi đơn một `Shipment` cho mỗi generation — chặn hai Pha 1 đồng thời (`23505`) |
| `ShpShipments` | CHECK | `Generation >= 1` | `D-109` |
| `ShpShipments` | INDEX | `(TenantId, ProviderCode, LastReconciledAtUtc) WHERE "PendingConfirmStatus" IS NOT NULL` | job đối soát ưu tiên vận đơn đang chờ xác nhận `Delivered`/`Returned` |
| `ShpShipments` | INDEX | `(TenantId, Status, SlaDueAtUtc)` | ⭐ job đối soát: *"vận đơn chưa kết thúc và đã quá hạn"* |
| `ShpShipments` | INDEX | `(TenantId, ProviderCode, LastReconciledAtUtc)` | chọn vận đơn **lâu chưa đối soát** |
| `ShpShipments` | CHECK | `CodAmount >= 0 AND ShippingFee >= 0` | bất biến tiền ở tầng DB (`ShippingFee` `NULL` ⇒ thoả) |
| `ShpShipments` | CHECK | `CodCurrency ~ '^[A-Z]{3}$'` | theo khuyến nghị `XC-001` §5.2 |
| `ShpShipments` | CHECK `CK_ShpShipments_PhiKhiCoTrangThaiHang` | `"Status" IN (9, 10, 11, 12) OR ("ShippingFee" IS NOT NULL AND "ShippingFeeCurrency" IS NOT NULL)` | G3 (`D-516` (1), S9): mọi trạng thái do hãng xác nhận (`Created 0`…`Returned 8`) **bắt buộc** có phí; miễn `Cancelled 9` (có thể từ `Draft`), `Draft 10`, `Submitting 11`, `SubmitFailed 12`. Định nghĩa trùng `SHP-001` §5.2 (một migration `SHP-001` tạo) |
| `ShpShipments` | CHECK | `("Status" NOT IN (7, 8)) OR ("ConfirmedAtUtc" IS NOT NULL AND "StatusSource" = 1)` (7 = `Delivered`, 8 = `Returned`, 1 = `Reconciliation` — bảng số ở trên, ✅ đã chốt Q9) | 🚨 **BR-004 ở tầng DB, đủ hai vế**: `Delivered`/`Returned` **bắt buộc** có `ConfirmedAtUtc` **và** `StatusSource = Reconciliation` — ⭐ đây là câu trả lời cho *"bỏ tầng ứng dụng đi, DB có chặn không?"* (D2 của `XC-003`) |
| `ShpShipments` | CHECK `CK_ShpShipments_ProviderDeliveredAt` | `"ProviderDeliveredAtUtc" IS NULL OR ("Status" = 7 AND "ProviderDeliveredAtUtc" <= "ConfirmedAtUtc")` | mốc giao chỉ có ở vận đơn `Delivered` và không sau lúc xác nhận (`D-567` (1)) — ⬜ kế hoạch `W32-2`, như hai index dưới |
| `ShpShipments` | INDEX `IX_ShpShipments_TenantId_ConfirmedAt_Delivered` | `(TenantId, ConfirmedAtUtc, Id) WHERE "Status" = 7` | cổng đọc §7.4 theo ngày xác nhận |
| `ShpShipments` | INDEX `IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered` | `(TenantId, ProviderDeliveredAtUtc) WHERE "Status" = 7 AND "ProviderDeliveredAtUtc" IS NOT NULL` | cổng đọc §7.4 theo mốc giao |
| `ShpShipmentEvents` | **UNIQUE** `NULLS NOT DISTINCT` `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` (58 ký tự) | `(TenantId, ProviderCode, ProviderEventId)` | ⭐ **idempotency tầng transport** (D3) — chống webhook gửi trùng **ở DB**: `INSERT` thứ hai ⇒ `23505` (B1 bắt, A1/E8). ⬜ kế hoạch `W21-2`: thêm hằng vào `ShippingHubConsts.IndexNames` (khối hiện có `ShippingHubConsts.cs:51-96`), dùng **chung** cho `HasDatabaseName` và B1 (`LaTrungTheoTen`) — lệch tên ⇒ mọi webhook trùng thành `500` (TC-02 đỏ) |
| `ShpShipmentEvents` | **TRIGGER** `TR_ShpShipmentEvents_AppendOnly` (`BEFORE UPDATE OR DELETE`, ROW) + `TR_ShpShipmentEvents_NoTruncate` (`BEFORE TRUNCATE`, STATEMENT), cùng hàm `shp_shipment_events_append_only()` (SQL thô trong migration — `D-541` #10, S24) | toàn bảng | ⭐ **BR-005 ở tầng DB**: từ chối `UPDATE` khi `OLD."Status" <> 0` hoặc khi đổi cột bất biến; từ chối mọi `DELETE` và `TRUNCATE` ⇒ `23001` (TC-06) |
| `ShpShipmentEvents` | INDEX | `(TenantId, Status, ReceivedAtUtc)` | job nhặt lại `Received` quá N phút |
| `ShpShipmentEvents` | INDEX | `(TenantId, ProviderTrackingCode, ProviderOccurredAtUtc)` | dựng lại lịch sử 1 vận đơn |
| `ShpShipmentEvents` | INDEX | `(PayloadHash)` | điều tra **xung đột khoá** (E8) |
| `ShpShipmentEvents` | CHECK | `PayloadHash ~ '^[0-9a-f]{64}$'` | bắt buộc SHA-256 hex thường |
| `ShpCarrierStatusMappings` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ProviderCode, ProviderStatusCode, EffectiveFrom)` | chống trùng khung (`TenantId = NULL` = dùng chung) |
| `ShpDiscrepancies` | **UNIQUE** `NULLS NOT DISTINCT` `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId` (50 ký tự) | `(TenantId, ShipmentId, Kind, RunId)` | chống ghi lệch trùng khi job chạy lại **cùng kỳ** (BR-013) |
| `ShpDiscrepancies` | **UNIQUE** `NULLS NOT DISTINCT`, **partial** `WHERE "ResolvedAtUtc" IS NULL` `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open` (49 ký tự) | `(TenantId, ShipmentId, Kind)` | chống ghi lệch trùng **qua nhiều kỳ**: một vận đơn có tối đa **1** lệch chưa xử lý mỗi `Kind` (BR-013, TC-38). Ghi theo khuôn B1: **đọc** dòng mở `(TenantId, ShipmentId, Kind, ResolvedAtUtc IS NULL)` trước — có ⇒ chỉ cập nhật `LastSeenAtUtc`, không chèn, không phát ETO; chưa có ⇒ chèn + ETO. Ca đua `23505` (nhận theo **tên** một trong hai unique của bảng; tên/SqlState khác ⇒ ném lại) ⇒ **cấm** đọc/ghi tiếp trong UoW đó (`25P02`); đọc lại ở UoW mới — có dòng mở ⇒ chỉ `LastSeenAtUtc`; **không** có (đụng `…_Kind_RunId` với dòng cùng `RunId` **đã xử lý**) ⇒ log `Information` + bỏ qua, xem §12 B3. Hai tên cũng vào `ShippingHubConsts.IndexNames` (⬜ `W21-2`) |
| `ShpDiscrepancies` | INDEX | `(TenantId, ResolvedAtUtc, DetectedAtUtc)` | màn hình "lệch chưa xử lý" |
| `ShpDiscrepancies` | CHECK ×3 — ✅ lát `W21-2d0` (`D-545` Q13 theo `D-544` Q4 (2), Q5 (2)) | `ShippingHubConsts.CheckNames.DiscrepancyActualStatus` = `CK_ShpDiscrepancies_ActualStatus` `"ActualStatus" IS NOT NULL OR "Kind" NOT IN (0, 2)` · `CheckNames.DiscrepancyActualCurrency` = `CK_ShpDiscrepancies_ActualCurrency` `"ActualCurrency" ~ '^[A-Z]{3}$'` (NULL thoả) · `CheckNames.DiscrepancyActualAmountCurrency` = `CK_ShpDiscrepancies_ActualAmount_Currency` `"ActualAmount" IS NULL OR "ActualCurrency" IS NOT NULL` (`ShippingHubConsts.cs:164-167`; `0`/`2` dựng từ `ShipmentDiscrepancyKind`, không gõ tay — `ShippingHubDbContextModelCreatingExtensions.cs:362-371`) | luật null `ActualStatus` + loại tiền hãng ở tầng DB (cùng Domain `ShipmentDiscrepancy.cs:79-88`). Migration EF sinh `20261214091433_Added_ShippingHub_DiscrepancyChecks` (`Up()` chỉ 3 `AddCheckConstraint`, `Down()` 3 `DropCheckConstraint`; đã áp DB dev), `SHP-002-arch.md` §4.2 |

> ⚠️ **`NULLS NOT DISTINCT` (kế thừa `XC-004` F1, bất biến CLAUDE.md §7):** hệ thống chạy **1 tenant** ⇒ `TenantId` **có thể là `NULL`**,
> và unique index mặc định của PostgreSQL (`NULLS DISTINCT`) **mất tác dụng**. **MỌI** UNIQUE ở bảng trên **phải** khai `NULLS NOT DISTINCT`.
> Khuôn code đã có: Address thay index bằng SQL thô trong migration để có `NULLS NOT DISTINCT`
> (`modules/Address/eCommerce.Address.EntityFrameworkCore/AddressDbContextModelCreatingExtensions.cs:15`, `:21`).
> Migration ShippingHub đã có (`SHP-001` + `20261214041701` của `W21-2b`); unique `NULLS NOT DISTINCT` đã đo trên PostgreSQL thật (Testcontainers, `PostgreSqlShippingHubShp002SchemaTests.cs` — N249). **Không** coi `IIdempotencyGuard` là hàng rào duy nhất.

---

## 6. Hợp đồng API

### 6.1 Application Service & Domain Service

| Mục | Giá trị |
|---|---|
| Interface (nội bộ) | `IShipmentAppService` — đặt tại `eCommerce.ShippingHub.Application.Contracts` |
| Implementation | `ShipmentAppService` — đặt tại `eCommerce.ShippingHub.Application` |
| Interface (webhook) | `IShipmentWebhookVerifier` — **một implementation cho mỗi hãng**; chọn qua `IShipmentWebhookVerifierFactory.TryGet(providerCode)` (không có ⇒ `0207`; khuôn `ShippingCarrierProviderFactory`). **Cả hai ở `eCommerce.ShippingHub.Domain`**, namespace `eCommerce.ShippingHub.Webhooks` (SRS-delta S3). Receiver B1 (`ShipmentWebhookReceiver`) + processor B2 (`ShipmentEventProcessor`) + `IWebhookTenantResolver` ở **`Application`**, **không** ở `Application.Contracts` tới khi mở controller (P10 — `SHP-002-arch.md` §2.3). **`ParseAsync` phải đọc được thân đã che** (B2 parse lại từ `RawPayloadMasked` — `ShipmentEventProcessor.cs:438`, `D-545` Q12) |
| Cổng đọc trạng thái hãng (đối soát) | `IShippingCarrierStatusReader` (tuỳ chọn, `ShippingHub.Domain`, `eCommerce.ShippingHub.Carriers`) + `CarrierShipmentStatusResult`; lấy qua `IShippingCarrierProviderFactory.TryGetStatusReader(providerCode)` — `null` ⇒ outcome `NotSupported`, **không** đổi dữ liệu (SRS-delta S9, `SHP-002-arch.md` §3.4). WP-21 **0** reader thật (endpoint chưa xác minh — §15 Q1) |
| `[Authorize]` | **cấp CLASS** (bắt buộc — `XC-004` BR-001). **Ngoại lệ duy nhất**: controller webhook (§6.2) |

```csharp
namespace eCommerce.ShippingHub.Webhooks;   // ShippingHub.Domain (SRS-delta S3)

/// Hợp đồng xác thực webhook — MỖI HÃNG MỘT IMPLEMENTATION.
/// 🚨 Vì sao phải là abstraction: GHTK KHÔNG có HMAC, GHN có chữ ký.
///    Nếu nhét logic xác thực vào một controller chung thì hãng yếu nhất
///    sẽ quyết định mức bảo mật của TẤT CẢ (đúng loại lỗi "mức bảo mật bằng
///    mắt xích yếu nhất" mà cảnh báo đầu tài liệu nói tới).
public interface IShipmentWebhookVerifier
{
    string ProviderCode { get; }

    /// Kiểm 4 lớp (BR-001) TRƯỚC khi parse payload.
    /// Kết quả trả về phải nói rõ LỚP NÀO thất bại (để metric có nhãn `reason` hữu hạn).
    Task<WebhookVerificationResult> VerifyAsync(
        WebhookVerificationContext context,
        CancellationToken cancellationToken = default);

    /// Chuẩn hoá payload → sự kiện chuẩn của ta. KHÔNG gọi DB, KHÔNG gọi mạng.
    /// ParseAsync phải đọc được thân đã che (B2 parse lại từ RawPayloadMasked — D-545 Q12):
    /// ParseAsync(Masker.Apply(x)) trả cùng ProviderEventId/Tracking/StatusCode/OccurredAt như ParseAsync(x),
    /// Reason không rỗng với DeliveryFailed (ca hợp đồng bắt buộc ở WP gắn verifier thật — §15.1 Q12).
    Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default);
}

public sealed record WebhookVerificationContext(
    string RawBody,
    string SourceIp,
    string? HashToken,
    string TenantCode,
    IReadOnlyDictionary<string, string> Headers);

public sealed record WebhookVerificationResult(
    bool Accepted,
    string? FailureCode,      // eCommerce:Shipping:NNNN
    string? FailureReason,    // nhãn hữu hạn cho metric (6 nhãn, §13): "ip_not_allowed" · "bad_token" · "too_large" · "malformed" · "not_configured" · "unknown_tenant"
    string? ProviderEventId,  // ⚠️ có thể null nếu hãng không cấp (xem §15 Q1)
    string? ProviderTrackingCode,
    string? ProviderStatusCode,
    DateTime? ProviderOccurredAtUtc,
    decimal? CodAmount,
    string RawPayloadMasked); // ⚠️ ĐÃ CHE trước khi trả ra

public interface IShipmentWebhookVerifierFactory
{
    IShipmentWebhookVerifier? TryGet(string providerCode);   // không có ⇒ 0207 (fail-closed)
}

// ── Đối soát (SRS-delta S9): KHÔNG có interface công khai `IShipmentStatusReconciler` —
//    class nội bộ `ShipmentReconciler` (Application), dùng chung cho job + `TriggerReconcileAsync`.
namespace eCommerce.ShippingHub.Carriers;   // ShippingHub.Domain
public interface IShippingCarrierStatusReader
{
    string ProviderCode { get; }
    Task<CarrierShipmentStatusResult> GetStatusAsync(string providerTrackingCode, CancellationToken ct = default);
}
// CarrierShipmentStatusResult: Success, Found, ProviderStatusCode, ProviderOccurredAtUtc, CodAmount, CodCurrency,
// FailureKind, FailureCode, FailureMessage, Reason (cuối, D-546 (1)) — dựng qua NotFound() / Status(..., reason = null) / Failure(...),
// sai ⇒ ArgumentException; Reason khác null chỉ khi Success ∧ Found; Reason CHỈ là cờ trong bộ nhớ (không lưu/log/ETO/DTO).

/// Ghi kết quả đối soát + đối chiếu tiền COD.
public interface IShipmentDiscrepancyWriter
{
    Task RecordAsync(ShipmentDiscrepancyInput input, CancellationToken cancellationToken = default);
}

/// ⭐ D6 + BR-009: ánh xạ mã trạng thái là DỮ LIỆU, có hiệu lực theo thời gian, có audit.
//    As-built (`CarrierStatusMapper.cs:20-70`): lớp, không interface; trả trạng thái + cờ của CÙNG một dòng hiệu lực (D-550).
public sealed record CarrierStatusResolution(ShipmentStatus InternalStatus, bool IsConfirmedByCarrier);
public class CarrierStatusMapper
{
    Task<CarrierStatusResolution?> ResolveAsync(   // null = không ánh xạ được ⇒ 0210 do bên gọi
        string providerCode, string providerStatusCode, DateTime atUtc, CancellationToken ct = default);
    // ShipmentEventProcessor (webhook) chỉ dùng .InternalStatus; ShipmentReconciler đọc cả cờ (§3.2 #6/#10/#16).
}

// ── Ghi trạng thái (SRS-delta S2): KHÔNG có `IShipmentRepository.TryApplyTransitionAsync`.
//    Dùng `IRepository<Shipment, Guid>` + method domain (`ApplyProviderEvent`/`OverrideStatus`) + `xmin` (RowVersion):
//    `xmin` lệch khi `CompleteAsync` ⇒ NÉM `0205` (E7/BR-003) — khuôn `ShipmentSubmitPipeline.cs:75-90`,
//    tương đương `UPDATE … WHERE Status = @expected` + `RowVersion`. Tra theo mã hãng = truy vấn trên index
//    `(TenantId, ProviderCode, ProviderTrackingCode)` (§5.2).
```

**`ShipmentEventDto`** (DTO mới của WP-21, trả về từ `GetEventsAsync` — `D-537` (1)): **bắt buộc** `Status` (`ShipmentEventStatus`), `MappedStatus`, `ProviderStatusCode`, `ProviderOccurredAtUtc`, `ReceivedAtUtc`, `FailureCode` (`be` được thêm `Id`, `ProcessedAtUtc`). **Cấm** `RawPayloadMasked`, `SourceIp` (BR-006 — dữ liệu điều tra chỉ đọc ở DB). Đỏ khi vi phạm: TC-48 (b).

**Method của `IShipmentAppService`**

| Method | Input (DTO) | Output (DTO) | Permission | Ghi chú |
|---|---|---|---|---|
| `GetAsync` | `Guid id` | `ShipmentDto` | `eCommerce.Shipping.Shipments.View` | đọc vận đơn + trạng thái |
| `GetListAsync` | `GetShipmentsInput` | `PagedResultDto<ShipmentDto>` | `.View` | lọc theo trạng thái/hãng/khoảng ngày/đơn |
| `GetEventsAsync` | `GetShipmentEventsInput` | `PagedResultDto<ShipmentEventDto>` | `.View` | **chỉ đọc** (append-only ⇒ **không** có API sửa); lọc theo `(ProviderCode, ProviderTrackingCode)` của vận đơn (S13, §5.2) |
| `TriggerReconcileAsync` | `Guid shipmentId` | `ReconcileResultDto` | `eCommerce.Shipping.Shipments.Reconcile` | dùng **cùng** code với job (`ShipmentReconciler`) ⇒ **không** có đường logic thứ hai; `RunId = "man:" + yyyyMMddHHmm` (S10); chống trùng = guard riêng (§7.3, `D-540`); **tiền điều kiện — đường 1b (S25, kiểm trước khoá `shipment-create` và guard):** vận đơn **chưa có mã hãng** (`Draft`/`Submitting`/`SubmitFailed`, hoặc `ProviderTrackingCode` rỗng) **hoặc** **đã hấp thụ** (`Delivered`/`Returned`/`Cancelled`) ⇒ `Outcome = NotEligible`, `RunId = null`, 0 khoá, 0 bản ghi guard, 0 gọi hãng, `ReconcileAttemptCount`/`LastReconciledAtUtc` không đổi, 0 dòng sự kiện/ETO (các "0" này **chỉ** đúng cho đường 1b); tập "đủ điều kiện" (`IsActive(Status)` ∧ có mã hãng) **trùng** tập lọc của job đối soát (một vị từ `ShipmentDeliveryStateMachine.IsReconcileEligible`, ✅ `ShipmentDeliveryStateMachine.cs:77-78`, `Shipment.CoTheDoiSoat()` `Shipment.cs:387` — 1b gọi lại, không viết lại biểu thức; `SHP-002-arch.md` §5.3 bước 1b); **`NotEligible` muộn** (✅ reconciler `W21-2d`, chung job + đường tay — webhook đưa vận đơn về hấp thụ giữa chừng): (i) sau khi qua 1b/được job chọn, trước khi reconciler đọc ảnh (`ShipmentReconciler.cs:116-123`) — chưa gọi hãng; (ii) **sau khi gọi hãng thành công** (tốn quota), đọc lại trong UoW (`:314-324`, `ApplyInUnitOfWorkAsync`) — 0 ghi (gọi hãng **thất bại** cùng tình huống ⇒ `CarrierFailed`, §12, `D-547`); cả hai `RunId = null`, đếm/`LastReconciledAtUtc` giữ; ở đường tay hai nhánh này chạy **trong** `xuLy` của guard ⇒ **có** bản ghi guard (lần đầu `IsReplay = false`); bấm lại cùng phút khi vận đơn **vẫn** hấp thụ ⇒ bước 1b chặn **trước** guard (`ShipmentManualReconcileService.cs:71-76`) ⇒ `NotEligible` **mới**, `IsReplay = false`, 0 khoá, 0 guard, 0 gọi hãng; `IsReplay = true` (`:142-156`) chỉ khi vận đơn bị đưa ngược ra khỏi hấp thụ rồi bấm lại cùng phút — production không có đường này (hấp thụ là cuối, §3.1), test dựng bằng SQL (✅ code `W21-2e` `d6b6d55a`; ✅ test N257 `S25_NotEligible_muon_duong_tay__…` Theory 2 hàng `truoc_doc_anh`/`sau_goi_hang`, `ShippingHubW212eHostTests.cs:882`, NC-80/NC-81); ở job ⇒ đếm vào `DaXuLy`, không xét `StuckInTransit` (`ShipmentReconcileJob.cs:283-288`); khoá `shipment-create` bận **hoặc** guard `DangXuLy` ⇒ `Outcome = Busy` (0 bản ghi guard, 0 gọi hãng); bấm lại cùng phút cùng vận đơn ⇒ DTO cũ, `IsReplay = true`; `xmin` lệch ⇒ **NÉM** `0205` (409) (`D-540` (B), S18) |
| `OverrideStatusAsync` | `OverrideShipmentStatusDto` | `ShipmentDto` | `eCommerce.Shipping.Shipments.Override` | **chỉ** trạng thái **không** ảnh hưởng tiền (A5); **bắt buộc** `Reason`; ghi audit; khoá `ShipmentOverride` rồi — nếu `Created` — `ShipmentCreate` (cùng `LockWaitSeconds`, bận ⇒ `eCommerce:Lock:0001`, `D-536` AQ1 (4)) |
| `GetDiscrepanciesAsync` | `GetDiscrepanciesInput` | `PagedResultDto<DiscrepancyDto>` | `eCommerce.Shipping.Discrepancies.View` | màn hình kế toán/CSKH |
| `ResolveDiscrepancyAsync` | `ResolveDiscrepancyDto` | `DiscrepancyDto` | `eCommerce.Shipping.Discrepancies.Resolve` | ghi `ResolutionNote` (che dữ liệu nhạy cảm rồi cắt về trần cột) + audit; khoá `shipping:discrepancy-resolve:*` (§8.2, bận ⇒ `eCommerce:Lock:0001`); **Resolve lặp = idempotent** (`D-548` (2)): lệch đã xử lý ⇒ trả `DiscrepancyDto` hiện có (ghi chú + `ResolvedAtUtc` của lần đầu), 0 ghi, 0 audit comment, log `Information`, **không** ném (`ShipmentDeliveryAdminService.cs:170-175`; domain `ShipmentDiscrepancy.Resolve` vẫn NÉM — lưới cuối) |
| `GetStatusMappingsAsync` | `GetStatusMappingsInput` | `PagedResultDto<CarrierStatusMappingDto>` | `eCommerce.Shipping.StatusMappings.View` | |
| `UpsertStatusMappingAsync` | `UpsertStatusMappingDto` | `CarrierStatusMappingDto` | `eCommerce.Shipping.StatusMappings.Manage` | ⚠️ bật `IsConfirmedByCarrier = true` (hoặc đóng khung đã xác nhận) cần **thêm** quyền `.Approve`; khoá nghiệp vụ `(tenant, provider, code, EffectiveFrom)`: cùng nội dung ⇒ trả dòng cũ, khác ⇒ `400` cấm sửa đè; khung đang bao `EffectiveFrom` mới bị **đóng** tại đó. **Hai chặn `400`** (`AbpValidationException`, không mã `02xx` mới — `D-548` (3), khuôn `XC-006` BR-009/BR-011; kiểm **trước** khi đóng khung, 0 ghi — `ShipmentDeliveryAdminService.cs:299-315`): (a) **chồng khung sau** — có dòng cùng mã `EffectiveFrom` ∈ (`input.EffectiveFrom`, `input.EffectiveTo ?? ∞`); (b) **đóng khung lùi về quá khứ** — có khung phải đóng mà `input.EffectiveFrom` < ngày UTC hôm nay (`IClock`); mã **mới** (chưa có khung nào) vẫn được `EffectiveFrom` quá khứ. Khung chồng còn sót (vd hai upsert đua khác `EffectiveFrom`) ⇒ mapper lấy dòng **`EffectiveFrom` muộn nhất** (`CarrierStatusMapper.cs:60`), kết quả xác định, không thêm khoá |
| `ApproveStatusMappingAsync` | `Guid id` | `CarrierStatusMappingDto` | `eCommerce.Shipping.StatusMappings.Approve` | có **audit** (ai · cũ · mới · khi nào) |

> 📌 **`ReconcileResultDto` + `ShipmentReconcileOutcome`** (✅ `W21-2d` `938239a0`: `ShipmentReconcileDtos.cs:7-26`, `ShipmentEnums.cs:56-84`; `D-540` (B), S18, S25; method `TriggerReconcileAsync` ✅ `W21-2e` `d6b6d55a` `ShipmentManualReconcileService.cs:59-104` (bước 1b `:70-77`); test N255 `TC53_fg_…` (`ShippingHubW212eTests.cs`) + NC-55, `TC53c_…` (`ShippingHubW212eHostTests.cs`) + NC-56 (`IsReplay`), NC-57 (`DangXuLy` ⇒ `Busy`)): DTO 7 trường
> `ShipmentId` · `Outcome` · `Status` (sau đối soát; `Busy`/`NotSupported`/`CarrierFailed`/`NotEligible` ⇒ trạng thái hiện có) · `PendingConfirmStatus?` · `RunId?` (`man:yyyyMMddHHmm`, `null` khi `Busy` hoặc `NotEligible`) ·
> `FailureCode?` (mã đã che, **chỉ** khi `CarrierFailed`) · `IsReplay` (bản phát lại của guard hoặc nhánh trùng `23505`). Enum (chỉ DTO/OpenAPI, không lưu DB, vẫn chỉ thêm ở cuối — `D-17`):
> `Applied = 0` · `Unchanged = 1` · `DiscrepancyFound = 2` · `CarrierFailed = 3` (gồm hãng "không tìm thấy" — `0204`) · `NotSupported = 4` · `Busy = 5` · `NotEligible = 6` (S25 — chưa có mã hãng hoặc đã hấp thụ, kể cả hấp thụ giữa chừng **khi gọi hãng thành công** — bảng trên; gọi hãng **thất bại** trên vận đơn hấp thụ giữa chừng ⇒ `CarrierFailed`, không đếm — §12, `D-547`; thứ tự ưu tiên "`NotEligible` → … → `CarrierFailed`" chỉ áp cho bước 1b; thêm ở **cuối**; **không** phải `Unchanged` — `D-542` (4)(b)). Nguyên văn: `SHP-002-arch.md` §3.1.

> 📌 DTO chung `ShipmentDto` có thêm trường `canCancel` (`D-520`; định nghĩa và hàm map ở `SHP-001` §6.1); `SHP-002` **không** ghi trường này.

> 📌 **8 DTO quản trị `W21-2e`** (`D-548` (1); ✅ `d6b6d55a` `ShipmentDeliveryDtos.cs:16-172`; test N255 `W212e_D548_1_DisableAuditing_dung_HAI_thuoc_tinh__…` (`ShippingHubW212eTests.cs`) + NC-64/NC-65). Trường **CẤM** ở mọi DTO đọc: `RawPayloadMasked`/`RawPayload*`, `SourceIp`, snapshot giao/`Recipient*` (BR-006, TC-48 (b)). Thứ tự danh sách **cố định**, không có `Sorting`. Tiền là `decimal` + loại tiền **riêng** cho từng số (`D-544` Q5). `[DisableAuditing]` (khuôn `D-475` (1)/`D-467`) chỉ trên **hai** thuộc tính — bản thô không vào `AbpAuditLogActions.Parameters`, bản đã che ở `Comments`/cột; `UpsertStatusMappingDto.Note` **không** gắn (ghi chú cấu hình, lưu nguyên văn).
>
> | DTO (dòng) | Trường | Trần / ràng buộc |
> |---|---|---|
> | `GetShipmentEventsInput : PagedResultRequestDto` (`:16`) | `ShipmentId` | bắt buộc; thứ tự `ProviderOccurredAtUtc ?? ReceivedAtUtc` ↑, `ReceivedAtUtc`, `Id`; vận đơn chưa có mã hãng ⇒ rỗng |
> | `OverrideShipmentStatusDto` (`:46`) | `ShipmentId` · `TargetStatus` · `Reason` | `Reason` bắt buộc, ≤ **500**, **`[DisableAuditing]`**; đích `Delivered`/`Returned`/`Cancelled` ⇒ `0206` |
> | `GetDiscrepanciesInput : PagedResultRequestDto` (`:62`) | `ShipmentId?` · `Kind?` · `Resolved?` | `Resolved`: `false` chưa xử lý, `true` đã xử lý, `null` tất cả; thứ tự `DetectedAtUtc` ↓, `Id` ↓ |
> | `DiscrepancyDto : EntityDto<Guid>` (`:72`) | `ShipmentId` · `RunId` · `Kind` · `ExpectedStatus` · `ActualStatus?` · `ExpectedAmount?` · `ActualAmount?` · `Currency?` · `ActualCurrency?` · `DetectedAtUtc` · `LastSeenAtUtc` · `ResolvedAtUtc?` · `ResolutionNote?` | `Currency` = loại tiền của `ExpectedAmount`, `ActualCurrency` = của `ActualAmount` |
> | `ResolveDiscrepancyDto` (`:98`) | `Id` · `ResolutionNote` | `ResolutionNote` bắt buộc, ≤ **2048**, **`[DisableAuditing]`** |
> | `GetStatusMappingsInput : PagedResultRequestDto` (`:111`) | `ProviderCode?` (≤ 32) · `ProviderStatusCode?` (≤ 64) · `IsConfirmedByCarrier?` | phạm vi tenant hiện tại (host ⇒ dòng dùng chung); thứ tự hãng, mã thô, `EffectiveFrom` ↓, `Id` |
> | `CarrierStatusMappingDto : EntityDto<Guid>` (`:123`) | `IsShared` · `ProviderCode` · `ProviderStatusCode` · `InternalStatus` · `IsConfirmedByCarrier` · `Note?` · `EffectiveFrom` · `EffectiveTo?` · `ApprovedBy?` · `ApprovedAtUtc?` | `IsShared` = `TenantId NULL`; khung `[EffectiveFrom, EffectiveTo)` ngày UTC |
> | `UpsertStatusMappingDto` (`:150`) | `ProviderCode` (≤ 32) · `ProviderStatusCode` (≤ 64) · `InternalStatus` · `EffectiveFrom` · `EffectiveTo?` · `Note?` (≤ **512**) · `IsConfirmedByCarrier` | `InternalStatus` ∉ {`Draft`, `Submitting`, `SubmitFailed`}; `EffectiveTo` > `EffectiveFrom`; hai chặn `400` ở bảng trên |

### 6.2 REST endpoint

| Method | Route | Auth | Permission | Mô tả |
|---|---|---|---|---|
| `POST` | `/api/shipping/webhooks/{providerCode}/{tenantCode}` | **`[AllowAnonymous]` CÓ CHỦ Ý** | — | ⚠️ **NGOẠI LỆ allowlist** (`XC-004` Q1 nhóm ⑥ "webhook nhận vào — hãng vận chuyển"). Lý do: hãng **không** có token của ta; xác thực bằng IP allowlist + `HashToken` (D2). **Bắt buộc** khai tên controller + lý do vào `Allowlist` của `test/eCommerce.Tests/Authorization/AllowlistCongKhaiTests.cs:42` (mẫu: dòng `VnPayIpnController` `:108-123`). Mở production chỉ sau rate limit + người duyệt endpoint (`D-114` P10, §15 Q10) |
| `GET` | `/api/v1/shipping/shipments` | Bearer (OpenIddict) | `.View` | danh sách vận đơn (**dùng chung** với `SHP-001` §6.2) |
| `GET` | `/api/v1/shipping/shipments/{id}` | Bearer | `.View` | chi tiết (**dùng chung** với `SHP-001` §6.2) |
| `GET` | `/api/v1/shipping/shipments/{id}/events` | Bearer | `.View` | lịch sử sự kiện (append-only) |
| `POST` | `/api/v1/shipping/shipments/{id}/reconcile` | Bearer | `.Reconcile` | đối soát ngay (dùng chung code với job) |
| `POST` | `/api/v1/shipping/shipments/{id}/override-status` | Bearer | `.Override` | sửa tay **giới hạn** (A5) |
| `GET` | `/api/v1/shipping/discrepancies` | Bearer | `.Discrepancies.View` | danh sách lệch |
| `POST` | `/api/v1/shipping/discrepancies/{id}/resolve` | Bearer | `.Discrepancies.Resolve` | đánh dấu đã xử lý |
| `GET` `PUT` `POST` | `/api/v1/shipping/status-mappings…` | Bearer | `.StatusMappings.View/Manage/Approve` | quản trị ánh xạ (D6) |

> 📌 **Tiền tố `/api/v1/shipping` (`D-525`, theo `D-13`/`D-14`):** route Web Admin thêm vào **cùng** controller tường minh `ShipmentController` (`src/eCommerce.HttpApi`) với `SHP-001`; không có bề mặt `/api/app/shipment*` song song. Bản trước ghi `/api/app/shipments…` lệch với `SHP-001` §6.2 (danh sách/chi tiết dùng chung) — đã thống nhất. Chỉ đổi tiền tố, permission/DTO giữ nguyên. Route webhook nhận từ hãng (dòng đầu bảng) **không** đổi theo `D-525` — do `arch` WP `SHP-002` quyết.

**Request mẫu — webhook (GHN, hãng **có** chữ ký)**

```http
POST /api/shipping/webhooks/ghn/TENANT-A?hash=<hash-token> HTTP/1.1
Content-Type: application/json
X-Correlation-Id: (tùy chọn — nếu hãng có gửi)

{ "OrderCode": "GHN123456", "Status": "delivered", "Time": "2026-10-13T09:12:00Z", "CodAmount": 250000 }
```

**Request mẫu — webhook (GHTK, hãng **KHÔNG** có HMAC)**

```http
POST /api/shipping/webhooks/ghtk/TENANT-A?hash=<hash-token> HTTP/1.1
Content-Type: application/json

{ "label_id": "S1.ABC.123", "status_id": 5, "status_text": "Đã giao hàng", "action_time": 1786000000 }
```

> ⚠️ **Hai ví dụ payload trên là MINH HOẠ CẤU TRÚC, KHÔNG phải đặc tả đã kiểm chứng.** Trường thật
> (`OrderCode`/`Status`/`label_id`/`status_id`…) **chưa đọc được tài liệu chính thức** của hãng
> ⇒ xem **§15 Q1**. Không được code theo ví dụ này mà **không** đối chiếu tài liệu hãng.

**Response mẫu — webhook (mọi nhánh D4)**

```json
{ "accepted": true, "eventStatus": "Applied", "correlationId": "aa003348cac54ee99f7d7c7114dca531" }
```

**Mã lỗi nghiệp vụ** (`ShippingHubErrorCodes` — **module tự sở hữu**, kế thừa cách làm của `TaxErrorCodes` ở `modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs:10`)

| Mã | HTTP | Khi nào | Thông điệp |
|---|---|---|---|
| `eCommerce:Shipping:0201` | `403` | IP nguồn **ngoài** allowlist | `Nguồn gửi không được phép.` |
| `eCommerce:Shipping:0202` | `403` | `HashToken` sai/thiếu | `Mã xác thực không hợp lệ.` |
| `eCommerce:Shipping:0203` | `400` | Payload sai định dạng / thiếu trường bắt buộc | `Dữ liệu webhook không hợp lệ.` |
| `eCommerce:Shipping:0204` | *(vẫn trả `200` — D4)* | Không tìm thấy vận đơn sau N phút; **đối soát**: hãng trả không tìm thấy vận đơn ⇒ `ReconcileResultDto.FailureCode`, `Outcome = CarrierFailed`, tính vào `ReconcileAttemptCount` (trừ vận đơn bị webhook đưa về hấp thụ trong lúc gọi hãng — §12, `D-547`) (`SHP-002-arch.md` §5.3, S20) | `Không tìm thấy vận đơn {trackingCode} của hãng {provider}.` |
| `eCommerce:Shipping:0205` | `409` — đường Web Admin (`OverrideStatusAsync` cạnh sai / `xmin` lệch, `TriggerReconcileAsync` `xmin` lệch; map ở Host — `D-539`) · *(luồng webhook/đối soát: vẫn trả `200` — D4, không ném qua HTTP)* | Chuyển trạng thái không hợp lệ (`T` không đến được từ `S` — §3.2) · `UPDATE` 0 dòng (nội bộ, dòng sự kiện giữ `Received` — E7) · chuyển từ trạng thái hấp thụ | `Không thể chuyển vận đơn từ {from} sang {to}.` |
| `eCommerce:Shipping:0206` | `400` | Sửa tay sang trạng thái **ảnh hưởng tiền/kho** (`Delivered`/`Returned`) **hoặc** `Cancelled` (huỷ chỉ qua `CancelShipmentAsync` — `D-541` #3, S16); kiểm **đầu tiên**, trước `0208`/`0205` | `Không thể sửa thủ công sang trạng thái này; phải qua đối soát với hãng.` |
| `eCommerce:Shipping:0207` | `403` (hãng chưa cấu hình allowlist/token/ánh xạ — **fail-closed**) · `404` (`{tenantCode}` không tồn tại/bị tắt) | Hãng chưa được cấu hình **hoặc** tenant trong URL không hợp lệ (nhãn metric `not_configured` / `unknown_tenant`, §12) — gồm ca **mơ hồ**: `tenantCode = host` mà có tenant tên `host` ⇒ `404` `unknown_tenant` + log `Error` (D8, `D-536` AQ3). `host` khi không có tenant trùng tên ⇒ `TenantId = NULL`, **không** lỗi | `Hãng vận chuyển {provider} chưa được cấu hình.` |
| `eCommerce:Shipping:0208` | `409` | **Chỉ** cho `OverrideStatusAsync`: vận đơn đã ở **trạng thái hấp thụ**, không sửa tay được. Webhook/đối soát gặp tình huống này dùng `0205` (một mã cho một tình huống — bài học `XC-003` F2) | `Vận đơn đã ở trạng thái kết thúc.` |
| `eCommerce:Shipping:0209` | `413` | Body vượt ngưỡng kích thước | `Dữ liệu webhook vượt kích thước cho phép.` |
| `eCommerce:Shipping:0210` | *(không lộ ra ngoài)* | Không ánh xạ được `ProviderStatusCode` ⇒ `Discrepancy` + cảnh báo | `(dùng cho log/metric)` |
| *(không khai mã Shipping)* | *(— nội bộ, đã ACK `200` ở bước 5; không thể trả `409` cho hãng — E8, D4)* | Khoá chống trùng đã tồn tại với `PayloadHash` **khác** (B1 bắt `23505`) | Dùng `eCommerce:Messaging:0001` (`PayloadConflict`, `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/MessagingErrorCodes.cs:14`) — **một** định nghĩa cho một tình huống (bài học `XC-003` F2). Dải `02xx` của module: `0201`–`0210` (`SHP-001-Q7`, hồ sơ uỷ quyền R0) |

### 6.3 Cấu hình (đề xuất) — **không hard-code endpoint hãng** (BR-009)

**(a) Options `ShippingHubOptions` — section `"ShippingHub"`, CHỈ cấu hình hãng** (as-built `modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubOptions.cs:10-56`; SRS-delta S5):

```jsonc
{
  "ShippingHub": {
    // D-534: MỘT cờ cấp process cho MỌI worker của module (gồm job đối soát + job nhặt lại của SHP-002). Mặc định C# false; chỉ appsettings.Development.json đặt true
    "Workers": { "Enabled": false },
    "Providers": {
      "ghn": {
        // đã có (SHP-001): Enabled, BaseUrl, ApiToken, FeePath, CreatePath, CancelPath, EnableLiveCalls, AllowSimulation…
        "StatusPath": "",                         // ⬜ W21-2: path tra trạng thái sau BaseUrl (đối soát) — rỗng ⇒ chưa cấu hình; endpoint CHƯA xác minh (§15 Q1)
        "Webhook": {
          "HashToken": "",                        // 🔒 đọc từ secret ngoài; CẤM commit (XC-004 BR-012); rỗng ⇒ 0207
          "HasSignature": true                    // GHN: có chữ ký (chưa xác minh cách ký — §15 Q1)
        }
      },
      "ghtk": {
        "StatusPath": "",
        "Webhook": {
          "HashToken": "",
          "HasSignature": false                   // 🚨 GHTK: KHÔNG có HMAC (cảnh báo đầu tài liệu)
        }
      }
    }
  }
}
```

**(b) Ngưỡng vận hành — ABP Setting `ShippingHub.*`** (✅ `W21-2a`: hằng `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubSettingNames.cs:21-28`, mặc định `:55-62`, định nghĩa ở `ShippingHubSettingDefinitionProvider`). Trần job nhặt lại = **200** dòng `Received`/tenant/nhịp — **hằng** `ShipmentEventRetryJob.MaxMoiNhip` (`ShipmentEventRetryJob.cs:33`), **không** phải Setting:

| Setting | Mặc định | Ý nghĩa |
|---|---|---|
| `ShippingHub.ReconcilePeriodSeconds` | `900` | nhịp job đối soát (15 phút) |
| `ShippingHub.ReconcileBatchSize` | `200` | trần vận đơn mỗi nhịp (tránh đốt quota hãng) |
| `ShippingHub.MaxReconcileAttempts` | `10` | trần gọi hãng **thất bại liên tiếp** (`ReconcileAttemptCount`, reset khi thành công) |
| `ShippingHub.StuckInTransitHours` | `72` | quá hạn chưa đổi trạng thái ⇒ `Discrepancy` |
| `ShippingHub.UnprocessedEventRetryMinutes` | `10` | job nhặt lại `Received` |
| `ShippingHub.MaxEventProcessAttempts` | `5` | 🔶 trần `AttemptCount` (E7); `AttemptCount` sau khi tăng `≥` trần ⇒ `Rejected` (`0205`) + `Error` (as-built `ShipmentEventProcessor.cs:462`; giá trị `< 1`/không đọc được ⇒ mặc định) |
| `ShippingHub.UnmatchedEventWarnMinutes` | `60` | quá tuổi chưa khớp ⇒ `Unmatched` + cảnh báo |
| `ShippingHub.MaxWebhookBodyBytes` | `65536` | 64 KB — vượt ⇒ `413` / `0209` |
| `ShippingHub.WebhookIpAllowlist.{providerCode}` | rỗng | CIDR phân cách dấu phẩy; **rỗng ⇒ từ chối mọi webhook** (`0207`, fail-closed — `D-114` R2 `SHP-002-Q2`); dải thật lấy từ tài liệu hãng (§15 Q2). **Một định nghĩa cho mỗi `ProviderCode` đã biết** (`ghn`, `ghtk`) trong `ShippingHubSettingDefinitionProvider` (⬜ `W21-2`); hãng **không** có định nghĩa ⇒ `0207` fail-closed. Hành vi ABP khi đọc setting chưa định nghĩa: 🔶 **chưa đo trong repo** ⇒ `be` `W21-2` đo bằng test (không được để thành `500` khiến hãng retry) |
| `ShippingHub.CallTimeoutSeconds` · `ShippingHub.MaxRetries` · `ShippingHub.LockWaitSeconds` | `10` · `3` · `10` | **đã có** (`ShippingHubSettingNames.cs:15-17`) — dùng lại cho lời gọi tra trạng thái và khoá sửa tay; **không** thêm `TimeoutSeconds`/`MaxRetries` theo hãng |

> ⚠️ **Giới hạn đã biết — chặn đầu hàng ở job nhặt lại (nợ `D-552` B1, chủ `be`):** as-built chọn ≤ 200 dòng `Received` cũ nhất mỗi tenant mỗi nhịp, **một** trang (`ShipmentEventRetryJob.cs:139-178`); > 200 dòng `DeferredNoShipment` cũ (chưa quá `UnmatchedEventWarnMinutes`) chiếm hết trang ⇒ dòng mới khớp được phải chờ. WP-21 đăng ký **0** verifier, **0** controller ⇒ chưa có dòng `Received` từ webhook thật. **Hạn:** WP đăng ký verifier thật đầu tiên **hoặc** mở controller webhook (cái nào trước) — **chặn G5** WP đó + **chặn release** `SHP-002`. Hướng sửa: duyệt **keyset** `(ReceivedAtUtc, Id)` theo trang `MaxMoiNhip = 200` trong cùng `cutoff`, trần hằng `MaxTrangMoiNhip` (đề xuất 10) + log `Warning` khi chạm trần; **không** tăng `AttemptCount` cho lỗi lạ (`D-549` (1a)); xét cùng kích B2 sau ACK. Test của chủ nợ: §14.1 "Còn mở" (3).
>
> 📌 Ngưỡng **chưa đo** ⇒ 🔶 đo lại sau pilot, `reviewBefore = release` (`D-114` P8 — gồm `SHP-002-Q7`). Bản trước khai ngưỡng + `IpAllowlist`/`HashToken`/`StatusApiBaseUrl`/`TimeoutSeconds` phẳng dưới `Providers:{code}` — đã tách theo as-built: options chỉ cấu hình hãng, ngưỡng ở Setting (S5).

> 🔌 **Cờ worker `ShippingHub:Workers:Enabled` (`D-534`, ✅ `W21-2d` `938239a0`):** options `ShippingHubWorkersOptions { bool Enabled }` (section `"ShippingHub:Workers"`, mặc định C# `false` — `ShippingHubWorkersOptions.cs:8-13`) — **cùng một cờ** với worker thử lại của `SHP-001` (`shp-001` §6.4). Bind bằng `GetConfigurationOrNull()` — không có `IConfiguration` ⇒ không bind, giữ `false` (fail-closed) (`ShippingHubApplicationModule.cs:56-60`). Cờ `true` ⇒ đăng ký `ShipmentSubmitRetryWorker`, `ShipmentReconcileWorker`, `ShipmentEventRetryWorker` theo thứ tự; `false` ⇒ 0 worker + một log `Warning` (`ShippingHubApplicationModule.cs:69-83`). Cờ là **cấp process** (đổi cần khởi động lại Host), **không** thay ABP Setting hay cờ hãng (`Providers:{code}:Enabled`, `ShpCarriers.IsEnabled`). Mặc định theo môi trường: `appsettings.json` **không** khai (⇒ `false`), `src/eCommerce.HttpApi.Host/appsettings.Development.json` đặt `true`; theo `D-534` (4): **Production/Staging = `false`** tới khi người quyết bật `EnableLiveCalls` (R1/R2) **và** có `D-xx` riêng cho R6; bật = `ShippingHub__Workers__Enabled=true` + khởi động lại Host. Vì **một** cờ bật luôn job thử lại `SHP-001` (`ShipmentSubmitRetryWorker`, phơi nhiễm R6 — `shp-001` §6.4), **go-live `SHP-002`** (đối soát cần gọi hãng thật) **gắn với quyết định R6 đó**; `D-534` (6) **không** giải R6.
> **Hệ quả khi TẮT** (mặc định ngoài Development): (1) Host ghi **một** log `Warning` lúc khởi động (không im lặng); (2) webhook **vẫn** được nhận và ghi `ShipmentEvents.Status = Received` (B1 không cần worker) nhưng **không ai nhặt lại** — B2 lỗi/E7/A4 kẹt ở `Received`, `Unmatched` không được đánh dấu, `UnmatchedEventWarnMinutes` không cảnh báo; (3) **không** đối soát chủ động ⇒ `Delivered`/`Returned` từ webhook **dừng** ở chờ xác nhận (`Shipment.PendingConfirmStatus`, dòng sự kiện `PendingConfirmation`) (BR-004 vẫn giữ, không có trạng thái tiền lọt qua), NFR-005 (lệch trong ≤ 1 nhịp) **không** đạt. Vận hành phải bật cờ trước khi coi `SHP-002` là đang chạy (giả định §15.3 #9, DoD §14.3). Kiểm: TC-43 — ✅ `W21-2d` (`ShippingHubW212dDomainTests.cs`: `D534_ShippingHubWorkersOptions__…`, `TC43_D534_…` ×3; khuôn `LoyaltyWorkersTests.BR023_Workers_*`; NC-53 đảo cờ ⇒ đỏ).

### 6.4 Cấu hình bắt buộc khác

| Hạng mục | Nội dung | Nguồn |
|---|---|---|
| Khoá phân tán | `AbpDistributedLockOptions.KeyPrefix = "ecommerce:"` — **đã cấu hình** (tên khoá do module sinh **không** chứa tiền tố — §8.2) | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:225-238` |
| Provider lock | `RedisDistributedSynchronizationProvider` + `AbortOnConnectFail = false` — **đã cấu hình** | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:247-254` |
| Outbox/Inbox | `Outboxes`/`Inboxes` `UseDbContext<eCommerceDbContext>()` — ✅ **đã bật** | `src/eCommerce.EntityFrameworkCore/eCommerceEntityFrameworkCoreModule.cs:86-87`; `eCommerceDbContext.cs:35` (`IHasEventOutbox, IHasEventInbox`) |
| CorrelationId | `app.UseCorrelationId()` — **đã cấu hình** | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:466` |
| Health check | `/health-status` — **đã cấu hình** | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:508` |

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện phát ra (ETO)

> ETO khai ở `eCommerce.ShippingHub.Application.Contracts` (namespace `eCommerce.ShippingHub.Events`, cạnh `ShipmentCreatedEto` — ⬜ kế hoạch `W21-2`); consumer liên module **chỉ** tham chiếu assembly đó (`XC-002`), qua outbox.
>
> 🏷️ **Phân loại (`D-536` AQ2, `docs/coding-conventions.md` §6.2):** cả 4 ETO dưới đây là **thông báo** — gắn `eCommerce.Kernel.Events.INotificationEvent` (khuôn `ShipmentCreatedEto`, `ShipmentCancelledEto` cùng module), **không** gọi `IEventCoverageProbe`: mọi trường có **cột nguồn** ghi cùng transaction (`ShpShipments` / `ShpShipmentEvents` / `ShpDiscrepancies`), mất ETO không mất dữ liệu DB không có. **Ngoại lệ có tên duy nhất: `FromStatus`** (3 ETO trạng thái) — phái sinh = `Status` ngay **trước** khi áp, **không** có cột (suy được từ lịch sử `ShpShipmentEvents`), chỉ để log/hiển thị. 🚫 **Consumer CẤM dùng `FromStatus` làm đầu vào quyết định chuyển trạng thái** — Sales tự tính đường đi từ trạng thái đơn của **chính mình** (nợ `D-119` (6) bên dưới). Thêm thuộc tính không có cột khác ⇒ test reflection đỏ, phải xin DEC phân loại lại (TC-48).

| ETO | Phát khi | Trường dữ liệu | Ai tiêu thụ | Idempotent? |
|---|---|---|---|---|
| `ShipmentStatusChangedEto` | Mỗi lần `Shipment.Status` **đổi thực sự** (§3.2) | `TenantId`, `ShipmentId`, `OrderId`, `ChannelCode`, `ProviderCode`, `TrackingCode`, `FromStatus`, `ToStatus`, `StatusSource` (miền `Webhook 0` · `Reconciliation 1` · `Manual 2` · `Pull 3` · `Command 4` — giá trị của enum dùng chung; huỷ do `SHP-001` phát `ShipmentCancelledEto` (`shp-001-adapter-ghn-tinh-phi-van-don.md` §7.1), **không** phát ETO này; consumer **không** được coi `Command` là xác nhận của hãng — S9), `ConfirmedAtUtc`, `OccurredAtUtc`, `CorrelationId` (**không** có `AggregateVersion` ở v1 — `D-114` R0 `SHP-002-Q8`) | ⬜ **Sales** (kế hoạch `SAL-003`, **chưa có consumer**: chuyển trục thực hiện — bảng dưới, **trừ** `ToStatus ∈ {Delivered, Returned}`) · **REC-003** (kích hoạt đối soát COD) · **Notifications** (`NOT-001` gửi khách) · **REP-001** (read-model) | ✅ consumer dùng `IIdempotencyGuard` (`XC-002` BR-004); thứ tự sai ⇒ máy trạng thái của consumer **chỉ cho tiến** (Sales ném `eCommerce:Order:0001` khi cạnh không có — `OrderStateMachine.cs:75`). `FromStatus` là trạng thái **thật** trước đó (phái sinh, không cột — chỉ log/hiển thị, consumer **cấm** dùng để quyết) và có thể **cách nhiều bước** so với `ToStatus` (§3.2 #16, `D-119`) |
| `ShipmentDeliveredEto` | Khi `ToStatus = Delivered` **và** `Source = Reconciliation` (**BR-004**) | các trường của `ShipmentStatusChangedEto` + `CodAmount`, `CodCurrency`, `DeliveredAtUtc` (= `ConfirmedAtUtc` — S6) | ✅ **ShippingHub** — sổ COD (`ShipmentCodRecordHandlers.cs:69`, `SHP-003`), consumer duy nhất có trong code hôm nay · ⬜ **Sales** (`FulfillmentStatus.Delivered`; kế hoạch `SAL-003`, **chưa có consumer** — khi có, đây là **event DUY NHẤT** làm Sales sang `Delivered`; hôm nay đơn chỉ sang `Delivered` bằng thao tác tay, `OrderStatusAppService.cs:59-88`) · **EINV-001** — gián tiếp qua trạng thái đơn Sales (`einv-001` §7.2 **không** nhận ETO này) · **ACC-001** — đánh dấu kỳ; số liệu từ read-model `REP-001` (`acc-001` §7.2) · **REC-003** — gợi ý; sự thật đọc qua hợp đồng đọc ShippingHub (`D-123` (3)) | ✅ **kèm cờ `ConfirmedAtUtc`** — consumer **phải** kiểm |
| `ShipmentReturnedEto` | Khi `ToStatus = Returned` **và** `Source = Reconciliation` | các trường của `ShipmentStatusChangedEto` + `ReturnedAtUtc` (= `ConfirmedAtUtc`); **không** có COD (SRS-delta S6) | **Sales** (`ReturnConfirmed`, RMA qua `SAL-006` — **event DUY NHẤT** làm Sales sang `ReturnConfirmed`) · **ACC-001** — đánh dấu kỳ; số liệu từ read-model `REP-001` (`acc-001` §7.2) — ⚠️ **không** có `Inventory` (`D-08`/`D-39`: kho nhập hàng hoàn khi kho đếm nhận, Sales ghi) | ✅ |
| `ShipmentDiscrepancyFoundEto` | Khi ghi `Discrepancy` **mới** (cập nhật `LastSeenAtUtc` **không** phát lại — BR-013) | `TenantId`, `ShipmentId`, `Kind`, `ExpectedStatus`, `ActualStatus` (nullable — `D-544` Q4), `ExpectedAmount`, `ActualAmount`, `Currency` (loại tiền của `ExpectedAmount`), `DetectedAtUtc`, `string? ActualCurrency` = loại tiền của `ActualAmount` — ✅ lát `W21-2d0` (`D-545` Q13, `D-544` Q5 (4)): thuộc tính **cuối** lớp (additive), XML doc "consumer **không** gán `Currency` cho `ActualAmount`" (`ShipmentDeliveryEtos.cs:97-121`); `ShipmentEtoFactory.DiscrepancyFound` chép `d.ActualCurrency` (`ShipmentEtoFactory.cs:193-209`) | **REC-003** · **Notifications** (email kỹ thuật — `XC-005` Q3) | ✅ unique `(TenantId, ShipmentId, Kind, RunId)` + partial unique lệch chưa xử lý (§5.2) |

> 📌 **Một event duy nhất cho `Delivered`/`Returned`:** `ShipmentStatusChangedEto` với `ToStatus ∈ {Delivered, Returned}` **vẫn được phát** (cho REC-003/Notifications/REP-001) nhưng consumer của Sales **phải bỏ qua** hai giá trị này — log `Information`, **không ném** — vì Sales chuyển bằng `ShipmentDeliveredEto`/`ShipmentReturnedEto` (có `ConfirmedAtUtc`). Hôm nay Sales mới có consumer của `ShipmentReturnedEto` (`OrderShipmentReturnedHandler.cs:28`); hai consumer còn lại là ⬜ kế hoạch `SAL-003`. Nếu cả hai đều làm Sales chuyển, event đến sau sẽ là `Delivered → Delivered` — **không** có trong `Canh` (`OrderStateMachine.cs:116-124`) ⇒ `eCommerce:Order:0001` ⇒ DLQ với mọi đơn giao thành công (TC-37).
>
> 📌 **Nợ cho `SAL-003` (`D-119` (6)):** Sales **không** có cạnh `AwaitingPickup → Delivered`/`→ Returning` (`OrderStateMachine.cs:118-124`) mà `FromStatus` của #16 có thể cách nhiều bước. Consumer phía Sales của `ShipmentDeliveredEto`, `ShipmentReturnedEto` **và** `ShipmentStatusChangedEto` (khi `ToStatus` = `DeliveryFailed`/`Returning`) phải đi qua các cạnh Sales **có sẵn** trong **một** UoW (vd `AwaitingPickup → OutForDelivery → Delivered`), **không** thêm cạnh nhảy vào `OrderStateMachine`, **không** nuốt lỗi `eCommerce:Order:0001`; đường đi tính từ trạng thái đơn của Sales, **không** từ `FromStatus`. `ShipmentReturnedEto`: ✅ đã có từ `SAL-006` `W30-2h` (`OrderShipmentReturnedHandler`). `ShipmentDeliveredEto`, `ShipmentStatusChangedEto`: ⬜ kế hoạch — chủ: BA `SAL-003` (WP có `SAL-003`); WP-21 có **0** consumer. Đường bắt kịp của Sales: ghi chú dưới.
>
> 📌 **Đường bắt kịp — mọi consumer ra quyết định tiền/chứng từ/trạng thái (`D-538`):** 4 ETO trên là **gợi ý**, không phải sự thật. Consumer nào **ghi tiền, lập/mở chứng từ, hoặc đổi trạng thái nghiệp vụ** từ chúng phải (i) lấy sự thật từ **nguồn đọc lại được** (trạng thái + `ConfirmedAtUtc` của vận đơn qua hợp đồng đọc `ShippingHub.Application.Contracts`, hoặc trạng thái đơn Sales vốn có đường bắt kịp), và (ii) có **đường bắt kịp** (job/đối chiếu/đọc lại) đưa kết quả về đúng khi ETO **mất**, đến **trước** khi consumer tồn tại, hoặc nằm ở **DLQ**. Consumer chỉ hiển thị/thông báo (`NOT-001`, email kỹ thuật) **không** cần. ⬜ kế hoạch — WP-21 có **0** consumer (0 đổi code/TC).
>
> | Consumer | Cơ chế bắt kịp | Chủ |
> |---|---|---|
> | `SAL-003` | đọc lại trạng thái vận đơn qua cổng đọc ShippingHub (`D-515` (2)(iii), `D-536` AQ2 (3)) | `ba` `SAL-003` (WP có `SAL-003`) |
> | `ACC-001` | **không** tự ghi số từ ETO (`acc-001` §7.2, BR-01); số liệu = read-model `REP-001` ⇒ bắt kịp bằng đối chiếu/rebuild của `REP-001` | `ba` `ACC-001` (WP có `ACC-001`, trước code) |
> | `REP-001` | đối chiếu/rebuild read-model (as-built WP-26) phải đọc được `Delivered` + `ConfirmedAtUtc` từ nguồn đọc lại, không chỉ từ ETO; nguồn đọc lại = `IDeliveredShipmentReader` (§7.4) | `ba` `REP-001` (cùng mốc `ACC-001`) |
> | `EINV-001` | **không** nhận ETO vận đơn (`einv-001` §7.2); điều kiện "giao đã đối soát" (nếu có) đi gián tiếp qua trạng thái đơn Sales hoặc đọc lại vận đơn trong job 20:00 — thiết kế, **không** kết luận thời điểm lập HĐĐT đúng luật | `ba` `EINV-001` (WP có `EINV-001`) |
> | `REC-003` | consumer **kéo**: đọc sổ COD + `Shipment.ConfirmedAtUtc` qua hợp đồng đọc ShippingHub (`rec-003` §1 bước 8, `D-123` (3), `D-125`) + A4 đối soát lại; ETO chỉ kích hoạt | `ba` `REC-003` (xác nhận không có trạng thái nào chỉ ghi từ ETO vận đơn) |
>
> 🚧 **Cổng chặn:** thiết kế/arch của consumer nào ở bảng trên ghi tiền/chứng từ/trạng thái **chỉ** từ ETO vận đơn, thiếu đường bắt kịp ⇒ `docrev` chấm **P1** (D3) và phải hỏi lại DEC **trước** khi code consumer đó (`D-538` (4)). Nợ có chủ: §15.1 Q11.

**Ánh xạ đề xuất `ToStatus` → trục thực hiện của đơn** (⬜ kế hoạch — consumer thuộc `SAL-003`; cạnh Sales hiện có ở `modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs`):

| `ToStatus` (vận đơn) | `FulfillmentStatus` (đơn) | Cạnh Sales đã có |
|---|---|---|
| `PickedUp` · `InTransit` · `OutForDelivery` · `Redelivery` | `OutForDelivery` (đã ở đó ⇒ consumer bỏ qua **có log**, không ném) | `:119` `AwaitingPickup→OutForDelivery`, `:122` `DeliveryFailed→OutForDelivery` |
| `DeliveryFailed` | `DeliveryFailed` | `:121` |
| `Delivered` | `Delivered` — chỉ qua `ShipmentDeliveredEto`; consumer của `ShipmentStatusChangedEto` **bỏ qua có log** | `:120` |
| `Returning` | `Returning` | `:123`, `:158` |
| `Returned` | `ReturnConfirmed` — chỉ qua `ShipmentReturnedEto`; consumer của `ShipmentStatusChangedEto` **bỏ qua có log** (kho đếm nhận ⇒ `Returned` + `NhapHangHoan` do Sales làm — `:160`, `:107`) | `:159` |
| `Cancelled` (trước lấy hàng) | **không** đổi trục đơn: đơn ở `AwaitingPickup`, tạo `Shipment` `Generation + 1` (`D-109` (4)) | — |

> 📌 **Cơ chế:** outbox của ABP + relay (`XC-002` §6.3). ✅ Outbox/inbox **đã bật** (`eCommerceEntityFrameworkCoreModule.cs:86-87`); phát bằng `PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true)` trong UoW B2/B3/sửa tay — khuôn as-built cùng module `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitPipeline.cs:185` (SRS-delta S12; outbox ghi khi UoW `CompleteAsync`, cùng transaction). ETO **phải** ghi cùng transaction với lần đổi trạng thái; phát trực tiếp = dual-write, vi phạm `XC-002` BR-002.
>
> ⚠️ **Bài học eShop** (ghi ở `XC-006` §7.1): outbox **thiếu relay** ⇒ vẫn dual-write; consumer **luôn `BasicAck`
> kể cả khi handler lỗi** ⇒ **mất sự kiện vĩnh viễn**. Ở đây: relay bắt buộc + DLQ.

### 7.2 Sự kiện / webhook **nhận vào** — và ⚠️ cảnh báo bảo mật đã biết

| Nguồn | Loại | **Xác thực** | Chống trùng bằng | Nếu xử lý lỗi? | Thứ tự đến |
|---|---|---|---|---|---|
| **GHN** | `webhook` | Chữ ký của hãng **nếu có** + IP allowlist + `HashToken` + tenant theo path | `UNIQUE (TenantId, ProviderCode, ProviderEventId)` + `IIdempotencyGuard` | Lưu `ShipmentEvents` + `FailureCode`; log `Warning`; metric; **job nhặt lại** | ⚠️ **CÓ THỂ SAI THỨ TỰ** ⇒ guard #14 (§3.2) + `ProviderOccurredAtUtc` |
| **GHTK** | `webhook` | 🚨 **KHÔNG có HMAC.** Chỉ có: IP allowlist + `HashToken` trên URL + tenant theo path + **đối soát chủ động là nguồn sự thật** | như trên | như trên | như trên |
| **Hãng khác** (ViettelPost/J&T/Best/Ninja Van…) | `webhook` | **Chưa kiểm chứng** — phải đọc tài liệu hãng trước (`docs/implementation-plan.md:324` đã liệt kê việc gửi email hỏi NCC) | như trên | như trên | như trên |
| **Job đối soát** | `schedule` | nội bộ | `IIdempotencyGuard` khoá `IdempotencyKey.Cua("shipping:reconcile:{providerCode}", "{tenant\|host}:{runId}")` (§7.3) + unique `ShpDiscrepancies (TenantId, ShipmentId, Kind, RunId)` | thử lại nhịp sau; **0** dòng ⇒ ném lỗi | ❌ không cần (job tự xác định phạm vi) |
| **Job nhặt lại sự kiện** | `schedule` | nội bộ | `UPDATE … WHERE Status = 0` (không tạo bản ghi mới) | thử lại; `AttemptCount` tăng | ❌ |

> 🚨 **CẢNH BÁO BẢO MẬT ĐÃ BIẾT — GHTK KHÔNG CÓ HMAC (bắt buộc đọc trong review):**
>
> | Mục | Nội dung |
> |---|---|
> | **Sự thật** | GHTK **không** tài liệu hoá HMAC cho webhook; chỉ có tham số `hash` trên URL (`docs/business-modules-proposal.md:549`). Ta **chưa kiểm chứng** `hash` đó được tính thế nào, có bí mật hay không (§15 Q1) |
> | **Nếu ta tin webhook vô điều kiện** | Kẻ tấn công **biết URL** (URL hay bị lộ qua log/proxy/referrer) ⇒ **gửi được webhook giả** ⇒ đóng đơn chưa giao, hoặc hoàn tiền cho hàng chưa về (bảng ở §0) |
> | **Biện pháp bù BẮT BUỘC (D1 + D2)** | 1. **IP allowlist** của hãng (fail-closed nếu chưa cấu hình — `eCommerce:Shipping:0207`).<br/>2. **`HashToken` trong URL** — không phải HMAC (vì ta không có khoá bí mật chia sẻ) nhưng **chặn** kẻ chỉ đoán URL.<br/>3. **Đối soát chủ động** là **nguồn sự thật**: webhook **không** đủ để chuyển sang `Delivered`/`Returned` (**BR-004**).<br/>4. **`UNIQUE (TenantId, ProviderCode, ProviderEventId)`** ⇒ webhook gửi lại **không** nhân đôi tác dụng.<br/>5. **Giới hạn kích thước** + **rate limit** ở tầng hạ tầng ⇒ giảm bề mặt DoS.<br/>6. **Ghi vết 100 %** (`ShipmentEvents`) ⇒ có bằng chứng điều tra |
> | **Điều KHÔNG được làm** | ❌ **Không** được coi webhook GHTK là "đủ tin" chỉ vì nó đến từ IP đúng — IP allowlist **bị vượt** khi hãng dùng hạ tầng cloud/CDN dùng chung, hoặc khi kẻ tấn công ở trong cùng dải mạng |
> | **Ảnh hưởng tới tài liệu khác** | 🔴 `EINV-001`/`ACC-001`: **cấm** lập chứng từ/ghi nhận doanh thu chỉ dựa vào webhook `Delivered`; **bắt buộc** có `ConfirmedAtUtc` (BR-004). ⚠️ Liên quan `XC-006`/`XC-001` BR-010/BR-011 (bất biến hoá đơn) |
> | **Mức độ rủi ro** | 🟠 **Trung bình–Cao** (đánh giá của tài liệu này; `docs/implementation-plan.md:295` xếp 🟠 **vừa**) — tài liệu này đưa về mức kiểm soát được **nhờ** BR-004, **không** nhờ chữ ký |

### 7.3 Gọi API **ra ngoài**

| NCC | Endpoint (base URL) | Auth | Timeout | Retry | Nếu thất bại |
|---|---|---|---|---|---|
| **GHN** | `ShippingHub:Providers:ghn:BaseUrl` + `StatusPath` (**cấu hình**, **cấm** hard-code — BR-009; S5) — gọi qua `IShippingCarrierStatusReader` (§6.1, S9); **chưa cài** ở WP-21 ⇒ `TryGetStatusReader` `null` ⇒ `NotSupported` + log `Warning` + `shipping_reconcile_failed_total`, **0** đổi dữ liệu | token/key theo tài liệu GHN — ⚠️ **chưa kiểm chứng** | Setting `ShippingHub.CallTimeoutSeconds` (**10 s**) | Setting `ShippingHub.MaxRetries` (**3**) + backoff; `429` ⇒ giãn dần (`D-114` R2 `SHP-002-Q4`) | ghi `FailureReason`; `ReconcileAttemptCount++` (đếm thất bại **liên tiếp**, reset khi gọi thành công — §5.2); **thử lại nhịp sau**; **KHÔNG** rollback dữ liệu đã ghi; metric `shipping_reconcile_failed_total` |
| **GHTK** | `ShippingHub:Providers:ghtk:BaseUrl` + `StatusPath` (reader thuộc `SHP-004`) | token theo tài liệu GHTK — ⚠️ **chưa kiểm chứng** | như trên | như trên | như trên |
| **Hãng khác** | chưa có | — | — | — | — |

> ⚠️ **BR-009:** mọi base URL **phải** nằm trong cấu hình. `docs/design-doc-guidelines.md:154` (quy tắc 8):
> *"Không hard-code endpoint NCC — Ghi endpoint vào cấu hình; tài liệu ghi rõ **nguồn** để xác minh."*
> 🔴 **Hiện chưa có nguồn nào để xác minh** — §15 Q1 là việc **chặn** trước khi code `SHP-001`/`SHP-004`.

**Idempotency key**

| Đối tượng | Cách sinh khoá | ⚠️ Lưu ý |
|---|---|---|
| Webhook trạng thái | `IdempotencyKey.Cua(scope, value)` (`IdempotencyModels.cs:32`; scope ≤ 64, value ≤ 256 ký tự): **scope** = `shipping:webhook:{ProviderCode}` (≤ 49 ký tự), **value** = `ProviderEventId` (≤ 128) | ⚠️ **ỔN ĐỊNH** — nếu hãng **không** cấp `ProviderEventId` ⇒ `ProviderEventId = "h:" + PayloadHash` (SHA-256 payload canonical — `D-114` R2 `SHP-002-Q1`): cùng nội dung ⇒ trùng. Rủi ro còn lại 🔶: hãng gửi lại với trường thời gian khác ⇒ hash khác ⇒ coi là sự kiện mới — vô hại vì máy trạng thái chỉ-tiến + guard #14 (xem §15 Q1) |
| Job đối soát | `IdempotencyKey.Cua("shipping:reconcile:{ProviderCode}", "{tenant\|host}:{runId}")` với `runId = yyyyMMddHHmm` (kỳ, UTC); (đường tay có khoá riêng — dòng dưới) | tenant trong value ⇒ hai tenant cùng kỳ **không** đụng khoá nhau (TC-53); cùng kỳ chạy lại ⇒ **không** nhân đôi `Discrepancy` (BR-013); qua nhiều kỳ: partial unique lệch chưa xử lý (§5.2) |
| **Đường tay** `TriggerReconcileAsync` (`D-540` (A)(1), S19) | `IdempotencyKey.Cua("shipping:reconcile-manual:{ProviderCode}", "{tenant\|host}:{shipmentId:N}:{runId}")`, `runId = "man:" + yyyyMMddHHmm` (UTC, ≤ 40 ký tự — S10); payload JSON tất định `{"shipmentId","runId"}`; lớp hai = bắt `23505` **theo tên** `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` trong `xuLy` ⇒ `Unchanged` + `IsReplay = true` | có `shipmentId` ⇒ hai vận đơn cùng phút **không** nhận kết quả của nhau; cùng vận đơn cùng phút ⇒ `IsReplay = true`, 0 gọi hãng (TC-53); scope ≤ 64, value ≤ 256 |
| Gọi API hãng để tạo vận đơn | **không thuộc `SHP-002`** — một nguồn ở `SHP-001` §7.3 (`Create:{tenantId}:{orderId}:{generation}:{attemptNo}`, `D-109` (5)) | thiếu `generation` ⇒ guard trả kết quả cũ **im lặng** ở generation 2 |

### 7.4 Cổng đọc mốc giao cho báo cáo

⬜ Kế hoạch `W32-2` (`D-567` (4), `D-610`; thiết kế: [`REP-002-arch.md`](../reporting/REP-002-arch.md) §3.2). Assembly `eCommerce.ShippingHub.Application.Contracts`, namespace `eCommerce.ShippingHub.Deliveries`.
Không `IApplicationService`, không `[Authorize]`, 0 endpoint; tenant theo data filter; bên gọi: `REP-002`, `REP-003`.

```csharp
public interface IDeliveredShipmentReader
{
    /// Vận đơn Delivered đã đối soát có mốc giao HOẶC ConfirmedAtUtc trong [FromUtc, ToUtc). Keyset (ConfirmedAtUtc, ShipmentId).
    Task<DeliveredShipmentPageDto> GetPageAsync(GetDeliveredShipmentPageInput input, CancellationToken ct = default);

    /// Cùng bộ lọc Delivered + Reconciliation, theo tập đơn (1..1000; rỗng, quá 1000 hoặc có OrderId trùng ⇒ ArgumentException).
    /// Đơn không có vận đơn đã giao ⇒ vắng mặt; đơn có nhiều vận đơn đã giao ⇒ trả đủ.
    Task<IReadOnlyList<DeliveredShipmentDto>> GetByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default);
}

public sealed class GetDeliveredShipmentPageInput
{
    public required DateTime FromUtc { get; init; }          // Kind = Utc, sai ⇒ ArgumentException
    public required DateTime ToUtc { get; init; }            // > FromUtc
    public DateTime? AfterConfirmedAtUtc { get; init; }      // đi cặp với AfterShipmentId
    public Guid? AfterShipmentId { get; init; }
    public int PageSize { get; init; } = 1000;               // 1..1000
}

public sealed class DeliveredShipmentPageDto
{
    public required IReadOnlyList<DeliveredShipmentDto> Items { get; init; }
    public required bool HasMore { get; init; }
}

public sealed class DeliveredShipmentDto
{
    public required Guid ShipmentId { get; init; }
    public required Guid OrderId { get; init; }
    public required DateTime DeliveryEventAtUtc { get; init; }   // ProviderDeliveredAtUtc ?? ConfirmedAtUtc; luôn <= ConfirmedAtUtc
    public required DateTime ConfirmedAtUtc { get; init; }
}
```

| Điểm | Chi tiết |
|---|---|
| Bên gọi | `TongHopBaoCaoService` (`WP-32`); `REP-003` ở `WP-33`. Bên khác: chưa có. |
| Ba truy vấn của `rep-002` §7.2 | (1) cửa sổ job và (2) nạp đủ một ô dùng chung `GetPageAsync`: mốc giao ≤ `ConfirmedAtUtc` ≤ bây giờ nên với cửa sổ kết thúc ở hiện tại, (1) là tập con trùng với (2). (3) = `GetByOrderIdsAsync`. |
| Cài đặt | Lớp `DeliveredShipmentReader` ở `ShippingHub.Application/Shipments` + `ITransientDependency`; tên khớp quy ước ABP nên tự đăng ký. Mỗi method một câu SQL, chiếu cột, không theo dõi entity. |
| Lọc SQL | `Status = Delivered AND StatusSource = Reconciliation` và `(ProviderDeliveredAtUtc ∈ cửa sổ OR ConfirmedAtUtc ∈ cửa sổ)`. **Không** dùng `COALESCE` trong `WHERE`, để dùng được hai index ở §5.2. |
| Một đơn nhiều vận đơn đã giao | DB chỉ duy nhất theo `(TenantId, OrderId, Generation)` nên không loại trừ được. Cổng trả **đủ** các vận đơn; **bên gọi phải chọn một**: vận đơn có `(ConfirmedAtUtc, ShipmentId)` nhỏ nhất, kèm log `Warning`, để đơn chỉ tính **một** lần. Phải chọn trên kết quả `GetByOrderIdsAsync`, **không** chọn trên một trang `GetPageAsync`: trang chỉ chứa vận đơn trong cửa sổ, có thể thiếu vận đơn sớm hơn, và đơn sẽ rơi vào hai ngày. |
| Đầu vào sai | Ném `ArgumentException` (hoặc lớp con) **trước** mọi truy vấn, như `ICodLedgerReader` (`CodLedgerReader.cs:96-128`), **không** tự bỏ trùng. Bên gọi tự bỏ trùng, chia lô ≤ 1000 và không gọi khi danh sách rỗng. |

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến

| # | Bất biến | Cơ chế bảo vệ |
|---|---|---|
| 1 | Mỗi webhook **đã xác thực** có **tối đa 1** bản ghi hiệu lực | **UNIQUE** `(TenantId, ProviderCode, ProviderEventId)` + `IIdempotencyGuard` |
| 2 | **`ShipmentEvents` là APPEND-ONLY** | **Trigger DB** `TR_ShpShipmentEvents_AppendOnly` (`UPDATE`/`DELETE`) + `TR_ShpShipmentEvents_NoTruncate` (`TRUNCATE`) (§5.2, `D-541` #10) + `TC-06` chứng minh **0** `UPDATE`/`DELETE` ngoài cột xử lý (BR-005) |
| 3 | **Không** vào được `Delivered`/`Returned` từ webhook đơn thuần (kể cả nhảy nhiều bước #16) | Guard #6/#10/#16 (§3.2) + **CHECK ở DB** `ConfirmedAtUtc IS NOT NULL AND StatusSource = Reconciliation` cho `Status ∈ {Delivered, Returned}` (§5.2, BR-004) |
| 4 | Trạng thái **hấp thụ** (`Delivered`/`Returned`/`Cancelled`) **không** đổi được | Guard #11–#13 ⇒ ném `0205` |
| 5 | **Không** có chuyển trạng thái ngầm | `Shipment.Status` có setter **private**; mọi đổi **chỉ** qua `ApplyProviderEvent` |
| 6 | Chuyển trạng thái đồng thời: **đúng 1** thắng | entity + `xmin` (tương đương `UPDATE … WHERE Status = @expected` + `RowVersion` — S2); lệch ⇒ **NÉM LỖI** (E7). Vận đơn `Created`: thêm khoá `shipment-create` chung với huỷ `SHP-001` (§8.2 #9) |
| 7 | **Không** mất sự kiện khi ta chết sau ACK | Ghi `ShipmentEvents` **trước** ACK (D5) + job nhặt lại `Status = Received` |
| 8 | Sai lệch tiền **luôn** có dấu vết | `Discrepancy.Kind = AmountMismatch`; so qua `Money.Equals` cùng `Currency` (BR-007) |
| 9 | **0** payload thô chứa dữ liệu nhạy cảm trong DB/log | `MaskSensitiveData` trước khi lưu **và** trước khi log (BR-006) + test quét `TC-07` |
| 10 | Cách ly tenant | `IMultiTenant` + query filter + `ICurrentTenant.Change(...)` + unique index có `TenantId` (⚠️ `NULLS NOT DISTINCT` — xem ghi chú §5.2) |
| 11 | Hãng **chưa** cấu hình ⇒ **fail-closed** | `eCommerce:Shipping:0207` — **cấm** mặc định chấp nhận |
| 12 | Metric **không** được dùng để ra quyết định nghiệp vụ | BR-014 + review |
| 13 | **Mốc giao ≤ thời điểm xác nhận**; chỉ vận đơn `Delivered` có mốc giao | một cửa ghi `Shipment.XacNhanDoiSoat` + CHECK `CK_ShpShipments_ProviderDeliveredAt` (§5.2) |

### 8.2 Xử lý đồng cấp

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | **2 webhook giống nhau đến cùng lúc** | `UNIQUE (TenantId, ProviderCode, ProviderEventId)`: 1 thắng ở DB; luồng kia bắt `DbUpdateException` (`23505`) ở **B1** — UoW `requiresNew` của `INSERT` bị bỏ (rollback; đọc tiếp trong nó ⇒ `25P02`) ⇒ đọc `PayloadHash` dòng gốc ở **UoW mới** `requiresNew: true, isTransactional: false` (§12 B1): **giống** ⇒ trả `200`, **không** ghi dòng, metric `duplicate` (**TC-02**); **khác** ⇒ log `Error` `eCommerce:Messaging:0001` + metric `payload_conflict`, trả `200`, **không** ghi đè (**TC-03**) |
| 2 | **2 webhook khác nhau (PickedUp, InTransit) đến cùng lúc** | `UPDATE … WHERE Status = @expected` ⇒ 1 thắng, luồng kia **0 dòng** ⇒ **NÉM LỖI** `0205` trong UoW B2 (rollback), dòng sự kiện **giữ `Received`**; job nhặt lại đọc trạng thái mới và xử lý theo guard (E7, TC-12). Không có lỗi 500 ra hãng vì B2 chạy **sau** ACK |
| 3 | **Job đối soát chạy trên nhiều instance** | `IAbpDistributedLock` khoá `shipping:reconcile:{providerCode}:{tenantId}` (khoá thật `ecommerce:` + tên) + `SkipIfBusy` (D9) + log + metric `lock_skipped_total{module="shipping"}` |
| 4 | **Job nhặt lại sự kiện chạy chồng** | Khoá `shipping:event-retry:{tenantId}` + `SkipIfBusy` |
| 5 | **Job đối soát chạy trong khi webhook đang xử lý cùng vận đơn** | Vận đơn **ngoài** `Created`: **không** khoá theo vận đơn (D7) ⇒ dựa vào `xmin`: 1 thắng; kẻ thua **ném lỗi** (E7) — nếu là dòng webhook thì giữ `Received` để job nhặt lại, đọc trạng thái mới rồi áp theo guard + `ProviderOccurredAtUtc`. Vận đơn `Created`: cả B2 lẫn B3 `TryAcquire` khoá `shipment-create` chờ 0 ⇒ bên thua khoá bỏ lượt (B2 giữ `Received`, B3 bỏ vận đơn ở nhịp này, **không** tăng đếm) — `D-536` AQ1 (TC-44, TC-45) |
| 6 | **CSKH sửa tay trong khi webhook đến** | Khoá `shipping:shipment:{tenantId}:{shipmentId}` cho **thao tác sửa tay** (tần suất thấp ⇒ khoá rẻ); vận đơn `Created` ⇒ lấy **thêm** `shipment-create` (thứ tự `ShipmentOverride` → `ShipmentCreate`, cùng `LockWaitSeconds`, bận ⇒ `eCommerce:Lock:0001` — TC-46); chốt cuối vẫn là DB |
| 7 | **Redis chết** | `AbortOnConnectFail = false` (đã sửa — `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:251`) ⇒ app **vẫn chạy**, **mất** tính tuần tự của job. Webhook **vẫn được nhận và ghi vết** (B1 chỉ cần PostgreSQL, ACK `200`); **xử lý (B2) dừng** tới khi Redis về, vì `IIdempotencyGuard` giành `IAbpDistributedLock` (`IdempotencyGuard.cs:94-100`; không giành được ⇒ `DangXuLy`) — sự kiện ở `Received`, job nhặt lại cũng qua guard nên cũng chờ. Job nhặt lại **phải** log `Warning` (kèm số dòng `Received` quá `UnprocessedEventRetryMinutes`, chỉ khi > 0 — `XC-005` BR-004) để người trực biết xử lý đang dừng (TC-40); bước đếm + log này chạy **trước** bước giành khoá phân tán của job (chỉ đọc PostgreSQL) — đặt sau thì Redis chết ⇒ không giành được khoá ⇒ bỏ nhịp (E9) ⇒ cảnh báo không bao giờ ra. Nhiều instance ⇒ mỗi instance một dòng mỗi nhịp. Khi Redis về, job nhặt lại xử lý hết; DB vẫn là hàng rào cuối (`XC-003` D2) |
| 8 | **Hai vận đơn cùng `ProviderTrackingCode` trong 2 tenant** | UNIQUE có `TenantId` ⇒ hợp lệ; `tenantCode` trong URL (D8) quyết định tenant nào được ghi |
| 9 | **Huỷ vận đơn `Created` (`SHP-001`) trong lúc webhook (B2) / đối soát (B3) / sửa tay ghi cùng vận đơn** (`D-532` #3, `D-536` AQ1) | Bốn cửa ghi `Shipment` `Created` lấy **cùng** khoá `ShippingHubLockKeys.ShipmentCreate(TenantId, OrderId)`: huỷ chờ `LockWaitSeconds` (as-built `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:329-333`), B2/B3 chờ 0, sửa tay chờ `LockWaitSeconds`. Huỷ giữ khoá ⇒ B2 giữ `Received`, B3 bỏ vận đơn ở nhịp này, sửa tay `Lock:0001`; B2/B3/sửa tay giữ khoá ⇒ huỷ chờ rồi đọc lại trong khoá: `Status ≠ Created` hoặc `CoTheHuy()` sai (đã có sự kiện hãng/chờ đối soát) ⇒ `0105` **trước** lời gọi hãng (`ShipmentAppService.cs:345-360`). ⇒ đóng nhánh "hãng ĐÃ huỷ, ghi DB thất bại" do `xmin` lệch. Chỉ khoá khi lần đọc đầu thấy `Created` (`Draft`/`Submitting` chưa có mã hãng ⇒ không tra thấy; sau `Created` không còn đường tạo/huỷ ghi đè); vận đơn `PickedUp` + khoá bận ⇒ vẫn áp (TC-47). Thứ tự cố định, B2/B3 chờ 0 ⇒ không kẹt vòng (bảng khoá dưới) |

**Khoá phân tán dùng trong feature** *(liệt kê chính xác tên khoá — quy tắc 6 của `docs/design-doc-guidelines.md:152`)*

| Tên khoá | Hàm sinh khoá | Phạm vi | Vì sao cần | TTL đề xuất |
|---|---|---|---|---|
| `shipping:reconcile:{providerCode}:{tenantId}` | `ShippingHubLockKeys.ReconcileRun(providerCode, tenantId)` | theo hãng + tenant | chống job đối soát chạy chồng trên nhiều instance | **300 s** |
| `shipping:event-retry:{tenantId}` | `ShippingHubLockKeys.UnprocessedEventRetry(tenantId)` | theo tenant | chống job nhặt lại sự kiện chạy chồng | **300 s** |
| `shipping:shipment:{tenantId}:{shipmentId}` | `ShippingHubLockKeys.ShipmentOverride(tenantId, shipmentId)` | theo vận đơn | chống 2 CSKH sửa tay cùng vận đơn | **30 s** |
| `shipping:shipment-create:{tenantId}:{orderId}` *(chủ: `SHP-001` — đã có, `ShippingHubLockKeys.cs:12-13`)* | `ShippingHubLockKeys.ShipmentCreate(tenantId, orderId)` | theo đơn hàng | `SHP-001` dùng cho tạo/thử lại/huỷ; **`SHP-002` thêm 3 bên dùng, chỉ khi vận đơn `Created`** (`D-536` AQ1): **B2** chờ 0 (bận ⇒ giữ `Received`), **B3** chờ 0 (bận ⇒ bỏ vận đơn ở nhịp, log + `lock_skipped_total{module="shipping"}`), **sửa tay** chờ `LockWaitSeconds` (bận ⇒ `Lock:0001`). Thứ tự: B2 `shipment-create` → khoá guard `shipping:webhook:*` (cùng thứ tự đường tạo: `shipment-create` → guard `shipping:create`); B3 khoá job `ReconcileRun` → khoá guard kỳ `shipping:reconcile:*` → `shipment-create` (`SHP-002-arch.md` §3.5, cùng thứ tự job `SHP-001`); **đường tay** `TriggerReconcileAsync` `shipment-create` (chờ 0, chỉ khi `Created`, bận ⇒ `Busy`) → khoá guard `shipping:reconcile-manual:*` (khác tên khoá guard job ⇒ không vòng với B3 — `D-540` (A)(1), S21); sửa tay `ShipmentOverride` → `ShipmentCreate` (huỷ chỉ lấy `ShipmentCreate` ⇒ không vòng) | lease tự gia hạn, nhả khi dispose (như `SHP-001` §8.2) |
| `shipping:discrepancy-resolve:{tenantId\|host}:{discrepancyId:N}` *(✅ `W21-2e`, `ShippingHubLockKeys.cs:47-49`; `D-548` (5))* | `ShippingHubLockKeys.DiscrepancyResolve(tenantId, discrepancyId)` | theo lệch | chống 2 người `ResolveDiscrepancyAsync` cùng lệch ghi đè ghi chú im lặng (không `xmin`, 0 migration): chờ `LockWaitSeconds`, bận ⇒ **NÉM** `eCommerce:Lock:0001` (409), 0 ghi; đọc lại + commit **trong** khoá (`ShipmentDeliveryAdminService.cs:162-179`) | lease tự gia hạn, nhả khi dispose |
| `shipping:provider-config:{providerCode}` *(đã có — `ShippingHubLockKeys.cs:24-25`)* | `ShippingHubLockKeys.ProviderConfig(providerCode)` | theo hãng (hạ tầng) | chống 2 admin sửa cấu hình hãng cùng lúc | **30 s** |

> 📌 **Đoạn `<module>` = `shipping`** — khớp bảng ánh xạ module → đoạn khoá của `XC-003` §5 và
> quy ước D5 của `XC-003`. Hàm sinh khoá nằm ở **`ShippingHubLockKeys`** (module sở hữu) — **cấm** viết literal
> trong code nghiệp vụ (`XC-003` BR-001).
>
> ✅ **Tiền tố khoá — đã thống nhất (đối chiếu 19/11/2026, thay đoạn "xung đột" của v0.1):** `KeyPrefix = "ecommerce:"` do host đặt
> (`eCommerceHttpApiHostModule.cs:222`, `:237`; ABP ghép `KeyPrefix + name` **không** dấu phân cách) và **tên khoá do module sinh KHÔNG chứa tiền tố**
> (`XC-003` §5.4 điều 2; code: `TaxErrorCodes.cs:46`, `ChannelHubConsts.cs:23`, `eCommerceConsts.cs:817`). Bảng trên ghi **tên khoá** (khoá Redis thật = `ecommerce:` + tên).
> Viết `ecommerce:` vào hàm sinh khoá = tiền tố **đôi** `ecommerce:ecommerce:…` (lỗi im lặng). Chưa chạy `redis-cli MONITOR` cho khoá `shipping:*` (chưa có code) — 🔶 kiểm khi có.
> 📌 `IIdempotencyGuard` tự giành khoá theo **khoá idempotency** (mỗi sự kiện một khoá, chờ tối đa 5 s — `IdempotencyGuard.cs:56`, `:94`), **không** phải khoá theo vận đơn ⇒ không trái D7 (B1 không khoá; khoá theo vận đơn chỉ là `shipment-create` khi `Created`, lấy **trước** guard).

**Idempotency key:** xem §7.3.

---

## 9. Phân quyền

| Permission | Nhóm | Method được gán | Vai trò mặc định | Ghi chú |
|---|---|---|---|---|
| `eCommerce.Shipping.Shipments.View` | Shipping | `GetAsync`, `GetListAsync`, `GetEventsAsync` | CSKH, kế toán, quản trị | **chỉ đọc** |
| `eCommerce.Shipping.Shipments.Reconcile` | Shipping | `TriggerReconcileAsync` | CSKH trưởng, quản trị | gọi API hãng ⇒ có **quota** ⇒ cần kiểm soát |
| `eCommerce.Shipping.Shipments.Override` | Shipping | `OverrideStatusAsync` | CSKH trưởng | ⚠️ **chỉ** trạng thái **không** ảnh hưởng tiền; **bắt buộc** `Reason` + audit |
| `eCommerce.Shipping.Discrepancies.View` | Shipping | `GetDiscrepanciesAsync` | kế toán, CSKH | |
| `eCommerce.Shipping.Discrepancies.Resolve` | Shipping | `ResolveDiscrepancyAsync` | **kế toán** | ảnh hưởng số liệu đối soát |
| `eCommerce.Shipping.StatusMappings.View` | Shipping | `GetStatusMappingsAsync` | kế toán, quản trị | |
| `eCommerce.Shipping.StatusMappings.Manage` | Shipping | `UpsertStatusMappingAsync` | **kế toán trưởng** | chỉ bản ghi **chưa** `IsConfirmedByCarrier = true` |
| `eCommerce.Shipping.StatusMappings.Approve` | Shipping | `ApproveStatusMappingAsync` | **kế toán trưởng** | ⭐ duyệt bật "xác nhận cuối" (**ảnh hưởng tiền** — BR-004) + **audit** |

**Cấu hình hãng**: `HashToken` + base URL nằm ở secret/cấu hình ngoài repo; `IpAllowlist` là ABP Setting (đổi qua màn Setting có quyền) ⇒ đổi allowlist/token là **thay đổi hạ tầng**, có audit ở tầng deploy. Bảng `StatusMappings` là **dữ liệu** ⇒ có permission + duyệt + audit.

📌 **Nguyên tắc ABP (đã kiểm chứng ở Phase 0):** app service **không tự được bảo vệ** ⇒ **bắt buộc `[Authorize]` ở cấp class**
(`XC-004` BR-001/BR-002; permission phải được khai báo trong `eCommercePermissionDefinitionProvider` —
`src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs`).
**Nơi đặt hằng số (khớp as-built `SHP-001`):** `eCommerce.Shipping.Shipments.View` **đã có** — `eCommerceConsts.Permissions.Shipping.ShipmentsView` (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:519`, chú thích "dùng chung `SHP-002`"; `ShipmentController` dùng lớp này). **7** quyền còn lại của bảng (`Shipments.Reconcile`, `Shipments.Override`, `Discrepancies.View`, `Discrepancies.Resolve`, `StatusMappings.View`, `StatusMappings.Manage`, `StatusMappings.Approve`) — ⬜ kế hoạch — thêm vào **cùng** lớp `eCommerceConsts.Permissions.Shipping` (`eCommerceConsts.cs:516-534`) **và** `AddPermission` cùng nhóm ở `eCommercePermissionDefinitionProvider.cs:262-269`; **cấm** tạo lớp hằng thứ hai cho `eCommerce.Shipping.*`. Ca khớp hai chiều `ShippingHubLat2f1Tests.TC02b_8_hang_permission_Shipping_…` (`test/eCommerce.Tests/ShippingHub/ShippingHubLat2f1Tests.cs:429`) phải đổi từ 8 lên 15 hằng cùng lượt.
Toàn bộ permission ở bảng trên **phải** được thêm vào provider đó, nếu không ⇒ **`403` cho mọi người, kể cả admin**.

**⚠️ NGOẠI LỆ allowlist (BR-012):** endpoint webhook **phải** `[AllowAnonymous]` **có chủ ý**, và **phải** được khai
vào `Allowlist` của `AllowlistCongKhaiTests.cs:42` (theo tên controller), **kèm lý do** trong code. `D-114` P10 (vùng cấm): **không** mở endpoint ẩn danh nào tới khi có rate limit + người duyệt từng endpoint — agent chỉ viết code + test, không bật ở môi trường thật:

```csharp
// [AllowAnonymous] CÓ CHỦ Ý — lý do: hãng vận chuyển KHÔNG có token của ta.
// Xác thực bằng: IP allowlist + HashToken trong URL + tenant theo path (D2, BR-001).
// Đây là endpoint DUY NHẤT của module ShippingHub được phép vô danh.
// 🚨 GHTK KHÔNG có HMAC ⇒ webhook KHÔNG đủ để chuyển Delivered/Returned (BR-004).
```

---

## 10. UI Mockup & mapping dữ liệu

**Không có UI riêng** — màn hình vận đơn/đối soát thuộc `WEB-001` (khung + menu + phân quyền). Tài liệu này
**chốt dữ liệu** mà UI **phải** hiển thị.

> 🧩 **As-built WP-21 (`D-537`, ✅ `fe` `W21-3` — N256, `48a648a0`):** chỉ panel vận đơn **có sẵn** trong chi tiết đơn (`apps/admin-web/components/shipping/OrderShipmentPanel.tsx`, WP-20) —
> (i) dòng **"Nguồn trạng thái"** từ `ShipmentDto.statusSource` (`OrderShipmentPanel.tsx:196-198`): 5 nhãn ở dòng "Danh sách vận đơn" dưới qua `khoaNguonTrangThai` (`apps/admin-web/lib/shipping-events.ts:21-24`), giá trị lạ/thiếu ⇒ nhãn trung lập "Nguồn không xác định" (không ném lỗi); i18n `common.shipping.source.*` ở `apps/admin-web/messages/vi.json`/`en.json`;
> (ii) khối **"Sự kiện từ hãng"** chỉ đọc (`apps/admin-web/components/shipping/ShipmentEvents.tsx:18-86`, không nút Sửa/Xoá, mới nhất trước): phía server gọi `GET /api/v1/shipping/shipments/{id}/events?MaxResultCount=100` (`OrderShipmentPanel.tsx:153-169`); chưa có mã hãng ⇒ **không** gọi, hiện empty `events.noTracking` (không phải lỗi);
> màu theo `toneSuKien` (`shipping-events.ts:58-70`): `PendingConfirmation` vàng (+ ghi chú `events.pendingNote`: trạng thái chưa đổi tới khi đối soát xác nhận), `IgnoredStale` xanh dương (+ `events.staleNote`: không phải lỗi), `Rejected` đỏ kèm `failureCode`;
> lỗi tải không sập panel — `ShipmentEventsError` (`ShipmentEvents.tsx:89-116`): Alert + `MaTraCuu` + liên kết thử lại (`OrderShipmentPanel.tsx:261-267`);
> (iii) badge `status` giữ nguyên (`OrderShipmentPanel.tsx:182-184`; CHECK `CK_ShpShipments_BR004` bảo đảm không hiện "Đã giao" khi chưa xác nhận). `ShipmentDto` **không** thêm trường (giữ `D-520` (ii)).
> 🔶 **Giới hạn kiểm:** test FE chỉ phủ **hàm thuần** — `apps/admin-web/lib/shipping-events.test.ts` 33 ca (map 5 nguồn/7 sự kiện, giá trị lạ, màu, sắp xếp, đủ khoá i18n `vi`+`en`); vitest `environment: "node"` (`apps/admin-web/vitest.config.ts:22`), **không** DOM. ✅ Render component (N257, `W21-4`): `apps/admin-web/test/shp002-w21-4.test.ts` 15 ca `renderToStaticMarkup` (nhóm `ShipmentEvents`, `ShipmentEventsError`, `OrderShipmentPanel`), NC-68…NC-77 đỏ → xanh ([`SHP-002-testplan.md`](../../tests/SHP-002-testplan.md) mục `W21-4`); ⬜ Playwright + tương tác (panel chỉ đọc) **chưa** có.
> **Còn lại = nợ có chủ `WEB-001`** (không mở WP): danh sách vận đơn lọc `StatusSource` + đếm "tổng nào đang được đếm", nút "Đối soát ngay", hộp "Sửa trạng thái",
> màn lệch, màn ánh xạ mã + duyệt cờ "xác nhận cuối", liệt kê sự kiện `Unmatched` (§15.2 F6). Trong lúc chờ, API §6.2 đủ cho vận hành.

| Vùng UI | Thành phần | Dữ liệu | Nguồn | Quy tắc |
|---|---|---|---|---|
| **Danh sách vận đơn** | bảng + lọc | mã vận đơn, hãng, đơn, trạng thái, **nguồn trạng thái**, hạn giao, COD | `ShipmentDto` | ⭐ **phải** hiển thị **`StatusSource`**: `Delivered (chờ xác nhận)` **khác** `Delivered (đã xác nhận)` — nếu **không** phân biệt, CSKH sẽ báo khách "đã giao" trong khi hệ thống **chưa** coi là đã giao. Nhãn nguồn: `Webhook` "Hãng báo" · `Reconciliation` "Đã đối soát" · `Manual` "Sửa tay" · `Pull` "Tra hãng" · `Command` "Lệnh hệ thống (chưa có tin hãng)" (S9, `D-516` (2); câu chữ cuối do FE/UX chốt) |
| **Chi tiết vận đơn** | timeline **chỉ đọc** | mọi `ShipmentEvent` theo thời gian | `ShipmentEventDto` | **không** có nút Sửa/Xóa (append-only). Hiện **rõ** sự kiện `IgnoredStale`/`PendingConfirmation` (khác màu; webhook trùng không có dòng riêng — A1) để người dùng hiểu **không** phải lỗi |
| **Chi tiết vận đơn → nút "Đối soát ngay"** | nút | | `TriggerReconcileAsync` | hiện **quota còn lại** nếu hãng giới hạn; nút vô hiệu khi trạng thái **hấp thụ**; tuỳ chọn (S25, FE thuộc `WEB-001`): vô hiệu thêm khi vận đơn **chưa có mã hãng** — server vẫn trả `Outcome = NotEligible` nếu bị gọi (§6.1) |
| **Chi tiết vận đơn → "Sửa trạng thái"** | hộp thoại | danh sách trạng thái **cho phép** | `OverrideStatusAsync` | danh sách **ẩn** `Delivered`/`Returned` (**BR-004**) và `Cancelled` (huỷ qua nút huỷ `CancelShipmentAsync` — `D-541` #3, S16); **bắt buộc** nhập `Reason`; hiện cảnh báo "thao tác này được ghi audit" |
| **Màn hình lệch (Discrepancy)** | bảng + lọc | loại lệch, trạng thái ta/hãng, **số tiền lệch (đã format VND 0 chữ số)**, thời điểm | `DiscrepancyDto` | sắp xếp **mới nhất trước**; badge đỏ cho `AmountMismatch`/`WebhookOnly` |
| **Màn hình ánh xạ mã trạng thái** | bảng + form | hãng, mã thô, trạng thái nội bộ, cờ "xác nhận cuối", hiệu lực | `CarrierStatusMappingDto` | bật cờ "xác nhận cuối" ⇒ **cần duyệt** (`Approve`) + audit; hiện **cảnh báo** "ảnh hưởng ghi nhận doanh thu" |
| **Mọi màn hình lỗi** | `CorrelationId` | response header | `XC-005` | hiển thị mã cho người dùng để tra log |

> 📌 **Ghi rõ chênh lệch (kế thừa thói quen tốt của tài liệu gốc):** số **đếm** "vận đơn đã giao" trên dashboard
> **khác** số **dòng** trong danh sách khi có bộ lọc `StatusSource` ⇒ UI **phải** ghi rõ **tổng nào đang được đếm**
> (đã xác nhận bởi đối soát **hay** theo webhook). Đây là loại lệch rất dễ bị coi là bug.

**Trạng thái rỗng:** khi chưa từng nhận webhook ⇒ hiện **hướng dẫn kiểm tra cấu hình hãng** (allowlist/token),
**không** hiện bảng trống — vì "không có dữ liệu" ở đây thường là **lỗi cấu hình**, không phải chưa có đơn.

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| Migration | ✅ **Có** — `20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies` (`W21-2b`, N249) + `20261214091433_Added_ShippingHub_DiscrepancyChecks` (3 CHECK `ShpDiscrepancies`, `W21-2d0`), do EF sinh, expand-only; UNIQUE `NULLS NOT DISTINCT` + partial **và** append-only của `ShpShipmentEvents` (BR-005) = **hai trigger, một hàm** (`UPDATE OR DELETE` ROW + `TRUNCATE` STATEMENT — §5.2, S24, `D-541` #10) bằng SQL thô trong migration (khuôn Address). Khuôn tham chiếu: `modules/Tax/eCommerce.Tax.EntityFrameworkCore/TaxDbContextModelCreatingExtensions.cs` + migration `20261013012648_Add_Tax_Module`. **Một chủ migration** (`09-parallel-sessions`): `SHP-001` đi trước |
| Migration `v0.4.20` | ⬜ kế hoạch `W32-2`: một migration EF: cột `ProviderDeliveredAtUtc` nullable + 1 CHECK + 2 INDEX trên `ShpShipments`; expand-only, **không** backfill (dòng cũ `NULL` ⇒ dùng `ConfirmedAtUtc`). Lùi: bên đọc trả `ConfirmedAtUtc`, để nguyên cột. Hai chỗ test đang ghim schema phải sửa cùng lát: `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` (thêm CHECK mới) và `test/eCommerce.Tests/ShippingHub/ShippingHubModelTests.cs` (`:108`, `:159`, `:260-269`: đúng 34 index → 36, tên đích danh) |
| Bảng tạo mới | `ShpShipmentEvents`, `ShpCarrierStatusMappings`, `ShpDiscrepancies`. `ShpShipments` do migration `SHP-001` tạo (`shp-001-…md:880-881`) **đủ cột ở §5.2 này**, trừ `ProviderDeliveredAtUtc` (hàng trên); migration `SHP-002` chỉ thêm cột `SHP-002` còn thiếu (`StatusSource`, `ConfirmedAtUtc`, `PendingConfirmStatus`, `ProviderStatusCode`, `LastProviderEventAtUtc`, `ReconcileAttemptCount`, `LastReconciledAtUtc`) nếu `SHP-001` chưa có |
| **Bắt buộc sửa app** | 1. Khai **DbSet** cho 4 entity trong `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` — ⚠️ **thiếu DbSet ⇒ `IRepository<T,Guid>` KHÔNG được đăng ký** (lỗi đã gặp thật ở Phase 0; ghi ở `eCommerceDbContext.cs:95`–`96` và `modules/Tax/…/TaxEntityFrameworkCoreModule.cs:12`).<br/>2. Gọi `builder.ConfigureShippingHub()` trong `OnModelCreating` (cạnh `ConfigureChannelHub/PaymentHub/Tax` — `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:347`–`349`).<br/>3. Thêm project ShippingHub vào `eCommerce.slnx` (khuôn khối `/modules/ChannelHub/` `:50`–`54`, `/modules/PaymentHub/` `:65`–`69`).<br/>4. Thêm `typeof(ShippingHub...Module)` vào `[DependsOn]` của host (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:40`–`83`).<br/>5. Thêm permission vào `eCommercePermissionDefinitionProvider` (`src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs`, khuôn `:58`).<br/>6. Thêm mã lỗi vào `ShippingHubErrorCodes` (**module sở hữu** — `XC-003` F2; dải `0201`–`0210`).<br/>7. Tên metric: thêm hằng số vào `eCommerceMetricNames` **và** vào `All` (`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:13`, `:81`) + 7 instrument vào `eCommerceMetrics` + ký hiệu vào bảng "có nơi phát" (`:109`–`:130`, quét bởi `MetricEmitterTests`); cập nhật `XC-005` §5.1. `MetricsTests` **không** đếm cứng (`MetricsTests.cs:62`–`74`) nhưng đỏ nếu hằng số thiếu trong `All` (`:87`) |
| Seed | `ShpCarrierStatusMappings` cho `ghn` và `ghtk`: nạp **bộ ánh xạ mặc định** với `IsConfirmedByCarrier = false` cho **mọi** mã đã biết. ⚠️ Danh sách mã thô **chưa kiểm chứng** ⇒ seed ở GĐ3 **chỉ** nạp được những mã **đã đọc từ tài liệu hãng**. Seed **idempotent** (khuôn `src/eCommerce.DbMigrator/TaxRateScheduleDataSeedContributor.cs:52`: `GetCountAsync() > 0 ⇒ return`) |
| Cấu hình seed | **Không seed secret.** `HashToken`/`IpAllowlist` **phải** đến từ cấu hình/secret ngoài (BR-009; `XC-004` BR-012) |
| Ảnh hưởng dữ liệu cũ | **Không backfill** `Status`/`StatusSource`/`ConfirmedAtUtc`/`PendingConfirmStatus` — kể cả khi `SHP-001` đã chạy trước (phương án (b) của docreview vòng 2 #1). Lý do (đối chiếu code 14/12/2026): `SHP-001` chỉ tạo được `Draft`/`Submitting`/`SubmitFailed`/`Created`/`Cancelled` (6 cạnh — `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentStateMachine.cs:17-25`) và luôn ghi `StatusSource = Command` (`Shipment.cs:121`, `:165`, `:185`, `:207`, `:240`) ⇒ không có dòng nào để suy `Delivered`/`Returned`; các cột trên + CHECK `CK_ShpShipments_BR004` đã có từ model `SHP-001` (cấu hình EF `ShippingHubDbContextModelCreatingExtensions.cs:118-121`, `:202-203`; thuộc tính `Shipment.cs:34-37` — `ConfirmedAtUtc` không cấu hình tường minh, theo quy ước; tên ở `ShippingHubConsts.cs:108`). 🚫 **Cấm** suy `Status` từ trạng thái đơn Sales: `Delivered`/`Returned` không qua đối soát trái BR-004 (CHECK từ chối `23514` khi `StatusSource ≠ Reconciliation`). Vận đơn có sẵn đi tiếp theo luồng thường (webhook ⇒ guard §3; xác nhận ⇒ đối soát). Đỏ khi vi phạm: TC-41 |
| Rollback | `Down()` xoá 3 bảng của migration này (và cột thêm). ⚠️ **An toàn chỉ khi chưa có nghiệp vụ chạy**. Nếu đã có ⇒ **phải** xử lý `Discrepancies` **chưa** `Resolved` **trước khi** rollback (kế thừa `XC-002` §11: *"không được xoá mất dấu vết sự kiện lỗi"`) |
| Môi trường đo | ✅ Migration áp DB dev bằng `DbMigrator` sau `pg_dump` (`W21-2b`, N249 — agent **không** chạy `dotnet ef database update`, `D-75`/V3); UNIQUE `NULLS NOT DISTINCT` (2 webhook trùng ⇒ `23505`) + CHECK + trigger (TC-06 (a)–(j), gồm `TRUNCATE` ⇒ `23001`) đã đo trên PostgreSQL thật (Testcontainers — §5.2, [`SHP-002-testplan.md`](../../tests/SHP-002-testplan.md) mục `W21-2b`). *Lịch sử (≤ v0.4.12): "máy dev không có Docker/PostgreSQL ⇒ chưa từng chạy thật" — không còn đúng.* |

---

## 12. Xử lý lỗi & trường hợp biên

> Phân biệt **(a) không có dữ liệu — KHÔNG phải lỗi** với **(b) lỗi thật** (theo `docs/templates/feature-design-template.md:364`).

| Tình huống | Nguyên nhân | Hành vi hệ thống | Phản hồi tới hãng/client |
|---|---|---|---|
| **Webhook đến khi chưa có vận đơn** | webhook nhanh hơn `SHP-001` | Giữ `ShipmentEvents.Status = Received`, **không** tăng `AttemptCount`; job nhặt lại thử lại; quá `UnmatchedEventWarnMinutes` ⇒ `Unmatched` (`0204`) + log `Warning` + `result="unmatched"`; **0** dòng `ShpDiscrepancies` (`D-536` AQ4, TC-50) | **`200`** (không phải lỗi — A4) |
| **Khoá `shipment-create` bận** (vận đơn `Created`, huỷ/đường khác đang giữ) | huỷ `SHP-001` hoặc B2/B3/sửa tay khác đang ghi | **B2:** thoát trước guard, dòng **giữ `Received`**, `AttemptCount` **không** đổi, log `Information` + `lock_skipped_total{module="shipping"}` (metric đã có — 0 metric mới); **B3:** bỏ vận đơn ở nhịp này, `ReconcileAttemptCount` **không** đổi, log + cùng metric; **sửa tay:** chờ `LockWaitSeconds` rồi **NÉM** `eCommerce:Lock:0001` (`D-536` AQ1; TC-44…TC-46) | B2/B3: — (nội bộ, hãng đã nhận `200`); sửa tay: **`409`** |
| **Webhook gửi trùng** | at-least-once | B1 bắt `23505`, đọc hash ở UoW mới (B1 bên dưới), `PayloadHash` giống ⇒ **không** ghi dòng mới, **không** side effect; log `Information` + metric `duplicate` | **`200`** (A1) |
| **Sự kiện đến muộn (cũ hơn)** | webhook không đảm bảo thứ tự | `Status = IgnoredStale`; log `Information`; metric. Mốc so = `min(ProviderOccurredAtUtc, ReceivedAtUtc)` (`D-551` A2) | **`200`** (A2) |
| **Mốc hãng ở tương lai** (`ProviderOccurredAtUtc > ReceivedAtUtc`) | adapter đọc giờ VN không offset thành UTC (+7 h) / đồng hồ hãng lệch | Mốc #14 bị **kẹp** về `ReceivedAtUtc` ⇒ sự kiện thật sau đó **không** bị `IgnoredStale` oan; cột sổ giữ **nguyên** giá trị hãng; log `Warning` khi lệch > 5 phút (✅ `D-551`, `Shipment.cs:302`, `:369`). Ca ngược (−7 h) = hợp đồng adapter: verifier/reader thật đầu tiên phải có ca "mốc sandbox quy đúng UTC" | **`200`** |
| **Chuyển trạng thái ngược chiều** (`T` **không đến được** từ `S` trên đồ thị §3.1 — gồm mọi chuyển sang `Cancelled` từ `S ≠ Created`) | hãng gửi sai / webhook giả | Máy trạng thái **NÉM** `eCommerce:Shipping:0205`; B2 bắt **trong** `xuLy`: dòng `Rejected` (`FailureCode = 0205`, `MappedStatus = T`) commit, log `Error`, `Discrepancy(StatusMismatch, ActualStatus = T)`; `ProcessAsync` trả `Rejected`, **không** ném ra bên gọi. As-built: `Discrepancy(StatusMismatch)` ghi cho **mọi** `0205` của máy trạng thái (không đến được, hấp thụ, ngoài máy giao vận) **trừ** `reason = MissingCarrierReason` (§3.2 #4) (`ShipmentEventProcessor.cs:341-354`) | **`200`** (đã nhận, **không** áp dụng — E6) |
| **Chuyển tiến nhiều bước** (`T` đến được từ `S`, không cạnh trực tiếp — mất webhook trung gian) | hãng bỏ/mất sự kiện trung gian | **Áp** theo §3.2 #16 (guard của đích): `Delivered`/`Returned` từ webhook ⇒ `PendingConfirmation`; log `Warning` + metric `shipping_status_skipped_total{provider,from,to}`; **không** sinh sự kiện trung gian | **`200`** (TC-33…TC-35) |
| **Trạng thái hấp thụ bị báo ngược** | hãng sửa thông tin | Như dòng trên: `0205` bắt trong `xuLy`, dòng `Rejected`, **ghi `Discrepancy(StatusMismatch)`** — **cấm** sửa. Hãng báo **cùng** trạng thái hấp thụ ⇒ `Unchanged`, không `0205` (`D-543` Q1) | **`200`** |
| **`DeliveryFailed` thiếu lý do hãng** (§3.2 #4) | hãng không gửi lý do / chưa có verifier | `0205` (`reason = MissingCarrierReason`) bắt trong `xuLy`, dòng `Rejected`, log `Error`, **0** `Discrepancy`. ⚠️ As-built WP-21: chưa có verifier thật ⇒ B1 từ chối `not_configured` trước khi ghi dòng (`ShipmentWebhookReceiver.cs:100-102`) ⇒ 0 webhook tới B2; dòng này chỉ chạy với verifier giả trong test (`D-545` Q12, §15.1 Q12). **Đối soát:** reader trả `Reason` rỗng ⇒ như trên (dòng `reconcile:…` `Rejected` `0205`, 0 lệch, `Unchanged`; đang chờ xác nhận ⇒ vẫn ghi `WebhookOnly` — dòng dưới) (`D-546` (1)(3)) | **`200`** (đối soát: nội bộ) |
| **IP ngoài allowlist** | giả mạo / cấu hình sai | **NÉM** `0201`; log `Warning`; metric `shipping_webhook_rejected_total{provider,reason="ip_not_allowed"}`; **không** parse payload | **`403`** |
| **`HashToken` sai/thiếu** | giả mạo / cấu hình sai | **NÉM** `0202`; metric `{reason="bad_token"}` | **`403`** |
| **Payload sai định dạng** | hãng đổi định dạng / phiên bản API | **NÉM** `0203`; **0** dòng `ShipmentEvents` (Post-Condition §1 — từ chối trước B1, nên **không** có `RawPayloadMasked`); log `Warning` chỉ kèm **độ dài body + hash SHA-256 của body**, **không** payload (BR-006, SRS-delta S8); metric `{reason="malformed"}` (TC-51) | **`400`** |
| **Body quá lớn** | tấn công DoS / lỗi hãng | **NÉM** `0209`; **không** đọc vào bộ nhớ; metric `{reason="too_large"}` | **`413`** |
| **Hãng chưa cấu hình** | thiếu `HashToken`/allowlist | **Fail-closed**: **NÉM** `0207`; metric `{reason="not_configured"}` | **`403`** |
| **Không ánh xạ được mã trạng thái** | hãng thêm mã mới (D6) | Ghi `MappedStatus = null` + `Discrepancy.Kind = UnmappedStatusCode` + **cảnh báo**; dòng sự kiện `Rejected` (`FailureCode = 0210`, `D-541` #9, S14); **KHÔNG** đoán | **`200`** (NFR-010) |
| **Lệch số tiền COD** | hãng thu khác / nhập sai | Ghi `Discrepancy.Kind = AmountMismatch` (**so qua `Money.Equals`**, BR-007; `ActualCurrency` riêng — khác loại tiền ⇒ `AmountMismatch`, **không** quy đổi, `D-544` Q5); **cấm** tự sửa số của hãng | — (nội bộ) |
| **Webhook nói `Delivered`/`Returned`, đối soát nói chưa** | 🚨 webhook giả mạo **hoặc** hãng cập nhật chậm | "Nói chưa" = trạng thái hãng **đã ánh xạ** ≠ trạng thái chờ, **không** `IgnoredStale` — kể cả khi đích bị `0205` (`D-546` (6)): vận đơn **ở lại** trạng thái trước; `PendingConfirmStatus` về `null`; `Discrepancy.Kind = WebhookOnly` (`Expected` = trạng thái chờ, `Actual` = trạng thái hãng); `0205` khác `MissingCarrierReason` ⇒ ghi **thêm** `StatusMismatch`; **KHÔNG** đóng đơn; **cảnh báo**. `IgnoredStale` ⇒ giữ chờ, 0 lệch; mã **không** ánh xạ được ⇒ giữ chờ, chỉ `UnmappedStatusCode` (`ShipmentReconciler.cs:372-391`) | — (nội bộ) |
| **Đối soát nói `Delivered`/`Returned` với mã chưa được duyệt "xác nhận cuối"** (`IsConfirmedByCarrier = false`) | mã mới thêm / chưa qua kế toán duyệt (seed mọi dòng `false` — §11) | **Không** xác nhận (`D-550`, ✅ `ShipmentReconciler.cs:369-376`): `ApplyProviderEvent(đích, Source = Pull, …)` ⇒ `PendingConfirmation` (hoặc `IgnoredStale`/`Unchanged`), **0** `ConfirmedAtUtc`, **0** `ShipmentDeliveredEto`/`ShipmentReturnedEto`, `StatusSource` không đổi; dòng sổ `reconcile:*` = `PendingConfirmation`, `MappedStatus` = đích; log `Warning` "mã hãng chưa được duyệt là xác nhận cuối" (provider, shipmentId, runId, mã thô, đích — không PII), 0 metric mới; luật `WebhookOnly` (`D-546` (6)) giữ; outcome `Unchanged` (có lệch khác ⇒ `DiscrepancyFound`). Đối soát đi `Pull` **vẫn** chịu #14 (`D-551`). Hết đường ra = kế toán duyệt cờ (điều kiện release, §5.2) | — (nội bộ) |
| **Đối soát nói `Delivered`/`Returned`, webhook chưa báo đúng đích** | webhook bị mất (có thể mất cả bước trung gian — vd vận đơn đang `PickedUp`/`InTransit`) | Điều kiện: mã hãng có cờ `IsConfirmedByCarrier = true` (dòng trên). **Áp** đích với `Source = Reconciliation` qua cạnh #6/#10 **hoặc** chuyển tiến nhiều bước #16 (`D-119`) — **kể cả** khi mốc của hãng cũ hơn `LastProviderEventAtUtc` (ngoại lệ #14, `D-551`: webhook trung gian mốc 10:05 đã áp, hãng trả `Delivered` mốc 10:00 ⇒ vẫn xác nhận, mốc giữ 10:05); `ConfirmedAtUtc` được đặt; **đúng 1** `ShipmentStatusChangedEto` (`FromStatus` = trạng thái thật); metric `shipping_webhook_missing_total{provider}` khi `PendingConfirmStatus` trước đó ≠ đích (gồm `null`) — **không** tính chuyển không kết thúc, đích hấp thụ ⇒ ≤ 1 lần/vận đơn (`D-546` (5), `ShipmentReconciler.cs:429-436`, sau commit) (+ `shipping_status_skipped_total` nếu nhảy bước) | — (nội bộ) |
| **Đối soát `Delivered` có mốc hãng trước lúc tạo vận đơn** | đồng hồ hoặc múi giờ của hãng sai | vẫn xác nhận; `ProviderDeliveredAtUtc = NULL`; log `Warning` (`ShipmentId`, `RunId`, hãng), không log payload (⬜ kế hoạch `W32-2`, TC-58 (d)) | — (nội bộ) |
| **API hãng lỗi/timeout khi đối soát** | sự cố hãng | Ghi `FailureReason`; `ReconcileAttemptCount++` (thất bại **liên tiếp**, gồm hãng "không tìm thấy" `0204`) — **ngoại lệ:** đọc lại trong UoW thấy vận đơn đã bị webhook đưa về hấp thụ trong lúc gọi hãng (`!CoTheDoiSoat()`) ⇒ **không** ghi `FailureReason`, **không** tăng đếm, không xét trần, nhưng outcome **vẫn** `CarrierFailed` (kèm `FailureCode`) và vẫn phát `shipping_reconcile_failed_total` (`RecordFailureAsync`: `ShipmentReconciler.cs:216-228`, `:242`, log riêng `:255-261`, `:263`; ca `Q14_CarrierFailed_HapThuGiuaChung_D547__…` ✅ N255; nhánh thành công cùng tình huống trả `NotEligible` — §6.1; `D-547`); **thử lại nhịp sau**; **KHÔNG** rollback dữ liệu đã ghi; khi `≥ MaxReconcileAttempts` ⇒ `Discrepancy(StuckInTransit)` (`ActualStatus` `NULL`, `D-546` (2)) + log `Warning`, outcome `CarrierFailed`, job **bỏ qua** vận đơn tới khi `TriggerReconcileAsync` thành công; gọi **thành công** ⇒ reset `0` (TC-39) | — (nội bộ) |
| **Vận đơn quá hạn mà hãng báo "không đổi"** | hãng chậm / kẹt kho | Job: reconcile trả `Unchanged` (không phát lại) ∧ còn đủ điều kiện ∧ quá hạn (§5.2 `Kind`) ⇒ `Discrepancy(StuckInTransit)` qua writer một cửa (kỳ sau chỉ `LastSeenAtUtc`); gauge `shipping_shipments_stuck` = số vận đơn mọi tenant ở `ShipmentDeliveryStateMachine.ActiveStatuses` (`Created`…`Returning`) quá hạn theo **cùng** định nghĩa, ghi mỗi nhịp; đếm lỗi ⇒ **không** ghi gauge (`ShipmentReconcileJob.cs:143-152`, `:199-213`) | — (nội bộ) |
| **Job không giành được khoá** | instance khác đang chạy | **Bỏ qua nhịp** + log + metric `lock_skipped_total{module="shipping"}` (`XC-003` A1) — **KHÔNG** ném lỗi | — (nội bộ) |
| **`UPDATE … WHERE Status` 0 dòng** | luồng khác vừa đổi | **NÉM LỖI** `0205` trong UoW B2 (E7) — **cấm** coi là thành công; dòng sự kiện **giữ `Received`**, `AttemptCount++`, job nhặt lại xử lý theo trạng thái mới. As-built: `xmin` lệch lộ ra ở `SaveChangesAsync` **trong** `xuLy` (không để guard flush — guard sẽ che bằng `eCommerce:Messaging:0004`); chưa chạm trần ⇒ ném `0205` `InnerException` = lỗi gốc; `AttemptCount ≥ MaxEventProcessAttempts` ⇒ `Rejected` + `RejectedExhausted`, không ném (`ShipmentEventProcessor.cs:255-267`, `:215-225`) | nội bộ (hãng đã nhận `200` ở bước 5) |
| **Cùng khoá chống trùng, khác `PayloadHash`** | dữ liệu bị sửa / lỗi sinh khoá | B1 bắt `23505`, đọc hash dòng gốc ở UoW mới (B1 bên dưới), khác ⇒ log `Error` với `ErrorCode = eCommerce:Messaging:0001` (`XC-002`, `MessagingErrorCodes.cs:14`) + metric `result="payload_conflict"` — **cấm** ghi đè dòng gốc; **cần điều tra** (E8) | — (nội bộ, đã ACK `200`) |
| **Redis chết** | sự cố hạ tầng | App **vẫn chạy** (`AbortOnConnectFail = false`); job mất tính tuần tự; webhook **vẫn được nhận và ghi vết** (B1 chỉ cần DB) nhưng **xử lý (B2) dừng** tới khi Redis về — sự kiện ở `Received`, job nhặt lại, log `Warning` số dòng tồn (§8.2 #7, TC-40) | **`200`** (B1 đã ghi) |
| **Tenant trong URL không tồn tại/bị tắt** | URL sai / tenant bị khoá | **NÉM** `0207` (fail-closed); metric `{reason="unknown_tenant"}` | **`404`** |
| **`tenantCode = host` mơ hồ** (có tenant tên `host`, không phân biệt hoa/thường) | đặt tên tenant trùng mã dành riêng | **NÉM** `0207` (fail-closed — không ghi vào tenant sai); log `Error` "tenantCode host mơ hồ"; metric `{reason="unknown_tenant"}`. Không có tenant trùng tên ⇒ `host`/`HOST` ⇒ `TenantId = NULL`, xử lý bình thường (D8, `D-536` AQ3, TC-49) | **`404`** |
| **Resolve lệch: hai người cùng lúc / bấm lại** | kế toán + CSKH cùng xử lý; nhận lại phản hồi | Khoá `shipping:discrepancy-resolve:*` (§8.2) chờ `LockWaitSeconds`, bận ⇒ **NÉM** `eCommerce:Lock:0001`, 0 ghi; trong khoá đọc lại — đã xử lý ⇒ trả dòng hiện có, **không** ghi đè ghi chú (`D-548` (2)(5), §6.1). Race với reconciler `MarkSeen` (chỉ đổi `LastSeenAtUtc`) chấp nhận — lệch tái diễn thành dòng mới kỳ sau (BR-013). ✅ `d6b6d55a` + test N255: `Resolve_lan_hai_khac_ghi_chu__…`, `Resolve_khoa_ban__NEM_eCommerce_Lock_0001_…` (`ShippingHubW212eAdminServiceTests.cs`), `D548_5_Resolve_dua_hai_task_khoa_Redis_that__…`, `Hai_tien_trinh_Host_Redis_that__Resolve_dong_thoi_hai_Host_…` (`ShippingHubW212eDbTests.cs`); NC-58, NC-59 | **`409`** (bận) · **`200`** (lặp) |
| **Upsert ánh xạ chồng khung sau / đóng khung lùi quá khứ** | admin nhập khung sai | **NÉM** `AbpValidationException` trước khi ghi (§6.1 hàng `UpsertStatusMappingAsync`, `D-548` (3)) — **cấm** tự cắt `EffectiveTo` cho khớp. ✅ `d6b6d55a` + test N255: `Upsert_D548_3a_…`, `Upsert_D548_3b_dong_khung_lui_ve_qua_khu__…`, `Upsert_D548_3b_ma_MOI_chua_co_khung_nao__…` (`ShippingHubW212eAdminServiceTests.cs`), `D548_3_Upsert_cung_khoa_o_tenant_khac__…` (`ShippingHubW212eDbTests.cs`); NC-63 | **`400`** |
| **Audit thao tác quản trị** (`OverrideStatusAsync`, `TriggerReconcileAsync`, `ResolveDiscrepancyAsync`, `UpsertStatusMappingAsync`, `ApproveStatusMappingAsync`) | — | Theo tiền lệ **`D-530`** (`D-548` (4)): AbpAuditLog qua interceptor (method `public virtual` của `ShipmentAppService`, khối `W21-2e` từ `ShipmentAppService.cs:525`) + `Log.Comments` (ai · đối tượng · cũ → mới · khi nào) + log `[SHP-AUDIT]`; **không** bảng lịch sử riêng; ghi chú thô của `Reason`/`ResolutionNote` **không** vào `Parameters` (`[DisableAuditing]`, §6.1). ✅ `d6b6d55a` + test N255: `W212e_D548_4_nam_method_ghi_audit_…`, `W212e_D548_1_DisableAuditing_dung_HAI_thuoc_tinh__…` (`ShippingHubW212eTests.cs`), `D548_1_audit_Override_HTTP__…`, `D548_1_audit_Resolve_HTTP__…` (`ShippingHubW212eDbTests.cs`); NC-64, NC-65 | — |

**Chiến lược transaction:**

| Bước | Phạm vi | Ghi chú |
|---|---|---|
| **B1 — ghi vết** | UoW **ngắn riêng** `UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true)`: `INSERT ShipmentEvents` (`autoSave`) + `CompleteAsync` **rồi** ACK — **không** chạy trong UoW mặc định của request `POST` | D5: phải **bền vững trước** khi trả `200`. **`23505`** (nhận theo **tên** unique `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` — hằng `ShippingHubConsts.IndexNames` dùng chung với `HasDatabaseName` (§5.2), khuôn `ShippingHubViPhamRangBuoc.LaTrungTheoTen` — `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShippingHubViPhamRangBuoc.cs:13-28`; tên khác/SqlState khác ⇒ ném lại): giao dịch của UoW đó **đã bị PostgreSQL huỷ** — mọi lệnh tiếp theo trong nó trả **`25P02`** (`in_failed_sql_transaction`) tới khi rollback ⇒ **cấm** đọc tiếp trong UoW đó; để UoW dispose (rollback), rồi đọc `PayloadHash` của dòng gốc ở **UoW mới** `Begin(requiresNew: true, isTransactional: false)` ⇒ A1 (bằng) / E8 (khác): **không** ghi dòng, vẫn trả `200`. Khuôn có sẵn trong repo: `ShipmentAppService.cs:217` (mở UoW `requiresNew`) + `:247` (INSERT) + `:251-259` (bắt `23505`, đọc lại ở UoW mới). Chọn cách này, không chọn `INSERT … ON CONFLICT DO NOTHING RETURNING`, để theo khuôn ghi của ShippingHub qua `IRepository.InsertAsync` (`ShipmentAppService.cs:247`), không thêm SQL thô. Đỏ khi sai: TC-02/TC-03 (integration PostgreSQL) |
| **B2 — xử lý** | **Trước** UoW: đọc dòng + `Shipment` ở UoW không transaction; `Created` ⇒ `TryAcquire` `shipment-create` chờ 0 (bận ⇒ thoát, giữ `Received`, không tăng đếm — `D-536` AQ1). Rồi UoW **riêng** có transaction: đọc lại `Shipment` + cập nhật entity (`xmin`) + cập nhật `ShipmentEvents.Status` + **outbox** `ShipmentStatusChangedEto` **cùng transaction** (`XC-002` BR-001) | Outbox đã bật (§6.4); phát trực tiếp = dual-write ⇒ **cấm** (§7.1) |
| **B3 — đối soát** | **Mỗi vận đơn một UoW** `UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true)` — **không** gộp lô (một `23505` sẽ rollback trạng thái + outbox của cả lô) và **không** lồng vào UoW của lượt chạy (guard `shipping:reconcile:{providerCode}` — §7.2), để một vận đơn hỏng `25P02` không kéo hỏng cả lượt. Gọi API hãng **ngoài** transaction (không giữ transaction qua HTTP call). Đích `Delivered`/`Returned` chỉ xác nhận khi cờ `IsConfirmedByCarrier = true` của dòng ánh xạ hiệu lực, cờ `false` ⇒ áp như `Pull` (`D-550`, dòng §12 ở trên) | Tránh transaction dài + tránh giữ khoá DB khi chờ mạng. **Ghi `Discrepancy`** (BR-013, cũng áp cho lệch phát hiện ở B2): đọc dòng mở trước rồi mới chèn (§5.2). Vận đơn `Created`: **trước** UoW vận đơn `TryAcquire` `shipment-create` chờ 0, bận ⇒ bỏ vận đơn ở nhịp này, **không** `ReconcileAttemptCount++` (`D-536` AQ1, TC-45). Ca đua `23505` (theo tên một trong hai unique `ShpDiscrepancies`; tên/SqlState khác ⇒ ném lại) ⇒ **cấm** đọc/ghi tiếp trong UoW đó. Đọc lại ở UoW **mới** `Begin(requiresNew: true, isTransactional: true)`: **có** dòng mở ⇒ chỉ cập nhật `LastSeenAtUtc` (**không** phát lại ETO); **không** có (`23505` đến từ `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId` vì dòng cùng `RunId` **đã xử lý** — vd job chạy lại cùng `runId` sau `ThatBai`, `IdempotencyGuard.cs:124-126`, mà kế toán xử lý dòng giữa hai lần) ⇒ log `Information` + bỏ qua (không chèn, không ETO). **Phục hồi — hai đường:** **(i) job:** để UoW vận đơn dispose (rollback gồm phần đổi trạng thái + outbox của vận đơn đó), rồi chạy bước đọc lại ở trên; phần đổi trạng thái để nhịp sau đối soát lại (vận đơn vẫn thuộc tập job chọn), job đi tiếp vận đơn kế. **(ii) B2** (chèn `Discrepancy` nằm **trong** `xuLy` của guard): store của guard ghi qua UoW ambient của B2 (`EfCoreIdempotencyStore.cs:44`, `:49`), nên nếu `23505` lọt ra guard thì nhánh `catch` ghi `ThatBai` (`IdempotencyGuard.cs:161-162`) trong giao dịch đã huỷ ⇒ `25P02` che mất `23505`. Vì vậy `xuLy` **bắt `23505` bên trong** (trước khi lỗi tới guard, nhận theo tên như trên), chạy bước đọc lại ở trên trong UoW `requiresNew` riêng, log `Information` ca đua, rồi **ném lại** để B2 rollback. Hợp đồng guard **không** đổi: lỗi ra khỏi guard lúc đó là `25P02` (từ bước ghi `ThatBai`); as-built B2 ghi nhận `23505` gốc trước khi tới guard và `ProcessAsync` **ném lại chính `23505`** sau khi tăng `AttemptCount` (`ShipmentEventProcessor.cs:208-214`, `:416-427`), nơi gọi B2 coi như mọi lỗi B2 — bản ghi guard rollback cùng B2, dòng sự kiện **giữ `Received`**, `AttemptCount++` ở UoW riêng (như E7), **job nhặt lại** xử lý lần sau (đọc thấy dòng mở ⇒ chỉ `LastSeenAtUtc`, áp được trạng thái) — không phải "nhịp sau đối soát". Chọn cách này, không chọn `INSERT … ON CONFLICT … DO UPDATE`, vì cùng lý do với B1 (ghi qua `IRepository`, không SQL thô) và vì bảng có **hai** unique — một đích `ON CONFLICT` không phủ cả hai. Đỏ khi sai: TC-38 (gồm ca không thấy dòng mở), TC-42 (ca đua kèm đổi trạng thái). **As-built `W21-2d`:** `ShipmentReconcileJob` (khoá `ReconcileRun` SkipIfBusy → guard → `shipment-create` khi `Created`; ghi `StuckInTransit` ở UoW riêng sau `Unchanged` — `ShipmentReconcileJob.cs:218-336`); `ShipmentEventRetryJob` đếm `Received` tồn + `Warning` **trước** khoá, nhặt ≤ **200** dòng/tenant/nhịp (hằng `MaxMoiNhip`), đánh `Unmatched` (`0204`) — processor B2 **không** đánh `Unmatched` (`ShipmentEventRetryJob.cs:80-200`) |

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| NFR-SHP-002-001 | Độ trễ ACK webhook | p95 **< 200 ms** (không gọi hãng) | benchmark / test tải |
| NFR-SHP-002-002 | Idempotent | gửi **1.000** lần cùng webhook ⇒ **1** bản ghi hiệu lực, **0** đổi trạng thái thêm | integration test (TC-02) |
| NFR-SHP-002-003 | Append-only | **0** `UPDATE`/`DELETE` ngoài cột xử lý | test DB (trigger/quyền) + review |
| NFR-SHP-002-004 | Không rò dữ liệu nhạy cảm | **0** mẫu khớp trong DB payload + log | quét tự động (TC-07) |
| NFR-SHP-002-005 | Độ trễ phát hiện lệch | có `Discrepancy` trong **≤ 1 nhịp job** (đề xuất **15 phút**) | integration test với đồng hồ giả (`TimeProvider` — khuôn `XC-006` NFR-004) |
| NFR-SHP-002-006 | `CorrelationId` hiện diện | **100 %** log luồng webhook | integration test (`XC-005` NFR-002) |
| NFR-SHP-002-007 | Khoá phân tán đúng quy ước | **1** khoá cấp job/job · **0** acquire lồng **cùng tên khoá** · **0** acquire thiếu timeout (B2/B3 `shipment-create` chờ 0 là timeout tường minh) | test quét mã nguồn (`XC-003` TC-08/TC-13) |
| NFR-SHP-002-008 | Cách ly tenant | **0** bản ghi tenant khác lọt | integration test 2 tenant (⚠️ **cần PostgreSQL**) |
| NFR-SHP-002-009 | Log không ngập | job đối soát chạy khi **rỗng** ⇒ **< 10** dòng log/nhịp | đo `XC-005` TC-09 |
| NFR-SHP-002-010 | Không im lặng với mã lạ | **100 %** `ProviderStatusCode` lạ ⇒ `Discrepancy` | unit test với mã giả |
| NFR-SHP-002-011 | Metric nằm trong bảng đăng ký | **0** metric phát ra ngoài `eCommerceMetricNames` | `MetricsTests.TC06` (`test/eCommerce.Tests/Observability/MetricsTests.cs:39`) |
| NFR-SHP-002-012 | Không hard-code endpoint/mã hãng | **0** literal URL/mã trạng thái trong code nghiệp vụ | test grep trong CI (`docs/design-doc-guidelines.md:154`) |

**Metric phát ra — 7 metric (⚠️ bắt buộc cập nhật `XC-005` §5.1 và `eCommerceMetricNames.All` — hiện 16 tên, `eCommerceMetrics.cs:81`–`107`; test **không** đếm cứng)**

| Tên metric | Loại | Nhãn (hữu hạn) | Ý nghĩa / ngưỡng | Đã đăng ký? |
|---|---|---|---|---|
| `shipping_webhook_received_total` | Counter | `provider`, `result` (`applied`/`duplicate`/`stale`/`rejected`/`unmatched`/`pending_confirmation`/`payload_conflict`) | số webhook **đã xác thực** theo kết quả xử lý | ✅ 7/7 nhãn: B1 `duplicate`/`payload_conflict`; B2 **sau commit** `applied` (gồm `Unchanged`), `stale`, `pending_confirmation`, `rejected` (`0210`, `0205`, chạm trần E7) (`ShipmentEventProcessor.cs:298-305`, `:474`); `unmatched` — job nhặt lại sau commit (`ShipmentEventRetryJob.cs:199`, `W21-2d`) |
| `shipping_webhook_rejected_total` | Counter | `provider`, `reason` (`ip_not_allowed`/`bad_token`/`too_large`/`malformed`/`not_configured`/`unknown_tenant`) | 🚨 webhook **bị từ chối** — tăng đột biến ⇒ **điều tra tấn công** | ✅ B1 `ShipmentWebhookReceiver` (`W21-2c1`) |
| `shipping_reconcile_failed_total` | Counter | `provider` | số lần gọi API hãng thất bại khi đối soát (gồm "không tìm thấy" và `NotSupported`) | ✅ `W21-2d`: `ShipmentReconciler.cs:134` (`NotSupported`), `:242` (thất bại/không tìm thấy, sau khi UoW xong — **không** phát khi rollback `xmin`) |
| `shipping_reconcile_discrepancy_total` | Counter | `provider`, `kind` (`status_mismatch`/`stuck`/`webhook_only`/`amount_mismatch`/`unmapped_status`/`unmatched_event` — giá trị cuối **giữ chỗ**, v1 không phát vì không ghi `Discrepancy` cho sự kiện không khớp, `D-536` AQ4) | số lệch **MỚI** phát hiện — chỉ đếm khi **chèn** dòng mới, **không** đếm "thấy lại" lệch đang mở (BR-013); phát **sau commit** UoW (`OnCompleted` — rollback ⇒ không đếm) | ✅ B2 qua `ShipmentDiscrepancyWriter` (`W21-2c2`, `ShipmentDiscrepancyWriter.cs:96`, `:127-138`); đối soát + job (`stuck`) qua cùng writer (`W21-2d`) |
| `shipping_webhook_missing_total` | Counter | `provider` | số vận đơn **đối soát phải sửa lại** vì webhook bị mất ⇒ **đo chất lượng webhook của hãng**: đối soát áp `Delivered` **hoặc** `Returned` mà `PendingConfirmStatus` trước đó ≠ đích (gồm `null`); **không** tính chuyển không kết thúc; ≤ 1 lần/vận đơn (`D-546` (5)) | ✅ `W21-2d`: `ShipmentReconciler.cs:429-436`, sau commit |
| `shipping_shipments_stuck` | Gauge | — | số vận đơn ở `ActiveStatuses` **quá hạn** (có `SlaDueAtUtc` ⇒ `< now`; không có ⇒ `(LastProviderEventAtUtc ?? CreatedAtUtc)` cũ hơn `StuckInTransitHours`) — cùng định nghĩa với `Discrepancy(StuckInTransit)` của job; **> 0 liên tục ⇒ cảnh báo** | ✅ `W21-2d`: `ShipmentReconcileJob.cs:143-152` mỗi nhịp (đếm lỗi ⇒ không ghi) |
| `shipping_status_skipped_total` | Counter | `provider`, `from`, `to` (số enum `ShipmentStatus`, hữu hạn ≤ 13) | số lần **chuyển tiến nhiều bước** (§3.2 #16, `D-119`); chỉ quan sát (BR-014); đo chất lượng webhook của hãng | ✅ B2 sau commit khi `SkippedSteps` (`ShipmentEventProcessor.cs:303-304`) |

> ✅ **Nhãn dùng lại đúng tập cho phép** ở `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:190`–`216`
> (`provider`, `reason`, `result`, `kind`, `module`, `from`, `to` — `from`/`to` đã có ở `:207`, `:210`) — **không** thêm nhãn mới ⇒ **không** phải sửa
> `eCommerceMetricTags.Allowed`. 🚨 **Cấm** dùng `shipmentId`/`trackingCode`/`orderId` làm nhãn (`XC-005` BR-009; `Forbidden` `:219`).
>
> ⚠️ **Hệ quả bắt buộc:** thêm 7 metric ⇒ thêm 7 tên vào `eCommerceMetricNames.All` (16 → 23), 7 instrument vào
> `eCommerceMetrics` và 7 ký hiệu vào bảng "có nơi phát" (`MetricEmitterTests` quét **cả hai chiều**), đồng thời sửa `XC-005` §5.1.
> As-built: 7 tên đã vào registry ở `W21-2c1` (N250 — `All` **51 → 58**, không phải 16 → 23 như lúc viết); từ `W21-2d` (`938239a0`) **7/7** có điểm phát, `ChuaCoNoiPhat` **0** tên `shipping_*` (`eCommerceMetrics.cs:430-434`; test `TC25_NFR011_ChuaCoNoiPhat_rong_cho_7_metric_SHP002__…`); `XC-005` §5.1 đã có 7 dòng.

**Log (bắt buộc có `CorrelationId` — `XC-005` §5.2)**

| Sự kiện | Mức log | Trường | Ghi chú |
|---|---|---|---|
| Webhook nhận & áp dụng | `Information` | `CorrelationId`, `Provider`, `TrackingCode`, `FromStatus`, `ToStatus`, `DurationMs` | ⚠️ **cấm** log payload (BR-006) |
| Webhook trùng / cũ | `Information` | như trên + `result` | **không** phải lỗi (D4/D10) |
| Webhook bị từ chối | `Warning` | `CorrelationId`, `Provider`, `SourceIp`, `reason`, `ErrorCode` (+ `BodyLength`, `BodyHash` khi `malformed` — S8) | BR-006: **cấm** log raw payload |
| `tenantCode host` mơ hồ | `Error` | `CorrelationId`, `Provider`, `ErrorCode = 0207` | fail-closed (`D-536` AQ3) |
| Khoá `shipment-create` bận ở B2/B3 | `Information` | `CorrelationId`, `Provider`, `ShipmentId`, tên khoá | kèm `lock_skipped_total{module="shipping"}` — không phải lỗi (`D-536` AQ1) |
| Chuyển trạng thái sai | `Error` | `CorrelationId`, `Provider`, `TrackingCode`, `from`, `to`, `ErrorCode = eCommerce:Shipping:0205` | phải có dấu vết (BR-003) |
| Vận đơn không khớp | `Warning` | `CorrelationId`, `Provider`, `TrackingCode`, `ErrorCode = 0204` | |
| Lệch phát hiện | `Warning` | `CorrelationId`, `Provider`, `ShipmentId`, `kind`, `expected`, `actual` | ⭐ `ShipmentId` **chỉ ở log** — **cấm** làm nhãn metric |
| Job khởi động/dừng/lỗi | `Information`/`Error` | `JobName`, `CorrelationId`, `DurationMs` | ⚠️ **cấm** log mỗi nhịp khi rỗng (`XC-005` BR-004) |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input chính | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01** | Webhook hợp lệ áp dụng được trạng thái | Unit | payload hợp lệ, vận đơn `Created` | `Status = PickedUp`, `ShipmentEvents = Applied`, 1 ETO trong outbox | BR-001, BR-002 |
| **TC-02** | **Gửi trùng 1.000 lần** | **Integration** | cùng `ProviderEventId` × 1.000 (tuần tự **và** song song), trên PostgreSQL thật | **đúng 1** dòng `ShipmentEvents` (999 lần trùng **không** có dòng); **0** đổi trạng thái thêm; **200** mỗi lần — **0** lỗi `25P02`/`500` (bước đọc hash chạy ở UoW mới, §12 B1); metric `duplicate` = 999 | **BR-002**, NFR-002 |
| **TC-03** | Cùng khoá, **khác** `PayloadHash` | **Integration** | cùng `ProviderEventId`, payload sửa, trên PostgreSQL thật | **200** (**0** lỗi `25P02`/`500` — hash dòng gốc đọc ở UoW mới, §12 B1); **không** có dòng mới; dòng gốc (`PayloadHash`, `RawPayloadMasked`) **không** đổi; log `Error` `ErrorCode = eCommerce:Messaging:0001` (kèm hash, **không** payload) + metric `result="payload_conflict"` | BR-002, E8 |
| **TC-04** | 🚨 **Webhook `Delivered` KHÔNG đóng đơn** | **Integration** | webhook `Delivered`, không có đối soát | `Status = OutForDelivery` (giữ nguyên) + `PendingConfirmStatus = Delivered` + dòng sự kiện `PendingConfirmation`; **0** `ShipmentDeliveredEto`; có metric | ⭐ **BR-004** |
| **TC-05** | **Đối soát xác nhận `Delivered`** | **Integration** | webhook `Delivered` → job đối soát hãng trả `Delivered` | `Status = Delivered`, `StatusSource = Reconciliation`, `ConfirmedAtUtc ≠ null`, `ShipmentDeliveredEto` **có** | ⭐ **BR-004** |
| **TC-06** | **`ShipmentEvents` append-only** | **Integration** | thử `UPDATE` payload / `UPDATE` cột bằng chứng (`SourceIp`, `ProviderStatusCode`, `ProviderOccurredAtUtc`) khi `Status = Received` / `UPDATE` dòng `Status ≠ Received` / `DELETE` bản ghi (SQL thô) / `TRUNCATE "ShpShipmentEvents"` / `DanhDau` qua EF lọt sang dòng `Status ≠ Received` hoặc đổi cột payload (S24) | **trigger DB từ chối** ⇒ `23001` mọi ca (§5.2, `D-541` #10); `0` bản ghi bị sửa/xoá; `UPDATE` 5 cột xử lý khi `Status = Received` vẫn chạy được | **BR-005**, NFR-003 |
| **TC-07** | Không lưu/log payload nhạy cảm | Unit (quét) | payload chứa số điện thoại/số tài khoản | `RawPayloadMasked` đã che; **0** log payload thô | **BR-006**, NFR-004 |
| **TC-08** | Tiền COD so qua `Money.Equals` (cùng `Currency`), không `==` trên `decimal` trần | Unit | `Money.Vnd(250000.00m)` vs `Money.Vnd(250000m)`; `Money.Vnd(249999m)` | **bằng nhau** cho cặp đầu; lệch 1 đồng ⇒ **có** `Discrepancy.AmountMismatch`; khác `Currency` ⇒ **không** bằng nhau (`Equals` = `false`, `Money.cs:123`–`127`) | **BR-007** |
| **TC-09** | Chuyển trạng thái **sai** ⇒ **ném lỗi** | Unit | vận đơn `Returned`, webhook `InTransit` | Domain: `ApplyProviderEvent` **ném** `BusinessException` `eCommerce:Shipping:0205`; B2: `ProcessAsync` **không** ném — trả `Outcome = Rejected`, dòng sự kiện `Rejected` (`FailureCode = 0205`) **đã commit** + log `Error` + `Discrepancy(StatusMismatch)` (có ghi vết) | ⭐ **BR-003** |
| **TC-10** | Sự kiện **đến muộn** ⇒ bỏ qua **có ghi vết** | Unit | `ProviderOccurredAtUtc` < mốc đã áp dụng | **không** ném lỗi; `IgnoredStale` + log `Information` + metric | **BR-003**, D10 |
| **TC-11** | Trạng thái **hấp thụ** không đổi được | Unit | `Delivered` → `InTransit` | `0205` + `Discrepancy` | BR-003 |
| **TC-12** | `UPDATE WHERE` **0 dòng** ⇒ **NÉM LỖI**, dòng sự kiện giữ `Received` | **Integration** | 2 luồng cùng chuyển 1 vận đơn (webhook `PickedUp` + `InTransit` đến đồng thời) | **đúng 1** thành công; luồng kia **ném lỗi** `0205` (rollback B2), **không** coi là thành công, dòng của nó **giữ `Received`** (không `Rejected`); job nhặt lại và đọc trạng thái mới: `PickedUp` thắng ⇒ dòng `InTransit` thành `Applied`; `InTransit` thắng (nhảy #16) ⇒ dòng `PickedUp` (có `ProviderOccurredAtUtc` cũ hơn) thành `IgnoredStale`; cả hai ca cuối cùng `Status = InTransit`; lỗi ném ra là `0205` có `InnerException` = lỗi `xmin` gốc (không phải `eCommerce:Messaging:0004` của guard); `AttemptCount` (sau khi tăng) `≥ MaxEventProcessAttempts` ⇒ `Rejected` (`0205`), `ProcessAsync` trả `RejectedExhausted`, không ném | **BR-003**, E7 |
| **TC-13** | IP **ngoài** allowlist ⇒ từ chối | Unit + **Integration** | IP lạ | `0201`; **không** tạo `ShipmentEvents`; metric `{reason="ip_not_allowed"}`; `403` | **BR-001** |
| **TC-14** | `HashToken` sai ⇒ từ chối | Unit | token sai/thiếu | `0202`; metric `{reason="bad_token"}`; `403` | **BR-001** |
| **TC-15** | Kích thước vượt ngưỡng ⇒ `413` | Unit | body > `MaxWebhookBodyBytes` | `0209`; **không** đọc vào bộ nhớ | BR-001 |
| **TC-16** | Hãng **chưa cấu hình** ⇒ **fail-closed** | Unit | không có `HashToken` | `0207`; **không** chấp nhận | **BR-001**, BR-009 |
| **TC-17** | Mã trạng thái **lạ** ⇒ `Discrepancy` | Unit | `ProviderStatusCode = "XYZ"` | `MappedStatus = null` + `Discrepancy.Kind = UnmappedStatusCode`; dòng sự kiện `Status = Rejected`, `FailureCode = 0210` (`D-541` #9, S14); **không** đoán | **NFR-010** |
| **TC-18** | Vận đơn **chưa tồn tại** | **Integration** | webhook cho mã vận đơn lạ | `Unmatched` sau N phút + **cảnh báo**; **200**; **không** xoá bản ghi | A4, BR-010 |
| **TC-19** | **Webhook giả mạo** bị giới hạn tác dụng | **Integration** | webhook `Delivered` **giả** (IP hợp lệ, payload hợp lệ) | **0** đơn được đóng; **0** doanh thu; có `Discrepancy` | ⭐ **BR-004** (mục tiêu an ninh trung tâm) |
| **TC-20** | Job đối soát **bỏ qua nhịp** có log + metric | **Integration** | `SkipIfBusy`, 2 instance — instance thứ hai = **tiến trình ngoài** giữ khoá `ReconcileRun` trên Redis thật (`D-549` (2)); + mức khoá bận ép | **không** ném lỗi; log + `lock_skipped_total{module="shipping"}`. **Giới hạn:** không chứng minh hai Host cùng chạy worker (Host 2 của fixture chỉ có HTTP); giao kèo giữa hai tiến trình = **tên khoá Redis** (NC-82/NC-83) | **BR-013**, `XC-003` BR-010 |
| **TC-21** | Job đối soát **chạy lại cùng kỳ** | **Integration** | chạy 2 lần cùng `runId` | **0** `Discrepancy` nhân đôi | **BR-013** |
| **TC-22** | Cách ly tenant | **Integration** | webhook của tenant A cho mã vận đơn **của B** | **không** chạm dữ liệu B | **BR-011**, NFR-008 |
| **TC-23** | Mọi app service có `[Authorize]` **cấp class**; webhook nằm trong allowlist | Unit (reflection) | quét assembly ShippingHub | `0` vi phạm; **1** `[AllowAnonymous]` **đã khai** | **BR-012** (`XC-004` BR-001/BR-004) |
| **TC-24** | Không hard-code endpoint/mã hãng | Unit (grep) | quét mã nguồn | **0** literal URL/mã trạng thái | **BR-009**, NFR-012 |
| **TC-25** | Metric nằm trong bảng đăng ký | Unit | so với `eCommerceMetricNames.All` | **0** metric ngoài bảng; **0** nhãn cardinality cao | **NFR-011**, `XC-005` BR-008/BR-009 |
| **TC-26** | Log có `CorrelationId` | **Integration** | gửi webhook | **100 %** dòng log có `CorrelationId` | **NFR-006** |
| **TC-27** | Không log `Information` khi job rỗng | **Integration** | hệ thống rỗng 1 nhịp | **< 10** dòng log | **NFR-009**, `XC-005` BR-004 |
| **TC-28** | Sửa tay sang trạng thái **ảnh hưởng tiền** bị chặn | Unit | `OverrideStatusAsync(Delivered)`; `OverrideStatusAsync(Cancelled)` từ `Created` (`D-541` #3, S16) | `eCommerce:Shipping:0206` cả hai; ca `Cancelled`: `Status` giữ `Created`, **0** dòng `manual:*`, **0** ETO | A5, BR-004 |
| **TC-29** | Check constraint `ConfirmedAtUtc` | **Integration** | chèn `Delivered` với `ConfirmedAtUtc = null` **hoặc** với `StatusSource ≠ Reconciliation` (gồm `StatusSource = 4` `Command` có `ConfirmedAtUtc` — S9) bằng SQL thô; thêm ca `Status = 0` (`Created`) với `ShippingFee = NULL` (G3) | **DB chặn** mọi ca (`23514`; ca G3 do `CK_ShpShipments_PhiKhiCoTrangThaiHang`) | ⭐ **BR-004** (hàng rào DB — D2 của `XC-003`) |
| **TC-30** | Webhook bị mất ⇒ đối soát vẫn đóng được đơn | **Integration** | (a) vận đơn `PickedUp`, **không** webhook nào sau đó, job đối soát hãng trả `Delivered`; (b) biến thể `Returning` (chờ `null`), hãng trả `Returned`; (c) `InTransit`, hãng trả `OutForDelivery`; (d) chờ `Delivered`, hãng trả `Delivered` (TC-05) | (a) `Delivered` + `StatusSource = Reconciliation` + `ConfirmedAtUtc ≠ null` + **đúng 1** `ShipmentStatusChangedEto` (`FromStatus = PickedUp`) + `shipping_webhook_missing_total` **+1**; chạy lại ⇒ `NotEligible`, metric vẫn 1; (b) `Returned` + metric **+1**; (c)(d) metric **0** (`D-546` (5)) | BR-004, BR-003, NFR-005 |
| **TC-31** | Quyết định nghiệp vụ **không** phụ thuộc metric | Unit | chạy TC-01 và TC-05 hai lần: (a) metric bình thường · (b) listener tắt / instrument ném lỗi | cùng kết quả DB (`Status`, `ConfirmedAtUtc`, `ShipmentEvents.Status`, outbox); lỗi metric **không** làm hỏng giao dịch | **BR-014** |
| **TC-32** | `ShipmentReturnedEto` không sinh bút toán kho; đối soát `Returned` đưa đơn sang `ReturnConfirmed` | Integration *(vế Sales đã có từ `SAL-006` `W30-2h`: `OrderShipmentReturnedHandler`; `OrderShipmentReturnedTests`, `SalesReturnShipmentHostTests`, đưa sự kiện thẳng vào handler)* | `Returning` + đối soát hãng báo `Returned` | `ToStatus = Returned`, `StatusSource = Reconciliation`; 0 lời gọi `Inventory` từ ShippingHub (quét `using`); Sales: `ReturnConfirmed`, **không** `NhapHangHoan` tới khi kho đếm nhận (`D-08`/`D-39`) | BR-004, §7.1 |
| **TC-33** | Chuyển tiến nhiều bước: đối soát nhảy tới `Delivered` (`D-119`) | **Integration** | vận đơn `InTransit` (không có `OutForDelivery`), job đối soát hãng trả `Delivered` | `Status = Delivered` + `StatusSource = Reconciliation` + `ConfirmedAtUtc ≠ null`; **đúng 1** dòng sự kiện + **đúng 1** `ShipmentStatusChangedEto` (`FromStatus = InTransit`); **0** sự kiện trung gian; metric `shipping_status_skipped_total` | BR-003, BR-004 |
| **TC-34** | Webhook `InTransit` khi vận đơn còn `Created` (`D-119`) | Unit | vận đơn `Created`, webhook `InTransit` | `Status = InTransit`, dòng `Applied` (**không** `Rejected`); log `Warning` (`from`, `to`) | BR-003 |
| **TC-35** | Webhook `Delivered` từ trạng thái xa (`D-119`) | Unit | vận đơn `PickedUp`, webhook `Delivered` | dòng `PendingConfirmation`; `Status` **giữ `PickedUp`**; `PendingConfirmStatus = Delivered`; `ConfirmedAtUtc = null`; **0** `ShipmentDeliveredEto` | BR-003, BR-004 |
| **TC-36** | Đích **không đến được** vẫn NÉM (`D-119`) | Unit (bảng) | `Cancelled` khi `InTransit`; `Returning → Delivered`; `InTransit → PickedUp`; `DeliveryFailed → InTransit`; thêm ca bảng: mọi cặp `(S,T)` của enum so với bảng đến-được sinh từ §3.1 | `eCommerce:Shipping:0205` + `Rejected` (+ `Discrepancy` cho `Cancelled`); kết quả mọi cặp = `Applied`/`PendingConfirmation`/`0205` đúng bảng (sửa một cạnh mà không sửa bảng ⇒ đỏ) | BR-003 |
| **TC-37** | Sales chỉ chuyển `Delivered` qua **một** event | Integration *(chờ consumer Sales)* | `Delivered` đã xác nhận ⇒ phát `ShipmentStatusChangedEto` (`ToStatus = Delivered`) **và** `ShipmentDeliveredEto` | đơn sang `FulfillmentStatus.Delivered` **đúng 1 lần** (bằng `ShipmentDeliveredEto`); consumer của `ShipmentStatusChangedEto` bỏ qua có log; **0** `eCommerce:Order:0001`, **0** thông điệp vào DLQ; tương tự `Returned`/`ReturnConfirmed` | BR-004, §7.1 |
| **TC-38** | `Discrepancy` không nhân đôi qua nhiều kỳ | **Integration** | vận đơn quá hạn (§5.2 `Kind`) mà hãng báo "không đổi", **hoặc** chạm `MaxReconcileAttempts` (lỗi hãng / `NotFound`); job chạy 2 kỳ liên tiếp (`runId` khác nhau) | **1** dòng `ShpDiscrepancies` chưa xử lý, `Kind = StuckInTransit`, `ActualStatus IS NULL`, `ExpectedStatus = Status`; gauge `shipping_shipments_stuck` = số quá hạn trong DB; `LastSeenAtUtc` đổi ở kỳ 2; **1** `ShipmentDiscrepancyFoundEto`; sau `ResolvedAtUtc` đặt, kỳ kế còn lệch ⇒ dòng **mới**; chèn trực tiếp dòng thứ hai cùng `(TenantId, ShipmentId, Kind)` chưa xử lý ⇒ `23505` theo tên `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open`; ca đua (gieo dòng mở **sau** bước đọc, trước bước chèn) ⇒ vẫn **1** dòng, `LastSeenAtUtc` đổi, **0** lỗi `25P02`, **0** ETO thêm; ca **không thấy dòng mở** (gieo dòng **đã xử lý** cùng `(TenantId, ShipmentId, Kind, RunId)` rồi chạy lại cùng `runId`) ⇒ `23505` theo tên `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId`, **0** dòng mới, **0** ETO, dòng đã xử lý **không** đổi, 1 log `Information`, lượt chạy không ném | **BR-013** |
| **TC-42** | Ca đua `Discrepancy` **kèm đổi trạng thái** rollback cả phần trạng thái + outbox (§12 B3) | **Integration** | vận đơn `InTransit`, webhook trước đó báo `Delivered` (`PendingConfirmation`); job đối soát hãng trả `Returning` (lệch A3 ⇒ chèn `Discrepancy` + đổi trạng thái); gieo dòng mở cùng `(TenantId, ShipmentId, Kind)` **sau** bước đọc, trước bước chèn; chạy kỳ 2 | kỳ 1: `Status` **không** đổi, **0** `ShipmentStatusChangedEto` trong outbox, **1** dòng mở với `LastSeenAtUtc` đổi, **0** `25P02`, lượt chạy đi tiếp vận đơn kế; kỳ 2: `Status = Returning` áp được, **đúng 1** `ShipmentStatusChangedEto`, **0** `ShipmentDiscrepancyFoundEto` thêm | **BR-013**, BR-003 |
| **TC-43** | Cờ `ShippingHub:Workers:Enabled` với worker `SHP-002` (`D-534`, khuôn `LoyaltyWorkersTests.BR023_Workers_*` — `LoyaltyWorkersTests.cs:739`, `:786`, `:794`; `qa` `W21-4`) | Unit | (a) options mặc định + bind section `ShippingHub:Workers`; (b) cờ `false`/không khai; (c) cờ `true` | (a) `Enabled = false`; (b) **0** worker ShippingHub đăng ký + **đúng 1** log `Warning`; (c) đăng ký **cả** job đối soát **và** job nhặt lại `Received` (cùng `ShipmentSubmitRetryWorker`); negative control: bỏ nhánh `if` ⇒ ca (b) đỏ | NFR-005, BR-013, BR-010 |
| **TC-39** | `ReconcileAttemptCount` = thất bại liên tiếp | Unit | gọi hãng: thất bại × 3 rồi thành công; thất bại × `MaxReconcileAttempts` | sau thành công `= 0`; chạm trần ⇒ job **bỏ qua** vận đơn, **đúng 1** `Discrepancy` `Kind = StuckInTransit`, `ActualStatus IS NULL` (`D-546` (2)), outcome `CarrierFailed` + log `Warning`; `TriggerReconcileAsync` thành công ⇒ `= 0` và job chọn lại được | NFR-005, §12 |
| **TC-40** | Redis chết: nhận được, xử lý dừng, hồi phục | **Integration** | tắt Redis, gửi webhook hợp lệ; bật lại Redis | `200`; dòng `Received` (B1 bền vững); **0** thay đổi `Shipment`; job nhặt lại log `Warning` số dòng tồn **dù không giành được khoá job** (log trước bước giành khoá, §8.2 #7); sau khi Redis về ⇒ dòng `Applied` | BR-010, NFR-005 |
| **TC-41** | Migration `SHP-002` **không** backfill trạng thái (§11) — `TC41_migration_SHP002_khong_backfill_Status__0_dong_Delivered_Returned__CHECK_BR004_giu` | **Integration** | DB đã áp `20261213021124_Added_ShippingHub_CarriersAndShipments`, có vận đơn `SHP-001` ở đủ 5 trạng thái `Draft`/`Submitting`/`SubmitFailed`/`Created`/`Cancelled` (`StatusSource = Command`) và đơn Sales tương ứng đã giao; áp migration `SHP-002`; thêm ca SQL thô `UPDATE "ShpShipments" SET "Status" = 7, "StatusSource" = 3` trên dòng `Created` (đã có phí — để chỉ CHECK BR-004 vi phạm) | `(Id, Status, StatusSource, ConfirmedAtUtc, PendingConfirmStatus)` mọi dòng **không đổi** trước/sau migration; **0** dòng `Status ∈ {7, 8}`; migration không lỗi; ca SQL thô ⇒ `23514` `CK_ShpShipments_BR004` | **BR-004**, §11 |
| **TC-44** | B2: vận đơn `Created` + khoá `shipment-create` bận ⇒ giữ `Received`, **không** tăng đếm (`D-536` AQ1-i; `qa` `W21-2c`/`W21-4`) | Unit | giữ sẵn khoá `ShippingHubLockKeys.ShipmentCreate(t, o)` (hoặc lock giả trả `null`); `ProcessAsync` sự kiện `PickedUp` của vận đơn `Created`; rồi nhả khoá, chạy lại | lần 1: dòng **giữ `Received`**, `AttemptCount` **không** đổi, `Shipment` không đổi, **0** ETO, **0** bản ghi guard, `lock_skipped_total{module="shipping"}` +1, log `Information`; lần 2: `Applied`, `Status = PickedUp`. Negative control: bỏ nhánh khoá ⇒ ca này đỏ | **BR-010**, BR-003, BR-014 |
| **TC-45** | B3: vận đơn `Created` + khoá `shipment-create` bận ⇒ bỏ vận đơn ở nhịp (`D-536` AQ1-ii) | Unit | giữ khoá như TC-44; reader giả trả `PickedUp`; chạy `ShipmentReconciler` qua job **và** `TriggerReconcileAsync` | `ReconcileAttemptCount` **không** đổi, `LastReconciledAtUtc` không đổi, **0** dòng sự kiện đối soát, **0** ETO, `lock_skipped_total{module="shipping"}` +1; vận đơn kế trong lô vẫn được xử lý; đường tay trả `Outcome = Busy`, **0** bản ghi guard, **0** gọi hãng (`D-540`, S22) | **BR-013**, NFR-007 |
| **TC-46** | Sửa tay vận đơn `Created` khi khoá `shipment-create` bận ⇒ `Lock:0001` (`D-536` AQ1-iii) | Unit | giữ khoá `ShipmentCreate(t, o)`; `OverrideStatusAsync(PickedUp, reason)` với `LockWaitSeconds` nhỏ | NÉM `eCommerce:Lock:0001` (409); `Status` vẫn `Created`; **0** dòng `manual:*`; **0** ETO; lock giả ghi thứ tự xin khoá `ShipmentOverride` → `ShipmentCreate` | **BR-002**, A5, NFR-007 |
| **TC-47** | Chỉ khoá khi `Created`: vận đơn `PickedUp` + khoá bận vẫn áp (`D-536` AQ1-iv) | Unit | vận đơn `PickedUp`, giữ khoá `ShipmentCreate(t, o)`; webhook `InTransit` | dòng `Applied`, `Status = InTransit`; lock giả ghi **0** lần xin `shipment-create` | **BR-003**, BR-010 |
| **TC-48** | Phân loại 4 ETO + DTO sự kiện (`D-536` AQ2, `D-537` (1)) | Unit (reflection) | quét `eCommerce.ShippingHub.Events` + `ShipmentEventDto` | (a) `ShipmentStatusChangedEto`, `ShipmentDeliveredEto`, `ShipmentReturnedEto`, `ShipmentDiscrepancyFoundEto` **đều** gắn `INotificationEvent`; mỗi thuộc tính có cột nguồn trong bảng ánh xạ (`ShpShipments`/`ShpShipmentEvents`/`ShpDiscrepancies`); danh sách ngoại lệ = **đúng** {`FromStatus`} trên 3 ETO trạng thái; thêm thuộc tính giả không cột ⇒ đỏ; `ShipmentReturnedEto` **không** có `CodAmount`; `EventCoveragePhanLoaiTests` không đổi. (b) `ShipmentEventDto` có đủ 6 trường bắt buộc §6.1, **không** có `RawPayloadMasked`/`SourceIp` | **BR-006**, BR-004, §7.1 |
| **TC-49** | Resolver `tenantCode` — 3 ca `host` (`D-536` AQ3) | Unit | `IWebhookTenantResolver` với `ITenantStore` giả | (a) `host` và `HOST` (không có tenant tên `host`) ⇒ `TenantId = null`, chấp nhận; (b) `ITenantStore` có tenant tên `host` ⇒ `0207` (404, `unknown_tenant`) + **1** log `Error`, **0** dòng `ShipmentEvents`; (c) mã lạ / tenant tắt ⇒ `0207` | **BR-011**, BR-001 |
| **TC-50** | Sự kiện không khớp ⇒ `Unmatched`, **0** `Discrepancy` (`D-536` AQ4) | Unit | dòng `Received` có mã vận đơn lạ: (a) chưa quá `UnmatchedEventWarnMinutes`; (b) quá tuổi; chạy job nhặt lại | (a) giữ `Received`, `AttemptCount` không đổi; (b) `Status = Unmatched`, `FailureCode = 0204`, log `Warning`, `result="unmatched"`, **0** dòng `ShpDiscrepancies`, dòng **không** bị xoá; enum `ShipmentDiscrepancyKind.UnmatchedEvent = 5` đích danh | **BR-010**, A4 |
| **TC-51** | Payload sai định dạng: 0 dòng, log không payload (SRS-delta S8) | Unit | verifier giả `ParseAsync` thiếu `ProviderTrackingCode`; body chứa số điện thoại | `0203`, `HttpStatus = 400`, **0** dòng `ShipmentEvents`; log `Warning` có độ dài body + hash, **0** chuỗi con của body; metric `{reason="malformed"}` | **BR-006**, BR-001 |
| **TC-52** | Ánh xạ mã: khung hiệu lực theo ngày UTC + dòng dùng chung (SRS-delta S11) | Unit | dòng dùng chung (`TenantId NULL`) `EffectiveFrom = 2026-12-15`; dòng tenant cùng mã khác `InternalStatus`; sự kiện `atUtc = 2026-12-14T23:30Z` và `2026-12-15T00:10Z` | đang ở tenant: dòng tenant thắng; xoá dòng tenant ⇒ đọc được dòng dùng chung (qua `Change(null)`); `23:30Z` ngày 14 ⇒ dòng dùng chung **chưa** hiệu lực ⇒ `MappedStatus = null` + `Discrepancy(UnmappedStatusCode)`; `00:10Z` ngày 15 ⇒ có hiệu lực | **BR-009**, NFR-010 |
| **TC-53** | Khoá guard đối soát có tenant + `RunId` đường tay (SRS-delta S10) + chống trùng đường tay (`D-540` ⑥, S23) | Unit | (a) hai tenant cùng hãng cùng kỳ `runId`; (b) `TriggerReconcileAsync` lúc `2026-12-14T08:05Z`; (c) bấm hai lần cùng phút cùng vận đơn; (d) hai vận đơn cùng phút; (e) chèn sẵn dòng `reconcile:man:…` rồi gọi (guard giả rỗng); (f) `TriggerReconcileAsync` trên vận đơn `Draft`/`Submitting`/`SubmitFailed` (mã hãng `null`); (g) `TriggerReconcileAsync` trên vận đơn `Delivered`/`Returned`/`Cancelled` | (a) khoá guard của hai tenant **khác** nhau (`{tenant\|host}:{runId}`), cả hai chạy; (b) `RunId` đường tay = `man:202612140805` (≤ 40), lệch ghi ra mang đúng `RunId` đó; (c) lần 2 `IsReplay = true`, **0** gọi hãng lần 2, **0** dòng sự kiện mới; (d) cả hai đối soát thật; (e) `Unchanged` + `IsReplay = true`, không `500`; (f) `Outcome = NotEligible`, `RunId = null`, `IsReplay = false` (bấm 2 lần cùng phút ⇒ cả hai `false`), `FailureCode = null`, `Status`/`PendingConfirmStatus` = hiện có, **0** bản ghi guard, **0** lần xin khoá `shipment-create`, reader giả **0** lần gọi, `ReconcileAttemptCount`/`LastReconciledAtUtc` giữ, 0 dòng sự kiện/ETO (S25, đường 1b); (g) cùng kỳ vọng (f); `NotEligible` **muộn** (§6.1, vận đơn về hấp thụ sau 1b): lần đầu **có** bản ghi guard, `IsReplay = false`, 0 ghi, đếm giữ; bấm lại cùng phút khi vận đơn **vẫn** hấp thụ ⇒ bước 1b trả `NotEligible` **mới**, `IsReplay = false` (0 khoá, 0 guard mới, 0 gọi hãng) — **không** phải bản phát lại. Đỏ khi bỏ 1b hoặc dời 1b ra sau guard: tín hiệu đỏ = số bản ghi guard `shipping:reconcile-manual:*` ≠ 0 và lần bấm 2 `IsReplay = true`; "reader 0 lần gọi" **không** đổi màu vì reconciler tự kiểm vị từ (`ShipmentReconciler.cs:116-123`) (negative control arch §7 `W21-2e`) | **BR-013**, BR-002 |
| **TC-54** | Cờ `IsConfirmedByCarrier` chặn xác nhận ở đối soát (`D-550`) | Unit + **Integration** | (a) vận đơn `OutForDelivery`, dòng ánh xạ mã → `Delivered` cờ `false`, đối soát (job **và** `TriggerReconcileAsync`); (b) như (a) cờ `true`; (c) `Returning` + mã → `Returned` cờ `false` / `true`; (d) webhook `Delivered` với dòng ánh xạ cờ `true` | (a) `Status` giữ `OutForDelivery`, `PendingConfirmStatus = Delivered`, `ConfirmedAtUtc = null`, `StatusSource` không đổi, **0** `ShipmentDeliveredEto`, dòng `reconcile:*` `PendingConfirmation` + `MappedStatus = Delivered`, **1** log `Warning`, outcome `Unchanged`; (b) `Delivered` + `Reconciliation` + `ConfirmedAtUtc ≠ null` + **1** `ShipmentDeliveredEto`; (c) như (a)/(b) với `Returned`/`ShipmentReturnedEto`; (d) vẫn `PendingConfirmation` (webhook không đọc cờ). Negative control: bỏ điều kiện cờ ở reconciler ⇒ (a)(c) đỏ | ⭐ **BR-004**, BR-009 |
| **TC-55** | Đối soát xác nhận đích kết thúc không bị #14 chặn (`D-551` C2) | Unit (`ShippingHubApplyProviderEventTests`) + **Integration** (reconciler) | webhook `OutForDelivery` mốc 10:05 đã áp; (a) đối soát `Delivered` mốc 10:00 (cờ `true`); (b) biến thể `Returning` (webhook mốc 10:05) + đối soát `Returned` mốc 10:00; (c) webhook `Delivered` mốc 10:00 sau 10:05; (d) đối soát `Delivered` mốc 10:00 với cờ `false` (`Pull`); (e) đối soát đích **không** kết thúc (`Returning`) mốc 10:00; (f) vận đơn đã hấp thụ `Delivered` (mốc 10:05), đối soát `Returned` mốc 10:00 | (a) `Applied`, `ConfirmedAtUtc ≠ null`, Integration 0 → **1** `ShipmentDeliveredEto`, `LastProviderEventAtUtc` giữ 10:05; (b) như (a) với `Returned`; (c) `IgnoredStale` (không nới #14 cho webhook); (d) `IgnoredStale`; (e) `IgnoredStale`; (f) ngoại lệ **không** áp cho vận đơn hấp thụ (điều kiện `!IsAbsorbing`, `D-543` Q2 giữ) ⇒ `IgnoredStale`, `Status` giữ `Delivered`. Negative control: bỏ ngoại lệ #14 ⇒ (a)(b) đỏ | ⭐ **BR-004**, BR-003 |
| **TC-56** | Kẹp mốc tương lai + `Kind = Local` ⇒ ném (`D-551` A2) | Unit + **Integration** | (a) sự kiện `ProviderOccurredAtUtc = ReceivedAtUtc + 7 h` (`Applied`), rồi sự kiện thật mốc `ReceivedAtUtc` đầu + 1 phút; (b) `providerOccurredAtUtc`/`receivedAtUtc`/`nowUtc` lần lượt `Kind = Local`; (c) sự kiện `ProviderOccurredAtUtc = ReceivedAtUtc + 6 phút` | (a) `LastProviderEventAtUtc` = `ReceivedAtUtc` (đã kẹp); sự kiện thứ hai `Applied` (không `IgnoredStale`); cột `ShpShipmentEvents.ProviderOccurredAtUtc` của dòng đầu = giá trị hãng nguyên văn; (b) `ArgumentException` cả ba, 0 trường đổi; (c) **1** log `Warning` ở bên gọi (B2 và đối soát), 0 metric mới. Negative control: bỏ kẹp ⇒ (a) đỏ | **BR-003**, BR-005 |
| **TC-57** | Masker duyệt cây JSON, regex dự phòng (`D-552` A1) | Unit (`ShippingHubWebhookMaskerTests`) | (a) thân `{"to_address":{"street":"12 Lê Lợi","ward":"Bến Nghé"},"names":["Nguyễn Văn A"],"receiver":{"name":"…","phone":"…"}}` kèm `ProviderEventId`/mã vận đơn/mã trạng thái; (b) thân form `phone=0912345678&status=5`; (c) JSON hỏng (`{"phone":"0912345678"`) | (a) không còn "Lê Lợi"/"Nguyễn Văn A"/SĐT; kết quả `JsonNode.Parse` được; `ParseAsync(Masker.Apply(x))` (verifier giả) trả cùng `ProviderEventId`/`ProviderTrackingCode`/`ProviderStatusCode`/`ProviderOccurredAtUtc` như `ParseAsync(x)` (§6.1, `D-545` Q12); (b)(c) che qua regex, **không** ném. (d) ca lý thuyết khoá `names`/`fullNames`/`receiver_names` mang mảng chuỗi tên ⇒ không còn tên, JSON hợp lệ (`D-553`). Negative control: bỏ nhánh duyệt cây ⇒ (a) đỏ; bỏ hậu tố `s?` của `names?` ⇒ (a) đỏ (`D-553`, tách khỏi NC trên) | **BR-006**, NFR-004 |
| **TC-58** | Ghi mốc giao (`D-567`) | Unit (domain, dựng ETO bằng `ShipmentEtoFactory`) + **Integration** (log của reconciler) | `ReceivedAtUtc` = `nowUtc` như `ShipmentReconciler.cs:389`, trừ (i); (a) đối soát `Delivered` mốc hãng trước lúc nhận, sau `CreatedAtUtc`; (b) mốc hãng trống; (c) mốc hãng ở tương lai; (d) mốc < `CreatedAtUtc`; (e) `Returned`; (f) webhook hoặc `Pull` `Delivered`; (g) `ConfirmFromReconciliation(Delivered)`; (h) webhook `OutForDelivery` mốc 10:05 đã áp, rồi đối soát `Delivered` mốc 10:00 (`D-551` C2); (i) gọi thẳng domain, mốc hãng trống, `receivedAtUtc` sau `nowUtc` 1 phút | (a) = mốc hãng; (b)(c)(g) = `ConfirmedAtUtc`; (d) `NULL` + 1 `Warning` ở reconciler; (e)(f) `NULL`; (h) mốc giao = 10:00, `LastProviderEventAtUtc` giữ 10:05; (i) = `nowUtc` = `ConfirmedAtUtc`; (a)–(d), (g)–(i): `ShipmentDeliveredEto.DeliveredAtUtc = ConfirmedAtUtc`; (e)(f): **0** `ShipmentDeliveredEto`. Negative control: lấy `LastProviderEventAtUtc` làm mốc giao ⇒ (h) đỏ; bỏ kẹp với `nowUtc` ⇒ (i) đỏ | §8.1 #13, BR-004 |
| **TC-59** | Cổng đọc mốc giao + CHECK | **Integration** | vận đơn khớp cửa sổ theo mốc giao, theo xác nhận, theo cả hai; dòng `NULL`; `Returned`; hai tenant; hai trang; `GetByOrderIdsAsync` với đơn đã giao, đơn chưa giao và đơn có hai vận đơn đã giao; đầu vào sai (`Kind` ≠ `Utc`, `FromUtc` ≥ `ToUtc`, con trỏ lẻ cặp, `PageSize` ngoài 1..1000, danh sách đơn rỗng, 1001 đơn, có `OrderId` trùng); SQL thô: (i) mốc > `ConfirmedAtUtc`, (ii) mốc trên vận đơn không `Delivered` | mỗi vận đơn đúng một lần; `NULL` trả `ConfirmedAtUtc`; `Returned`, tenant khác và đơn chưa giao vắng mặt; đơn có hai vận đơn ⇒ trả cả hai; mỗi đầu vào sai ⇒ `ArgumentException` (hoặc lớp con), 0 truy vấn; SQL thô (i)(ii) ⇒ `23514` | §7.4, §8.1 #13 |

> 📌 **Dựng dữ liệu theo `D-550` (3):** mọi ca cần đối soát **xác nhận** `Delivered`/`Returned` (TC-05, TC-30 (a)(b)(d), TC-32, TC-33, TC-37, TC-31 (phần TC-05), `D546_*`, `ShippingHubW212dHostTests`) đặt dòng ánh xạ cờ `IsConfirmedByCarrier = true` (+ người duyệt theo ctor) ở phần **arrange** — **không** nới assert; lý do từng ca ghi ở testplan.

> 📌 **Phủ as-built `W21-2d`** (`938239a0`, N253; chi tiết + NC-43…NC-54 ở [`SHP-002-testplan.md`](../../tests/SHP-002-testplan.md) mục `W21-2d`). Tầng Integration = Host ABP + PostgreSQL 17 + Redis 7 thật (`ShippingHubW212dHostTests.cs`), Unit = `ShippingHubW212dDomainTests.cs` (+ `ShippingHubWebhookB1Tests.cs` cho TC-25). Một số TC ghi "Unit" ở bảng trên được phủ ở tầng **Integration** (TC-39, TC-50 — chặt hơn; TC-20 đã đổi cột Tầng sang Integration ở v0.4.18, `D-549` (2)).
>
> | TC | Ca (rút gọn) | Tầng |
> |---|---|---|
> | TC-05 | `TC05_BR004_cho_Delivered_hang_Delivered__…` | Integration |
> | TC-08 (đường đối soát) | `TC08_BR007_COD_so_qua_Money_Equals_…` (5 bộ dữ liệu) | Integration |
> | TC-19 | `TC19_D546_6_webhook_gia_Delivered_hang_OutForDelivery__…` + `D546_6_…` (3) | Integration |
> | TC-20 (mức khoá bận ép), TC-53 (a) | `TC20_TC53a_khoa_ReconcileRun_ban__…` · `Job_Created_khoa_shipment_create_ban__…` | Integration |
> | TC-21, TC-53 (e) | `TC21_TC53e_cung_runId_hai_lan__…` · `TC53e_23505_khac_ten_index__…` · `TC21_job_cung_ky_chay_lai__…` | Integration |
> | TC-25 | `TC25_NFR011_ChuaCoNoiPhat_rong_cho_7_metric_SHP002__…` | Unit |
> | TC-30 (a)(b)(c) | `TC30_BR005_PickedUp_…` · `TC30_BR005_Returning_khong_webhook_hang_Returned__…` · `D546_5_InTransit_hang_OutForDelivery__…` | Integration |
> | TC-33 | `TC33_InTransit_nhay_toi_Delivered__…` | Integration |
> | TC-38, TC-39 (phần job) | `TC38_cham_MaxReconcileAttempts__…` · `TC38_job_Unchanged_va_qua_han__…` · `RecordReconcile*` (Unit) | Integration + Unit |
> | TC-40 (mức khoá bận) | `TC40_dong_Received_ton__…` · `Retry_dong_Received_moi_…` | Integration |
> | TC-42 (B3) | `TC42_B3_ca_dua_23505_UX_Open__…` | Integration |
> | TC-43 | `D534_ShippingHubWorkersOptions__…` · `TC43_D534_…` (3) | Unit |
> | TC-50 | `TC50a_…` · `TC50b_…` · `Retry_loi_mot_dong__…` | Integration |
> | ✅ TC-38/TC-39 nhánh thất bại khi hấp thụ giữa chừng (`D-547`, Q14; `W21-2e`, N255) — reader giả đưa vận đơn sang `Delivered` (UoW riêng) trong lúc `GetStatusAsync` rồi trả `Failure`/`NotFound`, đếm đặt sẵn `MaxReconcileAttempts − 1` ⇒ `CarrierFailed`, `FailureCode` đã che, `Status = Delivered`, đếm + `FailureReason` giữ, 0 `StuckInTransit`, `shipping_reconcile_failed_total` +1. ✅ negative control bỏ `if (shipment.CoTheDoiSoat())` (`ShipmentReconciler.cs:217`) = NC-78 (N257) | `Q14_CarrierFailed_HapThuGiuaChung_D547__dem_va_FailureReason_giu_0_StuckInTransit_failed_total_1` (Theory 2 hàng, `ShippingHubW212eHostTests.cs`) | Integration |
> | TC-53 (f)(g) — **chỉ phần vị từ** (mức reconciler/Domain, không guard/khoá; ca reconciler chỉ chạy `Draft`/`SubmitFailed`/`Delivered`) | `S25_NotEligible_…` · `IsReconcileEligible_S25__…` | Integration + Unit |
>
> **Đã phủ ở N255 (`W21-2e`, code `d6b6d55a`; chi tiết + NC-55…NC-67 ở [`SHP-002-testplan.md`](../../tests/SHP-002-testplan.md) mục `W21-2e`).** Tệp: **HostT** = `test/eCommerce.IntegrationTests/ShippingHubW212eHostTests.cs`, **DbT** = `test/eCommerce.IntegrationTests/ShippingHubW212eDbTests.cs`, **UT** = `test/eCommerce.Tests/ShippingHub/ShippingHubW212eTests.cs`, **AdmT** = `test/eCommerce.Tests/ShippingHub/ShippingHubW212eAdminServiceTests.cs`.
>
> | TC | Ca (rút gọn) | NC |
> |---|---|---|
> | TC-31 đường tay (gồm listener metric ném lỗi) | `TC31_BR014_duong_tay__diem_phat_webhook_missing_SAU_commit__…` · `TC31_BR014_duong_tay__listener_metric_nem_loi__Applied_DB_ETO_nhu_cu` · `TC31_S19_duong_tay_Created_khoa_ban__Busy_…` · `TC31_BR014_S19_duong_tay_Created_khoa_ban__listener_nem_loi_van_Busy_khong_500` · `TC53_TC31_xmin_lech_qua_duong_tay__…` (HostT) | — |
> | TC-53 (a)(b)(e) mức app service | `TC53_a_…` · `TC53_b_khoa_guard_theo_hang_tenant_van_don_RunId__man_202612140805_…` (UT) · `TC53e_co_san_dong_so_reconcile_man__…` (HostT) | — |
> | TC-53 (c)(d) | `TC53c_BR002_bam_hai_lan_cung_phut__lan_2_IsReplay_…` (HostT) · `TC53_cd_cung_van_don_cung_phut_cung_khoa__khac_phut_khac_khoa__hai_van_don_cung_phut_hai_khoa_khac` (UT — (d) ở mức tên khoá) | NC-56 (`IsReplay`), NC-57 (`DangXuLy` ⇒ `Busy`) |
> | TC-53 (f)(g) mức app service (đủ 6 trạng thái, 0 bản ghi guard, 1b **trước** guard) | `TC53_fg_S25_1b_6_trang_thai_khong_hoat_dong__NotEligible_0_khoa_0_guard_0_reader_…` · `TC53_fg_S25_1b_ma_hang_rong_o_trang_thai_hoat_dong__…` · `TC53_fg_S25_bam_hai_lan_cung_phut_tren_van_don_NotEligible__ca_hai_IsReplay_false_…` · `TC53_fg_khong_thay_van_don__…` (UT) | NC-55 (bỏ 1b) |
> | TC-39 phần `TriggerReconcileAsync` | `TC39_duong_tay__cham_tran_job_bo_qua__tay_thanh_cong_dem_0_job_chon_lai__that_bai_x3_dung_1_StuckInTransit` (HostT) | — |
> | `D-548` (2)(5) Resolve, (3) 2 chặn `400`, (4) audit, ⑥ retry `23505` | như §12 3 dòng `D-548` + `D548_6_2_…`, `D548_6_3_Upsert_dua_…` (DbT) | NC-58, NC-59, NC-63, NC-64, NC-65, NC-67 |
>
> **Đã phủ ở N257 (`W21-4`, 0 sửa code sản phẩm; chi tiết + NC-68…NC-85 ở [`SHP-002-testplan.md`](../../tests/SHP-002-testplan.md) mục `W21-4` + mục N257 `D-549`).** **HostD** = `test/eCommerce.IntegrationTests/ShippingHubW212dHostTests.cs`; HostT như trên.
>
> | Khe / TC | Ca (rút gọn) | NC |
> |---|---|---|
> | ✅ Q14 (`D-547` (4)) — NC bỏ `if (shipment.CoTheDoiSoat())` | ca `Q14_…` sẵn có (N255) | NC-78 |
> | ✅ TC-53 (d) — `shipmentId` trong value khoá guard, guard **thật** | `TC53d_hai_van_don_cung_hang_cung_phut__guard_that__…` (HostT) + `TC53_b_…`/`TC53_cd_…` (UT) | NC-79 (Integration), NC-79b (Unit) |
> | ✅ `NotEligible` muộn ở đường tay (§6.1) | `S25_NotEligible_muon_duong_tay__…` (Theory 2 hàng `truoc_doc_anh`, `sau_goi_hang`; HostT) — bấm lại khi vẫn hấp thụ ⇒ 1b `NotEligible` mới, `IsReplay = false` | NC-80 (`ShipmentReconciler.cs:316`), NC-81 (`:117`) |
> | ✅ TC-20 "2 instance" (`D-549` (2)) — giới hạn ghi ở hàng TC-20 | `TC20_hai_instance__khoa_ReconcileRun_do_TIEN_TRINH_KHAC_giu_…` (HostD, `redis-cli` ngoài tiến trình) | NC-82 (khoá bỏ tenant), NC-83 (bỏ `SkipIfBusy`) |
> | ✅ TC-40 nhánh "Redis **mất kết nối**" ⇒ `TryAcquireAsync` NÉM (khác "khoá bận ⇒ `null`"; `D-549` (1a)) | `TC40_Redis_mat_ket_noi__webhook_200_Received_ben_vung_…` · `TC40_Redis_mat_ket_noi_giua_chung__khoa_shipment_create_NEM_…` (HostD; decorator `IAbpDistributedLock` thật chỉ trong test). Giới hạn: `200` đo ở `ShipmentWebhookReceiver.ReceiveAsync`, không qua socket HTTP | NC-84 (`ShipmentEventRetryJob.cs:118`), NC-85 (`:159`) |
> | ✅ Render FE timeline + nhãn nguồn (§10, `D-537`) | `apps/admin-web/test/shp002-w21-4.test.ts` (15 ca) | NC-68…NC-77 |
>
> **Còn mở (chủ `qa`; `reviewBefore = release` — **chặn release `SHP-002`**, **không** chặn F5 REV / `dong-wp` WP-21; `D-549` (1b)):** ⬜ (1) TC-27 — cần fixture PostgreSQL **cô lập** (database riêng) để có nhịp rỗng thật; DB dùng chung luôn có vận đơn đủ điều kiện. ⬜ (2) TC-40 mức **dừng/bật container Redis thật** — cần fixture Redis riêng (dừng container dùng chung làm hỏng ca song song); ca tiêm lỗi N257 đã phủ đường code, còn thiếu độ thật mức mạng (timeout/kết nối lại). Mốc: trước release `SHP-002`, hoặc hàng test hạ tầng đầu tiên của chuỗi kế tiếp có fixture cô lập. ⬜ (3) **Chặn đầu hàng job nhặt lại** (nợ `D-552` B1, §6.3) — **chủ `be`** (không phải `qa`); hạn = WP đăng ký verifier thật đầu tiên **hoặc** mở controller webhook (cái nào trước); **chặn G5** WP đó + **chặn release** (cổng release đỏ khi `D-552` còn "Đang chờ"). Ca bắt buộc: "201 dòng `DeferredNoShipment` cũ + 1 dòng khớp ⇒ dòng khớp `Applied` trong **một** nhịp" + negative control (về một trang ⇒ đỏ); `rev` WP đó kiểm.

### 14.2 Fixture skeleton (xUnit)

```csharp
public class ShipmentWebhookTests
{
    // TC-13/TC-14/TC-16 — xác thực 4 lớp (BR-001). Chạy được KHÔNG cần DB.
    [Theory]
    [InlineData("203.0.113.9",  "ok",         "eCommerce:Shipping:0201")] // IP ngoài allowlist
    [InlineData("198.51.100.7", "sai-token",  "eCommerce:Shipping:0202")]
    [InlineData("198.51.100.7", null,         "eCommerce:Shipping:0202")] // thiếu token
    public async Task TC13_TC14_tu_choi_webhook_khong_hop_le(string ip, string? token, string mongDoi)
    {
        var sut = TaoVerifier(allowlist: ["198.51.100.7/32"], hashToken: "ok");

        var kq = await sut.VerifyAsync(new WebhookVerificationContext(
            RawBody: "{}", SourceIp: ip, HashToken: token, TenantCode: "TENANT-A",
            Headers: new Dictionary<string, string>()));

        Assert.False(kq.Accepted);
        Assert.Equal(mongDoi, kq.FailureCode);
    }

    // TC-09 — guard trạng thái PHẢI NÉM LỖI (BR-003), KHÔNG được im lặng.
    [Fact]
    public void TC09_chuyen_trang_thai_nguoc_chieu_thi_nem_0205()
    {
        var shipment = TaoVanDon(ShipmentStatus.Returned);

        var ex = Assert.Throws<BusinessException>(() =>
            shipment.ApplyProviderEvent(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook));

        Assert.Equal("eCommerce:Shipping:0205", ex.Code);
    }

    // TC-04 — ⭐ mục tiêu an ninh trung tâm: webhook một mình KHÔNG đóng được đơn (BR-004).
    [Fact]
    public void TC04_webhook_delivered_khong_du_de_xac_nhan_giao_hang()
    {
        var shipment = TaoVanDon(ShipmentStatus.OutForDelivery);

        var daAp = shipment.ApplyProviderEvent(ShipmentStatus.Delivered, ShipmentStatusSource.Webhook);

        Assert.True(daAp);                                          // đã ghi nhận sự kiện
        Assert.Null(shipment.ConfirmedAtUtc);                       // NHƯNG chưa xác nhận
        Assert.False(shipment.IsDeliveryConfirmed);                 // ⇒ chưa được lập chứng từ

        // Chỉ đối soát mới xác nhận được:
        shipment.ConfirmFromReconciliation(ShipmentStatus.Delivered, ThoiDiem);
        Assert.NotNull(shipment.ConfirmedAtUtc);
    }

    // TC-08 — tiền so qua Money.Equals cùng Currency, CẤM dùng == trên decimal trần (BR-007).
    [Fact]
    public void TC08_so_tien_cod_qua_money_equals()
    {
        // `Money.Vnd(...)` — shared/eCommerce.Kernel/Money/Money.cs:39 (không có `Money.Of`/`ToMinorUnits()`).
        var cuaTa   = Money.Vnd(250000.00m);
        var cuaHang = Money.Vnd(250000m);

        Assert.Equal(cuaTa, cuaHang);
        // Lệch 1 đồng ⇒ PHẢI sinh Discrepancy, không được coi là khớp.
        Assert.NotEqual(cuaTa, Money.Vnd(249999m));
    }
}
```

> 📌 **Môi trường Integration (as-built):** từ `W21-2b` (N249) các ca **Integration** chạy trên PostgreSQL thật (Testcontainers);
> từ `W21-2d` thêm Host ABP + PostgreSQL 17 + Redis 7 thật (integration 285 → 330). Phủ từng TC + số đo: ghi chú phủ §14.1 và
> [`SHP-002-testplan.md`](../../tests/SHP-002-testplan.md); TC Integration còn thiếu: dòng "Chưa phủ" §14.1.
> *Lịch sử (≤ v0.4.12, kế thừa `XC-006` §14.5): "máy dev không có PostgreSQL/Docker ⇒ Integration chưa chạy được" — không còn đúng.*

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] 59 test case pass (TC-58/TC-59 làm ở `W32-2`), phủ **hết 14 BR** và **12 NFR** (NFR-001…012, §1); TC-44…TC-50 (`D-536`) có negative control cho TC-44 (bỏ nhánh khoá ⇒ đỏ); TC-54…TC-57 (`D-550`/`D-551`/`D-552` A1) có negative control như ghi ở từng hàng
- [ ] **Cờ worker** (`D-534`): TC-43 xanh; môi trường chạy `SHP-002` đã đặt `ShippingHub:Workers:Enabled = true` và Host **không** ghi log `Warning` "worker ShippingHub TẮT" lúc khởi động — chưa bật ⇒ `SHP-002` **không** được coi là đang chạy ở môi trường đó (§6.3, §15.3 #9); Production/Staging chỉ bật khi đủ điều kiện `D-534` (4) (gồm `D-xx` riêng cho R6)
- [ ] ⭐ **TC-04 + TC-19 pass**: chứng minh **webhook một mình KHÔNG** đóng được đơn ⇒ đây là **điều kiện sống còn** vì GHTK **không có HMAC**
- [ ] ⭐ **TC-29 pass**: CHECK constraint `ConfirmedAtUtc` **chặn ở tầng DB** (trả lời câu hỏi *"bỏ tầng ứng dụng đi, DB có chặn không?"* — `XC-003` D2)
- [ ] **TC-02 pass**: 1.000 lần gửi trùng ⇒ **1** bản ghi hiệu lực
- [ ] **TC-06 pass**: chứng minh `ShipmentEvents` **append-only** (không có đường UPDATE/DELETE ngoài cột xử lý)
- [ ] **TC-09/TC-10 pass**: phân biệt đúng **"chuyển sai ⇒ ném lỗi"** và **"đến muộn ⇒ bỏ qua có ghi vết"**
- [ ] Endpoint webhook **đã** khai vào `Allowlist` của `AllowlistCongKhaiTests.cs:42` **kèm lý do**; `TC-23` xanh. **Bật ở môi trường thật** chỉ sau rate limit + người duyệt endpoint (`D-114` P10, Q10)
- [ ] **7 metric mới** thêm vào `eCommerceMetricNames` + `All` + `eCommerceMetrics` + bảng ký hiệu; **`XC-005` §5.1 đã cập nhật**; `MetricsTests` + `MetricEmitterTests` xanh
- [ ] **Tên khoá lock** **không** chứa `ecommerce:` (tiền tố do `KeyPrefix`; §8.2); test quét `ShippingHubLockKeys` xanh
- [ ] `SHP-001` đã tồn tại (cần `ProviderTrackingCode` để webhook khớp được); outbox đã bật ✅ (`eCommerceEntityFrameworkCoreModule.cs:86-87`)
- [ ] **IP allowlist + tài liệu API của ít nhất 1 hãng đã có** (việc chặn — §15 Q1/Q2); **chưa có** ⇒ `SHP-002` **không** được coi là xong
- [ ] **Kế toán trưởng xác nhận** (chặn **release**, không chặn code trên nhánh — `D-114` P4, `D-115`): (a) "đã giao" để ghi nhận doanh thu = `Delivered` + `Source = Reconciliation`; (b) `BR-004` không được nới lỏng cho bất kỳ hãng nào; (c) **đã duyệt `IsConfirmedByCarrier = true`** cho từng mã `Delivered`/`Returned` của từng hãng bật đối soát, sau khi có mã thật (Q1, R3-2 — `D-550` ⑤); chưa duyệt ⇒ mọi vận đơn dừng ở "chờ xác nhận"
- [ ] **Nợ `D-552` B1** (chặn đầu hàng job nhặt lại, §6.3) đã đóng ở WP đăng ký verifier thật đầu tiên / mở controller webhook — còn "Đang chờ" ⇒ **chặn release**
- [ ] Tài liệu này cập nhật khớp code (nếu code lệch ⇒ **sửa tài liệu trước** — `docs/design-doc-guidelines.md:138`)

### 14.4 Definition of Ready

- [x] ✅ Đã kiểm hiện trạng: **không** có module `ShippingHub`, **không** có entity/bảng vận đơn trong code (§15.2 F1)
- [x] ✅ Đã xác định **điều kiện tiên quyết**: `SHP-001` (có mã vận đơn) + outbox đã bật (`XC-002`) + `XC-001/003/004/005` đã Approved
- [x] ✅ Đã chốt **nguyên tắc nền**: webhook là **gợi ý**, đối soát là **sự thật** (D1) — **bắt buộc** vì GHTK không có HMAC
- [ ] 🔴 **Q1** — payload webhook thật + API tra trạng thái của GHN/GHTK **đã đọc tài liệu chính thức** (chặn)
- [ ] 🔴 **Q2** — **IP allowlist** của hãng đã có (chặn)
- [x] ✅ **Q5** — tiền tố khoá đã thống nhất (§8.2) · **Q6** — "đã giao" = đối soát (`D-114` P4) · **Q8** — không `AggregateVersion` ở v1
- [ ] **Q1** (phần `ProviderEventId`) — nguồn `ProviderEventId` của từng hãng đã xác nhận (không có ⇒ khoá `"h:" + PayloadHash`, rủi ro đã ghi §7.3)
- [ ] **Q7** — SLA giao hàng theo vùng/hãng: mặc định Setting (`D-114` P8), đo lại sau pilot
- [x] ✅ **Q9** — số `ShipmentStatus` đã chốt (`D-114` R0 = `SHP-001-Q16` (a); `SHP-001` §14.4 cùng ghi đã chốt) — [ ] số cụ thể gán khi code
- [ ] **Q10** — người duyệt endpoint ẩn danh (chặn bật production)
- [ ] Kế toán trưởng **ký** xác nhận BR-004 (điều kiện để ghi nhận doanh thu — chặn release)

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng |
|---|---|---|---|---|
| **Q1** | Payload webhook + API tra trạng thái của **GHN/GHTK** có cấu trúc thế nào? Hãng có cấp **`ProviderEventId` ổn định** không? Tham số `hash` của GHTK được tính thế nào và có **bí mật** không? | **Người đã liên hệ NCC** (`docs/implementation-plan.md:324` còn treo việc gửi email — nay là R3-2, chủ dự án lo, `D-114`) | 🔴 **`Open` (sự thật NCC)** — thiết kế tạm theo `D-114` R2: khoá = `ProviderEventId` nếu có, không thì `"h:" + PayloadHash` (§7.3); tham số `hash` GHTK chờ NCC | 🔴 **CHẶN code.** Không có ⇒ **không** viết được `ParseAsync`/`StatusPath` (reader tra trạng thái); nếu `hash` **không** bí mật ⇒ **phải** nâng `HashToken` thành secret do **ta** sinh và **bắt buộc** hãng gửi kèm (hoặc chấp nhận rủi ro đã ghi ở §7.2) |
| **Q2** | **IP allowlist** thật của từng hãng? Hãng có dùng CDN/cloud dùng chung (⇒ allowlist **vô hiệu**)? | NCC + Vận hành | 🔴 **`Open` (sự thật NCC)** — thiết kế tạm theo `D-114` R2: allowlist là Setting, rỗng ⇒ từ chối (`0207`); không tin webhook, đối soát chủ động | 🔴 **CHẶN**: allowlist là lớp 1 của D2. Nếu hãng dùng dải dùng chung ⇒ **lớp 1 mất giá trị**, phải **tăng** trọng số lớp 3 (đối soát) và cân nhắc **mTLS** |
| **Q3** | Hãng có gửi **thời điểm sự kiện xảy ra** (không chỉ thời điểm gửi) không? | NCC | 🟡 **`Open`** — tạm chốt theo `D-114` R2: **không chặn**, dùng `ReceivedAtUtc`, máy trạng thái chỉ-tiến (§0.1 D10). **`D-551` A2:** có gửi thì mốc #14 = `min(ProviderOccurredAtUtc, ReceivedAtUtc)` (mốc tương lai — vd giờ VN không offset, +7 h — bị kẹp); ca lệch ngược (−7 h) là hợp đồng adapter: verifier/reader thật đầu tiên phải có ca "mốc sandbox quy đúng UTC" | Nếu **không** ⇒ guard #14 (sai thứ tự) **không** dùng được ⇒ **luôn** xử lý theo state machine (an toàn hơn nhưng nhiều `Rejected` giả) + cần metric đếm |
| **Q4** | Hãng có **giới hạn số lần gọi** API tra trạng thái (quota) không? Bao nhiêu? | NCC | 🟡 **`Open`** — tạm chốt theo `D-114` R2: chu kỳ + trần gọi là Setting mặc định thấp, `429` ⇒ giãn dần (§7.3) | Quyết định `ReconcileBatchSize` + nhịp job. Vượt quota ⇒ **mất khả năng đối soát** ⇒ **mất** hàng rào thật (D1) ⇒ rủi ro **cao** |
| **Q5** | 🚨 **Xung đột tiền tố khoá lock (F3 §15.2):** khoá module sinh có chứa `ecommerce:` hay `KeyPrefix` lo việc đó? Chọn **một** quy ước cho toàn hệ thống | **Kiến trúc trưởng** | ✅ **`Closed`** — code + `XC-003` §5.4 điều 2 đã trả lời: tên khoá module **không** có tiền tố, `KeyPrefix = "ecommerce:"` lo (hồ sơ uỷ quyền R0, `D-114`); §8.2 đã sửa | (đã đóng — lịch sử) Nếu chọn sai ⇒ khoá thật thành `ecommerce:ecommerce:…` (tiền tố đôi) ⇒ **khoá không bảo vệ gì** (đúng lỗi im lặng `XC-003` F1/F5). Ảnh hưởng `SHP-002` **và** `ChannelHub`/`Tax`/`Inventory` |
| **Q6** | Trạng thái nào được coi là **"đã giao"** để ghi nhận doanh thu: chỉ `Delivered` + `Source = Reconciliation`, hay cho phép `Manual`? | **Kế toán trưởng** + Kiến trúc trưởng | ✅ **`Đã chốt — D-114`** (P4): chỉ `Delivered` + `Source = Reconciliation`; `Manual` **không** ghi nhận (§3.2 #6, BR-004). Kế toán trưởng vẫn xác nhận trước release | Quyết định **độ trễ đóng đơn** và **độ chặt của BR-004**. Ảnh hưởng trực tiếp `EINV-001`/`ACC-001` |
| **Q7** | **SLA giao hàng** theo vùng/hãng là bao lâu (để đặt `SlaDueAtUtc` và ngưỡng "stuck")? | Vận hành | ✅ **`Đã chốt — D-114`** (P8): ABP Setting + mặc định đề xuất (`StuckInTransitHours` = 72…), đo lại sau pilot, `reviewBefore = release` | Không có ⇒ **không** biết vận đơn nào "quá hạn" ⇒ job đối soát chạy **dàn trải** ⇒ tốn quota (liên quan Q4) |
| **Q8** | Có cần **webhook đến SAI THỨ TỰ** ở mức "thiếu bản trung gian" (kiểu `AggregateVersion` của `XC-002` §7.4) không? | Kiến trúc trưởng | ✅ **`Đã chốt — D-114`** (R0): v1 **không** `AggregateVersion`; sự kiện thô idempotent, chỉ chuyển tiến (§0.1 D10, §7.1) | (đã đóng) Không `AggregateVersion` ở v1: vận đơn ít trạng thái, guard + đối soát đủ |
| **Q9** | **Giá trị số `ShipmentStatus`** (dùng chung `SHP-001`, trùng `SHP-001` Q16): chấp nhận bảng ở §5.2 (`Created`=0 … `Cancelled`=9, `Draft`/`Submitting`/`SubmitFailed`=10/11/12)? | Kiến trúc trưởng (DEC) | ✅ **`Đã chốt — D-114`** (R0 `SHP-001-Q16` (a): giữ số bảng `SHP-002`, thêm cuối dải; `D-17`) — cùng câu với `SHP-001` Q16 | Không còn chặn migration đầu; CHECK `BR-004` ở §5.2 dùng số 7/8 |
| **Q10** | **Mở endpoint webhook `[AllowAnonymous]` ở môi trường thật**: người duyệt endpoint + rate limit nào? | Người (vùng cấm P10, `D-114`) | 🟡 **`Open`** — khuyến nghị: code + test trước, **không bật** tới khi có rate limit + người duyệt | Chặn bật production, không chặn code |
| **Q11** | **Đường bắt kịp của consumer 4 ETO vận đơn** (ETO mất / đến trước consumer / nằm DLQ): consumer ra quyết định tiền/chứng từ/trạng thái lấy sự thật từ đâu? | `ba` từng consumer: `SAL-003`, `ACC-001` + `REP-001`, `EINV-001`, `REC-003` | ✅ **`Đã chốt — D-538`** (TẠM CHỐT): giữ phân loại thông báo; luật chung + bảng consumer → cơ chế → chủ ở §7.1. **Nợ có chủ** (⬜): mỗi `ba` consumer ghi cơ chế ở tài liệu mình khi mở WP có consumer đó. **Nợ phụ:** `acc-001` §7.2 cột "Chống trùng" của `ShipmentDeliveredEto`/`ShipmentReturnedEto` phải dùng `ShipmentId` + `ConfirmedAtUtc` (v1 **không** có `AggregateVersion` — Q8) — chủ `ba` `ACC-001`, **không** sửa ở WP-21 | Không chặn WP-21 (0 consumer). Chặn **code** consumer: thiết kế thiếu đường bắt kịp ⇒ `docrev` P1 (D3) + hỏi lại DEC (`D-538` (4)) |
| **Q12** 🆕 | **Lý do hãng của `DeliveryFailed` (§3.2 #4) lưu ở đâu?** As-built N251: B1 không lưu cột lý do; B2 đọc qua `ParseAsync` trên `RawPayloadMasked` (`ShipmentEventProcessor.cs:430-445`). Chưa có verifier thật ⇒ B1 từ chối `not_configured` (`ShipmentWebhookReceiver.cs:100-102`) ⇒ 0 webhook tới B2 ở WP-21. (a) thêm cột lý do vào `ShpShipmentEvents` · (b) giữ as-built tới khi có verifier thật (Q1) | DEC | ✅ **`Closed (D-545)`** — (b) **có điều kiện**: 0 đổi code/schema ở WP-21. **Điều kiện:** WP gắn verifier thật đầu tiên (Q1) phải có ca hợp đồng "`ParseAsync(ShipmentWebhookPayloadMasker.Apply(mẫu sandbox))` trả cùng `ProviderEventId`/`ProviderTrackingCode`/`ProviderStatusCode`/`ProviderOccurredAtUtc` như `ParseAsync(mẫu)`; `Reason` không rỗng với mẫu `DeliveryFailed`" (mẫu từ sandbox, không tự chế trường lý do); ca đỏ ⇒ WP đó **dừng** + xin DEC mở lại (a), **không** nới guard #4 | Không chặn `W21-2d`/`2e`; **chặn release** tới khi ca hợp đồng xanh cho mọi hãng bật webhook (`D-545` (4)). Đối soát (`Reconciliation`) đi đường reader riêng: cờ lý do = `CarrierShipmentStatusResult.Reason` (chỉ trong bộ nhớ, không lưu/log/ETO/DTO — `D-546` (1)); **reader thật đầu tiên** phải có ca hợp đồng "mẫu `DeliveryFailed` sandbox ⇒ `Reason` không rỗng" — đỏ ⇒ dừng WP đó, xin DEC, **không** nới guard #4 |
| **Q13** 🆕 | **Code thiếu so với `D-544`:** `ShipmentDiscrepancyFoundEto` chưa có `ActualCurrency` (Q5 (4)) và migration `20261214041701` chưa có 3 CHECK của Q4 (2)/Q5 (2) (§5.2) — thêm ở lát nào? | DEC → `be` | ✅ **`Closed (D-545)`** — giữ `D-544`, làm ở lát `W21-2d0` (`8bbc6b71`): 3 CHECK (§5.2) + `ShipmentDiscrepancyFoundEto.ActualCurrency` (§7.1) + migration `20261214091433_Added_ShippingHub_DiscrepancyChecks`, điểm xanh + commit **trước** `W21-2d` | (đã đóng) ETO mang loại tiền riêng của `ActualAmount`; luật null `ActualStatus` + loại tiền hãng chặn ở cả Domain và DB |
| **Q14** 🆕 | **Gọi hãng thất bại trên vận đơn vừa bị webhook đưa về hấp thụ trong lúc gọi** (docreview vòng 6 #41): (a) giữ as-built `CarrierFailed`, không đếm · (b) đổi sang `NotEligible` cho khớp nhánh thành công | DEC | ✅ **`Closed (D-547)`** (TẠM CHỐT) — (a): `CarrierFailed` + `FailureCode` đã che, `RunId` = runId, **không** ghi `FailureReason`, **không** tăng `ReconcileAttemptCount`, **không** xét trần/`StuckInTransit`, **vẫn** phát `shipping_reconcile_failed_total` (`ShipmentReconciler.cs:216-228`, `:242`, `:263`); `NotEligible` muộn chỉ khi gọi hãng **thành công** (§6.1, §12) | (đã đóng) 0 đổi code outcome. Nợ `be` `W21-2e` ✅ `d6b6d55a`: log riêng nhánh không đếm `ShipmentReconciler.cs:255-261`; XML doc `ShipmentEnums.cs:76-82` bỏ "0 gọi hãng" tuyệt đối; ca `Q14_CarrierFailed_HapThuGiuaChung_D547__…` ✅ N255 (§14.1); ⬜ negative control ca này — §14.1 "Còn mở" (1) |
| **Q15** 🆕 | **Mẫu thử `D-552` ⑥ dùng khoá `names` (mảng tên)** — tập khoá nhạy cảm khớp **trọn tên** (`ShipmentWebhookPayloadMasker.cs:29-33`) chỉ có `name`/`full_name`/`…_name`, **không** có `names` ⇒ duyệt cây sẽ **không** che `"Nguyễn Văn A"`, TC-57 (a) đỏ. (a) thêm dạng số nhiều vào tập khoá (additive: `names?`, `full_?names?`) · (b) đổi mẫu thử sang khoá `name` | DEC | ✅ **`Resolved (D-553)`** (TẠM CHỐT) — (a) additive: nhóm tên thành `names?\|full_?names?\|(?:to\|from\|receiver\|recipient\|customer\|sender\|buyer\|contact\|shipper)_?names?` (trọn tên, `(?i)` phủ camelCase); nhóm khác không đổi; giữ mẫu thử `D-552` ⑥ nguyên văn (§5.2, TC-57) | (đã đóng) ✅ `ShipmentWebhookPayloadMasker.cs:34-38`, cùng `D-552` A1; NC riêng: bỏ hậu tố `s?` ⇒ TC-57 (a) đỏ |

### 15.2 🚨 Phát hiện khi viết tài liệu này

| # | Vấn đề | Bằng chứng | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** | **Module `ShippingHub` CHƯA TỒN TẠI** trong code: không project, không entity, không `DbSet`, không permission `eCommerce.Shipping.*`. `grep` toàn repo cho `Shipment`/`Carrier`/`CodRecord` **không** ra entity nào. Thứ duy nhất đang có là **cột tiền phí vận chuyển của đơn** | `eCommerce.slnx` (không có khối ShippingHub — đối chiếu 19/11/2026) · `modules/Sales/eCommerce.Sales.Domain/Order.cs:162` (`ShippingTotal`) · `modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:36` (`HasPrecision(18,4)`) | 🟡 **Thấp** (đúng kế hoạch — `SHP-002` là tài liệu **GĐ3**, viết trước khi code) | ✅ **Không phải lỗi.** Ghi rõ **toàn bộ** §5 là kế hoạch GĐ3 ⇒ 7 việc "bắt buộc sửa app" ở §11 |
| **F2** | 🚨 **Webhook GHTK KHÔNG có HMAC** — biên vào **có thể bị giả mạo**, và nếu tin ngây thơ thì hậu quả **lan sang sổ sách/thuế** (doanh thu giả, hoá đơn giả), không chỉ dữ liệu vận đơn | `docs/business-modules-proposal.md:549` · `docs/implementation-plan.md:202` · `docs/implementation-plan.md:295` (🟠 **vừa**) · `docs/templates/feature-design-template.md:289` | 🔴 **Cao** | ✅ **Đã xử lý trong thiết kế**: **D1** (webhook là gợi ý, đối soát là sự thật) + **D2** (3 lớp) + ⭐ **BR-004** + CHECK constraint **ở tầng DB** (§5.2) + `TC-04`/`TC-19`/`TC-29`. ⚠️ **Vẫn** cần Q1/Q2 để chốt lớp 1 |
| **F3** | ~~Hai quy ước tiền tố khoá lock~~ — **đã thống nhất** trong code: mọi module sinh khoá **không** tiền tố, `KeyPrefix = "ecommerce:"` do host đặt | `ChannelHubConsts.cs:23` · `TaxErrorCodes.cs:46` · `eCommerceConsts.cs:817` · `eCommerceHttpApiHostModule.cs:222`, `:237` · `XC-003` §5.4 điều 2 | 🟢 Đã đóng | ✅ §8.2 đã sửa (bỏ `ecommerce:` khỏi tên khoá `shipping:*`); Q5 `Closed`. 🔶 chưa `MONITOR` khoá `shipping:*` (chưa có code) |
| **F4** 🆕 | **`XC-003` §5 tự mâu thuẫn về tiền tố:** bảng đăng ký ghi `ecommerce:channel:…` (đủ tiền tố) nhưng §5.4 (đã sửa theo `MONITOR`) nói *"Tên khoá do module sinh **KHÔNG** chứa tiền tố"*. Bảng §5 của `XC-003` **chưa** được cập nhật theo §5.4 | `docs/features/cross-cutting/XC-003-khoa-phan-tan-quy-uoc.md:206`–`213` (bảng, có `ecommerce:`) vs `:255`–`256` (§5.4, nói **không** có) | 🟠 **Trung bình** (tài liệu tự mâu thuẫn ⇒ người đọc sau chọn nhầm) | ⬜ **Chưa sửa** — thuộc `XC-003`, cần một lượt sửa tài liệu. Ghi nhận ở đây để **không** quên |
| **F6** 🆕 | **Nợ UI `WEB-001` (`D-537`):** WP-21 chỉ có nhãn nguồn + timeline chỉ đọc trên `OrderShipmentPanel` (✅ `W21-3` N256 `48a648a0`, §10; ✅ render N257 `W21-4` — 15 ca `apps/admin-web/test/shp002-w21-4.test.ts`, NC-68…NC-77; ⬜ Playwright + tương tác — nợ `qa`); danh sách vận đơn lọc `StatusSource`, nút "Đối soát ngay", hộp "Sửa trạng thái", màn lệch, màn ánh xạ mã + duyệt "xác nhận cuối", liệt kê `Unmatched` **chưa** có | `D-537` (3); §10 | 🟡 Thấp (API §6.2 đủ cho vận hành) | ⬜ Nợ có chủ `WEB-001`, **không** mở WP (việc của người); badge "chờ xác nhận" ở danh sách cần dòng `D-yy` thay `D-520` (ii) |
| **F5** | ~~`Order.SetStatus` gán không guard~~ — **đã xoá** (`SAL-003` D4); đơn đi qua `OrderStateMachine` có guard NÉM `eCommerce:Order:0001` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:360-361` · `OrderStateMachine.cs:75` | 🟢 Đã đóng | ✅ `SHP-002` **chỉ** phát ETO; Sales chuyển trục theo bảng §7.1 (consumer ⬜ kế hoạch) |

### 15.3 Giả định

| # | Giả định | Nếu SAI |
|---|---|---|
| 1 | Hãng gửi webhook **at-least-once** (có thể trùng) | Nếu **at-most-once** (có thể **mất**) ⇒ **đối soát chủ động** (D1) trở thành **nguồn duy nhất** ⇒ **bắt buộc** và **phải** tăng tần suất job + cảnh báo khi vận đơn lâu không đổi trạng thái |
| 2 | Hãng cấp **`ProviderEventId` ổn định** qua các lần gửi lại | Nếu **không** ⇒ dùng khoá tổng hợp (§7.3) và **chấp nhận** rủi ro **mất sự kiện** khi 2 sự kiện khác nội dung trùng khoá ⇒ **phải** chuyển sang chống trùng bằng `PayloadHash` + `(TrackingCode, Status, OccurredAt)` và **ghi rõ** trong `XC-002` |
| 3 | Webhook **có thể đến sai thứ tự** | Nếu hãng **đảm bảo** thứ tự ⇒ vẫn giữ guard (rẻ) nhưng **bỏ** `IgnoredStale` để **giảm** phức tạp |
| 4 | Số hãng vận chuyển **nhỏ (2–5)** ⇒ `provider` là **nhãn hữu hạn** | Nếu > 20 hãng ⇒ vẫn **ổn** (nhãn hữu hạn theo số hãng, không theo số vận đơn) — **không** cần sửa (`XC-005` NFR-003) |
| 5 | **Đối soát chủ động là khả thi** (có API tra trạng thái + quota đủ) | 🚨 Nếu **KHÔNG** có API tra trạng thái ⇒ **D1 sụp đổ** ⇒ **không** có cách nào xác nhận `Delivered` ngoài webhook ⇒ **phải** chuyển sang: (a) **upload file bảng kê** thủ công như `REC-003`, hoặc (b) **xác nhận thủ công** bởi CSKH **có** quyền + audit, hoặc (c) **chấp nhận rủi ro** và **ghi rõ** trong tài liệu rủi ro |
| 6 | `tenantCode` trong URL **không** phải secret (chỉ là định danh tenant) | Nếu là secret ⇒ phải **che** trong log (`SourceIp` + đường dẫn hiện được log bởi hạ tầng) → phải thêm `MaskSensitiveData` cho **đường dẫn** |
| 7 | **`XC-002` (`IIdempotencyGuard`, outbox/inbox) đã được triển khai** trước `SHP-002` — ✅ đã có (`IdempotencyGuard.cs:27`, `eCommerceEntityFrameworkCoreModule.cs:86-87`) | Nếu **chưa** ⇒ `SHP-002` **phải** tự làm chống trùng bằng unique index (đã có — `UNIQUE (TenantId, ProviderCode, ProviderEventId)`) nhưng **mất** tính nhất quán tra cứu vận hành ⇒ **nên** chờ `XC-002` |
| 8 | Webhook **không** mang dữ liệu nhạy cảm ngoài **số điện thoại/địa chỉ người nhận** | Nếu hãng gửi thêm **số tài khoản/thông tin thanh toán** ⇒ **phải** bổ sung mẫu che cho `RawPayloadMasked` + test `TC-07` **trước** khi lưu |
| 9 | Môi trường chạy `SHP-002` đã bật `ShippingHub:Workers:Enabled = true` (`D-534`, §6.3) — job đối soát và job nhặt lại `Received` có chạy | Nếu cờ tắt: B1 vẫn ghi `Received` nhưng không ai nhặt lại/đối soát ⇒ A4, E7, NFR-005, TC-40 (phần hồi phục) **không** đạt ở môi trường đó; `Delivered`/`Returned` dừng ở chờ xác nhận; dấu hiệu duy nhất là **một** log `Warning` lúc khởi động ⇒ DoD §14.3 + runbook deploy `W21-5` phải kiểm cờ |
| 10 | Webhook của hãng **luôn** kèm mã vận đơn của hãng (`ProviderTrackingCode`) — S13 | Nếu hãng chỉ gửi `ClientOrderCode`: v1 trả `0203` (không có đường tra — §5.2), mất trạng thái từ webhook (đối soát vẫn chạy) ⇒ phải thêm cột vào `ShpShipmentEvents` (đổi BR-005) qua DEC |

### 15.4 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.1 | 13/10/2026 | *(điền)* | Bản nháp đầu — theo đúng cấu trúc 16 mục của `XC-003`. **Chốt nguyên tắc nền**: webhook là **gợi ý**, đối soát là **sự thật** (`BR-004`) vì **GHTK không có HMAC** (F2). Lập **Data Dictionary** 4 bảng (**chưa có trong code** — F1) + bảng index gồm **CHECK constraint `ConfirmedAtUtc`** làm hàng rào DB cho `BR-004`. Phát hiện **F3/F4** (xung đột tiền tố khoá lock + `XC-003` §5 tự mâu thuẫn) và **F5** (`Order.SetStatus` không guard — thuộc `SAL-003`). 10 ADR · 14 BR · 12 NFR · **30 test case** · **4 sơ đồ Mermaid** |
| v0.2 | 19/11/2026 | BA (WP-14 ①, `D-108`/`D-109`/`D-114`) | Đối chiếu mô hình Nhanh + code thật: mã lỗi dải `02xx`; `Manual` bỏ khỏi xác nhận `Delivered`/`Returned` (P4); cột `Generation`/snapshot/`PendingConfirmStatus`/`RunId`; bảng số `ShipmentStatus`; tên khoá không tiền tố; ETO bỏ `AggregateVersion` + bảng ánh xạ trục Sales; thêm Q9, Q10, TC-31, TC-32. **14 BR · 32 test case** |
| v0.3 | 20/11/2026 | BA (WP-14 ①, `D-119`, docreview `SHP-002` vòng 1) | Sửa theo `docs/reviews/SHP-002-docreview.md` #1–#12: chuyển tiến nhiều bước §3.2 #16 (`D-119`); webhook trùng không có dòng riêng + xung đột khoá ở B1; E7 giữ `Received`; một event duy nhất cho `Delivered`/`Returned` của Sales; trigger append-only; `Discrepancy` chống trùng qua nhiều kỳ; `ReconcileAttemptCount` = thất bại liên tiếp; Q9 `Đã chốt — D-114`; Redis chết dừng B2. Thêm TC-33…TC-40, NFR-011/012 vào §1, metric thứ 7. **14 BR · 40 test case** |
| v0.4 | 13/12/2026 | BA (N234, W20-1; áp SRS-delta S9 của `SHP-001-arch.md` §9.1, cổng G2/G3/G4 — `D-516`) | **Sửa sau tạm duyệt, chờ DOCREV kiểm nhanh (`D-141`, `D-513` (1))**. §3.2 ghi chú `Command` = "chưa có nguồn hãng"; §5.2 `StatusSource` thêm `Command = 4`, `ShippingFee`/`ShippingFeeCurrency` nullable + `CK_ShpShipments_PhiKhiCoTrangThaiHang`, nhóm cột snapshot trỏ `SHP-001` §5.2, thêm dòng `CreatedAtUtc`; §7.1 miền `StatusSource`; §10 nhãn nguồn; §14 TC-29 thêm ca `Command` + ca G3. Không đổi số BR/test case |
| v0.4.1 | 13/12/2026 | BA (N240, W20-2f-2; áp `D-525` TẠM CHỐT) | §6.2 route Web Admin ⇒ tiền tố `/api/v1/shipping/…` (`D-13`/`D-14`); sửa lệch sẵn có `/api/app/shipments…` ⇒ `/api/v1/shipping/shipments…` khớp `SHP-001` §6.2 (danh sách/chi tiết dùng chung). Route webhook hãng không đổi. Không đổi nghĩa BR/TC, không đổi số BR/test case |
| v0.4.2 | 14/12/2026 | BA (N246, W21-0; docreview `SHP-002` vòng 2 #1/#2) | #1: §11 bỏ backfill `Status` (phương án (b) — `SHP-001` không tạo được `Delivered`/`Returned`, `ShipmentStateMachine.cs:17-25`) + TC-41. #2: B1 `INSERT` trong UoW `requiresNew`, `23505` ⇒ đọc `PayloadHash` ở UoW mới (nêu `25P02`) — §1 bước 4/A1/E8, §8.2 #1, §12; TC-02/TC-03 thêm "0 lỗi `25P02`". **14 BR · 41 test case** |
| v0.4.3 | 14/12/2026 | BA (N247, W21-1; áp `D-534`, `D-533` (6); `D-535` không chạm tài liệu này) | **`D-534`:** §6.3 khoá `ShippingHub:Workers:Enabled` + ghi chú cờ (một cờ cho mọi worker module, mặc định `false`, chỉ Development `true`, hệ quả khi tắt: webhook vẫn ghi `Received` nhưng không ai nhặt lại, không đối soát). **P3 docreview kiểm nhanh:** #3 BR-013, §5.2, §12 B3 ghi `Discrepancy` đọc-trước-rồi-chèn, `23505` ⇒ UoW mới, TC-38 thêm ca đua; #4 §3.1 + D10 chu trình giao lại chỉ dựa vào #14; #5 §7.1 nêu consumer; #6 §8.2 #7 + TC-40 log trước khi giành khoá; #7 §5.2 danh sách trắng 5 cột + TC-06; #8 header `:115`; #9/#10 mốc `file:dòng`; #11 tên `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` + 2 tên `UX_ShpDiscrepancies_*` vào `ShippingHubConsts.IndexNames`; #12 sơ đồ §4.1. **14 BR · 41 test case** |
| v0.4.4 | 14/12/2026 | BA (N247, W21-1 vòng 2; docreview `SHP-002` vòng 3 P3 #13–#22) | #13/#14/#15: §12 B3 mỗi vận đơn một UoW `requiresNew` (bỏ "lô nhỏ"), phục hồi `23505` hai đường (job: nhịp sau; B2: bắt trong `xuLy` trước guard, giữ `Received`, job nhặt lại — hợp đồng guard không đổi), nhánh không thấy dòng mở ⇒ log `Information` + bỏ qua; BR-013, §5.2. #16: TC-42. #17: NFR-005 điều kiện cờ, §14.3 dòng DoD, §15.3 #9. #18: §6.3 chép điều kiện `D-534` (4), go-live gắn `D-xx` R6. #19/#20: `BR023_Workers_*` + TC-43. #21: §9 hằng vào `eCommerceConsts.Permissions.Shipping`. #22 ở `shp-001` v0.5.22. **14 BR · 43 test case** |
| v0.4.5 | 14/12/2026 | BA (N247, W21-1 lượt 3; SRS-delta S1–S13 của `SHP-002-arch.md` §9.1 + `D-536` + `D-537`) | **`D-536` AQ1:** D7 (B1 không khoá; B2/B3 chờ 0, sửa tay chờ `LockWaitSeconds`, chỉ khi `Created`), §1 bước 6, §3.3, §4.1, §8.2 #5/#6 + hàng mới #9 + bảng khoá (`shipment-create` thêm 3 bên), §12, NFR-007 "cùng tên khoá". **AQ2:** §7.1 phân loại `INotificationEvent`, `FromStatus` ngoại lệ, consumer cấm dùng, nợ đường bắt kịp `SAL-003`. **AQ3:** D8, §6.2, §12 mã `host` + chống mơ hồ. **AQ4:** A4, §5.2 `Kind = 5` giữ chỗ, `ShipmentId` NOT NULL. **`D-537`:** §6.1 `ShipmentEventDto`, §10 as-built + F6. **S2/S3/S5/S6/S8–S13:** §6.1 bỏ `TryApplyTransitionAsync`, verifier ở Domain, cổng `IShippingCarrierStatusReader`; §6.3 tách options/Setting; §7.1 trường ETO, `onUnitOfWorkComplete: true`; §7.3 `BaseUrl` + `StatusPath`, khoá guard `{tenant\|host}:{runId}`, `man:`; §5.2 `EffectiveFrom` ngày UTC, giới hạn tra sự kiện; §12 malformed. Thêm TC-44…TC-53, §15.3 #10. **14 BR · 53 test case** |
| v0.4.6 | 14/12/2026 | BA (N247, W21-1; docreview `SHP-002` vòng 4 #24–#30, `D-538`) | **#24 (`D-538`):** §7.1 cột "Ai tiêu thụ" `ShipmentDeliveredEto` (EINV-001 gián tiếp, ACC-001 đánh dấu kỳ/read-model, REC-003 gợi ý) + `ShipmentReturnedEto` (ACC-001); ghi chú "Đường bắt kịp" (luật chung, bảng 5 consumer → cơ chế → chủ, cổng chặn P1 D3); §15.1 Q11 nợ có chủ + nợ phụ khoá chống trùng `acc-001` §7.2. **#25** §1 bước 6 tách (b0) khoá trước guard / (b) đọc lại trong `xuLy`. **#26** BR-009 thêm ABP Setting. **#27** §6.3 định nghĩa setting allowlist theo `ghn`/`ghtk`, chưa định nghĩa ⇒ `0207`, hành vi ABP 🔶 `be` đo. **#28** §8.2 khoá `shipping:provider-config:{providerCode}`. #29/#30 ở `shp-001` v0.5.23. 0 đổi BR/TC. **14 BR · 53 test case** |
| v0.4.7 | 14/12/2026 | BA (N247, W21-1 F1; SRS-delta S14–S24 của `SHP-002-arch.md` §9.1, `D-539`/`D-540`/`D-541`) | S14 §3.3/§12/TC-17 `Rejected` + `0210`; S15 §3.2 #2 thêm "đối soát"; S16 §6.2 `0206` + §10 ẩn `Cancelled` + TC-28; S17 BR-002 đường tay; S18 §6.1 `ReconcileResultDto` + `ShipmentReconcileOutcome` 0…5; S19 §7.3 khoá guard đường tay có `shipmentId`; S20 §6.2 `0204` ở đối soát; S21 §8.2 thứ tự khoá đường tay; S22 TC-45 `Busy`; S23 TC-53 (c)(d)(e); S24 §5.2/§8.1/TC-06 hai trigger, `TRUNCATE` ⇒ `23001`. `D-539` 0 SRS-delta. 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.8 | 14/12/2026 | BA (N248, WP-21; docreview `SHP-002` vòng 5 P3 #31/#32) | #31: §6.2 cột HTTP của `0205` thêm `409` cho đường Web Admin (`OverrideStatusAsync`, `TriggerReconcileAsync` `xmin` lệch) theo map HTTP ở `SHP-002-arch.md` §3.5 (`D-539`); webhook/đối soát vẫn `200`. #32: §5.2 câu đầu viết theo hành vi (`UPDATE` có điều kiện; `DELETE`/`TRUNCATE` bị từ chối), số trigger chỉ nêu ở câu "Hai trigger, một hàm" (S24, `D-541`). 0 BR/TC đổi. **14 BR · 53 test case** |
| v0.4.9 | 14/12/2026 | BA (N252, WP-21 `W21-2`; đối chiếu hẹp as-built `W21-2b`/`2c2` — nợ `ba` của N249 #1/#2, N251 #1/#3) | Chỉ chữ theo code đã có test: §1 bước 6 + §4.1 đọc lại `Shipment` **trước** guard; E6/TC-09 `0205` bắt trong `xuLy`, `Outcome = Rejected`; §12 `Discrepancy(StatusMismatch)` cho mọi `0205` trừ `MissingCarrierReason` + dòng `DeliveryFailed` thiếu lý do; E7/§3.3/§6.3/TC-12 trần `≥`, `RejectedExhausted`, `InnerException` gốc; §5.2 `ActualStatus` nullable, cột `ActualCurrency`, 3 CHECK `D-544` ⬜; §7.1 ETO thiếu `ActualCurrency`; §13 cột "Đã đăng ký?" + ngữ nghĩa `reconcile_discrepancy`; Q12, Q13. 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.10 | 14/12/2026 | BA (N252, WP-21 `W21-2`; `D-545` + SRS-delta S25 của `SHP-002-arch.md` §5.3 bước 1b, §9.1) | **`D-545` Q12:** §3.2 #4 + §12 sửa tiền đề (0 verifier thật ⇒ B1 `not_configured`, 0 webhook tới B2; nhánh `0205` chỉ với verifier giả); §6.1 `ParseAsync` phải đọc được thân đã che; §15.1 Q12 `Closed (D-545)` kèm điều kiện ca hợp đồng ở WP gắn verifier thật. **Q13:** §5.2 3 CHECK + §7.1 `ActualCurrency` = đích `W21-2d0` ⬜; §15.1 Q13 "quyết `D-545`, làm ở `W21-2d0`". **S25:** §6.1 tiền điều kiện `TriggerReconcileAsync` ⇒ `NotEligible = 6`, `RunId = null`; TC-53 (f)(g); §10 nút "Đối soát ngay" tuỳ chọn. Trạng thái triển khai thêm `W21-2d0`. 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.11 | 14/12/2026 | BA (N252, WP-21 `W21-2`; as-built `W21-2d0` `8bbc6b71`, `D-545` Q13) | Chỉ chữ trạng thái: §5.2 3 CHECK `ShpDiscrepancies` ⬜ → ✅ (hằng `ShippingHubConsts.CheckNames.DiscrepancyActualStatus`/`DiscrepancyActualCurrency`/`DiscrepancyActualAmountCurrency`, migration `20261214091433_Added_ShippingHub_DiscrepancyChecks`); §7.1 ETO `ActualCurrency` ⬜ → ✅, bỏ ghi chú as-built thiếu; §15.1 Q13 `Closed (D-545)`; Trạng thái triển khai `W21-2d0` ✅. 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.12 | 14/12/2026 | BA (N253, WP-21 `W21-2`; as-built `W21-2d` `938239a0`, `D-546`) | Chỉ chữ theo code đã có test: §3.2 #4 + §12 + §15.1 Q12 cờ lý do đối soát = `CarrierShipmentStatusResult.Reason` (bộ nhớ), thiếu ⇒ `0205` `Unchanged`; §5.2 `Kind` `StuckInTransit` (chạm trần **hoặc** quá hạn, `ActualStatus` `NULL`) + dòng sổ đối soát (`reconcile:{runId}:{shipmentId:N}`, JSON tối thiểu có `hasCarrierReason`, `SourceIp` `NULL`); §6.1 `ReconcileResultDto` ✅; §6.3 Setting ✅, trần 200 dòng là hằng, cờ worker ✅; §12 `WebhookOnly`/`webhook_missing`/quá hạn; §13 7/7 metric có điểm phát; TC-30 (b)(c), TC-38/TC-39 `Kind`, ghi chú phủ §14.1. 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.13 | 14/12/2026 | BA (N254, WP-21 `W21-2`; docreview `SHP-002` vòng 6 #33/#34/#39–#42, phần SRS) | **#34 (P2):** §14.1 ca `S25_NotEligible_…` chỉ phủ **vị từ** TC-53 (f)(g); TC-53 (f)(g) mức `TriggerReconcileAsync` vào "Chưa phủ" ⇒ `W21-2e`; TC-53 (f) thêm `Submitting`, `IsReplay = false`, `FailureCode = null`, `Status` giữ, tín hiệu đỏ = bản ghi guard. **#33:** §6.1 "0 gọi hãng / 0 guard" chỉ cho đường 1b; thêm `NotEligible` muộn (i) `ShipmentReconciler.cs:116-123`, (ii) `:305-315` sau khi đã gọi hãng, đường tay có bản ghi guard. **#41:** §12 ngoại lệ không đếm khi hấp thụ giữa chừng, vẫn `CarrierFailed`. **#39/#40:** §11 migration + môi trường, §14.2 theo as-built. **#42:** đối chiếu thêm `D-542` (4)(b). 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.14 | 14/12/2026 | BA (N254, WP-21 `W21-2`; áp `D-547` — `SHP-002-Q14`) | §6.1 enum `NotEligible` (và `NotEligible` muộn (ii)) chỉ khi gọi hãng **thành công**; thất bại ⇒ `CarrierFailed` (§12), thứ tự ưu tiên chỉ cho bước 1b; §12 trỏ `D-547`; §15.1 thêm Q14 `Closed (D-547)`; §14.1 dòng phủ ⬜ `Q14_CarrierFailed_HapThuGiuaChung_…` (`W21-2e`) + negative control bỏ `if (shipment.CoTheDoiSoat())`; đối chiếu thêm `D-547`. 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.15 | 14/12/2026 | BA (N254, WP-21 `W21-2e` lượt 1+2; áp `D-548`, code chưa commit) | §6.1 bảng trường 8 DTO (trần 500/2048/512, 2 `[DisableAuditing]`, trường cấm, thứ tự cố định); `ResolveDiscrepancyAsync` lặp = idempotent; `UpsertStatusMappingAsync` 2 chặn `400` (chồng khung sau, đóng khung lùi quá khứ; mã mới được `EffectiveFrom` quá khứ) + khung chồng ⇒ `EffectiveFrom` muộn nhất thắng; `TriggerReconcileAsync` 🔶 code; §8.2 khoá `shipping:discrepancy-resolve:*` bận ⇒ `Lock:0001`; §12 3 dòng (resolve đồng thời, chặn ánh xạ, audit theo `D-530`); Trạng thái triển khai `W21-2e` lượt 1+2 (⬜ chờ test `qa`); đối chiếu thêm `D-548`. 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.16 | 15/12/2026 | BA (N255, WP-21 `W21-2e`; docreview `SHP-002` vòng 7 #43–#47, phần SRS) | **#43 (P2):** §14.1 ca Q14 ⬜ → ✅ (tên ca thật); "Chưa phủ" tách thành "Đã phủ ở N255" (tên ca + NC-55…67) và "Còn mở" 4 khe (NC Q14, NC `shipmentId`, `NotEligible` muộn đường tay, TC-27/TC-20/TC-40 hai process — chủ `qa` · `W21-4`). **#44/#45:** nhãn "🔶 chưa commit / ⬜ chờ test" ở §6.1, §12, header, đối chiếu, Trạng thái triển khai → ✅ `d6b6d55a` + test N255; giữ ⬜ cho `NotEligible` muộn đường tay. **#46:** mốc `ShipmentReconciler.cs`/`ShipmentEnums.cs`/`ShipmentManualReconcileService.cs` theo HEAD `7c078796`. **#47:** §5.2 `ReconcileAttemptCount` + §6.2 `0204` thêm ngoại lệ `D-547`. 0 đổi hành vi, 0 BR/TC mới. **14 BR · 53 test case** |
| v0.4.17 | 15/12/2026 | BA (N256, WP-21 `W21-3`; as-built FE `48a648a0`, `D-537`) | Chỉ chữ trạng thái: §10 khối as-built ⬜ kế hoạch → ✅ đã dựng — dòng "Nguồn trạng thái" (5 nhãn, lạ/thiếu ⇒ "Nguồn không xác định"), khối "Sự kiện từ hãng" chỉ đọc (gọi `GET …/shipments/{id}/events?MaxResultCount=100` phía server, chưa có mã hãng ⇒ không gọi, 3 màu, lỗi tải không sập panel), badge `status` giữ nguyên; ghi giới hạn: 33 ca vitest hàm thuần (`environment: "node"`), render/Playwright là nợ `qa` `W21-4`. §15.2 F6 + đối chiếu `D-537` cập nhật mốc. 0 đổi BR/TC/hợp đồng. **14 BR · 53 test case** |
| v0.4.18 | 15/12/2026 | BA (N257, WP-21 `W21-4`; áp `D-549`) | §14.1 TC-20 cột Tầng `Unit` → `Integration`, instance thứ hai = tiến trình ngoài giữ khoá `ReconcileRun` trên Redis thật + giới hạn (không chứng minh hai Host cùng chạy worker; giao kèo = tên khoá Redis, NC-82/83); khối "Đã phủ ở N257" (Q14 NC-78, TC-53 (d) NC-79/79b, `NotEligible` muộn đường tay NC-80/81, TC-20 NC-82/83, TC-40 "Redis mất kết nối" NC-84/85, render FE NC-68…77); "Còn mở" còn TC-27 + TC-40 container Redis thật (chủ `qa`, chặn release, không chặn F5/`dong-wp`). §6.1 + TC-53: sửa chữ `NotEligible` muộn — bấm lại khi vẫn hấp thụ ⇒ 1b `NotEligible` mới, `IsReplay = false`; `IsReplay = true` chỉ khi vận đơn bị đưa ngược ra khỏi hấp thụ (theo code `ShipmentManualReconcileService.cs:71-76`, `:142-156`). §10 giới hạn kiểm + §15.2 F6: render ✅, Playwright ⬜; "Trạng thái triển khai" hàng `W21-2e` cột chưa làm = nợ hiện tại. Đối chiếu thêm `D-549`. 0 đổi BR/TC/hợp đồng. **14 BR · 53 test case** |
| v0.4.19 | 15/12/2026 | BA (N257, WP-21 bước F5; áp `D-550`/`D-551`/`D-552` — tài liệu trước code, `be` code sau) | **`D-550`:** §3.2 #6/#10/#16 + thứ tự kiểm, §3.3, §5.2 `IsConfirmedByCarrier` (đối soát chỉ xác nhận khi cờ `true`, `false` ⇒ như `Pull` + `Warning`; webhook không đọc cờ; điều kiện release kế toán duyệt cờ theo mã thật), §6.1 mapper trả `CarrierStatusResolution`, §12 dòng mới + B3, §14.3 (c); TC-54 + ghi chú arrange cờ `true`. **`D-551`:** §3.2 #14 ngoại lệ đối soát `Delivered`/`Returned` chưa hấp thụ, mốc = `min(ProviderOccurredAtUtc, ReceivedAtUtc)`, `Local` ⇒ ném, `Warning` > 5 phút; §3.1 chu trình giao lại, §5.2 `LastProviderEventAtUtc`, §12 2 dòng, Q3; TC-55, TC-56. **`D-552` A1:** §5.2 `RawPayloadMasked` — masker duyệt cây `System.Text.Json` (khoá nhạy cảm ⇒ cả giá trị `"***"`), regex dự phòng (⬜ kế hoạch); TC-57 + Q15 (`names`) ⇒ **`D-553`**: Q15 `Resolved`, tập khoá nhận dạng số nhiều nhóm tên (§5.2), TC-57 thêm ca (d) + NC bỏ `s?`. **B1:** §6.3 giới hạn đã biết + §14.1 "Còn mở" (3) + §14.3 (nợ chủ `be`, chặn G5 WP verifier/controller đầu tiên + release). `SHP-002-arch.md` §5.3/§5.4/§5.6/:474 **chưa** sửa — ngoài vùng ghi của `ba`, chuyển vai `arch`. **14 BR · 57 test case** |
| v0.4.20 | 26/12/2026 | BA (N311, WP-32 `W32-1`; áp `D-567` (4)(5), `D-610` — S1–S10 của [`REP-002-arch.md`](../reporting/REP-002-arch.md) §11) | **Sửa tài liệu đã duyệt, chờ người ký lại trước `W32-2`** (`D-610`). §5.2 cột `ProviderDeliveredAtUtc` + CHECK + 2 INDEX; §7.4 cổng đọc `IDeliveredShipmentReader`, §7.1 dòng `REP-001` trỏ tới; §8.1 #13; §11, §12; TC-58, TC-59. Nghĩa `ShipmentDeliveredEto.DeliveredAtUtc` (= `ConfirmedAtUtc`) không đổi. 0 BR mới. **14 BR · 59 test case** |
| v0.4.21 | 26/12/2026 | BA (N311, WP-32 `W32-1`; [`REP-002-arch.md`](../reporting/REP-002-arch.md) §12 V1) | Sửa chữ, không đổi thiết kế; ký cùng v0.4.20. §7.1: dòng `ShipmentDeliveredEto` và ghi chú "Một event duy nhất" từng viết như Sales đã nhận event; code hôm nay chỉ có consumer sổ COD, phần Sales là kế hoạch `SAL-003`. **14 BR · 59 test case** |
| v0.4.22 | 26/12/2026 | BA (N311, WP-32 `W32-1`; docreview vòng 8 #51–#58) | Ký cùng v0.4.20, v0.4.21. **Hợp đồng nói rõ thêm:** §7.4 lọc bằng `OR`, bên gọi chọn một vận đơn khi đơn có nhiều vận đơn đã giao, danh sách đơn rỗng/quá 1000/trùng ⇒ `ArgumentException`; §5.2 mốc giao kẹp tiếp với `nowUtc`; TC-58 (h)(i), TC-59 thêm ca; §11 hai chỗ test ghim schema. **Sửa nhãn cũ:** `D-550`, `D-551` ⬜ → ✅ theo code (§3.2 #14, §5.2, §6.1, §12, mục đối chiếu); §7.1 Sales nhận `ShipmentStatusChangedEto` là ⬜. 0 BR/TC mới. **14 BR · 59 test case** |
| v0.4.23 | 26/12/2026 | BA (N311, WP-32 `W32-1`; docreview `REP-002-arch` #12, #13) | Ký cùng v0.4.20–v0.4.22. §7.4: bên gọi chọn vận đơn trên kết quả `GetByOrderIdsAsync`, không chọn trên một trang. Nhãn `D-552` A1, `D-553` ⬜ → ✅ theo code (§5.2, §15.1 Q15, mục đối chiếu); `D-552` B1 vẫn là nợ. 0 BR/TC mới. **14 BR · 59 test case** |

---

## Đối chiếu mô hình Nhanh (20/11/2026)

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| D-08 | §0, §7.1: đơn "đóng" (`OrderStatus.Completed`), `ShipmentStatusChangedEto` cập nhật "trạng thái đơn" | §0, §7.1: ánh xạ sang trục thực hiện `FulfillmentStatus`; `Completed` chỉ là nhãn suy ra | `OrderStateMachine.cs:104-160`, `:304`; consumer Sales: `ShipmentReturnedEto` ✅ (`SAL-006` `W30-2h`), `ShipmentDeliveredEto` và `ShipmentStatusChangedEto` ⬜ kế hoạch |
| D-17 | §5.2: `Status` mặc định `Created = 0`, CHECK `(3, 9)` không có bảng số | §5.2: bảng số `ShipmentStatus` + `Status` sự kiện thêm `PendingConfirmation=6` ở cuối | kế hoạch (chưa có enum); Q9 |
| D-27 / D-39 | §7.1: `ShipmentReturnedEto` ⇒ Inventory nhập lại kho | §0, §7.1: không gọi Inventory; Sales ghi `NhapHangHoan` khi kho đếm nhận | `OrderStateMachine.cs:104-109` |
| D-45 | (không nói) | §0: ShippingHub không ghi điểm/công nợ khách | `Customers.Application.Contracts/IDataScopeResolver.cs:60` |
| D-69 / D-70 | Header: GĐ2 | Header: GĐ3; RMA đơn giao vận = `SAL-006` | `docs/agents/anh-xa-lo-trinh-d69.md:29` |
| D-108 | §5.2 thiếu cột snapshot địa chỉ đã gửi hãng | §5.2: nhóm cột snapshot (tên cột do `SHP-001` chọn) + `OrderNumber`, phí/cân nặng của `SHP-001` | kế hoạch |
| D-109 | §5.2 thiếu `Generation`; §7.3 khoá `Create:{tenant}:{order}:{attemptNo}` | §5.2: `Generation`, 3 UNIQUE; §7.3 trỏ `SHP-001` §7.3 | kế hoạch |
| D-114 (P4/P8/P10, R2, R0) | §0.1, §1, §3.2, §6.3, §15: `Manual` xác nhận được; allowlist `0.0.0.0/0`; Q5–Q8 mở | `Manual` bị chặn; allowlist rỗng ⇒ `0207`; Q5 Closed, Q6/Q7/Q8 `Đã chốt — D-114`, Q1–Q4 tạm chốt; thêm Q10 | `AllowlistCongKhaiTests.cs:42` |
| D-116 | (không nói) | §6.1 `IShipmentAppService` dùng chung với `SHP-001` (chủ tệp interface = `SHP-001`): không lệch | kế hoạch |
| D-119 | §3.2 chỉ cạnh từng bước; §12 + TC-30 đòi áp `Delivered` từ `Created` (tự mâu thuẫn) | §3.1 ghi chú, §3.2 #16 + bảng đến-được + thứ tự kiểm, §0.1 D10, §3.3 `Rejected`, §7.1 (`FromStatus` nhiều bước, nợ `SAL-003`), §12, TC-30, TC-33…TC-36 | `OrderStateMachine.cs:111-124` (Sales không có cạnh nhảy); kế hoạch |
| D-114 (docreview vòng 1) | §5.2/§15 Q9 `Open`; `ToMinorUnits()` còn ở §5.2/§12 | Q9 `Đã chốt — D-114` (khớp `SHP-001` Q16); `Money.Equals`; guard idempotency `IdempotencyKey.Cua(scope, value)` | `IdempotencyModels.cs:32`; `Money.cs:123` |
| Code thật (không có D-xx) | §1/§4/§6/§8/§11/§13: `AcquireAsync`, `Messaging:0002`, `Money.Of`/`ToMinorUnits`, outbox chưa bật, khoá `ecommerce:shipping:*`, số 12 metric, mốc `file:dòng` cũ | `ThucThiAsync`, `Messaging:0001`, `Money.Vnd`/`Equals`, outbox đã bật, khoá không tiền tố, `All` không đếm cứng, mốc mới | `IdempotencyGuard.cs:27-34`, `MessagingErrorCodes.cs:14`, `Money.cs:39,123`, `eCommerceEntityFrameworkCoreModule.cs:86-87` |
| Code thật (docreview vòng 2, 14/12/2026) | §11: backfill `Status` từ trạng thái đơn, `StatusSource = Pull`; §1/§8.2/§12: đọc hash sau `23505` không nói giao dịch | §11: không backfill + TC-41; B1 `requiresNew`, đọc hash ở UoW mới (`25P02`) | `ShipmentStateMachine.cs:17-25`; `ShipmentAppService.cs:217`, `:251-259` |
| D-534 (+ docreview kiểm nhanh P3, 14/12/2026) | §6.3: không có cờ worker; §5.2: `23505` ở `ShpDiscrepancies` ghi tiếp trong UoW đã huỷ, index không tên | §6.3: cờ `ShippingHub:Workers:Enabled` + hệ quả khi tắt; §5.2/§12 B3: đọc trước, `23505` ⇒ UoW mới; 3 tên `UX_*` | `ShippingHubApplicationModule.cs:52-54` (đăng ký vô điều kiện); `ShippingHubConsts.cs:51-96`; kế hoạch `W21-2` |
| Code thật (docreview vòng 3, 14/12/2026) | §9: hằng quyền khuôn `PricingPermissions`; §12 B3: phục hồi `23505` chỉ cho job, "hoặc lô nhỏ" | §9: vào `eCommerceConsts.Permissions.Shipping`; §12 B3: UoW mỗi vận đơn, B2 bắt `23505` trong `xuLy` | `eCommerceConsts.cs:516-534`; `IdempotencyGuard.cs:161-162`; `EfCoreIdempotencyStore.cs:44`, `:49` |
| D-536 / D-537 (+ SRS-delta S1–S13, 14/12/2026) | D7 "không khoá webhook"; ETO chưa phân loại, `onUnitOfWorkComplete: false`; `TryApplyTransitionAsync`; cấu hình phẳng theo hãng; `UnmatchedEvent` được ghi; tenant host chưa có mã | Khoá `shipment-create` ở B2/B3/sửa tay khi `Created` (§0.1, §8.2 #9); 4 ETO `INotificationEvent`, ngoại lệ `FromStatus` (§7.1); entity + `xmin`, options/Setting tách (§6.1, §6.3); `host` + chống mơ hồ (D8); `Kind = 5` giữ chỗ (§5.2); FE thu hẹp + nợ `WEB-001` (§10) | `ShippingHubLockKeys.cs:9,12-13`; `ShipmentAppService.cs:329-333`; `ShipmentSubmitPipeline.cs:75-90`, `:185`; `ShippingHubSettingNames.cs:15-17`; kế hoạch `W21-2`; `W21-3` ✅ `48a648a0` (`OrderShipmentPanel.tsx:153-169`, `:196-198`) |
| D-539 / D-540 / D-541 (+ SRS-delta S14–S24, 14/12/2026) | §3.3/§12: mã lạ không nói trạng thái dòng; §3.2 #2/§10: sửa tay `Cancelled` không chặn; §6.1/§7.3: đường tay "outcome đã có", khoá guard không có `shipmentId`; §5.2: trigger không chặn `TRUNCATE` | `Rejected` + `0210`; `Cancelled` ⇒ `0206`, #2 thêm đối soát; `ReconcileResultDto` + `Busy`/`IsReplay`, khoá `shipping:reconcile-manual:*`; hai trigger. `D-539` (map HTTP ở Host) 0 SRS-delta | ⬜ kế hoạch `W21-2a`/`2d` (graph: chưa có `ReconcileResultDto`) |
| D-538 (+ docreview vòng 4, 14/12/2026) | §7.1: đường bắt kịp chỉ giao Sales; ACC-001 "ghi nhận doanh thu", EINV-001 nhận ETO; §8.2 khoá `shipping:webhook-allowlist:*` | §7.1: đường bắt kịp cho 5 consumer có chủ + cổng P1; §15.1 Q11; §8.2 `shipping:provider-config:*` | `ShippingHubLockKeys.cs:24-25`; consumer ⬜ kế hoạch (WP-21 0 consumer) |
| D-543 / D-544 (+ as-built `W21-2b`/`2c2`, 14/12/2026) | §1/§4.1: đọc lại `Shipment` trong `xuLy`; E6/TC-09 B2 ném `0205`; trần E7 "vượt"; §5.2 `ActualStatus` NOT NULL, thiếu `ActualCurrency` | Đọc lại trước guard; `0205` bắt trong `xuLy` ⇒ `Rejected`; trần `≥`; `ActualStatus` nullable + `ActualCurrency`, CHECK + ETO `ActualCurrency` ✅ `W21-2d0` (Q13 `Closed (D-545)`); `DeliveryFailed` thiếu lý do ⇒ `0205`, ở WP-21 0 webhook tới B2 vì B1 `not_configured` (Q12 `Closed (D-545)`) | `ShipmentEventProcessor.cs:238-246`, `:334-354`, `:450-478`; `ShipmentDiscrepancy.cs:79-88`; `ShipmentDeliveryEtos.cs:97-121`; `ShippingHubConsts.cs:164-167` |
| D-546 (as-built `W21-2d`, 14/12/2026) | §3.2 #4/§12: đối soát không nói nguồn lý do; §5.2 `StuckInTransit` chỉ "quá hạn"; §12 `WebhookOnly` chỉ khi "nói chưa", `webhook_missing` chỉ `Delivered`; §13 3 metric ⏳ | Cờ `Reason` của reader, thiếu ⇒ `0205` `Unchanged`; `StuckInTransit` = chạm trần hoặc quá hạn, `ActualStatus` `NULL`; `WebhookOnly` theo trạng thái đã ánh xạ ≠ chờ; `webhook_missing` `Delivered`/`Returned`; 7/7 metric ✅ | `ShipmentReconciler.cs:223-227`, `:333-391`, `:429-436`; `ShipmentReconcileJob.cs:143-152`, `:311-340`; `CarrierShipmentStatusResult.cs:25-96` |
| D-542 (4)(b) / S25 (14/12/2026) | §6.1: `TriggerReconcileAsync` không có tiền điều kiện; vận đơn chưa có mã/đã hấp thụ dễ trả `Unchanged` im lặng | §6.1 đường 1b ⇒ `NotEligible = 6` ≠ `Unchanged` + `NotEligible` muộn (v0.4.13); TC-53 (f)(g); §10 nút "Đối soát ngay" | `ShipmentEnums.cs:83`; `ShipmentDeliveryStateMachine.cs:77-78`; `ShipmentReconciler.cs:116-123`, `:314-324`; bước 1b ✅ `ShipmentManualReconcileService.cs:70-77` (`d6b6d55a`, `TC53_fg_…` + NC-55) |
| D-547 (Q14, 14/12/2026) | §12: `ReconcileAttemptCount++` cho mọi lần gọi hãng thất bại; §6.1 `NotEligible` "kể cả hấp thụ giữa chừng" không phân nhánh | §12 ngoại lệ không đếm, vẫn `CarrierFailed`; §6.1 `NotEligible` muộn chỉ khi gọi hãng thành công; §15.1 Q14 `Closed (D-547)` | `ShipmentReconciler.cs:216-228`, `:242`, `:263`; ca `Q14_…` ✅ `ShippingHubW212eHostTests.cs` (N255); NC ⬜ (§14.1 "Còn mở" (1)) |
| D-548 (`W21-2e`, 14/12/2026) | §6.1: 8 DTO chỉ có tên; Resolve lặp không nói; upsert ánh xạ không chặn chồng/lùi khung; §8.2 không có khoá resolve; §12 không nói audit | §6.1 bảng trường + 2 `[DisableAuditing]` + Resolve idempotent + 2 chặn `400`; §8.2 `shipping:discrepancy-resolve:*`; §12 3 dòng, audit theo `D-530` | `ShipmentDeliveryDtos.cs:16-172`; `ShipmentDeliveryAdminService.cs:143-187`, `:299-315`; `ShippingHubLockKeys.cs:47-49`; `CarrierStatusMapper.cs:60` (`d6b6d55a`; test N255, NC-58/59/63/64/65/67) |
| D-549 (`W21-4`, 15/12/2026) | §14.1 TC-20 `Unit`, "2 instance" không nói giới hạn; "Còn mở" (4) gộp TC-20/TC-27/TC-40 cần 2 process; §6.1 `NotEligible` muộn: bấm lại cùng phút ⇒ `IsReplay = true` | §14.1 TC-20 `Integration` + giới hạn tên khoá Redis; "Còn mở" chỉ TC-27 + TC-40 container thật (chủ `qa`, chặn release); §6.1/TC-53 bấm lại khi vẫn hấp thụ ⇒ 1b, `IsReplay = false` | `ShipmentManualReconcileService.cs:71-76`, `:142-156`; test `ShippingHubW212dHostTests.cs:1121`, `:1299`, `:1362`; `ShippingHubW212eHostTests.cs:882`, `:947` (NC-78…85) |
| D-550 (15/12/2026) | §3.2 #6/#10/#16, §5.2 :425: cờ `IsConfirmedByCarrier` chỉ là nhãn cần duyệt, đối soát xác nhận mọi mã → `Delivered`/`Returned` | Đối soát chỉ xác nhận khi cờ `true` của dòng hiệu lực, `false` ⇒ như `Pull`; §3.3, §6.1, §12, §14.3, TC-54 | ✅ `CarrierStatusMapper.cs:59-69`, `ShipmentReconciler.cs:369-376` |
| D-551 (15/12/2026) | §3.2 #14: mốc = `ProviderOccurredAtUtc ?? ReceivedAtUtc`, chặn cả đối soát xác nhận; §5.2 :359 mốc thô | Ngoại lệ đối soát `Delivered`/`Returned` chưa hấp thụ; mốc kẹp `min(…)`, `Local` ⇒ ném; §3.1, §12, Q3, TC-55/TC-56 | ✅ `Shipment.cs:300-313`, `:361-362` |
| D-552 (15/12/2026) | §5.2 `RawPayloadMasked`: che bằng regex (giá trị object/array của khoá nhạy cảm lọt); §6.3 không nói giới hạn trang job nhặt lại | A1: duyệt cây JSON, regex dự phòng (TC-57, Q15); B1: nợ chủ `be` ở §6.3/§14.1/§14.3 | A1 ✅ `ShipmentWebhookPayloadMasker.cs:77-171`; B1 ⬜ còn nợ, `ShipmentEventRetryJob.cs:173` vẫn lấy một trang |
| D-553 (Q15, 15/12/2026) | §15.1 Q15 `Open`: mẫu thử `D-552` ⑥ khoá `names` không khớp tập khoá trọn tên | Q15 `Resolved (D-553)`; §5.2 tập khoá nhận dạng số nhiều nhóm tên; TC-57 bỏ ⚠️, thêm ca (d) + NC | ✅ `ShipmentWebhookPayloadMasker.cs:34-38`; `ShippingHubWebhookMaskerTests.cs:331-335` |
| D-567 / D-610 (26/12/2026) | Không lưu mốc giao; module khác không có cổng đọc vận đơn đã giao | §5.2 cột `ProviderDeliveredAtUtc` + CHECK + 2 INDEX; §7.4 cổng `IDeliveredShipmentReader`; §8.1 #13; §11; TC-58, TC-59 | ⬜ kế hoạch `W32-2`, sau khi người ký lại; `Shipment.cs:302`, `:486-492` |

## Trạng thái triển khai

> Vai `be` ghi; số đo do `be` báo, ORCH chạy lại (🔶 tới khi ORCH xác nhận).

| Lát / lượt | Phiên | Đã làm | Chưa làm / hoãn có chủ | Lệch đã báo |
|---|---|---|---|---|
| `W21-2a` lượt 1 | N248 (`b170d4a7`) | `Domain.Shared`: enum `ShipmentEventStatus`/`ShipmentDiscrepancyKind`, mã `0201`–`0210`, `HostTenantKey`, tên index/trigger; map HTTP 10 mã ở Host + TC70 13 → 23 | — | — |
| `W21-2a` lượt 2 (nửa Domain) | N248 (`6e993d0b`; số đo ORCH ở `handover-n249.md` §1) | `ShipmentDeliveryStateMachine` (cạnh #1–#10, bảng #16 sinh tự động, `0205`); `Shipment.ApplyProviderEvent`/`ConfirmFromReconciliation`/`ClearPendingConfirm`/`OverrideStatus` (`0206` gồm `Cancelled` → `0208` → `0205`), 0 cột mới; entity `ShipmentEvent` (`Entity<Guid>, IMultiTenant`, `DanhDau`/`TangSoLanXuLy` chỉ từ `Received`), `CarrierStatusMapping` (`IsEffectiveOn` theo ngày UTC), `ShipmentDiscrepancy` (`MarkSeen`); `ShipmentCodComparer` (`Money.Equals`); `ShipmentWebhookPayloadMasker` (khoá nhạy cảm/PII, email, SĐT VN, chuỗi 12–19 số); `ShipmentEventKeys`; khoá `ReconcileRun`/`UnprocessedEventRetry`/`ShipmentOverride`; 10 Setting mới (8 ngưỡng + `WebhookIpAllowlist.ghn`/`.ghtk` rỗng). Build 0 lỗi / 8 cảnh báo cũ; test 4319/4321 (đỏ đúng 2 ca S37 đếm 8 khoá — `qa` đổi 8 → 18). **Lượt 2b**: đã áp `D-543` Q1 (`ProviderEventDecisionKind.Unchanged = 3` ở cuối, kiểm `T == S` ngay sau #14 ⇒ dòng `Applied`, 0 ETO; hấp thụ ⇒ 0 trường đổi; sửa tay `T == S` vẫn `0205`) + `D-544` (`ShipmentDiscrepancy.ActualStatus` thành `ShipmentStatus?`, bắt buộc với `StatusMismatch`/`WebhookOnly`; thêm `ActualCurrency`, `GetActualMoney()` đọc `ActualCurrency`); build 0 lỗi / 8 cảnh báo cũ, test 4319/4321 (vẫn chỉ 2 ca S37 đỏ); phần SRS/arch chờ `ba`/`arch` | Cấu hình EF + `DbSet` + migration + trigger (`W21-2b`); `Resolve`/đổi khung ánh xạ/`Approve` (`W21-2e`); method ghi kết quả đối soát trên `Shipment` (`ReconcileAttemptCount`/`LastReconciledAtUtc` — `W21-2d`); test TC-07ᴰ/08ᴰ/09ᴰ/10ᴰ/11ᴰ/28ᴰ/34ᴰ/35ᴰ/36ᴰ (`qa`) | §14.2 mẫu `ApplyProviderEvent(target, source)` trả `bool` + `IsDeliveryConfirmed` ≠ chữ ký arch §5.6 (as-built theo arch) — báo ORCH |
| `W21-2b` (EF 3 bảng + migration + trigger) | N249 (`3f14e6cc`) | `ShippingHubDbContextModelCreatingExtensions` 3 bảng (`ShpShipmentEvents`, `ShpCarrierStatusMappings`, `ShpDiscrepancies` — có `ActualCurrency`, `ActualStatus` nullable), 4 unique NND, 1 partial, CHECK `PayloadHash`, FK `Restrict`; migration `20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies` (+ hàm `shp_shipment_events_append_only()` + 2 trigger), áp DB dev bằng `DbMigrator` sau `pg_dump`. ORCH đo: unit 4711, integration 203/203 | 3 CHECK `ShpDiscrepancies` của `D-544` **không** có trong migration (Q13) | `ActualCurrency`/`ActualStatus` nullable chưa vào §5.2 — đã sửa v0.4.9 |
| `W21-2c1` (B1, đường vào) | N250 (`d5868499`) | `Domain/Webhooks`: `IShipmentWebhookVerifier` + `IShipmentWebhookVerifierFactory`, `WebhookVerificationContext`/`Result` (nguyên §6.1, dựng qua `Accept()`/`Reject(nhãn)`), `ProviderShipmentEvent`, `WebhookFailureReasons` (6 nhãn ↔ mã), `WebhookIpAllowlist` (IP/CIDR v4+v6, rỗng ⇒ chưa cấu hình), `ShipmentWebhookVerifierBase` (kích thước `0209` → IP `0207`/`0201` → token `FixedTimeEquals` `0207`/`0202` → chữ ký hãng; `VerifyAsync` không virtual). `Application/Webhooks`: `WebhookInbound`/`WebhookReceiveResult` (nguyên arch §3.2), `IWebhookTenantResolver` + `WebhookTenantResolver` (hằng `host` chung `ShippingHubConsts.HostTenantKey`; `ITenantStore` + `ITenantNormalizer`; mơ hồ ⇒ `0207` + log `Error`), `ShipmentWebhookVerifierFactory` (0 verifier đăng ký), `ShipmentWebhookReceiver` (B1: kích thước → hãng → tenant → IP/token → `ParseAsync` → `CanonicalJsonHasher.Bam` → masker → INSERT `Received` UoW `requiresNew`; `23505` theo tên `UxShipmentEventProviderEventId` ⇒ A1/E8, 0 dòng mới, `Accepted = true`), `ShippingWebhookTelemetry`. `shared/`: 7 tên metric + `All` + `KyHieuMetric` + instrument + `SetShippingShipmentsStuck`; `XC-005` §5.1 +7 dòng. 0 migration, 0 controller, 0 `[AllowAnonymous]`. Build 0 lỗi / 8 cảnh báo cũ; test 4709/4711 (đỏ đúng 2 ca số ghim metric — `qa` nâng) | Verifier thật GHN/GHTK (Q1); B2 `ShipmentEventProcessor` (`W21-2c2`); 5/7 metric chưa có điểm phát (vào `ChuaCoNoiPhat`, đóng ở `W21-2c2`/`W21-2d`); `ShippingHubProviderOptions.Webhook:HashToken` (cấu hình verifier hãng — lát thêm verifier thật); test TC-02/03/07/13/14/15/16/25/49/51 (`qa`) | `ITenantStore.FindAsync` nhận **tên đã chuẩn hoá** (`normalizedName`, ABP 10.7) — arch ghi `FindAsync(string name)`; as-built gọi qua `ITenantNormalizer`; xác thực chạy trong `CurrentTenant.Change(tenantId)` (Setting theo tenant); trùng/xung đột trả `ShipmentEventId = null` + `EventStatus = null` |
| `W21-2c2` (B2, xử lý) | N251 (`ca8883ca`) | `ShipmentEventProcessor.ProcessAsync` (bước 0 đọc trước + khoá `shipment-create` chờ 0 chỉ khi `Created`; đọc lại `Shipment` trước guard; `0205` bắt trong `xuLy`; flush trong `xuLy` cho E7; trần `≥`; enum `ShipmentEventProcessOutcome` 11 giá trị), `CarrierStatusMapper` (tenant → dòng dùng chung `Change(null)`, ngày UTC), `ShipmentDiscrepancyWriter` (đọc dòng mở trước, `23505` theo tên ⇒ `LastSeenAtUtc` UoW riêng rồi ném lại; metric chỉ dòng mới, sau commit), 4 ETO `INotificationEvent` + `ShipmentEtoFactory`; metric `received` (6/7 nhãn), `reconcile_discrepancy`, `status_skipped`, `lock_skipped`. ORCH đo: unit 4844 → 4873, integration 217 → 254, NC-23…38 đỏ → xanh | `unmatched`, 3 metric `ChuaCoNoiPhat` (`W21-2d`); ETO `ActualCurrency` (Q13); lý do `DeliveryFailed` (Q12); chưa test "vận đơn biến mất giữa bước 0 và 3" (`W21-4`) | 6 `docDeviation` (N251 #1a–f) + `XC-005` §5.1 dòng `received` — đã sửa v0.4.9 (SRS, `XC-005`); arch §5.2 bước 3/6/8 chờ vai `arch` (BA không ghi `*-arch.md`) |
| `W21-2d0` (3 CHECK + ETO + migration, `D-545` Q13) | N252 (`8bbc6b71`) | ✅ 3 hằng `ShippingHubConsts.CheckNames.DiscrepancyActualStatus`/`DiscrepancyActualCurrency`/`DiscrepancyActualAmountCurrency` (`ShippingHubConsts.cs:164-167`) + `HasCheckConstraint` ×3 (`ShippingHubDbContextModelCreatingExtensions.cs:362-371`, §5.2) + migration EF `20261214091433_Added_ShippingHub_DiscrepancyChecks` (đã áp DB dev) + `ShipmentDiscrepancyFoundEto.ActualCurrency` ở cuối + factory chép (§7.1). ORCH đo: unit 4873 → 4879, integration 254 → 285, NC-39…42 đỏ → xanh | — | — |
| `W21-2d` (B3 đối soát + job nhặt lại + cờ worker, `D-546`) | N253 (`938239a0`) | ✅ `CarrierShipmentStatusResult.Reason` (cuối, bộ nhớ) + cổng `IShippingCarrierStatusReader` (0 reader thật); `ShipmentReconciler` (vị từ S25 → reader → thất bại/trần `StuckInTransit` → áp + `WebhookOnly`/`AmountMismatch`/`UnmappedStatusCode`, 23505 theo tên, metric sau commit); `ShipmentReconcileJob` + `ShipmentReconcileWorker` (khoá `ReconcileRun` → guard → `shipment-create`, ghi `StuckInTransit` khi quá hạn, gauge `stuck`); `ShipmentEventRetryJob` + `ShipmentEventRetryWorker` (≤ 200 dòng/tenant/nhịp, `Unmatched` `0204`); `ShippingHubWorkersOptions` + cờ `ShippingHub:Workers:Enabled` (3 worker, Development `true`); `ReconcileResultDto` + `ShipmentReconcileOutcome`; `ChuaCoNoiPhat` 0 tên `shipping_*`. Số đo (commit `938239a0`, testplan): unit 4879 → 4935, integration 285 → 330, NC-43…54 đỏ → xanh | Reader thật GHN/GHTK (Q1, ca hợp đồng `Reason`); TC-27, TC-20/TC-40 hai process; đường tay ⇒ `W21-2e` | Chú thích lớp `CarrierShipmentStatusResult.cs:8` còn câu "không có trường lý do" (cũ trước `D-546`) — việc `be` |
| `W21-2e` lượt 1 + 2 (code) + test `qa` | N254 code (`d6b6d55a`) · N255 test (`fe69c14c`, `1cca5ed3`, `c94b9119`, `7c078796`) | 8 DTO `ShipmentDeliveryDtos.cs` (2 `[DisableAuditing]`, `D-548` (1)); `ShipmentManualReconcileService` (`TriggerReconcileAsync`: 1b `:70-77` → `shipment-create` chờ 0 → guard); `ShipmentOverrideService`; `ShipmentDeliveryAdminService` (sự kiện, lệch + khoá `DiscrepancyResolve`, ánh xạ + 2 chặn `400`, duyệt); `ShippingHubLockKeys.DiscrepancyResolve` (`:47-49`); method `ShipmentAppService` + `ShipmentController`. Test N255: TC-31 đường tay, TC-53 (a)–(g) mức app service, TC-39 đường tay, ca `Q14_…`, ca `D-548` (1)–(5) + ⑥ (§14.1 "Đã phủ ở N255"). Số đo (testplan, 🔶 tới khi ORCH xác nhận): unit 4935 → 5108, integration 330 → 360, NC-55…NC-67 đỏ → xanh | 4 khe N255 đã đóng ở N257 `W21-4` (§14.1 "Đã phủ ở N257", NC-78…85). Nợ hiện tại (chủ `qa`, chặn release, không chặn F5/`dong-wp`, `D-549`): TC-27 (fixture PostgreSQL cô lập); TC-40 mức dừng/bật container Redis thật (fixture Redis riêng). Ngoài `D-549`: Playwright + tương tác panel (§10, nợ `qa`, `D-537`) | — |
| `W21-4` sửa P2 review (`D-550` C1, lát 2/3) | N257 (chưa commit) | 🔶 `CarrierStatusMapper.ResolveAsync` trả `CarrierStatusResolution(InternalStatus, IsConfirmedByCarrier)?` từ CÙNG một dòng hiệu lực (luật chọn dòng giữ nguyên); `ShipmentEventProcessor` chỉ dùng `InternalStatus`; `ShipmentReconciler.ApplyInUnitOfWorkAsync`: đích `Delivered`/`Returned` mà cờ `false` ⇒ `ApplyProviderEvent(target, Pull, …)` (`PendingConfirmation`/`IgnoredStale`/`Unchanged`; 0 `ConfirmedAtUtc`, 0 ETO `Delivered`/`Returned`, `StatusSource` không đổi) + log `Warning` (provider, shipmentId, runId, mã thô, đích), dòng sổ `reconcile:*` mang trạng thái kết cục, `MappedStatus = target`; đích khác không đọc cờ. 0 metric, 0 enum, 0 DTO, 0 migration. Số đo: build 0 lỗi (sản phẩm) / 8 cảnh báo cũ; unit 5108/5108 | Ca test mới TC-54 + NC của cờ (chủ `qa`); `test/eCommerce.IntegrationTests` cần sửa biên dịch ở `TraAsync` (`ShippingHubWebhookB2HostTests.cs:1081`, kiểu trả `CarrierStatusResolution?`) và đặt cờ `true` ở `BoMappingAsync` (3 tệp host) cho các ca đối soát kỳ vọng `Applied` `Delivered`/`Returned` | — |
| `WP-32` `W32-2` lát 2a (mốc giao, `D-567`, `D-610`) | N312 (chưa commit) | 🔶 Cột `ShpShipments.ProviderDeliveredAtUtc` + CHECK `CK_ShpShipments_ProviderDeliveredAt` + 2 index partial (§5.2), migration EF `20261226134601_Added_ShippingHub_ProviderDeliveredAt`, đã áp DB dev bằng `DbMigrator` sau `pg_dump`; ghi cột trong `Shipment.XacNhanDoiSoat`; `ShipmentReconciler` log một `Warning` sau commit khi mốc hãng trước lúc tạo vận đơn; cổng `IDeliveredShipmentReader` + `DeliveredShipmentReader` (§7.4) | — (test TC-58, TC-59 `qa` đã ghi vào `test/**`: unit 6218/6218, integration lọc `~ShippingHub` 449/449) | — |

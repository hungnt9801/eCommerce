# `SHP-001` — Adapter GHN: tính phí và tạo vận đơn

> ⚠️ **HAI CẢNH BÁO PHẢI ĐỌC TRƯỚC KHI REVIEW TÀI LIỆU NÀY** (kế thừa từ tài liệu khác, **có bằng chứng trong repo**):
>
> **1. GHN đổi COD bắt buộc OTP ⇒ KHÔNG tự động hoá được.** Bằng chứng: `docs/implementation-plan.md:199`
> (*"đổi COD ở GHN cần **OTP** ⇒ có bước thủ công"*) và `docs/implementation-plan.md:426`
> (*"`SHP-003` | **COD**: thu hộ, đổi COD (⚠️ GHN cần OTP)"*), `docs/business-modules-proposal.md:548`.
> ⇒ Hệ quả **cứng cho tài liệu này**: `SHP-001` **chỉ truyền** `cod_amount` tại thời điểm tạo vận đơn;
> **cấm** expose bất kỳ method/endpoint nào *đổi* COD (xem **ADR-07**, **BR-SHP-001-014**).
>
> **2. GHTK phải xác minh địa chỉ 2 cấp TRƯỚC khi gửi.** Bằng chứng: `docs/implementation-plan.md:290`
> (*"GHTK chưa xác nhận địa chỉ 2 cấp — mức **cao** — hỏi GHTK trước khi chốt mô hình địa chỉ"*),
> `docs/implementation-plan.md:338` (*"GHTK làm sau, cần xác minh địa chỉ 2 cấp trước"*) và
> `docs/business-modules-proposal.md:546` (*"GHTK vẫn dùng payload 3 cấp `province`/`district`/`ward` và
> **KHÔNG tìm thấy** cờ tương đương `is_new_to_address`"*).
> ⇒ Hệ quả **cứng cho tài liệu này**: abstraction của `SHP-001` **không được** nhốt mô hình địa chỉ của GHN
> vào hợp đồng dùng chung (xem **ADR-06**).

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `SHP-001` |
| **Module** | **ShippingHub** — dự kiến tạo mới `modules/ShippingHub/eCommerce.ShippingHub.{Domain.Shared, Domain, EntityFrameworkCore, Application.Contracts, Application}` (5 project — `D-515` (3), S5) (hiện **chưa tồn tại** — xem §15.2 **F1**). Khuôn đặt tên project theo `docs/structure-and-techstack.md:87`–`95` |
| **Giai đoạn** | **GĐ3 của `05`** (`D-69`; `docs/agents/anh-xa-lo-trinh-d69.md:28`) — lộ trình cũ ghi GĐ2 (`docs/implementation-plan.md:194`, `:199`) chỉ còn là lịch sử |
| **Ưu tiên** | **Must have** (không có nó thì đơn **không có mã vận đơn** ⇒ `SAL-003` **không** chuyển được trục thực hiện `Packing → AwaitingPickup` — `FulfillmentStatus.Packing = 2`, `AwaitingPickup = 3`, `Packed = 13` trong `src/eCommerce.Domain.Shared/Enums.cs:151-210`; đơn giữ **4 trục**, `FulfillmentStatus` **18 giá trị** theo `D-08`; `docs/features/sales/sal-003-state-machine-4-truc.md:237`) |
| **Trạng thái** | 🟡 `Draft` — chờ review |
| **Người viết / người review** | *(điền)* / **Kiến trúc trưởng + người đã liên hệ GHN** |
| **Phiên bản / ngày** | `v0.5.23 — 14/12/2026` (v0.5.23 sửa P3 #29/#30 của `docs/reviews/SHP-002-docreview.md` vòng 4 — §8.2 #6/#10 as-built, N247/W21-1); `v0.5.22 — 14/12/2026` (v0.5.22 sửa P3 #22 của `docs/reviews/SHP-002-docreview.md` vòng 3 — tên ca `BR023_Workers_*` ở §6.4, N247/W21-1); `v0.5.21 — 14/12/2026` (v0.5.21 áp `D-534` cờ `ShippingHub:Workers:Enabled` + `D-535` `RateSyncPeriodSeconds` "đã khai, chưa có job đọc" — N247/W21-1, chờ DOCREV G1); `v0.5.20 — 14/12/2026` (sửa sau tạm duyệt `D-513`, chờ DOCREV kiểm nhanh — `D-141`, `D-513` (1); v0.5.9 áp D-518 khớp code `W20-2d`; v0.5.10 khớp as-built `W20-2e` — S19…S21; v0.5.11 áp `D-519` — S22; v0.5.12 áp `D-520` — `ShipmentDto.canCancel`; v0.5.13 áp `D-521`/`D-522`/`D-523` — hàm dựng, ETO, `AddressModel`, sắp xếp, khoá, metric; v0.5.14 áp `D-524` — `0103` FE map thông điệp, TC-70; v0.5.15 áp `D-525` — route `/api/v1/shipping`; v0.5.16 áp `D-526`…`D-530` — ước tính, hãng, bảng giá, metric `W20-2g`; v0.5.17 as-built `W20-2h` — gauge `pending_submit`, TC-73/80 + integration TC-05/09/32/49; v0.5.18 as-built FE `W20-3` — §10, §6.2, Q27/Q28; v0.5.19 áp `D-531` — Q27 (a), Q28 (a) `CorrelationId` ở khối lỗi, `W20-3` lượt 3; v0.5.20 áp `D-532` — E8 nợ có chủ "Pha 1 chưa có nguồn ước tính", huỷ bọc khoá `shipment-create`, mô phỏng chỉ khi `AllowSimulation = true`) |
| **Tài liệu liên quan** | `SHP-002` (webhook trạng thái vận đơn & đối soát — **tiêu thụ** `ShpShipments` do tài liệu này tạo) · `SHP-003` (COD, ⚠️ GHN đổi COD cần OTP) · `SHP-004` (adapter GHTK, ⚠️ địa chỉ 2 cấp) · `XC-001` (Money) · `XC-002` (outbox/inbox, idempotency) · `XC-003` (khoá phân tán) · `XC-004` (phân quyền/tenant) · `XC-005` (log/metric) · `SAL-002` (đặt hàng) · `SAL-003` (state machine 4 trục) · `REC-003` (đối soát COD) · `CAT-001` (cân nặng SKU) · `docs/structure-and-techstack.md` |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `SHP-001` chốt **cách hệ thống gọi API GHN** để làm đúng **hai việc**: (a) **tính phí vận chuyển**,
(b) **tạo vận đơn** và nhận **mã vận đơn** từ hãng. Hai việc này đi qua **một cổng adapter duy nhất**
(`IShippingCarrierProvider` + factory) để `SHP-004` (GHTK) cắm vào mà **không sửa lõi**, và để
`PaymentHub`/`ChannelHub` giữ nguyên khuôn đã có trong repo.

**Vì sao tài liệu này phải tồn tại (không phải thủ tục):** tạo vận đơn là **ghi dữ liệu ra một hệ thống KHÔNG
rollback được cùng transaction của ta**. Đây là loại lỗi mà transaction DB **không cứu được**:

| Nếu làm sai | Hệ quả thật |
|---|---|
| Gọi API tạo vận đơn **trong** transaction DB rồi transaction rollback | Hãng **đã** tạo vận đơn thật, ta **không** có mã vận đơn ⇒ shipper tới lấy hàng mà hệ thống không biết ⇒ trạng thái đơn treo vĩnh viễn |
| Retry tạo vận đơn **không có khoá ổn định** | **2 vận đơn thật** cho 1 đơn hàng ⇒ hãng tính phí 2 lần, lấy hàng 2 lần, COD bị nhân đôi ở khâu thu hộ |
| Lấy phí ước tính nội bộ rồi **không** đối chiếu với phí hãng báo lúc tạo vận đơn | Thu khách **thiếu** tiền ship; sai lệch chỉ lộ ra ở `REC-003` (đối soát COD bằng file Excel thủ công — `docs/implementation-plan.md:200`) |
| Tự động hoá **đổi COD** như một API thường | 🚨 GHN **bắt buộc OTP** ⇒ luồng sẽ dừng giữa đường, hoặc tệ hơn là bị "vá" bằng cách bỏ qua OTP |

**Phạm vi:**
- ✅ Cổng adapter hãng vận chuyển (`IShippingCarrierProvider`) + factory chọn theo `ProviderCode`.
- ✅ **Tính phí**: gọi API hãng (nguồn sự thật) + bảng giá nội bộ để **ước tính** trước khi đặt hàng.
- ✅ **Tạo vận đơn**: sinh khoá chống trùng **ổn định**, gọi hãng **ngoài transaction**, lưu mã vận đơn + phí thật.
- ✅ **Huỷ vận đơn trước khi hãng lấy hàng** (khớp guard `Created → Cancelled` của `SHP-002` §3.2 dòng #2).
- ✅ Entity `Shipment` (+ 4 bảng danh mục/nhật ký) — **`SHP-002` chỉ đọc & cập nhật trạng thái**, không tạo bảng mới.
- ✅ **Idempotency ở mọi biên vào** (API tạo vận đơn, job thử lại) theo hợp đồng `XC-002`.
- ✅ **Khoá phân tán** cho thao tác tạo vận đơn theo đơn hàng + job đồng bộ bảng giá.
- ✅ Phát `ShipmentCreatedEto` / `ShipmentCreationFailedEto` qua **outbox**.
- ✅ Tiền theo `XC-001`: `decimal` + `Money`, **cấm so `==` trên tiền**, ra biên hãng là **số nguyên**.
- ✅ Metric + log + `CorrelationId` theo `XC-005`.
- ✅ **Một hợp đồng địa chỉ trung tính** mang **cả** 2 cấp (mới) **và** 3 cấp (cũ) — vì GHN đã có cờ
  `is_new_to_address` còn GHTK thì **chưa xác minh** (`docs/business-modules-proposal.md:513`, `:546`).

**Không nằm trong phạm vi:**
- ❌ **Nhận webhook trạng thái & đối soát chủ động** — thuộc `SHP-002`. Tài liệu này **chỉ** tạo vận đơn và
  **trả** `ProviderTrackingCode` cho `SHP-002` dùng làm khoá đối chiếu.
- ❌ **Nghiệp vụ COD**: thu hộ, **đổi COD (⚠️ GHN bắt buộc OTP)** — thuộc `SHP-003`. `SHP-001` **chỉ truyền**
  `cod_amount` đã được Sales chốt, và **cấm** expose method đổi COD (**ADR-07**).
- ❌ **Adapter GHTK** (địa chỉ 2/3 cấp, ⚠️ chưa xác minh) — thuộc `SHP-004`. Tài liệu này **chỉ định nghĩa**
  hợp đồng mà `SHP-004` phải cài.
- ❌ **Master data địa chỉ và ánh xạ mã hãng** (tỉnh/phường, `AddrCarrierMappings`) — thuộc module **`Address`** (đã có: `modules/Address/`,
  `eCommerce.slnx:3-8`). `SHP-001` **không** có bảng ánh xạ riêng và **không** tự truy vấn `AddrCarrierMappings`: mã địa chỉ hãng
  **chỉ** lấy qua các cửa của `eCommerce.Address.Application.Contracts`: `ResolveCarrierAddressCodeAsync` (`D-89`, nhận Guid đơn vị) và, cho đường **theo đơn**, `ResolveCarrierAddressCodeByCodeAsync` (`D-110`, nhận khoá tự nhiên `(SchemaVersion, cấp, mã)`) — ⬜ kế hoạch WP-15, chưa có trong code (grep `*.cs` = 0).
  Địa chỉ **kho gửi** vẫn là cấu hình theo hãng (§6.4), không phải master data — đúng `docs/business-modules-proposal.md:517`.
- ❌ **RMA/trả hàng đơn giao vận** (hàng hoàn qua hãng) — thuộc `SAL-006`, làm **cùng đợt vận chuyển** (`D-70` H1); `SHP-001` chỉ tạo/huỷ vận đơn **đi**.
- ❌ **Đối soát COD theo "phiên" / import file Excel** — thuộc `REC-003` (`docs/implementation-plan.md:200`).
- ❌ **Sửa state machine 4 trục của đơn** — thuộc `SAL-003`. Ta phát ETO, Sales tự quyết định.
- ❌ **Read-model/báo cáo** — thuộc `REP-001`/`REP-003`.
- ❌ **Tích hợp máy in nhãn / phần cứng** — chỉ **trả về** nội dung nhãn nếu hãng cung cấp qua API.
- ❌ **Ghi nhận doanh thu/kế toán** — thuộc `EINV-001`/`ACC-001`.
- ❌ **Retry/backoff tầng hạ tầng** (DLQ, phát lại) — dùng lại `XC-002`, không định nghĩa lại.

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **ADR-01** | **Một cổng adapter hãng vận chuyển** `IShippingCarrierProvider` + `IShippingCarrierProviderFactory`; app service **chỉ** biết interface | (a) gọi HTTP GHN thẳng trong app service · (b) một `switch (providerCode)` khổng lồ · (c) **interface + factory** | Khuôn này **đã có thật** trong repo: `IPaymentProvider` (`modules/PaymentHub/eCommerce.PaymentHub.Domain/Payments/IPaymentProvider.cs:58`), `IChannelConnector` (`modules/ChannelHub/eCommerce.ChannelHub.Application.Contracts/Connectors/IChannelConnector.cs:122`), `ChannelConnectorFactory` (`modules/ChannelHub/eCommerce.ChannelHub.Application/Connectors/ChannelConnectorFactory.cs:9`). Đi theo khuôn ⇒ `SHP-004` chỉ thêm 1 class + 1 dòng | `SHP-001` **không** được chứa chi tiết GHN trong tầng app service; mọi thứ riêng của GHN nằm **sau** interface |
| **ADR-02** | 🚨 **Gọi API hãng NGOÀI transaction DB**: 3 pha rời (ghi ý định → gọi hãng → ghi kết quả) | (a) gọi hãng trong transaction · (b) gọi trước rồi ghi 1 lần · (c) **3 pha rời** | Pha (a): hãng tạo vận đơn thật rồi ta rollback ⇒ **mất mã vận đơn** (bảng §0). Pha (b): ta chết sau khi hãng tạo ⇒ **không có dấu vết ý định** ⇒ không thể tra ngược. Pha (c) giữ **transaction ngắn** và để lại **bằng chứng trước khi gọi** | Phải chấp nhận: DB có thể có `Shipment` ở trạng thái `Submitting` mà chưa biết kết quả ⇒ **cần job quét** `Submitting` quá N phút (§4.2, §12) |
| **ADR-03** | **Khoá chống trùng ổn định** `ClientOrderCode` = **hàm thuần** của `(OrderId, Generation)`: `"{orderId:N}-{generation}"` (`D-109`), sinh **một lần** ở Pha 1, **lưu DB trước** khi gọi hãng; gọi lại dùng **đúng** giá trị cũ. `Generation` **chỉ** tăng khi tạo `Shipment` **mới** cho đơn; `attemptNo` **không** vào mã gửi hãng | (a) `Guid.NewGuid()` mỗi lần gọi · (b) mã theo `(tenantId, orderId, attemptNo)` · (c) mã chỉ theo `(tenantId, orderId)` · (d) **hàm thuần `(OrderId, Generation)`** (`D-109`) | `XC-002` **BR-XC-002-007** cấm `Guid.NewGuid()` cho mỗi lần gọi; `XC-002` §7.3 ghi rõ khoá phải **ổn định qua retry**. (b) mã đổi theo `SubmitAttemptCount` ⇒ trái BR-003. (c) GHN gửi lại mã đã dùng thì **trả `order_code` cũ** ⇒ tạo lại sau `Cancelled` nhận về vận đơn **đã huỷ im lặng**. (d) đúng ở cả hai khả năng hãng xử lý mã của đơn đã huỷ (**chưa xác minh**). GHN `client_order_code`: *"unique per shop. Max 50"* (`developer.ghn.vn`, tra 18/11/2026 — nguồn `D-109`) ⇒ mã ≤ 43 ký tự vừa giới hạn; `tenantId` không vào chuỗi vì `OrderId` là GUID duy nhất toàn hệ. Có **2 hàng rào**: unique index ở DB + hãng trả lại vận đơn cũ khi mã trùng | ⚠️ Phụ thuộc hãng **thật sự** chống trùng theo mã đơn phía ta — GHN docs nói có, **chưa kiểm chứng** bằng sandbox (§15.1 Q3). Nếu hãng **không** chống trùng ⇒ hàng rào duy nhất là DB của ta ⇒ phải **tuyệt đối** không sinh mã mới khi retry cùng `Shipment`. **Mọi** adapter (`SHP-004` GHTK) dùng **đúng** hàm này (§7.3) |
| **ADR-04** | **Phí hãng là NGUỒN SỰ THẬT** tại thời điểm tạo vận đơn; bảng `ShpShippingRates` nội bộ **chỉ để ước tính** | (a) chỉ dùng bảng giá nội bộ · (b) chỉ gọi API hãng · (c) **cả hai, hãng là chốt** | (a) sai khi hãng đổi biểu phí/phụ phí ⇒ thu thiếu tiền. (b) làm mỗi lần hiển phí ở checkout đều gọi hãng ⇒ tốn quota, chậm. (c) cho phép ước tính nhanh và **vẫn** chốt bằng số thật | Mọi lệch phí **phải** được **ghi nhận** (không tự sửa số của hãng — kế thừa `SHP-002` BR-SHP-002-007). Cần bảng `ShpShippingRates` + job đồng bộ. Ở WP-20 bảng giá **chỉ đọc/nhập/hiển thị** (`GET rates`, `POST rates/import`), **chưa** vào đường ước tính (`D-526`). ⬜ **Nợ có chủ (`D-532`):** WP-20 **chưa có nguồn "phí tạm tính đã hiển thị"** đi vào Pha 1 ⇒ `estimatedShippingFee = null` (`ShipmentAppService.cs:244`); code so lệch (E8) giữ nguyên nhưng chỉ chạy khi `Shipment` đã mang ước tính; **cấm** lấp bằng cache ước tính ở đường tạo (BR-024). Mở lại: §15.1 Q29 |
| **ADR-05** | Tiền: `decimal` + `Money`; ra biên hãng chuyển sang **số nguyên VND** (hàm đổi ở ShippingHub ⬜ chưa có — Q17 `D-114`: COD lẻ ⇒ NÉM); **cấm** `==` trên tiền | (a) `double` · (b) `decimal` trần · (c) **`Money`** | `XC-001` BR-XC-001-003/007/008. Tiền lệ **thật trong repo**: `VnPayPaymentProvider` nhân 100 bằng `decimal.Round(..., MidpointRounding.AwayFromZero)` và **không** dùng `double` (`modules/PaymentHub/eCommerce.PaymentHub.Application/Providers/VnPayPaymentProvider.cs:113`) | 🔶 **`Money`/`MoneyAllocator` ĐÃ có** (`shared/eCommerce.Kernel/Money/Money.cs:23`, `MoneyAllocator.cs:21`; project `eCommerce.slnx:87`) nhưng `Money` là `sealed class` (factory `Cua`/`Vnd` — `Money.cs:36,39`), **không** có `ToMinorUnits()`/`Money.Of`, **không** tự làm tròn (`Money.cs:19-21`, `IRoundingPolicy` — `RoundingPolicy.cs:11`) ⇒ hàm đổi `decimal → long` là ⬜ kế hoạch (Q17). Cột DB vẫn `numeric(18,4)` + `char(3)` như `modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:33-36` |
| **ADR-06** | **Hợp đồng địa chỉ TRUNG TÍNH** mang **cả 2 cấp và 3 cấp** + cờ "địa chỉ kiểu mới"; **map riêng trong adapter** | (a) hợp đồng chỉ có 2 cấp (mô hình mới) · (b) hợp đồng chỉ có 3 cấp (mô hình cũ) · (c) **trung tính, mang cả hai** | GHN đã thích ứng bằng cờ `is_new_to_address`/`is_new_from_address`/`is_new_return_address` (`docs/business-modules-proposal.md:513`–`514`) **nhưng** GHTK vẫn dùng `province`/`district`/`ward` và **chưa tìm thấy** cờ tương đương (`:546`), và quyết định đã chốt là **hỗ trợ CẢ HAI** (`:658`) | Hợp đồng dùng chung **không** được có `IsNewToAddress` kiểu GHN; trường "kiểu địa chỉ" là **dữ liệu cấu hình theo hãng** ⇒ `SHP-004` thêm adapter **không** phải sửa `SHP-001` |
| **ADR-07** | **KHÔNG có API đổi COD.** `SHP-001` **chỉ nhận** `cod_amount` lúc tạo vận đơn; đổi COD là **quy trình thủ công có OTP** (`SHP-003`) | (a) làm API đổi COD gọi thẳng hãng · (b) **không** làm, chuyển `SHP-003` | 🚨 GHN **bắt buộc OTP** để đổi COD (`docs/implementation-plan.md:199`, `:426`; `docs/business-modules-proposal.md:548`). Nếu ta expose API "đổi COD" thì hoặc **luồng dừng giữa đường**, hoặc có người sẽ "vá" bằng cách bỏ OTP ⇒ **thao tác tiền không có xác thực** | Màn hình vận đơn **không** có nút "sửa COD" (chỉ có nút "Yêu cầu đổi COD" ghi nhận yêu cầu cho người vận hành — thuộc `SHP-003`) |
| **ADR-08** | **Khoá phân tán chỉ ở 2 chỗ**: tạo **và huỷ** vận đơn theo `(tenantId, orderId)` (cùng một khoá `shipment-create` — huỷ thêm ở `D-532`) và job đồng bộ bảng giá; **DB là hàng rào cuối** | (a) khoá ở mọi lời gọi API hãng · (b) **không** khoá gì · (c) **2 chỗ như trên** | `XC-003` D2: *"bỏ lock đi, DB có chặn không?"*. Khoá mọi lời gọi ⇒ lời gọi thứ 3 hết timeout và bị hãng coi là lỗi. Khoá **không** thay được unique index (đúng `XC-003` §7.3) | Lock **không reentrant** (`XC-003` D6) ⇒ **cấm** acquire lồng; khoá là **lease Medallion tự gia hạn** khi còn giữ, nhả khi dispose — **không** có TTL cấu hình (`D-523` (10), §8.2) |
| **ADR-09** | Bảng `ShpShipments` do **`SHP-001` tạo**; `SHP-002` **chỉ đọc và cập nhật trạng thái** | (a) mỗi tài liệu tự định nghĩa bảng riêng · (b) **một bảng, một chủ sở hữu** | `SHP-002` §5.2 đã định nghĩa **đầy đủ** cột cho `ShpShipments` và ghi rõ *"do `SHP-001` tạo, `SHP-002` cập nhật trạng thái"*. Hai định nghĩa song song ⇒ **hai nguồn sự thật** cho cùng một bảng (đúng loại lỗi `XC-003` F1/F2) | ⚠️ **Cột của `ShpShipments` phải KHỚP `SHP-002` §5.2**; nếu `SHP-001` cần thêm cột ⇒ **sửa `SHP-002` trước**, không tự thêm |
| **ADR-10** | Mã lỗi **do module sở hữu**: `ShippingHubErrorCodes` dạng `eCommerce:Shipping:NNNN` | (a) khai ở `eCommerceConsts.ErrorCodes` của app · (b) **ở module** | Quy ước bất biến: *"module sở hữu entity/hằng số của mình, module gọi app BỊ CẤM"* (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:802`–`858`, ví dụ `:809`). Khuôn **đã có thật**: `TaxErrorCodes` (`modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs:10`) và `ChannelHubErrorCodes` (`modules/ChannelHub/eCommerce.ChannelHub.Domain/ChannelHubConsts.cs:36`) | Mã lỗi theo dải trăm của từng tài liệu — **không** đánh số chồng (§6.3, Q7 `D-114`: `SHP-001` = `01xx`) |
| **ADR-11** | Cấu hình hãng trong `ShippingHubOptions` (`BaseUrl`, token, `ShopId`, `EnableLiveCalls`, `AllowSimulation` — `D-532`), **cấm** hard-code | (a) hard-code endpoint · (b) **options + configuration** | `docs/design-doc-guidelines.md:154` (quy tắc 8) cấm hard-code endpoint NCC. Khuôn **đã có thật**: `ChannelHubOptions` + `ShopeeOptions.EnableLiveCalls` (`modules/ChannelHub/eCommerce.ChannelHub.Application/ChannelHubOptions.cs:47`), đăng ký tại host (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:263`–`264`) | `EnableLiveCalls = false` **và** `AllowSimulation = true` cho phép chạy **toàn bộ luồng** (lock, outbox, ETO) mà **không cần credential** GHN — gần cách `ShopeeConnector` đang làm (`modules/ChannelHub/eCommerce.ChannelHub.Application/Connectors/ShopeeConnector.cs:80`–`87`). **Mặc định an toàn (`D-532` #4):** `AllowSimulation` mặc định `false` ⇒ `!EnableLiveCalls && !AllowSimulation` trả `Configuration` + `0101`, 0 HTTP — quên bật `EnableLiveCalls` ở production hiện ra `0101` thay vì `Created` giả + ETO thật; chỉ `appsettings.Development.json` của Host bật (§6.4) |
| **ADR-12** | `[Authorize]` ở **cấp CLASS** cho mọi app service; **không** có endpoint vô danh trong `SHP-001` | (a) `[Authorize]` ở từng method · (b) **cấp class** | `XC-004` D3 + BR-XC-004-001; bài học thật đã ghi trong code: `ChannelAppService` đặt `[Authorize]` cấp class **có chủ ý** vì *"GetShopsAsync từng là API CÔNG KHAI"* (`src/eCommerce.Application/Channels/ChannelAppService.cs:21`–`28`) | ⚠️ Endpoint webhook của `SHP-002` là **ngoại lệ `[AllowAnonymous]`** và **chưa** nằm trong allowlist đã chốt của `XC-004` Q1 (`docs/features/cross-cutting/XC-004-xac-thuc-phan-quyen-tenant.md:505`) ⇒ **xung đột phải xử lý** (xem §15.2 **F4**) |

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `SHP-001` |
| **Use Case Name** | Lấy phí vận chuyển và tạo vận đơn tại hãng (GHN) **không tạo trùng, không mất mã vận đơn** |
| **Description** | *"Là hệ thống bán hàng, tôi muốn biết phí vận chuyển để thu đúng tiền của khách, và muốn tạo được vận đơn thật ở hãng để shipper tới lấy hàng — nhưng tôi KHÔNG muốn tạo 2 vận đơn cho 1 đơn, cũng KHÔNG muốn hãng đã tạo vận đơn mà hệ thống tôi không biết."* |
| **Actor(s)** | **Nhân viên kho/CSKH** (bấm tạo vận đơn) · **Khách hàng** (nhận phí ước tính ở checkout) · **Job thử lại** (hệ thống) · **GHN** (hệ thống ngoài) · **Quản trị** (cấu hình hãng, bảng giá) |
| **Priority** | **Must have** |
| **Trigger** | (a) checkout cần **ước tính phí** để hiển thị cho khách; (b) đơn đã được xác nhận ⇒ kho bấm **"Tạo vận đơn"**; (c) job thử lại quét `Shipment` ở trạng thái `Submitting` quá N phút; (d) CSKH **huỷ vận đơn** trước khi hãng lấy hàng |
| **Pre-Condition(s)** | • **Tenant hiện tại** (`TenantId` từ `ICurrentTenant`) — bắt buộc.<br>• **`ChannelCode`** lấy từ **đơn hàng** (`modules/Sales/eCommerce.Sales.Domain/Order.cs:19`), **không** từ payload hãng; `ChannelCode` quyết định bảng giá/kênh hiển thị phí.<br>• **Đơn hàng tồn tại** và có **dòng hàng** (`Order.cs:183`; `OrderLine.Quantity` hiện `int` — `Order.cs:832`, nâng `decimal(18,3)` theo `D-31` là việc của WP số lượng) để tính **cân nặng**. Nguồn cân nặng (Q5, `D-114`): **trước hết** `Order.WeightGram` (`Order.cs:130`, ghi qua `DatVanChuyen`); khi `null` **hoặc `0`** ⇒ `Σ` cân nặng SKU × số lượng đọc qua interface của Sales; thiếu cân nặng của một SKU ⇒ **NÉM** (không điền cân mặc định). Cân nặng SKU là `Product.WeightGram` (`modules/Catalog/eCommerce.Catalog.Domain/Product.cs:78`, mô hình `D-07`: `ParentId` + `ProductUnit`); `ProductVariant.WeightInGrams` (`Product.cs:512`) chỉ là đường **cũ** cho dòng còn `ProductVariantId` (`Order.cs:816`). **Không** dùng `VariantId` làm khoá tra cân nặng.<br>• **Hãng đã được cấu hình** (`ShippingHubOptions.Providers["ghn"]`: `BaseUrl`, token, `ShopId`, `FromAddress`, `EnableLiveCalls`, `AllowSimulation`). Thiếu ⇒ **fail-closed**, **không** dùng giá trị mặc định (§12).<br>• **Địa chỉ nhận = snapshot giao hàng trên đơn** (`D-108`): tên + SĐT người nhận + bản sao các trường `DiaChiSnapshotDto` (`modules/Address/eCommerce.Address.Application.Contracts/AddressContracts.cs:41-54`) do **Sales** sở hữu (`SAL-002`, đóng nợ `ADDR-004` F9/Q6) và `SHP-001` đọc qua **một** interface hợp đồng ở `eCommerce.Sales.Application.Contracts` (tên gợi ý `IOrderShippingDirectory`, ⬜ **kế hoạch** — `Order` hiện **chưa** có trường địa chỉ giao: grep `Address\|DiaChi` trong `modules/Sales/**/*.cs` = 0, 18/11/2026). Đơn **thiếu** snapshot (hoặc thiếu tên/SĐT/cấp xã) ⇒ **NÉM** `DonChuaCoDiaChiGiao` (§6.3) **trước Pha 1**. Snapshot phải hợp lệ theo **mô hình địa chỉ của hãng** (2 cấp **hoặc** 3 cấp — hỗ trợ **cả hai** theo Q1, `D-114`/`D-80`/`D-95`; mô hình riêng từng hãng: `SHP-004-Q1`) và tra được mã hãng qua **cửa mã** `ResolveCarrierAddressCodeByCodeAsync` (`D-110`, ⬜ WP-15): nhận **đúng** `SchemaVersion` + cấp + mã của snapshot, `Address` tự tra đơn vị rồi gọi cùng hàm thuần `D-89`; `SHP-001` **không** cầm Guid đơn vị, **không** tra theo `ShippingAddressId`.<br>• `CorrelationId` được sinh/đọc theo `XC-005`.<br>• **Outbox/Inbox đã bật** để phát ETO ✅ — `src/eCommerce.EntityFrameworkCore/eCommerceEntityFrameworkCoreModule.cs:86-87` (`Outboxes`/`Inboxes` dùng `eCommerceDbContext`). |
| **Post-Condition(s)** | • Nếu **tạo vận đơn thành công**: `Shipment.Status = Created`, `ProviderTrackingCode` **khác rỗng**, `ShippingFee` = **phí hãng báo**, và **đúng 1** dòng `ShpShipmentCreateAttempts` cho lần gọi đó.<br>• Nếu **thất bại**: `Shipment.Status = SubmitFailed` + `FailureCode` + **có** dòng attempt ghi lỗi ⇒ **không** mất thông tin để thử lại.<br>• Mỗi `ClientOrderCode` **chỉ** tương ứng **tối đa một** vận đơn ở hãng (hàng rào DB + hàng rào hãng).<br>• `ShipmentCreatedEto` nằm trong **cùng transaction** với lần cập nhật `Shipment` (`XC-002` BR-XC-002-001).<br>• Mọi lời gọi hãng **có** metric + log có `CorrelationId`; **không** log token.<br>• **Không** tồn tại đường code nào đổi `cod_amount` sau khi vận đơn đã tạo (**BR-SHP-001-014**). |
| **Basic Flow** | 1. **Tính phí (ước tính)**: `EstimateOrderFeeAsync` (**theo đơn**, `EstimateOrderShippingFeeDto`) nạp đơn qua hợp đồng Sales (`ChannelCode`, dòng hàng, snapshot giao — `D-108`) + cân nặng (Q5, `D-114`: `Order.WeightGram` — `Order.cs:130` — trước; `null` hoặc `0` ⇒ `Σ Product.WeightGram × Quantity` qua interface Sales, tính bằng `decimal`, `decimal.Ceiling` **một lần trên tổng** rồi lưu `int` gram, tràn `int` ⇒ NÉM `0112`, không làm tròn theo bậc hãng; thiếu ⇒ NÉM — Q5b, `D-116`); tra mã địa chỉ hãng **chỉ** qua cửa mã `ResolveCarrierAddressCodeByCodeAsync` (`D-110`, §6.1). Ngoại lệ duy nhất: `EstimateCartFeeAsync` (ước tính **cho giỏ**, chưa có đơn, `EstimateCartShippingFeeDto` **riêng**) nhận `AddressId` và đọc `IAddressDirectory.TimTheoIdAsync` (`AddressContracts.cs:163`) — chỉ ước tính, không chốt (`D-108`, ADR-04). Ước tính = **cache → provider** (`SHP-001-arch.md` §5.3): đọc cache phí (`FeeEstimateCacheTtlSeconds`, khoá có `TenantId` + `ProviderCode` — §8.2 #9, `D-116`), trượt ⇒ `IShippingCarrierProvider.GetFeeAsync` (mô phỏng khi `EnableLiveCalls = false` **và** `AllowSimulation = true` — `D-532`) — ✅ `ShipmentFeeEstimator.EstimateCoreAsync` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentFeeEstimator.cs:172-216`). Bước "tra `ShpShippingRates` trước khi gọi hãng" ⬜ **hoãn** (`D-526`, điều kiện mở lại §15.1). Đơn `CodAmount = null` ⇒ ước tính gửi **không COD** (`CodAmountMinorUnits = null`, `ShipmentFeeEstimator.cs:113`), **không** NÉM `0109` — `0109` chỉ ở Pha 0 đường tạo (`D-528` (4)).<br>2. Trả `ShippingFeeEstimateDto` (Money + `EstimatedAtUtc` + `IsEstimate = true`).<br>3. **Tạo vận đơn**: `CreateShipmentAsync(orderId, input)` — `input` **không** có trường địa chỉ/người nhận (`D-108`) **và không có COD/tiền tệ/dòng hàng** (lấy từ đơn qua hợp đồng Sales — BR-021). **Trước Pha 1 (Pha 0 — không ghi)**: đọc đơn (COD, dòng hàng) + snapshot giao qua hợp đồng Sales; thiếu snapshot ⇒ **NÉM** `DonChuaCoDiaChiGiao`; COD `null` ⇒ `0109`; đổi COD sang `long` ⇒ `0111`; tính tổng cân ⇒ `0110`/`0112`; `ShpCarriers.AddressModel` (DB) không tương thích `Providers:{code}:AddressModel` (options) ⇒ `0101` (`CarrierAddressModels.TuongThich`, `D-521` (6)); thiếu `FromAddress` ⇒ `0101` kể cả mô phỏng (`D-521` (7)) (0 `Shipment`, 0 lời gọi hãng — khớp §12, `TC-54` (d); SRS-delta S13 của `SHP-001-arch.md` §9.1). Rồi mở **Pha 1 (UoW #1** — `Begin(requiresNew: true, isTransactional: true)`, BR-002**)**: kiểm tra đơn ∈ tenant, chưa có `Shipment` hiệu lực ⇒ gán `Generation = 1 + max(Generation)` của **mọi** `Shipment` cùng `(TenantId, OrderId)` (`D-109`, guard §3.2 #1), tạo `Shipment` `Status = Draft` (kèm bản sao snapshot đã gửi hãng — `D-77`, §5.2), **sinh `ClientOrderCode = TaoClientOrderCode(orderId, generation)`** (ADR-03) **trong cùng UoW** và **commit**.<br>4. Giành **khoá phân tán** `shipping:shipment-create:{tenantId}:{orderId}` (ADR-08, timeout hữu hạn) rồi double-check `Status`.<br>4b. **Dựng `CarrierCreateShipmentRequest` dưới khoá, ngoài UoW, trước Pha 2** (`D-131`, BR-027): cửa mã `D-110` cho `ToAddress`/`FromAddress` từ dữ liệu đã lưu (COD `long`, tổng cân và snapshot `ToAddress` **chỉ** lấy từ `Shipment` đã ghi ở Pha 1 — dòng hàng đọc qua `IOrderShippingDirectory` **chỉ** để dựng `Items`, `D-521` (1)); lỗi ⇒ **NÉM** — với dòng do Pha 0 tạo chỉ còn `0102` + `InnerErrorCode` (`0110`/`0111`/`0112` đã kiểm ở Pha 0, S13), 0 dòng ghi, `Shipment` giữ `Draft` (A5 đi tiếp được sau khi sửa).<br>5. **Pha 2 (UoW #2)**: ghi `Status = Submitting` + `SubmitAttemptCount++` (`WHERE Status = @expected` — `Draft` ở HTTP, `SubmitFailed` ở job; S3) + **commit** — đây là *bằng chứng ý định* trước khi gọi hãng (ADR-02).<br>6. Gọi hãng **ngoài transaction**: `IShippingCarrierProvider.CreateShipmentAsync` với **đúng** instance request đã dựng ở 4b (có timeout + retry có backoff).<br>7. **Pha 3 (UoW #3)**: ghi kết quả: `ProviderTrackingCode`, `ShippingFee` (phí **thật**), `Status = Created`; ghi dòng `ShpShipmentCreateAttempts` (`Result = Created`); ghi **outbox** `ShipmentCreatedEto` — **cùng transaction**. Kết quả thất bại đi theo hàm ánh xạ của `D-130` (BR-026, §3.2 #4).<br>8. Cập nhật `Order.SetTotals(taxTotal, shippingTotal)` **chỉ khi** phí thật **khác** phí đã lưu ⇒ việc này do `SAL-002` quyết định qua ETO, **không** tự ý ghi vào đơn (xem §7.1).<br>9. Trả `ShipmentDto`. Nhả khoá khi hết phạm vi `await using`. |
| **Alternative Flow** | **A1: Hãng báo "mã đơn phía bạn đã tồn tại"** (`CarrierCreateShipmentResult.AlreadyExisted = true`, S17) — `ClientOrderCode` đã được dùng ⇒ **KHÔNG** tạo vận đơn mới, **không** "tra lại vận đơn" (GHN không có API tra — R3-2). (a) Hãng trả **đủ** mã vận đơn + phí + tiền tệ hợp lệ ⇒ Pha 3 ghi `Created` + attempt `DuplicateIgnored` (**lưu** mã hãng) + `200`. (b) Thiếu **bất kỳ** ⇒ cùng nhánh S11 (§3.2 #3): attempt `TransientFailure` + `0103`, `SubmitFailed`, mã (nếu hợp lệ) chỉ vào attempt, NÉM **sau** commit — **không** bao giờ `Created` thiếu phí (`CK_ShpShipments_PhiKhiCoTrangThaiHang`, §5.2). Cả (a) và (b) tăng metric `shipping_shipment_duplicate_ignored_total`.<br>**A2: Job thử lại gặp `Submitting` quá N phút** — cập nhật lại trạng thái bằng cách **hỏi hãng** (nếu hãng có API tra theo `ClientOrderCode`) trước khi thử tạo lại; ⚠️ **chưa kiểm chứng** hãng có API này (§15.1 Q3). Thiết kế theo giả định xấu nhất (Q3, `D-114` P1-NCC): hãng **không** chống trùng ⇒ mọi lần gửi lại cho `Shipment` đã từng `Submitting` **tra theo `ClientOrderCode` trước rồi mới tạo**; khả năng tra = interface **tuỳ chọn** `IShippingCarrierLookup` mà adapter có thể cài, lấy qua `factory.TryGetLookup` (§6.1 — **không** đổi `IShippingCarrierProvider`; S6); hãng không có API tra (GHN hôm nay — `TryGetLookup` trả không có) ⇒ **không** tạo lại mù, chờ lệnh xác nhận thủ công (Q19 (b), F12).<br>**A3: `EnableLiveCalls = false` + `AllowSimulation = true` (PoC/dev — `D-532` #4)** — provider trả kết quả **mô phỏng** (mã vận đơn giả có tiền tố `poc-`), toàn bộ luồng lock/UoW/outbox vẫn chạy (khuôn `modules/ChannelHub/eCommerce.ChannelHub.Application/Connectors/ShopeeConnector.cs:80`–`87`). `AllowSimulation` **mặc định `false`**: `EnableLiveCalls = false` mà không bật mô phỏng ⇒ adapter trả `Failure(Configuration, 0101, "…thiếu: EnableLiveCalls/AllowSimulation")`, 0 HTTP — tạo/huỷ NÉM `0101` `400`, ước tính mềm `200` + `FailureReason = 0101` (`D-528` ca 7). ⬜ kế hoạch `be` `W20-4` (hôm nay mô phỏng chỉ xét `EnableLiveCalls` — `GhnCarrierProvider.cs:73`, `:114`, `:169`).<br>**A4: Huỷ vận đơn trước khi hãng lấy** — chỉ cho phép từ `Draft` (chưa gọi hãng: chỉ đổi trạng thái, **không** có dòng attempt) hoặc `Created` (gọi `CancelShipmentAsync` ngoài UoW rồi, khi hãng xác nhận, ghi `Cancelled` + **một** dòng attempt `Result = Cancelled`, `AttemptNo = 0` — §5.2). **Cả hai nhánh** chạy dưới **cùng** khoá `shipping:shipment-create:{tenantId}:{orderId}` của đường tạo và **đọc lại** `Shipment` trong khoá trước khi xét trạng thái (`D-532` #3, §8.2 #10). **`Submitting` KHÔNG huỷ được**: chưa có mã vận đơn nên không có webhook, mà hãng có thể **đã** tạo thật (ADR-02) ⇒ huỷ rồi tạo lại sẽ sinh hai vận đơn thật; chờ job/A2 đưa về `Created` hoặc `SubmitFailed` (§3.2 #6, Q19). Sau khi hãng đã lấy hàng ⇒ **NÉM LỖI** (khớp `SHP-002` §3.2 #2: huỷ **chỉ** trước khi lấy).<br>**A5: Đơn đã có `Shipment` hiệu lực** (không ở trạng thái hấp thụ) — trả **vận đơn hiện có** (idempotent), **không** gọi hãng lần hai (riêng bản `Draft` — chưa gọi hãng: **đi tiếp Pha 2 dưới khoá** thay vì chỉ trả lại, Q15 `D-114`; bản `Submitting` chưa có mã vận đơn: trả lại, đường gỡ là job/A2 và Q19). Hai Pha 1 đồng thời cho một đơn ⇒ UNIQUE `(TenantId, OrderId, Generation)` chặn (`23505`) ⇒ xử lý như A5 (`D-109`). |
| **Exception Flow** | **E1:** hãng không được cấu hình (thiếu token/`BaseUrl`/`ShopId`/`FromAddress`, hoặc `AddressModel` DB ↔ options không tương thích — `D-521` (6)) ⇒ **fail-closed** `eCommerce:Shipping:0101`, `400` (đường **tạo/huỷ**; ở **ước tính** ⇒ mềm `200` + `FailureReason = 0101`, §12 — `D-528`).<br>**E2:** địa chỉ không hợp lệ với mô hình của hãng (thiếu cấp bắt buộc) **hoặc** cửa mã `ResolveCarrierAddressCodeByCodeAsync` (`D-110`) ném/không trả được mã hãng — **mọi** `BusinessException` của cửa mã (mã đơn vị không tồn tại `Address:0001`, `Address:0002`, `SchemaVersion` sai `Address:0005`, đích không có ánh xạ `DaXacMinh`, đích đã đóng, **> 1** ánh xạ `DaXacMinh` cùng đích, `0505`, `0510`; S2) ⇒ `eCommerce:Shipping:0102`, `400`, kèm `InnerErrorCode` = mã gốc của `Address` — **không** gọi hãng, **không** chọn bừa một mã (vận đơn tới đơn vị đó bị chặn tới khi xử lý — đường gỡ là §15.1 Q12). Lỗi xảy ra ở bước dựng request 4b (`D-131`): `Shipment` giữ `Draft`, `SubmitAttemptCount` không tăng, 0 dòng attempt.<br>**E3:** provider trả `Success = false` với `FailureKind ∈ {Business, Configuration}` (`D-130`) ⇒ `Status = SubmitFailed`, attempt `Rejected`, ghi **nguyên** `FailureCode` của adapter (`0101`/`0102`/`04xx` khi `SHP-004` khai hằng…) + `FailureMessage` **đã che**; `FailureCode` rỗng/không thuộc tập hằng `const string` của `ShippingHubErrorCodes` (kể cả `eCommerce:Shipping:0999` — D-518) ⇒ ghi `0103` + log `Error` (attempt `Rejected`); `Business`/`Configuration` mà **kèm** mã vận đơn hợp lệ ⇒ **không** `Rejected`, mà attempt `TransientFailure` + `0103`, giữ mã (S18); provider trả `Success = true` mà **không** có mã vận đơn, **hoặc** thiếu `ActualShippingFee`/`CurrencyCode` hợp lệ (hoặc phí âm — S11) ⇒ ghi `0103` với attempt **`TransientFailure`** (hãng có thể đã tạo — `D-109` (4), §3.2 #3); sau khi Pha 3 commit **NÉM** `BusinessException` mang chính mã đã ghi (không nuốt).<br>**E4:** hãng timeout / 5xx ⇒ `Status = SubmitFailed` + `FailureKind = Transient`; **thử lại nhịp sau** (job); **KHÔNG** rollback dữ liệu đã ghi; metric `shipping_carrier_call_failed_total`.<br>**E5:** vượt `MaxSubmitAttempts` ⇒ `Status = SubmitFailed` (hấp thụ) + `eCommerce:Shipping:0104` + **cảnh báo** cho vận hành — **KHÔNG** thử vô hạn.<br>**E6:** không giành được khoá trong timeout (tạo **hoặc huỷ** — `D-532`) ⇒ `eCommerce:Lock:0001` của `XC-003` (`409`) — **cấm** im lặng bỏ qua ở đường HTTP.<br>**E7:** `UPDATE … WHERE Status = @expected` ảnh hưởng **0 dòng** ⇒ **NÉM LỖI** `eCommerce:Shipping:0105` — **cấm** coi là thành công (`XC-002` BR-XC-002-008).<br>**E8:** phí hãng báo **lệch** phí ước tính ⇒ **KHÔNG** ném lỗi (vận đơn đã tạo thật); ghi `FeeDiscrepancy` + log `Warning` + metric `shipping_fee_discrepancy_total` (ADR-04). ⬜ WP-20 **chưa có nguồn** phí tạm tính đã hiển thị: Pha 1 ghi `estimatedShippingFee = null` ⇒ E8 không phát ở vận đơn tạo mới; code so lệch (`ShipmentAppService.cs:191`, `ShipmentSubmitRetryJob.cs:417`) chạy khi `Shipment` đã mang ước tính (nợ có chủ `D-532`, §15.1 Q29).<br>**E9:** yêu cầu **đổi COD** ⇒ `eCommerce:Shipping:0106` — **cấm** tự động hoá (ADR-07).<br>**E10:** đơn **thiếu snapshot giao hàng** (hoặc thiếu tên/SĐT/cấp xã) ⇒ `DonChuaCoDiaChiGiao` (§6.3), `400`, **trước Pha 1** — 0 `Shipment` `Draft`, 0 lời gọi hãng (`D-108`); đường gỡ = Sales bổ sung/đổi snapshot (không có đường ghi đè trong `SHP-001`). |
| **Business Rules** | • **BR-SHP-001-001**: **Mọi** lời gọi API hãng vận chuyển **phải** đi qua `IShippingCarrierProvider`; **cấm** gọi HTTP trực tiếp từ app service/controller/job.<br>• **BR-SHP-001-002**: 🚨 **Cấm** giữ transaction DB mở trong lúc gọi API hãng (ADR-02). Ba pha **phải** là ba UoW rời, **và** phải tắt UoW ngầm của app service: host đặt `TransactionBehavior.Auto` (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:94`) nên ABP mở UoW **có transaction** cho mọi `POST`, và `Begin()` mặc định `requiresNew: false` sẽ **nhập** vào UoW ngoài ⇒ Pha 1/Pha 2 chưa commit khi gọi hãng. Bắt buộc: `CreateShipmentAsync`, `CancelShipmentAsync` và job thử lại đặt `[UnitOfWork(isTransactional: false)]` (tiền lệ vá đúng lỗi này: `modules/PaymentHub/eCommerce.PaymentHub.Application/PaymentAppService.cs:561`, F-PAY-7), mỗi pha `Begin(requiresNew: true, isTransactional: true)` rồi `CompleteAsync` **trước** lời gọi hãng. Vi phạm ⇒ `TC-08` (quét attribute + `requiresNew`) và `TC-09` (đường HTTP thật) đỏ.<br>• **BR-SHP-001-003**: Mọi yêu cầu tạo vận đơn **phải** có `ClientOrderCode` **ổn định**, sinh **một lần** (theo BR-022) và **lưu DB TRƯỚC** khi gọi hãng; 🚨 **cấm** `Guid.NewGuid()` cho mỗi lần gọi (kế thừa `XC-002` BR-XC-002-007). Vi phạm ⇒ `TC-07`, `TC-32` đỏ.<br>• **BR-SHP-001-004**: Gọi lại với **cùng** `ClientOrderCode` **không** được tạo vận đơn thứ hai; nếu hãng báo đã tồn tại ⇒ **dùng lại** kết quả cũ **chỉ khi** hãng trả đủ mã + phí + tiền tệ hợp lệ, thiếu ⇒ nhánh S11 (A1, S17).<br>• **BR-SHP-001-005**: **Mọi** chuyển trạng thái `Shipment` **phải** qua guard ở §3.2; guard sai ⇒ **NÉM LỖI có mã**; **cấm** gán trực tiếp (bài học `Order.SetStatus` đã bị **xoá** vì là phép gán trần — `modules/Sales/eCommerce.Sales.Domain/Order.cs:359-365`; nay đi qua `ChuyenThucHien` `Order.cs:370`).<br>• **BR-SHP-001-006**: Trạng thái **hấp thụ** của `SHP-001`: `Cancelled`, `SubmitFailed` (sau khi vượt trần thử), `Created` **chỉ** được huỷ theo A4, **không** được sửa sang trạng thái khác.<br>• **BR-SHP-001-007**: Tiền **phải** là `decimal` + `Money`; 🚨 **cấm** so sánh tiền bằng `==` trên `decimal` trần; so bằng `Money` (`CompareTo`/`Equals`/`==` của `Money` kiểm cả loại tiền — `shared/eCommerce.Kernel/Money/Money.cs:112-135`; `XC-001` BR-XC-001-003).<br>• **BR-SHP-001-008**: Ra biên hãng, tiền truyền dưới dạng **số nguyên** (VND); 🚨 **cấm** `double`/`float` trong mọi biểu thức tiền (`XC-001` BR-XC-001-007/008). `Money` **không** có `ToMinorUnits()` và **không** tự làm tròn (`Money.cs:19-21`) ⇒ hàm đổi `decimal → long` đặt ở **ShippingHub** (Q17, `D-114`); COD có phần thập phân ⇒ **NÉM** `0111` (`CodKhongLaSoNguyenVnd`), **không** làm tròn — `TC-17` đỏ nếu làm tròn im lặng.<br>• **BR-SHP-001-009**: Phí dùng để **chốt** là phí **hãng báo tại thời điểm tạo vận đơn**; bảng giá nội bộ chỉ để **ước tính**; lệch ⇒ **ghi nhận**, 🚨 **cấm** tự sửa số của hãng (ADR-04; kế thừa `SHP-002` BR-SHP-002-007).<br>• **BR-SHP-001-010**: **Mọi** thao tác ghi **phải** qua **Unit of Work** của ABP (host đã bật `TransactionBehavior.Auto` — `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:91`–`94`); với `SHP-001` mỗi pha là một UoW tường minh theo BR-002, không dùng UoW ngầm của app service.<br>• **BR-SHP-001-011**: 🚨 **Cấm** hard-code endpoint, mã dịch vụ, mã quận/huyện, hay token của hãng trong code nghiệp vụ — **mọi thứ** thuộc `ShippingHubOptions` hoặc **dữ liệu** (`ShpCarriers`/`ShpShippingServices`).<br>• **BR-SHP-001-012**: Mọi lỗi hãng trả về **phải** có log có cấu trúc + mã lỗi nghiệp vụ; 🚨 **cấm** log token/secret/payload chứa PII (kế thừa `XC-005` BR-XC-005-005/013 và hàm che `PaymentTransaction.MaskSensitiveData` — `modules/PaymentHub/eCommerce.PaymentHub.Domain/Entities/PaymentTransaction.cs:313`).<br>• **BR-SHP-001-013**: Mọi lời gọi hãng **phải** có **timeout hữu hạn** và retry **có trần** + backoff; 🚨 **cấm** retry vô hạn.<br>• **BR-SHP-001-014**: 🚨 **Cấm** expose API/method **đổi COD**. Đổi COD ở GHN **bắt buộc OTP** ⇒ thuộc quy trình **thủ công** của `SHP-003` (`docs/implementation-plan.md:199`, `:426`; `docs/business-modules-proposal.md:548`).<br>• **BR-SHP-001-015**: Token/secret của hãng **cấm** commit; đọc từ cấu hình/secret ngoài (`XC-004` BR-XC-004-012).<br>• **BR-SHP-001-016**: **Mọi** app service **phải** có `[Authorize]` ở **cấp class** (`XC-004` BR-XC-004-001); `SHP-001` **không** có endpoint vô danh.<br>• **BR-SHP-001-017**: **Idempotency ở MỌI biên vào** (API tạo vận đơn, job thử lại, và callback của `SHP-002`): **cả** `IIdempotencyGuard` (`XC-002`) **lẫn** unique index ở DB.<br>• **BR-SHP-001-018**: Nhãn metric **chỉ** lấy từ `eCommerceMetricTags.Allowed` (`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:212`); 🚨 **cấm** `orderId`/`trackingCode`/`sku`/`correlationId` làm nhãn (`XC-005` BR-XC-005-009).<br>• **BR-SHP-001-019**: Thêm/đổi tên metric **phải** cập nhật **đồng thời** `eCommerceMetricNames.All` (`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:81`), instrument trong `eCommerceMetrics` (`:237`) **và** `XC-005` §5.1 — trong **cùng** PR; lệch ⇒ `MetricsTests.TC06_phat_ra_DUNG_bang_metric_da_dang_ky` (`test/eCommerce.Tests/Observability/MetricsTests.cs:39`) **đỏ** (test **không** còn đếm cứng số `12` — `MetricsTests.cs:64`).<br>• **BR-SHP-001-020**: **Mã địa chỉ hãng** (tỉnh/huyện/phường của hãng) **chỉ** lấy qua `Address.Application.Contracts`: đường **theo đơn** dùng cửa mã `ResolveCarrierAddressCodeByCodeAsync` (`D-110`) với **đúng** `SchemaVersion` + cấp + mã của snapshot; 🚨 **cấm** `SHP` tự truy vấn `AddrCarrierMappings`/giữ bảng ánh xạ riêng, **cấm** tra chéo phiên bản (không thử `SchemaVersion` kia khi không thấy), **cấm** tra theo `ShippingAddressId`/`IAddressDirectory.TimTheoIdAsync` ở đường theo đơn, **cấm** ShippingHub tham chiếu `eCommerce.Address.Application`/`.Domain`; **mọi** `BusinessException` của cửa mã (`Address:0001`/`0002`/`0005`/`0501`/`0502`/`0504`/`0505`/`0510`, không duy nhất — S2) ⇒ `eCommerce:Shipping:0102` + `InnerErrorCode`, **không** gọi hãng, **không** chọn ánh xạ đầu/mới nhất. Vi phạm ⇒ `TC-34`, `TC-46`…`TC-48` đỏ.<br>• **BR-SHP-001-021**: **Địa chỉ/người nhận** của vận đơn (theo đơn) **chỉ** lấy từ **snapshot giao hàng trên đơn** qua hợp đồng Sales (`D-108`); 🚨 `CreateShipmentDto` và `EstimateOrderShippingFeeDto` (ước tính theo đơn) **cấm** nhận `recipientName`/`recipientPhone`/`addressLine`/mã địa chỉ/`AddressId`/`OurAdministrativeUnitId`; riêng `CreateShipmentDto` **cấm** thêm `codAmount`/`currency`/`items` — COD, tiền tệ và dòng hàng gửi hãng **chỉ** lấy từ đơn qua hợp đồng Sales (`Order.CodAmount`, `Order.cs:121`, ghi qua `DatVanChuyen` `:292`; `D-108` (2)); ShippingHub **cấm** tham chiếu `Sales.Domain`/`Sales.EntityFrameworkCore`; đơn thiếu snapshot ⇒ NÉM `DonChuaCoDiaChiGiao` trước Pha 1. Vi phạm ⇒ `TC-36`…`TC-39`, `TC-52` đỏ.<br>• **BR-SHP-001-022** (`D-109`): `ClientOrderCode` gửi hãng **phải** là kết quả của **một** hàm thuần `TaoClientOrderCode(orderId, generation)` ở `ShippingHub.Domain` (`"{orderId:N}-{generation}"`, ASCII, ≤ 43 ký tự), dùng chung **mọi** adapter; `Generation` **chỉ** tăng khi tạo `Shipment` mới (§3.2 #1), retry cùng `Shipment` **không** đổi `Generation`/mã; 🚨 **cấm** ghép `attemptNo`/`SubmitAttemptCount` vào mã gửi hãng; khoá `IIdempotencyGuard` của một lần gửi **phải** kèm `generation` (§7.3); adapter chỉ kiểm độ dài theo giới hạn hãng (GHN 50) và **NÉM** khi vượt — **cấm** cắt/băm lại. Vi phạm ⇒ `TC-07`, `TC-40`…`TC-45` đỏ.<br>• **BR-SHP-001-023** (`D-116`, Q5b): `TotalWeightGrams` đường `Σ Product.WeightGram × Quantity` **phải** tính bằng `decimal`, làm tròn **lên** gram nguyên bằng `decimal.Ceiling` **đúng một lần trên tổng** (không từng dòng), đổi sang `int` có kiểm tràn (vượt `int.MaxValue` ⇒ NÉM `0112`) — một hàm thuần ở `ShippingHub.Domain`; 🚨 **cấm** `double`, **cấm** làm tròn theo bậc `WeightFrom/To` của hãng (bảng `ShpShippingRates` chỉ **tra** dòng theo `TotalWeightGrams`); đường `Order.WeightGram` dùng nguyên. **Biên** (D-518, TẠM CHỐT, `reviewBefore = release`): `Order.WeightGram` > 0 ⇒ dùng nguyên; `null` **hoặc** `0` ⇒ tính `Σ`; **âm** ⇒ NÉM `0110` (không rơi xuống `Σ`); SKU `0 g` hợp lệ nếu tổng > 0; mọi SKU `0 g`/tổng ≤ 0, SKU thiếu cân hoặc **âm**, không có dòng ⇒ NÉM `0110` — ✅ `ShipmentWeight.Tinh` (`modules/ShippingHub/eCommerce.ShippingHub.Domain/ShipmentWeight.cs:18-57`). Vi phạm ⇒ `TC-54` đỏ.<br>• **BR-SHP-001-024** (`D-116`, Q9): cache phí ước tính do `ShippingHub.FeeEstimateCacheTtlSeconds` (`int`, mặc định `300`; `0` ⇒ không cache; `< 0` ⇒ coi như `0` + log `Warning`); khoá cache **phải** gồm `TenantId` + `ProviderCode` + toàn bộ `CarrierFeeRequest` đã chuẩn hoá **trừ** `CorrelationId`, mã hoá **không va chạm** (tiền tố độ dài từng trường, `null` ≠ rỗng ≠ `0`, rồi SHA-256 — record + quy tắc: §6.1): hai request khác nhau **không** được ra cùng khoá; **chỉ** cache kết quả `CarrierFeeResult.Success = true` (`D-129`); **chỉ** `EstimateOrderFeeAsync`/`EstimateCartFeeAsync` được đọc cache — 🚨 `CreateShipmentAsync` **không bao giờ** đọc cache (phí chốt = phí hãng báo, BR-009). Vi phạm ⇒ `TC-55`…`TC-58` đỏ.<br>• **BR-SHP-001-025** (`D-129`): `GetFeeAsync` trả `CarrierFeeResult` theo **khuôn lỗi chung** với `CarrierCreateShipmentResult`/`CarrierCancelResult` (`Success` + `FailureKind` + `FailureCode` + `FailureMessage` đã che) và bất biến §6.1 do factory giữ (dựng sai ⇒ NÉM); `IsEstimate`/`FailureReason` **chỉ** ở tầng app (`ShippingFeeEstimateDto`); `EstimateOrderFeeAsync`/`EstimateCartFeeAsync` đổi `Success = false` thành đường §7.3 (không ném lỗi cứng, `FailureReason` = `FailureCode` — mã của ta, không văn bản thô của hãng). Vi phạm ⇒ `TC-59`, `TC-60` đỏ.<br>• **BR-SHP-001-026** (`D-130`): Pha 3 ánh xạ kết quả tạo vận đơn bằng **một** hàm thuần (dùng chung HTTP + job) — ✅ `ShipmentFailureMapper.Map` ở `ShippingHub.Domain` (`modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentFailureMapper.cs:42-85`, `SHP-001-arch.md` §3.5): `Business`/`Configuration` **không** kèm mã vận đơn ⇒ `SubmitFailed` + attempt `Rejected` + `FailureCode` **nguyên văn** của adapter (attempt, ETO, lỗi trả về); `Business`/`Configuration` **kèm** mã vận đơn hợp lệ (mâu thuẫn — S18) ⇒ attempt `TransientFailure` + `0103` + `EtoKind = Transient`, giữ mã — `Rejected` **không bao giờ** mang mã; `FailureCode` rỗng/không thuộc tập hằng `const string` của `ShippingHubErrorCodes` (kể cả `eCommerce:Shipping:0999` — D-518) ⇒ `0103` + log `Error`, vẫn ghi Pha 3 (không kẹt `Submitting`); `Success = true` mà không có mã vận đơn **hoặc** thiếu `ActualShippingFee`/`CurrencyCode` hợp lệ/phí âm (S11) ⇒ `SubmitFailed` + attempt `TransientFailure` + `0103` (**không** `Rejected` — hãng có thể đã tạo, `D-109` (4)); chỉ **sau** commit mới NÉM `BusinessException` mang chính mã đã ghi; 0 giá trị enum mới. Vi phạm ⇒ `TC-61`…`TC-63` đỏ.<br>• **BR-SHP-001-027** (`D-131`): `CarrierCreateShipmentRequest` **phải** dựng xong (cửa mã `D-110`, COD `long`, tổng cân) **dưới khoá, trước** commit `Submitting`, ở **cả ba** đường vào Pha 2 (lần bấm đầu, A5 gặp `Draft`, job `SubmitFailed → Submitting`); lỗi dựng ⇒ NÉM `0102` + `InnerErrorCode` (`0110`/`0111`/`0112` kiểm ở Pha 0 trước Pha 1 — S13), **0** dòng ghi, **0** lời gọi provider; 🚨 **cấm** dựng lại/tra cửa mã lần hai sau khi `Submitting` của **cùng lần gửi** đã commit (`Submitting` mồ côi vẫn theo job/A2 — `D-131` (5)); từ commit `Submitting` tới hết Pha 3 app **không** NÉM ngoài lỗi hạ tầng của chính Pha 3 (E7). Vi phạm ⇒ `TC-64`…`TC-66` đỏ. |
| **Non-Functional Requirement** | • **NFR-SHP-001-001**: `GetFeeAsync` khi hãng phản hồi bình thường ⇒ **p95 < 2 s** (không tính độ trễ mạng của hãng).<br>• **NFR-SHP-001-002**: `CreateShipmentAsync` end-to-end ⇒ **p95 < 5 s**; **p99 < 12 s**.<br>• **NFR-SHP-001-003**: **0** vận đơn trùng khi gọi `CreateShipmentAsync` **1.000 lần** cho cùng một đơn (integration test).<br>• **NFR-SHP-001-004**: **0** transaction DB mở trong lúc chờ HTTP tới hãng — UoW ngầm của app service chỉ được ở dạng `isTransactional: false` (test quét attribute + test HTTP thật `TC-09`; ADR-02, BR-002).<br>• **NFR-SHP-001-005**: **100 %** dòng log của luồng gọi hãng có `CorrelationId` (`XC-005` NFR-XC-005-002).<br>• **NFR-SHP-001-006**: **0** secret/token hãng trong repo (quét mã nguồn).<br>• **NFR-SHP-001-007**: **0** bản ghi tenant khác lọt vào truy vấn (integration test 2 tenant — ⚠️ **cần PostgreSQL**, xem `XC-004` F1).<br>• **NFR-SHP-001-008**: **0** metric phát ra ngoài `eCommerceMetricNames.All` (`test/eCommerce.Tests/Observability/MetricsTests.cs:50`).<br>• **NFR-SHP-001-009**: Cấu hình mặc định: timeout **10 s**/lời gọi; retry tối đa **3** lần, backoff **1 s → 5 s → 25 s**; trần thử tạo vận đơn **5** (kế thừa khuyến nghị retry của `NOT-002` NFR-NOT-002-006 — cần chốt, §15.1 Q6).<br>• **NFR-SHP-001-010**: **0** literal endpoint/mã hãng trong code nghiệp vụ (test grep trong CI — `docs/design-doc-guidelines.md:154`). |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    KH(("👤<br/>Khách hàng"))
    KHO(("👤<br/>Nhân viên kho"))
    QT(("👤<br/>Quản trị"))
    GHN(("🚚<br/>GHN<br/>hệ thống ngoài"))

    subgraph SHP["📦 ShippingHub — SHP-001"]
        direction TB
        UC1(["«ước tính phí vận chuyển»"])
        UC2(["«lấy phí thật từ hãng»"])
        UC3(["«tạo vận đơn tại hãng»"])
        UC4(["«nhận mã vận đơn»"])
        UC5(["«huỷ vận đơn trước khi lấy»"])
        UC6(["«cấu hình hãng & bảng giá»"])
        class UC1,UC2,UC3,UC4,UC5,UC6 usecase;
    end

    N1["<b>Nguyên tắc (ADR-02):</b><br/>«gọi hãng NGOÀI transaction»<br/>«DB là hàng rào cuối»"]
    class N1 note;

    KH --- UC1
    KHO --- UC3
    KHO --- UC5
    QT --- UC6

    UC1 -. "«include»" .-> UC2
    UC3 -. "«include»" .-> UC4

    UC3 -.- N1
    GHN -.- UC3
    GHN -.- UC5
```

**Chú giải:**

| Ký hiệu | Ý nghĩa |
|---|---|
| ⭕ Xanh lá | Actor (khách, kho, quản trị) |
| 🟦 Bầu dục xanh dương | Use case |
| 🟨 Khung vàng | Note (nguyên tắc thiết kế) |
| `-.«include».->` | Quan hệ bao hàm |
| `-.-` | Tham chiếu (hãng ngoài / note) |

---

## 3. Sơ đồ trạng thái (state machine)

### 3.1 Vòng đời **tạo** vận đơn (`Shipment.Status` giai đoạn `SHP-001` sở hữu)

```mermaid
stateDiagram-v2
    [*] --> Draft : «SHP-001 Pha 1 ghi ý định»
    Draft --> Submitting : «Pha 2 ghi bằng chứng trước khi gọi hãng»
    Submitting --> Created : «hãng trả mã vận đơn»
    Submitting --> SubmitFailed : «hãng từ chối hoặc timeout»
    SubmitFailed --> Submitting : «job thử lại, còn dưới trần»
    Draft --> Cancelled : «CSKH huỷ trước khi gọi»
    Created --> Cancelled : «huỷ TRƯỚC khi hãng lấy hàng»
    Created --> [*] : «bàn giao cho SHP-002 theo dõi trạng thái»
    Cancelled --> [*]
    SubmitFailed --> [*] : «vượt trần thử, cần người xử lý»
```

> ⚠️ **Phân chia trách nhiệm rõ ràng:** `SHP-001` sở hữu **giai đoạn tạo** (`Draft` → `Created`).
> Từ `Created` trở đi, vòng đời **thuộc `SHP-002`** (`docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` §3.1):
> `Created → PickedUp → InTransit → … → Delivered/Returned`. **Hai tài liệu KHÔNG được định nghĩa hai state machine
> chồng nhau cho cùng một enum** — enum `ShipmentStatus` **dùng chung**, `SHP-001` chỉ ghi được các giá trị trong
> hình trên (xem §5.2 và §15.2 **F2**).
>
> 📌 **Không có cạnh `Submitting → Cancelled`** (đã bỏ ở v0.5): `Submitting` là trạng thái "hãng có thể đã tạo thật mà ta chưa biết" (ADR-02); cho huỷ ở đó rồi cho tạo `Generation + 1` (§3.2 #1) sẽ sinh hai vận đơn thật. Gỡ `Submitting` kẹt: job/A2 (§12); đường thủ công (Q19 (b), `D-114` P6): lệnh "xác nhận thủ công kết quả" quyền riêng + nhật ký attempt append-only, máy chỉ gợi ý — thiết kế chi tiết: F12.

### 3.2 Bảng chuyển trạng thái & guard — **mọi chuyển sai PHẢI NÉM LỖI, không im lặng**

| # | Từ | Sang | Guard | Ai được phép chuyển | Nếu vi phạm |
|---|---|---|---|---|---|
| 1 | `[*]` | `Draft` | Đơn ∈ tenant hiện tại **và** (đơn chưa có `Shipment` nào, **hoặc** `Shipment` mới nhất của đơn ở trạng thái hấp thụ: `Cancelled` (chỉ sinh từ `Draft` — hãng chưa từng được gọi — hoặc từ `Created` — hãng đã xác nhận huỷ; **không** có cạnh từ `Submitting`, nên `Cancelled` luôn là "chắc chắn không còn vận đơn hiệu lực ở hãng"), hoặc `SubmitFailed` đã vượt trần (E5) **và** chắc chắn hãng **chưa** tạo đơn — có ≥ 1 attempt **và** mọi attempt là `Rejected` (S3) **hoặc** tra hãng theo `ClientOrderCode` cũ xác nhận không có). `Generation = 1 + max` của mọi `Shipment` cùng `(TenantId, OrderId)` (mọi hãng, mọi trạng thái) — `D-109` | app service (Pha 1) | (i) Còn `Shipment` hiệu lực (không hấp thụ) hoặc hai Pha 1 đồng thời (UNIQUE `23505`) ⇒ trả vận đơn hiện có (**A5**) — không phải lỗi. (ii) `Shipment` mới nhất là `SubmitFailed` vượt trần mà có attempt `TransientFailure` chưa tra được ⇒ **NÉM** `VanDonCuChuaRoKetQua` (§6.3): 0 `Shipment` mới, 0 lời gọi hãng (khớp §12 "KHÔNG tự tạo lại mù"). Vế "chắc chắn hãng chưa tạo" là **một** hàm thuần ở `ShippingHub.Domain`, dùng chung với vị từ chọn của job #5 (Q21, `D-511` chờ người) |
| 2 | `Draft` | `Submitting` | `ClientOrderCode` **đã có** và khác rỗng; hãng **đã** cấu hình; `CarrierCreateShipmentRequest` **đã dựng xong** dưới khoá (bước 4b, `D-131`, BR-027) | app service (Pha 2) | `eCommerce:Shipping:0101` (**E1**). Lỗi dựng request ⇒ NÉM `0102` + `InnerErrorCode` **trước** UoW #2 (`0110`/`0111`/`0112` đã kiểm ở Pha 0, 0 `Shipment` — S13): `Shipment` giữ `Draft`, `SubmitAttemptCount` không tăng, 0 dòng attempt, 0 lời gọi provider (`TC-64`) |
| 3 | `Submitting` | `Created` | Hãng trả `ProviderTrackingCode` **khác rỗng** (≤ 64 ký tự) **và** `ActualShippingFee` ≥ 0 + `CurrencyCode` hợp lệ (S11) | app service (Pha 3) | `eCommerce:Shipping:0103` (**E3**) — hãng "thành công" mà không có mã vận đơn, **hoặc** thiếu `ActualShippingFee`/`CurrencyCode` hợp lệ/phí âm (S11), là **lỗi**, nhưng hãng **có thể đã tạo** đơn ⇒ Pha 3 vẫn ghi: `Submitting → SubmitFailed` (cạnh #4), attempt **`TransientFailure (2)`** (không `Rejected` — chỉ "mọi attempt `Rejected`" mới chắc hãng chưa tạo, `D-109` (4)) + `FailureCode = 0103` + log `Error`; **sau** commit mới NÉM `0103` (không kẹt `Submitting`, BR-027). Mã hãng trả ở nhánh thiếu/sai phí được lưu ở attempt (`ShpShipmentCreateAttempts.ProviderTrackingCode`), **không** gán `ShpShipments.ProviderTrackingCode` (chỉ gán khi `Created`); mã rỗng/khoảng trắng/> 64 ký tự ⇒ coi như không mã, không cắt (S16, `D-517`). Lần thử sau đi đường tra theo `ClientOrderCode` (A2); §3.2 #1 không cho `Generation + 1` khi chưa tra được (`VanDonCuChuaRoKetQua`) (`TC-12`) |
| 4 | `Submitting` | `SubmitFailed` | Provider trả `Success = false` — ánh xạ một hàm thuần (`D-130`, BR-026): `FailureKind ∈ {Business, Configuration}` **không** kèm mã vận đơn ⇒ attempt `Rejected (1)`, `FailureCode` = `result.FailureCode` **nguyên văn**; `Business`/`Configuration` **kèm** mã hợp lệ (mâu thuẫn — S18) ⇒ `TransientFailure (2)` + `0103` + `EtoKind = Transient`, giữ mã ở attempt, **không** mở `Generation + 1` (bảo vệ `D-109` (4) — `Rejected` không bao giờ mang mã); `Transient` ⇒ `TransientFailure (2)` (giữ mã hợp lệ nếu có); `None`/giá trị lạ ⇒ như `Transient` (fail-closed); `FailureCode` rỗng/không thuộc tập hằng `const string` của `ShippingHubErrorCodes` (kể cả `eCommerce:Shipping:0999` — D-518) ⇒ ghi `0103` + log `Error`; **hoặc** `Success = true` mà không có mã vận đơn / thiếu phí-tiền tệ hợp lệ (#3, S11) ⇒ `TransientFailure (2)` + `0103` | app service / job (Pha 3) | `eCommerce:Shipping:0105` (**E7**) khi `WHERE` 0 dòng. Không NÉM **trước** khi ghi; sau commit NÉM `BusinessException` mang chính mã đã ghi (`TC-61`, `TC-62`) |
| 5 | `SubmitFailed` | `Submitting` | `SubmitAttemptCount < MaxSubmitAttempts` (job **không** nhặt `Draft` — Q15 `D-114`: `Draft` đi tiếp qua A5); request dựng lại xong **trước** UoW #2 (`D-131` (4)) — job đọc dòng hàng qua `IOrderShippingDirectory.GetAsync(orderId)` (chỉ dựng `Items`; cân/COD/`ToAddress` từ `Shipment`) và truyền `note = null` (không có cột `Note` — giới hạn đã biết, `D-521` (1)) | **job thử lại** (không phải HTTP) | Vượt trần ⇒ `eCommerce:Shipping:0104` (**E5**) + cảnh báo. Đơn `null`/lỗi đọc dòng hàng ⇒ cùng nhánh lỗi dựng dưới đây (`D-521` (1)(ii)). Lỗi dựng request ở job ⇒ **không** chuyển `Submitting`, **không** gọi hãng, `Status`/`SubmitAttemptCount` không đổi, log `Warning` + metric `{reason="invalid_address"}` khi lỗi là `0102` (`TC-65`); job thử lại `Rejected` tất định: §15.1 Q21 — hiện giữ (b), vị từ chọn của job đặt ở **một** chỗ để đổi sang (a′) của `D-511` khi người duyệt |
| 6 | `Draft`/`Created` | `Cancelled` | 🚨 Hãng **CHƯA** lấy hàng — vị từ **một chỗ** `Shipment.CoTheHuy()` (fail-closed, D-518): `Draft`, **hoặc** `Created` **và** `LastProviderEventAtUtc` = `null` (chưa có **bất kỳ** sự kiện hãng nào — cột do `SHP-002` cập nhật, `SHP-002` §5.2) **và** `PendingConfirmStatus` = `null` (không chờ đối soát). App service kiểm vị từ này **TRƯỚC** lời gọi hãng huỷ; `ApplyCancel` dùng lại đúng vị từ — ✅ `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:217-241`. WP-21 nới điều kiện (vd cho huỷ khi chỉ có sự kiện trước lấy hàng) **chỉ** bằng `D-xx` riêng. Từ `Created`: hãng phải xác nhận huỷ (§7.3). **`Submitting` không nằm trong "Từ"** | CSKH có quyền `.Cancel` | `eCommerce:Shipping:0105` + log `Error` (**A4**) — gồm cả huỷ khi `Submitting`: 0 lời gọi hãng, trạng thái không đổi (`TC-51`); vị từ sai ⇒ `0105`, **0** lời gọi hãng (`TC-20`) |
| 7 | `Cancelled` | **BẤT KỲ** | — | **KHÔNG AI** (trạng thái **hấp thụ**) | `eCommerce:Shipping:0105` |
| 8 | `Created` | `Cancelled` | **chỉ** khi `Shipment.CoTheHuy()` đúng (giống #6: `LastProviderEventAtUtc` = `null` **và** `PendingConfirmStatus` = `null`) | CSKH có quyền | `0105`, kiểm **trước** lời gọi hãng |
| 9 | Bất kỳ | *(không đổi)* | `ClientOrderCode` đã tồn tại **và** hãng báo trùng | — | **Không phải lỗi**: dùng lại kết quả (**A1**, **A5**) **chỉ khi** hãng trả đủ mã + phí + tiền tệ hợp lệ (⇒ `Created` + attempt `DuplicateIgnored`); thiếu bất kỳ ⇒ nhánh S11 của #3 (`SubmitFailed` + attempt `TransientFailure` + `0103`) — S17. Cả hai tăng metric `shipping_shipment_duplicate_ignored_total` |
| 10 | Bất kỳ | *(không đổi)* | `cod_amount` **khác** giá trị đã gửi hãng | — | 🚨 `eCommerce:Shipping:0106` (**E9**) — **cấm** tự động hoá (ADR-07) |

> 📌 **Bài học kế thừa** (`XC-006` §3 và `SHP-002` §3.2): guard **phải ném lỗi**, không được "im lặng bỏ qua".
> Ngoại lệ duy nhất được phép "im lặng" ở đây là **#9** — và nó **bắt buộc** ghi metric + dòng attempt.

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Sequence — 3 pha tạo vận đơn (gọi hãng **ngoài** transaction)

```mermaid
sequenceDiagram
    participant KHO as Nhân viên kho
    participant APP as ShipmentAppService
    participant LOCK as IAbpDistributedLock
    participant ADDR as Cửa mã Address D-110
    participant DB as PostgreSQL
    participant PROV as IShippingCarrierProvider
    participant GHN as API GHN
    participant BUS as Outbox

    KHO->>APP: «POST tao van don cho don hang»
    APP->>DB: «Pha 1 UoW 1: tao Shipment Draft + sinh ClientOrderCode»
    Note over APP,DB: «COMMIT truoc khi goi hang»
    APP->>LOCK: «TryAcquire shipping:shipment-create:tenant:order (timeout huu han)»
    alt «khong gianh duoc khoa»
        LOCK-->>APP: «null»
        APP-->>KHO: «409 eCommerce:Lock:0001»
    else «gianh duoc khoa»
        LOCK-->>APP: «handle»
        APP->>ADDR: «dung request D-131: ma hang ToAddress va FromAddress»
        Note over APP,ADDR: «ngoai UoW, chua ghi gi. COD long va tong can da kiem o Pha 0 - 0110 0111 0112 - nen chi con 0102»
        alt «dung request loi»
            ADDR-->>APP: «Address:0001, 0005, 05xx»
            APP-->>KHO: «400 eCommerce:Shipping:0102 + InnerErrorCode, Shipment giu Draft»
        else «request dung xong»
        APP->>DB: «Pha 2 UoW 2: Status Submitting + AttemptCount++»
        Note over APP,DB: «COMMIT - bang chung y dinh»
        APP->>PROV: «CreateShipmentAsync dung instance request da dung»
        PROV->>GHN: «goi API tao van don (timeout 10s, retry co tran)»
        alt «hang tra ma van don»
            GHN-->>PROV: «ma van don + phi that»
            PROV-->>APP: «CreateShipmentResult»
            APP->>DB: «Pha 3 UoW 3: Created + TrackingCode + ShippingFee that»
            APP->>BUS: «ShipmentCreatedEto CUNG transaction»
            APP-->>KHO: «200 ShipmentDto»
        else «hang tu choi hoac timeout»
            GHN-->>PROV: «loi»
            PROV-->>APP: «FailureKind + FailureCode»
            APP->>DB: «Pha 3 UoW 3: SubmitFailed + attempt Rejected hoac TransientFailure, giu FailureCode adapter»
            APP-->>KHO: «loi mang FailureCode cua adapter, 0103 khi rong - D-130»
        end
        end
        APP->>LOCK: «Dispose handle - nha khoa»
    end
```

### 4.2 Ba pha — phạm vi UoW, ghi gì, vì sao

| Pha | UoW | Ghi gì | Vì sao phải **commit** ở đây | Nếu chết ngay sau pha này |
|---|---|---|---|---|
| **P1 — ý định** | UoW #1 (ngắn) — `Begin(requiresNew: true, isTransactional: true)` + `CompleteAsync` | `INSERT Shipment` (`Draft`) + `Generation` (`1 + max` cùng đơn) + `ClientOrderCode = TaoClientOrderCode(orderId, generation)` **cùng UoW** (`D-109`) | `ClientOrderCode` **phải bền vững TRƯỚC** khi gọi hãng ⇒ mọi lần thử lại đọc **đúng** giá trị đó (BR-003, BR-022) | DB có `Shipment` `Draft`, hãng **chưa** biết gì ⇒ **an toàn** (không có vận đơn thật). Đường đi tiếp (Q15, `D-114`): lần bấm "Tạo vận đơn" kế tiếp (A5) gặp `Draft` thì **đi tiếp Pha 2 dưới khoá**; **không** thêm job quét `Draft` (job chỉ quét `Submitting`/`SubmitFailed` — §3.2 #5); E6 xảy ra **sau** Pha 1 nên cũng để lại `Draft` và đi cùng đường này. Chưa có ai bấm lại ⇒ `Draft` nằm yên, CSKH huỷ tay được (§3.2 #6) |
| *(giữa P1 và P2)* **dựng request** (`D-131`, BR-027) | **không** UoW — chạy dưới khoá, sau double-check `Status`, ngoài UoW #2 (để UoW #2 chỉ còn một `UPDATE`) | **không ghi gì**: một hàm dựng `CarrierCreateShipmentRequest` duy nhất (cửa mã `D-110` cho `ToAddress`/`FromAddress`; COD `long`, tổng cân và `ToAddress` **chỉ** từ `Shipment` đã lưu, dòng hàng đọc lại **chỉ** dựng `Items`, job truyền `Note = null` — `D-521` (1); `0110`/`0111`/`0112` kiểm ở **Pha 0** trước Pha 1, 0 `Shipment`, nên với dòng do Pha 0 tạo bước này chỉ còn NÉM `0102` + `InnerErrorCode` — S13), dùng cho cả lần bấm đầu, A5 gặp `Draft` và job; provider nhận **đúng** instance này | Lỗi dữ liệu phải lộ ra **trước** khi có "bằng chứng đã gọi": NÉM ở đây ⇒ `Draft` (HTTP) hoặc `SubmitFailed` (job) giữ nguyên; NÉM sau `Submitting` thì kẹt (không huỷ được `Submitting`, §3.2 #6) | Không có gì để dọn; HTTP: sửa ánh xạ ở `Address` rồi bấm lại ⇒ A5 đi tiếp **cùng** `Generation`/`ClientOrderCode`, hoặc CSKH huỷ `Draft` |
| **P2 — bằng chứng** | UoW #2 (ngắn) — `Begin(requiresNew: true, isTransactional: true)` + `CompleteAsync` | `UPDATE Status = Submitting`, `SubmitAttemptCount++` (`WHERE Status = @expected` — `@expected` = `Draft` ở HTTP, `SubmitFailed` ở job; 0 dòng ⇒ `0105`; S3) — `attemptNo` = `SubmitAttemptCount` đã commit, **chỉ** ở nhật ký attempt + khoá guard, **không** vào `ClientOrderCode` | Nếu chết **trong lúc** chờ hãng, ta **biết** mình đã gọi ⇒ job quét để tra lại, **không** tạo mù (ADR-02) | DB có `Submitting` "mồ côi" ⇒ **job quét** `Submitting` quá N phút (§12) |
| **P3 — kết quả** | UoW #3 (ngắn) — `Begin(requiresNew: true, isTransactional: true)` | `UPDATE` kết quả + `INSERT ShpShipmentCreateAttempts` + **outbox** ETO (`WHERE Status = Submitting`); thất bại ánh xạ theo `D-130` (BR-026: `Business`/`Configuration` ⇒ `Rejected` + `FailureCode` nguyên văn, mã rỗng ⇒ `0103`); app **không** NÉM trước khi commit, chỉ NÉM mã đã ghi **sau** commit | Outbox **phải** cùng transaction với lần đổi trạng thái (`XC-002` BR-XC-002-001) | DB có `Submitting`; lần thử sau **phải** hỏi hãng trước (A2) |
| *(ngoài transaction)* | UoW ngầm của app service ở dạng `isTransactional: false` | **lời gọi HTTP tới GHN** | **Không** được nằm trong transaction (BR-002, NFR-004) | — |

> 🚨 **UoW ngầm của ABP (BR-002):** host đặt `TransactionBehavior.Auto` (`eCommerceHttpApiHostModule.cs:94`) ⇒ nếu `CreateShipmentAsync` không đặt `[UnitOfWork(isTransactional: false)]`, ABP mở UoW **có transaction** quanh cả app service, và `Begin()` mặc định `requiresNew: false` chỉ **nhập** vào nó: Pha 1/Pha 2 **chưa commit** khi gọi hãng, và nếu request lỗi sau đó thì ta rollback mất dấu vết trong khi hãng đã tạo vận đơn. Tiền lệ vá cùng lỗi: `PaymentAppService.cs:556-561`. Áp dụng cho `CreateShipmentAsync`, `CancelShipmentAsync` và job thử lại.

> 🔴 **Ghi rõ cho tài liệu khác:** `SHP-002` §12 B2 yêu cầu outbox trong **cùng** transaction với lần đổi trạng thái.
> `SHP-001` áp **cùng** quy tắc cho `ShipmentCreatedEto`. ✅ Outbox/Inbox **đã bật** trên `eCommerceDbContext`
> (`src/eCommerce.EntityFrameworkCore/eCommerceEntityFrameworkCoreModule.cs:86-87`) ⇒ điều kiện tiên quyết đã thoả; phát ETO ngoài outbox vi phạm
> `XC-002` BR-XC-002-002.

---

## 5. Mô hình dữ liệu

### 5.1 ERD

**Không áp dụng — lý do:** tài liệu này đã dùng **3 sơ đồ Mermaid** (§2, §3.1, §4.1) — chạm **giới hạn tối đa 3**.
Thay thế bằng **Data Dictionary** đầy đủ ở §5.2 (cột + index + ràng buộc), đúng cách `SHP-002` §5.1 đã làm.

> ⚠️ **Chưa có bảng nào tồn tại trong code.** Đã kiểm bằng `grep` toàn repo cho `*.cs`:
> `ShippingHub|Shipment|Carrier|CodRecord` ⇒ **0** kết quả trong `src/`, `modules/`, `test/`.
> `eCommerce.slnx` (đối chiếu 18/11/2026) có `Address`, `Customers`, `Sales`, `Pos`, `Reporting`, `Reconciliation`, `Inventory`, `Catalog`,
> `ChannelHub`, `EInvoice`… **không** có `ShippingHub`; `ls modules/` không có thư mục Shipping*.
> Những thứ liên quan đang tồn tại:
> • `Order.ShippingTotal` — `modules/Sales/eCommerce.Sales.Domain/Order.cs:162`, mapping `HasPrecision(18,4)` tại
>   `modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:36`;
> • các trường vận chuyển kiểu Nhanh **trên `Order`**: `CarrierCode`, `TrackingNumber`, `CodAmount`, `ShippingFeeCustomer`, `ShippingFeeActual`,
>   `WeightGram` (`Order.cs:110-130`), ghi **một lần cả sáu** qua `DatVanChuyen` (`Order.cs:292-334`). `SHP-001` **không** ghi các trường này
>   (§7.1); `CodAmount` là nguồn COD gửi hãng (BR-021), `WeightGram` là nguồn cân nặng ưu tiên (Q5, `D-114`);
> • `Product.WeightGram` (`int?`) — `modules/Catalog/eCommerce.Catalog.Domain/Product.cs:78` (*"dùng cho phí vận chuyển; ưu tiên hơn khối lượng
>   của biến thể cũ"*) và `ProductVariant.WeightInGrams` (`Product.cs:512`, đường cũ — `D-07`);
> • khuôn mã hãng: `CarrierAddressMappingAppService.TraMaHangAsync` (`modules/Address/eCommerce.Address.Application/CarrierAddressMappingAppService.cs:63`,
>   chiều mã hãng → đơn vị ta); chiều ngược `ResolveCarrierAddressCodeAsync` (`D-89`) ⬜ chưa có.
> ⇒ Toàn bộ 5 bảng dưới đây là **kế hoạch GĐ2 — chưa có trong code**.

### 5.2 Bảng & cột (Data Dictionary)

**Bảng `ShpCarriers`** — danh mục hãng vận chuyển (DỮ LIỆU, không hard-code — BR-011)

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | `null` = dùng chung cho mọi tenant | `IMultiTenant`; ⚠️ `NULL` = 1 tenant (xem `XC-004` F1) |
| `ProviderCode` | `varchar(32)` | ✖ | `ghn`, `ghtk`, `viettelpost`… | khớp `Provider` trong log `XC-005` §5.2 |
| `DisplayName` | `varchar(256)` | ✖ | tên hiển thị | |
| `IsEnabled` | `bool` | ✖ | hãng có đang dùng không | **fail-closed**: `false` ⇒ từ chối (**E1**) |
| `AddressModel` | `int` | ✖ | `TwoLevel=0` · `ThreeLevel=1` · `Both=2` | ⭐ **ADR-06** — GHN hỗ trợ cờ "địa chỉ mới" còn GHTK **chưa xác minh** (`docs/business-modules-proposal.md:513`, `:546`) |
| `ConfigKey` | `varchar(64)` | ✖ | khoá tra trong `ShippingHubOptions.Providers` | **không** lưu token trong DB (BR-015) |

**Bảng `ShpShippingServices`** — dịch vụ của hãng (DỮ LIỆU đồng bộ từ hãng)

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant | |
| `CarrierId` | `uuid` | ✖ | hãng | tham chiếu nội bộ module |
| `ProviderServiceId` | `varchar(64)` | ✖ | mã dịch vụ **của hãng** | ⚠️ **giá trị thật CHƯA kiểm chứng** (§15.1 Q2) |
| `Name` | `varchar(256)` | ✖ | tên dịch vụ | |
| `IsEnabled` | `bool` | ✖ | dùng hay không | mặc định `true` |
| `EffectiveFrom` / `EffectiveTo` | `date` / `date` | ✖ / ✔ | khung hiệu lực | kế thừa khuôn `XC-006` (**cấm** sửa đè bản ghi đang hiệu lực — `TaxErrorCodes.CannotModifyActive`, `modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs:28`) |

**Bảng `ShpShippingRates`** — bảng giá nội bộ **để ƯỚC TÍNH** (ADR-04). 🚨 **Đây KHÔNG phải nguồn sự thật.**

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant | |
| `ShippingServiceId` | `uuid` | ✖ | dịch vụ | |
| `FromProvinceCode` / `ToProvinceCode` | `varchar(32)` | ✖ / ✔ | cấp tỉnh | `null` `ToProvinceCode` = mọi tỉnh |
| `WeightFromGrams` / `WeightToGrams` | `int` | ✖ / ✔ | bậc cân nặng | `null` = không giới hạn trên |
| `BaseFee` / `BaseFeeCurrency` | `numeric(18,4)` / `char(3)` | ✖ / ✖ | phí cơ bản | ⚠️ `decimal`, **không bao giờ** `double` (`XC-001` BR-008) |
| `ExtraFeePerKg` | `numeric(18,4)` | ✔ | phụ phí mỗi kg vượt | |
| `EffectiveFrom` / `EffectiveTo` | `date` / `date` | ✖ / ✔ | khung hiệu lực | **cấm** sửa đè |
| `Source` | `int` | ✖ | `Manual=0` · `SyncedFromCarrier=1` | để biết số liệu đến từ đâu |
| `SyncedAtUtc` | `timestamptz` | ✔ | lần đồng bộ gần nhất | |

**Bảng `ShpShipments`** — vận đơn. ⭐ **Do `SHP-001` tạo; `SHP-002` cập nhật trạng thái** (ADR-09).

> 🔴 **BẮT BUỘC KHỚP `SHP-002` §5.2.** Bảng dưới đây liệt kê **các cột `SHP-001` cần** và đánh dấu cột nào
> **đã** được `SHP-002` định nghĩa. Nếu `SHP-001` cần thêm cột **mới** ⇒ **sửa `SHP-002` trước** (quy tắc vàng
> `docs/design-doc-guidelines.md:102`), **không** tự thêm.

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ai ghi | Ghi chú |
|---|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | SHP-001 | |
| `TenantId` | `uuid` | ✔ | tenant | SHP-001 | `IMultiTenant` |
| `OrderId` | `uuid` | ✖ | đơn hàng | SHP-001 | tham chiếu **mềm** sang Sales (**cấm** module gọi app) |
| `OrderNumber` | `varchar(64)` | ✔ | số đơn (snapshot) | SHP-001 | ⭐ **CỘT MỚI so với `SHP-002`** — để hiển thị/grep mà không phải join; **phải sửa `SHP-002` trước** (§15.2 **F2**) |
| `ChannelCode` | `varchar(32)` | ✔ | kênh bán, lấy từ **đơn** | SHP-001 | `null` với đơn website — **KHÔNG** lấy từ payload hãng |
| `ProviderCode` | `varchar(32)` | ✖ | mã hãng | SHP-001 | |
| `Generation` | `int` | ✖ | ⭐ **CỘT MỚI** (`D-109`) — số thứ tự `Shipment` của đơn: `1 + max(Generation)` của mọi `Shipment` cùng `(TenantId, OrderId)`, gán ở Pha 1; chỉ tăng khi tạo `Shipment` **mới** | SHP-001 (P1) | CHECK `Generation >= 1`; **bất biến** sau khi lưu; ⬜ **phải sửa `SHP-002` §5.2 trước** (ADR-09, §15.2 **F8**) |
| `ClientOrderCode` | `varchar(64)` | ✖ | ⭐ **mã đơn phía TA gửi sang hãng** = `TaoClientOrderCode(OrderId, Generation)` = `"{orderId:N}-{generation}"` (`D-109`, BR-022) | SHP-001 (P1) | 🚨 khoá chống trùng **ổn định** (BR-003); unique theo `(TenantId, ProviderCode)`; ≤ 43 ký tự (GHN tối đa 50) |
| `ProviderTrackingCode` | `varchar(64)` | ✔ | **mã vận đơn do hãng cấp** | SHP-001 (P3) | `null` cho tới khi tạo thành công |
| `Status` | `int` | ✖ | trạng thái nội bộ (**enum dùng chung với `SHP-002`**) | cả hai | mặc định `Draft`. Enum lưu số ⇒ **chỉ thêm giá trị ở cuối**, không chèn/đánh số lại (`D-17`); áp cho cả `ShpShipmentCreateAttempts.Result`. Q16 (`D-114`): **giữ số hiện có của `SHP-002`** (§5.2 ghi `Created = 0` — `shp-002-webhook-trang-thai-van-don.md:320`), `Draft`/`Submitting`/`SubmitFailed` **thêm ở cuối** dải (`D-17`); mặc định dòng mới của `SHP-001` vẫn là `Draft` (giá trị số cuối dải — số cụ thể gán khi code, ghi vào enum một lần). `SHP-002` §5.2 phải bỏ "mặc định `Created`": F11. Mọi CHECK ở tài liệu này **không** dựa vào số cụ thể |
| `StatusSource` | `int` | ✖ | `Webhook=0` · `Reconciliation=1` · `Manual=2` · `Pull=3` · `Command=4` (enum thêm ở cuối — `D-17`, `D-516` (2)) | cả hai | `SHP-001` ghi **`Command = 4`** ở mọi lần đổi trạng thái do lệnh của ta (Pha 1 `INSERT Draft`, Pha 2, Pha 3, huỷ — §3.2): "chưa có nguồn hãng". `Command` ≠ `Reconciliation (1)` ⇒ CHECK BR-004 của `SHP-002` không cho vào `Delivered`/`Returned` (G2, S4) |
| `ConfirmedAtUtc` | `timestamptz` | ✔ | xác nhận trạng thái ảnh hưởng tiền | SHP-002 | ⭐ **BR-004 của `SHP-002`** — `SHP-001` **không** ghi |
| `ProviderStatusCode` | `varchar(64)` | ✔ | mã trạng thái thô của hãng | SHP-002 | |
| `LastProviderEventAtUtc` | `timestamptz` | ✔ | mốc sự kiện hãng lớn nhất đã áp | SHP-002 | ⭐ **guard #6/#8 §3.2 dùng cột này** (vị từ `Shipment.CoTheHuy()`: khác `null` — **bất kỳ** sự kiện hãng — ⇒ không huỷ được, fail-closed, D-518) |
| `SlaDueAtUtc` | `timestamptz` | ✔ | hạn giao dự kiến | SHP-001 (P3, nếu hãng trả) | job đối soát của `SHP-002` dùng |
| `ReconcileAttemptCount` / `LastReconciledAtUtc` | `int` / `timestamptz` | ✖ / ✔ | số lần đối soát | SHP-002 | `ReconcileAttemptCount` mặc định `0` |
| `PendingConfirmStatus` | `int` | ✔ | trạng thái hãng báo đang chờ đối soát xác nhận (`SHP-002` §5.2) | SHP-002 | `SHP-001` **không** ghi (tạo `NULL`); dòng thêm để khớp `SHP-002` (G4, S4) |
| `CodAmount` / `CodCurrency` | `numeric(18,4)` / `char(3)` | ✖ / ✖ | **số tiền thu hộ ĐÃ GỬI hãng** = bản chụp `Order.CodAmount` đọc qua hợp đồng Sales lúc Pha 1 (BR-021; `Order.CodAmount` là `decimal?` — trường hợp `null` ⇒ NÉM `DonChuaChotCod` `0109` — Q18, `D-114`) | SHP-001 (P3) | ⚠️ `decimal`; 🚨 **ghi một lần**, **cấm** update (BR-014) |
| `ShippingFee` / `ShippingFeeCurrency` | `numeric(18,4)` / `char(3)` | ✔ / ✔ | **phí hãng BÁO** (nguồn sự thật) | SHP-001 (P3) | **nullable** (G3, `D-516` (1), S4): dòng `Draft`/`Submitting`/`SubmitFailed`/`Cancelled`-từ-`Draft` chưa có phí; 🚨 **cấm** mặc định `0`. CHECK `CK_ShpShipments_PhiKhiCoTrangThaiHang` (dưới): mọi trạng thái do hãng xác nhận (`Created`…`Returned`) **bắt buộc** có cả hai. Cột currency đã có ở `SHP-002` §5.2 (F2 đạt) |
| `EstimatedShippingFee` | `numeric(18,4)` | ✔ | phí **ước tính** đã hiển thị cho khách | SHP-001 | ⭐ **CỘT MỚI** — để phát hiện lệch phí (**E8**). ⬜ **Chưa có nguồn ở WP-20**: Pha 1 ghi `null` (`ShipmentAppService.cs:244`, `D-532`); **cấm** điền từ cache ước tính (số admin xem ≠ số khách thấy, khoá cache gồm COD — `D-532` T3). Mở lại: §15.1 Q29 |
| `SubmitAttemptCount` | `int` | ✖ | số lần đã gọi hãng tạo vận đơn | SHP-001 | mặc định `0`; trần `MaxSubmitAttempts` = **5** |
| `TotalWeightGrams` | `int` | ✔ | tổng cân nặng đã gửi hãng (gram — không phải "số lượng") | SHP-001 | `Σ Product.WeightGram × Quantity` (`Quantity` `decimal(18,3)` — `D-31`), tính bằng `decimal` rồi `decimal.Ceiling` **một lần trên tổng** (không từng dòng, không theo bậc hãng; vượt `int.MaxValue` ⇒ NÉM `0112` — BR-023, Q5b `D-116`); nguồn: `Order.WeightGram` trước, `null` ⇒ `Σ` SKU × SL, thiếu ⇒ NÉM (Q5, `D-114`). **Biên** (D-518, `reviewBefore = release`): `Order.WeightGram` `null`/`0` ⇒ tính `Σ`; âm ⇒ `0110`; SKU `0 g` hợp lệ nếu tổng > 0; mọi SKU `0 g`/tổng ≤ 0 ⇒ `0110`; SKU âm/thiếu cân ⇒ `0110` — ✅ `ShipmentWeight.cs:18-57`; cột `≥ 0` (entity NÉM khi âm — `Shipment.cs:104-105`) |
| *(nhóm cột snapshot giao — G1, S4)* `RecipientName` `varchar(256)` · `RecipientPhone` `varchar(32)` · `DeliverySchemaVersion` `int` · `DeliveryTinhCode` / `DeliveryHuyenCode` / `DeliveryXaCode` `varchar(32)` · `DeliveryTenTinh` / `DeliveryTenHuyen` / `DeliveryTenXa` `varchar(256)` · `DeliverySoNhaDuong` `varchar(512)` · `DeliveryDiaChiDayDu` `varchar(1024)` | như cột trái | ✔ (tất cả) | ⭐ **bản sao** snapshot giao hàng đã gửi hãng: tên + SĐT người nhận, `SchemaVersion`, mã/tên tỉnh-huyện-xã, số nhà-đường, địa chỉ đầy đủ (`D-108` (6), `D-77`) | SHP-001 (P1) | ⬜ kế hoạch (migration `W20-2c`); `SHP-002` §5.2 trỏ về đây (F7 đạt). Là PII ⇒ thuộc nợ ẩn danh `ADDR-004` ADR-11/B11 (`D-108` N3) |
| `FailureCode` / `FailureReason` | `varchar(64)` / `varchar(2048)` | ✔ / ✔ | lỗi gần nhất | SHP-001 | ⚠️ **đã che** dữ liệu nhạy cảm (BR-012) |
| `CreatedAtUtc` | `timestamptz` | ✖ | thời điểm tạo bản ghi | SHP-001 | |
| `RowVersion` | `xmin` (ánh xạ `uint`) | ✖ | optimistic concurrency | cả hai | `IsRowVersion()` ⇒ cột hệ thống `xmin` (`XC-002` §5.2.3) |

**Bảng `ShpShipmentCreateAttempts`** — ⭐ **NHẬT KÝ APPEND-ONLY** cho mỗi lần gọi hãng (do `SHP-001` sở hữu)

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant | **nullable** (Q20, `D-114`) — khớp `ShpShipments.TenantId` và các bảng khác: 1 tenant ⇒ `NULL`; mọi unique index bảng này `NULLS NOT DISTINCT` (bên dưới) |
| `ShipmentId` | `uuid` | ✖ | vận đơn | |
| `AttemptNo` | `int` | ✖ | dòng **thử tạo** (`Result` ∈ `Created`/`Rejected`/`TransientFailure`/`DuplicateIgnored`): `AttemptNo` = `SubmitAttemptCount` đã commit ở Pha 2 (≥ 1). Dòng **huỷ** (`Result = Cancelled`): `AttemptNo = 0` — không thuộc chuỗi thử tạo, tối đa **một** dòng vì `Cancelled` hấp thụ và dòng chỉ ghi khi hãng đã xác nhận huỷ (A4) | ⭐ nằm trong unique index (idempotency) — dòng huỷ mang `0` nên không đụng dòng `Created` cùng `Shipment`; CHECK `(Result = 4 AND AttemptNo = 0) OR (Result <> 4 AND AttemptNo >= 1)`; **không** vào `ClientOrderCode` (`D-109`) |
| `ClientOrderCode` | `varchar(64)` | ✖ | mã đã gửi hãng | **phải trùng** `ShpShipments.ClientOrderCode` |
| `Result` | `int` | ✖ | `Created=0` · `Rejected=1` · `TransientFailure=2` · `DuplicateIgnored=3` · `Cancelled=4` | Ánh xạ `FailureKind → Result` (`D-130`, BR-026): `Business`/`Configuration` ⇒ `Rejected` · `Transient` ⇒ `TransientFailure` · `None` ⇒ `Created` (khi đủ mã + phí + tiền tệ — S11/S17); `None`/`AlreadyExisted` ⇒ `DuplicateIgnored` **chỉ khi** hãng trả đủ mã + phí + tiền tệ hợp lệ (S17); `None`/`AlreadyExisted` thiếu mã **hoặc** thiếu/sai phí-tiền tệ ⇒ `TransientFailure` + `0103` (§3.2 #3, S11); 0 giá trị mới |
| `ProviderTrackingCode` | `varchar(64)` | ✔ | mã hãng trả ở **lần gọi đó** (`D-517` (2), S16) | ghi ở attempt `Created`, `DuplicateIgnored` (A1 (a)) và `TransientFailure` nhánh S11 khi mã hợp lệ; mã rỗng/khoảng trắng/> 64 ký tự ⇒ `NULL`, **không** cắt. **Không** index, **không** unique (lần thử sau có thể nhận mã khác). CHECK `CK_ShpShipmentCreateAttempts_Created_TrackingCode` (dưới) |
| `FailureCode` | `varchar(64)` | ✔ | mã lỗi nghiệp vụ | `FailureCode` của adapter **nguyên văn**; rỗng/không thuộc tập hằng `const string` của `ShippingHubErrorCodes` (kể cả `eCommerce:Shipping:0999`) ⇒ `0103` (`D-130` (2), D-518) |
| `FailureMessage` | `varchar(2000)` | ✔ | thông điệp **đã cắt ngắn + đã che** | 🚨 **cấm** PII |
| `RequestPayloadHash` | `char(64)` | ✖ | SHA-256 của payload **canonical** đã gửi | phát hiện xung đột khoá (kế thừa `XC-002` BR-XC-002-005) |
| `DurationMs` | `int` | ✖ | thời gian lời gọi | `XC-005` §5.2 |
| `CorrelationId` | `varchar(64)` | ✔ | truy vết end-to-end | |
| `OccurredAtUtc` | `timestamptz` | ✖ | thời điểm | |
| `RowVersion` | `xmin` | ✖ | optimistic concurrency | |

> 🔒 **APPEND-ONLY:** `ClientOrderCode`, `RequestPayloadHash`, `AttemptNo`, `OccurredAtUtc`, `ProviderTrackingCode` **cấm** `UPDATE`/`DELETE`.
> Sửa sai ⇒ ghi dòng mới. Đây là **dấu vết duy nhất** chứng minh ta đã gọi hãng hay chưa (ADR-02 Pha 2).

**Index & ràng buộc** *(phần hay bị bỏ sót nhất — `docs/templates/feature-design-template.md:214`)*

| Bảng | Loại | Cột | Mục đích |
|---|---|---|---|
| `ShpShipments` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ProviderCode, ClientOrderCode)` | ⭐ **hàng rào chống tạo 2 vận đơn cho 1 đơn** (BR-003/004) — câu trả lời cho *"bỏ lock đi, DB có chặn không?"* (`XC-003` D2) |
| `ShpShipments` | **UNIQUE** | `(TenantId, OrderId, Generation)` `NULLS NOT DISTINCT` | ⭐ (`D-109`) mỗi đơn một `Shipment` cho mỗi generation — chặn hai Pha 1 đồng thời (`23505` ⇒ A5); đòi `NULLS NOT DISTINCT` vì `TenantId` có thể `NULL` (ghi chú dưới) |
| `ShpShipments` | CHECK | `Generation >= 1` | `D-109` |
| `ShpShipments` | **UNIQUE partial** `NULLS NOT DISTINCT` `WHERE "ProviderTrackingCode" IS NOT NULL` | `(TenantId, ProviderCode, ProviderTrackingCode)` | tra vận đơn từ webhook (`SHP-002` §5.2). 🚨 **Phải partial**: `NULLS NOT DISTINCT` coi `NULL` bằng nhau trên **mọi** cột, mà mọi `Shipment` chưa `Created` (`Draft`/`Submitting`/`SubmitFailed`, và `Cancelled` từ `Draft`) có `ProviderTrackingCode = NULL` (§5.2) ⇒ không partial thì `Shipment` thứ hai chưa có mã cùng tenant + hãng dính `23505`, và Pha 1 hiểu nhầm là A5. `SHP-002` §5.2 phải sửa **cùng định nghĩa** (F11) |
| `ShpShipments` | INDEX | `(TenantId, Status, SubmitAttemptCount)` | ⭐ job thử lại: *"vận đơn `Submitting`/`SubmitFailed` chưa vượt trần"* |
| `ShpShipments` | INDEX | `(TenantId, OrderId)` | tra vận đơn theo đơn (**A5**) |
| `ShpShipments` | INDEX | `(TenantId, Status, SlaDueAtUtc)` | job đối soát `SHP-002` |
| `ShpShipments` | CHECK | `CodAmount >= 0 AND ShippingFee >= 0 AND EstimatedShippingFee >= 0` | bất biến tiền ở tầng DB (`ShippingFee` `NULL` ⇒ thoả) |
| `ShpShipments` | CHECK | `CodCurrency ~ '^[A-Z]{3}$' AND ShippingFeeCurrency ~ '^[A-Z]{3}$'` | theo khuyến nghị `XC-001` §5.2 (`ShippingFeeCurrency` `NULL` ⇒ thoả) |
| `ShpShipments` | CHECK `CK_ShpShipments_PhiKhiCoTrangThaiHang` | `"Status" IN (9, 10, 11, 12) OR ("ShippingFee" IS NOT NULL AND "ShippingFeeCurrency" IS NOT NULL)` | G3 (`D-516` (1), S4): `Created 0`…`Returned 8` **bắt buộc** có phí; miễn `Cancelled 9` (có thể từ `Draft`), `Draft 10`, `Submitting 11`, `SubmitFailed 12` — số theo enum `SHP-002` §5.2 |
| `ShpShipments` | CHECK | `ClientOrderCode <> ''` | **không** có `Shipment` nào thiếu `ClientOrderCode` (sinh ở Pha 1, nên đúng với mọi `Status` — không phụ thuộc số của enum, Q16) |
| `ShpShipmentCreateAttempts` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ShipmentId, AttemptNo)` | chống ghi trùng nhật ký khi 2 luồng cùng thử; dòng huỷ mang `AttemptNo = 0` nên không trùng dòng `Created` (A4) |
| `ShpShipmentCreateAttempts` | CHECK | `(Result = 4 AND AttemptNo = 0) OR (Result <> 4 AND AttemptNo >= 1)` | giữ định nghĩa `AttemptNo` ở trên |
| `ShpShipmentCreateAttempts` | INDEX | `(TenantId, ClientOrderCode)` | tra lịch sử gọi hãng của một mã đơn |
| `ShpShipmentCreateAttempts` | UNIQUE partial `NULLS NOT DISTINCT` | `(TenantId, ShipmentId, Result) WHERE Result = 0` | ⭐ **chỉ MỘT** lần `Created` cho mỗi vận đơn — hàng rào DB thứ hai cho BR-004 |
| `ShpShipmentCreateAttempts` | CHECK | `RequestPayloadHash ~ '^[0-9a-f]{64}$'` | bắt buộc SHA-256 hex thường |
| `ShpShipmentCreateAttempts` | CHECK `CK_ShpShipmentCreateAttempts_Created_TrackingCode` | `"Result" <> 0 OR "ProviderTrackingCode" IS NOT NULL` | attempt `Created` (= 0) **bắt buộc** có mã; attempt khác được `NULL` hoặc có mã (S11, `DuplicateIgnored`) — `D-517` (2), S16 |
| `ShpShippingRates` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ShippingServiceId, FromProvinceCode, ToProvinceCode, WeightFromGrams, EffectiveFrom)` | chống trùng khung giá |
| `ShpCarriers` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ProviderCode)` | một hãng một bản ghi/tenant |
| `ShpShippingServices` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, CarrierId, ProviderServiceId, EffectiveFrom)` | chống trùng khung hiệu lực |

> ⚠️ **`NULLS NOT DISTINCT` (kế thừa `XC-004` F1, `SHP-002` §5.2, quy ước `docs/coding-conventions.md:107`):** hệ thống hiện chạy **1 tenant** ⇒ `TenantId`
> **có thể là `NULL`**, và PostgreSQL mặc định coi `NULL` là **khác nhau** ⇒ unique index thường **mất tác dụng im lặng**.
> Vì vậy **mọi unique index mới ở bảng trên đều có `NULLS NOT DISTINCT`** (bảng chưa tạo ⇒ làm ngay trong migration đầu, không có dữ liệu cũ).
> Cách khai (khuôn **Loyalty**, `SHP-001-arch.md` §4, quyết định của decider cho `SHP-001-Q-N234-1`): annotation chuỗi `"Npgsql:NullsDistinct"` = `false` trên index (tương đương `AreNullsDistinct(false)`; module **không** tham chiếu Npgsql) — `modules/Loyalty/eCommerce.Loyalty.EntityFrameworkCore/LoyaltyDbContextModelCreatingExtensions.cs:48,63-66`; tên index là hằng `ShippingHubConsts.IndexNames` (khuôn `LoyaltyConsts.IndexNames` — `modules/Loyalty/eCommerce.Loyalty.Domain/LoyaltyConsts.cs:34-41`). Migration **do EF sinh** (có `.Designer.cs`), **không** dùng `migrationBuilder.Sql`. Bằng chứng phải đo: test bất biến đọc `pg_index.indnullsnotdistinct` cho **mọi** unique index, kể cả 2 index partial (`ProviderTrackingCode`, `Result = 0`).
> Ngoại lệ có chủ ý: index `(TenantId, ProviderCode, ProviderTrackingCode)` là **partial** (xem dòng index) vì `ProviderTrackingCode` có `NULL` hợp lệ.
> Các câu lệnh DDL ở bảng trên là **mô tả, chưa chạy** trên PostgreSQL (§11 giới hạn môi trường) ⇒ `TC-32` và `TC-49` chạy **với `TenantId = NULL`** là bằng chứng.

---

## 6. Hợp đồng API

### 6.1 Application Service & Domain Service

| Mục | Giá trị |
|---|---|
| Interface (nội bộ) | `IShipmentAppService` — `eCommerce.ShippingHub.Application.Contracts`. ✅ **Một** interface dùng chung `SHP-001`/`SHP-002`/`SHP-004` (Q7b, `D-116`): `SHP-001` là chủ tệp interface (cùng chủ `ShpShipments` — ADR-09); `SHP-002`/`SHP-004` thêm method ở bảng "phần thuộc" của mình; `GetAsync`/`GetListAsync` chung **một** bản (`SHP-002` §6.1). **Danh sách đóng có tên** (`D-118`, làm rõ `D-116` ⑥): interface `IApplicationService` có tên chứa `Shipment` của `eCommerce.ShippingHub.Application.Contracts` chỉ gồm `IShipmentAppService` (vận đơn — một cửa cho `ShpShipments`, ADR-09) và `IShipmentCodAppService` (cửa đổi COD có OTP của `SHP-003` §6.1, ADR-07 — **không** khai method vận đơn). Bốn method `CreateShipmentAsync`, `CancelShipmentAsync`, `EstimateOrderFeeAsync`, `EstimateCartFeeAsync` được khai **đúng 1** lần, trên `IShipmentAppService`; ca quét `TC-53` (§14.1) đo điều này, `TC-19` dùng chung hằng danh sách. ⬜ kế hoạch (module chưa có code — §15.2 F1) |
| Implementation | **Một** `ShipmentAppService` — `eCommerce.ShippingHub.Application`; được tách tệp bằng `partial class` theo tài liệu sở hữu; logic nặng ở domain service/interface riêng (vd `IShipmentStatusReconciler`), app service là lớp mỏng (`D-116`) |
| Interface (adapter) | `IShippingCarrierProvider` — **một implementation cho mỗi hãng**; chọn qua `IShippingCarrierProviderFactory` (khuôn giống `ChannelConnectorFactory` — `modules/ChannelHub/eCommerce.ChannelHub.Application/Connectors/ChannelConnectorFactory.cs:9`–`40`) |
| Khung gọi hãng (adapter GHN — ✅ as-built `W20-2e`, S19) | `GhnCarrierProvider` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:21`) nhận **typed `HttpClient`** qua constructor (`:45`–`50`); Host đăng ký `AddHttpClient<GhnCarrierProvider>("ghn")` (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:299`; hằng `HttpClientName = "ghn"` — `GhnCarrierProvider.cs:29`). Project module **không** có gói `Microsoft.Extensions.Http` ⇒ **không** dùng `IHttpClientFactory`; **0** gói mới (khuôn `VnPayPaymentProvider`). Host **không** đặt `HttpClient.Timeout`; timeout **từng lời gọi** do adapter áp bằng `CancellationTokenSource.CancelAfter` từ Setting `ShippingHub.CallTimeoutSeconds` (`:197`, `:223`–`224`; thiếu/không phải số/`< 1` ⇒ mặc định `10` — `:348`–`352`). Test adapter dựng `new HttpClient(handlerGiả)` (`test/eCommerce.Tests/ShippingHub/GhnCarrierProviderTests.cs:146`), 0 lời gọi mạng thật. Kiểm cấu hình, ánh xạ HTTP → kết quả, retry: §7.3 |
| `[Authorize]` | **cấp CLASS** (bắt buộc — `XC-004` BR-XC-004-001; tiền lệ `src/eCommerce.Application/Channels/ChannelAppService.cs:28`). `SHP-001` **không** có ngoại lệ. Permission theo **từng method** (P12, §9). `[UnitOfWork(isTransactional: false)]` **chỉ** trên method cần (BR-002: `CreateShipmentAsync`, `CancelShipmentAsync`) — **không** đặt ở class (`D-116`; `TC-08` quét theo method) |

```csharp
namespace eCommerce.ShippingHub.Carriers;

/// 🚨 Vì sao phải là abstraction: GHN (2 cấp, có cờ "địa chỉ mới") KHÁC GHTK (3 cấp, chưa xác minh).
///    Nếu nhét chi tiết GHN vào tầng app service thì SHP-004 sẽ phải SỬA LÕI (ADR-01, ADR-06).
public interface IShippingCarrierProvider
{
    /// Mã hãng: "ghn", "ghtk"… Phải khớp ShpCarriers.ProviderCode.
    string ProviderCode { get; }

    /// Mô hình địa chỉ hãng chấp nhận — để tầng trên biết địa chỉ này có gửi được không (E2).
    CarrierAddressModel SupportedAddressModel { get; }

    /// Lấy phí. KHÔNG ghi DB, KHÔNG đổi trạng thái.
    Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default);

    /// ⭐ Tạo vận đơn. BẮT BUỘC idempotent theo request.ClientOrderCode (BR-SHP-001-003/004).
    Task<CarrierCreateShipmentResult> CreateShipmentAsync(
        CarrierCreateShipmentRequest request, CancellationToken ct = default);

    /// Huỷ vận đơn — CHỈ hợp lệ khi hãng CHƯA lấy hàng (A4).
    Task<CarrierCancelResult> CancelShipmentAsync(
        CarrierCancelRequest request, CancellationToken ct = default);
}

/// Địa chỉ TRUNG TÍNH — mang CẢ 2 cấp và 3 cấp (ADR-06). KHÔNG có trường riêng của GHN.
/// Các trường *Code là MÃ CỦA HÃNG, lấy từ cửa mã ResolveCarrierAddressCodeByCodeAsync (D-110, BR-SHP-001-020) — không tự tra bảng ánh xạ.
/// 🔒 D-108: RecipientName/RecipientPhone/AddressLine/Name* lấy từ SNAPSHOT GIAO HÀNG TRÊN ĐƠN (qua hợp đồng Sales) — KHÔNG từ DTO vào của API (BR-SHP-001-021).
public sealed record CarrierAddress(
    string RecipientName,
    string RecipientPhone,
    string AddressLine,
    string? ProvinceCode,
    string? ProvinceName,
    string? DistrictCode,      // cấp huyện — rỗng với mô hình 2 cấp
    string? DistrictName,
    string? WardCode,
    string? WardName);

/// Số lượng là decimal(18,3) (D-31); WeightGrams là cân nặng MỘT đơn vị (gram, int).
public sealed record CarrierShipmentItem(string Sku, decimal Quantity, int WeightGrams);

/// Đầu vào TÍNH PHÍ — chỉ MÃ HÃNG + số đo, KHÔNG có tên/SĐT/địa chỉ chữ (không PII, không làm vỡ khoá cache). ⬜ kế hoạch.
/// Các trường *Code là mã của hãng từ cửa mã D-110 (đúng cấp mô hình hãng: 2 cấp ⇒ DistrictCode = null).
/// Payload GHN thật cần trường nào: chưa xác minh (§15.1 Q2, R3-2) — record này là hợp đồng trung tính, adapter map sang payload.
/// 🔑 Khoá cache phí (BR-024) = TenantId + ProviderCode + MỌI trường dưới đây TRỪ CorrelationId (chỉ để log, KHÔNG vào khoá).
///    (1) Chuẩn hoá khi DỰNG request (cùng instance gửi provider và đưa vào hàm lập khoá): trim; mã chuỗi rỗng ⇒ null;
///        KHÔNG đổi hoa/thường (mã hãng coi là chuỗi mờ). Hàm lập khoá KHÔNG chuẩn hoá lại — nó nhận đúng cái provider nhận.
///    (2) Mã hoá KHÔNG VA CHẠM, tiền tố độ dài từng trường, theo thứ tự: TenantId, ProviderCode, rồi các trường theo THỨ TỰ KHAI BÁO:
///        null ⇒ "-" ; giá trị ⇒ "{n}:{v}" với v = chuỗi (TenantId dạng Guid "N"; số nguyên dạng bất biến văn hoá, "0" cho 0),
///        n = số byte UTF-8 của v (thập phân). Không có dấu phân cách khác; "-" không thể mở đầu "{n}:" ⇒ giải mã được duy nhất.
///        Ba giá trị khác nhau: null ⇒ "-" · rỗng ⇒ "0:" (chỉ xảy ra với CurrencyCode/ProviderCode — mã rỗng đã thành null ở (1)) · 0 ⇒ "1:0".
///        Ví dụ va của bản cũ (ghép trần): (1250, 250000) ⇒ "4:1250" "6:250000" ≠ (12502, 50000) ⇒ "5:12502" "5:50000";
///        (1250, null) ⇒ "4:1250" "-" ≠ (125, 0) ⇒ "3:125" "1:0".
///    (3) Khoá = "shipping:fee-estimate:v1:" + SHA-256 hex chữ thường của chuỗi (2) (độ dài khoá cố định). Đổi quy tắc ⇒ tăng "v1".
///    🚨 CẤM string.Concat/Join trần các trường. Hàm lập khoá là hàm thuần ở ShippingHub.Domain (TC-58).
///    CodAmountMinorUnits ở trong khoá vì chưa xác minh hãng có tính phí theo COD hay không (khoá rộng hơn thì chỉ giảm tỉ lệ trúng cache, không sai phí).
public sealed record CarrierFeeRequest(
    string? FromProvinceCode,
    string? FromDistrictCode,
    string? FromWardCode,
    string? ToProvinceCode,
    string? ToDistrictCode,
    string? ToWardCode,
    string? ProviderServiceId,
    int TotalWeightGrams,               // đã làm tròn lên gram nguyên (BR-023)
    long? CodAmountMinorUnits,          // số NGUYÊN minor units (BR-008); null khi ước tính giỏ chưa có COD
    string CurrencyCode,
    string CorrelationId);

/// Kết quả TÍNH PHÍ (D-129) — cùng khuôn lỗi với CarrierCreateShipmentResult/CarrierCancelResult. ⬜ kế hoạch.
/// Bất biến (giữ ở factory/constructor của record, KHÔNG để từng adapter tự giữ — dựng sai ⇒ NÉM, lỗi lập trình):
///   Success = true  ⇔ FailureKind = None ∧ Fee ≠ null ∧ Fee ≥ 0 ∧ CurrencyCode khác rỗng ∧ FailureCode = null
///   Success = false ⇒ FailureKind ≠ None ∧ FailureCode khác rỗng (mã của TA, "eCommerce:Shipping:…") ∧ Fee = null (không có "phí một nửa")
/// FailureMessage ĐÃ CHE (BR-012). Dùng lại CarrierFailureKind — 0 enum mới. KHÔNG có ProviderServiceId/SLA/phụ phí (trường hãng chưa xác minh, R3-1/R3-2).
/// KHÔNG có IsEstimate/FailureReason: đó là trường của ShippingFeeEstimateDto ở tầng app (BR-025); app đổi Fee sang Money (XC-001).
/// Chỉ Success = true mới được ghi cache (BR-024, D-116).
public sealed record CarrierFeeResult(
    bool Success,
    decimal? Fee,
    string? CurrencyCode,
    string? FailureCode,
    CarrierFailureKind FailureKind,
    string? FailureMessage);

/// D-131 (BR-027): dựng ĐÚNG MỘT LẦN bởi một hàm dựng ở app, dưới khoá, TRƯỚC khi commit Submitting; lỗi dựng ⇒ NÉM 0102 + InnerErrorCode, 0 dòng ghi
/// (0110/0111/0112 đã kiểm ở Pha 0 trước Pha 1 — S13).
/// Provider nhận nguyên instance này — CẤM dựng lại / tra cửa mã lần hai sau khi Submitting đã commit.
/// Hàm dựng (✅ as-built, D-521 (1)): ShipmentRequestBuilder.BuildAsync(Shipment, ShippingHubProviderOptions, CarrierAddressModel,
///   IReadOnlyList<OrderShippingLineDto> lines, string? note, string correlationId, ct) — ShipmentRequestBuilder.cs:56-63.
///   TotalWeightGrams / CodAmountMinorUnits / CurrencyCode / ToAddress CHỈ từ Shipment (:77-80, :94-96, :107-109) — CẤM tính lại từ lines;
///   lines (đọc qua IOrderShippingDirectory) chỉ dựng Items (:101); CarrierAddressModel = ShpCarriers.AddressModel (nguồn chọn số cấp mã).
public sealed record CarrierCreateShipmentRequest(
    string ClientOrderCode,             // 🚨 khoá chống trùng ỔN ĐỊNH (BR-003)
    CarrierAddress ToAddress,
    CarrierAddress FromAddress,
    int TotalWeightGrams,
    long CodAmountMinorUnits,           // ⭐ số NGUYÊN minor units, KHÔNG decimal (BR-008)
    string CurrencyCode,
    string? ProviderServiceId,
    string? Note,                       // HTTP: note của request hiện tại; job thử lại: luôn null (0 cột Note — D-521 (1)(iii))
    IReadOnlyList<CarrierShipmentItem> Items,
    string CorrelationId);

/// S11: Success mà thiếu ProviderTrackingCode hợp lệ, HOẶC thiếu ActualShippingFee / phí âm, HOẶC CurrencyCode không khớp ^[A-Z]{3}$
///      ⇒ cùng nhánh "thành công không mã": attempt TransientFailure + 0103, SubmitFailed, NÉM SAU commit (§3.2 #3) — không bao giờ Created thiếu phí.
/// S17: AlreadyExisted xét TRƯỚC Success — adapter không cần đặt Success = true; Created (attempt DuplicateIgnored) chỉ khi đủ mã + phí + tiền tệ (A1).
public sealed record CarrierCreateShipmentResult(
    bool Success,
    bool AlreadyExisted,                // hãng báo "mã đơn đã tồn tại" (A1) — xét trước Success (S17)
    string? ProviderTrackingCode,       // ⭐ bắt buộc khác rỗng, ≤ 64 ký tự khi Success (§3.2 #3, S16)
    decimal? ActualShippingFee,         // phí HÃNG báo — nguồn sự thật (ADR-04); bắt buộc ≥ 0 khi Success (S11)
    string? CurrencyCode,               // bắt buộc ^[A-Z]{3}$ khi Success (S11)
    DateTime? SlaDueAtUtc,
    string? ProviderServiceId,
    string? FailureCode,                // mã lỗi nghiệp vụ của TA
    CarrierFailureKind FailureKind,     // None / Business / Transient / Configuration
    string? FailureMessage);            // ⚠️ ĐÃ CHE trước khi trả ra

public enum CarrierFailureKind { None = 0, Business = 1, Transient = 2, Configuration = 3 }

/// Huỷ CHỈ gọi được khi đã có mã vận đơn (Shipment ở Created, A4) — Draft huỷ nội bộ, Submitting KHÔNG huỷ (§3.2 #6).
/// Trường nào hãng thật sự cần: chưa xác minh (§15.1 Q2) — ở đây chỉ chốt phần ta luôn có.
public sealed record CarrierCancelRequest(
    string ProviderTrackingCode,        // bắt buộc khác rỗng — không có mã ⇒ không gọi hãng
    string ClientOrderCode,
    string Reason,
    string CorrelationId);

public sealed record CarrierCancelResult(
    bool Success,                       // chỉ true khi HÃNG xác nhận huỷ — chưa xác nhận thì Shipment giữ Created (§7.3)
    string? FailureCode,
    CarrierFailureKind FailureKind,
    string? FailureMessage);            // ⚠️ ĐÃ CHE trước khi trả ra

/// Chọn provider theo mã hãng. Thêm hãng mới = thêm một implementation (SHP-004).
public interface IShippingCarrierProviderFactory
{
    IShippingCarrierProvider Get(string providerCode);
    bool IsSupported(string providerCode);
    /// S6: provider cài thêm IShippingCarrierLookup ⇒ trả; không ⇒ null (GHN hôm nay — API tra chưa xác minh, R3-2).
    IShippingCarrierLookup? TryGetLookup(string providerCode);
}

/// S6: khả năng TRA theo ClientOrderCode = interface TUỲ CHỌN (thêm, KHÔNG đổi IShippingCarrierProvider) — §7.3, A2.
public interface IShippingCarrierLookup
{
    string ProviderCode { get; }
    Task<CarrierLookupResult> LookupByClientOrderCodeAsync(string clientOrderCode, CancellationToken ct = default);
}

/// S20 — hình dạng AS-BUILT W20-2e (modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/CarrierLookupResult.cs:10-66), cùng khuôn lỗi D-129.
/// Bất biến giữ ở constructor (dựng sai ⇒ NÉM ArgumentException / ArgumentOutOfRangeException — :31-47):
///   FailureKind phải là giá trị đã định nghĩa của enum (ShippingHubGuard.DefinedEnum)
///   Success = true  ⇒ FailureKind = None ∧ FailureCode = null ∧ ActualShippingFee (nếu có) ≥ 0
///   Found = true    ⇒ Success = true ∧ ProviderTrackingCode khác rỗng
///   Success = false ⇒ Found = false ∧ FailureKind ≠ None ∧ FailureCode khác rỗng
///   Success = true ∧ Found = false = hãng xác nhận KHÔNG có vận đơn mang mã này.
/// Constructor KHÔNG kiểm CurrencyCode (^[A-Z]{3}$), độ dài mã (≤ 64) hay phí bắt buộc khi Found — và KHÔNG được thêm vào đây (D-519 (2), Q24 Deferred, S22).
/// 🔒 Điều kiện ràng buộc khi adapter đầu tiên cài IShippingCarrierLookup HOẶC khi thiết kế A2 tự động: người dùng đầu tiên PHẢI phân loại Found = true
///    bằng MỘT hàm thuần MỘT chỗ theo khuôn S11/D-517 của ShipmentFailureMapper: mã rỗng / > 64 ký tự ⇒ "không mã" (CẤM cắt);
///    thiếu ActualShippingFee, phí âm, CurrencyCode không khớp ^[A-Z]{3}$ ⇒ fail-closed 0103 + log Error (KHÔNG Created, KHÔNG ghi phí, KHÔNG Generation + 1).
///    Không phát hành đường tra trước khi có hàm này + ca test (xem lại trước release — D-519 ⑤).
/// ⬜ Chưa adapter nào cài IShippingCarrierLookup (GHN chưa có API tra đã xác minh — R3-2) ⇒ TryGetLookup("ghn") = null ⇒ record CHƯA có người dùng thật (chỉ test).
public sealed record CarrierLookupResult
{
    public bool Success { get; }
    public bool Found { get; }
    public string? ProviderTrackingCode { get; }
    public decimal? ActualShippingFee { get; }
    public string? CurrencyCode { get; }
    public string? FailureCode { get; }                  // mã của TA ("eCommerce:Shipping:…")
    public CarrierFailureKind FailureKind { get; }
    public string? FailureMessage { get; }              // ⚠️ ĐÃ CHE (BR-012)

    public CarrierLookupResult(bool success, bool found, string? providerTrackingCode, decimal? actualShippingFee,
        string? currencyCode, string? failureCode, CarrierFailureKind failureKind, string? failureMessage);

    public static CarrierLookupResult NotFound();                                                         // (true, false, …, None)
    public static CarrierLookupResult Existing(string providerTrackingCode, decimal? actualShippingFee, string? currencyCode);
    public static CarrierLookupResult Failure(CarrierFailureKind kind, string failureCode, string? failureMessage);
}
```

**Nguồn đơn — hợp đồng Sales (`D-108`, ⬜ kế hoạch, chưa có trong code):** `SHP-001` đọc đơn qua **một** interface ở `eCommerce.Sales.Application.Contracts` theo khuôn `IAddressDirectory`/`ICustomerDirectory`/`IWarehouseDirectory` — tên chốt `IOrderShippingDirectory`, namespace `eCommerce.Sales` (`D-514`, S10; chữ ký: `SHP-001-arch.md` §3.3), trả DTO **bất biến** gồm: `ChannelCode`, dòng hàng (SKU + `Quantity` `decimal(18,3)`) — nguồn của `CarrierShipmentItem` gửi hãng, **COD đã chốt = `Order.CodAmount`** (`decimal?`, `Order.cs:121` — không nhận từ DTO của API; `null` ⇒ NÉM `DonChuaChotCod` `0109`, Q18 `D-114`) cùng tiền tệ của đơn, và **snapshot giao hàng** (tên, SĐT, `ShippingAddressId?` chỉ để tham chiếu, bản sao các trường `DiaChiSnapshotDto` — `AddressContracts.cs:41-54`). **Cân nặng:** hợp đồng này hiện **không** mang cân nặng SKU, và `Catalog.Application.Contracts` **chưa** có interface đọc cân nặng (chỉ có `IChannelDirectory` — `HienThiKenhDtos.cs:77`; `ProductDtos.cs:35` chỉ là DTO) (⬜ kế hoạch — Q5 `D-114` chốt "Σ SKU × SL **qua interface Sales**": hợp đồng Sales này trả cân nặng SKU, ShippingHub không gọi `Catalog` trực tiếp; việc Sales lấy cân nặng từ Catalog là của `SAL-002`/`CAT-001`). Module chủ = **Sales** (`SAL-002` thiết kế cột/VO; ShippingHub **cấm** tham chiếu `Sales.Domain`/`Sales.EntityFrameworkCore`). Đổi địa chỉ trước khi tạo vận đơn = lệnh của **Sales** (thay snapshot đơn); `SHP-001` **không** có đường ghi đè.

**Nguồn mã hãng — hợp đồng Address (`D-110`, ⬜ kế hoạch WP-15, chưa có trong code):** `SHP-001` gọi **một** interface nội bộ ở `eCommerce.Address.Application.Contracts` (khuôn `IAddressDirectory` — `AddressContracts.cs:157`; tên chốt `ICarrierAddressCodeDirectory`, namespace `eCommerce.Address.Carrier` — `D-110` (1), S10; chữ ký: `SHP-001-arch.md` §3.2) với method `ResolveCarrierAddressCodeByCodeAsync(CarrierCode, SchemaVersion, Level, Code)`, trả mã/cấp/tên **của hãng** + khoá đơn vị ta. Mỗi lời gọi nhận **một** đơn vị; **cấp** nào được tra (xã / tỉnh+huyện+xã) theo mô hình địa chỉ của hãng (Q1 đã chốt `D-114`: hỗ trợ cả hai; GHN theo cờ `AddressModel` — §6.4; GHTK: `SHP-004-Q1`). `Address` hiện thực: tra đơn vị bằng khoá tự nhiên qua `AdministrativeUnitResolver.TraTheoMa` (`AdministrativeUnitResolver.cs:20-43`; không thấy ⇒ `Address:0001`, phiên bản sai ⇒ `Address:0005` — `AddressErrorCodes.cs:10,25`) rồi gọi **đúng** hàm thuần `CarrierAddressMappingResolver.TraNguoc` của `D-89` (một logic, hai cửa vào). Ràng buộc phía `SHP-001`: dùng **đúng** `SchemaVersion` của snapshot (**cấm** tra chéo phiên bản; snapshot V1 không có ánh xạ ⇒ NÉM như `D-89`, đường gỡ thuộc Q12); kiểu `Level` **không** được kéo `eCommerce.Address.Domain` vào ShippingHub (cách chọn: `addr-002` §6.1, §15.2 **F10**). Method Guid `ResolveCarrierAddressCodeAsync` (`D-89`) vẫn có cho bên đã cầm Id (vd màn quản trị) — đường tạo vận đơn/ước tính **theo đơn** **không** dùng nó và **không** đọc `IAddressDirectory.TimTheoIdAsync` theo `ShippingAddressId` (ngoại lệ ước tính giỏ của `D-108` giữ). Snapshot trên `Order` và `DiaChiSnapshotDto` **không** thêm trường Guid đơn vị.

**DTO vào theo `D-108`:** `CreateShipmentDto` (chỉ còn `note` — mẫu §6.2) và `EstimateOrderShippingFeeDto` (**theo đơn**, mang `orderId`) **không** có `recipientName`/`recipientPhone`/`addressLine`/`*Code` địa chỉ/`AddressId`/`OurAdministrativeUnitId`; riêng `CreateShipmentDto` **không** có `codAmount`/`currency`/`items` (COD, tiền tệ, dòng hàng đọc từ đơn qua hợp đồng Sales — BR-021: nhân viên kho gõ COD khác đơn thì hãng thu hộ sai tiền mà không guard nào chặn). **Ngoại lệ duy nhất:** ước tính phí **cho giỏ** (chưa có đơn) dùng DTO **riêng** `EstimateCartShippingFeeDto` (method `EstimateCartFeeAsync`) nhận `AddressId` và đọc `IAddressDirectory.TimTheoIdAsync` (`AddressContracts.cs:163`) — chỉ ước tính, không chốt (ADR-04). Hai DTO tách để `TC-36` quét DTO theo đơn mà không vướng ngoại lệ giỏ.

**Method của `IShipmentAppService` — phần do `SHP-001` sở hữu**

| Method | Input (DTO) | Output (DTO) | Permission | Ghi chú |
|---|---|---|---|---|
| `EstimateOrderFeeAsync` | `EstimateOrderShippingFeeDto` | `ShippingFeeEstimateDto` | `eCommerce.Shipping.Shipments.Estimate` | ⚠️ **chỉ ước tính** (`IsEstimate = true`); **cấm** dùng số này để chốt sổ (ADR-04). Địa chỉ từ snapshot đơn (`D-108`). `CarrierFeeResult.Success = false` ⇒ đường §7.3 (không ném, `FailureReason` = `FailureCode`, `FailureMessage` đã che, không cache — BR-025, `D-129`, `D-527`). Bảy ca "hãng chưa sẵn sàng" (không có dòng `ShpCarriers` · `IsEnabled = false` · thiếu/tắt `Providers:{code}` · factory không hỗ trợ · `AddressModel` lệch · thiếu `FromAddress` · adapter `Configuration`) ⇒ mềm `200` + `FailureReason = 0101`; đơn `CodAmount = null` ⇒ ước tính không COD (`D-528`, §12) |
| `EstimateCartFeeAsync` | `EstimateCartShippingFeeDto` | `ShippingFeeEstimateDto` | `eCommerce.Shipping.Shipments.Estimate` | như trên; chưa có đơn ⇒ nhận `AddressId` (ngoại lệ `D-108` (3)); COD luôn `null` |
| `CreateShipmentAsync` | `Guid orderId` + `CreateShipmentDto` | `ShipmentDto` | `eCommerce.Shipping.Shipments.Create` | 3 pha (ADR-02) + `[UnitOfWork(isTransactional: false)]` (BR-002); idempotent (A5); địa chỉ + COD + dòng hàng từ đơn qua hợp đồng Sales, thiếu snapshot ⇒ `DonChuaCoDiaChiGiao` trước Pha 1 (`D-108`) |
| `CancelShipmentAsync` | `Guid shipmentId` + `string reason` | `ShipmentDto` | `eCommerce.Shipping.Shipments.Cancel` | **bắt buộc** `reason`; guard #6/#8 §3.2 (từ `Draft`/`Created`, **không** từ `Submitting`); `[UnitOfWork(isTransactional: false)]` (BR-002); dưới khoá `ShippingHubLockKeys.ShipmentCreate(TenantId, OrderId)`, đọc lại `Shipment` trong khoá (`D-532` #3, §8.2 #10) |
| `GetAsync` / `GetListAsync` | `Guid id` / `GetShipmentsInput` | `ShipmentDto` / `PagedResultDto<ShipmentDto>` | `.View` | **chia sẻ** với `SHP-002` §6.1 (cùng method, cùng DTO). `GetShipmentsInput : PagedResultRequestDto` — phân trang, **không** có `Sorting` (`D-523` (12)); thứ tự cố định `CreatedAtUtc` ↓, `Generation` ↓, `Id` ↓ (✅ `ShipmentAppService.cs:518`, `ShipmentDtos.cs:56`); thêm sắp xếp sau = whitelist additive khi `SHP-002`/FE cần |
| `GetCreateAttemptsAsync` | `Guid shipmentId` | `PagedResultDto<ShipmentCreateAttemptDto>` | `.View` | **chỉ đọc** (append-only ⇒ **không** có API sửa) |
| `GetCarriersAsync` / `UpsertCarrierAsync` | — / `UpsertCarrierDto` | `ListResultDto<CarrierDto>` / `CarrierDto` | `.Carriers.View` / `.Carriers.Manage` | thay đổi `IsEnabled`/`AddressModel` ⇒ **audit** = ABP AuditLog qua interceptor (`UpsertCarrierAsync` `public virtual` — `ShipmentAppService.cs:472`) + `Comments` "trước → sau + userId" + log `Warning` `[SHP-AUDIT]`, không secret (`D-530`); `AddressModel` (DB) là nguồn chọn số cấp mã cho hàm dựng, phải tương thích options (§6.4, `D-521` (6)) |
| `GetRatesAsync` / `ImportRatesAsync` | `GetShippingRatesInput` / `ImportShippingRatesDto` | `PagedResultDto<ShippingRateDto>` / `ImportShippingRatesResultDto` | `.Rates.View` / `.Rates.Manage` | import **idempotent** theo `Import:{tenant}:{sha256(nội dung chuẩn hoá)}` qua `IIdempotencyGuard` — kế thừa `XC-002` §7.3 (`ShippingCatalogService.cs:181-203`); bảng giá **chưa** vào đường ước tính (`D-526`) |

**DTO as-built `W20-2g`** (✅ `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Shipments/ShippingFeeDtos.cs`, `ShippingCatalogDtos.cs`):

| DTO | Trường | Nguồn |
|---|---|---|
| `EstimateOrderShippingFeeDto` | `OrderId` | `ShippingFeeDtos.cs:9-12` |
| `EstimateCartShippingFeeDto` | `AddressId`, `TotalWeightGrams` (`int`) | `ShippingFeeDtos.cs:19-26` |
| `ShippingFeeEstimateDto` | `Fee` (`decimal?`), `CurrencyCode`, `IsEstimate` (luôn `true`), `ProviderCode`, `EstimatedAtUtc`, `FailureReason` (mã `eCommerce:Shipping:NNNN`), `FailureMessage` (lý do **đã che** qua `CarrierFailureMessageMasker`, không SĐT/token — BR-012, `D-527`; FE nội suy `{reason}` ← `failureMessage`) | `ShippingFeeDtos.cs:33-41` |
| `CarrierDto` | `Id`, `ProviderCode`, `DisplayName`, `IsEnabled`, `AddressModel` (không secret — BR-015) | `ShippingCatalogDtos.cs:8-13` |
| `UpsertCarrierDto` | `ProviderCode`, `DisplayName?`, `IsEnabled`, `AddressModel` | `ShippingCatalogDtos.cs:20-31` |
| `GetShippingRatesInput` | `: PagedResultRequestDto` + `ProviderCode?`, `FromProvinceCode?`, `ToProvinceCode?`, `EffectiveOn?` (`DateOnly`) | `ShippingCatalogDtos.cs:35-47` |
| `ShippingRateDto` | `Id`, `ShippingServiceId`, `ProviderCode`, `ProviderServiceId`, `FromProvinceCode`, `ToProvinceCode?`, `WeightFromGrams`, `WeightToGrams?`, `BaseFee`, `BaseFeeCurrency`, `ExtraFeePerKg?`, `EffectiveFrom`, `EffectiveTo?`, `Source`, `SyncedAtUtc?` | `ShippingCatalogDtos.cs:51-66` |
| `ImportShippingRatesDto` | `ProviderCode` + `Rows` (`ImportShippingRateRowDto` dạng JSON, 1…`ImportMaxRows = 5000` dòng; sai ⇒ validation, 0 dòng ghi) | `ShippingCatalogDtos.cs:70-116` |
| `ImportShippingRatesResultDto` | `AlreadyImported`, `ContentHash`, `TotalRows`, `Inserted`, `SkippedExisting` | `ShippingCatalogDtos.cs:123-129` |

> 📌 **`ShipmentDto.CanCancel`** (`bool`, JSON `canCancel`, **additive** — `D-520`; tên tiếng Anh theo `D-09`) **= `Shipment.CoTheHuy()`** (`D-518` Q3; `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:217-219`): `true` khi `Draft`, **hoặc** `Created` mà `LastProviderEventAtUtc` và `PendingConfirmStatus` đều `null`; `false` với mọi trường hợp khác (kể cả `Submitting`). Gán ở **một** hàm map entity → `ShipmentDto` dùng cho **mọi** đường trả `ShipmentDto` (`GetAsync`, `GetListAsync`, `CreateShipmentAsync`, `CancelShipmentAsync`, phản hồi `200` khi `Submitting` — S14 §6.2); **không** viết lại biểu thức ở app service/FE, **không** đặc cách theo `Status`. `ShipmentDto` **không** lộ `LastProviderEventAtUtc`/`PendingConfirmStatus`.
> Cờ chỉ là **gợi ý UI tại lúc đọc**, không thay guard: `CancelShipmentAsync` vẫn kiểm `CoTheHuy()` **trước** lời gọi hãng và NÉM `0105` (sự kiện hãng có thể đến sau khi FE đọc — §3.2 #6, TC-20). Cờ **không** gộp permission (`eCommerce.Shipping.Shipments.Cancel` FE đọc riêng). Khuôn: `OrderDetailDto.CanCancel` (`modules/Sales/eCommerce.Sales.Application/OrderAppService.cs:258`). ⬜ kế hoạch `W20-2f` (`ShipmentDto`/hàm map chưa có trong code); kiểm: TC-71.

> 🚨 **KHÔNG có** `ChangeCodAmountAsync` — **cấm** (BR-SHP-001-014, ADR-07). Đổi COD ở GHN cần **OTP**
> (`docs/implementation-plan.md:199`, `:426`). Yêu cầu đổi COD ⇒ `eCommerce:Shipping:0106` và chuyển cho
> quy trình thủ công của `SHP-003`.

### 6.2 REST endpoint

| Method | Route | Auth | Permission | Mô tả |
|---|---|---|---|---|
| `POST` | `/api/v1/shipping/shipments/estimate-order-fee` | Bearer (OpenIddict) | `.Estimate` | ước tính phí theo đơn |
| `POST` | `/api/v1/shipping/shipments/estimate-cart-fee` | Bearer (OpenIddict) | `.Estimate` | ước tính phí cho giỏ (chưa có đơn) |
| `POST` | `/api/v1/shipping/orders/{orderId}/shipments` | Bearer | `.Create` | ⭐ tạo vận đơn (idempotent) |
| `POST` | `/api/v1/shipping/shipments/{id}/cancel` | Bearer | `.Cancel` | huỷ trước khi hãng lấy hàng |
| `GET` | `/api/v1/shipping/shipments` · `/{id}` | Bearer | `.View` | danh sách / chi tiết (**dùng chung** với `SHP-002`) |
| `GET` | `/api/v1/shipping/shipments/{id}/create-attempts` | Bearer | `.View` | nhật ký gọi hãng (append-only) |
| `GET` | `/api/v1/shipping/carriers` | Bearer | `.Carriers.View` | danh sách hãng của tenant (không có secret — BR-015) |
| `PUT` | `/api/v1/shipping/carriers` | Bearer | `.Carriers.Manage` | đổi cấu hình hãng (audit — `D-530`) |
| `GET` | `/api/v1/shipping/rates` | Bearer | `.Rates.View` | bảng giá tạm tính (chỉ đọc — `D-526`) |
| `POST` | `/api/v1/shipping/rates/import` | Bearer | `.Rates.Manage` | nhập bảng giá idempotent |

> ✅ 6 route `W20-2g` (2 ước tính · `GET`/`PUT carriers` · `GET rates` · `POST rates/import`) — `src/eCommerce.HttpApi/Controllers/ShipmentController.cs:69-102`, uỷ quyền 1:1 sang `IShipmentAppService`.

> 📌 **Hành vi hợp đồng FE cần biết (as-built `W20-3`):** ✅ `PUT carriers` chỉ **đổi hãng đã có** — hãng chưa đăng ký ở Host/thiếu khối options ⇒ `0101`, chưa có dòng `ShpCarriers` ⇒ `404` (`ShippingCatalogService.cs:89-96`); **không** có route tạo hãng ⇒ màn hãng **không** có nút "Thêm hãng". ✅ `POST rates/import` chỉ nhận JSON `{providerCode, rows[]}` (1…5000 dòng — `ImportShippingRatesDto.ImportMaxRows`, `ShippingCatalogDtos.cs:104-117`); đọc tệp CSV là việc của FE (§10). ✅ `schema.d.ts` **không** khai header `Idempotency-Key` cho 4 route ghi (tạo/huỷ vận đơn, `PUT carriers`, `POST rates/import`) ⇒ FE **không** gửi; chống trùng ở server (A5 + UNIQUE `(TenantId, OrderId, Generation)`; huỷ theo `CoTheHuy()`; nhập theo hash nội dung ⇒ `alreadyImported`) + FE chặn bấm lặp (`disabled` + single-flight).

> 📌 **Tiền tố `/api/v1/shipping` (`D-525`, theo `D-13`/`D-14`):** mọi route Web Admin của ShippingHub (`SHP-001`/`002`/`003`) nằm trên **một** controller tường minh `ShipmentController` ở `src/eCommerce.HttpApi`; `ShipmentAppService` giữ `[RemoteService(IsEnabled = false)]` ⇒ **không** có bề mặt `/api/app/shipment*` song song. Chỉ đổi tiền tố — đường con, verb, permission, DTO giữ nguyên. ✅ `[Route("api/v1/shipping")]` (`src/eCommerce.HttpApi/Controllers/ShipmentController.cs:22`, lát `W20-2f-2`). Route webhook nhận từ hãng (dòng dưới) **không** thuộc phạm vi đổi này.

> 📌 **KHÔNG có endpoint vô danh nào trong `SHP-001`** (BR-016). Endpoint webhook **duy nhất** của module
> (`POST /api/shipping/webhooks/{providerCode}/{tenantCode}`) thuộc `SHP-002` §6.2 và là **ngoại lệ
> `[AllowAnonymous]`** — xem **F4** ở §15.2 về xung đột allowlist với `XC-004` Q1.

**Request mẫu — tạo vận đơn**

```json
{
  "note": "Giao giờ hành chính"
}
```

**Response mẫu**

```json
{
  "id": "…",
  "orderId": "…",
  "providerCode": "ghn",
  "generation": 1,
  "clientOrderCode": "0f8fad5bd9cb469fa2c5b3d2f1c0a7e1-1",
  "providerTrackingCode": "GHN123456",
  "status": "Created",
  "shippingFee": 38500,
  "shippingFeeCurrency": "VND",
  "estimatedShippingFee": 37000,
  "codAmount": 250000,
  "submitAttemptCount": 1,
  "canCancel": true
}
```

> 📌 **`ShipmentDto` không có `correlationId`** (`D-523` (8); entity không có cột, một vận đơn trải nhiều request). Truy vết theo request: header phản hồi (§10, `XC-005`); theo lần gọi hãng: `ShipmentCreateAttemptDto.correlationId` (cột `ShpShipmentCreateAttempts.CorrelationId`, §5.2).

> 📌 **`D-108`:** request **không** mang địa chỉ/người nhận — `SHP-001` lấy từ **snapshot giao hàng trên đơn** qua hợp đồng Sales; địa chỉ chỉ xuất hiện ở
> `CarrierCreateShipmentRequest.ToAddress` (gửi hãng, mã hãng tra qua cửa mã `D-110` từ mã trong snapshot) và ở bản sao snapshot lưu trên `ShpShipments` (§5.2). Đơn thiếu snapshot ⇒ `DonChuaCoDiaChiGiao` (§6.3).
> COD, tiền tệ và dòng hàng **cũng không** nằm trong request: lấy từ đơn qua hợp đồng Sales (`D-108` (2), BR-021); response vẫn trả `codAmount` đã gửi hãng.
>
> 📌 **Phản hồi theo `IdempotencyOutcome` của lời gọi hãng (S14):** `DangXuLy` / `XungDotPayload` **sau** khi `Submitting` đã commit ⇒ **không** gọi hãng, **không** ghi, trả `200` + `ShipmentDto` **hiện tại** (`status = Submitting`), **không** NÉM (job/A2 gỡ tiếp); `LaPhatLai` ⇒ dùng kết quả cũ đã lưu rồi đi Pha 3 như lần đầu (không gọi hãng lại).
>
> 📌 **`ShipmentCreateAttemptDto`** (`GET …/create-attempts`) thêm trường `providerTrackingCode` (`string?`, **additive** — `D-517` (2), S16) = cột `ShpShipmentCreateAttempts.ProviderTrackingCode` (§5.2): mã hãng trả ở lần gọi đó, gồm ca "có mã, thiếu phí" (S11) mà `ShipmentDto.providerTrackingCode` vẫn `null`. ETO **không** đổi (`D-517` (4)).
>
> ⚠️ **Mã vận đơn `GHN123456` và endpoint thật là MINH HOẠ CẤU TRÚC, KHÔNG phải đặc tả đã kiểm chứng.**
> Tài liệu API chính thức của GHN **chưa được đọc** trong lần viết tài liệu này (§15.1 Q2);
> việc gửi email hỏi NCC vẫn **đang treo** (`docs/implementation-plan.md:321`). Không được code theo ví dụ này.

### 6.3 Mã lỗi nghiệp vụ (`ShippingHubErrorCodes` — **module tự sở hữu**, ADR-10)

> ✅ **Dải số chia theo trăm (Q7, `D-114`):** `SHP-001` = `01xx` · `SHP-002` = `02xx` · `SHP-003` = `03xx` · `SHP-004` = `04xx` — cùng khai trong **một** class `ShippingHubErrorCodes`.
> Số cũ `0013`–`0018` của tài liệu này đã đổi thành `0101`–`0106`; hai mã mới `DonChuaCoDiaChiGiao` (`D-108`) và `VanDonCuChuaRoKetQua` (`D-109`) nhận `0107`/`0108`; `0109`–`0111` (`D-114`), `0112` `CanNangVuotGioiHan` (`D-116`) và `0113` `HangKhongPhanHoi` (`D-512`) nối tiếp.
> ⚠️ Ba tài liệu kia còn ghi dải cũ (`SHP-002` §6.2 `0001`–`0011`, `SHP-003` `0016`–`0024` — `shp-003-cod-thu-ho-doi-cod.md:566-574`, `SHP-004` `0012`–`0021` — `shp-004-adapter-ghtk.md:538-547`) ⇒ **mỗi tài liệu tự đổi sang dải của mình** khi tới lượt WP-14 (việc của BA từng tài liệu; chưa làm ở lượt này).
> Test (TC-38, TC-43) vẫn bám **tên** mã.

> **Cột "Thông điệp" (`D-524`):** là **văn bản gốc `vi`** để FE map theo mã trong `apps/admin-web/messages/{vi,en}.json` (khuôn `D-327` ⑤), nội suy `{…}` từ `error.data` (vd `{reason}` ← `error.data.reason`). Server **không** bản địa hoá: chỉ NÉM `BusinessException(mã)` + `WithData` (`0103` mang `provider`, `reason`, `shipmentId` — ✅ tạo `ShipmentAppService.cs:220-223`, huỷ `:458-461`; ở **ước tính**: **không** NÉM — `ShippingFeeEstimateDto.failureReason` (mã) + `failureMessage` (đã che) thay vai `data.reason`, `D-527`), không dựng `LocalizationResource` cho ShippingHub.

| Mã | HTTP | Khi nào | Thông điệp |
|---|---|---|---|
| `eCommerce:Shipping:0101` | `400` | Hãng **chưa** được cấu hình (thiếu `BaseUrl`/token/`ShopId`/`FromAddress`) — **fail-closed**. Adapter GHN (as-built `W20-2e`, S21): thiếu cả khối `Providers:ghn` ⇒ `0101` ở mọi chế độ; kiểm đủ cấu hình **chỉ** ở đường thật (`EnableLiveCalls = true`) — `BaseUrl` (URI tuyệt đối `http`/`https`), `ApiToken`, `ShopId`, path của thao tác (`FeePath`/`CreatePath`/`CancelPath`), riêng tạo vận đơn thêm `FromAddress` (`Name`/`Phone`/`AddressLine`) + `FromAddress.SchemaVersion > 0` (`GhnCarrierProvider.cs:321`–`342`), thông điệp chỉ nêu **tên** khoá thiếu; `EnableLiveCalls = false` mà `AllowSimulation = false` (mặc định) ⇒ `0101` với thông điệp `EnableLiveCalls/AllowSimulation`, 0 HTTP (`D-532` #4, ⬜ `be`); mô phỏng (`AllowSimulation = true`) không cần credential (A3) nhưng tầng app **vẫn** đòi `FromAddress` đủ ở Pha 0 (`D-521` (7)). **Tầng app Pha 0 (`D-521` (6)):** `ShpCarriers.AddressModel` không tương thích `Providers:{code}:AddressModel` ⇒ `0101` + `WithData("addressModel", …)` (✅ `CarrierAddressModels.cs:16-25`, gọi ở `ShipmentAppService.cs:118`). **Và** hãng từ chối xác thực HTTP `401`/`403` ⇒ `Configuration` + `0101` (§7.3) | `Hãng vận chuyển {provider} chưa được cấu hình.` |
| `eCommerce:Shipping:0102` | `400` | Địa chỉ **không hợp lệ** với mô hình địa chỉ của hãng (thiếu cấp bắt buộc) **hoặc** **mọi** `BusinessException` của cửa mã `Address` (`D-110`): `Address:0001`/`0002`/`0005`/`0501`/`0502`/`0504`/`0505`/`0510`, > 1 ánh xạ `DaXacMinh` (S2) — kèm `InnerErrorCode` = mã gốc | `Địa chỉ giao hàng không hợp lệ với hãng {provider}.` |
| `eCommerce:Shipping:0103` | `400` | **Nghĩa (`D-519` (1), S22):** hãng từ chối **yêu cầu** (tính phí / tạo / huỷ) — giữ nguyên giá trị, tên hằng `CarrierRejected`, HTTP `400` và mọi vai trò `D-130` (2)/S11/S18. **Chỉ** khi: hãng từ chối mà adapter **không** có mã riêng (`FailureCode` rỗng/null hoặc không thuộc tập hằng `const string` của `ShippingHubErrorCodes`, kể cả `eCommerce:Shipping:0999` — log `Error`, D-518), (attempt `Rejected`), hoặc từ chối (`Business`/`Configuration`) mà **kèm** mã vận đơn hợp lệ (attempt `TransientFailure`, giữ mã — S18), hoặc "thành công" mà **không** có mã vận đơn **hoặc** thiếu `ActualShippingFee`/`CurrencyCode` hợp lệ/phí âm (S11), gồm cả "đã tồn tại" thiếu mã/phí (A1 (b), S17) (attempt `TransientFailure` — hãng có thể đã tạo, §3.2 #3) (`D-130` tiêu đề + (2)). Từ chối có mã riêng (`0101`/`0102`/`04xx`…) ⇒ giữ **nguyên** mã đó ở attempt, ETO và lỗi trả về, HTTP theo dòng của mã đó. **Nguồn thứ hai (as-built `W20-2e`, S21):** adapter GHN **tự** trả `Business` + `0103` cho HTTP `4xx` còn lại (trừ `401`/`403`/`408`/`429` — §7.3) ở tính phí, tạo **và huỷ** — `0103` thuộc tập hằng ⇒ Pha 3 giữ nguyên (attempt `Rejected`), **không** phải nhánh "không có mã riêng" (TC-70) | `Hãng vận chuyển từ chối yêu cầu: {reason}.` |
| `eCommerce:Shipping:0104` | `409` | Vượt trần `MaxSubmitAttempts` — cần người xử lý | `Đã thử tạo vận đơn quá {n} lần, cần xử lý thủ công.` |
| `eCommerce:Shipping:0105` | `409` | Chuyển trạng thái **không hợp lệ** · `UPDATE … WHERE Status` **0 dòng** · huỷ sau khi hãng đã lấy hàng · huỷ khi `Submitting` (§3.2 #6) | `Không thể chuyển vận đơn từ {from} sang {to}.` |
| `eCommerce:Shipping:0106` | `400` | Yêu cầu **đổi COD** (bị cấm tự động hoá — ADR-07) | `Đổi tiền thu hộ cần xác thực OTP với hãng; vui lòng dùng quy trình thủ công.` |
| 🆕 `eCommerce:Shipping:0107` = `DonChuaCoDiaChiGiao` (`ShippingHubErrorCodes`) | `400` | Đơn **thiếu snapshot giao hàng** (hoặc thiếu tên/SĐT/cấp xã) — NÉM **trước Pha 1**, 0 `Shipment`, 0 lời gọi hãng (`D-108`, E10) | `Đơn hàng chưa có địa chỉ giao hợp lệ để tạo vận đơn.` |
| 🆕 `eCommerce:Shipping:0108` = `VanDonCuChuaRoKetQua` (`ShippingHubErrorCodes`) | `409` | Tạo lại `Shipment` (Generation + 1) khi `Shipment` mới nhất là `SubmitFailed` vượt trần mà có attempt `TransientFailure` **chưa tra được** kết quả ở hãng — 0 `Shipment` mới, 0 lời gọi hãng (`D-109`, §3.2 #1) | `Vận đơn trước chưa rõ kết quả tại hãng, cần xác minh trước khi tạo lại.` |
| 🆕 `eCommerce:Shipping:0109` = `DonChuaChotCod` (`ShippingHubErrorCodes`; tên tạm) | `400` | `Order.CodAmount = null` (chưa chốt COD) — NÉM **trước Pha 1**; `null` ≠ `0` (Q18, `D-114`) | `Đơn hàng chưa chốt tiền thu hộ (COD), chưa thể tạo vận đơn.` |
| 🆕 `eCommerce:Shipping:0110` = `DonThieuCanNang` (tên tạm) | `400` | `Order.WeightGram = null` **và** thiếu cân nặng của ≥ 1 SKU khi tính `Σ` — NÉM, **không** điền cân mặc định (Q5, `D-114`) | `Không xác định được cân nặng đơn hàng.` |
| 🆕 `eCommerce:Shipping:0111` = `CodKhongLaSoNguyenVnd` (tên tạm) | `400` | COD có phần thập phân khi đổi sang số nguyên VND ở biên hãng — NÉM, **không** làm tròn (Q17, `D-114`) | `Tiền thu hộ phải là số nguyên đồng.` |
| 🆕 `eCommerce:Shipping:0112` = `CanNangVuotGioiHan` (tên tạm) | `400` | `Σ` cân nặng (sau `decimal.Ceiling`) vượt `int.MaxValue` khi đổi sang `int` gram — NÉM, **không** cắt/ép kiểu im lặng (BR-023, Q5b, `D-116`) | `Cân nặng đơn hàng vượt giới hạn cho phép.` |
| 🆕 `eCommerce:Shipping:0113` = `HangKhongPhanHoi` (tên tạm) | `502` | Adapter GHN gặp lỗi tạm thời (as-built `W20-2e`, S21 — bảng đủ ở §7.3: HTTP `5xx`/`408`/`429`/mã `< 400` không phải 2xx thành công, timeout `CallTimeoutSeconds`, lỗi mạng, phản hồi 2xx không đọc được phong bì JSON, tính phí đọc được mà thiếu/âm phí) ở `GetFeeAsync`, tạo hoặc huỷ ⇒ **mọi** kết quả `FailureKind = Transient` mang mã này; **trả** kết quả mềm, **không** ném; `FailureMessage` đã che (`D-512`, `D-129`). Thuộc `ShippingHubErrorCodes` ⇒ **không** rơi vào nhánh `0103` (`D-130` (2)). GHTK giữ `0404` của `SHP-004`; tra trạng thái GHN thuộc `SHP-002` — không quyết ở đây | `Hãng {provider} tạm thời không phản hồi.` |
| `eCommerce:Lock:0001` | `409` | Không giành được khoá trong timeout (dùng mã của `XC-003`) | `Tài nguyên đang được xử lý bởi tiến trình khác, vui lòng thử lại.` |

### 6.4 Cấu hình (đề xuất) — **không hard-code endpoint hãng** (BR-011 / ADR-11)

> 📌 **Ngưỡng vận hành là ABP Setting (Q6/Q9, `D-114` P8):** các số thời gian/số lần dưới đây (timeout, retry, backoff, trần thử, chu kỳ job, TTL cache phí) là **mặc định đề xuất, chưa đo** — đổi được không cần build lại, đo lại sau pilot, `reviewBefore = release`. Setting `ShippingHub.FeeEstimateCacheTtlSeconds` (`int`, Q9 `D-116`): mặc định **`300`** (chưa đo — đo lại sau pilot bằng số lời gọi `GetFeeAsync`; `shipping_fee_discrepancy_total` chưa dùng được tới khi Pha 1 có nguồn ước tính — `D-532` ⑤); `0` ⇒ không cache; `< 0` ⇒ coi như `0` + log `Warning`. Khoá cache = `TenantId` + `ProviderCode` + toàn bộ `CarrierFeeRequest` đã chuẩn hoá, **trừ** `CorrelationId` (định nghĩa record + quy tắc chuẩn hoá: §6.1; `TotalWeightGrams` đã làm tròn — độ rộng 1 g); chỉ cache kết quả **thành công**; chỉ đường ước tính đọc cache, `CreateShipmentAsync` **không** (BR-024; §8.2 #9). Gộp bậc cân thô hơn chỉ sau khi bậc hãng được xác minh ở sandbox (R3-2, ⬜ chưa xác minh). Mặc định khai ở `SettingDefinitionProvider` của ShippingHub (⬜ kế hoạch).

> 📌 **Thứ tự ưu tiên (S7, `SHP-001-arch.md` §3.7):** ngưỡng vận hành (`SubmitRetryPeriodSeconds`, `MaxSubmitAttempts`, `StuckSubmittingMinutes`, `RateSyncPeriodSeconds`, `CallTimeoutSeconds`, `MaxRetries`, `LockWaitSeconds`, `FeeEstimateCacheTtlSeconds`) **chỉ** đọc từ ABP Setting `ShippingHub.*`; `ShippingHubOptions` (bind `"ShippingHub"`) **chỉ** chứa cấu hình hãng (`Providers:{code}:…`); cờ worker `ShippingHub:Workers:Enabled` bind **riêng** vào `ShippingHubWorkersOptions` (`D-534`, ghi chú dưới khối). Các khoá ngưỡng trong khối dưới chỉ minh hoạ **giá trị mặc định** của Setting, không phải khoá options. `RateSyncPeriodSeconds`: ⬜ **đã khai, chưa có job đọc** (`ShippingHubSettingNames.cs:14`, `:26`) — job đồng bộ bảng giá (ADR-08/§8.1/§8.2) hoãn; đổi giá trị **không** có tác dụng (`D-535`, §15.1 Q30). **Không** có Setting `ShipmentCreateLockTtlSeconds` (`D-523` (10), đã đo ở `W20-2f-1`): `IAbpDistributedLock.TryAcquireAsync(name, timeout)` chỉ nhận thời gian chờ; khoá là lease của `RedisDistributedSynchronizationProvider` (Medallion, `eCommerceHttpApiHostModule.cs:274-281`, không đặt `Expiry`) — tự gia hạn khi còn giữ, nhả khi `await using` dispose, tiến trình chết ⇒ tự hết sau ≤ ~30 s (mặc định thư viện, 🔶 chưa đo bằng `redis-cli`); mất lease ⇒ `lock_ttl_exceeded_total` (`:283-286`).

```jsonc
{
  "ShippingHub": {
    // ⚠️ KHÔNG có secret thật trong file này — token đọc từ cấu hình/secret ngoài (BR-015).
    "SubmitRetryPeriodSeconds": 300,        // job thử lại: 5 phút
    "MaxSubmitAttempts": 5,                 // trần thử tạo vận đơn (E5)
    "StuckSubmittingMinutes": 15,           // Submitting quá N phút ⇒ job tra lại (A2)
    "RateSyncPeriodSeconds": 86400,         // ⬜ đã khai, CHƯA có job đọc — job đồng bộ bảng giá hoãn, đổi giá trị KHÔNG có tác dụng (D-535)
    "Workers": { "Enabled": false },        // D-534: cờ process cho MỌI worker ShippingHub (ShippingHubWorkersOptions), mặc định C# false — xem ghi chú dưới khối
    "CallTimeoutSeconds": 10,               // timeout mỗi lời gọi hãng (NFR-009)
    "MaxRetries": 3,                        // backoff 1s → 5s → 25s (NFR-009)
    "LockWaitSeconds": 10,                  // CHỜ giành khoá (tham số timeout của ABP) — hết ⇒ E6, 409. Mặc định đề xuất (Q6, `D-114`)
    // KHÔNG có "ShipmentCreateLockTtlSeconds": khoá là lease Medallion tự gia hạn, nhả khi dispose (D-523 (10), ADR-08, §8.2)
    "Providers": {
      "ghn": {
        "Enabled": true,
        "BaseUrl": "",                      // 🔴 CHƯA có nguồn xác minh — §15.1 Q2; CẤM commit giá trị thật
        "ApiToken": "",                     // 🔒 đọc từ secret ngoài; CẤM commit (XC-004 BR-012)
        "ShopId": "",                       // GHN yêu cầu ShopId — CHƯA kiểm chứng
        "AddressModel": "TwoLevel",         // điều hãng HỖ TRỢ (business-modules-proposal.md:513); ShpCarriers.AddressModel (DB) chọn số cấp — phải bằng giá trị này hoặc giá trị này = Both, lệch ⇒ 0101 ở Pha 0 (D-521 (6))
        "FromAddress": {                    // địa chỉ kho gửi — mã đơn vị CỦA TA theo SchemaVersion, dịch sang mã hãng qua cửa mã D-110 (S12); bắt buộc cả khi EnableLiveCalls = false (D-521 (7))
          "Name": "", "Phone": "", "AddressLine": "",
          "SchemaVersion": null,            // bắt buộc — thiếu (hoặc thiếu mã cấp AddressModel cần) ⇒ 0101 ở Pha 0 (fail-closed)
          "ProvinceCode": "", "DistrictCode": "", "WardCode": ""
        },
        "DefaultServiceId": "",             // mã dịch vụ mặc định của hãng — CHƯA kiểm chứng
        "EnableLiveCalls": false,           // true ⇒ gọi hãng thật (cần BaseUrl/ApiToken/ShopId/path)
        "AllowSimulation": false            // ⭐ D-532 #4: chỉ khi true (và EnableLiveCalls = false) ⇒ mô phỏng (A3); cả hai false ⇒ 0101, 0 HTTP
      }
    }
  }
}
```

> 📌 `EnableLiveCalls` **sao chép đúng khuôn đã có**: `ShopeeOptions.EnableLiveCalls`
> (`modules/ChannelHub/eCommerce.ChannelHub.Application/ChannelHubOptions.cs:47`) và cách `ShopeeConnector`
> dùng nó để chạy toàn bộ luồng mà **không** cần credential (`.../Connectors/ShopeeConnector.cs:80`–`87`).
> Đăng ký options ở host theo khuôn `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:263`–`264`.
> **Khác khuôn Shopee (`D-532` #4):** mô phỏng phải bật rõ bằng `bool AllowSimulation` (mặc định `false`, cạnh `EnableLiveCalls` — `ShippingHubOptions.cs:42`).
> `src/eCommerce.HttpApi.Host/appsettings.Development.json` đặt `ShippingHub:Providers:ghn:AllowSimulation = true` (E2E chạy `Development` — `apps/admin-web/playwright.config.ts:72`);
> `appsettings.json` **không** bật. Fixture test dựa mô phỏng đặt `AllowSimulation = true` tường minh (cấu hình fixture, không nới kiểm). ⬜ kế hoạch `be` `W20-4`; kiểm: TC-92…TC-94.

> 🔌 **Cờ worker `ShippingHub:Workers:Enabled` (`D-534`, ⬜ kế hoạch `be` `W21-2`):** options `ShippingHubWorkersOptions { bool Enabled }`, section `"ShippingHub:Workers"`, mặc định C# `false`, `Configure<>` ở `ShippingHubApplicationModule.ConfigureServices` (khuôn `Loyalty:Workers:Enabled` — `LoyaltyApplicationModule.cs:35`, `:42-53`). Hôm nay `ShipmentSubmitRetryWorker` đăng ký **vô điều kiện** (`ShippingHubApplicationModule.cs:52-54`); sau `W21-2`: `false` ⇒ **không** `AddBackgroundWorkerAsync` nào + **một** log `Warning` lúc khởi động, `true` ⇒ đăng ký như hiện tại (không đổi job, chu kỳ, trần, `RunOnStart = true` — `ShipmentSubmitRetryWorker.cs:19`). **Một** cờ cho **mọi** worker của module, gồm job đối soát/nhặt lại của `SHP-002` (`shp-002` §6.3). Cờ **cấp process** (đổi cần khởi động lại Host), **không** thay ABP Setting hay cờ hãng (`Enabled`/`EnableLiveCalls`/`AllowSimulation`, `ShpCarriers.IsEnabled`). Theo môi trường: `appsettings.json` **không** khai; `src/eCommerce.HttpApi.Host/appsettings.Development.json` đặt `true` (dev chỉ mô phỏng); Production/Staging `false` tới khi người quyết bật `EnableLiveCalls` **và** có `D-xx` riêng cho R6 (`SHP-001-arch.md` §8 — chưa xác minh GHN chống trùng `client_order_code`, Q3) — bật = `ShippingHub__Workers__Enabled=true` + khởi động lại. Fixture test cần worker đặt cờ **tường minh**.
> **Hệ quả vận hành khi TẮT:** vận đơn `SubmitFailed`/`Submitting` kẹt **không** được thử lại/quét tự động (§3.2 #5, A2) — chỉ thao tác tay; gauge `shipping_shipments_pending_submit` **không** cập nhật (điểm phát ở job). Cờ chỉ **giảm phơi nhiễm** R6 (job không tự gửi lại `ClientOrderCode` cũ ở môi trường không bật), **không** giải R6. Kiểm: 3 ca khuôn `LoyaltyWorkersTests.BR023_Workers_*` (`test/eCommerce.Tests/Loyalty/LoyaltyWorkersTests.cs:739`, `:786`, `:794`) cho ShippingHub + sửa ca `ShippingHubLat2hTests.cs:793` đặt cờ `true` tường minh (`qa` `W21-4`, `D-534` ⑥).

### 6.5 Cấu hình bắt buộc khác (đã có / còn nợ — **kiểm bằng `read`**)

| Hạng mục | Nội dung | Nguồn |
|---|---|---|
| Khoá phân tán — tiền tố | `AbpDistributedLockOptions.KeyPrefix = "ecommerce:"` — **đã** cấu hình | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:237` |
| Khoá phân tán — provider | `RedisDistributedSynchronizationProvider` + `AbortOnConnectFail = false` — **đã** cấu hình | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:245`–`254` |
| Unit of Work | `TransactionBehavior.Auto` — **đã** cấu hình (⇒ phải tắt UoW ngầm ở app service tạo/huỷ vận đơn — BR-002) | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:91`–`94` |
| CorrelationId | `app.UseCorrelationId()` — **đã** cấu hình | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:466` |
| Health check | `/health-status` — **đã** cấu hình | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:508` |
| **Outbox/Inbox** | ✅ **Đã** bật: `options.Outboxes`/`Inboxes` cấu hình với `eCommerceDbContext` | `src/eCommerce.EntityFrameworkCore/eCommerceEntityFrameworkCoreModule.cs:86-87` |
| **`Money`/`Currency` (XC-001)** | 🔶 `Money`, `MoneyAllocator` **đã** có (`eCommerce.Kernel`) nhưng không có `ToMinorUnits()`/`Money.Of`, không tự làm tròn (Q17) | `shared/eCommerce.Kernel/Money/Money.cs:23`, `MoneyAllocator.cs:21`; `eCommerce.slnx:87` |
| **`IIdempotencyGuard` (XC-002)** | ✅ **Đã** có (module Messaging) | `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27` |
| **`ICarrierAddressResolver` (`D-89`, đường Guid)** | ✅ **Đã có** — ShippingHub **0** lời gọi (đường theo đơn không cầm Guid — `D-110` (4); S2) | `modules/Address/eCommerce.Address.Application.Contracts/Carrier/CarrierAddressResolverContracts.cs:19` |
| **Cửa mã `ICarrierAddressCodeDirectory.ResolveCarrierAddressCodeByCodeAsync` (`D-110`)** | ⬜ **Chưa có** (grep `interface ICarrierAddressCodeDirectory` trong `modules/` = 0, 13/12/2026) — kế hoạch lát `W20-2a`, namespace `eCommerce.Address.Carrier`, **phải** xong trước khi `SHP-001` gọi (S2, S10) | `SHP-001-arch.md` §3.2; `addr-002` |
| **Hàng `D-108` — hợp đồng đọc đơn `IOrderShippingDirectory`** | ⬜ **Chưa có** (grep `interface IOrderShippingDirectory` trong `modules/` = 0, 13/12/2026) — kế hoạch lát `W20-2b`, namespace `eCommerce.Sales` (`D-514`; S10); hôm nay `Delivery = null` luôn ⇒ mọi đơn NÉM `0107` ở Pha 0 (chặn release, không chặn code) | `SHP-001-arch.md` §3.3; `sal-002` |
| **Module ShippingHub** | ⚠️ **CHƯA** tồn tại (`eCommerce.slnx:2`–`17`) | §15.2 **F1** |

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện phát ra (ETO)

| ETO | Khi nào | Trường dữ liệu | Ai tiêu thụ | Idempotent? |
|---|---|---|---|---|
| `ShipmentCreatedEto` | Pha 3 thành công (`Status = Created`) | `TenantId`, `ShipmentId`, `OrderId`, `OrderNumber`, `ChannelCode`, `ProviderCode`, `ClientOrderCode`, `ProviderTrackingCode`, `ShippingFee`, `ShippingFeeCurrency`, `CodAmount`, `CodCurrency`, `TotalWeightGrams`, `SlaDueAtUtc`, `AggregateVersion`, `CorrelationId` | **Sales** (`SAL-003`: điền mã vận đơn để mở khoá `Packing → AwaitingPickup`) · **Notifications** (`NOT-002`: báo khách mã vận đơn) · **REP-001** (read-model) | ✅ consumer dùng `IIdempotencyGuard` với `Key = Shipment:{shipmentId}:Created` (`XC-002` BR-XC-002-004) |
| `ShipmentCreationFailedEto` | Pha 3 thất bại (E3/E4/E5) | như trên + `FailureCode`, `FailureKind` (lấy từ `ShipmentFailureMapper`: thất bại thường giữ **nguyên văn** kind của adapter, `0103` khi mã rỗng — `D-130`; ca "thành công không mã/thiếu phí" §3.2 #3 và S11, gồm "đã tồn tại" thiếu mã/phí, mang **`Transient`**, **không** `None` của adapter — S1), `AttemptCount`. **Không** thêm `ProviderTrackingCode` (`D-517` (4)) | **CSKH/Notifications** (email kỹ thuật — `XC-005` Q3) · **REP-001** | ✅ `Key = Shipment:{shipmentId}:CreationFailed:{attemptNo}` |
| `ShipmentCancelledEto` | Huỷ từ `Created` **được hãng xác nhận** (A4) — huỷ `Draft` **không** phát (0 ETO, 0 attempt; hãng chưa từng biết — `D-522` (5)) | `TenantId`, `ShipmentId`, `OrderId`, `ProviderCode`, `CancelledAtUtc` (= `ShpShipmentCreateAttempts.OccurredAtUtc` của dòng `Result = Cancelled`), `AggregateVersion`, `CorrelationId`. **Không** có `Reason` (`D-522` (3): chữ tự do có thể chứa PII, không cột nguồn) | **Sales** · **Notifications** | ✅ `Key = Shipment:{shipmentId}:Cancelled` |

> 📌 **`AggregateVersion` (`D-522` (2)):** chuỗi `"{SubmitAttemptCount}:{(int)Status}"` (✅ `ShipmentEtoFactory.cs:13`) = **định danh phiên bản để truy vết**, **không** đơn điệu (`Status` không theo thứ tự tiến độ; `"10:…" < "9:…"`) ⇒ consumer **không** dùng để xếp thứ tự hay bỏ bản cũ (nhóm "thông báo" — `XC-002` BR-XC-002-015); cần trạng thái mới nhất ⇒ đọc lại qua cổng đọc ShippingHub. **Cột nguồn (`D-515` (2)(i)):** mọi thuộc tính 3 ETO có cột ở `ShpShipments`/`ShpShipmentCreateAttempts`, trừ **đúng một** ngoại lệ có tên `ShipmentCreationFailedEto.FailureKind` (suy từ `ShipmentFailureMapper` — `D-130` (3)(4)); thêm ngoại lệ thứ hai ⇒ `D-xx` mới.
>
> 📌 **Cơ chế:** outbox của ABP + relay (`XC-002` §6.3). ✅ Outbox/Inbox **đã bật**
> (`src/eCommerce.EntityFrameworkCore/eCommerceEntityFrameworkCoreModule.cs:86-87`) ⇒ ETO của `SHP-001` **phải** đi qua outbox cùng
> transaction; phát trực tiếp (dual-write) vi phạm `XC-002` BR-XC-002-002.
>
> 🚨 **Payload ETO ≤ 100 KB** (`XC-002` NFR-XC-002-012): ETO **chỉ** mang **tham chiếu + số tiền**, **cấm** nhét
> danh sách dòng hàng đầy đủ hay payload hãng.
>
> ⚠️ **Ghi rõ cho `SAL-002`:** `SHP-001` **KHÔNG** tự ghi `Order.ShippingTotal`
> (`modules/Sales/eCommerce.Sales.Domain/Order.cs:162`, chỉ ghi được qua `SetTotals` — `:252`). Việc đẩy trục thực hiện của đơn
> (`Packing → AwaitingPickup`, 18 giá trị — `D-08`) cũng do `SAL-003` quyết khi tiêu thụ ETO, `SHP-001` không gọi `ChuyenThucHien`. Việc cập nhật phí
> thật trên đơn là quyết định của `SAL-002` khi tiêu thụ `ShipmentCreatedEto` — vì **module sở hữu entity của
> mình** và **module gọi app BỊ CẤM**.
>
> ⚠️ **Một nguồn ghi mã vận đơn/phí thật trên đơn:** `Order` đã có `CarrierCode`, `TrackingNumber`, `ShippingFeeActual` (`Order.cs:110-127`) và chỉ ghi được qua `DatVanChuyen` (`Order.cs:292`, ghi cả sáu trường một lần). Consumer của `ShipmentCreatedEto` ở Sales (⬜ chưa viết, thuộc `SAL-003`/`SAL-002`) là nơi **duy nhất** gọi `DatVanChuyen` từ ETO: `ProviderCode → CarrierCode`, `ProviderTrackingCode → TrackingNumber`, `ShippingFee → ShippingFeeActual`, và truyền lại giá trị hiện có của `CodAmount`/`ShippingFeeCustomer`/`WeightGram`. `SHP-001` không ghi, nên không có hai nguồn mã vận đơn.
>
> ⬜ **Nợ "đường bắt kịp" cho consumer (S15, `D-515` (2)(iii)) — chủ `ba`, ghi chéo ở `SAL-003`:** ba ETO trên là **thông báo** (`INotificationEvent`); consumer tương lai **phải** mở `Begin(requiresNew: true, isTransactional: true)` + `IIdempotencyGuard` theo khoá ở bảng trên, coi ETO là **gợi ý** và có **đường bắt kịp** (đọc lại trạng thái qua cổng đọc ShippingHub dựng ở WP có consumer). Chưa thiết kế ở WP-20 (chưa có consumer).

### 7.2 Sự kiện / webhook **nhận vào**

| Nguồn | Loại | Xác thực | Chống trùng bằng | Nếu xử lý lỗi? | Thứ tự đến |
|---|---|---|---|---|---|
| **Webhook trạng thái hãng** | `webhook` | — | — | — | — |

**Không áp dụng cho `SHP-001` — lý do:** `SHP-001` **chỉ gọi RA**, **không nhận** dữ liệu từ hãng. Webhook trạng
thái vận đơn là **biên vào** của `SHP-002` (`docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` §7.2), nơi đã
định nghĩa 4 lớp xác thực + `UNIQUE (TenantId, ProviderCode, ProviderEventId)` + `IIdempotencyGuard`.
Tài liệu này **không** định nghĩa lại. ✅ **Nhưng** `SHP-001` **phải** tạo ra **`ProviderTrackingCode`** —
khoá đối chiếu mà webhook của `SHP-002` cần để khớp vận đơn (nếu không có nó, `SHP-002` chỉ có thể trả
`eCommerce:Shipping:0004`).

### 7.3 Gọi API **ra ngoài**

| NCC | Endpoint (base URL) | Auth | Timeout | Retry | Nếu thất bại |
|---|---|---|---|---|---|
| **GHN — tính phí** | `ShippingHub:Providers:ghn:BaseUrl` + path **cấu hình** (`ShippingHub:Providers:ghn:FeePath`) | token/key theo tài liệu GHN — 🔴 **chưa kiểm chứng** | **10 s** (cấu hình) | **3** lần + backoff 1s→5s→25s | Adapter **trả** `CarrierFeeResult(Success = false, FailureKind, FailureCode)`, không ném (`D-129`). App **không** ném lỗi cứng cho checkout; trả `ShippingFeeEstimateDto` với `IsEstimate` + `FailureReason` = `FailureCode` (mã của ta, **không** văn bản thô của hãng); **không** ghi cache; log `Warning` + metric `shipping_carrier_call_failed_total` (BR-025) |
| **GHN — tạo vận đơn** | `ShippingHub:Providers:ghn:BaseUrl` + `CreatePath` | token/key — 🔴 **chưa kiểm chứng** | **10 s** | **3** lần + backoff, **chỉ** với `FailureKind = Transient` | `Status = SubmitFailed`; ghi attempt; **KHÔNG** rollback dữ liệu đã ghi; job thử lại nhịp sau; vượt `MaxSubmitAttempts` ⇒ E5 |
| **GHN — huỷ vận đơn** | `ShippingHub:Providers:ghn:BaseUrl` + `CancelPath` | như trên | 10 s | 3 lần | Hãng không xác nhận ⇒ giữ `Created`, **0** ghi (không attempt, không `FailureCode`, không ETO), NÉM mã adapter (ngoài tập hằng ⇒ `0103`) — tiền lệ `D-130` (5), ✅ `ShipmentAppService.cs:452-461`. `reason` gửi **nguyên văn** qua `CarrierCancelRequest` (không lưu cột, không log) — GHN có nhận/hiển thị lý do không: 🔴 chưa xác minh (R3-2, §15.2 F14) |
| **GHN — tra theo `ClientOrderCode`** | chưa có | — | — | — | 🔴 **CHƯA kiểm chứng hãng có API này** (§15.1 Q3; `D-114`: thiết kế theo giả định xấu nhất). Khả năng tra = interface **tuỳ chọn** `IShippingCarrierLookup` (provider cài thêm), lấy qua `IShippingCarrierProviderFactory.TryGetLookup` (§6.1) — **không** đổi `IShippingCarrierProvider` (S6); GHN **chưa** cài ⇒ `TryGetLookup` trả `null` ⇒ nếu **không** có, **A2** làm bằng lệnh xác nhận thủ công (Q19 (b), F12). Khi có adapter cài đầu tiên: kết quả `Found = true` phải qua **một** hàm thuần phân loại khuôn S11/`D-517` (mã rỗng/> 64 ⇒ không mã, cấm cắt; thiếu phí/phí âm/tiền tệ sai ⇒ fail-closed `0103`, không `Created`, không `Generation + 1`) — **không** kiểm ở constructor `CarrierLookupResult` (`D-519` (2), §6.1 S20) |
| Hãng khác (GHTK…) | chưa có | — | — | — | thuộc `SHP-004` |

**Adapter GHN — khung gọi và ánh xạ HTTP → kết quả (✅ as-built `W20-2e`, S19/S21; nguồn `modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs`)**

- **Khung gọi (S19):** typed `HttpClient` tên `ghn` do Host đăng ký (`AddHttpClient<GhnCarrierProvider>("ghn")` — `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:299`); **không** `IHttpClientFactory` (module không có gói `Microsoft.Extensions.Http`, 0 gói mới). Mỗi lời gọi `POST` `BaseUrl` + path cấu hình, header `Token`/`ShopId` (tên header là giả định cần kiểm R3-2 — `GhnPayloadMapper.cs:22`–`23`). Timeout từng lời gọi = Setting `ShippingHub.CallTimeoutSeconds` qua `CancelAfter` (`:197`, `:223`–`224`), Host không đặt `HttpClient.Timeout`. 🔶 Setting `> 100` s vẫn bị chặn ở 100 s mặc định của `HttpClient` (chưa có ca test).
- **Retry (BR-013):** **chỉ** `Transient`; `MaxRetries` (Setting, mặc định `3`, `< 0` ⇒ mặc định) = số lần **thử lại** ⇒ tối đa `MaxRetries + 1` lời gọi, cùng một payload; chờ 1 s → 5 s → 25 s (lần thứ 4 trở đi giữ 25 s) qua `TimeProvider` (`:37`, `:212`–`217`). `Business`/`Configuration` không bao giờ thử lại.
- **Mô phỏng (`EnableLiveCalls = false` + `AllowSimulation = true`, A3 — `D-532` #4):** không kiểm credential/path, 0 lời gọi HTTP; phí `0` VND, tạo trả mã `poc-{ClientOrderCode}`, huỷ thành công (`:73`–`77`, `:114`–`128`, `:169`–`173` — as-built hôm nay chỉ xét `EnableLiveCalls`). `AllowSimulation = false` (mặc định) ⇒ cả 3 nhánh trả `Failure(Configuration, 0101, ConfigMessage("EnableLiveCalls/AllowSimulation"))` + log `Warning`, 0 HTTP, metric `{reason="not_configured"}` (⬜ `be` `W20-4`). `ClientOrderCode` > 50 ký tự ⇒ NÉM **trước** mọi nhánh, kể cả mô phỏng (`D-109` (1), `:104`–`109`). Tầng app **không** nới ở mô phỏng: Pha 0 vẫn đòi `FromAddress` đủ (`Name`, `Phone`, `AddressLine`, `SchemaVersion`, mã tỉnh/xã [+ huyện khi 3 cấp] — `ShipmentRequestBuilder.cs:40-48`) và vẫn đi cửa mã `D-110` — một đường dựng duy nhất (`D-521` (7)); dev/E2E dùng `FromAddress` mẫu **không bí mật** + ánh xạ mã `ghn` cho mã mẫu trong fixture.
- **Cờ `ShippingHubProviderOptions.Enabled`** (`modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubOptions.cs:23`): adapter **không** đọc; tầng app (`W20-2f`, ⬜ kế hoạch) dùng cùng `ShpCarriers.IsEnabled` để chặn hãng tắt.

| Tình huống (đường thật trừ dòng 1) | `FailureKind` | `FailureCode` | Thử lại | `file:dòng` |
|---|---|---|---|---|
| Thiếu khối `Providers:ghn` (mọi chế độ) | `Configuration` | `0101` | không, 0 lời gọi | `:70`–`72`, `:111`–`113`, `:166`–`168` |
| Thiếu cấu hình đường thật (§6.3 dòng `0101`) | `Configuration` | `0101` (thông điệp chỉ nêu tên khoá) | không, 0 lời gọi | `:79`–`81`, `:130`–`135`, `:175`–`180`, `:321`–`342` |
| HTTP 2xx + phong bì JSON đọc được, `code` vắng hoặc `= 200` | `None` | — | — | `:262`–`269` |
| HTTP 2xx + `code` phong bì `≠ 200` | xét như HTTP = `code` (các dòng dưới) | | | `:266`–`267` |
| HTTP `401`/`403` | `Configuration` | `0101` | không | `:275`–`280` |
| HTTP `408`/`429`/`≥ 500`/`< 400` (không phải 2xx thành công) | `Transient` | `0113` | có | `:272`–`273` |
| Quá `CallTimeoutSeconds` · `HttpRequestException` (lỗi mạng) | `Transient` | `0113` | có | `:243`–`250` |
| HTTP 2xx mà thân rỗng/không phải JSON object | `Transient` | `0113` | có | `:264`–`265`; `GhnPayloadMapper.cs:97`–`117` |
| Tính phí: đọc được nhưng `data.total` thiếu/âm (không "phí một nửa", `D-129`) | `Transient` | `0113` | không (đã ra khỏi vòng gọi) | `:87`–`92` |
| HTTP `4xx` còn lại — tính phí, tạo, **huỷ** | `Business` | `0103` ("từ chối yêu cầu" — `D-519`) | không | `:282`–`285` |
| Tạo: `4xx` `Business` + `message` nhắc `client_order_code` **và** `exist`/`duplicate`/`tồn tại` | `Business`, `AlreadyExisted = true`, không mã vận đơn | `0103` | không | `:141`; `GhnPayloadMapper.cs:137`–`145` — 🔴 **giả định cần kiểm R3-2** (Q3) |
| Người gọi huỷ `CancellationToken` | — NÉM `OperationCanceledException` (không phải lỗi hãng) | — | — | `:239`–`242` |

Mọi `FailureMessage` đã che token (`CarrierFailureMessageMasker`, `:293`–`294`, BR-012). Tạo vận đơn thất bại **không** kèm mã vận đơn (`D-518`, `:138`–`143`); "thành công" thiếu mã/phí để `ShipmentFailureMapper` phân loại (S11), adapter không bịa giá trị (`:145`–`157`).

> 🚨 **BR-011 / `docs/design-doc-guidelines.md:154` (quy tắc 8):** mọi path/base URL **phải** nằm trong cấu hình.
> 🔴 **Hiện chưa có nguồn nào để xác minh** base URL và cấu trúc payload của GHN: `docs/implementation-plan.md:321`
> còn treo việc *"Gửi email **MISA / GHTK / FPT IS / M-Invoice / VNPost / J&T / Best / Ninja Van** hỏi API"*, và
> `docs/implementation-plan.md:322` còn treo *"Đăng ký tài khoản **sandbox**: … + **GHN** + **GHTK**"*.
> 💡 **Gợi ý có bằng chứng:** `docs/business-modules-proposal.md:559` ghi GHN **publish `llms.txt` + `llms-full.txt`**
> và `docs/implementation-plan.md:338` chốt *"hãng vận chuyển nào làm trước? **GHN** — REST, có sandbox, có
> `llms.txt` cho coding agent"* ⇒ **nguồn để xác minh là tài liệu GHN công bố cho coding agent**, **không** phải
> tài liệu này.

**Idempotency key** *(khoá phải ỔN ĐỊNH qua các lần retry — `XC-002` BR-XC-002-007)*

| Đối tượng | Cách sinh khoá | ⚠️ Lưu ý |
|---|---|---|
| **Mã đơn gửi hãng** (`ClientOrderCode`) | Hàm thuần `TaoClientOrderCode(orderId, generation)` = `"{orderId:N}-{generation}"` (`D-109`, BR-022); sinh **một lần** ở Pha 1, lưu `ShpShipments.ClientOrderCode`; **không** chứa `tenantId`/`attemptNo` | 🚨 **CẤM** `Guid.NewGuid()` mỗi lần gọi và **cấm** ghép `attemptNo`/`SubmitAttemptCount` vào mã. ASCII, ≤ 43 ký tự; GHN tối đa 50 ⇒ adapter vượt giới hạn hãng thì **NÉM**, **cấm** cắt/băm. Retry cùng `Shipment` (job §3.2 #5, A2, E4) **không** đổi mã |
| **Khoá `IIdempotencyGuard` cho một lần gửi hãng** | `Create:{tenantId}:{orderId}:{generation}:{attemptNo}` (`D-109`) — thay `Create:{tenantId}:{orderId}:{attemptNo}` của `SHP-002` §7.3 (việc sửa `SHP-002`: §15.2 **F8** ở đây); `attemptNo` đọc từ `Shipment.SubmitAttemptCount` **đã** commit ở Pha 2 — **không** sinh mới trong bộ nhớ | Thiếu `generation` thì attempt 1 của generation 2 trùng khoá attempt 1 của generation 1 ⇒ guard trả kết quả cũ **im lặng** — `TC-44` đỏ. Khoá này **không** phải giá trị gửi hãng (khác phiên bản trước của tài liệu) |
| **Chống tạo 2 vận đơn cho 1 đơn** | `(TenantId, ProviderCode, ClientOrderCode)` — **unique index DB**, `NULLS NOT DISTINCT` | Có hiệu lực cả khi `TenantId = NULL` (§5.2 ghi chú); chứng minh bằng `TC-32` với `TenantId = NULL` |
| **Job thử lại** | `RetrySubmit:{tenantId}:{kỳ}` với `kỳ = yyyyMMddHHmm` cắt theo `SubmitRetryPeriodSeconds` | cùng kỳ chạy lại ⇒ **không** nhân đôi attempt (kế thừa `XC-002` §7.3) |
| **Đồng bộ bảng giá** | `RateSync:{providerCode}:{tenantId}:{kỳ}` | cùng kỳ ⇒ **không** tạo bản ghi giá trùng |
| **Import bảng giá từ file** | `Import:{tenantId}:{sha256(fileContent)}` | import lại **cùng file** ⇒ trả kết quả cũ + cờ `AlreadyImported` (kế thừa `XC-002` §7.3) |

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến

| # | Bất biến | Cơ chế bảo vệ |
|---|---|---|
| 1 | **Không** có 2 vận đơn cho 1 `(tenant, provider, ClientOrderCode)` | **UNIQUE** `(TenantId, ProviderCode, ClientOrderCode)` (DB, `NULLS NOT DISTINCT`) — **câu trả lời cho "bỏ lock đi, DB có chặn không?"**, kể cả khi `TenantId = NULL` (`TC-32`) |
| 2 | **Đúng một** lần gọi hãng "thành công" cho mỗi vận đơn | **UNIQUE có filter** `(TenantId, ShipmentId, Result) WHERE Result = 0` trên `ShpShipmentCreateAttempts` |
| 3 | `ClientOrderCode` và `Generation` là **bất biến** sau khi đã lưu | Setter private + **cấm** `UPDATE` (BR-SHP-001-003, BR-022); DB CHECK khác rỗng / `Generation >= 1` |
| 3b | Mỗi `(tenant, đơn, generation)` có **đúng một** `Shipment` | **UNIQUE** `(TenantId, OrderId, Generation)` `NULLS NOT DISTINCT` (`D-109`) — hai Pha 1 đồng thời ⇒ `23505` ⇒ A5 |
| 4 | **Không** có **transaction** DB mở trong lúc chờ HTTP tới hãng | Ba pha rời (ADR-02) + `[UnitOfWork(isTransactional: false)]` + `Begin(requiresNew: true, …)` (BR-002) + test `TC-08` (quét attribute) và `TC-09` (HTTP thật) |
| 5 | `Status = Created` ⇒ `ProviderTrackingCode` **khác rỗng** | Guard §3.2 #3 + CHECK `(Status <> «Created») OR ProviderTrackingCode IS NOT NULL` (`«Created»` = số thật của enum — gán khi code, Q16 `D-114`) |
| 6 | `CodAmount` **bất biến** sau khi tạo vận đơn | **Cấm** method/endpoint đổi COD (BR-SHP-001-014, ADR-07) + review + test `TC-19` |
| 7 | Trạng thái **hấp thụ** (`Cancelled`) **không** đổi được | Guard §3.2 #7 ⇒ ném `0105` |
| 8 | **Không** có chuyển trạng thái ngầm | `Shipment.Status` setter **private**; mọi đổi **chỉ** qua `ApplyCreate*` có guard |
| 9 | Chuyển trạng thái đồng thời: **đúng 1** thắng | `UPDATE … WHERE Status = @expected` + `RowVersion`; **0 dòng** ⇒ **NÉM LỖI** (E7, `XC-002` BR-XC-002-008) |
| 10 | **Zero** secret của hãng trong repo | Cấu hình/secret ngoài (BR-015) + quét mã nguồn `TC-22` |
| 11 | Cách ly tenant | `IMultiTenant` + query filter + `ICurrentTenant` + mọi unique index **có** `TenantId` |
| 12 | Hãng **chưa** cấu hình ⇒ **fail-closed** | `eCommerce:Shipping:0101` — **cấm** mặc định chấp nhận (E1) |
| 13 | Metric **không** dùng để ra quyết định nghiệp vụ | Review + BR-018 |

### 8.2 Xử lý đồng thời

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | **2 nhân viên cùng bấm "Tạo vận đơn"** cho cùng đơn | Pha 1 chạy **trước** khoá (§4.1): luồng thứ hai gặp `Shipment` hiệu lực hoặc `23505` ở Pha 1 ⇒ trả vận đơn hiện có (**A5**, không vào khoá). Khoá `shipping:shipment-create:{tenantId}:{orderId}` chỉ tuần tự hoá Pha 2 → Pha 3 của luồng đã tạo `Shipment`; luồng chờ khoá sau khi giành được **double-check** `Status` (đã `Created` ⇒ trả hiện có). Chốt cuối: **UNIQUE** ở DB |
| 2 | **2 luồng cùng chuyển `Draft → Submitting`** | `UPDATE … WHERE Status = Draft` ⇒ 1 thắng; luồng kia **0 dòng** ⇒ **NÉM** `0105` (E7) |
| 3 | **Job thử lại chạy trên nhiều instance** | `IAbpDistributedLock` khoá `shipping:submit-retry:{tenantId}` + **`SkipIfBusy`** + log + metric `lock_skipped_total{module="shipping"}` (`XC-003` A1, D10) |
| 4 | **Job đồng bộ bảng giá chạy chồng** | Khoá `shipping:rate-sync:{providerCode}:{tenantId}` + `SkipIfBusy` |
| 5 | **Nhân viên huỷ trong khi Pha 3 đang ghi `Created`** | Huỷ lấy **cùng** khoá `shipment-create` với Pha 2 → Pha 3 (`D-532` #3) ⇒ chờ tới khi Pha 3 xong (hết hạn chờ ⇒ `Lock:0001`); hàng rào sau cùng vẫn là `UPDATE … WHERE Status = @expected`: kẻ thua **0 dòng** ⇒ **NÉM** `0105` — **cấm** coi là thành công |
| 6 | **CSKH huỷ vận đơn trong khi webhook `PickedUp` của `SHP-002` đến** | Guard #6/#8 §3.2 (`Shipment.CoTheHuy()`) dùng `LastProviderEventAtUtc` + `PendingConfirmStatus` (do `SHP-002` ghi) ⇒ hãng **đã** có sự kiện bất kỳ hoặc đang chờ đối soát thì huỷ bị **NÉM** `0105` trước lời gọi hãng. Webhook đến **sau** lời gọi huỷ ⇒ `CommitCancelAsync` NÉM `0105` sau khi hãng đã huỷ ⇒ nhánh lệch §12 "hãng ĐÃ huỷ, ghi DB thất bại". **Ràng buộc WP-21 (`D-532` #3) — đã chốt `D-536` AQ1:** B2/B3/sửa tay của `SHP-002` lấy `shipment-create` khi vận đơn `Created` (`shp-002` §8.2 #9) |
| 7 | **Redis chết** | `AbortOnConnectFail = false` (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:251`) ⇒ app **vẫn chạy**, mất tính tuần tự. Hàng rào còn lại là **UNIQUE index ở DB** (`NULLS NOT DISTINCT`, có hiệu lực cả khi `TenantId = NULL` — §5.2; `TC-32`) |
| 8 | **2 vận đơn cùng `ClientOrderCode` ở 2 tenant** | UNIQUE **có** `TenantId` ⇒ hợp lệ; `TenantId` từ `ICurrentTenant` quyết định ghi vào tenant nào |
| 9 | **Provider `GetFeeAsync` bị gọi đồng thời rất nhiều từ checkout** | **Không** khoá (đọc thuần, không side effect — `XC-003` D9: *"không dùng distributed lock cho việc thuần trong 1 tiến trình"*). Giảm tải bằng **cache ngắn** — TTL là ABP Setting `ShippingHub.FeeEstimateCacheTtlSeconds` (mặc định `300`, chưa đo; Q9 `D-114`/`D-116`). Khoá cache = `TenantId` + `ProviderCode` + `CarrierFeeRequest` đã chuẩn hoá (gồm `TotalWeightGrams`), mã hoá tiền tố độ dài rồi SHA-256 (§6.1 — ghép trần cho hai đơn khác cân cùng khoá); thiếu `TenantId` ⇒ tenant này nhận phí theo hợp đồng/shop GHN của tenant khác **im lặng**. Chỉ cache kết quả thành công; `CreateShipmentAsync` **không** đọc cache (BR-024; `TC-55`…`TC-58`) |
| 10 | **2 người cùng huỷ một vận đơn `Created`** (`D-532` #3) | `CancelShipmentAsync`: đọc lần đầu (lấy `TenantId`/`OrderId`) ⇒ `await using` khoá `ShippingHubLockKeys.ShipmentCreate(s.TenantId, s.OrderId)` (cùng `LockWaitSeconds`, `null` ⇒ `Lock:0001` như đường tạo) ⇒ **đọc lại** `Shipment` trong khoá (UoW mới, không transaction) ⇒ mới `switch` trạng thái + `CoTheHuy()` + gọi hãng + `CommitCancelAsync` (cả nhánh `Draft`). Người thứ hai thấy `Cancelled` ⇒ `0105`, **0** lời gọi huỷ thứ hai sang hãng. ✅ as-built: khoá ở `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:329-333`, đọc lại `:337-341`; kiểm: TC-88…TC-91 (`test/eCommerce.IntegrationTests/ShippingHubD532HostTests.cs:316`, `:338`, `:357`, `:385` — `TC88_…Huy_khoa_ShipmentCreate_dang_bi_giu…`, `TC91_…Ten_khoa_huy_bang_ten_khoa_tao…`) |

**Khoá phân tán dùng trong feature** *(liệt kê chính xác tên khoá — quy tắc 6 của `docs/design-doc-guidelines.md:116`)*

| Tên khoá | Hàm sinh khoá | Phạm vi | Vì sao cần | Thời hạn giữ khoá (`D-523` (10)) |
|---|---|---|---|---|
| `shipping:shipment-create:{tenantId}:{orderId}` | `ShippingHubLockKeys.ShipmentCreate(tenantId, orderId)` | theo đơn hàng | chống 2 nhân viên/2 instance cùng tạo vận đơn cho 1 đơn; **cũng** bọc huỷ vận đơn (đọc lại trong khoá — `D-532` #3, #10); WP-21: webhook ghi `Shipment` `Created` lấy cùng khoá (#6) | lease Medallion tự gia hạn, nhả khi dispose |
| `shipping:submit-retry:{tenantId}` | `ShippingHubLockKeys.SubmitRetry(tenantId)` | theo tenant | chống job thử lại chạy chồng trên nhiều instance | như trên |
| `shipping:rate-sync:{providerCode}:{tenantId}` | `ShippingHubLockKeys.RateSync(providerCode, tenantId)` | theo hãng + tenant | chống 2 instance cùng ghi bảng giá | như trên |
| `shipping:provider-config:{providerCode}` | `ShippingHubLockKeys.ProviderConfig(providerCode)` | theo hãng (hạ tầng) | chống 2 admin sửa cấu hình hãng cùng lúc | như trên |

> 📌 **Không có TTL cấu hình (`D-523` (10)):** cả 4 khoá là lease của `RedisDistributedSynchronizationProvider` (`eCommerceHttpApiHostModule.cs:274-281`, không đặt `Expiry` ⇒ mặc định thư viện 30 s, 🔶 chưa đo bằng `redis-cli`): tự gia hạn khi còn giữ, nhả khi `await using` dispose, tiến trình chết ⇒ tự hết sau ≤ ~30 s; mất lease ⇒ `lock_ttl_exceeded_total`. Hàng rào cuối giữ nguyên (UNIQUE + `WHERE Status = @expected`, #7). Ca kiến trúc hiện có giữ "0 `ShipmentCreateLockTtlSeconds`" (`ShippingHubSettingNames.cs`).

> 📌 **Tiền tố khoá — code đã thống nhất "không tiền tố" (đối chiếu 19/11/2026; ghi ở §15.2 F3):** host đặt
> `AbpDistributedLockOptions.KeyPrefix = "ecommerce:"` (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:237`) và ABP ghép
> **`KeyPrefix + name` KHÔNG có dấu phân cách** (`:229`), nên **module không được tự thêm `ecommerce:`**. Các module đang đúng quy ước đó:
> `ChannelHubConsts.LockKeys` (`modules/ChannelHub/eCommerce.ChannelHub.Domain/ChannelHubConsts.cs:19`), `TaxLockKeys.Classification` →
> `tax:classification:{…}` (`modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs:46`), `eCommerceConsts.LockKeys.InventorySku` →
> `inventory:{…}:{sku}` (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:817`). Chưa chạy `redis-cli MONITOR` để xem khoá thật trong Redis (🔶).
>
> **Quyết định cho `SHP-001`:** `ShippingHubLockKeys` sinh khoá `shipping:…` (không `ecommerce:`), theo `XC-003` §5.4 — khớp code.
> Việc còn lại **không** thuộc tài liệu này: `SHP-002` §8.2 (`shp-002-webhook-trang-thai-van-don.md:712-724`) vẫn dùng `ecommerce:shipping:…`
> ⇒ sẽ ra tiền tố đôi; sửa ở `SHP-002` (F3, Q4).

**Idempotency key:** xem §7.3.

---

## 9. Phân quyền

| Permission | Nhóm | Method được gán | Vai trò mặc định | Ghi chú |
|---|---|---|---|---|
| `eCommerce.Shipping.Shipments.View` | Shipping | `GetAsync`, `GetListAsync`, `GetCreateAttemptsAsync` | CSKH, kế toán, quản trị | **chỉ đọc** (dùng chung với `SHP-002`) |
| `eCommerce.Shipping.Shipments.Estimate` | Shipping | `EstimateOrderFeeAsync`, `EstimateCartFeeAsync` | mọi vai trò bán hàng, **và** khách ở checkout | không side effect; ⚠️ **có** quota của hãng ⇒ cần rate limit |
| `eCommerce.Shipping.Shipments.Create` | Shipping | `CreateShipmentAsync` | nhân viên kho, CSKH trưởng | ⭐ **có** hệ quả tài chính (phí thật) + gọi hãng ⇒ **audit** |
| `eCommerce.Shipping.Shipments.Cancel` | Shipping | `CancelShipmentAsync` | CSKH trưởng | **bắt buộc** `reason` + audit |
| `eCommerce.Shipping.Carriers.View` | Shipping | `GetCarriersAsync` | quản trị, vận hành | |
| `eCommerce.Shipping.Carriers.Manage` | Shipping | `UpsertCarrierAsync` | quản trị | đổi `IsEnabled`/`AddressModel` ⇒ **audit** |
| `eCommerce.Shipping.Rates.View` | Shipping | `GetRatesAsync` | kế toán, quản trị | |
| `eCommerce.Shipping.Rates.Manage` | Shipping | `ImportRatesAsync` | **kế toán trưởng** | ảnh hưởng phí hiển thị cho khách |

**🚨 BẮT BUỘC làm — nếu không ⇒ `403` cho MỌI người, kể cả admin:**
`src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:23`–`59` hiện **chỉ**
khai permission của Products/Inventory/Channels/Orders/Payments/Tax — **KHÔNG** có `eCommerce.Shipping.*`.
Phải `AddPermission` + `AddChild` cho **toàn bộ** permission ở bảng trên trong file đó (bài học đã ghi trong
chính comment của file: *"permission KHÔNG được định nghĩa thì ABP luôn coi là bị từ chối ⇒ API trả 403 dù user
có role admin"* — `eCommercePermissionDefinitionProvider.cs:8`–`11`).

📌 **Nguyên tắc ABP (đã kiểm chứng ở Phase 0):** app service **không tự được bảo vệ** ⇒ **bắt buộc `[Authorize]`
ở cấp class** (`XC-004` BR-XC-004-001/002). Tiền lệ **thật** trong repo:
`src/eCommerce.Application/Channels/ChannelAppService.cs:21`–`27`.

> 📌 **Ngoại lệ `[AllowAnonymous]`:** `SHP-001` **không có**. Ngoại lệ duy nhất của module là **webhook** của
> `SHP-002`. ⚠️ `XC-004` Q1 đã **đóng** allowlist chỉ gồm `/connect/*`, `/api/abp/application-configuration`,
> `/health-status`, Swagger dev (`docs/features/cross-cutting/XC-004-xac-thuc-phan-quyen-tenant.md:505`) — **KHÔNG** có webhook
> hãng vận chuyển ⇒ **xung đột** phải xử lý (xem §15.2 **F4**).

---

## 10. UI Mockup & mapping dữ liệu

Khung, menu, phân quyền theo `WEB-001`; tài liệu này **chốt dữ liệu** mà UI **phải** hiển thị. ✅ **As-built FE `W20-3`**
(`apps/admin-web`): tab **"Vận đơn"** ở chi tiết đơn (`app/[business]/order/manage/[id]/page.tsx:114-120`, `:249-253` →
`components/shipping/OrderShipmentPanel.tsx`), màn `/{business}/shipping/carriers` và `/{business}/shipping/rates`, nhóm menu
**"Vận chuyển"** (`lib/menu.ts:146-164`, mở theo quyền **đọc** `Carriers.View` / `Rates.View`). Mọi lời gọi ghi qua BFF
`/api/proxy/v1/shipping/*` (`lib/shipping.ts:28-30`).

| Vùng UI | Thành phần | Dữ liệu | Nguồn | Quy tắc |
|---|---|---|---|---|
| **Checkout — bước vận chuyển** | dòng phí + nhãn | phí, tiền tệ, `IsEstimate` | `ShippingFeeEstimateDto` | ⭐ **BẮT BUỘC** hiện nhãn **"phí tạm tính"** khi `IsEstimate = true` và **"có thể thay đổi theo hãng"** — vì phí **chốt** là phí hãng báo lúc tạo vận đơn (ADR-04). 🚨 **Cấm** hiển thị phí ước tính như số cuối cùng. ⬜ **Ngoài `W20-3`** — thuộc storefront `WEB-003`; Web Admin chưa có màn này |
| **Đơn hàng → tab "Vận đơn"** | tab | — | — | ✅ **luôn hiện**, kể cả đơn chưa có vận đơn (để có chỗ bấm "Tạo vận đơn") — `page.tsx:118-119`. **Vận đơn hiện hành** = `Generation` lớn nhất trong `GET /api/v1/shipping/shipments?OrderId=«id»&MaxResultCount=50` (không có route GET theo `orderId`; danh sách không hứa thứ tự) — `lib/shipping.ts:39-45`, `OrderShipmentPanel.tsx:91-109`. Vận đơn cũ (generation thấp hơn) **chỉ hiện tổng số** ("lần n / tổng") — `OrderShipmentPanel.tsx:158` |
| **Đơn hàng → nút "Tạo vận đơn"** | nút | — | `CreateShipmentAsync` | vô hiệu khi đơn **đã có** `Shipment` hiệu lực (A5); hiện spinner vì có thể chờ tới **p99 12 s** (NFR-002). ✅ "Hiệu lực" (FE) = vận đơn hiện hành có `status ≠ Cancelled (9)` — `lib/shipping.ts:47-50`; server vẫn là hàng rào (A5, UNIQUE). Bấm là gửi ngay (body `{note: null}`), **không** hộp thoại xác nhận, **không** gọi `estimate-order-fee` trước — `ShipmentActions.tsx:68-95` (🔶 hoãn — "Trạng thái triển khai") |
| **Đơn hàng → khối vận đơn** | bảng nhỏ | mã vận đơn, hãng, trạng thái, **phí thật**, COD, cân nặng | `ShipmentDto` | ⭐ nếu `ShippingFee` **khác** `EstimatedShippingFee` ⇒ hiện **cả hai cạnh nhau** + badge vàng *"phí hãng cao/thấp hơn tạm tính n đồng"* (**E8**). 🚨 **Không** tự sửa số của hãng. ✅ Số tạm tính là `estimatedShippingFee` server lưu lúc tạo (FE không tự ước tính); chỉ so khi **cả hai** có — `lib/shipping.ts:58-63`, `OrderShipmentPanel.tsx:142-195`. ⬜ WP-20 chưa có nguồn ước tính ⇒ vận đơn tạo mới có `estimatedShippingFee = null`, badge **không** hiện (nợ có chủ `D-532`, §15.1 Q29) |
| **Khối vận đơn → "Lịch sử gọi hãng"** | timeline **chỉ đọc** | mọi `ShipmentCreateAttempt` | `ShipmentCreateAttemptDto` | **không** có nút Sửa/Xóa (append-only). Hiện rõ `Result = DuplicateIgnored` khác màu để người dùng hiểu **không** phải lỗi. ✅ Chỉ của **vận đơn hiện hành** (`GET …/shipments/{id}/create-attempts`), mới nhất trước, mỗi attempt hiện `correlationId` của nó; lỗi tải riêng phần này không làm sập khối vận đơn — `OrderShipmentPanel.tsx:131-140`, `ShipmentAttempts.tsx:23-91` |
| **Khối vận đơn → nút "Huỷ vận đơn"** | hộp thoại | — | `CancelShipmentAsync` (điều kiện: `ShipmentDto.canCancel`) | 🚨 **ẩn/vô hiệu** khi `ShipmentDto.canCancel = false` (`D-520` — cờ server = `Shipment.CoTheHuy()`, đã gồm `Status = Submitting` và vận đơn đã có sự kiện hãng/chờ đối soát — §3.2 #6) — nếu không, người dùng sẽ gặp `0105` khó hiểu. FE **không** tự suy từ `status` hay cột nội bộ; quyền `…Shipments.Cancel` kiểm riêng. Cờ là gợi ý lúc đọc — server vẫn NÉM `0105` nếu sự kiện hãng đến sau. **Bắt buộc** nhập `reason` |
| **Khối vận đơn → giá trị COD** | nhãn **chỉ đọc** | `CodAmount` + `CodCurrency` | `ShipmentDto` | 🚨 **KHÔNG** có ô nhập/không có nút sửa. Hiện chú thích *"Đổi tiền thu hộ cần xác thực OTP với hãng — liên hệ vận hành"* (**ADR-07**, **BR-SHP-001-014**) |
| **Màn hình cấu hình hãng** | bảng + form sửa | `ProviderCode`, `DisplayName`, `IsEnabled`, `AddressModel` + cột **"Khối cấu hình"** | `CarrierDto` (`ShippingCatalogDtos.cs:8-14`) — cột "Khối cấu hình" **suy từ quy ước**, không từ DTO | 🚨 **KHÔNG** hiển thị/không nhập token ở đây — token ở cấu hình/secret ngoài (BR-015). Cột "Khối cấu hình" để người vận hành biết **tra ở đâu**: ✅ `CarrierDto` **không** có `ConfigKey` (cột `ShpCarriers.ConfigKey` có ở entity — `ShpCarrier.cs:18` — nhưng không map ra DTO), nên FE hiện `ShippingHub:Providers:«providerCode viết thường»` theo quy ước khối options §6.4 (`Providers:{code}:…`) — `lib/shipping-catalog.ts:37-40`, `CarrierManager.tsx:101-106`; khớp cách server tra options khi sửa hãng (theo `providerCode`, `ShippingCatalogService.cs:89`). **Đã chốt Q27 (a) — `D-531`:** giữ cột suy từ quy ước §6.4, `CarrierDto` **không** thêm `ConfigKey`, `schema.d.ts` không đổi. Giả định khoá kèm: `ShpCarrier.ConfigKey == ProviderCode` cho mọi hãng seed (`ShippingCarrierDataSeedContributor.cs:53`; `ConfigKey` bất biến) — ⬜ test xUnit khoá giả định này do `qa` `W20-4` viết (kèm negative control). ✅ Form sửa (`PUT carriers`, `Carriers.Manage`) chỉ đổi `DisplayName`/`IsEnabled`/`AddressModel` của hãng **đã có**; **không** có nút "Thêm hãng" (§6.2) — `CarrierManager.tsx:31-121` |
| **Màn hình bảng giá ước tính** | bảng + import | khung giá, hiệu lực, `Source` | `ShippingRateDto` | hiện **cảnh báo vàng**: *"bảng giá này chỉ để TẠM TÍNH; phí chốt là phí hãng báo"* (ADR-04) — ✅ luôn hiện, kể cả bảng rỗng/lỗi/thiếu quyền (`rates/page.tsx:53-60`). ✅ **Nhập (hành vi FE, hợp đồng chỉ có JSON — §6.2):** người dùng chọn tệp **CSV** + mã hãng; FE đọc tệp thành `rows` rồi gửi `{providerCode, rows}`. Định dạng: dấu phẩy, UTF-8 (bỏ BOM), dòng 1 là tiêu đề = **tên trường `ImportShippingRateRowDto`** (không phân biệt hoa/thường; bắt buộc có `providerServiceId`, `fromProvinceCode`, `baseFee`, `baseFeeCurrency`, `effectiveFrom`); số **không** dấu nghìn (`66000` hoặc `66000.5`), cân là số nguyên; ngày `yyyy-MM-dd`; ô rỗng ⇒ `toProvinceCode`/`weightToGrams`/`extraFeePerKg`/`effectiveTo` = `null`, `weightFromGrams` = `0`; tiền tệ 3 chữ cái (FE đổi in hoa); > 5000 dòng ⇒ chặn trước khi gửi; dòng sai ⇒ báo theo dòng + trường, **không** gửi gì; không hỗ trợ ô có dấu phẩy trong ngoặc kép — `lib/shipping-catalog.ts:69-167`, `RatesImportForm.tsx:46-74`. Server kiểm lại (dịch vụ có thật, bất biến khung) và all-or-nothing |
| **Mọi màn hình lỗi** | `CorrelationId` | response header | `XC-005` | hiển thị mã cho người dùng để tra log. **Đã chốt Q28 (a) — `D-531`**, ⬜ **đang làm ở `W20-3` lượt 3 (`fe`), CHƯA as-built** tới khi `fe` xong: **(1)** BFF proxy — ngoài `Content-Type`, chuyển tiếp **đúng một** header phản hồi `X-Correlation-Id` (allowlist 1 tên, không chép cả bộ header — không lọt `Set-Cookie`); giá trị không khớp `^[A-Za-z0-9-]{1,64}$` ⇒ bỏ; tách hàm thuần để Vitest phủ (hiện tại proxy chỉ chuyển `Content-Type` — `app/api/proxy/[...path]/route.ts:34-37`). **(2)** `ApiError` thêm tham số cuối `correlationId: string \| null = null` (additive; hiện `lib/api.ts:5-17`), `taoApiError` đọc `X-Correlation-Id` (hiện `lib/api.ts:20-29`); đường client của màn vận chuyển mang `correlationId` từ header phản hồi proxy. **(3)** Khối lỗi tab "Vận đơn", `/shipping/carriers`, `/shipping/rates` hiện "Mã tra cứu: {id}" **chỉ khi có giá trị** (không dòng rỗng), khoá i18n mới `messages/{vi,en}.json` (`D-327` ⑤); không sửa `packages/ui`, không đổi thân lỗi ABP (`D-524`). Host đã `app.UseCorrelationId()` (`eCommerceHttpApiHostModule.cs:649`) nhưng phản hồi có header hay không **chưa đo**: nếu Host không trả ⇒ dòng không hiện, 🔶 + nợ có chủ `be` "`XC-005` BR-001 trả header" ở WP kế tiếp. Truy vết bổ sung: `correlationId` từng attempt ở "Lịch sử gọi hãng" |

> 📌 **Ghi rõ chênh lệch (kế thừa thói quen tốt của tài liệu gốc — `docs/design-doc-guidelines.md:119`):**
> **tổng phí vận chuyển trên báo cáo** (`REP-*`) **khác** `Order.ShippingTotal`
> khi phí thật của hãng khác phí đã thu khách. UI **phải** ghi rõ **đang đếm số nào** (phí **đã thu khách** hay
> phí **hãng đã báo**). Đây là loại lệch rất dễ bị coi là bug — và liên quan trực tiếp `REC-003` (đối soát COD
> bằng **file Excel thủ công** theo phiên — `docs/implementation-plan.md:200`).

**Trạng thái rỗng:** khi chưa từng tạo vận đơn ⇒ hiện **hướng dẫn kiểm tra cấu hình hãng**
(`IsEnabled`, khối cấu hình `ShippingHub:Providers:«mã hãng»`, `EnableLiveCalls`), **không** hiện bảng trống — vì "không có dữ liệu" ở đây thường là
**lỗi cấu hình**, không phải chưa có đơn. ✅ Tab "Vận đơn" khi chưa có vận đơn: `EmptyState` + danh sách 3 mục kiểm + nút "Tạo vận đơn"
(nếu có quyền `Shipments.Create`) — `OrderShipmentPanel.tsx:112-128`.

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| Migration | **Có** — `Added_ShippingHub_CarriersAndShipments` (kế hoạch GĐ2; **chưa có trong code**). Khuôn tham chiếu: `modules/Tax/eCommerce.Tax.EntityFrameworkCore/TaxDbContextModelCreatingExtensions.cs` + migration `20261013012648_Add_Tax_Module` (`src/eCommerce.EntityFrameworkCore/Migrations/`) |
| Bảng tạo mới | `ShpCarriers`, `ShpShippingServices`, `ShpShippingRates`, `ShpShipments`, `ShpShipmentCreateAttempts` |
| **Bắt buộc sửa app** | 1. Khai **`DbSet`** cho 5 entity trong `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` — ⚠️ **thiếu `DbSet` ⇒ `IRepository<T,Guid>` KHÔNG được đăng ký**; lỗi này **đã gặp thật** và **đã ghi trong chính file**: `eCommerceDbContext.cs:281` (*"The requested service `IRepository<ChannelShop, Guid>` has not been registered"*), lưới an toàn CI `DbSetRegistrationTests` (`:310`).<br/>2. Gọi `builder.ConfigureShippingHub()` trong `OnModelCreating` — theo khuôn `builder.ConfigureTax()` (`eCommerceDbContext.cs:349`).<br/>3. Tạo **5 project** ShippingHub (`D-515` (3), S5): `eCommerce.ShippingHub.{Domain.Shared, Domain, EntityFrameworkCore, Application.Contracts, Application}`; `eCommerce.ShippingHub.EntityFrameworkCore` có `ShippingHubEntityFrameworkCoreModule` **rỗng** (chỉ `[DependsOn]`), đúng khuôn `modules/Tax/eCommerce.Tax.EntityFrameworkCore/TaxEntityFrameworkCoreModule.cs:19`–`25` — **KHÔNG** DbContext riêng.<br/>4. Thêm 5 project ShippingHub vào `eCommerce.slnx` (khuôn khối `Address`, `eCommerce.slnx:3`–`8`); controller **tường minh** đặt ở `src/eCommerce.HttpApi`, `[UnitOfWork(isTransactional: false)]` ở **cả** action controller và app service (`CreateShipmentAsync`, `CancelShipmentAsync` — BR-002, S5).<br/>5. Thêm `typeof(ShippingHub...Module)` vào `[DependsOn]` của host — `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:36`–`53`.<br/>6. `Configure<ShippingHubOptions>(configuration.GetSection("ShippingHub"))` — khuôn `eCommerceHttpApiHostModule.cs:263`–`264`.<br/>7. Thêm **8 permission** `eCommerce.Shipping.*` vào `eCommercePermissionDefinitionProvider` (`src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:23`) — xem §9.<br/>8. Thêm mã lỗi **`0101`–`0113`** (S5; `HangKhongPhanHoi` = `0113` — `D-512`; gồm `DonChuaCoDiaChiGiao` = `0107`, `VanDonCuChuaRoKetQua` = `0108`, `DonChuaChotCod` = `0109`, `DonThieuCanNang` = `0110`, `CodKhongLaSoNguyenVnd` = `0111` — Q7/Q5/Q17/Q18, `D-114`; `CanNangVuotGioiHan` = `0112` — Q5b, `D-116`) vào `ShippingHubErrorCodes` (**module sở hữu** — ADR-10).<br/>9. ⭐ Thêm metric mới vào `eCommerceMetricNames.All` (`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:81`) + instrument (`:237`) + **`XC-005` §5.1** — ⚠️ **cùng lúc**, nếu không **CI đỏ** (`MetricsTests.TC06_phat_ra_DUNG_bang_metric_da_dang_ky` — `MetricsTests.cs:39`; test không còn đếm cứng).<br/>10. Outbox/Inbox **đã bật** (`eCommerceEntityFrameworkCoreModule.cs:86-87`) — không cần làm; chỉ phải ghi ETO qua outbox. |
| Seed | `ShpCarriers` cho `ghn`: `IsEnabled = false` mặc định ⚠️ (**fail-closed**, tránh gọi hãng ngoài ý muốn ở môi trường dev) + `AddressModel = TwoLevel` + `ConfigKey = "ghn"`. `ShpShippingServices`/`ShpShippingRates`: **KHÔNG seed** — vì mã dịch vụ và biểu phí **chưa kiểm chứng** (§15.1 Q2). Seed **idempotent** (khuôn `src/eCommerce.DbMigrator/TaxRateScheduleDataSeedContributor.cs:52`: `GetCountAsync() > 0 ⇒ return`) |
| Cấu hình seed | 🚨 **Không seed secret.** `ApiToken`/`ShopId` **phải** đến từ cấu hình/secret ngoài (BR-015; `XC-004` BR-XC-004-012) |
| Ảnh hưởng dữ liệu cũ | **Không backfill.** Chưa có vận đơn nào tồn tại (module chưa có). `Order.ShippingTotal` (`modules/Sales/eCommerce.Sales.Domain/Order.cs:162`) đã tồn tại và **giữ nguyên** — `SHP-001` **không** ghi cột đó (xem §7.1) |
| Rollback | `Down()` xoá 5 bảng. ⚠️ **An toàn chỉ khi chưa có nghiệp vụ chạy.** Nếu đã có ⇒ **phải** xử lý `ShpShipments` ở trạng thái `Submitting`/`SubmitFailed` **trước khi** rollback (chúng là **dấu vết duy nhất** của một lời gọi hãng có thể đã thành công — ADR-02 Pha 2) |
| ⚠️ Giới hạn môi trường | Máy dev **không có PostgreSQL/Docker** (kế thừa `XC-006` §14.5, `SHP-002` §11) ⇒ migration + ràng buộc **UNIQUE partial** + `NULLS NOT DISTINCT` **chưa từng chạy thật**. Việc **đầu tiên** khi có môi trường: `dotnet ef database update` + **1 test chèn 2 `Shipment` cùng `ClientOrderCode`** để chứng minh UNIQUE **chặn được** (`TC-05`, `TC-32`) và **1 test chèn 2 `Shipment` khác đơn cùng `Draft`** để chứng minh index `ProviderTrackingCode` **không** chặn nhầm (`TC-49`) — cả hai với `TenantId = NULL` |

---

## 12. Xử lý lỗi & trường hợp biên

> Phân biệt **(a) không có dữ liệu — KHÔNG phải lỗi** với **(b) lỗi thật** (`docs/templates/feature-design-template.md:362`).

| Tình huống | Nguyên nhân | Hành vi hệ thống | Phản hồi tới client |
|---|---|---|---|
| **Đơn thiếu cân nặng** (`Order.WeightGram = null` và thiếu cân nặng ≥ 1 SKU, hoặc đơn không có dòng hàng) | dữ liệu chưa đủ | 🚨 **NÉM** `eCommerce:Shipping:0110` (`DonThieuCanNang`) — **không** điền cân mặc định, **không** ước tính/tạo vận đơn với cân đoán (Q5, `D-114`); 0 `Shipment`, 0 lời gọi hãng | **`400`** |
| **Cân nặng `Σ` tràn `int`** | `Σ` (sau `decimal.Ceiling`) `> int.MaxValue` | 🚨 **NÉM** `eCommerce:Shipping:0112` (`CanNangVuotGioiHan`) — **không** cắt/ép kiểu im lặng (BR-023, Q5b, `D-116`); 0 `Shipment`, 0 lời gọi hãng | **`400`** |
| **Đơn chưa chốt COD** | `Order.CodAmount = null` | **NÉM** `eCommerce:Shipping:0109` (`DonChuaChotCod`) **trước Pha 1** — `null` ≠ `0` (Q18, `D-114`) | **`400`** |
| **COD lẻ** | `CodAmount` có phần thập phân | **NÉM** `eCommerce:Shipping:0111` (`CodKhongLaSoNguyenVnd`) khi đổi sang số nguyên ở **Pha 0** — **không** làm tròn (Q17, `D-114`); 0 `Shipment`, 0 lời gọi hãng (S13 — cùng `0110`/`0112` ở hai dòng trên) | **`400`** |
| **Hãng không hỗ trợ tuyến** | tuyến ngoài vùng phủ | **Không** phải lỗi hệ thống: trả danh sách dịch vụ **rỗng** + lý do | **`200`** (rỗng) — không `500` |
| **Hãng chưa cấu hình** | thiếu token/`BaseUrl`/`ShopId`, hoặc thiếu `FromAddress` (kể cả `EnableLiveCalls = false` — `D-521` (7)), hoặc `EnableLiveCalls = false` mà `AllowSimulation = false` (mặc định — `D-532` #4) | **Fail-closed**: **NÉM** `eCommerce:Shipping:0101` (tạo/huỷ); **không** gọi hãng; 0 `Created`. Ước tính: mềm theo dòng "Ước tính: hãng chưa sẵn sàng" ca (7) | **`400`** (E1) · ước tính **`200`** + `FailureReason = 0101` |
| **Mô hình địa chỉ DB lệch hãng** (`D-521` (6)) | `ShpCarriers.AddressModel` ≠ `Providers:{code}:AddressModel` và options ≠ `Both` (vd DB `ThreeLevel`, hãng `TwoLevel`) | Tạo vận đơn: Pha 0 **NÉM** `0101` (`Configuration`, `WithData("addressModel", …)`), 0 `Shipment`, 0 lời gọi hãng (✅ `CarrierAddressModels.TuongThich`, `ShipmentAppService.cs:118`). Ước tính phí (⬜ kế hoạch): cùng hàm, lệch ⇒ `FailureReason = 0101`, **không** NÉM (khuôn §7.3). Seed `TwoLevel` = options mặc định `TwoLevel` ⇒ cấu hình mặc định không đỏ | Tạo: **`400`** · Ước tính: **`200`** + `FailureReason` |
| **Địa chỉ không hợp lệ với mô hình hãng** | thiếu cấp bắt buộc (3 cấp vs 2 cấp) | **NÉM** `eCommerce:Shipping:0102` **trước khi** gọi hãng; metric `{reason="invalid_address"}` | **`400`** (E2) |
| **Đơn thiếu snapshot giao hàng** | đơn sàn/POS không địa chỉ, hoặc `SAL-002` chưa lưu snapshot (`D-108`) | **NÉM** `DonChuaCoDiaChiGiao` **trước Pha 1** — 0 `Shipment` `Draft`, **không** gọi hãng; metric `{reason="invalid_address"}` | **`400`** (E10, BR-021) |
| **Không tra được mã địa chỉ hãng** | cửa mã `ResolveCarrierAddressCodeByCodeAsync` (`D-110`) ném **bất kỳ** `BusinessException` (S2): mã đơn vị không tồn tại (`Address:0001`), mã/cấp không hợp lệ (`Address:0002`), `SchemaVersion` sai (`Address:0005`), không có ánh xạ `DaXacMinh` (`0501`/`0502`), đơn vị đích đóng (`0504`), `0505`, `0510`, hoặc **> 1** ánh xạ `DaXacMinh` cùng đích | **NÉM** `0102` + `InnerErrorCode` = mã gốc của `Address` (mọi `BusinessException` của cửa mã); **cấm** chọn ánh xạ đầu/mới nhất, **cấm** tra chéo phiên bản; **không** gọi hãng; metric `{reason="invalid_address"}`. Xảy ra ở bước dựng request **trước** commit `Submitting` (`D-131`): `Shipment` giữ `Draft`, `SubmitAttemptCount` không tăng, 0 dòng attempt, 0 ETO | **`400`** (E2, BR-020, BR-027) |
| **Dựng request lỗi ở đường job** (`SubmitFailed` dưới trần; ánh xạ `Address` đổi giữa hai lần thử) | cửa mã ném khi job dựng lại request (`0102`; COD lẻ/tràn cân không còn phát sinh với dòng do Pha 0 tạo — S13), hoặc `IOrderShippingDirectory.GetAsync(orderId)` trả `null`/lỗi đọc dòng hàng (`D-521` (1)(ii)) | **Không** chuyển `Submitting`, **không** gọi hãng; `Status` giữ `SubmitFailed`, `SubmitAttemptCount` không đổi; log `Warning` + metric `{reason="invalid_address"}` khi `0102` (`D-131` (4)). Dưới trần mãi ⇒ chặn `Generation + 1`: §15.1 Q21 | — (nội bộ) |
| **Tạo lại vận đơn khi vận đơn trước chưa rõ kết quả** | `Shipment` mới nhất `SubmitFailed` vượt trần, có attempt `TransientFailure` mà chưa tra được ở hãng (hãng có thể **đã** tạo đơn) | **NÉM** `VanDonCuChuaRoKetQua` (§6.3): 0 `Shipment` mới, 0 lời gọi hãng; cảnh báo vận hành (như dòng "`Submitting` mồ côi") — **không** tự tạo generation mới mù (`D-109`) | **`409`** (§3.2 #1) |
| **Provider trả `Business`/`Configuration`** (hãng từ chối 4xx, thiếu cấu hình `0101`, địa chỉ `0102`, giới hạn `04xx`…) | dữ liệu sai / hãng đổi quy tắc / chưa cấu hình | Pha 3 (`D-130`, BR-026): `Status = SubmitFailed`; attempt `Rejected` (cả `Configuration`) — **trừ** khi adapter trả **kèm** mã vận đơn hợp lệ (mâu thuẫn) ⇒ attempt `TransientFailure` + `0103`, giữ mã, không `Generation + 1` (S18); `FailureCode` **nguyên văn** của adapter ở attempt + `ShipmentCreationFailedEto`; log `Warning`; metric nhãn có sẵn (`not_configured` cho `Configuration`, `invalid_address` cho `0102`, `business` còn lại); **KHÔNG** rollback `ClientOrderCode`; **sau** commit NÉM `BusinessException` mang chính mã đó | HTTP theo §6.3 của mã đã ghi (`0101`/`0102` ⇒ `400`; mã `04xx` của SHP-004 chưa có hằng ⇒ hôm nay ghi `0103`/`400` cho tới khi SHP-004 khai hằng — D-518 (1)) (E3) |
| **Provider trả `Success = false` mà `FailureCode` rỗng/null hoặc không thuộc tập hằng `const string` của `ShippingHubErrorCodes` (kể cả `eCommerce:Shipping:0999`)** | lỗi lập trình của adapter | Vẫn ghi Pha 3 như dòng trên với `FailureCode = 0103` + log `Error`; **không** NÉM trước khi ghi (không kẹt `Submitting`); sau commit NÉM `0103` (`D-130` (2)) | **`400`** |
| **Hãng "thành công" mà KHÔNG có mã vận đơn, hoặc thiếu `ActualShippingFee`/`CurrencyCode` hợp lệ / phí âm** (S11) | lỗi hãng / đổi phiên bản API | **Cấm** coi là thành công (không bao giờ `Created` thiếu phí — `CK_ShpShipments_PhiKhiCoTrangThaiHang`). Mã hãng (nếu hợp lệ, ≤ 64 ký tự) **chỉ** lưu ở attempt, `ShpShipments.ProviderTrackingCode` giữ `NULL` (S16). Pha 3 vẫn ghi (§3.2 #3): `Status = SubmitFailed`, attempt **`TransientFailure (2)`** + `FailureCode = 0103` (hãng có thể đã tạo đơn ⇒ **không** `Rejected`, `D-109` (4)); log `Error`; metric; **sau** commit NÉM `0103`. Không kẹt `Submitting`; không mở `Generation + 1` khi chưa tra được theo `ClientOrderCode` | **`400`** (theo §6.3 và `D-130` (3); bản trước ghi `500`) |
| **Ước tính phí: provider trả `Success = false`** | hãng lỗi/timeout/token sai khi tính phí | **Không** ném lỗi cứng cho checkout: `ShippingFeeEstimateDto` có `IsEstimate` + `FailureReason` = `FailureCode` (lỗi tạm thời GHN ⇒ `0113`, `D-512`); **không** ghi cache; log `Warning` + metric (`D-129`, BR-025, §7.3); kèm `FailureMessage` đã che (`D-527`) | **`200`** + `FailureReason` |
| **Ước tính: hãng chưa sẵn sàng** (`D-528` (1), tập đóng 7 ca) | (1) không có dòng `ShpCarriers` · (2) `IsEnabled = false` · (3) thiếu/tắt `Providers:{code}` · (4) factory không hỗ trợ mã · (5) `AddressModel` DB ↔ options lệch (`D-521` (6)) · (6) thiếu `FromAddress` (chỉ bắt đúng `0101`) · (7) adapter trả `Configuration` | **Không** NÉM: `IsEstimate = true`, `Fee = null`, `FailureReason = eCommerce:Shipping:0101`; không cache; log `Warning`; metric `{reason="not_configured"}`. Ca (1)–(6): **0** lời gọi hãng, 0 cửa mã (✅ `ShipmentFeeEstimator.cs:115-122`, `:158-165`, `:203`, `:244-255`). Lỗi dữ liệu đơn/địa chỉ (đơn không có, `0107`, `0102`, `0110`/`0111`/`0112`) **vẫn** NÉM; đường tạo giữ E1 | **`200`** + `FailureReason = 0101` |
| **Ước tính: đơn chưa chốt COD** (`CodAmount = null`) | đơn chưa `DatVanChuyen` COD | Ước tính gửi `CodAmountMinorUnits = null` (không COD, như ước tính giỏ) — **không** NÉM `0109` (chỉ ở Pha 0 đường tạo); số có thể thấp hơn phí thật ⇒ chấp nhận theo ADR-04 + E8 (`D-528` (4), `ShipmentFeeEstimator.cs:113`) | **`200`** |
| **Hãng timeout / 5xx** | sự cố hãng | Adapter GHN trả `FailureKind = Transient` + `FailureCode = 0113` (`HangKhongPhanHoi`, không ném — `D-512`); `Status = SubmitFailed`, attempt `TransientFailure (2)` với `FailureCode = 0113`; **KHÔNG** rollback; **thử lại nhịp sau**; metric `shipping_carrier_call_failed_total{provider,reason="transient"}` | **`502`** (mã `0113`, sau commit Pha 3 — S8) — **không** `500` trần |
| **Hãng báo "mã đơn đã tồn tại"** | lần thử trước đã tạo thật | `AlreadyExisted = true` (xét trước `Success` — S17); **không** tra lại vận đơn (GHN không có API tra — R3-2). (a) Đủ mã + phí + tiền tệ hợp lệ ⇒ ⭐ **không** phải lỗi: `Created` + attempt `DuplicateIgnored` (lưu mã hãng) + `ShipmentCreatedEto`. (b) Thiếu bất kỳ ⇒ nhánh S11 (dòng "thành công mà KHÔNG có mã…"): `SubmitFailed`, attempt `TransientFailure` + `0103`, mã (nếu có) chỉ vào attempt, NÉM sau commit. Cả hai tăng metric `shipping_shipment_duplicate_ignored_total` | (a) **`200`** · (b) **`400`** `0103` (A1) |
| **`IdempotencyOutcome` sau `Submitting`** (S14) | hai lời gọi cùng khoá `Create:…:{attemptNo}` / payload khác | `DangXuLy` / `XungDotPayload` ⇒ **không** gọi hãng, **không** ghi, giữ `Submitting` cho job/A2, log `Warning` + metric; `LaPhatLai` ⇒ dùng kết quả cũ đã lưu rồi Pha 3 (không gọi hãng lại) | `DangXuLy`/`XungDotPayload`: **`200`** + `ShipmentDto` hiện tại (`Submitting`), **không** NÉM · `LaPhatLai`: như lần đầu |
| **Vượt trần thử** | lỗi kéo dài | `Status = SubmitFailed` (**hấp thụ**) + `eCommerce:Shipping:0104` + **cảnh báo** cho vận hành; **cấm** thử vô hạn | **`409`** (E5) |
| **`Submitting` mồ côi** (ta chết trong lúc chờ hãng) | tiến trình bị kill | **Job** quét `Submitting` quá `StuckSubmittingMinutes` ⇒ tra hãng theo `ClientOrderCode` (nếu có API — §15.1 Q3); nếu **không** tra được ⇒ **cảnh báo** cho vận hành, **KHÔNG** tự tạo lại mù; CSKH **không** huỷ được bản này (§3.2 #6) — đường thủ công: lệnh xác nhận thủ công kết quả (Q19 (b), `D-114`; thiết kế F12) | — (nội bộ) |
| **Không giành được khoá (đường HTTP — tạo hoặc huỷ, `D-532`)** | instance/nhân viên khác đang chạy | Huỷ: **0** lời gọi huỷ tới hãng, giữ trạng thái, 0 attempt. **NÉM** `eCommerce:Lock:0001` (`XC-003` D10 — HTTP **phải** ném, **cấm** `SkipIfBusy`) | **`409`** (E6) |
| **Không giành được khoá (job định kỳ)** | instance khác đang chạy | **Bỏ qua nhịp** + log + metric `lock_skipped_total{module="shipping"}` (`XC-003` A1) — **KHÔNG** ném lỗi | — (nội bộ) |
| **`UPDATE … WHERE Status` 0 dòng** | luồng khác vừa đổi | **NÉM LỖI** `eCommerce:Shipping:0105` — **cấm** coi là thành công (`XC-002` BR-XC-002-008) | **`409`** (E7) |
| **Phí hãng báo LỆCH phí ước tính** | biểu phí đổi / phụ phí | **KHÔNG** ném lỗi (vận đơn đã tạo thật): ghi `EstimatedShippingFee` vs `ShippingFee` + log `Warning` + metric `shipping_fee_discrepancy_total{provider}`; **cấm** tự sửa số của hãng. ⬜ WP-20 chưa có nguồn ước tính: Pha 1 ghi `null` ⇒ dòng này chỉ xảy ra với `Shipment` đã mang ước tính (nợ có chủ `D-532`, §15.1 Q29; TC-15, TC-85, TC-86) | — (nội bộ) + badge trên UI (§10) |
| **Yêu cầu ĐỔI COD** | người dùng muốn sửa tiền thu hộ | **NÉM** `eCommerce:Shipping:0106` — 🚨 **cấm** tự động hoá: GHN **bắt buộc OTP** (`docs/implementation-plan.md:199`, `:426`) | **`400`** + hướng dẫn quy trình thủ công (E9) |
| **Huỷ vận đơn sau khi hãng đã lấy hàng, hoặc khi `Submitting`** | nhân viên bấm muộn / bấm khi chưa rõ kết quả | **NÉM** `0105`; log `Error`; **KHÔNG** gọi API huỷ; trạng thái không đổi | **`409`** (§3.2 #6) |
| **Huỷ: hãng ĐÃ huỷ, ghi DB thất bại** (`D-532` #3) | `CommitCancelAsync` NÉM (bất kỳ ngoại lệ — vd webhook vừa ghi `LastProviderEventAtUtc` ⇒ `0105`, DB lỗi) **sau** khi provider trả `Ok` | `Logger.LogError` thông điệp **cố định** "hãng ĐÃ huỷ, ghi DB thất bại — cần đối soát tay" kèm `TenantId`, `ShipmentId`, `OrderId`, `ProviderCode`, `ProviderTrackingCode`, `CorrelationId`; `BusinessException` ⇒ thêm `WithData("carrierCancelled", true)` (additive, FE vẫn map theo mã — `D-524`); `throw;` giữ mã gốc. DB giữ `Created`, 0 attempt `Cancelled`, 0 `ShipmentCancelledEto`. **Không** metric mới (BR-019/TC-80 khoá tập 4 metric §13). ⬜ kế hoạch `be` `W20-4` | theo mã gốc (`0105` ⇒ **`409`**) |
| **Huỷ lần 2** sau lần 1 thành công | bấm lặp / hai người | Trong khoá đọc lại thấy `Cancelled` ⇒ **NÉM** `0105`, **0** lời gọi huỷ thêm (`D-532` #3) | **`409`** |
| **`TenantId = NULL` (1 tenant)** | cấu hình production hiện tại (`XC-004` F1) | Mọi unique index mới có `NULLS NOT DISTINCT` (§5.2) nên hàng rào DB **vẫn** có hiệu lực; `TC-32`/`TC-49` **phải** chạy với `TenantId = NULL`. Log `Warning` 1 lần khi khởi động nếu `TenantId` rỗng — không phải lỗi | — (nội bộ) |
| **Redis chết** | sự cố hạ tầng | App **vẫn chạy** (`AbortOnConnectFail = false` — `eCommerceHttpApiHostModule.cs:251`); mất tính tuần tự, hàng rào còn lại là unique index DB | Bình thường |
| **`EnableLiveCalls = false` + `AllowSimulation = true` (dev)** | cấu hình PoC (Host `appsettings.Development.json` — `D-532` #4) | Provider trả kết quả **mô phỏng**; luồng lock/UoW/outbox **vẫn chạy đủ** (A3) | **`200`** + `providerTrackingCode` tiền tố `poc-` |
| **`EnableLiveCalls = false`, `AllowSimulation` mặc định `false`** | quên bật đường thật (vd production) | Adapter `Failure(Configuration, 0101, ConfigMessage("EnableLiveCalls/AllowSimulation"))` + log `Warning`, **0** HTTP; tạo/huỷ **NÉM** `0101`, 0 `Created`, 0 ETO; ước tính mềm (`D-528` ca 7); metric `{reason="not_configured"}`. Kiểm `ClientOrderCode` > 50 vẫn **trước** mọi nhánh (`D-109` (1)) | Tạo/huỷ **`400`** `0101` · ước tính **`200`** + `FailureReason = 0101` |
| **Payload/response hãng chứa PII** | hãng gửi thêm dữ liệu | **Bắt buộc** đi qua hàm che **trước khi** lưu/log — dùng lại cách tiếp cận `PaymentTransaction.MaskSensitiveData` (`modules/PaymentHub/eCommerce.PaymentHub.Domain/Entities/PaymentTransaction.cs:147`) | — (nội bộ) |

**Chiến lược transaction:**

| Bước | Phạm vi | Ghi chú |
|---|---|---|
| **Vào app service / job** | `CreateShipmentAsync`, `CancelShipmentAsync`, job thử lại: `[UnitOfWork(isTransactional: false)]` — tắt transaction ngầm của host (`TransactionBehavior.Auto`, `eCommerceHttpApiHostModule.cs:94`; tiền lệ `PaymentAppService.cs:561`) | Mỗi pha dưới đây mở UoW **tường minh** `Begin(requiresNew: true, isTransactional: true)` + `CompleteAsync` **trước** khi sang bước kế (BR-002) |
| **Pha 1 — ý định** | UoW **ngắn riêng**: `INSERT Shipment (Draft)` + `Generation` + `ClientOrderCode` ⇒ **commit** | `ClientOrderCode` **phải bền vững TRƯỚC** khi gọi hãng (BR-003). Chết sau đây ⇒ **an toàn** |
| **Dựng request** (`D-131`) | **Không** UoW, không ghi: dưới khoá, sau double-check `Status`, trước UoW #2 | Lỗi ⇒ NÉM, trạng thái cũ giữ nguyên; từ commit `Submitting` tới hết Pha 3 app **không** NÉM ngoài lỗi hạ tầng của Pha 3 (E7) — ngoại lệ còn lại (huỷ `CancellationToken`, tiến trình chết) đi đường `Submitting` mồ côi |
| **Pha 2 — bằng chứng** | UoW **ngắn riêng**: `UPDATE Status = Submitting, SubmitAttemptCount++` (`WHERE Status = @expected` — `Draft` ở HTTP, `SubmitFailed` ở job; 0 dòng ⇒ `0105`; S3) ⇒ **commit** | Để lại **bằng chứng đã gọi** ⇒ job quét được (ADR-02) |
| **Pha 2b — gọi hãng** | ⚠️ **NGOÀI mọi transaction** (chỉ còn UoW ngầm `isTransactional: false`, không giữ transaction/kết nối ghi) | Tránh transaction dài + tránh giữ khoá DB khi chờ mạng (kế thừa `SHP-002` §12 B3) |
| **Pha 3 — kết quả** | UoW **riêng** có transaction: `UPDATE` kết quả (`WHERE Status = Submitting`) + `INSERT ShpShipmentCreateAttempts` + **outbox** ETO **cùng transaction** (`XC-002` BR-XC-002-001) | `0` dòng ⇒ **NÉM LỖI** (E7). Nếu outbox chưa bật ⇒ **chặn** `SHP-001` (§4.2) |
| **Huỷ (`Created` → `Cancelled`)** | Khoá `shipment-create` bao ngoài (như đường tạo), **đọc lại** `Shipment` trong khoá rồi mới xét trạng thái (`D-532` #3); gọi `CancelShipmentAsync` của provider **ngoài** transaction; **chỉ khi hãng xác nhận** mới mở UoW riêng: `UPDATE Status = Cancelled` (`WHERE Status = Created`) + `INSERT` attempt `Result = Cancelled`, `AttemptNo = 0` + **outbox** `ShipmentCancelledEto` cùng transaction | `0` dòng ⇒ **NÉM** (E7). Hãng không xác nhận ⇒ **0** UoW, giữ `Created`, NÉM mã adapter (`D-130` (5)). Từ `Draft`: chỉ `UPDATE` (`WHERE Status = Draft`), không gọi hãng, không có dòng attempt, **không** ETO (`D-522` (5)) |
| **Job thử lại** | Mỗi vận đơn 1 UoW (hoặc lô nhỏ, `Begin(requiresNew: true, …)`); gọi hãng **ngoài** transaction | `AttemptCount` tăng; vượt trần ⇒ E5 |
| **Phạm vi khoá** | `await using` **bao ngoài** các UoW (tầng app service/job) | Khoá được nhả **sau** khi transaction kết thúc (`XC-003` §12) |

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| NFR-SHP-001-001 | Độ trễ lấy phí | p95 **< 2 s** | benchmark với provider giả |
| NFR-SHP-001-002 | Độ trễ tạo vận đơn | p95 **< 5 s** · p99 **< 12 s** | benchmark + test tải |
| NFR-SHP-001-003 | Không tạo vận đơn trùng | gọi **1.000 lần** cùng đơn ⇒ **1** vận đơn, **1** attempt `Created` | integration test (`TC-05`) |
| NFR-SHP-001-004 | Không giữ transaction khi chờ mạng | **0** transaction DB mở trong lúc HTTP; UoW ngầm của app service chỉ ở dạng `isTransactional: false` (BR-002, §1, §4.2) | `TC-08` (quét mã nguồn) + `TC-09` (integration, đường HTTP thật, `pg_stat_activity`) |
| NFR-SHP-001-005 | `CorrelationId` hiện diện | **100 %** log luồng gọi hãng | integration test (`XC-005` NFR-XC-005-002) |
| NFR-SHP-001-006 | Không rò secret | **0** secret/token hãng trong repo | quét mã nguồn CI (`TC-22`) |
| NFR-SHP-001-007 | Cách ly tenant | **0** bản ghi tenant khác lọt | integration test 2 tenant (⚠️ **cần PostgreSQL**) |
| NFR-SHP-001-008 | Metric nằm trong bảng đăng ký | **0** metric phát ra ngoài `eCommerceMetricNames.All` | `MetricsTests.TC06_khong_co_metric_phat_ra_ngoai_bang_dang_ky` (`test/eCommerce.Tests/Observability/MetricsTests.cs:50`) |
| NFR-SHP-001-009 | Timeout & retry | timeout **10 s**; retry **≤ 3**; backoff **1→5→25 s**; trần thử **5** | test cấu hình (`TC-21`) |
| NFR-SHP-001-010 | Không hard-code endpoint/mã hãng | **0** literal URL/mã dịch vụ trong code nghiệp vụ | test grep trong CI (`TC-23`) |
| NFR-SHP-001-011 | Log không ngập | job chạy khi **rỗng** ⇒ **< 10** dòng log/nhịp | đo `XC-005` TC-09 (`TC-24`) |
| NFR-SHP-001-012 | Độ trễ phát ETO | `Created` ⇒ ETO ra khỏi outbox **p95 ≤ 2 s** khi hệ thống rảnh | kế thừa `XC-002` NFR-XC-002-001 |

**Metric phát ra** *(⚠️ bắt buộc cập nhật `XC-005` §5.1 và `eCommerceMetricNames.All` trong cùng PR — xem ghi chú dưới bảng)*

| Tên metric | Loại | Nhãn (hữu hạn) | Ý nghĩa / ngưỡng | Đã đăng ký? |
|---|---|---|---|---|
| `shipping_carrier_call_failed_total` | Counter | `provider`, `reason` — tập **đóng 4** giá trị: `transient` (gồm timeout — adapter gộp vào `Transient`/`0113`, `D-512`) · `business` · `not_configured` (`Configuration` + 7 ca mềm `D-528`) · `invalid_address` (NÉM `0102`/`0107` ở ước tính, Pha 0, bước 4b) (`D-529`; hằng `ShippingTelemetry.Reasons` — `ShipmentFeeEstimator.cs:279-288`) | số lời gọi hãng thất bại. Tăng đột biến ⇒ điều tra hãng. Điểm phát: `ShipmentAppService` tạo (`:104`, `:161`, `:237`) + huỷ (`:476`) + `ShipmentFeeEstimator` (`:90`, `:134`, `:194`, `:246`) | ✅ đã có từ `W20-2g` (`eCommerceMetrics.cs:186`, `:531`) |
| `shipping_fee_discrepancy_total` | Counter | `provider` | ⭐ số lần **phí hãng LỆCH** phí ước tính (**E8**). **> 0 liên tục ⇒ bảng giá ước tính đã lỗi thời**. Điểm phát: **sau commit** Pha 3 (`ShipmentAppService.cs:191-195`, job `ShipmentSubmitRetryJob.cs:417-420`). ⬜ Không phát ở vận đơn tạo mới WP-20 — Pha 1 ghi ước tính `null` (nợ có chủ `D-532`, §15.1 Q29); kiểm đường code bằng TC-15/TC-85 | ✅ đã có từ `W20-2g` (`eCommerceMetrics.cs:192`, `:533`) |
| `shipping_shipment_duplicate_ignored_total` | Counter | `provider` | số lần hãng báo "mã đơn đã tồn tại" (**A1**) ⇒ đo chất lượng idempotency. Điểm phát: **sau commit** Pha 3 (`ShipmentAppService.cs:188`) | ✅ đã có từ `W20-2g` (`eCommerceMetrics.cs:189`, `:532`) |
| `shipping_shipments_pending_submit` | Gauge | — | số `Shipment` ở `Submitting`/`SubmitFailed` chưa kết thúc. **> 0 liên tục ⇒ cảnh báo**. Giá trị = mọi `Submitting` + `SubmitFailed` còn trong diện job (vị từ `D-511`, `ShipmentSubmitRetryJob.cs:179`), cộng mọi tenant; điểm phát: `ShipmentSubmitRetryJob` mỗi nhịp worker (`:153`), nhịp đếm lỗi ở một tenant ⇒ **không** ghi (giữ số cũ, `:147`) | ✅ đã có từ `W20-2h` — commit `cefa9c17` (`eCommerceMetrics.cs:198`, `:267`, `:608`, `:766`; `XC-005` §5.1) |

> ⬜ **`timeout` hoãn (`D-529` (2)):** rời tập nhãn — adapter GHN gộp timeout vào `Transient`/`0113`; tách khi adapter phân biệt được (`SHP-004` hoặc sau pilot), thêm giá trị nhãn là additive.
>
> ✅ **Điều kiện hoãn (`D-523` (11)) — đã hoàn tất cả 4 metric:** 3 counter ở `W20-2g`, gauge `shipping_shipments_pending_submit` ở `W20-2h` (commit `cefa9c17`); mỗi metric vào `eCommerceMetricNames` + `All` + instrument **và** `XC-005` §5.1 trong **cùng commit**, tên đúng bảng trên, xong **trước** hàng `dong-wp` WP-20 (WP-20 là một PR xếp chồng — `D-216` — nên "cùng PR" của BR-019 vẫn giữ). Kiểm: `TC-80` ✅.

> ✅ **Nhãn dùng lại đúng tập cho phép** ở `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:212`
> (`eCommerceMetricTags.Allowed`: `provider`, `reason`, `kind`, `result`, `module`…) — **không** thêm nhãn mới.
> 🚨 **Cấm** dùng `orderId`/`shipmentId`/`trackingCode`/`clientOrderCode` làm nhãn
> (`XC-005` BR-XC-005-009; danh sách cấm trong code: `eCommerceMetricTags.Forbidden`, `eCommerceMetrics.cs:219`).
>
> ⚠️ **Hệ quả bắt buộc:** thêm **4** metric ⇒ **4** tên vào `eCommerceMetricNames.All` (`eCommerceMetrics.cs:81`) **và 4** instrument vào
> `eCommerceMetrics` (`:237`) **đồng thời** sửa `XC-005` §5.1; lệch ⇒ `MetricsTests.TC06_phat_ra_DUNG_bang_metric_da_dang_ky`
> (`MetricsTests.cs:39`) **đỏ**. Số `12` **không còn** là hằng cứng trong test (`MetricsTests.cs:64`). Cộng dồn với 6 metric của `SHP-002`
> ⇒ không đếm cứng và không bắt buộc gộp: **mỗi PR tự thêm metric của mình** (Q8, `D-114`); chỉ cần tên + instrument + `XC-005` §5.1 khớp trong từng PR.

**Log (bắt buộc có `CorrelationId` — `XC-005` §5.2)**

| Sự kiện | Mức log | Trường | Ghi chú |
|---|---|---|---|
| Ước tính phí | **Không log** khi thành công (vòng lặp nóng — checkout gọi liên tục) | — | `XC-005` BR-XC-005-004: chỉ log khi **có việc thật** hoặc khi lỗi |
| Lấy phí thất bại | `Warning` | `CorrelationId`, `Provider`, `reason`, `DurationMs`, `ErrorCode` | **cấm** log payload thô |
| Bắt đầu gọi tạo vận đơn | `Information` | `CorrelationId`, `Provider`, `ClientOrderCode`, `AttemptNo`, `TotalWeightGrams` | 🚨 **cấm** log token |
| Tạo vận đơn thành công | `Information` | + `ProviderTrackingCode`, `ShippingFee`, `DurationMs` | ⭐ dùng **`ProviderTrackingCode`**, **không** dùng `ShipmentId` làm nhãn metric |
| Hãng báo mã đơn đã tồn tại | `Information` | + `result="duplicate_ignored"` | **không** phải lỗi (A1) |
| Hãng từ chối | `Warning` | `CorrelationId`, `Provider`, `ClientOrderCode`, `FailureCode`, `DurationMs` | BR-012 |
| Timeout / 5xx | `Warning` | như trên + `reason="transient"`, `AttemptNo` | thử lại nhịp sau |
| Lệch phí | `Warning` | `CorrelationId`, `Provider`, `ClientOrderCode`, `EstimatedFee`, `ActualFee` | ⭐ `EstimatedFee`/`ActualFee` **chỉ ở log** — **cấm** làm nhãn metric |
| Yêu cầu đổi COD bị từ chối | `Warning` | `CorrelationId`, `ShipmentId`, `ErrorCode = eCommerce:Shipping:0106` | ADR-07 |
| `UPDATE` 0 dòng | `Error` | + `expected`, `actual`, `ErrorCode = 0105` | phải có dấu vết (BR-005) |
| Huỷ: hãng ĐÃ huỷ, ghi DB thất bại (`D-532` #3) | `Error` | thông điệp cố định + `TenantId`, `ShipmentId`, `OrderId`, `ProviderCode`, `ProviderTrackingCode`, `CorrelationId` | dấu vết đối soát tay thay cho metric mới (tập 4 metric giữ nguyên — BR-019) |
| Job thử lại khởi động/dừng/lỗi | `Information`/`Error` | `JobName`, `CorrelationId`, `DurationMs` | ⚠️ **cấm** log mỗi nhịp khi rỗng (`XC-005` BR-XC-005-011) |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input chính | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01a** | Ước tính phí — cân nặng (`D-526`: phần giữ) | Unit | `Order.WeightGram = null` và một SKU thiếu cân nặng (Q5) | `eCommerce:Shipping:0110`, **0** cân mặc định | ADR-04, Q5 (`D-114`) |
| **TC-01b** | Ước tính phí từ bảng giá nội bộ — ⬜ **hoãn** (`D-526`, điều kiện §15.1) | Unit | tuyến + cân nặng khớp `ShpShippingRates` | trả `IsEstimate = true` + số đúng từ bảng; **0** lời gọi hãng | ADR-04 |
| **TC-02** | Ước tính phí khi `EnableLiveCalls = false` + `AllowSimulation = true` (`D-532`) | Unit | provider mô phỏng | kết quả mô phỏng; luồng chạy đủ (mặc định `AllowSimulation = false` ⇒ TC-92) | A3, ADR-11 |
| **TC-03** | Hãng chưa cấu hình ⇒ **fail-closed** | Unit | thiếu `ApiToken`/`BaseUrl` | `eCommerce:Shipping:0101`; **0** lời gọi hãng | **BR-011**, ADR-11, E1 |
| **TC-04** | Địa chỉ thiếu cấp bắt buộc ⇒ từ chối **trước khi** gọi hãng | Unit | `AddressModel = ThreeLevel`, thiếu `DistrictCode` | `eCommerce:Shipping:0102`; **0** HTTP call | **BR-011**, ADR-06, E2 |
| **TC-05** | 🚨 **Gọi 1.000 lần cùng đơn ⇒ đúng 1 vận đơn** — ✅ `W20-2h` đợt 2 (`test/eCommerce.IntegrationTests/ShippingHubLat2hHostTests.cs`) | **Integration** | 1.000 lời gọi song song/liên tiếp cùng `orderId` | **1** `Shipment`, **1** attempt `Created`; **0** vận đơn trùng | ⭐ **BR-003/004**, **NFR-003**, ADR-03 |
| **TC-06** | Hãng báo "mã đơn đã tồn tại" ⇒ dùng lại kết quả **chỉ khi** đủ mã + phí (S17) | Unit | provider trả `AlreadyExisted = true` (`Success = false` — `AlreadyExisted` xét trước `Success`), ba biến thể: (a) có mã + phí + `CurrencyCode` hợp lệ; (b) có mã, thiếu phí (`ActualShippingFee = null`); (c) thiếu mã (`ProviderTrackingCode = null`) | (a) `Status = Created`, `Shipment.ProviderTrackingCode` = mã, attempt `DuplicateIgnored` **có** mã, `200`, metric `shipping_shipment_duplicate_ignored_total` tăng; (b) `Status = SubmitFailed`, attempt `TransientFailure` **có** mã, `Shipment.ProviderTrackingCode = null`, NÉM `0103` sau commit, metric tăng; (c) `Status = SubmitFailed`, attempt `TransientFailure` mã `null`, NÉM `0103`, metric tăng; **0** lời gọi tra hãng; **0** dòng `Created` thiếu phí | **A1**, §3.2 #9, **BR-SHP-001-004**, **BR-SHP-001-026** |
| **TC-07** | `ClientOrderCode` **ổn định** qua các lần retry cùng `Shipment` (`D-109`) | Unit | 3 lần thử liên tiếp (`SubmitAttemptCount` 1, 2, 3) trên **cùng** `Shipment` | **cùng** `ClientOrderCode` và **cùng** `Generation` cả 3 lần; `ShpShipmentCreateAttempts.AttemptNo` = 1, 2, 3; **0** `Guid.NewGuid()` | ⭐ **BR-003**, **BR-022** |
| **TC-08** | Tạo vận đơn **đúng 3 pha**, UoW ngầm đã tắt | Unit (quét) | đọc mã nguồn `ShipmentAppService.CreateShipmentAsync`/`CancelShipmentAsync` + job thử lại | (a) mỗi method/job có `[UnitOfWork(isTransactional: false)]` **theo method** (không đặt ở cấp class — `D-116`); (b) mọi `IUnitOfWorkManager.Begin` trong đó có `requiresNew: true`; (c) **0** chỗ gọi provider **bên trong** một `Begin`; thiếu (a) hoặc (b) ⇒ test đỏ | ⭐ **BR-002**, **NFR-004**, ADR-02 |
| **TC-09** | Không transaction nào mở trong lúc chờ HTTP — qua đường HTTP/app service **thật** (host có `TransactionBehavior.Auto`) — ✅ `W20-2h` đợt 2 (`test/eCommerce.IntegrationTests/ShippingHubLat2hHostTests.cs`) | **Integration** | `POST` tạo vận đơn, provider giả trì hoãn 2 s | trong 2 s đó: **0** transaction DB mở của request (`pg_stat_activity`) **và** một kết nối khác đọc thấy `Shipment` `Submitting` (Pha 2 đã commit) | **BR-002**, NFR-004 |
| **TC-10** | Chuyển trạng thái **sai** ⇒ **NÉM LỖI** | Unit | `Cancelled → Submitting` | `BusinessException` `eCommerce:Shipping:0105` | ⭐ **BR-005**, §3.2 #7 |
| **TC-11** | `UPDATE … WHERE Status` **0 dòng** ⇒ **NÉM LỖI** | **Integration** | 2 luồng cùng `Draft → Submitting` | **đúng 1** thành công; luồng kia **ném lỗi**, **không** coi là thành công | **BR-005**, E7 |
| **TC-12** | Hãng "thành công" mà **không có** mã vận đơn **hoặc** thiếu phí (S11, S16) | Unit | provider trả `Success = true`, `ProviderTrackingCode = null` (biến thể chuỗi rỗng, chuỗi khoảng trắng, mã 65 ký tự); biến thể "**có mã, thiếu phí**" (`ProviderTrackingCode = "GHN1"`, `ActualShippingFee = null`; thêm `CurrencyCode = "vnd"`, phí âm); sau đó (fixture đưa `SubmitAttemptCount = MaxSubmitAttempts`, mọi attempt như trên) gọi `CreateShipmentAsync` lần nữa mà provider giả **không** tra được theo `ClientOrderCode` | `eCommerce:Shipping:0103` ném **sau** khi kết nối khác đọc thấy Pha 3 đã commit — **cấm** `Created`; `Status = SubmitFailed` (**0** `Shipment` còn `Submitting`); đúng 1 attempt `Result = TransientFailure (2)` (**không** `Rejected`) + `FailureCode = 0103`; log `Error`; lần gọi sau NÉM `VanDonCuChuaRoKetQua`, **0** `Shipment` `Generation + 1`, **0** lời gọi tạo tới provider. Biến thể "có mã, thiếu phí" (và tiền tệ sai/phí âm): `TransientFailure` + `0103`, attempt `ProviderTrackingCode = "GHN1"`, `Shipment.ProviderTrackingCode = null`, `SubmitFailed`; mã 65 ký tự / rỗng / khoảng trắng ⇒ attempt `ProviderTrackingCode = null` (**không** cắt), log `Error` chỉ ghi độ dài | **§3.2 #3**, E3, **BR-SHP-001-026**, **BR-SHP-001-027**, **BR-SHP-001-022** |
| **TC-13** | Hãng timeout ⇒ `SubmitFailed` + thử lại được | Unit | provider ném timeout | `Status = SubmitFailed`, `FailureKind = Transient`; attempt ghi lỗi; **0** rollback `ClientOrderCode` | **E4**, **BR-013** |
| **TC-14** | Vượt trần thử ⇒ **hấp thụ** + cảnh báo | Unit | `SubmitAttemptCount = MaxSubmitAttempts` | `eCommerce:Shipping:0104`; **0** lần gọi hãng thêm | **E5**, **BR-013** |
| **TC-15** | Lệch phí ⇒ **ghi nhận**, **không** ném lỗi — chạy thật qua đường tạo (`D-532` (i)) | Unit (app service) | gieo `Shipment` `Draft` bằng ctor với `estimatedShippingFee = 37000` VND (Pha 1 dùng lại `Draft` — `QuyetDinhVoiVanDonMoiNhatAsync`); provider giả trả phí `38500`; gọi `CreateShipmentAsync`. Đối chứng: ước tính `38500`, hãng `38500` | `Status = Created`; `ShippingFee = 38500`; `EstimatedShippingFee = 37000` (không bị sửa); `shipping_fee_discrepancy_total{provider="ghn"}` **+1**; log `Warning` lệch phí; **không** NÉM. Đối chứng: metric **+0**. Đỏ khi bỏ khối so lệch (`ShipmentAppService.cs:191`) hoặc ghi đè số hãng. Không gieo được `Draft` cho ca này ⇒ tối thiểu TC-85 + TC-86, ghi lý do vào testplan (`D-532`) | ⭐ **ADR-04**, **E8**, **BR-009** |
| **TC-16** | Tiền so bằng `Money`, không `==` trên `decimal` trần | Unit | `Money.Vnd(38500.0m)` vs `Money.Vnd(38500.00m)`; `Money.Vnd` vs `Money.Usd` cùng số | cùng loại ⇒ **bằng nhau** (`Equals`/`CompareTo`); khác loại tiền ⇒ `CompareTo` **NÉM** `MoneyErrorCodes.CurrencyMismatch`; **0** `==` trên `decimal` tiền trong mã nguồn | ⭐ **BR-007** |
| **TC-17** | Ra biên hãng tiền là **số nguyên** | Unit | request tới provider; thêm ca COD `250000.5` (Q17) | `CodAmountMinorUnits` là `long`; **0** `double`/`float` trong payload; COD lẻ ⇒ `eCommerce:Shipping:0111`, **không** làm tròn, 0 lời gọi hãng | **BR-008**, Q17 (`D-114`) |
| **TC-18** | Đơn **đã có** vận đơn hiệu lực ⇒ trả vận đơn cũ | Unit | gọi `CreateShipmentAsync` lần 2 | **0** lời gọi hãng; trả vận đơn hiện có | **A5**, **BR-004** |
| **TC-19** | 🚨 **Không tồn tại** đường đổi COD (`D-118`) | Unit (quét) | quét **mọi** interface `IApplicationService` của `eCommerce.ShippingHub.Application.Contracts` và class cài đặt của chúng, **trừ đúng** `IShipmentCodAppService`/`ShipmentCodAppService` (cửa đổi COD có OTP của `SHP-003`, ADR-07) — dùng chung hằng danh sách của `TC-53` — tìm `Cod`/`Otp`/`ChangeCod` | **0** method đổi COD; **0** endpoint; thêm một interface/class khác (không phải `IShipmentCodAppService`) có method đổi COD ⇒ đỏ | ⭐ **BR-014**, **ADR-07** |
| **TC-20** | Huỷ sau khi hãng đã có sự kiện / đang chờ đối soát ⇒ **NÉM LỖI** (vị từ `Shipment.CoTheHuy()`, D-518) | Unit | `Shipment` `Created`: (a) `LastProviderEventAtUtc` có giá trị (sự kiện `PickedUp` hay bất kỳ sự kiện hãng nào); (b) `LastProviderEventAtUtc = null` nhưng `PendingConfirmStatus` có giá trị; đối chứng (c) cả hai `null` | (a), (b): `eCommerce:Shipping:0105`, trạng thái không đổi, **0** lời gọi huỷ (vị từ kiểm **trước** lời gọi hãng); (c) huỷ được ⇒ `Cancelled` | **§3.2 #6/#8**, A4 |
| **TC-21** | Timeout & retry theo cấu hình | Unit | `CallTimeoutSeconds = 10`, `MaxRetries = 3` | **đúng** 3 lần **thử lại** (tổng 4 lời gọi, chờ 1 → 5 → 25 s — §7.3, S19); **0** retry vô hạn; **0** HttpClient mặc định 100 s | **BR-013**, **NFR-009** |
| **TC-22** | Không có secret trong repo | Unit (quét) | grep token/key/secret của hãng | **0** match ngoài placeholder rỗng | **BR-015**, NFR-006 |
| **TC-23** | Không hard-code endpoint/mã dịch vụ | Unit (grep) | quét mã nguồn | **0** literal URL/`ServiceId` | **BR-011**, NFR-010 |
| **TC-24** | Job rỗng ⇒ không ngập log | **Integration** | để hệ thống rỗng 1 nhịp job | **< 10** dòng log | NFR-011, `XC-005` BR-XC-005-004 |
| **TC-25** | `[Authorize]` **cấp class** cho mọi app service | Unit (reflection) | quét assembly ShippingHub | **100 %** có `[Authorize]` ở cấp class; **0** `[AllowAnonymous]` trong `SHP-001` | ⭐ **BR-016**, `XC-004` BR-XC-004-001 |
| **TC-26** | `Shipment` tạo ra có **đủ** `ProviderTrackingCode` để `SHP-002` khớp được | **Integration** | tạo vận đơn → mô phỏng webhook của `SHP-002` | webhook khớp được vận đơn theo `(TenantId, ProviderCode, ProviderTrackingCode)` | §7.2, ADR-09 |
| **TC-27** | Cách ly tenant | **Integration** | tenant A tạo vận đơn cho đơn **của B** | **không** chạm dữ liệu B | **NFR-007**, BR-011 |
| **TC-28** | Không giành được khoá: HTTP ⇒ **NÉM**, job ⇒ **bỏ qua có log** | Unit | 2 chế độ | HTTP: `eCommerce:Lock:0001`; job: **0** ném + log + `lock_skipped_total{module="shipping"}` | **BR-017**, `XC-003` BR-010/D10 |
| **TC-29** | Metric nằm trong bảng đăng ký + không nhãn cardinality cao | Unit | so với `eCommerceMetricNames.All` và `eCommerceMetricTags.Forbidden` | **0** metric ngoài bảng; **0** nhãn cấm; mọi tên mới có trong `eCommerceMetricNames.All` | **BR-018**, **BR-019**, NFR-008 |
| **TC-30** | Ghi dữ liệu **đã che** PII | Unit | response hãng chứa số điện thoại/số tài khoản | `FailureMessage` đã che; **0** log payload thô | **BR-012** |
| **TC-31** | Cùng `(tenant, provider, ClientOrderCode)` **khác** `RequestPayloadHash` | **Integration** | 2 request khác nội dung, cùng mã | `eCommerce:Messaging:0001` (`MessagingErrorCodes.PayloadConflict`, `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/MessagingErrorCodes.cs:14`; `0002` là `DangXuLy`) — **cấm** ghi đè | **BR-017**, `XC-002` E1 |
| **TC-32** | UNIQUE index **chặn ở tầng DB**, **cả** `TenantId = NULL` **và** `TenantId` khác `NULL` — ✅ integration (`test/eCommerce.IntegrationTests/PostgreSqlShippingHubSchemaTests.cs`; ca khác `NULL` thêm ở `W20-2h` đợt 2) | **Integration** | chèn thẳng 2 `Shipment` cùng `(ProviderCode, ClientOrderCode)` bằng SQL thô, mỗi trường hợp tenant một lần | **DB chặn** (`23505`) ở cả hai trường hợp — ca `NULL` là cấu hình production | ⭐ **BR-003** (hàng rào DB — `XC-003` D2) |
| **TC-33** | Mọi lời gọi hãng đi qua `IShippingCarrierProvider` | Unit (quét) | quét `ShippingHub.Application` + job tìm `HttpClient`/`IHttpClientFactory` ngoài lớp provider | **0** chỗ gọi HTTP trực tiếp từ app service/controller/job; test **đỏ** nếu có | **BR-SHP-001-001**, ADR-01 |
| **TC-34** | Mã địa chỉ hãng chỉ qua cửa của `Address.Application.Contracts` (`D-89`/`D-110`) | Unit | (a) quét: **0** truy vấn `AddrCarrierMappings`/repository ánh xạ trong `ShippingHub`; (b) resolver giả ném "> 1 ánh xạ `DaXacMinh` cùng đích" | (a) **0** match; (b) `eCommerce:Shipping:0102`, **0** lời gọi hãng, không chọn mã nào | **BR-SHP-001-020**, E2, `D-89` |
| **TC-35** | Trạng thái hấp thụ không đổi được | Unit | `Cancelled`/`SubmitFailed` (đã vượt trần) → `BeginSubmit`/`ApplyCarrierSuccess`; `Created` → sang trạng thái khác ngoài huỷ theo A4 | `BusinessException` `eCommerce:Shipping:0105`; trạng thái **không đổi** | **BR-SHP-001-006**, §3.2 #7 |
| **TC-36** | `CreateShipmentDto`/`EstimateOrderShippingFeeDto` (theo đơn) **không** nhận địa chỉ/người nhận/COD (`D-108`) — `EstimateCartShippingFeeDto` (giỏ) **không** nằm trong ca quét | Unit (reflection) | quét thuộc tính hai DTO | **0** thuộc tính tên `Recipient*`, `Address*`, `*Code` địa chỉ (tỉnh/huyện/xã), `OurAdministrativeUnitId`; riêng `CreateShipmentDto` còn **0** thuộc tính `Cod*`/`Currency`/`Items`; test **đỏ** nếu có | ⭐ **BR-SHP-001-021**, `D-108` |
| **TC-37** | Địa chỉ gửi hãng lấy từ snapshot đơn qua hợp đồng Sales | Unit | hợp đồng Sales **giả** trả snapshot X; resolver giả trả mã hãng | `CarrierCreateShipmentRequest.ToAddress` khớp X (tên, SĐT, địa chỉ) + mã hãng; `ShpShipments` lưu bản sao X | **BR-SHP-001-021**, `D-108` (6), `D-77` |
| **TC-38** | Đơn thiếu snapshot ⇒ NÉM trước Pha 1 | Unit | hợp đồng Sales giả trả đơn **không** snapshot (và biến thể thiếu tên/SĐT/cấp xã); thêm ca `Order.CodAmount = null` (Q18) | `BusinessException` mã `DonChuaCoDiaChiGiao`; ca COD `null` ⇒ `DonChuaChotCod` (`0109`, khác với `CodAmount = 0` — tạo bình thường); **0** `Shipment`; **0** lời gọi provider; **0** lời gọi `ResolveCarrierAddressCodeAsync` | ⭐ **BR-SHP-001-021**, E10, `D-108` (5), Q18 (`D-114`) |
| **TC-39** | ShippingHub không phụ thuộc Sales ngoài `Application.Contracts` | Unit (quét) | quét `using`/`ProjectReference` của 4 project ShippingHub | **0** `using eCommerce.Sales` ngoài `eCommerce.Sales.Application.Contracts`; **0** tham chiếu `Sales.Domain`/`Sales.EntityFrameworkCore`; test **đỏ** nếu có | **BR-SHP-001-021**, `D-108` (2) |
| **TC-40** | Tạo lại sau `Cancelled` ⇒ `Generation` mới, mã khác (`D-109`) | Unit | `Shipment` generation 1 ở `Cancelled`; gọi `CreateShipmentAsync` lần nữa | `Shipment` mới `Generation = 2`, `ClientOrderCode` khác, đuôi `-2`; `Shipment` cũ không đổi; mã **không** trùng mã cũ | ⭐ **BR-022**, **BR-003**, §3.2 #1 |
| **TC-41** | `TaoClientOrderCode` là hàm thuần, ASCII, ≤ 50 ký tự (`D-109`) | Unit | `generation` ∈ `{1, 2, 10, int.MaxValue}`, `orderId` bất kỳ | cùng input ⇒ cùng output; ASCII; độ dài ≤ 43 (≤ 50); adapter GHN với mã > 50 ⇒ **NÉM**, **không** cắt/băm | **BR-022** |
| **TC-42** | Hai Pha 1 đồng thời cho một đơn ⇒ đúng 1 dòng (`D-109`) | **Integration** (PostgreSQL) | 2 luồng cùng `(TenantId, OrderId)` chạy Pha 1 song song (cả `TenantId = NULL`) | **1** dòng `ShpShipments`; luồng thua nhận `23505` ⇒ xử lý như A5 (trả vận đơn hiện có), 0 lời gọi hãng thêm | ⭐ **BR-022**, A5, §8.1 #3b |
| **TC-43** | Tạo lại khi vận đơn trước chưa rõ kết quả ⇒ NÉM (`D-109`) | Unit | `Shipment` mới nhất `SubmitFailed` vượt trần có attempt `TransientFailure`; provider giả **không** tra được theo `ClientOrderCode` | `BusinessException` mã `VanDonCuChuaRoKetQua`; **0** `Shipment` mới; **0** lời gọi tạo vận đơn tới provider | ⭐ **BR-022**, §3.2 #1 (ii), §12 |
| **TC-44** | Khoá guard kèm `generation` (`D-109`) | Unit | `IIdempotencyGuard` thật/giả; attempt 1 của generation 1 đã ghi kết quả, rồi attempt 1 của generation 2 | khoá `Create:{tenantId}:{orderId}:2:1` ≠ `…:1:1` ⇒ provider **được gọi**; guard **không** trả kết quả cũ | ⭐ **BR-022**, §7.3 |
| **TC-45** | Không ghép `attemptNo` vào mã gửi hãng (`D-109`) | Unit (grep) | quét `ShippingHub` + adapter tìm chỗ ghép `attemptNo`/`SubmitAttemptCount` vào `ClientOrderCode` | **0** match; test **đỏ** nếu có | **BR-022**, **BR-003** |
| **TC-46** | ShippingHub không tham chiếu `Address.Application`/`Address.Domain` và không tra theo `ShippingAddressId` (`D-110`) | Unit (quét) | quét `using`/`ProjectReference` của 4 project ShippingHub + đường tạo vận đơn/ước tính theo đơn | **0** tham chiếu `eCommerce.Address.Application`/`.Domain` (chỉ `Address.Application.Contracts`); **0** lời gọi `IAddressDirectory.TimTheoIdAsync` ở đường theo đơn; test **đỏ** nếu có | ⭐ **BR-SHP-001-020**, `D-110` (4) |
| **TC-47** | Cửa mã ném ⇒ `0102` + `InnerErrorCode`, không gọi hãng (`D-110`) | Unit | cửa mã giả ném lần lượt `Address:0001`, `Address:0005`, `0501`, `0504`, "> 1 `DaXacMinh`" | mỗi ca: `eCommerce:Shipping:0102` + `InnerErrorCode` đúng; **0** lời gọi hãng; không chọn mã nào | **BR-SHP-001-020**, E2, `D-110` |
| **TC-48** | Tra đúng phiên bản, một lời gọi mỗi đơn vị (`D-110`) | Unit | cửa mã giả ghi lại tham số; snapshot `SchemaVersion = 2`, mã xã có ở cả V1/V2 | mỗi cấp đúng **1** lời gọi với `SchemaVersion = 2` + đúng cấp/mã snapshot; **0** lời gọi với `SchemaVersion = 1`, kể cả khi lời gọi V2 ném | **BR-SHP-001-020**, `D-110` (2)(3) |
| **TC-49** | Index `ProviderTrackingCode` là partial — không chặn nhầm `Shipment` chưa có mã — ✅ integration (`test/eCommerce.IntegrationTests/PostgreSqlShippingHubSchemaTests.cs`; ca `TenantId` khác `NULL` thêm ở `W20-2h` đợt 2) | **Integration** (PostgreSQL) | `TenantId = NULL`; 2 đơn **khác nhau**, cùng hãng, cùng ở `Draft` (`ProviderTrackingCode = NULL`); rồi 2 `Shipment` cùng `(ProviderCode, ProviderTrackingCode)` khác rỗng | hai `Draft` **đều chèn được** (0 `23505`); cặp cùng mã vận đơn khác rỗng ⇒ `23505` | ⭐ **BR-SHP-001-003**, **BR-SHP-001-004**, §5.2 index, review #2 |
| **TC-50** | Huỷ `Created` thành công không dính `23505` ở nhật ký (A4) | **Integration** (PostgreSQL) | `Shipment` `Created` (có dòng attempt `Created`, `AttemptNo = 1`); provider giả xác nhận huỷ | `Status = Cancelled`; đúng **1** dòng `Result = Cancelled` với `AttemptNo = 0`; dòng `Created` không đổi; **0** lỗi DB; `ShipmentCancelledEto` có trong outbox cùng transaction | ⭐ **BR-SHP-001-005**, **BR-SHP-001-006**, A4, §5.2 `AttemptNo` |
| **TC-51** | Không huỷ được `Submitting`, không tạo lại mù | Unit | `Shipment` ở `Submitting`; gọi `CancelShipmentAsync`; rồi gọi `CreateShipmentAsync` cùng đơn | huỷ: `BusinessException` `eCommerce:Shipping:0105`, trạng thái **không đổi**, **0** lời gọi huỷ tới provider; tạo: trả vận đơn hiện có (A5), **0** `Shipment` mới, **0** lời gọi tạo | ⭐ **BR-SHP-001-005**, **BR-SHP-001-003**, **BR-SHP-001-022**, §3.2 #6 |
| **TC-52** | COD gửi hãng = COD của đơn từ hợp đồng Sales | Unit | hợp đồng Sales **giả** trả `CodAmount = 250000` + dòng hàng X; `CreateShipmentDto` chỉ có `note` | `CarrierCreateShipmentRequest.CodAmountMinorUnits` ứng với `250000`, `Items` khớp X; `ShpShipments.CodAmount = 250000`; không có đường nhận COD từ client | ⭐ **BR-SHP-001-021**, **BR-SHP-001-014**, `D-108` (2) |
| **TC-53** | Danh sách đóng interface vận đơn + neo method (`D-116` Q7b, làm rõ `D-118`) | Unit (quét/reflection) | Quét assembly `eCommerce.ShippingHub.Application.Contracts` và class `ShipmentAppService`. Danh sách đóng là **một hằng mảng** trong test, mỗi phần tử có chú thích trích `D-xx` (`IShipmentCodAppService` ⇒ `D-118`), dùng chung với `TC-19` | (a) Tập interface kế thừa `IApplicationService` có tên chứa `Shipment` **⊆** danh sách đóng {`IShipmentAppService`, `IShipmentCodAppService` (`SHP-003` §6.1)} **và chứa** `IShipmentAppService`; (b) mỗi tên `CreateShipmentAsync`, `CancelShipmentAsync`, `EstimateOrderFeeAsync`, `EstimateCartFeeAsync` được khai **đúng 1** lần trên toàn bộ interface `IApplicationService` của assembly, và lần đó nằm trên `IShipmentAppService`; (c) `[UnitOfWork(isTransactional: false)]` có trên `CreateShipmentAsync`/`CancelShipmentAsync` và **không** có ở cấp class. Đỏ khi: thêm interface thứ ba tên chứa `Shipment` mà danh sách chưa được một dòng `D-xx` mở rộng; khai một method vận đơn ở interface khác; đặt attribute ở class. (Dùng "⊆ + chứa", không "=", để xanh ngay ở WP code `SHP-001` khi `IShipmentCodAppService` chưa tồn tại; `GetAsync`/`GetListAsync`/`GetDiscrepanciesAsync` không vào neo (b) vì `SHP-003` §6.1 cũng khai chúng trên interface COD.) Ca kiểm của QA: một interface giả thứ ba tên chứa `Shipment` ⇒ đỏ; một interface giả tên khác khai `CreateShipmentAsync` ⇒ đỏ | ⭐ **BR-SHP-001-002**, **BR-SHP-001-014**, **BR-SHP-001-016**, ADR-07, ADR-09, §6.1 |
| **TC-54** | Làm tròn cân nặng `Σ` một lần, `decimal`, có kiểm tràn (`D-116`, Q5b) | Unit | hàm thuần `ShippingHub.Domain`: (a) `Σ = 1250,5 g`; (b) `Σ = 1250,000 g`; (c) 3 dòng × (1 g × 0,333); (d) `Σ > int.MaxValue`; (e) `Order.WeightGram = 700`; biên D-518: (f) `Order.WeightGram = 0` + dòng `3 × 100 g`; (g) `Order.WeightGram = -1` (kể cả có dòng hợp lệ); (h) dòng `5 × 0 g` + `2 × 100 g`; (i) mọi dòng `0 g` | (a) `1251`; (b) `1250`; (c) `1` (chứng minh làm tròn **một** lần trên tổng — làm tròn từng dòng cho `3`); (d) NÉM `eCommerce:Shipping:0112`, 0 `Shipment`; (e) dùng nguyên `700`; (f) tính `Σ` ⇒ `300`; (g) NÉM `0110` (không rơi xuống `Σ`); (h) `200` (SKU `0 g` hợp lệ khi tổng > 0); (i) NÉM `0110`; **0** `double` trong hàm. ✅ `test/eCommerce.Tests/ShippingHub/ShippingHubHamThuanTests.cs:181-265` | ⭐ **BR-SHP-001-023**, Q5b |
| **TC-55** | Setting TTL mặc định và biên (`D-116`, Q9) | Unit | đọc `ShippingHub.FeeEstimateCacheTtlSeconds` khi chưa cấu hình; rồi đặt `0`; rồi đặt `-5`; provider giả đếm lời gọi `GetFeeAsync` | mặc định đọc ra `300`; TTL `0` ⇒ mỗi lời gọi ước tính tới provider (2 lời gọi ⇒ 2 lần); TTL `-5` ⇒ như `0` + log `Warning` | ⭐ **BR-SHP-001-024**, Q9 |
| **TC-56** | Khoá cache có `TenantId` + `ProviderCode`; chỉ cache kết quả thành công (`D-116`, Q9, `D-129`) | Unit | TTL `300`, provider giả đếm `GetFeeAsync`. (a) tenant A rồi tenant B cùng tuyến + cùng `TotalWeightGrams` + cùng `ProviderCode`; sau đó tenant A lần 2. (b) cùng tenant + cùng request, `ProviderCode` `ghn` rồi `ghtk` (hai provider giả). (c) cùng tenant + cùng request: lần 1 provider trả `Success = false` (`Transient` + `eCommerce:Shipping:0113`, `D-512`), lần 2 trả `Success = true`, lần 3 gọi lại | (a) **2** lời gọi (A, B) — lần A thứ hai trúng cache; kết quả của A **không** trả cho B. (b) **2** lời gọi (mỗi hãng 1). (c) lần 1 + lần 2 đều tới provider (**2** lời gọi — kết quả lỗi **không** vào cache), lần 3 trúng cache (vẫn **2**) | ⭐ **BR-SHP-001-024**, **BR-SHP-001-025**, NFR-007 |
| **TC-57** | `CreateShipmentAsync` không đọc cache phí (`D-116`, Q9) | Unit | TTL `300`; `EstimateOrderFeeAsync` thành công (đã vào cache); rồi `CreateShipmentAsync` cùng tuyến + cân | provider giả nhận lời gọi tạo vận đơn bình thường; `ShippingFee` ghi = phí hãng báo ở lời gọi tạo, **không** lấy từ cache; **0** truy cập cache trong đường tạo | ⭐ **BR-SHP-001-024**, **BR-SHP-001-009**, ADR-04 |
| **TC-58** | Khoá cache không va chạm, `null` ≠ rỗng ≠ `0` (docreview #45) | Unit (hàm thuần + provider giả) | Cùng tenant, hãng, tuyến, dịch vụ, TTL `300`: (a) (`TotalWeightGrams = 1250`, `CodAmountMinorUnits = 250000`) rồi (`12502`, `50000`); (b) (`1250`, COD `null`) rồi (`125`, COD `0`); (c) hàm lập khoá gọi trực tiếp với `TenantId = null` vs `TenantId` có giá trị, và `CurrencyCode` `"VND"` vs `"VN"` + `ProviderServiceId` `"D"` | (a), (b): hai khoá **khác nhau**, provider giả bị gọi **2** lần mỗi cặp; (c) mọi cặp khác khoá; cùng input ⇒ cùng khoá (thuần), khoá có tiền tố `shipping:fee-estimate:v1:` + 64 ký tự hex; quét mã nguồn hàm lập khoá **0** `string.Concat`/`string.Join` trần trên các trường | ⭐ **BR-SHP-001-024** |
| **TC-59** | `CarrierFeeResult` cùng khuôn lỗi + bất biến (`D-129` (1)(2)) | Unit (reflection + factory) | (a) quét `CarrierFeeResult`, `CarrierCreateShipmentResult`, `CarrierCancelResult`; (b) dựng `Success = true` với `Fee = null`, với `Fee = -1`, với `FailureKind ≠ None`, với `FailureCode` khác null; dựng `Success = false` với `Fee` ≠ null, với `FailureCode` rỗng, với `FailureKind = None` | (a) cả ba có `Success` (`bool`), `FailureKind` (`CarrierFailureKind`), `FailureCode`, `FailureMessage` (`string?`); `CarrierFeeResult` **không** có `IsEstimate`/`FailureReason`; `CarrierFailureKind` vẫn đúng 4 giá trị. (b) mỗi ca **NÉM**; ca hợp lệ (`true`, `38500`, `VND`) dựng được | ⭐ **BR-SHP-001-025** |
| **TC-60** | GHN `GetFeeAsync` lỗi tạm thời ⇒ kết quả mềm, app đi đường §7.3 (`D-129` (3)) | Unit | HTTP giả của GHN trả `503`, rồi timeout; gọi `EstimateOrderFeeAsync` | adapter trả `Success = false`, `FailureKind = Transient`, `FailureCode = eCommerce:Shipping:0113` (`D-512`), `Fee = null`, `FailureMessage` đã che, **không** ném; app trả `ShippingFeeEstimateDto` có `IsEstimate = true` + `FailureReason = eCommerce:Shipping:0113` (**không** chứa văn bản response của hãng); **0** `BusinessException`; cache rỗng sau lời gọi. Biến thể tạo vận đơn: HTTP giả `503` ⇒ attempt `TransientFailure (2)` + `FailureCode = 0113`, **không** `0103` | ⭐ **BR-SHP-001-025**, **BR-SHP-001-026**, §7.3, `D-512` |
| **TC-61** | Pha 3: `Business`/`Configuration` ⇒ `Rejected` + giữ mã adapter (`D-130` (i)(ii)) | Unit | provider giả trả lần lượt (i) `Configuration` + `0101`; (ii) `Business` + một hằng thật khác `0101`/`0102` — `0106` (D-518: `0401` chưa có hằng; đổi về `0401` khi `SHP-004` khai hằng); (iii) `Business` + `0102`; (iv) `Business` + `0102` **kèm** mã vận đơn `GHN1` (mâu thuẫn — S18) | (i)–(iii): `Status = SubmitFailed`; đúng 1 attempt `Result = Rejected` + `FailureCode` = mã provider trả, mã vận đơn `null`; `BusinessException.Code` = cùng mã, ném **sau** khi đọc DB bằng kết nối khác thấy Pha 3 đã commit; `ShipmentCreationFailedEto` trong outbox mang `FailureCode` + `FailureKind` nguyên văn (`Configuration` ở (i)); metric `reason` = `not_configured` / `business` / `invalid_address`. (iv): **không** `Rejected` — attempt `TransientFailure` + `0103` + `EtoKind = Transient`, attempt **có** mã `GHN1`, `ShpShipments.ProviderTrackingCode = null`, **không** mở `Generation + 1` (`D-109` (4)). ✅ mức hàm thuần: `test/eCommerce.Tests/ShippingHub/ShipmentFailureMapperTests.cs:133-169` (Pha 3/outbox/metric: 🔶 `W20-2f`) | ⭐ **BR-SHP-001-026**, §3.2 #4 |
| **TC-62** | Adapter trả mã rỗng ⇒ `0103`, không kẹt `Submitting` (`D-130` (iii)) | Unit | provider giả trả `Business` + `FailureCode = null`; biến thể `FailureCode = "Khac:9999"` và `FailureCode = "eCommerce:Shipping:0999"` (đúng dải nhưng **không** thuộc tập hằng `const string` của `ShippingHubErrorCodes` — D-518) | Pha 3 vẫn ghi: `Status = SubmitFailed`, attempt `Rejected` + `FailureCode = eCommerce:Shipping:0103`; log `Error`; sau commit NÉM `0103`; **0** `Shipment` còn ở `Submitting` | ⭐ **BR-SHP-001-026** |
| **TC-63** | §3.2 #1: mọi attempt `Rejected` (kể cả mã cấu hình/xác thực) ⇒ tạo lại được (`D-130` (iv)) | Unit | `Shipment` generation 1 `SubmitFailed` vượt trần, các attempt đều `Rejected`, một dòng mang `0402`; gọi `CreateShipmentAsync` | tạo `Shipment` mới `Generation = 2`; **không** NÉM `VanDonCuChuaRoKetQua`; đối chứng: thay một attempt bằng `TransientFailure` chưa tra được ⇒ NÉM `VanDonCuChuaRoKetQua` | ⭐ **BR-SHP-001-026**, **BR-SHP-001-022**, §3.2 #1 |
| **TC-64** | Dựng request lỗi ở đường HTTP ⇒ NÉM, 0 dòng ghi; sửa xong thì A5 đi tiếp (`D-131` (i)(ii)(iii)) | Unit + Integration (PostgreSQL) | (i) cửa mã giả ném `0501` ở lần bấm đầu; (ii) sau (i), cửa mã giả trả mã ⇒ bấm lại; (iii) đơn COD `250000,5` | (i) NÉM `0102` + `InnerErrorCode = 0501`; kết nối khác đọc: `Status = Draft`, `SubmitAttemptCount = 0`, **0** dòng attempt, **0** ETO, **0** lời gọi provider. (ii) `Created`, **cùng** `Generation`/`ClientOrderCode` với (i), đúng **1** attempt. (iii) NÉM `0111`, `Draft`, **0** lời gọi provider | ⭐ **BR-SHP-001-027**, **BR-SHP-001-020**, E2, A5 |
| **TC-65** | Dựng request lỗi ở đường job ⇒ không chuyển `Submitting` (`D-131` (iv)) | Unit | `Shipment` `SubmitFailed` dưới trần; cửa mã giả ném khi job dựng lại request | `Status` vẫn `SubmitFailed`; `SubmitAttemptCount` không đổi; **0** dòng attempt mới; **0** lời gọi provider; log `Warning`; job **không** ném ra ngoài vòng lặp | ⭐ **BR-SHP-001-027**, §3.2 #5 |
| **TC-66** | Thứ tự: dựng request **trước** commit `Submitting`, một lần, cùng instance (`D-131` (v)) | Unit (spy) | spy ghi nhật ký thứ tự trên cửa mã, UoW #2 (`CompleteAsync`) và provider; một lần tạo thành công | hàm dựng chạy **đúng 1** lần (cửa mã: đúng 1 lời gọi mỗi cặp (địa chỉ, cấp) cần tra — như `TC-48`), **trước** `CompleteAsync` của UoW #2; provider nhận **cùng** instance `CarrierCreateShipmentRequest` (so tham chiếu) đã dựng; **0** lời gọi cửa mã sau commit `Submitting` | ⭐ **BR-SHP-001-027**, §4.2 |
| **TC-67** | Dải và tính duy nhất của mã lỗi `SHP-001` (`D-512` ⑥, khuôn `shp-004` TC-14) | Unit (reflection) | quét hằng `const string` của `ShippingHubErrorCodes` thuộc `SHP-001`; quét tham chiếu của assembly adapter GHN | mọi mã `SHP-001` ∈ `eCommerce:Shipping:0101`…`0199` (gồm `0113`); **0** hai hằng trùng giá trị trong toàn `ShippingHubErrorCodes`; assembly adapter GHN **0** tham chiếu mã `04xx` (vd `0404`); thêm hằng GHN `0404` hoặc hằng trùng giá trị ⇒ đỏ | ⭐ **BR-SHP-001-012**, **BR-SHP-001-025**, §6.3 |
| **TC-68** | CHECK phí + CHECK mã attempt (G3, S16 — `D-516` (1), `D-517` (2)) | Integration (Testcontainers PostgreSQL, `TenantId = NULL`) | chèn trực tiếp: (a) `ShpShipments` `Status = 0` (`Created`) `ShippingFee = NULL`; (b) `Status = 10` (`Draft`) phí `NULL`; (c) `ShpShipmentCreateAttempts` `Result = 0` `ProviderTrackingCode = NULL`; (d) `Result = 2` có mã; (e) `Result = 3` có mã / không mã | (a) `23514` `CK_ShpShipments_PhiKhiCoTrangThaiHang`; (b) LỌT; (c) `23514` `CK_ShpShipmentCreateAttempts_Created_TrackingCode`; (d) LỌT; (e) LỌT cả hai; mặc định `ShippingFee` **không** phải `0` | §5.2, **BR-SHP-001-009**, **BR-SHP-001-026** |
| **TC-69** | `StatusSource = Command (4)` do `SHP-001` ghi (G2 — `D-516` (2)) | Unit (reflection) + Integration | reflection enum `ShipmentStatusSource`; chạy Pha 1/2/3 + huỷ `Draft`; chèn `Status = 7` `StatusSource = 4` `ConfirmedAtUtc` có | `Command = 4` (số cố định, `Webhook 0`…`Pull 3` không đổi); mọi dòng `SHP-001` ghi có `StatusSource = 4`; dòng `Delivered` với `StatusSource = 4` ⇒ `23514` (CHECK BR-004 của `SHP-002`) | §5.2, **BR-SHP-001-005** |
| **TC-70** | Mã `0103` + lý do trung tính theo thao tác, server không bản địa hoá (`D-519` (1), `D-524`, `D-527`, S22) — 🔶 hai đường NÉM ✅ `W20-2f-2`; đường mềm ước tính ⬜ `qa` `W20-2g` | Unit | adapter giả trả `Business` + `0103` + lý do trung tính ở ba đường: tạo, **huỷ** (NÉM) và ước tính (`EstimateOrderFeeAsync` **và** `EstimateCartFeeAsync`, MỀM); map HTTP mã ShippingHub của Host (khối `WP-20` của `eCommerceHttpApiHostModule.cs`, đọc `AbpExceptionHttpStatusCodeOptions` sau khi cấu hình module Host) | **Tạo/huỷ (NÉM, `D-524`):** `ex.Code == "eCommerce:Shipping:0103"` (TC-67 xanh), `ex.Data` có khoá `reason` **và** `provider`, `reason` **không** chứa "tạo vận đơn"; `CarrierRejected` ⇒ HTTP `400`; huỷ bị từ chối ⇒ `Shipment` giữ `Created`. **Ước tính (MỀM, `D-527`):** không NÉM; DTO `IsEstimate = true`, `Fee = null`, `CurrencyCode = null`, `FailureReason = "eCommerce:Shipping:0103"`, `FailureMessage` đã che (không "tạo vận đơn", không SĐT), `ProviderCode = "ghn"`, HTTP `200`; **không** cache (lần gọi 2 provider giả bị gọi lại); `shipping_carrier_call_failed_total{provider="ghn",reason="business"}` +1. Đỏ khi mất map Host (ABP trả `403`), mất `WithData("reason")` ở tạo/huỷ, huỷ bị từ chối mà rời `Created`, ước tính NÉM/trả `5xx`/ghi cache lỗi | §6.3, §7.3, **BR-SHP-001-025**, **BR-SHP-001-026** |
| **TC-71** | `ShipmentDto.CanCancel` = `Shipment.CoTheHuy()`, không thay guard (`D-520`) — ⬜ `qa`/`be` `W20-2f` | Unit (hàm map + reflection + app service) | (i) hàm map entity → `ShipmentDto` duyệt bảng chân lý của các ca `Q3_CoTheHuy_*` (`test/eCommerce.Tests/ShippingHub/ShipmentStateMachineTests.cs`): mọi `Status` × `LastProviderEventAtUtc` null/có × `PendingConfirmStatus` null/có; (ii) reflection `ShipmentDto`; (iii) `Shipment` `Created` đọc `CanCancel = true`, rồi gán sự kiện hãng (`LastProviderEventAtUtc` có giá trị) trước khi gọi `CancelShipmentAsync` | (i) mọi tổ hợp `ToDto(s).CanCancel == s.CoTheHuy()` (gồm `Draft` ⇒ `true`, `Submitting` ⇒ `false`, `Created` + sự kiện ⇒ `false`); (ii) có `CanCancel` kiểu `bool`, **0** thuộc tính `LastProviderEventAtUtc`/`PendingConfirmStatus`; (iii) NÉM `eCommerce:Shipping:0105`, trạng thái không đổi, **0** lời gọi huỷ tới provider. Đỏ khi hàm map viết biểu thức riêng lệch vị từ, hoặc DTO lộ cột nội bộ | **BR-SHP-001-005**, **BR-SHP-001-006**, §3.2 #6/#8, §6.1, §10 |
| **TC-72** | Hàm dựng: cân/COD/`ToAddress` chỉ từ `Shipment` (`D-521` (1)(i)) — ⬜ `qa` `W20-2f-2` | Unit | `Shipment` có `TotalWeightGrams = 1000`, `CodAmount = 250000`; `lines` đọc lại có tổng cân `3 × 900 g` và đơn đã đổi COD | `request.TotalWeightGrams == shipment.TotalWeightGrams` (`1000`); `CodAmountMinorUnits` ứng với `Shipment.CodAmount`; `ToAddress` = snapshot trên `Shipment`; `Items` khớp `lines`. Đỏ khi hàm dựng tính lại cân/COD từ `lines` | ⭐ **BR-SHP-001-027**, **BR-SHP-001-021**, **BR-SHP-001-014**, §6.1 |
| **TC-73** | Job thử lại: `note = null`; đơn đọc lại `null` ⇒ giữ `SubmitFailed` (`D-521` (1)(ii)(iii), mở rộng `TC-65`) — ✅ `qa` `W20-2h` đợt 1 (`test/eCommerce.Tests/ShippingHub/ShippingHubLat2hTests.cs`) | Unit | (a) job dựng request cho `Shipment` `SubmitFailed` dưới trần; (b) `IOrderShippingDirectory.GetAsync` giả trả `null`; (c) giả ném | (a) `request.Note == null`; (b), (c): `Status` vẫn `SubmitFailed`, `SubmitAttemptCount` không đổi, **0** dòng attempt, **0** lời gọi provider, log `Warning`; job không ném ra ngoài vòng lặp | ⭐ **BR-SHP-001-027**, §3.2 #5 |
| **TC-74** | Pha 0: `AddressModel` DB ↔ hãng (`D-521` (6)) — ⬜ `qa` `W20-2f-2` | Unit (hàm thuần + app service) | (a) bảng chân lý `CarrierAddressModels.TuongThich` 3 × 3; (b) DB `ThreeLevel` + options `TwoLevel` gọi `CreateShipmentAsync`; (c) options `Both` + DB bất kỳ; (d) ước tính phí với cặp lệch (khi `EstimateOrderFeeAsync` có code) | (a) đúng ⇔ bằng nhau hoặc hãng `Both`; (b) NÉM `0101` có `addressModel`, **0** `Shipment`, **0** HTTP, **0** lời gọi cửa mã; (c) đi tiếp; (d) `FailureReason = eCommerce:Shipping:0101`, **không** NÉM, **0** HTTP | ⭐ **BR-SHP-001-011**, E1, §6.4, §12 |
| **TC-75** | Mô phỏng vẫn đòi `FromAddress` đủ (`D-521` (7)) — ⬜ `qa` `W20-2f-2` | Unit | `EnableLiveCalls = false`, `FromAddress.SchemaVersion = null` (biến thể thiếu `Phone`; `ThreeLevel` thiếu `DistrictCode`); fixture `FromAddress` mẫu không bí mật | NÉM `0101` ở Pha 0 có `missing = FromAddress`; **0** `Shipment`; **0** lời gọi provider; đối chứng: fixture đủ ⇒ tạo được mã `poc-…` | ⭐ **BR-SHP-001-011**, A3, §7.3 |
| **TC-76** | ETO: cột nguồn, đúng một ngoại lệ có tên, `Cancelled` không `Reason` (`D-522` (3)(i)(iii)) — ⬜ `qa` `W20-2f-2` | Unit (reflection) | quét thuộc tính `ShipmentCreatedEto`, `ShipmentCreationFailedEto`, `ShipmentCancelledEto` với bảng ánh xạ `thuộc tính → bảng.cột` trong test | mọi thuộc tính có cột ở `ShpShipments`/`ShpShipmentCreateAttempts` trừ **đúng một** ngoại lệ có tên `ShipmentCreationFailedEto.FailureKind`; `ShipmentCancelledEto` **0** thuộc tính `Reason`. Đỏ khi thêm lại `Reason` hoặc ngoại lệ thứ hai | §7.1, **BR-SHP-001-012**, `D-515` (2)(i) |
| **TC-77** | Huỷ: `CancelledAtUtc` = attempt; `Draft` 0 ETO; hãng không xác nhận ⇒ 0 ghi (`D-522` (3)(ii)(5), `D-130` (5)) — ⬜ `qa` `W20-2f-2` | Unit + Integration | (a) huỷ `Created` hãng xác nhận; (b) huỷ `Draft`; (c) huỷ `Created` mà provider giả trả `Success = false` (`Business` + `0103`; biến thể mã ngoài tập) | (a) outbox `ShipmentCancelledEto.CancelledAtUtc == OccurredAtUtc` của dòng `Result = Cancelled`; (b) `Cancelled`, **0** bản ghi outbox, **0** dòng attempt, **0** lời gọi provider; (c) `Status = Created`, **0** dòng attempt, **0** outbox, `FailureCode` không đổi, NÉM `0103` | ⭐ **BR-SHP-001-005**, **BR-SHP-001-006**, A4, §7.1, §7.3 |
| **TC-78** | Định dạng `AggregateVersion` (`D-522` (2)) — ⬜ `qa` `W20-2f-2` | Unit | `Shipment` ở vài cặp (`SubmitAttemptCount`, `Status`) gồm `Created = 0`, `Draft = 10` | `ShipmentEtoFactory.AggregateVersion(s) == $"{s.SubmitAttemptCount}:{(int)s.Status}"`; 3 ETO mang cùng giá trị | §7.1, **BR-SHP-001-005** |
| **TC-79** | `GetShipmentsInput` không sắp xếp tuỳ chọn, phân trang ổn định (`D-523` (12)) — ⬜ `qa` `W20-2f-2` | Unit (reflection) + Integration | (a) reflection `typeof(GetShipmentsInput)`; (b) 5 `Shipment` cùng `CreatedAtUtc`, đọc 3 trang `MaxResultCount = 2` | (a) **không** cài `ISortedResultRequest`, 0 thuộc tính `Sorting`; (b) thứ tự `CreatedAtUtc` ↓, `Generation` ↓, `Id` ↓, không trùng/không sót giữa các trang; `pnpm gen:api` mất `sorting` (diff có chủ đích) | §6.1, `D-523` (12) |
| **TC-80** | 4 metric SRS §13 đã đăng ký trước `dong-wp` (`D-523` (11)) — ✅ `qa` `W20-2h` đợt 1 (`test/eCommerce.Tests/ShippingHub/ShippingHubLat2hTests.cs`; điểm phát sau commit Pha 3 thêm ở integration `test/eCommerce.IntegrationTests/ShippingHubLat2hHostTests.cs`) | Unit | so 4 tên bảng metric §13 với `eCommerceMetricNames.All` và `XC-005` §5.1 | 4 tên ⊂ `All`, mỗi tên có dòng ở `XC-005` §5.1; thiếu ⇒ đỏ; ORCH kiểm tay ở `dong-wp` | **BR-SHP-001-019**, **BR-SHP-001-018**, NFR-008 |
| **TC-81** | Kiến trúc: ước tính **không** tra bảng giá (`D-526`) — ⬜ `qa` `W20-2g` | Unit (quét) | phản chiếu constructor `ShipmentFeeEstimator` | **không** tham số `IRepository<ShpShippingRate, …>`. Đỏ khi ai đó nối bảng giá vào đường ước tính trước khi công thức được chốt | ADR-04, **BR-SHP-001-009** |
| **TC-82** | Ước tính: 7 ca "hãng chưa sẵn sàng" mềm + COD null (`D-528`) — ⬜ `qa` `W20-2g` | Unit | lần lượt 7 ca §12 (không dòng `ShpCarriers`, `IsEnabled = false`, thiếu/tắt `Providers:{code}`, factory không hỗ trợ, `AddressModel` lệch, thiếu `FromAddress`, adapter `Configuration`); thêm đơn `CodAmount = null`; đối chứng: đơn không có / `0107` / `0110` | 7 ca: `200`, `Fee = null`, `FailureReason = 0101`, không cache, metric `not_configured`; ca (1)–(6) **0** lời gọi provider. COD null: request `CodAmountMinorUnits = null`, không `0109`. Đối chứng: vẫn NÉM đúng mã. Đỏ khi ca nào NÉM/`5xx` hoặc lỗi dữ liệu đơn bị nuốt | **BR-SHP-001-025**, E1, §12 |
| **TC-83** | Nhãn `reason` là tập đóng 4 giá trị (`D-529`) — ⬜ `qa` `W20-2g` | Unit | `MeterListener` trên các đường lỗi: `Transient`, `Business`, `Configuration`/7 ca mềm, NÉM `0102`/`0107` (ước tính + tạo) | `reason` ∈ `ShippingTelemetry.Reasons` = {`transient`, `business`, `not_configured`, `invalid_address`}; 0 giá trị `timeout`; `eCommerceMetrics = null` ⇒ nghiệp vụ giữ mã NÉM | **BR-SHP-001-018**, **BR-SHP-001-019** |
| **TC-84** | Audit đổi cấu hình hãng (`D-530`) — ⬜ `qa` `W20-2g` | Unit (quét) + Unit | phản chiếu `ShipmentAppService`; gọi `UpsertCarrierAsync` đổi `IsEnabled` | mọi method công khai không bắt đầu `Get` là `virtual`; `AuditLogInfo.Comments` có "trước → sau" + userId; không đổi gì ⇒ 0 comment; comment/log không chứa token/`BaseUrl` | **BR-SHP-001-015**, **BR-SHP-001-016** |
| **TC-85** | E8 ở đường job (`D-532` (ii)) — ⬜ `qa` `W20-4` | Unit | gieo `Shipment` `SubmitFailed` dưới trần có `estimatedShippingFee = 37000` (khuôn `TC73a_D521_1_…`); provider giả trả `38500`; chạy `ShipmentSubmitRetryJob` một nhịp | `Created`, `ShippingFee = 38500`, `EstimatedShippingFee = 37000`; `shipping_fee_discrepancy_total{provider="ghn"}` **+1**. Đỏ khi bỏ khối so lệch ở job (`ShipmentSubmitRetryJob.cs:417`) | **ADR-04**, **E8**, **BR-SHP-001-009** |
| **TC-86** | Khoá nợ: Pha 1 không có nguồn ước tính (`D-532` (iii)) — ⬜ `qa` `W20-4` | Unit (app service) | đơn chưa có `Shipment`; TTL cache `300` và đã có kết quả ước tính cùng đơn trong cache; gọi `CreateShipmentAsync` | `Shipment` mới có `EstimatedShippingFee = null`; metric lệch phí **+0**; **0** truy cập cache (như TC-57). Đỏ khi ai thêm nguồn ước tính vào Pha 1 mà chưa có dòng `D-xx` thay thế `D-532` | **BR-SHP-001-024**, **BR-SHP-001-009**, ADR-04 |
| **TC-87** | Pha 1 ghi ước tính từ nguồn "phí tạm tính đã hiển thị" — ⬜ **hoãn** (`D-532`, điều kiện §15.1 Q29) | Unit | nguồn (α) snapshot trên đơn qua `OrderShippingSourceDto` hoặc (β) số Web Admin đã hiển thị | `EstimatedShippingFee` = số nguồn; E8 phát ở vận đơn tạo mới. Viết khi mở lại nợ (thay TC-86) | ADR-04, **BR-SHP-001-009** |
| **TC-88** | Huỷ: khoá bận ⇒ `Lock:0001`, 0 lời gọi hãng (`D-532` #3 (a)) — ⬜ `qa` `W20-4` | Unit | `Shipment` `Created` huỷ được; giữ sẵn khoá `ShipmentCreate(TenantId, OrderId)` (hoặc lock giả trả `null`); gọi `CancelShipmentAsync` | NÉM `eCommerce:Lock:0001`; provider giả **0** lời gọi huỷ; vẫn `Created`; **0** attempt; **0** outbox. Negative control đỏ → xanh (`qa`) | **BR-SHP-001-005**, **BR-SHP-001-017**, A4, E6 |
| **TC-89** | Huỷ lần 2 ⇒ `0105`, tổng 1 lời gọi hãng (`D-532` #3 (b)) — ⬜ `qa` `W20-4` | Unit | `Shipment` `Created`; huỷ lần 1 (provider giả `Ok`), rồi huỷ lần 2 cùng `shipmentId` | lần 1 `Cancelled`; lần 2 NÉM `eCommerce:Shipping:0105`; provider giả tổng **1** lời gọi huỷ; đúng **1** attempt `Cancelled` | **BR-SHP-001-005**, **BR-SHP-001-006**, **BR-SHP-001-017**, A4 |
| **TC-90** | Huỷ: hãng `Ok` nhưng commit NÉM ⇒ dấu vết đối soát (`D-532` #3 (c)) — ⬜ `qa` `W20-4` | Unit + Integration | provider giả trả `Ok` và trong callback ghi `LastProviderEventAtUtc` của `Shipment` qua UoW riêng | NÉM `0105` có `data.carrierCancelled = true`; vẫn `Created`; **0** attempt `Cancelled`; **0** `ShipmentCancelledEto` trong outbox; log `Error` thông điệp cố định có `ShipmentId`/`ProviderTrackingCode`/`CorrelationId`; **0** metric mới. Negative control đỏ → xanh (`qa`) | **BR-SHP-001-005**, **BR-SHP-001-012**, **BR-SHP-001-019**, A4, §12 |
| **TC-91** | Tên khoá huỷ = tên khoá tạo (`D-532` #3 (d)) — ⬜ `qa` `W20-4` | Unit | lock giả ghi tên khoá được xin; huỷ `Shipment` (tenant có giá trị và `TenantId = null`) | tên = `shipping:shipment-create:{tenant\|host}:{orderId}` = `ShippingHubLockKeys.ShipmentCreate(TenantId, OrderId)` (khuôn TC-73); 0 tiền tố `ecommerce:` | **BR-SHP-001-017**, ADR-08, §8.2 |
| **TC-92** | Mô phỏng chỉ khi `AllowSimulation = true` (`D-532` #4 (a)(b)(c)) — ⬜ `qa` `W20-4` | Unit (adapter) | (a) `EnableLiveCalls = false`, `AllowSimulation` mặc định; gọi `GetFeeAsync`/`CreateShipmentAsync`/`CancelShipmentAsync`, handler HTTP đếm lời gọi; (b) `AllowSimulation = true`; (c) `new ShippingHubProviderOptions()` | (a) cả 3 trả `Success = false`, `FailureKind = Configuration`, `FailureCode = 0101`, thông điệp chỉ tên khoá `EnableLiveCalls/AllowSimulation`, HTTP **0**; `ClientOrderCode` > 50 vẫn NÉM trước. (b) phí `0`, mã `poc-…`, huỷ `Ok` như cũ. (c) `AllowSimulation == false` (mở rộng ca `A3_…mac_dinh…`). Negative control (a) đỏ → xanh (`qa`) | **BR-SHP-001-011**, ADR-11, A3, E1 |
| **TC-93** | Cấu hình Host: chỉ Development bật mô phỏng (`D-532` #4 (d)) — ⬜ `qa` `W20-4` | Unit (đọc tệp) | đọc `appsettings.json` và `appsettings.Development.json` của `src/eCommerce.HttpApi.Host` (mở rộng ca `BR015_…`) | `appsettings.json` **không** có `ShippingHub:Providers:ghn:AllowSimulation = true`; `appsettings.Development.json` có `true` | **BR-SHP-001-011**, ADR-11 |
| **TC-94** | Tạo qua app service khi mô phỏng chưa cho phép ⇒ `400` `0101` (`D-532` #4 (e)) — ⬜ `qa` `W20-4` | Unit + Integration (Host) | adapter GHN thật (không giả), `EnableLiveCalls = false`, `AllowSimulation = false`; `POST` tạo vận đơn | HTTP `400`, mã `eCommerce:Shipping:0101`; **0** `Shipment` `Created`; attempt `Rejected` + `0101` (Pha 3 `Configuration`, BR-026); **0** `ShipmentCreatedEto` | **BR-SHP-001-011**, **BR-SHP-001-026**, E1 |

### 14.2 Fixture skeleton (xUnit)

```csharp
public class GhnAdapterTests
{
    // TC-03/TC-04 — fail-closed + địa chỉ: chạy được KHÔNG cần DB, KHÔNG cần hãng.
    [Fact]
    public async Task TC03_hang_chua_cau_hinh_thi_fail_closed()
    {
        var sut = TaoProvider(options: new GhnOptions { ApiToken = "", BaseUrl = "" });

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            sut.CreateShipmentAsync(TaoRequest(), CancellationToken.None));

        Assert.Equal("eCommerce:Shipping:0101", ex.Code);
    }

    // TC-07 — mã gửi hãng PHẢI ổn định qua retry cùng Shipment (D-109, XC-002 BR-XC-002-007).
    [Fact]
    public void TC07_client_order_code_on_dinh_qua_cac_lan_retry()
    {
        var orderId = Guid.Parse("…");
        var shipment = TaoShipment(orderId: orderId, generation: 1);
        var maBanDau = shipment.ClientOrderCode;

        for (var lan = 1; lan <= 3; lan++)
        {
            shipment.BeginSubmit();                            // SubmitAttemptCount = lan
            shipment.ApplyCarrierTransientFailure();           // tên gợi ý — SubmitFailed, còn dưới trần
        }

        Assert.Equal(maBanDau, shipment.ClientOrderCode);      // KHÔNG sinh mã mới, KHÔNG đổi Generation
        Assert.Equal(ShipmentCodes.TaoClientOrderCode(orderId, 1), maBanDau);
        Assert.EndsWith("-1", shipment.ClientOrderCode);       // đuôi là Generation, không phải attemptNo (3)
    }

    // TC-10 — guard trạng thái PHẢI NÉM LỖI (BR-005), KHÔNG được im lặng.
    [Fact]
    public void TC10_chuyen_trang_thai_sai_thi_nem_0105()
    {
        var shipment = TaoShipment(status: ShipmentStatus.Cancelled);

        var ex = Assert.Throws<BusinessException>(() =>
            shipment.BeginSubmit());

        Assert.Equal("eCommerce:Shipping:0105", ex.Code);
    }

    // TC-15 — lệch phí KHÔNG phải lỗi; số CHỐT là số của hãng (ADR-04). D-532: chạy QUA CreateShipmentAsync với Draft gieo sẵn ước tính
    // (Shipment không có RecordEstimate — ước tính chỉ vào qua ctor `estimatedShippingFee`; Pha 1 WP-20 truyền null).
    [Fact]
    public async Task TC15_lech_phi_thi_ghi_nhan_khong_nem_loi()
    {
        var draft = GieoDraft(estimatedShippingFee: 37000m);            // ctor Shipment(..., estimatedShippingFee: 37000m, snapshot)
        ProviderGia.PhiTraVe = 38500m;
        var truoc = DemMetric("shipping_fee_discrepancy_total", provider: "ghn");

        var dto = await _app.CreateShipmentAsync(draft.OrderId, new CreateShipmentDto());

        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.Equal(38500m, dto.ShippingFee);                          // số hãng, không sửa
        Assert.Equal(37000m, dto.EstimatedShippingFee);
        Assert.Equal(truoc + 1, DemMetric("shipping_fee_discrepancy_total", provider: "ghn"));
    }

    // Danh sách đóng (D-118) — MỘT hằng, dùng chung TC-53 và TC-19. Mở rộng chỉ khi có dòng D-xx mới.
    // Dùng TÊN (không typeof) vì IShipmentCodAppService chưa tồn tại ở WP code SHP-001.
    const string CuaDoiCod = "IShipmentCodAppService";   // D-118 — cửa đổi COD có OTP của SHP-003 §6.1 (ADR-07)
    static readonly string[] DanhSachDong =
    {
        "IShipmentAppService",      // D-116 — một cửa vận đơn (ADR-09)
        CuaDoiCod,                  // D-118
    };

    // TC-19 — 🚨 CẤM tồn tại đường đổi COD (GHN bắt buộc OTP — implementation-plan.md:199, :426).
    // Quét MỌI IApplicationService của assembly Contracts, TRỪ đúng IShipmentCodAppService (D-118).
    [Fact]
    public void TC19_khong_co_duong_doi_cod()
    {
        var tenMethod = typeof(IShipmentAppService).Assembly.GetTypes()
            .Where(t => t.IsInterface && typeof(IApplicationService).IsAssignableFrom(t))
            .Where(t => t.Name != CuaDoiCod)                        // ngoại lệ DUY NHẤT (D-118)
            .SelectMany(t => t.GetMethods())
            .Select(m => m.Name)
            .Where(n => n.Contains("Cod", StringComparison.OrdinalIgnoreCase))
            .Where(n => n.Contains("Change", StringComparison.OrdinalIgnoreCase)
                     || n.Contains("Update", StringComparison.OrdinalIgnoreCase)
                     || n.Contains("Set", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(tenMethod);   // chỉ được ĐỌC cod_amount, không được ĐỔI
    }
}
```

> ⚠️ **Giới hạn môi trường (kế thừa `XC-006` §14.5 và `SHP-002` §14.2):** máy dev **không có PostgreSQL/Docker**
> ⇒ các test đánh dấu **Integration** (TC-05, TC-09, TC-11, TC-24, TC-26, TC-27, TC-31, TC-32, TC-42, TC-49, TC-50)
> **chưa chạy được** ở môi trường hiện tại. **Phải** chạy trên **Testcontainers PostgreSQL** trước khi `SHP-001`
> được coi là xong. Các test dùng `Money` (TC-15, TC-16) chạy được: `Money` đã có (`shared/eCommerce.Kernel/Money/Money.cs:23`).

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] **95 test case** (93 phải pass + TC-01b ⬜ hoãn `D-526` + TC-87 ⬜ hoãn `D-532`; gồm TC-68 CHECK phí/mã attempt, TC-69 `StatusSource = Command`, TC-70 hai đường NÉM tạo/huỷ — mã `0103` + `400` + `data.reason`/`provider`, huỷ bị từ chối giữ `Created` (`D-519`, `D-524`) — và một đường MỀM ước tính — `200` + `failureReason = 0103` + `failureMessage` đã che, không cache (`D-527`), TC-71 `ShipmentDto.CanCancel` — `D-520`, TC-72…TC-75 hàm dựng/`AddressModel`/mô phỏng — `D-521`, TC-76…TC-78 ETO — `D-522`, TC-79…TC-80 sắp xếp/metric — `D-523`, TC-81 ước tính không tra bảng giá — `D-526`, TC-82 7 ca mềm + COD null — `D-528`, TC-83 nhãn `reason` — `D-529`, TC-84 `virtual` + audit — `D-530`, TC-15 viết lại + TC-85…TC-94 — `D-532`), phủ **hết 27 BR** và **12 NFR** (TC-67: dải `0101`–`0199`, 0 hằng trùng, adapter GHN 0 mã `04xx` — `D-512`)
- [ ] ⭐ **TC-15, TC-85, TC-86, TC-88…TC-94 pass** (`D-532`, review code #1/#3/#4): E8 chạy thật qua đường tạo + job, Pha 1 khoá nợ `null` · huỷ dưới khoá `shipment-create`, đọc lại trong khoá, nhánh "hãng đã huỷ, ghi DB thất bại" có `carrierCancelled` · mô phỏng chỉ khi `AllowSimulation = true`, mặc định ⇒ `0101`
- [ ] ⭐ **TC-58…TC-66 pass** (docreview #45, `D-129`/`D-130`/`D-131`): khoá cache không va chạm · `CarrierFeeResult` cùng khuôn lỗi + bất biến · lỗi tính phí ⇒ đường §7.3 · Pha 3 giữ `FailureCode` adapter, mã rỗng ⇒ `0103` · dựng request trước commit `Submitting`, lỗi ⇒ 0 dòng ghi
- [ ] ⭐ **TC-53…TC-57 pass** (`D-116`): danh sách đóng {`IShipmentAppService`, `IShipmentCodAppService`} + 4 method vận đơn chỉ ở `IShipmentAppService` + UoW theo method (`D-118`) · cân `Σ` làm tròn lên một lần, tràn ⇒ `0112` · TTL cache mặc định `300`, `0`/`< 0` ⇒ không cache · khoá cache có `TenantId` · `CreateShipmentAsync` không đọc cache
- [ ] ⭐ **TC-49…TC-52 pass** (doc review 19/11/2026): index `ProviderTrackingCode` partial không chặn nhầm · huỷ `Created` thành công không dính `23505` · `Submitting` không huỷ được · COD gửi hãng = COD của đơn
- [ ] ⭐ **TC-36…TC-39 pass** (`D-108`): DTO không nhận địa chỉ · địa chỉ từ snapshot đơn · đơn thiếu snapshot ⇒ NÉM trước Pha 1 · ShippingHub không phụ thuộc Sales ngoài `Application.Contracts`
- [ ] ⭐ **TC-07, TC-40…TC-45 pass** (`D-109`): mã ổn định qua retry · tạo lại ⇒ `Generation` + 1 · hàm thuần ≤ 50 ký tự · hai Pha 1 đồng thời ⇒ 1 dòng · `VanDonCuChuaRoKetQua` · khoá guard kèm `generation` · 0 chỗ ghép `attemptNo` vào mã
- [ ] ⭐ **TC-46…TC-48 pass** (`D-110`): 0 tham chiếu `Address.Application`/`.Domain` · cửa mã ném ⇒ `0102` · tra đúng phiên bản; phía `Address` do `addr-002` §14 phủ (F10)
- [ ] **Snapshot giao trên `Order` + hợp đồng đọc của Sales đã có** (`SAL-002`, `ADDR-004` F9) trước WP code `SHP-001` — trong lúc chờ, test dùng hợp đồng giả (`D-108` N2)
- [ ] ⭐ **TC-05 pass**: gọi **1.000 lần** cho cùng đơn ⇒ **đúng 1** vận đơn, **1** attempt `Created`
- [ ] ⭐ **TC-08 + TC-09 pass**: chứng minh **không** có lời gọi hãng nào nằm trong transaction — gồm UoW ngầm của app service đã tắt, chạy qua đường HTTP thật (ADR-02, BR-002)
- [ ] ⭐ **TC-19 pass**: chứng minh **0** đường đổi COD ở mọi `IApplicationService` của ShippingHub trừ `IShipmentCodAppService` của `SHP-003` (`D-118`) — vì **GHN bắt buộc OTP** (`docs/implementation-plan.md:199`, `:426`)
- [ ] ⭐ **TC-32 pass**: UNIQUE index **chặn ở tầng DB**, kể cả `TenantId = NULL` (trả lời *"bỏ lock đi, DB có chặn không?"* — `XC-003` D2)
- [ ] **TC-07 pass**: `ClientOrderCode` **ổn định** qua mọi lần retry (**0** `Guid.NewGuid()`)
- [ ] **TC-04 pass**: địa chỉ sai mô hình hãng bị chặn **trước khi** gọi hãng (ADR-06, chuẩn bị cho `SHP-004`)
- [ ] **TC-10/TC-12/TC-20 pass**: các guard **ném lỗi**, **không** im lặng
- [x] **4 metric mới** thêm vào `eCommerceMetricNames.All` + `eCommerceMetrics`; **`XC-005` §5.1 đã cập nhật**; `MetricsTests` xanh — ✅ hoàn tất: 3 counter `W20-2g`, gauge `W20-2h` (commit `cefa9c17`), đạt điều kiện trước `dong-wp` (`D-523` (11), TC-80 ✅)
- [ ] **8 permission** `eCommerce.Shipping.*` (+ permission của lệnh xác nhận thủ công và duyệt COD quá ngưỡng khi F12 thiết kế xong) đã khai trong `eCommercePermissionDefinitionProvider`; **TC-25** xanh
- [x] ✅ **Điều kiện tiên quyết đã xong**: outbox đã bật (`eCommerceEntityFrameworkCoreModule.cs:86-87`) · `Money` đã có (`Money.cs:23`) · `IIdempotencyGuard` đã có (`IdempotencyGuard.cs:27`)
- [ ] **`ResolveCarrierAddressCodeAsync` (`D-89`) và cửa mã `ResolveCarrierAddressCodeByCodeAsync` (`D-110`) đã có** (WP-15) trước khi `SHP-001` gọi; **TC-34**, **TC-46…TC-48** xanh
- [ ] **`SHP-002` §8.2 đã sửa về khoá không tiền tố** (F3; code đã thống nhất — `eCommerceHttpApiHostModule.cs:237`) — hai tài liệu `SHP-001`/`SHP-002` dùng **cùng** quy ước
- [ ] 🔴 **Tài liệu API GHN chính thức đã đọc** (base URL + payload tạo vận đơn + payload tính phí + cấu trúc địa chỉ) — **chưa có** ⇒ `SHP-001` **không** được coi là xong (§15.1 Q2)
- [ ] 🔴 **Đã xác minh hãng có chống trùng theo mã đơn phía ta** hay không (ADR-03) — **chưa có** ⇒ ghi rõ rủi ro nếu **không** có
- [ ] Mô hình địa chỉ đã chốt = **hỗ trợ cả hai** (§15.1 Q1, `D-114`); còn **cập nhật `SHP-004`** theo mô hình riêng của GHTK (`SHP-004-Q1`; `docs/implementation-plan.md:290`)
- [ ] **Xung đột allowlist `XC-004` Q1 ↔ webhook `SHP-002`** đã được xử lý (F4) — vì nó quyết định `SHP-002` có chạy được không
- [ ] Tài liệu này cập nhật khớp code (nếu code lệch ⇒ **sửa tài liệu trước** — `docs/design-doc-guidelines.md:102`)

### 14.4 Definition of Ready

- [x] ✅ Đã kiểm hiện trạng: **không** có module `ShippingHub`, **không** có entity/bảng vận đơn, **không** có permission `eCommerce.Shipping.*` (§15.2 **F1**)
- [x] ✅ Đã kiểm (18/11/2026): `Money` và `IIdempotencyGuard` **đã** có trong code; outbox **đã** bật (§15.2 **F5**)
- [x] ✅ Đã xác định **khuôn adapter**: `IPaymentProvider` + `IChannelConnector` + `ChannelConnectorFactory` là **tiền lệ thật** trong repo (ADR-01)
- [x] ✅ Đã chốt **khoá chống trùng** (`D-109`, Q14): `ClientOrderCode = TaoClientOrderCode(orderId, generation)`; khoá guard `Create:{tenantId}:{orderId}:{generation}:{attemptNo}` (ADR-03, §7.3) — `SHP-002`/`SHP-004` còn phải sửa theo (F8, F9)
- [x] ✅ **Q2 — phần thiết kế** đã chốt `D-114`: adapter GHN theo tài liệu công khai + sandbox, trường chưa xác minh để cấu hình (§6.4)
- [ ] 🔴 **Q2 — phần việc người (R3-2, chủ dự án):** tài liệu API GHN **đã đọc chính thức** + tài khoản sandbox (base URL, payload, mã dịch vụ) — **CHẶN** đóng `SHP-001` (không chặn viết adapter + cấu hình + fail-closed)
- [x] ✅ **Q3 — phần thiết kế** đã chốt `D-114`: giả định xấu nhất "hãng không chống trùng", tra theo `ClientOrderCode` trước rồi tạo (A2, §7.3)
- [ ] 🔴 **Q3 — phần việc người (R3-2):** xác minh bằng sandbox hãng có chống trùng / có API tra theo mã đơn phía ta không — ghi kết quả vào §15.3 #2/#3
- [x] ✅ **Q1** đã chốt `D-114`: hỗ trợ **cả hai** mô hình địa chỉ (`D-80`/`D-95`); mô hình riêng từng hãng ⇒ `SHP-004-Q1` — cập nhật `SHP-004` khi tới lượt. **Q12** đã chốt `D-114` (NÉM fail-closed tới khi bỏ xác minh bớt một ánh xạ); Q11 `D-108`, Q13 `D-110`, Q14 `D-109`
- [x] ✅ **Q4** đã chốt `D-114` (khoá không `ecommerce:`) — [ ] còn việc sửa `SHP-002` §8.2 cho khớp (F3)
- [x] ✅ **Q7 (dải mã lỗi)** đã chốt `D-114`: `SHP-001` = `01xx` (§6.3); **Q8** đã chốt `D-114` (mỗi PR tự thêm metric); ✅ **Q7b** đã chốt `D-116` (một `IShipmentAppService` + một `ShipmentAppService`; `TC-53`) — [ ] còn việc: `SHP-002` §6.1 + `SHP-004` §6.1 khớp (đã khai cùng interface)
- [x] ✅ **Q5** đã chốt `D-114` (nguồn cân nặng, thiếu ⇒ NÉM) · **Q5b** đã chốt `D-116` (`ceil` một lần trên tổng, tràn ⇒ `0112`; `TC-54`) — 🔶 xem lại trước release (chạm số tiền khách trả)
- [x] ✅ **Q9 (TTL cache)** đã chốt `D-116`: Setting `FeeEstimateCacheTtlSeconds` = `300`, khoá có `TenantId` + `ProviderCode` (`TC-55`…`TC-57`) — 🔶 chưa đo, `reviewBefore = release`
- [x] ✅ **Q16** đã chốt `D-114` (giữ số `SHP-002`, thêm cuối dải) — [ ] số cụ thể gán khi code và `SHP-002` §5.2 sửa (F11) trước **migration đầu**
- [x] ✅ **Q20** đã chốt `D-114` (attempt `TenantId` nullable + `NULLS NOT DISTINCT`, §5.2)
- [x] ✅ **Q15** đã chốt `D-114` (A5 gặp `Draft` đi tiếp Pha 2 dưới khoá, không thêm job)
- [x] ✅ **Q17** đã chốt `D-114` (COD lẻ ⇒ NÉM `0111`; hàm đổi ở ShippingHub) · **Q18** đã chốt `D-114` (`CodAmount = null` ⇒ NÉM `0109`)
- [x] ✅ **Q6/Q9** đã chốt `D-114` P8 (ABP Setting, mặc định đề xuất chưa đo, `reviewBefore = release`) · **Q10** đã chốt `D-114` P1/P12 (quyền theo hành động; ngưỡng COD là Setting) · **Q19** đã chốt `D-114` P6 ((b) lệnh xác nhận thủ công)
- [x] ✅ **`D-129`/`D-130`/`D-131`** đã áp (v0.5.5): `CarrierFeeResult` §6.1, ánh xạ Pha 3, dựng request trước `Submitting` (BR-025…BR-027, TC-59…TC-66) · ✅ **Q22** đã chốt `D-512` (`0113`) — [ ] còn **Q21** (job thử lại `Rejected` tất định; `D-511` chờ người — trong lúc chờ code (b), vị từ ở một chỗ)
- [ ] **F12** — viết thiết kế còn thiếu sau `D-114`: lệnh xác nhận thủ công (Q19), duyệt COD quá ngưỡng (Q10), test case tương ứng (§15.2 F12)

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng |
|---|---|---|---|---|
| **Q1** | **Mô hình địa chỉ** dùng để gửi hãng: 2 cấp (mới) · 3 cấp (cũ) · hay **cả hai**? (Module `Address` **đã có** — `modules/Address/`; mã hãng tra qua `D-89`; riêng mô hình theo từng hãng vẫn là việc của NCC.) | Kiến trúc trưởng + **người đã liên hệ GHTK** | ✅ **`Closed (D-114)`** — hỗ trợ **cả hai** (`D-80`/`D-95`) | **Đã chốt:** `SHP-001` mang cả 2 cấp và 3 cấp (ADR-06); mô hình riêng từng hãng ⇒ `SHP-004-Q1` (chặn phần địa chỉ `SHP-004`; `SHP-001`/GHN đi trước). Căn cứ: GHN đã có cờ `is_new_to_address`/`is_new_from_address`/`is_new_return_address` và `to_district_name` **required khi cờ = false** (`docs/business-modules-proposal.md:513`–`514`); GHTK **chưa xác minh** (`:546`) và quyết định `:658` là **hỗ trợ CẢ HAI**. `CarrierAddress` (ADR-06) giữ nguyên hợp đồng trung tính |
| **Q2** | 🔴 **Tài liệu API GHN chính thức**: base URL, payload **tính phí**, payload **tạo vận đơn**, mã dịch vụ, cấu trúc địa chỉ? | **Người đã liên hệ GHN** (việc gửi email **đang treo** — `docs/implementation-plan.md:321`; đăng ký sandbox **đang treo** — `:322`) | ✅ **`Closed (D-114)`** — phần thiết kế; 🔴 phần tài khoản sandbox/đọc chính thức còn **R3-2 (chủ dự án)** | **Đã chốt:** adapter GHN theo tài liệu công khai + sandbox, trường chưa xác minh để cấu hình + fail-closed (§6.4); không chặn viết adapter. Việc người (R3-2) **chặn đóng `SHP-001`**, không chặn code. Trước đó: không có tài liệu ⇒ **không** viết được `GetFeeAsync`/`CreateShipmentAsync`, **không** điền được `ShippingHub:Providers:ghn:*`. 💡 **Nguồn có bằng chứng:** GHN publish **`llms.txt` + `llms-full.txt`** (`docs/business-modules-proposal.md:559`) và `docs/implementation-plan.md:338` chốt chọn GHN **vì** có chúng |
| **Q3** | Hãng có **chống trùng theo `ClientOrderCode`** không? Có API **tra vận đơn theo mã đơn phía ta** không? | **Người đã liên hệ GHN** | ✅ **`Closed (D-114)`** — phần thiết kế; 🔴 xác minh sandbox còn **R3-2 (chủ dự án)** | **Đã chốt:** giả định xấu nhất "hãng **không** chống trùng" — tra theo `ClientOrderCode` trước rồi tạo (A2, §7.3, `D-109`); khả năng tra là cờ adapter + Setting; không có API tra ⇒ lệnh xác nhận thủ công (Q19). Phân tích trước chốt: (a) Nếu **không** chống trùng ⇒ ADR-03 mất **một** hàng rào ⇒ hàng rào còn lại **chỉ** là unique index của ta (`NULLS NOT DISTINCT`, có hiệu lực cả khi `TenantId = NULL` — §5.2). (b) Nếu **không** có API tra ⇒ **A2** phải làm **thủ công** bằng người. Ghi nhận (`D-109`): tài liệu GHN nói gửi lại `client_order_code` đã dùng thì trả `order_code` cũ (developer.ghn.vn, tra 18/11/2026) — **chưa** kiểm chứng bằng sandbox, hành vi với mã của đơn **đã huỷ** **chưa xác minh** |
| **Q4** | **Tiền tố khoá lock (F3):** `ShippingHubLockKeys` sinh khoá **không** có `ecommerce:` (khớp code — §8.2). Chỉ còn `SHP-002` §8.2 dùng dạng **có** `ecommerce:` | **Kiến trúc trưởng** (DEC) | ✅ **`Closed (D-114)`** | **Đã chốt:** tên khoá **không** có `ecommerce:` (`KeyPrefix` của host lo); `SHP-002` §8.2 do BA sửa (F3). Nếu `SHP-002` không sửa ⇒ khoá thật thành `ecommerce:ecommerce:…` (**tiền tố đôi**) ⇒ khoá không bảo vệ gì. Việc sửa ở `SHP-002` (F3) |
| **Q5 / Q5b** | **Nguồn và cách tính cân nặng:** (a) `Order.WeightGram` (`Order.cs:130`, Nhanh mặc định 500 ở tầng app) làm nguồn trước, hay (b) `Σ Product.WeightGram × Quantity` (`Product.cs:78`, `int?`; dòng cũ `ProductVariant.WeightInGrams` — `Product.cs:512`)? Nếu (b): ai cung cấp cân nặng SKU cho ShippingHub (hợp đồng Sales trả sẵn, hay interface mới ở `Catalog.Application.Contracts` — chưa có, §6.1); `null` ⇒ dùng `DefaultWeightGrams`? Làm tròn `Σ` (`decimal`) lên bậc thế nào? | Dev + Vận hành | ✅ **`Closed (D-114)`** — nguồn/`null`/thiếu; ✅ **`Closed (D-116)`** (TẠM CHỐT, DEC) — Q5b bậc làm tròn `Σ` | **Đã chốt (a):** `Order.WeightGram` trước; `null` hoặc `0` ⇒ `Σ` cân SKU × SL **qua interface Sales** (âm ⇒ NÉM `0110` — D-518 (2)) (không thêm interface `Catalog` cho ShippingHub); thiếu ⇒ **NÉM** `0110` — **không** dùng `DefaultWeightGrams`. **Q5b (`D-116`):** `Σ` tính bằng `decimal`, `decimal.Ceiling` **một lần trên tổng**, đổi `int` có kiểm tràn (⇒ `0112`); ShippingHub **không** làm tròn theo bậc hãng (bảng giá chỉ tra dòng theo `TotalWeightGrams`; bậc hãng ⬜ chưa xác minh, R3-2). `ceil` không bao giờ khai thiếu cân (sai < 1 g lên trên). Ảnh hưởng **số tiền** khách trả ⇒ xem lại trước release. Đã sửa §1 (BF1, BR-023), §5.2, §6.3, §12, §14 (TC-54) |
| **Q6** | **Timeout / retry / trần thử** có đúng đề xuất (10 s · 3 lần · backoff 1→5→25 s · trần thử 5) không? | Kiến trúc trưởng | ✅ **`Closed (D-114)`** | **Đã chốt (P8):** đúng đề xuất (10 s · 3 lần · backoff 1→5→25 s · trần thử 5) làm **ABP Setting** mặc định, chưa đo, đo lại sau pilot, `reviewBefore = release` (§6.4). Quá ngắn ⇒ `SubmitFailed` giả; quá dài ⇒ nhân viên kho chờ lâu (NFR-002) |
| **Q7 / Q7b** | **Dải mã lỗi** `eCommerce:Shipping:*`: `SHP-001` dùng `0013`–`0018` có chấp nhận không? ⚠️ Đã va chạm thật: `SHP-003` dùng `0016`–`0024` (`shp-003-…md:566-574`), `SHP-004` dùng `0012`–`0021` (`shp-004-…md:538-547`) với nghĩa khác; mã mới `DonChuaCoDiaChiGiao` (`D-108`) cũng chưa có số. Và `IShipmentAppService` **dùng chung** một class cho `SHP-001` + `SHP-002` hay tách hai? | Kiến trúc trưởng | ✅ **`Closed (D-114)`** — dải mã lỗi; ✅ **`Closed (D-116)`** (TẠM CHỐT, DEC) — Q7b `IShipmentAppService` | **Đã chốt:** chia dải trăm `SHP-001` = `01xx` · `SHP-002` = `02xx` · `SHP-003` = `03xx` · `SHP-004` = `04xx` (§6.3: `0101`–`0112`). **Q7b (`D-116`):** **một** `IShipmentAppService` + **một** `ShipmentAppService` cho `SHP-001`/`SHP-002`/`SHP-004`; `SHP-001` là chủ tệp interface (ADR-09), tài liệu kia thêm method ở bảng "phần thuộc" của mình; `partial class` được; `[UnitOfWork(isTransactional: false)]` chỉ trên method cần. Tách interface ⇒ sửa 3 tài liệu + chọn chủ `GetAsync`/`GetListAsync` = hai nguồn sự thật (`XC-003` F1/F2). Đã sửa §6.1, §14 (TC-08, TC-53). **Làm rõ `D-118`:** "một" = danh sách đóng {`IShipmentAppService`, `IShipmentCodAppService`} + 4 method vận đơn chỉ ở `IShipmentAppService` (§6.1, TC-53, TC-19). Xem lại thêm mốc **WP code đầu tiên của `SHP-001`** |
| **Q8** | **Registry metric**: `SHP-001` thêm **4** và `SHP-002` thêm **6** ⇒ tổng **22**. Gộp trong **một** PR hay hai PR? | Kiến trúc trưởng | ✅ **`Closed (D-114)`** | **Đã chốt:** không đếm cứng; mỗi PR tự thêm metric của mình (không bắt buộc gộp một PR). `MetricsTests` **không còn** đếm cứng số 12 (`test/eCommerce.Tests/Observability/MetricsTests.cs:64`) ⇒ hai PR không gây đỏ vì con số; chỉ còn rủi ro tên đăng ký/instrument lệch nhau (`:39`) |
| **Q9** | Có cần **cache** kết quả `GetFeeAsync` không? TTL bao lâu? | Kiến trúc trưởng | ✅ **`Closed (D-114)`** — có cache; ✅ **`Closed (D-116)`** (TẠM CHỐT, DEC) — TTL + khoá | **Đã chốt (P8):** **có** cache; TTL = ABP Setting `ShippingHub.FeeEstimateCacheTtlSeconds`, mặc định **`300`** (chưa đo, đo lại sau pilot, `reviewBefore = release`; `0` ⇒ không cache, `< 0` ⇒ như `0` + `Warning`). **Khoá (`D-116`):** `TenantId` + `ProviderCode` + `CarrierFeeRequest` đã chuẩn hoá (làm rõ "(tuyến, bậc cân)" — bậc cân = `TotalWeightGrams` độ rộng 1 g); chỉ cache kết quả thành công; chỉ đường ước tính đọc cache, `CreateShipmentAsync` không (BR-024). Đã sửa §6.4, §8.2 #9, §14 (TC-55…TC-57). Không cache ⇒ tốn **quota** của hãng (`docs/implementation-plan.md:322` còn treo việc đăng ký sandbox); cache quá lâu ⇒ phí **sai** |
| **Q10** | **Ai** được bấm "Tạo vận đơn" — chỉ kho, hay cả CSKH? Có cần **duyệt** khi COD vượt ngưỡng? | BA + Vận hành | ✅ **`Closed (D-114)`** | **Đã chốt (P12 + P1):** mỗi hành động một permission, mặc định theo vai sát việc (`Shipments.Create`: nhân viên kho + CSKH trưởng — §9); "người duyệt khác người tạo" là Setting **mặc định tắt**; luôn audit. Ngưỡng COD cần duyệt là **Setting theo tenant**: trống ⇒ luôn cần duyệt, dung sai 0, cờ ngoại lệ tắt; **chặn release tới khi kế toán điền** (`D-114` ⑤). Cơ chế duyệt chưa thiết kế: F12. Ảnh hưởng §9 (permission) và §10 (UI) |
| **Q11** | **Địa chỉ nhận** của vận đơn lấy từ đâu, vì `Order` không có trường địa chỉ giao (§1 tiền điều kiện)? (a) `CreateShipmentAsync` nhận `AddressId`/`OurAdministrativeUnitId` từ sổ địa chỉ `ADDR-004`/Customers · (b) Sales lưu snapshot địa chỉ giao trên đơn rồi `SHP-001` đọc qua contract Sales | BA + Kiến trúc trưởng | ✅ **Đã chốt — `D-108`** (chọn (b)) | Địa chỉ nhận = snapshot giao hàng trên đơn (Sales sở hữu) đọc qua hợp đồng `eCommerce.Sales.Application.Contracts`; `CreateShipmentDto` không nhận địa chỉ/người nhận; đơn thiếu snapshot ⇒ NÉM `DonChuaCoDiaChiGiao` trước Pha 1. Đã sửa §1, §5.2, §6.1–§6.3, §12, §14 (BR-021, TC-36…TC-39). Nợ còn lại: F7 (Q13 đã chốt `D-110`) |
| **Q12** | **Đường gỡ** khi `ResolveCarrierAddressCodeAsync` NÉM vì **> 1** ánh xạ `DaXacMinh` cùng đích (`D-89` N2: hãng còn dùng mã phường cũ — **chưa xác minh** với từng hãng): (a) vận đơn bị chặn tới khi người vận hành bỏ xác minh bớt một ánh xạ · (b) mã ưu tiên theo hãng · (c) SHP gửi kèm ĐVHC cũ qua `ADDR-003` | BA + người đã liên hệ GHN | ✅ **`Closed (D-114)`** — chọn (a) theo `D-89` | **Đã chốt (a):** NÉM fail-closed, vận đơn bị chặn tới khi người vận hành bỏ xác minh bớt một ánh xạ (E2, `0102`). `D-89` giao chủ = BA khi soạn `SHP-001`, xem lại ở WP-15; không chặn các mục khác |
| **Q13** | **Đường snapshot (mã) → mã hãng** (`D-108` N1): snapshot trên đơn mang **mã** (`SchemaVersion` + `TinhCode`/`HuyenCode`/`XaCode`) còn `ResolveCarrierAddressCodeAsync` (`D-89`) nhận Guid đơn vị. Phương án đã chọn: `Address` thêm cửa nhận khoá tự nhiên `(SchemaVersion, cấp, mã)` | BA + Kiến trúc trưởng | ✅ **`Closed (D-110)`** | `ResolveCarrierAddressCodeByCodeAsync` ở `Address.Application.Contracts`; không thêm Guid vào snapshot; SHP không tra theo `ShippingAddressId`. Đã sửa §0, §1, §6.1, §6.3, §6.5, §12, §14 (BR-020, TC-34, TC-46…TC-48). Việc phía `Address`: F10 |
| **Q14** | **Mâu thuẫn khoá chống trùng (§7.3 ↔ ADR-03/BR-003):** khoá `Create:{tenantId}:{orderId}:{attemptNo}` (`SHP-002` §7.3) đổi `ClientOrderCode` theo `attemptNo`, trái BR-003 "ổn định qua retry". Phương án đã chọn: mã = hàm thuần `(OrderId, Generation)` | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-109)`** | `"{orderId:N}-{generation}"`; cột `Generation` + UNIQUE `(TenantId, OrderId, Generation)`; `attemptNo` ra khỏi mã, khoá guard `Create:{tenantId}:{orderId}:{generation}:{attemptNo}`; mã mới `VanDonCuChuaRoKetQua`. Đã sửa ADR-03, BR-003/BR-022, §3.2 #1, §4.2, §5.2, §6.2, §6.3, §7.3, §8.1, §12, §14 (TC-07, TC-40…TC-45). Việc ở `SHP-002`/`SHP-004`: F8, F9. Q3: phần xác minh sandbox (hãng thật sự chống trùng) còn R3-2 |
| **Q15** | **`Draft` mồ côi** (chết sau Pha 1 hoặc E6): (a) A5 gặp `Draft` thì đi tiếp Pha 2 dưới khoá · (b) job quét cả `Draft` quá N phút | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-114)`** — chọn (a) | **Đã chốt (a):** A5 gặp `Draft` đi tiếp Pha 2 dưới khoá; không thêm job (§3.2 #5, §4.2 P1, A5 đã sửa). Job chỉ quét `Submitting`/`SubmitFailed` (§3.2 #5) |
| **Q16** | **Giá trị số `ShipmentStatus`** dùng chung với `SHP-002` (`SHP-002` §5.2 ghi mặc định `Created = 0`; tài liệu này ghi mặc định `Draft`): (a) giữ số hiện có của `SHP-002`, `SHP-001` thêm `Draft`/`Submitting`/`SubmitFailed` ở **cuối** (`D-17`) · (b) chốt lại cả hai | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-114)`** — chọn (a) | **Đã chốt (a):** giữ số hiện có của `SHP-002`; `Draft`/`Submitting`/`SubmitFailed` thêm ở **cuối** dải (`D-17`; §5.2 `Status`). `D-17`: đã lưu DB là không đổi được. Còn: `SHP-002` §5.2 sửa mặc định (F11), số cụ thể gán khi code, trước migration đầu |
| **Q17** | **Đổi `Money` → số nguyên VND** (`Money` không có `ToMinorUnits()`, không tự làm tròn): COD lẻ (có phần thập phân) ⇒ (a) **NÉM** (fail-closed) · (b) làm tròn theo `IRoundingPolicy` (`RoundHalfAwayFromZeroPolicy` — `RoundingPolicy.cs:25`, như tiền lệ VnPay `:113`); và hàm đặt ở Kernel hay ShippingHub | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-114)`** — chọn (a) | **Đã chốt (a):** COD lẻ ⇒ NÉM `0111`, không làm tròn; hàm đổi `decimal → long` ở ShippingHub. BR-008, ADR-05, TC-17 |
| **Q18** | **`Order.CodAmount` là `decimal?`** (`Order.cs:121`): đơn chưa chốt COD (`null`) ⇒ (a) coi `0` (không thu hộ) · (b) NÉM trước Pha 1 (mã mới) | BA `SAL-002` + Kiến trúc trưởng (DEC) | ✅ **`Closed (D-114)`** — chọn (b) | **Đã chốt (b):** `null` ⇒ NÉM `DonChuaChotCod` `0109` trước Pha 1; `null` ≠ `0` (chuyển khoản trước có COD = 0, `Order.cs:119`). BR-021, §5.2 `CodAmount` (✖ NOT NULL), TC-38 |
| **Q19** | **Gỡ `Submitting` kẹt** khi hãng không có API tra theo `ClientOrderCode` (Q3 — NCC): (a) chỉ job/A2, ngoài ra làm tay ngoài hệ thống · (b) thêm lệnh "xác nhận thủ công kết quả" (người vận hành nhập mã vận đơn tra từ cổng hãng, hoặc xác nhận không có) ghi vào nhật ký attempt | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-114)`** — chọn (b) (P6: máy gợi ý, người xác nhận) | **Đã chốt (b):** thêm lệnh "xác nhận thủ công kết quả" quyền riêng + nhật ký attempt append-only; máy chỉ gợi ý. Thiết kế chi tiết (method, permission, test): F12. §3.2 #6 (không huỷ được `Submitting`), A2, §12 |
| **Q20** | **`ShpShipmentCreateAttempts.TenantId` NOT NULL** (§5.2) trong khi `ShpShipments.TenantId` nullable và 1 tenant ⇒ `NULL`: attempt của `Shipment` có `TenantId = NULL` không chèn được. (a) cho attempt `TenantId` nullable (khớp các bảng khác) · (b) giữ NOT NULL và buộc tenant mặc định | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-114)`** — chọn (a) | **Đã chốt (a):** attempt `TenantId` nullable + unique `NULLS NOT DISTINCT` (§5.2 đã sửa). `TC-32`/`TC-49`/`TC-50` chạy với `TenantId = NULL`; index attempts §5.2 |
| **Q21** 🆕 | **Job thử lại `SubmitFailed` khi lỗi tất định** (nêu ở `D-130` quan sát + `D-131` (4)): §3.2 #5 cho job thử lại mọi `SubmitFailed` dưới trần bất kể `FailureKind` ⇒ attempt `Rejected` nghiệp vụ (`0102`/`0401`, hãng từ chối 4xx) và lỗi dựng request ở job bị thử lại tới trần, và chặn `Generation + 1` (§3.2 #1 đòi "vượt trần") trong ~`MaxSubmitAttempts` × `SubmitRetryPeriodSeconds`. (a) attempt cuối `Rejected` ⇒ job **không** nhặt, `SubmitFailed` coi như hấp thụ, §3.2 #1 cho tạo lại khi mọi attempt `Rejected` dù chưa vượt trần — suy từ attempt cuối, 0 cột/enum mới · (b) giữ như hiện tại | **Người** (đụng `D-109` (4) `ĐÃ CHỐT`) — DEC đã đề xuất `D-511` | ⬜ **Open** — chờ người duyệt `D-511` (`CHUYEN_NGUOI`) | **Khuyến nghị `D-511`: (a′)** — vị từ **duy nhất** "có ≥ 1 attempt **và mọi** attempt `Rejected`" (**không** phải "attempt cuối": `Rejected` 0 HTTP không chứng minh lần `TransientFailure` trước chưa tạo đơn ⇒ có thể hai vận đơn thật); khi đúng ⇒ job không nhặt + §3.2 #1 cho `Generation + 1` dù chưa vượt trần; lịch sử lẫn giữ (b). **Tài liệu và code GIỮ (b)** như v0.5.5 tới khi người duyệt, nhưng vị từ chọn của job (§3.2 #5) và vế "chắc chắn hãng chưa tạo" của guard §3.2 #1 mỗi thứ đặt ở **một** chỗ (hàm thuần `ShippingHub.Domain`, tên gợi ý `ShipmentAttempts.ChacChanHangChuaTao`) để đổi sang (a′) = sửa 1 vị từ + 1 vế guard + ca test. Chặn: hành vi job §3.2 #5 + guard §3.2 #1 sau khi người quyết (không chặn tài liệu, không chặn code (b)) |
| **Q22** 🆕 | **Mã lỗi của ta cho lỗi tạm thời của GHN** (5xx/timeout): `D-129` buộc `CarrierFeeResult.Success = false` có `FailureCode` khác rỗng thuộc `ShippingHubErrorCodes`, nhưng dải `01xx` (§6.3) chưa có mã "hãng không phản hồi" (GHTK có `0404` `GhtkKhongPhanHoi`, `502`). (a) thêm `0113` (tên tạm `HangKhongPhanHoi`, `502`) dùng cho `GetFeeAsync`/tạo/huỷ của GHN khi `Transient` · (b) GHN dùng chung `0404` | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-512)`** — chọn (a) | **Đã chốt (a):** `0113` `HangKhongPhanHoi` `502` (§6.3); adapter GHN dùng cho mọi `Transient`, trả kết quả mềm; app: phí ⇒ `FailureReason = 0113`, không cache; tạo ⇒ attempt `TransientFailure` + `0113`. `SHP-004` giữ `0404`; tra trạng thái GHN thuộc `SHP-002`. Đã sửa §6.3, §12, TC-56 (c), TC-60, TC-67 |
| **Q23** 🆕 | **Nghĩa của `0103` khi hãng từ chối HUỶ** (as-built `W20-2e`, S21): adapter GHN trả `Business` + `0103` cho mọi `4xx` còn lại, kể cả `CancelShipmentAsync`, trong khi mô tả `0103` (§6.3, `ShippingHubErrorCodes.cs:18`) và thông điệp là "từ chối **tạo** vận đơn". (a) mở rộng mô tả + thông điệp `0103` thành "hãng từ chối yêu cầu" (0 mã mới, đổi chuỗi thông điệp) · (b) thêm mã mới cuối dải (vd `0114` "hãng từ chối huỷ") cho huỷ · (c) giữ nguyên, chỉ ghi chú | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-519)`** — chọn (a) | **Đã chốt (a):** `0103` = "hãng từ chối yêu cầu" (tính phí / tạo / huỷ), giữ giá trị, tên hằng, HTTP `400`; thông điệp `Hãng vận chuyển từ chối yêu cầu: {reason}.` (§6.3, §7.3). 0 resource `vi`/`en` phải đổi hôm nay (đo ở `D-519`). Việc còn: BE sửa XML doc `ShippingHubErrorCodes.cs:18`; `qa` `W20-2f` dựng TC-70 |
| **Q24** 🆕 | **Kiểm `CarrierLookupResult` khi `Found`** (S20): constructor không kiểm `CurrencyCode` `^[A-Z]{3}$`, độ dài mã ≤ 64, phí bắt buộc — khác kết quả tạo vận đơn (S11/S16). (a) thêm vào bất biến của record · (b) để người dùng đầu tiên (A2/job tra) phân loại như `ShipmentFailureMapper` (S11) · (c) hoãn tới khi có adapter cài `IShippingCarrierLookup` | Kiến trúc trưởng (DEC) | ⏸ **`Deferred (D-519)`** — chọn (c) kèm ràng buộc hình dạng (b) | **Hoãn có điều kiện:** hôm nay không sửa `CarrierLookupResult`. Mở lại khi adapter đầu tiên cài `IShippingCarrierLookup` **hoặc** BA thiết kế A2 tự động ⇒ người dùng đầu tiên phân loại `Found = true` bằng **một** hàm thuần khuôn S11/`D-517` (mã rỗng/> 64 ⇒ không mã, cấm cắt; thiếu phí/phí âm/`CurrencyCode` ≠ `^[A-Z]{3}$` ⇒ fail-closed `0103`, không `Created`, không ghi phí, không `Generation + 1`), **không** nhét vào constructor (§6.1 S20, §7.3). Chủ nợ: BA `SHP-001` (A2) + `be`/`qa` lát cài lookup đầu tiên. Xem lại trước release |
| **Q25** 🆕 | **`SHP-001-Q-N237-BA2` — FE lấy điều kiện nút "Huỷ vận đơn" từ đâu** (nêu ở N237 khi áp `D-518` Q3: dòng UI §10 đòi FE xét `LastProviderEventAtUtc`/`PendingConfirmStatus` mà `ShipmentDto` không mang): (a) thêm cờ server `canCancel` = `CoTheHuy()` · (b) FE tự suy từ `Status` · (c) thêm hai trường thô vào DTO · (d) endpoint riêng `…/can-cancel` | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-520)`** — chọn (a) | **Đã chốt (a):** `ShipmentDto.CanCancel` (`bool`, JSON `canCancel`, additive) = `Shipment.CoTheHuy()` ở **một** hàm map; không lộ hai cột nội bộ; server vẫn NÉM `0105`; không gộp permission. Đã sửa §6.1, mẫu response §6.2, §10 (nút "Huỷ vận đơn"), §14 (TC-71). Việc còn: `be`/`qa` `W20-2f` (hàm map + TC-71), `fe` `W20-3` đọc `canCancel` từ `schema.d.ts` (`D-33`) |
| **Q26** 🆕 | **Tra bảng giá nội bộ trước khi gọi hãng (Basic Flow bước 1)** — công thức chưa đủ để code không đoán: (i) chọn `ShippingServiceId` nào khi hãng có nhiều dịch vụ; (ii) `FromProvinceCode`/`ToProvinceCode` là mã nội bộ hay mã hãng, lấy từ đâu (`FromAddress` options / snapshot); (iii) ưu tiên `ToProvinceCode` cụ thể hơn `null`; (iv) biên `WeightFromGrams ≤ w ≤ WeightToGrams`; (v) ngày hiệu lực theo UTC+7; (vi) nhiều dòng khớp ⇒ hành vi gì; (vii) nghĩa `ExtraFeePerKg` (vượt mốc nào, làm tròn kg hay bậc 500 g); (viii) "khi nào cần số thật"; (ix) bảng miss ⇒ rơi xuống provider | BA (SRS) → `be`/`qa`; biểu phí thật cần **người đã liên hệ GHN** (R3-2, Q2) | ⬜ **Deferred (`D-526`)** — mở lại khi đủ (a) `ba` chốt 9 điểm trên **và** (b) có biểu phí thật làm nguồn (§11 "không seed vì chưa kiểm chứng") | Basic Flow bước 1, TC-01b; as-built hiện tại = cache → provider (`SHP-001-arch.md` §5.3), bảng giá chỉ đọc/nhập/hiển thị |
| **Q27** 🆕 | **`SHP-001-Q-N243-BA1` — cột "Khối cấu hình" ở màn hãng lấy từ đâu** (as-built `W20-3`): §10 cũ đòi hiện `ConfigKey` từ `CarrierDto`, nhưng DTO không có trường này (entity có — `ShpCarrier.cs:18`). (a) giữ FE suy `ShippingHub:Providers:«providerCode»` từ quy ước §6.4, 0 đổi hợp đồng · (b) thêm `ConfigKey` (`string`, additive) vào `CarrierDto` + `pnpm gen:api`, FE đọc trường | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-531, TẠM CHỐT)`** — chọn (a) | **Đã chốt (a):** giữ `khoiCauHinhHang()` (`lib/shipping-catalog.ts:38`), `CarrierDto` không đổi, `schema.d.ts` không đổi; server tra options theo `providerCode` (`ShippingCatalogService.cs:89`), 0 chỗ đọc `ConfigKey` ngoài entity/EF/seed. Giả định khoá: `ConfigKey == ProviderCode` cho hãng seed (`ShippingCarrierDataSeedContributor.cs:53`). Việc còn: `qa` `W20-4` xUnit khoá giả định + Vitest `khoiCauHinhHang(" GHN ")` ⇒ `ShippingHub:Providers:ghn`. Đã sửa §10 |
| **Q28** 🆕 | **`SHP-001-Q-N243-BA2` — `CorrelationId` ở khối lỗi FE** (§10 "Mọi màn hình lỗi"): BFF proxy chỉ chuyển tiếp `Content-Type` (`apps/admin-web/app/api/proxy/[...path]/route.ts:34-36`), `lib/api` không đọc header phản hồi ⇒ chưa hiện được. (a) BFF chuyển tiếp header correlation của phản hồi + lớp lỗi FE đọc và hiện (lát FE dùng chung, ngoài `W20-3`) · (b) server đưa correlation vào thân lỗi ABP · (c) hoãn, chỉ dùng `correlationId` của attempt | Kiến trúc trưởng (DEC) + `fe` | ✅ **`Closed (D-531, TẠM CHỐT)`** — chọn (a) | **Đã chốt (a), làm trong `W20-3` lượt 3 (`fe`)**, không tách lát riêng: BFF chuyển tiếp đúng một header `X-Correlation-Id` (kiểm `^[A-Za-z0-9-]{1,64}$`), `ApiError.correlationId` (additive), khối lỗi 3 màn vận chuyển hiện "Mã tra cứu: {id}" khi có giá trị; không đổi thân lỗi ABP, không gộp nợ allowlist `D-246`. Host không trả header ⇒ 🔶 + nợ `be`. Đã sửa §10 "Mọi màn hình lỗi", "Trạng thái triển khai" |
| **Q29** 🆕 | **Nguồn "phí tạm tính đã hiển thị" cho Pha 1 (E8)** (review code `W20-4` #1): Pha 1 ghi `estimatedShippingFee = null` (`ShipmentAppService.cs:244`) ⇒ E8/ADR-04 không chạy ở vận đơn tạo mới. (a) đọc cache ước tính ở đường tạo · (b) nợ có chủ, mở lại khi có nguồn đúng nghĩa cột · (c) Pha 1 gọi hãng lấy ước tính | Kiến trúc trưởng (DEC) → `ba` (SRS) → `be`/`qa` | ⏸ **`Deferred (D-532)`** — chọn (b) | **Hoãn có điều kiện:** (a) trái BR-024/TC-57 và nghĩa cột §5.2; (c) vô nghĩa (cùng số Pha 2). Giữ code E8 + TC-15/TC-85; TC-86 khoá `null`. **Mở lại** khi có nguồn đi vào Pha 1: (α) snapshot ước tính trên đơn từ checkout `WEB-003`/`SAL-002` (trường nullable additive trong `OrderShippingSourceDto`, khuôn `D-514` (2)) **hoặc** (β) luồng Web Admin "ước tính trước khi tạo" truyền số đã hiển thị (§10, "Trạng thái triển khai" (b)). Khi mở: viết TC-87, thay TC-86, xét P3 #2 (so `!=` lặp 2 chỗ). Xếp WP theo `D-69`. Xem lại trước release |
| **Q30** 🆕 | **Job đồng bộ bảng giá** (ADR-08, khoá idempotency §8.1 `RateSync:…`, khoá phân tán §8.2 `ShippingHubLockKeys.RateSync`) chưa dựng ở WP-20; Setting `ShippingHub.RateSyncPeriodSeconds` (mặc định `86400`) đã khai nhưng **chưa ai đọc** (§6.4). (a) xoá khai báo · (b) giữ, ghi "đã khai, chưa có job đọc" · (c) dựng job ngay | Kiến trúc trưởng (DEC) → chủ nợ `ba` → `be` | ⏸ **`Deferred (D-535)`** — chọn (b), nợ có chủ | **0** đổi code (giữ `ShippingHubSettingNames.cs:14`, `:26`, `ShippingHubSettingDefinitionProvider`, ca `ShippingHubOptionsSettingsDiTests.cs:47`). **Mở lại** khi đủ **hai** điều kiện: (i) người xác nhận GHN có nguồn biểu phí kéo được bằng API (R3-2, ⬜ chưa xác minh — cấm suy đoán endpoint); (ii) `D-526` (3) chốt công thức tra bảng giá (Q26). Khi đó `ba` xếp WP theo `D-69`; cần hàng mới ⇒ đề xuất cho người. Không chặn release |

### 15.2 🚨 Phát hiện khi viết tài liệu này

| # | Vấn đề | Bằng chứng | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** | **Module `ShippingHub` CHƯA TỒN TẠI** trong code: không project, không entity, không `DbSet`, không permission `eCommerce.Shipping.*`. `grep` trên mọi `*.cs` cho `ShippingHub\|Shipment\|Carrier\|CodRecord` = **0** kết quả trong `src/`, `modules/`, `test/` | `eCommerce.slnx` (không có ShippingHub, đối chiếu 18/11/2026) · `modules/Sales/eCommerce.Sales.Domain/Order.cs:162` (`ShippingTotal`) · `modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:36` (`HasPrecision(18,4)`) · `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs` (không có `eCommerce.Shipping.*`) | 🟡 **Thấp** (đúng kế hoạch — đây là tài liệu **GĐ2** viết trước khi code) | ✅ **Không phải lỗi.** Ghi rõ **toàn bộ** §5 là kế hoạch GĐ2 ⇒ 10 việc "bắt buộc sửa app" ở §11 |
| **F2** | 🚨 **`ShpShipments` được định nghĩa ở HAI tài liệu** (`SHP-001` tài liệu này **và** `SHP-002` §5.2) với **cột KHÁC NHAU**: `SHP-002` §5.2 **không** có `OrderNumber`, `ClientOrderCode` (**có** — `:319`), `ShippingFeeCurrency`, `EstimatedShippingFee`, `SubmitAttemptCount`, `TotalWeightGrams`. Tài liệu này cần **4 cột** mà `SHP-002` **chưa** liệt kê | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:309`–`332` vs §5.2 tài liệu này | 🟠 **Trung bình** (hai nguồn sự thật cho **cùng một bảng** — đúng loại lỗi `XC-003` F1) | ⬜ **Chưa sửa** — **quyết định của tài liệu này (ADR-09):** `SHP-001` **là chủ sở hữu** bảng và **4 cột mới** phải được **bổ sung vào `SHP-002` §5.2** trong **cùng** PR sửa tài liệu, **trước** khi code |
| **F3** | **Chỉ còn `SHP-002` §8.2 dùng khoá có `ecommerce:`.** Code đã thống nhất "không tiền tố" (đối chiếu 19/11/2026): host thêm `KeyPrefix = "ecommerce:"`, mọi module sinh khoá không tiền tố (§8.2) — `SHP-002` §8.2 dùng `ecommerce:shipping:…` ⇒ tiền tố đôi. Chưa chạy `redis-cli MONITOR` (🔶) | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:229,237` · `modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs:46` · `src/eCommerce.Domain.Shared/eCommerceConsts.cs:817` · `modules/ChannelHub/eCommerce.ChannelHub.Domain/ChannelHubConsts.cs:19` · `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:712-724` | 🟡 **Thấp–Trung bình** (hạ từ 🔴 — phần code không còn xung đột; còn lỗi trong một tài liệu chưa code) | ⬜ **Chưa sửa** — việc ở `SHP-002` §8.2, ngoài vùng ghi của lượt này; giao BA sửa `shp-002` |
| **F4** 🆕 | 🚨 **Xung đột allowlist:** `XC-004` Q1 đã **đóng** danh sách `[AllowAnonymous]` **chỉ** gồm `/connect/*`, `/api/abp/application-configuration`, `/health-status`, Swagger dev — **KHÔNG** có webhook hãng vận chuyển. Nhưng `SHP-002` §6.2 **bắt buộc** endpoint webhook phải `[AllowAnonymous]` và *"phải khai vào allowlist của test `TC-03`"* | `docs/features/cross-cutting/XC-004-xac-thuc-phan-quyen-tenant.md:505` vs `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:522` | 🟠 **Trung bình–Cao** (nếu không sửa ⇒ test `TC-03` của `XC-004` **và** webhook của `SHP-002` **không thể cùng xanh**) | ⬜ **Chưa sửa** — cần sửa **`XC-004` Q1** (thêm webhook vận chuyển vào allowlist **kèm lý do**) hoặc ghi rõ ngoại lệ. ⚠️ `SHP-001` **không** bị ảnh hưởng trực tiếp (**0** endpoint vô danh) nhưng **phải** biết vì `SHP-002` là tài liệu kế tiếp của cùng module |
| **F5** | ✅ **Ba phụ thuộc nền ĐÃ có trong code (đối chiếu 18/11/2026):** (a) `Money`/`MoneyAllocator` (`XC-001`); (b) `IIdempotencyGuard` (`XC-002`); (c) outbox/inbox đã bật | (a) `shared/eCommerce.Kernel/Money/Money.cs:23`, `MoneyAllocator.cs:21`, `eCommerce.slnx:87` · (b) `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27` · (c) `src/eCommerce.EntityFrameworkCore/eCommerceEntityFrameworkCoreModule.cs:86-87` | 🟡 **Thấp** (không còn chặn) | ✅ `IIdempotencyGuard` và outbox dùng trực tiếp; 🔶 `Money` có nhưng không có `ToMinorUnits()`/`Money.Of` và không tự làm tròn (Q17). `ICarrierAddressResolver` (`D-89`, đường Guid) ✅ **đã có** (`CarrierAddressResolverContracts.cs:19`) nhưng ShippingHub không dùng; phụ thuộc **còn thiếu**: cửa mã `ICarrierAddressCodeDirectory` (`D-110`, ⬜ `W20-2a`) và `IOrderShippingDirectory` (`D-108`/`D-514`, ⬜ `W20-2b`) — §6.5 (S2, S10) |
| **F6** 🆕 | **`ChannelTokenManager` ghi log `Warning` + bỏ qua khi không giành được khoá, cho **mọi** ngữ cảnh** — không phân biệt job định kỳ với đường HTTP | `modules/ChannelHub/eCommerce.ChannelHub.Application/Sync/ChannelTokenManager.cs:74`–`83` (`handle is null` ⇒ `LogWarning` + `return (…, false)`) | 🟡 **Thấp–Trung bình** | ⬜ **Ngoài phạm vi `SHP-001`** (thuộc `ChannelHub`). Ghi nhận: `XC-003` D10 nói **mặc định phải NÉM LỖI** và `SkipIfBusy` **chỉ** cho job định kỳ. `SHP-001` **không** lặp lại mẫu này: đường HTTP ⇒ **NÉM** `eCommerce:Lock:0001`; job ⇒ `SkipIfBusy` + log + metric (**TC-28**) |
| **F7** 🆕 | **Nguồn địa chỉ nhận nằm ngoài `SHP-001` và đang thiếu ở hai nơi** (`D-108`): (a) `Order` chưa có snapshot giao hàng + hợp đồng đọc ở Sales; (b) `ShpShipments` (`SHP-002` §5.2) chưa có cột bản sao snapshot đã gửi hãng | (a) `ADDR-004` F9/Q6 (`docs/features/address/addr-004-so-dia-chi-khach.md:981`, `:999`) + `SAL-002`; grep `Address\|DiaChi` trong `modules/Sales/**/*.cs` = 0 (18/11/2026) · (b) `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:309-332` | 🟠 **Trung bình** (chặn code `SHP-001`: không có địa chỉ ⇒ mọi đơn NÉM `DonChuaCoDiaChiGiao`) | ⬜ **Chưa sửa** — (a) thứ tự: snapshot trên `Order` + hợp đồng đọc phải **trước** WP code `SHP-001` (`D-108` N2; đề xuất `§WP-15+`), trong lúc chờ test dùng hợp đồng giả · (b) **sửa `SHP-002` §5.2 trước** (ADR-09), cùng đợt F2 |
| **F8** 🆕 | **`SHP-002` phải sửa theo `D-109`** (ADR-09 — sửa `SHP-002` trước khi code): (a) §5.2 `ShpShipments` thêm cột `Generation` (`int` NOT NULL, CHECK `>= 1`) + UNIQUE `(TenantId, OrderId, Generation)` `NULLS NOT DISTINCT` (cùng đợt F2/F7); (b) §7.3 khoá `Create:{tenantId}:{orderId}:{attemptNo}` thay bằng trỏ về `SHP-001` §7.3 (`Create:{tenantId}:{orderId}:{generation}:{attemptNo}`; một nguồn) | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:683` (khoá hiện tại), `:309`–`:332` (§5.2) | 🟠 **Trung bình** (khoá cũ thiếu `generation` ⇒ guard trả kết quả cũ im lặng ở generation 2) | ⬜ **Chưa sửa** — ngoài vùng ghi của lượt này; giao BA sửa `shp-002` |
| **F9** 🆕 | **`SHP-004` phải ghi F-item dùng hàm `D-109`:** `ClientOrderCode` của GHTK = `TaoClientOrderCode(orderId, generation)` (không dùng `"{tenantCode}-{orderNumber}"` — có thể > 50 ký tự, hệ chưa có `tenantCode`); UNIQUE `ShpShipmentSubmissions` có `AttemptNo` đang **vô hiệu hoá** chống trùng theo mã | `docs/features/shipping/shp-004-adapter-ghtk.md:286`, `:342`, `:621`, `:635` (số dòng theo `D-109`, chưa đối chiếu lại) | 🟡 **Thấp–Trung bình** (`SHP-004` chưa tới lượt rà) | ⬜ **Chưa sửa** — sửa khi rà `SHP-004`; ngoài vùng ghi của lượt này |
| **F10** 🆕 | **`ADDR-002` phải ghi cửa mã `D-110`:** §0 (phạm vi), bảng §6.1 (hàng ⬜ `ResolveCarrierAddressCodeByCodeAsync`, WP-15, kèm lựa chọn kiểu `Level` không kéo `Address.Domain`), §14 (test phía `Address` theo `D-110` ⑥ (a)–(f): chặn tra chéo phiên bản, `Address:0001`, `0504`, đối xứng hai cửa, tenant đọc danh mục host, `DiaChiSnapshotDto` 0 thuộc tính `Guid` ngoài `AddressId`) | `docs/features/address/addr-002-dong-bo-ma-dia-chi-theo-hang-van-chuyen.md` (§0, §6.1, §14) | 🟡 **Thấp–Trung bình** (WP-15 chưa làm; `SHP-001` TC-46…TC-48 chỉ phủ phía ShippingHub) | ✅ **Đã sửa** `addr-002` v0.8 (13/12/2026, N234 — S10): §0, §6.1 (`ICarrierAddressCodeDirectory`, `Level` `int`), §14 TC-30/TC-31; code ⬜ `W20-2a` |
| **F11** 🆕 | **`SHP-002` phải sửa theo doc review 19/11/2026:** (a) §5.2 index `(TenantId, ProviderCode, ProviderTrackingCode)` đổi thành **partial** `NULLS NOT DISTINCT` `WHERE "ProviderTrackingCode" IS NOT NULL` — định nghĩa hiện tại (không partial) sẽ chặn nhầm mọi `Shipment` thứ hai chưa có mã (§5.2); (b) §5.2 `Status` ghi mặc định `Created = 0` và CHECK `Status NOT IN (3, 9)` — phải thống nhất giá trị số `ShipmentStatus` với `SHP-001` (Q16) trước khi đánh số | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:320`, `:395`, `:400` | 🟠 **Trung bình** (`D-17`: đánh số xong không đổi được; index sai ⇒ `23505` oan) | ⬜ **Chưa sửa** — ngoài vùng ghi của lượt này; giao BA sửa `shp-002` cùng đợt F2/F7/F8 |
| **F12** 🆕 | **Thiết kế còn thiếu sau khi áp `D-114`:** (a) Q19 (b): lệnh "xác nhận thủ công kết quả" của `Submitting` kẹt — method ở `IShipmentAppService`, permission riêng, dòng nhật ký attempt append-only, gợi ý của máy; (b) Q10: cơ chế duyệt COD vượt ngưỡng — Setting ngưỡng theo tenant (trống ⇒ luôn cần duyệt), permission, Setting "người duyệt khác người tạo" mặc định tắt; (c) test case tương ứng; (d) `SHP-002`/`SHP-003`/`SHP-004` đổi mã lỗi sang dải của mình (Q7) | §6.1, §9 (8 permission — sẽ thêm), §14 (67 test case — sẽ thêm); `docs/agents/phien-uy-quyen-cau-hoi.md` hàng P6/P12/P1 | 🟡 **Thấp–Trung bình** (ưu tiên thấp, trễ thì cắt trước — `D-114` P14; không đụng BR/bất biến hiện có) | ⬜ **Chưa viết** — BA viết ở lượt kế tiếp; BR "phải/không được" của hai lệnh phải kèm "cái gì đỏ" (test) khi viết |
| **F13** 🆕 | **`SHP-004` §6.1 phải bỏ hai hàng `CreateShipmentAsync`/`CancelShipmentAsync` trên `IShipmentAppService`** (docreview #47): `shp-004` khai lại hai method với DTO riêng (`CreateShipmentInput`/`CancelShipmentInput`, còn nhận `CodAmount`) — trái "một `IShipmentAppService` duy nhất thuộc `SHP-001`" (`D-116`/`D-118`) và BR-021; làm theo ở WP `SHP-004` ⇒ `TC-53` (b) "đúng 1 lần" đỏ | Lúc docreview: `shp-004` §6.1 (:473, :476). Đối chiếu 13/12/2026: `shp-004-adapter-ghtk.md:243` đã ghi "App service: **Không có** — `SHP-004` không thêm method vào `IShipmentAppService`", grep `CreateShipmentInput\|CancelShipmentInput` = 0; §6.1 + `TC-53` tài liệu này | 🟡 **Thấp** (`SHP-004` ngoài chuỗi `gd3-2` — `D-424` ④) | ✅ **Phía `shp-004` đã khớp** (:243). Giữ dòng làm hợp đồng: BA `shp-004` **không** khai lại hai method này; chọn hãng bằng `ProviderCode`/cấu hình (`IShippingCarrierProviderFactory`), **không** bằng overload; tái phạm ⇒ `TC-53` (b) đỏ |
| **F14** 🆕 | **`reason` huỷ gửi nguyên văn cho GHN** qua `CarrierCancelRequest.Reason` (bắt buộc, ≤ 500 ký tự sau `Trim` — `ShipmentAppService.cs:401-408`, `:437`): chữ tự do CSKH gõ, có thể chứa SĐT; ta **không** lưu cột, **không** log, **không** đưa vào ETO (`D-522` (3)) nhưng vẫn rời hệ thống sang hãng. GHN có nhận/lưu/hiển thị lý do huỷ không, giới hạn độ dài bao nhiêu: 🔴 **chưa xác minh** | `D-522` (3)(ii) + ghi chú P7; `modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/CarrierCancelRequest.cs:11-18`; `GhnPayloadMapper.cs` (tên trường giả định R3-2) | 🟡 **Thấp–Trung bình** (PII ra NCC; hãng có thể cắt/từ chối chuỗi dài ⇒ `0103` khi huỷ) | ⬜ **Nợ R3-2** (người đã liên hệ GHN, sandbox): xác minh trường lý do huỷ; GHN không cần ⇒ cân nhắc không gửi hoặc gửi mã lý do (`D-xx` mới). Consumer đầu tiên cần lý do huỷ ⇒ thiết kế lúc đó (mã lý do enum hoặc cột đã che PII) — additive |

### 15.3 Giả định

| # | Giả định | Nếu SAI thì sao |
|---|---|---|
| 1 | **GHN là hãng làm trước** (REST, có sandbox, publish `llms.txt`) | Nếu làm GHTK trước ⇒ 🔴 **phải** xác minh **địa chỉ 2 cấp** trước (`docs/implementation-plan.md:290`, `:338`) ⇒ `CarrierAddress` (ADR-06) **phải** sửa trước khi code |
| 2 | **Hãng chống trùng theo `ClientOrderCode`** (mã đơn phía ta) | Nếu **không** ⇒ hàng rào **duy nhất** là UNIQUE index của ta (`NULLS NOT DISTINCT` — có hiệu lực cả khi `TenantId = NULL`, §5.2) cùng khoá phân tán ⇒ 🔴 rủi ro tạo 2 vận đơn thật còn lại nằm ở ca timeout/tiến trình chết giữa lúc gọi hãng rồi gửi lại cùng mã ⇒ **phải** có đối soát chủ động (A2, Q19) |
| 3 | **Hãng có API tra vận đơn theo `ClientOrderCode`** | Nếu **không** ⇒ **A2** (xử lý `Submitting` mồ côi) **không** tự động được ⇒ **phải** có người vận hành tra cứu ⇒ cần màn hình + SLA thủ công |
| 4 | **Gọi hãng là "at-least-once" an toàn** khi idempotent theo khoá | Nếu hãng trả **429/quota** ⇒ luồng tạo vận đơn bị **chặn** giữa đường ⇒ **phải** có backoff tôn trọng quota + cảnh báo (liên quan Q9) |
| 5 | **Số hãng vận chuyển nhỏ (2–5)** ⇒ `provider` là **nhãn hữu hạn** | Nếu > 20 hãng ⇒ vẫn **ổn** (nhãn hữu hạn theo số hãng, **không** theo số vận đơn) — không cần sửa (`XC-005` NFR-XC-005-003) |
| 6 | **Một vận đơn = một lần gửi hàng**, không gộp nhiều đơn vào một vận đơn | Nếu nghiệp vụ cần **gộp đơn** (consolidation) ⇒ `ClientOrderCode` phải sinh theo **lô**, và **bảng `ShpShipmentOrders`** (nhiều-nhiều) là **bắt buộc** ⇒ §5.2 phải thiết kế lại |
| 7 | **`Product.WeightGram` là đủ** để tính phí | Nếu phải dùng **thể tích quy đổi** (volumetric weight) ⇒ cần thêm `Length/Width/Height` trên sản phẩm (`modules/Catalog/eCommerce.Catalog.Domain/Product.cs:78` hiện **chỉ** có `WeightGram`) ⇒ **phải** sửa `CAT-001` trước |
| 8 | **`Order.ShippingTotal` do `SAL-002` quản lý**, `SHP-001` **chỉ** phát ETO | Nếu `SHP-001` **tự** ghi `Order.ShippingTotal` ⇒ **vi phạm** quy ước *"module sở hữu entity của mình"* + `Order.SetTotals` là method của aggregate `Order` (`modules/Sales/eCommerce.Sales.Domain/Order.cs:252`) ⇒ **module gọi app BỊ CẤM** |
| 9 | **`EnableLiveCalls = false` + `AllowSimulation = true` ở dev** (Host `appsettings.Development.json` — `D-532`) đủ để phát triển toàn bộ luồng | Nếu dev **bắt buộc** gọi GHN thật ⇒ phải có **tài khoản sandbox** (việc đăng ký **đang treo** — `docs/implementation-plan.md:322`) và **phải** cẩn thận không tạo vận đơn thật ngoài ý muốn |
| 10 | **Audit đổi cấu hình hãng qua ABP AuditLog là đủ** (`UpsertCarrierAsync` `virtual` + `Comments` "trước → sau" + log `[SHP-AUDIT]` — `D-530`); **không** có bảng lịch sử cấu hình hãng riêng | Nếu người/kế toán cần truy vết dài hạn **ngoài** `AbpAuditLogs` ⇒ mở bảng lịch sử append-only (entity + migration additive, ghi trong `UpsertCarrierAsync`), dòng `D-yy` thay `D-530`; nợ toàn hệ thống vẫn là `D-475` (2) |

### 15.4 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.1 | 14/10/2026 | *(điền)* | Bản nháp đầu — theo **đúng cấu trúc 16 mục** của `XC-003` (§0, §0.1, §1..§15). **Chốt nguyên tắc nền:** 🚨 **gọi hãng NGOÀI transaction (3 pha)** (`ADR-02`) + **khoá chống trùng ỔN ĐỊNH** (`ADR-03`) + **GHN đổi COD cần OTP ⇒ cấm tự động hoá** (`ADR-07`/`BR-014`) + **địa chỉ trung tính** để `SHP-004` cắm vào (`ADR-06`). Lập **Data Dictionary 5 bảng** (**chưa có trong code** — **F1**) + bảng index gồm **UNIQUE `(TenantId, ProviderCode, ClientOrderCode)`** làm hàng rào DB cho `BR-003` và **UNIQUE có filter `Result = Created`** làm hàng rào thứ hai. Phát hiện **F2** (`ShpShipments` định nghĩa ở 2 tài liệu với cột khác nhau), **F3** (🚨 hai quy ước tiền tố khoá lock ⇒ **tiền tố đôi** — suy từ code, **chưa** kiểm chứng bằng `MONITOR`), **F4** (xung đột allowlist `XC-004` Q1 ↔ webhook `SHP-002`), **F5** (3 phụ thuộc nền `Money`/`IIdempotencyGuard`/outbox **chưa có**), **F6** (`ChannelTokenManager` bỏ qua khi bận cho **mọi** ngữ cảnh, khác `XC-003` D10). **12 ADR · 19 BR · 12 NFR · 32 test case · 3 sơ đồ Mermaid** |
| v0.2 | 18/11/2026 | BA (WP-14 ①, `D-71`) | Đối chiếu mô hình Nhanh: sửa thân theo `D-07`/`D-08`/`D-17`/`D-31`/`D-70`/`D-89` + hiện trạng code (Money, idempotency, outbox đã có; `Order` chuyển sang `modules/Sales`); thêm `BR-SHP-001-020`, `TC-33`…`TC-35`, `Q11`, `Q12`. **20 BR · 35 test case** |
| v0.3 | 18/11/2026 | BA (WP-14 ①, `D-108`) | Chốt Q11 theo `D-108`: địa chỉ nhận = snapshot giao trên đơn qua hợp đồng Sales; sửa §1 (tiền điều kiện, Basic Flow 1/3, E10, BR-021), §5.2 (nhóm cột snapshot), §6.1–§6.3, §12, §14 (TC-36…TC-39); thêm Q13 (`D-108` N1), Q14 (mâu thuẫn khoá chống trùng §7.3 ↔ BR-003 — chưa có `D-xx`), F7; Q7 bổ sung va chạm dải mã lỗi. **21 BR · 39 test case** |
| v0.4 | 19/11/2026 | BA (WP-14 ①, `D-109`/`D-110`) | Chốt Q14 theo `D-109` (`ClientOrderCode` = hàm thuần `(OrderId, Generation)`, cột `Generation`, khoá guard kèm `generation`, mã mới `VanDonCuChuaRoKetQua`) và Q13 theo `D-110` (cửa mã `ResolveCarrierAddressCodeByCodeAsync`); sửa ADR-03, §1 (BR-003, BR-020, BR-022 mới), §3.2 #1, §4.2, §5.2, §6.1–§6.3, §6.5, §7.3, §8.1, §12, §14 (TC-07 viết lại, TC-40…TC-48), §15; thêm F8–F10 (việc ở `SHP-002`, `SHP-004`, `ADDR-002`). **22 BR · 48 test case** |
| v0.5 | 19/11/2026 | BA (WP-14 ①, sửa theo `docs/reviews/SHP-001-docreview.md`) | 5 P1: UoW ngầm của ABP phải tắt (`[UnitOfWork(isTransactional: false)]` + `Begin(requiresNew: true)`, BR-002, §4.2, §12, TC-08/09) · index `ProviderTrackingCode` thành partial, mọi unique index có `NULLS NOT DISTINCT` (§5.2, TC-32/49) · `CreateShipmentDto` bỏ `codAmount`/`currency`/`items`, COD = `Order.CodAmount` (BR-021, §6.1/6.2, TC-52) · bỏ cạnh `Submitting → Cancelled` (§3.1, §3.2 #6, A4, TC-51) · `AttemptNo = 0` cho dòng huỷ (§5.2, TC-50). 11 P2: tách `EstimateOrderFeeAsync`/`EstimateCartFeeAsync`; `Money` 🔶 + fixture §14.2; `TC-31` → `Messaging:0001`; trường vận chuyển trên `Order` (§5.1, §7.1); F3 hạ mức; cấu hình khoá tách `LockWaitSeconds`/`ShipmentCreateLockTtlSeconds`; cập nhật `file:dòng`; thêm Q15–Q20, F11. **22 BR · 52 test case** |
| v0.5.1 | 19/11/2026 | BA (WP-14 ①, docreview vòng 2) | #28 NFR-004 đổi ngưỡng/cách đo khớp §1, §4.2 (TC-08 + TC-09) · #29 §14.4 DoR thêm Q15…Q20 (Q16, Q20 chặn migration đầu) · #34 §6.2 trỏ cửa mã `D-110` thay vì `D-89`. Không đổi số BR/test case |
| v0.5.2 | 19/11/2026 | BA (WP-14 ①, áp `D-114`) | Đóng 17 câu §15 (13 `Closed` + 4 một phần) theo quyết định đã chốt của người (`D-114`, hàng R2/R0/R1): Q1, Q4, Q6, Q8, Q9, Q10, Q12, Q15, Q16, Q17, Q18, Q19, Q20 `Closed`; Q2, Q3, Q5, Q7 `Closed` một phần (Q2/Q3 còn việc người R3-2; Q5b bậc làm tròn và Q7b `IShipmentAppService` còn `Open`). Sửa thân: mã lỗi sang dải `01xx` (`0101`–`0106`, `0107`/`0108` cho mã `D-108`/`D-109`, thêm `0109`–`0111` cho Q18/Q5/Q17), §12 (thiếu cân ⇒ NÉM, COD `null`/lẻ ⇒ NÉM), §5.2 attempt `TenantId` nullable, A2/A5/§4.2 (Q3, Q15), §6.4 (Setting Q6/Q9), §14 (mở rộng TC-01/TC-17/TC-38, không thêm TC), §14.4 DoR; thêm F12 (thiết kế còn thiếu Q19/Q10). Sửa header lệch (v0.5.1 → v0.5.2). Không đổi số BR/test case |
| v0.5.3 | 19/11/2026 | BA (WP-14 ①, áp `D-116`) | Đóng Q5b, Q7b, Q9 (TTL + khoá cache) theo `D-116`: một `IShipmentAppService`/`ShipmentAppService` (§6.1, UoW theo method) · `Σ` cân làm tròn lên **một lần** trên tổng, tràn `int` ⇒ mã mới `0112` (§1 BF1, §5.2, §6.3, §12) · Setting `FeeEstimateCacheTtlSeconds` = `300`, khoá cache có `TenantId` + `ProviderCode`, `CreateShipmentAsync` không đọc cache (§6.4, §8.2 #9). Thêm `BR-SHP-001-023`/`024`, `TC-53`…`TC-57`; sửa TC-08, §14.3, §14.4, §15.1 Q5/Q7/Q9. **24 BR · 57 test case** |
| v0.5.4 | 20/11/2026 | BA (WP-14 ①, áp `D-118`, docreview #37) | #37 (P2): `TC-53` thành danh sách đóng {`IShipmentAppService`, `IShipmentCodAppService`} + 4 method vận đơn chỉ ở `IShipmentAppService`; `TC-19` quét mọi `IApplicationService` trừ `IShipmentCodAppService` (§6.1, §14.1, mẫu §14.2, §14.3, Q7b). P3: #39 tên fixture TC-10 · #40 bỏ "TẠM CHỐT" ở Q11/Q13/Q14, sửa câu "Q3 vẫn Open" · #41 bỏ câu "đề nghị DEC đóng" (Q8, F3) · #43 khai record `CarrierFeeRequest` + quy tắc chuẩn hoá khoá cache (§6.1, §6.4, BR-024). Không đổi số BR/test case. **24 BR · 57 test case** |
| v0.5.5 | 13/12/2026 | BA (N232, W20-0 chuỗi `gd3-2`; điều kiện `D-141`/`D-424`) | P2 #45: khoá cache mã hoá tiền tố độ dài + SHA-256, `null` ≠ rỗng ≠ `0` (§6.1, BR-024, §8.2 #9, TC-58); #42 (P3) đóng: TC-56 thêm ca hai `ProviderCode` + lỗi rồi thành công. Áp `D-129` (record `CarrierFeeResult` + bất biến §6.1, §6.1 bảng method, §7.3, §12, BR-025, TC-59/60), `D-130` (ánh xạ Pha 3 giữ `FailureCode` adapter, `0103` chỉ khi mã rỗng — §1 E3, §3.2 #4, §4.1, §4.2, §5.2, §6.3, §7.1, §12 (`0103` "không có mã vận đơn" `500` → `400`), BR-026, TC-61…63) và `D-131` (dựng request dưới khoá trước commit `Submitting` — §1 BF 4b/E2, §3.2 #2/#5, §4.1, §4.2, §6.1, §12, BR-027, TC-64…66). #47: F13 (một `IShipmentAppService`; `shp-004` :243 đã khớp). Thêm Q21 (`D-130` quan sát), Q22 (mã lỗi tạm thời GHN). `SHP-004` docreview P2 #1 (`shp-004` :262 trỏ `CarrierFeeResult` "khai ở `SHP-001` §6.1") **đã đóng phía `SHP-001`**. **27 BR · 66 test case** |
| v0.5.6 | 13/12/2026 | BA (N232, W20-0; áp `D-512`, `D-511`) | Q22 `Closed (D-512)`: mã `0113` `HangKhongPhanHoi` `502` (§6.3) cho mọi `Transient` của adapter GHN; §12 (timeout/5xx, ước tính phí); TC-56 (c) và TC-60 điền `0113`; thêm TC-67 (dải `0101`–`0199`, 0 hằng trùng, adapter GHN 0 mã `04xx`). Q21 giữ `Open`, trỏ `D-511` (đề xuất (a′) "mọi attempt `Rejected`", chờ người vì đụng `D-109` (4)); tài liệu giữ (b), ghi ở §3.2 #1/#5 vị từ job + vế guard đặt một chỗ. **27 BR · 67 test case** |
| v0.5.7 | 13/12/2026 | BA (N232, W20-0; docreview vòng 2 #49, #50) | #49 (P2): "hãng `Success = true` mà không có mã vận đơn" có ánh xạ Pha 3 — `SubmitFailed` + attempt `TransientFailure (2)` + `0103`, NÉM `0103` **sau** commit (không kẹt `Submitting`, BR-027; không `Rejected` để không mở `Generation + 1` khi hãng có thể đã tạo, `D-109` (4)); khoảng trống của `D-130` (1) "`None` ⇒ §3.2 #3", không đổi mã. Sửa §1 E3, BR-026, §3.2 #3/#4, §5.2, §6.3, §12, TC-12 (mở rộng). #50 (P2): tách dòng TC-60/TC-61 dính nhau ở §14.1. Không đổi số BR/test case. **27 BR · 67 test case** |
| v0.5.8 | 13/12/2026 | BA (N234, W20-1; áp SRS-delta S1…S17 của `SHP-001-arch.md` §9.1 + cổng G1–G4/G6 — `D-514`…`D-517`) | **Sửa sau tạm duyệt, chờ DOCREV kiểm nhanh (`D-141`, `D-513` (1))**. §0 header 5 project; §1 BF Pha 0 (`0109`/`0110`/`0111`/`0112`), 4b chỉ `0102`, Pha 2 `@expected`, A1 (không tra lại; `DuplicateIgnored` chỉ khi đủ mã + phí), A2 `IShippingCarrierLookup`, E2/E3, BR-004/020/026/027; §3.2 #1/#2/#3/#4/#9; §4.2; §5.2 (`StatusSource` `Command = 4`, `PendingConfirmStatus`, phí nullable + `CK_ShpShipments_PhiKhiCoTrangThaiHang`, cột snapshot giao đặt tên, attempt `ProviderTrackingCode` + `CK_ShpShipmentCreateAttempts_Created_TrackingCode`); §6.1 (`TryGetLookup`, chú thích S11/S17), §6.2 (S14, `ShipmentCreateAttemptDto`), §6.3, §6.4 (S7, S12), §6.5 (S2, S10); §7.1 (S1, S15), §7.3 (S6); §11 (S5); §12 (S2, S3, S8, S11, S13, S14, S17); §14 TC-06 ba biến thể, TC-12 mở rộng, thêm TC-68, TC-69; ghi chú `NULLS NOT DISTINCT` cuối §5.2 đổi sang khuôn Loyalty (annotation `"Npgsql:NullsDistinct"`, `ShippingHubConsts.IndexNames`, migration EF sinh, không `migrationBuilder.Sql` — `SHP-001-arch.md` §4, decider `SHP-001-Q-N234-1` (a)). **27 BR · 69 test case** |
| v0.5.9 | 13/12/2026 | BA (N237, W20-2d; áp D-518 TẠM CHỐT + SRS-delta S18 của `SHP-001-arch.md` §9.1) | Khớp code `W20-2d`. Q1: mã lỗi hợp lệ = tập hằng `const string` của `ShippingHubErrorCodes`, ngoài tập (kể cả `0999`) ⇒ `0103` — §1 E3, BR-026, §3.2 #4, §5.2, §6.3, §12, TC-61 (ii) dùng `0106`, TC-62 thêm `0999`. Q2: biên cân nặng — BR-023, §5.2 `TotalWeightGrams`, TC-54 (f)–(i) (`reviewBefore = release`). Q3: huỷ theo vị từ `Shipment.CoTheHuy()` — §3.2 #6/#8, §5.2, §8.2 #6, §10, TC-20. Q4/S18: `Business`/`Configuration` kèm mã ⇒ `TransientFailure` + `0103`, giữ mã — BR-026, §3.2 #4, §6.3, §12, TC-61 (iv). Không đổi số BR/test case. **27 BR · 69 test case** |
| v0.5.10 | 13/12/2026 | BA (N238, W20-2e; code buộc lệch — CLAUDE.md §6) | Khớp as-built `W20-2e` (commit `2e365ec3`/`31f9759e`), SRS-delta đề xuất **S19…S21** (tiếp S18; bảng gốc ở `SHP-001-arch.md` §9.1 — arch ghi thêm). **S19** khung gọi: typed `HttpClient` tên `ghn` do Host đăng ký, không `IHttpClientFactory`, 0 gói mới; timeout từng lời gọi từ Setting `CallTimeoutSeconds`, Host không đặt `Timeout`; `MaxRetries` = số lần thử lại — §6.1, §7.3, TC-21 (làm rõ "3 lần thử lại, 4 lời gọi"). **S20** `CarrierLookupResult`: khai hình dạng + factory + bất biến `D-129`, chưa người dùng (R3-2) — §6.1. **S21** ánh xạ HTTP → kết quả adapter GHN (`401`/`403` ⇒ `0101`; `408`/`429`/`5xx`/timeout/mạng/JSON hỏng/thiếu phí ⇒ `0113`; `4xx` khác ⇒ `0103`, kể cả huỷ), kiểm cấu hình chỉ ở đường thật, `Enabled` do tầng app dùng, dấu hiệu trùng `client_order_code` là giả định R3-2 — §6.3 (`0101`/`0103`/`0113`), §7.3. Thêm Q23 (nghĩa `0103` khi huỷ), Q24 (kiểm `CarrierLookupResult` khi `Found`). 0 đổi `D-xx`. Không đổi số BR/test case. **27 BR · 69 test case** |
| v0.5.11 | 13/12/2026 | BA (N238, W20-2e; áp `D-519` TẠM CHỐT — SRS-delta **S22**) | **Q23 `Closed (D-519)`** chọn (a): `0103` = "hãng từ chối yêu cầu" (tính phí / tạo / huỷ), giữ giá trị/tên hằng/HTTP `400`, thông điệp `Hãng vận chuyển từ chối yêu cầu: {reason}.`; bỏ cảnh báo Q23 ở §6.3 và §7.3; thêm **TC-70** (thông điệp `0103` không chứa "tạo vận đơn", `qa` `W20-2f`), §14.3 70 test case. **Q24 `Deferred (D-519)`** chọn (c): ràng buộc hàm thuần phân loại `Found = true` khuôn S11/`D-517` cho người dùng đầu tiên, không vào constructor — §6.1 S20, §7.3. **27 BR · 70 test case** |
| v0.5.12 | 13/12/2026 | BA (N239, W20-2f; áp `D-520` TẠM CHỐT) | **Q25 (`SHP-001-Q-N237-BA2`) `Closed (D-520)`** chọn (a): `ShipmentDto` thêm `bool CanCancel` (JSON `canCancel`, additive) = `Shipment.CoTheHuy()` ở một hàm map cho mọi đường trả `ShipmentDto`, không lộ `LastProviderEventAtUtc`/`PendingConfirmStatus`, `CancelShipmentAsync` vẫn NÉM `0105`, không gộp permission — §6.1, mẫu response §6.2; §10 nút "Huỷ vận đơn" theo `canCancel = false`; thêm **TC-71**, §14.3 71 test case. `SHP-002` §6.1 thêm một dòng ghi chú. **27 BR · 71 test case** |
| v0.5.13 | 13/12/2026 | BA (N239, W20-2f-1; áp `D-521`/`D-522`/`D-523` TẠM CHỐT) | **`D-521`:** (1) chữ ký as-built `ShipmentRequestBuilder.BuildAsync`, cân/COD/`ToAddress` chỉ từ `Shipment`, dòng hàng chỉ dựng `Items`, job `Note = null` — §1 BF 4b, §3.2 #5, §4.2, §6.1, §12; (6) `CarrierAddressModels.TuongThich` ở Pha 0, lệch ⇒ `0101` (ước tính ⇒ `FailureReason = 0101`) — §1 BF 3/E1, §6.1, §6.3, §6.4, §12; (7) mô phỏng vẫn đòi `FromAddress` — §6.4, §7.3, §12. **`D-522`:** §7.1 định nghĩa `AggregateVersion` (truy vết, không đơn điệu), bỏ `Reason` khỏi `ShipmentCancelledEto`, `CancelledAtUtc` = `OccurredAtUtc` attempt huỷ, huỷ `Draft` 0 ETO, ngoại lệ có tên `FailureKind`; §7.3 + §12 huỷ không xác nhận ⇒ giữ `Created`, 0 ghi (tiền lệ `D-130` (5)). **`D-523`:** §6.2 bỏ `correlationId` khỏi mẫu; ADR-08, §6.4, §8.2 khoá = lease Medallion, không TTL; §13 4 metric hoãn `W20-2g`/`W20-2h` trước `dong-wp`; §6.1 `GetShipmentsInput` không `Sorting`. Thêm **F14** (`reason` huỷ gửi GHN nguyên văn — R3-2), **TC-72…TC-80**, §14.3 80 test case. **27 BR · 80 test case** |
| v0.5.14 | 13/12/2026 | BA (N240, W20-2f-2; áp `D-524` TẠM CHỐT) | **`D-524`:** §6.3 ghi chú cột "Thông điệp" = văn bản gốc `vi` cho FE map theo mã (`messages/{vi,en}.json`), server không dựng `LocalizationResource`, chỉ NÉM mã + `WithData`; **TC-70** viết lại: ba đường (ước tính phí, tạo, huỷ) ⇒ mã `0103` + HTTP `400` + `data.reason`/`provider`, `reason` không chứa "tạo vận đơn", huỷ bị từ chối giữ `Created`; §14.3 mô tả TC-70. Nghĩa `D-519` không đổi. **27 BR · 80 test case** |
| v0.5.15 | 13/12/2026 | BA (N240, W20-2f-2; áp `D-525` TẠM CHỐT) | **`D-525`:** §6.2 tiền tố route `/api/app/shipping/…` ⇒ `/api/v1/shipping/…` (theo `D-13`/`D-14`), giữ đường con + verb + permission + DTO; thêm ghi chú một bề mặt (`[RemoteService(IsEnabled = false)]` giữ), webhook hãng của `SHP-002` không đổi. Đồng bộ cùng nhánh `SHP-002` §6.2, `SHP-003` §6.2. Không đổi nghĩa BR/TC. **27 BR · 80 test case** |
| v0.5.16 | 13/12/2026 | BA (N241, W20-2g; áp `D-526`…`D-530` TẠM CHỐT + as-built `W20-2g`) | **`D-526`:** Basic Flow bước 1 = cache → provider, tra bảng giá hoãn (Q26 Deferred); ADR-04 bảng giá chỉ đọc/nhập/hiển thị; TC-01 tách TC-01a/TC-01b (⬜), thêm TC-81. **`D-527`:** §6.1 khai `FailureMessage`; §6.3 ghi chú `D-524` ở ước tính = DTO; TC-70 hai đường NÉM + một đường MỀM. **`D-528`:** E1, §6.1, §12 — 7 ca mềm `0101` + COD null không COD; TC-82. **`D-529`:** §13 nhãn `reason` 4 giá trị, `timeout` hoãn, 3 counter ✅ có điểm phát (gauge vẫn `W20-2h`); TC-83. **`D-530`:** §6.1 audit qua AuditLog, §15.3 #10; TC-84. §6.1/§6.2: DTO + 6 route as-built. **27 BR · 85 test case** |
| v0.5.17 | 13/12/2026 | BA (N242, W20-2h as-built) | §13 gauge `shipping_shipments_pending_submit` ✅ (commit `cefa9c17`, điểm phát `ShipmentSubmitRetryJob` mỗi nhịp worker); điều kiện hoãn `D-523` (11) hoàn tất cả 4 metric; DoD metric đánh dấu xong. §14: TC-73, TC-80 ✅ (`qa` đợt 1); TC-05, TC-09, TC-32, TC-49 ✅ integration (đợt 2). Không đổi nghĩa BR/TC. **27 BR · 85 test case** |
| v0.5.18 | 13/12/2026 | BA (N243, W20-3 as-built FE; code buộc lệch — CLAUDE.md §6) | §10: mở đầu ghi màn FE đã có (tab "Vận đơn", `/shipping/carriers`, `/shipping/rates`, menu "Vận chuyển"); thêm dòng tab "Vận đơn" (luôn hiện, vận đơn hiện hành = `Generation` lớn nhất, vận đơn cũ chỉ tổng số); "hiệu lực" = `status ≠ Cancelled (9)`; tạo không hộp thoại/không ước tính trước; E8 dùng `estimatedShippingFee` server; lịch sử gọi hãng chỉ của vận đơn hiện hành; màn hãng: cột "Khối cấu hình" suy từ quy ước §6.4 thay `ConfigKey` (DTO không có), không "Thêm hãng"; định dạng CSV nhập bảng giá (hành vi FE); `CorrelationId` ở khối lỗi 🔶 chưa có; Checkout ⬜ thuộc `WEB-003`. §6.2: ghi chú `PUT carriers` chỉ hãng đã có, import chỉ JSON, không header `Idempotency-Key`. §6.1: sửa `ShipmentAppService.cs:580` → `:472`. Thêm Q27 (`ConfigKey` vào `CarrierDto`?), Q28 (chuyển tiếp header correlation); thêm mục "Trạng thái triển khai". Không đổi nghĩa BR/TC. **27 BR · 85 test case** |
| v0.5.19 | 13/12/2026 | BA (N243, W20-3; áp `D-531` TẠM CHỐT) | **`D-531`:** §15.1 Q27, Q28 ⇒ `Closed (D-531, TẠM CHỐT)`, chọn (a)/(a). §10 "Màn hình cấu hình hãng": ghi chốt Q27 (a), `CarrierDto` không thêm `ConfigKey`, giả định `ConfigKey == ProviderCode` khoá bằng test `W20-4`. §10 "Mọi màn hình lỗi": 🔶 ⇒ mô tả Q28 (a) (BFF chuyển tiếp `X-Correlation-Id`, `ApiError.correlationId`, "Mã tra cứu"), đang làm `W20-3` lượt 3, chưa as-built. "Trạng thái triển khai": thêm lượt 3 + test `W20-4`. Không đổi nghĩa BR/TC. **27 BR · 85 test case** |
| v0.5.20 | 14/12/2026 | BA (N244, W20-4 F5; áp `D-532` TẠM CHỐT — review code #1/#3/#4) | **#1** E8 nợ có chủ "Pha 1 chưa có nguồn ước tính" (`estimatedShippingFee = null`): ADR-04, §1 E8, §5.2, §6.4, §10, §12, §13; TC-15 chạy thật qua `CreateShipmentAsync` với `Draft` gieo ước tính; thêm TC-85 (job), TC-86 (khoá nợ), TC-87 ⬜ hoãn; §15.1 Q29 `Deferred (D-532)`. **#3** huỷ dưới khoá `shipment-create` + đọc lại trong khoá + nhánh "hãng đã huỷ, ghi DB thất bại" (log `Error`, `carrierCancelled`, giữ mã, 0 metric mới) + ràng buộc WP-21: ADR-08, §1 A4/E6, §6.1, §8.2 #5/#6/#10 + bảng khoá, §12, §13 log; TC-88…TC-91. **#4** `AllowSimulation` (mặc định `false`) — ADR-11, §1 A3, §6.3, §6.4, §7.3, §12, §15.3 #9; TC-02 sửa, TC-92…TC-94. §13 sửa điểm phát (`:188`, `:191-195`). §14.3 đếm lại. **27 BR · 95 test case** |
| v0.5.21 | 14/12/2026 | BA (N247, W21-1; áp `D-534`, `D-535` TẠM CHỐT) | **`D-534`:** §6.4 khoá `ShippingHub:Workers:Enabled` trong khối cấu hình + ghi chú S7 (bind riêng `ShippingHubWorkersOptions`) + ghi chú cờ (mặc định `false`, chỉ Development `true`, log `Warning` khi tắt, một cờ cho mọi worker gồm `SHP-002`, cấp process, không giải R6; hệ quả vận hành khi tắt). **`D-535`:** §6.4 `RateSyncPeriodSeconds` "⬜ đã khai, chưa có job đọc" ở khối + S7; §15.1 thêm Q30 `Deferred (D-535)`. Phần `SHP-001-arch` §3.7/§5.4 để `arch`. Không đổi BR/TC. **27 BR · 95 test case** |
| v0.5.22 | 14/12/2026 | BA (N247, W21-1 vòng 2; docreview `SHP-002` vòng 3 #22) | §6.4 ghi chú "Hệ quả vận hành khi TẮT": "3 ca khuôn `BR023_*`" (mơ hồ — 13 ca tên chứa `BR023_`) ⇒ `BR023_Workers_*` (`LoyaltyWorkersTests.cs:739`, `:786`, `:794`). Không đổi BR/TC. **27 BR · 95 test case** |
| v0.5.23 | 14/12/2026 | BA (N247, W21-1; docreview `SHP-002` vòng 4 #29/#30) | **#29** §8.2 #10: bỏ ⬜ "hôm nay huỷ không khoá" ⇒ ✅ as-built khoá `ShipmentAppService.cs:329-333` + ca TC-88…TC-91 (`ShippingHubD532HostTests.cs`). **#30** §8.2 #6: ràng buộc WP-21 đã chốt `D-536` AQ1 (B2/B3/sửa tay lấy `shipment-create` khi `Created`, `shp-002` §8.2 #9), bỏ nhánh "chấp nhận lệch". Không đổi BR/TC. **27 BR · 95 test case** |

---

## Đối chiếu mô hình Nhanh (19/11/2026)

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| D-07 | §1/§5.2/§15.3: cân nặng từ `ProductVariant.WeightInGrams` | §1, §5.1, §5.2, §15.3: `Product.WeightGram`; biến thể chỉ là đường cũ | `modules/Catalog/eCommerce.Catalog.Domain/Product.cs:78`, `:512` |
| D-08 | Header: `Packing → AwaitingPickup` không nói số trục | Header: 4 trục, `FulfillmentStatus` 18 giá trị; §7.1: `SAL-003` tự chuyển, SHP chỉ phát ETO | `src/eCommerce.Domain.Shared/Enums.cs:151-210`; `Order.cs:370` |
| D-17 | §5.2: enum `Status`/`Result` không nêu luật append; mặc định `Draft` đụng `Created = 0` của `SHP-002` | §5.2: chỉ thêm ở cuối, CHECK không dựa số enum; giữ số `SHP-002`, `Draft`/`Submitting`/`SubmitFailed` thêm cuối dải (Q16 `D-114`; F11 còn việc ở `SHP-002`) | kế hoạch (chưa có enum); `shp-002…md:320` |
| D-31 | §6.1: `quantity` không có kiểu | §6.1: `CarrierShipmentItem.Quantity` `decimal`; §5.2 `TotalWeightGrams` | `OrderLine.Quantity` còn `int` (`Order.cs:832`) — nâng ở WP số lượng |
| D-70 | §0: không nói RMA | §0: RMA đơn giao vận thuộc `SAL-006`, ngoài phạm vi; Giai đoạn đổi GĐ2 → GĐ3 (`D-69`) | `docs/agents/anh-xa-lo-trinh-d69.md:28` |
| D-89 | §0/§1: "`AddressHub` chưa có", không rõ lấy mã hãng ở đâu | §0, §1 (E2, BR-020), §6.1, §6.5, §12, §14 (TC-34), §15 (Q11, Q12): mã hãng chỉ qua `ResolveCarrierAddressCodeAsync` | ⬜ WP-15; `CarrierAddressMappingAppService.cs:63` (chiều xuôi) |
| D-108 | §1: nguồn địa chỉ nhận là câu hỏi mở · §6.2: mẫu request mang `recipient*`/`addressLine`/`*Code` và `codAmount`/`currency`/`items` (COD client gõ, trái (2)) | §1 (BR-021), §5.2, §6.1–§6.3, §14 (TC-36…TC-39, TC-52), §15: địa chỉ, COD, dòng hàng từ đơn qua hợp đồng Sales; `CreateShipmentDto` chỉ còn `note`; ước tính tách theo đơn/giỏ | ⬜ kế hoạch: `IOrderShippingDirectory` (Sales) + snapshot trên `Order` chưa có (grep `modules/Sales/**/*.cs` = 0); `AddressContracts.cs:41-54,163` |
| D-109 | ADR-03, §3.2 #1, §4.2 P1, §5.2, §7.3: khoá `Create:{tenantId}:{orderId}:{attemptNo}` = `ClientOrderCode` (mã đổi theo lần thử, trái BR-003); Q14 mở | ADR-03, §1 (BR-022), §3.2 #1, §4.2, §5.2 (cột `Generation` + UNIQUE `(TenantId, OrderId, Generation)` `NULLS NOT DISTINCT`), §6.2, §6.3 (`VanDonCuChuaRoKetQua`), §7.3 (khoá guard kèm `generation`; mã = hàm thuần), §8.1 #3b, §12, §14 (TC-07, TC-40…TC-45), §15 (Q14 đóng, F8, F9); v0.5: cạnh `Submitting → Cancelled` bị bỏ vì `Generation + 1` vô điều kiện sau `Cancelled` trái ④ (hai vận đơn thật) — §3.1, §3.2 #1/#6, A4, TC-51 | ⬜ kế hoạch (bảng/hàm chưa có, grep `*.cs` = 0); `IdempotencyGuard.cs:27` đã có; GHN `client_order_code` ≤ 50, trùng ⇒ trả `order_code` cũ (developer.ghn.vn, tra 18/11/2026, nguồn `D-109`) |
| D-110 | §1/§6.1/§12/§15 Q13: nguồn mã hãng chỉ qua `ResolveCarrierAddressCodeAsync` (Guid), đường mã → Id chưa chọn | §0, §1 (E2, BR-020), §6.1 (đoạn "Nguồn mã hãng"), §6.3 (`0102`), §6.5, §12, §14 (TC-34, TC-46…TC-48), §15 (Q13 đóng, F10): cửa mã nhận `(SchemaVersion, cấp, mã)`, không Guid trong snapshot, không tra theo `ShippingAddressId` | ⬜ WP-15; `AdministrativeUnitResolver.cs:20-43`, `AddressErrorCodes.cs:10,25`, `AddressContracts.cs:157-168` |
| D-114 | §15.1: Q1–Q10, Q12, Q15–Q20 `Open`; §6.3: mã `0013`–`0018`, hai mã `D-108`/`D-109` chưa có số; §12: thiếu cân ⇒ dùng `DefaultWeightGrams`; §5.2: attempt `TenantId` NOT NULL | §15.1 (13 `Closed`, Q2/Q3/Q5/Q7 một phần), §6.3 (dải `01xx`: `0101`–`0111`), §12 (thiếu cân/COD `null`/COD lẻ ⇒ NÉM), §5.2 (attempt `TenantId` nullable), §3.2 #5, §4.2, A2, A5, §6.4 (Setting), §14 (TC-01/17/38 mở rộng), §14.4, F12 | ⬜ kế hoạch (ShippingHub chưa có code); `docs/agents/phien-uy-quyen-cau-hoi.md` §3 (R2/R0), `D-114` ⑤ chặn release tới khi kế toán điền Setting P1 |
| D-116 | §6.1: giả định "một app service" còn `Open` (Q7b); §1 BF1/§5.2: bậc làm tròn `Σ` cân còn mở (Q5b); §6.4/§8.2 #9: cache `(tuyến, bậc cân)`, TTL "đề xuất", khoá không nêu `TenantId` | §6.1 (một interface, UoW theo method), §1 (BF1, BR-023, BR-024), §5.2 `TotalWeightGrams` (`ceil` một lần, tràn ⇒ `0112`), §6.3 (`0112`), §6.4 + §8.2 #9 (TTL `300`, khoá `TenantId` + `ProviderCode`), §12, §14 (TC-08, TC-53…TC-57), §14.3/§14.4, §15.1 Q5/Q7/Q9 `Closed (D-116)` | ⬜ kế hoạch (ShippingHub chưa có code, F1); `Order.WeightGram` `Order.cs:130` đã `int`; không tra web (bậc cân hãng chưa xác minh, R3-2) |
| D-118 | §6.1, §14 TC-53: "đúng 1 `IApplicationService` có tên chứa `Shipment`" — trái `shp-003` §6.1 (khai `IShipmentCodAppService` cùng assembly) · TC-19: quét `*AppService` · mẫu code TC-19 chỉ quét `IShipmentAppService` | §6.1, §14.1 (TC-19, TC-53), §14.2 (hằng `DanhSachDong`, TC-19 quét mọi `IApplicationService` trừ `IShipmentCodAppService`), §14.3, §15.1 Q7b: danh sách đóng có tên + 4 method vận đơn chỉ ở `IShipmentAppService` (câu chữ TC-53 theo `D-118`) | ⬜ kế hoạch (ShippingHub chưa có code, F1); `shp-003-cod-thu-ho-doi-cod.md` §6.1 khai `IShipmentCodAppService` (một câu trỏ `D-118` ở đó do ORCH ghi) |
| D-129 | §6.1: chữ ký `GetFeeAsync` trả `CarrierFeeResult` nhưng record chưa khai; §7.3 không nói nguồn `FailureReason` | §6.1 record + bất biến, §7.3 (`FailureReason` = `FailureCode`), §12, BR-025, TC-56 (c)/59/60 | ⬜ kế hoạch (ShippingHub chưa có code: graph 0 ký hiệu, `modules/ShippingHub/**/*.cs` = 0) |
| D-130 | §1 E3, §3.2 #4, §4.1, §12: hãng từ chối ⇒ luôn `0103` | Giữ `FailureCode` adapter, `0103` chỉ khi mã rỗng/lạ, NÉM sau commit Pha 3 — §1 E3, §3.2 #4, §4.1/§4.2, §5.2, §6.3, §7.1, §12, BR-026, TC-61…63; Q21 mở | ⬜ kế hoạch (như trên) |
| D-131 | §4.1: "Pha 2 commit" rồi mới tra cửa mã ⇒ lỗi `0102` sau `Submitting` (kẹt) | Dựng request dưới khoá trước UoW #2, lỗi ⇒ 0 dòng ghi; job lỗi dựng giữ `SubmitFailed` — §1 BF 4b/E2, §3.2 #2/#5, §4.1/§4.2, §6.1, §12, BR-027, TC-64…66 | ⬜ kế hoạch (như trên) |
| D-511 / D-512 | §15.1 Q21, Q22 `Open` (v0.5.5); §6.3 chưa có mã lỗi tạm thời GHN | Q22 `Closed (D-512)`, §6.3 `0113`, §12, TC-56 (c)/60/67; Q21 vẫn `Open` trỏ `D-511` (chờ người), §3.2 #1/#5 giữ (b) | ⬜ kế hoạch (ShippingHub chưa có code) |
| D-534 / D-535 | §6.4: worker không có cờ; `RateSyncPeriodSeconds` như thể có tác dụng | §6.4: cờ `ShippingHub:Workers:Enabled` + hệ quả khi tắt; `RateSyncPeriodSeconds` "đã khai, chưa có job đọc", §15.1 Q30 | `ShippingHubApplicationModule.cs:52-54` (đăng ký vô điều kiện, kế hoạch `W21-2`); `ShippingHubSettingNames.cs:14`, `:26` |
| Hiện trạng | §1/§4.2/§5.1/§6.5/§11/§15 F5: Money, `IIdempotencyGuard`, outbox "chưa có"; chỉ `Order.ShippingTotal` liên quan; `Money` "dùng trực tiếp" với `ToMinorUnits()`; UoW ba pha không tắt UoW ngầm | Có; `Order` còn `CarrierCode`/`TrackingNumber`/`CodAmount`/`ShippingFeeActual`/`WeightGram` (§5.1, §7.1); `Money` 🔶 không có `ToMinorUnits()`/`Money.Of` (ADR-05, Q17); BR-002 yêu cầu `isTransactional: false` | `Money.cs:23,36,39`, `Order.cs:110-130,292`, `eCommerceHttpApiHostModule.cs:94`, `PaymentAppService.cs:561`, `MetricsTests.cs:64` |
| Không lệch | D-03, D-06, D-18/D-42, D-27, D-45, D-47/D-48 | Không liên quan tới adapter GHN | — |

## Trạng thái triển khai

> Phần BE (`W20-2a`…`W20-2h`) ghi ở §15.4 và các ô ✅ trong thân; mục này ghi lát FE và việc mở từ `W20-4`. Số đo do vai `fe`/`qa` báo (handover `N243`, commit `8addd351`) — BA chưa tự chạy lại (🔶).

| Lát / lượt | Phiên | Đã làm | Chưa làm / hoãn có chủ | Lệch đã báo |
|---|---|---|---|---|
| `W20-3` lượt 1 | N243 (`591a6b7e`) | Tab "Vận đơn" ở chi tiết đơn (luôn hiện): khối vận đơn hiện hành (mã, hãng, trạng thái, cân, phí thật + tạm tính + badge E8, COD chỉ đọc + chú thích OTP), "Lịch sử gọi hãng" chỉ đọc, nút "Tạo vận đơn" (spinner, vô hiệu khi còn vận đơn hiệu lực), nút "Huỷ vận đơn" theo `canCancel` + `reason` bắt buộc; lỗi `0101`…`0113` map thông điệp theo mã (`D-524`) — `components/shipping/{OrderShipmentPanel,ShipmentActions,ShipmentAttempts}.tsx`, `lib/shipping.ts` | (b) chưa gọi `estimate-order-fee` và chưa có hộp thoại xác nhận trước khi tạo; (d) không gửi `Idempotency-Key` (schema không khai) | Vận đơn hiện hành/hiệu lực suy ở FE (§10); vận đơn cũ chỉ tổng số |
| `W20-3` lượt 2 | N243 (`2227e4c5`) | Màn `/{business}/shipping/carriers` (bảng + form sửa, cột "Khối cấu hình" suy từ quy ước), `/{business}/shipping/rates` (lọc/phân trang URL, cảnh báo TẠM TÍNH cố định, nhập CSV → `rows`), nhóm menu "Vận chuyển" — `components/shipping/{CarrierManager,RatesTable,RatesImportForm}.tsx`, `lib/shipping-catalog.ts`, `lib/menu.ts:146-164` | (a) `CorrelationId` ở khối lỗi ⇒ lượt 3 (Q28, `D-531`); (e) Vitest/e2e cho FE mới + ảnh chuẩn visual chi tiết đơn (thêm tab) ⇒ `qa` `W20-4` | `CarrierDto` không có `ConfigKey` ⇒ Q27 chốt (a), giữ suy từ quy ước (`D-531`); CSV là định dạng do FE chọn (§10) |
| `W20-3` lượt 3 | N243 (`9d566f12`) | Theo `D-531` Q28 (a): BFF chuyển tiếp đúng một `X-Correlation-Id` (hàm thuần `lib/correlation.ts`), `ApiError.correlationId`, "Mã tra cứu: {id}" ở khối lỗi 3 màn vận chuyển (`components/shipping/MaTraCuu.tsx`); Host thật trả `X-Correlation-Id` ở `401`/`404` (đo N243, 🔶 BA chưa đo lại) | — | — |
| `W20-4` F4 (test bắt buộc theo `D-531` ⑥) | N244 (`8addd351`) — 🔶 | (a) BFF chọn header, (b) `taoApiError`, (c) `khoiCauHinhHang(" GHN ")` — Vitest `apps/admin-web/test/shp001-w20-3.test.ts`; (d) `ConfigKey == ProviderCode` — xUnit `test/eCommerce.Tests/ShippingHub/ShippingCarrierSeedConfigKeyTests.cs`; theo commit: 27/27 BR, +17 xUnit, +21 Vitest, NC-99…111 đỏ → xanh | — | — |
| `W20-4` F5 (`D-532`, review code #1/#3/#4) | N244 — ⬜ | SRS v0.5.20 (BA) | `SHP-001-arch.md` §5.2 + §6 hàng huỷ: khoá + đọc lại + nhánh lệch + ràng buộc WP-21 (ngoài vùng ghi `ba` — `arch` đã chép ở N244, thiết kế chưa as-built; xem `SHP-001-arch.md` §5.2). `be`: #3 khoá + đọc lại + nhánh lệch ở `CancelShipmentAsync` (`ShipmentAppService.cs:309-381`); #4 `AllowSimulation` ở `ShippingHubOptions` + 3 nhánh `GhnCarrierProvider` (`:73`, `:114`, `:169`) + `appsettings.Development.json` + fixture tường minh. `qa`: TC-15, TC-85, TC-86, TC-88…TC-94; negative control #3 (a)(c), #4 (a). #1 không đổi code (nợ có chủ Q29; TC-87 ⬜ hoãn) | — |
| Ngoài `W20-3` | — | — | (c) "Checkout — bước vận chuyển" thuộc storefront `WEB-003` | — |

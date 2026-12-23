# `SHP-003` — COD: thu hộ, đổi COD (⚠️ GHN cần OTP)

> ⚠️ **CẢNH BÁO ĐỌC TRƯỚC:** việc **đổi tiền thu hộ (COD)** của một vận đơn **đã tạo** là thao tác
> **sửa một con số tiền mà một bên thứ ba sẽ đi thu của khách**. Với **GHN**, đổi `cod_amount` **bắt buộc OTP**
> gửi tới số điện thoại đăng ký của tài khoản — xem §7.3 có **trích dẫn tài liệu chính thức**.
> Nghĩa là: **hệ thống ta KHÔNG tự quyết định được** việc đổi COD. Đây là ràng buộc **bên ngoài**, không phải
> lựa chọn thiết kế ⇒ mọi luồng đổi COD phải mô hình hoá **2 bước** (yêu cầu → xác thực OTP), không được giả định 1 bước.
>
> ⚠️ **CẢNH BÁO LIÊN QUAN (`SHP-004`):** với **GHTK**, rủi ro nằm ở **khâu TRƯỚC** — **xác minh địa chỉ 2 cấp**
> trước khi gửi. Nếu địa chỉ không hợp lệ thì **không tạo được vận đơn** ⇒ **không có COD để đổi**.
> Trạng thái kiểm chứng: **chưa kiểm chứng** (xem §15.2 **F2**) — chi tiết thuộc `SHP-004`.

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `SHP-003` |
| **Module** | **ShippingHub** — `modules/ShippingHub/eCommerce.ShippingHub.{Domain.Shared, Domain, EntityFrameworkCore, Application.Contracts, Application}`. ✅ **Module ĐÃ CÓ** (code `SHP-001`/`SHP-002`: `eCommerce.slnx:104-109`, `eCommerceHttpApiHostModule.cs:88-89`, `eCommerceDbContext.cs:532`); phần COD của `SHP-003` **chưa có** — kế hoạch (kiểm lại 18/12/2026, §5.1, §15.2 **F1**) |
| **Giai đoạn** | **GĐ3 — vận chuyển / đối soát COD** theo lộ trình chính `05` + `07` (`D-69`; `docs/agents/anh-xa-lo-trinh-d69.md:30`), cùng đợt với `SHP-001`/`SHP-002`/`SHP-004` — bản v0.1 ghi GĐ2 theo `implementation-plan.md` (lộ trình đó đã là lịch sử) |
| **Ưu tiên** | **Must have** — COD là **phần lớn dòng tiền** của thương mại điện tử VN; không có nó thì **không đối soát được tiền thật về tài khoản** |
| **Trạng thái** | 🟡 `Draft` — **đã có chữ ký người** (NTH, [biên bản `gd3-3` 22/12/2026](../../bien-ban-duyet-gd3-3-2026-12-22.md) dòng 10: "Đã duyệt", cho phép code). Điều kiện còn giữ **trước release**: kế toán duyệt lô M4 `D-562`…`D-590`; Q1–Q4, Q9 chờ nhà cung cấp (R3-1, R3-2, R3-4 — code fail-closed); API production cấm |
| **Người viết / người review** | *(điền)* / **Kiến trúc trưởng + Kế toán trưởng + người đã liên hệ GHN/GHTK** |
| **Phiên bản / ngày** | `v0.16 — 22/12/2026` (v0.16 sửa DOCREV vòng 3 P3 #26, #29, #30, #31 — §6.2 `0309`, §15.1 Q17, sơ đồ §4.1, `TC-62` (e), §15.4; v0.15 sửa DOCREV vòng 2 #21 P2 — thứ tự kiểm: trạng thái/trần/số không đổi/ngưỡng chuyển sang §1 bước 3 sau tra phát lại — + P3 #22, #23, #25–#28, §15.4; v0.14 áp SRS-delta S1–S12 của `SHP-003-arch.md` §9.1 và `D-626`…`D-630` + AQ4 (`D-504`/`D-515` (1)), §15.4; v0.13 áp `D-625` — số mới trùng số hiện tại ⇒ `0308` ở bước 3, E18, `TC-62` (b)–(d) — và sửa DOCREV vòng v0.12 #1–#5, #8, §15.4; v0.12 áp câu trả lời của người K1–K13 — `D-596`…`D-608`: đổi COD về `0` luôn `PendingApproval` (`D-599`, §3.2 #1, BR-007, `TC-43` (d)), bỏ nhãn "chưa duyệt kế toán" cho giá trị go-live của Setting (§6.3, §15.1a), SLA xử lý tay (F9), §15.4; v0.11 áp `D-563` — method đọc thứ hai `ICodLedgerReader.GetByTrackingCodesAsync` (§0, §5.2, §6.1, BR-023, Q16, `TC-66`/`TC-67`) và `D-564` — ghi nhận 8 lựa chọn N266, thêm ca `Ledger` lệch ⇒ `0310` (`TC-63`) + test map host `0305` ⇒ `409` (`TC-68`), §15.4; v0.10 sửa theo DOCREV v0.9 — P2 #1 hợp đồng đọc sổ COD cho `REC-003` theo `D-125` (§6.1, §5.2, BR-023, `TC-65`/`TC-66`), §15.4; v0.9 sửa theo DOCREV v0.8 vòng 2 — P2 #1 timeout ⇒ `0309`, P2 #2 áp `D-123`, §15.4; v0.8 sửa theo DOCREV v0.7 vòng 1 — P1 #1 + P2 #2–#9, §15.4; v0.7 áp `D-562` — permission riêng `Cod.CloseUnknown` cho lối ra `Unknown`; v0.6 sửa DOCREV vòng 2 P2 #1/#2 + bảng câu hỏi kế toán §15.1a, `D-561`; v0.5.1 áp `D-525` — route `/api/v1/shipping`; v0.5 áp `D-120`; v0.4 — 20/11/2026 áp `D-117`, `D-114`, `D-82`, `D-116`, `D-118`, `D-119`; sửa theo DOCREV vòng 1; đối chiếu mô hình Nhanh, WP-14 — mục cuối tài liệu) |
| **Tài liệu liên quan** | `SHP-001` (tạo vận đơn — **tiền đề**, cấp `ProviderTrackingCode`) · `SHP-002` (**webhook trạng thái**, `CodAmount` trên `ShpShipments`, `Discrepancy`, khoá lock `shipping`) · `SHP-004` (adapter GHTK — ⚠️ xác minh địa chỉ 2 cấp) · `XC-001` (Money/`decimal`, **cấm `==` trên tiền**) · `XC-002` (outbox/inbox + `IIdempotencyGuard` ở **mọi** biên vào) · `XC-003` (khoá phân tán) · `XC-004` (`[Authorize]` cấp class, permission, tenant) · `XC-005` (log/`CorrelationId`/metric) · `REC-003` (đối soát COD theo phiên) · `SAL-003` (state machine 4 trục của đơn) · `ACC-001` (xuất liệu kế toán) |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `SHP-003` chốt **vòng đời của số tiền thu hộ (COD)** — từ lúc **đặt** (khi tạo vận đơn) → **đổi** (thao tác
rủi ro nhất, vì **GHN bắt buộc OTP**) → **ghi nhận đã thu** → **đối soát với tiền thật về tài khoản**.

**Vì sao phải có tài liệu riêng (không phải thủ tục):** `SHP-002` đã chốt rằng **webhook trạng thái là GỢI Ý, đối soát
mới là SỰ THẬT**. `SHP-003` là tài liệu **duy nhất** nói về **con số tiền mà hãng sẽ đi thu**. Ba hệ quả thật:

| Nếu làm ẩu | Hệ quả thật |
|---|---|
| Đổi COD **chỉ ở DB của ta** mà không gọi API hãng | **Shipper đi thu số CŨ** ⇒ khách trả ít hơn ⇒ **mất tiền thật**, và không có lỗi biên dịch nào |
| Gọi API đổi COD rồi **coi `200 OK` là "đã đổi xong"** | Trạng thái đổi COD của GHN là **bất đồng bộ** (tài liệu ghi `data: null`) ⇒ DB ta **lệch** trạng thái hãng ⇒ đối soát sai vào cuối ngày |
| Lưu / log **mã OTP** để "tiện gỡ lỗi" | Rò **bí mật dùng một lần** + dữ liệu PII (số điện thoại) ⇒ sự cố bảo mật, vi phạm `XC-005` **BR-005/D6** |

**Phạm vi:**

- ✅ **Vòng đời số tiền COD** nội bộ (`CodRecord`): `Pending → Collected → Remitted → Reconciled`, kèm trạng thái **hoàn/huỷ**.
- ✅ **Vòng đời YÊU CẦU đổi COD** (`CodAdjustment`) — **state machine 2 bước có OTP**, guard **NÉM LỖI**.
- ✅ **Ánh xạ ràng buộc của từng hãng** (GHN cần OTP; GHN có trần `5.000.000`; trạng thái vận đơn nào cho phép đổi) — là **DỮ LIỆU**, không hard-code.
- ✅ **Idempotency ở MỌI biên vào** của feature (yêu cầu đổi, xác thực OTP, webhook COD, job đối soát) theo `XC-002`.
- ✅ **Tiền**: `decimal` + `Money`, **cấm** `==` trên tiền (`XC-001` BR-003/D3).
- ✅ Metric + log + `CorrelationId` theo `XC-005`; **cấm** log OTP.
- ✅ **Hợp đồng ĐỌC sổ COD cho `REC-003`** (`ICodLedgerReader` trên `ShippingHub.Application.Contracts`, **hai** method — §6.1, §5.2, BR-023): **theo kỳ** (`GetConfirmedDeliveredPageAsync`, theo trang + index partial mới — `D-125`) cho snapshot `MissingInFile`, và **theo danh sách mã vận đơn** (`GetByTrackingCodesAsync`, ≤ 1000 mã, không lọc trạng thái/xác nhận/số tiền, dùng UNIQUE có sẵn ⇒ 0 index mới — `D-563`) cho snapshot (i) các mã có trong file. `REC-003` **không** đọc thẳng bảng của `ShippingHub`.

**Không nằm trong phạm vi:**

- ❌ **Tạo vận đơn / tính phí / gửi hàng** — thuộc `SHP-001` (tài liệu này **giả định** vận đơn đã tồn tại và đã có `CodAmount`). COD **ban đầu** của vận đơn do `SHP-001` đọc từ đơn đã chốt qua hợp đồng Sales, client không gõ (`D-108`; đơn hiện có `Order.CodAmount` — `modules/Sales/eCommerce.Sales.Domain/Order.cs:121`); SHP-003 chỉ lo việc **đổi sau khi đã có vận đơn**.
- ❌ **Nhận webhook trạng thái & đối soát trạng thái** — thuộc `SHP-002` (tài liệu này **chỉ đọc** `Shipment.Status`).
- ❌ **Xác minh địa chỉ 2 cấp của GHTK** — thuộc `SHP-004` (nêu ở đây **chỉ** vì nó chặn khả năng có COD).
- ❌ **Import bảng kê COD theo phiên + đối chiếu tiền về ngân hàng** — thuộc `REC-003`.
- ❌ **Ghi nhận công nợ/doanh thu/hoàn tiền** — thuộc `ACC-001` (GĐ3 = công nợ + xuất Excel/MISA, bút toán kép ở GĐ4 — `D-03`); `SHP-003` **chỉ phát ETO**. Không ghi điểm/công nợ khách (`D-45`: chỉ qua `ICustomerLedger`, `modules/Customers/eCommerce.Customers.Application.Contracts/IDataScopeResolver.cs:60`).
- ❌ **Hàng hoàn / trả hàng / hoàn tiền của đơn giao vận** — thuộc `SAL-006` (`D-70`); SHP-003 chỉ đặt `ShpCodRecords` sang `Cancelled` khi vận đơn huỷ/hoàn (§3.3).
- ❌ **Sửa state machine 4 trục của đơn** (`FulfillmentStatus` 18 giá trị — `D-08`, `src/eCommerce.Domain.Shared/Enums.cs:151`) — thuộc `SAL-003`; SHP-003 **không** đổi trạng thái đơn, chỉ phát ETO.

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **D1** | **COD là số tiền của HÃNG, không phải của ta**: nguồn sự thật là **API hãng**; DB ta chỉ là **bản sao có dấu vết** | (a) ta là nguồn sự thật, hãng theo ta · (b) **hãng là nguồn sự thật, ta ghi vết** | Hãng mới là bên **đi thu tiền** và có **quyền từ chối** đổi COD (OTP sai, trạng thái không cho sửa). Nếu ta tự cho mình là nguồn sự thật thì sinh ra "số tiền trong DB" ≠ "số tiền shipper thu" | Mọi thay đổi COD **phải** chờ hãng xác nhận; DB ta có trạng thái `AdjustmentPending` (chưa chắc đã đổi được) |
| **D2** | **KHÔNG hard-code "GHN cần OTP" trong code nghiệp vụ** — đó là **thuộc tính cấu hình của từng hãng** (`RequiresOtpToChangeCod`, `MaxCodAmount`, danh sách trạng thái cho phép đổi) | (a) `if (provider == "ghn")` · (b) **thuộc tính cấu hình/dữ liệu** | `SHP-002` BR-009 đã cấm hard-code hãng. Thêm nữa: **cùng một hãng có 2 endpoint khác nhau** và tài liệu **không nói giống nhau** về OTP (xem §7.3) ⇒ nhúng vào code là **khoá cứng một điều chưa kiểm chứng** | Phải có `ShippingHubOptions.Providers.{code}.Cod.*`; hãng mới = thêm cấu hình, **không** sửa code |
| **D3** | **Đổi COD là luồng 2 BƯỚC bắt buộc** — `Yêu cầu` (sinh OTP) rồi `Xác thực OTP` | (a) 1 bước "gọi API kèm OTP do người dùng nhập" · (b) **2 bước có bản ghi trung gian** | Với (a), nếu request đứt giữa đường thì **không biết** OTP đã được sinh hay chưa; và **không** có chỗ để ghi vết "ai yêu cầu đổi, lúc nào, vì sao" — mà đây là thao tác **sửa tiền** | Có bảng `ShpCodAdjustments`; `OTP` **không** lưu (D10); bản ghi là **append-only** |
| **D4** | **KHÔNG tin `200 OK`** — mọi lần đổi COD **phải đọc lại** `COD` từ hãng **trước khi** kết luận "đã đổi" | (a) tin response · (b) **đọc lại để xác nhận** | Tài liệu GHN ghi response thành công có `data: null` ⇒ response **không mang** giá trị COD mới. Nếu tin response thì DB ta ghi "đã đổi" trong khi hãng có thể chưa áp dụng | `CodAdjustment` chỉ sang `Confirmed` khi **có bằng chứng đọc lại** khớp `QuyDong()` (số nguyên đồng — BR-009); hãng không khai khả năng đọc lại ⇒ NÉM (BR-010, `D-114`/P5); nếu không ⇒ `Unknown` + `Discrepancy` (kế thừa `SHP-002` D1) |
| **D5** | **Giới hạn & duyệt theo giá trị**: đổi COD **vượt ngưỡng** (hoặc khi ngưỡng **chưa được điền**), **hoặc đổi về `0`** (bất kể ngưỡng — `D-599`) phải qua **người có quyền `.Approve`** duyệt; Setting `Cod.RequireDistinctApprover` (mặc định code **tắt**) bật ⇒ người duyệt **≠** người yêu cầu (`D-114`/P1+P12). Tenant **bật** khi có ≥ 2 người giữ `.Approve`, **tắt** khi chỉ 1 (admin tenant tự duyệt, luôn audit) — đặt lúc cấu hình tenant, hệ thống **không** tự đếm người giữ quyền (`D-601`) | (a) ai có quyền thì đổi được mọi số · (b) **ngưỡng + duyệt** | Đổi COD là đường **hợp pháp hoá chênh lệch tiền**. Không ngưỡng ⇒ một tài khoản CSKH bị lộ là **mất tiền ở quy mô lớn** | Cần permission `.Approve` khi **trị tuyệt đối của** `mới − cũ` **> ngưỡng**, **hoặc ngưỡng trống**, **hoặc `NewCodAmount = 0`** (`D-599`); một ngưỡng chung cho tăng và giảm (`D-598`); ngưỡng và trần số lần đổi/ngày là **Setting theo tenant, mặc định code TRỐNG** — giá trị go-live đã chốt `2.000.000` đ / `3` lần (`D-597`, `D-600`; §6.3); **luôn** audit |
| **D6** | **Idempotency key ổn định cho mỗi YÊU CẦU đổi**: client sinh **một** `RequestKey` (`Guid`) **khi mở form**; **nguồn sự thật = trường BẮT BUỘC `RequestKey`** (chuỗi 1–64 ký tự, không toàn khoảng trắng) **trong body** `RequestCodAdjustmentDto` (khuôn `PosController.cs:28-30,75-86`, `CheckoutDtos.cs:62-69`; `D-120`), header `Idempotency-Key` **tuỳ chọn** chỉ là bản sao; khoá = `CodAdjust:{tenantId}:{shipmentId}:{requestKey}`. `AttemptNo` do **server** cấp (tuần tự theo vận đơn, trong khoá lock — chỉ để audit và đếm trần), **không** phải khoá | (a) server tự `AttemptNo++` mỗi POST · (b) khoá theo nội dung `(shipmentId, NewCodAmount, RequestedBy)` · (c) **client giữ `RequestKey` ổn định, retry gửi lại y nguyên** | `XC-002` BR-007: khoá mới mỗi retry ⇒ mỗi retry là một giao dịch mới. Với (a), bấm đúp/BFF retry khi timeout ⇒ `AttemptNo` khác ⇒ khoá khác ⇒ dòng thứ hai + OTP thứ hai ⇒ có thể phát `CodAdjustmentConfirmedEto` hai lần (ACC-001/REC-003 điều chỉnh phải thu hai lần — tác hại `D-117`). (b) cho hai CSKH khác nhau cùng số mới vẫn là hai yêu cầu. (c) là khuôn `Idempotency-Key` chuẩn, rẻ nhất | POST lặp cùng `RequestKey` ⇒ trả lại bản ghi cũ, **không** sinh OTP mới, **không** gọi hãng lần hai; **thiếu** `RequestKey`, hoặc header có mà **≠** body ⇒ NÉM `eCommerce:Shipping:0315` ở **app service**, trước mọi ghi/gọi hãng (fail-closed, 0 dòng ghi; HTTP và lời gọi in-process cùng ra `0315`); **server không sinh khoá thay**; muốn thử lại sau `OtpExpired` ⇒ mở form mới (`RequestKey` mới) và bị tính vào **trần số lần**. Giữ 3 unique index §5.2. ✅ Đã chốt `D-120` (§15.1 Q12) |
| **D7** | **Khoá phân tán cho tài nguyên chia sẻ**: đổi COD của **một vận đơn** (khoá theo hãng cho cấu hình COD **bỏ** — cấu hình hãng ở `appsettings`, không có API sửa, 0 bên gọi; arch S7) | (a) không khoá (tin DB) · (b) **khoá theo vận đơn** | Hai CSKH cùng đổi COD một vận đơn ⇒ 2 luồng gọi API hãng, **OTP cuối** thắng ⇒ kết quả **không xác định**. Ngoài ra, thao tác này **không** chạy ở tần suất cao nên khoá **rẻ** | Chờ giành tối đa `ShippingHub.LockWaitSeconds`; giữ suốt bước 3–7 của **một** lời gọi, nhả khi xong (dispose); tiến trình chết ⇒ lease Redis hết hạn (mặc định provider chưa đối chiếu) — `IAbpDistributedLock` không có tham số "TTL 30 s" (arch S1). Khoá **không** bao vòng đời `OtpSent` (OTP 300 s, nhiều lời gọi) ⇒ phải có thêm **bất biến "tối đa MỘT yêu cầu chưa hấp thụ trên mỗi vận đơn"** (§8.1 #14, partial UNIQUE §5.2, `0313`); **cấm** acquire lồng (`XC-003` D6 — cấm lồng **cùng tên khoá**; khoá `messaging:idempotency:*` bên trong `shipping:cod-adjust:*` không vi phạm); hàng rào cuối **vẫn** là DB (`XC-003` D2) |
| **D8** | **Thao tác ghi đi qua Unit of Work của ABP** (transaction tự động) — **cấm** gọi API hãng **bên trong** transaction | (a) giữ transaction qua lời gọi HTTP · (b) **gọi hãng NGOÀI transaction** | Giữ transaction qua HTTP call ⇒ transaction dài + giữ khoá DB khi chờ mạng (bài học `SHP-002` **B3**). ⚠️ Host đặt `TransactionBehavior = Auto` (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:94`) ⇒ **UoW ngầm của app service tự mở transaction** — nên chỉ "gọi sau `CompleteAsync`" là **chưa đủ**: method điều phối phải tắt transaction ngầm | Điều phối (app service + job) gắn `[UnitOfWork(isTransactional: false)]`; mỗi pha ghi mở `Begin(requiresNew: true, isTransactional: true)` + `CompleteAsync`: **ghi ý định (UoW ngắn)** → **gọi hãng (ngoài transaction)** → **ghi kết quả (UoW ngắn)** — cùng khuôn `SHP-001` §4.2/BR-002 (`DeadLetterAppService.cs:226`) |
| **D9** | **Một đường duy nhất để sửa COD** — `IShipmentCodAdjuster` trong `ShippingHub`; **cấm** module khác (hoặc script vận hành) sửa `CodAmount` | (a) cho phép sửa qua SQL/khác module · (b) **một cửa** | Quy ước bất biến: **module sở hữu entity của mình, module gọi app BỊ CẤM**. Nhiều cửa ⇒ không đối soát được "vì sao số tiền đổi" | Mọi đường khác bị **chặn ở review** + `CodAmount` có setter **private** |
| **D10** | **OTP là bí mật dùng-một-lần**: **KHÔNG** sinh trong hệ thống ta, **KHÔNG** lưu, **KHÔNG** log, **KHÔNG** trả ra DTO; chỉ tồn tại trong **bộ nhớ của request xác thực** | (a) lưu OTP để "thử lại nhanh" · (b) **không lưu gì** | OTP do **hãng** sinh và gửi tới số điện thoại đăng ký của **tài khoản ta**. Lưu lại = mở rộng bề mặt tấn công vô ích; log = vi phạm `XC-005` BR-005 | Có test quét mã nguồn (`TC-05`); DTO `VerifyCodAdjustmentDto` **không** có trường nào bị ghi log |
| **D11** | **Khi trạng thái hãng KHÔNG XÁC ĐỊNH** ⇒ **KHÔNG retry mù** — chuyển sang **đối soát** và ghi `Discrepancy` | (a) retry tới khi `200` · (b) **dừng và đối soát** | Đổi COD **không idempotent ở phía hãng theo nghĩa nội dung**: gửi lại một yêu cầu "đổi sang X" khi yêu cầu trước **đã thành công** là vô hại, **nhưng** gửi lại khi ta **không biết** số nào đang áp dụng thì có thể ghi đè một thay đổi hợp lệ khác của người khác | Có `CodAdjustmentStatus.Unknown`; job đối soát COD (nhịp riêng — Setting `ShippingHub.Cod.ReconcilePeriodSeconds`, §6.3; **không** đổi nhịp job `SHP-002`) là đường thoát; metric đếm |

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `SHP-003` |
| **Use Case Name** | Đặt, đổi và đối soát **tiền thu hộ (COD)** của một vận đơn — có ràng buộc OTP của hãng |
| **Description** | *"Là CSKH/kế toán, tôi muốn sửa số tiền thu hộ của một vận đơn đang trên đường (vì khách đổi ý, đơn bớt 1 món, hoặc nhập sai từ đầu) — nhưng tôi muốn hệ thống **buộc** tôi làm đúng quy trình của hãng (OTP), **ghi lại** ai đổi vì sao, và **không bao giờ** để sổ sách của ta lệch với số tiền shipper thực thu."* |
| **Actor(s)** | **CSKH** (yêu cầu đổi) · **Người có quyền `.Approve`** (mặc định admin tenant; duyệt khi vượt ngưỡng, khi ngưỡng chưa điền, hoặc khi đổi COD về `0` — `D-599`) · **Kế toán** (đối soát, xử lý lệch) · **Hệ thống** (job đối soát COD, job nhặt lại yêu cầu treo) · **Hãng vận chuyển** (GHN/GHTK — sinh OTP, thu tiền, trả trạng thái) |
| **Priority** | **Must have** |
| **Trigger** | (a) CSKH bấm "Đổi tiền thu hộ"; (b) khách xác nhận OTP; (c) webhook/đối soát của hãng báo **số tiền thu thực tế**; (d) job đối soát COD chạy theo nhịp |
| **Pre-Condition(s)** | • **Vận đơn đã tồn tại** trong `ShpShipments` và đã có `ProviderTrackingCode` do hãng cấp (do `SHP-001` tạo). Chưa có ⇒ `eCommerce:Shipping:0301` (mã **riêng** của `SHP-003`: API đồng bộ trả `400` — khác `0204` của `SHP-002`, nơi webhook vẫn trả `200`).<br>• **Trạng thái vận đơn cho phép đổi COD** — với GHN, tập trường được sửa **co lại** theo trạng thái (xem §7.3). Không cho phép ⇒ `eCommerce:Shipping:0302`.<br>• **Hãng đã được cấu hình** `Cod.RequiresOtpToChangeCod` (kiểu `bool?`) / `Cod.MaxCodAmount` / `Cod.CodChangeApiPath` / `Cod.CodReadApiPath` (khả năng **đọc lại** COD — D4, Q8) **và** Setting tenant `Cod.OtpTtlSeconds` / `Cod.OtpMaxAttempts` (§6.3; chỉ khi hãng cần OTP). Thiếu một giá trị (`null`/rỗng; endpoint **không có mặc định**) ⇒ **fail-closed**: `eCommerce:Shipping:0101` (`CarrierNotConfigured`, HTTP `400` — mã "hãng chưa được cấu hình" có sẵn của `SHP-001`, `ShippingHubErrorCodes.cs:12-13`; không có đường đọc lại ⇒ không có đường `Confirmed` ⇒ không cho bắt đầu đổi).<br>• **Tenant hiện tại** (`ICurrentTenant`) — COD luôn thuộc tenant sở hữu vận đơn.<br>• `CorrelationId` theo `XC-005` (sinh mới nếu không có). |
| **Post-Condition(s)** | • **Mỗi yêu cầu đổi COD qua được bước 2–3** (Basic Flow) có **đúng 1** dòng `ShpCodAdjustments` (append-only) — kể cả khi OTP sai. Yêu cầu bị chặn ở bước 2–3 (E1–E5, E13, E15, E16, E18, `0101`) **NÉM** và **không** ghi dòng nào (E17 xảy ra ở bước 10, trên dòng đã có — dòng đó sang `Unknown`). Hãng **từ chối dứt khoát** (E8/E9) ⇒ dòng đã ghi sang `Failed` (§3.2 #19). **Mỗi vận đơn có tối đa MỘT** dòng `ShpCodAdjustments` ở trạng thái chưa hấp thụ (`Requested`/`PendingApproval`/`OtpSent`/`OtpFailed`/`Unknown`) — §8.1 #14.<br>• **`CodAmount` chỉ đổi** khi có **bằng chứng xác nhận** từ hãng (D4); mọi lần đổi có `OldCodAmount`/`NewCodAmount` + `Reason` + `ChangedBy`.<br>• **`OTP` không tồn tại** ở bất kỳ bảng/log/DTO nào (D10).<br>• Mọi lần **không** đổi được đều có dấu vết: exception có mã **hoặc** log `Warning` + metric.<br>• Lệch giữa COD ta giữ và COD hãng báo ⇒ **có** `ShpDiscrepancies` với `Kind = AmountMismatch` — **cấm** tự sửa số của hãng.<br>• Sự kiện phát ra nằm trong **outbox cùng transaction** với lần ghi (`XC-002` BR-001). |
| **Basic Flow** | 1. CSKH mở vận đơn, bấm **"Đổi tiền thu hộ"**, nhập `NewCodAmount` + **`Reason` bắt buộc**.<br>2. Hệ thống kiểm **đầu vào và cấu hình** — chỉ những điều **không** phụ thuộc trạng thái đã ghi (yêu cầu cũ, số lần đã đổi, trạng thái vận đơn), để POST lặp không bị chặn trước bước tra phát lại (DOCREV #21, cùng lập luận `D-625`): quyền · `RequestKey` trong body (D6, `D-120`; thiếu/rỗng/> 64 ký tự, hoặc header `Idempotency-Key` có mà ≠ body ⇒ `0315`, E15) · vận đơn tồn tại + có `ProviderTrackingCode` (`0301`) · cấu hình hãng (`0101`) · số tiền, **đúng thứ tự**: (i) `NewCodAmount < 0` ⇒ `0308` (E1) — kiểm **trước** khi gọi `ShippingMoney.ToVndMinorUnits` vì hàm này ném `ArgumentOutOfRangeException` với số âm (`ShippingMoney.cs:17-18`; đảo thứ tự ⇒ HTTP `500`), (ii) **số nguyên đồng** qua `ToVndMinorUnits` (lẻ ⇒ `0111`, E13), (iii) `≤ Cod.MaxCodAmount` (E2), (iv) tiền tệ của yêu cầu = `ShpShipments.CodCurrency` (khác ⇒ `0308` — arch S9) · Setting `Cod.*` có giá trị mà **không** parse được ⇒ `0101` (fail-closed, arch S9) · `Reason` đủ dài (`0312`). Vi phạm ⇒ §12 (E1, E2, E5, E13, E15), **0** dòng, **0** lời gọi hãng.<br>3. Giành khoá `shipping:cod-adjust:{tenantId}:{shipmentId}` (chờ tối đa `ShippingHub.LockWaitSeconds`, giữ tới khi lời gọi xong — D7; tên không tiền tố — §8.2). Không giành được ⇒ `eCommerce:Lock:0001` — **không** im lặng. **Trong khoá**, đọc dòng `ShpCodAdjustments` theo `(TenantId, IdempotencyKey)` ở **mọi trạng thái** (kể cả `Failed`/`Rejected`/`Confirmed` — arch S2): **có, cùng `PayloadHash`** ⇒ trả lại bản ghi đó (POST lặp, không ghi/không gọi hãng); **có, `PayloadHash` khác** ⇒ NÉM `eCommerce:Messaging:0001` (E12 — gồm ca phát lại sau khi guard ghi `ThatBai`, nhánh nằm **ngoài** `IIdempotencyGuard`; mã qua hằng bản sao trong ShippingHub, khuôn `D-504` + ranh giới `D-515` (1), 0 mã mới); vận đơn có yêu cầu **chưa hấp thụ** với `RequestKey` **khác** ⇒ NÉM `0313` (E16). **Chỉ với yêu cầu MỚI** (qua hai kiểm trên), vẫn trong `xuLy` của `IIdempotencyGuard.ThucThiAsync` và **trước** bước 4, kiểm **đúng thứ tự**: (a) **trạng thái vận đơn** cho phép đổi (`CanChangeCodInStatus` — sai ⇒ `0302`, E3) · (b) **trần số lần đổi/vận đơn/ngày** (`D-600`; áp cả yêu cầu về `0`, kiểm **trước** ngưỡng — `D-624`; vượt ⇒ `0304`, E4) · (c) **số không đổi**: đọc `ShpShipments.CodAmount` hiện hành (giá trị sẽ thành `OldCodAmount`), so `ShippingMoney.ToVndMinorUnits(NewCodAmount)` với `ToVndMinorUnits(CodAmount)` (so `long`); bằng nhau (kể cả `0 → 0`) ⇒ NÉM `0308` (E18, `D-625`) — **không** `PendingApproval`, **không** đếm vào trần · (d) **quyết định duyệt** (không ném): `NewCodAmount = 0`, ngưỡng/trần trống, hoặc `\|New − Old\|` > ngưỡng ⇒ ghi `PendingApproval` ở bước 4 (§3.2 #1, D5; về `0` chỉ bỏ qua giá trị ngưỡng — `D-599`, `D-624`). (a)–(c) ném ⇒ **0** dòng, **0** lời gọi hãng. Vận đơn đã đủ trần mà gửi số không đổi ⇒ `0304` (b trước c — `D-625` (3)). Các kiểm này đặt **sau** tra phát lại để POST lặp cùng `RequestKey` (yêu cầu đã ghi dòng, đã chạm trần, đã `Confirmed`, hoặc vận đơn đã đổi trạng thái) vẫn nhận bản ghi cũ — không `0304`/`0302`/`0308` giả (BR-012, DOCREV #21).<br>4. Ghi `ShpCodAdjustments` (`Status = Requested`, hoặc ghi **thẳng** `PendingApproval` khi guard §3.2 #1 khớp — arch S10, `OldCodAmount = ShpShipments.CodAmount` hiện hành, `AttemptNo` = server cấp tuần tự theo vận đơn) **trong UoW ngắn**; phát `CodAdjustmentRequestedEto` qua **outbox**.<br>5. **Ngoài** transaction (D8): gọi API hãng để **sinh OTP** (GHN: `POST /v2/shipping-order/update` kèm `cod_amount` **thiếu/không** `otp` ⇒ hãng trả `OTP_NOT_VALID` và **gửi OTP** — ⚠️ xem **Q2** §15.1 về cách sinh OTP **tường minh**).<br>6. Ghi `Status = OtpSent` + `OtpSentAtUtc` + `OtpExpiresAtUtc = OtpSentAtUtc + Cod.OtpTtlSeconds` (**không** lưu OTP).<br>7. Trả về UI: "OTP đã gửi tới số điện thoại đăng ký, hiệu lực tới {giờ}".<br>8. CSKH nhập OTP khách đọc → request xác thực **giành lại** khoá `shipping:cod-adjust:{tenantId}:{shipmentId}` (khoá bước 3 đã nhả từ request trước), rồi gọi API hãng **kèm `otp`**.<br>9. `200` ⇒ **bước 10**; lỗi ⇒ §12 (E7–E10).<br>10. **Đọc lại COD từ hãng** (D4). Khớp `QuyDong()` ⇒ trong **một** UoW ngắn (B3): `UPDATE ShpShipments SET CodAmount = New WHERE Id = @id AND CodAmount = Old` (**so-và-đặt**, §8.1 #15) + `Status = Confirmed` + cập nhật `ShpCodRecords.Amount` (§3.3) + ghi `CodAdjustmentConfirmedEto`. **Không** khớp hoặc không đọc được ⇒ `Status = Unknown` + `Discrepancy` (D11). |
| **Alternative Flow** | **A1: Hãng KHÔNG cần OTP** (`Cod.RequiresOtpToChangeCod = false`, ví dụ cấu hình cho một hãng cụ thể) ⇒ bước 5–7 **bỏ qua**; `Requested → Confirmed` trong **một** lần gọi API. **Không** tạo OTP giả.<br>**A2: OTP hết hạn** ⇒ `Status = OtpExpired` — hệ thống/job (0 lời gọi hãng: chỉ so `now > OtpExpiresAtUtc`) **không** tự thử lại, **không** tự gửi lại OTP (TTL `300 s` / `5` lần là giá trị go-live người đã chốt — `D-602`/`D-603` — nhưng **chưa xác minh với hãng** — Q3, R3-2); muốn tiếp ⇒ mở form mới (**`RequestKey` mới**, D6) và **tính vào trần** — **cấm** "gửi lại OTP miễn phí" không giới hạn.<br>**A3: Vượt ngưỡng duyệt, ngưỡng/trần chưa được điền, hoặc `NewCodAmount = 0`** (D5, `D-114`/P1; về `0` **bất kể** giá trị ngưỡng — `D-599`; vượt trần số lần vẫn NÉM `0304` — E4, `D-624`) ⇒ `Status = PendingApproval`; **không** gọi API hãng cho tới khi có người có quyền `.Approve` **phê duyệt** (`ApproveAsync`: ghi `ApprovedBy` → `Requested`, rồi **chính lời gọi đó** chạy tiếp bước 5–7 (hoặc A1) ngoài transaction — D8; yêu cầu **không** quay lại `PendingApproval`, §3.2 #1) hoặc **từ chối** (`RejectAdjustmentAsync` → `Rejected`, A6). `PendingApproval` **không** tự hết hạn; trong lúc đó vận đơn **không** nhận yêu cầu mới (`0313`) — `D-120` (Q13): chỉ duyệt/từ chối mới giải phóng; CSKH tự huỷ là nợ §15.2 F9.<br>**A4: Webhook/đối soát báo số tiền thu khác** ⇒ **ghi `Discrepancy`**, **giữ nguyên** `CodAmount` của ta, **chờ kế toán**; **cấm** tự ghi đè (`SHP-002` BR-007).<br>**A5: Đổi COD khi đơn đã giao nhưng chưa đối soát** ⇒ **từ chối** (`eCommerce:Shipping:0302`): số tiền đã được shipper thu **trên thực tế**, sửa trong hệ thống **không** sửa được thực tế ⇒ phải đi đường **điều chỉnh/đối soát**, không phải đường "đổi COD".<br>**A6: Người có `.Approve` từ chối** yêu cầu `PendingApproval` (kèm `Reason` ≥ 10 ký tự) ⇒ `Status = Rejected` (hấp thụ), phát `CodAdjustmentFailedEto`; **0** lời gọi hãng. Người thiếu `.Approve` ⇒ lỗi phân quyền của ABP (`403`, `[Authorize]` cấp method — §6.1); yêu cầu không ở `PendingApproval` ⇒ `0305`.<br>**A7: Kế toán đóng thủ công yêu cầu `Unknown`** mà job không tự kết luận được (§3.2 #17 → #18; lối ra "kế toán" của `Unknown` theo `D-120`/Q13) ⇒ `CloseUnknownAdjustmentAsync` (quyền riêng `eCommerce.Shipping.Cod.CloseUnknown` — `D-562`; `Reason` ≥ 10 ký tự): trong khoá `shipping:cod-adjust:{tenantId}:{shipmentId}` chạy **một** lần đối soát (cùng code job); ra #12/#13 ⇒ trả kết quả đó, **không** đóng; vẫn #17 ⇒ `Unknown → Failed` + `ClosedBy`/`ClosedAtUtc`, phát `CodAdjustmentFailedEto`; **không** sửa `CodAmount`, **không** đóng `Discrepancy` (để đối soát `REC-003`). Yêu cầu không ở `Unknown` ⇒ `0302`. |
| **Exception Flow** | **E1:** `NewCodAmount < 0` ⇒ `eCommerce:Shipping:0308` — kiểm **trước** `ShippingMoney.ToVndMinorUnits` (bước 2 (i)); **0** dòng, **0** lời gọi hãng (`TC-62`).<br>**E2:** `NewCodAmount > Cod.MaxCodAmount` (GHN: **5.000.000** — chưa đo sandbox, Q2) ⇒ `eCommerce:Shipping:0308` — trần **là cấu hình**, không hard-code (D2); **chỉ** trần của hãng, không thêm trần nội bộ theo tenant (`D-596`).<br>**E3:** trạng thái vận đơn **không** cho phép sửa COD ⇒ `eCommerce:Shipping:0302` — kiểm ở bước 3 (a), **sau** tra phát lại (POST lặp cùng `RequestKey` sau khi vận đơn đổi trạng thái ⇒ bản ghi cũ, không `0302`).<br>**E4:** vượt **trần số lần đổi** (Setting tenant `Cod.MaxAdjustmentsPerShipmentPerDay`; **trống** ⇒ không so mà vào `PendingApproval` — A3) ⇒ `eCommerce:Shipping:0304`, **0** dòng, **0** lời gọi hãng — kiểm ở bước 3 (b), **sau** tra phát lại (yêu cầu thứ 3 đã ghi dòng, POST lặp cùng `RequestKey` ⇒ bản ghi cũ, không `0304`; DOCREV #21) — kể cả khi `NewCodAmount = 0` (nhánh về `0` của `D-599` **không** miễn trần — `D-624`; `TC-43` (e)).<br>**E5:** thiếu `Reason` / `Reason` < **10 ký tự** ⇒ `eCommerce:Shipping:0312` (mã riêng — `0310` là lệch tiền khi đối soát).<br>**E6:** `ApproveAsync`/`RejectAdjustmentAsync` trên yêu cầu **không** ở `PendingApproval` ⇒ `eCommerce:Shipping:0305`. Người gọi **thiếu** quyền `.Approve` ⇒ lỗi phân quyền của ABP (`403`) do `[Authorize]` cấp method chặn **trước** khi vào code — **không** phải `0305` (cùng luật §3.2 #18). (Người yêu cầu **không** có `.Approve` mà vượt ngưỡng **không** bị ném: yêu cầu được ghi `PendingApproval` theo A3 — nếu ném thì A3 và §3.1 không bao giờ chạy tới, và vi phạm Post-condition "mỗi yêu cầu có đúng 1 dòng".)<br>**E7:** OTP **sai** (GHN `OTP_NOT_VALID`) ⇒ `OtpAttemptCount++`; `AttemptNo` **không** tăng (cùng một OTP còn hiệu lực). Lần sai chưa chạm trần ⇒ `OtpFailed` + `eCommerce:Shipping:0303`; lần sai làm `OtpAttemptCount` **chạm** `Cod.OtpMaxAttempts` ⇒ **chuyển `OtpExpired`** + `eCommerce:Shipping:0306` (chống dò OTP). Mọi `VerifyAsync` sau đó trên yêu cầu `OtpExpired` (do chạm trần **hoặc** quá TTL) ⇒ **một** mã `0303`, **0** lời gọi hãng (§3.2 #9, #15).<br>**E8:** hãng **từ chối dứt khoát** ở bước 5 hoặc 8 (A1: lần gọi đổi một bước) — tài khoản **không có quyền sửa COD** (GHN `PERMISSION_DENIED_EDIT_COD`, `CodProviderOutcome.PermissionDenied`), hãng báo trạng thái không cho sửa (`StatusNotAllowed`), số tiền bị hãng từ chối (`AmountInvalid`) ⇒ yêu cầu sang **`Failed`** (§3.2 #19: `FailureCode`, `FailureReason` đã che, `CodAdjustmentFailedEto`, **0** `Discrepancy`, **không** sửa `CodAmount`, giải phóng chỗ BR-022) rồi **NÉM** `0302` (`PermissionDenied`/`StatusNotAllowed`) hoặc `0308` (`AmountInvalid`). **Không** phải lỗi tạm thời ⇒ đúng **1** lời gọi hãng, **cấm retry**.<br>**E9:** hãng báo **không tìm thấy vận đơn / không thuộc tài khoản** (`NotFound`) ⇒ như E8: `Failed` (§3.2 #19) rồi **NÉM** `eCommerce:Shipping:0301`.<br>**E10:** hãng **timeout / 5xx** / response không parse được ở bước 5 hoặc 8 (`CodProviderOutcome.Unknown`) ⇒ trong UoW ngắn riêng (D8) ghi `Status = Unknown` + `Discrepancy.CodAdjustUnknown` (D11), **rồi** NÉM `eCommerce:Shipping:0309` (`409`) — dòng `Unknown` đã commit nên NÉM không rollback; client đọc lại yêu cầu để hiện "đang đối soát". Đúng **1** lời gọi hãng, **cấm** retry mù; yêu cầu giữ chỗ BR-022 tới khi job (#12/#13) hoặc kế toán (#18) đóng. Cùng khuôn "ghi `Unknown` rồi NÉM" với E14 (`0311`), #4 (`0307`), E17 (`0314`) (`TC-19`).<br>**E11:** không giành được khoá ⇒ `eCommerce:Lock:0001` (`XC-003` `eCommerce:Lock:0001`) — **cấm** bỏ qua im lặng.<br>**E12:** cùng `IdempotencyKey` (cùng `RequestKey`) nhưng payload khác ⇒ `eCommerce:Messaging:0001` (`PayloadConflict`, `MessagingErrorCodes.cs:14`; `XC-002` BR-006) — **cấm** ghi đè. Áp cả khi dòng cũ ở **bất kỳ** trạng thái (kể cả `Failed`) và khi POST lặp tới sau lúc guard đã ghi `ThatBai` (§1 bước 3 tra theo `IdempotencyKey`, nhánh **ngoài** guard): ShippingHub ném bằng **hằng bản sao** chuỗi `eCommerce:Messaging:0001`, **0** token `MessagingErrorCodes` trong module (khuôn `D-504`, ranh giới `D-515` (1)); map `409` đã có theo giá trị chuỗi, **0** mã mới. Hai POST **đồng thời** cùng khoá ⇒ `eCommerce:Messaging:0002` (`DangXuLy`, `MessagingErrorCodes.cs:17`, `409`) — client thử lại sau.<br>**E13:** `NewCodAmount` **có phần thập phân** (vd CSKH nhập `250000.5`) ⇒ **NÉM** `eCommerce:Shipping:0111` (`SHP-001` khai, ném bởi `ShippingMoney.ToVndMinorUnits` — `ShippingMoney.cs:20-25`; BR-009, `D-114`/Q11); kiểm ở bước 2 (ii), sau E1 ⇒ **0** dòng `ShpCodAdjustments`, **0** lời gọi hãng, **không** làm tròn.<br>**E14:** hãng báo **hết hạn mức API (quota)** khi đổi COD ⇒ **NÉM** `eCommerce:Shipping:0311`, đúng **1** lời gọi hãng (**cấm** retry mù — D11), yêu cầu sang `Unknown` + `CodAdjustUnknown` để đối soát (số lần đổi/quota thật của hãng: Q4, R3-1/R3-2 — **chưa xác minh**).<br>**E15:** thiếu trường `RequestKey` trong body (hoặc rỗng/toàn khoảng trắng/dài > 64 ký tự), **hoặc** header `Idempotency-Key` có mà **≠** `RequestKey` trong body ⇒ **NÉM** `eCommerce:Shipping:0315` ở **app service** (không chỉ dựa `[Required]` của DTO), trước mọi ghi/gọi hãng; **0** dòng ghi, **0** lời gọi hãng (fail-closed — D6, `D-120`). Header vắng mà body hợp lệ ⇒ **không** lỗi. Server **không** sinh khoá thay.<br>**E16:** vận đơn **đã có** một yêu cầu chưa hấp thụ với `RequestKey` **khác** ⇒ **NÉM** `eCommerce:Shipping:0313` (`409`); **0** dòng ghi, **0** lời gọi hãng. Chống lại: hai CSKH đổi hai số khác nhau cho một vận đơn (§8.1 #14).<br>**E17:** khi `Confirmed`, `ShpShipments.CodAmount` hiện hành **≠** `OldCodAmount` của yêu cầu (so bằng `QuyDong()`) ⇒ yêu cầu sang `Unknown` + `Discrepancy.AmountMismatch` (UoW riêng, **không** sửa `CodAmount`), rồi **NÉM** `eCommerce:Shipping:0314` (`409`) — hãng đã áp số mới nhưng sổ ta **không** tự đặt đè (§8.1 #15). Lối ra của yêu cầu `Unknown` này: job đối soát (#12/#13) hoặc kế toán đóng thủ công (A7, §3.2 #18).<br>**E18:** `QuyDong(NewCodAmount) = QuyDong(ShpShipments.CodAmount hiện hành)` (kể cả `0 → 0`) ⇒ **NÉM** `eCommerce:Shipping:0308` ở bước 3 (c) (trong `xuLy`, sau kiểm phát lại / `0313`, sau trạng thái (a) và trần (b), trước bước 4 — `D-625`); **0** dòng `ShpCodAdjustments`, **0** lời gọi hãng, **không** `PendingApproval`, **không** đếm vào trần; cùng `RequestKey` đã có bản ghi ⇒ trả lại bản ghi cũ (không ra `0308`). Vận đơn đã đủ trần mà gửi số không đổi ⇒ nhận `0304` trước (bước 3 (b) trước (c); E4; cả hai đều 0 dòng). **Không** kiểm lại ở `ApproveAsync`/`VerifyAdjustmentAsync` — BR-022 + so-và-đặt §8.1 #15 đã chặn `CodAmount` đổi giữa chừng (`TC-62` (b)–(d)). |
| **Business Rules** | • **BR-SHP-003-001**: **Mọi** thay đổi COD **phải** đi qua API của hãng (nguồn sự thật — D1); **cấm** sửa `CodAmount` cục bộ mà không gọi hãng.<br>• **BR-SHP-003-002**: **Cấm** hard-code "hãng nào cần OTP / trần COD / trạng thái cho phép đổi" trong code nghiệp vụ — **phải** là cấu hình của hãng (D2).<br>• **BR-SHP-003-003**: Đổi COD **phải** theo luồng **2 bước** khi hãng yêu cầu OTP (D3); **cấm** bỏ bước ghi vết yêu cầu.<br>• **BR-SHP-003-004**: 🚨 **OTP**: **cấm** sinh trong hệ thống ta, **cấm** lưu vào DB, **cấm** ghi log, **cấm** trả ra DTO (D10).<br>• **BR-SHP-003-005**: **OTP có TTL** bắt buộc; hết hạn ⇒ `OtpExpired`; **cấm** chấp nhận OTP không kiểm TTL.<br>• **BR-SHP-003-006**: **Giới hạn số lần thử OTP** (`OtpMaxAttempts`) — lần sai thứ `OtpMaxAttempts` ⇒ **khoá yêu cầu đó** (`OtpExpired` + `0306`); mọi lần nhập sau ⇒ `0303`, **0** lời gọi hãng; **cấm** cho dò vô hạn. Vi phạm ⇒ `TC-11` đỏ.<br>• **BR-SHP-003-007**: **Ngưỡng duyệt** theo giá trị tuyệt đối của chênh lệch (D5; **một** ngưỡng chung cho tăng và giảm — `D-598`); vượt ⇒ **bắt buộc** người có quyền `.Approve` duyệt. **`NewCodAmount = 0` ⇒ LUÔN `PendingApproval`**, bất kể giá trị ngưỡng (`D-599`); vượt trần số lần vẫn NÉM `0304` (§1 bước 3 (b), `D-624`); số mới trùng số hiện tại (kể cả `0 → 0`) ⇒ `0308` (bước 3 (c)), không vào `PendingApproval` (`D-625`). Mọi kiểm này chỉ áp cho yêu cầu **mới**, sau tra phát lại (BR-012). Ngưỡng `Cod.ApprovalThresholdAmount` và trần `Cod.MaxAdjustmentsPerShipmentPerDay` là **Setting theo tenant, mặc định code TRỐNG**; **trống ⇒ MỌI lần đổi vào `PendingApproval`** (`D-114`/P1+M4); giá trị go-live người đã chốt: `2.000.000` đ (`D-597`) / `3` lần (`D-600`). Setting `Cod.RequireDistinctApprover` (mặc định code **tắt**) bật ⇒ người duyệt **≠** người yêu cầu, tự duyệt ⇒ `0302`; tenant bật khi có ≥ 2 người giữ `.Approve`, tắt khi chỉ 1 — hệ thống **không** tự đếm (`D-601`). Yêu cầu `PendingApproval` có **hai** lối ra: duyệt (`ApproveAsync`) hoặc từ chối (`RejectAdjustmentAsync`, cùng quyền `.Approve`, A6). **Luôn** audit. Vi phạm ⇒ `TC-12`/`TC-13`/`TC-43`/`TC-48` đỏ.<br>• **BR-SHP-003-008**: `Reason` **bắt buộc**, **≥ 10 ký tự**, **không** chứa PII của khách quá mức cần thiết.<br>• **BR-SHP-003-009**: Tiền COD là `decimal` + `Money`; **cấm** so sánh tiền bằng `==` — so bằng **số nguyên đồng** (`long`) quy từ `Money` qua **đúng MỘT** hàm `decimal → long` đặt ở `ShippingHub.Domain`, **đã có**: `ShippingMoney.ToVndMinorUnits(decimal)` (`modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingMoney.cs:15-28`, `SHP-001` khai — BR-SHP-001-008; tài liệu này viết tắt **`QuyDong()`**) (`XC-001` BR-003). Hàm NÉM `ArgumentOutOfRangeException` với số âm (`:17-18`) ⇒ số âm **phải** bị chặn trước bằng `0308` (§1 bước 2 (i), E1). **COD lẻ (có phần thập phân) ⇒ NÉM `eCommerce:Shipping:0111`** (`CodKhongLaSoNguyenVnd`, `SHP-001` khai) — **không** làm tròn, **không** dùng `IRoundingPolicy`, **không** thêm `ToMinorUnits()` vào Kernel (`D-114`/`SHP-001`-Q17, đã chốt Q11). 🔶 `Money` hiện chỉ có `Cua`/`Vnd`/`CompareTo` (`shared/eCommerce.Kernel/Money/Money.cs:36-39`). Vi phạm ⇒ `TC-40`/`TC-41`/`TC-62` đỏ.<br>• **BR-SHP-003-010**: **Cấm** kết luận "đã đổi" chỉ từ `200 OK` — **phải** có bước **đọc lại** (D4). Adapter **khai báo khả năng đọc lại COD**, mặc định `null` = **không có** ⇒ NÉM `0101`, **không** `Confirmed` chỉ vì `200 OK`; GHN chỉ bật sau sandbox (`D-114`/P5; Q8, Q2) — vi phạm ⇒ `TC-44`/`TC-45` đỏ.<br>• **BR-SHP-003-011**: Mọi lần **không xác định** trạng thái hãng ⇒ `Unknown` + `Discrepancy`; **cấm** retry mù (D11). `Unknown` **phải** có lối ra: job đối soát (#12/#13) hoặc kế toán đóng thủ công (#18 — **không** sửa `CodAmount`, `Discrepancy` giữ mở). Vi phạm ⇒ `TC-19`/`TC-59` đỏ.<br>• **BR-SHP-003-012**: **Idempotency ở MỌI biên vào** (yêu cầu đổi, xác thực OTP, webhook COD, job đối soát) qua `IIdempotencyGuard` **+** unique index ở DB (`XC-002` BR-004/BR-005); khoá **ổn định** — **cấm** `Guid.NewGuid()` (D6).<br>• **BR-SHP-003-013**: **State machine** (§3) **NÉM LỖI** khi chuyển sai; **cấm** no-op im lặng (quy ước #11).<br>• **BR-SHP-003-014**: **Cấm** tự sửa số tiền của hãng khi lệch — chỉ ghi `Discrepancy` (`SHP-002` BR-007).<br>• **BR-SHP-003-015**: Khoá phân tán **chỉ** sinh từ `ShippingHubLockKeys` của module; **cấm** literal khoá trong nghiệp vụ (`XC-003` BR-001/D3); tên khoá **không** có tiền tố `ecommerce:` (`D-82`, `docs/coding-conventions.md:79,83-84` — vi phạm ⇒ `TC-42` đỏ); **cấm** acquire lồng (`XC-003` BR-005).<br>• **BR-SHP-003-016**: **Mọi** app service **phải** `[Authorize]` ở **cấp class**; **cấm** magic string permission (`XC-004` BR-001/BR-003).<br>• **BR-SHP-003-017**: Mã lỗi **phải** thuộc `ShippingHubErrorCodes` của module; **cấm** khai ở `eCommerceConsts.ErrorCodes` (kế thừa `XC-003` F2 / `TaxErrorCodes`). Vi phạm ⇒ `TC-33` đỏ (quét: mã `eCommerce:Shipping:*` dùng trong module mà không có trong `ShippingHubErrorCodes`, hoặc có trong `eCommerceConsts.ErrorCodes`).<br>• **BR-SHP-003-018**: Mọi thao tác **ghi** **phải** qua **Unit of Work**; **cấm** giữ transaction qua lời gọi HTTP tới hãng (D8) — app service/job điều phối **phải** `[UnitOfWork(isTransactional: false)]` và mỗi pha ghi `Begin(requiresNew: true, …)`. Vi phạm ⇒ `TC-34` đỏ (quét mã nguồn: thiếu attribute, thiếu `requiresNew`, hoặc gọi `ICodProviderClient` bên trong một `Begin`).<br>• **BR-SHP-003-019**: Unique index có `TenantId` **phải** `NULLS NOT DISTINCT` — vì hiện chạy **1 tenant** và `TenantId` **có thể `NULL`** (`XC-004` F1; nếu không, index **mất tác dụng**).<br>• **BR-SHP-003-020**: Metric **không** được dùng để ra quyết định nghiệp vụ (`XC-005`); mọi tên metric **phải** nằm trong `eCommerceMetricNames`.<br>• **BR-SHP-003-021**: `Order.CodAmount` **theo** COD đã đổi (`D-117`): **chỉ** qua **một** hàm so-và-đặt trên `Order` (`OldCodAmount` phải khớp `CodAmount` hiện tại, so bằng `Money`) do handler Sales tiêu thụ `CodAdjustmentConfirmedEto` gọi; lệch / âm / khác tiền tệ / `CodAmount = null` ⇒ **NÉM** (không làm tròn `null` về `0`); **không** ghi `OrderStatusHistory`, **không** đổi trạng thái đơn, Sales **không** phát lại ETO COD (§7.1). Vi phạm ⇒ `TC-35`…`TC-39` đỏ.<br>• **BR-SHP-003-022**: Mỗi vận đơn có **tối đa MỘT** yêu cầu đổi COD chưa hấp thụ (`Requested`/`PendingApproval`/`OtpSent`/`OtpFailed`/`Unknown`); yêu cầu thứ hai khác `RequestKey` ⇒ **NÉM** `0313`. Khi `Confirmed`, `ShpShipments.CodAmount` chỉ được đặt bằng so-và-đặt `WHERE CodAmount = OldCodAmount`; lệch ⇒ `Unknown` + `Discrepancy` + `0314`, **không** ghi đè. Vi phạm ⇒ `TC-49`/`TC-50` đỏ (chèn trực tiếp dòng thứ hai chưa hấp thụ ⇒ `23505`).<br>• **BR-SHP-003-023**: Module ngoài `ShippingHub` (trước hết `REC-003`) **chỉ** đọc sổ COD qua hợp đồng đọc `ICodLedgerReader` trên `ShippingHub.Application.Contracts` (§6.1, `D-125`); **cấm** đọc thẳng `ShpShipments`/`ShpCodRecords`. Interface có **đúng hai** method, không phải `IApplicationService`. **Theo kỳ** (`GetConfirmedDeliveredPageAsync`, `D-125`): mỗi trang trả **đúng** tập lọc (cùng tenant + hãng, vận đơn `Delivered`, `ConfirmedAtUtc ∈ [FromUtc, ToUtc)`, `ShpCodRecords.Amount > 0`, `ShpCodRecords.Status ≠ Cancelled`), thứ tự ổn định `(ConfirmedAtUtc, ShipmentId)` tăng dần, `PageSize` 1–1000. **Theo mã** (`GetByTrackingCodesAsync`, `D-563`): `TrackingCodes` 1–1000 mã, trả mọi bản ghi cùng tenant + hãng có `ProviderTrackingCode` khớp **chính xác** (ordinal) và có dòng `ShpCodRecords` — **không** lọc `Shipment.Status`/`ConfirmedAtUtc`/`ShpCodRecords.Status`/`Amount` (trả cả `Cancelled`, COD `0`, chưa xác nhận ⇒ `ConfirmedAtUtc = null`), ≤ 1 phần tử mỗi mã, mã không thấy ⇒ vắng mặt, **một** câu SQL mỗi lời gọi. Cả hai: đầu vào sai ⇒ `ArgumentException`/`ArgumentOutOfRangeException` **trước** truy vấn; số tiền quy số nguyên đồng bằng `QuyDong()` (BR-009), lẻ ⇒ `0111`. Vi phạm ⇒ `TC-65`/`TC-66`/`TC-67` đỏ (phía `REC-003`: `rec-003` `TC-27` đỏ khi tham chiếu ShippingHub ngoài Contracts). |
| **Non-Functional Requirement** | • **NFR-SHP-003-001**: Bước **sinh OTP** (không tính độ trễ mạng của hãng) p95 **< 300 ms** ở phía ta.<br>• **NFR-SHP-003-002**: Bước **xác thực OTP** end-to-end p95 **< 2 s** (gồm 1 lời gọi hãng + 1 lần đọc lại).<br>• **NFR-SHP-003-003**: **0** lần OTP xuất hiện trong DB/log/DTO — quét mã nguồn + kiểm DB thật.<br>• **NFR-SHP-003-004**: **Idempotent 100 %**: gửi cùng một yêu cầu đổi **100 lần** ⇒ **đúng 1** lời gọi hãng có hiệu lực, **1** dòng `ShpCodAdjustments`.<br>• **NFR-SHP-003-005**: **0** `double`/`float` trong mọi biểu thức/entity/DTO tiền của module.<br>• **NFR-SHP-003-006**: **0** so sánh `==` trên trường tiền (test quét mã nguồn).<br>• **NFR-SHP-003-007**: **0** khoá acquire lồng **cùng tên khoá** (`XC-003` D6/E3); **0** acquire thiếu timeout; **1** khoá cho mỗi thao tác đổi COD (`XC-003` BR-004/BR-005).<br>• **NFR-SHP-003-008**: **100 %** log của luồng đổi COD có `CorrelationId` (`XC-005` NFR-002).<br>• **NFR-SHP-003-009**: **0** lần ghi log ở mức `Information` trong vòng lặp job đối soát COD (`XC-005` BR-004).<br>• **NFR-SHP-003-010**: Phát hiện lệch tiền COD trong **≤ 1 nhịp** job đối soát (nhịp **15 phút** = `ShippingHub.Cod.ReconcilePeriodSeconds` `900` — `D-605`, thống nhất `SHP-002` NFR-005).<br>• **NFR-SHP-003-011**: **100 %** yêu cầu đổi COD **treo** được job đóng trong **≤ 2 nhịp**: `Requested` quá `Cod.StaleRequestMinutes` (chưa biết hãng đã nhận chưa) ⇒ `Unknown` + `Discrepancy`; `OtpSent` quá `OtpExpiresAtUtc` ⇒ `OtpExpired` (không `Discrepancy`). `PendingApproval` **không** thuộc diện treo (chờ người).<br>• **NFR-SHP-003-012**: Cách ly tenant: **0** bản ghi COD của tenant khác lọt vào truy vấn (⚠️ **cần PostgreSQL** — xem §14.4).<br>• **NFR-SHP-003-013**: **100 %** lần đổi COD thành công có `Reason` + `ChangedBy` + `ChangedAtUtc` (audit đầy đủ). |
| **Shorthand BR/NFR trong các bảng dưới** | `BR-01`…`BR-23` ≡ `BR-SHP-003-001`…`BR-SHP-003-023`; `NFR-01`…`NFR-13` ≡ `NFR-SHP-003-001`…`NFR-SHP-003-013`. Cách viết này kế thừa đúng thói quen của `XC-003`/`SHP-002`. |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    CS(("👤<br/>CSKH"))
    MGR(("👤<br/>Quản lý CSKH<br/>Kế toán trưởng"))
    ACC(("👤<br/>Kế toán"))
    HV(("🚚<br/>Hãng vận chuyển<br/>GHN · GHTK"))
    JOB(("⚙️<br/>Job đối soát COD"))

    subgraph COD["📦 Tiền thu hộ - COD"]
        direction TB
        UC1(["«đặt tiền thu hộ khi tạo vận đơn»"])
        UC2(["«yêu cầu đổi tiền thu hộ»"])
        UC3(["«sinh OTP qua hãng»"])
        UC4(["«xác thực OTP và đổi COD»"])
        UC5(["«duyệt khi vượt ngưỡng hoặc đổi về 0»"])
        UC6(["«ghi nhận đã thu tiền»"])
        UC7(["«đối soát COD với hãng»"])
        UC8(["«xử lý lệch tiền»"])
        class UC1,UC2,UC3,UC4,UC5,UC6,UC7,UC8 usecase;
    end

    N1["<b>Nguyên tắc:</b><br/>«hãng là nguồn sự thật của số tiền»<br/>«GHN bắt buộc OTP khi đổi COD»<br/>«200 OK KHÔNG đủ để kết luận»"]
    class N1 note;

    CS --- UC2
    CS --- UC4
    MGR --- UC5
    ACC --- UC8
    HV --- UC3
    JOB --- UC7
    UC1 -. "«include»" .-> UC2
    UC2 -. "«include»" .-> UC3
    UC3 -. "«include»" .-> UC4
    UC2 -. "«extend»" .-> UC5
    UC7 -. "«include»" .-> UC6
    UC7 -. "«extend»" .-> UC8
    UC4 -.- N1
    UC7 -.- N1
```

**Chú giải:**

| Ký hiệu | Ý nghĩa |
|---|---|
| ⭕ Xanh lá | Actor (CSKH, quản lý/kế toán trưởng, kế toán, hãng vận chuyển, job) |
| 🟦 Bầu dục xanh dương | Use case |
| 🟨 Khung vàng | Note — nguyên tắc thiết kế |
| `-.«include».->` / `-.«extend».->` | Quan hệ bao hàm / mở rộng |

> 📌 **Ghi rõ:** `UC1` (đặt COD khi tạo vận đơn) thuộc **`SHP-001`**, `UC3` (sinh OTP) do **hãng** thực hiện —
> `SHP-003` **chỉ** gọi và ghi vết. Chúng được vẽ ở đây vì nếu thiếu thì **không hiểu được** vòng đời số tiền.

---

## 3. Sơ đồ trạng thái (state machine)

### 3.1 Vòng đời **yêu cầu đổi COD** (`ShpCodAdjustments.Status`)

```mermaid
stateDiagram-v2
    [*] --> Requested : «CSKH gửi yêu cầu đổi có Reason»
    [*] --> PendingApproval : «ghi thẳng lúc INSERT - vượt ngưỡng, Setting trống, hoặc COD mới bằng 0»
    PendingApproval --> Requested : «có người duyệt hợp lệ - ghi ApprovedBy»
    PendingApproval --> Rejected : «người có quyền duyệt từ chối kèm Reason»
    Requested --> OtpSent : «hãng đã gửi OTP»
    Requested --> Confirmed : «hãng KHÔNG cần OTP»
    OtpSent --> Confirmed : «OTP đúng + đọc lại khớp»
    OtpSent --> OtpFailed : «hãng trả OTP_NOT_VALID, chưa chạm trần»
    OtpFailed --> OtpExpired : «quá OtpExpiresAtUtc - không gọi hãng»
    OtpFailed --> OtpSent : «thử lại trong cùng yêu cầu»
    OtpSent --> OtpExpired : «quá OtpExpiresAtUtc, hoặc lần sai chạm OtpMaxAttempts»
    OtpSent --> Unknown : «hãng timeout hoặc 5xx, 200 mà đọc lại không khớp, hoặc so-và-đặt CodAmount lệch E17»
    Requested --> Unknown : «hãng timeout hoặc 5xx, không gửi được OTP, đọc lại không khớp, so-và-đặt lệch E17, hoặc treo quá hạn»
    Requested --> Failed : «hãng từ chối dứt khoát - PermissionDenied, NotFound, StatusNotAllowed, AmountInvalid»
    OtpSent --> Failed : «hãng từ chối dứt khoát - PermissionDenied, NotFound, StatusNotAllowed, AmountInvalid»
    Unknown --> Confirmed : «đối soát xác nhận số mới»
    Unknown --> Failed : «đối soát thấy số CŨ, hoặc kế toán đóng thủ công - CodAmount không đổi»
    Confirmed --> [*]
    Failed --> [*]
    Rejected --> [*]
    OtpExpired --> [*]
```

### 3.2 Bảng chuyển trạng thái & guard — **mọi chuyển sai PHẢI NÉM LỖI, không im lặng**

| # | Từ | Sang | Guard | Ai được phép | Nếu vi phạm |
|---|---|---|---|---|---|
| 1 | *(INSERT)* — không qua dòng `Requested` trung gian (arch S10) | `PendingApproval` | **`ApprovedBy IS NULL`** **và** (`NewCodAmount = 0` (so bằng `QuyDong()` — **bất kể** giá trị ngưỡng, trần có giá trị hay trống, `D-599`; vượt trần số lần vẫn NÉM `0304` ở §1 bước 3 (b), trước guard này — E4, `D-624`; số không đổi đã ném `0308` ở bước 3 (c) — E18), **hoặc** `Cod.ApprovalThresholdAmount` (Setting tenant) **trống**, **hoặc** `\|New − Old\| > Cod.ApprovalThresholdAmount` (một ngưỡng chung cho tăng/giảm — `D-598`); trần `Cod.MaxAdjustmentsPerShipmentPerDay` trống cũng vào đây — `D-114`/P1). Yêu cầu đã có `ApprovedBy` **không bao giờ** được đánh giá lại về `PendingApproval` (kể cả ca về `0`) | hệ thống (lúc tạo yêu cầu) | — (đây là nhánh bình thường của A3, không ném; `0305` chỉ ở #2/#3) |
| 2 | `PendingApproval` | `Requested` | Người duyệt có quyền `.Approve` **và** (Setting `Cod.RequireDistinctApprover` **tắt** — mặc định code — **hoặc** người duyệt ≠ người tạo yêu cầu); guard **chỉ đọc Setting**, **không** tự đếm số người giữ `.Approve` — tenant bật khi ≥ 2 người giữ quyền, tắt khi 1 (`D-601`); ghi `ApprovedBy`/`ApprovedAtUtc`; luôn audit. `ApproveAdjustmentAsync` **tiếp tục** bước 5–7 (hoặc A1) trong cùng lời gọi, ngoài transaction (D8) | người có `.Approve` (mặc định admin tenant) | thiếu `.Approve` ⇒ lỗi phân quyền của ABP (`403`, không vào code) · yêu cầu không ở `PendingApproval` ⇒ `eCommerce:Shipping:0305` · tự duyệt khi Setting **bật** ⇒ `eCommerce:Shipping:0302` |
| 3 | `PendingApproval` | `Rejected` | Người có `.Approve` từ chối (`RejectAdjustmentAsync`) + `Reason` ≥ 10 ký tự; phát `CodAdjustmentFailedEto` | người có `.Approve` | thiếu `.Approve` ⇒ lỗi phân quyền của ABP (`403`) · sai trạng thái ⇒ `eCommerce:Shipping:0305` · `Reason` ngắn ⇒ `eCommerce:Shipping:0312` |
| 4 | `Requested` | `OtpSent` | `Cod.RequiresOtpToChangeCod = true` **và** hãng đã gửi OTP **và** `OtpAttemptCount = 0` | hệ thống | hãng cần OTP mà **không** gửi được ⇒ yêu cầu sang `Unknown` (#10) + `Discrepancy.CodAdjustUnknown`, rồi NÉM `eCommerce:Shipping:0307`; hãng từ chối dứt khoát ⇒ #19 |
| 5 | `Requested` | `Confirmed` | `Cod.RequiresOtpToChangeCod = false` **và** gọi hãng `200` **và** đọc lại khớp | hệ thống | `eCommerce:Shipping:0302` |
| 6 | `OtpSent` | `Confirmed` | OTP hợp lệ **và** `now ≤ OtpExpiresAtUtc` **và** `CanChangeCodInStatus(ShpShipments.Status hiện hành)` (đánh giá lại lúc xác thực: vận đơn có thể đã chuyển tiến nhiều bước sang `Delivered`/`Returned`/`Cancelled` khi yêu cầu đang `OtpSent` — `D-119`) **và** đọc lại khớp `QuyDong()` | CSKH (nhập OTP) | `eCommerce:Shipping:0303` (OTP/TTL) · `eCommerce:Shipping:0302` (trạng thái vận đơn không còn cho đổi — **0** lời gọi hãng) |
| 7 | `OtpSent` | `OtpFailed` | Hãng trả `OTP_NOT_VALID` **và** `OtpAttemptCount` (sau khi tăng) `< Cod.OtpMaxAttempts` | hệ thống | NÉM `eCommerce:Shipping:0303` sau khi ghi `OtpFailed` + `OtpAttemptCount++` (chạm trần ⇒ không vào đây mà đi #9 (b)) |
| 8 | `OtpFailed` | `OtpSent` | `OtpAttemptCount < Cod.OtpMaxAttempts` **và** `now ≤ OtpExpiresAtUtc` | CSKH | `now > OtpExpiresAtUtc` ⇒ đóng `OtpExpired` (#9 (a)) rồi NÉM `0303`, **0** lời gọi hãng. `OtpAttemptCount ≥ Cod.OtpMaxAttempts` không thể ở `OtpFailed` (lần chạm trần đã sang `OtpExpired` — #9 (b)); dữ liệu lệch vẫn gặp ⇒ xử lý như #9: `OtpExpired` + `0303` |
| 9 | `OtpSent` · `OtpFailed` | `OtpExpired` | (a) `now > OtpExpiresAtUtc` (**0** lời gọi hãng — chỉ so đồng hồ), **hoặc** (b) hãng trả `OTP_NOT_VALID` ở lần thử làm `OtpAttemptCount` **chạm** `Cod.OtpMaxAttempts` (từ `OtpSent`, không dừng ở `OtpFailed`) | hệ thống · job nhặt lại · `VerifyAsync` | (a) job: — (đóng tại chỗ); `VerifyAsync` thấy quá hạn ⇒ đóng rồi NÉM `0303` · (b) NÉM `eCommerce:Shipping:0306` (`429`), **chỉ** ở lần chạm trần. **Sau đó** mọi `VerifyAsync` trên `OtpExpired` (do (a) **hoặc** (b)) ⇒ **một** mã `0303`, **0** lời gọi hãng — ngoại lệ có chủ ý của #15 |
| 10 | `Requested`/`OtpSent` | `Unknown` | Hãng **timeout**/**5xx**/response không parse được; hoặc hãng báo **quota** (E14 — NÉM `eCommerce:Shipping:0311`, đúng 1 lời gọi); hoặc hãng cần OTP mà **không gửi được** OTP (#4 — NÉM `0307`); hoặc `Requested` treo quá `Cod.StaleRequestMinutes` (chưa biết hãng đã nhận hay chưa — job, ≤ 2 nhịp, NFR-011). `OtpSent` treo quá TTL **không** vào đây mà đi #9 | hệ thống · job | Ghi `Unknown` + `Discrepancy.CodAdjustUnknown` trong UoW riêng, **rồi** NÉM: timeout/5xx/không parse ⇒ `eCommerce:Shipping:0309` (`409`, E10) · quota ⇒ `0311` (`429`) · không gửi được OTP ⇒ `0307` (`400`). Job đóng `Requested` treo ⇒ **không** ném (log `Warning` + metric) |
| 11 | `Requested`/`OtpSent` | `Unknown` | 🚨 Hãng trả `200` nhưng **đọc lại** (D4) **không** thấy số mới / không đọc được (hãng chậm) — đọc lại diễn ra **trước** `Confirmed`, nên `Confirmed` (hấp thụ, #14) **không** bao giờ quay về `Unknown`. **Hoặc** đọc lại khớp nhưng so-và-đặt B3 `WHERE CodAmount = OldCodAmount` ảnh hưởng **0** dòng (E17, §8.1 #15) | hệ thống | **Ghi `Discrepancy`** (`CodAdjustNotApplied`; ca E17: `AmountMismatch` rồi NÉM `eCommerce:Shipping:0314`) — **cấm** sửa `CodAmount` |
| 12 | `Unknown` | `Confirmed` | Job đối soát (hoặc lần đối soát trong #18) đọc lại COD **của hãng** (không phải `CodAmount` của ta) = **số mới**; áp so-và-đặt `WHERE CodAmount = OldCodAmount` (§8.1 #15) | kế toán · job | lệch so-và-đặt ⇒ #17 |
| 13 | `Unknown` | `Failed` | Job đối soát đọc lại COD của hãng = **số cũ** (`OldCodAmount`) | kế toán · job | — |
| 17 | `Unknown` | *(giữ `Unknown`)* | (a) COD hãng **khác cả số cũ lẫn số mới**, (b) không đọc được, hoặc (c) COD hãng = số mới nhưng so-và-đặt #12 lệch: **không** tự chuyển; ghi `Discrepancy.AmountMismatch` (dedup theo `SHP-002` BR-013). Lối ra: nhịp đối soát sau thấy số cũ/mới (#13/#12) **hoặc** kế toán đóng thủ công (#18). `ResolveDiscrepancyAsync` của `SHP-002` chỉ đánh dấu dòng lệch đã xử lý, **không** chuyển yêu cầu (`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:538-540`) | job | — (không ném; log `Warning` + metric; **không** coi là thành công) |
| 18 | `Unknown` | `Failed` | Kế toán gọi `CloseUnknownAdjustmentAsync(adjustmentId, reason)` (A7): `Reason` ≥ 10 ký tự; trong khoá `shipping:cod-adjust:{tenantId}:{shipmentId}` chạy **một** lần `IShipmentCodReconciler.ReconcileAsync` (cùng code job): ra #12/#13 ⇒ trả kết quả đó, **không** đóng; vẫn #17 ⇒ nạp entity, method máy trạng thái `Unknown → Failed`, `UpdateAsync` + `xmin` (S5) + `ClosedBy`/`ClosedAtUtc` + `FailureReason` (= `Reason` đã che) + `CodAdjustmentFailedEto` cùng UoW. **Không** sửa `ShpShipments.CodAmount`/`ShpCodRecords.Amount`, **không** đóng `Discrepancy` (đóng riêng qua `ResolveDiscrepancyAsync` sau đối soát `REC-003`); giải phóng chỗ của BR-022. Gọi lặp sau khi đã `Failed` ⇒ `0302` (chống trùng bằng guard trạng thái, như #2/#3) | kế toán — quyền riêng `eCommerce.Shipping.Cod.CloseUnknown` (`SHP-003` khai, `D-562`; **không** phải `.Discrepancies.Resolve`) | thiếu `.Cod.CloseUnknown` (kể cả người có `.Discrepancies.Resolve`) ⇒ lỗi phân quyền của ABP (`403`) · yêu cầu không ở `Unknown` ⇒ `eCommerce:Shipping:0302` · `Reason` ngắn ⇒ `0312` · không giành khoá ⇒ `eCommerce:Lock:0001` · xung đột `xmin` ⇒ `0309` (#16) |
| 19 | `Requested`/`OtpSent` | `Failed` | Hãng **từ chối dứt khoát**: `ICodProviderClient` (`RequestOtpAsync`, `ChangeCodAsync` (A1) hoặc `ChangeCodWithOtpAsync`) trả `CodProviderOutcome` ∈ {`PermissionDenied`, `NotFound`, `StatusNotAllowed`, `AmountInvalid`} (E8/E9). Trong **một** UoW ngắn sau lời gọi (D8): nạp entity, method máy trạng thái `→ Failed` (NÉM nếu sai cạnh), `UpdateAsync` + `xmin` (xung đột ⇒ `0309`, S5) + `FailureCode` (mã NÉM bên dưới) + `FailureReason` (thông điệp hãng **đã che**) + `CodAdjustmentFailedEto` cùng UoW (outbox). **0** `Discrepancy` (hãng đã trả lời rõ — khác #10), **không** sửa `ShpShipments.CodAmount`, **0** retry (đúng 1 lời gọi hãng); dòng `Failed` hấp thụ ⇒ **giải phóng** chỗ partial UNIQUE BR-022 (vận đơn nhận yêu cầu mới ngay) | hệ thống | sau khi ghi `Failed`, NÉM theo outcome: `PermissionDenied`/`StatusNotAllowed` ⇒ `eCommerce:Shipping:0302` · `NotFound` ⇒ `eCommerce:Shipping:0301` · `AmountInvalid` ⇒ `eCommerce:Shipping:0308` · xung đột `xmin` ⇒ `0309` (#16) |
| 14 | `Confirmed` | **BẤT KỲ** | — | **KHÔNG AI** — trạng thái **hấp thụ** | `eCommerce:Shipping:0302` + log `Error` |
| 15 | `Failed` · `Rejected` · `OtpExpired` | **BẤT KỲ** | — | **KHÔNG AI** — **hấp thụ**; muốn làm lại ⇒ **tạo yêu cầu MỚI** (`RequestKey` mới; server cấp `AttemptNo` kế tiếp) | `eCommerce:Shipping:0302` (riêng `VerifyAsync` trên `OtpExpired` ⇒ `0303` — #9, để UI hiện "OTP hết hiệu lực, tạo yêu cầu mới") |
| 16 | Bất kỳ → bất kỳ | *(không đổi)* | Ghi chuyển trạng thái (nạp entity, method máy trạng thái, `UpdateAsync` + `xmin` — S5) gặp **xung đột đồng thời** (`xmin` lệch) | — | 🚨 **NÉM LỖI** `eCommerce:Shipping:0309` — **cấm** coi là thành công (`XC-002` BR-008 / E7) |

### 3.3 Vòng đời **số tiền COD** (`ShpCodRecords.Status`)

| Từ | Sang | Guard | Nếu vi phạm |
|---|---|---|---|
| `Pending` | `Collected` | **Dòng đối soát `REC-003` khớp** — tín hiệu **duy nhất** là `CodLineMatchedEto` (`D-123` (3), §7.2), đã ghi lên dòng (`ReconLineId`/`ReconMatchedAtUtc` ≠ null) — **và** `Shipment.Status = Delivered` **và** `Shipment.ConfirmedAtUtc ≠ null` (`SHP-002` **BR-004**). Trạng thái do hãng báo (webhook/đọc lại) chỉ là **tham khảo**, **không** đủ một mình (`D-114`/P4, Q7). Dòng khớp đến **trước** khi vận đơn được xác nhận ⇒ **không** lỗi: ghi `ReconLineId`/`ReconMatchedAtUtc`, giữ `Pending`, đánh giá lại khi vận đơn được xác nhận (khối dưới) | Số tiền/tiền tệ của ETO ≠ `Amount` (`QuyDong()`) ⇒ `eCommerce:Shipping:0310`, **0** ghi — **cấm** ghi "đã thu" từ webhook đơn thuần hoặc khi chưa có dòng `REC-003` khớp |
| `Pending` | `Cancelled` | Vận đơn `Cancelled` hoặc `Returned` | — |
| `Collected` | `Remitted` | Hãng xác nhận **đã chuyển tiền** (đối soát `REC-003`) | `eCommerce:Shipping:0310` |
| `Collected`/`Remitted` | `Reconciled` | Số tiền về tài khoản **khớp** `CodAmount` của ta (`QuyDong()`) | Lệch ⇒ **KHÔNG** sang `Reconciled`; ghi `Discrepancy` (`Kind = AmountMismatch`) |
| `Cancelled`/`Reconciled` | *(bất kỳ)* | — | **Hấp thụ** — `eCommerce:Shipping:0310` |

**Ai tạo và cập nhật dòng `ShpCodRecords`** (module chủ **ShippingHub**, cùng module nên đọc `ShpShipments` trực tiếp):

- **Tạo:** handler `IDistributedEventHandler<ShipmentCreatedEto>` (`ShipmentCreatedEto` do `SHP-001` §7.1 phát) tạo **một** dòng `Status = Pending`, `Amount = ShpShipments.CodAmount` (kể cả `0` — để đổi COD từ `0` lên số khác vẫn có dòng để cập nhật). Chống trùng: inbox + `IIdempotencyGuard` khoá `CodRecordCreate:{tenantId}:{shipmentId}`; hàng rào cuối UNIQUE `(TenantId, ShipmentId)` (§5.2). Thiếu dòng khi `Confirmed` (sự kiện tạo vận đơn chưa tới) ⇒ B3 **tạo** dòng `Pending` cùng UoW thay vì bỏ qua. **Quét bù (`D-629`, arch S6):** `ShipmentCreatedEto` là **thông báo** (`D-515` (2)) — mất ETO thì thiếu dòng vĩnh viễn ⇒ mỗi nhịp job đối soát COD, **theo từng tenant** (khuôn `ShipmentSubmitRetryJob`, 0 `IgnoreQueryFilters()`), chọn vận đơn có `ProviderTrackingCode IS NOT NULL` mà **không** có dòng `ShpCodRecords` (anti-join, theo trang, trần mỗi nhịp là hằng của job), mỗi vận đơn gọi **cùng** cửa tạo dòng của handler (`Amount`/`Currency`/`OrderId` đọc từ `ShpShipments`; vận đơn `Cancelled`/`Returned` ⇒ `Status = Cancelled`, ngược lại `Pending` — đúng `CASE` backfill §11); `23505` theo tên `UX_ShpCodRecords_TenantId_ShipmentId` ⇒ coi như đã có. **Không** chạy lại SQL backfill xuyên tenant. Log `Debug` trong vòng lặp, một dòng `Information` tổng khi số dòng bù > 0 (NFR-009). Kiểm: `TC-60` (f). ⬜ kế hoạch.
- **`Amount` theo COD hiện hành:** khi yêu cầu sang `Confirmed` (§1 bước 10, hoặc #12), B3 cập nhật `ShpCodRecords.Amount = ShpShipments.CodAmount` **cùng UoW**, `WHERE Status = Pending`; dòng đã `Collected`/`Remitted`/`Reconciled`/`Cancelled` ⇒ **không** đổi `Amount` (vận đơn ở trạng thái đó không cho đổi COD — A5/#4) và nếu vẫn xảy ra ⇒ `Discrepancy.AmountMismatch`. Nhờ vậy guard `Reconciled` ở trên (so với `CodAmount` của ta) không lệch giả sau mỗi lần đổi COD. Cùng câu `UPDATE` đặt `ReconLineId = NULL`, `ReconMatchedAtUtc = NULL`: dòng `REC-003` đã khớp với số **cũ** không còn là bằng chứng cho số mới (`REC-003` tự ghi lệch `LedgerChangedAfterImport` — `D-123` (4)).
- **`Pending → Collected` (`D-123` (3)) — ⬜ kế hoạch**, đi qua **một** guard riêng tư `ShipmentCodRecord.ChuyenSangCollected(shipment)` (dòng `Pending` + `ReconLineId ≠ null` + vận đơn `Delivered` + `ConfirmedAtUtc ≠ null` ⇒ `Collected`, `CollectedAtUtc = ReconMatchedAtUtc`), gọi từ **hai** hàm miền công khai: `GhiNhanDongDoiSoatKhop(lineId, matchedAtUtc, declaredMinor, ledgerMinor, currency, shipment)` (cửa 1) và `DanhGiaLaiKhiVanDonXacNhan(shipment)` (cửa 2 + quét bù của job). Cả hai trả `bool` "đã chuyển sang `Collected`"; **chỉ khi `true`**, tầng Application dựng `CodCollectedEto` (khuôn `ShipmentEtoFactory`) và ghi outbox **cùng UoW** (§7.1). **Cấm** `ExecuteUpdate`/`UPDATE` hàng loạt cho cạnh này — không phát được ETO theo dòng (Sales/`ACC-001` không nhận):
  1. **Handler `IDistributedEventHandler<CodLineMatchedEto>`** — 🔶 **WP-29 (`D-620`/`D-627`)**: ETO thuộc `REC-003` (chưa ký) nên WP-28 **không** dựng handler, **không** thêm `ProjectReference` tới `Reconciliation.*`; WP-28 chỉ dựng hàm miền `GhiNhanDongDoiSoatKhop` (unit test qua hàm), trong code sản phẩm không nơi nào gọi ⇒ `ReconLineId` luôn `NULL` ⇒ `Collected` **không** đạt được trong WP-28 (fail-closed, đúng `D-608`). (chống trùng §7.2). Thứ tự kiểm: dòng `ShpCodRecords` chưa có (sự kiện tạo vận đơn chưa tới) ⇒ tạo `Pending` từ `ShpShipments` cùng UoW (như B3); vận đơn không có ⇒ NÉM `0301` → inbox thử lại → DLQ · `Currency` ≠ `Currency` của dòng, hoặc `DeclaredAmountMinorUnits`/`LedgerAmountMinorUnits` ≠ `QuyDong(Amount)` ⇒ NÉM `0310`, **0** ghi → DLQ · dòng `Cancelled` ⇒ NÉM `0310` (hấp thụ) · dòng `Collected`/`Remitted`/`Reconciled` ⇒ no-op + log `Debug` (bản lặp batch v1/v2, không đổi `ReconLineId`) · dòng `Pending` ⇒ ghi `ReconLineId = LineId`, `ReconMatchedAtUtc = OccurredAtUtc` (batch `Version + 1` ghi đè dòng cũ), rồi **nếu** vận đơn `Delivered` **và** `ConfirmedAtUtc ≠ null` ⇒ `Collected` + `CollectedAtUtc = ReconMatchedAtUtc` + `CodCollectedEto` cùng UoW; **ngược lại giữ `Pending`, không NÉM** — DLQ **không** là cơ chế chờ.
  2. **Đánh giá lại khi vận đơn được xác nhận:** handler `IDistributedEventHandler<ShipmentDeliveredEto>` (ETO đã có — `ShipmentDeliveryEtos.cs:41`, chỉ dựng khi `Delivered` + `StatusSource = Reconciliation` + `ConfirmedAtUtc` có giá trị — `ShipmentEtoFactory.cs:145-167,223-228`) ⇒ nạp dòng `ShpCodRecords` của vận đơn + `Shipment`, gọi `DanhGiaLaiKhiVanDonXacNhan(shipment)`: không có dòng, `ReconLineId = null`, dòng không ở `Pending`, hoặc vận đơn chưa xác nhận ⇒ `false`, **0** ghi, **0** ETO, không lỗi. Vì ETO này là **thông báo** (`INotificationEvent`, mất không mất dữ liệu), **job đối soát COD** mỗi nhịp quét bù `Pending AND ReconLineId IS NOT NULL` có vận đơn `Delivered` + `ConfirmedAtUtc ≠ null` (index partial §5.2): **mỗi dòng một UoW `requiresNew`**, nạp entity và gọi **cùng** hàm `DanhGiaLaiKhiVanDonXacNhan` — trễ tối đa **1 nhịp** (NFR-010). Hai cửa (hoặc cửa và job) chạy cùng lúc trên một dòng ⇒ `RowVersion` (`xmin`) cho đúng một bên ghi; bên kia gặp lỗi tranh chấp ghi ⇒ handler để inbox thử lại, job bỏ dòng ở nhịp này (log `Debug`); lần sau thấy `Collected` ⇒ `false` ⇒ **không** phát `CodCollectedEto` lần hai.
  `CodLineMismatchedEto`/`CodLineResolvedEto` **không** nghe (lệch thuộc `REC-003` — `D-123` (3)). Kiểm: `TC-21`, `TC-63`, `TC-64`.

> ⚠️ **Trạng thái hấp thụ:** `Confirmed` (yêu cầu đổi), `Reconciled`/`Cancelled` (số tiền). Sau khi vào các trạng thái này,
> **mọi** chuyển khác **NÉM LỖI** — kể cả khi hãng báo ngược lại. Lý do: đây là các trạng thái **đã chạm tới tiền**;
> sửa ngược phải là **quy trình nghiệp vụ có người duyệt** (điều chỉnh/đối soát), **không** phải một lần bấm nút.
>
> 📌 **Bài học kế thừa** (`XC-002` §0 bảng bài học eShop, `XC-006` §3): guard **phải ném lỗi**, không được no-op im lặng —
> `SetPaidStatus()` của eShop chỉ hành động khi `StockConfirmed`, còn lại **rơi không dấu vết**. Ở đây, `SHP-003`
> **cố ý** đặt `Unknown` làm trạng thái **có dấu vết** thay vì "thử lại tới cùng".

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Sequence — đổi COD có OTP của GHN, và vì sao **đọc lại** là bắt buộc

```mermaid
sequenceDiagram
    participant CS as CSKH
    participant API as IShipmentCodAdjuster
    participant IDEM as IIdempotencyGuard
    participant DB as PostgreSQL
    participant GHN as GHN API
    participant SMS as SMS OTP cua GHN

    CS->>API: «POST cod-adjustments NewCodAmount + Reason»
    API->>API: «buoc 2 - kiem dau vao - quyen, RequestKey, so tien, tien te, cau hinh, Reason»
    API->>API: «buoc 3 - gianh khoa cod-adjust tenant shipment - khong duoc thi 409 Lock 0001»
    API->>IDEM: «ThucThiAsync CodAdjust tenant shipment requestKey»
    alt «TraVeKetQuaCu»
        IDEM-->>API: «tra ket qua cu - khong goi hang lan hai»
    else «DangXuLy»
        IDEM-->>API: «409 Messaging 0002 - client thu lai sau»
    else «XungDotPayload»
        IDEM-->>API: «409 Messaging 0001 - cung requestKey khac payload»
    else «DaThucThi - xuLy duoc chay»
        IDEM-->>API: «duoc phep»
        API->>DB: «tra dong theo IdempotencyKey moi trang thai»
        alt «co dong cung PayloadHash»
            API-->>CS: «tra ban ghi cu - 0 ghi, 0 goi hang»
        else «co dong khac PayloadHash hoac yeu cau mo khac RequestKey»
            API-->>CS: «409 Messaging 0001 hoac 409 Shipping 0313»
        else «khong co dong - yeu cau moi»
            API->>DB: «doc lai Shipment trong khoa - Status va CodAmount la Old»
            alt «a trang thai sai hoac b du tran hoac c New = Old - kiem dung thu tu a b c»
                API-->>CS: «NEM 0302 hoac 0304 hoac 0308 - 0 dong, 0 goi hang»
            else «qua a b c»
                Note over API: «d nguong vuot, nguong hoac tran trong, hoac ve 0 thi PendingApproval - khong nem»
                API->>DB: «buoc 4 - INSERT ShpCodAdjustments Requested hoac PendingApproval + outbox»
                alt «PendingApproval»
                    API-->>CS: «cho duyet - 0 goi hang»
                else «Requested»
                    API->>GHN: «update cod_amount KHONG co otp»
                    GHN->>SMS: «gui OTP toi so dien thoai dang ky»
                    GHN-->>API: «400 OTP_NOT_VALID - da gui OTP»
                    API->>DB: «Status OtpSent + OtpExpiresAtUtc KHONG luu OTP»
                    API-->>CS: «OTP da gui, hieu luc toi gio X»
                end
            end
        end
    end
    API->>API: «nha khoa cod-adjust - het request buoc 3 den 7»
    CS->>API: «POST cod-adjustments id verify otp»
    API->>API: «buoc 8 - gianh lai khoa cod-adjust tenant shipment»
    API->>GHN: «update cod_amount KEM otp»
    alt «timeout hoac 5xx hoac khong parse duoc - buoc 5 cung nhanh nay»
        GHN-->>API: «timeout hoac 5xx»
        API->>DB: «UoW rieng - Status Unknown + Discrepancy CodAdjustUnknown»
        API-->>CS: «409 Shipping 0309 - client doc lai yeu cau, dang doi soat»
    else «200 OK data null»
        GHN-->>API: «200 OK data null»
        Note over API: «200 KHONG du de ket luan - phai doc lai»
        API->>GHN: «GET order info doc COD hien tai»
        alt «doc lai khop QuyDong»
            API->>DB: «Status Confirmed + Shipment.CodAmount moi + outbox ETO»
        else «khong khop hoac khong doc duoc»
            API->>DB: «Status Unknown + Discrepancy CodAdjustNotApplied»
        end
    end
```

### 4.2 Luồng dữ liệu — bốn nguồn có thể **nói khác nhau** về cùng một số tiền COD

**Không áp dụng sơ đồ thứ 3 — lý do:** giới hạn **tối đa 3 sơ đồ** cho tài liệu này (2 sơ đồ đã dùng ở §2 và §3,
sơ đồ thứ 3 là sequence ở §4.1). Thay thế bằng bảng dưới đây — nội dung tương đương và **kiểm chứng được bằng SQL**:

| Nguồn | Ở đâu | Ai ghi | Có phải nguồn sự thật? | Nếu lệch với `Shipments.CodAmount` |
|---|---|---|---|---|
| **API hãng** (đọc lại) | hệ thống của hãng | hãng | ✅ **CÓ** (D1) | Lấy **của hãng**; ghi `Discrepancy` để giải trình chênh lệch |
| **Webhook trạng thái** | `ShpShipmentEvents.RawPayloadMasked` | hãng gửi | ❌ **KHÔNG** (`SHP-002` D1: webhook là **gợi ý**) | Ghi `Discrepancy.Kind = AmountMismatch`; **cấm** tự sửa |
| **DB của ta** | `ShpShipments.CodAmount` | hệ thống, qua `IShipmentCodAdjuster` (D9) | ❌ chỉ là **bản sao có dấu vết** | Là **đầu vào** để so, không phải chân lý |
| **Bảng kê/tiền về tài khoản** | `REC-003` | kế toán (file theo phiên) | ✅ cho **đối soát tiền thật** | Không khớp ⇒ **lệch thật** ⇒ phải điều tra (không thuộc `SHP-003`) |

> 🔴 **Ghi rõ cho tài liệu khác:** `ACC-001` (xuất liệu kế toán) **cấm** ghi nhận doanh thu COD chỉ dựa trên
> `ShpShipments.CodAmount`; **bắt buộc** dựa trên `ShpCodRecords.Status = Remitted/Reconciled` **kèm** dấu vết đối soát.
> Đây là ràng buộc **kế thừa trực tiếp** `SHP-002` **BR-004** và được kế toán trưởng xác nhận (xem §14.3).

**Chiến lược transaction:**

| Bước | Phạm vi | Ghi chú |
|---|---|---|
| **B1 — ghi ý định** | UoW **ngắn riêng**: `INSERT ShpCodAdjustments (Requested)` + outbox ETO | Phải **bền vững trước** khi gọi hãng — nếu không, yêu cầu "biến mất" mà OTP vẫn được gửi |
| **B2 — gọi hãng** | **NGOÀI** transaction/UoW (D8) | **Cấm** giữ transaction qua HTTP call |
| **B3 — ghi kết quả** | UoW **ngắn riêng**: chuyển trạng thái yêu cầu (nạp entity, method máy trạng thái, `UpdateAsync` + `xmin`) + `IShipmentCodLedgerRepository.TrySetCodAmountAsync` (so-và-đặt `CodAmount`) + outbox ETO — S5 | xung đột `xmin` ⇒ **NÉM LỖI** `0309` (§3.2 #16); so-và-đặt `0` dòng ⇒ E17 |
| **B4 — đối soát** | Mỗi vận đơn 1 UoW (hoặc lô nhỏ); gọi API hãng **ngoài** transaction | Kế thừa `SHP-002` **B3** |

---

## 5. Mô hình dữ liệu

### 5.1 ERD

**Không áp dụng sơ đồ ERD — lý do:** giới hạn **tối đa 3 sơ đồ Mermaid** cho tài liệu này (đã dùng ở §2, §3, §4.1).
Thay thế bằng **Data Dictionary** đầy đủ ở §5.2 (cột + index + ràng buộc) — đúng cách `SHP-002` §5.1 đã làm.

> ✅ **Hiện trạng (kiểm lại 18/12/2026 bằng đồ thị code):** module `ShippingHub` **đã có** (code `SHP-001`/`SHP-002`): 5 project trong
> [`eCommerce.slnx`](../../../eCommerce.slnx) (`:104-109`), có trong `[DependsOn]` host (`eCommerceHttpApiHostModule.cs:88-89`), model gọi **một lần**
> `ConfigureShippingHub(builder)` (`eCommerceDbContext.cs:532` → `ShippingHubDbContextModelCreatingExtensions.cs:37`). Bảng **đã có**: `ShpShipments`
> (entity `Shipment`; `CodAmount`/`CodCurrency` — `ShippingHubDbContextModelCreatingExtensions.cs:131-132`; `RowVersion` = `xmin` — `Shipment.cs:71-72`), `ShpDiscrepancies` (`ShipmentDiscrepancyKind` 0–5,
> `AmountMismatch = 3` — `ShipmentEventEnums.cs:36-55`); `ShipmentCreatedEto` đã phát (`ShipmentEtoFactory.cs:16-41`).
> ⬜ **Phần COD của `SHP-003` CHƯA CÓ**: grep `CodRecord|ShpCod|IShipmentCod|CodAdjust` trên mọi `*.cs` ⇒ **0 kết quả** ⇒ `ShpCodAdjustments`,
> `ShpCodRecords`, cột `ShpShipments.CodLastConfirmedAtUtc`, hai `Kind` `6`/`7` là **kế hoạch** (mở rộng `ConfigureShippingHub()` có sẵn — §11).
> `Order.CodAmount` (`decimal?`, [`Order.cs:121`](../../../modules/Sales/eCommerce.Sales.Domain/Order.cs)) **có** theo COD đã đổi (`D-117`, Q10 đã chốt): handler Sales + một hàm so-và-đặt trên `Order` (§7.1) — ⬜ kế hoạch, **0 cột mới** ở `Orders`.

### 5.2 Bảng & cột (Data Dictionary)

**Bảng `ShpShipments`** — *(do `SHP-001` tạo; `SHP-003` **chỉ đọc** `CodAmount`, `CodCurrency`, `OrderId`, `Status`, `ProviderTrackingCode`, `ConfirmedAtUtc`; thêm 1 cột + 1 index — §11)*

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant sở hữu | `IMultiTenant`; ⚠️ `NULL` = 1 tenant (`XC-004` F1) |
| `OrderId` | `uuid` | ✖ | đơn hàng liên quan | tham chiếu **mềm** (id, **không** navigation) |
| `ProviderCode` | `varchar(32)` | ✖ | `ghn`, `ghtk`, … | khớp `Provider` trong log `XC-005` §5.2 |
| `ProviderTrackingCode` | `varchar(64)` | ✔ | mã vận đơn do hãng cấp | `NULL` khi `Draft`/`Submitting`/`SubmitFailed`; unique partial `(TenantId, ProviderCode, ProviderTrackingCode) WHERE … IS NOT NULL` (`ShippingHubConsts.cs:80-81`) |
| `Status` | `int` | ✖ | trạng thái vận đơn | `SHP-002` §3.1 — **đầu vào** của guard §3.2 #4/#5 |
| `ConfirmedAtUtc` | `timestamptz` | ✔ | thời điểm trạng thái ảnh hưởng tiền được **xác nhận** | `SHP-002` **BR-004**; `null` ⇒ **chưa** được lập chứng từ |
| **`CodAmount`** | `numeric(18,4)` | ✖ | **số tiền thu hộ hiện hành** | ⭐ **chỉ** đổi qua `IShipmentCodAdjuster` (D9); setter **private** |
| **`CodCurrency`** | `char(3)` | ✖ | ISO-4217, mặc định `VND` | `XC-001` §5.2 |
| **`CodLastConfirmedAtUtc`** | `timestamptz` | ✔ | lần **đọc lại** xác nhận COD từ hãng | 🆕 `SHP-003` — căn cứ D4 |
| `ShippingFee` | `numeric(18,4)` | ✖ | phí vận chuyển | do `SHP-001` |
| `RowVersion` | `xmin` → `uint` | ✖ | optimistic concurrency | `IsRowVersion()` — **không** thêm cột thật |

**Bảng `ShpCodAdjustments`** — ⭐ **SỔ YÊU CẦU ĐỔI COD (APPEND-ONLY)** — **mở rộng của `SHP-003`**

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant | `IMultiTenant` + query filter; ⚠️ `NULL` = 1 tenant (`XC-004` F1, BR-019) — cùng `ShpShipments.TenantId` |
| `ShipmentId` | `uuid` | ✖ | vận đơn | tham chiếu mềm |
| `AttemptNo` | `int` | ✖ | **số thứ tự yêu cầu** của vận đơn, do **server** cấp tuần tự trong khoá lock | dùng để audit và đếm trần/ngày; **không** còn là thành phần khoá idempotency (khoá dùng `RequestKey` — D6) |
| `OldCodAmount` | `numeric(18,4)` | ✖ | số tiền **trước** khi đổi | snapshot = `ShpShipments.CodAmount` lúc tạo yêu cầu — **cấm** suy ra từ bảng khác; khi `Confirmed` phải còn **khớp** `ShpShipments.CodAmount` (so-và-đặt, §8.1 #15) |
| `NewCodAmount` | `numeric(18,4)` | ✖ | số tiền **muốn đổi thành** | phải là **số nguyên đồng** (lẻ ⇒ `0111` ở app, trước khi ghi dòng — E13); cột giữ `numeric(18,4)` cho khớp `Order.CodAmount` |
| `Currency` | `char(3)` | ✖ | ISO-4217 | ⚠️ **cấm** so sánh tiền bằng `==` |
| `Reason` | `varchar(512)` | ✖ | **lý do** — bắt buộc ≥ 10 ký tự | BR-08; **đã che** dữ liệu nhạy cảm |
| `Status` | `int` | ✖ | §3.1 (`Requested=0` · `PendingApproval=1` · `OtpSent=2` · `OtpFailed=3` · `OtpExpired=4` · `Confirmed=5` · `Unknown=6` · `Failed=7` · `Rejected=8`) | **chỉ** đổi qua guard; enum **chỉ thêm ở cuối** (`D-17`), CHECK bên dưới dùng đúng các số này nên đổi số = migration + sửa CHECK |
| `RequiresOtp` | `bool` | ✖ | hãng có bắt buộc OTP cho lần đổi này không | ⭐ **chụp lại cấu hình tại thời điểm gọi** — vì cấu hình có thể đổi (D2) |
| `OtpSentAtUtc` | `timestamptz` | ✔ | thời điểm hãng gửi OTP | |
| `OtpExpiresAtUtc` | `timestamptz` | ✔ | hạn hiệu lực OTP | = `OtpSentAtUtc + Cod.OtpTtlSeconds`; BR-05 |
| `OtpAttemptCount` | `int` | ✖ | số lần **thử** OTP | trần `Cod.OtpMaxAttempts`; BR-06 |
| 🔒 **`Otp`** | — | — | **KHÔNG TỒN TẠI CỘT NÀY** | 🚨 **BR-04/D10** — ghi rõ ở đây để không ai "tiện tay" thêm vào |
| `IdempotencyKey` | `varchar(160)` | ✖ | `CodAdjust:{tenantId}:{shipmentId}:{requestKey}` (`requestKey` = trường `RequestKey` trong body, 1–64 ký tự — `D-120`) | ⭐ `XC-002` BR-005/BR-007 |
| `PayloadHash` | `char(64)` | ✖ | SHA-256 payload **canonical** | phát hiện **xung đột khoá** (E12) |
| `ProviderRequestRef` | `varchar(128)` | ✔ | tham chiếu request phía hãng (nếu có) | ⚠️ **không** chứa OTP |
| `FailureCode` | `varchar(64)` | ✔ | mã lỗi nghiệp vụ | ví dụ `eCommerce:Shipping:0303` |
| `FailureReason` | `varchar(2048)` | ✔ | thông điệp hãng trả **đã che** | **cấm** log payload thô |
| `ConfirmedAtUtc` | `timestamptz` | ✔ | thời điểm hãng **xác nhận** (đọc lại khớp) | D4 |
| `ApprovedBy` / `ApprovedAtUtc` | `uuid` / `timestamptz` | ✔ | người duyệt yêu cầu `PendingApproval` (§3.2 #1–#2) | D5; tự duyệt chỉ bị cấm khi Setting `Cod.RequireDistinctApprover` bật (`D-601`) |
| `ClosedBy` / `ClosedAtUtc` | `uuid` / `timestamptz` | ✔ | kế toán đóng thủ công yêu cầu `Unknown` (§3.2 #18) | `null` ⇒ không đóng tay (job/hãng kết luận); lý do ghi ở `FailureReason` |
| `RequestedBy` / `RequestedAtUtc` | `uuid` / `timestamptz` | ✖ | ai yêu cầu, lúc nào | audit |
| `CorrelationId` | `varchar(64)` | ✔ | truy vết end-to-end | `XC-005` |
| `RowVersion` | `xmin` | ✖ | optimistic concurrency | chống 2 luồng cùng đổi |

> 🔒 **APPEND-ONLY:** các cột **`OldCodAmount`, `NewCodAmount`, `Reason`, `IdempotencyKey`, `PayloadHash`,
> `RequestedBy`, `RequestedAtUtc`** **cấm** `UPDATE`/`DELETE`. Chỉ **cột xử lý** (`Status`, `OtpAttemptCount`,
> `OtpSentAtUtc`, `OtpExpiresAtUtc`, `ConfirmedAtUtc`, `FailureCode`, `FailureReason`, `ApprovedBy`, `ApprovedAtUtc`, `ClosedBy`, `ClosedAtUtc`)
> được đổi, và **chỉ** khi `Status` **chưa** ở trạng thái hấp thụ ⇒ nạp entity, method máy trạng thái (NÉM nếu sai cạnh), `UpdateAsync` + `xmin` (S5);
> **`0` dòng** ⇒ **NÉM LỖI**.

**Bảng `ShpCodRecords`** — số tiền COD theo từng vận đơn + trạng thái thu/đối soát

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✔ | tenant | `IMultiTenant`; ⚠️ `NULL` = 1 tenant (BR-019) — cùng `ShpShipments.TenantId` |
| `ShipmentId` | `uuid` | ✖ | vận đơn | **unique** `(TenantId, ShipmentId)` |
| `OrderId` | `uuid` | ✖ | đơn | để đối soát ngược về Sales |
| `Amount` | `numeric(18,4)` | ✖ | số tiền COD **hiện hành** = `ShpShipments.CodAmount` (tạo lúc có vận đơn, cập nhật khi đổi COD `Confirmed` — §3.3) | ⚠️ `decimal`, **không bao giờ** `double` (`XC-001` BR-008) |
| `Currency` | `char(3)` | ✖ | ISO-4217 | |
| `Status` | `int` | ✖ | §3.3 (`Pending=0` · `Collected=1` · `Remitted=2` · `Reconciled=3` · `Cancelled=4`) | |
| `CollectedAtUtc` | `timestamptz` | ✔ | thời điểm dòng đối soát `REC-003` **khớp** (trạng thái hãng chỉ tham khảo — `D-114`/P4) | **bắt buộc** khi `Status = Collected` (CHECK) |
| `RemittedAtUtc` | `timestamptz` | ✔ | hãng chuyển tiền | |
| `ReconciledAtUtc` | `timestamptz` | ✔ | khớp tiền về tài khoản | |
| `ReconciledByRunId` | `varchar(32)` | ✔ | kỳ đối soát (`yyyyMMddHHmm`) | idempotency job |
| `ReconLineId` | `uuid` | ✔ | `LineId` của dòng `REC-003` **khớp** gần nhất (`CodLineMatchedEto` — `D-123` (3)); `NULL` = chưa có dòng khớp | tham chiếu luận lý, **không** FK (bảng thuộc `Reconciliation`); đặt lại `NULL` khi đổi COD `Confirmed` (§3.3) |
| `ReconMatchedAtUtc` | `timestamptz` | ✔ | `OccurredAtUtc` của `CodLineMatchedEto` đó | cùng có/cùng trống với `ReconLineId` (CHECK) |
| `RowVersion` | `xmin` | ✖ | concurrency | |

**Bảng `ShpDiscrepancies`** — *(do `SHP-002` định nghĩa; `SHP-003` **dùng lại**, **thêm 2 `Kind` mới)*

| `Kind` | Giá trị | Nguồn | Ý nghĩa |
|---|---|---|---|
| `AmountMismatch` | `3` | `SHP-002` | Số tiền COD ta giữ ≠ hãng báo (so bằng `QuyDong()`) |
| `CodAdjustNotApplied` | 🆕 `6` | **`SHP-003`** | Yêu cầu đổi COD báo `200` nhưng **đọc lại không** thấy số mới |
| `CodAdjustUnknown` | 🆕 `7` | **`SHP-003`** | Hãng timeout/5xx khi đổi COD ⇒ trạng thái **không xác định** (D11) |

**Index & ràng buộc** *(phần hay bị bỏ sót nhất — theo `docs/templates/feature-design-template.md:214`)*

| Bảng | Loại | Cột | Mục đích |
|---|---|---|---|
| `ShpCodAdjustments` | **UNIQUE** | `(TenantId, ShipmentId, AttemptNo)` — `NULLS NOT DISTINCT` | số thứ tự server cấp **không trùng** khi hai luồng cùng cấp (hàng rào cuối nếu Redis chết — §8.2 #7); `ProviderCode` **không** có trong bảng này (tra qua `ShpShipments`) |
| `ShpCodAdjustments` | **UNIQUE** | `(TenantId, IdempotencyKey)` — `NULLS NOT DISTINCT` | ⭐ **idempotency ở DB**: cùng `RequestKey` **không** sinh 2 yêu cầu; khớp `XC-002` BR-005 |
| `ShpCodAdjustments` | **UNIQUE, partial** | `(TenantId, ShipmentId) WHERE "Status" IN (0,1,2,3,6)` — `NULLS NOT DISTINCT` | ⭐ **BR-022/§8.1 #14**: tối đa **MỘT** yêu cầu chưa hấp thụ (`Requested`/`PendingApproval`/`OtpSent`/`OtpFailed`/`Unknown`) mỗi vận đơn; `23505` ⇒ NÉM `0313`. Số trạng thái theo bảng `Status` ở trên — đổi số ⇒ sửa index (D-17) |
| `ShpCodAdjustments` | INDEX | `(TenantId, Status, RequestedAtUtc)` | job nhặt lại yêu cầu **treo** (NFR-011) |
| `ShpCodAdjustments` | INDEX | `(TenantId, ShipmentId, RequestedAtUtc)` | lịch sử đổi COD của một vận đơn (màn hình CSKH) |
| `ShpCodAdjustments` | CHECK | `NewCodAmount >= 0 AND OldCodAmount >= 0` | bất biến tiền ở tầng DB |
| `ShpCodAdjustments` | CHECK | `Currency ~ '^[A-Z]{3}$'` | theo khuyến nghị `XC-001` §5.2 |
| `ShpCodAdjustments` | CHECK | `Status NOT IN (2,3) OR OtpSentAtUtc IS NOT NULL` | 🚨 **BR-03 ở tầng DB**: trạng thái OTP **bắt buộc** có dấu vết gửi |
| `ShpCodAdjustments` | CHECK | `Status NOT IN (2,3) OR RequiresOtp` | 🚨 chặn "có OTP" ở nơi hãng **không** cần OTP |
| `ShpCodAdjustments` | CHECK | `length(btrim(Reason)) >= 10` | BR-08 ở tầng DB |
| `ShpCodAdjustments` | CHECK | `Status <> 5 OR ConfirmedAtUtc IS NOT NULL` | 🚨 **BR-10 ở tầng DB**: `Confirmed` **bắt buộc** có bằng chứng xác nhận |
| `ShpCodRecords` | **UNIQUE** | `(TenantId, ShipmentId)` — `NULLS NOT DISTINCT` | 1 vận đơn ⇒ 1 dòng COD |
| `ShpCodRecords` | CHECK | `Amount >= 0` | |
| `ShpCodRecords` | CHECK | `Status <> 1 OR CollectedAtUtc IS NOT NULL` | chặn "đã thu" không có dấu vết |
| `ShpCodRecords` | CHECK | `("ReconLineId" IS NULL) = ("ReconMatchedAtUtc" IS NULL)` | cặp cột đối soát cùng có/cùng trống |
| `ShpCodRecords` | CHECK | `"Status" NOT IN (1,2,3) OR "ReconLineId" IS NOT NULL` | 🚨 **BR-14 ở tầng DB**: `Collected`/`Remitted`/`Reconciled` **bắt buộc** có dòng `REC-003` khớp (`D-114`/P4, `D-123`) |
| `ShpCodRecords` | INDEX, partial | `(TenantId, ShipmentId) WHERE "Status" = 0 AND "ReconLineId" IS NOT NULL` | job quét bù `Pending` đã khớp chờ vận đơn xác nhận (§3.3) |
| `ShpShipments` | INDEX, partial (**không** unique ⇒ không cần `NULLS NOT DISTINCT`) | `IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered` — `(TenantId, ProviderCode, ConfirmedAtUtc, Id) WHERE "Status" = 7 AND "ConfirmedAtUtc" IS NOT NULL` | 🆕 `D-125`: hỗ trợ `ICodLedgerReader` (§6.1) — lọc hãng + nửa khoảng `ConfirmedAtUtc` và sắp `(ConfirmedAtUtc, Id)` đi thẳng trên index, không sort; `7` = `ShipmentStatus.Delivered` (`ShipmentEnums.cs:18`). Nối sang `ShpCodRecords` bằng UNIQUE `(TenantId, ShipmentId)` có sẵn ở trên. Hằng `IxShipmentConfirmedDelivered` (59 ký tự) vào `ShippingHubConsts.IndexNames` + mảng `Plain` (`ShippingHubConsts.cs:126-131`) |
| `ShpShipments` | **UNIQUE**, partial — **có sẵn** (`SHP-001`), **không** thêm | `UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode` — `(TenantId, ProviderCode, ProviderTrackingCode) WHERE "ProviderTrackingCode" IS NOT NULL`, `NULLS NOT DISTINCT` (`ShippingHubConsts.cs:80-81,119`) | `D-563`: hỗ trợ `ICodLedgerReader.GetByTrackingCodesAsync` (§6.1) — `ProviderCode = @carrier AND ProviderTrackingCode = ANY(@codes)` đi trên index này, ≤ 1 vận đơn mỗi mã; nối `ShpCodRecords` bằng UNIQUE `(TenantId, ShipmentId)` ở trên ⇒ ≤ 1 phần tử mỗi mã. **0 index mới, 0 migration** cho method này |
| `ShpDiscrepancies` | *(không thêm index)* | — | Bảng và hai UNIQUE chống trùng (`(TenantId, ShipmentId, Kind, RunId)` + partial `WHERE ResolvedAtUtc IS NULL`) thuộc **`SHP-002`** §5.2 + BR-013; hai `Kind` mới của `SHP-003` đi qua **đúng** luật `RunId`/`LastSeenAtUtc` đó (job COD ghi `RunId = yyyyMMddHHmm`; luồng yêu cầu ghi `RunId = "adj:" + AdjustmentId.ToString("N")` — 36 ký tự, trong giới hạn `RunId` ≤ 40 của ctor `ShipmentDiscrepancy` (arch S11)) |

> ⚠️ **`NULLS NOT DISTINCT` (kế thừa `XC-004` F1):** hệ thống đang chạy **1 tenant** ⇒ `TenantId` **có thể là `NULL`**
> và mặc định của PostgreSQL là `NULLS DISTINCT` ⇒ unique index **mất tác dụng**. Ghi chú này **áp cho MỌI** unique index ở trên.
> **Khuôn của chính module:** `ShippingHub` khai `NULLS NOT DISTINCT` bằng annotation EF `HasAnnotation("Npgsql:NullsDistinct", false)`
> (`ShippingHubDbContextModelCreatingExtensions.cs:35,52-55`), index partial thêm `HasFilter(...)` (`:168-171`), CHECK bằng `HasCheckConstraint` (`:193-202`)
> ⇒ index + CHECK của SHP-003 khai **trong model EF**, migration do EF sinh (không SQL thô); `TC-04`/`TC-29`/`TC-49` (integration, DB thật) kiểm.
> `IIdempotencyGuard` **đã có** (`modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27`; bảng `MsgIdempotencyRecords`, unique
> `IX_MsgIdempotencyRecords_TenantId_Scope_KeyValue` — `MessagingDbContextModelCreatingExtensions.cs:14-17`) — xem §7.3 và §15.2 **F4**.

**SQL tham chiếu cho `D-125` + `D-563`** — index do EF sinh từ model (`HasIndex(...).HasFilter($"\"Status\" = {(int)ShipmentStatus.Delivered} AND \"ConfirmedAtUtc\" IS NOT NULL")`,
khuôn `ShippingHubDbContextModelCreatingExtensions.cs:168-171`); hai câu dưới chỉ để kiểm trên DB (D4 của doc-review) và là **đặc tả** câu đọc của hai method `ICodLedgerReader` (§6.1) — câu thứ hai (theo mã, `D-563`) **không** cần index mới.
Giá trị mẫu thay cho tham số; tenant đơn (`TenantId IS NULL`) — tenant thật dùng `= @tenantId`. 🔶 Chưa chạy (vai BA không có quyền `psql`) — DOCREV chạy trong `BEGIN … ROLLBACK`;
`ShpCodRecords` chưa có trong DB ⇒ phần đọc cần tạo bảng tạm cùng tên/cột §5.2 trong cùng giao dịch.

```sql
BEGIN;
CREATE INDEX "IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered"
    ON "ShpShipments" ("TenantId", "ProviderCode", "ConfirmedAtUtc", "Id")
    WHERE "Status" = 7 AND "ConfirmedAtUtc" IS NOT NULL;

-- Một trang của ICodLedgerReader: kỳ [01/12, 16/12) giờ VN, con trỏ = phần tử cuối trang trước, PageSize = 500 (+1 để biết HasMore)
SELECT s."Id" AS "ShipmentId", s."OrderId", s."ProviderTrackingCode" AS "TrackingCode",
       r."Amount", r."Currency", r."Status", s."ConfirmedAtUtc"
FROM "ShpShipments" s
JOIN "ShpCodRecords" r ON r."ShipmentId" = s."Id" AND r."TenantId" IS NULL
WHERE s."TenantId" IS NULL
  AND s."ProviderCode" = 'ghn'
  AND s."Status" = 7
  AND s."ConfirmedAtUtc" IS NOT NULL
  AND s."ConfirmedAtUtc" >= TIMESTAMPTZ '2026-12-01 00:00:00+07'
  AND s."ConfirmedAtUtc" <  TIMESTAMPTZ '2026-12-16 00:00:00+07'
  AND r."Amount" > 0
  AND r."Status" <> 4
  AND (s."ConfirmedAtUtc" > TIMESTAMPTZ '2026-12-05 03:00:00+00'
       OR (s."ConfirmedAtUtc" = TIMESTAMPTZ '2026-12-05 03:00:00+00'
           AND s."Id" > UUID '00000000-0000-0000-0000-000000000000'))
ORDER BY s."ConfirmedAtUtc", s."Id"
LIMIT 501;

-- GetByTrackingCodesAsync (D-563): MỘT câu cho cả lô ≤ 1000 mã; KHÔNG lọc s."Status", s."ConfirmedAtUtc", r."Status", r."Amount"
SELECT s."Id" AS "ShipmentId", s."OrderId", s."ProviderTrackingCode" AS "TrackingCode",
       r."Amount", r."Currency", r."Status", s."ConfirmedAtUtc"
FROM "ShpShipments" s
JOIN "ShpCodRecords" r ON r."ShipmentId" = s."Id" AND r."TenantId" IS NULL
WHERE s."TenantId" IS NULL
  AND s."ProviderCode" = 'ghn'
  AND s."ProviderTrackingCode" = ANY (ARRAY['GHN0001', 'GHN0002', 'KHONGCO']::text[])
ORDER BY s."ProviderTrackingCode", s."Id";
ROLLBACK;
```

---

## 6. Hợp đồng API

### 6.1 Application Service & Domain Service

| Mục | Giá trị |
|---|---|
| Interface (nội bộ) | `IShipmentCodAppService` — đặt tại `eCommerce.ShippingHub.Application.Contracts`. Đây là **interface thứ hai** mà `TC-53` của `SHP-001` cho phép theo danh sách đóng `{IShipmentAppService, IShipmentCodAppService}` (`D-118`, `D-116`): **không** khai method vận đơn (`CreateShipmentAsync`/`CancelShipmentAsync`/`EstimateOrderFeeAsync`/`EstimateCartFeeAsync`), chỉ method COD. `GetDiscrepanciesAsync`/`ResolveDiscrepancyAsync` **không** khai lại ở đây — dùng bản của `SHP-002` §6.1 (bảng dưới) |
| Implementation | `ShipmentCodAppService` — đặt tại `eCommerce.ShippingHub.Application` |
| Port (nghiệp vụ) | `IShipmentCodAdjuster` — **một cửa duy nhất** để đổi COD (D9); đặt ở `eCommerce.ShippingHub.Application` (nội bộ module, **không** ở Contracts — nhận DTO, không có bên gọi ngoài module; arch S8) |
| Port (hãng) | `ICodProviderClient` — đặt ở `eCommerce.ShippingHub.Domain` (namespace `eCommerce.ShippingHub.Carriers.Cod`, arch S8); **một implementation cho mỗi hãng**; chọn qua factory `ICodProviderClientFactory.TryGet(providerCode)` — `null` ⇒ `0101`. WP-28 **không** đăng ký client nào cho `ghn`/`ghtk` và **không** có adapter mô phỏng trong code sản phẩm — `FakeCodProviderClient` chỉ ở `test/` (`D-630`) |
| Repository | `ShpCodAdjustments`: entity + `RowVersion` = `xmin` theo khuôn module (nạp entity, method máy trạng thái NÉM nếu sai cạnh, `UpdateAsync` — xung đột ⇒ `0309`, §3.2 #16). `ShpShipments.CodAmount`: cổng `IShipmentCodLedgerRepository.TrySetCodAmountAsync(shipmentId, old, new, nowUtc)` = so-và-đặt theo **giá trị** (`ExecuteUpdate … WHERE CodAmount = @old`, §8.1 #15) — không dùng `xmin` để webhook `SHP-002` đổi `Status` cùng hàng không gây xung đột giả (arch S5) |
| `[Authorize]` | **cấp CLASS** (bắt buộc — `XC-004` BR-001). **Không** có ngoại lệ `[AllowAnonymous]` trong feature này (khác `SHP-002`) |

```csharp
// Minh hoạ chữ ký — tầng/namespace theo arch S8 (bảng trên): IShipmentCodAdjuster, IShipmentCodReconciler ⇒ Application;
// ICodProviderClient, CodProviderOutcome ⇒ Domain, namespace eCommerce.ShippingHub.Carriers.Cod; IShipmentCodLedgerRepository ⇒ Domain.

/// ⭐ MỘT CỬA DUY NHẤT để đổi COD (D9). Cấm module khác / script sửa CodAmount.
public interface IShipmentCodAdjuster
{
    /// Bước 1: ghi ý định + (nếu hãng cần OTP) yêu cầu hãng sinh OTP.
    Task<CodAdjustmentDto> RequestAsync(RequestCodAdjustmentDto input, CancellationToken ct = default);

    /// Bước 2: xác thực OTP bằng cách gọi hãng, rồi ĐỌC LẠI để xác nhận (D4).
    /// 🚨 `otp` KHÔNG được log, KHÔNG được lưu (BR-04).
    Task<CodAdjustmentDto> VerifyAsync(VerifyCodAdjustmentDto input, CancellationToken ct = default);

    /// Duyệt khi vượt ngưỡng, ngưỡng trống, hoặc NewCodAmount = 0 (D5, D-599). Tự duyệt bị cấm CHỈ khi Setting RequireDistinctApprover bật (mặc định tắt; D-601). Luôn audit.
    /// Sau khi ghi ApprovedBy (PendingApproval → Requested) CHÍNH lời gọi này chạy tiếp bước 5–7 (hoặc A1) ngoài transaction (D8) —
    /// ⇒ [UnitOfWork(isTransactional: false)] như RequestAsync/VerifyAsync; giành khoá shipping:cod-adjust trước khi gọi hãng.
    Task<CodAdjustmentDto> ApproveAsync(Guid adjustmentId, CancellationToken ct = default);

    /// Từ chối yêu cầu PendingApproval (→ Rejected, hấp thụ) kèm Reason ≥ 10 ký tự; 0 lời gọi hãng; phát CodAdjustmentFailedEto.
    Task<CodAdjustmentDto> RejectAsync(Guid adjustmentId, string reason, CancellationToken ct = default);

    /// Kế toán đóng thủ công yêu cầu Unknown mà job không tự kết luận được (§3.2 #17 → #18, A7): giành khoá shipping:cod-adjust,
    /// chạy MỘT lần IShipmentCodReconciler.ReconcileAsync; ra #12/#13 ⇒ trả kết quả đó; vẫn #17 ⇒ Unknown → Failed + ClosedBy,
    /// KHÔNG sửa CodAmount, KHÔNG đóng Discrepancy. [UnitOfWork(isTransactional: false)] (đối soát gọi hãng — D8).
    Task<CodAdjustmentDto> CloseUnknownAsync(Guid adjustmentId, string reason, CancellationToken ct = default);

    /// Đọc lại COD từ hãng cho một vận đơn (không đổi gì) — dùng cho đối soát.
    Task<CodSnapshotDto> ReadFromProviderAsync(Guid shipmentId, CancellationToken ct = default);
}

/// Hợp đồng với hãng — MỖI HÃNG MỘT IMPLEMENTATION.
/// 🚨 Vì sao là abstraction: GHN bắt buộc OTP, hãng khác có thể không; trần COD và
///    tập trạng thái cho phép đổi KHÁC NHAU. Nhét vào một class chung ⇒ hãng "dễ" nhất
///    quyết định thiết kế của TẤT CẢ.
public interface ICodProviderClient
{
    string ProviderCode { get; }

    /// Hãng có bắt buộc OTP để đổi COD không — ĐỌC TỪ CẤU HÌNH, không hard-code (D2).
    /// 🚨 `bool?`: null = CHƯA CẤU HÌNH ⇒ FAIL-CLOSED, NÉM 0101 (CarrierNotConfigured) TRƯỚC mọi lời gọi hãng. Cấm ánh null → false
    /// (false = "một bước, KHÔNG OTP" — sẽ MỞ thay vì ĐÓNG ngay khi CodChangeApiPath được điền mà cờ này còn trống).
    bool? RequiresOtpToChangeCod { get; }

    /// Trần COD của hãng (GHN: 5.000.000 VND theo tài liệu §7.3).
    long? MaxCodAmountMinorUnits { get; }

    /// Trạng thái vận đơn nào cho phép sửa COD (GHN: tập co lại theo trạng thái). Nhận enum có kiểu (arch S8).
    bool CanChangeCodInStatus(ShipmentStatus shipmentStatus);

    /// Bước 1 — yêu cầu hãng sinh OTP. Kết quả mang cờ "hãng ĐÃ gửi OTP" + CodProviderOutcome
    /// (từ chối dứt khoát ⇒ §3.2 #19 Failed; Unknown/QuotaExceeded ⇒ #10).
    Task<CodProviderOtpRequestResult> RequestOtpAsync(CodChangeRequest request, CancellationToken ct = default);

    /// Bước 2 — gửi OTP kèm yêu cầu đổi. ⚠️ KHÔNG trả OTP ra ngoài. `otp` bắt buộc, không rỗng.
    Task<CodProviderChangeResult> ChangeCodWithOtpAsync(CodChangeRequest request, string otp, CancellationToken ct = default);

    /// A1 — đổi MỘT bước khi RequiresOtpToChangeCod = false (không OTP, không tạo OTP giả). Gọi khi cờ != false ⇒ NÉM (lỗi lập trình).
    Task<CodProviderChangeResult> ChangeCodAsync(CodChangeRequest request, CancellationToken ct = default);

    /// Khả năng ĐỌC LẠI COD (D4) — adapter tự khai báo. Mặc định null = KHÔNG CÓ ⇒ NÉM 0101, không bao giờ Confirmed
    /// chỉ vì 200 OK (D-114/P5). GHN chỉ khai true sau khi chạy sandbox (Q2, R3-2).
    bool? SupportsReadBackCod { get; }

    /// Đọc lại COD hiện tại của vận đơn — BẮT BUỘC để xác nhận (D4). Gọi khi SupportsReadBackCod != true ⇒ NÉM.
    Task<CodProviderSnapshot> ReadCodAsync(string providerTrackingCode, CancellationToken ct = default);
}

/// Kết quả đổi COD — phân biệt RÕ "hãng từ chối" với "KHÔNG BIẾT" (D11).
public enum CodProviderOutcome
{
    Success = 0,            // hãng trả 200 — CHƯA đủ để kết luận (phải đọc lại)
    OtpInvalid = 1,         // OTP_NOT_VALID
    // 2–5: hãng TỪ CHỐI DỨT KHOÁT ⇒ yêu cầu sang Failed (§3.2 #19), 0 Discrepancy, CẤM retry, rồi NÉM mã ở cột phải
    PermissionDenied = 2,   // PERMISSION_DENIED_EDIT_COD ⇒ 0302
    StatusNotAllowed = 3,   // trạng thái vận đơn không cho sửa ⇒ 0302
    AmountInvalid = 4,      // vượt trần / số âm phía hãng ⇒ 0308
    NotFound = 5,           // không tìm thấy vận đơn / không thuộc tài khoản ⇒ 0301
    Unknown = 6,            // timeout / 5xx / không parse được ⇒ sang Unknown + CodAdjustUnknown, rồi NÉM 0309 (E10), đi ĐỐI SOÁT
    QuotaExceeded = 7       // hãng báo hết hạn mức API ⇒ NÉM 0311, đúng 1 lời gọi, sang Unknown (E14) — thêm ở cuối (D-17)
}

/// ShpCodAdjustments: KHÔNG có repository riêng — entity + RowVersion (xmin) theo khuôn module; xung đột ⇒ NÉM 0309 (§3.2 #16).
/// ShpShipments.CodAmount: một cổng so-và-đặt theo GIÁ TRỊ (arch S5).
public interface IShipmentCodLedgerRepository
{
    /// ExecuteUpdate … SET CodAmount = @new, CodLastConfirmedAtUtc = @now WHERE Id = @id AND CodAmount = @old.
    /// Trả số dòng: 1 ⇒ đã đặt; 0 ⇒ tầng trên đưa yêu cầu sang Unknown + AmountMismatch rồi NÉM 0314 (E17).
    Task<int> TrySetCodAmountAsync(
        Guid shipmentId, decimal oldCodAmount, decimal newCodAmount, DateTime nowUtc,
        CancellationToken ct = default);
}

public interface IShipmentCodReconciler
{
    Task<CodReconcileResult> ReconcileAsync(Guid shipmentId, CancellationToken ct = default);
    Task<CodReconcileBatchResult> ReconcileDueAsync(int maxCount, CancellationToken ct = default);
}
```

**Method của `IShipmentCodAppService`**

| Method | Input (DTO) | Output (DTO) | Permission | Ghi chú |
|---|---|---|---|---|
| `GetAsync` | `Guid shipmentId` | `ShipmentCodDto` | `eCommerce.Shipping.Cod.View` | đọc COD hiện hành + trạng thái |
| `GetAdjustmentsAsync` | `GetCodAdjustmentsInput` | `PagedResultDto<CodAdjustmentDto>` | `.View` | **chỉ đọc** (append-only ⇒ **không** có API sửa) |
| `RequestAdjustmentAsync` | `RequestCodAdjustmentDto` (gồm trường **bắt buộc** `RequestKey`, 1–64 ký tự) + header `Idempotency-Key` **tuỳ chọn** (bản sao) | `CodAdjustmentDto` | `.Adjust` | bước 1; **bắt buộc** `Reason` và `RequestKey` (thiếu, hoặc header ≠ body ⇒ `0315`, kiểm ở app service trước mọi ghi/gọi hãng — `D-120`); `[UnitOfWork(isTransactional: false)]` |
| `VerifyAdjustmentAsync` | `VerifyCodAdjustmentDto` | `CodAdjustmentDto` | `.Adjust` | bước 2; `Otp` **chỉ đi vào**, **không** ra; `[UnitOfWork(isTransactional: false)]` |
| `ApproveAdjustmentAsync` | `Guid adjustmentId` | `CodAdjustmentDto` | `.Approve` | vượt ngưỡng, ngưỡng trống, hoặc `NewCodAmount = 0` (D5, `D-599`); tự duyệt bị cấm khi Setting `Cod.RequireDistinctApprover` bật; luôn audit; chạy tiếp bước 5–7 (§3.2 #2); `[UnitOfWork(isTransactional: false)]` |
| `RejectAdjustmentAsync` | `Guid adjustmentId`, `string reason` | `CodAdjustmentDto` | `.Approve` | `PendingApproval → Rejected` (A6, §3.2 #3); luôn audit |
| `CloseUnknownAdjustmentAsync` | `Guid adjustmentId`, `string reason` | `CodAdjustmentDto` | `eCommerce.Shipping.Cod.CloseUnknown` (permission riêng của `SHP-003`, `D-562`) | `Unknown → Failed` do kế toán (A7, §3.2 #18); chạy **một** lần đối soát trước; **không** sửa `CodAmount`, **không** đóng `Discrepancy`; `[UnitOfWork(isTransactional: false)]`; luôn audit |
| `TriggerReconcileAsync` | `Guid shipmentId` | `CodReconcileResultDto` | `.Reconcile` | dùng **cùng** code với job ⇒ **không** có đường logic thứ hai |
| `GetDiscrepanciesAsync` · `ResolveDiscrepancyAsync` | — | — | `eCommerce.Shipping.Discrepancies.View` / `.Resolve` | **không khai lại** — dùng bản của `SHP-002` §6.1 và route `/api/v1/shipping/discrepancies` (`SHP-002` §6.2); màn hình COD chỉ lọc theo `Kind ∈ (AmountMismatch, CodAdjustNotApplied, CodAdjustUnknown)` |

**Hợp đồng ĐỌC sổ COD cho `REC-003` (`D-125`, `D-563`, BR-023) — ⬜ kế hoạch.** Hiện `ShippingHub.Application.Contracts` chỉ có lớp module khung, **chưa** có reader/DTO COD nào (`ShippingHubApplicationContractsModule.cs:4-16`; đồ thị code 18/12/2026: 0 ký hiệu `ShpCodRecords`/`CodRecord`/`ICodLedgerReader`).
`REC-003` gọi method **theo kỳ** để dựng snapshot `MissingInFile` của batch **có kỳ** (`rec-003` §1 Basic Flow bước 8 (ii)) và method **theo mã** để dựng snapshot (i) các mã vận đơn có trong file, bất kể đã xác nhận hay chưa (`rec-003` bước 8 (i), `D-123` (3)); cả hai là nợ `rec-003` §15.2 F13 (b) giao cho `SHP-003`. `rec-003` chỉ gọi "hợp đồng đọc của `ShippingHub.Application.Contracts`", **không** nêu tên method ⇒ tên dưới đây là của `SHP-003`.

```csharp
namespace eCommerce.ShippingHub.Cod;   // assembly eCommerce.ShippingHub.Application.Contracts

/// Đọc sổ COD — ĐÚNG HAI method. KHÔNG kế thừa IApplicationService ⇒ không có HTTP/route, không vào danh sách đóng
/// TC-53 của SHP-001; gọi in-process. Tenant = ICurrentTenant qua data filter IMultiTenant (cấm tắt filter); không nhận TenantId.
public interface ICodLedgerReader
{
    /// D-125: theo hãng + nửa khoảng ConfirmedAtUtc, chỉ Delivered đã xác nhận, theo trang (keyset).
    Task<CodLedgerPageDto> GetConfirmedDeliveredPageAsync(GetCodLedgerPageInput input, CancellationToken ct = default);

    /// D-563: theo hãng + danh sách mã vận đơn (1..1000), KHÔNG lọc trạng thái/xác nhận/số tiền; ≤ 1 phần tử mỗi mã; một câu SQL.
    Task<IReadOnlyList<CodLedgerEntryDto>> GetByTrackingCodesAsync(GetCodLedgerByTrackingCodesInput input, CancellationToken ct = default);
}

public sealed class GetCodLedgerPageInput
{
    public required string CarrierCode { get; init; }   // = ShpShipments.ProviderCode (REC-003 gọi là CarrierCode)
    public required DateTime FromUtc { get; init; }     // GỒM;      Kind phải Utc
    public required DateTime ToUtc { get; init; }       // KHÔNG gồm; FromUtc < ToUtc
    public DateTime? AfterConfirmedAtUtc { get; init; } // con trỏ = phần tử cuối trang trước; cùng có/cùng trống
    public Guid? AfterShipmentId { get; init; }         //   với AfterConfirmedAtUtc
    public int PageSize { get; init; } = 500;           // 1..1000
}

public sealed class GetCodLedgerByTrackingCodesInput  // D-563
{
    public required string CarrierCode { get; init; }                        // = ShpShipments.ProviderCode
    public required IReadOnlyCollection<string> TrackingCodes { get; init; } // 1..1000, khớp CHÍNH XÁC (ordinal), không trùng
}

public sealed class CodLedgerPageDto
{
    public required IReadOnlyList<CodLedgerEntryDto> Items { get; init; }
    public required bool HasMore { get; init; }         // true ⇒ gọi lại với con trỏ = Items[^1]
}

public sealed class CodLedgerEntryDto
{
    public required Guid ShipmentId { get; init; }
    public required Guid OrderId { get; init; }
    public required string TrackingCode { get; init; }          // ShpShipments.ProviderTrackingCode
    public required long CodAmountMinorUnits { get; init; }     // QuyDong(ShpCodRecords.Amount) — BR-009
    public required string Currency { get; init; }              // ShpCodRecords.Currency (ISO-4217)
    public required ShipmentCodRecordStatus Status { get; init; } // ShpCodRecords.Status — theo kỳ: luôn ≠ Cancelled; theo mã: có thể Cancelled
    public required DateTime? ConfirmedAtUtc { get; init; }     // ShpShipments.ConfirmedAtUtc — theo kỳ: luôn có (lọc D-125); theo mã: null = chưa xác nhận (D-563)
}
```

| Luật | Nội dung |
|---|---|
| Bộ lọc — **theo kỳ** (đúng `D-125` (2)) | cùng `TenantId` (data filter) **và** `ShpShipments.ProviderCode = CarrierCode` **và** `ShpShipments.Status = Delivered` **và** `FromUtc ≤ ConfirmedAtUtc < ToUtc` (nửa khoảng, **không** `BETWEEN`) **và** `ShpCodRecords.Amount > 0` **và** `ShpCodRecords.Status ≠ Cancelled`. Phần "mã vận đơn không có trong file / không có ở batch khác còn hiệu lực" là việc của `REC-003` (sổ của nó), **không** ở reader |
| Bộ lọc — **theo mã** (đúng `D-563` (2)) | cùng `TenantId` (data filter, cấm tắt) **và** `ShpShipments.ProviderCode = CarrierCode` **và** `ShpShipments.ProviderTrackingCode = ANY(@codes)` (so **chính xác** ordinal — chuẩn hoá trim/hoa-thường là việc bộ đọc file `REC-003`, **không** ở reader) **và** có dòng `ShpCodRecords` (JOIN như method theo kỳ). **Không** lọc `Shipment.Status`, `ConfirmedAtUtc`, `ShpCodRecords.Status` (trả cả `Cancelled`) hay `Amount` (trả cả `0`) — đúng "bất kể đã xác nhận hay chưa" của `D-123` (3); lọc ở reader sẽ biến dòng file của vận đơn huỷ/COD 0 thành `MissingInLedger` giả. Phân loại các dòng đó là việc của `CodReconciler` (`REC-003`) |
| Kết quả — **theo mã** (`D-563` (3)) | ≤ 1 phần tử mỗi mã nhờ UNIQUE có sẵn `UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode` + UNIQUE `(TenantId, ShipmentId)` của `ShpCodRecords` (§5.2) ⇒ **0 index mới, 0 migration**; mã không thấy ⇒ **vắng mặt** (không ném); `ORDER BY ProviderTrackingCode, ShipmentId` do DB; **một** câu SQL mỗi lời gọi (không N+1). `REC-003` gọi theo lô ≤ 1000 mã trong UoW của nó. Câu đọc: §5.2 |
| Thứ tự + trang — **theo kỳ** | `ORDER BY ConfirmedAtUtc, ShipmentId` (thứ tự do DB quyết — `uuid` so theo byte, **cấm** sắp lại phía .NET); keyset: có con trỏ ⇒ chỉ lấy `(ConfirmedAtUtc, ShipmentId) > (AfterConfirmedAtUtc, AfterShipmentId)`; đọc `PageSize + 1` dòng để đặt `HasMore`. Keyset thay `Skip/Take` vì dòng mới xác nhận giữa hai lần gọi không làm trang sau lặp/bỏ sót dòng đã có. Câu đọc + index: §5.2 |
| Đầu vào sai | **Theo kỳ:** `CarrierCode` rỗng/dài quá `ProviderCodeMaxLength` (32 — `ShippingHubConsts.cs:13`) · `FromUtc`/`ToUtc`/`AfterConfirmedAtUtc` có `Kind ≠ Utc` · `FromUtc ≥ ToUtc` · chỉ một nửa con trỏ · `PageSize ∉ [1, 1000]`. **Theo mã** (`D-563` (5)): `CarrierCode` rỗng/> `ProviderCodeMaxLength` · `TrackingCodes` null/rỗng/> 1000 phần tử · phần tử null/rỗng/toàn khoảng trắng/> `ProviderTrackingCodeMaxLength` (64 — `ShippingHubConsts.cs:22`) · phần tử trùng (ordinal). Cả hai ⇒ **NÉM** `ArgumentException`/`ArgumentOutOfRangeException` trước mọi truy vấn (lỗi lập trình của bên gọi, **không** phải mã `eCommerce:Shipping:*` — không đổi dải `0301`–`0315`, `TC-33`) |
| Tiền (cả hai method) | `CodAmountMinorUnits` quy qua **đúng** `ShippingMoney.ToVndMinorUnits` (`QuyDong()`, BR-009); dòng có phần lẻ (dữ liệu hỏng) ⇒ NÉM `0111`, **không** làm tròn, **không** trả trang/danh sách thiếu dòng. `Currency` trả nguyên — `REC-003` so tiền tệ như `CodLineMatchedEto` |
| Dữ liệu không thể có | **Theo kỳ:** vận đơn `Delivered` mà `ProviderTrackingCode IS NULL` ⇒ NÉM `InvalidOperationException` (fail-closed), **không** trả chuỗi rỗng. **Theo mã:** không xảy ra (lọc theo chính `ProviderTrackingCode`) |
| Ranh giới module | Hiện thực `CodLedgerReader` ở `eCommerce.ShippingHub.Application` (`ITransientDependency`, `AsNoTracking`, chạy trong UoW của bên gọi, **0** ghi, **0** khoá). `REC-003` chỉ tham chiếu `eCommerce.ShippingHub.Application.Contracts` (`rec-003` `TC-27`); **0** module ngoài đọc thẳng `ShpShipments`/`ShpCodRecords`. Không có permission riêng: không phải app service, không có route — quyền nằm ở app service gọi (`REC-003` `eCommerce.Reconciliation.Import`); BR-016 (`[Authorize]` cấp class) áp cho app service, không áp cho reader này (§9) |
| Kiểm | `TC-65` (theo kỳ: lọc, biên nửa khoảng, trang, tenant) · `TC-66` (hình dạng hợp đồng — đúng 2 method, `ConfirmedAtUtc` là `DateTime?`; đầu vào sai cả hai method; index trong model) · `TC-67` (theo mã: không lọc trạng thái, tenant/hãng, 1 SQL cho 1000 mã, `0111`) |

### 6.2 REST endpoint

| Method | Route | Auth | Permission | Mô tả |
|---|---|---|---|---|
| `GET` | `/api/v1/shipping/shipments/{id}/cod` | Bearer | `.View` | COD hiện hành của vận đơn |
| `GET` | `/api/v1/shipping/shipments/{id}/cod-adjustments` | Bearer | `.View` | lịch sử yêu cầu đổi (append-only) |
| `POST` | `/api/v1/shipping/shipments/{id}/cod-adjustments` | Bearer | `.Adjust` | **bước 1** — yêu cầu đổi, sinh OTP nếu hãng cần |
| `POST` | `/api/v1/shipping/cod-adjustments/{adjustmentId}/verify` | Bearer | `.Adjust` | **bước 2** — gửi OTP + đọc lại xác nhận |
| `POST` | `/api/v1/shipping/cod-adjustments/{adjustmentId}/approve` | Bearer | `.Approve` | duyệt yêu cầu `PendingApproval` (vượt ngưỡng / Setting trống / về `0`); chạy tiếp bước 5–7 |
| `POST` | `/api/v1/shipping/cod-adjustments/{adjustmentId}/reject` | Bearer | `.Approve` | từ chối yêu cầu `PendingApproval` (body `{ "reason": "…" }`) |
| `POST` | `/api/v1/shipping/cod-adjustments/{adjustmentId}/close-unknown` | Bearer | `.Cod.CloseUnknown` (`D-562`) | kế toán đóng yêu cầu `Unknown` (body `{ "reason": "…" }`) — §3.2 #18 |
| `POST` | `/api/v1/shipping/shipments/{id}/cod-reconcile` | Bearer | `.Reconcile` | đối soát ngay (chung code với job) |

> 📌 **Tiền tố `/api/v1/shipping` (`D-525`, theo `D-13`/`D-14`):** route thêm vào **cùng** controller tường minh `ShipmentController` (`src/eCommerce.HttpApi`) với `SHP-001`/`SHP-002`; không có bề mặt `/api/app/shipping` song song. Chỉ đổi tiền tố — đường con, verb, permission, DTO giữ nguyên.

Lệch tiền COD đọc/xử lý qua route của `SHP-002` (`GET /api/v1/shipping/discrepancies`, `POST /api/v1/shipping/discrepancies/{id}/resolve`, `.Discrepancies.View`/`.Resolve`) — `SHP-003` **không** thêm route thứ hai cho cùng bảng.

**Request mẫu — bước 1 (đổi COD, GHN cần OTP)**

```http
POST /api/v1/shipping/shipments/8f1c.../cod-adjustments HTTP/1.1
Authorization: Bearer <token>
Idempotency-Key: 6b1f2c3e-…   (tuỳ chọn, chỉ là bản sao của requestKey trong body — lệch ⇒ 0315)
Content-Type: application/json

{ "requestKey": "6b1f2c3e-…", "newCodAmount": 350000, "currency": "VND", "reason": "Khách xác nhận bớt 1 sản phẩm trong đơn" }
// requestKey: BẮT BUỘC, sinh MỘT lần khi mở form; retry gửi lại y nguyên — D6, D-120
```

**Response mẫu — bước 1**

```json
{
  "id": "c0d1...",
  "status": "OtpSent",
  "requiresOtp": true,
  "otpExpiresAtUtc": "2026-10-13T09:22:00Z",
  "message": "OTP đã gửi tới số điện thoại đăng ký của tài khoản hãng."
}
```

**Request mẫu — bước 2**

```http
POST /api/v1/shipping/cod-adjustments/c0d1.../verify HTTP/1.1
Authorization: Bearer <token>
Content-Type: application/json

{ "otp": "123456" }
```

> 🚨 **GHI RÕ:** trường `otp` **chỉ tồn tại trong request này**. Nó **không** được ghi vào DB, **không** được
> log, **không** được trả lại trong bất kỳ DTO nào, **không** được ghi vào `CorrelationId` hay `Reason`
> (`XC-005` BR-005/D6). Có **test quét mã nguồn** + kiểm DB thật (`TC-05`).

**Mã lỗi nghiệp vụ** (`ShippingHubErrorCodes` — **module tự sở hữu**, kế thừa `TaxErrorCodes`)

| Mã | HTTP | Khi nào | Thông điệp |
|---|---|---|---|
| `eCommerce:Shipping:0101` | `400` | **Dùng lại mã `CarrierNotConfigured` của `SHP-001`** (`ShippingHubErrorCodes.cs:12-13`, map `400` ở `eCommerceHttpApiHostModule.cs:540`) — cùng nghĩa "hãng chưa được cấu hình", không khai bản thứ hai: giá trị `Cod.*` `null`/rỗng, `RequiresOtpToChangeCod = null`, endpoint đổi/đọc lại `null`, adapter không khai khả năng đọc lại, Setting `Cod.OtpTtlSeconds`/`Cod.OtpMaxAttempts` trống khi hãng cần OTP, Setting `Cod.*` có giá trị mà không parse được (arch S9), không có `ICodProviderClient` đăng ký cho hãng (WP-28: mọi hãng — `D-630`) — **fail-closed**. Tenant lấy từ token (không từ URL như webhook) ⇒ tenant không có Setting `Cod.*` rơi vào chính nhánh này. **Không** dùng `0207` (`WebhookNotConfigured` — nghĩa riêng webhook, `:80-81`) | `Hãng vận chuyển {provider} chưa được cấu hình cho nghiệp vụ thu hộ.` |
| 🆕 `eCommerce:Shipping:0301` | `400` | Không tìm thấy vận đơn / vận đơn không thuộc tài khoản hãng của ta khi đổi COD qua API đồng bộ. **Mã riêng** của `SHP-003`, **không** dùng `0204` của `SHP-002` (webhook vẫn trả `200` — `SHP-002` D4; nghĩa HTTP khác). Khi do **hãng** trả `NotFound` (E9): yêu cầu **đã** sang `Failed` trước khi ném (§3.2 #19) | `Không tìm thấy vận đơn {trackingCode} của hãng {provider}.` |
| 🆕 `eCommerce:Shipping:0302` | `400` | Hãng/trạng thái **không cho** đổi COD · **không có quyền sửa COD ở tài khoản hãng** · tự duyệt yêu cầu của mình **khi Setting `Cod.RequireDistinctApprover` bật** · chuyển trạng thái sau **hấp thụ** · đóng thủ công yêu cầu **không** ở `Unknown` (§3.2 #18). Khi do **hãng** trả `PermissionDenied`/`StatusNotAllowed` (E8): HTTP vẫn `400` nhưng yêu cầu **đã đóng** `Failed` (§3.2 #19) — client tạo yêu cầu mới, không thử lại yêu cầu cũ | `Không thể đổi tiền thu hộ: trạng thái hoặc quy tắc duyệt hiện tại không cho phép.` |
| 🆕 `eCommerce:Shipping:0303` | `400` | OTP **sai** (GHN `OTP_NOT_VALID`, lần chưa chạm trần) · OTP **hết hạn** · **mọi** `VerifyAsync` trên yêu cầu đã `OtpExpired` (do TTL **hoặc** chạm trần — §3.2 #9) | `Mã OTP không đúng hoặc đã hết hiệu lực.` |
| 🆕 `eCommerce:Shipping:0304` | `429` | Vượt **trần số lần đổi** COD của vận đơn/ngày | `Vận đơn đã vượt số lần đổi tiền thu hộ cho phép trong ngày.` |
| 🆕 `eCommerce:Shipping:0305` | `409` | Duyệt/từ chối trên yêu cầu **không** ở `PendingApproval` (vượt ngưỡng tự nó **không** ném — A3). Người **thiếu** `.Approve` **không** ra mã này: `[Authorize]` cấp method chặn trước bằng lỗi phân quyền của ABP (`403`) — E6, §3.2 #2/#3. Map host `409` (`D-564` (1)) — kiểm qua HTTP ở `TC-68` | `Yêu cầu đổi tiền thu hộ không ở trạng thái chờ duyệt.` |
| 🆕 `eCommerce:Shipping:0306` | `429` | Lần sai OTP làm `OtpAttemptCount` **chạm** `Cod.OtpMaxAttempts` ⇒ yêu cầu sang `OtpExpired` (bị **khoá**) — **chỉ** ở lần đó; lần nhập sau ⇒ `0303` (§3.2 #9) | `Đã vượt số lần thử OTP. Vui lòng tạo yêu cầu mới.` |
| 🆕 `eCommerce:Shipping:0307` | `400` | Hãng **yêu cầu OTP** nhưng **không** sinh được OTP | `Không gửi được OTP tới số điện thoại đăng ký của tài khoản hãng.` |
| 🆕 `eCommerce:Shipping:0308` | `400` | Số tiền **âm** (kiểm trước `ToVndMinorUnits` — E1), **vượt trần** COD của hãng (E2), hoặc tiền tệ ≠ `ShpShipments.CodCurrency` (arch S9) — đều ở bước 2, **0** dòng. Số mới **trùng** số hiện tại (`QuyDong`, kể cả `0 → 0` — E18, `D-625`) — ở bước 3 trong `xuLy`, sau kiểm phát lại / `0313`, **0** dòng, **0** lời gọi hãng. Khi do **hãng** trả `AmountInvalid` (E8): yêu cầu **đã** sang `Failed` (§3.2 #19) | `Số tiền thu hộ không hợp lệ, trùng số hiện tại, hoặc vượt giới hạn của hãng.` |
| 🆕 `eCommerce:Shipping:0309` | `409` | Hai nghĩa, **một** việc phía client — tải lại yêu cầu: **(i)** **trạng thái hãng không xác định** (timeout/5xx/không parse — E10): yêu cầu **đã** sang `Unknown` + `CodAdjustUnknown` (commit) **trước** khi ném, job/kế toán sẽ đối soát; **(ii)** **xung đột `xmin` khi ghi chuyển trạng thái** `ShpCodAdjustments` (S5: nạp entity + method máy trạng thái + `UpdateAsync` + `xmin` — `SHP-003-arch.md` §5.2; hai `VerifyAdjustmentAsync` đồng thời — `TC-17`; `CloseUnknownAdjustmentAsync` gặp dòng vừa bị luồng khác đổi). Chuỗi kiểm **trước** INSERT của yêu cầu mới (khoá → tra phát lại → `0313` → `0302` → `0304` → `0308` → duyệt → INSERT, §1 bước 3–4) **không** ra `0309` — INSERT trùng ánh `23505` về `0313` hoặc đọc lại như tra phát lại (arch §5.1 9 (g)); `0309` chỉ xuất hiện khi dòng đã có. Ở (ii) luồng kia đã đổi yêu cầu (có thể đã `Confirmed`), **không** có đối soát nào chạy vì ca này. Thông điệp vì vậy **trung tính**, không hứa "sẽ đối soát"; nghĩa cụ thể nằm ở log (`ErrorCode` + `AdjustmentId` + trạng thái đọc lại — §13). **Có** lộ qua HTTP ⇒ **bắt buộc** `options.Map(…, 409)` ở host như mọi mã `03xx` (mã không map ⇒ ABP trả `403` bị hiểu là "không có quyền" — `ShippingHubErrorCodes.cs:7`) | `Yêu cầu đổi tiền thu hộ vừa thay đổi hoặc chưa xác định được kết quả từ hãng; vui lòng tải lại yêu cầu để xem trạng thái.` |
| 🆕 `eCommerce:Shipping:0310` | `400` | Lệch tiền khi đối soát (`CodLineMatchedEto` có `DeclaredAmountMinorUnits` **hoặc** `LedgerAmountMinorUnits` ≠ `QuyDong(Amount)` — `D-564` (7), `TC-63` (c)) · ghi "đã thu"/"đã nộp" không đủ điều kiện đối soát (§3.3) | `Số tiền thu hộ không khớp với dữ liệu của hãng hoặc chưa đủ điều kiện đối soát.` |
| 🆕 `eCommerce:Shipping:0311` | `429` | Hãng báo **hết hạn mức API (quota)** khi đổi COD — đúng 1 lời gọi, yêu cầu sang `Unknown` (E14; chưa xác minh quota thật — Q4) | `Hãng vận chuyển đang giới hạn số lần gọi, hệ thống sẽ đối soát lại.` |
| `eCommerce:Shipping:0111` | `400` | **COD lẻ** (có phần thập phân) — do **`SHP-001`** khai trong `ShippingHubErrorCodes` (`CodKhongLaSoNguyenVnd`), `SHP-003` **dùng lại**, không khai bản thứ hai (E13; `D-114`/Q11) | `Tiền thu hộ phải là số nguyên đồng.` |
| 🆕 `eCommerce:Shipping:0312` | `400` | `Reason` thiếu / < 10 ký tự (yêu cầu đổi, từ chối, đóng thủ công `Unknown`) — **mã riêng**, không dùng chung `0310` (E5) | `Lý do phải có ít nhất 10 ký tự.` |
| 🆕 `eCommerce:Shipping:0313` | `409` | Vận đơn **đã có** yêu cầu đổi COD chưa hấp thụ với `RequestKey` khác (E16; partial UNIQUE `23505` cũng ánh về mã này) | `Vận đơn đang có một yêu cầu đổi tiền thu hộ chưa hoàn tất.` |
| 🆕 `eCommerce:Shipping:0314` | `409` | Khi `Confirmed`, `ShpShipments.CodAmount` ≠ `OldCodAmount` — so-và-đặt thất bại, yêu cầu đã sang `Unknown` (E17) | `Tiền thu hộ của vận đơn đã thay đổi; hệ thống sẽ đối soát lại.` |
| 🆕 `eCommerce:Shipping:0315` | `400` | Thiếu/rỗng/> 64 ký tự trường `RequestKey` trong body, **hoặc** header `Idempotency-Key` có mà ≠ body, ở bước 1 (E15; ném ở app service trước mọi ghi/gọi hãng — `D-120`) | `Thiếu mã chống gửi trùng của yêu cầu.` |
| `eCommerce:Messaging:0001` | `409` | `PayloadConflict`: cùng `IdempotencyKey` + **khác** `PayloadHash` (`XC-002` BR-006; `MessagingErrorCodes.cs:14`, gắn bởi `IdempotencyGuard.cs:115-116`). Cả ca **ngoài** guard: POST lặp sau khi guard ghi `ThatBai` mà dòng `ShpCodAdjustments` cùng `IdempotencyKey` có `PayloadHash` khác (§1 bước 3, E12) ⇒ ShippingHub ném bằng hằng bản sao chuỗi, 0 token `MessagingErrorCodes` (khuôn `D-504`, ranh giới `D-515` (1)); **không** thêm mã | `Xung đột khoá chống trùng — cần điều tra thủ công.` |
| `eCommerce:Messaging:0002` | `409` | `DangXuLy`: hai yêu cầu **đồng thời** cùng khoá (`MessagingErrorCodes.cs:17`) — client thử lại sau, **không** điều tra | `Yêu cầu đang được xử lý, vui lòng thử lại.` |
| `eCommerce:Lock:0001` | `409` | Không giành được khoá phân tán (`XC-003` §6.2) | `Tài nguyên đang được xử lý bởi tiến trình khác, vui lòng thử lại.` |

> ✅ **Dải mã chia theo trăm (`D-114` R0 `SHP-001`-Q7; `shp-001` §6.3):** `SHP-001` = `01xx` · `SHP-002` = `02xx` · **`SHP-003` = `03xx`** · `SHP-004` = `04xx`, cùng khai trong **một** class `ShippingHubErrorCodes`.
> `SHP-003` khai `0301`–`0315` và **map HTTP cả 15 mã** trong khối `options.Map` của host (`eCommerceHttpApiHostModule.cs:540-565`, cùng khuôn `01xx`/`02xx`); **dùng lại** `0101` và `0111` (chủ: `SHP-001`) — **không** khai bản thứ hai (tránh đúng lỗi `XC-003` F2/F4). Bản v0.1–v0.3 dùng `0004`/`0007`/`0016`–`0025` (dải cũ) — đã đổi toàn bộ.
> `0301` **khác** `0204` có chủ ý: cùng tình huống "không tìm thấy vận đơn" nhưng webhook (`SHP-002`) trả `200` còn API đồng bộ (`SHP-003`) trả `400` — hai nghĩa HTTP ⇒ hai mã. ✅ Đã chốt giữ `0301` riêng, **không** gộp `0204` (`D-120`/Q14: gộp buộc đổi hợp đồng `SHP-002` §6.2 vì `AbpExceptionHttpStatusCodeOptions.Map` gắn một mã với một HTTP status).

### 6.3 Cấu hình — JSON hãng (chưa xác minh — Q1/Q2) và Setting (giá trị go-live người đã chốt) — **không hard-code tham số của hãng** (BR-02)

```jsonc
{
  "ShippingHub": {
    // CHỈ cấu hình HÃNG (ShippingHubOptions). Ngưỡng vận hành (nhịp job đối soát COD, hạn yêu cầu treo) KHÔNG ở đây:
    // là Setting `ShippingHub.*` — bảng dưới JSON (quy ước ShippingHubSettingNames.cs:6)
    "Providers": {
      "ghn": {
        "Enabled": true,
        "HasSignature": true,                 // SHP-002: GHN có chữ ký
        "Cod": {
          // ⭐ Cấu hình THAY CHO hard-code (D2) — giá trị dưới đây lấy từ TÀI LIỆU GHN (§7.3)
          "Enabled": true,
          "RequiresOtpToChangeCod": true,     // GHN: LUÔN luồng 2 bước OTP (D3) — cấm đặt false chỉ vì updateCOD không nêu otp, tới khi R3-2 (Q2) trả lời
          "MaxCodAmount": 5000000,            // GHN: tối đa 5.000.000 VND — chỉ trần hãng, không trần nội bộ (D-596); chưa đo sandbox (Q2)
          "MinCodAmount": 0,
          // OtpTtlSeconds + OtpMaxAttempts KHÔNG nằm ở đây: là Setting theo tenant (bảng dưới JSON) — R3 SHP-003-Q3 (đổi lúc chạy, không deploy)
          // ApprovalThresholdAmount + MaxAdjustmentsPerShipmentPerDay KHÔNG nằm ở đây: là Setting theo tenant (bảng dưới JSON)
          "CodChangeApiPath": null,           // 🔒 option KHÔNG có mặc định; null/rỗng ⇒ NÉM 0101. Điền từ tài liệu GHN sau sandbox (Q2)
          "CodReadApiPath": null              // bước ĐỌC LẠI (D4); null ⇒ adapter không khai khả năng đọc lại ⇒ NÉM 0101 (D-114/P5)
        }
      },
      "ghtk": {
        "Enabled": true,
        "HasSignature": false,                // 🚨 SHP-002: GHTK KHÔNG có HMAC
        "Cod": {
          "Enabled": true,
          "RequiresOtpToChangeCod": null,     // ⚠️ CHƯA KIỂM CHỨNG (Q1 §15.1) — null ⇒ FAIL-CLOSED (bool? — §6.1), không cho đổi
          "MaxCodAmount": null,               // ⚠️ CHƯA KIỂM CHỨNG
          "CodChangeApiPath": null,           // GHTK fail-closed: đổi COD = null ⇒ NÉM 0101 (Q1, R3-1)
          "CodReadApiPath": null
        }
      }
    }
  }
}
```

> ⚠️ **Quy tắc fail-closed (kế thừa `SHP-002` BR-007):** giá trị `null`/rỗng ở `Cod.*` ⇒ **KHÔNG** cho đổi COD
> ⇒ `eCommerce:Shipping:0101` (`CarrierNotConfigured`). **Cấm** mặc định "cho phép" khi thiếu cấu hình.
>
> 🔒 **Không có adapter COD mô phỏng (`D-630`):** mục `Cod` **không** có cờ mô phỏng; cờ `AllowSimulation` của `SHP-001` (`D-532` #4) **không** áp sang COD. WP-28 không đăng ký `ICodProviderClient` nào ⇒ trên Dev mọi POST đổi COD trả `0101`, **0** dòng `ShpCodAdjustments`. `FakeCodProviderClient` chỉ ở `test/`. Lý do: adapter mô phỏng trả `Success` + đọc lại = số mới sẽ đổi `ShpShipments.CodAmount` **không** qua hãng — đúng điều BR-001 cấm. 🔶 Nợ có chủ `fe`/`qa`: E2E đầu-cuối luồng đổi COD + OTP khi có sandbox GHN (R3-2), chặn release.

**Setting** (`D-114`/P1+M4+P12; **không** thuộc cấu hình hãng — đổi được lúc chạy, không deploy). Năm dòng `Cod.*` đầu là Setting **theo tenant** do kế toán điền (tên rút gọn; tên đầy đủ do BE đặt theo `coding-conventions.md`); hai dòng `ShippingHub.Cod.*` cuối là Setting **vận hành** ghi tên đầy đủ

| Setting | Kiểu | Mặc định code | Ý nghĩa khi trống / tắt · giá trị go-live (người chốt 22/12/2026) |
|---|---|---|---|
| `Cod.ApprovalThresholdAmount` | `decimal` VND (số nguyên đồng) | **TRỐNG** | trống ⇒ **mọi** lần đổi vào `PendingApproval` (§3.2 #1). Go-live: `2.000.000` đ (`D-597`, §15.1a K2); một ngưỡng chung cho tăng/giảm (`D-598`). `NewCodAmount = 0` luôn `PendingApproval` dù ngưỡng là bao nhiêu (`D-599`) |
| `Cod.MaxAdjustmentsPerShipmentPerDay` | `int` | **TRỐNG** | trống ⇒ không so trần, **mọi** lần đổi vào `PendingApproval`; có giá trị và bị vượt ⇒ `0304`. Đếm mọi yêu cầu đã ghi dòng (kể cả `Rejected`/`OtpExpired`/`Failed` — D6); "ngày" = ngày lịch giờ Việt Nam (UTC+7). Go-live: `3` (`D-600`, §15.1a K5); quota thật của hãng chưa xác minh (Q4) |
| `Cod.RequireDistinctApprover` | `bool` | **tắt** | tắt ⇒ người có `.Approve` được duyệt yêu cầu của chính mình; bật ⇒ tự duyệt ⇒ `0302`. **Luôn** audit cả hai trường hợp. Go-live (`D-601`, §15.1a K6): tenant **bật** khi có ≥ 2 người giữ `.Approve`, **tắt** khi chỉ 1 (admin tenant duyệt); đặt lúc cấu hình tenant — code **không** tự đếm người giữ quyền (khuôn Setting `false` mặc định: `LoyaltySettingDefinitionProvider.cs:18,54`) |
| `Cod.OtpTtlSeconds` | `int` | **TRỐNG** | trống ⇒ **fail-closed** `0101` trước mọi lời gọi hãng (hãng bắt OTP mà ta không biết hạn ⇒ không cho bắt đầu). Go-live: `300` (`D-602`, §15.1a K7) — 🔶 **chưa xác minh với hãng** (Q3, R3-2), không được dài hơn hạn OTP thật của hãng; là Setting để đổi không cần deploy (R3 `SHP-003-Q3`) |
| `Cod.OtpMaxAttempts` | `int` | **TRỐNG** | trống ⇒ **fail-closed** `0101`. Go-live: `5` (`D-603`, §15.1a K8) — 🔶 giới hạn riêng của hãng **chưa xác minh** (Q3); lần sai **chạm** trần ⇒ `OtpExpired` + `0306`, lần nhập sau ⇒ `0303` (BR-006) |
| `ShippingHub.Cod.StaleRequestMinutes` | `int` | `15` (**chưa đo**) | **Setting vận hành** (tên đầy đủ, khuôn `ShippingHubSettingNames` + mặc định ở `ShippingHubSettingDefinitionProvider` — `ShippingHubSettingNames.cs:4-6`), **không** thuộc `ShippingHubOptions`: `Requested` quá hạn ⇒ job đưa `Unknown` + `Discrepancy` (§3.2 #10, NFR-011). Người chốt `15` (`D-604`, §15.1a K9) |
| `ShippingHub.Cod.ReconcilePeriodSeconds` | `int` | `900` (**chưa đo**) | **Setting vận hành** — nhịp **riêng** của job đối soát COD (D11); **không** dùng chung `ShippingHub.ReconcilePeriodSeconds` của job trạng thái `SHP-002` (`ShippingHubSettingNames.cs:21,55`) ⇒ đổi nhịp COD không đổi nhịp `SHP-002`. Người chốt `900` (`D-605`, §15.1a K10) |

> 🚨 Mặc định **code** giữ như cột "Mặc định code" (trống/tắt — `D-114`/P1+P12, R3 `SHP-003`-Q3; `D-597`: khi chưa đặt vẫn trống ⇒ fail-closed). Giá trị go-live do người chốt (`D-596`…`D-605`) là số **đặt cho tenant** lúc go-live, **không** seed trong migration (§11 mục 9). Permission `eCommerce.Shipping.Cod.Approve` mặc định cấp cho **admin tenant** (§9).
> **Chặn release** tới khi tenant go-live đã đặt các Setting trên và kế toán duyệt lô M4 `D-562`…`D-590` (§14.3, biên bản `gd3-3` dòng 6, 10).

### 6.4 Cấu hình bắt buộc khác (đã có trong code — kiểm chứng)

| Hạng mục | Nội dung | Bằng chứng trong repo |
|---|---|---|
| Tiền tố khoá lock | `AbpDistributedLockOptions.KeyPrefix = "ecommerce:"` — **đã cấu hình** | [`eCommerceHttpApiHostModule.cs:222,237`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs) (ABP ghép `KeyPrefix + tên`, không dấu phân cách — `:229`) |
| Provider lock + fail-open | `RedisDistributedSynchronizationProvider` + `AbortOnConnectFail = false` — **đã cấu hình** | [`eCommerceHttpApiHostModule.cs:251,254`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs) |
| Unit of Work | `TransactionBehavior = Auto` — **đã cấu hình** (⇒ UoW ngầm có transaction, xem D8/BR-018) | [`eCommerceHttpApiHostModule.cs:94`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs) |
| `CorrelationId` | `app.UseCorrelationId()` — **đã cấu hình** | [`eCommerceHttpApiHostModule.cs:466`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs) |
| Health check | `/health-status` — **đã cấu hình** | [`eCommerceHttpApiHostModule.cs:508`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs) |
| Metric phát thật | `eCommerceMetricNames` (16 tên, `:16-78`) + `All` (`:81`) + `eCommerceMetricTags.Allowed` (`:212`) — **đã có** | [`eCommerceMetrics.cs`](../../../shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs) |
| Outbox/Inbox | ✅ **đã bật** — `eCommerceDbContext : IHasEventOutbox, IHasEventInbox` + `ConfigureEventOutbox()`/`ConfigureEventInbox()` | [`eCommerceDbContext.cs:35,378-379`](../../../src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs); test khoá: `test/eCommerce.Tests/CrossCutting/OutboxInboxBatBuocTests.cs:24` |
| `IIdempotencyGuard` | ✅ **đã có** — `ThucThiAsync(IdempotencyKey, payloadJson, xuLy)`; khoá `IdempotencyKey.Cua(scope, value)` | [`IdempotencyGuard.cs:27-34`](../../../modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs) · [`IdempotencyModels.cs:15,32`](../../../modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyModels.cs) |

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện phát ra (ETO)

| ETO | Phát khi | Trường dữ liệu | Ai tiêu thụ | Phân loại · Idempotent? |
|---|---|---|---|---|
| `CodAdjustmentRequestedEto` | Ghi yêu cầu đổi COD (`Requested` hoặc `PendingApproval`) | `EventId`, `OccurredOn`, `AggregateId = AdjustmentId`, `AggregateVersion = AttemptNo`, `TenantId`, `ChannelCode`, `CorrelationId` + `ShipmentId`, `OrderId`, `ProviderCode`, `OldCodAmount`, `NewCodAmount`, `Currency`, `Reason`, `RequestedBy` | **Notifications** (báo CSKH — `NOT-*` tối thiểu, `D-70`). Sales **không** đổi trạng thái đơn theo sự kiện này (`D-08`: trục do `SAL-003` điều khiển) | **THÔNG BÁO** (`INotificationEvent`, `D-628`) · ✅ qua `IIdempotencyGuard`, khoá `CodAdjust:{adjustmentId}` |
| `CodAdjustmentConfirmedEto` | `Status = Confirmed` — **có bằng chứng đọc lại** (D4) | như trên + `ConfirmedAtUtc`, `OtpAttemptCount` (⚠️ **không** có OTP) | **Sales** (cập nhật `Order.CodAmount` theo `D-117` — xem khối dưới) · **ACC-001** (điều chỉnh số phải thu — công nợ/xuất liệu, `D-03`) · **REC-003** | **THÔNG BÁO** (`INotificationEvent`, `D-628`) · ✅ khoá `CodAdjustConfirmed:{tenantId}:{adjustmentId}` (phía Sales: inbox + `IIdempotencyGuard`) |
| `CodAdjustmentFailedEto` | `Status ∈ (Failed, Rejected, OtpExpired)` — kể cả `Failed` do kế toán đóng thủ công (§3.2 #18) và `Failed` do hãng từ chối dứt khoát (§3.2 #19) | như trên + `FailureCode`, `FailureReason` (**đã che**) | **Notifications** (báo CSKH) | **THÔNG BÁO** (`INotificationEvent`, `D-628`) · ✅ |
| `CodCollectedEto` | `ShpCodRecords.Status = Collected` | `ShipmentId`, `OrderId`, `Amount`, `Currency`, `CollectedAtUtc`, `ProviderCode`, `CorrelationId` | **Sales** · **ACC-001** — **không** `REC-003` (tiếng vọng của chính `CodLineMatchedEto`, nghe lại là ping-pong — `D-123` (4)) | **THÔNG BÁO** (`INotificationEvent`, `D-628`) · ✅ khoá `CodCollected:{tenantId}:{shipmentId}` |
| ~~`CodDiscrepancyFoundEto`~~ ⇒ **dùng lại `ShipmentDiscrepancyFoundEto`** của `SHP-002` (đã có `Kind` + số tiền kỳ vọng/thực tế/tiền tệ; arch S3 — **không** khai ETO mới) | Ghi `Discrepancy` mới qua `ShipmentDiscrepancyWriter` (khi `Inserted`) | như `SHP-002` §7.1, `Kind ∈ (AmountMismatch, CodAdjustNotApplied, CodAdjustUnknown)` | **REC-003** · **Notifications** (email kỹ thuật — `XC-005` Q3) | theo `SHP-002` · ✅ theo `SHP-002` §5.2 + BR-013: unique `(TenantId, ShipmentId, Kind, RunId)` + partial lệch chưa xử lý; chỉ phát khi **tạo dòng mới** (cập nhật `LastSeenAtUtc` không phát lại) |

> 📌 **Phân loại 4 ETO COD (`D-628`, arch S4):** `CodAdjustmentRequestedEto`, `CodAdjustmentConfirmedEto`, `CodAdjustmentFailedEto`, `CodCollectedEto` là **THÔNG BÁO** (`eCommerce.Kernel.Events.INotificationEvent`, khuôn `D-515` (2)): mọi trường nghiệp vụ có cột nguồn ghi **cùng transaction** (`ShpCodAdjustments`, `ShpShipments`, `ShpCodRecords`) ⇒ mất ETO không mất dữ liệu DB không có; publish `useOutbox: true` trong UoW đổi trạng thái; **0** `IEventCoverageProbe` (ShippingHub bị cấm namespace đó — `D-515` (1)). **Danh sách trường bao** (không có cột nguồn, liệt kê **đích danh** trong test trường→cột): `EventId`, `OccurredOn` (cả 4 ETO) và `CorrelationId` của `CodCollectedEto` (`ShpCodRecords` không có cột này). Thêm trường ngoài danh sách mà không có cột ⇒ test đỏ ⇒ xin DEC phân loại lại. Fail-closed giữ ở **phía consumer** (NÉM ⇒ inbox thử lại → DLQ) + `TC-38` (build-time: `CodAdjustmentConfirmedEto` ≥ 1 handler Sales). Đường bắt kịp: Sales — nợ `D-626` (4) (CR `SAL-003`); `ACC-001` — `D-538` (3); `REC-003` — WP-29, đọc qua `ICodLedgerReader`.
>
> 📌 **Sales tiêu thụ `CodAdjustmentConfirmedEto` (`D-117`, Q10)** — ⬜ kế hoạch, làm trong **WP-28 lát `W28-2f`** (`D-626`); đặc tả hàm `Order` + mã lỗi đã chép vào CR `SAL-003` (`docs/features/sales/sal-003-state-machine-4-truc.md` §7.5); chưa có trong code (mẫu có sẵn: `modules/Sales/eCommerce.Sales.Application/OrderPaymentStatusHandler.cs:12-51`):
> 1. **Handler** mới `IDistributedEventHandler<CodAdjustmentConfirmedEto>` ở `eCommerce.Sales.Application`; `OrderPaymentStatusHandler` **chỉ** là khuôn cấu trúc lớp/đăng ký handler — **khác** nó: handler COD mở UoW `requiresNew`, qua `IIdempotencyGuard`, và **NÉM** (không `Log` + `return`) khi không thấy đơn hoặc lệch số (mục 3). ETO đặt ở `eCommerce.ShippingHub.Application.Contracts/Events` (như `PaymentEvents.cs`) ⇒ Sales chỉ tham chiếu **Contracts** của ShippingHub, ShippingHub chỉ tham chiếu `Sales.Application.Contracts` (`D-108`) — không vòng. Chống trùng: inbox + `IIdempotencyGuard` khoá `CodAdjustConfirmed:{tenantId}:{adjustmentId}`.
> 2. **Một hàm mới trên `Order`** (tên gợi ý `CapNhatCodTheoVanDon(Money codCu, Money codMoi, Guid adjustmentId)`) — cửa **duy nhất** đổi `CodAmount` theo vận đơn. Kiểm: COD mới **âm** ⇒ NÉM (cùng luật `DatVanChuyen`, `Order.cs:300-305`); tiền tệ ETO ≠ `Order.Currency` ⇒ NÉM; **so-và-đặt**: `CodAmount` hiện tại phải **bằng** `OldCodAmount` (so bằng `Money`, không `==`), lệch ⇒ NÉM mã mới cuối dải lỗi `Order` — `eCommerce:Order:0013` (gán ở CR `SAL-003`, `D-626`; §15.2 F8). `CodAmount = null` **không** quy về `0`: coi là lệch ⇒ NÉM (cùng cách `SHP-001` đọc COD khi gửi hãng — `null` ≠ `0`, NÉM `0109`).
> 3. **NÉM ⇒** inbox thử lại → DLQ (consumer fail-closed: NÉM, không nuốt lỗi; ETO là thông báo theo §6.2 — `D-628`). Hai lần đổi đến sai thứ tự tự lành khi thử lại (lần sau chỉ áp được khi lần trước đã áp). **Không thấy đơn ⇒ NÉM** (outbox bên phát đã commit, NÉM không rollback chứng cứ nào).
> 4. **Dấu vết** = `ShpCodAdjustments` append-only (`OldCodAmount`/`NewCodAmount`/`Reason`/`AdjustmentId`) + log `Information` có `AdjustmentId`, `OrderId` + audit ABP của `Order`. **Không** ghi `OrderStatusHistory` (bảng là trục trạng thái `int FromStatus/ToStatus` — `OrderStatusHistory.cs:24-31`).
> 5. Sales **không** đổi trạng thái đơn (`D-08`) và **không** phát ETO COD mới (ACC-001/REC-003 đã nghe thẳng `CodAdjustmentConfirmedEto` ⇒ phát lại = điều chỉnh phải thu hai lần). Sau khi đổi, vận đơn `Generation` mới (`D-109`) đọc COD mới từ đơn qua hợp đồng Sales (`SHP-001`).
> Test: `TC-35`…`TC-39`.
>
> 📌 **Cơ chế:** outbox của ABP + relay (`XC-002` §6.3) — **đã bật** (`eCommerceDbContext.cs:35,378`; §6.4). ETO ghi vào outbox **cùng UoW** với lần đổi trạng thái (B1/B3 §4.2), không phát trực tiếp (`XC-002` BR-002).
> 📌 **Báo cáo (`D-47`/`D-48`):** các ETO COD **không** là nguồn doanh thu — REP-001 không tiêu thụ chúng để tính doanh thu (doanh thu = Σ thành tiền dòng chứng từ bán − chiết khấu chứng từ; COD là hình thức thu tiền). Nếu cần báo cáo tiền COD ⇒ đi read-model riêng, thuộc tài liệu báo cáo.
> 📌 **`D-45`:** consumer nào cần ghi điểm/công nợ khách từ ETO COD **phải** qua `ICustomerLedger` cùng UoW — SHP-003 không tự ghi.

### 7.2 Sự kiện / webhook **nhận vào**

| Nguồn | Loại | Xác thực | Chống trùng bằng | Nếu xử lý lỗi? | Thứ tự đến |
|---|---|---|---|---|---|
| **Webhook trạng thái có kèm số tiền COD** (GHN/GHTK) | `webhook` | **do `SHP-002`** (IP allowlist + `HashToken` + tenant theo path) | `UNIQUE (TenantId, ProviderCode, ProviderEventId)` + `IIdempotencyGuard` — **đã định nghĩa ở `SHP-002`** | Lưu `ShipmentEvents` + `FailureCode`; log `Warning`; metric; **job nhặt lại** | ⚠️ **CÓ THỂ SAI THỨ TỰ** ⇒ `SHP-002` guard #14 |
| **Kết quả đổi COD trả về muộn / bất đồng bộ** | `poll` (job đối soát COD) | nội bộ | `IIdempotencyGuard` khoá `CodReconcile:{providerCode}:{runId}` + unique `ShpDiscrepancies` của `SHP-002` (`(TenantId, ShipmentId, Kind, RunId)` + partial lệch chưa xử lý, §5.2) | thử lại nhịp sau; **0** dòng ⇒ ném lỗi | ❌ không cần |
| **Job nhặt lại yêu cầu COD treo** | `schedule` | nội bộ | chuyển trạng thái qua entity + `xmin` (S5; không tạo bản ghi mới) | thử lại; `AttemptCount` tăng | ❌ |
| **`ShipmentCreatedEto` của `SHP-001`** (tạo dòng `ShpCodRecords`, §3.3) | `event` (outbox → inbox) | nội bộ | inbox + `IIdempotencyGuard` khoá `CodRecordCreate:{tenantId}:{shipmentId}` + UNIQUE `ShpCodRecords (TenantId, ShipmentId)` | NÉM ⇒ inbox thử lại → DLQ; ETO là thông báo ⇒ mất thì job đối soát COD quét bù dòng thiếu mỗi nhịp qua **cùng** cửa tạo dòng (`D-629`, §3.3, `TC-60` (f)) | ❌ (tạo dòng, không phụ thuộc thứ tự) |
| 🔶 **WP-29 (`D-620`/`D-627`)** — **`CodLineMatchedEto` của `REC-003`** (WP-28 **không** dựng handler/`ProjectReference`; `D-123` (3); khai ở `Reconciliation.Application.Contracts/Events` — ⬜ chưa có trong code; `ShippingHub.Application` thêm `ProjectReference` **chỉ** tới Contracts đó, Contracts không tham chiếu ShippingHub ⇒ không vòng) — `Pending → Collected` (§3.3) | `event` (outbox → inbox) | nội bộ | inbox + `IIdempotencyGuard` khoá `CodLineRecon:{tenantId}:{lineId}:Matched` (đúng khoá `REC-003` §7.1); handler mở UoW `requiresNew`; hàng rào cuối: guard `WHERE Status = Pending` + CHECK `ReconLineId` §5.2 | Lệch tiền/tiền tệ, dòng `Cancelled`, không thấy vận đơn ⇒ NÉM (`0310`/`0301`) → inbox thử lại → DLQ (fail-closed). Vận đơn **chưa** xác nhận ⇒ **không** lỗi: ghi `ReconLineId`, giữ `Pending` | ⚠️ **CÓ THỂ đến trước** khi vận đơn `Delivered` + `ConfirmedAtUtc` ⇒ ca bình thường, xử lý ở §3.3 (không DLQ) |
| **`ShipmentDeliveredEto` của `SHP-002`** (`ShipmentDeliveryEtos.cs:41`) — đánh giá lại `Pending` đã khớp | `event` (outbox → inbox) | nội bộ | inbox; nạp dòng + gọi `DanhGiaLaiKhiVanDonXacNhan` (§3.3) — lặp ⇒ `false`, **0** ghi, **0** `CodCollectedEto`; ghi đồng thời với cửa 1/job ⇒ `RowVersion` (`xmin`) cho một bên thắng, bên kia thử lại thấy `Collected` ⇒ không phát lần hai | NÉM ⇒ inbox thử lại; ETO là thông báo (`INotificationEvent`) ⇒ mất thì **job đối soát COD** quét bù ≤ 1 nhịp qua **cùng** hàm (§3.3); `CodCollectedEto` ghi outbox cùng UoW **chỉ** khi hàm trả `true` | ❌ (chỉ đọc trạng thái hiện hành) |

> 🚨 **CẢNH BÁO (kế thừa `SHP-002`):** webhook **KHÔNG** đủ để kết luận "đã thu tiền COD".
> Với **GHTK không có HMAC**, một webhook giả có thể khai `Collected` ⇒ làm **sai sổ COD**.
> ⇒ Bắt buộc: `ShpCodRecords` **chỉ** sang `Collected` khi `Shipment.ConfirmedAtUtc ≠ null` **và** dòng đối soát `REC-003` **khớp** —
> đây là **guard tầng ứng dụng** (§3.3, `TC-21`); kết quả đọc lại từ hãng chỉ là **tham khảo** (`D-114`/P4, Q7 đã chốt).
> DB chỉ chặn được hai điều: `Status = Collected` mà thiếu `CollectedAtUtc`, và `Collected`/`Remitted`/`Reconciled` mà thiếu `ReconLineId` (CHECK ở §5.2, `TC-64`) — một CHECK không đọc được bảng khác nên phần `Delivered` + `ConfirmedAtUtc` vẫn là guard ứng dụng.

### 7.3 Gọi API **ra ngoài** — ⭐ **trích dẫn tài liệu chính thức**

| NCC | Endpoint | Auth | Tham số then chốt | Nguồn |
|---|---|---|---|---|
| **GHN — đổi COD (kèm OTP)** | `POST https://online-gateway.ghn.vn/shiip/public-api/v2/shipping-order/update` | header `Token` + `ShopId` | `order_code` · `cod_amount` · 🔑 **`otp`** — *"One-time code, **required only when changing `cod_amount`**. GHN sends it to your account's registered phone. A wrong/missing code fails with `OTP_NOT_VALID`"* | [GHN — Update Order](https://developer.ghn.vn/en/docs/order/update) |
| **GHN — endpoint đổi COD RIÊNG** | `POST https://online-gateway.ghn.vn/shiip/public-api/v2/shipping-order/updateCOD` | header `Token` + `ShopId` | `order_code` · `cod_amount` (**Int**, *"Maximum `5,000,000`"*, *"`0` clears the COD"*) — ⚠️ **tài liệu KHÔNG nêu `otp` cho endpoint này** | [GHN — Update COD of Order](https://developer.ghn.vn/en/docs/order/update-cod) |
| **GHN — trần COD & tập trường theo trạng thái** | (cùng trang Update Order) | — | Bảng *"Which fields you can update, by status"*: `ready_to_pick` cho sửa **mọi** trường; `cod_amount` còn sửa được tới `delivering`/`delivery_fail`/`waiting_to_return`; **`delivered`/`returned`/`cancel` ⇒ KHÔNG sửa được gì** | [GHN — Update Order](https://developer.ghn.vn/en/docs/order/update) |
| **GHN — mã lỗi** | — | — | `OTP_NOT_VALID` (400) · `PERMISSION_DENIED_EDIT_COD` (400) · `CLIENT_NOT_OWNER_OF_SHOP` (400) · `PHONE_INVALID` · `SERVER_ERROR_COMMON` (500) | [GHN — Update Order](https://developer.ghn.vn/en/docs/order/update) |
| **GHN — webhook trạng thái (kèm dòng tiền COD)** | `/en/docs/webhook/callback-order-status` | — | *"GHN pushes order status changes **and COD cash flow** to your system in real time"* | [GHN Developer](https://developer.ghn.vn/en) · [Callback order status](https://api.ghn.vn/home/docs/detail?id=47) |
| **GHTK — đổi COD** | 🔴 **CHƯA KIỂM CHỨNG** | — | Không có nguồn chính thức đọc được trong lần viết này (xem Q1 §15.1) | [GHTK Shipping APIs](https://pro-docs.ghtk.vn/3-shipping_api/) — ⚠️ chưa đọc được toàn văn |
| **GHTK — địa chỉ (liên quan `SHP-004`)** | `GET` danh mục địa chỉ cấp 4 | — | *"API lấy danh sách địa chỉ cấp 4"* — **chưa kiểm chứng** nội dung | [GHTK — API lấy danh sách địa chỉ cấp 4](https://docs.giaohangtietkiem.vn/docs/submit-order/api-get-specific-addresses/) |

**Ba kết luận rút ra (đọc kỹ vì đây là gốc của thiết kế):**

| # | Kết luận | Hệ quả thiết kế |
|---|---|---|
| **1** | 🔶 **GHN bắt buộc OTP khi đổi `cod_amount`** qua endpoint `update` — theo tài liệu GHN (ngày tra: lần viết v0.1, 13/10/2026), **chưa đo trên sandbox** (Q2, R3-2); OTP gửi tới **số điện thoại đăng ký của tài khoản** (không phải của khách) | Luồng **2 bước** (D3) là **bắt buộc**; người nhập OTP là **CSKH** (đọc từ điện thoại của shop), **không** phải khách trên web |
| **2** | ⚠️ **MÂU THUẪN TRONG TÀI LIỆU GHN**: endpoint `updateCOD` được mô tả **không** có tham số `otp`, trong khi `update` **bắt buộc** `otp` khi đổi `cod_amount` | 🚨 **KHÔNG** được chọn endpoint "dễ hơn" để **bỏ qua OTP**. Phải **gọi thử trên Staging** để xác định endpoint nào **thật sự** bắt OTP (Q2 §15.1). Thiết kế mặc định: **cần OTP nếu cấu hình nói cần** (D2) |
| **3** | 🔶 **Trần COD của GHN = `5.000.000`** và **tập trường sửa được co lại theo trạng thái** — theo tài liệu GHN, **chưa đo sandbox** (Q2, R3-2); `delivered`/`returned`/`cancel` ⇒ **không sửa được gì** | Trần + tập trạng thái là **cấu hình/dữ liệu** (D2/BR-02), **không** hard-code; guard §3.2 #4/#5 dùng `CanChangeCodInStatus` |

> ⚠️ **BR-02 (một lần nữa):** các base URL và đường dẫn trên **phải** nằm trong cấu hình
> (`ShippingHub:Providers:*:Cod:CodChangeApiPath`). `docs/design-doc-guidelines.md` quy tắc 7:
> *"Không hard-code endpoint NCC — Ghi endpoint vào cấu hình; tài liệu ghi rõ **nguồn** để xác minh."*

**Idempotency key**

| Đối tượng | Cách sinh khoá | ⚠️ Lưu ý |
|---|---|---|
| **Yêu cầu đổi COD** | `CodAdjust:{tenantId}:{shipmentId}:{requestKey}` (`requestKey` = trường `RequestKey` trong body do client sinh một lần khi mở form; header `Idempotency-Key` chỉ là bản sao — `D-120`) | ⭐ **ỔN ĐỊNH**. POST lặp cùng `requestKey` ⇒ trả lại bản ghi cũ, **không** sinh OTP mới, **không** gọi hãng lần hai (D6). **Thiếu** `requestKey` ⇒ `0315` (không có khoá tự sinh phía server — nếu có thì là `Guid.NewGuid()` bị cấm, BR-012) |
| **Xác thực OTP** | `CodAdjustVerify:{adjustmentId}:{otpAttemptNo}` | ⚠️ **`otpAttemptNo`** (không phải giá trị OTP) — **cấm** đưa OTP vào khoá idempotency (khoá có thể bị ghi log!) |
| **Đối soát COD** | `CodReconcile:{providerCode}:{runId}` với `runId = yyyyMMddHHmm` | cùng kỳ chạy lại ⇒ **không** nhân đôi `Discrepancy` (`SHP-002` BR-013) |
| **Job nhặt lại yêu cầu treo** | `CodAdjustRetry:{tenantId}:{adjustmentId}:{scheduledMinute}` | **cấm** `Guid.NewGuid()` (`XC-002` BR-007) |

> ✅ **`IIdempotencyGuard` đã có** (`modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27`; Sales đã dùng:
> `MarketplaceOrderIntakeHandler.cs:47`). Cách dùng: chuỗi khoá ở bảng trên → `IdempotencyKey.Cua(scope, value)` (scope = tên loại, vd `CodAdjust`;
> value = phần còn lại), `payloadJson` = payload canonical; trùng khoá **khác** payload ⇒ `XungDotPayload` ⇒ NÉM `eCommerce:Messaging:0001` (`PayloadConflict`, E12); hai POST đồng thời ⇒ `DangXuLy` ⇒ `eCommerce:Messaging:0002` (`IdempotencyModels.cs:85-98`, `IdempotencyGuard.cs:115-116`).
> Guard là hàng rào thứ nhất, unique index §5.2 là hàng rào cuối (rủi ro `TenantId = NULL` ⇒ `NULLS NOT DISTINCT`). `shipmentId` đã duy nhất theo từng
> `Generation` của vận đơn (`D-109`) nên khoá `CodAdjust:{tenantId}:{shipmentId}:{requestKey}` không cần thêm `generation`.

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến

| # | Bất biến | Cơ chế bảo vệ |
|---|---|---|
| 1 | `CodAmount` **chỉ** đổi qua `IShipmentCodAdjuster` (D9) | Setter **private** trên entity + review; **cấm** sửa qua SQL/khác module |
| 2 | **Không** có yêu cầu đổi COD nào ở trạng thái `Confirmed` mà **không** có `ConfirmedAtUtc` | Guard §3.2 #6 + **CHECK ở DB** `Status <> 5 OR ConfirmedAtUtc IS NOT NULL` |
| 3 | **OTP không tồn tại** trong DB/log/DTO | Không có cột (BR-04) + test quét mã nguồn `TC-05` + không có trường trong DTO |
| 4 | Yêu cầu đổi COD **idempotent**: cùng `(TenantId, ShipmentId, RequestKey)` ⇒ **đúng 1** bản ghi | **UNIQUE** `(TenantId, IdempotencyKey)` (khoá chứa `RequestKey`) + `IIdempotencyGuard` (D6/BR-12); thiếu `RequestKey` ⇒ `0315` |
| 5 | Trạng thái **hấp thụ** (`Confirmed`/`Failed`/`Rejected`/`OtpExpired`) **không** đổi được | Guard §3.2 #14/#15 ⇒ **NÉM LỖI** `0302` (riêng `VerifyAsync` trên `OtpExpired` ⇒ `0303`, §3.2 #9) |
| 6 | Chuyển trạng thái đồng thời: **đúng 1** thắng | Nạp entity, method máy trạng thái, `UpdateAsync` + `RowVersion` (`xmin`) — S5; xung đột ⇒ **NÉM LỖI** `0309` (§3.2 #16) |
| 7 | **Không** ghi "đã thu COD" từ webhook đơn thuần, **cũng không** từ trạng thái hãng đơn thuần: chỉ khi dòng đối soát `REC-003` khớp (`D-114`/P4) | **Guard tầng ứng dụng** §3.3 (`Shipment.ConfirmedAtUtc ≠ null` — `SHP-002` BR-004 — **và** dòng `REC-003` khớp qua `CodLineMatchedEto` — `D-123`; `TC-21`, `TC-63`). DB chỉ chặn một phần: CHECK `Status <> 1 OR CollectedAtUtc IS NOT NULL` + `Status NOT IN (1,2,3) OR ReconLineId IS NOT NULL` (`TC-64`; không đọc được bảng khác) |
| 8 | Lệch tiền **luôn** có dấu vết | `Discrepancy.Kind ∈ (AmountMismatch, CodAdjustNotApplied, CodAdjustUnknown)`; so bằng `QuyDong()` (BR-09/BR-11) |
| 9 | **0** `double`/`float` trong biểu thức tiền | `decimal` + `HasPrecision(18, 4)` + test reflection `TC-30` |
| 10 | Cách ly tenant | `IMultiTenant` + query filter + unique index có `TenantId` (⚠️ `NULLS NOT DISTINCT` — §5.2) |
| 11 | Hãng **chưa** cấu hình COD ⇒ **fail-closed** | `eCommerce:Shipping:0101` (`CarrierNotConfigured`) — **cấm** mặc định cho phép |
| 12 | Mọi thao tác ghi đi qua **Unit of Work**; **không** có transaction bao quanh lời gọi HTTP | `[UnitOfWork(isTransactional: false)]` trên app service/job điều phối (vì host đặt `TransactionBehavior = Auto` — `eCommerceHttpApiHostModule.cs:94`) + `Begin(requiresNew: true, …)` mỗi pha + chiến lược B1–B4 (§4.2) + `TC-34` |
| 13 | Metric **không** được dùng để ra quyết định nghiệp vụ | BR-20 + review (`XC-005`) |
| 14 | Mỗi vận đơn có **tối đa MỘT** yêu cầu đổi COD chưa hấp thụ (`Status ∈ {0,1,2,3,6}`) — khoá `shipping:cod-adjust` chỉ giữ trong **một** lời gọi (tạo/chuyển — D7), **không** bao vòng đời `OtpSent` (OTP 300 s) | **Partial UNIQUE** `(TenantId, ShipmentId) WHERE Status IN (0,1,2,3,6)` `NULLS NOT DISTINCT` (§5.2) + pre-check trong khoá (§1 bước 3) ⇒ `0313`; đỏ khi vi phạm: `TC-49` |
| 15 | `ShpShipments.CodAmount` chỉ đổi khi `OldCodAmount` còn **khớp** (so-và-đặt) — chặn hai yêu cầu cùng `Old` cộng dồn sai phải thu | B3: `UPDATE ShpShipments SET CodAmount = @new WHERE Id = @id AND CodAmount = @old` (so bằng `QuyDong()`); 0 dòng ⇒ `Unknown` + `Discrepancy.AmountMismatch` + `0314`, **không** ghi đè; đỏ khi vi phạm: `TC-50` |

### 8.2 Xử lý đồng thời

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | **2 CSKH cùng đổi COD một vận đơn** | Khoá `shipping:cod-adjust:{tenantId}:{shipmentId}` (chờ tối đa `ShippingHub.LockWaitSeconds`) ⇒ người thứ hai **chờ tới hết hạn chờ** rồi nhận `eCommerce:Lock:0001` — **không** im lặng (D7, `XC-003` D10). Khoá chỉ giữ trong lời gọi của người thứ nhất; người thứ hai tới **sau** khi khoá nhả (trong lúc yêu cầu A còn `OtpSent`/`PendingApproval`/`Unknown`) bị chặn bởi **partial UNIQUE** §8.1 #14 ⇒ `0313` (không có yêu cầu thứ hai, không có `OldCodAmount` lỗi thời) |
| 2 | **2 luồng cùng xác thực OTP** | Nạp entity + method máy trạng thái + `UpdateAsync` với `RowVersion` (`xmin`, S5) ⇒ 1 thắng; luồng kia gặp xung đột ⇒ **NÉM** `eCommerce:Shipping:0309` (`409`, §3.2 #16, `TC-17`) — **không** coi là thành công kể cả khi bản ghi đã `Confirmed`; client đọc lại bằng `GetAdjustmentsAsync` |
| 3 | **2 admin cùng sửa cấu hình COD của một hãng** | **Không áp dụng** — cấu hình hãng ở `appsettings`, không có API sửa ⇒ 0 bên gọi; khoá `shipping:cod-provider-config` **bỏ** (arch S7) |
| 4 | **Job đối soát COD chạy trên nhiều instance** | Khoá `shipping:cod-reconcile:{providerCode}:{tenantId}` + **`SkipIfBusy`** + log + metric `lock_skipped_total{module="shipping"}` (`XC-003` A1/BR-010) |
| 5 | **Job nhặt lại yêu cầu treo chạy chồng** | Khoá `shipping:cod-adjust-retry:{tenantId}` + `SkipIfBusy` |
| 6 | **Đổi COD trong khi webhook trạng thái đang xử lý cùng vận đơn** | **Không** dùng khoá chung (kế thừa `SHP-002` D7) ⇒ dựa vào `RowVersion` + `UPDATE WHERE`: 1 thắng; kẻ thua **đọc lại**; nếu trạng thái vận đơn đã sang `delivered` ⇒ guard §3.2 #4 **NÉM** `0302` |
| 7 | **Redis chết** | `AbortOnConnectFail = false` — **đã cấu hình** ([`eCommerceHttpApiHostModule.cs:251`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs)) ⇒ app **vẫn chạy**, **mất** tính tuần tự ⇒ 2 CSKH có thể cùng gọi hãng. Hàng rào cuối **vẫn** là DB (unique index + `UPDATE WHERE`) — đúng `XC-003` D2 |

**Khoá phân tán dùng trong feature** *(quy tắc 6 của `docs/design-doc-guidelines.md`)*

| Tên khoá | Hàm sinh khoá | Phạm vi | Vì sao cần | Chờ giành / giữ (`IAbpDistributedLock` không có tham số TTL — S1) |
|---|---|---|---|---|
| `shipping:cod-adjust:{tenantId}:{shipmentId}` | `ShippingHubLockKeys.CodAdjustment(tenantId, shipmentId)` | theo vận đơn | chống 2 CSKH cùng đổi COD một vận đơn (D7) | chờ `ShippingHub.LockWaitSeconds`; giữ suốt bước 3–7 của lời gọi, nhả khi xong; tiến trình chết ⇒ lease Redis hết hạn (arch S1). Job đối soát/treo giành với chờ 0 (bận ⇒ bỏ vận đơn nhịp này) |
| `shipping:cod-reconcile:{providerCode}:{tenantId}` | `ShippingHubLockKeys.CodReconcileRun(providerCode, tenantId)` | hãng + tenant | chống job đối soát COD chạy chồng | `SkipIfBusy` (chờ 0; bận ⇒ bỏ nhịp + `lock_skipped_total`); giữ tới hết nhịp của tenant × hãng |
| `shipping:cod-adjust-retry:{tenantId}` | `ShippingHubLockKeys.CodAdjustRetry(tenantId)` | theo tenant | chống job nhặt lại yêu cầu treo chạy chồng | `SkipIfBusy` (chờ 0); giữ tới hết nhịp của tenant |
| `shipping:shipment:{tenantId}:{shipmentId}` | `ShippingHubLockKeys.ShipmentOverride(tenantId, shipmentId)` | theo vận đơn | **do `SHP-002` định nghĩa** — `SHP-003` **dùng lại**, **không** định nghĩa bản thứ hai | theo `SHP-002` (SHP-003 không đặt tham số riêng) |

> 📌 **Tiền tố khoá — hiện trạng code (kiểm lại 19/11/2026):** `AbpDistributedLockOptions.KeyPrefix = "ecommerce:"` ghép `KeyPrefix + name` **không** có
> dấu phân cách ([`eCommerceHttpApiHostModule.cs:222,229,237`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs)); **mọi** hàm sinh khoá
> hiện có đều **không** mang `ecommerce:`: `tax:…` ([`TaxErrorCodes.cs:46,50`](../../../modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs)),
> `inventory:…` ([`InventoryLockKeys.cs:17`](../../../src/eCommerce.Domain.Shared/InventoryLockKeys.cs) — comment `:6` nêu rõ lý do),
> `channel:…` ([`ChannelHubConsts.cs:23`](../../../modules/ChannelHub/eCommerce.ChannelHub.Domain/ChannelHubConsts.cs)),
> `address:…` ([`AdministrativeUnitSyncWorker.cs:38`](../../../modules/Address/eCommerce.Address.Application/Sync/AdministrativeUnitSyncWorker.cs), `D-82`).
> ⇒ các tên ở bảng trên **không** có tiền tố (khớp code); tên Redis thật = `ecommerce:` + tên. Bản v0.1 ghi dạng **có** `ecommerce:` (gây tiền tố **đôi**) — đã sửa.
> **Q5 + F3 đã chốt** (`D-82` + `docs/coding-conventions.md:79,83-84`): khoá do module sinh **không** có tiền tố `ecommerce:`; quét `TC-42` (0 literal bắt đầu `ecommerce:` trong `modules/ShippingHub`). **Chưa kiểm chứng** bằng `redis-cli MONITOR` (cần Redis thật).

**Idempotency key:** xem §7.3.

---

## 9. Phân quyền

| Permission | Nhóm | Method được gán | Vai trò mặc định | Ghi chú |
|---|---|---|---|---|
| `eCommerce.Shipping.Cod.View` | Shipping | `GetAsync`, `GetAdjustmentsAsync` | CSKH, kế toán, quản trị | **chỉ đọc** |
| `eCommerce.Shipping.Cod.Adjust` | Shipping | `RequestAdjustmentAsync`, `VerifyAdjustmentAsync` | CSKH (có kiểm soát) | ⚠️ **sửa tiền** ⇒ `Reason` bắt buộc + audit |
| `eCommerce.Shipping.Cod.Approve` | Shipping | `ApproveAdjustmentAsync`, `RejectAdjustmentAsync` | **admin tenant** (mặc định, `D-114`/P12); tenant tự gán thêm cho quản lý CSKH/kế toán trưởng | vượt ngưỡng, ngưỡng trống, hoặc `NewCodAmount = 0` (D5, `D-599`); tự duyệt bị cấm **khi** Setting `Cod.RequireDistinctApprover` bật (mặc định code tắt). `D-601`: tenant bật Setting khi có ≥ 2 người giữ quyền này, tắt khi chỉ 1 (admin tenant duyệt) — cấu hình tay, hệ thống **không** tự đếm; **luôn** audit |
| `eCommerce.Shipping.Cod.Reconcile` | Shipping | `TriggerReconcileAsync` | CSKH trưởng, kế toán | gọi API hãng ⇒ có **quota** ⇒ cần kiểm soát |
| `eCommerce.Shipping.Cod.CloseUnknown` | Shipping | `CloseUnknownAdjustmentAsync` (§3.2 #18, A7) + route `close-unknown` (§6.2) | **kế toán · admin tenant** (mặc định, `D-562`); tenant tự gán thêm | 🆕 `D-562` (Q15): hằng `eCommerceConsts.Permissions.Shipping.CodCloseUnknown`, khai **đúng một** lần trong `eCommercePermissionDefinitionProvider` cùng nhóm `Cod.*`; giải phóng chỗ BR-022 của một yêu cầu tiền ⇒ `Reason` ≥ 10 ký tự + **luôn** audit; "khác người" **không** áp |
| `eCommerce.Shipping.Discrepancies.View` · `.Resolve` | Shipping | `GetDiscrepanciesAsync` · `ResolveDiscrepancyAsync` (của `SHP-002`; `.Resolve` **không** mở `CloseUnknownAdjustmentAsync` — `D-562`) | kế toán, CSKH · **kế toán** | **Khai ở `SHP-002` §9** — `SHP-003` **chỉ dùng**, **không** khai lại trong `PermissionDefinitionProvider` (khai trùng tên permission ⇒ ABP lỗi khi khởi động) |

📌 **Nguyên tắc ABP (đã kiểm chứng ở Phase 0):** app service **không tự được bảo vệ** ⇒ **bắt buộc `[Authorize]` ở cấp class**
(`XC-004` BR-001/BR-002); permission **phải** được khai trong `eCommercePermissionDefinitionProvider`
([`eCommercePermissionDefinitionProvider.cs:21`–`60`](../../../src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs)).
Thiếu khai báo ⇒ **`403` cho mọi người, kể cả admin** (comment tại file đó dòng 8–11 đã ghi đúng lỗi này).

**Ngoại lệ `[AllowAnonymous]`:** **KHÔNG CÓ** trong `SHP-003`. Khác `SHP-002` (webhook hãng bắt buộc vô danh).
Nếu sau này cần endpoint cho hãng gọi về **riêng cho COD**, nó **thuộc** `SHP-002` **kèm** 3 lớp xác thực — **cấm**
mở endpoint vô danh mới trong tài liệu này.

> 📌 **Phạm vi `[Authorize]`:** theo quy ước bất biến của dự án — **`[Authorize]` ở CẤP CLASS**, không đặt ở từng method.
>
> 📌 **`ICodLedgerReader` (§6.1, `D-125`) không có permission:** không phải app service, không có route HTTP ⇒ chỉ gọi in-process; quyền kiểm ở app service bên gọi (`REC-003` — `eCommerce.Reconciliation.Import`). Nếu sau này ai đổi nó thành `IApplicationService` ⇒ `TC-66` (a) đỏ.

---

## 10. UI Mockup & mapping dữ liệu

**Không có UI riêng** — màn hình vận đơn/COD thuộc `WEB-001` (khung + menu + phân quyền). Tài liệu này
**chốt dữ liệu** mà UI **phải** hiển thị.

| Vùng UI | Thành phần | Dữ liệu | Nguồn | Quy tắc |
|---|---|---|---|---|
| **Danh sách vận đơn** | cột COD | `CodAmount` + `CodCurrency` | `ShipmentCodDto` | Format `vi-VN`, VND **0 chữ số thập phân** (`XC-001` §10) |
| **Chi tiết vận đơn → khối "Tiền thu hộ"** | thẻ | số tiền hiện hành, **nguồn**, `CodLastConfirmedAtUtc` | `ShipmentCodDto` | ⭐ **phải** phân biệt `Đã xác nhận với hãng` **khác** `Chưa xác nhận` — nếu **không**, CSKH báo khách sai số tiền |
| **Nút "Đổi tiền thu hộ"** | form | `NewCodAmount`, `Reason`, cảnh báo ngưỡng; `RequestKey` (`Guid` sinh **một lần khi mở form**, gửi trong **body**, header `Idempotency-Key` tuỳ chọn là bản sao; giữ nguyên khi bấm lại/retry — D6, `D-120`) | `RequestAdjustmentAsync` | Ẩn/hiện theo permission `.Adjust`; **bắt buộc** `Reason`; nếu hãng cần OTP ⇒ hiện **bước 2**; vận đơn đã có yêu cầu chưa hoàn tất ⇒ hiện yêu cầu đó thay vì form (tránh `0313`) |
| **Hộp thoại OTP** | form 6 số | mã OTP + **đồng hồ đếm ngược** tới `OtpExpiresAtUtc` | `VerifyAdjustmentAsync` | 🚨 Hiện rõ **"OTP gửi tới số điện thoại đăng ký của tài khoản hãng"** — **KHÔNG** phải điện thoại khách. **Cấm** hiển thị lại OTP; **cấm** cho copy |
| **Timeline yêu cầu đổi COD** | bảng **chỉ đọc** | mọi `CodAdjustmentDto` theo thời gian | `GetAdjustmentsAsync` | **không** có nút Sửa/Xóa (append-only). Hiện `OtpFailed`/`Unknown` **khác màu** để người dùng hiểu **không** phải lỗi hệ thống; yêu cầu `Unknown` có nút **Đóng yêu cầu** (`CloseUnknownAdjustmentAsync`, chỉ hiện với quyền `.Cod.CloseUnknown` — `D-562`, bắt buộc lý do ≥ 10 ký tự — §3.2 #18) |
| **Hộp thoại duyệt** | form | chênh lệch tiền, lý do, người yêu cầu | `ApproveAdjustmentAsync` · `RejectAdjustmentAsync` | Hiện **cảnh báo đỏ**: "thao tác này được ghi audit"; **chặn** tự duyệt khi Setting `Cod.RequireDistinctApprover` bật; có nút **Từ chối** (bắt buộc lý do ≥ 10 ký tự) |
| **Màn hình lệch tiền COD** | bảng + lọc | loại lệch, số tiền ta/hãng (**đã format**), thời điểm | `DiscrepancyDto` | Sắp xếp **mới nhất trước**; badge đỏ cho `AmountMismatch` |
| **Mọi màn hình lỗi** | `CorrelationId` | response header | `XC-005` | Hiển thị mã cho người dùng để tra log |

> 📌 **Ghi rõ chênh lệch (kế thừa thói quen tốt của tài liệu gốc):** số **đếm** "COD đã thu" trên dashboard
> **khác** số **dòng** trong danh sách khi có bộ lọc theo `ShpCodRecords.Status` ⇒ UI **phải** ghi rõ
> **đang đếm theo nguồn nào** (`Pending` = chưa thu · `Collected` = hãng báo đã thu · `Reconciled` = **tiền đã về tài khoản**).
> Đây là loại lệch rất dễ bị coi là bug — và tệ hơn: dễ bị dùng để **báo cáo doanh thu sai**.

**Trạng thái rỗng:** khi hãng **chưa** được cấu hình COD ⇒ hiện **hướng dẫn kiểm tra cấu hình** (`Cod.Enabled`, API path),
**không** hiện form đổi COD — vì "không đổi được" ở đây thường là **lỗi cấu hình**, không phải lỗi nghiệp vụ.

**Dev / FE (`D-630`):** không có adapter COD mô phỏng ⇒ trên Dev, POST đổi COD hiện thông điệp `0101`; GET chạy với dữ liệu thật. Các trạng thái `PendingApproval`/`OtpSent`/`OtpFailed`/`Unknown`/`Confirmed`/`Failed` dựng bằng **dữ liệu giả ở unit test FE** (Vitest, kiểu từ `schema.d.ts`) — **không** thêm route giả ở Host. 🔶 E2E luồng đổi COD + OTP là nợ có chủ `fe`/`qa`, chờ sandbox GHN (R3-2).

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| Migration | **Có** — `Added_ShippingHub_Cod` (kế hoạch; **chưa có trong code**). Khuôn tham chiếu: [`TaxDbContextModelCreatingExtensions.cs`](../../../modules/Tax/eCommerce.Tax.EntityFrameworkCore/TaxDbContextModelCreatingExtensions.cs) + migration `20261013012648_Add_Tax_Module` ([`Migrations/`](../../../src/eCommerce.EntityFrameworkCore/Migrations/)). Migration **do EF sinh, expand-only** (`CLAUDE.md` §7); unique index `NULLS NOT DISTINCT` (kể cả partial) + các CHECK ở §5.2 khai **trong model EF** theo khuôn của chính module (`HasAnnotation(NullsDistinctAnnotation, false)` + `HasFilter` + `HasCheckConstraint` — `ShippingHubDbContextModelCreatingExtensions.cs:35,52-55,168-171,193-202`), **không** SQL thô. Ngoại lệ duy nhất: câu `INSERT … SELECT` backfill `ShpCodRecords` (dòng "Ảnh hưởng dữ liệu cũ") — SQL dữ liệu trong `Up()`, chưa chạy (không có PostgreSQL) |
| Bảng tạo mới | `ShpCodAdjustments`, `ShpCodRecords`. ⚠️ `ShpShipments`/`ShpShipmentEvents`/`ShpDiscrepancies` **đã có** (code `SHP-001`/`SHP-002`) ⇒ **`SHP-003` KHÔNG tạo lại**; chỉ **thêm 2 giá trị `Kind`** vào `ShpDiscrepancies` (`CodAdjustNotApplied = 6`, `CodAdjustUnknown = 7`) + **1 cột** trên `ShpShipments` (`CodLastConfirmedAtUtc`) và **sửa CHECK** của `CodAmount` (phần của `SHP-002` — sửa `SHP-002` §5.2 trước, ADR-09 của `SHP-001`) |
| **Bắt buộc sửa app** | 1. Khai **`DbSet`** cho `ShipmentCodAdjustment` + `ShipmentCodRecord` trong [`eCommerceDbContext.cs`](../../../src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs) — ⚠️ **thiếu `DbSet` ⇒ `IRepository<T, Guid>` KHÔNG được đăng ký** (lỗi **đã gặp thật** ở Phase 0; ghi rõ ở [`eCommerceDbContext.cs:41`, `:279`](../../../src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs)).<br/>2. **Mở rộng** `ConfigureShippingHub()` **có sẵn** (`ShippingHubDbContextModelCreatingExtensions.cs:37`, gọi **một lần** ở [`eCommerceDbContext.cs:532`](../../../src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs)) với `ShpCodAdjustments`, `ShpCodRecords`, cột `CodLastConfirmedAtUtc` — **cấm** thêm hàm `ConfigureShippingHubCod()` thứ hai hay gọi lại ở `OnModelCreating`.<br/>3. **Không** thêm project: `ShippingHub` đã có 5 project trong [`eCommerce.slnx`](../../../eCommerce.slnx) (`:104-109`); entity/interface COD đặt vào project có sẵn (Domain / Application.Contracts / Application / EntityFrameworkCore).<br/>4. **Không** sửa `[DependsOn]`: host đã có `ShippingHubApplicationModule` ([`eCommerceHttpApiHostModule.cs:88-89`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs)).<br/>5. Thêm **5 permission mới** (`eCommerce.Shipping.Cod.View`/`.Adjust`/`.Approve`/`.Reconcile`/`.CloseUnknown` — cái thứ năm theo `D-562`) vào **cả** hằng `eCommerceConsts.Permissions.Shipping.*` **lẫn** nhóm `Shipping` **có sẵn** trong [`eCommercePermissionDefinitionProvider.cs`](../../../src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs) (`:262-278`); `eCommerce.Shipping.Discrepancies.View`/`.Resolve` do `SHP-002` khai (`:274-275`) — **không** khai lại.<br/>6. Thêm mã lỗi `0301`–`0315` vào `ShippingHubErrorCodes` (**module sở hữu** — `XC-003` F2) **và** `options.Map` HTTP cho **cả 15** mã ở khối map của host (`eCommerceHttpApiHostModule.cs:540-565`; §6.2 — thiếu map ⇒ `403` giả); `0101`/`0111` do `SHP-001` khai, **không** khai lại.<br/>7. **Metric**: thêm **6 tên mới** vào [`eCommerceMetricNames`](../../../shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs) (hằng `:16-78` **và** danh sách `All` `:81`) + **6 instrument** vào lớp `eCommerceMetrics`, **đồng thời** cập nhật `XC-005` §5.1. `MetricsTests` **không** còn đếm cứng số lượng (đã bỏ `Assert.Equal(12, …)` — [`MetricsTests.cs:64-74`](../../../test/eCommerce.Tests/Observability/MetricsTests.cs)); nó đỏ nếu hằng **không** có trong `All`, trùng tên, hoặc metric phát ra mà chưa đăng ký<br/>8. **Phía Sales** (`D-117`, ⬜ kế hoạch — **WP-28 lát `W28-2f`**, `D-626`; 0 migration, 0 cột): handler `CodAdjustmentConfirmedEto` ở `eCommerce.Sales.Application` + **một** hàm so-và-đặt trên `Order` + mã lỗi mới cuối dải `OrderErrorCodes` = `eCommerce:Order:0013` (đặc tả ở CR `SAL-003` §7.5 — §15.2 F8); thêm tham chiếu `eCommerce.ShippingHub.Application.Contracts` vào `Sales.Application` (chỉ Contracts — không vòng, `D-108`). Lùi: xoá handler + hàm; `Order.CodAmount` đã đổi vẫn khớp `ShpShipments.CodAmount` ⇒ không backfill<br/>9. **Setting theo tenant** `Cod.ApprovalThresholdAmount`, `Cod.MaxAdjustmentsPerShipmentPerDay`, `Cod.RequireDistinctApprover`, `Cod.OtpTtlSeconds`, `Cod.OtpMaxAttempts` (§6.3) — mặc định trống/trống/tắt/trống/trống; **Setting vận hành** `ShippingHub.Cod.StaleRequestMinutes` (`15`), `ShippingHub.Cod.ReconcilePeriodSeconds` (`900`) — hằng thêm vào `ShippingHubSettingNames`, mặc định khai ở `ShippingHubSettingDefinitionProvider` (khuôn `ShippingHubSettingNames.cs:4-6,21,55`); **không** seed giá trị<br/>10. **Handler** `IDistributedEventHandler<ShipmentCreatedEto>` tạo `ShpCodRecords` (§3.3; ETO đã phát — `ShipmentEtoFactory.cs:16-41`) + chỉ mục partial UNIQUE `ShpCodAdjustments` (§5.2) — annotation trong model EF (mục Migration), kèm `TC-49`. Handler thấy dòng **đã có** (do backfill hoặc lần trước) ⇒ không ghi gì, trả về bình thường (đây là trạng thái đích, không phải lỗi — UNIQUE `(TenantId, ShipmentId)` là hàng rào cuối)<br/>11. **`D-123` (3)** (⬜ kế hoạch): **WP-28** — handler `ShipmentDeliveredEto` + hàm miền `GhiNhanDongDoiSoatKhop`/`DanhGiaLaiKhiVanDonXacNhan` + bước quét bù trong job đối soát COD (§3.3, §7.2); `ShpCodRecords` tạo kèm 2 cột nullable `ReconLineId`/`ReconMatchedAtUtc`, 2 CHECK + 1 index partial (§5.2) — cùng migration `Added_ShippingHub_Cod`, annotation trong model EF. 🔶 **WP-29 (`D-620`/`D-627`)** — handler `CodLineMatchedEto` + `ProjectReference` `ShippingHub.Application → Reconciliation.Application.Contracts` (Contracts hiện chỉ tham chiếu `Reconciliation.Domain` — `eCommerce.Reconciliation.Application.Contracts.csproj:9`, 0 tham chiếu ShippingHub ⇒ không vòng); thêm `Reconciliation.*` vào csproj ShippingHub ở WP-28 ⇒ test kiến trúc đỏ (`D-627` ⑥). Kèm `TC-63`/`TC-64`<br/>12. **`D-125`**, **`D-563`** (⬜ kế hoạch): `ICodLedgerReader` (2 method) + 4 lớp `CodLedgerEntryDto`, `CodLedgerPageDto`, `GetCodLedgerPageInput`, `GetCodLedgerByTrackingCodesInput` ở `ShippingHub.Application.Contracts`, `CodLedgerReader` ở `ShippingHub.Application` (§6.1); index partial `IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered` trên `ShpShipments` (§5.2) khai trong `ConfigureShippingHub()` + hằng `ShippingHubConsts.IndexNames.IxShipmentConfirmedDelivered` vào mảng `Plain` — cùng migration `Added_ShippingHub_Cod`, additive (lùi = bỏ index, 0 mất dữ liệu). Kèm `TC-65`/`TC-66` |
| Seed | **Không seed dữ liệu COD.** ⚠️ **Cấm** seed secret/API path — tất cả đến từ cấu hình/secret ngoài (`XC-004` BR-012). Seed **duy nhất có thể có**: một `ShpCarrierStatusMappings` mẫu khi có tài liệu hãng (thuộc `SHP-002`) |
| Cấu hình seed | **Không.** `ShippingHub:Providers:*:Cod:*` đọc từ `appsettings`/secret |
| Ảnh hưởng dữ liệu cũ | **Có backfill `ShpCodRecords`** — bắt buộc vì `ShpShipments` **đã có dữ liệu** (module chạy từ `SHP-001`/`SHP-002`, §5.1) mà `ShipmentCreatedEto` của các vận đơn đó đã phát **trước** khi có handler (mục 10) ⇒ thiếu dòng thì `REC-003` không có dòng để chuyển `Pending → Collected` (§3.3). Trong `Up()` của cùng migration, **sau** khi tạo bảng: chèn **một** dòng cho mỗi `ShpShipments` có `ProviderTrackingCode IS NOT NULL` (đúng tập vận đơn mà handler sẽ nhận `ShipmentCreatedEto`): `Id = gen_random_uuid()` (bảng không có mặc định cho `Id` — entity ABP sinh `Guid` phía app; hàm có sẵn từ PostgreSQL 13, máy chạy 17), `TenantId`, `ShipmentId`, `OrderId`, `Amount = CodAmount`, `Currency = CodCurrency`, `Status = Cancelled (4)` khi vận đơn `Cancelled`/`Returned` (§3.3), ngược lại `Pending (0)`; `ON CONFLICT DO NOTHING` trên UNIQUE `(TenantId, ShipmentId)` ⇒ chạy lại an toàn. **Không** thêm cột `Source`: `ShpCodRecords` §5.2 không có cột này và nguồn dòng không đổi hành vi nào (dòng backfill và dòng handler cùng nghĩa); vết = tên migration. Vận đơn chưa có mã hãng (`Draft`/`Submitting`/`SubmitFailed`) **không** backfill — handler tạo khi chúng sang `Created`. Kiểm: `TC-60` (d)(e). ⚠️ Câu SQL chưa chạy (không có PostgreSQL); số `int` của `ShipmentStatus` lấy từ enum lúc viết migration, **không** gõ tay |
| Rollback | `Down()` xoá 2 bảng mới + 1 cột mới (dòng backfill mất theo bảng — dựng lại được từ `ShpShipments` khi chạy lại `Up()`). ⚠️ **An toàn chỉ khi chưa có nghiệp vụ COD chạy**. Nếu đã có ⇒ **phải** xử lý `Discrepancies` **chưa** `Resolved` **trước khi** rollback (kế thừa `XC-002` §11: *"không được xoá mất dấu vết sự kiện lỗi"*) |
| ⚠️ Giới hạn môi trường | Máy dev **không có Docker/PostgreSQL** ⇒ migration + ràng buộc `CHECK` + `NULLS NOT DISTINCT` **chưa từng chạy thật**. Việc đầu tiên khi có môi trường: `dotnet ef database update` + 1 test chèn **2 dòng `ShpCodAdjustments` chưa hấp thụ cho cùng vận đơn** (và 2 dòng cùng `IdempotencyKey`) để chứng minh partial UNIQUE + UNIQUE **chặn được** (`TC-49`) — kể cả chạy thật các biểu thức CHECK/UNIQUE ở §5.2 (chưa chạy: không có PostgreSQL) |

---

## 12. Xử lý lỗi & trường hợp biên

> Phân biệt **(a) không có dữ liệu / đang chờ — KHÔNG phải lỗi** với **(b) lỗi thật**
> (theo `docs/templates/feature-design-template.md`).

| Tình huống | Nguyên nhân | Hành vi hệ thống | Phản hồi tới client |
|---|---|---|---|
| **Hãng chưa cấu hình COD** | thiếu `Cod.Enabled`/API path/`RequiresOtpToChangeCod = null`/Setting `Cod.OtpTtlSeconds`/`Cod.OtpMaxAttempts` trống (kể cả tenant chưa có Setting `Cod.*`) | **Fail-closed**: **NÉM** `0101` (`CarrierNotConfigured`) **trước** mọi lời gọi hãng; metric `{reason="not_configured"}` | `400` |
| **Trạng thái vận đơn không cho sửa COD** | đơn đã `delivered`/`returned`/`cancel`; GHN co tập trường theo trạng thái | **NÉM** `0302`; **KHÔNG** gọi hãng | `400` |
| **Hãng từ chối dứt khoát** (E8/E9) | GHN `PERMISSION_DENIED_EDIT_COD` (`PermissionDenied`) · hãng báo trạng thái không cho sửa (`StatusNotAllowed`) · hãng từ chối số tiền (`AmountInvalid`) · không tìm thấy/không thuộc tài khoản (`NotFound`) | Yêu cầu `Requested`/`OtpSent` → **`Failed`** (§3.2 #19) cùng UoW với `FailureCode` + `FailureReason` (đã che) + `CodAdjustmentFailedEto`; **0** `Discrepancy`; `CodAmount` giữ nguyên; giải phóng chỗ BR-022 (vận đơn nhận yêu cầu mới, hết `0313`); đúng **1** lời gọi hãng, **CẤM retry**; rồi **NÉM** `0302` (`PermissionDenied`/`StatusNotAllowed`) · `0301` (`NotFound`) · `0308` (`AmountInvalid`); metric `shipping_cod_adjust_failed_total{reason="permission_denied"\|"status_not_allowed"\|"not_found"\|"amount_invalid"}` | `400` (yêu cầu đã đóng `Failed`) |
| **Số tiền âm / vượt trần** | nhập sai | **NÉM** `0308` ở bước 2 — số âm kiểm **trước** `ShippingMoney.ToVndMinorUnits` (không để hàm ném `ArgumentOutOfRangeException` ra `500`); **0** dòng, **không** gọi hãng | `400` |
| **`Reason` thiếu / < 10 ký tự** | nhập thiếu | **NÉM** `0312`; **0** dòng ghi, **0** lời gọi hãng | `400` |
| **Thiếu `RequestKey` trong body, hoặc header `Idempotency-Key` ≠ body** | client không gửi `RequestKey` / proxy sửa header | **NÉM** `0315` ở app service; **0** dòng ghi, **0** lời gọi hãng | `400` |
| **POST lặp cùng `RequestKey`** | bấm đúp / BFF retry khi timeout | trả lại **bản ghi cũ** (`TraVeKetQuaCu`); **0** OTP mới, **0** lời gọi hãng | `200` |
| **Vận đơn đã có yêu cầu chưa hấp thụ, `RequestKey` khác** | hai CSKH / form thứ hai | **NÉM** `0313`; **0** dòng ghi, **0** lời gọi hãng | `409` |
| **So-và-đặt `CodAmount` lệch khi `Confirmed`** | `ShpShipments.CodAmount` ≠ `OldCodAmount` (đường ngoài `IShipmentCodAdjuster` — D9 cấm) | yêu cầu → `Unknown` + `Discrepancy.AmountMismatch` (UoW riêng, **không** ghi đè `CodAmount`) rồi **NÉM** `0314`; log `Error` | `409` |
| **Vượt trần số lần đổi/ngày** | lạm dụng / lỗi thao tác | **NÉM** `0304`; metric `{reason="rate_limited"}` | `429` |
| **Số mới trùng số hiện tại** (kể cả `0 → 0`) | CSKH bấm gửi khi chưa đổi số / form cũ | **NÉM** `0308` ở bước 3 (trong `xuLy`, sau kiểm phát lại / `0313`, trước ghi — E18, `D-625`); **0** dòng, **0** lời gọi hãng, **không** `PendingApproval`, **không** đếm vào trần. Cùng `RequestKey` đã có bản ghi ⇒ trả bản ghi cũ. Vận đơn đã đủ trần ⇒ `0304` tới trước (bước 3 (b) trước (c)) | `400` |
| **Vượt ngưỡng duyệt, ngưỡng/trần Setting còn trống, hoặc đổi COD về `0`** | thao tác lớn / chưa cấu hình (`D-114`/P1) / bỏ thu hộ — về `0` **luôn** chờ duyệt, bất kể ngưỡng (`D-599`) | `Status = PendingApproval` (ghi bản ghi, **không** ném); thông báo cho người duyệt. `ApproveAsync`/`RejectAdjustmentAsync` do người thiếu `.Approve` gọi ⇒ lỗi phân quyền của ABP (`[Authorize]` cấp method, không vào code); trên yêu cầu không ở `PendingApproval` ⇒ `0305`. Lối ra: duyệt (chạy tiếp bước 5–7) hoặc từ chối (`Rejected`); **không** tự hết hạn (`D-120`/Q13) | `200` + `status=PendingApproval` (yêu cầu — dòng ghi thẳng `PendingApproval` lúc INSERT, arch S10) · `403` lỗi phân quyền ABP (thiếu `.Approve`) · `409` `0305` (không ở `PendingApproval`) |
| **Tự duyệt yêu cầu của mình** | lạm dụng quyền | Setting `Cod.RequireDistinctApprover` **bật** (tenant có ≥ 2 người giữ `.Approve` — `D-601`) ⇒ **NÉM** `0302`; log `Warning` + audit. **Tắt** (mặc định code; tenant chỉ 1 người giữ quyền) ⇒ cho duyệt, **vẫn** audit | `400` (khi bật) |
| **COD lẻ (có phần thập phân)** | CSKH nhập `250000.5` | **NÉM** `0111` ở bước 2 — **0** dòng `ShpCodAdjustments`, **0** lời gọi hãng, **không** làm tròn (BR-009) | `400` |
| **Hãng không khai khả năng đọc lại COD / endpoint đổi hoặc đọc `null`** | GHN chưa qua sandbox · GHTK chưa có tài liệu (Q1, Q2, Q8) | **NÉM** `0101`; **0** lời gọi hãng; **không** `Confirmed` chỉ vì `200 OK` | `400` |
| **Hãng báo quota API** | vượt hạn mức (Q4) | **NÉM** `0311`; đúng **1** lời gọi; `Unknown` + `CodAdjustUnknown`; **không** retry mù | `429` |
| **Hãng yêu cầu OTP nhưng không gửi được OTP** | số điện thoại tài khoản sai / lỗi hãng | **NÉM** `0307`; `Status = Unknown` + đối soát | `400` |
| **OTP sai (chưa chạm trần)** | nhập sai | **NÉM** `0303`; `OtpAttemptCount++`; `Status = OtpFailed`; metric | `400` |
| **OTP hết hạn (TTL)** | chậm thao tác | `Status = OtpExpired` (**0** lời gọi hãng — so đồng hồ; §3.2 #9); `VerifyAsync` trên bản ghi đã `OtpExpired` (do TTL **hoặc** chạm trần) ⇒ `0303`; **không** tự thử lại / tự gửi lại OTP; muốn tiếp ⇒ CSKH mở form mới (**`RequestKey` mới**) | `400` |
| **Lần sai OTP chạm `OtpMaxAttempts`** | dò OTP / gõ nhầm nhiều lần | `OtpSent → OtpExpired` (không dừng ở `OtpFailed`); **khoá yêu cầu**; **NÉM** `0306` **chỉ** ở lần này; log `Warning` + metric. Mọi `VerifyAsync` sau đó ⇒ `0303`, **0** lời gọi hãng (§3.2 #9) | `429` (lần chạm trần) · `400` (lần sau) |
| **Hãng trả `200` nhưng đọc lại KHÔNG thấy số mới** | hãng áp dụng chậm / bất đồng bộ | `Status = Unknown` + `Discrepancy.CodAdjustNotApplied`; metric; **KHÔNG** đổi `CodAmount` | `200` + `status=Unknown` |
| **Hãng timeout / `5xx` khi đổi COD** | sự cố hãng | `Status = Unknown` + `Discrepancy.CodAdjustUnknown` trong UoW riêng (commit), **rồi** **NÉM** `0309` (E10, §3.2 #10); đúng **1** lời gọi, **CẤM retry mù** (D11); log `Error` (§13) | `409` `0309` (yêu cầu đã `Unknown` — khác dòng trên: hãng **có** trả `200`) |
| **Hãng báo số tiền thu khác số ta giữ** | hãng thu khác / webhook giả | Ghi `Discrepancy.Kind = AmountMismatch` (**so bằng `QuyDong()`**); **cấm** tự sửa số của hãng | — (nội bộ) |
| **Yêu cầu `Unknown` mà COD hãng khác cả cũ lẫn mới, hoặc so-và-đặt lệch** (§3.2 #17) | CSKH sửa COD thẳng trên cổng hãng lúc yêu cầu đang `Unknown` / đường ngoài D9 | Job giữ `Unknown` + `Discrepancy.AmountMismatch` (không nhân đôi). Kế toán đóng thủ công (#18): **một** lần đối soát rồi `Unknown → Failed`, **không** sửa `CodAmount`, `Discrepancy` giữ mở cho `REC-003`; sau đó vận đơn nhận yêu cầu mới (hết `0313`) | — (job) · `200` + `status=Failed` (đóng thủ công) · `400` `0302` (không ở `Unknown`) |
| **Webhook khai `Collected` nhưng chưa đối soát** | 🚨 webhook giả mạo (GHTK không HMAC) **hoặc** hãng cập nhật chớp nhoáng | **KHÔNG** chuyển `ShpCodRecords` sang `Collected`; ghi lệch; **cảnh báo** | — (nội bộ) |
| **Yêu cầu `Requested` treo quá `StaleRequestMinutes`** | tiến trình chết giữa B1 và B3 (chưa biết hãng đã nhận chưa) | Job: quá **2 nhịp** (NFR-011) ⇒ `Unknown` + `Discrepancy.CodAdjustUnknown`; **cấm** xoá bản ghi. (`OtpSent` quá TTL ⇒ `OtpExpired`, **không** `Discrepancy`; `PendingApproval` không thuộc diện treo) | — (nội bộ) |
| **Xung đột ghi chuyển trạng thái (`xmin` lệch — S5)** | luồng khác vừa đổi | **NÉM LỖI** `0309` — **cấm** coi là thành công (`XC-002` BR-008/E7) | `409` |
| **Cùng khoá chống trùng, khác `PayloadHash`** | dữ liệu bị sửa / lỗi sinh khoá / POST lặp sau lần trước lỗi (guard `ThatBai`) mà đổi nội dung | **NÉM** `eCommerce:Messaging:0001` (`PayloadConflict`) — **cấm** ghi đè; **cần điều tra**. Nhánh sau `ThatBai` nằm ngoài guard ⇒ dùng hằng bản sao trong ShippingHub (`D-504`, `D-515` (1)), 0 mã mới | `409` |
| **Tiền tệ của yêu cầu ≠ tiền tệ COD của vận đơn** | client gửi sai `Currency` | **NÉM** `0308` ở bước 2; **0** dòng, **0** lời gọi hãng (arch S9) | `400` |
| **Setting `Cod.*` không parse được** | nhập tay sai định dạng | **NÉM** `0101` (fail-closed, như Setting trống); **0** lời gọi hãng (arch S9) | `400` |
| **Hai POST đồng thời cùng khoá chống trùng** | bấm đúp rất nhanh | `DangXuLy` ⇒ `eCommerce:Messaging:0002`; client thử lại sau | `409` |
| **Không giành được khoá lock** | instance/luồng khác đang chạy | **NÉM** `eCommerce:Lock:0001`; job thì **bỏ qua nhịp** + log + metric `lock_skipped_total{module="shipping"}` | `409` |
| **Redis chết** | sự cố hạ tầng | App **vẫn chạy** (`AbortOnConnectFail = false`); mất tuần tự; **OTP vẫn gửi được** (không phụ thuộc Redis) | bình thường |
| **Tenant chưa có cấu hình COD** | tenant mới / Setting `Cod.*` chưa điền | **NÉM** `0101` (fail-closed; tenant từ token, không từ URL — §6.2, cùng nhánh "hãng chưa cấu hình"); metric `{reason="not_configured"}` | `400` |

**Chiến lược transaction:** xem §4.2 bảng **B1–B4**.
🔒 **Cấm** gọi API hãng **bên trong** transaction; **cấm** giữ khoá DB khi chờ mạng.

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| NFR-SHP-003-001 | Độ trễ **sinh OTP** phía ta | p95 **< 300 ms** (không tính mạng hãng) | benchmark, hãng giả trả ngay, 100 lần (`TC-51`) |
| NFR-SHP-003-002 | Độ trễ **xác thực OTP** end-to-end | p95 **< 2 s** (1 gọi hãng + 1 đọc lại) | integration test có đồng hồ giả, hãng giả trễ cố định 200 ms mỗi lời gọi, 100 lần (`TC-51`) |
| NFR-SHP-003-003 | **OTP không rò rỉ** | **0** lần OTP trong DB/log/DTO | test quét mã nguồn + đọc DB thật (`TC-05`) |
| NFR-SHP-003-004 | Idempotent | gửi **100** lần cùng yêu cầu ⇒ **1** lời gọi hãng hiệu lực, **1** dòng | integration test (`TC-04`) |
| NFR-SHP-003-005 | Không `double`/`float` | **0** xuất hiện trong assembly module | test reflection (`XC-001` NFR-004 khuôn) |
| NFR-SHP-003-006 | Không `==` trên tiền | **0** match khi quét mã nguồn | test quét (`TC-31`) |
| NFR-SHP-003-007 | Khoá phân tán đúng quy ước | **1** khoá/thao tác · **0** acquire lồng **cùng tên khoá** · **0** acquire thiếu timeout | test quét mã nguồn (`TC-52`; khuôn `XC-003` TC-08/TC-13) |
| NFR-SHP-003-008 | `CorrelationId` hiện diện | **100 %** log luồng đổi COD | integration test (`TC-53`; khuôn `XC-005` NFR-002) |
| NFR-SHP-003-009 | Log không ngập | job đối soát chạy khi **rỗng** ⇒ **< 10** dòng/nhịp | đo (`TC-54`; khuôn `XC-005` TC-09) |
| NFR-SHP-003-010 | Độ trễ phát hiện lệch tiền | ≤ **1 nhịp** job — 15 phút = `ShippingHub.Cod.ReconcilePeriodSeconds` `900` (`D-605`) | integration test với `TimeProvider` (`TC-55`) |
| NFR-SHP-003-011 | Không bỏ quên yêu cầu treo | **100 %** yêu cầu treo được đóng trong **≤ 2 nhịp** (`Requested` quá `ShippingHub.Cod.StaleRequestMinutes` `15` — `D-604` ⇒ `Unknown`, `OtpSent` ⇒ `OtpExpired`) | integration test + metric (`TC-32`) |
| NFR-SHP-003-012 | Cách ly tenant | **0** bản ghi tenant khác lọt | integration test 2 tenant (⚠️ **cần PostgreSQL**) |
| NFR-SHP-003-013 | Audit đầy đủ | **100 %** lần đổi thành công có `Reason` + `ChangedBy` + `ChangedAtUtc` (≡ `Reason` + `RequestedBy` + `ConfirmedAtUtc` ở §5.2) | integration test đọc dữ liệu (`TC-56`) |

**Metric phát ra** — ⚠️ **DANH SÁCH NÀY CHƯA CÓ TRONG CODE** (kế hoạch). Bảng đăng ký hiện có **16 hằng tên**
([`eCommerceMetrics.cs:16-78`](../../../shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs), danh sách `All` `:81`); test
**không** còn đếm cứng số lượng ([`MetricsTests.cs:64-74`](../../../test/eCommerce.Tests/Observability/MetricsTests.cs)).

| Tên metric | Loại | Nhãn (hữu hạn) | Ý nghĩa / ngưỡng | Đã đăng ký? |
|---|---|---|---|---|
| `shipping_cod_adjust_requested_total` | Counter | `provider`, `result` (`otp_sent`/`no_otp`/`pending_approval`) | số yêu cầu đổi COD đã ghi nhận | ❌ **chưa có** — kế hoạch GĐ2 |
| `shipping_cod_adjust_confirmed_total` | Counter | `provider` | số lần đổi COD **đã xác nhận bằng đọc lại** (D4) | ❌ chưa có |
| `shipping_cod_adjust_failed_total` | Counter | `provider`, `reason` (`otp_invalid`/`otp_expired`/`permission_denied`/`status_not_allowed`/`amount_invalid`/`not_found`/`unknown`) | ⭐ phân biệt **hãng từ chối** (→ `Failed`, §3.2 #19) vs **không xác định** (→ `Unknown`) | ❌ chưa có |
| `shipping_cod_amount_mismatch_total` | Counter | `provider` | số lần lệch tiền COD (so bằng `QuyDong()`) | ❌ chưa có |
| `shipping_cod_collected_amount_total` | Counter | `provider` | tổng tiền COD đã thu (đơn vị: **đồng** — ghi rõ đơn vị) | ❌ chưa có |
| `shipping_cod_pending_amount` | Gauge | — | tổng COD **chưa thu** đang tồn; **> ngưỡng liên tục ⇒ cảnh báo** | ❌ chưa có |

> ✅ **Nhãn dùng lại đúng tập cho phép** ở [`eCommerceMetrics.cs:192-212`](../../../shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs) (`Allowed`)
> (`provider`, `reason`, `result`, `kind`, `status`, `module`…) ⇒ **không** phải sửa `eCommerceMetricTags.Allowed`.
> 🚨 **CẤM** dùng `shipmentId`/`trackingCode`/`orderId`/`adjustmentId`/`otp` làm nhãn (`XC-005` BR-009 —
> mỗi giá trị nhãn tạo **một chuỗi thời gian riêng** ⇒ **nổ** hệ thống metric). `adjustmentId` **chỉ** được ở **log**.
>
> ⚠️ **Hệ quả bắt buộc:** thêm 6 metric ⇒ **phải** thêm 6 hằng + vào `eCommerceMetricNames.All` + 6 instrument vào
> `eCommerceMetrics`, **đồng thời** sửa `XC-005` §5.1; thiếu một trong các bước ⇒ `MetricsTests` **ĐỎ** (§11 mục 7).
> 📌 **Việc này thuộc KẾ HOẠCH — chưa có trong code.**

**Log (bắt buộc có `CorrelationId` — `XC-005` §5.2)**

| Sự kiện | Mức log | Trường | Ghi chú |
|---|---|---|---|
| Yêu cầu đổi COD đã ghi nhận | `Information` | `CorrelationId`, `Provider`, `ShipmentId`, `AdjustmentId`, `OldCodAmount`, `NewCodAmount`, `DurationMs` | **cấm** log `Reason` nếu chứa PII khách (phải che) |
| OTP đã gửi | `Information` | `CorrelationId`, `Provider`, `AdjustmentId`, `OtpExpiresAtUtc` | 🚨 **TUYỆT ĐỐI KHÔNG** log giá trị OTP (BR-04) |
| OTP **thất bại** | `Warning` | `CorrelationId`, `AdjustmentId`, `OtpAttemptCount`, `ErrorCode = eCommerce:Shipping:0303` | phải có dấu vết (BR-13) |
| Đổi COD đã xác nhận | `Information` | `CorrelationId`, `Provider`, `ShipmentId`, `AdjustmentId`, `NewCodAmount`, `ConfirmedAtUtc` | |
| Trạng thái **không xác định** | `Error` | `CorrelationId`, `Provider`, `AdjustmentId`, `ErrorCode = eCommerce:Shipping:0309` | kèm lý do **đã che** |
| Lệch tiền | `Warning` | `CorrelationId`, `Provider`, `ShipmentId`, `kind`, `expected`, `actual` (đã format) | ⭐ `ShipmentId` **chỉ ở log** — **cấm** làm nhãn metric |
| Vào `PendingApproval` (vượt ngưỡng / Setting trống / về `0` — `D-599`) | `Information` | `CorrelationId`, `AdjustmentId`, `RequestedBy`, `Threshold`, `PendingReason` ∈ {`ZeroAmount` (`NewCodAmount = 0`), `ThresholdUnset` (`Cod.ApprovalThresholdAmount` trống), `DailyCapUnset` (`Cod.MaxAdjustmentsPerShipmentPerDay` trống), `AboveThreshold` (`\|New − Old\|` > ngưỡng)} — đúng bốn nhánh guard §3.2 #1, lấy nhánh **đầu tiên** khớp theo thứ tự này (tập hữu hạn, chỉ ở log — không làm nhãn metric; người xử lý SLA `D-606` đọc lý do) | **không** log số điện thoại |
| Job khởi động/dừng/lỗi | `Information`/`Error` | `JobName`, `CorrelationId`, `DurationMs` | ⚠️ **cấm** log mỗi nhịp khi rỗng (`XC-005` BR-004) |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input chính | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01** | Đổi COD **có OTP** chạy đúng 2 bước | Unit | hãng `RequiresOtp = true` | `Requested → OtpSent`; **không** lưu OTP; `Verify` ⇒ `Confirmed` | BR-01, BR-03 |
| **TC-02** | Hãng **KHÔNG** cần OTP | Unit | `RequiresOtp = false` | `Requested → Confirmed` **1 bước**; **0** OTP sinh ra | BR-03, **BR-02** |
| **TC-03** | 🚨 **OTP sai ⇒ NÉM `0303`**, không đổi `CodAmount` | Unit | OTP sai | `BusinessException` `eCommerce:Shipping:0303`; `OtpAttemptCount = 1` | **BR-13** |
| **TC-04** | **Idempotent**: gửi 100 lần cùng `RequestKey` (trường body) — gồm ca **POST lặp mất header** (BFF/proxy bỏ `Idempotency-Key`) và ca **POST lặp không mang khoá** | **Integration** | (a) cùng `RequestKey` × 100 (tuần tự **và** 10 luồng đồng thời) · (b) POST thứ hai **không** có `RequestKey` trong body; kèm ca POST thứ hai **mất header nhưng body vẫn có `RequestKey`** ⇒ vẫn trả bản ghi cũ | (a) **1** dòng `ShpCodAdjustments`; **1** lời gọi hãng; mọi lần trả bản ghi cũ (`200`) hoặc `Messaging:0002` khi đồng thời, **không** có OTP thứ hai · (b) `0315`, **0** dòng ghi (không có khoá tự sinh — `D-120`); mất header mà body có khoá ⇒ **không** lỗi, trả bản ghi cũ (`200`) | **BR-12**, NFR-004 |
| **TC-05** | 🚨 **OTP không rò rỉ** | Unit (quét) + **Integration** | payload có `otp` | **0** cột DB chứa OTP; **0** dòng log chứa OTP; DTO ra **không** có trường `otp` | ⭐ **BR-04**, NFR-003 |
| **TC-06** | Tiền so bằng **số nguyên đồng** (`ShippingMoney.ToVndMinorUnits` — `QuyDong()`) | Unit | `350000.0` vs `350000.00` VND | **bằng nhau**; lệch 1 đồng ⇒ **có** `Discrepancy` | **BR-09**, NFR-006 |
| **TC-07** | **`200 OK` KHÔNG đủ** — đọc lại không khớp | Unit | hãng trả `200`, đọc lại ra số **cũ** | `Status = Unknown` + `Discrepancy.CodAdjustNotApplied`; **`CodAmount` KHÔNG đổi** | ⭐ **BR-10**, BR-11 |
| **TC-08** | **Trần COD của hãng** | Unit (lý thuyết) | `5_000_001` | `BusinessException` `eCommerce:Shipping:0308` | **BR-02** |
| **TC-09** | **Trạng thái vận đơn không cho sửa** | Unit | `delivered` | `eCommerce:Shipping:0302`; **0** lời gọi hãng | **BR-01** |
| **TC-10** | **Hết hạn OTP (TTL)** | Unit (đồng hồ giả) | yêu cầu `OtpSent` có `now > OtpExpiresAtUtc` (cả ca job tự đóng lẫn ca CSKH nhập OTP đúng) | `OtpSent → OtpExpired` (cạnh §3.2 #9, **không** đi qua `OtpFailed`); nhập OTP đúng vẫn bị từ chối `0303`; **0** yêu cầu mới tự sinh, **0** lời gọi hãng (fake đếm), **0** lần gửi lại OTP tự động, **0** `Discrepancy` (TTL `300 s` — `D-602`, chưa xác minh với hãng — Q3) | **BR-05** |
| **TC-11** | **Chạm trần số lần thử OTP** (§3.2 #7–#9) | Unit | 6 lần nhập sai liên tiếp trong TTL (`OtpMaxAttempts = 5`), fake hãng trả `OTP_NOT_VALID` và đếm lời gọi | lần 1–4 ⇒ `eCommerce:Shipping:0303`, `Status = OtpFailed`, `OtpAttemptCount` = 1…4 · lần 5 ⇒ `eCommerce:Shipping:0306`, `Status = OtpExpired` (từ `OtpSent`, không dừng ở `OtpFailed`), fake đếm **đúng 5** lời gọi · lần 6 ⇒ `0303` (không phải `0302`/`0306`), `Status` giữ `OtpExpired`, **0** lời gọi hãng thêm | **BR-06**, BR-13 |
| **TC-12** | **Ngưỡng duyệt** | Unit | (a) chênh lệch > ngưỡng · (b) sau đó `ApproveAdjustmentAsync` bởi người có `.Approve` | (a) `Status = PendingApproval`; **0** lời gọi hãng · (b) `PendingApproval → Requested` rồi **cùng lời gọi** chạy tiếp: đúng **1** lời gọi sinh OTP → `OtpSent` (hoặc `Confirmed` nếu A1); **không** quay lại `PendingApproval` dù ngưỡng trống/vẫn bị vượt (guard #1 có `ApprovedBy IS NULL`) | **BR-07** |
| **TC-13** | **Tự duyệt theo Setting** | Unit | người duyệt = người yêu cầu; hai ca: `Cod.RequireDistinctApprover` bật / tắt (mặc định) | bật ⇒ `eCommerce:Shipping:0302` + log `Warning` + audit; tắt ⇒ duyệt được, **vẫn** có audit | **BR-07** |
| **TC-14** | **`Reason` bắt buộc** | Unit | `Reason = null` / `"abc"` (cả `RequestAsync` và `RejectAsync`) | `eCommerce:Shipping:0312`; **0** dòng ghi | **BR-08** |
| **TC-15** | **Trần số lần đổi/ngày** | Unit | Setting `Cod.MaxAdjustmentsPerShipmentPerDay = 3` (và ngưỡng duyệt điền, chênh lệch dưới ngưỡng); yêu cầu thứ 4 trong cùng ngày giờ Việt Nam | `eCommerce:Shipping:0304`; **0** dòng, **0** lời gọi hãng | **BR-07** |
| **TC-16** | **Hãng chưa cấu hình ⇒ fail-closed** | Unit | `Cod.Enabled = false` / path rỗng / Setting `Cod.OtpTtlSeconds` hoặc `Cod.OtpMaxAttempts` trống khi hãng cần OTP | `eCommerce:Shipping:0101` (**không** `0207`); **không** chấp nhận mặc định | **BR-02** |
| **TC-17** | **Xung đột ghi chuyển trạng thái (`xmin`) ⇒ NÉM LỖI** | **Integration** | 2 luồng cùng `Verify` | **đúng 1** thành công; luồng kia **NÉM** `0309` | **BR-13** (`XC-002` E7) |
| **TC-18** | **Trạng thái hấp thụ** | Unit | `Confirmed → OtpSent` | `eCommerce:Shipping:0302` + log `Error` | **BR-13** |
| **TC-19** | **Timeout hãng ⇒ `Unknown` rồi NÉM `0309`, KHÔNG retry mù** (E10, §3.2 #10) | Unit + Integration (HTTP) | fake hãng (a) ném timeout ở bước 5 (`RequestOtpAsync`) · (b) trả `5xx` ở bước 8 (`ChangeCodWithOtpAsync`) · (c) sau (a), POST yêu cầu mới cùng vận đơn với `RequestKey` khác | (a)(b) `Status = Unknown` + `CodAdjustUnknown` **đã commit** (đọc lại DB sau khi ném); NÉM `eCommerce:Shipping:0309`, qua host ra HTTP `409` (không `200`, không `403`); fake đếm đúng **1** lời gọi, **0** lần gọi lại · (c) `0313` (yêu cầu `Unknown` giữ chỗ BR-022) | ⭐ **BR-11**, BR-22 |
| **TC-20** | **Lệch tiền ⇒ `Discrepancy`, không tự sửa** | **Integration** | hãng báo khác | `CodAmount` **giữ nguyên**; có `Discrepancy`; ETO phát ra | **BR-14** |
| **TC-21** | **`Collected` chỉ khi dòng đối soát `REC-003` khớp** (`D-114`/P4) — (a)(b) ở WP-28; (c)(d) 🔶 **WP-29 (`D-620`/`D-627`)** (cần `CodLineMatchedEto`) | **Integration** | (a) webhook `Collected`, chưa đối soát · (b) hãng báo `Delivered` + đọc lại ra đã thu, **chưa** có dòng `REC-003` · (c) có dòng `REC-003` khớp (`CodLineMatchedEto`, vận đơn đã `Delivered` + `ConfirmedAtUtc`) · (d) dòng `REC-003` lệch số | (a)(b) `ShpCodRecords` **≠** `Collected` (trạng thái hãng chỉ tham khảo), có `Discrepancy`, `0310` nếu cố chuyển · (c) `Collected` + `CollectedAtUtc` + `ReconLineId` + ETO `CodCollectedEto` (thứ tự đến khác: `TC-63`) · (d) **không** `Collected`, `Discrepancy.AmountMismatch` | **BR-14** + `SHP-002` BR-004 |
| **TC-22** | **Job đối soát bỏ qua nhịp có log + metric** | Unit | `SkipIfBusy`, 2 instance | **không** ném; log + `lock_skipped_total{module="shipping"}` | **BR-15** (`XC-003` BR-010) |
| **TC-23** | **Job chạy lại cùng kỳ / qua nhiều kỳ** (luật `RunId` + partial unique của `SHP-002` BR-013, áp cho `Kind` `CodAdjustNotApplied`/`CodAdjustUnknown`) | **Integration** | (a) 2 lần cùng `runId` · (b) 2 kỳ khác `runId` khi lệch còn đó | (a) **0** `Discrepancy` nhân đôi · (b) vẫn **1** dòng chưa xử lý mỗi `(ShipmentId, Kind)`, `LastSeenAtUtc` đổi, **1** `ShipmentDiscrepancyFoundEto` (`Kind` tương ứng — S3) | **BR-12** |
| **TC-24** | **Cách ly tenant** | **Integration** | yêu cầu của tenant A cho vận đơn của B | **không** chạm dữ liệu B | **BR-19**, NFR-012 |
| **TC-25** | **`[Authorize]` cấp class** | Unit (reflection) | quét assembly ShippingHub | **0** vi phạm; **0** `[AllowAnonymous]` trong `SHP-003` | **BR-16** (`XC-004` BR-001) |
| **TC-26** | **Mọi permission dùng trong `[Authorize]` đã định nghĩa** | Unit (quét) | so với `eCommercePermissionDefinitionProvider` | **0** permission "mồ côi" | **BR-16** |
| **TC-27** | **Không hard-code tham số hãng** | Unit (grep) | tìm `ghn`, `5000000`, URL trong `modules/ShippingHub` | **0** literal trong code nghiệp vụ | ⭐ **BR-02** |
| **TC-28** | **Metric nằm trong bảng đăng ký + nhãn hữu hạn** | Unit | so `eCommerceMetricNames.All` | **0** metric ngoài bảng; **0** nhãn cardinality cao | **BR-20** (`XC-005` BR-008/BR-009) |
| **TC-29** | **CHECK constraint ở tầng DB thật** | **Integration** | chèn `Confirmed` với `ConfirmedAtUtc = null`/`OtpSent` với `RequiresOtp = false` bằng SQL thô | **DB CHẶN** | ⭐ **BR-10/B3** — trả lời *"bỏ tầng ứng dụng đi, DB có chặn không?"* (`XC-003` D2) |
| **TC-30** | **`0` `double`/`float` trong module** | Unit (reflection) | duyệt mọi property/field | **0** xuất hiện | NFR-005 |
| **TC-31** | **`0` so sánh `==` trên tiền** | Unit (quét) | quét mã nguồn module | **0** match | NFR-006, **BR-09** |
| **TC-32** | **Yêu cầu treo được job đóng** (đồng hồ giả) | **Integration** | (a) `Requested` quá `StaleRequestMinutes` · (b) `OtpSent` quá `OtpExpiresAtUtc` · (c) `PendingApproval` lâu bao nhiêu cũng được | (a) sau ≤ **2 nhịp** ⇒ `Unknown` + `Discrepancy.CodAdjustUnknown` · (b) ⇒ `OtpExpired`, **0** `Discrepancy`, **0** lời gọi hãng · (c) **không** đổi (chờ người) | NFR-011 |
| **TC-33** | **Mã lỗi chỉ ở `ShippingHubErrorCodes`** | Unit (quét) | quét `modules/ShippingHub` + `eCommerceConsts.ErrorCodes` | **0** literal `eCommerce:Shipping:*` ngoài `ShippingHubErrorCodes`; **0** mã Shipping trong `eCommerceConsts.ErrorCodes`; thêm vi phạm ⇒ **đỏ**; mỗi mã `0301`–`0315` khai **đúng 1** lần **và** có `options.Map` ở host (thiếu map ⇒ **đỏ**), **không** còn `0004`/`0007`/`0016`–`0025` (dải cũ — `D-114` R0 `SHP-001`-Q7); `0101`/`0111` dùng lại của `SHP-001`, không khai bản thứ hai; **0** chỗ luồng COD ném `WebhookNotConfigured` (`0207`) | **BR-17** (`XC-003` F2) |
| **TC-34** | **Không giữ transaction qua lời gọi hãng** | Unit (quét) + **Integration** | đọc mã nguồn `ShipmentCodAppService`/`IShipmentCodAdjuster` + job nhặt lại/đối soát; integration: gọi hãng giả có độ trễ, đo `pg_stat_activity` | (a) mỗi method/job điều phối có `[UnitOfWork(isTransactional: false)]`; (b) mọi `IUnitOfWorkManager.Begin` có `requiresNew: true`; (c) **0** lời gọi `ICodProviderClient` **bên trong** một `Begin`; (d) integration: **0** transaction mở trong lúc chờ hãng. Thiếu (a)/(b)/(c)/(d) ⇒ **đỏ** | ⭐ **BR-18** (D8), tương ứng `SHP-001` `TC-08` |
| **TC-35** | 🚨 **`Order` so-và-đặt COD** (`D-117`) — hàm mới trên `Order` (WP-28 lát `W28-2f`, `D-626`; mã `eCommerce:Order:0013` — CR `SAL-003`) | Unit (Sales.Domain) | `Order.CodAmount = 100_000`: (a) `codCu = 90_000` (b) `codMoi` âm (c) tiền tệ ≠ `Order.Currency` (d) `CodAmount = null` (e) `codCu = 100_000`, `codMoi = 80_000` | (a)(c)(d) NÉM `eCommerce:Order:0013` (mã mới cuối dải `OrderErrorCodes`); (b) NÉM `eCommerce:Order:0011` (cùng luật `DatVanChuyen`, `Order.cs:300-305`); mọi ca NÉM ⇒ `CodAmount` **giữ nguyên**; (e) `CodAmount = 80_000`, **0** dòng `OrderStatusHistory`, trạng thái đơn **không đổi** | **BR-21**, BR-09 |
| **TC-36** | **Handler Sales idempotent + sai thứ tự** (`D-117`) | Unit (Sales.Application) | (a) cùng `CodAdjustmentConfirmedEto` 2 lần · (b) A(`100_000 → 80_000`), B(`80_000 → 70_000`), B đến **trước** A · (c) đơn không tồn tại | (a) đổi **đúng 1** lần · (b) B **NÉM** (inbox thử lại), sau khi A áp thì B áp được, kết quả `70_000` · (c) **NÉM** (không nuốt im lặng) | **BR-21**, BR-12 |
| **TC-37** | **Vận đơn `Generation = 2` nhận COD mới** (`D-109`/`D-117`) | **Integration** | đổi COD `Confirmed` → huỷ vận đơn → tạo lại | `Shipment` `Generation = 2` đọc COD **mới** qua hợp đồng Sales (không phải COD cũ) | **BR-21**, BR-01 |
| **TC-38** | **ETO COD phải có người nhận** | Unit (`EventCoverageScanTests`, `test/eCommerce.Tests/EventCoverage/`) | quét assembly có Sales + ShippingHub | `CodAdjustmentConfirmedEto` có ≥ 1 handler (Sales); xoá handler ⇒ **đỏ** | **BR-21** |
| **TC-39** | **Sales không phát lại ETO COD, không đổi trạng thái đơn** | Unit (quét) | quét `modules/Sales` | **0** lời gọi `PublishAsync` kiểu `Cod*Eto`; handler **không** ghi `OrderStatusHistory`, **không** gọi hàm đổi trạng thái đơn | **BR-21** |
| **TC-40** | 🚨 **COD lẻ ⇒ NÉM `0111`** (`D-114`/Q11) | Unit | CSKH nhập `NewCodAmount = 250000.5` | `eCommerce:Shipping:0111`; **0** dòng `ShpCodAdjustments`; **0** lời gọi hãng (fake đếm); **không** làm tròn | **BR-09** |
| **TC-41** | **Đúng MỘT hàm `decimal → long`** | Unit (quét kiến trúc) | quét `modules/ShippingHub` + `shared/eCommerce.Kernel` | **1** hàm đổi ở `ShippingHub.Domain` (`ShippingMoney.ToVndMinorUnits`, do `SHP-001` khai — luồng COD gọi lại, không viết hàm thứ hai); **0** `IRoundingPolicy` trong luồng COD; **0** `ToMinorUnits` thêm ở Kernel; thêm hàm thứ hai ⇒ **đỏ** | **BR-09** |
| **TC-42** | **Khoá lock không tiền tố `ecommerce:`** (`D-82`, Q5) | Unit (quét) | quét `modules/ShippingHub` (gồm `ShippingHubLockKeys`) | **0** literal chuỗi bắt đầu `ecommerce:` | **BR-15** |
| **TC-43** | **Setting trống, hoặc đổi COD về `0` ⇒ `PendingApproval`** (`D-114`/P1, `D-599`) | Unit | (a) `Cod.ApprovalThresholdAmount` trống · (b) `Cod.MaxAdjustmentsPerShipmentPerDay` trống · (c) ngưỡng `X`, chênh lệch ≤ `X`, `NewCodAmount ≠ 0` · (d) ngưỡng `2.000.000`, trần `3` (chưa vượt), `OldCodAmount = 300.000` ⇒ `NewCodAmount = 0` (chênh lệch dưới ngưỡng); rồi người có `.Approve` duyệt · (e) ngưỡng `2.000.000`, trần `3` đã có 3 yêu cầu **đã hấp thụ** (vd `Rejected`/`Failed`/`OtpExpired` — vẫn đếm vào trần, `D-600`/`D-624`) trong cùng ngày giờ VN, **0** yêu cầu chưa hấp thụ (còn yêu cầu mở ⇒ `0313` tới trước trần), yêu cầu thứ 4 `300.000 → 0` (`D-624`) | (a)(b) `Status = PendingApproval`, **0** lời gọi hãng, có audit · (c) không vào `PendingApproval` · (d) `Status = PendingApproval`, **0** lời gọi hãng, có audit; **đỏ** nếu đi thẳng `Requested → OtpSent`/`Confirmed`; sau khi duyệt chạy tiếp bước 5–7, **không** quay lại `PendingApproval` (guard #1 `ApprovedBy IS NULL`) · (e) NÉM `eCommerce:Shipping:0304`, **0** dòng `ShpCodAdjustments`, **0** lời gọi hãng (fake đếm); **đỏ** nếu ghi dòng/`PendingApproval` hoặc gọi hãng | **BR-07** |
| **TC-44** | **Hãng không đọc lại được ⇒ NÉM** (`D-114`/P5) | Unit | provider giả `SupportsReadBackCod = null` (mặc định), hãng trả `200` | `eCommerce:Shipping:0101`; **không** `Confirmed`; **0** lời gọi đổi COD | **BR-10**, BR-02 |
| **TC-45** | **GHN endpoint `null` ⇒ NÉM** | Unit | GHN `CodChangeApiPath = null` hoặc `CodReadApiPath = null` | `eCommerce:Shipping:0101`; **0** lời gọi hãng; `Cod.RequiresOtpToChangeCod = true` vẫn là luồng 2 bước | **BR-02**, BR-10 |
| **TC-46** | **GHTK fail-closed** (Q1) và **`RequiresOtpToChangeCod = null` không bị ánh về `false`** | Unit | (a) `ghtk.Cod.RequiresOtpToChangeCod = null`, đổi COD `null` · (b) hãng giả có `CodChangeApiPath` + `CodReadApiPath` **đã điền** nhưng `RequiresOtpToChangeCod = null` | (a)(b) `eCommerce:Shipping:0101` **trước** mọi lời gọi hãng (fake đếm **0**); (b) **không** đi nhánh A1 một bước/không OTP | **BR-02** |
| **TC-47** | **Quota hãng ⇒ NÉM, đúng 1 lời gọi** (Q4) | Unit | provider giả trả `QuotaExceeded` | `eCommerce:Shipping:0311`; fake đếm **đúng 1** lời gọi; `Unknown` + `CodAdjustUnknown`; **0** retry | **BR-11** |
| **TC-48** | **Từ chối yêu cầu `PendingApproval`** (A6, §3.2 #3) | Unit | (a) người có `.Approve` từ chối kèm `Reason` ≥ 10 ký tự · (b) người thiếu quyền · (c) yêu cầu đang `OtpSent` · (d) `Reason` `"abc"` | (a) `Rejected`, `CodAdjustmentFailedEto` phát, **0** lời gọi hãng; sau đó vận đơn nhận được yêu cầu mới (bản `Rejected` hấp thụ, không còn chiếm partial UNIQUE) · (b) lỗi phân quyền của ABP (`403`, **không** phải `0305`) cho cả `RejectAdjustmentAsync` lẫn `ApproveAdjustmentAsync`; **0** dòng đổi · (c) `0305` (`409`) · (d) `0312` | **BR-07**, BR-13, BR-16 |
| **TC-49** | 🚨 **Tối đa MỘT yêu cầu chưa hấp thụ / vận đơn** (§8.1 #14) | **Integration** | CSKH A yêu cầu `250k→300k` (đang `OtpSent`), CSKH B (khoá TTL đã nhả) yêu cầu `250k→350k` với `RequestKey` khác; lặp với A ở `PendingApproval`/`OtpFailed`/`Unknown`; chèn SQL thô dòng thứ hai chưa hấp thụ | B nhận `0313`, **0** dòng ghi, **0** lời gọi hãng; ở A `Confirmed`/`Failed`/`OtpExpired`/`Rejected` thì B được tạo; SQL thô ⇒ `23505` | ⭐ **BR-22** |
| **TC-50** | 🚨 **So-và-đặt `ShpShipments.CodAmount` khi `Confirmed`** (§8.1 #15, E17) | **Integration** | yêu cầu `Old = 250k`, `New = 300k`, trước B3 một đường ngoài đổi `CodAmount = 270k` (mô phỏng vi phạm D9) | B3 `UPDATE … WHERE CodAmount = 250k` ảnh hưởng **0** dòng ⇒ yêu cầu `Unknown` + `Discrepancy.AmountMismatch`, `CodAmount` **giữ 270k**, **không** phát `CodAdjustmentConfirmedEto`, `0314`; ca thuận (`CodAmount = 250k`) ⇒ `300k` + đúng 1 ETO | ⭐ **BR-22**, BR-14 |
| **TC-51** | **Độ trễ sinh OTP / xác thực OTP** | Integration (benchmark) | hãng giả: (a) trả ngay · (b) trễ cố định 200 ms/lời gọi; 100 lần mỗi ca | (a) p95 bước sinh OTP **< 300 ms** · (b) p95 xác thực end-to-end **< 2 s** | NFR-001, NFR-002 |
| **TC-52** | **Khoá phân tán đúng quy ước** | Unit (quét) | quét `modules/ShippingHub` | **1** khoá/thao tác đổi COD · **0** acquire lồng **cùng tên khoá** · **0** acquire thiếu timeout | NFR-007, **BR-15** |
| **TC-53** | **`CorrelationId` có ở mọi log luồng đổi COD** | Integration | chạy trọn luồng yêu cầu → xác thực → `Confirmed`, thu log | **100 %** dòng log của luồng có `CorrelationId` | NFR-008 |
| **TC-54** | **Job đối soát không ngập log** | Integration | job chạy khi **rỗng** 1 nhịp | **< 10** dòng log/nhịp, **0** dòng `Information` trong vòng lặp | NFR-009 |
| **TC-55** | **Phát hiện lệch tiền trong ≤ 1 nhịp** | Integration (`TimeProvider`) | hãng giả báo COD khác số ta giữ | `Discrepancy.AmountMismatch` xuất hiện sau **≤ 1** nhịp job (15 phút giả) | NFR-010 |
| **TC-56** | **Audit đầy đủ** | Integration | đổi COD tới `Confirmed` | dòng `ShpCodAdjustments` có `Reason` + `RequestedBy` + `ConfirmedAtUtc` (+ `ApprovedBy` nếu có duyệt): **100 %** | NFR-013, **BR-08** |
| **TC-57** | **Thiếu `RequestKey` hoặc header ≠ body ⇒ NÉM** (E15, D6, `D-120`) | Unit | (a) `RequestAsync` không có/rỗng/toàn khoảng trắng/65 ký tự `RequestKey` · (b) header `Idempotency-Key = "A"` mà body `RequestKey = "B"` · (c) header vắng, body hợp lệ · (d) header = body | (a)(b) `eCommerce:Shipping:0315` ném ở app service (gọi in-process không qua HTTP cũng ném); **0** dòng `ShpCodAdjustments`, **0** lời gọi hãng, **0** `Guid` do server sinh · (c)(d) không ném `0315`, ghi 1 dòng | **BR-12** |
| **TC-58** | **Xung đột khoá chống trùng** (E12) | Unit + Integration | (a) cùng `RequestKey` khác `NewCodAmount` · (b) hai POST đồng thời cùng khoá · (c) trần `3` (`D-600`): yêu cầu thứ 3 trong ngày đã ghi dòng (`OtpSent`), POST lặp cùng `RequestKey` + payload (BFF retry) · (d) yêu cầu đã ghi dòng, vận đơn sau đó chuyển sang trạng thái không cho đổi, POST lặp cùng `RequestKey` + payload | (a) `eCommerce:Messaging:0001` (`PayloadConflict`), **không** ghi đè · (b) một bên `eCommerce:Messaging:0002` (`DangXuLy`), không OTP thứ hai · (c)(d) trả **bản ghi cũ** (cùng `AdjustmentId`), **không** `0304`/`0302`, **0** dòng thêm, **0** lời gọi hãng (fake đếm) — **đỏ** nếu trần/trạng thái kiểm trước tra phát lại (§1 bước 3, DOCREV #21) | **BR-12** |
| **TC-59** | **`Unknown` khi COD hãng khác cả cũ lẫn mới, và lối ra đóng thủ công** (§3.2 #17, #18, A7) | Unit | (a) yêu cầu `Unknown` (`Old = 250k`, `New = 300k`), job đọc lại ra `270k` qua 2 kỳ, rồi kế toán gọi `ResolveDiscrepancyAsync` · (b) sau (a), kế toán gọi `CloseUnknownAdjustmentAsync` khi hãng vẫn `270k` · (c) như (b) nhưng lần đối soát trong lời gọi đọc ra `300k` · (d) gọi trên yêu cầu `OtpSent` / người thiếu `.Cod.CloseUnknown` (kể cả người **có** `.Discrepancies.Resolve` — `D-562`) / `Reason = "abc"` · (e) ca so-và-đặt #12 lệch (`CodAmount = 260k`, hãng `300k`) rồi đóng thủ công | (a) giữ `Unknown`; `Discrepancy.AmountMismatch` không nhân đôi; `CodAmount` **không** đổi; `ResolveDiscrepancyAsync` **không** đổi trạng thái yêu cầu · (b) `Failed`, có `ClosedBy`/`ClosedAtUtc`, đúng **1** `CodAdjustmentFailedEto`, `CodAmount = 250k`, `Discrepancy` **vẫn mở**, yêu cầu mới cho vận đơn được tạo (không `0313`) · (c) `Confirmed` theo #12, **không** `Failed`, `ClosedBy = null` · (d) `0302` / lỗi phân quyền ABP `403` (**0** lời gọi hãng, kể cả lần đối soát trong #18) / `0312`, **0** dòng đổi; người **có** `.Cod.CloseUnknown` ⇒ chạy như (b) · (e) `Failed`, `CodAmount` giữ `260k` | **BR-11**, BR-14, BR-22 |
| **TC-60** | **Tạo/cập nhật `ShpCodRecords`** (§3.3) + **backfill** (§11) | **Integration** | (a) `ShipmentCreatedEto` 2 lần · (b) đổi COD `Confirmed` khi dòng `Pending` · (c) `Confirmed` khi chưa có dòng · (d) DB có sẵn 4 `ShpShipments` trước migration: `Created` (có mã hãng), `Delivered`, `Cancelled`, `Draft` (chưa có mã); chạy migration, rồi chạy lại **câu backfill** lần hai · (e) sau (d), `ShipmentCreatedEto` của vận đơn `Created` mới tới handler · (f) quét bù (`D-629`): vận đơn `Created` có mã hãng, xoá dòng `ShpCodRecords` (giả mất ETO); vận đơn `Cancelled` thiếu dòng; tenant B có vận đơn thiếu dòng; (f1) gọi **lõi quét bù theo tenant** 2 lần trong `CurrentTenant.Change(A)` · (f2) chạy job đối soát COD thật 1 nhịp (liệt kê mọi tenant, đồng hồ giả) | (a) **1** dòng `Pending`, `Amount = CodAmount` · (b) `Amount` = COD mới cùng UoW · (c) B3 tạo dòng `Pending` thay vì bỏ qua · (d) đúng **3** dòng: `Created`/`Delivered` ⇒ `Pending`, `Cancelled` ⇒ `Cancelled`, `Amount = CodAmount`, `Currency = CodCurrency`; `Draft` **0** dòng; lần chạy hai **không** thêm dòng, **không** `23505` · (e) handler **không** ném, vẫn **1** dòng · (f1) lần 1: vận đơn `Created` của A có đúng **1** dòng `Pending`, `Amount = CodAmount`; vận đơn `Cancelled` có dòng `Cancelled`; lần 2: **0** dòng mới; tenant B **0** dòng bị chạm · (f2) mỗi tenant được bù **đúng** dòng của chính nó (B có dòng của B), **0** dòng chéo tenant; **0** lệnh SQL thô xuyên tenant (đi qua cùng cửa tạo dòng của handler) | **BR-14**, BR-12 |
| **TC-61** | 🚨 **Hãng từ chối dứt khoát ⇒ `Failed`, không `Unknown`** (§3.2 #19, E8/E9) | Unit + **Integration** (partial UNIQUE) | fake hãng trả lần lượt `PermissionDenied`, `StatusNotAllowed`, `AmountInvalid`, `NotFound` — mỗi ca ở (i) bước 5 (`RequestOtpAsync`, từ `Requested`) và (ii) bước 8 (`ChangeCodWithOtpAsync`, từ `OtpSent`); sau đó cùng vận đơn gửi yêu cầu mới (`RequestKey` khác) | mỗi ca: `Status = Failed`, `FailureCode` = mã ném, `FailureReason` đã che, đúng **1** `CodAdjustmentFailedEto`, **0** `Discrepancy`, `CodAmount` **không** đổi, fake đếm đúng **1** lời gọi (0 retry); ném `0302`/`0302`/`0308`/`0301`; yêu cầu mới **được tạo** (không `0313`); job nhặt treo chạy 2 nhịp ⇒ dòng `Failed` **không** bị đưa sang `Unknown` | ⭐ **BR-13**, BR-11, BR-22 |
| **TC-62** | **Số âm / không đổi ⇒ `0308`, không `500`; đủ trần + không đổi ⇒ `0304`** (E1, E18, E4 — `D-625`) | Unit | (a) `NewCodAmount = -1000` (kèm `RequestKey`, `Reason` hợp lệ) — cả khi hàm đổi số nguyên đồng là `ShippingMoney.ToVndMinorUnits` thật · (b) `CodAmount = 300.000`, `NewCodAmount = 300000.00m`; sau đó gửi yêu cầu hợp lệ `300.000 → 250.000` (`RequestKey` mới), trần `3` · (c) `CodAmount = 0`, `NewCodAmount = 0`, ngưỡng `2.000.000` · (d) hãng `RequiresOtpToChangeCod = false`, `300.000 → 250.000` đã `Confirmed`, POST lại cùng `RequestKey` + payload · (e) ngưỡng `2.000.000`, trần `3` đã có 3 yêu cầu **đã hấp thụ** (vd `Rejected`/`Failed`/`OtpExpired` — vẫn đếm vào trần, `D-600`/`D-624`) trong cùng ngày giờ VN, **0** yêu cầu chưa hấp thụ (còn yêu cầu mở ⇒ `0313` tới trước trần), `CodAmount = 300.000`, yêu cầu thứ 4 (`RequestKey` mới) `NewCodAmount = 300000.00m` (`D-625` (3)) | (a) `eCommerce:Shipping:0308` (**không** `ArgumentOutOfRangeException`); **0** dòng `ShpCodAdjustments`; **0** lời gọi hãng (fake đếm) · (b) `0308`, **0** dòng, **0** lời gọi hãng; yêu cầu hợp lệ sau đó **được tạo** (lần bị chặn không đếm vào trần) · (c) `0308`, **không** `PendingApproval`, **0** dòng · (d) trả bản ghi cũ (`Confirmed`), **không** `0308`, **0** lời gọi hãng thêm — **đỏ** nếu kiểm "không đổi" đặt trước idempotency · (e) `eCommerce:Shipping:0304` (**không** `0308`), **0** dòng, **0** lời gọi hãng (fake đếm) — **đỏ** nếu §1 bước 3 đảo (b) trần với (c) số không đổi (DOCREV #31) | **BR-09**, BR-13, BR-07 |
| **TC-63** | 🚨 **Handler `CodLineMatchedEto` — khớp đến trước khi vận đơn xác nhận** (`D-123` (3), §3.3, §7.2; = `REC-003` `TC-31`) — WP-28: các nhánh (a)(c)–(h) chạy qua **hàm miền** (`GhiNhanDongDoiSoatKhop`/`DanhGiaLaiKhiVanDonXacNhan`) và handler `ShipmentDeliveredEto`/quét bù; 🔶 **WP-29 (`D-620`/`D-627`)**: đường ETO qua handler `CodLineMatchedEto` và ca (b) giao lặp (khoá inbox) | **Integration** (ShippingHub) | dòng `Pending`, `Amount = 300k`: (a) ETO khớp `300k` khi vận đơn **chưa** `ConfirmedAtUtc`, rồi `ShipmentDeliveredEto` tới · (b) cùng ETO giao 2 lần · (c) ETO `DeclaredAmountMinorUnits = 290000`; và ca riêng `DeclaredAmountMinorUnits = 300000` nhưng `LedgerAmountMinorUnits = 290000` (`D-564` (7) — so **cả hai** số) · (d) dòng `Cancelled` nhận ETO · (e) như (a) nhưng `ShipmentDeliveredEto` **mất**, job COD chạy 1 nhịp (đồng hồ giả) · (f) sau ETO khớp, đổi COD `300k → 250k` `Confirmed`, rồi vận đơn xác nhận `Delivered` · (g) dòng đã `Collected` nhận ETO của batch `Version + 1` · (h) chưa có dòng `ShpCodRecords` khi ETO tới | (a) sau ETO: vẫn `Pending`, `ReconLineId` = `LineId`, **0** DLQ, **0** `CodCollectedEto`; sau `ShipmentDeliveredEto`: `Collected`, `CollectedAtUtc = ReconMatchedAtUtc`, đúng **1** `CodCollectedEto` · (b) đúng **1** lần ghi, khoá `CodLineRecon:{tenantId}:{lineId}:Matched` · (c)(d) NÉM `0310` (cả ca `Declared` lệch lẫn ca `Ledger` lệch — bỏ so một trong hai số ⇒ **đỏ**), **0** cột đổi, ETO vào DLQ sau hết lượt thử · (e) `Collected` sau ≤ **1** nhịp, đúng **1** `CodCollectedEto` (job đi qua `DanhGiaLaiKhiVanDonXacNhan`, không `UPDATE` hàng loạt); `ShipmentDeliveredEto` tới **muộn** sau đó ⇒ `false`, **0** ETO thêm · (f) `ReconLineId = NULL`, **không** `Collected` · (g) no-op, `ReconLineId` giữ dòng cũ, log `Debug` · (h) tạo `Pending` cùng UoW rồi áp như (a). **Đỏ** nếu `Collected` sớm (a) hoặc ca thứ tự bình thường vào DLQ | **BR-14**, BR-12, BR-13 |
| **TC-64** | **Tầng DB + người nhận của `D-123`** — (a)(b) ở WP-28; (c)(d) 🔶 **WP-29 (`D-620`/`D-627`)** | **Integration** + Unit (quét) | (a) SQL thô: `ShpCodRecords` `Status = 1` với `ReconLineId = NULL` (có `CollectedAtUtc`) · (b) `ReconLineId` có mà `ReconMatchedAtUtc = NULL` · (c) `EventCoverageScanTests` trên assembly có Reconciliation + ShippingHub · (d) quét `modules/ShippingHub/**/*.csproj` | (a)(b) `23514` · (c) `CodLineMatchedEto` có handler ShippingHub (xoá ⇒ **đỏ**); **0** handler ShippingHub cho `CodLineMismatchedEto`/`CodLineResolvedEto` · (d) chỉ tham chiếu `Reconciliation.Application.Contracts`, **0** `Reconciliation.Domain`/`Application` trực tiếp | **BR-14**, BR-13 |
| **TC-65** | 🚨 **`ICodLedgerReader` trả đúng tập `D-125`, trang không lặp/không sót** (§6.1, §5.2) | **Integration** (PostgreSQL thật, `ShippingHub`) | tenant A, hãng `ghn`, kỳ `[01/12 00:00, 16/12 00:00)` giờ VN (`FromUtc = 30/11 17:00Z`, `ToUtc = 15/12 17:00Z`); vận đơn: (1) `Delivered`, xác nhận trong kỳ, `Amount = 300000`, `Pending` · (2) như (1) nhưng `Collected` · (3) như (1), `Amount = 0` · (4) như (1), dòng COD `Cancelled` · (5) `Returned` xác nhận trong kỳ · (6) `Delivered`, `ConfirmedAtUtc = NULL` · (7) `ConfirmedAtUtc = ToUtc` · (8) `ConfirmedAtUtc = FromUtc` · (9) `ConfirmedAtUtc = 15/12 16:59:59.999999Z` · (10) hãng `ghtk` · (11) tenant B, cùng hãng + kỳ · (12)–(14) ba vận đơn như (1), cùng một `ConfirmedAtUtc` trong kỳ; đọc với `PageSize = 2`, giữa trang 1 và 2 chèn thêm (15) như (1) nhưng `ConfirmedAtUtc` **trước** con trỏ | tập trả về = {1, 2, 8, 9, 12, 13, 14}, đúng thứ tự `(ConfirmedAtUtc, ShipmentId)` theo DB; hợp các trang **không** trùng, **không** sót, (15) **không** xuất hiện ở trang sau; trang cuối `HasMore = false`; (1) có `CodAmountMinorUnits = 300000`, `Currency = "VND"`, `Status = Pending`; **0** dòng của tenant B / hãng `ghtk` / (3)(4)(5)(6)(7). **Đỏ** nếu dùng `BETWEEN` (lọt (7)), `Skip/Take` (lặp dòng khi chèn (15)) hoặc tắt data filter tenant | ⭐ **BR-23**, NFR-012, BR-09 |
| **TC-66** | **Hình dạng hợp đồng đọc + đầu vào sai + index** (`D-125`, `D-563`, §6.1, §9) | Unit (reflection + EF model) | (a) quét assembly `eCommerce.ShippingHub.Application.Contracts` + bảng route ABP · (b) **theo kỳ:** gọi với `PageSize = 0` / `1001`, `FromUtc = ToUtc`, `FromUtc` có `Kind = Local`, chỉ có `AfterShipmentId`, `CarrierCode = ""`; **theo mã:** `CarrierCode = ""` / 33 ký tự, `TrackingCodes = null` / rỗng / 1001 mã, một phần tử `null` / `""` / `"   "` / 65 ký tự, hai phần tử `"GHN1"` trùng · (c) đọc model EF của `eCommerceDbContext` · (d) dòng `ShpCodRecords.Amount = 300000.5` trong kỳ | (a) `ICodLedgerReader` có **đúng 2** method (`GetConfirmedDeliveredPageAsync`, `GetByTrackingCodesAsync` — thêm/bớt ⇒ **đỏ**), **không** gán được cho `IApplicationService`, **0** route chứa `codledger`; `CodLedgerEntryDto` có **đúng** 7 thuộc tính của §6.1 (**0** tên/SĐT/địa chỉ người nhận) và `ConfirmedAtUtc` có kiểu `DateTime?` · (b) mỗi ca của cả hai method NÉM `ArgumentException`/`ArgumentOutOfRangeException`, **0** lệnh SQL (đếm lệnh), **không** mã `eCommerce:Shipping:*` · (c) index `IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered` có đúng 4 cột theo thứ tự §5.2 và filter chứa `"Status" = 7`; tên có trong `ShippingHubConsts.IndexNames.Plain` · (d) NÉM `eCommerce:Shipping:0111`, không trả trang | **BR-23**, BR-16, BR-09 |
| **TC-67** | 🚨 **`GetByTrackingCodesAsync` không lọc trạng thái, cách ly tenant/hãng, một SQL** (`D-563`, §6.1, §5.2) | **Integration** (PostgreSQL thật, `ShippingHub`) | tenant A, `CarrierCode = "ghn"`, danh sách mã của: (1) vận đơn `Delivered` đã xác nhận, `Amount = 300000`, `Collected` · (2) đang giao — `OutForDelivery` (`ShipmentEnums.cs:14`; `D-563` gọi "Delivering"), `ConfirmedAtUtc = NULL`, `Pending` · (3) vận đơn `Cancelled` (`:20`), dòng COD `Cancelled` · (4) `Delivered`, `Amount = 0` · (5) mã của hãng `ghtk` · (6) mã của tenant B, cùng hãng · (7) mã không tồn tại; rồi (8) lô **1000** mã hợp lệ, đếm lệnh SQL · (9) một mã có `ShpCodRecords.Amount = 300000.5` | đúng **4** phần tử, là (1)–(4), thứ tự `(ProviderTrackingCode, ShipmentId)` theo DB; (1) có `ConfirmedAtUtc ≠ null`, `CodAmountMinorUnits = 300000`; (2) có `ConfirmedAtUtc = null`; (3) có `Status = Cancelled`; (4) có `CodAmountMinorUnits = 0`; **0** phần tử của (5)(6)(7), **không** ném vì (7) · (8) đúng **1** lệnh SQL · (9) NÉM `eCommerce:Shipping:0111`, không trả danh sách thiếu dòng. **Đỏ** nếu reader lọc `Status`/`ConfirmedAtUtc`/`Amount` (mất (2)(3)(4)), tắt data filter (lọt (6)) hoặc gọi mỗi mã một câu (N+1) | ⭐ **BR-23**, NFR-012, BR-09 |
| **TC-68** | **Ánh xạ host mã `0305` ⇒ HTTP `409`, thiếu quyền ⇒ `403`** (`D-564` (1), §6.2, E6) | **Integration** (HTTP host) | (a) người có `.Approve` gọi `POST …/cod-adjustments/{id}/approve` và `…/reject` trên yêu cầu đang `OtpSent` · (b) người **thiếu** `.Approve` gọi cùng route trên yêu cầu `PendingApproval` | (a) HTTP **`409`**, thân lỗi mang mã `eCommerce:Shipping:0305` (không `403`, không `500`) · (b) HTTP `403` của ABP, **không** mang `0305`; **0** dòng đổi ở cả hai ca. Xoá `options.Map(0305, 409)` ở host ⇒ (a) ra `403` ⇒ **đỏ** | **BR-17**, BR-07, BR-13 |

### 14.2 Fixture skeleton (xUnit)

```csharp
public class CodAdjustmentTests
{
    // TC-18 — guard trạng thái PHẢI NÉM LỖI (BR-13), KHÔNG được no-op im lặng.
    [Fact]
    public void TC18_trang_thai_hap_thu_thi_nem_0302()
    {
        var yc = TaoYeuCauDoiCod(CodAdjustmentStatus.Confirmed);

        var ex = Assert.Throws<BusinessException>(() =>
            yc.MarkOtpSent(ThoiDiem, otpTtlSeconds: 300));

        Assert.Equal("eCommerce:Shipping:0302", ex.Code);
    }

    // TC-07 — ⭐ 200 OK KHÔNG đủ: phải đọc lại mới được kết luận (D4 / BR-10).
    [Fact]
    public void TC07_doc_lai_khong_khop_thi_status_Unknown()
    {
        var yc = TaoYeuCauDoiCod(CodAdjustmentStatus.OtpSent, oldAmount: 250_000m, newAmount: 350_000m);

        // Hãng trả 200 nhưng đọc lại vẫn ra số CŨ:
        yc.ApplyProviderSuccess();
        yc.ApplyReadBack(soTienDocLai: 250_000m, ThoiDiem);

        Assert.Equal(CodAdjustmentStatus.Unknown, yc.Status);
        Assert.Null(yc.ConfirmedAtUtc);
    }

    // TC-06 — tiền so bằng số nguyên đồng (QuyDong), CẤM dùng == trên decimal (BR-09).
    [Fact]
    public void TC06_so_tien_cod_theo_minor_units()
    {
        // Hàm `decimal → long` duy nhất ĐÃ CÓ: `ShippingMoney.ToVndMinorUnits` (`ShippingMoney.cs:15-28`, SHP-001 khai — Q11/D-114).
        // So `long` với `long` (không phải `==` trên tiền `decimal`). Kiểm hàm duy nhất ở TC-40/TC-41; số âm ⇒ 0308 trước hàm này ở TC-62.
        var cuaTa   = Money.Vnd(350000.00m);
        var cuaHang = Money.Vnd(350000m);

        Assert.Equal(ShippingMoney.ToVndMinorUnits(cuaTa.Amount), ShippingMoney.ToVndMinorUnits(cuaHang.Amount));
        Assert.NotEqual(ShippingMoney.ToVndMinorUnits(cuaTa.Amount), ShippingMoney.ToVndMinorUnits(349999m));
    }

    // TC-05 — 🚨 OTP KHÔNG được xuất hiện trong bất kỳ DTO/log nào (BR-04).
    [Fact]
    public void TC05_dto_khong_bao_gio_lo_otp()
    {
        var tenTruong = typeof(CodAdjustmentDto).GetProperties().Select(p => p.Name).ToList();

        Assert.DoesNotContain(tenTruong, n => n.Contains("Otp", StringComparison.OrdinalIgnoreCase)
                                              && !n.Equals("OtpSentAtUtc", StringComparison.Ordinal)
                                              && !n.Equals("OtpExpiresAtUtc", StringComparison.Ordinal)
                                              && !n.Equals("OtpAttemptCount", StringComparison.Ordinal)
                                              && !n.Equals("RequiresOtp", StringComparison.Ordinal));
    }

    // TC-08 — trần COD là CẤU HÌNH của hãng (BR-02), không hard-code.
    [Fact]
    public async Task TC08_vuot_tran_cod_cua_hang_thi_nem_0308()
    {
        var sut = TaoCodAdjuster(maxCodAmount: 5_000_000m);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            sut.RequestAsync(new RequestCodAdjustmentDto
            {
                ShipmentId = Guid.NewGuid(),
                RequestKey = Guid.NewGuid().ToString("N"), // bắt buộc (D-120); thiếu ⇒ 0315 ném TRƯỚC 0308
                NewCodAmount = 5_000_001m,
                Currency = "VND",
                Reason = "Khách đổi số lượng sản phẩm trong đơn"
            }));

        Assert.Equal("eCommerce:Shipping:0308", ex.Code);
    }
}
```

> ⚠️ **Giới hạn môi trường (kế thừa `XC-006` §14.5 / `SHP-002` §14.2):** máy dev **không có PostgreSQL/Docker**
> ⇒ các test đánh dấu **Integration** (TC-04, TC-17, TC-20, TC-21, TC-23, TC-24, TC-29, TC-32, TC-37, TC-49, TC-50, TC-60, TC-61…)
> **chưa chạy được** ở môi trường hiện tại. **Phải** chạy trên Testcontainers PostgreSQL trước khi `SHP-003`
> được coi là xong. ⚠️ **chưa kiểm chứng**: trong lần viết tài liệu này **không** chạy `dotnet test`.

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] 68 test case (`TC-01`…`TC-68`) pass **trong WP-28 trừ các ca nhãn WP-29**: `TC-63` (đường ETO `CodLineMatchedEto`, ca (b)), `TC-64` (c)(d), `TC-21` (c)(d) — chuyển WP-29 vì `REC-003` chưa ký và WP-29 sang chuỗi sau theo quyết định **của người** (`D-620`/`D-621`), hệ quả ghi ở `D-627`; dải ID giữ nguyên, các ca này chặn release cùng WP-29. Phủ **hết 23 BR** và **13 NFR** (cột "Phủ" §14.1: NFR-001/002 ⇒ `TC-51`, NFR-003 ⇒ `TC-05`, NFR-004 ⇒ `TC-04`, NFR-005 ⇒ `TC-30`, NFR-006 ⇒ `TC-31`, NFR-007 ⇒ `TC-52`, NFR-008 ⇒ `TC-53`, NFR-009 ⇒ `TC-54`, NFR-010 ⇒ `TC-55`, NFR-011 ⇒ `TC-32`, NFR-012 ⇒ `TC-24`, NFR-013 ⇒ `TC-56`)
- [ ] ⭐ **TC-05 + TC-29 pass**: chứng minh **OTP không rò rỉ** và **CHECK constraint chặn ở tầng DB**
      (trả lời *"bỏ tầng ứng dụng đi, DB có chặn không?"* — `XC-003` D2)
- [ ] ⭐ **TC-07 pass**: chứng minh **`200 OK` không đủ** — có bước **đọc lại** (D4/BR-10)
- [ ] **TC-02 + TC-27 pass**: chứng minh **không hard-code** "GHN cần OTP" (D2/BR-02)
- [ ] **TC-04 pass**: **100** lần gửi cùng yêu cầu ⇒ **1** lời gọi hãng có hiệu lực
- [ ] ⭐ **Gọi thử trên Staging của GHN** để trả lời **Q2** (endpoint nào **thật sự** bắt OTP) — **chặn**, xem §15.1
- [ ] **6 metric mới** thêm vào `eCommerceMetricNames` (+ `All`) + `eCommerceMetrics`; **`XC-005` §5.1 đã cập nhật**;
      `MetricsTests` xanh (không còn hằng số đếm cứng — [`MetricsTests.cs:64-74`](../../../test/eCommerce.Tests/Observability/MetricsTests.cs))
- [ ] **Mã lỗi `0301`–`0315`** (dải `03xx` của `SHP-003`, `D-114` R0 `SHP-001`-Q7) đã khai trong `ShippingHubErrorCodes` **và** map HTTP ở host; `0101`/`0111` (`SHP-001`) dùng lại, không khai bản thứ hai (§6.2, `TC-33`)
- [ ] **Tên khoá lock** khớp quy ước (không tiền tố, §8.2; `D-82`, `TC-42` xanh) — Q5 đã chốt
- [ ] ⭐ **Chặn release:** tenant go-live đã **đặt** Setting `Cod.*` theo giá trị người chốt (`D-597`/`D-600`…`D-603`, §6.3) và kế toán **duyệt lô** M4 `D-562`…`D-590` (`D-114` P1/M4); `TC-43` xanh — gồm ca (d) `300.000 → 0` dưới ngưỡng ⇒ `PendingApproval` (`D-599`) và ca (e) về `0` khi đã đủ trần ⇒ `0304`, 0 dòng (`D-624`); `TC-62` (b)–(e) xanh — số không đổi ⇒ `0308` (`D-625`); đủ trần + không đổi ⇒ `0304` (`D-625` (3))
- [ ] **`D-117`:** `TC-35`…`TC-39` xanh; `SAL-003` đã nhận đặc tả hàm `Order` + mã lỗi (§15.2 F8) trước WP code đầu tiên của `SHP-003`
- [x] `SHP-001` đã có code (`ProviderTrackingCode`, `ShipmentCreatedEto`); `SHP-002` có `ShpDiscrepancies` (`ShipmentEventEnums.cs:36-55`); outbox đã bật (`eCommerceDbContext.cs:453-454`) và
      `IIdempotencyGuard` đã có (`IdempotencyGuard.cs:27`) — cả bốn điều kiện **đã thoả** (kiểm lại 18/12/2026, §5.1)
- [x] **Văn bản xác nhận của kế toán (= chủ dự án)**: (a) `CodCollected` **không** là căn cứ ghi doanh thu/tiền đã về — `D-608`;
      (b) ngưỡng duyệt `2.000.000` đ — `D-597`; (c) xử lý tay `Unknown`/`PendingApproval` ≤ 1 ngày làm việc — `D-606` (§15.2 F9).
      Nguồn: biên bản `gd3-3` 22/12/2026 (K2, K11, K13)
- [ ] **Ca QA WP-28 theo `D-608` ⑥** (chưa có TC riêng — giao `qa`): vận đơn sang `CodCollected` ⇒ **0** fact doanh thu, **0** dòng
      tiền về ở module khác (tiền về chỉ khi `Reconciled` qua `REC-003`); ghi kết quả vào testplan WP-28
- [ ] Tài liệu này cập nhật khớp code (nếu code lệch ⇒ **sửa tài liệu trước** — `docs/design-doc-guidelines.md`)

### 14.4 Definition of Ready

- [x] ✅ Đã kiểm hiện trạng (lại 18/12/2026, đồ thị code + grep): module `ShippingHub` **có** (code `SHP-001`/`SHP-002` — `eCommerce.slnx:104-109`, `eCommerceHttpApiHostModule.cs:88-89`, `eCommerceDbContext.cs:532`); **chưa** có entity/bảng/interface COD của `SHP-003` (grep `CodRecord|ShpCod|IShipmentCod|CodAdjust` ⇒ 0) — §5.1, §15.2 **F1**
- [x] 🔶 Đã đọc **tài liệu chính thức của GHN**: đổi `cod_amount` qua `update` **bắt buộc `otp`** (§7.3) — theo tài liệu GHN, **chưa đo sandbox** (Q2, R3-2)
- [x] ✅ Đã xác định **điều kiện tiên quyết**: `SHP-001` (có `ProviderTrackingCode`) + `SHP-002` (bảng `Discrepancies`)
      (✅ đã có code) + outbox đã bật ✅ + `IIdempotencyGuard` (`XC-002`) đã có ✅
- [ ] 🔴 **Q2** (R3-2) — gọi thử **Staging** GHN: endpoint `updateCOD` có bắt `otp` không? (**chặn** code `ICodProviderClient` của GHN; trong lúc chờ: GHN luôn 2 bước OTP, endpoint là option không mặc định)
- [ ] 🔴 **Q1** (R3-1) — tài liệu **GHTK**: có đổi COD được qua API không? có OTP không? (**chặn `SHP-004`**; trong lúc chờ: GHTK fail-closed)
- [x] ✅ **Q5** — quy ước tiền tố khoá lock: đã chốt (`D-82`, `coding-conventions.md:79,83-84`)
- [x] ✅ **Q10** — đã chốt `D-117`; **Q11** — đã chốt `D-114` (`SHP-001`-Q17); **Q6/Q7/Q8** — đã chốt `D-114` (P1+M4 / P4 / P5)
- [ ] 🟠 **Q3** (R3-2) — `Cod.OtpTtlSeconds`/`Cod.OtpMaxAttempts` thật của hãng (Setting tenant, mặc định code **trống** ⇒ fail-closed; go-live `300 s`/`5` đã chốt `D-602`/`D-603`, **chưa xác minh với hãng**)
- [x] ✅ **Q6 (phần số)** — người đã trả lời §15.1a K1–K13 (biên bản `gd3-3` 22/12/2026, `D-596`…`D-608`); còn chặn release: kế toán duyệt lô M4 `D-562`…`D-590`
- [x] ✅ Xác nhận `CodCollected` **không** phải căn cứ ghi doanh thu/tiền đã về — `D-608` (người ký, biên bản `gd3-3` K13)

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng |
|---|---|---|---|---|
| **Q1** | **GHTK**: có API đổi tiền thu hộ không? Có yêu cầu OTP/xác minh gì không? Trần COD là bao nhiêu? | **Người đã liên hệ NCC** + Dev (**R3-1**, `docs/agents/uy-quyen-chu-du-an.md`:78) | 🔴 **`Open`** (`needs: NCC`). **Trong lúc chờ:** GHTK **fail-closed** — `RequiresOtpToChangeCod = null`, `CodChangeApiPath = null` ⇒ đổi COD NÉM `0101` (`TC-46`) | 🔴 **CHẶN `SHP-004` + chặn cấu hình `ghtk.Cod.*`.** Không có ⇒ `RequiresOtpToChangeCod = null` ⇒ **fail-closed** ⇒ **không đổi được COD cho đơn GHTK** |
| **Q2** | 🚨 **MÂU THUẪN TÀI LIỆU GHN**: `POST /v2/shipping-order/update` **bắt buộc** `otp` khi đổi `cod_amount`, nhưng `POST /v2/shipping-order/updateCOD` **không** được mô tả có `otp`. **Endpoint nào thật sự bắt OTP?** | **Dev (gọi thử Staging)** + NCC (**R3-2** — sandbox GHN + SĐT nhận OTP, `uy-quyen-chu-du-an.md`:79) | 🔴 **`Open`** (`needs: NCC`). **Trong lúc chờ:** GHN **luôn** luồng 2 bước OTP (`RequiresOtpToChangeCod = true`); endpoint là option **không có mặc định** (`CodChangeApiPath = null` ⇒ NÉM `0101`, `TC-45`) | 🔴 **CHẶN code `ICodProviderClient`.** Nếu chọn `updateCOD` để "né OTP" mà thực tế vẫn bắt ⇒ lỗi runtime; ngược lại nếu **không** bắt ⇒ ta đang **bắt khách chờ OTP vô ích**. ⚠️ **Cấm** kết luận khi chưa gọi thử |
| **Q3** | **OTP có TTL bao lâu?** Cho phép thử **mấy lần**? OTP gửi tới **số điện thoại nào** (chủ tài khoản hay nhân viên)? | NCC + Vận hành (**R3-2**) | 🟠 **`Open`** (`needs: NCC`). **Trong lúc chờ:** go-live `300 s` / `5` lần do người chốt (`D-602`/`D-603`) nhưng **chưa xác minh với hãng**; hết hạn ⇒ `OtpExpired`, **không** tự thử lại (`TC-10`) | Ảnh hưởng `OtpTtlSeconds`/`OtpMaxAttempts` (go-live 300 s / 5 lần — `D-602`/`D-603`, **chưa xác minh với hãng**; hãng trả lời khác ⇒ đổi Setting, 0 deploy). Sai ⇒ **khoá OTP sớm** (CSKH không kịp nhập) hoặc **mở quá lâu** (rủi ro dò) |
| **Q4** | Hãng có **giới hạn số lần đổi COD** cho một vận đơn không? Có **quota API** không? Bao nhiêu? | NCC | 🟠 **`Open`** (`needs: NCC`) — **đề nghị thêm Q4 vào R3-1/R3-2** của hồ sơ uỷ quyền (hiện chưa có trong bảng ánh xạ R3). **Trong lúc chờ:** hãng báo quota ⇒ NÉM `0311`, đúng 1 lời gọi, không retry mù (`TC-47`); trần `3` lần/ngày (`D-600`) và nhịp job đối soát 900 s (`D-605`) là giá trị người chốt, **chưa** đối chiếu quota thật của hãng | Quyết định `MaxAdjustmentsPerShipmentPerDay` + nhịp job đối soát. Vượt quota ⇒ **mất khả năng đối soát** ⇒ mất hàng rào thật |
| **Q5** | **Quy ước tiền tố khoá lock (F3)**: tên khoá do module sinh **không** chứa `ecommerce:` (`KeyPrefix` lo) — **code hiện đã thống nhất theo hướng này** (§8.2; `D-82` chỉ chốt cho khoá của `Address`). Chốt thành quy ước toàn hệ thống? | **Kiến trúc trưởng** (DEC) | ✅ **`Closed (D-82)`** — chốt không tiền tố theo `D-82` + `docs/coding-conventions.md:79,83-84` (khuyến nghị cũ: chốt "không tiền tố") | Đã áp: tên khoá không tiền tố khớp code, `TC-42` quét 0 literal `ecommerce:`. (Nếu quyết định ngược ⇒ khoá thật thành `ecommerce:ecommerce:…` hoặc thiếu tiền tố ⇒ khoá không bảo vệ gì — `XC-003` F1/F5.) Ảnh hưởng `SHP-003`, `ChannelHub`, `Tax`, `Inventory`, `Address` |
| **Q6** | **Ngưỡng duyệt** (`ApprovalThresholdAmount`) và **trần số lần đổi/ngày** là bao nhiêu? Ai được duyệt? | **Kế toán trưởng** | ✅ **`Closed (D-114/P1+M4)`** — `Cod.ApprovalThresholdAmount` và `Cod.MaxAdjustmentsPerShipmentPerDay` là Setting theo tenant, mặc định **TRỐNG**; trống ⇒ mọi lần đổi vào `PendingApproval`; `.Approve` mặc định admin tenant; "người duyệt ≠ người yêu cầu" là Setting mặc định code **tắt**; luôn audit. **Phần số — đã trả lời (người, 22/12/2026):** `2.000.000` đ (`D-597`), `3` lần/ngày (`D-600`), Setting người duyệt khác theo số người giữ quyền (`D-601`), về `0` luôn chờ duyệt (`D-599`) — §15.1a; chặn release còn lại: lô M4 (§6.3, §14.3) | Đã áp ở D5, BR-007, §3.2 #1-#2, §6.3, §9, `TC-13`, `TC-43` |
| **Q7** | Trạng thái nào của hãng được coi là **"đã thu tiền COD"** để chuyển `ShpCodRecords → Collected`? | **Kế toán trưởng** + NCC | ✅ **`Closed (D-114/P4)`** — `ShpCodRecords → Collected` **chỉ khi** dòng đối soát `REC-003` khớp; trạng thái do hãng báo chỉ tham khảo | Đã áp §3.3, §5.2, §7.2, §8.1 #7, `TC-21`. Kế thừa `SHP-002` **Q6**; ảnh hưởng `ACC-001`/`REC-003` |
| **Q8** | `SHP-003` có cần **API tra cứu COD** (`ReadCodAsync`) cho **từng hãng** không, hay dùng chung webhook? | NCC + Dev | ✅ **`Closed (D-114/P5)`** — adapter **khai báo** khả năng đọc lại COD (`SupportsReadBackCod`), mặc định `null` = không có ⇒ NÉM `0101`, **không** `Confirmed` chỉ vì `200 OK`; GHN chỉ bật sau sandbox (Q2) | Đã áp D4, BR-010, §6.1, §6.3, `TC-44`, `TC-45`. **D4 (đọc lại)** vẫn bắt buộc; hãng không có API đọc ⇒ không có đường `Confirmed` ⇒ phải đi `Collected` bằng bảng kê `REC-003` (Q7) — kế thừa `SHP-002` §15.3 giả định 5 |
| **Q9** | GHN có trả tiền COD về theo **phiên/lô** để đối soát tự động không, hay **chỉ có file Excel tải thủ công**? | NCC + Kế toán (**R3-4** — file bảng kê COD thật + hỏi GHN có API đối soát, `uy-quyen-chu-du-an.md`:81) | 🟠 **`Open`** (`needs: NCC`). **Trong lúc chờ:** mặc định **nhập file tay** (bán tự động) cho `REC-003` | `docs/implementation-plan.md` ghi *"COD không có API — bảng kê là file Excel tải thủ công theo phiên"* ⇒ nếu đúng thì đối soát COD **bán tự động**; ảnh hưởng `REC-003` và NFR-010 |
| **Q10** | Khi một lần đổi COD sang `Confirmed`, **`Order.CodAmount`** (Sales sở hữu — `Order.cs:121`) có được cập nhật theo không? (a) **Có**, Sales tiêu thụ `CodAdjustmentConfirmedEto` và ghi qua **một** hàm của `Order` · (b) **Không**: `Order.CodAmount` giữ COD **đã chốt ban đầu**, COD hiện hành chỉ ở `ShpShipments.CodAmount` | Kiến trúc trưởng + BA `SAL-003` (DEC) | ✅ **`Closed (D-117)`** — chọn (a): handler Sales + hàm so-và-đặt trên `Order` (`OldCodAmount` phải khớp, lệch/âm/khác tiền tệ ⇒ NÉM); **không** ghi `OrderStatusHistory`, **không** đổi trạng thái đơn, Sales **không** phát lại ETO COD | Đã áp §5.1, §7.1, §11 mục 8, BR-021, `TC-35`…`TC-39`; nợ nhận chủ ở §15.2 F8 |
| **Q11** | `Money` **không** có `ToMinorUnits()` (`Money.cs:36-39`); cách quy `Money` → số nguyên đồng để so với hãng (GHN `cod_amount` là `Int`, §7.3)? (a) COD có phần lẻ ⇒ **NÉM** (fail-closed) · (b) làm tròn theo `IRoundingPolicy` — cùng câu `SHP-001` **Q17** | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-114)`** — chọn (a) theo `SHP-001`-Q17: COD lẻ ⇒ NÉM `eCommerce:Shipping:0111`; **đúng MỘT** hàm `decimal → long` ở `ShippingHub.Domain` do `SHP-001` khai — **đã có**: `ShippingMoney.ToVndMinorUnits` (`ShippingMoney.cs:15-28`; số âm ném `ArgumentOutOfRangeException` ⇒ SHP-003 chặn `0308` trước); **không** `IRoundingPolicy`, **không** `ToMinorUnits` ở Kernel | Đã áp BR-009, §1 bước 2, §3.2 #6, §5.2, §12, §13, E1/E13, `TC-06`, `TC-40`, `TC-41`, `TC-62` |
| **Q12** | **Nguồn của khoá chống gửi trùng yêu cầu đổi COD (D6)**: (a) client gửi `RequestKey` ở header `Idempotency-Key`, sinh một lần khi mở form (`AttemptNo` do server cấp chỉ để audit) · (b) khoá theo nội dung `(shipmentId, NewCodAmount, RequestedBy)` cho yêu cầu chưa hấp thụ · (c) server tự `AttemptNo++` mỗi POST | Kiến trúc trưởng (DEC) | ✅ **`Closed (D-120)`** — chọn (a), nguồn = trường bắt buộc `RequestKey` (1–64 ký tự) trong body; header `Idempotency-Key` tuỳ chọn là bản sao; thiếu hoặc header ≠ body ⇒ `0315` ở app service trước mọi ghi/gọi hãng; server không sinh khoá; giữ 3 unique index §5.2 | Đã áp D6, §1 bước 2 + E15, §5.2, §6.1–§6.2, §7.3, §10, §12, `TC-04`, `TC-57` |
| **Q13** | Yêu cầu `PendingApproval` **không tự hết hạn** và (cùng yêu cầu `Unknown`) chiếm chỗ **một** yêu cầu chưa hấp thụ của vận đơn (BR-022): (a) giữ vậy — chỉ duyệt/từ chối mới giải phóng · (b) thêm Setting `Cod.PendingApprovalTtlHours`, quá hạn ⇒ `Rejected` tự động (người dùng `system`) | Kiến trúc trưởng + Kế toán (DEC) | ✅ **`Closed (D-120)`** — chọn (a): `PendingApproval` chỉ qua duyệt/từ chối (`.Approve`), `Unknown` chỉ qua đối soát/kế toán; **không** TTL, job nhặt treo không đụng `PendingApproval`. CSKH tự huỷ: **không** thêm lúc này, ghi nợ §15.2 F9 | Đã áp A3, §3.2, BR-007/BR-022, §12; hệ quả: vận đơn có yêu cầu bị bỏ quên không đổi COD được tới khi có người duyệt/từ chối |
| **Q14** | Mã "không tìm thấy vận đơn": giữ `0301` (SHP-003, `400`) riêng hay gộp vào `0204` của `SHP-002` (webhook trả `200` — D4 `SHP-002`)? | Chủ `SHP-002` + Kiến trúc trưởng (DEC) | ✅ **`Closed (D-120)`** — giữ `0301` (`400`) riêng, **không** gộp `0204`; `shp-002` không phải sửa | Đã áp §6.2, §1 Pre-Condition, TC-33 |
| **Q15** | **Lối ra của yêu cầu `Unknown` khi job không tự kết luận được** (§3.2 #17 → #18, DOCREV vòng 2 P2 #2): (a) method `SHP-003` `CloseUnknownAdjustmentAsync`, quyền **có sẵn** `eCommerce.Shipping.Discrepancies.Resolve` (kế toán), đích `Failed`, không sửa `CodAmount`, `Discrepancy` giữ mở · (b) như (a) nhưng quyền `eCommerce.Shipping.Cod.Approve` · (c) `ResolveDiscrepancyAsync` của `SHP-002` tự chuyển yêu cầu liên quan (sửa hợp đồng + code `SHP-002` đã có — `ShipmentAppService.cs:538-540`) | Kiến trúc trưởng + Kế toán (DEC) | ✅ **Đã chốt — `D-562` (TẠM CHỐT)**: giữ hành vi (a) nhưng quyền là permission **riêng mới** `eCommerce.Shipping.Cod.CloseUnknown` (vai mặc định kế toán · admin tenant); **không** dùng lại `.Discrepancies.Resolve` (giữ nghĩa `SHP-002`), **không** `Cod.Approve`, **không** sửa `SHP-002`. Xem lại trước release | Đã áp A7, §3.2 #18, §6.1, §6.2, §9, §10, §11 mục 5, `TC-59` (d) |
| **Q16** | **Snapshot (i) của `REC-003`** (`rec-003` §1 bước 8 (i), F13 (b)) cần tra sổ COD **theo danh sách mã vận đơn**, bất kể đã xác nhận hay chưa (`D-123` (3)) — `ICodLedgerReader` v0.10 chỉ có method theo kỳ: (a) thêm method thứ hai theo hãng + mã ngay ở `SHP-003` · (b) hoãn cho WP code `REC-003`/ARCH · (c) thêm tham số `TrackingCodes` tuỳ chọn vào method theo kỳ · (d) DTO riêng cho method theo mã | Kiến trúc trưởng (DEC) | ✅ **Đã chốt — `D-563` (TẠM CHỐT)**: chọn (a) — `GetByTrackingCodesAsync(GetCodLedgerByTrackingCodesInput{CarrierCode, TrackingCodes 1..1000})` ⇒ `IReadOnlyList<CodLedgerEntryDto>`; lọc tenant + hãng + mã khớp chính xác + có dòng `ShpCodRecords`, **không** lọc trạng thái/xác nhận/số tiền; 0 index mới, 0 migration; một SQL/lần gọi; `ConfirmedAtUtc` thành `DateTime?`; tiền lẻ ⇒ `0111`; đầu vào sai ⇒ `ArgumentException` trước truy vấn; không `IApplicationService`/route/permission. Xem lại trước release | Đã áp §0, §5.2, §6.1, BR-023, `TC-66`/`TC-67`. Nợ `rec-003` (bước 8 (i) + F13 (b) trỏ tên method, phân loại dòng `Cancelled`/COD 0) thuộc BA `REC-003` theo `D-563`, **không** chặn `SHP-003` |
| **Q17** | Yêu cầu `NewCodAmount = 0` (`D-599`) khi vận đơn **đã đủ** trần `Cod.MaxAdjustmentsPerShipmentPerDay` trong ngày: (a) vẫn NÉM `0304` ở §1 bước 3 (b) (nhánh về `0` chỉ bỏ qua giá trị ngưỡng) · (b) bỏ qua trần, ghi `PendingApproval` | DEC | ✅ **`Closed — D-624`** (TẠM CHỐT): chọn (a) — trần kiểm trước ngưỡng; về `0` mà đủ trần ⇒ `0304`, **0** dòng, **0** lời gọi hãng; trần **trống** vẫn ⇒ `PendingApproval`; yêu cầu về `0` qua trần được đếm vào trần (`D-600`). Xem lại trước release | Đã áp §1 bước 3 (b) (trong `xuLy`, sau tra phát lại, trước (c) `0308` và (d) duyệt — DOCREV #21/#29), E4, §3.2 #1, `TC-43` (e) |

### 15.1a Bảng câu hỏi kế toán — trả lời **một lần** ở hàng `T-n` (`D-561`; kế toán = chủ dự án, `D-114` M4/R3-3)

> ✅ **Đã trả lời (người, 22/12/2026)** — chủ dự án kiêm kế toán ký [biên bản `gd3-3`](../../bien-ban-duyet-gd3-3-2026-12-22.md) (bảng "Câu trả lời", K1–K13); `decider` ghi thành `D-596`…`D-608` (ĐÃ CHỐT). Cả 13 câu chọn đúng giá trị đề xuất; thân tài liệu đã áp ở v0.12 (K4 ⇒ §3.2 #1, BR-007, `TC-43` (d); K11 ⇒ §15.2 F9). Mặc định **code** giữ như §6.3 (trống/tắt — `D-114`/P1+P12, fail-closed); số dưới đây là giá trị đặt cho tenant lúc go-live. Nhãn "chưa xác minh với hãng" vẫn giữ cho K1 (Q2), K5/K10 (Q4), K7/K8 (Q3). Hành vi Nhanh.vn cho các tham số này: **chưa xác minh**.

| # | Câu hỏi (chọn một) | Giá trị đề xuất | Lý do | Hệ quả nếu chọn khác | Chi phí lùi | Mục bị ảnh hưởng | Trả lời — trạng thái |
|---|---|---|---|---|---|---|---|
| **K1** | **Trần COD mỗi vận đơn:** (a) chỉ dùng trần của hãng (`Cod.MaxCodAmount`) · (b) thêm trần nội bộ theo tenant, thấp hơn trần hãng | (a) — GHN `5.000.000` đ (🔶 theo tài liệu GHN, chưa đo sandbox — Q2) | D2: trần là cấu hình hãng; hãng từ chối số vượt trần; thay đổi lớn đã bị chặn bởi ngưỡng duyệt (K2) | (b): thêm 1 Setting tenant, E2 so với số nhỏ hơn của hai trần, thêm ca `TC-08` | Thấp — additive (1 Setting, 0 migration) | §1 E2, §6.3 JSON `MaxCodAmount`, `TC-08` | (a) — `D-596`; trần GHN chưa đo sandbox (Q2) · **Đã trả lời (người, 22/12/2026)** |
| **K2** | **Ngưỡng buộc duyệt** `Cod.ApprovalThresholdAmount` (so \|mới − cũ\|): (a) điền số · (b) để trống (mọi lần đổi chờ duyệt) | (a) `2.000.000` đ | Số ví dụ từ v0.1, `D-114`/P1 gắn nhãn "chưa duyệt"; bằng 40 % trần GHN; thấp hơn ⇒ hầu hết yêu cầu chờ duyệt | Cao hơn ⇒ ít kiểm soát lần đổi lớn; (b) an toàn nhưng CSKH chờ người duyệt mọi lần (đúng mặc định `D-114`/P1) | 0 — đổi Setting lúc chạy, không deploy | D5, BR-007, §3.2 #1, §6.3, `TC-12`, `TC-43` | (a) `2.000.000` đ — `D-597` · **Đã trả lời (người, 22/12/2026)** |
| **K3** | **Tăng và giảm COD dùng chung một ngưỡng?** (a) chung (\|mới − cũ\|) · (b) ngưỡng riêng, thấp hơn, cho giảm COD | (a) | D5 hiện tại; một Setting dễ vận hành; giảm COD rủi ro mất tiền, tăng COD rủi ro khách từ chối nhận ⇒ hoàn hàng | (b): +1 Setting tenant, sửa guard §3.2 #1 + `TC-43` | Thấp — additive | D5, §3.2 #1, §6.3, `TC-43` | (a) — `D-598` · **Đã trả lời (người, 22/12/2026)** |
| **K4** | **Đổi COD về `0`** (GHN cho `cod_amount = 0` — §7.3; thường vì khách đã chuyển khoản): (a) theo ngưỡng như mọi lần đổi · (b) **luôn** chờ duyệt, bất kể ngưỡng | (b) — đề xuất khác thân v0.11 (thân khi đó theo (a)); **v0.12 đã sửa** guard §3.2 #1 (thêm `NewCodAmount = 0` ⇒ `PendingApproval`), BR-007, ca `TC-43` (d) | Về `0` nghĩa là shipper không thu gì; kế toán cần đối chiếu tiền chuyển khoản trước khi bỏ thu hộ | (a): đổi `300k → 0` đi thẳng không duyệt khi ngưỡng `2.000.000` | Thấp — 1 điều kiện ở guard §3.2 #1 + 1 ca `TC-43` | §3.2 #1, BR-007, `TC-43` | (b) — `D-599`; đã áp v0.12 · **Đã trả lời (người, 22/12/2026)** |
| **K5** | **Trần số lần đổi/vận đơn/ngày** `Cod.MaxAdjustmentsPerShipmentPerDay`; "ngày" = ngày lịch giờ Việt Nam (UTC+7); đếm mọi yêu cầu đã ghi dòng (kể cả `Rejected`/`OtpExpired`/`Failed`) | `3` | D6 (mở form mới tính vào trần); số ví dụ v0.1; quota thật của hãng chưa biết (Q4) | Thấp hơn ⇒ CSKH gặp `0304` khi khách đổi ý nhiều lần; cao hơn ⇒ dễ lạm dụng; để trống ⇒ mọi lần đổi chờ duyệt | 0 — Setting | E4, §3.2 #1, §6.3, `TC-15`, `TC-43` | `3` — `D-600`; quota hãng chưa xác minh (Q4) · **Đã trả lời (người, 22/12/2026)** |
| **K6** | **Người duyệt ≠ người yêu cầu** `Cod.RequireDistinctApprover`: (a) tắt — tự duyệt được, luôn audit · (b) bật bắt buộc · (c) bật khi tenant có ≥ 2 người giữ `.Approve`, tắt khi chỉ có 1. **Ai duyệt thay khi chỉ có 1 người?** | (c); người duyệt thay = **admin tenant** (mặc định giữ `.Approve` — `D-114`/P12); tenant gán thêm kế toán trưởng/quản lý CSKH (§9) | Hộ kinh doanh nhỏ thường chỉ chủ shop có quyền; (b) với một người ⇒ yêu cầu do chính người đó tạo kẹt `PendingApproval` (không TTL — `D-120`/Q13) ⇒ vận đơn bị `0313` | (a) cho cả tenant đông người ⇒ mất kiểm soát hai người; (b) ⇒ kẹt như cột lý do | 0 — Setting | D5, BR-007, §3.2 #2, §6.3, §9, `TC-13` | (c) — `D-601`; Setting đặt tay theo số người giữ quyền, code không tự đếm · **Đã trả lời (người, 22/12/2026)** |
| **K7** | **Hạn OTP** `Cod.OtpTtlSeconds` | `300` giây | Hạn thật do hãng quyết (Q3, R3-2 — **cần NCC** xác nhận); đặt dài hơn hãng ⇒ CSKH nhập OTP đã chết ở hãng ⇒ tốn lượt thử (K8) | Ngắn hơn ⇒ CSKH không kịp nhập, phải mở form mới (tính vào trần K5) | 0 — Setting | §1 bước 6, A2, BR-005, §6.3, `TC-10`, `TC-16` | `300` — `D-602`; **chưa xác minh với hãng** (Q3) · **Đã trả lời (người, 22/12/2026)** |
| **K8** | **Số lần thử OTP** `Cod.OtpMaxAttempts` (lần sai thứ N ⇒ `OtpExpired` + `0306`) | `5` | Thông lệ phổ biến của OTP là 3–5 lần (chưa trích nguồn); không được vượt giới hạn riêng của hãng (Q3, chưa xác minh) | Lớn hơn ⇒ tăng rủi ro dò OTP; nhỏ hơn ⇒ gõ nhầm là phải mở form mới | 0 — Setting | E7, BR-006, §3.2 #7–#9, §6.3, `TC-11` | `5` — `D-603`; giới hạn hãng chưa xác minh (Q3) · **Đã trả lời (người, 22/12/2026)** |
| **K9** | **Yêu cầu `Requested` treo** `ShippingHub.Cod.StaleRequestMinutes` (Setting vận hành `ShippingHub.*`, **không** thuộc cấu hình hãng) | `15` phút | Bằng nhịp job đối soát (`SHP-002` NFR-005); quá hạn ⇒ `Unknown` + `Discrepancy` sau ≤ 2 nhịp (NFR-011) | Ngắn ⇒ `Unknown` giả khi hãng chậm; dài ⇒ vận đơn bị giữ chỗ (BR-022) lâu | 0 — Setting lúc chạy | §6.3 bảng Setting, §3.2 #10, NFR-011, `TC-32` | `15` — `D-604` · **Đã trả lời (người, 22/12/2026)** |
| **K10** | **Nhịp job đối soát COD** `ShippingHub.Cod.ReconcilePeriodSeconds` (Setting **riêng** của job COD — D11; **không** đổi `ShippingHub.ReconcilePeriodSeconds` của job trạng thái `SHP-002`) | `900` giây (15 phút) | Bằng `SHP-002` NFR-005; quota hãng chưa biết (Q4) | Dày hơn ⇒ đụng quota; thưa hơn ⇒ phát hiện lệch chậm (NFR-010) | 0 — Setting lúc chạy | §6.3 bảng Setting, D11, NFR-010, `TC-55` | `900` — `D-605`; quota hãng chưa xác minh (Q4) · **Đã trả lời (người, 22/12/2026)** |
| **K11** | **Thời hạn xử lý `Unknown`/`PendingApproval`** — `D-120`/Q13 đã chốt **không** TTL (máy không tự đóng). Chỉ hỏi **SLA xử lý tay**: (a) không đặt · (b) đặt N ngày làm việc | (b) ≤ **1** ngày làm việc, theo dõi bằng danh sách lọc chỉ đọc (`D-120` ① P11) — quy trình vận hành, **v0.12 đã ghi** vào §15.2 F9, **0** sửa code/BR/TC | Yêu cầu treo giữ chỗ BR-022 ⇒ vận đơn không đổi COD được; shipper có thể thu sai số trong lúc chờ | Muốn cảnh báo tự động ⇒ thêm thông báo (`NOT-*`), additive; muốn tự đóng ⇒ cần `D-xx` thay `D-120` | 0 — quy trình | A3, A7, §3.2 #17/#18, §15.2 F9, NFR-011 | (b) — `D-606`; kiểm ở UAT (chưa có cổng máy) · **Đã trả lời (người, 22/12/2026)** |
| **K12** | **Độ dài tối thiểu `Reason`** (yêu cầu, từ chối, đóng thủ công) | `10` ký tự | Chặn lý do vô nghĩa (`"abc"`); BR-008 | Dài hơn ⇒ CSKH ghi lan man, mã `0312` giữ nguyên | Thấp — hằng + CHECK `length(btrim(Reason)) >= 10` (đổi = migration sửa CHECK) | BR-008, E5, §5.2 CHECK, `TC-14` | `10` ký tự — `D-607` · **Đã trả lời (người, 22/12/2026)** |
| **K13** | **`CodCollected` có được dùng làm căn cứ ghi doanh thu/tiền đã về?** (a) không · (b) có | (a) — tiền về chỉ khi `Reconciled` (đối soát `REC-003`) | Hãng thu rồi nhưng **chưa** chuyển tiền (§15.3 giả định 6); `D-114`/P4 | (b) ⇒ sai sổ khi hãng chậm chuyển/thu sai | Cao nếu đã ghi sổ — phải điều chỉnh bút toán `ACC-001` | §3.3, §10, §14.3 (văn bản kế toán ký), §15.3 #6 | (a) — `D-608`; ca QA WP-28 ở §14.3 · **Đã trả lời (người, 22/12/2026)** |

### 15.2 🚨 Phát hiện khi viết tài liệu này

| # | Vấn đề | Bằng chứng (đã kiểm bằng `read`/`grep`) | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** | ~~Module `ShippingHub` chưa tồn tại~~ (đúng ở 19/11/2026) — **nay ĐÃ CÓ** (code `SHP-001`/`SHP-002`): 5 project, `[DependsOn]` host, `ConfigureShippingHub()`, `ShpShipments`/`ShpDiscrepancies`, nhóm permission `Shipping`. Phần COD của `SHP-003` **chưa có** (grep `CodRecord\|ShpCod\|IShipmentCod\|CodAdjust` trên `*.cs` ⇒ 0, 18/12/2026) | [`eCommerce.slnx`](../../../eCommerce.slnx) `:104-109` · `eCommerceHttpApiHostModule.cs:88-89` · `eCommerceDbContext.cs:532` · `eCommercePermissionDefinitionProvider.cs:262-278` | 🟡 **Thấp** | ✅ **Đã đóng** (18/12/2026): §5.1 + §11 mục 2–5 viết lại thành **mở rộng** module có sẵn (không thêm project/`DependsOn`/hàm cấu hình model); dữ liệu vận đơn có sẵn ⇒ backfill `ShpCodRecords` (§11) |
| **F2** | **GHTK: xác minh địa chỉ 2 cấp** là **rủi ro ở khâu TRƯỚC** (không tạo được vận đơn ⇒ **không có COD để đổi**). Trạng thái: **CHƯA KIỂM CHỨNG** — không đọc được tài liệu GHTK trong lần viết này (trang `docs.giaohangtietkiem.vn` chuyển hướng sang `api.ghtk.vn`, không lấy được toàn văn) | `SHP-002` §12 (trang `SHP-004`); nỗ lực `web_fetch` `https://docs.giaohangtietkiem.vn/docs/submit-order/api-get-specific-addresses/` ⇒ **redirect, không đọc được** | 🟠 **Trung bình** | ⬜ **Chuyển `SHP-004`.** `SHP-003` chỉ ghi nhận: **thiếu địa chỉ hợp lệ ⇒ `Cod.*` không bao giờ được dùng**. Việc kiểm chứng thuộc `SHP-004` |
| **F3** 🆕 | **Tiền tố khoá lock** — v0.1 ghi "hai quy ước cùng tồn tại"; kiểm lại 19/11/2026: **mọi** hàm sinh khoá trong code đều **không** có `ecommerce:` (`tax:`, `inventory:`, `channel:`, `address:`), `KeyPrefix` ghép khi chạy | [`TaxErrorCodes.cs:46,50`](../../../modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs) · [`InventoryLockKeys.cs:17`](../../../src/eCommerce.Domain.Shared/InventoryLockKeys.cs) · [`ChannelHubConsts.cs:23`](../../../modules/ChannelHub/eCommerce.ChannelHub.Domain/ChannelHubConsts.cs) · [`eCommerceHttpApiHostModule.cs:222,237`](../../../src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs) | 🟡 **Thấp** (hết xung đột trong code; còn thiếu quyết định chính thức) | ✅ Tài liệu sửa tên khoá không tiền tố (§8.2). ⬜ Chưa kiểm chứng `redis-cli MONITOR`; **Q5** đã chốt `D-82` (§15.1) |
| **F4** 🆕 | ~~`IIdempotencyGuard` và outbox/inbox chưa có~~ — **đã có**: `IdempotencyGuard.cs:27`, `eCommerceDbContext.cs:35,378-379` | §6.4, §7.3 | ✅ **Đã xử lý** (19/11/2026) | Giữ làm điều kiện tiên quyết đã thoả (§14.3); rủi ro còn lại: unique index `NULLS NOT DISTINCT` phải khai bằng annotation trong model EF theo khuôn module (§5.2, §11) và chạy thật trên PostgreSQL (`TC-04`/`TC-49`) |
| **F5** 🆕 | **Dải mã lỗi `eCommerce:Shipping:*`** — v0.1–v0.3 dùng `0004`/`0007`/`0016`–`0025` và coi `0001`–`0011` là của `SHP-002`; thực tế `SHP-002` §6.2 nay là `0201`–`0210` và `D-114` R0 `SHP-001`-Q7 chia dải trăm (`SHP-001` = `01xx`, `SHP-002` = `02xx`, `SHP-003` = `03xx`, `SHP-004` = `04xx`) ⇒ **đã đổi toàn bộ sang `0301`–`0315`**, dùng lại `0101` và `0111` (`SHP-001`; v0.8 bỏ `0207` — `WebhookNotConfigured` là nghĩa riêng webhook) | `shp-001-adapter-ghn-tinh-phi-van-don.md` §6.3 (`:630`) · `shp-002-webhook-trang-thai-van-don.md` §6.2 · §6.2 của tài liệu này | 🟡 **Thấp** (chưa có code) | ✅ **Đã sửa** (v0.4). ⬜ Còn: ghi dải trăm vào `coding-conventions.md` (việc của `SHP-001`/ARCH). Q14 đã chốt giữ `0301` riêng (`D-120`). Hai định dạng mã kênh vẫn là ví dụ của lỗi `XC-003` F2 — ghi chú đúng ở [`eCommerceConsts.cs:496-498`](../../../src/eCommerce.Domain.Shared/eCommerceConsts.cs) |
| **F6** 🆕 | **Bảng đăng ký metric** (16 hằng tên) có test đối chiếu hai chiều thay cho con số cứng `12` của v0.1: metric mới **bắt buộc** thêm hằng + `All` + instrument **và** `XC-005` §5.1 | [`eCommerceMetrics.cs:16-81`](../../../shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs) · [`MetricsTests.cs:58-77`](../../../test/eCommerce.Tests/Observability/MetricsTests.cs) | 🟡 **Thấp** (là **thiết kế tốt** — CI bắt lỗi) | ✅ **Không phải lỗi** — việc bắt buộc (§11 mục 7). Quên ⇒ `MetricsTests` đỏ |
| **F7** 🆕 | **Hai mâu thuẫn nội bộ v0.1** (WP-14): (1) §3.2 #11 + sơ đồ cho `Confirmed → Unknown` trong khi `Confirmed` là hấp thụ (#14) và D4 buộc đọc lại **trước** `Confirmed`; (2) E6/§12 ném `0305` (nay; v0.1–v0.3 ghi `0019`) ngay lúc yêu cầu vượt ngưỡng trong khi A3 ghi `PendingApproval` | §3.1, §3.2 #1/#11, §1 E6, §12, §6.2 `0305` | 🟠 **Trung bình** (BR-13 vô hiệu nếu cạnh trái luật tồn tại) | ✅ **Đã sửa tại chỗ** (v0.2): `Unknown` chỉ từ `Requested`/`OtpSent`; `0305` chỉ ở `ApproveAsync`/`RejectAdjustmentAsync` |
| **F8** 🆕 | **Nợ phía Sales từ `D-117`** (chưa có trong code): **(N1)** `DatVanChuyen` (`Order.cs:292-334`) vẫn **ghi đè** `CodAmount` tự do — có chặn khi đơn đã có vận đơn đang hoạt động hay không; **(N2)** đặc tả hàm so-và-đặt trên `Order` + mã lỗi mới cuối dải `OrderErrorCodes` (số chưa gán) thuộc tài liệu Sales. Trong lúc chờ, so-và-đặt bắt lệch bằng NÉM, không im lặng | `modules/Sales/eCommerce.Sales.Domain/Order.cs:292-334` (dòng 330 `CodAmount = codAmount`) · `D-117` ① (N1, N2) | 🟡 **Thấp** (chưa code; so-và-đặt chặn lệch) | **N2 — ✅ đã xử lý — CR `SAL-003`, `D-626`** (22/12/2026, `W28-1`): đặc tả `CapNhatCodTheoVanDon` + mã `eCommerce:Order:0013` ở `sal-003-state-machine-4-truc.md` §7.5 (CR chờ DOCREV + tạm duyệt M2); code ở lát `W28-2f`. **N1 — ⬜ vẫn là nợ của BA `SAL-003`** (`DatVanChuyen` ghi đè `CodAmount`, `D-626` (5)) |
| **F9** 🆕 | **Nợ từ `D-120`/Q13: CSKH tự huỷ yêu cầu.** Hiện yêu cầu `PendingApproval` chỉ có hai lối ra (duyệt/từ chối, `.Approve`); người yêu cầu không tự rút được | `D-120` ① Q13(c) · §3.2 #2–#3 · BR-022 | 🟡 **Thấp** (chưa code; ưu tiên thấp, thêm sau là additive: 1 method + 1 permission, đích `Rejected` có sẵn, 0 enum mới) | ⬜ **Chủ: BA `SHP-003`.** Nếu làm thì **chỉ** cho `PendingApproval` (chưa gọi hãng), **không bao giờ** `Requested`/`OtpSent`/`OtpFailed`/`Unknown` (đã gọi hoặc chưa biết hãng đã nhận). Hỗ trợ người trong lúc chờ: danh sách lọc `Status = PendingApproval` sắp theo `RequestedAtUtc` trên index `(TenantId, Status, RequestedAtUtc)` — chỉ đọc. **Quy trình vận hành (`D-606`, K11 = (b)):** yêu cầu `PendingApproval` và `Unknown` phải được người xử lý tay (duyệt/từ chối; đối soát hoặc đóng thủ công A7) trong **≤ 1 ngày làm việc**, theo dõi bằng danh sách lọc chỉ đọc nói trên (`D-120` ① P11); **không** TTL, máy không tự đóng; **0** sửa code/BR/TC — kiểm ở UAT |

### 15.3 Giả định

| # | Giả định | Nếu SAI |
|---|---|---|
| 1 | **GHN là hãng đầu tiên** được triển khai COD (vì **đã có tài liệu chính thức** + bắt buộc OTP) | Nếu GHTK làm trước ⇒ **Q1 chặn**: chưa có tài liệu ⇒ `RequiresOtpToChangeCod = null` ⇒ **fail-closed** ⇒ tính năng **không dùng được** |
| 2 | Hãng có **API đọc lại COD** của một vận đơn (điều kiện của **D4**) | 🚨 Nếu **KHÔNG** ⇒ **D4 sụp đổ** ⇒ không có cách xác nhận đổi COD ngoài "tin response" ⇒ adapter **không** khai khả năng đọc lại ⇒ NÉM `0101`, **không** có đường "chấp nhận rủi ro tin response"; xác nhận tiền đi bằng bảng kê `REC-003` (Q7). Q8 đã chốt `D-114`/P5 |
| 3 | **OTP do HÃNG sinh và gửi tới số điện thoại đăng ký của TÀI KHOẢN TA** (không phải điện thoại khách) | Nếu gửi tới **khách** ⇒ luồng phải đổi: khách nhập OTP trên **storefront** ⇒ cần route công khai + xác thực khác ⇒ **thiết kế lại §4.1**. (Tài liệu GHN ghi *"your account's registered phone"* ⇒ giả định này **có bằng chứng**, xem §7.3) |
| 4 | Trạng thái vận đơn (`ShpShipments.Status`) **luôn** cập nhật **trước** khi ai đó đổi COD | Nếu **không** (webhook trễ) ⇒ guard §3.2 #4 dùng trạng thái **cũ** ⇒ có thể gọi hãng và **bị từ chối** ⇒ sinh `0302` **giả**. Giảm thiểu: **luôn** để hãng là người phán quyết cuối (D1) và log rõ `reason` |
| 5 | **Số lần đổi COD rất nhỏ** (vài chục/ngày cho toàn hệ thống) | Nếu **lớn** ⇒ khoá theo vận đơn vẫn ổn, nhưng **quota API** của hãng (Q4) có thể thành **nút cổ chai**; phải thêm hàng đợi + rate limit |
| 6 | ✅ **Đã chốt — `D-608`** (người, 22/12/2026, K13 = (a)): `CodCollected` **không** là căn cứ ghi doanh thu/tiền đã về; tiền về chỉ khi `Reconciled` (`REC-003`) | Nếu module khác dùng `Collected` để ghi nhận doanh thu/tiền ⇒ **sai sổ** (vì hãng thu rồi nhưng **chưa chuyển**). Chặn bằng ca QA WP-28 (`D-608` ⑥, §14.3): `CodCollected` ⇒ **0** fact/**0** dòng tiền về |
| 7 | `SHP-002` (bảng `ShpShipments`/`ShpShipmentEvents`/`ShpDiscrepancies`) đã được triển khai **trước** `SHP-003` | Nếu **chưa** ⇒ `SHP-003` phải tự tạo/định nghĩa phần mình dùng ⇒ **nguy cơ hai định nghĩa cho cùng một bảng** (đúng loại lỗi `XC-003` F1). ⇒ **Bắt buộc** thứ tự: `SHP-001` → `SHP-002` → `SHP-003` |
| 8 | **Webhook/đọc lại không mang dữ liệu nhạy cảm** ngoài số điện thoại/địa chỉ người nhận | Nếu hãng gửi thêm **số tài khoản/thông tin thanh toán** ⇒ phải bổ sung mẫu che cho `FailureReason`/`RawPayloadMasked` + test **trước** khi lưu (`SHP-002` BR-006) |

### 15.4 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.1 | 13/10/2026 | *(điền)* | Bản nháp đầu — theo **đúng 16 mục** của `XC-003` (`§0`, `§0.1` ADR, `§1`–`§15`). **Chốt**: hãng là **nguồn sự thật** của số tiền COD (**D1**); **cấm hard-code** "GHN cần OTP" (**D2**); luồng **2 bước có OTP** (**D3**); 🚨 **`200 OK` KHÔNG đủ — phải đọc lại** (**D4**); **OTP không được lưu/log/trả ra** (**D10**). **Bằng chứng chính thức của GHN** (đổi `cod_amount` **bắt buộc `otp`**, trần **5.000.000**, tập trường co theo trạng thái) ghi ở **§7.3**. **11 ADR · 20 BR · 13 NFR · 32 test case · 3 sơ đồ Mermaid**. Phát hiện **F1–F6** (§15.2), trong đó **F3** (xung đột tiền tố khoá) và **F4** (`IIdempotencyGuard`/outbox **chưa có trong code**) là **điều kiện tiên quyết**. ⚠️ **Chưa kiểm chứng**: mâu thuẫn **2 endpoint COD của GHN** (**Q2**) và toàn bộ thông tin **GHTK** (**Q1/F2**) |
| v0.2 | 19/11/2026 | BA (WP-14) | Đối chiếu mô hình Nhanh + code thật (mục cuối). Sửa tại chỗ: hiện trạng code (outbox, `IIdempotencyGuard`, `Money`, tiền tố khoá, metric, `Order.CodAmount`), D8/BR-018 (`isTransactional: false`), 2 mâu thuẫn nội bộ (F7), bỏ REP-001 khỏi consumer ETO (`D-47`/`D-48`), GĐ2 → GĐ3 (`D-69`). Thêm `TC-33`/`TC-34` (BR-17/BR-18), Q10, Q11. **Q1–Q9 vẫn Mở** (chưa có `D-xx` trả lời) |
| v0.3 | 20/11/2026 | BA (WP-14) | Áp quyết định DEC/uỷ quyền: **Q10 → `D-117`** (Sales tiêu thụ `CodAdjustmentConfirmedEto`, hàm so-và-đặt, BR-021, `TC-35`…`39`, F8) · **Q11 → `D-114`** (COD lẻ ⇒ `0111`, một hàm `decimal → long`, `QuyDong()` thay `ToMinorUnits()`, E13, `TC-40/41`) · **Q5 → `D-82`** (`TC-42`) · **Q6 → `D-114`/P1+M4** (Setting tenant mặc định trống, `RequireDistinctApprover`, `TC-43`) · **Q7 → P4** (`Collected` chỉ khi `REC-003` khớp, `TC-21`) · **Q8 → P5** (`SupportsReadBackCod`, `TC-44/45`) · Q1–Q4, Q9 giữ `Open` kèm mã R3 + việc làm trong lúc chờ (GHTK fail-closed `TC-46`, quota `0025` `TC-47`). 47 test case · 21 BR |
| v0.4 | 20/11/2026 | BA (WP-14) | Sửa theo DOCREV vòng 1 (3 P1 + 12 P2 + 11 P3): mã lỗi đổi sang dải `03xx` (`0301`–`0315`, dùng lại `0207`/`0111`; `D-114` R0 `SHP-001`-Q7) · khoá idempotency theo `RequestKey` client (D6, Q12) · **BR-022** tối đa một yêu cầu chưa hấp thụ + so-và-đặt `CodAmount` (§8.1 #14–15, `TC-49`/`TC-50`) · `RejectAdjustmentAsync` + cạnh `OtpSent → OtpExpired` + guard `ApprovedBy IS NULL` + #17 · `TenantId` nullable · `bool?` · dùng lại `Discrepancy`/permission của `SHP-002` · tạo `ShpCodRecords` từ `ShipmentCreatedEto` · OTP TTL/số lần là Setting · hạ nhãn 🔶 hành vi GHN. Thêm Q12–Q14. 60 test case · 22 BR |
| v0.5 | 20/11/2026 | BA (WP-14) | Áp `D-120`: Q12 `RequestKey` là trường body bắt buộc (header tuỳ chọn, lệch ⇒ `0315`) · Q13 `PendingApproval`/`Unknown` không TTL, nợ F9 · Q14 giữ `0301`; `TC-04`/`TC-57` mở rộng. 60 test case · 22 BR |
| v0.5.1 | 13/12/2026 | BA (N240, W20-2f-2; áp `D-525` TẠM CHỐT) | §6.1 (dòng discrepancies), §6.2 bảng route + câu lệch COD + hai request mẫu: tiền tố `/api/app/shipping/…` ⇒ `/api/v1/shipping/…` (`D-13`/`D-14`), cùng controller với `SHP-001`/`SHP-002`. Không đổi nghĩa BR/TC. 60 test case · 22 BR |
| v0.6 | 18/12/2026 | BA (N266, chuỗi `gd3-3` hàng `T-28`, `D-561`) | DOCREV vòng 2 P2 #1: một mã cho lần nhập OTP sau khi chạm trần — lần sai chạm `OtpMaxAttempts` ⇒ `OtpExpired` + `0306`, mọi `VerifyAsync` sau ⇒ `0303` (E7, BR-006, §3.1, §3.2 #7–#9/#15, §6.2, §6.3, §8.1 #5, §12, `TC-11`). P2 #2: lối ra `Unknown` — #17 viết lại, thêm #18/A7 `CloseUnknownAdjustmentAsync` (quyền `.Discrepancies.Resolve` có sẵn, chờ DEC Q15), cột `ClosedBy`/`ClosedAtUtc`, route `close-unknown`, §9/§10/§12, `TC-59` mở rộng. Thêm §15.1a bảng câu hỏi kế toán K1–K13 + Q15. 60 test case · 22 BR · 4 permission mới (không đổi) |
| v0.7 | 18/12/2026 | BA (N266, chuỗi `gd3-3` hàng `T-28`, áp `D-562` TẠM CHỐT) | Q15 chốt: `CloseUnknownAdjustmentAsync` + route `close-unknown` + nút "Đóng yêu cầu" dùng permission riêng `eCommerce.Shipping.Cod.CloseUnknown` thay `.Discrepancies.Resolve` (A7, §3.2 #18, §6.1, §6.2, §9, §10, §11 mục 5, `TC-59` (d)). 60 test case · 22 BR · **5** permission mới |
| v0.8 | 18/12/2026 | BA (N266, chuỗi `gd3-3` hàng `T-28`) | Sửa theo DOCREV v0.7 vòng 1: P1 #1 cạnh `Requested`/`OtpSent → Failed` khi hãng từ chối dứt khoát (§3.1, §3.2 #19, E8/E9, §6.1, §6.2, §7.1, §12, §13, `TC-61`) · P2 #2 hiện trạng module `ShippingHub` đã có (header, §5.1, §11 mục 2–5, §14.3, §14.4, F1) · #3 `ShippingMoney.ToVndMinorUnits`, kiểm âm trước ⇒ `0308` (`TC-62`) · #4 `0207` ⇒ `0101 CarrierNotConfigured` · #5 hai Setting vận hành `ShippingHub.Cod.*` · #6 thiếu `.Approve` ⇒ `403` ABP, `0305` = sai trạng thái (`409`) · #7 `0309` = `409` + map · #8 backfill `ShpCodRecords`, không cột `Source` · #9 §15.1a K4/K11. P3 kèm: #10, #12, #13, #14, #16, #20 (phần Post-condition). **62** test case · 22 BR · 5 permission mới |
| v0.9 | 18/12/2026 | BA (N266, chuỗi `gd3-3` hàng `T-28`) | Sửa theo DOCREV v0.8 vòng 2: P2 #1 timeout/5xx một hợp đồng — ghi `Unknown` rồi NÉM `0309` (`409`) (E10, §3.2 #10, §6.1, §6.2, §12, `TC-19`) · P2 #2 áp `D-123` (3)(4): `CodLineMatchedEto` + `ShipmentDeliveredEto` vào §7.2, cột `ReconLineId`/`ReconMatchedAtUtc` + 2 CHECK + index §5.2, §3.3, §7.1 bỏ `REC-003` khỏi người nhận `CodCollectedEto`, §11 mục 11, `TC-63`/`TC-64` · P3 #5 backfill `Id = gen_random_uuid()`. **64** test case · 22 BR |
| v0.10 | 18/12/2026 | BA (N267, chuỗi `gd3-3` hàng `T-28`) | Sửa theo DOCREV v0.9: P2 #1 áp `D-125` phần `SHP-003` — hợp đồng đọc `ICodLedgerReader` + 3 DTO (keyset `(ConfirmedAtUtc, ShipmentId)`, `PageSize` 1–1000, nửa khoảng, minor units) ở §6.1, index partial `ShpShipments` + SQL tham chiếu ở §5.2, BR-023, §0, §9, §11 mục 12, `TC-65`/`TC-66`; sửa `ProviderTrackingCode` nullable theo code. P3: #10 sơ đồ §4.1 (`CodAdjustNotApplied` + nhánh timeout ⇒ `Unknown` + `409 0309`) · #11 cửa 2 + quét bù đi qua `DanhGiaLaiKhiVanDonXacNhan`, phát `CodCollectedEto` chỉ khi chuyển (§3.3, §7.2, `TC-63` (e)) · #13 thông điệp `0309` trung tính (§6.2). **66** test case · 23 BR |
| v0.11 | 18/12/2026 | BA (N267, chuỗi `gd3-3` hàng `T-28`, áp `D-563` + `D-564` TẠM CHỐT) | Q16 → `D-563`: `ICodLedgerReader` thêm `GetByTrackingCodesAsync` + `GetCodLedgerByTrackingCodesInput`, `CodLedgerEntryDto.ConfirmedAtUtc` thành `DateTime?`, bảng luật tách theo kỳ/theo mã (§6.1); §5.2 hàng UNIQUE có sẵn (0 index mới) + câu SQL thứ hai; §0, BR-023; `TC-66` mở rộng (đúng 2 method, `DateTime?`, đầu vào sai theo mã), thêm `TC-67`. `D-564`: 8 lựa chọn N266 giữ nguyên thân; thêm ca `Ledger` lệch ⇒ `0310` vào `TC-63` (c), thêm `TC-68` (map host `0305` ⇒ `409`), dẫn `D-564` ở §6.2 `0305`/`0310`; §11 mục 12 sửa "3 DTO" thành interface + 4 lớp cho khớp §6.1. **68** test case · 23 BR |
| v0.12 | 22/12/2026 | BA (N285, chuỗi `gd3-3` hàng `W28-1`, áp `D-596`…`D-608` ĐÃ CHỐT — người ký biên bản `gd3-3` 22/12/2026) | K4 → `D-599`: `NewCodAmount = 0` luôn `PendingApproval` bất kể giá trị ngưỡng; vượt trần số lần vẫn NÉM `0304` (`D-624`) (D5, §1 Actor/bước 2/A3, BR-007, §3.1, §3.2 #1, §6.1, §6.2, §9, §12, §13 log). Ca kiểm: **mở rộng `TC-43` thêm (d)** `300.000 → 0` dưới ngưỡng — không thêm ID mới để giữ dải `TC-01`…`TC-68` và mọi tham chiếu `TC-43` ở `D-597`…`D-600`. K1–K3, K5, K7–K10, K12 → `D-596`/`D-597`/`D-598`/`D-600`/`D-602`…`D-605`/`D-607`: bỏ nhãn "chưa duyệt kế toán", ghi giá trị go-live ở §6.3 (mặc định code giữ trống/tắt); giữ nhãn "chưa xác minh với hãng" ở Q1–Q4, Q9. K6 → `D-601`: Setting đặt tay theo số người giữ `.Approve`, code không tự đếm (D5, §3.2 #2, §9, §12). K11 → `D-606`: quy trình SLA ≤ 1 ngày làm việc ở F9. K13 → `D-608`: §15.3 #6 + ca QA WP-28 ở §14.3 (không thêm TC). §15.1a thêm cột trả lời; header ghi chữ ký người + điều kiện còn giữ. Q17 → `Closed — D-624` (TẠM CHỐT): về `0` không miễn trần số lần — §1 bước 2, E4, §3.2 #1 trích `D-624`, `TC-43` thêm (e) yêu cầu thứ 4 `300.000 → 0` ⇒ `0304`, 0 dòng, 0 lời gọi hãng. **68** test case · 23 BR |
| v0.13 | 22/12/2026 | BA (N285, chuỗi `gd3-3` hàng `W28-1`, áp `D-625` TẠM CHỐT + DOCREV vòng v0.12) | `D-625` (DOCREV #7): số mới trùng số hiện tại (`QuyDong`, kể cả `0 → 0`) ⇒ NÉM `0308` ở bước 3 trong `xuLy` của `IIdempotencyGuard`, sau phát lại / `0313`, trước ghi — 0 dòng, 0 lời gọi hãng, không `PendingApproval`, không đếm trần; không kiểm lại ở duyệt/xác thực (§1 bước 3, E18 nối cuối, Post-condition, BR-007, §4.1 `Note`, §6.2 `0308` (bảng mã lỗi), §12); `TC-62` mở rộng (b)–(d), đổi tên, không thêm ID. DOCREV: #1 BR-007 và #2 A3/§15.4 v0.12 "bất kể ngưỡng/trần" ⇒ "bất kể giá trị ngưỡng; vượt trần vẫn `0304` (`D-624`)" · #3 §13 NFR-010 theo `D-605`, NFR-011 theo `D-604` · #4 tiêu đề §6.3 · #5 §14.3 nêu `TC-43` (d)(e) + `TC-62` (b)–(d) · #8 §13 log thêm `PendingReason` (4 giá trị theo nhánh guard §3.2 #1; tên `PendingReason` để không trùng cột `Reason` của người dùng). Bỏ qua #6, #9–#16 (ngoài phạm vi vòng này). **68** test case · 23 BR |
| v0.14 | 22/12/2026 | BA (N285, chuỗi `gd3-3` hàng `W28-1`, áp `SHP-003-arch.md` §9.1 + `D-626`…`D-630` TẠM CHỐT) | SRS-delta: S1 khoá `cod-adjust` chờ `ShippingHub.LockWaitSeconds`, giữ trong lời gọi, bỏ "TTL 30 s" (D7, §1 bước 3, §8.1 #14, §8.2) · S2 + AQ4 tra `IdempotencyKey` mọi trạng thái, `PayloadHash` khác/sau `ThatBai` ⇒ `Messaging:0001` qua hằng bản sao (`D-504`, `D-515` (1); §1 bước 3, E12, §6.2, §12) · S3 dùng lại `ShipmentDiscrepancyFoundEto` · S4/`D-628` 4 ETO COD là thông báo, danh sách trường bao, khối `D-117` mục 3 · S5 entity + `xmin` cho `ShpCodAdjustments`, `IShipmentCodLedgerRepository.TrySetCodAmountAsync` (§6.1) · S6/`D-629` quét bù dòng `ShpCodRecords` thiếu (§3.3, §7.2, `TC-60` (f)) · S7 bỏ khoá `cod-provider-config` · S8 vị trí `IShipmentCodAdjuster`/`ICodProviderClient`, `CanChangeCodInStatus(ShipmentStatus)` · S9 tiền tệ lệch ⇒ `0308`, Setting không parse ⇒ `0101` · S10 ghi thẳng `PendingApproval` lúc INSERT, HTTP `200` (§3.1, §3.2 #1, §12) · S11 `RunId = "adj:" + AdjustmentId:N`. S12: `D-626` handler Sales + hàm `Order` làm trong WP-28 lát `W28-2f`, mã `eCommerce:Order:0013` gán ở CR `SAL-003` §7.5, F8 N2 đã xử lý, N1 còn nợ (§7.1, §11 mục 8, `TC-35`); `D-627` nhãn WP-29 cho handler `CodLineMatchedEto` (§3.3, §7.2, §11 mục 11), `TC-63` đường ETO/(b), `TC-64` (c)(d), `TC-21` (c)(d), DoD §14.3 ghi lý do `D-620`. `D-630` không adapter mô phỏng, Dev `0101`, E2E OTP nợ R3-2 (§6.1, §6.2, §6.3, §10). **68** test case · 23 BR |
| v0.15 | 22/12/2026 | BA (N285, chuỗi `gd3-3` hàng `W28-1`, DOCREV vòng 2 `SHP-003` #21 + `SHP-003-arch` #1) | **#21 P2 — chỉ đổi thứ tự kiểm, không đổi hành vi tiền** (cùng lập luận `D-625`): §1 bước 2 chỉ giữ kiểm đầu vào/cấu hình (quyền, `RequestKey`, vận đơn có mã hãng, `0101`, số tiền E1/E13/E2, tiền tệ, Setting parse, `Reason`); bước 3 sau giành khoá → tra `IdempotencyKey` (bản ghi cũ / `Messaging:0001` / `0313`) → **chỉ yêu cầu mới**: (a) trạng thái vận đơn `0302` → (b) trần `0304` (`D-600`/`D-624`, trước ngưỡng) → (c) `New = Old` `0308` (`D-625`) → (d) ngưỡng/về `0` ⇒ `PendingApproval`. Đồng bộ Post-condition, E3, E4, E18, BR-007, §3.2 #1, §4.1 sơ đồ, §12; `TC-58` thêm (c)(d) POST lặp sau khi chạm trần / vận đơn đổi trạng thái ⇒ bản ghi cũ. P3: #22 `TC-23` ⇒ `ShipmentDiscrepancyFoundEto` · #23 bảng khoá cột "Chờ giành / giữ", job `SkipIfBusy` · #26 bỏ "`UPDATE … WHERE Status = @expected`" ở §3.2 #16/#18/#19, §4.2, §5.2, §7.2, §8.1 #6, §8.2 #2, §12, `TC-17` (entity + `xmin`, S5) · #27 `OrderPaymentStatusHandler` chỉ là khuôn cấu trúc, handler COD NÉM · #28 `TC-60` (f) tách (f1) lõi theo tenant / (f2) job thật · #25 khối code §6.1 ghi tầng theo S8. **68** test case · 23 BR |
| v0.16 | 22/12/2026 | BA (N286, chuỗi `gd3-3` hàng `W28-1`, DOCREV vòng 3 `SHP-003` P3 #26, #29, #30, #31) | Chỉ sửa lời/sơ đồ/test, **không** đổi hành vi tiền, **không** đổi `D-xx`: #26 §6.2 `0309` nhánh (ii) = xung đột `xmin` khi ghi chuyển trạng thái (S5), chuỗi kiểm trước INSERT không ra `0309` · #29 §15.1 Q17 "bước 2" → §1 bước 3 (b) · #30 §4.1 thêm giành khoá bước 3 và bước 8, INSERT + gọi hãng chỉ trong nhánh yêu cầu mới qua (a)–(c), tách request verify ra sau `end` · #31 `TC-62` thêm (e) đủ trần + số không đổi ⇒ `0304` (vẫn 68 TC, không thêm ID) |
| v0.16 (sửa chữ) | 22/12/2026 | BA (N287, chuỗi `gd3-3` lát `W28-2a`) | Chỉ sửa chữ theo [biên bản 22/12 WP-28](../../bien-ban-duyet-gd3-3-wp28-2026-12-22.md), DOCREV N286 P3: #32 `TC-43` (e), `TC-62` (e) nêu rõ 3 yêu cầu trước đã hấp thụ · #33 §14.3 thêm `TC-62` (e). Không đổi hành vi, BR, mã lỗi, ngưỡng/trần, số tiền |

---

## Đối chiếu mô hình Nhanh (20/11/2026)

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| D-03 | §0: ACC-001 "bút toán" không nói giai đoạn · §7.1 "điều chỉnh số phải thu" | §0, §7.1: ACC-001 GĐ3 = công nợ + xuất Excel/MISA, bút toán kép GĐ4 | kế hoạch (`ACC-001` chưa có code) |
| D-08 | §7.1: Sales "treo đơn nếu COD đang đổi" | §0, §7.1: SHP-003 không đổi trạng thái đơn (4 trục, 18 giá trị do `SAL-003`) | `src/eCommerce.Domain.Shared/Enums.cs:151` |
| D-17 | §5.2: `Status` không nêu luật enum | §5.2: chỉ thêm ở cuối; CHECK dùng đúng số đã chốt | kế hoạch (enum chưa có) |
| D-45 | không nói về điểm/công nợ | §0, §7.1: không tự ghi điểm/công nợ, chỉ qua `ICustomerLedger` | `modules/Customers/eCommerce.Customers.Application.Contracts/IDataScopeResolver.cs:60` |
| D-47/D-48 | §7.1: REP-001 tiêu thụ 3 ETO COD | §7.1: ETO COD không là nguồn doanh thu, bỏ REP-001 khỏi consumer | `modules/Reporting/eCommerce.Reporting.Domain/BangSuKien/FactSalesLine.cs` (grain dòng chứng từ bán) |
| D-69/D-70 | Header: GĐ2; §0 không nói RMA | Header: GĐ3; §0: RMA/hoàn hàng đơn giao vận thuộc `SAL-006` | `docs/agents/anh-xa-lo-trinh-d69.md:30` |
| D-108 | §0: COD của vận đơn không nói nguồn | §0: COD ban đầu đọc từ đơn qua hợp đồng Sales (không client gõ); Q10 đã chốt (`D-117`, dòng dưới) | `Order.cs:121` (`CodAmount`), hợp đồng Sales ⬜ kế hoạch |
| D-117 | §5.1/§7.1/§15.1 Q10: "Sales có cập nhật `Order.CodAmount` hay không" còn mở | §7.1 + §11 mục 8 + BR-021 + `TC-35`…`TC-39` + §15.2 F8: Sales tiêu thụ `CodAdjustmentConfirmedEto`, hàm so-và-đặt, không ghi `OrderStatusHistory`, không đổi trạng thái đơn, không phát lại ETO COD | `Order.cs:292-334` (`DatVanChuyen` ghi đè `CodAmount` — N1), `OrderPaymentStatusHandler.cs:12-51` (khuôn) · ⬜ kế hoạch |
| D-114 | §0/§1/§3.2/§6.3/§9/§12: `ToMinorUnits()` chờ Q11; ngưỡng `2.000.000`/`3` làm mặc định; tự duyệt luôn cấm; `Collected` theo trạng thái hãng; D4 giả định hãng đọc lại được | BR-009 (COD lẻ ⇒ `0111`, `QuyDong()`), BR-007 + §6.3 (Setting tenant mặc định trống, `RequireDistinctApprover` tắt), §3.3 (`REC-003` khớp), BR-010 + §6.1 (`SupportsReadBackCod`), E13/E14, `0311`; Q5/Q6/Q7/Q8/Q11 Closed; Q1–Q4, Q9 Open kèm R3 | `ShippingMoney.cs:15-28` (`ToVndMinorUnits` — hàm `decimal → long` đã có) · `Money.cs:36-39`; phần COD ⬜ kế hoạch |
| D-114 (R0 `SHP-001`-Q7, R3 `SHP-003`-Q3) | §6.2/§1/§12/§14/F5: mã `0004`/`0007`/`0016`–`0025`, dùng lại `0004`/`0007` "của SHP-002"; `OtpTtlSeconds`/`OtpMaxAttempts` trong `appsettings` | §6.2: dải `03xx` (`0301`–`0315`, map HTTP ở host), dùng lại `0101`/`0111` (v0.8: bỏ `0207` — nghĩa webhook); §6.3: hai giá trị OTP là Setting tenant mặc định trống (fail-closed) | `ShippingHubErrorCodes.cs:12-13,45-46,80-81` · `eCommerceHttpApiHostModule.cs:540-565` · `03xx` ⬜ kế hoạch |
| D-116 · D-118 | §6.1: chưa nêu quan hệ với `IShipmentAppService` | §6.1: `IShipmentCodAppService` là interface thứ hai trong danh sách đóng `TC-53` của `SHP-001`, không khai method vận đơn; `GetDiscrepancies/Resolve` dùng bản `SHP-002` (§6.1, §9, §11) | `ShipmentAppService.cs` (đã có — `SHP-001`/`SHP-002`) · `IShipmentCodAppService` ⬜ kế hoạch |
| D-119 | §3.2 #6: không nói trạng thái vận đơn có thể nhảy nhiều bước | §3.2 #6: đánh giá lại `CanChangeCodInStatus` lúc xác thực OTP (nhảy bước sang `Delivered` ⇒ `0302`, 0 lời gọi hãng) | ⬜ kế hoạch (`SHP-002` §3.2 #16) |
| D-123 | §3.3/§5.2/§7.2: `Collected` khi "dòng `REC-003` khớp" mà không nói tín hiệu nào; §7.1: `REC-003` nhận `CodCollectedEto`; khớp trước xác nhận ⇒ guard NÉM `0310` (vào DLQ) | §3.3 + §7.2: handler `CodLineMatchedEto` (khoá `CodLineRecon:…:Matched`), khớp sớm ghi `ReconLineId`/`ReconMatchedAtUtc` giữ `Pending`, đánh giá lại qua `ShipmentDeliveredEto` + job quét bù; §5.2 cột + CHECK; §7.1 bỏ `REC-003`; `TC-63`/`TC-64` | `ShipmentDeliveryEtos.cs:41`, `ShipmentEtoFactory.cs:145-167,223-228` · handler ⬜ kế hoạch |
| D-125 | §6.1/§5.2: không có hợp đồng đọc sổ COD cho snapshot `MissingInFile` của `REC-003` (nợ `rec-003` F13 (b)) | §6.1 `ICodLedgerReader` (lọc `D-125`, keyset, `PageSize` ≤ 1000, minor units, không phải app service), §5.2 index partial + SQL, BR-023, `TC-65`/`TC-66` | `ShippingHubApplicationContractsModule.cs:4-16` (Contracts chỉ có khung) · `ShipmentEnums.cs:18` (`Delivered = 7`) · ⬜ kế hoạch |
| D-563 | §6.1: `ICodLedgerReader` một method theo kỳ, `ConfirmedAtUtc` không nullable; không có đường tra theo mã cho snapshot (i) `rec-003` (Q16 chưa có) | §6.1 thêm `GetByTrackingCodesAsync` (không lọc trạng thái/số tiền, ≤ 1000 mã, 1 SQL), `DateTime?`; §5.2 UNIQUE có sẵn + SQL; §0, BR-023, Q16 Closed, `TC-66`/`TC-67` | `ShippingHubConsts.cs:13,22,80-81` (độ dài mã, UNIQUE partial có sẵn) · `ICodLedgerReader` ⬜ kế hoạch (đồ thị: 0 ký hiệu) |
| D-564 | 8 lựa chọn N266 (`0305`→`409`, Setting `Cod.*` riêng, backfill trong `Up()`, `0101`, `ShipmentDeliveredEto` + quét bù, `ReconLineId = NULL`, so `Declared` lẫn `Ledger`, timeout ⇒ `Unknown` + `0309`) đã đúng thân; thiếu TC cho `Ledger` lệch và map host `0305` | Thân giữ nguyên; `TC-63` (c) thêm ca `Ledger` lệch ⇒ `0310`; thêm `TC-68` (HTTP `409`/`403`); §6.2 dẫn `D-564` | ⬜ kế hoạch (mã `03xx`, handler COD chưa có) |
| D-120 | D6, §1 bước 2 + E15, §6.1–§6.2 (`0315`), `TC-04`/`TC-57`: khoá chống trùng = header `Idempotency-Key`, "chưa có `D-xx`"; Q12–Q14 `Open` | `RequestKey` là trường bắt buộc trong body (header tuỳ chọn, lệch ⇒ `0315` ở app service); `PendingApproval`/`Unknown` không TTL, CSKH tự huỷ = nợ §15.2 F9; giữ `0301` riêng; Q12–Q14 Closed; đồng bộ §5.2/§7.3/§10/§12 | `PosController.cs:28-30,75-86` · `CheckoutDtos.cs:62-69` · ⬜ kế hoạch (phần COD chưa có; module đã có) |
| D-120 (Q13, lối ra `Unknown`) | §3.2 #17: chờ `ResolveDiscrepancyAsync` "rồi đi #12/#13" — đóng lệch không đổi số hãng nên không có đường ra | §3.2 #17/#18 + A7 + §5.2 + §6.1/§6.2/§9/§10/§12 + `TC-59`: kế toán đóng thủ công `Unknown → Failed`, không sửa `CodAmount`; quyền theo dòng `D-562` | `ShipmentAppService.cs:538-540` (`ResolveDiscrepancyAsync` chỉ đánh dấu lệch) · ⬜ kế hoạch |
| D-561 | Không có bảng câu hỏi kế toán; số đề xuất rải ở §6.3 | §15.1a K1–K13 (giá trị đề xuất "chưa duyệt kế toán" ghi ở §6.3), trả lời một lần ở `T-n` | — (tài liệu) |
| D-562 | A7, §3.2 #18, §6.1, §6.2, §9, §10, `TC-59` (d): quyền đóng `Unknown` = `.Discrepancies.Resolve`, Q15 `Open` | Permission riêng `eCommerce.Shipping.Cod.CloseUnknown` (kế toán · admin tenant), `SHP-003` thành 5 permission mới; Q15 đã chốt | `eCommerceConsts.cs:544` (`DiscrepanciesResolve` giữ nghĩa `SHP-002`) · ⬜ kế hoạch (hằng `CodCloseUnknown` chưa có) |
| D-82 | §8.2: Q5 "vẫn Mở" | §8.2 + BR-015 + `TC-42`: khoá không tiền tố `ecommerce:`; Q5 + F3 Closed | `docs/coding-conventions.md:79,83-84` · `eCommerceHttpApiHostModule.cs:249,264` |
| D-109 | §7.3: khoá idempotency không nói `generation` | §7.3: `shipmentId` đã duy nhất theo `Generation`, không thêm vào khoá | kế hoạch (bảng chưa có) |
| Hiện trạng | §5.1/§6.4/§7.1/§7.3/§15.2 F4: outbox + `IIdempotencyGuard` "chưa có"; `Money.Of`/`ToMinorUnits()` (nay `QuyDong()`, Q11 Closed); tên khoá có `ecommerce:`; `MetricsTests` đếm cứng 12; D8 dựa vào `TransactionBehavior = Auto` | Có (outbox, guard); `Money` chỉ `Cua`/`Vnd`/`CompareTo` (Q11); tên khoá không tiền tố; MetricsTests không đếm cứng; D8/BR-018 → `isTransactional: false` + `TC-34`; thêm `TC-33` | `eCommerceDbContext.cs:35,453-454` · `IdempotencyGuard.cs:27` · `Money.cs:36-39` · `InventoryLockKeys.cs:17` · `MetricsTests.cs:64-74` · `eCommerceHttpApiHostModule.cs:103` |
| Hiện trạng (18/12/2026) | Header/§5.1/§11 mục 2–4/§14.4/F1: "module `ShippingHub` chưa tồn tại"; §11 "không backfill"; §6.3 `ReconcilePeriodSeconds`/`StaleRequestMinutes` trong options; fail-closed `0207` | Module đã có ⇒ mở rộng `ConfigureShippingHub()`, không thêm project/`DependsOn`; backfill `ShpCodRecords`; Setting `ShippingHub.Cod.*`; `0101` | `eCommerce.slnx:104-109` · `eCommerceHttpApiHostModule.cs:88-89` · `eCommerceDbContext.cs:532` · `ShippingHubSettingNames.cs:6,21,55` · `ShippingHubErrorCodes.cs:12-13` |
| Nội bộ (v0.9) | Timeout/5xx: §3.2 #10 + §6.2 NÉM `0309` (`409`), §12 trả `200` + `status=Unknown` | Một hợp đồng: ghi `Unknown` rồi NÉM `0309` (E10, §12, `TC-19`), cùng khuôn `0311`/`0307`/`0314` | — (kế hoạch) |
| Nội bộ (v0.8) | §3.2: hãng từ chối dứt khoát không có cạnh (dòng kẹt `Requested`, thành `Unknown` giả); E6/§6.2 `0305` cho thiếu quyền | §3.2 #19 `→ Failed` (`TC-61`); thiếu `.Approve` ⇒ `403` ABP, `0305` chỉ sai trạng thái | — (kế hoạch) |
| Nội bộ | §3.2 #11 `Confirmed → Unknown`; E6/§12 ném `0019` (nay `0305`) khi yêu cầu vượt ngưỡng | §3.1, §3.2 #1/#11, §1 E6, §12, §6.2: `Unknown` chỉ từ `Requested`/`OtpSent`; `0305` chỉ ở `ApproveAsync`/`RejectAdjustmentAsync` | — |
| D-596…D-608, D-624, D-625 | §15.1a K1–K13 "chưa duyệt kế toán"; §3.2 #1 không có nhánh về `0`; F9 không có SLA; không chặn yêu cầu đổi số không đổi | Giá trị go-live ở §6.3 + cột trả lời §15.1a; §3.2 #1/BR-007/`TC-43` (d) theo `D-599`, về `0` không miễn trần `0304` + `TC-43` (e) theo `D-624`; số không đổi ⇒ `0308` ở bước 3 (E18, `TC-62` (b)–(d)) theo `D-625`; F9 theo `D-606`; §15.3 #6 + §14.3 theo `D-608` | ⬜ kế hoạch (đồ thị 22/12/2026: 0 ký hiệu `CodAdjustment`/`RequireDistinctApprover`/`ApprovalThresholdAmount`) · `D-625` dựa `IdempotencyGuard.cs:107-112` (`TraVeKetQuaCu` trả trước khi chạy `xuLy`), `:154-165` (lỗi trong `xuLy` ⇒ `ThatBai` rồi ném lại) |
| D-626…D-630 (+ arch S1–S11) | §7.1 Sales "BA `SAL-003` gán mã"; §7.2/§3.3 handler `CodLineMatchedEto` không nói WP; ETO COD không phân loại; không quét bù `ShpCodRecords`; không nói adapter mô phỏng | `D-626` lát `W28-2f` + CR `SAL-003` §7.5 (`0013`); `D-627` nhãn WP-29; `D-628` thông báo + trường bao; `D-629` quét bù + `TC-60` (f); `D-630` §6.3/§10 | `OrderErrorCodes.cs:18-62` (dải `0001`–`0012`, kế tiếp `0013`) · `Order.cs:300-305` (`DatVanChuyen` âm ⇒ `0011`) · phần COD ⬜ kế hoạch |
| D-600/D-624/D-625 (thứ tự kiểm, DOCREV #21) | §1 bước 2: trạng thái vận đơn, trần, ngưỡng kiểm **trước** tra phát lại ⇒ POST lặp nhận `0304`/`0302` giả | §1 bước 3 (a)–(d) sau tra `IdempotencyKey`; E3/E4/E18, §3.2 #1, §4.1, §12, `TC-58` (c)(d) | `IdempotencyGuard.cs:107-112` (phát lại trước `xuLy`) · phần COD ⬜ kế hoạch |
| Không lệch | D-06, D-07, D-18/D-42, D-27, D-31 | Không liên quan (không có variant, POS, tồn kho, số lượng) | — |

## Trạng thái triển khai

Mục này chỉ ghi hiện trạng code, **không** đổi yêu cầu đã ký ở trên. Nhãn "⬜ kế hoạch" của phần COD ở các mục trên viết trước khi có code; hiện trạng đọc ở đây.

**WP-28, phần BE — đã có code** (nhánh `feat/gd3-wp28-cod`, các lát `W28-2a`…`W28-2f`, tới 23/12/2026; chi tiết lát ở [`SHP-003-arch.md`](SHP-003-arch.md) §6): schema; yêu cầu, duyệt, xác thực, đóng tay đổi COD; sổ `ShpCodRecords`; đối soát + 2 job; `ICodLedgerReader`; handler Sales của `CodAdjustmentConfirmedEto` (`OrderCodAdjustmentHandler` → `Order.CapNhatCodTheoVanDon`, `eCommerce:Order:0013` ⇒ `409`).

**Chưa làm / còn nợ** (🔴 = chặn phát hành; ✅ = đã trả, giữ dòng để số thứ tự không đổi):

| # | Nợ | Chủ · mốc |
|---|---|---|
| 1 | 🔴 `D-640` (đề xuất): handler Sales gặp lỗi tất định (`eCommerce:Order:0011`/`0012`/`0013`, xung đột payload) hiện NÉM đúng `TC-36`, nhưng với `InboxProcessorFailurePolicy.Retry` sự kiện đó đứng đầu inbox và **chặn mọi sự kiện sau nó**, không tự vào DLQ (`be` đo 23/12/2026 trên PostgreSQL). Vì vậy "sai thứ tự tự lành khi inbox thử lại" (`TC-36` (b), `sal-003` §7.5) **không đúng** trên đường inbox thật: B tới trước A thì A không được chạy | người ký · trước phát hành |
| 2 | 🔴 `D-639` (2): mọi handler khác ném lỗi tất định cũng chặn inbox như dòng 1, gồm handler tạo dòng sổ `ShipmentCodRecordCreatedHandler`; wrapper DLQ của `XC-002` D5 chưa có code | ARCH + BA `XC-002` · trước phát hành |
| 3 | 🔴 `D-641` (đề xuất): đối soát đọc thấy số cũ là đóng `Unknown → Failed` ngay (đúng §3.2 #13); hãng áp lệnh trễ thì kết luận sai | người ký · trước phát hành |
| 4 | 🔴 `D-642` (đề xuất): tạo lại vận đơn (`Generation + 1`) khi yêu cầu đổi COD của vận đơn trước còn mở, hoặc đơn chưa nhận số mới ⇒ vận đơn mới mang COD cũ. Phát hiện từ đọc code, chưa có ca tái hiện | người ký · trước phát hành |
| 5 | 🔴 `D-638` (đề xuất): lượt xác thực OTP đã mở mà chưa có kết quả hiện vẫn đóng `OtpExpired` | người ký · trước phát hành |
| 6 | Chưa có adapter COD của hãng thật ⇒ mọi yêu cầu đổi COD trả `0101` (Q1/Q2, `D-630`). **Cấm** bật adapter khi `D-638`, `D-640`, `D-641`, `D-642` chưa có kết luận của người (`D-637`, `D-639` (1), `D-642` (5)) | người (R3-1, R3-2) |
| 7 | `D-639` (7), P3: mỗi nhịp `CodReconcileJob` xử lý tối đa 100 yêu cầu `Unknown` mỗi tenant × hãng, mới trước ⇒ yêu cầu cũ có thể không tới lượt. Lối thoát hiện có: đối soát tay từng vận đơn | `be` · trước khi bật adapter |
| 8 | 🔴 `IIdempotencyGuard` không gán tenant cho bản ghi (module `Messaging`): guard của yêu cầu và xác thực đổi COD còn dính, ở tenant khác host gọi lần hai cùng khoá ném `23505`. Handler Sales, handler tạo dòng sổ và hai job COD né bằng cách chạy guard ở ngữ cảnh host | người · trước khi chạy nhiều tenant |
| 9 | Đường bắt kịp cho Sales khi mất ETO (`D-626` (4)) | BA `SAL-003` + ARCH · trước phát hành |
| 10 | `Order.CodAmount` chưa có đường ghi lần đầu trong code sản phẩm: `DatVanChuyen` có 0 bên gọi, `CapNhatCodTheoVanDon` từ chối đơn chưa có COD (`0013`). `DatVanChuyen` vẫn ghi đè tự do (`sal-003` §7.5 N1, `D-117`) | BA `SAL-003` |
| 11 | `CodLineMatchedEto` ⇒ `Collected`: `TC-63` (b) và đường ETO, `TC-64` (c)(d), `TC-21` (c)(d) (`D-627`). Tới lúc đó không dòng nào đạt `Collected` | WP-29 |
| 12 | P3 (QA) cho bên gọi `ICodLedgerReader.GetConfirmedDeliveredPageAsync`: con trỏ trang theo `(ConfirmedAtUtc, ShipmentId)` ⇒ vận đơn commit muộn, có `ConfirmedAtUtc` nhỏ hơn con trỏ, bị sót trong lượt đọc đó | WP-29 |
| 13 | P3 (QA) cho bên gọi `ICodLedgerReader.GetByTrackingCodesAsync`: vận đơn chưa có dòng `ShpCodRecords` bị bỏ khỏi kết quả ⇒ bên gọi không phân biệt được với "mã không có trong hệ thống"; quét bù tạo dòng ở nhịp sau | WP-29 |
| 14 | `TC-21` (a)(b), phần "có `Discrepancy`" và "`0310` nếu cố chuyển", chưa phủ (`SHP-003-AQ7`, arch §9.2) | người |
| 15 | Chữ §3.2 #10, #17 (b) và §13 (hàng "Đổi COD đã xác nhận") chưa khớp cách code đang làm theo `D-639` (3)(5)(6); gom vào cùng lần ký với `D-638`/`D-640`/`D-641` (`D-639` (8)) | BA + người ký |
| 16 | ✅ FE Web Admin (`W28-3`) đã qua QA và REV ở `W28-4` ([testplan](../../tests/SHP-003-testplan.md), [review](../../reviews/SHP-003-review.md): P1 = 0, P2 = 0) — khối "Tiền thu hộ" ở `/{business}/order/manage/{id}?tab=shipment` (`apps/admin-web/components/shipping/CodPanel.tsx`, `CodView.tsx`, `CodActions.tsx`) và màn `/{business}/shipping/discrepancies` (`DiscrepancyTable.tsx`). ✅ Runbook: [`SHP-003-deploy.md`](../../ops/SHP-003-deploy.md) §7. 🔶 Còn: Playwright nguyên bộ, ảnh chuẩn, axe và `pnpm build` trên Linux chưa có số đo; các P3 còn mở theo dõi ở bảng của review | G6 · `W28-5`; P3 theo review |
| 17 | §10 "Danh sách vận đơn → cột COD" chưa làm: Web Admin chưa có màn danh sách vận đơn (`D-537`) | `WEB-001` |
| 18 | `D-643` (3): DTO thiếu trường cho §10, gom **một** CR ký cùng lần với `D-638`/`D-640`/`D-641`/`D-642`. `ShipmentCodDto`: `CodChangeConfigured`, `ApprovalThresholdAmount`, `RequireDistinctApprover`; `DiscrepancyDto` (`SHP-002`): `OrderId`, `ProviderTrackingCode`. Tới lúc đó FE chỉ biết hãng chưa cấu hình sau khi nhận `0101`, cảnh báo ngưỡng viết chung, tự duyệt do server chặn bằng `0302` | BA + người ký, rồi `be` · trước khi bật adapter |
| 19 | Ô OTP ở FE chỉ nhận đúng 6 chữ số theo §10 (`apps/admin-web/lib/cod.ts:120`), server nhận tới 32 ký tự (`ShippingHubConsts.cs:54`). Hãng dùng OTP dạng khác thì người dùng không gửi được từ màn này; độ dài OTP của hãng chưa xác minh | `fe` · trước khi bật adapter |
| 20 | Ghi chú cuối §10 viết "`Collected` = hãng báo đã thu", trái §3.3 (chỉ khi dòng `REC-003` khớp và vận đơn đã giao, đã xác nhận). Nhãn FE theo §3.3; chữ §10 cần sửa, gom vào cùng lần ký ở dòng 15 | BA + người ký |
| 21 | ✅ Test tương tác FE đã có (`W28-4`, `apps/admin-web/e2e/tests/11-cod-thu-ho.spec.ts`, 10 ca, API giả): chống bấm lặp, giữ `RequestKey` khi gửi lại từ form, chặn sao chép OTP, xoá OTP sau khi gửi, tự mở hộp OTP. Chưa có ca: chống bấm lặp ở hộp "đánh dấu đã xử lý" của màn lệch (không đổi tiền; testplan §5) | — |
| 22 | Sản phẩm chưa có đường ghi Setting `ShippingHub.Cod.*` theo tenant. Setting khai phạm vi tenant (`ShippingHubSettingDefinitionProvider.cs:15-21`, `:46-52`), nhưng nơi duy nhất trong code ghi Setting là `ChinhSachHanMucAppService`, chỉ ghi khoá của mình ở mức toàn hệ thống (`SetGlobalAsync`); route Setting của ABP chỉ có `emailing` và `timezone` (chú thích `ChinhSachHanMucAppService.cs:31-33`). Vì vậy chưa đặt được giá trị go-live §6.3 cho từng tenant: ngưỡng hoặc trần trống ⇒ mọi lần đổi chờ duyệt; TTL hoặc số lần OTP trống ⇒ hãng cần OTP trả `0101`. Không sửa tay `AbpSettings` ([`SHP-003-deploy.md`](../../ops/SHP-003-deploy.md) §3.2) | `be` · trước go-live |

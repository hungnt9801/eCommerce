# Triển khai `SHP-003` — COD thu hộ, đổi COD, đối soát COD (module `ShippingHub`: 2 bảng mới + 1 cột, 8 endpoint, 2 worker sau cờ)

> Viết ở phiên `N293`, cập nhật kết quả G6 ở phiên `N295` (hàng `W28-5`, F6) · nhánh `feat/gd3-wp28-cod` → `tich-hop/gd3-3` · 23/12/2026.
> Thiết kế: `docs/features/shipping/SHP-003-arch.md` · hợp đồng: `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` (mục "Trạng thái triển khai") ·
> review: `docs/reviews/SHP-003-review.md` · testplan: `docs/tests/SHP-003-testplan.md` · bàn giao: `docs/nhanh/handover-n292.md`, `docs/nhanh/handover-n294.md`.

⛔ **Cấm bật adapter COD thật** khi `D-638`, `D-640`, `D-641`, `D-642` chưa có kết luận của người. Hiện **chưa có adapter hãng nào** (0 đăng ký `ICodProviderClient`, `D-630`)
⇒ mọi yêu cầu đổi COD trả `eCommerce:Shipping:0101`. Chưa có cổng máy giữ điều cấm này. **Phát hành** còn bị chặn bởi các mục ở §2.

## 1. Phạm vi

- Nhánh: `feat/gd3-wp28-cod`, head đã đo G6 `e523174064e3`, 48 commit trên `origin/tich-hop/gd3-3` (`15434a72`).
  `git diff --shortstat origin/tich-hop/gd3-3...e523174064e3`: 171 tệp, +34799/−393 (phần lớn là `.Designer.cs`/snapshot, hợp đồng sinh, test).
  Commit sau head này trước khi FF chỉ được là `docs/**` và `agents/state/**`.
- Ngoài `ShippingHub`: `modules/Sales` (handler `CodAdjustmentConfirmedEto` ⇒ `Order.CapNhatCodTheoVanDon`, mã `eCommerce:Order:0013`), `shared/eCommerce.Kernel` (6 metric),
  `src/` (quyền, map mã lỗi, controller, `DbContext`, migration), `apps/admin-web`, `packages/api-client`, `test/`, `docs/`, `agents/state/`.
- Công cụ, không vào sản phẩm: `.claude/agents/` (12 tệp định nghĩa vai) và 3 script: `tools/agents/chay-tu-dong.ps1` (trình chạy chuỗi), `tools/test-cong-kiem.ps1` (bộ test cổng),
  `tools/kiem-hieu-nang-datatable.ps1` (`D-648`: in tình trạng máy, dừng `VBCSCompiler` trước khi đo bước 16; ngưỡng, số lượt, luật 2/3 giữ nguyên).
  `D-649` chỉ sửa spec E2E `TC-23` của `WEB-001` (trong `apps/admin-web`).
- Không đổi `.github/**`, compose, Dockerfile, `Directory.Packages.props`, `pnpm-lock.yaml`, `eCommerce.slnx`, `appsettings*.json`.

### 1.1. Hợp đồng API (`packages/api-client/openapi.v1.json` + `schema.d.ts` **đã đổi**)

Chỉ thêm: `/api/v1/shipping` 17 → **24 path** (toàn `v1` 115 → 122), 8 thao tác mới; `ShipmentDiscrepancyKind` thêm giá trị `6`, `7`. `[Authorize]` cấp class và từng action.

| Route (tiền tố `/api/v1/shipping`) | Quyền `eCommerce.Shipping.Cod.*` |
|---|---|
| `GET shipments/{id}/cod` · `GET shipments/{id}/cod-adjustments` | `View` |
| `POST shipments/{id}/cod-adjustments` · `POST cod-adjustments/{adjustmentId}/verify` | `Adjust` |
| `POST cod-adjustments/{adjustmentId}/approve` · `.../reject` | `Approve` |
| `POST cod-adjustments/{adjustmentId}/close-unknown` | `CloseUnknown` |
| `POST shipments/{id}/cod-reconcile` | `Reconcile` |

Mã lỗi mới: `eCommerce:Shipping:0301`…`0315` và `eCommerce:Order:0013`, đều được map HTTP ở `eCommerceHttpApiHostModule.cs` (thiếu map thì ABP trả `403` giả).

### 1.2. Migration `20261222161346_Added_ShippingHub_Cod` — **CHƯA áp trên DB dev**

EF sinh, **expand-only** (không xoá/đổi kiểu cột nào):

| Đối tượng | Nội dung |
|---|---|
| `ShpShipments` (đã có dữ liệu) | +1 cột `CodLastConfirmedAtUtc` (nullable) · +1 index partial `IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered` |
| `ShpCodAdjustments` (mới) | 3 unique `NULLS NOT DISTINCT` (1 partial `Status IN (0,1,2,3,6)`) · 2 index · 6 CHECK |
| `ShpCodRecords` (mới) | 1 unique `NULLS NOT DISTINCT` · 1 index partial · 4 CHECK |
| Backfill trong `Up()` | một dòng `ShpCodRecords` cho mỗi `ShpShipments` có `ProviderTrackingCode` (`Cancelled`/`Returned` ⇒ `Cancelled`, còn lại `Pending`), `ON CONFLICT DO NOTHING` |

Tổng unique `NULLS NOT DISTINCT` toàn schema (`PostgreSqlSchemaTests`): **139 → 143**. Áp bằng `DbMigrator` binary mới; **cấm** `dotnet ef database update`;
**`pg_dump` trước** trên mọi DB có dữ liệu (§4). Migration đã merge thì không sửa.

Hai lưu ý khi áp (suy từ code và hành vi khoá của PostgreSQL, **chưa đo** thời gian):

- `AddColumn` và `CreateIndex` (không `CONCURRENTLY`) khoá `ShpShipments` tới khi migration commit ⇒ áp trong cửa sổ bảo trì.
- **Dừng mọi instance Host cũ trước khi áp.** Vận đơn được cấp mã hãng sau backfill mà do Host cũ xử lý sẽ thiếu dòng sổ; quét bù chỉ chạy khi cờ worker bật.

## 2. Điều kiện chặn phát hành (ghi lại, `ops` không tự giải quyết)

| # | Điểm chặn | Trạng thái | Chủ · mốc |
|---|---|---|---|
| C1 | `D-638`: lượt xác thực OTP đã mở mà chưa có kết quả vẫn đóng `OtpExpired` (tiến trình chết hoặc mất DB). `D-645` **không** phủ trường hợp này | `ĐỀ XUẤT`, chưa ký | người · trước phát hành |
| C2 | `D-640`: handler Sales gặp lỗi tất định (`Order:0011`/`0012`/`0013`, xung đột payload) thì NÉM; với `InboxProcessorFailurePolicy.Retry` sự kiện đó **đứng cả inbox**, không tự vào DLQ | `ĐỀ XUẤT`, chưa ký | người · trước phát hành |
| C3 | `D-641`: đối soát đọc thấy số cũ là đóng `Unknown → Failed` ngay; hãng áp lệnh trễ thì kết luận sai | `ĐỀ XUẤT`, chưa ký | người · trước phát hành |
| C4 | `D-642`: tạo lại vận đơn (`Generation + 1`) khi vận đơn trước còn yêu cầu đổi COD mở, hoặc đơn chưa nhận số mới ⇒ vận đơn mới mang COD cũ (đọc code, chưa có ca tái hiện) | `ĐỀ XUẤT`, chưa ký | người · trước adapter thật |
| C5 | `IdempotencyGuard` (module `Messaging`) không gán tenant cho bản ghi: guard của yêu cầu và `verify` đổi COD ở tenant khác host, gọi lần hai cùng khoá ném `23505` | chưa sửa; nơi khác né bằng ngữ cảnh host | người · trước nhiều tenant |
| C6 | `D-639` (2): mọi handler khác ném lỗi tất định cũng đứng inbox, **gồm `ShipmentCodRecordCreatedHandler` chạy với mọi vận đơn, không cần adapter, không nằm sau cờ nào**. Wrapper DLQ của `XC-002` D5 chưa có code | chưa sửa | ARCH + BA `XC-002` · trước phát hành |
| C7 | Chưa có adapter COD hãng thật (Q1/Q2: tài liệu và sandbox hãng); E2E đổi COD + OTP chờ sandbox GHN (R3-2) | chờ người | người |
| C8 | Kế toán duyệt lô M4 `D-562`…`D-590` và tenant go-live đặt đủ Setting §3.2 (SRS §6.3) | chờ người | người / kế toán |
| C9 | `D-626` (4): chưa có đường bắt kịp cho Sales khi mất ETO | chưa làm | BA `SAL-003` + ARCH |
| C10 | Câu liệt kê của `CodReconcileJob` chưa `EXPLAIN`; job chạy cả khi chưa có adapter (review b#2) | chưa đo | `be` + `qa` |
| C11 | Quyết định `TẠM CHỐT` (`D-635`, `D-636`, `D-637`, `D-639`, `D-645`, `D-646`) chờ xem lại; merge `main` chỉ khi có biên bản **người ký** | chờ người | người |

Trước khi bật adapter còn các P3 ở `docs/reviews/SHP-003-review.md`: a#2 (kẹt `Requested` khi ghi `OtpSent` lỗi), a#3 (lúc duyệt không so lại trần hãng), b#3 (dòng lệch cũ còn mở che số lần sau),
c#3–c#5, c#8 và #1 vòng 2 (câu lỗi `0308` ở hộp duyệt). Trước phát hành: c#6. Còn mở của `qa` ở `W28-5`: c#7. Thêm `D-639` (7): trần 100 yêu cầu `Unknown` mỗi nhịp.

## 3. Cấu hình

**Không có biến môi trường bắt buộc mới.** Không secret mới.

### 3.1. Cờ worker `ShippingHub:Workers:Enabled` (`ShippingHub__Workers__Enabled`)

Mặc định **`false`** (`appsettings.Development.json` đặt `true`). Giữ `false` ở production theo `D-534`. Đọc một lần lúc khởi động ⇒ đổi phải **khởi động lại Host**.
Đây là **cùng một cờ** với ba worker của `SHP-001`/`SHP-002`; bật cho COD là bật cả các worker đó (đọc `docs/ops/SHP-002-deploy.md` §2.1 trước).

| Worker COD | Việc | Chu kỳ |
|---|---|---|
| `CodReconcileWorker` → `CodReconcileJob` | đối soát yêu cầu `Unknown` với hãng; quét bù dòng sổ (đã khớp, thiếu dòng, vận đơn huỷ/hoàn); ghi gauge `shipping_cod_pending_amount` | `ShippingHub.Cod.ReconcilePeriodSeconds` |
| `CodStaleRequestWorker` → `CodStaleRequestJob` | `Requested` treo ⇒ `Unknown` + dòng lệch; OTP quá hạn ⇒ `OtpExpired`; 0 lời gọi hãng | cùng Setting trên |

**Không** nằm sau cờ: 8 endpoint, handler `ShipmentCreatedEto` / `ShipmentDeliveredEto` (sổ COD), handler Sales `CodAdjustmentConfirmedEto`. Cờ tắt ⇒ không đối soát tự động,
không đóng yêu cầu treo, không quét bù; đối soát tay vẫn chạy.

### 3.2. ABP Setting (`ShippingHubSettingNames.cs`; 0 migration, **không seed**)

| Tên | Mặc định code | Trống / tắt nghĩa là | Giá trị go-live người đã chốt |
|---|---|---|---|
| `ShippingHub.Cod.ApprovalThresholdAmount` | trống | mọi lần đổi vào `PendingApproval` | `2000000` (`D-597`) |
| `ShippingHub.Cod.MaxAdjustmentsPerShipmentPerDay` | trống | không so trần, mọi lần đổi vào `PendingApproval` | `3` (`D-600`) |
| `ShippingHub.Cod.RequireDistinctApprover` | `false` | được tự duyệt | `true` khi tenant có ≥ 2 người giữ `.Approve` (`D-601`) |
| `ShippingHub.Cod.OtpTtlSeconds` | trống | hãng cần OTP ⇒ `0101` | `300` (`D-602`, chưa xác minh với hãng) |
| `ShippingHub.Cod.OtpMaxAttempts` | trống | hãng cần OTP ⇒ `0101` | `5` (`D-603`, chưa xác minh) |
| `ShippingHub.Cod.StaleRequestMinutes` | `15` | — | `15` (`D-604`) |
| `ShippingHub.Cod.ReconcilePeriodSeconds` | `900` | — | `900` (`D-605`) |

- Số phải viết liền (`2000000`); `2.000.000`, `2,000,000` hay giá trị sai kiểu ⇒ `0101`.
- ⚠️ **Chưa có đường ghi theo tenant trong sản phẩm.** API `setting-management` của ABP chỉ phơi `emailing` và `timezone` (chú thích đo thật ở `ChinhSachHanMucAppService.cs`),
  và không app service nào ghi `ShippingHub.Cod.*`. Cấu hình toàn hệ thống được qua khoá `Settings:<tên>` (provider `Configuration`, **chưa đo** trên môi trường triển khai).
  Giá trị riêng từng tenant cần việc code (`be`) trước go-live; **không** sửa tay `AbpSettings`.

### 3.3. Cấu hình hãng `ShippingHub:Providers:{hãng}:Cod:*`

`Enabled`, `RequiresOtpToChangeCod`, `MaxCodAmount`, `CodChangeApiPath`, `CodReadApiPath`. Mặc định là "chưa cấu hình" ⇒ `0101`. **Không điền** khi chưa có tài liệu hãng (Q1/Q2),
không commit. Điền đủ mà không có client đăng ký trong code thì vẫn `0101`. `AllowSimulation` của `SHP-001` **không** áp cho COD.

### 3.4. Quyền cần cấp

5 quyền mới: `eCommerce.Shipping.Cod.View`, `.Adjust`, `.Approve`, `.Reconcile`, `.CloseUnknown`. `DbMigrator` cấp cho role `admin` trong lượt seed (tenant khác host **chưa kiểm**).
Vai còn lại do người quản trị gán: `.Approve` cho admin tenant hoặc quản lý CSKH/kế toán trưởng; `.Reconcile` cho CSKH trưởng, kế toán; `.CloseUnknown` cho kế toán.
Màn `shipping/discrepancies` cần thêm `eCommerce.Shipping.Discrepancies.View` / `.Resolve` (đã có từ `SHP-002`).

## 4. Thứ tự triển khai

1. Chỉ lên môi trường có dữ liệu khách thật khi §2 đã có quyết định của người và có biên bản ký merge `main`.
2. Dừng mọi instance Host cũ (§1.2).
3. Backup: `pg_dump -Fc` ra tệp ngoài repo (ví dụ dưới `artifacts/pg-dump/`, đã `.gitignore`), ghi đường dẫn + kích thước vào biên bản. Mật khẩu qua `PGPASSWORD`/`.pgpass`.
4. `dotnet build eCommerce.slnx --no-incremental` (kỳ vọng 0 error, 8 warning như mốc).
5. `dotnet run --project src/eCommerce.DbMigrator` (môi trường không phải `Development`).
6. Kiểm DB thật, không tin `exit=0`:

   ```sql
   SELECT "MigrationId" FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '%Added_ShippingHub_Cod';           -- 1 dòng
   SELECT c.relname, i.indisunique, i.indnullsnotdistinct FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
   WHERE c.relname LIKE 'UX\_ShpCod%' ORDER BY 1;                                                                  -- 4 dòng, cả hai cột = t
   SELECT count(*) FROM pg_constraint WHERE contype = 'c'
   AND conrelid IN ('"ShpCodAdjustments"'::regclass, '"ShpCodRecords"'::regclass);                                 -- 10
   SELECT (SELECT count(*) FROM "ShpShipments" WHERE "ProviderTrackingCode" IS NOT NULL) AS co_ma,
          (SELECT count(*) FROM "ShpCodRecords") AS dong_so;                                                       -- bằng nhau
   ```

7. Khởi động Host mới (BE trước), rồi mới triển khai `apps/admin-web` (FE gọi route mới). Cờ worker giữ `false` trừ khi người quyết bật.
8. Cấp quyền (§3.4) và kiểm sau triển khai (§6).

## 5. Đường lùi

### 5.1. Lùi từng phần, không đổi schema (dùng trước)

| Sự cố | Cách lùi | Lưu ý |
|---|---|---|
| Đổi COD ở một hãng sai | `ShippingHub:Providers:{hãng}:Cod:Enabled = false`, khởi động lại Host | yêu cầu mới, `verify`, `approve` ⇒ `0101`; `reject` vẫn chạy; đối soát trả `NotReadable`, giữ `Unknown`. ⚠️ `close-unknown` lúc này đóng `Failed` mà **không đọc được số hãng** ⇒ đối chiếu cổng hãng trước |
| Job COD chạy sai / quá tải | `ShippingHub__Workers__Enabled=false`, khởi động lại Host | tắt cả worker `SHP-001`/`SHP-002`. Giảm tải không cần restart: tăng `ShippingHub.Cod.ReconcilePeriodSeconds` qua nguồn Setting đang dùng |
| Người dùng thao tác sai | thu quyền `Shipping.Cod.*` khỏi vai | 0 code, 0 migration |
| Muốn mọi lần đổi phải duyệt | để trống `ShippingHub.Cod.ApprovalThresholdAmount` | đúng mặc định code |

### 5.2. Revert code

Thứ tự: FE (`apps/admin-web`, `packages/api-client`) → controller → app service, job, handler (`ShippingHub.Application`, `Sales`). **Giữ** entity, mapping EF, `Migrations/**` và
snapshot: DB đã áp thì không gỡ migration; gỡ mapping mà giữ snapshot làm model lệch snapshot và EF có thể từ chối migrate (**chưa đo**). Không có lượt revert nào được diễn tập.

- Code cũ chạy được trên schema mới (cột nullable, bảng mới không ai đọc).
- Trong lúc revert, vận đơn mới không có dòng sổ. Triển khai lại thì quét bù tạo nốt **khi cờ worker bật** (tối đa 100 mỗi tenant × hãng mỗi nhịp).
- Gỡ handler khi inbox/outbox còn sự kiện COD chưa xử lý: hành vi **chưa kiểm** ⇒ chờ inbox cạn (câu SQL ở §7.1) trước khi revert.
- Lỗi chỉ ở `ShipmentCodRecordCreatedHandler` (C6) **không có cờ tắt**: phải sửa hoặc revert code.

### 5.3. Lùi migration

- **Chưa có nghiệp vụ COD** (`ShpCodAdjustments` 0 dòng): `Down()` do `be`/người chạy (xoá 2 bảng, index, cột; dòng backfill dựng lại được khi chạy lại `Up()`), hoặc `pg_restore` từ dump
  ở §4 bước 3 (mất mọi ghi sau thời điểm dump).
- **Đã có dữ liệu:** **không** `Down`/`DROP`. Giữ schema, tắt hành vi theo §5.1/§5.2. Muốn bỏ bảng thì cần xử lý hết dòng lệch mở, xuất dữ liệu, `D-xx` + người duyệt, migration mới.

### 5.4. Phần **KHÔNG lùi được**

| Đã xảy ra | Vì sao không lùi |
|---|---|
| Hãng đã nhận lệnh đổi COD | số mới nằm ở hãng; tắt cờ, revert code hay khôi phục DB **không** đổi lại. Muốn về số cũ phải tạo yêu cầu đổi mới (tính vào trần ngày) hoặc xử lý trực tiếp với hãng |
| Yêu cầu đã `Confirmed` / `Failed` / `Rejected` / `OtpExpired` | trạng thái hấp thụ, không chuyển tiếp |
| `ShpShipments.CodAmount`, `Order.CodAmount` đã đổi | revert code giữ nguyên số mới (đúng với số hãng đang giữ); không sửa tay |
| Sự kiện COD đã được consumer xử lý, OTP hãng đã gửi | không thu hồi |
| Khôi phục `pg_dump` sau khi đã gọi hãng | DB quay về số cũ trong khi hãng giữ số mới ⇒ lệch tiền im lặng. Trước khi restore: xuất `ShpCodAdjustments` để đối chiếu lại từng vận đơn |

## 6. Kiểm sau triển khai

| Kiểm | Kỳ vọng |
|---|---|
| `GET /health-status` (Host) · `GET /api/health` (BFF) | `200` |
| 8 route §1.1 không token / token thiếu quyền | `401` / `403` (đã khoá bằng integration test; **chưa** probe trên môi trường triển khai) |
| `POST shipments/{id}/cod-adjustments` cho vận đơn có mã hãng, đúng quyền | `400` `eCommerce:Shipping:0101`; `ShpCodAdjustments` vẫn 0 dòng |
| Log khởi động khi cờ `false` | có "worker ShippingHub TẮT (… không đối soát (gồm COD) …)" |
| Tạo một vận đơn mới | có đúng một dòng `ShpCodRecords`; inbox không còn sự kiện tồn |
| `ShpCodAdjustments` · dòng lệch `Kind` 6/7 | 0 · 0 |
| Web Admin: tab "Vận đơn" của đơn, menu lệch tiền COD | khối "Tiền thu hộ" hiện; sau khi nhận `0101` thì ẩn nút đổi và hiện hướng dẫn |

## 7. Runbook

### 7.1. `messaging_inbox_failed_total` tăng sau khi tạo vận đơn (nợ `handover-n292` §5 #3)

**Bình thường:** hai luồng cùng chèn dòng sổ COD của một vận đơn; luồng thua ném lỗi trùng index, `IdempotencyGuard` đã đếm vào metric (nhãn `module="messaging"`, `reason` = tên kiểu ngoại lệ),
rồi `RetryOnInsertRaceAsync` chạy lại và thành công. Dấu hiệu: **+1 lẻ tẻ**, không lặp; log "Dòng COD vừa được luồng khác chèn, chạy lại ở UoW mới." chỉ ở mức `Debug`.
Hiện không cảnh báo nào trong repo dùng metric này; đặt ngưỡng thì đặt theo tốc độ tăng liên tục, không theo `> 0`.

**Không bình thường:** counter tăng đều, hoặc sự kiện cũ nhất không được xử lý. Kiểm (chỉ đọc):

```sql
SELECT "EventName", "CreationTime", "RetryCount", "NextRetryTime" FROM "AbpEventInbox"
WHERE "HandledTime" IS NULL ORDER BY "CreationTime" LIMIT 10;                 -- cùng một sự kiện đứng đầu, RetryCount tăng = inbox đứng
SELECT s."Id", s."TenantId" FROM "ShpShipments" s WHERE s."ProviderTrackingCode" IS NOT NULL
AND NOT EXISTS (SELECT 1 FROM "ShpCodRecords" r WHERE r."ShipmentId" = s."Id") LIMIT 20;  -- kỳ vọng 0 dòng
```

Inbox đứng ⇒ là C2/C6: gọi `be`. **Không** xoá hay đánh dấu dòng inbox bằng tay khi chưa có người duyệt (mất sự kiện).

### 7.2. Đọc yêu cầu `Unknown` và dòng lệch

`Unknown` (`Status = 6`) = **chưa biết hãng đã áp số mới hay chưa**. Trong lúc đó `CodAmount` của ta giữ số cũ và vận đơn không nhận yêu cầu mới.

```sql
SELECT a."Id", a."TenantId", a."ShipmentId", s."ProviderCode", s."ProviderTrackingCode", a."OldCodAmount", a."NewCodAmount",
       a."FailureCode", a."RequestedAtUtc", a."CorrelationId"
FROM "ShpCodAdjustments" a JOIN "ShpShipments" s ON s."Id" = a."ShipmentId"
WHERE a."Status" = 6 ORDER BY a."RequestedAtUtc";

SELECT "ShipmentId", "Kind", "ExpectedAmount", "ActualAmount", "Currency", "RunId", "DetectedAtUtc", "LastSeenAtUtc"
FROM "ShpDiscrepancies" WHERE "ResolvedAtUtc" IS NULL AND "Kind" IN (3, 6, 7) ORDER BY "DetectedAtUtc";
```

| `Kind` | Nghĩa |
|---|---|
| `7` `CodAdjustUnknown` | timeout/5xx/quota/không gửi được OTP, ghi kết quả lỗi, hoặc `Requested` treo quá hạn |
| `6` `CodAdjustNotApplied` | hãng trả thành công nhưng đọc lại không thấy số mới |
| `3` `AmountMismatch` | hãng giữ số khác cả cũ lẫn mới, hoặc số trên vận đơn đã đổi giữa chừng |

Màn lệch mặc định lọc **một** loại (review c#8) ⇒ đổi bộ lọc, xem cả ba.

Xử lý:

1. Job đối soát chạy mỗi nhịp **nếu** cờ worker bật. Cần ngay hoặc cờ tắt: `POST shipments/{id}/cod-reconcile`. Kết quả:

   | `Outcome` | Nghĩa |
   |---|---|
   | `0` `NothingToReconcile` | không còn yêu cầu `Unknown` |
   | `1` `Confirmed` | hãng giữ số mới, đã áp |
   | `2` `Failed` | hãng giữ số cũ. ⚠️ Theo C3, có thể quá sớm: kiểm lại trên cổng hãng sau một lúc |
   | `3` `AmountMismatch` | số khác, giữ `Unknown` |
   | `4` `NotReadable` | không đọc được (chưa cấu hình hoặc lỗi hãng); xem log `Warning` `Missing=…` |
   | `5` `LedgerChanged` | hãng giữ số mới nhưng số trên vận đơn đã khác số cũ, giữ `Unknown` |

2. Không tự giải quyết được: kế toán đối chiếu cổng hãng rồi `POST cod-adjustments/{adjustmentId}/close-unknown` (lý do ≥ 10 ký tự). Thao tác này **không sửa** `CodAmount`
   và **không đóng** dòng lệch; đóng dòng lệch riêng ở màn lệch (`Discrepancies.Resolve`), thao tác đó cũng không chuyển yêu cầu. SLA xử lý tay: 1 ngày làm việc (`D-606`).
3. `OtpExpired` mà người dùng đã nhập OTP, hoặc nghi hãng đã áp: kiểm cổng hãng (C1), vì trạng thái này không sinh dòng lệch.
4. Hơn 100 `Unknown` một tenant × hãng: yêu cầu cũ có thể không tới lượt (`D-639` (7)) ⇒ đối soát tay từng vận đơn.

### 7.3. Log, metric, ai gọi

- Log: `[SHP-COD-RECON-LOI]`, `[SHP-COD-STALE-LOI]` (`Error`) · `[SHP-COD-RECON-SKIP]`, `[SHP-COD-STALE-SKIP]` (khoá bận; lặp nhiều nhịp mà không job nào chạy ⇒ kiểm Redis, không `DEL` khoá tay).
- Metric: `shipping_cod_adjust_requested_total`, `…_confirmed_total`, `…_failed_total` (`reason="unknown"` ⇒ phải đối soát), `shipping_cod_amount_mismatch_total`,
  `shipping_cod_collected_amount_total` (đứng ở 0 tới WP-29), gauge `shipping_cod_pending_amount` (chỉ cập nhật khi `CodReconcileJob` chạy).
- Cấu hình, restart, `DbMigrator`, `pg_dump`: **`ops`**. Lỗi trạng thái, đối soát, inbox: **`be`**. Màn hình: **`fe`**. Lệch tiền, đóng tay: **kế toán**. Secret/NCC/production, điểm chặn §2: **người**.

## 8. Cổng

Khi viết và cập nhật tệp này, `ops` chỉ sửa tài liệu, đọc bằng chứng CI và chạy `kiem-link-tai-lieu.ps1`; không chạy build, test, `kiem-tat-ca.ps1`, docker, không dispatch CI.

| Lệnh / kiểm | Kết quả | Nguồn |
|---|---|---|
| `dotnet build` · `dotnet test test/eCommerce.Tests` (baseline `N293`) | 0 error / 8 warning · **5629/5629** | ORCH |
| `pwsh -File tools/kiem-tat-ca.ps1` (G3, tại `a7155006`, worktree sạch) | exit 0, 15 bước; bước ngân sách bundle bỏ qua trên Windows (`D-335`); integration 611 + 317 + 20 = **948**, 0 đỏ; `kiem-db` 25/25; test cổng 91/91 | `handover-n292` §1 |
| Vitest · lint · typecheck · Playwright COD | 396/396 · 0 lỗi · 0 · 10/10 | `handover-n292` §1 |
| Review F5 | `VERDICT: PASS`, P1 = 0, P2 = 0, 14 P3 còn mở | `docs/reviews/SHP-003-review.md` |
| **G6** (CI Linux, `D-447`) | **ĐẠT.** Run `51352179098` (attempt 1, head `e523174064e3`): `cong-15-buoc`, `e2e-playwright`, `openapi-drift` đều success. `Evidence.json`: `verdict` `Passed`, `soBuocDat` 27. | `gh run view 51352179098`; `artifacts/agents/n295-ci/51352179098/` (không commit) |
| G6 · số đo backend | build 0 dòng lỗi · unit 5629/5629 · integration 611 + 317 + 20 = **948**, 0 đỏ, 0 bỏ qua · bất biến DB 25/25 · test cổng 91/91 · `schema.d.ts` không đổi | `gate.log` |
| G6 · số đo FE | ngân sách bundle 9 route đạt · Playwright 43/43 (gồm 10 ca `apps/admin-web/e2e/tests/11-cod-thu-ho.spec.ts`) · `TC-23` lượt 1 và lượt 2 passed · so ảnh 92 passed, 27/27 ảnh chuẩn khớp + 27 ca axe (27 route này **không gồm** màn lệch tiền COD) | `gate.log`, `tools/_tam-kiem/e2e-playwright-run.log` |
| G6 · bước 16 (hiệu năng DataTable) | đạt theo luật 2/3: `patterns-datatable` 3/3; `templates-crud-danhsach` **2/3** (lượt 1 max **28,70 ms** > ngưỡng 25). Flake còn mở (`handover-n294` §5 #1) | `gate.log` bước [16] |
| G6 · Linux: build FE, migration | `pnpm build` success (bước `6b`) · `DbMigrator` success trên **DB trống** của runner (bước `8b`). Backfill không gặp dữ liệu cũ, thời gian khoá không được đo | `.github/workflows/ci.yml`; kết luận bước qua `gh run view` |
| Ba run đỏ trước đó (lịch sử, đều attempt 1; `openapi-drift` + `e2e-playwright` success, `cong-15-buoc` đỏ) | `51314158871` (head `e9642ebc`): `TONG SO BUOC DAT: 27` (so ảnh 92 passed) rồi đỏ ở cổng tham chiếu tài liệu (5 link tới tệp inbox chưa theo dõi, `D-647`).<br>`51322264339` (head `9b85b1ab`): đỏ ở bước [16] (`templates-crud-danhsach--rows-1000` 1/3 lượt đạt, max 28,0 / 22,0 / 25,7 ms) ⇒ `D-648`.<br>`51334345157` (head `85542336`): bước [16] đạt, đỏ ở bước [26] (`TC-23` lượt 1 hết 120 s), bước 27 chưa chạy ⇒ `D-649`: spec chờ đọc phản hồi tối đa 15 s. Chỗ treo mới tái hiện được dạng tương đương trên máy dev, **chưa** chứng minh CI treo đúng ở đó (`docs/tests/WEB-001-testplan.md` §8). | `D-647`…`D-649`, `handover-n294` |
| **Chưa đo** | áp `Added_ShippingHub_Cod` trên DB dev hoặc DB có dữ liệu (kể cả thời gian khoá) · probe trên môi trường triển khai | §1.2, §6 |

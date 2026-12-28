# Triển khai `REP-002` — doanh thu theo mốc giao + lãi gộp (`WP-32`)

> Phiên `N320` (hàng `W32-5`, bước F6 đóng `WP-32`) · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 28/12/2026.
> Nhánh **chưa** vào `tich-hop/gd3-3`, **chưa** vào `main`. Merge `main` cần biên bản người ký, agent không làm.
> Thiết kế: [`REP-002-arch`](../features/reporting/REP-002-arch.md). Đặc tả:
> [`rep-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md). Review:
> [`REP-002-review`](../reviews/REP-002-review.md). Testplan: [`REP-002-testplan`](../tests/REP-002-testplan.md).

> 🚨 **Trước khi triển khai Host ở production: đặt `Reporting__DonHangTheoMocGiao=false`** (§2). Thiếu biến này thì cờ
> **bật**, job chạy ngay khi Host khởi động và đơn không có vận đơn đã đối soát bị rút khỏi doanh thu.

> 🚨 **Hệ quả của cờ tắt:** không chốt được kỳ báo cáo nào, kể cả kỳ chỉ có bán lẻ (`409`
> `eCommerce:Reports:0021`, `D-700`, `D-705`). Báo kế toán trước khi triển khai.

## 1. Phạm vi

- **Module:** `Reporting`, `ShippingHub`; adapter giá vốn ở `Inventory`, `Pricing`; `HttpApi`, Host, `apps/admin-web`.
- **Migration:** 2 tệp, expand-only, không backfill, thư mục `src/eCommerce.EntityFrameworkCore/Migrations/`.

| Thứ tự | Migration | Thay đổi |
|---|---|---|
| 1 | `20261226134601_Added_ShippingHub_ProviderDeliveredAt` | `ShpShipments`: cột `ProviderDeliveredAtUtc` (nullable), index `IX_ShpShipments_TenantId_ConfirmedAt_Delivered` và `IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered`, CHECK `CK_ShpShipments_ProviderDeliveredAt` |
| 2 | `20261227025615_Wp32_BaoCao_LaiGop` | `RptFactSalesLines`: `CostUnitAmount` (nullable), `CostMissing` (`NOT NULL DEFAULT true`), 2 CHECK `CK_RptFactSalesLines_GiaVon_*`. `RptAggDailySales`: 5 cột phí và số đếm (nullable), CHECK `CK_RptAggDailySales_Phi_CungCo` |

- **API mới:** `GET /api/v1/reports/gross-margin` (quyền `eCommerce.Reports` **và** `eCommerce.Reports.GrossMargin`) ·
  `GET /api/v1/reports/data-quality` (quyền `eCommerce.Reports`).
- **Đổi hành vi:** job tổng hợp đọc lại 3 ngày, chạy lần lượt host và từng tenant, nhịp mặc định 5 phút (trước là 15);
  chốt kỳ có ngày cuối là hôm nay hoặc tương lai bị từ chối (`Reports:0002`); DTO báo cáo có `asOfUtc`, `isStale`.
- **FE:** vùng lãi gộp trên trang Báo cáo doanh thu.
- **Không** đổi `eCommerce.slnx`, `Directory.Packages.props`, `pnpm-lock.yaml`, `.github/**`, `docker-compose.yml`.
  **Không** có secret mới.

## 2. Biến môi trường / cấu hình

Section `Reporting` của Host, lớp `modules/Reporting/eCommerce.Reporting.Domain/ReportingOptions.cs`. Đổi giá trị phải
khởi động lại Host.

| Tên (dạng biến môi trường) | Mặc định khi không cấu hình | Production | Ghi chú |
|---|---|---|---|
| `Reporting__DonHangTheoMocGiao` | `true` (**bật**) | **Bắt buộc `false`** | `appsettings.json` của Host **không** có khoá này. Đặt giống nhau ở **mọi** instance, trước lần khởi động đầu của bản mới |
| `Reporting__ChoKhoaGhiGiay` | `30` | không cần | Giây chờ khoá ghi của lượt tổng hợp; `<= 0` ⇒ mặc định |
| `Reporting__ChoKhoaChotGiay` | `2` | không cần | Giây chờ khoá khi chốt, mở kỳ, đối chiếu; hết hạn ⇒ `409`; `<= 0` ⇒ mặc định |
| `Reporting__GioLechUtc` · `Reporting__NguongSapHet` · `Reporting__SoMatHangSapHetToiDa` | `7` · `5` · `20` | như cũ | Xem [`REP-001-deploy`](REP-001-deploy.md) §2 |

**Setting ABP** (không thuộc section `Reporting`; khai ở `ReportingSettingDefinitionProvider.cs`):

| Setting | Mặc định | Phạm vi | Giá trị sai |
|---|---|---|---|
| `Reporting.NhipJobPhut` | `5` (phút) | toàn hệ thống | ngoài `1..1440` ⇒ `5`; áp dụng từ nhịp sau |
| `Reporting.LookbackNgay` | `3` (ngày) | hệ thống hoặc tenant | ngoài `1..366` ⇒ `3` |
| `Reporting.StaleSeconds` | `900` (giây) | hệ thống hoặc tenant | `< 1` ⇒ `900` |

- Khoá cấu hình cũ `Reporting:NhipJobPhut` **không còn được đọc**. Nơi nào đang đặt khoá này phải chuyển sang Setting.
- Đặt Setting qua cấu hình Host: khoá `Settings:Reporting.NhipJobPhut` (tiền tố `Settings:` của ABP; **chưa thử** trên
  repo này). Dòng `AbpSettings` phạm vi global nếu có sẽ đè giá trị cấu hình.

**Quyền:** `eCommerce.Reports.GrossMargin` (để lộ giá vốn). `DbMigrator` cấp cho role `admin`; role khác cấp tay.

## 3. Thứ tự triển khai

1. Đặt `Reporting__DonHangTheoMocGiao=false` vào môi trường của Host, mọi instance.
2. `pg_dump -Fc` DB đích ra tệp ngoài repo; ghi đường dẫn và kích thước vào biên bản triển khai.
3. Đo số dòng `ShpShipments`, `RptFactSalesLines`, `RptAggDailySales`. Hai migration tạo index thường và thêm CHECK
   kiểm ngay nên **khoá các bảng trong lúc quét**; webhook giao vận và job báo cáo phải chờ. Chạy lúc ít giao dịch
   ([`REP-002-arch`](../features/reporting/REP-002-arch.md) §7.4 bước 3).
4. `dotnet build eCommerce.slnx --no-incremental`.
5. `dotnet run --project src/eCommerce.DbMigrator` bằng binary mới. **Cấm** `dotnet ef database update`.
6. Kiểm DB thật (§3.1).
7. Triển khai Host. Job chạy ngay khi khởi động.
8. Triển khai `apps/admin-web` sau khi API đã xanh.
9. Kiểm sau triển khai (§3.2), rồi làm theo runbook ở [`REP-002-arch`](../features/reporting/REP-002-arch.md) §7.4
   (chốt kỳ, mốc cũ, `0011`, `0003`, rebuild không về `status = 2`).

Muốn có giá vốn cho ngày cũ hơn cửa sổ đọc lại thì rebuild `DoanhThu` khoảng mở (runbook §7.4). Rebuild tính lại theo
nguồn hiện tại nên **doanh thu ngày cũ có thể đổi**; báo kế toán trước.

### 3.1. Kiểm DB

```sql
SELECT "MigrationId" FROM "__EFMigrationsHistory"
WHERE "MigrationId" IN ('20261226134601_Added_ShippingHub_ProviderDeliveredAt',
                        '20261227025615_Wp32_BaoCao_LaiGop');                      -- 2 dòng
SELECT indexname FROM pg_indexes
WHERE indexname IN ('IX_ShpShipments_TenantId_ConfirmedAt_Delivered',
                    'IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered');     -- 2 dòng
SELECT conname FROM pg_constraint
WHERE conname IN ('CK_ShpShipments_ProviderDeliveredAt', 'CK_RptFactSalesLines_GiaVon_CoCo',
                  'CK_RptFactSalesLines_GiaVon_KhongAm', 'CK_RptAggDailySales_Phi_CungCo'); -- 4 dòng
SELECT column_default FROM information_schema.columns
WHERE table_name = 'RptFactSalesLines' AND column_name = 'CostMissing';            -- true
SELECT "ProviderKey" FROM "AbpPermissionGrants"
WHERE "Name" = 'eCommerce.Reports.GrossMargin';                                    -- có 'admin'
```

### 3.2. Kiểm sau triển khai

| Kiểm | Kỳ vọng |
|---|---|
| `GET /health-status` (Host) · `GET /api/health` (BFF) | `200` |
| `GET /api/v1/reports/gross-margin` và `/data-quality` không token | `401` |
| `gross-margin` với tài khoản có `Reports`, không có `GrossMargin` | `403` |
| Cờ đúng là tắt: câu `dinhNghiaTien` của `GET /api/v1/reports/revenue` | câu của chế độ theo ngày tạo đơn |
| `POST /api/v1/reports/period-close` cho một khoảng đã qua | `409` `eCommerce:Reports:0021`, không tạo dòng kỳ (**chỉ thử ở staging**) |
| Log `JOB ReportingAggregationWorker` và `RepRunLogs` sau 2 nhịp | không có dòng `Failed`; `0011` hoặc `0003` lặp ⇒ runbook §7.4 |

## 4. Đường lùi

"Bản trước" = bản build ngay trước `WP-32`. Ưu tiên triển khai lại bản đó. **Không** `git revert` các commit `0a2663c7`,
`86b86578` (gỡ luôn tệp migration); chuỗi `git revert` chưa được thử.

| Thay đổi / sự cố | Đường lùi | Lưu ý |
|---|---|---|
| Lỡ khởi động Host khi **chưa** đặt cờ `false` | Đặt `false`, khởi động lại, rebuild `DoanhThu` **toàn khoảng mở** | Job tự động chỉ đọc lại vài ngày, không tự sửa hết ngày cũ |
| Cờ đã bật, cần tắt | Đặt `false`, khởi động lại, rebuild `DoanhThu` khoảng mở, đối chiếu từng kỳ đã chốt lúc cờ bật | Runbook §7.4, hàng "Tắt cờ sau khi đã chốt kỳ". Không bắt buộc mở kỳ (`D-707`) |
| Migration `ShippingHub` (cột mốc giao) | Triển khai lại bản trước; để nguyên cột, index, CHECK. **Không** chạy `Down` | Bản trước không ghi cột; `Delivered` là trạng thái hấp thụ nên CHECK không chặn bản trước. **Sau khi lùi làm §4.2** |
| Migration `Reporting` (giá vốn, phí) | Triển khai lại bản trước; **giữ `DEFAULT true`** của `CostMissing` | Bản trước ghi dòng không có cột mới ⇒ `CostMissing = true`, 5 cột phí `NULL`, thoả CHECK. Ngày bản trước ghi lại **mất giá vốn đã chụp**; nâng cấp lại sẽ tra giá theo thời điểm mới. **Sau khi lùi làm §4.2** |
| Số liệu `Rpt*` sai | Sửa nguyên nhân rồi `POST /api/v1/reports/rebuild` (`fromDate`, `toDate`, `projection: 0`, `reason`; ≤ 366 ngày) | Rebuild không chạm kỳ đã chốt (`0011`); chỉ mở kỳ khi kế toán đồng ý sửa số đã chốt. Đang chạy bản trước thì đọc §4.2 trước khi rebuild |
| Code `Host` | Triển khai lại bản trước | **Đọc §4.1 trước** nếu cờ đã từng bật. **Sau khi lùi làm §4.2, mọi trường hợp** |
| FE | Triển khai lại `admin-web` bản trước, **trước** khi lùi Host | FE mới gọi `gross-margin` của Host cũ sẽ lỗi vùng lãi gộp |
| Quyền `GrossMargin` | Thu quyền khỏi role (`D-701`), 0 code | `DbMigrator` cấp **lại** cho `admin` mỗi lần chạy ⇒ thu lại sau mỗi lần |
| Job đọc lại / nhịp | Đổi Setting `Reporting.NhipJobPhut`, `Reporting.LookbackNgay` | Không có công tắc tắt job. Bản trước đọc lại khoá `Reporting:NhipJobPhut` (mặc định `15`) |
| Cổng kỳ chốt, chặn chốt kỳ | Chỉ lùi bằng triển khai lại bản trước | Bản trước **không** có `0021` và không chặn chốt kỳ chưa kết thúc: không chốt kỳ sau khi lùi nếu chưa hỏi kế toán |
| Toàn bộ, mất dữ liệu sau dump | `pg_restore` từ tệp ở §3 bước 2 | Chỉ khi các đường trên không đủ, người quyết |

### 4.1. Lùi code sau khi cờ đã từng bật

Suy từ code, **chưa chạy lùi thật**. Bản trước xoá dòng fact theo ngày rồi chèn đơn theo **ngày tạo**, còn fact
`DonHang` của bản mới có thể nằm ở ngày giao. Rebuild của bản trước đụng `23505` (unique index
`IX_RptFactSalesLines_TenantId_Nguon_DongNguon`) ở ngày tạo và dừng ở đó; nếu khoảng chỉ chứa ngày giao thì xoá mất
dòng mà không báo lỗi. Lượt tự động của bản trước chỉ đọc từ mốc + 1 nên thường không chạm tới các dòng này. Tóm tắt ở
[`REP-002-arch`](../features/reporting/REP-002-arch.md) §10 "Đường lùi chung".

Các câu SQL giả định `GioLechUtc = 7`.

1. **Trên bản mới:** đặt cờ `false` ở mọi instance, khởi động lại, rebuild `DoanhThu` mọi khoảng mở (mỗi lượt ≤ 366
   ngày, không giao kỳ đã chốt) tới khi từng lượt có `status = 2`.
2. Đếm dòng còn lệch (đã chạy chỉ đọc trên DB dev: 0 lệch trên 412 dòng). Kết quả `0` chỉ có nghĩa khi bước 1 đã xong.

   ```sql
   SELECT count(*) FROM "RptFactSalesLines" f
   JOIN "OrdOrders" o ON o."Id" = f."DocumentId"
   WHERE f."Nguon" = 1
     AND f."BusinessDate" <> ((o."CreationTime" AT TIME ZONE 'UTC') + interval '7 hours')::date;
   ```

   Đơn không có fact không hiện ở câu trên; kiểm thêm bằng câu dưới, xem các ngày thuộc khoảng mở. Câu này **liệt kê để
   người soi**, khác `0` chưa hẳn là lỗi (chạy trên DB dev ra 26 đơn thuộc 6 ngày, chưa tìm nguyên nhân).

   ```sql
   SELECT ((o."CreationTime" AT TIME ZONE 'UTC') + interval '7 hours')::date AS ngay_tao, count(*) AS so_don
   FROM "OrdOrders" o
   WHERE NOT o."IsCancelled"
     AND EXISTS (SELECT 1 FROM "OrdOrderLines" d WHERE d."OrderId" = o."Id")
     AND NOT EXISTS (SELECT 1 FROM "RptFactSalesLines" f WHERE f."Nguon" = 1 AND f."DocumentId" = o."Id")
   GROUP BY 1 ORDER BY 1;
   ```

3. Chia nhóm dòng lệch theo kỳ đã chốt (không tính đơn huỷ):

   ```sql
   WITH lech AS (
     SELECT f."TenantId", f."BusinessDate" AS ngay_fact,
            ((o."CreationTime" AT TIME ZONE 'UTC') + interval '7 hours')::date AS ngay_tao
     FROM "RptFactSalesLines" f JOIN "OrdOrders" o ON o."Id" = f."DocumentId"
     WHERE f."Nguon" = 1 AND NOT o."IsCancelled")
   SELECT l.ngay_fact, l.ngay_tao,
     EXISTS (SELECT 1 FROM "RepPeriodCloses" k WHERE k."Status" = 2 AND k."TenantId" IS NOT DISTINCT FROM l."TenantId"
             AND l.ngay_fact BETWEEN k."FromDate" AND k."ToDate") AS fact_o_ky_chot,
     EXISTS (SELECT 1 FROM "RepPeriodCloses" k WHERE k."Status" = 2 AND k."TenantId" IS NOT DISTINCT FROM l."TenantId"
             AND l.ngay_tao BETWEEN k."FromDate" AND k."ToDate") AS ngay_tao_da_chot,
     count(*) AS so_dong
   FROM lech l WHERE l.ngay_fact <> l.ngay_tao GROUP BY 1, 2, 3, 4 ORDER BY 1, 2;
   ```

   Đọc kết quả theo hai cột:

   | `fact_o_ky_chot` | `ngay_tao_da_chot` | Làm gì |
   |---|---|---|
   | đúng | đúng | Để nguyên, không chặn việc lùi, kể cả khi hai ngày thuộc hai kỳ khác nhau. Bản trước ném `0011` ở cả hai ngày trước khi xoá. Không mở lại các kỳ đó khi còn chạy bản trước |
   | đúng | sai | Dừng, hỏi kế toán. Bản trước vấp `23505` nếu rebuild `ngay_tao` |
   | sai | đúng | Dừng, hỏi kế toán. Bản trước xoá mất dòng, không báo lỗi, nếu rebuild `ngay_fact` |
   | sai | sai | Bước 1 chưa chạy đủ khoảng: làm lại bước 1 |

   Hai hàng "hỏi kế toán" có hai lựa chọn, không bắt buộc mở kỳ (`D-707` (5)):

   - **Không mở kỳ:** ghi lại danh sách ngày còn mở (`ngay_tao` ở hàng thứ hai, `ngay_fact` ở hàng thứ ba) và **cấm
     rebuild các ngày đó trên bản trước**.
   - **Mở kỳ** chứa ngày đã chốt, rồi làm lại từ bước 1. Số đã chốt có thể đổi, và kỳ không chốt lại được trên bản mới
     khi cờ tắt (`0021`). Mở một kỳ có thể biến dòng "cả hai đúng" thành "chỉ một đúng", kéo theo phải mở dần các kỳ
     trước.

   Triển khai bản trước khi chỉ còn hàng "cả hai đúng", hoặc khi kế toán đã chọn không mở kỳ cho các hàng còn lại.

Chỉ bỏ qua §4.1 khi chắc chắn mọi instance của bản mới **luôn** chạy với `false`. Không chắc thì làm từ bước 1. Host
từng khởi động khi thiếu khoá cấu hình cũng là đã bật. §4.2 **không** được bỏ qua.

### 4.2. Sau khi lùi, mọi trường hợp

Áp dụng cả khi cờ luôn tắt. Suy từ code, **chưa chạy lùi thật**.

- Bản trước chỉ tổng hợp từ mốc + 1 và không đọc lại ngày của mốc. Ngày lùi và các ngày sau đó thiếu phần bán lẻ, đơn
  hàng phát sinh sau lượt tổng hợp đầu tiên của ngày, không có lỗi, cho tới khi rebuild.
- Rebuild `DoanhThu` **từng ngày sau khi ngày đó kết thúc**, như trước `WP-32`.
- **Không** rebuild cả khoảng mở trên bản trước, vì mất giá vốn đã chụp.
- Trừ các ngày bị cấm rebuild ở §4.1 bước 3.

## 5. Cổng (số đo thật)

**G6** = run CI `52299901305` (`workflow_dispatch`, `ubuntu-latest`, **attempt 1**, head `98aadbe929`, ref
`feat/gd3-wp32-bao-cao-lai-gop`). Bằng chứng tải về `artifacts/agents/tu-dong/n319-ci-art/` (`Evidence.json`,
`gate.log`, chỉ có trên máy dev).

| Phép | Số đo |
|---|---|
| `Evidence.json` | `verdict = Passed`, `runAttempt = 1` |
| Job `cong-15-buoc` · `openapi-drift` · `e2e-playwright` | success · success · success |
| Cổng đầy đủ | **27/27** bước đạt |
| `dotnet build` | 0 error, 7 warning |
| Unit · integration | 6557 · 1264 (0 skip) |
| Bất biến DB · test cho cổng | 25/25 · 92/92 |
| E2E HTTP | 173/173 |
| Playwright | 53 đạt; `TC-23` hai lượt đều đạt |
| So ảnh | 94 đạt |

- Run được dispatch ở hàng `W32-4` trên head mã cuối. `D-447` (5) cho phép commit sau head đó nếu chỉ chạm `docs/**`,
  `agents/state/**`, `artifacts/agents/**`; người đóng WP kiểm lại bằng `git diff --name-only 98aadbe9..HEAD` trước khi
  đưa vào nhánh tích hợp.
- `kiem-tat-ca.ps1` cục bộ **không chạy**: DB dev làm bước 14 đỏ (nợ cũ).
- Phiên này không chạy lại cổng, build hay test.

## 6. Khi hỏng — ai gọi

| Sự cố | Gọi |
|---|---|
| Migration, `DbMigrator`, index, CHECK, khoá bảng lâu | `ops` |
| Rebuild kẹt `status = 0` | `ops` (Host còn chạy, log `JOB ReportRebuildWorker`) rồi `be` |
| Rebuild kẹt `status = 1` | `be`. **Không API nào gỡ được**; không tự sửa DB (runbook §7.4) |
| Job `Failed` `0011` / `0003` mỗi nhịp | `ops` theo runbook §7.4; cần mở kỳ thì hỏi kế toán |
| Doanh thu đơn hàng về `0` | Kiểm cờ ở mọi instance, làm hàng đầu của §4; rồi `be` |
| Lãi gộp trống hoặc sai, thiếu giá vốn | kế toán duyệt giá vốn (runbook §7.4), rồi `be` |
| Cần merge `main`, đụng secret, quyết nghiệp vụ | chủ dự án (biên bản người ký) |

## 7. Nợ và rủi ro còn mở

Nguồn: [`handover-n319`](../nhanh/handover-n319.md) §5, [`REP-002-review`](../reviews/REP-002-review.md), runbook
`REP-002-arch` v0.12.

**Chờ người**

| # | Việc | Chặn |
|---|---|---|
| 1 | Ký lại `REP-002` v0.23 và `REP-001` v0.9, gồm điểm kế toán của `D-717` ([gói ký](../inbox/REP-002-cho-nguoi-ky.md)) | release, merge `main` |
| 2 | `D-698`: kế toán chọn mốc ghi doanh thu cho đơn không có vận đơn | bật cờ, release |
| 3 | `D-702`: số và thứ tự WP nối "đơn → vận đơn"; chưa có WP này thì không đơn thật nào đi tới `Delivered` đã đối soát | bật cờ |
| 4 | `D-703` (đề xuất): kiểm điều kiện bật cờ ở môi trường nào | bật cờ |
| 5 | Hai `Warning` mỗi lượt mỗi tenant khi số đơn bằng 0: có bỏ dòng log không | bật cờ |

**Điều kiện bật cờ ở production** (`D-700`): một đơn thật do checkout tạo đi hết tới `Delivered` đã đối soát, và kế toán
đã chọn mốc ở `D-698`. Trước khi bật còn phải: có ca Host + PostgreSQL cho chuỗi "giao hôm trước, đối soát hôm sau"
(review P3 #13); xét lại việc chặn chốt kỳ khi mốc chậm bằng code (`D-713` (3)).

**Rủi ro đã biết**

| # | Rủi ro |
|---|---|
| 1 | Lượt rebuild kẹt `status = 1` không có API gỡ và chặn mọi rebuild cùng `projection`. **Chủ:** `WP-33` (thiết kế `W33-1`, code `W33-2`); **hạn:** `W33-2` không đóng khi chưa sửa, **chặn release** (`D-719`). Tới lúc đó **không dừng hay triển khai lại Host khi còn lượt rebuild `status = 1`** |
| 2 | Lãi gộp sau phí **cao hơn thật**: phí ship và phí sàn trên đơn chưa có nguồn ghi (`D-701`: có đường ghi phí ship trước khi nối hãng đầu tiên) |
| 3 | CSV lãi gộp không mang cảnh báo thiếu phí, *tạm tính* (review P3 #7): sửa trước khi kế toán dùng tệp |
| 4 | Đối chiếu phải gửi `"projection": 0`; bỏ trống thì dòng lệch tồn kho chặn chốt kỳ mãi (`D-578` (5), chặn release) |
| 5 | Chốt kỳ khi mốc tổng hợp còn trước ngày cuối kỳ làm job ném `0011` mỗi nhịp; code không chặn, chỉ có runbook (`D-713`) |
| 6 | Trạng thái "chưa tổng hợp" của màn doanh thu mới có ca render, chưa xem trên trình duyệt; còn ca chưa phủ ở testplan §5 |

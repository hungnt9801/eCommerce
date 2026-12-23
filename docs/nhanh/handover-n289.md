# Handover N289 — chuỗi `gd3-3` / hàng `W28-2` — DỞ DANG: xong `W28-2c` + `W28-2d1`, còn 3 lát

> Phiên `N289` · chuỗi `gd3-3` · hàng `W28-2` (loại `code`, F3 BE) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.

## 1. Đã xong — việc + số đo

**Lát `W28-2c`** (commit `ae1197f6`): xác thực OTP + xác nhận COD, route `verify`, OTP `[DisableAuditing]` và che trong thông điệp hãng,
6 metric (4 có điểm phát), `openapi.v1.json` + `schema.d.ts`. Nợ 1 và 2 của [`handover-n288.md`](handover-n288.md) §5 đã trả.

**Lát `W28-2d1`** (commit `dec925d7`): cửa `DamBaoDongAsync` (bắt `23505` theo tên, chạy lại cả UoW một lần), handler `ShipmentCreatedEto` /
`ShipmentDeliveredEto`, `CodCollectedEto`, nối nhánh "thiếu dòng" khi `Confirmed` (`D-629`), lưới `D-637` (ghi lỗi sau khi hãng đã trả lời
⇒ `Unknown`, không gọi hãng lần hai). Không migration.

Diff sản phẩm hai lát (`modules`, `shared`, `src`): +605/−29.

**Tài liệu:** [arch](../features/shipping/SHP-003-arch.md) khớp code, tách `2d` thành `2d1`/`2d2`, thêm `SHP-003-AQ7`;
`XC-005` §5.1 thêm 6 metric COD. Hai thay đổi này **chưa** qua `docrev`.

| Lệnh (ORCH đo, trừ dòng ghi rõ) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error · 8 warning (bằng mốc đầu phiên) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **5518/5518** (mốc đầu phiên 5444) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter` ShippingHub · `PostgreSqlSchemaTests` · `ShardBaoPhu` | 0 | **468/468**, 6 phút 55 |
| `pwsh -File tools/kiem-openapi-drift.ps1` (sau `2c`; `2d1` không đổi API) | 0 | drift 0 |
| `apps/admin-web` `pnpm lint` · `typecheck` · `test` (**`fe` đo**) | 0 · 0 · 0 | 1 warning lint có sẵn · 362 ca |
| `apps/admin-web` `pnpm build` (**`fe` đo**) | **1** | `EPERM symlink` khi chép `.next/standalone` trên Windows (`D-335`), sau khi compile + kiểm type qua |
| `node packages/ui/scripts/check-contrast.mjs` | 0 | theme tối 28/28 cặp AA |
| `pnpm --filter @ecommerce/admin-web run check:i18n` | 0 | vi 2167 = en 2167 |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build xong |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | **1** | 2 ca đỏ có sẵn, xem §5 dòng 1 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` | 0 | XANH |
| `check-agent-artifact.ps1 -Kind decision` | 0 | DAT |
| `kiem-link-tai-lieu.ps1` · `check:mermaid` · `hooks.test.mjs` | 0 · 0 · 0 | 0 chết · 215 khối 0 lỗi · 49/49 |

**Negative control** (`tools/agents/negative-control.ps1`, trên mã đã commit; log đỏ 0 lỗi biên dịch) — `qa` dán vào testplan ở `W28-4`:

| Id | Tệp (`ShippingHub`, lớp `Shipment*`) | Đột biến | Kết quả |
|---|---|---|---|
| 2c-NC-1 | `ShipmentCodProviderStep.cs:127` | che thông điệp hãng không kèm OTP | đỏ → xanh |
| 2c-NC-2 | `ShipmentCodAdjuster.cs:263` | đưa OTP vào payload guard | đỏ → xanh |
| 2c-NC-3 | `ShipmentCodDtos.cs:93` | bỏ `[DisableAuditing]` của `Otp` | đỏ → xanh |
| 2c-NC-4 | `ShipmentCodAdjuster.cs:274` | bỏ kiểm OTP quá hạn | đỏ → xanh |
| 2c-NC-5 | `ShipmentCodProviderStep.cs:128` | đảo nhánh `OtpInvalid` | đỏ → xanh |
| 2c-NC-6 | `ShipmentCodProviderStep.cs:186` | bỏ qua kết quả so-và-đặt | đỏ → xanh |
| 2c-NC-7 | `ShipmentCodAdjuster.cs:259` | bỏ `CancellationToken.None` ở verify | đỏ → xanh |
| 2d1-NC-1 | `ShipmentCodProviderStep.cs` | bỏ chèn dòng thiếu khi `Confirmed` | đỏ → xanh |
| 2d1-NC-2 | `ShipmentCodProviderStep.cs` | tắt lưới `D-637` | đỏ → xanh |
| 2d1-NC-3 | `ShipmentCodRecordHandlers.cs` | phát `CodCollectedEto` lặp | đỏ → xanh |
| 2d1-NC-4 | `ShipmentCodRecordProvisioner.cs` | sai tên index `23505` | đỏ → xanh |
| 2d1-NC-5 | `ShipmentCodRecordHandlers.cs` | chạy guard trong tenant | đỏ → xanh |
| 2d1-NC-6 | `ShipmentCodRecordHandlers.cs:101` | handler `Delivered` chạy sai tenant | đỏ → xanh |

`2d1-NC-6` chạy lại riêng: lượt đầu bị cắt ở trần 10 phút của lệnh, để lại đột biến trong tệp; đã `git restore` đúng tệp đó rồi chạy lại.

## 2. Chưa xong / cắt giữa

Cắt ở điểm xanh, không dở migration. `W28-2` còn **3 lát** theo [arch §6](../features/shipping/SHP-003-arch.md):
`W28-2d2` (reconciler, 2 job, `CloseUnknown`, `TriggerReconcile`, quét bù, 2 route, 2 metric) → `2e` → `2f` (điều kiện đã đủ: `2c` xong).

⚠️ **`pwsh -File tools/kiem-tat-ca.ps1` vẫn chưa chạy trọn** (`N287`, `N288`, phiên này). Còn thiếu: ngân sách bundle, `pnpm build` (đỏ trên
Windows), `kiem-db`, bộ integration đầy đủ. **G3 phải chạy trước khi `W28-2` `done`.**

## 3. Migration đã áp

Không có. Chưa chạy `DbMigrator` trên DB dev.

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-637` | `TẠM CHỐT (DEC)`, xem lại khi đóng WP-28 | Ghi kết quả lỗi sau khi hãng đã trả lời ⇒ `Unknown`; job code đúng SRS; không bật adapter COD thật khi `D-638` chưa ký |
| `D-638` | `ĐỀ XUẤT` — **chờ người** | Dòng `OtpSent` mang dấu "chưa biết kết quả" ⇒ job và verify chuyển `Unknown` thay vì `OtpExpired` |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 🔴 `test-cong-kiem.ps1` đỏ 2 ca, sẽ làm `kiem-tat-ca.ps1` đỏ. `Y9` (`tools/test-cong-kiem.ps1:1661-1669`): ca âm dùng `WP-28` làm "chưa có chữ ký người", nhưng `SHP-003` đã ký 22/12 ⇒ đổi sang WP chưa ký khác theo tiền lệ `D-560` ②. `Y1`: `ecommerce-run-chung.ps1`, `ecommerce-start.ps1` là tệp gitignored trên máy này (đo cổng trên worktree sạch) | `ops` · trước G3 |
| 2 | 🔴 Lỗi có sẵn, `qa` đo trên PostgreSQL: `IdempotencyGuard.cs:138-139` không gán tenant ⇒ trong tenant khác host, lần gọi thứ hai cùng khoá ném `23505`. Chạm verify bấm lại, verify OTP quá hạn, yêu cầu COD bị từ chối trước khi có dòng rồi gửi lại. Không sai tiền (ném trước khi gọi hãng) | người (module `Messaging`) · trước khi chạy nhiều tenant |
| 3 | `xmin` của `ShpCodRecords` xung đột đúng lúc `Confirm` ⇒ `0309`, không ghi `Unknown` dù hãng đã áp số mới | xét cùng `D-638` |
| 4 | P3: `TryMarkUnknownAfterWriteFailureAsync` log "cần đối soát tay" cả khi commit thật ra đã xong | `be` · `W28-2d2` |
| 5 | Lý do ghi ở `ChuaCoNoiPhat` cho `shipping_cod_collected_amount_total` đã cũ; `ShippingWebhookTelemetry.KindLabel` ném với `CodAdjustNotApplied`/`CodAdjustUnknown` và bị nuốt | `be` · `W28-2d2` |
| 6 | Guard trong 2 job `2d2` phải chạy ở ngữ cảnh host, khoá mang tenant (arch §5.5) — khác chuỗi khoá SRS | `be`/`ba` · `W28-2d2` |
| 7 | SRS §9: `.CloseUnknown` cấp kế toán + admin tenant — chưa thấy chỗ seed vai | `be` · `W28-2d2` |
| 8 | `W28-3`: `ShipmentCodDto` không có cờ "hãng chưa cấu hình COD"; nhãn `ShipmentDiscrepancyKind` 6/7; chặn bấm lặp nút xác thực OTP (bấm lại cùng OTP sai tốn thêm một lượt) | `fe` · `W28-3` |
| 9 | Mục "Trạng thái triển khai" của SRS chưa cập nhật | `be` · lát cuối |
| 10 | `D-636`, `D-637`: runbook ghi rõ hai công tắc và lệnh cấm bật adapter | `ops` · `W28-5` |
| 11 | ⚠️ `SHP-001` tạo/huỷ vận đơn có thể cùng lỗi ngắt kết nối — đọc mã, chưa đo (từ `N288`) | người quyết việc mở WP |

**Chờ người (không chặn lát nào):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Ký `D-638` (đổi hành vi SRS `shp-003` đã ký)? | **Ký** — 0 migration, 0 cạnh mới; phải có trước khi bật adapter COD thật | làm theo `D-637` | dán sau `/chay-phien-code chuoi=gd3-3`: "ký D-638" |
| 2 | `SHP-003-AQ7`: `TC-21` (a)(b) đòi "có `Discrepancy`" nhưng không cơ chế nào sinh ra | **Sửa ca test** còn "không `Collected`, 0 `CodCollectedEto`" | không thiết kế gì vào `2d2` | "AQ7: sửa ca test" |
| 3 | Cho mở việc sửa `IdempotencyGuard` (module `Messaging`, ngoài WP-28)? | **Cho** — một lát nhỏ, có ca PostgreSQL theo tenant | handler `ShipmentCreatedEto` né bằng guard ở host | "cho sửa IdempotencyGuard" |
| 4 | Cho sửa **chữ** SRS `shp-003`, không ký lại: §5.2 thêm `ProviderRequestRef`; §6.3 thêm câu về `Cod.Enabled` (`D-636`); §12 bỏ nhãn metric `not_configured`/`rate_limited` không có ở §13? | **Cho sửa** — không đổi hành vi | code theo §13 và `D-636` | "cho sửa chữ §5.2, §6.3, §12" |
| 5 | `D-635`, `D-636`, `D-637` | **Giữ cả ba** | đã code theo | lô duyệt trước release |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W28-2` (xong đến `W28-2d1`) → mở lại `W28-2`.**

- Làm `W28-2d2`: `be` code, patch test nháp ở Temp, ORCH `git apply`, `qa` phản biện; route mới ⇒ `fe` sinh lại hợp đồng (`be` không ghi được `packages/api-client`).
- Sửa §5 dòng 1 (`ops`) trước khi chạy cổng G3.
- Negative control chạy theo nhóm ≤ 5 đột biến mỗi lệnh (trần 10 phút).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push lên `origin`; mã nguồn cuối `dec925d7`, commit đóng phiên xem `git log -1`.
**Không** đẩy vào `tich-hop/gd3-3` (hàng chưa xong), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | code + patch test nháp |
| `qa` | 2 | |
| `arch` | 3 | một lượt tự khai dò code không qua đồ thị |
| `decider` · `fe` · `ba` | 1 · 1 · 1 | |
| `docrev` · `rev` · `ops` | 0 | |

Cảnh báo hàng rào: (1) `be` ghi ngoài vùng `openapi.v1.json`, `schema.d.ts` qua script drift ⇒ đã `git restore`, `fe` sinh lại;
(2) `ba` thiếu hai khoá JSON cuối (được dặn trả ngắn). `decider` báo `guard-code-lookup.mjs` chặn `Read` dù đã truy vấn đồ thị.
Hạn mức `/usage`: chưa đo.

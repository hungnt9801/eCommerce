# Handover N253 — WP-21 / hàng `W21-2` (chuỗi `gd3-2`) — F3 BE `SHP-002`: lát `W21-2d` (reconciler B3 + 2 job + 2 worker + cờ `Workers:Enabled`) XONG — DỞ DANG hàng `W21-2`

> Phiên `N253` · chuỗi `gd3-2` · WP-21 · hàng `W21-2` (`loai=code`, bước `F3 BE`, mã `SHP-002`, vai ORCH · `decider` · `be` · `qa` · `ba` · `arch`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 14/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ) · `dotnet test test/eCommerce.Tests --no-build` 4879 pass · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| `be` lượt 1 | `IShippingCarrierStatusReader` + `CarrierShipmentStatusResult` + `TryGetStatusReader` (mặc định `null`, GHN `null`) · `ShipmentReconcileOutcome` 0…6 · `ReconcileResultDto` · `ShipmentDeliveryStateMachine.ActiveStatuses`/`IsReconcileEligible` · `Shipment.CoTheDoiSoat/RecordReconcileSuccess/RecordReconcileFailure` · `ShipmentReconciler` (§5.3, 23505 theo tên, bắt cả lớp hai) |
| `decider` | **`D-546`** (`TẠM CHỐT`): (1) reader thêm `Reason` tuỳ chọn · (2) chạm trần ⇒ `StuckInTransit`, `ActualStatus NULL` · (3) `0205 MissingCarrierReason` ⇒ `Unchanged` · (4) dòng sự kiện đối soát: JSON tối thiểu + `hasCarrierReason`, `SourceIp NULL` · (5) `webhook_missing` cho `Delivered`/`Returned` · (6) `WebhookOnly` kể cả khi `0205` |
| `be` lượt 2 | áp D-546 + `ShippingWebhookTelemetry.ReconcileFailed/WebhookMissing` (phát sau commit) + gỡ 2 tên khỏi `ChuaCoNoiPhat` |
| `be` lượt 3 | `ShipmentReconcileJob` + `ShipmentReconcileWorker` · `ShipmentEventRetryJob` + `ShipmentEventRetryWorker` · `ShippingHubWorkersOptions` (`GetConfigurationOrNull()`) · `OnApplicationInitializationAsync` theo cờ · `appsettings.Development.json` `Workers.Enabled=true` · gauge `shipping_shipments_stuck` · job ghi `StuckInTransit` khi quá hạn |
| `qa` lượt 1 | unit **4879 → 4935** (+56) · integration (lọc `ShippingHub`+`PostgreSqlSchema`) **285 → 330** (+45); sửa TC25 + ca worker (kỳ vọng đổi hợp lệ) |
| `qa` lượt 2 (NC) | **NC-43…NC-54** (12 đột biến, `negative-control.ps1` từ PowerShell) đỏ do assert (0 `error CS`) → xanh; bảng ở mục `W21-2d` của `docs/tests/SHP-002-testplan.md` |
| `ba` | SRS `shp-002` v0.4.11 → **v0.4.12** (§3.2 #4, §5.2, §6, §12, §13, §14.1, §15) + `XC-005` §5.1 (7/7 nhãn `received`, 3 metric ⏳→✅) |
| `arch` | `SHP-002-arch.md` vòng 5 (§3.1, §3.4, §5.3, §5.4, §6, §7, §9.1, §10) |
| ORCH chạy lại (không tin số vai) | build **0 error / 8 warning** · unit **4935/4935** · integration **330/330** (5 m 18 s) · `check-agent-artifact.ps1 -Kind testplan` **DAT** (BR 14/14) · `-Kind decision` **DAT** (D-546) · `kiem-link-tai-lieu.ps1` **PASS** (617 tệp, 0 tham chiếu chết) · `check:mermaid` 215 khối 0 lỗi · `check-feature-doc.ps1` **DAT** · `kiem-tat-ca.ps1 -BoQuaIntegration` bước **1–13 xanh**, bước 14 **68/70** (B2/Y1 — nợ có từ N210, không do phiên này) |

Commit: `938239a0` (code + test + migration 0, điểm xanh trước NC); commit đóng phiên chứa testplan (NC-43…54), SRS v0.4.12, XC-005, arch, 07 §13, bảng chuỗi, handover.

## 2. Chưa xong / cắt giữa

Hàng `W21-2` **chưa đạt DoD** — còn **`W21-2e`**: 8 method app service (`TriggerReconcileAsync` kèm bước 1b S25 `NotEligible` **trước** khoá/guard; guard `shipping:reconcile-manual:{ProviderCode}` + mọi nhánh `IdempotencyOutcome`; `OverrideStatusAsync` lấy thêm `ShipmentCreate` khi `Created`; `ShipmentEventDto` 6 trường) + action `ShipmentController` + 7 quyền + `TC02b` 8→15 + ma trận `200/401/403` + `pnpm spec:snapshot`/`gen:api`. Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit. Lý do cắt: điểm xanh sau `W21-2d` (không migration), `W21-2e` ~600 dòng + controller + sinh lại OpenAPI cần phiên riêng.

## 3. Migration đã áp

Không có (lát `W21-2d` 0 migration, 0 `pg_dump`). Migration gần nhất vẫn `20261214091433_Added_ShippingHub_DiscrepancyChecks` (N252).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-546` | `TẠM CHỐT (DEC, uỷ quyền)` — `reviewBefore`: `W21-2d` lượt 2 · `dong-wp` WP-21 · WP reader trạng thái thật đầu tiên · release | 6 điểm của reconciler: Reason (cờ trong bộ nhớ), Kind chạm trần, outcome `0205 MissingCarrierReason`, dòng sự kiện đối soát, điều kiện `webhook_missing`, điều kiện `WebhookOnly` |

Dòng hàng đợi xem lại thêm ở `docs/agents/hang-doi-xem-lai.md`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **S25 chưa qua DOCREV** (nợ N252 #1/#5): gọi `docrev` kiểm nhanh S25 (SRS §6.1/TC-53 + arch §5.3 bước 1b) **trước** `be` code `W21-2e`; cũng chưa có `docrev` cho SRS v0.4.9–0.4.12 + arch vòng 5 | ORCH · đầu `W21-2e` |
| 2 | XML doc `CarrierShipmentStatusResult.cs:8` còn câu "Hợp đồng KHÔNG có trường lý do" (trái D-546 (1)) — chữ thuần | `be` · lượt đầu `W21-2e` |
| 3 | Arch §5.3 hàng `NotEligible` ghi "job không gặp", nhưng `ShipmentReconciler.cs:307-315` cũng trả `NotEligible` khi webhook đưa vận đơn về trạng thái hấp thụ lúc đang gọi hãng — sửa chữ | `ba`/`arch` · cùng đợt sửa chữ `W21-2e` |
| 4 | Testplan chưa phủ: TC-27 (nhịp rỗng < 10 log, cần DB cô lập) · TC-53 (b)(c)(d)/TC-31/TC-39 đường tay (⇒ `W21-2e`) · TC-20/TC-40 hai process + Redis thật (hiện chỉ khoá bận do khoá bọc ép) · NC thứ tự cảnh báo `[SHP-EVT-TON]` trước khoá (NC-54 chỉ chứng minh cảnh báo có mặt; cần đột biến nhiều dòng) · `ShipmentReconcileJob.LaQuaHan` `internal` chỉ phủ gián tiếp | `qa` · `W21-2e`/`W21-4` |
| 5 | `ChuaCoNoiPhat` còn 2 tên module khác (`PromotionAppliedTotal`, `LoyaltyPointsExpiringSoon`) — phần `shipping_*` = 0 (TC25 chỉ kiểm phần này) | WP-22/loyalty |
| 6 | Skill `ef-migration-postgres` ghi startup-project `HttpApi.Host` — thực tế `DbMigrator` (N252 #3); hook "thiếu khối JSON" dương tính giả cho `be`/`ba`/`qa` (có khối JSON cuối) | người/`ops` · sửa `.claude/**` ngoài vùng vai |
| 7 | Sự cố nhỏ: `negative-control.ps1` ghi dòng bằng chứng vào bảng NC của lát W21-2b (sai chỗ) — `qa` đã chuyển sang mục `W21-2d` và dựng lại mục `W21-2d0` bị ghi đè (`git diff` +20/−1 chỉ dòng giữ chỗ). Nên kiểm testplan sau mỗi lượt NC | ORCH |
| 8 | Nợ còn lại từ N249–N252: N251 #4 (ca "vận đơn biến mất giữa bước 0"), N250 #1 (`normalizedName`, `VerifyAsync` trong `Change(tenant)`), `WebhookIpAllowlist` chỉ `ghn`/`ghtk`, `SystemController.Ping` ngoài phép quét, Q1/Q2 giả lập, `D-538`, hàng đợi xem lại (~427) | như cũ |
| 9 | `kiem-tat-ca.ps1` bước 14 68/70 (B2/Y1) đỏ từ N210; Windows `pnpm build` EPERM `.next/standalone` (D-361) — G6 chỉ lấy được trên Linux CI | người/CI |

**Chờ người:** không có câu mới (D-546 đảo ngược được, đã `decider`).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W21-2` → mở lại `W21-2` (lát `W21-2e`).**

- `PH next` sẽ trả `W21-2` (🟨). Trước hết gọi `docrev` kiểm nhanh S25 (nợ #1; `D-542` (4)(e)), `ba` sửa chữ nếu `docrev` đòi; rồi `W21-2e` theo `SHP-002-arch.md` §3.1, §3.5, §5.3 (đường tay, bước 1b), §5.5, §7 hàng `W21-2e`.
- `W21-2e`: `be` **chia 2 lượt** (lượt 1: 8 method app service + DTO + 7 quyền + `ShipmentController` + `[UnitOfWork(isTransactional: false)]` ở reconcile; lượt 2: `pnpm spec:snapshot`/`gen:api` kiểm `schema.d.ts` — chỉ sinh, không sửa tay) → `qa` tách 2 lượt (test; NC sau khi ORCH commit điểm xanh): TC-23, 24, 28 (đường app service, `Cancelled`), 39, 45 (đường tay `Busy`, 0 bản ghi guard), 46, 48 (b), 53 (b)(c)(d)(e) + ca S25; NC bỏ `shipmentId` khỏi value ⇒ TC-53 (d) đỏ; NC bỏ bước 1b ⇒ ca S25 đỏ. Không mở controller `[AllowAnonymous]` (P10). `be`/`qa` gọi tuần tự. `TC02b` 8→15 cùng lát.
- Baseline mang theo: build 0 error/8 warning · unit **4935** · integration lọc `ShippingHub`+`PostgreSqlSchema` **330** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 1–13 xanh, bước 14 68/70. Số ca chỉ tăng. Sau `W21-2e` còn `W21-3` (fe), `W21-4` (qa/rev), `W21-5` (ops/`dong-wp`).

```text
Trạng thái phiên: DỞ DANG W21-2 → mở lại W21-2 (lát W21-2e).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code của `N253` = `938239a0`; commit đóng phiên nằm ở `git log -1` · đã đẩy `origin` (xem câu trả lời cuối).
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N253) | Ghi chú |
|---|---|---|
| `be` | 1 + 2 lần `SendMessage` (lượt 2 áp D-546, lượt 3 job/worker) | 0 ngoài vùng, 0 `test/**`, 0 migration |
| `decider` | 1 | `D-546` |
| `qa` | 1 + 1 lần `SendMessage` (lượt NC) | 0 chạm trần; 12 NC; có sự cố ghi nhầm testplan (nợ #7), đã khôi phục |
| `ba` | 1 | 0 ngoài vùng; không tạo inbox cho `arch` (không có tiền lệ) |
| `arch` | 1 | 1 việc/lượt (theo nợ N252 #4) |
| ORCH | — | `PH`, baseline, chạy lại build/unit/integration/gate/testplan/kiem-link/mermaid, commit điểm xanh, handover |
| Khác (`docrev` `fe` `rev` `ops`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0. Cảnh báo hook: 3 dương tính giả "thiếu khối JSON" (`be`, `ba`; khối JSON có ở cuối báo cáo). Hạn mức `/usage`: chưa đo.

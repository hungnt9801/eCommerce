# Handover N255 — WP-21 / hàng `W21-2` (chuỗi `gd3-2`) — F3 BE `SHP-002`: lát `W21-2e` lượt integration + negative control XONG — hàng `W21-2` ĐẠT DoD

> Phiên `N255` · chuỗi `gd3-2` · WP-21 · hàng `W21-2` (`loai=code`, bước `F3 BE`, mã `SHP-002`, vai ORCH · `qa` · `be` · `docrev` · `ba` · `arch`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 14–15/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ) · `dotnet test test/eCommerce.Tests --no-build` 5108 pass · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| `qa` lượt 2a | `test/eCommerce.IntegrationTests/ShippingHubW212eHostTests.cs` (mới, **15 ca**): ma trận HTTP 401/403/200 cho 8 route · `Upsert` thiếu `StatusMappings.Approve` ⇒ 403 thật · TC-53 (c)(e) + `xmin` lệch ⇒ `0205`/409 · `Q14_CarrierFailed_HapThuGiuaChung_D547` · TC-39/TC-31 đường tay. Phát hiện **1 bug** (xem dòng `be`) |
| `be` (sửa bug BR-014) | `ShipmentManualReconcileService.cs:91` gọi `_metrics?.LockSkipped.Add` không bọc lỗi ⇒ listener metric ném ⇒ `TriggerReconcileAsync` 500 thay vì `Busy`. Sửa **4 chỗ** cùng mẫu (`ShipmentManualReconcileService`, `ShipmentReconcileJob`, `ShipmentSubmitRetryJob`, `Webhooks/ShipmentEventRetryJob`) qua `ShippingWebhookTelemetry.LockSkipped` (+7/−4 dòng, chỉ phần gọi metric + `using`). Ca đỏ `TC31_BR014_…` ⇒ xanh |
| `qa` lượt 2b | `ShippingHubW212eDbTests.cs` (mới, **15 ca**, 2 lớp `…DbHostTests` 12 + `…DbHttpTests` 3): tenant filter hai chiều · 23505 retry · đua `Resolve`/`Override` với khoá Redis thật · `xmin` lệch · outbox đúng 1 ETO · `AbpAuditLogs`/`Parameters` không chứa `Reason`/`ResolutionNote` thô · **2 process Host** cùng DB+Redis (đua `resolve`, khoá `shipment-create` bị giữ ⇒ 409) |
| `qa` NC | **NC-55…NC-67** (13 đột biến; NC-63 tách 63a/63b; NC-65b thêm tầng unit): mọi NC **đỏ đúng ca nêu → khôi phục → xanh** (`negative-control.ps1` exit 0, chạy từ PowerShell, ORCH xác nhận `git status -- modules src test packages` sạch). Bằng chứng ở testplan "Negative control W21-2e" + log `artifacts/negative-control/` |
| `docrev` vòng 7 | `DOC-OK` · 0 P1 · 1 P2 (#43 §14.1 chưa cập nhật) · 7 P3 (#44–#50); `check-agent-artifact.ps1 -Kind docreview` DAT (ORCH chạy lại) |
| `ba` + `arch` | SRS `shp-002` v0.4.15 → **v0.4.16** (đóng #43–#47: §14.1 ⬜→✅ theo bảng N255, ngoại lệ D-547, mốc dòng, bỏ nhãn "chưa commit"); `SHP-002-arch.md` vòng 7 (#46/#48–#50: header, khoá `DiscrepancyResolve`, ✅ đường tay, mốc dòng) — chỉ chữ, 0 đổi thiết kế. `ba` bị hook chặn ghi arch (đúng `scopes.json`) ⇒ ORCH giao `arch` |
| ORCH chạy lại (không tin số vai) | build `--no-incremental` **0 error / 8 warning** (=baseline) · unit **5108/5108** · integration `ShippingHub`+`PostgreSqlSchema` **360/360** (đo hai lần: 345 sau lượt 2a, 360 sau 2b; 7 phút 27 s) · `check-agent-artifact -Kind testplan -Srs …` DAT (BR 14/14) · `-Kind docreview` DAT · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215 khối 0 lỗi · `kiem-tat-ca.ps1 -BoQuaIntegration` bước **1–13 xanh**, bước 14 **68/70** (đúng baseline B2/Y1 từ N210, không do phiên này) |

Commit đã đẩy `origin`: `fe69c14c` (integration 2a + fix BR-014) · `1cca5ed3` (integration 2b) · `c94b9119` (NC-55…64) · `7c078796` (NC-65…67). Commit đóng phiên chứa docrev vòng 7, SRS v0.4.16, arch vòng 7, handover, 07 §13, bảng chuỗi.

**Chưa chạy trong phiên này:** `kiem-tat-ca.ps1 -DayDu` (chỉ ở `W21-5`/`dong-wp`) · `pnpm lint/typecheck/test/build` (lát không chạm FE; `gen:api` bước 12 không đổi `schema.d.ts`) · `rev` review diff WP-21 F3 BE (theo `07` ở `W21-4`).

## 2. Chưa xong / cắt giữa

Hàng `W21-2` **đạt DoD** (F3 BE: domain + app service + endpoint + migration + test, integration + NC xong). Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

**Bốn khe test còn mở thật** (SRS §14.1 giữ ⬜, chủ `qa` · `W21-4`): (1) NC bỏ `if (shipment.CoTheDoiSoat())` cho ca Q14 · (2) NC bỏ `shipmentId` khỏi value cho TC-53 (d) · (3) ca `NotEligible` muộn ở đường tay (có bản ghi guard, bấm lại cùng phút ⇒ `IsReplay=true`) · (4) TC-27 và TC-20/TC-40 hai process thật (khoá job, Redis hồi phục).

## 3. Migration đã áp

Không có (lát `W21-2e` 0 migration, 0 `pg_dump`). Migration gần nhất vẫn `20261214091433_Added_ShippingHub_DiscrepancyChecks` (N252).

## 4. Quyết định mới

Không có `D-xx` mới (không câu hỏi mở; bug BR-014 sửa theo BR đã có, không đổi hợp đồng).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 4 khe test ở mục 2 (NC Q14, NC `shipmentId`, `NotEligible` muộn đường tay, TC-27/TC-20/TC-40 hai process) | `qa` · `W21-4` |
| 2 | `MoiTruong.MoHostAsync` chạy `redis-cli flushall` trên Redis của container mỗi lần mở Host ⇒ ca nào dùng chung Redis phải tính; ca đua (23505, `Resolve`) lặp tối đa 25 vòng đến khi chạm sự kiện đua — chưa đo độ ổn định nhiều lần | `qa` · `W21-4` |
| 3 | `ShipmentReconcileJob.ChayAsync()` quét cả DB dùng chung và ghi guard theo (hãng, tenant, phút): ca nào gọi job phải dùng phút riêng/đồng hồ giả (đã ghi trong testplan) | `qa` · mọi ca job |
| 4 | Hook "thiếu khối JSON" dương tính giả cho `qa`/`ba`/`arch` (báo cáo có khối JSON ở cuối) — nợ N253 #6 vẫn mở; sửa `.claude/**` ngoài vùng vai | người/`ops` |
| 5 | `ShipmentDiscrepancy.Resolve` (domain) không tự `Trim`/che PII — che ở `ShipmentDeliveryAdminService.ResolveAsync` (đã có integration kiểm cột DB đã che) | `rev` · `W21-4` |
| 6 | Mục (8) chỉ đua hai process cho `discrepancy-resolve`; `shipment-create` kiểm bằng khoá Redis do tiến trình test giữ (đua `CreateShipment` thật thuộc SHP-001) | `qa` · `W21-4` |
| 7 | Kế thừa N254 #7: TC-27, `LaQuaHan` `internal`, `ChuaCoNoiPhat` 2 tên module, skill `ef-migration-postgres` ghi sai startup-project, `WebhookIpAllowlist`, `D-538`, hàng đợi xem lại (~429), `kiem-tat-ca` bước 14 68/70 (B2/Y1 từ N210), Windows `pnpm build` EPERM (D-361) | như cũ |

**Chờ người:** không có câu mới.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W21-2` → hàng kế `W21-3` (fe, F3 FE).** `PH next` trả hàng kế của chuỗi `gd3-2`.

- `W21-3` = F3 FE: chỉ chạm `apps/admin-web` + `packages/api-client` theo OpenAPI đã sinh (115 path; **không** sửa `schema.d.ts` tay; `pnpm gen:api` không được đổi). SRS WP-21 không có màn FE ⇒ hàng `done` với bằng chứng "WP không có phần FE: <lý do từ SRS>" — đọc SRS `shp-002` §FE/§6 để khẳng định trước khi đánh dấu.
- Rồi `W21-4` (qa/rev): 4 khe mục 2 + `rev` review diff F3 BE; `W21-5` (ops/`dong-wp`): `kiem-tat-ca -DayDu`, tài liệu triển khai SHP-002 (tạo ở hàng này) có đường lùi, `07` §13, push `tich-hop/gd3-2`.
- Baseline mang theo: build 0 error/8 warning · unit **5108** · integration (`ShippingHub`+`PostgreSqlSchema`) **360** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 1–13 xanh, bước 14 68/70. Số ca chỉ tăng.

```text
Trạng thái phiên: XONG W21-2 → hàng kế W21-3.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code/test của `N255` = `fe69c14c` · `1cca5ed3` · `c94b9119` · `7c078796` (**đã đẩy `origin`**); commit đóng phiên xem câu trả lời cuối.
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N255) | Ghi chú |
|---|---|---|
| `qa` | 5 (2a · 2b · NC đợt 1 · 2 · 3) | 0 chạm trần; hook "thiếu khối JSON" dương tính giả 3 lần (nợ #4); `qa` không commit, không sửa code |
| `be` | 1 | sửa bug BR-014, chỉ 4 tệp trong `modules/**` |
| `docrev` | 1 | vòng 7, 56 tool_use; chỉ ghi `docs/reviews/**` |
| `ba` | 1 | SRS v0.4.16; **hook chặn ghi arch** (đúng `scopes.json`) ⇒ giao `arch` |
| `arch` | 1 | arch vòng 7, chỉ chữ; sửa thêm 2 nhóm mốc dòng ngoài danh sách (cùng loại #46) |
| ORCH | — | `PH`, baseline, chạy lại build/unit/integration/gate, commit điểm xanh ×4, push, handover |
| Khác (`fe` `rev` `ops` `a11y` `ux` `ds` `decider`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (1 lần hook chặn `ba` ghi arch — xử lý bằng cách giao đúng vai). Hạn mức `/usage`: chưa đo.

# Handover N250 — WP-21 / hàng `W21-2` (chuỗi `gd3-2`) — F3 BE `SHP-002`: lát `W21-2c1` (đường vào B1) XONG — DỞ DANG hàng `W21-2`

> Phiên `N250` · chuỗi `gd3-2` · WP-21 · hàng `W21-2` (`loai=code`, bước `F3 BE`, mã `SHP-002`, vai ORCH · `be` · `qa`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 14/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ CS8604) · `dotnet test test/eCommerce.Tests` 4711 pass · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| `be` — `W21-2c1` code | Domain `Webhooks/`: `IShipmentWebhookVerifier` + factory, `WebhookVerification` (Context/Result/`ProviderShipmentEvent`/`WebhookFailureReasons`), `WebhookIpAllowlist` (IP/CIDR v4+v6), `ShipmentWebhookVerifierBase` (kích thước → IP → token `FixedTimeEquals` qua SHA-256 hai phía; `VerifyAsync` không virtual). Application `Webhooks/`: `WebhookInbound`/`WebhookReceiveResult`, `ShipmentWebhookVerifierFactory` (0 verifier thật), `WebhookTenantResolver` (hằng `host` dùng chung `ShippingHubConsts.HostTenantKey`, chống mơ hồ), `ShippingWebhookTelemetry`, `ShipmentWebhookReceiver` (B1, bắt `23505` theo tên `UxShipmentEventProviderEventId`, A1/E8). `ShippingHubApplicationModule` +2 DI. `eCommerceMetrics.cs`: +7 metric, `All` **51→58**. 0 `ProjectReference` mới, 0 migration, 0 controller, 0 `[AllowAnonymous]` |
| Việc đo `ITenantStore` (ABP 10.7.0) | `FindAsync(string normalizedName)` (arch ghi `name`) — tên đi qua `ITenantNormalizer` (UPPER); trường hoạt động `IsActive`; kiểu nằm trong `Volo.Abp.MultiTenancy.Abstractions` đã được tham chiếu sẵn |
| `qa` — test | unit **4711 → 4844** (+133, 0 fail): `ShippingHubWebhookB1Tests.cs` 128 ca, `ShippingHubWebhookKienTrucTests.cs` 5 ca; nâng 2 test cũ (`RepVanHanhTests` 51→58, `MetricsTests` thêm hậu tố `_stuck`) · integration lọc `ShippingHub`+`PostgreSqlSchema` **203 → 217** (+14, `ShippingHubWebhookB1HostTests.cs`, Testcontainers) · TC-02, 03, 07, 13, 14, 15, 16, 25, 49, 51 + test kiến trúc §2.3 · testplan `docs/tests/SHP-002-testplan.md` có mục W21-2c1 |
| Negative control | NC-10…NC-22 (13 đột biến, làm tay vì `negative-control.ps1` từ chối tệp chưa commit): token, IP, bắt `23505` không theo tên (unit + integration), sai tên index, bỏ so `PayloadHash`, chống mơ hồ `host`, masker, 3 NC kích thước, `Change(null)`, lỗi metric lan ra — đều đỏ do assert (0 `error CS`) → khôi phục xanh, sha256 trước = sau |
| ORCH chạy lại (không tin số vai) | build **0 error / 8 warning** (lần đầu `qa` để lọt 2 warning mới CS9113 + CS8767 ở test ⇒ ORCH bắt, `qa` sửa, đo lại đúng 8) · `dotnet test test/eCommerce.Tests --no-build` **4844/4844** · integration **217/217** (5 phút) · `check-agent-artifact.ps1 -Kind testplan -Path docs/tests/SHP-002-testplan.md -Srs …shp-002…` **DAT** (BR 14/14) · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · `kiem-tat-ca.ps1 -BoQuaIntegration` exit 1: bước 1–13 xanh (gen:api `schema.d.ts` không đổi, DB 25/25), **bước 14 68/70 — đúng số của N249 (B2/Y1, có từ N210; G3 chính thức ở `dong-wp` trên Linux)**; log `artifacts/agents/tu-dong/n250-kiem-tat-ca.log` |

## 2. Chưa xong / cắt giữa

Hàng `W21-2` **chưa đạt DoD** — còn: `W21-2c2` (B2: `ShipmentEventProcessor` + `CarrierStatusMapper` + `ShipmentDiscrepancyWriter` + 4 ETO + `ShipmentEtoFactory`) · `W21-2d` (reader + reconciler + 2 job + worker + `ShipmentReconcileOutcome`/`ReconcileResultDto`) · `W21-2e` (8 method app service + action `ShipmentController` + 7 quyền + `TC02b` 8→15 + `pnpm spec:snapshot`/`gen:api`). Cây sạch sau commit; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

## 3. Migration đã áp

Không có ở `N250` (lát không đụng schema). Migration `20261214041701_…` của `N249` giữ nguyên trạng thái đã áp.

## 4. Quyết định mới

Không có `D-xx` mới ở `N250`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `docDeviation` của `be` (chỉ chữ, không đổi hợp đồng): (a) `ITenantStore.FindAsync(string normalizedName)` + `IsActive` — arch §3.2/§7 ghi `name`; (b) `VerifyAsync` (IP/token) chạy **trong** `CurrentTenant.Change(tenantId)` (Setting allowlist theo tenant), kích thước kiểm ở phạm vi host — arch §5.1 bước 1–2; (c) duplicate/conflict trả `Accepted=true`, 200, `ShipmentEventId=null`, `EventStatus=null` (phân biệt bằng metric `result` + log) — SRS/arch §3.2 chưa nói | `ba` · cùng đợt sửa chữ nợ #2/#3 của N249, trước `W21-2d` (ORCH soát `git diff -U0` theo `D-542` (4)) |
| 2 | 5/7 metric mới đang nằm trong `ChuaCoNoiPhat` (`status_skipped`, `reconcile_discrepancy`, `reconcile_failed`, `webhook_missing`, gauge `shipments_stuck`): **gỡ khỏi danh sách** khi thêm điểm phát — `W21-2c2` (`status_skipped`, `reconcile_discrepancy` phần ghi lệch) và `W21-2d` (3 cái còn lại); cập nhật dòng tương ứng ở `XC-005` §5.1 | `be` · `W21-2c2`/`W21-2d` |
| 3 | `WebhookIpAllowlist.{code}` chỉ có định nghĩa Setting cho `ghn`/`ghtk` ⇒ verifier hãng ngoài hai mã đó phải bắt lỗi `ISettingProvider` và trả `0207`; `Webhook:HashToken` chưa vào `ShippingHubProviderOptions` (chưa có verifier thật đọc nó) | `be` · lát thêm verifier thật (sau P4/Q1) |
| 4 | B2 dùng `RawPayloadMasked`: masker che khoá `name`/`phone`/`address` — nếu `ProcessAsync` parse lại từ thân đã che thì phải kiểm các khoá đó không phải khoá `ParseAsync` của hãng cần | `be` · `W21-2c2` |
| 5 | Thứ tự lớp trong verifier cơ sở: IP trước token ⇒ IP lạ + thiếu `HashToken` cho `0201` (không phải `0207`); vẫn fail-closed, đúng arch §3.2; test đã khoá hành vi | `ba` · ghi nhận cùng nợ #1 |
| 6 | `SystemController.Ping` (`[AllowAnonymous]`, `/api/v1/system/ping`, phase 0) **không** nằm trong phép quét nguồn của `AllowlistCongKhaiTests` (chỉ quét `Web/Controllers` + `HttpApi.Host`); test reflection mới ghi vào danh sách nền | `qa` · cân nhắc mở rộng quét ở `W21-4` |
| 7 | `negative-control.ps1` từ chối tệp chưa commit (exit 3) ⇒ NC-10…22 làm tay; nay đã commit ⇒ chạy lại 1–2 NC bằng script để ghi bảng tự động (nợ #4 của N249 vẫn mở) | `qa` · `W21-4` |
| 8 | **Ngoài vùng:** `be` ghi `docs/features/cross-cutting/XC-005-observability-log-metric.md` (hook: BE không sửa tài liệu này, không có mục "trạng thái triển khai"). ORCH `git restore` rồi **áp lại đúng diff** (bản `artifacts/agents/tu-dong/n250-be-xc005.patch`, 9 dòng thêm: 7 dòng bảng metric + ghi chú 51→58) vì arch §3.5 buộc cập nhật `XC-005` §5.1 cùng commit. **Người/`ba` soát lại** 9 dòng đó khi duyệt | người/`ba` · trước release |
| 9 | Nợ cũ N249 còn mở: #1/#2 (`shp-002` §5.2 `ActualCurrency`, `ActualStatus` nullable) · #3 P3 #18 trước `W21-2e` · #5 `be` không có vùng ghi `test/**` ⇒ gọi `be` (không `test/**`) rồi `qa` · #6 không cách ly worktree · #7 P10/P4, Q1/Q2 giả lập, `D-538`, hàng đợi xem lại 425+ | như N249 |
| 10 | `qa` chạm trần 60 lượt giữa phiên (lượt 1, không có báo cáo) — `SendMessage` bảo làm tiếp mới ra báo cáo. Lát có ≥ 120 ca test + 13 NC nên tách hai lượt gọi `qa` (viết test / NC + testplan) từ đầu | ORCH |

**Chờ người:** không có câu mới cần người trả lời ở phiên này.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W21-2` → mở lại `W21-2` (lát `W21-2c2`).**

- `PH next` sẽ trả `W21-2` (🟨). Làm `W21-2c2` theo `SHP-002-arch.md` §5.2 + §7: `ShipmentEventProcessor` (bước 0 đọc trước + khoá `shipment-create` chờ 0 khi `Created` — `D-536` AQ1 (2); tenant của dòng §2.3) + `CarrierStatusMapper` + `ShipmentDiscrepancyWriter` + 4 ETO `INotificationEvent` + `ShipmentEtoFactory`; TC-01, 04, 09–12, 17, 22, 26, 34–36, **44** (+ NC bỏ nhánh khoá ⇒ đỏ), **47**, **48 (a)**, **52**. Không migration. Gỡ metric khỏi `ChuaCoNoiPhat` (nợ #2) và nâng test nếu số `All`/danh sách đổi.
- Thứ tự gọi vai: `be` (không `test/**`, không ghi `XC-005` — nếu cần cập nhật doc thì trả `docDeviation` cho `ba`) → `qa` (**tách 2 lượt**: test, rồi NC + testplan) → ORCH chạy lại build (**đếm warning = 8**) / unit / integration → commit → push. `be`/`qa` **không** cách ly worktree. Không mở controller `[AllowAnonymous]` (P10).
- Baseline mang theo: build 0 error/8 warning · unit **4844** · integration lọc `ShippingHub`+`PostgreSqlSchema` **217** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 14 68/70 (B2/Y1). Số ca chỉ tăng.

```text
Trạng thái phiên: DỞ DANG W21-2 → mở lại W21-2 (lát W21-2c2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code của `N250` nằm ở `git log -1` (commit đóng phiên ngay sau nếu tách) · đã đẩy `origin` (xem câu trả lời cuối).
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N250) | Ghi chú |
|---|---|---|
| `be` | 1 | xong code + 7 metric; **ghi ngoài vùng 1 tệp** (`XC-005`, cảnh báo hook) ⇒ ORCH khôi phục + áp lại diff (nợ #8); 0 tệp `test/**` |
| `qa` | 1 + 2 lần `SendMessage` | lượt 1 chạm trần 60 lượt (không báo cáo) → tiếp tục xong test + testplan + 13 NC; lượt sửa 2 warning mới; 0 ngoài vùng |
| ORCH | — | `PH`, baseline, chạy lại build/unit/integration/testplan/kiem-link/hooks/kiem-tat-ca, handover, commit + push |
| Khác (`arch` `ba` `docrev` `decider` `fe` `rev` `ops`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (1 lần ghi ngoài vùng, ORCH xử lý). Cảnh báo hook: 1 thật (`be` → `XC-005`) + các dương tính giả "thiếu khối JSON". Hạn mức `/usage`: chưa đo.

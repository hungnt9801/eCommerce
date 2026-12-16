# Handover N251 — WP-21 / hàng `W21-2` (chuỗi `gd3-2`) — F3 BE `SHP-002`: lát `W21-2c2` (B2 xử lý) XONG — DỞ DANG hàng `W21-2`

> Phiên `N251` · chuỗi `gd3-2` · WP-21 · hàng `W21-2` (`loai=code`, bước `F3 BE`, mã `SHP-002`, vai ORCH · `be` · `qa` · `ba`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 14/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ CS8604) · `dotnet test test/eCommerce.Tests` 4844 pass · `kiem-link-tai-lieu.ps1` PASS · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| `be` lượt 1 | 4 ETO `INotificationEvent` (`Application.Contracts/Events/ShipmentDeliveryEtos.cs`), `ShipmentEtoFactory` (+4 hàm thuần), `CarrierStatusMapper` (tenant → dòng dùng chung `Change(null)`, hiệu lực theo ngày UTC), `ShipmentDiscrepancyWriter` (đọc dòng mở trước, `23505` theo tên rồi ném lại), `ShippingWebhookTelemetry` (+`DiscrepancyDetected`/`KindLabel`); gỡ `shipping_reconcile_discrepancy_total` khỏi `ChuaCoNoiPhat` |
| `be` lượt 2 | `ShipmentEventProcessor.ProcessAsync` (arch §5.2 bước 0–9; enum `ShipmentEventProcessOutcome` 11 giá trị; bước 0 đọc trước + khoá `shipment-create` chờ 0 chỉ khi `Created`; dùng cột B1, không parse lại thân — đóng nợ N250 #4); `StatusSkipped`/`LockSkipped` ở telemetry; gỡ `shipping_status_skipped_total` khỏi `ChuaCoNoiPhat` (còn 3: `reconcile_failed`, `webhook_missing`, `shipments_stuck`; `All` vẫn 58) |
| **Lỗi thật do `qa` bắt** | E7 (`xmin` lệch) không được nhận ra với `IdempotencyGuard` thật: `CapNhatAsync` autoSave flush UPDATE trong `try` của guard ⇒ guard gọi `ThatBai` trên bản ghi đã `HoanThanh` ⇒ `eCommerce:Messaging:0004` che lỗi gốc ⇒ `AttemptCount` không tăng, job nhặt lại lặp vô hạn. `be` sửa **chỉ trong Processor** (flush `SaveChangesAsync` trong `xuLy` + ghi `RunState.Concurrency`); 3 ca TC-12 đỏ → xanh. Không đụng guard |
| `qa` — test | unit **4844 → 4873** (+29: `ShippingHubWebhookB2Tests.cs`; TC25 nâng 5→3 metric) · integration lọc `ShippingHub`+`PostgreSqlSchema` **217 → 254** (+37: `ShippingHubWebhookB2HostTests.cs`, Testcontainers PG + Redis, guard/khoá/outbox thật) · TC-01, 04, 09, 10, 11, 12, 17, 22, 26, 34, 35, 36, 42(B2), **44**, **47**, **48(a)**, **52** + 2 nhánh guard (`TraVeKetQuaCu` ⇒ `Duplicate`, `XungDotPayload` ⇒ `Rejected` `Messaging:0001`) + test kiến trúc Processor |
| Negative control | NC-23…NC-38 (16 đột biến) **bằng `negative-control.ps1`** (đã commit nên script chạy được — đóng nợ N250 #7): bỏ khoá `Created`, xin khoá cả khi ≠ `Created`, bỏ bump E7, `>=`→`>`, tăng đếm ở bước 0, bỏ `Change(null)`, `<`→`<=` EffectiveTo, writer không ném lại `23505`, 2 đảo điều kiện Reconciliation, ETO thêm thuộc tính không cột / bỏ marker, bỏ phát `lock_skipped`/`status_skipped`, đổi outcome `Duplicate`, đổi mã `XungDotPayload` — đều đỏ do assert (0 `error CS`) → xanh. Chưa NC cho điểm phát `discrepancy` (chuỗi xuất hiện 2 lần, script đòi đúng 1) |
| `ba` (hẹp) | `XC-005` §5.1: dòng `shipping_reconcile_discrepancy_total`, `shipping_status_skipped_total` ⏳→✅ + ghi chú `ChuaCoNoiPhat` còn 3 (arch §3.5 buộc cùng commit) — làm bằng vai `ba` vì hook chặn ORCH ghi `docs/features/**` |
| ORCH chạy lại (không tin số vai) | build **0 error / 8 warning** (3 lần: sau `be`, sau `qa`, cuối) · `dotnet test test/eCommerce.Tests --no-build` **4873/4873** · integration **254/254** (4 m 52 s) · `check-agent-artifact.ps1 -Kind testplan -Path docs/tests/SHP-002-testplan.md -Srs …shp-002…` **DAT** (BR 14/14) · `kiem-link-tai-lieu.ps1` PASS (0 tham chiếu chết) · `check:mermaid` 215 khối 0 lỗi (qua `ba`) · `hooks.test.mjs` 49/49 · `kiem-tat-ca.ps1 -BoQuaIntegration` exit 1: bước 1–13 xanh (DB 25/25), **bước 14 68/70 — đúng số của N249/N250 (B2/Y1, có từ N210; G3 chính thức ở `dong-wp` trên Linux)**; log `artifacts/agents/tu-dong/n251-kiem-tat-ca.log` |

Commit code: `ca8883ca` (code + test, điểm xanh trước khi chạy NC); commit đóng phiên chứa testplan (mục `W21-2c2`, 16 NC có sha256), 2 ca guard, `XC-005`, handover, `07` §13, bảng chuỗi.

## 2. Chưa xong / cắt giữa

Hàng `W21-2` **chưa đạt DoD** — còn: `W21-2d` (`IShippingCarrierStatusReader` + `TryGetStatusReader` + `ShipmentReconciler` + `ShipmentReconcileOutcome`/`ReconcileResultDto` + 2 job + 2 worker + `ShippingHubWorkersOptions` + sửa `OnApplicationInitializationAsync` + `appsettings.Development.json`) · `W21-2e` (8 method app service + action `ShipmentController` + 7 quyền + `TC02b` 8→15 + `pnpm spec:snapshot`/`gen:api`). Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

## 3. Migration đã áp

Không có ở `N251` (lát không đụng schema ⇒ không `pg_dump`). Migration `20261214041701_…` của `N249` giữ nguyên trạng thái đã áp.

## 4. Quyết định mới

Không có `D-xx` mới ở `N251`. Không gọi `decider` (không có câu mở nào đảo ngược được cần quyết; các điểm lệch tài liệu đi theo nợ `ba`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `docDeviation` của `be`/`qa` chờ `ba` (chỉ chữ, đã có test khoá hành vi as-built): (a) arch §5.2 bước 3 ghi đọc lại `Shipment` **trong** `xuLy`; as-built đọc lại **trước** guard (thoát từ trong `xuLy` làm guard ghi `HoanThanh` ⇒ `TraVeKetQuaCu` mãi) — sửa chữ; (b) TC-09 SRS ghi "NÉM 0205", as-built `ProcessAsync` bắt trong `xuLy` và trả `Outcome=Rejected` (dòng `Rejected` commit); (c) `Discrepancy(StatusMismatch)` ghi cho mọi 0205 trừ `MissingCarrierReason` (SRS §12 chỉ nói "chuyển ngược/hấp thụ"); (d) `MaxEventProcessAttempts`: as-built `AttemptCount >= max`, SRS ghi "vượt"; E7 chưa chạm trần NÉM 0205 (inner = lỗi gốc) sau khi bump; (e) `ShipmentDiscrepancyFoundEto` có `ActualAmount` mà không có `ActualCurrency` (entity có cột riêng — `D-544` Q5): thêm trường hay ghi "không mang"; (f) metric `reconcile_discrepancy` chỉ đếm dòng **mới** (không đếm "thấy lại"), phát sau commit — xác nhận ngữ nghĩa | `ba` · cùng đợt nợ #1 của N250, **trước `W21-2d`** (ORCH soát `git diff -U0` theo `D-542` (4)) |
| 2 | **`DeliveryFailed` từ webhook đang luôn bị `Rejected` 0205** ở WP-21: B1 không lưu lý do hãng ở cột nào, Processor đọc `Reason` qua `ParseAsync` của verifier trên `RawPayloadMasked`; 0 verifier thật ⇒ không có lý do ⇒ fail-closed. Test khoá 5 ca. Cần `ba` chốt thêm cột lưu lý do (migration expand-only, lát sau) hay chấp nhận tới khi có verifier thật (Q1) | `ba` · trước release |
| 3 | `XC-005` §5.1 dòng `shipping_webhook_received_total` (~236) còn ghi "5 giá trị còn lại là kết quả xử lý B2 — chưa có" nhưng nhãn `applied`/`stale`/`pending_confirmation`/`rejected` đã phát; `ba` chưa kiểm từng nhãn (ngoài lệnh hẹp) | `ba` · cùng đợt #1 |
| 4 | Chưa test: "vận đơn biến mất giữa bước 0 và đọc lại" (không dựng được cửa sổ đua mà không sửa code); chưa NC cho điểm phát metric `discrepancy` (script đòi đúng 1 lần xuất hiện) | `qa` · `W21-4` |
| 5 | Nợ còn lại của N250: #2 (3 metric còn `ChuaCoNoiPhat` ⇒ gỡ ở `W21-2d`), #3 (`WebhookIpAllowlist` chỉ `ghn`/`ghtk`; `Webhook:HashToken` chưa vào options), #6 (`SystemController.Ping` ngoài phép quét `AllowlistCongKhaiTests`) | `be`/`qa` · như N250 |
| 6 | Nợ cũ N249 còn mở: #1/#2 (`shp-002` §5.2 `ActualCurrency`, `ActualStatus` nullable) · #3 P3 #18 trước `W21-2e` · #5 `be` không có vùng ghi `test/**` ⇒ gọi `be` rồi `qa` · #6 không cách ly worktree · #7 P10/P4, Q1/Q2 giả lập, `D-538`, hàng đợi xem lại 425+ | như N249 |
| 7 | Quy mô lát: code ~790 dòng (processor 473 + mapper 64 + writer 139 + ETO 115, chưa tính factory/telemetry) vượt ước ~500 của arch §7 — không vi phạm PR vì PR xếp chồng mở cuối chuỗi, nhưng `W21-2d` (~600) nên chia 2 lượt `be` từ đầu | ORCH · `W21-2d` |
| 8 | `be` chạy tiền cảnh 3 lượt (2 + 1 sửa E7), `qa` 2 lượt + 0 chạm trần (tách đôi từ đầu hiệu quả — đóng nợ N250 #10). Hook báo "thiếu khối JSON" cho `be`/`qa`/`ba` là dương tính giả (khối JSON có ở cuối thông điệp) | ORCH |

**Chờ người:** không có câu mới cần người trả lời ở phiên này.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W21-2` → mở lại `W21-2` (lát `W21-2d`).**

- `PH next` sẽ trả `W21-2` (🟨). Trước hết gọi `ba` **một lượt** sửa chữ các `docDeviation` nợ #1/#3 (+ nợ #1/#2 của N249 nếu chưa) rồi ORCH soát `git diff -U0` (`D-542` (4)); nợ #2 (cột lý do hãng) xin `decider` nếu `ba` trả `openQuestions`.
- Làm `W21-2d` theo `SHP-002-arch.md` §3.4, §5.3, §5.4, §6, §7 (hàng `W21-2d`): reader + `TryGetStatusReader` + `ShipmentReconciler` (khoá do bên gọi giữ; bắt `23505` `UX_ShpShipmentEvents_…` theo tên — lớp hai `D-540`) + `ShipmentReconcileOutcome`/`ReconcileResultDto` + 2 job + 2 worker + `ShippingHubWorkersOptions` + `appsettings.Development.json`; TC-05, 08, 18, 19, 20, 21, 27, 30, 31, 33, 38, 40, 42, 43, 50, phần job TC-39/45/53 + NC bỏ `catch` theo tên ⇒ TC-53(e) đỏ. Gỡ 3 metric còn lại khỏi `ChuaCoNoiPhat` (qua `ba` cho `XC-005`; `be` không ghi tài liệu).
- Thứ tự gọi vai: `be` **chia 2 lượt** (không `test/**`, không ghi `XC-005`) → `qa` **tách 2 lượt** (test; rồi NC bằng `negative-control.ps1` sau khi ORCH commit điểm xanh + testplan) → ORCH chạy lại build (**đếm warning = 8**) / unit / integration → commit → push. `be`/`qa` **không** cách ly worktree. Không mở controller `[AllowAnonymous]` (P10).
- Baseline mang theo: build 0 error/8 warning · unit **4873** · integration lọc `ShippingHub`+`PostgreSqlSchema` **254** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 14 68/70 (B2/Y1). Số ca chỉ tăng.

```text
Trạng thái phiên: DỞ DANG W21-2 → mở lại W21-2 (lát W21-2d).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code của `N251` = `ca8883ca`; commit đóng phiên nằm ở `git log -1` · đã đẩy `origin` (xem câu trả lời cuối).
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N251) | Ghi chú |
|---|---|---|
| `be` | 1 + 2 lần `SendMessage` | lượt 1 (ETO + mapper + writer), lượt 2 (Processor), lượt 3 sửa E7 theo lỗi `qa`; 0 ngoài vùng, 0 tệp `test/**`, 0 ghi `XC-005` |
| `qa` | 1 + 1 lần `SendMessage` | lượt 1 test (phát hiện lỗi E7), lượt 2 NC-23…38 + testplan + 2 ca guard; 0 chạm trần, 0 ngoài vùng |
| `ba` | 1 | chỉ `XC-005` §5.1 (3 dòng) |
| ORCH | — | `PH`, baseline, chạy lại build/unit/integration/testplan/kiem-link/hooks/kiem-tat-ca, handover, commit + push |
| Khác (`arch` `docrev` `decider` `fe` `rev` `ops`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (1 lần hook chặn ORCH ghi `XC-005` ⇒ giao `ba`, đúng luật). Cảnh báo hook: 3 dương tính giả "thiếu khối JSON". Hạn mức `/usage`: chưa đo.

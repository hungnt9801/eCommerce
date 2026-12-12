# Handover N226 — WP-31 / hàng `W31-2` (chuỗi `gd3-2`) — F3 BE lát `2c` lượt ③ (worker · probe · metric · ETO · `gen:api` · `route-check`) — XONG

> Phiên `N226` · chuỗi `gd3-2` · WP-31 · hàng `W31-2` (`loai=code`, `F3 BE`; vai ORCH · be · qa · decider) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12/12/2026.
> Hàng `W31-2` **xong**: lát `2c` đủ ba lượt (① đọc · ② ghi · ③ worker/probe/metric/ETO). `kiem-tat-ca.ps1` exit 0 trên worktree sạch. Kế: `W31-3` (F3 FE) — **nhưng đọc §5 #1–#2 trước**.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** · unit **3448** · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS · `__EFMigrationsHistory` mới nhất `20261212003706_Added_Loyalty_Points` (không đổi) | — |
| Lượt ③a (`be`+`qa`) | `IOrderExistenceProbe` (`Sales.Application.Contracts`) + `OrderExistenceProbe` chỉ đọc (`Sales.Application`, đơn xoá mềm vẫn tính là tồn tại) · `LoyaltyExpiryWorker`/`Job` + `LoyaltyOrphanRedemptionWorker`/`Job` + `LoyaltyJobGate` + `LoyaltyWorkersOptions` (`Loyalty:Workers:Enabled=false`: tắt thì **không đăng ký worker nào**) · auto-void TẮT ⇒ 0 ghi kể cả vết guard. `qa` lộ **2 DEFECT P1** khi chạy PostgreSQL thật (unit in-memory không thấy): guard idempotency và probe gọi ngoài UoW ⇒ `ObjectDisposedException` ⇒ **cả hai job không bao giờ chạy được**; `be` sửa (bọc `Begin(requiresNew, isTransactional:false)` quanh guard; UoW chỉ-đọc quanh probe). Ca kiến trúc `BR018_…` sửa **hẹp**: đúng một ngoại lệ đích danh `Sales.Application.Contracts` (`D-490` (2)(ii)), cấm tham chiếu `Sales.Application`/`Sales.Domain`. Unit **3448 → 3497** (+49), integration Loyalty **114 → 119** (+5), **11 negative control** (NC-50…60) | `bf64a5cb` |
| Lượt ③b (`be`+`qa`+`decider`) | 7 tên metric vào `eCommerceMetricNames` + `All` (40 → 47) · `LoyaltyTelemetry` (mọi hàm không ném, nuốt lỗi + `Warning`; counter phát **sau commit** qua `uow.OnCompleted`) · 4 ETO `INotificationEvent` (`onUnitOfWorkComplete:true, useOutbox:true`, **không** đổi số dư) · `LogWarning [LOY-RECON]` (tenant, không `customerId`). 2 ca cũ sửa hẹp (`MetricsTests` thêm hậu tố `_difference`/`_soon`; `RepVanHanhTests` 40 → 47). Unit **3497 → 3538** (+41), integration Loyalty **119 → 121** (+2, outbox thật), **14 negative control** (NC-61…74) | `efc830b7` |
| `D-501` (`decider`) | 6 câu mở của `be`: **không remap `Customers:0018`** (giữ 409 + metric + `Critical`); `loyalty_points_earned_total` = `Counter<long>` đếm bút toán; `orphan{skipped}` = nhịp bỏ vì khoá bận; ETO `ExpiringSoon` khai-chưa-phát; POS `OrderId = RetailBillId`; gauge đối soát + log `[LOY-RECON]`. `check-agent-artifact.ps1 -Kind decision -Id D-501` exit 0 | `efc830b7` |
| `gen:api` (ORCH) | Snapshot từ Host thật (`SWAGGER_URL`): `openapi.v1.json` **+865** dòng (`--patience`; so JSON đã parse: **+8 path, +16 schema, 0 đổi/xoá**) · `schema.d.ts` **+503**, chỉ 8 path `/api/v1/loyalty/*` · `pnpm typecheck` exit 0 · bước [13] của cổng "KHÔNG đổi" | `a96168e1` |
| `route-check` (ORCH, Host thật) | Boot Host với module Loyalty: health 200, 0 lỗi Loyalty trong log. **8 route** `/api/v1/loyalty/*` + **10 route ABP** `/api/app/loyalty/*` (gồm `POST redeem`, `POST {id}/void`, `POST {id}/approve-adjustment`, `{id}/reject-adjustment`, `balance/{customerId}`, `reconciliation/{customerId}` — khác chuỗi arch §3.4). Không có route `loyalty-earn-gateway`. **20/20 lời gọi không token**: 18 route thật ⇒ **401**; `POST /api/v1/loyalty/redeem` và `…/{id}/void` ⇒ 404 (không có ở v1, đúng thiết kế). Ma trận 403 (có token, thiếu quyền) **chưa đo trên Host thật** (không có thông tin đăng nhập) — dựa vào `[Authorize]` cấp class + từng method và ca integration `PostgreSqlLoyaltyHttpGhiTests` | — |

**Số đo cuối (ORCH tự chạy lại):**
- `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** (bằng baseline, **0 warning mới**) · `dotnet test test/eCommerce.Tests` **3538/3538** (baseline 3448, **+90**) · `dotnet test test/eCommerce.IntegrationTests --filter Loyalty` **121/121** (5 phút 1 giây).
- **`pwsh -File tools/kiem-tat-ca.ps1` exit 0 — 15/15 bước · 1 302,8 s**, trên **worktree sạch** tại `a96168e1` (công thức memory `ui-chain-clean-worktree-gate`): build 0 error · unit **3538** · **integration 477/477** (baseline `N225` 470, **+7**; 14 phút 24 giây) · mermaid 215/0 · probe công tài liệu XANH · FE typecheck 0 lỗi · lint 0 error/1 warning · Storybook build · i18n 1845 = 1845 · `gen:api` không đổi · DB **25/25** · test cổng **76/76**. Bundle bỏ qua trên Windows (`D-335`).
- Cùng cổng chạy trên checkout chính: bước 1–14 xanh, **bước [15] 74/76** — hai ca `B2` + `Y1` (nợ có từ `N210`, `handover-n223.md` §1; 0 tệp `tools/` đổi ở phiên này; worktree sạch cho 76/76).
- `check-agent-artifact.ps1 -Kind testplan` exit 0 (24/24 BR) · `-Kind decision -Id D-501` exit 0 · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 (`.claude/**` không đổi).
- **Negative control chính thức (`negative-control.ps1`, sau commit):** `N226-NC-A` (bỏ điều kiện grace của job mồ côi → 5+ ca `BR023_Grace_*` đỏ) và `N226-NC-B` (ETO `useOutbox:false` → 8 ca đỏ): cả hai **đỏ → khôi phục xanh**, log đỏ có `error CS` = 0 (đỏ do test thật). Cộng 25 đột biến của `qa` (NC-50…74, script tạm vì tệp lúc đó chưa commit, SHA trước = sau).

Diff phiên (không tính `packages/api-client`): mã sản phẩm **+1 549/−29** (18 tệp; vượt ~600 vì hai lượt `be` ≈ 823 + 660 dòng, phần lớn tệp mới + chú thích), test **+2 608** (qa), docs **+186**. **0 migration.**

## 2. Chưa xong / cắt giữa

Không có việc dở của `W31-2`. Còn nằm ngoài hàng này (đã ghi nợ có chủ, §5):
- `TC-28` phần quét reflection mọi `*AppService` ghi (chỉ phần job mới đã phủ) — `W31-4`.
- `TC-49`/`TC-16`/`TC-50`, ca 2 process thật + Redis chung, ca đa tenant trong cùng lượt — `W31-4`.
- `ExpiringSoon` (ETO + gauge) khai-chưa-phát (`D-501` Q1).

## 3. Migration đã áp

Không có. DB dev giữ `20261212003706_Added_Loyalty_Points` (dump `artifacts/pg-dump/N223-W31-2.dump`). Không `migrations add`, không `pg_dump` mới (Host chỉ khởi động ngắn để `route-check`/snapshot, không ghi dữ liệu; mọi test integration dùng Testcontainers).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-501` | `TẠM CHỐT (DEC)` | Metric + ETO của `LOY-001`: giữ `Customers:0018` (không remap `0001`); `loyalty_points_earned_total` đếm bút toán (`Counter<long>`); `skipped` = khoá bận; `ExpiringSoon` khai-chưa-phát; POS `OrderId = RetailBillId`, `Reversed.Points` mang dấu; log `[LOY-RECON]` khi đối soát toàn tenant lệch. `reviewBefore = rev lát W31-2c ·` đồng bộ SRS as-built của `ba` trước `W31-4` · mở `WP-30 SAL-006` · release. Việc kèm cho `ba`: SRS §5 (:209), §7.1, §12 (:655), §13; `arch` §8.2 |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **🚨 Gateway kho POS/trả hàng mở route công khai, KHÔNG có `[Authorize]` — pre-existing, ngoài `LOY-001`, cần người xem trước release.** `route-check` thấy `POST /api/app/pos-stock-gateway/xuat-ban-le/{warehouseId}`, `…/nhap-hang-tra/{warehouseId}`, `POST /api/app/customer-return-gateway/nhap-hang-khach-tra/{warehouseId}` (ABP tự sinh từ `PosStockGateway`/`CustomerReturnGateway` — `modules/Inventory/eCommerce.Inventory.Application/`, không có `[Authorize]`). Gọi **không token** với body `{}` ⇒ **400** (không phải 401): yêu cầu qua được xác thực và dừng ở validate. **Chưa gửi body hợp lệ** (sẽ ghi sổ kho DB dev) nên chưa chứng minh ghi được, nhưng đây đúng nợ `N222` §5 #3 và nó **đã được xác nhận là có thật**. Khuyến nghị: người/`decider` giao một hàng sửa cho chủ Inventory/POS (`[Authorize]` + permission hoặc `[RemoteService(false)]`) **trước release**; **không** thuộc phạm vi WP-31 (CLAUDE.md §5: không tự thêm việc ngoài lộ trình). Cùng họ với `0018`/`0005` của Loyalty: Loyalty **không** lộ cổng (không route `loyalty-earn-gateway`).
2. **BA/ARCH đồng bộ tài liệu — chặn mở `W31-4`** (gộp `N225` §5 #1 + lượt này). `ba` (SRS) / `arch` (`-arch.md`) ghi as-built:
   - (a)–(f) của `N225` §5 #1 (`D-499`/`D-500`, thứ tự khoá, `PreviewRedeemDto`, route reconciliation, map `0008`/`0013`/`0014`, vị trí seeder, `reject` không có cột `reason`).
   - (g) `D-501`: SRS §5 (:209) + §12 (:655) "ném nguyên `Customers:0018` (409)" (không ánh xạ); §7.1 ghi chú `OrderId`/`Points` có dấu/`Currency`; §13 định nghĩa `skipped`, đơn vị `{entry}` của `earned_total`, ngữ nghĩa gauge (giá trị ghi sau đè giá trị trước), `ExpiringSoon` "chưa phát ở WP-31"; arch §8.2 ghi cho `WP-30 SAL-006` "client coi `0018` như `0001`" + nợ trường `SourceType` additive trước consumer đầu tiên.
   - (h) **Route thật của ABP khác arch §3.4:** `POST /api/app/loyalty/redeem`, `POST /api/app/loyalty/{id}/void`, `…/{id}/approve-adjustment`, `…/{id}/reject-adjustment`, `GET …/balance/{customerId}`, `GET …/reconciliation/{customerId}` (+ 8 route v1). `redeem`/`void` **có** route công khai (đã có `[Authorize]` ⇒ 401 không token) dù không ở v1 — FE (`W31-3`) chỉ dùng `/api/v1/loyalty/*` (đã có trong `schema.d.ts`).
   - (i) Mục "Trạng thái triển khai" ở cuối SRS **chỉ có hàng ③a/③b** (lượt ①② chưa ghi) — `ba` bổ sung. Hook `canh-bao` báo "ghi ngoài vùng" cho SRS ở lượt ③a là **dương tính giả**: `be` chỉ tạo mới mục "Trạng thái triển khai" ở cuối tệp (đúng `feature-pipeline` F3), không đụng thân SRS.
3. **Trần % redeem chưa có đường nào áp** (POS A1 lẫn `/redeem`) — nợ có chủ `WP-34 ACC-001`/`WP-30 SAL-006`, **chặn release** (`D-500`).
4. **OBS của `qa` (không chặn):** `OBS-3b-1` gauge `loyalty_reconciliation_difference` có 3 chỗ ghi (quét tenant = Σ\|lệch\|; `LoyaltyAdjustmentWriter`/`LoyaltyEarnGateway` ghi `Shortfall` giao dịch) — giá trị ghi sau cùng thắng, nguồn cảnh báo chính là log `[LOY-RECON]`; `OBS-3b-2` hai ETO cùng giao dịch (A1 tiêu + tích, A2 `VoidRedeem` + `Reversal`) chung `AggregateVersion` ⇒ consumer không suy được thứ tự (chưa có consumer); `OBS-3b-3` `Logger` đối soát qua `LazyServiceProvider`.
5. **Job:** `Loyalty:Workers:Enabled=false` mặc định ⇒ chưa có bằng chứng chạy job trong Host thật (chỉ Testcontainers + `Workers/**` unit). Bật cờ ở môi trường nào cũng phải `rev` xem; job đối soát định kỳ theo tenant (`D-501` Q6) và job nhắc hết hạn `ExpiringSoon` là nợ `ops`/`arch` **trước release** nếu tenant bật `PointExpiryDays > 0`.
6. **Idempotency `redeem`/`adjust`** (`N225` §5 #3): bản ghi `DangXuLy` commit ngay; tiến trình chết giữa commit lõi và `HoanThanh` ⇒ retry nhận `Messaging:0002` tới khi hết hạn — `rev` xem lại. Nay cùng họ với DEFECT-3a-1 (guard cần UoW sống) — `rev` kiểm mọi nơi gọi `IIdempotencyGuard` ngoài request.
7. **Còn nguyên:** `N225` §5 #2, #4–#6 (trần %; test hoãn sai tenant/2 process/NC integration/Production bỏ `appsettings.Development.json`; `IClock` cho `LoyaltyEarnGateway`; N+1 reconciliation, `Customers:0003` 403), nợ `N224` §5 #2–#9, `N222` §5 #2/#4, `B2`/`Y1` của `test-cong-kiem` (chủ `ops`/người, từ `N210`; chỉ lộ trên checkout chính — worktree sạch 76/76).
8. **Dọn dẹp:** `D:\scratch-n225` (bản sao ngoài repo từ `N225`, `rm -rf` bị chặn) — **người xoá**; tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked, không `git add`. Worktree gate `eCommerce-n226` + nhánh `gate/wp31-n226` **đã dọn**, `tools/node_modules` còn nguyên.
9. Hàng rào agent: cảnh báo "thiếu khối JSON cuối" ở `be`/`qa` là **dương tính giả** (mọi báo cáo đều có khối JSON — cùng mẫu `N221`–`N225`). `qa` lượt ③a/③b: 61 lượt tool mỗi lần (chạm trần ~60) nhưng báo cáo đã ghi sớm theo dặn.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Gateway kho POS/trả hàng (`/api/app/pos-stock-gateway/*`, `/api/app/customer-return-gateway/*`) mở route không `[Authorize]` (400 thay vì 401 khi không token) — giao hàng sửa cho chủ Inventory/POS? | **Giao** một hàng nhỏ (`[Authorize]` cấp class + permission, hoặc `[RemoteService(false)]`) trước release; **chặn release** | đã đo, ghi §5 #1, không đụng Inventory, không gửi body hợp lệ | dán sau `/chay-phien-code chuoi=gd3-2` ở phiên kế |
| 2 | Xoá `D:\scratch-n225` và tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 3 | Lưu lý do `reject` bằng cột mới (migration lát sau) hay chỉ log/audit? | **Chỉ log/audit** tới khi FE (`W31-3`) cần hiển thị | `reject` bắt buộc `reason`, ghi log + audit | `decider` nếu `W31-3` đòi |
| 4 | Câu cũ `N220`/`N224`/`N225` (PR nháp `tich-hop/gd3-2` → `main`; `.claude/scopes.json` cho `be` ghi `test/**`?) | như `N224` | — | như `N224` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W31-2` → mở `W31-3` (F3 FE) — sau khi `ba`/`arch` đồng bộ as-built (§5 #2) nếu `W31-3` cần số liệu route.**

- `PH next` trả `W31-3`; `PH start -Id W31-3`. Đầu phiên: baseline (build 0 error / 8 warning, unit **3538**, `hooks` 49/49), kiểm `__EFMigrationsHistory`; **không** `migrations add`.
- `W31-3` chỉ dùng `/api/v1/loyalty/*` (đã trong `schema.d.ts`: `balance`, `ledger`, `preview`, `adjustments`, `adjust`, `adjustments/{id}/approve|reject`, `reconciliation`); **không** có `redeem`/`void` ở v1 (`D-500` Q2: bề mặt khách là nợ `WEB-*`).
- Trước `W31-4` bắt buộc: `ba` + `arch` đồng bộ §5 #2; DOCREV kiểm nhanh. Trả lời §5 #1 nếu muốn giao hàng sửa gateway kho.

```text
Trạng thái phiên: XONG W31-2 → mở W31-3 (F3 FE).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `bf64a5cb` (③a) · `efc830b7` (③b + `D-501`) · `a96168e1` (`gen:api`) đã push; commit đóng phiên + push — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-2` **không** phải hàng `dong-wp` ⇒ không đẩy. **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `be` | 2 lượt (③a, ③b) + 2 `SendMessage` (sửa DEFECT-3a-1/2; thêm `[LOY-RECON]`) | 0 ghi ngoài vùng thật; 1 cảnh báo SRS dương tính giả (§5 #2 (i)); lượt ③a diff ≈ 823, ③b ≈ 660 dòng (vượt ~600, phần lớn tệp mới) |
| `qa` | 2 lượt (③a, ③b) | 0 ghi ngoài vùng; ③a lộ 2 DEFECT P1 bằng PostgreSQL thật; 11 + 14 đột biến đỏ→xanh |
| `decider` | 1 | `D-501` (6 câu) |
| ORCH | — | `PH`, baseline, tự đo lại build/unit/integration sau **mỗi** lượt, `route-check`, snapshot + `gen:api`, cổng nhẹ trên worktree sạch, 2 negative control chính thức, commit/push, handover |

Số lần chặn dừng: 0 (cảnh báo "thiếu JSON": dương tính giả). Ngoài vùng lọt: 0. Hạn mức `/usage`: chưa đo.

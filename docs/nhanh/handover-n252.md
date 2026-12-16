# Handover N252 — WP-21 / hàng `W21-2` (chuỗi `gd3-2`) — F3 BE `SHP-002`: lát `W21-2d0` (3 CHECK + ETO `ActualCurrency`) XONG — DỞ DANG hàng `W21-2`

> Phiên `N252` · chuỗi `gd3-2` · WP-21 · hàng `W21-2` (`loai=code`, bước `F3 BE`, mã `SHP-002`, vai ORCH · `ba` · `decider` · `arch` · `be` · `qa`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 14/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ CS8604) · `dotnet test test/eCommerce.Tests --no-build` 4873 pass · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| `ba` (đối chiếu hẹp, nợ N251 #1/#3 + N249 #1/#2) | SRS `shp-002` → v0.4.9: sửa chữ as-built điểm A–I (đọc lại `Shipment` trước guard; `0205` bắt trong `xuLy` ⇒ `Rejected`; `Discrepancy(StatusMismatch)` mọi `0205` trừ `MissingCarrierReason`; trần `≥` + `RejectedExhausted`; metric `reconcile_discrepancy` chỉ đếm dòng mới; `ActualStatus` nullable + cột `ActualCurrency`); `XC-005` §5.1 dòng `shipping_webhook_received_total` (6/7 nhãn đã phát, còn `unmatched` ⇒ `W21-2d`) |
| `decider` | **`D-545`** (`TẠM CHỐT`): Q12 (b) có điều kiện — không thêm cột lý do, vì B1 từ chối `not_configured` khi chưa có verifier thật nên 0 webhook tới B2 ở WP-21; ca hợp đồng "parse thân đã che" gắn WP verifier thật đầu tiên · Q13 (a) — làm ở lát riêng `W21-2d0` (đã đo DB dev: `ShpDiscrepancies`/`ShpShipmentEvents`/`ShpShipments` 0 dòng) |
| `arch` | `SHP-002-arch.md`: áp bảng sửa chữ (A, A', C, D, D', E, F, §5.6 `Unchanged`, I theo D-545); hàng `W21-2d0` ở §7 + §4.2; **S25 chọn (b): `ShipmentReconcileOutcome.NotEligible = 6`** (DTO-only, bước 1b của đường tay §5.3 kiểm trước khoá/guard: `!IsActive(Status)` hoặc `ProviderTrackingCode` rỗng ⇒ 0 khoá, 0 guard, 0 gọi hãng, đếm giữ, `RunId = null`; vị từ dùng chung với bộ lọc job B3). Không cần `D-xx` mới (không chạm tiền/tồn/bất biến DB) |
| `ba` lượt 2 | SRS → v0.4.10 (Q12 Closed, S25 vào §6.1/TC-53 (f)(g)/§10) rồi v0.4.11 (Q13 Closed, ⬜→✅ 3 CHECK + ETO) |
| `be` `W21-2d0` | `ShippingHubConsts.CheckNames` +3 hằng · `ShippingHubDbContextModelCreatingExtensions` 3 `HasCheckConstraint` (SQL đúng chữ D-544) · `ShipmentDiscrepancyFoundEto.ActualCurrency` (cuối lớp) + `ShipmentEtoFactory` chép · migration **do EF sinh** `20261214091433_Added_ShippingHub_DiscrepancyChecks` (Up 3 `AddCheckConstraint`, Down 3 `DropCheckConstraint`, snapshot chỉ khối 3 CHECK). Lệnh sinh dùng `--startup-project src/eCommerce.DbMigrator` (Host không tham chiếu `EntityFrameworkCore.Design` — skill `ef-migration-postgres` ghi Host, cần sửa chữ) |
| `qa` `W21-2d0` | unit **4873 → 4879** · integration (lọc `ShippingHub`+`PostgreSqlSchema`) **254 → 285**; sinh lại `Assets/schema.sql` (+12 dòng), `RangBuocChuaAnhXa.txt` +3, nâng hằng khoá cứng (12→15 CHECK `Shp*`, TC-41(a) 1→2 dòng lịch sử), ca migration tĩnh/động/`DbMigrator` thật |
| Negative control | **NC-39, 39b, 40, 40b, 41, 42** (6 đột biến) bằng `negative-control.ps1` từ PowerShell sau commit điểm xanh — đỏ do assert (0 `error CS`) → xanh; sha256 tệp đích trước = sau; bảng + sha256 ở mục `W21-2d0` của `docs/tests/SHP-002-testplan.md` |
| ORCH chạy lại (không tin số vai) | build **0 error / 8 warning** · `dotnet test test/eCommerce.Tests --no-build` **4879/4879** · integration **285/285** (5 m 18 s) · `check-agent-artifact.ps1 -Kind testplan` **DAT** (BR 14/14) · `-Kind decision` **DAT** · `kiem-link-tai-lieu.ps1` **PASS** (0 tham chiếu chết) · `check:mermaid` 215 khối 0 lỗi · `hooks.test.mjs` **49/49** · DB dev sau `DbMigrator`: đúng 3 CHECK trên `ShpDiscrepancies`, lịch sử migration mới nhất `20261214091433_…` |

Commit: `8fa4ca19` (docs: sửa chữ as-built + `D-545`), `8bbc6b71` (code + test + migration, điểm xanh trước NC); commit đóng phiên chứa testplan (NC-39…42), SRS v0.4.11, arch, 07 §13, bảng chuỗi, handover.

## 2. Chưa xong / cắt giữa

Hàng `W21-2` **chưa đạt DoD** — còn: `W21-2d` (`IShippingCarrierStatusReader` + `TryGetStatusReader` + `ShipmentReconciler` + `ShipmentReconcileOutcome` (enum 0…**6** gồm `NotEligible`) / `ReconcileResultDto` + 2 job + 2 worker + `ShippingHubWorkersOptions` + sửa `OnApplicationInitializationAsync` + `appsettings.Development.json`) · `W21-2e` (8 method app service + action `ShipmentController` + 7 quyền + `TC02b` 8→15 + `pnpm spec:snapshot`/`gen:api`; kèm bước 1b S25). Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit. Lý do cắt: điểm xanh sau `W21-2d0` (có migration đã áp + NC xong) và `W21-2d` ~600 dòng cần 2 lượt `be` + 2 lượt `qa` — không nhồi vào cuối phiên.

## 3. Migration đã áp

`20261214091433_Added_ShippingHub_DiscrepancyChecks` đã áp lên DB dev bằng `dotnet run --project src/eCommerce.DbMigrator` (không dùng `dotnet ef database update`). **`pg_dump` trước khi áp:** `artifacts/pg-dump/N252-W21-2d0.dump` = **4101820 byte** (gitignored). Expand-only (chỉ thêm CHECK; bảng đích 0 dòng). Đường lùi: `Down()` 3 `DropCheckConstraint`, hoặc khôi phục dump. Ghi chú: `DbMigrator` in cảnh báo "MÔI TRƯỜNG: Production" vì biến môi trường `ASPNETCORE_ENVIRONMENT` không đặt trên máy dev — DB đích vẫn là `localhost:5433` (dev).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-545` | `TẠM CHỐT (DEC, uỷ quyền)` — `reviewBefore`: `W21-2d0`/`dong-wp` WP-21/WP verifier thật đầu tiên/release | Q12 (b) có điều kiện; Q13 (a) lát `W21-2d0` |

S25 (`NotEligible`) do `arch` chọn theo `D-542` (4)(b), ghi ở `SHP-002-arch.md` §9.1 — không có dòng `D-xx` riêng. Dòng hàng đợi xem lại thêm ở `docs/agents/hang-doi-xem-lai.md` (426 mục).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **S25 đổi hành vi** `TriggerReconcileAsync`: SRS (v0.4.10) đã áp; trước khi `be` code `W21-2e` cần DOCREV kiểm nhanh phần S25 (`D-542` (4)(e)) — chưa gọi `docrev` ở N252 | ORCH · trước `W21-2e` |
| 2 | XML doc lớp `ShipmentDiscrepancyFoundEto` (`ShipmentDeliveryEtos.cs:95`) còn câu cũ "hợp đồng §7.1 chưa liệt kê ⇒ docDeviation chuyển ba" (đã lỗi thời, thuần chữ) | `be` · lượt đầu `W21-2d` |
| 3 | Skill `ef-migration-postgres` ghi startup-project của `migrations add` là `HttpApi.Host` — thực tế phải `DbMigrator` (Host thiếu `EntityFrameworkCore.Design`) | người/`ops` · sửa `.claude/**` ngoài vùng vai |
| 4 | Hook "thiếu khối JSON" cho `ba`/`arch`/`qa`/`be` là dương tính giả (có khối JSON ở cuối báo cáo); `arch` chạm trần 30 lượt một lần (lượt đầu 3 việc) — nên giao `arch` tối đa 2 việc/lượt | ORCH |
| 5 | Chưa có `docrev` cho SRS v0.4.9–0.4.11 + arch sau sửa as-built (chỉ `check-feature-doc` DAT + kiểm link); các sửa là chữ-theo-code có test khoá, nhưng S25 là hành vi mới | ORCH · cùng #1 |
| 6 | Nợ còn lại: N251 #4 (ca "vận đơn biến mất giữa bước 0", NC điểm phát `discrepancy`) · N251 #5/N250 #2,#3,#6 (3 metric `ChuaCoNoiPhat` gỡ ở `W21-2d`; `WebhookIpAllowlist` chỉ `ghn`/`ghtk`; `SystemController.Ping` ngoài phép quét) · N250 #1 (`normalizedName`, `VerifyAsync` trong `Change(tenant)`) · N249 #3 (P3 #18 — **nay đã có S25**) · #7 P10/P4, Q1/Q2 giả lập, `D-538`, hàng đợi xem lại 426 | như N249–N251 |
| 7 | `unmatched` (nhãn `shipping_webhook_received_total`) chưa có nơi phát — chờ `W21-2d` | `be` · `W21-2d` |

**Chờ người:** không có câu mới cần người trả lời ở phiên này (Q12/Q13/S25 đều đảo ngược được, đã `decider`/`arch` xử lý).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W21-2` → mở lại `W21-2` (lát `W21-2d`).**

- `PH next` sẽ trả `W21-2` (🟨). Trước hết (tuỳ chọn, rẻ) gọi `docrev` kiểm nhanh phần S25 (SRS §6.1/TC-53 + arch §5.3 bước 1b) — nợ #1; rồi làm `W21-2d` theo `SHP-002-arch.md` §3.4, §5.3, §5.4, §6, §7 (hàng `W21-2d`).
- `W21-2d` — `be` **chia 2 lượt** (lượt 1: reader + `TryGetStatusReader` + `ShipmentReconciler` + `ShipmentReconcileOutcome` 0…6 + `ReconcileResultDto` — bắt `23505` `UX_ShpShipmentEvents_…` theo tên, khoá do bên gọi giữ (`D-540`); lượt 2: 2 job + 2 worker + `ShippingHubWorkersOptions` + `OnApplicationInitializationAsync` + `appsettings.Development.json` + gỡ 3 metric khỏi `ChuaCoNoiPhat`; không `test/**`, không ghi `XC-005`) → `qa` **tách 2 lượt** (test; rồi NC bằng `negative-control.ps1` sau khi ORCH commit điểm xanh) → `ba` đổi `XC-005` §5.1 (3 metric ⏳→✅, `unmatched`) → ORCH chạy lại build (**warning = 8**) / unit / integration → commit → push. Test: TC-05, 08, 18, 19, 20, 21, 27, 30, 31, 33, 38, 40, 42, 43, 50, phần job TC-39/45/53 + NC bỏ `catch` theo tên ⇒ TC-53(e) đỏ. `be`/`qa` **không** cách ly worktree; gọi tuần tự (không song song). Không mở controller `[AllowAnonymous]` (P10). Không cần migration ở `W21-2d`.
- Baseline mang theo: build 0 error/8 warning · unit **4879** · integration lọc `ShippingHub`+`PostgreSqlSchema` **285** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 14 68/70 (B2/Y1; đo ở N251, N252 chưa chạy lại vì lát chỉ thêm CHECK/ETO). Số ca chỉ tăng.

```text
Trạng thái phiên: DỞ DANG W21-2 → mở lại W21-2 (lát W21-2d).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code của `N252` = `8bbc6b71` (trước đó `8fa4ca19` docs); commit đóng phiên nằm ở `git log -1` · đã đẩy `origin` (xem câu trả lời cuối).
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N252) | Ghi chú |
|---|---|---|
| `ba` | 3 (1 đối chiếu rộng, 1 áp D-545 + S25, 1 đóng Q13) | 0 ngoài vùng; bị chặn ghi `*-arch.md` (đúng luật) ⇒ chuyển `arch` |
| `decider` | 1 | `D-545` (Q12, Q13) |
| `arch` | 1 + 3 lần `SendMessage` | lượt đầu chạm trần 30 lượt (đã nộp sau nhắc); 0 ngoài vùng |
| `be` | 1 | `W21-2d0`; 0 ngoài vùng, 0 `test/**`, không áp migration |
| `qa` | 1 + 1 lần `SendMessage` | test (lượt 1) rồi NC-39…42 (lượt 2); 0 chạm trần, 0 ngoài vùng; sinh lại `schema.sql` + sửa `RangBuocChuaAnhXa.txt` (tài sản test) |
| ORCH | — | `PH`, baseline, `pg_dump` + `DbMigrator`, chạy lại build/unit/integration/testplan/kiem-link/hooks, handover, commit + push; xoá tệp inbox bàn giao của `ba` sau khi `arch` áp xong |
| Khác (`docrev` `fe` `rev` `ops`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0. Cảnh báo hook: 5 dương tính giả "thiếu khối JSON" (`arch` ×2, `qa`, `ba` ×2, `be`; khối JSON có ở cuối báo cáo). Hạn mức `/usage`: chưa đo.

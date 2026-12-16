# Handover N254 — WP-21 / hàng `W21-2` (chuỗi `gd3-2`) — F3 BE `SHP-002`: lát `W21-2e` (8 method app service + controller + 7 quyền + OpenAPI) code + unit XONG — DỞ DANG hàng `W21-2` (còn integration + NC)

> Phiên `N254` · chuỗi `gd3-2` · WP-21 · hàng `W21-2` (`loai=code`, bước `F3 BE`, mã `SHP-002`, vai ORCH · `docrev` · `ba` · `arch` · `decider` · `be` · `qa`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 14/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ) · `dotnet test test/eCommerce.Tests --no-build` 4935 pass · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| `docrev` vòng 6 (nợ N253 #1) | `DOC-OK` · 0 P1 · **1 P2 (#34)** · 9 P3 (#33–#42); `check-agent-artifact.ps1 -Kind docreview` DAT (ORCH chạy lại) |
| `ba` | SRS `shp-002` v0.4.12 → **v0.4.13** (#34 TC-53 (f)(g) mức app service ⇒ `W21-2e`; #33 hai đường `NotEligible` muộn; #41 ngoại lệ "luôn ++"; #39/#40/#42) → **v0.4.14** (`D-547`) → **v0.4.15** (`D-548`: bảng trường 8 DTO, 2 `[DisableAuditing]`, 2 chặn 400 mapping, khoá `discrepancy-resolve`) |
| `arch` | `SHP-002-arch.md` vòng 6 (#33–#38, `D-547`; 1b trỏ `IsReconcileEligible`/`CoTheDoiSoat`) — chỉ chữ, 0 đổi thiết kế |
| `decider` | **`D-547`** (Q14: gọi hãng thất bại trên vận đơn hấp thụ giữa chừng ⇒ giữ `CarrierFailed`, không đếm, vẫn phát metric) · **`D-548`** (shape DTO, Resolve idempotent + khoá, luật mapping, audit D-530); `-Kind decision` DAT |
| `be` lượt 1 | 8 method `IShipmentAppService`/`ShipmentAppService` (logic ở 3 lớp mới `ShipmentManualReconcileService`, `ShipmentOverrideService`, `ShipmentDeliveryAdminService`, resolve lười) · DTO `ShipmentDeliveryDtos.cs` · 7 quyền · `ShipmentController` +8 action (`[Authorize]` cấp class, 0 `AllowAnonymous`) · domain `ShipmentDiscrepancy.Resolve`, `CarrierStatusMapping.CloseWindow/Approve` · chữ XML doc/log theo D-546/D-547 |
| `be` lượt 2 | áp D-548 (2 `[DisableAuditing]`, 2 chặn 400, khoá `ShippingHubLockKeys.DiscrepancyResolve`); OpenAPI snapshot 108 → **115** path |
| `qa` lượt 1 | unit **4935 → 5108** (+173: 4 lớp mới 149 ca + 24 hàng theory; sửa `TC02b` 8→15 và `TC08_f` 11→19 — đổi hợp lệ, không nới); testplan mục `W21-2e lượt 1` (phủ yêu cầu, NC đề xuất NC-55…64, 8 mục "để integration") |
| ORCH chạy lại (không tin số vai) | build `--no-incremental` **0 error / 8 warning** (=baseline) · unit **5108/5108** · `check-agent-artifact.ps1 -Kind testplan -Srs …` **DAT** (BR 14/14) · `check-feature-doc.ps1 -WP14` **DAT** · `kiem-link-tai-lieu.ps1` **PASS** · `check:mermaid` 215 khối 0 lỗi · `kiem-openapi-drift.ps1` **exit 0** (sau commit; sinh lại **giống hệt từng byte** hai tệp `be` đã ghi) · `hooks.test.mjs` 49/49 |

Commit: `f4637bc2` (docs: docrev vòng 6, SRS v0.4.14, arch vòng 6, `D-547`) · `d6b6d55a` (code + OpenAPI + test + `D-548`, điểm xanh, **đã push**) · commit đóng phiên chứa handover, 07 §13, bảng chuỗi.

**Chưa chạy trong phiên này:** `dotnet test test/eCommerce.IntegrationTests` (còn 330 từ N253 — chưa có ca integration mới), `kiem-tat-ca.ps1`, `pnpm lint/typecheck/test/build` ở `apps/admin-web` (lát này chỉ đổi `packages/api-client` sinh tự động; FE là `W21-3`).

## 2. Chưa xong / cắt giữa

Hàng `W21-2` **chưa đạt DoD** — còn **`W21-2e` lượt integration + negative control**. Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

- **Integration (`qa` lượt 2, cần PostgreSQL/Redis/Host thật)** — 8 mục ở testplan `W21-2e lượt 1` §4: (1) 401/403/200 HTTP thật 8 route + `Upsert` thiếu `StatusMappings.Approve` ⇒ 403; (2) TC-53 (c)(e) thật + `xmin` lệch ⇒ `0205`/409; (3) `Q14_CarrierFailed_HapThuGiuaChung_…`; (4) TC-39 đường tay + TC-31 đường tay; (5) D-548 ⑥ (2)(3) tenant A không thấy B, 23505 mapping, đua 2 `Resolve`; (6) `Override` DB thật (`xmin`, outbox 1 ETO, `AbpAuditLogs.Parameters` không chứa `Reason`/`ResolutionNote` thô); (7) NC; (8) 2 process + Redis thật cho khoá.
- **NC-55…NC-64** (10 đột biến đề xuất, testplan §"Negative control W21-2e") bằng `tools/agents/negative-control.ps1` từ **PowerShell** (không Git Bash — nợ "đỏ giả `//`"), sau commit điểm xanh (đã có `d6b6d55a`). Kiểm testplan sau mỗi lượt NC (nợ N253 #7).
- Sau đó `rev` review diff WP-21 F3 BE nếu `07` yêu cầu ở `W21-4` (chuỗi cắt: `W21-3` fe, `W21-4` qa/rev, `W21-5` ops/`dong-wp`).

## 3. Migration đã áp

Không có (lát `W21-2e` 0 migration, 0 `pg_dump`; D-548 (5) cố ý chọn khoá phân tán thay `xmin`). Migration gần nhất vẫn `20261214091433_Added_ShippingHub_DiscrepancyChecks` (N252).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-547` | `TẠM CHỐT (DEC, uỷ quyền)` — `reviewBefore`: `W21-2e` · `dong-wp` WP-21 | SHP-002-Q14: nhánh gọi hãng thất bại trên vận đơn vừa hấp thụ ⇒ `CarrierFailed`, không ghi `FailureReason`, không đếm, vẫn phát `shipping_reconcile_failed_total`; `NotEligible` muộn chỉ nhánh gọi thành công |
| `D-548` | `TẠM CHỐT (DEC, uỷ quyền)` — `reviewBefore`: `W21-2e` lượt integration · `dong-wp` WP-21 · release (audit, cùng mốc `D-475`) | Shape 8 DTO + `[DisableAuditing]` ở `Reason`/`ResolutionNote`; `Resolve` idempotent + khoá `discrepancy-resolve`; `Upsert` mapping thêm 2 chặn 400 (chồng khung sau, đóng khung lùi quá khứ); audit theo `D-530`; race `Resolve` vs `MarkSeen` chấp nhận |

Hai dòng hàng đợi xem lại thêm ở `docs/agents/hang-doi-xem-lai.md`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Integration `W21-2e` + NC-55…64 chưa làm (mục 2); DI resolve lười của 3 lớp mới mới chỉ chứng minh qua Host khởi động `/health-status` 200 (`kiem-openapi-drift`), chưa qua lời gọi thật | `qa` · `W21-2e` lượt 2 |
| 2 | Chưa có `docrev` cho hunk SRS v0.4.13–0.4.15 + arch vòng 6 (docrev vòng 6 chỉ phủ đến v0.4.12): gọi kiểm nhanh các chỗ `D-547`/`D-548` mới (bảng trường DTO, 2 chặn 400) trước `dong-wp` | ORCH · `W21-2e` lượt 2 hoặc `W21-4` |
| 3 | `qa` chạm trần **60 lượt** khi gom 4 tệp test + testplan trong một lượt, không gửi báo cáo; ORCH tự xác nhận bằng `dotnet test`/gate (5108 xanh). Lần sau chia `qa` ≤ 2 tệp test/lượt hoặc dặn ghi testplan trước | ORCH · mỗi lượt `qa` |
| 4 | Hook báo `be` ghi ngoài vùng `packages/api-client/**` (OpenAPI sinh bởi `kiem-openapi-drift.ps1`): ORCH `git restore` rồi tự sinh lại, `cmp` giống từng byte. Lần sau chạy `kiem-openapi-drift.ps1` ở vai ORCH, không giao `be` | ORCH |
| 5 | Hook "thiếu khối JSON" dương tính giả cho `ba`/`be` (khối JSON có ở cuối báo cáo) — nợ N253 #6 vẫn mở, sửa `.claude/**` ngoài vùng vai | người/`ops` |
| 6 | `ShipmentDiscrepancy.Resolve` (domain) không tự `Trim`/che PII — che nằm ở `ShipmentDeliveryAdminService.ResolveAsync`; nếu thêm nơi gọi khác phải che trước (ghi chú `qa`) | `rev` · `W21-4` |
| 7 | Kế thừa N253 #2–#9: `NotEligible` đã sửa chữ (#3 đóng); còn TC-27, TC-20/TC-40 hai process, `LaQuaHan` `internal`, `ChuaCoNoiPhat` 2 tên module khác, skill `ef-migration-postgres` ghi sai startup-project, N251 #4, N250 #1, `WebhookIpAllowlist`, `D-538`, hàng đợi xem lại (~429), `kiem-tat-ca` bước 14 68/70 (B2/Y1 từ N210), Windows `pnpm build` EPERM (D-361) | như cũ |

**Chờ người:** không có câu mới (D-547, D-548 đảo ngược được, đã `decider`).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W21-2` → mở lại `W21-2` (lát `W21-2e` lượt integration + NC).**

- `PH next` sẽ trả `W21-2` (🟨). Đọc testplan mục `W21-2e lượt 1` §4 + §"Negative control W21-2e"; `qa` **lượt 2a**: integration mục (1)(2)(3)(4) trong `test/eCommerce.IntegrationTests/ShippingHubW212eHostTests.cs` (mới; ≤ 2 tệp/lượt); **lượt 2b**: mục (5)(6)(8); rồi ORCH commit điểm xanh và `qa` **lượt NC** NC-55…64 (PowerShell). `qa`/`be` gọi tuần tự. Lỗi code ⇒ báo `be`, không sửa test cho xanh.
- Trước `dong-wp`: `docrev` kiểm nhanh SRS v0.4.15 + arch vòng 6 (nợ #2); `ba` cập nhật SRS §14.1 ⬜→✅ khi có ca integration; `kiem-openapi-drift.ps1` ở vai ORCH sau khi đổi contract.
- Baseline mang theo: build 0 error/8 warning · unit **5108** · integration (lọc `ShippingHub`+`PostgreSqlSchema`) **330** · hooks 49/49 · OpenAPI drift 0 · `kiem-tat-ca -BoQuaIntegration` bước 1–13 xanh, bước 14 68/70 (đo ở N253, chưa đo lại N254). Số ca chỉ tăng. Sau `W21-2` còn `W21-3` (fe), `W21-4` (qa/rev), `W21-5` (ops/`dong-wp`).

```text
Trạng thái phiên: DỞ DANG W21-2 → mở lại W21-2 (lát W21-2e lượt integration + NC).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code của `N254` = `d6b6d55a` (docs trước đó `f4637bc2`); commit đóng phiên nằm ở `git log -1` · `d6b6d55a` **đã đẩy `origin`**, commit đóng phiên xem câu trả lời cuối.
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N254) | Ghi chú |
|---|---|---|
| `docrev` | 1 | vòng 6, 50 tool_use; ghi 111 dòng cuối `SHP-002-docreview.md`, 0 dòng xoá |
| `ba` | 1 + 2 lần `SendMessage` | v0.4.13 → v0.4.15; hook "thiếu khối JSON" dương tính giả |
| `arch` | 1 | chỉ chữ |
| `decider` | 2 | `D-547`, `D-548` |
| `be` | 1 + 1 lần `SendMessage` | **ghi ngoài vùng `packages/api-client/**` 1 lần** (nợ #4) — đã khôi phục + sinh lại giống hệt, 0 lọt vào commit ngoài ý muốn |
| `qa` | 1 | **chạm trần 60 lượt, không có báo cáo** (nợ #3); công việc đủ trên đĩa, ORCH xác nhận bằng gate |
| ORCH | — | `PH`, baseline, chạy lại build/unit/gate/drift/testplan/kiem-link/mermaid, commit điểm xanh, push, handover |
| Khác (`fe` `rev` `ops` `a11y` `ux` `ds`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (1 lần phát hiện, đã khôi phục trước commit). Hạn mức `/usage`: chưa đo.

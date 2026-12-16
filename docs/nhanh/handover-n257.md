# Handover N257 — WP-21 / hàng `W21-4` (chuỗi `gd3-2`) — F4 QA + F5 REV `SHP-002` XONG — hàng `W21-4` ĐẠT DoD

> Phiên `N257` · chuỗi `gd3-2` · WP-21 · hàng `W21-4` (`loai=code`, bước `F4-F5`, mã `SHP-002`, vai ORCH · `qa` · `rev` · `decider` · `ba` · `arch` · `be`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 15/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH đo): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ) · `dotnet test test/eCommerce.Tests --no-build` **5108** · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| F4 `qa` lượt 1 | FE: `apps/admin-web/test/shp002-w21-4.test.ts` (15 ca render `ShipmentEvents`/panel, NC-68…77 đỏ→xanh). BE: đóng 3/4 khe N255 (Q14 NC-78 · TC-53(d) NC-79/79b · `NotEligible` muộn đường tay S25 NC-80/81) + TC-20 khoá `ReconcileRun` do tiến trình ngoài giữ trên Redis thật (NC-82/83). SRS §6.1: `IsReplay=true` chỉ khi vận đơn bị đưa ngược khỏi hấp thụ (đã sửa chữ, không phải bug) |
| `decider` `D-549` | TC-27 (nhịp rỗng cần DB cô lập) + TC-40 mức dừng/bật container Redis = **nợ có chủ `qa`**, chặn release, không chặn F5/`dong-wp`; kèm điều kiện thêm ca tiêm lỗi Redis mất kết nối (2 ca `TC40_Redis_mat_ket_noi…`, NC-84/85) — đã làm. TC-20 "2 instance" = tiến trình ngoài giữ khoá Redis (Host 2 chỉ có HTTP) |
| F5 `rev` 4 lát + tổng | `SHP-002-{a,b,c,d}-review.md` (tên theo hook `*-review.md`) + lát E `SHP-002-review.md`: **`VERDICT: PASS`, P1 = 0**. Phát hiện: 5 P2 + 18 P3 (còn mở sau sửa: 0 P2, P3 theo bảng gộp trong báo cáo tổng) |
| `decider` `D-550…D-553` (TẠM CHỐT) | Sửa ngay 4/5 P2: **C1** đối soát chỉ xác nhận `Delivered`/`Returned` khi ánh xạ có `IsConfirmedByCarrier = true`, cờ `false` ⇒ như `Pull` · **C2** ngoại lệ #14 cho đối soát đích kết thúc trên vận đơn chưa hấp thụ · **A2** mốc #14 = `min(ProviderOccurredAtUtc, ReceivedAtUtc)`, `Kind=Local` ném · **A1** masker duyệt cây JSON + `D-553` khoá số nhiều (`names`…). **B1** (job nhặt lại chặn đầu hàng) = nợ `be` tới WP đăng ký verifier thật / mở controller webhook |
| `ba` + `arch` (tài liệu trước code) | SRS `shp-002` v0.4.18 → **v0.4.19** (TC-54…57, tổng 57 test case, 14 BR) + `SHP-002-arch.md` vòng 8 |
| `be` 3 lát | `Shipment.cs`/`ShipmentEventProcessor`/`ShipmentReconciler` (C2+A2, commit `5e50f07e`) · `CarrierStatusMapper` trả `CarrierStatusResolution` + `ShipmentReconciler` (C1) · `ShipmentWebhookPayloadMasker` (A1) · 0 migration/enum/DTO/metric mới. Lát E phát hiện **E1** (khoá JSON trùng làm `Apply` ném ⇒ 500) — do chính bản sửa A1 gây ra; `qa` tái hiện 6 ca đỏ, `be` đưa `CheNut`+`ToJsonString` vào `try`, NC-107 đỏ→xanh |
| `qa` lượt 2 | `ShippingHubTc54ConfirmFlagTests.cs` (mới) + TC-54/55/56/57 integration; NC-99…106; NC-94…98 chạy lại bằng script; 6 ca integration cũ chỉ đổi arrange (cờ `true`) — danh sách + lý do trong testplan |
| ORCH chạy lại (không tin số vai) | build `--no-incremental` exit 0 (0 error, 8 warning = baseline) · unit **5108 → 5154** (+46) · integration `ShippingHub`+`PostgreSqlSchema` **360 → 381** xanh, 0 skip (6 m 21 s) · FE `pnpm test` **326 → 341** (20 tệp), `pnpm lint` 0 (1 warning cũ), `typecheck` 0 · `check-agent-artifact -Kind testplan -Srs` DAT (14/14 BR) · `-Kind review` DAT (`PASS`, P1=0) · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215 khối 0 lỗi · NC-107: log đỏ `artifacts/negative-control/20261215-050224-do.log` (0 `error CS`, `ArgumentException` đúng) · `kiem-tat-ca -BoQuaIntegration` bước 1–13 xanh, bước 14 **68/70** (đúng baseline B2/Y1 từ N210; script exit 1 do bước 14, không do phiên này) |

Commit đã đẩy `origin`: `6ee70fe0` (QA F4) · `3bdd4b76` (TC-40 + SRS v0.4.18) · `2ced70ad` (review a–d + D-550…552) · `54391a0c` (SRS v0.4.19 + arch v8) · `5e50f07e` (C2+A2) · `99538a49` (C1+A1+unit) · `e270ca31` (TC-54 + integration) · `132fa27e` (E1 + review tổng). Commit đóng phiên: xem câu trả lời cuối.

**Chưa chạy trong phiên này:** `pnpm build` thật (EPERM Windows, chỉ CI Linux ở `W21-5`) · Playwright (chưa có) · NC-94…98 (masker) chạy tay ở lượt QA 1 vì tệp chưa commit, đã chạy lại bằng `negative-control.ps1` ở lượt QA 2; các dòng chạy tay cũ vẫn nằm ở testplan mục N257 phần 1.

## 2. Chưa xong / cắt giữa

Hàng `W21-4` **đạt DoD** (G4 DAT, G5 `PASS` P1 = 0). Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit. Tệp inbox `SHP-002-blocked` (đã giải quyết) xoá ở commit đóng phiên.

## 3. Migration đã áp

Không có (0 migration, 0 `pg_dump`). Migration gần nhất vẫn `20261214091433_Added_ShippingHub_DiscrepancyChecks` (N252).

## 4. Quyết định mới

`D-549` (TC-27/TC-40 nợ + TC-20) · `D-550` (cờ `IsConfirmedByCarrier` ở đối soát) · `D-551` (ngoại lệ #14 + mốc `min`) · `D-552` (A1 masker + B1 nợ) · `D-553` (khoá tên số nhiều) — tất cả **TẠM CHỐT (DEC, uỷ quyền)**, đã vào `docs/agents/hang-doi-xem-lai.md`; `D-550`/`D-551` chạm tiền ⇒ `reviewBefore = release`, kế toán duyệt lô M4.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Điều kiện release mới (D-550):** kế toán duyệt `IsConfirmedByCarrier = true` cho từng mã `Delivered`/`Returned` thật của từng hãng (sau Q1/R3-2). Chưa duyệt ⇒ mọi vận đơn dừng ở "chờ xác nhận"; vận đơn chờ có thể lấp lô đối soát (E6, P3) | người/kế toán · trước release |
| 2 | TC-27 (cần DB PostgreSQL cô lập) · TC-40 mức dừng/bật container Redis (cần fixture Redis riêng) | `qa` · trước release SHP-002 (D-549) |
| 3 | B1: job nhặt lại `Received` `OrderBy ReceivedAtUtc` `Take(200)` không loại dòng vừa thử ⇒ chặn đầu hàng; hướng keyset đã ghi `D-552` + SRS §6.3/§14 + arch §5.4; cần xem index có `Id` | `be` · WP đăng ký verifier thật đầu tiên / mở controller webhook (chặn G5 WP đó + release) |
| 4 | Lát E P3: E2 (số JSON dưới khoá không nhạy cảm không bị che) · E3 (cờ `false` + D-546(6) xoá trạng thái chờ một nhịp) · E4 (3 ca `xmin_lech` giờ đi nhánh `PendingConfirmation`, không còn phủ nhánh xác nhận + ETO khi xung đột `xmin` — nên đặt `xacNhanKetThuc: true` ở 3 ca) · E5 (testplan chưa ghi đổi dòng khẳng định TC07 unit) | `qa` · thấp |
| 5 | P3 a–d còn lại (ProviderEventId dùng chung không gian khoá `h:`/`reconcile:`/`manual:`; `[Required]` trên enum; epoch-ms bị che; B2 chưa kích ngay sau ACK ⇒ trễ 10–20 phút; `SourceIp`/`BodyLength` do bên gọi khai, Host chưa `ForwardedHeaders`/`RequestSizeLimit` — lát controller; tenant dò được 404/403; `ParseAsync` chỉ bắt 3 loại lỗi; `DocTonAsync` quét sổ không index partial; timeline FE bỏ `totalCount` khi >100 sự kiện; testplan chỉ 2/108 NC dẫn tên log) | `be`/`fe`/`qa` · theo báo cáo `SHP-002-review.md` |
| 6 | Playwright + tương tác panel (nợ N256 #1 phần còn lại) · `pnpm build` thật trên CI Linux | `qa` · `ops` `W21-5` |
| 7 | Hook "thiếu khối JSON cuối" vẫn dương tính giả (qa, ba, be, rev, arch — khối có ở cuối) và `be` vẫn ghi `test/**` ngoài vùng một lần (đã khôi phục, ghi lại ở `artifacts/n257/`) | người/`ops` (sửa `.claude/**`) |
| 8 | Kế thừa N255/N256: `flushall` Redis ở `MoiTruong`, `kiem-tat-ca` bước 14 68/70, hàng đợi xem lại (~429+5 quyết định), bảng "Trạng thái triển khai" hàng `W21-2d` còn ghi "TC-27, TC-20/TC-40 hai process" (ghi chép lịch sử) | như cũ |

**Chờ người:** không có câu mới chặn dây chuyền. Việc của người: duyệt lô `D-549…D-553` + duyệt cờ từng mã trước release (kế toán, M4).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG W21-4 → hàng kế W21-5 (`ops`/`dong-wp`).** `PH next` trả hàng kế của chuỗi `gd3-2`.

- `W21-5` = F6 `ops` + G6: `kiem-tat-ca -DayDu` (không chạy song song build/test khác), tài liệu triển khai SHP-002 (tạo ở `W21-5`) có đường lùi (nêu rõ điều kiện release: duyệt cờ `IsConfirmedByCarrier`, worker sau cờ D-534, nợ B1/TC-27/TC-40), `07` §13, rồi push fast-forward `tich-hop/gd3-2` và dispatch `ci.yml` trên nhánh WP để đo `pnpm build` thật trên Linux. Windows `-DayDu` đỏ tất yếu ở bước so ảnh (memory `dong-wp-g6-chi-linux`).
- Baseline mang theo: build 0 error/8 warning · unit **5154** · integration `ShippingHub`+`PostgreSqlSchema` **381** · FE `pnpm test` **341** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 1–13 xanh, bước 14 68/70. Số ca chỉ tăng.

```text
Trạng thái phiên: XONG W21-4 → hàng kế W21-5.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code cuối của `N257` = `132fa27e` (**đã đẩy `origin`**); commit đóng phiên xem câu trả lời cuối.
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N257) | Ghi chú |
|---|---|---|
| `qa` | 5 (+3 lần tiếp tục) | lượt 1 và lượt 2 chạm trần 60 lượt, phải `SendMessage` bắt báo cáo; hook JSON dương tính giả |
| `rev` | 5 | 4 lát + lát E; lát D chạm trần 30 lượt, tiếp tục bằng `SendMessage`; tên báo cáo phải `*-review.md` |
| `decider` | 3 | `D-549`, `D-550…552`, `D-553` |
| `ba` | 3 | SRS v0.4.18, v0.4.19, Q15; không ghi được `*-arch.md` (deny trong `scopes.json`) |
| `arch` | 1 (+1 tiếp tục) | arch vòng 8 |
| `be` | 3 | lát 1 ghi `test/**` ngoài vùng ⇒ ORCH lưu patch `artifacts/n257/be-lat1-tests.patch`, `git restore`, `qa` viết lại |
| ORCH | — | `PH`, baseline, chạy lại build/unit/integration/FE/gate, commit ×8, push, NC-107 bằng script, handover |
| Khác (`fe` `ops` `docrev` `a11y` `ux` `ds`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (1 lần `be` ghi `test/**` đã khôi phục trước commit). Hạn mức `/usage`: chưa đo.

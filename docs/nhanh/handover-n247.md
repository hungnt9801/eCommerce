# Handover N247 — WP-21 / hàng `W21-1` (chuỗi `gd3-2`) — F0–F2b `SHP-002`: SRS v0.4.7 + ARCH vòng 3 đều `DOC-OK`, `D-542` tạm duyệt G1/G2 — XONG `W21-1`

> Phiên `N247` · chuỗi `gd3-2` · WP-21 · hàng `W21-1` (`loai=code`, bước `F0–F2b`, mã `SHP-002`, vai ORCH · arch · docrev · decider · ba) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 14/12/2026.
> Phiên này 0 tệp `.cs`/`.ts` đổi, 0 migration, 0 gói mới (chỉ `docs/**`, `agents/state/**`). Phiên bị cắt một lần giữa chừng (sau F2 vòng 2); phần còn lại làm tiếp từ commit cuối của nhánh.

## 1. Đã xong — việc + số đo

Baseline: WP thuần tài liệu ⇒ build/test bỏ qua có lý do (kế thừa baseline N246: build 0 error/8 warning · unit 4318 · integration 576 · Vitest 293 · visual 92). Hạ tầng dev: `docker compose ps` postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| F0 + `decider` | `D-536` (AQ1–AQ4: khoá `shipment-create`, ETO, host, Unmatched), `D-537` (FE `W21-3` thu hẹp) — phiên trước khi bị cắt |
| F1 BA `shp-002` | v0.4.3 → v0.4.4 → v0.4.5 (S1–S13, TC-44…53) → **v0.4.6** (`D-538`, P3 #25–#28; `shp-001` v0.5.23 #29/#30) → **v0.4.7** (S14–S24 từ arch §9.1). `check-feature-doc.ps1 -WP14` exit 0 (16/16 mục · 14/14 BR có test) |
| F1b DOCREV `shp-002` | vòng 4 (v0.4.5): `DOC-OK` 0P1/**1P2 (#24)**/6P3 → vòng 5 (v0.4.7): **`DOC-OK` 0P1/0P2/2P3** (#24–#30 đóng 7/7; mới #31, #32) |
| F2 ARCH `SHP-002-arch` | vòng 1–2 (phiên trước) → **vòng 3** đóng 5 P2 + 11 P3 của DOCREV; `SHP-001-arch` vòng 10 (#15/#16) |
| F2b DOCREV `SHP-002-arch` | vòng 1 **`DOC-CHANGES`** 0P1/5P2/11P3 → vòng 2 (cuối, trần 2 vòng) **`DOC-OK` 0P1/0P2/2P3** (16/16 đóng; mới #17, #18). Đo SQL trong `BEGIN…ROLLBACK` PG 17.12: 2 trigger + 1 hàm + `Down()` đúng |
| ORCH kiểm lại | `check-agent-artifact.ps1 -Kind docreview` exit 0 cho cả 2 báo cáo · `-Kind decision` exit 0 (185 dòng) · `kiem-link-tai-lieu.ps1` PASS 0 tham chiếu chết · `check:mermaid` 215 khối/0 lỗi · `node --test .claude/hooks/test/hooks.test.mjs` 49/49 |
| Cổng của hàng | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` **exit 0** · biên bản `bien-ban-tam-duyet-gd3-a-2026-11-22.md` dòng 5/27/28 cập nhật (v0.4.7 + arch `989fe743` + `D-542`; ô Kết luận DEC vẫn bắt đầu `Tạm duyệt có điều kiện`) |
| `07` §13 | một dòng `N247` |

## 2. Chưa xong / cắt giữa

Không có. Hàng `W21-1` đạt DoD. Không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit. 4 P3 còn mở là nợ có chủ (§5), không chặn.

## 3. Migration đã áp

Không có (WP thuần tài liệu, chưa sinh migration — lát `W21-2b`).

## 4. Quyết định mới (tất cả `TẠM CHỐT (DEC, uỷ quyền)`, `reviewBefore` ≤ release; không có `D-xx` do người chốt)

- `D-536` AQ1–AQ4 · `D-537` AQ5 (FE `W21-3` thu hẹp) — mở phiên.
- `D-538` — nợ "đường bắt kịp" của 4 ETO thông báo áp cho **mọi** consumer ghi tiền/chứng từ/trạng thái (SAL-003, ACC-001+REP-001, EINV-001, REC-003), mỗi consumer một chủ `ba`; giữ `INotificationEvent`.
- `D-539` — map HTTP đủ 10 mã `02xx` ở Host, `TC70` 13→23 cùng commit thêm hằng ở `W21-2a`, không danh sách ngoại lệ, thêm ca dải `D-512` ⑥ mới.
- `D-540` — đường tay `TriggerReconcileAsync`: khoá `ShipmentCreate` (chờ 0) → guard `shipping:reconcile-manual:{ProviderCode}` có `shipmentId`; bắt `23505` theo tên; `ReconcileResultDto` + enum `ShipmentReconcileOutcome` 0..5.
- `D-541` — sửa tay ⇒ `Delivered/Returned/Cancelled` bị `0206`; `Rejected` + `0210`; hai trigger append-only chung một hàm; `ShipmentEvent : Entity<Guid>, IMultiTenant`.
- `D-542` — M2 G1/G2 `W21-1`: tạm duyệt `SHP-002-arch` (`989fe743`) + gia hạn `shp-002` v0.4.7 (`a86ea0db`); P10 (webhook `[AllowAnonymous]`) + P4 (ghi nhận doanh thu) **ngoài** tạm duyệt, chặn release.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | P3 #17: header + §9.1 `SHP-002-arch` còn ghi SRS v0.4.6 | `arch` · đầu `W21-2a` |
| 2 | P3 #31 (`shp-002` §6.2 `0205` thiếu 409) · #32 (§5.2 câu đầu mô tả trigger cũ) | `ba` · đầu `W21-2a`; #32 xong trước `W21-2b`. Ngoại lệ hẹp (`D-542` (4)): ORCH soát `git diff -U0`, đúng các hunk đó thì khỏi DOCREV |
| 3 | P3 #18: đường tay với vận đơn chưa có mã hãng (`Draft/Submitting/SubmitFailed`) hoặc đã hấp thụ — fail-closed trước khoá/guard (`D-542` (4)); `arch` chọn NÉM mã `02xx` hoặc outcome `= 6`; SRS-delta **S25** | `arch` → `ba` → DOCREV nhanh · **trước khi `be` code đường tay (lát `W21-2e`)** |
| 4 | `acc-001` §7.2 khoá chống trùng ETO vận đơn phải dùng `ShipmentId + ConfirmedAtUtc` (v1 không có `AggregateVersion`) | `ba` ACC-001 (`D-538`) |
| 5 | `XC-003` D6 (dòng 49) thiếu vế "cùng tên khoá" (lệch của `XC-003`, không phải shp-002) | `ba` — chưa giao |
| 6 | P10 người duyệt rate limit + endpoint ẩn danh; P4 chặn release; payload GHN/GHTK thật (Q1/Q2) dùng giả lập | người · trước release |
| 7 | Hàng đợi xem lại có thêm `D-538`…`D-542` | người · trước release |

**Chờ người:** không có câu mới cần người trả lời ở phiên này.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W21-1` → mở `W21-2`.**

- Hàng kế theo `PH next`: **`W21-2`** (`code`, `F3 BE`, vai `be`): điều kiện vào `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` (đã exit 0). Làm theo lát `SHP-002-arch.md` §7 (`W21-2a` … `2e`; bảng phủ 53 TC theo lát). **Đầu `W21-2a`:** xử lý nợ #1, #2 (sửa chữ) trước khi gọi `be`; `migrations add` chỉ ở `W21-2b` + `pg_dump` trước khi áp (`DbMigrator`, không `dotnet ef database update`). **Không** mở controller `[AllowAnonymous]` (P10). Nợ #3 phải xong trước `W21-2e`.
- Nếu bảng chuỗi chưa tách `W21-2` thành các hàng lát như `W20-2b…2f`, tách bằng `PH` theo khuôn WP-20 trước khi chạy.
- Baseline mang theo: build 0 error/8 warning · unit **4318** · integration **576** (CI Linux) · Vitest 293 · hooks 49/49. Số ca chỉ tăng (`TC70` 13→23 ở `W21-2a`).

```text
Trạng thái phiên: XONG W21-1 → mở W21-2.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · cắt từ `origin/tich-hop/gd3-2` · commit đóng phiên N247 (nguồn sự thật `git log -1`) · đẩy `origin` (`-u` không cần, nhánh đã có từ N246).
- Hàng `code` bước `F0–F2b` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N247) | Ghi chú |
|---|---|---|
| `ba` | 2 (+ lượt phiên trước) | v0.4.6, v0.4.7; 0 ngoài vùng; ORCH chạy lại `check-feature-doc` exit 0 |
| `arch` | 1 (+ lượt phiên trước) | vòng 3; chạm trần 30 lượt một lần, `SendMessage` tiếp tục thì ra báo cáo |
| `docrev` | 2 (+ lượt phiên trước) | arch vòng 1 `DOC-CHANGES`, vòng 2 `DOC-OK` (kèm shp-002 vòng 5) |
| `decider` | 3 (+ lượt phiên trước) | `D-538` · `D-539…D-541` · `D-542`; biên bản do ORCH ghi (ngoài `scopes.json` của decider) |
| ORCH | — | `PH`, chạy lại mọi script kiểm, biên bản tạm duyệt, `07`, handover |
| Khác (`be` `fe` `qa` `rev` `ops`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt: 0. Cảnh báo hook: 4 (dương tính giả "thiếu khối JSON" — mọi báo cáo đều có khối JSON cuối). Hạn mức `/usage`: chưa đo.

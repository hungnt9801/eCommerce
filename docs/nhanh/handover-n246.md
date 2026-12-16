# Handover N246 — WP-21 / hàng `W21-0` (chuỗi `gd3-2`) — cổng tài liệu `SHP-002`: DOCREV kiểm nhanh `DOC-OK`, `D-533` tạm duyệt v0.4.2 — XONG `W21-0`

> Phiên `N246` · chuỗi `gd3-2` · WP-21 · hàng `W21-0` (`loai=doc-gate`, mã `SHP-002`, vai ba · docrev · decider) · nhánh `feat/gd3-wp21-webhook-van-don` (cắt từ `origin/tich-hop/gd3-2` = `dfd6f08b`) · ngày 14/12/2026.
> Phiên này 0 tệp `.cs`/`.ts` đổi, 0 migration, 0 gói mới (chỉ `docs/**`, `agents/state/**`).

## 1. Đã xong — việc + số đo

Baseline đầu phiên (HEAD `dfd6f08b`, ORCH tự chạy; WP thuần tài liệu nên build/test bỏ qua có lý do): `docker compose ps` postgres 5433 + redis 6380 healthy · `kiem-link-tai-lieu.ps1` PASS 0 tham chiếu chết · `check:mermaid` 215 khối, 0 lỗi · `hooks.test.mjs` **49/49** (exit 0).

| Việc | Kết quả / số đo |
|---|---|
| Mở phiên | `PH check` OK · `PH next` = `W21-0` · nhánh `feat/gd3-wp21-webhook-van-don` chưa có ⇒ tạo từ `origin/tich-hop/gd3-2` · `PH start -Id W21-0` ⇒ `N246` |
| BA (`ba` ×1, chế độ `doi-chieu` hẹp) | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` v0.4.1 → **v0.4.2**, 16 chèn/13 xoá. **P2 #1:** chọn phương án (b) — bỏ hẳn backfill ở §11 (code `SHP-001` không có cạnh nào tới `Delivered`/`Returned`, mọi lần đổi trạng thái ghi `StatusSource = Command`); thêm **TC-41** (migration không đổi cột trạng thái, CHECK `CK_ShpShipments_BR004` chặn `Status=7, StatusSource=3` bằng `23514`). **P2 #2:** B1 chạy `INSERT` ở UoW `requiresNew` có transaction; bắt `23505` theo tên unique index; đọc `PayloadHash` ở UoW `requiresNew` không transaction (khuôn `ShipmentAppService`); áp cho §1 bước 4, A1/E8, §8.2 #1, §12 (2 dòng bảng lỗi + B1); TC-02/TC-03 yêu cầu chạy PostgreSQL thật. Số TC §14: 40 → **41** |
| ORCH kiểm lại BA | `check-feature-doc.ps1 -Path …shp-002… -WP14` exit 0 — 16/16 mục · 14/14 BR có test · có mục đối chiếu Nhanh |
| DOCREV (`docrev` ×1, vòng kiểm nhanh, "vòng 3") | `docs/reviews/SHP-002-docreview.md` **`DOC-OK`**, 0 P1 · 0 P2 · 10 P3 (4 mới #9–#12 + 6 cũ #3–#8). Đo trên PostgreSQL thật (`BEGIN…ROLLBACK`): `UPDATE … Status=7, StatusSource=3` ⇒ `23514 CK_ShpShipments_BR004`; sau `23505` lệnh kế tiếp ⇒ `25P02`. 3 dòng `graph:` (`codegraph_explore`) |
| ORCH kiểm lại DOCREV | `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/SHP-002-docreview.md` exit 0 (`DOC-OK`, P1=0, P2=0) |
| `decider` (M2) | **`D-533`** TẠM CHỐT: điều kiện "trước WP code" của `D-141` đạt ⇒ tạm duyệt có điều kiện `SHP-002` gắn bản **v0.4.2**, **trừ P10 và P4**. `decider` không có quyền ghi biên bản ⇒ ORCH sửa `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md` đúng nguyên văn DEC trả: dòng 5 (SHP-002), dòng tóm tắt `5/9` (đổi vế SHP-002), dòng cách lùi. Không sửa dòng nào khác |
| Cổng của hàng | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 ("mọi mã của WP-21 đều Tạm duyệt") · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215/0 · `check-agent-artifact.ps1 -Kind decision` exit 0 (185 dòng) |
| `07` §13 | một dòng `N246` |

## 2. Chưa xong / cắt giữa

Không có. Hàng `W21-0` đạt DoD. Không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

## 3. Migration đã áp

Không có (0 migration, 0 `pg_dump` ở phiên này). `psql` của DOCREV chỉ chạy trong `BEGIN … ROLLBACK`.

## 4. Quyết định mới

Cả ba là `TẠM CHỐT (DEC)` — vào hàng đợi xem lại của người (`docs/agents/hang-doi-xem-lai.md`); không `D-xx` nào do người chốt.

| D-xx | Nội dung | Cách lùi | Xem lại trước |
|---|---|---|---|
| `D-533` | Tạm duyệt `SHP-002` v0.4.2 (M2), **trừ P10 + P4**. Điều kiện mới: DOCREV G1 ở `W21-1` phủ `git diff b4a920af 0cf125d1 -- …shp-002…` (hai sửa chưa qua DOCREV: `a915d86a` §6.1 `D-520`, `0cf125d1` §6.2 `D-525`) + P3 #11 (tên unique index `ProviderEventId`) **trước `W21-2`**; 10 P3 sửa hoặc ghi nợ có chủ trước `dong-wp` | `D-yy (thay thế D-533)`; `git checkout dfd6f08b -- docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md` | merge `main` |
| `D-534` | Thêm cờ `ShippingHub:Workers:Enabled` (`ShippingHubWorkersOptions`) bọc mọi worker module (gồm worker `SHP-002`); mặc định **`false`**, chỉ `appsettings.Development.json` = `true`; tắt ⇒ 1 log `Warning` lúc khởi động. **Không giải R6.** Làm trong hàng sẵn có: `W21-1` ba sửa shp-001 §6.4 / `SHP-001-arch` §5.4 / shp-002 §6.3 → `W21-2` be → `W21-4` qa (3 ca khuôn `LoyaltyWorkersTests.BR023_*`, sửa ca `ShippingHubLat2hTests.cs:793`, negative control) → `W21-5` ops (deploy §2, §4) | `D-yy (thay thế D-534)`; đặt `ShippingHub__Workers__Enabled=true` | `W21-1` · release |
| `D-535` | Giữ setting `ShippingHub.RateSyncPeriodSeconds` (0 đổi code); ba ghi "đã khai, chưa có job đọc" ở shp-001 §6.4, arch §3.7 + dòng nợ §15. Job đồng bộ bảng giá mở lại khi người xác nhận GHN có API biểu phí (R3-2) và `D-526` (3) chốt công thức | `D-yy (thay thế D-535)` | `W21-1` · `dong-wp` WP-21 |

`D-511` vẫn **ĐỀ XUẤT — chờ người**; `D-531`/`D-532` TẠM CHỐT.

## 5. Nợ / rủi ro

1. **Hai điều kiện của `D-533` chưa có cổng máy** — ORCH/`rev` tự kiểm trước `W21-2`: (a) DOCREV phủ diff `b4a920af..0cf125d1` của shp-002 (tạm duyệt **mất hiệu lực** nếu ra P1/P2); (b) SRS đổi sau v0.4.2 mà không qua DOCREV ⇒ mất hiệu lực. Chủ: ORCH `W21-1`.
2. **P3 cũ #3 của DOCREV (đáng chú ý):** dòng ~465 vẫn bắt `23505` rồi đọc/ghi tiếp trong UoW của `ShpDiscrepancies` — đúng điều §12 B1 nay cấm. Cùng #9–#12 (dẫn `ShipmentAppService.cs:217` là `Begin` chứ INSERT ở `:247`; dòng cột `:118`; §5.2 chưa đặt tên unique của `ShpShipmentEvents`; sơ đồ tuần tự dòng 266 chưa vẽ UoW mới) ⇒ `D-533` buộc sửa hoặc ghi nợ có chủ trước `dong-wp`. Chủ: `ba` ở `W21-1`.
3. **P10: controller webhook `[AllowAnonymous]` chờ người** (rate limit + endpoint, Q10, vùng cấm; `D-424`) — **không** mở trong chuỗi `gd3-2`. **P4 (ghi nhận doanh thu) chặn release.**
4. **Điểm chặn release từ `N245` giữ nguyên:** R6 (GHN có chống trùng `client_order_code`?) cần `D-xx` riêng · API production GHN cấm (M5) · sandbox/OTP GHN do người (R3-2) · `D-511`/`D-531`/`D-532` chờ người · merge `main` chỉ khi người ký.
5. **Chưa đo trên Windows:** build/test không chạy (WP thuần tài liệu); số nền mang theo từ `N245`: build 0 error/8 warning · unit **4318** · integration **576** (CI Linux) · Vitest 293 · visual 92.
6. **Nợ cũ giữ nguyên:** `kiem-tat-ca` Windows 68/70 (`B2`, `Y1`); `pnpm build` Windows EPERM; `rev` N244 chưa đọc hết diff WP-20 (§5 #3 của N245); `XC-005` §5.1 thiếu 7 dòng `loyalty_*`; flaky `AddressNormalizationTests.TC08_BR007`.
7. **Hàng rào:** hook báo "thiếu khối JSON cuối" với `decider` ×2 dù báo cáo có khối JSON (dương tính giả — cùng hiện tượng `N245` §5 #8; `artifacts/agents/canh-bao.jsonl`). Hook `guard-code-lookup.mjs` chặn `Grep` của `ba` 2 lần dù đã gọi `codegraph_explore` 6 lần (có vẻ không đếm lời gọi codegraph); vì thế tài liệu trích model config thay vì tệp migration — người/`ops` nên xem hook này.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code + test theo (b); đổi sang (a′) là một hàng nhỏ `be`+`qa` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" |
| 2 | **R6**: GHN có chống trùng `client_order_code` không? | Người xác minh ở sandbox GHN | Cờ `D-534` mặc định tắt giảm phơi nhiễm | Dán kết quả sau `/chay-phien-code chuoi=gd3-2` ⇒ `decider` ghi `D-xx` |
| 3 | P10: duyệt rate limit + endpoint webhook ẩn danh (Q10) | Chưa mở controller trong chuỗi này; người duyệt khi tới lượt | Code tầng xác thực/xử lý được làm, controller công khai không | Dán sau lệnh trên |
| 4 | PR nháp `tich-hop/gd3-2` → `main` (CI chạy nhờ PR) | như `N224` | — | người mở PR; merge `main` chỉ người |

(Hai câu mở của `ops` ở `N245` §5 #4 đã **đóng**: `D-534`, `D-535`.)

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W21-0` → mở `W21-1`.**

- Hàng kế theo `PH next`: **`W21-1`** (`code`, bước `F0–F2b`, mã `SHP-002`, vai ORCH · arch · docrev · decider): điều kiện vào `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` (đã exit 0). **Trước `W21-2`** phải có: DOCREV phủ diff `b4a920af..0cf125d1` + P3 #11 (`D-533`); `ba` ba sửa tài liệu theo `D-534`/`D-535` (shp-001 §6.4 · `SHP-001-arch` §3.7 + §5.4 · shp-002 §6.3 + §15). `arch` khi chạm ≥ 2 module/schema/contract; **không** mở controller `[AllowAnonymous]` (P10).
- Baseline mang theo: build 0 error/8 warning · unit **4318** · integration **576** (CI Linux) · Vitest 293 · visual 92 (0 skipped) · hooks 49/49.

```text
Trạng thái phiên: XONG W21-0 → mở W21-1.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · cắt từ `origin/tich-hop/gd3-2` (`dfd6f08b`) · commit đóng phiên N246 (nguồn sự thật `git log -1`).
- Đẩy `origin/feat/gd3-wp21-webhook-van-don` (`-u`). Hàng `doc-gate` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `ba` | 1 | sửa P2 #1/#2; 0 ngoài vùng; chạy `check-feature-doc.ps1` tự báo exit 0 (ORCH chạy lại: exit 0) |
| `docrev` | 1 | vòng kiểm nhanh `DOC-OK`; 3 dòng `graph:`; đo SQL trong `BEGIN…ROLLBACK` |
| `decider` | 3 (tuần tự) | `D-533` · `D-534` · `D-535`; không ghi được biên bản (ngoài `scopes.json`) ⇒ ORCH ghi |
| ORCH | — | `PH`, baseline, chạy lại mọi script kiểm, sửa biên bản tạm duyệt (3 dòng), `07`, handover |
| Khác (`arch` `be` `fe` `qa` `rev` `ops`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt: 0. Cảnh báo hook: 2 (dương tính giả "thiếu khối JSON" với `decider`). Hạn mức `/usage`: chưa đo.

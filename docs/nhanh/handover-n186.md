# Handover N186 — WP-52 / hàng `U52-4` (chuỗi `ui-2`, F6 + G6) — CHẶN

> Phiên `N186` · chuỗi `ui-2` · WP-52 · hàng `U52-4` (`ops · ORCH`) · nhánh `feat/ui-wp52-ci-linux`
> (đỉnh trước phiên `b2fb7a1`) · ngày 04/12/2026.
> Kết quả: **G6 `-DayDu` CHƯA XANH ở môi trường nào** ⇒ `PH blocked`, **không** fast-forward `tich-hop/ui`.
> Nguyên nhân chính: **bước 12 ngân sách bundle Linux đỏ 9/9 route 317–322 KB > 200 KB** (nợ có sẵn từ WP-46…51,
> Windows bỏ qua bước này theo `D-335`); thêm bước 16 p95 trong container **chưa kết luận** (chờ CI Linux).
> **0 dòng mã sản phẩm, 0 migration.** Quyết định mới: **`D-410`** (DEC, TẠM CHỐT).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline (host Windows) | **XANH** — build **0 error/9 warning có sẵn** · unit **2691/2691** · link **PASS** (1539 link, 3274 backtick, 0 chết) · mermaid **214 khối/0 lỗi** · hooks **49/49** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` · `node --test .claude/hooks/test/hooks.test.mjs` |
| Giới hạn Windows sau bộ ảnh Linux | **Đỏ 19/19 ca tĩnh**; ca tĩnh `/login` lệch **3318 px (ratio 0.01)** — font/rasterization, không phải dữ liệu ⇒ Windows **không còn** là cổng đầy đủ (`D-410`) | `pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts 01-tinh` trên Windows · `artifacts/agents/n186-visual-win-probe.log` |
| G6 `-DayDu` trong container Linux `u52-sinh-anh` (Ubuntu 24.04, đúng image sinh 236 ảnh; DB sạch `ecommerce_u52_n186`; Redis db15) — **baseline ĐÃ COMMIT** | Bước **1–11 XANH** (build · unit **2691** · integration **171** · mermaid 214/0 · cổng tài liệu · FE typecheck **0 lỗi** · Vitest · lint · contrast · storybook · i18n **1661 = 1661**); **bước 12 ĐỎ exit 1**: **9/9 route danh sách 317–322 KB > 200 KB**; 5 route vượt `NganSachByte` **261–272 KB** (`order/manage 319382 > 267264`; `pos/bill/list 319993 > 269312`; …) | `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` trong container · `artifacts/agents/n186-g6/g6c-committed-baseline.log` |
| G6 — chẩn đoán với baseline **tạm chỉ trong bản sao container** (KHÔNG commit) | Bước **12–15 XANH**: bundle · `gen:api` **0 diff** · bất biến DB · test-cổng **63/63**; **bước 16 ĐỎ exit 1**: p95 **28,20 ms** / **17,90 ms** (median 16,70/16,60; ngưỡng **16,7**) — container Docker Desktop chia CPU ⇒ **chưa kết luận** | `artifacts/agents/n186-g6/g6e-diag.log` · `fe-perf-datatable.log` |
| Bước 17–18 (chạy tay trong cùng container) | **E2E 8/8 passed (52,2 s)** · **visual 92/92 passed (6,7 m)**; matrix axe `critical=0`, `soRouteBoQua=0` | `artifacts/agents/n186-e2e-manual.log` · `artifacts/agents/n186-g6/visual-linux.log` |
| `ops` F6 — đường lùi + deploy doc | `docs/ops/UI-52-deploy.md` §6 xác nhận đường lùi BR-14 (bộ ảnh Windows `git checkout f486072 -- …/__screenshots__`; `ci.yml` bằng **một** `git revert`; không force/đổi branch protection); thêm **§9** (+52 dòng) ghi số đo N186 + `D-410` | `docs/ops/UI-52-deploy.md` §6/§9 · link PASS **514 tệp/1539 link** |
| Phạm vi | **0 dòng mã sản phẩm** · 0 `.cs` · 0 migration · không đổi `schema.d.ts`/`ci.yml`/`package.json` | `git diff --stat b2fb7a1` |

## 2. Chưa xong / cắt giữa

- **G6 chưa xanh ⇒ hàng `U52-4` = `PH blocked`; KHÔNG fast-forward `tich-hop/ui`** (`M3`, `D-410` ⑥(5)).
- **Không có tệp mã nào sửa dở.** Việc còn lại là **quyết định của người**:
  1. **Bundle Linux**: 9/9 route 317–322 KB > ngưỡng 200 KiB; baseline đăng ký (`win-dev`, 2026-12-01, `D-361`, WP-45/U45-4) chỉ 261–272 KB ⇒ lệch 52–213 KB/route. **Không** re-baseline để xanh (`D-361` ①(6), `CLAUDE.md` §3). Cần số **CI Linux** (`U52-n1`) để xác minh phép đo trước khi chọn hướng vá hay ngoại lệ có thời hạn.
  2. **p95 DataTable**: 28,20/17,90 ms trong container (median sát 16,7) — **chưa kết luận**, `D-360` ② đặt phép đo trên CI Linux.
  3. **`D-410`** cần người xác nhận: từ sau WP-52, G6 `-DayDu` hợp lệ trong Linux (container chuẩn/CI), Windows không còn là cổng đầy đủ.
- Baseline bundle tạm **chỉ tồn tại trong bản sao container** (`/work/tools/ngan-sach-bundle-baseline.ps1`, `NenTang=linux-ci`) — **không** nằm trong repo, **không** được copy về.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`. DB dùng để chạy cổng: `ecommerce_u52_n186` (tạo mới + `DbMigrator` chạy trong container, exit 0; chỉ fixture) · Redis **db15** (riêng, không `FLUSHALL db0`). **Không** chạm DB dev/production. Container `u52-sinh-anh`: cài thêm **pwsh 7.4.6**, `tools/node_modules` (jsdom/mermaid), đồng bộ mã HEAD bằng `git -c core.autocrlf=false archive`; baseline bundle tạm chỉ trong container. Dọn bằng `-CheDo Don` khi đóng chuỗi.

## 4. Quyết định mới

- **`D-410`** — **TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2)**: G6 `-DayDu` **chỉ hợp lệ trong Linux** (container đúng image sinh ảnh hoặc CI `ubuntu-latest`); Windows không còn là cổng đầy đủ (đo 19/19 đỏ, `/login` 3318 px); p95 container **không kết luận** — chờ `U52-n1`; **không** re-baseline bundle 317–322 KB (`D-361` ①(6)). Hàng đợi xem lại: `docs/agents/hang-doi-xem-lai.md` dòng `D-410`.
- Checker ORCH tự chạy: `check-agent-artifact.ps1 -Kind decision -Id D-410` → **DAT** exit 0.

## 5. Nợ / rủi ro

1. **Nợ bundle (chặn merge):** 9/9 route danh sách 317–322 KB > 200 KiB, có từ WP-46…51; cổng Windows bỏ qua bundle (`D-335`) và CI chưa từng chạy tới bước 12 (`D-404` ② đỏ sớm ở cổng tài liệu) ⇒ **chưa có số CI Linux thẩm quyền**. Chủ: WP-47/UI WP (tối ưu) hoặc người (ngoại lệ có `D-xx` + chặn release).
2. **p95 DataTable:** số container không thẩm quyền; nếu CI `U52-n1` đỏ ⇒ nợ thật (chủ WP-47/`ds`), merge dừng; không đổi 16,7 ms.
3. **Windows không còn cổng đầy đủ** (`D-410`): mọi phiên sau phải chạy G6 trong Linux; nếu ai chạy Windows với bộ ảnh Linux sẽ thấy 19/19 đỏ giả.
4. **Bẫy `git archive` + `core.autocrlf=true`:** archive từ cây Windows chuyển CRLF ⇒ `gen:api` báo drift giả (đã sửa bằng `git -c core.autocrlf=false archive` và sync LF). Ghi vào deploy doc §9? (đã ghi ở §4 sự cố nếu cần).
5. **P2 tài liệu còn mở (từ `rev` N185):** F-1 BR-07/08 “236 `M`” vs 163 `M` + 73 trùng byte; F-2 BR-11/12 chưa ghi `D-407`. Không chặn.
6. **Môi trường còn chạy:** container `u52-sinh-anh` + image 5,1 GB + DB `ecommerce_u52_n185`, `n185b`, `n186`; dọn khi đóng chuỗi.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-52 → mở lại `U52-4` (đang `PH blocked`, chờ người)**

- **Người** xử lý 3 câu ở bảng “Chờ người” cuối phiên (bundle · xác nhận `D-410` · chạy `U52-n1`).
- Sau khi có quyết định: gỡ chặn (`phien.ps1 -Chuoi ui-2 release -Id U52-4`) hoặc trả lời trong phiên kế; **chỉ fast-forward `tich-hop/ui` khi G6 xanh thật** (`M3`).
- **Không** làm lại: baseline, `D-408`/`D-409`, 236 PNG, testplan/a11y/review. **Không** chạy `-Phase sinh`.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `b2fb7a1`. Commit đóng phiên N186 (handover + `D-410` + dòng hàng đợi + deploy doc §9 + `07` §13 + state) nằm **trên** `b2fb7a1` — SHA thực: `git log -1`.
- **Đã push** nhánh WP (SHA thực: `git log -1`). **Chưa** đưa vào `tich-hop/ui` (G6 chưa xanh). **Chưa** có PR (PR gộp mở ở `U52-n2` theo `D-407`).

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `decider` | 1 | 0 | `D-410` TẠM CHỐT; 2 tệp đúng vùng; checker DAT |
| `ops` | 1 | 0 | `docs/ops/UI-52-deploy.md` §9 (+52 dòng); link PASS; hook cảnh báo “thiếu khối JSON” nhưng hand-back có JSON |
| **ORCH** | — | **0** | baseline, G6 trong container, chẩn đoán, E2E/visual tay, handover, commit |

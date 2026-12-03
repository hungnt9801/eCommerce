# Handover N182 — WP-52 / hàng `U52-2` (chuỗi `ui-2`, U2 dựng) — DỞ DANG (chặn môi trường)

> Phiên `N182` · chuỗi `ui-2` · WP-52 · hàng `U52-2` (`ops · qa`) · nhánh `feat/ui-wp52-ci-linux`
> (từ `origin/tich-hop/ui` = `f486072`; đỉnh trước phiên `d4b0bb4`) · ngày 03/12/2026.
> `hang.vai` = `ops · qa`; `buoc` = `U2 dựng`; phạm vi = `hang.noiDung` (sinh 236 PNG Linux theo `U52-1`).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh |
|---|---|---|
| Điều kiện vào | **XANH** — WP-52 không có mã tài liệu | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` → exit 0 |
| Baseline link | **PASS** — 487 tệp · 1 520 link · 3 192 backtick · **0** chết | `pwsh -File tools/kiem-link-tai-lieu.ps1` → exit 0 |
| Baseline mermaid | **214 khối · 0 lỗi** | `npm --prefix tools run check:mermaid` → exit 0 |
| Baseline hooks | **49/49 pass** | `node --test .claude/hooks/test/hooks.test.mjs` → exit 0 |
| Phiên bản máy | `node v24.16.0` · `pnpm 10.22.0` · `dotnet 10.0.404` · `playwright 1.64.1` | — |
| Đếm bộ ảnh tham chiếu | **236 PNG** tại `f486072` = **29** route (`02`–`28`, `en-02`, `en-03`) + **207** `story-*`; danh sách đường dẫn lưu `artifacts/agents/u52/anh-f486072.txt` (gitignored) | `git ls-tree -r --name-only f486072 -- apps/admin-web/e2e/visual/__screenshots__` |
| Image nền | **đã kéo** `mcr.microsoft.com/playwright:v1.64.1-noble` · 3.61 GB · digest `sha256:2f05f8a734509a7b3f26a912639488ee08f58a7b292d14d62271bcff9038768f` | `docker pull` |
| `ops` — script + Dockerfile | `tools/sinh-anh-linux.ps1` (self-chứa bash trong here-string, 6 `-CheDo` + 6 phase) · `tools/sinh-anh-linux/Dockerfile` (base Playwright 1.64.1-noble, .NET 10.0.400, Node 24.16.0, pnpm 10.22.0, docker CLI 27.5.1) · parse PowerShell **OK** | `Parser::ParseFile` → exit 0 |
| `ops` — P2 #1 (nợ `handover-n181` §5) | `docs/ops/UI-51-ci-patch.md` §3 step `11b` đã theo `D-406` ①: luôn đọc `axe-summary.json` (thiếu ⇒ exit 2; critical/boQua ≠ 0 ⇒ exit 1); `axe-matrix-summary.json` **chỉ** khi `07-matrix.spec.ts` có mặt, đọc `tong.tongDem.critical` + `tong.soRouteBoQua`; spec vắng ⇒ log bỏ qua | đọc tệp |
| DB sạch riêng | **đã tạo** `ecommerce_u52` (rỗng; **chưa** chạy DbMigrator) | `docker exec ecommerce-postgres psql -U ecommerce -d postgres -c 'CREATE DATABASE ecommerce_u52'` |
| Toolchain trong container | container `u52-build` (nay **exited**) cài xong: `node v24.16.0` · `npm 11.13.0` · `pnpm 10.22.0` · `dotnet 10.0.400` · `docker 27.5.1` · `fc-match Inter` = `WenQuanYi Zen Hei` (Inter không có trong base; app tự host qua `next/font`) | `/tmp/install.log` → `DONE`, exit 0 |
| **Sinh ảnh Linux** | **0 / 236** — chưa chạy được (xem §2, §5) | — |
| Tệp code sản phẩm | **0** — không đổi `apps/admin-web/{app,components,lib}`, `packages/**`, `schema.d.ts`, `package.json`, migration | `git status --porcelain` |

## 2. Chưa xong / cắt giữa

**DoD `U52-2` CHƯA đạt.** Phần còn lại, theo đúng thứ tự `docs/ui/11-ci-linux.md` §4.1:

1. **Commit image dẫn xuất** `ecommerce-sinh-anh-linux:u52` từ container `u52-build` — `docker commit` treo 2 lần
   (xem §5); chưa có image.
2. `-CheDo ChuanBi` (tạo container `u52-sinh-anh` mount `docker.sock` + copy `git archive HEAD` + `run.sh`).
3. `-Phase prepare`: `pnpm install --frozen-lockfile` → `dotnet build eCommerce.slnx` → DbMigrator trên
   `ecommerce_u52` → `pnpm build` → `build-storybook`.
4. `-Phase sinh` (lượt `--update` **duy nhất**) → kiểm mốc **236 dòng `M`** + so **tập đường dẫn** với §7 →
   **commit 236 PNG (một commit ảnh-only)**.
5. `-Phase kiem-route` + `-Phase kiem-story` **2 lượt sạch liên tiếp** (không `--update`), `git status` ảnh **rỗng**;
   manifest SHA-256 236 dòng + `axe-summary.json` + `axe-matrix-summary.json`.
6. Tệp triển khai `UI-52-deploy.md` (thư mục `docs/ops/`, **tạo ở U52-2**): cách chạy lại + số đo (phiên bản, digest, `fc-match`, 3 log, manifest), đường lùi
   (`git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__`), ghi rõ **story là cổng tay** (không required check).

**Chưa chạm mã sản phẩm** (đúng `CLAUDE.md` §4 / `D-331`): tệp sửa dở chỉ là `tools/sinh-anh-linux.*`,
`docs/ops/UI-51-ci-patch.md` (đã xong) và state registry.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`. Chỉ tạo **database rỗng** `ecommerce_u52` trong container `ecommerce-postgres`
(DB dev `ecommerce` không bị chạm; không cần `pg_dump`). Lùi: `DROP DATABASE ecommerce_u52` (không có dữ liệu).

## 4. Quyết định mới

**Không có `D-xx` mới.** Phiên chặn ở **môi trường**, không phải câu hỏi thiết kế; `D-405` ①/(a) và `D-406` ①
vẫn là căn cứ, chưa cần mở lại.

## 5. Nợ / rủi ro

**Chặn môi trường (đo được):**

1. **BuildKit treo khi giải nén .NET SDK**: `docker build` dừng ở bước `dotnet-install.sh` "Extracting archive"
   ≥ 35 phút, **IO đĩa = 0**, CPU ~0 — lặp **2 lần** (BuildKit cache đã có base + apt). Không phải lỗi Dockerfile:
   tarball tải trên host OK (240 MB, ~1,5 MB/s).
2. **Docker Resource Saver pause container idle**: `u52-build` bị `Up (Paused)` khi rảnh ⇒ `docker commit` treo;
   đã unpause + keepalive nhưng VM tiếp tục treo.
3. **`docker commit` treo 2 lần** (kể cả container đã `exited`), không sinh image.
4. **Cạn bộ nhớ host**: RAM 19,9 GB · Docker VM 10 GB · **host free 0,6 GB** lúc dừng; Docker đã **OOM-kill
   container của dự án khác**: `loopforge-platform-1`, `tradingbot_timescaledb`, `loopforge-mysql-1` (exit **137**).
   `ecommerce-postgres` + `ecommerce-redis` vẫn healthy.
5. **Đĩa Docker rất chậm**: trích layer ~1–3 MB/s; `docker_data.vhdx` ~19,3 GB trên C: (C: còn ~19,8 GB).

**Hệ quả:** đường (a) của `D-405` ① **không hoàn tất được trên máy này ở trạng thái hiện tại**. Cần người can thiệp
tài nguyên Docker (xem §6) hoặc duyệt phương án (b).

**Rủi ro nếu phiên sau chạy lại y nguyên:** treo lại + OOM tiếp; **không** được coi "treo" là "ảnh xanh",
**không** `continue-on-error`/nới `maxDiffPixelRatio`/bỏ ca (`K-03`).

**Chờ người:**

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách |
|---|---|---|---|---|
| 1 | Xử lý môi trường Docker để chạy được (a)? | **Khuyến nghị:** khởi động lại Docker Desktop (giải phóng VM treo), đặt RAM Docker ≥ 12 GB, **tắt Resource Saver**, ưu tiên đĩa/thêm dung lượng C:; rồi chạy lại `U52-2` | Đã dựng sẵn script + Dockerfile + tarball toolchain (`artifacts/agents/u52/vendor/`, gitignored) + DB rỗng | Dán sau `/chay-phien-code chuoi=ui-2` ở phiên kế |
| 2 | Nếu không đủ tài nguyên máy: duyệt chuyển phương án **(b)** `workflow_dispatch` trên `ubuntu-latest`? | **Khuyến nghị:** chỉ chọn khi (1) bất khả thi; (b) cần người đưa workflow lên `main` (vùng cấm agent, `D-405` ①) | Chưa tạo workflow tạm (ngoài quyền agent) | Dán sau lệnh phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-52 → mở lại WP-52 (hàng `U52-2`)**

- Xử lý **chờ người #1** (tài nguyên Docker) rồi chạy tiếp từ **§2 bước 1** (`docker commit` → `ChuanBi` → `prepare`
  → `sinh` → 2 lượt `kiem` route + story → `CopyRa` → commit ảnh → `UI-52-deploy.md`).
- **Không** làm lại phần đã xong: tooling `tools/sinh-anh-linux.*`, patch `UI-51-ci-patch.md` §3 `11b`,
  image nền đã kéo, DB `ecommerce_u52` đã tạo.
- **Không** nới ngưỡng/bỏ ca; ảnh chỉ sinh lại theo **236 đường dẫn** §7 (danh sách đã lưu ở
  `artifacts/agents/u52/anh-f486072.txt`).

```text
Đọc `docs/nhanh/README.md`, `docs/nhanh/decisions.md`, `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-52
và handover `docs/nhanh/handover-n182.md`. Chạy baseline 6 lệnh ở `docs/nhanh/08-session-protocol.md` §4, ghi số.
Phiên N182 **dừng giữa** WP-52 (hàng U52-2): làm tiếp **đúng phần còn lại** ghi ở handover §2 — **không** làm lại
phần đã xong, **không** mở rộng phạm vi. Kết thúc bằng đo lại + cập nhật handover.
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`, đỉnh trước phiên `d4b0bb4`; commit đóng phiên ở dưới, **đã push** `origin`
  (SHA thực: `git log -1`).
- **Chưa** đưa vào `tich-hop/ui` (chỉ FF ở hàng `dong-wp` khi G6 xanh; phiên này không phải `dong-wp`). **Chưa** có PR.
- Container `u52-build` để **exited** (giữ để phiên sau có thể `docker commit` nếu môi trường ổn); DB
  `ecommerce_u52` rỗng còn nguyên.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `ops` | 1 | 0 | 1 cảnh báo "thiếu khối JSON cuối" (`lanChan:0`, hạn chế đã biết ở `scopes.json`); ghi 3 tệp đúng vùng |
| **ORCH** | — | **0** | 0 tệp ngoài vùng; chạy baseline + các lệnh Docker/đo; không tự sửa tệp vai |

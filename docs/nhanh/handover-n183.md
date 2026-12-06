# Handover N183 — WP-52 / hàng `U52-2` (chuỗi `ui-2`, U2 dựng) — DỞ DANG (bộ visual chưa tất định trên DB sạch)

> Phiên `N183` · chuỗi `ui-2` · WP-52 · hàng `U52-2` (`ops · qa`) · nhánh `feat/ui-wp52-ci-linux`
> (từ `origin/tich-hop/ui` = `f486072`; đỉnh trước phiên `e8c9034`) · ngày 04/12/2026.
> `hang.vai` = `ops · qa`; `buoc` = `U2 dựng`; phạm vi = sinh 236 PNG Linux + `docs/ops/UI-52-deploy.md`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh |
|---|---|---|
| Điều kiện vào | **XANH** — WP-52 không có mã tài liệu | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` → exit 0 |
| Baseline link | **PASS** — 488 tệp · 1 521 link · 3 201 backtick · **0** chết | `pwsh -File tools/kiem-link-tai-lieu.ps1` → exit 0 |
| Baseline mermaid | **214 khối · 0 lỗi** | `npm --prefix tools run check:mermaid` → exit 0 |
| Baseline hooks | **49/49 pass** | `node --test .claude/hooks/test/hooks.test.mjs` → exit 0 |
| Baseline cổng nội bộ | **KHÔNG hoàn tất** — `test-cong-kiem.ps1 -ChiKiemMoc` bị cắt ở 120 s (timeout của công cụ chạy lệnh), chưa có số cuối | `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| Image dẫn xuất | **CÓ SẴN** — `ecommerce-sinh-anh-linux:u52` 5,10 GB, id `sha256:0d0045e2…`; toolchain trong container: node 24.16.0 · pnpm 10.22.0 · dotnet 10.0.400 · playwright 1.64.1 · docker CLI 27.5.1 | `docker image inspect`; `run.sh env` |
| `ops` — sửa script | **6 chỗ**: `Invoke-Docker` là advanced function nuốt cờ ngắn `-d/-v/-f/-p` ⇒ đổi `--detach/--volume/--tag/--file/--parents`; `rm --force`; thêm `mkdir --parents /work` (image commit tay không có `/work`) | parse `PARSE-OK`; đã chạy thật |
| `ops` — `prepare` | **exit 0** — `pnpm install --frozen-lockfile` · `dotnet build` · DbMigrator (144 bảng, 1 user seed) · `pnpm build` · `build-storybook` | `-CheDo Chay -Phase prepare` |
| DB sạch chuẩn | `ecommerce_u52` tạo lại + migrate; **trước mỗi lượt phải `redis-cli FLUSHALL`** (nếu không: cache OpenIddict cũ ⇒ mọi luồng đỏ `EntityNotFoundException OpenIddictApplication`) | docker |
| 8 luồng E2E | **8/8 xanh** trên DB sạch (đúng thứ tự `-DayDu`: E2E trước visual) | `pnpm --filter @ecommerce/admin-web e2e` → 55,1 s |
| **Lượt sinh `--update`** | **route 92/92 xanh (6,8 phút)** · **story 386/386 xanh (15,0 phút)** | `-CheDo Chay -Phase sinh` → exit 0 |
| Ảnh sinh ra | **236 PNG** trên đĩa (29 route + 207 story); **163 đổi byte**, **73 byte trùng** (đúng cho phép `11-ci-linux` §7.3); **0 A/D/tệp lạ**; tập đổi **⊆** danh sách 236 của `f486072` | `git status --porcelain …/__screenshots__` |
| Axe | route `tong.dem.critical=0`, `soRouteBoQua=0`; matrix `tong.tongDem.critical=0`, `soRouteBoQua=0` | `artifacts/agents/sinh-anh-linux/run/axe-*-summary.json` |
| Manifest SHA-256 | **236 dòng** (207 story) — `artifacts/agents/u52/manifest-sha256.txt` (gitignored) | `sha256sum` |
| Commit ảnh | `9328fb2` — **163 PNG** (một commit ảnh-only) | `git log -1` |
| `D-408` | mask hẹp `main table thead` cho ca `#5` + sinh lại **duy nhất** `05-product-inventory.png`; commit `50499b0` | `git log -1` |
| Tài liệu | `docs/ops/UI-52-deploy.md` (mới, 7 mục, ghi rõ chặn còn mở); `docs/ui/11-ci-linux.md` BR-05 + §3.1.1 + §4.2 theo `D-408` | đọc tệp |
| Mã sản phẩm | **0 thay đổi** — không đụng `apps/admin-web/{app,components,lib}`, `packages/**`, `schema.d.ts`, `package.json`, migration | `git diff --stat` |

## 2. Chưa xong / cắt giữa

**DoD `U52-2` CHƯA đạt: 2 lượt kiểm sạch liên tiếp (route + story) không qua được.** Đo được, theo đúng thứ tự:

1. **Lượt sạch khi DB đã tích luỹ fixture của lượt trước** (22 phiếu > `PAGE_SIZE=20`): **7 đỏ** (#5/#6/#8/#13/#16/#19/#21 …), lệch 33–49 % pixel do **chiều cao bảng** đổi.
2. **Lượt sạch sau reset DB chuẩn** (trước `D-408`): **91/92**, chỉ `#5` đỏ — 2 445 px (ratio 0,01 = 0,19 %) > ngưỡng 0,001.
3. **Sau `D-408` + reset DB chuẩn**: **91/92**, `#13 pos/bill/list` đỏ — 1 619 px (ratio 0,01): khối lọc (`Trạng thái` + nút `Lọc`) **dịch ngang 12 px** giữa hai lượt; tbody đã mask nên chỉ còn phần tử lọc.
4. **#13 chạy lặp 3 lần trên DB tích luỹ**: cả **3/3 đỏ 466 555 px** (bảng cao hơn) ⇒ xác nhận phụ thuộc mạnh vào trạng thái DB.
5. **Chưa chạy lượt kiểm sạch nào cho story** (mới có lượt sinh 386/386).

**Nguyên nhân đo được (không phải lỗi mã sản phẩm):** bộ visual tạo **fixture mới mỗi lượt** (`taoFixture`) và `runId` 17 chữ số đổi mỗi lượt (`taoRunId`, Inter không tabular); bảng auto-layout co bề rộng cột/chiều cao theo `tbody`; `maskChung` chỉ che nội dung `tbody`, **không** che hình học. Trên DB dev tích luỹ (Windows) các bảng bão hoà nên không lộ; trên **DB sạch** thì lộ. Điều này **mâu thuẫn** với giả định của `docs/ui/11-ci-linux.md` §3.1.1 ("DB sạch ⇒ fixture tất định") và làm `U52-n1` (CI `ubuntu-latest`, DB sạch + `runId` mới) có rủi ro đỏ ở `#13`.

**Đã lùi đúng luật:** không nới `maxDiffPixelRatio`, không bỏ ca, không `test.skip`, không `continue-on-error`, không sửa mã sản phẩm. `D-408` chỉ là mask hẹp có tiền lệ (`D-338`) và đã cập nhật BR-05.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`. DB `ecommerce_u52` (container `ecommerce-postgres`) được tạo/xoá nhiều lần trong phiên; không chạm DB dev `ecommerce`, không có dữ liệu thật. Lùi: `DROP DATABASE ecommerce_u52` (không có dữ liệu).

## 4. Quyết định mới

- **`D-408`** (TẠM CHỐT, decider, uỷ quyền M2; `reviewBefore = release`): thêm **một** mask hẹp `page.locator("main table thead")` cho ca `#5 product/inventory` (recipe `D-338`), sinh lại duy nhất ảnh #5, sửa BR-05 của `docs/ui/11-ci-linux.md` thành "rỗng TRỪ đúng một hunk ca #5". Điều kiện gỡ: có DB tất định (`U42-4`/`U51-n`). Đã ghi `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` nào khác; câu hỏi về tính tất định của bộ visual **chưa được chốt** — cần người/decider ở phiên sau.

## 5. Nợ / rủi ro

1. **Rủi ro cao:** ảnh đã commit sinh trên **một** trạng thái DB chuẩn (một `runId`). CI sẽ render lại với `runId` mới; ca `#13` đã đo lệch 12 px giữa hai lượt ⇒ **có thể đỏ trên CI**. Chưa có bằng chứng 2 lượt sạch để loại trừ.
2. **Mâu thuẫn hợp đồng:** `11-ci-linux.md` §3.1.1 đòi "DB sạch", nhưng bộ visual chỉ ổn định trên DB bão hoà (dev). Cần quyết: (a) thêm wait/fixed-width/mask hình học cho các ca bảng/lọc (mở rộng phạm vi test), (b) chấp nhận `U52-n1` làm phép thử và xử lý nếu đỏ, (c) chốt DB chuẩn có seed cố định.
3. **Redis cache:** mọi lần tạo lại DB phải `FLUSHALL`, nếu không 8/8 E2E đỏ với `EntityNotFoundException OpenIddictApplication` — đã ghi trong deploy doc.
4. **`test-cong-kiem.ps1 -ChiKiemMoc` chưa có số cuối** (timeout 120 s của công cụ); chạy lại với thời gian dài hơn ở phiên sau.
5. **Story** mới có lượt sinh (386/386); chưa có lượt sạch — story là cổng tay (`D-405` ②).
6. Container `u52-sinh-anh` còn chạy; `u52-build` exited. Không xoá để phiên sau chạy lại nhanh.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-52 → mở lại WP-52 (hàng `U52-2`)**

- Đọc `D-408` + `docs/ops/UI-52-deploy.md` §"CHẶN CÒN MỞ"; quyết hướng tất định hoá bộ visual (mask/style/wait hoặc seed DB) **trước** khi chạy lại 2 lượt sạch.
- Quy trình tái lập đã có trong `docs/ops/UI-52-deploy.md` §3: **`FLUSHALL` Redis → drop/create `ecommerce_u52` → DbMigrator → 8 luồng E2E → `-Phase kiem-route` → `-Phase kiem-story`**; reset DB giữa hai lượt.
- **Không** làm lại: 163 PNG đã commit (`9328fb2`), ảnh #5 (`50499b0`), `D-408`, `UI-52-deploy.md`, BR-05.
- **Không** nới ngưỡng/bỏ ca; mọi mask/style mới phải có `D-xx`.

```text
Đọc `docs/nhanh/README.md`, `docs/nhanh/decisions.md`, `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-52
và handover `docs/nhanh/handover-n183.md`. Chạy baseline 6 lệnh ở `docs/nhanh/08-session-protocol.md` §4, ghi số.
Phiên N183 **dừng giữa** WP-52 (hàng U52-2): làm tiếp **đúng phần còn lại** ghi ở handover §2 — **không** làm lại
phần đã xong, **không** mở rộng phạm vi. Kết thúc bằng đo lại + cập nhật handover.
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`, đỉnh trước phiên `e8c9034`; commit trong phiên: `9328fb2` (163 PNG), `50499b0` (`D-408` mask + ảnh #5), và commit đóng phiên (tooling + docs + state) ở dưới.
- **Đã push** `origin` (SHA thực: `git log -1`). **Chưa** đưa vào `tich-hop/ui` (chỉ FF ở hàng `dong-wp` khi G6 xanh; phiên này không phải `dong-wp`). **Chưa** có PR.
- Container `u52-sinh-anh` còn chạy (image `ecommerce-sinh-anh-linux:u52`); DB `ecommerce_u52` hiện là trạng thái DB chuẩn + fixture của lượt #13 lặp.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `ops` | 2 | 0 | sửa `tools/sinh-anh-linux.ps1` (6 chỗ); tạo `docs/ops/UI-52-deploy.md` |
| `fe` | 1 | 0 | chẩn đoán luồng ③ (chỉ đọc) |
| `qa` | 1 | 0 | thêm mask ca #5 (`D-408`) |
| `decider` | 1 | 0 | `D-408` + sửa tham chiếu chết |
| `ux` | 1 | 0 | sửa BR-05 + §3.1.1 + §4.2 |
| `ba` | 1 | 1 | bị chặn vùng ghi `docs/ui/**` — chuyển đúng vai `ux` |
| **ORCH** | — | **0** | 0 tệp ngoài vùng; chạy baseline, Docker, DB, các cổng và ảnh |

# Handover N279 — WP-54 / hàng `W54-2c` (chuỗi `gd3-3`, `code`) — XONG: tự host Inter (7 woff2 byte-giống Google), bỏ `next/font/google`, `D-593`

> Phiên `N279` · chuỗi `gd3-3` · WP-54 · hàng `W54-2c` (vai `fe`; `decider` ghi `D-593`) · nhánh `feat/gd3-wp54-ci-nhanh` · ngày 21/12/2026.
> Phạm vi hàng: `apps/admin-web/app/layout.tsx` + `apps/admin-web/app/fonts/**` (0 `.cs`, 0 `ci.yml`, 0 migration, 0 ảnh chuẩn, 0 `e2e/**`).

## 1. Đã xong — việc + số đo

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết (baseline) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pnpm lint` · `pnpm typecheck` (apps/admin-web, ORCH chạy lại độc lập) | 0 · 0 | — |
| `pnpm test` (apps/admin-web, ORCH chạy lại) | 0 | **20 file, 341 ca** pass |
| `pnpm build` (Windows máy dev, ORCH chạy lại) | **1** | biên dịch ✓ 39,8 s, static pages 4/4 ✓; đỏ **chỉ** ở `.next/standalone`: `EPERM: symlink` (Node `fs.symlinkSync` kiểu `dir` cũng EPERM độc lập với font — lỗi môi trường Windows, không phải thay đổi này) |
| `rg -l "fonts.googleapis\|fonts.gstatic" apps/admin-web/.next/static apps/admin-web/.next/server` | 1 | 0 tệp khớp |
| `rg "from \"next/font/google\"" apps/admin-web/app components ../packages/ui/src` | 1 | 0 import (chỉ còn nhắc trong chú thích/README) |
| CI Linux `workflow_dispatch` run `50696665063` (nhánh WP, SHA `087e8907`, ~32 phút) | **success** | 3/3 job xanh: `e2e-playwright`, `openapi-drift`, `cong-15-buoc`; bước "Build Web Admin" (có `pnpm build`) xanh; **`[27] so anh 27 route: 27/27 anh chuan khop (0 khac ngoai danh sach du kien doi) + 27 ca axe`**, 92 passed; `git diff --stat` thư mục `apps/admin-web/e2e` = rỗng (không cập nhật ảnh chuẩn); `TONG SO BUOC DAT: 27`; integration `Passed 825, Failed 0, Skipped 0 (3/3 shard)` |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` — 228 dòng (có `D-593`) |

**Sản phẩm của phiên** (commit `087e8907`, một commit để `git revert` một lần):

| Tệp | Nội dung |
|---|---|
| `apps/admin-web/app/layout.tsx` | bỏ `Inter` của `next/font/google` và `className={inter.variable}`; `import "./fonts/inter.css"` trước `globals.css` |
| `apps/admin-web/app/fonts/inter.css` | 7 `@font-face` (đúng thứ tự + `unicode-range` Google trả), `font-weight: 300 700`, `font-display: swap`, `html{--font-inter:"Inter","Inter Fallback"}` + mặt `Inter Fallback` (Arial, cùng số đo cũ) |
| `apps/admin-web/app/fonts/inter-<subset>.woff2` ×7 | cyrillic-ext, cyrillic, greek-ext, greek, vietnamese, latin-ext, latin — **7/7 sha256 trùng từng byte** tệp CI từng render (`.next/static/media` build 15/12), tổng 218 156 B |
| `apps/admin-web/app/fonts/OFL.txt` · `README.md` | giấy phép (nguyên văn `@fontsource/inter@5.3.0`) · URL gstatic, sha256, subset ↔ tệp, cách chặn mạng, đối chứng, cách tái sinh, cách lùi |
| `docs/nhanh/decisions.md` · `docs/agents/hang-doi-xem-lai.md` | `D-593` TẠM CHỐT (DEC) |

**Chứng minh "không gọi Google khi build":** `HTTP(S)_PROXY=http://127.0.0.1:9` sau `rm -rf .next` (cả cache). Đối chứng đỏ: `layout.tsx` cũ ⇒ `Failed to fetch Inter from Google Fonts (ECONNREFUSED)` exit 1; bản mới biên dịch + sinh static pages. Log: `artifacts/n279-build-blocked.log`, `artifacts/n279-build-control-oldlayout.log` (gitignored).

**Đối chiếu CSS cũ ↔ mới (`fe`):** 7/7 cặp (hash tệp, `unicode-range`) trùng, thứ tự giữ; 35 `@font-face` → 7; `Inter Fallback` cùng ascent 90,44 % / descent 22,52 % / size-adjust 107,12 %; mất 2 `<link rel=preload>` (`.p.` latin + vietnamese) ⇒ nợ §5 #2.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. Chưa làm có chủ (§5): preload hai tệp latin + vietnamese (commit riêng, `fe`); build chặn mạng exit 0 trên Linux (`qa`, `W54-4`); sửa chú thích tài liệu theo `D-593` (§5 #3).

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB).

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-593` | TẠM CHỐT (DEC) | (1) nhận `@font-face` tự viết thay `next/font/local` của `D-591` (3) — mục tiêu/cổng AQ3 giữ nguyên, chỉ đổi cơ chế (`next/font/local` không cho `unicode-range` riêng từng `src` ở Next 15.5.28: 1 lời gọi ⇒ chỉ mặt cuối dùng được; 7 lời gọi ⇒ 7 họ + 7 `Arial Fallback`, đổi cách chọn mặt). Điều kiện: (a) ảnh 27 route ngưỡng 0 trên CI Linux là cổng quyết định, đổi một pixel ⇒ `git revert` + về (b) chỉ cache `.next/cache`, không retry — **đã đạt ở run `50696665063`**; (b) rg 0 tham chiếu Google + 0 import `next/font/google`, `EPERM` Windows không sửa `output`, build chặn mạng exit 0 trên Linux do `qa` ở `W54-4` (không được ⇒ ghi nợ); (c) `font-weight` chỉ 300/400/500/600/700 hoặc từ khoá; (d) README có URL + sha256 + `OFL.txt` · (2) preload: chờ ảnh xanh rồi commit riêng trước `W54-4` · (3) arch/qa/ops/ORCH sửa chú thích (§5 #3). Xem lại: dispatch CI Linux của `W54-2c` (xong), `W54-4`, `W54-5` |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `pnpm build` exit 0 chưa lấy được **trên máy dev Windows** (`EPERM` symlink standalone, môi trường); bằng chứng xanh là bước "Build Web Admin" trong run CI Linux `50696665063`. Build chặn mạng chưa thử trên Linux | `qa` · `W54-4` |
| 2 | Preload `latin` + `vietnamese` đã mất (URL băm qua pipeline Next; không chuyển font sang `public/`, không chép tay `/_next/static/media/...`; `as="font" type="font/woff2" crossOrigin`; chỉ chạm `layout.tsx` + thư mục font). Không làm sạch được ⇒ bỏ, ghi nợ trong README font. Ảnh chuẩn không bị ảnh hưởng (`chup()` đợi `document.fonts.ready`) | `fe` · trước `W54-4` |
| 3 | Chú thích tài liệu theo `D-593`: `arch` — `docs/inbox/WP-54-arch.md` §4 điểm 2, bảng dòng 18, bảng AQ dòng 272; `qa` — `docs/tests/WP-54-testplan.md` dòng 33 (R-WP54-13) và dòng 128 (NC-9 đột biến thành "bỏ mặt `vietnamese` trong `inter.css`"); `ops` — `docs/ops/WP-54-ci-patch.md` dòng 289. Mô tả hàng `W54-2c` trong bảng/registry còn ghi `next/font/local` (bảng là view sinh từ registry — không sửa tay; `D-593` thay) | `arch`/`qa`/`ops`/ORCH · trước `W54-4` |
| 4 | Nhận định "`next/font/local` không cho `unicode-range` riêng từng `src`" là số đo của `fe` trên Next 15.5.28, chưa đối chiếu tài liệu Next; cổng ảnh vẫn quyết định | `fe` · khi nâng Next |
| 5 | `qa` phải thêm ca: rg 0 tham chiếu Google, quét `font-weight` ngoài tập `D-593` (c) (hiện chưa có ca máy cho hai điều này) | `qa` · `W54-4` |
| 6 | Header `OFL.txt` ghi "2016" (nguyên văn gói fontsource), Google ghi 2020 — giữ nguyên văn gói | `fe` · tuỳ |
| 7 | Hook báo "thiếu khối JSON" dương tính giả ở `decider` (họ nợ N260…) | `ops` |
| 8 | Quan sát CI: run này có shard thật `3/3` (`Passed 825, Failed 0, Skipped 0`), tổng ~32 phút (bước [10] ~26,6 phút, [27] 296,7 s) — số "trước/sau" của `D-591` (4) vẫn cần ghi ở `W54-5` | ORCH · `W54-5` |
| 9 | Máy dev: nhánh WP đã `--unset-upstream`; push ghi rõ `git push origin feat/gd3-wp54-ci-nhanh` | ORCH · mỗi phiên |

**Chờ người (một lần):** không có câu mới (`decider` tạm chốt `D-593`, đảo ngược bằng một `git revert`). Việc người đang chờ từ trước: `T-n` (ký 6 mã đỏ) và `W54-n` (áp `docs/ops/WP-54-ci-patch.md`, một commit riêng). Việc đã làm tiếp: thi công + chạy dispatch CI Linux lấy bằng chứng ảnh.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG W54-2c → mở `W54-2b` (vai `qa`: khe `D-496` ở `tools/probe-cong-tai-lieu.ps1` + test bảo vệ shard theo `D-592` (1) + quét hạn chờ `D-592` (b)).**

- Gọi vai **lần lượt**, không song song. `W54-2b` đồng thời sửa `docs/tests/WP-54-testplan.md` dòng 33/128 theo `D-593` (§5 #3) và thêm hai ca của §5 #5.
- `arch` sửa ghi chú §4 trước `W54-4`; `ops` sửa `WP-54-ci-patch.md:289`.

```text
Trạng thái phiên: XONG W54-2c → mở W54-2b.
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp54-ci-nhanh`; commit code `087e8907` (đã push), commit đóng `N279` (SHA: `git log -1`) chạm `docs/**`, `agents/state/**`. **Không** đẩy `tich-hop/gd3-3` (chỉ ở hàng `dong-wp`). Không PR, không `main`, không đụng `.github/**` (chỉ `gh workflow run ci.yml` trên nhánh WP để lấy bằng chứng ảnh, như đường G6 đã ghi).

## Hàng rào agent

| Vai | Lượt gọi (phiên N279) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, chạy lại lint/typecheck/test/build, rg, dispatch + theo dõi CI; không dò code bằng đồ thị |
| `fe` | 1 | thi công; 35 lượt công cụ; báo `docDeviation` (`@font-face` tay) |
| `decider` | 1 | `D-593`; hook báo thiếu khối JSON (dương tính giả, §5 #7) |
| `ba` · `docrev` · `arch` · `be` · `qa` · `rev` · `ops` | 0 | không thuộc hàng |

Ghi ngoài vùng lọt: 0 (`git status` trước commit: chỉ `apps/admin-web/app/**`, `docs/**`, `agents/state/**`). Hạn mức `/usage`: chưa đo.

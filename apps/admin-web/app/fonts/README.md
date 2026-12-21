# Font Inter tự host (`W54-2c`, WP-54 §4)

Mục đích: `next build` **không còn gọi mạng tới Google Fonts** (một lần đỏ thật: run `49619804834`, `nextFontGoogleFontLoader`
`TypeError`, `docs/nhanh/handover-n263.md`) mà **0 pixel đổi** ở 27 route ảnh chuẩn (ngưỡng 0, `D-331`/`D-332`).
Quyết định gốc: `docs/inbox/WP-54-arch.md` §4 · `D-591` (3).

## Tệp

| Tệp | Subset (Google) | Kích thước | sha256 | URL gstatic (v21) |
|---|---|---:|---|---|
| `inter-cyrillic-ext.woff2` | cyrillic-ext | 25 856 | `5c1368cd7e58bef125af1148b03939442a276e2d030c1482bd4515bd85f09e00` | `https://fonts.gstatic.com/s/inter/v21/UcC73FwrK3iLTeHuS_nVMrMxCp50SjIa2JL7W0Q5n-wU.woff2` |
| `inter-cyrillic.woff2` | cyrillic | 18 540 | `b79dfca183e19e3577c90b4add05baa6a75716d5e58bf61af6630a7412f57602` | `https://fonts.gstatic.com/s/inter/v21/UcC73FwrK3iLTeHuS_nVMrMxCp50SjIa0ZL7W0Q5n-wU.woff2` |
| `inter-greek-ext.woff2` | greek-ext | 11 244 | `5f0b6a188c6e7e0be0dae66440ebf35e9d2bb44975c087ca94031d43a97dbdbc` | `https://fonts.gstatic.com/s/inter/v21/UcC73FwrK3iLTeHuS_nVMrMxCp50SjIa2ZL7W0Q5n-wU.woff2` |
| `inter-greek.woff2` | greek | 18 972 | `1932849ebef7791733ea0d5c776682404405972ca981bb307652585224b8d3c0` | `https://fonts.gstatic.com/s/inter/v21/UcC73FwrK3iLTeHuS_nVMrMxCp50SjIa1pL7W0Q5n-wU.woff2` |
| `inter-vietnamese.woff2` | vietnamese | 10 284 | `aa031584c23259a29684cd3a10827d44864fbcf3e1d60752e967ae296752a0dc` | `https://fonts.gstatic.com/s/inter/v21/UcC73FwrK3iLTeHuS_nVMrMxCp50SjIa2pL7W0Q5n-wU.woff2` |
| `inter-latin-ext.woff2` | latin-ext | 84 800 | `67278d9f80ca49fbd23c1be15a0e541eb8fd4480ef4b48a4594ee48cf181039b` | `https://fonts.gstatic.com/s/inter/v21/UcC73FwrK3iLTeHuS_nVMrMxCp50SjIa25L7W0Q5n-wU.woff2` |
| `inter-latin.woff2` | latin | 48 260 | `b7d69bafd0704aab5f420a560e89d7d1d9794670d298c0f9c643313cc15fbe38` | `https://fonts.gstatic.com/s/inter/v21/UcC73FwrK3iLTeHuS_nVMrMxCp50SjIa1ZL7W0Q5nw.woff2` |
| `inter.css` | — | — | — | `@font-face` + mặt dự phòng + biến `--font-inter` (import ở `app/layout.tsx`) |
| `OFL.txt` | — | — | — | SIL OFL 1.1 của Inter, nguyên văn từ gói `@fontsource/inter@5.3.0` (`LICENSE`; © The Inter Project Authors, https://github.com/rsms/inter) |

Cả 7 tệp là **tệp biến thiên** (trục `wght` 300–700; Google trả cùng một URL cho mọi weight tĩnh 300/400/500/600/700 — nên CSS cũ có 35 `@font-face`
trỏ 7 tệp). Tổng 218 156 B (< 300 KB đã ước tính).

## Nguồn gốc / xác minh

- Tải ngày 21/12/2026 bằng `curl` với **đúng `User-Agent` của loader Next** (`Chrome/104.0.0.0`, `node_modules/next/dist/compiled/@next/font/dist/google/fetch-resource.js`)
  từ `https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&display=swap` (đúng URL loader cũ dựng cho cấu hình
  `weight: ["300","400","500","600","700"]`, `display: "swap"`).
- Cả 7 sha256 **trùng khớp từng byte** với 7 tệp `.next/static/media/*-s*.woff2` của build có mạng (15/12/2026) — tức đúng tệp CI đã render khớp ảnh chuẩn.
- Lưu ý: UA trình duyệt mới hơn (`Chrome/130`) được Google trả URL **khác** (đuôi `…SUc.woff2`) với nội dung khác vài trăm byte (ví dụ latin 48 368 B so với 48 260 B) — **không** dùng; chỉ tệp theo UA của loader Next khớp build cũ.
- Tên tệp trong thư mục này theo subset (không theo hash) để đọc được; mapping subset ↔ `unicode-range` nằm trong `inter.css` (sao nguyên văn từ CSS Google).

## Vì sao `@font-face` thủ công mà không phải `next/font/local`

Yêu cầu bất biến: **mỗi tệp woff2 chỉ phục vụ đúng `unicode-range` của nó**, trong **một** họ chữ `Inter` — nếu không, cách chọn tệp theo ký tự và việc cắt đoạn chữ
(kerning không đi qua biên tệp) đổi, tức đổi pixel với chữ Việt (latin + vietnamese + latin-ext lẫn trong một dòng).
Loader `next/font/local` (Next 15.5.28) **không** cho `unicode-range` riêng từng `src`: `declarations` áp chung cho mọi tệp của một lời gọi, và
postcss `next-font` gộp mọi `@font-face` của một lời gọi về một tên họ. Hai lối còn lại đều kém:

1. Một lời gọi, 7 `src`, không `unicode-range` ⇒ trình duyệt chỉ dùng mặt khai báo **cuối**; glyph thiếu rơi sang font dự phòng (hỏng chữ Việt).
2. Bảy lời gọi (mỗi lời một họ + một mặt dự phòng `Arial` riêng, phải ghép tay `--font-inter`) ⇒ mặt dự phòng đầu tiên (không `unicode-range`) che các họ sau; phải tắt `adjustFontFallback` và dựng lại tay ⇒ đổi ngữ nghĩa chọn mặt chữ và số đo font chính — rủi ro đổi pixel cao hơn lối thủ công.

Nên dùng CSS thủ công do webpack/Next xử lý (`url(./x.woff2)` ⇒ `/_next/static/media/inter-<subset>.<hash>.woff2`, immutable) với **đúng** nội dung CSS Google trả.
Đây là **chênh lệch so với văn bản gợi ý của `WP-54-arch.md` §4 (2)** (ghi `next/font/local`) — mục tiêu (tự host, build không mạng, 0 pixel) giữ nguyên.

## Khác biệt so với build cũ (đã đối chiếu CSS sinh ra)

| | Cũ (`next/font/google`) | Mới (`inter.css`) | Ảnh hưởng pixel |
|---|---|---|---|
| Tệp woff2 | 7 tệp | 7 tệp **cùng sha256** | Không |
| `unicode-range` từng tệp | như Google | **giống hệt** (đã so chuẩn hoá, 7/7) | Không |
| Số `@font-face` | 35 (5 weight × 7, mỗi weight `font-weight: N`) | 7 (`font-weight: 300 700`) | Không với weight 100–900 nguyên chẵn trăm: 300–700 giống nhau; < 300 ⇒ 300, > 700 ⇒ 700 ở cả hai. Mã nguồn chỉ dùng `--fw-regular/medium/semibold/bold` (400/500/600/700), `600`, `inherit` |
| Mặt dự phòng | `Inter Fallback` = `local("Arial")`, ascent 90.44 %, descent 22.52 %, line-gap 0.00 %, size-adjust 107.12 % | cùng số (viết `0%`) | Không |
| Biến | `.__variable_xxx{--font-inter:"Inter","Inter Fallback"}` gắn `className` lên `<html>` | `html{--font-inter:"Inter","Inter Fallback"}` | Không (cùng phần tử, cùng giá trị; `--font` ở `tokens.css`/`globals.css` đọc `var(--font-inter, "Inter")`) |
| Preload 2 tệp (latin + vietnamese) | Có | Có (`preload-inter.ts`, xem §Preload) | Chỉ thời điểm tải (`swap`); ảnh chuẩn đã chờ font (`e2e/visual/support/manhinh.ts`: chờ `document.fonts`). Cần xác nhận ở CI Linux |

## Preload (`D-593` (2))

`preload-inter.ts` được `app/layout.tsx` gọi mỗi lần render, khai báo preload `inter-latin` + `inter-vietnamese` (`as="font"`,
`type="font/woff2"`, `crossOrigin`) bằng `preload()` của `react-dom`. React phát hint này qua header HTTP `Link`, **không** phải thẻ `<link>`
trong HTML, nên muốn kiểm thì đọc header.

URL lấy bằng `new URL("./inter-*.woff2", import.meta.url)`: cùng asset pipeline với `url()` trong `inter.css`, nên cùng tên băm, không tải bản thứ hai.
Đổi tên hay thêm tệp cần preload ⇒ sửa cả hai chỗ.

Kiểm sau khi nâng Next (21/12/2026, Next 15.5.28): `pnpm build`, `next start`, rồi so header `Link` của `/login` với `url()` trong
`.next/static/css/*.css`. Lần đo đó cả hai là `inter-latin.586e57b3.woff2` và `inter-vietnamese.67d05234.woff2`.

## Chứng minh build không gọi Google (21/12/2026, Windows)

- Cách chặn: `HTTP_PROXY`/`HTTPS_PROXY`/`http_proxy`/`https_proxy` = `http://127.0.0.1:9` (cổng chết; loader Next đọc qua `get-proxy-agent`), `rm -rf .next` trước.
- **Đối chứng đỏ:** `layout.tsx` cũ (`next/font/google`) + cùng cách chặn ⇒ `Failed to compile … Failed to fetch \`Inter\` from Google Fonts` (`connect ECONNREFUSED 127.0.0.1:9`). Cách chặn có tác dụng.
- **Bản mới + cách chặn đó:** biên dịch xong, "Generating static pages (4/4)"; `.next/static/media` có đúng 7 tệp `inter-*.<hash>.woff2` (sha256 như bảng trên);
  `grep fonts.googleapis|fonts.gstatic` trong `.next/static` + `.next/server` ⇒ **0 tệp**.
- Lệnh `pnpm build` trên Windows kết thúc exit 1 ở bước "Collecting build traces" do `EPERM: symlink` khi dựng `.next/standalone` (phiên không có quyền tạo symlink) — **không liên quan font**;
  CI Linux là nơi xác nhận exit 0.

## Tái sinh

```bash
UA="Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/104.0.0.0 Safari/537.36"
curl -A "$UA" "https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&display=swap" -o inter.css.google
# lấy URL gstatic từng subset (chú thích /* latin */ … trong CSS), tải bằng cùng UA, so sha256 với bảng trên.
```

Google có thể đổi nội dung tệp theo thời gian/UA; **đừng** tải lại trừ khi cố ý nâng phiên bản — nâng phiên bản ⇒ ảnh chuẩn đổi ⇒ phải có `D-xx` và cập nhật ảnh chuẩn có duyệt.

## Cách lùi

Riêng preload: `git revert` commit preload (bỏ `preload-inter.ts` và lời gọi trong `layout.tsx`), font vẫn tự host.
Toàn bộ: revert commit preload trước, rồi commit `W54-2c` (`app/layout.tsx` + thư mục này). `layout.tsx` về `Inter` từ `next/font/google` (cần mạng khi build).

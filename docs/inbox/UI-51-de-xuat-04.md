# UI-51 — Đề xuất sửa `04-web-admin-nextjs.md` §1 (cho NGƯỜI)

- **Mã:** `UI-51` · **Hàng:** `U51-1` · **Phiên:** N176 (03/12/2026) · **Người soạn:** vai `arch`
- **Trạng thái:** đề xuất — **chưa sửa** `04`; người quyết ở `U51-n`.

## 1. Chặn ở đâu

`arch` **không** được sửa `docs/nhanh/04-web-admin-nextjs.md` (vùng ghi chỉ `docs/features/**`, `docs/ui/01-kien-truc-ui.md`,
`docs/inbox/**`). Mục cần sửa: **§1 Stack, dòng 11–29** của
[04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md). Việc áp là của **người** ở hàng `U51-n`
([bang-phien-ui-1.md](../agents/bang-phien-ui-1.md) dòng `U51-n`: "sửa `04` §1 theo đề xuất").

## 2. Đã đọc gì

- [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) §1 (dòng 9–29).
- `apps/admin-web/package.json` (dòng 15–40) · `packages/ui/package.json` (dòng 23–72) · `packages/api-client/package.json`.
- `pnpm-lock.yaml`: `rg` các tên `@tanstack/react-query`, `nuqs`, `recharts`, `tiptap`, `dayjs`, `shadcn` → **0** kết quả.
- [01-kien-truc-ui.md](../ui/01-kien-truc-ui.md) §10.3 (SVG thuần, không Recharts), §18 (đo N176), `UI-41-AQ6` (hoãn react-query).

## 3. Chênh lệch đã đo (mỗi dòng: `04` hiện tại → số đo thực tế → dòng thay thế)

| # | `04` §1 (dòng) | `04` đang ghi | Số đo thực tế (`file:dòng`) | Dòng thay thế đề xuất |
|---|---|---|---|---|
| 1 | Data (17) | **TanStack Query v5** + fetch của server | **Không có** `@tanstack/react-query` trong `apps/admin-web/package.json:15-40` hay `packages/ui/package.json:23-72`; dữ liệu qua server fetch/server action | "Dữ liệu: **server fetch + server action**; **chưa dùng** TanStack Query (hoãn — `UI-41-AQ6`)" |
| 2 | URL state (19) | **nuqs** | **Không có** gói/không dùng; state lọc/tab dùng `searchParams` + `<form method="get">` | "URL state: `searchParams` + `<form method="get">`; **chưa dùng** nuqs" |
| 3 | Chart (22) | **Recharts** | **Không có** dependency; tên chỉ xuất hiện ở 2 tệp test: `apps/admin-web/test/ui49-chuyen-dot-2.test.ts`, `apps/admin-web/test/ui50-pos.test.ts`; `01` §10.3 chốt **SVG thuần** | "Chart: **SVG thuần** qua pattern `Chart`; **không** Recharts" |
| 4 | Editor (23) | **Tiptap** | **Không có** gói/không dùng | "Editor: **chưa dùng**; mô tả sản phẩm dùng `textarea`/pattern hiện có" |
| 5 | Ngày/số (21) | **dayjs** + `Intl.NumberFormat('vi-VN')` | **Không có** `dayjs`; hiển thị qua `Intl` ở `packages/ui/src/lib/format.ts` | "Ngày/số: **`Intl`** (`packages/ui/src/lib/format.ts`); **không** dayjs" |
| 6 | Form (18) | RHF + Zod | Có, nhưng ở **`packages/ui`**: `react-hook-form 7.92.0`, `zod 4.6.7`, `@hookform/resolvers 7.0.9` (`packages/ui/package.json:24,34,32`) — **không** ở `apps/admin-web` | "Form: RHF + Zod **trong `packages/ui`** (app nhận qua pattern `Form`)" |
| 7 | Auth (26) | Auth.js v5 (OIDC OpenIddict) | `next-auth 5.0.0-beta.32` — **ghim chính xác**, vẫn là **beta** (`apps/admin-web/package.json:20`) | "Auth: **Auth.js v5** (`next-auth 5.0.0-beta.32`, ghim chính xác) + OpenIddict" |
| 8 | Ghi chú (29) | "không dùng bản beta cho `next`, `auth.js`, `tanstack/query`" | `next-auth` **đang** là beta (dòng trên) ⇒ ghi chú mâu thuẫn thực tế | "**Ngoại lệ `next-auth` beta**: ghim `5.0.0-beta.32` có `D-xx`; `next`/`tanstack-query` không dùng beta" |
| 9 | Phiên bản (13) | Next.js + React 19 | `apps/admin-web`: `next ^15.5.0` (`:19`), `react ^19.0.0` (`:22`); `packages/ui` peer ghim **`next 15.5.28` / `react 19.3.1`** (`:63-65`) | "**Next 15.5.x · React 19.3.x**: `apps/admin-web` khai dải `^`, `packages/ui` peer ghim chính xác — nguồn sự thật là `package.json`" |
| 10 | Component (15) | **shadcn/ui (Radix)** | `radix-ui 1.8.1` (`packages/ui/package.json:30`); **không có** `shadcn` (package/lock); primitive **tự viết** trên token + `cva`/`clsx`/`tailwind-merge` | "Component: **Radix** (`radix-ui 1.8.1`) + primitive tự viết (token + `cva`); **không** CLI shadcn" |
| 11 | Bảng (16) | TanStack Table **v8** | `@tanstack/react-table 9.3.1` (`packages/ui/package.json:25`) — **major 9** | "Bảng: **TanStack Table v9** (`9.3.1`, headless, trong `packages/ui`)" |
| 12 | Test (27, 349) | E2E cho **6 luồng** | Repo có **8** spec `apps/admin-web/e2e/tests/01…08`; `01` §18.4 cũng ghi 8 luồng | "Test: Vitest + Testing Library + Playwright; **E2E 8 luồng** (`01`–`08`)" |

Những dòng **đã khớp**, không đề nghị sửa: Style (Tailwind v4 + CSS vars, `tailwindcss ^4.1.0`), i18n (`next-intl 4.16.2`,
`apps/admin-web/package.json:21`), Icon (`@phosphor-icons/react ^2.1.7`), Type API (`openapi-typescript`/`openapi-fetch`).

## 4. Cần gì — câu **chọn-một** + khuyến nghị

**Q1. Xử lý 6 công nghệ không có trong repo (`react-query`, `nuqs`, `Recharts`, `Tiptap`, `dayjs`, `shadcn`) thế nào?**
- (a) **Sửa `04` §1 theo thực tế** (đánh dấu "chưa dùng" / bỏ) — **KHUYẾN NGHỊ**: 0 bên dùng, 0 bên gọi; cài thêm là tăng bundle
  và bề mặt không người dùng (`UI-41-AQ6`, `01` §10.3).
- (b) Cài gói cho khớp tài liệu — không khuyến nghị (thêm 0 bên gọi, đụng `pnpm-lock.yaml`).

**Q2. `next-auth 5.0.0-beta.32` + ghi chú "không dùng beta" (dòng 29):**
- (a) **Giữ beta đã ghim + sửa ghi chú thành "ngoại lệ `next-auth` beta có `D-xx`"** — **KHUYẾN NGHỊ**: Auth.js v5 chưa có bản
  không-beta; bản đang chạy đã ghim chính xác.
- (b) Hạ về bản không beta — không có bản tương ứng cho v5.

**Q3. Phiên bản `next`/`react` ghi thế nào (dải `^` ở app vs peer ghim ở gói):**
- (a) **Ghi "Next 15.5.x · React 19.3.x" + chú thích app dùng dải, gói dùng peer ghim** — **KHUYẾN NGHỊ**: đúng cả hai `package.json`.
- (b) Ghim cứng cả `apps/admin-web` — cần `D-xx` + đụng lockfile.

## 5. Việc đã làm tiếp trong lúc chờ

- Đã thêm **§18 "Quản trị UI"** vào [01-kien-truc-ui.md](../ui/01-kien-truc-ui.md) (ESLint mức lỗi + thứ tự bật xanh, gỡ `.nh-*`,
  audit, bản vá CI, rủi ro/đường lùi).
- Đã sửa **chỉ** các câu đo là sai/lỗi thời trong `01`: §2 (script `lint` đã có), §4.2 (`transpilePackages` đã bật), §5.3 (ESLint đã
  dựng), §7.3 (xác nhận 27 ảnh route), §9.2 (còn 39 ref `.nh-*` / 19 tệp), §10.1 (`file:dòng` `package.json` + `next-auth` ghim).
- **Không** sửa `04`; **không** đổi code/lockfile. Chờ người áp ở `U51-n`.

# Handover N188 — WP-52 / hàng `U52-b2` (chuỗi `ui-2`, U2 dựng) — XONG

> Phiên `N188` · chuỗi `ui-2` · WP-52 · hàng `U52-b2` (`ds · fe` + `qa` cho guard test) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `7bd290d` · ngày 04/12/2026.
> Kết quả: **9/9 route danh sách < 204 800 B trên Linux** (đo bằng `tools/kiem-ngan-sach-bundle.ps1`),
> **0 gói mới · 0 đổi `pnpm-lock.yaml` · 0 đổi `ci.yml` · 0 đổi `schema.d.ts` · 0 migration · 0 đổi
> `data-testid`/URL/hành vi**. Ảnh Linux: **0 lệch do mã** (chứng minh bằng đối chứng mã cũ/mới — §1.5).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline phiên | build **0 error / 9 warning** (7 m 06 s) · unit **2 691/2 691** · link **PASS** (519 tệp · 1 554 link · 3 332 backtick · 0 chết) · hooks **49/49** · admin-web **162/162** · ui **893/893** (lượt đầu) · lint **0 error / 1 warning cũ** · typecheck **0** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `pnpm test` · `pnpm --filter @ecommerce/ui test` · `pnpm lint` · `pnpm -r --if-present typecheck` |
| Điều kiện vào | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` **exit 0** (07 ghi "Không có tài liệu feature") | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` |
| **Đòn (A)** `ds` — `exports` con + 79 `index.ts` | `packages/ui/package.json`: `"./primitives/*"`, `"./patterns/*"`, `"./lib/*"` + 7 entry tường minh; **giữ nguyên** `"."`, `./tokens.css`, `./theme.css`, `sideEffects`; 36 `index.ts` primitives + 43 patterns | `git diff 7bd290d -- packages/ui/package.json`; `node -e "…sideEffects"` = `["**/*.css"]` |
| **Đòn (B)** `ds` — Radix subpath | **21** tệp `import * as RadixX from "radix-ui/<primitive>"`; `grep 'from "radix-ui"' packages/ui/src` = **0**; `grep -rln 'from "radix-ui/'` = **21** | `grep -rn` (đo lại bởi ORCH) |
| **Đòn (A)** `fe` — app import | **96/96** dòng `from "@ecommerce/ui"` → entry con; `grep 'from "@ecommerce/ui"' apps/admin-web` = **0**; mọi specifier khớp `@ecommerce/ui/(primitives|patterns|lib)/…`; `lib/format.ts`→`lib/format`, `lib/theme.ts`→`lib/theme` (DOCREV P1) | `grep -rn` + `grep -rno` |
| ESLint barrier | app: `regex ^@ecommerce/ui$` mức **error** (không khớp entry con); gói: `regex ^radix-ui$` mức **error**; `pnpm lint` exit 0 | `apps/admin-web/eslint.config.mjs`, `packages/ui/eslint.config.mjs` |
| **Đòn (D)** `ds` — lazy `Dialog` (BR-07, `D-412` ①(2)) | `CommandPalette.tsx` giữ **eager** listener `Ctrl/Cmd+K` + props + `handleSelect`; `CommandPaletteDialog.tsx` nạp bằng `React.lazy` (Dialog Radix + body `cmdk`); giữ dialog mount sau lần mở đầu để Radix trả focus; `vitest src/patterns/CommandPalette` **11/11** ×3 lượt | `packages/ui/src/patterns/CommandPalette/**` |
| `qa` — guard BR-24 | `test/ui50-pos.test.ts` +3 dòng: chấp nhận entry con **cùng gói** `@ecommerce/ui/*`, vẫn chặn gói khác; NC `@ecommerce/ui-other/x` ⇒ đỏ; **162/162** | `pnpm --filter @ecommerce/admin-web test` |
| **Bundle Linux (A+B, commit `410e672`)** | 183 388 · **199 159** · 185 260 · 183 722 · 188 389 · 185 009 · 187 369 · 172 733 · 184 670 B — **9/9 < 204 800** | `docker exec u52-sinh-anh … pwsh -File tools/kiem-ngan-sach-bundle.ps1` → `artifacts/agents/n188/bundle-ab.log` |
| **Bundle Linux (sau lazy Dialog, `b89821d`)** | 183 866 · **200 006** · 185 738 · 184 200 · 188 867 · 185 487 · 187 847 · 173 211 · 185 148 B — **9/9 < 204 800**; `inventory/bill` sát ngưỡng (còn **4 794 B**) | cùng lệnh → `artifacts/agents/n188/bundle-b2.log` |
| Test trên Linux (thẩm quyền) | ui **893/893** · admin-web **162/162** · build Next **exit 0** · storybook **exit 0** | `docker exec u52-sinh-anh … pnpm --filter @ecommerce/ui test` → `artifacts/agents/n188/ui-test.log`; `pnpm build` |
| Cổng FE còn lại | `pnpm gen:api` **0 diff** `schema.d.ts` · i18n **vi 1 661 = en 1 661** (6 namespace) · contrast sáng **14/14** + tối **28/28** · storybook Windows + Linux **exit 0** | `pnpm gen:api` · `check:i18n` · `pnpm --filter @ecommerce/ui run contrast` · `build-storybook` |
| `kiem-tat-ca.ps1` (Windows) | bước **1–14 XANH** (unit 2 691 · integration 171 · mermaid 214/0 · typecheck · **Vitest pass** · lint · contrast · storybook · i18n · gen:api · DB 25/25); bước **15: 62/63** — `Y1` đỏ do **2 launcher cục bộ gitignored** (`ecommerce-run-chung.ps1`, `ecommerce-start.ps1`), tiền lệ `D-339`; **không phải** thay đổi của phiên | `pwsh -File tools/kiem-tat-ca.ps1` → `artifacts/agents/n188-kiem-tat-ca.log` |
| `kiem-tat-ca.ps1` trong container | bước build/unit XANH; **integration 171 đỏ** `ResourceReaperException: Initialization has been cancelled` (Testcontainers lồng Docker) ⇒ môi trường, không do mã | `docker exec u52-sinh-anh … pwsh -File tools/kiem-tat-ca.ps1` → `artifacts/agents/n188/kiem-tat-ca.log` |
| p95 DataTable | **15,8 ms** (warm 3, 20 lượt) < 16,7 ms — ghi trong log visual route | `[UI-50 BR-10]` trong `artifacts/agents/n188/kiem-route.log` |
| Phạm vi git | **0** `.cs` · **0** migration · **0** đổi `pnpm-lock.yaml`/`ci.yml`/`schema.d.ts`/`e2e/**`/`message`; 2 commit mã | `git diff --stat 7bd290d` |

### 1.5. Ảnh Linux — 0 lệch do mã (đối chứng)

Lượt route trên **DB mới tạo lại** (`ChuanBi` DROP/CREATE `ecommerce_u52`): **80 passed / 12 failed**
(ratio 0,09–0,11). Nguyên nhân là **dữ liệu DB**, không phải pixel của mã:

- DB lúc chạy: `CatProducts` = **0**, `RptFactInventorySnapshots` = **0** (rồi 0→5 trong lượt) — ảnh chuẩn
  N183/N184 được sinh trên DB **có dữ liệu** (bảng có dòng, KPI có ảnh tồn kho). Dòng gợi ý
  "chưa chụp ảnh tồn" (`emptyHints`) và `tbody` rỗng làm nội dung dịch **32 px** so ảnh chuẩn.
- **Đối chứng mã cũ** (cùng DB, cùng container): build `7bd290d` rồi chạy lại 2 route đại diện →
  `#3 dashboard` **pass**, `#4 product/item` **fail đúng 129 678 px** — trùng khít mã mới
  (`b89821d`: `#3` pass, `#4` fail **129 678 px**). ⇒ **0 pixel do thay đổi U52-b2**.
- Log: `artifacts/agents/n188/old-route.log` + `new-route2.log`; ảnh actual/expected/diff ở
  `artifacts/agents/n188-visual/`.
- **Không** `--update` ảnh, **không** đổi `maxDiffPixelRatio`; `git status __screenshots__/` chưa có ảnh đổi.

## 2. Chưa xong / cắt giữa

- **Không có việc dở** của mã: cây làm việc sạch sau commit (chỉ còn `docs/**` + `agents/state/**` của phiên).
- **Ảnh route 92/92 chưa đạt trong phiên này** vì DB mới tạo lại thiếu dữ liệu nền (mục §1.5). Đây là
  việc của **`U52-b3`** (U3 kiểm): phải chạy so ảnh trên DB **khớp dữ liệu ảnh chuẩn** hoặc seed sản phẩm
  trước các ca tĩnh; **không** re-baseline (`D-361`), **không** `--update`.
- Story 207 ảnh (cổng tay `D-405` ②) **chưa chạy** trong phiên này — thuộc `U52-b3`/`U52-4`.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`, không chạm schema. Không cần `pg_dump`.

## 4. Quyết định mới

**Không có `D-xx` mới.** Áp đúng `D-412` (①(1) không analyzer; ①(2) lazy `Dialog`; ①(5) luật `B1–B5`).
- `D-412` ①(3) chỉ **cho phép thử** lazy `ColumnChooser`; sau khi đo (A)+(B) đã **9/9 đạt**, nên
  **không** thử — tránh rủi ro ảnh, không cần nới gì. Lazy `Select` (templates) cũng **không** áp.
- Checker: `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-412` vẫn **DAT** (không đổi).

## 5. Nợ / rủi ro

1. **Ảnh chuẩn phụ thuộc dữ liệu DB** — nguyên nhân 12/92 ca route đỏ ở §1.5. Chủ: `qa` (`U52-b3`).
   Cách xử: chạy visual trên DB có dữ liệu nền như N183/N184, hoặc seed sản phẩm/ảnh tồn trước `01-tinh`;
   **không** `--update`, **không** đổi ngưỡng (`D-361`, `D-410` ⑥(3)(4)).
2. **`inventory/bill` 200 006 B** (còn 4 794 B dưới ngưỡng). CI Linux `U52-b3` phải xác nhận; lệch > 4,8 KB
   ⇒ `PH blocked` + trình người ngoại lệ có thời hạn (`D-412` ①(4), BR-11). Chủ: `qa`/`rev`.
3. **Windows: 2 ca `DanhSach.test.tsx` 1000Rows timeout 5 s** khi máy tải (891/893). Đối chứng: stash
   `packages/ui` về `HEAD` (mã cũ) **vẫn đỏ y hệt**; Linux **893/893**. Chủ: môi trường/CI — **không**
   nới timeout, không sửa test.
4. **`pnpm build` trên Windows exit 1** `EPERM .next/standalone` (`D-335`); Linux exit 0. Chủ: môi trường.
5. **Bước 15 `kiem-tat-ca` (Y1)** đỏ do 2 launcher cục bộ gitignored của người (`D-339`). Không đụng.
6. **Container `u52-sinh-anh` thiếu `WORKDIR /work` và `pwsh`** — phiên này đã `mkdir -p /work /work/.logs`,
   giải nén `git archive`, và cài PowerShell 7.4.6 vào `/opt/pwsh` (chỉ trong container, **không** sửa image).
   `U52-b3`/`U52-4` cần lặp lại (hoặc `ops` sửa Dockerfile + rebuild image) trước `prepare`.
7. **Vùng dữ liệu test**: `ecommerce_u52` hiện `CatProducts=0`, `OrdOrders=5`, `InvStockDocuments=10`,
   `RptFactInventorySnapshots=5` — DB của lượt kiểm, không phải DB dev.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-52 hàng `U52-b2` → mở hàng `U52-b3`** (chuỗi `ui-2`, WP-52, bước U3 kiểm).

- Mở `U52-b3` (`qa · rev`): đo lại `kiem-ngan-sach-bundle.ps1` trong container Linux (9/9 < 204 800 B),
  so ảnh route + story **0 lệch**, E2E 8/8, review PASS P1=0.
- **Trước khi so ảnh**: chuẩn bị DB có dữ liệu nền khớp ảnh chuẩn (mục §5.1) — nếu không, 12 ca đỏ lại và
  không phải lỗi mã. Đối chứng cũ/mới đã có ở §1.5.
- Nếu sau mọi đòn vẫn > 200 KiB ⇒ `PH blocked` + câu ngoại lệ cho người (`D-412` ①(4)); hiện **chưa** vậy.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `7bd290d`.
- Commit của phiên: **`410e672`** (`feat(ui): N188 - WP-52 U52-b2 entry con exports + radix subpaths + app imports`)
  và **`b89821d`** (`feat(ui): N188 - WP-52 U52-b2 lazy CommandPalette Dialog (BR-07, D-412)`) + commit đóng phiên
  (handover + `07` §13 + state) nằm trên cùng.
- **Đã push** `410e672`; `b89821d` + commit đóng phiên push cùng lúc đóng phiên.
- **Chưa** đưa vào `tich-hop/ui` (G6 chưa xanh — `U52-4`). **Chưa** có PR (PR gộp mở ở `U52-n2`, `D-407`).

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `ds` (A+B) | 1 | 0 | 79 `index.ts`, 21 Radix subpath, exports + eslint; 0 tệp ngoài vùng; test 893/893 |
| `fe` (A app) | 1 | 0 | 96 import → entry con + eslint app; typecheck/lint 0; 1 test guard cũ (giao `qa`) |
| `qa` (guard) | 1 | 0 | `ui50-pos.test.ts` +3 dòng; 162/162; NC lookalike đỏ |
| `ds` (lazy Dialog) | 1 | 0 | 2 tệp CommandPalette; 11/11 ca; typecheck/lint 0 |
| **ORCH** | — | **0** | baseline, container Linux (prepare/đo bundle/visual/đối chứng cũ-mới), cổng Windows, handover, commit/push |

# Handover phiên N155 — `U47-2` (WP-47, chuỗi `ui-1`): U2 DỰNG XONG — shell 7 thành phần lên `@ecommerce/ui` + nối app + `<Can>` 7 chỗ; cổng đầy đủ xanh trên worktree sạch

- **Hàng:** `U47-2` (loai `ui`, bước **U2 dựng**, vai `fe`, thực thi bởi `ds` cho `packages/ui` + `fe` cho `apps/admin-web`) · **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N155`.
- **Nguồn:** `docs/ui/07-shell-thi-diem.md` (§1.2, §3, §4, §5.1, §6, §7 — đã `DOC-OK` N154) · `docs/ui/01-kien-truc-ui.md` §13.3/§15 · `D-327` · `D-329` · `D-344` · `D-346` · **`D-365`** (N154) · `.claude/skills/ui-pipeline/SKILL.md` §2.
- **Tiền đề:** `U47-1` (`N154`) xong, đẩy `tich-hop/ui` tới `d944f22`. Phiên này chỉ U2 của WP-47; không làm lại `07`/§15.

## 1. Đã xong

### 1.1 Baseline mở phiên (N155, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git status --short` · `git branch --show-current` | — | sạch (trừ `docs/**`) · `feat/ui-wp47-thi-diem`, tip `33d70f3` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **running/healthy** |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error / 9 warning** (162 s) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** pass |
| `pnpm --filter @ecommerce/ui test` (baseline) | 0 | **84 tệp / 749 ca** |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **6 tệp / 60 ca** |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-47` | 0 | **XANH** (`07`: "Không có tài liệu feature") |

### 1.2 `packages/ui` — 7 thành phần shell + `DropdownMenu` additive (Batch A–C2)
| Thành phần | Tệp | Đặc tả |
|---|---|---|
| `AppShell` (server-safe, skip-link `#main`, `<main>` `p-5`) | `patterns/AppShell/**` | §3.1/§3.8/§6.1 |
| `Can` (`PermissionGate`, fail-closed, Set/array) | `patterns/PermissionGate/**` | §3.7/§6.7/BR-09 |
| `DropdownMenu` + radio-group + custom (additive, giữ API cũ) | `primitives/DropdownMenu/**` | §1.2/§6.3/§6.5 |
| `Topbar` 52px (brand · switcher · search+`Kbd` · user menu) | `patterns/Topbar/**` | §3.2/§6.2 |
| `BusinessSwitcher` (1 DN nhãn tĩnh; nhiều DN radio-group) | `patterns/BusinessSwitcher/**` | §3.3/§6.3 |
| `UserMenu` (mật độ thật · theme disabled · logoutSlot) | `patterns/UserMenu/**` | §3.5/§6.5 |
| `Sidebar` 2 cấp (Accordion, 256/64, tooltip, storage, `renderLink`) | `patterns/Sidebar/**` | §3.6/§6.6/BR-07 |
| `CommandPalette` (Dialog + `cmdk`, hotkey eager, **thân lazy**) | `patterns/CommandPalette/**` | §3.4/§6.4/BR-05/BR-16 |

- Export ở `packages/ui/src/index.ts`; `CommandPaletteBody` **không** export (giữ tách chunk — `D-361`).
- Bất biến đo được: **0** import `next-intl/next/*/@//api-client` trong `patterns/**`; **0** hex/rgb trong patterns shell; **0** chuỗi `vi` trong mã (chỉ comment/story/test); mỗi thành phần có story (sáng/tối/compact) + test Vitest + **jest-axe 0** cả 2 theme.

### 1.3 `apps/admin-web` — nối shell mới (Batch D1–D2)
- `app/[business]/layout.tsx`: giữ `force-dynamic` + guard `auth()`→`/login` + `getGrantedPermissions(MENU_PERMISSIONS)` + lọc `MENU`/ẩn nhóm rỗng; thêm `getThemeState()` (density thật) → `<ShellChrome>`.
- `components/shell/ShellChrome.tsx` (client): compose `AppShell/Topbar/BusinessSwitcher/UserMenu/Sidebar/CommandPalette`; app cấp `MENU` đã lọc, `next/link` `renderLink`, active theo `usePathname` (dashboard `href:""` chỉ active khi trùng path), palette điều hướng `router.push`, slot server action (`signOutAction`, `setDensityAction`).
- `components/shell/icons.tsx` (Phosphor 20px theo `labelKey`); `lib/auth-actions.ts` (`signOutAction` → `/login`).
- Xoá `components/shell/{Sidebar,Topbar}.tsx` cũ (chỉ layout cũ import); **giữ** `ThemeDensityControls.tsx` (`D-346`).
- `messages/vi.json` + `en.json`: thêm khoá `shell.*` theo §5.1 (vi giữ nguyên văn chuỗi cũ); **parity vi 99 = en 99**.
- **BR-09 / 7 chỗ P-14**: `promotion/{page,new,[id]}` + `notifications/{templates,templates/new,templates/[id],batches}` dùng `<Can>` từ `@ecommerce/ui`, giữ nguyên câu fallback; mỗi tệp vẫn gọi `getGrantedPermissions` một lần; server vẫn kiểm quyền. Đo: `grep -rn '<Can' promotion notifications | wc -l` = **7**; idiom ternary fallback cũ = **0**.

### 1.4 Cổng đóng phiên (ORCH tự đo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui lint` | 0 | `eslint src --max-warnings=0` |
| `pnpm --filter @ecommerce/ui typecheck` | 0 | `tsc --noEmit` |
| `pnpm --filter @ecommerce/ui test` | 0 | **91 tệp / 803 ca** (baseline 84/749 ⇒ **+54 ca**, không giảm) |
| `pnpm --filter @ecommerce/admin-web lint` | 0 | 0 error / **12 warning có sẵn** (không tăng) |
| `pnpm --filter @ecommerce/admin-web typecheck` | 0 | `tsc --noEmit` |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **6 tệp / 60 ca** (không giảm) |
| `pnpm --filter @ecommerce/admin-web run check:i18n` | 0 | **vi 99 = en 99** (6 namespace) |
| `node packages/ui/scripts/check-contrast.mjs` | 0 | **tối 28/28 AA · sáng 14/14 AA** (3 WARN sáng là nợ E1–E5 `D-344`, không làm đỏ) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | `Storybook build completed successfully` |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 82/82 path, **0 drift** |
| `dotnet build eCommerce.slnx` | 0 | **0 error / 9 warning** |
| `dotnet test test/eCommerce.Tests` | 0 | **2691/2691** pass |
| `pwsh -File tools/kiem-tat-ca.ps1` (**worktree sạch** ngoài repo @ `a95f18c`) | **0** | **15/15 bước ĐẠT · "TẤT CẢ PHÉP KIỂM ĐẠT (407.5 s)"** |

- `kiem-tat-ca.ps1` trên **checkout chính** đỏ **chỉ** ở bước 15/Y1 do 3 launcher gitignored (`ecommerce-{run-chung,start}.ps1`, `D-339`) — đúng cảnh báo ký ức chuỗi `ui-1`; đo lại trên worktree sạch (`core.autocrlf=true` làm `ngan-sach-bundle-baseline.ps1` ra CRLF ⇒ 1 ca `TiemVaoTep` B2 lệch neo; chuẩn hoá tệp đó về LF trong worktree ⇒ bước 15 **63/63**) đạt exit 0. Worktree đã dọn.
- `pnpm --filter @ecommerce/admin-web build` (Next): compile + lint + page data + static gen 4/4 **qua**; đỏ ở bước copy `output: "standalone"` do **EPERM symlink** — giới hạn môi trường Windows (lớp `D-335`), **không do mã**; CI Linux là nơi fail-closed.

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U47-2` đạt DoD U2.** Các mục dưới là **nợ có chủ**, không phải việc dở:
- **2 P2 doc-only của `07`** (lệnh kiểm BR-11 giới hạn đúng 6 tệp; BR-12 dùng `origin/tich-hop/ui`) — chủ `ux`, vá **trước `U47-4`** (testplan), không chặn `U47-3`.
- **`pnpm build` EPERM `.next/standalone`** (Windows `D-335`): CI Linux xác nhận; không đổi cấu hình build để "lách".
- Không có tệp dở trong cây; `git status` sạch ngoài `agents/state/**` + `docs/agents/**` (ORCH).

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB. Không cần `pg_dump` (`K-01`).

## 4. Quyết định mới

- **Không có `D-xx` mới.** Phiên dựa trên `D-365` (N154, TẠM CHỐT M2) + `D-327`/`D-329`/`D-344`/`D-346`/`D-347`/`D-361`.
- Ghi chú thực thi (không phải quyết định): tệp 3 (`promotion/[id]`) & 6 (`notifications/templates/[id]`) không có ternary fallback inline — bọc con bằng `<Can>` với `fallback` = nhánh quyền-false để giữ 0 đổi hiển thị (rev xác nhận ở `U47-4`, không cần người).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | 2 P2 + 3 P3 doc-only của `07` (BR-11/BR-12/tiêu đề §5.1) | `ux` | Vá trước `U47-4` (testplan); không chặn `U47-3` |
| 2 | `pnpm build` EPERM `.next/standalone` (Windows `D-335`) | người/CI | CI Linux fail-closed; không nới cấu hình |
| 3 | `D-365` còn **TẠM CHỐT** — cần người duyệt lại trước release | người | `docs/agents/hang-doi-xem-lai.md`, `reviewBefore=release` |
| 4 | Ảnh chuẩn `#8` gắn dữ liệu DB dev (CI DB trống có thể đỏ) | `U42-4`/`U51-4` | F-03; mask `thead` đã áp (`D-364`); không nới `0.001`/bỏ ca |
| 5 | P2 a11y theme tối `Progress`/drag-over (< 3:1) | `ds`/`ux` | Đổi token cần `D-xx` |
| 6 | Shell mới đổi khung **26 route `/{business}/**`** (topbar full-width + sidebar dưới) | `U47-4`/`U47-5` | Theo `D-365` Q6 (a); thân 6 màn mục tiêu 0 px + ngoại lệ §7.2; QA so ảnh ở `U47-4` |
| 7 | Sidebar/Accordion nhóm chưa có test **E2E** thật (mới Vitest) | `U47-4` | QA/a11y chạy route thật |
| 8 | `_` tồn: `shell.search.aria` / `shell.commandPalette.group.display` đã thêm nhưng v1 chưa dùng | `U47-3`/sau | Không phải thiếu sót (parity giữ) |

**Chờ người** (gom một lần — kế thừa N150–N154 + 1 câu mới; **không** câu nào chặn `U47-3`):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Agent không merge `main`; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **`D-365` (8 ruling WP-47)** — duyệt lại trước release? | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán sau `/chay-phien-code chuoi=ui-1` ở phiên kế |
| 3 | **BusinessSwitcher nhiều DN** mở endpoint danh sách DN ở WP sau? | **Hoãn** tới khi có yêu cầu đa DN thật (0 đổi API ở WP-47) | `D-365` Q2 | Phiên kế / `D-xx` nếu cần |
| 4 | **`pnpm build` EPERM Windows** (`D-335`) — chấp nhận chờ CI Linux? | **Chấp nhận**; CI Linux fail-closed là nguồn sự thật | Không lách cấu hình | Dán ở phiên kế |
| 5 | P2 theme tối `Progress`/drag-over: sửa token ngay hay để `ds`/`ux` cùng WP sau? | **`ds`/`ux` quyết cùng WP-47** (`U47-4`) | Đã ghi nợ #5 | Phiên kế / `D-xx` nếu đổi |
| 6 | **Định dạng tiền `vi`**: giữ dấu chấm (`D-347`) hay đổi dấu phẩy như Nhanh? | **Giữ dấu chấm** (0 pixel) | `MoneyInput` theo `D-347` | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U47-2` (WP-47) → mở `U47-3` (WP-47).**

- `U47-3` là hàng **`ui`**, bước **U2 dựng** (vai `fe`): chuyển **6 màn kho** sang pattern đã có — `inventory/bill`, `bill/new`, `bill/[id]` (giữ `.nh-table` tĩnh ở `bill/print`), `product/inventory`, `report/inventory`; chuỗi qua `next-intl`; **0 đổi API/hành vi**, giữ `data-testid`/URL/tham số (`07` §3.9, BR-11/BR-12).
- Điều kiện vào: probe Code WP-47 **XANH** (đã XANH). `ux` vá **2 P2 doc-only** (`07` BR-11/BR-12) trước `U47-4`.
- Không nới `D-361`; **0 gói mới**; không sửa shell 7 thành phần thêm (việc `U47-4` kiểm).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp47-thi-diem` — tip `a95f18c` (sau commit handover sẽ tăng). Chuỗi commit: `ce6c0cf` (A: AppShell/Can/DropdownMenu) · `ea776fd` (B: Topbar/BusinessSwitcher/UserMenu) · `e493158` (C1: Sidebar) · `fb00565` (C2: CommandPalette) · `22aef11` (D1: nối app) · `a95f18c` (D2: `<Can>` 7 chỗ).
- **Đã push** `origin/feat/ui-wp47-thi-diem`. **Không** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U47-5` khi G6 xanh); **không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main`.
- Diff phiên: **47 tệp, +4643/−203** (chủ yếu `packages/ui/src/patterns/{AppShell,Topbar,BusinessSwitcher,UserMenu,Sidebar,CommandPalette,PermissionGate}/**` + `primitives/DropdownMenu/**`; `apps/admin-web/{app/[business]/layout.tsx,components/shell/{ShellChrome,icons}.tsx,lib/auth-actions.ts,messages/*.json, 7 page P-14}`); + `agents/state/phien-ui-1.json`, `docs/agents/bang-phien-ui-1.md`.

---

**Hàng rào agent** (phiên `N155`): `ds` 4 lượt (A 48 tool · B chạm trần 70 turn nhưng tệp đủ · C1 54 tool · C2 56 tool) · `fe` 2 lượt (D1 46 tool · D2 61 tool). Cảnh báo hook "thiếu khối JSON cuối" cho `ds`/`fe` là **dương tính giả** (JSON nằm trong handback). ORCH tự chạy lại toàn bộ cổng, không tin số vai báo.

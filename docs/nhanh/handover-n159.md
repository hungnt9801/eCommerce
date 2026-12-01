# Handover phiên N159 — `U47-4` (WP-47, chuỗi `ui-1`): U3 kiểm XONG — testplan 22/22 BR · E2E 8/8 · visual 59/59 · axe route `label-in-name` 26→0 · a11y/rev **PASS P1=0** · `kiem-tat-ca` **15/15**

- **Hàng:** `U47-4` (loai `ui`, bước **U3 kiểm**, vai `qa` · `a11y` · `rev` · `ux`) · **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N159`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U47-4` · `docs/ui/07-shell-thi-diem.md` (22 BR) · `.claude/skills/ui-pipeline/SKILL.md` §3 · `D-327`, `D-344`, `D-346`, `D-361`, `D-365`–`D-369`.
- **Tiền đề:** `U47-3` (`N158`) đóng U2 DoD; mã shell + 6 màn kho đã xong từ `U47-2`/`U47-3`. Phiên này **kiểm** + sửa **test/aria** (0 đổi hành vi nghiệp vụ).

## 1. Đã xong

### 1.1 Baseline mở phiên (N159, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · `feat/ui-wp47-thi-diem`, tip `602cf64` (= `origin`) |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up 2 days (healthy)** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-47` | 0 | **XANH** — WP không có mã tài liệu feature |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (có sẵn) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 427 tệp `.md` · 1273 link · 2665 backtick · **0 chết** |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

### 1.2 `ux` — vá đặc tả + đánh giá thí điểm
- Vá `docs/ui/07-shell-thi-diem.md`: **§3.9 hàng 2** `FormField` thay `Form`+`FormItem` (`D-366`); **BR-11** lệnh `rg` giới hạn đúng 6 tệp thí điểm (kết quả đo chỉ còn `inventory/bill/print/page.tsx`); **BR-12** `BASE=origin/tich-hop/ui` + ngoại lệ `D-367`/`D-368`/`D-369` (đúng **6 site** `level: 1`); **§4.6** ghi chú `ProductPicker`; **§7.1/§7.4** `en-03-dashboard` (bản `en` cùng route); **§8** điền **đánh giá thí điểm** (cổng, a11y, rev, độ giống Nhanh, nợ, API pattern trước `WP-48`, kết luận).
- `kiem-link` sau vá **PASS**.

### 1.3 `decider` — 2 quyết định (P1 trùng heading)
- `pwsh -File tools/e2e.ps1` vòng đầu **8/8 đỏ** ở `dangNhap`: `getByRole("heading",{name:"Tổng quan"})` khớp **substring** 2 heading — `<h1>` Dashboard + `<h3>` nhãn nhóm Sidebar (`Sidebar.tsx:324`, `Accordion` BR-35).
- **`D-368`** (DEC): sửa **test-support** `e2e/support/ui.ts:21` thêm `level: 1` (chặt hơn, 0 đổi sản phẩm) + ngoại lệ hẹp BR-12.
- **`D-369`** (DEC): mở rộng đúng **5 site test-only** cùng lớp — `01-dang-nhap.spec.ts:28`, `01-tinh.spec.ts:39,137,182`, `04-i18n.spec.ts:152` — mỗi site chỉ thêm `level: 1`; BR-12 liệt kê đủ **6 site**.

### 1.4 `qa` — testplan + E2E/visual + negative control
| Việc | Số đo / tệp |
|---|---|
| Testplan 22 BR | `docs/tests/UI-47-testplan.md` (mới) — phủ **BR-01…BR-22**; `check-agent-artifact -Kind testplan` exit 1 **chỉ `D-334`** (SRS heading `## §1.`), ORCH kiểm tay **22/22** |
| E2E `D-367` | `03-nhap-kho.spec.ts`: mở `Combobox` trigger → `getByPlaceholder` trong popover → `getByRole("option")`; `pwsh -File tools/e2e.ps1` = **8/8 · exit 0** (~1,1 m) |
| Visual route | `playwright.visual.config.ts` **59/59**; **27 baseline** = đúng 26 route §7.1 + `en-03-dashboard`; thân `<main>` **0 px** (best `dx=dy=0`, `#11` in `main>32`=0); vòng 2 sau vá **0 PNG đổi** |
| Seed mới | `05-hep.spec.ts` (BR-17 màn hẹp: 12/12 `scrollWidth==clientWidth` @768/1024/1280) · `specs-story/axe-shell.spec.ts` (A-05: 7 story shell × light/dark/compact) · `apps/admin-web/test/ui47-shell.test.ts` (3 ca tĩnh) |
| Negative control | **NC-UI47-1/2** chạy thật **`exit 1` (đỏ) → khôi phục → `exit 0` (xanh)**; mã sản phẩm đã khôi phục sạch |
| Unit | `@ecommerce/ui` **804/804** (803 → +1), shell pattern **50/50**; `admin-web` **63/63** (60 → +3); i18n **509=509** |

### 1.5 `a11y` — 2 vòng
| Vòng | Kết quả | Bằng chứng |
|---|---|---|
| 1 | **CHANGES · P1 = 1** | `label-content-name-mismatch` serious **2 node × 26 route** — nút tìm kiếm Topbar (aria-label "Tìm kiếm…" thiếu "Ctrl K") + trigger UserMenu (aria-label "Menu người dùng" thiếu tên hiển thị); **mới do shell `U47-2`** (UI-41 nền = 0 route) |
| 2 | **PASS · P1 = 0** | `UI-47-a11y.md`; checker `-Kind review` **exit 0**; route LC-N-M serious **26 → 0**; story shell light/dark/compact **6/7 pattern = 0** serious/critical; `BusinessSwitcher(--multi)` 1 serious = `aria-hidden-focus` **nợ có sẵn** (khớp UI-44 A-09, Radix modal; 1 DN chưa dùng) |

### 1.6 `ds` — vá P1 A-01 (aria-only, 0 pixel)
- `Topbar.tsx`: `aria-label` = nhãn + hotkey render ("Tìm kiếm… Ctrl + K"); giữ `aria-keyshortcuts`.
- `UserMenu.tsx`: `aria-label` = `labels.aria: <name>`; initials chuyển sang `data-initials` + `.ui-user-menu__avatar::before` để không dính vào visible text (WCAG 2.5.3).
- Test cập nhật đúng thiết kế mới (`Topbar.test`, `UserMenu.test`) + 1 ca fallback. **Pixel sha256 trước/sau trùng** (Sáng/Tối/Compact); `UserMenu.css` +8 dòng là CSS bắt buộc (không đổi token/màu/cỡ).

### 1.7 `rev` — review WP-47
- `docs/reviews/UI-47-review.md` — **VERDICT: PASS · P1 = 0** · checker **exit 0**.
- **D1–D8 ĐẠT** (D8 env-skip `D-335`, CI Linux fail-closed); **0** hex/rgb; **0** gói mới; `schema.d.ts` **0** diff; token không rò client.
- P2 (4) đều là nợ a11y có sẵn có chủ; P3 (5) gồm testplan delta đã sửa (R-5), phạm vi `D-369`/R-6 đã ghi ở BR-12, diff lớn (đúng WP-47), `OAUTH_CLIENT_SECRET` fallback có sẵn ngoài diff, `bill/new` nhánh lỗi E2E chưa phủ.

### 1.8 Cổng máy — ORCH tự chạy lại
| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact -Kind review` (UI-47-review + UI-47-a11y) | 0 | cả hai **DAT · PASS · P1=0** |
| `check-agent-artifact -Kind testplan` (SRS `docs/ui/07-shell-thi-diem.md`) | 1 | **chỉ `D-334`** (SRS heading `## §1.`); ORCH kiểm tay **22/22 BR** |
| `check-agent-artifact -Kind decision` | 0 | **DAT** (127 dòng; `-Id D-368`/`D-369` DAT) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 430 tệp · 1274 link · 2675 backtick · 0 chết |
| **`pwsh -File tools/kiem-tat-ca.ps1`** (worktree sạch `a83abc7`) | **0** | **15/15 · 536,8 s** (build 113,5 · unit 33 · integration 44,8 · mermaid 14,3 · FE typecheck+Vitest 27,4 · lint 24,9 · contrast 0,2 · Storybook 19,3 · i18n 0,7 · bundle 0,8 · gen:api 3,6 · DB 25/25 23,2 · test-cong 63/63 228,6) |

> **Lượt 1 của cổng đỏ do môi trường:** integration `Nfr001AddressP95Tests` p95 < 100 ms fail (máy đang tải); chạy riêng test đó **pass**, lượt 2 cổng **15/15**. WP-47 **0 `.cs`** ⇒ không do thay đổi mã.

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U47-4` đạt DoD U3.** Các mục dưới là **nợ có chủ**, không phải việc dở:
- P2 a11y: color-contrast 24 viol/946 node (`inventory/bill`+`product/inventory`, nợ token UI-41); scrollable-region-focusable 2 (DataTable); critical `label` 2 viol/110 node (settings/staff + pos/bill, **ngoài 6 màn**); `aria-hidden-focus` `BusinessSwitcher --multi` (nợ Radix UI-44 A-09).
- P3: `bill/new` nhánh lỗi tải kho chưa phủ E2E; `axe-shell.spec.ts` chỉ lưu số (nên lưu `nodeTargets` để xác nhận 1:1); Drawer <1024 (Q4) **chưa dựng** — 768 px không tràn nên không phải lỗi a11y hiện tại.
- `D-334`: checker testplan không đọc `## §1.` (nợ người sửa regex).
- `D-335`: `pnpm build` admin-web EPERM `.next/standalone` trên Windows; bundle checker bỏ qua đo, CI Linux fail-closed.
- `D-339`: `kiem-tat-ca` trên checkout chính vẫn có thể đỏ `Y1` do launcher gitignored của người ⇒ đo trên worktree sạch.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 đổi schema DB, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-368`** (TẠM CHỐT DEC, uỷ quyền `D-327` ⑥ / M2): E2E `dangNhap` trùng 2 heading "Tổng quan" ⇒ `level: 1` ở `e2e/support/ui.ts:21`; 0 đổi sản phẩm; BR-12 ngoại lệ hẹp.
- **`D-369`** (TẠM CHỐT DEC, nối `D-368`): mở rộng đúng 5 site test-only còn lại, mỗi site chỉ thêm `level: 1`; BR-12 liệt kê 6 site; `__screenshots__` không thuộc quyết định này.
- Cả hai `reviewBefore = release`; đã ghi `docs/agents/hang-doi-xem-lai.md`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | color-contrast 24 viol/946 node (`inventory/bill`, `product/inventory`) | `ds`/`ux` | Nợ token UI-41; không hạ chuẩn; đổi token phải có `D-xx` + đo ảnh |
| 2 | scrollable-region-focusable 2 (DataTable) | `ds` | Nợ có sẵn |
| 3 | critical `label` 110 node (settings/staff, pos/bill) | `fe`/`WP-48` | Ngoài 6 màn; nợ UI-41 |
| 4 | `aria-hidden-focus` `BusinessSwitcher --multi` | `ds`/`rev` | Nợ Radix UI-44 A-09; 1 DN chưa dùng |
| 5 | `bill/new` nhánh lỗi chưa phủ E2E | `qa` | P3; lượt sau, không hạ kiểm |
| 6 | Drawer <1024 (Q4) chưa dựng | `ux`/`decider` | 768 px không tràn; Q4 là "đề xuất" trong BR-17; chốt trước `WP-48` |
| 7 | `D-334` checker testplan | người | Sửa 1 regex + 1 ca `test-cong-kiem` |
| 8 | `D-335` `next build` EPERM Windows | người/CI | CI Linux fail-closed; không tắt `standalone` |
| 9 | `D-339` `Y1` checkout chính | chủ môi trường | Worktree sạch + LF-hoá `ngan-sach-bundle-baseline.ps1` |
| 10 | `OAUTH_CLIENT_SECRET` fallback hard-code `config.ts:27` | `ops` | Có sẵn ngoài diff, server-only; ghi nhận |
| 11 | Diff WP-47 ~9 621 dòng/75 tệp > K-04 | ORCH | Đúng hàng WP-47 chuỗi `ui-1`; PR xếp chồng mở cuối chuỗi |

**Chờ người** (gom một lần; kế thừa N150–N158):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-369` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |
| 5 | Drawer <1024 (Q4) dựng trước `WP-48`? | **Để `U47-n`/`WP-48` quyết** (768 hiện không tràn) | Ghi nợ #6 | Dán ở phiên kế |
| 6 | BusinessSwitcher nhiều DN (Q2) — cần nguồn danh sách DN | **Hoãn tới khi có endpoint + `D-xx`** | 1 DN = nhãn tĩnh | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U47-4` (WP-47) → mở `U47-5` (WP-47).**

- `U47-5` là hàng **`dong-wp`**: F6 `ops` + G6 **`pwsh -File tools/kiem-tat-ca.ps1 -DayDu`** (1 lượt, không chạy build/test song song — N69) · tài liệu deploy UI-47 trong `docs/ops/` (tạo ở `U47-5`) có đường lùi · `07` §13 cập nhật · xanh ⇒ commit + push nhánh rồi **fast-forward `tich-hop/ui`**; bị từ chối ⇒ `PH dodang` (không force/merge).
- Không mở `WP-48` trước `U47-5` xanh + `U47-n` người duyệt thẩm mỹ.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp47-thi-diem` — 4 commit mã/test/tài liệu của phiên: `9a0fd87` (ux vá đặc tả) · `bdb692b` (A-01) · `a72627a` (qa testplan/visual) · `673ae5a` (D-368/D-369) · `a83abc7` (ux §8 + a11y/rev PASS). Nguồn sự thật `git log -1` sau commit đóng phiên.
- **Đã push** `origin/feat/ui-wp47-thi-diem` (đến `a83abc7` trước commit đóng phiên). **Không** FF `tich-hop/ui` (chỉ `U47-5` khi G6 xanh); **không** mở PR; **không** merge `main`.
- Worktree đo cổng `D:/Projects/Tools/eCommerce-n159` + nhánh tạm `feat/ui-wp47-gate-n159` **đã xoá** (thư mục có thể còn khoá tệp — dọn sau).

---

**Hàng rào agent** (phiên `N159`): `ux` **3 lượt** · `qa` **3 lượt** · `decider` **2 lượt** · `a11y` **2 lượt** (lượt 1 chạm trần 40 turn, `SendMessage` hoàn tất) · `ds` **1 lượt** · `rev` **1 lượt**. Chặn dừng: **1** (a11y chạm trần turn — đã bàn giao lại). Cảnh báo hook "thiếu khối JSON cuối": **dương tính giả đã biết** (JSON có trong handback; hook không đọc tin cuối). Ghi ngoài vùng ghi: **0**.

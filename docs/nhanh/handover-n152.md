# Handover phiên N152 — `U46-3` (WP-46, chuỗi `ui-1`): U3 kiểm XONG — testplan 38/38 BR · 82 ảnh story · axe real-browser **0 serious/critical** sau 1 vòng vá P1 · rev PASS P1=0 · `kiem-tat-ca` **15/15**

- **Hàng:** `U46-3` (loai `ui`, bước **U3 kiểm**, vai `qa` · `a11y` · `rev`) · **Nhánh:** `feat/ui-wp46-form` · **Phiên:** `N152`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U46-3` · `docs/ui/06-form-trang-thai.md` (1264 dòng, **38 BR**) · `.claude/skills/ui-pipeline/SKILL.md` §3 · `D-329`/`D-353`/`D-355`/`D-356`/`D-363`.
- **Tiền đề:** `U46-2` (`N150`) + `U46-2b` (`N151`) `xong`; nhánh đã có form kit + 6 pattern bổ sung + 5 mẫu trang (749 test, 624 → 749).

## 1. Đã xong

### 1.1 Baseline mở phiên (N152, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git status --short` · `git branch --show-current` | — | sạch · `feat/ui-wp46-form` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **running** |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-46` | 0 | **XANH** — WP không có mã tài liệu feature |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (có sẵn) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** passed |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1234** link markdown · **2577** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

### 1.2 `qa` — 3 lượt (trong cùng phiên)
| Lượt | Việc | Số đo / tệp |
|---|---|---|
| 1 | Testplan 38 BR + 20 ca tích hợp QA mới | `docs/tests/UI-46-testplan.md` (mới) · `packages/ui/test/forms.integration.test.tsx` (mới, 20 ca) · QA suite **29/29** (9 cũ + 20 mới) · unit **749/749** · **NC-U46-1..4 chạy thật** `exit 1 (đỏ) → khôi phục → exit 0 (xanh)` |
| 2 | Harness Playwright story | `apps/admin-web/e2e/visual/specs-story/forms.spec.ts` (mới, **95 ca**) · **82 ảnh** `story-pat-*` mới (61 pattern + 21 template §7.2; 7 story ngoài §7.2 không baseline) · axe **164 lượt** (82 × 2 theme) · pixel `36/32` · `.run/{axe,pixel}-story-forms-summary.json` (gitignore) · **phát hiện 34 serious** (P1) |
| 3 | Kiểm lại sau vá P1 | rebuild Storybook → `forms --update-snapshots` **95/95** → chạy lại **95/95 exit 0** · re-baseline **5 ảnh đổi thật** (Form ValidationErrors/ServerFieldErrors, Tao ValidationError/ServerError, SelectAsync Multiple), 77 byte-identical · **axe serious 0 · critical 0** · unit **749/749** · QA suite **29/29** |

### 1.3 `a11y` — 2 vòng
| Vòng | Kết quả | Bằng chứng |
|---|---|---|
| 1 | **CHANGES · P1 = 3 nhóm** (34 serious / 73 node) | `docs/reviews/UI-46-a11y.md` · `(1)` `color-contrast` 11 node `.ui-form-error-summary__link` `#0A6FD9` trên `--danger-soft` = **4.48:1 < 4.5** (chỉ sáng); `(2)` `label-content-name-mismatch` 60 node (DatePicker trigger 18, Combobox trigger 2, TemplateEditor “Chèn biến” 40); `(3)` `target-size` 2 node `.ui-combobox__clear` 20×20 < 24; thêm **2 P2** theme tối `Progress` 2.28 / drag-over 2.55 (1.4.11) |
| 2 | **PASS · P1 = 0** | checker `check-agent-artifact -Kind review` **exit 0** · axe 164 lượt **critical 0 · serious 0** (moderate 292 = harness iframe) · đã đọc mã vá xác nhận (không chỉ số) · **P2 A-04/A-05 giữ là nợ có chủ, không hạ chuẩn** |

### 1.4 `ds` — vá P1 (1 vòng)
| Nhóm | Vá | Tệp |
|---|---|---|
| A-01 color-contrast | link tóm tắt lỗi dùng `var(--danger-on-soft)` (7.60 sáng / 7.37 tối), bỏ override hover/active | `packages/ui/src/patterns/FormErrorSummary/FormErrorSummary.css` |
| A-02 label-in-name | DatePicker nối visible text vào tên truy cập; Combobox dùng `aria-labelledby` (span nhãn ẩn + giá trị) khi nhãn chưa chứa giá trị; TemplateEditor bỏ `aria-label` nút biến để text content làm tên | `primitives/DatePicker/DatePicker.tsx` · `primitives/Combobox/Combobox.{tsx,css}` · `patterns/TemplateEditor/TemplateEditor.tsx` (+ 4 tệp test cập nhật kỳ vọng) |
| A-03 target-size | `.ui-combobox__clear` 20×20 → **24×24** | `primitives/Combobox/Combobox.css` |

`lint` 0 · `typecheck` 0 · `build` 0 · `test` **749/749** · QA suite **29/29** · `build-storybook` 0 · `contrast` 14/14 sáng + 28/28 tối. **Không** thêm hex/rgb, **không** đổi props công khai/`data-testid`. P2 A-04/A-05 **không** sửa (sẽ lệch ảnh ngoài §7.2 + cần quyết token) → nợ `ds`/`ux` trước `WP-47`.

### 1.5 `rev` — review toàn WP-46
- `docs/reviews/UI-46-review.md` — **VERDICT: PASS · P1 = 0** · checker **exit 0**. **D1–D8 ĐẠT** (D5/D8 có ghi chú).
- Tái lập: `pnpm -C packages/ui test` **749/749** · `lint` **exit 0**.
- Vá P1 chạm **primitive WP-44** (`DatePicker`, `Combobox`): **chấp nhận được** — chỉ đổi accessible name + hit-target 24×24, 0 đổi props/hành vi, 0 consumer app, test primitive xanh, 0 ảnh `story-prim-*`/route đổi; cần 1 dòng `docDeviation` (BR-35).
- P2 (6): vòng vá primitive (docDeviation); nợ tối `Progress`/drag-over; `ImportWizard.fileLabels` bắt buộc + nhãn optional ngoài §5.1/§6.4; `TemplateEditor.labels.insert` chết sau A-02 (lệch §3.5.6); §3.5.3 cảnh báo trùng cột chưa dựng; working tree chưa commit (đã commit ở §1.6). P3 (4): BR-01 `33`/`20` vs SRS `30`/`17`; `labels.unknown` kiểu string; `CascadeSelect.name` `${name}[i]` ngoài §6.4; axe jsdom vacuous cho contrast.

### 1.6 Cổng máy — ORCH tự chạy lại
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui lint` | 0 | 0 error · 0 warning |
| `pnpm --filter @ecommerce/ui typecheck` | 0 | `tsc --noEmit` sạch |
| `pnpm --filter @ecommerce/ui test` | 0 | **749/749** (84 tệp) |
| `pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts` | 0 | **29/29** (2 tệp) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build thành công |
| `pnpm --filter @ecommerce/ui contrast` | 0 | 14/14 sáng · 28/28 tối AA (WARN E2–E5 nợ cũ) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | vi **78** = en **78** |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | 0 | 82/82 path · **0 diff** |
| `pnpm lint` (root) | 0 | 0 error · **12 warning có sẵn** (admin-web) |
| `pnpm -r --if-present typecheck` | 0 | ui + admin-web sạch |
| `pnpm test` (root = admin-web) | 0 | **60/60** |
| `check-agent-artifact.ps1 -Kind review` (UI-46-review + UI-46-a11y) | 0 | cả hai **DAT · PASS · P1=0** |
| `check-agent-artifact.ps1 -Kind testplan` | 1 | **chỉ `D-334`** (SRS heading `## §1.` — như WP-44/45); ORCH kiểm tay 38/38 |
| `negative-control.ps1` NC-U46-1..4 (tệp đã commit) | 0 | 4/4 **đỏ → khôi phục → xanh**; `git status packages/ui/src` sạch |
| `pwsh -File tools/kiem-tat-ca.ps1` (**worktree sạch** `84dc666`) | **0** | **15/15 bước** (432,5 s: test-cổng 197 s · build 85,5 s · unit 24,8 s · integration 34,4 s · Storybook 15,9 s · bundle 0,7 s «BO QUA ĐỎ Windows D-335» · DB 25/25) |

Quy trình worktree (`D-339`): `git worktree add -b feat/ui-wp46-gate-n152 ../eCommerce-n152 84dc666` · `pnpm install --frozen-lockfile` (2m32) · `npm --prefix tools install` · `dotnet build` (1m52) · `pnpm gen:api` · **LF-hoá** `tools/ngan-sach-bundle-baseline.ps1` trong worktree (checkout CRLF làm ca tự kiểm `B2` đỏ) → **15/15**. Dọn: `git worktree remove --force` + `rm -rf` + xoá nhánh tạm (đã xong).

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U46-3` đạt DoD U3.** Các mục dưới là **cắt có quyết định / có chủ**, không phải việc dở:
- **P2 a11y theme tối (A-04/A-05):** `Progress` `--action-primary`/`--surface-alt` = **2.28** và drag-over `--action-primary`/`--primary-soft` = **2.55** (< 3, 1.4.11). Không sửa vì sẽ lệch ảnh ngoài danh sách §7.2 và cần quyết token. **Chủ: `ds`/`ux` trước `WP-47`.**
- **Hợp đồng nhãn/prop ngoài đặc tả:** `ImportWizard.fileLabels` bắt buộc; nhãn optional `FileUpload.selected/done/removeLabel`, `CascadeSelect.clear/searchPlaceholder`, `ImageGallery.close/onAdd`, `Wizard/ImportWizard.parsing/validating/...`; `TemplateEditor.labels.unknown` kiểu `(string)`; `CascadeSelect.name` hidden `${name}[i]`; §3.5.3 cảnh báo trùng cột **chưa dựng**. **Chủ: `docrev`/`ux` (cập nhật §5.1/§6.4) hoặc `ds` nếu dựng cảnh báo.**
- **`TemplateEditor.labels.insert` không còn dùng** sau A-02 (bỏ `aria-label`) — lệch §3.5.6 câu chữ, API vẫn giữ. **Chủ: `docrev`/`rev`** chốt sửa tài liệu (K-09).
- **`D-334`:** checker testplan không đọc heading `## §1.` của SRS ⇒ `-Kind testplan` exit 1. Nợ người sửa cổng; ORCH kiểm tay 38/38.
- **`D-335`:** `pnpm build` admin-web EPERM `.next/standalone` trên Windows; cổng bundle **bỏ qua đỏ** (CI Linux fail-closed). **`D-339`:** `kiem-tat-ca` checkout chính đỏ `Y1` do CRLF — đo worktree sạch 15/15.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

**Không có `D-xx` mới.** Không câu nào chặn `U46-3`; các điểm §2 là **nợ có chủ**, không phải lựa chọn cần decider. `check-agent-artifact -Kind decision` **DAT**.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | P2 a11y theme tối: `Progress` 2.28 · drag-over 2.55 (< 3, 1.4.11) | `ds`/`ux` | Trước `WP-47`; đổi token/ảnh phải có quyết định; **không** hạ chuẩn |
| 2 | Vòng vá P1 chạm primitive `DatePicker`/`Combobox` (WP-44) | `rev`/`docrev` | Chấp nhận (accessible name + hit-target only); cần `docDeviation` BR-35 vào tài liệu |
| 3 | Hợp đồng nhãn/prop ngoài §5.1/§6.4 (`fileLabels`, nhãn optional, `unknown`, `CascadeSelect.name`, cột trùng) | `docrev`/`ux` | Cập nhật đặc tả; `labels.insert` chết (K-09) |
| 4 | BR-01 SRS ghi `30`/“17 thư mục”, thực tế **33** (**20** của WP-46) | `docrev` | P3 lệch tài liệu; không tự sửa SRS trong WP |
| 5 | `D-334` checker testplan không đọc `## §1.` | người sửa cổng | ORCH kiểm tay 38/38 |
| 6 | `next build` EPERM `.next/standalone` Windows (`D-335`) | người/CI | CI Linux fail-closed đo route/gzip; không tắt `standalone` |
| 7 | `kiem-tat-ca` checkout chính đỏ `Y1` do CRLF (`D-339`) | chủ môi trường | Worktree sạch + LF-hoá tệp baseline ⇒ 15/15 |
| 8 | Kế thừa `N148`/`N150`/`N151`: BR-08 perf p95 Windows · 5 route 260,9–265,1 KiB (`DangKy`) · First Load JS chưa xác nhận | `qa`/`WP-47`/`ops` | `D-361` giữ 204.800 B |

**Chờ người** (kế thừa `N150`/`N151`, gom một lần — không câu nào chặn):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Agent không merge `main`; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **Định dạng tiền `vi`**: giữ dấu chấm (`D-347`) hay đổi dấu phẩy như Nhanh? | **Giữ dấu chấm** (0 pixel) | `MoneyInput` theo `D-347` | Dán sau `/chay-phien-code chuoi=ui-1` ở phiên kế |
| 3 | **Lượt CI Linux đầu** sau khi có PR: xác nhận đơn vị gzip Next + số route Linux | **Đọc bảng route trong log `next build`; lệch ≤ 16 KiB/route ⇒ `ops` ghi baseline `linux-ci`** | Cổng bundle fail-closed đã có | Dán log ở phiên kế |
| 4 | BR-08 trên CI Linux đạt? | **QA đo lại**; đạt ⇒ đóng, vượt ⇒ mở hàng vá | Cổng đã có | Kết quả CI / phiên kế |
| 5 | P2 theme tối `Progress`/drag-over: sửa token ngay (có thể đổi ảnh story tối) hay để `WP-47`? | **Để `ds`/`ux` quyết cùng `WP-47`** (hiện app dùng theme sáng tới `WP-51`) | Đã ghi nợ #1 | Phiên kế / `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U46-3` (WP-46) → mở `U46-4` (WP-46).**

- `U46-4` là hàng **`dong-wp`**: F6 `ops` + G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (không chạy song song build/test khác — N69) · tài liệu deploy UI-46 trong `docs/ops/` (tạo ở `U46-4`) có đường lùi · `07` §13 một dòng · xanh ⇒ push nhánh rồi **fast-forward vào `tich-hop/ui`**.
- Không nới ngân sách `D-361`; không thêm gói ngoài `D-329`; không sửa primitive/pattern `WP-44`/`WP-45` thêm (P1 đã vá là ngoại lệ có ghi).
- Các P2/P3 ở §5 chuyển `U46-4`/`WP-47` theo chủ nợ; không tự mở rộng phạm vi.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp46-form` — commit đóng phiên `N152`: `84dc666` (`feat(ui): N152 - WP-46 U46-3 testplan a11y rev and P1 a11y fixes`) + commit handover/registry cuối phiên. Nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp46-form` (đến `84dc666`); **không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main`; **chưa** đẩy vào `tich-hop/ui` (hàng `dong-wp` `U46-4` mới FF).
- Worktree đo cổng `D:/Projects/Tools/eCommerce-n152` (nhánh tạm `feat/ui-wp46-gate-n152`) **đã xoá** — không còn trong `git worktree list`.

---

**Hàng rào agent** (phiên `N152`): `qa` **3 lượt** — lượt 1 (85 tool) · lượt 2 (73 tool, chạm trần 60 turn, `SendMessage` chạy nốt + giao JSON) · lượt 3 (48 tool) · `a11y` **2 lượt** (49 + 1 tool) · `ds` **1 lượt** (72 tool) · `rev` **1 lượt** (53 tool, chạm trần 30 turn, `SendMessage` viết nốt báo cáo). `git status` cuối mỗi lượt đúng vùng ghi; `artifacts/agents/canh-bao.jsonl`: **`ngoaiVung: []` ở mọi dòng** — 0 lần ghi ngoài vùng; cảnh báo “thiếu khối JSON cuối” là **dương tính giả** đã biết (JSON có trong handback; hook không đọc được tin cuối). Hạn mức: chưa đo.

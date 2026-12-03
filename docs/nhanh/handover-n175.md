# Handover N175 — WP-50 · `U50-5` (F6 OPS + G6, đóng WP-50)

- **Chuỗi:** `ui-1` · **WP:** WP-50 · **Hàng:** `U50-5` (loai `dong-wp`, bước `F6-G6`, vai `ops · ORCH`) · **Nhánh:** `feat/ui-wp50-pos`
- **Nền:** `origin/tich-hop/ui` = `7bc0182` · **Phiên:** N175 · **Ngày:** 03/12/2026 · **Điều kiện vào:** `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-50` XANH (từ `N174`)

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| Tài liệu triển khai `UI-50` (7 mục, có đường lùi) | `ops` | `docs/ops/UI-50-deploy.md` (tệp mới): 17 commit · 55 tệp · +7 159 / −1 508 · 0 `.cs`/migration/DB/schema/lockfile/env/gói; đường lùi (a) revert 17 commit + (b) commit `U50-5` + (c) 0 dữ liệu + (d) lớp visual test-only (`D-396`: 3 tệp) |
| G6 `-DayDu` trên worktree sạch | ORCH | **exit 0 · 26/26 bước · 1 093,4 s** tại `0e81d4b` (worktree `D:/Projects/Tools/eCommerce-n175`, log `artifacts/agents/tu-dong/g6-n175-run3.log`): build **0 error/9 warning** · unit **2691** · integration **171** · mermaid **214/0** · admin test **162** · contrast **14/14 + 28/28** (WARN E2–E5 có sẵn) · storybook **0** · i18n **1 661 = 1 661** · bundle **BỎ QUA** (`D-335`, Windows) · gen:api **0 diff** · DB **25/25** · test-cổng **63/63** · E2E **8/8** (53,1 s) · visual **65 passed** (3,8 m = 27 ảnh route + 27 axe + 4 i18n + 1 hẹp + 3 BR-17/30 + 3 đo POS) |
| 3 lượt G6 trung thực | ORCH | Lượt 1 (`g6-n175.log`): bước 26 **63/2** — `#18` 215 797 px (ratio 0,17), `#27` 52 206 px (0,05), ngoài diff WP-50 ⇒ `D-396`. Lượt 2 (`g6-n175-run2.log`): bước 25 E2E ⑥ `06-doi-trang-thai-don` **7/1** (flaky có sẵn `N169`/`N172`/`N174`, không do WP-50) ⇒ chạy lại. Lượt 3 xanh 26/26 |
| Chuẩn hoá ảnh test-only `D-396` | `qa` + ORCH | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` thêm `style` theo ca cho `#18`/`#27` (ẩn dòng thứ 2 trở đi + ô empty cao `--row-h`), sinh lại đúng 2 PNG; selector `#18` khớp **đúng 1** bảng (8 cột). Bằng chứng: **2 lượt sạch + 1 lượt sau `tools/e2e.ps1` 8/8** đều **2/2 pass**; chỉ 3 tệp đổi; `12/13/14` + 24 ảnh còn lại + story 0 px |
| Đồng bộ tài liệu | `ops`/ORCH | `docs/ops/UI-50-deploy.md` §1/§3/§4/§5/§6/§7 cập nhật số G6 + `D-396`; `07` §13 một dòng; handover này |

**Baseline mở phiên (đo trên worktree sạch `9391a9a`, trước khi vá):** build **0 error / 9 warning** · unit **2691** · integration **171** · mermaid **214/0** · link **PASS** (468 tệp · 1 408 link · 3 002 backtick) · hooks **49/49**; FE kế thừa `N174`: admin **162/162 · 10 tệp** · UI **893/893 · 100 tệp** · typecheck 0 · i18n 1 661.

**Cổng máy đóng phiên (ORCH tự chạy):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (lượt 3) | 0 | **26/26 bước · 1 093,4 s** — chi tiết §1 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | **PASS** — 468 tệp · 1 408 link · 3 002 backtick · 0 chết |
| `check-agent-artifact -Kind decision -Path docs/nhanh/decisions.md -Id D-396` | 0 | **DAT** |
| Visual `#18`/`#27` (2 sạch + sau E2E) | 0 | **2/2 × 3 lượt**; sha256 `18` = `83e1d83…`, `27` = `96d1f38…` (giữ nguyên giữa các lượt) |
| `PH check` / `PH done` | 0 | Xem §7 |

**Tệp đổi của phiên:** `docs/ops/UI-50-deploy.md` (mới) · `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` + 2 PNG (`D-396`) · `docs/nhanh/decisions.md` (`D-396`) · `docs/agents/hang-doi-xem-lai.md` · `docs/nhanh/07-…` · `docs/nhanh/handover-n175.md` · `agents/state/phien-ui-1.json` · `docs/agents/bang-phien-ui-1.md`. **0 `.cs`, 0 migration, 0 lockfile, 0 `schema.d.ts`, 0 `package.json`, 0 gói.**

## 2. Chưa xong / cắt giữa

**Không cắt giữa.** Việc cố ý để ngoài phiên (không phải dở):

- **E2E ⑥** `06-doi-trang-thai-don` flaky có sẵn (`N169`/`N172`/`N174`): lượt 2 của G6 đỏ đúng ca này; lượt 3 pass. Không sửa test/nới timeout.
- **Ảnh `#18`/`#27`**: đã xử lý **test-only** bằng `D-396`; gốc rễ (DB/fixture chưa tất định) vẫn chờ `D-361`/`D-370` + `U42-4`/`U51-4` ⇒ gỡ chuẩn hoá.
- **a11y** A-05 (P2) + A-06…A-08 (P3), **rev** P3×6 — kế thừa `N174`, không chặn PASS (P1=0).
- **`pnpm build` EPERM `.next/standalone`** (`D-335`) trên Windows — compile + static 4/4 xong; CI Linux fail-closed.
- **`D-334`** checker testplan không đọc BR kiểu `- **BR-01 (…).**` — ORCH kiểm tay 24/24.
- **`Y1`** launcher gitignored trên cây chính (`D-339`) — tránh bằng worktree sạch.

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB, không cần `pg_dump`; `DbMigrator` không có gì để áp.

## 4. Quyết định mới

- **`D-396`** — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2, 03/12/2026, N175): G6 bước so ảnh đỏ đúng `#18` (215 797 px) + `#27` (52 206 px) do **số dòng dữ liệu dev** đổi làm mask `tbody` đổi chiều cao ⇒ cho phép **test-only** chuẩn hoá **hình học** vùng dữ liệu bằng `style` theo ca (`#18` selector 8 cột khớp đúng 1 bảng; `#27` `main table tbody tr:nth-child(n+2)` + `.ui-datatable__empty` cao `--row-h`), sinh lại **nhiều nhất 2 PNG**; **không** đổi ngưỡng/không bỏ ca/không mask `main`; `12/13/14` + 24 ảnh còn lại + story 0 px. Lùi: `git checkout -- apps/admin-web/e2e/visual/specs/01-tinh.spec.ts apps/admin-web/e2e/visual/__screenshots__/18-settings-staff.png apps/admin-web/e2e/visual/__screenshots__/27-notifications-queue.png`. `reviewBefore = release + U42-4/U51-4`. Checker `-Kind decision -Id D-396` = **DAT**.
- Kế thừa: `D-387`…`D-395`, `D-385`/`D-386`, `D-364`, `D-370`, `D-361`, `D-339`, `D-335`, `D-334`, `D-344`, `D-327`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-334` checker testplan | người/`ops` | ORCH kiểm tay 24/24 |
| 2 | `D-335` `pnpm build` EPERM Windows | người/CI | Compile + static 4/4 xong; CI Linux fail-closed |
| 3 | `Y1` launcher gitignored | `ops`/người | `D-339`; worktree sạch tránh được |
| 4 | E2E ⑥ flaky có sẵn | `fe`/`qa` | 1/4 lượt đỏ; không bỏ ca/tăng timeout |
| 5 | `D-396` chuẩn hoá test-only `#18`/`#27` | `qa` | Gỡ khi `U42-4`/`U51-4` có DB tất định; xem lại trước release |
| 6 | a11y A-05 P2 + A-06…A-08 P3 | `fe`/`qa`/`ds` | Không chặn PASS (P1=0) |
| 7 | rev P3 × 6 | `fe`/`qa` | Xem `UI-50-review.md` |
| 8 | `D-365`…`D-396` chờ người duyệt lô | người | Đã ở `hang-doi-xem-lai.md` |

**Chờ người** (gom một lần; kế thừa N167–N174):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-396` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | Sửa checker `D-334` + `Y1` launcher | **Sửa sớm để cổng tự động xanh** | ORCH kiểm tay 24/24 | Dán ở phiên kế |
| 4 | Gốc rễ ảnh `#18`/`#27` (DB tất định) | **`U42-4`/`U51-4`** | `D-396` test-only đã chuẩn hoá | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U50-5` → WP-50 ĐÓNG (G6 xanh, FF `tich-hop/ui`). Chuyển sang `WP-51` (`U51-1`).**

- `U51-1` (loai `ui`, bước `U1 thiết kế`, chuỗi `ui-1`): đọc `07` §WP-51, `docs/ui/**` liên quan, `D-327`; điều kiện vào `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-51` exit 0 (`07` ghi WP-51 "Không có tài liệu feature").
- Kế thừa nợ §5; đặc biệt `D-396` phải gỡ khi DB tất định.

```text
Chạy `/chay-phien-code chuoi=ui-1` — hàng kế `U51-1` (WP-51, U1 thiết kế). Không mở rộng phạm vi.
```

## 7. Trạng thái nhánh

- `feat/ui-wp50-pos` — **17 commit** trên `7bc0182`; commit cuối `0e81d4b` (`D-396` chuẩn hoá ảnh `#18`/`#27`, test-only). Commit đóng phiên N175 (tệp này + `07` + `docs/ops/UI-50-deploy.md` + registry) nằm **sau** `0e81d4b`.
- **Diff `7bc0182..0e81d4b`:** **55 tệp, +7 159 / −1 508** · 0 `.cs` · 0 migration · 0 lockfile/schema/package · 0 gói · 0 env.
- **Push:** `feat/ui-wp50-pos` `9391a9a..184129a`. **FF `feat/ui-wp50-pos` → `tich-hop/ui`:** `7bc0182..184129a` (`git push origin feat/ui-wp50-pos:tich-hop/ui`, chỉ fast-forward, không force). Commit đóng phiên + commit ghi chú FF đưa **cả hai nhánh** lên cùng đỉnh hiện tại. **Không** merge `main`, **không** mở PR.
- Worktree đo `D:/Projects/Tools/eCommerce-n175` (nhánh tạm `gate/n175-wp50`) — dọn sau khi FF (`git worktree remove --force`, `branch -D gate/n175-wp50`).

---

**Hàng rào agent** (phiên `N175`): `decider` 2 lượt (lượt 1 chạm trần 40 turn chưa ghi, lượt 2 chốt `D-396`) · `ops` 3 lượt (viết + 2 lần cập nhật `UI-50-deploy.md`) · `qa` 1 lượt (chạm trần 60 turn sau khi đã sửa spec + sinh 2 PNG; ORCH tự đo lại 3 lượt). Không có ghi lọt vùng; **0** cảnh báo thiếu khối JSON từ 3 vai trong phiên (cảnh báo hook còn treo của `rev` thuộc `N174`).

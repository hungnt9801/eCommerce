# Handover phiên N148 — `U45-4` (WP-45, chuỗi `ui-1`): F6 OPS + G6 XONG — cổng ngân sách bundle `D-361` + cổng perf BR-08 CI Linux; G6 26/26 · 1.308,6 s; FF `tich-hop/ui`

- **Hàng:** `U45-4` (loai `dong-wp`, bước **F6 OPS + G6**, vai `ops → ORCH`) · **Nhánh:** `feat/ui-wp45-bang-loc` · **Phiên:** `N148`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U45-4` · `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-45 · `docs/ui/01-kien-truc-ui.md` §8 · `docs/ui/05-bang-loc.md` BR-08/BR-29 · **`D-361`** (cổng ngân sách bundle) · `D-360` ②③ · `D-335`.
- **Tiền đề:** `U45-3` (`N147`) `xong` — 490 test UI, 9 ca tích hợp, Playwright story 103/103, a11y/rev PASS; nợ BR-08/BR-29 chuyển `U45-4`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N148, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error · **9 warning** (nền) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **2.494** đường dẫn backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | 0 | **54/54** sau khi **tạm dời** 3 launcher gitignored `tools/ecommerce-{run-chung,start,stop}.ps1`; chạy lần đầu **53/54** — `Y1` đỏ đúng vì 3 launcher (nợ môi trường có sẵn, `D-339`; hoàn lại ngay sau lượt đo) |
| `docker compose ps` | — | `ecommerce-postgres` (healthy, 5433) + `ecommerce-redis` (healthy, 6380) |

### 1.2 `decider` — `D-361` (TẠM CHỐT): chính sách thi hành cổng ngân sách bundle
- **Vấn đề:** ngưỡng hợp đồng < 200 KB gzip/trang danh sách (`01` §8, BR-29) đã bị **5 route** hiện có vượt (260,9–265,1 KiB) do chunk cũ `8695-*.js` gzip **133 KB** (chứa `date-fns`) + `2604-*.js` gzip **24 KB** (DataTable cũ); WP-45 **không** chuyển màn nào ⇒ thi hành nghiêm ngay sẽ đỏ vĩnh viễn tới `WP-47`.
- **`D-361`** (TẠM CHỐT, M2/`D-327` ⑥): baseline **đóng băng có `D-xx`** — `tools/ngan-sach-bundle-baseline.ps1` (`$NganSachBundle`, 9 route, 5 `DangKy` chủ `WP-47`); **hạ/xoá ngân sách = tự do; nâng/thêm = phải có `D-xx`**; Linux **fail-closed** (`.next` thiếu/cũ ⇒ exit 2; vượt ngưỡng/ngân sách ⇒ exit 1); Windows (`D-335`) in cảnh báo + exit 0 nhưng bước vẫn hoàn tất (giữ `ci-khang-dinh` A5). Đơn vị đo = tổng **byte gzip mức 9** mọi `.js` First Load JS (không lấy cột `Size`); xác nhận đơn vị Next một lần + bootstrap số Linux ở lượt CI đầu (`≤ 16 KiB/route` ⇒ ghi lại `NenTang='linux-ci'` không cần `D-xx`).
- **Đo N148 (gzip-9, `.next` BUILD_ID 05:49:07 ngày 01/12/2026):** `product/item` **103,6** · `inventory/bill` **110,1** · `customer/list` **260,9** · `order/manage` **260,9** · `promotion` **260,9** · `pos/bill/list` **262,1** · `notifications/queue` **265,1** · `notifications/batches` **108,6** · `notifications/templates` **107,2** KiB. 5 route > 200 KB vào `DangKy` (làm tròn **lên** bội 1 024 B).

### 1.3 `ops` — cổng máy + tài liệu triển khai (6 tệp)
- **`tools/kiem-ngan-sach-bundle.ps1`** (mới, ~22 KB): mode đo + `-TuKiem` (schema, không cần `.next`) + `-GhiBaseline`; đọc `app-build-manifest.json` + `build-manifest.json` (`rootMainFiles`, không cộng `polyfillFiles`); in **B + KiB + KB(1000)**; 7 tiền tố route §8 ⇒ route mới tự thuộc phạm vi, fail-closed; dot-source `tools/nen-tang.ps1` (`$script:LaWindows`) — không dùng API chỉ-Windows.
- **`tools/ngan-sach-bundle-baseline.ps1`** (mới): dữ liệu `$NganSachBundle` đúng schema `D-361` ① (`NguongByte=204800`, `NenTang='win-dev'`, `NgayDo='2026-12-01'`, 9 khoá, 5 `DangKy`). Cố ý `.ps1` vì vùng ghi `ops` là `tools/*.ps1`.
- **`tools/kiem-hieu-nang-datatable.ps1`** (mới): Linux chạy Playwright story config `--grep "perf · 60fps"`, đọc `.run/perf-story-patterns-summary.json` mới hơn lúc bắt đầu, đòi `tatCaDat===true` + ≥ 2 story, in p95/median/max/frames; **exit 1** khi p95 > 16,7 ms / file thiếu-cũ / < 2 story, **exit 2** khi thiếu `storybook-static`/Playwright/Chromium; Windows in cảnh báo + exit 0.
- **`tools/kiem-tat-ca.ps1`**: thêm **một** `Buoc 'FE: ngan sach bundle trang danh sach (< 200 KB gzip — D-361)'` ở **phần mặc định** (sau i18n) + bước perf **trong `-DayDu`, chỉ Linux** (Windows in `── [BO QUA] hieu nang DataTable 60fps (CI Linux — D-360 ②/D-335)`); mọi bước cũ giữ nguyên. Parse OK.
- **`tools/test-cong-kiem.ps1`**: ca `B1` (`-TuKiem` ⇒ 0), `B2` (thiếu khoá `DanhSach` ⇒ 2), `B3` (`NguongByte=0` ⇒ 2) bằng khuôn tiêm/khôi phục `ham-tiem.ps1`; thêm 2 script mới vào danh sách bước bắt buộc (chống xoá bước).
- **`docs/ops/UI-45-deploy.md`** (mới): 7 mục như `UI-44-deploy.md` — phạm vi (0 migration/0 `.cs`/0 gói mới/0 biến môi trường mới), thứ tự triển khai, **đường lùi** (revert commit `U45-4` + các commit N147; đỉnh `tich-hop/ui` trước WP-45 = `befcc92`; 0 DB), bảng cổng số thật, "khi hỏng — ai gọi", nợ mở, **2 dòng bắt buộc `D-361` ⑦**.

### 1.4 `qa` — số route vào testplan (`D-361` ①④)
- `docs/tests/UI-45-testplan.md` **+35/−4**: thêm **§5.3 "Ngân sách route trang danh sách — `D-361`"** (bảng 9 route B/KiB/KB1000 + ngữ nghĩa cổng + BR-29 vẫn 🟡), cập nhật §8 mục 1 (BR-08 có cổng CI Linux từ N148) và mục 2 (BR-29 đã đo 9 route, 5 route trong `DangKy`, chủ `WP-47`). Giữ nguyên 34 BR, số ca (490 / 9 / 103).

### 1.5 G6 — `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (ORCH tự chạy)
- **exit 0 · 26/26 bước · 1.308,6 s** · log `artifacts/n148/g6-daydu.log` (3 launcher tạm dời khi chạy, hoàn lại sau).
- Chi tiết: dọn tiến trình 1,3 s · build 113,9 s (0 error) · unit **2691/2691** 35,7 s · integration **171/171** 50,2 s · mermaid **214/0** 28,9 s · cổng tài liệu 0,8 s · FE typecheck+Vitest 47,2 s · lint 39 s · tương phản 0,2 s · Storybook 36,7 s · i18n 0,8 s · **bundle 0,8 s** (Windows `⚠️ BỎ QUA ĐO` — đúng `D-361` ⑤) · `gen:api` 5,2 s (0 diff) · DB **25/25** 16 s · `test-cong-kiem` **63/63** 222,6 s (gồm B1–B3) · E2E 136,9 s · probe địa chỉ 17/17 · khách hàng 26/26 · thanh toán 30/30 · đơn sàn · oversell 11/0 · outbox 9/0 · outbox 2 instance 9/0 · giữ chỗ 2 instance 18/0 · Playwright 8/8 75,5 s · visual **58 passed = 27/27 ảnh + 27 axe** 187,4 s.
- **Bước perf DataTable:** `── [BO QUA] hieu nang DataTable 60fps (CI Linux — D-360 ②/D-335)` — đúng thiết kế; CI Linux chạy thật trong `-DayDu`.

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U45-4` đạt DoD.** Các việc còn lại đều **cắt có quyết định** (có chủ/`D-xx`):
- **BR-08 🟡:** p95 Windows 17,80/19,10 ms > 16,7; cổng CI Linux đã có (`tools/kiem-hieu-nang-datatable.ps1`) — **QA đo lại trên CI Linux**, đạt mới đóng; vẫn vượt ⇒ mở hàng vá (**không** nới ngưỡng, `D-360` ②).
- **BR-29 🟡:** 5 route 260,9–265,1 KiB trong `DangKy` — **`WP-47`** đưa < 200 KB thật, xoá `DangKy`; còn `DangKy` ⇒ chặn release (`D-361` ⑤).
- **Đơn vị First Load JS:** chưa xác nhận được trên Windows (bảng route không in trước EPERM `D-335`) ⇒ **bootstrap ở lượt CI Linux đầu** (`D-361` ④⑥): đọc bảng route trong log `next build`, điền `FirstLoadNextKB`; lệch ≤ 16 KiB/route ⇒ `ops` ghi lại `NenTang='linux-ci'` không cần `D-xx`; > 16 KiB hoặc route mới > 200 KB chưa `DangKy` ⇒ dừng, báo ORCH.
- **`D-334`:** checker testplan vẫn exit 1 (SRS heading `## §1.`) — nợ người sửa regex; ORCH kiểm tay, qa đã ghi §8.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema, không chạm DB. Không cần `pg_dump`. Chỉ thêm/đổi `tools/**`, `docs/**`, `agents/state/**`; **không** đổi `pnpm-lock.yaml`, `eCommerce.slnx`, `Directory.Packages.props`, `.github/**`.

## 4. Quyết định mới

- **`D-361` — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2), phiên N148, hàng `U45-4`:** cổng ngân sách bundle "< 200 KB gzip/trang danh sách" thi hành theo **baseline đóng băng có `D-xx`** (không thi hành nghiêm ngay); 5 route 260,9–265,1 KiB là **nợ có chủ `WP-47`**; cổng chặn phình thêm từ hôm nay; **chỉ siết tự do, nới phải có `D-xx`**; Windows bỏ qua có cảnh báo, CI Linux fail-closed. `reviewBefore = release`. Hàng đợi: `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | **BR-08 perf** p95 17,80/19,10 ms (Windows) | `qa` (đo CI Linux) + `ds` nếu vượt | Cổng `tools/kiem-hieu-nang-datatable.ps1` chỉ chạy **CI Linux** trong `-DayDu`; Windows bỏ qua có cảnh báo. **Không** nới 16,7 ms. |
| 2 | **BR-29 ngân sách route** — 5 route 260,9–265,1 KiB | `WP-47` | `DangKy` trong `tools/ngan-sach-bundle-baseline.ps1`; chỉ đóng khi mọi route < 200 KB thật + `DangKy` rỗng; còn `DangKy` ⇒ chặn release (`D-361` ⑤). |
| 3 | **Đơn vị First Load JS của Next chưa xác nhận** | `ops` (CI Linux đầu) | Windows không in bảng route trước EPERM (`D-335`). Cổng vẫn đo gzip trực tiếp; chỉ thiếu phép đối chiếu chéo. Bootstrap theo `D-361` ⑥. |
| 4 | **`D-334`** checker testplan không đọc `## §1.` | người | Nợ công cụ; qa đã ghi §8 testplan. |
| 5 | **`D-335`** `pnpm build` EPERM `.next/standalone` | người/CI | CI Linux xanh; **không** sửa cấu hình để né. |
| 6 | 3 launcher local gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` | chủ môi trường | `Y1` đỏ nếu có mặt; tạm dời khi chạy cổng (tiền lệ N126–N148), không xoá. |
| 7 | **BR-33 URL** (`?page/?sort`, reset `page=1`) | `WP-47` | Không thuộc WP-45. |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | `U45-4` đã FF `feat/ui-wp45-bang-loc` → `tich-hop/ui` khi G6 xanh; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **Lượt CI Linux đầu** sau khi mở PR: xác nhận đơn vị gzip của Next + số route Linux | **Đọc bảng route trong log `next build`; nếu lệch ≤ 16 KiB/route ⇒ `ops` ghi baseline `linux-ci` (không cần `D-xx`)** | Cổng bundle fail-closed đã có; `FirstLoadNextKB` để trống (không bịa) | Dán log ở phiên kế `/chay-phien-code chuoi=ui-1` |
| 3 | `D-334` sửa regex checker testplan | **Sửa checker** | Đã ghi nợ; qa kiểm tay | Phiên `ops`/người sửa `tools/agents/check-agent-artifact.ps1` |
| 4 | BR-08 trên CI Linux đạt? | **QA đo lại**; đạt ⇒ đóng BR-08, vượt ⇒ mở hàng vá | Cổng đã có | Kết quả CI / phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U45-4` (WP-45) → mở `U46-1` (WP-46).**

- `U46-1` (U1 thiết kế WP-46): `ux` viết đặc tả form/trạng thái theo `docs/ui/**` mục lục WP-46 (RHF + Zod dùng chung, MoneyInput/QuantityInput/BarcodeInput, Empty/Error/Loading, Confirm/Toast, FileUpload/ImageGallery, ImportWizard, Wizard, CascadeSelect, TemplateEditor + mẫu `Templates/CRUD/{Tao,Sua,Xoa}`, `Templates/NhapExcel`, `Templates/CaiDat`), `docrev` DOC-OK, `decider` ghim gói (`react-hook-form`, `zod`, `@hookform/resolvers`) — **mã ngoài danh sách đỏ** ⇒ M2 tạm duyệt khi DOCREV `DOC-OK`.
- Khi có PR trên `tich-hop/ui`: đọc kết quả CI Linux — (a) bước perf BR-08, (b) bước bundle `-TuKiem`/số route, (c) bootstrap đơn vị Next theo `D-361` ④⑥. **Không** nới ngưỡng để xanh.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp45-bang-loc` cắt từ `origin/tich-hop/ui` (`befcc92`); N147 có 8 commit tới `523340f`; **N148 thêm 3 commit** (đóng phiên): (A) `feat(tools): N148` — 3 script cổng + `kiem-tat-ca`/`test-cong-kiem` + `docs/ops/UI-45-deploy.md`; (B) `docs(nhanh): N148` — `D-361`, testplan §5.3, `07` §13, handover này; (C) `chore(agents): N148` — registry `U45-4` done. Nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp45-bang-loc` sau các commit; **FF** `feat/ui-wp45-bang-loc` → `tich-hop/ui` khi G6 xanh (fast-forward, không merge `main`, không force). **Không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main` (người).

---

**Hàng rào agent** (phiên `N148`): `decider` **1 lượt** (48 tool, ghi `D-361`) · `ops` **3 lượt** (2 lần chạm trần 30 turn: lượt 1 chỉ build/đo chưa ghi tệp, lượt 2 ghi 3 script, lượt 3 hoàn tất cổng + deploy doc; 1 lượt phụ điền số G6) · `qa` **1 lượt** (17 tool, testplan §5.3). Hook báo "thiếu khối JSON cuối" cho `qa` cũ (`ae9169d01ef7c32bb`) là **dương tính giả** từ N147 (không phải vai phiên này). `git status` cuối phiên đúng vùng ghi: `ops` → `tools/*.ps1` + `docs/ops/**`; `qa` → `docs/tests/**`; `decider` → `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`; ORCH → `docs/nhanh/07…` + `docs/nhanh/handover-n148.md` + `agents/state/**` + `docs/agents/bang-phien-ui-1.md`; **0 tệp `packages/**`, `apps/**`, `.github/**`, `.claude/**`; 0 `.cs`, 0 migration; 0 secret**.

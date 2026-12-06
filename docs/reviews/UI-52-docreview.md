# DOCREVIEW — UI-52 `docs/ui/11-ci-linux.md` (đặc tả ảnh chuẩn Linux · bản vá CI · PR xếp chồng)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/11-ci-linux.md` (853 dòng, 15 BR) |
| Ngày · vòng | 03/12/2026 · **vòng 3** |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–853 (toàn văn, bản sửa theo `D-406`) |
| Máy | `kiem-link-tai-lieu.ps1` → **PASS** (486 tệp · 1 519 link · 3 185 backtick · 0 chết, exit 0); `check-feature-doc.ps1 -WP14` → **3 lỗi** (mẫu 16 mục feature; header dòng 19–20 ghi **không áp** cho `docs/ui`, DoD là `check-agent-artifact`); sau khi ghi: `check-agent-artifact.ps1 -Kind docreview` → **exit 0** |
| Đồ thị | `graph: codegraph_explore "07-matrix.spec.ts axe-matrix-summary tongDem soRouteBoQua 03-axe.spec.ts axe-summary tong.dem"` → trả `07-matrix.spec.ts` (`TEP_KQ` `:50`) và `03-axe.spec.ts` (`TEP_KQ` `:35`); đọc thẳng `07-matrix.spec.ts:275-291` thấy `tong.tongDem` + `tong.soRouteBoQua`, `03-axe.spec.ts:188-194` thấy `tong.dem` + `tong.soRouteBoQua` — **hai tên trường khác nhau**, đặc tả ghi đúng. |
| Đồ thị | `graph: codegraph_explore "apps/admin-web/e2e/visual/specs/07-matrix.spec.ts axe-matrix-summary tong tongDem soRouteBoQua writeFileSync"` → file được ghim; xác nhận `07-matrix.spec.ts:152-156` (19 `test` tĩnh) + `:167-217` (8 `dong(...)` động) = **27 ca**, mỗi ca 4 tổ hợp = 108 lượt. |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep các ràng buộc cấm (`--update`, "chỉ", "cả hai tệp", "cùng commit", "advisory") toàn tài liệu ↔ b1–b4, BR-06/07/08/09/12/13, §4.1, §5.2, Q1–Q3; đối chiếu b3 ↔ b2b | 2 phát hiện (#2, #4) |
| D2 chéo tài liệu / code / D-xx | `D-405` ①/②/③ (dòng 432), `D-406` ①/②/③ (dòng 433); `07-matrix.spec.ts:50,275-291`; `03-axe.spec.ts:35,188-194`; `playwright.visual.config.ts:29,42,52`; `playwright.story.config.ts:19,23,32`; `kiem-tat-ca.ps1:566,835-866`; `ci.yml:126-180,201-264,368-372`; `probe-cong-tai-lieu.ps1:420-438,458-466`; `docs/ops/UI-51-ci-patch.md` §3 (dòng 127–179) | 1 phát hiện (#1) |
| D3 cơ chế thực thi | 15 BR: BR-06/07/08 (mốc `git status`), BR-09/10 (step `11b` `exit 1/2`), BR-11 (đếm commit + ancestor), BR-12 (probe + `merge-base --is-ancestor`), BR-13 (c1/c1'/c2/c3) — cái gì đỏ khi vi phạm | 0 phát hiện |
| D4 SQL / lệnh chạy được | **Không có khối `sql`.** Khối `bash` §3.1.2 và `yaml` §3.1.3 **chưa chạy**: cần image dẫn xuất `mcr.microsoft.com/playwright:v1.64.1-noble` + Docker Linux/runner; phiên docrev chỉ đọc (hook chặn `pnpm`/`git`) | 0 phát hiện |
| D5 test/probe/tệp có thật | `07-matrix.spec.ts` + `03-axe.spec.ts` (đọc thật); `UI-52-testplan.md` / `UI-52-deploy.md` **chưa tồn tại** đúng như tài liệu khai (điều kiện U52-2/U52-3); `storybook-server.mjs`, `env.ts`, `manhinh.ts`, `07:769-781`, `probe:458-466` | 0 phát hiện |
| D6 nhãn tin cậy | 236/29/207 PNG, 92 ca, 386/378, 6,8 phút, `N179` đều có nguồn; các số chưa đo ghi "đề xuất/cần đo". Sai số ca matrix: #3 | 1 phát hiện (#3) |
| D7 14 quy tắc + đối chiếu Nhanh | §2.5 "Đối chiếu Nhanh — không áp dụng" có lý do; 16 mục feature ghi rõ không áp (header); không Mermaid; không HTML; BR có ngưỡng/cơ chế; guard sai có "dừng/báo ORCH" (§4.2, §4.3, §3.3.3-A b3/b4) | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §3.2.1 dòng 431 · §5.1 dòng 675 · đối chiếu `docs/ops/UI-51-ci-patch.md` §3 dòng 127–153 | Đặc tả lấy `UI-51-ci-patch` §3 làm nguồn bản vá YAML và người áp ở `U52-n1`; nhưng step `11b` trong tệp patch **vẫn chỉ đọc `axe-summary.json`**, phần matrix chỉ là comment ("Nếu chạy cả `07-matrix.spec.ts`, kiểm riêng…"). Copy nguyên khối ⇒ thiếu cổng `axe-matrix-summary.json` ⇒ **critical matrix fail-open** trong required `cong-15-buoc`, trái `D-406` ①. | Cập nhật `UI-51-ci-patch` §3 (thêm nhánh đọc `axe-matrix-summary.json` + `exit 2/1`) hoặc chép khối `11b` đúng `D-406` vào `UI-52-deploy`/phụ lục đặc tả **trước `U52-n1`**; ghi rõ "không copy nguyên §3 cũ". |
| 2 | P2 | BR-06 dòng 83–85 ↔ §3.3.3-A b2 dòng 538–540 (và `D-405` ③) | BR-06 nói `--update-snapshots` "**chỉ dùng đúng một lượt sinh ảnh Linux** của U52-2", nhưng b2 **buộc** "tái sinh cục bộ (`--update-snapshots` …)" trên từng nhánh trung gian (11 nhánh), `D-405` ③ cũng buộc. Hai câu mâu thuẫn; "Kiểm" của BR-06 theo log sẽ đỏ khi backport đúng b2. | Phạm vi BR-06: **một** lượt sinh trên nhánh đích (U52-2) + **một** lượt tái sinh cục bộ mỗi nhánh ở §3.3.3-A; mọi lượt kiểm (2 lượt sạch + CI) **không** `--update`. |
| 3 | P3 | §2.1 dòng 160 · BR-05 dòng 79–81 | "**2 ca matrix 108 lượt**" sai số ca: `07-matrix.spec.ts` đăng ký **27 test** (19 tĩnh dòng 152 + 8 `dong(...)` dòng 167–217); 108 = 27×4 lượt; tổng 92 = 27 route + 27 axe + 27 matrix + 4 i18n + 1 hẹp + 3 br17 + 3 pos. | Đổi thành "**27 ca matrix (108 lượt)**". |
| 4 | P3 | §3.3.3-A b3 dòng 548–552 ↔ b2b dòng 543–547 | b3 phát biểu tổng quát "merge `wp(n)` vào `wp(n+1)`" nên áp cả n=44 (wp44→wp45), trong khi b2b đã thay chặng đó bằng `wp44 → alias → wp45`. Làm b3 cho n=44 **trước** b2b sẽ tạo thêm 1 merge trên wp45 ⇒ `git log` vượt số khai ở bảng §3.3.2 ⇒ dây chuyền dừng (§3.3.3-B bước 3). | b3 thêm "**trừ n = 44: theo b2b** (`wp44 → alias → wp45`)". |

## Không kiểm được

- **D4:** không có khối `sql`; khối `bash` §3.1.2 và `yaml` §3.1.3 **chưa chạy** — cần image dẫn xuất + Docker Linux/runner; phiên docrev chỉ đọc (hook chặn `pnpm`/`git`).
- **Topology nhánh** (`e481094`, `15c46a3`, `9828de0`, `befcc92`, `f486072`, `wp41…wp51`) và **sự vắng của `07-matrix.spec.ts` ở wp41…wp50**: `git rev-parse` / `git merge-base` / `git ls-tree` bị hook chặn ("git ghi do ORCH làm"); đây là **nợ `U52-n2`** mà `D-406` ①/③ đã giao, **không phải P1**.
- **Đếm 92/108 bằng máy:** `pnpm exec playwright test --list` bị hook chặn; số ở #3 suy từ việc đọc khai báo test trong `specs/*` (19+8 matrix; 4 i18n; 1 hẹp; 3 br17; 3 pos), khớp tổng 92 của `N179`.
- **Font parity container ↔ runner** và `workflow_dispatch` trên nhánh feature: không đo trong phiên (không có Docker Linux/quyền Actions); (b) là dự phòng, `D-405` ① đã chọn (a).

## Vòng trước (vòng 2)

> Vòng 1 (21 mục) đã ghi "đã đóng" đầy đủ trong bản docreview vòng 2 (mục "Vòng trước (vòng 1)"); vòng 3 chỉ đối chiếu 12 mục của vòng 2.

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 — backport bỏ WP-44v / BR-12 so SHA | **đã đóng** — alias `befcc92` **khởi tạo** + `C(44v)` + b2b đúng thứ tự; BR-12 dùng `merge-base --is-ancestor`; bảng PR-5 cập nhật | P1 |
| 2 — bắt buộc matrix cho mọi PR | **đã đóng** — BR-09/10, §3.2.1, §3.2.3 #6, §5.2: matrix **chỉ** khi `07-matrix.spec.ts` có mặt; vắng ⇒ bỏ qua **có log**; `U52-n2` xác nhận bằng `git ls-tree` | P1 |
| 3 — sai tên trường `tong.dem` của matrix | **đã đóng** — matrix dùng `tong.tongDem.critical`, route dùng `tong.dem.critical`, **cả hai** `tong.soRouteBoQua`; có yêu cầu negative control ở `UI-52-testplan` | P1 |
| 4 — b1 commit ảnh sau 2 lượt sạch | **đã đóng** — b1: sinh → mốc `236 M` + tập đường dẫn → commit → 2 lượt sạch → `git status` rỗng; khớp §4.1 6b–9 | P2 |
| 5 — c1 chỉ quét `%B` (âm tính giả) | **đã đóng** — BR-13 c1 + c1' hợp ba nguồn, chốt lấy (ii)+(iii), c1 chỉ gợi ý; c2/c3 giữ | P2 |
| 6 — b2 "thiếu" sinh đường dẫn mới | **đã đóng** — "thiếu" chỉ trong C(n); ngoài C(n) ⇒ đỏ, dừng, không `--update` | P2 |
| 7 — b3 không có quy ước xung đột ảnh | **đã đóng** — trong `__screenshots__` ⇒ ours rồi tái sinh; ngoài ⇒ dừng, báo ORCH | P2 |
| 8 — "job advisory" sai với (B) | **đã đóng** — §3.2.3 #1: (B) nằm trong **required** `cong-15-buoc`, không advisory; chỉ (A) `ui-cong` là job riêng | P2 |
| 9 — mô tả (A) thiếu lint | **đã đóng** — (A) có `**lint**` | P3 |
| 10 — nhãn "Số ca route" | **đã đóng** — đổi "Số ca config visual" | P3 |
| 11 — 6b so manifest hash | **đã đóng** — 6b so **danh sách 236 đường dẫn** (§7 / `git ls-tree f486072`); manifest hash sinh sau lượt 2 | P3 |
| 12 — b4 byte lệch chưa nói làm gì | **đã đóng** — không khớp ⇒ dừng, không merge PR-13, đo lại DB sạch | P3 |

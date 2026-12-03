# DOCREVIEW — UI-52 `docs/ui/11-ci-linux.md` (đặc tả ảnh chuẩn Linux · bản vá CI · PR xếp chồng)

**VERDICT: DOC-CHANGES**

| | |
|---|---|
| Tài liệu | `docs/ui/11-ci-linux.md` (795 dòng, 15 BR) |
| Ngày · vòng | 03/12/2026 · **vòng 2** |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–795 (toàn văn, bản đã sửa theo `D-405` + 3 P1 + 7 P2 + 11 P3) |
| Máy | `check-agent-artifact.ps1 -Kind docreview` → **DAT** (xem dòng INFO); `kiem-link-tai-lieu.ps1` → **PASS** (485 tệp · 1 518 link · 3 166 backtick · 0 chết, exit 0); `check-feature-doc.ps1 -WP14` → **3 lỗi** (mẫu 16 mục feature; header dòng 16–17 ghi **không áp** cho `docs/ui`, DoD là `check-agent-artifact`) |
| Đồ thị | `graph: codegraph_explore "07-matrix.spec.ts axe-matrix-summary tongDem soRouteBoQua 03-axe.spec.ts axe-summary tong.dem"` → trả `07-matrix.spec.ts` (`TEP_KQ` `:50`, `tong.tongDem` — đã đọc bản đầy đủ ở lượt trước) và `03-axe.spec.ts` (`TEP_KQ` `:35`, `tong.dem`); hai tệp dùng **tên trường khác nhau** — cơ sở của #3. |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đối chiếu chéo backport §3.3.3-A ↔ bảng 13 PR/BR-12; b1 ↔ BR-07/§4.1; "cả hai tệp `tong.dem`" ↔ hình dạng JSON thật; "job advisory" ↔ (B) trong `cong-15-buoc` | 3 phát hiện (#1, #2, #4) |
| D2 chéo tài liệu / code / D-xx | `D-405` ①/②/③; `07-matrix.spec.ts` (header `UI-51/U51-3`, `tong.tongDem`); `03-axe.spec.ts` (`tong.dem`); `kiem-tat-ca.ps1:835-866`; `ci.yml:207`; `probe:459-462`; chuỗi nhánh wp41…wp51 + WP-44v | 3 phát hiện (#2, #3, #8) |
| D3 cơ chế thực thi | 15 BR: BR-07/08 (mốc commit), BR-09/10 (hai JSON), BR-11 (trước/sau merge), BR-12 (alias), BR-13 (c1/c2/c3) — cái gì đỏ khi vi phạm | 4 phát hiện (#2, #3, #4, #5) |
| D4 SQL / lệnh chạy được | **Không có khối `sql`.** Khối `bash` §3.1.2 và `yaml` §3.1.3 **chưa chạy**: cần image dẫn xuất + Docker Linux/runner; phiên docrev chỉ đọc. Đã đối chiếu tĩnh đường dẫn/script (tồn tại) | 0 phát hiện |
| D5 test/probe/tệp có thật | `UI-42-deploy` §3/§5, `UI-49-testplan` §3, `manhinh.ts:154-164`, `07:769-781`, `probe:458-466`, `cong-tai-lieu.yml:16-41`, `origin/tich-hop/ui` | 0 phát hiện |
| D6 nhãn tin cậy | 236/207/29 PNG (đo trực tiếp), 92 ca (N179), 386/378, 8 serious + 1 serious/theme; các số chưa đo ghi "đề xuất/cần đo" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | §2.5 "Đối chiếu Nhanh — không áp dụng" đã có; 16 mục feature ghi rõ không áp; Mermaid N/A; link PASS | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P1 | §3.3.3-A dòng 503–518 (vòng `n = 41…51` dòng 506) · §3.3.2 dòng 480, 495–498 · BR-12 dòng 103–106 | **Backport thác nước bỏ WP-44v; và nếu thêm WP-44v thì mâu thuẫn BR-12 (alias = `befcc92`).** Chuỗi thật là `wp44 (6d392e9) → wp44v (befcc92) → wp45 (8b649bf)`. Vòng lặp chỉ có 11 nhánh số 41…51 (không có 44v) nên PR-5 (WP-44v, head alias `feat/ui-wp44-tham-my` tại `befcc92`) **không nhận commit ảnh** ⇒ visual PR-5 đỏ; trong khi "Hệ quả" dòng 517 lại khai PR-2…12 đều `+1 ảnh +1 merge` (gồm PR-5). Nếu backport vào nhánh 44v để cứu PR-5 thì alias **tiến** khỏi `befcc92`, còn nhánh cũ giữ `befcc92` ⇒ BR-12 ("trỏ cùng commit `befcc92`", "so SHA 2 nhánh") **đỏ**. | Thêm bước 44v vào thác nước: sau wp44, commit C(44v) trên **alias** (giữ `feat/ui-wp44v-tham-my` ở `befcc92` làm bằng chứng), merge `wp44 → alias`, rồi `alias → wp45`; sửa BR-12/§3.3.2 thành "alias **khởi tạo** tại `befcc92`, sau backport tiến thêm commit ảnh; nhánh cũ giữ `befcc92`; kiểm `befcc92` là **tổ tiên** của alias thay vì so SHA bằng nhau". Cập nhật cột "Commit riêng" PR-5. |
| 2 | P1 | BR-09 dòng 92–95 · BR-10 dòng 96–99 · §3.2.1 dòng 411 · §3.2.3 #6 dòng 447 | **Bắt buộc `axe-matrix-summary.json` cho mọi PR, nhưng `07-matrix.spec.ts` chỉ có từ WP-51 ⇒ PR-1…PR-11 (wp41…wp50) không sinh tệp, step `11b` `exit 2`, các PR đó đỏ dù ảnh đã backport.** `07-matrix.spec.ts` mở đầu `UI-51 / U51-3` (đọc trực tiếp; `01` §18.4); nhánh `wp50` (2bc865b) là **tổ tiên** của `wp51` nên không thể chứa tệp thêm ở WP-51. `ci.yml` (đã áp bản vá ở `U52-n1`) chạy trên PR-1 với cây base `main` + head `wp41`; `-DayDu` chạy config visual của nhánh (không có 07-matrix) ⇒ không có `axe-matrix-summary.json`; BR-09 "thiếu một tệp ⇒ exit 2". | Nêu rõ ngoại lệ theo nhánh: step `11b` **chỉ** bắt buộc `axe-matrix-summary.json` khi `apps/admin-web/e2e/visual/specs/07-matrix.spec.ts` tồn tại trong cây checkout; nếu spec vắng (WP < 51) thì bỏ qua **có ghi** (không phải "nới" — hợp đồng matrix chưa tồn tại ở WP đó). Nếu D-405 ② buộc "mọi PR", phải thêm `D-xx`/đổi lịch áp bản vá (sau PR-12) — ghi rõ, không để dây chuyền chết ở PR-1. |
| 3 | P1 | BR-09 dòng 92–95 · §3.2.1 dòng 411 · §5.2 dòng 642–643 | **Tên trường critical của `axe-matrix-summary.json` sai: thật là `tong.tongDem.critical`, không phải `tong.dem.critical`.** `07-matrix.spec.ts:275-286` ghi `tong: { theoToHop, tongDem, p1, soLuot, soRouteBoQua, soLuotBoQua }`; chỉ `03-axe.spec.ts` có `tong.dem`. Step `11b` đọc `$bao.tong.dem.critical` trên tệp matrix nhận `$null` → `[int]` = `0` ⇒ **critical matrix bị bỏ qua âm thầm** (fail-open). | Ghi đúng từng tệp: `axe-summary.json` → `tong.dem.critical`; `axe-matrix-summary.json` → `tong.tongDem.critical`; **cả hai** → `tong.soRouteBoQua`. Ví dụ trong §3.2.1/§5.2; thêm một ca negative control (matrix có 1 critical ⇒ `exit 1`) ở `UI-52-testplan`. |
| 4 | P2 | §3.3.3-A b1 dòng 505 · đối chiếu BR-07 dòng 82–86 · §4.1 dòng 573–577 | **b1 đặt commit ảnh "sau lượt sinh + 2 lượt sạch", ngược BR-07/§4.1 (commit ảnh ở bước 6b, TRƯỚC 2 lượt sạch).** Làm theo b1: 2 lượt sạch chạy khi 236 PNG còn `M` ⇒ sau lượt 2 `git status` = 236 `M`, BR-07 "rỗng" đỏ; commit sau đó không cứu được mốc đã đo. | Sửa b1: "sinh → kiểm mốc `236 M` + so tập đường dẫn → **commit ảnh** → 2 lượt sạch → `git status` rỗng" (khớp §4.1 6b–9). |
| 5 | P2 | BR-13 c1 dòng 109–111 · §3.3.3-C dòng 536–537 | **c1 chỉ quét commit message `%B`; mã GĐ3 không xuất hiện trong message sẽ bị bỏ sót**, nên cổng ký GĐ3 có thể xanh thiếu (false negative). D-405 chỉ ghi "bỏ dương tính giả", không xử lý âm tính giả. | Lấy **hợp** ba nguồn: (i) mã trong `git log` (c1), (ii) mã của các WP < 41 trong `07` (`### WP-15+`), (iii) mã trong `docs/bien-ban-tam-duyet-gd3-*`; đối chiếu với dòng `Đã duyệt`+`Người ký`; ghi rõ c1 là **gợi ý**, danh sách chốt lấy từ (ii)+(iii). |
| 6 | P2 | §3.3.3-A b2 dòng 506–512 | "tái sinh cục bộ … **hoặc thiếu** do mã WP tip đó" có thể **tạo đường dẫn mới** khi test có mà ảnh chưa có, trái "không thêm đường dẫn mới"/`C(n)` và BR-08. | Nêu rõ "thiếu" = đường dẫn **đã có trong C(n)** nhưng lệch/không khớp; test chưa có ảnh trong C(n) ⇒ **đỏ, dừng** (không `--update` để sinh mới). |
| 7 | P2 | §3.3.3-A b3 dòng 513–514 | `git merge --no-ff` cha→con có thể **xung đột chính các tệp ảnh** (hai nhánh cùng đổi từ bộ Windows cũ); doc không có quy ước resolve ⇒ dây chuyền dừng giữa thác nước. | Thêm quy ước: xung đột ảnh ⇒ lấy **ours** (nhánh con) để giữ giao diện WP con, rồi b2 tái sinh cục bộ; xung đột ngoài `__screenshots__` ⇒ dừng, báo ORCH. |
| 8 | P2 | §3.2.3 #1 dòng 442 | **"trước đó job là advisory, không required" sai với phương án (B)**: bước visual nằm trong `cong-15-buoc` — required check (2 required theo `O2`); chỉ (A) `ui-cong` (không chọn) mới là job riêng/advisory. Người đọc có thể coi visual đỏ là không chặn. | Ghi "với (B), visual nằm trong required `cong-15-buoc`; **không** advisory — vì vậy phải backport ảnh trước khi mở PR (§3.3.3-A)". |
| 9 | P3 | §3.2.1 dòng 411 (dòng (A)) | Nội dung (A) "install/build/migrate/Next/storybook/visual + 11b + bundle + artifact" **vẫn thiếu lint** (bản vá §3 có bước 9 `pnpm -r --if-present lint`; §5.1 đã thêm dòng Lint). | Thêm "lint" vào mô tả (A). |
| 10 | P3 | §2.1 dòng 140 | Nhãn "Số ca route" nhưng giá trị là **92 ca config visual** (gồm axe/i18n/hẹp/br17/pos/matrix), không phải số ca route. | Đổi nhãn thành "Số ca config visual". |
| 11 | P3 | §4.1 dòng 574 · §5.3 dòng 652 | Bước 6b so tập đường dẫn với "manifest 236 dòng", nhưng §5.3 nói manifest **sinh sau lượt sạch 2**; ở 6b chưa có manifest (hash). | Ghi rõ 6b so với **danh sách 236 đường dẫn** (`§7`/`git ls-tree f486072`); manifest hash sinh sau lượt 2 để BR-15. |
| 12 | P3 | §3.3.3-A b4 dòng 515–516 | "wp52 đã có ảnh, kiểm byte khớp C51" — nếu byte **không** khớp (DB/dữ liệu khác giữa lượt sinh wp52 và C51) thì làm gì chưa nói. | Ghi "không khớp ⇒ dừng, không merge; đo lại nguồn dữ liệu (cùng DB sạch) trước khi tiếp". |

## Không kiểm được

- **D4:** không có khối `sql`; khối `bash` §3.1.2 và `yaml` §3.1.3 **chưa chạy** — cần image dẫn xuất `mcr.microsoft.com/playwright:v1.64.1-noble` + Docker Linux/runner; phiên docrev chỉ đọc.
- **Sự tồn tại của `07-matrix.spec.ts` ở từng nhánh wp41…wp50** xác nhận bằng suy luận lịch sử (header `UI-51/U51-3`; nhánh wp50 là tổ tiên của wp51, tệp thêm ở WP-51) — `git ls-tree` bị hook chặn; nên xác nhận lại bằng `git ls-tree -r <nhánh>` ở U52-n2. Đây là cơ sở của #2; nếu tệp có sớm hơn thì #2 hạ.
- **Font parity container ↔ runner** và hành vi `workflow_dispatch` nhánh feature: không đo trong phiên (không có Docker Linux/quyền Actions); (b) là dự phòng, `D-405` ① đã chọn (a).

## Vòng trước (vòng 1)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 — backport ảnh Linux vào cây từng nhánh WP | **còn (một phần)** — đã có thác nước cho 11 nhánh số; **WP-44v bị bỏ** + xung đột BR-12 (đã chép lên bảng Phát hiện #1) | P1 |
| 2 — BR-07 vs BR-08/§7.3/§4.1 (git status) | **đã đóng** (BR-07/08 + §4.1 6b–9); còn lệch thứ tự ở b1 (Phát hiện #4) | P1 |
| 3 — `MergeMain` không kiểm ký GĐ3 | **đã đóng** (BR-13 + §3.3.3-C; không còn dùng MergeMain làm bằng chứng); còn heuristic c1 (Phát hiện #5) | P1 |
| 4 — Suy-WpTuChuoi trả 44 "cho cả hai" | đã đóng (BR-12/§3.3.2: nhánh cũ trả `null`) | P2 |
| 5 — "27 route + 27 axe" vs 92 ca | đã đóng (§2.1: 92 ca config visual; §2.3/BR-05/BR-09) | P2 |
| 6 — lệnh kiểm sau merge fail-open | đã đóng (BR-11: trước merge đếm `origin/main..head`; sau merge `merge-base --is-ancestor`) | P2 |
| 7 — `workflow_dispatch` nhánh feature | đã đóng (D-405 ① chọn (a); §3.1.3 ghi ràng buộc chưa chứng minh; Q1) | P2 |
| 8 — P1 CI critical-only vs U52-3 a11y | đã đóng (§3.2.2 dòng 434–436; Q2) | P2 |
| 9 — `docker cp` thiếu axe-summary | đã đóng (§3.1.2 dòng 259–260, 289–291) | P2 |
| 10 — `check-feature-doc` / mục Đối chiếu Nhanh | đã đóng (§2.5 + header dòng 16–17; máy feature không áp) | P2 |
| 11 — `UI-42-deploy` §7 không tồn tại | đã đóng (§3/§5) | P3 |
| 12 — `manhinh.ts:154-164` dẫn sai phép đo | đã đóng (§2.1 dòng 139 tách nguồn) | P3 |
| 13 — `UI-49-testplan` §4 | đã đóng (§3) | P3 |
| 14 — `07:765-776` | đã đóng (`07:769-781`) | P3 |
| 15 — D-339 (A)/(B) | đã đóng (§3.2.3 #4) | P3 |
| 16 — `playwright --version` ngoài PATH | đã đóng (`pnpm … exec playwright --version`) | P3 |
| 17 — (A) thiếu lint | **còn (một phần)** — §5.1 có dòng Lint nhưng mô tả (A) vẫn thiếu (Phát hiện #9) | P3 |
| 18 — `tich-hop/ui` ref local | đã đóng (`origin/tich-hop/ui`) | P3 |
| 19 — "E2E 8 luồng như D-403 ④" | đã đóng ("hoặc đúng spec `03-nhap-kho.spec.ts`") | P3 |
| 20 — BR-01 "manifest §5" | đã đóng (§5.3) | P3 |
| 21 — exit 2 vs 1 | đã đóng (§2.4/§3.3.3-C: 1 khi diff chạm mã, 2 khi không xác định diff) | P3 |

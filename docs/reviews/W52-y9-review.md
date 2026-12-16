# Review code `W52-y9` — 16/12/2026

- Nhánh: `feat/gd3-wp52-y9-ca-am` · base `origin/tich-hop/gd3-2` · head `da2b5731` (2 commit: `2d48310b` sửa ca âm `Y9`, `da2b5731` testplan)
- Diff: **85 dòng** (+78/−7), 2 tệp: `tools/test-cong-kiem.ps1` (+11/−7), `docs/tests/W52-y9-testplan.md` (+67, tệp mới). Không có migration. Trong trần K-04.
- Hợp đồng: `D-560` ② (`docs/nhanh/decisions.md:588`, `ĐÃ CHỐT` người 16/12/2026) + `D-217` ④. Hàng hạ tầng, **không có SRS**: BR của hàng do ORCH khai trong testplan §1.
- Vai REV **không** sửa code hay test. Chỉ ghi tệp này.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | **Đạt.** Làm đúng `D-560` ②: ca âm `Y9` chuyển từ `-WP WP-20` (`SHP-001`, đã ký ở `docs/bien-ban-duyet-gd3-2-2026-12-16.md`) sang `-WP WP-28` (`SHP-003`), vẫn giữ cả hai khẳng định, chú thích đã sửa. Kiểm chi tiết (1)–(4) ở dưới. |
| B. Tiền, tồn kho, dữ liệu | **N/A.** Không có `.cs`, không đụng DB, không có migration. |
| C. Bảo mật & multi-tenant | **N/A.** Chỉ đổi script cổng. Log NC không chứa secret (chỉ có mã WP, mã tài liệu và đường dẫn). |
| D. Test & vận hành | **Đạt.** Số ca 67/70 → 68/70; NC đỏ→xanh có log thật, cả hai lần đỏ đều đúng khẳng định (5). B2/Y1 là nợ có sẵn, không do diff này gây ra (7). |

### (1) WP-28 / `SHP-003` thật sự chưa có chữ ký người và không thuộc chuỗi `gd3-2`

- `docs/nhanh/07-ke-hoach-trien-khai.md:758`: hàng `**WP-28**` chỉ có **một** mã là `SHP-003`, ghi cổng **"chưa" — đỏ cứng** §2.1 (cần người + kế toán ký).
- Đã grep `SHP-003|WP-28` trên cả 8 tệp `docs/bien-ban-duyet-*.md`. Chỉ khớp **một** chỗ: `docs/bien-ban-duyet-gd3-2026-12-03.md:7`, hàng **"Không gồm"**, tức là danh sách mã bị loại, không phải dòng `Đã duyệt` + `Người ký`. `docs/bien-ban-duyet-gd3-2-2026-12-16.md` không có `SHP-003` (0 lần khớp). Biên bản tạm `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md:20` ghi `SHP-003` = **Chưa**, đỏ cứng, "DEC không được tạm duyệt".
- `agents/state/phien-gd3-2.json`: `WP-28` chỉ xuất hiện ở dòng 934, là `noiDung` của chính hàng `W52-y9`. Không có hàng nào code hay ký WP-28. `docs/agents/bang-phien-gd3-2.md:4` xếp `SHP-003` vào nhóm mã đỏ cứng **ngoài** chuỗi.
- Probe chạy trên repo thật: hook `guard-shell.mjs` **chặn** vai REV gọi trực tiếp `pwsh -File tools/probe-cong-tai-lieu.ps1 …` (vai chỉ đọc, lệnh này không có trong danh sách cho phép). REV không tìm đường vòng. Thay vào đó, REV tự chạy `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (được phép). Ca `Y9` gọi đúng `ChayScript $tepProbe @('-CheDo','MergeMain','-WP','WP-28')` trên repo thật và in ra `MergeMain WP-28 exit 1 (mong doi 1)` · `Y9` DAT · **68/70 DAT · 2 HONG**. Như vậy kỳ vọng exit 1 được xác nhận độc lập qua một tầng gián tiếp. Nếu cần chính lệnh probe trực tiếp thì ORCH tự chạy.

### (2) Hai khẳng định còn nguyên

- `git diff` có đúng 4 dòng `KhangDinh` thay đổi: 2 dòng `−` (`$mergeWp20.Ma -ne 0`, `$mergeWp20.Ma -eq 1`) và 2 dòng `+` (`tools/test-cong-kiem.ps1:1354` `$mergeWp28.Ma -ne 0`, `:1355` `$mergeWp28.Ma -eq 1`). Toán tử và điều kiện giữ nguyên, chỉ đổi tên biến và WP.
- Các ca khác trong `Y9` (`-TuKiem`, `Code`, `MergeMain WP-17`, `Code/MergeMain WP-16`, `MergeMain WP-15 -eq 0`) không đổi. Dòng `Write-Output` tổng kết chỉ đổi nhãn và biến.

### (3) Probe không bị sửa

- `git diff origin/tich-hop/gd3-2...HEAD --stat` chỉ liệt kê 2 tệp, không có `tools/probe-cong-tai-lieu.ps1`.

### (4) Chú thích và thông điệp đúng sự thật

- `:1296` "còn một ca âm (`SHP-003`, WP-28)": đúng. `:1347-1352`: nêu lý do theo `D-560` ②, khẳng định "KHÔNG thuộc chuỗi gd3-2" đúng như đã tra ở (1), và có cảnh báo ⚠️ phải chuyển ca khi `SHP-003` được ký. Thông điệp lỗi `:1354/:1355` khớp với hành vi.
- Không còn chỗ nào trong tệp nhắc `WP-20`/`mergeWp20` ngoài câu lịch sử ở `:1349`.

### (5) Testplan và negative control

- 5 BR có bằng chứng cụ thể (file:dòng, lệnh, log). Số dòng `:1347–1357`, `:1354`, `:1355` ghi trong testplan khớp với tệp thật.
- **NC-1** (ký giả `SHP-003` trong biên bản gd3-2): `artifacts/negative-control/20261216-072533-do.log:66` báo `… phai exit 1 (cong van chat) nhung do duoc 0 ? CONG DA BI NOI`, probe log `:73` "moi ma cua WP-28 co bien ban nguoi ky", tổng `67/70 · 3 HONG`. Như vậy đỏ đúng khẳng định `-ne 0`. Log `…-xanh.log:65` có `MergeMain WP-28 exit 1 (mong doi 1)`, tổng `68/70`.
- **NC-2** (đổi `SHP-003` → `shp003` ở `07`): `…073254-do.log:66` báo `… nhung do duoc 2 (2 = KHONG XAC DINH DUOC)`, probe `:73` "WP-28 khong co ma tai lieu". Đỏ đúng khẳng định `-eq 1`, trong khi `-ne 0` vẫn qua. Như vậy mỗi khẳng định có một đột biến riêng chứng minh nó sống. Log xanh `:65` và `68/70`.
- Không có dòng `ParserError` hay lỗi biên dịch trong 4 log, nên không phải đỏ giả kiểu Git Bash `//`.

### (6) Rủi ro còn lại khi người ký `SHP-003`

- Đã có cảnh báo trong code (`:1352`). Tuy vậy thông điệp đỏ `:1354` vẫn kết luận cứng "CONG DA BI NOI", là đúng loại đỏ giả đã xảy ra ở `D-560` ①. Không có kiểm máy nào báo sớm (ví dụ khi một biên bản mới nhắc `SHP-003`). Hướng hỏng lúc đó là **đỏ to** (chặn CI), không phải xanh im lặng, nên không chặn merge. Xem phát hiện #1, #2.

### (7) Số ca và nợ B2/Y1

- REV đo độc lập: `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` ⇒ **68/70 DAT · 2 HONG** (`B2` kiem-ngan-sach-bundle "PHEP TIEM KHONG XAY RA", `Y1` launcher gitignored `ecommerce-run-chung.ps1`/`ecommerce-start.ps1` dùng API chỉ-Windows). Diff không chạm `tools/kiem-ngan-sach-bundle.ps1`, `tools/ngan-sach-bundle-baseline.ps1`, `tools/nen-tang.ps1` hay các launcher, nên B2/Y1 **không** do hàng này. Số ca chỉ tăng (+1, 67 → 68).

graph: `codegraph_explore "probe-cong-tai-lieu.ps1 MergeMain"` -> không có trong index (codegraph không đánh chỉ mục `.ps1`; chỉ trả về các `main` của `.mjs`). REV dùng `git diff` + `Read`/`grep` + chạy `test-cong-kiem.ps1 -ChiKiemMoc` thay thế. Không có kết luận P1/P2 nào cần dòng này.

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P3 | `tools/test-cong-kiem.ps1:1354` | Thông điệp đỏ của `-ne 0` chỉ nêu một nguyên nhân là "CONG DA BI NOI". Khi người ký `SHP-003` một cách hợp lệ, ca này sẽ đỏ giả với đúng thông điệp gây hiểu lầm đã dẫn tới `D-560` ①. Cảnh báo ⚠️ hiện chỉ nằm trong chú thích `:1352`, không hiện trong log CI. | `D-560` ① (CI run `49672907021`) | Thêm vào thông điệp: "… hoặc `SHP-003` vừa được người ký ⇒ chuyển ca âm sang WP khác chưa ký (`D-560` ②)". |
| 2 | P3 | `tools/test-cong-kiem.ps1:1353` | Ca âm phụ thuộc trạng thái tài liệu thật, nên có "ngày hết hạn" (ký `SHP-003`). Không có kiểm máy báo sớm, chẳng hạn một bước của `dong-wp`/`doc-gate` cảnh báo khi một biên bản mới chứa mã đang dùng làm ca âm. | (6) ở trên | Cân nhắc giữ ca repo thật, đồng thời thêm một ca âm `MergeMain` trên **fixture** (không hết hạn); hoặc khi `/doc-gate` ký mã nào thì grep `tools/test-cong-kiem.ps1` tìm mã đó. Đây là việc sau, không chặn. |
| 3 | P3 | `docs/tests/W52-y9-testplan.md` §3 | Số 67/70 "trước `2d48310b`" không đo lại, mà suy từ log đỏ NC (testplan có ghi rõ). | testplan §3 dòng 1 | Chấp nhận được. Chỉ ghi lại để minh bạch. |

- Tổng: **P1 = 0 · P2 = 0 · P3 = 3**.

## Kết luận

VERDICT: PASS

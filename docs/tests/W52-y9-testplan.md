# Testplan `W52-y9` — 16/12/2026

> **Hàng `W52-y9` (WP-52, chuỗi `gd3-2`, phiên `N264`, nhánh `feat/gd3-wp52-y9-ca-am`, QA)** — theo `D-560` ②:
> ca âm của `Y9` trong `tools/test-cong-kiem.ps1` (khối 1347–1357) đã chuyển từ `-CheDo MergeMain -WP WP-20`
> (`SHP-001`, người **đã ký** 16/12 ở `docs/bien-ban-duyet-gd3-2-2026-12-16.md`) sang `-WP WP-28` (`SHP-003`,
> chưa có chữ ký người) — commit `2d48310b` (`ops`). QA **không** sửa `tools/test-cong-kiem.ps1`, `tools/probe-*.ps1`;
> chỉ chứng minh lựa chọn + đột biến tạm (khôi phục ngay, `git diff` sạch).
>
> - **Hàng hạ tầng, không có SRS/tài liệu feature** ⇒ không có `BR-*` thật; BR bên dưới là yêu cầu do ORCH giao
>   cho hàng (tiền lệ `docs/tests/W17-q-testplan.md`, `docs/tests/WP-15-testplan.md`). `check-agent-artifact.ps1
>   -Kind testplan` đòi `-Srs` có `**BR-NN**` ở §1 ⇒ chạy với **chính tệp này** làm `-Srs` (§1 bên dưới khai BR);
>   phép kiểm này **không độc lập** (tự tham chiếu) — bằng chứng thật là §2–§4.
> - Tầng K-06: 0 `.cs`, 0 endpoint, 0 DTO, 0 màn hình ⇒ Domain/Application/API/UI/OpenAPI = **N/A** (chỉ sửa script cổng + test của script).

## 1. Yêu cầu (BR của hàng)

- **BR-01** — Ca âm `Y9` dùng một WP **chưa có chữ ký người** trong bất kỳ biên bản nào và **không** được ký trong chuỗi `gd3-2`.
- **BR-02** — Giữ **hai** khẳng định: `.Ma -ne 0` ("cổng bị nới") và `.Ma -eq 1` (loại `2` = không xác định).
- **BR-03** — Không nới/không bỏ: không đụng probe, không bỏ ca, số ca `-ChiKiemMoc` không giảm.
- **BR-04** — Ca âm phải **đỏ được**: chữ ký giả cho `SHP-003` ⇒ `Y9` đỏ đúng khẳng định; khôi phục ⇒ `Y9` xanh.
- **BR-05** — Đỏ phải **đúng lý do** (không phải lỗi biên dịch/`\`-`//` Git Bash): mở log xác nhận thông điệp khẳng định.

## 2. Phủ BR → bằng chứng → tầng

| BR | Bằng chứng (lệnh đã chạy 16/12/2026) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** | (a) `docs/nhanh/07-ke-hoach-trien-khai.md:758` — hàng `**WP-28**` có mã **duy nhất** `SHP-003`, cột cổng: **"chưa" — đỏ cứng** §2.1 (người + kế toán ký). (b) `grep -c SHP-003` từng tệp `docs/bien-ban-duyet-*.md` (8 tệp): `gd1-2026-10-29`=0 · `gd3-2-2026-12-16`=0 · `gd3-wp17-2026-11-28`=0 · `ui-1-primitive`=0 · `ui-1-primitive-v2`=0 · `ui-1-thi-diem`=0 · `ui-2-ci`=0 · `gd3-2026-12-03`=**1** nhưng chỉ ở **dòng 7** "**Không gồm**" (liệt kê mã bị loại, không phải dòng `Đã duyệt` + `Người ký`). Biên bản tạm duyệt `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md:20` ghi `SHP-003` = **Chưa**, đỏ cứng. (c) `agents/state/phien-gd3-2.json`: `grep -c WP-28` = 1, và lần duy nhất là dòng 934 (`noiDung` của hàng `W52-y9` nhắc "đề xuất WP-28") — **không có** hàng `dot: WP-28` ⇒ không được code/ký trong chuỗi này. (d) probe: `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -CheDo MergeMain -WP WP-28` ⇒ **exit 1** (`SHP-003: KHONG co dong 'Đã duyệt' + 'Người ký' khac rong`); `-WP WP-20` ⇒ **exit 0** (`moi ma cua WP-20 co bien ban nguoi ky`) — lý do phải đổi: ca âm cũ đo ra 0 là **đúng**, báo đỏ **giả**. | Probe runtime + tra cứu tài liệu | ✅ |
| **BR-02** | `tools/test-cong-kiem.ps1:1354` `KhangDinh ($mergeWp28.Ma -ne 0) …` và `:1355` `KhangDinh ($mergeWp28.Ma -eq 1) …` đều còn. **NC-1** làm đỏ đúng `-ne 0` (do duoc 0); **NC-2** làm đỏ đúng `-eq 1` (do duoc 2) — mỗi khẳng định có đột biến riêng. | Test của script cổng | ✅ |
| **BR-03** | `git show 2d48310b --stat`: chỉ `tools/test-cong-kiem.ps1` (+11/−7), không chạm probe; ca `Y9` vẫn một `It` (`Y9)`), thêm không bớt khẳng định. `-ChiKiemMoc`: trước (WP-20 đỏ giả) **67/70** → sau **68/70** (xem §3). `git diff --stat` cuối phiên QA: không chạm `tools/**`, `docs/nhanh/**`, biên bản. | Phạm vi | ✅ |
| **BR-04** | NC-1 + NC-2 (bảng "Negative control" cuối tệp): đột biến ⇒ `exit 1`; khôi phục ⇒ `exit 0`. | Negative control | ✅ |
| **BR-05** | Log đỏ NC-1 `artifacts/negative-control/20261216-072533-do.log` dòng 66: `-CheDo MergeMain -WP WP-28 (SHP-003, CHUA co chu ky NGUOI) phai exit 1 (cong van chat) nhung do duoc 0 … CONG DA BI NOI`; log đỏ NC-2 `…/20261216-073254-do.log` dòng 66: `-CheDo MergeMain -WP WP-28 phai exit 1 (khong co chu ky NGUOI) nhung do duoc 2 (2 = KHONG XAC DINH DUOC)`. Không có lỗi biên dịch/parse. Lệnh test **đo trực tiếp** dòng tổng kết `MergeMain WP-28 exit 1 (mong doi 1)` (chỉ in khi cả hai khẳng định qua) vì `-ChiKiemMoc` còn 2 HỎNG nợ cũ nên exit code thô luôn ≠ 0. | Đọc log | ✅ |

- Tổng BR: **5** · đã phủ: **5** · chưa phủ: **0**.

## 3. Số đo (`pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc`)

| Thời điểm | Kết quả | Ghi chú |
|---|---|---|
| Trước `2d48310b` (theo ORCH, ca âm WP-20 đỏ giả) | **67/70 DAT · 3 HỎNG** | `B2`, `Y1`, `Y9`. Số này **không đo lại** ở phiên QA (không được sửa tệp để dựng lại); hai log đỏ NC-1/NC-2 cùng có 67/70 · 3 HỎNG với `Y9` đỏ nên khớp. |
| Sau `2d48310b` (đo đầu phiên QA, cây sạch) | **68/70 DAT · 2 HỎNG** · exit 1 | `Y9` DAT; dòng `MergeMain WP-28 exit 1 (mong doi 1)` |
| Sau khôi phục NC-1 (log `…072533-xanh.log`) | **68/70 DAT · 2 HỎNG** | `Y9` DAT |
| Sau khôi phục NC-2 (log `…073254-xanh.log`) | **68/70 DAT · 2 HỎNG** | `Y9` DAT |

- Số ca **+1** (67 → 68), không giảm. **2 HỎNG còn lại là nợ có sẵn của baseline, không thuộc hàng này:**
  `B2` (`kiem-ngan-sach-bundle.ps1 … schema baseline đóng băng`: "khối cũ KHÔNG khớp … PHÉP TIÊM KHÔNG XẢY RA") và
  `Y1` (`nen-tang.ps1`: `ecommerce-run-chung.ps1`, `ecommerce-start.ps1` dùng API chỉ-Windows — launcher gitignored).
- Probe thật (cây sạch): `-CheDo MergeMain -WP WP-28` ⇒ **exit 1**; `-WP WP-20` ⇒ **exit 0**; `-WP WP-15` ⇒ **exit 0**.

## 4. Cổng khác

- `pwsh -File tools/kiem-link-tai-lieu.ps1` và `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/W52-y9-testplan.md -Srs docs/tests/W52-y9-testplan.md`: kết quả ghi ở §5.
- `dotnet build`/`dotnet test`/`pnpm`: **N/A** — không đổi `.cs`/FE.

## 5. Kết quả cổng cuối + ghi chú

- Cổng cuối (16/12/2026): `check-agent-artifact.ps1 -Kind testplan … -Srs <chính tệp này>` ⇒ **exit 0** (BR=5, chưa phủ=0); `kiem-link-tai-lieu.ps1` ⇒ **PASS**, 0 tham chiếu chết (638 tệp .md).
- Tệp đột biến (`docs/bien-ban-duyet-gd3-2-2026-12-16.md`, `docs/nhanh/07-ke-hoach-trien-khai.md`) đã khôi phục byte gốc; `git status` sau NC: không có thay đổi ngoài `docs/tests/W52-y9-testplan.md` và các tệp ORCH sẵn có.
- Khi người **ký `SHP-003`**: ca âm `Y9` phải chuyển sang WP khác còn chưa ký (ghi sẵn ở chú thích `test-cong-kiem.ps1`).
- Phát hiện phụ (không sửa): `test-cong-kiem.ps1 -ChiKiemMoc` ~3 phút 25 giây mỗi lượt và không có tham số lọc ca ⇒ mỗi NC ≈ 7 phút.

## Negative control

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-16 | NC-1 | docs/bien-ban-duyet-gd3-2-2026-12-16.md:9 | ky gia SHP-003: doi ma hang ADDR-003 thanh SHP-003 (Da duyet + NTH) trong bien ban gd3-2 => MergeMain WP-28 exit 0 thay vi 1 | $o = (& pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc 2>&1 \| Out-String); Write-Output $o; if ($o -match 'MergeMain WP-28 exit 1 \(mong doi 1\)') { exit 0 } else { exit 1 } | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-16 | NC-2 | docs/nhanh/07-ke-hoach-trien-khai.md:758 | doi ma SHP-003 thanh shp003 o hang WP-28 trong 07 (tap ma rong) => MergeMain WP-28 exit 2 (khong xac dinh) thay vi 1: -ne 0 qua nhung -eq 1 phai do | $o = (& pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc 2>&1 \| Out-String); Write-Output $o; if ($o -match 'MergeMain WP-28 exit 1 \(mong doi 1\)') { exit 0 } else { exit 1 } | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |


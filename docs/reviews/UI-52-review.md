# Review code `UI-52` — phiên N198, hàng `U52-b7` (chế độ PR gộp ở bước [6])

- Nhánh: `feat/ui-wp52-ci-linux` · head `8d8933c` · **cây chưa commit** (3 tệp trong phạm vi + tệp review này;
  cây đã được QA vá 2 phát hiện **sau lượt review đầu**, xem "Cập nhật sau review").
- Hợp đồng đối chiếu: `D-422` ② (`docs/nhanh/decisions.md:450`) + hàng `U52-b7` (`docs/agents/bang-phien-ui-2.md:45`);
  bất biến `CLAUDE.md` §3/§5, `D-418`, `D-410` ①(3), `D-212` (i).
- Phạm vi review (trạng thái mã hiện tại): `tools/probe-cong-tai-lieu.ps1` (+393/−14) · `tools/kiem-tat-ca.ps1`
  (+18/−6) · `tools/test-cong-kiem.ps1` (+112/−2) = **523 dòng thêm / 22 dòng bớt** trong 3 tệp công cụ (dưới trần ~600).
- Bỏ qua theo giao (registry ORCH, ngoài phạm vi): `agents/state/phien-ui-2.json`, `docs/agents/bang-phien-ui-2.md`.
- **Ghi chú thay thế:** review N196 (hàng `U52-b6`, mask ảnh `#20 report/inventory`) đã bị **thay** bởi tệp này;
  nội dung N196 không còn hiệu lực cho `U52-b7`.
- REV **không chạy lại cổng nặng** (vai chỉ đọc; hook `guard-shell.mjs` chặn `pwsh`/`node`). Phần kiểm của REV là
  **kiểm tĩnh độc lập**: đọc đủ diff + toàn văn hàm mới, `grep` toàn bộ caller, tự tính lại tập WP từ 4 tệp
  `agents/state/phien-*.json`, đọc `ci.yml` (bước upload artifact). Số đo thực thi lấy từ ORCH và đã đối chiếu chỗ
  có thể kiểm tĩnh (xem dưới).

## Cập nhật sau review (QA vá 2 phát hiện, N198b — chưa commit)

1. **P2 #1 (dot méo) — ĐÃ VÁ.** `Lay-DanhSachWpXong` trả thêm `Loi`; hàng `status=xong` có `dot` chứa `wp`
   (không phân biệt hoa-thường) nhưng không khớp `^WP-\d{1,3}$` (vd `wp-52`, `"WP-52 "`) ⇒ `Loi` + danh sách rỗng
   (`tools/probe-cong-tai-lieu.ps1:670-676`); `Kiem-CongPrGop` thấy `Loi` ⇒ `Ma=1` + in lý do (`:729-736`). Rác hợp lệ
   `A/B/C/U/-` không chứa `wp` vẫn bị bỏ qua. Bằng chứng: **CA23** (`wp-52` ⇒ `Loi`, `So=0`, `Kiem-CongPrGop` exit 1)
   và **CA24** (`WP-52` hợp lệ ⇒ `So=1`, `DanhSach=52`).
2. **P3 #3 (local tên nhánh) — ĐÃ VÁ.** `Test-LaPrGop` nay có nhánh **thuần local** (cả `BaseRef` và `HeadRef` rỗng)
   ⇒ `NhanhHienTai -cmatch '^tich-hop/'` (`tools/probe-cong-tai-lieu.ps1:621-624`). CA19 có thêm ca: base+head rỗng +
   `tich-hop/ui` ⇒ true; + `feat/x` ⇒ false; vẫn giữ ca base rỗng + head `tich-hop/ui` ⇒ false (không nới nhầm).
   ORCH đã chạy thật trên nhánh tạm `tich-hop/ui-lab` (không env, `-CheDo Auto`) ⇒ **TONG: 20/20 WP DAT, exit 0**;
   nhánh tạm đã xoá, về `feat/ui-wp52-ci-linux`.
3. **Số ca:** `-TuKiem` **39 → 46**; `grep -c "^\s*Ca '"` = **46**; sàn `-ge 46` (`:1119`); **46/46 DAT, exit 0**.
4. **Chưa vá (nợ P3):** P3 #2 (log đỏ cắt 20 dòng cuối) và P3 #4 (Y12 so khớp nguyên văn) — giữ nguyên.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | Đúng `D-422` ②: `Auto` (mặc định) = PR gộp `tich-hop/*`→`main` ⇒ `PrGop`; nhánh khác ⇒ `Code` cũ (thêm nhánh thuần local theo tên nhánh). `PrGop` lấy tập `dot` của hàng `status=xong`, chạy `MergeMain` từng WP; rỗng ⇒ `1`; `dot` méo ⇒ `Loi` ⇒ `1` (fail-closed); tổng hợp `1 > 2 > 0` đúng mô tả. `-CheDo PrGop` tường minh ngoài ngữ cảnh / kèm `-WP` ⇒ `1` (không coi là "không áp dụng"). Biên `exit 2` vẫn bị bước [6] coi là ĐỎ. Không có lệch hợp đồng cần `docDeviation`. |
| B. Tiền, tồn kho, dữ liệu | N/A — 0 `.cs`, 0 migration, 0 đổi sản phẩm; diff chỉ 3 tệp công cụ `tools/**`. |
| C. Bảo mật & multi-tenant | N/A — không đổi quyền/tenant/secret/token; không chạm `ci.yml`, `cong-tai-lieu.yml`, branch protection. `[Authorize]`/tenant filter không bị chạm. |
| D. Test & vận hành | `-TuKiem` **46 ca** (`grep -c` = 46; sàn `-ge 46`), gồm 27 ca mới: danh sách WP lọc rac/dedupe/sort · PR gộp xanh · 1/N đỏ · rỗng đỏ · state JSON hỏng ⇒ rỗng · `dot` méo ⇒ `Loi`/rỗng/đỏ (CA23) · `dot` chuẩn vẫn nhận (CA24) · `Test-LaPrGop` (hoa-thường, `refs/heads/`, fallback head, **thuần local**) · `Giai-CheDo` · tổng hợp `2`. Harness thêm Y10/Y11/Y12; Y10 ghim đúng tập 20 WP. Tập WP tự tính lại từ repo = **16,17,18,22,23,24,25,26,41–52 (20)**, khớp `D-422` ②. `Auto` defaults: mọi caller trong repo đều truyền `-CheDo` tường minh (`kiem-tat-ca.ps1` → `Auto`; `cong-tai-lieu.yml` → `MergeMain`; skill/docs → `Code`; harness → `Code`/`Auto`/`PrGop`) ⇒ **không caller nào bị đổi hành vi ngoài PR gộp**. Không đổi `ci.yml`: `git status` chỉ 3 tệp `tools/**` + 2 tệp registry ngoài phạm vi. |

**Đối chiếu số đo ORCH (không tin lời, kiểm được chỗ nào kiểm tĩnh):**
- `probe -TuKiem` **46/46 exit 0** — khớp số `Ca` đếm được (46) và sàn `-ge 46`.
- `Auto` + env `main`/`tich-hop/ui` ⇒ 20/20 — khớp tập WP tự tính từ 4 tệp state; **WP-52 có hàng trong `07`
  §WP-15+** (`07-ke-hoach-trien-khai.md:776` ghi "Không có tài liệu feature") nên `MergeMain` trả 0, không rơi vào `2`.
- Thuần local trên `tich-hop/ui-lab` (không env) ⇒ 20/20, exit 0 — đúng nhánh mới của `Test-LaPrGop`.
- `Auto` + env `main`/`feat/x` ⇒ chọn `Code`; `-CheDo PrGop` ngoài ngữ cảnh ⇒ exit 1 — đúng `Giai-CheDo`.
- Harness 69/70, Y1 đỏ là **nợ có sẵn** (2 launcher gitignored, `D-339`); Y9–Y12 xanh.
- Baseline build 0 error/9 warning, unit 2691/2691, link/hooks/mermaid xanh — không tệp sản phẩm nào đổi nên baseline giữ nguyên.

## Phát hiện

| # | Mức | File:dòng | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 (đã vá) | `tools/probe-cong-tai-lieu.ps1:670-676`, `:729-736` | (Lượt 1) `dot` "gần đúng" (`WP-52 ` có khoảng trắng cuối, `wp-52` chữ thường) bị **bỏ âm thầm** ⇒ lỗ fail-open cho riêng WP đó. **Đã vá:** trả `Loi` + rỗng ⇒ `Kiem-CongPrGop` `Ma=1` + in lý do; rác hợp lệ `A/B/C/U/-` vẫn bỏ qua; CA23/CA24 phủ cả hai chiều. | Không cần làm thêm; khi rà `docs/tests/UI-52-testplan.md` ghi CA23/CA24 là ca chống hồi quy của luật này. |
| 2 | P3 (chưa vá — nợ) | `tools/kiem-tat-ca.ps1:313-315` | Bước [6] khi đỏ chỉ in **20 dòng cuối** của `cong-tai-lieu.log`; log `PrGop` dài ~2–5 dòng/WP × 20 WP nên **WP đỏ sớm bị cắt khỏi console CI**. Không làm sai verdict (log đầy đủ vẫn nằm trong artifact `bang-chung-<sha>/tools/_tam-kiem/*.log`, bước 13 `if: always()`, `ci.yml:312-318`, và `throw` in đường dẫn log). | Lọc dòng lỗi thay vì cắt đuôi: in các dòng khớp `DO \(exit`, `KHONG XAC DINH`, `TONG`, `KET QUA`. Không đổi exit/ngưỡng. |
| 3 | P3 (đã vá) | `tools/probe-cong-tai-lieu.ps1:615-625` | (Lượt 1) Chạy local trên `tich-hop/ui` không export env vẫn rơi về `Code` (trái câu "local: tên nhánh" của `D-422` ②); detector Y9 dùng luật khác `Test-LaPrGop`. **Đã vá:** nhánh thuần local (cả hai ref rỗng) dùng tên nhánh; CA19 + chạy thật `tich-hop/ui-lab` 20/20 xác nhận. | Khi sửa `test-cong-kiem.ps1` lần sau, cân nhắc cho Y9 gọi lại đúng `Test-LaPrGop` thay vì giữ bản sao luật (hiện chỉ lệch ở ca biên base đặt/head rỗng — không chặn). |
| 4 | P3 (chưa vá — nợ) | `tools/test-cong-kiem.ps1:1443-1444` | Chốt tĩnh Y12 so khớp **nguyên văn** `Contains("'-CheDo', 'Auto'")` / `Contains("'-CheDo', 'Code'")`; một lần format lại vô hại (`'-CheDo','Auto'`, xuống dòng đối số, dùng biến) sẽ làm Y12 đỏ dù hành vi đúng. Đỏ là hướng an toàn (không fail-open), nhưng là ma sát bảo trì. | Khớp regex chịu khoảng trắng (`-CheDo['"]?\s*,\s*['"]Auto`), hoặc kiểm bằng hành vi (chạy probe trong ngữ cảnh PR gộp như Y10 đã làm). |

## Trả lời câu hỏi bắt buộc

1. **`Auto` là mặc định mới — có caller nào bị đổi hành vi ngoài PR gộp không? KHÔNG.** Caller trong repo:
   `tools/kiem-tat-ca.ps1:292-293` (nay `-CheDo Auto` tường minh), `.github/workflows/cong-tai-lieu.yml:41`
   (`-CheDo MergeMain` tường minh — giữ nguyên; `D-422` ④ cho phép workflow đó đỏ), `.claude/skills/**` và
   `docs/**` đều gọi `-CheDo Code -WP …` tường minh. Không có lời gọi nào **bỏ trống** `-CheDo`. Người chạy tay
   không `-CheDo` trên nhánh feat/push `main` vẫn nhận `Code`; chỉ PR gộp hoặc **local trên nhánh `tich-hop/*`**
   mới chọn `PrGop` — đúng ý `D-422` ("local: tên nhánh" nay đã hiện thực).
2. **Tổng hợp `1 > 2 > 0`, rỗng ⇒ 1: KHÔNG có chỗ nào coi `2` là xanh.** `probe-cong-tai-lieu.ps1:766` (và mô tả
   `:720`) trả `2` khi có WP không xác định và không có WP vi phạm; `kiem-tat-ca.ps1:308-311` ném lỗi riêng cho `exit 2`
   ("KHONG XAC DINH DUOC … fail-closed"). Rỗng trả `1` (`probe:738-745`), `dot` méo trả `1` (`:729-736`), không phải `0`.
3. **Danh sách WP: không nhận rác `A/B/C/U/—`, không bỏ sót WP hôm nay, `dot` méo nay là ĐỎ.** Tự tính lại trên 4 tệp
   state: `phien-gd3-1` = 16,17,18,22–26; `phien-ui-1` = 41–51; `phien-ui-2` có WP-52 (11 hàng xong); `phien-wp14`
   toàn `A/B/C/U/—` ⇒ bị loại. Kết quả **đúng 20**, khớp `D-422` ②. `SortedSet[int]` + regex loại rác + dedupe đúng.
   `dot` "giống WP nhưng sai định dạng" nay trả `Loi` + rỗng ⇒ `1` (CA23), không còn fail-open; `WP-52` chuẩn vẫn
   nhận (CA24). JSON hỏng ⇒ `Loi`/rỗng ⇒ đỏ (fail-closed).
4. **`Test-LaPrGop`: không có đường nào để `Main`/`Tich-Hop/x` kích hoạt sai.** `-cne 'main'` và `-cmatch '^tich-hop/'`
   phân biệt hoa-thường; `refs/heads/` bị bỏ ở cả base lẫn head; fallback `git branch --show-current` chỉ dùng khi
   `GITHUB_HEAD_REF` rỗng. Nhánh **thuần local** (cả hai ref rỗng) mới lấy tên nhánh làm nguồn — nếu base có giá trị
   khác `main` thì vẫn `false`, nên không nới nhầm. Trường hợp merge queue (`gh-readonly-queue/...`) sẽ rơi về `Code`
   (đỏ fail-closed) nếu sau này bật — nợ tương lai, ngoài `D-422`.
5. **Harness có phụ thuộc môi trường/Unicode/trạng thái repo không?**
   - Y9 ghim `-WP WP-52` chỉ trong ngữ cảnh PR gộp; `WP-52` thật sự "không có tài liệu feature" (`07:776`) nên exit 0
     hợp lệ; nhánh feat vẫn chạy `Code` không ghim (giữ phủ auto-suy WP). Hợp lý.
   - Y10 phụ thuộc **trạng thái repo thật** (4 tệp state + `07` + biên bản GD1). Tập 20 không đổi bởi thay đổi registry
     đang chờ commit (dot chỉ `WP-52`, dedupe) ⇒ tất định trên checkout sạch. Đây là **tripwire có chủ đích**.
   - Assertion trên log con dùng chuỗi ASCII (`Auto .*PR GOP`, `WP-\d+: DAT`, `TONG: 20/20`) và `.*` bắc qua ký tự `⇒`
     bị đổi mã hoá — an toàn với code page Git Bash.
   - Y11 **cố ý không** khẳng định exit của `Code` ngoài ngữ cảnh (phụ thuộc ref tách rời của CI) — đúng: nó chỉ khẳng
     định **nhánh chọn**; exit của `Code` ở ngữ cảnh PR gộp đã do Y9 ghim kiểm. Không ca nào còn phụ thuộc Unicode.
6. **Bước [6] in `Che do thuc` + `TONG`/`KET QUA`; khi đỏ in 20 dòng cuối — đánh giá:** không phải P1 (verdict đỏ vẫn
   đúng, exit code và `TONG` vẫn hiện). Là **P3 #2** về khả năng chẩn đoán: artifact 90 ngày có đủ log và `throw` in
   đường dẫn, nên người vẫn tìm được WP đỏ; nên lọc dòng lỗi thay vì cắt đuôi.
7. **Test có "vô giá trị" không?**
   - Y10 ghim đúng tập 20 là **tripwire có chủ đích**: nó đỏ khi tập WP xong đổi (thêm WP, hoặc registry hỏng) — buộc
     người xem lại, đúng tinh thần "không nới". Cần ghi rõ quy ước cập nhật `$mongDoi`/`TONG` khi tập WP hợp lệ tăng.
   - Y12 **có thật sự bắt hồi quy** `Auto`→`Code`: đọc tĩnh đúng khối bước 4a (mốc đầu/cuối đều kiểm), đòi có
     `'-CheDo', 'Auto'`, **cấm** `'-CheDo', 'Code'`, đòi neo `D-422`; nếu ai đổi lại `Code` thì Y12 đỏ. Điểm yếu duy
     nhất là so khớp nguyên văn (P3 #4), không phải vô giá trị.
   - **Khuôn negative control REV yêu cầu** (chạy sau khi commit, qua `tools/agents/negative-control.ps1`, vì công cụ
     này từ chối tệp chưa commit — exit 3), `-TestCommand "pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem"`,
     ghi bằng chứng vào `docs/tests/UI-52-testplan.md` (≥ 2 dòng `exit N`: đỏ khi đột biến, 0 khi khôi phục).
     Mỗi chuỗi `Find` dưới đây đã kiểm là **duy nhất** trong tệp:
     - **NC-1 "rỗng ⇒ đỏ"**: `if ($ds.So -eq 0) {` → `if ($false) {` ⇒ `CA18/CA21` đỏ.
     - **NC-2 "1/N đỏ ⇒ đỏ"**: `$ma = if ($coViPham) { 1 }` → `$ma = if ($false) { 1 }` ⇒ `CA17/CA22` đỏ.
     - **NC-3 "chưa ký ⇒ đỏ"**: trong nhánh `MergeMain`, `$_.KetLuan -eq 'Đã duyệt'` → `$_.KetLuan -eq 'Đã duyệt' -or $true`
       ⇒ `CA2`/`CA17` đỏ; khôi phục xanh.
     - **NC-4 "phân biệt hoa-thường"**: `return ($nguon -cmatch '^tich-hop/')` → `return ($nguon -match '^tich-hop/')`
       ⇒ `CA19 Tich-Hop/ui` đỏ.
     - **NC-5 "dot méo ⇒ đỏ" (luật mới)**: `if (-not [string]::IsNullOrWhiteSpace($ds.Loi)) {` → `if ($false) {`
       ⇒ `CA23` đỏ; khôi phục xanh.
   - Không được dùng "test xanh" thay review: cổng đỏ→xanh của NC phải là **chạy thật sau commit**, ghi số dòng.

graph: codegraph_explore "Kiem-CongPrGop Lay-DanhSachWpXong Test-LaPrGop Giai-CheDo probe-cong-tai-lieu.ps1" -> đồ thị KHÔNG index `.ps1` (trả ký hiệu C#/TS không liên quan); `gitnexus query "Kiem-CongPrGop …"` -> `processes: []`, index trễ 483 commit. Kết luận code lấy từ **đọc nguyên văn toàn bộ hàm** (`tools/probe-cong-tai-lieu.ps1:590-771`, `:959-1122`, `:1125-1183`) + `git diff` 3 tệp + `grep` caller + tự tính tập WP từ state.

## Kết luận

`U52-b7` hiện thực đúng `D-422` ② ở cả ba tệp: PR gộp chỉ kích hoạt với `main` + `^tich-hop/` (hoặc local trên nhánh
`tich-hop/*` khi không có env), danh sách WP lấy từ `agents/state/phien-*.json` và hôm nay đúng 20 WP, một WP đỏ/rỗng/
`dot` méo đều đỏ, `exit 2` vẫn fail-closed, nhánh khác giữ hành vi `Code` cũ, không nới cổng, không sửa
`ci.yml`/`cong-tai-lieu.yml`. Sau khi QA vá: **P1 = 0 · P2 đã vá = 0 · P3 còn 2** (log đỏ cắt 20 dòng — #2; Y12 so
khớp nguyên văn — #4), đều không chặn merge. Điều kiện còn lại (không thuộc diff): QA chạy **negative control 5 ca** ở
khuôn trên và ghi bằng chứng vào `docs/tests/UI-52-testplan.md` trước khi U52-b7 được đánh `xong`.

VERDICT: PASS

# Review code `UI-52` — phiên N198, hàng `U52-b7` (chế độ PR gộp ở bước [6])

- Nhánh: `feat/ui-wp52-ci-linux` · head `94ace76` (commit `812e01e` + `94ace76`) · tệp review/registry/testplan là
  thay đổi làm việc chưa commit; **mã 3 tệp đã commit**.
- Hợp đồng đối chiếu: `D-422` ② (`docs/nhanh/decisions.md:450`) + hàng `U52-b7` (`docs/agents/bang-phien-ui-2.md:45`);
  bất biến `CLAUDE.md` §3/§5, `D-418`, `D-410` ①(3), `D-212` (i).
- Phạm vi review (trạng thái mã hiện tại, `git diff 8d8933c -- tools/…`): `tools/probe-cong-tai-lieu.ps1` (+406/−14) ·
  `tools/kiem-tat-ca.ps1` (+18/−6) · `tools/test-cong-kiem.ps1` (+112/−2) = **536 dòng thêm / 22 dòng bớt** trong 3 tệp
  công cụ (dưới trần ~600).
- Bỏ qua theo giao (registry ORCH, ngoài phạm vi): `agents/state/phien-ui-2.json`, `docs/agents/bang-phien-ui-2.md`.
- **Ghi chú thay thế:** review N196 (hàng `U52-b6`, mask ảnh `#20 report/inventory`) đã bị **thay** bởi tệp này;
  nội dung N196 không còn hiệu lực cho `U52-b7`.
- REV **không chạy lại cổng nặng** (vai chỉ đọc; hook `guard-shell.mjs` chặn `pwsh`/`node`). Phần kiểm của REV là
  **kiểm tĩnh độc lập**: đọc đủ diff + toàn văn hàm mới, `grep` toàn bộ caller, tự tính lại tập WP từ 4 tệp
  `agents/state/phien-*.json`, đọc `ci.yml` (bước upload artifact) và các dòng NC trong testplan. Số đo thực thi lấy
  từ ORCH và đã đối chiếu chỗ có thể kiểm tĩnh (xem dưới).

## Cập nhật sau review (N198b — QA vá 2 phát hiện + bổ sung 3 ca; đã commit `94ace76`)

1. **P2 #1 (dot méo) — ĐÃ VÁ.** `Lay-DanhSachWpXong` trả thêm `Loi`; hàng `status=xong` có `dot` chứa `wp`
   (không phân biệt hoa-thường) nhưng không khớp `^WP-\d{1,3}$` (vd `wp-52`, `"WP-52 "`) ⇒ `Loi` + danh sách rỗng
   (`tools/probe-cong-tai-lieu.ps1:671-677`); `Kiem-CongPrGop` thấy `Loi` ⇒ `Ma=1` + in lý do (`:730-737`). Rác hợp lệ
   `A/B/C/U/-` không chứa `wp` vẫn bị bỏ qua. Bằng chứng: **CA23** (`wp-52` ⇒ `Loi`, `So=0`, `Kiem-CongPrGop` exit 1)
   và **CA24** (`WP-52` hợp lệ ⇒ `So=1`, `DanhSach=52`).
2. **P3 #3 (local tên nhánh) — ĐÃ VÁ.** `Test-LaPrGop` nay có nhánh **thuần local** (cả `BaseRef` và `HeadRef` rỗng)
   ⇒ `NhanhHienTai -cmatch '^tich-hop/'` (`tools/probe-cong-tai-lieu.ps1:622-625`). CA19 có thêm ca: base+head rỗng +
   `tich-hop/ui` ⇒ true; + `feat/x` ⇒ false; vẫn giữ ca base rỗng + head `tich-hop/ui` ⇒ false (không nới nhầm).
   ORCH đã chạy thật trên nhánh tạm `tich-hop/ui-lab` (không env, `-CheDo Auto`) ⇒ **TONG: 20/20 WP DAT, exit 0**;
   nhánh tạm đã xoá, về `feat/ui-wp52-ci-linux`.
3. **Số ca:** `-TuKiem` **39 → 46 → 49**; `grep -c "^\s*Ca '"` = **49**; sàn `-ge 49` (`:1132`); **49/49 DAT, exit 0**.
   Thêm **CA25/CA26/CA27** (`:1114-1126`) bịt lỗ hổng "**có dòng nhưng chưa ký**" mà NC-3 lượt đầu làm lộ ra:
   dòng `Chưa` + Người ký rỗng ⇒ 1 · `Đã duyệt` + Người ký rỗng ⇒ 1 · `Chưa` + có người ký ⇒ 1. Đây là lỗ hổng của
   **bộ ca**, không phải của logic `Kiem-Cong` (logic vẫn đúng); bộ ca nay phủ cả 3 tổ hợp sai.
4. **Negative control — ĐÃ CHẠY đủ 5 ca** (trên bản commit `94ace76`, qua `tools/agents/negative-control.ps1`):
   `NC-UI52-B7-1…5` lần lượt tại `probe:738` (bỏ guard danh sách rỗng ⇒ CA18 đỏ), `:766` (bỏ tổng hợp vi phạm ⇒ CA17
   đỏ), `:579` (bỏ guard người ký rỗng ⇒ CA26 đỏ), `:633` (bỏ phân biệt hoa-thường ⇒ CA19 đỏ), `:671` (bỏ luật `dot`
   méo ⇒ CA23 đỏ). Mỗi ca **exit 1 (đỏ) → khôi phục → exit 0 (xanh)**, đã ghi 5 dòng `NC-UI52-B7-1..5` vào
   `docs/tests/UI-52-testplan.md:236-240`; checker `-Kind testplan -Srs docs/ui/11-ci-linux.md` **DAT**. Điều kiện
   "phải có negative control đỏ→xanh" của `U52-b7` nay **đã đóng**.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | Đúng `D-422` ②: `Auto` (mặc định) = PR gộp `tich-hop/*`→`main` ⇒ `PrGop`; nhánh khác ⇒ `Code` cũ (thêm nhánh thuần local theo tên nhánh). `PrGop` lấy tập `dot` của hàng `status=xong`, chạy `MergeMain` từng WP; rỗng ⇒ `1`; `dot` méo ⇒ `Loi` ⇒ `1` (fail-closed); tổng hợp `1 > 2 > 0` đúng mô tả. `-CheDo PrGop` tường minh ngoài ngữ cảnh / kèm `-WP` ⇒ `1` (không coi là "không áp dụng"). Biên `exit 2` vẫn bị bước [6] coi là ĐỎ. Không có lệch hợp đồng cần `docDeviation`. |
| B. Tiền, tồn kho, dữ liệu | N/A — 0 `.cs`, 0 migration, 0 đổi sản phẩm; diff chỉ 3 tệp công cụ `tools/**`. |
| C. Bảo mật & multi-tenant | N/A — không đổi quyền/tenant/secret/token; không chạm `ci.yml`, `cong-tai-lieu.yml`, branch protection. `[Authorize]`/tenant filter không bị chạm. |
| D. Test & vận hành | `-TuKiem` **49 ca** (`grep -c` = 49; sàn `-ge 49`), gồm **30 ca mới**: danh sách WP lọc rac/dedupe/sort · PR gộp xanh · 1/N đỏ · rỗng đỏ · state JSON hỏng ⇒ rỗng · `dot` méo ⇒ `Loi`/rỗng/đỏ (CA23) · `dot` chuẩn vẫn nhận (CA24) · **"có dòng nhưng chưa ký" (CA25–CA27)** · `Test-LaPrGop` (hoa-thường, `refs/heads/`, fallback head, **thuần local**) · `Giai-CheDo` · tổng hợp `2`. Harness thêm Y10/Y11/Y12; Y10 ghim đúng tập 20 WP. Tập WP tự tính lại từ repo = **16,17,18,22,23,24,25,26,41–52 (20)**, khớp `D-422` ②. 5 NC đã chạy đỏ→xanh (`NC-UI52-B7-1..5`, testplan `:236-240`). `Auto` defaults: mọi caller trong repo đều truyền `-CheDo` tường minh (`kiem-tat-ca.ps1` → `Auto`; `cong-tai-lieu.yml` → `MergeMain`; skill/docs → `Code`; harness → `Code`/`Auto`/`PrGop`) ⇒ **không caller nào bị đổi hành vi ngoài PR gộp**. Không đổi `ci.yml`: `git status` chỉ tệp review/registry/testplan (mã đã commit). |

**Đối chiếu số đo ORCH (không tin lời, kiểm được chỗ nào kiểm tĩnh):**
- `probe -TuKiem` **49/49 exit 0** — khớp số `Ca` đếm được (49) và sàn `-ge 49`.
- `Auto` + env `main`/`tich-hop/ui` ⇒ 20/20 — khớp tập WP tự tính từ 4 tệp state; **WP-52 có hàng trong `07`
  §WP-15+** (`07-ke-hoach-trien-khai.md:776` ghi "Không có tài liệu feature") nên `MergeMain` trả 0, không rơi vào `2`.
- Thuần local trên `tich-hop/ui-lab` (không env) ⇒ 20/20, exit 0 — đúng nhánh mới của `Test-LaPrGop`.
- `Auto` + env `main`/`feat/x` ⇒ chọn `Code`; `-CheDo PrGop` ngoài ngữ cảnh ⇒ exit 1 — đúng `Giai-CheDo`.
- 5 NC: mỗi ca `exit 1` khi đột biến, `exit 0` khi khôi phục — khớp 5 dòng đã ghi trong testplan.
- Harness 69/70, Y1 đỏ là **nợ có sẵn** (2 launcher gitignored, `D-339`); Y9–Y12 xanh.
- Baseline build 0 error/9 warning, unit 2691/2691, link/hooks/mermaid xanh — không tệp sản phẩm nào đổi nên baseline giữ nguyên.

## Phát hiện

| # | Mức | File:dòng | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 (đã vá) | `tools/probe-cong-tai-lieu.ps1:671-677`, `:730-737` | (Lượt 1) `dot` "gần đúng" (`WP-52 ` có khoảng trắng cuối, `wp-52` chữ thường) bị **bỏ âm thầm** ⇒ lỗ fail-open cho riêng WP đó. **Đã vá:** trả `Loi` + rỗng ⇒ `Kiem-CongPrGop` `Ma=1` + in lý do; rác hợp lệ `A/B/C/U/-` vẫn bỏ qua; CA23/CA24 phủ cả hai chiều. | Không cần làm thêm; CA23/CA24 là ca chống hồi quy của luật này. |
| 2 | P3 (chưa vá — nợ) | `tools/kiem-tat-ca.ps1:313-315` | Bước [6] khi đỏ chỉ in **20 dòng cuối** của `cong-tai-lieu.log`; log `PrGop` dài ~2–5 dòng/WP × 20 WP nên **WP đỏ sớm bị cắt khỏi console CI**. Không làm sai verdict (log đầy đủ vẫn nằm trong artifact `bang-chung-<sha>/tools/_tam-kiem/*.log`, bước 13 `if: always()`, `ci.yml:312-318`, và `throw` in đường dẫn log). | Lọc dòng lỗi thay vì cắt đuôi: in các dòng khớp `DO \(exit`, `KHONG XAC DINH`, `TONG`, `KET QUA`. Không đổi exit/ngưỡng. |
| 3 | P3 (đã vá) | `tools/probe-cong-tai-lieu.ps1:616-626` | (Lượt 1) Chạy local trên `tich-hop/ui` không export env vẫn rơi về `Code` (trái câu "local: tên nhánh" của `D-422` ②); detector Y9 dùng luật khác `Test-LaPrGop`. **Đã vá:** nhánh thuần local (cả hai ref rỗng) dùng tên nhánh; CA19 + chạy thật `tich-hop/ui-lab` 20/20 xác nhận. | Khi sửa `test-cong-kiem.ps1` lần sau, cân nhắc cho Y9 gọi lại đúng `Test-LaPrGop` thay vì giữ bản sao luật (hiện chỉ lệch ở ca biên base đặt/head rỗng — không chặn). |
| 4 | P3 (chưa vá — nợ) | `tools/test-cong-kiem.ps1:1443-1444` | Chốt tĩnh Y12 so khớp **nguyên văn** `Contains("'-CheDo', 'Auto'")` / `Contains("'-CheDo', 'Code'")`; một lần format lại vô hại (`'-CheDo','Auto'`, xuống dòng đối số, dùng biến) sẽ làm Y12 đỏ dù hành vi đúng. Đỏ là hướng an toàn (không fail-open), nhưng là ma sát bảo trì. | Khớp regex chịu khoảng trắng (`-CheDo['"]?\s*,\s*['"]Auto`), hoặc kiểm bằng hành vi (chạy probe trong ngữ cảnh PR gộp như Y10 đã làm). |

## Trả lời câu hỏi bắt buộc

1. **`Auto` là mặc định mới — có caller nào bị đổi hành vi ngoài PR gộp không? KHÔNG.** Caller trong repo:
   `tools/kiem-tat-ca.ps1:292-293` (nay `-CheDo Auto` tường minh), `.github/workflows/cong-tai-lieu.yml:41`
   (`-CheDo MergeMain` tường minh — giữ nguyên; `D-422` ④ cho phép workflow đó đỏ), `.claude/skills/**` và
   `docs/**` đều gọi `-CheDo Code -WP …` tường minh. Không có lời gọi nào **bỏ trống** `-CheDo`. Người chạy tay
   không `-CheDo` trên nhánh feat/push `main` vẫn nhận `Code`; chỉ PR gộp hoặc **local trên nhánh `tich-hop/*`**
   mới chọn `PrGop` — đúng ý `D-422` ("local: tên nhánh" nay đã hiện thực).
2. **Tổng hợp `1 > 2 > 0`, rỗng ⇒ 1: KHÔNG có chỗ nào coi `2` là xanh.** `probe-cong-tai-lieu.ps1:767` (và mô tả
   `:721`) trả `2` khi có WP không xác định và không có WP vi phạm; `kiem-tat-ca.ps1:308-311` ném lỗi riêng cho `exit 2`
   ("KHONG XAC DINH DUOC … fail-closed"). Rỗng trả `1` (`probe:739-746`), `dot` méo trả `1` (`:730-737`), không phải `0`.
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
   - **Negative control đã chạy đủ 5 ca** trên bản commit `94ace76`, bằng `tools/agents/negative-control.ps1`,
     `-TestCommand "pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem"`; mỗi ca **exit 1 → khôi phục → exit 0**,
     bằng chứng 5 dòng `NC-UI52-B7-1..5` trong `docs/tests/UI-52-testplan.md:236-240` (checker `-Kind testplan` DAT):
     - **NC-1 "rỗng ⇒ đỏ"**: bỏ guard `if ($ds.So -eq 0) {` ⇒ CA18 đỏ (`probe:738`).
     - **NC-2 "1/N đỏ ⇒ đỏ"**: bỏ tổng hợp vi phạm (`$ma = if ($coViPham) { 1 }`) ⇒ CA17 đỏ (`probe:766`).
     - **NC-3 "chưa ký ⇒ đỏ"**: bỏ điều kiện người ký (`$_.KetLuan -eq 'Đã duyệt' -and …`) ⇒ CA26 đỏ (`probe:579`).
       📌 Lượt đầu NC-3 **không** làm test đỏ vì bộ ca chỉ có "không tệp/không dòng"; QA đã thêm **CA25/CA26/CA27**
       bịt lỗ hổng "có dòng nhưng chưa ký" rồi chạy lại — đây đúng là giá trị của negative control: nó lộ **bộ ca**
       thiếu, không phải logic sai.
     - **NC-4 "phân biệt hoa-thường"**: đổi `-cmatch` thành `-match` (`probe:633`) ⇒ CA19 `Tich-Hop/ui` đỏ.
     - **NC-5 "dot méo ⇒ đỏ"**: bỏ luật `dot` méo (`probe:671`) ⇒ CA23 đỏ.
   - Không dùng "test xanh" thay review: cả 5 NC là **chạy thật sau commit**, có số `exit` đỏ→xanh trong testplan.

graph: codegraph_explore "Kiem-CongPrGop Lay-DanhSachWpXong Test-LaPrGop Giai-CheDo probe-cong-tai-lieu.ps1" -> đồ thị KHÔNG index `.ps1` (trả ký hiệu C#/TS không liên quan); `gitnexus query "Kiem-CongPrGop …"` -> `processes: []`, index trễ 483 commit. Kết luận code lấy từ **đọc nguyên văn toàn bộ hàm** (`tools/probe-cong-tai-lieu.ps1:590-772`, `:960-1136`, `:1138-1193`) + `git diff 8d8933c` 3 tệp + `grep` caller + tự tính tập WP từ state.

## Kết luận

`U52-b7` hiện thực đúng `D-422` ② ở cả ba tệp: PR gộp chỉ kích hoạt với `main` + `^tich-hop/` (hoặc local trên nhánh
`tich-hop/*` khi không có env), danh sách WP lấy từ `agents/state/phien-*.json` và hôm nay đúng 20 WP, một WP đỏ/rỗng/
`dot` méo đều đỏ, `exit 2` vẫn fail-closed, nhánh khác giữ hành vi `Code` cũ, không nới cổng, không sửa
`ci.yml`/`cong-tai-lieu.yml`. Sau khi QA vá + bổ sung: **P1 = 0 · P2 đã vá = 0 · P3 còn 2** (log đỏ cắt 20 dòng — #2;
Y12 so khớp nguyên văn — #4), đều không chặn merge. **Negative control đã đóng:** 5 ca đỏ→xanh trên `94ace76`, bằng
chứng trong `docs/tests/UI-52-testplan.md`; `-TuKiem` 49/49. Không còn điều kiện chặn nào thuộc diff này.

VERDICT: PASS

---

## U52-b8 (N199, D-423)

- Nhánh `feat/ui-wp52-ci-linux` · phạm vi `git diff 6c3b255..HEAD`: **13 tệp / +499 −14** (dưới trần ~600) — 3 commit
  `8427685` (helper + 3 form + harness + test + `D-423` + registry), `b3173b7` (bằng chứng NC trong testplan),
  `1044c8d` (bằng chứng E2E trong deploy doc).
- Hợp đồng: `D-423` (`docs/nhanh/decisions.md:451`) + `D-422` ③ + hàng `U52-b8` (`docs/agents/bang-phien-ui-2.md:46`);
  vùng ghi `.claude/scopes.json` (`fe` → `apps/admin-web/lib|components`; `qa` → `e2e|test`; `rev` → `docs/reviews/*-review.md`).
- REV **không chạy lại cổng nặng** (vai chỉ đọc, `guard-shell.mjs` chặn `pwsh`/`node`). Số đo thực thi dưới đây lấy từ
  ORCH nhưng **đã đối chiếu tĩnh/log**: đếm ca, đọc log E2E thật, đọc nguyên văn helper + harness, kiểm caller bằng đồ thị.

### Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng `D-423` | `dieuHuongSauKhiTao` (`lib/navigation.ts:38-61`) đúng mô tả: chụp `pathname` **nguồn** → `router.push(href)` → **một** `window.setTimeout`; callback **chỉ** `window.location.assign(href)` khi `window.location.pathname === pathnameNguon` (dòng `:57`); pathname đã đổi ⇒ no-op (không cướp điều hướng). `timeoutMs` mặc định **3 000** < `expect.timeout` **15 000** (`playwright.config.ts`); không đổi `timeout` 60 000/`retries` 1/không `--update`/không `skip`. Áp đúng **3** form (`BillForm.tsx:261`, `PromotionForm.tsx:101`, `TemplateForm.tsx:81`); đồ thị xác nhận đúng 3 call site sản phẩm, không còn `router.push` trực tiếp trong 3 form. Không có lệch hợp đồng cần `docDeviation`. |
| B. Tiền, tồn kho, dữ liệu | N/A — 0 `.cs`, 0 migration, 0 gói; không chạm tiền/tồn. POST tạo phiếu/kho vẫn là một cửa server (không bịa trạng thái); hard-nav tải lại trang server-render. |
| C. Bảo mật & multi-tenant | Không đổi quyền/tenant/secret/token. Không log/gửi bí mật; `href` là đường dẫn nội bộ dựng từ `id` server trả (bắt đầu bằng `/`); không gọi API production. Không đổi `schema.d.ts`, backend, `.github/workflows/ci.yml`, branch protection, `package.json`/`pnpm-lock.yaml` (diff chỉ 13 tệp nêu trên). |
| D. Test & vận hành | **Số ca tăng 162 → 175** (tự đếm: `test/` 140 + `lib/notification` 20 + `lib/promotion` 15 = **175**; **12** tệp = 10 `test/` + 2 `lib/`, khớp testplan §9.3). `navigation.test.ts` 4 ca (SSR không `assign`; pathname nguồn ⇒ `assign` đúng 1 lần ở 3 000 ms; pathname đổi ⇒ không `assign`; `timeoutMs` 500 nổ ở 500 không ở 499). `tao-kho-idempotent.test.ts` 9 ca (đúng 403+0003; 403 mã khác; mã gần giống; 401/400/500; body không JSON; khớp `code` chính xác). Hai NC `NC-UI52-B8-1/2` có dòng thật `exit 1 (do) -> khoi phuc -> exit 0 (xanh)` (`docs/tests/UI-52-testplan.md:241-242`) và §9.4 nêu đúng dòng đột biến (`navigation.ts:57`, `api.ts:125`) — đã đối chiếu dòng hiện tại khớp. `taoKho` (`api.ts:141-156`) **chỉ** nhận `403` + `maLoiAbp(raw) === "eCommerce:Inventory:0003"`; 403 khác/mã khác/body lỗi/không thấy kho ⇒ **ném lại** lỗi gốc; `timKhoTheoMa` so `===` (không `includes`). `GET /api/app/warehouse` trả `List<WarehouseDto>` (mảng — `WarehouseAppService.GetListAsync`), nên cast `KhoDto[]` đúng; `BusinessException` của ABP ⇒ 403 (khớp trace CI). |

**Đối chiếu bằng chứng ORCH (không nhận lời khai suông):**
- Hai log tồn tại, đọc được: `artifacts/agents/n199-e2e-r1.log` **832 dòng**, `r2.log` **773 dòng**; mỗi log có **8** dòng `✓`
  và kết thúc `8 passed (3.4m)` / `8 passed (1.3m)` — khớp §16.2. `03-nhap-kho` **14.3 s** / **11.5 s** — khớp bảng §16.2.
- `grep "Inventory:0003"` cả hai log = **0**; không có dòng `retry`/`flaky` ⇒ không dùng `retries:1` để che lỗi.
- `runId` trong log `20261206053445334` / `20261206053924643` khớp mã kho §16.2.
- 14 `loading.tsx` (`find apps/admin-web/app -name loading.tsx` = 14) — khớp `D-423` ①(1).
- `git status` sạch trước review; `git diff --stat` chỉ 13 tệp, không tệp cấm nào.

### Phát hiện

| # | Mức | File:dòng | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | `apps/admin-web/lib/navigation.ts:54-60` | Timer không lưu id/không `clearTimeout` (không có effect cleanup). Hệ quả hẹp: nếu người dùng rời đi rồi **quay lại đúng pathname nguồn** trong cửa sổ 3 s (vd bấm Back về `/…/new`), callback vẫn hard-nav ra trang chi tiết. Không phải lỗi mới của luồng chính (soft-nav commit ⇒ pathname khác ⇒ no-op). | Cân nhắc lưu timer id + `clearTimeout` khi unmount, hoặc kiểm thêm `window.location.href` nguồn (không chỉ pathname). Không chặn merge. |
| 2 | P3 | `apps/admin-web/e2e/support/api.ts:141-156` | Nhánh idempotent của `taoKho` (403 → `GET` → khớp `code`) **không được chạy** trong 2 lượt E2E (DB drop/create mỗi lượt — §16.2 ghi trung thực) và không có test nào gọi `taoKho` (Vitest chỉ test hàm thuần). Nếu nối dây sai, hành vi xấu nhất = ném lại 403 như **trước** bản vá, không phải lỗi mới. | Thêm 1 ca E2E retry có dữ liệu cũ, hoặc tách phần "403 → tra kho" thành hàm nhận `Response` giả để unit-test. Ưu tiên thấp. |
| 3 | P3 | `apps/admin-web/e2e/support/api.ts:150` | `timKhoTheoMa(ds, code)` so `code` **nguyên bản**, trong khi server `CreateAsync` lưu `input.Code.Trim()`. Caller hiện dựng mã không có khoảng trắng nên không kích hoạt; nếu sau này có, nhánh idempotent sẽ không khớp và ném lại 403. | So `code.trim()` ở điểm tra (hoặc trim ở đầu `taoKho`) và thêm ca tương ứng. |
| 4 | P3 | `docs/agents/bang-phien-ui-2.md:46`, `agents/state/phien-ui-2.json` (hàng `U52-b8`) | Hàng vẫn ghi vai `qa · be · ops · rev` và `ghiChu: "D-422"`, chưa phản ánh `D-423` thay `be` bằng `fe` và là quyết định của hàng này. Chỉ là đồng bộ tài liệu, không ảnh hưởng mã. | Cập nhật cột vai/`ghiChu` sang `qa · fe · ops · rev` + `D-423` khi đóng hàng (hoặc để ORCH cập nhật lúc `done`). |
| 5 | P3 | `BillForm.tsx:264-266`, `PromotionForm.tsx:104-105`, `TemplateForm.tsx:84-85` | `finally { setDangGui(false) }` chạy ngay sau khi gọi helper ⇒ trong cửa sổ 3 s (đúng lúc transition bị kẹt) nút Lưu bật lại, người dùng có thể submit lần hai. Đây là hành vi **có sẵn từ trước**; helper chỉ rút ngắn thời gian kẹt, không tạo lỗi mới. | Cân nhắc giữ `dangGui=true` đến khi `assign`/unmount (hoặc chuyển `setDangGui(false)` ra khỏi `finally` ở nhánh thành công). Không chặn merge. |
| 6 | P3 | `apps/admin-web/components/inventory/BillActions.tsx:75` | Còn điểm `router.push` **sau mutation** (huỷ phiếu) ngoài 3 form — cùng lớp rủi ro reconciler. `D-423` cố ý giới hạn phạm vi 3 form tạo mới; không có bằng chứng luồng này kẹt. | Theo dõi ở `U52-n1`/WP sau; nếu gặp lại triệu chứng URL kẹt thì áp cùng helper. |

- **P1 = 0 · P2 = 0 · P3 = 6.** Không có phát hiện nào chạm tiền/tồn/quyền/idempotency ở tầng **sản phẩm** theo nghĩa
  chặn merge: lỗi duy nhất liên quan idempotency là **harness** và hướng hỏng của nó là "về hành vi cũ" (#2).
- Ghi nhận nợ môi trường: `pnpm build` trên Windows exit 1 **chỉ** ở copy output `standalone` EPERM symlink
  (`D-335`/`D-410`); compile/prerender xanh và **Linux container** (môi trường thẩm quyền) build xanh — không phải lỗi diff.

graph: codegraph_explore "dieuHuongSauKhiTao" -> def `apps/admin-web/lib/navigation.ts:38-61`, đúng **3** call site sản phẩm (`BillForm.tsx:261`, `TemplateForm.tsx:81`, `PromotionForm.tsx:101`) + 4 site test; codegraph_explore "taoKho laLoiMaKhoDaTonTai maLoiAbp timKhoTheoMa goiKemLoi" -> flow `taoKho → laLoiMaKhoDaTonTai → maLoiAbp`, `taoKho` có 3 caller (`03-nhap-kho.spec.ts`, `visual/support/fixtures.ts`, `api.ts`); `gitnexus context "dieuHuongSauKhiTao"` -> không thấy (index trễ 489 commit) nên dùng codegraph + đọc nguyên văn.

## Kết luận `U52-b8`

`D-423` được hiện thực **đúng và tối thiểu**: helper chỉ hard-nav khi pathname **chưa** đổi (không cướp điều hướng),
`timeoutMs` 3 000 < `expect.timeout` 15 000, áp đúng 3 form, không tăng retry/nới ngưỡng/bỏ ca; `taoKho` chỉ nuốt **đúng**
`403 + eCommerce:Inventory:0003` và khớp `code` chính xác, mọi trường hợp khác ném lại. Số ca **162 → 175** (đếm khớp),
2 negative control đỏ→xanh có dòng thật, bằng chứng E2E **8/8 hai lượt** đọc được từ log (3,4 m / 1,3 m; 0 `Inventory:0003`;
không retry). Không đổi backend/`ci.yml`/lock/schema. **Không có P1/P2**; 6 ghi nhận P3 không chặn merge.

VERDICT: PASS

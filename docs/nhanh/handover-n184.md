# Handover N184 — WP-52 / hàng `U52-2` (chuỗi `ui-2`, U2 dựng) — XONG (2 lượt route + 2 lượt story sạch)

> Phiên `N184` · chuỗi `ui-2` · WP-52 · hàng `U52-2` (`ops · qa`) · nhánh `feat/ui-wp52-ci-linux`
> (đỉnh trước phiên `588f847`) · ngày 04/12/2026.
> Tiếp phiên `N183` (sinh 236 PNG) đang DỞ DANG. Kết quả: `D-409` xử lý ca `#13`; **2 lượt route + 2 lượt story
> sạch liên tiếp ĐẠT**. `hang.vai` = `ops · qa`; `buoc` = `U2 dựng`; phạm vi = sinh/kiểm 236 PNG Linux + deploy doc.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh |
|---|---|---|
| Điều kiện vào | **XANH** — WP-52 không có mã tài liệu | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` → exit 0 |
| Baseline link | **PASS** — 490 tệp · 1 530 link · 3 231 backtick · **0** chết | `pwsh -File tools/kiem-link-tai-lieu.ps1` → exit 0 |
| Baseline mermaid | **214 khối · 0 lỗi** | `npm --prefix tools run check:mermaid` → exit 0 |
| Baseline hooks | **49/49 pass** | `node --test .claude/hooks/test/hooks.test.mjs` → exit 0 |
| `decider` | **`D-409`** TẠM CHỐT (M2): chẩn đoán ca `#13` do `<select name="warehouseId">` lấy max-content của option mang `runId` (`.ui-input{width:100%}` lấn `w-[200px]`); chọn `style` test-only ép `width:200px!important` + sinh lại **1 PNG** + BR-05 thành **2 hunk** | `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` → **DAT** (exit 0) |
| `qa` — sửa spec | **1 hunk**: ca `#13` thêm `style: "main form select[name='warehouseId']{width:200px!important}"` (+ comment D-409); giữ `mask thead`, `kiem`; không đụng ca khác | `git diff` = +2 dòng; `playwright test --list` route = **92** |
| `qa` — sinh lại #13 | **1 PNG** đổi (`13-pos-bill-list.png`, 68 674 B); `git status __screenshots__` = **1 `M`**; ảnh vẫn trong 236 | `--update-snapshots -g "13 pos/bill/list"` → 1 passed; `git ls-files` = **236** |
| `qa` — kiểm sạch #13 | **1 passed (19,9 s)** cùng trạng thái DB | `playwright test -c ...visual.config.ts -g "13 pos/bill/list"` |
| `ux` — tài liệu | BR-05 = **rỗng TRỪ đúng 2 hunk** (`#5` D-408, `#13` D-409); §3.1.1 + §4.2 thêm D-409; giữ BR-04/BR-06 | `kiem-link` PASS · mermaid 214/0 |
| `ops` — route lượt 1 | **92 passed (6,6 phút)**, exit 0; trước đó reset DB + `FLUSHALL` + DbMigrator + E2E **8/8** (53,2 s) | `-CheDo Chay -Phase kiem-route` (detached) + `TrangThai` |
| `ops` — route lượt 2 | **92 passed (6,7 phút)**, exit 0; reset DB + `FLUSHALL` + E2E **8/8** (52,3 s) xen giữa | như trên |
| `ops` — story lượt 1 | **386 passed (13,5 phút)**, exit 0 | `-Phase kiem-story` |
| `ops` — story lượt 2 | **386 passed (13,6 phút)**, exit 0 | `-Phase kiem-story` |
| Bất biến ảnh | Sau `CopyRa`: `git status --porcelain -- …/__screenshots__/` = **đúng 1 `M`** (#13 D-409); **235 ảnh còn lại byte-identical** qua 4 lượt; 0 `A`/`D` | `pwsh -File tools/sinh-anh-linux.ps1 -CheDo CopyRa` |
| Axe | route: `tong.dem.critical=0`, `soRouteBoQua=0`; matrix: `tong.tongDem.critical=0`, `soRouteBoQua=0`, `soLuotBoQua=0` (serious 20 = nợ `D-405` ②, không phải P1 U52-2) | `artifacts/agents/sinh-anh-linux/run/axe-*.json` |
| Cổng nhẹ `kiem-tat-ca.ps1` | **exit 1** — chỉ bước [15] `test-cong` **62/63**, 1 đỏ **Y1** (2 launcher local `tools/ecommerce-{start,run-chung}.ps1` nằm trong `.git/info/exclude`); các bước khác xanh: build **0 lỗi**/mốc 134 tệp · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck **0** · lint **0 lỗi/1 warn** · contrast 28/28 · storybook 12,8 s · i18n **1661=1661** · `gen:api` **0 diff** · DB **25/25** · bundle bỏ qua Windows (`D-335`) | `pwsh -File tools/kiem-tat-ca.ps1` (detached) |
| Chứng minh Y1 là môi trường | Ẩn tạm **3 launcher local** (tiền lệ N127) ⇒ `test-cong` **57/57 DAT · 0 HỎNG**, exit 0; đã khôi phục nguyên vị | `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| Mã sản phẩm | **0 thay đổi** — `git diff f486072 -- playwright.visual.config.ts playwright.story.config.ts support/manhinh.ts` **rỗng**; `app/components/lib/packages` **rỗng**; 0 `.cs`, 0 migration, 0 lockfile | `git diff --stat` |

## 2. Chưa xong / cắt giữa

- **Không còn phần dở của `U52-2`.** DoD đạt: route **92/92 ×2** + story **386/386 ×2** exit 0, `git status` ảnh = **1 `M`** (#13) sau 4 lượt.
- Lưu ý trung thực: lần E2E đầu trước lượt route 1 (`e2e-n184-r1.log`) **5 failed** do trạng thái cũ; đã reset DB + `FLUSHALL` rồi chạy lại `e2e-n184-r1b.log` **8/8** trước lượt route 1 — lần lỗi đó **bị loại**, không dùng làm bằng chứng.
- `kiem-tat-ca.ps1` đỏ **duy nhất** ở Y1 do 2 launcher **local, không track** (`.git/info/exclude`) — không do phiên này; ẩn tạm thì **57/57 exit 0** (đã khôi phục). Chủ nợ: môi trường dev (tiền lệ `D-339`, U43-4/U50-2).

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`. DB `ecommerce_u52` (container `ecommerce-postgres`) được drop/create nhiều lần trong phiên, chỉ chứa fixture; **không chạm DB dev/production**. Lùi: `DROP DATABASE ecommerce_u52` (không có dữ liệu thật).

## 4. Quyết định mới

- **`D-409`** (TẠM CHỐT, `decider`, uỷ quyền M2; `reviewBefore = release`): ca `#13 pos/bill/list` thêm **một** dòng `style` test-only ép `select[name='warehouseId']` rộng `200px!important`; sinh lại **duy nhất** `13-pos-bill-list.png`; BR-05 của `docs/ui/11-ci-linux.md` thành **rỗng TRỪ đúng 2 hunk** (`#5` `D-408` + `#13` `D-409`). Điều kiện gỡ: CSS sản phẩm cố định bề rộng `<select>` (WP UI sau) hoặc có DB tất định (`U42-4`/`U51-n`). Đã ghi `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` nào khác trong phiên.

## 5. Nợ / rủi ro

1. **Nợ CSS sản phẩm (có chủ, WP UI sau):** `.ui-input{display:block;width:100%}` (`packages/ui/src/primitives/Input/Input.css:3-4`) lấn utility `w-[200px]`/`w-[150px]` của `<select>` trong `FormField` flex-column ⇒ select lấy max-content. Ảnh baseline hiện bị ép 200 px **chỉ trong test**; UI thật vẫn rộng theo nội dung. Gỡ `style` + sinh lại `#13` khi CSS cố định.
2. **`Y1` môi trường:** 3 launcher local trong `.git/info/exclude` làm `test-cong` 62/63. Không sửa cổng, không xoá tệp người dùng; trên worktree/CI sạch (không có launcher) cổng xanh 57/57.
3. **Story là cổng tay** (`D-405` ②): 207 ảnh story không vào CI; 2 lượt 386/386 là bằng chứng tay, không phải required check.
4. **Phép thử CI đầu tiên (`U52-n1`)** vẫn là phép thử chấp nhận (`D-405` ①(a)); 2 lượt sạch giảm mạnh rủi ro nhưng CI `ubuntu-latest` dùng image/engine khác image dẫn xuất — nếu đỏ do font/rasterization phải xử lý theo `D-405`.
5. **Môi trường còn chạy:** container `u52-sinh-anh` và image `ecommerce-sinh-anh-linux:u52` (5,1 GB) vẫn còn; DB `ecommerce_u52` ở trạng thái sau lượt story 2. Không xoá để phiên sau chạy tiếp `U52-3` nhanh.
6. `serious=20` ở matrix axe là **nợ kế thừa** (`D-405` ②), không phải P1 của `U52-2`; `U52-3 a11y` định nghĩa P1 = critical + serious.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-52 (hàng `U52-2` XONG) → mở hàng `U52-3`**

- `U52-3` (`qa · a11y · rev`): viết testplan UI-52 (thư mục `docs/tests/`, tạo mới ở `U52-3`) phủ BR của `docs/ui/11-ci-linux.md` (gồm BR-05 **2 hunk**, BR-06 một lượt sinh toàn bộ, BR-07 2 lượt sạch, BR-08 tập 236 ảnh); so ảnh Linux 0 lệch ngoài danh sách; axe `axe-summary.json` **critical = 0**; negative control đổi 1 pixel token ⇒ đỏ; `rev` PASS P1=0.
- Dùng lại môi trường: `docker ps` thấy `u52-sinh-anh`; quy trình tái lập ở `docs/ops/UI-52-deploy.md` §3 + §5.1 (sinh lại hẹp 1 ảnh); **không** chạy `-Phase sinh` (sẽ `--update` toàn bộ 92+386).
- **Không** làm lại: 236 PNG (`9328fb2`, `50499b0` + `D-409`), `D-408`, `D-409`, `UI-52-deploy.md`, BR-05.
- **Không** nới ngưỡng/bỏ ca; mask/style mới phải có `D-xx`.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `588f847` (đã có `9328fb2` 163 PNG, `50499b0` D-408 + ảnh #5). Commit đóng phiên N184 (spec `#13` + 1 PNG + `D-409` + `docs/ui` + `docs/ops` + state) nằm **trên** `588f847` — SHA thực: `git log -1`.
- **Đã push** `origin` (SHA thực: `git log -1`). **Chưa** đưa vào `tich-hop/ui` (chỉ FF ở hàng `U52-4`/`dong-wp` khi G6 xanh). **Chưa** có PR (PR xếp chồng mở cuối chuỗi / `U52-n2`).

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `decider` | 1 | 0 | `D-409` + hàng đợi xem lại; hook không đọc được khoá JSON dù báo cáo có (2 cảnh báo, 0 ảnh hưởng) |
| `qa` | 1 | 0 | sửa spec `#13` + sinh lại 1 PNG; cảnh báo "ngoài vùng `docs/ui`" do `ux` chạy **song song** — không phải ghi thật |
| `ux` | 1 | 0 | BR-05/§3.1.1/§4.2; cảnh báo "ngoài vùng `specs`" do `qa` chạy **song song** — không phải ghi thật |
| `ops` | 2 | 0 | chạm trần 30 turn khi đang poll story lượt 1; tiếp tục bằng `SendMessage`, hoàn tất 2 lượt route + 2 lượt story + deploy doc |
| **ORCH** | — | **0** | 0 tệp ngoài vùng; baseline, Docker/DB, chạy cổng, poll, commit |

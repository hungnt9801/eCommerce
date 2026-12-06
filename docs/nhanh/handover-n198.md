# Handover N198 — WP-52 / hàng `U52-b7` (chuỗi `ui-2`) — XONG: BƯỚC [6] HIỂU **PR GỘP** `tich-hop/*` → `main` (`D-422` ②)

> Phiên `N198` · chuỗi `ui-2` · WP-52 · hàng `U52-b7` (`loai=ui`, `buoc=U2 dựng`) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `8d8933c` · ngày 06/12/2026.
> Kết quả: bước [6] `tools/kiem-tat-ca.ps1` gọi probe bằng `-CheDo Auto`; probe có 4 chế độ
> `Auto` (mặc định) / `Code` / `MergeMain` / `PrGop`; PR gộp `tich-hop/*` → `main` chạy `MergeMain`
> cho **20 WP** lấy từ `agents/state/phien-*.json`. **49/49 ca tự kiểm · 20/20 WP DAT (CI-sim và local
> nhánh `tich-hop/*`) · 5 negative control đỏ→xanh · rev PASS P1=0**. **0** `.cs` · **0** migration ·
> **0** `ci.yml`/`cong-tai-lieu.yml` · **0** PNG · **0** `schema.d.ts`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline host | build **0 error / 9 warning** (240 s) · unit **2691/2691** (21 s) · link **PASS** (541 tệp · 1 573 link · 3 423 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi** · `test-cong-kiem.ps1 -ChiKiemMoc` **66/67** (Y1 đỏ do 2 launcher gitignored — nợ có sẵn `D-339`) | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` · `tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| Kiểm cuối sau docs | link **PASS** (542 tệp · 1 574 link · 3 428 backtick) · `check-agent-artifact -Kind review` **DAT** · `-Kind testplan -Srs docs/ui/11-ci-linux.md` **DAT** · `phien.ps1 check` **OK** · `phien.ps1 next` ⇒ **`U52-b8`** | `tools/kiem-link-tai-lieu.ps1` · `tools/agents/check-agent-artifact.ps1` · `tools/agents/phien.ps1 -Chuoi ui-2` |
| `qa` — probe (`tools/probe-cong-tai-lieu.ps1`) | Thêm `-CheDo Auto` (mặc định) / `Code` / `MergeMain` / `PrGop`; `Test-LaPrGop` (đích `main`, nguồn `^tich-hop/`; CI env / local nhánh; phân biệt hoa-thường); `Lay-DanhSachWpXong` (chỉ `dot` `^WP-\d{1,3}$`, dedupe/sort, fail-closed `Loi` khi `dot` méo); `Kiem-CongPrGop` (`MergeMain` từng WP; any 1 ⇒ 1, else any 2 ⇒ 2, else 0; rỗng ⇒ 1); `Giai-CheDo` | `-TuKiem` **49/49 DAT, exit 0** |
| `ops` — bước [6] + harness | `tools/kiem-tat-ca.ps1` bước 4a gọi `'-CheDo', 'Auto'` (thay `Code`), in `Che do thuc` + `KET QUA`/`TONG`; `tools/test-cong-kiem.ps1` thêm **Y10** (PR gộp 20/20), **Y11** (Auto ngoài ngữ cảnh = Code; PrGop ngoài ngữ cảnh = 1), **Y12** (chốt tĩnh bước 4a), sửa **Y9** ghim `-WP WP-52` trong ngữ cảnh PR gộp | `test-cong-kiem.ps1 -ChiKiemMoc` **69/70** (chỉ Y1 nợ có sẵn) |
| PR gộp — CI mô phỏng | `GITHUB_BASE_REF=main GITHUB_HEAD_REF=tich-hop/ui` + `-CheDo Auto` ⇒ **exit 0, TONG: 20/20 WP DAT**, đúng tập **16, 17, 18, 22–26, 41–52**; `-CheDo PrGop` ⇒ 20/20 | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Auto` |
| PR gộp — local đúng DoD | Nhánh tạm `tich-hop/ui-lab` (tại `8d8933c`, không env) + `-CheDo Auto` ⇒ **exit 0, 20/20 WP DAT**; xoá nhánh tạm, về `feat/ui-wp52-ci-linux` | `git branch tich-hop/ui-lab` · `git switch` · probe · `git branch -D` |
| Harness — 2 ngữ cảnh | Không env trên nhánh feat: **69/70**; env `main`/`tich-hop/ui`: **69/70**; Y9–Y12 **XANH** cả hai; đỏ duy nhất **Y1** (nợ có sẵn) | `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| Negative control | **5/5 DAT**: NC-B7-1 (rỗng ⇒ đỏ), B7-2 (1/N đỏ ⇒ đỏ), B7-3 (bỏ kiểm người ký ⇒ CA26 đỏ), B7-4 (không phân biệt hoa-thường ⇒ CA19 đỏ), B7-5 (bỏ fail-closed `dot` méo ⇒ CA23 đỏ); mỗi ca **exit 1 → khôi phục exit 0** | `tools/agents/negative-control.ps1 -File tools/probe-cong-tai-lieu.ps1 -TestCommand "pwsh … -TuKiem" -Testplan docs/tests/UI-52-testplan.md` |
| `rev` | **VERDICT: PASS · P1=0 · P2=0 · P3=2**; P2 #1 (`dot` méo) và P3 #3 (local tên nhánh) **đã vá trong phiên**; còn P3 #2 (log đỏ cắt 20 dòng) và P3 #4 (Y12 so khớp nguyên văn) là nợ P3 | `docs/reviews/UI-52-review.md`; `check-agent-artifact.ps1 -Kind review` **DAT** |
| Artifact máy | `-Kind testplan -Srs docs/ui/11-ci-linux.md` **DAT** (15/15 BR); `-Kind review` **DAT**; `kiem-link-tai-lieu.ps1` **PASS** | các checker |
| Phạm vi git | **3 tệp công cụ** (`probe-cong-tai-lieu.ps1` +407/−14; `kiem-tat-ca.ps1` +24/−4; `test-cong-kiem.ps1` +114/−4) + review + testplan + registry; **0** mã sản phẩm · **0** `.cs` · **0** migration · **0** gói/lock · **0** `ci.yml`/`cong-tai-lieu.yml` · **0** `schema.d.ts` · **0** PNG | `git diff --stat 8d8933c..HEAD` |
| `07` §13 | Thêm **một dòng** N198 có số đo | `docs/nhanh/07-ke-hoach-trien-khai.md` |

## 2. Chưa xong / cắt giữa

- **`U52-b7` đã hết việc agent.** Hàng kế là **`U52-b8`** (`D-422` ③): 403 `Inventory:0003` + `admin invalid credentials` ở job `e2e-playwright` trong khi bước 26 `cong-15-buoc` xanh 8/8 — chưa chẩn đoán.
- **Nợ P3 chưa vá (không chặn hàng):**
  1. `tools/kiem-tat-ca.ps1:313-315` — khi đỏ chỉ in **20 dòng cuối** log `PrGop`; WP đỏ sớm có thể bị cắt khỏi console CI (full log vẫn ở artifact 90 ngày). Chủ: `ops`; xem lại trước release.
  2. `tools/test-cong-kiem.ps1:1443-1444` — Y12 so khớp **nguyên văn** `'-CheDo', 'Auto'`; format lại vô hại có thể làm đỏ oan. Chủ: `ops`/`qa`; xem lại khi sửa bước 4a.
- **`cong-tai-lieu.yml` (workflow KHÔNG bắt buộc)** vẫn gọi `-CheDo MergeMain` và sẽ đỏ trên PR gộp (không suy được WP từ `tich-hop/ui`). `D-422` ④ cho phép đỏ theo thiết kế; **không sửa** theo lệnh hàng. Nếu người muốn nó xanh ⇒ một hàng riêng.
- **Y10 ghim tập 20 WP hiện tại** — khi có WP mới `status=xong`, cập nhật `$mongDoi`/`TONG` (tripwire có chủ đích theo `D-422` ②).

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`, 0 đổi schema; không chạm DB dev/production.

## 4. Quyết định mới

- **0 `D-xx` mới.** Áp `D-422` ②. Các chốt kỹ thuật trong khuôn `D-422` (không cần dòng quyết định mới):
  - `Auto` là mặc định; chỉ chuyển `PrGop` khi đích `main` + nguồn `^tich-hop/` (CI env) **hoặc** thuần local (cả hai env rỗng) và nhánh hiện tại `^tich-hop/` — đúng câu "local: tên nhánh" của `D-422` ②.
  - Tổng hợp `1 > 2 > 0`; danh sách rỗng ⇒ `1`; `dot` "giống WP nhưng sai định dạng" ⇒ `Loi` + rỗng (fail-closed), không bỏ im lặng.
  - `-CheDo PrGop` tường minh ngoài ngữ cảnh / kèm `-WP` khác `auto` ⇒ exit `1` (không coi là "không áp dụng").

## 5. Nợ / rủi ro

1. **P3 #2** — log đỏ bước [6] cắt 20 dòng cuối; chủ `ops`; `reviewBefore = release`.
2. **P3 #4** — Y12 so khớp nguyên văn; chủ `ops`/`qa`; `reviewBefore` lần sửa bước 4a kế tiếp.
3. **Y1 local 69/70** — 2 launcher gitignored (`ecommerce-run-chung.ps1`, `ecommerce-start.ps1`), `D-339`; không phải sản phẩm, không mới.
4. **`U52-b8`** — 403 `Inventory:0003` + `admin invalid credentials` ở job `e2e-playwright` riêng; chủ `qa`/`be`/`ops`; chặn `U52-n2` theo `D-422` ④.
5. **Tập WP/Y10 ghim 20** — cập nhật khi có WP mới `xong`; không nới bằng cách bỏ ghim.

**Chờ người:** không có câu hỏi mới; chỉ còn hai hàng người của chuỗi `U52-n1` (đã xong theo biên bản `docs/bien-ban-duyet-ui-2-ci-2026-12-06.md`) và `U52-n2` (ký GĐ3 + merge `main`).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U52-b7` → mở `U52-b8`.**

- `PH next` của chuỗi `ui-2` trả **`U52-b8`** (loai `ui`, `buoc=U2 dựng`, `dependsOn U52-b7`).
- Chạy đúng `D-422` ③: tìm nguyên nhân thật của `403 Inventory:0003` + `admin invalid credentials` ở job `e2e-playwright` (seed/mật khẩu admin/quyền kho/env giữa hai job/mã lỗi); sửa sản phẩm hoặc seed/harness + test; **không** tăng retry, **không** nới hạn chờ, **không** bỏ ca; nếu nguyên nhân trong `ci.yml` ⇒ soạn bản vá cho người + `PH blocked`.
- Giữ nguyên cấm: không nới `16,7`/`25` ms, `204 800` B, `0.001`; không `--update` ảnh; không sửa `ci.yml`/`cong-tai-lieu.yml`/branch protection; không merge `main`.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `8d8933c`.
- Commit mã phiên: **`812e01e`** (`feat(tools): N198 - WP-52 U52-b7 PR gop mode in doc gate`) · **`94ace76`** (`test(tools): N198 - WP-52 U52-b7 cover unsigned minutes row`) + commit docs/handover/registry ngay sau (xem `git log -1`).
- Đã push `origin/feat/ui-wp52-ci-linux`. **Chưa** fast-forward `tich-hop/ui` trong hàng này: `U52-b7` là hàng `ui` (không phải `dong-wp`); theo `D-422` ④, **người** FF `tich-hop/ui` sau `U52-b8` rồi CI PR #25 chạy lại.
- **Không** mở/merge PR trong phiên; PR xếp chồng mở một lần cuối chuỗi (`U52-n2`, người).
- **Đường lùi:** `git revert 812e01e 94ace76` (hoặc `git checkout 812e01e^ -- tools/probe-cong-tai-lieu.ps1 tools/kiem-tat-ca.ps1 tools/test-cong-kiem.ps1`); **0** DB · **0** migration · **0** ảnh · **0** gói. Tắt riêng `D-422` ② ở bước 4a: đổi `'-CheDo', 'Auto'` về `'Code'` và bỏ Y10–Y12; probe vẫn giữ 4 chế độ nhưng không tự kích hoạt.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, kiểm diff/số đo, chạy 5 NC, commit/push, handover/registry, `07` §13 |
| `qa` | 4 | 0 | probe (PR gộp), sửa phân biệt hoa-thường, vá local + `dot` méo, thêm CA25–27; 1 cảnh báo hook "thiếu khối JSON cuối" (handback có JSON — hook không đọc được `last_assistant_message`) |
| `ops` | 3 | 0 | bước [6] `Auto`, Y10–Y12, sửa Y9/Y11 theo ref PR gộp, assertion ASCII; 1 cảnh báo hook cùng loại |
| `rev` | 4 | 0 | lượt 1 dừng 30 turn chưa ghi; lượt tiếp hoàn tất review + 2 lần cập nhật P2/P3 và 46→49 ca; PASS P1=0 |
| `decider` | 0 | 0 | không có câu hỏi cần quyết thay người |
| ngoài vùng | — | 0 | `git status` chỉ tệp thuộc vùng `qa`/`ops`/`rev`/ORCH; **0** lần ghi ngoài vùng |

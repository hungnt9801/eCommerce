# Handover N193 — WP-52 / hàng `U52-b5` (chuỗi `ui-2`) — XONG

> Phiên `N193` · chuỗi `ui-2` · WP-52 · hàng `U52-b5` (`qa · ops · be · rev` theo `D-415`) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `fda2748` · commit `537ae63` · ngày 05/12/2026.
> Kết quả: **XONG `U52-b5`** — BR-08 perf chuyển sang **3 lượt độc lập/story, story đạt khi ≥ 2/3 lượt**
> (`D-415`), cổng + 10 ca test/negative control, seed `Nfr001` cô lập, `rev` **PASS P1=0**. Nhánh WP đã push;
> **chưa** fast-forward `tich-hop/ui` (việc của hàng `U52-4`/G6, chưa có lượt xanh).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline + đo lại (host) | build **0 error / 9 warning** (107,9 s; 9 cảnh báo là cũ) · unit **2691/2691** (12 s) · link **PASS** (524 tệp · 1 559 link · 3 393 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` |
| Integration (toàn bộ, 2 lượt liền) | **171/171 · 171/171** (3 s/lượt) — Testcontainers dựng `postgres:17-alpine` mới mỗi lượt | `dotnet test test/eCommerce.IntegrationTests --no-build` × 2 |
| **`qa`** — harness 3 lượt + seed | `patterns.spec.ts`: mỗi story 2 test → **6 test** (`lan=1..3`, chạy tuần tự `workers=1`); JSON `stories` phẳng 6 phần tử + `soLanMoiStory:3`/`soLanDatToiThieu:2`; `tatCaDat` fail-closed khi thiếu lượt. `Nfr001AddressP95Tests`: tiền tố 3 hex kiểm chưa dùng + 200 xã `00..C7` + tỉnh `FF`, xoá theo `Id` trong `finally`; giữ SQL/10+100 lượt/**p95 < 100 ms**/tên ca. Playwright `--list` **6 test perf** | `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts --list`; xem `docs/tests/UI-52-testplan.md` §8 |
| **`ops`** — cổng 3 lượt + ca test | `kiem-hieu-nang-datatable.ps1`: nhóm theo `id`, đòi **đúng 3 lượt/story**, mỗi lượt median ≤ 16,7 + max ≤ 25, story đạt **≥ 2/3**, in đủ 3 lượt; giữ exit 2, tham số ngưỡng, p95 không chặn. `test-cong-kiem.ps1` nhóm 1c-3 dựng lại **P1–P10: 10/10 ĐẠT** (P2 3/3 vượt⇒1 · P3 2/3 vượt⇒1 · P4 1/3 vượt⇒**0** · P5 median⇒1 · P6 p95⇒0 · P7 `tatCaDat=false`⇒1 · P8 tham số⇒0 · P9 thiếu tệp⇒2 · P10 thiếu lượt⇒1) | `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| Test-cổng tổng (host) | **66/67 ĐẠT, 1 HỎNG** — duy nhất **Y1**: `ecommerce-run-chung.ps1`/`ecommerce-start.ps1` dùng API chỉ-Windows, là 2 launcher **gitignored chỉ có trên máy dev** (nợ môi trường `D-339`, không do N193) | `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| **`ux`** — BR-08 | `docs/ui/05-bang-loc.md` BR-08: 3 lượt độc lập, mỗi lượt median ≤ 16,7 + max ≤ 25, story đạt ≥ 2/3, p95 theo dõi; ngưỡng **không đổi** | `docs/ui/05-bang-loc.md` |
| **`rev`** — review độc lập | `docs/reviews/UI-52-review.md` §N193: **VERDICT PASS · P1=0 · P2=0 · P3=5** (P3: thiếu ca "thừa lượt"; tool không kiểm `lan`; khe race check-then-insert chỉ trong cùng tiến trình — fixture `postgres` chạy tuần tự; thứ tự timestamp state; câu chữ P10 "1–2" trong khi ca dùng 2) | `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-52-review.md` → exit 0 |
| FE | `typecheck` **exit 0**; `lint` **0 error / 1 warning cũ** (`e2e/tests/08-xuat-csv.spec.ts`, ngoài diff) | `pnpm --filter @ecommerce/admin-web typecheck` · `lint` |
| Phạm vi git | **11 tệp, +651/−185**; **0 mã sản phẩm** (`modules/**`, `src/**`, `shared/**`, `apps/admin-web/**` ngoài e2e spec) · 0 migration · 0 gói/lock · 0 `ci.yml` · 0 `schema.d.ts` · 0 ảnh baseline · 0 secret. 1 tệp `.cs` là **integration test**, không phải mã sản phẩm | `git diff --stat`; `git log -1` |

## 2. Chưa xong / cắt giữa

- **Không còn phần nào của `U52-b5`.** DoD đạt: cổng 3 lượt + P1–P10 (10/10) · seed Nfr001 cô lập · integration
  171/171 × 2 lượt · rev PASS P1=0.
- **Chưa đo perf thật trong phiên này:** trên Windows, bước 16 `/` `kiem-hieu-nang-datatable.ps1` **bỏ qua**
  (`D-414`/`D-335`). Việc của phiên là **đổi định nghĩa cổng**, không phải lấy số perf mới. Số thẩm quyền vẫn là
  **CI Linux `U52-n1`** (`D-410` ①(2)).
- Hàng kế tiếp **`U52-4` (F6 + G6)** vẫn mở: F6 đã xong ở `N192`; **G6 `-DayDu` chưa có lượt xanh** (bước 16
  container Docker Desktop đỏ vì max spike — `handover-n192.md` §2). Chỉ fast-forward `tich-hop/ui` khi G6 xanh
  (`D-410` ⑥(5)); không force, không merge.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs` sản phẩm. Integration test dùng Testcontainers (DB mới mỗi lượt), không chạm
DB dev/production.

## 4. Quyết định mới

- **0 `D-xx` mới** trong phiên. Áp `D-415` (người chốt 05/12/2026 — 3 lượt/story, đạt ≥ 2/3; sửa seed `Nfr001`;
  thêm `U52-b5`) cùng `D-414` (ngưỡng median/max), `D-410` (G6 Linux; không FF khi chưa xanh).
- `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` → **DAT (136 dòng, exit 0)**.

## 5. Nợ / rủi ro

1. **Số perf thật chưa có trong phiên:** median/max của mã cuối chỉ được đo trên CI Linux `U52-n1`. Người chạy
   `U52-n1` (2 lượt) **trước** khi mở lại `U52-4`; kết quả là căn cứ duy nhất để kết luận BR-08.
2. **Y1 local 66/67** — 2 launcher gitignored của máy dev; container/CI không có 2 tệp này. Không sửa Y1
   (`D-339`); muốn cổng local xanh trọn phải chạy trong worktree/container sạch.
3. **P3 của rev (không chặn):** tool kiểm "đúng 3 lượt" nhưng chưa có ca **thừa lượt** (4 lượt); không kiểm giá
   trị `lan` (dùng thứ tự khi thiếu); khe **check-then-insert** của tiền tố chỉ an toàn vì xUnit collection
   `postgres` chạy tuần tự, không an toàn nếu hai tiến trình cùng ghi (CI hiện không có); `agents/state` có
   timestamp lùi giờ giữa các lần `PH`; testplan P10 ghi "1–2 phần tử" trong khi ca dùng 2.
4. **`check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/05-bang-loc.md` exit 1** vì SRS UI-52 **không có danh
   sách BR ở §1** (BR nằm trong thân tài liệu) — cấu trúc có từ trước, không thuộc phạm vi `U52-b5`; checker
   `-Kind review` cho `UI-52-review.md` đã exit 0.
5. **Hàng rào hook:** 1 cảnh báo "qa GHI NGOAI VUNG `docs/ui/05-bang-loc.md`" là **dương tính giả do chạy song
   song** (`qa` và `ux` cùng lúc; tệp do `ux` sửa, hook so `git status` sau khi `qa` xong). Không có tệp nào lọt
   ngoài vùng. Hook cũng không trích được khối JSON cuối của `qa`/`ops`/`rev` trong transcript (khối JSON vẫn
   có trong handback; `chanDungKhiThieuJson=false` nên chỉ ghi nhật ký, không chặn).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U52-b5` (WP-52) → mở hàng `U52-4` (WP-52).**

- Mở lại `U52-4` (F6 đã xong ở `N192`): chạy G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` trong **Linux** (máy
  rảnh hoặc CI), **build `.next` ngay trước cổng** (`D-361` ①(5)); bước 1–15 xanh thì bước 16 phải xanh trên số
  thẩm quyền (`D-410` ①(2)).
- G6 xanh ⇒ `git push origin feat/ui-wp52-ci-linux:tich-hop/ui` (**chỉ fast-forward**; bị từ chối ⇒ `PH dodang`,
  không force/merge). G6 chưa xanh ⇒ giữ `PH blocked`, **không** FF.
- Người: `U52-n1` (CI Linux 2 lượt + required check) vẫn mở; `U52-n2` ký GĐ3 + PR gộp sau.
- **Không** nới `16,7`/`25`/`204 800`; **không** bỏ/tắt bước; **không** sửa `ci.yml`/branch protection.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `fda2748`; commit **`537ae63`**
  (`test(ui): N193 - WP-52 U52-b5 3-lane perf gate + Nfr001 seed isolation`) — **11 tệp, +651/−185**.
- Đã **push** nhánh WP: **có** (`fda2748..537ae63`).
- Commit đóng phiên (handover + `07` §13 + state): **`909c425`**.
- **Chưa** đưa vào `tich-hop/ui` (G6 chưa xanh — `D-410` ⑥(5)); **chưa** có PR (PR gộp mở ở `U52-n2`, `D-407`).
- **Đường lùi**: `git revert 537ae63` trả BR-08 về một lượt/story (`D-414`) và seed cũ; **0** DB · **0** migration
  · **0** gói · **0** ảnh baseline đổi.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, chạy lại toàn bộ cổng, commit/push, handover |
| `ux` | 1 | 0 | sửa BR-08 (`docs/ui/05-bang-loc.md`) |
| `qa` | 2 | 0 | 1 lượt chính (harness 3 lượt + seed Nfr001 + testplan §8) + 1 lượt cập nhật §8.4–8.5 bằng số ORCH |
| `ops` | 1 | 0 | tool 3 lượt + P1–P10 + `docs/ops/UI-52-deploy.md` §13 |
| `rev` | 2 | 0 | lượt 1 bị **trần 30 lượt** chưa kịp ghi artifact; lượt tiếp ghi `UI-52-review.md` + PASS P1=0 |

Không có tệp nào ghi ngoài vùng; cảnh báo "qa ghi ngoài vùng" ở §5.5 là dương tính giả do chạy song song.

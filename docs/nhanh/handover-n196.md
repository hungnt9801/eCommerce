# Handover N196 — WP-52 / hàng `U52-b6` (chuỗi `ui-2`) — XONG: `#20` VÁ LỚP B, CI BƯỚC 27 XANH, STORY 390/390

> Phiên `N196` · chuỗi `ui-2` · WP-52 · hàng `U52-b6` (`qa · ops · rev`) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `32af4aa` · ngày 06/12/2026.
> Kết quả: `#20 report/inventory` còn 1740 px trên CI = **lớp B** (mask `__value` rộng theo số chữ số)
> ⇒ đổi mask sang `__value-row` + sinh lại **hẹp đúng 1 PNG**; **CI run `47546869970` (`e520810`) toàn bộ
> 3 job XANH**, bước 27 **92 passed (4,2 m)** · **27/27 ảnh chuẩn khớp**; story **390/390 (15,5 m)** exit 0
> sau khi gỡ gói font sót lại từ N195; `D-420`; rev **PASS P1=0**.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline host | build **0 error / 9 warning** (122 s) · unit **2691/2691** (18 s) · link **PASS** (3428 backtick) · hooks **49/49** · mermaid **214/0** · postgres+redis up | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` |
| Lấy cặp ảnh CI thật | Áp lại instrumentation tạm của N195 (commit `f84411a`, đã revert ở `e520810`) ⇒ artifact `bang-chung-*` có `visual-anh.log` + `visual-moi-truong.log`; CI run `47539633054` bước 27 **1 failed · 91 passed**; chỉ `#20` đỏ **1740 px** (cả 2 lượt) | `gh run view 47539633054`; `artifacts/agents/n196-ci/run-rerun/` |
| Phân lớp `#20` | **Lớp B** — ảnh diff đúng 2 khối đỏ `y=265..292`: card "Tổn (OnHand)" mask expected `x=293..307` (15 px) vs actual `x=293..338` (46 px); card "Khả dụng" `582..596` vs `582..627`. Mask `main .ui-stat-card__value` là span rộng theo **số chữ số**; baseline chụp `daCoDuLieu=false` ("—" 15 px), DB CI có dữ liệu số (46 px). Không phải lỗi sản phẩm | ảnh expected/actual/diff + `fc-list` CI (DejaVu Sans/Lato/Liberation/FreeSans/WenQuanYi) |
| Cách sửa | Mask `main .ui-stat-card__value-row` (`StatCard` bọc value, CSS `display:flex` block-level, rộng = bề rộng card, cao = line box 28 px) ⇒ bbox không phụ thuộc dữ liệu; **không** nới `maxDiffPixelRatio 0.001`, không bỏ ca, không sửa `ci.yml` | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` |
| Tái sinh hẹp | Chỉ **`20-report-inventory.png`** (`99718 → 99716 B`); tổng vẫn **236 PNG**, `git status` đúng **1 `M`** | container `u52-sinh-anh`, DB mới `ecommerce_u52_n196` |
| Xác minh route (container) | DB mới + `DbMigrator` (144 bảng) + Redis db14 trống + **E2E 8/8** rồi so ảnh: lượt 1 **92/92 (7,6 m) exit 0**; lượt 2 (reset DB + E2E 8/8 lại) **91 passed + 1 flaky `#7`** (1431 px lượt 1, **pass retry**) exit 0 (8,7 m). Flaky `#7` là nợ có sẵn (mép mask `h1`, bề rộng số đơn), xem §5 | `/work/.logs/n196-round{1,2}.log`, `n196-e2e{,2}.log` |
| Story | Nguyên nhân 3 ảnh đỏ là **môi trường N195**: cài `fonts-dejavu-core` rồi remove để lại gói tự động `fonts-dejavu-mono` ⇒ `fc-match monospace` đổi sang DejaVu Sans Mono ⇒ line box `<code>` label đổi. Gỡ `fonts-dejavu-mono` + `fc-cache -f` về image gốc ⇒ **390 passed (15,5 m), exit 0**, **không** `--update`, không đổi baseline story | `/work/.logs/n196-story-full.log`; `artifacts/agents/n196-story/` |
| **CI cuối (thẩm quyền)** | Run `47546869970` commit `e520810`: **cả 3 job XANH** (`openapi-drift` · `cong-15-buoc` · `e2e-playwright`). Gate: **27/27 bước đạt**; bước 27 `92 passed (4,2 m)` · **27/27 ảnh chuẩn khớp (0 khác ngoài danh sách)** + 27 ca axe. Lượt đầu job `e2e-playwright` riêng đỏ do seed `POST /api/app/warehouse` 403 (`Inventory:0003`); gate (có E2E 8/8 riêng) xanh ngay lượt đầu; rerun đúng job flake ⇒ xanh | `gh run view 47546869970`; `artifacts/agents/n196-ci/final/` |
| Review | `rev` **PASS · P1=0 · P2=0 · P3=2**; checker `-Kind review` **DAT** exit 0 | `docs/reviews/UI-52-review.md` |
| Quyết định | **`D-420`** (TẠM CHỐT DEC, M2): lớp B `#20` + mask `__value-row` + tái sinh 1 PNG; 3 ảnh story = lỗi môi trường font; quy định gỡ cả `fonts-dejavu-core`/`fonts-dejavu-mono` + `fc-cache -f` trước cổng story; checker `-Kind decision -Id D-420` **DAT** | `docs/nhanh/decisions.md`; `docs/agents/hang-doi-xem-lai.md` |
| Phạm vi git | **0** `.cs` sản phẩm · **0** migration · **0** gói/lock/`schema.d.ts` · **0** `ci.yml`; 1 PNG route; docs (`D-420`, review, deploy §font) | `git diff --stat 32af4aa..e520810` |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U52-b6`.** Hai nợ đã có chủ/ghi nhận:
  1. **`#7 order/manage/[id]` flaky nhẹ** (lượt 2 container: 1431 px > ngưỡng 1296 lượt đầu, pass retry; CI cuối xanh). Nguyên nhân cùng họ bề rộng mask (`main h1`/chuỗi số đơn), **không** phải thay đổi N196 — N195 §5.3 đã ghi nợ.
  2. **`#19 report/revenue` vẫn dùng selector hẹp `main .ui-stat-card__value`** — cùng rủi ro bbox rộng theo số chữ số; ngoài phạm vi N196 (rev P3).
- **`tich-hop/ui` chưa fast-forward**; `U52-4` vẫn `PH blocked` (đang chờ chính hàng này xong) — mở lại ở phiên kế.
- Hàng người `U52-n1`/`U52-n2` vẫn chờ.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`. DB `ecommerce_u52_n196` (144 bảng/66 migration) + Redis db14 chỉ để đo, không dữ liệu thật ⇒ drop/flush được.

## 4. Quyết định mới

- **`D-420`** (DEC, M2, TẠM CHỐT): `#20` 1740 px là **lớp B** do mask `main .ui-stat-card__value` rộng theo số chữ số ⇒ đổi sang `main .ui-stat-card__value-row` + sinh lại **hẹp đúng 1 PNG**; 3 ảnh story đỏ (103 896/93 177/20 306 px) là **lỗi môi trường N195** do `fonts-dejavu-mono` sót lại sau khi gỡ `fonts-dejavu-core` ⇒ gỡ + `fc-cache -f`, story 390/390; **không** nới `0.001`, không `--update` toàn bộ, không `ci.yml`. `reviewBefore = release`.

## 5. Nợ / rủi ro

1. **`#7` flaky** (mép mask `main h1`/số đơn; 1431 px lượt đầu, retry pass) — chủ: `qa` khi có DB tất định (`U42-4`/`U51-4`); không nới ngưỡng.
2. **`#19` mask hẹp** `.ui-stat-card__value` — cùng cơ chế lớp B, chưa sửa (ngoài N196); nếu CI tương lai đỏ cùng dấu hiệu ⇒ áp `__value-row` + tái sinh 1 PNG.
3. **Môi trường container**: đã gỡ `fonts-dejavu-core` **và** `fonts-dejavu-mono` khỏi `u52-sinh-anh`; nếu phiên sau cài lại để giả font runner CI thì phải gỡ cả hai + `fc-cache -f` trước cổng story (deploy §2 dòng 52–55).
4. CI runner vẫn có flake hạ tầng (probe `[21]`/`[22]`, seed `POST /api/app/warehouse` 403 ở job `e2e-playwright` riêng) — không phải sản phẩm; gate xanh trên lượt đầu của run cuối.
5. `docs/reviews/UI-52-review.md` đã được ghi đè bằng bản N196; bản N189/U52-b3 còn trong git history (trước `e520810`).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U52-b6` → mở `U52-4`.**

- `U52-b6` đã đạt DoD: CI run `47546869970` (`e520810`) 3/3 job xanh, bước 27 `27/27` ảnh khớp, story 390/390, rev PASS P1=0.
- Mở lại **`U52-4`** (F6 OPS + G6 `-DayDu`; FF `tich-hop/ui` chỉ khi một lượt CI trọn xanh): hàng đang `bi-chan` với lý do "chờ `U52-b6`" — lý do đã hết; gọi tường minh `/chay-phien-code chuoi=ui-2 U52-4` (hoặc `PH start -Id U52-4`).
- Giữ nguyên: không nới `0.001`/BR-04/05/08; không `--update` toàn bộ; không sửa `ci.yml`/branch protection.

```text
/chay-phien-code chuoi=ui-2 U52-4
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên **`32af4aa`**; commit phiên: **`f84411a`** (instrumentation tạm) + **`e520810`** (vá mask + tái sinh 1 PNG + docs + revert instrumentation).
- Đã push `origin/feat/ui-wp52-ci-linux` (`e520810`). **Chưa** fast-forward `tich-hop/ui`; **không** mở PR (PR gộp ở `U52-n2`).
- CI PR #24: run `47546869970` **success** (3/3 job).
- **Đường lùi**: `git revert e520810` (mask `01-tinh.spec.ts` + 1 PNG + docs) và `git revert f84411a` (registry/instrumentation) — baseline về 236 PNG trước `U52-b6`; **0** DB · **0** migration · **0** gói.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, giải mã ảnh CI, tái sinh 1 PNG, route ×2, story, CI, registry, commit/push |
| `ops` | 2 | 0 | instrumentation tạm (đã revert); ghi chú font deploy doc |
| `qa` | 2 | 0 | đổi mask `#20`; traceability `D-419 → D-420` |
| `rev` | 2 | 1 | lượt 1 lạc phạm vi N189 + dừng ở trần 30 turn (không có báo cáo); lượt 2 review đúng N196 **PASS P1=0** |
| `decider` | 1 | 0 | `D-420` |

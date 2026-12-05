# Handover N195 — WP-52 / hàng `U52-b6` (chuỗi `ui-2`) — CHẨN ĐOÁN + VÁ XONG, ROUTE 92/92; CHỜ CI BƯỚC 27 + STORY

> Phiên `N195` · chuỗi `ui-2` · WP-52 · hàng `U52-b6` (`qa · ops · rev`) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `32c7310` · ngày 05/12/2026.
> Kết quả: **đã chứng minh lớp C (glyph font) + lớp B (mask/bề rộng)** và vá; route sạch
> **92/92** (2 lượt với code cuối); **CI chưa có lượt tới bước 27** (runner flake ở probe
> `[21] Don san` / `[22] Outbox`, trước bước 27); **story 3 ảnh token đỏ** khi rebuild
> `storybook-static` — **không do thay đổi** (token đã hoàn nguyên), cần phiên sau.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline host | build **0 error / 9 warning** (131 s) · unit **2691/2691** (24 s) · link **PASS** · hooks **exit 0** · mermaid **214/0** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` |
| Chẩn đoán (tái lập CI) | Container `u52-sinh-anh` + **`fonts-dejavu-core`** (khớp fontconfig runner) + DB mới + `DbMigrator` + E2E 8/8 rồi so ảnh ⇒ **tái hiện đúng**: `#19` **1416 px** (y hệt CI), `#11` **2113 px** (y hệt), `#7` đỏ vùng nút `→ …`, `#20` đỏ nút `→` + dải `thead`, `#23` badge dịch ngang. Cặp expected/actual/diff: `artifacts/agents/n195-local-full/` | log + diff trong `artifacts/agents/` (gitignored) |
| Phân lớp | **C** (glyph ngoài subset Inter): `→` U+2192, `⇒` U+21D2, `←` U+2190, `≥` U+2265, `⚠` U+26A0 rơi font hệ thống khác nhau (container WenQuanYi vs CI DejaVu). **B**: `#20` thiếu mask `thead`; `#23` badge dịch khi bề rộng span `code—name` đổi (fixture mới mỗi retry). **Không có lớp A.** | diff ảnh + `fc-list`/`fc-match` hai bên; CI log xác nhận `fonts-liberation 1:2.1.5-3build1`, `fonts-freefont-ttf 20211204+svn4273-4build1` |
| Cách sửa (chốt) | **App-only**: `apps/admin-web/app/globals.css` khối `body` đặt `--font: Inter, "Noto Color Emoji", "Liberation Sans", "FreeSans", system-ui, …` (`Noto Color Emoji` đứng trước **giữ emoji màu**; Liberation phủ U+2190/2192/2265; FreeSans phủ U+21D2/26A0; cả hai có ở CI và image). **Token dùng chung giữ nguyên** (Storybook `@fontsource/inter` không có subset vietnamese). `#20` thêm mask `main table thead` (`D-338`); `#23` pin `width:450px` span `code—name` (`D-338`/`D-403`). Harness `support/manhinh.ts` giữ `document.fonts.ready`. | `git diff` 8 tệp |
| Loại bỏ (đo được) | Thêm thẳng `"Liberation Sans","FreeSans"` vào stack làm **emoji POS `#12` đổi đơn sắc** ⇒ loại. `@font-face "NhanFallback" + unicode-range` còn **race nạp font** (`#7` lệch 1362 px lượt 1) ⇒ loại. | thử trong container |
| Tái sinh hẹp | Chỉ **`11-inventory-bill-print.png`** + **`20-report-inventory.png`**; `07-order-detail.png` tái sinh **byte-identical** (không đổi). `git status __screenshots__/` = **đúng 2 `M`**, tổng **236** PNG. **Không** `--update` toàn bộ, không đổi `maxDiffPixelRatio`/BR/`ci.yml`. | `--update-snapshots -g` hẹp + `docker cp` |
| Xác minh route | Lượt **#5 92/92** · **#6 92/92** (code cuối, reset DB + E2E 8/8 mỗi lượt); 6 ca trọng tâm (#7/#11/#12/#19/#20/#23) **6/6 pass** với app-scope. | `/work/.logs/n195-round{5,6}-*.log`, `n195-t6c.log` |
| Story | Rebuild `storybook-static` (token hoàn nguyên): **3 failed / 387 passed** — chỉ 3 ảnh token story (`story-semantics-light/dark`, `story-typescale`), nhất quán cả 2 lượt; **không do thay đổi** (token trả về bản HEAD; nghi font `@fontsource/inter` sau rebuild). | `/work/.logs/n195-story{1,2}.log` |
| **CI sau vá** (run `47535959246`, commit `b0db3e4`) | Tới được **bước 27**: **1 failed · 91 passed (4,8 m)** — chỉ **`#20 report/inventory` 1740 px** (cả 2 lượt); **`#19`/`#7`/`#11`/`#23` XANH**. #20 còn lệch (mask `thead`/bảng "Mặt hàng sắp hết" theo dữ liệu CI) — chưa xong. | `gh run view 47535959246`; `artifacts/agents/n195-ci-final/.../visual.log` |
| Quyết định | **`D-419`** (TẠM CHỐT DEC, M2): phân lớp + cách sửa + phạm vi tái sinh; `check-agent-artifact.ps1 -Kind decision` **exit 0**; hàng đợi có dòng. | `docs/nhanh/decisions.md` |
| Phạm vi git | **0** migration · **0** gói/`schema.d.ts` · **0** `ci.yml`; 2 PNG route; 0 ảnh story đổi. | `git status` |

## 2. Chưa xong / cắt giữa

- **CI bước 27 còn `#20` đỏ.** Run `47535959246` (`b0db3e4`) tới được bước 27: **1 failed/91 passed**,
  chỉ `#20 report/inventory` **1740 px** (cả 2 lượt); `#19/#7/#11/#23` đã xanh. Hai lượt chẩn đoán trước
  (rerun `47511943658`) đỏ ở probe `[21] Don san`/`[22] Outbox` — flake hạ tầng runner (Ubuntu resolute),
  run này đã qua. Cần chẩn đoán tiếp #20 trên **dữ liệu CI** (nghi mask `thead`/bảng "Mặt hàng sắp hết"
  lệch theo số dòng; local 92/92 vì dữ liệu khớp baseline).
- **Story 386/386 chưa đạt** trên `storybook-static` rebuild: 3 ảnh token story đỏ (nhất quán,
  token đã hoàn nguyên). Cần xác định do rebuild/font `@fontsource/inter` (không phải thay đổi N195).
- **`U52-4` vẫn `PH blocked`**; `tich-hop/ui` chưa FF. Hàng người `U52-n1`/`U52-n2` vẫn chờ.
- Không có migration/backfill dở; cây không còn tệp instrumentation (đã revert `tools/kiem-tat-ca.ps1`).

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`. DB `ecommerce_u52_n195loc2` chỉ để đo (không dữ liệu thật) ⇒ drop được;
Redis **db13** chỉ cache của lượt đo.

## 4. Quyết định mới

- **`D-419`** (DEC, M2): chẩn đoán bước 27 — `#19`/`#11`/`#7` **lớp C**, `#20` **C+B**, `#23` **B**;
  sửa bằng app-scoped font stack (`Noto Color Emoji` trước, Liberation/FreeSans), mask `thead` #20,
  pin width #23; tái sinh **hẹp 2 PNG**; **không** nới ngưỡng/`--update` toàn bộ/`ci.yml`.
  Đề xuất trạng thái hàng: `PH blocked` (CI runner flake ngoài repo). ORCH chọn `PH dodang` vì còn
  việc story (nội bộ) — xem §6.

## 5. Nợ / rủi ro

1. **CI runner flake** ở probe don-sàn/outbox (Ubuntu mới) — cần theo dõi ở `U52-n1`/OPS; không phải sản phẩm.
2. **Story token 3 ảnh** đỏ khi rebuild — cần xác minh `@fontsource/inter`/rebuild; không đổi baseline story.
3. `#7` có diff nhỏ ở mép mask `h1` (bề rộng số đơn ngẫu nhiên, ~vài chục px < ngưỡng 1296) — theo dõi.
4. Không nới ngưỡng/không `--update` ngoài tập; không sửa `ci.yml`.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `U52-b6` — bản vá + route 92/92 xong; còn CI bước 27 + story 386/386.**

- **Sửa `#20 report/inventory` còn 1740 px trên CI** (`47535959246`): lấy cặp expected/actual/diff từ
  một lượt CI có instrumentation (đã revert) hoặc tái lập container + DejaVu; nghi mask `thead`/vị trí
  bảng "Mặt hàng sắp hết" lệch theo số dòng dữ liệu E2E. Sửa xong ⇒ chạy lại CI tới bước 27 xanh,
  rồi mở lại `U52-4` (G6 + FF `tich-hop/ui`).
- Xác định 3 ảnh token story đỏ sau rebuild storybook-static (nghi `@fontsource/inter` không nạp/subset vi) — **không** đổi baseline nếu không chứng minh lớp C.
- Không nới `0.001`/các ngưỡng; không `--update` toàn bộ; không sửa `ci.yml`.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên **`32c7310`**; instrumentation N195 (`df47f35`) **đã revert** trong cây.
- Commit đóng phiên: token/globals + 3 hunk spec + 2 PNG + docs (`02-token`, `11-ci-linux`) + `D-419`/hàng đợi + handover + `07` §13.
- **Chưa** fast-forward `tich-hop/ui`; **không** mở PR; PR gộp ở `U52-n2`.
- **Đường lùi**: `git revert` commit N195 (globals/token, 3 hunk spec, 2 PNG, docs); trả `tools/kiem-tat-ca.ps1` (đã revert);
  **0** DB · **0** migration · **0** gói · 0 ảnh story.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, chẩn đoán container, tái sinh, clean rounds, registry, commit/push, handover |
| `ops` | 1 | 0 | instrumentation tạm (đã revert) |
| `ds` | 3 | 0 | token/globals + test (65–66/66) |
| `qa` | 3 | 0 | mask #20, pin #23, harness (đã hoàn nguyên) |
| `ux` | 3 | 0 | docs token/CI |
| `decider` | 1 | 0 | `D-419` |

Cảnh báo hook "ghi ngoài vùng" xuất hiện do các vai chạy **song song** thấy tệp của vai kia; diff thực tế đúng vùng.

# Handover N194 — WP-52 / hàng `U52-4` (chuỗi `ui-2`) — CHƯA XANH, ĐÃ CHẶN + MỞ `U52-b6`

> Phiên `N194` · chuỗi `ui-2` · WP-52 · hàng `U52-4` (`ops · ORCH`, `dong-wp`) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `4f5309b` · ngày 05/12/2026.
> Kết quả: **G6 CHƯA XANH** — container Linux đỏ bước 16 (nhiễu Docker Desktop, **không thẩm quyền**);
> **CI Linux thẩm quyền đỏ bước 27** (4 ảnh tất định + 1 flaky). `U52-4 = PH blocked`, **không** fast-forward
> `tich-hop/ui`. `decider` ghi **`D-416`/`D-417`/`D-418`**, mở hàng **`U52-b6`** (`qa · ops · rev`) chẩn đoán
> lệch ảnh CI-vs-container trước khi mở lại `U52-4`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline host | build **0 error / 9 warning** (82,6 s, 9 cảnh báo cũ) · unit **2691/2691** (11 s) · link **PASS** (525 tệp · 1 560 link · 3 401 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` |
| G6 container Linux (`u52-sinh-anh`) | `git archive HEAD` **LF** (mã `4f5309b`) · DB mới `ecommerce_u52_n194` (**144 bảng / 66 migration**) · Redis **db10** trống · `.next` build ngay trước cổng (exit 0, `BUILD_ID` 09:54Z) | deploy doc §14.1 |
| G6 — bước 1–15 | **XANH**: build 0 lỗi (214,3 s) · unit **2691** (17,8 s) · integration **171** · mermaid **214/0** · cổng tài liệu WP-52 xanh · FE typecheck/Vitest/lint/contrast/storybook · i18n **1661=1661** · bundle **9/9 < 204 800 B** · gen:api **0 diff** · DB **25/25** · test-cổng xanh (239,3 s) | `/work/.logs/n194-g6.log` (gitignored) |
| G6 — bước 16 | **ĐỎ, exit 1** — `patterns` 1/3 lượt đạt (max 160,60 · 44,40 · 23,40; median 16,70 ×3) · `crud-danhsach` 0/3 (max 26,30 · 26,10 · 25,10; median 16,70/16,60/16,70). Host: 20 GB RAM còn ~2,3 GB, CPU load 20 %, nhiều trình duyệt ⇒ **nhiễu Docker Desktop, không thẩm quyền** (`D-410` ①(2)) | `/work/.logs/n194-g6.log` |
| **CI Linux thẩm quyền** — run `47505661081` (PR #24, commit `4f5309b`) | bước **1–26 XANH** (E2E **8/8**, 32,8 s) · **bước 16 XANH 3/3 CẢ 2 STORY**: `patterns` median 16,70/16,70/16,60 · max 21,80/19,70/22,00; `crud-danhsach` median 16,70/16,70/16,70 · max 22,90/23,90/23,20; p95 17,20–18,00 (chỉ theo dõi). Bundle **9/9 < 204 800 B** | `gh run view 47505661081`; artifact `artifacts/agents/n194-ci-evidence/` |
| **CI — bước 27 so ảnh** | **ĐỎ: 4 failed · 1 flaky · 87 passed (4,6 m)** — `#19 report/revenue` **1416 px** (ratio 0,01, cả 2 lượt) · `#20 report/inventory` **3650 px** · `#7 order/manage/[id]` **3479 px** · `#11 inventory/bill/print` **2113 px**; `#23 promotion/[id]` **flaky** (đỏ lượt 1, qua retry). Số px **y hệt qua retry ⇒ tất định** | `artifacts/agents/n194-ci-evidence/tools/_tam-kiem/visual.log`; `artifacts/agents/n194-ci-failed.log` |
| Tái hiện container (cùng mã) | DB sạch mới + `DbMigrator` + `FLUSHDB` db10 + E2E **8/8** rồi so ảnh: **92/92 PASS (8,2 m), exit 0** ⇒ lỗi **không tái hiện** trên image chuẩn sinh ảnh (236 PNG sinh tại đây, `D-405` ①(a)); N184/N191 đã 92/92 ngày 05/12 | `/work/.logs/n194-repro-visual.log` |
| Đóng hàng / hàng mới | `U52-4 = PH blocked`; `U52-4.dependsOn` đổi `U52-b5 → U52-b6`; thêm hàng `U52-b6` (`qa · ops · rev`, `buoc "U2 dựng"`, `dependsOn [U52-b5]`, nhánh `feat/ui-wp52-ci-linux`); `PH check` **exit 0**; `PH next` = **`U52-b6`** | `pwsh -File tools/agents/phien.ps1 -Chuoi ui-2 check/next` |
| Tài liệu | `docs/ops/UI-52-deploy.md` §14 (N194, số đo + đường lùi) · `docs/nhanh/07-ke-hoach-trien-khai.md` §13 một dòng N194 · `docs/nhanh/decisions.md` `D-416`–`D-418` · `docs/agents/hang-doi-xem-lai.md` 3 dòng · `docs/agents/bang-phien-ui-2.md` sinh lại bằng `PH sync` | checker `check-agent-artifact.ps1 -Kind decision -Id D-416|D-417|D-418` → **DAT** (exit 0) |
| Phạm vi git | **0 dòng mã sản phẩm** (`modules/**`, `src/**`, `shared/**`, `apps/admin-web/**`) · **0 migration** · 0 gói/lock · 0 `ci.yml` · 0 `schema.d.ts` · **0 ảnh baseline đổi** · 0 secret | `git status`; `git diff --stat` |

## 2. Chưa xong / cắt giữa

- **G6 chưa xanh.** Container Linux đỏ bước 16 vì nhiễu Docker Desktop; CI thẩm quyền đỏ bước 27. Theo
  `D-417`, G6 chỉ xanh khi **một** lượt `-DayDu` trọn trên CI có **mọi** bước exit 0 — hiện chưa có lượt đó.
- **4 ảnh route lệch tất định trên CI** (#19, #20, #7, #11) + **1 flaky** (#23) chưa chẩn đoán ra lớp
  (A sản phẩm / B mask-CSS / C renderer); đây là **toàn bộ phạm vi `U52-b6`**.
- **Chưa fast-forward `tich-hop/ui`** — đúng `M3`/`D-410` ⑥(5); nhánh tích hợp vẫn ở `f486072`.
- Hàng **người** `U52-n1` (áp bản vá `ci.yml` step 11b + required check) và `U52-n2` (ký GĐ3 + PR gộp) vẫn mở,
  và **bị chặn** cho tới khi bước 27 xanh.
- Không có migration/backfill dở; không có tệp mã đang sửa dở.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs` sản phẩm. DB `ecommerce_u52_n194` chỉ để đo (144 bảng/66 migration,
không dữ liệu thật) ⇒ drop được; Redis db10 chỉ cache của lượt đo. Không chạm DB dev/production.

## 4. Quyết định mới

- **`D-416`** (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2): mở **`U52-b6`** chẩn đoán 4 ảnh tất định + 1 flaky
  bằng cặp expected/actual/diff + `fc-list`/phiên bản hai bên; phân lớp A/B/C; chỉ lớp C đã chứng minh mới
  được sinh lại **hẹp đúng** ảnh đó (một commit PNG-only, 236 PNG, 2 lượt route 92/92 + story 386/386,
  1 lượt CI bước 27 xanh). Không nới `0.001`/BR-04/05/08, không `--update` toàn bộ, không bỏ ca, không `ci.yml`.
- **`D-417`** (DEC): bước 16 CI run `47505661081` 3/3 cả 2 story là bằng chứng **đạt BR-08 "do CI cung cấp"**
  nhưng **không** làm G6 xanh.
- **`D-418`** (DEC): **cấm** mọi mẹo môi trường để "G6 exit 0" (lặp container chọn lượt, bỏ bước 16, `--update`,
  retry che flaky, ghép lượt, nới ngưỡng).
- `check-agent-artifact.ps1 -Kind decision` cho cả 3 mã → **DAT (exit 0)**. 0 quyết định người mới.

## 5. Nợ / rủi ro

1. **Chưa biết nguyên nhân lệch ảnh CI-vs-container** — nếu là lớp C (renderer/font), cần đóng khe bằng cấu
   hình repo + sinh lại hẹp; nếu nguyên nhân ngoài repo (runner/required check) ⇒ `U52-b6 = PH blocked` + người.
2. **`U52-n1` vẫn chờ** CI xanh toàn bộ; đừng mở `U52-n1` trước khi `U52-b6` xong.
3. **Bước 16 container Docker Desktop tiếp tục nhiễu** — đừng báo "đỏ sản phẩm" cũng đừng báo "đạt"; số thẩm
   quyền là CI (`D-410` ①(2)); không dùng mẹo môi trường (`D-418`).
4. **`#23` flaky** — không được che bằng retry; `U52-b6` phải làm nó tất định.
5. **Y1 local 66/67** — 2 launcher gitignored của máy dev (`D-339`), không do phiên này; cây sạch/CI không thấy.
6. **Rủi ro tài nguyên Docker Desktop** — host 20 GB RAM, còn ~2,3 GB; chạy G6 khi máy bận sẽ tiếp tục spike.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `U52-4` (WP-52) → mở `U52-b6` (D-416); `U52-4` chờ CI bước 27 xanh.**

- Mở `U52-b6` (`qa · ops · rev`) trên nhánh `feat/ui-wp52-ci-linux`: chẩn đoán 4 ảnh `#19/#20/#7/#11` +
  `#23` bằng cặp expected/actual/diff (lấy `actual`/`diff` từ một lượt CI hoặc tái lập runner), `fc-list` và
  phiên bản Chromium/font hai bên; phân lớp A/B/C theo `D-416`; sửa đúng lớp, không nới ngưỡng.
- Sau khi bước 27 xanh trên CI (và một lượt `-DayDu` trọn CI), mở lại `U52-4` để xác nhận G6 + fast-forward
  `tich-hop/ui` (**chỉ fast-forward**, không force/merge).
- **Không** nới `16,7`/`25`/`204 800`/`0.001`; **không** sửa `ci.yml`/branch protection; **không** `--update`
  toàn bộ; **không** dùng mẹo môi trường (`D-418`).

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên **`4f5309b`**; **chưa** fast-forward `tich-hop/ui`
  (`origin/tich-hop/ui` = `f486072`; HEAD là con của nó, FF khả thi nhưng bị chặn bởi G6 đỏ).
- Commit đóng phiên (handover + registry + `07` §13 + deploy §14 + `D-416`–`D-418`): **`6f1d24b`**
  (7 tệp, +198/−8).
- Đã **push** nhánh WP: **có** (sau commit đóng phiên).
- **Không** mở PR; PR gộp mở ở `U52-n2` (`D-407`). **Không** đưa vào `tich-hop/ui` (`D-410` ⑥(5)).
- **Đường lùi**: `git revert` commit docs của N194 + xoá hàng `U52-b6` khỏi `agents/state/phien-ui-2.json`
  + `PH sync`; trả `U52-4.dependsOn = ["U52-b5"]`. **0** DB · **0** migration · **0** gói · **0** ảnh baseline.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, cổng container, tải evidence CI, registry, commit/push, handover |
| `decider` | 1 | 0 | `D-416`–`D-418`; mở `U52-b6`; hook báo thiếu khối JSON cuối trong transcript (khối vẫn có trong handback — cùng nợ N193 §5.5) |
| `ops` | 1 | 0 | append §14 `docs/ops/UI-52-deploy.md` (63 dòng, append-only); hook báo thiếu khối JSON (khối vẫn có trong handback) |

Không có tệp nào ghi ngoài vùng. `git restore` không cần dùng.

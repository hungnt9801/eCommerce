# Handover N230 — WP-31 / hàng `W31-5` (chuỗi `gd3-2`) — F6 `ops` xong, G6 trên CI Linux **ĐỎ 2 lần** (đã chẩn đoán) — DỞ DANG `W31-5`

> Phiên `N230` · chuỗi `gd3-2` · WP-31 · hàng `W31-5` (`loai=dong-wp`, vai ORCH · ops · ba · decider · qa) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 13/12/2026.
> **Chưa đẩy `tich-hop/gd3-2`** (G6 chưa xanh). Việc còn lại là một vòng `qa` rebaseline hẹp trong container Linux theo `D-506`, rồi **một** dispatch.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Mở phiên | `PH check` OK · `PH start -Id W31-5` ⇒ `N230` · hạ tầng `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) lên. Không chạy lại build/unit .NET: phiên **0 tệp `.cs`** đổi (`git diff --name-only ba782285..HEAD` = 0 `.cs`) — số baseline N229 giữ nguyên (build 0 error/8 warning, unit 3557, integration 486) | — |
| F6 `ops` | `docs/ops/LOY-001-deploy.md` (250 dòng, 6 mục theo khuôn `ADDR-003`): phạm vi, cấu hình **thật** (1 khoá `Loyalty:Workers:Enabled` + 4 ABP Setting + 3 khoá `Loyalty:SeedRule:*` chỉ `DbMigrator` đọc; **0 feature flag**), thứ tự triển khai **hai** migration + SQL kiểm, đường lùi cho cả hai, điểm chặn release R1–R5, nợ. Dump N223 đo lại = **4 005 061 byte** (handover N223 ghi "197.121" là gid của `ls`, sai); dump N229 = 4 047 200 byte. `kiem-link` PASS · mermaid 215 khối / 0 lỗi | `5f54940d` |
| `ba` (nợ P3 (c) N229) | SRS `loy-001-diem-thuong.md` **v0.13**: §5.2 (hàng 7), §6.1, §6.2 (`0004`, `0010`), §7.3, §10, §11, §12 (2 hàng `D-503`), bảng đối chiếu `D-503`/`D-501` đổi từ "kế hoạch" sang as-built `file:dòng`. 0 đổi hợp đồng/BR/TC. ORCH chạy lại: `check-feature-doc.ps1 -WP14` **ĐẠT** (24/24 BR có test) · `kiem-link` PASS | `5f54940d` |
| **G6 lần 1** (`D-447`) | `gh workflow run ci.yml --ref feat/gd3-wp31-diem-thuong` — run **`49009840480`**, head `5f54940d`, attempt 1: `cong-15-buoc` **failure** ở bước [26] E2E · `e2e-playwright` **failure** (bước 9, ca thật) · `openapi-drift` success. Ca đỏ: `10-diem-thuong.spec.ts` TC-FE-11 ném `eCommerce:Loyalty:0002` (`NoEffectiveRule`) vì DB CI (DbMigrator Production) **không có rule điểm** (`OBS-4-1` lộ thành đỏ thật). Bằng chứng: `artifacts/agents/n230-ci/` | — |
| `decider` ⇒ `D-505` + `qa` | spec 10 tự đảm bảo rule fixture (`damBaoRuleFixture` chèn **chỉ khi thiếu**, `thuHoiRuleFixture` **vô hiệu hoá mềm**, không `DELETE` vì `LoyLedgerEntries.RuleId` append-only). `qa` đo local: DB mới (DbMigrator không Development) spec 10 **14 passed ×2 lượt**, DB seed Development **14 passed** (rule seed không đổi); ORCH chạy lại: `pnpm lint` 0 · `pnpm typecheck` 0 · `pnpm test` **272/272** · `check-agent-artifact -Kind testplan` DAT (24/24 BR) · `git diff --name-only 5f54940d..` chỉ 2 tệp e2e + docs · spec 10 = 14 `test(`, 0 `skip/fixme/only` | `5697d6a2` |
| **G6 lần 2** | run **`49014158632`**, head `5697d6a2`, attempt 1: `e2e-playwright` **success** · `openapi-drift` **success** · `cong-15-buoc` **failure** — bước [26] E2E nay **xanh** (`D-505` có hiệu lực), bước 27 so ảnh `UI-41` **26 failed · 4 skipped · 62 passed**. Phần lớn lệch **đúng 1712 px** (một hàng menu), `#16 customer/list` **64 666 px**. Bằng chứng: `artifacts/agents/n230-ci/lan2/` (`gate.log`, `visual.log`) | — |
| `decider` ⇒ `D-506` | chẩn đoán đã đối chiếu code: (i) WP-31 thêm mục menu `loyalty` ở `lib/menu.ts:85` + icon `Star` ⇒ sidebar đổi ở **mọi** ảnh có shell; (ii) `customer/[id]/page.tsx` thêm nút "Xem điểm" ⇒ `#17`; (iii) `#16` **không phải do giao diện** — nghi khách `e2e_loy_*` do spec 10 tạo (`donDiemThuong` cố ý không xoá khách) làm DS khách dài thêm; ảnh không có shell (`#2`, `en-E1`, `#15`) đều xanh. Cách sửa: `D-506` (xem §4). `check-agent-artifact -Kind decision -Id D-506` DAT | commit đóng phiên |

**Điều kiện `D-447` ①(5):** commit sau head chạy CI chỉ được chạm `docs/**`, `agents/state/**`, `artifacts/agents/**` — chưa áp dụng (chưa có run xanh).

## 2. Chưa xong / cắt giữa

`W31-5` **chưa đạt DoD**: G6 xanh chưa có ⇒ **chưa** `git push origin feat/gd3-wp31-diem-thuong:tich-hop/gd3-2` (`tich-hop/gd3-2` vẫn `3da19e7c`). Không tệp dở, không stash; cây sạch ngoài `docs/ops/UI-52-deploy.md.n218-khong-dung` (untracked cũ, ngoài mọi commit). Lần dispatch tiếp là **lần 3** (`D-506` ⑤: lần 3 đỏ ⇒ `PH dodang` + DEC; lần 4 chỉ khi có `D-xx` mới; lần 4 đỏ ⇒ `PH blocked`).

## 3. Migration đã áp

Không có (phiên này 0 migration, 0 `pg_dump`). DB do `qa` tạo `ecommerce_e2e_n230` đã `DROP`; `ecommerce_e2e_loy` giữ nguyên.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-505` | `TẠM CHỐT (DEC)` · `reviewBefore` = G6 lần 2 W31-5 / sprint review | Spec 10 tự đảm bảo rule fixture chỉ-khi-thiếu, thu hồi bằng vô hiệu hoá mềm; không đụng `ci.yml`/`tools/**`/code sản phẩm; (A) thay vì đặt Development cho bước migrate (chạm CI + lệch `TC-23`) |
| `D-506` | `TẠM CHỐT (DEC)` · `reviewBefore` = G6 lần 3 W31-5 / sprint review | Rebaseline **hẹp có bằng chứng vùng**: `qa` tái hiện trong container `u52-sinh-anh` (`docs/ops/UI-52-deploy.md` §5.1), seed theo đường CI; V1 = bbox `aside.ui-app-shell__sidebar`, V2 = vùng `actions` `PageHeader` của `#17`; chỉ rebaseline ảnh có lệch ngoài V1∪V2 **≤ 324 px**; tối đa 26 PNG, không `02-login`/`en-02-login`/`15-print-bill`/`story-*`; `#16` cô lập dữ liệu ở nguồn trước (spec 10 `afterAll` xoá **mềm** đúng `Id` khách `e2e_loy_*` của lượt); danh sách ảnh ghi ở testplan cùng commit; 2 lượt visual sạch cùng ngày VN |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **Việc đầu tiên: rebaseline theo `D-506`** (chủ `qa`; ORCH kiểm (a)–(f) của `D-506` ④ rồi **một** dispatch). Không lấy ảnh từ CI (artifact CI **không có PNG** — step 13 của `ci.yml` chỉ tải log + `Evidence.json`). Nợ cho người/`ops`: step 13 nên tải `test-results/**/*-diff.png` khi đỏ (`ci.yml` là tệp bảo vệ).
2. **Bước 27 và sau đó chưa từng chạy cho WP-31** (lần 1 dừng ở [26], lần 2 dừng ở 27): còn có thể lộ đỏ ở bước `11b` axe, bước 12 `Evidence.json`, bundle/perf. Nếu đỏ khác ⇒ `PH dodang` + DEC, **không** rerun cùng head.
3. **Phần dư chưa định vị** của vài ảnh (`#18` +758, `#19` +619, `#23` +578, `en-E2` +334, `#9` +316…) và `#12` không tất định (1895/1908 px; khớp nợ GUID `D-488` (4)(a)) — `qa` phân loại bằng ảnh diff ở bước A của `D-506`; vượt 324 px ngoài V1∪V2 ⇒ dừng ảnh đó, gọi DEC.
4. **Redis dùng chung (`db 0`)** làm `qa` đỏ giả TC-FE-01 khi chạy nhiều DB liên tiếp (cache OpenIddict của DB trước): đặt `Redis__Configuration=127.0.0.1:6380,defaultDatabase=<n>` riêng cho mỗi DB (log đỏ giữ ở `artifacts/agents/n230-qa/`).
5. **Còn nguyên từ N229:** `OBS-4-1` phần seed rule ở `tools/e2e.ps1` (nợ `ops`, `D-505` chỉ vá trong spec); P3 (a)(b)(d) của `rev` vòng 2; `TC-16`/`TC-20` hoãn; **header trần % redeem chưa áp (`D-500`, chặn release)**; **🚨 gateway kho POS/trả hàng không `[Authorize]` (`N226` §5 #1, chặn release)**; SRS §5.2 hàng 4 + ghi chú `D-167`/`D-168` còn "bảng chưa tạo ⇒ 0 migration hôm nay" cho `RetailBillId` (code có từ N223) và số dòng `:67/:100/:148/:244` ở §6.2 chưa xác minh lại ⇒ `ba` lượt sau.
6. **Hàng rào:** 3 cảnh báo "thiếu khối JSON cuối" (`ba` ×1, `decider` ×2) là dương tính giả (mọi báo cáo đều có khối JSON). 0 ghi ngoài vùng lọt (`git status` đối `scopes.json` sau mỗi vai: `ops` 1 tệp docs, `ba` 1 tệp docs, `qa` 2 tệp e2e + testplan).

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Gateway kho POS/trả hàng không `[Authorize]` (`N226` §5 #1) — giao hàng sửa cho chủ Inventory/POS? | **Giao** một hàng nhỏ trước release; chặn release | không đụng Inventory | dán sau `/chay-phien-code chuoi=gd3-2` ở phiên kế |
| 2 | Xoá `docs/ops/UI-52-deploy.md.n218-khong-dung`, DB `ecommerce_e2e_loy`, `artifacts/pg-dump/N229-W31-4.dump` khi không cần | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 3 | `ci.yml` step 13: tải `test-results/**/*-diff.png` khi đỏ (tệp bảo vệ — việc người/`ops`) | **Làm** — mỗi lần so ảnh đỏ hiện phải tái hiện trong container | `D-506` đi vòng bằng container | người sửa `ci.yml` (một commit riêng) |
| 4 | Câu cũ `N220`/`N224`/`N225` (PR nháp `tich-hop/gd3-2` → `main`) | như `N224` | — | như `N224` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W31-5` → mở lại `W31-5` (`dong-wp`, G6 lần 3 sau rebaseline theo `D-506`).**

- `PH next` trả `W31-5` (đang `dodang`); `PH start -Id W31-5`. Baseline: build 0 error/8 warning, unit **3557**, integration **486**, vitest **272**, `hooks` 49/49.
- `qa` làm bước A→D của `D-506` ② trong container `u52-sinh-anh` (một ngày VN, không vắt qua 17:00 UTC); ORCH kiểm (a)–(f) của `D-506` ④ rồi push và `gh workflow run ci.yml --ref feat/gd3-wp31-diem-thuong -f lyDo="N230 W31-5 G6 lan 3 (D-506)"` — **đúng một** lần. Xanh (`cong-15-buoc` attempt 1 success, `Evidence.json` `Passed`, đủ bước, `openapi-drift` success) ⇒ điền dòng G6 ở `docs/ops/LOY-001-deploy.md` §5 + `07` §13, kiểm `git diff --name-only <headSha>..HEAD` chỉ `docs/**`/`agents/state/**`/`artifacts/agents/**`, `git merge-base --is-ancestor origin/tich-hop/gd3-2 HEAD`, rồi `git push origin feat/gd3-wp31-diem-thuong:tich-hop/gd3-2` (chỉ fast-forward).

```text
Trạng thái phiên: DỞ DANG W31-5 → mở lại W31-5 (dong-wp: qa rebaseline hẹp theo D-506 trong container Linux, rồi MỘT dispatch ci.yml lần 3, xanh ⇒ FF tich-hop/gd3-2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `5f54940d` (deploy doc + SRS v0.13) · `5697d6a2` (`D-505` spec 10 + testplan) đã push; commit đóng phiên (`D-506` + handover + bảng + `07`) — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7c`. **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `ops` | 1 | `LOY-001-deploy.md`; 0 ngoài vùng |
| `ba` | 1 | SRS v0.13; 0 ngoài vùng; hook chặn Read/Grep 2 lượt đầu (đã dùng `codegraph_explore`) |
| `decider` | 2 | `D-505`, `D-506` |
| `qa` | 1 | spec 10 fixture rule; đỏ giả Redis dùng chung đã ghi |
| ORCH | — | `PH`, kiểm lại link/feature-doc/testplan/decision/lint/typecheck/vitest/hooks, commit/push, 2 dispatch `ci.yml` (run `49009840480`, `49014158632`), tải log + artifact |

Số lần chặn dừng: 0 (3 cảnh báo thiếu JSON: dương tính giả). Ngoài vùng lọt: **0**. Hạn mức `/usage`: chưa đo.

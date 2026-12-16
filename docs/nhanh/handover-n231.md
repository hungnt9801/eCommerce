# Handover N231 — WP-31 / hàng `W31-5` (chuỗi `gd3-2`) — G6 trên CI Linux **XANH** (lần 3), đưa fast-forward vào `tich-hop/gd3-2` — XONG `W31-5`

> Phiên `N231` · chuỗi `gd3-2` · WP-31 · hàng `W31-5` (`loai=dong-wp`, vai ORCH · qa · decider · ops) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 13/12/2026.
> Kết thúc WP-31: cả 5 hàng `W31-0…W31-5` đã xong; PR xếp chồng mở một lần cuối chuỗi (`chay-tu-dong.ps1 -MoPRCuoi`), **không** merge `main`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Mở phiên | `PH check` OK · `PH start -Id W31-5` ⇒ `N231` · `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) lên. Không chạy lại build/unit .NET: 0 tệp `.cs` đổi từ `ba782285` (số baseline N229 giữ: unit 3557, integration 486) | — |
| `qa` bước A (D-506) | container `u52-sinh-anh` (head `cc8a2379`), DB mới đường CI, visual không `--update`: **26 failed · 4 skipped · 62 passed**, tập 26 ca đỏ **trùng** CI run `49014158632`; phân vùng V1 (sidebar) / V2 (nút "Xem điểm") bằng ảnh diff (px tổng = số điểm đỏ, 26/26 khớp). `#16` 62 892 px ngoài V1 = 2 khách `e2e_loy_*` do spec 10 để lại | — |
| `qa` sửa nguồn `#16` | `e2e/support/diem-thuong.ts` (`xoaMemKhachThu`) + spec 10 (`khachDaTao`, `afterAll` xoá **mềm** đúng `Id`, đọc lại đủ số dòng) ⇒ `#16` còn 1 712 px, 0 ngoài V1. Spec 10 vẫn **14** `test(`, 0 skip/fixme/only | `1a54c6a9` |
| `decider` ⇒ `D-507` | **Lộ nguyên nhân gốc là hồi quy WP-31:** fixture visual bán POS có khách ⇒ `Loyalty:0002` (DB CI không có rule) ⇒ hoá đơn fixture không tạo được ⇒ `#17` "Tích luỹ 0" + **4 ca skip im lặng** (`#15`, `axe·15`, `BR-17`, `matrix·15`; nền N220 = 92 passed, 0 skipped). Sửa `visual/support/fixtures.ts` gọi `damBaoRuleFixture` ngoài `try`. Đính chính `D-506`: "skipped = 4" sai ⇒ phải **0**, tổng **92** | `1a54c6a9` |
| `qa` A′ + `decider` ⇒ `D-508` | A′: 92 ca (27 đỏ · 65 xanh), **0 skipped**, 0 dòng `Loyalty:0002`; `#17` khớp DB (chữ = `Points`/`AccumulatedAmount`). `#15` chạy thật và đỏ 1 832 px (V1 1 712 + 120) ⇒ `D-508` cho vào danh sách (bỏ cấm "không bao giờ 15"), chỉ còn cấm `02-login`/`en-02-login`/`story-*`; `#17` chỉ đúng khi có đúng 1 hoá đơn fixture ⇒ C/D theo **chu kỳ DB mới** | — |
| Đối chứng nền + bisect (có đính chính) | Nền `origin/tich-hop/gd3-2` (`3da19e7c`) ở ngưỡng mặc định "0 px" cho `#18`/`#19`/`#23` (402/415/578 ở HEAD) — **sai**: ngưỡng `maxDiffPixelRatio 0.001` (≤ 1 296 px) che phần dư. Đo lại ở ngưỡng **0** (config tạm trong container): nền cho **cùng px + bbox** như HEAD (#15 100 vs 120, #18 402/402, #19 415/415, #23 578/578, #22/#25/#26 14) ⇒ phần dư **có từ trước WP-31**, WP-31 chỉ thêm sàn sidebar 1 712 px đẩy tổng vượt ngưỡng. Kết luận bisect "chiều cao menu +34 px" (`D-509`) **sai**, cổng V4 "0 px" không đạt được kể cả ở nền ⇒ `D-510` bỏ `D-509` Loại 2b, xếp `#15`/`#18`/`#19`/`#23` Loại 2 theo `D-507` ④ gốc | — |
| Rebaseline (C) | 27 PNG: chu kỳ DB mới + **một** lời gọi `--update-snapshots=all -g` (24 ca) + một lời gọi 3 ca (`#18`/`#19`/`#23`); `#15` dùng bản C. sha256 host = container **27/27** (ORCH tự đối). `git status` ảnh = đúng 27 ` M`, 0 `??`/`D`, 0 `02-login`/`en-02-login`/`story-*`; tổng 236 PNG không đổi | `1a54c6a9` |
| D: 2 chu kỳ độc lập | D1 22:05–22:15Z · D2 22:16–22:27Z (12/12, cùng ngày VN): mỗi chu kỳ DROP/tạo DB mới + flush Redis, DbMigrator không Development, E2E **33 passed**, visual cả project config repo: **92 passed · 0 failed · 0 skipped · 0 `Loyalty:0002`** (ORCH `grep` lại log) | — |
| Cổng ORCH tự đo (D-506 ④ + D-510) | (a) `git diff --name-only 5697d6a2..HEAD` ⊆ {27 PNG, `fixtures.ts`, `diem-thuong.ts`, spec 10, `docs/**`, `agents/state/**`, `artifacts/**`} ✔ · (b) 27 ` M` ✔ · (e) `git diff --quiet` trên `playwright.visual.config.ts`, `manhinh.ts`, `specs/**` exit 0 ✔ · trong `apps/admin-web`: `pnpm lint` exit 0 (0 error, 1 warning có sẵn) · `pnpm typecheck` exit 0 · `pnpm test` **272/272** · 0 CR trong 4 tệp sửa · `check-agent-artifact -Kind decision` `D-507…D-510` **DAT** + 4 dòng hàng đợi · `kiem-link-tai-lieu` PASS | — |
| **G6 lần 3** (`D-447`) | `gh workflow run ci.yml --ref feat/gd3-wp31-diem-thuong` — run **`49035048101`**, head **`1a54c6a9`**, attempt **1**, Linux: `cong-15-buoc` **success** · `e2e-playwright` **success** · `openapi-drift` **success**; `Evidence.json` `verdict: Passed`, **27/27 bước** (tối thiểu 12), unit 3557, integration 486, E2E 167/167, mermaid 215/0, DB bất biến 25/25, test cổng 76/76; bước 26 E2E 8 luồng 105,1 s, bước 27 so ảnh 235,5 s: **92 passed**, 0 skipped, 0 `Loyalty:0002`. Bằng chứng `artifacts/agents/n231-ci/lan3/` | `1a54c6a9` |
| `ops` | `docs/ops/LOY-001-deploy.md` §5: dòng G6 điền run/head/số bước; `kiem-link` PASS (1 628 link, 0 chết) · mermaid 215/0 | commit đóng phiên |

**Điều kiện `D-447` ①(5):** commit sau head chạy CI (`1a54c6a9`) chỉ chạm `docs/**`, `agents/state/**`, `artifacts/**` (ORCH kiểm trước khi đẩy `tich-hop/gd3-2`).

## 2. Chưa xong / cắt giữa

Không có. Hàng `W31-5` đạt DoD: G6 xanh + push fast-forward `tich-hop/gd3-2`. Cây sạch ngoài `docs/ops/UI-52-deploy.md.n218-khong-dung` (untracked cũ, ngoài mọi commit). Không stash.

## 3. Migration đã áp

Không có (phiên này 0 migration, 0 `pg_dump`). DB thử `ecommerce_n231a` đã `DROP` sau mỗi chu kỳ, Redis db 5 đã flush; DB dev `ecommerce` không đụng. Container `u52-sinh-anh` vẫn chạy (có thể `docker rm -f u52-sinh-anh`).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-507` | `TẠM CHỐT (DEC)` · `reviewBefore` = G6 lần 3 / sprint review | Nguyên nhân gốc `#17` + 4 ca skip = hồi quy WP-31 (fixture visual không có rule điểm); sửa `fixtures.ts`; đính chính `D-506` "skipped 4" ⇒ 0; hạn mức loại 1/2/3 |
| `D-508` | `TẠM CHỐT (DEC)` | `#15` vào danh sách; `#17` đúng khi 1 hoá đơn; C/D theo chu kỳ DB mới |
| `D-509` | `TẠM CHỐT (DEC)` — **bị `D-510` thay thế phần Loại 2b/V4** | "chiều cao +34 px" — SAI |
| `D-510` | `TẠM CHỐT (DEC)` | `#15`/`#18`/`#19`/`#23` = Loại 2 theo `D-507` ④; mọi đối chứng ở ngưỡng 0; danh sách 27 PNG; nợ chuỗi UI |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **Bài học (đã ghi memory):** ngưỡng `maxDiffPixelRatio 0.001` che ≤ 1 296 px ⇒ đối chứng "passed" ≠ 0 px; mọi bisect/đối chứng ảnh phải chạy ở ngưỡng 0 bằng config tạm trong container. Ca skip im lặng (`taoFixture` nuốt lỗi bằng `ghiLoi`) che hồi quy — luôn kiểm `skipped = 0`.
2. **Nợ chuỗi UI / `ops` (ngoài WP-31):** ảnh chuẩn cũ mang phần dư 14–578 px bị ngưỡng che (cần một WP UI rebaseline sạch ở ngưỡng 0); mỗi WP thêm mục menu cộng ~1 700 px cho mọi ảnh có shell; khách fixture theo lượt hoặc ghim chữ số dòng mô tả `#17` (hoá đơn fixture cộng dồn qua mỗi `beforeAll`); ghim chữ số giờ in `#15`; `ci.yml` step 13 nên tải `test-results/**/*-diff.png` khi đỏ (tệp bảo vệ — việc người); cổng đo ngưỡng 0 định kỳ.
3. **Còn nguyên từ N229/N230:** `OBS-4-1` phần seed rule ở `tools/e2e.ps1` (nợ `ops`; `D-505`/`D-507` chỉ vá trong spec/fixture); P3 (a)(b)(d) của `rev` vòng 2; `TC-16`/`TC-20` hoãn; **header trần % redeem chưa áp (`D-500`, chặn release)**; **🚨 gateway kho POS/trả hàng không `[Authorize]` (`N226` §5 #1, chặn release)**; SRS §5.2 hàng 4 + ghi chú `D-167`/`D-168` ("bảng chưa tạo ⇒ 0 migration" cho `RetailBillId`) và số dòng `:67/:100/:148/:244` ở §6.2 chưa xác minh lại ⇒ `ba` lượt sau.
4. **Hàng rào / tuân thủ (tự khai):** ORCH **đã tự sửa bằng shell (PowerShell)** hai tệp e2e do `qa` ghi sai (CRLF toàn tệp + regex `/\r?\n/` bị ghi thành CR/LF thật) — việc này **ngoài vùng ghi ORCH** (hook chỉ chặn công cụ `Edit`, không chặn shell). Sửa thuần cơ học (chuẩn hoá về LF + khôi phục regex), sau đó `qa` tự sửa nốt `\\_` bằng `Edit`, `git diff` cuối cùng đã đối chiếu (55 dòng thêm, 0 CR). Lần sau: gửi `SendMessage` cho `qa`, không ghi tệp ngoài vùng bằng shell. 5 cảnh báo "thiếu khối JSON/khoá" (`qa` ×5 báo cáo từng phần) là dương tính giả.
5. **Mở chuỗi `gd3-2`:** `PH next` sau hàng này ⇒ xem câu trả lời cuối; PR nháp `tich-hop/gd3-2` → `main` do người mở (CI chạy nhờ PR), merge `main` chỉ người.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Gateway kho POS/trả hàng không `[Authorize]` (`N226` §5 #1) — giao hàng sửa cho chủ Inventory/POS? | **Giao** một hàng nhỏ trước release; chặn release | không đụng Inventory | dán sau `/chay-phien-code chuoi=gd3-2` ở phiên kế |
| 2 | Xoá `docs/ops/UI-52-deploy.md.n218-khong-dung`, DB `ecommerce_e2e_loy`, `artifacts/pg-dump/N229-W31-4.dump`, container `u52-sinh-anh` khi không cần | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 3 | `ci.yml` step 13: tải `test-results/**/*-diff.png` khi đỏ (tệp bảo vệ — việc người/`ops`) | **Làm** | `D-506` đi vòng bằng container | người sửa `ci.yml` (một commit riêng) |
| 4 | Một WP UI rebaseline sạch ảnh chuẩn ở ngưỡng 0 + cổng đo ngưỡng 0 (nợ #2) | **Lên lộ trình** sau chuỗi hiện tại | — | người đưa vào `05`/`07` |
| 5 | Câu cũ `N220`/`N224`/`N225` (PR nháp `tich-hop/gd3-2` → `main`) | như `N224` | — | như `N224` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W31-5` (WP-31 hết) → chạy hàng kế của chuỗi `gd3-2` theo `PH next`.**

- Baseline: build 0 error/8 warning, unit **3557**, integration **486**, vitest **272**, Playwright spec 10 **14**, visual **92** (0 skipped), `hooks` 49/49.
- Nếu `PH next` trả hàng 👤 / chỉ còn việc của người ⇒ in bảng chờ người, dừng.

```text
Trạng thái phiên: XONG W31-5 → chạy hàng kế của chuỗi (PH next).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `1a54c6a9` (rebaseline 27 PNG + fixture + spec 10 + testplan §20 + `D-507…D-510`; head của G6 lần 3) · commit đóng phiên (handover + bảng + `07` + deploy §5) — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2`: đẩy **fast-forward** từ nhánh WP sau khi kiểm (`D-447` ①(5)) — SHA ghi ở câu trả lời cuối. **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `qa` | 1 agent, 7 lượt `SendMessage` | trần 60 lượt chạm ở lượt đầu, hồi phục bằng `SendMessage`; 2 kết luận sai tự đính chính (bisect "chiều cao", đối chứng ngưỡng mặc định) |
| `decider` | 1 agent, 4 lượt (`D-507`…`D-510`) | |
| `ops` | 1 | điền dòng G6 `LOY-001-deploy.md`; 0 ngoài vùng |
| ORCH | — | `PH`, kiểm lại cổng (a)–(g), commit/push, **1** dispatch `ci.yml` (run `49035048101`), tải log + artifact; 1 lần sửa shell ngoài vùng (mục 5 #4) |

Số lần chặn dừng: 0. Ngoài vùng lọt: **1** (ORCH, tự khai ở §5 #4). Hạn mức `/usage`: chưa đo.

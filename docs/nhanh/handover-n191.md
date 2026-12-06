# Handover N191 — WP-52 / hàng `U52-b4` (chuỗi `ui-2`) — XONG

> Phiên `N191` · chuỗi `ui-2` · WP-52 · hàng `U52-b4` (`qa · fe · ops · rev`, bước U2 dựng) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `9864236` · ngày 05/12/2026.
> Kết quả: **U52-b4 XONG** — áp `D-414` (người chốt 05/12): `BR-08` đổi sang **median ≤ 16,7 ms VÀ max ≤ 25 ms**
> (p95 chỉ in, không chặn); vá **flaky E2E ⑥** do React issue 37805 + seed E2E chạy lại được.
> Bằng chứng Linux: E2E **8/8 × 2 lượt liền** (fresh DB), visual route **92/92** và **236/236 PNG byte-identical**,
> bước 16 trên máy rảnh **exit 0**. `U52-4` (dong-wp) mở lại ở phiên sau; **chưa** FF `tich-hop/ui`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline phiên (host) | build **0 error / 9 warning** (4 m 02 s) · unit **2 691/2 691** (16 s) · link **PASS** (1 557 link / 3 353 backtick lúc mở) · hooks **49/49** · mermaid **214 khối / 0 lỗi** · probe **WP-52 exit 0** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` · `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` |
| **`fe`** — vá sản phẩm | `OrderActions.tsx` +33 dòng: sau `router.refresh()` hẹn 2 state update lành tính ở **1 s / 2,5 s** để cứu transition khi **React issue 37805** rơi ping render-phase; timer dọn khi unmount. Giữ toast/2 endpoint/payload/single-flight/`data-testid`/URL | `apps/admin-web/components/order/OrderActions.tsx:71-101,164`; trace CI `47436595759` (RSC `net::ERR_ABORTED`, DOM đứng 20,15–35 s, server 0 lỗi) |
| **`ops`** — cổng perf | `kiem-hieu-nang-datatable.ps1`: cổng **median ≤ 16,7 + max ≤ 25** (p95 in, không chặn), tham số `NguongMedianMs`/`NguongMaxMs`, thêm `-ChiDocBaoCao` để test tất định; `kiem-tat-ca.ps1` nhãn/D-414; `test-cong-kiem.ps1` thêm **P1–P7**; deploy doc §11 | `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc`: **P1–P7 PASS 7/7**; tổng **63/64** — Y1 đỏ do 2 launcher local gitignored (`.git/info/exclude`: `tools/ecommerce-run-chung.ps1`, `tools/ecommerce-start.ps1`), **không** do thay đổi; container sạch exit 0 |
| **`qa`** — harness + seed | `patterns.spec.ts`: `pass = median ≤ 16,7 && max ≤ 25`, tính từ **giá trị đã làm tròn 2 chữ số** ghi JSON (khớp công cụ); báo cáo thêm `nguongMedianMs`/`nguongMaxMs`, giữ p95. `don-hang.ts`: duy nhất do **caller** (`number = E2E-DH-${runId}`, `CheckoutIdempotencyKey`/`ConcurrencyStamp = e2e-${runId}`, guard **64/40/128**). E2E ⑥ `runIdDon` 17 (11+6 hex) ⇒ number **24**; fixture visual `${runId}-${nhan}` 26 ⇒ number **33** (đúng baseline #6/#7) | `apps/admin-web/e2e/**`; testplan §7; `check-agent-artifact -Kind testplan -Srs docs/ui/11-ci-linux.md` exit 0 · **15/15 BR** |
| **`ux`** — đặc tả | `docs/ui/05-bang-loc.md` BR-08 và `docs/ui/12-bundle.md` BR-10/§5/§8 chuyển sang **median ≤ 16,7 + max ≤ 25** (`D-414`), p95 theo dõi; không đổi BR khác | link PASS · mermaid 214/0 |
| **`rev`** | `docs/reviews/UI-52-review.md` + mục N191: **VERDICT: PASS · P1 = 0** (1 P2 + 3 P3). K-04 **560 dòng** (trừ migration 0) | `check-agent-artifact -Kind review` exit 0 · `verdict=PASS · P1=0` |
| **Linux — cổng đầy đủ (lượt 2)** | `u52-sinh-anh` (Ubuntu 24.04 · .NET 10.0.400 · node v24.16.0 · pnpm 10.22.0) · DB `ecommerce_u52_n191` 144 bảng · Redis db12. Bước **1–15 XANH**: build 0 lỗi (177,8 s) · unit **2 691** · integration **171** · mermaid **214/0** · cổng tài liệu WP-52 xanh · FE typecheck/Vitest/lint/contrast/storybook · i18n **1 661 = 1 661** · bundle **9/9 < 204 800 B** · gen:api **0 diff** · DB **25/25** · test-cổng **exit 0** (gồm P1–P7) | `artifacts` log `/work/.logs/n191-g6b.log`; cần `GITHUB_HEAD_REF=feat/ui-wp52-ci-linux` vì `/work` không có `.git` (lượt 1 dừng bước 6 vì WP `auto`) |
| **Bước 16 — perf** | Lượt cổng (máy bận): median 16,70/16,60 nhưng **max 169,70 ms** (outlier scheduler/GC Docker Desktop) ⇒ exit 1. Chạy lại idle sau khi vá làm tròn/nguồn: **exit 0** — `patterns-datatable--rows-1000` median **16,70** · max **23,60** · p95 17,20 · 122 frame; `templates-crud-danhsach--rows-1000` median **16,60** · max **21,00** · p95 18,50 · 121 frame; `tatCaDat=True` | `pwsh -File tools/kiem-hieu-nang-datatable.ps1`; số **thẩm quyền** là CI Linux `47436595759` (median 16,70/16,60 · max 22,70/21,20) — `D-410` ①(2): Docker Desktop không thẩm quyền |
| **E2E — 2 lượt liền** | Lượt A: **8/8** (53,1 s) · lượt B: **8/8** (55,3 s), mỗi lượt **DB sạch mới** (drop/create + `DbMigrator` + `FLUSHDB` db12), exit 0; ca ⑥ xanh (workaround + seed) | `pwsh -File tools/e2e.ps1` trong container; `/work/.logs/n191-final.log` |
| **Seed-retry diagnostic** | Gọi `gieoDonHang` 2 lần với **cùng `runId` toàn cục**, mỗi lần `runId` đơn mới (11+6 hex) ⇒ 2 đơn khác id/number, không trùng `IX_OrdOrders_TenantId_Number` / `IX_OrdOrders_TenantId_CheckoutIdempotencyKey` — **1 passed** | spec tạm `e2e/tests/99-tam-seed-retry.spec.ts` (đã xoá); log `SEED_RETRY_EXIT=0` |
| **Visual route** | **92/92 passed (6,7 m)** exit 0, **không `--update`**; **236/236 PNG byte-identical** host ⇔ container; axe matrix `critical=0`, `soRouteBoQua=0` (serious **20** là nợ kế thừa `D-405` ②) | `pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts`; `/work/.logs/n191-final.log`; sha256 236/236 |
| Phạm vi git | **0 `.cs` · 0 migration · 0 gói · 0 lock · 0 `ci.yml` · 0 `schema.d.ts` · 0 ảnh baseline đổi**; chỉ `apps/admin-web/components|e2e`, `tools/kiem-*`, `docs/ui|tests|ops|reviews`, state/handover | `git diff 9864236..HEAD --stat` |

## 2. Chưa xong / cắt giữa

- **Không có việc dở của `U52-b4`.** DoD hàng đạt: `D-414` + công cụ/negative control, E2E ⑥ + seed retry, E2E 8/8 ×2
  (fresh DB), visual route 92/92 (0 ảnh đổi), `rev` PASS P1=0.
- **G6 `-DayDu` chưa có một lượt xanh trọn trong container** vì **bước 16 max** có outlier trên Docker Desktop khi máy bận
  (169,7/34,9 ms). Số **thẩm quyền** là **CI Linux máy rảnh** (`D-410` ①(2)); trên máy rảnh bước 16 đã **exit 0**.
  Việc chạy/đóng G6 là **`U52-4`** (phiên sau), không phải hàng này.
- **`U52-4`** (dong-wp) chưa chạy; **chưa** FF `tich-hop/ui`.

## 3. Migration đã áp

**Không có.** 0 `.cs`, 0 migration. DB `ecommerce_u52_n191` chỉ là fixture (144 bảng, không dữ liệu thật);
Redis **db12** đã `FLUSHDB` trước mỗi lượt. Không đụng DB dev/production, không `DROP DATABASE` ngoài DB fixture.

## 4. Quyết định mới

- **`D-414`** (người chốt, 05/12/2026): `BR-08` → **median ≤ 16,7 ms VÀ max ≤ 25 ms**; p95 in để theo dõi, không chặn;
  thêm `U52-b4` (tiêu chí + E2E ⑥ + seed chạy lại được). Đây là quyết định **người**, đã áp; không có `D-xx` DEC mới.
- Áp `D-410` (G6 Linux; perf container không thẩm quyền; không FF khi G6 chưa xanh) và `D-413` (route 0 ảnh đổi).
- **0 `D-xx` TẠM CHỐT DEC mới** trong phiên; `check-agent-artifact -Kind decision` exit 0.

## 5. Nợ / rủi ro

1. **`max ≤ 25` nhạy nhiễu máy** (rev **N191-P2-1**, không chặn): một spike GC/scheduler làm đỏ dù median hoàn hảo.
   **Không nới ngưỡng**; quy ước **CI Linux máy rảnh** là thẩm quyền (`D-410`), chủ `U52-4`/CI. Container bận
   từng cho max 169,7/34,9 ms — ghi trung thực, **không** coi là xanh.
2. **Workaround React 37805** hẹn 2 re-render phụ mỗi mutation (rev **N191-P3-1**): vô hại; **gỡ** state/2 timer khi
   Next/React trong repo được vá. Chủ `fe`.
3. **Y1 local** (host): 2 launcher gitignored trong `.git/info/exclude` làm `test-cong-kiem` 63/64; container sạch exit 0.
   Không phải nợ sản phẩm (`D-339`).
4. **`U52-n1` (người)** vẫn là phép thử thẩm quyền CI Linux (bundle + perf + visual + required check); **`U52-n2`** ký GĐ3 +
   PR gộp `tich-hop/ui → main` (`D-407`). Không có câu hỏi mới cần người trả lời.
5. **Seed E2E** duy nhất do caller; nếu thêm caller mới phải truyền `runId` duy nhất và giữ độ dài 24 (E2E) / 33 (fixture)
   để ảnh #6/#7 không lệch. Testplan §7.3 ghi quy tắc.
6. **Môi trường container** cần 5 thích ứng `docs/ops/UI-52-deploy.md` §10.5 + `GITHUB_HEAD_REF` khi `/work` không có `.git`.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-52 (hàng `U52-b4`) → mở `U52-4` (dong-wp).**

- Mở `U52-4`: F6 OPS + G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` trong **Linux** (container `u52-sinh-anh` hoặc CI
  `ubuntu-latest`), DB sạch + `DbMigrator` + Redis db12; **idle** để bước 16 không dính scheduler spike; nếu max vẫn vượt
  25 ms do máy bận ⇒ ghi trung thực, dùng số CI (`D-410`), **không** nới ngưỡng.
- G6 xanh ⇒ FF `tich-hop/ui` (chỉ fast-forward; bị từ chối ⇒ `PH dodang`, không force/merge). G6 chưa xanh ⇒ `PH blocked`.
- Giữ `GITHUB_HEAD_REF=feat/ui-wp52-ci-linux` khi chạy probe trong `/work` không có `.git`; LF archive + 5 thích ứng §10.5.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `9864236`; **8 commit N191** (`809dba9` → `dc90bb4`) +
  `71376c1` (review/testplan/handover) + `d41c3d9` (registry `U52-b4` xong) + commit điền SHA này. Đã **push** nhánh WP.
- **Chưa** đưa vào `tich-hop/ui` (G6 thuộc `U52-4`; `D-410` ⑥(5)); **chưa** có PR (PR gộp mở ở `U52-n2` theo `D-407`).
- **Đường lùi**: revert các commit N191 theo nhóm (`feat` workaround / `test` harness+seed / `chore` tools / `docs`);
  0 DB · 0 migration · 0 gói · 0 ảnh baseline đổi.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `fe` | 1 | 0 | 1 tệp sản phẩm; build Windows EPERM `D-335` (môi trường, ORCH build container) |
| `ops` | 1 | 0 | chạm trần 30 turn sau khi đã ghi đủ tệp; ORCH chạy lại P1–P7 (7/7) |
| `qa` | 6 lượt nhỏ | 0 | harness/seed/testplan; các vòng hẹp do chi tiết fixture (làm tròn, `ConcurrencyStamp` 40, độ dài số đơn 24/33) |
| `ux` | 1 | 0 | 2 tệp đặc tả |
| `rev` | 2 | 0 | chạm trần turn lần 1 (chưa ghi tệp); resume ghi PASS/P1=0 |
| **ORCH** | — | **0** | baseline, gate Linux, E2E/visual, seed-retry, checker, commit/push, handover |

Cảnh báo hook: các vai `fe`/`qa`/`ux`/`rev` bị báo thiếu khối JSON cuối ở lần dừng (hành vi hook, không phải lọt vùng ghi);
`git status` chỉ có tệp thuộc vùng ghi của vai/ORCH; không có tệp ngoài phạm vi.

# Bảng phiên chạy — chuỗi nền tảng UI số 2 (`ui-2`)

> Tiếp nối [chuỗi `ui-1`](bang-phien-ui-1.md) (đã đóng 03/12/2026 — [biên bản](../bien-ban-dong-chuoi-ui-1-2026-12-03.md)). Mục tiêu: **CI Linux xanh**
> cho phần UI (ảnh chuẩn so ảnh sinh trên Linux, áp bản vá [`UI-51-ci-patch.md`](../ops/UI-51-ci-patch.md)) rồi **merge `main` bằng PR xếp chồng theo WP**.
> Quyết định: **`D-404`** (người, 03/12/2026). Một WP: **WP-52** ([07 §WP-15+](../nhanh/07-ke-hoach-trien-khai.md)), nhánh `feat/ui-wp52-ci-linux`, tích hợp `tich-hop/ui`.
> Dây chuyền: [`.claude/skills/ui-pipeline/SKILL.md`](../../.claude/skills/ui-pipeline/SKILL.md) trong `/chay-phien-code`.
> Nguồn sự thật: `agents/state/phien-ui-2.json`; bảng §3 **sinh bằng script** (`phien.ps1 -Chuoi ui-2 sync`), không sửa tay.

## 0. Chạy tự động

```powershell
pwsh -File tools/agents/chay-tu-dong.ps1 -Chuoi ui-2 -ChiTiet -KhongKiemCI
```

`-KhongKiemCI` theo `D-404` ⑤ (`tich-hop/ui` chưa có lần `ci` xanh). Dừng ở hàng 👤 `U52-n1` (người áp CI) và `U52-n2` (người ký GĐ3 + merge `main`).
Hàng 👤 xong: `pwsh -File tools/agents/phien.ps1 -Chuoi ui-2 done -Id <hàng> -Evidence "<tệp biên bản>"` rồi chạy lại lệnh trên.

## 1. Luật của chuỗi

- Giữ nguyên luật `ui-1` §2 (tuần tự, so ảnh là hợp đồng, đỏ ⇒ không commit phần đỏ, không migration, không đổi `schema.d.ts`).
- **Không** nới `maxDiffPixelRatio`, **không** bỏ ca, **không** `continue-on-error` để CI xanh; ảnh chỉ sinh lại theo danh sách của `U52-1`.
- Agent **không** sửa `.github/workflows/ci.yml`, **không** đổi branch protection, **không** merge `main` (`CLAUDE.md` §5).

## 2. Việc của người

1. Sau `U52-4`: áp bản vá CI (hàng `U52-n1`).
2. Sau `U52-n1`: ký biên bản người cho mã GĐ3 còn tạm duyệt, mở PR xếp chồng, tự merge (hàng `U52-n2`).

## 3. Bảng

<!-- BANG-PHIEN:BAT-DAU -->
| # | Đợt | Nội dung | Vai | Phụ thuộc | Prompt để dán | Phiên | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|---|---|---|---|---|---|
| `U52-1` | WP-52 | Đặc tả docs/ui/11-ci-linux.md: (1) cách sinh **ảnh chuẩn so ảnh trên Linux** cho 27 route + ảnh story (container Linux ghim đúng bản `@playwright/test` của repo hoặc job `workflow_dispatch` tạm — nêu cả hai, đo thời gian/rủi ro font), quy ước ảnh theo nền tảng (`D-331`), danh sách ảnh dự kiến đổi = toàn bộ bộ Windows; (2) chọn dạng bản vá CI theo `docs/ops/UI-51-ci-patch.md` §3 (job `ui-cong` hay chỉ bước 11b trong `cong-15-buoc`), ngưỡng axe P1 = 0; (3) kế hoạch **PR xếp chồng** `tich-hop/ui` → `main` theo WP (thứ tự, nhánh nguồn mang `wp-NN` để cổng tài liệu suy được WP, base từng PR, phụ thuộc biên bản người ký GĐ3 cho `MergeMain`); decider ghi `D-xx` cho (1)(2)(3) | arch · docrev · decider | — | `/chay-phien-code chuoi=ui-2 U52-1` | N180, N181 | ✅ Hoàn thành | DOCREV vong 3 DOC-OK 0 P1/2 P2/2 P3; check-agent-artifact docreview + decision D-405/D-406 DAT exit 0; kiem-link PASS 486/1519/3187; mermaid 214/0; hooks 49/49; 0 tep code; D-406 TAM CHOT (reviewBefore U52-n1/U52-n2/merge main/release); base f486072 · `docs/nhanh/handover-n181.md` |
| `U52-2` | WP-52 | ops · qa dựng theo `U52-1`: script/khối lệnh sinh ảnh chuẩn Linux (không nới `maxDiffPixelRatio`, không bỏ ca), sinh lại **chỉ** ảnh trong danh sách của `U52-1`, so ảnh trên Linux xanh; ghi cách chạy lại vào docs/ops/UI-52-deploy.md; 0 đổi mã sản phẩm | ops · qa | U52-1 | `/chay-phien-code chuoi=ui-2 U52-2` | N182, N183, N184 | ✅ Hoàn thành | D-409; route 92/92 x2 exit0 (6.6/6.7m); story 386/386 x2 exit0 (13.5/13.6m); git status __screenshots__ 1 M (#13), 235 byte-identical; axe critical 0/soRouteBoQua 0; light gate 62/63 Y1 env (57/57 khi an 3 launcher); 0 product code, 0 migration · `docs/nhanh/handover-n184.md` |
| `U52-3` | WP-52 | qa · a11y · rev: testplan phủ BR của docs/ui/11-ci-linux.md; so ảnh Linux 0 lệch ngoài danh sách; axe `axe-summary.json` critical = 0; negative control (đổi 1 pixel token ⇒ đỏ); rev PASS P1=0 | qa · a11y · rev | U52-2 | `/chay-phien-code chuoi=ui-2 U52-3` | N185 | ✅ Hoàn thành | N185 U52-3: testplan 15/15 BR DAT; a11y PASS P1=0; rev PASS P1=0; visual route 92/92 exit0 6.6m; story 386/386 exit0 13.6m; images 236 (163 M, 0 A/D); axe critical 0 + soRouteBoQua 0; NC-UI52-1 exit1->exit0; E2E 8/8 53.4s; kiem-tat-ca 15/15 exit0; checker DAT; 0 code/0 migration; base 58ebc92; handover-n185 · `docs/nhanh/handover-n185.md` |
| `U52-b1` | WP-52 | Phân tích nợ ngân sách bundle (`D-411`, `D-361`): 9/9 route danh sách 317–322 KB > 200 KB. Dùng **số CI Linux** của PR thử (`D-411` ②) + bundle analyzer (decider ghi `D-xx` nếu thêm devDependency) chỉ ra module nào nạp vào trang danh sách mà không dùng (dự kiến: form kit RHF/Zod, overlay/DatePicker/Combobox, TanStack virtual, primitive nạp nguyên khối qua `index.ts`); đặc tả cách tách (`next/dynamic`, import đường dẫn con, `sideEffects`) + số KB dự kiến giảm từng route, viết vào docs/ui/12-bundle.md; docrev DOC-OK — **Số CI Linux thẩm quyền (run 47340026603, PR #24, commit thử fe05c8f, bước [12] `-DayDu`):** product/item 317494 B · inventory/bill 322489 · order/manage 319382 · customer/list 317936 · pos/bill/list 319993 · promotion 319591 · notifications/queue 321385 · notifications/batches 320905 · notifications/templates 319916 (ngưỡng 204800 B). 9 route chênh nhau ≤ 5 KB ⇒ phần **dùng chung** (framework + layout/shell + `@ecommerce/ui` nạp qua `index.ts`) chiếm gần hết; 5 route có `DangKy` từ WP-45 (261–266 KiB) ⇒ **hồi quy khoảng 50 KB sau WP-45** (nghi shell WP-47: CommandPalette `cmdk`, menu, Accordion). Cổng dừng ở bước 12 ⇒ p95 DataTable và so ảnh Linux trên CI **chưa đo**; E2E 8/8 xanh; bước 11b exit 2 vì chưa tới visual (đúng thiết kế). Log: artifacts/ci/47340026603/ (gitignored, chỉ có trên máy dev). | arch · ux · docrev · decider | U52-3 | `/chay-phien-code chuoi=ui-2 U52-b1` | N187 | ✅ Hoàn thành | N187 U52-b1: DOCREV vong2 DOC-OK P1=P2=P3=0; check-agent-artifact docreview DAT; decision D-412 DAT; probe WP-52 XANH; link PASS 518/1553/3316; mermaid 214/0; hooks 49/49; 0 code/0 migration/0 PNG; docs/ui/12-bundle.md 451 dong/12 BR + analysis 277 dong + D-412; base 06b401f · `docs/nhanh/handover-n187.md` |
| `U52-b2` | WP-52 | ds · fe dựng theo `U52-b1`: tách code để mọi route danh sách < 200 KB gzip, **không** đổi giao diện/hành vi (0 lệch so ảnh Linux), giữ `data-testid`/URL; nếu p95 DataTable trên CI đỏ thì sửa cùng hàng này; test + axe | ds · fe | U52-b1 | `/chay-phien-code chuoi=ui-2 U52-b2` | N188 | ✅ Hoàn thành | Bundle Linux 9/9 < 204800B (b89821d: max 200006B inventory/bill; log artifacts/agents/n188/bundle-b2.log); test Linux ui 893/893 + admin 162/162; typecheck/lint 0; Next+storybook build exit 0; gen:api 0 diff; i18n 1661=1661; contrast 14/14+28/28; kiem-tat-ca Windows 1-14 xanh, 15 62/63 Y1 launcher cuc bo D-339; anh route 0 pixel do ma (doi chung 7bd290d vs b89821d cung 129678px tren #4, #3 pass ca hai); 0 goi/0 lock/0 ci.yml/0 schema/0 migration; D-412; SHA b89821d · `docs/nhanh/handover-n188.md` |
| `U52-b3` | WP-52 | qa · rev: đo `kiem-ngan-sach-bundle.ps1` **trong container Linux** (9/9 route < 200 KB), so ảnh route + story Linux 0 lệch, E2E 8/8, review PASS P1=0; vẫn > 200 KB ⇒ `PH blocked` + câu ngoại lệ cho người (`D-411` ④) | qa · rev | U52-b2 | `/chay-phien-code chuoi=ui-2 U52-b3` | — | ⬜ Chưa bắt đầu | D-411 |
| `U52-4` | WP-52 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu`; docs/ops/UI-52-deploy.md có đường lùi (khôi phục bộ ảnh Windows); `07` §13 một dòng ⇒ đẩy fast-forward vào `tich-hop/ui` | ops · ORCH | U52-b3 | `/chay-phien-code chuoi=ui-2 U52-4` | N186 | ⬜ Chưa bắt đầu | Mở lại sau U52-b3 (D-411); G6 chạy trong Linux (D-410) |
| `U52-n1` | WP-52 | **Người** áp bản vá CI vào `.github/workflows/ci.yml` theo dạng `U52-1` chọn (một commit riêng, không gộp việc khác), xác nhận required check trên GitHub (không tự đổi branch protection), chạy thử một PR `feat/ui-wp52-ci-linux` → `tich-hop/ui` để CI Linux xanh; ghi `docs/bien-ban-duyet-ui-2-ci-<ngày>.md` | người | U52-4 | — (việc của người) | — | 👤 Chờ người |  |
| `U52-n2` | WP-52 | **Người** (theo `D-407`): ký docs/bien-ban-duyet-gd3-2026-12-03.md (nháp `artifacts/agents/gd3-ky/`, 7 mã bắt buộc + xác nhận `PRC-001`/`INV-001`; kiểm migration `Add_Voucher_Status_Check`), chạy `probe-cong-tai-lieu.ps1 -CheDo MergeMain -WP WP-NN` cho WP 16, 17, 18, 22–26, 41–52 (mọi exit 0), mở **một** PR `tich-hop/ui` → `main`, mọi job kỹ thuật xanh, bỏ qua **chỉ** 2 cổng tài liệu bằng quyền admin, merge bằng merge commit; theo dõi lần `ci` đầu trên `main`; ký biên bản đóng chuỗi `ui-2` | người | U52-n1 | — (việc của người) | — | 👤 Chờ người | Sửa theo D-407 (thay PR xếp chồng của D-405 ③) |
<!-- BANG-PHIEN:KET-THUC -->

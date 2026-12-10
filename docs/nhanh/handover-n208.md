# Handover N208 — WP-53 / hàng `W53-4` (chuỗi `gd3-2`) — XONG: F4 QA + F5 REV (`VERDICT: PASS`, P1 = 0)

> Phiên `N208` · chuỗi `gd3-2` · WP-53 · hàng `W53-4` (`loai=code`, bước `F4-F5`) · nhánh `feat/gd3-wp53-doi-mat-khau` ·
> đỉnh trước phiên `e6d6f4f` · ngày 11/12/2026. **0** tệp mã sản phẩm đổi trong phiên (chỉ test, cấu hình Playwright, script `e2e`,
> tài liệu) · **0** migration · **0** gói mới · **0** `ci.yml`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline | build **0 error**, 9 warning · unit **2719/2719** · FE **202/202**, lint 0 lỗi / 1 warning cũ, typecheck 0 · link PASS · hook **49/49** · probe cổng tài liệu exit 0 | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pnpm lint\|typecheck\|test` · `node --test .claude/hooks/test/hooks.test.mjs` |
| `fe` — cấu hình `TC-23` | `playwright.host-log.config.ts` (hai lượt, Host + Next tiến trình mới); script `e2e` nối hai lượt (`D-437`) | `apps/admin-web/playwright.host-log.config.ts`, `apps/admin-web/package.json` |
| `qa` — F4 | `ea4a1ec`: testplan `WEB-001`, 11 ca E2E đổi mật khẩu lần đầu, spec `TC-23`; negative control `NC-5`…`NC-15` đỏ → xanh (bằng chứng của `qa` trong testplan, ORCH **không** chạy lại) | `docs/tests/WEB-001-testplan.md` |
| **G4** | `check-agent-artifact -Kind testplan` exit 0: **32/32** BR có mặt | ORCH chạy |
| `rev` — F5 | **`VERDICT: PASS`** · P1 = 0 · P2 = 2 · P3 = 7 | `docs/reviews/WEB-001-review.md` |
| **G5** | `check-agent-artifact -Kind review` exit 0 | ORCH chạy |
| `ba` + `docrev` | `fbc2da2`: `WEB-001` **v1.15** khớp code sau F4/F5; DOCREV vòng 7 **`DOC-OK`** (0 P1 · 0 P2 · 8 P3) · `check:mermaid` 215 khối, 0 lỗi | `docs/reviews/WEB-001-docreview.md` |
| **Cổng** (worktree sạch tại `fbc2da2`) | `kiem-tat-ca.ps1` **exit 0** (**15/15** bước: unit **2719/2719** · integration **195/195** · cổng **76/76** · `schema.d.ts` không đổi, 82/82 path) · `kiem-db.ps1` **25/25** | log `artifacts/agents/tu-dong/n208-wt.log` |
| **E2E** (cây chính, build lại trước) | `tools/e2e.ps1` **exit 0**: bộ chính **19** passed (trước phiên: 8) · `luot-1` **1** passed · `luot-2` **1** passed; `kiem-db.ps1` sau E2E **25/25** | log `n208-e2e.log`, `n208-db-sau.log` |
| `pnpm build` | ⚠️ **exit 1** trên Windows (`EPERM symlink`, `D-335`); `.next/BUILD_ID` có | `n208-febuild.log` |
| Ba bước `D-438` | trước: `ADMIN\|true` → `Dat-CoBuocDoiMatKhau -Bat $true` exit 0 → cổng exit 0 → `kiem-db` exit 0. Cờ **để `true`** | `n208-db-truoc.log` |

## 2. Chưa xong / cắt giữa

- `W53-4` hết việc. Hàng kế **`W53-5`** (F6 OPS + G6 `-DayDu` → FF `tich-hop/gd3-2`).
- `TC-23` **chưa đo trên Linux** (`D-446`: đo ở lần CI đầu của PR nháp, không chặn `W53-5`).

## 3. Migration đã áp

**Không có.** E2E tạo tài khoản thử trên DB dev rồi dọn; `qa` báo 0 tài khoản thử còn sót.

## 4. Quyết định mới

Cả ba **TẠM CHỐT (DEC)**, có dòng trong `docs/agents/hang-doi-xem-lai.md`; `check-agent-artifact -Kind decision` exit 0.

- `D-444` — DoD "mọi BR có test" áp cho BR mà WP-53 tạo hoặc chạm; `BR-WEB-001-010`, `012`–`017` và phần thiếu của `001`/`003`/`004`
  là nợ có chủ, chặn release.
- `D-445` — fallback policy của `BR-WEB-001-001` chưa có trong code (có từ trước WP-53): không chặn WP-53, chặn release.
- `D-446` — đo Linux của `TC-23` không phải điều kiện đóng `W53-5`; phải xanh trước `dong-wp` WP-19 và trước merge `main`.
- **0** `D-xx` người chốt.

## 5. Nợ / rủi ro

1. **Diff vượt trần ~600** (`rev` P2 #1): mã chạy thật ~667 dòng + 74 dòng `tools/`, test vài nghìn dòng. Khi mở PR xếp chồng, mô tả
   liệt kê commit theo lớp. Chủ ORCH.
2. `TC-23` chưa đo Linux (`rev` P2 #2) — `D-446`. Chủ ORCH + `ops`.
3. Cookie `Secure`: image `admin-web` của docker-compose chạy HTTP cổng 3000, mở bằng IP LAN thì **không đổi được mật khẩu** (`rev` P3 #4,
   `WEB-001` §15.4 #10). Chủ `ops` — ghi vào tài liệu triển khai của `WEB-001` (trong `docs/ops/`, chưa tạo) ở `W53-5`.
4. Nợ BR cũ (`D-444`) và fallback policy (`D-445`) — chặn release. Chủ `qa`; `arch` → `be`.
5. `WEB-001`: DOCREV vòng 7 còn **8 P3** (`#38`–`#45`, gồm header còn ghi `v1.14`); `TC-27` (c), §10.4.2 (c) #2 và §10.4.5 còn ghi "`302`"
   trong khi test chỉ khẳng định đích. Chủ `ba`.
6. `rev` **chưa đọc từng dòng**: `bff-rieng.ts`, spec `tc-23`, hai tệp test BE của WP-53, diff `tools/test-cong-kiem.ps1` (chạm trần 30 lượt).
7. `tools/e2e.ps1` còn in "8/8 luong" dù bộ chính nay 19 ca. Chủ `ops`.
8. `pnpm build` đỏ trên Windows (`D-335`). Chủ `ops`.
9. Worktree cũ `D:/Projects/Tools/eCommerce-g6-n124` còn đăng ký (không phải của phiên này, chưa đụng).

**Chờ người:** không có câu chặn. Việc nên xem: `D-444`…`D-446` (và `D-443`); `WEB-001` v1.11–v1.15 chưa được người duyệt (người duyệt
v1.10); **sau `W53-5`** cần người mở PR nháp `tich-hop/gd3-2` → `main` để có số đo CI Linux.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W53-4` → mở `W53-5` (F6 OPS + G6).**

- `ops`: tài liệu triển khai của `WEB-001` (trong `docs/ops/`, chưa tạo) có đường lùi, kèm lưu ý §5 mục 3.
- ORCH: `kiem-tat-ca.ps1 -DayDu` trên worktree sạch (không chạy song song build/test khác), bốn bước `D-431`, rồi FF
  `tich-hop/gd3-2`; một dòng `07` §13.

```text
Trạng thái phiên: XONG W53-4 → mở W53-5.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/gd3-wp53-doi-mat-khau`; đỉnh tài liệu `fbc2da2` (đã push); commit đóng phiên nằm ngay trên đó.
- **Không** mở PR, **không** FF `tich-hop/gd3-2` (không phải hàng `dong-wp`).

**Hàng rào agent**

| Vai | Lượt | Ghi chú |
|---|---:|---|
| `fe` | 1 | cấu hình Playwright host-log |
| `qa` | 2 | F4; câu nợ `D-444`. Không gọi `codegraph_explore` (lệch quy trình, tự báo) |
| `rev` | 2 | lượt 1 chạm trần 30 lượt, tiếp tục bằng `SendMessage` |
| `decider` | 1 | `D-444`…`D-446` |
| `ba` | 1 | `WEB-001` v1.15 |
| `docrev` | 1 | vòng 7 |

Ghi ngoài vùng: **0**. Hai cảnh báo "thiếu khối JSON" (`qa`, `ba`) dù báo cáo bàn giao có khối. Hạn mức: chưa đo.

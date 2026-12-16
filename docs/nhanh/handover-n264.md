# Handover N264 — WP-52 / hàng `W52-y9` (chuỗi `gd3-2`) — ca âm `Y9` chuyển sang `WP-28`/`SHP-003` (`D-560` ②) — hàng `W52-y9` XONG; kế tiếp `W52-y9g`

> Phiên `N264` · chuỗi `gd3-2` · WP-52 · hàng `W52-y9` (`loai=code`, không mã tài liệu, vai `ops` · `qa` · `rev`) · nhánh `feat/gd3-wp52-y9-ca-am` (cắt từ `origin/tich-hop/gd3-2` = `a52b311e`) · ngày 16/12/2026 (giờ VN).

## 1. Đã xong — việc + số đo

Hàng này chỉ sửa `tools/test-cong-kiem.ps1` (khối `Y9`) + `docs/tests/**` + `docs/reviews/**`; **0 tệp `.cs`/`.ts`, 0 migration**.

Phiên N264 · WP-52 · nhánh `feat/gd3-wp52-y9-ca-am` · gốc `a52b311e`

| Lệnh (baseline đầu phiên, trước khi sửa) | Exit | Số đo |
|---|---|---|
| `docker compose ps` | 0 | postgres 5433 + redis 6380 healthy |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error · **8 warning** (cùng mức N263) · 4 phút 52 giây |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **5198/5198** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | 1 | **67/70 DAT, 3 HỎNG**: `Y9` (đỏ giả — việc của hàng này) · `B2` (`kiem-ngan-sach-bundle`, "DanhSach THIEU mot khoa") · `Y1` (launcher gitignored `ecommerce-run-chung.ps1`/`ecommerce-start.ps1`) |

| Việc | Kết quả / số đo |
|---|---|
| Chọn WP cho ca âm | `07:758` WP-28 chỉ có `SHP-003`, "chưa — đỏ cứng" §2.1 · 8 `docs/bien-ban-duyet-*.md`: không có dòng `Đã duyệt` + `Người ký` cho `SHP-003` (chỉ nhắc ở "Không gồm", `bien-ban-duyet-gd3-2026-12-03.md:7`) · `agents/state/phien-gd3-2.json` không có hàng `WP-28` ⇒ không được ký trong chuỗi này. ORCH chạy lại: `probe-cong-tai-lieu.ps1 -CheDo MergeMain -WP WP-28` **exit 1**; `-WP WP-20` **exit 0** (lý do phải đổi) |
| `ops` | `tools/test-cong-kiem.ps1` khối `Y9`: ca âm `-WP WP-20` → `-WP WP-28`; **giữ đủ hai khẳng định** `.Ma -ne 0` (dòng 1354) và `.Ma -eq 1` (dòng 1355); sửa chú thích + thông điệp + dòng `Write-Output`, cảnh báo "khi người ký `SHP-003` phải chuyển ca âm sang WP khác". Diff 11+/7− trong khối `Y9`; probe không đổi. Commit `2d48310b` |
| `qa` | `docs/tests/W52-y9-testplan.md` (5/5 BR). **NC-1** đổi `ADDR-003`→`SHP-003` trong `bien-ban-duyet-gd3-2-2026-12-16.md` (chữ ký giả) ⇒ probe WP-28 exit 0 ⇒ `Y9` **ĐỎ** đúng `-ne 0` (log dòng 66 "CONG DA BI NOI"); khôi phục ⇒ **XANH 68/70**. **NC-2** đổi `SHP-003`→`shp003` ở `07` ⇒ probe exit 2 ⇒ `Y9` **ĐỎ** đúng `-eq 1`; khôi phục ⇒ **XANH 68/70**. Log `artifacts/negative-control/20261216-072533-{do,xanh}.log`, `20261216-073254-{do,xanh}.log` (không lỗi biên dịch). Sau NC cây sạch (ORCH kiểm `git status`/`git diff`). `check-agent-artifact.ps1 -Kind testplan` exit 0. Commit `da2b5731` |
| `rev` | `docs/reviews/W52-y9-review.md` **VERDICT PASS · P1=0 · P2=0 · P3=3** · `check-agent-artifact.ps1 -Kind review` exit 0 (ORCH chạy lại) · tự đo `-ChiKiemMoc` 68/70 |
| Sau sửa — `-ChiKiemMoc` | **68/70 DAT, 2 HỎNG** (`B2`, `Y1` — nợ có sẵn, không do diff). Số ca đạt **67 → 68** (chỉ tăng) |
| Kiểm tài liệu (ORCH) | `kiem-link-tai-lieu.ps1` exit 0 PASS · `check-agent-artifact.ps1 -Kind decision` exit 0 (196 dòng) |

## 2. Chưa xong / cắt giữa

Không còn dở trong hàng `W52-y9`. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên ngoài mọi commit. Hàng kế `W52-y9g` (`dong-wp`) chưa mở: G6 CI Linux một lượt (`D-447`) + FF `tich-hop/gd3-2`.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev).

## 4. Quyết định mới

Không có `D-xx` mới (không câu mở, không gọi `decider`). Áp dụng nguyên văn `D-560` ②.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **P3 #1 REV** (`test-cong-kiem.ps1:1354`): khi người ký `SHP-003`, ca âm sẽ đỏ giả với thông điệp "CONG DA BI NOI" (cùng kiểu gây ra `D-560` ①). Đề nghị thêm gợi ý "hoặc `SHP-003` vừa được ký ⇒ chuyển ca âm sang WP khác (`D-560` ②)" vào thông điệp. Không làm trong hàng này (đổi thông điệp ⇒ phải chạy lại `-ChiKiemMoc` ~7 phút + cập nhật testplan) | `ops` · trước khi `SHP-003` được ký |
| 2 | **P3 #2 REV**: ca âm dựa vào trạng thái tài liệu thật ⇒ hết hạn khi `SHP-003` ký, chưa có kiểm máy báo trước (gợi ý: ca âm `MergeMain` trên fixture, hoặc `/doc-gate` grep `tools/test-cong-kiem.ps1` tìm mã vừa ký) | `ops` · `qa` |
| 3 | P3 #3 REV: số 67/70 "trước" của testplan suy từ log đỏ NC, không đo lại riêng (ORCH đã đo ở baseline: 67/70 — khớp) | — đã khớp |
| 4 | **`B2` + `Y1` đỏ có sẵn** làm `-ChiKiemMoc` luôn exit 1 (exit thô không dùng được làm bằng chứng — `qa` bọc lệnh bắt dòng `MergeMain WP-28 exit 1 (mong doi 1)`). `Y1` đã biết (launcher gitignored — xem bộ nhớ `ui-chain-clean-worktree-gate`); `B2` (`TiemVaoTep: khoi cu KHONG khop` trong `ngan-sach-bundle-baseline.ps1`) chưa rõ nguồn trên máy này — cần xem trên worktree sạch/CI Linux | `ops` · không chặn hàng này |
| 5 | Hook báo "thiếu khối JSON" dương tính giả cho `ops`/`qa`/`rev` (khối có trong báo cáo) — còn nguyên từ N260–N263 | `ops` |
| 6 | Còn nguyên từ N263: flake `e2e-playwright` bước 7 (`next/font`), nợ #2–#6 của `handover-n263.md` §5 | như N263 |

**Chờ người:** không có câu mới. Giữ nguyên bảng duyệt của hàng 👤 `G2-n` (xem `handover-n263.md` §5).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W52-y9` → mở `W52-y9g`** (`dong-wp`: G6 CI Linux một lượt theo `D-447` + FF `tich-hop/gd3-2`; `PH next` ⇒ `W52-y9g`).

- Dispatch `ci.yml` **đúng một lần** trên nhánh `feat/gd3-wp52-y9-ca-am`, đọc `Evidence.json` (`cong-15-buoc` 27/27, bước [15] `Y9` xanh), rồi `git push origin feat/gd3-wp52-y9-ca-am:tich-hop/gd3-2` (chỉ fast-forward).
- Ghi một dòng `07` §13 cho hàng đóng.

```text
Trạng thái phiên: XONG W52-y9 → mở W52-y9g (chuỗi gd3-2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp52-y9-ca-am` · mã/test `2d48310b` · testplan `da2b5731` · commit đóng phiên `N264` (review, handover, `07`, `agents/state`, bảng chuỗi — chỉ `docs/**`, `agents/state/**`) đẩy `origin/feat/gd3-wp52-y9-ca-am`. **Chưa** vào `tich-hop/gd3-2` (việc của `W52-y9g`). Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N264) | Ghi chú |
|---|---|---|
| `ops` | 1 | sửa khối `Y9` (`qa` không có `tools/test-cong-kiem.ps1` trong vùng ghi — `scopes.json`; hàng ghi "qa · rev" nhưng `ops` là chủ tệp, theo `W17-q-testplan` R-08) |
| `qa` | 1 | testplan + 2 negative control (~21 phút) |
| `rev` | 1 | PASS P1=0; hook chặn `rev` chạy probe trực tiếp ⇒ rev dùng `-ChiKiemMoc` thay |
| ORCH | — | `PH`, baseline, kiểm lại probe/artifact/link, commit + push |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (chỉ `tools/test-cong-kiem.ps1`, `docs/**`, `agents/state/**`). Cảnh báo hook mới: 1 (`canh-bao.jsonl` 00:20Z: `ops`, dương tính giả "thiếu khối JSON"). Hạn mức `/usage`: chưa đo.

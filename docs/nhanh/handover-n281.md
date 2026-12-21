# Handover N281 — WP-54 / hàng `W54-4` (chuỗi `gd3-3`, `code`) — XONG: F4 QA + F5 REV PASS (P1 = 0); còn một flake ở bước [15] phải sửa trước G6

> Phiên `N281` · chuỗi `gd3-3` · WP-54 · hàng `W54-4` (vai `fe`, `arch`, `qa`, `decider`, `rev`) · nhánh `feat/gd3-wp54-ci-nhanh` · ngày 21/12/2026.
> Trước hàng này người đã áp `ci.yml` (`W54-n`, commit `610273a2`). 0 `.cs` sản phẩm, 0 migration, 0 ảnh chuẩn đổi, 0 sửa `ci.yml` trong phiên.

## 1. Đã xong — việc + số đo

Baseline đầu phiên và đo lại lúc đóng (cục bộ, Windows):

| Lệnh | Đầu phiên | Lúc đóng |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning | exit 0 · 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5198/5198 | 5198/5198 |
| `pnpm test` (apps/admin-web) | chưa đo (N280: 360/360) | lượt 1 **361/362** (1 ca đỏ, không giữ log) · lượt 2 và 3 **362/362** |
| `pnpm lint` · `pnpm typecheck` | chưa đo | exit 0 · exit 0 |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -TuKiem` | N280: 61/61 | **69/69** |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | 82/84 (hỏng cũ `B2`, `Y1`) | 82/84 (không đổi) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 | 49/49 |
| `npm --prefix tools run check:mermaid` | chưa đo | 215 khối, 0 lỗi |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS | PASS |

Việc đã làm:

| Việc | Kết quả | Commit |
|---|---|---|
| Preload `latin` + `vietnamese` (`D-593` (2)) | `apps/admin-web/app/fonts/preload-inter.ts`; URL băm trùng CSS | `9e0b51b6` |
| Ghi chú cơ chế font vào `docs/inbox/WP-54-arch.md` (`D-593` (3)) | xong | `5748837f` |
| F4: ca preload, lọc thô ca quét font, probe NC, bằng chứng theo BR | `docs/tests/WP-54-testplan.md` §10 | `80baad0e` |
| Đo ảnh ngưỡng 0 trong container (`D-594` (a1)) | 27/27 route "0 pixel do font"; `NC-9` đỏ 27/27 | trong `d60e42c5` |
| `loai` lạ ⇒ đỏ fail-closed (`D-595`) | `NC-15`/`16`/`17` đỏ → xanh | `d60e42c5`, `03dd04ae` |
| F5 REV hai vòng | `VERDICT: PASS`, P1 = 0, P2 còn mở 0, P3 = 7 (`docs/reviews/WP-54-review.md`) | `3a138979`, `9aaede3c` |
| `TC-WP54-12`: bước [4] với `-SoSongSong 1` | 829/829, 1 292 s | testplan §10 |

`check-agent-artifact.ps1`: `-Kind testplan` (WP không có SRS nên `-Srs` là chính testplan) DAT · `-Kind review` DAT · `-Kind decision` DAT.

**CI Linux** (`workflow_dispatch`):

| Run | SHA | Kết quả |
|---|---|---|
| `50794599081` | `5748837f` | **đỏ [16]** perf DataTable `templates-crud-danhsach--rows-1000` 1/3 lượt (max 28,8 / 25,4 ms > 25 ms) |
| `50812891231` | `80baad0e` | xanh 3/3 job · 27/27 · unit 5198 · integration 829 · `cong-15-buoc` **1239 s** |
| `50835901680` lượt 1 | `9aaede3c` | **đỏ [15]** `TEST CONG KIEM: 62/90` (§5 nợ #1) |
| `50835901680` lượt 2 | `9aaede3c` | xanh 3/3 job · **27/27** · unit 5198 · integration 829 (3/3 shard) · Vitest 362 · test cổng 90/90 · ảnh 27/27 · `cong-15-buoc` **1689 s** |

Mã cuối là `9aaede3c`; các commit sau nó chỉ chạm tài liệu và trạng thái bảng.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. `BR-15` chưa có bằng chứng (đo trung vị là việc `W54-5`); `BR-18` một phần (thiếu bảng thời gian từng ca của bước [15]).

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`).

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-594` | TẠM CHỐT (DEC) | Điều kiện ảnh của `D-593` (a) gồm hai lớp: (a1) đối chứng ngưỡng 0 một lần trong container, (a2) cổng CI 27/27 ở 0,001. Không hạ ngưỡng cổng trong WP-54 |
| `D-595` | TẠM CHỐT (DEC) | Thay một phần `D-591` (1): hàng `xong` có `loai` ngoài 9 giá trị hợp lệ ⇒ `Loi`. Loại hàng mới phải thêm vào hằng trong probe cùng commit |

**Đính chính (`D-594` (1)):** `docs/nhanh/handover-n279.md` ghi điều kiện "ảnh 27 route ngưỡng 0 trên CI Linux" đã đạt ở run `50696665063`. Run đó so ở `maxDiffPixelRatio: 0.001`, **không** phải ngưỡng 0.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Flake bước [15], sửa trước G6.** `pwsh` con sập exit 134 `FileLoadException ... given assembly name was invalid` từ `SH10` trở đi (28 ca); chạy lại cùng SHA 90/90. **Giả thuyết chưa tái hiện:** `Chay-ShardGia` (test do WP-54 thêm) mở 3 `pwsh` song song làm hỏng `StartupProfileData` dùng chung; hướng xét: thư mục cache riêng (`XDG_CACHE_HOME`) cho tiến trình giả | `ops` · `W54-5` |
| 2 | `BR-15`: mới có hai run xanh sau bản vá (1239 s, 1689 s; chênh 450 s), cần ≥ 3 để lấy trung vị; mục tiêu ≤ 1620 s chưa kết luận | ORCH · `W54-5` |
| 3 | Perf DataTable [16] đỏ một lần trong phiên; **không** nới ngưỡng `D-414` | ORCH · theo dõi `W54-5` |
| 4 | Cổng so ảnh ở 0,001 (≤ 1 296 px không đỏ; `NC-9` ở `#2 /login` chỉ 956 px nên lọt) | người chọn chuỗi/WP (`D-594` (4)) |
| 5 | Một lượt `pnpm test` lúc đóng đỏ 1 ca, không giữ log; nghi ca quét Google Fonts hạn 5000 ms (đã từng vượt ở `N281`) nhưng **chưa xác nhận** | `qa` · `W54-5` |
| 6 | Bảng thời gian từng ca của `test-cong-kiem.ps1` (`BR-18`); chạy cả `kiem-tat-ca.ps1 -SoShardSongSong 1` | `ops` · `W54-5` |
| 7 | Đo từng request so hạn `HttpClient` 60 s và thời điểm `/health-status` 200 thật | `qa` · `W54-5` |
| 8 | Ca e2e `#8` đỏ trên DB chưa có phiếu kho; `TC-23` hết hạn chờ 120 s | `qa` · WP riêng ngoài `WP-54` |
| 9 | 7 P3 của `rev` (`docs/reviews/WP-54-review.md`) | theo review |
| 10 | PR gộp `tich-hop/gd3-3` → `main` đỏ ở WP-28 tới khi người + kế toán ký `T-n` — có chủ đích (`D-591` (5)) | người · `T-n` |

**Chờ người:** không có câu hỏi mới. Việc đang chờ từ trước: `T-n` (ký 6 mã đỏ), `W29-n`, `G3-n`; xem lại `D-594`, `D-595` trong hàng đợi.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG W54-4 → mở W54-5.**

- `ops` sửa nợ #1 (flake [15]) **trước** khi chạy G6.
- G6 lấy bằng chứng trên CI Linux (`D-447`); đủ ≥ 3 run xanh thì ghi trung vị `cong-15-buoc` (nợ #2).
- Xanh ⇒ fast-forward `tich-hop/gd3-3`.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp54-ci-nhanh`; mã cuối `9aaede3c` + commit đóng `N281` (`git log -1`), đã push. **Không** đẩy `tich-hop/gd3-3` (chỉ ở hàng `dong-wp`). Không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `fe` | 1 | preload |
| `arch` | 1 | ghi chú tài liệu |
| `qa` | 3 (+2 lượt chạy tiếp) | F4; đo ảnh `D-594`; thi công `D-595`. Lượt đầu chạm trần 60 tool, chạy tiếp mới có báo cáo |
| `rev` | 2 | hai vòng review |
| `decider` | 2 | `D-594`, `D-595` |
| `ba` · `docrev` · `be` · `ops` | 0 | không thuộc hàng |

Cảnh báo trong phiên: 2 lần "thiếu khối JSON cuối" (`arch`, `decider`) dù báo cáo trả về có khối JSON; 0 cảnh báo ghi ngoài vùng. Hạn mức `/usage`: chưa đo.

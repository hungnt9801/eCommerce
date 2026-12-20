# Handover N277 — WP-54 / hàng `W54-1` (chuỗi `gd3-3`, `code`) — XONG: đo + thiết kế hạ tầng CI, `D-591`

> Phiên `N277` · chuỗi `gd3-3` · WP-54 · hàng `W54-1` (vai ops · arch · qa · decider) · nhánh `feat/gd3-wp54-ci-nhanh` (cắt từ `origin/tich-hop/gd3-3` = `c12306ee`) · ngày 21/12/2026.
> Việc của hàng theo `D-561` ④: đo thời gian từng bước `cong-15-buoc`, thiết kế giảm thời gian **không nới kiểm**, ổn định Chromium/`next/font`, sửa khe `D-422`/`D-496`, `decider` chốt `D-xx`.
> Hàng thuần tài liệu + đo (0 `.cs`, 0 `ci.yml`, 0 `tools/*.ps1`): thi công nằm ở `W54-2a/2c/2b`.

## 1. Đã xong — việc + số đo

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên và sau khi tách `W54-2`) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-54` | 0 | XANH — WP-54 không có mã tài liệu feature (điều kiện vào của hàng `code`) |
| `dotnet build eCommerce.slnx --no-incremental` (baseline) | 0 | 0 lỗi · 8 cảnh báo có sẵn (`CS8604` ở `MarketplaceIntakeAppService.cs`, không do phiên này; 0 `.cs` đổi) · 2 phút 0,7 giây |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết (sau khi sửa 2 tham chiếu tới tệp chưa tồn tại trong bảng phiên) |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` — 226 dòng (có `D-591`) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/WP-54-testplan.md -Srs <chính tệp>` | 0 | `KET QUA: DAT` — 18/18 BR (phép kiểm tự tham chiếu, không độc lập) |

Unit/integration test **không chạy** (hàng không đổi code; số ca tham chiếu: unit 5198 · integration 825 theo `docs/ops/WP-54-do-thoi-gian.md` §2).

**Sản phẩm của phiên** (4 tệp mới + `D-591`):

| Tệp | Vai | Nội dung |
|---|---|---|
| `docs/ops/WP-54-do-thoi-gian.md` | `ops` | Bảng thời gian job và 27 bước từ 3 run xanh `50537215517` / `50391479749` / `50316288075`; run đỏ `50323139350`; khảo sát shard/cache/tách job; khe `D-422`/`D-496` |
| `docs/inbox/WP-54-arch.md` | `arch` | Thiết kế 10 mục: shard integration, cache, tách job, `next/font/local`, Chromium, khe probe, chia việc, mục tiêu đo |
| `docs/tests/WP-54-testplan.md` | `qa` | 18 BR (`R-WP54-01..18`) · 31 ca `TC-WP54-01..31` · 11 negative control `NC-1..11` (**kế hoạch, chưa chạy**) |
| `docs/nhanh/decisions.md` · `docs/agents/hang-doi-xem-lai.md` | `decider` | `D-591` TẠM CHỐT (DEC) |

**Số đo chính** (ORCH đã đối chiếu với tệp ops; ba số đã tự kiểm lại bằng lệnh: log run đỏ, `layout.tsx`, `loai` trong registry):

- `cong-15-buoc`: 2149 / 1949 / 2105 s, **TB 2068 s = 34 phút 28 giây = 76,6 % trần 45 phút**; mục tiêu W54-5 ≤ 27 phút (1620 s) ⇒ cần giảm ≥ 448 s.
- Bước lớn: integration [4] 801 s (45,3 %) · so ảnh [27] 289 s (16,3 %) · test cổng [15] 173 s (9,8 %) = 71,4 % tổng.
- Số trong `D-561` ④ **không tái hiện**: "37 phút 20 giây" (cao nhất đo được 2149 s) và "integration 855 s" (đo được 768–825 s).
- `next/font`: lần đỏ hạ tầng thật là run `49619804834` (`next/font/google` tải font lỗi ở `next build`, `handover-n263.md`); run đỏ `50323139350` là ca TC-23 chạy 2,0 phút (hết hạn chờ) — **không** phải font hay Chromium (bước cài Chromium 17 s thành công).
- Khe `D-496`: `tools/probe-cong-tai-lieu.ps1` dòng 659–663 chỉ lọc `status = xong`; WP lệch hôm nay: 29, 30, 32, 33, 34 (có hàng `xong` nhưng chưa có `dong-wp` xong). Không tệp `phien-*.json` nào thiếu `loai` (45/45 ở `gd3-3`).

**Chia lại bảng phiên** (theo `D-591` (7)): `W54-2` → `W54-2a` (`ops`) · `W54-2c` (`fe`) · `W54-2b` (`qa`); `W54-n` phụ thuộc cả ba. Sửa trực tiếp `agents/state/phien-gd3-3.json` (`phien.ps1` không có lệnh thêm hàng) rồi `phien.ps1 sync` + `check` exit 0.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. Chưa đo (đã ghi lệnh trong tệp ops/qa, thuộc bước 0 của `W54-2a`): thời gian từng collection integration (trx); `nproc` của runner; breakdown [15] và [27]; thân lỗi TC-23 của run `50323139350` (artifact `e2e-bang-chung-558d44d87acbb6cbf3e3078b1d032b8a3ab47ac2`).

Tiến trình `dotnet test` đo integration cục bộ do vai `ops` khởi chạy có thể còn ghi vào `/tmp/w54/trx` (ngoài repo); tự kết thúc, không ảnh hưởng cây làm việc.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev).

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-591` | TẠM CHỐT (DEC) | (1) hàng `xong` thiếu `loai` ⇒ `Loi` fail-closed, so `-cne dong-wp` · (2) chưa tách job `cong-15-buoc`, chỉ xét lại ở `W54-5` nếu trung vị ≥ 3 run sau `W54-n` > 1620 s · (3) `next/font/local` đúng tệp woff2 đang render, 0 đổi ảnh 27 route ngưỡng 0 `skipped = 0`, đổi ảnh ⇒ lùi về cache không retry · (4) áp shard khi lợi thực ≥ 200 s + 5 lần xanh + Σ ca ≥ 825 + tổng `--list-tests` khớp, không thì `-SoShardSongSong 1` · (5) giữ hàng `T-5` (WP-28 đỏ cứng ở PR gộp tới khi ký `T-n` là đúng nghĩa, áp `D-496` ③) · (6) Chromium chỉ cache, retry ≤ 3 quanh `playwright install` chỉ khi có log đỏ thật · (7) tách `W54-2` thành 2a/2c/2b. Xem lại: `W54-4` / `W54-5` / PR gộp `tich-hop/gd3-3` → `main` (người) |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Hệ quả của `D-591` (5): PR gộp `tich-hop/gd3-3` → `main` sẽ **đỏ ở bước [6]** cho WP-28 tới khi người + kế toán ký `T-n` (tài liệu 6 mã chưa duyệt nằm trong nhánh tích hợp) | người · `T-n` |
| 2 | Số "855 s" / "37 phút 20 giây" của `D-561` không tái hiện — mục tiêu đo lại theo TB 2068 s (không sửa dòng ĐÃ CHỐT) | ORCH · ghi trước/sau ở `W54-5` |
| 3 | Shard 3 tiến trình có thể không đủ ≥ 200 s (ước tính 250–400 s, chưa đo từng collection); cache chỉ 20–30 s ⇒ đạt 60 % chỉ ở cận tốt nhất | `ops` · bước 0 của `W54-2a`; quyết tách job ở `W54-5` |
| 4 | `ci-khang-dinh.ps1` dòng 291 chỉ đọc dòng `Passed!` đầu — phải cộng mọi shard | `ops` · `W54-2a` |
| 5 | `loyalty-host`/`chuanhoa` dựng Host ABP trong tiến trình test: **không** bỏ `DisableParallelization`, chỉ chia theo tiến trình | `ops` · `W54-2a` |
| 6 | TC-23 (`e2e/host-log/`) nghi flake riêng (2,0 phút) — chưa phân loại timeout/assertion; không tăng hạn chờ | `qa` · `W54-4` |
| 7 | `probe-*.ps1` nằm trong glob `tools/*.ps1` của `ops` nhưng giao cho `qa` theo `D-422` ② | ORCH · gọi đúng vai ở `W54-2b` |
| 8 | Hook báo "thiếu khối JSON" dương tính giả (họ nợ N260…N276); `canh-bao.jsonl` giữ 800 dòng (không tăng) | `ops` |
| 9 | Vai `ops` chạm trần 30 lượt khi khảo sát rộng (phải `SendMessage` bảo ghi ngay) — lần sau chia nhỏ việc đo | ORCH |
| 10 | Máy dev: nhánh WP theo dõi `origin/tich-hop/gd3-3` — đã `--unset-upstream`; push phải ghi rõ `git push origin feat/gd3-wp54-ci-nhanh` | ORCH · mỗi phiên |

**Chờ người (một lần):** không có câu mới ở hàng này (mọi câu `AQ1`–`AQ6` đã được `decider` tạm chốt, đảo ngược được). Việc người đang chờ từ trước: `T-n` (đọc + ký 6 mã đỏ, trả bảng câu hỏi kế toán) và `W54-n` (áp bản vá `ci.yml` sau `W54-2a`). Việc đã làm tiếp: toàn bộ thiết kế và kế hoạch kiểm, không đụng `ci.yml`.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG W54-1 → mở `W54-2a` (thi công `ops`: bước 0 đo, shard, `ci-khang-dinh`, bản vá `ci.yml` cho người).**

- `W54-2a` (`ops`) và `W54-2c` (`fe`) độc lập; gọi vai **lần lượt**, không song song (bài học hook báo ghi ngoài vùng giả). Sau đó `W54-2b` (`qa`), rồi `W54-n` (người), `W54-4`, `W54-5`.
- Đo thời gian từng collection integration **trước** khi viết shard; không đạt ngưỡng `D-591` (4) ⇒ để `-SoShardSongSong 1` và ghi số đo.

```text
Trạng thái phiên: XONG W54-1 → mở W54-2a.
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp54-ci-nhanh` · cắt từ `origin/tich-hop/gd3-3` (`c12306ee`); commit đóng `N277` (SHA: `git log -1`) chỉ chạm `docs/**`, `agents/state/**`. Đẩy nhánh WP lên `origin`; **không** đẩy `tich-hop/gd3-3` (chỉ ở hàng `dong-wp`). Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N277) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, chạy lệnh kiểm, kiểm lại số đo của vai; không dò code bằng đồ thị |
| `ops` | 1 (+1 `SendMessage`) | chạm trần 30 lượt lần đầu, ghi tệp sau khi nhắn; 1 khối JSON |
| `arch` · `qa` · `decider` | 1 · 1 · 1 | gọi tuần tự; mỗi vai một khối JSON |
| `ba` · `docrev` · `fe` · `be` · `rev` | 0 | không thuộc hàng |

Ghi ngoài vùng lọt: 0 (`git status`: chỉ `docs/**`, `agents/state/**`; `canh-bao.jsonl` giữ 800 dòng). Hạn mức `/usage`: chưa đo.

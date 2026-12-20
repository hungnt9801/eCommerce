# Handover N278 — WP-54 / hàng `W54-2a` (chuỗi `gd3-3`, `code`) — XONG: shard integration G1/G2/G3, `ci-khang-dinh`, bản vá `ci.yml` cho người, `D-592`

> Phiên `N278` · chuỗi `gd3-3` · WP-54 · hàng `W54-2a` (vai `ops`; `arch` · `decider` sửa/ghi tài liệu) · nhánh `feat/gd3-wp54-ci-nhanh` (cắt từ `origin/tich-hop/gd3-3`) · ngày 21/12/2026.
> Phạm vi hàng: `tools/**` + `docs/ops/**` (0 `.cs`, 0 `ci.yml`, 0 migration). Không đụng `.github/**` — bản vá là tệp để người áp ở `W54-n`.

## 1. Đã xong — việc + số đo

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-54` | 0 | XANH — WP-54 không có mã tài liệu feature |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass (đầu và cuối phiên) |
| Bước 0 đo cục bộ (máy 4 lõi, Docker VM 4 CPU/10,4 GB) | — | `--list-tests` N0 = **825**, mỗi lần ~4 s; S1/S2/S3 của arch: tuần tự 1109 s, song song 908 s ⇒ lợi 201 s (sát ngưỡng) vì `wp53` một mình 484,6 s; **cân lại G1/G2/G3** (575/230/20): T_par 600/598/605 s, lợi ~509 s |
| Chạy thật 3 lần qua `Chay-IntegrationShard` (`-SoSongSong 3`, `--no-build`) | 0 ×3 | wall **664 / 609 / 613 s**; mỗi lần `INTEGRATION SHARD: 3/3 shard, Passed 825, Failed 0, Skipped 0`; `docker ps -aq` = 8 (không container mồ côi) |
| `pwsh -NoProfile -File tools/test-cong-kiem.ps1` | **1** | **88/90** (trước phiên 76 ca `It` ⇒ thêm 14: `SH1`–`SH14`); 2 ca đỏ **không do phiên này** — xem dưới |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` — 227 dòng (có `D-592`) |

Build `dotnet build` và `dotnet test test/eCommerce.Tests` **không chạy** (0 `.cs` đổi; số ca unit 5198 / integration 825 tham chiếu `docs/ops/WP-54-do-thoi-gian.md` §2). `kiem-tat-ca.ps1` đầy đủ **không chạy** ở phiên này (xem §5 nợ 1).

**Hai ca đỏ còn lại của `test-cong-kiem.ps1`:** `B2` (`kiem-ngan-sach-bundle`, khối cũ không khớp trong `ngan-sach-bundle-baseline.ps1`) — **đỏ cả trên worktree sạch ở HEAD** (`git worktree` tạm, đã xoá), tệp này không đổi trong phiên; `Y1` (`ecommerce-start.ps1`, `ecommerce-run-chung.ps1` là launcher gitignored dùng API chỉ-Windows) — chỉ đỏ trên máy dev, xanh trên cây sạch (khớp bộ nhớ dự án "3 launcher gitignored làm Y1 đỏ").

**Sản phẩm của phiên:**

| Tệp | Nội dung |
|---|---|
| `tools/shard-integration.ps1` (mới) | hàm thuần: quét `[Collection]` trong nguồn theo ranh giới lớp (xử lý `partial`, khối `/* */`), sinh filter G1 (phần bù) / G2 `loyalty-host` / G3 `wp53`, đếm `--list-tests` (N0 = ΣN), chạy song song, gộp kết quả (shard exit≠0 / thiếu dòng `Passed!\|Failed!` / Σ Passed < 825 / Failed>0 ⇒ đỏ), in dòng `SoShardSongSong=<n> ProcessorCount=<p>` |
| `tools/kiem-tat-ca.ps1` | bước [4]: `--no-build`, `-SoShardSongSong` (mặc định `max(1, min(3, ProcessorCount-1))`; 1 ⇒ tuần tự cùng ba filter), chú thích bước [6] ⇒ "hàng `dong-wp` xong" |
| `tools/ci-khang-dinh.ps1` | cộng mọi dòng `Passed!/Failed!` khi có dòng `INTEGRATION SHARD` (điều kiện A8); log một dòng cũ giữ nguyên |
| `tools/test-cong-kiem.ps1` | nhóm 1h, `SH1`–`SH14`, tiến trình `dotnet` giả |
| `docs/ops/WP-54-ci-patch.md` (mới) | bản vá `ci.yml` cho người: cache pnpm store + `~/.cache/ms-playwright` (cả hai chỉ thêm dòng, giữ tên job/`timeout-minutes`); retry `playwright install` **không áp** (chưa có log đỏ), có điều kiện + đoạn mã sẵn; shard **không cần đổi `ci.yml`** |
| `docs/ops/WP-54-do-thoi-gian.md` | § Bước 0 (B0.1–B0.7), § Thi công W54-2a (bảng đột biến M1–M15), § Chạy thật 3 lần (R1–R3) |
| `docs/inbox/WP-54-arch.md` | §1.3 và §0/1.4/7/10 sửa S1/S2/S3 ⇒ G1/G2/G3 theo số đo |
| `docs/nhanh/decisions.md` · `docs/agents/hang-doi-xem-lai.md` | `D-592` TẠM CHỐT (DEC) |

**Negative control** (đột biến thủ công, khôi phục từ bản sao + `cmp` khớp, nhóm 1h về xanh sau mỗi lần): M1 bỏ kiểm shard exit≠0 ⇒ SH4/5/8/10 đỏ · M2 bỏ kiểm thiếu dòng Passed ⇒ SH5/9 · M3 bỏ kiểm N1+N2+N3=N0 ⇒ SH6/7 · M4 bỏ kiểm số dòng = số shard ⇒ SH12 · M5/M6 ép tuần tự ⇒ SH10 · M7 bỏ ngưỡng Σ Passed ⇒ SH5/11 · M8 G1 không phủ định lớp G3 ⇒ SH3 · M9 A8 không ghi lỗi ⇒ SH12 · M10 in số shard đầu làm tổng ⇒ SH12 · M11 bỏ `--no-build` ⇒ SH13 · M12 không truyền `-SoShardSongSong` ⇒ SH13 · M13 quét nguồn không bỏ `/* */` ⇒ SH2 · M14 `partial` không dedupe ⇒ SH1/2/10 · M15a/b bỏ dòng cấu hình (DongIn / log gộp) ⇒ SH14. ORCH đã chạy lại `test-cong-kiem.ps1` độc lập: 88/90, đúng hai ca đỏ trên.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. Chưa làm (có chủ, ghi ở §5): chạy đầy đủ `kiem-tat-ca.ps1` (cần CI Linux/worktree sạch); đo [15] `test-cong-kiem.ps1` từng ca và [27] so ảnh (đo trên CI Linux — `docs/ops/WP-54-do-thoi-gian.md` B0.6); quét ca chạm > 80 % hạn chờ trên trx chạy song song (`D-592` (b), `qa`).

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev ngoài các test integration có sẵn dùng DB ngẫu nhiên trong container).

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-592` | TẠM CHỐT (DEC) | (1) nhận phân hoạch **G1/G2/G3** thay S1/S2/S3: `loyalty-host` ⇒ G2, `wp53` ⇒ G3, còn lại (kể cả lớp không `[Collection]`, collection mới) ⇒ G1 · (2) giữ mặc định `-SoShardSongSong = max(1, min(3, ProcessorCount-1))` kèm 3 điều kiện: (a) `ops` in `SoShardSongSong=<n> ProcessorCount=<p>` ở bước [4] (**đã làm**, `SH14`), (b) `qa` quét ca > 80 % hạn chờ trước khi `W54-4` PASS, (c) run CI Linux đầu tiên có shard: đỏ chỉ khi song song / không nhanh hơn 801,2 s / OOM hoặc container mồ côi ⇒ đặt mặc định 1 trong một commit riêng (không retry, không nới hạn chờ). Xem lại: `W54-4` (1)(a)(b), `W54-5` (c) |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Cổng đầy đủ `kiem-tat-ca.ps1` chưa chạy xanh cho thay đổi này: máy dev đỏ có sẵn ở `B2` (baseline `ngan-sach-bundle`, đỏ cả trên HEAD sạch — **chưa tìm nguyên nhân**, nghi CRLF khối cũ) và `Y1` (launcher gitignored); [27] so ảnh Windows đỏ tất yếu (bộ nhớ `dong-wp-g6-chi-linux`). Bằng chứng G6 lấy ở `W54-5` trên CI Linux | `qa`/ORCH · `W54-4`/`W54-5` |
| 2 | `D-592` (b): chưa quét hạn chờ theo ca trên trx song song | `qa` · trước `W54-4` PASS |
| 3 | Bảo đảm test bảo vệ shard (arch §1.3 mục 2) sẽ đỏ với `Wp53LaMoiTruongPhatTrienTests` (12 ca, không `[Collection]`, chạy ở G1 nhờ phần bù): `qa` chọn miễn đích danh hoặc gắn collection | `qa` · `W54-2b` |
| 4 | Số "6 lần xanh" của `D-591` (4) gộp 3 lần chạy tay từng filter (B0.4) + 3 lần qua hàm điều phối; chưa lần nào chạy qua chính `kiem-tat-ca.ps1`; lợi 496 s so với mẫu tuần tự đo **một** lần | ORCH · `W54-5` ghi trước/sau |
| 5 | Mặc định `-SoShardSongSong` bật ngay khi `tools/` vào nhánh tích hợp ⇒ CI shard mà không cần sửa `ci.yml` (đã chọn, `D-592` (2)); số vCPU `ubuntu-latest` của repo chưa xác minh (2 vCPU ⇒ mặc định 1, không lỗi) | `W54-5` |
| 6 | `tools/shard-integration.ps1` là tệp mới được `ci-khang-dinh.ps1` nạp ở đầu tệp ⇒ **phải vào cùng commit** với các sửa `tools/` (đã vào commit đóng phiên) | ORCH |
| 7 | Hook báo "thiếu khối JSON" dương tính giả ở `arch`/`ops` (họ nợ N260…) | `ops` |
| 8 | Vai `ops` chạm trần 30 lượt ở hai lần trong phiên (chia nhỏ + `SendMessage` bảo ghi ngay đã cứu); lần đo bước 0 mất ~72 phút | ORCH |
| 9 | Máy dev: nhánh WP đã `--unset-upstream`; push ghi rõ `git push origin feat/gd3-wp54-ci-nhanh` | ORCH · mỗi phiên |

**Chờ người (một lần):** không có câu mới (hai câu mở đã được `decider` tạm chốt `D-592`, đảo ngược được bằng một tham số). Việc người đang chờ từ trước: `T-n` (ký 6 mã đỏ) và `W54-n` (áp `docs/ops/WP-54-ci-patch.md` vào `.github/workflows/ci.yml`, **một commit riêng**; chưa nên áp trước khi `W54-2b` và `W54-2c` xong nếu muốn đo một lần). Việc đã làm tiếp: toàn bộ thi công `tools/**`, đo, bản vá.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG W54-2a → mở `W54-2c` (vai `fe`: `next/font/local` đúng tệp woff2 Google đang trả, `D-591` (3); 0 đổi ảnh 27 route) rồi `W54-2b` (vai `qa`: khe `D-496` ở `probe-cong-tai-lieu.ps1` + test bảo vệ shard theo `D-592` (1) + quét hạn chờ (b)).**

- `W54-2c` và `W54-2b` gọi vai **lần lượt**, không song song. Test bảo vệ shard (`W54-2b`) đọc quy tắc G1/G2/G3 của `tools/shard-integration.ps1` (đã có).
- Bằng chứng "0 đổi ảnh" của `W54-2c` chỉ lấy được trên CI Linux (dispatch `ci.yml` trên nhánh WP).

```text
Trạng thái phiên: XONG W54-2a → mở W54-2c.
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp54-ci-nhanh`; commit đóng `N278` (SHA: `git log -1`) chạm `tools/**`, `docs/**`, `agents/state/**`. Đẩy nhánh WP lên `origin`; **không** đẩy `tich-hop/gd3-3` (chỉ ở hàng `dong-wp`). Không PR, không `main`, không đụng `.github/**`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N278) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, chạy lại `test-cong-kiem.ps1`, 3 lần shard thật, worktree sạch kiểm B2; không dò code bằng đồ thị |
| `ops` | 4 gọi (+3 `SendMessage`) | đo bước 0, thi công shard, bản vá `ci.yml`, `D-592` (a); hai lần chạm trần 30 lượt, ghi sau khi nhắn |
| `arch` · `decider` | 1 · 1 | `arch` sửa §1.3 (ORCH không ghi `docs/inbox/**`); `decider` ghi `D-592` |
| `ba` · `docrev` · `fe` · `be` · `qa` · `rev` | 0 | không thuộc hàng |

Ghi ngoài vùng lọt: 0 (`git status`: chỉ `tools/**`, `docs/**`, `agents/state/**`; `tools/_tam-nhom1h.ps1` do `ops` tạo đã xoá). Hạn mức `/usage`: chưa đo.

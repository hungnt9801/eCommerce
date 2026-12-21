# Triển khai WP-54 — hạ tầng CI nhanh hơn (chuỗi `gd3-3`, hàng `W54-1` → `W54-5`)

> Nhánh `feat/gd3-wp54-ci-nhanh`, vai `ops` (tệp này viết ở hàng `W54-5`, phiên N282). Căn cứ: [`docs/inbox/WP-54-arch.md`](../inbox/WP-54-arch.md),
> [`docs/ops/WP-54-ci-patch.md`](WP-54-ci-patch.md), số đo [`docs/ops/WP-54-do-thoi-gian.md`](WP-54-do-thoi-gian.md), `D-591` → `D-595`
> trong [`docs/nhanh/decisions.md`](../nhanh/decisions.md). WP-54 không có tài liệu feature (hạ tầng CI).

## 1. Đổi gì

| Phần | Tệp | Commit |
|---|---|---|
| Shard integration G1/G2/G3, `ci-khang-dinh` cộng theo shard (A8) | `tools/shard-integration.ps1`, `tools/kiem-tat-ca.ps1`, `tools/ci-khang-dinh.ps1`, `tools/test-cong-kiem.ps1`; `test/eCommerce.IntegrationTests/ShardBaoPhuTests.cs` | `654c8b96`, `bb90ad4d` |
| Probe PR gộp chỉ nhận hàng `dong-wp`; `loai` lạ ⇒ đỏ (`D-595`) | `tools/probe-cong-tai-lieu.ps1` | `bb90ad4d`, `d60e42c5` |
| Font Inter tự host, preload, bỏ `next/font/google` (`D-593`) | `apps/admin-web/app/fonts/**`, `apps/admin-web/app/layout.tsx`, `apps/admin-web/test/wp54-font.test.ts`; `tools/probe-wp54-test-cong.ps1` | `087e8907`, `9e0b51b6`, `80baad0e` |
| Cache pnpm store và trình duyệt Playwright (người áp) | `.github/workflows/ci.yml` | `610273a2` |
| Sửa flake bước [15] + ca `SH15` + bảng thời gian từng ca (`W54-5`) | `tools/test-cong-kiem.ps1` | `1d0fc857`; bằng chứng negative control `0e02765c`, `182570e3` |
| Ca quét Google Fonts đọc tệp song song, không nới hạn chờ (`W54-5`) | `apps/admin-web/test/wp54-font.test.ts` | `914bc917` |

### 1.1 Flake bước [15] (run `50835901680` attempt 1, `TEST CONG KIEM: 62/90`)

- **Nguyên nhân (đã tái hiện trên Linux, image `mcr.microsoft.com/dotnet/sdk:10.0`, PowerShell 7.6.11):** nhiều `pwsh` chạy song song cùng ghi
  `~/.cache/powershell/StartupProfileData-NonInteractive` (multicore JIT profile). Tệp hỏng ⇒ `pwsh` chạy sau đó đọc phải và sập.
  Stress 6 tiến trình song song: vòng 43 tệp hỏng, vòng 108 một `pwsh` đơn lẻ sập `exit 139`; phát lại tệp đó sập 30/30.
  Làm hỏng token tên assembly có chủ đích cho đúng lỗi của CI: `exit 134`, `FileLoadException: The given assembly name was invalid`.
- **Phạm vi:** đường chạy thật (`kiem-tat-ca.ps1` bước [4] → `shard-integration.ps1`) chạy song song tiến trình `dotnet`, không phải `pwsh`.
  Chỉ tiến trình giả `Chay-ShardGia` trong `test-cong-kiem.ps1` chạy `pwsh` song song.
- **Sửa:** `Chay-ShardGia` đặt cho tiến trình con `DOTNET_MultiCoreJitMinNumCpus=1000` (tắt multicore JIT: không đọc, không ghi profile) và
  `XDG_CACHE_HOME` riêng mỗi lần chạy (Linux). Đối chiếu với tệp profile hỏng: không đặt gì sập 15/15; chỉ `DOTNET_MultiCoreJitNoProfileGather=1`
  vẫn sập 15/15; `MinNumCpus` hoặc `XDG_CACHE_HOME` riêng sập 0/15.
- **Còn lại:** `DOTNET_MultiCoreJitMinNumCpus` là khoá cấu hình nội bộ của runtime; nếu bản .NET sau bỏ khoá này, `SH15` trên Linux đỏ vì thấy
  profile được ghi. Hai `pwsh` bất kỳ cùng người dùng chạy đồng thời ở nơi khác (ngoài harness này) về lý thuyết vẫn có thể gặp.

## 2. Biến môi trường, cấu hình, dữ liệu

- **0** biến môi trường mới cho host/compose/CI; **0** secret; **0** migration; **0** thay đổi cấu hình production.
- Hai biến ở §1.1 chỉ đặt tạm trong tiến trình test và được trả lại sau mỗi lần chạy.
- `tools/kiem-tat-ca.ps1` có thêm tham số `-SoShardSongSong` (mặc định `max(1, min(3, ProcessorCount − 1))`, `D-592`).

## 3. Bước triển khai

1. Gộp PR theo dây chuyền của chuỗi (người merge; agent không merge vào `main`).
2. Không có bước chạy trên máy chủ. `ci.yml` đã được người áp ở `610273a2`.

## 4. Kiểm sau triển khai

- CI: job `cong-15-buoc` đủ 27/27 bước, `ci-khang-dinh` `exit 0`; hai required check không đổi tên; không có `continue-on-error`.
- `gate.log`: có dòng `SoShardSongSong=<n> ProcessorCount=<p>` và `INTEGRATION SHARD: 3/3 shard` (khi n > 1); Σ `Passed` không giảm.
- Bước [15]: `TEST CONG KIEM: 91/91` trên Linux. Gặp lại `FileLoadException`/`exit 134|139` ở `pwsh` con ⇒ mở lại §1.1.
- Thời gian job (`D-591` (2)): trung vị và max của ≥ 3 run xanh, cách đo ở [`WP-54-ci-patch.md` §8](WP-54-ci-patch.md).

| Số đo G6 (ORCH điền) | Giá trị |
|---|---|
| Run id / SHA | `50874449884` / `182570e3` (attempt 1, `workflow_dispatch`, 3/3 job success) |
| Số bước đạt | 27/27, `KET QUA: XANH (exit 0)` |
| `TEST CONG KIEM` (Linux) | 91/91 |
| Unit / integration Σ / E2E / ảnh | unit 5198 · integration 829 (579 + 230 + 20, 3/3 shard, `SoShardSongSong=3 ProcessorCount=4`) · Vitest 362 · E2E 8/8 · ảnh 27/27 |
| Thời gian job `cong-15-buoc` | 1311 s; trung vị và max của bốn run xanh ở [`WP-54-do-thoi-gian.md`](WP-54-do-thoi-gian.md), mục `BR-15` |
| Bảng từng ca của [15] | điền ở [`WP-54-do-thoi-gian.md`](WP-54-do-thoi-gian.md), mục thời gian từng ca |

## 5. Đường lùi (từng phần, độc lập)

| Phần | Cách lùi | Ai |
|---|---|---|
| Shard integration | Máy dev: `pwsh -File tools/kiem-tat-ca.ps1 -DayDu -SoShardSongSong 1` (cùng ba filter, chạy tuần tự, không cần sửa code). CI: đổi mặc định của `-SoShardSongSong` trong `tools/kiem-tat-ca.ps1` thành `1` bằng một commit. Không `git revert 654c8b96` đơn lẻ: `bb90ad4d` và `ShardBaoPhuTests` phụ thuộc vào nó | `ops` |
| `ci-khang-dinh` A8 | Giữ nguyên khi lùi shard về 1 (vẫn có dòng `INTEGRATION SHARD: 3/3`) | — |
| Probe PR gộp | `git revert d60e42c5` bỏ kiểm `loai` lạ (mở lại khe fail-open của `D-595`, cần quyết định mới); lùi cả luật "chỉ nhận `dong-wp`" phải sửa `tools/probe-cong-tai-lieu.ps1` tay vì `bb90ad4d` trộn nhiều phần | `qa` (vùng `probe-*`) |
| Font tự host | Lùi `914bc917` trước (cùng tệp `wp54-font.test.ts`, hàng "Ca quét font" dưới), rồi `git revert 80baad0e 9e0b51b6 087e8907` (thứ tự này: mới trước), rồi `pnpm lint/typecheck/test/build` và cổng so ảnh. Sau lùi, build lại cần tải font Google | `fe` |
| Cache `ci.yml` | `git revert 610273a2` — **việc của người**; cache hỏng thì xoá ở Actions → Caches hoặc đổi tiền tố `key` | người |
| Sửa flake + đo thời gian | `git checkout 1d0fc857~1 -- tools/test-cong-kiem.ps1` rồi commit (flake quay lại). Không `git revert 1d0fc857` cả commit: nó còn chứa hai tệp `docs/ops/` | `ops` |
| Ca quét font | `git revert 914bc917`; commit này cũng chạm `docs/tests/WP-54-testplan.md`, nếu xung đột ở đó thì giữ bản testplan hiện tại | `fe` |

Không có dữ liệu phải khôi phục.

## 6. Ai gọi khi hỏng

Người chủ dự án (merge, `ci.yml`, branch protection). `tools/*.ps1` trừ probe: vai `ops`; `tools/probe-*`: vai `qa`; font: vai `fe`.

# Handover N280 — WP-54 / hàng `W54-2b` (chuỗi `gd3-3`, `code`) — XONG: probe PR gộp chỉ nhận `dong-wp`, test bảo vệ shard, ca font, quét hạn chờ; CI Linux 27/27

> Phiên `N280` · chuỗi `gd3-3` · WP-54 · hàng `W54-2b` (vai `qa`, `ops`) · nhánh `feat/gd3-wp54-ci-nhanh` · ngày 21/12/2026.
> Phạm vi hàng: `tools/probe-cong-tai-lieu.ps1`, `tools/test-cong-kiem.ps1`, `tools/shard-integration.ps1`, hai tệp test mới,
> tài liệu `docs/tests/` + `docs/ops/`. 0 code sản phẩm, 0 `ci.yml`, 0 migration, 0 ảnh chuẩn.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows):

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **5198/5198** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS (1734 link · 4326 đường dẫn) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | 1 | 82/84 — hỏng cũ `B2`, `Y1` (launcher cục bộ + CRLF) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-54` | 0 | XANH |

Sau khi sửa (ORCH chạy lại):

| Lệnh | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error, 8 warning (không đổi) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | 5198/5198 |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~.ShardBaoPhuTests.` | 0 | 4/4 |
| `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem` | 0 | **49/49 → 61/61** |
| `pnpm lint` · `typecheck` · `test` (apps/admin-web) | 0 · 0 · 0 | **360/360** (trước 341) |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | 1 | 82/84 — đúng hai ca hỏng cũ `B2`, `Y1`; `Y10` xanh |
| `tools/agents/negative-control.ps1` | 0 | **12/12 đỏ → khôi phục → xanh** (testplan §7); ORCH chạy lại độc lập ca bỏ fail-closed thiếu `loai`: DAT |
| `check-agent-artifact.ps1 -Kind testplan` · `-Kind decision` | 0 · 0 | DAT · DAT |

**Cổng đầy đủ — CI Linux** `workflow_dispatch` run `50706216466` (SHA `f9920c5f`):

- 3/3 job xanh (`cong-15-buoc`, `openapi-drift`, `e2e-playwright`); `TONG SO BUOC DAT: 27`.
- Unit 5198; integration **829 passed, 0 failed, 0 skipped, 3/3 shard**; `TEST CONG KIEM: 90/90`; ảnh 27/27.
- `SoShardSongSong=3 ProcessorCount=4` ⇒ runner Linux có shard song song thật (`D-592` (a), (c)): G1 579 ca 5 ph 55 s · G2 230 ca 2 ph 10 s · G3 20 ca 6 ph 59 s.
- Job `cong-15-buoc` **1617 s** (mốc trước: trung bình 2068 s). **Một run**, chưa đủ kết luận mục tiêu trung vị ≤ 1620 s của `W54-5`; thời gian riêng bước [4] chưa trích.

**Không chạy cục bộ:** `kiem-tat-ca.ps1` trên máy dev Windows (đỏ vì môi trường: `EPERM` symlink ở `pnpm build`, `Y1`); bằng chứng là run CI trên.

**Sản phẩm** (commit `bb90ad4d`, `f9920c5f`):

| Tệp | Nội dung |
|---|---|
| `tools/probe-cong-tai-lieu.ps1` | `Lay-DanhSachWpXong` chỉ nhận `xong` + `loai` `-ceq 'dong-wp'`; thiếu/rỗng `loai` ⇒ `Loi` (fail-closed); ca `CA28`–`CA35` |
| `tools/test-cong-kiem.ps1` | `Y10` tính tập mong đợi theo cùng điều kiện, vẫn độc lập với probe; `SH5`/`SH12` theo ngưỡng mới |
| `tools/shard-integration.ps1` | ngưỡng integration 825 → **829** |
| `test/eCommerce.IntegrationTests/ShardBaoPhuTests.cs` | 4 ca, không cần Docker: gọi chính `Chay-IntegrationShard`, so bộ lọc thật với quy tắc `D-592` (1); lớp không `[Collection]` phải được miễn đích danh |
| `apps/admin-web/test/wp54-font.test.ts` | 19 ca: không tham chiếu Google Fonts; trọng số chữ trong tập cho phép |
| `docs/tests/WP-54-testplan.md` · `docs/ops/WP-54-do-thoi-gian.md` · `docs/ops/WP-54-ci-patch.md` | bằng chứng, bảng quét hạn chờ `D-592` (b) (**0 ca > 80 % hạn chờ**), bỏ `next/font/local` theo `D-593` |

**Danh sách WP của PR gộp hôm nay: 26** (16–26, 28, 31, 41–53). WP-29/30/32/33/34/54 chưa có hàng `dong-wp` xong.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`).

## 4. Quyết định mới

Không có `D-xx` mới.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | PR gộp `tich-hop/gd3-3` → `main` **đỏ ở WP-28** (25/26) tới khi người + kế toán ký `T-n` — có chủ đích (`D-591` (5)) | người · `T-n` |
| 2 | Preload `latin` + `vietnamese` chưa khôi phục (`D-593` (2): commit riêng trước `W54-4`) | `fe` |
| 3 | Ghi chú `docs/inbox/WP-54-arch.md` §4 theo `D-593` (3) chưa thêm | `arch` · trước `W54-4` |
| 4 | Negative control chưa chạy: NC-1 (bản gốc), NC-2, NC-4, NC-10 (tệp vùng `ops`), NC-9 (so ảnh, cần CI Linux) | `qa` · `W54-4` |
| 5 | BR-07, BR-14, BR-15, BR-17, BR-18 chưa có bằng chứng | `W54-n`, `W54-4`, `W54-5` |
| 6 | Ca trọng số chữ nhận thêm `inherit`/`initial`/`unset`/`revert` (rộng hơn chữ của `D-593` (c); `DataTable.css` đang dùng `inherit`) — `rev` xét | `rev` · `W54-4` |
| 7 | `rg "next/font/google" apps/admin-web/app` không bằng 0 theo nghĩa đen (còn trong chú thích `inter.css` + README); test bỏ chú thích và `.md` | `rev` · `W54-4` |
| 8 | Hàng `xong` có `loai` gõ sai hoa thường ⇒ WP rơi khỏi danh sách PR gộp không báo (ca K4 yêu cầu đúng hành vi này) | `rev` · `W54-4` |
| 9 | Quét hạn chờ: health Host là số thay thế (đo lúc mở cổng nghe); chưa đo từng request so hạn `HttpClient` 60 s (ba ca dài hơn 48 s) | `qa` · `W54-4` |
| 10 | `docs/ops/WP-54-ci-patch.md` dòng ~271 còn "integration Σ ≥ 825" (không sai, thấp hơn ngưỡng 829) | `ops` · `W54-5` |
| 11 | Build chặn mạng exit 0 trên Linux chưa thử (nợ từ `N279`) | `qa` · `W54-4` |

**Chờ người:** `W54-n` — áp bản vá `ci.yml` trong `docs/ops/WP-54-ci-patch.md` (một commit riêng trên `feat/gd3-wp54-ci-nhanh`). `T-n` — ký 6 mã đỏ.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG W54-2b → chuỗi `gd3-3` chỉ còn việc của người (`phien.ps1 next` exit 3).**

- Hàng chờ người: `T-n`, `W54-n`, `W29-n`, `G3-n`. `W54-4` mở sau khi `W54-n` được đánh dấu xong.
- Trong hàng `W54-4`, trước khi `rev` review: `fe` làm nợ #2, `arch` làm nợ #3.

```text
Trạng thái phiên: XONG W54-2b → chờ người (W54-n).
/chay-phien-code chuoi=gd3-3 W54-4   # sau khi đã áp W54-n; dán kèm "W54-n đã áp, commit <SHA>"
```

## 7. Trạng thái nhánh

- `feat/gd3-wp54-ci-nhanh`; `bb90ad4d`, `f9920c5f` + commit đóng `N280` (`git log -1`), đã push. **Không** đẩy `tich-hop/gd3-3` (chỉ ở hàng `dong-wp`). Không PR, không `main`, không đụng `.github/**`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, chạy lại cổng, commit/push, dispatch CI |
| `qa` | 2 | viết test; chạy negative control |
| `ops` | 1 | sửa `Y10`, ngưỡng shard, tài liệu ops |
| `ba` · `docrev` · `arch` · `be` · `fe` · `rev` · `decider` | 0 | không thuộc hàng |

Cảnh báo ghi ngoài vùng trong phiên: 0. Hạn mức `/usage`: chưa đo.

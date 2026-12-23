# Handover N293 — chuỗi `gd3-3` / hàng `W28-5` — DỞ DANG: tài liệu F6 xong, **G6 chưa có** (bước 16 đo hiệu năng đỏ)

> Phiên `N293` · chuỗi `gd3-3` · WP-28 · hàng `W28-5` (loại `dong-wp`, vai `ops` + ORCH) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.
> 0 tệp mã sản phẩm, 0 migration, 0 sửa `.github/**`, **chưa** đẩy vào `tich-hop/gd3-3`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, `e9642ebc`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5629/5629 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `check-agent-artifact.ps1` testplan (kèm `-Srs`) · review | DAT (23 BR, thiếu 0) · DAT (`VERDICT: PASS`, P1 = 0) |

Không đo lại build/test cục bộ lúc đóng: 0 tệp mã đổi trong phiên.

| Việc | Kết quả |
|---|---|
| `ops`: [tài liệu triển khai `SHP-003`](../ops/SHP-003-deploy.md) (đường lùi, chặn phát hành, runbook) | xong; dòng G6 ghi "chưa có" |
| `ba`: bảng nợ mục "Trạng thái triển khai" của [`shp-003`](../features/shipping/shp-003-cod-thu-ho-doi-cod.md) | dòng 8, 16, 21 cập nhật; thêm dòng 22 |
| Tệp [inbox `SHP-003`](../inbox/SHP-003-blocked.md) | đưa vào git, thêm một dòng "đã đóng" (`D-647`) |

**G6 — hai lượt `ci.yml` dispatch (`D-447`), cả hai đỏ:**

| Run | Head | `openapi-drift` · `e2e-playwright` | `cong-15-buoc` |
|---|---|---|---|
| `51314158871` | `e9642ebc` | xanh · xanh | 27/27 bước đạt, rồi đỏ ở cổng tham chiếu tài liệu (5 link tới tệp inbox chưa theo dõi) |
| `51322264339` | `9b85b1ab` | xanh · xanh | đỏ ở bước `[16]` hiệu năng DataTable: `templates-crud-danhsach--rows-1000` 1/3 lượt đạt (max 28,00 / 22,00 / 25,70 ms, ngưỡng 25) |

Số đo của run `51314158871` (**không** phải G6, chỉ để biết): unit 5629 · integration 948 (611 + 317 + 20, 3/3 shard) · E2E 8/8 · ảnh 27/27 + 27 ca axe. Ba phép mà `handover-n292.md` §2 ghi "chưa đo" (Playwright nguyên bộ, ảnh chuẩn, `pnpm build` Linux) đều nằm trong lượt này và đã qua.

Bằng chứng CI đã tải vào `artifacts/agents/n293-ci/` (không commit).

## 2. Chưa xong / cắt giữa

Hàng `W28-5` còn: G6 xanh trọn → FF `tich-hop/gd3-3` → điền kết quả G6 vào tài liệu triển khai. WP-28 **chưa đóng**.

## 3. Migration đã áp

Không có (không `pg_dump`). `Added_ShippingHub_Cod` vẫn chưa áp trên DB dev.

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-647` | `TẠM CHỐT (DEC)` | Commit tệp inbox kèm dòng "đã đóng", kiểm link trên worktree sạch, một dispatch mới |
| `D-648` | `TẠM CHỐT (DEC)` | Không dispatch thêm trong N293; phiên sau chẩn đoán + sửa phép đo bước 16 trước, rồi dispatch đúng một lần |

`check-agent-artifact.ps1 -Kind decision` đạt cho cả hai. Cả hai ở [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

**Chặn phát hành, giữ nguyên:** `D-638`, `D-640`, `D-641`, `D-642`, `IdempotencyGuard` không gán tenant.

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **P2** flake bước 16: số lượt vượt 25 ms ở story `templates-crud` tăng từ 1/51 (N194–N265) lên 6/15 từ 21/12 (`D-648`); tương quan với shard WP-54 và image runner mới, chưa phải nguyên nhân. Còn mở **kể cả khi** lượt sau xanh | `ops` · N294 |
| 2 | P3: `tools/kiem-link-tai-lieu.ps1` không báo đích chưa được git theo dõi và PASS khi quét 0 tệp (`D-647`) | `ops` · ngoài WP-28 |
| 3 | Chưa có đường ghi Setting `ShippingHub.Cod.*` theo tenant (dòng 22 bảng nợ `shp-003`) | `be` · trước go-live |
| 4 | `SHP-002-deploy.md` §2.2 ghi đổi Setting bằng `setting-management/*`, có vẻ trái chú thích ở `ChinhSachHanMucAppService.cs` (`ops` thấy, chưa đo) | `ops` · lần chạm tệp kế |
| 5 | Tài liệu triển khai §1 còn ghi head `e9642ebc` | `ops` · khi điền G6 |
| 6 | Tệp inbox: `handover-n292.md` §5 dòng 6 ghi "người xoá" và mục #3 của review `SHP-003` đã được `D-647` thay — giữ tệp làm lịch sử | — |
| 7 | Nợ còn lại của `handover-n292.md` §5 dòng 1–4, 7 | như đã ghi |

**Chờ người (không chặn `W28-5`):** nguyên 8 câu ở [`handover-n292.md`](handover-n292.md) §5, chưa câu nào được trả lời.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-28` → mở lại `W28-5`.**

Làm theo `D-648`:

1. ORCH tải số của các run còn thiếu (ít nhất `50812891231`; `51314158871` đã có) bằng `gh run download`.
2. `ops` chẩn đoán (tiến trình/container do cổng bật còn chạy sót khi bước 16 đo? image/CPU runner có đổi?) rồi sửa **đúng một** tệp `tools/kiem-hieu-nang-datatable.ps1`, một commit: in tình trạng máy trước và sau khi đo, không đổi mã thoát. **Cấm** đổi ngưỡng, số lượt, luật ≥ 2/3, kịch bản cuộn, thứ tự bước, `ci.yml`, `packages/ui`, spec; không thêm retry/chờ.
3. Trước dispatch: các ca bước 16 của `tools/test-cong-kiem.ps1` xanh và không bị sửa; `git diff --name-only 9b85b1ab..HEAD` có tệp ở mục 2; link PASS trên worktree sạch.
4. Dispatch **một** lần. Xanh trọn ⇒ FF `tich-hop/gd3-3`, `PH done`. Đỏ lại ở bước 16 ⇒ `PH blocked`, trình người bảng số. Đỏ ở bước khác ⇒ `PH dodang` + `decider`.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push `origin`; head đo của run thứ hai `9b85b1ab`, commit đóng phiên xem `git log -1`. **Không** FF `tich-hop/gd3-3`, không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `ops` | 2 | tài liệu triển khai + dòng G6 |
| `ba` | 2 | bảng nợ + dòng "đã đóng" |
| `decider` | 2 | `D-647`, `D-648` |
| `be` · `fe` · `qa` · `rev` · `arch` · `docrev` | 0 | |

0 cảnh báo ghi ngoài vùng cho các vai của phiên này.

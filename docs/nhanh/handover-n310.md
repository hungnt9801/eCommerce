# Handover N310 — chuỗi `gd3-3` / hàng `W30-5` — đóng `WP-30` (`SAL-006`)

> Phiên `N310` · WP-30 · nhánh `feat/gd3-wp30-rma` → `tich-hop/gd3-3` · ngày 26/12/2026. Mã đo G6: `288546db`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, `2db8ce00`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6186/6186 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Thay đổi:

- `ops`: [`SAL-006-deploy`](../ops/SAL-006-deploy.md) (điều kiện chặn phát hành, cấu hình, quyền, đường lùi, runbook).
- `ops`: `tools/kiem-ngan-sach-bundle.ps1` quét thêm tiền tố `order/returns` (ca mới `B4` trong `test-cong-kiem.ps1`; ngưỡng và luật giữ nguyên); `tools/sinh-anh-linux.ps1` thêm `--workdir /work`. Trả nợ [`handover-n307`](handover-n307.md) §5 #2 (ghi vào hướng dẫn) và #6.
- `arch`: [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §8 liệt kê thêm `order/returns`.

Đo lại:

| Lệnh / kiểm | Kết quả |
|---|---|
| **G6** — CI Linux run `51907669676` (`kiem-tat-ca.ps1 -DayDu`, `workflow_dispatch`, head `288546db`, attempt 1) | 3/3 job success · `Evidence.json` `Passed`, **27/27 bước** · build 0 error 7 warning · unit 6186 · integration 1143/1143 (0 skip) · DB 25/25 · test cổng **92/92** · e2e 173/173 · Vitest `admin-web` 579/579 · Playwright 53 + `TC-23` hai lượt · so ảnh 94 passed |
| Bước 12, ngân sách bundle (cùng run) | 10 route đạt; `order/returns` 166017 B (162,1 KiB) < 200 KiB |
| Bước 16 (cùng run) | hai story 3/3 lượt đạt; `templates-crud` max 22,1 / 21,9 / 19,3 ms |
| `check-agent-artifact.ps1 -Kind testplan -Srs …sal-006…` (G4) | exit 0 · 23 `BR-`, 0 thiếu |
| `check-agent-artifact.ps1 -Kind review` (G5) | exit 0 · `VERDICT=PASS`, P1 = 0 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` · `check:mermaid` | exit 0 · 215 khối, 0 lỗi |
| `test-cong-kiem.ps1 -ChiKiemMoc` (Windows, ORCH chạy lại) | exit 1, 84/86: `B2` (tệp baseline CRLF), `Y1` (launcher gitignored); cả hai xanh trên CI |
| Host thật, `Sales__Workers__Enabled=true`, DB nháp `ecommerce_n310_worker` (đã xoá) | `/health-status` 200 · worker `return-expire`, `return-refund-reconcile` chạy nhịp đầu · `GET /api/v1/order-returns` không token `401`. Đóng [`handover-n305`](handover-n305.md) §5 #5 ở máy dev; staging chưa đo |

Bằng chứng CI và log Host: `artifacts/agents/n310-ci/` (không commit).

**Bước 16:** đây là run thứ hai sau bản sửa `W30-4b`; cộng `51900227206` là 0/6 lượt vượt 25 ms ở `templates-crud` (trước sửa: 1/3 mỗi run). Mẫu còn nhỏ.

## 2. Chưa xong / cắt giữa

Không. `WP-30` đóng trên nhánh tích hợp.

## 3. Migration đã áp

Không áp migration nào lên DB dev. `DbMigrator` chỉ chạy trên DB nháp `ecommerce_n310_worker` (đã xoá).

## 4. Quyết định mới

Không có `D-xx` mới. G6 lấy theo `D-447`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Lỗi có sẵn, mới phát hiện** — động cơ giá vốn `PRC-001` không dựng được trong Host: `CostFeedLookupAdapter` không khớp quy ước tên nên `ICostFeedLookup` không được đăng ký (nguyên nhân suy ra, tin cậy cao, chưa sửa thử). Có từ `WP-17` (`54ab64be`), đã trên `main`. Mặc định tắt nên chưa sai số liệu; bật `Pricing:GiaVonDongCo` thì không có giá vốn tự động. `CostPriceLookupAdapter` cùng khuôn (`REP-002` sẽ dùng port này). `PRC-001-arch.md` dòng 239–241 ghi sai | người quyết hàng sửa · trước khi bật động cơ, trước `REP-002` |
| 2 | Phát hành `SAL-006` còn bị chặn: [`SAL-006-deploy`](../ops/SAL-006-deploy.md) §2 (13 điểm) | như ghi ở đó · trước release |
| 3 | SQL ở hướng dẫn §7.1 chưa chạy trên DB nào; truy vấn bốn nhóm dữ liệu trả cũ chưa viết | `ops`, `qa` · trước release |
| 4 | `inventory/bill` còn cách ngân sách bundle khoảng 3,8 KiB (200917 B / 204800 B) | `fe` · lần sửa màn kho kế |
| 5 | `test-cong-kiem.ps1` ca `B2` đỏ trên checkout Windows CRLF | `ops` · khi tiện |
| 6 | `W30-4b`: lỗi thân bảng ảo hoá trắng và các P3 ([`handover-n309`](handover-n309.md) §5) còn nguyên | như đã ghi |
| 7 | DB dev đỏ `kiem-db` ①c và bộ nợ `N307` còn nguyên ([`handover-n308`](handover-n308.md) §5) | như đã ghi |

**Chờ người** (không câu nào chặn `W32-1`):

| Câu | Khuyến nghị |
|---|---|
| Lỗi DI giá vốn (§5 #1): sửa ở đâu? Đây là việc ngoài lộ trình | **Mở một PR sửa riêng từ `main`** (thêm `[ExposeServices]` cho hai adapter, test resolve từ container Host, sửa `PRC-001-arch.md`) |
| Lỗi thân bảng trắng ([`handover-n309`](handover-n309.md) §5 #1): có mở hàng sửa không? | **Mở một hàng nhỏ trước release** |
| Các câu còn treo ở [`handover-n307`](handover-n307.md) §5 (`D-681`, `AQ13`, thuế `OrderReturnedEto`, `D-669`) | như đã ghi ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-30 → mở WP-32 (`W32-1`) của chuỗi `gd3-3`.**

- `W32-1`: F0–F2b của `WP-32` (đọc SRS theo mục, ARCH, BA sửa `SHP-002`); dừng ở điểm xanh, người ký `W32-n` trước `W32-2`.
- Nhánh `WP-32` cắt từ đỉnh `origin/tich-hop/gd3-3`.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đẩy lên `origin` và đưa vào `tich-hop/gd3-3` bằng fast-forward (SHA: `git log -1`). Commit sau head đo G6 chỉ chạm `docs/**` và `agents/state/**`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `ops` | 3 | một lần chạm trần 30 lượt, gọi tiếp |
| `arch` | 1 | một dòng `docs/ui/01` |
| `ba` | 1 | chỉ đọc: tra lỗi DI |

Hook chặn ORCH gọi codegraph một lần (đúng luật); việc tra mã đã giao `ba`.

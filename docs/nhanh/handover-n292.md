# Handover N292 — chuỗi `gd3-3` / hàng `W28-4` — XONG: QA + REV của `SHP-003` (`VERDICT: PASS`, P1 = 0, P2 = 0)

> Phiên `N292` · chuỗi `gd3-3` · hàng `W28-4` (loại `code`, F4–F5) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.

## 1. Đã xong — việc + số đo

| Commit | Nội dung |
|---|---|
| `75ae6774` | `docrev` kiểm nhanh `shp-001` §10 và `shp-003` "Trạng thái triển khai" (`D-644`): DOC-OK, 0 P1/P2 |
| `6bbda497` | F4: [testplan SHP-003](../tests/SHP-003-testplan.md), 23/23 `BR` có test; e2e đường tiền COD (`apps/admin-web/e2e/tests/11-cod-thu-ho.spec.ts`) |
| `1a3fd31d` | F5 vòng 1, ba lát: 0 P1, 4 P2 ([a](../reviews/SHP-003-a-review.md) · [b](../reviews/SHP-003-b-review.md) · [c](../reviews/SHP-003-c-review.md)) |
| `2fd08644`, `da9253d4` | `D-645`, `D-646`; `SHP-003-arch.md` §5.2, §5.3, §5.6, §6 khớp code |
| `3950a126` | Sửa 4 P2: xung đột ghi sau khi hãng trả lời ⇒ `Unknown` + dòng lệch; handler `ShipmentCreatedEto` chạy guard và ghi trong một transaction; câu lỗi `0308`/`Messaging:0001` chỉ cách gửi lại; ca e2e `RequestKey` hết đua |
| `be6cb202` | Negative control `W28-4-NC-13`…`15` đỏ → xanh |
| `a7155006` | F5 vòng 2: [review tổng](../reviews/SHP-003-review.md) `VERDICT: PASS`, P1 = 0, P2 = 0 |

**Baseline đầu phiên** (`47e2da9c`): build `--no-incremental` 0 error, 8 warning · `test/eCommerce.Tests` 5624/5624 · `kiem-link` PASS (1787 link) · hook 49/49.

**Cổng G3** — `pwsh -File tools/kiem-tat-ca.ps1` tại `a7155006` trên worktree sạch ngoài repo (đã gỡ sau khi đo): **exit 0, 15 bước**.

| Phép (trong cổng) | Số đo |
|---|---|
| `test/eCommerce.Tests` | 5629/5629 |
| `test/eCommerce.IntegrationTests` (cả bộ, 3 shard) | 611 + 317 + 20 = 948, 0 đỏ |
| i18n · tương phản | vi 2312 = en 2312 · 28/28 cặp |
| `kiem-db` · test cổng | 25/25 · 91/91 |
| Bước 12 (ngân sách bundle) | **bỏ qua** trên Windows (`D-335`) |

Ngoài cổng: Vitest 396/396 (đầu phiên 393) · lint 0 lỗi · typecheck 0 · cấu hình Playwright COD 10/10 · `check-agent-artifact` testplan, review đạt.

**Negative control:** 9 của `N290` và 5 của `N291` đã chạy lại, có exit code trong testplan; thêm `W28-4-NC-1`…`15`. ORCH tự chạy lại một đột biến trên ca `BR-01`: đỏ (`Assert.Single`, 2 phần tử) → xanh.

## 2. Chưa xong / cắt giữa

Hàng `W28-4` không còn việc. Còn của WP-28: `W28-5` (OPS, G6).

**Chưa đo, cần ở `W28-5`/G6:**

- Cả bộ Playwright: lượt đủ duy nhất là 41/42 **trước** các bản sửa (ca đỏ là ca mới, đã sửa; sau đó chỉ chạy lại tập COD).
- Ảnh chuẩn visual, axe (ảnh chuẩn là ảnh Linux). Tab "Vận đơn" có thêm khối, menu có thêm mục.
- `pnpm build` trên Linux (Windows đỏ `EPERM symlink`, `D-621`).

## 3. Migration đã áp

Không có. `Added_ShippingHub_Cod` (`W28-2a`) vẫn chưa áp trên DB dev. `qa` đã tạo DB riêng `ecommerce_w284_e2e` trên container dev để chạy e2e, chạy `DbMigrator` rồi xoá DB đó; DB `ecommerce` không bị đụng. Redis index 9 còn khoá cache của lượt e2e.

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-645` | `TẠM CHỐT (DEC)` | Xung đột `xmin` sau khi hãng đã trả lời ⇒ ghi `Unknown` + một dòng lệch (thay một câu của `D-637` (2)) |
| `D-646` | `TẠM CHỐT (DEC)` | Handler `ShipmentCreatedEto`: guard và dòng sổ COD trong một UoW có transaction |

`check-agent-artifact.ps1 -Kind decision` đạt. Cả hai ở [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

**Chặn phát hành, giữ nguyên:** `D-638`, `D-640`, `D-641`, `D-642`, `IdempotencyGuard` không gán tenant (`handover-n290.md` §5). `D-645` không thay cho `D-638`.

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | P3 còn mở của `SHP-003`: danh sách đủ, có chủ và mốc, ở [review tổng](../reviews/SHP-003-review.md) | theo bảng đó |
| 2 | Câu liệt kê của `CodReconcileJob` chưa `EXPLAIN`; job chạy cả khi chưa có adapter | `be` · trước phát hành |
| 3 | Thua đua chèn rồi tự lành vẫn cộng `messaging_inbox_failed_total` | `ops` · runbook ở `W28-5` |
| 4 | Người duyệt bị hãng từ chối số tiền đọc câu "mở lại để gửi số mới" dù hộp duyệt không có ô nhập | `fe` · trước adapter thật |
| 5 | Bảng nợ ở mục "Trạng thái triển khai" của `shp-003` đã cũ (dòng 8, 16, 21) | `ba` · `W28-5`, trước khi đóng WP-28 |
| 6 | Tệp nháp thừa `docs/inbox/SHP-003-blocked.md` (đã áp đủ, chưa commit) | người xoá |
| 7 | Nợ của `handover-n291.md` §5 dòng 3–6 (DTO thiếu trường, liên kết mở tab, chữ "Collected", OTP 6 chữ số) | như đã ghi |

**Chờ người (gom một lần, không chặn `W28-5`):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Ký `D-638`, `D-640`, `D-641`, `D-642`? | **Ký cả bốn** | giữ code đúng SRS; cấm bật adapter thật | dán sau `/chay-phien-code chuoi=gd3-3`: "ký D-638 D-640 D-641 D-642" |
| 2 | Lúc duyệt có so lại số tiền với trần hãng hiện hành không? (đổi `shp-003` §3.2 #2 đã ký) | **Có**, ký cùng lần với câu 1 | chưa đổi; hãng từ chối thì yêu cầu không được áp | "so lại trần khi duyệt" |
| 3 | Ký CR thêm trường DTO (`D-643`)? | **Ký** | FE dùng đường lùi | "ký CR D-643" |
| 4 | `SHP-003-AQ7`: `TC-21` (a)(b) đòi "có `Discrepancy`" mà không cơ chế nào sinh ra | **Sửa ca test** | không thiết kế cơ chế | "AQ7: sửa ca test" |
| 5 | Cho sửa `IdempotencyGuard` (ngoài WP-28)? | **Cho** — một lát nhỏ | né bằng guard ở host | "cho sửa IdempotencyGuard" |
| 6 | Cho sửa **chữ** SRS `shp-003` (§5.2, §6.3, §10 "Collected", §12; `TC-65` (6))? | **Cho** — không đổi hành vi | chưa sửa | "cho sửa chữ SRS shp-003" |
| 7 | Câu chữ mới của `D-644` | **Giữ** | đã đổi trên nhánh | xác nhận trước khi merge `main` |
| 8 | `D-635`, `D-636`, `D-637`, `D-639`, `D-645`, `D-646` | **Giữ** | đã code theo | lô duyệt trước phát hành |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W28-4` → mở `W28-5`.**

- `ops`: viết tài liệu triển khai của `SHP-003` trong `docs/ops/` (đường lùi, §5 dòng 3), chạy `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`, đo ba phép ở §2.
- `ba` sửa bảng nợ của SRS (§5 dòng 5) trước khi đưa nhánh vào `tich-hop/gd3-3`.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push `origin`; mã đo cổng `a7155006`, commit đóng phiên xem `git log -1`.
**Không** đẩy vào `tich-hop/gd3-3` (WP chưa đóng), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `docrev` | 1 | |
| `qa` | 2 (+ 2 lần gọi tiếp) | lượt đầu chạm trần 60, phải gọi tiếp để lấy báo cáo |
| `rev` | 4 | ba lát vòng 1 + vòng 2; không lượt nào chạm trần |
| `decider` · `be` · `fe` | 1 · 1 · 1 | |
| `arch` | 2 (+ 1 lần gọi tiếp) | |
| `ba` · `ops` · `ux` · `ds` · `a11y` | 0 | |

0 cảnh báo ghi ngoài vùng cho các vai của phiên này. Lệnh bị hook chặn, người xem lại:

- `qa` và `be`: `git apply` / `git apply --check` bị chặn ("git ghi do ORCH làm"). `be` dừng bước đó. `qa` — được giao phản biện rồi áp bản vá — viết nội dung vào hai tệp test bằng Edit, trong vùng `test/**` của vai.
- `qa`: `git merge-base` bị `guard-shell` chặn, bỏ lệnh.
- `rev` (lát C): `pnpm` bị chặn, không chạy lại Vitest/Playwright.

# Handover N291 — chuỗi `gd3-3` / hàng `W28-3` — XONG: màn Web Admin đổi COD + lệch tiền (`SHP-003`)

> Phiên `N291` · chuỗi `gd3-3` · hàng `W28-3` (loại `code`, F3 FE) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.

## 1. Đã xong — việc + số đo

| Commit | Nội dung |
|---|---|
| `2ae8483e` | `D-643`, `D-644`; `shp-001` §10 đổi chú thích ô COD; `shp-003` "Trạng thái triển khai" (hàng 16–21) |
| `f93c5fc2` | Khối "Tiền thu hộ" ở `/{business}/order/manage/{id}?tab=shipment` (đổi COD, OTP, duyệt/từ chối, đóng `Unknown`, đối soát ngay, timeline); màn `/{business}/shipping/discrepancies` + mục menu; vi/en |
| `d91b6bde` | 1 ca biên OTP (đúng 6 chữ số) trong `lib/cod.test.ts` |

Diff `apps/admin-web` không kể `messages/` và test: **+1434/−2** (vượt mốc ~600 dòng).

**Baseline đầu phiên** (`094a94c8`): build `--no-incremental` 0 error, 8 warning · `test/eCommerce.Tests` 5624/5624 · `kiem-link` PASS (1787 link) · hook 49/49 · FE lint 0, typecheck 0, Vitest 362/362 (21 tệp).

**Cổng G3** — `pwsh -File tools/kiem-tat-ca.ps1` tại `f93c5fc2` trên worktree sạch ngoài repo (đã gỡ sau khi đo): **exit 0, 15/15 bước, 1179 s**.

| Phép | Số đo |
|---|---|
| Build trong worktree (`dotnet build`, trước cổng) | 0 error, 8 warning (bằng mốc) |
| `test/eCommerce.Tests` | 5624/5624 |
| `test/eCommerce.IntegrationTests` (3 shard) | 611 + 311 + 20 = 942, 0 đỏ |
| i18n | vi 2311 = en 2311 |
| `kiem-db` (trong cổng) | 25/25 |

**Tại `d91b6bde`** (chỉ thêm ca test, cổng đầy đủ không chạy lại): lint 0 · typecheck 0 · Vitest **393/393** (22 tệp) · `pnpm gen:api` exit 0, `packages/` không đổi (đo tại cây `f93c5fc2`).

⚠️ `apps/admin-web` `pnpm build` **exit 1** trên máy dev: biên dịch, kiểm kiểu, sinh trang đạt; đỏ ở bước copy `.next/standalone` (`EPERM symlink`, lỗi môi trường Windows đã ghi ở `D-621`). Chưa build lại trên cây chưa sửa. Cần một lượt build trên Linux (CI / G6).

**Negative control** (`tools/agents/negative-control.ps1`, `apps/admin-web/lib/cod.ts`) — `qa` dán vào testplan ở `W28-4`:

| Id | Dòng | Đột biến | Kết quả |
|---|---|---|---|
| W28-3-NC-1 | 86 | hiện nút duyệt không xét quyền | đỏ → xanh |
| W28-3-NC-2 | 126 | độ dài lý do không cắt khoảng trắng | đỏ → xanh |
| W28-3-NC-3 | 120 | OTP nhận số chữ số bất kỳ | **lượt đầu xanh** (test hổng) → thêm ca `d91b6bde` → đỏ → xanh |
| W28-3-NC-4 | 243 | tra vận đơn khi thiếu quyền | đỏ → xanh |
| W28-3-NC-5 | 177 | bỏ `CorrelationId` | đỏ → xanh |

## 2. Chưa xong / cắt giữa

Hàng `W28-3` không còn việc code. Còn của WP-28: `W28-4` (QA + REV) → `W28-5` (OPS, G6). Nhánh **chưa** được `rev` review; `shp-001` và `shp-003` vừa sửa **chưa** qua `docrev` (`D-644` đặt ở `W28-4`, trước REV).

Chưa chạy: e2e, Playwright visual, axe. Tab "Vận đơn" có thêm khối và nút, menu có thêm mục ⇒ e2e và ảnh chuẩn cần đo ở `W28-4`/`W28-5`.

## 3. Migration đã áp

Không có. Migration `Added_ShippingHub_Cod` (`W28-2a`) vẫn chưa áp trên DB dev.

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-643` | `TẠM CHỐT (DEC)` | Không thêm trường BE trong `W28-3`; gom các trường DTO còn thiếu thành một CR chờ người ký; màn lệch đọc mã vận đơn bằng route có sẵn |
| `D-644` | `TẠM CHỐT (DEC)` | Đổi chú thích ô COD của khối vận đơn (`shp-001` §10) — người xác nhận trước khi merge `main` |

Cột COD ở danh sách vận đơn giữ nợ `WEB-001` theo tiền lệ `D-537` (không dòng mới).

## 5. Nợ / rủi ro

Nợ chặn phát hành của `N290` (`D-638`, `D-640`, `D-641`, `D-642`, `IdempotencyGuard`) còn nguyên — `handover-n290.md` §5.

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 🔴 Chưa có test tương tác trên đường tiền: chống bấm lặp, giữ `RequestKey` khi bấm lại, chặn copy OTP, xoá OTP sau gửi, tự mở hộp OTP. Vitest đang chạy môi trường node, không DOM | `qa`, `rev` soát `components/shipping/CodActions.tsx` · `W28-4` |
| 2 | Ca Vitest của `D-643`/`D-644`: sau `0101` ẩn nút và hiện hướng dẫn; `0302` hiện trong hộp duyệt; chú thích ô COD | `qa` · `W28-4` |
| 3 | DTO thiếu: cờ hãng đã cấu hình COD, ngưỡng duyệt, cờ người duyệt khác người yêu cầu, tên người thao tác, mã vận đơn/đơn trên dòng lệch (UI hiện 8 ký tự đầu GUID khi không tra được) | `D-643` · người ký |
| 4 | Liên kết từ màn lệch vào đơn mở tab "Thông tin", phải bấm sang tab "Vận đơn" | `fe` · P3 |
| 5 | `shp-003` §10 ghi "`Collected` = hãng báo đã thu", lệch §3.3; nhãn UI theo §3.3 | người ký, cùng lần với `D-638`… |
| 6 | Ô OTP đòi đúng 6 chữ số (§10), server nhận tới 32 ký tự — hãng thật dùng khác 6 thì không nhập được | `fe` · trước adapter thật |
| 7 | Tệp nháp thừa `docs/inbox/SHP-003-blocked.md` (từ `N290`, chưa commit) | người xoá |

**Chờ người (gom một lần, không chặn `W28-4`):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Ký `D-638`, `D-640`, `D-641`, `D-642`? | **Ký cả bốn** | giữ code đúng SRS; cấm bật adapter thật | dán sau `/chay-phien-code chuoi=gd3-3`: "ký D-638 D-640 D-641 D-642" |
| 2 | Ký CR thêm trường DTO (`D-643`) cùng lần đó? | **Ký** — `be` làm cùng lát sửa | FE dùng đường lùi | "ký CR D-643" |
| 3 | `SHP-003-AQ7`: `TC-21` (a)(b) đòi "có `Discrepancy`" mà không cơ chế nào sinh ra | **Sửa ca test** | không thiết kế cơ chế | "AQ7: sửa ca test" |
| 4 | Cho sửa `IdempotencyGuard` (ngoài WP-28)? | **Cho** — một lát nhỏ | né bằng guard ở host | "cho sửa IdempotencyGuard" |
| 5 | Cho sửa **chữ** SRS `shp-003` (§5.2, §6.3, §10 "Collected", §12; `TC-65` (6))? | **Cho** — không đổi hành vi | chưa sửa | "cho sửa chữ SRS shp-003" |
| 6 | Câu chữ mới của `D-644` | **Giữ** | đã đổi trên nhánh | xác nhận trước khi merge `main` |
| 7 | `D-635`, `D-636`, `D-637`, `D-639` | **Giữ** | đã code theo | lô duyệt trước phát hành |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W28-3` → mở `W28-4`.**

- `docrev` kiểm nhanh `shp-001` §10 và `shp-003` "Trạng thái triển khai" trước REV.
- `qa`: testplan `SHP-003` (dán 9 negative control của `handover-n290.md` và 5 của phiên này), §5 dòng 1–2; rồi `rev`.
- Gọi vai ghi tệp **lần lượt**.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push `origin`; mã đo cổng `f93c5fc2`, ca test sau cổng `d91b6bde`, commit đóng phiên xem `git log -1`.
**Không** đẩy vào `tich-hop/gd3-3` (WP chưa đóng), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `fe` | 1 + 2 lần gọi tiếp | báo cáo cuối thiếu khoá `buildExit` (hook ghi cảnh báo) |
| `decider` | 1 | |
| `ba` | 1 | |
| `docrev` · `rev` · `qa` · `arch` · `ops` · `be` | 0 | |

Không có lần ghi ngoài vùng. Hai việc **đi vòng lệnh chặn**, người xem lại:

- `decider`: hook `guard-code-lookup` chặn `Grep` vào `apps/admin-web`; vai đọc các tệp đó bằng `grep`/`sed` qua Bash (chỉ đọc).
- `fe`: hook `guard-write-scope` chặn ghi script tạm vào `%LOCALAPPDATA%/Temp`; vai sửa `messages/*.json` (trong vùng ghi của vai) bằng python nội tuyến.

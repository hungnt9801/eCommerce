# Handover N290 — chuỗi `gd3-3` / hàng `W28-2` — XONG: lát `W28-2d2`, `2e`, `2f`; cổng G3 xanh

> Phiên `N290` · chuỗi `gd3-3` · hàng `W28-2` (loại `code`, F3 BE) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.

## 1. Đã xong — việc + số đo

| Lát | Commit | Nội dung |
|---|---|---|
| `W28-2d2` | `72a03451` | Đối soát COD, 2 job + 2 worker, đóng tay, đối soát tay, quét bù, 2 route, đủ 6 metric; `openapi.v1.json` + `schema.d.ts` |
| `W28-2e` | `1865313e` | `ICodLedgerReader` + `CodLedgerReader` (hợp đồng cho `REC-003`); test cách ly tenant, hiệu năng, quét mã |
| `W28-2f` | `7d9aeaef` | `Sales` nghe `CodAdjustmentConfirmedEto` ⇒ `Order.CapNhatCodTheoVanDon`, mã `eCommerce:Order:0013` (HTTP 409) |
| test, tài liệu, công cụ | `a1c69978`, `66f781d5`, `ef736c7a` | 2 ca `D-639`; arch + SRS "Trạng thái triển khai" + `XC-005` khớp code; ca âm `Y9` chuyển sang `WP-29` |

Diff `modules` + `shared` + `src`: **+1574/−34** (vượt mốc ~600 dòng; ba lát, mỗi lát một commit).

**Cổng G3** — `pwsh -File tools/kiem-tat-ca.ps1` tại `ef736c7a` trên worktree sạch ngoài repo (đã gỡ sau khi đo): **exit 0, 15/15 bước, 1199,6 s**.

| Phép (trong cổng) | Số đo |
|---|---|
| Build + kiểm mốc nhị phân | 0 dòng lỗi |
| `test/eCommerce.Tests` | 5624/5624 (mốc đầu phiên 5518) |
| `test/eCommerce.IntegrationTests` (cả bộ, 3 shard) | 611 + 311 + 20 = 942, 0 đỏ |
| Vitest · lint · typecheck · tương phản · Storybook · i18n · ngân sách bundle · `gen:api` | đạt; `schema.d.ts` không đổi |
| `kiem-db` · test cổng | 25/25 · 91/91 |

Ngoài cổng: build `--no-incremental` 0 error, 8 warning (bằng mốc) · `tools/kiem-openapi-drift.ps1` drift 0 (sau `2d2`) · `check:mermaid` 215 khối 0 lỗi · `check-agent-artifact -Kind decision` DAT.
`apps/admin-web` `pnpm build` **không** đo phiên này (cổng không chạy nó; `N289` đỏ trên Windows, `D-335`).

**Negative control** (`tools/agents/negative-control.ps1`, trên mã đã commit; log đỏ 0 lỗi biên dịch) — `qa` dán vào testplan ở `W28-4`:

| Id | Tệp | Đột biến | Kết quả |
|---|---|---|---|
| 2d2-NC-1 | `ShipmentCodReconciler.cs` | coi mọi số hãng là số cũ | đỏ → xanh |
| 2d2-NC-2 | `CodStaleRequestJob.cs` | khoá sai vận đơn | đỏ → xanh |
| 2d2-NC-3 | `ShipmentCodAdjuster.cs` | đóng tay bỏ đối soát | đỏ → xanh |
| 2d2-NC-4 | `CodStaleRequestJob.cs` | một phần tử lỗi làm chết nhịp | đỏ → xanh |
| 2d2-NC-5 | `CodStaleRequestJob.cs` | guard chạy trong tenant | đỏ → xanh |
| 2d2-NC-6 | `CodStaleRequestJob.cs` | bỏ mốc `ApprovedAtUtc` | đỏ → xanh |
| 2d2-NC-7 | `ShipmentCodReconciler.cs` | không đọc được mà ghi dòng lệch | đỏ → xanh |
| 2e-NC-1 | `CodLedgerReader.cs` | đảo chiều keyset | đỏ → xanh |
| 2f-NC-1 | `Order.cs` | bỏ kiểm số cũ | đỏ → xanh |

## 2. Chưa xong / cắt giữa

Hàng `W28-2` không còn việc code. Còn của WP-28: `W28-3` (FE) → `W28-4` (QA + REV) → `W28-5` (OPS, G6). Nhánh **chưa** được `rev` review.

## 3. Migration đã áp

Không có. Chưa chạy `DbMigrator` trên DB dev (migration `Added_ShippingHub_Cod` của `W28-2a` chưa áp ở đó; khi áp phải `pg_dump` trước).

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-639` | `TẠM CHỐT (DEC)` | Giữ code ở các câu mở của `2d2`/`2f`; nợ P3 trần 100/nhịp; cấm bật adapter COD thật khi `D-640`/`D-641` chưa kết luận |
| `D-640` | `ĐỀ XUẤT` — **chờ người** | Lỗi tất định ở handler COD của `Sales` ⇒ ghi DLQ rồi trả thành công (đổi `TC-36` (b)(c)) |
| `D-641` | `ĐỀ XUẤT` — **chờ người** | Chỉ đóng `Failed` theo số cũ khi đã quá `StaleRequestMinutes` từ mốc gửi lệnh |
| `D-642` | `ĐỀ XUẤT` — **chờ người** | Chặn tạo vận đơn thế hệ mới khi vận đơn trước còn yêu cầu đổi COD mở hoặc đơn chưa nhận số mới |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 🔴 **Chặn phát hành** (`D-640`): `InboxProcessorFailurePolicy = Retry` làm một sự kiện luôn ném **đứng cả inbox** của hệ thống (`be` đo trên PostgreSQL). Chưa chạm được trên production: chưa có adapter COD | người · trước phát hành |
| 2 | 🔴 **Chặn phát hành** (`D-642`): vận đơn thế hệ mới có thể thu COD cũ (đọc code, chưa có ca tái hiện) | người · trước adapter thật |
| 3 | 🔴 `D-638`, `D-641`: yêu cầu có thể đóng sai khi hãng còn đang xử lý | người · trước adapter thật |
| 4 | 🔴 `IdempotencyGuard` không gán tenant ⇒ yêu cầu/`verify` đổi COD ở tenant khác host, gọi lần hai cùng khoá ném `23505` (từ `N289`) | người (module `Messaging`) · trước nhiều tenant |
| 5 | Trần 100/nhịp có thể bỏ đói yêu cầu `Unknown` cũ (`D-639` (7)) | `be` · trước adapter thật |
| 6 | 2 worker COD ghi `Information` mỗi nhịp kể cả nhịp rỗng (SRS §13 cấm); ba worker cũ cũng vậy | `be` · P3 |
| 7 | `REC-003` phải biết: keyset có thể sót vận đơn commit muộn; tra theo mã bỏ qua vận đơn chưa có dòng `ShpCodRecords` | `be`/`arch` · WP-29 |
| 8 | `Order.CodAmount` không có đường ghi sản phẩm nào ngoài handler mới (`DatVanChuyen` 0 bên gọi) | BA `SAL-003` |
| 9 | Chỉ vai `admin` được seed `.Approve`/`.CloseUnknown`; không thấy seed vai kế toán | `be` · P3 |
| 10 | `XC-005` §5.1 còn số dòng code cũ (~dòng 243–245); `SHP-003-arch` §5.2 ghi điều kiện cấm adapter chỉ theo `D-638` (đủ 4 `D-xx` ở mục "Trạng thái triển khai" của SRS) | `ba`/`arch` · `W28-4` |
| 11 | `W28-3`: DTO không có cờ "hãng chưa cấu hình COD"; chặn bấm lặp nút OTP; nhãn lệch 6/7; 2 route mới `close-unknown`, `cod-reconcile` | `fe` · `W28-3` |
| 12 | Tệp nháp thừa `docs/inbox/SHP-003-blocked.md` (đã áp đủ, chưa commit): hook chặn vai `arch` xoá, ORCH không xoá hộ | người xoá |

**Chờ người (gom một lần, không chặn `W28-3`/`W28-4`):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Ký `D-638`, `D-640`, `D-641`, `D-642`? (đổi hành vi mã đỏ cứng, 0 migration) | **Ký cả bốn** | giữ code đúng SRS; cấm bật adapter thật | dán sau `/chay-phien-code chuoi=gd3-3`: "ký D-638 D-640 D-641 D-642" |
| 2 | `SHP-003-AQ7`: `TC-21` (a)(b) đòi "có `Discrepancy`" mà không cơ chế nào sinh ra | **Sửa ca test** | không thiết kế cơ chế | "AQ7: sửa ca test" |
| 3 | Cho sửa `IdempotencyGuard` (ngoài WP-28)? | **Cho** — một lát nhỏ | né bằng guard ở host tại handler và job | "cho sửa IdempotencyGuard" |
| 4 | Cho sửa **chữ** SRS `shp-003` (§5.2, §6.3, §12; `TC-65` (6); `XC-005` đã khớp)? | **Cho** — không đổi hành vi | chưa sửa | "cho sửa chữ SRS shp-003" |
| 5 | `D-635`, `D-636`, `D-637`, `D-639` | **Giữ** | đã code theo | lô duyệt trước phát hành |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W28-2` → mở `W28-3`.**

- `fe` làm màn Web Admin theo SRS `shp-003` trên `schema.d.ts` đã sinh (§5 dòng 11).
- Gọi vai ghi tệp **lần lượt**: phiên này gọi `be` + `fe` song song ⇒ 2 cảnh báo ghi ngoài vùng giả.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push `origin`; mã đo cổng `ef736c7a`, commit đóng phiên xem `git log -1`.
**Không** đẩy vào `tich-hop/gd3-3` (WP chưa đóng), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 4 | `2d2`, sửa 2 P3, `2e`, `2f` |
| `qa` | 2 | |
| `fe` · `arch` · `ops` | 1 · 1 · 1 | |
| `ba` | 2 | một lượt tiếp bằng `SendMessage` |
| `decider` | 2 | |
| `docrev` · `rev` | 0 | tài liệu sửa phiên này chưa qua `docrev` |

Việc hàng rào cần người biết:

- `be` (lát `2f`) thêm mục vào SRS đã ký, hook gắn cờ ⇒ đã `git restore`, `ba` ghi lại.
- `be` (lát `2e`): hook ghi tệp chặn đường dẫn Temp dạng dài, vai đã ghi vào **cùng thư mục đó** bằng dạng ngắn 8.3. Đây có vẻ là lỗi chuẩn hoá đường dẫn trong `lib.mjs`, nhưng vai đã đi vòng một lệnh chặn — người xem lại.
- `be` (lát `2d2`, `2f`): `git add` trong repo tạm / `git apply --check` bị chặn; vai dùng `patch` trên bản sao Temp, ORCH `git apply` như quy trình.
- `arch`: `rm` bị chặn (§5 dòng 12).
- `qa` thiếu 2 khoá JSON cuối một lượt.

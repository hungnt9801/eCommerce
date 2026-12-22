# Handover N288 — chuỗi `gd3-3` / hàng `W28-2` — DỞ DANG: xong `W28-2b1` + `W28-2b2`, còn 4 lát

> Phiên `N288` · chuỗi `gd3-3` · hàng `W28-2` (loại `code`, F3 BE) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.

## 1. Đã xong — việc + số đo

**Lát `W28-2b1`** (commit `0e1fc819`, sản phẩm +404): cổng `ICodProviderClient` + factory (0 client đăng ký, `D-630`), `CodProviderGate`
(fail-closed `0101`, gồm `Cod.MaxCodAmount` trống theo SRS), `CodApprovalPolicy`, 3 khoá, 5 quyền `Cod.*`.

**Lát `W28-2b2`** (commit `fb96d1bc`, sản phẩm +1140/−6): `IShipmentCodAppService` 5 method + 5 route, `ShipmentCodAdjuster`
(yêu cầu/duyệt/từ chối), `openapi.v1.json` + `schema.d.ts`. Kéo từ `2c` về: kết cục hãng §5.2 (bước xin OTP, nhánh không OTP), đọc lại +
so-và-đặt §5.3, `CodAdjustmentConfirmedEto`. Trả nợ `D-635` (2) và ánh xạ `23505` của 3 unique `UX_ShpCodAdjustments*`.

`qa` tìm 2 lỗi trên đường tiền, **đã sửa trước khi commit**, mỗi lỗi có ca đỏ trước, xanh sau:
- client ngắt kết nối lúc đang gọi hãng ⇒ hãng đã nhận nhưng DB không ghi, yêu cầu kẹt `Requested` (4 ca);
- cùng `RequestKey` từng bị từ chối ⇒ phát lại trả sai (`0001` giả, hoặc `200` kèm dòng của payload khác) (2 ca).

**Tài liệu:** `SHP-003-arch.md` sửa chữ cho khớp code (5 điểm; `arch` thêm ghi chú cho lát `2c`/`2d`).

| Lệnh (ORCH đo, trừ dòng ghi rõ) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error · 8 warning (bằng mốc đầu phiên) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **5444/5444** (mốc đầu phiên 5273) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter` ShippingHub · `PostgreSqlSchemaTests` · `ShardBaoPhu` | 0 | **433/433**, 6 phút 41 |
| `pwsh -File tools/kiem-openapi-drift.ps1` | 0 | drift 0 |
| `apps/admin-web` `pnpm lint` · `typecheck` · `test` (**`fe` đo**) | 0 · 0 · 0 | 1 warning lint có sẵn · 362 ca |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` | 0 | XANH |
| `check-agent-artifact.ps1 -Kind decision` | 0 | DAT |
| `kiem-link-tai-lieu.ps1` · `check:mermaid` · `hooks.test.mjs` | 0 · 0 · 0 | 0 chết · 215 khối 0 lỗi · 49/49 |

**Negative control** (`tools/agents/negative-control.ps1`, trên mã đã commit) — `qa` dán vào testplan ở `W28-4`:

| Ngày | Id | Vị trí | Đột biến | Kết quả |
|---|---|---|---|---|
| 2026-12-23 | 2b1-NC-1 | `CodProviderGate.cs:46` | cờ OTP `null` coi là `false` | đỏ (`TC46_*`, 3 ca) → xanh |
| 2026-12-23 | 2b1-NC-2 | `CodApprovalPolicy.cs:27` | đổi về `0` không còn chờ duyệt | đỏ (`BR07_*`, 2 ca) → xanh |
| 2026-12-23 | 2b1-NC-3 | `CodProviderGate.cs:55` | đọc lại `null` lọt | đỏ (`TC44_*`) → xanh |
| 2026-12-23 | 2b2-NC-4 | `ShipmentCodAdjuster.cs:130` | bỏ tra phát lại trước guard | đỏ (`TC58_a_*`) → xanh |
| 2026-12-23 | 2b2-NC-5 | `ShipmentCodAdjuster.cs:171` | gọi hãng khi đang chờ duyệt | đỏ (13 ca) → xanh |
| 2026-12-23 | 2b2-NC-6 | `ShipmentCodLedgerRepository.cs:18` | bỏ so số cũ khi đặt `CodAmount` | đỏ (`TC50_E17_*`) → xanh |
| 2026-12-23 | 2b2-NC-7 | `ShipmentCodAdjuster.cs:127` | bỏ bọc `CancellationToken.None` | đỏ (`Client_ngat_ket_noi_*`, 2 ca) → xanh |

Một đột biến bỏ đi vì **tương đương** (không tính): thay provider token bằng `NullCancellationTokenProvider` — nó dùng chung phạm vi
ambient của ABP nên `Use` vẫn có tác dụng.

## 2. Chưa xong / cắt giữa

Cắt ở điểm xanh, không dở migration. `W28-2` còn **4 lát** theo [arch §6](../features/shipping/SHP-003-arch.md):
`W28-2c` (Verify OTP, 6 metric, route `verify`) → `2d` (đối soát, job, handler) → `2e` → `2f` (điều kiện: `2c` xong).

⚠️ **`pwsh -File tools/kiem-tat-ca.ps1` chưa chạy** (cả `N287` lẫn phiên này). Còn thiếu so với cổng: contrast, Storybook, i18n, ngân sách
bundle, `pnpm build`, test của chính các cổng. **G3 phải chạy trước khi `W28-2` `done`.**

## 3. Migration đã áp

Không có (schema của WP-28 đã xong ở `W28-2a`). Host khởi động đã ghi 5 quyền `Cod.*` vào `AbpPermissions` của DB dev; **chưa** chạy
`DbMigrator` nên `admin` chưa được cấp.

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-636` | `TẠM CHỐT (DEC)`, xem lại trước release | Đổi COD chỉ xét `Cod.Enabled`; tắt cờ hãng chỉ chặn tạo vận đơn mới |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 🔴 `2c`: `VerifyCodAdjustmentDto.Otp` phải `[DisableAuditing]`; `ShipmentCodProviderStep.cs:198`, `:211` phải che thông điệp lỗi hãng kèm `otp` (masker không tự che số 6 chữ số) | `be` + `qa` · `W28-2c` |
| 2 | `2c`/`2d` phải giữ 2 luật mới: phát lại tra theo dòng **trước** guard; sau khi giành khoá chạy với `CancellationToken.None` | `be` · `W28-2c`/`2d` |
| 3 | `Confirmed` khi thiếu dòng `ShpCodRecords` đang bỏ qua — `2d` phải nối lại (`D-629`, `TC-60` c) và bắt `23505` của `UX_ShpCodRecords*` | `be` · `W28-2d` |
| 4 | Dòng `Requested` còn lại do tiến trình chết hoặc `0309` lúc ghi kết quả chỉ được gỡ khi có job treo | `be` · `W28-2d` |
| 5 | SRS §9: `.CloseUnknown` mặc định cấp kế toán + admin tenant — chưa thấy chỗ seed vai | `be` · `W28-2d` |
| 6 | ⚠️ `SHP-001` tạo/huỷ vận đơn **có thể** cùng lỗi ngắt kết nối (`ShipmentSubmitPipeline.cs:120`, `ShipmentAppService.cs:368`) — đọc mã, **chưa đo**, ngoài phạm vi WP-28 | người quyết việc mở WP |
| 7 | Diff sản phẩm `2b2` +1140 dòng, vượt ~600 | `rev` · `W28-4` |
| 8 | `W28-3`: `ShipmentCodDto` không có cờ "hãng chưa cấu hình COD" (SRS §10 muốn ẩn form); nhãn `ShipmentDiscrepancyKind` 6/7 | `fe` · `W28-3` |
| 9 | Mục "Trạng thái triển khai" của SRS chưa cập nhật; `TC-58` (b) `Messaging:0002` chỉ đo bằng guard giả | `be`/`qa` · lát cuối |
| 10 | `D-636`: runbook ghi rõ hai công tắc; SRS §6.3 cần thêm một câu (xem câu 1 dưới) | `ops` · `W28-5` |
| 11 | Có sẵn từ trước: `CostEngineService` không dựng được `ICostFeedLookup` trên Host dev ([`handover-n190.md`](handover-n190.md)) | chủ nợ cũ |

**Chờ người (không chặn lát nào):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Cho sửa **chữ** SRS `shp-003` đã ký ở 2 chỗ, không ký lại: §5.2 thêm `ProviderRequestRef` vào cột xử lý; §6.3 thêm câu "`Cod.Enabled` độc lập với cờ hãng" (`D-636`)? | **Cho sửa** — không đổi hành vi | code theo §5.2 bảng cột và `D-636`; SRS giữ nguyên | dán sau `/chay-phien-code chuoi=gd3-3`: "cho sửa chữ §5.2 và §6.3" |
| 2 | `D-635` (giữ audit log, không thêm cột người từ chối) và `D-636` | **Giữ cả hai** | đã code theo | lô duyệt trước release |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W28-2` (xong `W28-2a`, `2b1`, `2b2`) → mở lại `W28-2`.**

- Làm `W28-2c`: `be` code, patch test nháp ở thư mục Temp, ORCH `git apply` rồi `qa` phản biện (hook cấm vai chạy `git apply`).
- Máy dev ít RAM: build/test tuần tự, ở tiền cảnh.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push lên `origin`; mã nguồn cuối `fb96d1bc`, commit đóng phiên xem `git log -1`.
**Không** đẩy vào `tich-hop/gd3-3` (hàng chưa xong), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` (Opus, `feature-pipeline` §5.5) | 2 + 2 lượt sửa | code + patch test nháp |
| `qa` | 2 | |
| `decider` · `fe` · `arch` | 1 · 1 · 1 | |
| `ba` · `docrev` · `rev` · `ops` | 0 | |

Cảnh báo hàng rào trong phiên: 0. `qa` lượt 2 báo không gọi `codegraph_explore` trước khi đọc mã. Hạn mức `/usage`: chưa đo.

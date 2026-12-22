# Handover N287 — chuỗi `gd3-3` / hàng `W28-2` — DỞ DANG: xong lát `W28-2a` (domain + migration COD), còn 6 lát

> Phiên `N287` · chuỗi `gd3-3` · hàng `W28-2` (loại `code`, F3 BE) · nhánh `feat/gd3-wp28-cod` · ngày 22–23/12/2026.
> Đầu phiên: người trả lời bằng [biên bản 22/12 WP-28](../bien-ban-duyet-gd3-3-wp28-2026-12-22.md) ⇒ `W28-n` và `W28-1` đã `done`.

## 1. Đã xong — việc + số đo

**Hàng của người / tài liệu**
- `W28-n` `done` theo biên bản (người ký NTH); `W28-1` `done` (probe exit 0 · docreview `DOC-OK` 0 P1 0 P2 · link PASS).
- 6 P3 của DOCREV N286 (#32, #33, #15, #16, #17, #6) đã sửa; ORCH đọc diff: chỉ sửa chữ, 0 đổi hành vi/BR/mã lỗi/ngưỡng/số tiền.

**Lát `W28-2a`** (commit `91377e1e`)
- 2 enum lưu DB, `ShipmentDiscrepancyKind` 6/7, 15 mã `0301`–`0315` + map Host, 7 Setting, máy trạng thái `CodAdjustmentStateMachine`,
  2 entity, cấu hình EF + 2 `DbSet`, migration `Added_ShippingHub_Cod`; `openapi.v1.json` + `schema.d.ts` thêm giá trị enum 6/7.

| Lệnh (ORCH đo, trừ dòng ghi rõ) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error · 8 warning (bằng mốc đầu phiên) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **5273/5273** (mốc đầu phiên 5198) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter` ShippingHub · `PostgreSqlSchemaTests` · `ShardBaoPhu` | 0 | **410/410**, 7 phút 52 |
| cả bộ `eCommerce.IntegrationTests` (**`qa` đo**, ORCH không đo lại) | 0 | 850/850, 24 phút 38 (mốc CI 829) |
| `pwsh -File tools/kiem-openapi-drift.ps1` | 0 | drift 0 |
| `apps/admin-web` `pnpm typecheck` · `pnpm test` (**`fe` đo**) | 0 · 0 | 362 ca |
| `pwsh -File tools/kiem-db.ps1` | 0 | 25/25 bất biến |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` | 0 | XANH |
| `check-feature-doc.ps1 -WP14` `shp-003` | 0 | 16/16 mục, 23/23 BR |
| `kiem-link-tai-lieu.ps1` · `check:mermaid` · `hooks.test.mjs` | 0 · 0 · 0 | 0 chết · 215 khối 0 lỗi · 49/49 |

**Negative control** (`tools/agents/negative-control.ps1`, trên mã đã commit; log đỏ không có `error CS`) — `qa` dán vào testplan ở `W28-4`:

| Ngày | Id | Vị trí | Đột biến | Kết quả |
|---|---|---|---|---|
| 2026-12-23 | NC-1 | `CodAdjustmentStateMachine.cs:51` | bỏ chặn cạnh máy trạng thái | đỏ (`BR13_*`, `TC18_*`) → khôi phục → xanh |
| 2026-12-23 | NC-2 | `ShipmentCodRecord.cs:68` | bỏ so khớp số tiền đối soát | đỏ (`TC63c_*`) → khôi phục → xanh |
| 2026-12-23 | NC-3 | migration `Added_ShippingHub_Cod.cs:148` | backfill bỏ trạng thái `Returned` | đỏ (`TC60d_*` + ca khớp `schema.sql`) → khôi phục → xanh |

## 2. Chưa xong / cắt giữa

Cắt ở điểm xanh, không dở migration. `W28-2` còn **6 lát** theo [arch §6](../features/shipping/SHP-003-arch.md):
`W28-2b1` (cổng hãng, 5 quyền, `CodApprovalPolicy`, khoá; 7 Setting đã khai ở 2a) → `2b2` → `2c` → `2d` → `2e` → `2f`.

⚠️ **`pwsh -File tools/kiem-tat-ca.ps1` chưa chạy trọn.** Chạy nền trên worktree sạch thì bị Claude Code dừng vì máy sắp hết RAM
(đang ở bước build, chưa tới bước kiểm nào). Không chạy lại trong phiên; worktree tạm đã dọn. Còn thiếu so với cổng: lint, contrast, Storybook,
i18n, ngân sách bundle, test của chính các cổng. Lát này không sửa mã nguồn FE (chỉ tệp sinh). **G3 của `W28-2` vẫn phải chạy trước khi `done`.**

Test để lại lát sau: `TC-60` (e) ⇒ `2d` · `TC-68` phần HTTP ⇒ khi có route · phần log/`Discrepancy` của `TC-06`, `TC-18` ⇒ `2c`/`2d`.

## 3. Migration đã áp

`20261222161346_Added_ShippingHub_Cod` — áp lên DB dev bằng `DbMigrator` (exit 0).
- `pg_dump` trước khi áp: `artifacts/pg-dump/N287-W28-2.dump`, 4 125 329 byte (`pg_restore -l`: 163 mục `TABLE DATA`).
- Sau khi áp: 4 unique index đều `NULLS NOT DISTINCT` · 10 CHECK `CK_ShpCod%` · backfill 0 dòng (`ShpShipments` dev có 0 dòng).
- Chỉ thêm (1 cột nullable, 2 bảng, index, CHECK). Đường lùi: arch §4.1.

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-635` | `TẠM CHỐT (DEC)`, xem lại trước release | Không thêm cột người **từ chối** đổi COD; truy qua audit log ABP, kèm điều kiện cho `W28-2b` |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 🔴 `VerifyCodAdjustmentDto.Otp` **phải** có `[DisableAuditing]`, nếu không OTP vào `AbpAuditLogActions.Parameters` (trái BR-004). Arch/SRS không nhắc. `TC-05` bản integration quét cả bảng này | `be` + `qa` · `W28-2c` |
| 2 | `D-635` (2): `RejectAdjustmentAsync` phải `virtual`, ghi `AuditLogInfo.Comments`, `CodReasonDto.Reason` `[DisableAuditing]` + 3 ca test | `be`/`qa` · `W28-2b` |
| 3 | 4 unique index `UX_ShpCod*` chưa có chỗ bắt `23505` theo tên (ghi ở `RangBuocChuaAnhXa.txt`) | `be` · `W28-2b`/`2d` |
| 4 | Diff sản phẩm lát này **812 dòng** (trừ migration), vượt ~600 | `rev` · `W28-4` |
| 5 | Vai `be` không ghi được `test/**` (`scopes.json`): lát sau giao `be` để patch nháp ở scratchpad rồi `qa` phản biện và áp. Lần này `qa` bắt được 2 ca không đỏ được | ORCH · mọi lát |
| 6 | SRS §5.2 (bản đã ký): danh sách "cột xử lý được đổi" thiếu `ProviderRequestRef`, code vẫn ghi cột này khi gửi OTP. **Không sửa** vì chữ ký chỉ cho phép 6 P3 | người (câu 1 dưới) |
| 7 | `TC-29`, `TC-49`, `TC-64` chạy trên `schema.sql` tĩnh; chỉ ca khớp `schema.sql` đỏ khi sửa CHECK/index trong migration | `qa` · testplan `W28-4` |
| 8 | Mục "Trạng thái triển khai" của SRS chưa cập nhật; header `sal-003` còn ghi "chưa duyệt người" (biên bản mới là nguồn) | `be`/`ba` · lát cuối `W28-2` |
| 9 | FE: khi có màn lệch/COD phải có nhãn cho `ShipmentDiscrepancyKind` 6/7 | `fe` · `W28-3` |

**Chờ người (không chặn lát nào):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Cho sửa chữ thêm một chỗ trong SRS `shp-003` đã ký (§5.2: thêm `ProviderRequestRef` vào danh sách cột xử lý), không cần ký lại? | **Cho sửa** — cột đã có trong bảng §5.2, không đổi hành vi | code theo bảng cột §5.2; SRS giữ nguyên | dán sau `/chay-phien-code chuoi=gd3-3`: "cho sửa chữ §5.2" |
| 2 | `D-635`: giữ audit log, hay thêm `RejectedBy`/`RejectedAtUtc`? | **Giữ**, xem lại theo lô trước release (thêm cột sau là expand-only) | migration đã áp không có cột này | lô duyệt |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W28-2` (xong `W28-2a`) → mở lại `W28-2`.**

- Làm `W28-2b1` rồi `W28-2b2`: `be` code, `qa` nhận patch test (nợ #5).
- Máy dev còn ít RAM: chạy build/test tuần tự, ở tiền cảnh; đóng bớt trình duyệt trước khi chạy `kiem-tat-ca.ps1`.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push lên `origin`; mã nguồn cuối `91377e1e`, commit đóng phiên xem `git log -1`.
**Không** đẩy vào `tich-hop/gd3-3` (hàng chưa xong), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `ba` · `arch` | 1 · 1 | 6 P3 sửa chữ |
| `be` (Opus, `feature-pipeline` §5.5) | 1 | code + patch test nháp |
| `qa` · `fe` · `decider` | 1 · 1 · 1 | |
| `docrev` · `rev` · `ops` | 0 | |

Ghi ngoài vùng: 0. Một cảnh báo "`qa` thiếu khối JSON": hook chạy lúc `qa` đang chờ test nền; báo cáo cuối có đủ khối JSON. Hạn mức `/usage`: chưa đo.

# Handover N338 — chuỗi `gd3-3` / hàng `W33-2` — lát `9c` (tuổi tồn) có code, **chưa đóng** vì chậm

> Phiên `N338` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 01/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`aae92bc3`): build 0 error 7 warning · unit 7235/7235 · hook test 49/49 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0.

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau code và ca) | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests --no-build` | **7295/7295** (+60) |
| `dotnet test test/eCommerce.IntegrationTests` (lọc `ReportingCongKyChot`, `qa` chạy) | 262/262, 0 skip, 21,2 phút (+21 ca) |
| `dotnet test test/eCommerce.IntegrationTests` (**cả bộ**, ORCH chạy) | **1459/1459**, 0 skip, 37 phút 23 giây (+21 ca) |
| `tools/kiem-openapi-drift.ps1` (sau khi sinh lại) | 0 lệch, 147 path (trước 146) |
| `pnpm typecheck` · `pnpm lint` · `pnpm test` (`apps/admin-web`) | exit 0 · 0 error, 22 warning · 605/605 |
| `check:mermaid` | 215 khối, 0 lỗi |
| `tools/agents/negative-control.ps1`, lô `NC-395`…`NC-419` (ORCH chạy) | **25/25** đỏ rồi xanh, 45 phút, `modules`/`src` sạch sau lô |
| `check-agent-artifact.ps1`: `decision` (`D-762`, `D-763`) · `testplan` · `docreview` | đạt cả bốn |
| `pnpm build` · `tools/kiem-tat-ca.ps1` | **không chạy** |

- **Code lát `9c`** (`c4ba083f`): `GET /api/v1/reports/inventory-turnover/aging`, hàm thuần `TinhTuoiTon`, 0 migration, 0 mã lỗi mới, 0 gói mới. Mã trong `modules` và `src`: 325 dòng thêm.
- Ca: `910d5df9`. Bằng chứng đối chứng âm: `047fb230`. Số đo tốc độ: `271b4626` ([testplan](../tests/REP-003-testplan.md) §31).
- Tài liệu: `rep-003` v0.29, [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.26. [Docreview](../reviews/REP-003-docreview.md) vòng 12 (chỉ phần tuổi tồn): `DOC-OK`, 0 P1, 2 P2 (đã thêm ca), 6 P3.

## 2. Chưa xong / cắt giữa

- **Lát `9c` CHƯA đóng.** `GET aging` không lọc ở 50.000 cặp × 365 ngày, bảng chỉ có tenant trống: **29,5–35,3 s** (9/10 lượt từ 30 s trở lên), ngưỡng đóng lát 30 s. Hai tenant: lạnh 35,9 s, ấm 13,9 s. 181 ngày: 2,4–3,4 s (chỉ tenant trống).
- Nguyên nhân (`EXPLAIN`, testplan §31.3): câu đọc thứ ba chạy 25 lô, mỗi lô quét cả bảng khoảng 1,06 s.
- Hướng đã chốt tạm `D-763`: gộp hai câu đọc lịch sử thành một `GROUP BY`, bỏ vòng lô 2000 SKU. **Chưa code.** `arch` và `ba` đã sửa tài liệu theo hướng này.
- `W33-2` còn lại theo thứ tự: đóng `9c` → `10` → `8c`.
- Ca còn nợ của lát `7b` ([testplan](../tests/REP-003-testplan.md) §24.5): `TC-58` (iii), `TC-50` (i), `TC-47`, `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv) phần kênh. Phải trả trước khi đóng `W33-2`.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có. Không chạm DB dev (đo tốc độ trên container tạm).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-762` | TẠM CHỐT (DEC) | Hợp đồng `GET aging`: đầu vào `Ngay`/`WarehouseId`/`Sku`, chỉ trả tổng sáu nhóm, hai cờ, lịch sử dừng ở ngày thiếu ảnh |
| `D-763` | TẠM CHỐT (DEC) | Gộp câu đọc lịch sử để hết 25 lần quét; tiêu chí đo lại Đ1–Đ3 (`REP-003-arch` §11) |

Cả hai đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `REP-003-AQ13`: màn tuổi tồn không lọc phải dưới mấy giây? Ngưỡng 1 s không đạt ở 181 ngày, `D-763` không đưa về được | **Mức riêng cho màn này, ví dụ 5 s.** Phương án kia: giữ 1 s, thêm index một phần (cần migration, chưa đo) | vẫn đóng `9c` theo `D-763`; chặn release |
| 2 | `D-756`: giữ ngưỡng 30 s của chốt kỳ hay nới? | **Nới lên 120 s** và bỏ `8c`. Không trả lời thì 30 s vẫn hiệu lực và `8c` được làm | làm `9c` |
| 3 | `D-762`, `D-763`, `D-760`, `D-761`, `D-757`…`D-759`, `D-754`, `D-755`, `D-752`, `D-753`, `D-740`…`D-751` | **Chấp nhận** | đã code, trừ `D-763` |
| 4 | Ký các dòng chờ ký ở `rep-003` §15.4 (gồm #18) | **Ký** sau khi `docrev` đã qua | chặn merge `main`, không chặn code trên nhánh |
| 5 | Lọc báo cáo tồn theo danh mục (`REP-003-Q35`) | **Hoãn** khỏi `WP-33` | đã làm không có bộ lọc |
| 6 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? | **Cho xoá**, sau `pg_dump` | chưa đụng |
| 7 | Hook `guard-write-scope` chặn ghi thư mục tạm | **Sửa** (chỉ người sửa `.claude/**`) | `qa` dùng vùng `tools/probe-*.ps1` rồi xoá |
| 8 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`) | **Đưa ra** | không chặn |
| 9 | `D-745` (7) cần máy đo giống production | Cấp **trước** release | đo trên máy dev |
| 10 | `pnpm build` cục bộ đỏ vì Windows không cho tạo symlink | **Bật Developer Mode** | `typecheck` xanh |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Một lượt `GET aging` 54,5 s chưa giải thích được (SQL chỉ 8,1 s) | `qa` · nằm trong tiêu chí Đ3 khi đo lại |
| 2 | `ReportInventoryDailyWorker.cs:344-348` chỉ xếp theo `BusinessDate`, tenant trống có thể quét cả bảng (`arch` suy ra, chưa chạy worker) | `arch` · trước khi đóng `W33-2` |
| 3 | Màn tuổi tồn để "—" không lý do khi ảnh hôm qua chưa ghi xong (docreview vòng 12 #8) | `ba`, `fe` · F2b |
| 4 | Phần sửa theo `D-763` ở `rep-003` v0.29, `REP-003-arch` v0.26 chưa qua `docrev`; cùng nợ `docrev` của các bản trước | `docrev` · trước khi trình ký |
| 5 | Chưa chạy `DbMigrator` trên DB dev nên role `admin` chưa có quyền mới của lát `9a` | `be` · trước khi thử `F1` |
| 6 | `kiem-tat-ca.ps1` chưa chạy, `pnpm build` chưa xanh | `ORCH` · trước khi đóng `W33-2` |
| 7 | `IsIntraday = false` và `LatestRunStatus` bỏ qua lượt đối chiếu chưa có ca riêng (màn kênh) | `qa` · trước khi đóng `W33-2` |
| 8 | Nợ 7, 8, 9, 10 của [handover N337](handover-n337.md) §5, chưa đụng. Nợ 5 (integration 1 giờ 5 phút) không lặp lại: lần này 37 phút | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Đóng `9c`: `be` gộp câu trong `TongTuoiTonAsync` theo `REP-003-arch` §6.4 bước 2 (một tệp) → `qa` thêm TC-56 (xi), (xii) và làm lại `NC-397`…`NC-406`, `NC-414`, `NC-415` → đo lại Đ1–Đ3 (§11). Sau đó `10`.
- Bộ chạy cắt phiên ở 6 giờ, mà đo tốc độ mất hơn một giờ và cả bộ integration 37 phút (`N337` đo 1 giờ 5 phút): chạy tách rời sớm, và không đo tốc độ khi integration đang chạy.
- Đổi DTO thì sinh `packages/api-client` bằng vai `fe`; `be` không có quyền ghi ở đó.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt gọi (kể cả gọi tiếp) | Ghi chú |
|---|---|---|
| `decider` | 4 | `D-762`, `D-763` |
| `ba` | 5 | `rep-003` v0.28, v0.29 |
| `arch` | 2 | v0.25, v0.26 |
| `docrev` | 1 | vòng 12 |
| `be` | 1 | code `9c` |
| `fe` | 1 | sinh lại `packages/api-client` |
| `qa` | 3 | ca, script đối chứng âm, đo tốc độ |

Cảnh báo: 1 lần ghi ngoài vùng (`be` sinh hai tệp `packages/api-client` theo đúng lời tôi giao; đã `git restore` rồi giao `fe` sinh lại) và 1 lần thiếu khối JSON (`ba`, câu trả lời một dòng). Hạn mức `/usage`: chưa đo.

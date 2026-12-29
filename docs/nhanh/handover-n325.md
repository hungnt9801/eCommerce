# Handover N325 — chuỗi `gd3-3` / hàng `W33-2` — xong lát `2`, `3`

> Phiên `N325` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 29/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: build 0 error 7 warning · unit 6578/6578 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo trên mã lát `3`, commit `c5725934`) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error (bước 2 của cổng); 7 warning (`qa` đo) |
| `dotnet test test/eCommerce.Tests` | 6637/6637 |
| `test/eCommerce.IntegrationTests` (bước 4 của cổng, ba shard) | 1317/1317, 0 skip |
| `pwsh -File tools/kiem-tat-ca.ps1` | **exit 1**: dừng đỏ ở bước 14 `kiem-db` 24/25 (nợ cũ, §5); bước 1–13 đạt |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (bước 15, chạy riêng) | 84/86, bằng `N324`; phiên này không đổi `tools/` |

- **Lát `2`** (`e7de949e`): migration `Wp33_BaoCao_TonKho_Kenh` (bốn bảng, bốn index bảng nguồn), enum phép chiếu, công tắc `Reporting:BaoCaoTonKhoKenh`. Mã sản phẩm +507 dòng (trừ migration), test +896 (trừ `schema.sql`). Cả bộ integration lúc đó: 1313/1313 (35 phút).
- OpenAPI sinh lại: chỉ `RepProjection` thêm 2, 3, 4 và `RepMismatchKind` thêm 5, 6; `pnpm typecheck` exit 0.
- **Lát `3`** (`c5725934`): `StockMovementEffect`, `IStockLedgerReportReader` của `Inventory`. Mã sản phẩm +231, test +504.
- Tài liệu (`11788ef3`): `REP-003-arch` v0.5, `rep-003` v0.14 (thêm mục "Trạng thái triển khai"), `rep-001` v0.12. `docrev` vòng 10 `DOC-OK` (0 P1, 1 P2); `arch` đã sửa P2 và sáu chỗ cho lát sau, `docrev` **chưa** kiểm lại đợt sửa đó.
- **Đối chứng âm ORCH chạy trên mã đã commit, cả bốn đỏ bằng `[FAIL]` rồi xanh** (log `artifacts/negative-control/`):

| Mã | Đột biến |
|---|---|
| `NC-6` | bỏ kiểm công tắc/bộ ghi ở `resume` |
| `NC-7` | `VongQuay` không bị chặn rebuild tới hôm nay |
| `NC-L3a` | cận trên câu phát sinh `<` thành `<=` |
| `NC-L3b` | `DamagedOut` không trừ `OnHand` |

`qa` còn chạy `NC-1`…`NC-16` trên bản sao tạm ([`REP-003-testplan`](../tests/REP-003-testplan.md); hiện phủ 9/14 `BR`, chưa phải G4).

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`, `1b`, `2`, `3`; còn `4a`, `4b`, `5`, `6`, `7a`, `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- Dừng sau `3` để giữ ngữ cảnh: `4a` là lát lớn (khoảng 600 dòng) và chạm làn ghi số.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

`20261229120019_Wp33_BaoCao_TonKho_Kenh`, áp lên DB dev bằng `DbMigrator` (exit 0). Sao lưu trước khi áp: `artifacts/pg-dump/N325-W33-2.dump`, 4.308.271 byte, `pg_restore -l` đọc được.
Đính chính `handover-n324` §3: tệp `N324-W33-2.dump` cỡ 4.307.897 byte, không phải 197.121.

## 4. Quyết định mới

| Loại | Dòng | Nội dung |
|---|---|---|
| `TẠM CHỐT (DEC)` | `D-738` | công tắc tắt: lượt rebuild `REP-003` còn `Queued` thì kết thúc bằng `0013`, không giữ; làm ở lát `4a` |
| `TẠM CHỐT (DEC)` | `D-739` | `HieuSuatKenh` có `ToDate` sau hôm nay ⇒ `0002`; làm ở lát `7a` |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | Cho xoá hai khách thử `e2e_loy_*` (xoá mềm 23/12) trên DB dev? Chúng làm `kiem-db` đỏ nên cổng cục bộ không lên được exit 0 (nợ từ `N315`) | **Cho xoá** hai dòng đó, sau khi `pg_dump` | chạy riêng bước 15 |
| 2 | `D-712` (không chốt kỳ chưa kết thúc) còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |

Các câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md).

### Cho `decider` (không chặn lát `4a`)

`REP-003-AQ7`: nhánh `D-738` hết hạn chờ khoá 3205 có cộng `lock_skipped_total{module=reporting}` không? `arch` khuyến nghị **có**, làm ở lát `4b` cùng `D-737`.

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Bộ ghi `REP-003` phải tự gọi `GiuOAsync` (khoá ô 3204, cổng `0011`): khung không làm, hiện chưa chỗ nào gọi (`REP-003-arch` §4.4) | `be` · lát `4a`, `7a`, `8` |
| 2 | `REP-003-arch` §3.2 chưa ghi tên metric của `D-737` | `arch` · trước code lát `4b` |
| 3 | TC-48 (v)(vi) và ca 3205 bận phải chạy lại trên làn thật; làn gọi `DonCuaLanAsync` trước pha 1 | `be`, `qa` · lát `4b`, `7b` |
| 4 | Worker rebuild bỏ lượt vì khoá Redis bận chỉ log, không metric; `lock_timeout_total{module=reporting}` chưa phát | `arch` giao lát · `W33-2` |
| 5 | Chưa có ca worker đọc lại dòng lượt dưới khoá Redis; log lỗi pha 2 in mốc ngày ở chỗ "Done/Total" | `qa` · `W33-4`; `be` · lát `4b` |
| 6 | Đổi `MucLog(durationMs)` thành `Information` thì không ca nào đỏ (testplan §6.4) | `qa` · lát `5` (đo thời gian) |
| 7 | P3 còn lại của `docrev` vòng 10 (#2, #5, #9, #10); `Q23` ở `rep-003` §15.1 còn `Open` dù `D-734` đã trả lời; hàng lát `3` trong SRS còn ghi "chưa commit" (nay là `c5725934`) | `ba` · lần sửa SRS kế |
| 8 | NFR-013 chưa đo (`D-732`) | `be`, `qa` · lát `5` |
| 9 | Nợ cổng cục bộ: `Y1`, ca tiêm khối `ngan-sach-bundle-baseline.ps1` | người · khi cần cổng cục bộ xanh |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát kế: `4a` (tính tồn ngày + `D-738` + TC-46 (i)); `2` và `3` đã đủ. Lát `6` (cổng Sales, ChannelHub, thuế) độc lập.
- Cả bộ integration cục bộ mất khoảng 35 phút khi chạy một mạch, khoảng 18 phút qua ba shard của cổng.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 3 | một lượt gọi lại để sửa một hàng SRS; test để bản nháp ngoài repo |
| `qa` | 2 | áp và sửa bản nháp của cả hai lát |
| `arch` | 2 | |
| `ba`, `docrev`, `fe`, `decider` | 1 mỗi vai | |

11 lượt: 0 ghi ngoài vùng, 0 lần chặn dừng. Hạn mức `/usage`: chưa đo.

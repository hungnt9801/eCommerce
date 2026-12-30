# Handover N328 — chuỗi `gd3-3` / hàng `W33-2` — xong nợ log và lát `5a`

> Phiên `N328` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 30/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: build 0 error 7 warning · unit 6712/6712 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo cuối phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 6761/6761 (trước phiên 6712) |
| `dotnet test test/eCommerce.IntegrationTests` (lọc Reporting, Wp26, Wp32, Wp33, Wp08, InventoryStockLedgerReport; vai `qa` chạy) | 221/221 |
| `pwsh -File tools/kiem-tat-ca.ps1` | **exit 1**, chỉ ở bước 14: `kiem-db` 24/25 (hai khách thử trong `CusCustomers`, nợ cũ §5). Bước 12 (ngân sách bundle) **bỏ qua đo** vì `EPERM` trên Windows (`D-335`); các bước còn lại xanh: integration 1337/1337, 0 skip (ba shard); FE 605 ca, lint 0 error; mermaid 215 khối 0 lỗi |
| `pwsh -File tools/agents/check-feature-doc.ps1 …rep-003… -WP14` | đạt, 16/16 mục, 14/14 `BR` có test |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan` (kèm `-Srs`) · `-Kind decision` | đạt · đạt |

- **Nợ log của lát `4b` đã trả** (`17cdfd20`, test `9c4175f2`): scope `CorrelationId`, `JobName` ở làn L1 và `ReportRebuildWorker`; `LockKey` ở bảy chỗ; hết hạn khoá pha 2 thì lượt L1/L2 log `Warning`, rebuild log `Error`. Đối chứng âm `NC-47`…`NC-57`.
- **Lát `5a`** (`803c6660`, test `6e95f05b`): tách `DoiChieuBaoCaoService`, bộ so `TonKhoNgay` (số lượng, số dòng, giá trị tồn), trần 200 dòng mỗi lượt, `TonKhoNgay` vào cổng chốt kỳ, log "Chốt kỳ xong" tách bốn phần, `D-741`. 0 migration.
- **Đối chứng âm `5a`:** `qa` chạy `NC-58`…`NC-83` bằng driver riêng trên bản chép, vì `negative-control.ps1` từ chối tệp chưa commit. Sau commit, ORCH chạy bằng đúng script `NC-84` (đảo điều kiện công tắc `D-741`) và `NC-85` (trần 200 thành 201): cả hai đỏ bằng `[FAIL]`, 0 `error CS`, rồi xanh. Bằng chứng còn lại ở [`REP-003-testplan`](../tests/REP-003-testplan.md) §9, §10; hai dòng `NC-84`, `NC-85` chỉ ghi ở đây.
- **Tài liệu:** [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.18, [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.10. **v0.16…v0.18 chưa qua `docrev`.**

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`, `1b`, `2`, `3`, `4a`, `4b`, `5a`; còn `5b`, `6`, `7a`, `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- Dừng sau `5a` vì phiên đã dài (riêng lượt `qa` của `5a` gần 1 giờ 50 phút).
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Mã | Chốt | Loại |
|---|---|---|
| [`D-741`](decisions.md) | Công tắc `Reporting:BaoCaoTonKhoKenh` tắt thì đối chiếu tay chỉ định phép chiếu `REP-003` bị từ chối `0013` | **TẠM CHỐT (DEC)**, duyệt trước release |
| `REP-003-Q26` | Hết hạn khoá pha 2: L1/L2 log `Warning`, rebuild log `Error`, đều kèm `LockKey` | `TIEN_LE` (`D-579`) |
| `REP-003-Q27` | Hết hạn khoá pha 3: giữ `Error` mọi loại lượt, thêm `LockKey` | `TIEN_LE` (`D-732`) |
| `REP-003-Q28` | Trần 200 dòng lệch mới tính theo lượt đối chiếu | `TIEN_LE` (`D-732`) |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-741`: công tắc tắt thì từ chối đối chiếu tay ba báo cáo mới? | **Chấp nhận** (trước release) | đã code, có ca test |
| 2 | `D-740`: job đêm chạy quá 05:00 khi đã bắt đầu trong khung? Giá: DB chịu tải ban ngày, chốt kỳ có thể nhận `409`, tenant đó đêm ấy không có đối chiếu | **Chấp nhận** (trước release) | `4b` đã code theo `D-740` |
| 3 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` đỏ (nợ từ `N315`) | **Cho xoá**, sau khi `pg_dump` | các bước khác của cổng vẫn đo đủ |
| 4 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |

Các câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md).

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Từ `5a`, tenant đã có sổ cái mà chưa rebuild `TonKhoNgay` thì **không chốt được kỳ** (`0014`). Đúng thiết kế (arch §7.3), nhưng runbook cần bước rebuild | `ops`, `ba` · trước release |
| 2 | Đối chiếu tay khoảng dài (tới 366 ngày) gọi giá vốn một lần tới 732.000 mục; adapter không giới hạn, arch chỉ tính khoảng 31 ngày | `arch`, `be` · lát `5b` |
| 3 | NFR-013 chưa đo; NFR-002 sát ngưỡng (281,8 s / 300 s, đo ở `4a`) | `be` · lát `5b` |
| 4 | TC-47 (ii) chưa chạy trên PostgreSQL thật; chưa có ca hai lượt đối chiếu đua nhau trên dòng lệch `TonKhoNgay` | `qa` · `W33-4` |
| 5 | Lát `4b` thiếu ca hai tiến trình + Redis thật, hết hạn khoá PostgreSQL thật, `DoWorkAsync` trên Host, lượt xong đúng 05:00:00 | `qa` · `W33-4` |
| 6 | Host chưa bật JSON console và `IncludeScopes` nên scope log mới thêm chưa in ra; `XC-005` §15.2 F1 ghi đã xong là sai | `ops`, `ba` · trước release |
| 7 | Worker module khác chưa mở scope log | `be` · trước release |
| 8 | `RepRunLogs.CorrelationId` `null`, SRS cho hiện trên màn vận hành (chưa kiểm lại sau khi làn mở `ICorrelationIdProvider.Change`) | `decider` · trước lát `9a` |
| 9 | SRS `rep-003` §8.2 #3 thiếu vế "chưa xong ngày nào ⇒ `Failed`" | `ba` · lần sửa SRS kế |
| 10 | Làn L2: log `Information` cho sự kiện thuộc ảnh chốt có thể lặp mỗi 5 phút | `arch` · lát `7b` |
| 11 | Bộ ghi `HieuSuatKenh` và `VongQuay` phải tự gọi `GiuOAsync` | `be` · lát `7a`, `8` |
| 12 | Nợ cổng cục bộ: `Y1`, ca tiêm khối `ngan-sach-bundle-baseline.ps1` | người · khi cần cổng cục bộ xanh |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát kế: `5b` (đối chiếu đêm L3 và số đo NFR-013, NFR-002). Lát `6` (cổng đọc Sales, ChannelHub, thuế) độc lập với `5b`.
- Cổng `kiem-tat-ca.ps1` phải chạy tách rời.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt (kể cả gọi tiếp) | Ghi chú |
|---|---|---|
| `decider` | 3 | |
| `ba` | 4 | |
| `arch` | 2 | |
| `be` | 4 | một cảnh báo "ghi ngoài vùng" dòng 11 `rep-003`: dương tính giả, dòng đó do `ba` sửa trong lúc lượt `be` còn mở; không khôi phục |
| `qa` | 2 | tự báo: tạo `.qa-sua.py` ở gốc repo rồi xoá (ngoài vùng ghi); lượt `5a` dò code chủ yếu bằng Read/grep, không hỏi đồ thị trước |

Hạn mức `/usage`: chưa đo.

# Handover N327 — chuỗi `gd3-3` / hàng `W33-2` — xong lát `4b`

> Phiên `N327` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 30/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: build 0 error 7 warning · unit 6668/6668 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo cuối phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 6712/6712 (trước phiên 6668) |
| `pwsh -File tools/kiem-tat-ca.ps1` | **exit 1** ở bước 14. Bước 1–13 không đỏ, riêng bước 12 (ngân sách bundle) **bỏ qua đo** vì `EPERM` trên Windows (`D-335`); integration 1330/1330, 0 skip (ba shard); mermaid 215 khối 0 lỗi. Bước 14: `kiem-db` 24/25 (nợ cũ, §5) |
| `pwsh -File tools/agents/check-feature-doc.ps1 …rep-003… -WP14` | đạt, 16/16 mục, 14/14 `BR` có test |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision` | đạt |

Cổng cục bộ **chưa** xanh, chỉ vì bước 14. Ca `TC51_p95` đỏ ở `N326` lần này xanh.

- **Lát `4b` làn L1** (`b75b3bd2`): `ReportInventoryDailyWorker` (khung 01:00–05:00, `D-740`), mốc `RptLaneMarks`, gauge, khung chèn dòng lượt trong pha 1, `lock_skipped_total` / `lock_timeout_total`. 0 migration. Mã sản phẩm 519 dòng, test 1263 dòng: vượt ước lượng 600.
- **Test** (`e17230b0`, `b3c7075a`): 44 ca unit, 4 ca integration. Đối chứng âm `NC-25`…`NC-46` đỏ bằng `[FAIL]` rồi xanh; trong đó ORCH chạy `NC-44` (xét "đêm nay đã xong" bằng `LastSuccessAtUtc`), `NC-45` (cửa sổ đọc lại cố định), `NC-46` (lượt `MotPhan` vẫn tiến mốc). Bằng chứng ở [`REP-003-testplan`](../tests/REP-003-testplan.md); phủ 12/14 `BR` (thiếu 007, 011), chưa phải G4.
- **Tài liệu:** [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.8 (`a7ad06cb`, chốt `docrev` vòng 11 #3–#7); [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.16 (`c606eac3`). **v0.16 chưa qua `docrev`.**

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`, `1b`, `2`, `3`, `4a`, `4b`; còn `5`, `6`, `7a`, `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- Dừng sau `4b` vì phiên đã dài, lát kế cỡ 550–700 dòng.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Không thêm dòng `D-xx`. `decider` trả `TIEN_LE` hai câu:

| Câu | Chốt | Việc theo sau |
|---|---|---|
| Log làn L1 thiếu `CorrelationId`, `JobName`, `LockKey` (`D-666`, `XC-005`) | Sửa **code**, không hạ SRS | Đầu lát `5`, commit riêng: mở scope + `ICorrelationIdProvider.Change` ở `ReportInventoryDailyWorker` và `ReportRebuildWorker`; thêm `LockKey` vào năm log bỏ nhịp. Vị trí ghi ở `rep-003` "Trạng thái triển khai" |
| Dòng `Information` đầu mỗi nhịp có trái `BR-REP-003-014`? | Không; chữ BR chép thiếu "vòng lặp" | `ba` đã sửa ở v0.16; rà lại trước release |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-740`: chấp nhận job đêm chạy quá 05:00 khi đã bắt đầu trong khung? Cái giá: DB chịu tải ban ngày, chốt kỳ có thể nhận `409`, và **tenant đó đêm ấy không có đối chiếu** (đêm sau so bù ngày ghi trong 24 giờ). Câu "cái giá" ở SRS §15.4 đã thêm vế cuối trong phiên này | **Chấp nhận** (phải duyệt trước release) | `4b` đã code theo `D-740` |
| 2 | Cho xoá hai khách thử `e2e_loy_*` (xoá mềm) trên DB dev? Chúng làm `kiem-db` đỏ (nợ từ `N315`) | **Cho xoá**, sau khi `pg_dump` | các bước khác của cổng vẫn đo đủ |
| 3 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |

Các câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md).

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `REP-003-Q26`: hết hạn khoá ở pha 2 đang log `Error` không có `LockKey`, §13 viết `Warning` kèm `LockKey`. `ba` khuyến nghị giữ `Error`, thêm `LockKey` | `decider` · đầu lát `5`, làm cùng đợt sửa log |
| 2 | Host chưa bật JSON console và `IncludeScopes`, nên scope log không in ra; `XC-005` §15.2 F1 ghi đã xong là sai | `ops`, `ba` · trước release |
| 3 | Worker module khác chưa mở scope log | `be` · trước release |
| 4 | `RepRunLogs.CorrelationId` luôn `null`, SRS cho hiện trên màn vận hành | `decider` · trước lát `9a` |
| 5 | Lát `4b` chưa có: ca hai tiến trình + Redis thật cho khoá làn; hết hạn khoá PostgreSQL thật; `DoWorkAsync` trên Host; lượt xong đúng 05:00:00 (testplan §8.5) | `qa` · `W33-4` |
| 6 | NFR-002 sát ngưỡng (281,8 s / 300 s, đo ở `4a`), làn L1 dùng cùng cách ghi, chưa đo cả lượt | `be` · đo lại ở lát `5` |
| 7 | NFR-013 chưa đo (`D-732`); đổi `MucLog(durationMs)` chưa có ca | `be`, `qa` · lát `5` |
| 8 | Làn L2: log `Information` cho sự kiện thuộc ảnh chốt có thể lặp mỗi 5 phút, xem lại theo `BR-014` mới | `arch` · lát `7b` |
| 9 | `REP-003-arch` §5.1 R9 dẫn sai số dòng `ReportRebuildWorker` | `arch` · lần sửa arch kế |
| 10 | Bộ ghi `HieuSuatKenh` và `VongQuay` phải tự gọi `GiuOAsync` | `be` · lát `7a`, `8` |
| 11 | Nợ cổng cục bộ: `Y1`, ca tiêm khối `ngan-sach-bundle-baseline.ps1` (phiên này không chạy `test-cong-kiem.ps1` đầy đủ) | người · khi cần cổng cục bộ xanh |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Đầu phiên: `decider` chốt `REP-003-Q26`, `be` sửa log theo §4 (commit riêng), `qa` thêm hai ca đỏ-khi-vi-phạm về scope và `LockKey`.
- Lát kế: `5` (đối chiếu; cắt ở dấu "/" của `REP-003-arch` §9.1 nếu lớn). Lát `6` (cổng Sales, ChannelHub, thuế) độc lập.
- Cổng `kiem-tat-ca.ps1` chạy tách rời mất khoảng 25 phút.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `arch` | 1 | |
| `be` | 1 | test để bản nháp ở `%TEMP%` |
| `qa` | 1 | chép bản nháp bằng Write (hook chặn `git apply`); không gọi đồ thị trước `Grep` |
| `decider` | 1 | cảnh báo định dạng: trả mảng JSON, hook không thấy khoá `agent`/`outcome`/`choice` |
| `ba` | 1 | |

5 lượt: 0 ghi ngoài vùng. Hạn mức `/usage`: chưa đo.

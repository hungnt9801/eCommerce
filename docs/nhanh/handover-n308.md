# Handover N308 — chuỗi `gd3-3` / hàng `W30-4` — đo lại và đóng hàng

> Phiên `N308` · WP-30 (`SAL-006`) · nhánh `feat/gd3-wp30-rma` · ngày 26/12/2026. Mã đo: `39be444f`.
> Phiên [`N307`](handover-n307.md) bị bộ chạy dừng ở trần 6 giờ (08:24) sau khi viết handover, trước khi đóng hàng và commit handover.
> `N308` không sửa mã, không gọi vai: đo lại, đóng hàng, commit hai handover.

## 1. Đã xong — việc + số đo

| Lệnh | Kết quả |
|---|---|
| `pwsh -File tools/kiem-tat-ca.ps1` (cục bộ, Windows) | **exit 1** ở bước 14 `kiem-db` (24/25, §5 #1). Bước 1–13 đạt: build 0 error 7 warning (bằng baseline `N307`), unit 6186/6186, integration 1143/1143 (3/3 shard), Vitest 579/579. Bước 15 không chạy |
| `gh run view 51872943751` — `kiem-tat-ca.ps1 -DayDu` trên CI Linux, SHA `39be444f` | 3/3 job xanh · unit 6186 · integration 1143/1143 · bất biến DB 25/25 · test cổng 91/91 · so ảnh 94 passed |
| `check-agent-artifact.ps1 -Kind testplan -Srs <SRS SAL-006>` (G4) | exit 0, 23/23 `BR-` |
| `check-agent-artifact.ps1 -Kind review` (G5) | exit 0, `VERDICT: PASS`, P1 = 0 |
| `check-agent-artifact.ps1 -Kind decision` | exit 0 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | exit 0 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |

G3 lấy từ CI (cổng đầy đủ, DB sạch, đúng SHA). `TC51_p95` đỏ ở `N307` thì lần này đạt khi chạy cả bộ.

Việc của `F4`–`F5` (testplan, E2E phiếu trả, review 3 lát + vòng 2, 3 P2 đã sửa): xem [`handover-n307.md`](handover-n307.md) §1.

## 2. Chưa xong / cắt giữa

Hàng `W30-4` không còn việc dở. Không tệp sửa dở, không stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Không có trong `N308`. `D-681`, `D-682` (`TẠM CHỐT (DEC)`) thuộc `N307`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | DB dev: `kiem-db` ①c đỏ do 2 khách `e2e_loy_45c051be*` xoá mềm (như [`handover-n299.md`](handover-n299.md) §5 #1). Đo mới: hai khách này còn 4 dòng điểm trỏ tới (`LoyAccounts` 1, `LoyAdjustmentRequests` 2, `LoyLedgerEntries` 1), xoá dòng khách sẽ để lại tham chiếu treo | người · khi cần cổng cục bộ xanh |
| 2 | Bộ nợ [`handover-n307.md`](handover-n307.md) §5 #1–#11 còn nguyên | như đã ghi |

**Chờ người** (không câu nào chặn việc tiếp theo):

| Câu | Khuyến nghị |
|---|---|
| DB dev có 2 khách thử xoá mềm làm cổng cục bộ đỏ (§5 #1): xử lý thế nào? | giữ nguyên, lấy bằng chứng cổng từ CI; `ops` cho spec `10-diem-thuong` luôn chạy trên DB riêng |
| `D-681` thêm điều kiện vào bảng §3.3 đã ký ở `D-658` | xác nhận khi duyệt lô: giữ, vì chỉ siết thêm trước khi tiền ra |
| `AQ13` — đơn có hai giao dịch đã thu thì hoàn vào giao dịch nào? | kế toán chọn giao dịch gốc, port kiểm giao dịch thuộc đơn |
| Thuế trong `OrderReturnedEto` khi chốt tiền hoàn thiếu (kế toán) | giữ nghĩa "thuế của hàng trả", ghi rõ cho bên nhận |
| Chỉ giữ số chứng từ, không lưu tệp (`D-669`, kế toán xác nhận) | đủ cho WP-30 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-30 / `W30-4` → mở hàng kế của chuỗi `gd3-3` (`W30-4b`).**

- `W30-4b`: hiệu năng bảng 1000 dòng cho bước 16 (`D-660`); sau đó `W30-5` đóng WP (nợ [`handover-n307.md`](handover-n307.md) §5 #2, #6).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đẩy lên `origin` (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

`N308` không gọi vai nào; 0 cảnh báo ngoài vùng.

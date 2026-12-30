# Handover N329 — chuỗi `gd3-3` / hàng `W33-2` — lát `5b` xong code và test, số đo không đạt

> Phiên `N329` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 30/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: build 0 error 7 warning · unit 6761/6761 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo cuối phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 6802/6802 (trước phiên 6761) |
| `pwsh -File tools/kiem-tat-ca.ps1` | **exit 1** ở bước 10. Bước 1–9 xanh: integration 1338/1338, 0 skip (ba shard); FE 605 ca. Bước 10: `build-storybook` in "completed successfully" rồi sập vì lỗi libuv trên Windows (`UV_HANDLE_CLOSING`, mã `3221226505`); các bước sau không chạy trong lượt này |
| Chạy lẻ: `build-storybook` · `check:i18n` · `gen:api` | exit 0 · exit 0 · exit 0, `schema.d.ts` không đổi |
| Chạy lẻ: `tools/kiem-db.ps1` | **exit 1**: 24/25 (hai khách thử trong `CusCustomers`, nợ cũ) |
| Chạy lẻ: `tools/test-cong-kiem.ps1` | **exit 1**: 88/92. Đỏ: `B2` (baseline ngân sách bundle), `Y1` (script phụ thuộc Windows), `G` và `K` (`kiem-db`, do hai khách thử). Phiên này không sửa `tools/` |
| `check-feature-doc.ps1 …rep-003… -WP14` · `check-agent-artifact.ps1 -Kind testplan -Srs` · `-Kind decision` | đạt, 16/16 mục, 14/14 `BR` · đạt · đạt |

- **Lát `5b`, đối chiếu đêm L3 cho `TonKhoNgay`** (`b5f0971f`): `DoiChieuDem`, `IPhanDoiChieuDem` trong worker của L1; lời gọi giá vốn của bộ so trần 62.000 mục (trả nợ #2 của `N328`); log `DurationMs` và bốn phần. 0 migration.
- **Log lệch mới** (`04e7082e`, `D-742`): một dòng `Error` gộp cho mỗi (phép chiếu, ngày, loại lệch); lượt đêm ghi lý do "Đối chiếu hằng đêm".
- **Ca test** (`dccf24d5`): 41 ca unit mới, 1 ca integration Host + PostgreSQL. `qa` chạy `NC-84`…`NC-110` trên bản chép mã, 27/27 đỏ rồi xanh. ORCH chạy `NC-111` (xét mốc bằng `LastSuccessAtUtc`) và `NC-112` (hạ `LogError`) bằng `negative-control.ps1` sau commit: đỏ bằng `[FAIL]`, 0 `error CS`, rồi xanh.
- **Đo `NFR-013` và `NFR-002`: không đạt** ([`REP-003-testplan`](../tests/REP-003-testplan.md) §12). Chốt kỳ 31 ngày: 72,3 · 54,0 · 51,3 s (ngưỡng 30 s), giao dịch ghi chờ khoá gặp `eCommerce:Lock:0001` cả ba lượt. Ghi một ngày trên sổ cái 5 triệu bút toán: 316,9 · 315,0 s (ngưỡng 300 s); tenant không lịch sử: 289,0 · 287,7 s.
- **Tài liệu:** [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.20, [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.12. **v0.16…v0.20 chưa qua `docrev`.**

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`, `1b`, `2`, `3`, `4a`, `4b`, `5a`; `5b` xong code và test, **chưa đóng**; còn `5c`, `6`, `7a`, `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- `5c` (mới, `D-743`) chặn `7b` và `8`; không chặn `6`, `7a`.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Mã | Chốt | Loại |
|---|---|---|
| [`D-742`](decisions.md) | Log `Error` gộp cho lệch mới, không log từng dòng | **TẠM CHỐT (DEC)**, duyệt trước release |
| [`D-743`](decisions.md) | Thêm lát `5c` sửa cách ghi và đọc; đo tách phần trước khi sửa; không nới ngưỡng, không bỏ phép so | **TẠM CHỐT (DEC)**, duyệt trước release |
| `REP-003-Q30` | Hết hạn khoá 3203 khi chưa so được ngày nào là bỏ nhịp; đã so một phần thì `PartiallySucceeded`, tính vào 3 lượt | `TIEN_LE` |
| `REP-003-Q31` | L3 chỉ so ngày của làn, không gồm ngày do rebuild ghi | `TIEN_LE` |
| `REP-003-Q33` | "Bút toán lùi chạm kỳ chốt" = ghi sau `ChotLucUtc` trừ 15 phút | `TIEN_LE` |
| `REP-003-Q34` | Lượt hệ thống = `RequestedBy` trống | `TIEN_LE` |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-743`: sửa hiệu năng ở lát `5c`, giữ nguyên ngưỡng 30 s và 300 s? | **Chấp nhận** | đã ghi lát `5c` vào arch |
| 2 | `D-742`: một dòng log lỗi gộp thay cho log từng dòng lệch? | **Chấp nhận** | đã code, có ca test |
| 3 | `D-741`: công tắc tắt thì từ chối đối chiếu tay ba báo cáo mới? | **Chấp nhận** | đã code từ `N328` |
| 4 | `D-740`: job đêm chạy quá 05:00 khi đã bắt đầu trong khung? Giá: DB chịu tải ban ngày, chốt kỳ có thể nhận `409` | **Chấp nhận** | đã code |
| 5 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | các bước khác vẫn đo đủ |
| 6 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |

Các câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md).

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `NFR-013`, `NFR-002` không đạt. Lượt chốt đầu riêng câu lệnh DB đã khoảng 32 s nên chỉ tối ưu phần ứng dụng có thể không đủ. Đo với `fsync` tắt nên production có thể chậm hơn | `be`, `qa` · lát `5c` |
| 2 | Log `Error` ở đường HTTP (đối chiếu tay, chốt kỳ) **không có `CorrelationId`**: `UseCorrelationId()` không mở scope log. Lỗ chung mọi log HTTP; lệch `rep-003` §13 và `XC-005` | `be`, `ops` · trước release |
| 3 | Kỳ chốt chưa từng so `TonKhoNgay` (chốt trước `WP-33` hoặc lúc công tắc tắt) có thể làm L3 báo lệch cả ngày, kể cả kỳ vừa chốt trong `LookbackNgay` (arch §7.3). Cần vào runbook | `ops`, `ba` · trước release |
| 4 | Tenant đã có sổ cái mà chưa rebuild `TonKhoNgay` thì không chốt được kỳ (`0014`); runbook cần bước rebuild | `ops`, `ba` · trước release |
| 5 | TC-47 (ii) chưa chạy trên PostgreSQL thật; chưa có ca hai lượt đối chiếu đua nhau, hai Host + Redis thật (L1, L3), hết hạn khoá PostgreSQL thật, lượt xong đúng 05:00:00 | `qa` · `W33-4` |
| 6 | Host chưa bật JSON console và `IncludeScopes` nên scope log chưa in ra (suy từ cấu hình); `XC-005` §15.2 F1 ghi đã xong là sai | `ops`, `ba` · trước release |
| 7 | Worker module khác chưa mở scope log; `RepRunLogs.CorrelationId` không chỗ nào gán | `be`, `decider` · trước lát `9a` |
| 8 | SRS `rep-003` §8.2 #3 thiếu vế "chưa xong ngày nào ⇒ `Failed`" | `ba` · lần sửa SRS kế |
| 9 | Làn L2: log `Information` cho sự kiện thuộc ảnh chốt có thể lặp mỗi 5 phút; lát `7b` cần xem lại "ngày làn vừa ghi" vì ngày của L2 không liền nhau | `arch` · lát `7b` |
| 10 | Bộ ghi `HieuSuatKenh` và `VongQuay` phải tự gọi `GiuOAsync`; phép chiếu mới đăng ký `IBoSoO` và `IPhanDoiChieuDem` | `be` · lát `7a`, `8` |
| 11 | Nợ cổng cục bộ: `Y1`, `B2`; `build-storybook` sập libuv một lần | người · khi cần cổng cục bộ xanh |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát `5c` trước, **đo tách phần rồi mới sửa** (`D-743`; arch §9.1, §11): tách `uow.CompleteAsync()` thành lưu, sự kiện entity, commit và đo 5.000–50.000 dòng; tách đoạn 26–32 s chưa rõ của chốt kỳ.
- Nếu bước đo bác giả thuyết change tracker thì ca (i) của `D-743` không còn nghĩa: gọi lại DEC.
- Cổng `kiem-tat-ca.ps1` phải chạy tách rời.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | lượt 1: hook chặn đường dẫn tạm dạng dài, vai ghi vào **cùng thư mục** `%TEMP%` bằng tên ngắn; bản dựng thăm dò đặt tạm ở `src/eCommerce.HttpApi.Host/bin/l3smoke/` rồi xoá |
| `decider` | 2 | |
| `arch` | 2 | |
| `ba` | 2 | |
| `qa` | 2 | log thô của phép đo còn ở `%TEMP%` (`rep003-do-n329-full.log`) |

Ba cảnh báo "ghi ngoài vùng", đều dương tính giả, không khôi phục: `arch` và `ba` do ORCH gọi song song; `be` do dòng 11 của `rep-003` là sửa của `ba` chưa commit. Hạn mức `/usage`: chưa đo.

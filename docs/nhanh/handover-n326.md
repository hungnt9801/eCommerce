# Handover N326 — chuỗi `gd3-3` / hàng `W33-2` — xong lát `4a`

> Phiên `N326` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 30/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: build 0 error 7 warning · unit 6637/6637 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo cuối phiên, commit `dac3d0db`) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (đo sau khi áp test lát `4a`) | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 6668/6668 (trước phiên 6637) |
| `pwsh -File tools/kiem-tat-ca.ps1` (lần 1) | **exit 1** ở bước 4: integration 1325 đạt, **1 đỏ**, 0 skip. Ca đỏ: `ShippingHubCodHostTests.TC51_p95_sinh_OTP_duoi_300ms_va_xac_thuc_duoi_2s` |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubCodHostTests.TC51_p95"` | 1/1 đạt khi chạy riêng |
| `pwsh -File tools/kiem-tat-ca.ps1 -BoQuaIntegration` (lần 2) | **exit 1**: bước 1–12 đạt, dừng đỏ ở bước bất biến DB, `kiem-db` 24/25 (nợ cũ, §5) |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | 84/86, bằng `N325`; phiên này không đổi `tools/` |

Cổng cục bộ **chưa** xanh ở cả hai lần chạy.

- **Lát `4a`** (`25570e01`): `TinhTonNgay`, `GiaTriTon`, `TapNgayTonKho` (chưa có bên gọi), bộ ghi `BoGhiTonKhoNgay`, rebuild `TonKhoNgay` chạy được, nhánh `D-738` của worker. Mã sản phẩm khoảng 420 dòng, test khoảng 800: vượt ước lượng 600.
- **Đối chứng âm ORCH chạy trên mã đã commit** (`761c17d2`), cả ba đỏ bằng `[FAIL]` rồi xanh:

| Mã | Đột biến |
|---|---|
| `NC-17` | công tắc tắt nhưng không kết thúc lượt `Queued` |
| `NC-18` | bỏ câu hỏi lại sổ cái trước khi dùng số dư giữ trong bộ nhớ |
| `NC-19` | dùng số dư giữ trong bộ nhớ dù ngày vừa tính không phải D−1 |

`qa` còn chạy `NC-20`…`NC-24` ([`REP-003-testplan`](../tests/REP-003-testplan.md); phủ 10/14 `BR`, chưa phải G4).

- **Tài liệu chuẩn bị cho lát `4b`** (`2dcd4721`, `dac3d0db`): `REP-003-arch` v0.7, `rep-003` v0.15. [`docrev` vòng 11](../reviews/REP-003-docreview.md) `DOC-OK` (0 P1, 2 P2, 12 P3).

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`, `1b`, `2`, `3`, `4a`; còn `4b`, `5`, `6`, `7a`, `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- Dừng trước `4b` để không cắt giữa lát: phiên đã chạy hơn hai giờ rưỡi.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có. Lát `4a` và `4b` không cần migration.

## 4. Quyết định mới

| Loại | Dòng | Nội dung |
|---|---|---|
| `TẠM CHỐT (DEC)` | `D-740` | lượt tính tồn đã bắt đầu trong khung 01:00–05:00 thì chạy hết; xong sau 05:00 thì log `Warning`. **Lệch chữ `NFR-REP-003-005` người đã ký** |
| `TIEN_LE`, không thêm dòng | `REP-003-AQ7` | nhánh `D-738` hết hạn chờ khoá 3205 cũng cộng `lock_skipped_total`; làm ở lát `4b` |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-740`: chấp nhận cho job đêm chạy quá 05:00 khi đã bắt đầu trong khung? Cái giá: DB chịu thêm tải ban ngày, chốt kỳ có thể nhận `409`, và theo `arch` đêm đó không có đối chiếu đêm cho phần còn lại | **Chấp nhận** (phải duyệt trước release) | SRS v0.15 ghi "chờ ký", `4b` làm theo `D-740` |
| 2 | Cho xoá hai khách thử `e2e_loy_*` (xoá mềm 23/12) trên DB dev? Chúng làm `kiem-db` đỏ (nợ từ `N315`) | **Cho xoá**, sau khi `pg_dump` | chạy riêng bước còn lại |
| 3 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |

Các câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md).

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | NFR-002 sát ngưỡng: 100.000 bút toán × 50.000 SKU ghi ô mới 281,8 s, thay ô 276,3 s, ngưỡng 300 s (bản Debug, máy dev). Trong lúc ghi giữ khoá kỳ chốt 3201 (`REP-003-arch` §10 K9) | `be` · đo lại ở lát `5`, sửa cách ghi trước lát `8` |
| 2 | `TC51_p95` (OTP vận chuyển) đỏ khi ba shard chạy song song, đạt khi chạy riêng; không nới ngưỡng | `qa`, `ops` · `W33-4`; theo dõi ở CI |
| 3 | `docrev` vòng 11 P2 #1 (`rep-003` §4.2 hàng L3 hứa đối chiếu "từ 04:30 dù chưa xong", arch thì không) và P2 #2 (§13 nói gauge báo trễ hạn, thực tế gauge đứng yên khi lượt đang chạy) | `ba` · trước khi người ký `D-740` và trước lát `5` |
| 4 | `rep-003`: dòng đầu còn ghi arch v0.5; TC-60 (iv) thiếu vế "đúng một `Warning`"; "Trạng thái triển khai" còn ghi lát `4a` chưa commit (nay là `25570e01`) | `ba`, `be` · lát `4b` |
| 5 | Bộ ghi `HieuSuatKenh` và `VongQuay` phải tự gọi `GiuOAsync` | `be` · lát `7a`, `8` |
| 6 | TC-48 (v)(vi) và ca 3205 bận phải chạy lại trên làn thật | `be`, `qa` · lát `4b`, `7b` |
| 7 | NFR-013 chưa đo (`D-732`); đổi `MucLog(durationMs)` chưa có ca | `be`, `qa` · lát `5` |
| 8 | Nợ cổng cục bộ: `Y1`, ca tiêm khối `ngan-sach-bundle-baseline.ps1` | người · khi cần cổng cục bộ xanh |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát kế: `4b` (làn L1). Trước khi gọi `be`, gọi `arch` chốt bốn chỗ `docrev` vòng 11 nêu: #3 có kiểm lại khung giờ ngay trước pha 1 không; #4 `Warning` gộp đếm tenant "chưa chạy" theo SRS; #6 lỗi trước pha 1 có ghi dòng `Failed` không; #7 tenant không có bút toán chạy 30 ngày rỗng mỗi đêm. Kèm #5: thêm ca test `lock_timeout_total` vào hàng `4b`.
- Lát `6` (cổng Sales, ChannelHub, thuế) độc lập.
- Cổng integration qua ba shard mất khoảng 20 phút; bước còn lại khoảng 9 phút.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 1 | test để bản nháp ngoài repo; hook chặn `git add -N` và `git apply --check`, vai không đi đường khác |
| `qa` | 1 | áp và sửa bản nháp; hook chặn `git apply`, chép bằng Edit |
| `decider`, `arch` | 2 mỗi vai | |
| `ba`, `docrev` | 1 mỗi vai | |

8 lượt: 0 ghi ngoài vùng. Hạn mức `/usage`: chưa đo.

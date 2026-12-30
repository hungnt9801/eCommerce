# Handover N332 — chuỗi `gd3-3` / hàng `W33-2` — lát `5c` đóng, xong lát `6` và `7a`

> Phiên `N332` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 31/12/2026.
> Gồm cả phần đối soát phiên `N331`: bộ chạy dừng phiên đó vì quá 8 giờ, nó đã commit nhưng không viết handover.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`b2fda59b`): build 0 error 7 warning · unit 6840/6840 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo cuối phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 6951/6951 (đầu phiên 6840) |
| `dotnet test test/eCommerce.IntegrationTests` | 1364/1364, 0 skip, 27 phút 32 giây, không chia shard (cuối `N331` 1351) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` | PASS · 215 khối, 0 lỗi |
| `check-agent-artifact.ps1 -Kind testplan -Srs` · `-Kind decision` · `check-feature-doc.ps1 …rep-003… -WP14` | đạt · đạt · đạt, 14/14 `BR` |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/kiem-tat-ca.ps1` · `kiem-openapi-drift.ps1` | **không chạy trong phiên này** (không đổi DTO của API) |

**Phiên `N331` (đối soát):** tách lượt lạnh, bậc `B1`, bậc `B2`, đối chứng âm `NC-116`…`NC-147`, `D-745`, `D-746`. Số đo cuối phiên đó trên `b2fda59b`: build 0 error, unit 6840/6840, integration 1351/1351.

**Lát `5c` — đóng.** Đủ bốn việc của `D-746` (5). `NFR-002` đạt (lớn nhất 23,7 s). `NFR-013` đạt **trên máy dev khi máy rảnh** (22,8 s), mới có tải của `TonKhoNgay`; máy bận thì không đạt (39,8 s). Chưa phải đạt cho release.

**Lát `6` — cổng đọc Sales, ChannelHub, thuế.** `fe99330f`; test `2ec9f50f`; đối chứng âm `NC-148`…`NC-189`, 42/42. Không migration.

**Lát `7a` — tính ô kênh và rebuild `HieuSuatKenh`.** Sửa cổng hoàn tiền theo `D-748`…`D-750` commit riêng; bộ ghi `9c147b8c`; đối chứng âm `NC-190`…`NC-231`, 42/42 (`7676c6dc`, [testplan](../tests/REP-003-testplan.md) §22). Không migration.

**Tài liệu:** [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.24 · [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.16 · `XC-006` v0.5 (thêm `Q10`).

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`…`7a`. Còn `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- `7b` và `8` làm được ngay (`5c` đã đóng). `9a` chờ `8`, `9b` chờ `7b`.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Cả bảy dòng là **TẠM CHỐT (DEC)**, duyệt trước release.

| Mã | Chốt |
|---|---|
| [`D-745`](decisions.md) (`N331`) | Lát `5c` đạt điều kiện đóng theo hai đợt đo khi máy rảnh; chưa phải đạt cho release |
| [`D-746`](decisions.md) (`N331`) | Giữ đọc trước một ngày (`B2`); đo có và không có `B2` ở lát `8` và trước release |
| [`D-747`](decisions.md) | SKU không có biến thể tính là chưa phân loại thuế; bộ so kênh không so cột này |
| [`D-748`](decisions.md) | Có kết quả hoàn thành công mà không còn lần hoàn ⇒ cổng trả dòng trống mốc, Reporting ném `0005` |
| [`D-749`](decisions.md) | Không đọc được phiếu trả ⇒ cùng đường `0005` |
| [`D-750`](decisions.md) | Không đọc được đơn ⇒ cùng đường `0005`, không lùi về ô "không shop" |
| [`D-751`](decisions.md) | Đơn huỷ/hoàn thiếu lịch sử: log + metric ở lượt đối chiếu đêm, cửa sổ tối thiểu 30 ngày |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | chưa đụng |
| 2 | Hook `guard-write-scope` chặn ghi vào thư mục tạm khi đường dẫn viết bằng tên dài (chỉ người sửa `.claude/**`) | **Sửa** | vai dùng tên rút gọn |
| 3 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |
| 4 | `D-740`…`D-744` (job đêm quá 05:00, công tắc tắt, log gộp, sửa hiệu năng, chèn lô không phát sự kiện entity) | **Chấp nhận** | đã code |
| 5 | `D-745`…`D-751` (§4) | **Chấp nhận** | đã code, trừ `D-751` (lát `7b`) |
| 6 | `D-745` (7) cần một máy đo giống production, chủ dự án cấp. Ai cấp, khi nào? | Cấp **trước** đợt đo của lát `8` | đo tiếp trên máy dev |

Câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md). Phần chờ ký của SRS `rep-003` ở §15.4.

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `NFR-013`: đo lại đủ ba phép chiếu, có và không có `B2`; ca pool đầy (`D-746` ⑥) | `qa` · lát `8` |
| 2 | Lối gấp "tắt công tắc, chốt kỳ, sửa dữ liệu sau" làm số của kỳ sai cho tới khi mở lại kỳ (suy ra, chưa thử; ghi ở `rep-003` §12) | `ops`, `ba` · runbook trước release |
| 3 | `K12`: `TaoTuCheckoutAsync` nhận `ChannelCode` tự do, mã lạ làm lượt tính ngày đó dừng `0001` | Sales · trước release |
| 4 | `K13`: `eCommerce.Web` không nạp `ChannelHubApplicationModule`, resolve `IEnumerable<IBoGhiO>` sẽ lỗi DI (suy từ đồ thị module) | `WP-33` · trước release |
| 5 | `REP-003-arch`: đầu tệp và §15 v0.16 chưa nhắc `D-751` trong danh sách chờ duyệt và còn ghi "mở `AQ10`" | `arch` · lát `7b` |
| 6 | `rep-003` v0.16…v0.24 và `REP-003-arch` v0.13…v0.16 chưa qua `docrev` | `docrev` · trước khi trình ký |
| 7 | Chưa có đối chứng âm lọc tenant cho `GetRefundsAsync`, `GetShopsAsync`, tra thuế; câu quét `OrdReturnHistory` chưa đo ([testplan](../tests/REP-003-testplan.md) §21.4) | `qa` · `W33-4` |
| 8 | `TC-57` chưa phủ lỗi `eCommerce:Tax:0002` do thiếu mức cơ sở của SKU đã phân loại | `qa` · lát `7b` |
| 9 | `TongHopBaoCaoService` còn hai chỗ `InsertManyAsync`, cùng nguy cơ `O(n²)` (`D-744` (9)) | `qa` · trước release |
| 10 | Câu số dư đầu khi rebuild mất 17,7–20,1 s, chưa `EXPLAIN` | `be` · trước release |
| 11 | Nợ vận hành chuyển từ [handover N330](handover-n330.md) §5 (dòng 5–13, 15), chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát `7b` (làn L2 + bộ so kênh): [`REP-003-arch`](../features/reporting/REP-003-arch.md) §5.5, §5.6, §9.1. Lớn nhất còn lại, cắt ở dấu "/". Gồm `D-751`, bốn ca kỳ chốt, ca ⑥ (iv) của `D-749`, `D-750`.
- Bộ so kênh đọc tiền hoàn **chỉ** qua `DocTienHoan`, mở sau khi có khoá; không so `UnclassifiedTaxSkuCount`. `DocOKenh` dùng lại được.
- Một lát `be` + `qa` mất khoảng 2 giờ, cả bộ integration thêm 28 phút: xếp tối đa hai lát một phiên.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | lát `6`, `7a`; không ghi `test/**`, để nháp cho `qa` |
| `qa` | 3 | lát `6` · áp ca `7a` · đối chứng âm `7a` |
| `decider` | 5 | `D-747`…`D-751`; một lượt xác nhận tiền lệ |
| `arch` | 4 | v0.15, v0.16 |
| `ba` | 2 | v0.23, v0.24 |

Cảnh báo ngoài vùng của hook: không thêm dòng nào. `qa` tự khai hai việc sai ở lát `6`: chép một script phụ vào `artifacts/` rồi xoá, và không gọi đồ thị trước `grep` (lặp lại ở lát `7a`). Hạn mức `/usage`: chưa đo.

# Handover N335 — chuỗi `gd3-3` / hàng `W33-2` — NFR-013 không đạt, lát `8b` xong code

> Phiên `N335` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 31/12/2026 – 01/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`99e8a829`): build 0 error 7 warning · unit 7183/7183 · hook test exit 0 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0.

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 7183/7183 |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, sau lát `8b`) | **1396/1396**, 0 skip, 49 phút 56 giây |
| Đo `NFR-013` đủ ba phép chiếu (trước `8b`) | **không đạt**: 163,9–192,5 s, ngưỡng 30 s; 6/6 lượt giao dịch ghi chờ khoá 3201 nhận `Lock:0001` ([testplan](../tests/REP-003-testplan.md) §26) |
| Đối chứng âm `NC-354`…`NC-359` | 6/6 đỏ rồi xanh (testplan §27) |
| `check-agent-artifact.ps1 -Kind decision` (`D-754`, `D-755`, `D-756`) · `-Kind testplan` | đạt · đạt |
| `tools/kiem-tat-ca.ps1` · `kiem-openapi-drift.ps1` | không chạy (không đụng FE, không đổi DTO) |

- **Lát `8` đóng:** việc cuối là đo `NFR-013`, đã đo. Kết quả không đạt, ghi thành nợ chặn phát hành.
- **Lát `8b`** (`94e7133d`, `191b4d95`): đối chiếu và chốt kỳ đọc không theo dõi entity (`D-754`). 0 migration, 0 đổi DTO.
- Tài liệu: [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.22 (§5.7 phương án, §9.1 thêm `8b`, `8c`).

**Cỡ dữ liệu bán của phép đo do `qa` chọn** (SRS không cho): 3.200 chứng từ/ngày, 297.600 dòng fact. Số giây phụ thuộc mạnh vào cỡ này.

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**. Thứ tự còn lại (`D-754`): đo lại sau `8b` → `9a` → `9b` → `9c` → `10` → `8c`.
- `8b` **chưa đóng**: chưa đo lại `NFR-013` trên hai bộ dữ liệu, chưa chạy `EXPLAIN (ANALYZE, BUFFERS)` câu dấu vân (`D-754` (4)). **Mức giảm thời gian giữ khoá chưa có số nào.**
- Ca còn nợ của lát `7b` ([testplan](../tests/REP-003-testplan.md) §24.5): `TC-58` (iii), `TC-50` (i), `TC-47`, `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv) phần kênh. Phải trả trước khi đóng `W33-2`.
- `TC-54` (iv) phần API và màn hình, `TC-55` phần `FactLinesWithoutWarehouse`, nhãn và tệp xuất: thuộc `9a`, `F1`.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-754` | TẠM CHỐT (DEC) | Làm `8b` ngay; `9a`–`10` đi tiếp; `8c` để cuối; `NFR-013` chỉ chặn phát hành |
| `D-755` | TẠM CHỐT (DEC) | `8c`: so ngoài khoá 3201, dưới khoá xác nhận dấu vân; có đổi thì `409`. Người phải ký SRS §15.4 trước khi merge `main` và trước release |
| `D-756` | ĐỀ XUẤT, **chờ người** | Ngưỡng, cỡ dữ liệu chuẩn của `NFR-013` |

`D-754`, `D-755`, `D-756` đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-756`: giữ ngưỡng 30 s hay nới cho chốt kỳ? | **Nới lên 180 s**, đo trên máy giống production (chốt số sau khi đo `8b`), bỏ `8c`; nhận bộ 50.000 SKU, 3.200 chứng từ/ngày làm chuẩn; không chốt theo tuần. Không trả lời thì 30 s vẫn hiệu lực và `8c` được làm | `8b` |
| 2 | `D-754`, `D-755` | **Chấp nhận** | đã code `8b` |
| 3 | `D-752`, `D-753`, `D-740`…`D-751` | **Chấp nhận** | đã code |
| 4 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | chưa đụng |
| 5 | Hook `guard-write-scope` chặn ghi thư mục tạm khi đường dẫn viết bằng tên dài | **Sửa** (chỉ người sửa `.claude/**`) | vai dùng tên rút gọn |
| 6 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`) | **Đưa ra** | không chặn |
| 7 | `D-745` (7) cần máy đo giống production | Cấp **trước** release | đo trên máy dev |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Đo `NFR-013` sau `8b` (hai bộ) và `EXPLAIN` dấu vân. Cả hai bộ dưới 30 s thì bỏ `8c`; `EXPLAIN` > 10 s thì không code `8c`, gọi lại DEC | `qa` · đầu phiên sau |
| 2 | `rep-003` §8.2 #8, §12, §13, §15.4 và số đo cũ ở hàng `NFR-013`, lát 8 | `ba` · số đo: phiên sau; phần `8c`: trước khi code `8c` |
| 3 | `REP-003-arch` đầu §5.7 còn chữ "Chưa sửa code" | `arch` · lần cập nhật kế |
| 4 | `NC-358` chỉ đột biến câu đọc fact ở `NapUngVienAsync`; `NapNgayCuAsync` chưa có đối chứng âm riêng | `qa` · trước khi đóng `W33-2` |
| 5 | Với `8c`: bút toán ghi trong 15 phút trước lúc so sẽ làm chốt nhận `409` cho tới khi cũ hơn 15 phút (`arch` suy từ code, chưa chạy) | `be` · khi làm `8c` |
| 6 | Người bấm chốt kỳ chờ rất lâu; hạn chờ của trình duyệt và BFF chưa kiểm | `qa` · trước release |
| 7 | `rep-003` v0.16…v0.25 và `REP-003-arch` v0.13…v0.22 chưa qua `docrev` | `docrev` · trước khi trình ký |
| 8 | Ngưỡng `30,90,180` theo ngành hàng chưa được người chốt (`rep-003` §15) | người · trước release |
| 9 | Nợ 3, 4 của [handover N334](handover-n334.md) §5 (rebuild trước lần chốt đầu; tính lại ảnh tồn từ `PeriodStart − 1`) | `ops`, `ba` · trước release |
| 10 | Nợ 2–7 và 10–15 của [handover N333](handover-n333.md) §5, chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Đo `NFR-013` sau `8b` trên hai bộ dữ liệu và `EXPLAIN` dấu vân (`qa`, một lần gieo; lần này mất khoảng 3 giờ). Cách làm cũ và script ở `%TEMP%/n335`.
- Sau đó `9a`, `9b`; trả ca kênh nợ.
- Mỗi vai `qa` chỉ có 60 lượt: dặn chờ bằng một lệnh dài, không thăm dò.
- Cả bộ integration nay khoảng 50 phút: chạy tách rời. Phiên dài quá 6 giờ từng bị cắt, nên đo xong thì cân nhắc đóng sớm.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `qa` | 2 (một lượt chạy tiếp vì chạm trần 60) | đo `NFR-013`; ca và đối chứng âm `8b` |
| `arch` | 3 | v0.21, v0.22, trạng thái `8b` |
| `decider` | 1 | `D-754`…`D-756` |
| `be` | 1 | code `8b` |

Hạn mức `/usage`: chưa đo.

Cảnh báo ghi ngoài vùng trong phiên: 0 (`artifacts/agents/canh-bao.jsonl` không có dòng nào sau giờ mở phiên).

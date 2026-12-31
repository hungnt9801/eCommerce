# Handover N334 — chuỗi `gd3-3` / hàng `W33-2` — lát `8` (vòng quay), còn đo NFR-013

> Phiên `N334` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 31/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`03b42c6d`): build 0 error 7 warning · unit 7066/7066 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 7183/7183 (đầu phiên 7066) |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Reporting` | 223/223 (đầu lát 208), 11 phút 48 giây |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ) | **không chạy xong** (số gần nhất: 1379/1379 ở `N333`) |
| Đối chứng âm `NC-297`…`NC-353` | 57/57 đỏ rồi xanh, 0 lỗi biên dịch, mã sản phẩm sạch |
| `check-agent-artifact.ps1 -Kind testplan -Srs` · `-Kind decision` (`D-752`, `D-753`) | đạt · đạt |
| `pwsh -File tools/kiem-tat-ca.ps1 -BoQuaIntegration` | exit khác 0 ở bước `[6]` FE: 604/605, một ca `wp54-font.test.ts` (BR-13) hết hạn 5000 ms; chạy riêng tệp đó đạt 21/21. Phiên này không đụng FE. Các bước `[1]`–`[5]` qua; **các bước sau `[6]` không chạy** |
| `kiem-openapi-drift.ps1` | không chạy (không đổi DTO của API) |

**Lát `8` — code và ca xong.** 0 migration, 0 đổi DTO API.

- Code (`617aaae6`): `KyVongQuay`, `TapNgayVongQuay`, `TinhVongQuay`, bộ ghi, cổng chèn lô `CongGhiVongQuay`, bộ so, `LanVongQuay`, `R4` thêm `VongQuay`.
- Ca (`4565204e`, `75b136da`): unit và PostgreSQL thật, gồm ca pool đầy `Maximum Pool Size = 3`. Ca và đối chứng âm ở [testplan](../tests/REP-003-testplan.md) §25.
- Tài liệu: [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.20, [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.25.
- `arch` tìm ra một lỗi trong code lát này trước khi test chạy: làn đêm bỏ ngày ảnh tồn thuộc kỳ đã chốt, làm tuần vắt hai tháng giữ số cũ. `be` đã sửa trong cùng commit code.

**Đổi hành vi cần biết:** khi công tắc `Reporting:BaoCaoTonKhoKenh` bật, **chốt kỳ đòi kỳ đã có dòng vòng quay** cho mỗi ngày cuối tuần, tháng, quý có ảnh tồn trong khoảng chốt. Thiếu ⇒ `0014`, phải rebuild `VongQuay` rồi chốt.

**Test cũ đã đổi** (vì `VongQuay` nay chạy thật): harness thêm bộ so và làn; danh sách phép chiếu thêm `VongQuay`; các ca chốt kỳ gieo hoặc rebuild vòng quay trước khi chốt; `TC46_viii` chốt Chủ nhật thay thứ Hai. Tổng số ca tăng.

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`…`7b`; lát `8` còn **đo lại NFR-013** đủ ba phép chiếu, có và không có `B2` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1, §11).
- Còn `9a`, `9b`, `9c`, `10`.
- Ca còn nợ của lát `7b` ([testplan](../tests/REP-003-testplan.md) §24.5): `TC-58` (iii), `TC-50` (i), `TC-47`, `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv) phần kênh. Phải trả trước khi đóng `W33-2`.
- `TC-54` (iv) phần API và màn hình, `TC-55` phần `FactLinesWithoutWarehouse`, nhãn và tệp xuất: thuộc `9a`, `F1`.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Cả hai là `TẠM CHỐT (DEC, uỷ quyền)`, đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md), xem lại trước release.

| `D-xx` | Nội dung |
|---|---|
| `D-752` | Ba ngưỡng phân loại là cận trên tính cả (≤30, 31–90, 91–180, >180). Bộ so chỉ so `MovementClass` khi `DaysOfInventory` tính lại trống |
| `D-753` | Ảnh tồn bắt đầu giữa kỳ: giá trị đầu kỳ là **chưa biết** (không phải `0`) khi đủ bốn điều; đóng `REP-003-AQ11` |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-752`, `D-753` | **Chấp nhận** | đã code |
| 2 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | chưa đụng |
| 3 | Hook `guard-write-scope` chặn ghi vào thư mục tạm khi đường dẫn viết bằng tên dài (chỉ người sửa `.claude/**`) | **Sửa** | vai dùng tên rút gọn |
| 4 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |
| 5 | `D-740`…`D-751` | **Chấp nhận** | đã code |
| 6 | `D-745` (7) cần một máy đo giống production. Ai cấp, khi nào? | Cấp **trước** release | đo tiếp trên máy dev |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `NFR-013` chưa đo lại đủ ba phép chiếu. Rủi ro tăng ở lát này: lúc chốt kỳ, bộ so vòng quay gộp ảnh tồn cả quý dưới khoá 3201 (`be` ước khoảng 4,6 triệu dòng ở bộ dữ liệu NFR-013, chưa đo) | `qa` · đầu phiên sau |
| 2 | Cả bộ integration và cổng đủ bước chưa chạy sau lát `8` | `qa` · đầu phiên sau, chạy tách rời |
| 3 | Chốt kỳ đòi ô kênh và dòng vòng quay: tenant đã có dữ liệu phải rebuild `HieuSuatKenh`, `VongQuay` trước lần chốt đầu. Ghi vào tài liệu triển khai | `ops` · trước release |
| 4 | Duyệt giá vốn muộn rồi chỉ tính lại ảnh tồn từ `PeriodStart` thì vòng quay vẫn thiếu giá vốn; phải tính lại ảnh từ `PeriodStart − 1`. Ghi vào runbook | `ops`, `ba` · trước release |
| 5 | `rep-003` v0.16…v0.25 và `REP-003-arch` v0.13…v0.20 chưa qua `docrev` | `docrev` · trước khi trình ký |
| 6 | Ngưỡng `30,90,180` theo ngành hàng chưa được người chốt (`rep-003` §15) | người · trước release |
| 7 | Nợ 2–7 và 10–15 của [handover N333](handover-n333.md) §5, chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Đo lại `NFR-013` (`qa`), rồi đóng lát `8`. Từ 30 s trở lên thì gọi `decider` kèm số.
- Chạy cả bộ integration tách rời (khoảng 35 phút).
- Sau đó `9a`, `9b`; trả ca kênh nợ.
- Đối chứng âm khoảng 2 phút một ca unit, 4–5 phút một ca PostgreSQL: lô lớn mất gần 3 giờ, nên giữ số ca vừa phải và chạy tách rời.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 3 | code lát `8`; `D-752`; lỗi làn đêm và `D-753` |
| `qa` | 3 | test cũ và ca unit; ca PostgreSQL và script đối chứng âm; điền kết quả |
| `arch` | 3 | v0.19, v0.20, trạng thái lát |
| `ba` | 2 | v0.25, trạng thái |
| `decider` | 2 | `D-752`, `D-753` |

- **Hai cảnh báo ghi ngoài vùng là báo giả:** phiên chính gọi `ba` và `arch` song song nên hook thấy tệp của vai kia. Mỗi vai chỉ sửa tệp của mình; không khôi phục gì.
- Một cảnh báo thiếu tệp ở lượt `qa` đầu: vai khai tệp testplan kèm chú thích trong khoá `artifact`.
- Script đối chứng âm nằm ở `tools/probe-n334-nc.ps1` vì vai `qa` không ghi được `artifacts/**`.
- Hạn mức `/usage`: chưa đo.

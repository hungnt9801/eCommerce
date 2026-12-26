# Handover N312 — chuỗi `gd3-3` / hàng `W32-2` — `WP-32` BE, xong lát `2a`, `2b`

> Phiên `N312` · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 26–27/12/2026. Người đã ký ở `W32-n` ([biên bản](../bien-ban-duyet-gd3-3-wp32-2026-12-26.md)); hàng `W32-2` còn 7 lát.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`55e564a6`; container Postgres/Redis đang dừng, đã `docker compose up -d`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6186/6186 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Tài liệu:

| Việc | Kết quả |
|---|---|
| `W32-n` | đánh dấu xong theo biên bản; sáu câu trả lời ghi ở `D-697`…`D-702` |
| [`REP-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.16 | chép chữ người chọn; [`DOC-OK`](../reviews/REP-002-docreview.md) vòng 10 (P1 0 · P2 2 · P3 5) |
| `REP-002` v0.17 · [`REP-001`](../features/reporting/rep-001-read-model-job-tong-hop.md) v0.8 | đóng 2 P2 theo `D-705` và 3 P3; **chưa** qua DOCREV lại |

Code:

| Lát | Commit | Nội dung |
|---|---|---|
| `2a` | `0a2663c7` | cột `ShpShipments.ProviderDeliveredAtUtc` (+ CHECK, 2 index), cổng `IDeliveredShipmentReader`, một `Warning` ở `ShipmentReconciler` |
| `2b` | `69dcaaf1`, `a089304a` | `[ExposeServices]` cho hai adapter giá vốn (`D-688`); cổng kỳ chốt `ICongKyChot` ba khoá PostgreSQL; hai tham chiếu `Contracts` |

Cổng (ORCH chạy, `pwsh -File tools/kiem-tat-ca.ps1`):

| Lượt | Unit | Integration cả bộ | Kết luận |
|---|---|---|---|
| sau `2a` | 6218/6218 | 1151/1151 | đỏ ở bước 14 `kiem-db` 24/25 (nợ cũ, §5) |
| sau `2b`, lượt 1 | 6233/6233 | 1172/1173 | đỏ: `ShippingHubCodHostTests.TC51` p95 383 ms > 300 ms, lúc có vai chạy song song |
| sau `2b`, lượt 2 (không chạy gì kèm) | 6233/6233 | 1173/1173 | `TC51` qua; mermaid, FE, `gen:api` không đổi; đỏ ở bước 14 (nợ cũ) |

`kiem-tat-ca.ps1` **chưa** exit 0 lần nào trong phiên. Bước sau bước 14 (`test-cong-kiem`) chạy riêng với `-ChiKiemMoc` sau lát `2a`: đỏ ở `Y1` (nợ cũ).

Đối chứng âm trên bản đã commit (`tools/agents/negative-control.ps1`, đột biến đỏ → khôi phục xanh):

| Mã | Đột biến |
|---|---|
| `NC-2a-1` | mốc giao bỏ kẹp với `nowUtc` |
| `NC-2a-2` | mốc giao lấy mốc thô của hãng |
| `NC-2a-3` | bỏ luật "trước lúc tạo vận đơn thì `NULL`" |
| `NC-2b-1` | khoá ghi `DonHang` xin sau lệnh đọc mốc |
| `NC-2b-2` | hạn khoá cấu hình 0 không rơi về mặc định |
| `NC-2b-3` | worker tổng hợp mở UoW không transactional |
| `NC-2b-4` | `55P03` không còn đổi thành `Lock:0001` |

`qa` chạy thêm một ca (`ReportRebuildWorker` không transactional). `be` báo thêm 5/5 (`2a`) và 11/11 (`2b`) trên bản sao, ORCH không chạy lại.

## 2. Chưa xong / cắt giữa

`W32-2` **dở dang** ở điểm xanh, không cắt giữa migration. Còn theo [`REP-002-arch`](../features/reporting/REP-002-arch.md) §9.1: `2b2` → `2c` → `2c2` → `2d1` → `2d2` → `2e` → `2g`. Lát `2f` bỏ (`D-699`).

Trước lát `2d1`/`2d2`, gộp một lượt tài liệu:

| Việc | Vai |
|---|---|
| Hai câu nhỏ: `Q23` câu `DinhNghiaTien` khi cờ bật (khuyến nghị: đổi, nói đơn tính theo ngày giao); `Q24` số đếm 0 có log `Warning` không (khuyến nghị: không; chữ người ký là "Mỗi lượt log") | `decider` |
| `REP-002-arch`: trạng thái "chờ" ở §5.2, §9.1, §12, §13 đã cũ; hàng `2d2` thêm `D-705`, `TC-97`…`TC-99`; §7.4 "sau triển khai" thành "sau khi cờ bật" | `arch` |
| DOCREV phần đổi `rep-002` v0.17, `rep-001` v0.8, `-arch`. BA xin soi nhánh (i) ở câu mở đầu BR-017 | `docrev` |

## 3. Migration đã áp

`20261226134601_Added_ShippingHub_ProviderDeliveredAt` (lát `2a`): 1 cột nullable, 2 index, 1 CHECK, không backfill. Áp lên DB dev bằng `DbMigrator`. Dump trước khi áp: `artifacts/pg-dump/N312-W32-2.dump` (4.249.759 byte). Bảng `ShpShipments` trên DB dev 0 dòng.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `ĐÃ CHỐT (người)` | `D-697`…`D-702` (sáu câu ở biên bản) |
| `ĐỀ XUẤT` — chờ người | `D-703` |
| `TẠM CHỐT (DEC)` | `D-704` `TC-78` thêm ba ca CHECK · `D-705` cờ tắt thì `ClosePeriodAsync` ném `eCommerce:Reports:0021` (làm ở lát `2d2`, không đường vượt) |

`Q20`, `Q21` suy được từ tiền lệ (`D-700`, `D-698`), không thêm dòng.

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | `D-703`: điều kiện bật cờ đòi đơn thật "vào ô doanh thu đúng ngày giao" trong khi cờ đang tắt. Kiểm bước đó ở đâu? | Kiểm ở môi trường bật cờ; production chỉ cần đơn đi tới `Delivered` đã đối soát, rồi kiểm lại ngay sau khi bật | bật cờ ở production |
| 2 | `D-698` (kế toán): mốc ghi doanh thu cho đơn không có vận đơn | chưa có | bật cờ, release |
| 3 | `D-702`: số WP và thứ tự của WP nối "đơn → vận đơn" | đặt ngay sau `WP-32`…`WP-34`, viết SRS trước | bật cờ ở production |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `kiem-db` 24/25: 2 khách `e2e_loy_*` xoá mềm trong DB dev (từ `N299`, còn dòng điểm trỏ tới) | người · khi cần cổng cục bộ xanh |
| 2 | `Y1` đỏ vì script launcher ngoài git | người hoặc `ops` |
| 3 | `TC51` (p95 sinh OTP) đỏ một lần khi máy bận | theo dõi; không nới ngưỡng |
| 4 | Job `ReportRebuildWorker` giữ khoá ghi `DonHang` suốt lượt nhiều ngày; lượt chờ quá 30 s thành `Failed`/`PartiallySucceeded`, phải resume tay (từ code, `TC-81` cho phép) | `W32-5` ghi runbook |
| 5 | Ảnh tồn của job và rebuild `TonKho` cùng ngày chỉ giữ khoá shared, có thể ném `23505` (suy từ code, **chưa đo**; có từ trước lát `2b`) | `qa` · `W32-4` |
| 6 | `PRC-001-arch.md` dòng 239–241 còn câu "ABP tự đăng ký" (`REP-002-arch` §6.3 đòi sửa trong chuỗi PR này) | `arch` · cùng lượt tài liệu ở §2 |
| 7 | `docs/tests/SHP-003-testplan.md` dòng 29 còn tên ca `M8_..._34_index...` đã đổi thành 36 | `qa` · `W32-4` |
| 8 | Chỉ mục `gitnexus` chậm 940 commit; `be` phải dùng `codegraph` thay | người · khi tiện chạy lại |
| 9 | `qa` lượt `2a` không gọi công cụ đồ thị | ghi nhận |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-32 → mở lại WP-32, hàng `W32-2`, từ lát `2b2`.**

- Lát `2b2` ([`REP-002-arch`](../features/reporting/REP-002-arch.md) §4.4): đối chiếu đóng dòng lệch và đếm trước khi chốt (`D-695`, `D-696`), thêm khoá `GiuDeDoiChieuAsync`; chạy `pnpm gen:api` và `tools/kiem-openapi-drift.ps1`.
- `be` không ghi được `test/**`: `be` để bản vá ở scratchpad, `qa` phản biện rồi ghi.
- Chạy cổng đầy đủ khi không có vai nào chạy kèm (bộ integration ~16 phút).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đã đẩy lên `origin` (SHA: `git log -1`). Chưa đưa vào `tich-hop/gd3-3`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `decider` | 3 | |
| `ba` | 4 | |
| `docrev` | 1 | |
| `be` | 2 | Opus (máy trạng thái vận đơn, khoá kỳ chốt) |
| `qa` | 2 | |

Ba cảnh báo "thiếu khối JSON" đến từ các lần `qa`, `decider` dừng giữa chừng để đợi lượt chạy nền; báo cáo cuối có đủ JSON. Không tệp ngoài vùng. Hạn mức `/usage`: chưa đo.

# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp» (bao cả `REP-002-arch`, `REP-001`, `REP-002-deploy`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ops/REP-002-deploy.md` (mới, 248 dòng), `docs/features/reporting/REP-002-arch.md` (**v0.12**), `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.24**), `docs/ops/REP-001-deploy.md`. Tại `1a23eebc` |
| Ngày · vòng | 28/12/2026 · **vòng 16** — kiểm nhanh, chỉ phần đổi ở `1a23eebc` (`W32-5`, phiên N320) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `REP-002-deploy.md` toàn văn (1–248). Toàn bộ diff của ba tệp còn lại. Arch thêm: 210–216, 855–905. Code hiện tại: `TongHopBaoCaoService.cs`, `BaoDongNgay.cs`, `XepNgayGhiNhan.cs`, `BoNapDon.cs`, `ReportRebuildWorker.cs`, `RepRunLog.cs`, `ReportAdminAppService.cs`, `ReportingSettingDefinitionProvider.cs`. Code bản trước tại `2d064d97`: `TongHopBaoCaoService.cs`, `KhoangTongHop.cs`, `AggDailySales.cs`. `D-700`, `D-707`, `D-713` |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-002` → ĐẠT (16/16 heading, 18/18 BR) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` không chạy: phần đổi chỉ sửa ba nhãn chữ trong sơ đồ |

Kết quả: **0 P1 · 2 P2 · 7 P3**. SQL trong tài liệu chạy được, runbook rebuild khớp code, SRS không đổi luật nào.
Hai P2 đều ở đường lùi. #2 nên sửa trước khi đóng `WP-32`, vì nó trúng đúng ca production hiện nay (cờ luôn tắt). #1 chỉ gặp sau khi đã bật cờ và chốt kỳ, phải sửa trước khi bật cờ.

## Trả lời các điểm được hỏi

| Điểm | Kết luận |
|---|---|
| Đường lùi §4.1, cơ chế | **Đúng với code bản trước:** xoá theo ngày rồi chèn theo ngày tạo, mỗi ngày một giao dịch, nên vấp `23505` ở ngày tạo; khoảng chỉ có ngày giao thì mất dòng không báo lỗi. Tắt cờ và rebuild trên bản mới trước khi lùi là đúng thứ tự |
| Đường lùi §4.1, bước 3 và 4 | **Hai chỗ phải sửa:** #1, #2 |
| Lùi migration | **Đúng:** bản trước chèn dòng không có cột mới thì `DEFAULT true` và năm cột `NULL` thoả CHECK. `Shipment` đã `Delivered` là trạng thái hấp thụ (`Shipment.cs:320-336`) nên CHECK mốc giao không chặn bản trước |
| Arch §7.4, rebuild không về `2` | **Khớp code** từng trạng thái: `3` có mốc nên `resume` được; `4` không có mốc nên `0017`; `1` không API nào gỡ được; `0` giữ nguyên khi khoá bận; `resume` không xoá `lastErrorCode` |
| SRS v0.24 | **Không BR, công thức, hợp đồng API hay kỳ vọng test nào đổi nghĩa.** Một câu ở §0 đổi phạm vi mô tả chứ không chỉ đổi nhãn: #7 |
| Nhãn ✅ lấy mẫu | Đếm lại bảng TC: 71 ✅, 6 🔶, 23 ⬜, đúng số tài liệu ghi. Mở danh sách tên test: `TC-04`, `10`, `11`, `12`, `25`, `30`, `36`, `38`, `39`, `43`, `53`, `55` đều có ca đúng nội dung ở thư mục `Reporting` |
| `REP-001-deploy` về `NhipJobPhut` | **Đúng:** mặc định 5, khoảng `1..1440`, đọc cuối mỗi nhịp, chỉ phạm vi toàn hệ thống. Không còn chỗ nào bảo đặt khoá cũ. Một câu cần thêm ngoại lệ: #6 |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So deploy §4 với §4.1, và với arch §7.2, §7.4 hàng "Tắt cờ", §10 | 1 P2 (#1) |
| D2 chéo tài liệu / code / D-xx | Từng câu của §4, §4.1, arch §7.4, §10 so với code hiện tại và code tại `2d064d97`; `D-707` (5) | 4 P3 (#4, #6, #8, #9) |
| D3 cơ chế thực thi | Chạy tay đường lùi cho hai ca: cờ luôn tắt, và cờ đã bật rồi chốt kỳ | 1 P2 (#2), 1 P3 (#5) |
| D4 SQL chạy được | Chạy cả bốn khối (§3.1, ba khối ở §4.1) trong `BEGIN TRANSACTION READ ONLY … ROLLBACK` trên DB dev: **0 lỗi**. §3.1 ra đúng 2, 2, 4 dòng và `true`; câu quyền ra 0 dòng. §4.1: 0 lệch trên 413 dòng fact, 26 đơn thuộc 6 ngày, 0 nhóm | 1 P3 (#3) |
| D5 test/probe/tệp có thật | Link, tên index, CHECK, endpoint `/health-status`, `/api/health`, `RepVanHanhTests.cs:377-404`; `git diff --name-only 98aadbe9..HEAD` chỉ có `docs/**` và `agents/state/**` | 0 phát hiện |
| D6 nhãn tin cậy | Số đo §5 so với `Evidence.json` của run `52299901305`: 27 bước, 6557, 1264, 173/173, 25/25, 92/92 khớp. Chỗ chưa chạy đều ghi "suy từ code" hoặc "chưa thử" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Không đổi công thức tiền, index hay endpoint; lịch sử v0.24 có ghi | 1 P3 (#7) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | deploy §4.1 bước 3 `:175-177`; arch §10 gạch "Kỳ đã chốt" | Bắt mở lại kỳ khi không cần. Hàng có cả `fact_o_ky_chot` và `ngay_tao_da_chot` đúng là ca thường nhất sau khi bật cờ: đơn tạo 28/11, giao 30/11, tháng 11 đã chốt. Bản trước ném `0011` ở cả hai ngày trước khi xoá (`TongHopBaoCaoService.cs:464-478` tại `2d064d97`), nên các dòng này vô hại chừng nào hai ngày còn chốt. Làm đúng chữ "cả hai đúng thì mở cả hai" và "không còn dòng nào mới triển khai" thì phải mở gần như mọi kỳ chốt lúc cờ bật: doanh thu đã chốt bị tính lại theo ngày tạo, và bản mới không chốt lại được (`0021`). Cũng trái §4 `:114` "Không bắt buộc mở kỳ" (`D-707`). Có bước hỏi kế toán nên không sai số âm thầm. | Hàng có cả hai cột đúng: **để nguyên, không chặn việc lùi**; dặn không mở lại các kỳ đó khi còn chạy bản trước. Chỉ dừng khi **đúng một** cột đúng. Câu cuối bước 3 đổi thành "chỉ còn hàng có cả hai cột đúng thì triển khai bản trước". Sửa câu tương ứng ở arch §10. |
| 2 | P2 | deploy §4 hàng "Code Host" `:118`, §4.1 bước 4 `:178-182` | Việc phải làm **sau khi lùi** chỉ nằm trong §4.1, mà §4.1 cho bỏ qua khi cờ luôn tắt, tức đúng cấu hình bắt buộc của production. Người vận hành lùi theo §4 sẽ không biết bản trước chỉ tổng hợp từ `mốc + 1`: sau lượt đầu của mỗi ngày, bán lẻ và đơn hàng phát sinh thêm không vào báo cáo và không có lỗi. Họ cũng không thấy lệnh cấm rebuild cả khoảng mở, là việc làm mất giá vốn đã chụp. Arch §10 ghi điều này cho cả hai ca. | Đưa bước 4 ra khỏi §4.1 thành mục riêng "Sau khi lùi, mọi trường hợp", trỏ tới từ hàng "Code `Host`" và hai hàng migration ở §4. Ghi rõ hậu quả: ngày lùi và mọi ngày sau đó thiếu doanh thu cho tới khi rebuild ngày đó sau khi ngày kết thúc. |
| 3 | P3 | deploy §4.1 bước 2 `:146-147` | "Khác `0` chưa hẳn là lỗi" làm câu kiểm mất tác dụng. Sau bước 1, đơn chưa huỷ có dòng, tạo ở ngày mở trước hôm nay, đều phải có fact. Nguyên nhân 24 trong 26 đơn trên DB dev đã rõ: tạo sau lượt tổng hợp cuối của ngày đó (vd 29/11: đơn sớm nhất 12:38:13 UTC, fact cuối 12:36:39), là lỗi `mốc + 1` của bản cũ mà bước 1 sửa được. Hai đơn ngày 27/12 chưa rõ. | Đổi thành: sau bước 1, còn đơn ở ngày mở trước hôm nay thì bước 1 chưa xong hoặc có lỗi, chưa lùi. Đơn tạo trong ngày hôm nay hoặc trong kỳ đã chốt thì bình thường. Bỏ "chưa tìm nguyên nhân". |
| 4 | P3 | deploy `:9-10`, §6 `:216` | Dấu hiệu khi quên cờ chưa đúng. Lượt tự động lúc cờ bật chỉ tính lại ô có đơn đã giao và đối soát (`TongHopBaoCaoService.cs:393-396`). Chưa có đơn nào như vậy thì số cũ **đứng yên**, chỉ đơn **mới** không vào. Đơn cũ chỉ bị rút khi ô của nó được tính lại hoặc khi rebuild. Người thấy số cũ còn nguyên dễ kết luận là chưa bị ảnh hưởng. | Sửa: "đơn mới không vào doanh thu; đơn cũ bị rút khi ô được tính lại". §6 thêm dấu hiệu "doanh thu đơn hàng ngừng tăng". |
| 5 | P3 | deploy §4 `:108` | "Bản build ngay trước `WP-32`" không có mã commit. Arch §10 suy đường lùi từ `2d064d97`; production có thể đang chạy bản cũ hơn, khi đó các kết luận về cổng `0011` và bảng kỳ chốt chưa chắc còn đúng. | Ghi `2d064d97`. Thêm: ở §3 bước 2 ghi lại commit đang chạy; khác `2d064d97` thì đối chiếu lại §4 trước khi lùi. |
| 6 | P3 | `docs/ops/REP-001-deploy.md` §2, câu mở đầu | "Mọi khoá có **mặc định đúng** trong code ⇒ chạy được khi không cấu hình" không còn đúng cho cả section: `DonHangTheoMocGiao` mặc định bật, còn production bắt buộc `false`. | Giới hạn câu này ở ba khoá trong bảng, thêm "riêng `Reporting__DonHangTheoMocGiao` phải đặt `false` ở production, xem `REP-002-deploy` §2". |
| 7 | P3 | SRS §0 `:19`, §15.3 hàng v0.24 | Câu tóm tắt đổi "lãi gộp theo **ngày × SKU**" thành "theo **SKU** của kỳ". Khớp code và `D-699`, nhưng là đổi phạm vi mô tả, trong khi v0.24 ghi "chỉ đổi nhãn trạng thái và chữ tả tiến độ". | Thêm vào hàng v0.24 một câu nêu chỗ đổi này và lý do `D-699`, để người ký thấy. |
| 8 | P3 | arch `:4` | Ghi SRS "đang ở v0.23"; cùng commit SRS đã lên v0.24. | Đổi thành v0.24 (v0.24 không thêm chữ cần ký). |
| 9 | P3 | SRS §6 `:606`, `:607` | Còn từ vòng 15: số dòng cũ `ReportAppService.cs:26-393`, `ReportsController.cs:20-133`, "từ `:69`". | Cập nhật, hoặc bỏ số dòng và chỉ giữ tên lớp. |

## Vòng trước (vòng 15, 28/12/2026: DOC-OK, 0 P1, 2 P2, 4 P3)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 15 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (thân lời gọi rebuild thiếu trường) | **đã đóng** — arch §7.4 hàng `D-717` có đủ bốn trường | P2 |
| 2 (gọi lại cùng `reason` thì không chạy gì) | **đã đóng** — cùng hàng, và bảng "Rebuild không về `2`" | P2 |
| 3 (arch §4.2 "repo không đặt khác") | **đã đóng** — `:214` | P3 |
| 4 (SRS §0 "chưa có `AsOfUtc`") | **đã đóng** — v0.24 | P3 |
| 5 (SRS §6 số dòng cũ) | còn — chép lên #9 | P3 |
| 6 (`REP-001-deploy` còn khoá cũ) | **đã đóng** — §2, §4, §7 | P3 |

Nguyên văn vòng 15: `git show 1a23eebc:docs/reviews/REP-002-docreview.md`. Vòng 14: `git show 2ef13fa4:docs/reviews/REP-002-docreview.md`. Vòng 13: `git show 46f9387d:docs/reviews/REP-002-docreview.md`. Vòng 12: `git show cc784d69:docs/reviews/REP-002-docreview.md`. Vòng 11: `git show ffd39434:docs/reviews/REP-002-docreview.md`. Vòng 8, 9, 10: `git show c993fd31:docs/reviews/REP-002-docreview.md`.

Từ vòng 11, `REP-002-arch` được kiểm chung ở tệp này; `docs/reviews/REP-002-arch-docreview.md` giữ kết quả của arch v0.5.

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "ReportingOptions DonHangTheoMocGiao SalesAggregationService RebuildAsync ReportRebuildWorker ReportingAggregationWorker GhiFact"` → `StartRebuildAsync` trả lượt đang ở `0`/`1`; worker chỉ nhận lượt `Queued`.
- `graph: mcp__codegraph__codegraph_explore "BaoDongNgay TinhAsync Xep DonCanXep MocVanDon TuNgayTao XepNgayGhiNhan GiuOMo"` → fact ở kỳ đã chốt giữ nguyên; ngày tạo đã chốt mà fact ở ngày mở thì giữ ở ngày fact.
- `graph: mcp__codegraph__codegraph_explore "ResumeRebuildAsync ClosePeriodAsync ReportAdminAppService ReportingSettingDefinitionProvider ReportingSettingNames ReportingApplicationModule"` → `resume` gọi `YeuCauChayLai`; `0021` chỉ xét cờ.
- `graph: mcp__codegraph__codegraph_explore "Shipment ProviderDeliveredAtUtc ConfirmedAtUtc ConfirmFromReconciliation ApplyProviderEvent ShipmentStatus Delivered"` → `Delivered` = 7, khớp CHECK trên DB dev.

## Không kiểm được

- Chưa ai chạy lùi thật. #1 và #2 suy từ code tại `2d064d97`, không dựng bản đó để chạy.
- Câu kiểm quyền ở §3.1 ra 0 dòng trên DB dev: chưa thấy được kỳ vọng "có `admin`" ở đây. Phần cấp quyền có ca `TC55_seed_cap_GrossMargin_cho_admin__vai_tro_co_Reports_khong_tu_co`.
- DB dev không có dòng lệch nào, nên câu chia nhóm ở bước 3 mới chứng minh được là chạy không lỗi, chưa thấy ra kết quả thật.
- Không gọi API, không chạy build hay test. Khoá `Settings:Reporting.NhipJobPhut` chỉ xác nhận được là Setting này nhận nguồn cấu hình, chưa thử đặt.
- Không đọc toàn văn SRS và arch; phạm vi được giao là phần đổi.

# Review code `REP-002` — báo cáo tổng, vòng 2 — 28/12/2026

VERDICT: PASS

- P1: 0 · P2: 0 · P3: 13 (10 còn lại từ vòng 1, 3 mới)
- Phiên `N319` · WP-32 · hàng `W32-4` bước F5 · vai `rev` · vòng 2, vòng cuối
- Nhánh: `feat/gd3-wp32-bao-cao-lai-gop` · base WP `2d064d97` · vòng 1 đọc tới `cc152e3d` · head `8d56c87b`
- Diff vòng 2: `cc152e3d..HEAD` ở `modules`, `apps`, `test`: 15 tệp, +549/−28 dòng. Không migration, không đổi DTO, `schema.d.ts`, `tools/`, `.github/`
- Vòng 1: [lát A](REP-002-a-review.md) (đường ghi), [lát B](REP-002-b-review.md) (API đọc), [lát C](REP-002-c-review.md) (FE, test); cả ba `CHANGES`, 0 P1
- SRS: `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` v0.23 (§4.2, §5.2.2, §6, §9, §10, §15.3, "Trạng thái triển khai"); `REP-002-arch.md` v0.11 (§4.2, §5.4, §5.5, §6.4, §7.4)

Kết luận dựa trên đọc code, test, testplan và log có sẵn. Tôi không chạy build hay test ở vòng này.
`PASS` không thay cổng G6: xem mục "Chưa kiểm".

## Bốn P2 của vòng 1

| Phát hiện | Trạng thái | Căn cứ |
|---|---|---|
| Lát A #1: bao đóng S lan ngược | **Đóng** (`b5abffda`) | Ngày do bao đóng kéo thêm chỉ nhận đơn đang có fact ở đó, có ngày ghi nhận là ngày đó, hoặc bị kỳ chốt chặn (`BaoDongNgay.cs:113-154`). Ca 3 đơn và 400 đơn nối chuỗi cho S đúng một ngày; đối chứng `NC-N318-3` đỏ rồi xanh |
| Lát A #2: giá vốn duyệt muộn | **Đóng** bằng `D-717`, không thêm code | Câu ở SRS §5.2.2, arch §5.5 và chú thích `ChupGiaVonAsync` đã đúng với code. Runbook arch §7.4 khớp code ở các điểm đã đối chiếu (bên dưới). Hai ca `D717_…` giữ hành vi này |
| Lát B #1: doanh thu và giá vốn đọc hai ảnh dữ liệu | **Đóng** (`b5abffda`) | `gross-margin` và `data-quality` đọc trong một UoW riêng, `RepeatableRead` (`ReportAppService.cs:273-276`, `:327-338`, `:373-380`). Mọi câu đọc chạy xong trong UoW, không trả truy vấn chưa chạy ra ngoài. Ca integration cho lượt tổng hợp thật commit xen giữa: ra `40.000`, cầu nối lệch 0; `NC-N318-4` hạ xuống `ReadCommitted` thì đỏ |
| Lát C #1: khoảng chưa tổng hợp vẫn hiện `0` | **Đóng** (`6a44893b`) | `page.tsx:92-94` bỏ các điểm `0`. Biểu đồ rỗng, không dựng bảng, CSV không có dòng nên nút khoá (`ExportButton.tsx:121`). Ca test dùng đúng dạng dữ liệu server trả (30 điểm `0`); ca thứ hai giữ `0` thật khi đã tổng hợp; `NC-N318-6` đỏ rồi xanh |

graph: `codegraph_explore "BaoDongNgay TinhAsync XepDon ... GetGrossMarginAsync GetDataQualityAsync CongKyChot DocKyDaChotAsync"` -> `TinhAsync` có một bên gọi (`TongHopBaoCaoService`); `DocKyDaChotAsync` (`CongKyChot.cs:62-71`) là câu `SELECT` không khoá, nên không vướng lệnh cấm `REPEATABLE READ` của cổng khoá

graph: `codegraph_explore "Chart alternativeTableId empty RevenueStats RevenueExport ReportRebuildWorker"` -> `Chart` với dữ liệu rỗng trả về sớm, không vẽ link tới bảng `revenue-table` đã bỏ (`Chart.tsx:85-98`)

## Bản sửa có sinh lỗi mới không

Không thấy P1, P2 mới. Các đường đã lần theo:

| Lo ngại | Kết quả |
|---|---|
| Lọc làm mất đơn ở lượt tự động | Không. Đơn mầm vẫn lấy mọi đơn giao hoặc xác nhận trong cả cửa sổ, kể cả ngày đã chốt, và đi thẳng qua `XepDon`. Ô của ngày kéo thêm vẫn nạp đủ đơn có fact hoặc có ngày ghi nhận ở đó trước khi bị ghi đè |
| Lọc làm mất đơn ở lượt gọi tay đẩy được mốc | Không. Ngày được yêu cầu nhận mọi ứng viên; có ca riêng |
| Đơn bị kỳ chốt chặn bị bỏ qua im lặng | Không. Vẫn vào `XepDon` để ném `0011`; có ca riêng |
| Đơn bị loại ở một ngày rồi không được xét lại | Không. Đơn chỉ vào `daXep` trong `XepDon`, nên ngày khác vẫn xét được |
| Rebuild nhiều ngày lan rộng | Không. Mỗi ngày một UoW, ứng viên của ngày yêu cầu chỉ kéo thêm một bước |
| UoW `RepeatableRead` giữ khoá hoặc lỗi tuần tự hoá | Không. UoW chỉ đọc, không gọi cổng khoá nào |
| Bỏ khoá i18n `table.notAggregated` | Không còn chỗ dùng trong `.ts`, `.tsx`; bỏ ở cả vi và en |

## Runbook `D-717` so với code

Khớp: tên trường `fromDate`, `toDate`, `projection`, `reason`; `projection = 0` là `BanHang`; quyền `Reports.Rebuild`; hai trường hợp trả `alreadyRequested = true` (`ReportAdminAppService.cs:103-124`); lời gọi `GET` luôn trả `false`; `status = 2` là `Succeeded`; trần 366 ngày (`KhoangChot.Kiem`); `data-quality` dùng `tuNgay`, `denNgay`.
Câu "gửi nhầm tên trường vẫn được nhận" hợp với code: `Kiem` không chặn ngày `0001-01-01`. Thiếu một nhánh: #11.

## Ảnh `#19` (`D-716` ①(4), `D-718`)

Tôi mở ảnh chuẩn cũ, ảnh chuẩn mới, ảnh khác biệt của đối chứng, và đọc log trong `artifacts/agents/n319-anh/logs/`.

| Điều kiện | Kết quả |
|---|---|
| Chỉ đổi một ảnh; spec và ảnh ở một commit riêng | Đạt: `afa6684e` chỉ có `19-report-revenue.png` và `01-tinh.spec.ts`; thư mục vẫn 236 tệp |
| Không nới ngưỡng, `retries`, `skip`, mask chung | Đạt. Cấu hình so ảnh không đổi trong cả WP |
| Mask đúng phạm vi | Đạt: thêm `report-freshness`; bốn ô tổng che hàng giá trị, nhãn và khung ô vẫn được canh |
| Khẳng định trước khi chụp | Đạt: dòng độ tươi có mặt, *Số cũ* vắng mặt, bốn ô khớp dạng số. `NC-N319-1` đỏ khi ô hiện `—` |
| Đối chứng tắt cờ | Đạt, log khớp testplan §4c: *Đơn hàng* `0` → `45.000` → `0`; *Tổng* `60.000` → `105.000` → `60.000`. Ca `#19` đạt lúc cờ tắt ở cả ngưỡng `0.001` và `0` |
| Hai lượt đạt cách nhau hơn một phút | Đạt: bắt đầu 23:58:22 và 00:00:25, mỗi lượt 1 passed |
| Đối chứng bỏ mask độ tươi ở ngưỡng 0 | Đạt: chỗ khác chỉ nằm đúng dải dòng độ tươi |
| Khác biệt so với ảnh cũ nằm trong danh sách cho phép | Đạt khi nhìn hai ảnh: thêm dòng độ tươi, phần dưới lùi 34 px, bốn hàng giá trị rộng ra. Số đo từng pixel lấy từ testplan, tôi không đo lại |
| Câu "ảnh không canh giá trị số" | Có ở testplan §4c, §5 |

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | SRS v0.23 và arch v0.11 mô tả đúng ba bản sửa và `D-717`. Nhãn trạng thái ở vài hàng SRS còn cũ: #4 |
| B. Tiền, dữ liệu | Công thức tiền không đổi. Lãi gộp và cầu nối nay lấy từ một ảnh dữ liệu |
| C. Bảo mật & tenant | Không đổi `[Authorize]`, không thêm chỗ tắt filter. UoW mới chạy trong ngữ cảnh tenant của request |
| D. Test | Unit 6557/6557 và 148/148 ca integration liên quan (testplan §4); Vitest 605/605. Số ca chỉ tăng. Test ở `423a922e` và `45fdf23f` đã nằm trong lát C; đọc lại, không có thêm phát hiện |

## Phát hiện còn mở

| # | Mức | Vị trí | Phát hiện | Nguồn | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P3 | `modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs:236-239` | Mỗi nhịp quét `TenantId` của bốn bảng; phép gộp một ngày duyệt mọi dòng cho mỗi chứng từ | A #4, chưa sửa | Theo dõi `DurationMs`; ngày có hàng nghìn chứng từ thì gom dòng bằng `ToLookup` |
| 2 | P3 | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:286` | `Reports:0018`, `0021` chưa có câu thông báo trong tệp ngôn ngữ | B #2, chưa sửa | Gộp với nợ của các mã cũ |
| 3 | P3 | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:292-303` | Phân trang SKU trong bộ nhớ, mỗi trang gộp lại cả khoảng; TC-28 chưa đo | B #3, chưa sửa | Đo với dữ liệu một năm trước release |
| 4 | P3 | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md:298`, `:761`, `:793`, `:911`, `:948`, `:1101` | Vẫn ghi `⬜` hoặc "kế hoạch" cho phần đã có code và test: bao đóng S, cổng đọc vận đơn, hàm lãi gộp, TC-84. Bảng đếm TC vì thế cũng cũ | B #4, mới sửa một phần (§6, §9, §10 đã đúng) | `ba` đổi trạng thái khi đóng WP |
| 5 | P3 | `apps/admin-web/components/report/RevenueFilterForm.tsx:81` | Bấm link chỉ đổi query có lúc không đổi màn. Chưa xác nhận là lỗi sản phẩm; có cả ở `order/manage` | C #2 (F1), chưa đo lại | Đo trên bản standalone hoặc Linux; còn lỗi thì mở nợ P2 cho cả Web Admin |
| 6 | P3 | `apps/admin-web/lib/report.ts:116` | Gom theo tháng, khoảng xem dừng trước hôm nay mà vẫn ghi *tạm tính* cho tháng này | C #3, chưa sửa | Chỉ gắn nhãn khi hôm nay cũng nằm trong khoảng đang xem |
| 7 | P3 | `apps/admin-web/lib/report.ts:145` | CSV lãi gộp không mang cảnh báo thiếu phí, *tạm tính* | C #4, chưa sửa | Thêm cột *Ghi chú*. Nên làm trước khi kế toán dùng tệp này |
| 8 | P3 | `apps/admin-web/lib/report.ts:160` | Tỷ lệ lãi gộp trong CSV là số thô, tới 16 chữ số | C #5, chưa sửa | Xuất phần trăm hai số lẻ |
| 9 | P3 | `apps/admin-web/lib/report-gross-margin.test.ts:249` | Tên ca nói cột lãi gộp của hàng SKU là `—` nhưng thân ca không kiểm | C #6, chưa sửa | Thêm khẳng định đó |
| 10 | P3 | `docs/tests/WEB-001-testplan.md:89` | Sau khi sửa `TC-23` chưa chạy trọn `tools/e2e.ps1` | C #7, để run CI của hàng đo | Xem kết quả hai lượt `TC-23` ở run đó trước khi coi nợ là đóng |
| 11 | P3 | `docs/features/reporting/REP-002-arch.md:730` | **Mới.** Runbook chỉ bảo chờ `status = 2`. Lượt rebuild dừng ở `3` (một phần) hoặc `4` (thất bại) thì người vận hành chờ mãi; gọi lại cùng `reason` chỉ nhận `alreadyRequested = true` | `ReportRebuildWorker.cs:175-190`, `RepRunLog.cs:242-255` | Thêm: `3` ⇒ xem lỗi rồi gọi `POST /rebuild/{id}/resume`; `4` ⇒ sửa lỗi rồi gọi lại với `reason` khác |
| 12 | P3 | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:112` | **Mới nhận ra, có từ trước WP-32.** `DaTongHop` là "có dòng nào không". Lọc nguồn *Đơn hàng* khi chưa đơn nào giao xong và đối soát thì màn báo *"Chưa tổng hợp"* dù job đã chạy. Cờ mốc giao bật làm ca này thường gặp hơn. Không có số sai | Đọc code; `D-698`, `D-700` | Phân biệt "chưa chạy" với "chạy rồi, không có chứng từ" bằng mốc tổng hợp của nguồn. Đổi nghĩa trường nên cần sửa SRS trước |
| 13 | P3 | `test/eCommerce.Tests/Reporting/BaoDongNgayTests.cs:246-333` | **Mới.** Bản sửa bao đóng S chỉ có ca trên bộ nạp giả; chưa có ca chuỗi giao hôm trước, đối soát hôm sau chạy qua Host và PostgreSQL. Testplan §3a đã ghi rõ | Testplan §3a | Thêm một ca Host trước khi bật cờ `Reporting:DonHangTheoMocGiao` ở production |

Các mục vòng 1 không còn mở: A #3 (arch §7.4 bước 3 đã ghi chạy migration lúc ít giao dịch và đo số dòng trước); C #8 (diff lớn, không cần làm gì thêm).

## Chưa kiểm

- Chưa có lượt nào chạy trọn bộ integration (1264 là số cộng tay), E2E và 94 ca so ảnh trên head này. Các số đó phải lấy từ run CI của hàng và từ G6 ở `W32-5`.
- Màn doanh thu sau `6a44893b` chưa ai xem trên trình duyệt ở trạng thái chưa tổng hợp; mới có ca render.
- SRS v0.21–v0.23 (có `D-714`, `D-717`) và `REP-001` v0.8–v0.9 còn chờ người và kế toán ký (`docs/inbox/REP-002-cho-nguoi-ky.md`). Đây là điều kiện của release, không phải của code.

## Kết luận

Bốn P2 của vòng 1 đã đóng, mỗi bản sửa code có ca đỏ trên mã cũ. Không có P1, P2 mới. 13 mục P3 không chặn merge.

VERDICT: PASS

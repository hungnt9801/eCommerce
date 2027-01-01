# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.33** (1403 dòng) · `docs/features/reporting/REP-003-arch.md` **v0.30** (1620 dòng), tại `ca2ea35a` |
| Ngày · vòng | 02/01/2027 · **vòng 14** (kiểm nhanh, **chỉ phần sửa sau vòng 13**: lát 10 theo code `D-765`, `D-766`; hợp đồng lát 11 theo `D-767`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Mọi dòng thêm của `git diff 82a7e971..HEAD` ở hai tệp (v0.31 tới v0.33; v0.28 tới v0.30). Thêm SRS dòng 21–25, 90, 496–500, 534–549, 747–758, 875, 916–918, 971, 1099–1105; arch dòng 800–803, 943–975, 1028–1052. **Không đọc toàn văn** (theo yêu cầu). Dòng gốc `D-765`, `D-766`, `D-767`; testplan §34 |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-003`: DAT. `kiem-link-tai-lieu.ps1`: PASS, 0 tham chiếu chết |

Kết quả: **0 P1 · 1 P2 · 9 P3**.

- **Lát 11 code được từ tài liệu.** Hợp đồng `IWarehouseNameLookup`, route `warehouses`, quyền, hai cột tệp và danh sách ca có sẵn phải sửa đều khớp `D-767`, `D-766` (3) và code. Sửa #1 trước khi `qa` viết ca (v), vì làm đúng chữ thì ca đó đỏ trên code đúng.
- **Lát 10 khớp code đã commit.** Job chỉ đếm, quyền của hai route xuất, hợp đồng drift, cột và bố cục tệp đều đúng; chỉ lệch một câu chữ ở #6.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So SRS §6.1, §6.2, §8.2, §9, §10, TC-24, TC-44, Q37, §15.4 #19–#22 với nhau và với arch §6.3, §6.4, §9.1, §9.2. Tìm `report:export`, `DonChiTietChiDem`, "xoá chi tiết", "mã định danh": chỉ còn ở câu ghi rõ là đã bỏ hoặc là hôm nay | #1, #5 |
| D2 chéo tài liệu / code / D-xx | So từng ý `D-765` (1)–(8), `D-766` (1)–(5), `D-767` (1)–(4). So với `DonChiTietNgayService.cs`, `ReportDetailRetentionWorker.cs`, `ReportAdminAppService.cs:471-606`, `DoiChieuBaoCaoService.cs:187-211`, `TepTonKho.cs`, `TepHieuSuatKenh.cs`, `XlsxDonGian.cs`, `ReportsController.cs:158-178`, `InventoryTurnoverReportsController.cs`, `WarehouseAppService.cs`, `StockDocument.cs:19`, `ChannelHubChannelDirectory.cs`. Tên lớp `WarehouseNameLookup`, `[DependsOn]` và `ProjectReference` đủ để ABP tự đăng ký | #2, #3, #4, #6, #7 |
| D3 cơ chế thực thi | Lát 11: quyền có ca (i), (ii); kho đã ngừng có (iii), (v); trần 1000 có (vii); dòng bộ lọc có (vi); cấm `/api/app/warehouse` có `D-767` ⑥ (iv) ở F1. Lát 10: "không xoá" có `TC34_iii_iv_*` | 0 phát hiện |
| D4 SQL chạy được | Không có khối `sql` trong phần sửa | không có khối sql |
| D5 test/probe/tệp có thật | Mở `Rep003TonKhoDocAppServiceTests`, `Rep003TuoiTonAppServiceTests`, `Rep003Lat10Tests`, `Rep003XuatTepHttpTests`, `RepBatBienTests`, `Wp08BaoCaoTests`, `ReportingCongKyChot*Tests` (`.XuatTep`, `.Drift`, `.DonChiTiet`, `.TonKho`): mọi ca được nhắc có thật. Các giá trị arch nói phải đổi (6 route, `daQuet` = 4, danh sách tham số, `CotTon`) đúng như code. Không thấy ca nào khác sẽ đỏ vì lát 11 | 0 phát hiện |
| D6 nhãn tin cậy | So số đo lát 10 (7306/7306; 1488/1489; 13/13; 38/38) với testplan §34.2, §34.3: khớp. Hai tệp đều ghi lát 10 chưa đóng | #5 |
| D7 14 quy tắc + đối chiếu Nhanh | Danh sách kho rỗng, đọc hỏng, id lạ đều nói rõ làm gì. Hàng `D-182`, `D-184` ở mục đối chiếu Nhanh đã sửa theo code | #8, #9, #10 |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "InventoryTurnoverReportsController InventoryTurnoverReportAppService ExportAsync TepTonKho IChannelDirectory GetShopsAsync ChannelHubChannelDirectory"` | `ExportAsync` đòi đúng hai quyền, đọc trong một `DocChungAnhAsync`, có nhánh trả về sớm khi kỳ chưa kết thúc (`:246-250`) như arch §6.4 nói. Constructor chỉ có hai ca test dựng tay, đúng hai tệp arch liệt kê |
| G2 | `graph: codegraph_explore "DonChiTietNgayService ReportDetailRetentionWorker ReportAdminAppService GetDriftAsync DoiChieuBaoCaoService"` | Service dùng repository chỉ đọc, không có lệnh xoá. `GetDriftAsync` theo đúng thứ tự kiểm, khoá 2 giây và trần 200 dòng |
| G3 | `graph: codegraph_explore "WarehouseAppService GetListAsync Warehouse StockLedgerReportReader IStockLedgerReportReader IWarehouseDirectory TongHopBaoCaoService"` | `WarehouseAppService` đòi `Inventory.Default`, xếp Ordinal trong bộ nhớ; `Warehouse` là `FullAuditedAggregateRoot`, `IMultiTenant`, đúng arch §6.3 |
| G4 | `graph: codegraph_explore "TepTonKho DongTong Dung BoLoc DocTepXlsx TieuDe Bang TC24_tep_ton_kho"` | Dòng "Tổng" của tệp tồn kho không có ô RunId, còn tệp kênh thì thêm `null` (#1) |
| G5 | `graph: gitnexus context "InventoryTurnoverReportAppService"` | Không tìm thấy ký hiệu (chỉ mục cũ). Kết luận dựa vào G1 tới G4 và đọc tệp |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | SRS TC-24 (i) `:939`; arch §9.1 ca (v), §6.4 "Tệp tồn kho: cột kho" `:1000` | Ca đòi mỗi dòng, **kể cả "Tổng"**, đủ số ô như hàng tiêu đề, còn arch bảo dòng "Tổng" chỉ **thêm một ô trống**. Hôm nay dòng này đã thiếu một ô: 10 ô, tiêu đề 11 (`TepTonKho.cs:94-123` không thêm ô RunId; ca `D766_iii_*` chỉ đòi `<=`). Thêm đúng một ô thì thành 11 và 12, nên ca viết đúng chữ sẽ **đỏ trên code làm đúng arch** | Chọn một: arch ghi dòng "Tổng" thêm **hai** ô trống, một ở "Tên kho", một ở RunId, như `TepHieuSuatKenh.cs:158`; hoặc sửa chữ của ca thành "không dòng nào dài hơn tiêu đề, số của dòng 'Tổng' nằm đúng cột". Cũng ghi ca này kiểm trên kết quả `TepTonKho.Dung`, vì `XlsxDonGian` không ghi ô `null` ra tệp |
| 2 | P3 | arch đầu tệp `:4` | Ghi SRS v0.32; bản hiện tại là v0.33. Lỗi này lặp lại từ vòng 13 | Sửa thành v0.33 |
| 3 | P3 | SRS §6.1 "API tuổi tồn" `:498` | Dẫn `InventoryTurnoverReportAppService.cs:165-323`; sau lát 10 đoạn này đã dời: `GetAgingAsync` ở `:172`, `TongTuoiTonAsync` ở `:309-376` | Sửa số dòng như arch §6.4 đã làm |
| 4 | P3 | SRS §13 hàng `reporting_projection_failed_total` `:875` | Hàng vừa sửa ở v0.32 còn dẫn `ReportAdminAppService.cs:653-656`, `:552-565`; code nay ở `DoiChieuBaoCaoService.cs:359` (`mismatch`), `:263` (`resolved`). Cùng hàng còn ghi "⬜ lát `7b`" cho `missing_history`, mã đó đã có (`PhanDoiChieuDemHieuSuatKenh.cs:68`) | Sửa hai chỗ dẫn và đổi nhãn |
| 5 | P3 | SRS §6.1 "API drift", "Tệp xuất XLSX"; §11 "Job dọn dữ liệu" | Gắn ✅ cho lát 10, lát **chưa đóng** (cả bộ integration chưa xanh sau lần sửa), trong khi tuổi tồn của lát 9c, đã đóng, chỉ gắn 🔶. Người đọc tưởng lát 10 chắc hơn lát 9c | Đổi thành 🔶 tới khi có một lượt cả bộ integration xanh |
| 6 | P3 | SRS §6.1 "Kỳ tồn kho chưa kết thúc" `:534` | Ghi kỳ chưa tổng hợp và kỳ không khớp bộ lọc có **câu riêng**. Code chỉ phân biệt khi không có bộ lọc: có bộ lọc mà kỳ chưa tổng hợp thì tệp vẫn ghi "Không có dòng nào khớp bộ lọc" (`TepTonKho.cs:43-48`; tệp kênh cũng vậy, `TepHieuSuatKenh.cs:56-61`) | Ghi đúng như code, hoặc giao `be` sửa ở lát 11 (đang chạm đúng tệp này): hỏi kỳ có dòng nào không trước khi chọn câu |
| 7 | P3 | arch §6.3 gạch đầu dòng "Cấm" `:963` | Không nhắc `RptDimStores`, bảng của chính Reporting đã có mã và tên kho. BR-REP-003-001 nói chỉ đọc `Rpt*`, nên `be` dễ chọn bảng này. Bảng chỉ có kho từng xuất hiện trong dòng bán, và `Code`, `Name` có thể trống (`DanhMucChieu.cs:84-98`, `TongHopBaoCaoService.cs:797-815`), nên sẽ thiếu kho mà không ai biết | Thêm vào danh sách cấm kèm lý do đó |
| 8 | P3 | SRS TC-56 (viii); arch §9.1 (viii) | Còn từ vòng 12 #1, vòng 13 #7: bảng ca không nhắc `ReadModelBeforeChannelReport`. Ca và đối chứng âm đã có thật | Thêm một ý vào (viii): kỳ chốt thiếu ảnh ⇒ `true`; kỳ chốt có ảnh, hoặc kỳ mở thiếu ảnh ⇒ `false` |
| 9 | P3 | arch §6.4 bước 1 `:1041` | Còn từ vòng 12 #4, vòng 13 #8: chưa nói phải kiểm ngày xem có ảnh **trước**. Code đã làm đúng (`InventoryTurnoverReportAppService.cs:200`) | Thêm bước 0 theo code |
| 10 | P3 | SRS §10 "Tuổi tồn"; arch §9.2 F2b | Còn từ vòng 12 #8, vòng 13 #9: `Total` trống vì lượt đêm chưa ghi xong, hoặc vì lọc mã hàng lạ, thì màn chỉ hiện "—" mà không có lý do. Chỉ chạm F2b | Thêm câu *"không có số tồn ngày {DenNgay} với bộ lọc này"* trước khi làm F2b |

## Không kiểm được

- Không build, không chạy test: một bộ integration đang chạy ở worktree khác. Kết quả xanh/đỏ lấy từ testplan, không tự xác nhận. #1 suy ra từ việc đếm ô trong code, chưa chạy.
- `check:mermaid` không chạy; phần sửa không có sơ đồ.
- Phần còn lại của hai tệp không soát, gồm các P3 còn treo của vòng 11.
- Không kiểm màn hình: F1 tới F4 chưa có code.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 13 (01/01/2027, SRS v0.30, arch v0.27 — DOC-OK: 0 P1, 1 P2, 8 P3)

Kiểm nhanh, chỉ cách đọc tuổi tồn và số đo lát 9c (`D-763`, `D-764`).

| # vòng 13 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (lần đo trước release không đòi lượt đầu của tiến trình ở bộ 365 ngày) | đã đóng — ca Đ4 ở arch §10 K14, §11; SRS §6.1 | P2 |
| 2 (K14: "gấp đôi" không nói của bao nhiêu) | đã đóng — arch §10 K14 | P3 |
| 3 (arch đầu tệp ghi sai bản SRS) | đã sửa ở v0.28, lặp lại ở v0.30 (chép lên #2) | P3 |
| 4 (người ký chọn A/B mà thiếu hai điều đã biết) | đã đóng — SRS §15.4 #18 | P3 |
| 5 (`git revert f4ff996e` xoá cả dấu vết phiên) | đã đóng — arch §6.4 "Lùi" | P3 |
| 6 (hàng 9c dẫn handover chưa có) | đã đóng — arch §9.1 ghi số tại chỗ | P3 |
| 7 (TC-56 (viii) thiếu `ReadModelBeforeChannelReport`) | còn (chép lên #8) | P3 |
| 8 (bước 1 thiếu bước kiểm ngày xem trước) | còn (chép lên #9) | P3 |
| 9 (`Total` trống không có lý do trên màn) | còn (chép lên #10) | P3 |

### Vòng 12 (01/01/2027, SRS v0.28, arch v0.25 — DOC-OK: 0 P1, 2 P2, 6 P3)

Kiểm trước khi code lát 9c, chỉ phần tuổi tồn.

| # vòng 12 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (không ca nào kiểm `ReadModelBeforeChannelReport` của `aging`) | ca test đã có; chữ trong bảng ca còn thiếu (vòng 13 #7, nay #8, hạ P3) | P2 |
| 2 (chữ ký `TinhTuoiTon`; ca (v) phải chạy trên PostgreSQL với hai kho chung SKU) | đã đóng — arch §6.4 có chữ ký; `TC56_v_*` chạy trên PostgreSQL, hai kho chung SKU, 261 ngày | P2 |
| 3 (hai ca unit của lát 9a đỏ khi thêm method) | đã đóng — ca đã sửa (testplan §31) | P3 |
| 4 (bước 1 thiếu bước kiểm ngày xem trước) | còn (vòng 13 #8, nay #9) | P3 |
| 5 (hàm thuần "ném" gì, không có ca) | đã đóng — `ArgumentOutOfRangeException`, `Tinh__so_am__nem` | P3 |
| 6 (`EXPLAIN` chạy trên bộ nào) | đã đóng — testplan §31.3, §32.3 | P3 |
| 7 (đầu tệp SRS dẫn arch v0.24) | đã đóng — dẫn v0.27 | P3 |
| 8 (`Total` trống không có lý do trên màn) | còn (vòng 13 #9, nay #10) | P3 |

### Vòng 11 (30/12/2026, SRS v0.15, arch v0.7 — DOC-OK: 0 P1, 2 P2, 12 P3)

Kiểm trước lát 4b, phần đổi theo `D-740`. Đối chiếu `D-740`: ý (1)–(6) và ⑥ đều khớp, trừ cách đếm ở #4. "Chưa kiểm lại" nghĩa là ngoài phạm vi vòng 12 tới 14, không phải còn lỗi.

| # vòng 11 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (SRS hứa L3 chạy từ 04:30, arch không cho bắt đầu sau 05:00) | đã đóng — SRS §4.2 hàng L3 `:231` | P2 |
| 2 (gauge khi lượt trễ hạn: SRS và arch viết ngược nhau) | SRS v0.16 ghi đã sửa (`:1226`); chưa kiểm lại | P2 |
| 3 (khung giờ chỉ kiểm một lần, không nói có kiểm lại sau khi chờ khoá) | chưa kiểm lại; arch `:271` nay nhắc "hai lần kiểm khung" | P3 |
| 4 (cách đếm tenant "chưa chạy" ở `Warning` gộp) | đã đóng — arch §5.3 `:271` | P3 |
| 5 (thiếu ca cho `lock_timeout_total` ở pha 2 và bước lập tập ngày) | chưa kiểm lại | P3 |
| 6 (lỗi trước pha 1 có ghi dòng `Failed` không) | chưa kiểm lại | P3 |
| 7 (tenant không có bút toán nhận tập 30 ngày mỗi đêm) | chưa kiểm lại | P3 |
| 8 (đầu tệp SRS dẫn arch v0.5) | đã đóng ở v0.16; lặp lại ở vòng 12 #7, nay đã đóng | P3 |
| 9 (hàng `4a` ghi "chưa commit") | SRS v0.16 ghi đã sửa (`:1226`); chưa kiểm lại | P3 |
| 10 (lát 2 ghi "xong" khi bộ integration đầy đủ chưa chạy) | chưa kiểm lại | P3 |
| 11 (thân SRS còn "chờ ký" cho thứ đã ký) | phần tuổi tồn đã đóng ở §6.1; vòng 13 còn thấy một chỗ ("`D-725` ký hoặc bỏ riêng", đã ký ở `D-733`); phần khác chưa kiểm lại | P3 |
| 12 (thứ tự lùi bản ở SRS §11) | chưa kiểm lại | P3 |
| 13 (`RefundAmount`; A5 trỏ nhầm; "không phải phản hồi API"; "đúng 200 dòng") | chưa kiểm lại | P3 |
| 14 (số dòng `ReportRebuildWorker.cs:191-200` đã cũ) | còn ở vòng 12 — SRS `:151`, `:825`; chưa kiểm lại từ vòng 13 | P3 |

### Vòng 10 (29/12/2026, SRS v0.14, arch v0.5 — DOC-OK: 0 P1, 1 P2, 9 P3)

| # vòng 10 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (lát 9c, F2b còn ghi chờ chữ ký) | đã đóng — arch §9.1 hàng 9c, §13 | P2 |
| 2 (thân SRS còn "chờ ký" cho thứ đã ký) | còn (chép lên vòng 11 #11) | P3 |
| 3 (ca 4 của `D-738` thiếu bước chèn lượt) | đã đóng — arch §9.1 | P3 |
| 4 (hạn chờ khoá 3205 ở nhánh công tắc) | đã đóng — arch §10 | P3 |
| 5 (thứ tự lùi bản ở SRS §11) | còn (chép lên vòng 11 #12) | P3 |
| 6 (`D-737` không có trong arch) | đã đóng — arch §3.2, §9.1 hàng 4b | P3 |
| 7 (TC-46 (i) không thuộc lát nào) | đã đóng — arch §9.1 hàng 4a | P3 |
| 8 (đầu tệp arch ghi SRS v0.13) | đã đóng — arch v0.7 | P3 |
| 9 (lát 2 ghi "xong") | còn (chép lên vòng 11 #10) | P3 |
| 10 (bốn mục còn từ vòng 9) | còn (chép lên vòng 11 #13) | P3 |

### Vòng 9 (29/12/2026, v0.12 — DOC-OK: 0 P1, 2 P2, 6 P3)

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (quên rebuild `BanHang` vẫn chốt được kỳ) | đã đóng — v0.13, §15.4 A#10 (a) | P2 |
| 2 (đổi giá vốn đã duyệt không đổi lãi gộp) | đã đóng — v0.13, §15.4 A#10 (b) | P2 |
| 3 (dòng tuổi tồn không nói bỏ phần đã ký) | đã đóng — §15.4 B#12 | P3 |
| 4 (câu mở đầu và phần C thiếu ý) | đã đóng — §15.4 | P3 |
| 5–8 (`RefundAmount`; §1 A5; "không phải phản hồi API"; "đúng 200 dòng") | còn (chép lên vòng 11 #13) | P3 |

### Vòng 8 (28/12/2026, v0.10 — DOC-CHANGES: 1 P1, 2 P2, 6 P3)

| # vòng 8 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (tiền hoàn tính theo ngày gửi lệnh, có ca mất hẳn) | đã đóng — `D-729`, `D-730` | P1 |
| 2 (SRS hứa 0 đồng mà không so giá trị tồn) | đã đóng — `D-728` | P2 |
| 3 (ngày dời thuộc kỳ khác đã chốt làm L2 đứng) | đã đóng — bảng năm ca §4.2 (4), TC-45 (viii)(ix) | P2 |
| 4–9 | đã đóng | P3 |

### Vòng 4–7 (20/12/2026)

Vòng 4: 2 P1, 5 P2, 14 P3; vòng 5: 3 P2, 10 P3; vòng 6: 2 P2, 3 P3; vòng 7: 1 P2, 5 P3 — **tất cả đã đóng**
(NFR-013 đóng về thiết kế, chưa đo).

### Vòng 1–3 (24/11/2026)

Vòng 1: 13 phát hiện (2 P1, 7 P2, 4 P3); vòng 2: 1 P2 + 2 P3; vòng 3: 2 P3 — **tất cả đã đóng** trước v0.5.

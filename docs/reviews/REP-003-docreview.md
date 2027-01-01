# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/REP-003-arch.md` **v0.34** (1788 dòng) · `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.35** (1405 dòng), bản chưa commit trên nền `bdbece7d` |
| Ngày · vòng | 02/01/2027 · **vòng 16** (kiểm nhanh, chỉ phần sửa sau vòng 15, trước code lát `8c`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ `git diff` của hai tệp và `decisions.md` (`D-770`); arch 770–935 (§5.7.4), 630–642, 1740, 1786–1788; SRS 815, 826, 845, 891, 1215, 1270; dòng gốc `D-755`, `D-768` (đầu tới ⑥). **Không đọc toàn văn** (theo yêu cầu) |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-003`: DAT. `kiem-link-tai-lieu.ps1`: PASS, 0 tham chiếu chết |

Kết quả: **0 P1 · 0 P2 · 3 P3**.

- **`be` bắt đầu `8c` được về mặt tài liệu.** Cả ba phát hiện chặn của vòng 15 (#1, #2, #3) đã đóng đúng. Điều kiện (2) ở §5.7.4 (`D-756`, người chọn ngưỡng) vẫn phải xét lại ngay trước khi code; vòng này không xét điều đó.
- **Bốn ca (C)–(F) dựng được** trên code và hạ tầng test hiện có; đối chứng âm của từng ca sẽ đỏ đúng chỗ nêu. Chưa chạy, suy từ đọc code.
- **Bảng khẳng định cũ → mới khớp `D-770`** cả năm dòng, không dòng nào là nới test.
- **Ba P3 còn lại không chặn.** #1 là câu ở SRS §12 được hỏi: lệch chữ, không làm sai số.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So luật "mỗi đoạn một bộ so mới" với §5.6 và `BalanceRescanned`; so luật `SoLech > 0` với `Gon`, `GhiKetQuaAsync`, trần 200 dòng, công tắc §10; so định nghĩa `RecomparedDays` với ca (A), (B), (C) | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | `GiaVonTheoKhoang.cs:19-53`, `BoSoTonKhoNgay.cs:76-160`, `DoiChieuDem.cs:160-179`, `:218-229`, `TapNgayDoiChieu.ChiaDoanLien`, `GhiDongLechAsync`, `ClosePeriodAsync:245-354`, `KhoangChot.KiemConLechChuaXuLy`, `InventoryTurnoverReportAppService.cs:204-213`: đúng như tài liệu dẫn. Năm trường log mới ở SRS §13 khớp bảng log của arch | #1, #2, #3 |
| D3 cơ chế thực thi | Ba hành vi không có ca ở vòng 15 nay có (C), (E), (F); luật `SoLech > 0` có (D). Mỗi ca có đối chứng âm | 0 phát hiện |
| D4 SQL chạy được | Phần sửa không thêm khối lệnh nào | Không có khối mới |
| D5 test/probe/tệp có thật | `NgayDaLechAsync`, `GieoHoaDonAsync`, `DangChoKhoaAsync`, `Cong.KhiChot`, `Cong.LoiGoi`, `SoCai.LanQuetSoDu`, `GieoKyDaChot`: có. Khẳng định ở `RepVanHanhAppServiceTests.DoiChieuTonNgay.cs:682-684`, `:874`, `:879` đúng chữ. Ba chỗ dựng `DoiChieuBaoCaoService` đúng tệp. Hai ca integration đòi đúng đuôi câu log và dấu phẩy sau `BalanceRescanned`: thứ tự arch ghi giữ được cả hai. Bộ lọc NC-126 `~B1_DurationMs` vẫn bắt tên ca mới | 0 phát hiện |
| D6 nhãn tin cậy | Ước lượng năm tới sáu phút ghi rõ "suy từ số đo lẻ, chưa đo ghép"; log SRS §13 ghi "chưa code" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Nhánh `409`, `0014` mới đều có mã và `lyDo`. Mục đối chiếu Nhanh không đổi | 0 phát hiện |

### Bốn ca mới, dựng được không

| Ca | Kết luận | Căn cứ |
|---|---|---|
| (C) hai đoạn rời nhau | Được | Dùng chung bộ so: đoạn đầu nạp giá vốn dài 1 ngày, ngày thứ ba `Lay` đọc vị trí 2 ⇒ `IndexOutOfRangeException`. Chỉ `BoSoTonKhoNgay` gọi `GetBalancesAsync` nên đếm đúng ba lần |
| (D) lệch mà dòng mở vừa bị đóng | Được | Ba dòng lệch `BanHang` dùng cùng khoá `«phép chiếu»:«ngày»`, hoá đơn thứ hai lệch cả ba loại nên trùng khoá cũ. `GieoHoaDonAsync` không ghi sổ cái nên không rơi vào `409`. Chốt kỳ đọc dòng mở trước khoá, lúc lượt tay chưa commit ⇒ thấy đủ ba dòng |
| (E) đổi ở mọi lần đọc | Được | Kỳ một ngày: đọc, so, đọc, so, đọc, so, đọc: bốn lần đọc, ba lượt so. `LoiGoi` chỉ ghi `"chot"` khi xin khoá |
| (F) điều kiện chốt vừa đổi | Được | Kiểm rẻ thấy kỳ giao khoảng ⇒ không so; `KhiChot` mở lại kỳ kia ⇒ dưới khoá không còn chồng lấn. Bấm lại: dòng kỳ còn trong kho giả được dùng lại theo `IdempotencyKey`, chốt được |

Lưu ý cho `qa`, không phải lỗi tài liệu:

- (C): ngày mốc của bộ ca là 15/09/2026 nên ngày giữa của kỳ ba ngày là Chủ nhật, cuối kỳ tuần. Phải gọi `GieoVongQuayAsync` cho ngày đó, như `B1_ky_hai_ngay__…`; thiếu thì nhận `0014`.
- (F): lý do mở lại kỳ phải đủ 20 ký tự, nếu không `MoLai` ném ngay trong `KhiChot`.

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "ReportAdminAppService ClosePeriodAsync NenQuetTruocAsync KhoangChot KiemConLechChuaXuLy DoiChieuBaoCaoService ChuanBiChotKyAsync GhiDongLechAsync"` | Mỗi lệch hôm nay là dòng đang mở hoặc dòng vừa chèn, nên luật `SoLech > 0` chỉ chặt thêm: đúng. `ClosePeriodAsync` là một UoW có giao dịch, mở từ đầu hàm (#1) |
| G2 | `graph: codegraph_explore "BoVanHanh CongKyChotGhiLai KhiChot LoiGoi GiuDeChotAsync NgayDaLechAsync TapNgayDoiChieu ChiaDoanLien TaoBoSo"` | `ChiaDoanLien`, `TaoBoSo` có sẵn, L3 đang dùng đúng cách arch yêu cầu |
| G3 | `graph: codegraph_explore "BoSoBanHang SoDoiChieu SoBanHang ChonDongDong BoSoVongQuay DocVongQuay BoSoHieuSuatKenh BoSoTonKho trạng thái giữa các ngày"` | Bốn bộ so kia không có trường nào giữ số liệu giữa các ngày; `DocVongQuay` chỉ nhớ ngưỡng. Khoá lệch `BanHang` chỉ gồm phép chiếu và ngày |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | SRS §12 "Ngoại lệ có chủ" `:845` | Ghi lát `8c` "đưa phần so ra trước **giao dịch** giữ khoá". Arch §5.7.4 so **trong chính** giao dịch của `ClosePeriodAsync`, trước lúc xin khoá. Làm theo chữ SRS thì phần so mở giao dịch riêng, thêm một kết nối suốt lượt so, đúng điều arch cấm. Xếp P3 vì số chốt vẫn đúng (`D-755` (3) cho phép cả hai cách), và arch nói rõ, có lý do | `ba` đổi thành: "đưa phần so ra **trước lúc xin khoá, vẫn trong cùng giao dịch**; lưu, đếm, băm, `DaChot` làm sau khi có khoá". Sửa cùng commit với code `8c` là đủ |
| 2 | P3 | SRS §12 hàng "Chốt kỳ đếm dòng lệch mở" `:826` | Vẫn nói chốt kỳ chỉ dựa vào phép **đếm trong DB**. Sau `8c` còn thêm luật "lượt này còn thấy lệch thì `0014`", hiện chỉ có ở hàng `:815`. Người đọc riêng hàng này dễ gỡ luật mới vì tưởng thừa | Thêm một câu: "⬜ Sau `8c`: kết quả so của chính lượt này còn lệch thì cũng `0014`, dù DB không còn dòng mở (hàng 'Số báo cáo đổi trong lúc chốt kỳ đang so')" |
| 3 | P3 | SRS §8.2 #8 `:686`; §12 `:826`; §13 NFR-013 `:868` | Còn từ vòng 15 #12: số dòng code đã cũ. SRS v0.35 ghi rõ sẽ sửa sau khi code `8c`, hợp lý vì `8c` còn dời các dòng này. Hàng `:826` cũng cũ (`:269-280`, nay `:322-341`) | Sửa sau commit 2, gồm cả `:826` |

## Không kiểm được

- Không build, không chạy test. Kết luận về (C)–(F) và hai ca log suy từ đọc code và hạ tầng test.
- Thời gian so lại khi các ngày đổi xen kẽ chưa ai đo; arch đã ghi như vậy.
- Không xét lại `D-756`; dòng đó vẫn chờ người.
- `check:mermaid` không chạy; phần sửa không có sơ đồ.
- Phần còn lại của hai tệp không soát, gồm các P3 còn treo của vòng 11.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 15 (02/01/2027, SRS v0.34, arch v0.33 — DOC-CHANGES: 1 P1, 2 P2, 12 P3)

Kiểm trước code lát `8c`, chỉ phần sửa sau vòng 14.

| # vòng 15 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (so lại nhiều đoạn bằng một bộ so ⇒ lỗi 500) | đã đóng — arch §5.7.4: mỗi đoạn một bộ so mới, cấm dùng chung; ca (C) | P1 |
| 2 (kỳ vẫn chốt dù lượt so vừa thấy lệch) | đã đóng — arch §5.7.4 bước 5, `TongSoLech`; ca (D); SRS §12 `:815` | P2 |
| 3 (ba hành vi mới không có ca) | đã đóng — ca (C), (E), (F), kèm đối chứng âm | P2 |
| 4 (hai ca log có khẳng định sai theo thiết kế) | đã đóng — bảng cũ → mới ở §5.7.4, `D-770`, `AQ18` | P3 |
| 5 (`ChonDongDong`; ba chỗ dựng `DoiChieuBaoCaoService`) | đã đóng — §5.7.4, §9.1 khối "Lát 8c" | P3 |
| 6 (`RecomparedDays` chưa rõ) | đã đóng — bảng log §5.7.4, ca (B) có số mong đợi | P3 |
| 7 (§10, §11 chỉ đúng tới trước `8c`) | đã đóng — bốn chỗ có phần "Sau `8c`" | P3 |
| 8 (SRS §12 dẫn ca đã bị thay) | đã đóng — `D-768`, `D-769` ⑥, (C)–(F); §15.4 #15 | P3 |
| 9 (SRS §13 hàng log thiếu trường) | đã đóng — năm trường mới, bỏ `PreLockBalanceMs`, nghĩa mới của bốn phần | P3 |
| 10 (SRS trỏ arch v0.32) | đã đóng — v0.34 ở cả hai chỗ | P3 |
| 11 (hai gạch đầu dòng dính nhau ở §6.1) | đã đóng | P3 |
| 12 (số dòng code cũ ở §8.2 #8, NFR-013) | còn, hoãn có lý do (chép lên #3) | P3 |
| 13 (TC-56 (viii) thiếu `ReadModelBeforeChannelReport`) | đã đóng — SRS TC-56, arch §9.1 (viii) | P3 |
| 14 (§6.4 bước 1 thiếu bước kiểm ngày xem trước) | đã đóng — khớp `InventoryTurnoverReportAppService.cs:204-213` | P3 |
| 15 (`Total` trống không có lý do trên màn) | đã đóng — SRS §10, arch §9.2 F2b | P3 |

### Vòng 14 (02/01/2027, SRS v0.33, arch v0.30 — DOC-OK: 0 P1, 1 P2, 9 P3)

Kiểm nhanh, chỉ lát 10 theo code (`D-765`, `D-766`) và hợp đồng lát 11 (`D-767`).

| # vòng 14 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (dòng "Tổng" của tệp tồn kho thiếu ô, ca đòi đủ ô) | đã đóng — arch §6.4, `TepTonKho.cs:129` | P2 |
| 2 (arch đầu tệp ghi sai bản SRS) | đã đóng ở v0.32 | P3 |
| 3 (số dòng "API tuổi tồn") | đã đóng — SRS v0.34 | P3 |
| 4 (số dòng và nhãn của `reporting_projection_failed_total`) | đã đóng — SRS v0.34 | P3 |
| 5 (✅ cho lát 10 khi chưa đóng) | đã đóng — lát 10 đã đóng, integration 1493/1493 | P3 |
| 6 (câu "chưa tổng hợp" khi có bộ lọc) | đã đóng — code `eb735709`, cờ `kyCoSo` | P3 |
| 7 (không cấm lấy tên kho từ `RptDimStores`) | đã đóng — arch §6.3 | P3 |
| 8 (TC-56 (viii) thiếu `ReadModelBeforeChannelReport`) | đã đóng ở vòng 16 | P3 |
| 9 (bước 1 thiếu bước kiểm ngày xem trước) | đã đóng ở vòng 16 | P3 |
| 10 (`Total` trống không có lý do trên màn) | đã đóng ở vòng 16 | P3 |

### Vòng 13 (01/01/2027, SRS v0.30, arch v0.27 — DOC-OK: 0 P1, 1 P2, 8 P3)

Kiểm nhanh, chỉ cách đọc tuổi tồn và số đo lát 9c (`D-763`, `D-764`).

| # vòng 13 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (lần đo trước release không đòi lượt đầu của tiến trình ở bộ 365 ngày) | đã đóng — ca Đ4 ở arch §10 K14, §11; SRS §6.1 | P2 |
| 2 (K14: "gấp đôi" không nói của bao nhiêu) | đã đóng — arch §10 K14 | P3 |
| 3 (arch đầu tệp ghi sai bản SRS) | đã đóng ở vòng 15 | P3 |
| 4 (người ký chọn A/B mà thiếu hai điều đã biết) | đã đóng — SRS §15.4 #18 | P3 |
| 5 (`git revert f4ff996e` xoá cả dấu vết phiên) | đã đóng — arch §6.4 "Lùi" | P3 |
| 6 (hàng 9c dẫn handover chưa có) | đã đóng — arch §9.1 ghi số tại chỗ | P3 |
| 7 (TC-56 (viii) thiếu `ReadModelBeforeChannelReport`) | đã đóng ở vòng 16 | P3 |
| 8 (bước 1 thiếu bước kiểm ngày xem trước) | đã đóng ở vòng 16 | P3 |
| 9 (`Total` trống không có lý do trên màn) | đã đóng ở vòng 16 | P3 |

### Vòng 12 (01/01/2027, SRS v0.28, arch v0.25 — DOC-OK: 0 P1, 2 P2, 6 P3)

Kiểm trước khi code lát 9c, chỉ phần tuổi tồn.

| # vòng 12 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (không ca nào kiểm `ReadModelBeforeChannelReport` của `aging`) | đã đóng — ca test đã có; chữ trong bảng ca bổ sung ở vòng 16 | P2 |
| 2 (chữ ký `TinhTuoiTon`; ca (v) phải chạy trên PostgreSQL với hai kho chung SKU) | đã đóng — arch §6.4 có chữ ký; `TC56_v_*` chạy trên PostgreSQL, hai kho chung SKU, 261 ngày | P2 |
| 3 (hai ca unit của lát 9a đỏ khi thêm method) | đã đóng — ca đã sửa (testplan §31) | P3 |
| 4 (bước 1 thiếu bước kiểm ngày xem trước) | đã đóng ở vòng 16 | P3 |
| 5 (hàm thuần "ném" gì, không có ca) | đã đóng — `ArgumentOutOfRangeException`, `Tinh__so_am__nem` | P3 |
| 6 (`EXPLAIN` chạy trên bộ nào) | đã đóng — testplan §31.3, §32.3 | P3 |
| 7 (đầu tệp SRS dẫn arch v0.24) | đã đóng — dẫn v0.27 | P3 |
| 8 (`Total` trống không có lý do trên màn) | đã đóng ở vòng 16 | P3 |

### Vòng 11 (30/12/2026, SRS v0.15, arch v0.7 — DOC-OK: 0 P1, 2 P2, 12 P3)

Kiểm trước lát 4b, phần đổi theo `D-740`. Đối chiếu `D-740`: ý (1)–(6) và ⑥ đều khớp, trừ cách đếm ở #4. "Chưa kiểm lại" nghĩa là ngoài phạm vi vòng 12 tới 16, không phải còn lỗi.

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

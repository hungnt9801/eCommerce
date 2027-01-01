# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.30** (1343 dòng) · `docs/features/reporting/REP-003-arch.md` **v0.27** (1551 dòng), tại `82a7e971` |
| Ngày · vòng | 01/01/2027 · **vòng 13** (kiểm nhanh, **chỉ phần sửa theo `D-763`, `D-764`**: cách đọc tuổi tồn và số đo lát 9c) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ `git diff d14c1915~1 HEAD` của hai tệp (v0.29, v0.30; v0.26, v0.27). Thêm SRS dòng 714–717, 811, 815, 1077, 1170; arch dòng 990–1064, 1248–1287, 1364–1425. **Không đọc toàn văn** (theo yêu cầu). Dòng gốc `D-745`, `D-762`, `D-763`, `D-764`; testplan §31, §32 |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-003`: DAT. `kiem-link-tai-lieu.ps1`: PASS, 0 tham chiếu chết |

Kết quả: **0 P1 · 1 P2 · 8 P3**.

- **Cách đọc khớp code.** Hai câu đọc, năm khoảng ngày, chặn dưới `tu180`, lọc kho và SKU, một ảnh dữ liệu: SRS §6.1, arch §6.4 và `TongTuoiTonAsync` nói cùng một điều.
- **Số đo khớp testplan §32.3.** Không chỗ nào ghi "đạt cho release", ghi số lúc máy rảnh, hay dùng ước tính 3–5 giây như số đo.
- **Lát 9c được ghi đúng là chưa đóng.** Không phát hiện nào chặn đóng lát. #1 nên sửa trước lần đo trước release.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So SRS §6.1, §6.2, TC-56, §15.4 #18, "Trạng thái triển khai" với nhau; so arch §6.4, §9.1, §10 K14, §11, §13 AQ13 với nhau. Tìm chỗ còn nói "ba câu đọc", "theo lô", "câu (c)": chỉ còn ở phần ghi rõ là bản cũ và ở dòng lịch sử | #1, #2 |
| D2 chéo tài liệu / code / D-xx | So từng ý `D-763` (1)(3)(4)(5), `D-764` (1)–(6) với hai tệp. So với `InventoryTurnoverReportAppService.cs:165-323`, `:584-591`, `TinhTuoiTon.cs`. Từ `f4ff996e` tới `HEAD` không có commit nào chạm `modules/`, `src/`, `shared/`, nên số đo còn dùng được | #3, #4 |
| D3 cơ chế thực thi | "Cấm đọc theo lô" có TC-56 (xi), NC-420; chặn dưới `tu180` có (xii), NC-421; mốc `< tu180` có NC-422; `>= TuNgay` có NC-405, NC-406. Ngưỡng giây đo tay, tài liệu có ghi | #1, #7 |
| D4 SQL chạy được | Không có khối `sql`. Lệnh `git revert f4ff996e`: xem nội dung commit, không chạy | #5 |
| D5 test/probe/tệp có thật | Mở `ReportingCongKyChotHostTests.TuoiTon.cs`: có (xi), (xii) và mọi ca được nhắc; đếm theo hàng dữ liệu ra đúng 23. Ca cũ không đổi giá trị mong đợi (`git diff 047fb230 HEAD -- test/`). Bảng bằng chứng của testplan có đủ 15 dòng làm lại | #6 |
| D6 nhãn tin cậy | So từng số ở arch §6.4, §10, §11 và SRS §15.4 #18 với testplan §31.2, §32.3: khớp | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Ngưỡng có số và cách đo; luật loại đợt nói rõ làm gì khi không còn đợt nào. Hàng `D-725` ở mục đối chiếu Nhanh đã sửa theo code | #8, #9 |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "InventoryTurnoverReportAppService GetAgingAsync TuoiTon BoTinhTuoiTon snapshot history"` | `GetAgingAsync` → `TongTuoiTonAsync` → `TinhTuoiTon.Moc`, `Tinh`, `Cong`; `InventoryTurnoverReportAppService` là bên gọi sản phẩm duy nhất, đúng arch §6.4. Mã trả về có hai câu đọc số, không còn vòng lô |
| G2 | `graph: gitnexus context "TongTuoiTonAsync"` | Không tìm thấy ký hiệu (chỉ mục chưa có code mới). Kết luận dựa vào G1 và `Read` |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | arch §10 K14, §11 `:1414`; SRS §6.1 "Chặn release" | Lần đo trước release gồm Đ1 và Đ3, nhưng Đ3 chỉ chạy bộ **181 ngày**, còn Đ1 (365 ngày) không đòi là lượt đầu của tiến trình. Hai số xấu nhất (21,2 và 18,8 giây) đều là lượt đầu ở 181 ngày; **lượt đầu ở 365 ngày chưa ai đo và không lần đo nào đòi**. Lần đo trước release có thể đạt, rồi cửa hàng có một năm dữ liệu mở màn lần đầu sau khi khởi động lại thì vượt 30 giây và lỗi, đúng ca K14 cảnh báo | Arch §11 và K14 thêm ca: bộ 2 (365 ngày), lượt dữ liệu đầu tiên của tiến trình. SRS §6.1 dẫn theo. Chỉ thêm ca đo nên không trái `D-764` (5); không phải đo lại để đóng lát |
| 2 | P3 | arch §10 K14, câu đầu | "Lịch sử dài gấp đôi **sẽ** vượt 30 giây" không nói gấp đôi của bao nhiêu. Số gốc 21,2 giây là 181 ngày, mà 365 ngày đã đo và lớn nhất 11,7 giây. Hàng đợi xem lại thì ghi "khoảng hai năm", "**có thể** vượt" | Ghi "có thể vượt" và nói rõ mốc: lượt đầu của tiến trình ở khoảng một năm, lượt thường ở khoảng hai năm trở lên, đều chưa đo |
| 3 | P3 | arch đầu tệp `:4` | Ghi SRS v0.29; bản hiện tại là v0.30 | Sửa thành v0.30 |
| 4 | P3 | SRS §15.4 #18 (c) | Người ký được mời chọn A hoặc B mà không được báo hai điều đã biết ở K14: thời gian **tăng dần** theo độ dài lịch sử, và quá 30 giây thì màn **báo lỗi** chứ không chỉ chậm. Chọn A "5 giây" cho bản đầu dễ tưởng là mức giữ được mãi | Thêm một câu: *"Dữ liệu càng dài thì màn càng chậm; lần nào quá 30 giây thì màn báo lỗi, phải lọc hẹp lại hoặc thử lại"* |
| 5 | P3 | arch §6.4 "Lùi" `:1063` | `git revert f4ff996e` không chỉ lùi câu đọc: commit đó còn sửa `agents/state/phien-gd3-3.json` và `docs/agents/bang-phien-gd3-3.md`, nên revert xoá cả dấu vết phiên N339, và dễ xung đột khi phiên đóng đã sửa hai tệp này | Ghi: revert rồi giữ nguyên hai tệp trạng thái phiên, chỉ lấy phần `InventoryTurnoverReportAppService.cs` |
| 6 | P3 | arch §9.1 hàng 9c `:1167` | "Số đo ở handover N339": tệp đó chưa có, và handover cũ bị xếp loại lịch sử ngay khi có bản mới. Hàng 9a, 9b ghi số ngay tại chỗ | Khi bộ integration xong, ghi thẳng số ca, số bỏ qua, thời gian và commit vào hàng 9c của arch và SRS, như 9a, 9b |
| 7 | P3 | SRS TC-56 (viii); arch §9.1 (viii) | Còn từ vòng 12 #1, **hạ từ P2**: bảng ca vẫn không nhắc `ReadModelBeforeChannelReport`. Ca và đối chứng âm đã có thật (`TC56_viii_ReadModelBeforeChannelReport`, NC-409, NC-410), nên chỉ còn thiếu chữ | Thêm một ý vào (viii): kỳ chốt thiếu ảnh ⇒ `true`; kỳ chốt có ảnh, hoặc kỳ mở thiếu ảnh ⇒ `false` |
| 8 | P3 | arch §6.4 bước 1 | Còn từ vòng 12 #4: chưa nói phải kiểm ngày xem có ảnh **trước**. Code đã làm đúng (`InventoryTurnoverReportAppService.cs:194-205`) | Thêm bước 0 theo code |
| 9 | P3 | SRS §10 "Tuổi tồn" `:716`; arch §9.2 F2b | Còn từ vòng 12 #8: `Total` trống vì lượt đêm chưa ghi xong, hoặc vì lọc mã hàng lạ, thì màn chỉ hiện "—" mà không có lý do. Chỉ chạm F2b | Thêm câu *"không có số tồn ngày {DenNgay} với bộ lọc này"* trước khi làm F2b |

## Không kiểm được

- Không build, không chạy test, không đo lại: một bộ integration đang chạy tách rời. Kết quả xanh/đỏ và số giây lấy từ testplan, không tự xác nhận.
- Không chạy lại `EXPLAIN` ở arch §6.4. Không thử `git revert`.
- `check:mermaid` không chạy; phần sửa không có sơ đồ.
- Phần còn lại của hai tệp không soát, gồm các P3 còn treo của vòng 11.
- Ngoài tài liệu, chỉ để biết: chú thích ở `ReportingCongKyChotHostTests.TuoiTon.cs:224` còn nói "câu đọc thứ ba", câu đó không còn.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 12 (01/01/2027, SRS v0.28, arch v0.25 — DOC-OK: 0 P1, 2 P2, 6 P3)

Kiểm trước khi code lát 9c, chỉ phần tuổi tồn.

| # vòng 12 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (không ca nào kiểm `ReadModelBeforeChannelReport` của `aging`) | ca test đã có; chữ trong bảng ca còn thiếu (chép lên #7, hạ P3) | P2 |
| 2 (chữ ký `TinhTuoiTon`; ca (v) phải chạy trên PostgreSQL với hai kho chung SKU) | đã đóng — arch §6.4 có chữ ký; `TC56_v_*` chạy trên PostgreSQL, hai kho chung SKU, 261 ngày | P2 |
| 3 (hai ca unit của lát 9a đỏ khi thêm method) | đã đóng — ca đã sửa (testplan §31) | P3 |
| 4 (bước 1 thiếu bước kiểm ngày xem trước) | còn (chép lên #8) | P3 |
| 5 (hàm thuần "ném" gì, không có ca) | đã đóng — `ArgumentOutOfRangeException`, `Tinh__so_am__nem` | P3 |
| 6 (`EXPLAIN` chạy trên bộ nào) | đã đóng — testplan §31.3, §32.3 | P3 |
| 7 (đầu tệp SRS dẫn arch v0.24) | đã đóng — dẫn v0.27 | P3 |
| 8 (`Total` trống không có lý do trên màn) | còn (chép lên #9) | P3 |

### Vòng 11 (30/12/2026, SRS v0.15, arch v0.7 — DOC-OK: 0 P1, 2 P2, 12 P3)

Kiểm trước lát 4b, phần đổi theo `D-740`. Đối chiếu `D-740`: ý (1)–(6) và ⑥ đều khớp, trừ cách đếm ở #4. "Chưa kiểm lại" nghĩa là ngoài phạm vi vòng 12 và 13, không phải còn lỗi.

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
| 11 (thân SRS còn "chờ ký" cho thứ đã ký) | phần tuổi tồn đã đóng ở §6.1; còn một chỗ ở SRS `:1077` ("`D-725` ký hoặc bỏ riêng", đã ký ở `D-733`); phần khác chưa kiểm lại | P3 |
| 12 (thứ tự lùi bản ở SRS §11) | chưa kiểm lại | P3 |
| 13 (`RefundAmount`; A5 trỏ nhầm; "không phải phản hồi API"; "đúng 200 dòng") | chưa kiểm lại | P3 |
| 14 (số dòng `ReportRebuildWorker.cs:191-200` đã cũ) | còn ở vòng 12 — SRS `:151`, `:825`; chưa kiểm lại ở vòng 13 | P3 |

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

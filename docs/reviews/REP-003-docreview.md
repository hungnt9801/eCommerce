# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.28** (1336 dòng) · `docs/features/reporting/REP-003-arch.md` **v0.25** (1494 dòng), bản chưa commit |
| Ngày · vòng | 01/01/2027 · **vòng 12** (kiểm nhanh trước lát 9c, **chỉ phần tuổi tồn**) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | SRS dòng 1–14, 412–535, 705–716, 741, 813, 905, 909, 921, 1166, 1192, 1320–1326; arch dòng 3–7, 940–1035, 1110–1141, 1218–1253, 1322–1375, 1446, 1494. **Không đọc toàn văn** (theo yêu cầu). Dòng gốc `D-725`, `D-733`, `D-762` |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-003`: DAT. `kiem-link-tai-lieu.ps1`: PASS, 0 tham chiếu chết |

Kết quả: **0 P1 · 2 P2 · 6 P3**.

- **`be` code lát 9c được.** Công thức, biên nhóm, khoảng ngày của ba câu đọc và cách tìm `TuNgay` khớp nhau giữa `D-762`, SRS và arch. Mười ca (i)–(x) tính tay đều ra đúng số ghi trong bảng.
- **Nên thêm hai ca trước khi `qa` viết** (#1, #2). Thiếu chúng thì một cờ sai, hoặc câu cộng lượng nhập sai, vẫn xanh.
- **Ca sẵn có của lát 9a sẽ đỏ khi thêm method** (#3). Đó không phải lỗi code mới; lệnh giao lát nên báo trước.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So arch §6.4 (bảng ca, biên, hai cờ, bước 1, bước 2) với §9.1 và §11; so SRS §6.1 với §6.2, §10, TC-56, §15.4 #18. Tính tay (i)–(x), gồm khoảng `[max(TuNgay, D−180), D]` và `[TuNgay, D−181]` | #2, #4 |
| D2 chéo tài liệu / code / D-xx | So từng ý (1)–(6) và ⑥ của `D-762` với hai tệp; so với `InventoryTurnoverReportAppService.cs`, controller, `RptInventoryDailySnapshot`, `TinhTonNgay`. Arch thêm điều kiện kho cho lô của câu (c) và ca (x) so với `D-762`, có ghi rõ | #3, #7 |
| D3 cơ chế thực thi | Với mỗi luật ở khối "Tuổi tồn", tìm ca sẽ đỏ khi vi phạm | #1, #2, #5 |
| D4 SQL chạy được | Phần tuổi tồn không có khối `sql`. Các số `EXPLAIN` ở arch §6.4 chưa chạy lại | #6 |
| D5 test/probe/tệp có thật | Mở `ReportInventoryDailyWorker.cs:344-348`, `DocVongQuay.cs:164-190`, `InventoryTurnoverReportAppService.cs:412-418`, `:424-431`, `ReportingCongKyChotHttpTests.TonKho.cs:20`, `ReportingCongKyChotHostTests.TonKhoDoc.cs:403`, hai index của bảng ngày: đều đúng chỗ | 0 phát hiện |
| D6 nhãn tin cậy | "Chưa code", "chưa đo", "TẠM CHỐT" có ở mọi chỗ nhắc `aging` | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Số lượng `decimal`; ngưỡng 1 s và 30 s có cách đo; nhánh không có số ghi rõ trả gì. Mục đối chiếu Nhanh không thuộc phạm vi vòng này | #8 |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "InventoryTurnoverReportAppService IInventoryTurnoverReportAppService InventoryTurnoverReportsController RepInventoryDaily RepInventoryMovementDaily"` | Năm `GET`, chưa có `aging`; năm lớp trang kế thừa `InventoryReportPageDto`. Đọc tiếp cả tệp app service: `GanCoChungAsync` tính cả hai cờ phí, đúng lý do arch cấm gọi |
| G2 | `graph: codegraph_explore "RptInventoryDailySnapshot BoGhiTonKhoNgay GhiNgayAsync TinhTonNgay TapNgayTonKho"` | Bảng ngày có đủ `ReceiptQty`, `TransferInQty`, `ReturnQty`, `ClosingOnHand`; mỗi cặp có số dư đầu hoặc phát sinh là một dòng, nên chuỗi ngày liền của tenant tìm được bằng một cặp |
| G3 | `graph: codegraph_explore "StockMovementType QuantityDelta cancel stock document reversal movement HuyAsync ApplyMovement StockMovementDirection"` | Ba cột nhập lấy từ `Receipt`, `TransferIn`, `CustomerReturn`, đúng với câu "khách trả thì tính lại từ đầu" |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | SRS TC-56 `:921`; arch §9.1 "Ca của lát 9c" (viii) | `ReadModelBeforeChannelReport` của `aging` có luật riêng (chỉ xét **ngày xem**) nhưng không ca nào kiểm. Ca (viii) chỉ kiểm `HasOpenMismatch`; TC-40 kiểm cờ này ở `daily-snapshots`. `be` để cờ luôn `false`, hoặc xét cả khoảng `[TuNgay, D]`, thì mọi ca vẫn xanh. Màn sẽ không báo được "kỳ đã chốt trước khi có báo cáo này" | Thêm vào (viii): D thuộc kỳ `DaChot`, tenant không có ảnh ngày D ⇒ `true`, `Total` trống; D thuộc kỳ `DaChot`, có ảnh nhưng lọc SKU lạ ⇒ `false`; D thuộc kỳ mở, không có ảnh ⇒ `false`. Đối chứng âm: luôn trả `false` ⇒ đỏ |
| 2 | P2 | SRS TC-56 `:921` cột loại ca; arch §6.4 hàng công thức `:961` và "Bước 2", §9.1 (v) | Ca (v) là ca duy nhất giữ câu "kết quả trùng với trừ từng ngày", nhưng tài liệu chỉ bắt buộc PostgreSQL thật ở (ii) và không nói `TinhTuoiTon` nhận gì. Hàng công thức đọc như hàm nhận từng ngày nhập; bước 2 cấm nạp từng ngày nên hàm chỉ nhận được tổng theo nhóm. Viết (v) ở mức unit thì test phải **tự** chia nhóm, và không chạm câu `GROUP BY` lẫn câu (c). Gộp sai giữa hai kho cùng SKU vẫn xanh, vì (i)–(iv) không có ca nào như vậy | Arch ghi chữ ký: nhận tồn và năm tổng nhập của một cặp, trả sáu số. (v) chạy trên PostgreSQL thật qua `GetAgingAsync`: ít nhất hai kho **chung SKU**, lịch sử dài hơn 181 ngày, có cặp còn dư sau (b); so với cách trừ từng ngày viết trong test |
| 3 | P3 | arch §9.1 hàng 9c và dòng "Mở rộng sang route thứ sáu"; SRS TC-56 (ix) | Hai ca unit của lát 9a sẽ đỏ, tài liệu không nhắc. `Rep003TonKhoDocAppServiceTests.cs:98` ghim 5 route. `:112-126` duyệt mọi method của interface và đọc thuộc tính `Items`; `InventoryAgingDto` không có `Items` nên ca đó ném `NullReferenceException`, và số đã quét ghim là 3 | Hàng 9c thêm: `qa` sửa hai ca đó thành 6 route, đọc kiểu lồng trong `Total` khi không có `Items`, số đã quét là 4. Không thêm `Items` vào DTO để ca xanh |
| 4 | P3 | arch §6.4 bước 1 | Ba bước không nói phải kiểm ngày D có ảnh **trước**. D đứng trước ngày ảnh đầu tiên của tenant thì bước 2 không có ngày nào, bước 3 không có ngày thiếu để hỏi, và `TuNgay` dễ thành ngày ảnh đầu tiên, tức lớn hơn `DenNgay`. Ca (vi) "ngày chưa có ảnh" không nói là ngày nào nên có thể không chạm ca này | Thêm bước 0: cả tenant không có ảnh ngày D (kể cả bảng trống) ⇒ trả ngay `TuNgay` = `DenNgay` = D. Ca (vi) kiểm cả ngày trước ảnh đầu tiên lẫn ngày trống ở giữa |
| 5 | P3 | arch §6.4 bảng ca, hàng "Hàm thuần nhận tồn âm"; SRS §6.1 `:490` | "Ném" nhưng không nói ném gì và không ca nào kiểm. Kẹp về `0` thì mọi ca vẫn xanh | Ghi loại ngoại lệ (đề xuất `ArgumentOutOfRangeException`, vì DB đã có CHECK nên đây là lỗi lập trình). Thêm một ca unit |
| 6 | P3 | arch §9.1 dòng "Kiểm SQL do EF sinh"; §11 "Cách đo" | "Còn `Seq Scan` là chưa đạt" chỉ có nghĩa trên bảng lớn: với vài chục dòng của ca thường, PostgreSQL luôn quét bảng. Dòng này đòi cả tenant trống lẫn tenant có giá trị, còn bộ đo ở §11 chỉ gieo tenant trống | Ghi: chạy `EXPLAIN` trên bộ đo của §11 sau `ANALYZE`; bộ đo gieo thêm một tenant có giá trị |
| 7 | P3 | SRS dòng "Phiên bản" `:11` | Dẫn `REP-003-arch` v0.24; bản khớp là v0.25 | Sửa thành v0.25 |
| 8 | P3 | SRS §10 "Tuổi tồn"; arch §9.2 F2b | Từ 0 giờ tới khi lượt đêm ghi xong, mở màn không chọn ngày (mặc định hôm qua) sẽ ra "—" mà không có lý do: `PeriodNotEnded = false`, cờ kỳ chốt tắt. Lọc SKU lạ cũng vậy. Không chặn 9c, chỉ chạm F2b | Thêm một câu cho mọi trường hợp `Total` trống còn lại: *"không có số tồn ngày {DenNgay} với bộ lọc này"* |

## Không kiểm được

- Chưa build, chưa chạy test; lát 9c chưa có code.
- Không chạy lại các phép `EXPLAIN` ở arch §6.4. Tốc độ thật của `GET aging` chưa ai đo.
- `check:mermaid` không chạy; phần tuổi tồn không có sơ đồ.
- Phần còn lại của hai tệp không soát ở vòng này, gồm các P3 còn treo của vòng 11.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 11 (30/12/2026, SRS v0.15, arch v0.7 — DOC-OK: 0 P1, 2 P2, 12 P3)

Kiểm trước lát 4b, phần đổi theo `D-740`. Đối chiếu `D-740`: ý (1)–(6) và ⑥ đều khớp, trừ cách đếm ở #4. "Chưa kiểm lại" nghĩa là ngoài phạm vi vòng 12, không phải còn lỗi.

| # vòng 11 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (SRS hứa L3 chạy từ 04:30, arch không cho bắt đầu sau 05:00) | đã đóng — SRS §4.2 hàng L3 `:231` | P2 |
| 2 (gauge khi lượt trễ hạn: SRS và arch viết ngược nhau) | SRS v0.16 ghi đã sửa (`:1226`); chưa kiểm lại | P2 |
| 3 (khung giờ chỉ kiểm một lần, không nói có kiểm lại sau khi chờ khoá) | chưa kiểm lại; arch `:271` nay nhắc "hai lần kiểm khung" | P3 |
| 4 (cách đếm tenant "chưa chạy" ở `Warning` gộp) | đã đóng — arch §5.3 `:271` | P3 |
| 5 (thiếu ca cho `lock_timeout_total` ở pha 2 và bước lập tập ngày) | chưa kiểm lại | P3 |
| 6 (lỗi trước pha 1 có ghi dòng `Failed` không) | chưa kiểm lại | P3 |
| 7 (tenant không có bút toán nhận tập 30 ngày mỗi đêm) | chưa kiểm lại | P3 |
| 8 (đầu tệp SRS dẫn arch v0.5) | đã đóng ở v0.16; nay lặp lại với v0.24 (#7) | P3 |
| 9 (hàng `4a` ghi "chưa commit") | SRS v0.16 ghi đã sửa (`:1226`); chưa kiểm lại | P3 |
| 10 (lát 2 ghi "xong" khi bộ integration đầy đủ chưa chạy) | chưa kiểm lại | P3 |
| 11 (thân SRS còn "chờ ký" cho thứ đã ký) | phần tuổi tồn đã đóng (§6.1 dẫn `D-733`); phần khác chưa kiểm lại | P3 |
| 12 (thứ tự lùi bản ở SRS §11) | chưa kiểm lại | P3 |
| 13 (`RefundAmount`; A5 trỏ nhầm; "không phải phản hồi API"; "đúng 200 dòng") | chưa kiểm lại | P3 |
| 14 (số dòng `ReportRebuildWorker.cs:191-200` đã cũ) | còn — SRS `:151`, `:825` vẫn dẫn số dòng đó; ngoài phạm vi vòng 12 | P3 |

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

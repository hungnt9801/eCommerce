# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/REP-003-arch.md` **v0.5** (856 dòng) · `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.14** (1215 dòng) · `docs/features/reporting/rep-001-read-model-job-tong-hop.md` **v0.12** (1244 dòng); bản chưa commit trên `b415db78` |
| Ngày · vòng | 29/12/2026 · **vòng 10** (chỉ phần vừa đổi) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ `git diff -- docs/features/reporting/`; arch dòng 90–232, 600–640, 700–740, 810–830; SRS dòng 1078–1127 và các dòng nhắc công tắc, ngày tương lai, chữ ký. **Không đọc lại toàn văn** (theo yêu cầu; vòng 9 đã đọc hết v0.12). Dòng gốc `D-732`…`D-739`; biên bản 29/12/2026 |
| Máy | `check-feature-doc.ps1 -WP14`: `rep-001` DAT, `rep-003` DAT. `kiem-link-tai-lieu.ps1`: PASS, 0 tham chiếu chết |

Kết quả: **0 P1 · 1 P2 · 9 P3**.

- **§4.4 của arch đúng với code**, kể cả các số dòng được trích.
- **§10 và bảng ca của lát 4a làm theo được**, khớp `D-738`. Còn hai chỗ cần ghi rõ: #3, #4.
- **Phần ghi "đã ký" không rộng hơn quyết định.** Lệch theo chiều ngược lại: vài chỗ còn ghi "chờ ký" cho thứ đã ký (#1, #2).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Tìm "chưa ký", "chờ ký", "người ký lại" trong ba tệp, so với dòng đầu tệp; so §4.4 với §3.2, §10 với §4.1 và §9.1 | #1, #2, #8 |
| D2 chéo tài liệu / code / D-xx | So §4.4 với `KhungLuotChay`, `BoGhiBanHang`, `BoGhiTonKho`, `CongKyChot`; so §5.1, §9.1, §10 từng ý với `D-738`, `D-739`; so câu ghi chữ ký với `D-732`, `D-733`, `D-735` và biên bản | #5, #6 |
| D3 cơ chế thực thi | Mô phỏng: tắt công tắc khi lượt chưa có hoặc đã có checkpoint; bật lại rồi gọi cùng lý do; lùi bản khi còn dòng lệch mở; nhánh công tắc trả về giữ `Queued` | #3, #4, #7 |
| D4 SQL chạy được | Phần đổi không có khối `sql`. Câu kiểm lượt `Queued`/`Running` có `Projection ≥ 2` (§10 bước 3) chạy trong `BEGIN … ROLLBACK`: 0 dòng | 0 phát hiện |
| D5 test/probe/tệp có thật | Ba tên ca được nhắc đều có thật. TC-07 (e) khớp `ReportingCongKyChotHostTests.LuotChet.cs:628-680`. Hai migration có tệp và đã có trong `__EFMigrationsHistory` của DB dev; bốn bảng mới tồn tại | 0 phát hiện |
| D6 nhãn tin cậy | So bảng "Trạng thái triển khai" với testplan và luật điểm xanh ở arch §9 | #9 |
| D7 14 quy tắc + đối chiếu Nhanh | Khoá nêu tên, mã lỗi có thật, mỗi nhánh công tắc có kết quả. Mục đối chiếu Nhanh không đổi | #4 |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "KhungLuotChay ReportRebuildWorker XuLyMotLuotAsync IBoGhiO BoGhiBanHang BoGhiTonKho GhiNgayAsync ChayKhoangAsync ChupTonKhoAsync"` | Khung làm bước (0), (1), (7) ở `KhungLuotChay.cs:103-115`; hai bộ ghi cũ bỏ qua `kyChot`, tự xin 3201 lại (`TongHopBaoCaoService.cs:267`, `:284`), chỉ `BanHang` xin 3202 (`:268`); thiếu bộ ghi thì ném trước pha 1 (`:67-69`); công tắc tắt thì giữ `Queued` (`ReportRebuildWorker.cs:115-121`) |
| G2 | `graph: codegraph_explore "ReportAdminAppService StartRebuildAsync ResumeRebuildAsync … KhoangChot KiemDaKetThuc NgayHomNay LaTrungDuyNhat"` | Chỗ đặt kiểm `D-739` đúng như §5.1 tả: cạnh `:102-106`, trước `TimTheoKhoaAsync` `:112`. Cùng lý do thì trả lại lượt cũ, kể cả lượt `Failed` |
| G3 | `graph: codegraph_explore "DonLuotChet DonTatCaAsync DonCuaLanAsync … ReopenPeriodAsync GiuDeChotAsync … KhoangChot.Kiem"` | Chốt kỳ và mở lại kỳ đều xin 3201 độc quyền (`ReportAdminAppService.cs:270`, `:363`), nên câu "hai lần đọc ra cùng danh sách" đúng |

Ngoài ra đọc `RepRunLog.cs:153-313`: `BatDau` rồi `ThatBai` hoặc `MotPhan` trong một UoW là chuyển trạng thái hợp lệ, `MotPhan` giữ `CheckpointDate`.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | arch §9.1 hàng 9c `:637`; §13 `:826` | Cột "Chặn bởi" của lát 9c vẫn ghi "**chữ ký người cho `D-725`**", §13 vẫn ghi 9c và F2b "chờ chữ ký". Người đã ký ở `D-733`. Bảng này là chỗ xếp thứ tự lát, nên người làm theo sẽ dừng 9c và F2b hoặc hỏi lại câu đã trả lời | Hàng 9c: đổi thành "9a (`D-725` đã ký ở `D-733`)". §13: ghi đã ký ngày 29/12/2026, không còn câu nào chặn lát thi công |
| 2 | P3 | SRS §1 `:90`, `:91`; §6.1 `:415`; §13 `:757`; §15.1 `:1045`, `:1046`, `:1048`, `:1049` | Thân tài liệu còn ghi "chờ ký", "người ký lại", trong khi dòng đầu tệp và §15.4 ghi đã ký. Dòng `:415` còn dặn "không ký thì KHÔNG tạo method này" cho API tuổi tồn | Đổi thành "đã ký 29/12/2026 (`D-732`)", riêng `:415` dẫn `D-733`. Giữ chữ TẠM CHỐT ở các dòng `D-xx` |
| 3 | P3 | arch §9.1, bảng bốn ca, ca 4 | Ca 4 ghi "tắt công tắc, chạy một nhịp" mà không nói phải có sẵn lượt `Queued`. Không chèn trước thì ca xanh dù code chưa làm gì, và câu "cả bốn ca đỏ" ở đối chứng âm sai | Thêm: chèn sẵn một lượt `Rebuild` `Queued` có `Projection ≥ 2`, chưa có checkpoint |
| 4 | P3 | arch §10, gạch đầu dòng `D-738` | Không nói hạn chờ khoá 3205 và kết quả khi hết hạn. §3.2 chỉ định hai hạn: bước dọn 2 giây, chủ lượt `ChoKhoaGhiGiay`; nhánh này không thuộc bên nào. "Bận ⇒ để nhịp sau" mới chỉ nói về khoá Redis | Ghi hạn chờ dùng cho nhánh này; hết hạn ⇒ dòng vẫn `Queued`, log `Warning`, nhịp sau thử lại |
| 5 | P3 | SRS §11 hàng Rollback `:690` | Ghi "tắt công tắc trước, rồi kiểm … không còn dòng lệch mở", còn arch §10 nay bắt xử lý dòng lệch **trước khi** tắt. Người chỉ đọc SRS sẽ tắt rồi mới thấy dòng lệch và phải bật lại. Không mất dữ liệu, vì arch bước 4 có đường gỡ | Thêm vào hàng Rollback: xử lý hết dòng lệch mở trước khi tắt, theo thứ tự ở `REP-003-arch` §10. Chỉ là chữ của runbook, không đổi yêu cầu đã ký |
| 6 | P3 | arch §9.1 hàng 4b; "Quyết định nền" `:6` | `D-737` giao lát 4b thêm `lock_skipped_total` ở pha 1 và sửa hàng pha 1 ở §3.2, nhưng arch không nhắc `D-737` ở đâu. Người làm 4b theo bảng sẽ bỏ sót | Thêm `D-737` ⑥ vào cột test của 4b và vào danh sách quyết định nền |
| 7 | P3 | arch §9.1 hàng 4a | TC-46 (i) (rebuild thay ô `REP-003`, không đụng bảng doanh thu) không nằm ở lát nào. Testplan §5 thì ghi là việc của 4a | Thêm TC-46 (i) vào hàng 4a |
| 8 | P3 | arch `:4`, `:6`, `:7`; §13 `:826` | Đầu tệp còn ghi SRS v0.13 (nay v0.14) và "người ký lại cùng phần chênh SRS", ngay dưới câu ghi người đã ký v0.4 | Sửa số bản; câu chữ ký ghi: G2 đã ký cho v0.4, phần v0.5 thêm (`D-738`, `D-739`) là TẠM CHỐT, duyệt theo lô trước release |
| 9 | P3 | SRS "Trạng thái triển khai", hàng lát `2` | Ghi "xong", nhưng arch §9 đòi lát có migration phải chạy **toàn bộ** bộ integration, và testplan §5 ghi bộ đó chưa chạy | Ghi "code xong, chờ bộ integration đầy đủ" cho tới khi có số đo; có số rồi thì ghi số |
| 10 | P3 | SRS §1 `:88`; §5.2 `:323`; §6.2 `:501`; §12 `:723`; TC-16 `:820` | Các mục #5–#8 của vòng 9 chưa sửa: `RefundAmount` bị gộp vào "mọi cột tiền"; A5 trỏ nhầm §7.2 (đúng là §7.4); "không phải phản hồi API"; câu "đúng 200 dòng" và thiếu ca `D-730` ⑥ | Sửa trước lát 5 và 7a, là hai lát dùng tới các dòng này |

## Đối chiếu chữ ký

| Chỗ ghi | Quyết định | Kết luận |
|---|---|---|
| `rep-001` dòng đầu: người ký `v0.8` (`D-735`), `v0.9`–`v0.11` (`D-732`), còn nợ `D-578` (5) | `D-735` ①②, `D-732` ①②(4), biên bản hai bảng | Khớp |
| `rep-001` §3.3, §6.2, §12: "`D-712`, TẠM CHỐT; người ký chữ này ở `D-732`" | `D-732` ②(3): chữ ký không đổi dòng TẠM CHỐT sang ĐÃ CHỐT | Khớp |
| `rep-003` dòng đầu: ký phần đổi so với `v0.8`, gồm tuổi tồn, cho phép code | `D-732`, `D-733` | Khớp; có dẫn điều kiện trước release |
| `rep-003` §15.4: các dòng `D-xx` còn duyệt theo lô trước release | `D-732` ②(3) | Khớp |
| arch dòng đầu: người ký v0.4, v0.5 chỉ áp `D-738`, `D-739` | `D-732` ①; hai dòng sau là TẠM CHỐT (DEC) | Khớp; không ghi v0.5 đã được ký |

## Không kiểm được

- Chưa build, chưa chạy test (theo yêu cầu, integration đang chạy nền). Kết luận về code dựa trên đọc code.
- Hành vi `D-738`, `D-739` chưa có code (lát 4a, 7a); chỉ kiểm được là các hàm hiện có cho phép làm như tài liệu tả.
- `check:mermaid`: hook của vai chặn `npm`. Phần đổi không chạm sơ đồ.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 9 (29/12/2026, v0.12 — DOC-OK: 0 P1, 2 P2, 6 P3)

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (quên rebuild `BanHang` vẫn chốt được kỳ) | đã đóng — v0.13, §15.4 A#10 (a) | P2 |
| 2 (đổi giá vốn đã duyệt không đổi lãi gộp) | đã đóng — v0.13, §15.4 A#10 (b) | P2 |
| 3 (dòng tuổi tồn không nói bỏ phần đã ký) | đã đóng — §15.4 B#12 | P3 |
| 4 (câu mở đầu và phần C thiếu ý) | đã đóng — §15.4 | P3 |
| 5 (`RefundAmount` trong "mọi cột tiền") | còn (đã chép lên #10) | P3 |
| 6 (§1 A5 trỏ nhầm §7.2) | còn (đã chép lên #10) | P3 |
| 7 (mã ghi "không phải phản hồi API") | còn (đã chép lên #10) | P3 |
| 8 (thiếu ca `D-730` ⑥; câu "đúng 200 dòng") | còn (đã chép lên #10) | P3 |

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

# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.15** (1227 dòng) · `docs/features/reporting/REP-003-arch.md` **v0.7** (903 dòng); phần đổi từ `25570e01`, gồm `2dcd4721` và bản chưa commit |
| Ngày · vòng | 30/12/2026 · **vòng 11** (kiểm nhanh trước lát 4b, chỉ phần vừa đổi) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ `git diff 25570e01 -- docs/features/reporting/`; arch dòng 70–325, 418–456, 641–804, 867–903; SRS dòng 88–91, 229–235, 351, 690, 723, 741–742, 754–792, 812, 828, 854, 864, 866, 1078–1100, 1211–1227. **Không đọc lại toàn văn** (theo yêu cầu). Dòng gốc `D-737`…`D-740` |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-003`: DAT. `kiem-link-tai-lieu.ps1`: PASS, 0 tham chiếu chết |

Kết quả: **0 P1 · 2 P2 · 12 P3**.

- **`be` code lát 4b được.** Các bước §5.2, §5.3 chạy đúng khi mô phỏng, và mọi hàm, cột được nhắc đều có trong code.
- **Còn bốn chỗ `be` phải tự đoán**, đều nhỏ: #3, #4, #6, #7. Lệnh giao lát 4b nên chốt sẵn bốn chỗ này.
- **SRS và arch lệch nhau ở hai chỗ** (#1, #2). Cả hai không chặn 4b; phải sửa trước khi người ký `D-740`, riêng #1 còn phải xong trước lát 5.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Tìm mọi chỗ nhắc `01:00`, `05:00`, `ReadThroughUtc`, `LastSuccessAtUtc` trong hai tệp; so §3.2, §4.4, §5.2, §5.3, §5.6, §9.1, §10, §11 của arch với nhau | #4 |
| D2 chéo tài liệu / code / D-xx | So từng ý (1)–(6) của `D-740` và (1)–(4) của `D-737` với hai tệp; so SRS §4.2, §12, §13, TC-60 với arch §5.3, §5.6, §9.1; so §4.4, §5.3 với `KhungLuotChay`, `DonLuotChet`, `TapNgayTonKho`, `RepRunLog` | #1, #2, #8, #14 |
| D3 cơ chế thực thi | Mô phỏng: lượt vắt qua nửa đêm; hai Host; lượt `MotPhan` rồi chạy lại; Host chết giữa pha 1; tenant không có bút toán; kỳ chốt nằm giữa tập ngày; chờ khoá sát 05:00 | #3, #5, #6, #7 |
| D4 SQL chạy được | Phần đổi không có khối `sql` | 0 phát hiện |
| D5 test/probe/tệp có thật | Migration lát 2 có bảng, UNIQUE `NULLS NOT DISTINCT` và CHECK đúng dòng arch trích; ca `Pha_1_khong_gianh_duoc_khoa_…` có thật; số dòng trích trong code | #14 |
| D6 nhãn tin cậy | So bảng "Trạng thái triển khai" với `git log` và testplan | #9, #10 |
| D7 14 quy tắc + đối chiếu Nhanh | Tên khoá, hạn chờ, mã lỗi, nhánh sai đều ghi. Chữ "chờ ký" của `D-740` có ở §1, §4.2, §13, §15.4. Mục đối chiếu Nhanh không đổi | #11 |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "KhungLuotChay ReportRebuildWorker RptLaneMark TapNgayTonKho"` | `RptLaneMark` chỉ có constructor `protected`, 0 hàm ghi; `TapNgayTonKho.Tinh` chưa có ảnh nào thì trả 30 ngày, không trả rỗng; pha 1 bắt cả `Lock:0001` lẫn `0015` trong một nhánh nên `be` phải tách để đếm |
| G2 | `graph: codegraph_explore "TongHopBaoCaoService LietKeTenantAsync DocLookbackNgay NgayKinhDoanh BatDauUtc TuUtc KhoangTongHop ReportingOptions ReportingLockKeys Aggregate"` | Danh sách tenant gồm cả tenant có `InvItems`, và luôn có host đứng đầu; `BatDauUtc`, `DocLookbackNgay`, `ReportingLockKeys.Aggregate` có thật, đúng chữ ký arch dùng |
| G3 | `graph: codegraph_explore "BoGhiTonKhoNgay GhiNgayAsync TinhTonNgay KhungLuotChayTests BackgroundWorkerCoCheTests"` | Bộ ghi giữ số dư trong thể hiện, nên "một `KhungLuotChay` cho một lượt" là bắt buộc; tenant không có sổ cái ghi 0 dòng mỗi ngày |

Đọc thêm `DonLuotChet.cs`, `RepRunLog.cs`, `eCommerceDomainModule.cs:62-64`: đồng hồ ABP đặt `Kind = Utc`, nên mốc đọc từ `RptLaneMarks` qua được kiểm `EnsureUtc` của cổng sổ cái.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | SRS §4.2 hàng L3 `:231`, §15.4 `:1089`; arch §5.3 `:249`, §5.6 `:449` | SRS hứa L3 chạy "từ 04:30 dù chưa xong". Arch cho L1 và L3 chạy nối tiếp trong một worker và L3 không bắt đầu sau 05:00. L1 còn chạy lúc 04:30 và xong sau 05:00 thì **đêm đó không có đối chiếu**. `D-740` (2) ghi L3 không thuộc dòng đó, và cột "Cái giá" người sẽ ký không nêu hậu quả này. Người viết test lát 5 theo SRS sẽ đòi điều arch không làm | Hàng L3: thêm "chỉ bắt đầu trước 05:00; L1 xong sau 05:00 thì đêm đó không đối chiếu, đêm sau so bù ngày ghi trong 24 giờ". Thêm cùng ý vào "Cái giá" ở §15.4 |
| 2 | P2 | SRS §13 `:772`; arch §10 K4 `:750` | SRS viết với lượt trễ hạn: gauge "có thể vượt, báo động khi đó là đúng". Arch viết ngược lại: trong lúc lượt chạy "gauge không báo trễ", vì gauge chỉ đặt ở cuối nhịp. Lượt dài bao lâu gauge cũng đứng ở số cũ; xong thì về gần 0. Người vận hành chờ báo động 28 giờ sẽ không thấy gì, đúng ca `D-740` cho phép | Sửa SRS `:772`: gauge đứng yên trong lúc lượt đang chạy; dấu hiệu lượt trễ hạn là hai log `Warning` của `D-740`. Gauge chỉ báo cho tenant bị dời sang đêm sau |
| 3 | P3 | arch §5.3 `:257`, bước 1–5 | Khung giờ chỉ kiểm một lần, trước khi vào tenant. Sau đó còn chờ khoá Redis (2 giây) và khoá 3201 (tới 30 giây), nên lượt có thể bắt đầu sau 05:00 khoảng nửa phút. Tài liệu không nói có kiểm lại không | Ghi một trong hai: kiểm `hanKhung` lại ngay trước pha 1, hoặc chấp nhận trễ này |
| 4 | P3 | arch §5.3 `:266`; SRS §13 `:792`; `D-740` (3) | Số trong `Warning` gộp: SRS và `D-740` đếm tenant "**chưa chạy**", arch đếm tenant "**chưa xong** đêm nay". Tenant A chạy tới 05:30 rồi `MotPhan`, tenant B chưa chạy: SRS ra 1, arch ra 2 | Arch theo SRS: chỉ đếm tenant chưa được bắt đầu trong nhịp này và chưa xong đêm nay |
| 5 | P3 | arch §3.2 `:104`, §5.3 `:277`, §9.1 hàng 4b `:669` | Lát 4b phải phát `lock_timeout_total` ở pha 2 và ở bước lập tập ngày, nhưng cột test không có ca nào cho hai chỗ này, SRS §14 cũng không. Quên phát thì mọi ca vẫn xanh | Thêm vào cột test 4b: pha 2 gặp `Lock:0001` ⇒ `lock_timeout_total` = 1, `lock_skipped_total` = 0; bước 5 gặp `Lock:0001` ⇒ cũng vậy, 0 dòng `RepRunLog` |
| 6 | P3 | arch §5.3 `:260`; SRS §12 `:742` | Lỗi **trước** pha 1 (bước 1–5) có ghi dòng `Failed` không? Arch chỉ nói lỗi sau pha 1 để lại một dòng. SRS nhắc `GhiDongLoiAsync` "chỉ dùng khi lỗi trước pha 1", đọc được thành "phải ghi" | Arch ghi rõ. Đề xuất: chỉ log `Error`, 0 dòng `RepRunLog`, vì chưa có tập ngày để điền `FromDate`/`ToDate` |
| 7 | P3 | arch §5.3 bước 6, "Tập ngày" `:285` | Tenant không có bút toán nào không bao giờ có ảnh, nên đêm nào cũng nhận tập 30 ngày: 30 UoW ghi 0 dòng và một dòng `RepRunLog`. Danh sách tenant luôn có host, nên việc này xảy ra ở mọi môi trường. Số không sai | Ghi rõ là chấp nhận, để `be` và `qa` không coi là lỗi hoặc tự thêm điều kiện bỏ qua. Không dùng "0 bút toán mới trong cửa sổ" làm điều kiện bỏ qua: tenant chỉ có bút toán cũ sẽ mất lượt đầu |
| 8 | P3 | SRS dòng đầu tệp `:11` | Dẫn `REP-003-arch` v0.5, trong khi arch đã là v0.7 và là bản khớp SRS v0.15 | Sửa thành v0.7 (bản người ký vẫn là v0.4) |
| 9 | P3 | SRS "Trạng thái triển khai", hàng `4a` `:1222` | Ghi "chưa commit", "bản nháp test chờ `qa` áp". Code đã ở `25570e01`, bằng chứng đối chứng âm ở `761c17d2` | Ghi "xong (`25570e01`)" kèm số đo của testplan |
| 10 | P3 | SRS "Trạng thái triển khai", hàng `2` `:1220` | Còn từ vòng 10: ghi "xong", nhưng testplan vẫn ghi bộ integration đầy đủ chưa chạy, mà arch §9 bắt buộc với lát có migration | Có số đo thì ghi số; chưa có thì ghi "chờ bộ integration đầy đủ" |
| 11 | P3 | SRS §1 `:91` (NFR-004), §6.1 `:415`, §13 `:757`, §15.1 `:1048`, `:1049` | Còn từ vòng 10: thân tài liệu ghi "chờ ký" cho `D-725`, `D-728` và các dòng đã ký 29/12. Nay có thêm `D-740` **thật sự** chờ ký, người đọc không phân biệt được | Đổi các chỗ cũ thành "đã ký 29/12/2026 (`D-732`)", riêng `:415` dẫn `D-733`; chỉ để "chờ ký" ở `D-740` |
| 12 | P3 | SRS §11 hàng Rollback `:690` | Còn từ vòng 10: ghi tắt công tắc trước rồi mới kiểm dòng lệch mở; arch §10 bắt xử lý dòng lệch trước khi tắt | Thêm: xử lý hết dòng lệch mở trước khi tắt, theo thứ tự ở `REP-003-arch` §10 |
| 13 | P3 | SRS §1 `:88`; §5.2 `:323`; §6.2 `:501`; §12 `:723` | Còn từ vòng 9: `RefundAmount` bị gộp vào "mọi cột tiền"; A5 trỏ nhầm §7.2 (đúng là §7.4); "không phải phản hồi API"; câu "thấy đúng 200 dòng" | Sửa trước lát 5 và 7a, là hai lát dùng tới các dòng này |
| 14 | P3 | arch §5.1 R9 `:231`; SRS §13 `:772` | Dẫn `ReportRebuildWorker.cs:191-200` cho chỗ đặt gauge; nay là `:154-169`, và nhánh bỏ qua `REP-003` đã có từ lát 2. `:191-200` hiện là nhánh công tắc của `D-738` | Sửa số dòng; R9 ghi "đã làm ở lát 2" |

## Đối chiếu `D-740`

| Ý của `D-740` | Chỗ áp | Kết luận |
|---|---|---|
| (1) khung chỉ chặn lúc bắt đầu, khung chạy không dừng theo giờ | arch §5.3 `:256-258`; SRS NFR-005, §4.2 | Khớp |
| (2) kiểm trước mỗi lượt ghi | arch §5.3 `:257`; SRS §4.2 | Khớp; còn #3 |
| (3) hai `Warning`, 0 metric mới | arch §5.3 `:263-268`; SRS §13 `:791-792` | Dòng "quá giờ" khớp; dòng gộp lệch cách đếm (#4) |
| (4) "đêm nay đã xong" theo `ReadThroughUtc` | arch §5.2, §5.3 `:259`; SRS §4.2 | Khớp. Arch áp thêm cho L3 và ghi rõ là suy ra |
| (5) dừng bằng công tắc và khởi động lại | arch §5.3 `:269`; SRS §15.3 #5 | Khớp |
| (6) chỗ phải sửa ở hai tài liệu | NFR-003, NFR-005 ở §1 và §13, §4.2, §15.3 #5, TC-60, §15.4 | Đủ, có đánh dấu chờ ký |
| ⑥ bốn ca và ba đối chứng âm | TC-60; arch §9.1 hàng 4b | Khớp |

## Không kiểm được

- Chưa build, chưa chạy test. Kết luận về code dựa trên đọc code; hành vi lát 4b chưa có code.
- `check:mermaid`: hook của vai chặn `npm`. Phần đổi không chạm sơ đồ.
- Các số đo ở K9 (281,8 s, 276,3 s) chỉ so với testplan qua lời dẫn, không đo lại.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 10 (29/12/2026, SRS v0.14, arch v0.5 — DOC-OK: 0 P1, 1 P2, 9 P3)

| # vòng 10 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (lát 9c, F2b còn ghi chờ chữ ký) | đã đóng — arch §9.1 hàng 9c, §13 | P2 |
| 2 (thân SRS còn "chờ ký" cho thứ đã ký) | còn (đã chép lên #11) | P3 |
| 3 (ca 4 của `D-738` thiếu bước chèn lượt) | đã đóng — arch §9.1 | P3 |
| 4 (hạn chờ khoá 3205 ở nhánh công tắc) | đã đóng — arch §10 | P3 |
| 5 (thứ tự lùi bản ở SRS §11) | còn (đã chép lên #12) | P3 |
| 6 (`D-737` không có trong arch) | đã đóng — arch §3.2, §9.1 hàng 4b | P3 |
| 7 (TC-46 (i) không thuộc lát nào) | đã đóng — arch §9.1 hàng 4a | P3 |
| 8 (đầu tệp arch ghi SRS v0.13) | đã đóng — arch v0.7 | P3 |
| 9 (lát 2 ghi "xong") | còn (đã chép lên #10) | P3 |
| 10 (bốn mục còn từ vòng 9) | còn (đã chép lên #13) | P3 |

### Vòng 9 (29/12/2026, v0.12 — DOC-OK: 0 P1, 2 P2, 6 P3)

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (quên rebuild `BanHang` vẫn chốt được kỳ) | đã đóng — v0.13, §15.4 A#10 (a) | P2 |
| 2 (đổi giá vốn đã duyệt không đổi lãi gộp) | đã đóng — v0.13, §15.4 A#10 (b) | P2 |
| 3 (dòng tuổi tồn không nói bỏ phần đã ký) | đã đóng — §15.4 B#12 | P3 |
| 4 (câu mở đầu và phần C thiếu ý) | đã đóng — §15.4 | P3 |
| 5–8 (`RefundAmount`; §1 A5; "không phải phản hồi API"; "đúng 200 dòng") | còn (đã chép lên #13) | P3 |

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

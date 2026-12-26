# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.16** — 26/12/2026, 1315 dòng, bản làm việc chưa commit) |
| Ngày · vòng | 26/12/2026 · **vòng 10** — kiểm phần đổi v0.15 (người ký, `4f167ea8`) → v0.16, WP-32 `W32-n`, phiên N312. Vòng 9 (v0.13) và vòng 8 (v0.11) giữ ở cuối tệp |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc lời giải thích của BA) |
| Đã đọc | Toàn bộ `git diff 4f167ea8` của SRS. SRS nguyên văn: dòng 48–64, 84–145, 274–380, 495–679, 790–959, 986–1188; phần còn lại chỉ `Grep`. `REP-002-arch.md` v0.5 toàn văn (1–889). Biên bản 26/12, bản hỏi, `D-684`, `D-685`, `D-687`, `D-690`, `D-693`, `D-694`, `D-697`…`D-704` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0, ĐẠT (16/16 heading, 18/18 BR có test, 0 câu `Open`) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` → 215 khối, 0 lỗi |

Kết quả vòng 10: **0 P1 · 2 P2 · 5 P3**. Phần đổi không chặn 2a, 2b, `2b2`, 2c, `2c2`, 2d1, 2e, 2g.
**Sửa #2 trước khi code 2d2.** #1 cần một câu trả lời trước 2d2: "không chốt kỳ khi cờ tắt" do code chặn hay do người vận hành giữ.

## Chữ người đã chọn có được chép đúng không

So bằng `grep -cF` nguyên đoạn: mỗi đoạn có đúng một lần ở bản hỏi và một dòng ở SRS.

| Câu | Chỗ chép | Kết quả |
|---|---|---|
| 1 (a) `D-697` | §4.2 :286-287 (xuống dòng giữa câu, so bằng mắt), BR-017 :791 | đúng nguyên văn |
| 2 (a) `D-698` | BR-017 :791 | đúng nguyên văn; câu "Làm rõ" sau đó khớp `REP-002-arch` §5.2 |
| 3 (a) `D-699` | §5.2.4 :533 | đúng nguyên văn. Đủ mọi chỗ bản hỏi đòi đánh dấu hoãn: §0 :59, §0.1 D4, §4.3 :342, §5.1 :447 và :451, §6.3 :686-687, BR-002, BR-004, BR-005, BR-006, §11 :883 và :886, §14.3 :1118; TC-37, 56–62, 64, 65; nửa TC-22 và nửa TC-46 |
| 4 (b) `D-700` | §11 :890 | đúng nguyên văn; "câu 2" có lời giải thích |
| 5 (A) `D-701`, 6 (a) `D-702` | §15.1 :1169-1171 | đúng lựa chọn |
| `D-704` | TC-16 :1006, TC-78 :1068, §14.3 :1106 | đúng; ba ca chèn khớp CHECK ở `REP-002-arch` §7.2 |
| `D-703` | §11 :890, §15.1 :1171 | câu chờ người, **không** tính lỗi |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | `Grep` chữ cũ trong SRS: `chờ người`, `D-684`/`685`/`687`/`690`, `FulfillmentStatus`, `RptGrossMarginSnapshot`, `snapshot kỳ`, `CreationTime`, `cờ bật`/`cờ tắt` | Không còn chỗ nào đòi `FulfillmentStatus = Delivered`, không còn chỗ nào đòi dựng bảng kỳ ở `WP-32`. 1 P3 (#3) |
| D2 chéo tài liệu / code / D-xx | Bảng trên, `REP-002-arch` toàn văn, code job, rebuild, chốt kỳ, câu định nghĩa tiền, trục giao hàng | 1 P2 (#2), 1 P3 (#4) |
| D3 cơ chế thực thi | Mô phỏng: cờ tắt rồi chốt tháng; tắt → bật; bật → tắt rồi rebuild; đơn không có vận đơn | 1 P2 (#1), 2 P3 (#5, #6) |
| D4 SQL chạy được | SRS không có khối `sql`/`powershell`/`bash`. Đã chạy một thử nghiệm cho #2 trên PostgreSQL của `docker compose`, trong `BEGIN … ROLLBACK` | 0 phát hiện về khối lệnh; số đo ở #2 |
| D5 test/probe/tệp có thật | TC-97…TC-99 đều ghi ⬜ (chưa có, đúng). `grep DonHangTheoMocGiao` trong `src/**`, `modules/**` → 0, đúng nhãn kế hoạch | 0 phát hiện |
| D6 nhãn tin cậy | Đếm lại bằng `grep`: 99 TC, ✅ 8 · 🔶 4 · ⬜ 87, khớp dòng tổng :1091 | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 trên phần đổi; mục đối chiếu Nhanh còn ở :1208 | 1 P3 (#7) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §11 :890; TC-99 :1089 | **"Cờ tắt ⇒ … không chốt kỳ" không có gì chặn, và không nói ai giữ.** `ClosePeriodAsync` không biết tới cờ; SRS, `REP-002-arch` §13.1 và `rep-001` §3.3 không có cổng hay mã lỗi; TC-99 không có ca nào. Chữ §11 đọc như hành vi hệ thống cho mọi môi trường, còn biên bản và `D-700` (2) nói "ở production". Đường tới lỗi: production tắt cờ nhiều tháng, kế toán có quyền `PeriodClose` chốt tháng theo thói quen ⇒ doanh thu của đơn chưa giao bị khoá; bật cờ sau cũng không sửa, vì nhánh (i) giữ nguyên fact ở kỳ `DaChot`. P2, không P1: người ký đã được báo hậu quả này. | Giữ nguyên chữ đã ký, thêm một câu "Làm rõ". Hỏi `decider` chọn một: (a) `ClosePeriodAsync` ném lỗi khi cờ tắt, cần mã lỗi và một ca trong TC-99; (b) luật vận hành, không có cổng máy, giao `ops` ghi vào hướng dẫn phát hành. |
| 2 | P2 | BR-017 :791 câu mở đầu; §11 :889 "lùi = …"; TC-99 ③ | **Tắt cờ sau khi đã bật thì rebuild hỏng.** Câu mở đầu nói "cả quy tắc này … áp khi cờ bật". Trong quy tắc có cả nhánh (ii) và bao đóng S, nên người code 2d2 sẽ để đường cờ tắt chạy kiểu cũ, từng ngày một. Đường tới lỗi: cờ bật, đơn tạo 28/11 giao 30/11 có fact ở 30/11 → tắt cờ → rebuild chạy ngày tăng dần (`ReportRebuildWorker.cs:127`): cửa sổ 28/11 chèn lại đơn đó trong khi fact 30/11 còn ⇒ `23505`, vòng lặp dừng, các ngày sau không chạy. **Đã đo:** chèn bản sao một fact có sẵn vào ngày sớm hơn 2 ngày ⇒ `duplicate key … IX_RptFactSalesLines_TenantId_Nguon_DongNguon`. Đây đúng là đường lùi của `D-700` ④ và của khuyến nghị `D-703` (2). TC-99 chỉ thử chiều tắt → bật. P2, không P1: chỉ gặp khi lùi, có báo lỗi. | Thu hẹp câu mở đầu: cờ chỉ đổi **đơn nào được tính, vào ngày nào** và hai `Warning`. Nhánh (ii), bao đóng S, khoá giao dịch, xoá đúng nguồn và năm cột phí áp ở **cả hai** trạng thái. Thêm TC-99 ⑤: bật → tắt + rebuild khoảng mở ⇒ 0 `23505`, số bằng ①. Hàng :889: "lùi" = tắt cờ + rebuild. |
| 3 | P3 | §4.2 :285-320; BR-018 :792; §11 :901 | §4.2 là mục người code 2d2 đọc trước, nhưng không nhắc tới cờ; điều kiện chỉ có ở §5.2.1, BR-017, §11, §12. BR-018 vẫn nói khoảng đọc lại của đơn giao vận tính theo `ConfirmedAtUtc`, chỉ đúng khi cờ bật. SRS cũng chưa nói đối chiếu phải theo cùng cờ; chỉ `REP-002-arch` §5.4 có. | Thêm vào :288 "Đích này áp khi cờ bật (§11); job, rebuild và đối chiếu đọc cờ ở một chỗ". BR-018 thêm "(cờ tắt: theo ngày tạo)". |
| 4 | P3 | §11 :890; TC-99 ① | `DinhNghiaTien` hôm nay là một hằng (`ReportingConsts.cs:13`) dùng ở **ba** chỗ: doanh thu, doanh thu với khoảng rỗng, dashboard (`ReportAppService.cs:74`, `:103`, `:249`). SRS chỉ nói "in trên báo cáo" nên dễ sót dashboard. SRS cũng không nói câu khi cờ bật có đổi không, dù khi đó đơn chưa giao và đơn không vận đơn không được tính. | Ghi: một hàm server chọn câu theo cờ, cả ba chỗ dùng; ghi câu cho trạng thái bật. TC-99 ① và ② kiểm cả dashboard. |
| 5 | P3 | BR-017 :791; TC-97 ①, TC-98 ② | "Mỗi lượt log một `Warning` ghi số đơn" chưa rõ hai điểm: số đếm bằng 0 có log không (log thì mỗi 5 phút một `Warning` rỗng cho mỗi tenant); và đếm mọi đơn lượt đã **tính** hay chỉ đơn ở ô thật sự **ghi lại**. Đếm theo ô ghi lại thì từ lượt thứ hai cảnh báo biến mất, vì ô giống hệt không ghi. | Thêm vào phần "Làm rõ": đếm mọi đơn lượt đã tính, kể cả ô giống hệt; số đếm 0 ⇒ không log. TC-97 thêm lượt thứ hai, dữ liệu không đổi ⇒ vẫn 1 `Warning`. |
| 6 | P3 | TC-98 :1088 | Thiếu ca **có** vận đơn nhưng chưa được đối soát (webhook `Delivered` còn `PendingConfirmation`), đơn bấm `Delivered` bằng tay. BR-017 và `REP-002-arch` §5.2 đếm đơn này; người code kiểm "không có vận đơn nào" sẽ bỏ sót mà hai ca hiện có vẫn xanh. | Thêm TC-98 ③: ca trên ⇒ 0 fact, số đếm = 1. |
| 7 | P3 | §14.3 | DoD không có dòng nào cho nguồn `DonHang` mới: TC-42, TC-97, TC-98, TC-99 đều vắng, trong khi các lát 2b, `2b2`, `2c2`, 2g đều có dòng riêng. | Thêm một dòng: nguồn `DonHang` theo mốc giao, hai số đếm và cờ (TC-42, TC-83, TC-97…TC-99) — lát 2d1, 2d2. |

## Việc ngoài tệp này (không tính phát hiện)

- `REP-002-arch.md` v0.5 còn ghi "chờ người" ở đầu tệp :8, §5.2, §9.1 (cột "Chờ" của 2d1, 2d2, 2f), §12, §13. Vai `be` đọc §9.1 sẽ tưởng 2d1 và 2d2 còn bị chặn. Cần `arch` đổi trạng thái theo `D-697`…`D-702`, bỏ lát 2f, thêm TC-97…TC-99 vào hàng 2d2. Thiết kế **không** mâu thuẫn SRS v0.16.
- `REP-002-arch` §5.4 nói cờ "chọn bộ nạp ở một chỗ", tức là bao đóng S dùng chung. Đọc vậy thì #2 không xảy ra; lỗi nằm ở câu mở đầu BR-017.

## Phát hiện vòng 9 — đã đóng chưa

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (bỏ ngày `DaChot` làm mất đơn) | **đã đóng** — §4.2 :318-320, §12 :918, TC-83 (b) chạy cả lượt tự động | P2 |
| 2 (mốc nhảy qua ngày chưa chạy) | **đã đóng** — §4.2 :322-324, §5.2.3, TC-94 (b)(c) | P2 |
| 3 (§12 thiếu ngoại lệ đã có fact) | **đã đóng** — §12 :919, TC-83 (d) | P3 |
| 4 (đơn huỷ không kéo được ô) | **đã đóng** — §4.2 :307, TC-44 ③ | P3 |
| 5 (`asOfUtc` lấy nhầm dòng `TonKho`) | **đã đóng** — §6.2 :673 | P3 |
| 6 (bản hỏi câu 3 thiếu danh sách chỗ hoãn) | **đã đóng** — bản hỏi §3; SRS đã đánh dấu đủ | P3 |
| 7 (bản hỏi câu 2 thiếu "release") | **đã đóng** — bảng của bản hỏi | P3 |
| 8 (còn "3 cột phí", "hai cột phí") | **đã đóng** — §14.4 :1131, BR-017 | P3 |

## Nguồn đồ thị đã dùng — vòng 10

- `graph: mcp__codegraph__codegraph_explore "DinhNghiaTien ReportAppService GetDoanhThuAsync TinhNgayNguonAsync ClosePeriodAsync ReportingOptions"` → `ClosePeriodAsync` `ReportAdminAppService.cs:190-233` chỉ kiểm khoảng, lý do, khoá, kỳ chồng lấn; câu định nghĩa là `const` `ReportingConsts.cs:13-15`; `TinhNgayNguonAsync` dùng chung `TinhNgayAsync` với job.
- `graph: mcp__codegraph__codegraph_explore "OrderFulfillmentTransition FulfillmentStatus Delivered Completed Returned allowed transitions"` → mọi chuyển trục giao hàng đi qua `OrderFulfillmentTransition`; đọc thêm `OrderStateMachine.cs` bằng `grep`: `Delivered` không có cạnh đi ra trên trục này, nên "chưa là `Delivered`" không đếm nhầm đơn đã đi tiếp.
- Đọc bằng `sed`: `TongHopBaoCaoService.cs:115-325`, `:330-412`; `ReportRebuildWorker.cs:95-200` (ngày tăng dần, lỗi thì `break`).

## Không kiểm được — vòng 10

- 2d2 chưa có code: #2 suy từ chữ BR-017 cộng code rebuild hiện tại; chỉ đo được ràng buộc UNIQUE, **chưa** chạy cả chuỗi bật → tắt → rebuild. Không chạy `dotnet test`.
- Không đọc toàn văn SRS vòng này (phạm vi được giao là phần đổi); phần không đổi chỉ `Grep`.

---

# Vòng 9 (26/12/2026) — bản lưu

> Nội dung giữ nguyên từ bản trước. Chỉ đổi hình thức để script đọc đúng vòng hiện tại: tiêu đề mục hạ một cấp, dòng kết luận viết lại dạng "Verdict vòng 9", và cột "Mức" của bảng phát hiện chuyển từ cột 2 xuống cột cuối.

**Verdict vòng 9: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.13** — 26/12/2026, 1289 dòng), kèm `docs/inbox/REP-002-cho-nguoi-ky.md`, tại `932f8643` |
| Ngày · vòng | 26/12/2026 · **vòng 9** — kiểm phần đổi v0.11 (bản ký 22/12/2026) → v0.13, WP-32 `W32-1`, phiên N311. Vòng 8 (v0.11) giữ ở cuối tệp |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc lời giải thích của BA) |
| Đã đọc | Toàn bộ `git diff origin/tich-hop/gd3-3` của SRS. SRS nguyên văn: dòng 276–350, 494–530, 600–622, 660–670, 904–945, 1086–1125; cắt cuối dòng dài: 136–275, 624–640, 795–825; ca kiểm thử: 1002–1026, 1036, 1042–1045, 1052–1074. Phần không đổi còn lại chỉ `Grep`, **không** đọc toàn văn (đã đọc toàn văn ở vòng 8). `REP-002-arch.md` dòng 154–425, 504–580, 622–680. `D-572`, `D-577`, `D-610`, `D-683`…`D-694` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0, ĐẠT (16/16 heading, 18/18 BR có test, 0 câu `Open`) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` → 215 khối, 0 lỗi |

Kết quả vòng 9: **0 P1 · 2 P2 · 6 P3**. Cả năm phát hiện vòng 8 đã đóng. Không phát hiện nào chặn việc người ký `REP-002` v0.13 ở `W32-n`.
Nên sửa #1 và #2 **trước khi gửi ký**, vì cả hai đổi chữ ở §4.2; sửa sau thì phải ký lại.

### Đối chiếu với các quyết định (vòng 9)

| Quyết định | Chỗ trong SRS | Kết quả |
|---|---|---|
| `D-683` xếp ngày bốn nhánh, `0011`, giữ fact cũ | §4.2 :290-291, BR-017 :783, §12 :909, TC-83 | Khớp; §12 thiếu ngoại lệ nhánh (i) (#3); chỗ gặp luật "bỏ ngày đọc lại" chưa rõ (#1) |
| `D-686` đọc lại 3 ngày, nhịp 5 phút, `asOfUtc`/`isStale`, lặp tenant | §1, §4.2 :314-320, §6.1, §6.2 :665-666, §10, TC-35, 43, 44, 88, 89, 93 | Khớp giá trị 5 / 3 / 900, dấu so `>`, thứ tự lát; xem #1, #2, #5 |
| `D-688` port giá vốn chưa resolve được trong Host | §0, §7.2 :735, §14.4, TC-85 | Khớp quyết định và code |
| `D-689` `BatBuocCoGiaVon = false` ở đường xem; phân trang 100/500 | D6, E7, §6.1 :599, :616, §6.4, §12, TC-86, 87 | Khớp; chỗ xuất vẫn từ chối. Grep `warnings` chỉ còn hai câu nói rõ là không có trường này |
| `D-691` làm tròn hai cột phí một lần ở tổng ô | §5.2.1 :470-471, §6.3, BR-005, TC-90 | Khớp đủ bốn ca ở ⑥ của quyết định |
| `D-692` hai cột đếm, CHECK năm cột, mẫu số, nhãn | §5.1, §5.2.1 :466-467, :484, §6.1 :611, §6.3, §10, §11, TC-91, 92 | Khớp nghĩa `NULL`/`0`, nhãn và danh sách ca |
| `D-572` (3) khoá kỳ chốt | §4.2 :302, §8.2 #8, #9 và bảng khoá, §12 :910, TC-80, 81 | Khớp; cùng thứ tự khoá với `REP-002-arch` §4.3 |
| `D-684`, `D-685`, `D-687`, `D-690`, `D-693`, `D-694` (chờ người) | §4.2 :287, BR-017, §5.2.4 :526, §11 :880, §14.3, §15.1 | SRS giữ chữ đã ký và có câu trỏ. **Không** tính là lỗi |

### Đã kiểm (vòng 9)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Với mỗi câu cấm mới ("cấm xoá rồi không chèn", "cấm bỏ qua đơn chỉ với một dòng log", "không tra lại giá đã chụp"), tìm chỗ yêu cầu ngược lại. `Grep` chữ cũ: `mốc + 1`, `warnings`, `15 phút`, `900`, `cả ngày`, `3 cột`, `5 route` | 1 P2 (#1), 2 P3 (#3, #8) |
| D2 chéo tài liệu / code / D-xx | Bảng trên, cộng `REP-002-arch` §4–§6, §9, §12, `SHP-002` §7.4 và code (mục "Nguồn đồ thị đã dùng — vòng 9") | 1 P2 (#2), 1 P3 (#5) |
| D3 cơ chế thực thi | Mô phỏng tay: lượt đọc lại ngay sau khi chốt tháng; chốt kỳ chứa ngày hôm nay; tổng hợp tay một ngày sau khi job dừng hơn 3 ngày; huỷ đơn đã giao; rebuild chạy cùng lúc với job; backfill ngày cũ | #1, #2; 1 P3 (#4) |
| D4 SQL chạy được | SRS không có khối `sql`/`powershell`/`bash`. Đã chạy thử CHECK năm cột (`num_nonnulls(...) IN (0,5)`) trên PostgreSQL của `docker compose`, trong `BEGIN … ROLLBACK`, bảng tạm: thêm CHECK khi đã có dòng cả năm `NULL` ⇒ nhận; bốn trên năm cột ⇒ bị từ chối | 0 phát hiện; TC-92 khả thi |
| D5 test/probe/tệp có thật | Mở đúng dòng: `Order.cs:133`, `:173` · `Shipment.cs:302`, `:385-394` · `eCommerceDbContext.cs:313-334` · `eCommerceConsts.cs:344-366` · `KhoangTongHop.cs:62-72` · `TongHopBaoCaoService.cs:165-166`, `:238`, `:277-278` · `AggDailySales.cs:134-150` · `RepBatBienTests.cs:176` (đang đòi 9 `GET`) · `CostPriceLookupAdapter.cs:15` | 0 phát hiện |
| D6 nhãn tin cậy | Đếm lại 94 TC, không trùng mã: ✅ 8 · 🔶 4 · ⬜ 82, khớp dòng tổng. §7.2 ghi rõ lỗi DI là "suy từ code, chưa chạy" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 trên phần đổi: tên khoá, tiền `decimal`, hạn chờ có số, guard sai thì làm gì. Mục đối chiếu Nhanh có bảng 26/12/2026 và hai dòng `graph:` | 0 phát hiện |

### Phát hiện (vòng 9)

| # | Vị trí | Vấn đề | Đề nghị | Mức |
|---|---|---|---|---|
| 1 | §4.2 :316 và §12 :908 ↔ §4.2 :290-291, §12 :909, TC-83 (b) | **Hai luật mới cho hai kết quả trái nhau trên cùng một đơn.** Với `DonHang`, khoảng đọc lại là khoảng của `ConfirmedAtUtc` (:305), không phải của `BusinessDate`. SRS không nói "ngày `DaChot` ⇒ bỏ khỏi lượt" áp cho ngày xác nhận hay cho ô đích. Đường tới lỗi: kế toán chốt tháng 11 lúc 17:00 ngày 30/11 (code cho phép: `KhoangChot.Kiem` chỉ kiểm thứ tự và trần 366 ngày); đơn giao và đối soát 20:00 cùng ngày, chưa có fact. Đọc theo :316 thì ngày 30/11 bị bỏ, đơn không được đọc, lượt vẫn thành công và chỉ có một log `Information` — đúng ca mà `D-683` ⑥ và TC-83 ghi là **đỏ**. Đọc theo :291 thì ném `0011`. `REP-002-arch` §5.3 cũng để ngỏ điểm này. | Ghi ở :316 và §12 :908: với `DonHang`, luật bỏ ngày chỉ áp cho **ô** `(BusinessDate, Nguon)`. Mọi vận đơn có `ConfirmedAtUtc` trong khoảng đọc lại đều qua hàm xếp ngày `D-683`, kể cả khi ngày xác nhận đã `DaChot` (cùng nghĩa `D-577` (1)). Thêm vào TC-83 (b) một ca chạy qua **lượt tự động**, không chỉ hàm thuần. `arch` sửa cùng câu ở §5.3 và thêm TC-89 vào danh sách chạy lại của lát 2d2. | P2 |
| 2 | §4.2 :314, :318; TC-94 | **Tổng hợp tay một ngày làm mốc nhảy qua các ngày chưa chạy.** `RptWatermark.GhiNhan` đẩy `LastAggregatedDate` tới ngày cuối của **mọi** lượt (`AggDailySales.cs:143-146`), kể cả lượt có khoảng rời mốc; :318 giữ nguyên hành vi đó ("chỉ ghi ngày mốc và số dòng"). Đường tới lỗi: job dừng từ 01/12 (ví dụ gặp `0011` lặp lại, §12 :909); ngày 10/12 người dùng gọi `POST /aggregate` cho riêng 10/12 ⇒ mốc = 10/12 ⇒ lượt tự động kế tiếp chạy từ `min(11/12, 08/12)` ⇒ các ngày 02–07/12 không bao giờ được tổng hợp. Báo cáo cả tháng vẫn `daTongHop = true` (`ReportAppService.cs:101`: chỉ cần một ô) và các ngày đó hiện 0 đồng. Lỗi có sẵn trong code. Ghi P2, không P1: cần job dừng quá 3 ngày cộng một thao tác tay, và chốt kỳ sẽ bị chặn ở `0014`. | Ghi ở :318: mốc (và `LastRunAtUtc`) chỉ tiến khi khoảng của lượt **liền** với mốc, tức ngày đầu ≤ `mốc + 1`; lượt có khoảng hở giữ nguyên mốc. Thêm vào TC-94: mốc 01/12, gọi tay 10/12, lượt tự động sau đó ⇒ các ngày 02–09/12 đều được tính. | P2 |
| 3 | §12 :909; TC-83 | Hàng này viết "đơn mà ngày giao **và** ngày xác nhận đều `DaChot`… ném `0011`", thiếu ngoại lệ nhánh (i): fact đã nằm ở ngày `DaChot` ⇒ giữ nguyên. Đó là ca **thường gặp nhất** sau mỗi lần chốt tháng: đơn giao 29/11, đối soát 30/11, có fact ở 29/11, chốt 01/12, rồi đọc lại. Làm đúng chữ §12 thì job đỏ mỗi tháng. §4.2 :294 và BR-017 viết đúng nên chỉ ghi P3. Chưa ca nào ghim: TC-42 ⑨ có ngày xác nhận còn mở. | Thêm vào :909 "và dòng **không** có fact ở ngày `DaChot`". Thêm TC-83 (d): fact ở 29/11, cả hai ngày `DaChot` ⇒ lượt thành công, 0 `0011`, fact giữ nguyên. | P3 |
| 4 | BR-018 :784; TC-44 :1024 | BR-018 hứa đơn giao vận bị huỷ trong khoảng đọc lại (tính theo `ConfirmedAtUtc`) tự rời báo cáo. TC-44 ② chỉ thử **hoá đơn**. Nếu bộ nạp lọc `!IsCancelled` ngay khi chọn ô bị chạm thì đơn đã huỷ không kéo được ô của nó vào S, doanh thu cũ nằm lại và không ca nào đỏ. | Thêm TC-44 ③: đơn giao 01/12, đối soát 05/12, có fact ở 01/12, huỷ 06/12 ⇒ lượt kế tiếp tính lại ô 01/12, không còn đơn đó. Ghi ở §4.2 :305: chọn ô bị chạm **không** lọc đơn huỷ. | P3 |
| 5 | §6.2 :665 | `asOfUtc` = `RptWatermarks.LastRunAtUtc`, nhưng bảng có một dòng cho **mỗi** nguồn, gồm cả `TonKho` (chỉ cập nhật một lần mỗi ngày, `TongHopBaoCaoService.cs:213-228`). Lấy nhầm dòng `TonKho` thì `isStale` gần như luôn `true`. `REP-002-arch` §6.4 đã chốt: nhỏ nhất của `BanLe` và `DonHang`. | Chép câu của `arch` §6.4 vào :665. | P3 |
| 6 | `docs/inbox/REP-002-cho-nguoi-ky.md` câu 3 | Chữ "sẽ thay" cho phương án (a) chỉ sửa §5.2.4 và danh sách ca. Sau khi chép vẫn còn §11 :874, BR-002 :768, §14.3 :1102, §4.3 và §5.1 yêu cầu dựng bảng trong `WP-32`. TC-22 còn một nửa kiểm cờ `CostMissing` ở **DTO kỳ/điểm**, không thuộc bảng này; chuyển cả ca đi thì `WP-32` mất nửa đó. | Thêm danh sách các mục phải đánh dấu hoãn cùng lúc, và ghi "TC-22: chỉ hoãn phần snapshot, giữ phần DTO". | P3 |
| 7 | `docs/inbox/REP-002-cho-nguoi-ky.md` bảng, câu 2 | Cột "Cần trước" chỉ ghi "bật ở production". `D-685` đòi trả lời trước **cả** release (tiêu đề và ⑤), `REP-002-arch` §13.1 cũng ghi vậy. | Sửa thành "bật ở production và release". | P3 |
| 8 | §14.4 :1115; BR-017 :783 | Còn "3 cột phí trên `RptAggDailySales`" và "hai cột phí của đơn ghi **cùng** ô ngày", trong khi §5.2.1, §11 và CHECK đã là **năm** cột (`D-692`). | :1115 thêm "(`D-692` nâng thành 5)"; BR-017 đổi thành "năm cột phí". | P3 |

### Phát hiện vòng 8 — đã đóng chưa (ghi ở vòng 9)

| # vòng 8 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (cổng `0011` không tuần tự với chốt kỳ) | **đã đóng** — §4.2 :302 (khoá trước, đọc kỳ sau, giữ tới commit), §8.2 #8 và bảng khoá, §12 :910, TC-80 đủ hai chiều và ca không có transaction. Khớp `D-572` (3) | P2 |
| 2 (ô đích `DaChot` của fact cũ) | **đã đóng** — §4.2 :290-291, BR-017, §11 :880 (rebuild trước khi chốt kỳ sau), §12 :909, TC-83 (c) | P3 |
| 3 (rebuild song song với job) | **đã đóng** — §8.2 #9, khoá ghi `DonHang`, TC-81 | P3 |
| 4 (§6.3 `LineGrossMarginAmount`) | **đã đóng** — §6.3 :686 cùng chữ với §6.1 | P3 |
| 5 ("cả ngày không commit") | **đã đóng** — §12 :906, §15.2 giả định 2 | P3 |

### Kiểm tệp `docs/inbox/REP-002-cho-nguoi-ky.md` (vòng 9)

- Chữ trích từ SRS ở câu 1, 2, 3, 4 đúng với v0.13. Khuyến nghị và lát bị chặn của cả sáu câu khớp `D-684`, `D-685`, `D-687`, `D-690`, `D-693`, `D-694`, trừ #7.
- Câu 4: ba lớp chặn `0107` → `0109` → `0110` đúng thứ tự ném trong `ShipmentAppService.cs:98-111`. `OrderShippingDirectory` luôn trả `Delivery: null` và `UnitWeightGram: null`. `.DatVanChuyen(` không có lời gọi nào ở `modules/**`, `src/**`. Lớp cài `IShippingCarrierStatusReader` chỉ có trong `test/**`.
- Câu 1: bên nhận `ShipmentDeliveredEto` duy nhất là `ShipmentCodRecordHandlers.cs:69` ⇒ câu "hãng báo đã giao không tự đổi trạng thái trên đơn" đúng.
- Điểm người ký nên biết, tệp chưa nói: theo `D-683` đã chốt, **một** đơn có cả hai ngày thuộc kỳ chốt làm cả lượt không commit, gồm cả doanh thu bán lẻ, cho tới khi mở lại một kỳ (§12 :909). Không tính là phát hiện vì SRS đã ghi rõ.

### Nguồn đồ thị đã dùng — vòng 9

- `graph: mcp__codegraph__codegraph_explore "KhoangTongHop XacDinh TongHopBaoCaoService ChayAsync ChayKhoangAsync ReportingAggregationWorker DoWorkAsync RptWatermark GhiNhan LastRunAtUtc ChanNeuGiaoKyDaChotAsync"` → `tu = mốc + 1 > den` ⇒ rỗng `KhoangTongHop.cs:62-72`; xoá cả ngày không lọc nguồn `:165-166`; `GhiNhan(khoang.Den, …)` cho mọi lượt `:232-241`; mốc nhảy theo `denNgay` `AggDailySales.cs:143-148`; worker một lượt ở ngữ cảnh host `ReportingAggregationWorker.cs:54-79`.
- `graph: mcp__codegraph__codegraph_explore "ReportAdminAppService ClosePeriodAsync DoiChieuKhoangAsync RepPeriodClose Chot ReportRebuildWorker tenant loop CostPriceLookupAdapter CostFeedLookupAdapter"` → chốt kỳ đối chiếu rồi mới băm `:245-259`, còn lệch ⇒ `0014`; rebuild đổi tenant trước UoW `ReportRebuildWorker.cs:99-103`; hai adapter không có `[ExposeServices]`. `KhoangChot.Kiem` đọc bằng `sed`: không chặn kỳ chứa ngày hôm nay.
- `graph: mcp__codegraph__codegraph_explore "ShipmentAppService CreateShipmentAsync 0107 0109 0110 …; ReportAppService GetDoanhThuAsync DaTongHop LayNgayTongHopMoiNhat"` → `DaTongHop = dong.Count > 0` `ReportAppService.cs:101`; thứ tự ném ở `ShipmentAppService.cs:98-111` đọc bằng `sed`.

### Không kiểm được — vòng 9

- Phần kế hoạch chưa có code: khoảng đọc lại, bao đóng S, khoá advisory, lãi gộp, lặp tenant. #1 và #2 suy từ chữ SRS cộng code hiện tại, **chưa** chạy tái hiện. Không chạy `dotnet test`.
- Lỗi DI của port giá vốn (`D-688`) chưa dựng Host để đo; TC-85 sẽ đo. Hành vi `lock_timeout` với advisory lock lấy theo số đo ghi ở `REP-002-arch` §4.2, vòng này không đo lại.

---

# Vòng 8 (19/12/2026) — bản lưu

> Nội dung giữ nguyên từ bản trước. Chỉ đổi hình thức để script đọc đúng vòng hiện tại: tiêu đề mục hạ một cấp, dòng kết luận viết lại dạng "Verdict vòng 8", và cột "Mức" của bảng phát hiện chuyển từ cột 2 xuống cột cuối.

**Verdict vòng 8: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (v0.11 — 19/12/2026, 1203 dòng) |
| Ngày · vòng | 19/12/2026 · **vòng 8** (kiểm nhanh phần đổi của v0.11; vòng 7 cùng ngày `DOC-CHANGES` trên v0.10: 1 P1 + 0 P2 + 3 P3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng **1–1203** (toàn văn) + `docs/nhanh/decisions.md` dòng 595 (`D-567`, tìm vế (4) "chỉ môi trường dev") + code (mục "Nguồn đồ thị") |
| Máy | `check-feature-doc.ps1 -Path <tệp> -WP14` → exit 0, `KET QUA: DAT` (16/16 heading; 18/18 BR có test; mục đối chiếu Nhanh dòng 1118; §15 còn 0 câu `Open`) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** |

### Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đọc toàn văn; đối chiếu bao đóng S §4.2 (291-303) ↔ §7.2 "ba truy vấn" (708) ↔ BR-017 (755) ↔ §11 chuyển đổi `WP-08` (840) ↔ §12 (871-872, 879, 885) ↔ TC-42 ⑪ (978) ↔ dòng tổng (1017); grep `null` khi `CostMissing` / "cả ngày … không commit" / "UoW từng ngày" | 2 P3 (#4, #5) |
| D2 chéo tài liệu / code / D-xx | đồ thị + `Read`: UoW thật của 3 đường ghi, khoá của job / rebuild / chốt kỳ, cổng `0011`; `D-567` (4) | 1 P2 (#1), 1 P3 (#3) |
| D3 cơ chế thực thi | mô phỏng tay bao đóng S cho: ca A (fact `WP-08` ở 28/11, giao + đối soát 05/12, P chưa giao), ca B (L giao 30/11, fact ở 01/12, mở lại tháng 11 rồi rebuild 30/11; thêm L2 giao 29/11 xác nhận 01/12), dòng đổi sang ngày sớm hơn (ca B) và muộn hơn (ca A), dòng đã huỷ, tháng 12 `DaChot` trong ca B, fact `WP-08` có ô đích `DaChot`; thứ tự cổng → xoá → chèn; hội tụ | P1 vòng 7 **đóng**; mở 1 P3 (#2) |
| D4 SQL chạy được | tài liệu **không** có khối `sql`/`powershell`/`bash` (grep ```` ^```(sql\|powershell\|bash\|pwsh\|sh) ```` → 0) | 0 phát hiện |
| D5 test/probe/tệp có thật | đồ thị + `Read`: `ReportingAggregationWorker.cs:65-78`, `ReportRebuildWorker.cs:132-143`, `ReportAppService.cs:259`, `TongHopBaoCaoService.cs:165-177, 277-289, 464-478` — đúng như tài liệu dẫn | 0 phát hiện |
| D6 nhãn tin cậy | đếm lại 79 TC: ✅ 8 (01/03/05/06/09/14/15/33) · 🔶 4 (07/21/24/30) · ⬜ 67 — **khớp** dòng 1017; TC-42 ghi "11 ca" và có đủ ①–⑪ | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 #1–#14 trên phần đổi; mục "Đối chiếu mô hình Nhanh" dòng 1118 có hàng v0.11 (1202) + dòng `graph:` v0.11 (1183); `check:mermaid` 0 lỗi | 0 phát hiện mới |

#### Mô phỏng tay (D3) — tóm tắt

- **Ca A:** S₀ = {05/12} (O nhặt theo `ConfirmedAtUtc`). Nạp đủ 05/12 ⇒ O xếp 05/12; O có fact ở 28/11 (mở) ⇒ nhánh ii, S = {28/11, 05/12}. Fact ở 28/11: O → ô đích 05/12 ∈ S; P chưa giao ⇒ không ô đích ⇒ rời doanh thu. Nạp đủ 28/11 có thể kéo thêm ô `WP-08` khác (dòng giao 28/11, tạo ngày trước) ⇒ lan, nhưng chỉ qua tập ngày hữu hạn (ngày của fact hiện có ∪ ngày mốc giao/xác nhận) ⇒ **hội tụ**. Xoá {28/11, 05/12} rồi chèn ⇒ O một fact ở 05/12, **không** `23505`.
- **Ca B:** S₀ = {30/11}. Nạp đủ 30/11 ⇒ L (mốc giao 30/11, tháng 11 `DaMoLai`) xếp 30/11; fact cũ ở 01/12 (mở) ⇒ S += 01/12. Fact ở 01/12: L2 (giao 29/11) ⇒ ô đích 29/11 ⇒ S += 29/11. Xoá cả ba ô trước rồi chèn ⇒ không `23505` (dòng chuyển sang ngày **sớm hơn**). Tháng 12 `DaChot` ⇒ fact L ở 01/12 rơi nhánh i, giữ nguyên, 01/12 không vào S — đúng `D-114` P4.
- **Dòng đã huỷ** có fact ở ô thuộc S ⇒ không ô đích ⇒ rời doanh thu; ô ngoài S giữ nguyên tới khi backfill (BR-018) — nhất quán.
- **Cổng `0011` cho mọi ô S:** theo nhánh i và quy tắc xếp ngày, dòng nạp mới **không** bao giờ có ô đích `DaChot` (nạp qua mốc giao ∈ D mở ⇒ ô D; nạp qua `ConfirmedAtUtc` ∈ D với mốc giao `DaChot` ⇒ ô D). Cổng chỉ còn là hàng rào TOCTOU — **trừ** fact `WP-08` có ô đích `DaChot` (#2).
- **Rollback:** job một UoW cả lượt (`ReportingAggregationWorker.cs:65-78`) ⇒ lỗi ở ô cuối rollback cả S — khớp TC-42 ⑪ "tiêm lỗi".

### Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "ReportingAggregationWorker DoWorkAsync unit of work; ReportRebuildWorker window UoW report:tong-hop lock; ReportAppService ChayTongHopAsync"` → worker job: `Begin(requiresNew: true, isTransactional: true)` `:65`, `ChayAsync` `:73`, `CompleteAsync` `:78` (một UoW cả lượt); `ReportAppService.ChayTongHopAsync` `:254-260` gọi `ChayAsync` trong UoW request; rebuild giành `ReportingLockKeys.Rebuild(...)` `:102-103` — **không** giành `report:tong-hop`. Xác nhận bằng `Read` `ReportRebuildWorker.cs:127-143` (một UoW mỗi ngày).
- `graph: mcp__codegraph__codegraph_explore "TongHopBaoCaoService ChayKhoangAsync ChayAsync TryAcquireAsync TenKhoaPhanTan ChanNeuGiaoKyDaChotAsync DeleteDirectAsync InsertManyAsync"` → `ChayAsync` giành `report:tong-hop` `:119`; `ChayKhoangAsync` `:258-263` ghi chú "**KHÔNG GIÀNH KHOÁ** (rebuild gọi dưới `report:rebuild`)"; cổng `ChanNeuGiaoKyDaChotAsync` `:464-478` là **một lệnh đọc thường** (`FirstOrDefaultAsync`, không khoá dòng).
- `graph: mcp__codegraph__codegraph_explore "ReportAdminAppService ClosePeriodAsync PeriodClose lock report:period-close Rebuild Running ChanNeuGiaoKyDaChotAsync SnapshotHash"` → `ClosePeriodAsync` `:190-263` chỉ giành `ReportingLockKeys.PeriodClose(tenant)` `:201-202`, đọc `RptAggDailySales`/fact để băm `TinhHashKyAsync` `:551-564`, rồi `Chot(hash…)` `:258-260` — **không** giành `report:tong-hop` hay `report:rebuild`, không kiểm lượt tổng hợp đang chạy.

### Phát hiện

| # | Vị trí | Vấn đề | Đề nghị | Mức |
|---|---|---|---|---|
| 1 | §4.2 dòng 290, 301; BR-017 dòng 755 ("không sửa số kỳ đã chốt"); §12 dòng 867; §8.2 | Cổng `0011` chống ghi vào kỳ chốt là một lệnh **đọc** ở đầu UoW (`TongHopBaoCaoService.cs:466-467`), còn chốt kỳ chỉ giữ `report:period-close` (`ReportAdminAppService.cs:201-202`) ⇒ job (`report:tong-hop`) / rebuild (`report:rebuild`) và chốt kỳ **không** tuần tự hoá. Đường tới lỗi: ngày 03/12 job (T1) qua cổng cho ô 29/11 (tháng 11 còn mở) — đúng ca thường của `D-567` (giao 29/11, đối soát 03/12) và bao đóng S; kế toán chốt tháng 11 (T2) băm `RptAggDailySales` đã commit rồi commit `DaChot`; T1 commit ô 29/11 sau đó ⇒ số tháng 11 đổi **sau** khi chốt, lệch `SnapshotHash`, không lỗi nào. As-built ít lộ vì job chỉ ghi `mốc + 1 → hôm nay`; thiết kế `D-567` + bao đóng S làm job **thường xuyên** ghi ô quá khứ, đúng lúc chốt cuối tháng. Không phải P1: cần hai giao dịch chồng nhau (cửa sổ giây–phút). | Ghi ở §4.2/§12 (hoặc nợ `REP-001` ở §15.1): ghi ô quá khứ phải tuần tự với chốt kỳ — vd `ClosePeriodAsync` giành thêm `report:tong-hop` và khoá rebuild của tenant, hoặc cổng `0011` đọc `RepPeriodCloses` với `FOR SHARE`/advisory lock giữ tới commit. Thêm TC: chốt kỳ chen giữa cổng và commit của lượt job ⇒ một bên chờ/đỏ, số kỳ chốt = số lúc băm. | P2 |
| 2 | §4.2 dòng 297-299; BR-017 dòng 755; §11 dòng 840 | Bao đóng S không nói gì khi "ô đích mới" của một fact đang ở ô thuộc S có mốc giao **và** ngày xác nhận cùng thuộc kỳ `DaChot`. Chỉ fact `WP-08` (theo `CreationTime`) gặp được ca này: ví dụ tháng 11 mở lại, tháng 12 vẫn `DaChot`, rebuild 28/11 có đơn tạo 28/11, giao 03/12, đối soát 05/12. Đọc theo quy tắc xếp ngày ⇒ `Reports:0011` ⇒ cửa sổ rebuild đó đỏ mỗi lần chạy cho tới khi mở tháng 12. Đọc theo "Ô `DaChot` không bao giờ vào S" ⇒ dòng bị xoá khỏi 28/11, không chèn đâu cả ⇒ **thiếu** doanh thu im lặng. Ghi P3 vì §11 nói dữ liệu `WP-08` chỉ ở dev (lưu ý: `D-567` (4) chỉ nói **dòng `Delivered` của `ShpShipments`** là dữ liệu dev, không nói fact `Rpt*`). | Ghi một câu chọn một: ô đích `DaChot` ⇒ `Reports:0011` + log, kèm bước runbook (§11) "rebuild khoảng `WP-08` trước khi chốt kỳ sau"; **cấm** xoá rồi không chèn. Thêm vế vào TC-42 ⑪. | P3 |
| 3 | §12 dòng 879 ("hàng rào cuối, **không** phải đường thường"); §4.2 dòng 300 | Rebuild (`report:rebuild`) và job (`report:tong-hop`) chạy **song song** được (`TongHopBaoCaoService.cs:258-263`). Từ v0.11, S(D) của rebuild gồm cả ô ngoài `[FromDate, ToDate]` (vd 01/12, ô job vừa ghi), S của job lan về ô cũ ⇒ hai giao dịch xoá–chèn cùng ô ⇒ `23505` / lỗi đồng thời của EF ⇒ một bên rollback (an toàn, không đếm đôi), rebuild dừng ở `MotPhan`. Tài liệu chưa nêu đường này. | Ghi ở §12/§8.2: rebuild ‖ job cùng ô ⇒ rollback một bên, chạy lại; hoặc rebuild `DoanhThu` giành thêm `report:tong-hop` khi S vượt khoảng. | P3 |
| 4 | §6.3 dòng 659 | Còn sót đúng chỗ của P3 #2 vòng 7: hàng "Lãi gộp dòng (`LineGrossMarginAmount`)" vẫn ghi "`null` khi `CostMissing`", trong khi §6.1 dòng 594 đã sửa thành "`null` khi `CostAmount` là `null` (`CostMissing` **hoặc** dòng thuộc ô phí `NULL`)". | Chép câu của §6.1 dòng 594 sang §6.3 dòng 659. | P3 |
| 5 | §12 dòng 866; §15.2 dòng 1093 | "ném `0005`/`0008`; cả ngày đó **không** commit" và "cả ngày không commit" trái với "Chiến lược transaction" mới ở §12 dòng 885: job nền **một** UoW cả lượt, `POST /aggregate` UoW request ⇒ lỗi làm **cả lượt** không commit; chỉ rebuild mới là "cả cửa sổ ngày". | Sửa thành "cả lượt (job, `POST /aggregate`) / cả cửa sổ ngày (rebuild) không commit". | P3 |

### Không kiểm được

- **D4:** tài liệu không có khối `sql`/`powershell`/`bash`; vòng này không chạy psql. Thứ tự "xoá hết rồi chèn" trong **một** `SaveChanges` phụ thuộc EF sắp lệnh theo UNIQUE index; chưa đo, TC-42 ⑪ (PostgreSQL thật) sẽ bắt.
- **#1:** suy ra từ code (ba khoá khác nhau, cổng là lệnh đọc thường, PostgreSQL `READ COMMITTED` mặc định), **chưa** dựng hai giao dịch chồng nhau để đo.
- Phần lãi gộp và việc chuyển nguồn `DonHang` chưa có code: chỉ kiểm được tính nhất quán nội tại + khớp `D-566`…`D-571`. Không chạy `dotnet test`. Không mở `SHP-002` (nợ `D-567` (5)).

### Vòng trước (vòng 7 — 1 P1 + 0 P2 + 3 P3)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (dòng `DonHang` đã có fact ở ô mở D′ ≠ D ⇒ `23505`; ca A dữ liệu `WP-08`, ca B mở lại kỳ + rebuild) | đã đóng — §4.2 dòng 292-303 (ba nhánh + bao đóng S, một UoW, cổng → xoá mọi ô → chèn, ngày tăng dần; không "xoá riêng dòng cũ ở D′"); §7.2 dòng 708 (truy vấn thứ ba theo `OrderId`); BR-017 dòng 755; §11 dòng 840 (chuyển đổi `WP-08`: tính lại trong lượt + một lượt rebuild runbook, hệ quả doanh thu ngày cũ đổi); §12 dòng 871-872, 885 (UoW as-built **đúng** code: job một UoW cả lượt, `POST /aggregate` UoW request, rebuild một UoW mỗi ngày); TC-42 ⑪ dòng 978 (ca A, ca B, Σ `Revenue` = Σ fact, tiêm lỗi ⇒ rollback cả S). Mô phỏng tay ca A/ca B/sớm hơn/muộn hơn/huỷ: không `23505`, không đếm đôi, hội tụ. Còn hai lỗ phụ ghi ở #2, #3 vòng 8 | P1 |
| 2 (`LineGrossMarginAmount` `null` chỉ khi `CostMissing`) | đã đóng ở §6.1 dòng 594 + TC-79 dòng 1015; **còn sót** ở §6.3 dòng 659 ⇒ chép lên #4 | P3 |
| 3 (`GetDataQualityAsync` đếm cả fact ô phí `NULL`) | đã đóng — §6.1 dòng 578, §12 dòng 874, TC-79 dòng 1015 ("đếm `CostMissing` = 1 (chỉ dòng của F)") | P3 |
| 4 (TC-71 không nêu kỳ) | đã đóng — TC-71 dòng 1007 "ở ngày thuộc kỳ **mở**/`DaMoLai` (ca kỳ `DaChot` ở TC-79)" | P3 |

> Ghi chú: P1 vòng 7 đóng thật (đọc từng chỗ sửa + mô phỏng, không dựa vào §15.3). #1 vòng 8 (P2) **mới với người kiểm**: có từ thiết kế `D-567` (v0.6), bao đóng S của v0.11 làm job ghi ô quá khứ nhiều hơn; vòng 5–7 bỏ sót. Số TC (79), đếm nhãn và "11 ca" của TC-42 khớp.

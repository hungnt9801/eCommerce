# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 8: 0 P1 · 2 P2 · 6 P3)

> Không sửa đổi nào làm đổi luật nghiệp vụ người đã ký ở `D-658`: câu thêm ở BR-022, TC-04 và TC-08 chỉ ghi rõ mã lỗi. Phần vừa sửa khớp code trên cây làm việc. Hai P2 là chữ cũ chưa cập nhật: cùng một tài liệu vừa nói "đã có" vừa nói "chưa có".

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2900 dòng, v1.12 làm rõ chữ) · `docs/features/sales/sal-003-state-machine-4-truc.md` · `docs/features/cross-cutting/XC-005-observability-log-metric.md` |
| Ngày · vòng | 24/12/2026 · vòng 8 (chỉ phần chưa commit: `git diff -- docs/features`, trên HEAD `4d0efd09`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của ba tệp. Quanh hunk: `sal-006` dòng 92, 740–760, 783, 950–962, 1160–1183, 2826–2895; `sal-003` dòng 325–340, 585–659, 965–981, 1153–1199; `XC-005` dòng 180–262. Code: `git diff -- modules shared src` và ba tệp mới của `Sales.Domain`. `decisions.md` `D-652`…`D-658` |
| Máy | `check-feature-doc.ps1 -WP14`: `sal-006` exit 0 (23/23 BR có test), `sal-003` exit 0 (22/22) · `check:mermaid` 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` 1872 link + 4536 backtick, 0 chết |

graph: `codegraph_explore "OrderReturnService KhoaVaLayAsync LuuAsync LaXungDotPhienBan SalesUowLockHolder TaoPhieuAsync … TraHangAsync RequestReturnAsync ApproveReturnAsync"` → `TaoPhieuAsync → TaoVaThuLaiAsync → LaXungDotPhienBan`; sáu thao tác sau đều vào qua `KhoaVaLayAsync` (`OrderReturnService.cs:564`); hai API cũ chỉ gọi `PhaiQuaPhieuTra`, không đọc đơn (`OrderStatusAppService.cs:145-157`).
graph: `codegraph_explore "Order.ChuyenKetThuc OrderStateMachine … LaHapThu"` → trục 4 có 9 cạnh, gồm hai cạnh về `Open` (`OrderStateMachine.cs:184-207`), không có cạnh tự thân.
graph: `codegraph_explore "eCommerceMetricNames All SalesReturnRequestedTotal …"` → tên mới có trong `All` (`eCommerceMetrics.cs:270`).
graph: `gitnexus context KhoaVaLayAsync` → không thấy ký hiệu (chỉ mục chưa có code mới); đã đọc thẳng tệp.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep `F7`, `F18`, `F19`, `:75`, `kế hoạch`, `chờ ký`, `CR-3`, `RequestReturnAsync`, `TraHangAsync` trên cả hai tệp rồi so với §8.3, §8.5, §36 và `sal-003` §6 | 4 phát hiện (#1, #2, #4, #6) |
| D2 chéo tài liệu / code / D-xx | So từng câu mới với code: khoá, hai đường ra `Return:0002`, mã băm, thử lại số phiếu, `Order:0010` ở ba đường, cửa sổ đổi trả. `D-652` (1)(2), `D-653` (1)–(4), `D-654` (4): khớp. `git diff --word-diff`: BR-022 chỉ thêm một câu, không bỏ chữ nào | 2 phát hiện (#3, #5) |
| D3 cơ chế thực thi | Câu mới ở BR-022 có `Xung_dot_phien_ban_luc_commit…` và `TC08_thao_tac_tren_ban_cu…`; khoá có `TC08_i…`, `Moi_thao_tac_sau_khi_tao…`; `D-653` có `TC48_i_ii…`, `TC48_iii_v…`, `TC48_iv…` | 1 phát hiện (#8, còn từ vòng 7) |
| D4 SQL chạy được | Phần sửa không có khối `sql`, `bash`, `powershell`; 0 migration | 0 phát hiện |
| D5 test/probe/tệp có thật | `OrderReturnTaoPhieuTests.TC36_…` có thật và kiểm đúng điều tài liệu ghi. Mọi `tệp:dòng` **mới** thêm đều đúng dòng | 1 phát hiện (#7, dẫn dòng cũ) |
| D6 nhãn tin cậy | Nhãn ✅ mới đều có code đi kèm. Đếm lại `XC-005`: 65 tên trong registry, bảng 58 dòng, thiếu đúng 7 tên `loyalty_*` | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Tên khoá đủ và đúng quy ước, nhãn metric thuộc tập cho phép, guard mới ghi rõ sai thì ra mã nào | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | `sal-006` BR-016 (dòng 117), ADR-12 (dòng 92), F7 (dòng 1137) so với §8.3 (dòng 759–760) | §8.3 nay ghi sáu thao tác **đã** giữ khoá theo phiếu, còn BR-016 vẫn ghi "kế hoạch; hiện duyệt/từ chối/huỷ/nhận/đóng **không** lấy khoá — F7". Người làm lát `2c` đọc BR-016 sẽ thêm khoá theo phiếu ở lớp ngoài; khoá không vào lại được, nên thao tác chờ 30 giây rồi NÉM `Lock:0001`. Cùng kiểu: F18 (dòng 52, 1147, BR-005 "Code hiện … sai"), F19 (dòng 53, 112, 1148), F7 phần `PayloadHash` (dòng 46, 371, TC-10 "đỏ trên code hiện tại") | Đổi nhãn hiện trạng của F7 (khoá, `PayloadHash`), F18, F19 sang "đã sửa ở `W30-2b`, xem §36" tại các dòng nêu trên. Phần F7 về guard và ETO giữ nguyên là chưa làm |
| 2 | P2 | `sal-003` §3.2 (dòng 327, 334, 337, 338) so với §6.1 (dòng 585), §6.2 (dòng 656) | §6.1 và §6.2 ghi CR-3 **đã ký** (`D-658`) và đã có code; §3.2 vẫn ghi "chưa có code; chờ người ký … Chưa ký thì không code điểm a và c", và cột "Code hôm nay" mô tả code đã bị thay. Nhãn "chờ ký" còn ở dòng 11, 280, 281, 283, 288, 830, 831, 1124, 1199; `TC-34`, `TC-35` ghi "qa viết ở `W30-4`" trong khi test đã có (`OrderReturnTienHoanTests`). Người đọc §3.2 sẽ dừng việc đã được ký, hoặc tưởng `TraHangAsync` chưa bị chặn | Sửa câu trạng thái §3.2 thành "đã ký `D-658`; a ở `W30-2a`, c ở `W30-2b`", đổi "Code hôm nay" thành "Trước CR-3", bỏ nhãn chờ ký ở các dòng nêu trên |
| 3 | P3 | `sal-006` §8.3 #1 (dòng 744), TC-08 (ii) (dòng 956) | "Đã nạp **phiếu** trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi **đơn** cũng đã nạp. `DuyetAsync` đọc phiếu trước, đơn sau (`OrderReturnService.cs:327-333`): nếu commit rơi vào giữa, đơn đã là `ReturnApproved` ⇒ máy trạng thái NÉM `Order:0001`. Test phải nạp sẵn đơn vì đúng lý do này. Vẫn là lỗi, 0 ghi | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 4 | P3 | `sal-006` §6.2 (dòng 584), §12 (dòng 894) | Hai hàng `Return:0002` vẫn chỉ nêu "0 dòng, `ConcurrencyStamp` lệch", thiếu đường `23505` mà BR-022 vừa thêm | Thêm "hoặc `23505` ở unique `VersionAfter`" vào hai hàng |
| 5 | P3 | `sal-006` BR-022, câu mới | Câu chỉ nói "thao tác trên phiếu", nhưng code áp luật này cả cho bước **tạo** phiếu (`OrderReturnService.cs:132-135`) và có test | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 6 | P3 | `sal-006` dòng 336, 606, 899, 1202, 2891 | Vẫn ghi việc chặn `TraHangAsync` và hai API cũ là "chờ người ký G2 (AQ1/AQ10)"; `D-658` đã ký cả hai và §36 ghi đã làm. Các nhãn "chờ người ký G2" khác trong tệp (còn 68 dòng) cũng cũ như vậy | Đổi thành "đã ký `D-658`"; làm cùng lượt với #1 |
| 7 | P3 | `sal-006` và `sal-003`, các dẫn dòng cũ | `OrderReturnService.cs` và `OrderStatusAppService.cs` đổi nhiều nên các dẫn cũ (`:75`, `:82-91`, `:95-98`, `:188-204`, `:149-220`) nay trỏ vào đoạn khác. Máy kiểm link không soi số dòng | Cập nhật khi sửa #1, #2; ở chỗ còn giữ thì dẫn theo tên hàm |
| 8 | P3 | `sal-006` TC-51, §11 (dòng 871) | Còn từ vòng 7 #1: điều kiện thứ năm đã thêm, nhưng chưa có ca nào kiểm "cờ `Sales:Workers:Enabled` tắt ⇒ không đăng ký worker, có log" | Thêm vế này vào TC-51 trước lát `W30-2f` |

## Không kiểm được

- Không đọc lại phần ngoài hunk (theo lời gọi); kết luận các vòng trước cho phần đó giữ nguyên.
- Không chạy `dotnet test`: chỉ đọc test, chưa xác nhận chúng xanh.
- Câu "đo được: huỷ phiếu lệch với đơn ⇒ … vẫn thành `Cancelled`" ở §36: có test rollback của controller, không dựng lại lỗi cũ để đo.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–7 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 7 (23/12/2026, v1.12 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 2 P3)

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — điều kiện thứ năm đã có ở §11 và arch §5.6; ca kiểm cờ tắt chưa có (chép lên #8) | P3 |
| 2 | đã đóng — §15.4 dòng 1 ghi rõ chỉ có tác dụng khi DB chưa có luật điểm | P3 |

### Vòng 6 (23/12/2026, v1.11 — kết luận lúc đó DOC-CHANGES, 0 P1 · 3 P2 · 5 P3)

| # vòng 6 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — E11, §6.2, §3.1 #6, §12 cấm đóng bất kể cấu hình; TC-21 (ii) | P2 |
| 2 | đã đóng — ADR-12, BR-016, §8.2, F13, TC-29 chỉ cấm lồng hai khoá của Sales; bảng khoá có `payments:refund:*` | P2 |
| 3 | đã đóng — hàng riêng ở §12, thông điệp mới ở §6.2, AQ12 ở §15.1; hết câu "luôn được" | P2 |
| 4 | đã đóng — §11 dẫn bốn điều kiện, AQ11 ở §15.1 | P3 |
| 5 | đã đóng — Q22, §11 không cho shop tắt cờ | P3 |
| 6 | đã đóng — §10 ba hàng | P3 |
| 7 | đã đóng — arch §10.1 dẫn §15.4 (còn sót hai dòng mới, ghi ở báo cáo của arch) | P3 |
| 8 | đã đóng — AQ11: phần giữ khoá chặn phát hành | P3 |

### Vòng 5 (23/12/2026, v1.9 — kết luận lúc đó DOC-CHANGES, 0 P1 · 7 P2 · 6 P3)

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–7 | đã đóng ở vòng 6 | P2 |
| 8–13 | đã đóng ở vòng 6 | P3 |

### Vòng 4 (18/12/2026, v1.8 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 5 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–5 | đã đóng ở vòng 5 | P3 |

### Vòng 3 (21/11/2026, v1.7 — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 5 P3)

| # vòng 3 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–2 | đã đóng ở vòng 4 | P2 |
| 3–6 | đã đóng ở vòng 4 | P3 |
| 7 | đã đóng ở vòng 5 — `D-565` | P3 |

### Vòng 2 (21/11/2026, v1.6 — kết luận lúc đó DOC-CHANGES, 1 P1 · 3 P2 · 9 P3)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 3 (`D-139`); phần đơn vị đếm đóng ở vòng 4 | P1 |
| 2 | đã đóng ở vòng 3 phần mã (`D-140`); phần HTTP đóng ở vòng 4 | P2 |
| 3 | đã đóng ở vòng 3 | P2 |
| 4 | đã đóng ở vòng 3 phần tài liệu; dòng đính chính đóng ở vòng 5 (`D-565`) | P2 |
| 5–13 | đã đóng ở vòng 3 (chỗ dẫn cũ của #6 đóng ở vòng 4) | P3 |

### Vòng 1 (v1.3 — trạng thái chốt ở vòng 2)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–3 | đã đóng ở vòng 2 | P1 |
| 4 | đóng ở vòng 3 phần mã; phần HTTP đóng ở vòng 4 | P2 |
| 5–13 | đã đóng ở vòng 2 | P2 |
| 14–24 | đã đóng ở vòng 2 | P3 |

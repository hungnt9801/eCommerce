# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp» (bao cả `REP-001`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.21**, 1361 dòng), `docs/features/reporting/rep-001-read-model-job-tong-hop.md` (**v0.9**, 1234 dòng), `docs/features/reporting/REP-002-arch.md` (**v0.9**, 995 dòng), `docs/features/reporting/REP-001-arch.md` (**v0.5**, 766 dòng), `docs/inbox/REP-002-cho-nguoi-ky.md`. Đều là bản làm việc chưa commit trên `c4979d80` |
| Ngày · vòng | 28/12/2026 · **vòng 13** — kiểm nhanh phần sửa theo `D-711`, `D-712`, `D-713`, trước khi code (`W32-2`, phiên N316) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ `git diff` của năm tệp trên; ba dòng `D-711`, `D-712`, `D-713` nguyên văn. SRS nguyên văn thêm: 316–331, 800, 1336–1361. Arch thêm: 355–366, 759. Phần không đổi chỉ `Grep` |
| Máy | `check-feature-doc.ps1 -WP14` → ĐẠT cho `rep-002` (16/16 heading, 18/18 BR) và `rep-001` (16/16, 17/17) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` không chạy: phần đổi không có khối Mermaid |

Kết quả: **0 P1 · 1 P2 · 4 P3**. Luật khoảng, luật mốc và luật chốt kỳ viết đúng theo ba quyết định; code theo tài liệu thì ra đúng hành vi. **Sửa #1 trước khi giao `be`/`qa`:** danh sách ca cũ phải đổi còn thiếu năm ca.

## Trả lời các điểm được hỏi

| Điểm | Kết luận |
|---|---|
| TC-88 (c) (d) | **Đúng.** (c) trên `b27fcc39` khoảng là D+1..D+3 nên đỏ thật. (d) tính lại bằng tay: `(3,3)` lookback 3 ⇒ đầu 3, bắt buộc 2; `(1,1)` lookback 1 ⇒ đầu 1, bắt buộc 0; mốc 365 ⇒ 366 ngày, chạy được; mốc 366 ⇒ 367 ngày, `0003` |
| TC-89, kỳ chốt chứa ngày của mốc | **Đúng.** Ngày của mốc nằm trước `BatBuocTu` nên `ChonNgayDuocGhi` bỏ ô và ghi một log. Trên `b27fcc39` có 0 log, đỏ đúng chỗ đã ghi |
| TC-94 (b) (e) | **Đúng.** Gọi tay 02–10/12 khi mốc 01/12: `b27fcc39` đẩy mốc (đỏ), theo `D-711` thì giữ. (e): `XacDinh` lấy đầu khoảng = `mốc + 1` nhỏ nhất, khớp code |
| TC-29 của `rep-001` | **Đúng cả bảy ý.** Thứ tự `AlreadyClosed` → `0021` → `0002` khớp `ReportAdminAppService.cs:225-237`. (iii) lúc 00:30 giờ VN sẽ đỏ nếu lấy ngày UTC. (vi) kỳ `DaMoLai` cùng khoá idempotency vẫn đi qua cổng |
| Runbook §7.4, bước trước khi chốt (`D-713`) | **Làm được.** Phản hồi có `mocBanLe`, `mocDonHang` (`ReportingDtos.cs`), `Lock:0001` map `409`, lượt `{}` đẩy cả hai mốc tới hôm nay |
| Runbook §7.4, mốc cũ và gỡ kỳ chốt nhầm | Đúng hướng. Rebuild **không** đụng mốc, nên thứ tự "mở kỳ → rebuild → chờ một lượt" đúng. Hai chỗ thiếu: #2, #3 |
| `D-712`: chỗ đặt phép kiểm | **Đúng.** Rebuild và đối chiếu cùng gọi `KhoangChot.Kiem`, đặt ở đó sẽ chặn nhầm |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | `Grep` `mốc + 1` trong bốn tệp: chỗ còn lại đều là mô tả code cũ hoặc ngày bắt buộc; so SRS §4.2, `rep-001` §3.2, arch §5.3 với nhau | 1 P3 (#4) |
| D2 chéo tài liệu / code / D-xx | So từng ý của `D-711`…`D-713`; đọc `KhoangTongHop`, `GhiNhanKhoang`, `ClosePeriodAsync`, `ChonNgayDuocGhi`; tên trường log ở §13 khớp code | 1 P3 (#5, còn từ vòng 12) |
| D3 cơ chế thực thi | Chạy tay các hàng runbook §7.4 theo code: hai nguồn lệch mốc, mốc trống, ngày của mốc đã chốt, cờ tắt | 2 P3 (#2, #3) |
| D4 SQL chạy được | Phần đổi không có khối `sql`/`powershell`/`bash` | 0 phát hiện |
| D5 test/probe/tệp có thật | Rà mọi ca trong `test/**` gieo mốc, gọi `GhiNhanKhoang`, `XacDinhTuDong` hoặc `ClosePeriodAsync`, so với danh sách ca phải đổi. Ca integration chốt kỳ dùng ngày năm 2024: đúng | 1 P2 (#1) |
| D6 nhãn tin cậy | Phần chưa code đều ghi ⬜ hoặc "code chưa có"; runbook ghi "suy từ code, chưa đo" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Điều kiện sai thì làm gì, biên ngày UTC+7, số ca (99 và 29), mục đối chiếu Nhanh có dòng mới ở cả hai SRS | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | Arch §9.1 :759 | **Câu "Ca cũ đổi kỳ vọng hoặc dời dữ liệu: chỉ các ca hai quyết định nêu tên" sai: code đúng vẫn làm đỏ thêm năm ca không có tên.** Theo `D-711`: `D709_da_co_moc_thi_luat_khong_doi` (`NhipDoTuoiTenantTests.cs:198`, mốc 400, đầu 399, đòi liền); `Moc_xet_lien_rieng_tung_nguon__…` (`DocLaiKhoangTests.cs:450`, đòi `Lui(8)`); `ChayAsync_doc_moc_SAU_khi_co_khoa_ghi_DonHang__…` (`RepVanHanhAppServiceTests.cs:753`, đòi hôm nay − 2). Theo `D-712`: hai ca `TC19_chot_ky_…` (cùng tệp, `:302`, `:322`) chốt tới `HomNay`. Người làm theo câu này hoặc dừng phiên vì "test đỏ ngoài dự kiến", hoặc giữ luật cũ `mốc + 1` cho ca đầu xanh. Suy từ đọc code, chưa chạy. | Bỏ chữ "chỉ", thêm năm ca kèm kỳ vọng mới: ca đầu đổi đầu khoảng thành `Lui(400)`; ca hai `Lui(9)`; ca ba hôm nay − 3; hai ca `TC19` dời dữ liệu và kỳ sang hôm qua. Ghi thêm: `ChotHomNay` (`:414`) dùng chung với `TC99_8_9`, dời thì phải dời cả kỳ gieo sẵn ở `:389`. |
| 2 | P3 | Arch §7.4 :713 | Hàng "Mốc cũ từ 366 ngày" bảo bắt đầu từ "ngày của mốc" nhưng không nói xem mốc ở đâu và lấy nguồn nào khi hai mốc khác nhau. `ngayTongHopMoiNhat` trả nguồn **mới nhất**; dùng nó thì nguồn chậm đứng yên và job vẫn ném `0003`. Lượt `{}` lúc này cũng ném `0003` nên không đọc được mốc. | Thêm: lấy mốc **nhỏ hơn** trong hai nguồn. Cách xem: gọi `POST /aggregate` cho riêng hôm nay (có cả `tuNgay`, `denNgay`) rồi đọc `mocBanLe`, `mocDonHang`; lời gọi đó là khoảng hở nên không đẩy hai mốc này. |
| 3 | P3 | Arch §7.4 :713 | Cùng hàng: "phải mở lại kỳ trước" thiếu bước rebuild `DoanhThu` từ ngày đầu của kỳ (`D-711` (5)), và không nhắc cờ tắt thì chưa chốt lại được (`0021`). Hai hàng gỡ khác đều có. | Thêm hai ý đó, hoặc dẫn sang hàng `D-710`. |
| 4 | P3 | Arch §12 :890, :918 | V25 còn ghi "Giao `ba`, trước code" và trích số dòng của `rep-002` v0.20. `ba` đã sửa xong ở v0.21 và `rep-001` v0.9. | Đổi thành "Đóng: `rep-002` v0.21, `rep-001` v0.9; chờ người ký ở `W32-n`". |
| 5 | P3 | SRS §11 ↔ `docs/ops/REP-001-deploy.md:45`, `:79` | Còn từ vòng 12 (#4): tài liệu vận hành vẫn bảo đặt `Reporting:NhipJobPhut` trong `.env`, khoá này không còn được đọc. | Sửa theo §11, muộn nhất ở `W32-5`. |

## Việc ngoài phần đổi (không tính phát hiện)

- Danh sách ca ở `D-711` ⑥ và `D-712` ⑥ thiếu đúng năm ca của #1. Không cần sửa dòng quyết định, chỉ cần arch §9.1 ghi đủ.
- Chú thích `NgayChuaTongHop` (`KhoangTongHop.cs:30-33`), phần đầu lớp, và câu log "giữ nguyên mốc" (`TongHopBaoCaoService.cs:357-359`) đang tả luật cũ. `be` nên sửa cùng commit `D-711`.

## Vòng trước (vòng 12, 27/12/2026: 0 P1, 1 P2, 7 P3)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 12 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (gỡ kỳ chốt nhầm thiếu bước rebuild) | **đã đóng** — arch §7.4, SRS §4.2 | P2 |
| 2 (cờ tắt thì chưa chốt lại được) | **đã đóng** — arch §7.4, SRS §4.2 | P3 |
| 3 (arch §5.4, §5.7 tả code cũ) | **đã đóng** | P3 |
| 4 (`docs/ops/REP-001-deploy.md` còn khoá cũ) | còn — chép lên #5 | P3 |
| 5 (đặt nhịp qua biến môi trường phải khởi động lại) | **đã đóng** — SRS §11 | P3 |
| 6 (TC-43, một trong hai nguồn trống) | **đã đóng** | P3 |
| 7 (ngoại lệ tồn kho rỗng) | **đã đóng** — arch §7.4 | P3 |
| 8 (tên trường log) | **đã đóng** — SRS §13 | P3 |
| Ngoài phần đổi: job nghỉ dài làm ngày của mốc thiếu doanh thu | đã có quyết định `D-711`, code chưa sửa | — |

Nguyên văn vòng 12: `git show cc784d69:docs/reviews/REP-002-docreview.md`. Vòng 11: `git show ffd39434:docs/reviews/REP-002-docreview.md`. Vòng 8, 9, 10: `git show c993fd31:docs/reviews/REP-002-docreview.md`.

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "KhoangTongHop XacDinhTuDong XacDinh BatBuocTu GhiNhanKhoang ClosePeriodAsync KhoangChot Kiem ChonNgayDuocGhi RptWatermark ReopenPeriodAsync"` → khoảng tự động bắt đầu ở `mốc + 1` (`KhoangTongHop.cs:41-50`); luật liền qua `NgayChuaTongHop` (`AggDailySales.cs:181`); thứ tự cổng chốt kỳ (`ReportAdminAppService.cs:223-261`); `GhiNhanKhoang` có ca gọi ở `DocLaiKhoangTests` **và** `NhipDoTuoiTenantTests`, từ đó ra #1. `ChayKhoangAsync` không đụng mốc: xác nhận bằng đọc nguyên văn.

## Không kiểm được

- Không chạy build hay test. "Đỏ trên `b27fcc39`" và năm ca ở #1 suy từ đọc code.
- Không đọc toàn văn bốn tệp; phạm vi được giao là phần đổi.

# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp» (bao cả `REP-001`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.22**, 1370 dòng), `docs/features/reporting/rep-001-read-model-job-tong-hop.md` (**v0.9**, 1235 dòng), `docs/features/reporting/REP-002-arch.md` (**v0.10**, 1004 dòng), `docs/features/reporting/REP-001-arch.md` (**v0.5**, 766 dòng), `docs/inbox/REP-002-cho-nguoi-ky.md`. Đều là bản làm việc chưa commit trên `957f3d94` |
| Ngày · vòng | 28/12/2026 · **vòng 14** — kiểm nhanh phần sửa theo `D-714` và theo code đã commit `1274be22`, `7d64970c`, `957f3d94` (`W32-2`, phiên N316) |
| Người kiểm | agent `docrev` (cùng ngữ cảnh với vòng 13) |
| Đã đọc | Toàn bộ `git diff` của năm tệp; `D-714` nguyên văn; code `b27fcc39..957f3d94` của phần tổng hợp, chốt kỳ, lãi gộp, DTO, controller, map lỗi. SRS nguyên văn thêm: 612–646. Arch thêm: 614–650, 718. Phần không đổi chỉ `Grep` |
| Máy | `check-feature-doc.ps1 -WP14` → ĐẠT cho `rep-002` (16/16 heading, 18/18 BR) và `rep-001` (16/16, 17/17) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` không chạy: phần đổi không có khối Mermaid |

Kết quả: **0 P1 · 0 P2 · 4 P3**. Tài liệu khớp `D-714` và khớp code. Bốn P3 đều là nhãn hoặc số dòng cũ, không làm code sai.

## Trả lời các điểm được hỏi

| Điểm | Kết luận |
|---|---|
| `D-714` (1) (2): lọc `Sku`, `0018` xét cả phạm vi | **Khớp code** (`ReportAppService.cs:278-300`): `TinhPhamVi` chạy trên mọi SKU, lọc sau khi gộp hàng, `0018` xét `tong.CostMissing` |
| `D-714` (4) (5): cầu nối lệch 0 đồng | **Khớp.** `CauNoi` lấy `GrossProfitAmount` của kỳ, không tính lại. TC-100 ②: 3 × 3.330,33 = 9.990,99, đúng với ca PostgreSQL |
| `D-714` (6): ba trường mới | **Khớp** `ReportingDtos.cs`; `DaTongHop = o.Count > 0`. Ngoại lệ ở BR-013 đã ghi và đã đưa vào gói ký |
| `D-714` (7): việc của `ba`, `arch`, `be` | **Đủ:** §6.1, BR-013, §10, §14; arch §6.4, §9.2; ba chú thích DTO |
| `D-711`, `D-712`, `D-713` sau khi có code | **Khớp** (`KhoangTongHop.cs:43-61`, `AggDailySales.cs:182`, `ReportAdminAppService.cs:241`). Không còn câu "code chưa có" cho ba quyết định này |
| Tên ca TC-29, TC-88, TC-89, TC-94 (e), TC-100 | **Có thật**, đúng tên và đúng tầng (unit hay integration) ghi trong tài liệu |
| Số dòng ở arch §9.1 | **Đúng.** Cộng lại từ `git show --numstat`: `1274be22` 50 + 370, `7d64970c` 646 + 1324 |
| Gói người ký ở inbox | **Đủ** hai điểm cần ký (`D-712`, `D-714`) và phần đi kèm; lời văn khớp SRS |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §6.1, BR-002/003/013, §10, TC-100 với nhau và với arch §6.4, §9.2; `Grep` "kế hoạch", `0018`, "code chưa" | 1 P3 (#1) |
| D2 chéo tài liệu / code / D-xx | `D-714` từng ý; DTO, quyền, map `409`, số route (17, trong đó 11 `GET`); số dòng trích dẫn | 2 P3 (#2, #3); 1 P3 còn từ vòng 12 (#4) |
| D3 cơ chế thực thi | Mỗi luật mới của `D-714` có ca đỏ khi vi phạm (TC-100 ①–④); runbook "Mốc cũ" ở arch §7.4 chạy tay lại theo code | 0 phát hiện |
| D4 SQL chạy được | Phần đổi không có khối `sql`/`powershell`/`bash` | 0 phát hiện |
| D5 test/probe/tệp có thật | `Grep` mọi tên ca trích trong phần đổi; đọc ba ca `D714_i`, `D714_ii`, `D714_iv` | 0 phát hiện |
| D6 nhãn tin cậy | TC-100 để ⬜, tổng 8 / 4 / 88 = 100; mục trạng thái ghi rõ chưa qua `rev` | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Giá trị sai thì làm gì, tiền không làm tròn lại, mục đối chiếu Nhanh có dòng `D-714` | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | SRS §6.4 :727, :730; §6 :605; §9 :862 | Còn ghi "(kế hoạch)" hoặc ⬜ cho `0018`, `0021` và quyền của `GetGrossMarginAsync`, trong khi §6.1, §6.2 đã ghi có code. Cả hai mã đang được ném và map `409`. | Bỏ nhãn ở bốn chỗ. `0019`, `0020` giữ "(kế hoạch)". |
| 2 | P3 | SRS §11 :903, :904; §6.2 :687; "Trạng thái triển khai" :1368 | Số dòng lệch sau `7d64970c`: `ReportAppService.cs:79,110,256` nay là `:83,114,260`; `TongHopBaoCaoService.cs:223-241` nay là `:227-245`; `ReportingAggregationWorker.cs:152-168` và `ReportAppService.cs:388-404` cũng đã dời. Arch đã cập nhật, SRS thì chưa. | Cập nhật bốn chỗ, hoặc bỏ số dòng và chỉ ghi tên hàm. |
| 3 | P3 | SRS §6.1 :615 | Đầu vào `GetDataQualityAsync` ghi `{ TuNgay, DenNgay }` như bắt buộc. Code cho để trống cả hai (`DataQualityInput`), khi đó lấy 30 ngày gần nhất. | Ghi `{ TuNgay?, DenNgay? }` và "luật khoảng như `GetDoanhThuAsync`". |
| 4 | P3 | `docs/ops/REP-001-deploy.md:45`, `:79` | Còn từ vòng 12: vẫn bảo đặt `Reporting:NhipJobPhut` trong `.env`, khoá này không còn được đọc. | Sửa theo SRS §11, muộn nhất ở `W32-5`. |

## Vòng trước (vòng 13, 28/12/2026: 0 P1, 1 P2, 4 P3)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 13 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (arch §9.1 thiếu năm ca cũ phải đổi) | **đã đóng** — năm ca đã đổi ở `1274be22`, arch §9.1 ghi lại | P2 |
| 2 (mốc cũ: lấy mốc nào, xem ở đâu) | **đã đóng** — arch §7.4 :718 | P3 |
| 3 (mốc cũ: thiếu bước rebuild và `0021`) | **đã đóng** — cùng hàng | P3 |
| 4 (V25 còn ghi "Giao `ba`") | **đã đóng** — arch §12 | P3 |
| 5 (`docs/ops/REP-001-deploy.md` còn khoá cũ) | còn — chép lên #4 | P3 |
| Ngoài phần đổi: chú thích `NgayChuaTongHop`, câu log "giữ nguyên mốc" tả luật cũ | đã sửa ở `1274be22` | — |

Nguyên văn vòng 13: `git show 46f9387d:docs/reviews/REP-002-docreview.md`. Vòng 12: `git show cc784d69:docs/reviews/REP-002-docreview.md`. Vòng 11: `git show ffd39434:docs/reviews/REP-002-docreview.md`. Vòng 8, 9, 10: `git show c993fd31:docs/reviews/REP-002-docreview.md`.

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "KhoangTongHop XacDinhTuDong NgayChuaTongHop GhiNhanKhoang KhoangChot KiemDaKetThuc ClosePeriodAsync ChonNgayDuocGhi XacDinhKhoangAsync"` → khoảng tự động gồm ngày của mốc (`KhoangTongHop.cs:43-61`); liền ⇔ `tuNgay ≤ mốc` (`AggDailySales.cs:182`); thứ tự `AlreadyClosed` → `0021` → `0002` → `0012` (`ReportAdminAppService.cs:225-259`). Phần lãi gộp (`ReportAppService.cs`, `TongHopLaiGop.cs`) xác nhận bằng đọc nguyên văn.

## Không kiểm được

- Không chạy build hay test: cổng `kiem-tat-ca` đang chạy nền. Kết quả xanh hay đỏ của các ca lấy theo cổng đó, không theo tệp này.
- Không đọc toàn văn bốn tệp; phạm vi được giao là phần đổi.

# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp» (bao cả `REP-002-arch`, `REP-001`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.23**, 1385 dòng), `docs/features/reporting/REP-002-arch.md` (**v0.11**, 1016 dòng), phần bổ sung v0.23 ở `docs/inbox/REP-002-cho-nguoi-ky.md`. Tại `68cf5b99` |
| Ngày · vòng | 28/12/2026 · **vòng 15** — kiểm nhanh phần sửa theo `D-717` và theo code sửa sau review `b5abffda`, `6a44893b` (`W32-4`, phiên N318) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ diff của `07f8af0b` và `68cf5b99` cho hai tài liệu, diff của tệp inbox; `D-717` nguyên văn; `REP-002-a-review`. SRS nguyên văn thêm: 284–329. Arch thêm: 709–754. Code: `BaoDongNgay.cs`, `BoNapDon.cs`, `ReportAppService.cs`, `ReportsController.cs`, `ReportAdminAppService.cs` (rebuild, mở kỳ), DTO, `page.tsx`, `GrossMarginView.tsx`. Phần không đổi chỉ `Grep` |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-002` → ĐẠT (16/16 heading, 18/18 BR) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` không chạy: phần đổi không có khối Mermaid |

Kết quả: **0 P1 · 2 P2 · 4 P3**. Tài liệu khớp code sửa sau review và `D-717`.
Hai P2 cùng ở bước (1) của hàng runbook `D-717` (arch §7.4): làm đúng chữ thì lời gọi rebuild bị từ chối, và lần gọi lại không chạy gì. Nên sửa trước `W32-5`, là lúc runbook được dùng.

## Trả lời các điểm được hỏi

| Điểm | Kết luận |
|---|---|
| Bao đóng S (SRS §4.2, arch §5.4) | **Khớp** `BaoDongNgay.cs:113-154`: ngày yêu cầu nhận mọi ứng viên; ngày kéo thêm lọc bằng `ThuocO`; đơn bị kỳ chốt chặn vẫn nhận để ném `0011`; đơn bị loại không vào `daXep` |
| Đọc trên một ảnh dữ liệu (arch §4.2, §6.4) | **Khớp** `ReportAppService.cs:273-276`, `:327-338`, `:373-380`. Trong UoW đó chỉ gọi `DocKyDaChotAsync`, không giành khoá |
| `D-717` (3): câu ở SRS §5.2.2, arch §5.5 | **Khớp** `TongHopBaoCaoService.cs:528-568`. `Grep` "vẫn vào được" chỉ còn ở phần lịch sử và đối chiếu |
| Runbook `D-717` | Endpoint, `"projection": 0`, `tuNgay`/`denNgay`, `costMissingCount`, ngưỡng 20 ký tự khi mở kỳ đều có thật. **Bước (1) chưa chạy được đúng chữ:** #1, #2 |
| Runbook `D-713` | **Chạy được:** thân `{}`, `mocBanLe`, `mocDonHang` có trong `KetQuaTongHopDto` |
| Tên test, số dòng test | **Có thật:** `BaoDongNgayTests.cs:246-333`; hai ca `D717_…` ở `ReportingCongKyChotHostTests.GiaVon.cs:189,203`, nội dung đúng TC-84 ③ ④ |
| Màn doanh thu (SRS §10) | **Khớp** `page.tsx:92-222`, `RevenueStats.tsx:41-43`, `GrossMarginView.tsx:61-69`; nút CSV khoá khi 0 hàng (`ExportButton.tsx:121`); câu hướng dẫn không xét quyền |
| Gói người ký ở inbox | **Đủ** ba thay đổi chữ đã ký của v0.23 (§5.2.2, §4.2, §10); lời văn khớp SRS |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §4.2 với bao đóng S ở trên nó và với arch §5.4, K6; so §0, §6, §9, §10 với mục "Trạng thái triển khai"; `Grep` "REPEATABLE READ", "chưa có `AsOfUtc`" | 2 P3 (#3, #4) |
| D2 chéo tài liệu / code / D-xx | Từng câu đổi so với code nguyên văn; `D-717` (1)–(4); mọi số dòng mới trích | 1 P3 (#5) |
| D3 cơ chế thực thi | Chạy tay runbook `D-717` theo `StartRebuildAsync`, gồm nhánh "duyệt nốt rồi làm lại (1)" và nhánh mở lại kỳ | 1 P2 (#2) |
| D4 lệnh chạy được | Phần đổi không có khối `sql`/`powershell`/`bash`. Lời gọi HTTP trong runbook đối chiếu với DTO, chưa gọi thật | 1 P2 (#1) |
| D5 test/probe/tệp có thật | Mở từng tệp test được trích ở phần đổi | 0 phát hiện |
| D6 nhãn tin cậy | Các ô đổi ⬜ → ✅ ở §6.1–§6.4, §9 đều có code thật; TC-84 vẫn để ⬜; mục trạng thái ghi rõ `rev` chưa chấm lại | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Có dòng `D-717` ở mục đối chiếu và dòng lịch sử v0.23; không đổi công thức tiền | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | arch §7.4 `:730`, bước (1) | Thân lời gọi rebuild thiếu trường. `StartRebuildInput` cần `fromDate`, `toDate`, `reason` (≥ 10 ký tự); runbook chỉ nêu `"projection": 0`. Thiếu `reason` ⇒ `400` `Reports:0016`. Tên ngày cũng khác bước (2): người làm chép `tuNgay`/`denNgay` sang thì hai trường thật giữ mặc định `0001-01-01`, `KhoangChot.Kiem` cho qua, lượt chạy `Succeeded` ở sai ngày (suy từ code, chưa gọi thật). | Ghi đủ thân: `{ "fromDate": "…", "toDate": "…", "projection": 0, "reason": "…" }`, `reason` ≥ 10 ký tự, quyền `eCommerce.Reports.Rebuild`; nói rõ rebuild dùng `fromDate`/`toDate`, còn `data-quality` dùng `tuNgay`/`denNgay`. |
| 2 | P2 | arch §7.4 `:730`, "duyệt nốt rồi làm lại (1)" | Gọi lại cùng khoảng và cùng `reason` thì **không chạy gì**: `StartRebuildAsync` trả lượt cũ, đang ở `Succeeded` (`ReportAdminAppService.cs:103-110`, khoá ở `RepIdempotency.cs:15`). Người làm thấy `Succeeded`, `costMissingCount` không giảm, dễ kết luận là còn thiếu thật rồi chốt kỳ trống lãi gộp. Có lượt rebuild doanh thu khác đang chờ hoặc đang chạy thì cũng nhận lại lượt đó, khoảng ngày khác (`:116-124`). | Thêm: mỗi lần làm lại phải ghi `reason` **khác** lần trước. Chỉ tính là đã chạy khi phản hồi có `alreadyRequested = false`; nhận `true` thì chờ lượt kia xong rồi gọi lại với `reason` mới. Theo dõi bằng `GET /api/v1/reports/rebuild/{id}`, `status` = `2` là `Succeeded`. |
| 3 | P3 | arch §4.2 `:214` | Còn ghi "mặc định, repo không đặt khác" cho `READ COMMITTED`, trong khi `ReportAppService.cs:375` nay đặt `RepeatableRead`; câu sau cùng gạch đầu dòng nói đúng điều này. | Đổi thành "mặc định; chỉ đường đọc lãi gộp đặt khác, §6.4". |
| 4 | P3 | SRS §0 `:46` | Hàng "Độ tươi dữ liệu" còn ghi "**chưa** có `AsOfUtc`/`IsStale`", ngược với §6.2 `:691` và §10. Hàng lãi gộp ngay trên (`:42`) đã sửa. | Đổi thành ✅, trích `ReportingDtos.cs:72,75`, `LayDoTuoiAsync`. |
| 5 | P3 | SRS §6 `:606`, `:607` | Mục "Trạng thái triển khai" nói §6.1–§6.4 đã theo code hiện tại, nhưng hai hàng đầu §6.1 còn số dòng cũ: `ReportAppService.cs:26-393` (tệp nay 642 dòng), `ReportsController.cs:20-133`, "từ `:69` là 10 route vận hành" (nay từ `:88`; `:68` là `data-quality`, thuộc `REP-002`). | Cập nhật hai hàng, hoặc bỏ số dòng, chỉ giữ tên lớp. |
| 6 | P3 | `docs/ops/REP-001-deploy.md:45`, `:79` | Còn từ vòng 12: vẫn bảo đặt `Reporting:NhipJobPhut` trong `.env`, khoá này không còn được đọc. | Sửa theo SRS §11, muộn nhất ở `W32-5`. |

## Vòng trước (vòng 14, 28/12/2026: DOC-OK, 0 P1, 0 P2, 4 P3)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 14 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (nhãn "kế hoạch" ở `0018`, `0021`, quyền lãi gộp) | **đã đóng** — SRS §6.1, §6.4, §9 | P3 |
| 2 (số dòng cũ ở §11, §6.2, "Trạng thái triển khai") | **đã đóng** — bốn chỗ đã đúng code hiện tại | P3 |
| 3 (`GetDataQualityAsync` ghi hai ngày như bắt buộc) | **đã đóng** — §6.1 `:619` | P3 |
| 4 (`docs/ops/REP-001-deploy.md` còn khoá cũ) | còn — chép lên #6 | P3 |

Nguyên văn vòng 14: `git show 2ef13fa4:docs/reviews/REP-002-docreview.md`. Vòng 13: `git show 46f9387d:docs/reviews/REP-002-docreview.md`. Vòng 12: `git show cc784d69:docs/reviews/REP-002-docreview.md`. Vòng 11: `git show ffd39434:docs/reviews/REP-002-docreview.md`. Vòng 8, 9, 10: `git show c993fd31:docs/reviews/REP-002-docreview.md`.

Từ vòng 11, `REP-002-arch` được kiểm chung ở tệp này; `docs/reviews/REP-002-arch-docreview.md` giữ kết quả của arch v0.5.

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "BaoDongNgay.cs BaoDongNgay TinhAsync ThuocO Xep YeuCau"` → `BaoDongNgay.cs:113-154` lọc ngày kéo thêm bằng `ThuocO`; một bên gọi `TinhVaGhiAsync`.
- `graph: mcp__codegraph__codegraph_explore "StartRebuildAsync ReportAdminAppService StartRebuildInput ClosePeriodAsync ReopenPeriodAsync RepPeriodClose MoLai"` → `StartRebuildAsync` (`ReportAdminAppService.cs:86-144`) trả lượt cũ khi trùng khoá hoặc đang có lượt khác; `MoLai` đòi ≥ 20 ký tự.
- `graph: mcp__codegraph__codegraph_explore "RepIdempotency Rebuild StartRebuildInput LanChayDto DataQualityInput ClosePeriodInput KetQuaTongHopDto"` → khoá rebuild gồm khoảng và băm của `reason`; tên trường các DTO.

## Không kiểm được

- Không gọi API thật, không chạy build hay test. #1 và #2 suy từ code; ca `D717_…rebuild_khoang_do…` chỉ thử một lần gọi với `reason` hợp lệ.
- Không đọc toàn văn hai tài liệu; phạm vi được giao là phần đổi.

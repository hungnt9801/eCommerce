# UI-48 — Việc ngoài phạm vi hàng `U48-1` (ghi nhận, không làm)

- **Ngày:** 02/12/2026 · **Vai:** `ux` (phiên N161, hàng `U48-1`, chuỗi `ui-1`) · **Đặc tả:** [`docs/ui/08-chuyen-dot-1.md`](../ui/08-chuyen-dot-1.md)
- **Căn cứ:** hàng `U48-1` chỉ giao **đặc tả** 11 màn + 5 component đợt 1. Các mục dưới **phát hiện khi viết đặc tả** nhưng
  **không** thuộc vùng ghi của hàng (`docs/ui/08-chuyen-dot-1.md`) hoặc cần đổi tài liệu đã `DOC-OK` (`05`/`06`) / API gói
  (`packages/ui`) ⇒ ghi lại, **không** sửa.

| # | Việc | Nguồn / bằng chứng | Vì sao ngoài phạm vi | Đề xuất |
|---|---|---|---|---|
| 1 | Ghi ràng buộc `FormField` **thay** `Form`+`FormItem` cho màn kiểu `BillForm`/`PromotionForm`/`TemplateForm` vào `06` §6.5 | `07` §8.6; `D-366`; `06` §6.1 vẫn mô tả `FormItem` là đường chính | `06` đã `DOC-OK` (của `U46-1`); `ux` hàng `U48-1` không được sửa `06` | `decider`/ORCH mở hàng vá `06` trước `U48-3`, hoặc ghi nhận `08` là nguồn cho đợt 1 |
| 2 | Ghi ràng buộc `Pagination` phải giữ cỡ trang hiện có (30/50/200) qua `pageSizeOptions` vào `05` §6 | `05` BR-10 cố định 20/50/100; `customer/list` đang 30, `queue`/`promotion` 50, `templates`/`batches` 200 | `05` đã `DOC-OK`; đổi mặc định sẽ đổi lời gọi API (D6) | Hàng vá `05` **hoặc** giữ `08` §1.5 Q3 làm nguồn tạm |
| 3 | Ghi ràng buộc `DataTable` cần cơ chế mở dòng **bằng bàn phím** (nút `aria-expanded`) cho hàng đợi vào `05` §3.2 | `00-kiem-ke.md` A-01; `QueueTable.tsx:95-130` (`<tr onClick>`) | `05` đã `DOC-OK`; `08` chỉ mô tả cách ghép trong màn | Hàng vá `05` (thêm ví dụ hàng mở rộng) |
| 4 | `TreeView` **không** có slot node sửa được ⇒ không thể thay khung `TreeBuilder` như `00b` §1.2 gợi ý | `packages/ui/src/patterns/TreeView/TreeView.tsx:35-76`; `08` §1.5 Q2 | Mở rộng API `TreeView` (`renderNode`/`editable`) là thay đổi `packages/ui` — `WP-48` không sửa gói | Nếu người/`decider` muốn, mở hàng `ds` riêng (kèm story/test) sau `WP-48` |
| 5 | Drawer <1024 cho Sidebar (Q4) | `07` §1.5 Q4; `handover-n160.md` §5 #4/#6; `08` §1.5 Q1 | Đổi cấu trúc/API shell — ngoài phạm vi 11 màn; chưa chốt | `decider` chốt trước `U48-2`; nếu (a) mở hàng `ds`/`fe` riêng |
| 6 | Nợ `critical label` ở `pos/bill` (còn lại sau khi vá `settings/staff`) | `07` §8.5; `00-kiem-ke.md` A-03/A-05 | `pos/bill` thuộc `WP-50`; hàng `U48` chỉ giao `settings/staff` | `WP-50` (giữ nợ, không hạ chuẩn) |
| 7 | Chuẩn hoá `Badge` trạng thái nghiệp vụ (khuyến mại, hàng đợi, lô) thành pattern dùng chung | `promotion/page.tsx:220-232`; `TreeBuilder.tsx:315-424` dùng hex | `00b` chưa có pattern `StatusBadge`; `WP-48` chỉ đổi sang `Badge` + token | Cân nhắc `WP-49`/`WP-51` nếu nhiều màn lặp lại |

> Không mục nào ở trên được coi là “đã làm” ở `U48-1`. Nếu ORCH muốn đưa mục nào vào `WP-48` ⇒ cập nhật hàng bảng phiên trước khi làm.

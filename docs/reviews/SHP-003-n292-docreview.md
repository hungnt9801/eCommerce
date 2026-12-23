# Doc review — N292, kiểm nhanh phần vừa sửa: `shp-001` §10 (ô COD) · `shp-003` "Trạng thái triển khai"

**VERDICT: DOC-OK** (0 P1 · 0 P2 · 4 P3)

| | |
|---|---|
| Tài liệu | (1) `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` §10 dòng 1050, §15.4 dòng 1568 · (2) `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` mục "Trạng thái triển khai" dòng 1501–1531 |
| Ngày · vòng | 23/12/2026 · phiên N292, hàng `W28-4`, vòng 1 của phần sửa. Commit `2ae8483e` và `66f781d5`, xem tại `47e2da9c` |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | **Không** đọc toàn văn (theo phạm vi ORCH giao). Diff phần `docs/features` của `2ae8483e`, diff `shp-003` và `XC-005` của `66f781d5`; `shp-003` 1026–1053 (§10), 1501–1531; `shp-001` 1050, 1568, 1595–1609. Đọc một phần (dòng dài bị cắt): `shp-003` §3.2, §3.3, §15.4; `D-637`…`D-642` (`D-642` không đọc hết). Đọc hết: `D-635`, `D-636`, `D-643`, `D-644` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 cho cả hai tài liệu (28/28 và 23/23 BR có test) · `kiem-link-tai-lieu.ps1` → exit 0, 0 tham chiếu chết |

Truy vấn đồ thị:

- graph: codegraph_explore "CodPanel CodView CodActions DiscrepancyTable ShipmentCodDto DiscrepancyDto OrderShipmentPanel" → `OrderShipmentPanel` → `CodPanel` → `CodView` → `CodActions`; `ShippingDiscrepanciesPage` → `DiscrepancyTable`.
- graph: codegraph_explore "OrderShipmentPanel.tsx:247-276 CodView.tsx:118-206 CodActions.tsx:264-420" → khối COD nằm ngay dưới thẻ vận đơn (`:255-257`).
- graph: codegraph_explore "CodReconcileJob MaxMoiNhip CodLedgerReader … CodProviderGate" → trần 100; `CodLedgerReader.cs:34-65` join trong với `ShpCodRecords`.
- graph: codegraph_explore "OrderCodAdjustmentHandler Order.CapNhatCodTheoVanDon Order.DatVanChuyen ShipmentCodRecordCreatedHandler IdempotencyGuard" → handler NÉM khi lỗi; `DatVanChuyen` chỉ có test gọi.
- graph: codegraph_explore "ShipmentCodRecordCreatedHandler … ShipmentCodAdjuster VerifyAsync RequestAsync …" → guard của yêu cầu và xác thực chạy ở ngữ cảnh tenant; handler tạo dòng sổ chạy ở host.
- graph: gitnexus context "DatVanChuyen" → 0 bên gọi trong code sản phẩm (chỉ mục trễ 821 commit; đã xác nhận lại bằng codegraph và grep `src`, `modules`).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | `shp-001`: grep "đổi COD", `ADR-07`, `0106`, `TC-19` toàn tệp. Ô COD vẫn "không có ô nhập/không có nút sửa"; việc đổi thuộc `SHP-003`, khớp §0.1 `ADR-07`. Chữ `0106` giữ nguyên theo `D-644` (3). `shp-003`: dòng 16–21 so với §10 và §3.3; dòng 20 mô tả đúng chỗ lệch của ghi chú §10 | 1 P3 (#1) |
| D2 chéo tài liệu / code / D-xx | Chuỗi vi/en ở §10 = `D-644` (1) = `messages/vi.json:1944`, `en.json:1944`; tên khối = `common.cod.title` (`:1726`). Dòng 16: route và 4 tệp có thật. Dòng 17: `D-537` ghi nợ danh sách vận đơn cho `WEB-001`; `app/[business]/shipping` chỉ có `carriers`, `discrepancies`, `rates`. Dòng 18: 5 trường đều chưa có trong `ShipmentCodDtos.cs:9-25`, `ShipmentDeliveryDtos.cs:72-95`; hành vi `0101` khớp `CodActions.tsx:182-184`, `:292`. Dòng 19: `cod.ts:120`, `ShippingHubConsts.cs:54` đúng. Dòng 20: nhãn `vi.json:1749-1756` theo §3.3. Phần BE: dòng 7 (`CodReconcileJob.cs:36`, `:265-267`), 8 (`CodReconcileJob.cs:232`, `CodStaleRequestJob.cs:193`, `OrderCodAdjustmentHandler.cs:53`), 10 (`Order.cs:295`, `:364`), 12–13 (`CodLedgerReader.cs:40`, `:58-62`), `0013` ⇒ `409` (`eCommerceHttpApiHostModule.cs:591`) | 1 P3 (#3) |
| D3 cơ chế thực thi | Phần sửa không thêm BR. Đối chiếu ca test mà `D-643` ⑥, `D-644` ⑥ giao cho `W28-4` với dòng 21 và `cod.test.ts` | 1 P3 (#4) |
| D4 SQL chạy được | Phần sửa không có khối `sql`/`powershell`/`bash` | không có khối sql — 0 phát hiện |
| D5 test/probe/tệp có thật | Mọi tệp, `file:dòng` nêu ở dòng 16, 19 mở được và đúng dòng. Dòng 21 đúng: `package.json` không có `jsdom`/`testing-library`; `cod.test.ts` chỉ render tĩnh và gọi hàm | 0 phát hiện |
| D6 nhãn tin cậy | Dòng 16 ghi 🔶 "chưa qua QA/REV" và runbook ⬜: khớp bảng phiên (`W28-4` đang làm, `W28-5` chưa bắt đầu). `D-638`, `D-640`, `D-641`, `D-642` ghi "đề xuất", chưa áp: đúng | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Mục đối chiếu Nhanh không đổi. Không thêm Mermaid, tiền, khoá hay endpoint. Kiểm phiên bản và lịch sử thay đổi (§15.4) | 1 P3 (#2) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | `shp-001` dòng 27 ↔ 1568 | Header còn `v0.5.26 — 16/12/2026` trong khi §15.4 đã có `v0.5.27 — 23/12/2026` | BA đổi header thành `v0.5.27 — 23/12/2026`, thêm tóm tắt `D-644` |
| 2 | P3 | `shp-003` §15.4 (dòng cuối là `v0.16 (sửa chữ)`, N287) | Mục "Trạng thái triển khai" thêm ở N290 và mở rộng ở N291 mà lịch sử thay đổi không có dòng nào; người ký không thấy phần thêm sau bản đã ký | BA thêm một dòng "v0.16 (trạng thái triển khai)", 23/12/2026, N290/N291, ghi rõ không đổi hành vi, BR hay TC |
| 3 | P3 | `shp-003` dòng 18 (:1528) | `D-643` (4) có nợ P3 riêng, chủ `arch`: màn COD chỉ hiện 8 ký tự đầu của mã người dùng thay cho tên (`CodView.tsx:50`, `:94-96`). Bảng nợ không có việc này | BA thêm một dòng: tên người thao tác, P3, chủ `arch`, không nằm trong CR của dòng 18 |
| 4 | P3 | `shp-003` dòng 21 (:1531) | Danh sách ca giao `qa` `W28-4` thiếu các ca `D-643` ⑥ và `D-644` ⑥ cũng giao: sau `0101` hết nút đổi và có hướng dẫn; `0302` hiện trong hộp duyệt; render `OrderShipmentPanel` kiểm `shipment-cod-note`. Grep `shipment-cod-note`, `codNote` trong test của `apps/admin-web`: 0 kết quả | BA thêm ba ca này vào dòng 21; `qa` làm theo `D-643` ⑥, `D-644` ⑥ |

## Không kiểm được

- Dòng 1: số đo inbox đứng (`be` đo 23/12/2026) không chạy lại; chỉ xác nhận bằng đọc code là handler NÉM.
- Dòng 4 (`D-642`): tài liệu tự ghi "chưa có ca tái hiện"; không dựng lại.
- Dòng 2, 3, 5, 9, 11, 14, 15: chỉ đối chiếu với `D-xx`, SRS và arch, không dò lại code.
- Không chạy Vitest, xUnit hay trình duyệt; kết luận về FE dựa trên đọc code.
- `docs/inbox/SHP-003-blocked.md` (chưa commit, nói về `SHP-003-arch.md`) ngoài phạm vi; chỉ đọc một phần.

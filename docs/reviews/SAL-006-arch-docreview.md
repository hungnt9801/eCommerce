# Doc review — SAL-006-arch Kiến trúc phần code còn lại (WP-30)

**VERDICT: DOC-OK** (vòng 3: 0 P1 · 1 P2 · 4 P3)

> Phần as-built của `W30-2g` và `W30-2h` khớp code `953f6747`, `6d764d4f`, `8a5138f7`, và khớp `D-651`, `D-656`, `D-666`, `D-674`. P2 duy nhất (#1) không chặn đóng lát `2h`, nhưng phải sửa trước khi `ops` dùng R11 để chuẩn bị phát hành.
> Vòng 8–12 kiểm phần đổi của arch trong báo cáo của SRS ([SAL-006-docreview.md](SAL-006-docreview.md)); từ vòng này tách lại thành hai verdict.

| | |
|---|---|
| Tài liệu | `docs/features/sales/SAL-006-arch.md` (744 dòng, đồng bộ N305) |
| Ngày · vòng | 25/12/2026 · vòng 3 của bản kiểm này (chỉ phần đổi từ lần DOC-OK trước: `git diff 270d45e7`, HEAD `8a5138f7` + cây làm việc) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk (so theo từ) + dòng 197–210, 324–330, 374–506, 604–652; `decisions.md`: `D-672`…`D-675` |
| Máy | `check-feature-doc.ps1 -WP14` không áp dụng (`-arch` ngoài mẫu 16 mục) · `check:mermaid`: 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1`: đạt (1898 link + 4542 backtick, 0 chết) |

graph: `codegraph_explore "OrderShipmentReturnedHandler ReturnOverdueJob ReturnOverdueWorker OrderReturnService DanhDauQuaHanAsync OrderReturn"` → §5.7 (thứ tự xét, đường đi, khoá, hai lý do DLQ, NÉM khi guard bận) và §5.8 (bốn điều kiện, khoá job, một lượt mỗi ngày UTC, mã tương quan mỗi lượt) khớp code.
graph: `codegraph_explore "DeadLetterWriter DayVaoDlqAsync IdempotencyGuard ThucThiAsync DeadLetterReplay phat lai DLQ DeadLetterAppService"` → `DayVaoDlqUoWRiengAsync` nuốt lỗi ghi (`:80-107`), guard khởi động lại sau 7 ngày, dòng DLQ phát lại một lần: §5.7 đúng.
graph: `codegraph_explore "TraHangController Index GetListAsync ReturnView Authorize IdentityDataSeedContributor"` → `Index` gọi `GetListAsync`, method này đòi `Return.View` từ `W30-2g`: xem #1.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So ca khác `OrderId` ở §5.7, §6, §10.2 `AQ14`, §11: đều là một dòng DLQ, không còn chỗ ghi NÉM. So số lát, số test, đường lùi ở §6 | 1 phát hiện (#1) |
| D2 chéo tài liệu / code / D-xx | 12 route, quyền, DTO, `404`, đọc enum, handler, job, index `UX_ShpShipments_…`, `OrderStatusAppService.cs:285-316`. Đếm lại: `2g` +407/−27, `2h` +477/−2, `D-674` +20/−6: khớp `git show --numstat` | 2 phát hiện (#2, #3) |
| D3 cơ chế thực thi | Khoá có tenant, DLQ hỏng, guard bận, lỗi DB, mốc giờ duyệt, phiếu đã chi tiền: đều có test đỏ khi vi phạm. Đi thử hướng dẫn phát lại DLQ như người vận hành | 1 phát hiện (#4) |
| D4 SQL chạy được | Phần đổi không có khối `sql` | 0 phát hiện |
| D5 test/probe/tệp có thật | Mọi test dẫn ở §11 có thật, đúng lớp; `TC29` (khoá job 3 tệp, 10 thao tác) và ca hai worker đúng như §6 ghi | 1 phát hiện (#5) |
| D6 nhãn tin cậy | §11 ghi đúng: `TC-12`, `TC-57` chỉ ở tầng đơn vị, ca `InboxProcessor` chưa có | 0 phát hiện |
| D7 14 quy tắc | Guard sai làm gì, tên khoá, chống trùng cửa vào: đạt | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §8 R11 (dòng 506), §3.5 (dòng 176) | R11 bảo `ops` gán `Return.Receive`/`Return.Approve` cho vai có `Orders.Manage` trước phát hành. Từ `W30-2g`, `/TraHang` và API đọc đòi thêm `Return.View` (`OrderReturnAppService.cs:58`; seeder chỉ cấp cho `admin`). Làm đúng R11 thì nhân viên kho vẫn không mở được màn phiếu trả để bấm nút vừa được cấp | R11 thêm hai ý: (a) gán `Return.View` cho **mọi** vai đang xem phiếu bằng `Orders.Default`, gồm vai duyệt, nhận, hoàn tiền; (b) gán `Return.RefundManual` cho vai kế toán. §3.5 thêm "đổi quyền xem ở 2g" |
| 2 | P3 | Dòng 11, §5.7 gạch đầu dòng "Khoá guard" (dòng 416) | Chỗ khác bản ký về khoá guard nay có dòng riêng `D-675`, arch chưa dẫn; người duyệt không biết đã có quyết định | Dẫn `D-675` (TẠM CHỐT) ở cả hai chỗ và thêm vào hàng `SHP-002` §7.1 của §11 |
| 3 | P3 | §5.7, §8 | `D-674` (4) giữ nợ lớp bọc DLQ chung (`D-639` (2)) là chặn release: lỗi chưa lường trước ở handler này vẫn NÉM và làm đứng inbox. Arch chỉ nhắc `D-640` của COD | Thêm một hàng rủi ro ở §8 hoặc một câu ở §5.7 dẫn `D-639` (2) |
| 4 | P3 | §5.7 "Vận hành, trước khi phát lại" (dòng 418) | Hướng dẫn thiếu ca vận đơn **đúng là** của đơn trong dòng DLQ, tức sự kiện đầu mới sai đơn. Trong 7 ngày, phát lại chỉ sinh dòng DLQ mới; đơn đầu đã bị chuyển sai sang `ReturnConfirmed`. Người vận hành tra xong vẫn không biết làm gì | Thêm: nhân viên chuyển tay đơn đúng tới `ReturnConfirmed` rồi đánh dấu dòng DLQ đã xử lý; đơn bị chuyển sai thì báo người quyết, **không** bấm `Returned` vì bước đó nhập kho |
| 5 | P3 | §3.6 (dòng 206) | `OrderReturnService.cs:973` không còn là chỗ ném `404`: `KhoaVaLayAsync` nay ở `:1030-1036` sau commit `6d764d4f` | Bỏ số dòng, dẫn theo tên hàm |

## Không kiểm được

- Không chạy được `dotnet test` (hook của vai này chỉ cho đọc): đã đọc thân test, chưa thấy exit code.
- Inbox thật của ABP đứng khi handler NÉM: dựa vào số đo của `be` ở N290 (`D-639`), không đo lại.
- Phần không đổi giữ kết luận của các vòng trước.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 2 (23/12/2026, arch vòng 4 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 6 P3)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — dòng 4, §10 ghi v1.12; S25 ghi "đổi hành vi — cần ký" | P3 |
| 2 | đã đóng — §10.1 dòng "tích điểm" ghi rõ chỉ có tác dụng khi DB chưa có luật | P3 |
| 3 | đã đóng — §10.1 có dòng 31, 32 và vế cờ worker | P3 |
| 4 | đã đóng — §5.4 ghi từ chối/huỷ tăng `Version` một lần | P3 |
| 5 | đã đóng — §4 ghi log `Warning`; cờ worker là điều kiện (v) ở §5.6 | P3 |
| 6 | đã đóng — hàng 2h có (vii, viii), `TC-07` ở 2a | P3 |

### Vòng 1 (23/12/2026, arch vòng 3 — kết luận lúc đó DOC-CHANGES, 0 P1 · 7 P2 · 9 P3)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–7 | đã đóng ở vòng 2 | P2 |
| 8–16 | đã đóng ở vòng 2 | P3 |

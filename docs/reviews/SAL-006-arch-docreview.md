# Doc review — SAL-006-arch Kiến trúc phần code còn lại (WP-30 / `W30-1`)

**VERDICT: DOC-OK** (vòng 2: 0 P1 · 0 P2 · 6 P3)

> 7 P2 và 9 P3 của vòng 1 đã đóng. Thứ tự lát mới đi được từ đầu tới cuối: sau mỗi lát vẫn tạo và đóng được phiếu, không có cổng nào đỏ mà tài liệu không báo trước.
> Nên sửa #1 và #2 trước khi ký, vì người ký đọc đúng hai chỗ đó.

| | |
|---|---|
| Tài liệu | `docs/features/sales/SAL-006-arch.md` (656 dòng, vòng 4) |
| Ngày · vòng | 23/12/2026 · vòng 2 của bản kiểm này (chỉ các hunk vòng 3 → vòng 4: `git diff -U0 cc47cff3 HEAD`, HEAD `d6dbad6b`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của diff trên + dòng 60–252, 255–325, 353–436, 560–656; SRS v1.12: mọi hunk; `tools/kiem-e2e.ps1:1640-2059`, `:2455-2505`; `OrderReturnTests.cs`; `D-505`, `D-534`, `D-650`…`D-657` |
| Máy | `check-feature-doc.ps1 -WP14` không áp dụng (`-arch` ngoài mẫu 16 mục) · `check:mermaid` → 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → 1851 link + 4524 backtick, 0 chết |

graph: `codegraph_explore "OrderReturn Duyet Huy TuChoi NhanHang … GhiLichSuAsync"` → mốc giờ duyệt có đúng một dòng mỗi phiếu (`OrderReturnService.cs:164`, `OrderReturn.cs:178`): §5.8 đúng. `Huy` tăng `Version` một lần (`OrderReturn.cs:226`): xem #4.
graph: `codegraph_explore "PaymentRefund Reason max length … HoanTienAsync"` → `Reason` tối đa 2000, đủ cho `MANUAL:{ReturnNumber}:{EvidenceReference}`; thiếu lý do/người thì NÉM; dòng đã kết luận không đổi nữa: `QueryAsync` đọc bảng trước là an toàn.
graph: `codegraph_explore "StockPostingService GhiSoAsync … CustomerReturn"` → tồn tự tạo khi chưa có dòng, cổng bỏ qua khi số chứng từ đã có (`CustomerReturnGateway.cs:45-54`): cảnh báo "xanh giả" ở hàng 2c đúng.
graph: `codegraph_explore "LoyaltyProgramRule SeedRule …"` → `EarningRate = 0` hợp lệ; seed bỏ qua khi đã có luật còn hiệu lực: xem #2.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §5.1, §5.4, §5.5 với hai bảng của §6 và §11 theo từng lát; §10.1 với §8, §9; đếm "sáu câu", "sáu thay đổi": khớp | 3 phát hiện (#1, #3, #6) |
| D2 chéo tài liệu / code / D-xx | So với SRS v1.12: trần, guard, mốc hạn, khoá, lát của từng ca: khớp. Khuôn cờ worker so với `D-534` | 2 phát hiện (#2, #5) |
| D3 cơ chế thực thi | Đi lại các ca: chết giữa UoW 1 và `ExecuteAsync`, UoW 2 hỏng, trùng số phiếu, duyệt muộn: đều có lối ra hoặc ghi rõ là chờ người | 0 phát hiện |
| D4 SQL chạy được | Không có khối `sql`; vòng 4 không đổi cột, CHECK hay index so với bản đã dựng trên PostgreSQL 17 ở vòng 1 | 0 phát hiện |
| D5 test/probe/tệp có thật | 6 chỗ dựng `OrderReturnLine` (`:24`, `:93`, `:194`, `:207`, `:256`, `:312`), `:239`, `:254`, `LoyaltyEarnGatewayKienTrucTests.cs:84-94`, `CongDiemGia`, `kiem-e2e.ps1:1684/1691/1960/1967`: đúng. `PostgreSqlS14ReturnTests` chỉ chèn `OrdReturns`, không chèn dòng trả ⇒ không đỏ ở 2a. `InvStockLedger` không có trigger chặn xoá ⇒ dọn E2E được | 1 phát hiện (#4) |
| D6 nhãn tin cậy | Phần đo trên DB ghi đúng là do DOCREV đo; phần chưa đo vẫn ghi "chưa đo" | 0 phát hiện |
| D7 14 quy tắc | Guard sai làm gì, tên khoá, tiền qua `ToMinorUnits`: đạt | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | Dòng 4, 440, 468 (S25), 472 | Còn gắn SRS v1.11, kể cả câu nói chữ ký G2 gồm những gì; S25 ghi "làm rõ — BA áp sau", trong khi SRS v1.12 đã áp và ghi **đổi hành vi** | Đổi thành v1.12; S25 = "đổi hành vi — cần ký (§10.1)" |
| 2 | P3 | §10.1, bảng sáu thay đổi, dòng "tích điểm" | "Đặt tỉ lệ 0" bằng `Loyalty:SeedRule:*` chỉ có tác dụng khi DB chưa có luật điểm. Đã có luật thì seed bỏ qua (`LoyaltyProgramRuleDataSeedContributor.cs:60-66`), không có màn sửa | Thêm vế: "đặt trước lần seed đầu; đã có luật thì sửa bằng script được duyệt" |
| 3 | P3 | §10.1, câu "Các thay đổi nhỏ hơn" | Thiếu hai dòng mới của SRS §15.4 đang ghi "Có": 31 (chỉ cấm lồng khoá của Sales) và 32 (cờ worker mặc định tắt: phiếu quá hạn không được đánh dấu tới khi bật) | Thêm "31, 32" và một vế cho cờ worker |
| 4 | P3 | §5.4, §6 hàng 2a cột E2E | Từ 2a, từ chối/huỷ đổi hai trục. `S14-E17` đòi `Status\|Version = 3\|1`; nếu `be` tăng `Version` thêm cho trục tiền như câu về hoàn tay thì ca này đỏ. Index có cột `Axis` nên không cần tăng | Ghi: từ chối/huỷ tăng `Version` **một** lần, hai dòng lịch sử khác `Axis` dùng chung số |
| 5 | P3 | §4 đoạn cờ worker, §5.6 bước 5 | `D-534` (được dẫn làm khuôn) đòi log `Warning` khi tắt và `true` ở `appsettings.Development.json`; đoạn này ghi `Information`, không nói tệp Development. "Bật cờ cổng thì phải bật luôn cờ worker" không nằm trong bốn điều kiện, nên quên thì phiếu `Unknown` treo mãi | Theo đúng khuôn `D-534`; thêm cờ worker thành điều kiện (v) |
| 6 | P3 | §6 hàng 2h, cột TC | Ghi `55 (i, iv, v)`, thiếu (vii) và (viii) mà SRS xếp ở 2h (§11 có nhắc). `TC-07` không nằm ở lát nào trong §6 | Thêm (vii, viii) vào 2h và `TC-07` vào 2a |

## Không kiểm được

- Chuỗi lát đi trên giấy và đối chiếu mã, E2E hiện có; chưa có code để chạy.
- Migration do EF sinh, `Down()`, backfill trên dữ liệu thật: chưa có.
- Route của `CustomerReturnGateway` (N6) và luật lệch của `REC-001` với hoàn tay (R4): arch ghi "chưa đo", tôi cũng không đo.
- Cỡ từng lát là ước đoán của ARCH.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 1 (23/12/2026, arch vòng 3 — kết luận lúc đó DOC-CHANGES, 0 P1 · 7 P2 · 9 P3)

Ghi chú kiểm chi tiết nằm ở bản trước của tệp này trong git.

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — trục tiền và guard `0012` chạy từ 2a; 2d dựa vào nút hoàn tay có sẵn; ghi rõ 2a tới trước 2e không phát hành | P2 |
| 2 | đã đóng — hai cột số lượng ghi cùng commit với migration, tham số bắt buộc của constructor | P2 |
| 3 | đã đóng — bảng thứ hai của §6 ghi việc sửa `S14-E11`/`E22` và dọn kho probe cả đầu lẫn cuối lượt | P2 |
| 4 | đã đóng — `QueryAsync` đọc `PayRefunds` trước; `TC-51` (iv) có vế chạy job, có negative control | P2 |
| 5 | đã đóng — §5.8 mốc giờ duyệt; SRS §3.2 #4, TC-55 (vii)(viii) | P2 |
| 6 | đã đóng — §10.1 dòng "hàng hoàn do giao thất bại" | P2 |
| 7 | đã đóng — §10.1 dòng "tích điểm", S1 ghi đổi hành vi, R1 đủ ba nguyên nhân | P2 |
| 8–16 | đã đóng | P3 |

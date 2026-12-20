# Doc review — REC-003 Đối soát COD: import file Excel theo "phiên"

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reconciliation/rec-003-doi-soat-cod-import-excel.md` (v0.8, 1187 dòng; chưa commit) |
| Ngày · vòng | 21/12/2026 · vòng 4 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–1187 (toàn văn) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (0 lỗi: 16/16 heading, 16/16 BR có test, mục đối chiếu Nhanh ở dòng 1162; INFO 14 dòng câu hỏi `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → 5/5 khối của tệp `PASS` (dòng 101, 156, 208, 253, 306) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Đọc toàn văn. Trọng điểm (1) dung sai: grep `ToleranceMinorUnits`/`dung sai` (dòng 11, 69, 93, 178, 270, 634, 846–847, 930, 953, 1102, 1151) — BR-006 (93) "mặc định 0, giữ 0 tới khi Q10 chốt" + hệ quả `0310`; §7.1 `CodLineMatchedEto` (634) "Ràng buộc dung sai"; §12 (846) "giữ 0 … nếu cấu hình > 0 … hệ quả"; Q10 (1102) `Open` + "Ràng buộc tới khi chốt" + "Việc kèm nếu chốt > 0"; `TC-20` (d) (930) cố định `= 0`, trỏ chiều > 0 sang `TC-43` (viii); `TC-43` (viii) (953) `∈ {0, 100}`, ca 100 "ghi nhận hệ quả Q10"; §4.2 DFD "dung sai = 0" (270); ADR-08 (69) cấm dùng dung sai hấp thụ phần lẻ — **nhất quán**, không chỗ nào cho > 0 mà không kèm hệ quả. Trọng điểm (2) cổng file thật: so nguyên văn câu ⛔ ở header (9), Q2 (1094), §14.4 (1080), hàng `D-141`/`D-561` (1183) — **giống hệt** ("toàn bộ WP code `WP-29` — kể cả domain, enum, state machine, `CodReconciler`, ETO, migration, handler — không bắt đầu …; trong lúc chờ chỉ làm tài liệu (không code)", cùng danh sách profile/BR-004/A5/`TC-02`/`TC-18`/`TC-37`); grep `continueWhileWaiting` chỉ còn ở cột "tài liệu cũ nói" của hàng 1183; các chỗ khác nhắc WP-29 (Q14/Q15 "mốc sớm … trước WP code", F16 "việc kèm WP code", `TC-20` (d) "negative control (QA, WP-29)", §14.4 dòng 1077 "test dùng sổ COD giả" — điều kiện của cổng `SHP-003`, không nới cổng file) không hàm ý bắt đầu code trước file. `D-590` (`decisions.md:618`) không có chữ "unblock"/"continueWhileWaiting", chỉ "`qa` viết ở WP-29"; `D-561` (`:589`) "WP-29 … cần file bảng kê thật R3-4" — khớp. Trọng điểm (5) F16 (1133) + `TC-36` (946) + ghi chú §6.3 (622): cùng khối `:334-574`, cùng khuôn `:540-565`, cùng tập `0301`–`0308`, cùng hệ quả `403`, `TC-36` đỏ khi một mã `03xx` không map — mạch lạc. Trọng điểm (6) Q10/Q18/Q20 vẫn `Open`; Q19 `Closed (D-590)`; không thấy quyết định ngầm mới (TC-43 (viii) chỉ ghi "Expected đổi theo cách gỡ khi Q10 chốt"). Phần v0.6/v0.7 (`D-590`, Q19/Q20, `TC-20` (g), `TC-43` (vi)(vii)) không bị v0.8 làm lệch: `TC-20` (g) vẫn "chờ Q20, hiện tại 1 `CodLineMatchedEto` ⇒ `0310` → DLQ", khớp Q20 (1112) | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | Đối chiếu `file:dòng` mới (sau truy vấn đồ thị, xác nhận nguyên văn bằng `Grep`/`Read`): `eCommerceHttpApiHostModule.cs` — cache `:244-250` (`AbpDistributedCacheOptions` :244, `KeyPrefix` :249), comment "`KeyPrefix + name`" `:256`, lock `KeyPrefix` `:264`, `AbortOnConnectFail = false` `:278`, khối lock/Redis `:243-282`, `AbpExceptionHttpStatusCodeOptions` `:334`–`:574` (đóng `});` ở :574), `Lock:0001` ⇒ `Conflict` `:482`, comment "Không map ⇒ ABP trả `403`" `:538`, `ShippingHubErrorCodes` `:540-565`, conventional controllers `:578-579`, vòng lặp assembly `:590-615`, `Create(asm)` `:608` — **khớp**; 0 dòng `ReconErrorCodes` trong host (grep `Recon` = 0) — khớp F16. `eCommerceDbContext.cs` — `DbSet` `REC-001` `:57-59`, comment "has not been registered" `:332-335`, `ConfigureReconciliation` `:475` — **khớp**; `DbSetRegistrationTests.cs:29` có thật. `eCommerceMetrics.cs:483-488` `Forbidden` = 11 nhãn đúng thứ tự tài liệu liệt kê (ADR-12, §13 việc (4), F13) — **khớp**; `MetricsTests.cs:110-111` `Allowed ∩ Forbidden` nằm trong `:108-116`. Grep số dòng cũ (`:237`, `:229`, `:219-22`, `:400`, `:278-281`, `:382-383`, `:394-414`, `:251`, "8 nhãn", `:543-568`) = 0 | 0 phát hiện |
| D3 cơ chế thực thi | CHECK #18 mới thực thi đúng bất biến §8.1 #6 (đo ở D4). Ràng buộc "giữ `ToleranceMinorUnits` = 0 tới khi Q10 chốt" (BR-006, §12, Q10): không nêu giá trị lấy từ hằng hay Setting, không có guard/test đỏ khi đặt > 0 ⇒ #1 (P3 — mặc định 0, đổi phải có thao tác chủ động, hệ quả là DLQ chứ không im lặng, đã nêu rõ). Cổng file thật là cổng quy trình (người/ORCH), không có máy kiểm — chấp nhận được cho cổng 👤 `W29-n` | 1 phát hiện: #1 (P3) |
| D4 SQL chạy được | Tài liệu **không có khối `sql`**. **Đã chạy** biểu thức CHECK §5.3 #18 v0.8 trên PostgreSQL 17 của `docker compose`: `docker exec ecommerce-postgres psql -U ecommerce -d ecommerce -c 'BEGIN; CREATE TEMP TABLE t18 (… CONSTRAINT ck18 CHECK ((MatchStatus = 3 AND CodDeclaredAmount IS NULL AND SourceRowNumber IS NULL) OR (MatchStatus <> 3 AND CodDeclaredAmount IS NOT NULL AND SourceRowNumber IS NOT NULL))); DO $do$ … $do$; ROLLBACK;'` — 9 ca: `TC-42` (a) `MissingInFile` `NULL/NULL` ⇒ **nhận**; (b) `Matched` `NULL/57` ⇒ **23514**; (b2) `AmountMismatch` `1000/NULL` ⇒ **23514**; (b3) `MissingInFile` `1000/NULL` ⇒ **23514**; thêm `MissingInFile` `NULL/57` ⇒ **23514**; `MissingInLedger` `NULL/NULL` ⇒ **23514**; hợp lệ `Matched` `1000/57` ⇒ nhận; `OutOfPeriod` `0/1` ⇒ nhận; `MissingInLedger` `500/9` ⇒ nhận. Khớp bảng chân trị tài liệu (`MatchStatus NOT NULL` ⇒ hai vế không ra `NULL`); lỗ hổng vòng 3 #3 đã đóng. #1/#15/#19 đã đo ở vòng 3 (không đổi biểu thức ở v0.8) | 0 phát hiện |
| D5 test/probe/tệp có thật | 44 TC ở §14.1 khớp "44 test case" §14.3; `TC-42` (b3), `TC-36` (đọc options host) là mở rộng ca có sẵn, không ID mới. `DbSetRegistrationTests` (`test/eCommerce.Tests/EfCoreRegistration/DbSetRegistrationTests.cs:29`), `MetricsTests` (:110-111) có thật | 0 phát hiện |
| D6 nhãn tin cậy | §5.3 #18 còn 🔶 "Biểu thức mới chưa chạy lại", #15/#19 còn 🔶 "chưa chạy trên PostgreSQL", Pre-Condition (88) + F7 (1124) "máy dev chưa có PostgreSQL" — đã đo ở vòng 3 (#15, #19) và vòng 4 (#18) ⇒ nhãn thấp hơn thực tế ⇒ #2 (P3) | 1 phát hiện: #2 (P3) |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 #1–#14: BR kiểm được; NFR 13/13 có ngưỡng; guard sai §3.1/§3.2 đủ; chống trùng 3 cửa vào + index; 2 tên khoá chính xác; tiền minor units, cấm `==`; §7.3 "Không áp dụng + lý do"; Mermaid PASS. Mục "Đối chiếu mô hình Nhanh" 21 hàng + câu không lệch; hàng `D-141`/`D-561` (1183) đã sửa thân (header/Q2/§14.4 cùng câu); hàng `D-82` và "Code REC-001" trỏ dòng mới đúng. §8.1 #2 (696) có token thừa ⇒ #3 (P3) | 1 phát hiện: #3 (P3) |

graph: `mcp__codegraph__codegraph_explore` "eCommerceHttpApiHostModule AbpExceptionHttpStatusCodeOptions ShippingHubErrorCodes Map KeyPrefix AbortOnConnectFail ConventionalControllers" ⇒ `eCommerceHttpApiHostModule` ở `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:40` (`ConfigureServices` :96); `ShippingHubErrorCodes` (`ShippingHubErrorCodes.cs:10`) 114 caller trong `modules/ShippingHub/**`; `AbortOnConnectFail` **không** có trong chỉ mục (thuộc tính thư viện) ⇒ xác nhận số dòng host bằng `Grep`/`Read` (bảng D2).
graph: `mcp__codegraph__codegraph_explore` "eCommerceMetricTags Forbidden DbSetRegistrationTests" ⇒ `eCommerceMetricTags.Forbidden` `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:483-488` = `orderId, orderNumber, sku, userId, correlationId, email, phone, lockKey, promotionId, voucherCode, customerId` (11 nhãn; 3 nhãn cuối chú thích `PRO-002` §8); `DbSetRegistrationTests` gọi `TaoDbContext`/`CacKieuCoDbSet` (`MOI_entity_eCommerce_trong_model_phai_co_DbSet`) — khớp ADR-11/§14.3.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | BR-006 (dòng 93), §12 "Số tiền lệch trong dung sai" (846), Q10 (1102) | "Giữ `ToleranceMinorUnits` = 0 tới khi Q10 chốt" không có cơ chế: tài liệu không nói giá trị là hằng trong `Reconciliation.Domain` hay Setting đổi được lúc chạy, và không test nào đỏ khi giá trị > 0 (`TC-43` (viii) với 100 chỉ "ghi nhận hệ quả"). Nếu BE làm Setting thì người vận hành đặt 100 ⇒ DLQ `0310` hàng loạt (đã nêu hệ quả, không im lặng) | Ghi một câu: "tới khi Q10 chốt, `ToleranceMinorUnits` là hằng `0` (không Setting) truyền vào `CodReconciler.Reconcile`"; hoặc nếu là Setting thì thêm guard NÉM khi > 0 + một ca test đỏ |
| 2 | P3 | Pre-Condition (dòng 88), §5.3 #15 (452), #18 (455), #19 (456), F7 (1124) | Nhãn 🔶 "chưa chạy PostgreSQL"/"máy dev chưa có PostgreSQL" đã cũ: docrev đã chạy trên PostgreSQL 17 (`docker compose`) — #15, #19 ở vòng 3; #18 (9 ca, gồm `TC-42` (a)/(b)/(b2)/(b3)) ở vòng 4, đều đúng như tài liệu. Nhãn thấp hơn thực tế làm người duyệt tưởng ràng buộc chưa đo | Đổi #15/#18/#19 thành ✅ "đo bằng `BEGIN…ROLLBACK` trên PostgreSQL 17 — `docs/reviews/REC-003-docreview.md` vòng 3/4" (migration EF thật vẫn ⬜ kế hoạch); sửa câu Pre-Condition/F7 cho đúng (đã có PostgreSQL qua Docker; Redis `MONITOR` vẫn chưa đo) |
| 3 | P3 | §8.1 #2 (dòng 696) | Cột "Cơ chế bảo vệ" có token thừa: "Unique index §5.3 #2 + `` `/` `` `IdempotencyKey` §5.3 #3" | Bỏ `` `/` `` (đọc thành "Unique index §5.3 #2 + `IdempotencyKey` §5.3 #3") |

## Không kiểm được

- D4: §5.3 #2/#3/#5 (UNIQUE `NULLS NOT DISTINCT` cùng khuôn #1), #11–#13, #16 (FK `Restrict`) chưa chạy — biểu thức không đổi ở v0.8; không chạy migration EF thật (chưa có code). Redis `MONITOR` (NFR-013) chưa đo.
- Trường chính xác của `CodAdjustmentConfirmedEto` (§7.2) — nợ F13 (b) thuộc `SHP-003`, ngoài tài liệu này.
- Căn cứ pháp lý §11 (Luật Kế toán 88/2015/QH13 Điều 41, "10 năm") — không tự kết luận; cần kế toán.
- `D-590`, `D-124`, `D-125` là TẠM CHỐT (DEC) chờ kế toán duyệt lô M4; Q10/Q18/Q20 `Open` — không đánh giá đúng/sai nghiệp vụ, chỉ đối chiếu thân tài liệu với dòng quyết định.
- Nội dung bảng kê thật GHN/GHTK (Q2, cổng `D-561` ①) — chưa có file; không kiểm được profile, dòng tổng, ô trống.

## Vòng trước (vòng 3)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

| # vòng 3 | Trạng thái | Mức lúc đó | Bằng chứng đóng (v0.8) |
|---|---|---|---|
| 1 | đã đóng | P2 | Dung sai = 0 tới khi Q10 chốt + hệ quả > 0 (`0310` → DLQ) nêu nhất quán ở BR-006 (93), §7.1 (634), §12 (846), Q10 (1102), `TC-20` (d) (930), `TC-43` (viii) (953, chiều `{0, 100}`); phương án (b) của đề nghị vòng 3. Còn lại P3 #1 vòng 4 (cơ chế giữ 0) |
| 2 | đã đóng | P2 | Một câu cổng file thật nguyên văn giống nhau ở header (9), Q2 (1094), §14.4 (1080), hàng `D-141`/`D-561` (1183); bỏ danh sách code khỏi `continueWhileWaiting`; `D-590`/`D-561` không hàm ý khác |
| 3 | đã đóng | P2 | CHECK §5.3 #18 hai vế `OR` (455), §8.1 #6 (700), `TC-42` (b)(b2)(b3) (952); đo PostgreSQL 17 vòng 4: (b)/(b2)/(b3) ⇒ `23514`, (a) nhận |
| 4 | đã đóng | P3 | `file:dòng` host `:244-250`, `:256`, `:264`, `:278`, `:578-579`, `:590-615`, `:608` — khớp code |
| 5 | đã đóng | P3 | `eCommerceDbContext.cs:332-335`, `:475`; `DbSetRegistrationTests.cs:29` ở ADR-11, §11, §14.3 |
| 6 | đã đóng | P3 | `eCommerceMetrics.cs:483-488`, 11 nhãn `Forbidden` ở ADR-12, §5.2, §13 việc (4), F13 |
| 7 | đã đóng | P3 | §6.3 ghi chú map HTTP (622) + F16 (1133) + `TC-36` (946) mở rộng "test host" |
| 8 | đã đóng | P3 | Header/Q2/§14.4 cùng danh sách: profile, BR-004, A5, `TC-02`, `TC-18`, `TC-37` |

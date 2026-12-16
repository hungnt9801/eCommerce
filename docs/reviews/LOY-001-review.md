# Review code `LOY-001` — 13/12/2026 (F5 REV vòng 2, phiên N229, ngữ cảnh sạch)

- Nhánh: `feat/gd3-wp31-diem-thuong` · base vòng sửa `ebc2f299` (head vòng 1) · head `32828da9`
- Phạm vi: **chỉ diff vòng sửa** `git diff ebc2f299..HEAD -- modules src apps test`, gồm 3 commit `2aac521c` (BE), `85f702c0` (FE), `32828da9` (QA). Commit `d452a05d` chỉ đổi tài liệu nên không review code.
  - 27 tệp, +14 376 / −36. Trong đó Designer của migration mới chiếm 13 501 dòng, do EF sinh.
  - Mã sản phẩm BE khoảng 190 dòng: 8 tệp `modules/**` + controller + migration 29 dòng + snapshot 6 dòng. FE 7 tệp, khoảng 100 dòng. Test khoảng 640 dòng. `schema.sql` +8 dòng.
  - Phạm vi nằm trong K-04 (≤ ~600 dòng mã sản phẩm, không tính migration). Không có tệp ngoài phạm vi WP.
- Tài liệu đối chiếu:
  - `D-503` Q1–Q4 và `D-504` trong `docs/nhanh/decisions.md`.
  - SRS `docs/features/loyalty/loy-001-diem-thuong.md` v0.12: §7.3 dòng 520 và 523, §12 dòng 667–668, §14 TC-54…TC-59, §10 dòng 633.
  - Testplan `docs/tests/LOY-001-testplan.md` §18 (NC-78…NC-82).

## Đối chiếu phát hiện vòng 1
| Vòng 1 | Quyết định | Đã sửa ở đâu | Kết quả |
|---|---|---|---|
| **P2 #1**: route v1 `adjust` chạy guard trong UoW có transaction | `D-503` Q3 | `src/eCommerce.HttpApi/Controllers/LoyaltyController.cs:88` thêm `[UnitOfWork(isTransactional: false)]`, khớp `LoyaltyAppService.cs:352`. Chú thích `LoyaltyAppService.cs:333-335` sửa đúng cho cả route v1. | **ĐÓNG**. Trong 8 action v1, chỉ `AdjustAsync` trỏ vào method app service có thuộc tính này; app service chỉ có 2 thuộc tính UoW (redeem :338, adjust :352) và redeem không mở ở v1. Bằng chứng: TC-58 phản chiếu (NC-79 đỏ→xanh) và TC-56 integration (4 vòng × 2 POST song song, 0 lần 5xx). |
| **P2 #2**: idempotency điều chỉnh chỉ một lớp (guard TTL 7 ngày) | `D-503` Q2, `D-504` | Thêm migration **mới** `20261212163116_Added_LoyAdjustmentRequests_Ticket_Unique.cs`: `Up` chỉ `CreateIndex` unique + `Npgsql:NullsDistinct=false`, `Down` chỉ `DropIndex`. Model ở `LoyaltyDbContextModelCreatingExtensions.cs:206-210`. Snapshot +6 dòng, khớp. Writer ở `LoyaltyAdjustmentWriter.cs:204-209` và `:221-246`. | **ĐÓNG**. Migration cũ `20261212003706` không đổi (diff 0 dòng). `schema.sql` có thêm đúng `CREATE UNIQUE INDEX … NULLS NOT DISTINCT` cùng dòng lịch sử; testplan ghi sinh lại bằng `ef migrations script` và khớp từng byte. |
| **P2 #3**: redeem trùng `orderId` nổ 500 | `D-503` Q1 | `LoyaltyRedemptionWriter.cs:177-187` kiểm trước trong khoá `Redeem`, áp cho mọi trạng thái, ném `0010`. `:255-262` bắt `23505` theo tên index rồi ném `0010`, đặt **trước** catch `LaXungDotDuLieu`. | **ĐÓNG**. Không có migration, không có mã mới. `RangBuocChuaAnhXa.txt` đã sửa cho đúng thực tế. |
| **P3 #7**: FE hiểu `0004` là "bình thường" | `D-503` Q4 | `lib/loyalty.ts:207-226` đổi sang `khongTimThayKhach`. Thêm `LoyaltyCustomerNotFound`: `Alert tone="warning"`, không có nút "Thử lại". Sửa copy `L0004` ở vi/en. | **ĐÓNG**. TC-FE-02 đã sửa; thêm ca TC-59 (c) cho khách có thật nhưng `hasAccount=false`; e2e 14/14. |

## Đã kiểm
| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | **Redeem (Q1)**:<br>• `RedeemPointsDto.OrderId` là `Guid` không nullable và đã chặn `Guid.Empty` ở `:140`, nên `FindAsync(r => r.OrderId == input.OrderId)` không thể khớp nhầm các lô có `OrderId` NULL (lô POS).<br>• Unique `(TenantId, OrderId)` NND cùng tenant filter bảo đảm tối đa 1 dòng, nên `FindAsync` (SingleOrDefault) không ném.<br>• Ném `0010` với `from` = trạng thái lô cũ và `to = Applied`, đúng `D-503` Q1 và SRS §12 dòng 667.<br>**Adjust (Q2)**:<br>• `InsertAsync` không autoSave, nên `23505` nổ ở `uow.SaveChangesAsync()` (`:194`), nằm trong `try`. Nếu cùng request đã tự áp, bút toán bị rollback cùng giao dịch.<br>• Filter `when` chạy trước khi dispose (thứ tự 2 lượt của C#) nhưng chỉ dùng reflection. Thân `catch` mở UoW `requiresNew` mới để đọc.<br>• `Reason` lưu đúng `lyDo` đã trim (`Create` không chuẩn hoá thêm), nên phép so `Ordinal` sau `Trim` khớp arch §3.8 (d) 3.<br>• Khác nội dung ⇒ `LoyaltyConsts.MaXungDotPayloadMessaging`. Host map 409 theo giá trị; TC-57b đo được `409 eCommerce:Messaging:0001` qua HTTP.<br>**D-504**: hằng nằm ở `LoyaltyConsts.cs:28`, không ở `LoyaltyErrorCodes`. Đã chạy grep: `modules/Loyalty` có 0 token `MessagingErrorCodes`; chuỗi `"eCommerce:Messaging:` chỉ xuất hiện ở `LoyaltyConsts.cs`, có test D504_ii/iii khoá lại.<br>**Ranh giới module**: `LoyaltyViPhamRangBuoc` đọc `SqlState`/`ConstraintName` bằng reflection. `Loyalty.Application` không tham chiếu Npgsql (csproj không đổi). Hằng tên index chỉ gõ chuỗi ở một nơi (`LoyaltyConsts.IndexNames`); phía EF trỏ vào đó và có TC-55 khoá. |
| B. Tiền, tồn kho, dữ liệu | Không chạm tiền hay sổ cái. Nhánh trùng ở cả hai đường ghi **0** bút toán mới; đếm bằng SQL thật trong TC-54/TC-57.<br>**Migration** expand-only: chỉ thêm index trên bảng mới chưa có ở `main`. Nếu có dòng trùng thì `CREATE UNIQUE INDEX` tự thất bại (fail-closed, không xoá dữ liệu), đúng `D-503` Q2 (b). Có đường lùi qua `Down`.<br>Unique ticket có `NULLS NOT DISTINCT`, vì chỉ `TenantId` có thể NULL. Tên dài 53 byte, dưới trần 63. `PostgreSqlSchemaTests` tăng 126→127; `PostgreSqlLoyaltySchemaTests` liệt kê tên đích danh (InlineData NND) và đổi `Co_dung_8_unique…`. |
| C. Bảo mật & multi-tenant | Controller giữ `[Authorize]` cấp class và `Loyalty.Adjust` trên action; diff chỉ thêm thuộc tính UoW.<br>**Tenant**: đọc yêu cầu cũ theo `(CustomerId, TicketId)` qua `IRepository` có filter `IMultiTenant` của ABP với tenant của request. Unique có `TenantId` ở đầu, nên dòng đụng luôn cùng tenant. Kiểm trước của redeem cũng đi qua filter tenant. Trong `modules/Loyalty`, `Disable<IMultiTenant>` chỉ có ở `LoyaltyJobGate.cs:147` (cũ, có lý do); 0 `IgnoreQueryFilters`.<br>**PII**: `WithData` chỉ chứa GUID `customerId`/`orderId` và `ticketId`. Nhánh mới không thêm log. |
| D. Test & vận hành | **Không nới, không stub**: integration `PostgreSqlLoyaltyD503Tests` chạy Host thật, DB dựng bằng DbMigrator (áp cả migration mới), Redis thật, không có fixture "allow all". Unit dùng giả `PostgresException` với đúng 2 thuộc tính mà reflection đọc.<br>**Số ca**: theo testplan §18.2, unit Loyalty 633, integration 477→486 (không mất ca: `Co_dung_7…` chỉ đổi tên), vitest 272, e2e 14.<br>**NC đỏ→xanh** có log và SHA256 trước = sau: NC-78 (hằng `0001`→`0002`), NC-79 (gỡ UoW action), NC-80 (gỡ kiểm trước `orderId`), NC-81 (migration `unique:false` ⇒ TC-57a/b đỏ trên Host thật), NC-82 (`schema.sql` mất NND; làm thủ công, ghi rõ lý do).<br>**FE**: `LoyaltyAccountEmpty` vẫn dùng cho `hasAccount=false` (`LoyaltyAccountCard.tsx:38`). Khoá `common.loyalty.comingSoon` bị xoá không còn chỗ dùng (menu dùng `menu.note.comingSoon`, là khoá khác). Copy `L0003` bỏ "vượt mức tối đa của đơn", khớp `D-500` (trần chưa áp). Hai thay đổi này nhỏ, ngoài Q4 nhưng đúng. |

graph: `codegraph_explore "LoyaltyAdjustmentRequest Create Reason TicketId class base"` ⇒ `LoyaltyAdjustmentRequest.cs:12` là `FullAuditedAggregateRoot<Guid>, IMultiTenant`; `Create` (:37-72) lưu `Reason = reason` nguyên văn (không chuẩn hoá), có 1 nơi gọi trong production là `TaoYeuCauTrongGiaoDichAsync`.

## Phát hiện
| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P3 | `modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyAdjustmentWriter.cs:231-234` · `LoyaltyAdjustmentRequest.cs:12` | **Nhánh "không đọc thấy yêu cầu cũ" trả `0005` ("thử lại"), nhưng thử lại không bao giờ thành công.**<br>• Entity là `FullAuditedAggregateRoot` (`ISoftDelete`), còn unique ticket **không** lọc `IsDeleted`.<br>• Nếu yêu cầu cũ bị xoá mềm: filter ABP ẩn dòng ⇒ `cu is null` ⇒ `0005`. Lần sau lại đụng unique ⇒ `0005` mãi.<br>• Hôm nay chưa có đường xoá nào (grep `_requests.Delete` = 0), nên chưa sai điểm. Ghi lại để khi thêm đường xoá thì không quên. | Đọc trực tiếp; grep `_requests\.(Delete\|HardDelete)` trong `modules/Loyalty` = 0 kết quả. | Khi thêm đường xoá, một trong hai: đọc yêu cầu cũ trong `using (_dataFilter.Disable<ISoftDelete>())`, hoặc trả `Messaging:0001` thay vì `0005`. Chưa cần sửa ở WP-31. |
| 2 | P3 | `docs/tests/LOY-001-testplan.md` §18.3–§18.4 | **Độ phủ hồi quy còn hở ở hai nhánh lưới (testplan đã tự ghi rõ):**<br>(a) Bắt `23505` của redeem (đua hai khách cùng `orderId`) chỉ có unit với exception giả. Chưa có ca PG thật, cũng chưa có NC hai điểm ở integration.<br>(b) TC-56/TC-57 chạy với ngưỡng trống (`PendingApproval`), nên nhánh tự áp (ghi bút toán) chưa được đua trên Host thật (OBS-5-2).<br>Rủi ro thấp: cùng hàm `LaTrungTheoTen` đã được chứng minh với `PostgresException` thật qua TC-57; nhánh tự áp chung giao dịch nên bút toán rollback cùng `INSERT` yêu cầu. | Testplan §18.3 "Còn lại / giới hạn"; OBS-5-2. | Khi `negative-control.ps1` nhận được nhiều điểm: thêm NC integration gỡ cả kiểm trước lẫn `catch` ⇒ TC-54 đỏ. Thêm 1 ca TC-57a có ngưỡng đặt sẵn từ lúc khởi động Host (tránh cache Setting). |
| 3 | P3 | `docs/features/loyalty/loy-001-diem-thuong.md:523` · `:667` · `:668` | **SRS v0.12 vẫn ghi trạng thái "kế hoạch" sau khi code đã xong:**<br>• §7.3: "(`D-503` Q2 — **kế hoạch**, as-built chưa có unique)".<br>• §12: "`409` (kế hoạch; hôm nay … `500`, chưa đo)" và "hôm nay thiếu ở `:83-86`" / "hôm nay có thể cộng điểm hai lần".<br>Code ở head đã có đủ ba thứ. Tài liệu không khớp as-built. Không phải lỗi code. | Đọc 3 dòng SRS, đối chiếu `LoyaltyController.cs:88` và migration `20261212163116`. | `ba` cập nhật về as-built khi đóng WP (D5); REV không sửa tài liệu. |
| 4 | P3 | (còn mở từ vòng 1) | P3 #4 (log `lyDo` tự do), #5 (`DateTime.UtcNow` ở A2/A3), #6 (N+1 ở reconciliation) không thuộc phạm vi vòng sửa và chưa đổi. | Diff vòng sửa không chạm các dòng đó. | Giữ làm nợ P3, không chặn merge. |

## Kết luận
VERDICT: PASS

P1 = 0 · P2 = 0 · P3 = 4 (vòng 2).
- Cả ba P2 và P3 #7 của vòng 1 đã đóng, khớp `D-503` Q1–Q4 và `D-504`.
- Mỗi bản sửa có ca hồi quy, và có NC đỏ→xanh ở mức một điểm.
- P3 #1–#4 không chặn merge.
- Số đo cổng (build, test, `kiem-tat-ca`) lấy theo commit và testplan §18.2; ORCH tự chạy lại.

---

## Vòng trước — vòng 1 (12/12/2026, phiên N228, lượt 1 + lượt 2, head `ebc2f299`)

Kết luận vòng 1: CHANGES · P1 = 0 · P2 = 3 · P3 = 4.

| # | Mức | Vị trí | Tóm tắt | Trạng thái ở vòng 2 |
|---|---|---|---|---|
| 1 | P2 | `LoyaltyController.cs:83-86` · `LoyaltyAppService.cs:331-348` | Route v1 `adjust` chạy guard idempotency trong UoW có transaction của MVC ⇒ retry song song nổ 500; commit ngoài hỏng ⇒ có thể cộng điểm hai lần | Đóng (`D-503` Q3) |
| 2 | P2 | migration `20261212003706…:209-212` · `LoyaltyAdjustmentWriter.cs:130-136` | Idempotency điều chỉnh chỉ có guard TTL 7 ngày, không có unique DB `(TenantId, CustomerId, TicketId)` | Đóng (`D-503` Q2, migration mới) |
| 3 | P2 | `LoyaltyRedemptionWriter.cs:243-246` | Vi phạm unique `UX_LoyRedemptions_TenantId_OrderId` nổ 500 không mã; đơn đã void redeem lại cũng 500 | Đóng (`D-503` Q1, `0010`) |
| 4 | P3 | `LoyaltyRedemptionWriter.cs:334-336` · `LoyaltyAdjustmentWriter.cs:316-318` | Log `Information` ghi nguyên văn `lyDo` tự do | Còn mở |
| 5 | P3 | `LoyaltyEarnGateway.cs:266`, `:480` | A2/A3 dùng `DateTime.UtcNow` | Còn mở |
| 6 | P3 | `LoyaltyAppService.cs:273-275` | N+1 ở `GET reconciliation` (có trần 500) | Còn mở |
| 7 | P3 | `lib/loyalty.ts:207-210` · `LoyaltyAccountCard.tsx:87` · e2e TC-FE-02 | FE hiểu `0004` là "chưa có tài khoản — bình thường" | Đóng (`D-503` Q4) |

Ở vòng 1 đã kiểm đủ A–D cho cả WP: máy trạng thái, mã lỗi, sổ cái append-only, NND, quyền, FE, e2e. Nợ đã biết vẫn giữ nguyên: `D-500` (trần % redeem, chặn release), gateway kho POS thiếu `[Authorize]` (có từ trước WP-31), nợ N226 §5 #6, `TC-16`/`TC-20` hoãn theo testplan §17.5.

# Doc review — «SHP-002-arch» Kiến trúc phần code WP-21 (webhook trạng thái vận đơn · đối soát)

**VERDICT: DOC-OK** (vòng 2 — vòng cuối theo trần 2 vòng — **0 P1 · 0 P2 · 2 P3** còn mở/mới; 16/16 phát hiện vòng 1 **đã đóng**)

> Arch vòng 3 (commit `989fe743`) đóng cả 5 P2 và 11 P3 của vòng 1 theo `D-538`…`D-541`. Phần sửa không gây lỗi mới mức P1/P2:
> bảng ánh xạ outcome §5.3 đủ một outcome cho mỗi nhánh đã nêu; thứ tự khoá đường tay không tạo vòng; bảng phủ 53 TC đúng 53, không trùng, không TC nào đặt trước lát có code;
> bảng map HTTP 10 mã khớp `D-539` và khớp cấu trúc thật của `TC70`; hai trigger + một hàm + `Down()` **đo chạy được** trên PostgreSQL 17.12.
> 2 P3 mới: header/§9.1 trễ một phiên bản SRS (#17), đường tay chưa nói vận đơn không có mã hãng / đã hấp thụ (#18).

| | |
|---|---|
| Tài liệu | `docs/features/shipping/SHP-002-arch.md` — **530** dòng (vòng 3 của arch, commit `989fe743`); kèm `docs/features/shipping/SHP-001-arch.md` vòng 10 (577 dòng, hunk `916b333c..989fe743`). Hàng `W21-1` (F2b, cổng G2), nhánh `feat/gd3-wp21-webhook-van-don`, phiên N247 |
| Ngày · vòng | 14/12/2026 · **vòng 2** (vòng 1 cùng ngày: `DOC-CHANGES`, 0 P1 · 5 P2 · 11 P3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của arch/BA) |
| Đã đọc | arch dòng **1–530 (toàn văn)**; `git diff 916b333c..989fe743 -- SHP-001-arch.md` (toàn bộ); SRS `shp-002` v0.4.7: hunk `220b2673..a86ea0db`, dòng 188–200, 642–652, 1042–1093 (TC-01…TC-52 qua grep); `decisions.md` 567–569 (`D-539`, `D-540`, `D-541`); `test/eCommerce.IntegrationTests/ShippingHubLat2f2HostTests.cs:220-257` |
| Máy | `check-feature-doc.ps1 -WP14` **không áp dụng** (`-arch` ngoài 16 mục) · `kiem-link-tai-lieu.ps1` → **PASS - 0 tham chiếu chết** (3956 đường dẫn backtick) · `check:mermaid` → **215 khối, 0 lỗi** (tệp này 0 khối) · arch 0 khối `sql`; thiết kế trigger §4 chạy thử trên `ecommerce-postgres` (**17.12**) trong `BEGIN … ROLLBACK` (D4) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | "8 method / 7 quyền" ở §1.2 :67, §2.2 :103-104, §3.1 :129/:144, §10 :529 (đã thống nhất). Bảng TC theo lát §7 :413-418 so với bảng phủ :427-436 và định nghĩa TC ở SRS §14 (TC-01, 04, 05, 12, 18, 19, 22, 25, 26, 29, 31, 36, 39, 44, 47, 48, 50, 52). Đếm phủ: liệt kê TC-01…TC-53 theo lát = 3 + 10 + 15 + 15 + 8 + 2 = **53**, 0 trùng, 0 thiếu. Bảng ánh xạ outcome :353-370 ↔ thứ tự ưu tiên :353 ↔ DTO :151-171 ↔ §3.4 :240 (`NotSupported`) ↔ §5.3 :342-343 | 0 mâu thuẫn. Header :5 và §9.1 :468/:486 trễ một phiên bản SRS (#17) |
| D2 chéo tài liệu / code / D-xx | §3.5 bảng map HTTP :249-260 ↔ `D-539` (1): 10 mã, cùng HTTP (0204/0210 = 500, 0205 = 409, 0207 = 403, 0209 = 413) ✓. §5.3 đường tay :345-351 ↔ `D-540` (A)(1)(2)(3) ✓; `ReconcileResultDto` 7 trường + enum 0…5 ↔ `D-540` (B) ✓. §5.5 :381 thứ tự `0206` → `0208` → `0205`, đích sửa tay 6 trạng thái ↔ `D-541` (#3) ✓; §5.2 bước 4 `Rejected` + `0210` ↔ `D-541` (#9) ✓; §4 hai trigger ↔ `D-541` (#10) ✓; §2.2 `ShipmentEvent : Entity<Guid>, IMultiTenant` ↔ `D-541` (#12) ✓. §1.3/§3.3 ↔ `D-538` ✓. S14–S24 §9.1 ↔ SRS v0.4.7 (đã áp — xem `SHP-002-docreview.md` vòng 5) | 0 lệch nội dung; #17 (nhãn trạng thái) |
| D3 cơ chế thực thi | Đường tay: chống trùng = guard `shipping:reconcile-manual:{ProviderCode}` value có `shipmentId` + lớp hai bắt `23505` theo tên (TC-53 (c)(d)(e) + 2 negative control :417/:418). Thứ tự khoá (đồ thị chờ): huỷ `SC`; tạo `SC → guard create`; B2 `SC(0) → guard webhook`; B3 `ReconcileRun → guard reconcile → SC(0)`; **tay** `SC(0) → guard reconcile-manual`; sửa tay `ShipmentOverride → SC`. Khoá guard có tiền tố `messaging:idempotency:{Scope}:{Value}` nên guard tay ≠ guard job ⇒ không đường nào giữ khoá mà đường kia chờ theo chiều ngược; mọi lần chờ `SC` ở B2/B3/tay đều chờ 0 ⇒ không kẹt. Sửa tay `Cancelled` ⇒ `0206` kiểm **đầu tiên** (TC-28 ca mới). `Busy` không ghi bản ghi guard ⇒ hết bận chạy thật | 0 phát hiện. Đường tay chưa có tiền điều kiện trạng thái (#18) |
| D4 SQL / lệnh | Arch 0 khối `sql`. Dựng §4 :279-280/:288 trên bảng tạm (`psql -U ecommerce`, `BEGIN … ROLLBACK`): hàm `shp_shipment_events_append_only()` kiểm `TG_OP` trước + 2 trigger ⇒ `TRUNCATE` **23001** · `DELETE` **23001** · đổi `RawPayloadMasked` khi `Received` **23001** · `DanhDau(Rejected, 0210)` (chỉ 5 cột) **lọt** · đổi `AttemptCount` sau `Rejected` **23001**; `Down()` `DROP TRIGGER` ×2 rồi `DROP FUNCTION` ⇒ chạy được (`Down OK`, `server_version` 17.12). Độ dài `ProviderEventId` đường tay 10 + 16 + 1 + 32 = 59 ✓ (:290) | 0 phát hiện |
| D5 tên test / tệp / dòng | `ShippingHubLat2f2HostTests.cs:222-256` (Read): `:229` `Assert.Equal(13, hangSo.Count)`, `:231-246` từ điển `mong` 13 dòng, `:247` so khoá, `:249-253` "mọi hằng được map + đúng HTTP" — khớp mốc arch :53/:262. `ShipmentEnums.cs:43-50` `ShipmentAttemptResult` (khuôn enum số đích danh, graph) ✓. `SHP-001-arch` vòng 10: `ShippingHubD532HostTests.cs:316` TC88, `:338` TC89, `:357` TC90, `:385` TC91 (grep tên phương thức) ✓ | 0 phát hiện |
| D6 nhãn tin cậy | Mọi phần mới gắn ⬜ kế hoạch (`D-540`, `D-541`, enum, map HTTP, lát). `SHP-001-arch` :380 đổi 🔶 → ✅ as-built có `file:dòng` + 4 ca test có thật | 0 phát hiện |
| D7 14 quy tắc | #3 guard sai làm gì: đường tay đủ 4 nhánh `IdempotencyOutcome` + `xmin` lệch NÉM `0205` · #4 chống trùng mọi cửa vào: webhook, job, **đường tay** (đã có) · #5 index idempotency: `UX_ShpShipmentEvents_…` là lớp hai đích danh · #6 khoá: `shipping:reconcile-manual:{ProviderCode}` tên chính xác, thứ tự cố định · #7 tiền: `Money.Equals` · #10 mục không áp dụng có lý do · #11–#14: 0 khối Mermaid | 0 phát hiện |

graph: `codegraph_explore "TC70_HostMap ShippingHubLat2f2HostTests ShipmentAttemptResult ShipmentEnums"` → `ShipmentEnums.cs:43-50` `ShipmentAttemptResult` số đích danh 0…4 (khuôn cho `ShipmentReconcileOutcome` §3.1); `Shipment.cs:175-192` `ApplyCreateSucceeded` là chỗ **duy nhất** gán `ProviderTrackingCode` (⇒ `Draft`/`Submitting`/`SubmitFailed` không có mã hãng — căn cứ #18); `Shipment.cs:217-219` `CoTheHuy()`; `Shipment.cs:69-70` `RowVersion` = `xmin`. TC70 xác nhận lại bằng `Read` `:220-257`.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 17 | P3 | header dòng 5; §9.1 dòng 468, 486 | Arch ghi gắn SRS "**v0.4.6**" và S14–S24 "⬜ chờ `ba` áp", nhưng SRS đã là **v0.4.7** (commit `a86ea0db`, changelog `shp-002` :1257: "S14 … S24" đã áp) | Đổi header thành "SRS v0.4.7"; §9.1 ghi "S14–S24 đã áp ở `shp-002` v0.4.7 (commit `a86ea0db`)", giữ bảng làm vết như S1–S13 |
| 18 | P3 | §5.3 "Đường tay" dòng 347-348; bảng ánh xạ dòng 353-370 | Đường tay đọc `Shipment` ở mọi trạng thái, chỉ lấy khoá khi `Created`, rồi vào guard và `ShipmentReconciler`. Arch không nói làm gì khi vận đơn **chưa có mã hãng** (`Draft`/`Submitting`/`SubmitFailed`) hoặc **đã hấp thụ** (`Delivered`/`Returned`/`Cancelled`). `GetStatusAsync(string providerTrackingCode)` (§3.4 :228) sẽ nhận `null` (mã chỉ được gán ở `Shipment.cs:175-192`). Bảng "đúng MỘT outcome" không có hàng cho hai ca này. Hôm nay GHN trả `NotSupported` nên chưa lộ; reader giả trong test hoặc reader thật sau này sẽ cho hành vi chưa định nghĩa (500 ồn, không im lặng) | Thêm bước 1b cho đường tay: chưa có `ProviderTrackingCode` ⇒ NÉM `0205` (409) trước guard, hoặc trả một outcome đã có, ghi rõ chọn gì; đã hấp thụ ⇒ trả `Unchanged`, không gọi hãng (hoặc lý do nếu muốn vẫn gọi). Thêm hàng vào bảng ánh xạ + một ca vào TC-53 (SRS-delta S25 cho `ba`) |

## Không kiểm được

- **`check-feature-doc.ps1 -WP14`:** không áp dụng cho tài liệu `-arch`.
- **D4:** trigger đo trên bảng tạm dựng theo §4, migration EF thật chưa sinh (`W21-2b`). Vì vậy chưa đo việc `migrationBuilder.Sql(...)` đặt trong `Up()`/`Down()` thật.
- **ABP:** `ITenantStore.FindAsync(name)` ABP 10.7, entity history cho `CarrierStatusMapping` và việc map HTTP `500` qua `AbpExceptionHttpStatusCodeOptions` cho mã nội bộ: arch đã giao `be` đo (§7 "Việc đầu tiên"), không chấm.
- **SRS ngoài các hunk đã đọc:** chỉ đối chiếu qua grep tên TC/mã/khoá. Kiểm SRS v0.4.7 ghi ở `SHP-002-docreview.md` vòng 5.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 1 (14/12/2026, arch vòng 2 — 410 dòng): `DOC-CHANGES`, 0 P1 · 5 P2 · 11 P3. Kiểm lại trên arch vòng 3 (`989fe743`) + `SHP-001-arch` vòng 10: 16/16 đã đóng

Nguyên văn vòng 1 (bảng "Đã kiểm", 5 dòng graph, D4 13 tên index): commit `916b333c` của tệp này.

| # | Trạng thái (arch vòng 3) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó (tóm) | Bằng chứng đóng |
|---|---|---|---|---|---|
| 1 | đã đóng | P2 | §3.5 :212; §7 :345 | Không map HTTP `02xx` ⇒ `TC70` đỏ (`13` + "mọi hằng được map") | §3.5 :247-262 bảng 10 mã khớp `D-539` (1); TC70 `13 → 23` + `mong` 10 dòng **cùng commit** `W21-2a`, 0 ngoại lệ; §1.1 :53-54; §7 :413 và :442; ca dải mã `D-512` ⑥ "thêm mới" (đã xác nhận chưa từng dựng). TC70 thật `:229`/`:231-246`/`:247`/`:249-253` khớp mốc |
| 2 | đã đóng | P2 | §5.3 :287; §4 :239; §3.1 :129 | Đường tay không chống trùng; bấm hai lần cùng phút ⇒ `23505` lọt `500`; khoá không có `shipmentId` | §5.3 :345-351 guard `shipping:reconcile-manual:{ProviderCode}` value `{tenant\|host}:{shipmentId:N}:{runId}`; lớp hai :342 bắt `23505` theo tên ⇒ `Unchanged` + `IsReplay`; §3.5 :266 thứ tự khoá; TC-53 (c)(d)(e) :418 + 2 negative control |
| 3 | đã đóng | P2 | §5.5 :299 | Sửa tay `Created → Cancelled` không gọi hãng ⇒ hai vận đơn / hai lần COD | §5.5 :381 `target ∈ {Delivered, Returned, Cancelled}` ⇒ `0206` kiểm đầu tiên; đích sửa tay 6 trạng thái; §3.3 :215; §5.6 :395 (hãng huỷ qua đối soát, S15); TC-28 ca `Cancelled` (S16) |
| 4 | đã đóng | P2 | §7 :331-333 | TC đặt ở lát chưa có code (`2c1` gánh TC-01/04/31…) | §7 :415-418 + bảng phủ :425-436: `2c1` chỉ B1; TC-01/04 ở `2c2`; TC-18/31 ở `2d`; đếm 53, 0 trùng (docrev đếm lại) |
| 5 | đã đóng | P2 | §3.1 :129; §3.4 :206; §5.3 :286 | `ReconcileResultDto` không có hợp đồng; "outcome đã có" chỉ còn `NotSupported` | §3.1 :147-174 DTO 7 trường + `ShipmentReconcileOutcome` 0…5 (`Busy = 5`); bảng ánh xạ :353-370 + thứ tự ưu tiên; câu `D-536` AQ1 (3) = `Busy` (:174); TC-45 (S22) |
| 6 | đã đóng | P3 | header :3, :4, :7 | SRS v0.4.5, quyết định dừng ở `D-537` | :5 "v0.4.6", :8 đủ `D-538`…`D-541` (nay trễ v0.4.7 — #17 mới) |
| 7 | đã đóng | P3 | §1.3 :67; §3.3 :184 | Đường bắt kịp chỉ `SAL-003` | §1.3 :72 và §3.3 :218 theo `D-538`: 5 consumer, mỗi consumer một chủ, cổng P1 |
| 8 | đã đóng | P3 | §1.2; §2.2; §3.1 | "7 method" ở 4 chỗ | "8 method (7 quyền mới)" ở :67, :103, :104, :129, :144, :529 |
| 9 | đã đóng | P3 | §5.2 :275 | `Rejected` + `0210` không có trong SRS §3.3 | §5.2 :328 + S14 :490; SRS v0.4.7 :237, :961, TC-17 :1058 đã áp |
| 10 | đã đóng | P3 | §4 :229, :237 | Một tên trigger cho ROW + TRUNCATE (PostgreSQL không cho) | §4 :279-280, :288: hai trigger một hàm, `Down()` bỏ cả hai; D4 vòng 2 đo chạy được |
| 11 | đã đóng | P3 | §3.5 :215 | Allowlist chỉ khai `ghn` | §3.5 :265 khai `ghn` và `ghtk` (SRS §6.3) |
| 12 | đã đóng | P3 | §2.2 :97; §4 :238 | Chưa chốt lớp cơ sở `ShipmentEvent` | §2.2 :102 `ShipmentEvent : Entity<Guid>, IMultiTenant`, cấm `AggregateRoot`/`ConcurrencyStamp`/`ExtraProperties`/audit |
| 13 | đã đóng | P3 | §5.2 :268; §2.3 :108 | `ProcessAsync` chạy trong tenant nào | §2.3 :114 tiền điều kiện `CurrentTenant` của dòng + khuôn job liệt kê tenant; §5.2 :319 không thấy ⇒ `EntityNotFoundException` |
| 14 | đã đóng | P3 | §4 :239 | "≤ 85" sai | §4 :290 "≤ 59" (10 + 16 + 1 + 32) |
| 15 | đã đóng | P3 | `SHP-001-arch` :379, :381, :385 | Nhãn 🔶 "chưa as-built" sai với code | `SHP-001-arch` :380 ✅ as-built `ShipmentAppService.cs:320-326`, `:328-333`, `:335-341`, `:400-410`, `:431-434` + TC88…TC91 (`ShippingHubD532HostTests.cs:316/:338/:357/:385`, có thật); :382, :386, :447 |
| 16 | đã đóng | P3 | `SHP-001-arch` :387 | Ràng buộc chuyển WP-21 còn để ngỏ | `SHP-001-arch` :388 "✅ đã đóng, `D-536` AQ1", không còn nhánh "chấp nhận lệch" |

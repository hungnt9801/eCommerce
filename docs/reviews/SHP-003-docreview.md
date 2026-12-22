# Doc review — SHP-003 COD: thu hộ, đổi COD (GHN cần OTP)

**VERDICT: DOC-OK** (vòng 3 — kiểm phần đổi v0.14 → v0.15: **0 P1 · 0 P2 · 17 P3** còn mở/mới; P2 #21 của vòng 2 **đã đóng**)

> v0.15 áp đúng S13: §1 bước 2 chỉ còn kiểm đầu vào/cấu hình (quyền, `RequestKey`, vận đơn có mã hãng, `0101`, số tiền (i)–(iv), Setting parse, `Reason`);
> bước 3 theo thứ tự giành khoá → tra `IdempotencyKey` mọi trạng thái (bản ghi cũ / `Messaging:0001`) → `0313` → **chỉ yêu cầu mới**: (a) trạng thái `0302` → (b) trần `0304`
> → (c) `New = Old` `0308` → (d) quyết định duyệt (không ném) → bước 4 INSERT. Thứ tự này nhất quán ở Post-condition, bước 3, A3, E3, E4, E18, BR-007, §3.2 #1, §4.1, §6.2, §12,
> `TC-58` (c)(d) và khớp `SHP-003-arch.md` §5.1 bước 9 (a)–(g). Không còn chữ "`UPDATE … WHERE Status = @expected`" trong SRS. P3 mới: một chỗ còn trỏ "bước 2" cho trần
> (Q17, §15.1), sơ đồ §4.1 vẽ INSERT sau `end`, và thứ tự lỗi khi trùng nhiều điều kiện (a)/(b)/(c) chưa có ca test.

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` (**v0.15** — 22/12/2026, commit `5f187de0`) |
| Ngày · vòng | 22/12/2026 · **vòng 3** (F2b vòng cuối `W28-1`). Phạm vi do ORCH giao: **chỉ phần đổi v0.14 → v0.15** (`git diff HEAD~1 HEAD`, 68 dòng đổi) + grep toàn văn cho thứ tự kiểm |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của BA/ARCH) |
| Đã đọc | SRS dòng 78–98 (§1 toàn bộ: Post-condition, bước 1–10, A1–A7, E1–E18, BR-001…023), 188–211 (§3.2), 243–324 (§4.1, §4.2), 954–987 (§8.2), 1057–1103 (§12), dòng 1187, 1199–1203, 1207, 1222, 1224, 1226 (TC-23, TC-35…39, TC-43, TC-58, TC-60, TC-62), 1412 (F8), 850–873 (§7.1); các dòng khác qua grep `bước 2`, `0304`, `UPDATE`, `WHERE Status`, `@expected`, `đủ trần`, `AttemptCount tăng`, `namespace` |
| Máy | `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md -WP14` → **exit 0** (16/16 heading, 23/23 BR có test, mục đối chiếu Nhanh dòng 1451, 9 câu `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | **Thứ tự kiểm S13** — đối chiếu từng chỗ: Post-condition :89 ("bị chặn ở bước 2–3 (E1–E5, E13, E15, E16, E18, `0101`)") ✓; bước 2 :90 (chỉ đầu vào/cấu hình) ✓; bước 3 :90 khoá → `IdempotencyKey` mọi trạng thái → `Messaging:0001` → `0313` → (a) `0302` → (b) `0304` → (c) `0308` → (d) duyệt ✓; A3 :91 ✓; E3/E4/E18 :92 "bước 3 (a)/(b)/(c), **sau** tra phát lại" ✓; BR-007 :93 "§1 bước 3 (b) … chỉ áp cho yêu cầu **mới**, sau tra phát lại" ✓; §3.2 #1 :192 "NÉM `0304` ở §1 bước 3 (b), trước guard này … `0308` ở bước 3 (c)" ✓; §4.1 :255-273 (bước 2 không còn trạng thái/trần; Note a–d trong nhánh "yêu cầu mới") ✓; §6.2 `0308` :757 (âm/trần hãng/tiền tệ ở bước 2; trùng số ở bước 3) ✓; §12 :1074 ✓. **Grep `bước 2`** (22 lần): :620/:697/:731/:1023 là "bước 2 = xác thực OTP" (nghĩa khác, đúng); :1067/:1077/:1092 là số âm/lẻ/tiền tệ (đúng bước 2); :1444/:1447/:1484 là §15.4/Đối chiếu (lịch sử); **:1379 Q17 còn "NÉM `0304` ở bước 2" + "Đã áp §1 bước 2"** (#29). **Grep `UPDATE`/`WHERE Status`/`@expected`:** 0 lần "`WHERE Status = @expected`"; :225 là `ShpCodRecords … WHERE Status = Pending` (cạnh khác, đúng); còn "`UPDATE … WHERE` 0 dòng" ở §6.2 `0309` :758 (#26 thu hẹp). Sơ đồ §4.1: INSERT :273 nằm **sau** `end` của khối `alt` ⇒ cả nhánh "trả bản ghi cũ" và "409" cũng đi tới INSERT (#30) | 0 P1/P2 · 3 P3 (#26, #29, #30) |
| D2 chéo tài liệu / code / D-xx | SRS v0.15 bước 2–3 ↔ `SHP-003-arch.md` §5.1 bước 1–8 + 9 (a)–(h) :265-288: cùng tập kiểm bước 2, cùng thứ tự bước 3, `Old` đọc một lần trong khoá ✓. `D-600`/`D-624`/`D-625` (3) — "đủ trần + số không đổi ⇒ `0304`" :90, :92, :1074 ✓. `D-504`/`D-515` (1) nhánh `PayloadHash` khác ngoài guard ✓. **Code:** `IIdempotencyGuard.ThucThiAsync(key, payloadJson, xuLy, ct)` (`IdempotencyGuard.cs:29-33`), kết quả `TraVeKetQuaCu`/`XungDotPayload`/`DangXuLy`/`DaThucThi` (:99-152), `ThatBai ⇒ ThuLai` không so hash (:124-126) ⇒ lập luận "POST lặp sau `ThatBai` vào lại `xuLy` và (a) trả dòng đã ghi" đúng với code ✓ | 0 phát hiện |
| D3 cơ chế thực thi | BR-012 "POST lặp ⇒ bản ghi cũ" sau khi chạm trần / đổi trạng thái ⇐ `TC-58` (c)(d) :1222 (đỏ nếu trần/trạng thái kiểm trước tra phát lại) ✓; sau `Confirmed` ⇐ `TC-62` (d) ✓. Thứ tự **giữa** (a)/(b)/(c) khi yêu cầu mới vi phạm cùng lúc hai điều (vd đủ trần + số không đổi ⇒ `0304`, `D-625` (3); trạng thái cấm + số không đổi ⇒ `0302`) chưa có ca nào trong §14 (#31) | 1 P3 (#31) |
| D4 SQL chạy được | Diff v0.15 **không** thêm/sửa khối `sql`/`powershell`/`bash` | không có khối sql mới — 0 phát hiện |
| D5 test/probe/tệp có thật | `IdempotencyGuard.cs:115-116`, `:124-126` (đo qua graph) ✓; `MessagingErrorCodes.cs:14`, `:17` ✓; `TC-58`/`TC-60`/`TC-23` — ID có trong §14.1, 68 TC (không thêm ID) ✓ | 0 phát hiện |
| D6 nhãn tin cậy | Phần đổi không gắn ✅ mới; §15.4 v0.15 ghi "chỉ đổi thứ tự kiểm, không đổi hành vi tiền" — đúng với diff | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: (a)–(c) ném ⇒ 0 dòng, 0 lời gọi hãng :90 ✓ · #4/#5 chống trùng: tra `(TenantId, IdempotencyKey)` + UNIQUE `UX_ShpCodAdjustments_TenantId_IdempotencyKey` ✓ · #7 tiền: so `long` qua `QuyDong()` ✓ · #11–#14 Mermaid §4.1: nhãn dùng `«…»`, 0 `;`, `check:mermaid` 0 lỗi ✓. Đối chiếu Nhanh: dòng mới "D-600/D-624/D-625 (thứ tự kiểm, DOCREV #21)" :1484 khớp thân | 0 phát hiện |

graph: `codegraph_explore "IIdempotencyGuard ThucThiAsync IdempotencyOutcome TraVeKetQuaCu DangXuLy XungDotPayload DaThucThi"` → `IdempotencyGuard.cs:82-167`: giành khoá guard (chờ 5 s, không được ⇒ `DangXuLy` :97-100), `HoanThanh` + cùng hash ⇒ `TraVeKetQuaCu` :111-112, khác hash ⇒ `XungDotPayload` :115-116, `ThatBai` ⇒ `ThuLai` rồi chạy lại `xuLy` (không so hash) :124-126; lỗi trong `xuLy` ⇒ `ThatBai` + ném lại :161-165. Căn cứ: thứ tự mới (kiểm trạng thái/trần/số trong `xuLy`, sau (a)) đúng với cách guard gọi lại `xuLy` khi lần trước ném.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 29 | P3 | §15.1 Q17 (dòng 1379) | Câu chọn (a) "vẫn NÉM `0304` **ở bước 2**" và cột áp "Đã áp **§1 bước 2**, E4, §3.2 #1" — sau S13 trần ở bước 3 (b). Chỗ duy nhất còn trỏ "bước 2" cho trần | Đổi thành "§1 bước 3 (b)" (giữ nguyên lựa chọn đã chốt `D-624`) |
| 30 | P3 | §4.1 sơ đồ (dòng 265-273) | `API->>DB: «INSERT …»` đặt **sau** `end` của khối `alt` "co dong cung PayloadHash / khac / khong co dong" ⇒ đọc sơ đồ, nhánh "trả bản ghi cũ" và "409" cũng đi tới INSERT + gọi GHN; sơ đồ cũng không vẽ giành khoá `shipping:cod-adjust` dù bước 3 mở đầu bằng khoá (có từ trước v0.15) | Chuyển INSERT + các bước sau vào trong nhánh "khong co dong - yeu cau moi" (hoặc thêm Note "hai nhánh trên kết thúc tại đây"); thêm một dòng `API->>API: «gianh khoa cod-adjust»` trước `ThucThiAsync` |
| 31 | P3 | §14.1 (`TC-43`, `TC-58`, `TC-62`); §1 bước 3 (a)–(c) | Thứ tự (a) `0302` → (b) `0304` → (c) `0308` quyết định **mã** trả về khi yêu cầu mới vi phạm cùng lúc nhiều điều (vd "đủ trần + số không đổi ⇒ `0304`" — `D-625` (3), :90/:92/:1074), nhưng không ca test nào ghép hai điều kiện ⇒ đảo (b)/(c) vẫn xanh. Không sai tiền (đều 0 dòng, 0 lời gọi hãng) | Thêm một ca vào `TC-62` (vd (e): trần `3` đã đủ, `New = Old` ⇒ `0304`, 0 dòng) — không cần ID mới |
| 26 | P3 | §6.2 dòng `0309` (dòng 758) | Còn từ vòng 2 (đã thu hẹp — §3.2 #16/#18/#19, §4.2, §5.2, §7.2, §8.1 #6, §8.2 #2, §12, `TC-17` đã đổi): mô tả nhánh (ii) của `0309` vẫn là "`UPDATE … WHERE` **0 dòng**" cho xung đột `xmin` của `ShpCodAdjustments` (S5: nạp entity + `UpdateAsync` + `xmin`) | Đổi thành "xung đột `xmin` khi ghi chuyển trạng thái (S5)" |
| 24 | P3 | §8.2 bảng khoá, hàng `shipping:shipment:{tenantId}:{shipmentId}` (dòng 973) | Còn từ vòng 2: ghi `SHP-003` "**dùng lại**" `ShipmentOverride` nhưng không luồng nào của SRS/arch (§3.7 thứ tự khoá) giành khoá này | Bỏ hàng, hoặc nêu luồng nào giành và vị trí trong thứ tự khoá |
| 13 | P3 | §8.2 #6 (dòng 963) | Còn (thấy lại ở v0.15): "dựa vào `RowVersion` + `UPDATE WHERE`" trái S5 (CAS theo giá trị để webhook cùng hàng **không** xung đột); "guard §3.2 **#4** NÉM `0302`" — cạnh #4 là `Requested → OtpSent`, guard trạng thái vận đơn ở #6 / bước 3 (a) | Ghi B3 so `CodAmount` (S5), `RowVersion` chỉ cho `ShpCodAdjustments`; sửa "#4" → "#6 (Verify) / §1 bước 3 (a) (yêu cầu mới)" |
| 12 | P3 | §7.2 "Job nhặt lại yêu cầu COD treo" (dòng 880) | Còn (thấy lại ở v0.15): "`AttemptCount` tăng" — bảng không có cột này | Bỏ hoặc nêu cột thật |
| 6 | P3 | §14.1 `TC-43` ca (c) (dòng 1207) | Còn từ vòng 1 (thấy lại): ca (c) không cố định trần có giá trị; trần trống ⇒ theo §3.2 #1 phải vào `PendingApproval` | Ghi "(trần có giá trị, chưa vượt)" |
| 9 | P3 | D8, §6.4, §7.1 (dòng 870) | Còn từ vòng 18/12 #1 (không đo lại): số dòng trích dẫn trôi `eCommerceHttpApiHostModule.cs:94`, `eCommerceDbContext.cs:35,378` | Cập nhật một lượt hoặc trích tên symbol |
| 10 | P3 | §0 Phạm vi, §3.3 `Pending → Cancelled`, §7.2 | Còn từ vòng 18/12 #2 (không đo lại): cạnh `Pending → Cancelled` sau backfill không có ETO vào (quét bù (c) của arch §5.5 có, SRS §3.3 chưa nêu) | Ghi cạnh này do job đối soát COD quét (arch §5.5 (c)) |
| 11 | P3 | §6.2 `0101` | Còn từ vòng 18/12 #3 (không đo lại): thông điệp khác bản của chính mã này ở `SHP-001` | Dùng đúng thông điệp `SHP-001` |
| 14 | P3 | §3.2 #18, §6.1 `CloseUnknownAsync`, `IShipmentCodReconciler` | Còn từ vòng 18/12 #6 (không đo lại): SRS không nói `ReconcileAsync` có tự giành `shipping:cod-adjust` không (arch §3.7 đã chốt "không — bên gọi giữ") | Chép câu của arch §3.7 vào §8.2 |
| 16 | P3 | §3.3 bước 1, §6.2 `0310` | Còn từ vòng 18/12 #8 (không đo lại): so cả `Declared` lẫn `Ledger` chỉ đúng khi dung sai `REC-003` = 0 | Một câu nối với `rec-003` Q10 |
| 17 | P3 | §5.2 hàng index `D-125` | Còn từ vòng 18/12 #9 (không đo lại): "không sort" chỉ đúng khi `TenantId = @uuid` | Ghi rõ điều kiện |
| 18 | P3 | §5.2 câu SQL theo kỳ, §6.1 "Thứ tự + trang" | Còn từ vòng 18/12 #10 (không đo lại): con trỏ dạng `OR` nằm ở `Filter` | Đổi sang so hàng hoặc ghi chấp nhận |
| 19 | P3 | §14.1 `TC-65` ca (6) | Còn từ vòng 18/12 #11 (không đo lại): fixture `Delivered` + `ConfirmedAtUtc = NULL` vi phạm `CK_ShpShipments_BR004` | Đổi thành `OutForDelivery` + `PendingConfirmStatus = 7` |
| 20 | P3 | §11 mục 12 | Còn từ vòng 18/12 #12 (không đo lại): "Kèm `TC-65`/`TC-66`" thiếu `TC-67` | Thêm `TC-67` |

## Không kiểm được

- **Thân ngoài diff v0.14 → v0.15:** không đọc lại theo lời gọi ORCH (trừ §1, §3.2, §4, §8.2, §12 đọc trọn để kiểm thứ tự). P3 #9–#11, #14, #16–#20 chép từ vòng trước, **không** đo lại.
- **D4:** v0.15 không thêm khối lệnh/SQL; migration EF chưa sinh (`W28-2a`).
- **CR-1 `sal-003` §7.5:** kiểm riêng ở `docs/reviews/SAL-003-cr1-docreview.md`.
- Hành vi GHN/GHTK (OTP, trần, quota) — nguồn ngoài, đã gắn 🔶/`Open` (Q1–Q4, Q9).

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở đã chép lại vào bảng "Phát hiện". -->

### Vòng 2 — kiểm nhanh F2b v0.13 → v0.14 (22/12/2026): DOC-OK, 0 P1 · 1 P2 · 20 P3. Kiểm lại trên v0.15

| # vòng 2 | Trạng thái (v0.15) | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 21 | **đã đóng** | P2 | §1 bước 2 :90 chỉ còn đầu vào/cấu hình; trạng thái/trần/`New = Old`/duyệt ở bước 3 (a)–(d) **sau** tra `IdempotencyKey` + `0313`; E3/E4/E18 :92, BR-007 :93, §3.2 #1 :192, §4.1 :271, §12 :1074 cùng thứ tự; `TC-58` (c)(d) :1222 đỏ khi đảo |
| 6 | còn — chép lên #6 | P3 | `TC-43` (c) :1207 không đổi |
| 9–11, 14, 16–20 | còn — chép lên | P3 | không đo lại |
| 12 | còn — chép lên #12 | P3 | :880 vẫn "`AttemptCount` tăng" |
| 13 | còn — chép lên #13 (thêm "#4" sai số cạnh) | P3 | :963 |
| 15 | đã đóng | P3 | §8.2 #2 :959 "Nạp entity + method máy trạng thái + `UpdateAsync` với `RowVersion` (`xmin`, S5)" |
| 22 | đã đóng | P3 | `TC-23` :1187 "**1** `ShipmentDiscrepancyFoundEto` (`Kind` tương ứng — S3)" |
| 23 | đã đóng | P3 | §8.2 bảng khoá :968 cột "Chờ giành / giữ (`IAbpDistributedLock` không có tham số TTL — S1)", hai khoá job `SkipIfBusy` (chờ 0) :971-972 |
| 24 | còn — chép lên #24 | P3 | :973 |
| 25 | đã đóng | P3 | §6.1 tách hai khối: `namespace eCommerce.ShippingHub.Carriers.Cod;` :515 và `namespace eCommerce.ShippingHub.Cod;` :631 |
| 26 | còn (thu hẹp) — chép lên #26 | P3 | chỉ còn §6.2 `0309` :758 |
| 27 | đã đóng | P3 | §7.1 khối `D-117` mục 1 :863 "`OrderPaymentStatusHandler` **chỉ** là khuôn cấu trúc lớp … **khác** nó: … **NÉM**" |
| 28 | đã đóng | P3 | `TC-60` (f1) lõi quét bù trong `CurrentTenant.Change(A)`, (f2) job thật mọi tenant, "B có dòng của B, 0 dòng chéo tenant" :1224 |

### Vòng 2 — bảng "Đã kiểm" (nguyên văn, v0.14)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Khoá bỏ TTL (S1); "8 điều" §1 bước 2; INSERT thẳng `PendingApproval` (S10) ở §1 bước 4, §3.1, §3.2 #1, §7.1, §12; `RunId` (S11); `ICodProviderClient` ở Domain (S8); S5 (grep `TryApplyTransition\|IShipmentCodRepository` ⇒ 0); S3; thứ tự bước 2 ↔ bước 3 ↔ D6 | 1 P2 (#21) · 5 P3 (#22–#26) |
| D2 chéo tài liệu / code / D-xx | `D-626`…`D-630`, AQ4; 15 mã §6.2 ↔ arch §3.6; `ShipmentEnums.cs:9-25`; `Order.cs:300-305`; `OrderErrorCodes.cs:13`, `:55`; khuôn `OrderPaymentStatusHandler` | 2 P3 (#27, #28) |
| D3 cơ chế thực thi | `D-628` TC-38 (`EventCoverageScanTests.cs:33-42`); `D-630` 2 cổng máy; `D-629` ⇐ TC-60 (f); BR-012/D6 POST lặp khi đã chạm trần | 0 phát hiện mới ngoài #21 |
| D4 SQL chạy được | Diff không thêm khối lệnh; backfill §11 đo trên bảng tạm PG 17.12 (`ROLLBACK`) | 0 phát hiện |
| D5 test/probe/tệp có thật | `EventCoverageScanTests`, `OrderPaymentStatusHandler.cs:12-51`, `PosController.cs:28-30,75-86`, `ShippingMoney.cs:15-28`, `IdempotencyGuard.cs:115-116` | 0 phát hiện |
| D6 nhãn tin cậy | ⬜/🔶/"chưa đối chiếu" ở phần mới; không ✅ mới chưa đo | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3, #4/#5, #6, #7, #8, #11–#14; dòng Đối chiếu `D-626…D-630` | 0 phát hiện |

### Vòng 1 — kiểm nhanh F1b v0.11 → v0.12 (22/12/2026): DOC-OK, 0 P1 · 1 P2 · 19 P3

| # vòng 1 | Trạng thái (v0.14) | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 1 | đã đóng | P2 | BR-007 có "vượt trần số lần vẫn NÉM `0304` (`D-624`)" |
| 2 | đã đóng | P3 | A3 có "vượt trần số lần vẫn NÉM `0304` — E4, `D-624`" |
| 3 | đã đóng | P3 | §13 NFR-010 "15 phút = `ReconcilePeriodSeconds` `900` (`D-605`)" |
| 4 | đã đóng | P3 | §6.3 tiêu đề "JSON hãng (chưa xác minh — Q1/Q2) và Setting (giá trị go-live người đã chốt)" |
| 5 | đã đóng | P3 | §14.3 có ca (e) `D-624` |
| 6 | còn — chép lên #6 | P3 | `TC-43` (c) không đổi |
| 7 | đã đóng | P3 | `D-625` — E18, §6.2 `0308`, `TC-62` (b)–(d) |
| 8 | đã đóng | P3 | §13 log có `PendingReason` |
| 9–20 | còn — chép lên #9–#20 (#15 đóng ở vòng 3) | P3 | gốc vòng 18/12/2026 #1–#12 |

### Vòng kiểm nhanh v0.11 (18/12/2026): DOC-OK, 0 P1 · 0 P2 · 12 P3 — đã chép thành #9–#20

Các vòng trước nữa (v0.7–v0.9): mọi P1/P2 đã đóng (xem lịch sử git của tệp này).

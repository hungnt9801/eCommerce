# Doc review — SHP-002 Webhook trạng thái vận đơn & đối soát

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` **v0.4.7** (commit `a86ea0db`, 14/12/2026). Delta kiểm: `220b2673` (v0.4.6 — `D-538` + P3 #25–#28; `shp-001` v0.5.23 — #29/#30) và `a86ea0db` (v0.4.7 — S14–S24 của `SHP-002-arch.md` §9.1) |
| Ngày · vòng | 14/12/2026 · **vòng 5** — kiểm nhanh phần đổi, F2b/G2 `W21-1` (phiên N247). Vòng trước (vòng 4, v0.4.5): `DOC-OK`, 0 P1 · 1 P2 · 6 P3 (#24–#30) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | (1) `git diff 5d7dea4c..a86ea0db --stat` (shp-002 73 dòng, shp-001 7 dòng). (2) `git diff -U0 220b2673..a86ea0db` shp-002: mọi hunk (header :17, BR-002 :96, §3.2 #2 :189, §3.3 :237, §5.2 :410/:463, §6.1 :578/:586-589, §6.2 :645/:647, §7.3 :801-802, §8.1 #2 :814, §8.2 :847, §10 :914, §12 :961, TC-06/17/28/45/53, changelog :1257, đối chiếu :1281). (3) `git diff -U0 5d7dea4c..220b2673` shp-002 + shp-001: các dòng thêm/xoá. (4) shp-002 dòng 188–200, 642–652 (§6.2 đủ 10 mã), TC-01/04/05/12/18/19/22/25/26/29/31/36/39/44/47/48/50/52 (grep). (5) `decisions.md` 566–569 (`D-538`…`D-541`). (6) `SHP-002-arch.md` toàn văn (530 dòng — docreview riêng `SHP-002-arch-docreview.md` vòng 2) |
| Máy | `check-feature-doc.ps1 -WP14` (shp-002) → exit 0, **KẾT QUẢ: ĐẠT** (16/16 heading, 14/14 BR có test, mục đối chiếu dòng 1261, 6 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** · `kiem-link-tai-lieu.ps1` → **PASS - 0 tham chiếu chết** · delta thêm **0** khối ```` ```sql ````; thiết kế trigger S24 đo bằng `psql` (dưới) |

Kết quả vòng 5: **0 P1, 0 P2, 2 P3** (cả hai ở shp-002, mới). P2 #24 của vòng 4 **đã đóng** theo `D-538`; 6 P3 #25–#30 **đã đóng**. S14–S24 áp đủ và khớp `D-539`/`D-540`/`D-541` + arch vòng 3: tên khoá, mã `0204`/`0206`/`0210`, `Outcome` 0…5, TC-06/17/28/45/53, đếm **14 BR · 53 TC**.

### 1. SRS ↔ arch ↔ `D-538`…`D-541`: không mâu thuẫn

- **Tên khoá đường tay.** §7.3 :802 `IdempotencyKey.Cua("shipping:reconcile-manual:{ProviderCode}", "{tenant|host}:{shipmentId:N}:{runId}")` = arch §5.3 :349 = `D-540` (A)(1). Dòng job :801 bỏ `man:` khỏi khoá job (S19). §8.2 :847 thêm thứ tự **đường tay** `shipment-create` → guard `reconcile-manual` (S21) = arch §3.5 :266. BR-002 :96 thêm đường tay vào danh sách biên vào (S17).
- **Mã.** `0204` (§6.2 :645): thêm ca đối soát "hãng không tìm thấy ⇒ `FailureCode`, `Outcome = CarrierFailed`, tính `ReconcileAttemptCount`" = arch §5.3 :360 (S20). `0206` (:647): `Delivered`/`Returned` **hoặc** `Cancelled`, kiểm đầu tiên trước `0208`/`0205` = `D-541` (#3) = arch §5.5 :381 (S16). `0210` giữ "(không lộ ra ngoài)" (:651); §3.3 :237, §12 :961, TC-17 :1058 thêm `Rejected` + `0210` = `D-541` (#9) (S14).
- **`Outcome`.** §6.1 ghi chú :586-589: 7 trường DTO + enum `Applied 0` · `Unchanged 1` · `DiscrepancyFound 2` · `CarrierFailed 3` · `NotSupported 4` · `Busy 5`, cùng thứ tự và số với arch §3.1 :163-171 và `D-540` (B). Nhãn ⬜ kế hoạch `W21-2d`, có câu "chưa có trong code, graph 14/12/2026" ✓.
- **TC.** TC-06 :1047 thêm `TRUNCATE` + `DanhDau` lọt ⇒ `23001` (S24). TC-28 :1069 thêm ca `Cancelled` từ `Created` (S16). TC-45 :1086 đường tay `Outcome = Busy`, 0 bản ghi guard (S22), bỏ câu "outcome đã có". TC-53 :1094 thêm (c)(d)(e) (S23). TC-17 (S14). Đếm: changelog :1257 "0 BR/TC mới. **14 BR · 53 test case**"; `check-feature-doc` 14/14 BR có test.
- **§3.2 #2** :189 thêm "đối soát" vào cột "Ai được phép", ghi rõ "**Không** sửa tay (`0206`)" (S15) = arch §5.6 :395.
- **Trigger (S24).** §5.2 :410/:463, §8.1 #2 :814 nêu hai tên trigger, một hàm, `ERRCODE '23001'`, `Down()` bỏ cả hai = arch §4 :279-280/:288. Đã đo (dưới).

### 2. P2 #24 (vòng 4) — đã đóng

§7.1 :735 "Đường bắt kịp — mọi consumer ra quyết định tiền/chứng từ/trạng thái (`D-538`)": bảng 5 consumer (`SAL-003`, `ACC-001`, `REP-001`, `EINV-001`, `REC-003`), mỗi dòng có cơ chế bắt kịp và **chủ**. :745 cổng chặn: consumer chỉ đọc ETO mà thiếu đường bắt kịp ⇒ `docrev` chấm P1 + hỏi DEC trước khi code. §15.1 Q11 :1215 `Đã chốt — D-538`. Vì vậy đường lỗi của #24 (ACC-001/EINV-001 tin ETO "mất được", không có ai chịu trách nhiệm) đã có chủ và có cổng chặn. Khớp `D-538` (3)(4)(5).

### Đồ thị và đo

- `graph: codegraph_explore "TC70_HostMap ShippingHubLat2f2HostTests ShipmentAttemptResult ShipmentEnums"` → `ShipmentEnums.cs:9-26`: `Cancelled = 9`, `Draft = 10` (khớp §3.2 #2/#13); `:43-50` `ShipmentAttemptResult` (khuôn enum số đích danh mà §6.1 :589 dẫn cho `ShipmentReconcileOutcome`); `Shipment.cs:217-219` `CoTheHuy()` (vị từ của `0206` ca `Cancelled` — "huỷ chỉ qua `CancelShipmentAsync`"). `ReconcileResultDto`/`ShipmentReconcileOutcome` chưa có trong index, khớp nhãn ⬜.
- `Read` `test/eCommerce.IntegrationTests/ShippingHubLat2f2HostTests.cs:220-257` (TC70): `:229` = 13 hằng, `:231-246` bảng `mong`, `:249-253` "mọi hằng được map". Khớp `D-539` (2) và câu "`D-539` 0 SRS-delta" ở changelog.
- **D4 đo thật** (`ecommerce-postgres`, `psql -U ecommerce`, `BEGIN … ROLLBACK`, bảng tạm `ShpShipmentEvents`, hàm + 2 trigger đúng S24): `TRUNCATE` ⇒ **23001**; `DELETE` ⇒ **23001**; đổi `RawPayloadMasked` khi `Received` ⇒ **23001**; `UPDATE` 5 cột xử lý sang `Rejected` + `0210` ⇒ **lọt** (đúng TC-06 "5 cột xử lý vẫn chạy được"); đổi `AttemptCount` sau `Rejected` ⇒ **23001**; `DROP TRIGGER` ×2 rồi `DROP FUNCTION` ⇒ chạy được (PostgreSQL **17.12**).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Ràng buộc cấm "**không** sửa tay `Cancelled`" (:189, :647, :914, TC-28): grep `Cancelled` trong §6.1/§10/§14, không chỗ nào cho sửa tay sang `Cancelled`. "Không thêm enum" cũ (`D-536` AQ1 (3)) ở §6.1/TC-45: đã thay bằng `Busy` cả hai chỗ. `0205` HTTP: §6.2 :646 ↔ §6.1 :578 ↔ BR-002 :96. Trigger: §5.2 :410 câu đầu ↔ câu "Hai trigger" cùng đoạn | `0205` §6.2 thiếu HTTP 409 của đường Web Admin (#31). Câu đầu §5.2 :410 còn mô tả theo kiểu hai trigger cũ (#32) |
| D2 chéo tài liệu / code / D-xx | Bảng đối chiếu ở mục 1: tên khoá, mã, `Outcome`, TC ↔ arch vòng 3 ↔ `D-538`…`D-541` (dòng 566–569 đọc nguyên văn phần ①). shp-001 v0.5.23 §8.2 #6/#10 ↔ code (`ShipmentAppService.cs:329-333`, TC88…TC91 — đồ thị vòng 4 + grep `ShippingHubD532HostTests.cs:316/:338/:357/:385`) | Khớp. 0 phát hiện |
| D3 cơ chế thực thi | BR-002 đường tay: guard (khoá có `shipmentId`) + unique `UX_ShpShipmentEvents_…` lớp hai ⇒ TC-53 (c)(d)(e). Sửa tay `Cancelled` ⇒ `0206` kiểm đầu tiên ⇒ TC-28. `TRUNCATE` ⇒ trigger statement ⇒ TC-06 | Đủ. 0 phát hiện |
| D4 SQL chạy được | Delta: `grep -c '^+```sql'` = 0. Thiết kế trigger S24 chạy 1 lượt `psql` trong `BEGIN … ROLLBACK` (mục "Đồ thị và đo") | Chạy được, đúng như mô tả. 0 phát hiện |
| D5 test/probe/tệp có thật | `ShippingHubLat2f2HostTests.cs:222-256` (TC70) ✓ · `ShippingHubD532HostTests.cs:316/:338/:357/:385` (TC88…TC91, shp-001 v0.5.23) ✓ · `ShippingHubLockKeys.cs:24-25` (`provider-config`, #28) đã mở ở vòng 4 ✓ · `AllowlistCongKhaiTests.cs:42` không đổi | 0 tên ma |
| D6 nhãn tin cậy | Mọi đoạn mới gắn ⬜ kế hoạch (`W21-2`/`W21-2a`/`2d`); mục đối chiếu :1281 ghi "⬜ kế hoạch … graph: chưa có `ReconcileResultDto`". shp-001 v0.5.23 đổi ⬜ → ✅ có `file:dòng` + ca có thật | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: đường tay bận ⇒ `Busy`, trùng ⇒ `IsReplay`, `xmin` ⇒ NÉM `0205` ✓ · #4/#5 chống trùng + index đích danh cho đường tay ✓ · #6 tên khoá `shipping:reconcile-manual:{ProviderCode}` chính xác ✓ · #11–#14 Mermaid PASS · mục đối chiếu :1281 có dòng `D-539 / D-540 / D-541`, thân đã sửa theo (kiểm ở D1/D2) | 0 phát hiện ngoài #31/#32 |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 31 | P3 | §6.2 dòng 646 (`0205`) | Cột HTTP chỉ ghi "*(vẫn trả `200` — D4; luồng webhook/đối soát)*". Nhưng chính SRS có hai đường Web Admin ném `0205` qua HTTP: §6.1 :578 `TriggerReconcileAsync` "`xmin` lệch ⇒ **NÉM** `0205` (409)" và BR-002 :96 sửa tay gửi lại ⇒ `0205`. `D-539` (1) map `0205 ⇒ 409`. FE (`WEB-001`) đọc §6.2 sẽ nghĩ `0205` không bao giờ tới từ HTTP | Thêm vào cột HTTP của `0205`: "`409` — đường Web Admin (`OverrideStatusAsync` cạnh sai/`xmin` lệch, `TriggerReconcileAsync` `xmin` lệch; map ở Host — `D-539`)" |
| 32 | P3 | §5.2 dòng 410 | Câu đầu vẫn viết "trigger `BEFORE UPDATE` từ chối … ; trigger `BEFORE DELETE` từ chối mọi dòng", tức hai trigger UPDATE/DELETE riêng. Câu sau cùng đoạn lại nói "**Hai trigger, một hàm**: `AppendOnly` = `UPDATE OR DELETE`, `NoTruncate` = `TRUNCATE`". Đọc câu đầu, người làm có thể dựng ba trigger hoặc đếm sai số trigger trong `PostgreSqlSchemaTests` | Viết lại câu đầu theo hành vi, không theo số trigger: "`UPDATE` bị từ chối khi … ; `DELETE` và `TRUNCATE` bị từ chối mọi dòng", để câu "Hai trigger, một hàm" là nơi duy nhất nói số trigger |

## Không kiểm được

- Vòng 5 **không** đọc lại toàn văn shp-002. Chỉ đọc các hunk của delta và ngữ cảnh đã ghi ở "Đã đọc".
- Code `W21-2` (đường tay, `ReconcileResultDto`, map HTTP 10 mã, hai trigger) chưa có. TC70 `13 → 23`, TC-06, TC-28, TC-45, TC-53 sẽ chứng minh.
- Đường tay khi vận đơn chưa có mã hãng hoặc đã hấp thụ: SRS và arch đều chưa nói. Đã ghi ở `SHP-002-arch-docreview.md` #18 (P3), sẽ thành SRS-delta nếu arch chọn.
- Sự thật NCC (Q1/Q2) chưa xác minh, như các vòng trước.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 4 — G1 `W21-1` (14/12/2026, v0.4.5): `DOC-OK`, 0 P1 · 1 P2 · 6 P3. Kiểm lại trên v0.4.6/v0.4.7: 7/7 đã đóng

| # | Trạng thái (v0.4.7) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó | Bằng chứng đóng |
|---|---|---|---|---|---|
| 24 | đã đóng | P2 | §7.1 dòng 722, 728 | Nợ "đường bắt kịp" chỉ giao Sales; ACC-001/EINV-001 dùng ETO thông báo để ghi tiền mà không có chủ | §7.1 :735 bảng 5 consumer có cơ chế + chủ (`D-538`); :745 cổng chặn P1 + DEC; §15.1 Q11 :1215 `Đã chốt — D-538`; mục đối chiếu :1282 |
| 25 | đã đóng | P3 | §1 Basic Flow bước 6 dòng 93 | "(b)–(d) trong `xuLy`" trong khi (b) chạy trước guard | Bước 6 tách "(b0) **trước** guard (a): tra `Shipment` … `TryAcquire` khoá `shipment-create`"; "(a)–(e) chạy trong khoá (thứ tự `shipment-create` → guard, §8.2)" |
| 26 | đã đóng | P3 | BR-009 dòng 96 | Allowlist IP xếp vào options/dữ liệu | BR-009 :96 "cấu hình (`ShippingHubOptions`), **ABP Setting** `ShippingHub.*` (vd allowlist IP — §6.3) hoặc **dữ liệu**" |
| 27 | đã đóng | P3 | §6.3 dòng 691 | Setting động theo hãng chưa nói định nghĩa cho hãng nào | §6.3 dòng `WebhookIpAllowlist.{providerCode}` thêm "**Một định nghĩa** …" cho mỗi `ProviderCode` đã biết (diff `220b2673`); arch §3.5 :265 khai `ghn` + `ghtk` |
| 28 | đã đóng | P3 | §8.2 bảng khoá dòng 830 | `shipping:webhook-allowlist:*` lệch hàm `ProviderConfig` | §8.2 `shipping:provider-config:{providerCode}` *(đã có — `ShippingHubLockKeys.cs:24-25`)* |
| 29 | đã đóng | P3 | `shp-001` §8.2 #10 dòng 975 | "hôm nay huỷ không khoá" lỗi thời | `shp-001` v0.5.23 §8.2 #10: ✅ as-built `ShipmentAppService.cs:329-333` + TC-88…TC-91 (`ShippingHubD532HostTests.cs`, có thật `:316/:338/:357/:385`) |
| 30 | đã đóng | P3 | `shp-001` §8.2 #6 dòng 971 | Ràng buộc chuyển WP-21 để ngỏ | `shp-001` v0.5.23 §8.2 #6: đã chốt `D-536` AQ1 (changelog v0.5.23 "#30 §8.2") |

Nội dung gốc của vòng 4 (giữ nguyên, chỉ hạ cấp heading và đổi bảng phát hiện thành bảng trạng thái ở trên):

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (v0.4.5, commit `5d7dea4c`, 14/12/2026; 1259 dòng). Kèm `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` v0.5.22 (P3 #22) và `docs/features/shipping/SHP-001-arch.md` vòng 9 (P3 #23) |
| Ngày · vòng | 14/12/2026 · **vòng 4** — G1 `W21-1`, kiểm nhanh tiếp theo (phiên N247). Vòng trước (vòng 3 = G1 trên v0.4.3): `DOC-OK`, 0 P1 · 0 P2 · 11 P3 (#13–#23) |
| Kết luận vòng | `DOC-OK` |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | (1) `git diff -U0 4e892159 98938b62 -- docs/features/shipping/` (vòng 2 của BA, v0.4.4 + shp-001 v0.5.22), các dòng thêm. (2) `git diff 98938b62 5d7dea4c` của shp-002 (v0.4.4 → v0.4.5): danh sách hunk + các dòng thêm/xoá. (3) Đọc nguyên văn shp-002 dòng 72–97 (D5–D10, §1), 334–493 (§5.2 + đầu §6.1), 525–709 (§6.1–§6.4), 711–788 (§7), 789–844 (§8), 1063–1076 (TC-39…TC-53); grep `shipment-create` (toàn tệp, 31 chỗ), các dòng sơ đồ 273/278/280/283. (4) `docs/nhanh/decisions.md` dòng 564–565 (`D-536`, `D-537`). (5) `XC-003` dòng 49 (D6), 71 (E3), 72 (BR-003…006), 350, 444, 449. (6) `docs/coding-conventions.md` dòng 122–146 (§6.2). (7) shp-001 dòng 970–975 (§8.2 #5–#10); `SHP-001-arch.md` grep `Workers:Enabled\|D-534\|D-535` |
| Máy | `check-feature-doc.ps1 -WP14` (shp-002) → exit 0, KẾT QUẢ: ĐẠT (16/16 heading, 14/14 BR có test, mục đối chiếu dòng 1240, 6 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → 4 khối shp-002 PASS (104, 158, 250, 295) · diff v0.4.5 thêm **0** khối ```` ```sql ```` |

Kết quả vòng 4: **0 P1, 1 P2, 6 P3** (4 ở shp-002, 2 ở shp-001). 11 P3 của vòng 3 (#13–#23) **đã đóng hết**. Phần áp `D-536` AQ1–AQ4 / `D-537` khớp dòng quyết định và khớp code as-built. P2 duy nhất (#24) là khe của chính `D-536` AQ2 (3): nợ "đường bắt kịp" chỉ giao cho consumer Sales, còn ACC-001/EINV-001 dùng cùng ETO thông báo để ghi tiền thì không có chủ.

#### 1. Khoá `shipment-create` (D7, §1 bước 6, §3.3, §8.2 #5/#6/#9, bảng khoá, NFR-007, §12): đạt, không có vòng kẹt

- **Khớp code.** `ShipmentAppService.cs:133-138`: đường tạo lấy `ShipmentCreate(CurrentTenant.Id, orderId)` chờ `LockWaitSeconds`, bận ⇒ `LockErrorCodes.KhongGianhDuocKhoa`. Guard `shipping:create` (`:39`) chạy **sau** khoá ⇒ thứ tự `shipment-create → guard`, đúng câu ở bảng khoá dòng 829. `:329-333`: huỷ lấy **chỉ** `ShipmentCreate(dau.TenantId, dau.OrderId)`, `:337-341` đọc lại trong khoá, `:345-360` `switch` + `CoTheHuy()` ⇒ `0105` trước lời gọi hãng. Đúng như §8.2 #9 (dòng 820) mô tả.
- **Không đụng tên khoá với guard.** Khoá guard là `messaging:idempotency:{Scope}:{Value}` (`IdempotencyModels.cs:66`). Vì vậy guard `shipping:reconcile:*` của B3 **không** trùng tên với khoá job `shipping:reconcile:{providerCode}:{tenantId}`, và cũng không phải "acquire lồng cùng tên khoá".
- **Đồ thị chờ khoá không có vòng.** Các đường lấy khoá:
  - Huỷ: chỉ `SC`, chờ 10 s.
  - Tạo: `SC` → guard `create`.
  - B2 / job nhặt lại: `event-retry` → `SC` (chờ 0) → guard `webhook` (chờ 5 s).
  - B3: `ReconcileRun` → guard `reconcile` → `SC` (chờ 0).
  - Sửa tay: `ShipmentOverride` → `SC` (chờ 10 s).

  Không đường nào giữ một khoá guard hay `ShipmentOverride` rồi chờ khoá mà đường kia đang giữ trước. Ở B3 và B2, mọi lần chờ `SC` đều là 0 ⇒ không thể kẹt vòng. Lập luận "thứ tự cố định + chờ 0" đúng.
- **Khớp `XC-003`.** BR-004 chỉ đòi "timeout hữu hạn": chờ 0 là hữu hạn. BR-005 và E3 cấm acquire lồng **cùng tên khoá**; khoá khác tên lồng nhau không bị cấm. NFR-007 (dòng 97) và D9 (dòng 76) nay viết "cùng tên khoá" ⇒ khớp. Có một lệch nhỏ **trong `XC-003`**, không phải trong shp-002: cột quyết định D6 (dòng 49) viết "Cấm acquire lồng trong cùng luồng", **không** có vế "cùng tên". Không tính vào vòng này. Ghi ở "Không kiểm được" để ORCH biết.
- **Bận khoá.** B2 thoát trước guard, dòng giữ `Received`, `AttemptCount` không đổi. Câu này nhất quán ở 6 chỗ: §1 bước 6 (93), §3.3 (dòng diff 29), sơ đồ 273/280, §8.2 #5 (816), §12 bảng lỗi, TC-44 (1067, "**0** bản ghi guard" khớp với khoá lấy trước guard). B3 bỏ vận đơn, không `ReconcileAttemptCount++` (TC-45). B1 không khoá (D7, 840).

#### 2. §7.1 phân loại ETO: đúng `coding-conventions.md` §6.2 và `CLAUDE.md` §7, còn một khe ở phía consumer (#24)

- Đã đối chiếu câu hỏi §6.2 (dòng 138): *"mất ETO có mất thông tin DB không có?"* với từng trường:
  - `ShipmentStatusChangedEto`: cột ở `ShpShipments`/`ShpShipmentEvents`; dòng đối soát/sửa tay cũng có dòng sự kiện (412–413).
  - `ShipmentDeliveredEto`: `CodAmount`/`CodCurrency` = cột `ShpShipments` (363–364); `DeliveredAtUtc` = `ConfirmedAtUtc`.
  - `ShipmentDiscrepancyFoundEto`: 9 trường đều có cột ở `ShpDiscrepancies` (434–445).

  Ngoại lệ duy nhất là `FromStatus`, đúng `D-536` AQ2 (2). Kết luận: xếp **thông báo** là đúng luật; luật fail-closed của `CLAUDE.md` §7 chỉ áp cho loại mang dữ liệu.
- Khuôn as-built có thật: `ShipmentCreatedEto` (`ShipmentEtos.cs:11`) và `ShipmentCancelledEto` (`:76`) đều implement `INotificationEvent`. `EventCoveragePhanLoaiTests` có thật (`test/eCommerce.Tests/EventCoverage/EventCoveragePhanLoaiTests.cs:30`).
- Không còn chỗ nào trong §7.1/§14 viết ETO "mang dữ liệu" hay bắt consumer dùng `FromStatus`. Dòng 721 và 728 đều có câu cấm.
- **Khe (#24).** Phần nợ "đường bắt kịp" (dòng 728) chỉ viết cho consumer Sales. Trong khi đó, bảng dòng 722 cho `ShipmentDeliveredEto` hai consumer quyết định tiền/chứng từ: **ACC-001** (ghi nhận doanh thu) và **EINV-001** (điều kiện phát hành).

#### 3. Tenant `host`, Unmatched, `ShipmentEventDto`: đạt

- **Tenant `host`.** D8 (75), §6.2 `0207` (643), §12 dòng mơ hồ và TC-49 (1072) dùng cùng quy tắc: so không phân biệt hoa/thường; trùng tên tenant ⇒ `0207` 404 `unknown_tenant` + log `Error`; hằng một chỗ với `ShippingHubLockKeys`. Code: `ShippingHubLockKeys.cs:9` hiện là `private const string Host = "host"` ⇒ câu "⬜ `be` `W21-2` đưa ra hằng công khai" là đúng.
- **Unmatched.** A4 (94), §5.2 `Kind` (438), §5.2 cột `ShipmentId` NOT NULL (436), §5.2 ghi chú tra cứu (412–414), §12 và TC-50 (1073) thống nhất: **0** dòng `ShpDiscrepancies`, `UnmatchedEvent = 5` giữ chỗ. NFR-010 ("mã thô không ánh xạ ⇒ `Discrepancy`") nói về **mã trạng thái**, không phải vận đơn không khớp ⇒ không mâu thuẫn.
- **`ShipmentEventDto`.** §6.1 (569) có đủ 6 trường bắt buộc của `D-537` (1), mỗi trường có cột ở §5.2 (392–403). Cấm `RawPayloadMasked`/`SourceIp` khớp BR-006; TC-48 (b) phủ. `ShipmentDto` không thêm trường, đúng `D-537` (2).

#### 4. §6.3 cấu hình: tên không va chạm, `StatusPath` có ghi "chưa xác minh"

- `ShippingHubOptions.cs:10-56`: chỉ có `Providers` + `ShippingHubProviderOptions` (`Enabled`, `BaseUrl`, `ApiToken`, `ShopId`, `AddressModel`, `FromAddress`, `DefaultServiceId`, `EnableLiveCalls`, `AllowSimulation`, `FeePath`, `CreatePath`, `CancelPath`). Không có thuộc tính `Workers` ⇒ khoá `ShippingHub:Workers` bind vào lớp riêng không đụng. `StatusPath`/`Webhook` là kế hoạch, có nhãn ⬜ (661).
- `ShippingHubSettingNames.cs:11-18` có 8 hằng. 9 setting mới ở §6.3 (683–691) **không** trùng tên nào. Mốc `:15-17` (`CallTimeoutSeconds`, `MaxRetries`, `LockWaitSeconds`) đúng.
- `StatusPath`: dòng 661 ghi "endpoint CHƯA xác minh (§15 Q1)"; §7.3 (771–777) ghi "chưa kiểm chứng" và "chưa có nguồn nào để xác minh". Không suy đoán endpoint.
- Còn hai khe nhỏ về chỗ đặt allowlist IP: #26 và #27.

#### 5. TC-44…TC-53: đích BR hợp lệ, nhãn đúng

- Cả 10 TC đều là kế hoạch (`qa` `W21-2c`/`W21-4`). §14 không gắn ✅, không khẳng định đã có. Mọi BR ở cột "Phủ" đều tồn tại (`check-feature-doc` 14/14).
- Tên được nhắc như đang có đều có thật: `ShippingHubLockKeys.ShipmentCreate` (`:12-13`), `EventCoveragePhanLoaiTests` (`:30`), `ShipmentDiscrepancyKind`/`IWebhookTenantResolver`/`ProcessAsync` được ghi là kế hoạch. `LoyaltyWorkersTests.cs:739/:786/:794` đã kiểm ở vòng 3.
- DoD (dòng diff 277) "53 test case" khớp TC-01…TC-53.

#### 6. Đoạn lỗi thời ở shp-001 (#29, #30)

Câu ORCH nghi là đúng. shp-001 §8.2 #10 (dòng 975) còn viết "hôm nay huỷ **không** khoá", trong khi code đã khoá. #6 (dòng 971) còn để ngỏ ràng buộc mà `D-536` AQ1 đã chốt.

#### Đồ thị và đo (vòng 4)

- `graph: codegraph_explore "ShipmentAppService CreateAsync CancelAsync ShippingHubLockKeys ShipmentCreate IAbpDistributedLock TryAcquireAsync LockWaitSeconds"` → `ShippingHubLockKeys.cs:7-35`: `Host` private `:9`, `ShipmentCreate` `:12-13`, `ProviderConfig` `:24-25` sinh `shipping:provider-config:{providerCode}`. `ShipmentCreate` có 10 caller: `CreateShipmentAsync`, `CancelShipmentAsync`, `ThuLaiAsync` (job), ca `TC88_…Huy_khoa_ShipmentCreate_dang_bi_giu…`, `TC91_…Ten_khoa_huy_bang_ten_khoa_tao…`. `ShippingHubSettingNames.cs:9-32` (8 hằng).
- `graph: codegraph_explore "IdempotencyGuard ThucThiAsync lock name TryAcquireAsync IdempotencyKey Cua"` → `IdempotencyModels.cs:66` `KhoaLock() => $"messaging:idempotency:{Scope}:{Value}"`; `IdempotencyGuard.cs:56` chờ 5 s, `:94-95` `TryAcquireAsync(key.KhoaLock(), ChoKhoaToiDa)`.
- `graph: codegraph_explore "ShippingHubOptions ShippingHubProviderOptions BaseUrl CreatePath CancelPath EnableLiveCalls ShippingHubApplicationModule OnApplicationInitializationAsync"` → `ShippingHubOptions.cs:10` (50 caller). Đã mở nguyên văn `:1-72`.
- `graph: codegraph_explore "ShipmentCreatedEto ShipmentCancelledEto INotificationEvent EventCoveragePhanLoaiTests ShipmentSubmitPipeline PublishAsync"` → `ShipmentEtos.cs:11` và `:76` implement `INotificationEvent`.
- `Read` xác nhận: `ShipmentAppService.cs:120-149` (khoá tạo `:133-138`), `:305-364` (khoá huỷ `:329-333`, `switch` `:345-360`).
- D4: diff không thêm khối SQL ⇒ không chạy `psql`.

#### Bảng "Đã kiểm" của vòng 4

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep `shipment-create` (31 chỗ), so D7 ↔ §1 bước 6 ↔ §3.3 ↔ sơ đồ 273–283 ↔ §8.2 #5/#6/#9 ↔ bảng khoá ↔ NFR-007 ↔ TC-44…47. So ràng buộc cấm `FromStatus` (717, 721, 728) với mọi chỗ dùng. So `UnmatchedEvent` A4 ↔ §5.2 ↔ TC-50 ↔ NFR-010. So BR-009 ↔ §6.3 | Khoá, ETO, Unmatched: 0 mâu thuẫn. Bước 6 nói "(b)–(d) trong `xuLy`" nhưng (b) chạy trước (a) (#25). BR-009 lệch chỗ đặt allowlist (#26) |
| D2 chéo tài liệu / code / D-xx | 4 truy vấn đồ thị + `Read` `ShipmentAppService.cs`, `ShippingHubOptions.cs`. Thân tài liệu ↔ `D-536` AQ1–AQ4, `D-537` (1)(2). `XC-003` BR-004/005/E3. `coding-conventions.md` §6.2. shp-001 §8.2 #6/#10 | Khớp. Lệch: tên khoá `ProviderConfig` (#28); shp-001 lỗi thời (#29, #30). `D-536` AQ2 (3) chỉ phủ Sales (#24) |
| D3 cơ chế thực thi | Khoá bận ⇒ TC-44/45/46 + negative control TC-44. Ngoại lệ `FromStatus` ⇒ reflection TC-48. `host` ⇒ TC-49. Unmatched ⇒ TC-50 | Đủ. Nợ đường bắt kịp cho ACC-001/EINV-001 không có chủ, không có gì đỏ (#24) |
| D4 SQL chạy được | `git diff 98938b62 5d7dea4c … \| grep -c '^+```sql'` = 0 | Không có khối mới, không chạy |
| D5 test/probe/tệp có thật | Mở `ShipmentAppService.cs:133-138`, `:329-333`, `:345-360` ✓ · `ShippingHubLockKeys.cs:9`, `:12-13` ✓ · `ShippingHubOptions.cs:10-56` ✓ · `ShippingHubSettingNames.cs:15-17` ✓ (trong `:9-32`) · `ShipmentEtos.cs:11`, `:76` ✓ · `EventCoveragePhanLoaiTests.cs:30` ✓ · `SHP-001-arch.md:11`, `:409` (`D-534`) ✓ | 0 tên ma. shp-001 dẫn `:309-381` "không khoá", sai so với code (#29) |
| D6 nhãn tin cậy | TC-44…53 đều ⬜ kế hoạch. Không thêm ✅ mới. `StatusPath`/endpoint "chưa xác minh" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: bận khoá B2/B3/sửa tay đều có nhánh ✓ · #6 tên khoá: `shipment-create` đúng code; `webhook-allowlist` lệch (#28) · #8 endpoint: cấu hình + "chưa xác minh" ✓ · #11–#14 Mermaid PASS · mục đối chiếu dòng 1240 có thêm `D-536`/`D-537` | #28 |

#### Không kiểm được (vòng 4)

- Vòng 4 **không** đọc lại toàn văn shp-002. Ngoài các đoạn ở "Đã đọc", chỉ kiểm bằng grep/diff.
- `ShippingHubLat2f1Tests.cs:429` (ca 8 → 15 hằng permission, #21) **chưa** mở dòng. Tên tệp có trong đồ thị (caller của `ShipmentCancelledEto`).
- Hành vi ABP khi đọc setting chưa định nghĩa (#27) **chưa đo** trong repo.
- `XC-003` D6 (dòng 49) "cấm acquire lồng trong cùng luồng" thiếu vế "cùng tên khoá", trong khi BR-005/E3/§8 dòng 350 có vế đó. Đây là lệch của `XC-003`, không phải của shp-002; để ORCH quyết có giao `ba` hay không.
- Code `W21-2` (B2/B3/sửa tay, resolver, 4 ETO, 3 bảng) chưa có. TC-44…TC-53 là nơi chứng minh.
- Sự thật NCC (Q1/Q2) chưa xác minh, như các vòng trước.

### Vòng 3 — G1 `W21-1` (14/12/2026, v0.4.3): `DOC-OK`, 0 P1 · 0 P2 · 11 P3. Kiểm lại trên v0.4.4/v0.4.5: 11/11 đã đóng

| # | Trạng thái (v0.4.5) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó | Bằng chứng đóng |
|---|---|---|---|---|---|
| 13 | đã đóng | P3 | §12 B3; BR-013 | Phục hồi `23505` chỉ viết cho job; ở B2 guard che `23505` bằng `25P02` | BR-013 dòng 96 ("B2 ⇒ bắt `23505` **trong** `xuLy` trước khi tới guard, dòng sự kiện giữ `Received`, job nhặt lại"); §12 B3 "Phục hồi — hai đường (i) job (ii) B2" (diff `4e892159..98938b62`) |
| 14 | đã đóng | P3 | §12 B3; §5.2 | `23505` từ `…_RunId` thì không có dòng mở | §5.2 dòng 470 + §12 B3: không thấy dòng mở ⇒ log `Information` + bỏ qua; TC-38 thêm ca "không thấy dòng mở" (1033) |
| 15 | đã đóng | P3 | §12 B3 | "hoặc lô nhỏ"; UoW không ghi `requiresNew` | B3: "Mỗi vận đơn một UoW `Begin(requiresNew: true, isTransactional: true)` — **không** gộp lô … **không** lồng vào UoW của lượt chạy" |
| 16 | đã đóng | P3 | §14 TC-38 | Không TC phủ rollback phần đổi trạng thái | TC-42 (lệch A3 kèm đổi trạng thái, kỳ 1 `Status` không đổi + 0 ETO, kỳ 2 đúng 1 ETO) |
| 17 | đã đóng | P3 | §6.3; NFR-005; §14.3; §15.3 | Điều kiện bật cờ chỉ ở §6.3 | NFR-005 dòng 97 "(khi `ShippingHub:Workers:Enabled = true` … §15.3 #9)"; §14.3 dòng DoD "Cờ worker"; §15.3 #9 |
| 18 | đã đóng | P3 | §6.3 | Thiếu điều kiện R6 của `D-534` (4) | §6.3 dòng 696: "**và** có `D-xx` riêng cho R6 … go-live `SHP-002` gắn với quyết định R6" |
| 19 | đã đóng | P3 | §6.3 | "3 ca `BR023_*`" mơ hồ | §6.3 dòng 697: `BR023_Workers_*` (`LoyaltyWorkersTests.cs:739`, `:786`, `:794`) |
| 20 | đã đóng | P3 | §14.1 | Hành vi cờ không có TC | TC-43 (1063) |
| 21 | đã đóng | P3 | §9 | Hằng permission đặt khác as-built | §9: thêm 7 quyền vào **cùng** `eCommerceConsts.Permissions.Shipping` (`eCommerceConsts.cs:516-534`), cấm lớp hằng thứ hai; ca `ShippingHubLat2f1Tests` 8 → 15 (dòng `:429` chưa mở — xem "Không kiểm được") |
| 22 | đã đóng | P3 | `SHP-001` §6.4 | "3 ca `BR023_*`" mơ hồ | shp-001 v0.5.22 dòng 822: `BR023_Workers_*` + mốc dòng |
| 23 | đã đóng | P3 | `SHP-001-arch.md` §3.7/§5.4 | Arch chưa sửa theo `D-534`/`D-535` | `SHP-001-arch.md:11` (vòng 9, `D-534` (5)/`D-535` (2), docreview #23), `:409` (đăng ký có điều kiện `D-534`) |

Nội dung gốc của vòng 3 (giữ nguyên, chỉ hạ cấp heading và đổi bảng phát hiện thành bảng trạng thái ở trên):

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (v0.4.3, commit `23a6d4a4`, 14/12/2026; 1210 dòng). Kèm delta `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` v0.5.21 (mục "Delta SHP-001 v0.5.21") |
| Ngày · vòng | 14/12/2026 · **vòng G1 `W21-1`** (phiên N247, kiểm nhanh phần đổi; điều kiện (2) và (6) của `D-533`). Vòng trước: kiểm nhanh v0.4.2 cùng ngày, `DOC-OK`, 0 P1 · 0 P2 · 10 P3 |
| Kết luận vòng | `DOC-OK` |
| Đã đọc | (1) `git diff b4a920af 0cf125d1` của shp-002 (`a915d86a` §6.1 `D-520` + `0cf125d1` §6.2 `D-525`), toàn bộ. (2) `git diff adc42bc6 23a6d4a4` của `docs/features/shipping/` (shp-002 + shp-001), toàn bộ. (3) Đọc thêm shp-002 dòng 186–203 (§3.2), 258–287 (sơ đồ §4.1), 384–411 (§5.2 `ShpShipmentEvents`), 560–599 (§6.1–§6.2), 641–685 (§6.3), 829–860 (§9); grep `23505` (24 chỗ, đọc ngữ cảnh 448, 450, 639, 797, 907, 924), grep `/api/app/`. (4) shp-001 dòng 684–701 (§6.2), 1003–1027 (§9); `SHP-001-arch.md` grep `Workers:Enabled\|RateSyncPeriodSeconds\|D-534\|D-535`. (5) `docs/nhanh/decisions.md` dòng 561–563 (`D-533`, `D-534`, `D-535`) |
| Máy | `check-feature-doc.ps1 -WP14` (shp-002) → exit 0, KẾT QUẢ: ĐẠT (16/16 heading, 14/14 BR có test, mục đối chiếu dòng 1193, 6 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → 4 khối shp-002 PASS (104, 158, 249, 293), 3 khối shp-001 PASS · `kiem-link-tai-lieu.ps1` → `PASS - 0 tham chiếu chết` |

Kết quả vòng G1: **0 P1, 0 P2, 11 P3** (9 ở shp-002, 2 ở delta shp-001). 10 P3 của vòng trước (#3–#12) **đã đóng hết**. 11 P3 mới đều không làm sai tiền/tồn/trạng thái im lặng: các nhánh lỗi đều ồn hoặc tự lành ở nhịp sau. Riêng điều kiện (2) của `D-533` (diff `a915d86a`/`0cf125d1`): **0 P1 · 0 P2** ⇒ tạm duyệt vẫn hiệu lực cho `W21-2`.

#### Phạm vi 1 — diff `b4a920af..0cf125d1` (`D-520` §6.1, `D-525` §6.2): đạt

- Route Web Admin ở §6.2 (dòng 585–592) dùng tiền tố `/api/v1/shipping/…`, khớp `SHP-001` §6.2 (dòng 684–693, 699). Code: `ShipmentController.cs:22` `[Route("api/v1/shipping")]`, `:23` `[Authorize]` cấp class. `ShipmentAppService.cs:34-35` có `[Authorize]` + `[RemoteService(IsEnabled = false)]` ⇒ không sinh route `/api/app` song song, đúng câu ghi chú dòng 594.
- Route mới của `SHP-002` không đụng route sẵn có: `shipments/{id}/events` vs `shipments/{id:guid}/create-attempts` (`ShipmentController.cs:61`); `POST shipments/{id}/reconcile` vs `POST shipments/estimate-*` (`:69`, `:75`; ràng buộc `:guid` tách được).
- `/api/app/shipment*` chỉ còn ở câu phủ định (dòng 594) và changelog v0.4.1 (dòng 1187). Không sót.
- §9 khớp về **tên** permission: `eCommerce.Shipping.Shipments.View` trùng hằng `eCommerceConsts.Permissions.Shipping.ShipmentsView` (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:519`). 5 quyền mới (`Shipments.Reconcile`/`.Override`, `Discrepancies.*`, `StatusMappings.*`) chưa có trong code, đúng vì là kế hoạch. Chỗ **đặt** hằng thì lệch as-built (#21, P3).
- Ghi chú `canCancel` (dòng 578) khớp code: `ShipmentDtos.cs:52` `public bool CanCancel`, `ShipmentDtoMapper.cs:35` `CanCancel = s.CoTheHuy()`; `SHP-001` §6.1 định nghĩa (7 chỗ `canCancel`).

#### Phạm vi 2 — v0.4.2 → v0.4.3 (P3 #3–#12): cả 10 đã đóng; phương án #3 đúng hướng, còn 4 khe nhỏ

- **Phương án #3 (BR-013 dòng 96, §5.2 dòng 467, §12 B3 dòng 934).** Đọc dòng mở trước, rồi chèn. Ca đua `23505` ⇒ bỏ UoW, mở UoW `requiresNew` để cập nhật `LastSeenAtUtc`, không phát lại ETO.
  - Cùng khuôn với B1 (dòng 932).
  - Giữ bất biến "đổi trạng thái + outbox cùng transaction": cả hai cùng rollback, không có trạng thái nào đổi mà thiếu ETO, cũng không có ETO nào ra mà trạng thái không đổi.
  - Không mất `Discrepancy`: `23505` chỉ trả về sau khi giao dịch đối thủ đã commit, nên dòng mở đã có thật.
  - Không mất sự kiện: ở job, vận đơn được chọn lại ở nhịp sau. Ở B2, đã đo bằng đồ thị: `EfCoreIdempotencyStore` ghi bằng repository ambient với `autoSave` (`EfCoreIdempotencyStore.cs:44`, `:49`), nên bản ghi guard rollback cùng B2. Dòng sự kiện giữ `Received`, job nhặt lại xử lý tiếp; không có đường nào để guard đã `HoanThanh` trong khi B2 rollback.
  - Khe còn lại: #13 (B2 phục hồi khác job, và guard che `23505`), #14 (`23505` từ index `RunId` thì không có dòng mở), #15 ("hoặc lô nhỏ" / UoW phải `requiresNew`), #16 (TC-38 không phủ phần rollback trạng thái).
- **Tên 3 unique index:** `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` = 58 ký tự, `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId` = 50, `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open` = 49 (đếm bằng `${#s}`), đều ≤ 63. Cùng khuôn `UX_Shp…` với `ShippingHubConsts.cs:54-63`. Khối `IndexNames` đúng là `:51-96`. Bắt theo tên dùng được: `ShippingHubViPhamRangBuoc.LaTrungTheoTen` so `ConstraintName` theo `Ordinal` (`ShippingHubViPhamRangBuoc.cs:13-28`). Đã đo: với unique **index** (không phải constraint), PostgreSQL vẫn trả đúng tên index trong `CONSTRAINT NAME`.
- **Sơ đồ #12:** dòng 267 `API->>DB: «UoW mới requiresNew - đọc PayloadHash dòng gốc»`. Mermaid PASS.
- **Mốc dòng:** đều khớp code.
  - `ShipmentAppService.cs:217` = `Begin(requiresNew: true, isTransactional: true)`, `:247` = `InsertAsync(draft, autoSave: true)`, `:251` = `catch … LaTrungVanDonCuaDon`, `:255` = `Begin(requiresNew: true, isTransactional: false)`.
  - `ShippingHubDbContextModelCreatingExtensions.cs:118-121`: `Status`, chú thích, `StatusSource`, `PendingConfirmStatus`.
  - `Shipment.cs:34-37`: `Status`, `StatusSource`, `ConfirmedAtUtc`, `PendingConfirmStatus`.
  - `docs/implementation-plan.md:115`: hàng GĐ2 `SHP-001…004`.
  - `ShippingHubApplicationModule.cs:52-54`: `OnApplicationInitializationAsync` + `AddBackgroundWorkerAsync<ShipmentSubmitRetryWorker>` vô điều kiện.
- **TC sau sửa:**
  - TC-06 (dòng 1000) thêm các cột bằng chứng. Danh sách trắng ở §5.2 dòng 408–410 có 5 cột xử lý + 13 cột bất biến = 18, đúng bằng 18 cột (trừ `xmin`) của bảng dòng 388–405.
  - TC-38 (dòng 1032) thêm ca đua theo tên `…_Open`.
  - TC-40 (dòng 1034) thêm "log trước khi giành khoá", khớp §8.2 #7 dòng 803.
  - BR-005/BR-013/BR-010 vẫn được phủ; `check-feature-doc` 14/14.

#### Phạm vi 3 — `D-534` ở shp-002 §6.3: không mâu thuẫn, nhưng điều kiện vận hành chỉ nằm một chỗ (P3)

§6.3 dòng 683–684 tự khai hệ quả khi tắt cờ: B2 lỗi/E7/A4 kẹt `Received`, không đánh dấu `Unmatched`, không đối soát ⇒ `Delivered`/`Returned` dừng ở chờ xác nhận, NFR-005 không đạt. Vì vậy nó **không** mâu thuẫn với D5/A4/E7/NFR-005: cờ tắt thì các yêu cầu đó được tuyên bố là không áp dụng. BR-004 vẫn giữ (tắt cờ chỉ làm chậm, không mở đường tiền).

Tuy vậy, có hai chỗ hở:
- Điều kiện "phải bật cờ" chỉ nằm trong ghi chú §6.3. §1 (NFR-005 dòng 97, A4/E7), §14.3 DoD và §15.3 giả định không nhắc. Ngoài một dòng log `Warning` lúc khởi động, không có cơ chế nào báo khi webhook (sau P10) chạy mà cờ tắt (#17).
- Một cờ chung cho mọi worker nên muốn bật đối soát `SHP-002` là bật luôn job thử lại của `SHP-001`. Hệ quả: phơi nhiễm R6. shp-002 không nhắc điều kiện R6, trong khi `D-534` (4) và shp-001 §6.4 có (#18).

Cả hai xếp **P3**: làm theo tài liệu không sinh lỗi im lặng, và quyết định bật ở Production thuộc người (`D-534` (4)), có cổng release `hang-doi-xem-lai.md`. Cần ghi rõ ở §15.3 (giả định) + §14.3 (DoD) + NFR-005 ("khi `ShippingHub:Workers:Enabled = true`"), và chép điều kiện R6 vào §6.3.

#### Đồ thị và đo (vòng 3)

- `graph: codegraph_explore "ShipmentController route api/v1/shipping shipments Authorize ShippingHubPermissions"` → `ShipmentController.cs:21-24` (`[Route("api/v1/shipping")]`, `[Authorize]`), 11 action `:32-102`; `ShipmentAppService.cs:34-35` (`[Authorize]`, `[RemoteService(IsEnabled = false)]`); `ShippingHubPermissions` **không** có trong index (hằng ở `eCommerceConsts`).
- `graph: codegraph_explore "eCommerceConsts Permissions Shipping ShipmentsView ShipmentsCancel CarriersView RatesManage"` → `src/eCommerce.Domain.Shared/eCommerceConsts.cs:516-534` (8 hằng `eCommerce.Shipping.*`, chú thích "dùng chung `SHP-002`").
- `graph: codegraph_explore "IdempotencyGuard ThucThiAsync xuLy exception DangXuLy TraVeKetQuaCu XungDotPayload"` → `IdempotencyGuard.cs:82-167`: `xuLy` lỗi ⇒ `:161-162` `ThatBai` + `_store.CapNhatAsync`, rồi `:165` ném lại; `ThatBai` ⇒ cho thử lại `:124-126`.
- `graph: codegraph_explore "EfCoreIdempotencyStore ThemAsync CapNhatAsync TimAsync"` → `EfCoreIdempotencyStore.cs:40-50`: `InsertAsync`/`UpdateAsync` `autoSave: true` trên `IRepository` (UoW ambient).
- `graph: codegraph_explore "ShippingHubConsts IndexNames CheckNames ShippingHubApplicationModule OnApplicationInitializationAsync ShipmentSubmitRetryWorker LoyaltyApplicationModule LoyaltyWorkersOptions"` → `ShippingHubConsts.cs:51-96` (`IndexNames`), `:99-115` (`CheckNames`); `LoyaltyApplicationModule.cs:35` (`Configure<LoyaltyWorkersOptions>`), `:42-53` (nhánh `if (!Enabled) return;`).
- **D4 đo thật** (`ecommerce-postgres`, `psql -U ecommerce`, `BEGIN … ROLLBACK`, bảng tạm cùng 2 unique `NULLS NOT DISTINCT` của §5.2):
  - Chèn dòng `RunId = r1` **đã resolved**, rồi chèn dòng mở cùng `(TenantId, ShipmentId, Kind, r1)` ⇒ `ERROR: 23505 … "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId"`. Đây là bằng chứng cho #14.
  - Hai dòng mở cùng `(TenantId NULL, ShipmentId, Kind)`, khác `RunId` ⇒ `ERROR: 23505 … CONSTRAINT NAME: UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open`. Partial + `NULLS NOT DISTINCT` chạy được trên PG 17, và tên index được trả về, nên bắt theo tên dùng được.

#### Bảng "Đã kiểm" của vòng 3

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep `23505` (24 chỗ) + `requiresNew`; so B1 (dòng 932) ↔ BR-013 (96) ↔ §5.2 (467) ↔ B3 (934) ↔ TC-38 (1032). So danh sách trắng BR-005 (96) ↔ §5.2 (408–411) ↔ trigger (459). So §6.3 hệ quả khi tắt cờ ↔ D5/A4/E7/NFR-005/§8.2 #7/TC-40. Grep `/api/app/` | 0 mâu thuẫn trực tiếp. B3 nói áp cho B2 nhưng phần phục hồi viết theo job (#13). Điều kiện bật cờ chỉ ở §6.3 (#17) |
| D2 chéo tài liệu / code / D-xx | 5 truy vấn đồ thị (mục "Đồ thị và đo"). §6.2 ↔ `SHP-001` §6.2 ↔ `ShipmentController.cs`. §9 ↔ `eCommerceConsts.cs:516-534`. §6.3 ↔ `D-534` (1)–(6). Delta shp-001 ↔ `D-534`/`D-535`; `SHP-001-arch.md` grep | Route, tên permission, `canCancel` khớp. Lệch: nơi đặt hằng permission (#21); điều kiện R6 vắng ở shp-002 (#18); arch chưa sửa theo `D-534`/`D-535` (#23) |
| D3 cơ chế thực thi | BR-013 ca đua ⇒ partial unique + bắt theo tên (đo PG). Bất biến "trạng thái + outbox cùng transaction" ở B3 khi rollback. Cờ tắt ⇒ cái gì đỏ | Phần rollback trạng thái của B3 không có TC (#16). Cờ tắt khi chạy thật chỉ có một log `Warning` (#17). Cờ chưa có TC ở §14 (#20) |
| D4 SQL chạy được | Diff không thêm khối ```` ```sql ````. Đã chạy 2 lượt `psql` trong `BEGIN … ROLLBACK` (2 unique `ShpDiscrepancies`) | Đúng như tài liệu. Lộ ca `23505` theo `RunId` khi không có dòng mở (#14) |
| D5 test/probe/tệp có thật | Mọi mốc mới đã mở dòng: `ShipmentAppService.cs:217/:247/:251-259` ✓ · `ShippingHubDbContextModelCreatingExtensions.cs:118-121` ✓ · `Shipment.cs:34-37` ✓ · `implementation-plan.md:115` ✓ · `ShippingHubConsts.cs:51-96` ✓ · `ShippingHubApplicationModule.cs:52-54` ✓ · `LoyaltyApplicationModule.cs:35`, `:42-53` ✓ · `ShipmentSubmitRetryWorker.cs:19` ✓ · `ShippingHubLat2hTests.cs:793` (`[Fact]` của ca ở `:794`) ✓ · `ShippingHubSettingNames.cs:14`, `:26` ✓ · `ShippingHubOptionsSettingsDiTests.cs:47` ✓ · gauge `shipping_shipments_pending_submit` ở job `ShipmentSubmitRetryJob.cs:153` ✓ · `LoyaltyWorkersTests.BR023_*`: có 13 ca, 3 ca cờ là `BR023_Workers_*` (`:739`, `:786`, `:794`) | Tên "3 ca `BR023_*`" mơ hồ (#19, #22) |
| D6 nhãn tin cậy | Đoạn mới đều gắn ⬜ kế hoạch (`W21-2`/`W21-4`). Không có ✅ mới chưa đo | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: tên/SqlState khác ⇒ ném lại ✓ · #5 index idempotency: 3 tên đích danh ✓ · #6 tên khoá: không đổi · #11–#14 Mermaid PASS · mục đối chiếu dòng 1209–1210 thêm `D-534` + docreview P3, thân đã sửa đúng (đã kiểm ở D1) | 0 phát hiện ngoài các mục trên |

#### Delta SHP-001 v0.5.21 (vòng 3)

Phạm vi: `git diff adc42bc6 23a6d4a4` của `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (header, §6.4 ghi chú S7 + khối `jsonc` + ghi chú cờ, §15.1 Q30, §15.4 v0.5.21, mục đối chiếu `D-534 / D-535`). Lỗi ở đây tính vào P-count của vòng 3: #22, #23 (P3).

- **§6.4 S7 + khối cấu hình:** khớp `D-534` (1)–(4) (bind riêng `ShippingHubWorkersOptions`, section `ShippingHub:Workers`, mặc định C# `false`, chỉ Development `true`, log `Warning` khi tắt, một cờ cho mọi worker gồm `SHP-002`, cấp process, không giải R6). Khoá `"Workers"` đặt trong khối "chỉ minh hoạ mặc định Setting", nhưng có chú thích `D-534` + câu S7 "bind riêng", nên không gây nhầm.
- **`RateSyncPeriodSeconds`:** "⬜ đã khai, chưa có job đọc" ở khối + S7, khớp `D-535` (2). Mốc `ShippingHubSettingNames.cs:14`, `:26` ✓; ca `ShippingHubOptionsSettingsDiTests.cs:47` ✓.
- **Hệ quả khi tắt:** gauge `shipping_shipments_pending_submit` phát ở job (`ShipmentSubmitRetryJob.cs:153`) ✓, nên câu "không cập nhật" đúng. `ShipmentSubmitRetryWorker.cs:19` `RunOnStart = true` ✓; `ShippingHubLat2hTests.cs:793` ✓.
- **§15.1 Q30:** `Deferred (D-535)`, chọn (b), hai điều kiện mở lại đúng `D-535` (3), "Không chặn release" đúng (5). ✓
- **Mục đối chiếu:** dòng `D-534 / D-535` trỏ `ShippingHubApplicationModule.cs:52-54` ✓.
- **Còn (lúc đó):** #22 (tên ca mơ hồ), #23 (arch §3.7/§5.4 chưa sửa, chủ việc đổi không có quyết định). Nay cả hai đã đóng (bảng trạng thái ở trên).

#### Không kiểm được (vòng 3)

- Vòng G1 **không** đọc lại toàn văn shp-002/shp-001; ngoài phạm vi ORCH chỉ kiểm bằng grep có ghi ở bảng "Đã kiểm".
- Hành vi PostgreSQL với `COMMIT` trên giao dịch đã huỷ (trả `ROLLBACK` không lỗi) **chưa đo**: hook chỉ cho `BEGIN … ROLLBACK`. Kết luận ở #13 dựa trên đường `SaveChanges` của guard (`25P02`, đã đo ở vòng trước), không dựa trên `COMMIT`.
- `ShippingHubWorkersOptions`, worker đối soát/nhặt lại, 3 index mới: chưa có code (kế hoạch `W21-2`). TC-38/TC-40/TC-06 trên PostgreSQL thật là nơi chứng minh.
- Như các vòng trước: sự thật NCC (Q1/Q2) chưa xác minh.

### Vòng kiểm nhanh (14/12/2026, v0.4.2): `DOC-OK`, 0 P1 · 0 P2 · 10 P3. Kiểm lại trên v0.4.3: 10/10 đã đóng

| # | Trạng thái (v0.4.3) | Mức lúc đó | Vị trí lúc đó | Vấn đề lúc đó | Bằng chứng đóng (v0.4.3) |
|---|---|---|---|---|---|
| 3 | đã đóng | P3 | §5.2 dòng 465; BR-013 dòng 96 | `23505` ở `ShpDiscrepancies` rồi đọc/ghi tiếp trong UoW đã huỷ | BR-013 dòng 96, §5.2 dòng 467, §12 B3 dòng 934: đọc trước rồi chèn, `23505` ⇒ UoW `requiresNew`; TC-38 ca đua. Khe nhỏ còn lại tách thành #13–#16 |
| 4 | đã đóng | P3 | D10; §3.1; §3.2 #16 | Chu trình giao lại không phân biệt tiến/lùi | §3.1 ghi chú "Chu trình giao lại … chỉ dựa vào #14", D10 dòng 77 |
| 5 | đã đóng | P3 | §7.1 | Nợ `SAL-003` không nêu consumer | §7.1: nêu `ShipmentDeliveredEto`, `ShipmentReturnedEto`, `ShipmentStatusChangedEto` (`DeliveryFailed`/`Returning`) |
| 6 | đã đóng | P3 | §8.2 #7; TC-40 | Cảnh báo Redis chết nằm sau bước giành khoá | §8.2 #7 dòng 803 "đếm + log chạy trước bước giành khoá"; TC-40 dòng 1034 |
| 7 | đã đóng | P3 | BR-005; §5.2 | Ba danh sách cột bất biến khác nhau | §5.2 dòng 408–411: danh sách trắng 5 cột, 13 cột bất biến = đủ 18 cột của bảng; TC-06 dòng 1000 |
| 8 | đã đóng | P3 | Header | `implementation-plan.md:113` | Header dòng 13 `:115` (đã mở: hàng GĐ2) |
| 9 | đã đóng | P3 | §12 B1 | `:217` ghi là INSERT | Dòng 932: `:217` (mở UoW) + `:247` (INSERT) |
| 10 | đã đóng | P3 | §11 | `:119-121` thiếu `Status`, `ConfirmedAtUtc` | Dòng 894: `:118-121` + `Shipment.cs:34-37` |
| 11 | đã đóng | P3 | §12 B1; §5.2 | Index chưa có tên mà B1 bắt theo tên | §5.2 dòng 459, 466, 467: 3 tên `UX_…` (58/50/49 ký tự) + `ShippingHubConsts.IndexNames`; B1 dòng 932 dẫn tên |
| 12 | đã đóng | P3 | §4 sơ đồ | Nhánh `23505` không thể hiện UoW mới | Dòng 267; Mermaid PASS |

Nội dung gốc của vòng kiểm nhanh (giữ nguyên, trừ phần đổi nhãn kết luận và đổi bảng phát hiện thành bảng trạng thái ở trên):

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (v0.4.2, 14/12/2026; 1201 dòng) |
| Ngày · vòng | 14/12/2026 · **vòng kiểm nhanh** sau vòng 2 (vòng 2 ngày 20/11/2026 trên v0.3: `DOC-OK`, 0 P1 · 2 P2 · 6 P3) |
| Kết luận vòng | `DOC-OK` |
| Đã đọc | Phạm vi kiểm nhanh theo ORCH, không đọc lại toàn văn. Đã đọc: toàn bộ `git diff` của tệp (16 dòng thêm, 13 dòng xoá: header dòng 17, §1 dòng 93–95, §8.2 #1 dòng 790, §11 dòng 887, §12 dòng 900/917/925, §14 dòng 989–990/1028/1097/1102, §15.4 dòng 1181, mục đối chiếu dòng 1201). Đọc thêm: dòng 246–285 (sơ đồ tuần tự), 874–889 (§11), 1090–1109 (§14.2–§14.3). Grep cả tệp theo `23505`, `requiresNew`, `25P02`, `backfill`, `Pull`, `TC-41`, `40/41 test`, `ON CONFLICT`, `UX_Shp`; đọc từng dòng trúng |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0, KẾT QUẢ: ĐẠT (16/16 heading, 14/14 BR có test, mục đối chiếu ở dòng 1185, 6 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → exit 0, 4 khối của tệp PASS · đếm hàng `\| **TC-NN** \|` ở §14: **41** mã, 0 trùng |

Kết quả vòng kiểm nhanh: **0 P1, 0 P2, 10 P3**. Hai P2 của vòng 2 (#1, #2) **đã đóng** và đã đo trên PostgreSQL thật.

- **#1 (backfill `StatusSource = Pull` trái CHECK BR-004): đã đóng.** §11 dòng 887 chọn phương án (b), bỏ hẳn backfill. `Shipment.Status`/`StatusSource` là `private set` (`Shipment.cs:34-35`); chỉ 5 chỗ gán trạng thái, mọi chỗ gán `Command`; bảng cạnh 6 cạnh (`ShipmentStateMachine.cs:17-25`); grep `ExecuteUpdate|ExecuteSqlRaw|ExecuteSqlInterpolated` trong `modules/ShippingHub` = 0. Có TC-41.
- **#2 (`23505` ⇒ `25P02` trong cùng giao dịch): đã đóng.** Cơ chế nhất quán ở §1 bước 4, A1/E8, §8.2 #1, §12 bảng lỗi, §12 B1. Khuôn `ShipmentAppService.cs:217/:247/:251/:255` có thật.
- **Đo thật (D4)** trên `ecommerce-postgres` trong `BEGIN … ROLLBACK`: `INSERT` trùng ⇒ `23505`, lệnh kế ⇒ `25P02`; `CK_ShpShipments_BR004` = `CHECK ((("Status" <> ALL (ARRAY[7, 8])) OR (("ConfirmedAtUtc" IS NOT NULL) AND ("StatusSource" = 1))))`; ca `UPDATE … Status = 7, StatusSource = 3` ⇒ `23514 CK_ShpShipments_BR004`.
- **Đồ thị (vòng kiểm nhanh):** `graph: codegraph_explore "ShipmentAppService ShippingHubViPhamRangBuoc LaTrungTheoTen ShipmentStateMachine"` → `ShipmentAppService.cs:212-265`; `graph: codegraph_explore "ShippingHubViPhamRangBuoc LaTrungTheoTen LaTrungVanDonCuaDon ShipmentStateMachine Edges Shipment ApplyCreateSucceeded ApplyCancel StatusSource"` → `ShippingHubViPhamRangBuoc.cs:13-28`, `ShipmentStateMachine.cs:17-25`, `Shipment.cs:121/165/185/207/240`; `graph: codegraph_explore "ShipmentStatusSource ShipmentStatus ShipmentEnums ShippingHubConsts CK_ShpShipments_BR004 …"` → `ShipmentEnums.cs:33-40`, `ShippingHubConsts.cs:108`, `ShippingHubDbContextModelCreatingExtensions.cs:118-121`.

Bảng "Đã kiểm" của vòng kiểm nhanh:

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep `23505`, `requiresNew`, `25P02`, `backfill`/`Pull`, `ON CONFLICT`; so cơ chế đọc hash ở mọi chỗ; so luật B1 với `ShpDiscrepancies` | 0 mâu thuẫn mới; #12, #3 |
| D2 chéo tài liệu / code / D-xx | 3 truy vấn đồ thị + `Read` `ShippingHubDbContextModelCreatingExtensions.cs:160-219`; `D-515` không trái | #9, #10 |
| D3 cơ chế thực thi | CHECK `23514` + TC-41; B1 "nhận theo tên" cần tên index | #11 |
| D4 SQL chạy được | 3 lượt `psql` trong `BEGIN … ROLLBACK` | 0 phát hiện |
| D5 test/probe/tệp có thật | Mở từng mốc mới | #9, #10 |
| D6 nhãn tin cậy | Không thêm ✅ | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Mermaid PASS; mục đối chiếu có dòng "docreview vòng 2" | 0 phát hiện |

### Vòng 2 (20/11/2026, v0.3): `DOC-OK`, 0 P1 · 2 P2 · 6 P3. Kiểm lại trên v0.4.2 (vòng kiểm nhanh) và v0.4.3 (vòng 3)

| # vòng 2 | Trạng thái | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 1 | đã đóng | P2 | §11: không backfill. Code: `ShipmentStateMachine.cs:17-25`, `Shipment.cs:34-35` `private set`, 5 chỗ gán `Command`. TC-41. Đo: ca `UPDATE` 7/3 ⇒ `23514 CK_ShpShipments_BR004` |
| 2 | đã đóng | P2 | INSERT trong UoW `requiresNew` transactional, đọc hash ở UoW `requiresNew` non-tx. TC-02/TC-03 có "0 lỗi `25P02`/`500`". Đo: `23505` ⇒ lệnh sau `25P02` |
| 3 | đã đóng (v0.4.3) | P3 | Xem vòng kiểm nhanh #3 |
| 4 | đã đóng (v0.4.3) | P3 | Xem vòng kiểm nhanh #4 |
| 5 | đã đóng (v0.4.3) | P3 | Xem vòng kiểm nhanh #5 |
| 6 | đã đóng (v0.4.3) | P3 | Xem vòng kiểm nhanh #6 |
| 7 | đã đóng (v0.4.3) | P3 | Xem vòng kiểm nhanh #7 |
| 8 | đã đóng (v0.4.3) | P3 | Xem vòng kiểm nhanh #8 |

### Vòng 1 (20/11/2026, v0.2): `DOC-CHANGES`, 1 P1 · 11 P2 · 17 P3. Đã kiểm ở vòng 2: 29/29 đã đóng

| # vòng 1 | Trạng thái | Mức lúc đó | Bằng chứng đóng (v0.3) |
|---|---|---|---|
| 1 | đã đóng | P1 | §3.2 #16 + bảng đến-được (dòng 202–214) · TC-30, TC-33…TC-36 · `D-119` |
| 2 | đã đóng | P2 | Hậu điều kiện dòng 92, A1, §3.3 bỏ cạnh `Received → Duplicate`, `Duplicate = 2` giữ chỗ |
| 3 | đã đóng | P2 | B1 so `PayloadHash` khi `23505` (TC-03). Cách đọc trong giao dịch: vòng 2 #2, nay đã đóng |
| 4 | đã đóng | P2 | E7 giữ `Received` + `AttemptCount++`, TC-12 |
| 5 | đã đóng | P2 | §7.1: một event duy nhất · TC-37 |
| 6 | đã đóng | P2 | `Money.Equals`; `ToMinorUnits` chỉ còn ở câu phủ định/lịch sử |
| 7 | đã đóng | P2 | `ShipmentDiscrepancyFoundEto` ở bảng ETO |
| 8 | đã đóng | P2 | Partial unique + `LastSeenAtUtc` + BR-013 + TC-38 |
| 9 | đã đóng | P2 | "thất bại liên tiếp", TC-39 |
| 10 | đã đóng | P2 | Trigger append-only, TC-06 |
| 11 | đã đóng | P2 | Q9 `Đã chốt — D-114` |
| 12 | đã đóng | P2 | Redis chết: "nhận và ghi vết, B2 dừng" + TC-40 |
| 13 | đã đóng | P3 | "nội bộ, đã ACK `200`" |
| 14 | đã đóng | P3 | Mốc dòng đã sửa |
| 15 | đã đóng | P3 | `:295` 🟠 vừa |
| 16 | đã đóng | P3 | §5.1: 4 sơ đồ |
| 17 | đã đóng | P3 | Dòng 415 khớp 459 |
| 18 | đã đóng | P3 | NFR-009 = §13 |
| 19 | đã đóng | P3 | NFR-011/012 ở §1 |
| 20 | đã đóng | P3 | Tên TC-09/TC-08 |
| 21 | đã đóng | P3 | `403`/`404` |
| 22 | đã đóng | P3 | TC-04, TC-09 |
| 23 | đã đóng | P3 | BR-002 lý do bỏ guard cho sửa tay |
| 24 | đã đóng | P3 | CHECK có `StatusSource = 1`; hệ quả backfill: vòng 2 #1, nay đã đóng |
| 25 | đã đóng | P3 | D2 dòng 69 |
| 26 | đã đóng | P3 | Mục đối chiếu (`D-116`) |
| 27 | đã đóng | P3 | `0208` chỉ cho `OverrideStatusAsync` |
| 28 | đã đóng | P3 | §5.1: 4 sơ đồ |
| 29 | đã đóng | P3 | `IdempotencyKey.Cua(scope, value)` |

## Vòng 6 — kiểm nhanh S25 + v0.4.9–0.4.12 + arch vòng 5 (N254)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | SRS `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` **v0.4.12** (1335 dòng) + `docs/features/shipping/SHP-002-arch.md` **vòng 5** (573 dòng), cả hai tại `HEAD` `a9ae4888`. Delta từ vòng 5: `git diff --stat a86ea0db HEAD` ⇒ SRS 175 dòng đổi, arch 113 dòng đổi |
| Ngày · vòng | 14/12/2026 · **vòng 6** — kiểm nhanh SRS-delta **S25** (`D-542` (4)(b)/(e)) + v0.4.9–v0.4.12 (`D-545`, `D-546`) + arch vòng 4–5, trước `be` code `W21-2e`. Vòng trước (vòng 5, v0.4.7): `DOC-OK`, 0 P1 · 0 P2 · 2 P3 (#31, #32) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | SRS dòng **1–1335 (toàn văn)**; arch dòng **1–573 (toàn văn)**; `docs/nhanh/decisions.md` dòng 570 (`D-542`, nguyên văn mục (4)(b)/(e)), 571–574 (`D-543`…`D-546`); code qua 5 truy vấn đồ thị + `Read`/`Grep` (mục "Đồ thị và đo (vòng 6)") |
| Máy | `check-feature-doc.ps1 -WP14` (shp-002) → exit 0, **KẾT QUẢ: ĐẠT** (16/16 heading, 14/14 BR có test, mục đối chiếu dòng 1297, 6 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** · `kiem-link-tai-lieu.ps1` → **PASS - 0 tham chiếu chết** · delta `a86ea0db..HEAD` thêm **0** khối ```` ```sql ```` |

Kết quả vòng 6: **0 P1 · 1 P2 · 9 P3** (#33–#42). Hai P3 của vòng 5 (#31, #32) **đã đóng**.

### 1. Trả lời ba câu hỏi của ORCH

**(a) S25 có tự mâu thuẫn hoặc lệch chéo SRS ↔ arch ↔ code ↔ `D-xx` không?** Không có mâu thuẫn ở phần lõi. Ba nguồn khớp nhau và khớp `D-542` (4)(b) "kiểm **trước** bước 2 (trước khoá, trước guard): 0 bản ghi guard, 0 gọi adapter với mã `null`, 0 tăng `ReconcileAttemptCount` … không được trả `Unchanged` im lặng". Cụ thể:

| Điểm | SRS | Arch | Code as-built `W21-2d` |
|---|---|---|---|
| Tập đủ điều kiện | §6.1 :584 `IsActive(Status)` ∧ có mã hãng | §5.3 bước 1b :371 | `ShipmentDeliveryStateMachine.IsReconcileEligible` (`:77-78`) = `IsActive(status) && !IsNullOrWhiteSpace(code)`; `Shipment.CoTheDoiSoat()` (`Shipment.cs:387`) gọi lại hàm này |
| "Trùng tập lọc của job" | §6.1 :584 | §5.3 :371 | `ShipmentReconcileJob.cs:180-186` lọc `ActiveStatuses` + mã khác `null`/`""`. Khác chữ với `IsNullOrWhiteSpace`, nhưng cùng tập: `ShippingHubGuard.Required` (`ShippingHubGuard.cs:17`) từ chối mã toàn khoảng trắng ở `ApplyCreateSucceeded` (`Shipment.cs:179`) |
| Kết quả | `NotEligible = 6`, `RunId = null`, 0 khoá, 0 bản ghi guard, 0 gọi hãng, đếm giữ (:584, :593-595) | 1b + hàng bảng outcome :381 | `ShipmentEnums.cs:77` `NotEligible = 6`; DTO `ShipmentReconcileDtos.cs:13`, `:18`; reconciler `:116-123` trả `RunId: null`, 0 gọi reader |
| Thứ tự ưu tiên | — | :377 `NotEligible` → `Busy`/`NotSupported` → … | `ShipmentEnums.cs:54` cùng thứ tự |

Có một lệch đã biết: hàng `NotEligible` của arch nói "job không gặp" và "0 gọi hãng", nhưng code còn hai đường `NotEligible` dùng chung cho job và đường tay (#33). Có thêm một lệch nhỏ cùng loại ở nhánh thất bại (#41).

**(b) Thứ tự "1b trước khoá `shipment-create` và guard" có cơ chế thực thi rõ không?** Có, nhưng chỉ vế "trước guard" là đo được:
- **Trước guard.** TC-53 (f)/(g) :1102 đòi "**0** bản ghi guard". Arch §7 :447 có negative control "bỏ bước 1b ⇒ đỏ". Nếu thiếu 1b, `TriggerReconcileAsync` vào guard ⇒ `xuLy` = `ReconcileAsync` ⇒ reconciler trả `NotEligible` ở `:116-123` ⇒ guard ghi `HoanThanh`. Bản ghi guard đó làm ca (f) đỏ.
- **Trước khoá.** Không quan sát được, và cũng vô hại. Khoá chỉ xin khi `Status = Created`. `Created` luôn có mã hãng (`Shipment.cs:179` `Required`). Vì vậy không ca `NotEligible` nào đi tới bước xin khoá, dù 1b nằm trước hay sau khoá.
- **Tín hiệu đỏ.** Tín hiệu đỏ **duy nhất** của negative control là bản ghi guard (và `IsReplay = true` ở lần bấm thứ hai cùng phút). Vế "reader bị gọi" trong arch không bao giờ xảy ra, vì reconciler đã tự kiểm vị từ ở `:116-123` (#35).

**(c) TC-53 (f)(g) và ca S25 có đủ cho `be`/`qa` làm `W21-2e` mà không phải đoán không?** Đủ về hành vi: SRS §6.1 :584, arch 1b :371 và TC-53 (f)(g) cùng liệt kê đầu ra. Còn hai chỗ dễ làm `qa` bỏ sót ca quyết định:
- SRS §14.1 ghi TC-53 (f)(g) **đã phủ** ở `W21-2d`, bằng ca mức reconciler không có guard (#34, P2).
- Negative control kỳ vọng tín hiệu "reader bị gọi", tín hiệu này không thể đỏ (#35).

Sửa hai chỗ này thì không còn chỗ phải đoán. Nên thêm vào TC-53 (f) các kỳ vọng `IsReplay = false`, `FailureCode = null` và `Status`/`PendingConfirmStatus` = hiện có. SRS §6.1 :584 và arch 1b đã nêu các kỳ vọng này; chúng không phải phát hiện riêng.

### 2. Delta v0.4.9–v0.4.12 và arch vòng 4–5: khớp `D-545`/`D-546` và code

- **`D-546` (1)–(6)** (`decisions.md:574`) ↔ SRS:
  - §3.2 #4 :191 và §12 :962: cờ `Reason` chỉ nằm trong bộ nhớ; thiếu `Reason` ⇒ `0205` `MissingCarrierReason`, dòng sổ `Rejected`, 0 lệch, outcome `Unchanged`.
  - §5.2 :438: `StuckInTransit` (chạm trần **hoặc** job quá hạn, `ActualStatus` `NULL`). :401: JSON tối thiểu có `hasCarrierReason`.
  - §12 :970: `WebhookOnly` theo trạng thái đã ánh xạ ≠ trạng thái chờ, kể cả khi đích bị `0205`. :971: `webhook_missing` tính cho `Delivered`/`Returned`, ≤ 1 lần mỗi vận đơn.
  - Arch §3.4 :245 và §5.3 :384-389 nói cùng nội dung.
  - Code khớp: `ShipmentReconciler.cs:324`, `:335-338`, `:359-367`, `:374-381`, `:392`, `:421-426`, `:437-440`; `ShipmentReconcileJob.cs:286-288`, `:311-340`.
- **`D-545`** Q12/Q13 ↔ SRS §15.1 :1245-1246, §5.2 :473 (3 CHECK ✅), §7.1 :735 (`ActualCurrency` ✅) ↔ arch §4.2. Khớp.
- **§6.3** :690 (Setting ✅, trần 200 dòng là hằng) và :707 (cờ worker ✅) ↔ `ShippingHubApplicationModule.cs:58`, `:80-82`; `ShippingHubWorkersOptions.cs:10-12`; `ShipmentEventRetryJob.cs:33` `MaxMoiNhip = 200`. Khớp.
- **§13** :1012-1018 (7/7 metric có điểm phát) ↔ `ShipmentReconciler.cs:134`, `:240`, `:421-426`; `ShipmentReconcileJob.cs:143-152`. Khớp.

### Đồ thị và đo (vòng 6)

- `graph: codegraph_explore "ShipmentReconciler ReconcileAsync ShipmentDeliveryStateMachine IsReconcileEligible IsActive ActiveStatuses NotEligible"` → luồng `ReconcileAsync` (`ShipmentReconciler.cs:109`) → `IsReconcileEligible` (`ShipmentDeliveryStateMachine.cs:77`) → `IsActive` (`:71`). `:116-123` trả `NotEligible`, `runId: null` **trước** `TryGetStatusReader` (`:128`). `Active` `:45-49`, `ActiveStatuses` `:55`.
- `graph: codegraph_explore "modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:166-330 ApplyAsync ApplyInUnitOfWorkAsync ReadSnapshotAsync"` → hai kết quả:
  - `:305-315`: đọc lại trong UoW sau khi **đã gọi hãng**; `!CoTheDoiSoat()` ⇒ `NotEligible`, `runId: null`.
  - `:211-230` (`RecordFailureAsync`): `!CoTheDoiSoat()` ⇒ **không** `RecordReconcileFailure`, nhưng vẫn trả `CarrierFailed` (`:254`) và phát `OnReconcileFailed` (`:240`).
- `graph: codegraph_explore "ShipmentReconcileJob XuLyLoAsync ChonAsync LaQuaHan Shipment.CoTheDoiSoat ShipmentDeliveryStateMachine.ActiveStatuses"` → `LietKeNhomAsync` `:164-169` và `ChonAsync` `:180-186` lọc `ActiveStatuses` + mã khác `null`/`""`. `XuLyLoAsync` `:283-288` gọi `ReconcileAsync`, rồi chỉ ghi `StuckInTransit` khi outcome là `Unchanged` ∧ `!IsReplay`. Outcome `NotEligible` không có nhánh riêng: đếm vào `DaXuLy` (`:284`).
- `graph: codegraph_explore "Shipment.CoTheDoiSoat RecordReconcileSuccess RecordReconcileFailure ShipmentReconcileOutcome ReconcileResultDto ShipmentReconcileDtos.cs"` → `Shipment.cs:387` `CoTheDoiSoat() => IsReconcileEligible(Status, ProviderTrackingCode)`; `ShipmentReconcileDtos.cs:7-26` (7 trường; chú thích `:13`, `:18` có `NotEligible`).
- `graph: codegraph_explore "ShippingHubGuard Required Optional"` → `ShippingHubGuard.cs:17` `IsNullOrWhiteSpace` ⇒ ném. Vì vậy không thể có mã hãng toàn khoảng trắng.
- `Read` `ShipmentEnums.cs:50-78`: `NotEligible = 6` (`:77`). XML doc `:76` ghi "kiểm TRƯỚC khoá/guard, 0 gọi hãng".
- `Grep`:
  - `ShipmentReconciler.cs:335-338` (`Bam`, masker, `sourceIp: null`).
  - Mã nguồn: `ShippingHubApplicationModule.cs:58`, `:80-82`; `ShippingHubWorkersOptions.cs:10`, `:12`; `ShipmentEventRetryJob.cs:33`.
  - Ca test: `ShippingHubW212dHostTests.cs:838-857` (ca `S25_NotEligible_…`: `InlineData` Draft/SubmitFailed/Delivered; kiểm `doc.DaGoi` rỗng, `RunId` null, đếm 0, metric 0, 0 dòng đối soát — **không** có guard/khoá). Cùng tệp `:466`, `:488` (TC-30 "chạy lại ⇒ `NotEligible`" gọi reconciler trực tiếp). `ShippingHubW212dDomainTests.cs:134` (reflection 0…6), `:178`, `:185` (`IsReconcileEligible_S25__…`).
- `decisions.md:570` `D-542` (4)(b)/(e): nguyên văn đã trích ở mục 1 (a).
- D4: delta không có khối SQL ⇒ không chạy `psql`.

### Đã kiểm (vòng 6)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Ràng buộc cấm "0 gọi hãng / 0 bản ghi guard" của `NotEligible` (§6.1 :584) so với TC-30 :1079 ("chạy lại ⇒ `NotEligible`" mức reconciler), TC-53 :1102, ghi chú phủ :1121/:1123, §10 :919, changelog :1291. So §11 :938/:945 với §5.2 :337/:410/:479; §14.2 :1191-1193 với ghi chú phủ :1104 | Lõi S25 không mâu thuẫn. Ghi chú phủ trái định nghĩa TC-53 (f)(g) (#34). §11, §14.2 lỗi thời so với §5.2 (#39, #40) |
| D2 chéo tài liệu / code / D-xx | 5 truy vấn đồ thị + `Read`/`Grep` (mục trên). SRS ↔ arch ↔ `D-542` (4)(b)(e), `D-545`, `D-546` ↔ code | Khớp ở lõi. Lệch: `NotEligible` "job không gặp" (#33); nhánh thất bại giữa chừng (#41); 1b chưa trỏ hàm as-built (#36); nhãn phiên bản arch (#37, #38) |
| D3 cơ chế thực thi | "1b trước guard" ⇒ TC-53 (f) "0 bản ghi guard" + negative control arch §7 :447. "1b trước khoá" ⇒ chỉ có nghĩa với `Created`, mà `Created` luôn có mã (`Shipment.cs:179`). "Một vị từ" ⇒ `IsReconcileEligible` + LINQ job cùng tập (`ShippingHubGuard.cs:17`) | Có cơ chế. Tín hiệu đỏ của negative control chỉ là bản ghi guard; vế "reader bị gọi" không thể đỏ (#35) |
| D4 SQL chạy được | `git diff a86ea0db HEAD -- <2 tệp> \| grep -c '^+```sql'` = 0 | Không có khối mới, không chạy |
| D5 test/probe/tệp có thật | `S25_NotEligible_…` (`ShippingHubW212dHostTests.cs:842`) ✓ · `IsReconcileEligible_S25__…` (`ShippingHubW212dDomainTests.cs:178`, `:185`) ✓ · `TC30_BR005_PickedUp_…NotEligible…` (`:466`) ✓ · `ShipmentEnums.cs:56-78` ✓ · `ShipmentReconcileDtos.cs:7-26` ✓ · `ShipmentReconciler.cs:221-225`, `:324`, `:335`, `:337`, `:338`, `:420-427` ✓ · `ShipmentReconcileJob.cs:143-152`, `:199-213`, `:286-288`, `:311-340` ✓ · `ShippingHubApplicationModule.cs:56-60`, `:80-82` ✓ · `ShipmentEventRetryJob.cs:33` ✓ | 0 tên ma. Mốc dòng arch 1b `ShipmentDeliveryStateMachine.cs:62-65` là ảnh vòng 4 (#36) |
| D6 nhãn tin cậy | Mọi ✅ của v0.4.11/v0.4.12 có commit (`8bbc6b71`, `938239a0`) + tên ca. Đối chiếu từng dòng ghi chú phủ §14.1 :1106-1121 với phạm vi ca thật | Dòng TC-53 (f)(g) ghi "đã phủ" nhưng ca thật không chạm guard/khoá (#34) |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: `NotEligible` + log `Information` (không im lặng, khác `Unchanged` — `D-542`) ✓ · #4/#5: S25 không thêm cửa vào ✓ · #6 tên khoá: không đổi ✓ · #11–#14 Mermaid 215/0 ✓ · mục đối chiếu :1297-1320 có dòng `D-546` :1320 và `D-543`/`D-544`/`D-545` :1319 | Không có dòng cho `D-542` (4)(b)/S25 (#42) |

### Phát hiện (vòng 6)

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 33 | P3 | arch §5.3 bảng outcome dòng 381 (kèm XML doc `ShipmentEnums.cs:76`) | Hàng `NotEligible` ghi "đường tay … 0 khoá, 0 bản ghi guard, 0 gọi hãng …; job không gặp (đã lọc bằng cùng vị từ)". Code còn hai đường `NotEligible`, dùng chung cho job và đường tay: (i) `ShipmentReconciler.cs:116-123`, khi vận đơn bị webhook đưa về hấp thụ giữa `ChonAsync` và snapshot; (ii) `:305-315`, xảy ra **sau** khi đã gọi hãng (đã tốn quota). Ở đường tay, nhánh (ii) chạy **trong** `xuLy` nên guard có bản ghi `HoanThanh`. Vì vậy "0 gọi hãng / 0 bản ghi guard" sai cho nhánh này. SRS TC-30 :1079 ("chạy lại ⇒ `NotEligible`") cũng cho thấy reconciler trả `NotEligible` | Thêm ghi chú vào hàng: "`NotEligible` muộn — vận đơn hấp thụ giữa chừng (`ShipmentReconciler.cs:116-123`, `:305-315`): chung job + tay; (ii) đã gọi hãng; đường tay có bản ghi guard, bấm lại cùng phút ⇒ `IsReplay = true`; job đếm vào `DaXuLy`". Bỏ "job không gặp". Giao `be` sửa XML doc `ShipmentEnums.cs:76`: "kiểm TRƯỚC khoá/guard, 0 gọi hãng" chỉ đúng với bước 1b |
| 34 | P2 | SRS §14.1 ghi chú phủ dòng 1121 và dòng "Chưa phủ" 1123 | Bảng phủ as-built ghi TC-53 (f)(g) "(vị từ dùng chung với job)" đã phủ bằng `S25_NotEligible_…` + `IsReconcileEligible_S25__…`. Dòng "Chưa phủ" chỉ nêu TC-53 (b)(c)(d). Nhưng TC-53 (f)(g) :1102 có Input = `TriggerReconcileAsync` (⬜ `W21-2e`) và Expected "**0** bản ghi guard". Ca `S25_NotEligible_…` (`ShippingHubW212dHostTests.cs:838-857`) gọi thẳng reconciler, không có guard/khoá, và thiếu `Returned`/`Cancelled`/`Submitting`. **Đường tới lỗi:** `qa` `W21-2e` đọc §14.1, thấy (f)(g) đã phủ nên không viết ca mức app service. `be` đặt 1b sau guard hoặc bỏ 1b; reconciler vẫn trả `NotEligible` (`:116-123`) nên mọi ca xanh. Trong khi đó guard ghi bản ghi cho `NotEligible` và lần bấm thứ hai cùng phút trả `IsReplay = true` — trái §6.1 :584 và `D-542` (4)(b) "trước guard", mà không gì đỏ. Arch §7 :447 xếp đúng ca S25 vào `W21-2e` ⇒ hai tài liệu lệch nhau | Sửa :1121 thành "TC-53 (f)(g) — **phần vị từ** (mức reconciler/Domain): `S25_NotEligible_…` · `IsReconcileEligible_S25__…`; **phần `TriggerReconcileAsync`** (0 bản ghi guard, 1b trước guard, negative control bỏ 1b) ⇒ `W21-2e`". Thêm "TC-53 (f)(g) mức app service" vào dòng "Chưa phủ" :1123 |
| 35 | P3 | arch §7 hàng `W21-2e` dòng 447 (negative control S25) | Negative control "bỏ bước 1b ⇒ ca S25 đỏ (reader bị gọi / có bản ghi guard)": vế "reader bị gọi" không bao giờ xảy ra, vì reconciler tự kiểm vị từ trước reader (`ShipmentReconciler.cs:116-123`). Với các trạng thái của (f)(g) (không phải `Created`), bước khoá cũng không chạy dù 1b ở đâu. Nếu `qa` chỉ kiểm reader ⇒ negative control xanh giả | Ghi rõ: "tín hiệu đỏ = số bản ghi guard `shipping:reconcile-manual:*` khác 0 (và lần bấm thứ hai cùng phút `IsReplay = true`). 'Reader 0 lần gọi' là điều kiện cần nhưng **không** đổi màu khi bỏ 1b (reconciler phòng thủ)" |
| 36 | P3 | arch §5.3 bước 1b dòng 371 | 1b vẫn mang nhãn ⬜, còn viết "`be` lộ tập `Active` … (tên do `be` chọn)", và dẫn mốc `ShipmentDeliveryStateMachine.cs:41-49`, `:62-65` (ảnh vòng 4). As-built `W21-2d` đã có `ActiveStatuses` (`:55`), `IsReconcileEligible` (`:77-78`) và `Shipment.CoTheDoiSoat()` (`Shipment.cs:387`). 1b không nêu hàm mà `W21-2e` phải gọi ⇒ `be` có thể viết lại `!IsActive(..) ∨ mã rỗng` lần thứ ba, trái câu "một vị từ, hai bên dùng" | Ghi trong 1b: "điều kiện = `!ShipmentDeliveryStateMachine.IsReconcileEligible(Status, ProviderTrackingCode)` (as-built `:77-78`, `W21-2d`) — không viết lại biểu thức". Cập nhật mốc dòng; bỏ câu "`be` lộ tập `Active`" (đã làm) |
| 37 | P3 | arch header dòng 3, 7, 9 | Dòng 3 ghi "**Vòng 3 (hiện hành)** — gắn SRS **v0.4.7**", dòng 7 ghi "bản **v0.4.7**", dòng 9 ghi docreview SRS "vòng G1". Trong khi đó dòng 6 nói vòng 5 khớp SRS v0.4.12. `D-542` (1) gắn tạm duyệt theo bản tài liệu ⇒ nhãn bản sai làm khó tra hiệu lực tạm duyệt | Dòng 3: "Vòng 5 (hiện hành) — gắn SRS v0.4.12" (vòng 3 thành lịch sử). Dòng 7: "bản v0.4.12". Dòng 9: trỏ docreview vòng 6 |
| 38 | P3 | arch §9.1 dòng 531 | Tiêu đề bảng "Vòng 4 — SRS-delta (⬜ chờ `ba` áp, rồi DOCREV kiểm nhanh …)". Nhưng S25 đã áp ở SRS v0.4.10 (changelog :1291; §6.1 :584; TC-53 :1102; §10 :919) | Đổi thành "đã áp ở `shp-002` v0.4.10; DOCREV kiểm nhanh vòng 6 (`SHP-002-docreview.md`)"; giữ bảng làm vết như S1–S24 |
| 39 | P3 | SRS §11 dòng 938 (có từ trước delta) | Dòng "Migration" ghi "(kế hoạch GĐ3; **chưa có trong code**) … trigger append-only `BEFORE UPDATE`/`BEFORE DELETE`". Trái §5.2 :337 (migration `20261214041701` đã có từ `W21-2b`) và :410/:464 (S24: một trigger `UPDATE OR DELETE` ROW + một trigger `TRUNCATE` STATEMENT). Ai viết lại trigger theo §11 sẽ bỏ sót `TRUNCATE` | Ghi tên migration as-built và "hai trigger, một hàm — §5.2 (S24, `D-541` #10)"; bỏ "chưa có trong code" |
| 40 | P3 | SRS §11 dòng 945; §14.2 dòng 1191-1193 (có từ trước delta) | "Máy dev **không có** Docker/PostgreSQL ⇒ … **chưa từng chạy thật**" và "Integration … **chưa chạy được**". Trái §5.2 :479 (đã đo bằng Testcontainers, N249) và ghi chú phủ :1104 (integration 285 → 330 trên PostgreSQL 17 + Redis 7 thật) | Đổi hai đoạn thành ghi chú lịch sử (ngày 19/11/2026) hoặc xoá, trỏ tới ghi chú phủ §14.1 :1104 |
| 41 | P3 | arch §5.3 hàng `CarrierFailed` dòng 384; SRS §12 dòng 972 | Hai nơi ghi "`ReconcileAttemptCount++`" cho mọi lần gọi hãng thất bại. Code `ShipmentReconciler.cs:216-227`: nếu vận đơn đã bị webhook đưa về hấp thụ trong lúc gọi hãng thì **không** đếm, nhưng vẫn trả `CarrierFailed` (`:254`) và vẫn phát `shipping_reconcile_failed_total` (`:240`). Nhánh thành công trong cùng tình huống lại trả `NotEligible` (`:305-315`) | Arch chọn một cách và ghi rõ: (a) thêm câu "vận đơn hết đủ điều kiện giữa chừng ⇒ không đếm, outcome vẫn `CarrierFailed`"; hoặc (b) ghi nợ `be` trả `NotEligible` cho thống nhất với nhánh thành công |
| 42 | P3 | SRS mục "Đối chiếu mô hình Nhanh" dòng 1297-1320 | Không có dòng cho `D-542` (4)(b), quyết định sinh ra S25 (outcome `NotEligible = 6`, tiền điều kiện `TriggerReconcileAsync`). Changelog v0.4.10 :1291 có nói, nhưng bảng đối chiếu thì không | Thêm dòng `D-542 (4)(b) / S25`: tài liệu cũ (§6.1 không có tiền điều kiện) → đã sửa (§6.1 :584, :595, TC-53 (f)(g), §10 :919) → code (`ShipmentEnums.cs:77`, `ShipmentDeliveryStateMachine.cs:77-78`; bước 1b ⬜ `W21-2e`) |

### Không kiểm được (vòng 6)

- `TriggerReconcileAsync` chưa có (⬜ `W21-2e`). Thứ tự 1b so với khoá/guard chỉ kiểm trên tài liệu và bằng đọc code của reconciler/job. Ca TC-53 (f)(g) mức app service là nơi chứng minh.
- Không chạy test. Tên ca xác nhận bằng đồ thị + `Grep`, số đo `W21-2d` lấy theo tài liệu (`938239a0`).
- Hook `guard-code-lookup` chặn `Read` tệp `ShippingHubW212dHostTests.cs` (2 lần, dù phiên đã có 5 truy vấn đồ thị). Đoạn `:832-864` đọc bằng `Grep -B/-A`.
- Phần vòng 6 **đọc toàn văn** cả SRS và arch, nhưng chỉ đối chiếu code cho S25 + delta v0.4.9–v0.4.12. Các mốc `file:dòng` cũ hơn chỉ kiểm bằng `kiem-link-tai-lieu.ps1`.
- Sự thật NCC (Q1/Q2) chưa xác minh, như các vòng trước.

### Vòng trước (vòng 5) — trạng thái trên v0.4.12

<!-- Cột 2 KHÔNG phải "Mức" (check-agent-artifact.ps1 đếm P1/P2 theo cột 2). -->

| # | Trạng thái (v0.4.12) | Mức lúc đó | Bằng chứng đóng |
|---|---|---|---|
| 31 | đã đóng | P3 | SRS §6.2 :652 cột HTTP của `0205`: "`409` — đường Web Admin (`OverrideStatusAsync` cạnh sai / `xmin` lệch, `TriggerReconcileAsync` `xmin` lệch; map ở Host — `D-539`) · *(luồng webhook/đối soát: vẫn trả `200`)*"; changelog v0.4.8 :1289 |
| 32 | đã đóng | P3 | SRS §5.2 :410 câu đầu viết theo hành vi ("`UPDATE` bị từ chối khi … ; `DELETE` và `TRUNCATE` bị từ chối mọi dòng"); số trigger chỉ nêu ở câu "Hai trigger, một hàm" |

## Vòng 7 — kiểm nhanh v0.4.13–0.4.15 + arch vòng 6 (N255)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | SRS `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` **v0.4.15** (1361 dòng) + `docs/features/shipping/SHP-002-arch.md` **vòng 6** (576 dòng), tại `HEAD` `7c078796`. `git diff --stat 938239a0..HEAD -- docs/features/shipping/` ⇒ SRS 128 dòng đổi, arch 63 dòng đổi (126 thêm, 65 xoá). Phần **mới** từ vòng 6 = commit `f4637bc2` (v0.4.13/v0.4.14 + arch vòng 6) và `d6b6d55a` (v0.4.15); hunk của `a9ae4888` (v0.4.12) đã kiểm ở vòng 6 |
| Ngày · vòng | 14/12/2026 · **vòng 7** — kiểm nhanh sau N255 (`W21-2e` integration 30 ca + NC-55…67). Vòng trước (vòng 6, v0.4.12): `DOC-OK`, 0 P1 · 1 P2 · 9 P3 (#33–#42) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | `git diff -U0 --word-diff=plain 938239a0..HEAD` cả hai tệp (mọi hunk). SRS dòng 17, 361, 578–610, 664, 867, 952, 959, 984–996, 1108–1141, 1312–1316, 1340–1361. Arch dòng 1–12, 268–272, 370–391, 448 (+ grep `Resolve` :141/:207/:269/:313/:444, `W21-2e` :463/:475). `decisions.md` dòng 575 (`D-547`), 576 (`D-548`, phần ①). `docs/tests/SHP-002-testplan.md` grep dòng 472–513 (NC-55…67), 528, 558, 567, 637. **Không** đọc lại toàn văn (kiểm nhanh theo ORCH) |
| Máy | `check-feature-doc.ps1 -WP14` (shp-002) → exit 0, **KẾT QUẢ: ĐẠT** (16/16 heading, 14/14 BR có test, mục đối chiếu dòng 1320, 6 dòng `Open`, 0 TODO) · `git diff 938239a0..HEAD -- docs/features/shipping/ \| grep -c '^+```'` = **0** ⇒ không có khối SQL/lệnh/Mermaid mới |

Kết quả vòng 7: **0 P1 · 1 P2 · 7 P3** (#43–#50). 10/10 phát hiện của vòng 6 (#33–#42) **đã đóng** (bảng cuối mục). Hành vi mô tả ở delta (`D-547`, `D-548`, bước 1b, `NotEligible` muộn) **khớp code** `d6b6d55a`. Phát hiện chủ yếu là nhãn và mốc dòng chưa theo kịp code + test N255.

### 1. Delta v0.4.13–v0.4.15 và arch vòng 6: khớp `D-547`/`D-548` và code

- **`D-548` (1) — 8 DTO.** Bảng §6.1 :601-610 khớp từng lớp: `GetShipmentEventsInput` `:16`, `OverrideShipmentStatusDto` `:46`, `GetDiscrepanciesInput` `:62`, `DiscrepancyDto` `:72`, `ResolveDiscrepancyDto` `:98`, `GetStatusMappingsInput` `:111`, `CarrierStatusMappingDto` `:123`, `UpsertStatusMappingDto` `:150`. Trần độ dài: `Reason` `StringLength(500)`, `ResolutionNote` `StringLength(2048)`, `Note` `StringLength(512)`. `[DisableAuditing]` đúng **hai** chỗ (`:57`, `:106`); `Note` không gắn (`:168-169`). `DiscrepancyDto` có `Currency` + `ActualCurrency` riêng (`:86-89`). Không DTO đọc nào có `RawPayloadMasked`/`SourceIp`.
- **`D-548` (2)(5) — Resolve.** `ShipmentDeliveryAdminService.ResolveAsync` `:143-187`: kiểm dữ liệu `:147-156` → khoá `ShippingHubLockKeys.DiscrepancyResolve` `:163-166` (bận ⇒ `LockErrorCodes.KhongGianhDuocKhoa`) → đọc lại trong khoá `:169` → đã xử lý ⇒ trả DTO, 0 ghi, 0 comment `:170-175`. Tên khoá `shipping:discrepancy-resolve:{tenantId\|host}:{discrepancyId:N}` (`ShippingHubLockKeys.cs:47-49`) = SRS §8.2 :867 = `D-548` (5).
- **`D-548` (3) — 2 chặn `400`.** `UpsertMappingAsync` `:300-307`: chặn (a) = khoảng mở (`input.EffectiveFrom`, `input.EffectiveTo ?? ∞`), đúng chữ §6.1 :589. `:309-315`: chặn (b) = `canDong.Count > 0 && input.EffectiveFrom < DateOnly.FromDateTime(now)`. Cả hai chạy **trước** `CloseWindow` (`:317-321`) ⇒ 0 ghi. Mã mới (`canDong` rỗng) không bị chặn (b) ✓.
- **`D-548` (4) — audit.** `ShipmentAppService.cs:517-559`: 8 method `public virtual`, `[Authorize]` theo từng method khớp cột Permission §6.1. `TriggerReconcileAsync` có `[UnitOfWork(isTransactional: false)]` (`:526`). Upsert xin thêm `Approve` khi bật xác nhận (`:551-553`). Sửa tay ghi lý do **đã che** vào `Comments` (`ShipmentOverrideService.cs:162-164`).
- **`D-547` — Q14.** `RecordFailureAsync` `:197-264`: `if (shipment.CoTheDoiSoat())` `:217` bọc đếm + trần; `OnReconcileFailed` `:242` luôn chạy; log riêng cho nhánh không đếm `:255-261` (việc (3) của `be` đã làm); trả `CarrierFailed` `:263`. Khớp §12 :986 và arch :385. XML doc `ShipmentEnums.cs:78-81` đã bỏ vế "0 gọi hãng" tuyệt đối (phần `be` của #33).
- **Bước 1b + `NotEligible` muộn.** `ShipmentManualReconcileService.TriggerAsync` `:59-104`: 1b `:70-77` (`!shipment.CoTheDoiSoat()`) → `shipment-create` chờ 0 `:83-95` → guard `:108-173` (`TraVeKetQuaCu` ⇒ `IsReplay = true` `:152`; `DangXuLy` ⇒ `Busy` `:159-164`). `NotEligible` muộn (ii) = `ApplyInUnitOfWorkAsync` `:314-324`, trả từ **trong** `xuLy` ⇒ guard ghi hoàn thành. Khớp §6.1 :584 và arch :376/:382.
- **"Ngoại lệ luôn `++`".** §12 :986 và arch :385/:386 có ngoại lệ `D-547`. Còn hai chỗ chưa có (#47).

### 2. §14.1 so với test thật của N255 (cho #43)

Tên ca dưới đây đã xác nhận bằng `Grep` `public (async Task|void)` trong 4 tệp `ShippingHubW212e*.cs`. Tệp viết tắt: **HostT** = `test/eCommerce.IntegrationTests/ShippingHubW212eHostTests.cs`, **DbT** = `test/eCommerce.IntegrationTests/ShippingHubW212eDbTests.cs`, **UT** = `test/eCommerce.Tests/ShippingHub/ShippingHubW212eTests.cs`, **AdmT** = `test/eCommerce.Tests/ShippingHub/ShippingHubW212eAdminServiceTests.cs`. Mã NC theo testplan :472-513.

| Mục SRS còn ⬜ / "Chưa phủ" | Ca có thật | NC |
|---|---|---|
| §14.1 :1138 ⬜ ca Q14 "(chưa có)" | `Q14_CarrierFailed_HapThuGiuaChung_D547__dem_va_FailureReason_giu_0_StuckInTransit_failed_total_1` (HostT :703; testplan :558 "Theory 2 hàng, ✅ xanh") | ⬜ NC "bỏ `if (shipment.CoTheDoiSoat())`" — **không** có trong NC-55…67 |
| §14.1 :1141 TC-31 đường tay (+ câu cuối "ca listener ném lỗi của TC-31 cho đối soát chưa có") | `TC31_BR014_duong_tay__diem_phat_webhook_missing_SAU_commit__…` (HostT :785) · `TC31_BR014_duong_tay__listener_metric_nem_loi__Applied_DB_ETO_nhu_cu` (:807) · `TC31_S19_duong_tay_Created_khoa_ban__Busy_…` (:828) · `TC31_BR014_S19_duong_tay_Created_khoa_ban__listener_nem_loi_van_Busy_khong_500` (:845) · `TC53_TC31_xmin_lech_qua_duong_tay__…` (:674) | — |
| §14.1 :1141 TC-53 (b) | `TC53_b_khoa_guard_theo_hang_tenant_van_don_RunId__man_202612140805_…` (UT :618) | — |
| §14.1 :1141 TC-53 (c) | `TC53c_BR002_bam_hai_lan_cung_phut__lan_2_IsReplay_…` (HostT :600) · `TC53_cd_…` (UT :661) | NC-56 |
| §14.1 :1141 TC-53 (d) | `TC53_cd_cung_van_don_cung_phut_cung_khoa__khac_phut_khac_khoa__hai_van_don_cung_phut_hai_khoa_khac` (UT :661) — mức tên khoá | ⬜ NC "bỏ `shipmentId` khỏi value" (arch :448) — **không** có trong NC-55…67 |
| (thêm) TC-53 (a)(e) mức app service | `TC53_a_…` (UT :639) · `TC53e_co_san_dong_so_reconcile_man__…` (HostT :633) | — |
| §14.1 :1141 TC-39 phần `TriggerReconcileAsync` | `TC39_duong_tay__cham_tran_job_bo_qua__tay_thanh_cong_dem_0_job_chon_lai__that_bai_x3_dung_1_StuckInTransit` (HostT :736) | — |
| §14.1 :1141 ⬜ TC-53 (f)(g) mức app service | `TC53_fg_S25_1b_6_trang_thai_khong_hoat_dong__NotEligible_0_khoa_0_guard_0_reader_…` (UT :444) · `TC53_fg_S25_1b_ma_hang_rong_o_trang_thai_hoat_dong__…` (:485) · `TC53_fg_S25_bam_hai_lan_cung_phut_tren_van_don_NotEligible__ca_hai_IsReplay_false_…` (:505) · `TC53_fg_khong_thay_van_don__…` (:526) | NC-55 (bỏ 1b) |
| §12 :994 ⬜ Resolve đồng thời / bấm lại | `Resolve_lan_hai_khac_ghi_chu__…` (AdmT :150) · `Resolve_khoa_ban__NEM_eCommerce_Lock_0001_…` (AdmT :170) · `D548_5_Resolve_dua_hai_task_khoa_Redis_that__…` (DbT :320) · `D548_5_Resolve_khoa_Redis_do_test_giu__NEM_Lock_0001_…` (DbT :351) · `Hai_tien_trinh_Host_Redis_that__Resolve_dong_thoi_hai_Host_…` (DbT :593) | NC-58, NC-59 |
| §12 :995 ⬜ 2 chặn `400` ánh xạ | `Upsert_D548_3a_…` (AdmT :507) · `Upsert_D548_3b_dong_khung_lui_ve_qua_khu__…` (AdmT :478) · `Upsert_D548_3b_ma_MOI_chua_co_khung_nao__…` (AdmT :496) · `D548_3_Upsert_cung_khoa_o_tenant_khac__…` (DbT :222) | NC-63 |
| §12 :996 ⬜ audit | `W212e_D548_4_nam_method_ghi_audit_…public_virtual…` (UT :194) · `W212e_D548_1_DisableAuditing_dung_HAI_thuoc_tinh__…` (UT :235) · `D548_1_audit_Override_HTTP__…` (DbT :532) · `D548_1_audit_Resolve_HTTP__…` (DbT :558) | NC-64, NC-65 |
| "Trạng thái triển khai" :1361 "ca `D-548` ⑥ (1)–(5)" | (1) như hàng audit · (2) `D548_6_2_…` (DbT :131, :179) · (3) `D548_6_3_Upsert_dua_…` (DbT :276, :296) · (5) như hàng Resolve | NC-67 (retry `23505`) |

**Còn mở thật** (phải giữ ⬜ khi BA cập nhật):
1. NC Q14 "bỏ `if (shipment.CoTheDoiSoat())` (`ShipmentReconciler.cs:217`) ⇒ ca Q14 đỏ" — SRS :1138, arch :448, `D-547` (4).
2. NC "bỏ `shipmentId` khỏi value ⇒ TC-53 (d) đỏ" — arch :448.
3. `NotEligible` muộn ở đường tay (guard có bản ghi, bấm lại cùng phút ⇒ `IsReplay = true`) — §6.1 :584 tự ghi "⬜ chờ test `qa`". Grep tên ca chứa `NotEligible` trong `ShippingHubW212e*` chỉ ra 3 ca bước 1b.
4. TC-27; TC-20 "2 instance" (khoá `ReconcileRun`) và TC-40 "tắt Redis thật rồi bật lại". Ca `Hai_tien_trinh_…` (DbT :593) chứng minh loại trừ giữa 2 process cho `discrepancy-resolve` + `shipment-create`, **không** cho khoá job hay Redis hồi phục.

### Đồ thị và đo (vòng 7)

- `graph: codegraph_explore "ShipmentDeliveryDtos.cs GetShipmentEventsInput OverrideShipmentStatusDto GetDiscrepanciesInput DiscrepancyDto ResolveDiscrepancyDto GetStatusMappingsInput CarrierStatusMappingDto UpsertStatusMappingDto"` → 8 lớp ở `:16/:46/:62/:72/:98/:111/:123/:150`, `[DisableAuditing]` `:57`, `:106`; `GetEventsAsync` `:82-107` (thứ tự `ProviderOccurredAtUtc ?? ReceivedAtUtc`, `ReceivedAtUtc`, `Id`; chưa có mã ⇒ rỗng `:89-90`); `GetDiscrepanciesAsync` `:123-138` (`DetectedAtUtc` ↓, `Id` ↓); `GetMappingsAsync` `:218-236`.
- `graph: codegraph_explore "ShipmentDeliveryAdminService.UpsertMappingAsync ShipmentDeliveryAdminService.ApproveMappingAsync ShippingHubLockKeys.DiscrepancyResolve"` → `UpsertMappingAsync` `:243-358` (chặn `:300-315`, `CloseWindow` `:317-321`, retry `23505` `:352-356`); `ApproveMappingAsync` `:367-391`; `ShippingHubLockKeys.cs:47-49`.
- `graph: codegraph_explore "ShipmentManualReconcileService.TriggerReconcileAsync ShipmentOverrideService.OverrideStatusAsync"` → `ShipmentOverrideService.cs:74-170` (khoá `ShipmentOverride` `:98-101`, đọc lại `:104`, `Created` ⇒ `ShipmentCreate` `:110-116`, `xmin` ⇒ `0205` `:149-159`); `IShipmentAppService.cs:53-80` (8 method `W21-2e`).
- `graph: codegraph_explore "ShipmentManualReconcileService.TriggerAsync ShipmentManualReconcileService.RunUnderGuardAsync ShipmentManualReconcileService.Dto"` → luồng `TriggerAsync` (`:59`) → `RunUnderGuardAsync` (`:108`) → `Dto` (`:175`).
- `graph: codegraph_explore "ShipmentReconciler.ReconcileAsync CarrierFailed CoTheDoiSoat FailureReason MaxReconcileAttempts NotEligible"` → luồng `ReconcileAsync` (`:109`) → `RecordFailureAsync` (`:197`) → `CoTheDoiSoat` (`Shipment.cs:387`); thân `:197-264` như mục 1. `Read` `ShipmentReconciler.cs:306-327` xác nhận `:314-324`.
- `graph: codegraph_explore "ShipmentController ReconcileAsync OverrideStatusAsync ResolveDiscrepancyAsync UpsertStatusMappingAsync ApproveStatusMappingAsync GetEventsAsync GetDiscrepanciesAsync GetStatusMappingsAsync"` → controller `ShipmentController.cs:107-150` gọi qua `IShipmentAppService`; thân `ShipmentAppService.cs:517-559`.
- `Grep`: `ShipmentEnums.cs:78-83` (XML doc + `NotEligible = 6` ở `:83`); `ShipmentReconciler.cs:134`, `:242` (`OnReconcileFailed`), `:435` (`OnWebhookMissing`); `class ShippingHubW212e\w+` (8 lớp trong 4 tệp); testplan NC-55…67, :558, :567, :637.
- D4: delta 0 khối fence ⇒ không chạy `psql`.

### Đã kiểm (vòng 7)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Ràng buộc "0 gọi hãng / 0 bản ghi guard" (chỉ đường 1b) ↔ `NotEligible` muộn (§6.1 :584, :595) ↔ arch :378/:382. Ngoại lệ `D-547` "không tăng đếm" (§12 :986) ↔ grep `ReconcileAttemptCount` toàn SRS + arch. "Resolve lặp không ném" (§6.1 :587) ↔ §12 :994 ↔ "domain vẫn NÉM". "Hai chặn 400 trước khi ghi" (§6.1 :589) ↔ §12 :995 | Lõi khớp. §5.2 :361 và §6.2 :664 thiếu ngoại lệ `D-547` (#47) |
| D2 chéo tài liệu / code / D-xx | 6 truy vấn đồ thị + `Read`/`Grep` (mục trên). SRS ↔ arch ↔ `D-547`, `D-548` (`decisions.md:575-576`) ↔ code `d6b6d55a` | Hành vi khớp. Mốc dòng trôi sau `d6b6d55a` (#46). Arch chưa có `D-548` (#50) |
| D3 cơ chế thực thi | Mỗi yêu cầu mới ⇒ ca + NC: 1b trước guard ⇒ `TC53_fg_…` + NC-55 · `IsReplay` ⇒ NC-56 · `DangXuLy` ⇒ NC-57 · khoá Resolve ⇒ NC-58 · Resolve idempotent ⇒ NC-59 · 2 chặn 400 ⇒ NC-63 · `[DisableAuditing]` ⇒ NC-64/65 · `D-547` ⇒ ca Q14 | Mọi yêu cầu có thứ làm đỏ. Còn mở: NC Q14, NC `shipmentId`, ca `NotEligible` muộn ở đường tay (#43, mục 2) |
| D4 SQL chạy được | `git diff 938239a0..HEAD -- docs/features/shipping/ \| grep -c '^+```'` = 0 | Không có khối mới, không chạy |
| D5 test/probe/tệp có thật | 8 lớp DTO ✓ · `ShipmentDeliveryAdminService.cs:162-179`, `:170-175`, `:299-315` ✓ · `ShippingHubLockKeys.cs:47-49` ✓ · `ShipmentAppService.cs:525` ✓ · `ShipmentManualReconcileService.cs:58-103` ≈ `:59-104` · mọi tên ca ở mục 2 ✓ · ca Q14 trong `ShippingHubW212dHostTests.cs` ✗ | Tên tệp sai cho Q14 ở arch (#48). Mốc lệch nhỏ (#46) |
| D6 nhãn tin cậy | So nhãn 🔶/⬜/"chưa commit" với `git log` (`d6b6d55a` + 4 commit test N255) và testplan :558/:567/:637 | 0 nhãn ✅ chưa đo. Nhãn **thấp hơn** thực tế ở §14.1 (#43), §6.1/§12 (#44), header/triển khai/đối chiếu (#45), arch (#49) |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: chặn 400 NÉM trước ghi, cấm tự cắt `EffectiveTo` (§12 :995) ✓; Resolve bận ⇒ 409 ✓ · #5/#6 khoá mới có tên chính xác (= `ShippingHubLockKeys.cs:49`) ✓ · #7 tiền `decimal` + loại tiền riêng (`DiscrepancyDto`) ✓ · #11–#14 không có Mermaid mới · mục đối chiếu :1320 có dòng `D-547` :1345, `D-548` :1346 | 0 phát hiện mới |

### Phát hiện (vòng 7)

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 43 | P2 | SRS §14.1 dòng 1138 (⬜ ca Q14 "(chưa có)") và dòng 1141 ("Chưa phủ") | §14.1 chưa cập nhật theo N255. Các mục ⬜ / "⇒ `W21-2e`" sau đã có ca chạy xanh và NC: TC-31 đường tay, TC-53 (b)(c)(d)(f)(g) mức app service, TC-39 phần `TriggerReconcileAsync`, ca Q14 (danh sách chính xác ở mục 2). Theo testplan :567/:637, integration đã lên 330 → 360. **Đường tới lỗi:** ORCH/`qa` dùng §14.1 làm danh sách nợ khi đóng WP-21. Có hai khả năng: làm lại việc đã xong, hoặc (nguy hơn) không tách được 4 khe **thật sự** còn mở khỏi đám dòng ⬜ cũ. Khi đó WP đóng mà NC Q14 + NC `shipmentId` + ca `NotEligible` muộn đường tay chưa làm, và không ai thấy | Sửa :1138 thành ✅ + tên ca thật (HostT :703, Theory 2 hàng). Tách :1141 thành hai danh sách đúng như bảng mục 2: "đã phủ ở N255" (tên ca + NC) và "còn mở" (4 mục) |
| 44 | P3 | SRS §6.1 dòng 584 ("🔶 code `W21-2e`, ⬜ chờ test `qa`"), 592 ("🔶 code … chưa commit, ⬜ chờ test `qa`"), 599 ("🔶 code `ShipmentDeliveryDtos.cs`, chưa commit; ⬜ chờ test `qa`"); §12 dòng 994, 995, 996 ("⬜ chờ test `qa`") | Nhãn trong thân hợp đồng đã cũ: code đã commit ở `d6b6d55a`, test ở N255 (`fe69c14c`, `1cca5ed3`, `c94b9119`, `7c078796`). Nhãn thấp không làm sai hành vi, nhưng che khe thật còn ⬜ (#43) | Đổi sang ✅ + commit + tên ca (bảng mục 2). Riêng vế "`NotEligible` muộn ở đường tay có bản ghi guard, `IsReplay = true`" ở :584 thì giữ ⬜ vì chưa có ca |
| 45 | P3 | SRS header dòng 17 ("`W21-2e` lượt 1+2 chưa commit"); "Trạng thái triển khai" dòng 1361 ("chưa commit — SHA do ORCH ghi sau", "⬜ chờ test `qa`: …"); đối chiếu dòng 1344 ("bước 1b ⬜ `W21-2e`"), 1345 ("ca `Q14_…` ⬜ `W21-2e`"), 1346 ("chưa commit, ⬜ test") | Cùng loại #44, ở phần siêu dữ liệu. SHA `d6b6d55a` đã có trong `git log`. Cột "Chưa làm" liệt kê cả việc đã xong | Ghi SHA `d6b6d55a` + 4 commit test N255 + số đo do ORCH xác nhận. Cột "Chưa làm" chỉ giữ 4 mục "còn mở" ở mục 2 |
| 46 | P3 | SRS §6.1 :584 (`ShipmentReconciler.cs:305-315`), :592 (`ShipmentManualReconcileService.cs:58-103`, 1b `:69-76`; `ShipmentEnums.cs:56-78`); §12 :985 (`:420-427`), :986 (`:215-227`, `:240`, `:254`); đối chiếu :1344-1345 (`ShipmentEnums.cs:77`, `:305-315`, `:215-227`/`:240`/`:254`); triển khai :1361 (`:69-76`); arch :382 (`:305-315`), :385 (`:215-227`, `:240`, `:254`), :448 (`:216`) | Mốc dòng trôi sau `d6b6d55a` (`be` thêm nhánh log `D-547` `ShipmentReconciler.cs:255-261` và 3 dòng XML doc enum). Đo tại HEAD: đọc lại + `NotEligible` muộn = `:314-324`; `if (shipment.CoTheDoiSoat())` = `:217`; `OnReconcileFailed` = `:242`; `return … CarrierFailed` = `:263`; `OnWebhookMissing` = `:435`; `TriggerAsync` = `:59-104`, 1b = `:70-77`; `NotEligible = 6` = `ShipmentEnums.cs:83` | Quét lại mọi mốc `ShipmentReconciler.cs:*`, `ShipmentEnums.cs:*`, `ShipmentManualReconcileService.cs:*` ở SRS + arch theo HEAD (cả mốc `D-546` `:324-382`). Hoặc dẫn theo tên hàm (`RecordFailureAsync`, `ApplyInUnitOfWorkAsync`) để mốc không trôi nữa |
| 47 | P3 | SRS §5.2 dòng 361 (cột `ReconcileAttemptCount`: "`++` khi gọi thất bại"); §6.2 dòng 664 (`0204`: "tính vào `ReconcileAttemptCount`") | D1 nhẹ. §12 :986 (`D-547`) có ngoại lệ "vận đơn hấp thụ giữa chừng ⇒ không tăng đếm", hai chỗ này thì không. Người sửa reconciler theo §5.2 có thể bỏ `if (shipment.CoTheDoiSoat())`. Ca Q14 (HostT :703) sẽ đỏ nên lỗi không lọt im lặng ⇒ P3 | Thêm "(trừ vận đơn bị webhook đưa về hấp thụ trong lúc gọi hãng — §12, `D-547`)" vào cả hai chỗ |
| 48 | P3 | arch §7 hàng `W21-2e` dòng 448 | Ca Q14 được giao vào `test/eCommerce.IntegrationTests/ShippingHubW212dHostTests.cs` (chép từ `D-547` (4)). Ca thật nằm ở `ShippingHubW212eHostTests.cs:703`. Ai tra theo arch sẽ không tìm thấy ca | Đổi tên tệp ở arch. Dòng `D-547` đã chốt nên không sửa; arch ghi thêm "as-built ở `ShippingHubW212eHostTests.cs`" |
| 49 | P3 | arch §5.3 bước 1b dòng 372 ("⬜ S25 ở đường tay"); bảng outcome dòng 382 ("⬜ đường tay") | Bước 1b đã có code (`ShipmentManualReconcileService.cs:70-77`, `d6b6d55a`), có ca `TC53_fg_…` (UT :444-526) và NC-55 | Đổi ⬜ → ✅ `W21-2e`, kèm mốc dòng + tên ca |
| 50 | P3 | arch header dòng 3, 8 ("gắn SRS **v0.4.14**"); dòng 11 (danh sách quyết định dừng ở `D-547`); §3.5 "Khoá" dòng 272 | SRS v0.4.15 đã áp `D-548`: thêm khoá phân tán `shipping:discrepancy-resolve:{tenantId\|host}:{discrepancyId:N}` (§8.2 :867) và 2 chặn `400` khi upsert ánh xạ. Arch chưa nhắc `D-548`. Danh sách khoá + thứ tự giành ở :272 không có `DiscrepancyResolve`. Không sinh vòng khoá (khoá đứng một mình, không lồng khoá nào — `ShipmentDeliveryAdminService.cs:163-179`) ⇒ chỉ là lệch tài liệu | `arch` thêm `DiscrepancyResolve` vào :272 kèm ghi chú "đứng một mình, không lồng", thêm `D-548` vào :11, đổi chỗ gắn SRS thành v0.4.15 |

### Không kiểm được (vòng 7)

- Kiểm nhanh: **không** đọc lại toàn văn SRS/arch, chỉ đọc hunk delta + ngữ cảnh ghi ở "Đã đọc".
- Không chạy test. Các số đo (integration 330 → 360, NC-55…67 đỏ → xanh) lấy từ testplan :567/:637; ORCH tự đo lại.
- Không mở `CarrierStatusMapper.cs:60` (khung chồng ⇒ lấy `EffectiveFrom` muộn nhất).
- Vòng này không chạy lại `npm --prefix tools run check:mermaid` và `kiem-link-tai-lieu.ps1`: delta có 0 khối fence, và đường dẫn mới đã xác nhận bằng đồ thị/Grep.
- Sự thật NCC (Q1/Q2) chưa xác minh, như các vòng trước.

### Vòng trước (vòng 6) — trạng thái trên v0.4.15 + arch vòng 6

<!-- Cột 2 KHÔNG phải "Mức" (check-agent-artifact.ps1 đếm P1/P2 theo cột 2). -->

| # | Trạng thái (v0.4.15) | Mức lúc đó | Bằng chứng đóng |
|---|---|---|---|
| 33 | đã đóng | P3 | Arch :382: hai đường `NotEligible` muộn, chung job + tay, đường tay có bản ghi guard, job đếm vào `DaXuLy`. SRS §6.1 :584. XML doc `ShipmentEnums.cs:78-81` (`be`) bỏ "0 gọi hãng" tuyệt đối |
| 34 | đã đóng | P2 | SRS §14.1 :1139 ghi "chỉ phần vị từ"; :1141 thêm "TC-53 (f)(g) mức app service ⇒ `W21-2e`". Nay đã có ca (mục 2) ⇒ cập nhật nhãn ở #43 |
| 35 | đã đóng | P3 | Arch :448 và SRS TC-53 :1119 ghi "tín hiệu đỏ duy nhất = số bản ghi guard ≠ 0". NC-55 (testplan :504) dùng đúng tín hiệu này |
| 36 | đã đóng | P3 | Arch :372 trỏ `Shipment.CoTheDoiSoat()` / `IsReconcileEligible` "gọi hàm này, không viết lại". Code `ShipmentManualReconcileService.cs:71` gọi `CoTheDoiSoat()` |
| 37 | đã đóng | P3 | Arch :3/:8/:10: vòng 6 hiện hành, gắn SRS v0.4.14, trỏ docreview vòng 6. SRS nay đã lên v0.4.15 ⇒ #50 |
| 38 | đã đóng | P3 | Arch §9.1 :532: "đã áp ở `shp-002` v0.4.10; vòng 6 … `DOC-OK`; giữ bảng làm vết" |
| 39 | đã đóng | P3 | SRS §11 :952: migration as-built + "hai trigger, một hàm" (S24) |
| 40 | đã đóng | P3 | SRS §11 :959 và §14.2 :1209-1212 có ghi chú "*Lịch sử (≤ v0.4.12) … không còn đúng*" |
| 41 | đã đóng | P3 | `D-547` (a). SRS §12 :986, arch :378/:385; code tách log `:255-261`. Hai chỗ còn sót ⇒ #47 |
| 42 | đã đóng | P3 | SRS đối chiếu :1344 có dòng `D-542 (4)(b) / S25` |

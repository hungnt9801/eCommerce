# Doc review — SHP-002 Webhook trạng thái vận đơn & đối soát

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (v0.4.3, commit `23a6d4a4`, 14/12/2026; 1210 dòng). Kèm delta `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` v0.5.21 (mục "Delta SHP-001 v0.5.21") |
| Ngày · vòng | 14/12/2026 · **vòng G1 `W21-1`** (phiên N247, kiểm nhanh phần đổi; điều kiện (2) và (6) của `D-533`). Vòng trước: kiểm nhanh v0.4.2 cùng ngày, `DOC-OK`, 0 P1 · 0 P2 · 10 P3 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, không đọc giải thích của BA) |
| Đã đọc | (1) `git diff b4a920af 0cf125d1` của shp-002 (`a915d86a` §6.1 `D-520` + `0cf125d1` §6.2 `D-525`), toàn bộ. (2) `git diff adc42bc6 23a6d4a4` của `docs/features/shipping/` (shp-002 + shp-001), toàn bộ. (3) Đọc thêm shp-002 dòng 186–203 (§3.2), 258–287 (sơ đồ §4.1), 384–411 (§5.2 `ShpShipmentEvents`), 560–599 (§6.1–§6.2), 641–685 (§6.3), 829–860 (§9); grep `23505` (24 chỗ, đọc ngữ cảnh 448, 450, 639, 797, 907, 924), grep `/api/app/`. (4) shp-001 dòng 684–701 (§6.2), 1003–1027 (§9); `SHP-001-arch.md` grep `Workers:Enabled\|RateSyncPeriodSeconds\|D-534\|D-535`. (5) `docs/nhanh/decisions.md` dòng 561–563 (`D-533`, `D-534`, `D-535`) |
| Máy | `check-feature-doc.ps1 -WP14` (shp-002) → exit 0, KẾT QUẢ: ĐẠT (16/16 heading, 14/14 BR có test, mục đối chiếu dòng 1193, 6 dòng `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → 4 khối shp-002 PASS (104, 158, 249, 293), 3 khối shp-001 PASS · `kiem-link-tai-lieu.ps1` → `PASS - 0 tham chiếu chết` |

Kết quả vòng G1: **0 P1, 0 P2, 11 P3** (9 ở shp-002, 2 ở delta shp-001). 10 P3 của vòng trước (#3–#12) **đã đóng hết**. 11 P3 mới đều không làm sai tiền/tồn/trạng thái im lặng: các nhánh lỗi đều ồn hoặc tự lành ở nhịp sau. Riêng điều kiện (2) của `D-533` (diff `a915d86a`/`0cf125d1`): **0 P1 · 0 P2** ⇒ tạm duyệt vẫn hiệu lực cho `W21-2`.

### Phạm vi 1 — diff `b4a920af..0cf125d1` (`D-520` §6.1, `D-525` §6.2): đạt

- Route Web Admin ở §6.2 (dòng 585–592) dùng tiền tố `/api/v1/shipping/…`, khớp `SHP-001` §6.2 (dòng 684–693, 699). Code: `ShipmentController.cs:22` `[Route("api/v1/shipping")]`, `:23` `[Authorize]` cấp class. `ShipmentAppService.cs:34-35` có `[Authorize]` + `[RemoteService(IsEnabled = false)]` ⇒ không sinh route `/api/app` song song, đúng câu ghi chú dòng 594.
- Route mới của `SHP-002` không đụng route sẵn có: `shipments/{id}/events` vs `shipments/{id:guid}/create-attempts` (`ShipmentController.cs:61`); `POST shipments/{id}/reconcile` vs `POST shipments/estimate-*` (`:69`, `:75`; ràng buộc `:guid` tách được).
- `/api/app/shipment*` chỉ còn ở câu phủ định (dòng 594) và changelog v0.4.1 (dòng 1187). Không sót.
- §9 khớp về **tên** permission: `eCommerce.Shipping.Shipments.View` trùng hằng `eCommerceConsts.Permissions.Shipping.ShipmentsView` (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:519`). 5 quyền mới (`Shipments.Reconcile`/`.Override`, `Discrepancies.*`, `StatusMappings.*`) chưa có trong code, đúng vì là kế hoạch. Chỗ **đặt** hằng thì lệch as-built (#21, P3).
- Ghi chú `canCancel` (dòng 578) khớp code: `ShipmentDtos.cs:52` `public bool CanCancel`, `ShipmentDtoMapper.cs:35` `CanCancel = s.CoTheHuy()`; `SHP-001` §6.1 định nghĩa (7 chỗ `canCancel`).

### Phạm vi 2 — v0.4.2 → v0.4.3 (P3 #3–#12): cả 10 đã đóng; phương án #3 đúng hướng, còn 4 khe nhỏ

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

### Phạm vi 3 — `D-534` ở shp-002 §6.3: không mâu thuẫn, nhưng điều kiện vận hành chỉ nằm một chỗ (P3)

§6.3 dòng 683–684 tự khai hệ quả khi tắt cờ: B2 lỗi/E7/A4 kẹt `Received`, không đánh dấu `Unmatched`, không đối soát ⇒ `Delivered`/`Returned` dừng ở chờ xác nhận, NFR-005 không đạt. Vì vậy nó **không** mâu thuẫn với D5/A4/E7/NFR-005: cờ tắt thì các yêu cầu đó được tuyên bố là không áp dụng. BR-004 vẫn giữ (tắt cờ chỉ làm chậm, không mở đường tiền).

Tuy vậy, có hai chỗ hở:
- Điều kiện "phải bật cờ" chỉ nằm trong ghi chú §6.3. §1 (NFR-005 dòng 97, A4/E7), §14.3 DoD và §15.3 giả định không nhắc. Ngoài một dòng log `Warning` lúc khởi động, không có cơ chế nào báo khi webhook (sau P10) chạy mà cờ tắt (#17).
- Một cờ chung cho mọi worker nên muốn bật đối soát `SHP-002` là bật luôn job thử lại của `SHP-001`. Hệ quả: phơi nhiễm R6. shp-002 không nhắc điều kiện R6, trong khi `D-534` (4) và shp-001 §6.4 có (#18).

Cả hai xếp **P3**: làm theo tài liệu không sinh lỗi im lặng, và quyết định bật ở Production thuộc người (`D-534` (4)), có cổng release `hang-doi-xem-lai.md`. Cần ghi rõ ở §15.3 (giả định) + §14.3 (DoD) + NFR-005 ("khi `ShippingHub:Workers:Enabled = true`"), và chép điều kiện R6 vào §6.3.

### Đồ thị và đo

- `graph: codegraph_explore "ShipmentController route api/v1/shipping shipments Authorize ShippingHubPermissions"` → `ShipmentController.cs:21-24` (`[Route("api/v1/shipping")]`, `[Authorize]`), 11 action `:32-102`; `ShipmentAppService.cs:34-35` (`[Authorize]`, `[RemoteService(IsEnabled = false)]`); `ShippingHubPermissions` **không** có trong index (hằng ở `eCommerceConsts`).
- `graph: codegraph_explore "eCommerceConsts Permissions Shipping ShipmentsView ShipmentsCancel CarriersView RatesManage"` → `src/eCommerce.Domain.Shared/eCommerceConsts.cs:516-534` (8 hằng `eCommerce.Shipping.*`, chú thích "dùng chung `SHP-002`").
- `graph: codegraph_explore "IdempotencyGuard ThucThiAsync xuLy exception DangXuLy TraVeKetQuaCu XungDotPayload"` → `IdempotencyGuard.cs:82-167`: `xuLy` lỗi ⇒ `:161-162` `ThatBai` + `_store.CapNhatAsync`, rồi `:165` ném lại; `ThatBai` ⇒ cho thử lại `:124-126`.
- `graph: codegraph_explore "EfCoreIdempotencyStore ThemAsync CapNhatAsync TimAsync"` → `EfCoreIdempotencyStore.cs:40-50`: `InsertAsync`/`UpdateAsync` `autoSave: true` trên `IRepository` (UoW ambient).
- `graph: codegraph_explore "ShippingHubConsts IndexNames CheckNames ShippingHubApplicationModule OnApplicationInitializationAsync ShipmentSubmitRetryWorker LoyaltyApplicationModule LoyaltyWorkersOptions"` → `ShippingHubConsts.cs:51-96` (`IndexNames`), `:99-115` (`CheckNames`); `LoyaltyApplicationModule.cs:35` (`Configure<LoyaltyWorkersOptions>`), `:42-53` (nhánh `if (!Enabled) return;`).
- **D4 đo thật** (`ecommerce-postgres`, `psql -U ecommerce`, `BEGIN … ROLLBACK`, bảng tạm cùng 2 unique `NULLS NOT DISTINCT` của §5.2):
  - Chèn dòng `RunId = r1` **đã resolved**, rồi chèn dòng mở cùng `(TenantId, ShipmentId, Kind, r1)` ⇒ `ERROR: 23505 … "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId"`. Đây là bằng chứng cho #14.
  - Hai dòng mở cùng `(TenantId NULL, ShipmentId, Kind)`, khác `RunId` ⇒ `ERROR: 23505 … CONSTRAINT NAME: UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open`. Partial + `NULLS NOT DISTINCT` chạy được trên PG 17, và tên index được trả về, nên bắt theo tên dùng được.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep `23505` (24 chỗ) + `requiresNew`; so B1 (dòng 932) ↔ BR-013 (96) ↔ §5.2 (467) ↔ B3 (934) ↔ TC-38 (1032). So danh sách trắng BR-005 (96) ↔ §5.2 (408–411) ↔ trigger (459). So §6.3 hệ quả khi tắt cờ ↔ D5/A4/E7/NFR-005/§8.2 #7/TC-40. Grep `/api/app/` | 0 mâu thuẫn trực tiếp. B3 nói áp cho B2 nhưng phần phục hồi viết theo job (#13). Điều kiện bật cờ chỉ ở §6.3 (#17) |
| D2 chéo tài liệu / code / D-xx | 5 truy vấn đồ thị (mục "Đồ thị và đo"). §6.2 ↔ `SHP-001` §6.2 ↔ `ShipmentController.cs`. §9 ↔ `eCommerceConsts.cs:516-534`. §6.3 ↔ `D-534` (1)–(6). Delta shp-001 ↔ `D-534`/`D-535`; `SHP-001-arch.md` grep | Route, tên permission, `canCancel` khớp. Lệch: nơi đặt hằng permission (#21); điều kiện R6 vắng ở shp-002 (#18); arch chưa sửa theo `D-534`/`D-535` (#23) |
| D3 cơ chế thực thi | BR-013 ca đua ⇒ partial unique + bắt theo tên (đo PG). Bất biến "trạng thái + outbox cùng transaction" ở B3 khi rollback. Cờ tắt ⇒ cái gì đỏ | Phần rollback trạng thái của B3 không có TC (#16). Cờ tắt khi chạy thật chỉ có một log `Warning` (#17). Cờ chưa có TC ở §14 (#20) |
| D4 SQL chạy được | Diff không thêm khối ```` ```sql ````. Đã chạy 2 lượt `psql` trong `BEGIN … ROLLBACK` (2 unique `ShpDiscrepancies`) | Đúng như tài liệu. Lộ ca `23505` theo `RunId` khi không có dòng mở (#14) |
| D5 test/probe/tệp có thật | Mọi mốc mới đã mở dòng: `ShipmentAppService.cs:217/:247/:251-259` ✓ · `ShippingHubDbContextModelCreatingExtensions.cs:118-121` ✓ · `Shipment.cs:34-37` ✓ · `implementation-plan.md:115` ✓ · `ShippingHubConsts.cs:51-96` ✓ · `ShippingHubApplicationModule.cs:52-54` ✓ · `LoyaltyApplicationModule.cs:35`, `:42-53` ✓ · `ShipmentSubmitRetryWorker.cs:19` ✓ · `ShippingHubLat2hTests.cs:793` (`[Fact]` của ca ở `:794`) ✓ · `ShippingHubSettingNames.cs:14`, `:26` ✓ · `ShippingHubOptionsSettingsDiTests.cs:47` ✓ · gauge `shipping_shipments_pending_submit` ở job `ShipmentSubmitRetryJob.cs:153` ✓ · `LoyaltyWorkersTests.BR023_*`: có 13 ca, 3 ca cờ là `BR023_Workers_*` (`:739`, `:786`, `:794`) | Tên "3 ca `BR023_*`" mơ hồ (#19, #22) |
| D6 nhãn tin cậy | Đoạn mới đều gắn ⬜ kế hoạch (`W21-2`/`W21-4`). Không có ✅ mới chưa đo | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: tên/SqlState khác ⇒ ném lại ✓ · #5 index idempotency: 3 tên đích danh ✓ · #6 tên khoá: không đổi · #11–#14 Mermaid PASS · mục đối chiếu dòng 1209–1210 thêm `D-534` + docreview P3, thân đã sửa đúng (đã kiểm ở D1) | 0 phát hiện ngoài các mục trên |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 13 | P3 | §12 B3 dòng 934 ("cũng áp cho lệch phát hiện ở B2"); BR-013 dòng 96 | Phần phục hồi chỉ viết cho job ("phần đổi trạng thái để nhịp sau đối soát lại"). Ở B2, `Discrepancy` được chèn **trong** `xuLy` của guard. Store guard dùng UoW ambient (`EfCoreIdempotencyStore.cs:44`, `:49`), nên nếu `23505` lọt ra tới guard thì `IdempotencyGuard.cs:161-162` ghi `ThatBai` ngay trong giao dịch đã huỷ ⇒ `25P02` che mất `23505`; câu "tên/SqlState khác ⇒ ném lại" sẽ không bao giờ nhận ra ca đua. Không mất dữ liệu: bản ghi guard rollback cùng B2, dòng sự kiện giữ `Received`, job nhặt lại xử lý lần sau | Ghi riêng cho B2: bắt `23505` **bên trong** `xuLy` (trước khi lỗi tới guard); cập nhật `LastSeenAtUtc` ở UoW `requiresNew`; rồi ném lại để B2 rollback; phục hồi = dòng sự kiện giữ `Received` + job nhặt lại (không phải "nhịp sau đối soát") |
| 14 | P3 | §12 B3 dòng 934; §5.2 dòng 467 | "mở UoW mới … đọc dòng mở và chỉ cập nhật `LastSeenAtUtc`" giả định luôn có dòng mở. Nhưng `23505` còn đến từ `UX_…_RunId` khi dòng cùng `RunId` **đã resolved**. Đã đo: chèn dòng resolved `r1` rồi chèn dòng mở `r1` ⇒ `23505 … _Kind_RunId`. Đường tới: job chạy lại cùng `runId` sau `ThatBai` (`IdempotencyGuard.cs:124-126`) mà dòng đã được kế toán xử lý giữa hai lần. Khi đó không có dòng nào để cập nhật | Thêm nhánh: không thấy dòng mở ⇒ log `Information` + bỏ qua (không chèn, không ETO); ghi vào TC-38 một ca |
| 15 | P3 | §12 B3 dòng 934 ("Mỗi vận đơn 1 UoW (hoặc lô nhỏ)") | Với "lô nhỏ", một `23505` sẽ rollback trạng thái + outbox của **cả lô**, trong khi câu phục hồi chỉ nói "của vận đơn đó". UoW mỗi vận đơn cũng không ghi `requiresNew`; nếu lồng vào UoW ambient của lượt chạy (guard `shipping:reconcile:{providerCode}` — dòng 738) thì cả lượt hỏng `25P02` | Ghi "mỗi vận đơn một UoW `Begin(requiresNew: true, isTransactional: true)`", bỏ "hoặc lô nhỏ" hoặc nêu hệ quả rollback cả lô |
| 16 | P3 | §14 TC-38 dòng 1032 | Ca đua dùng vận đơn `StuckInTransit` (không đổi trạng thái), nên không TC nào khẳng định vế "rollback kéo theo phần đổi trạng thái + outbox, nhịp sau áp lại" của B3 | Thêm ca: lệch kèm đổi trạng thái (A3) + gieo dòng mở giữa đọc và chèn ⇒ kỳ 1 `Status` không đổi, 0 `ShipmentStatusChangedEto`; kỳ 2 áp được, đúng 1 ETO |
| 17 | P3 | §6.3 dòng 684; §1 NFR-005 dòng 97, A4/E7; §14.3; §15.3 | Điều kiện "Vận hành phải bật cờ trước khi coi `SHP-002` là đang chạy" chỉ nằm trong ghi chú §6.3. NFR-005/A4/E7/TC-40 vẫn viết như vô điều kiện. Cờ tắt khi chạy thật chỉ có một log `Warning` lúc khởi động | Thêm giả định ở §15.3 + dòng DoD ở §14.3; ghi "(khi `ShippingHub:Workers:Enabled = true`)" ở NFR-005 |
| 18 | P3 | §6.3 dòng 683 ("Production/Staging `false` tới khi người quyết bật") | Một cờ cho mọi worker ⇒ bật đối soát `SHP-002` (cần gọi hãng thật) là bật luôn job thử lại `SHP-001`, tức phơi nhiễm R6. shp-002 bỏ điều kiện "**và** có `D-xx` riêng cho R6" của `D-534` (4) / shp-001 §6.4 | Chép nguyên điều kiện R6 vào §6.3 và ghi rõ: go-live `SHP-002` gắn với quyết định R6 |
| 19 | P3 | §6.3 dòng 684 ("3 ca khuôn `LoyaltyWorkersTests.BR023_*`") | `LoyaltyWorkersTests` có 13 ca tên chứa `BR023_`; 3 ca cờ là `BR023_Workers_*` (`:739`, `:786`, `:794`) | Ghi `BR023_Workers_*` + mốc dòng |
| 20 | P3 | §14.1; §6.3 dòng 684 | Hành vi cờ với worker của `SHP-002` (tắt ⇒ 0 job đối soát/nhặt lại; bật ⇒ đăng ký cả hai trong cùng nhánh `if`) chỉ có trong văn xuôi, không có TC trong §14 | Thêm TC-42 (unit, khuôn `BR023_Workers_*`) hoặc ghi rõ ca nào của `qa` `W21-4` phủ |
| 21 | P3 | §9 dòng 846 | Viết "hằng số permission đặt ở module sở hữu, khuôn `eCommerce.Pricing.PricingPermissions`", nhưng as-built `SHP-001` đặt hằng `eCommerce.Shipping.*` ở `eCommerceConsts.Permissions.Shipping` (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:516-534`, chú thích "dùng chung `SHP-002`") và `ShipmentController` dùng lớp đó. Làm theo §9 sẽ sinh nguồn hằng thứ hai cho `.Shipments.View` | Ghi: thêm 5 quyền mới vào **cùng** `eCommerceConsts.Permissions.Shipping` + `eCommercePermissionDefinitionProvider` |
| 22 | P3 | `SHP-001` §6.4 ghi chú "Hệ quả vận hành khi TẮT" (diff v0.5.21) | Cùng lỗi #19: "3 ca khuôn `LoyaltyWorkersTests.BR023_*`" mơ hồ (13 ca `BR023_`) | Ghi `BR023_Workers_*` (`LoyaltyWorkersTests.cs:739`, `:786`, `:794`) |
| 23 | P3 | `SHP-001` §15.4 v0.5.21 ("Phần `SHP-001-arch` §3.7/§5.4 để `arch`"); `docs/features/shipping/SHP-001-arch.md` | `D-534` (5) và `D-535` (2) giao `ba` sửa ở `W21-1`: arch §5.4 (đăng ký worker có điều kiện) + §3.7 :257 ("đã khai, chưa có job đọc"). Grep `Workers:Enabled\|D-534\|D-535` trên arch cho 0 dòng. BA chuyển việc sang `arch` mà không có `D-xx`/hàng phiên | ORCH gán chủ (`arch` trong `W21-1`/`W21-2`, ghi vào bảng phiên) trước khi `be` code `W21-2` theo arch §5.4 |

## Delta SHP-001 v0.5.21

Phạm vi: `git diff adc42bc6 23a6d4a4` của `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (header, §6.4 ghi chú S7 + khối `jsonc` + ghi chú cờ, §15.1 Q30, §15.4 v0.5.21, mục đối chiếu `D-534 / D-535`). Lỗi ở đây tính vào P-count của vòng này: #22, #23 (P3).

- **§6.4 S7 + khối cấu hình:** khớp `D-534` (1)–(4) (bind riêng `ShippingHubWorkersOptions`, section `ShippingHub:Workers`, mặc định C# `false`, chỉ Development `true`, log `Warning` khi tắt, một cờ cho mọi worker gồm `SHP-002`, cấp process, không giải R6). Khoá `"Workers"` đặt trong khối "chỉ minh hoạ mặc định Setting", nhưng có chú thích `D-534` + câu S7 "bind riêng", nên không gây nhầm.
- **`RateSyncPeriodSeconds`:** "⬜ đã khai, chưa có job đọc" ở khối + S7, khớp `D-535` (2). Mốc `ShippingHubSettingNames.cs:14`, `:26` ✓; ca `ShippingHubOptionsSettingsDiTests.cs:47` ✓.
- **Hệ quả khi tắt:** gauge `shipping_shipments_pending_submit` phát ở job (`ShipmentSubmitRetryJob.cs:153`) ✓, nên câu "không cập nhật" đúng. `ShipmentSubmitRetryWorker.cs:19` `RunOnStart = true` ✓; `ShippingHubLat2hTests.cs:793` ✓.
- **§15.1 Q30:** `Deferred (D-535)`, chọn (b), hai điều kiện mở lại đúng `D-535` (3), "Không chặn release" đúng (5). ✓
- **Mục đối chiếu:** dòng `D-534 / D-535` trỏ `ShippingHubApplicationModule.cs:52-54` ✓.
- **Còn:** #22 (tên ca mơ hồ), #23 (arch §3.7/§5.4 chưa sửa, chủ việc đổi không có quyết định).

## Không kiểm được

- Vòng G1 **không** đọc lại toàn văn shp-002/shp-001; ngoài phạm vi ORCH chỉ kiểm bằng grep có ghi ở bảng "Đã kiểm".
- Hành vi PostgreSQL với `COMMIT` trên giao dịch đã huỷ (trả `ROLLBACK` không lỗi) **chưa đo**: hook chỉ cho `BEGIN … ROLLBACK`. Kết luận ở #13 dựa trên đường `SaveChanges` của guard (`25P02`, đã đo ở vòng trước), không dựa trên `COMMIT`.
- `ShippingHubWorkersOptions`, worker đối soát/nhặt lại, 3 index mới: chưa có code (kế hoạch `W21-2`). TC-38/TC-40/TC-06 trên PostgreSQL thật là nơi chứng minh.
- Như các vòng trước: sự thật NCC (Q1/Q2) chưa xác minh.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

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

### Vòng 2 (20/11/2026, v0.3): `DOC-OK`, 0 P1 · 2 P2 · 6 P3. Kiểm lại trên v0.4.2 (vòng kiểm nhanh) và v0.4.3 (vòng này)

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
| 28 | đã đóng | P3 | §6.1: 6 nhãn |
| 29 | đã đóng | P3 | `IdempotencyKey.Cua(scope, value)` |

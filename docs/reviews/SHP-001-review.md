# Review code `SHP-001` — 14/12/2026 (N244 · W20-4 · F5) — vòng 2 (cuối)

- Nhánh: `feat/gd3-wp20-ghn`, base `839081f5`.
  - Vòng 1 review ở head `8addd351`.
  - Vòng 2 review ở head `c7c395df`. Diff sửa theo `D-532`: `git diff 6f94ff4f HEAD -- modules src`, khoảng 63 dòng code; commit `6dcc1b68` (code + test) và `c7c395df` (NC-118).
- Diff toàn WP: 174 tệp, +40486/−2013.
  - Sinh máy: migration Designer/Snapshot khoảng 14.4k dòng; `openapi.v1.json`/`schema.d.ts` khoảng 5.3k dòng.
  - Viết tay: BE khoảng 21k dòng (gồm test), FE khoảng 5.9k dòng.
  - Cỡ diff vượt K-04 nhưng đây là chuỗi WP GĐ3 xếp chồng (`D-216`), nên không tính là phát hiện phạm vi.
- Tài liệu đối chiếu:
  - SRS `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` v0.5.20. Mục đã đọc: §1 BR, E1–E10, ADR-04, §5.2, §6.3, §10, §12 dòng 1114, §14 TC-15/TC-57/TC-90, nguồn đơn `D-108`.
  - `docs/features/shipping/SHP-001-arch.md` §3.x, §5.2, mã lỗi.
  - `docs/nhanh/decisions.md`: `D-511`, `D-514`, `D-526`, `D-532`.
  - `docs/tests/SHP-001-testplan.md`: NC-99..NC-118.
- Vai `rev` chỉ đọc, không chạy lại build/test. Số đo cổng lấy từ ORCH/QA.

## Phạm vi theo lát
| Lát | Nội dung | Trạng thái |
|---|---|---|
| A | Domain + invariant | Đã xem: `Shipment`, `ShipmentStateMachine`, `ShipmentAttempts`, `ShipmentFailureMapper`, `ShippingMoney`, `ShippingHubLockKeys`, `ShipmentEnums`, cấu hình EF. |
| B | Application + HTTP | Đã xem: `ShipmentAppService` (tạo/huỷ/đọc; huỷ đọc lại ở vòng 2), `ShipmentSubmitPipeline`, `ShipmentSubmitRetryJob`, `ShipmentController`, `ShipmentRequestBuilder` (vòng 2), map HTTP 0101–0113 (`eCommerceHttpApiHostModule.cs:540-552`, vòng 2).<br>**Chưa đọc thân**: `ShipmentFeeEstimator`, `ShippingCatalogService`, `ShipmentEtoFactory`. |
| C | Adapter GHN, migration, seed, Address/Sales | Đã xem: `GhnCarrierProvider` (gồm 3 nhánh mô phỏng vòng 2), `GhnPayloadMapper` (vòng 2), `CarrierFailureMessageMasker` (vòng 2), `ShippingHubOptions.AllowSimulation`, `appsettings*.json`, migration, seed, `OrderShippingDirectory`.<br>**Chưa đọc thân**: `CarrierAddressCodeDirectory` (mới dò `Change`/`Authorize`). |
| D | FE admin-web | Đã xem: BFF `route.ts`, `lib/correlation.ts`, `lib/api.ts`, `lib/shipping.ts`, chống bấm lặp ở `ShipmentActions`/`CarrierManager`/`RatesImportForm`, `ShipmentAttempts.tsx`, `OrderShipmentPanel.tsx` (dò 3 trạng thái + mã tra cứu ở vòng 2), `RatesTable.tsx` (dò: không có `dangerouslySetInnerHTML`).<br>**Chưa xem**: các trang `shipping/*`, `messages/*.json`, thân `lib/shipping-catalog.ts`. |
| E | Test + negative control | Đã xem: testplan NC-99..NC-118 (có dòng `exit` đỏ→xanh), tên ca `ShippingHubW204BrTests` và `ShippingCarrierSeedConfigKeyTests`, diff csproj, bảng TC-90 (`testplan:982,989`).<br>**Chưa đọc thân ca**: `ShippingHubD532HostTests.cs`, `shp001-w20-3.test.ts`, test host `Lat2f2`/`Lat2h`. |

## Đã kiểm
| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | **Máy trạng thái**: một bảng cạnh duy nhất, chuyển sai NÉM `0105`. `CoTheHuy` fail-closed.<br>**Mapper**: toàn phần, không bao giờ ra `Created` thiếu phí, không bao giờ `Rejected` kèm mã.<br>**Enum**: chỉ thêm ở cuối.<br>**Mã lỗi**: map HTTP đúng arch — `400` cho 0101/0102/0103/0106/0107/0109–0112, `409` cho 0104/0105/0108, `502` cho 0113.<br>**`ShipmentRequestBuilder`**: dựng từ dữ liệu đã lưu trên `Shipment` (snapshot, COD, cân); mọi lỗi cửa mã bọc `0102` + `InnerErrorCode`; thiếu cấp bắt buộc ⇒ `0102`, không gọi cửa mã. Canonical payload bỏ `CorrelationId`; băm SHA-256.<br>**Adapter**: `ClientOrderCode > 50` vẫn kiểm ở đầu `CreateShipmentAsync`, trước nhánh mô phỏng. Retry chỉ cho `Transient`, có trần.<br>**Nợ có chủ (không tính là phát hiện)**: E8 (`D-532` #1, SRS v0.5.20 Q29); `Delivery = null` (`D-514`). |
| B. Tiền, tồn kho, dữ liệu | **Tiền**: `decimal`→`long` không làm tròn (`0111`); 0 `double`/`float`; COD gửi hãng là số nguyên minor unit. Payload chưa xác minh (R3-2): `payment_type_id = 2`, số lượng `Math.Ceiling` — đã ghi rõ ở `GhnPayloadMapper`, là điểm chặn release.<br>**Index**: 8 unique index đều `NULLS NOT DISTINCT`.<br>**Migration**: expand-only; `Down` chỉ xoá 5 bảng mới.<br>**Giao dịch**: ba UoW rời; lời gọi hãng ngoài transaction; outbox chung transaction với lần ghi. Huỷ nay chạy dưới khoá (vòng 2). |
| C. Bảo mật & multi-tenant | **Quyền**: `[Authorize]` cấp class + quyền `Shipping.*` từng method; 0 `[AllowAnonymous]`.<br>**Tenant**: chỉ tắt filter ở `RetryJob.LietKeTenantAsync`, có lý do.<br>**Bí mật**: token chỉ đi vào header lời gọi hãng. Masker che 3 lớp: token đã biết, trường JSON nhạy cảm/PII, chuỗi ≥ 9 chữ số; cắt ở 2000 ký tự. Thông điệp cấu hình chỉ nêu tên khoá.<br>**Log nhánh lệch huỷ** (vòng 2): thông điệp cố định; chỉ có Id, `ProviderCode`, `ProviderTrackingCode`, `CorrelationId`; không có lý do huỷ, SĐT hay token.<br>**BFF**: chỉ chép `X-Correlation-Id` (regex), không lọt `Set-Cookie`, Bearer gắn ở server.<br>**Mô phỏng**: phải bật rõ `AllowSimulation`, chỉ `appsettings.Development.json` bật. |
| D. Test & vận hành | NC-1..NC-118 đỏ→xanh có dòng `exit`. Không có `AddAlwaysAllowAuthorization` trong mã test. TC-15/85/86/88..94 thêm theo `D-532` (đã đọc theo testplan; chưa đọc thân `ShippingHubD532HostTests.cs`). TC-90 chưa assert dòng log `Error` (P3 #10). |

## Phát hiện
| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị | Trạng thái vòng 2 |
|---|---|---|---|---|---|---|
| 1 | Nợ | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:244` | E8/ADR-04 chưa chạy ở production vì Pha 1 luôn ghi `estimatedShippingFee: null`. Vòng 1 xếp P2. | `D-532` #1 chọn (b): nợ có chủ, có điều kiện mở lại (α checkout `WEB-003`/`SAL-002`, β ước tính trước khi tạo) và chủ việc `ba`→`be`/`qa`. SRS v0.5.20 Q29 đã sửa. TC-15 chạy thật qua job/`Draft` gieo sẵn; ca khoá nợ `null`. Không tạo P2 mới: hợp đồng đã sửa cùng PR (K-09). graph: codegraph_explore "ShippingMoney Shipment ... FeeEstimateCacheKey" -> ctor `Shipment` là nơi duy nhất gán. | Mở lại theo `D-532` khi có nguồn "phí tạm tính đã hiển thị". | **Nợ có chủ (chấp nhận)** — hạ từ P2 |
| 2 | P3 | `ShipmentAppService.cs:191` · `ShipmentSubmitRetryJob.cs:417` | So tiền `uocTinh != phiThat` trên `decimal` trần; logic lặp ở 2 nơi. Kết quả đúng (decimal so theo giá trị), chỉ ảnh hưởng log/metric. | Khoá nợ ở `ShippingHubW204BrTests.cs:143`; `D-532` hoãn tới khi mở lại #1. | Gom vào một hàm dùng `Money`/`CompareTo` khi mở lại #1. | Còn mở (P3, nợ) |
| 3 | Đã sửa | `ShipmentAppService.cs:320-410` (`CancelShipmentAsync`) | Huỷ không khoá; hãng đã huỷ mà commit thất bại thì không còn dấu vết. Vòng 1 xếp P2. | Vòng 2 đọc trực tiếp diff:<br>• Lần đọc đầu chỉ để lấy `(TenantId, OrderId)`.<br>• Khoá `ShippingHubLockKeys.ShipmentCreate(dau.TenantId, dau.OrderId)` cùng tham số, cùng thời gian chờ, cùng lỗi bận `eCommerce:Lock:0001` như đường tạo `:134-138`. Khoá `await using` giữ suốt lời gọi hãng và commit.<br>• Đọc lại trong khoá bằng UoW mới không transaction, rồi mới `switch` + `CoTheHuy`; áp cả nhánh `Draft`.<br>• Nhánh lệch: `catch (Exception)` quanh `CommitCancelAsync` → `LogError` thông điệp cố định → nếu là `BusinessException` thì gắn `data.carrierCancelled = true` → `throw;` giữ nguyên mã (`0105` hoặc khác) và stack. Không thêm metric, đúng `D-532`.<br>graph: codegraph_explore "ShipmentAppService ... ShipmentController" -> `CancelAsync` → `CancelShipmentAsync`. | — | **Đã sửa** |
| 4 | Đã sửa | `GhnCarrierProvider.cs` (`GetFeeAsync`/`CreateShipmentAsync`/`CancelShipmentAsync`) · `ShippingHubOptions.cs` · `appsettings.Development.json` | Mô phỏng không có chốt chặn môi trường. Vòng 1 xếp P2. | Cả 3 nhánh `!EnableLiveCalls` nay kiểm `!AllowSimulation` ⇒ `Configuration` + `0101`, 0 HTTP. Create/Cancel có log Warning (chỉ tên cờ); Fee qua `FeeConfigFailure`. `AllowSimulation` mặc định `false`; chỉ `appsettings.Development.json` bật. `ClientOrderCode > 50` vẫn NÉM trước mọi nhánh. | — | **Đã sửa** |
| 5 | P3 | `GhnCarrierProvider.cs` `CallAsync` + `CreateShipmentAsync` | Adapter tự retry lời gọi tạo khi `Transient`. Nếu lần đầu hãng đã tạo thì lần sau báo trùng, không kèm mã ⇒ `TransientFailure`, lặp tới `0108`. Không sai tiền; đúng S17/R3-2. | Đọc trực tiếp. | Cân nhắc không retry trong adapter cho thao tác tạo, hoặc đọc mã/phí trong phong bì báo trùng khi R3-2 xác minh được. | Còn mở (P3) |
| 6 | P3 | `test/eCommerce.Tests/eCommerce.Tests.csproj` | Test tham chiếu project Exe `eCommerce.DbMigrator`. Không phạm M1 (luật cấm `module → app`, không cấm `test → app`). | Diff csproj (`D-531` ⑥(d)). | Về lâu dài chuyển seed contributor ra project thư viện. | Còn mở (P3) |
| 7 | P3 | `ShipmentSubmitRetryJob.cs:357` | Job lấy `Items` từ dòng hàng **hiện tại** của đơn, trong khi COD/cân/snapshot lấy từ `Shipment`. Đơn sửa dòng sau Pha 1 ⇒ danh sách hàng gửi hãng khác lần đầu. | Đọc `ThuLaiAsync`; `ShipmentRequestBuilder.cs:101`. | Ghi rõ vào SRS §3.2 #5, hoặc chụp dòng hàng ở Pha 1. | Còn mở (P3) |
| 8 | P3 | `ShipmentAppService.cs:113-118` (Pha 0) | Prod để `Enabled = true` mà chưa bật đường thật hay mô phỏng ⇒ Pha 0 vẫn qua; mỗi lần bấm tạo sinh 1 `Shipment` đi `Draft→Submitting→SubmitFailed` (attempt `Rejected`/`0101`). Job thử lại tới trần, 0 HTTP. Fail-closed đúng (không có vận đơn giả) nhưng sinh rác và tốn lượt. | Pha 0 chỉ kiểm `opts.Enabled`, không kiểm `EnableLiveCalls \|\| AllowSimulation`. | Kiểm thêm cờ ở Pha 0 ⇒ `0101`, 0 `Shipment` (khuôn `EnsureFromAddressConfigured`). | Mới (P3) |
| 9 | P3 | `apps/admin-web/components/shipping/*` | FE chưa đọc `data.carrierCancelled`. Người dùng thấy lỗi `0105` chung trong khi hãng đã huỷ thật, có thể bấm huỷ lại (sẽ ra `0103`). Vận hành chỉ biết qua log `Error`. | `grep carrierCancelled apps/admin-web` = 0. | Hiện thông điệp "hãng đã huỷ, cần đối soát" khi có cờ này. Thuộc FE, xếp theo `D-69`. | Mới (P3) |
| 10 | P3 | `docs/tests/SHP-001-testplan.md:989` | TC-90 chưa assert dòng log `Error` của nhánh lệch. Vòng 2 đã đọc trực tiếp thân `catch` (#3) và thấy đúng `D-532`. | Ghi chú của testplan. | Thêm assert log (ví dụ `FakeLogger`) để có negative control cho thông điệp cố định. | Mới (P3) |

## Kết luận
**Vòng 2: 0 P1 · 0 P2 · 7 P3** (#2, #5, #6, #7, #8, #9, #10).

- Ba P2 của vòng 1 đã được xử lý:
  - #3 và #4 đã sửa đúng `D-532`.
  - #1 chuyển thành nợ có chủ, đã có trong SRS v0.5.20 và quyết định `D-532`.
- Các P3 không chặn merge.
- Phần chưa đọc hoặc chưa xem ghi ở bảng phạm vi; không phần nào trong đó chạm luồng tiền, quyền hay idempotency đã review.

VERDICT: PASS
P1 = 0

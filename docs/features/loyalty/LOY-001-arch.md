# `LOY-001` — Kiến trúc phần code (WP-31 / `W31-1`)

> Vai **ARCH**, phiên **N222**, chuỗi `gd3-2`, hàng `W31-1` (bước F2), nhánh `feat/gd3-wp31-diem-thuong`.
> Tài liệu này **chỉ thiết kế** phần code của [`loy-001-diem-thuong.md`](./loy-001-diem-thuong.md) (sau đây gọi **SRS**, **v0.12** — bản arch đầu viết theo v0.10).
> **Đồng bộ `D-503` (phiên N229, hàng `W31-4` vòng sửa REV, vai ARCH):** redeem trùng `orderId` ⇒ `0010` (§3.8, §5.3, §6.1); unique ticket thứ 6 + migration thứ hai `Added_LoyAdjustmentRequests_Ticket_Unique` (§1.2, §4, §4.1); thuộc tính UoW action controller đồng bộ app service (§3.8). Mọi `file:dòng` mới đọc ở N229 (`codegraph_explore` trước, `Read` sau); code BE của `D-503` **chưa** viết khi soạn mục này — dòng dẫn là chỗ BE sẽ sửa.
> **Không** code, **không** sinh migration, **không** sửa SRS. Trạng thái duyệt SRS: **tạm duyệt có điều kiện** theo `D-489`
> (code + `migrations add` bảng `Loy*` được; release còn chặn — xem §8.2). Tài liệu `-arch` này cần **tạm duyệt riêng** ở `W31-1` (`D-489` ① (1)).
> Docreview SRS: [`LOY-001-docreview.md`](../../reviews/LOY-001-docreview.md) (vòng 6: `DOC-CHANGES` cho bản arch — 4 P1 · 4 P2 · 8 P3; **lượt sửa thứ 2 này** đóng #1–#11, #14–#16; #12/#13 là SRS, để lần sửa SRS kế).
> Khuôn tài liệu: [`ADDR-003-arch.md`](../address/ADDR-003-arch.md); khuôn module gần nhất: `Promotions` ([`PRO-002-arch.md`](../promotions/PRO-002-arch.md)).
> Quyết định áp dụng: `D-45`, `D-114` (P1/P13/M4), `D-133`, `D-164`…`D-168`, `D-169`, `D-489`, **`D-490`…`D-493`**, `D-494`…`D-502`, **`D-503`**, **`D-504`** ([decisions](../../nhanh/decisions.md)).
>
> **Sửa một lượt theo `D-490`…`D-493` (N222, vai ARCH):** 8 câu `LOY-001-AQ1…AQ8` của bản đầu đã được DEC quyết (TẠM CHỐT); chỗ đổi ghi mã `D-xx` tại chỗ. §9 giữ lịch sử câu hỏi + kết luận.
>
> **Module chủ của mọi bảng/DTO/endpoint/worker dưới đây: `Loyalty`** — trừ chỗ ghi rõ "thay đổi chéo" (`Customers`, `Pos`, `Sales`, `src/`).
> Mọi `file:dòng` đọc trong phiên N222 bằng `codegraph_explore` trước, `Grep`/`Read` sau. Chỗ ghi **"chưa kiểm"** là chưa đọc code — BE đo trước khi dựa vào.
>
> 📄 **Loại tài liệu:** `-arch` là tài liệu bổ trợ, **ngoài** mẫu 16 mục mà `check-feature-doc.ps1 -WP14` áp cho SRS.

graph: `codegraph_explore "ICustomerLedger CustomerLedger KetQuaDaoKhach GhiNhanBanHangAsync DaoBanHangAsync GhiNhanTraHangAsync"` -> cổng ghi sổ khách chỉ có 1 bên gọi là `Pos` (3 đường), Sales **0** lời gọi; `codegraph_explore "OrderStateMachine ChuyenThucHien … IOrderExistenceProbe"` -> `CustomerLedgerPostedAtUtc`/`IOrderExistenceProbe` **chưa có** trong code; `codegraph_explore "SourceKind LoyaltyDiscount …"` -> `ACC-001` chưa có code.

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đã có (đọc từ code)

| Thành phần | Hiện trạng | Bằng chứng |
|---|---|---|
| Module `Loyalty` | **chưa có** (`modules/` có 16 thư mục, không `Loyalty`) | `Glob modules/*/*/*.csproj` (N222) |
| Khuôn module gần nhất | `Promotions`: 4 project `Domain` · `Application.Contracts` · `Application` · `EntityFrameworkCore`; **không** có project `HttpApi` riêng trong `modules/**` (controller `/api/v1` nằm ở `src/eCommerce.HttpApi`) | `modules/Promotions/*`; `PromotionsDomainModule.cs:13-17`; `PromotionsApplicationModule.cs:16-39`; `PromotionsEntityFrameworkCoreModule.cs:10-15` |
| Tham chiếu project của khuôn | `Promotions.Application` → `Domain`, `Contracts`, `shared/eCommerce.Kernel`, `src/eCommerce.Domain.Shared`, `Messaging.Domain` (ngoại lệ có chú thích) | `modules/Promotions/eCommerce.Promotions.Application/eCommerce.Promotions.Application.csproj:9-16` |
| Đăng ký solution | khối `<Folder Name="/modules/Promotions/">` 4 project | `eCommerce.slnx:92-96` |
| DbContext hợp nhất | `OnModelCreating` gọi `ConfigureCustomers` `:416`, `ConfigureSales` `:495`, `ConfigurePos` `:498`, `ConfigurePromotions` `:504` (N222; as-built sau WP-31: `ConfigurePromotions` `:514`, `ConfigureLoyalty` `:517`); outbox/inbox `:431-432` ⇒ `Cus*`/`Ord*`/`Pos*`/`Loy*` cùng **một** DbContext ⇒ 1 UoW = 1 transaction | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:392-433,495-505` |
| Host `[DependsOn]` | một attribute; `PromotionsApplicationModule` ở `:85`, `eCommerceHttpApiModule` `:88` | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:40-89` |
| Cổng ghi sổ khách | `ICustomerLedger` 3 method, **mỗi method trả `Task<bool>`**; không idempotent (cố ý, `D-45` ⑥) | `modules/Customers/eCommerce.Customers.Application.Contracts/IDataScopeResolver.cs:60-88`; `modules/Customers/eCommerce.Customers.Application/CustomerLedger.cs:15-21,37-110` |
| Luật điểm | `GhiNhanMuaHang` ném `0005`/`0018`/`0019`; `DaoGhiNhanMuaHang` kẹp 0, trả `KetQuaDaoKhach` (**ở `Customers.Domain`**, không ở Contracts) | `modules/Customers/eCommerce.Customers.Domain/Customer.cs:454-483,492-513,526` |
| Đọc số dư | `ICustomerDirectory.TimTheoIdAsync` → `CustomerDtoTuEntity.Tu` — **KHÔNG gán `Points`** (cũng không gán `Type`/`LevelId`/`AccumulatedAmount`/`DebtLimit`/`DebtBalance`…) ⇒ `CustomerDto.Points` qua đường này **luôn `0`** hôm nay; chỉ `CustomerAppService.SaoChep` (`:1227`, theo docreview vòng 6, chưa đọc thân) gán. Sửa additive ở `W31-2b` (§3.3 mục B) | `modules/Customers/eCommerce.Customers.Application/CustomerDirectory.cs:39-44,90,100-116`; `CustomerDtos.cs:43,109-124` |
| POS bán | `HoanTat(soDiemSuDung: input.PointsUsed, diemTich: input.PointsEarned)` rồi `GhiNhanBanHangAsync(…, diemTich: hoaDon.PointsEarned, diemSuDung: hoaDon.PointsUsed, …)` | `modules/Pos/eCommerce.Pos.Application/RetailBillAppService.cs:236-244,262-268`; `modules/Pos/eCommerce.Pos.Domain/RetailBill.cs:169-243` (gán `:231-233`) |
| POS huỷ | `Huy(...)` idempotent (`false` ⇒ return sớm) rồi `DaoBanHangAsync(…)` | `RetailBillAppService.cs:295-353` (gọi sổ `:323-329`) |
| POS trả | `TinhTien(…, input.PointsReversed, …)` rồi `GhiNhanTraHangAsync(…, diemThuHoi: phieu.PointsReversed, noGiam: phieu.DebtReductionAmount, …)` | `modules/Pos/eCommerce.Pos.Application/RetailReturnAppService.cs:146-151,183-188`; `modules/Pos/eCommerce.Pos.Domain/RetailReturn.cs:119-187` |
| Điểm → tiền ở POS | hằng `TyLeDiemMacDinh = 1000m` (1 điểm = 1.000 đ), `QuyDoiDiem` | `modules/Pos/eCommerce.Pos.Domain/TinhTienHoaDon.cs:31-32,201-218` |
| DTO client POS | `CreateRetailBillDto.PointsUsed` `:119`, `.PointsEarned` `:122` | `modules/Pos/eCommerce.Pos.Application.Contracts/PosDtos.cs:118-122` |
| FE POS | payload **không** gửi `pointsEarned` (chỉ `pointsUsed`) ⇒ server nhận mặc định `0` | `apps/admin-web/lib/pos.ts:302-327` |
| `Pos.Application` | đã tham chiếu `Customers.Application.Contracts`; `PosApplicationModule` **không** `DependsOn` Customers (hiện thực do host đăng ký) | `modules/Pos/eCommerce.Pos.Application/eCommerce.Pos.Application.csproj:19`; `PosApplicationModule.cs:11-19` |
| Sales `→ Delivered` | `ChuyenThucHien` + tác động kho; **0** lời gọi `ICustomerLedger`; cột `CustomerLedgerPostedAtUtc` **chưa có** (`D-133` chưa thi công) | `modules/Sales/eCommerce.Sales.Application/OrderStatusAppService.cs:61-90`; `modules/Sales/eCommerce.Sales.Domain/Order.cs:370-387` |
| Khuôn cổng nội bộ (không route) | `StockReservationGateway : IStockReservationGateway, ITransientDependency` — **không** kế thừa `ApplicationService`, không `[Authorize]`; cùng khuôn `CustomerLedger : ICustomerLedger, ITransientDependency`, `CustomerDirectory : ICustomerDirectory, ITransientDependency`. ⚠️ **KHÔNG** dùng khuôn `CustomerReturnGateway : ApplicationService` (⇒ `IRemoteService` ⇒ Host tự sinh route không quyền — docreview vòng 6 #1) | `modules/Inventory/eCommerce.Inventory.Application/StockReservationGateway.cs:7-11`; `CustomerLedger.cs:21`; `CustomerDirectory.cs:16-17,28`; phản khuôn `CustomerReturnGateway.cs:12` |
| Idempotency `XC-002` | `IIdempotencyGuard.ThucThiAsync(IdempotencyKey, payloadJson, xuLy)` ở **`Messaging.Domain`** (không có project `Messaging.Contracts`); mã: `PayloadConflict = 0001`, `DangXuLy = 0002` | `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27-34`; `IdempotencyModels.cs:32-37,66`; `MessagingErrorCodes.cs:14,17` |
| Khoá phân tán (khuôn) | `PromotionLockKeys` — không tiền tố `ecommerce:`, host = `"host"` | `modules/Promotions/eCommerce.Promotions.Domain/PromotionLockKeys.cs:9-29` |
| Metric | bảng `eCommerceMetricNames` + `All` (`:162-163`); nhãn `Allowed` `:365-369`; `Forbidden` **đã có** `customerId` `:372-377` | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs` |
| Permission (khuôn) | nhóm `Promotions` `:224-228`; hằng ở `eCommerceConsts.Permissions.Promotions` | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:224-228`; `src/eCommerce.Domain.Shared/eCommerceConsts.cs:371` |
| `CHECK` + `xmin` (khuôn) | `HasCheckConstraint`, `RowVersion().IsRowVersion()` | `modules/Promotions/eCommerce.Promotions.EntityFrameworkCore/PromotionsDbContextModelCreatingExtensions.cs:58,63-74` |
| `EXCLUDE USING gist` (khuôn) | `CREATE EXTENSION IF NOT EXISTS btree_gist` + SQL thô | `src/eCommerce.EntityFrameworkCore/Migrations/20261013012648_Add_Tax_Module.cs:106-123`; `20261126181842_Wp26_VanHanh_BaoCao.cs:164-173` |
| Trigger DB | **0** tiền lệ (`Grep "CREATE TRIGGER"` trong `Migrations/` = 0) | N222 |
| Migration mới nhất | `20261211032958_Add_Addr003_ChuanHoaDiaChi` (N222); as-built WP-31: `20261212003706_Added_Loyalty_Points` (đã đẩy `origin/feat/gd3-wp31-diem-thuong`, đã áp DB dev/CI — `D-503` ② T6) | thư mục `src/eCommerce.EntityFrameworkCore/Migrations/` |
| `ACC-001` (`SourceKind.LoyaltyDiscount`) | **chưa có code** | `codegraph_explore` 0 kết quả (N222) |

**Chưa kiểm trong N222:** `Customers.Application.Contracts.csproj` có tham chiếu `Customers.Domain` không (quyết định chỗ đặt record kết quả đảo — §3.3); (đã trả lời ở `D-491` (3): `RetailReturnLine` lấy giá **trước** chiết khấu — nợ có chủ `Pos`, công thức §3.2 #4 không phụ thuộc); khối map `BusinessException` → HTTP của Host; khuôn `SettingDefinitionProvider` trong module; `test/eCommerce.Tests` dựng DI cho `Pos` thế nào (fake `ICustomerLedger`).

### 1.2 WP-31 phải làm (IN)

1. Module `modules/Loyalty/*` 4 project + đăng ký solution/host/DbContext (§2).
2. 7 bảng `Loy*` trong migration `Added_Loyalty_Points` (as-built `20261212003706`; expand-only, trigger append-only, 5 unique `NULLS NOT DISTINCT`, `EXCLUDE`) **+ migration thứ hai** `Added_LoyAdjustmentRequests_Ticket_Unique` (tên gợi ý, `D-503` Q2; expand-only, chỉ thêm unique NND **thứ 6** `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId`) (§4, §4.1).
3. Cổng `ILoyaltyEarnGateway` (`Loyalty.Application.Contracts`) + hiện thực; thay đổi **additive** `ICustomerLedger` (`G8`) (§3).
4. **CR POS `D-168`**: 3 đường bán/huỷ/trả đi cổng, `modules/Pos/**` **0** lời gọi `ICustomerLedger` (§5.1) — cùng chuỗi, **trước** hàng OPS đẩy `tich-hop/gd3-2`.
5. `ILoyaltyAppService` 9 endpoint SRS §6.1 (+ `GET adjustments`, `D-493`) + controller `/api/v1/loyalty/**` cho FE; permission `eCommerce.Loyalty.*`; 4 Setting; 7 metric; worker hết hạn (mặc định TẮT).
6. **Worker mồ côi `D-164` (3)** `LoyaltyOrphanRedemptionWorker` + cổng đọc **`IOrderExistenceProbe.LocateExistingAsync(IReadOnlyCollection<Guid>)`** khai ở `Sales.Application.Contracts`, hiện thực **chỉ đọc** ở `Sales.Application` (không kiểm quyền, 0 đổi schema `Ord*`) — vì `POST /redeem` có `orderId` ra đời ở WP-31 (`D-490` (1)(b)). Nếu probe buộc vòng tham chiếu project hoặc > ~400 dòng ⇒ BE dừng, hỏi lại DEC (không tự bỏ worker).
7. Màn Web Admin (§10 SRS, bề mặt 2) contract-first.

### 1.3 Ngoài phạm vi (OUT)

- **Đường ghi sổ Sales — chủ WP-30 `SAL-006` (`D-490` (1)(a)):** hook `D-133` `→ Delivered`, cột `OrdOrders.CustomerLedgerPostedAtUtc`, method cổng **B1/B2** (thiết kế giữ sẵn ở §3.1, **chưa** thêm vào interface — chỉ thêm khi có bên gọi), CR `D-167` đóng phiếu trả, `BR-022` (Sales bù `void` trong `catch`). WP-30 **phải** gọi B1/B2, **không** gọi thẳng `ICustomerLedger` (`D-168` (1)). Sales hôm nay 0 lời gọi `ICustomerLedger` (§1.1) ⇒ để ngoài WP-31 **không** tạo lỗ trong sổ lô.
- Hạch toán `SourceKind.LoyaltyDiscount` (`D-166`): `ACC-001` (WP-34) chưa có code. **`D-492` (1):** WP-31 **0** cột tiền, **0** hằng/Setting tỉ lệ quy đổi trong `Loyalty`; `LoyRedemptions.Amount`/`LoyaltyRedemptionDto.amount` là **điểm**; POS giữ `TyLeDiemMacDinh` + `RetailBill.PointsUsedAmount` (snapshot tiền của hoá đơn POS) như hôm nay; snapshot tiền cho `POST /redeem` + chủ tỉ lệ quyết ở `ACC-001`.
- Storefront (bề mặt 1 SRS §10) — `D-06`; ETO consumer (`Notifications`, `Reporting`) — 0 bên nhận hôm nay.
- Backfill lô từ lịch sử POS dev (SRS §11, vùng cấm — người chạy).
- `eCommerce.slnx`/`Directory.Packages.props`: **được** sửa `eCommerce.slnx` ở `W31-2a` (một luồng, `09` §6); **0** gói NuGet mới.

---

## 2. Ranh giới module

```
Host (eCommerce.HttpApi.Host) ──▶ Loyalty.Application (+ [DependsOn] cạnh :85)
src/eCommerce.Web ──▶ Loyalty.Application (+ [DependsOn])   (từ WP-30 W30-2d — D-663; khoá trong tiến trình, worker TẮT, xem SAL-006-arch §2)
src/eCommerce.HttpApi (LoyaltyController /api/v1/loyalty) ──▶ Loyalty.Application.Contracts  (CHỈ ILoyaltyAppService)
src/eCommerce.EntityFrameworkCore ──▶ Loyalty.EntityFrameworkCore  (ConfigureLoyalty + 7 DbSet)
  Loyalty.Application ──▶ Loyalty.Domain, Loyalty.Application.Contracts
                      ──▶ Customers.Application.Contracts      (ICustomerLedger, ICustomerDirectory)
                      ──▶ src/eCommerce.Domain.Shared          (hằng permission — allowlist như Promotions)
                      ──▶ shared/eCommerce.Kernel              (Money, metric, INotificationEvent)
                      ──▶ Messaging.Domain                     (CHỈ namespace eCommerce.Messaging.Idempotency — ngoại lệ có chủ D-490)
                      ──▶ Sales.Application.Contracts          (CHỈ IOrderExistenceProbe — ngoại lệ có chủ D-490)
  Loyalty.Domain      ──▶ ABP Ddd.Domain, shared/eCommerce.Kernel, src/eCommerce.Domain.Shared (khuôn PromotionsDomainModule.cs:13-17)
  Loyalty.EntityFrameworkCore ──▶ Loyalty.Domain
  Loyalty.Application.Contracts ──▶ ABP Ddd.Application.Contracts + shared/eCommerce.Kernel — KHÔNG Domain của ai
Pos.Application   ──▶ Loyalty.Application.Contracts   (MỚI — CR POS D-168; bỏ dùng ICustomerLedger)
Sales.Application ──▶ Sales.Application.Contracts     (hiện thực IOrderExistenceProbe chỉ đọc — W31-2c)
Sales.Application ──▶ Loyalty.Application.Contracts   (✅ đã có từ WP-30 W30-2d, gọi B1/B2; D-490)
```

Không có vòng tham chiếu project: `Loyalty.Application → Sales.Application.Contracts` và (sau này) `Sales.Application → Loyalty.Application.Contracts`; hai project Contracts không tham chiếu nhau.

| # | Luật | Cách giữ |
|---|---|---|
| B1 | `Loyalty` sở hữu 7 bảng `Loy*`, mã `eCommerce:Loyalty:00xx`, khoá `loyalty:*`. **0** FK sang bảng module khác (`CustomerId`, `OrderId`, `RetailBillId` là `Guid` thô). FK **trong** module: `LoyLedgerEntries.AccountId`, `LoyCreditLots.AccountId`/`SourceLedgerEntryId`, `LoyRedemptions.AccountId`, `LoyConsumptions.RedemptionId`/`CreditLotId`, `LoyAdjustmentRequests.AccountId` → `Restrict`. `RuleId` **không** FK (SRS §5.1) | test reflection quét `HasOne` trỏ entity ngoài `eCommerce.Loyalty` = 0 |
| B2 | `Loyalty` **không** tham chiếu `Sales.Domain`/`Sales.Application`, `Pos.*`, `Customers.Domain`, `Customers.Application`, Host/HttpApi/`src/eCommerce.Domain`/`src/eCommerce.Application`. **Hai ngoại lệ có chủ `D-490` (2)**, chỉ ở `Loyalty.Application.csproj` (chú thích "ngoại lệ B2 có chủ — `D-490`", khuôn `Promotions.Application.csproj:13-16`): (i) `Messaging.Domain` — chỉ namespace `eCommerce.Messaging.Idempotency` (`IIdempotencyGuard`, `IdempotencyKey`, kết quả guard), **không** `EventCoverage`, **không** `[DependsOn(MessagingDomainModule)]`; (ii) `Sales.Application.Contracts` — chỉ kiểu `IOrderExistenceProbe`. `Loyalty.Domain`/`.Application.Contracts`/`.EntityFrameworkCore` **0** tham chiếu Messaging/Sales. Thêm namespace/kiểu thứ ba ⇒ dòng `D-xx` mới | TC kiến trúc mới (khuôn `SalesModuleKienTrucTests`, chưa kiểm dòng): quét `.csproj` + `using` trong `modules/Loyalty/**`, liệt kê **đích danh** 2 ngoại lệ (đúng 1 namespace Messaging, đúng 1 kiểu Sales, chỉ trong `Loyalty.Application`) |
| B3 | `Pos`/`Sales` gọi vào **chỉ** qua `ILoyaltyEarnGateway` (không app service, không HTTP) — `D8`, `D-168` ⑥(a) | `TC-52` (Pos), `TC-51` (Sales, khi có hàng Sales): 0 `using eCommerce.Loyalty.Domain`, 0 lời gọi `ICustomerLedger` |
| B4 | `ICustomerLedger` chỉ còn **một** bên gọi cho điểm: hiện thực cổng trong `Loyalty.Application` | `TC-52` + quét `modules/**` ngoài `Customers`/`Loyalty` = 0 lời gọi |
| B5 | Mọi entity có `DbSet` trên `eCommerceDbContext` (7 `DbSet`) | test khuôn `TC11_PHAI_co_DbSet…` |
| B6 | `LoyaltyApplicationModule` `[DependsOn(LoyaltyDomainModule, LoyaltyApplicationContractsModule, AbpDddApplicationModule, AbpBackgroundWorkersModule, AbpDistributedLockingModule, AbpEventBusModule)]` — **không** `DependsOn` `CustomersApplicationModule` (khuôn chú thích `PosApplicationModule.cs:14-18`); `PosApplicationModule` cũng **không** `DependsOn` Loyalty.Application | khởi động Host thật sau W31-2b (skill M5/M6) |
| B7 | Mọi bảng `IMultiTenant` (`TenantId uuid NULL`), đọc/ghi qua filter ABP; **0** `IgnoreQueryFilters()` | quét mã |

**Vi phạm ranh giới hiện có: 0. Vi phạm mới: 0.** Ngoại lệ có chủ: **2** (`D-490` (2)) — `Loyalty.Application → Messaging.Domain` (chỉ `eCommerce.Messaging.Idempotency`; SRS `D12` ghi `Messaging.Contracts` không tồn tại — BA sửa theo `D-493` (2)(b)) và `Loyalty.Application → Sales.Application.Contracts` (chỉ `IOrderExistenceProbe`); cả hai có test ranh giới liệt kê đích danh. **Không** dựng project `Messaging.Contracts`.

---

## 3. Hợp đồng

### 3.1 `ILoyaltyEarnGateway` (`Loyalty.Application.Contracts`, namespace `eCommerce.Loyalty`)

Không phải app service, **không** route HTTP (docreview vòng 6 #1):

- Hiện thực **`public class LoyaltyEarnGateway : ILoyaltyEarnGateway, ITransientDependency`** — **không** kế thừa `ApplicationService`/`IApplicationService`/`IRemoteService` (khuôn `StockReservationGateway.cs:11`, `CustomerLedger.cs:21`). Cần logger/clock/guid ⇒ inject `ILogger<>`, `IClock`, `IGuidGenerator` qua ctor.
- Lưới 2: **`[RemoteService(IsEnabled = false)]`** trên interface `ILoyaltyEarnGateway` **và** trên lớp hiện thực (khuôn `IVoucherRedemptionService.cs:12` — theo docreview vòng 6, chưa đọc).
- Test reflection mới (`W31-2b`): mọi kiểu **cụ thể** trong assembly `eCommerce.Loyalty.Application` **và** `eCommerce.Pos.Application` hiện thực `IRemoteService` phải có `[Authorize]` cấp class **hoặc** `[RemoteService(IsEnabled = false)]` (không chỉ quét `*AppService` như `TC-17`); `LoyaltyEarnGateway` **không** hiện thực `IRemoteService`; `tools/route-check.ps1` không có route chứa `loyalty-earn-gateway`.
- Nợ ngoài phạm vi cho ORCH: `CustomerReturnGateway`/`PosStockGateway` kế thừa `ApplicationService` có thể đang lộ route (docreview vòng 6 #1, chưa đo) — không sửa ở WP-31.

Không `[Authorize]` trên cổng. Quyền đã kiểm ở app service gọi (`Pos.Sell`/`Pos.Void`/`Pos.Return`, sau này `Orders.*`). Gọi **trong UoW chứng từ**; mọi lỗi **ném** ⇒ rollback chứng từ (fail-closed). Tiền/điểm `decimal`; điểm làm tròn **xuống** 2 chữ số (`BR-007`). Chọn **method tường minh theo loại chứng từ** (SRS :414 để arch chọn "3 method hoặc 1 + kind"): giữ nguyên chữ ký 8 tham số của `D-167` cho Sales, POS có method riêng cùng dáng ⇒ **không** đổi chữ ký đã chốt.

| # | Method | Bên gọi | Trong cổng (cùng UoW) | Trả |
|---|---|---|---|---|
| A1 | `Task<KetQuaDiemBanLe> GhiNhanDiemHoaDonBanLeAsync(GhiNhanDiemBanLeInput input)` | `Pos` — `RetailBillAppService.CreateAsync` (thay `:262-268`) | `CustomerId = null` ⇒ trả 0, **0** ghi. Ngược lại: lấy/tạo `LoyaltyAccount` (`Active`, khoá `Account`); nếu `DiemSuDung > 0` ⇒ khoá `Redeem`, số dư khả dụng (Σ lô chưa hết hạn) < yêu cầu ⇒ **`0001`**, tạo `LoyRedemption(RetailBillId, Applied)` + `LoyConsumptions` FIFO; tính `DiemTich = Floor2(TienHang × EarningRate)` theo rule hiệu lực tại `OccurredAtUtc` (không có ⇒ **`0002`**); đọc `PointsTruoc` qua `ICustomerDirectory.TimTheoIdAsync` (sau sửa §3.3 B); gọi `ICustomerLedger.GhiNhanBanHangAsync(customerId, tienHang, diemTich, diemSuDung, noTang, nguon)` **đúng 1 lần — kể cả khi `DiemTich <= 0`** (tiền tích luỹ/nợ/tiêu vẫn phải vào sổ khách); ghi `Redeem` (−) nếu có tiêu; **`DiemTich > 0` ⇒ ghi `Earn` (+) + 1 lô; `DiemTich <= 0` ⇒ KHÔNG ghi `Earn`, KHÔNG tạo lô** (CHECK `Earn > 0`, `OriginalAmount > 0`; SRS `0013`) — docreview vòng 6 #3; `BalanceAfter` = `Points` đọc lại; `Points sau ≠ LamTron(PointsTruoc + DiemTich − DiemSuDung)` ⇒ **`0014`** (bán không kẹp vì `GhiNhanMuaHang` ném khi âm) | `KetQuaDiemBanLe(decimal DiemTich, decimal DiemSuDung, Guid? RedemptionId, Guid? EarnEntryId)` — `EarnEntryId = null` khi `DiemTich <= 0` |
| A2 | `Task<KetQuaHuyDiemBanLe> HuyDiemHoaDonBanLeAsync(HuyDiemBanLeInput input)` | `Pos` — `RetailBillAppService.VoidAsync` (thay `:323-329`) | đọc `Earn` của hoá đơn (`E`, snapshot; **không có `Earn` ⇒ `E = 0`**) + `LoyRedemption` theo `RetailBillId` (không có ⇒ đã tiêu = 0, bỏ bước `VoidRedeem`); **`E_còn = E − Σ \|AmountDelta\|` của các `Reversal(ReferenceType = RetailReturn, ReferenceId ∈ input.RetailReturnIds)`** (huỷ sau trả một phần không đảo lại phần đã thu — docreview vòng 6 #5); `HuyDiemBanLeInput.RetailReturnIds` (`IReadOnlyCollection<Guid>`, rỗng khi chưa có phiếu trả) do Pos tự đọc `PosRetailReturns` theo `RetailBillId` (dữ liệu của chính Pos — Loyalty **không** đọc bảng `Pos*`, B2); 0 schema (`D-495`, docreview vòng 7 #1); gọi **một** lần `ICustomerLedger.DaoBanHangCoKetQuaAsync(tienHang, diemTich = E_còn, diemSuDung = đã tiêu, noGiam)` lấy `DiemDaDao` (luôn gọi khi có `customerId`, kể cả `E_còn = 0` và đã tiêu = 0 — tiền tích luỹ/nợ phải đảo); `Applied → Voided` + 1 `VoidRedeem` (+đã tiêu) hoàn **đúng** các lô theo `LoyConsumptions` (`BR-016`); rồi `Reversal` = `−(DiemDaDao + đã tiêu)` giảm lô theo `D-167` (3) — ghi **khi `E_còn > 0`** (kẹp ⇒ có thể `0` + `Warning`, CHECK `Reversal <= 0` cho phép); `E_còn = 0` ⇒ 0 `Reversal` — thứ tự `D-168` (5). ⚠️ `tienHang`/kho của huỷ-sau-trả vẫn đảo toàn phần ở Pos (lỗi có sẵn, `RetailBill.Huy` không kiểm `ReturnedQuantity`) — nợ có chủ `Pos`, ghi cùng nợ `D-491` (3) | `KetQuaHuyDiemBanLe(decimal DiemDaDao, decimal DiemTieuHoanLai)` |
| A3 | `Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangBanLeAsync(Guid? customerId, Guid retailBillId, Guid retailReturnId, decimal T, decimal V, decimal vTruoc, decimal tienHangTra, decimal noGiam, string nguon)` — **9 tham số** (`D-491` (2)) | `Pos` — `RetailReturnAppService.CreateAsync` (thay `:183-188`) | như B2 (gồm tách điểm/sổ khách bên dưới) nhưng: `E` từ `Earn(ReferenceType = RetailBill, ReferenceId = retailBillId)` (**không có ⇒ `E = 0`** — gồm mọi hoá đơn bán **trước** cutover); `T`/`V`/`vTruoc` do Pos tính **theo dòng** (§3.2 mục 4); gửi sổ khách `GhiNhanTraHangCoKetQuaAsync(tienHangTra = phieu.GoodsAmount, diemThuHoi, noGiam, nguon)` — **khác B2** (B2 dùng `V − V_trước`) để giữ công thức `AccumulatedAmount` của `D-45` ②; khoá nghiệp vụ `…:Reverse:{retailBillId}:{retailReturnId}`; unique `(TenantId, RetailReturn, retailReturnId, Reversal)` | `KetQuaDaoDiem(decimal DiemThuHoi, decimal DiemDaDao)` |
| B1 | `Task<KetQuaDiemDonHang> GhiNhanDiemDonHangAsync(Guid? customerId, Guid orderId, decimal tienHang, decimal diemSuDung, decimal noTang, string nguon)` | `Sales` — hàm `→ Delivered` của `D-133` (**WP-30 `SAL-006`**, `D-490`) | như A1, `ReferenceType = Order`; idempotent ở **bên gọi** (`OrdOrders.CustomerLedgerPostedAtUtc`), unique `LoyLedgerEntries` là lớp 2 | như A1 |
| B2 | `Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangAsync(Guid? customerId, Guid orderId, Guid returnId, decimal T, decimal V, decimal vTruoc, decimal noGiam, string nguon)` | `Sales` — đóng phiếu trả (`SAL-006` `BR-023`, CR `D-167`) | **đúng** `D-167` (1)–(5): thiếu tham số ⇒ `0008`; `T<0 ∨ V<V_trước ∨ V>T` ⇒ `0015`; **tách hai phần (docreview vòng 6 #4):** (i) **phần điểm** — `E<=0 ∨ T<=0` ⇒ `diemThuHoi = 0`, **0** `Reversal`, **0** giảm lô + log `Information`; ngược lại `diemThuHoi = Floor2(E×V/T) − Floor2(E×V_trước/T)`; (ii) **phần sổ khách** — `GhiNhanTraHangCoKetQuaAsync(tienHangTra = V−V_trước, diemThuHoi, noGiam nguyên, nguon)` **luôn** gọi **đúng 1 lần** khi có `customerId` (kể cả no-op điểm) ⇒ `AccumulatedAmount`/`DebtBalance` vẫn giảm; rồi (nếu `diemThuHoi > 0`) 1 `Reversal = −DiemDaDao` + giảm lô gốc trước rồi FIFO | `KetQuaDaoDiem` |

**Quy tắc chung của cổng:**

- B1/B2 **thiết kế xong, chỉ thêm vào interface khi có bên gọi thật** (bài học #3) — WP-30 thêm (`D-490`). ✅ Đã có từ WP-30 `W30-2d`; các chỗ khác trong tài liệu này ghi "chưa thêm" là hiện trạng lúc WP-31. A1–A3 có bên gọi ở CR POS (`W31-2b`).
- Điểm **server tính**; cổng **không** nhận `diemTich`/`diemThuHoi` từ ngoài (`D-168` (3)). `DiemSuDung` POS là **ý định của khách** (số điểm muốn dùng) — hợp lệ làm đầu vào, cổng kiểm số dư khả dụng.
- Tài khoản tạo **lười** ở lần cổng đầu tiên cho khách (`LoyaltyAccount.Active`, unique `(TenantId, CustomerId)` chặn đua; `23505` ⇒ đọc lại). `Suspended`/`Closed` ⇒ **`0009`** cho cả cộng và tiêu (SRS `TC-08`) ⇒ **chặn hoá đơn POS** — rủi ro R5.
- Hằng `ReferenceType` (chuỗi, `LoyaltyConsts.ReferenceTypes`, độ dài 64): `Order`, `RetailBill`, `RetailBillVoid`, `OrderReturn` (= «phiếu trả» của `D-167`), `RetailReturn`, `Redemption`, `CreditLot` (Expire), `Adjustment`. Chuỗi ⇒ thêm giá trị **không** cần migration.
- DTO kết quả là `sealed record` trong Contracts; 0 kiểu Domain lộ ra.
- **Bất biến "một lời gọi sổ khách":** mỗi lời gọi A1/A2/A3 (và B1/B2) có `customerId` gọi `ICustomerLedger` **đúng 1 lần**, bất kể phần điểm có no-op hay không; phần điểm (bút toán/lô) chỉ ghi khi số điểm > 0 (trừ `Reversal = 0` do kẹp theo `D-167`).
- Ca unit bắt buộc (`W31-2b`, docreview vòng 6 #3/#4/#5): (a) rule `EarningRate = 0` ⇒ hoá đơn có khách **thành công**, 0 `Earn`, 0 lô, sổ khách gọi 1 lần; (b) hoá đơn 0 đ có khách (chiết khấu 100 %) ⇒ như (a); (c) trả hàng hoá đơn **không có `Earn`** có nợ ⇒ `NoDaGiam = DebtReductionAmount`, `AccumulatedAmount` giảm `GoodsAmount`, 0 `Reversal`; (d) huỷ hoá đơn sau một phiếu trả đã thu `x` điểm (Pos truyền `RetailReturnIds = [returnId]`) ⇒ đảo `E − x`, Σ thu hồi = `E`, Σ lô = trạng thái trước hoá đơn (khi không kẹp).
- Đã áp vào SRS từ v0.10 (`D-494`, §9.1 S1–S3; còn nguyên ở v0.12): Basic Flow bước 2 / `BR-003` (nhánh `DiemTich <= 0`), A2 SRS (no-op chỉ phần điểm), A6 (huỷ sau trả dùng `E_còn`).

### 3.2 Đổi phía `Pos` (CR `D-168`, hàng `W31-2b`)

1. `RetailBillAppService` (ctor `:55-71`): thay `ICustomerLedger soKhach` bằng `ILoyaltyEarnGateway`. `CreateAsync`: `HoanTat(..., diemTich: 0m, ...)` (bỏ `input.PointsEarned` `:242`) → ghi hoá đơn/dòng/thanh toán → `GhiNhanDiemHoaDonBanLeAsync(new(hoaDon.CustomerId, hoaDon.Id, tienHang: hoaDon.Subtotal − hoaDon.DiscountTotal, diemSuDung: hoaDon.PointsUsed, noTang: hoaDon.DebtAmount, nguon: $"POS:{hoaDon.Number}", occurredAtUtc: at))` → `hoaDon.GanDiemTich(ketQua.DiemTich)` (**method domain mới** của `RetailBill`, chỉ gọi một lần sau `HoanTat`, `< 0` ⇒ ném) → xuất kho như cũ. Nhánh idempotent `:176-205` **không** gọi cổng (giữ đúng chú thích `CustomerLedger.cs:17-19`).
2. `CungNoiDung` `:471-485` **không** đổi (so `TotalPayment`, `PointsEarned` không vào tiền). **Chốt `D-491` (1):** client gửi `PointsEarned ≠ 0` **và** khác `ketQua.DiemTich` ⇒ **bỏ qua + log `Information` có cấu trúc** (`RetailBillId`, `ClientBillId`, giá trị client, giá trị server), **không** ném, **không** metric mới; cùng luật cho `CreateRetailReturnDto.PointsReversed` (log có `RetailReturnId`, `RetailBillId`, giá trị client, giá trị server). Giữ trường DTO, **không** đổi OpenAPI (khuôn `D-143`). `PointsUsed` vẫn là ý định tiêu hợp lệ — cổng A1 kiểm số dư ⇒ `0001`. Ca unit bắt buộc: client gửi `PointsEarned = 999` ⇒ hoá đơn **thành công**, `RetailBill.PointsEarned` = số server, sổ khách nhận số server; client gửi `PointsReversed = 999` ⇒ phiếu trả thành công, sổ theo server.
3. `VoidAsync`: sau `Huy(...) == true` gọi `HuyDiemHoaDonBanLeAsync(new(hoaDon.CustomerId, hoaDon.Id, tienHang, noGiam: hoaDon.DebtAmount, nguon: $"POS-HUY:{hoaDon.Number}", retailReturnIds: idsPhieuTra))` thay `:323-329` — `idsPhieuTra` = Id mọi `PosRetailReturns` có `RetailBillId = hoaDon.Id` (Pos tự đọc), để cổng tính `E_còn` (§3.1 A2, `D-495`).
4. `RetailReturnAppService.CreateAsync` (`D-491` (2)): **chụp** `ReturnedQuantity_i` của mọi `RetailBillLine` gốc **sau khi nạp `dongHoaDon` (`RetailReturnAppService.cs:70`) và TRƯỚC `foreach (input.Lines)` (`:97`)** cho `V_trước`; chụp lại **sau khi `foreach` kết thúc (`:142`)** cho `V` (chụp trong vòng `CongTra` `:112-133` là sai — từ dòng yêu cầu thứ 2 `V_trước` đã gồm phần vừa trả; docreview vòng 6 #10); `TinhTien(..., pointsReversed: 0m, ...)` (bỏ `input.PointsReversed` `:150`); sau khi lưu phiếu/kho/nợ, tính bằng **một** hàm thuần của Pos:
   - `f_i(q) = Math.Round(Amount_i × q / Quantity_i, 2, MidpointRounding.AwayFromZero)` — `Amount_i` = thành tiền dòng sau chiết khấu dòng (đặt bởi `HoanTat`, `RetailBill.cs:193-197`);
   - `T = Σ f_i(Quantity_i)`; `V = Σ f_i(ReturnedQuantity_i sau phiếu)`; `V_trước = Σ f_i(ReturnedQuantity_i trước phiếu)`.
   **Không** dùng `Subtotal − DiscountTotal`, **không** dùng `GoodsAmount` cho `T`/`V`; chiết khấu tổng bỏ khỏi **cả hai** vế. Tính chất: `0 ≤ V_trước ≤ V ≤ T`; trả hết ⇒ `V = T` ⇒ Σ thu hồi = `E` (`D-165` (2)) ⇒ `0015` chỉ còn bắt lỗi thật. Gọi `GhiNhanDaoDiemTraHangBanLeAsync(customerId, billId, returnId, T, V, vTruoc, tienHangTra: phieu.GoodsAmount, noGiam: phieu.DebtReductionAmount, nguon: $"POS-TRA:{phieu.Number}")`, rồi `phieu.GanDiemThuHoi(ketQua.DiemDaDao)` (method domain mới) để `RetailReturnDto.PointsReversed` hiện số thật.
   Ca unit bắt buộc (`D-491` ⑥, hàng `W31-2b`): (i) hoá đơn chiết khấu **dòng** trả hết qua 2 phiếu ⇒ Σ thu hồi = `E`, 0 `0015`; (ii) hoá đơn chiết khấu **tổng** trả hết ⇒ như (i); (iii) dòng SL lẻ `decimal(18,3)` trả 3 lần ⇒ `V` đơn điệu, `V ≤ T`; (iv) client `PointsEarned = 999`/`PointsReversed = 999` ⇒ thành công, sổ theo server; cộng `TC-53` (Integration).
   📌 Phát hiện ngoài phạm vi (`D-491` (3), **không** sửa ở WP-31): `RetailReturnLine.UnitPriceSnapshot = dongGoc.UnitPrice` (giá trước chiết khấu) ⇒ `GoodsAmount`/tiền hoàn có thể > số khách đã trả khi có chiết khấu — nợ có chủ của `Pos`; công thức trên không phụ thuộc `GoodsAmount`.
5. `Pos.Application.csproj`: thêm tham chiếu `Loyalty.Application.Contracts`; **giữ** tham chiếu `Customers.Application.Contracts` (`IDataScopeResolver` vẫn dùng, `RetailBillAppService.cs:53`).
6. Test Pos hiện có (`test/eCommerce.Tests/Pos/Wp06PosApiHopDongTests.cs`, `Wp06PosBanLeTests.cs`) đổi sang giả lập `ILoyaltyEarnGateway`; **số ca không giảm**.

### 3.3 Đổi phía `Customers` (additive, `G8`, chủ `Customers`/`CUS-001`) — **chốt `D-490` (3)**

Cổng cần **số thực đã đảo** cho cả huỷ (A2) và trả (A3/B2); hiện `DaoBanHangAsync`/`GhiNhanTraHangAsync` trả `Task<bool>` (`IDataScopeResolver.cs:77-78,86-87`) và `KetQuaDaoKhach` nằm ở `Customers.Domain` (`Customer.cs:526`).

Thiết kế khuyến nghị (additive thật, 0 đổi chữ ký cũ): thêm vào `ICustomerLedger`

```csharp
Task<KetQuaDaoSoKhach?> DaoBanHangCoKetQuaAsync(Guid? customerId, decimal tienHang, decimal diemTich,
    decimal diemSuDung, decimal noGiam, string nguon);          // null ⇔ khách vãng lai
Task<KetQuaDaoSoKhach?> GhiNhanTraHangCoKetQuaAsync(Guid? customerId, decimal tienHangTra, decimal diemThuHoi,
    decimal noGiam, string nguon);
public sealed record KetQuaDaoSoKhach(decimal DiemDaDao, decimal TienDaDao, decimal NoDaGiam);   // Contracts
```

Hiện thực = thân hiện tại của `CustomerLedger.cs:62-110` trả `ketQua` thay `true`; 2 method `bool` cũ gọi method mới rồi `!= null`, **không** gắn `[Obsolete]` (tránh warning mới). **Không** đổi kiểu trả tại chỗ (`D-490` (3)). Gỡ 2 method cũ = thay đổi phá huỷ hợp đồng liên module ⇒ cần dòng `D-xx` + **người**, không làm ở WP-31 (§4.1).

**B. `ICustomerDirectory` trả đúng `Points` (docreview vòng 6 #2, đã xác minh `CustomerDirectory.cs:100-116`):** `CustomerDtoTuEntity.Tu` hiện **không** gán `Points` ⇒ cổng đọc `0`, `GET balance` trả `0`, đối soát luôn lệch. Sửa **additive** ở `W31-2b` (chủ `Customers`/`CUS-001`, 0 đổi chữ ký, 0 schema): `Tu` gán `Points` **bắt buộc**, cùng các trường WP-07 đang thiếu mà `CustomerDto` đã khai (`Type`, `LevelId`, `AccumulatedAmount`, `DebtLimit`, `DebtBalance`, `VuotHanMucNo`, `SaleStaffId`, `ReferrerId`, `TaxCode`, `Birthday` — `CustomerDtos.cs:36-59`) theo **cùng** cách `CustomerAppService.SaoChep` (`:1227`) đang gán — gom về **một** hàm (đúng chú thích "MỘT chỗ chuyển entity" `CustomerDirectory.cs:93-99`). `LevelName` cần tra bảng cấp ⇒ **để `null`** ở đường directory (ghi chú), không thêm truy vấn. Unit `Customers` mới: "directory trả đúng `Points`/`AccumulatedAmount`/`DebtBalance`". Bên đọc hiện có (`Sales`: `DonHangAppService`, `CheckoutAppService`, `CuaKiemKhachGiaoDich`) chỉ nhận **thêm** trường ⇒ không đổi hành vi. **Không** cần SRS-delta (SRS §6.1 "đọc qua `ICustomerDirectory`" đúng sau sửa). Đường lùi: revert một hàm.

### 3.4 `ILoyaltyAppService` (`[Authorize]` cấp class, không policy; mọi method `[Authorize(<hằng>)]` — khuôn `D-471`)

| Method | `/api/app/loyalty/…` (ABP) | `/api/v1/loyalty/…` (controller `src/eCommerce.HttpApi`) | Permission | Ghi |
|---|---|---|---|---|
| `GetBalanceAsync(Guid customerId)` | `GET balance` | `GET balance?customerId=` | `Loyalty.View` | `balance` = `CustomerDto.Points` (qua `ICustomerDirectory` **sau sửa §3.3 B** — hôm nay trả `0`); `expiringSoon`; **không** `debt` (`D-114` P13). Tham số `customerId` cho admin — BA thêm vào SRS §6.1 ở `W31-1` (`D-493` (2)(c)) |
| `GetLedgerAsync(GetLoyaltyLedgerInput)` | `GET ledger` | `GET ledger` → `ApiPage<LoyaltyLedgerEntryDto>` | `Loyalty.View` | `OccurredAtUtc` giảm dần |
| `PreviewAsync(PreviewRedeemDto)` | `POST preview` | `POST preview` | `Loyalty.View` | không side effect |
| `RedeemAsync(RedeemPointsDto)` | `POST redeem` + header `Idempotency-Key` | — (**không** mở v1: bên gọi là hệ thống) | `Loyalty.Redeem` | thiếu header ⇒ `0006`; `IIdempotencyGuard` scope `loyalty:redeem`; `[UnitOfWork(isTransactional: false)]` (`LoyaltyAppService.cs:334-337`); `orderId` đã có lô tiêu (mọi trạng thái) ⇒ **`0010`** 409 (`D-503` Q1, §3.8) |
| `VoidAsync(Guid id, VoidRedeemDto)` | `POST redemptions/{id}/void` | — | `Loyalty.Redeem` | khoá `…:Void:{redemptionId}`, UoW `requiresNew` (`D-164`) |
| `AdjustAsync(AdjustPointsDto)` | `POST adjust` | `POST adjust` | `Loyalty.Adjust` | `reason`+`ticketId` bắt buộc (`0017`); idempotency `LoyaltyAdjustment:{t}:{c}:{ticketId}` (guard, TTL) **+ lưới DB không hạn** `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` (`D-503` Q2, §3.8); ngưỡng Setting trống ⇒ luôn `PendingApproval`; app service `[UnitOfWork(isTransactional: false)]` (`LoyaltyAppService.cs:345-348`) ⇒ action v1 **phải** mang cùng thuộc tính (`D-503` Q3) |
| `ApproveAdjustmentAsync(Guid id)` | `POST adjustments/{id}/approve` | `POST adjustments/{id}/approve` | `Loyalty.Adjust.Approve` | `Approved → Applied` ghi **đúng 1** `Adjust` (+ tạo lô / − giảm lô, `D-167` A5); sai ⇒ `0016` |
| `RejectAdjustmentAsync(Guid id, RejectAdjustmentDto)` | `POST adjustments/{id}/reject` | như trái | `Loyalty.Adjust.Approve` | `Rejected` cuối |
| `GetReconciliationAsync(Guid? customerId)` | `GET admin/reconciliation` | `GET reconciliation` | `Loyalty.View` | `pointsFromDirectory` (`ICustomerDirectory` **sau sửa §3.3 B**) vs `pointsFromLots` (gồm lô hết hạn chưa quét) |
| `GetAdjustmentsAsync(...)` (**thêm**) | `GET adjustments` | `GET adjustments` | `Loyalty.Adjust` | SRS §10 "Tab yêu cầu chờ duyệt" cần; BA thêm vào §6.1 ở `W31-1` (`D-493` (2)(c)) |

Method ghi là `virtual` (audit). Route thật in bằng `tools/route-check.ps1` trước khi FE dựa vào. FE chỉ gọi v1 qua `schema.d.ts` (`D-33`).

### 3.5 Permission (`eCommerceConsts.Permissions.Loyalty`, provider cạnh `:224-228`)

`Default` (nhóm) · `View` · `Redeem` · `Adjust` · `Adjust.Approve` · `Expire` (chỉ `client_credentials` job, không gán người). Side: mặc định `Both`. 0 `[AllowAnonymous]`. Mọi route mới vào ma trận 200/401/403; `TC-17`/`TC-18` reflection.

### 3.6 Mã lỗi

`LoyaltyErrorCodes` ở `Loyalty.Domain`, đúng SRS §6.2 `0001…0017` (`0007` giữ chỗ, **không** phát; `0008`/`0013`/`0014` không lộ HTTP). Map HTTP thêm vào khối map của Host (vị trí **chưa kiểm**). Mã trùng khoá idempotency khác payload là **`eCommerce:Messaging:0001`** (giá trị ở `MessagingErrorCodes.cs:14`) — SRS §6.2/`TC-15` đã sửa ở v0.9 (`D-493` (2)(a)). **Cách lấy mã trong code (docreview vòng 6 #14):** `MessagingErrorCodes` ở namespace `eCommerce.Messaging` — **ngoài** ngoại lệ B2 (chỉ `eCommerce.Messaging.Idempotency`) ⇒ **CẤM** `using eCommerce.Messaging`; mã lấy từ **`IdempotencyOutcome.ErrorCode`** (`IdempotencyModels.cs:106-109`): `XungDotPayload` ⇒ `throw new BusinessException(outcome.ErrorCode!)`; `DangXuLy` ⇒ `409` với `outcome.ErrorCode`.

`0010` (`InvalidRedemptionTransition`) phát thêm cho `redeem` trùng `orderId` (mọi trạng thái lô cũ — `D-503` Q1, SRS v0.12 §6.2); **0** mã mới. Nhánh "adjust trùng ticket khác nội dung" phát lại `Messaging:0001` **ngoài** guard (không có `IdempotencyOutcome`) — lấy từ hằng `LoyaltyConsts.MaXungDotPayloadMessaging` (`D-504`, §3.8 (d) mục 4).

### 3.7 Sự kiện (ETO) — luật E1

Hỏi E1: mất ETO có mất thông tin DB không có không? **Không** — `LoyLedgerEntries` (append-only, cùng transaction) là nguồn. ⇒ `LoyaltyPointsEarnedEto`, `LoyaltyPointsRedeemedEto`, `LoyaltyPointsReversedEto`, `LoyaltyPointsExpiringSoonEto` là **thông báo**, gắn `INotificationEvent` (`shared/eCommerce.Kernel/Events/INotificationEvent.cs`), **không** fail-closed theo `IEventCoverageProbe` (0 consumer hôm nay ⇒ chỉ `Warning` lúc boot). Phát `PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true)`. **Không** dùng ETO để đổi số dư (`D-45`/`D-168`). Trường theo SRS §7.1; `AggregateVersion` = số bút toán của tài khoản. ETO làm ở lát cuối BE (`W31-2c`), không chặn lát khác.

### 3.8 Vòng sửa REV `W31-4` — `D-503` Q1/Q2/Q3 (0 đổi chữ ký hợp đồng, 0 route mới, 0 đổi `schema.d.ts`)

Module chủ mọi thay đổi dưới: **`Loyalty`** (+ `src/eCommerce.HttpApi` cho thuộc tính action). Bên gọi không đổi: `redeem` = hệ thống (route ABP `/api/app/loyalty/redeem`), `adjust` = FE qua v1.

**(a) Tên ràng buộc — một hằng, đặt ở `Loyalty.Domain`.** Writer ở `Loyalty.Application` **không** tham chiếu `Loyalty.EntityFrameworkCore` (`eCommerce.Loyalty.Application.csproj:12-25`), nên hằng tên index hiện ở `LoyaltyDbContextModelCreatingExtensions.cs:26-39` (`UxRedemptionOrder` `:34`) không dùng được từ writer. Đặt **giá trị** ở `LoyaltyConsts` (`Loyalty.Domain`, ví dụ `LoyaltyConsts.IndexNames.UxRedemptionOrder` + `.UxAdjustmentTicket`), hằng phía EF **trỏ vào** hằng Domain ⇒ đúng "một nơi gõ chuỗi" (`D-503` ① Q1). `Loyalty.Domain` không phụ thuộc gì mới.

**(b) Nhận diện `23505` theo tên — không tham chiếu Npgsql.** `Loyalty.Application` hôm nay **0** tham chiếu Npgsql và đọc `SqlState` bằng reflection (`LoyaltyAccountResolver.cs:87-103`); khuôn có cả `ConstraintName`: `AddressNormalizationAppService.cs:380-394` (`DbException.SqlState` + `GetType().GetProperty("ConstraintName")`). Một hàm thuần nội bộ `Loyalty.Application` (ví dụ `LoyaltyWriteSupport.LaTrungTheoTen(Exception, string tenIndex)`, đi `InnerException` ≤ 10 lớp, so `ViPhamRangBuocDb.LaViPhamDuyNhat(sqlState)` `ViPhamRangBuocDb.cs:509` **và** `ConstraintName == tenIndex`, `StringComparison.Ordinal`) — **CẤM** thêm `PackageReference Npgsql` vào `Loyalty.Application` (giữ module trung lập provider, B2). Unit `TC-55`: đúng tên ⇒ `true`; tên khác / `SqlState` khác / exception không có thuộc tính ⇒ `false`.

**(c) Q1 — `redeem` trùng `orderId` ⇒ `0010`** (`LoyaltyRedemptionWriter.cs` `RedeemTrongGiaoDichAsync` `:162-247`):

1. Lưới 1 — **sau** khi giành khoá `Redeem` (`:173-175`) và **trước** mọi đọc/ghi khác (`:177`): `FindAsync(r => r.OrderId == input.OrderId)` (filter tenant mặc định, **không** lọc khách; `RedeemPointsDto.OrderId` là `Guid` bắt buộc — `LoyaltyWriteDtos.cs:21`) ⇒ có ⇒ `throw new BusinessException(LoyaltyErrorCodes.InvalidRedemptionTransition)` + `from` = trạng thái lô cũ, `to = Applied`, `orderId`. 0 ghi sổ khách/lô/bút toán.
2. Lưới 2 — hai **khách khác nhau** cùng `orderId` đua (khoá theo khách không chặn): `catch (Exception ex) when (LaTrungTheoTen(ex, IndexNames.UxRedemptionOrder))` đặt **trước** `catch … LaXungDotDuLieu` (`:243`) ⇒ ném cùng `0010`. Vi phạm xảy ra ở `uow.SaveChangesAsync()` `:220` (trong `try`) ⇒ UoW đã hỏng, **không** đọc lại trong UoW đó (thông báo `0010` không cần `from` chính xác ở nhánh này — ghi `from = "unknown"` hoặc bỏ, BE chọn, unit chốt).
3. `catch … LaLoiTieuDiem` (`:237`) không bắt `0010` (chỉ nhóm thiếu điểm) — BE xác nhận bằng unit.
4. Phát lại cùng `Idempotency-Key` trong TTL ⇒ guard trả kết quả cũ (không đổi); quá TTL / khoá khác ⇒ `0010` 409, **không** `500`. Đơn đã `Voided` muốn tiêu lại ⇒ bên gọi dùng `OrderId` **mới** (`D-164` (2)).
5. `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt:319` sửa lý do cho đúng (app kiểm trước trong khoá `Redeem`; `23505` theo tên ⇒ `0010`).

**(d) Q2 — adjust trùng ticket, lưới DB không hạn** (`LoyaltyAdjustmentWriter.cs` `TaoYeuCauTrongGiaoDichAsync` `:159-208`, insert `:183-185`):

1. Unique `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` (§4) — `TicketId` `NOT NULL` (`LoyaltyDbContextModelCreatingExtensions.cs:199`), `CustomerId` `NOT NULL`, chỉ `TenantId` có thể `NULL` ⇒ **bắt buộc NND** (A4/M7).
2. `catch (Exception ex) when (LaTrungTheoTen(ex, IndexNames.UxAdjustmentTicket))` đặt **trước** `catch … LaXungDotDuLieu` (`:204`). `using var uow` khai **trong** `try` (`:167`) ⇒ tới `catch` UoW cũ đã dispose; mở UoW **mới** (`requiresNew: true`, chỉ đọc) đọc yêu cầu theo `(CustomerId, TicketId)`.
3. So nội dung: bảng không lưu `PayloadHash` ⇒ `decimal.Compare(Amount, input.Amount) == 0` **và** `Reason` (sau `Trim`, như `:108`) bằng nhau (`Ordinal`). Bằng ⇒ trả `LoyaltyAdjustmentRequestDto` cũ (`ToDto`, `LoyaltyWriteSupport.cs:46-60`), **0** bút toán. Khác ⇒ ném `eCommerce:Messaging:0001` (409, SRS E2).
4. **Lấy mã `Messaging:0001` ở nhánh này — chốt `D-504`** (đóng `LOY-001-AQ9`). Không có `IdempotencyOutcome` (lỗi ném ngoài guard) và B2 cấm `using eCommerce.Messaging` (`MessagingErrorCodes` ở namespace `eCommerce.Messaging` — `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/MessagingErrorCodes.cs:1,14`; §3.6, `eCommerce.Loyalty.Application.csproj:18-20`). Thiết kế:
   - `be` thêm **một** hằng `public const string MaXungDotPayloadMessaging = "eCommerce:Messaging:0001";` vào `modules/Loyalty/eCommerce.Loyalty.Domain/LoyaltyConsts.cs` (chú thích: bản sao có chủ của `MessagingErrorCodes.PayloadConflict`, chỉ cho nhánh lỗi ngoài guard, giá trị khoá bằng test — `D-504`). **Không** đặt trong `LoyaltyErrorCodes` (dải đó chỉ mang tiền tố `eCommerce:Loyalty:`).
   - `LoyaltyAdjustmentWriter`: nhánh `23505` theo tên `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` + **khác** nội dung ⇒ `throw new BusinessException(LoyaltyConsts.MaXungDotPayloadMessaging).WithData("ticketId", …)`. Nhánh lỗi **trong** guard giữ nguyên `IdempotencyOutcome.ErrorCode` (`LoyaltyAdjustmentWriter.cs:138-143`; `LoyaltyRedemptionWriter` không đổi).
   - **0** sửa Host: map `409` có sẵn theo **giá trị** chuỗi (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:527`, theo `D-504`). 0 mã lỗi mới, 0 chạm module Messaging, **không** nới ngoại lệ B2 `D-490` (2).
   - `be` sửa chú thích `modules/Loyalty/eCommerce.Loyalty.Domain/LoyaltyErrorCodes.cs:11-12` ("lấy từ `IdempotencyOutcome.ErrorCode`") ⇒ thêm "… hoặc `LoyaltyConsts.MaXungDotPayloadMessaging` khi lỗi ngoài guard (`D-504`)".
   - Test (`test/eCommerce.Tests/Loyalty/`, khuôn `AddressModuleKienTrucTests` TC27): (i) `Assert.Equal(MessagingErrorCodes.PayloadConflict, LoyaltyConsts.MaXungDotPayloadMessaging)`; (ii) quét `modules/Loyalty/**/*.cs`: **0** tệp chứa token `MessagingErrorCodes` (hằng `const` bị nội tuyến nên test phản chiếu không thấy — phải quét nguồn); (iii) cùng tập: chuỗi `"eCommerce:Messaging:` (có nháy kép mở) **chỉ** ở `LoyaltyConsts.cs`. Negative control: đổi hằng sang `…:0002` ⇒ (i) đỏ.
   - Lùi: 1 hằng + 3 ca test, 0 schema, 0 tham chiếu project.
5. Kết quả trả từ trong `xuLy` của guard ⇒ guard lưu đúng kết quả cũ cho khoá `LoyaltyAdjustment:{t}:{c}:{ticketId}` (cùng khoá, cùng payload) — nhất quán với nhánh `LaPhatLai` `:149-154`.

**(e) Q3 — UoW action controller ↔ app service.** `LoyaltyAppService.AdjustAsync` có `[UnitOfWork(isTransactional: false)]` (`LoyaltyAppService.cs:345-348`) nhưng action `LoyaltyController.AdjustAsync` (`src/eCommerce.HttpApi/Controllers/LoyaltyController.cs:83-86`) **không** ⇒ trên route v1, UoW ambient do bộ lọc UoW của ABP MVC mở cho `POST` (transactional mặc định) có trước; interceptor app service **tham gia** UoW sẵn có nên thuộc tính trên app service mất tác dụng ⇒ bản ghi guard không commit sớm, hai request song song cùng ticket không thấy nhau (review `LOY-001-review.md` #3, `D-503` Q3). Sửa: thêm `[UnitOfWork(isTransactional: false)]` (`Volo.Abp.Uow`) lên action đó. Rà 7 action còn lại: hôm nay chỉ `AdjustAsync` trỏ method có thuộc tính này (`RedeemAsync` `:334-337` cũng có nhưng **không** mở v1). Sửa chú thích `LoyaltyAppService.cs:330-333` nêu cả route v1. **Không** đổi `IdempotencyGuard` tự mở UoW (chạm mọi bên gọi guard — ngoài WP-31, cần `arch` riêng). Chặn tái phát: `TC-58` reflection trong `test/eCommerce.Tests/Loyalty/LoyaltyAppServiceKienTrucTests.cs`.

**Đường lùi (A8):** (c) gỡ khối kiểm trước + `catch` trong 1 tệp writer; (d)/(e) xem §4.1 (migration) và xoá 1 thuộc tính trên action. Không cờ tính năng (thay đổi chỉ siết, không mở hành vi mới).

---

## 4. Schema & migration

**Hai** migration EF sinh (SRS v0.12 §11), mỗi migration **một chủ** = `be` của hàng đó: (1) **`Added_Loyalty_Points`** — hàng `W31-2a`, as-built `20261212003706_Added_Loyalty_Points.cs`, đã merge vào nhánh WP + đẩy `origin` + áp DB dev/CI ⇒ **CẤM sửa** (M4); (2) **`Added_LoyAdjustmentRequests_Ticket_Unique`** (tên gợi ý, `D-503` Q2) — hàng `W31-4` vòng sửa REV, **expand-only**: `Up` **chỉ** `CreateIndex` unique `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` (`NULLS NOT DISTINCT`), `Down` **chỉ** `DropIndex`; **0** SQL xoá/sửa dòng, **0** `ALTER` bảng khác; snapshot chỉ đổi đúng index này. Mapping trong `LoyaltyDbContextModelCreatingExtensions.ConfigureLoyalty`, gọi **một lần** trong `ConfigureCommerce` — as-built `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:517`, cạnh `ConfigurePromotions` `:514` (số `:504` của N222 là trước WP-31). Tên index ≤ 63 byte. Điểm `numeric(18,2)`, `EarningRate numeric(18,6)`, thời điểm `timestamptz` (`…Utc`). Enum lưu `int` + `CHECK in (…)`, chỉ thêm cuối dải (`D-17`). `RowVersion` = `xmin` (`IsRowVersion`, khuôn `PromotionsDbContextModelCreatingExtensions.cs:58`).

| Bảng (entity, kiểu ABP) | Cột (đúng SRS §5.2) | Ràng buộc / index |
|---|---|---|
| `LoyAccounts` (`LoyaltyAccount : FullAuditedAggregateRoot<Guid>, IMultiTenant`) | `TenantId`, `CustomerId`, `Status int`, `RowVersion` | **`UX_LoyAccounts_TenantId_CustomerId`** `NULLS NOT DISTINCT`; `CK_LoyAccounts_Status` `in (0,1,2)`; **0** cột số dư |
| `LoyLedgerEntries` (`LoyaltyPointLedgerEntry : CreationAuditedAggregateRoot<Guid>`, 0 setter public) | `AccountId`, `CustomerId`, `EntryType int`, `AmountDelta`, `BalanceAfter`, `ReferenceType varchar(64)`, `ReferenceId varchar(128)`, `RuleId uuid?`, `OccurredAtUtc`, `Note varchar(512)` | **`UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType`** `NULLS NOT DISTINCT`; `IX_LoyLedgerEntries_TenantId_AccountId_OccurredAtUtc`; `CK_LoyLedgerEntries_EntryType` `in (0..5)`; `CK_LoyLedgerEntries_Sign`: `Earn/VoidRedeem > 0`, `Redeem/Expire < 0`, `Reversal <= 0`, `Adjust <> 0`; **trigger** `LoyLedgerEntries_AppendOnly` |
| `LoyCreditLots` (`LoyaltyPointCreditLot : Entity<Guid>`/`BasicAggregateRoot<Guid>`, `IMultiTenant`) | `AccountId`, `SourceLedgerEntryId`, `OriginalAmount`, `RemainingAmount`, `EarnedAtUtc`, `ExpiresAtUtc?` + **`xmin`** (không cột thật) | **`UX_LoyCreditLots_SourceLedgerEntryId`**; `IX_LoyCreditLots_TenantId_ExpiresAtUtc_Remaining` (job); `IX_LoyCreditLots_AccountId_Fifo` `(AccountId, ExpiresAtUtc, EarnedAtUtc, Id) WHERE "RemainingAmount" > 0`; `CK_LoyCreditLots_Amount`: `"OriginalAmount" > 0 AND "RemainingAmount" >= 0 AND "RemainingAmount" <= "OriginalAmount"` |
| `LoyRedemptions` (`LoyaltyRedemption : FullAuditedAggregateRoot<Guid>`) | `AccountId`, `CustomerId`, `Amount`, `Status int`, `IdempotencyKey varchar(256)`, `OrderId?`, `RetailBillId?`, `AppliedAtUtc`, `VoidedAtUtc?`, `OrphanCheckedAtUtc?`, `BalanceAfter`, `RowVersion` | **`UX_LoyRedemptions_TenantId_IdempotencyKey`** `NULLS NOT DISTINCT`; **`UX_LoyRedemptions_TenantId_OrderId`** `NULLS NOT DISTINCT WHERE "OrderId" IS NOT NULL`; **`UX_LoyRedemptions_TenantId_RetailBillId`** `NULLS NOT DISTINCT WHERE "RetailBillId" IS NOT NULL`; `IX_LoyRedemptions_Orphan` `(TenantId, AppliedAtUtc) WHERE "Status" = 1 AND "OrderId" IS NOT NULL AND "OrphanCheckedAtUtc" IS NULL`; `CK_LoyRedemptions_Status` `in (0..3)`; `CK_LoyRedemptions_Amount` `> 0`; `CK_LoyRedemptions_MotNguon`: `NOT ("OrderId" IS NOT NULL AND "RetailBillId" IS NOT NULL)` |
| `LoyConsumptions` (`LoyaltyPointConsumption : Entity<Guid>, IMultiTenant`) | `RedemptionId`, `CreditLotId`, `Amount` | **`UX_LoyConsumptions_RedemptionId_CreditLotId`**; `CK_LoyConsumptions_Amount` `> 0` |
| `LoyProgramRules` (`LoyaltyProgramRule : FullAuditedAggregateRoot<Guid>`) | **đúng 10 cột** SRS (không `ChannelCode`) | `CK_LoyProgramRules_Window` `"EffectiveTo" IS NULL OR "EffectiveTo" > "EffectiveFrom"`; `CK_LoyProgramRules_Values` (`EarningRate >= 0`, `MinRedeemAmount >= 0`, `MaxRedeemPercentOfOrder between 0 and 100`, `PointExpiryDays IS NULL OR > 0`); **`EX_LoyProgramRules_Tenant_Window`** `EXCLUDE USING gist (COALESCE("TenantId", '00000000-0000-0000-0000-000000000000'::uuid) WITH =, daterange("EffectiveFrom", "EffectiveTo", '[)') WITH &&) WHERE ("IsActive" AND NOT "IsDeleted")` (bảng `FullAudited` xoá mềm — rule đã xoá mềm không được chặn rule mới; docreview vòng 6 #16) — **`COALESCE` bắt buộc**: `NULL = NULL` không bằng ⇒ thiếu nó thì chạy 1 tenant (`TenantId NULL`) ràng buộc **mất tác dụng im lặng** (cùng họ lỗi A4); BE đối chiếu khuôn `Add_Tax_Module.cs:106-123` |
| `LoyAdjustmentRequests` (`LoyaltyAdjustmentRequest : FullAuditedAggregateRoot<Guid>`) | đúng SRS (+ `TicketId varchar(64) NOT NULL` — BA thêm vào SRS §5.2/§11 ở `W31-1`, `D-493` (2)(d); thiếu ⇒ `0017`) | `CK_LoyAdjustmentRequests_Amount` `<> 0`; `CK_LoyAdjustmentRequests_Status` `in (0..4)`; `IX_LoyAdjustmentRequests_TenantId_Status_CreationTime`; **`UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId`** `(TenantId, CustomerId, TicketId)` `NULLS NOT DISTINCT` — **migration thứ hai** (`D-503` Q2): chống trùng ticket **không hạn** thời gian (ticket đã dùng, kể cả yêu cầu `Rejected` ⇒ cần ticket mới — SRS v0.12 §7.3) |

**Đủ 6 unique `NULLS NOT DISTINCT`** (docreview vòng 6 #6; thứ 6 theo `D-503` Q2) — 5 cái đầu trong migration `Added_Loyalty_Points`, cái thứ 6 trong migration thứ hai:

| Index | Bộ lọc | Cách khai báo |
|---|---|---|
| `UX_LoyAccounts_TenantId_CustomerId` | — | EF: `HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique().AreNullsDistinct(false).HasDatabaseName(...)` (API Npgsql; **chưa có tiền lệ** trong repo — BE đọc migration sinh ra phải có `NULLS NOT DISTINCT`; không có ⇒ thay bằng `migrationBuilder.Sql` như dòng dưới) |
| `UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType` | — | như trên (`AreNullsDistinct(false)`, kiểm migration) |
| `UX_LoyRedemptions_TenantId_IdempotencyKey` | — | như trên |
| `UX_LoyRedemptions_TenantId_OrderId` | `WHERE "OrderId" IS NOT NULL` | **SQL thô** `CREATE UNIQUE INDEX … NULLS NOT DISTINCT WHERE …` (EF không sinh NND kèm bộ lọc — chú thích `CustomersDbContextModelCreatingExtensions.cs:72-73`); khuôn `20261125193330_Add_Addr002_CarrierSyncRuns.cs:87-93`, `20261013024226_Fix_NullableTenantId_UniqueIndexes.cs` |
| `UX_LoyRedemptions_TenantId_RetailBillId` | `WHERE "RetailBillId" IS NOT NULL` | SQL thô như trên |
| `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` (**migration thứ hai**) | — (không bộ lọc: `CustomerId`/`TicketId` `NOT NULL`) | EF: `HasIndex(x => new { x.TenantId, x.CustomerId, x.TicketId }).IsUnique().HasDatabaseName(<hằng §3.8 (a)>)` + annotation NND theo **khuôn as-built của module** `HasAnnotation(NullsDistinctAnnotation, false)` (`LoyaltyDbContextModelCreatingExtensions.cs:41-47` — khoá chuỗi `Npgsql:NullsDistinct`, module không tham chiếu Npgsql; migration as-built sinh `.Annotation("Npgsql:NullsDistinct", false)`, `20261212003706_Added_Loyalty_Points.cs:207`). BE đọc migration sinh ra phải có annotation này; **không** SQL thô |

Cộng thêm (SQL thô): `CREATE EXTENSION IF NOT EXISTS btree_gist`; `EXCLUDE`; function `loy_ledger_entries_append_only()` `RAISE EXCEPTION 'LoyLedgerEntries là append-only'` + trigger `LoyLedgerEntries_AppendOnly BEFORE UPDATE OR DELETE … FOR EACH ROW`. `Down()` drop trigger + function trước bảng. Test bất biến liệt kê **đích danh 9 tên** (8 unique + 1 exclude — docreview vòng 6 #15; +1 theo `D-503` Q2): 6 tên NND ở bảng trên + `UX_LoyCreditLots_SourceLedgerEntryId` + `UX_LoyConsumptions_RedemptionId_CreditLotId` + `EX_LoyProgramRules_Tenant_Window`; với 6 tên NND kiểm `pg_index.indnullsnotdistinct = true`; tổng NND toàn schema `test/eCommerce.IntegrationTests/PostgreSqlSchemaTests.cs:236-241` **126 → 127** (chú thích liệt kê tên mới); `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` thêm tên index mới + lý do (app bắt `23505` theo tên, §3.8 (d)); chèn trùng khi `TenantId IS NULL` bị chặn (`D3`/M8), chạy trên PostgreSQL thật (`test/eCommerce.IntegrationTests`).

⚠️ ABP `FullAudited`/soft-delete: `LoyLedgerEntries` dùng `CreationAudited` (không `IsDeleted`, không `LastModification*`) để `UpdateAsync` của ABP không đụng — trigger sẽ ném nếu có đường nào ghi đè.

### 4.1 Kế hoạch migration và đường lùi

| Bước | Việc | Ai / hàng |
|---|---|---|
| Expand | `dotnet ef migrations add Added_Loyalty_Points` — **chỉ** `CREATE` 7 bảng + index/check/exclude/trigger; **0** `ALTER` bảng module khác (POS/Customers **không** đổi schema) — **đã xong** (as-built `20261212003706`) | `be` `W31-2a`, một chủ migration |
| Expand 2 (`D-503` Q2) | Sửa model (§4 hàng `LoyAdjustmentRequests`) rồi `dotnet ef migrations add Added_LoyAdjustmentRequests_Ticket_Unique` — `Up` **chỉ** `CreateIndex` unique NND, `Down` **chỉ** `DropIndex`; có `.Designer.cs`; **không** đụng `20261212003706_Added_Loyalty_Points.cs` (M4); **không** chèn SQL tự xoá trùng | `be` `W31-4` vòng sửa REV, **một chủ migration** (luồng FE/QA không chạy `migrations add`) |
| Sinh lại `schema.sql` (cùng commit migration 2) | DB integration **không** chạy migration: `test/eCommerce.IntegrationTests/PostgreSqlSchemaFixture.cs:33-37` đọc `Assets/schema.sql` rồi thực thi vào container mới ⇒ chỉ thêm migration mà không sinh lại tệp thì DB test **thiếu** index (TC-56/TC-57/`PostgreSqlSchemaTests` đỏ hoặc xanh giả). `be` sinh lại `test/eCommerce.IntegrationTests/Assets/schema.sql` bằng `dotnet ef migrations script` (cùng khuôn lần trước — tệp hiện dừng ở `20261212003706_Added_Loyalty_Points`, `schema.sql:5126`), **cùng commit** với migration thứ hai; kiểm tệp mới có `CREATE UNIQUE INDEX "UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId" … NULLS NOT DISTINCT` và dòng `__EFMigrationsHistory` của migration 2; diff tệp chỉ thêm đúng phần đó. **Negative control (khớp SRS `TC-57`):** xoá `CreateIndex` khỏi migration mới **và** sinh lại `schema.sql` ⇒ TC-57 (a)/(c) **đỏ**; khôi phục ⇒ **xanh**. **Không** dùng "gỡ `HasIndex`" (DB test dựng từ `schema.sql`, gỡ model không đổi DB ⇒ không đỏ được) | `be` (sinh + kiểm) · `qa` (negative control, ghi testplan) |
| Kiểm trước áp (`D-503` Q2 (c)) | Trên DB dev **dùng chung**, trước khi áp: `psql` **chỉ đọc** `SELECT "TenantId","CustomerId","TicketId", count(*) FROM "LoyAdjustmentRequests" GROUP BY 1,2,3 HAVING count(*) > 1;` — kỳ vọng **0 nhóm**, ghi số vào testplan; bảng có dòng ⇒ **`pg_dump`** trước (người, `D-75`/M9; đường dẫn dump vào handover). **Fail-closed:** có nhóm trùng ⇒ `CREATE UNIQUE INDEX` tự thất bại ⇒ **dừng**, không xoá/sửa dòng (sửa dữ liệu = vùng cấm), ghi tệp `LOY-001-blocked.md` trong thư mục inbox của `docs` + hỏi người. DB Testcontainers của integration luôn mới ⇒ **riêng bước kiểm trùng + `pg_dump` này** không cần trên DB test (DB test vẫn **phải** có index mới — xem hàng "Sinh lại `schema.sql`") | `be` (SELECT) + người (`pg_dump`) |
| Migrate | **Không** backfill (0 điểm production — SRS §11); dev reset | — |
| Áp DB | `DbMigrator` binary mới (skill M5) — agent **không** `dotnet ef database update` (`D-75`/M6); **trước khi áp vào DB dev có dữ liệu: `pg_dump`** (người — `D-75`/V3), ghi đường dẫn dump vào handover `W31-2a` (migration 1) / handover vòng sửa REV `W31-4` (migration 2); sau áp kiểm `__EFMigrationsHistory` có migration 2 + `pg_index.indnullsnotdistinct = true` cho index mới | người + `be` |
| Contract | không có trong WP-31. Gỡ 2 method `bool` cũ của `ICustomerLedger` (§3.3) là thay đổi phá huỷ hợp đồng liên module ⇒ **cần dòng `D-xx` + người** (`D-490` (3)) | sau release, người duyệt |

**Đường lùi (A8):** (1) chưa vào `main` ⇒ bỏ commit/nhánh; (2) đã áp DB dev ⇒ `Down()` xoá trigger/function/7 bảng — an toàn khi 0 điểm thật; có điểm ⇒ xuất `LoyLedgerEntries` ra tệp trước (SRS §11); (3) CR POS và đăng ký module Loyalty **revert cùng nhau** (POS cũ gọi `ICustomerLedger` lại chạy được vì 2 method cũ còn — đó là lý do chọn additive §3.3); **không** có cờ "POS ghi điểm không lô" (`D-168` cấm); (4) migration thứ hai (`D-503` Q2 ④): chưa áp ⇒ `dotnet ef migrations remove`; đã áp DB dev, trước merge `main` ⇒ người đưa DB về migration trước (`20261212003706_Added_Loyalty_Points`) rồi `remove`; sau merge ⇒ migration **mới** `DropIndex` + gỡ `catch` `23505` ở `LoyaltyAdjustmentWriter` (§3.8 (d)) + schema test 127 → 126. Gỡ index **không** mất dữ liệu (chỉ mất lưới chống trùng không hạn; guard TTL vẫn còn).

---

## 5. Luồng

### 5.1 POS bán (A1) — một UoW của `CreateAsync`

`idempotent ClientBillId` → ca → `HoanTat(diemTich 0)` → insert hoá đơn/dòng/thanh toán → **cổng A1** [khoá `Account` (lười) → nếu tiêu: khoá `Redeem` + double-check số dư khả dụng → `LoyRedemption` + `Consumption` + bút toán `Redeem`] → rule tại `at` → `Floor2` → `ICustomerLedger.GhiNhanBanHangAsync` (1 lần; `0018`/`0019`/`0005` ném) → `Earn` + lô → `BalanceAfter` == `Points` đọc lại → `GanDiemTich` → xuất kho → commit → nhả khoá. Lỗi ở bất kỳ bước ⇒ rollback cả hoá đơn, kho, điểm, lô.

### 5.2 POS huỷ (A2) và trả (A3)

Huỷ: `Huy() == true` → cổng A2 (khoá `Redeem` vì giảm lô) → `E_còn = E − Σ|Reversal RetailReturn|` (không `Earn` ⇒ `E = 0`) → `DaoBanHangCoKetQuaAsync` (**luôn** 1 lần khi có khách) → `VoidRedeem` (nếu có tiêu) + `Reversal` (nếu `E_còn > 0`) → nhập kho. Trả: chụp `ReturnedQuantity` trước/sau `CongTra` → phiếu + dòng + kho + giảm nợ → Pos tính `T`/`V`/`V_trước` theo dòng (§3.2 mục 4, `D-491`) → cổng A3 (khoá `Redeem` + khoá nghiệp vụ `Reverse`) → `diemThuHoi = (E<=0 ∨ T<=0) ? 0 : Floor2(E×V/T) − Floor2(E×V_trước/T)` → `GhiNhanTraHangCoKetQuaAsync(tienHangTra = phieu.GoodsAmount, diemThuHoi, noGiam)` (**luôn** 1 lần khi có khách — hoá đơn bán trước cutover vẫn giảm nợ/tích luỹ) → `GanDiemThuHoi` → nếu `diemThuHoi > 0`: `Reversal = −DiemDaDao` + giảm lô (lô gốc của hoá đơn trước, rồi FIFO `ExpiresAtUtc NULLS LAST, ExpiresAtUtc, EarnedAtUtc, Id`; `Σ lô < DiemDaDao` ⇒ về 0, `Critical` + gauge, không ném).

### 5.3 HTTP `redeem`/`void`/`adjust`

`redeem`: header → `IIdempotencyGuard.ThucThiAsync(IdempotencyKey.Cua("loyalty:redeem", key), payload, …)` → trong xử lý: khoá `Redeem` → **đã có lô tiêu cho `orderId` (mọi trạng thái) ⇒ `0010`** (`D-503` Q1; lưới 2 `23505` theo tên `UX_LoyRedemptions_TenantId_OrderId` ⇒ `0010`, §3.8 (c)) → guard `Pending → Applied` → `ICustomerLedger.GhiNhanBanHangAsync(customerId, 0, 0, amount, 0, "LOY-REDEEM:{id}")` → `Redeem` + `Consumption`. `XungDotPayload` ⇒ ném `outcome.ErrorCode` (= `Messaging:0001`, không `using eCommerce.Messaging` — §3.6); `DangXuLy` ⇒ `409`. `adjust` (tạo yêu cầu, `D-503` Q2/Q3): action v1 + app service cùng `[UnitOfWork(isTransactional: false)]` → guard `LoyaltyAdjustment:{t}:{c}:{ticketId}` → UoW `requiresNew` insert yêu cầu → `23505` theo tên `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` ⇒ UoW **mới** đọc yêu cầu cũ: cùng `Amount`+`Reason` ⇒ trả cũ, 0 bút toán; khác ⇒ `Messaging:0001` (§3.8 (d)). `void`: UoW mới `requiresNew`, khoá `Void`, `Applied → Voided`, `ICustomerLedger.DaoBanHangCoKetQuaAsync(…, diemSuDung = amount)`, hoàn lô theo `Consumption`. `adjust (+)`: `GhiNhanBanHangAsync(…, diemTich = amount, …)` + `Adjust` `AmountDelta = +amount` + 1 lô; `adjust (−)` (docreview vòng 6 #7): khoá `Redeem` → `DaoBanHangCoKetQuaAsync(…, diemTich = |amount|)` → **`AmountDelta = −DiemDaDao`** (số **thực** sau kẹp, không số danh nghĩa) + giảm lô đúng `DiemDaDao`; `DiemDaDao < |amount|` ⇒ log `Warning`; **`DiemDaDao = 0`** (khách hết điểm) ⇒ **không** ghi bút toán `Adjust` (giữ CHECK `Adjust <> 0`), yêu cầu vẫn chuyển `Applied` (`AppliedAtUtc` đặt) + log `Warning` "điều chỉnh âm không trừ được điểm nào" — **không** ném (tránh `500` lỗi DB không mã). Ca unit `W31-2c`: `Points = 0`, duyệt `Adjust(−30)` ⇒ `Applied`, 0 bút toán, 0 lô đổi; `Points = 10`, `Adjust(−30)` ⇒ `AmountDelta = −10`, Σ lô giảm 10. Ngoại lệ `DiemDaDao = 0` của "chỉ `Applied` ghi đúng một `Adjust`" đã áp vào SRS từ v0.10 (`D-494`, §9.1 S4; còn nguyên ở v0.12).

### 5.4 Worker

| Worker | Khuôn | Mặc định | Khoá / idempotency | UoW |
|---|---|---|---|---|
| `LoyaltyExpiryWorker` (1 lần/ngày) | `PromotionsApplicationModule.cs:34-39` (`AddBackgroundWorkerAsync`) | **TẮT**: chỉ xử lý tenant có rule hiệu lực `PointExpiryDays > 0` (seed `NULL` ⇒ 0 việc); thêm cờ vận hành `Loyalty:Workers:Enabled` (appsettings, khuôn `PromotionOptions` `PromotionsApplicationModule.cs:28`) mặc định `false` | `loyalty:expire-job:{tenant}:{yyyy-MM-dd}` `SkipIfBusy` + log + `loyalty_expiry_job_skipped_total`; idempotency `LoyaltyExpire:{t}:{kỳ}`; unique `(…, CreditLot, lotId, Expire)` lưới 2 | `requiresNew` **mỗi khách** (khoá `Redeem` của khách khi giảm lô) |
| `LoyaltyOrphanRedemptionWorker` (`D-164` (3)) — **dựng ở `W31-2c`** (`D-490` (1)(b)) | `StockReservationExpiryWorker` (`Timer.RunOnStart`, log mỗi lượt, `CreateScope`) | phát hiện + báo luôn chạy (khi `Loyalty:Workers:Enabled`); **auto-void TẮT** `Loyalty:OrphanAutoVoidEnabled = false` ⇒ 0 ghi (kể cả `OrphanCheckedAtUtc`); ứng viên `Applied ∧ OrderId IS NOT NULL ∧ AppliedAtUtc <= now − grace ∧ OrphanCheckedAtUtc IS NULL` (index `IX_LoyRedemptions_Orphan`); bằng chứng qua `IOrderExistenceProbe.LocateExistingAsync` (`Sales.Application.Contracts`, hiện thực chỉ đọc ở `Sales.Application`); probe ném ⇒ **0 void** + `probe_failed` | `loyalty:orphan-reconcile:{t}:{kỳ}` `SkipIfBusy`; idempotency `LoyaltyReconcile:{t}:{kỳ}` | `requiresNew` **mỗi lô tiêu** |

---

## 6. Đồng thời, idempotency, quan sát, cấu hình

### 6.1 Bảng biên vào

| Biên vào | Chống trùng | Fail-closed |
|---|---|---|
| POS bán | `ClientBillId` (`D-42`, có sẵn) + unique `(…, RetailBill, billId, Earn)` + `UX_LoyRedemptions_TenantId_RetailBillId` | ném ⇒ rollback hoá đơn |
| POS huỷ | `Huy()` trả `false` lần 2 (`RetailBill.Huy`) + unique `(…, RetailBillVoid, billId, Reversal)` + `(…, Redemption, redemptionId, VoidRedeem)` | ném ⇒ rollback huỷ |
| POS trả | unique `(…, RetailReturn, returnId, Reversal)` + khoá `Reverse` | ném ⇒ rollback phiếu |
| HTTP `redeem` | `IIdempotencyGuard` + `UX_LoyRedemptions_TenantId_IdempotencyKey`; **một lô tiêu/`orderId` mọi trạng thái**: kiểm trước trong khoá `Redeem` + `UX_LoyRedemptions_TenantId_OrderId` (`23505` theo tên) ⇒ `0010` (`D-503` Q1) | thiếu header ⇒ `0006`; trùng đơn ⇒ `0010` 409, **không** `500` |
| HTTP `void` | khoá `Void` + máy trạng thái (`Voided` cuối ⇒ `0010`) | 3 lần backoff ở **bên gọi** |
| HTTP `adjust`/`approve` | `IIdempotencyGuard` `LoyaltyAdjustment:{t}:{c}:{ticketId}` (TTL) + **lưới DB không hạn** `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` (`D-503` Q2) + `0016`; action v1 `[UnitOfWork(isTransactional: false)]` để guard commit sớm (`D-503` Q3) | thiếu `ticketId` ⇒ `0017`; trùng ticket khác nội dung ⇒ `Messaging:0001`; song song ⇒ `200` phát lại hoặc `Messaging:0002`, **0** `500` |
| Job hết hạn | khoá job + idempotency theo kỳ + unique lưới 2 | — |

### 6.2 Khoá phân tán (`LoyaltyConsts.LockKeys`, ở `Loyalty.Domain`, không tiền tố `ecommerce:`, host = `"host"` khuôn `PromotionLockKeys.cs:28`)

Một khuôn `loyalty:<loại>:{t}:…` (docreview vòng 6 #11; `{t}` = `TenantId` hoặc `host`, `{kỳ}` = `yyyy-MM-dd`):

| Hàm | Chuỗi đầy đủ | TTL / chờ | Bận |
|---|---|---|---|
| `Redeem(t,c)` | `loyalty:redeem:{t}:{customerId}` | 15 s / 10 s | `0005` |
| `Account(t,c)` | `loyalty:account:{t}:{customerId}` | 30 / 10 | `0005` |
| `Void(t,c,r)` | `loyalty:void:{t}:{customerId}:{redemptionId}` | 30 / 10 | `0005` |
| `Reverse(t,c,doc,ret)` | `loyalty:reverse:{t}:{customerId}:{documentId}:{returnId}` | 30 / 10 | `0005` |
| `ExpireJob(t,kỳ)` | `loyalty:expire-job:{t}:{kỳ}` | 300 / 5 | `SkipIfBusy` |
| `OrphanReconcile(t,kỳ)` | `loyalty:orphan-reconcile:{t}:{kỳ}` | 300 / 5 | `SkipIfBusy` |

Khác literal SRS `Loyalty:{tenantId}:{customerId}:Void:{redemptionId}` (`BR-022`/`TC-32`): đó là **khoá idempotency** của bên gọi Sales (WP-30), không phải tên khoá phân tán; `TC-32` (nợ WP-30) kiểm khoá idempotency theo literal SRS, test `LockKeys` của WP-31 kiểm bảng trên. Literal SRS `Reverse` (`Loyalty:{tenantId}:{customerId}:Reverse:{orderId}:{returnId}`, §7.1 hàng Sales) ⇒ dùng chuỗi bảng §6.2 (`Reverse(t,c,doc,ret)`). Không tiền tố `ecommerce:`.

**Quyết định arch (SRS chưa nói):** mọi đường **giảm lô** (tiêu, void, reversal, expire, adjust −) giữ **cùng** khoá `Redeem(t,c)`; `Earn` (chỉ chèn lô mới) không khoá. Lưới DB: `xmin` trên `LoyCreditLots` (§4) ⇒ hai giao dịch sửa cùng lô thì một bên `DbUpdateConcurrencyException` → map `0005`. Khoá **giữ tới hết UoW** (`G6` — hai chiến lược hợp lệ): cổng đăng ký nhả khoá ở `CurrentUnitOfWork.OnCompleted` **và** khi UoW lỗi/dispose — BE viết test nhả khoá khi rollback. Đường lùi: bỏ khoá trên reversal/expire chỉ còn `xmin` (đúng dữ liệu, nhiều `409` hơn).

### 6.3 Metric (thêm 7 tên vào `eCommerceMetricNames` + `All`)

Đúng SRS §13; nhãn chỉ dùng tập `Allowed` (`module`, `channel`, `result`, `reason`); `customerId` đã `Forbidden` (`eCommerceMetrics.cs:376`). Phát qua `eCommerceMetrics` (`shared/eCommerce.Kernel`), không `Meter` riêng (`D13`).

### 6.4 Setting (khai trong `Loyalty.Domain`, ctor 2 tham số, khuôn `src/eCommerce.Domain/Settings/ChinhSachDoiSoatVaHanMuc.cs:12-15` — chưa kiểm dòng)

`Loyalty:AdjustApprovalThreshold` (trống) · `Loyalty:AdjustApprovalRequireDifferentUser` (`false`) · `Loyalty:OrphanAutoVoidEnabled` (`false`) · `Loyalty:OrphanRedemptionGraceHours` (`24`). **Không seed** ngưỡng.

### 6.5 Seed

**Chốt `D-492` (2):** `LoyaltyProgramRuleDataSeedContributor` (khuôn `TaxRateScheduleDataSeedContributor`) đọc cấu hình **`Loyalty:SeedRule:EarningRate`**, **`:MinRedeemAmount`**, **`:MaxRedeemPercentOfOrder`** (`PointExpiryDays` luôn `NULL` — P13). Thiếu bất kỳ khoá ⇒ **không seed** + log `Warning` "tenant {t} chưa có rule Loyalty hiệu lực — POS có khách sẽ ném 0002"; đủ khoá ⇒ seed idempotent (chỉ khi tenant chưa có rule `IsActive` phủ hôm nay, tôn trọng `EXCLUDE`). Giá trị fixture **chỉ** ở `appsettings.Development.json` của Host/DbMigrator + fixture test (số tròn khớp ví dụ `TC` SRS §14, chú thích "fixture, không phải giá trị kinh doanh"); `appsettings.json` production **không** có khoá. 0 endpoint quản trị rule mới. Không có rule ⇒ cổng ném `0002` (fail-closed, **không** nhánh "0 điểm"). Unit `W31-2c`: thiếu khoá ⇒ 0 rule + `Warning`; đủ khoá chạy 2 lần ⇒ đúng 1 rule; quét `modules/Loyalty/**` không có hằng `1000m`/"TyLeDiem"; test đọc `appsettings.json` không chứa `Loyalty:SeedRule`.

---

## 7. Chia việc (đề xuất cho ORCH cắt hàng `docs/agents/bang-phien-gd3-2.md`)

Bảng hiện có `W31-2` (BE) · `W31-3` (FE) · `W31-4` (QA+REV) · `W31-5` (OPS). BE ước > 2.000 dòng ⇒ **đề xuất tách `W31-2` thành 3 hàng xếp chồng**, mỗi hàng ≤ ~600 dòng diff (trừ migration), dừng ở điểm xanh (build 0 warning mới + unit không giảm). Chỉ `W31-2a` chạy `migrations add`.

| Hàng | Vai | Module chạm | Nội dung | Điểm xanh |
|---|---|---|---|---|
| `W31-2a` | be | `Loyalty` (mới), `src/eCommerce.EntityFrameworkCore`, `eCommerce.slnx` | 4 project + `*Module`; entity + máy trạng thái (`Account`, `Redemption`, `Adjustment`) + hàm thuần (`Floor2` earn, FIFO tiêu, giảm lô `D-167` (3), thu hồi `D-165`); `LoyaltyErrorCodes`/`LockKeys`/`Consts`; `ConfigureLoyalty` + 7 `DbSet`; migration `Added_Loyalty_Points` + SQL thô; unit `TC-01…TC-11`, `TC-19`, `TC-29…TC-31`; integration schema (index đích danh, trigger `TC-21`, `EXCLUDE`) | build + unit + `pg_dump` mốc trước áp DB |
| `W31-2b` | be | `Loyalty.Application(.Contracts)`, `Customers` (additive §3.3), **`Pos`** (CR `D-168`), Host `[DependsOn]` | `ILoyaltyEarnGateway` A1–A3 + hiện thực; khoá xuyên UoW; `ICustomerLedger` 2 method mới + **`CustomerDtoTuEntity.Tu` gán `Points`/trường WP-07** (§3.3 B) + unit directory; hiện thực cổng `ITransientDependency` + `[RemoteService(IsEnabled = false)]` + test reflection `IRemoteService` Loyalty/Pos (§3.1); ca unit (a)–(d) §3.1; CR POS 3 đường + `RetailBill.GanDiemTich`/`RetailReturn.GanDiemThuHoi` + hàm thuần `T`/`V`/`V_trước` theo dòng (`D-491`); log bỏ qua `PointsEarned`/`PointsReversed` của client; sửa test Pos; `TC-12`, `TC-13`, `TC-26`, `TC-27`, `TC-48` (POS), `TC-52`, `TC-53` + 4 ca unit `D-491` ⑥ (i)–(iv) | build + unit + **khởi động Host thật** (DI) |
| `W31-2c` | be | `Loyalty.Application`, **`Sales.Application.Contracts` + `Sales.Application`** (chỉ `IOrderExistenceProbe` đọc), `src/eCommerce.Domain.Shared` (permission), `src/eCommerce.Application.Contracts` (provider), `src/eCommerce.HttpApi` (controller v1), `shared/eCommerce.Kernel` (metric) | `ILoyaltyAppService` (+ `GET adjustments`) + controller v1; permission + Setting + seed theo `Loyalty:SeedRule:*` (`D-492`); `IIdempotencyGuard`; worker hết hạn (TẮT); **`IOrderExistenceProbe` + `LoyaltyOrphanRedemptionWorker`** (`D-490`); 7 metric; ETO thông báo; `TC-15…TC-18`, `TC-20`, `TC-22…TC-25`, `TC-28`, **`TC-34…TC-37`**, `TC-38…TC-42`, `TC-50`; test ranh giới 2 ngoại lệ; ma trận 200/401/403; `pnpm gen:api` | build + unit + route-check |
| `W31-3` | fe | `apps/admin-web` | bề mặt 2 SRS §10 (tra cứu, điều chỉnh, chờ duyệt, đối soát) theo `schema.d.ts`; tab lô sắp hết hạn / lô tiêu mồ côi + nút tạo ticket: chưa có ở v1 (`D-502`) | `pnpm lint/typecheck/test/build` |
| `W31-4` | qa · rev | test | phủ 24 BR; integration `TC-16` (2 instance Redis+PG), `TC-49` (10.000 bút toán gồm POS); negative control; testplan ghi **nợ có chủ WP-30** `BR-022`, `TC-14` (dấu Sales), `TC-32`, `TC-33`, `TC-51` (không tính "BR thiếu test" của WP-31, không xoá TC khỏi SRS — `D-490`) **và nợ có chủ WP-34 `ACC-001`: `TC-43…TC-47`** (fact `LoyaltyDiscount`, `D-166`/`D-492` (1) — code `ACC-001` chưa có; docreview vòng 6 #8; ORCH xác nhận bằng DEC nếu cần dòng `D-xx` như `D-490` (1)(a)); REV `VERDICT: PASS`. **Vòng sửa REV (`D-503`, N229):** `be` làm §3.8 (c)(d)(e) + migration thứ hai (§4.1 "Expand 2", **một chủ migration**) — module chạm `Loyalty` (Domain hằng, Application 2 writer, EntityFrameworkCore model), `src/eCommerce.EntityFrameworkCore/Migrations`, `src/eCommerce.HttpApi` (1 thuộc tính), test; `fe` làm `D-503` Q4 (ngoài arch, 0 hợp đồng mới); `qa` `TC-54…TC-59` + negative control | `check-agent-artifact` |
| `W31-5` | ops · ORCH | — | `-DayDu` (G6 Linux) → FF `tich-hop/gd3-2`; tài liệu deploy ghi điều kiện bật Loyalty (§8.2) gồm bước người điền `Loyalty:SeedRule:*` | CI |

Hàng điều kiện `W31-6` của bản đầu **đã bỏ** (`D-490` (1)(a)): đường Sales thuộc WP-30 `SAL-006`.

Thứ tự bắt buộc: `W31-2a` → `W31-2b` → `W31-2c` → `W31-3` → `W31-4` → `W31-5`. CR POS (`W31-2b`) **phải** có trong cùng lần FF với migration (`D-168` (6), `D-489` (2)(b)).

---

## 8. Rủi ro & điểm chặn

### 8.1 Rủi ro

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| R1 | Trigger append-only **chưa có tiền lệ**; `UPDATE` của ABP (audit/concurrency) trên `LoyLedgerEntries` sẽ ném lúc chạy | entity `CreationAudited`, 0 đường `UpdateAsync`; `TC-21` trên PG thật ở `W31-2a` |
| R2 | `EXCLUDE` với `TenantId NULL` mất tác dụng | `COALESCE` (§4) + test chèn chồng khung khi `TenantId NULL` ⇒ bị chặn |
| R3 | Khoá `Redeem` giữ trong request POS (chờ 10 s) ⇒ quầy chậm khi đua | TTL ngắn; chỉ lấy khi có tiêu/giảm lô; metric `lock_timeout_total` |
| R4 | Cutover: rule thiếu ⇒ `0002` chặn mọi hoá đơn có khách | seed theo cấu hình `Loyalty:SeedRule:*` (thiếu khoá ⇒ không seed + `Warning`, `D-492` (2)) + người điền giá trị production trước khi bật (§8.2); tài liệu deploy `W31-5` |
| R5 | Tài khoản điểm `Suspended` ⇒ `0009` chặn bán tại quầy cho khách đó | SRS `TC-08` đã chốt; ghi tài liệu vận hành; nếu không chấp nhận ⇒ câu mới cho BA |
| R6 | `T`/`V` lệch cơ sở ở POS trả ⇒ `0015` chặn trả hàng | **đã chốt `D-491` (2)**: `T`/`V`/`V_trước` cùng hàm `f_i(q) = Round2(Amount_i × q / Quantity_i)` theo dòng ⇒ `V ≤ T` luôn đúng; 4 ca unit `D-491` ⑥; rủi ro còn lại: `GoodsAmount` theo giá trước chiết khấu (nợ có chủ `Pos`, `D-491` (3)) |
| R7 | Test Pos hiện có phụ thuộc `ICustomerLedger` thật/giả ⇒ đổi hàng loạt | làm trong `W31-2b`, số ca không giảm |
| R9 | Migration thứ hai thất bại trên DB dev dùng chung vì đã có ticket trùng (trước `D-503`, guard TTL là lưới duy nhất) | `SELECT` đếm nhóm trùng trước áp (§4.1); có trùng ⇒ dừng, không tự xoá (fail-closed), hỏi người; DB CI/Testcontainers mới ⇒ không có trùng (nhưng DB test chỉ có index khi `schema.sql` được sinh lại cùng commit — §4.1) |
| R11 | Quên sinh lại `test/eCommerce.IntegrationTests/Assets/schema.sql` ⇒ DB test thiếu index mới ⇒ TC-56/TC-57 đỏ hoặc negative control xanh giả | hàng "Sinh lại `schema.sql`" §4.1 (cùng commit, kiểm chuỗi index trong tệp); negative control theo SRS `TC-57` (xoá `CreateIndex` + sinh lại tệp) |
| R10 | Bắt `23505` quá rộng nuốt vi phạm unique khác (vd. `UX_LoyLedgerEntries_…` lưới 2 của bút toán) thành `0010`/"trả yêu cầu cũ" | nhận diện **theo tên** đích danh (§3.8 (b)), tên khác ⇒ rơi về xử lý cũ; `TC-55` có ca tên khác |
| R8 | SRS có trích dẫn cũ (dòng `eCommerceDbContext.cs`, "chưa có tiền lệ `HasCheckConstraint`", mã `Messaging:0002`) | **`D-493`**: BA sửa SRS **ngay ở `W31-1`** (trước G2) theo danh sách (2)(a)–(j), DOCREV kiểm nhanh diff SRS + review arch, DEC M2 tạm duyệt arch + gia hạn `D-489` — **trước** `W31-2a` |

### 8.2 Điểm chặn release (không chặn code)

1. Kế toán duyệt lô **M4** `D-164…D-168` (`D-114` M4, `D-489` (2)(b)), **gồm tỉ lệ 1 điểm = 1.000 đ đang hard-code ở Pos** (`TinhTienHoaDon.TyLeDiemMacDinh`, `TinhTienHoaDon.cs:31-32`) và snapshot tiền của lần tiêu (`D-492` ⑤).
2. Setting P1 `Loyalty:AdjustApprovalThreshold` (`LOY-001-Q6`) — kế toán điền; trống = luôn cần duyệt.
3. Giá trị mẫu P13 (`LOY-001-Q3/Q4/Q5`) `reviewBefore = release`; **người điền 3 khoá `Loyalty:SeedRule:EarningRate`/`:MinRedeemAmount`/`:MaxRedeemPercentOfOrder` cho production** (`D-492` (2)).
4. CR POS `D-168` có trong cùng đợt với migration Loyalty đầu tiên; chưa có ⇒ **không** bật Loyalty ở môi trường có POS bán.
5. Mỗi tenant có rule hiệu lực trước khi bật — seed theo `Loyalty:SeedRule:*` hoặc người tạo; thiếu ⇒ `0002` chặn hoá đơn có khách (R4).
6. Merge `main` cần biên bản **người ký** (`D-489` (2)(c)).
7. **Nợ có chủ WP-30 `SAL-006`** (`D-490` (1)(a)): hook `D-133`, cột `CustomerLedgerPostedAtUtc`, B1/B2, CR `D-167`, `BR-022`, `TC-14` (dấu Sales), `TC-32`, `TC-33`, `TC-51`. Không chặn release Loyalty cho POS (Sales hôm nay 0 lời gọi sổ khách), nhưng WP-30 **phải** đi cổng B1/B2. Khi nối `/redeem`: client coi `Customers:0018` như `0001` ở UI (cả hai `409` "không đủ điểm"), không dựa vào số khả dụng trong `0018` (`D-501` Q2).
   - (a) Trần % redeem (`MaxRedeemPercentOfOrder`) **chưa có đường nào áp** (POS A1 lẫn `/redeem`). Chỗ áp và nguồn tỉ lệ chốt ở WP-34 `ACC-001` hoặc WP-30 `SAL-006`. WP-30 **không** nối `/redeem` khi chưa có dòng `D-xx`. Điểm **CHẶN release** (`D-500`).
   - (b) Nợ `arch` trước consumer ETO đầu tiên: thêm trường `SourceType` (additive) vì `OrderId` của ETO đường POS = `RetailBillId` (`D-501` Q5).
8. **Nợ có chủ WP-34 `ACC-001`**: `TC-43…TC-47` (fact `LoyaltyDiscount`, `D-166`/`D-492` (1)).
9. **Nợ có chủ `Pos`** (ngoài WP-31): `GoodsAmount`/tiền hoàn theo giá trước chiết khấu (`D-491` (3)); huỷ hoá đơn sau trả một phần vẫn đảo tiền/kho toàn phần; `CustomerReturnGateway`/`PosStockGateway` kế thừa `ApplicationService` có thể lộ route (docreview vòng 6 #1, ORCH đo bằng `tools/route-check.ps1`).
10. SRS-delta §9.1 đã qua BA + DOCREV kiểm nhanh.

---

## 9. Câu hỏi của arch — **đã quyết** (TẠM CHỐT, DEC, 12/12/2026) + SRS-delta (S1–S5 đã áp, S6 hoãn)

AQ1–AQ9 đã quyết (`AQ9` phát sinh ở N229, vòng sửa REV `D-503`, chốt `D-504`). Không còn câu mở cho decider. Bảng giữ lịch sử để người đọc biết vì sao thiết kế như trên.

### 9.1 SRS-delta — S1–S5 đã áp, S6 hoãn (docreview vòng 6)

S1–S5 đã áp ở SRS v0.10 (`D-494`, DOCREV vòng 7 kiểm nhanh), còn nguyên ở **v0.12**; v0.12 thêm phần `D-503` (§6.2 `0010`/`0004`, §7.3 + §11 unique ticket + migration thứ hai, §12, §14 `TC-54…TC-59`) — arch đồng bộ ở §3.8/§4/§4.1 (N229). S6 **hoãn** — nợ có chủ BA: lượt đồng bộ SRS as-built trước `W31-4` (`D-494` (3)). Arch đã thiết kế theo hướng dưới; BE code theo arch.

| # | Nguồn | Câu SRS cần sửa | Hướng (theo arch) |
|---|---|---|---|
| S1 | vòng 6 #3 | Basic Flow bước 2 / `BR-003` (luôn ghi `Earn` + lô) | `DiemTich <= 0` ⇒ 0 `Earn`, 0 lô, sổ khách vẫn gọi 1 lần (§3.1 A1) |
| S2 | vòng 6 #4 | A2 SRS "`E <= 0 ∨ T <= 0` ⇒ no-op" | no-op **chỉ phần điểm**; `GhiNhanTraHangCoKetQuaAsync` luôn gọi (§3.1 A3/B2) |
| S3 | vòng 6 #5 | A6 SRS "Σ lô cuối = trạng thái trước hoá đơn" khi huỷ sau trả một phần | huỷ đảo `E_còn = E − Σ\|Reversal\|` (§3.1 A2) |
| S4 | vòng 6 #7 | "chỉ `Applied` ghi **đúng một** `Adjust`" | ngoại lệ `Adjust(−)` có `DiemDaDao = 0` ⇒ `Applied`, 0 bút toán (§5.3) |
| S5 | vòng 6 #12 | `TC-52` chỉ liệt kê 3 method | quét **mọi member** của kiểu `ICustomerLedger` trong `modules/Pos/**` (arch B4) |
| S6 | vòng 6 #13 | trích dẫn cũ (vd. "nơi chứa 5 migration hiện có" :632) | theo §1.1 |

Vòng 6 #2 (`ICustomerDirectory` không gán `Points`) **không** cần SRS-delta — sửa ở code `Customers` (§3.3 B).

### 9.2 Bảng câu đã quyết

| Mã | Câu | Kết luận | Áp ở |
|---|---|---|---|
| `LOY-001-AQ1` | Đường Sales + worker mồ côi có trong WP-31? | ✅ **`D-490` (1)**: đường ghi sổ Sales (hook `D-133`, cột `CustomerLedgerPostedAtUtc`, B1/B2, CR `D-167`, `BR-022`) **ngoài** — chủ WP-30; worker mồ côi `D-164` (3) + `IOrderExistenceProbe` **trong** `W31-2c` | §1.2 #6, §1.3, §2, §5.4, §7, §8.2 #7 |
| `LOY-001-AQ2` | Ngoại lệ `Messaging.Domain`? | ✅ **`D-490` (2)**: 2 ngoại lệ có chủ (`eCommerce.Messaging.Idempotency`; `IOrderExistenceProbe`), test ranh giới đích danh, không dựng `Messaging.Contracts` | §2 B2 |
| `LOY-001-AQ3` | Client `PointsEarned` khác server? | ✅ **`D-491` (1)**: bỏ qua + log `Information`, áp cả `PointsReversed` | §3.2 #2, #4 |
| `LOY-001-AQ4` | Cơ sở `T`/`V` POS trả? | ✅ **`D-491` (2)**: theo dòng, `f_i(q) = Round2(Amount_i × q / Quantity_i)`; A3 9 tham số có `tienHangTra = GoodsAmount` (khác đề xuất (a) của bản đầu) | §3.1 A3, §3.2 #4, §5.2, R6 |
| `LOY-001-AQ5` | `G8` đổi kiểu trả hay thêm method? | ✅ **`D-490` (3)**: thêm 2 method `…CoKetQuaAsync` + `KetQuaDaoSoKhach`, không `[Obsolete]`; gỡ method cũ cần `D-xx` + người | §3.3, §4.1 |
| `LOY-001-AQ6` | Tỉ lệ điểm→tiền, snapshot tiền? | ✅ **`D-492` (1)**: hoãn tới `ACC-001` (WP-34); 0 cột tiền; `amount` = điểm | §1.3, §8.2 #1 |
| `LOY-001-AQ7` | Khi nào BA sửa SRS? | ✅ **`D-493`**: BA sửa SRS **ngay ở `W31-1`** (trước G2) — danh sách (2)(a)–(j) | §3.4, §3.6, §4, R8 |
| `LOY-001-AQ9` (N229) | Nhánh "adjust trùng ticket khác nội dung" ném `eCommerce:Messaging:0001` **ngoài** guard (không có `IdempotencyOutcome.ErrorCode`), mà B2 cấm `using eCommerce.Messaging`: lấy mã thế nào? (a) hằng chuỗi ở `LoyaltyConsts`; (b) hằng chuyển tiếp trong `eCommerce.Messaging.Idempotency`; (c) nới ngoại lệ B2 | ✅ **`D-504`** (TẠM CHỐT): (a) siết thêm — hằng `LoyaltyConsts.MaXungDotPayloadMessaging` (không trong `LoyaltyErrorCodes`), 3 ca test (bằng `MessagingErrorCodes.PayloadConflict`; 0 token `MessagingErrorCodes` trong `modules/Loyalty/**`; chuỗi `"eCommerce:Messaging:` chỉ ở `LoyaltyConsts.cs`) + NC; 0 sửa Host, 0 chạm Messaging, không nới B2 | §3.6, §3.8 (d) 4 |
| `LOY-001-AQ8` | Giá trị seed rule mặc định? | ✅ **`D-492` (2)**: seed theo cấu hình `Loyalty:SeedRule:*`, thiếu ⇒ không seed + `Warning`; fixture chỉ ở dev/test | §6.5, §8.2 #3/#5, R4 |

---

## 10. Tự kiểm

- Mọi bảng ghi module chủ `Loyalty`; thay đổi chéo ghi rõ module (`Customers` §3.3, `Pos` §3.2, `src/` §3.4–3.5, `Sales` — chỉ `IOrderExistenceProbe` đọc ở `W31-2c`; đường ghi sổ Sales thuộc WP-30, §1.3).
- Mỗi thay đổi schema có kế hoạch expand + đường lùi (§4.1); mỗi hợp đồng có chữ ký + bên gọi (§3.1–§3.4; B1/B2 chưa có bên gọi ⇒ chưa thêm — WP-30; `IOrderExistenceProbe` bên gọi = worker mồ côi).
- `file:dòng` lấy từ `codegraph_explore`/`Grep` phiên N222; chỗ chưa đọc ghi "chưa kiểm".
- 0 quyết định đảo SRS đã chốt ngoài các phần `D-491` thay `D-168` (3) cho POS; AQ1–AQ8 đã quyết theo `D-490…D-493`, `LOY-001-AQ9` đã quyết theo **`D-504`** (N229) ⇒ **0 câu mở**.
- **N229 (`D-503`):** schema đổi duy nhất = 1 unique index NND trên bảng `Loyalty` của chính module, bằng migration **mới** expand-only (§4, §4.1 có kế hoạch + kiểm trùng + `pg_dump` + đường lùi (4)); 0 đổi chữ ký `ILoyaltyAppService`/`ILoyaltyEarnGateway`/DTO; 0 tham chiếu project mới (Npgsql **không** vào `Loyalty.Application`, §3.8 (b)); `file:dòng` mới đọc trong N229: `LoyaltyRedemptionWriter.cs:162-247`, `LoyaltyAdjustmentWriter.cs:103-208`, `LoyaltyAppService.cs:330-348`, `LoyaltyController.cs:83-86`, `LoyaltyDbContextModelCreatingExtensions.cs:26-47,199`, `LoyaltyAccountResolver.cs:87-103`, `AddressNormalizationAppService.cs:380-394`, `ViPhamRangBuocDb.cs:55,509`, `eCommerce.Loyalty.Application.csproj:12-25`, `PostgreSqlSchemaTests.cs:236-241`, `RangBuocChuaAnhXa.txt:319`, `PostgreSqlSchemaFixture.cs:33-37`, `Assets/schema.sql:5126`, `eCommerceDbContext.cs:514,517` (DOCREV vòng 9).

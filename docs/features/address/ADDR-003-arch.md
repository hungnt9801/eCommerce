# `ADDR-003` — Kiến trúc phần code (WP-19 / `W19-1`)

> Vai **ARCH**, phiên **N213**, chuỗi `gd3-2`, hàng `W19-1` (bước F2), nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`.
> Tài liệu này **chỉ thiết kế** phần ⬜ của
> [`addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md`](./addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md) (sau đây gọi **SRS**).
> **Không** code, **không** sinh migration, **không** sửa SRS. Trạng thái duyệt: **tạm duyệt phần thiết kế** theo `D-454`
> (trừ PII `freeText` — R3-5/Q21, chặn release; trừ nguồn file ĐVHC production — `D-93`/R3-7, dùng giả lập).
> Docreview: [`ADDR-003-docreview.md`](../../reviews/ADDR-003-docreview.md) (`DOC-OK`, 0 P1, 0 P2, 37 P3).
> Đầu vào phiên: [`handover-n212.md`](../../nhanh/handover-n212.md) §5 mục 2.
>
> **Module chủ của mọi bảng/DTO/endpoint dưới đây: `Address`.** Mọi `file:dòng` đã đọc trong phiên N213
> (đồ thị `codegraph_explore` trước, `Read` sau). Chỗ ghi **"chưa kiểm"** là chưa đọc code trong phiên này — BE phải đo trước khi dựa vào.
>
> 📄 **Loại tài liệu:** `-arch` là tài liệu bổ trợ, **ngoài** mẫu 16 mục mà `check-feature-doc.ps1 -WP14` áp cho SRS
> (cùng chủng loại [`ADDR-002-arch.md`](./ADDR-002-arch.md)).

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đã có (đọc từ code)

| Thành phần | Hiện trạng | Bằng chứng |
|---|---|---|
| Module | 4 project `eCommerce.Address.{Domain, Application.Contracts, Application, EntityFrameworkCore}` | `modules/Address/*/*.csproj` |
| Tham chiếu | `Application` → `Contracts`, `Domain`, `src/eCommerce.Domain.Shared` (allowlist BR-15), `shared/eCommerce.Kernel`; `Contracts` chỉ `Volo.Abp.Ddd.Application.Contracts`; `Domain` chỉ `Volo.Abp.Ddd.Domain` | `eCommerce.Address.Application.csproj:11-18`; `eCommerce.Address.Application.Contracts.csproj:13`; `eCommerce.Address.Domain.csproj:9` |
| Entity `Address` | `FullAuditedAggregateRoot`, `IMultiTenant`; `ChuanHoa` chỉ từ `ChuaChuanHoa` (khác ⇒ `0102`); `DanhDauNghiNgo(lyDo)` chỉ từ `DaChuanHoa`/`DaXacMinh` (khác ⇒ `0103`) | `modules/Address/eCommerce.Address.Domain/Address.cs:24,143-162,195-213` |
| Độ dài chuỗi | `DoDaiSoNhaDuong = 256`, `DoDaiDiaChiDayDu = 512`; guard 512 ở `KiemTraNoiDung` | `Address.cs:27,30,274-290` (guard `SoNhaDuong` ở `:255-261`) |
| Cửa ghi chuẩn hoá | `ChuanHoaLaiAsync` `[Authorize(Addresses.Manage)]`, thân = kiểm ĐVHC + `ChuanHoa` + `UpdateAsync` + `AddressChangedEto` | `modules/Address/eCommerce.Address.Application/AddressAppService.cs:21,80-101` |
| Hàng đợi `ADDR-004` | `GetHangDoiChuanHoaAsync` lọc `ChuaChuanHoa`/`NghiNgo` | `AddressAppService.cs:124-143` |
| Phát ETO | `IDistributedEventBus.PublishAsync` **không** `useOutbox`; chú thích: bus in-process, nợ outbox | `AddressAppService.cs:186-206` |
| `IAddressDirectory` | đúng 3 method đọc/tạo | `modules/Address/eCommerce.Address.Application.Contracts/AddressContracts.cs:157-168` |
| `AddressDirectory` | lớp `ITransientDependency`; `TaoHoacLayAsync` gộp theo `ContentHash` | `modules/Address/eCommerce.Address.Application/AddressDirectory.cs:24,43-44,161-162` |
| Mã lỗi | `0001…0009` (ADDR-001), `0101…0107` (ADDR-004); **0** mã `03xx` | `modules/Address/eCommerce.Address.Domain/AddressErrorCodes.cs:10-77` |
| Khoá phân tán | `AddressLockKeys.CatalogImport = "address:sync-catalog"` (không tiền tố) | `modules/Address/eCommerce.Address.Domain/AddressLockKeys.cs:13-19` |
| Bản ghi lô (khuôn) | `CatalogSyncRun : CreationAuditedAggregateRoot`, 0 setter public, factory `Ghi`, kiểm SHA-256 hex | `modules/Address/eCommerce.Address.Domain/CatalogSyncRun.cs:40,86-153` |
| Mapping EF | `ConfigureAddress` gọi từ DbContext hợp nhất; unique `AddrAdministrativeUnits` `:88-90`; CHECK `SchemaVersion` `:101-103`; `IX_AddrAddresses_TenantId_TrangThai` `:162-163` | `modules/Address/eCommerce.Address.EntityFrameworkCore/AddressDbContextModelCreatingExtensions.cs:68,88-103,162-163,187-189` |
| DbSet | 6 DbSet Address đã có | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:346-367`; gọi `ConfigureAddress` `:395` |
| Khuôn `NULLS NOT DISTINCT` | EF sinh migration, BE thêm `migrationBuilder.Sql("CREATE UNIQUE INDEX … NULLS NOT DISTINCT")` | `src/eCommerce.EntityFrameworkCore/Migrations/20261125193330_Add_Addr002_CarrierSyncRuns.cs:87-93` |
| Migration mới nhất | `20261128052137_Added_Pricing_CostEngine` | thư mục `src/eCommerce.EntityFrameworkCore/Migrations/` |
| Idempotency `XC-002` | `IIdempotencyGuard.ThucThiAsync(IdempotencyKey, payloadJson, xuLy)` ở **module `Messaging.Domain`**; khoá lock `messaging:idempotency:{Scope}:{Value}` | `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27-34,82-167`; `IdempotencyModels.cs:32-37,66` |
| Bộ dò độ phủ ETO | `IEventCoverageProbe` đăng ký ở `MessagingDomainModule` | `modules/Messaging/eCommerce.Messaging.Domain/MessagingDomainModule.cs:23` |
| Tiền lệ module dùng `Messaging.Domain` | `Sales`, `Promotions` (ngoại lệ B2 có chú thích), `ChannelHub`, `EInvoice` | `modules/Sales/eCommerce.Sales.Application/eCommerce.Sales.Application.csproj:16`; `modules/Promotions/eCommerce.Promotions.Application/eCommerce.Promotions.Application.csproj:13-16` |

**Chưa kiểm trong phiên này:** cấu hình outbox của host; khối map `BusinessException` → HTTP (theo `ADDR-002-arch` §1.1 nằm ở `eCommerceHttpApiHostModule.cs`); hằng `eCommerceConsts.Permissions.Addresses` (SRS ghi `eCommerceConsts.cs:363`); khuôn đọc header `Idempotency-Key` ở tầng app service; nội dung `AddressCatalogCache`; tiền tố route (`/api/app` của ABP conventional hay `/api/v1`).

### 1.2 WP-19 phải làm (IN)

1. 4 bảng mới: `AddrUnitMappingImports`, `AddrUnitMappings`, `AddrNormalizationLedger`, `AddrNormalizationInputTexts`. Một migration, chỉ mở rộng.
2. Lõi thuần: resolver một bước (`D-97`), quyết định `Normalized`/`NeedsReview`/`InvalidInput`, chuẩn hoá đầu vào (`HasFreeText`).
3. `IAddressNormalizer` + `AddressNormalizationAppService` (normalize, review queue, candidates, confirm, reject, import ánh xạ, xem ánh xạ, xem lô).
4. Cửa ghi `AddressDirectory.ApplyNormalizationAsync` (`D-99`).
5. Job soát lại `AddressRenormalizeJob` (§3.1 hàng 7, `D-111`/`D-452`/`D-453`) và job chuẩn hoá lô A4.
6. Mã lỗi `03xx`, permission, map HTTP, ma trận 200/401/403.

### 1.3 Ngoài phạm vi (OUT)

- **PII `freeText`** (Q21, `D-101`/`D-105`, R3-5): **không** thiết kế method, permission hay job xoá `AddrNormalizationInputTexts`. Bảng chỉ có đường INSERT và đọc.
- Nguồn file ĐVHC/ánh xạ production (`D-93`, Q2, R3-7): lô ánh xạ trong WP-19 chỉ là fixture/giả lập.
- Q23 (soát lại `Address` không có ledger hoặc đang `DaXacMinh`): thuộc `ADDR-001`/`ADDR-004`.
- Job hết hạn review: giữ **TẮT** (Q6 còn `Open`); chỉ dựng cờ, không bật.
- `eCommerce.slnx`, `Directory.Packages.props`, `pnpm-lock.yaml`: không sửa. Không thêm gói NuGet (ADR-12).
- Consumer của ETO ở `Customers`/`Sales`/`ShippingHub`: chưa có code, không làm ở WP-19.

---

## 2. Ranh giới module

```
Host (eCommerce.HttpApi.Host) ──▶ Address.Application (+ DependsOn), Messaging.*
  Address.Application ──▶ Address.Domain, Address.Application.Contracts
                      ──▶ src/eCommerce.Domain.Shared   (allowlist BR-15: hằng permission)
                      ──▶ shared/eCommerce.Kernel
                      ──▶ modules/Messaging/eCommerce.Messaging.Domain   (MỚI — ngoại lệ có chủ D-455: CHỈ namespace eCommerce.Messaging.Idempotency)
  Address.Domain      ──▶ chỉ ABP
  Address.EntityFrameworkCore ──▶ Address.Domain
  Address.Application.Contracts ──▶ chỉ ABP (KHÔNG Domain, KHÔNG Messaging)
```

| # | Luật áp cho WP-19 | Cách giữ |
|---|---|---|
| B1 | `Address` sở hữu 4 bảng mới + mã `03xx`. Không FK sang bảng module khác; trong module cũng **không** FK giữa ledger ↔ `AddrAddresses`/`AddrNormalizationInputTexts` (soft ref, SRS §5.1) | Một FK duy nhất trong module: `AddrUnitMappings.ImportId` → `AddrUnitMappingImports.Id`, `Restrict` (khuôn `AddressDbContextModelCreatingExtensions.cs:284-288`) |
| B2 | `IIdempotencyGuard` nằm ở `Messaging.Domain` (module khác). SRS BR-11/§1 bước 2 bắt buộc dùng nó. **Ngoại lệ có chủ `D-455`** (khuôn chú thích `Promotions.Application.csproj:13-16`): `ProjectReference` `eCommerce.Messaging.Domain` **chỉ** ở `eCommerce.Address.Application.csproj`, mã Address **chỉ** dùng **một** namespace `eCommerce.Messaging.Idempotency`. **Không** `EventCoverage` (3 ETO là thông báo; `INotificationEvent` lấy từ `shared/eCommerce.Kernel/Events/INotificationEvent.cs`). `Address.Domain`/`Contracts`/`EntityFrameworkCore` **0** tham chiếu Messaging; **0** tham chiếu `Messaging.Application`/`Messaging.EntityFrameworkCore`. **Không** thêm `[DependsOn(typeof(MessagingDomainModule))]` vào `AddressApplicationModule` (kiểu này ở namespace `eCommerce.Messaging`, ngoài allowlist). DI đã có sẵn: `MessagingDomainModule` nằm trong đồ thị Host qua `eCommerceEntityFrameworkCoreModule.cs:34` → `MessagingEntityFrameworkCoreModule.cs:12` ⇒ `IdempotencyGuard` (`ITransientDependency`, `IdempotencyGuard.cs:50`) và `EfCoreIdempotencyStore` (`EfCoreIdempotencyStore.cs:17`) được đăng ký theo quy ước. Test đơn vị của Address dựng guard bằng tay (khuôn `IdempotencyGuardTests.TaoGuard` + `InMemoryIdempotencyStore`) hoặc bằng giả lập `IIdempotencyGuard` (khuôn `GuardGia` của `VoucherRedemptionCommitTests.cs:42`). Mã lỗi `Messaging:*` **không** tham chiếu `MessagingErrorCodes` (namespace `eCommerce.Messaging`) — xem §5.1 bước 2. Thêm namespace hay kiểu thứ hai ⇒ bắt buộc dòng `D-xx` mới | Test ranh giới mới (khuôn `SalesModuleKienTrucTests.cs:72-88`): quét `using eCommerce.Messaging.*` trong `modules/Address/**` ⇒ đúng **một** namespace, chỉ trong `Address.Application`; quét `.csproj` ⇒ chỉ `Address.Application` có tham chiếu Messaging |
| B3 | Module khác gọi vào chỉ qua `Address.Application.Contracts`: `IAddressNormalizer` (in-process) và `IAddressDirectory` (giữ nguyên 3 method) | `ApplyNormalizationAsync` đặt trên **lớp** `AddressDirectory`, không vào interface (`D-99`) |
| B4 | `Address` không tham chiếu Host/Web/`src/eCommerce.Domain` | TC-27 (quét `.csproj`) |
| B5 | Mọi entity mới có `DbSet` trên `eCommerceDbContext` | thêm 4 `DbSet` cạnh `eCommerceDbContext.cs:346-367` |
| B6 | Bảng ánh xạ + lô = dữ liệu **host** (`TenantId` nullable, luôn `NULL`, `D-92`). Ledger + bảng chuỗi = dữ liệu **tenant** | Import chạy ngữ cảnh host; normalize/review/job chạy dưới tenant hiện tại. Đọc bảng host từ ngữ cảnh tenant: dùng `CurrentTenant.Change(null)` khi truy vấn `UnitMapping`/`UnitMappingImport` (filter `IMultiTenant` sẽ lọc `TenantId = tenant hiện tại`). **Chưa kiểm** đường đọc danh mục host hiện tại của `AddressDirectory` (`AddressDirectory.cs:209-223` đọc `AdministrativeUnit` không đổi tenant) — với 1 tenant `NULL` thì như nhau; BE ghi chú cùng chỗ |

**Vi phạm ranh giới hiện có: 0.** Vi phạm **mới** do thiết kế: 1 (B2, ngoại lệ có chủ, đã chốt `D-455`).

---

## 3. Hợp đồng

### 3.1 `Address.Application.Contracts` (mới, namespace `eCommerce.Address`)

Tệp mới đề xuất trong project `Contracts`: `Normalization/AddressNormalizationContracts.cs`, `Normalization/AddressNormalizationEvents.cs`.

| Kiểu | Chữ ký | Bên gọi | Breaking? |
|---|---|---|---|
| `AddressNormalizationMode` | `Strict = 0`, `CreateReview = 1` (SRS §6.1) | normalizer | không (mới) |
| `AddressNormalizationStatus` | `Normalized = 0, NeedsReview = 1, InvalidInput = 2, Unresolvable = 3` | DTO | không |
| `AddressInput` | `record(string? RawText, string? LegacyProvinceCode, string? LegacyDistrictCode, string? LegacyWardCode, string? StreetLine, string IdempotencyKey, string SourceEntityType, Guid SourceEntityId)` — **`StreetLine` nullable** (đã sửa trong SRS §6.1 N213) | app service, job A4, sau này `SAL-005` | không |
| `AddressInputSnapshot` | `record` đúng 6 thuộc tính `Legacy{Province,District,Ward}{Code,Name}` (SRS §6.1) | ledger | không |
| `AddressCandidateDto` | `record(string ProvinceCode, string ProvinceName, string? WardCode, string? WardName, string MappingKind, string? CoverageNote, string LegalBasis, int Level)` — `Level` 1 = tỉnh, 2 = xã (`D-461` (3)); bất biến khi dựng: `Level = 1` ⇔ `WardCode`/`WardName` **`null`**, `Level = 2` ⇔ cả hai khác rỗng sau `Trim`; vi phạm ⇒ NÉM (lỗi lập trình), **không** dùng `""` (`D-462`); jsonb serialize `null`. **Thứ tự tham số chốt theo `D-462` ①: `Level` ở CUỐI** — SRS §6.1 đang đặt `Level` đầu, BA sửa theo; TC-48 reflection kiểm theo **tên** thuộc tính, không theo vị trí | FE, ledger `Candidates` | không |
| `AddressNormalizationResult` | như SRS §6.1 | in-process | không |
| `IAddressNormalizer` | `NormalizeAsync(AddressInput, AddressNormalizationMode, CancellationToken)`; `ToThreeLevelAsync(DiaChiSnapshotDto, CancellationToken)` | `AddressNormalizationAppService`, job A4. **Bên gọi ngoài module hiện có: 0** — giữ ở `Contracts` vì `SAL-005` là bên gọi đã thiết kế (SRS §7.2) | không |
| `IAddressNormalizationAppService : IApplicationService` | 8 method ở 3.2 | HTTP (FE admin) | không |
| DTO HTTP | `NormalizeAddressDto` (không có `mode`, `D-98`), `AddressNormalizationResultDto`, `GetAddressReviewQueueInput : PagedAndSortedResultRequestDto` (+ `Status?`, `ReasonCode?`, `TuNgayUtc?`, `DenNgayUtc?`, `SourceEntityType?` — P3 #34), `AddressReviewDto` (+ `StreetLine?`, `RawText?`, `TrangThaiChuoiTuDo` 3 giá trị `CoChuoi/DaXoa/KhongCo` — chỉ DTO, `D-453` (4)), `ConfirmAddressReviewDto(ReviewLedgerId, ChosenWardCode, string? ChosenProvinceCode)` (`D-458`), `RejectAddressReviewDto(ReviewLedgerId, Reason)`, `ImportUnitMappingsDto`, `UnitMappingImportDto`, `GetAddressMappingsDto`, `AddressMappingDto`, `GetUnitMappingImportsInput` | FE | không |
| ETO | `AddressNormalizedEto`, `AddressNormalizationFailedEto`, `AddressUnitMappingsImportedEto` (3.5) | xem 3.5 | không |

Enum ở biên HTTP trả dạng chuỗi tên (như `DiaChiDto.TrangThai`, `AddressContracts.cs:63`); enum lưu DB nằm ở `Domain`, **chỉ thêm cuối dải** (`D-17`).

### 3.2 `Address.Application` — `AddressNormalizationAppService` (lớp mới)

`[Authorize(eCommerceConsts.Permissions.Addresses.Default)]` ở **cấp class** (khuôn `AddressAppService.cs:21`) + permission ở từng method. Route do ABP conventional sinh; **phải in bằng `tools/route-check.ps1`** trước khi tin (chú thích `AddressAppService.cs:16-19`). Tiền tố `/api/app/...` theo SRS §6.3; nếu repo có tiền tố `/api/v1` thì **chưa kiểm** — BE đo, không đổi tên method để ép route.

| Method | Route dự kiến | Permission | Side | Ghi chú |
|---|---|---|---|---|
| `NormalizeAsync(NormalizeAddressDto)` | `POST /api/app/address-normalization/normalize` + header `Idempotency-Key` | `Addresses.Normalization.Execute` | tenant | luôn `CreateReview` (`D-98`) |
| `GetReviewQueueAsync(GetAddressReviewQueueInput)` | `GET …/review-queue` | `Addresses.Normalization.Review` | tenant | tập gốc = **dòng `NeedsReview` mới nhất của mỗi địa chỉ** (P3 #2/#15), `Pending` = chưa có dòng quyết định trỏ `ReviewLedgerId` |
| `GetCandidatesAsync(Guid reviewLedgerId)` | `GET …/candidates` | `Normalization.Review` | tenant | đọc `Candidates` jsonb |
| `ConfirmAsync(ConfirmAddressReviewDto)` | `POST …/confirm` | `Normalization.Review` | tenant | §5.3 |
| `RejectAsync(RejectAddressReviewDto)` | `POST …/reject` | `Normalization.Review` | tenant | §5.3 |
| `ImportUnitMappingsAsync(ImportUnitMappingsDto)` | `POST …/import-unit-mappings` | `Addresses.UnitMapping.Import` | **host** | §5.4 |
| `GetMappingsAsync(GetAddressMappingsDto)` | `GET …/mappings` | `Addresses.Mapping.View` | host | đọc `IsActive` + lịch sử |
| `GetUnitMappingImportsAsync(GetUnitMappingImportsInput)` | `GET …/unit-mapping-imports` | `Addresses.Mapping.View` | host | `D-461` (2), đã có trong SRS §6.2 (N213): `PagedResultDto<UnitMappingImportDto>`, sắp `ImportedAtUtc` giảm dần, gồm cả lô từ chối, chỉ metadata + số đếm + `ErrorCode` |

Mã `D-99`: thêm `public Task<DiaChiSnapshotDto> ApplyNormalizationAsync(Guid addressId, ChuanHoaInput input, CancellationToken ct)` vào **lớp** `AddressDirectory`; chuyển nguyên thân `AddressAppService.cs:85-98` (gồm phát `AddressChangedEto`) vào đó; `ChuanHoaLaiAsync` giữ `[Authorize(Addresses.Manage)]` và gọi một dòng. `KiemVaDungChuAsync` (`AddressAppService.cs:149-183`) chuyển theo (private của `AddressDirectory`). `AddressDirectory` **không** kế thừa `IApplicationService`/`IRemoteService` ⇒ không sinh route (TC-35).

### 3.3 Permission

| Hằng (thêm vào `eCommerceConsts.Permissions.Addresses`, chưa kiểm vị trí dòng) | Side | Gán method |
|---|---|---|
| `Addresses.Normalization.Execute` | Tenant | `NormalizeAsync` |
| `Addresses.Normalization.Review` | Tenant | 4 method review |
| `Addresses.UnitMapping.Import` | Host | `ImportUnitMappingsAsync` |
| `Addresses.Mapping.View` | Host | `GetMappingsAsync`, `GetUnitMappingImportsAsync` |

Định nghĩa trong `PermissionDefinitionProvider` (SRS dẫn `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs`, chưa kiểm dòng). Không cấp `Addresses.Manage` cho CSKH/job (`D-99`). 0 `[AllowAnonymous]`. Mọi route mới vào ma trận 200/401/403 (TC-20, NFR-10).

### 3.4 Mã lỗi `03xx` (thêm vào `AddressErrorCodes`, `D-79`: không đánh số lại; số trống `0301`, `0303` (bỏ), `0304`, `0310` **để trống**)

| Mã | Tên đề xuất | HTTP đề xuất | Khi |
|---|---|---|---|
| `0302` | `KhongTuChuanHoaDuoc` | 422 | `Strict` gặp ca sẽ `NeedsReview` |
| `0305` | `KhongCoSnapshotBaCap` | 422 | `ToThreeLevelAsync` 0 hoặc > 1 nguồn |
| `0306` | `FileAnhXaKhongHopLe` | 400 | file thiếu cột/sai định dạng/trùng dòng/`Withdrawn` lẫn đích |
| `0307` | `FileAnhXaTrungHashKhacMetadata` | 409 | trùng `SourceHash` lô `Applied`, metadata khác |
| `0308` | `ReviewDaDuocXuLy` | 409 | khoá quyết định đã có |
| `0309` | `UngVienNgoaiDanhSach` | 400 | ứng viên ∉ `Candidates` |
| `0311` | `DanhMucChuaNap` | 409 | 0 đơn vị `IsActive` của `SchemaVersion` |
| `0312` | `AnhXaDaThayDoiSauKhiMoReview` | 409 | `03xx` của `D-106` Q19 |
| `0313` | `DongAnhXaDaNgungHieuLuc` | 500 (lỗi lập trình) | `UnitMapping.NgungHieuLuc` gọi lần hai (P3 #12) |

`0312`/`0313` **đã chốt** (`D-461` (1)) và đã có trong SRS §6.3 (N213); `0313` map **tường minh 500**. Map HTTP thêm vào khối map của Host (vị trí chưa kiểm; theo `ADDR-002-arch` §3.5 là `eCommerceHttpApiHostModule.cs`) — thiếu map thì `BusinessException` rơi về mã mặc định, đã gặp ở `ADDR-002`.

### 3.5 Sự kiện (ETO) — phân loại theo luật E1

Câu hỏi E1: *"mất sự kiện này có mất thông tin mà DB không có không?"* — **KHÔNG** với cả 3 ETO: ledger (append-only, cùng transaction) và bảng lô là nguồn sự thật. ⇒ cả 3 là **sự kiện thông báo**, gắn `INotificationEvent` (`shared/eCommerce.Kernel/Events/INotificationEvent.cs`, theo `D-455`), **không** fail-closed theo `IEventCoverageProbe` (nếu fail-closed thì hiện 0 consumer ⇒ mọi lượt chuẩn hoá bị chặn).

| ETO | Phát khi | Trường (không PII) | Consumer hiện có |
|---|---|---|---|
| `AddressNormalizedEto` | dòng ledger `Normalized` (tự động hoặc `ManualConfirmed`) | `EventId`, `OccurredOn`, `TenantId`, `AggregateId`, `AggregateVersion`, `SourceEntityType`, `SourceEntityId`, `ProvinceCode`, `WardCode`, `SchemaVersion`, `MappingImportId`, `Method`, `OldAddressId?`, `NewAddressId?`, `LedgerId` | 0 |
| `AddressNormalizationFailedEto` | dòng `NeedsReview`/`InvalidInput`/`Unresolvable` | `EventId`, `TenantId`, `SourceEntityId`, `Outcome`, `ReasonCode`, `LedgerId` — **không** `Candidates` (consumer đọc qua API; đã sửa trong SRS §7.1 N213) | 0 |
| `AddressUnitMappingsImportedEto` | lô `Applied` có `SoNhomMoi + SoNhomThayThe > 0` | `ImportId`, `FromSchemaVersion[]`, `ToSchemaVersion[]` | handler trong `Address.Application` kích `AddressRenormalizeJob` |

Quan hệ hai ETO (P3 #35): `ApplyNormalizationAsync` phát `AddressChangedEto` (trạng thái `Address` đổi); normalizer phát `AddressNormalizedEto` (kết quả ledger). Một lượt chuẩn hoá nguồn thô ⇒ 2 sự kiện khác nghĩa, cùng UoW.

**Outbox:** SRS §7.1 đòi `useOutbox: true`; code hiện phát in-process không outbox (`AddressAppService.cs:186-190`). WP-19 phát bằng `PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true)`. Cấu hình outbox của Host **chưa kiểm** — BE đo; nếu Host chưa cấu hình outbox thì cờ `useOutbox` bị bỏ qua và hành vi = in-process sau commit, vẫn đúng vì ETO là thông báo (ghi rủi ro R4). **Không** dựa vào ETO để đảm bảo soát lại — xem §5.5 (lưới quét).

---

## 4. Schema & migration

Một migration EF sinh: **`Add_Addr003_ChuanHoaDiaChi`** (`dotnet ef migrations add` theo skill `ef-migration-postgres` §3), **một chủ migration** = `be` hàng `W19-2`. Mapping thêm vào `ConfigureAddress`. Tên index ≤ 63 byte (`D-235`, khuôn `AddressDbContextModelCreatingExtensions.cs:49-52`).

### 4.1 `AddrUnitMappingImports` — entity `UnitMappingImport` (host, append-only)

Khuôn `CatalogSyncRun` (`CreationAuditedAggregateRoot<Guid>`, `IMultiTenant`, factory `Ghi`, 0 setter public).

| Cột | Kiểu | Null | Ràng buộc |
|---|---|---|---|
| `Id`, `TenantId` | `uuid` | ✖ / ✔ | `TenantId` luôn `NULL` |
| `SourceName` | `varchar(128)` | ✖ | |
| `SourceHash` | `char(64)` | ✖ | CHECK `~ '^[0-9a-f]{64}$'` |
| `LegalBasis` | `varchar(512)` | ✖ | CHECK `btrim("LegalBasis") <> ''` |
| `EffectiveFrom` | `date` | ✖ | |
| `ImportedAtUtc` / `ImportedBy` | `timestamptz` / `varchar(128)` | ✖ | |
| `Outcome` | `smallint` | ✖ | CHECK `in (0, 1, 2)` (`Applied`, `RejectedInvalidFile`, `RejectedHashConflict`) |
| `ErrorCode` | `varchar(64)` | ✔ | chỉ mã, không message |
| `SoNhomMoi`, `SoNhomThayThe`, `SoNhomGiuNguyen`, `SoDongThem`, `SoDongNgungHieuLuc` | `int` | ✖ | CHECK cả 5 `>= 0` |
| + cột audit `CreationTime`/`CreatorId`, `ExtraProperties`, `ConcurrencyStamp` | do ABP | | không dùng |

Index: **`UX_AddrUnitMappingImports_Tenant_SourceHash_Applied`** `(TenantId, SourceHash) NULLS NOT DISTINCT WHERE "Outcome" = 0` (SQL thô) · `IX_AddrUnitMappingImports_ImportedAtUtc` (màn §10.3).

### 4.2 `AddrUnitMappings` — entity `UnitMapping` (host)

| Cột | Kiểu | Null | Ràng buộc |
|---|---|---|---|
| `Id`, `TenantId` | `uuid` | ✖ / ✔ | |
| `ImportId` | `uuid` | ✖ | FK → `AddrUnitMappingImports.Id`, `Restrict` |
| `FromSchemaVersion`, `ToSchemaVersion` | `smallint` | ✖ | CHECK `in (1, 2)` |
| `FromLevel`, `ToLevel` | `smallint` | ✖ | `CK_AddrUnitMappings_Level`: `"FromLevel" in (1, 2, 3) AND "ToLevel" in (1, 2)` (`AdministrativeLevel`: `Tinh = 1`, `Xa = 2`, `QuanHuyen = 3`) |
| `FromCode`, `ToCode` | `varchar(5)` | ✖ | `CK_AddrUnitMappings_FromCode`: `("FromLevel" = 1 AND "FromCode" ~ '^[0-9]{2}$') OR ("FromLevel" = 2 AND "FromCode" ~ '^[0-9]{5}$') OR ("FromLevel" = 3 AND "FromCode" ~ '^[0-9]{3}$')` · `CK_AddrUnitMappings_ToCode`: `("ToLevel" = 1 AND "ToCode" ~ '^[0-9]{2}$') OR ("ToLevel" = 2 AND "ToCode" ~ '^[0-9]{5}$')` |
| `MappingKind` | `smallint` | ✖ | CHECK `in (0, 1, 2)` (`Withdrawn = 3` chỉ trong file) |
| `CoverageNote` | `varchar(512)` | ✔ | CHECK `"MappingKind" <> 1 OR btrim(coalesce("CoverageNote", '')) <> ''` |
| `LegalBasis` | `varchar(512)` | ✖ | CHECK `btrim("LegalBasis") <> ''` (P3 #27) |
| `IsActive` | `boolean` | ✖ | |
| `SupersededByImportId` | `uuid` | ✔ | CHECK `"IsActive" = ("SupersededByImportId" IS NULL)` |

Entity: `Entity<Guid>` + `IMultiTenant` (không cần audit/concurrency; nếu BE dùng `IRepository<UnitMapping, Guid>` mà ABP đòi aggregate root thì dùng `BasicAggregateRoot<Guid>`). Cột nội dung `private set`; một method `NgungHieuLuc(Guid importIdThayThe)`: đang `false` ⇒ NÉM `0313`.

Index: **`UX_AddrUnitMappings_Tenant_Import_FromTo`** `(TenantId, ImportId, FromSchemaVersion, ToSchemaVersion, FromLevel, FromCode, ToLevel, ToCode) NULLS NOT DISTINCT` · **`UX_AddrUnitMappings_Tenant_FromTo_Active`** `(TenantId, FromSchemaVersion, ToSchemaVersion, FromLevel, FromCode, ToLevel, ToCode) NULLS NOT DISTINCT WHERE "IsActive"` (hai cái SQL thô) · `IX_AddrUnitMappings_Group_Active` `(FromSchemaVersion, ToSchemaVersion, FromLevel, FromCode) WHERE "IsActive"` (EF `HasFilter`) · `IX_AddrUnitMappings_SupersededBy` `(SupersededByImportId) WHERE "SupersededByImportId" IS NOT NULL` (vế (1) của job).

### 4.3 `AddrNormalizationLedger` — entity `AddressNormalizationLedgerEntry` (tenant, APPEND-ONLY)

`CreationAuditedAggregateRoot<Guid>` (khuôn `CatalogSyncRun.cs:40`: không `IsDeleted`, không `LastModificationTime`), `IMultiTenant`, 0 setter public, factory theo loại dòng: `GhiChuanHoa`, `GhiCanXacNhan`, `GhiDauVaoSai`, `GhiSoatLai`, `GhiQuyetDinh`. Cột đúng SRS §5.2 (`IdempotencyKey varchar(256)`, `SourceEntityType varchar(32)`, `SourceEntityId`, `InputSnapshot jsonb`, `InputHash char(64)?`, `Outcome`, `Method`, `From/ToSchemaVersion`, `MappingImportId`, `ReasonCode`, `Candidates jsonb`, `ReviewDeadlineUtc`, `ReviewLedgerId`, `SourceLedgerId`, `HasFreeText boolean NOT NULL`, `ActorUserId`, `ResultAddressId`, `From{Province,District,Ward}Code`, `To{Province,Ward}Code`, `OccurredAtUtc`, `CorrelationId varchar(128)`, `Note varchar(2048)`).

CHECK (tất cả trong migration tạo bảng):

| Tên | Biểu thức |
|---|---|
| `CK_AddrNormalizationLedger_Outcome` | `"Outcome" in (0, 1, 2, 3)` |
| `CK_AddrNormalizationLedger_Method` | `"Method" in (0, 1, 2, 3, 4, 5)` |
| `CK_AddrNormalizationLedger_ReasonCode` | `"ReasonCode" IS NULL OR ("Outcome" = 1 AND "ReasonCode" in (0, 1, 2, 3, 4, 5))` |
| `CK_AddrNormalizationLedger_SchemaVersion` | `("FromSchemaVersion" IS NULL OR "FromSchemaVersion" in (1, 2)) AND ("ToSchemaVersion" IS NULL OR "ToSchemaVersion" in (1, 2))` |
| `CK_AddrNormalizationLedger_SourceLedgerId` | `("SourceLedgerId" IS NULL) = ("ReviewLedgerId" IS NULL AND "ReasonCode" IS DISTINCT FROM 5)` (`D-453`) |
| `CK_AddrNormalizationLedger_InputHashHex` | `"InputHash" IS NULL OR "InputHash" ~ '^[0-9a-f]{64}$'` |
| `CK_AddrNormalizationLedger_RejectNote` | `"Method" <> 4 OR btrim(coalesce("Note", '')) <> ''` (từ chối bắt buộc lý do, `D-96` (4)) |

Index:

| Tên | Cột | Ghi chú |
|---|---|---|
| **`UX_AddrNormLedger_Tenant_IdempotencyKey`** | `(TenantId, IdempotencyKey) NULLS NOT DISTINCT` | SQL thô — hàng rào idempotency chính |
| `IX_AddrNormLedger_Tenant_Source_OccurredAt` | `(TenantId, SourceEntityId, OccurredAtUtc)` | tra vết |
| `IX_AddrNormLedger_Tenant_ResultAddress` | `(TenantId, ResultAddressId) WHERE "ResultAddressId" IS NOT NULL` | `ToThreeLevelAsync`, vế (2) |
| `IX_AddrNormLedger_Tenant_MappingImport` | `(TenantId, MappingImportId) WHERE "Outcome" = 0` | vế (1) |
| `IX_AddrNormLedger_Tenant_ReviewLedger` | `(TenantId, ReviewLedgerId) WHERE "ReviewLedgerId" IS NOT NULL` | suy `Pending` (NOT EXISTS dòng quyết định) |
| `IX_AddrNormLedger_KQ_Xa` / `_KQ_Tinh` | `(TenantId, ToSchemaVersion, ToWardCode)` / `(…, ToProvinceCode)` `WHERE "Outcome" = 0` | vế (2) |
| `IX_AddrNormLedger_CXN_Xa` / `_CXN_Tinh` / `_CXN_Huyen` | `(TenantId, FromSchemaVersion, FromWardCode)` / `FromProvinceCode` / `FromDistrictCode` `WHERE "Outcome" = 1` | vế (3); thêm `_CXN_Huyen` vì nhóm cấp 3→2 có thật (P3 #5) |

### 4.4 `AddrNormalizationInputTexts` — entity `AddressNormalizationInputText` (tenant, INSERT-only trong WP-19)

| Cột | Kiểu | Null |
|---|---|---|
| `Id`, `TenantId`, `LedgerId` | `uuid` | ✖ / ✔ / ✖ |
| `RawText` | `varchar(512)` | ✔ |
| `StreetLine` | `varchar(256)` | ✔ |
| `CreatedAtUtc` | `timestamptz` | ✖ |

**Chặn chuỗi rỗng (handover n212 §5 mục 2, P3 #7)** — hai lớp:

1. **Code (một cửa):** hàm thuần `AddressInputNormalizer.ChuanHoaChuoiTuDo(string? raw, string? street)` ở `Domain`: `IsNullOrWhiteSpace` ⇒ `null`, còn lại `Trim()` + gộp khoảng trắng liên tiếp thành một (SRS §4.2 bước 1) + kiểm độ dài (vượt ⇒ NÉM `0105`, khuôn `Address.cs:274-290`). Factory `AddressNormalizationInputText.TaoNeuCo(ledgerId, raw, street)` trả `null` khi **cả hai** `null` ⇒ không INSERT. `HasFreeText` của dòng tự mang đầu vào = `banGhi is not null` — **một** biến quyết định cả hai, không tính riêng. `InputHash` tính **sau** bước này ⇒ `""`, `"  "` và `null` cho **cùng** hash/khoá idempotency.
2. **DB (hàng rào cuối):** thay CHECK của SRS bằng
   `CK_AddrNormInputTexts_KhongRong`: `("RawText" IS NULL OR btrim("RawText") <> '') AND ("StreetLine" IS NULL OR btrim("StreetLine") <> '') AND ("RawText" IS NOT NULL OR "StreetLine" IS NOT NULL)` (đã sửa trong SRS §5.2 N213).
   `btrim` mặc định chỉ cắt dấu cách; tab/xuống dòng do lớp 1 chặn (`IsNullOrWhiteSpace`). Ghi rõ trong chú thích EF để không ai tưởng DB chặn đủ.

Test: TC-36 thêm vế `rawText = "  "`, `streetLine = ""` ⇒ `HasFreeText = false`, 0 bản ghi; `INSERT ('', NULL)` trong `BEGIN…ROLLBACK` ⇒ `23514`; negative control bỏ nhánh `IsNullOrWhiteSpace` ⇒ vế đầu đỏ.

Index: **`UX_AddrNormInputTexts_Tenant_Ledger`** `(TenantId, LedgerId) NULLS NOT DISTINCT` (SQL thô). Vào danh sách tên index của TC-17 (P3 #6).

### 4.5 Kế hoạch migration và đường lùi

| Bước | Việc | Dữ liệu hiện có bị ảnh hưởng |
|---|---|---|
| Expand (WP-19) | `CREATE TABLE` ×4 + CHECK + index; 5 unique SQL thô `NULLS NOT DISTINCT` trong **chính** migration (không để nợ như `XC-004` F1) | **0** bảng cũ bị đổi; **0** backfill (4 bảng mới, 0 dòng). `AddrAddresses` không thêm cột (`D-96` (6)) |
| Migrate | không có | — |
| Contract | không có | — |
| Không làm | `NameNormalized` trên `AddrAdministrativeUnits`, `CREATE EXTENSION unaccent/pg_trgm`, index `gin` — **hoãn** theo `D-456`; WP-19 có **đúng một** migration | — |

- Kiểm sau khi áp (BE): `__EFMigrationsHistory` có `Add_Addr003_ChuanHoaDiaChi`; `pg_indexes` có đúng 5 tên `UX_…` với `NULLS NOT DISTINCT`; `pg_constraint` có các CHECK ở 4.1–4.4. Áp qua `DbMigrator` binary mới; **không** `dotnet ef database update` (`D-75`). DB có dữ liệu ⇒ `pg_dump` trước.
- **Đường lùi:** trên nhánh (chưa merge) = `migrations remove` rồi EF sinh lại. Sau khi áp ở DB dev/test không có dữ liệu thật = `Down` (`DROP TABLE` ×4, khuôn `20261125193330_Add_Addr002_CarrierSyncRuns.cs:97-104`). Sau khi có dữ liệu thật ⇒ **cấm** `Down`; tắt tính năng bằng cờ (§6.4) và sửa tiến.

---

## 5. Luồng

### 5.1 `NormalizeAsync` (HTTP) và `IAddressNormalizer.NormalizeAsync`

1. App service: lấy header `Idempotency-Key` (khuôn đọc header **chưa kiểm** — BE dùng khuôn sẵn có của repo; thiếu header ⇒ NÉM `Messaging` `KhoaKhongHopLe` qua `IdempotencyKey.Cua`, `IdempotencyModels.cs:39-46`). Dựng `IdempotencyKey.Cua("address:normalize", header)`; payload = JSON của DTO.
2. `_guard.ThucThiAsync(key, payload, xuLy)` — toàn bộ phần dưới trong `xuLy`. `TraVeKetQuaCu` ⇒ trả JSON cũ; `XungDotPayload`/`DangXuLy` ⇒ `throw new BusinessException(outcome.ErrorCode!)` — dùng **chuỗi mã do guard trả** (`IdempotencyGuard.cs:97-121`, giá trị `eCommerce:Messaging:0001`/`0002`), **không** tham chiếu `MessagingErrorCodes` (namespace `eCommerce.Messaging`, ngoài allowlist `D-455`; Promotions đã vấp đúng chỗ này). `ErrorCode` rỗng ở hai nhánh đó ⇒ NÉM `InvalidOperationException` (vi phạm hợp đồng guard, không im lặng).
3. Trong `xuLy`: chuẩn hoá chuỗi (4.4) ⇒ tính `InputHash` = SHA-256 của JSON canonical `{Legacy*Code, RawText, StreetLine}` sau chuẩn hoá ⇒ khoá ledger **server** `Address:Normalize:{tenantId|host}:{sourceEntityId}:{inputHash}` (TC-29).
4. **Tra khoá ledger trước:** đã có ⇒ trả kết quả dựng từ dòng đó (0 ghi, 0 ETO) — đây là đường "hai header khác nhau, cùng input".
5. Kiểm định dạng mã thuần. Sai ⇒ hàng 4: UoW `requiresNew` ghi dòng `InvalidInput` khoá `…:Invalid` (tra trước; `23505` của **đúng** khoá này ⇒ coi như đã có), commit, rồi NÉM mã của **lượt kiểm hiện tại** (`0002` định dạng, `0001` không thuộc schema — P3 #17: không suy từ dòng cũ).
6. Kiểm danh mục đã nạp (0 đơn vị `IsActive` của `HienHanh` ⇒ NÉM `0311`).
7. Resolver thuần (Domain): đọc **trong một truy vấn** mọi dòng `IsActive` của nhóm (`From*SchemaVersion`, `HienHanh`, level, code) — đây là "ghim lô" của §8.2 #5 (P3 #28), không có bước ghim riêng. Áp `D-97` (a)/(c): đúng 1 dòng, không `Partial`, đích `IsActive` ⇒ tự động; khác ⇒ `NeedsReview` với `ReasonCode` theo ưu tiên SRS hàng 3. Chỉ có chuỗi, không mã ⇒ `NameOnlyInput`: gợi ý ứng viên bằng hàm thuần `AddressInputNormalizer.BoDau` (NFD + bỏ `NonSpacingMark` + `đ/Đ → d` + chữ thường invariant + gộp khoảng trắng), so trên đơn vị `IsActive` của `HienHanh` trong bộ nhớ (một truy vấn, hoặc `AddressCatalogCache` nếu BE đo thấy dùng được); trả tối đa một **hằng** số ứng viên, sắp ổn định; **không** tự chọn; khớp chỉ tỉnh ⇒ ứng viên `Level = 1` (`D-456`).
8. Ghi trong UoW **riêng** `IUnitOfWorkManager.Begin(requiresNew: true, isTransactional: true)` mở **bên trong** `xuLy` và `CompleteAsync` **trước khi** `xuLy` trả về (để lỗi ghi lộ ra trong guard, không sau khi guard đã ghi `HoanThanh`): (a) tự động — phân loại theo `Address.TrangThai` như §5.3: `ChuaChuanHoa` ⇒ `AddressDirectory.ApplyNormalizationAsync`; `DaChuanHoa`/`DaXacMinh` (v1 có mã) ⇒ `TaoHoacLayAsync` ra `Address` v2, bản nguồn **giữ nguyên** trạng thái (P3 #33); (b) dòng ledger; (c) bản ghi chuỗi tự do nếu có; (d) ETO `onUnitOfWorkComplete`. `Strict` ⇒ NÉM `0302` **trước** mọi ghi.
9. `NeedsReview`: nguồn thô giữ `ChuaChuanHoa`; nguồn có mã đang `DaChuanHoa`/`DaXacMinh` ⇒ `DanhDauNghiNgo("ADDR-003:<ReasonCode>")`; đang `NghiNgo` + đã có dòng `NeedsReview` ⇒ **không** ghi (hàng 3).
10. Va `23505` trên `UX_AddrNormLedger_Tenant_IdempotencyKey` (hai request khác header chạy song song): bắt `DbUpdateException` có `InnerException is PostgresException { SqlState: "23505", ConstraintName: "UX_AddrNormLedger_Tenant_IdempotencyKey" }` quanh `CompleteAsync` của UoW riêng ở bước 8 (UoW đó đã rollback; giao dịch PostgreSQL hỏng `25P02` nên **không** đọc lại trong nó); đọc dòng thắng bằng **một UoW mới** và trả kết quả của nó; tên ràng buộc khác ⇒ ném lại. TC-29 thêm vế "hai request đồng thời, hai header khác, cùng input ⇒ cả hai `200`, 1 dòng ledger, 0 lần 500".

**`MappingImportId` của dòng `NeedsReview`** (cần cho guard 5.3): = `ImportId` chung của các dòng `IsActive` của nhóm vừa tra (bất biến SRS :333: mọi dòng hiệu lực của nhóm cùng một `ImportId`); 0 dòng hiệu lực ⇒ `NULL`. Dòng soát lại (job) = `L` như SRS.

### 5.2 `ToThreeLevelAsync`

Đúng SRS A3: tìm dòng `Outcome = 0` có `ResultAddressId` = địa chỉ; nguồn = `Address` `SourceEntityId` **chỉ khi** `SchemaVersion = 1`, hoặc `Legacy*` trong `InputSnapshot`; **không** đọc `From*`; 0 hoặc > 1 bộ khác nhau ⇒ `0305`. **Không** truy vấn `AdministrativeUnit` `Level = QuanHuyen` (TC-09 quét mã).

### 5.3 Review: `GetReviewQueueAsync`, `ConfirmAsync`, `RejectAsync`

- **Review `Pending`** = dòng `Outcome = 1` **mới nhất** `(OccurredAtUtc, Id)` của `SourceEntityId`, không có dòng nào `ReviewLedgerId = nó`. Dòng `NeedsReview` cũ hơn của cùng địa chỉ (bị dòng soát lại thay) **không** còn `Pending` ⇒ `Confirm/Reject` trên nó NÉM `0103` (P3 #2 — tránh đếm đôi `TotalCount`). Ghi vào TC-43/TC-44.
- **`ConfirmAsync`** (một UoW): khoá phân tán `ReviewClaim` (SRS §8.2) **không** bắt buộc — hàng rào là unique ledger. Guard theo thứ tự: review tồn tại + `Pending` (khác ⇒ `0103`/`0308`) → với `ReasonCode ≠ NameOnlyInput`: đọc nhóm `From*` của dòng `NeedsReview`; tập `IsActive` hiện tại phải có `ImportId == review.MappingImportId` **và** chứa dòng ánh xạ đã sinh ứng viên được chọn — kể cả dòng **cấp tỉnh** (khác ⇒ `0312`, 0 dòng ledger) → khớp ứng viên theo `D-458`/`D-462`: (i) có ứng viên `Level = 2` với `WardCode = ChosenWardCode` (và `ProvinceCode = ChosenProvinceCode` nếu có) ⇒ hợp lệ; (ii) không có ⇒ `ChosenProvinceCode` khác rỗng **và** có ứng viên `Level = 1` cùng `ProvinceCode` **và** xã `ChosenWardCode` là `AdministrativeUnit` `IsActive`, `Level = Xa`, `SchemaVersion = HienHanh`, `ParentCode = ChosenProvinceCode` ⇒ hợp lệ; (iii) khác ⇒ `0309`, 0 dòng ledger. Dòng quyết định: `ToProvinceCode`/`ToWardCode` = mã đã chọn. Ghi — **phân loại theo `Address.TrangThai` của địa chỉ nguồn (`SourceEntityId` của dòng `NeedsReview`) đọc lúc quyết định**, **không** theo loại đầu vào (`InputSnapshot` có/không `Legacy*`) hay `SchemaVersion`: `ChuaChuanHoa` ⇒ `ApplyNormalizationAsync` (cùng bản ghi); `DaChuanHoa`/`DaXacMinh`/`NghiNgo` ⇒ `TaoHoacLayAsync` ra `Address` mới (v2), bản cũ **giữ nguyên** (thường `NghiNgo`), `ResultAddressId` = bản mới. Lý do: địa chỉ thô đã chuẩn hoá **tại chỗ** (hàng 2) rồi bị job hàng 7 đưa vào `NghiNgo` — nếu đi `ApplyNormalizationAsync` thì `Address.ChuanHoa` NÉM `0102` (`Address.cs:153-158`) và review đó không bao giờ xác nhận được. Trạng thái khác 4 giá trị trên ⇒ NÉM `0103`. `RejectAsync` không đổi `Address` nên không cần phân loại. Dòng quyết định: `IdempotencyKey = Address:Review:{ReviewLedgerId}:Decision`, `Method = ManualConfirmed`, chép `InputSnapshot`, `FromSchemaVersion`/`From*Code`, `HasFreeText`, `SourceLedgerId = nguon.SourceLedgerId ?? nguon.Id`, `InputHash = NULL`, và **`MappingImportId = review.MappingImportId`** (= `ImportId` của dòng ánh xạ đã sinh ứng viên; `NULL` với `NameOnlyInput`).
- **Vì sao `MappingImportId` bắt buộc (handover n212 §5 mục 2, P3 #1):** vế (1) của job tìm dòng `Normalized` qua `MappingImportId`. Nếu dòng quyết định để `NULL`: địa chỉ C xác nhận từ nhóm B→C, lô sau thay B→C bằng B→D ⇒ vế (1) không thấy, vế (2) cũng không (mã kết quả C ≠ B) ⇒ địa chỉ C ở `DaChuanHoa` "trông đúng" — đúng ca ⚠️ "nguy hiểm nhất" của SRS §3.1. **BE phải:** (i) set như trên trong factory `GhiQuyetDinh` (tham số bắt buộc, không mặc định); (ii) test: TC-43 thêm vế "xác nhận C từ B→C, lô sau thay nhóm B ⇒ job mở review cho C với `MappingSuperseded`" + negative control đặt `MappingImportId = null` ⇒ đỏ. Đã sửa trong SRS N213 (§3.1 hàng 5, §5.2 `MappingImportId`/`ReviewLedgerId`).
- **`RejectAsync`**: `Reason` bắt buộc bằng validation DTO `[Required]` + kiểm `IsNullOrWhiteSpace` (400 của ABP, 0 mã mới; DB còn CHECK `CK_AddrNormalizationLedger_RejectNote`); dòng `Unresolvable`, `Method = ManualRejected`, chép như trên, `MappingImportId = review.MappingImportId` (chỉ truy vết; vế (1)/(2) chỉ quét `Outcome = 0` nên không ảnh hưởng).
- **§10.1 chuỗi tự do:** khoá = `SourceLedgerId ?? Id` của dòng `NeedsReview`; 3 trạng thái theo `D-453` (4); 0 NÉM.

### 5.4 `ImportUnitMappingsAsync` (host)

1. Ngữ cảnh host; giành `AddressLockKeys.CatalogImport` (`AddressLockKeys.cs:19`) bằng `TryAcquireAsync` — không giành được ⇒ NÉM (khuôn ADDR-001, TC-14). **Không** bọc `IIdempotencyGuard`: idempotency theo **nội dung** `SourceHash` + unique partial (cùng lý do `D-284`).
2. So `FileSha256` client với SHA-256 bytes server (lệch ⇒ `0306`). Parse CSV (định dạng file là giả lập — `D-93`; cột tối thiểu: `FromSchemaVersion, ToSchemaVersion, FromLevel, FromCode, ToLevel, ToCode, MappingKind, CoverageNote, LegalBasis`). Gom lỗi ≤ 20 mẫu ⇒ `0306`.
3. `SourceHash` = SHA-256 tập chuẩn hoá sắp theo khoá (SRS §5.2, `D-100` (5)). Trùng lô `Applied` + metadata khớp ⇒ trả lô cũ + `SoDongKhongConHieuLuc`; khác metadata ⇒ `0307`.
4. Áp theo nhóm trong **một** UoW: nhóm y hệt ⇒ giữ; khác ⇒ `NgungHieuLuc(L)` mọi dòng cũ, rồi **`SaveChangesAsync()` tường minh** (hoặc `UpdateManyAsync(..., autoSave: true)`), **sau đó** mới chèn dòng mới; `Withdrawn` ⇒ chỉ tắt. Lý do: unique `UX_AddrUnitMappings_Tenant_FromTo_Active` tạo bằng SQL thô, **không** có trong model EF ⇒ EF không biết phải sắp UPDATE trước INSERT trong cùng một `SaveChanges`; INSERT trước ⇒ `23505`. Chèn theo batch (≤ 1 000 dòng/lần `InsertManyAsync`) trong cùng transaction. TC-31/TC-32 thêm ca "nhóm mới chứa lại đúng cặp (From, To) của dòng vừa tắt".
5. Lô từ chối: UoW `requiresNew` ghi `UnitMappingImport` `Outcome = 1/2` rồi NÉM (khuôn `D-78`).
6. Lô `Applied` có nhóm đổi ⇒ phát `AddressUnitMappingsImportedEto`.

### 5.5 `AddressRenormalizeJob` (§3.1 hàng 7) và job A4

- **Kích hoạt (`D-457`):** (1) handler `AddressUnitMappingsImportedEto` (UoW `requiresNew`, luật E2) — đường nhanh; (2) worker lưới quét `AsyncPeriodicBackgroundWorkerBase` (khuôn `PromotionExpiryWorker`), nhịp mặc định **60 phút** qua tuỳ chọn cấu hình (khuôn `PromotionOptions.JobPeriodMinutes`), `RunOnStart = true`, tôn trọng cờ `Address.Normalization.RenormalizeJob.Enabled`. Mỗi lượt đọc (ngữ cảnh host) **mọi** lô `Applied` có `SoNhomMoi + SoNhomThayThe > 0`, **không có cửa sổ ngày**, sắp `(ImportedAtUtc, Id)` tăng dần. Chạy lại vô hại nhờ unique `Address:ReNormalize:{L}:{addressId}` (TC-46) + địa chỉ `NghiNgo` không vào vế (1)/(2). **Không** thêm cột vào bản ghi lô. Hệ quả đã chấp nhận: vế (2) xét "G còn ≥ 1 dòng `IsActive`" lúc quét ⇒ quét lại lô cũ có thể mở **thêm** review, không bao giờ bớt. Đo thấy chậm ⇒ bảng append-only riêng đánh dấu (tenant, lô) đã xong, bằng dòng `D-xx` mới.
- **Tenant (`D-460`):** **không** interface liệt kê tenant. Trong job/worker: `using (dataFilter.Disable<IMultiTenant>())` kèm chú thích lý do (job hệ thống, không trả dữ liệu cho client); danh sách tenant = **truy vấn** `Select(x => x.TenantId).Distinct()` trên `AddrNormalizationLedger` (không `GetListAsync()` cả bảng rồi lọc trong bộ nhớ); rồi mỗi tenant `CurrentTenant.Change(t)` + khoá `BatchNormalize(t, L)` `SkipIfBusy`; bảng host (`UnitMapping*`) đọc dưới `CurrentTenant.Change(null)`. Job A4: cùng cách trên `AddrAddresses` lọc `TrangThai = ChuaChuanHoa`. Với 1 tenant `NULL` kết quả = `[null]`.
- **Truy vấn vế:** đúng SRS hàng 7 + `D-452`. Địa chỉ của vế (1) = `ResultAddressId ?? SourceEntityId` (P3 #3, cùng công thức vế (2)). Vế (1) nối: dòng ledger `Outcome = 0` ⨝ `AddrUnitMappings m` trên `m.ImportId = led.MappingImportId` và nhóm `From*` của dòng ledger, `m.SupersededByImportId = L`. Chọn dòng gốc `ORDER BY "OccurredAtUtc" DESC, "Id" DESC` trong SQL. Mỗi địa chỉ một UoW riêng (lỗi một địa chỉ không dừng lô; ghi log + metric `address_renormalize_required_total`).
- **A4:** chọn `Address` `ChuaChuanHoa` chưa có dòng `NeedsReview`; khoá ledger `Address:Batch:{batchId}:{addressId}`; mặc định **TẮT** (cờ 6.4) vì nguồn đầu vào A4 (đơn có địa chỉ 3 cấp) chưa có ở `Sales` (SRS §11 "Ảnh hưởng dữ liệu cũ").

---

## 6. Phân quyền, đồng thời, idempotency theo biên vào

### 6.1 Bảng biên vào

| Biên vào | Quyền | Chống trùng | Đồng thời | Lỗi |
|---|---|---|---|---|
| `POST normalize` | `Normalization.Execute` | header ⇒ `IIdempotencyGuard`; nội dung ⇒ unique ledger `Address:Normalize:…:{inputHash}` | lock của guard (theo header) + unique ledger (theo nội dung); `23505` đúng khoá ⇒ đọc lại | `Messaging:0001/0002`, `0002`, `0001`, `0311` |
| Input sai | như trên | khoá `…:Invalid` riêng, tra trước | `23505` đúng khoá ⇒ coi như có | NÉM mã lượt hiện tại |
| `POST confirm` / `reject` | `Normalization.Review` | `Address:Review:{ReviewLedgerId}:Decision` unique | unique ⇒ người sau `0308` | `0103`, `0308`, `0309`, `0312` |
| `POST import-unit-mappings` | `UnitMapping.Import` (host) | `SourceHash` + unique partial `Applied` | khoá `CatalogImport` (chung với nạp danh mục) | `0306`, `0307`, lock bận |
| Handler ETO lô / worker quét | nội bộ (không principal) | `Address:ReNormalize:{L}:{addressId}` | `BatchNormalize` `SkipIfBusy` + unique | log + metric, không NÉM ra ngoài |
| Job A4 | nội bộ | `Address:Batch:{batchId}:{addressId}` | `BatchNormalize` `SkipIfBusy` | như trên |
| Đọc (`GET` ×4) | `Review` / `Mapping.View` | — | — | — |

### 6.2 Khoá phân tán (thêm vào `AddressLockKeys`, không tiền tố `ecommerce:`)

`CatalogImport` (dùng lại) · `BatchNormalize(Guid? tenantId, string batchId)` ⇒ `address:batch-normalize:{tenantId|host}:{batchId}` · `ReviewClaim` **không** thêm (unique ledger đủ; khoá UI không có bên gọi — bài học 3 "hợp đồng phải có bên gọi").

### 6.3 Bảng đăng ký khoá idempotency (bổ sung SRS §8, P3 #14)

`Address:Normalize:{tenantId}:{sourceEntityId}:{inputHash}` · `…:{inputHash}:Invalid` · `Address:Review:{reviewLedgerId}:Decision` · `Address:ReNormalize:{mappingImportId}:{addressId}` · `Address:Batch:{batchId}:{addressId}` · `Address:Normalize:{orderId}:{payloadHash}` (webhook `SAL-005`, chưa có bên gọi). Độ dài ≤ 256 (`varchar(256)`); `tenantId` `NULL` ghi `host`.

### 6.4 Cờ tắt (đường lùi A8)

ABP Setting trong `AddressSettingDefinitionProvider` (tệp có sẵn, nội dung chưa kiểm): `Address.Normalization.RenormalizeJob.Enabled` (mặc định `true`), `Address.Normalization.BatchJob.Enabled` (mặc định `false`), `Address.Normalization.ReviewExpiry.Enabled` (mặc định `false`, Q6). Tắt endpoint = gỡ permission khỏi vai trò (403), không cần deploy.

---

## 7. Chia việc

### 7.1 BE — hàng `W19-2` (mỗi lát dừng được ở điểm xanh: build 0 warning mới + unit không giảm)

| Lát | Nội dung | Dòng ước lượng | Test (TC-) |
|---|---|---|---|
| S1 Domain thuần | enum lưu DB (`MappingKind`, `LedgerOutcome`, `LedgerMethod`, `ReasonCode`, `ImportOutcome`); 4 entity + factory; `UnitMapping.NgungHieuLuc`; resolver một bước; `AddressInputNormalizer` (chuỗi rỗng ⇒ `null`, `InputHash`, `BoDau` — `D-456`); gợi ý ứng viên theo tên trong bộ nhớ; mã `03xx` (gồm `0312`/`0313`); `AddressLockKeys.BatchNormalize`; Contracts (DTO, `AddressCandidateDto` có `Level` + `WardCode`/`WardName` `string?` — `D-461`/`D-462`, `IAddressNormalizer`, ETO) | ~650 | unit: 01, 03, 04, 05, 06, 07, 10 (reflection), 19, 24, 28, 30, 32 (reflection), 36 (reflection + chuỗi rỗng), 39 (unit), 40 (enum), **48** (reflection `AddressCandidateDto` + bất biến dựng ứng viên), **49** (`BoDau` + `NameOnlyInput`; vế model/migration chạy sau S2) |
| S2 EF + migration | `ConfigureAddress` 4 bảng + CHECK + index; 4 `DbSet`; `migrations add Add_Addr003_ChuanHoaDiaChi` + 5 SQL thô; test bất biến liệt kê **đích danh** tên index | ~300 + migration | unit: bất biến tên index/CHECK trong model; integration (Docker): 11, 16, 17 |
| S3 Nạp ánh xạ | `UnitMappingImporter` (domain service), `ImportUnitMappingsAsync`, `GetMappingsAsync`, `GetUnitMappingImportsAsync`, permission `UnitMapping.Import`/`Mapping.View`, ETO lô | ~500 | unit: hash (33 phần unit); integration: 12, 13, 14, 31, 32, 33, 42 |
| S4 Chuẩn hoá | `ApplyNormalizationAsync` (`D-99`), `AddressNormalizer`, `NormalizeAsync` + guard + ledger + bảng chuỗi + ETO; tham chiếu `Messaging.Domain` (chỉ namespace `Idempotency`, `D-455`) + test ranh giới B2 | ~550 | unit: 02, 07, 25, 34 (reflection), 35 (reflection), test ranh giới B2 (`D-455` ⑥); integration: 08, 26, 29, 34, 35, 36, 37 |
| S5 Review | `GetReviewQueueAsync`, `GetCandidatesAsync`, `ConfirmAsync` (`ChosenProvinceCode?`, khớp ứng viên cấp tỉnh — `D-458`), `RejectAsync` (`MappingImportId` §5.3) | ~500 | unit: 15; integration: 15, 23, 43 (+ vế `MappingImportId`; + vế "địa chỉ **thô** chuẩn hoá tại chỗ → lô thay nhóm → job → `ConfirmAsync` ⇒ `Normalized`/`ManualConfirmed`, `Address` mới, bản cũ giữ `NghiNgo`, **không** `0102`"; negative control phân loại theo `InputSnapshot` ⇒ đỏ `0102`), 36 (§10.1), **48** (a)–(d) |
| S6 Job + 2→3 | `AddressRenormalizeJob`, handler ETO, worker lưới quét **mọi** lô `Applied`, không cửa sổ (`D-457`), liệt kê tenant bằng `DISTINCT TenantId` của ledger (`D-460`), job A4 (tắt), `ToThreeLevelAsync` | ~550 | unit: 09 (quét mã); integration: 21, 38, 41, 44, 45, 46, 47, **50** (lô cũ 365 ngày, ETO mất), **51** (2 tenant) |
| S7 Biên HTTP | map HTTP mã `03xx`; `tools/route-check.ps1`; ma trận 200/401/403; `pnpm gen:api` sinh `schema.d.ts` | ~150 | 20, 22 |

Thứ tự: S1 → S2 → S3 → S4 → S5 → S6 → S7. S2 là **điểm migration duy nhất**; không cắt phiên giữa S2. Tổng vượt 600 dòng/PR — được theo chuỗi xếp chồng `D-216` (PR mở cuối chuỗi). TC-18 (property 10 000 ca) và NFR-01/09 (benchmark) ⇒ giao `qa` `W19-4` (P3 #26).

### 7.2 FE — hàng `W19-3` (`apps/admin-web`, contract-first từ `schema.d.ts` sau S7)

| Màn | SRS | Endpoint | Ghi chú |
|---|---|---|---|
| **Xác nhận địa chỉ** (tenant) | §10.1 | `GET review-queue`, `GET candidates`, `POST confirm`, `POST reject` | lọc mặc định `Pending`; badge = `TotalCount`; `Candidates` rỗng ⇒ chỉ Từ chối; `Partial` ⇒ cảnh báo đỏ; 409 (`0308`/`0312`) ⇒ tải lại; ứng viên `Level = 1` (`wardCode` null) ⇒ nhãn *"toàn tỉnh — CSKH chọn xã"* + dropdown xã của tỉnh đó (ADDR-001), gửi `chosenProvinceCode` (`D-458`/`D-462`); ô lý do có nhãn *"không ghi số nhà/tên/SĐT"*; cột trái 3 nhãn chuỗi tự do |
| **Nạp file ánh xạ** (host) | §10.3 | `POST import-unit-mappings`, `GET unit-mapping-imports`, `GET mappings` | xác nhận 2 bước; `FileSha256` tính ở client; sau nạp hiện số đếm lô + `SoDongKhongConHieuLuc`. cảnh báo *"nạp cùng file không thêm lô"*. "Xem trước số địa chỉ phải soát lại" **hoãn** (`D-459`, nợ có chủ `arch`/`be` trước WP nạp ĐVHC production) |
| Form địa chỉ §10.2 | §10.2 | `ADDR-001`/`ADDR-004` | **không** làm ở `W19-3` (form thuộc `ADDR-004`); nhãn "đang chờ xác nhận" theo review `Pending` (P3 #16) ghi nợ cho màn sổ địa chỉ |

Vị trí route/thư mục FE trong `apps/admin-web`: chưa kiểm — `fe` theo khuôn màn `ADDR-002` §6 của [`ADDR-002-arch.md`](./ADDR-002-arch.md).

---

## 8. Rủi ro

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| R1 | Migration EF sau này tạo lại index và mất `NULLS NOT DISTINCT` | test bất biến liệt kê đích danh 5 tên `UX_…` (TC-17) |
| R2 | Đọc bảng host từ ngữ cảnh tenant bị filter lọc mất (khi multi-tenant bật) | `CurrentTenant.Change(null)` ở mọi đọc `UnitMapping*`; integration 2 tenant (TC-21) |
| R3 | `Address.Application` → `Messaging.Domain` mở rộng dần | test ranh giới: đúng **một** namespace `eCommerce.Messaging.Idempotency` (`D-455`); thêm namespace ⇒ dòng `D-xx` mới |
| R8 | Lưới quét không cửa sổ chậm khi số lô lớn | số lô nhỏ (sắp xếp ĐVHC hiếm); `qa` đo ở `W19-4`; tối ưu bằng bảng đánh dấu riêng qua `D-xx` mới (`D-457` (5)) |
| R4 | Outbox Host chưa cấu hình ⇒ `useOutbox` vô tác dụng | ETO là thông báo; soát lại có lưới quét (§5.5) |
| R5 | PII `freeText` — có bảng nhưng chưa có đường xoá | `D-454`: chặn release; `qa`/`rev` kiểm diff 0 đường DELETE |
| R6 | Định dạng file ánh xạ thật khác giả lập | parser tách riêng, đổi được không đụng lõi; `D-93` |
| R7 | Job quét lớn khoá bảng | mỗi địa chỉ một UoW; truy vấn theo index partial ở 4.3 |

---

## 9. Xử lý 37 P3 của docreview

**Giải trong arch (BE làm theo, BA chép vào SRS cùng PR):** #1 (§5.3) · #2 (§5.3) · #3 (§5.5) · #4 (`Level` + `WardCode?` trong `AddressCandidateDto`, `D-458`/`D-461`/`D-462`, TC-48) · #5 (`_CXN_Huyen`, §4.3) · #6 (TC-17 có `UX_AddrNormInputTexts_Tenant_Ledger`) · #7 (§4.4) · #12 (`0313`, §3.4) · #14 (§6.3) · #15 (§5.3) · #17 (§5.1 bước 5) · #27 (CHECK `btrim`, §4.1–4.2) · #28 (§5.1 bước 7) · #33 (§5.1 bước 8) · #34 (`GetAddressReviewQueueInput`) · #35 (§3.5) · #36 (thông điệp `0001` dùng `{schemaVersion}` khi BE viết map).

**Nợ có chủ (sửa văn bản SRS, không đổi thiết kế) — chủ `ba`, hạn trước `dong-wp` WP-19, qua DOCREV kiểm nhanh:** #8, #9 (ghi vào Q21), #10, #11, #13, #16 (nợ màn `ADDR-004`), #18 (mở rộng Q23), #19, #20, #21, #22, #23, #24, #25, #29, #30, #31, #32, #37. **Chủ `qa`:** #26 (TC cho NFR-01/06/09).

---

## 10. Câu hỏi của arch — đã chốt (TẠM CHỐT, DEC, 11/12/2026)

| Mã | Câu | Đã chốt |
|---|---|---|
| `ADDR-003-AQ1` | `Address.Application` tham chiếu `Messaging.Domain` để dùng `IIdempotencyGuard`? | `D-455`: có, **chỉ** namespace `eCommerce.Messaging.Idempotency` (không `EventCoverage`) + test ranh giới (§2 B2) |
| `ADDR-003-AQ2` | Gợi ý `NameOnlyInput`: extension `unaccent`/`pg_trgm` + `NameNormalized` hay bỏ dấu C#? | `D-456`: hàm thuần `BoDau` C# + so trong bộ nhớ; hoãn extension/cột/`gin` (§4.5, §5.1) |
| `ADDR-003-AQ3` | Kích hoạt soát lại? | `D-457`: ETO + worker quét **mọi** lô `Applied`, **không** cửa sổ; không cột mới trên lô (§5.5) |
| `ADDR-003-AQ4` | Ứng viên cấp tỉnh không có xã? | `D-458`: `ChosenProvinceCode?` + xã `IsActive` thuộc tỉnh; sai ⇒ `0309` (§5.3); kiểu ứng viên theo `D-462` (`WardCode`/`WardName` `string?`) |
| `ADDR-003-AQ5` | §10.3 xem trước số địa chỉ phải soát lại? | `D-459`: hoãn, nợ có chủ (§7.2) |
| `ADDR-003-AQ6` | Liệt kê tenant cho job? | `D-460`: không interface; `DISTINCT TenantId` của ledger (A4: `AddrAddresses`) dưới `Disable<IMultiTenant>()` có chú thích (§5.5) |
| (bổ sung) | Mã `0312`/`0313`, `GetUnitMappingImportsAsync`, `AddressCandidateDto.Level` | `D-461` (§3.2, §3.4, §3.1) |

**Câu mở còn lại của arch: 0.** Câu ngoài phạm vi vẫn mở: Q21 (PII, người), Q23 (`ADDR-001`/`ADDR-004`), Q2/`D-93` (nguồn file production).

---

## 11. Tự kiểm

- Mọi `file:dòng` ở §1.1 và trong thân đã đọc ở phiên N213 bằng `codegraph_explore`/`Read`. Chỗ không đọc ghi "chưa kiểm".
- Mọi bảng ghi module chủ `Address`; mỗi thay đổi schema có kế hoạch migration + đường lùi (§4.5); mỗi hợp đồng có chữ ký + bên gọi (§3.1, §3.2).
- Không thiết kế đường xoá PII; không suy đoán NCC (ADDR-003 không gọi NCC, SRS §7.3).

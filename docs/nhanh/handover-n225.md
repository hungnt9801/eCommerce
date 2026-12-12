# Handover N225 — WP-31 / hàng `W31-2` (chuỗi `gd3-2`) — F3 BE lát `2c` lượt ①② (đọc + ghi)

> Phiên `N225` · chuỗi `gd3-2` · WP-31 · hàng `W31-2` (`loai=code`, `F3 BE`; vai ORCH · be · qa · decider) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12/12/2026.
> Hàng `W31-2` **chưa xong**: lát `2c` xong lượt ① (đọc) và ② (ghi); còn lượt ③ (worker, probe, metric, ETO, `gen:api`, `route-check`) ⇒ `PH dodang`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** · `hooks.test.mjs` **49/49** · unit 3226 (số của `N224`, không đo lại đầu phiên) · `__EFMigrationsHistory` mới nhất `20261212003706_Added_Loyalty_Points` · postgres + redis healthy | — |
| `2c-1` lượt ① đọc (`be`+`qa`) | Permission `Loyalty.*` (6) + provider · 4 Setting (`LoyaltySettingDefinitionProvider`) · `LoyaltyProgramRuleDataSeedContributor` (`Loyalty.Domain/Seed`, `D-492` (2)) · `ILoyaltyAppService` 5 method đọc + `LoyaltyRuleLookup` (ngày VN, `D-499`) · `LoyaltyController` v1 (`balance`, `ledger`, `preview`, `adjustments`, `reconciliation`) · map HTTP `0001…0017` ở Host · `DbMigrator/appsettings.Development.json` (fixture seed). Unit **3226 → 3379** (+153), integration +42, **11 negative control** (NC-27…37) đỏ→xanh | `9de5ff4` |
| `D-500` (`decider`) | Q1: **không áp trần `MaxRedeemPercentOfOrder`** trong WP-31 (`preview.MaxRedeemable` = số dư khả dụng; `redeem.amount` là điểm; kiểm `0003`/`0001`/`0002` theo điểm); Q2: `Loyalty.View` chỉ nhân viên, bề mặt khách là nợ `WEB-*`. `check-agent-artifact.ps1 -Kind decision -Id D-500` exit 0 | `9de5ff4` |
| Sửa theo `qa` (lượt ①) | `GetAdjustmentsAsync` lọc `Status` bằng tên tường minh, ném `AbpValidationException` (400); seed và ngưỡng parse `AllowLeadingSign|AllowDecimalPoint` (dấu phẩy không còn là nghìn); `GET ledger` khách lạ ném `0004`; **DEFECT-2c-3**: `DbMigrator/Program.cs` truyền `EnvironmentName` ⇒ nạp `appsettings.{Env}.json` (trước đó fixture seed không bao giờ được đọc) | `9de5ff4` |
| `2c-2` lượt ② ghi (`be`+`qa`) | `RedeemAsync`/`VoidAsync`/`AdjustAsync`/`ApproveAdjustmentAsync`/`RejectAdjustmentAsync` qua `LoyaltyRedemptionWriter` + `LoyaltyAdjustmentWriter` (+ `LoyaltyWriteSupport`, `ILoyaltyIdempotencyKeyAccessor`, Host `HttpLoyaltyIdempotencyKeyAccessor`); `IIdempotencyGuard` (ngoại lệ `D-490`: ProjectReference `eCommerce.Messaging.Domain`, chỉ `using eCommerce.Messaging.Idempotency`); controller v1 thêm `POST adjust`, `adjustments/{id}/approve|reject` (redeem/void **không** ở v1). Unit **3379 → 3448** (+69), integration Loyalty **114/114**, **12 negative control** (NC-38…49) đỏ→xanh | `cc6e051` |
| DEFECT/OBS của `qa` | `DEFECT-2c-4` (ngưỡng `"0,5"` thành 5) đã sửa + 6 ca hồi quy + NC-49; `OBS-2c-5` (reject đồng thời) đóng: `ConcurrencyStamp` + `LaXungDotDuLieu ⇒ 0005` (`D-498`) | `cc6e051` |

**Số đo cuối (ORCH tự chạy lại sau `2c-2`):** `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** (bằng baseline, **0 warning mới**) · `dotnet test test/eCommerce.Tests` **3448/3448** (baseline `N224` 3226, **+222**) · integration đầy đủ: xem dòng "Integration đầy đủ" ngay dưới · `check-agent-artifact.ps1 -Kind testplan` (qa chạy) exit 0, 24/24 BR có trong testplan · `hooks.test.mjs` 49/49 (`.claude/**` không đổi). Migration **không** đổi (không `migrations add`, không áp DB dev).

**Integration đầy đủ:** `dotnet test test/eCommerce.IntegrationTests --no-build` **470/470** (15 phút 54 giây; baseline `N224` 411, **+59**), exit 0.

Tệp đổi: `modules/Loyalty/**` (Domain, Application, Contracts) · `src/eCommerce.Domain.Shared` (permission) · `src/eCommerce.Application.Contracts` (provider) · `src/eCommerce.HttpApi` (controller) · `src/eCommerce.HttpApi.Host` (map lỗi, accessor) · `src/eCommerce.DbMigrator` (Program, csproj, appsettings.Development) · `test/**` (qa) · `docs/tests/LOY-001-testplan.md` (§13–§14) · `docs/nhanh/decisions.md` (`D-500`) · `docs/agents/hang-doi-xem-lai.md` · tệp này. **0** migration; OpenAPI **đổi** (8 route v1 Loyalty) nhưng `pnpm gen:api` chưa chạy (lượt ③).

## 2. Chưa xong / cắt giữa

Cắt ở **điểm xanh** (build + unit + integration Loyalty xanh, cây sạch, không stash). Còn **lượt ③** của lát `2c`:

- `LoyaltyExpiryWorker` (TẮT, `Loyalty:Workers:Enabled=false`) + `LoyaltyOrphanRedemptionWorker` (`D-164` (3), `D-490` (1)(b)) + **`IOrderExistenceProbe`** (`Sales.Application.Contracts`) và hiện thực chỉ đọc ở `Sales.Application`.
- 7 metric (`eCommerceMetricNames` + `All`); ETO thông báo (`INotificationEvent`, `onUnitOfWorkComplete + useOutbox`; `D-45`/`D-168`: không đổi số dư bằng ETO).
- `pnpm gen:api` (chỉ phần Loyalty được đổi `schema.d.ts`); **`tools/route-check.ps1`** (ORCH tự chạy — script khởi động Host, đụng cờ `admin` ở DB dev, nên chạy có chủ đích): in route thật `/api/app/loyalty/**` (be dự kiến `POST /{id}/void`, `/{id}/approve-adjustment`… khác chuỗi arch §3.4), chứng minh `redeem`/`void` có/không route công khai, không có route `loyalty-earn-gateway`/`CustomerReturnGateway`/`PosStockGateway` (nợ `N222` §5 #3); ma trận 401/403 cho cả `/api/app/loyalty/**`.
- Test: `TC-34…37` (job mồ côi), `TC-28` (reflection `[UnitOfWork]`), `TC-49`/`TC-16`/`TC-50` thuộc `W31-4`.
- Ngoại lệ ranh giới: test chặn mọi `eCommerce.Messaging.*` ngoài `.Idempotency`; nếu `IOrderExistenceProbe` cần tham chiếu Sales ⇒ chỉ qua `Sales.Application.Contracts` (theo `D-490`).

## 3. Migration đã áp

Không có. DB dev giữ `20261212003706_Added_Loyalty_Points` (dump `artifacts/pg-dump/N223-W31-2.dump`). Không `pg_dump` mới (không chạm DB dev; mọi test integration dùng Testcontainers).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-500` | `TẠM CHỐT (DEC)` | Không áp trần % redeem trong WP-31 (không có tỉ lệ điểm→tiền trong Loyalty); `redeem.amount` là điểm; `Loyalty.View` chỉ nhân viên. `reviewBefore = release (kế toán duyệt lô M4) · rev lát W31-2c · mở WP-30 SAL-006 / WP-34 ACC-001`. Việc kèm: `ba` sửa SRS §6.1/§6.2/§9/§10 + arch §3.4/§5.3/§8.2 |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **BA/ARCH đồng bộ tài liệu — chặn mở `W31-4`** (gộp `N224` §5 #1 + lượt này). `ba` (SRS) / `arch` (`-arch.md`) ghi as-built:
   - (a) `D-499`, `D-500`; thứ tự khoá `Redeem → Account`; A2/A3 không ném `0009`; `DiemDaDao`, `Reversal` (`N224` §5.1).
   - (b) `PreviewRedeemDto` thêm `customerId`; `RedeemPreviewDto` thêm `minRedeemAmount`/`maxRedeemPercentOfOrder`, `maxRedeemable` = số dư khả dụng (`D-500`).
   - (c) Route reconciliation v1 là `/api/v1/loyalty/reconciliation` (không có `admin/`); route ABP của `redeem`/`void` chờ `route-check`.
   - (d) Host map thêm `0008`=400, `0013`/`0014`=500 (nếu không map ABP trả 403).
   - (e) Vị trí seeder `Loyalty.Domain/Seed` (không phải DbMigrator) + `appsettings.Development.json` của DbMigrator (DEFECT-2c-3 đã sửa `Program.cs`).
   - (f) `reject` nhận `reason` nhưng **không có cột lưu** (chỉ log/audit) — cần migration nếu muốn lưu (lát sau); `RedeemPointsDto.OrderId` bắt buộc (`0008`); `Customers:0018` không remap `0001`.
2. **Trần % redeem chưa có đường nào áp** (POS A1 lẫn `/redeem`) — nợ có chủ WP-34 `ACC-001`/WP-30 `SAL-006`, **chặn release**; WP-30 không nối Sales gọi `/redeem` khi chưa có `D-xx` (`D-500`).
3. **Idempotency `redeem`/`adjust`**: UoW ngoài không transaction để bản ghi `DangXuLy` commit ngay; tiến trình chết giữa commit lõi và `HoanThanh` ⇒ retry nhận `Messaging:0002` tới khi bản ghi hết hạn, unique DB vẫn chặn trùng. `rev` xem lại.
4. **Test còn hoãn** (testplan §13.5/§14.5): sai tenant ⇒ `0004` (chưa đo `IMultiTenant` — `src/**` không có `Configure<AbpMultiTenancyOptions>`); `TC-20`/`TC-25` chỉ 1 process (2 process thật ở `W31-4`); negative control tầng integration (bỏ khoá `Redeem` chạy `TC25*`); ca "Production bỏ qua `appsettings.Development.json`" chưa có (ca hiện có chỉ dùng biến môi trường).
5. **`IClock` cho `LoyaltyEarnGateway`** (`N224` §5 #1(f)) chưa làm — đổi ctor cổng sẽ vỡ `MoiTruongCong`; A3 `Reversal.OccurredAtUtc = DateTime.UtcNow`.
6. Quan sát `qa` (không chặn): `reconciliation` quét tenant chỉ quét khách có `LoyAccount`, mỗi khách một lần gọi directory (N+1, tối đa 500); `Customers:0003` (SĐT trùng) trả 403 ở `POST /api/v1/customers` (ngoài phạm vi Loyalty).
7. **Dọn dẹp:** `D:\scratch-n225` (bản sao ngoài repo `be` dựng để đo test, `rm -rf` bị chặn) — **người xoá**. Tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked, không `git add`.
8. **Còn nguyên:** nợ `N224` §5 #2–#9 (huỷ/trả `23505`, test reflection `IRemoteService` ngoài assembly quét, `GanDiemTich` dùng chung `Pos:0015`, huỷ-sau-trả đảo `tienHang` toàn phần, …), nợ `N222` §5 #2/#4, `B2`/`Y1` của `test-cong-kiem` (chủ `ops`/người, từ `N210`). **Chưa chạy `kiem-tat-ca.ps1`** ở phiên này — thuộc `dong-wp` (`W31-5`, Linux).
9. Hàng rào agent: cảnh báo "thiếu khối JSON cuối" ở `be`/`qa` là **dương tính giả** (mọi báo cáo đều có khối JSON — cùng mẫu `N221`–`N224`); 0 ghi ngoài vùng. `qa` chạm trần 60 lượt ở lượt ① (phải `SendMessage` bảo ghi báo cáo) — memory `rev-cham-tran-luot-diff-lon`; lượt ② `be` ≈ 1050 dòng diff (vượt ~600, phần lớn tệp mới).

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Xoá `D:\scratch-n225` và tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 2 | Lưu lý do `reject` bằng cột mới (cần migration lát sau) hay chỉ log/audit? | **Chỉ log/audit** tới khi FE (`W31-3`) cần hiển thị | `reject` bắt buộc `reason`, ghi log + audit | `decider` nếu `W31-3` đòi |
| 3 | Câu cũ `N220` §5 / `N224` §5 (PR nháp `tich-hop/gd3-2` → `main`; `.claude/scopes.json` cho `be` ghi `test/**`?) | như `N224` | — | như `N224` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W31-2` (xong lát `2c` lượt ①②) → mở lại `W31-2` làm lượt ③.**

- `PH next` trả `W31-2` (đang `dodang`); `PH start -Id W31-2` rồi làm **đúng lượt ③** (§2): 1 lượt `be` worker + `IOrderExistenceProbe` (Sales, chỉ đọc), 1 lượt `be` metric + ETO, rồi `qa` sau **mỗi** lượt (tuần tự; `be` không ghi `test/**`); ORCH chạy `pnpm gen:api` + `route-check`. Dặn `qa` **ghi báo cáo sớm** (đã chạm trần 60 lượt một lần).
- Đầu phiên: baseline (build 0 error / 8 warning, unit **3448**, `hooks` 49/49), kiểm `__EFMigrationsHistory`; **không** `migrations add`.
- Sau `W31-2`: `ba` + `arch` đồng bộ as-built (§5.1) trước khi mở `W31-4`; DOCREV kiểm nhanh.

```text
Trạng thái phiên: DỞ DANG W31-2 (xong lát 2c lượt 1-2) → mở lại W31-2 làm lượt 3.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `9de5ff4` (2c-1 + `D-500`) · `cc6e051` (2c-2) đã push; commit đóng phiên + push — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-2` **không** phải hàng `dong-wp` ⇒ không đẩy. **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `be` | 2 lượt + 3 `SendMessage` sửa (DEFECT-2c-3, ngưỡng, Status) | 0 ghi ngoài vùng; lượt ② tự dựng smoke trên bản sao ngoài repo (`D:\scratch-n225`) |
| `qa` | 2 lượt + 3 `SendMessage` (lượt ① chạm trần 60 lượt → vòng 2) | 0 ghi ngoài vùng; 11 + 12 đột biến đỏ→xanh, 1 đột biến đầu không đỏ ⇒ thêm ca (NC-44) |
| `decider` | 1 | `D-500` |
| ORCH | — | `PH`, baseline, tự đo lại build/unit, commit/push, handover |

Số lần chặn dừng: 0 (cảnh báo "thiếu JSON": dương tính giả). Ngoài vùng lọt: 0. Hạn mức `/usage`: chưa đo.

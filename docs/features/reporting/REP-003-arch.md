# `REP-003` — Kiến trúc liên module: tồn kho luân chuyển + hiệu suất kênh (`WP-33`)

> **v0.35**, 02/01/2027, vai **ARCH**, phiên **N342**, chuỗi `gd3-3`, hàng `W33-2`, nhánh `feat/gd3-wp33-bao-cao-ton-kenh`. Người đã ký v0.4 (`D-732`); v0.5 áp `D-737`…`D-739`, v0.7 áp `D-740` (DEC tạm chốt), v0.6 và v0.8 làm rõ lát 4b, v0.9 chỉ làm rõ log (§3.2), v0.10 áp `D-741` (DEC tạm chốt) và cắt lát 5, v0.11 áp `D-742` (DEC tạm chốt) và làm rõ lát 5b, v0.12 áp `D-743` (DEC tạm chốt), thêm lát 5c sửa hiệu năng, v0.13 áp `D-744` (DEC tạm chốt), chốt cách sửa của lát 5c theo số đo, v0.14 áp `D-745`, `D-746` (DEC tạm chốt), ghi lát 5c theo code và số đo, v0.15 áp `D-747`…`D-750` (DEC tạm chốt) trước lát 7a, v0.16 áp `D-751` (DEC tạm chốt), ghi kết quả lát 7a và hai nợ mới, v0.17 chốt cách xử lý lỗi ở bước tính thử của L2, v0.18 ghi bộ so kênh theo code và đóng lát 7b, v0.19 áp `D-752` (DEC tạm chốt) và làm rõ làn vòng quay của lát 8, v0.20 áp `D-753` (DEC tạm chốt), v0.21 ghi NFR-013 không đạt ở lát 8 và nêu phương án (§5.7), v0.22 áp `D-754`, `D-755` (DEC tạm chốt), v0.23 ghi số đo sau lát 8b (NFR-013 vẫn không đạt), áp `D-757`…`D-759` (DEC tạm chốt) cho lát 9a, v0.24 áp `D-760`, `D-761` (DEC tạm chốt), đóng lát 9b, v0.25 áp `D-762` (DEC tạm chốt) trước code lát 9c, v0.26 ghi lát 9c theo code và số đo (chưa đóng, vượt 30 giây), áp `D-763` (DEC tạm chốt), v0.27 ghi câu đọc gộp theo code, số đo lại và `D-764` (DEC tạm chốt), v0.28 đóng lát 9c trên nhánh và thêm một ca vào lần đo trước release, v0.29 ghi lát 10 theo code, áp `D-765`, `D-766` (DEC tạm chốt), v0.30 áp `D-767` (DEC tạm chốt) trước code lát 11, v0.31 sửa theo docreview vòng 14, v0.32 đóng lát 10, 11 trên nhánh và ghi lát 11 theo code, v0.33 áp `D-768`, `D-769` (DEC tạm chốt) và bổ sung §5.7.4 trước code lát 8c, v0.34 sửa §5.7.4 theo docreview vòng 15, v0.35 ghi hai chỗ của lát 8c theo code, xem §15.
> Thiết kế kỹ thuật của [`rep-003`](./rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) (gọi là **SRS**, v0.34) và phần sửa lượt chạy kẹt mà `D-719` giao cho `WP-33`. Không code, không sinh migration, không sửa SRS.
>
> **Quyết định nền:** `D-572`…`D-580`, `D-683`, `D-692`, `D-695`, `D-696`, `D-712`, `D-719`…`D-731`. SRS v0.13 đã áp hết các dòng đó và V1–V36; V36 (runbook giá vốn, §12.3) đã áp ở SRS v0.13; v0.14 chỉ sửa chữ theo code. Từ v0.5 thêm `D-737` (lát 4b), `D-738`, `D-739`; SRS không phải đổi theo ba dòng này. `D-740` (khung giờ của L1) sửa chữ NFR-003, NFR-005 đã ký; SRS v0.15 đã áp, chờ người ký (SRS §15.4).
> **Chữ ký:** `REP-003` đỏ cứng ⇒ G2 của tệp này là chữ ký **người**, DEC không tạm duyệt. Người đã ký G2 cho v0.4 ngày 29/12/2026 (`D-732`), tuổi tồn ở `D-733`. Phần v0.5, v0.7, v0.10 tới v0.16, v0.19, v0.20, v0.22, v0.23, v0.24, v0.25, v0.26, v0.27, v0.29, v0.30, v0.33 thêm (`D-737`…`D-755`, `D-757`…`D-769`) là TẠM CHỐT, duyệt theo lô trước release cùng các dòng tạm chốt khác của `WP-33`.
>
> **Dò code:** `codegraph_explore` 9 truy vấn, rồi `Read`/`Grep` lấy số dòng. Số đo ở §5.3 lấy trên PostgreSQL 17 của máy dev, trong `BEGIN … ROLLBACK`.
> Khuôn dùng lại: [`REP-002-arch`](./REP-002-arch.md) §4 (khoá), §5 (ghi ô), §7 (migration).

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đang có

| Việc | Hiện trạng | Nguồn |
|---|---|---|
| Lượt rebuild ba pha | Pha 1 `Queued → Running`; pha 2 mỗi ngày một UoW `requiresNew`; pha 3 ghi trạng thái cuối | `ReportRebuildWorker.cs:114-201` |
| Lượt `Aggregate` | Tạo và kết thúc trong **một** UoW cuối nhịp, nên hôm nay chưa bao giờ kẹt `Running` | `ReportingAggregationWorker.cs:102-114`, `:173-202` |
| Sổ lượt | Không có cột chống ghi đè: `RepRunLog` là `CreationAuditedEntity`, không `ConcurrencyStamp` | `RepRunLog.cs:18` |
| Khoá giao dịch | Ba không gian `3201`–`3203`, một hàm khoá có hạn chờ | `ReportingLockKeys.cs:39-45`, `CongKyChot.cs:88-124` |
| Đối chiếu | Lõi nằm `private` trong app service có `[Authorize]`; danh sách phép chiếu mặc định `{ BanHang, TonKho }`; chưa có nhịp L3 tự chạy | `ReportAdminAppService.cs:449-451`, `:613-660` |
| Fact đơn hàng | `RptFactSalesLines` nguồn `DonHang` có ngày, số lượng, thành tiền, VAT, đơn giá vốn đã chụp; **không** có kênh | `FactSalesLine.cs:24-70` |
| Ô `DonHang` rỗng | Bị xoá mà không để lại dòng nào mang mốc giờ | `TongHopBaoCaoService.cs:506-526` |
| Kho của đơn hàng | `Order.WarehouseId` chỉ gán ở `DatKhoVaNhanVien`, hàm này **0** bên gọi trong `modules/**`, `src/**`. DB dev: 440/440 đơn và 413/413 fact `DonHang` trống kho | `Order.cs:379-384`; đo 28/12/2026 |
| Sổ cái kho | Index có `(TenantId, WarehouseId, Sku, OccurredAtUtc)`; không index nào theo `CreationTime` hay `(TenantId, OccurredAtUtc)` | `InventoryDbContextModelCreatingExtensions.cs:219-243` |

### 1.2 Trong phạm vi

1. Một cơ chế kết thúc lượt chết cho rebuild lẫn job, và chặn chủ cũ ghi tiếp (§4).
2. Bốn bảng mới, ba phép chiếu mới, ba cổng đọc mới ở module nguồn (§2, §6, §7).
3. Làn L1 (tồn kho ngày, vòng quay), L2 (kênh), L3 (đối chiếu) (§5).
4. API đọc, xuất tệp, xem lệch, bốn quyền mới (§6.4, §8).

### 1.3 Ngoài phạm vi

- `IReportFactReader` cho `ACC-001`: `WP-34` (`REP-002-arch` §1.3).
- `RptGrossMarginSnapshot`: `D-699` bảo `W33-1` kiểm lại nhu cầu. Không màn hay cột nào của `REP-003` cần bảng này ⇒ không dựng.
- Dòng lệch `TonKho` (ảnh cũ của `WP-08`) của ngày đã qua vẫn chặn chốt kỳ (`D-578` (5)). Ảnh đó chụp lúc job chạy, không phải cuối ngày, nên sổ cái không tính lại được; nợ của `REP-001`, chặn release.
- Đường ghi `Order.WarehouseId`, `ShippingFeeActual`, `ChannelFeeAmount`: việc của Sales/ShippingHub. Riêng `WarehouseId`: `D-727` đề nghị người thêm vào WP của `D-702`; không lát nào của `WP-33` chờ câu đó.

---

## 2. Ranh giới module

```text
Host ──► Reporting.Application ──► Reporting.Application.Contracts ──► Reporting.Domain
              ├─(MỚI)─► Inventory.Application.Contracts    IStockLedgerReportReader
              ├─(MỚI)─► Sales.Application.Contracts        IOrderReportReader
              ├─(MỚI)─► ChannelHub.Application.Contracts   IChannelDirectory
              ├─(đã có)► Pricing.Application.Contracts     ICostPriceLookup
              └─(nợ WP-08, không mở thêm)─► Pos.Domain · Sales.Domain · Inventory.Domain
Reporting.EntityFrameworkCore ──► Reporting.Domain         cài ICongKyChot, IKhoaBaoCao, ICongGhiAnhTon, ICongDocAnhTon (lát 5c)
eCommerce.Application (app) ──► Reporting.Domain           cài IUnclassifiedTaxSkuLookup (MỚI)
```

| # | Luật áp dụng |
|---|---|
| R1 | **Hợp đồng đọc nằm ở module nguồn**, không ở Reporting như SRS §0.1 D3. `Inventory` và `Sales` đã là module, và `TC15` cấm module nguồn tham chiếu `eCommerce.Reporting.*` (`RepBatBienTests.cs:236`) nên chúng không thể cài interface do Reporting khai. Đây là khuôn `IDeliveredShipmentReader`, `ICostPriceLookup` đang chạy. |
| R2 | Ngoại lệ một cổng: `IUnclassifiedTaxSkuLookup` khai ở `Reporting.Domain`, cài ở `src/eCommerce.Application`. Module `Tax` không có dự án Contracts và luật đếm nằm ở app (`TaxUnclassifiedSkusWorker.cs:84-110`); app được phép tham chiếu module. Không thêm dự án mới, không sửa `eCommerce.slnx`. |
| R3 | Ba `ProjectReference` mới chỉ từ `eCommerce.Reporting.Application.csproj`; ba `*ApplicationContractsModule` gộp vào `[DependsOn]` sẵn có của `ReportingApplicationModule`. |
| R4 | Lớp mới của `REP-003` **không** dùng `IRepository<Order>`, `IRepository<OrderLine>`, `IRepository<InventoryItem>`, `IRepository<StockLedgerEntry>`. `TC02_TC76` (`RepBatBienTests.cs:113`) đang quét theo danh sách tệp được phép: **không** thêm tệp `REP-003` vào danh sách đó, và thêm hai kiểu kho vào biểu thức quét (giữ ngoại lệ as-built). `InventoryItem`, `StockLedgerEntry` nhìn thấy được qua tham chiếu bắc cầu nên chỉ test này chặn. |
| R5 | `TC15` thêm `ChannelHub.Application`, `Inventory.Application`, `Sales.Application` vào danh sách module nguồn. |
| R6 | Không FK, không transaction xuyên module, không sự kiện mới. Reporting chỉ ghi bảng của mình. |

---

## 3. Khoá

### 3.1 Khoá Redis

| Khoá | Ai giữ | Đổi gì |
|---|---|---|
| `report:tong-hop[:{tenant}]` | Lượt `REP-002` | Không đổi. `REP-003` **không** dùng |
| `report:rebuild:{tenant}:{projection}` | Rebuild, suốt ba pha | Không đổi |
| `report:aggregate:{tenant}:{projection}` | **Mới** — `ReportingLockKeys.Aggregate`. L1, L2 giữ suốt ba pha; L3 đêm giữ trong lúc so phép chiếu đó; L3 và `GET drift` thử 2 s | SRS §8.2 bảo dùng chung `report:tong-hop`; xem dưới |

Vì sao không dùng chung `report:tong-hop`: L1 có thể chạy hàng chục phút (§5.3). Trong lúc đó lượt `REP-002` và L2 sẽ bỏ nhịp, số kênh trễ quá 15 phút và `POST /aggregate` trả `409`. Khoá chung cũng không nói được **lượt nào** còn sống, mà `D-719` (2) cần đúng điều đó. Hai làn ghi hai bảng khác nhau; cùng bảng thì khoá ô ở §3.2 lo.

Hai khoá SRS dự kiến **bỏ**: `report:turnover:…` (khoá theo phép chiếu đã đủ) và `report:channel:…` (chỉ cần khi có consumer ETO, chưa làm). Khoá xuất tệp `report:export:…` cũng **bỏ** (`D-766` (2)): xuất tệp chỉ đọc, không khoá, không lưu tệp. Khoá `report:export:{tenantId}` của `REP-002` là việc khác, không đụng. `XC-003` §5 thêm bốn dòng `report:*` đang dùng thật.

### 3.2 Khoá giao dịch PostgreSQL

```csharp
// eCommerce.Reporting.Domain/VanHanh/IKhoaBaoCao.cs — cài ở eCommerce.Reporting.EntityFrameworkCore
public interface IKhoaBaoCao
{
    Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default);       // 3204, hạn ChoKhoaGhiGiay
    Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default);                // 3205
}
```

- Tách thân `CongKyChot.KhoaAsync` (`CongKyChot.cs:88-124`) ra lớp dùng chung; hai lớp cùng gọi. Giữ nguyên kiểm UoW transactional, hạn chờ và đổi `55P03` thành `eCommerce:Lock:0001`.
- `KhongGianGiuO = 3204`: khoá thứ hai = `KhoaTenant(tenant) ^ ((int)projection << 20) ^ ngay.DayNumber`. `DayNumber` hôm nay khoảng 740.000, nhỏ hơn 2^20 tới năm 2871, nên trong một tenant không trùng. Hai tenant trùng thì chỉ chờ thừa.
- `KhongGianDongLuot = 3205`: khoá thứ hai = gộp XOR bốn `int` của `runId` (hàm `KhoaTenant` sẵn có).
- `VongQuay` dùng `ngay = PeriodEnd` (`D-723` (2)). Một khoá phủ cả dòng tuần, tháng, quý kết thúc ngày đó.
- **Hạn chờ 3205:** bước dọn chờ 2 giây; chủ lượt chờ `ChoKhoaGhiGiay` (`ReportingOptions.cs:29`) ở cả ba pha. Chủ lượt hết hạn thì nhận `eCommerce:Lock:0001` và xử lý theo pha:

| Pha | Hết hạn thì |
|---|---|
| 1 | Bỏ nhịp, log `Warning`, cộng đúng 1 `lock_skipped_total{module=reporting}` (`D-737`, lát 4b). Rebuild: dòng vẫn `Queued`, nhịp sau thử lại. L1, L2: dòng của lượt chưa tạo (§4.4), nhịp sau chạy lại. Pha 1 nhận `0015` (dòng không còn `Queued`) thì chỉ log, **không** đếm |
| 2 (ngày D) | Ngày D lỗi như mọi lỗi ghi ngày: lượt dừng, pha 3 ghi `MotPhan`/`ThatBai` với mã `Lock:0001`. Cộng 1 `lock_timeout_total{module=reporting}`, dù hết hạn ở khoá nào (SRS §12, §13; lát 4b). Lượt L1/L2 log `Warning`, lượt rebuild log `Error`, đều kèm `LockKey` (`REP-003-Q26`, theo `D-579` (3)) |
| 3 | Log `Error` kèm `LockKey` (`REP-003-Q27`, theo `D-732`), dòng để nguyên `Running`. Khoá Redis nhả khi lượt thoát, nên bước dọn §4.1 kết thúc dòng ở nhịp sau |

**Khoá Redis bận** cũng cộng 1 `lock_skipped_total{module=reporting}` kèm log `Warning` (SRS §12 "Khoá đang bận"), mỗi lượt bỏ một lần. Chỗ còn thiếu là `report:rebuild` bận ở `ReportRebuildWorker.cs:123-128`, làm ở lát 4b. `DonCuaLanAsync` trả `false` đã tự đếm (`DonLuotChet.cs:98-106`) nên làn không đếm lại.

**Thứ tự trong UoW của một ngày D:**

```text
(0) khoá dòng lượt 3205 → kiểm còn là chủ (§4.2)          MỚI, đứng trước mọi việc
(1) khoá kỳ chốt 3201 shared → danh sách kỳ DaChot        GiuDeGhiAsync, có sẵn
(2) khoá ô 3204 (tenant, projection, D)
(3) cổng 0011 cho D
(4) đọc nguồn, tính ô
(5) DELETE ô D  →  (6) INSERT  →  (7) GhiCuaSo(D) trên dòng lượt đã khoá ở (0)  →  commit
```

Không có vòng chờ: mỗi UoW ghi giữ một dòng lượt, một ô, một phép chiếu. Bước dọn (§4.1) chỉ xin 3205. Chốt kỳ xin 3201 rồi 3203; đối chiếu chỉ xin 3203. Không đường nào xin 3205 sau khi đang giữ 3201 hay 3204.

---

## 4. Lượt chạy kẹt và chủ cũ (`D-719`) — một cơ chế cho mọi lượt

### 4.1 Nhận biết và kết thúc

Lớp mới `DonLuotChet` (`eCommerce.Reporting.Application`), hai cửa vào:

| Bên gọi | Phạm vi | Khoá |
|---|---|---|
| `ReportRebuildWorker`, đầu mỗi nhịp 60 giây, trước khi nhận việc | Mọi lượt `Status = Running`, `JobName ∈ {Rebuild, Aggregate}`, mọi tenant (tắt filter như `:50-56`, đổi tenant trước mỗi UoW) | Thử lấy khoá của lượt với thời gian chờ **0** |
| Làn L1, L2, ngay sau khi có khoá, trước pha 1 | Lượt `Aggregate` của đúng (tenant, phép chiếu) đó | Đang giữ sẵn |

```text
khoá = ReportingLockKeys.CuaLuot(jobName, tenant, projection)
       Rebuild                               → report:rebuild:{t}:{p}
       Aggregate, phép chiếu REP-003         → report:aggregate:{t}:{p}
       Aggregate, BanHang/TonKho             → report:tong-hop[:{t}]
không lấy được khoá Redis                    → để nguyên, không log lỗi
UoW requiresNew:
    GiuDongLuotAsync(runId, 2 giây)          → hết hạn: chủ còn đang ghi một ngày ⇒ để nguyên
    đọc lại dòng; Status khác Running        → thôi
    run.KetThucVangChu(lúc)                  → commit → log Warning theo SRS §13
```

`RepRunLog.KetThucVangChu(DateTime lucUtc)` chỉ gọi ba hàm chuyển trạng thái đang có: đủ cửa sổ ⇒ `HoanTat`; `WindowsDone > 0` ⇒ `MotPhan`; `0` ⇒ `ThatBai`. `LastErrorCode` của hai nhánh sau là hằng **`LuotMatChu`** (`RepRunLog.MaKetThuc.LuotMatChu`). Không phải mã lỗi nghiệp vụ: không ném, không vào `ReportingErrorCodes`, không cần map HTTP. Không tự chạy tiếp.

- **L1, L2 mà bước dọn hết hạn 3205:** dòng cũ còn `Running` nên pha 1 chắc chắn gặp `23505` ở `UX_RepRunLogs_TenantId_Job_Projection_DangChay`. Vì vậy làn **bỏ nhịp này**, log `Warning` kèm `runId`, không vào pha 1, không cập nhật `RptLaneMarks`; nhịp sau thử lại từ đầu.
- **Redis lỗi lúc thử khoá:** lời gọi ném ⇒ log `Error`, không kết thúc lượt nào. Không có bằng chứng thì không kết luận.
- Không có ngưỡng thời gian nào trong luật này.

### 4.2 Chủ cũ còn chạy

Chỉ kiểm `Status` là **không đủ**, hai lỗ:

1. Chủ cũ đọc dòng lúc còn `Running`, bước dọn commit xen vào, rồi chủ cũ ghi đè `CheckpointDate`.
2. Lượt đã bị kết thúc, người gọi `resume`, chủ mới đưa về `Running`. Chủ cũ đọc thấy `Running` nên ghi tiếp ngày 5 trong khi chủ mới mới xong ngày 3. Chủ mới ném `0015` ở ngày 4; chạy tiếp lần sau bắt đầu từ ngày 6 ⇒ **ngày 4 không bao giờ được tính lại mà không có lỗi**.

Chặn bằng hai thứ cùng lúc:

- **Số lần chạy:** cột mới `RepRunLogs.AttemptNo int NOT NULL DEFAULT 0`. `BatDau` cộng 1. Chủ nhớ số của mình sau pha 1.
- **Khoá dòng lượt 3205**, giữ từ đầu UoW ngày tới commit, nên không ai đổi dòng giữa lúc kiểm và lúc ghi.

```csharp
// RepRunLog — ném 0015 khi không còn là chủ
public void KiemConLaChu(int attemptNo);   // Status == Running && AttemptNo == attemptNo
```

Gọi ngay sau khi có khoá, trước `DELETE`. Pha 3 của chủ cũ cũng kiểm; không còn là chủ ⇒ log `Warning`, không ghi gì. Pha 1 giành khoá rồi mới `BatDau`, nên hai worker cùng nhặt một dòng `Queued` thì bên sau nhận `0015` và bỏ qua.

`D-719` (3) dự kiến 0 migration. Dùng `StartedAtUtc` làm số lần chạy cũng được mà không thêm cột, nhưng hai lần `BatDau` cùng một mốc giờ thì không phân biệt nổi, và test dùng đồng hồ đứng yên sẽ xanh giả. `WP-33` đằng nào cũng sửa CHECK của chính bảng này nên một cột có mặc định không thêm rủi ro.

### 4.3 `resume` và lượt không phải rebuild

| Ca | Làm gì |
|---|---|
| `resume` lượt có `JobName ≠ Rebuild` | `YeuCauChayLai` ném `0015` (guard đặt trong entity, `RepRunLog.cs:243`). Worker cũng lọc `JobName = Rebuild`; gặp dòng `Queued` loại khác ⇒ log `Error`, không đổi dòng |
| `resume` khi lượt `Rebuild` **khác** cùng phép chiếu đang `Queued`/`Running` | Kiểm trước bằng câu đọc như `ReportAdminAppService.cs:116-119`, rồi ghi theo khuôn dưới. Thấy lượt khác ở câu đọc hay gặp `23505` đều ⇒ **`eCommerce:Lock:0001`** (`409`), kèm `runId` của lượt đang chạy. Hôm nay lỗi này lọt ra thành `403 eCommerce:Db:0001` |
| Hai `POST /rebuild` cùng lúc | Ghi theo khuôn dưới; bên thua đọc lại bằng đúng hai câu `ReportAdminAppService.cs:105` và `:116-119`, trả lượt kia với `AlreadyRequested = true`. Lượt kia vừa xong nên không câu nào thấy ⇒ `Lock:0001`, không chèn lại |

**Khuôn ghi:** chèn (hoặc `YeuCauChayLai` + cập nhật) và `SaveChangesAsync` trong một UoW `requiresNew: true, isTransactional: true` **riêng**; bắt `23505` **bên ngoài** UoW đó; rồi mới đọc lại bằng UoW của request. Khuôn có sẵn: `LoyaltyAccountResolver.cs:69-81`. Không được bắt rồi đọc lại trong cùng UoW: sau `23505` PostgreSQL từ chối mọi lệnh tiếp theo của giao dịch, và entity vẫn chờ chèn nên lỗi lặp lại lúc đóng UoW.

Dùng lại hàm `LaTrungDuyNhat` (`ReportAdminAppService.cs:538-549`). 0 mã lỗi mới, 0 endpoint mới.

### 4.4 Khung ba pha dùng chung

Ba pha nằm ở `KhungLuotChay` (`KhungLuotChay.cs:57-181`, lát 1a tách ra từ `ReportRebuildWorker`); rebuild, L1 và L2 cùng dùng:

```csharp
public interface IBoGhiO                       // một cài đặt cho mỗi RepProjection; Transient, một thể hiện cho MỘT lượt
{
    RepProjection Projection { get; }
    Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct);   // bước (2)–(6)
}
```

Chia việc trong UoW của một ngày, số bước theo §3.2:

| Bước | Ai làm |
|---|---|
| (0) khoá dòng lượt, kiểm còn là chủ; (1) khoá kỳ chốt 3201, đọc danh sách kỳ `DaChot`; (7) `GhiCuaSo`, commit | Khung, cho **mọi** phép chiếu (`KhungLuotChay.cs:103-115`) |
| (2)–(6) khoá ô 3204, cổng `0011`, đọc nguồn, xoá, ghi | Bộ ghi của `REP-003` (lát 4a, 7a, 8), dùng `kyChot` khung truyền vào, không đọc lại kỳ |

- **`BanHang`, `TonKho`** bọc `ChayKhoangAsync`, `ChupTonKhoAsync`, không dùng `kyChot`, không xin 3204. Hai hàm đó vẫn tự xin 3201 rồi đọc lại kỳ (`TongHopBaoCaoService.cs:267`, `:284`); riêng `BanHang` xin tiếp 3202. So với trước lát 1a, mỗi ngày rebuild tốn thêm một lần xin 3201 và một câu đọc kỳ. Lần xin sau có ngay vì giao dịch đã giữ khoá đó. Hai lần đọc ra cùng danh sách, vì chốt kỳ và mở lại kỳ phải chờ 3201.
- Khung hết hạn chờ 3201 ⇒ ngày đó lỗi `Lock:0001`, xử lý như hàng "2 (ngày D)" ở §3.2.
- Ngày của rebuild là khoảng liền; ngày của L1/L2 là tập cho trước.
- **Dòng lượt của L1/L2 được chèn trong chính pha 1** (lát 4b). Hôm nay pha 1 đọc dòng `Queued` có sẵn (`KhungLuotChay.cs:80-85`), đúng cho rebuild. Làn không được chèn `Queued` ở một UoW trước đó: Host chết giữa hai UoW thì dòng nằm `Queued` mãi, bước dọn chỉ xét `Running`, còn `UX_RepRunLogs_TenantId_Job_Projection_DangChay` tính cả `Queued`, nên mọi nhịp sau gặp `23505`. `ChayAsync` thêm một tham số báo "lượt mới": pha 1 xin 3205 như cũ, gọi `BatDau` trên `ban` rồi `InsertAsync`, cùng một UoW. Pha 2, pha 3 không đổi. Dòng: `Aggregate`, `FromDate`/`ToDate` = ngày đầu/cuối của tập, `WindowsTotal` = số ngày, lý do `LyDoHeThong.TongHopDinhKy`, khoá `RepIdempotency.AggregateRun`.
- `ChayAsync` trả mốc giờ cả khi lượt `MotPhan` hay `ThatBai`. Làn phải đọc lại dòng theo `runId`; chỉ `Succeeded` mới là nhịp thành công.
- Không có bộ ghi cho phép chiếu ⇒ ném `InvalidOperationException` **trước** pha 1, dòng còn `Queued` (`KhungLuotChay.cs:67-69`). Cửa API chặn sớm hơn bằng `0013` (§9.1).

**Đường lùi của §4:** bỏ lời gọi `DonLuotChet` thì trở về như hôm nay; cột `AttemptNo` để nguyên. 0 dữ liệu phải sửa.

---

## 5. Các làn tổng hợp

### 5.1 Phép chiếu và điểm rẽ nhánh

| `RepProjection` | `MaChuoi` | Bảng | Ô |
|---|---|---|---|
| `TonKhoNgay = 2` | `ton-kho-ngay` | `RptInventoryDailySnapshots` | một ngày |
| `VongQuay = 3` | `vong-quay` | `RptInventoryTurnover` | mọi kỳ (tuần, tháng, quý) có cùng **`PeriodEnd`** |
| `HieuSuatKenh = 4` | `hieu-suat-kenh` | `RptChannelDailyPerformance` | một ngày |

`RepMismatchKind` thêm `SoLuong = 5`, `GiaTri = 6`. Xác nhận R1–R8 của SRS §3, sửa một và thêm hai:

- **R6 (sửa):** `VongQuay` cũng tính `soNgay` = số **ngày** của khoảng, không phải số kỳ. Vòng rebuild đi từng ngày và `GhiCuaSo` đòi cửa sổ đầu = `FromDate` (`RepRunLog.cs:173-178`). Ngày D ghi các kỳ có `PeriodEnd = D`; ngày không phải cuối kỳ nào thì ghi 0 dòng. Muốn dựng lại một kỳ thì khoảng rebuild phải chứa **ngày cuối** của kỳ đó.
- **R5 (thêm vế):** rebuild `TonKhoNgay` hoặc `VongQuay` có `ToDate ≥ hôm nay` ⇒ `0002`, dùng lại `KhoangChot.KiemDaKetThuc` (`KhoangChot.cs:52`): ngày chưa hết thì chưa có số cuối ngày, kỳ chưa hết thì chưa có dòng (`D-723` (4)).
  `HieuSuatKenh` có `ToDate > hôm nay` ⇒ `0002`, 0 dòng `RepRunLog`; `ToDate = hôm nay` chạy được vì ô kênh có số trong ngày (`D-739`, làm ở lát 7a). "Hôm nay" là ngày kinh doanh UTC+7 (`NgayHomNay()`). Đặt cạnh kiểm trên trong `StartRebuildAsync`, trước khi tìm theo khoá idempotency, bằng một hàm thuần **mới** trong `KhoangChot` có `lyDo` nói ngày chưa tới. Không gọi `KiemDaKetThuc` với ngày cộng 1 (câu báo lỗi sẽ sai), không đặt trong `KhoangChot.Kiem` (hàm dùng chung). `BanHang` không đổi.
- **R9:** `ReportRebuildWorker.cs:191-200` đặt gauge từ `RptWatermarks` cho **mọi** phép chiếu. Phép chiếu `REP-003` phải bỏ nhánh này, nếu không một lượt rebuild sẽ ghi đè gauge của làn bằng mốc của `REP-002`.
- **R10:** `ClosePeriodAsync` đếm dòng mở không lọc phép chiếu (`:277-278`). Khi công tắc §10 tắt thì chỉ đếm `Projection < 2`.

### 5.2 Mốc của làn — bảng `RptLaneMarks`

Mỗi (tenant, phép chiếu) một dòng: `ReadThroughUtc` (giờ **bắt đầu** của nhịp thành công gần nhất, lấy trước khi đọc nguồn) và `LastSuccessAtUtc` (giờ **kết thúc** của nhịp đó). Nhịp rỗng cũng cập nhật. Dòng tạo ở UoW riêng lúc nhịp đầu tiên bắt đầu (đã giữ khoá của làn), hai mốc trống. Chỉ làn cập nhật bảng này; rebuild thì không. Xét "đêm nay làn đã xong chưa" bằng `ReadThroughUtc` (§5.3, §5.6); gauge và độ mới trên API lấy `LastSuccessAtUtc`.

Bảng, `DbSet`, UNIQUE và CHECK đã có từ migration lát 2 (`20261229120019_Wp33_BaoCao_TonKho_Kenh.cs:134-149`, `:222-227`). Lát 4b **không cần migration**: chỉ thêm vào `RptLaneMark` constructor công khai và hàm `GhiNhanThanhCong(batDauUtc, ketThucUtc)`, vì entity hiện chỉ có constructor `protected`. Lùi: bỏ đăng ký worker, bảng để nguyên.

Cần bảng này vì hai việc, thiếu một là sai im lặng:

1. **Cửa sổ đọc lại phải dài ra khi job nghỉ lâu.** Cửa sổ cố định 3 ngày thì Host dừng 4 ngày là mất sự kiện của ngày thứ nhất. Cửa sổ = `[min(bây giờ − LookbackNgay, ReadThroughUtc − 15 phút), bây giờ]`; vẫn là cửa sổ chồng của `D-577` (2). Chưa có mốc ⇒ 30 ngày gần nhất (`KhoangTongHop.SoNgayLanDau`), cũ hơn thì rebuild.
2. **Gauge sống qua khởi động lại Host** (SRS §13). Cuối mỗi nhịp, trong `finally`: đọc một câu cho mọi tenant (tắt filter tenant), `reporting_watermark_lag_seconds{projection}` = `bây giờ − min(LastSuccessAtUtc ?? CreationTime)`. "Mỗi nhịp" gồm cả nhịp ngoài khung giờ đêm, nhịp bỏ vì khoá bận và nhịp lỗi. Mỗi worker chỉ đặt cho phép chiếu của làn nó chạy (4b: `TonKhoNgay`). Phép chiếu chưa có dòng mốc nào ⇒ không đặt. Câu đọc này lỗi ⇒ log `Warning`, không ném.

Không dùng lại `RptWatermarks`: cột `Nguon` ở đó là nguồn chứng từ và lộ ra API (`DoanhThuInput.nguon`), thêm giá trị là mở bộ lọc doanh thu cho giá trị vô nghĩa.

### 5.3 L1 — `TonKhoNgay`

**Worker mới** `ReportInventoryDailyWorker`, nhịp 5 phút, chỉ **bắt đầu** việc khi giờ Việt Nam trong `[1, 5)` và đêm nay việc đó chưa xong; việc đã bắt đầu thì chạy hết (`D-740`). Mỗi tenant: `TonKhoNgay` → `VongQuay` → kênh (chỉ khi L2 tắt) → L3, mỗi việc có điều kiện "đêm nay đã xong chưa" riêng (của L3 ở §5.6). Danh sách tenant và cách cô lập lỗi theo khuôn `ReportingAggregationWorker.cs:59-70`.

**`VongQuay` chỉ chạy khi mốc `TonKhoNgay` của tenant đã xong đêm nay** (`LanVongQuay.cs:87-93`), vì nó đọc ảnh tồn. Chưa xong ⇒ chờ nhịp sau, không ghi `RepRunLog`; kênh và L3 không phải chờ theo. Ảnh tồn lỗi nhiều đêm thì vòng quay cũng đứng, và kỳ vừa kết thúc hiện lệch `SoDong` nếu trong kỳ đã có ảnh (§5.6).

**Một nhịp của worker** (lát 4b chỉ có việc `TonKhoNgay`; các việc sau nối vào ở lát 5, 7b, 8):

- Nhịp là hằng 5 phút, không phải Setting; `RunOnStart = true`; log vô điều kiện ở câu lệnh đầu.
- Công tắc `Reporting:BaoCaoTonKhoKenh` tắt ⇒ log rồi thôi: không liệt kê tenant, không đặt gauge.
- Giờ Việt Nam = `IClock` (UTC) cộng `ReportingOptions.GioLechUtc`. Khung `[01:00, 05:00)` là hàm thuần. Ngoài khung ⇒ chỉ đặt gauge.
- **Khung chỉ chặn lúc bắt đầu** (`D-740` (1)(2)). Đầu nhịp tính một lần `ngayNhip` = ngày kinh doanh lúc nhịp bắt đầu, và `hanKhung` = 05:00 của `ngayNhip`, đổi ra UTC: `NgayKinhDoanh.BatDauUtc(ngayNhip, gioLech)` cộng 5 giờ.
  - Trước **mỗi** việc ghi (tenant kế tiếp; từ lát 7b, 8 cả `VongQuay`, kênh của cùng tenant): bây giờ ≥ `hanKhung` ⇒ không bắt đầu, thôi cả nhịp. So với `hanKhung`, không hỏi lại "giờ có trong `[1, 5)` không": tenant đầu chạy hơn 24 giờ thì 01:30 hôm sau lại nằm trong khung. Đêm mới là việc của nhịp sau.
  - **Kiểm lại lần hai ngay trước pha 1** (bước 6), cùng điều kiện và cùng `hanKhung`. Từ lần kiểm đầu tới pha 1 có thể đã chờ khoá Redis 2 giây và khoá 3201 tới `ChoKhoaGhiGiay` (30 giây). Quá `hanKhung` ⇒ không vào pha 1, 0 dòng `RepRunLog`, hai mốc đứng yên, nhả khoá, thôi cả nhịp. Đây không phải bỏ nhịp vì khoá nên không cộng metric khoá. Lần kiểm nằm ở worker, không ở `KhungLuotChay`, để rebuild không dính khung giờ.
  - Lượt **bắt đầu** nghĩa là đã vào pha 1. Từ đó chạy hết tập ngày; `KhungLuotChay` không có điều kiện dừng theo giờ. Pha 1 của làn xin khoá 3205 theo `runId` vừa sinh nên không phải chờ ai.
- **"Đêm nay đã xong"** = ngày kinh doanh của `ReadThroughUtc` bằng `ngayNhip` (`D-740` (4)). **Không** dùng `LastSuccessAtUtc`: lượt bắt đầu 01:00 ngày D, xong 00:30 ngày D+1 có `LastSuccessAtUtc` thuộc D+1, nên đêm D+1 sẽ bị bỏ. Kiểm trước khi xin khoá, và **kiểm lại sau khi có khoá**: hai Host cùng chạy thì bên sau có thể vừa chờ xong bên trước.
- Lỗi hoặc bỏ nhịp ⇒ nhịp 5 phút sau thử lại, tới hết 05:00. Lượt lỗi sau 05:00 thì chờ đêm sau. Không có trần số lần (trần 3 lượt là của L3). Mỗi lần **lỗi** để lại đúng một dòng `RepRunLog`; **bỏ nhịp** (kể cả vì Redis lỗi lúc xin khoá) thì không để lại dòng nào, xem bảng dưới.
- **Hai log `Warning`** (`D-740` (3), trường theo SRS §13), 0 metric mới:

| Log | Khi nào | Trường |
|---|---|---|
| Lượt quá giờ, đúng một dòng mỗi lượt | `ChayAsync` trả mốc kết thúc khác `null` **và** mốc đó ≥ `hanKhung`, dù lượt `Succeeded`, `MotPhan` hay `ThatBai`. So hai mốc UTC, **không** so giờ trong ngày: xong 00:30 ngày D+1 vẫn là quá 05:00 của ngày D | `runId`, tenant, giờ bắt đầu (`batDau`, bước 4), giờ xong (mốc vừa trả), số ngày (`WindowsTotal`) |
| Hết khung, một dòng gộp mỗi nhịp | Nhịp thôi vì chạm `hanKhung` và số tenant chưa chạy > 0 | Số tenant **chưa chạy vì hết khung**, đếm như dưới |

- **Cách đếm tenant chưa chạy** (`D-740` (3), SRS §13): tenant bị chặn ở một trong hai lần kiểm khung, cộng các tenant đứng sau nó trong danh sách, trừ tenant đã xong đêm nay.
  - Tenant đã tới lượt trong nhịp này thì **không** đếm, dù `MotPhan`, `ThatBai`, lỗi trước pha 1 hay bỏ nhịp vì khoá: ca đó đã có log riêng. Ví dụ A chạy tới 05:30 rồi `MotPhan`, B chưa chạy ⇒ ghi 1, không phải 2.
  - "Đã xong đêm nay" của các tenant còn lại đọc bằng một câu trên `RptLaneMarks` (tắt filter tenant); chưa có dòng mốc là chưa xong. Câu này lỗi ⇒ log `Warning` nói không đếm được, không ném.
- `ChayAsync` trả `null` (bỏ nhịp, mất chủ, pha 3 không có khoá) hoặc tập ngày rỗng ⇒ không ghi dòng "quá giờ"; các ca lỗi đó đã có log riêng.
- **Cần dừng giữa ngày** (`D-740` (5)): đặt `Reporting:BaoCaoTonKhoKenh = false` rồi khởi động lại Host. Ngày đã commit giữ nguyên; bước dọn §4.1 kết thúc lượt.
- **Nhịp của một tenant hỏng ngoài khung ba pha thì ghi gì** (`D-271`, `D-275` (2)(3); SRS §1 E2, §12). Mọi ca: hai mốc đứng yên, nhịp sau thử lại.

| Ca | `RepRunLog` | Log, metric |
|---|---|---|
| Bỏ nhịp vì khoá: Redis bận, bước dọn trả `false`, `Lock:0001` ở bước 5 hoặc pha 1 | 0 dòng | `Warning` và metric khoá theo §3.2 |
| Redis lỗi lúc xin khoá (bước 1) | 0 dòng | `Error` |
| Hết khung ở một trong hai lần kiểm | 0 dòng | `Warning` gộp |
| **Lỗi khác** ở bước 2–7 khi chưa có dòng nào mang `runId` của lượt | **Đúng một dòng `Failed`** | `Error` kèm tenant, `runId`; cộng 1 `reporting_projection_failed_total{projection=ton-kho-ngay, reason=error}` |

- **Dòng `Failed` đó** theo khuôn `ReportingAggregationWorker.cs:204-232`: UoW `requiresNew` riêng, sau khi UoW hỏng đã đóng; `Aggregate`, `TonKhoNgay`, `FromDate = ToDate = ngayNhip`, `WindowsTotal = 1` (chưa chắc có tập ngày nên lấy ngày của nhịp, như khuôn), `BatDau` rồi `ThatBai(NhatKyAggregate.MaLoi(ex))`, rồi mới chèn. Ghi dòng này cũng lỗi ⇒ `Error` thứ hai, không nuốt lỗi gốc.
- **Không chèn dòng `Failed` thứ hai cho lượt đã qua pha 1** (SRS §12). `runId` sinh một lần ở bước 4 và dùng cho cả lượt lẫn dòng lỗi; lỗi trước bước 4 thì sinh mới. Trước khi chèn, đọc lại theo `runId`: đã có dòng ⇒ pha 1 đã commit ⇒ chỉ log `Error`. Dòng còn `Running` thì bước dọn §4.1 lo.

**Một tenant, theo thứ tự.** Một scope DI, đổi `ICurrentTenant` trước mọi UoW; một `KhungLuotChay` cho một lượt, vì bộ ghi giữ số dư trong thể hiện đó.

1. Xin khoá Redis `ReportingLockKeys.Aggregate(tenant, TonKhoNgay)`, chờ 2 giây, giữ tới hết bước 7. Bận ⇒ `Warning` + `lock_skipped_total`, bỏ nhịp. Redis lỗi ⇒ ném, `Error`, sang tenant sau.
2. `DonCuaLanAsync(TonKhoNgay)`; `false` ⇒ bỏ nhịp (§4.1).
3. Chưa có dòng `RptLaneMarks` ⇒ tạo, UoW riêng. Đã xong đêm nay ⇒ thôi.
4. Sinh `runId`. `batDau` = bây giờ, lấy **trước** khi đọc nguồn. Đầu cửa sổ đọc lại theo §5.2, `LookbackNgay` là Setting của tenant (`DocLookbackNgay`).
5. Một UoW transactional ngắn: `GiuDeGhiAsync` lấy kỳ `DaChot`, `GetEarliestOccurredAsync(đầu cửa sổ)` đổi sang ngày kinh doanh, ngày ảnh nhỏ nhất và lớn nhất của tenant ⇒ `TapNgayTonKho.Tinh`. Đóng UoW rồi mới vào pha 1. `Lock:0001` ở đây ⇒ bỏ nhịp, `Warning` + 1 `lock_timeout_total`, **không** cộng `lock_skipped_total`, 0 dòng `RepRunLog`.
6. Tập rỗng ⇒ không tạo `RepRunLog`, coi là nhịp thành công, không cần kiểm khung vì không ghi ô nào. Có ngày ⇒ kiểm `hanKhung` lần hai, còn trong khung thì chạy khung (§4.4). Kỳ chốt chen vào sau bước 5 ⇒ `0011`, lượt dừng; nhịp sau lập lại tập.
7. Thành công ⇒ UoW riêng: `ReadThroughUtc = batDau`, `LastSuccessAtUtc` = giờ kết thúc. Lượt `MotPhan`, `ThatBai` hay bỏ nhịp ⇒ không đổi hai mốc, nên nhịp sau đọc lại đủ cửa sổ.

**Tập ngày** (hàm thuần `TapNgayTonKho`):

```text
từ  = min(ngày kinh doanh sớm nhất của bút toán có CreationTime trong cửa sổ, ngày ảnh lớn nhất + 1)
từ  = max(từ, ngày ảnh nhỏ nhất)          chưa có ảnh nào ⇒ hôm nay − 30
đến = hôm qua
bỏ các ngày thuộc kỳ DaChot                một log Information gộp
```

**Tenant chưa có bút toán kho nào: chấp nhận chạy tập 30 ngày mỗi đêm**, không thêm điều kiện bỏ qua.

- Tenant đó không bao giờ có ảnh nên `TapNgayTonKho.Tinh` luôn trả 30 ngày (`TapNgayTonKho.cs:22-37`). Mỗi đêm: 30 UoW ghi 0 dòng, một `RepRunLog` `Succeeded` có `RowsWritten = 0`, hai mốc tiến. Host luôn đứng đầu danh sách tenant (`TongHopBaoCaoService.cs:244`) nên môi trường nào cũng gặp ca này. Tập khác rỗng nên có dòng lượt là đúng SRS §12.
- Số không sai, và bộ ghi chỉ quét số dư đầu một lần cho cả lượt. Chi phí là một dòng lượt mỗi tenant mỗi đêm.
- **Cấm** bỏ qua khi "không có bút toán mới trong cửa sổ": tenant chỉ có bút toán cũ sẽ không bao giờ có lượt đầu.

Bút toán lùi ngày đổi số cuối ngày của **mọi** ngày sau nó, nên tính lại liền từ ngày sớm nhất tới hôm qua (`D-721` (4)(α)). `CreationTime` do ABP gán lúc lưu; `OccurredAtUtc` do bên gọi truyền (`StockReservationDtos.cs:49`, `:82`, `:92`; `StockDocumentDtos.cs:244`).

**Tính một ngày D** (hàm thuần `TinhTonNgay`):

| Cột | Công thức |
|---|---|
| `OpeningQty` | Σ sổ cái theo chiều `OnHand`, `OccurredAtUtc` < đầu ngày D |
| Sáu cột phân rã | Σ `QuantityDelta` của D theo loại (SRS §5.2; `SaleQty` theo `D-185`) |
| `ClosingOnHand` | `OpeningQty` + Σ phát sinh có dấu của D |
| `ClosingReserved`, `ClosingAvailable` | Cộng dồn chiều `Reserved`, `Holding`, `Damaged` tới hết D (`D-721` (1)); `Transferring = 0` |

- Mỗi (kho, SKU) từng có bút toán trước cuối D là một dòng, kể cả ngày không phát sinh.
- **Ngày mở đầu tiên sau kỳ chốt** (`D-722`): `OpeningQty` vẫn lấy từ sổ cái, **cấm** đọc từ ô D−1. Có bút toán lùi vào kỳ chốt thì số này được phép khác `ClosingOnHand` đã chốt của D−1; L3 ghi dòng lệch mở ở kỳ chốt (§5.6). Dòng đó không chặn chốt kỳ sau, vì `ClosePeriodAsync` chỉ đếm `FactDate` trong khoảng đang chốt.
- **Có chiều nào âm, hoặc `ClosingAvailable` âm** ⇒ ném `TonKhoAm` (`0006`, có sẵn) trước khi ghi, kèm kho, SKU, ngày; log `Error`. Không kẹp về `0`, không lấy số của `InvItems`.
- Giá trị tồn: `ICostPriceLookup.GetApprovedCostManyAsync` theo SKU phân biệt tại ngày D, rồi hàm thuần `GiaTriTon(closingOnHand, giaVon)`: không có giá vốn đã duyệt hoặc giá vốn khác VND ⇒ `NULL`. Bộ so (§5.6) gọi **đúng hàm này**.
- **Duyệt giá vốn không kích hoạt tính lại** (`D-728` (3)): tập ngày ở trên chỉ nhìn bút toán kho. Giá vốn duyệt muộn làm `InventoryValueAmount` cũ hoặc trống; đối chiếu thấy và chặn chốt kỳ; gỡ bằng rebuild (§7.3). Giá vốn của **dòng bán** thì không bộ so nào kiểm (`D-728` (6)), nên quên rebuild `BanHang` không bị chặn.
- Xoá bằng `DeleteDirectAsync` (một câu `DELETE`), không nạp 50.000 dòng về rồi xoá.

**Chèn qua cổng chèn lô, không qua `InsertManyAsync`** (`D-744` (2)–(4), lát 5c). Lý do: ABP giữ một sự kiện entity cho mỗi dòng và khử trùng bằng `O(n²)` lúc `CompleteAsync`; 50.000 dòng mất 348 s ([testplan](../../tests/REP-003-testplan.md) §13.2). Xoá change tracker không giúp gì. Cổng là hợp đồng **nội bộ** Reporting.

```csharp
// eCommerce.Reporting.Domain/BangTongHop/ICongGhiAnhTon.cs
public interface ICongGhiAnhTon
{
    Task ChenAsync(IReadOnlyList<RptInventoryDailySnapshot> dong, CancellationToken ct = default);
}

// eCommerce.Reporting.EntityFrameworkCore/CongGhiAnhTon.cs — ITransientDependency; lấy DbContext như KhoaBaoCao
public class CongGhiAnhTon : ICongGhiAnhTon, ITransientDependency
{
    public static IReadOnlyList<string> CacCot { get; }      // mọi cột của câu INSERT, kể cả TenantId; ca (v) so với model EF
}

// eCommerce.Reporting.EntityFrameworkCore/ChenLo.cs — thân chung, cạnh KhoaGiaoDich; lát 8 dùng lại
internal sealed record CotChen<T>(string Ten, string KieuPg, Func<T[], Array> Lay);     // ("Sku", "text", lo => Array.ConvertAll(lo, x => x.Sku))

internal static class ChenLo
{
    public const int CoLo = 10_000;
    public static Task ChenAsync<T>(IUnitOfWorkManager uow, ICurrentTenant tenant, Func<Task<DbContext>> layDb,
        string bang, IReadOnlyList<CotChen<T>> cacCot, IReadOnlyList<T> dong, CancellationToken ct) where T : class, IMultiTenant;
}
```

- **Câu lệnh**, mỗi lô một câu, chạy bằng `db.Database.ExecuteSqlRawAsync` nên tự dùng kết nối và giao dịch của `DbContext` đang mở:

```sql
INSERT INTO "RptInventoryDailySnapshots" ("TenantId", "Id", "BusinessDate", …)
SELECT @tenant::uuid, t.* FROM unnest(@p0::uuid[], @p1::date[], …) AS t
```

- Tên bảng, tên cột, kiểu là hằng trong code; mọi giá trị đi qua tham số. Mỗi tham số là một `DbParameter` tạo từ chính kết nối của `DbContext`, giá trị là một mảng, nên không phải thêm gói Npgsql vào dự án này. `CacCot` của ảnh tồn có đủ 20 cột: `TenantId` và 19 cột trong mảng. Giá trị tồn là `decimal?[]`, trống thì ghi `NULL`. Cấm chuỗi mở đầu bằng `"SELECT ` (ca `TC21`).
- **Ném `InvalidOperationException`**, theo thứ tự:
  1. Không có UoW giao dịch, hoặc `DbContext` không có giao dịch đang mở. Cùng điều kiện với `KhoaGiaoDich.cs:39-47`.
  2. Có dòng mà `TenantId` khác `ICurrentTenant.Id` (hai bên cùng trống là bằng nhau). Kiểm **mọi** dòng trước lô đầu tiên, nên 0 dòng được ghi. SQL thẳng không qua bộ lọc tenant, đây là hàng rào thay thế.
  3. Số dòng DB báo đã chèn khác cỡ lô.

  Danh sách rỗng: vẫn kiểm (1), không gửi câu nào. Cổng không bắt lỗi DB; lỗi ném ra thì UoW của ngày rollback, ô cũ còn nguyên.
- **Bên gọi duy nhất:** `BoGhiTonKhoNgay`, thay đúng một dòng `InsertManyAsync` (`BoGhiTonKhoNgay.cs:93`); constructor thêm `ICongGhiAnhTon`. Thứ tự khoá ô, cổng `0011`, đọc nguồn, xoá, chèn giữ nguyên. Vẫn dựng entity bằng constructor hiện có, nên `Id`, `TenantId`, `RunId` không đổi.
- **Sự kiện entity và audit của ABP không phát cho các dòng này.** Chấp nhận, **chỉ** cho `RptInventoryDailySnapshot`: bảng là `Entity<Guid>` trơn, không cột audit; repo không có handler sự kiện entity, `AutoEventSelectors`, `EntityHistorySelectors` hay `[Audited]`. Dấu vết của lượt ghi là `RepRunLog` và `RunId`. Ai cần nghe sự kiện của bảng này về sau phải sửa cổng trước. Bảng khác muốn dùng `ChenLo` phải xét lại đúng các điều kiện này.
- **Lùi:** trả lại dòng `InsertManyAsync`, một commit; 0 schema, 0 dữ liệu.

**Số dư đầu — chỗ tốn nhất.** Đo trên bảng tạm 5 triệu dòng (908 MB, `work_mem` 4 MB, một luồng, 25.000 cặp kho–SKU):

| Câu | Thời gian |
|---|---|
| Gộp số dư **và** phát sinh trong một câu, nhóm theo biểu thức ngày | 33,7 s — vượt NFR-005, bộ lập kế hoạch đoán sai số nhóm |
| Số dư trước đầu ngày D, nhóm theo (kho, SKU, loại) | 9,1 s |
| Phát sinh của một ngày (57.600 dòng), có index `(TenantId, OccurredAtUtc)` | 0,3 s |
| Tìm bút toán theo `CreationTime` 3 ngày, có index | 0,1 s |

Vì vậy:

1. Hai câu tách riêng, hai index mới (§7.2). Không gộp vào một câu.
2. Quét số dư **một lần cho cả lượt**. Ngày D dùng số cuối ngày mà chính lượt đó vừa tính từ sổ cái, giữ trong bộ ghi, **chỉ khi ngày vừa tính đúng là D−1**. Tập ngày có khoảng trống (kỳ mở, kỳ chốt, rồi kỳ mở) thì quét lại số dư trước đầu ngày D.
3. Trước khi dùng số giữ trong bộ nhớ, **sau khi có khoá ô**, hỏi lại: có bút toán nào `CreationTime ≥ (lúc quét − 5 phút)` mà `OccurredAtUtc` < đầu ngày D không? Có ⇒ quét lại số dư. Nhờ vậy số ghi xuống vẫn là số đã kiểm dưới khoá (`D-579` (2), TC-47 (iv)).

**Ngưỡng:** suy tuyến tính thì câu số dư chạm 30 s ở khoảng 15 triệu bút toán; Npgsql cũng tự huỷ lệnh sau 30 s, tức là L1 dừng hẳn chứ không chậm dần. Cổng đọc ghi log `Information` với `DurationMs` và số dòng nhóm; quá **10 s** ⇒ `Warning`. Cách đo thêm: `SELECT count(*) FROM "InvStockLedger"` trước mỗi release. Vượt 10 s ở production thì mở việc: bảng số dư theo tháng do `Inventory` sở hữu, giữ nguyên hợp đồng §6.2. `WP-33` không dựng trước.

### 5.4 `VongQuay`

Chạy sau `TonKhoNgay`. Kỳ: tuần (thứ Hai tới Chủ nhật), tháng, quý dương lịch. Chỉ tính kỳ **đã kết thúc** (`PeriodEnd ≤ hôm qua`, `D-723` (4)).

- **Ô = một `PeriodEnd`** (`D-723` (2)). UoW của ngày D: khoá 3204 với D, cổng `0011` cho D, `DELETE … WHERE PeriodEnd = D`, rồi ghi mọi kỳ kết thúc ở D (nhiều nhất ba: tuần, tháng, quý). Trong một ô, `PeriodStart` phân biệt loại kỳ.
- **Vì sao không theo `PeriodStart`:** ô `01/10` gồm cả tháng 10 lẫn quý 4, nên ghi quý 4 sẽ xoá dòng tháng 10 đã chốt.
- **Cổng kỳ chốt** (`D-723` (1)): chỉ xét `PeriodEnd`. Ngày đầu hay giữa kỳ đã chốt thì vẫn ghi, vì snapshot và fact của ngày đó không đổi nữa. Lượt tự động bỏ ô có `PeriodEnd` thuộc kỳ `DaChot` và log một dòng; rebuild thì gặp `0011` như mọi phép chiếu.
- **Ô phải tính lại** = `PeriodEnd` của các kỳ sau:
  - Kỳ kết thúc trong cửa sổ đọc lại (§5.2) mà **thiếu dòng**, nghĩa là kỳ không có dòng vòng quay nào trong khi có ảnh tồn trong kỳ. Kỳ có dòng nhưng thiếu vài cặp thì không xét ở đây: hai nhánh dưới tính lại, còn sót thì bộ so bắt (§5.6).
  - Kỳ có ngày `TonKhoNgay` vừa ghi nằm trong `[PeriodStart − 1, PeriodEnd]`. Lấy ngày từ `RepRunLogs` của `TonKhoNgay`, cả `Aggregate` lẫn `Rebuild`, bắt đầu hoặc kết thúc trong cửa sổ, khoảng `FromDate`..`CheckpointDate` (gồm cả phần đã commit của lượt lỗi). Khác L3, nơi chỉ lấy `Aggregate`.
  - Kỳ có ô `RptAggDailySales` với `AggregatedAtUtc` trong cửa sổ (giá vốn bán đổi).
- **Không bỏ ngày ảnh tồn chỉ vì ngày đó nay đã chốt:** nó có thể được ghi trước lúc chốt. Ví dụ rebuild `TonKhoNgay` tháng 9 rồi chốt tháng 9 trong cùng ngày 14/10: tuần 28/09–04/10 còn mở và phải tính lại. Chỉ `PeriodEnd` quyết định việc bỏ ô (gạch đầu dòng trên).
- **Tập dòng của một kỳ** = mọi (kho, SKU) có ít nhất một snapshot trong `[PeriodStart, PeriodEnd]`. Bộ ghi và bộ so (§5.6) dùng chung một hàm lập tập này; hai cách tính khác nhau thì kỳ kẹt `0014`.
- **Số dư hai đầu:** chép dòng snapshot của `PeriodStart − 1` và `PeriodEnd`. Số lượng **và** giá trị đầu kỳ luôn cùng một dòng, kể cả dòng đã chốt; vì vậy tồn đầu kỳ ở đây có thể khác `OpeningQty` của bảng ngày (`D-722` (3)). Xét thiếu ảnh theo từng (kho, SKU):
  - Thiếu ảnh `PeriodStart − 1` ⇒ `OpeningQty` của ngày đầu tiên có ảnh trong kỳ. Số đó khác `0` thì giá trị trống, cả dòng `CostMissing`; bằng `0` thì giá trị đầu kỳ là `0` (SRS §5.2, `D-576` (2)), trừ ca ngay dưới.
  - **Ảnh tồn bắt đầu giữa kỳ** (`D-753`). Gọi F là ngày nhỏ nhất có ảnh trong kỳ, tính trên cả tenant. Giá trị đầu kỳ của một cặp là **chưa biết**, cả dòng `CostMissing` kể cả khi `OpeningQty = 0`, khi đủ bốn điều:
    1. không cặp nào của tenant có ảnh ngày `PeriodStart − 1`;
    2. F > `PeriodStart`;
    3. ảnh đầu tiên của cặp đúng ngày F;
    4. tenant đã có hàng trước F: có cặp ở ngày F mang `OpeningQty` khác `0`, hoặc sổ cái có bút toán trước đầu ngày F (`GetEarliestOccurredAsync`, chỉ gọi khi vế đầu sai).

    `OpeningQty` vẫn ghi theo ngày F. Cặp có ảnh đầu tiên **sau** F là hàng mới, giá trị `0` là số thật: `TinhTonNgay` ghi mọi cặp từng có bút toán, kể cả tồn `0`. Muốn có số thì rebuild `TonKhoNgay` từ `PeriodStart − 1` rồi `VongQuay`; ngày đó đã chốt thì chỉ rebuild được từ `PeriodStart`, và cặp còn tồn đầu kỳ vẫn trống.
  - Thiếu ảnh `PeriodEnd` ⇒ `ClosingQty` lấy `ClosingOnHand` của ngày cuối cùng có ảnh trong kỳ, và cả dòng `CostMissing`, **kể cả khi số đó bằng `0`**: chưa biết tồn thật của ngày cuối kỳ. Khi `TonKhoNgay` ghi ngày đó thì làn đêm tính lại kỳ.
- **`CogsAmount`:** `GROUP BY WarehouseId, Sku, Quantity, CostUnitAmount` + đếm trên fact, rồi `TinhLaiGop.GiaVon` (khuôn `REP-002-arch` §6.4).
- **Fact trống kho** (`D-724`): trong kỳ, SKU có ít nhất một dòng fact trống `WarehouseId` ⇒ **mọi** dòng kho của SKU đó `CostMissing = true`, năm số `CogsAmount`, `OpeningValueAmount`, `ClosingValueAmount`, `TurnoverRatio`, `DaysOfInventory` cùng `NULL`. Số lượng vẫn đủ. `MovementClass`: có tồn mà không xuất bán ⇒ `Dead`, còn lại ⇒ `Unclassified`. Lý do thiếu lộ ra ở DTO (§6.4), không thêm cột.
- `TinhVongQuay` là hàm thuần theo SRS §5.2, `D-576`; ngưỡng đọc từ Setting `Reporting.MovementClassThresholds`.
- **Ngưỡng là cận trên, tính cả** (`D-752` (1)). Với `30,90,180`: `DaysOfInventory` ≤ 30 ⇒ `Fast`, 31–90 ⇒ `Moving`, 91–180 ⇒ `Slow`, > 180 ⇒ `Dead`. Đổi Setting chỉ có hiệu lực từ lần tính sau; kỳ mở muốn theo ngưỡng mới thì rebuild `VongQuay`, kỳ đã chốt giữ nhãn cũ (`D-752` (3)).

### 5.5 L2 — `HieuSuatKenh`

Chạy trong `ReportingAggregationWorker`, cho từng tenant, **sau** khi UoW của lượt `REP-002` đã đóng (kể cả khi lượt đó lỗi hoặc bỏ nhịp: fact đã commit vẫn đúng), ở scope DI riêng. Không khai Setting nhịp thứ hai.

**Tập ngày đích** (hợp của năm phần). Hàm thuần `TapNgayKenh` trả hai tập, chia theo luật ngay dưới bảng: `Ghi` (lượt ghi) và `ChiSo` (chỉ đưa cho L3 so, §5.6):

| # | Nhặt gì | Ngày đích |
|---|---|---|
| a | Ô `RptAggDailySales` nguồn `DonHang` có `AggregatedAtUtc` trong cửa sổ | Ngày của ô |
| b | Ngày có `RevenueOrderCount > 0` trong bảng `REP-003` mà **không còn** ô `DonHang` | Ngày đó (`D-720` (3)) |
| c | Sự kiện đếm có mốc hệ thống (`RecordedAtUtc`, §6.3) trong cửa sổ: đơn tạo, huỷ, hoàn, tiền hoàn thành công | `NgayDemSuKien.Tinh` dưới đây |
| d | Đơn có trục đối soát đổi trong cửa sổ (`OrdStatusHistory`, trục `Reconciliation`) | Ngày fact của đơn: cờ `CodUnreconciled` đổi mà fact không đổi |
| e | Kỳ có `ClosedAtUtc` hoặc `ReopenedAtUtc` trong cửa sổ | Ngày gốc và ngày của mốc hệ thống, với mọi sự kiện đếm có ngày gốc thuộc kỳ đó mà hai ngày khác nhau (`D-577` (6)) |

```csharp
public readonly record struct NgayDem(DateOnly Ngay, bool ThuocAnhChot);

public static class NgayDemSuKien   // hàm thuần, D-577 (3)(4); một cài đặt cho tập ngày, tính ô và bộ so
{
    public static NgayDem Tinh(DateOnly ngayGoc, DateTime mocHeThongUtc, IReadOnlyList<KyDaChot> kyChot, int gioLech);
}
```

`d` = ngày gốc, `m` = mốc hệ thống, `s` = ngày UTC+7 của `m`, `ChotLucUtc` = `RepPeriodClose.ClosedAtUtc` (`ICongKyChot.cs:4`):

| Ca | `Ngay` | `ThuocAnhChot` |
|---|---|---|
| `d` không thuộc kỳ `DaChot` nào | `d` | `false` |
| `d` thuộc kỳ K, `m ≤ K.ChotLucUtc` | `d` | `true` |
| `d` thuộc K, `m > K.ChotLucUtc`; `s` không thuộc kỳ `DaChot` nào | `s` | `false` |
| như trên, `s` thuộc kỳ K2, `m ≤ K2.ChotLucUtc` | `s` | `true` |
| như trên, `s` thuộc K2, `m > K2.ChotLucUtc` | `s` | `false` ⇒ bên ghi gặp cổng `0011` |

**Hai bên dùng kết quả khác nhau:**

- **Tính ô và bộ so** đếm mọi sự kiện có `Ngay = D`, **kể cả** `ThuocAnhChot = true`. Nhờ vậy ô của ngày đã chốt tính lại vẫn ra đúng số lúc chốt, và sự kiện commit trễ sau lúc chốt hiện thành lệch (`D-577` (3)(4)).
- **Lập tập ngày**, phần (c): `ThuocAnhChot = true` ⇒ không vào `Ghi`, vào `ChiSo`, log `Information` gộp (số sự kiện, kỳ). `false` ⇒ vào `Ghi`, **kể cả khi `Ngay` thuộc kỳ `DaChot`**, để cổng ném `0011` (`D-577` (5), `D-720` (7)); không được lọc im lặng.
- Phần (a), (b), (d), (e): ngày mở vào `Ghi`. Ngày `DaChot` của (e) vào `ChiSo`; của (a), (b), (d) thì bỏ, vì ô ngày chốt đứng yên.

**Vì sao so mốc với cả K2:** tuần 22–28/12 chốt 29/12 09:00; đơn huỷ lúc 28/12, ghi 29/12 10:00, đã đếm vào 29/12; kỳ 29–31/12 chốt 01/01 09:00. Nhịp 09:05 đọc lại sự kiện này. Không so với K2 thì `0011` ở 29/12, lượt dừng, `ReadThroughUtc` không tiến, cửa sổ dài ra mãi và L2 đứng tới khi mở lại kỳ. Ô 29/12 chưa kịp đếm nó thì chốt K2 đã thấy lệch và ném `0014`, nên bỏ ở đây không mất gì. Từ `D-712` chỉ chốt được kỳ đã hết ngày, nên hàng cuối bảng chỉ còn gặp khi có dòng kỳ ghi ngoài cửa chốt; giữ làm hàng rào.

Phần (e) làm cho việc mở lại rồi chốt lại kỳ tự đúng, không cần runbook liệt kê ngày. Chưa có nhịp L2 nào giữa hai lần thì chốt kỳ thấy lệch và ném `0014`. Mở lại K mà ngày dời `s` đã nằm trong kỳ K2 **đã chốt**: sự kiện quay về `d`, ô `s` không sửa được nên đếm dư một; `s` nằm trong `ChiSo` nên L3 ghi dòng lệch mở ở K2. Muốn hết thì mở lại cả K2; dòng đó không chặn chốt lại K.

Kỳ chốt chen vào giữa lúc lập tập và lúc ghi ⇒ ngày đó gặp `0011`, lượt dừng; nhịp sau lập lại tập là qua.

**Bỏ ngày giống hệt trước pha 1** (`D-686` (1)): cửa sổ 3 ngày làm phần (c) nhặt lại cùng các ngày ở mọi nhịp. Trước pha 1, tính thử từng ngày mở của `Ghi` bằng đúng hàm tính ô, ngoài khoá, chỉ đọc; kết quả giống hệt ô đang có ở **mọi** cột số và cờ (kể cả `CodUnreconciled`) thì bỏ ngày đó. Không còn ngày nào ⇒ không tạo `RepRunLog`, vẫn cập nhật `RptLaneMarks`. Ngày `DaChot` trong `Ghi` không được bỏ ở bước này. Ngày còn lại vẫn tính lại từ đầu sau khi có khoá. Hệ quả: `LastAggregatedAtUtc` của ô không nói số mới tới đâu; API lấy độ mới từ `RptLaneMarks.LastSuccessAtUtc`.

**Tính thử gặp lỗi** (`GiongHetAsync` của `LanHieuSuatKenh`): tính thử chỉ để bỏ bớt ngày, không quyết định ngày nào lỗi.

| Lỗi khi tính thử ngày D | Xử lý |
|---|---|
| `BusinessException`, tức lỗi dữ liệu của ngày đó: `0005`, `0001`, thiếu biểu thuế (`TaxErrorCodes.NoEffectiveTaxRate`) | **Giữ D trong tập**, thử tiếp ngày sau. Không ghi dòng `Failed`, không cộng metric, không log thêm ở bước này |
| Mọi loại khác: huỷ (`OperationCanceledException`), hết hạn chờ, lỗi CSDL hay kết nối, lỗi lập trình | **Ném ngay**, như lỗi trước pha 1 (§5.3): một dòng `Failed` mang ngày hôm nay, 0 ngày được ghi, mốc đứng yên |

- **Kết quả:** khung ba pha tính lại D dưới khoá và gặp lại lỗi ở đúng ngày đó (§3.2, pha 2). Ngày trước D đã commit; D và ngày sau D chưa ghi. Lượt là `MotPhan`, hoặc `ThatBai` khi D đứng đầu tập. `LastErrorCode` là mã của D, log của khung nêu D, metric `reason=error` cộng đúng 1. Mốc đứng yên nên nhịp sau thử lại. Dữ liệu được sửa giữa hai lần tính thì D ghi bình thường.
- `FromDate` của dòng lượt là ngày đầu tập, chỉ trùng D khi không còn ngày nào trước D phải ghi. Tìm ngày lỗi bằng log, không bằng `FromDate`.
- Lỗi tiền hoàn: `DocTienHoan` log `Error` ở cả hai lần tính. Chấp nhận.
- **Không áp cho lỗi lúc lập tập.** Phần (c), (e) đọc tiền hoàn của cả cửa sổ; khoản hoàn hai mốc trống ném `0005` khi chưa có tập, và không biết ngày để giữ. Cả tenant dừng, 0 ngày được ghi, đúng hệ quả đã nhận ở `D-748` (4), §10 K8.

**Tính ô ngày D:**

- **Nhóm tiền:** fact `DonHang` của D, gộp theo `DocumentId`; tra `Order` theo lô ≤ 1000 để lấy kênh, shop, chiết khấu chứng từ, phí ship thu, phí sàn, phí ship trả. Tiền hàng, thuế, số lượng, giá vốn lấy từ fact. Không gọi `XepNgayGhiNhan`, không đọc cờ `Reporting:DonHangTheoMocGiao` (`D-720` (1)(6)). Đơn có fact mà cổng Sales không trả ⇒ ném `DongMoCoi` (`0005`), không bỏ qua.
- **Nhóm đếm và tiền hoàn:** đọc sự kiện có `OccurredAtUtc` **hoặc** `RecordedAtUtc` trong ngày D, giữ sự kiện có `NgayDemSuKien.Tinh(…).Ngay = D`, không xét `ThuocAnhChot`.
- **LG1, LG2:** thêm hai hàm vào `TinhLaiGop`: giá vốn trống ⇒ cả hai trống; phí trống ⇒ không trừ, và đếm vào `ShippingFeeMissingCount`/`ChannelFeeMissingCount` (`D-692`). `LaiGop` sẵn có không dùng được vì nó trả trống khi phí trống (`TinhLaiGop.cs`, hàm `LaiGop`).
- `CodUnreconciled` (`D-726`): `true` khi nhóm tiền của ô có đơn với `CodAmount` khác `0` **hoặc trống**, và `ReconciliationStatus` là `AwaitingReconcile` hoặc `Mismatched`. Hôm nay gần như ô nào có doanh thu đơn hàng cũng bật cờ.
- `SettlementPending` theo `Channel.Type` qua `IChannelDirectory`, chỉ bật khi ô có nhóm tiền. Kênh không có trong danh mục ⇒ ném `NguonKhongHopLe` (`0001`), không đoán; áp cho **mọi** ô, kể cả ô chỉ có số đếm hoặc tiền hoàn (§10 K12).
- Đơn khác VND: xử lý như `REP-002` đang làm (không quy đổi, không tách dòng) để hai báo cáo bằng nhau, kèm `Warning`.

**Ánh xạ huỷ, hoàn** (nợ `D-573` (3); theo `OrderStateMachine.TinhTrangThaiSuyRa`):

| Loại | Dòng `OrdStatusHistory` được nhận |
|---|---|
| Huỷ | Trục `Closure` vào `ReturnStatus.Cancelled` (5), hoặc trục `Fulfillment` vào 14, 15, 16 |
| Hoàn | Trục `Fulfillment` vào `Returned` (8), hoặc trục `Closure` vào `ReturnStatus.Returned` (4). `PartiallyReturned` không tính |

"Dòng đầu tiên" chọn theo `(CreationTime, Id)`, không theo `OccurredAtUtc`: dòng ghi sau mà mang giờ sớm hơn sẽ đổi ngày của sự kiện đã đếm và ô cũ không ai tính lại.

**`RefundAmount`** (`D-729`): Σ `OrdRefunds.Amount` có `Status = Succeeded`, vào **ngày hệ thống ghi nhận hoàn thành công**. Hai mốc do cổng Sales trả, đã đúng nghĩa:

| Cách hoàn | `OccurredAtUtc` (ngày gốc) | `RecordedAtUtc` (mốc hệ thống) |
|---|---|---|
| Tay (`Method = Manual`) | `OrdRefunds.OccurredAtUtc` | `OrdRefunds.CreationTime` |
| Qua cổng (`Method = Original`) | `OccurredAtUtc` của **dòng lịch sử ghi kết quả** | `CreationTime` của cùng dòng đó |

- **Cấm** dùng mốc của `OrdRefunds` cho lần hoàn qua cổng: đó là lúc gửi lệnh, không đổi khi có kết quả (`OrderRefund.cs:117-118`).
- **Ghép:** bảng lịch sử không có mã lần hoàn. Trong một phiếu, lần hoàn qua cổng `Succeeded` thứ k theo `AttemptNo` ứng với dòng thứ k theo `VersionAfter` có `Axis = 'Refund'`, `ReasonCode = 'KET_QUA_CONG'`, `ToStatus` là `Succeeded` hoặc `Pending` (hoàn một phần).
- **Hai bên lệch số lượng, theo cả hai chiều ⇒ `DongMoCoi` (`0005`)**, ô không ghi, không lùi về giờ gửi lệnh (`D-729` (2), `D-748`). Sales không dùng được mã lỗi của Reporting, nên cổng báo bằng **hai mốc trống**:
  - Còn lần hoàn qua cổng `Succeeded` nhưng số dòng kết quả thành công không khớp: trả **mọi** lần hoàn đó của phiếu.
  - Có dòng kết quả thành công mà **không còn** lần hoàn qua cổng `Succeeded` nào: trả đúng **một** dòng, `RefundId` trống, `Amount = 0`.
- **Không đọc được phiếu trả (`D-749`) hoặc đơn (`D-750`) của khoản hoàn, tay hay qua cổng ⇒ cũng `0005`**, cũng báo bằng hai mốc trống. Không suy kênh từ phiếu khi mất đơn: không biết shop, mà ô shop trống nghĩa là "đơn không có shop" (`D-180`). Đọc được đơn và đơn không có shop thì **không** phải lỗi.
- **Reporting có một chỗ ném cho mọi ca trên:** kiểm mốc trống **trước** khi đọc trường khác, cộng tiền hay lọc theo ngày; ném kèm `ReturnId`, `RefundId` (có thể trống), `lyDo` (bảng ở §6.3), log `Error`. Cổng không log lại. Cách gỡ ở §10 K8.
- **Mọi lời gọi `GetRefundsAsync` phải nằm trong một UoW `RepeatableRead` riêng** (lát 7a, 7b). Hàm đọc lần hoàn và dòng lịch sử bằng nhiều câu. Ở `READ COMMITTED` mỗi câu một ảnh: kết quả cổng commit xen giữa ⇒ hai mốc trống và `0005` giả.
  - **Các UoW đã thiết kế chưa đáp ứng.** UoW ngày của khung (§4.4, `KhungLuotChay.cs:130`), chốt kỳ và đối chiếu tay (`ReportAdminAppService.cs:237`, `:419`), đối chiếu đêm (`DoiChieuDem.cs:167`) đều ở mức mặc định `READ COMMITTED`.
  - **Cấm nâng các UoW đó lên `RepeatableRead`** (`CongKyChot.cs:13-14`). Ảnh dữ liệu chốt ngay ở câu lệnh đầu tiên, tức câu xin khoá, nên kỳ chốt và nguồn đọc sau khi có khoá vẫn là bản cũ.
  - **Cách làm:** một lớp ở `Reporting.Application` là nơi **duy nhất** gọi `GetRefundsAsync`. Lớp này mở UoW lồng `requiresNew: true, isTransactional: true`, mức `RepeatableRead`, khuôn `DocChungAnhAsync` (`ReportAppService.cs:373-380`). Lập tập ngày (phần (c), kể cả lúc L3 lập `ChiSo`), tính thử, tính ô và bộ so đều đi qua lớp đó. Tính ô và bộ so mở UoW lồng **sau** khi có khoá, để ảnh không cũ hơn khoá (`D-579` (2)). UoW lồng chỉ đọc, không xin khoá báo cáo nào.
  - **Giá phải trả:** thêm một kết nối trong lúc đang giữ khoá. Pool đầy ⇒ ngày đó lỗi, không ghi gì, nhịp sau chạy lại. Lúc chốt kỳ thì hậu quả như K11, và gặp cả ở kỳ một ngày.
- Ca vắt qua lúc chốt: gửi 30/11 23:50, chốt tháng 11 ngày 02/12 09:00, thành công 02/12 10:00 ⇒ vào ô 02/12; ô tháng 11 không đổi.

**Công tắc L2:** Setting `Reporting.KenhTrongNgay` (`true`/`false`, theo tenant, mặc định `true`). Tắt, hoặc nhịp job ≥ 15 phút ⇒ làn chạy trong L1, DTO trả `IsIntraday = false`, giao diện ghi T+1.

### 5.6 L3 — đối chiếu

- **Tách lõi:** chuyển `DoiChieuKhoangAsync`, `DoiChieuMotNgayAsync`, `SoMotNgayAsync`, `LuuDoiChieuAsync`, `GhiNhanDaDong` từ `ReportAdminAppService` sang `DoiChieuBaoCaoService` (dịch vụ miền, không `[Authorize]`), hành vi không đổi. Worker không được gọi app service có `[Authorize]`.
- **Bộ so** `IBoSoO`, một cài đặt cho mỗi phép chiếu, giữ trạng thái trong một lượt đối chiếu để chỉ quét số dư đầu **một** lần cho cả khoảng.

| Phép chiếu | So gì | Loại lệch, `FactKey` | Ngày không so được |
|---|---|---|---|
| `TonKhoNgay` | Tính lại từ sổ cái: `ClosingOnHand`, `ClosingReserved`, `ClosingAvailable`; số dòng; và `InventoryValueAmount` tính lại theo giá vốn đã duyệt **lúc so** (`D-728`) | `SoDong`; `SoLuong`, `{kho:N}:{sku}:{cột}` (dài nhất 114 ký tự, cột cho 128); `GiaTri`, `{kho:N}:{sku}:InventoryValueAmount` (dài nhất 118) | Hôm nay |
| `HieuSuatKenh` | Tính lại cả ô bằng đúng hàm của bộ ghi, kể cả sự kiện `ThuocAnhChot` (§5.5), **trừ `CodUnreconciled` và `UnclassifiedTaxSkuCount`**: hai cột là nhãn; COD thường đối soát sau khi chốt kỳ (`D-726` (2)), kế toán thường phân loại thuế sau khi bán (`D-747` (4)); và Σ kênh so với `RptAggDailySales` nguồn `DonHang`: doanh thu, số đơn, hai phí, hai số đếm. Chi tiết ngay dưới bảng | `SoChungTu`, `SoLuong`, `DoanhThu`, `GiaTri`; `{kênh}:{shop:N}:{cột}`, không có shop ghi `-` (dài nhất 91 ký tự), hoặc `agg:{cột}` | Hôm nay: L2 còn ghi mỗi 5 phút, so lúc này chỉ sinh lệch giả |
| `VongQuay` | Mọi kỳ có `PeriodEnd` = ngày đó. (kho, SKU) thuộc tập dòng của kỳ (§5.4) mà **không có dòng vòng quay** ⇒ lệch `SoDong` (`D-723` (3)); dòng đang có thì tính lại và so mọi cột số; `MovementClass` **chỉ** so khi `DaysOfInventory` tính lại trống (`D-752` (2)). Ngày không phải cuối kỳ nào ⇒ khớp. Chi tiết ở "So vòng quay" dưới bảng | `SoDong`, `{T\|H\|Q}` (tuần, tháng, quý): mỗi kỳ một dòng, số nguồn = số cặp phải có, số read-model = số cặp trong đó đã có dòng; `SoLuong`, `GiaTri`, `{T\|H\|Q}:{kho:N}:{sku}:{cột}` (tên cột tối đa 28 ký tự) | Hôm nay |

- **So ô kênh** (`DoiChieuOKenh.So`, ghi theo code lát 7b):
  - Loại lệch: sáu số đếm đơn là `SoChungTu`; `UnitsSold` là `SoLuong`; doanh thu gộp, chiết khấu, doanh thu ròng là `DoanhThu`; các cột còn lại là `GiaTri`. `CostMissing`, `SettlementPending` so dạng 0/1.
  - Hai vế cùng trống ⇒ khớp, đúng một vế trống ⇒ lệch. Thiếu hoặc thừa ô thì vế không có ô tính là số đếm và tiền bằng `0`, cột cho trống thì trống; lệch hiện ở từng cột, không có dòng `SoDong`.
  - `ChannelFeeActualAmount` phải trống vì chưa có nguồn; ô đang mang số là lệch. WP nào đưa đối soát sàn vào thì phải xét lại cột này và `SettlementPending`: hai cột sẽ đổi sau khi chốt kỳ, như `CodUnreconciled`.
- **So Σ kênh với ô doanh thu:** số nguồn là ô `RptAggDailySales`, số kia là Σ các ô kênh **đang lưu**, làm tròn 2 chữ số thập phân như cột của ô doanh thu. Không có ô doanh thu ⇒ coi là `0`.
  - Riêng `agg:ShippingFeeActualAmount`: bảng kênh không có cột phí ship thực trả, nên số kia là Σ phí ship của các đơn có fact, đọc **lúc so** (`DocOKenh.TinhKemPhiShipAsync`). Phí ship đã trừ trong `GrossMargin2Amount` của ô kênh thì phép so ô ở trên bắt. Dòng `agg:ShippingFeeActualAmount` lệch nghĩa là **ô doanh thu** cũ hơn đơn: rebuild `BanHang` rồi `HieuSuatKenh`; chỉ rebuild `HieuSuatKenh` không hết.
  - Ô doanh thu có trước khi có cột phí để trống bốn cột phí và số đếm thiếu phí. Trống là chưa biết, nên không so đúng cột đó; doanh thu và số đơn vẫn so. Ô ghi từ khi có cột phí không bao giờ trống (`TongHopDoanhThu.cs:207-211`), nên ngoại lệ này không che lệch của ô mới.
- **So vòng quay** (`BoSoVongQuay`, theo code lát 8):
  - `OpeningQty`, `ClosingQty`, `AverageQty`, `CoveredDays` là `SoLuong`; năm số giá vốn và `MovementClass` là `GiaTri`. Hai vế cùng trống ⇒ khớp, đúng một vế trống ⇒ lệch.
  - `DaysOfInventory` tính lại có số thì lớp phụ thuộc Setting ngưỡng, nên không so: đổi Setting không được làm kỳ mở bị `0014`. Trống thì lớp chỉ phụ thuộc số lượng và việc thiếu giá trị (`Dead` theo số lượng, `Unclassified`), nên vẫn so.
  - **Dòng thừa** (đang lưu mà cặp không còn trong tập dòng của kỳ) cũng là lệch: hiện ở từng cột có số, vế nguồn trống. Nó không vào hai số đếm của `SoDong`, và không so `MovementClass`.
- **Thiếu dòng vòng quay chặn chốt kỳ** (`0014`). Job đêm hỏng đúng hôm kỳ kết thúc thì chốt kỳ báo lệch thay vì mất dòng mãi mãi. Gỡ bằng rebuild `VongQuay` cho khoảng chứa `PeriodEnd`, rồi chốt lại.
- Tiền tố loại kỳ trong `FactKey` là bắt buộc: ba kỳ cùng `PeriodEnd` có cùng `FactDate`, thiếu nó thì dòng lệch của quý bị coi là trùng dòng của tháng.
- **So giá trị tồn** (`D-728`): so theo đơn vị nhỏ nhất của tiền. Hai vế cùng trống ⇒ khớp, nên SKU chưa từng có giá vốn không khoá chốt kỳ. Đúng một vế trống ⇒ lệch, `Delta` để trống. Vế trống trong read-model không được đổi thành `0`. Không có ngoại lệ nào ở chỗ đếm dòng mở: giá vốn đã đổi mà giá trị tồn của kỳ chưa tính lại ⇒ `0014`.
- **Tra giá vốn theo lô cho cả khoảng**, không gọi từng ngày. `GiaVonTheoKhoang` (sống trong một lượt đối chiếu) gặp SKU lần đầu thì tra cho **mọi** ngày còn lại của khoảng, lô ≤ 2.000 SKU mỗi lời gọi `GetApprovedCostManyAsync` (mỗi mục mang ngày riêng). Một lời gọi không quá **62.000** mục (SKU × ngày), bằng một lô đầy của 31 ngày; khoảng dài hơn thì bớt SKU mỗi lô, không chia một SKU ra hai lời gọi. Vì vậy mỗi SKU chỉ được đọc từ DB một lần. Ở L3, "khoảng" là một đoạn ngày liền nhau của tập ngày; mỗi đoạn dùng một bộ so mới.
- **Giới hạn phải nói với người dùng** (`D-728` (4)): đối chiếu đêm chỉ nhìn vài ngày gần nhất và ngày vừa ghi, nên giá trị cũ ở đầu tháng có thể chỉ lộ ra lúc chốt kỳ hoặc khi gọi đối chiếu bằng tay.

**Nhịp đêm.** Ngày được so, cho mỗi phép chiếu, **không bao giờ quá hôm qua**:

| Phần | Phép chiếu |
|---|---|
| Ngày làn của nó vừa ghi trong 24 giờ, và `LookbackNgay` ngày gần nhất tới hôm qua, kể cả ngày `DaChot` | cả ba |
| Ngày bị bỏ vì kỳ chốt: ngày sớm nhất bị bút toán lùi chạm cùng ngày cuối của mỗi kỳ chốt | `TonKhoNgay` |
| Tập `ChiSo` của `TapNgayKenh` (§5.5), L3 tự lập lại với cửa sổ đọc của L3 (ngay dưới) | `HieuSuatKenh` |

Phần cuối là chỗ bắt sự kiện commit sau lúc chốt mà mốc trước lúc chốt (`D-577` (4)) khi ngày của nó cũ hơn `LookbackNgay`.

- **"Ngày làn vừa ghi"** lấy từ lượt của làn (`RepRunLogs`, `JobName` = `Aggregate`), **không** gồm ngày do rebuild ghi. Hệ quả: rebuild xong một ngày cũ thì dòng lệch và `HasOpenMismatch` của ngày đó vẫn mở tới khi gọi `POST reconciliation` hoặc chốt kỳ (`D-578` (3)), trừ khi ngày đó nằm trong tập của L3 vì lý do khác.
  - **Lấy cả khoảng `FromDate`..`CheckpointDate` của lượt, bỏ ngày `DaChot`** (`TapNgayDoiChieu.Tinh`). Tập ngày của L2 có thể rời nhau mà dòng lượt chỉ giữ hai đầu, nên L3 so cả ngày mở ở giữa: khoảng 30 ngày sau lượt L2 đầu, dài hơn khi `REP-002` vừa tổng hợp lại một ngày cũ. **Chấp nhận, không đổi**: so thừa không ghi vào ô và không sinh lệch giả.
  - Giá phải trả: (1) thêm lượt đọc, và L2 của tenant bỏ nhịp trong lúc L3 giữ khoá làn; (2) ngày mở chưa từng có ô kênh hiện dòng lệch sớm; lệch này thật, chốt kỳ cũng sẽ chặn, gỡ bằng rebuild; (3) một ngày ở giữa có lỗi dữ liệu (`0005`) thì lượt dừng tại đó, các ngày sau không được so trong đêm.
  - Xét lại khi `DurationMs` của lượt đối chiếu kênh vượt nhịp L2 ở **nhiều đêm**, không tính đêm đầu. Khi đó lấy đúng ngày đã ghi theo `RunId` của ô, và phải bù ngày bị xoá hết ô.
- **"Bút toán lùi chạm kỳ chốt"** là bút toán ghi sau `ChotLucUtc − 15 phút` của kỳ đó (`D-722` (2); 15 phút là biên commit trễ của `D-577` (2)). Số ghi trước đó đã qua đối chiếu của chính lượt chốt; trường hợp hở ở §7.3.
- **Cửa sổ đọc của L3** dùng công thức §5.2, nhưng neo vào giờ bắt đầu của lượt đối chiếu đêm `Succeeded` gần nhất thay cho `ReadThroughUtc`: `[min(bây giờ − LookbackNgay, giờ đó − 15 phút), bây giờ]`. Chưa có lượt nào ⇒ 30 ngày. Nhờ vậy L3 nghỉ nhiều đêm không sót bút toán lùi, dù làn vẫn chạy.

- **Khi nào chạy:** phép chiếu P được so khi đêm nay làn của P đã xong, hoặc từ 04:30 dù làn chưa xong, để lệch vẫn lộ ra. Đã có lượt `Reconcile` **của hệ thống** (`RequestedBy` trống) `Succeeded` cho P trong đêm đó ⇒ không chạy lại; lượt do người gọi không tính. Lỗi ⇒ nhịp sau thử lại, tối đa **3** lượt một đêm, rồi thôi tới đêm sau với log `Error`.
- **Hết hạn chờ khoá 3203** (`Lock:0001`), đều log `Warning` kèm `LockKey` và cộng 1 `lock_timeout_total{module=reporting}`:
  - chưa so được ngày nào ⇒ là **bỏ nhịp**: 0 dòng `RepRunLog`, không tính vào trần 3 lượt;
  - đã so một phần ⇒ dòng lượt `PartiallySucceeded`, **có** tính.
- **Nhận biết lượt hệ thống:** `RequestedBy` trống. WP nào cấp `Reports.Reconcile` cho client không có người dùng thì phải đổi cách nhận biết này **trước**, nếu không lượt của client đó làm L3 bỏ đêm. Lượt đêm mang lý do `Đối chiếu hằng đêm`, khác lượt do người gọi; lý do chỉ để đọc, không dùng để nhận biết.
- **"Đêm nay" xét theo giờ bắt đầu**, cho cả ba phép chiếu. Suy ra từ `D-740` (4); dòng đó chỉ viết cho L1.
  - Làn đã xong = ngày kinh doanh của `RptLaneMarks.ReadThroughUtc` bằng `ngayNhip` (§5.3). Dùng `LastSuccessAtUtc` thì lượt L1 của ngày D xong 00:30 ngày D+1 bị coi là của đêm D+1. L1 đêm D+1 mà lỗi thì L3 so ngay ngày D chưa được ghi, mở dòng lệch dù nhịp sau có thể ghi xong, và không so lại trong đêm đó. Nhịp L2 vắt qua nửa đêm cũng vậy.
  - Lượt `Reconcile` thuộc đêm nào, và đếm trần 3 lượt, theo `StartedAtUtc`. Dòng này tạo ở UoW cuối nên `BatDau` phải nhận giờ **lấy trước khi so**, không phải giờ tạo dòng.
- **L3 cũng chỉ bắt đầu trước `hanKhung`** (NFR-005). L1 xong sau 05:00 thì đêm đó không có L3 cho các phép chiếu còn lại của tenant. Đêm sau so ngày ghi trong 24 giờ; ngày ghi trước đó nữa chỉ lộ khi chốt kỳ hoặc gọi đối chiếu bằng tay, cùng giới hạn `D-728` (4).
- **Khoá:** giữ `report:aggregate:{tenant}:{projection}` trong lúc so để không chen với nhịp L2, thử 2 giây, bận ⇒ nhịp sau. Mỗi (phép chiếu, ngày) một UoW, giữ khoá 3203. Mỗi phép chiếu một dòng `RepRunLog` `Reconcile`, tạo và kết thúc trong một UoW cuối nên không bao giờ kẹt `Running`.
- **Lệch giả còn lại:** sự kiện mang giờ hôm qua mà ghi trong ít phút giữa nhịp L2 cuối và L3 vẫn ra lệch. Hiếm, đối chiếu đêm sau tự đóng.
- **Trần ghi:** mỗi **lượt** đối chiếu ghi tối đa **200** dòng mới cho mỗi loại lệch của một ngày, trong một phép chiếu (`REP-003-Q28`, DEC `TIEN_LE`). Lượt sau ghi tiếp phần còn lại, nên một ngày có thể có hơn 200 dòng mở. Vượt trần thì log `Warning` kèm tổng thật, tức số lệch chưa có dòng mở trước khi cắt, và chốt kỳ vẫn bị chặn. Trần đặt ở chỗ **chèn**; danh sách lệch đưa vào `ChonDongDong` vẫn đủ, nếu cắt ở đó thì dòng còn lệch bị đóng nhầm.
- **Log lệch mới** (`D-742`): mỗi (phép chiếu, ngày, `MismatchKind`) có lệch chưa mở ⇒ đúng **một** `Error` gộp: `RunId`, `Projection`, `FactDate`, `MismatchKind`, tổng thật trước khi cắt trần, `FactKey` và `Delta` của dòng đầu. Lệch đã có dòng mở thì không log lại. Đặt ở lõi nên đối chiếu tay và chốt kỳ cũng có; chốt kỳ thì `RunId` trống, và log ngay, không đợi commit.
- **Đơn huỷ/hoàn thiếu dòng lịch sử** (`D-751`, làm ở lát 7b): chỉ lượt đối chiếu **đêm** của `HieuSuatKenh` gọi `CountEndedWithoutHistoryAsync` (§6.3), một lần, trước khi ghi dòng lượt. L2, đối chiếu tay, chốt kỳ, rebuild không gọi.
  - Cửa sổ theo giờ **tạo** đơn: `[min(đầu cửa sổ đọc của L3, giờ bắt đầu lượt − KhoangTongHop.SoNgayLanDau), giờ bắt đầu lượt)`, tức ít nhất 30 ngày. Không thêm Setting.
  - Số đơn > 0 ⇒ đúng một `Warning` gộp mỗi tenant mỗi đêm (`RunId`, `Projection`, `TenantId`, số đơn, hai đầu cửa sổ), và cộng **số đơn** vào `reporting_projection_failed_total{projection, reason=missing_history}`, `projection` = `MaChuoi` của `HieuSuatKenh`. Bằng 0 ⇒ không log, không metric. Không ghi dòng lệch, nên không chặn chốt kỳ.
  - Phát **sau** khi dòng lượt `Succeeded` đã commit, nên thử lại trong đêm không đếm đôi. Lời gọi lỗi ⇒ lượt lỗi như thường, không nuốt.
  - Giới hạn: biết muộn tối đa một đêm khi L3 chạy bình thường; đơn chưa sửa được báo lại mỗi đêm tới khi ra khỏi cửa sổ; đơn tạo trước cửa sổ mà nay mới huỷ/hoàn thì không thấy; đêm L3 không thành công thì không có số này.
  - Lùi: bỏ lời gọi, một commit; không migration, không dữ liệu.
- **Chốt kỳ:** danh sách mặc định (R4) thêm ba phép chiếu, mỗi phép chiếu vào cùng lát với bộ so của nó. Hệ quả: kỳ mở chưa có số `REP-003` thì **không chốt được** (`0014`) tới khi rebuild (§7.3).
- Chốt kỳ ghi `Information` với `DurationMs` tính từ lúc có khoá 3201 (NFR-013), và tách bốn phần của bộ so `TonKhoNgay`: `BalanceMs`, `MovementMs`, `CostMs`, `ReadModelMs`.

**Giảm thời gian giữ khoá lúc chốt kỳ** (`D-744` (5)–(8), lát 5c). Mọi phép **so** vẫn chạy dưới khoá 3201 (tới khi có lát 8c, §5.7.4) và đủ như trên; chỉ đổi cách tính và cách đọc. Mỗi việc một commit, đo lại theo §11 trước khi làm việc kế.

*Bậc A — làm ngay:*

| Việc | Ở đâu | Ràng buộc |
|---|---|---|
| A1. `TinhTonNgay` một vòng qua phát sinh, không tạo danh sách cho từng khoá | `BaoCao/TinhTonNgay.cs` | Chữ ký, thứ tự trả về (kho, rồi SKU theo `Ordinal`) và lỗi `0006` ở dòng vi phạm **đầu tiên** theo thứ tự đó không đổi |
| A2. Đọc giá vốn không theo dõi | `CostPriceLookupAdapter` (Pricing), cả hai method | Nhận `IReadOnlyRepository<CostPrice, Guid>` thay `IRepository`: ABP không theo dõi entity của repository chỉ đọc. Contract, luật chọn dòng hiệu lực không đổi. Ca integration kiểm change tracker giữ 0 `CostPrice`; không đạt thì bọc lời đọc bằng `DisableTracking()` (cách đã đo) |
| A3. Đọc ảnh tồn không qua EF | Cổng `ICongDocAnhTon` ngay dưới | Lọc tenant tường minh |
| A4. Tối ưu `So()`, `AnhXaSoCai` | `BoSoTonKhoNgay.cs`, `AnhXaSoCai.cs` | Cùng danh sách `LechSo`, cùng thứ tự, cùng `FactKey` |

```csharp
// eCommerce.Reporting.Domain/BangTongHop/ICongDocAnhTon.cs — cài ở eCommerce.Reporting.EntityFrameworkCore/CongDocAnhTon.cs
public sealed record DongAnhTon(
    Guid KhoId, string Sku, decimal ClosingOnHand, decimal ClosingReserved, decimal ClosingAvailable, decimal? InventoryValueAmount);

public interface ICongDocAnhTon
{
    Task<IReadOnlyList<DongAnhTon>> DocNgayAsync(DateOnly ngay, CancellationToken ct = default);
}
```

- **Tenant** luôn lấy từ `ICurrentTenant.Id`, kể cả khi bên gọi đã tắt bộ lọc của ABP. Hai câu lệnh hằng: tenant trống ⇒ `"TenantId" IS NULL`; có tenant ⇒ `"TenantId" = @tenant`. Không dùng `IS NOT DISTINCT FROM`: PostgreSQL không đi index với phép so này, mà bảng có 1,55 triệu dòng mỗi tháng. Cả hai câu kèm `"BusinessDate" = @ngay`, đi UNIQUE sẵn có.
- Đọc bằng `DbDataReader` trên kết nối của `DbContext` hiện tại, gắn giao dịch đang mở nếu có; kết nối đang đóng thì mở qua `db.Database.OpenConnectionAsync` rồi đóng lại. Không đòi giao dịch (B2 đọc trong UoW không giao dịch), nhưng không có UoW thì ném `InvalidOperationException`.
- `BoSoTonKhoNgay` nhận cổng này thay `IRepository<RptInventoryDailySnapshot>` và `IAsyncQueryableExecuter`; record riêng `DongAnh` bỏ. Tên ba cột số lượng và cột giá trị giữ nguyên vì `FactKey` lấy từ `nameof`.

*Bậc B1 — đã làm (`c4098c24`) vì A đo chưa đạt: quét số dư đầu kỳ trước khoá 3201, kiểm lại dưới khoá.*

```csharp
// IBoSoO, method mặc định không làm gì; BoSoTonKhoNgay cài
Task QuetTruocAsync(DateOnly tuNgay, CancellationToken ct = default) => Task.CompletedTask;

// DoiChieuBaoCaoService
Task<IReadOnlyDictionary<RepProjection, IBoSoO>> ChuanBiChotKyAsync(DateOnly tu, DateOnly den, bool quetTruoc);
// DoiChieuKhoangAsync thêm tham số cuối, trống ⇒ tự lấy bộ so mới như hôm nay:
//   IReadOnlyDictionary<RepProjection, IBoSoO>? boSoDaChuanBi = null

// ThoiGianSoTon thêm:  TimeSpan SoDuTruocKhoa;  bool QuetLaiDuoiKhoa
```

Trong `ClosePeriodAsync`, cùng UoW, theo thứ tự:

1. Giữ khoá Redis chốt kỳ, như hiện nay.
2. **Kiểm rẻ**, chỉ để quyết định có quét trước hay không. `quetTruoc = false` khi: công tắc §10 tắt; cờ `DonHangTheoMocGiao` tắt; `ToDate` chưa kết thúc; hoặc có kỳ `DaChot` giao với khoảng (gồm chính kỳ này). Bước này **không ném, không trả kết quả**: mã lỗi và nhánh `AlreadyClosed` vẫn do các phép kiểm dưới khoá quyết định.
   - Đọc kỳ bằng `DocKyDaChotAsync` (chiếu ra record, không theo dõi); sửa chú thích của hàm này ở `ICongKyChot.cs:34` cho khớp bên gọi mới. **Cấm** nạp entity `RepPeriodClose` ở đây: entity đã nằm trong change tracker thì câu đọc sau khi có khoá trả lại bản cũ.
3. `ChuanBiChotKyAsync` lấy bộ so mới; `quetTruoc` thì gọi `QuetTruocAsync(FromDate)`: ghi `lúc quét` **trước** khi gửi câu lệnh, rồi `GetBalancesAsync(đầu FromDate)`. Lỗi ở đây ném ra ngoài, kỳ không chốt.
4. `GiuDeChotAsync`, bấm giờ `DurationMs`, rồi mọi phép kiểm và phép so như hiện nay, dùng bộ so đã chuẩn bị.
5. Ở ngày đầu kỳ, `BoSoTonKhoNgay` có số dư quét trước thì gọi `GetEarliestOccurredAsync(lúc quét − 15 phút, đầu FromDate)`. Trống ⇒ dùng số đó. Có ⇒ quét lại dưới khoá, `QuetLaiDuoiKhoa = true`. Số dư quét trước dùng một lần rồi bỏ.

- Không kém an toàn hơn hiện nay: khoá 3201 vốn không chặn ghi sổ cái. 15 phút là biên commit trễ của `D-577` (2), rộng hơn 5 phút của bộ ghi (§5.3).
- `BalanceMs` = phần dưới khoá (câu kiểm lại, và quét lại nếu có). Log chốt kỳ thêm `PreLockBalanceMs` và `BalanceRescanned`. `DurationMs` giữ nghĩa cũ.
- Khoá Redis chốt kỳ bị giữ lâu hơn chừng thời gian quét; người chốt cùng lúc nhận `409` như hôm nay.
- Đối chiếu tay và L3 không quét trước.

*Bậc B2 — đã làm (`bb43d28f`) vì B1 đo chưa đạt; giữ tới lần đo trước release (`D-746`): đọc trước đúng một ngày kế, song song với phần tính.*

```csharp
// IBoSoO, method mặc định; BoSoTonKhoNgay cài
void BatDocTruoc(DateOnly denNgay) { }                       // ChuanBiChotKyAsync gọi; đối chiếu tay và L3 không gọi
ValueTask DungDocTruocAsync() => ValueTask.CompletedTask;    // DoiChieuKhoangAsync gọi trong finally
```

- Khi đã có đủ dữ liệu đọc của ngày D, ngay trước khi tính, `BoSoTonKhoNgay` chạy **một** tác vụ đọc của D+1 (phát sinh rồi ảnh tồn), không quá `denNgay` và không đọc hôm nay. Không bao giờ có hai tác vụ cùng lúc. Ngày đầu kỳ luôn đọc tuần tự.
- `ChuanBiChotKyAsync` chỉ đặt cờ; tác vụ đầu tiên chạy trong lượt so, khi đã có khoá 3201.
- `IServiceScopeFactory` và `ICurrentTenant` là tham số **tuỳ chọn** của constructor. Thiếu một trong hai thì `BatDocTruoc` không làm gì, mọi ngày đọc tuần tự. Host luôn có cả hai; ca đo bản tuần tự (§11) dựng bộ so không có `IServiceScopeFactory`.
- Tác vụ chạy bằng `Task.Run`, tự mở scope DI, `ICurrentTenant.Change(tenant)`, rồi UoW `requiresNew: true, isTransactional: false`. Dịch vụ đọc lấy từ scope đó. Không dùng `DbContext` của lượt chốt, không xin khoá nào, không ghi. Thêm nhiều nhất một kết nối; pool đầy thì lượt chốt lỗi (§10 K11).
- `Task.Run` nằm trong `ExecutionContext.SuppressFlow()` để UoW và `HttpContext` của lượt chốt không đi theo. Mặt trái: log trong tác vụ (câu đọc phát sinh) **không có** `TraceId`, `CorrelationId` của request chốt kỳ. Truyền `CorrelationId` làm cùng việc có điều kiện ở K11.
- Đọc bằng kết nối khác vẫn đúng: khoá 3201 độc quyền chặn mọi lượt ghi ảnh tồn, và lượt chốt không tự ghi bảng đó.
- So vẫn tuần tự theo ngày. Lỗi của tác vụ ném ra khi tới lượt ngày đó. Lượt chốt lỗi hoặc bị huỷ ở bất kỳ đâu ⇒ `DungDocTruocAsync` huỷ tác vụ, **chờ nó dừng hẳn**, rồi lỗi gốc mới ra ngoài.
- Từ ngày thứ hai, `MovementMs`, `ReadModelMs` là thời gian **chờ** kết quả đọc, không phải thời gian câu lệnh.
- Lượt so không truyền `ct`: request bị huỷ thì vẫn chờ hết câu đọc đang chạy.

**Không làm:** `SET LOCAL work_mem` (`D-744` (7)). **Lùi:** `git revert` từng việc. Riêng B2 (`D-746` ④):

- Tắt nhanh: bỏ lời gọi `bo.BatDocTruoc(den)` trong `DoiChieuBaoCaoService.ChuanBiChotKyAsync`, triển khai lại. Hai ca `chi_chot_ky_bat_doc_truoc`, `tac_vu_doc_truoc_loi` sửa theo. Không có công tắc cấu hình.
- Bỏ hẳn: `git revert --no-commit bb43d28f`, giữ `docs/` ở bản `HEAD` để không mất số đo, sửa mục này và hàng tiến độ, rồi đo lại NFR-013.

### 5.7 Chốt kỳ vượt 30 giây khi đủ ba phép chiếu (`REP-003-AQ12`, `D-754`…`D-756`)

**Đã chốt tạm:** A làm ở lát `8b` (`D-754`), **đã xong**; C ở lát `8c`, sau lát 10, theo bản có sửa của `D-755` (§5.7.4). **Người còn phải chọn** (`D-756`): giữ ngưỡng 30 s thì làm `8c`; nới ngưỡng thì bỏ `8c`, DEC khuyến nghị nới. Không trả lời ⇒ ngưỡng đã ký vẫn hiệu lực, làm `8c`.

| Chốt 31 ngày, giữ khoá (ngưỡng 30 s) | Trước `8b` ([testplan](../../tests/REP-003-testplan.md) §26) | Sau `8b` (testplan §28) |
|---|---|---|
| Bộ A, có dữ liệu bán | 163,9–192,5 s | **73,6–80,5 s**, không đạt; cả ba lượt có giao dịch ghi nhận `Lock:0001` |
| Bộ B, không có dữ liệu bán | chưa đo | 26,3–**34,2 s**, không đạt theo số lớn nhất. Hai lượt trên 30 s chạy lúc tải ngoài 32–34 %; lượt tải ngoài 11 % là 26,3 s |
| Entity đang theo dõi lúc so xong (bộ A) | 620.435 | 1 (dòng kỳ) |
| Từ bộ so cuối tới commit (bộ A) | 74,9–87,4 s | dưới 0,2 s |

Hai bộ không cùng dưới 30 s ⇒ số đo **không** cho bỏ `8c`; chỉ người nới ngưỡng mới bỏ được. Riêng bộ A đã đủ kết luận này.

**Vì sao A rồi C.** A (bỏ theo dõi entity) rẻ, bớt được hơn một nửa, nhưng còn 73,6–80,5 s. Trong các nguyên tắc cũ không thấy đường xuống dưới 30 s. C (so trước khoá, dưới khoá chỉ xác nhận read-model chưa đổi) là phương án duy nhất thấy có khả năng đạt mà không nới ngưỡng và không bỏ phép so. C đổi một nguyên tắc: **người ký SRS §15.4 trước khi merge `main` và phát hành** (`D-755`).

#### 5.7.1 Thời gian đi đâu

Phân tích dưới đây là của bản **trước** `8b`; số dòng code cũng của bản đó. Sau `8b`, bộ A còn: ba bộ so `REP-003` 36,4–42,3 s, bộ so `BanHang` 36,8–37,5 s, phần còn lại dưới 1 s.

| Phần (giây, nhỏ nhất – lớn nhất) | Thời gian | Trong đó câu lệnh | Có từ |
|---|---|---|---|
| Bộ so `BanHang` | 47,9 – 56,6 | 27,5 – 30,1 | `WP-26` (hoá đơn quầy), `WP-32` (đơn hàng) |
| Ba bộ so `REP-003` | 38,6 – 52,6 | 25,8 – 33,0 | `WP-33` |
| Sau bộ so cuối tới commit | 74,9 – 87,4 | dưới 0,2 | hệ quả của bộ so `BanHang` |

"Câu lệnh" gồm cả lúc ứng dụng đọc hết dòng, cộng từ nhật ký `m-dot.log` của đợt đo (`%TEMP%\n335`).

**Vì sao mất 75–87 s sau khi so xong.** Change tracker giữ 620.435 entity. Mọi câu đọc của năm bộ so đã được soát; chỉ các câu dưới đây nạp entity có theo dõi, và số lượng khớp từng loại:

| Câu đọc | Entity | Số đã đo |
|---|---|---|
| `BoNapDon.cs:45`, `:175` (cùng tập dòng, đọc hai lần) | `RptFactSalesLine`, chỉ nguồn `DonHang` | 223.200 |
| `BoNapDon.cs:98` | `Order` | 74.400 |
| `BoNapDon.cs:102` | `OrderLine` | 223.200 |
| `TongHopBaoCaoService.cs:636` | `RetailBill` | 24.800 |
| `TongHopBaoCaoService.cs:646` | `RetailBillLine` | 74.400 |
| `BoSoHieuSuatKenh.cs:48` | `RptChannelDailyPerformance` | 372 |

Còn lại 63 entity, nhật ký không tách: khớp với 62 ô `RptAggDailySales` (`BoSoBanHang.cs:35`) cộng dòng kỳ. Fact `BanLe` không có mặt vì bộ so chỉ đếm. Bộ so `TonKhoNgay`, `VongQuay`, cổng đọc đơn và cổng vận đơn đều chiếu ra bản ghi, không theo dõi gì. Vậy phần này do bộ so `BanHang`, không do `REP-003`.

- **Đã kiểm:** nguồn của entity, bằng đọc code và khớp số lượng. Tracker rỗng thì lưu và commit gần 0 s: testplan §13.3, 100.000 `CostPrice` mất 1,6 s, bỏ theo dõi còn 0,00 s.
- **Đã đúng như suy ra:** bỏ theo dõi thì 75–87 s về dưới 0,2 s (testplan §28.2). Không tách phần nào là của EF, phần nào của ABP; không cần nữa.
- **Giảm thêm:** bộ so `BanHang` từ 47,9–56,6 s còn 36,8–37,5 s; GC (nằm rải trong mọi phần) từ 15,8–22,8 s còn 8,2–9,2 s. Chưa tách phần còn lại của `BanHang` thành DB và ứng dụng.

**Đây là nợ cũ hay việc của `WP-33`?** Cả hai. Code đọc có theo dõi có từ `WP-26` (`681c2899`) và `WP-32` (`9324e55e`, `a95052f1`); lát 5a chỉ chuyển chỗ (`803c6660`). Các lần đo ở §12–§20 không có dữ liệu bán nên không thấy. Nhưng NFR-013 là yêu cầu của `REP-003` và ghi rõ gồm cả đối chiếu `BanHang` (SRS §13), `rep-001` và `rep-002` không có ngưỡng nào cho chốt kỳ. Vì vậy sửa trong `WP-33`.

**Cỡ dữ liệu bán do `qa` chọn**, SRS không cho: 3.200 chứng từ, 9.600 dòng mỗi ngày, bằng số bút toán bán của bộ nền. Ảnh hưởng:

- Phần của `BanHang` (123–142 s trước `8b`, 36,8–37,5 s sau `8b`) phụ thuộc cỡ này. Cửa hàng nhỏ hơn thì nhẹ hơn; chưa biết từ cỡ nào thì đạt.
- **Kết luận không phụ thuộc cỡ này.** Hai bộ so `TonKhoNgay`, `VongQuay` tuỳ số SKU, số ngày, không tuỳ số chứng từ. Đo sau `8b`, không có dữ liệu bán: hai bộ này cộng lại 25,4–33,0 s, cả lượt 26,3–34,2 s. Máy rảnh thì có thể đạt, nhưng không có biên an toàn, và mới có một lượt đo lúc tải ngoài thấp.

**Mức lùi đang có không đủ.** Tắt `Reporting:BaoCaoTonKhoKenh` thì chốt kỳ vẫn so `BanHang` (`TonKho` của ngày đã qua trả ngay "không so được"). Còn khoảng **37–38 s** ở cỡ dữ liệu này (cộng từ số đo sau `8b`, chưa đo riêng), vẫn vượt 30 s, mà mất đối chiếu của `REP-003`, nên **không** dùng nó để chữa thời gian chốt kỳ.

**Hậu quả khi vượt** (như K5): lượt ghi báo cáo chờ quá 30 s nhận `Lock:0001`, nhịp sau thử lại; `POST /aggregate` trả `409`. Bán hàng, kho, thanh toán không dùng khoá 3201. Số không sai. Chốt kỳ thường mỗi tháng một lần.

#### 5.7.2 Các phương án

| | Việc | Giữ khoá còn | Đổi nguyên tắc? | Cỡ | Lùi |
|---|---|---|---|---|---|
| **A** | Bộ so `BanHang` đọc không theo dõi | **Đã làm (`8b`), đo được 73,6–80,5 s** | Không | ~200 dòng gồm test, một lát | `git revert` |
| **B** | A, cộng đọc đơn theo cả khoảng, chỉ lấy cột cần, bỏ câu đọc trùng | Không ước được. Riêng câu lệnh của ba bộ so `REP-003` đã 26–33 s | Không | 400–600 dòng, một hoặc hai lát | `git revert` |
| **C** | A, cộng so **trước** khoá, dưới khoá chỉ xác nhận | Dự kiến vài giây; câu dấu vân đo được 1,39 s (§5.7.4) | **Có**: `D-743` (6), `D-580` (5) | 600–850 dòng, một lát hai commit | `git revert` |
| **D** | Ghi `DangChot` rồi commit, mọi đường ghi tránh kỳ đó, so ngoài khoá, chốt ở giao dịch hai | Dự kiến vài giây | **Có**: máy trạng thái, cổng kỳ chốt, `D-695` (2) | 900–1.200 dòng, hai hoặc ba lát | Khó: phải dọn kỳ kẹt `DangChot` |
| **E** | Chốt theo tuần thay vì theo tháng, sau khi có A | Khoảng 17–18 s (số sau `8b` chia đều 7/31, chưa đo); tuần cuối quý cao hơn | Không đổi code, đổi cách làm của kế toán | 0 | Chốt tháng như cũ |
| **F** | Nới ngưỡng NFR-013, hoặc quy định cỡ dữ liệu bán | Không đổi | Đổi SRS | 0 | — |

0 migration ở A, B, C. E, F là việc của **người**. Loại D: cùng kết quả với C mà phải sửa mọi đường ghi và thêm bước cứu kỳ kẹt. Loại B làm đích: tốn công ngang C mà vẫn vượt; phần "đọc theo khoảng" chỉ nên làm nếu sau C lượt chốt vẫn quá lâu đối với người bấm.

Không xét: chạy các bộ so song song. Máy đo có 4 nhân, mỗi bộ so thêm một kết nối (K11), và riêng `BanHang` đã quá 30 s.

#### 5.7.3 Phương án A — bỏ theo dõi

- `TongHopBaoCaoService` và `BoNapDon` nhận `IReadOnlyRepository<…>` cho `RetailBill`, `RetailBillLine`, `Order`, `OrderLine`, và cho fact bên trong `BoNapDon`. Cách này đã dùng ở `CostPriceLookupAdapter` (A2, §5.6). Kho fact mà đường ghi dùng để xoá, chèn giữ `IRepository`. **Theo code:** `BoNapDon` nhận kiểu `IReadOnlyRepository` nhưng `TongHopBaoCaoService` truyền chính kho ghi `_dongSuKien`, nên với fact, việc không theo dõi do hai câu đọc **chiếu cột** bảo đảm, không do kiểu; đổi về `GetListAsync` là theo dõi lại (đối chứng âm NC-358).
- **Thêm ba chỗ đọc** (`D-754` (3)): `RptAggDailySales` ở `BoSoBanHang.cs:35`; `RptChannelDailyPerformance` ở `BoSoHieuSuatKenh.cs:48` (cùng câu đọc ô doanh thu ngay dưới, `:49`); ô gộp trong `TinhHashKyAsync` (`ReportAdminAppService.cs:554-555`). Chỉ vài trăm entity, không đổi thời gian, nhưng `8c` sẽ băm và so bằng số cũ nếu còn theo dõi.
- `IRepository` kế thừa `IReadOnlyRepository`, nên các ca đang có không phải sửa chỗ dựng.
- **Bắt buộc sửa cùng commit:** ca `TC02_TC76` (`RepBatBienTests.cs:115`) quét chữ `IRepository<(Order|OrderLine)`, không bắt `IReadOnlyRepository<Order`. Không mở rộng thì chốt chặn "chỉ job được đọc bảng đơn" bị hở. Biểu thức mới phải bắt cả hai; danh sách tệp được phép giữ nguyên.
- Đường ghi của `REP-002` dùng chung code này nên cũng hưởng. Rủi ro duy nhất thấy được: chỗ nào trông vào việc EF tự nối `Order` với `OrderLine`. Đã đọc `NapDonAsync`, `TinhNgayAsync`, `AnhXaNguonBanHang`: đều dùng danh sách dòng riêng, không dùng navigation.
- Ca test và đối chứng âm: `D-754` ⑥. Sau một ngày đối chiếu, và sau trọn lượt chốt kỳ, tracker giữ **0** entity của `Order`, `OrderLine`, `RetailBill`, `RetailBillLine`, `RptFactSalesLine`, `RptAggDailySales`, `RptChannelDailyPerformance` (PostgreSQL thật).
- **Đã đo** theo `D-754` (4), cùng một lần gieo ([testplan](../../tests/REP-003-testplan.md) §28): bộ §26 lớn nhất 80,5 s; bộ không có dữ liệu bán lớn nhất 34,2 s; câu dấu vân của §5.7.4 1,39 s. Điều kiện bỏ `8c` (cả hai bộ dưới 30 s) **không thoả**.

#### 5.7.4 Phương án C — so trước khoá, xác nhận dưới khoá

Bản dưới đây đã sửa theo `D-755`. Ý chính: khoá 3201 chỉ bảo vệ bảng `Rpt*`, không chặn ghi đơn, hoá đơn, sổ cái. Vậy so ngoài khoá vẫn đúng nếu chứng minh được các dòng `Rpt*` đã so **không đổi** tới lúc chốt.

**Bất biến** (`D-755` (1), thu hẹp ở `D-769`): kỳ chỉ `DaChot` khi mọi dữ liệu `Rpt*` **có thể làm đổi kết quả so** không đổi từ trước khi so tới lúc có khoá. Trong khoảng ngày ở bảng dưới thì canh bằng dấu vân, đọc **dưới khoá** phải bằng đọc **trước khi so**. Ngày fact của đơn nằm ngoài khoảng thì canh bằng danh sách kỳ đã chốt, cũng phải không đổi.

**Dấu vân** của một ngày, một bảng = số dòng và tổng băm của (khoá dòng, `xmin`). Chèn, xoá, sửa bất kỳ dòng nào cũng đổi dấu vân:

```sql
SELECT "BusinessDate", count(*), sum(uuid_hash_extended("Id", xmin::text::bigint))
FROM "RptInventoryDailySnapshots" WHERE "TenantId" = @tenant AND "BusinessDate" BETWEEN @tu AND @den GROUP BY 1
```

Đo được 1,39 s cho cả năm bảng (điều kiện (1) ở cuối mục). Bảng phủ: `RptInventoryDailySnapshots`, `RptFactSalesLines`, `RptAggDailySales`, `RptChannelDailyPerformance`, `RptInventoryTurnover` (theo `PeriodEnd`).

**Khoảng ngày của dấu vân**, suy từ câu đọc thật của từng bộ so, với kỳ chốt `[Tu, Den]`. Gọi `K` là mọi kỳ vòng quay có ngày cuối trong `[Tu, Den]` (`KyVongQuay.KetThucTai`):

| Bảng | Từ ngày | Tới | Ai đọc |
|---|---|---|---|
| Ảnh tồn | nhỏ nhất của `Tu` và `k.Tu − 1` với mọi `k ∈ K` | `Den` | `BoSoTonKhoNgay`; `DocVongQuay.cs:84`, `:102` |
| Fact bán | nhỏ nhất của `Tu` và `k.Tu` với mọi `k ∈ K` | `Den` | `BoSoBanHang`, `DocOKenh.cs:97`; `DocVongQuay.cs:197` |
| Ô doanh thu, ô kênh, vòng quay | `Tu` | `Den` | `BoSoBanHang`, `BoSoHieuSuatKenh`, `BoSoVongQuay` |

- Công tắc §10 tắt ⇒ chỉ fact và ô doanh thu, từ `Tu`. Không phủ rộng hơn bảng này: phủ thừa vẫn đúng nhưng ngày kề trước kỳ đang được ghi sẽ làm `409` oan.
- **Một câu đọc đi ra ngoài khoảng:** `BoNapDon.NapNgayCuAsync` (`:177-191`) tra ngày fact của đơn ở **mọi** ngày. Ngày đó chỉ đổi kết quả so khi nó thuộc một kỳ đã chốt (`XepNgayGhiNhan.cs:38`; nhánh `GiuOMo` chỉ có khi tính theo ngày tạo đơn, mà chốt kỳ từ chối chế độ đó). Fact của kỳ đã chốt không ai ghi được, và mở lại hay chốt lại kỳ đó thì danh sách `KyDaChot` khác đi (so cả `Id` lẫn `ChotLucUtc`) ⇒ `409`. Vì vậy **không** lấy dấu vân cho phần này (`D-769`, `AQ16`); ghi lý do bằng chú thích ngắn ở chỗ so danh sách kỳ.
  - **Điều kiện:** đọc danh sách kỳ đã chốt **một lần, trước** dấu vân và vòng so đầu, dùng cho mọi vòng; dưới khoá đọc lại và so cả `Id` lẫn `ChotLucUtc`.
  - Ai thêm đường ghi hoặc xoá fact của kỳ đã chốt, hay thêm câu đọc `Rpt*` ngoài khoảng vào bộ so, thì lập luận này hết đúng: sửa mục này và hỏi lại DEC.

```csharp
// eCommerce.Reporting.Domain/VanHanh/ICongDauVan.cs — cài: Reporting.EntityFrameworkCore/CongDauVan.cs; bên gọi: DoiChieuBaoCaoService (chốt kỳ)
public enum BangDauVan { AnhTon, FactBan, OGop, OKenh, VongQuay }
public sealed record DauVanO(BangDauVan Bang, DateOnly Ngay, long SoDong, decimal TongBam);

public interface ICongDauVan
{
    // Năm câu, mỗi bảng một khoảng. Tenant tường minh bằng hai câu hằng (IS NULL / = @tenant), đọc trên kết nối và giao dịch của UoW hiện tại, như CongDocAnhTon.
    Task<IReadOnlyList<DauVanO>> DocAsync(PhamViDauVan phamVi, CancellationToken ct = default);
}

// eCommerce.Reporting.Domain/VanHanh/PhamViDauVan.cs — hàm thuần
public sealed record PhamViDauVan(DateOnly Tu, DateOnly Den, DateOnly TuAnhTon, DateOnly TuFact, bool CoRep003)
{
    public static PhamViDauVan Tinh(DateOnly tu, DateOnly den, bool coRep003);
    /// Ô khác nhau giữa hai lần đọc (kể cả ô chỉ có ở một bên) ⇒ các ngày phải so lại, tăng dần.
    public (IReadOnlyList<DateOnly> MoiPhepChieu, IReadOnlyList<DateOnly> ChiVongQuay) NgaySoLai(
        IReadOnlyList<DauVanO> truoc, IReadOnlyList<DauVanO> sau);
}
```

Thứ tự trong `ClosePeriodAsync`:

1. Khoá Redis chốt kỳ, rồi bước kiểm rẻ của B1, bỏ điều kiện công tắc §10 (tắt thì vẫn phải so `BanHang` trước khoá). Không đủ điều kiện thì bỏ qua bước 2; dưới khoá các phép kiểm trả mã lỗi như nay, còn nếu hoá ra chốt được thì `409 Lock:0001`, bấm lại.
2. **Ngoài khoá 3201:**
   - Ghi giờ bắt đầu so, rồi đọc danh sách kỳ đã chốt và danh sách dòng lệch **đang mở** của kỳ, trước vòng so.
   - Đọc dấu vân → so **đủ mọi phép như nay**, giữ kết quả trong bộ nhớ, chưa ghi gì → đọc lại dấu vân. Ngày nào đổi thì so lại ngày đó, kèm các kỳ vòng quay chứa nó. Tối đa **3** vòng, tính cả vòng đầu; vẫn còn đổi ⇒ `409 Lock:0001`, chưa xin khoá.
3. Xin khoá 3201 độc quyền. Chạy lại mọi phép kiểm kỳ như nay, **đúng thứ tự cũ**: `AlreadyClosed` trả về trước khi so danh sách kỳ (`D-768` (8)). Rồi mới xin 3203.
4. **Dưới khoá, không so lại, không mở kết nối thứ hai.** Đọc dấu vân lần cuối, và hỏi sổ cái có bút toán mới ghi vào khoảng tới hết `ToDate` không: câu `GetEarliestOccurredAsync` của B1 (đo 1–34 ms), nhưng hỏi tới hết `ToDate` thay vì tới đầu kỳ. Dấu vân khác, có bút toán mới, hoặc danh sách kỳ đã chốt khác ⇒ `409 Lock:0001`, 0 dòng ghi, người dùng bấm lại.
5. Ghi dòng lệch mới, đóng dòng đã khớp, lưu, đếm, `0014`, băm, `DaChot`, commit. Hai luật mới, vì so và ghi không còn cùng nằm trong khoá 3203:
   - **Chỉ được đóng dòng có trong danh sách của bước 2.** Dòng do đối chiếu tay hoặc L3 mở sau đó thì giữ mở và được đếm ⇒ `0014`.
   - **Chính lượt này còn thấy lệch thì không chốt.** `0014` khi còn dòng mở trong DB **hoặc** có `SoLech > 0` ở bất kỳ (phép chiếu, ngày) nào của kết quả cuối cùng. Chỉ đếm dòng mở là hở: dòng L đang mở nên `Gon` không đưa vào `Moi`, rồi đối chiếu tay hoặc L3 đã so **trước** lúc nguồn đổi commit và đóng L ⇒ đếm được 0, kỳ chốt dù vừa thấy lệch (docreview vòng 15 #2). "Kết quả cuối cùng" nghĩa là lệch của vòng trước mà vòng sau so lại đã khớp thì không tính.
   - Luật sau chỉ chặt thêm. Khi so và ghi cùng dưới 3203 như hôm nay, mỗi lệch luôn là một dòng đang mở hoặc một dòng vừa chèn (`GhiDongLechAsync`, `DoiChieuBaoCaoService.cs:310-375`), nên `SoLech > 0` đã luôn kéo theo `0014`. Công tắc §10 tắt thì cả phép so lẫn phép đếm đều chỉ còn `BanHang`, `TonKho`. Vì vậy không ca cũ nào đổi kết quả vì luật này.
   - Cài đặt: `KhoangChot.KiemConLechChuaXuLy(soDongMo > 0 ? soDongMo : so.TongSoLech)`; giữ chữ ký hàm, mã lỗi và trường `soDongMo`. Không chèn lại L, vì giao dịch đằng nào cũng lùi. Khi đó danh sách lệch có thể trống dù vừa nhận `0014`, như hôm nay với dòng lệch mới; chạy đối chiếu thì thấy lại.

Ràng buộc: giao dịch chốt giữ mức `Read Committed`, nâng lên thì dấu vân dưới khoá đọc ảnh cũ; không entity `Rpt*` nào bị theo dõi lúc so (§5.7.3), nếu không câu đọc lại trả số cũ mà không báo.

**So trong giao dịch nào:** trong chính UoW của `ClosePeriodAsync` (giao dịch, `Read Committed`), một kết nối. Đây là một trong hai cách `D-755` (3) cho phép.

- Bộ so hiện không để lại entity nào trong tracker (testplan §28.2), và ca `D-754` ⑥ (i)(ii) canh điều đó. Trước khoá **cấm** nạp entity `RepPeriodClose`, `RepConsistencyCheck`: chỉ đọc `DocKyDaChotAsync` và chiếu `Id`, `Projection`, `FactDate`, `MismatchKind`, `FactKey`. Nạp entity thì câu đọc dưới khoá trả bản cũ.
- **Không** dùng `SoKhongGhiAsync`: nó mở một UoW `RepeatableRead` riêng mỗi ngày, tức kết nối thứ hai suốt lượt so trong lúc giao dịch chốt đang mở.
- Còn đúng một chỗ mở kết nối thứ hai: `DocTienHoan` (`DocTienHoan.cs:43`), mỗi ngày một lần ở bộ so kênh. Chỗ này có từ lát 7b và hôm nay nằm **dưới** khoá; sau 8c nó nằm ngoài khoá. Nó chỉ đọc bảng nguồn của Sales nên mở trước khoá không làm sai dấu vân; sửa chú thích "bên gọi đã giữ khoá" ở `BoSoHieuSuatKenh.cs:10-11`. Pool đầy lúc đó thì lượt chốt lỗi khi chưa giữ khoá nào của báo cáo.

**So lại một ngày thế nào:** với mỗi phép chiếu, cắt các ngày phải so của vòng đó bằng `TapNgayDoiChieu.ChiaDoanLien`, rồi **mỗi đoạn ngày liền nhau lấy một bộ so mới** (`TaoBoSo`), `denNgay` là ngày cuối của đoạn. Đúng cách L3 đang làm (`DoiChieuDem.cs:160-179`) và luật "mỗi đoạn một bộ so mới" của §5.6. Vòng đầu là một đoạn, cả kỳ. Phép so không phải sửa.

- **Cấm dùng chung một bộ so cho nhiều đoạn.** `BoSoTonKhoNgay` giữ giá vốn theo SKU suốt đời của nó: `GiaVonTheoKhoang.NapAsync` bỏ qua SKU đã nạp (`:21`), `Lay` đọc theo vị trí ngày trong đoạn đã nạp (`:52`). Ngày 5 và ngày 20 cùng đổi mà dùng chung thì đoạn sau ném `IndexOutOfRangeException`, người chốt nhận `500` (docreview vòng 15 #1, ca (C) dưới). Bốn bộ so kia không giữ số liệu giữa các ngày (`DocVongQuay.cs:31` chỉ nhớ ngưỡng lấy từ Setting), nhưng đi cùng một đường.
- **`ThoiGianSoTon`** cộng qua mọi bộ so `TonKhoNgay` của mọi đoạn, mọi vòng. Dùng lại thân `DoiChieuDem.Cong` (`:218-229`), chuyển thành hàm của `ThoiGianSoTon` để hai nơi gọi chung.
- **`BalanceRescanned`** là `true` khi vòng 2 hoặc 3 có so lại ít nhất một ngày của `TonKhoNgay`, vì mỗi bộ so mới đọc số dư đúng một lần ở ngày đầu đoạn (`BoSoTonKhoNgay.cs:89-96`).
- Ngày X có ô đổi, thuộc `[Tu, Den]` ⇒ so lại X ở **mọi** phép chiếu. Thêm `VongQuay` ở mọi ngày D trong `[Tu, Den]` là ngày cuối của một kỳ `k` mà `k.Tu − 1 ≤ X ≤ k.Den` (ảnh tồn) hoặc `k.Tu ≤ X ≤ k.Den` (fact). X nằm trước `Tu` thì chỉ có phần `VongQuay`. Kết quả mới thay kết quả cũ của đúng (phép chiếu, ngày).
- **Chi phí, suy từ số đo lẻ của testplan §28.2, chưa đo ghép:** một đoạn quét số dư 3,7–5,5 s; một ngày ở bộ A khoảng 2 s; `VongQuay` nhiều nhất 13–16 s nếu mọi kỳ bị kéo theo. Một ngày đổi: khoảng 6–25 s. Cả kỳ đổi ở cả hai vòng sau: khoảng ba lần lượt đầu, tức bốn phút. Xấu nhất là các ngày đổi xen kẽ, vì mỗi đoạn thêm một lượt quét số dư: 16 đoạn ở cả hai vòng thì khoảng năm tới sáu phút. Tất cả nằm **ngoài** khoá 3201.

**Số phận của B1, B2:** bỏ hẳn `QuetTruocAsync`, `BatDocTruoc`, `DungDocTruocAsync`, `ChuanBiChotKyAsync`, tham số `boSoDaChuanBi`, nhánh quét lại trong `SoDuDauNgayAsync`, `ThoiGianSoTon.SoDuTruocKhoa` và `QuetLaiDuoiKhoa`, hai tham số tuỳ chọn của `BoSoTonKhoNgay`. Cả lượt so đã ở trước khoá nên lượt đọc số dư ngày đầu chính là lượt quét trước. Còn lại từ B1: `NenQuetTruocAsync` (đổi tên `NenSoTruocAsync`, bỏ điều kiện công tắc) và câu hỏi sổ cái với biên 15 phút, chuyển vào `KiemConNguyenAsync` dưới đây. Câu hỏi này **luôn** chạy, kể cả khi công tắc tắt (`D-755` (2)).

**Log "Chốt kỳ xong"** (`D-755` (7)). Việc của `ba`: SRS §13 hàng này phải khớp, cùng commit với code.

| Trường | Sau 8c |
|---|---|
| `DurationMs` | Giữ nghĩa: từ lúc có 3201 tới hết commit |
| `CompareStartedAtUtc`, `PreLockCompareMs`, `CompareRounds`, `RecomparedDays` | **Mới:** giờ bắt đầu so; thời gian so trước khoá (mọi vòng, gồm đọc dấu vân); số vòng, `1` khi không có gì đổi; số ngày phải so lại. `RecomparedDays` = số ngày **khác nhau** trong `[Tu, Den]` có ít nhất một phép chiếu được so lại ở vòng 2 hoặc 3, gồm cả ngày chỉ so lại `VongQuay`; một ngày so lại ở cả hai vòng tính **một**. Ngày trước `Tu` không được so nên không đếm |
| `LockedFingerprintMs` | **Mới, `arch` thêm:** đọc dấu vân dưới khoá. Phần lớn nhất còn trong `DurationMs`, chưa đo lúc cache lạnh |
| `BalanceMs`, `MovementMs`, `CostMs`, `ReadModelMs` | **Đổi nghĩa:** bốn phần của bộ so `TonKhoNgay`, cộng mọi vòng, nay nằm **trước** khoá, không thuộc `DurationMs`. Là thời gian câu đọc thật, không còn là thời gian chờ |
| `PreLockBalanceMs` | **Bỏ**, trùng `BalanceMs` |
| `BalanceRescanned` | Giữ tên (`D-769`, `AQ17`). Nghĩa mới: `true` khi lượt chốt này có vòng so lại **phải đọc lại số dư**. Không suy được từ `CompareRounds`: vòng chỉ so lại `VongQuay` thì vẫn `false` |

Thứ tự trong câu log: các trường mới đứng **trước** `DurationMs`, sau `BalanceRescanned` có dấu phẩy, và câu vẫn kết thúc bằng `DurationMs …, BalanceMs …, MovementMs …, CostMs …, ReadModelMs ….`. Hai ca integration khớp đúng chuỗi đó (`ReportingCongKyChotHostTests.DoiChieuTonNgay.cs:304`, `:354`).

**Tách "so" và "ghi":**

```csharp
// SoDoiChieu (Domain), hàm thuần: rút gọn kết quả một ngày theo danh sách dòng đang mở
public sealed record DongMo(Guid Id, RepProjection Projection, DateOnly Ngay, RepMismatchKind Kind, string FactKey);
public sealed record LechMoi(RepMismatchKind Kind, int TongThat, IReadOnlyList<LechSo> Dong);           // Dong: chưa có dòng mở, tối đa TranDongLechMoi
public sealed record KetQuaNgayGon(int SoLech, IReadOnlyList<Guid> IdDuocDong, IReadOnlyList<LechMoi> Moi);
public static KetQuaNgayGon Gon(KetQuaSoNgay ketQua, IReadOnlyList<DongMo> dangMo, int tran);

// DoiChieuBaoCaoService
public sealed record KetQuaSoTruoc(
    DateTime BatDauUtc, IReadOnlyList<KyDaChot> KyChot, PhamViDauVan PhamVi, IReadOnlyList<DauVanO> DauVan,
    IReadOnlyDictionary<(RepProjection Projection, DateOnly Ngay), KetQuaNgayGon> KetQua,
    ThoiGianSoTon ThoiGianSoTon, TimeSpan ThoiGianSo, int SoVong, int SoNgaySoLai, bool DocLaiSoDu)
{
    public int TongSoLech => KetQua.Values.Sum(x => x.SoLech);              // > 0 ⇒ 0014, kể cả khi DB không còn dòng mở (bước 5)
}

public Task<KetQuaSoTruoc> SoTruocKhoaAsync(DateOnly tu, DateOnly den);     // bước 2; không khoá, không ghi; hết 3 vòng ⇒ 409
public Task<TimeSpan> KiemConNguyenAsync(KetQuaSoTruoc so);                  // bước 4; dưới 3201 và 3203; khác ⇒ 409; trả thời gian đọc dấu vân dưới khoá, cho LockedFingerprintMs
public Task<IReadOnlyDictionary<RepProjection, int>> GhiKetQuaAsync(KetQuaSoTruoc so);   // bước 5; trả số dòng đã đóng theo phép chiếu
```

- **`SoDoiChieu.ChonDongDong` giữ nguyên chữ ký.** `Gon` nhận `DongMo` nên code sản phẩm hết gọi hàm này, nhưng `SoDoiChieuDongDongTests` còn gọi và không nằm trong danh sách `D-768`. Luật chọn dòng đóng tách thành **một** hàm riêng tư mà cả hai cùng gọi, không chép hai bản.
- `SoLech` của `KetQuaNgayGon` là tổng số lệch **trước** khi lọc và cắt trần; `KhongSoDuoc` ⇒ `0`.
- `IdDuocDong` tính trên danh sách đọc **trước** vòng so, nên dòng mở sau đó không bao giờ bị đóng (`D-755` (5)). `GhiKetQuaAsync` chỉ nạp các dòng có `Id` đó và còn mở.
- Dòng mới thì lọc trùng bằng bản đọc **dưới** khoá: `TC96_vi_doi_chieu_chua_commit_…` cần điều này (`D-768` (8)).
- Rút gọn **ngay sau mỗi ngày**, không giữ `KetQuaSoNgay` nguyên: kỳ lệch hết có thể tới hàng triệu `LechSo`. Giữ 200 dòng mỗi loại là đủ, vì còn một dòng mở là `0014` và cả giao dịch lùi. `TongThat` giữ cho log của `D-742`.
- Đối chiếu tay và L3 vẫn đi `DoiChieuMotNgayAsync`: so, `Gon` với danh sách mở đọc dưới 3203, rồi ghi bằng cùng thân ghi. Hành vi, log, metric của hai đường này không đổi.
- `409` mang `khoa` và một trong năm `lyDo`: số báo cáo vừa đổi; đổi liên tục sau ba vòng; có bút toán kho mới ghi vào kỳ, **kể cả bút toán ghi trong 15 phút trước lúc bắt đầu so**; danh sách kỳ đã chốt vừa đổi; điều kiện chốt vừa đổi (bước 1). Không mã lỗi mới.

| Bảo đảm | Hiện nay | Với C |
|---|---|---|
| Đủ phép so, đủ dòng, không so mẫu | Có | Có |
| `Rpt*` lúc chốt đúng là bản đã so | Nhờ khoá | Nhờ dấu vân, đọc dưới khoá |
| Nguồn đổi sau khi ngày đó đã so | **Không thấy**, trong tối đa 74–81 s (số sau `8b`) | Vẫn không thấy, trong khoảng bằng thời gian so, cũng cỡ 74–81 s, cộng vài giây |
| Bút toán kho ghi lùi trong lúc chốt | Thấy nếu commit trước lúc ngày đó được đọc dưới khoá | Commit trước câu hỏi sổ cái dưới khoá ⇒ `409` |

- **Khoảng hở nguồn (hàng thứ ba): đã nhận** (`D-755`), vì khoá 3201 chưa bao giờ chặn nguồn. Vận đơn xác nhận trong lúc đó vào ngày xác nhận ở kỳ mở; huỷ, hoàn đơn lùi ngày vào kỳ thì L3 kênh mở dòng lệch đêm sau. **Doanh thu của hoá đơn hoặc đơn bị huỷ, và giá vốn vừa duyệt, có thể không ai thấy**, vì L3 không so `BanHang`; kết quả giống việc làm ngay sau khi chốt, muốn sửa thì mở lại kỳ. Không thêm cổng đọc ở Pos, Sales, Pricing.
- **Hệ quả của biên 15 phút ở câu hỏi sổ cái** (suy ra từ code, chưa chạy): bút toán của kỳ ghi trong 15 phút trước lúc bắt đầu so cũng bị coi là mới, nên bấm lại vẫn `409` tới khi nó cũ hơn 15 phút. Hay gặp nhất khi chốt ngay sau nửa đêm cuối kỳ. `409` phải nói rõ lý do này trong `lyDo`.
- `DoiChieuMotNgayAsync` phải tách "so" khỏi "ghi dòng lệch". Lát 10 làm trước và cần đúng phần tách này cho `GET drift`; `8c` dùng lại.
- **Bỏ B2, giữ câu kiểm sổ cái của B1**, vì phần đọc đã ra ngoài khoá. Khi `8c` vào code thì `D-746` (3)(4) hết hiệu lực; K11 chỉ còn phần ngoài khoá của `DocTienHoan` (trên).
- Người bấm chốt kỳ vẫn chờ cả lượt so, hơn một phút ở bộ A. C chỉ rút ngắn thời gian **giữ khoá**. Chưa kiểm hạn chờ của trình duyệt và BFF.
- `DurationMs` giữ nghĩa cũ (từ lúc có khoá tới commit), nên không đổi cách đo. Log thêm giờ bắt đầu so, thời gian so trước khoá, số vòng, số ngày so lại. Giờ bắt đầu so là chỗ tra khi một hoá đơn huỷ trước giờ chốt mà vẫn nằm trong số đã chốt.
- **Điều kiện trước khi viết code:**
  1. `EXPLAIN (ANALYZE, BUFFERS)` câu dấu vân, **tổng cả năm bảng**, cả quý, hai lần, lần chậm hơn ≤ 10 s. **Đạt:** 1,29 và 1,39 s ([testplan](../../tests/REP-003-testplan.md) §28.4). Đo lúc cache ấm, không có ghi đồng thời; hai trường hợp đó chưa đo.
  2. Người chưa chọn nới ngưỡng ở `D-756`. **Còn chờ**, xét lại ngay trước khi bắt đầu `8c`.
  3. `ba` đã sửa SRS §8.2 #8, §12, §13 và thêm dòng chờ ký ở §15.4. **Đã có** ở SRS v0.26 (§15.4 #15).
- Ca test: tám ca (i)–(viii) và sáu đối chứng âm ở `D-755` ⑥, PostgreSQL thật, chen bằng rào chứ không bằng `Sleep`. Ca (ix) "mọi ca chốt kỳ cũ vẫn xanh" nay theo `D-768`, bảng dưới. Đo lại NFR-013 theo `D-745` (6).

**Ca cũ được đổi hoặc bỏ** (`D-768` ①; tên đủ và kỳ vọng từng ca ở dòng đó). I = integration `ReportingCongKyChotHostTests`, U = unit:

| `D-768` | Được làm gì | Ca |
|---|---|---|
| (1) | Lần đầu đòi `409`, 0 dòng ghi; bấm lại trong cùng ca rồi giữ khẳng định cũ | Bấm lại ⇒ `0014`: I `D744_viii_but_toan_lui_…__0014`, U `B1_but_toan_lui_sau_luc_quet_…__0014`. Bấm lại ⇒ `DaChot`: I `D744_viii_log_BalanceRescanned_…` nhánh `true`, U `B1_quet_lai_thi_log_…`, I `TC80_chot_ky_CHO_…`, I `TC42_iii_kenh__chot_ky_cho_…`. Riêng hai ca `D744_viii_log_…` và `B1_quet_lai_thi_log_…`: sau khi bấm lại, **chỉ** vế `BalanceRescanned` đổi sang `false`, được đổi tên ca; lần đầu vẫn đòi `lyDo` về bút toán kho, `BalanceMs ≥ 180` giữ nguyên (`D-769`) |
| (2) | Đổi vế đầu thành "pool đầy vẫn chốt được" | I `D746_pool_day_luc_chot_ba_ngay_…`. Đạt được vì dưới khoá không mở kết nối thứ hai |
| (3) | Chỉ đổi mốc câu hỏi sổ cái sang hết `ToDate` | U `B1_quet_so_du_TRUOC_khoa_…`, `B1_ky_hai_ngay_…` |
| (3) | Chỉ đổi trường log. Khẳng định mới của hai ca U: ngay dưới bảng | U `B1_DurationMs_va_BalanceMs_…`, U và I `NFR013_log_chot_ky_xong…` |
| (4) | Giữ ca, đổi tên, bỏ khẳng định khung `DocMotNgayAsync` | I `D744_ix_tac_vu_doc_truoc_loi_…` |
| (5) | Viết lại, vì `QuetTruocAsync` bị bỏ | U `B1_bo_so__so_quet_truoc_dung_mot_lan`, `B1_bo_so__so_quet_cua_ngay_khac_khong_dung` |
| (6) | Được bỏ, trong đúng commit gỡ B2 | 8 hàm, 9 ca `D744_ix_*` của `BoSoTonKhoNgayDocTruocTests` |
| (7) | Chỉ thêm `GhiTuLauAsync` giữa lần ghi và lần chốt, ngay trong ca, không đặt vào hàm chung | Danh sách ở `D-768` (7) |

**Khẳng định mới của hai ca U ở hàng (3) "Chỉ đổi trường log".** Bốn phần của bộ so nay nằm trước khoá, nên vài phép so cũ sai **theo thiết kế**. Đổi đúng như bảng thì không phải nới test; đổi khác bảng là P1 cho `rev`:

| Ca (`RepVanHanhAppServiceTests.DoiChieuTonNgay.cs`) | Cũ | Mới |
|---|---|---|
| `B1_DurationMs_va_BalanceMs_…` `:682` | `PreLockBalanceMs >= 1_400` | `BalanceMs >= 1_400` |
| cùng ca `:683` | `DurationMs < PreLockBalanceMs` | `DurationMs < BalanceMs` (`D-770`). Không so với `PreLockCompareMs`: số đó còn gồm đọc dấu vân, nên đồng hồ bấm nhầm từ giữa phần so vẫn có thể xanh |
| cùng ca `:684` | `BalanceMs < PreLockBalanceMs` | **Bỏ**, hết nghĩa vì hai số nay là một. Thay bằng `PreLockCompareMs >= BalanceMs`. Tên ca cũ nói ngược lại thiết kế mới, đổi thành `B1_DurationMs_khong_gom_phan_so_truoc_khoa` |
| `NFR013_log_chot_ky_xong__…` `:874` | `PreLockBalanceMs >= 180` | `BalanceMs >= 180` |
| cùng ca `:879` | `DurationMs >= BalanceMs + MovementMs + CostMs + ReadModelMs` | `PreLockCompareMs >=` tổng bốn phần đó |

Mọi khẳng định khác của hai ca giữ nguyên: log chỉ ra sau commit, `BalanceRescanned = false`, chặn dưới của `MovementMs`, `CostMs`. Ca I `NFR013_log_chot_ky_xong_chi_ra_…` không cần sửa nếu giữ đúng thứ tự câu log ở trên.

**Ca mới của `D-769`:**

| Ca | Kết quả đòi | Đối chứng âm |
|---|---|---|
| (A) Unit: một ngày trong kỳ đổi dấu vân giữa vòng đầu, số vẫn đúng | `DaChot`, `BalanceRescanned = true`, `CompareRounds = 2`, `RecomparedDays = 1` | Luôn gán `false` ⇒ đỏ |
| (B) Unit: chỉ ảnh tồn của ngày **trước** kỳ đổi, kéo so lại mỗi `VongQuay`; kỳ chốt chứa đúng một ngày cuối kỳ vòng quay | `DaChot`, `CompareRounds = 2`, `RecomparedDays = 1`, `BalanceRescanned = false` | Gán `BalanceRescanned = CompareRounds > 1` ⇒ đỏ |
| `D-769` ⑥ (i), gộp vào `D-755` ⑥ (viii): đơn giao trong kỳ đang chốt, fact ở kỳ khác đã chốt; kỳ kia được mở lại trong lúc so, chưa tính lại. Đổi kỳ kia thẳng ở DB vì lượt chốt đang giữ khoá Redis | `409`, không chốt | Bỏ so danh sách kỳ ⇒ đỏ |
| ⑥ (ii): fact của một ngày mở **ngoài** khoảng đổi trong lúc so | `DaChot`, một vòng | Lấy dấu vân fact mọi ngày ⇒ đỏ |
| ⑥ (iii): kỳ kia mở rồi chốt lại, cùng `Id` | `409` | Chỉ so `Id` ⇒ đỏ |

Ca integration `D-755` ⑥ (ii), nhánh "số mới đúng", kiểm thêm `BalanceRescanned = true`.

**Ca thêm sau docreview vòng 15** (*`arch` thêm*; bắt buộc như các ca trên):

| Ca | Kết quả đòi | Đối chứng âm |
|---|---|---|
| (C) Unit: kỳ ba ngày, ngày đầu và ngày cuối cùng đổi dấu vân giữa vòng đầu, ngày giữa không; số vẫn đúng; cùng SKU có tồn ở cả ba ngày. Đổi ở bảng **ô doanh thu**, không phải ảnh tồn hay fact, để không kéo thêm ngày `VongQuay` | `DaChot`, `CompareRounds = 2`, `RecomparedDays = 2`, `BalanceRescanned = true`; quét số dư ba lần (vòng đầu một, vòng hai mỗi đoạn một) | Vòng so lại dùng chung một bộ so cho mọi đoạn ⇒ `IndexOutOfRangeException`, đỏ |
| (D) PostgreSQL, khuôn `TC96_vi_chieu_nguoc__…`: ngày đang có ba dòng lệch mở (`NgayDaLechAsync`), rebuild cho khớp; đối chiếu tay so khớp, đóng ba dòng, **chưa** commit; gieo thêm một hoá đơn vào ngày đó; gọi chốt kỳ, chờ tới khi nó đứng ở khoá 3203; đối chiếu tay commit. Hoá đơn mới phải làm lệch **đúng ba khoá cũ**: có khoá lạ thì thành dòng mới và ca xanh giả | `0014`, 0 kỳ `DaChot`, ba dòng cũ vẫn là đã đóng, không có dòng mới | `0014` chỉ đếm dòng mở trong DB ⇒ kỳ `DaChot`, đỏ |
| (E) Unit: `ICongDauVan` giả trả số khác nhau ở **mọi** lần đọc | `409 Lock:0001`, `lyDo` "đổi liên tục"; `Cong.LoiGoi` không có `"chot"`; đúng ba lượt so (quét số dư ba lần), bốn lần đọc dấu vân; 0 kỳ | Trần 3 thành 4 ⇒ đỏ. Hết vòng mà vẫn đi xin khoá ⇒ đỏ. Bản giả phải **ném** ở lần đọc thứ mười, để bỏ hẳn trần thì ca đỏ chứ không treo |
| (F) Unit: có kỳ khác đã chốt giao khoảng, nên bước kiểm rẻ không đạt; kỳ đó được mở lại đúng lúc xin khoá 3201 (`Cong.KhiChot`, một lần) | `409 Lock:0001`, `lyDo` "điều kiện chốt vừa đổi"; 0 kỳ `DaChot`; chưa so gì (0 lượt quét số dư). Bấm lại ⇒ `DaChot` | Coi "chưa so" như "so xong, không lệch" rồi đi tiếp ⇒ kỳ `DaChot`, đỏ. Đừng chỉ xoá nhánh này: tham chiếu rỗng cũng làm ca đỏ nhưng không chứng minh gì |

- **Số ca** unit và integration, đếm riêng, sau 8c không được thấp hơn số đo ngay trước 8c. Thấp hơn ⇒ người duyệt, không commit phần bỏ.
- Ca ngoài bảng mà đỏ ⇒ sửa code, không sửa ca. Nới chữ ký hạ tầng test (constructor, bản giả của `ICongDauVan` trong `BoVanHanh`) không phải sửa khẳng định.
- `qa` sửa test, vì `be` không ghi được `test/**`; hai phần phải vào cùng commit.

#### 5.7.5 Thứ tự và phần bị chặn

Thứ tự (`D-754` (2)): **`8b` → `9a` → `9b` → `9c` → `10` → `8c`**. `8b`, `9a`, `9b`, `9c`, `10` đã đóng (§9.1), lát `11` cũng vậy; **chỉ còn `8c`**.

- `9a`, `9b`, `9c`, `10` không bị NFR-013 chặn: không thêm phép so, không thêm việc dưới khoá 3201. Đối chiếu 31 ngày qua `GET drift` sẽ mất cỡ phút.
- `8c` làm cuối, để dùng lại phần tách "so" và "ghi" của lát 10, và để người kịp trả lời `D-756`. Số đo sau `8b` không đạt, nên chỉ bỏ `8c` khi người nới ngưỡng.
- **NFR-013 là nợ chặn phát hành** (`D-745` (7)), không chặn đóng lát 8. Người nới ngưỡng thì bỏ `8c`, hàng `W33-2` vẫn đóng được với nợ này ghi rõ (`D-754` (5)). Nhánh dừng vì câu dấu vân quá 10 s không còn: đã đo 1,39 s.
- `8c` còn cần chữ ký người ở SRS §15.4 trước khi merge `main` và phát hành.

---

## 6. Hợp đồng

### 6.1 Danh sách

| Hợp đồng | Chủ → bên gọi | Loại | Phá vỡ? |
|---|---|---|---|
| `IStockLedgerReportReader` + 2 DTO | Inventory → Reporting (`TonKhoNgay`, bộ so, drift) | mới | không |
| `IOrderReportReader` + 4 DTO | Sales → Reporting (`HieuSuatKenh`, bộ so, drift) | mới | không |
| `IChannelDirectory` + 2 DTO | ChannelHub → Reporting (`SettlementPending`; tên shop lúc đọc) | mới | không |
| `IUnclassifiedTaxSkuLookup` | Reporting khai, `src/eCommerce.Application` cài | mới | không |
| `ICostPriceLookup` | Pricing → Reporting (`TonKhoNgay`, bộ so, drift) | dùng nguyên | không |
| `IInventoryTurnoverReportAppService`, `IChannelPerformanceReportAppService` | Reporting → Web Admin | mới, theo SRS §6.1 | không |
| `IInventoryTurnoverExportAppService`, `IChannelPerformanceExportAppService` | Reporting → Web Admin (nút xuất tệp, F4) | mới, *đã code, lát 10* | không |
| `IReportAdminAppService.GetDriftAsync` | Reporting → vận hành | thêm method, *đã code, lát 10* | không |
| `IWarehouseNameLookup` + 1 DTO (§6.3) | Inventory → Reporting (tệp tồn kho; danh sách kho cho màn) | mới, *đã code, lát 11* (`D-766` (3), `D-767`) | không |
| Enum `RepProjection`, `RepMismatchKind` trong OpenAPI | Reporting → Web Admin | thêm giá trị cuối dải | không |

Ba cổng đọc theo khuôn `IDeliveredShipmentReader`: không `IApplicationService`, không `[Authorize]`, tenant từ data filter, không nhận `TenantId`; đầu vào sai ném `ArgumentException` trước mọi truy vấn; tên lớp cài đặt **kết thúc bằng** tên interface bỏ chữ `I` để ABP tự đăng ký, có test resolve từ Host thật (`D-688`). Lớp cài `IChannelDirectory` tên **`ChannelHubChannelDirectory`**, không phải `ChannelDirectory`: Host đã có lớp trùng tên (`src/eCommerce.Application/Catalog/ChannelDirectory.cs:34`) và `HopDongHostTests` cấm module nhắc tên đó.

### 6.2 Inventory

```csharp
namespace eCommerce.Inventory.Reporting;   // Inventory.Application.Contracts/Reporting

public interface IStockLedgerReportReader
{
    /// Số dư mọi (kho, SKU) từ các bút toán OccurredAtUtc < beforeUtc. Quét gần hết sổ cái: gọi một lần cho cả lượt.
    Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default);

    /// Phát sinh [fromUtc, toUtc), nhóm (kho, SKU, loại). Khoảng tối đa 24 giờ.
    Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// OccurredAtUtc nhỏ nhất của các bút toán CreationTime >= recordedFromUtc (và OccurredAtUtc < occurredBeforeUtc nếu có). Không có ⇒ null.
    Task<DateTime?> GetEarliestOccurredAsync(DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default);
}
// StockBalanceDto       { WarehouseId, Sku, OnHand, Reserved, Holding, Damaged }
// StockMovementTotalDto { WarehouseId, Sku, StockMovementType MovementType, Quantity, OnHandDelta, ReservedDelta, HoldingDelta, DamagedDelta }
```

**Hàm dấu** ở `Inventory.Domain`, cạnh `ApplyMovement`:

```csharp
public readonly record struct StockDimensionEffect(int OnHand, int Reserved, int Transferring, int Shipping, int Holding, int Damaged, int Warranty);

public static class StockMovementEffect
{
    public static StockDimensionEffect Of(StockMovementType type);   // loại lạ ⇒ ArgumentOutOfRangeException
}
```

- Test duyệt `Enum.GetValues<StockMovementType>()`: dựng `InventoryItem` có sẵn số ở mọi chiều, gọi `ApplyMovement(type, 1)`, độ lệch từng chiều phải bằng `Of(type)`. Thêm loại mới mà quên thì đỏ.
- **Không** đổi `ApplyMovement` sang dùng hàm này: đường ghi tồn kho đang đúng, sửa nó là mở rủi ro ngoài phạm vi. `DoiSoatTonKho.Dau` giữ nguyên cho job đối soát kho.
- SQL nhóm theo `MovementType` rồi nhân dấu trong bộ nhớ: không chép luật dấu vào SQL.
- Quyết định loại nào vào `SaleQty`, `ReceiptQty` nằm ở Reporting (`TinhTonNgay`), không ở Inventory.

### 6.3 Sales, ChannelHub, thuế

```csharp
namespace eCommerce.Sales.Reporting;   // Sales.Application.Contracts/Reporting

public interface IOrderReportReader
{
    /// 1..1000 id, không trùng. Đơn không có ⇒ vắng mặt.
    Task<IReadOnlyList<OrderReportDto>> GetByIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default);

    /// Sự kiện tạo/huỷ/hoàn có OccurredAtUtc HOẶC RecordedAtUtc trong [FromUtc, ToUtc). Keyset (RecordedAtUtc, OrderId, Kind), trang 1..5000.
    Task<OrderCountEventPageDto> GetCountEventsAsync(GetOrderCountEventsInput input, CancellationToken ct = default);

    /// Lần hoàn tiền Succeeded có OccurredAtUtc hoặc RecordedAtUtc (nghĩa ở D-729) trong khoảng; kèm phiếu có liên quan tới khoảng mà
    /// số lần hoàn qua cổng lệch số dòng kết quả thành công, với hai mốc trống ⇒ bên gọi PHẢI ném, không được bỏ qua.
    /// Có dòng kết quả thành công mà 0 lần hoàn ⇒ một dòng, RefundId trống, Amount = 0 (D-748).
    /// Không đọc được phiếu trả hoặc đơn ⇒ vẫn trả dòng, xoá trống hai mốc sau khi lọc theo khoảng (D-749, D-750).
    /// Bất biến: có mốc ⇒ RefundId, OrderId, ChannelCode, Currency đều có.
    /// Nhiều câu đọc: bên gọi PHẢI mở một UoW RepeatableRead (§5.5).
    Task<IReadOnlyList<OrderRefundReportDto>> GetRefundsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// Đơn có dòng lịch sử trục Reconciliation với CreationTime trong khoảng.
    Task<IReadOnlyList<Guid>> GetReconciliationChangedOrderIdsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// Đơn tạo trong khoảng, đang ở trạng thái huỷ/hoàn mà không có dòng lịch sử tương ứng: chỉ để log + metric.
    Task<int> CountEndedWithoutHistoryAsync(DateTime createdFromUtc, DateTime createdToUtc, CancellationToken ct = default);
}
// OrderReportDto       { OrderId, ChannelCode, ChannelShopId?, Currency, DiscountTotal, ShippingTotal, ChannelFeeAmount?, ShippingFeeActual?,
//                        CodAmount?, ReconciliationStatus }
// OrderCountEventDto   { OrderId, ChannelCode, ChannelShopId?, OrderCountKind Kind, OccurredAtUtc, RecordedAtUtc }
// OrderRefundReportDto { Guid? RefundId, ReturnId, Guid? OrderId, string? ChannelCode, ChannelShopId?, Amount, string? Currency,
//                        OccurredAtUtc?, RecordedAtUtc? }
// enum OrderCountKind  { Created = 0, Cancelled = 1, Returned = 2 }
```

Cổng trả **mốc giờ**, không trả `BusinessDate`: ngày phụ thuộc kỳ chốt, là luật của Reporting.

**`GetRefundsAsync` chọn phiếu ứng viên** cho phần hoàn qua cổng bằng **hợp** hai câu: phiếu có dòng `KET_QUA_CONG` với một trong hai mốc nằm trong khoảng; và phiếu có lần hoàn qua cổng `Succeeded` mà lúc **gửi lệnh** nằm trong khoảng. Câu thứ hai chỉ để phát hiện dòng lịch sử bị thiếu, không dùng giờ gửi làm mốc; bỏ nó thì phiếu mất dòng lịch sử không bao giờ được đọc tới. Nạp đủ mọi lần hoàn và mọi dòng `KET_QUA_CONG` của phiếu ứng viên theo lô ≤ 1000, ghép (hàm thuần `GhepKetQuaHoan`, ở Sales), rồi mới lọc theo khoảng.

**Phiếu ứng viên có dòng kết quả thành công mà 0 lần hoàn qua cổng `Succeeded`** (`D-748`; `fe99330f` còn im lặng ở ca này, sửa ở đầu lát 7a): trả một dòng với `RefundId` trống, `Amount = 0`, `Currency` là `RefundCurrency` của phiếu, đơn, kênh, shop như thường, hai mốc trống. Câu thứ nhất đã chọn được phiếu này nên không thêm câu tìm phiếu. "Thành công" là `ToStatus` bằng `Succeeded` hoặc `Pending`; phép nhận biết đặt trong `GhepKetQuaHoan` để hàm ghép và cổng dùng chung một điều kiện. Phiếu chỉ có dòng `Failed`, `Unknown` ⇒ không trả gì.

**Không đọc được phiếu trả hoặc đơn** (`D-749`, `D-750`, đóng `REP-003-AQ9`; sửa cùng commit với `D-748`). Cổng vẫn trả dòng, áp cho hoàn tay, hoàn qua cổng và cả dòng 0 lần hoàn ở trên. Lọc theo khoảng **trước**, xoá trống hai mốc **sau**, nên chỉ ngày có liên quan bị lỗi. `RefundId`, `ReturnId`, `Amount` giữ nguyên. Reporting đọc nguyên nhân theo thứ tự:

| Thứ tự | Dòng có hai mốc trống và | `lyDo` |
|---|---|---|
| 1 | `OrderId` trống (`ChannelCode`, `ChannelShopId` cũng trống) | không đọc được phiếu trả |
| 2 | `OrderId` có, `ChannelCode` trống (`ChannelShopId` cũng trống) | không đọc được đơn |
| 3 | Còn lại | không ghép được kết quả hoàn |

- `Currency` chỉ trống khi 0 lần hoàn **và** không đọc được phiếu.
- Bỏ hai chỗ của `fe99330f`: `continue` kèm `Warning` (`OrderReportReader.cs:196-201`) và đường lùi "kênh của phiếu, shop trống" (`:203-210`).
- Chỉ gặp khi CSDL bị sửa tay: không có đường code nào xoá phiếu trả hay đơn. Không tắt bộ lọc xoá mềm, không thêm khoá ngoại. Chức năng xoá phiếu trả sau này phải chặn phiếu đã có lần hoàn `Succeeded`, hoặc thay `D-749` trước.
- `GetCountEventsAsync` không đổi: đơn không đọc được thì vắng khỏi mọi số đếm.

```csharp
namespace eCommerce.ChannelHub.Directory;
public interface IChannelDirectory
{
    Task<IReadOnlyList<ChannelInfoDto>> GetChannelsAsync(CancellationToken ct = default);                                      // { Code, Name, ChannelType Type }
    Task<IReadOnlyList<ChannelShopInfoDto>> GetShopsAsync(IReadOnlyCollection<Guid> shopIds, CancellationToken ct = default);  // { Id, ChannelCode, ShopName }
}

namespace eCommerce.Reporting;   // Reporting.Domain/Nguon
public interface IUnclassifiedTaxSkuLookup
{
    /// Trong các SKU đưa vào, SKU nào chưa phân loại thuế tại ngày `at`. Cùng luật TaxRateResolver với TaxUnclassifiedSkuCounter.
    /// SKU không có biến thể trong danh mục ⇒ chưa phân loại (D-747).
    Task<IReadOnlySet<string>> GetUnclassifiedAsync(IReadOnlyCollection<string> skus, DateOnly at, CancellationToken ct = default);
}
```

`IChannelDirectory` không trả token hay trạng thái kết nối của shop.

**`IUnclassifiedTaxSkuLookup`** (`D-747`):

- SKU không có biến thể (hàng mô hình mới, biến thể đã xoá mềm, SKU lạ) tính là **chưa phân loại**. `CatProducts.VatPercent` là số người bán tự khai, **cấm** coi là đã phân loại. Không tắt bộ lọc xoá mềm.
- Bộ ghi (lát 7a) hỏi bằng tập SKU **khác nhau** trong nhóm tiền của ô, `at` = ngày của ô. Thiếu biểu thuế `VAT10` ở ngày đó ⇒ để ngoại lệ ra ngoài, không đổi thành `0`. Biểu thuế hiện chỉ seed cho host: tenant riêng phải có biểu thuế trước khi chạy làn kênh.
- Không đối chiếu số này với gauge của `TaxUnclassifiedSkusWorker`: gauge đếm biến thể đang bán, báo cáo xét hàng đã bán.
- Chưa có màn hay API nào tạo `TaxClassification`, nên hôm nay số này bằng đúng số SKU đã bán trong ô. Cách phân loại cho hàng không có biến thể là nợ của `XC-006`, xong trước khi code `EINV-*`, không làm trong `WP-33`.

**Tên kho** (`D-766` (3), `D-767` (1), TẠM CHỐT; SRS §15.1 Q37). *Đã code ở lát 11, `eb735709`*; nợ K15 đã trả.

```csharp
namespace eCommerce.Inventory.Reporting;   // Inventory.Application.Contracts/Reporting/IWarehouseNameLookup.cs

public interface IWarehouseNameLookup
{
    /// Kho theo tập id, gồm kho đã ngừng. Tối đa 1000 id; rỗng ⇒ rỗng, không truy vấn. Id không thấy ⇒ vắng mặt.
    /// null hoặc quá trần ⇒ ArgumentException, trước mọi truy vấn.
    Task<IReadOnlyList<WarehouseNameDto>> GetByIdsAsync(IReadOnlyCollection<Guid> warehouseIds, CancellationToken ct = default);

    /// Mọi kho của tenant hiện tại, gồm kho đã ngừng, xếp theo Code (Ordinal). Không phân trang, không cắt bớt.
    Task<IReadOnlyList<WarehouseNameDto>> GetAllAsync(CancellationToken ct = default);
}
// WarehouseNameDto { Id, Code, Name }: sealed, required, init
```

- **Lớp cài:** `WarehouseNameLookup : IWarehouseNameLookup, ITransientDependency` ở `Inventory.Application/Reporting/`, cạnh `StockLedgerReportReader`. ABP tự đăng ký theo tên: không sửa `InventoryApplicationModule`, không `[ExposeServices]`. Cùng luật với ba cổng đọc ở §6.1: không app service, không route, không quyền. Khuôn: `ChannelHubChannelDirectory.cs:36-52`.
- **Phụ thuộc mới: 0.** Reporting đã có `ProjectReference` và `[DependsOn]` tới `Inventory.Application.Contracts` (`ReportingApplicationModule.cs`). Host và Web đều nạp `InventoryApplicationModule` qua `eCommerceApplicationModule.cs:40`, nên không gặp lỗi kiểu K13.
- **Lọc:** để nguyên hai data filter của ABP trên `Warehouse` (`FullAuditedAggregateRoot`, `IMultiTenant`; `StockDocument.cs:19`): kho của tenant khác và kho đã xoá mềm vắng mặt. Hôm nay không có đường code nào xoá kho. **Không** lọc `IsActive`. Câu SQL chỉ chiếu ba cột; không trả địa chỉ, không trả trạng thái.
- **Xếp trong bộ nhớ** bằng `StringComparer.Ordinal` như `WarehouseAppService.cs:46`; `ORDER BY` của PostgreSQL theo collation của DB nên thứ tự có thể khác giữa hai máy.
- **Cấm** ở phần `REP-003`: `IWarehouseAppService` (đòi quyền kho, `WarehouseAppService.cs:30`), `IWarehouseDirectory` của Reconciliation, `IRepository<Warehouse>`. `TongHopBaoCaoService.cs:64` đang dùng `IRepository<Warehouse>` là code của `WP-08`, để nguyên. **Cấm** cả `RptDimStores` làm nguồn mã, tên kho, dù là bảng của Reporting: bảng chỉ có kho từng xuất hiện trong dòng bán, `Code`, `Name` có thể trống và chỉ cập nhật khi kho có dòng bán mới (`TongHopBaoCaoService.cs:797-815`), nên sẽ thiếu kho hoặc ra tên cũ mà không ai biết.
- **Bên gọi:** `ExportAsync` của tồn kho gọi `GetByIdsAsync`; `GetWarehousesAsync` gọi `GetAllAsync` (§6.4).
- **Lùi:** bỏ giao diện, lớp cài, hai lời gọi, action `warehouses`; sinh lại `openapi.v1.json`, `schema.d.ts`; tệp quay về cột GUID. Không có dữ liệu phải dọn. F1 đã lên thì lùi F1 trước.

### 6.4 API

Route, quyền, DTO và luật gộp `NULL` theo SRS §6.1, §6.2. Phần chốt thêm:

| Điểm | Chốt |
|---|---|
| Controller | Hai controller mới: `InventoryTurnoverReportsController` (đã có, lát 9a, năm `GET`), `ChannelPerformanceReportsController` (đã có, lát 9b, sáu `GET`); `GET drift` và hai `POST …/export` nằm ở `ReportsController` (đã có, lát 10, `ReportsController.cs:158-178`) ⇒ hai ca ghim route (`RepBatBienTests.cs:196-230`, `Wp08BaoCaoTests`) nay đòi đúng 12 `GET`, 8 `POST`. `InventoryTurnoverReportsController` thêm `aging` ở lát 9c, `warehouses` ở lát 11, thành bảy `GET`; hai ca ghim đó không đổi |
| Quyền | `[Authorize]` ở class **và** method của **app service**, không chỉ controller: ABP tự sinh thêm route cho mọi app service của assembly (`eCommerceHttpApiHostModule.cs:632-646`) |
| Đọc nhiều câu | Một UoW chỉ đọc `RepeatableRead`, khuôn `DocChungAnhAsync` (`ReportAppService.cs:373-380`) |
| `daily-snapshots` | Bắt buộc có `Sku`, hoặc khoảng đúng một ngày; thiếu cả hai ⇒ `0002`. Không cho quét cả bảng ngày |
| Thiếu kho (`D-724` (3)) | DTO vòng quay (cả bản không có giá vốn) thêm `FactLinesWithoutWarehouse int`: số dòng fact trống kho của SKU trong kỳ, đếm lúc đọc cho các SKU của trang, đi index `(TenantId, Sku)` sẵn có; 0 cột mới. Lớn hơn `0` ⇒ nhãn **"chưa biết đơn xuất từ kho nào"**, thay cho nhãn "chưa có giá vốn" và "chưa phân loại — thiếu giá vốn". Tệp xuất dùng cùng nhãn |
| Hàng chậm: hai route (`D-757`) | `GET …/slow-moving` (`Reports.InventoryTurnover`), hàng là `InventoryTurnoverDto`. `GET …/slow-moving/cost` (`GetSlowMovingCostAsync`), đòi thêm `Reports.GrossMargin`, hàng là `InventoryTurnoverCostDto`. Cùng đầu vào, cùng tập dòng, cùng `TotalCount` và `UnclassifiedSkuCount`. Không xét quyền bên trong method để đổi thứ tự hay để trống cột |
| Hàng chậm: thứ tự và dòng trống (`D-757`) | `/slow-moving`: `DaysOfInventory` giảm dần, **trống lên đầu** (còn tồn mà cả kỳ không bán, tức chậm nhất). `/slow-moving/cost`: `ClosingValueAmount` giảm dần, **trống xuống cuối** (thiếu giá vốn, không xếp theo tiền được), rồi như route kia. Sau cùng: `ClosingQty` giảm dần, `Sku`, `WarehouseId`. Khoá xếp dòng trống viết tường minh trong câu truy vấn (`InventoryTurnoverReportAppService.cs:161`, `:171-172`), không dựa vào mặc định của PostgreSQL |
| `HasOpenMismatch` (`D-758`) | Bật khi còn dòng lệch mở của phép chiếu **màn đó dùng**. Bốn route vòng quay và hàng chậm: `TonKhoNgay` có `FactDate` trong `[PeriodStart − 1, PeriodEnd]`, hoặc `VongQuay` trong `[PeriodStart, PeriodEnd]`. Lùi một ngày vì số đầu kỳ chép từ ảnh ngày đó (§5.4), mà bộ so `VongQuay` tính lại từ chính ảnh đó nên không thấy sai. `daily-snapshots`: `TonKhoNgay` trong khoảng đọc, không lùi. Trang ngày và tổng kỳ của kênh: chỉ `HieuSuatKenh` trong khoảng đọc, không lùi. Xét cả tenant, không theo bộ lọc; lệch của `BanHang` không bật cờ |
| `BatBuocCoGiaVon` (`D-759` (2)) | Chỉ `/inventory-turnover` và `/cost`, mặc định `false`. Cả kỳ còn một dòng `CostMissing` ⇒ `0018`, kiểm **trước** khi áp bộ lọc. Kỳ chưa kết thúc hoặc chưa có dòng ⇒ `200` rỗng. Tenant có bán online thì hôm nay gần như luôn bị từ chối (§10 K1) |
| Lọc theo danh mục hàng (`D-759` (1)) | **Không có ở `WP-33`**: Reporting không có cột danh mục và không có cổng đọc nào đưa vào. Cấm đọc bảng sản phẩm từ app service báo cáo. Nợ của WP báo cáo kế tiếp có chạm Catalog; người ký có thể đòi làm trước release (SRS §15.1 Q35) |
| Kỳ chưa kết thúc (`D-723` (4)) | `200`, danh sách rỗng, `PeriodNotEnded = true`, không tính cờ; FE ghi "kỳ chưa kết thúc, có số từ ngày …" (`PeriodEnd` + 1), không hiện `0` |
| `aging`: công thức (`D-725`, đã ký ở `D-733`). *Đã code, `c4ba083f`* | Hàm thuần `TinhTuoiTon` theo (kho, SKU): lấy `ClosingOnHand` của ngày xem, trừ dần từ ngày nhập gần nhất trở về trước bằng `ReceiptQty + TransferInQty + ReturnQty` của bảng ngày. Năm nhóm của SRS cộng nhóm thứ sáu **"không rõ tuổi"** (`UnknownAgeQty`) cho phần còn dư khi hết lịch sử; không dồn vào `> 180`. Tổng sáu nhóm = `ClosingOnHand`. Chỉ số lượng, tính lúc đọc, 0 cột. Tuổi tính theo **kho đó**: chuyển kho hay khách trả thì tính lại từ đầu, FE ghi câu này |
| `aging`: hợp đồng (`D-762` (1)–(3), TẠM CHỐT). *Đã code, `c4ba083f`; câu đọc gộp `f4ff996e`* | `GET /inventory-turnover/aging` trả **một** dòng tổng theo bộ lọc, không có danh sách SKU, không tiền. Đầu vào, cách đọc, biên, hai cờ: khối "Tuổi tồn" dưới bảng |
| Kênh: sáu route (`D-760` (1)(2)(5)) | Dưới `/channel-performance`: gốc, `/summary`, `/trend` đòi `Reports.ChannelPerformance`; `/margin`, `/summary/margin`, `/trend/margin` đòi thêm `Reports.GrossMargin` và là nơi **duy nhất** có LG1, LG2. Mỗi cặp cùng đầu vào, cùng tập ô. Trang ngày (`ChannelPerformancePageDto` và bản `Margin`) và tổng kỳ mang kỳ đọc, bốn cờ, độ mới, trạng thái lượt gần nhất. `/summary` xếp kênh theo doanh thu ròng; `/summary/margin` theo LG2, thiếu giá vốn xuống cuối; không có tham số sắp xếp |
| Kênh: `/trend` (`D-760` (3)(4)) | Danh sách điểm trần, **không có cờ**: FE lấy cờ từ `/summary` cùng khoảng. Một chuỗi gộp theo bộ lọc, không phải mỗi kênh một chuỗi. Ngày, tuần, tháng không có ô thì không có điểm |
| Kênh: số gộp (`D-760` (6), `D-761` (3)) | Hàm thuần `GopOKenh`. Một ô `CostMissing` ⇒ tổng LG trống. Ngày không có ô thì **không** làm trống tổng: trả tổng các ô đang có, kèm cờ ở hàng dưới. Không có ô nào ⇒ `Total` trống. Cảnh báo thuế chỉ có `HasUnclassifiedTaxSku`, không có số đếm vì một SKU nằm ở nhiều ô |
| Kênh: `ReadModelBeforeChannelReport` (`D-761` (1)(2)) | Bật khi khoảng đọc có ngày D thuộc kỳ `DaChot` K mà cả tenant không có ô kênh ở D, **và** (a) cả kỳ K không có ô nào, hoặc (b) D có ô `RptAggDailySales` nguồn `DonHang`. Ngày nghỉ bán không bật. Ngày có ô phải đọc trên **trọn** các kỳ chốt giao khoảng đọc (`ChannelPerformanceReportAppService.cs:283-301`, `GopOKenh.cs:99-112`). Vế (b) bắt kỳ chốt lúc công tắc tắt (§10). Giới hạn đã nhận: kỳ chốt không có đơn nào vẫn bật; ngày chỉ có đơn tạo, huỷ hoặc hoàn mà thiếu ô, trong kỳ đã có ô khác, thì không bật. Màn tồn kho giữ luật theo ngày |
| Độ mới của kênh | Lấy từ `RptLaneMarks.LastSuccessAtUtc` của `HieuSuatKenh`, không từ `LastAggregatedAtUtc` của ô (ô không đổi thì không ghi lại, §5.5) |
| `drift`: đầu vào. *Đã code, `52852a41`* | `GetDriftAsync` (`ReportAdminAppService.cs:471-531`), quyền `Reports.DriftInspect`. Bắt buộc có hai ngày, không sau hôm nay (`0002`); tối đa 31 ngày, quá ⇒ `KhoangQuaDai` (`0003`); phép chiếu lạ ⇒ `0001`. Để trống phép chiếu ⇒ cùng danh sách mặc định với đối chiếu (năm phép chiếu). Công tắc §10 **tắt**: chỉ định phép chiếu `REP-003` ⇒ `0013`; để trống ⇒ chỉ so `BanHang`, `TonKho` |
| `drift`: ngày không so được | Chỉ **ba phép chiếu `REP-003`** không so được hôm nay. `BanHang` vẫn so hôm nay. `TonKho` ngược lại: **chỉ** so được hôm nay (`BoSoTonKho.cs:39-42`). Ngày không so được trả ở `NgayKhongSoDuoc`, không tính là khớp |
| `drift`: cách chạy | Từng phép chiếu thử khoá `Aggregate` 2 s, bận ⇒ `Lock:0001`, cả lời gọi lỗi, không trả một phần. Đúng `IBoSoO` của L3, mỗi ngày một UoW `RepeatableRead` không commit (`SoKhongGhiAsync`, `DoiChieuBaoCaoService.cs:195-211`): không dòng lượt, không dòng lệch, không mốc. Tối đa 200 dòng mỗi (phép chiếu, ngày, loại lệch), cắt thì `BiCatTran = true`, `SoDongLech` vẫn là tổng thật |
| Xuất tệp: quyền (`D-766` (1)). *Đã code, `535763d1`* | `POST /inventory-turnover/export` đòi `Reports.Default` + `Reports.InventoryTurnover` + `Reports.Export`; `POST /channel-performance/export` đòi `Reports.Default` + `Reports.ChannelPerformance` + `Reports.Export`. Gắn ở cả app service lẫn controller, thiếu một ⇒ `403`. Thiếu `Reports.GrossMargin` ⇒ vẫn `200`, tệp **không có** cột giá vốn, lãi gộp |
| Xuất tệp: hợp đồng | `Task<IRemoteStreamContent> ExportAsync(ExportInventoryTurnoverInput)` ở `IInventoryTurnoverExportAppService`, `ExportAsync(ExportChannelPerformanceInput)` ở `IChannelPerformanceExportAppService`. Giao diện riêng vì trả tệp; cài ở chính hai app service đọc, khai `[ExposeServices]` vì tên không khớp quy ước ABP. Cùng bộ lọc với bảng trên màn, đọc trong một `DocChungAnhAsync`, không khoá, không lưu tệp. Cột và bố cục: SRS §6.1. Cột kho của tệp tồn kho: ba hàng dưới |
| Hai tệp: câu khi không có dòng (docreview vòng 14 #6). *Đã code, `eb735709`* | `TepTonKho.Dung` và `TepHieuSuatKenh.Dung` nhận thêm cờ `kyCoSo`: kỳ (khoảng) có dòng nào không, **không kể bộ lọc**. Không có dòng mà `kyCoSo = true` ⇒ "Không có dòng nào khớp bộ lọc"; `false` ⇒ "Kỳ này chưa được tổng hợp — xem Vận hành tổng hợp", kể cả khi có bộ lọc. App service chỉ hỏi thêm một câu `AnyAsync` khi bộ lọc ra rỗng, trong cùng `DocChungAnhAsync`. Kỳ tồn kho chưa kết thúc và kỳ bật `ReadModelBeforeChannelReport` giữ câu riêng như trước |
| Tệp tồn kho: cột kho (`D-766` (3)). *Đã code, `eb735709`* | Cột "Kho (mã định danh)" thay bằng hai cột **"Mã kho", "Tên kho"**. Không tra được ⇒ "Mã kho" ghi GUID, "Tên kho" ghi `—`; không để trống, không bỏ dòng, không ném. Dòng bộ lọc ghi `kho = {Code} – {Name}`, không tra được thì ghi GUID. Dòng "Tổng" phải **đủ số ô như tiêu đề**: 12 ô, có giá vốn thì 15, gồm một ô trống ở "Tên kho" và một ô trống ở cuối cho RunId (`TepTonKho.cs:129`, khuôn `TepHieuSuatKenh.cs:160`). Thứ tự dòng giữ nguyên (SKU, rồi id kho) |
| Tệp tồn kho: lúc tra tên kho | Trong cùng `DocChungAnhAsync`. Tập id = kho của các dòng **cộng** `input.WarehouseId`, bỏ trùng, chia lô 1000. Nhánh "kỳ chưa kết thúc" trả về sớm (`InventoryTurnoverReportAppService.cs:283-288`) cũng tra, vì tệp vẫn có dòng bộ lọc. `TepTonKho.Dung` vẫn là hàm thuần: nhận thêm **hai** tham số, bảng tra `IReadOnlyDictionary<Guid, WarehouseNameDto> tenKho` và cờ `bool kyCoSo` (`TepTonKho.cs:16-22`) |
| Danh sách kho (`D-767` (2)). *Đã code, `eb735709`* | `GET /api/v1/reports/inventory-turnover/warehouses`, không tham số. `Task<IReadOnlyList<InventoryReportWarehouseDto>> GetWarehousesAsync()` ở `IInventoryTurnoverReportAppService`; DTO của Reporting, đúng ba trường `Id`, `Code`, `Name`. Trả mảng trần như `/trend`, giữ thứ tự của cổng; không có kho ⇒ `200`, `[]`. Quyền `Reports.Default` ở class + `Reports.InventoryTurnover` ở method, trên **cả** app service lẫn controller; thiếu một ⇒ `403`. Không đòi quyền `Inventory`. Không theo công tắc §10. Bên gọi: F1, F2, F2b |
| Tệp XLSX | Tự ghi bằng `System.IO.Compression.ZipArchive`: một sheet, chuỗi nằm trong ô, không công thức, không định dạng ô. 0 gói mới. Lớp `XlsxDonGian` không biết gì về báo cáo; nội dung ở `TepTonKho`, `TepHieuSuatKenh` (`Reporting.Application/XuatTep/`) |
| Mã lỗi mới | 0 |

**Tuổi tồn** (`D-762`, `D-763`, TẠM CHỐT; lát 9c). Đã code ở `c4ba083f`, câu đọc gộp của `D-763` (bước 2) ở `f4ff996e`. Số đo: §11; trạng thái lát: §9.1. Thêm một method vào `IInventoryTurnoverReportAppService`, quyền `Reports.InventoryTurnover`; 0 cột, 0 migration, 0 hợp đồng liên module. Bên gọi: Web Admin (F2b).

```csharp
Task<InventoryAgingDto> GetAgingAsync(GetInventoryAgingInput input);

// GetInventoryAgingInput   { DateOnly? Ngay, Guid? WarehouseId, string? Sku }           không phân trang, không LoaiKy
// InventoryAgingDto        { TuNgay, DenNgay, PeriodNotEnded, LatestRunStatus (TonKhoNgay), ReadModelBeforeChannelReport,
//                            HasOpenMismatch, InventoryAgingTotalDto? Total }           không kế thừa InventoryReportPageDto<T>
// InventoryAgingTotalDto   { ClosingOnHand, Age0To30Qty, Age31To60Qty, Age61To90Qty, Age91To180Qty, AgeOver180Qty,
//                            UnknownAgeQty }                                            đều decimal
```

Hàm thuần trong `Reporting.Domain` (`TinhTuoiTon.cs:4-63`), bên gọi duy nhất là `InventoryTurnoverReportAppService`:

```csharp
TinhTuoiTon.Moc(DateOnly ngayXem) : MocTuoiTon                       // Tu30, Tu60, Tu90, Tu180 = ngày xem − 30/60/90/180
TinhTuoiTon.Tinh(decimal tonCuoi, NhapTheoTuoi nhap) : TuoiTon       // một (kho, SKU); số âm ⇒ ArgumentOutOfRangeException
TuoiTon.Cong(TuoiTon khac) : TuoiTon                                 // cộng các cặp, sau khi đã chia nhóm
```

Gọi D là ngày xem; `Ngay` trống ⇒ D = hôm qua giờ Việt Nam, không tự lùi về ngày có ảnh.

| Ca | Trả về |
|---|---|
| D ở tương lai | `0002` |
| D là hôm nay | `200`, `PeriodNotEnded = true`, `Total` trống, `TuNgay` = `DenNgay` = D, không tính cờ |
| D đã qua, cả tenant không có ảnh ngày D | `200`, `Total` trống, `TuNgay` = `DenNgay` = D |
| Có ảnh, bộ lọc không khớp dòng nào | `200`, `Total` trống; `TuNgay` vẫn như khi không lọc |
| Có dòng, tồn `0` | Bảy số `0`, dù trong lịch sử có nhập |
| Hàm thuần nhận tồn âm | Ném, không kẹp `0` |

**Biên nhóm** theo tuổi = D − ngày nhập: 0–30, 31–60, 61–90, 91–180, từ 181. Tương ứng `BusinessDate` trong `[D−30, D]`, `[D−60, D−31]`, `[D−90, D−61]`, `[D−180, D−91]`, `≤ D−181`.

**Hai cờ**, xét cả tenant, không theo bộ lọc: `ReadModelBeforeChannelReport` ⇔ D thuộc kỳ `DaChot` mà cả tenant không có ảnh ngày D. `HasOpenMismatch` ⇔ còn dòng lệch mở của `TonKhoNgay` có `FactDate` trong `[TuNgay, D]`; không có ảnh ngày D thì chỉ xét D. Lệch của `VongQuay` không tính. Không có hai cờ phí, nên **không** gọi `GanCoChungAsync` (hàm đó tính cả hai).

**Bước 1: tìm `TuNgay`** (`D-762` (4), `REP-003-Q36`), luôn trên cả tenant. Lịch sử là chuỗi ngày liền nhau có ảnh, lùi từ D; gặp ngày cả tenant không có ảnh thì dừng, `TuNgay` là ngày liền sau. **Kiểm trước:** cả tenant không có ảnh ngày D thì bỏ qua bước 1 và bước 2, `TuNgay` = `DenNgay` = D (`InventoryTurnoverReportAppService.cs:204-213`); không kiểm trước thì D đứng trước ảnh đầu tiên sẽ cho `TuNgay` lớn hơn D.

1. Lấy dòng đầu của UNIQUE `UX_RptInventoryDailySnapshots_TenantId_Ngay_Kho_Sku`: ngày ảnh sớm nhất kèm một cặp (kho, SKU). Viết `OrderBy(TenantId).ThenBy(BusinessDate).ThenBy(WarehouseId).ThenBy(Sku)` rồi lấy một dòng. **Cấm** `Min(BusinessDate)` hay bỏ `TenantId` khỏi `OrderBy`: khi `TenantId` trống (host, tức dữ liệu hôm nay) PostgreSQL quét cả bảng. Đừng chép `ReportInventoryDailyWorker.cs:344-348`: hai câu đó chỉ xếp theo `BusinessDate`, nên đi index khi tenant có giá trị nhưng không đi khi tenant trống.
2. Đọc các ngày ≤ D của riêng cặp đó, đi `IX_RptInventoryDailySnapshots_TenantId_Kho_Sku_Ngay`.
3. Ngày nào cặp đó thiếu thì **hỏi lại cả tenant** (`AnyAsync` theo ngày, `InventoryTurnoverReportAppService.cs:335-342`), từ ngày gần D nhất trở về trước. Tenant cũng không có ⇒ đó là chỗ dừng. Tenant có ⇒ đi tiếp.

   Cần bước này vì cặp có dòng ở mọi ngày ghi **sau** bút toán đầu của nó, nhưng không có ở ngày đã ghi **trước** đó rồi chốt. Ví dụ ảnh bắt đầu 15/12, kỳ 16–31/12 đã chốt, nay có bút toán lùi về 15/12 cho một SKU mới: L1 ghi lại 15/12, bỏ 16–31/12, ghi tiếp từ 01/01 (§5.3). Nếu dùng đúng cặp đó mà không hỏi lại, `TuNgay` thành 01/01 và hàng nhập tháng 12 thành "không rõ tuổi" tới khi mở lại kỳ.

**Bước 2: hai câu đọc** (`D-763` (1), thay cách đọc (b), (c) của `D-762` (6); `TongTuoiTonAsync`, `InventoryTurnoverReportAppService.cs:352-419`), cùng bước 1 và hai cờ trong **một** `DocChungAnhAsync` (`:688-695`). Bộ nhớ giữ nhiều nhất một dòng mỗi cặp; **cấm nạp dòng từng ngày**.

| Câu | Đọc gì | Index |
|---|---|---|
| (a) | Dòng ngày D theo bộ lọc: kho, SKU, `ClosingOnHand` | UNIQUE, theo ngày |
| (b) | **Một** câu `GROUP BY` (kho, SKU), `BusinessDate` trong `[TuNgay, D]`, ra **năm** tổng nhập có điều kiện | Không có `Sku`, kể cả khi lọc kho: quét cả bảng **một** lần. Có `Sku`: lọc theo SKU và các kho lấy từ (a), đi `(TenantId, WarehouseId, Sku, BusinessDate)` |

Năm tổng của (b), mốc lấy từ `TinhTuoiTon.Moc(D)`:

| Nhóm | Điều kiện `BusinessDate` |
|---|---|
| 0–30 | `>= tu30` |
| 31–60 | `>= tu60 && < tu30` |
| 61–90 | `>= tu90 && < tu60` |
| 91–180 | `>= tu180 && < tu90`. Phải có chặn dưới, vì câu này đọc cả phần trước `tu180` |
| Trên 180 | `< tu180` |

- **Bản cũ (`c4ba083f`):** (b) chỉ đọc từ `max(TuNgay, D−180)`; phần trước `D−180` đọc ở câu (c) riêng, theo lô 2000 SKU mỗi kho, chỉ cho cặp còn dư. Số trả ra đúng, nhưng chậm.
- **Không cần lọc cặp còn dư:** cặp đã đủ ở bốn nhóm đầu thì nhóm thứ năm tự ra `0`, vì hàm lấy số nhỏ hơn giữa phần còn lại và tổng nhập.
- **Cấm đọc lại theo lô.** Số câu đọc không được phụ thuộc số cặp (ca (xi), §9.1).
- **(b) bỏ dòng không có nhập:** giữ `ReceiptQty > 0 || TransferInQty > 0 || ReturnQty > 0`. Dòng bỏ đi chỉ cộng `0`, kết quả không đổi; cặp không có trong kết quả là tổng nhập `0`.
- **Chia nhóm theo từng cặp rồi mới cộng**, cấm cộng trước chia sau. Lượng của một nhóm = `min(phần còn lại, tổng nhập của nhóm)`, lấy nhóm gần trước. Trùng với trừ từng ngày vì ba cột nhập cộng theo độ lớn nên không âm (`TinhTonNgay.cs:105-129`).
- **Không đặt trần số ngày lịch sử:** cắt ở trần là đổi công thức. Vì vậy thời gian của (b) tăng theo độ dài lịch sử.

**Vì sao gộp** (testplan [§31.3](../../tests/REP-003-testplan.md)): bảng chỉ có tenant trống thì mỗi lô của (c) quét cả bảng, khoảng 1,06 giây; 25 lô mất 26,4–28,6 giây. Câu (b) cũ cũng đã quét cả bảng một lần, mất 1,7–1,9 giây. Gộp lại còn một lần quét; số đo cả request ở §11.

**`EXPLAIN (ANALYZE, BUFFERS)` câu (b) do EF sinh** (testplan [§32.3](../../tests/REP-003-testplan.md); 50.000 cặp × 365 ngày):

| Ca | Kế hoạch | Thời gian câu | Đĩa tạm |
|---|---|---|---|
| Không lọc, chỉ tenant trống | `Parallel Seq Scan` (2 worker), gộp từng phần rồi sắp xếp | 7,7 s; `jit` cộng dồn ba tiến trình 6,4 s | 288 MB |
| Không lọc, hai tenant | Như trên | 4,0 s; `jit` 2,2 s | Như trên |
| Lọc một kho | `Parallel Seq Scan` cả bảng | 2,0–2,9 s | Có, ít hơn |
| Lọc một SKU | `Bitmap Heap Scan` trên index kho/SKU/ngày | 3,6 ms | Không |

**Thử trước khi code bằng `EXPLAIN (ANALYZE)`**, chỉ còn để tham khảo (ba hàng cuối nói về câu (b), (c) cũ), trên bảng tạm trong `BEGIN … ROLLBACK` của PostgreSQL 17 máy dev (01/01/2027): 3 triệu dòng, 4 kho × 2500 SKU × 300 ngày, `TenantId` trống, hai index như bảng thật. Số này chỉ để chọn cách viết câu, **không** phải số đo của lát: SQL viết tay chứ chưa phải EF sinh, bảng tạm không quét song song, cỡ nhỏ hơn.

| Câu | Kết quả |
|---|---|
| Ngày sớm nhất: `min()` / `ORDER BY` có `TenantId` | 647 ms, quét cả bảng / 0,1 ms |
| Các ngày của một cặp; hỏi cả tenant một ngày | 0,3 ms; 0,1 ms |
| (a) không lọc / có SKU | 49 ms / 0,8 ms |
| (b) không lọc, 1,81 triệu dòng trong khoảng: cộng mọi dòng / bỏ dòng không nhập (còn 5 %) | 2,3–2,4 s, tràn đĩa / 0,94 s |
| (b) có SKU, hai kho | 0,6 ms |
| (c) một lô 2000 SKU: chỉ lọc SKU (4 kho, 8000 cặp) / lọc cả kho (2000 cặp) | 2,58 s / 0,20 s |

Bản thử không báo trước được việc mỗi lô (c) quét cả bảng ở cỡ thật. Số đo thật, cách đo lại và ngưỡng: §11.

**Lùi:** riêng câu gộp thì lùi phần `InventoryTurnoverReportAppService.cs` của `f4ff996e`, quay về vòng lô (chậm lại như lần đo đầu ở §11; ca (xi) sẽ đỏ). Commit đó còn sửa hai tệp trạng thái phiên, không được lùi theo: chạy `git revert --no-commit f4ff996e`, rồi `git restore --source=HEAD --staged --worktree agents/state/phien-gd3-3.json docs/agents/bang-phien-gd3-3.md`, rồi mới commit. Cả tính năng thì bỏ `GetAgingAsync`, route, ba DTO, `TinhTuoiTon.cs`. Không có dữ liệu phải dọn.

---

## 7. Schema & migration

Một chủ migration: `be`. EF sinh, expand-only, `pg_dump` DB dev trước khi áp, áp bằng `DbMigrator`. Migration mới nhất hiện tại: `20261227025615_Wp32_BaoCao_LaiGop`.

### 7.1 Migration 1 — `Wp33_LuotChay_AttemptNo` (lát 1)

Bảng `RepRunLogs` (chủ `Reporting`): thêm `AttemptNo integer NOT NULL DEFAULT 0`. **Lùi:** code cũ không biết cột, DB tự điền `0`; để nguyên cột.

### 7.2 Migration 2 — `Wp33_BaoCao_TonKho_Kenh` (lát 2)

| Bảng (chủ) | Thay đổi |
|---|---|
| `RptInventoryDailySnapshots`, `RptInventoryTurnover`, `RptChannelDailyPerformance` (Reporting) | Bảng mới, cột và CHECK theo SRS §5.2, khác hai điểm dưới |
| `RptLaneMarks` (Reporting) | Bảng mới: `Id`, `TenantId uuid NULL`, `Projection smallint`, `ReadThroughUtc timestamptz NULL`, `LastSuccessAtUtc timestamptz NULL`, `CreationTime`; UNIQUE `(TenantId, Projection)` `NULLS NOT DISTINCT`; CHECK `Projection IN (2, 3, 4)` |
| `RepRunLogs`, `RepConsistencyChecks` (Reporting) | Nới CHECK `Projection IN (0, 1, 2, 3, 4)`; `MismatchKind IN (0, …, 6)` |
| `InvStockLedger` (Inventory) | Index `IX_InvStockLedger_TenantId_CreationTime (TenantId, CreationTime)`; `IX_InvStockLedger_TenantId_OccurredAt (TenantId, OccurredAtUtc)` |
| `OrdOrders` (Sales) | Index `IX_OrdOrders_TenantId_CreationTime (TenantId, CreationTime)` |
| `OrdStatusHistory` (Sales) | Index `IX_OrdStatusHistory_TenantId_CreationTime (TenantId, CreationTime)` |

Hai điểm khác SRS:

1. **`TenantId` phải `NULL` được.** SRS §5.2 ghi `NOT NULL`. HTTP và dữ liệu hôm nay chạy ở host (`TenantId` trống, `REP-002-arch` §5.7), nên `NOT NULL` làm hỏng lượt đầu tiên; ca `TC20` (`RepBatBienTests.cs:352`) cũng bắt mọi bảng đọc có `TenantId` trống được. **Cả ba** UNIQUE khoá nghiệp vụ đều `NULLS NOT DISTINCT`, không riêng bảng kênh.
2. Bỏ index `(TenantId, BusinessDate)` của bảng ngày: UNIQUE đã bắt đầu bằng hai cột đó. Bảng này nhận khoảng 50.000 dòng mỗi ngày nên index thừa đáng kể.

- `D-723` **không** đổi DDL của `RptInventoryTurnover`. UNIQUE `(TenantId, PeriodStart, PeriodEnd, WarehouseId, Sku)` giữ nguyên: ba kỳ cùng `PeriodEnd` chỉ khác nhau ở `PeriodStart`, bỏ cột đó là vỡ khoá. `DELETE` theo `PeriodEnd` đi index `(TenantId, PeriodEnd, MovementClass)` đã có trong SRS.
- UNIQUE khai bằng `HasAnnotation("Npgsql:NullsDistinct", false)` để EF tự sinh (khuôn `SalesDbContextModelCreatingExtensions.cs:324-331`).
- Cột `bool` mới `NOT NULL`, không `DEFAULT`: bảng mới. Tiền `numeric(18,4)`, số lượng `numeric(18,3)`.
- Khai bốn `DbSet`; thêm bốn entity vào ca `TC20`; thêm CHECK mới vào `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt`; thêm bốn tên index vào ca ghim của Inventory, Sales nếu có.
- `D-728`, `D-729` **không** đổi migration. Không thêm index cho `OrdReturnHistory`: câu tìm phiếu ứng viên (§6.3) quét cả bảng, nhưng mỗi phiếu trả chỉ vài dòng. Cổng ghi log thời gian; bảng vượt 1 triệu dòng thì thêm index `(TenantId, CreationTime)` và `(TenantId, OccurredAtUtc)`. Phần tìm theo `OrdRefunds` đi index `IX_OrdRefunds_TenantId_Status_OccurredAtUtc` sẵn có.
- Bốn index trên bảng của Inventory và Sales là index thường, khoá ghi bảng suốt lúc tạo. Đo số dòng trước; `InvStockLedger` hoặc `OrdOrders` trên 1 triệu dòng thì `be` dùng `IsCreatedConcurrently()` cho riêng index đó.

**Lùi:** không chạy `Down` sau khi đã có dữ liệu: thu hẹp CHECK sẽ vỡ vì đã có dòng mang giá trị mới, và `DROP` bảng có dữ liệu là việc của người. Lùi bằng công tắc §10; bảng và index để nguyên. Chưa merge thì `migrations remove`.

### 7.3 Triển khai

1. `DbMigrator` bản mới (schema + bốn quyền cho role `admin`), lúc ít giao dịch.
2. Triển khai **mọi** phiên bản Host. Trước khi bản cuối cùng lên, không gọi `POST /rebuild` với `projection` 2, 3, 4: worker bản cũ coi mọi giá trị khác `TonKho` là `BanHang` (`ReportRebuildWorker.cs:137-139`) và sẽ rebuild nhầm doanh thu.
3. Rebuild cho **mọi khoảng còn mở**, theo thứ tự: `BanHang` (nếu cần) → `TonKhoNgay` → `HieuSuatKenh` → `VongQuay`. Hai phép chiếu tồn kho và vòng quay chỉ tới **hôm qua** (R5). Chưa xong ba phép chiếu sau thì kỳ đó không chốt được (`0014`).
4. Trước mỗi lần chốt kỳ: đủ các bước của `REP-002-arch` §7.4, rồi xét bảng dưới. Không khoảng rebuild nào được chứa ngày `DaChot` (`0011`).

| Đã xảy ra với kỳ còn mở, sau lần tính cuối | Rebuild lần lượt |
|---|---|
| **Duyệt giá vốn lần đầu:** dòng bán trong kỳ đang thiếu giá vốn (`D-728` (3)) | `BanHang` (cả kỳ) → `TonKhoNgay` (từ **ngày trước đầu kỳ** nếu ngày đó còn mở, tới cuối kỳ, không quá hôm qua) → `HieuSuatKenh` (cả kỳ) → `VongQuay` (cả kỳ, để có mọi tuần, tháng, quý kết thúc trong đó) |
| **Đổi giá vốn đã duyệt:** dòng bán trong kỳ đã chụp giá cũ (`D-717` (1)) | `TonKhoNgay` → `VongQuay`, cùng khoảng như hàng trên. Rebuild `BanHang` không đổi được giá đã chụp |
| Có bút toán kho lùi ngày sau 05:00 hôm đó, hoặc đêm sau ngày cuối kỳ job không chạy | `TonKhoNgay` → `VongQuay` |
| Phí ship hoặc phí sàn của đơn về muộn (không làn nào nhặt loại đổi này) | `BanHang` → `HieuSuatKenh` |

   **Quên bước nào thì sao.** Quên `TonKhoNgay`, `HieuSuatKenh` hoặc `VongQuay` thì chốt kỳ ném `0014`, không mất số. Quên `BanHang` sau khi duyệt giá vốn lần đầu thì **vẫn chốt được**, và giá vốn hàng bán, lãi gộp, vòng quay của các dòng đó để trống trong kỳ đã chốt: không bộ so nào kiểm giá vốn của dòng bán (`D-728` (6)). Vì vậy trước khi chốt, sau khi rebuild `BanHang`, đọc `costMissingCount` ở `GET /api/v1/reports/data-quality` với `tuNgay`, `denNgay` của kỳ. Lớn hơn 0 thì kế toán duyệt nốt rồi làm lại, hoặc chốt khi còn thiếu và ghi số dòng thiếu vào lý do chốt kỳ (`D-717` (1)).

   **Đổi giá vốn đã duyệt thì giá vốn hàng bán và lãi gộp không đổi.** Rebuild `BanHang` chỉ điền dòng đang thiếu; dòng đã chụp giữ giá cũ (`TongHopBaoCaoService.cs:547-563`, TC-84 của `REP-002`). Ví dụ đổi 100 thành 120: sau khi rebuild, giá trị tồn tính theo 120, giá vốn hàng bán vẫn theo 100, nên vòng quay và số ngày tồn kho chia hai số khác giá. `costMissingCount` không tăng và chốt kỳ không chặn, nên kế toán phải biết điều này trước khi đổi giá. Kỳ có cả hai trường hợp thì chạy chuỗi của hàng "lần đầu".

   Duyệt hoặc đổi giá vốn **sau** khi đã chốt: số của kỳ không đổi; đối chiếu có so lại ngày đó thì có dòng lệch mở, không chặn kỳ sau; mở lại kỳ là việc kế toán quyết.

   **Trường hợp hở: kỳ chốt chưa từng được so `TonKhoNgay`**, vì chốt trước `WP-33` hoặc chốt lúc công tắc tắt. Kỳ đó có thể không có dòng tồn ngày nào. Khi có bút toán lùi thật vào kỳ, hoặc ngày của kỳ còn trong `LookbackNgay` ngày gần nhất, L3 báo lệch **cả ngày** được so, không riêng SKU bị chạm: tối đa 200 dòng mới mỗi loại mỗi ngày trong một lượt (§5.6). Các dòng này không chặn chốt kỳ sau. Muốn hết thì mở lại kỳ, rebuild, chốt lại.
5. Trước release: `tools/data-migration/backfill-inventory.ps1` chế độ mặc định (chỉ đọc) phải 0 lệch (`D-721` (5)); đo NFR-013 bằng tay theo §11.

Backfill SQL: không có. Contract: không có.

---

## 8. Phân quyền & cấu hình

- Bốn quyền con của `Reports.Default`: `InventoryTurnover`, `ChannelPerformance` (đã khai, lát 9a), `DriftInspect`, `Export` (đã khai, lát 10); ở `eCommerceConsts` và `eCommercePermissionDefinitionProvider.cs:224-227`, cấp cho role `admin` tenant qua `DbMigrator`. Số giá vốn dùng lại `Reports.GrossMargin`. `Export` không đủ một mình: phải kèm quyền xem của đúng báo cáo đó (`D-766` (1), §6.4).
- Setting mới trong `ReportingSettingDefinitionProvider`, dấu ngăn là `.` như as-built, mọi giá trị đọc qua hàm có mặc định:

| Setting | Mặc định | Phạm vi | Sai giá trị |
|---|---|---|---|
| `Reporting.MovementClassThresholds` | `30,90,180` | tenant | Ba số nguyên dương tăng dần, sai ⇒ mặc định + `Warning` |
| `Reporting.DetailRetentionMonths` | `0`: job không làm gì. Lớn hơn `0`: job **chỉ đếm** (`D-765`) | tenant | Âm hoặc không đọc được ⇒ **ném** (`D-182`) |
| `Reporting.KenhTrongNgay` | `true` | tenant | Mặc định |

- **Job dọn chi tiết ngày** (`D-765`, TẠM CHỐT; `DonChiTietNgayService`, `ReportDetailRetentionWorker`): đếm dòng có `BusinessDate` nhỏ hơn mốc ở `RptInventoryDailySnapshots`, `RptChannelDailyPerformance`, ghi log và metric `reason=retention_dry_run` (§11). **Không có đường xoá, không cấu hình nào bật được**; không có khoá `Reporting:DonChiTietChiDem`. Chạy trong khung đêm, mỗi tenant một lần mỗi tháng, công tắc §10 tắt thì nghỉ. Muốn xoá thật: một việc riêng, đủ điều kiện ở `D-765` (5).

- `Reporting:PhuongPhapGiaVon` (SRS §9) thuộc Pricing; Reporting không đọc.

---

## 9. Lát thi công

Mỗi lát dừng ở điểm xanh: build, `test/eCommerce.Tests`, cổng nhẹ. Lát có migration chạy thêm toàn bộ `test/eCommerce.IntegrationTests`. Lát đổi DTO chạy `pnpm gen:api` và `tools/kiem-openapi-drift.ps1`. Cỡ là ước lượng code + test, trừ migration và tệp OpenAPI; `WP-32` vượt ước lượng 1,4–3 lần nên lát nào quá 600 thì cắt tiếp theo dấu "/" trong cột nội dung.

### 9.1 `W33-2` — BE

| Lát | Nội dung | Test bắt buộc | ~Dòng | Chặn bởi |
|---|---|---|---|---|
| **1a** Khung lượt chạy | `KhungLuotChay`, `IBoGhiO` cho `BanHang`/`TonKho`, `IKhoaBaoCao`; hành vi không đổi | Mọi ca rebuild as-built xanh, không sửa khẳng định | 450 | — |
| **1b** Lượt chết + chủ cũ (`D-719`) | Migration 1, §4.1–§4.3 | TC-48 đủ tám vế, vế (vii) thêm bản **có `resume` xen giữa**; TC-07 (b)(c); `resume` khi có lượt khác ⇒ `409 Lock:0001`; **hai `POST /rebuild` đồng thời** (rào sau câu đọc) ⇒ một lượt mới, bên kia `AlreadyRequested = true`, không `403`/`500`; L2 mà 3205 đang bận ⇒ bỏ nhịp, không `23505`. Đối chứng âm: bỏ `AttemptNo` ⇒ bản có `resume` đỏ; bỏ khoá 3205 ⇒ ca xen giữa lúc kiểm và lúc ghi đỏ | 550 | 1a |
| **2** Schema + phép chiếu | Migration 2, bốn entity, enum, R1–R7 (chưa thêm vào danh sách R4), R9; công tắc §10 | TC-46 (iv)(v), TC-39 (ii)(iii), tên index đích danh, TC-20, TC-44 phần quét | 550 | 1b |
| **3** Cổng Inventory | `StockMovementEffect`, `IStockLedgerReportReader` | `D-721` ⑥ (i)(iii) (TC-51, TC-52 (iii)); resolve từ Host; hai câu SQL đi đúng index (`EXPLAIN`) | 400 | — |
| **4a** Tính tồn ngày | `TinhTonNgay`, `TapNgayTonKho`, bộ ghi, rebuild; worker kết thúc lượt `Queued` khi công tắc tắt (`D-738`, §10), thiếu thì lát không đóng | **`D-738` ⑥**: bốn ca và đối chứng âm dưới bảng; TC-46 (i) (rebuild `TonKhoNgay` thay ô ngày D, `RptFactSalesLines`/`RptAggDailySales` không đổi); TC-04, 05, 09, 13 (phần tồn), 27, 37; `D-721` ⑥ (ii)(v) (TC-52); quét số dư đúng **một** lần cho lượt ba ngày; có bút toán lùi chen giữa ⇒ quét lại; tập ngày có kỳ chốt ở giữa ⇒ ngày mở sau khoảng trống có `OpeningQty` đúng sổ cái; `D-722` ⑥ phần `OpeningQty` (TC-53) | 600 | 2, 3 |
| **4b** Làn L1 | Mốc `RptLaneMarks` và gauge (§5.2), `ReportInventoryDailyWorker` (§5.3), khung chèn dòng của làn trong pha 1 (§4.4); **0 migration**. `lock_skipped_total{module=reporting}` ở ba chỗ: pha 1 hết hạn khoá 3205 (`D-737`), nhánh `D-738` hết hạn khoá 3205 (`REP-003-AQ7`, §10), khoá Redis `report:rebuild` bận (§3.2). `lock_timeout_total` khi pha 2 hết hạn khoá (§3.2). Sửa log lỗi pha 2 đang in mốc ngày ở chỗ "Done/Total" (`KhungLuotChay.cs:129-131`) | **`D-737` ⑥**: pha 1 gặp khoá bận ⇒ metric bằng `1`, dòng không còn `Queued` ⇒ `0`; **cùng hai vế cho nhánh `D-738`**; khoá `report:rebuild` bận ⇒ `1`, dòng vẫn `Queued`. Đối chứng âm: bỏ lời gọi ⇒ vế đầu đỏ; đếm cả hai nhánh ⇒ vế sau đỏ. `D-721` ⑥ (iv); TC-58 (i) phần bút toán kho (Host nghỉ 5 ngày); TC-06; TC-22 (ii) phần L1; TC-48 (v)(vi) trên làn thật. Khung giờ: 00:59 không chạy, 01:00 chạy, 04:59 chạy, 05:00 không. **`D-740` ⑥ (i)–(iv)** (TC-60) và ba đối chứng âm của dòng đó; ca (iv) kiểm thêm: lượt xong 00:30 ngày D+1 có đúng một `Warning` quá giờ (đối chứng âm: so giờ trong ngày ⇒ đỏ). Tenant đầu xong 01:30 ngày D+1 ⇒ tenant sau không chạy trong nhịp đó, có `Warning` gộp. Xong đêm nay rồi ⇒ nhịp sau 0 dòng `RepRunLog`; tập rỗng ⇒ 0 dòng, hai mốc vẫn tiến; lượt `MotPhan` ⇒ hai mốc đứng yên; pha 1 lỗi sau khi chèn ⇒ 0 dòng `Queued` còn lại. **Thêm ở v0.8:** năm ca dưới bảng | 600 | 4a |
| **5a** Lõi đối chiếu, bộ so tồn | Tách `DoiChieuBaoCaoService`; bộ so `TonKhoNgay` (kể cả giá trị, `GiaVonTheoKhoang`); R4, R10; trần 200; `DurationMs` tách phần; đối chiếu chỉ định phép chiếu `REP-003` khi công tắc tắt ⇒ `0013` (`D-741`, §10). **0 migration** | TC-08 đủ (projection `TonKhoNgay`), TC-46 (ii)(iii), 100 % ca đối chiếu của `WP-32` xanh; ngày lệch 500 SKU, mỗi SKU một dòng cùng loại, đối chiếu ba lần ⇒ **200, 400, 500** dòng mở, không dòng nào bị đóng (TC-08 (xii)); **`D-741` ⑥ (i)–(iii)** và ba đối chứng âm của dòng đó (TC-46 (viii)); `D-722` ⑥ (TC-53) phần dòng lệch ở kỳ chốt, gọi đối chiếu bằng tay, và chốt tháng kế thành công; **`D-728` ⑥ (i)–(iv)**, ở (i) phần `VongQuay` chạy lại ở lát 8; chốt kỳ 31 ngày tra mỗi SKU đúng **một** lần. Đối chứng âm: bỏ so giá trị ⇒ `D-728` ⑥ (i)(iii) đỏ; coi trống là lệch ⇒ (ii) đỏ | 700 cho cả 5a và 5b | 4b |
| **5b** Đối chiếu đêm, số đo. ***Đóng** cùng 5c, 31/12/2026. Lần đo đầu không đạt NFR-013, NFR-002; phần sửa ở 5c* | L3 (§5.6) nối vào worker của L1; đo NFR-013, NFR-002. **0 migration** | L3 lỗi ⇒ thử lại tối đa 3 lượt; lượt đối chiếu tay không làm L3 bỏ đêm (TC-58 (v)); L3 tự so ngày cuối của kỳ chốt bị bút toán lùi chạm (TC-53 phần L3); mốc làn bắt đầu ngày D, xong 00:30 ngày D+1, rồi L1 đêm D+1 lỗi ⇒ trước 04:30 L3 không so, từ 04:30 có so (§5.6; đối chứng âm: xét bằng `LastSuccessAtUtc` ⇒ đỏ); **số đo NFR-013** (§11) và đo lại NFR-002 (§10 K9) | gộp ở 5a | 5a |
| **5c** Sửa hiệu năng (`D-743`…`D-746`). ***Đóng** 31/12/2026 theo `D-745` (4): bốn việc của `D-746` (5) đã xong. NC-134…NC-147 đỏ rồi xanh 14/14 (testplan §19.7); `arch`, `ba` đã sửa tài liệu; trên `b2fda59b` build 0 error, unit 6840/6840, integration 1351/1351, kiểm link PASS. NFR-013: đạt trên máy dev khi máy rảnh, mới có tải của `TonKhoNgay`; máy bận thì không đạt (K5). Còn nợ đo, chặn release* | Đo tách phần ([testplan](../../tests/REP-003-testplan.md) §13), cổng chèn lô (§5.3), rồi chốt kỳ bậc A, B1, B2 (§5.6); việc cấm và điều kiện đóng dưới bảng. **0 migration, 0 đổi hợp đồng liên module** | **`D-744` ⑥**: các ca và đối chứng âm dưới bảng; mọi ca đối chiếu, ghi ô đang có vẫn xanh; đo lại NFR-013, NFR-002 (§11) | 600 nếu tới B2 | 5b |
| **6** Cổng Sales, ChannelHub, thuế. ***Xong** 31/12/2026 (`fe99330f`, ca `2ec9f50f`): unit 6887/6887; integration chạy hai lớp `SalesOrderReturnHostTests`, `HopDongHostTests` 140/140, cả bộ chưa chạy ở lát này; NC-148…NC-189 đỏ rồi xanh (testplan §21)* | §6.3 | Ánh xạ huỷ/hoàn đủ hàng; dòng thứ hai mang giờ sớm hơn không đổi "dòng đầu"; `GhepKetQuaHoan`: từ chối, một phần, hoàn nốt ở ba ngày (`D-729` ⑥ (iv)); xoá dòng lịch sử ⇒ hai mốc trống, tìm thấy từ ngày gửi lệnh; resolve từ Host | 550 | — |
| **7a** Tính ô kênh. ***Xong** 31/12/2026 (`9c147b8c`; sửa cổng ở commit riêng ngay trước, `27783451`): unit 6951/6951; integration chạy các lớp liên quan, 353 ca, cả bộ chưa chạy ở lát này; NC-190…NC-231 đỏ rồi xanh 42/42 (testplan §22); 0 migration* | **Đầu lát, commit riêng: sửa cổng `GetRefundsAsync` theo `D-748`, `D-749`, `D-750`, một lần đổi DTO** (§6.3; `IOrderReportReader.cs`, `GhepKetQuaHoan.cs`, `OrderReportReader.cs`), xong mới viết bên gọi. Rồi `NgayDemSuKien`, LG1/LG2, lớp đọc tiền hoàn mở UoW `RepeatableRead` (§5.5), bộ ghi, rebuild; R5 cho `HieuSuatKenh` (`D-739`, §5.1) | **`D-748` ⑥ (i)–(iii), `D-749` ⑥ (i)–(iii), `D-750` ⑥ (i)–(iii)** và đối chứng âm của ba dòng đó: đủ ba `lyDo`; đơn không có shop ⇒ không ném; khôi phục dữ liệu ⇒ ô ghi đúng tiền, đúng shop. **UoW `RepeatableRead`** (PostgreSQL thật): kết quả cổng commit xen giữa câu đọc lần hoàn và câu đọc lịch sử ⇒ ô ghi được, 0 `0005`; đối chứng âm: bỏ mức cô lập ⇒ đỏ. Quét mã: đúng một tệp của Reporting gọi `GetRefundsAsync`. **`D-747` ⑥** phần lát 7a: một SKU đã phân loại và một SKU chỉ có ĐVT, `VatPercent = 8` ⇒ `UnclassifiedTaxSkuCount = 1`; cùng SKU ở hai đơn đếm một. **`D-739` ⑥**: `ToDate` = hôm nay + 1 ⇒ `0002`, 0 dòng lượt; hôm nay vẫn chạy được (đã có ca `REP003_R5_HieuSuatKenh_va_BanHang_rebuild_duoc_hom_nay`). Đối chứng âm: bỏ lời gọi ⇒ ca mới đỏ; đổi `>` thành `≥` ⇒ ca hôm nay đỏ. TC-15, 16, 17, 18, 31, 32, 33, 38, 43, 49; TC-41 (i)(ii); `D-720` ⑥ (iii) (TC-50); `D-726` ⑥ bảng ca `CodAmount` × trạng thái đối soát (TC-57); `NgayDemSuKien` đủ năm hàng của bảng §5.5; ô của ngày đã chốt tính lại vẫn đếm sự kiện `ThuocAnhChot` | 600 | 2, 6 |
| **7b** Làn L2 + bộ so kênh. ***Xong** 31/12/2026: nửa đầu `de9c8e96`, `c62a3899`, `48c1b215`; nửa sau `947822d4`, `a274db8e`. Unit 7066/7066; NC-232…NC-296 và NC-253b đỏ rồi xanh (testplan §23, §24); 0 migration. **Còn nợ ca test** (testplan §24.5): TC-58 (iii), TC-50 (i), TC-47, TC-42 (iii)(iv)(vi), TC-41 (iii)(iv) phần kênh; SRS §14.3 đòi các ca này xanh trên PostgreSQL thật, nên phải trả trước khi đóng `W33-2`* | §5.5 tập ngày (`Ghi`, `ChiSo`), bỏ ngày giống hệt, công tắc / bộ so, R4 thêm `HieuSuatKenh`. Lượt L3 đêm của `HieuSuatKenh` gọi `IOrderReportReader.CountEndedWithoutHistoryAsync`: một `Warning` gộp và metric `reason=missing_history` (`D-751`, §5.6) | **`D-751` ⑥ (i)–(v)** (TC-16 phần đơn thiếu lịch sử): (i) đơn tạo 10 ngày trước, đang huỷ/hoàn, thiếu lịch sử, đêm trước L3 đã thành công ⇒ chạy L3: đúng một `Warning`, `missing_history` = 1, ô không đếm đơn đó, 0 dòng `RepConsistencyChecks` thêm; (ii) nhịp L3 sau trong cùng đêm và nhịp L2 ⇒ không tăng; (iii) lượt đầu lỗi, lượt sau thành công ⇒ tổng vẫn 1; (iv) mọi đơn đủ lịch sử ⇒ không log, không metric; (v) `eCommerceMetricNames.All` không đổi số phần tử. Đối chứng âm: bỏ lời gọi ⇒ (i) đỏ; dùng cửa sổ 3 ngày ⇒ (i) đỏ. TC-30, 41 (iii)(iv), 42, 45, 47; `D-720` ⑥ (i)(ii) (TC-50); TC-58 (i) phần đơn huỷ, TC-58 (ii)–(iv); đơn đối soát COD sau 10 ngày ⇒ cờ của ô cũ về `false`; đơn `Matched` **sau** khi chốt kỳ ⇒ 0 dòng lệch (TC-57); **`D-747` ⑥** phần lát 7b: phân loại thuế một SKU **sau** khi tính ô ⇒ đối chiếu 0 dòng lệch, chốt kỳ được; **`D-749` ⑥ (iv), `D-750` ⑥ (iv)**: kỳ có khoản hoàn không đọc được phiếu hoặc đơn ⇒ `0005`, 0 kỳ `DaChot`; tắt công tắc ⇒ chốt được; bật lại ⇒ làn vẫn ném tới khi khôi phục dữ liệu; **`D-729` ⑥ (i)–(v)** (TC-16); **bốn ca kỳ chốt mới** dưới bảng; dữ liệu không đổi ⇒ 0 dòng `RepRunLog`, `RptLaneMarks` vẫn tiến. **Tính thử gặp lỗi (§5.5):** ba ngày phải ghi, ngày giữa có đơn không đọc được ⇒ ngày đầu được ghi, hai ngày sau không, một dòng `MotPhan` mã `0005`, metric `error` = 1, mốc đứng; tính thử ném lỗi không phải `BusinessException` ⇒ 0 ngày ghi, một dòng `Failed` ngày hôm nay. Đối chứng âm: bỏ `catch` ⇒ ca đầu đỏ; bắt mọi `Exception` ⇒ ca sau đỏ | 700, cắt ở dấu "/" | 5c **đạt**, 7a |
| **8** Vòng quay. *Code, ca unit và PostgreSQL (gồm ca pool đầy `D-746` ⑥) **xong** 31/12/2026 (`617aaae6`, `4565204e`, `75b136da`); NC-297…NC-353 đỏ rồi xanh 57/57 (testplan §25); 0 migration. **Đóng** 31/12/2026: code và test xong; NFR-013 đo **không đạt**, 163,9–192,5 s (testplan §26), phần còn lại ở `8b`, `8c`, là **nợ chặn phát hành** (`D-754` (1))* | `KyVongQuay`, `TinhVongQuay`, `LanVongQuay` (§5.3, §5.4), bộ ghi (chèn bằng `ChenLo` của lát 5c, §5.3: ba kỳ một UoW), bộ so, R4 thêm `VongQuay` | TC-13 (phần vòng quay), 25, 28; **`D-752` ⑥ (i)–(iv)**, **`D-753` ⑥ (i)–(vi)** (PostgreSQL thật; (i) chạy cả hai ca) và ba đối chứng âm của mỗi dòng; rebuild `TonKhoNgay` tháng trước rồi chốt tháng đó ⇒ đêm sau tuần vắt qua hai tháng được tính lại; `D-723` ⑥ (i)–(iv) (TC-54); `D-724` ⑥ (TC-55: kho A bán 3, online 5 trống kho ⇒ cả hai dòng kho `CostMissing`); `D-728` ⑥ (i) đủ chuỗi rebuild; tháng và quý cùng `PeriodEnd` cùng lệch ⇒ hai dòng lệch. Đối chứng âm: xoá theo `PeriodStart` ⇒ `D-723` ⑥ (i) đỏ. **Đo lại NFR-013** đủ ba phép chiếu, có và không có B2 xen kẽ (§11). **Ca pool đầy** (`D-746` ⑥; PostgreSQL thật, `Maximum Pool Size = 3`): chốt ba ngày khi pool đầy ⇒ lỗi ra ngoài, kỳ không `DaChot`; nhả tải, gọi lại ⇒ chốt được | 550 | 4b, 5c **đạt** |
| **8b** Đối chiếu, chốt kỳ đọc không theo dõi entity (`D-754`). ***Đóng** 01/01/2027 (`94e7133d`, `191b4d95`): unit 7183/7183; cả bộ integration 1396/1396 ([handover N335](../../nhanh/handover-n335.md) §1); NC-354…NC-359 đỏ rồi xanh (testplan §27). Đo xong (testplan §28): NFR-013 **không đạt**, 80,5 s có dữ liệu bán, 34,2 s không có; câu dấu vân 1,39 s, đạt ⇒ số đo không cho bỏ `8c`* | §5.7.3: nguồn và fact của bộ so `BanHang`, thêm `BoSoBanHang.cs:35`, `BoSoHieuSuatKenh.cs:48`, `TinhHashKyAsync`. **0 migration, 0 đổi hợp đồng** | **`D-754` ⑥ (i)–(iv)** và ba đối chứng âm; đo NFR-013 trên hai bộ dữ liệu và `EXPLAIN` câu dấu vân, cùng một lần gieo | 200 | — |
| **8c** So trước khoá, xác nhận dưới khoá (`D-755`). *Làm sau lát 10; chỉ bỏ khi người nới ngưỡng (`D-756`), vì số đo của 8b không đạt* | §5.7.4. Dưới khoá không so lại, có gì đổi ⇒ `409`; bỏ B1 quét trước và B2. Tệp chạm: khối "Lát 8c" ở dưới. **0 migration, 0 đổi hợp đồng liên module, 0 mã lỗi mới, 0 đổi API** | **`D-755` ⑥ (i)–(viii)** và sáu đối chứng âm; **`D-768`**: ca cũ được đổi (bảng ở §5.7.4), số ca không giảm, đối chứng âm ⑥ (iii); **`D-769`** ⑥ (i)–(iv) và năm đối chứng âm; bốn ca **(C)–(F)** kèm đối chứng âm ở §5.7.4 (docreview vòng 15 #1–#3); đo lại NFR-013 | Khoảng 450 dòng thêm, 180 dòng bỏ, chưa tính test; hai commit | 10 **đạt**; điều kiện (2) ở §5.7.4 (người, `D-756`), hai điều kiện kia đã đạt |
| **9a** API tồn kho. ***Đóng** 01/01/2027 (`4a71a4cb`, ca `5fa0484e`): unit 7199/7199; cả bộ integration 1416/1416, 0 skip, 38 phút 31 giây (phiên N336); NC-360…NC-373 đỏ đủ 14 (testplan §29); 0 migration* | App service, controller, **năm** `GET` (có `/slow-moving/cost`, `D-757`), hai quyền, bốn cờ đọc (`HasOpenMismatch` theo `D-758`), `FactLinesWithoutWarehouse`; **không** có `aging`, **không** lọc danh mục (`D-759` (1)) | TC-01, 02, 03, 12, 14, 19, 20, 40, 44; `D-724` ⑥ phần đếm; kỳ đang chạy ⇒ rỗng; **`D-757` ⑥, `D-758` ⑥, `D-759` ⑥** và đối chứng âm của ba dòng đó. Chuyển lát khác: TC-12 phần tệp xuất ⇒ lát 10; chữ của nhãn (TC-40, `D-724`) ⇒ F1 | Ước 550; thật khoảng 730 code và 700 ca test | 8, 8b |
| **9b** API kênh. ***Đóng** 01/01/2027 (`fff04038`, ca `a086425d`): unit 7235/7235; cả bộ integration 1438/1438, 0 skip, 1 giờ 5 phút (tại `a086425d`, phiên N337; phiên trước 38 phút, cùng máy); NC-374…NC-394 đỏ rồi xanh 21/21 (testplan §30); 0 migration. Chưa có ca riêng: `IsIntraday = false`, `LatestRunStatus` bỏ qua lượt đối chiếu* | App service, controller, **sáu** `GET` (có `/summary/margin`, `/trend/margin`, `D-760`), luật gộp và cờ kỳ chốt ở `GopOKenh` (`D-761`); DTO có `RefundAmount` (`D-731`); `HasOpenMismatch` chỉ xét `HieuSuatKenh` (`D-758` (3)) | TC-39 (i)(v), 42 (v), 43 (vi), 44; TC-59 phần số: ngày không có khoản hoàn ⇒ `0`, tổng kỳ = Σ các ô; **`D-760` ⑥, `D-761` ⑥** và đối chứng âm của hai dòng đó. Chuyển lát khác: TC-39, TC-59 phần tệp xuất ⇒ lát 10; chữ của nhãn ⇒ F3, F4 | Ước 500; thật khoảng 830 code và 930 ca test | 7b |
| **9c** Tuổi tồn. ***Đóng** trên nhánh 01/01/2027 (`c4ba083f`, câu đọc gộp `f4ff996e`; ca `910d5df9`, `74267d29`): build 0 error, 7 warning; unit 7295/7295; cả bộ integration 1461/1461, 0 skip, 36 phút 38 giây (mã sản phẩm của `f4ff996e`, phiên N339); đối chứng âm làm lại 15/15 đỏ rồi xanh (`d5f5741b`, testplan §32.2); 0 migration. **Đóng không phải đạt cho release**, xem nợ ở cột "Test bắt buộc". Đo lại `GET aging` không lọc: mọi lượt dưới 30 giây trên máy dev đang bận, lớn nhất **21,2 giây**; chưa có số đo lúc máy rảnh (§11). Trước khi gộp, tại `c4ba083f`: unit 7295/7295, cả bộ integration 1459/1459, NC-395…NC-419 25/25 (testplan §31)* | `TinhTuoiTon`, `GetAgingAsync`, route `GET aging` (controller tồn kho thành sáu `GET`), ba DTO theo `D-762`; hai câu đọc theo `D-763` (§6.4 bước 2). **0 migration, 0 đổi hợp đồng liên module** | **`D-762` ⑥ (i)–(ix)** (TC-56), ca (x), **`D-763` ⑥ (i)(ii)** là ca (xi), (xii): đã có. Bảng ca ở dưới. **Nợ chặn release, không chặn đóng lát:** `AQ13`; đo trước release (§11) | Ước 250 code; phần gộp bớt dòng | 9a **đạt** (`D-725` đã ký ở `D-733`) |
| **10** Xuất tệp / drift / job đếm chi tiết ngày. ***Đóng** trên nhánh 02/01/2027 (code N340: `52852a41`, `535763d1`, hợp đồng API `4f006180`; đóng ở N341): build 0 error, 7 warning, unit 7306/7306 tại `e93ae9f8`; cả bộ integration 1493/1493, 0 skip, 42,4 phút, tại `ac98ff89`; NC-431…NC-468 đỏ rồi xanh 38/38 (testplan §34); 0 migration* | `XlsxDonGian`, hai `POST export` (tệp kênh có cột "Tiền đã hoàn trong ngày" kèm nhãn, `D-731`; quyền theo `D-766` (1)), `GET drift` (đã tách "so" khỏi "ghi dòng lệch": `DoiChieuMotNgayAsync` gọi bộ so rồi `GhiDongLechAsync`, `8c` dùng lại), job **chỉ đếm** (`D-765`, §8) | TC-12 phần tệp xuất, TC-24, 26, 34, 36, 39 (iv), 44 phần xuất; TC-59 phần tệp xuất; **`D-765` ⑥ (i)–(iv), `D-766` ⑥ (i)–(iv)** và đối chứng âm của hai dòng đó. **Nợ, không chặn đóng lát:** tên kho trong tệp, đã trả ở lát 11; vế `ACC-001` của TC-35, trả ở WP làm `ACC-001` | Ước 600; thật khoảng 1.400 code và 900 test | 9a, 9b |
| **11** Tên kho và danh sách kho (`D-766` (3), `D-767`). ***Đóng** trên nhánh 02/01/2027 (`eb735709`, phiên N341): build 0 error, 7 warning; unit 7320/7320; cả bộ integration 1501/1501, 0 skip, 44 phút 14 giây; NC-469…NC-485 đỏ rồi xanh 17/17 (testplan §35)* | `IWarehouseNameLookup` và lớp cài (§6.3); hai cột kho và dòng bộ lọc của tệp tồn kho; câu "không có dòng" của **cả hai** tệp (docreview vòng 14 #6); `GET /inventory-turnover/warehouses` (§6.4). Tệp chạm và ca test: khối "Lát 11" ở dưới. **0 migration, 0 quyền mới, 0 mã lỗi, 0 sửa `.csproj`** | **`D-767` ⑥ (i)–(iii)** và hai đối chứng âm; `arch` thêm (v)–(vii). (iv) thuộc F1, chưa làm | Ước 150 code, 250 test; thật khoảng 180 code và 450 test, chưa tính tệp sinh | 10 |

Chỗ khác trong tệp ghi "lát 5" thì hiểu là cả 5a, 5b và 5c; riêng việc nối L3 vào worker (§5.3) thuộc 5b. Lát 5 đã đóng cùng 5c, nên 7b và 8 không còn bị 5c chặn (`D-745` (4)). Lát 10 và 11 đã đóng; **`W33-2` chỉ còn 8c** (`D-754` (2), §5.7.5), hoặc bỏ nó nếu người nới ngưỡng (`D-756`). F1 không chờ 8c (`D-767` (4)).

**Lát 5c** (`D-743`, `D-744`):

1. **Đo tách phần: xong** ([testplan](../../tests/REP-003-testplan.md) §13). Ghi chậm vì ABP khử trùng sự kiện entity, không phải vì change tracker. Chốt kỳ chậm vì `TinhTonNgay`, câu số dư đầu, phát sinh và phần đọc.
2. **Sửa, lần lượt**, mỗi việc một commit, đo sau mỗi việc:

| Thứ tự | Việc | Thiết kế | Kết quả đo (số lớn nhất) |
|---|---|---|---|
| 2a | Cổng chèn lô `ICongGhiAnhTon`, `ChenLo` | §5.3 | NFR-002 **đạt**: 23,7 s (testplan §15.3) |
| 2b | Bậc A: A1–A4 | §5.6 | NFR-013 chưa đạt: 36,2 s (§15.2) |
| 2c | Bậc B1: quét số dư trước khoá, kiểm lại dưới khoá | §5.6 | NFR-013 chưa đạt: 47,8 s (§18.2) |
| 2d | Bậc B2: đọc trước một ngày kế | §5.6 | NFR-013: 22,8 s khi máy rảnh, 39,8 s khi máy bận (§20.2) |

3. **Không được:** bỏ phép so, so tổng theo kho, so mẫu, so trước khi có khoá 3201 (riêng lát 8c được, theo điều kiện của `D-755`), tăng `ChoKhoaGhiGiay`, đổi ngưỡng SRS, đổi cách đo để ra số đẹp. Quét số dư sớm ở B1 là **đọc**, không phải so.
4. Không gộp hai chỗ chèn của `REP-001`, `REP-002` vào đây; đó là nợ K10 (§10).

**Đóng 5c khi** đo đúng cách của testplan §12 và đạt cả ba:

- Chốt kỳ 31 ngày: số lớn nhất của ba lượt < 30 s, và giao dịch ghi chờ khoá 3201 không gặp `Lock:0001`.
- NFR-002 < 300 s ở cả hai bộ dữ liệu, cả ghi ô mới lẫn thay ô.
- Mọi ca đối chiếu, ghi ô đang có vẫn xanh.

`D-745` nhận cả ba điều đã đạt, tính theo đợt `h`, `i`; đợt `g` (máy bận) không tính nhưng luôn ghi kèm. Đạt để đóng lát **không** phải đạt cho release (§11).

Lần đo sau mà từ 30 s trở lên, hoặc phải đổi hợp đồng cổng đọc sổ cái hay thứ tự khoá ⇒ **dừng**, `arch` nêu phương án, gọi lại DEC kèm số. Nới ngưỡng là việc của người. **Đã xảy ra ở lần đo của lát 8** (163,9–192,5 s) và vẫn vậy sau 8b (80,5 s); phương án ở §5.7. Lùi: `git revert` commit của 5c, không đụng schema hay dữ liệu.

Ca của lát 5c, PostgreSQL thật trừ (vii). Ca (i) theo `D-744`, thay ca (i) của `D-743`; (ii)–(iv) giữ của `D-743`:

| Ca | Phải ra | Đối chứng âm |
|---|---|---|
| (i) Ghi một ngày. Trước commit, đếm trong change tracker; handler thử nghe `EntityCreatedEventData<RptInventoryDailySnapshot>` tới sau `CompleteAsync` | Tracker giữ **0** `RptInventoryDailySnapshot`, **và** handler nhận **0** lần. Đo bằng handler, không đọc trường nội bộ của ABP | Trả về `InsertManyAsync` ⇒ đỏ; `InsertManyAsync` kèm `ChangeTracker.Clear()` ⇒ vế sự kiện vẫn đỏ |
| (ii) Đường chèn mới lỗi giữa chừng khi thay ô (lô thứ hai hỏng) | Ô cũ còn nguyên | Chèn ngoài giao dịch ⇒ đỏ |
| (iii) Hai tenant cùng ghi, một bên là host (`TenantId` trống) | Mỗi dòng chèn mang đúng `TenantId`; `ICongDocAnhTon` của bên này không trả dòng của bên kia, kể cả khi bộ lọc tenant của ABP đang tắt | Bỏ điều kiện tenant ở câu đọc ⇒ đỏ |
| (iv) Hai SKU lệch bù nhau trong một kho, rồi chốt kỳ | Vẫn `0014` | Thay bằng so tổng theo kho ⇒ đỏ |
| (v) Ghi qua cổng rồi đọc lại bằng EF, gồm một dòng giá trị tồn trống | Mọi cột bằng entity đã đưa vào; `CongGhiAnhTon.CacCot` bằng đúng danh sách cột của bảng trong model EF | Bỏ một cột khỏi `CacCot` ⇒ đỏ |
| (vi) Gọi cổng ghi ngoài giao dịch; gọi với một dòng của tenant khác nằm ở lô thứ hai | Cả hai ném `InvalidOperationException`, 0 dòng trong bảng | Bỏ phép kiểm tenant ⇒ đỏ |
| (vii) Unit: `TinhTonNgay` mới so với bản cũ (chép vào dự án test) trên dữ liệu ngẫu nhiên có hạt giống, gồm ca âm | Trùng từng dòng, đúng thứ tự; ca âm cùng `0006`, cùng `kho`, `sku`, `ngay`. Ca `K06` của Pricing vẫn xanh | Bỏ cộng một loại bút toán ⇒ đỏ |
| (viii) B1: chen bút toán lùi **sau** lúc quét, **trước** lúc có khoá (rào ở `GiuDeChotAsync`). **Hai ca**, vì `0014` thì không có log "Chốt kỳ xong" để đọc `BalanceRescanned` | (a) Bút toán làm số dư đổi ⇒ `0014`, kỳ không chốt. (b) Cặp bút toán giữ rồi nhả, số dư không đổi ⇒ chốt được, log có `BalanceRescanned = true`; không chen ⇒ `false` | Bỏ câu kiểm lại ⇒ (a) đỏ (NC-116). Không đặt `QuetLaiDuoiKhoa` ⇒ ca unit của log đỏ (NC-123) |
| (ix) B2: tác vụ đọc trước lỗi ở một ngày | Kỳ không chốt, lỗi gốc ra ngoài, không còn tác vụ nào chạy. Ca không lỗi: danh sách lệch bằng bản tuần tự | Không chờ tác vụ dừng ⇒ đỏ |

Test đang có phải sửa theo constructor mới: `BoGhiTonKhoNgayTests.cs:122`, `RepVanHanhAppServiceTests.cs:132`, `DoiChieuDemTests.cs:784`. Thêm hai cổng vào ca resolve từ Host (`ReportingCongKyChotHostTests.cs:228`). Chỉ **một** khẳng định có sẵn phải đổi, vì B1 đổi nghĩa trường log (§5.6), không phải nới test: ca unit `NFR013_log_chot_ky_xong__chi_sau_commit__du_truong_va_dung_phan` kiểm mức 180 ms của lượt quét ở `PreLockBalanceMs` thay cho `BalanceMs`, và thêm `BalanceRescanned = false`.

**Hành vi tạm sau lát 2** (migration đã sinh: `20261229120019_Wp33_BaoCao_TonKho_Kenh`):

| Gọi gì với phép chiếu 2, 3, 4 | Bây giờ | Hết tạm khi |
|---|---|---|
| `POST /rebuild`, `resume` khi chưa có bộ ghi | `0013`, 0 dòng `Queued` mới (`KiemHoTroRebuildRep003` trong `ReportAdminAppService.cs`) | `TonKhoNgay`: **đã hết tạm từ 4a** (`BoGhiTonKhoNgay` đã đăng ký). `HieuSuatKenh`: **đã hết tạm từ 7a** (`BoGhiHieuSuatKenh`). `VongQuay`: **đã hết tạm từ 8** (`BoGhiVongQuay`) |
| Đối chiếu chỉ định phép chiếu khi chưa có bộ so, công tắc §10 **bật** | `0001`, không báo "0 lệch" giả (`DoiChieuBaoCaoService.cs:294-298`). Công tắc **tắt** ⇒ `0013` cho cả ba phép chiếu, kể cả khi đã có bộ so (`D-741`); đây không phải hành vi tạm | `TonKhoNgay`: hết tạm từ 5a, danh sách mặc định cũng thêm phép chiếu này khi công tắc bật. `HieuSuatKenh`: hết tạm từ 7b, cũng vào danh sách mặc định. `VongQuay`: hết tạm từ 8 (`BoSoVongQuay`), cũng vào danh sách mặc định |
| Công tắc §10 tắt mà còn lượt `Queued` | Worker kết thúc lượt với mã `0013` (`ReportRebuildWorker.cs:177-218`, `D-738`) | **Đã hết tạm từ 4a** |

**Bốn ca `D-738` của lát 4a:**

| Ca | Phải ra |
|---|---|
| `Cong_tac_tat__luot_REP003_da_xep_hang_khong_chay_va_giu_Queued` (có sẵn; đổi kỳ vọng, đổi tên cho khớp) | `Failed`, mã `0013`, 0 lần gọi bộ ghi |
| `Cong_tac_tat__luot_REP003_dung_truoc_khong_chan_luot_BanHang` (có sẵn, đổi kỳ vọng) | Lượt `REP-003` `Failed` + `0013`; lượt `BanHang` `Succeeded` |
| Lượt đã có checkpoint | `PartiallySucceeded` + `0013`, `CheckpointDate` không đổi |
| Chèn sẵn một lượt `Rebuild` `Queued` có `Projection ≥ 2`, chưa có checkpoint; tắt công tắc, chạy một nhịp (integration, PostgreSQL) | Lượt vừa chèn `Failed` + `0013`; 0 dòng `Queued`/`Running` có `Projection ≥ 2` |

Đối chứng âm: trả nhánh về giữ `Queued` ⇒ cả bốn ca đỏ. Đổi kỳ vọng hai ca có sẵn là theo `D-738`, không phải nới test.

**Năm ca thêm của lát 4b** (§5.3; unit, đồng hồ giả):

| Ca | Phải ra | Đối chứng âm |
|---|---|---|
| **`lock_timeout_total`**, hai chỗ: (i) pha 2 gặp `Lock:0001`; (ii) bước 5 (lập tập ngày) gặp `Lock:0001` | Cả hai: `lock_timeout_total{module=reporting}` = 1, `lock_skipped_total` = 0, hai mốc đứng yên. (i) dòng lượt `Failed` hoặc `PartiallySucceeded`, mã `Lock:0001`. (ii) **0** dòng `RepRunLog`, bộ ghi không được gọi | Bỏ lời gọi ở chỗ nào ⇒ vế đó đỏ; cộng `lock_skipped_total` thay vào ⇒ đỏ |
| Kiểm khung lần hai: vào tenant 04:59:50, bước 5 xong lúc 05:00:10, tập có ngày | 0 dòng `RepRunLog`, bộ ghi không được gọi, hai mốc đứng yên, hai metric khoá = 0, một `Warning` gộp ghi 1 | Bỏ lần kiểm thứ hai ⇒ đỏ |
| Số trong `Warning` gộp: A chạy tới 05:30 rồi `MotPhan`; (i) B chưa chạy; (ii) B đã xong đêm nay từ nhịp trước | (i) ghi 1; (ii) 0 `Warning` gộp | Đếm mọi tenant chưa xong đêm nay ⇒ (i) ra 2, đỏ |
| Lỗi thường: (i) ở bước 5; (ii) ở pha 1 sau khi chèn; (iii) ở pha 3, khi lượt đã `Running` | (i)(ii) đúng một dòng `Aggregate` `Failed` có `LastErrorCode`, `reporting_projection_failed_total` = 1, hai mốc đứng yên, tenant sau vẫn chạy; (iii) **0** dòng `Failed` thêm | Bỏ ghi dòng lỗi ⇒ (i)(ii) đỏ; bỏ câu đọc lại theo `runId` ⇒ (iii) đỏ |
| Tenant không có bút toán nào, hai nhịp cùng đêm | Nhịp đầu: một lượt `Succeeded`, `WindowsTotal = 30`, `RowsWritten = 0`, hai mốc tiến. Nhịp sau: 0 dòng mới | — |

**Bốn ca kỳ chốt mới của lát 7b** (integration, PostgreSQL thật; `ba` đưa vào TC-45):

| Ca | Phải ra | Đối chứng âm |
|---|---|---|
| Chốt tháng 12 ngày 02/01, L3 đêm 03/01 so 31/12 | **0** dòng lệch ở `GrossOrders`, `CancelledOrders`, `ReturnedOrders`, `RefundAmount` | Bộ so bỏ sự kiện `ThuocAnhChot` ⇒ đỏ |
| Đơn huỷ gán `CreationTime` trước lúc chốt, commit **sau** lúc chốt (rào `TaskCompletionSource`), ngày gốc cũ hơn `LookbackNgay` | L2 `Succeeded`, ô không đổi; L3 ghi đúng **một** dòng lệch mở ở ngày gốc | Bỏ tập `ChiSo` ⇒ đỏ |
| Hai kỳ ngắn liền nhau 22–28/12 và 29–31/12 (ca ở §5.5), rồi hai nhịp L2 | Cả hai nhịp `Succeeded`, 0 `0011`, `ReadThroughUtc` tiến, hôm nay được ghi | Không so mốc với K2 ⇒ đỏ |
| Ngày dời thuộc K2, mốc `> K2.ChotLucUtc` (chèn thẳng dòng kỳ) | `0011` | Lọc hết ngày `DaChot` khỏi tập ⇒ đỏ |

**Ca của lát 9c** (`D-762` ⑥, `D-763` ⑥, TC-56). Đã có đủ: (i)–(x) ở testplan §31, (xi), (xii) ở testplan §32.1. Năm số là năm nhóm đầu theo thứ tự tuổi. Ca nào có `Total` cũng kiểm tổng sáu nhóm = `ClosingOnHand`:

| Ca | Phải ra | Đối chứng âm |
|---|---|---|
| (i) Tồn 10; nhập 4 cách 5 ngày, 3 cách 40 ngày, hết lịch sử | 4/3/0/0/0, không rõ 3 | Dồn phần dư vào > 180 ⇒ đỏ |
| (ii) Nhập 1 cái ở mỗi tuổi 0, 30, 31, 60, 61, 90, 91, 180, 181, tồn 9 (**PostgreSQL thật**) | 2/2/2/2/1, không rõ 0 | Đổi `>=` thành `>` ở mốc nhóm ⇒ đỏ |
| (iii) Cặp A tồn 10 không nhập; cặp B tồn 0, có nhập 10 | Không rõ 10, nhóm 0–30 bằng 0 | Cộng mọi cặp trước khi chia ⇒ đỏ |
| (iv) Tồn 5, nhập 5 cách 40 ngày, thiếu ảnh ngày cách 20; rồi làm lại khi đủ ảnh | Không rõ 5, `TuNgay` = ngày cách 19; đủ ảnh ⇒ nhóm 31–60 bằng 5 | Bỏ bước tìm chuỗi ngày liền ⇒ đỏ |
| (v) Dữ liệu ngẫu nhiên có hạt giống, so với cách trừ từng ngày | Bằng nhau | — |
| (vi) Hôm nay; ngày chưa có ảnh; SKU lạ; SKU mới nhập hôm qua; dòng có tồn 0 | Ba ca đầu `Total` trống. Hai ca đầu `TuNgay` = `DenNgay` = D. SKU lạ và SKU mới: `TuNgay` như khi không lọc. Tồn 0 ⇒ bảy số 0 | — |
| (vii) Ngày mai | `0002` | — |
| (viii) Dòng lệch mở: của `TonKhoNgay` trong chuỗi ngày; của `TonKhoNgay` trước `TuNgay`; của `VongQuay`. Ngày D: kỳ đã chốt, thiếu ảnh; kỳ đã chốt, có ảnh; kỳ mở, thiếu ảnh | `HasOpenMismatch` = `true`, `false`, `false`; `ReadModelBeforeChannelReport` = `true`, `false`, `false` | — |
| (ix) Reflection DTO (TC-44); thiếu quyền; hai tenant | Không có thuộc tính giá vốn; `403`; tenant B không thấy A | — |
| (x) *`arch` thêm, ngoài `D-762` ⑥:* ảnh bắt đầu ngày D0; cặp đứng đầu index ở D0 thiếu dòng trong kỳ chốt ngay sau đó, các cặp khác đủ ảnh | `TuNgay` = D0 | Bỏ bước hỏi lại cả tenant (§6.4, bước 1.3) ⇒ đỏ |
| (xi) `D-763` ⑥ (i), PostgreSQL: đếm câu lệnh đọc `RptInventoryDailySnapshots`, một lần có 1 cặp còn dư, một lần có 2001 SKU ở hai kho | Hai lần cùng số câu | Đọc lại theo lô ⇒ đỏ |
| (xii) `D-763` ⑥ (ii): cặp chỉ có nhập ở tuổi từ 181, tồn nhỏ hơn lượng nhập | Nhóm trên 180 bằng tồn; 91–180 bằng 0 | Bỏ `>= tu180` của nhóm 91–180 ⇒ đỏ |

- **Đối chứng âm làm lại sau khi gộp câu**, vì dòng code cũ bị bỏ: NC-397…NC-406, NC-414, NC-415 và ba mã mới NC-420 (đọc theo lô), NC-421 (bỏ `>= tu180`), NC-422 (`< tu180` thành `<=`). **Xong, 15/15 đỏ rồi xanh** (testplan §32.2). NC-414 đổi đột biến: bỏ kho khỏi khoá gộp và khoá tra. Bỏ lọc kho ở `coNhap` nay không đổi kết quả, vì số nhập tra theo (kho, SKU) của dòng ngày xem.
- Route thứ sáu đã có trong ca `401`/`403`/`200` qua HTTP và ca hai tenant.
- **SQL do EF sinh:** câu của bước 1 đã kiểm, không có `Seq Scan` (testplan §31.3). Câu (b) mới: §6.4, bước 2.
- **Lát đã đóng trên nhánh**, đủ điều kiện của `D-764` (6): thời gian Đ1–Đ3 (§11), đối chứng âm, tài liệu này, và cả bộ integration xanh 1461/1461. Sửa câu đọc trong `InventoryTurnoverReportAppService.cs` sau `f4ff996e` thì phải đo lại; lát 10, 11 có sửa tệp này nhưng không đụng câu đọc tuổi tồn, nên số đo còn dùng được. **Còn nợ, chặn release:** mức 1 giây chờ người chọn (`AQ13`, §13) và lần đo trước release (§11, K14).

**Lát 8c: tệp dự kiến chạm** (§5.7.4). Số dòng là ước lượng:

| Nơi | Tệp | Việc | Dòng |
|---|---|---|---|
| `Reporting.Domain/VanHanh` | `ICongDauVan.cs`, `PhamViDauVan.cs` (mới) | Cổng, khoảng ngày, chọn ngày so lại (hàm thuần) | +110 |
| | `SoDoiChieu.cs` | `Gon` và ba record; `ChonDongDong` giữ chữ ký, chung luật với `Gon` | +50 |
| | `ICongKyChot.cs` | Chú thích `DocKyDaChotAsync` | ±5 |
| `Reporting.EntityFrameworkCore` | `CongDauVan.cs` (mới) | Năm bảng × hai câu hằng, khuôn `CongDocAnhTon` | +110 |
| `Reporting.Application` | `DoiChieuBaoCaoService.cs` | `SoTruocKhoaAsync`, `KiemConNguyenAsync`, `GhiKetQuaAsync`; bỏ `ChuanBiChotKyAsync`. Constructor nhận thêm `ICongDauVan`, `IStockLedgerReportReader` (câu hỏi sổ cái) và `IAsyncQueryableExecuter` (chỉ chiếu các cột cần của dòng lệch, không theo dõi entity) | +150, −40 |
| | `ReportAdminAppService.cs` | Thứ tự mới của `ClosePeriodAsync`, log | +30, −25 |
| | `BoSo/IBoSoO.cs`, `BoSo/BoSoTonKhoNgay.cs` | Gỡ B1 quét trước và B2; `ThoiGianSoTon` nhận hàm cộng | −110 |
| | `DoiChieuDem.cs` | Bỏ `Cong` riêng, gọi `ThoiGianSoTon.Cong` | −12 |
| | `BoSo/BoSoHieuSuatKenh.cs` | Chú thích | ±3 |
| `test/` | Theo bảng `D-768` ở §5.7.4; `HaTangBaoCao.cs` (bản giả `ICongDauVan`, mặc định trả số không đổi); tệp ca mới cho (i)–(viii), (A)–(F), `PhamViDauVan`, `Gon` | `qa` | Chưa ước chắc, khoảng 600 |
| | `Rep003LanKenhTests.BoSo.cs:37`, `RepVanHanhAppServiceTests.cs:165` (dựng `DoiChieuBaoCaoService` bằng `new`), `DoiChieuDemTests.cs:278` (qua DI) | `qa`, commit 2: thêm `ICongDauVan` và hai phụ thuộc mới còn lại của constructor, không sửa khẳng định | +5 |

- **Commit 1**, không đổi hành vi: `ICongDauVan`, `PhamViDauVan`, `Gon`, tách thân ghi; đường đối chiếu tay và L3 chuyển sang `Gon`. Chưa thêm `ICongDauVan` vào constructor của `DoiChieuBaoCaoService`: việc đó ở commit 2, cùng ba tệp test trên. Cả bộ ca cũ phải xanh, không sửa ca nào.
- **Commit 2**: đổi thứ tự trong `ClosePeriodAsync`, gỡ B1 quét trước và B2, kèm phần test của `D-768`. Lùi: revert commit 2 trước, commit 1 để lại được.
- Lớp cài mới có ca resolve từ Host thật (`D-688`). Khởi động Host thật sau khi đổi constructor.

**Lát 11: tệp đã chạm** (`D-767`, `eb735709`):

| Nơi | Tệp |
|---|---|
| Inventory | Mới: `Inventory.Application.Contracts/Reporting/IWarehouseNameLookup.cs` (gồm DTO), `Inventory.Application/Reporting/WarehouseNameLookup.cs` |
| Reporting | `IInventoryTurnoverReportAppService.cs`, `InventoryTurnoverDtos.cs` (`InventoryReportWarehouseDto`), `InventoryTurnoverReportAppService.cs` (thêm tham số `IWarehouseNameLookup` ở **cuối** constructor), `XuatTep/TepTonKho.cs`. Ngoài dự kiến ban đầu, để sửa docreview vòng 14 #6 cho cả tệp kênh: `XuatTep/TepHieuSuatKenh.cs`, `ChannelPerformanceReportAppService.cs` (cờ `kyCoSo`, §6.4) |
| API | `InventoryTurnoverReportsController.cs`; sinh lại `packages/api-client/openapi.v1.json`, `packages/api-client/src/schema.d.ts` |
| Ca mới | `Rep003Lat11Tests.cs`, `Rep003XuatTepHttpTests.Kho.cs` |
| Ca có sẵn đã sửa, không bỏ ca nào | `Rep003TonKhoDocAppServiceTests`: `DichVu()`; `TC44_D757_…` thêm một dòng dữ liệu; `TC44_controller_dung_6_route…` thành 7 và đổi tên; `TC01_TC03_…` thêm `IWarehouseNameLookup` vào danh sách tham số được phép; `TC44_DTO_cua_method_…` thêm nhánh cho danh sách trần (không có `Items`), `daQuet` từ 4 thành 5. `Rep003TuoiTonAppServiceTests` (constructor). `Rep003Lat10Tests` (`TepTonKho.Dung`). `Rep003XuatTepHttpTests` (`CotTon`) |

**Ca của lát 11.** (i)–(iii) theo `D-767` ⑥; (v)–(vii) *`arch` thêm*, vì `D-767` ⑥ chưa có ca nào cho tệp và cho `GetByIdsAsync`. Đã có đủ, kèm ca cho cờ `kyCoSo` (testplan §35.1):

| Ca | Kết quả đòi | Đối chứng âm |
|---|---|---|
| (i) Phản chiếu: quyền của `GetWarehousesAsync` ở app service và controller, route `warehouses`, chỉ `GET`, đúng 7 route | Đúng hai quyền ở cả hai nơi | Bỏ `[Authorize]` quyền xem ⇒ đỏ |
| (ii) HTTP: ẩn danh; chỉ `Reports`; chỉ `Reports.InventoryTurnover`; đủ hai mà không có `Inventory` | `401`; `403`; `403`; `200`, và người cuối gọi `/api/app/warehouse` ⇒ `403` | Như (i) |
| (iii) PostgreSQL: kho đang dùng, kho đã ngừng, kho đã xoá mềm, kho của tenant khác; mã gồm chữ hoa, chữ thường | Có hai kho đầu, không có hai kho sau; xếp Ordinal; JSON đúng ba trường | Lọc `IsActive` trong `GetAllAsync` ⇒ đỏ |
| (v) Tệp: một kho đang dùng, một kho đã ngừng, một id không có trong `InvWarehouses` | Hai dòng đầu có mã, tên; dòng ba ghi GUID và `—`; mỗi dòng dữ liệu và dòng "Tổng" có **đúng bằng** số ô của tiêu đề, cả khi có và không có giá vốn. Số ô đếm trên kết quả `TepTonKho.Dung`, không đọc lại từ XLSX: `XlsxDonGian` không ghi ô `null` | Lọc `IsActive` trong `GetByIdsAsync` ⇒ đỏ; bỏ ô RunId trống của dòng "Tổng" ⇒ đỏ |
| (vi) Tệp lọc theo kho, ở kỳ **chưa kết thúc** và ở kỳ không có dòng khớp | Dòng bộ lọc ghi mã và tên kho | Chỉ tra id lấy từ các dòng ⇒ đỏ |
| (vii) `GetByIdsAsync`: `null`, 1001 id, rỗng; id của tenant khác; resolve từ Host thật | Hai ca đầu `ArgumentException`; rỗng ⇒ 0 truy vấn; tenant khác vắng mặt; ra lớp `WarehouseNameLookup` | Bỏ kiểm trần ⇒ đỏ |

Người đã ký tuổi tồn ở `D-733` nên làm cả 9c và F2b. Không lát nào khác phụ thuộc hai lát đó.

1a, 3, 6 độc lập nhau. `D-719` (5): `W33-2` không đóng khi 1b chưa xong. Hỏng giữa chừng thì dừng được sau 1b, 5c, 7b, 8, 10: mỗi điểm đó số nào đã hiện thì đã có đối chiếu. Sau 5b chỉ là điểm dừng **phiên**: chốt kỳ lớn giữ khoá quá 30 s. Từ 5c trở đi, phát hành còn chờ lần đo trước release của `D-745` (7) (§10 K5, §11).

TC-10, 11, 23, 35 chạy lại ở lát 10 (TC-35 mới có vế `Reporting`, testplan §34.4). TC-21 làm ở lát 7b cùng TC-47. TC-29 thuộc Pricing (`WP-17`), chạy lại.

### 9.2 `W33-3` — FE

| Lát | Nội dung |
|---|---|
| **F1** | `report/turnover`: bảng vòng quay, lọc loại kỳ, ngày, kho, SKU, phân loại; **không** hiện ô lọc danh mục hàng (`D-759` (1)); gọi `/cost` **chỉ** khi có `Reports.GrossMargin`; nhãn T+1, banner thiếu ngày; nhãn "chưa biết đơn xuất từ kho nào" (`D-724`) và "kỳ chưa kết thúc" (`D-723`). Ô lọc kho và cột kho: khối "Kho trên màn" dưới bảng, dùng API của lát 11 (đã có); ca `D-767` ⑥ (iv) |
| **F2** | Cùng trang: tồn theo ngày của một SKU, hàng chậm/chết kèm số SKU `Unclassified`. Có `Reports.GrossMargin` thì gọi `/slow-moving/cost`, không có thì gọi `/slow-moving` (`D-757`). Giữ nguyên thứ tự API trả về; hàng trống ngày tồn hoặc giá trị tồn vẫn ở trong bảng, ô trống hiện `—`. Kho: như F1 |
| **F2b** | Tuổi tồn: bảng sáu nhóm hoặc biểu đồ cột, lọc ngày, kho, SKU; không có danh sách từng SKU (`D-762` (2)). Câu giải thích tính theo từng kho. Cạnh nhóm "không rõ tuổi": *"không tìm thấy lần nhập tương ứng từ ngày {TuNgay}"*, chỉ hiện khi `Total` có số. `Total` trống ⇒ `—`, kèm *"không có số tồn ngày {DenNgay} với bộ lọc này"* (hôm nay thì theo `PeriodNotEnded`, không dùng câu này). Ô lọc kho: như F1. Chỉ làm khi có 9c |
| **F3** | `report/channel`: bảng ngày × kênh × shop, so sánh kỳ; hai cột phí cạnh nhau; cột "Tiền đã hoàn trong ngày" với nhãn đủ ba ý của `D-731` (TC-59 phần màn); nhãn `D-573`, `D-574`, `D-692`. Có `Reports.GrossMargin` thì gọi `/margin`, `/summary/margin`, không có thì gọi route gốc, `/summary`; giữ nguyên thứ tự kênh API trả về (`D-760`). `ReadModelBeforeChannelReport` bật mà `Total` có số ⇒ ghi cạnh tổng: *"tổng chỉ gồm các ngày có số; có ngày thuộc kỳ đã chốt chưa có báo cáo kênh"*; không so tổng này với báo cáo doanh thu (`D-761` (4)) |
| **F4** | Xu hướng (nét đứt cho hôm nay khi `isIntraday`): doanh thu ròng, thêm LG2 từ `/trend/margin` khi có `Reports.GrossMargin`; một chuỗi gộp theo bộ lọc. Bốn cờ, `isIntraday`, giờ cập nhật lấy từ `/summary` (hoặc `/summary/margin`) **cùng khoảng** và phải hiện ở biểu đồ; kỳ không có điểm thì để hở, không vẽ `0` (`D-760` (3)(4)). Nút xuất tệp (chỉ hiện khi có `Reports.Export` **và** quyền xem của đúng báo cáo đó, `D-766`), hai mục menu trong `apps/admin-web/lib/menu.ts` với đúng quyền hẹp |

**Kho trên màn** (`D-767` (3)), chung cho F1, F2, F2b:

- Trang gọi `GET /inventory-turnover/warehouses` **một** lần, dùng cho cả ô lọc lẫn cột kho. **Cấm** gọi `/api/app/warehouse`; không thêm tên kho vào DTO dòng báo cáo; không ẩn ô lọc theo quyền kho; không dựng ô lọc từ các dòng đang hiện.
- Id không có trong danh sách ⇒ hiện 8 ký tự đầu (`D-680`).
- Đọc danh sách hỏng ⇒ bảng vẫn hiện, chỗ ô lọc ghi "không tải được danh sách kho", `warehouseId` đang có trên URL vẫn giữ.

Kiểu lấy từ `schema.d.ts`, không khai tay. `null` ⇒ `—`, không bao giờ `0`. Ảnh so sánh che ngày hiện tại (`D-386`). Mỗi lát ≤ 600 dòng.

### 9.3 Tệp dự kiến chạm

| Nơi | Mới | Sửa |
|---|---|---|
| `Reporting.Domain` | `VanHanh/IKhoaBaoCao.cs`; `BaoCao/`: `TinhTonNgay`, `GiaTriTon`, `TapNgayTonKho`, `TapNgayKenh`, `TinhVongQuay`, `KyVongQuay`, `TinhTuoiTon`, `NgayDemSuKien`; `BangTongHop/`: bốn entity; `Nguon/IUnclassifiedTaxSkuLookup.cs` | `RepRunLog`, `RepEnums`, `ReportingLockKeys`, `ReportingOptions`, `ReportingSettingDefinitionProvider`, `TinhLaiGop` |
| `Reporting.EntityFrameworkCore` | `KhoaBaoCao.cs`, thân khoá dùng chung; lát 5c: `ChenLo.cs`, `CongGhiAnhTon.cs`, `CongDocAnhTon.cs` (interface ở `Reporting.Domain/BangTongHop/`) | `CongKyChot.cs`, `ReportingDbContextModelCreatingExtensions.cs` |
| `Reporting.Application` | `KhungLuotChay`, `DonLuotChet`, `BoGhi/*`, `BoSo/*`, `GiaVonTheoKhoang`, `DoiChieuBaoCaoService`, `LanHieuSuatKenh`, `ReportInventoryDailyWorker`, hai app service, `XuatTep/*` (có `XlsxDonGian`), `DonChiTietNgayService`, `ReportDetailRetentionWorker` | `ReportRebuildWorker`, `ReportingAggregationWorker`, `ReportAdminAppService`, `ReportingApplicationModule`, tệp `.csproj` |
| `Reporting.Application.Contracts` | Hai interface + DTO | `IReportAdminAppService`, `ReportingAdminDtos` |
| Inventory, Sales, ChannelHub | Cổng đọc ở Contracts, lớp cài ở Application; `StockMovementEffect` ở `Inventory.Domain`; `GhepKetQuaHoan` ở `Sales.Domain`; lát 11: `IWarehouseNameLookup`, `WarehouseNameLookup` ở Inventory | Hai tệp `*DbContextModelCreatingExtensions` (index) |
| Pricing | — | `CostPriceLookupAdapter` (lát 5c: đọc không theo dõi; contract không đổi) |
| `src/` | Lớp cài cổng thuế; hai controller; hai migration | `eCommerceConsts`, `eCommercePermissionDefinitionProvider`, `eCommerceDbContext`, `ReportsController` |
| `test/` | Tệp ca theo lát | `RepBatBienTests` (TC02, TC13, TC15, TC16, TC20, TC32), `Wp08BaoCaoTests`, `BatBienPhanQuyenTests`, `RangBuocChuaAnhXa.txt` |
| `apps/admin-web`, `packages/api-client` | Hai trang + component | `lib/menu.ts`, `lib/report.ts`, `schema.d.ts` (sinh) |

`TC16` (mọi lệnh xoá nằm trong một tệp và lọc theo ngày) phải mở danh sách tệp cho ba bộ ghi, giữ điều kiện lọc theo `BusinessDate ==`, riêng bộ ghi `VongQuay` là `PeriodEnd ==`. Lọc theo `PeriodStart ==` phải làm ca này đỏ (`D-723` (2)).

---

## 10. Rủi ro & đường lùi

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| K1 | **SKU nào có bán online trong kỳ cũng không có vòng quay**, kể cả phần bán tại quầy, vì mọi fact `DonHang` đang trống kho (§1.1). Danh sách hàng chậm chỉ còn hàng chết. Số không sai, nhưng báo cáo gần như chưa dùng được. Bên gọi gửi `BatBuocCoGiaVon = true` thì gần như luôn nhận `0018` (`D-759` (2)) | `D-724`: `CostMissing` + nhãn thiếu kho. Hết khi đơn có kho (`D-727`, người chọn WP), rồi rebuild `BanHang` → `VongQuay`; không sửa code |
| K2 | Một SKU có sổ cái cộng ra âm làm dừng ảnh tồn của cả tenant, mỗi đêm | Đúng `D-721` (4)(β). Log nêu đích danh kho và SKU; gauge báo sau 28 giờ |
| K3 | Câu số dư đầu chạm 30 s ở khoảng 15 triệu bút toán, suy từ số đo lúc cache ấm. **Cache lạnh có thể chạm sớm hơn:** ở 5 triệu bút toán, lượt đầu của đợt `h` có `PreLockBalanceMs` 31,2 s, của đợt `i` 19,0 s (testplan §20.2; chưa tách phần câu lệnh). Quá 30 s thì Npgsql huỷ lệnh, lượt chốt lỗi **trước** khi có khoá, bấm lại được | §5.3: log thời gian, `Warning` ở 10 s |
| K4 | Bút toán lùi 300 ngày ⇒ L1 ghi lại 300 ngày. Trước 5c là khoảng 26 giờ; theo số đo sau 5c ở K9 (tới 24 s/ngày trên bộ NFR-013) thì nhiều nhất khoảng 2 giờ, suy ra, chưa đo. Vẫn có thể lấn sang ban ngày: DB chịu thêm tải, chốt kỳ có thể nhận `409` tới khi lượt xong, tenant sau chờ đêm khác. Trong lúc đó worker không đặt lại gauge nên gauge không báo trễ | `D-740`: chỉ **bắt đầu** trong 01:00–05:00, đã bắt đầu thì chạy hết, xong sau 05:00 thì `Warning` và tính là trễ hạn NFR-003. Dừng ở 05:00 thì mốc đứng yên, đêm sau tính lại từ đầu, không bao giờ xong. Cần dừng: tắt công tắc, khởi động lại Host (§5.3). Không giữ khoá của `REP-002` |
| K5 | **Chốt kỳ 31 ngày giữ khoá quá 30 s, kể cả khi máy rảnh.** Đủ ba phép chiếu, sau lát 8b ([testplan](../../tests/REP-003-testplan.md) §28): có dữ liệu bán **73,6–80,5 s**, cả ba lượt có giao dịch ghi nhận `Lock:0001`, gồm ba bộ so `REP-003` 36,4–42,3 s và bộ so `BanHang` 36,8–37,5 s; không có dữ liệu bán 26,3–**34,2 s**, hai lượt trên 30 s chạy lúc tải ngoài 32–34 %. Trước 8b, có dữ liệu bán: 163,9–192,5 s (§26). Tắt công tắc §10 **không** đưa về dưới 30 s (§5.7.1).<br>**Lần đo của 5c**, chỉ có `TonKhoNgay`, không có dữ liệu bán. Sau A, B1, B2 (testplan §20.2): máy rảnh thì lớn nhất **22,8 s** trên sáu lượt của đợt `h`, `i`; máy bận (tiến trình ngoài chiếm 46–49 % CPU, đợt `g`) thì **39,8 / 35,0 / 35,3 s**, cả ba lượt có giao dịch ghi nhận `Lock:0001`. Production có tải nền nên đây là rủi ro thật. Vượt thì lượt ghi báo cáo thử lại ở nhịp sau, bán hàng không dùng khoá này, số không sai.<br>**Quá trình:** 72,3 s ở 5b (§12.2); 61,7 s khi đo lại, chưa sửa (§13.3); 36,2 s sau A (§15.2); 47,8 s sau B1 (§18.2). B2 bớt khoảng 4 s ở lượt ấm (§20.3). Lượt lạnh giảm nhiều hơn, nhưng **không** quy được cho B2: quãng ứng dụng đứng 9,5–12,9 s của đợt `e`, `f` không gặp lại và chưa rõ nguyên nhân.<br>**Giới hạn:** `fsync`, `synchronous_commit` tắt; workstation GC, chưa đo Host thật; một máy 4 nhân, một tenant | Lát 5c (§5.6, §9.1) và 8b đã làm, vẫn không đạt. Còn 8c, làm sau lát 10 nếu người không nới ngưỡng (§5.7, `D-754`…`D-756`). Nợ của `D-745` (7), **chặn release**: lần đo ở lát 8 đã xong, không đạt; trước release đo trên máy giống production, có tải nền (§11). Từ 30 s trở lên thì gọi DEC kèm số. Không bỏ phép so nào, không thay bằng so tổng theo kho: hai lệch bù nhau sẽ lọt |
| K6 | Hai cột lãi gộp cao hơn thật vì đơn chưa có số phí (`REP-002-arch` K7) | `D-692`: hai số đếm + nhãn |
| K7 | Nhóm tiền kênh bằng 0 ở production khi cờ mốc giao bật mà chưa có vận đơn thật | Theo đúng `REP-002`, cùng điều kiện bật cờ (`D-700`) |
| K8 | **Một khoản hoàn sai dữ liệu làm dừng làn kênh của cả tenant (`0005`), và kỳ chứa nó không chốt được.** Bốn ca: thiếu dòng lịch sử kết quả (`D-729` (2)); còn dòng kết quả mà mất lần hoàn (`D-748`); không đọc được phiếu trả (`D-749`); không đọc được đơn (`D-750`) | Không đoán ngày, không đoán shop. Log nêu `lyDo`, `RefundId`, `ReturnId`; gauge báo sau 900 s. Lần hoàn và lịch sử ghi cùng UoW (`OrderReturnService.cs:868-874`), không có đường code xoá phiếu hay đơn, nên chỉ gặp khi dữ liệu bị sửa tay. Hai lối ra, đều do **người** làm:<br>**Lối chính, sửa dữ liệu:** khôi phục dòng thiếu (`OrdRefunds` đối chiếu `PayRefunds`), phiếu hoặc đơn (`IsDeleted = false`, trả lại `TenantId`; đã xoá thật thì phục hồi từ bản sao lưu), rồi chốt lại. **Không** xoá dòng `OrdRefunds` hay dòng lịch sử cho qua.<br>**Lối gấp, chỉ để chốt kỳ:** đặt `Reporting:BaoCaoTonKhoKenh = false`, khởi động lại Host, chốt kỳ, bật lại. Trong lúc tắt cả ba phép chiếu `REP-003` ngừng, và kỳ đó chốt mà không đối chiếu số `REP-003`. **Tắt rồi bật lại KHÔNG gỡ được làn kênh:** mốc của làn không tiến khi lỗi (§5.2) nên cửa sổ đọc vẫn chứa khoản đó, làn ném tiếp tới khi sửa dữ liệu |
| K9 | **Đã sửa ở 5c, NFR-002 đạt.** Đo qua đường `POST rebuild` rồi worker ([testplan](../../tests/REP-003-testplan.md) §15.3): bộ NFR-013 mất 21,7 s ô mới, 23,7 s thay ô, phần lớn là câu số dư đầu; tenant không có lịch sử 3,2 s và 3,3 s. `VongQuay` ghi tới ba kỳ trong một UoW (§5.4), chưa đo. **Trước khi sửa (lát 5b), không đạt:** một ngày 100.000 bút toán × 50.000 SKU, bản `Release`, máy dev (§12.3): bộ dữ liệu NFR-013 (5 triệu bút toán) ghi ô mới **316,9 s**, thay ô **315,0 s**; tenant không có lịch sử 289,0 s và 287,7 s, đạt sát ngưỡng. `Release` không nhanh hơn `Debug` của lát 4a (281,8 s, 276,3 s). Tách bước lượt thay ô: `uow.CompleteAsync()` **269,3 s** trên 293,6 s (khoảng 92 %), `InsertManyAsync` 15,4 s, số dư đầu 4,9 s, giá vốn 2,6 s, còn lại dưới 1,5 s. **Nguyên nhân, đã đo ở 5c** (§13.2): ABP 10.7 giữ một sự kiện `EntityCreated` cho mỗi dòng; lúc `CompleteAsync`, `UnitOfWork.GetEventsRecords` khử trùng bằng cách dò tuần tự, tức `O(n²)`. 25.000 dòng mất 75 s, 50.000 dòng mất 348 s. **Không phải change tracker:** xoá tracker thì thời gian không đổi, xoá danh sách sự kiện chờ thì còn dưới 1 s. Commit không đáng kể. **Giới hạn:** như K5, và mỗi số chỉ là một lượt đo. Trong lúc ghi một ngày, khoá 3201 bị giữ chế độ chia sẻ nên chốt kỳ (chờ 2 s) nhận `409` | Cổng chèn lô không qua sự kiện entity (`D-744`, §5.3). Lát 8 dùng lại `ChenLo` |
| K10 | **Nợ ngoài lát 5c: hai chỗ chèn khác cùng lỗi của K9.** `TongHopBaoCaoService.cs:729` (ảnh `TonKho`) chèn một dòng cho mỗi dòng tồn kho, nên 50.000 dòng sẽ gặp đúng lỗi này. `TongHopBaoCaoService.cs:518` (fact bán hàng) tuỳ số dòng của cả lượt. Hai chỗ còn xoá qua EF nên có thêm sự kiện xoá. Chưa đo | `D-744` (9). Chủ nợ: hàng `W33-2`. `qa` đo `:729` ở 10.000 và 50.000 dòng, `:518` ở một lượt nhiều ngày, **sau khi 5c đóng, trước release**. Vượt ngưỡng NFR-002 thì sửa bằng cùng thân `ChenLo`, sau khi xét lại điều kiện bỏ sự kiện entity cho từng bảng (§5.3) |
| K11 | **Pool Npgsql đầy đúng lúc chốt kỳ thì lượt chốt lỗi, vì B2 cần kết nối thứ hai** (§5.6). Đã tái hiện với `Maximum Pool Size = 3` (testplan §19.4): kỳ ba ngày lỗi, gốc `TimeoutException`; với hạn chờ mặc định 15 s thì lỗi sau 29,6 s, khoá 3201 bị giữ suốt lúc đó, lượt ghi đang chờ nhận `55P03`. Kỳ một ngày không đọc trước nên vẫn chốt được. Không có gì được ghi; hết tải thì bấm lại được. Repo không đặt cỡ pool nên là 100: chỉ xảy ra khi cả hệ thống gần hết kết nối (suy ra, chưa đo) | Giữ B2 (`D-746`). Gặp ở production: tắt nhanh theo §5.6. Quyết ở lần đo trước release (§11): bản tuần tự đạt ⇒ bỏ B2. Chỉ bản có B2 đạt ⇒ giữ, và **trước release phải xong** (`D-746` (4)): không mở được kết nối cho ngày đọc trước thì đọc lại ngày đó tuần tự và tắt đọc trước cho phần còn lại; mọi lỗi khác vẫn ném; hạn chờ ngắn hơn 15 s; truyền `CorrelationId` vào tác vụ. `arch` sửa §5.6 và ca (ix) trước, `be` làm sau. Ca pool đầy: `qa`, lát 8, xong. Lần đo ở lát 8 không thấy B2 làm `DurationMs` khác đi (testplan §26.3). Lát 8c (§5.7.4) bỏ B2: khi vào code thì `D-746` (3)(4) hết hiệu lực, và pool đầy không còn làm lượt chốt lỗi khi đang giữ khoá 3201. Còn lại phần nhỏ ngoài khoá: `DocTienHoan` mở kết nối thứ hai mỗi ngày. Không làm 8c thì giữ nguyên các việc trên |
| K12 | **Nợ của Sales: một đơn mang mã kênh lạ làm lượt tính ngày đó dừng với `0001`.** `DonHangAppService.TaoTuCheckoutAsync` nhận `ChannelCode` tự do, chỉ kiểm bắt buộc và độ dài (`DonHangDtos.cs:27-29`), rồi ghi thẳng vào đơn. Riêng sự kiện tạo đơn đã đủ gây lỗi, chưa cần có doanh thu (§5.5) | Báo cáo giữ nguyên cách ném, không đoán loại kênh. Chủ: Sales, từ chối mã không có trong danh mục khi tạo đơn, **trước release**. Đơn đã lỡ tạo: khai mã đó vào danh mục kênh rồi chạy lại |
| K13 | **Tiến trình `eCommerce.Web` không dựng được `IEnumerable<IBoGhiO>`.** Web nạp `ReportingApplicationModule` qua `eCommerceApplicationModule` nhưng không nạp `ChannelHubApplicationModule`, nên thiếu cài đặt của `IChannelDirectory` mà `BoGhiHieuSuatKenh` cần (qua `DocOKenh`). Mọi chỗ xin danh sách bộ ghi (`KhungLuotChay`, `ReportAdminAppService`) sẽ lỗi DI, kể cả cho phép chiếu khác. Suy từ đồ thị module, chưa chạy thử. Hôm nay chưa gặp: Web tắt worker (`eCommerceWebModule.cs:135-138`) và không gọi rebuild | Chủ: `WP-33`, **trước release**: thêm `ChannelHubApplicationModule` vào `[DependsOn]` của Web như đã làm với `Pricing`, `Promotions`, rồi khởi động Web thật và resolve danh sách bộ ghi. Lùi: bỏ dòng đó. Trước khi xong thì cấm gọi rebuild từ Web |
| K14 | **Tuổi tồn không lọc có thể vượt 30 giây khi lịch sử dài gấp đôi mức 181 ngày, tức khoảng một năm, ở lượt dữ liệu đầu tiên của tiến trình** (`D-763` (4), `D-764` (3)). Đây là suy ra; **lượt đầu ở 365 ngày chưa đo**. Số gốc, cũng là số lớn nhất, **21,2 giây**: 50.000 cặp × 181 ngày, bảng hai tenant 18,1 triệu dòng, lượt đầu của tiến trình, tải ngoài 43 %; riêng câu (b) 17,6 giây. Các lượt đã đo ở 365 ngày lớn nhất 11,7 giây, nên không được coi 21,2 giây là do độ dài lịch sử, cũng chưa biết lượt thường vượt 30 giây ở mức nào. Câu (b) quét cả bảng nên thời gian tăng theo số dòng; một câu quá 30 giây thì Npgsql huỷ, request lỗi.<br>**Chưa rõ nguyên nhân:** một lượt đầu tiến trình khác mất **18,8 giây** mà SQL trên bảng ảnh tồn chỉ 2,3 giây (bộ 181 ngày, chỉ tenant trống), cùng kiểu lượt 54,5 giây của lần đo đầu (testplan §31.2, §32.3) | Màn chỉ đọc: chậm không làm sai số. Lọc một SKU không bị. **Chặn release:** đo trên máy giống production, không loại đợt nào, gồm Đ1, Đ3 và **Đ4** (lượt đầu của tiến trình ở bộ 365 ngày, §11). Từ 30 giây: gọi DEC, phương án kế là index một phần (`D-763` (5)), cần migration. Không cắt lịch sử |
| K15 | **Đã trả ở lát 11 (`eb735709`).** Trước đó tệp tồn kho ghi kho bằng GUID, shop từ hai kho trở lên không đọc được tệp; số không sai | `D-766` (3), `D-767`: tệp có mã và tên kho (§6.3, §6.4). Không còn chặn release. Cột kho **trên màn** làm ở F1, API đã có |

**Công tắc:** `Reporting:BaoCaoTonKhoKenh` trong `ReportingOptions`, mặc định `true`. Đặt `false` và khởi động lại Host:

- L1, L2, L3 của `REP-003` không chạy; `POST /rebuild`, `resume` và `POST reconciliation` chỉ định phép chiếu 2, 3, 4 ⇒ `0013` (`D-741`). Đối chiếu bị chặn trước khi xin khoá: 0 dòng `RepRunLog`, dòng lệch đang mở không đổi. `GET drift` theo cùng luật (§6.4); job đếm chi tiết ngày (§8) nghỉ.
- **Lượt `Rebuild` có `Projection ≥ 2` đang `Queued`** (`D-738`, làm ở lát 4a): worker kết thúc lượt, không giữ `Queued`.
  - Đổi tenant, lấy khoá `report:rebuild` như lượt thường; bận ⇒ để nhịp sau. Rồi trong **một** UoW: khoá dòng lượt 3205, đọc lại dòng. Không còn `Queued` ⇒ thôi.
  - Hạn chờ khoá 3205 là `ChoKhoaGhiGiay` (mặc định 30 giây), như chủ lượt ở pha 1 (§3.2), vì worker đang giữ khoá Redis của lượt. Hết hạn ⇒ `eCommerce:Lock:0001`, bắt **ngoài** UoW vì giao dịch đã hỏng: không ghi gì, dòng vẫn `Queued`, log `Warning` kèm `runId`, cộng đúng 1 `lock_skipped_total{module=reporting}` (`REP-003-AQ7`, lát 4b), nhịp sau thử lại. Dòng không còn `Queued` thì không đếm.
  - Còn `Queued` ⇒ `BatDau` rồi kết thúc ngay: `WindowsDone = 0` ⇒ `ThatBai`; `WindowsDone > 0` ⇒ `MotPhan`, giữ `CheckpointDate`. `LastErrorCode = eCommerce:Reports:0013`. Không gọi bộ ghi. Log `Warning` một lần kèm `runId` và tên công tắc.
  - Lượt `BanHang`, `TonKho` phía sau vẫn chạy.
  - Bật lại công tắc: lượt `PartiallySucceeded` thì `resume`; lượt `Failed` chưa có checkpoint thì `POST /rebuild` với lý do **khác** (cùng lý do thì trả lại lượt cũ, `rep-001` §3.1).
- Đối chiếu mặc định và phép đếm lúc chốt kỳ chỉ còn `BanHang`, `TonKho`: chốt kỳ trở lại đúng như trước `WP-33`. Thời gian giữ khoá chỉ bớt phần của ba bộ so `REP-003`; `BanHang` vẫn so đủ, còn khoảng 37–38 s ở cỡ dữ liệu của testplan §26, suy từ số đo sau 8b (§5.7.1). **Sau `8c`:** chỉ danh sách phép chiếu trở lại như trước `WP-33`, **thứ tự chốt thì không**: `BanHang` vẫn so trước khoá, dưới khoá vẫn đọc dấu vân (fact, ô doanh thu) và hỏi sổ cái, nên vẫn có thể `409`. Muốn về cách chốt cũ thì revert commit 2 của `8c`.
- Dữ liệu để nguyên; API vẫn đọc được số cũ, kèm mốc độ mới cũ.
- Bước dọn lượt chết §4 **không** theo công tắc này.

**Lùi về bản code trước `WP-33`**, theo đúng thứ tự:

1. **Khi công tắc còn bật**, xử lý hết dòng lệch mở có `Projection ≥ 2`: rebuild rồi đối chiếu. Phải làm trước khi tắt, vì tắt rồi thì rebuild trả `0013` (`D-738` (5)). Còn dòng của kỳ đã chốt thì dừng, hỏi người.
2. Đặt công tắc `false`, khởi động lại Host. Worker kết thúc lượt còn `Queued`; bước dọn §4.1 kết thúc lượt `Running` không còn chủ.
3. Kiểm hai điều bằng câu đọc:
   - Không còn lượt `Queued`/`Running` có `Projection ≥ 2`. Còn mà lùi thì worker cũ rebuild nhầm doanh thu.
   - Không còn dòng lệch mở có `Projection ≥ 2`. Còn mà lùi thì bản cũ ném `0014` mãi, vì nó đếm mọi dòng mở mà không biết đóng dòng của phép chiếu lạ.
4. Đã tắt mà vẫn còn dòng lệch mở: bật lại công tắc, làm lại từ bước 1. Không bật lại được thì dừng, hỏi người.
5. Cả hai điều đạt thì mới triển khai bản cũ.

---

## 11. Đo & quan sát

| Đo gì | Ở đâu | Ngưỡng |
|---|---|---|
| Câu số dư đầu | Log `DurationMs`, số nhóm. Ở bộ NFR-013 đã qua mức `Warning`: tới 20,1 s lúc ghi ngày; lượt quét trước khoá khi cache lạnh tới 31,2 s (K3) | 10 s `Warning`; 30 s là hỏng |
| Một ngày 100.000 bút toán × 50.000 SKU | Ca tạm trên PostgreSQL thật, đường `POST rebuild` rồi worker. Lát 5b không đạt (316,9 s); sau 5c **đạt**, lớn nhất **23,7 s** (K9) | < 5 phút (NFR-002) |
| Giữ khoá lúc chốt kỳ | Log `DurationMs`, bốn phần, `PreLockBalanceMs`, `BalanceRescanned` (§5.6); cách đo dưới. Đủ ba phép chiếu: **không đạt**. Sau 8b lớn nhất **80,5 s** khi có dữ liệu bán, **34,2 s** khi không có (testplan §28); trước 8b 192,5 s (K5, §5.7). Sau 5c, chỉ có `TonKhoNgay`: 22,8 s khi máy rảnh, 39,8 s khi máy bận. **Sau `8c`:** bốn phần nằm ngoài `DurationMs`, `PreLockBalanceMs` bị bỏ; đọc thêm `PreLockCompareMs`, `CompareRounds`, `LockedFingerprintMs` (§5.7.4) | 30 s (NFR-013) |
| Độ trễ làn | `reporting_watermark_lag_seconds` | Kênh 900 s, tồn kho 100.800 s |
| Hết hạn chờ khoá lúc ghi ngày hoặc lập tập ngày | `lock_timeout_total{module=reporting}` | Có là xem |
| Bỏ nhịp vì khoá bận | `lock_skipped_total{module=reporting}` | Lặp nhiều nhịp liền là xem |
| Đơn huỷ/hoàn thiếu dòng lịch sử, mỗi đêm một lần ở L3 (`D-751`, §5.6) | `reporting_projection_failed_total{projection, reason=missing_history}`, cộng số đơn | > 0 ⇒ cảnh báo, không loại như `resolved` |
| Dòng chi tiết ngày quá hạn, chỉ khi `Reporting.DetailRetentionMonths` > 0 (`D-765` (6), §8) | `reporting_projection_failed_total{projection, reason=retention_dry_run}`, cộng số dòng đếm được. Khởi động lại Host thì đếm thêm một lần, metric cộng lặp | Không phải lỗi: cảnh báo **phải loại**, như `resolved` |
| `GET aging` không lọc (`D-762`, `D-763`) | Lát 9c, cách đo dưới. Sau khi gộp câu (`f4ff996e`): mọi lượt dưới 30 giây trên máy dev đang bận, lớn nhất **21,2 giây**; chưa có số đo lúc máy rảnh (testplan §32.3). Mức 1 giây: **không đạt**. Trước khi gộp: 29,5–35,3 s ở 365 ngày | 30 s cho **cả request**, điều kiện thời gian để đóng lát 9c; chưa phải kết luận cho release (K14). 1 s: nợ chờ người chọn trước release (`AQ13`); NFR-001 viết cho kỳ 30 ngày, không tự coi là đạt |

0 tên metric mới, 0 nhãn mới; `reason` thêm hai giá trị: `missing_history` (`D-751`), `retention_dry_run` (`D-765`).

**Cách đo NFR-013** (`qa`, lát 5b và 5c với `TonKhoNgay`; đo lại ở lát 8 khi đủ ba phép chiếu và trước release):

1. PostgreSQL 17 trong container, DB riêng của ca đo. Gieo 5 triệu bút toán, 50.000 (kho, SKU), 31 ngày snapshot đúng số, hai dòng giá vốn đã duyệt mỗi SKU (đổi giá giữa tháng). Rồi `ANALYZE`.
2. Gọi `ClosePeriodAsync` cho 31 ngày, mở lại kỳ, lặp ba lần. Lấy số **lớn nhất** của `DurationMs`, ghi kèm `BalanceMs`, `MovementMs`, `CostMs`, `ReadModelMs`, `PreLockBalanceMs`, `BalanceRescanned`. Có B2 thì `MovementMs`, `ReadModelMs` phần lớn là thời gian chờ (§5.6). **Sau `8c`** vẫn lấy `DurationMs` lớn nhất, ghi kèm các trường ở bảng log §5.7.4.
3. `EXPLAIN (ANALYZE, BUFFERS)` câu đọc giá vốn của một lô 2.000 SKU, để biết `CostMs` nằm ở DB hay ở bộ nhớ.
4. Cùng lúc, một giao dịch ghi khác chờ khoá 3201: ghi nó chờ bao lâu, có chạm hạn `ChoKhoaGhiGiay` không.

5. Ghi tải máy suốt lúc đo: CPU tổng, CPU theo tiến trình, hàng đợi đĩa.
6. **Từ lát 8:** gieo thêm dữ liệu bán. SRS không cho cỡ; `qa` chọn 2.400 đơn và 800 hoá đơn quầy mỗi ngày, mỗi chứng từ 3 dòng (testplan §26.1). Giữ nguyên cỡ này ở các lần đo sau để so được với nhau, tới khi người cho cỡ khác. Ghi thêm số entity trong change tracker lúc so xong và thời gian từng bộ so.

Từ 30 s trở lên ⇒ gọi DEC kèm bảng số. Ca này không chạy trong CI.

**Cách đo `GET aging`** (`qa`, lát 9c; PostgreSQL 17 trong container, `TenantId` trống như dữ liệu hôm nay, `ANALYZE` sau khi gieo; ca này không chạy trong CI):

1. Bộ 1: 50.000 cặp × 181 ngày. Bộ 2: 50.000 cặp × 365 ngày, ca xấu nhất là mọi cặp còn dư sau bốn nhóm đầu. Cách gieo: testplan §31.2, giữ nguyên để so được với lần đo đầu.
2. Gọi `GetAgingAsync` không lọc, lọc một kho, lọc một SKU. Kèm thời gian từng câu, `EXPLAIN (ANALYZE, BUFFERS)`, tỷ lệ dòng có nhập và tải máy.
3. Npgsql huỷ một câu sau 30 s: câu nào chạm mức đó thì request lỗi, tính là không đạt NFR-005.

**Lần đo đầu, `c4ba083f`, không lọc** (testplan §31.2; câu (c) còn chia lô):

| Bộ | Bảng chỉ có tenant trống | Bảng hai tenant |
|---|---|---|
| 1 | 2,4–3,4 s | 3,7–6,2 s, và một lượt **54,5 s** chưa giải thích được (SQL chỉ 8,1 s) |
| 2, xấu nhất | **29,5–35,3 s** | Tenant trống: **35,9 s** lượt lạnh, 13,9 s khi ấm |

Lọc một SKU khi ấm: dưới 0,1 s.

**Đo lại để đóng lát** (`D-763` (3), `D-764`), trên `f4ff996e`, không lọc, tenant trống. Số là giây cả request, lạnh / lớn nhất của ba lượt ấm (testplan [§32.3](../../tests/REP-003-testplan.md)):

| # | Bộ | Bảng | Số lượt | Kết quả | Tải ngoài trung bình |
|---|---|---|---|---|---|
| **Đ1** | 2, xấu nhất | Chỉ tenant trống | Ba đợt, mỗi đợt một lượt lạnh và ba lượt ấm | 10,4 / 8,5; 6,2 / 6,4; 4,3 / 7,2 | 39 %; 32 %; 30 % |
| **Đ2** | 2, xấu nhất | Hai tenant | Một đợt như trên | 7,9 / 5,0 | 23 % |
| **Đ3** | 1 | Hai tenant | Lượt dữ liệu **đầu tiên của tiến trình**, ngay sau khi dựng index; chạy ở hai tiến trình | 11,1 / 6,6; **21,2** / 6,0 | 60 %; 43 % |

- **Kết quả: mọi lượt dưới 30 giây trên máy dev đang bận, lớn nhất 21,2 giây; chưa có số đo lúc máy rảnh.** Lọc một SKU khi ấm lớn nhất 45 ms. Điều kiện **thời gian** để đóng lát (mọi lượt Đ1–Đ3 dưới 30 s, lọc một SKU khi ấm dưới 1 s) đạt, không cần đo lại. Không loại đợt nào (`D-764` (1)).
- 21,2 giây nằm trong khoảng 15 tới dưới 30 giây nên có rủi ro K14 (§10).
- Ca kèm: ngày `D − 1` lớn nhất 11,7 giây, lọc một kho lớn nhất 3,0 giây. Bộ 1 chỉ tenant trống, không lọc: khi ấm 3,2–3,7 giây, một lượt lạnh 18,8 giây (K14).
- Đo lại lần sau: không bỏ lượt nào vì "bất thường"; loại đợt vì tải máy chỉ theo luật dưới đây.
- Có lượt từ 30 s: dừng, ghi riêng thời gian SQL, GC, RAM trống, gọi DEC. Phương án kế là index một phần (`D-763` (5)), không thử thêm kiểu chia lô. Không tự thêm index, không cắt lịch sử, không nới ngưỡng.

**Loại một đợt đo** (`D-745` (6), áp từ lần đo sau lát 5c; `D-764` (2) làm rõ):

- Chỉ **được** loại, không bắt buộc, khi CPU của các tiến trình ngoài lượt đo trung bình trên **20 %** trong lúc giữ khoá (với `GET aging`: trong lúc đo đợt đó). Xét theo tệp ghi tải, không xét theo `DurationMs`. Đợt từ 20 % trở xuống luôn phải tính.
- Trong một lần đo, các đợt trên 20 % phải xử lý **giống nhau**: tính hết hoặc loại hết. Cấm giữ đợt bận đạt mà loại đợt bận hỏng. Loại hết mà không còn đợt nào thì **chưa có kết quả**, phải đo lại.
- Đợt bị loại vẫn ghi đủ số, ngay cạnh số chính thức. Mọi đợt còn lại đều tính; lấy số lớn nhất.
- **Lần đo trước release không được loại đợt nào vì máy bận.** Lần đó trên máy giống production và gồm cả `GET aging`: Đ1 và lượt dữ liệu đầu tiên của tiến trình (Đ3) (`D-764` (5)), thêm **Đ4**: như Đ3 (hai tenant, chạy ở hai tiến trình) nhưng dùng bộ 2, 365 ngày. Đ4 chưa đo lần nào; ngưỡng vẫn là 30 giây cho cả request, không cần cho việc đóng lát 9c.

**Hai lần đo của `D-745` (7), `D-746` (3), chặn release.** Lần ở lát 8 đã xong; lần trước release còn nợ. `qa` đo; mỗi lần chạy **xen kẽ** bản có B2 và bản tuần tự trên cùng máy. Bản tuần tự dựng bộ so không có `IServiceScopeFactory` (§5.6), không sửa code sản phẩm.

| Lần | Điều kiện | Dùng để |
|---|---|---|
| Lát 8 | Đủ ba phép chiếu, cách đo như trên | **Xong 31/12/2026, không đạt cả hai bản** (testplan §26): có B2 lớn nhất 192,5 s, tuần tự 191,6 s, trung bình 174,2 và 174,9 s. Chỉ một đợt, chưa đảo thứ tự. Phương án: §5.7 |
| Trước release | Host và PostgreSQL cấu hình giống production, `fsync` bật, có tải nền thường ngày. Chủ dự án cấp máy; chưa có máy thì nợ còn mở | Tuần tự **đạt** ⇒ bỏ B2. Tuần tự không đạt mà có B2 đạt ⇒ giữ B2 và làm xong K11. Cả hai không đạt ⇒ gọi DEC. **Sau `8c`** không còn B2 để so: chỉ đo một bản, cùng điều kiện; `DurationMs` lớn nhất dưới 30 s là đạt, từ 30 s thì gọi DEC (`D-755` (8) cho `D-746` (3)(4) hết hiệu lực). Lần đo này phải có lượt ghi báo cáo chạy cùng lúc, và ghi riêng lượt cache lạnh của câu dấu vân, vì hai trường hợp đó chưa đo (§5.7.4) |

**Lần đo sau 8b** (testplan §28) là lần đo của `D-754` (4), không thay lần nào trong bảng trên: chỉ chạy bản có B2, trên máy dev. Tải ngoài cả đợt khoảng 18 % nên đợt được tính. Riêng bộ không có dữ liệu bán là khoảng 27 %, nên 34,2 s là số bất lợi; muốn biết bộ đó có đạt khi máy rảnh thì phải đo lại. Kết luận không đạt không phụ thuộc việc này.

**Đọc số đo của 5b, 5c thế nào** (testplan §12.4, §20.5): `fsync` và `synchronous_commit` tắt nên ghi và commit nhanh hơn production; workstation GC, không phải Host thật; một máy 4 nhân, một tenant; mỗi số NFR-002 là một lượt; chưa có `VongQuay`, `HieuSuatKenh`. Các đợt cùng một bản code lệch nhau nhiều hơn mức B2 bớt được, nên so hai bản phải đo xen kẽ.

---

## 12. docDeviation — chỗ SRS `rep-003` phải khớp

Trước lượt ký phần chênh. Không mục nào đổi công thức tiền đã ký.

### 12.1 V1–V25 — đã áp ở SRS v0.10

Giữ làm dấu vết: cột "Đang ghi" là v0.9. V12, V14, V15 có phần được §12.2 thay.

| # | Mục SRS | Đang ghi | Sửa thành |
|---|---|---|---|
| V1 | §4.2 (3)(4), §5.2 `BusinessDate`, §6.1 `OrderFact`, §8.2 #9 #11 #13, §12, §14.4, Q21, TC-45 (v) | Ngày nhóm tiền so `ClosedAtUtc` | Theo `D-720`: tập đơn và ngày từ fact `DonHang`; ngày đích gồm cả ngày hết fact |
| V2 | §5.2 `ClosingReserved`/`ClosingAvailable`, §6.1, §12, Q22 | Chờ `Q22` | Theo `D-721`: cộng dồn sổ cái; bút toán lùi ngày; số âm ⇒ `0006`, lượt lỗi |
| V3 | §0.1 D3, §6.1 (port + ghi chú DI), §14.4, §15.3 #1 | Reporting khai port, app cài | Module nguồn khai và cài (§2 R1); riêng cổng thuế giữ chiều cũ. Bỏ `ReportingFactQuery`, `IInventoryFactReader`, `IOrderFactReader` |
| V4 | §5.2 `TenantId` của `RptInventoryDailySnapshots`; index bảng kênh | `NOT NULL`; chỉ bảng kênh `NULLS NOT DISTINCT` | `NULL` được; cả ba UNIQUE `NULLS NOT DISTINCT` (§7.2) |
| V5 | §5.2 bảng index | `(TenantId, BusinessDate)` của bảng ngày | Bỏ, trùng đầu UNIQUE |
| V6 | §5.2, §11 "Bảng tạo mới", §0.1 D7 "0 cột" | Ba bảng | Thêm `RptLaneMarks` và cột `RepRunLogs.AttemptNo`; bốn index ở Inventory, Sales |
| V7 | §8.2 #1 #4 + bảng khoá, §1 Basic 1, §4.1, §12, TC-06 | Dùng chung `report:tong-hop`; có `report:turnover`, `report:channel` | `report:aggregate:{tenant}:{projection}` (§3.1); bỏ hai khoá kia |
| V8 | §12 thứ tự trong UoW ngày | (1)–(7) | Thêm bước (0) khoá dòng lượt và kiểm còn là chủ |
| V9 | §12 "đọc nguồn sau khi giữ khoá" | Mọi số đọc sau khoá | Số dư đầu được giữ qua các ngày của một lượt, kiểm lại dưới khoá (§5.3) |
| V10 | §12 hàng `D-719`, §6.2 mã lỗi | Tên `LastErrorCode` để trống; `resume` khi có lượt khác chưa nói | `LuotMatChu`; `resume` ⇒ `409 Lock:0001`. `rep-001` §3.1 sửa cùng |
| V11 | §3 R5, R6 | R6 rollup: số kỳ | Số ngày, ngày D ghi kỳ có `PeriodEnd = D`; R5 thêm chặn `ToDate ≥ hôm nay`; thêm R9, R10 (§5.1) |
| V12 | §4.2 (1), §8.2 #9 | Tập ngày: xác nhận, tạo, huỷ/hoàn | Thêm hoàn tiền, đổi đối soát COD, kỳ vừa chốt/mở lại |
| V13 | §4.2 (2), §13 gauge | Lưu mốc giờ L2 chỉ là tối ưu | Bắt buộc, để không mất sự kiện khi job nghỉ quá `LookbackNgay` |
| V14 | §5.2 `CancelledOrders`/`ReturnedOrders`, `RefundAmount` | Ánh xạ trục để trống; "phiếu trả thuộc ngày nghiệp vụ" | Bảng ánh xạ và luật ngày hoàn tiền ở §5.5 |
| V15 | §5.2 `RptInventoryTurnover`; D-578 "mọi ngày ≤ hôm nay" | Tuần không nói bắt đầu thứ mấy; bộ so phải so được hôm nay | Tuần từ thứ Hai; `TonKhoNgay`, `VongQuay` hôm nay `KhongSoDuoc` (ngày chưa hết, kỳ cũng không chốt được tới hôm nay, `D-712`) |
| V16 | §9 Setting | `Reporting:ChannelIntradayDelayMinutes`, `Reporting:PhuongPhapGiaVon` | Bỏ khoá thứ nhất (dùng `Reporting.NhipJobPhut`), thêm `Reporting.KenhTrongNgay`; khoá thứ hai ghi rõ là của Pricing |
| V17 | §12 "Redis chết ⇒ job tiếp tục" | Job chạy tiếp | Redis lỗi lúc xin khoá ⇒ bỏ nhịp + `Error`, nhịp sau thử lại; Redis mất **giữa** lượt mới là ca khoá DB lo. Suy từ code, chưa đo |
| V18 | §11 Rollback | Xoá ba bảng | Lùi bằng công tắc (§10); không `Down` |
| V19 | §5.2 `OpeningQty` bảng ngày; `OpeningQty` vòng quay; §12 | "= `ClosingQty` ngày trước" | `D-722`: = tổng sổ cái trước đầu ngày; bằng tồn cuối ngày trước, **trừ** ngày mở đầu tiên sau kỳ chốt có bút toán lùi. Vòng quay chép cả số lượng lẫn giá trị đầu kỳ từ dòng đã chốt nên có thể khác bảng ngày |
| V20 | §6.2 hàng `0011`, §8.2 #8, §12 "Ghi ngày thuộc kỳ `DaChot`", TC-42, TC-45 nếu có vế rollup | Rollup có **một** ngày giao kỳ `DaChot` ⇒ `0011`; một UoW một kỳ, khoá theo `periodStart` | `D-723` (1)(2): `0011` khi và chỉ khi `PeriodEnd` thuộc kỳ `DaChot`; ô, khoá, lệnh xoá, ngày rebuild theo `PeriodEnd`; một UoW cho mọi kỳ cùng `PeriodEnd` |
| V21 | §12 đối chiếu, "Kỳ chưa được tổng hợp"; §10 | Chưa nói kỳ thiếu dòng vòng quay, kỳ đang chạy | `D-723` (3)(4): kỳ đã kết thúc thiếu dòng ⇒ lệch `SoDong` ⇒ `0014`; kỳ đang chạy ⇒ rỗng + "kỳ chưa kết thúc, có số từ ngày …" |
| V22 | §5.2 `CogsAmount`/`CostMissing`, §6.1 DTO vòng quay, §10, §12 "Thiếu giá vốn" | `CostMissing` chỉ do thiếu giá vốn; nhãn "chưa có giá vốn" | `D-724`: thêm nguyên nhân fact trống kho; trường `FactLinesWithoutWarehouse`; nhãn "chưa biết đơn xuất từ kho nào" |
| V23 | §6.1 `GetAgingAsync`, §6.2, §10 | Năm nhóm, không có công thức | `D-725`: công thức, nhóm "không rõ tuổi", câu "tính theo từng kho"; ghi rõ là định nghĩa mới, người có quyền không ký riêng |
| V24 | §5.2 `CodUnreconciled`, §12 "COD chưa đối soát" | "COD chưa đối soát" | `D-726`: điều kiện bật; bộ so không so cờ; ô kỳ chốt giữ cờ như lúc chốt |
| V25 | §14.1 (bảng ca) | Chưa có ca | Thêm ca ở vế ⑥ của `D-720`…`D-726` |

### 12.2 V26–V35 — đã áp ở SRS v0.11

Giữ làm dấu vết: cột "Đang ghi" là v0.10. Phần runbook giá vốn của V29, V35 được §12.3 thay.

| # | Mục SRS | Đang ghi | Sửa thành |
|---|---|---|---|
| V26 | §4.2 (3)(4), §8.2 #9 #11 #12, §12 "Ghi ngày thuộc kỳ `DaChot`" và "Sự kiện L2 đến muộn" | Ngày dời mà cũng `DaChot` ⇒ `0011`, không xét mốc với lần chốt của kỳ đó; sự kiện mốc `≤ ClosedAtUtc` "bỏ khỏi tập ô" | Bảng năm ca của §5.5: ngày dời thuộc K2 đã chốt, mốc `≤` giờ chốt K2 ⇒ thuộc ảnh chốt K2, không ghi, không `0011`; chỉ mốc lớn hơn mới `0011`. Tính ô và bộ so **vẫn đếm** sự kiện thuộc ảnh chốt vào ngày đích; chỉ lúc lập tập ngày mới bỏ |
| V27 | §4.2 (4), §8.2 #11, §12 "Mở lại rồi chốt lại kỳ" | L3 bắt sự kiện commit trễ, chưa nói bằng cách nào khi ngày gốc cũ hơn lookback; chưa nói ca ngày dời nằm trong kỳ khác đã chốt | L3 so thêm ngày của mọi sự kiện thuộc ảnh chốt nằm trong cửa sổ đọc (tập `ChiSo`). Mở lại K mà ngày dời thuộc K2 đã chốt ⇒ dòng lệch mở ở K2, muốn hết thì mở lại K2 |
| V28 | BR-011, §4.2 (1)(c) và (3), §5.2 `RefundAmount`, §15.4 A#7, TC-16 | Ngày và mốc của `OrdRefunds` | `D-729` (1)(2)(6): lúc hệ thống ghi nhận thành công; hoàn qua cổng lấy từ dòng lịch sử; ghép lệch ⇒ `0005`. TC-16 thêm `D-729` ⑥ (i)–(v), đổi tên trạng thái `Pending` của lần hoàn thành `Processing` |
| V29 | BR-008, NFR-004, §5.2 `InventoryValueAmount`, §12 "Thiếu giá vốn" và "Đối chiếu lệch", §10 nhãn thiếu giá vốn, §15.1 Q24, §15.4 | Không nói giá trị tồn có được so không; không nói giá vốn duyệt muộn phải tính lại | `D-728`: có so, lệch thì `0014`; hai vế trống là khớp, một vế trống là lệch với `Delta` trống; chuỗi rebuild ở §7.3; giới hạn của đối chiếu đêm; kỳ đã chốt không đổi số; nhãn thêm "đã duyệt giá vốn thì cần tính lại báo cáo"; một dòng cho người ký; `Q24` `Closed` |
| V30 | §12 đối chiếu; V15 | Chỉ `TonKhoNgay`, `VongQuay` không so được hôm nay | Cả ba phép chiếu: hôm nay là `KhongSoDuoc`. L3 chỉ so tới hôm qua |
| V31 | BR-008, §12 "Đối chiếu lệch", §13 log | Không nói trần | Mỗi lượt đối chiếu, mỗi ngày ghi tối đa 200 dòng lệch **mới** mỗi loại; lượt sau ghi tiếp: 500 lệch cùng loại, đối chiếu ba lần ⇒ 200, 400, 500 dòng mở. Tổng thật ở log `Warning`; vẫn chặn chốt kỳ; dòng còn lệch không bị đóng. Chữ "mỗi lượt" áp ở SRS v0.18 (`REP-003-Q28`) |
| V32 | §4.2 bảng làn, §13 | L3 "sau L1/L2", chưa có điều kiện chạy lại | Điều kiện, số lần thử và khoá của L3 (§5.6); log chốt kỳ tách bốn phần; cách đo NFR-013 (§11) |
| V33 | §5.2 `LastAggregatedAtUtc` bảng kênh, §6.1 DTO kênh, §12 "Vòng đời dòng `RepRunLog`" | Mỗi nhịp L2 có việc thì ghi ô và một dòng lượt | Ngày có số giống hệt thì không ghi, không tạo dòng lượt (`D-686`); độ mới của kênh lấy từ `RptLaneMarks.LastSuccessAtUtc` |
| V34 | §6.2 `Lock:0001`, §12 vòng đời lượt | Hai `POST /rebuild` đồng thời chưa có ca; chưa nói hết hạn khoá dòng lượt 3205 | TC-07 thêm vế (e) hai lời gọi đồng thời; hạn chờ 3205 và cách xử lý theo pha (§3.2, §4.1) |
| V35 | TC-45, TC-08, TC-58 | Chưa có ca | TC-45 thêm bốn ca kỳ chốt (§9.1); TC-08 thêm `D-728` ⑥ (i)–(iv); §11 (runbook) thêm bảng "đã xảy ra gì thì rebuild gì" của §7.3 |

### 12.3 V36 — đã áp ở SRS v0.13

| # | Mục SRS | Đang ghi | Sửa thành |
|---|---|---|---|
| V36 | §11 "Runbook", §12 "Duyệt hoặc đổi giá vốn sau khi đã tính", §15.4 A#10 | Duyệt và đổi giá vốn dùng chung một chuỗi rebuild; quên bước nào cũng gặp `0014`, không mất số | Theo §7.3: tách "duyệt lần đầu" và "đổi giá đã duyệt"; quên `BanHang` thì vẫn chốt được với giá vốn trống, nên phải đọc `costMissingCount` trước khi chốt; đổi giá thì giá vốn hàng bán và lãi gộp giữ giá đã chụp |

---

## 13. Câu hỏi

DEC tạm chốt tám câu đầu ngày 28/12/2026. Người ký ngày 29/12/2026: phần chênh SRS và G2 (`D-732`), tuổi tồn (`D-733`). AQ9, AQ10, AQ11 chốt ngày 31/12/2026, `AQ12` (1)(2)(3) cũng vậy. **Còn mở: `AQ12` (4)** (`D-756`) và **`AQ13`** (`D-763` (5)), đều chờ người; `D-740` chờ người ký trước release.

| # | Câu hỏi | Chốt | Áp ở |
|---|---|---|---|
| **AQ1** | Bút toán lùi vào kỳ đã chốt: nối tồn đầu ngày mở thế nào? | `D-722`: theo sổ cái, ô kỳ chốt đứng yên, chỗ hở là dòng lệch mở | §5.3, §5.4, §5.6 |
| **AQ2** | Cổng kỳ chốt của dòng vòng quay khi kỳ dài hơn kỳ chốt | `D-723`: xét `PeriodEnd`; ô, khoá, lệnh xoá theo `PeriodEnd`; thiếu dòng là lệch | §3.2, §5.1, §5.4, §5.6, §9.3 |
| **AQ3** | Kỳ đang chạy có dòng vòng quay không? | `D-723` (4): không | §5.1, §5.4, §6.4 |
| **AQ4** | Fact không có kho | `D-724`: mọi dòng kho của SKU là `CostMissing`, nhãn thiếu kho. Đường ghi kho của đơn: `D-727`, chờ người chọn WP | §5.4, §6.4, §10 K1 |
| **AQ5** | Công thức tuổi tồn | `D-725`: phân cho lần nhập gần nhất trước, nhóm "không rõ tuổi". Đầu vào, kết quả, ngày thiếu ảnh, cách đọc: `D-762` (TẠM CHỐT, 01/01/2027, gồm `REP-003-Q36`); cách đọc (b), (c) thay bằng câu gộp của `D-763` (TẠM CHỐT, đã code ở `f4ff996e`) | §6.4, §9.1 lát 9c, F2b, §11 |
| **AQ6** | `CodUnreconciled` bật khi nào? | `D-726`: `CodAmount` khác `0` hoặc trống, và chưa đối soát xong; bộ so không so | §5.5, §5.6 |
| **Q24** (docreview #4) | Đối chiếu có so giá trị tồn không? | `D-728`: có, lệch thì chặn chốt kỳ; hai vế trống là khớp | §5.3, §5.6, §7.3, §10 K5, §11 |
| docreview #2 | Ngày của tiền hoàn | `D-729`: lúc hệ thống ghi nhận thành công | §5.5, §6.3 |
| **AQ7** (`N325`) | Nhánh `D-738` hết hạn khoá 3205 có cộng `lock_skipped_total` không? | **Có**, đúng 1, giữ log `Warning`; dòng không còn `Queued` thì không đếm. DEC trả lời `TIEN_LE` theo `D-732`, `D-737` (30/12/2026, `N326`), không cần dòng `D-xx` mới | §10, §9.1 lát 4b |
| **AQ8** (`N326`) | L1 bắt đầu trong khung mà qua 05:00 chưa xong thì chạy hết hay dừng ở ranh giới ngày? | `D-740`: chạy hết, `Warning` khi xong sau 05:00; sau 05:00 không bắt đầu lượt mới; "đêm nay đã xong" theo `ReadThroughUtc` | §5.2, §5.3, §5.6, §9.1 lát 4b và 5, §10 K4 |
| **AQ9** (`N332`) | Khoản hoàn thành công mà cổng không đọc được phiếu trả: bỏ qua kèm `Warning`, hay báo lỗi? | `D-749`: báo lỗi. Cổng vẫn trả dòng với hai mốc trống, Reporting ném `0005`. `D-750`: không đọc được đơn cũng vậy | §5.5, §6.3, §9.1 lát 7a và 7b, §10 K8 |
| **AQ10** (`N332`) | Đơn huỷ/hoàn thiếu dòng lịch sử: metric tên gì, đếm đơn tạo trong khoảng nào? SRS chỉ ghi "metric", và không cho thêm tên mới (NFR-010, TC-22) | `D-751`: `reporting_projection_failed_total` với `reason=missing_history`; đếm một lần mỗi đêm ở L3, trên đơn tạo trong ít nhất 30 ngày gần nhất; không đếm ở L2 | §5.6, §9.1 lát 7b, §11 |
| **AQ12** (`N335`) | NFR-013 không đạt khi đủ ba phép chiếu (163,9–192,5 s): sửa theo hướng nào, và 9a, 9b, 9c, 10 có đi tiếp không? | (1) `D-754`: làm 8b ngay, 9a–10 đi tiếp, chỉ chặn phát hành. (2)(3) `D-755`: cho so trước khoá 3201, dưới khoá xác nhận dấu vân, có gì đổi ⇒ `409`; nhận khoảng hở nguồn như nay; người ký trước merge `main`. Đo sau 8b: vẫn không đạt (80,5 s); câu dấu vân đạt (1,39 s). **(4) mở, người chọn** (`D-756`): giữ hay nới ngưỡng 30 s, cỡ dữ liệu bán chuẩn, chốt theo tuần | §5.7, §9.1 lát 8b và 8c, §10 K5 |
| **AQ11** (`N334`) | Ảnh tồn bắt đầu giữa kỳ, `OpeningQty` ngày đầu có ảnh bằng `0`: giá trị đầu kỳ là `0` hay chưa biết? | `D-753`: chưa biết ⇒ `CostMissing`, nếu cặp có ảnh từ đúng ngày ảnh bắt đầu và tenant đã có hàng trước ngày đó; cặp xuất hiện sau là hàng mới, giá trị `0` | §5.4, §9.1 lát 8 |
| **AQ13** (`N338`) | Màn tuổi tồn không lọc phải dưới mấy giây? Sau khi gộp câu, 181 ngày, chỉ tenant trống, khi ấm vẫn 3,2–3,7 s (trước khi gộp 2,4–3,4 s) | **Mở, người chọn trước release** (`D-763` (5), SRS §15.4 #18): **(A)** mức riêng cho màn này, ví dụ 5 s, DEC nghiêng về đây; **(B)** giữ 1 s và thêm index một phần chỉ gồm dòng có nhập, cần migration, chưa đo có đạt không. Chặn release, không chặn đóng lát 9c | §9.1 lát 9c, §11 |
| **AQ14** (`N340`) | Ô lọc kho của màn `report/turnover` lấy danh sách kho từ đâu, khi người xem báo cáo có thể không có quyền kho? | `D-767` (TẠM CHỐT, 01/01/2027, đã code ở `eb735709`; người xem lại trước release): một `GET` danh sách kho ở Reporting, đòi `Reports.InventoryTurnover`, gồm kho đã ngừng; cùng danh sách cho cột kho. Không gọi `/api/app/warehouse`, không nới quyền kho | §6.3, §6.4, §9.1 lát 11, §9.2 |
| **AQ15** (`N341`) | Lát 8c: `D-755` ⑥ (ix) đòi mọi ca chốt kỳ cũ vẫn xanh, trái với (vii) và việc bỏ B2. Được đổi ca nào? | `D-768` (TẠM CHỐT, 02/01/2027): đúng danh sách đích danh; ca B2 chỉ được bỏ khi số ca từng bộ không giảm | §5.7.4, §9.1 lát 8c |
| **AQ16** (`N341`) | Lát 8c: `BoNapDon` tra ngày fact của đơn ở mọi ngày, kể cả ngoài kỳ đang chốt. Bất biến của `D-755` (1) nói "mọi ô đã đọc". Phần ngoài khoảng có phải lấy dấu vân không? | `D-769` (TẠM CHỐT, 02/01/2027): không. Ngày ngoài khoảng chỉ đổi kết quả khi thuộc kỳ đã chốt, nên canh bằng danh sách kỳ, so cả `Id` lẫn `ChotLucUtc` | §5.7.4, §9.1 lát 8c |
| **AQ17** (`N341`) | Lát 8c: hai ca ở `D-768` (1), I `D744_viii_log_BalanceRescanned_…` nhánh `true` và U `B1_quet_lai_thi_log_…`, phải "giữ khẳng định cũ" sau khi bấm lại, trong đó có `BalanceRescanned = true`. Bấm lại thì so một vòng, không đọc lại số dư, nên trường này là `false` | `D-769` (TẠM CHỐT, 02/01/2027): giữ trường với nghĩa mới, hai ca đó chỉ đổi riêng vế này sang `false`, thêm hai ca unit (A), (B) | §5.7.4, §9.1 lát 8c |
| **AQ18** (`N342`) | Lát 8c: ca U `B1_DurationMs_va_BalanceMs_khong_gom_luot_quet_truoc` có khẳng định `BalanceMs < PreLockBalanceMs` đã hết nghĩa, và tên ca nói ngược thiết kế mới. Được đổi tên và thay khẳng định không? | `D-770` (TẠM CHỐT, 02/01/2027; xem lại trước release và merge `main`, cùng `D-768`): được. Tên mới `B1_DurationMs_khong_gom_phan_so_truoc_khoa`; ba khẳng định thay một đổi một, riêng `:683` là `DurationMs < BalanceMs`. Hai dòng `NFR013_log_chot_ky_xong__…` nhận như bảng | §5.7.4 |

---

## 14. Tự kiểm

- Mỗi hợp đồng mới có bên gọi thật (§6.1); mỗi bảng có module chủ và đường lùi (§7).
- Chiều phụ thuộc: không module nguồn nào tham chiếu Reporting; Reporting không tham chiếu app (§2).
- Đã đọc code thật cho mọi `file:dòng`; ba chỗ là suy luận và ghi rõ: hành vi khi Redis lỗi (V17), ngưỡng 15 triệu bút toán (K3, suy từ số đo 5 triệu), khả năng cạn pool ở production (K11).
- Không endpoint hay trường NCC nào được giả định.

## 15. Lịch sử

| Phiên bản | Ngày | Thay đổi |
|---|---|---|
| v0.1 | 28/12/2026 | Bản đầu (`N322`, `W33-1`): khoá và lượt chết (`D-719`), nguồn nhóm tiền (`D-720`), cộng dồn sổ cái (`D-721`), hai migration, 14 lát BE, 4 lát FE, 18 docDeviation, 6 câu mở |
| v0.2 | 28/12/2026 | Áp `D-722`…`D-727` (`N322`): ô `VongQuay` theo `PeriodEnd`; thiếu dòng vòng quay là lệch; nhãn thiếu kho; tuổi tồn tách thành lát 9c, F2b; bộ so bỏ `CodUnreconciled`; thêm V19–V25; đóng AQ1–AQ6. Schema không đổi so với v0.1 |
| v0.3 | 28/12/2026 | Sửa theo docreview vòng 1 (2 P1, 4 P2, 9 P3), P2 #3 của docreview SRS, `D-728`, `D-729` (`N322`): `NgayDemSuKien` trả ngày kèm cờ, so mốc với cả kỳ của ngày dời; bộ so đếm sự kiện thuộc ảnh chốt; tập `ChiSo` cho L3; tiền hoàn theo lúc thành công; so giá trị tồn, tra giá vốn theo lô, cách đo NFR-013; L3 chỉ tới hôm qua; hai `POST /rebuild` đồng thời; hạn chờ 3205; bỏ ngày giống hệt; thêm V26–V35. Schema không đổi |
| v0.4 | 29/12/2026 | Sửa theo docreview vòng 2, #1–#4 (`N322`): runbook giá vốn §7.3 tách "duyệt lần đầu" và "đổi giá đã duyệt", nói rõ quên rebuild `BanHang` thì vẫn chốt được; giao lát cho cột tiền hoàn (`D-731`, TC-59) và TC-58 (iii)–(v); khớp SRS v0.12; thêm V36. Hợp đồng, schema, công thức không đổi |
| v0.5 | 29/12/2026 | `N325`, `W33-2`: áp `D-738` (§9.1 lát 4a, §10: lượt `Queued` khi công tắc tắt, thứ tự lùi bản) và `D-739` (§5.1 R5, §9.1 lát 7a). Ghi theo code: §4.4 chia bước giữa khung và bộ ghi, §9.1 hành vi tạm sau lát 2. Sửa theo docreview SRS vòng 10 (#1, #3, #4, #6–#8): 9c, F2b không còn chờ chữ ký (`D-733`); hạn chờ 3205 của nhánh `D-738`; giao lát cho `D-737` (4b) và TC-46 (i) (4a). Chữ ký hợp đồng, schema, công thức không đổi |
| v0.6 | 30/12/2026 | `N326`, `W33-2`, trước code lát 4b: chỗ phát `lock_skipped_total`, `lock_timeout_total` (§3.2, §10; đóng `AQ7`); làn chèn dòng lượt trong pha 1 (§4.4); các bước một nhịp L1 (§5.2, §5.3); hành vi tạm đã hết từ 4a (§9.1); rủi ro K9 theo số đo NFR-002; mở `AQ8`. Hợp đồng liên module, schema, công thức không đổi; 4b không có migration |
| v0.7 | 30/12/2026 | `N326`, `W33-2`, trước code lát 4b: áp `D-740`, đóng `AQ8`; khớp SRS v0.15. Khung giờ chỉ chặn lúc bắt đầu, `hanKhung` tính một lần đầu nhịp; "đêm nay đã xong" theo `ReadThroughUtc`; hai log `Warning` (§5.2, §5.3). L3 xét đêm theo giờ bắt đầu, suy ra từ `D-740` (4) (§5.6). Test thêm ở lát 4b, 5 (§9.1); K4 (§10). Hợp đồng, schema, công thức không đổi |
| v0.8 | 30/12/2026 | `N327`, `W33-2`, trước code lát 4b: chốt docreview vòng 11 #3–#7 (§5.3, §9.1). Kiểm `hanKhung` lần hai ngay trước pha 1; `Warning` gộp chỉ đếm tenant chưa chạy vì hết khung; lỗi trước pha 1 ghi đúng một dòng `Failed` theo `D-271`, `D-275` (khác đề xuất "0 dòng" của docreview #6); tenant không có bút toán: chấp nhận tập 30 ngày mỗi đêm; năm ca test thêm, có `lock_timeout_total`. Hợp đồng, schema, công thức không đổi; 4b vẫn không migration |
| v0.9 | 30/12/2026 | `N328`, `W33-2`: chỉ làm rõ log khi chủ lượt hết hạn khoá (§3.2, bảng theo pha), khớp SRS v0.17. Pha 2: L1/L2 log `Warning`, rebuild log `Error`, đều kèm `LockKey` (`REP-003-Q26`, theo `D-579` (3)). Pha 3: log `Error` kèm `LockKey` (`REP-003-Q27`, theo `D-732`). Hợp đồng, schema, công thức không đổi |
| v0.10 | 30/12/2026 | `N328`, `W33-2`, khớp SRS v0.18. Trần 200 dòng lệch mới tính theo **lượt** đối chiếu (`REP-003-Q28`): §5.6, §9.1, V31. Áp `D-741`: công tắc tắt thì đối chiếu chỉ định phép chiếu `REP-003` ⇒ `0013` (§10, bảng "Hành vi tạm" §9.1). Lát 5 cắt thành 5a và 5b, chia test theo từng lát (§9.1). DTO, schema, công thức không đổi |
| v0.11 | 30/12/2026 | `N329`, `W33-2`, lát 5b, khớp SRS v0.19. §5.6: hết hạn khoá 3203 khi chưa so ngày nào là bỏ nhịp; "ngày làn vừa ghi" không gồm rebuild; định nghĩa bút toán lùi chạm kỳ chốt; cách nhận biết và lý do của lượt đêm; log lệch mới gộp theo `D-742`. Ghi theo code: cửa sổ đọc của L3, trần 62.000 mục khi tra giá vốn. §7.3: trường hợp hở của kỳ chốt chưa từng so `TonKhoNgay`. Hợp đồng, schema, công thức không đổi |
| v0.12 | 30/12/2026 | `N329`, `W33-2`: áp `D-743` sau số đo của lát 5b (NFR-013, NFR-002 không đạt). §9.1: thêm lát 5c (đo tách phần rồi mới sửa, bốn ca test, điều kiện đóng); 5b chưa đóng; 7b và 8 chờ 5c đạt; điểm dừng an toàn sau lát 5 là sau 5c. §10 K4, K5, K9 và §11 ghi số đo mới kèm giới hạn. Hợp đồng, schema, công thức không đổi; 5c không có migration |
| v0.13 | 30/12/2026 | `N330`, `W33-2`, trước code bước 2 của lát 5c: áp `D-744` theo số đo tách phần. §5.3: cổng chèn lô `ICongGhiAnhTon`, `ChenLo`, sự kiện entity bị bỏ qua chỉ cho bảng ảnh tồn. §5.6: bậc A (có cổng đọc `ICongDocAnhTon`), B1 quét số dư trước khoá rồi kiểm lại dưới khoá, B2 đọc trước một ngày. §9.1: thứ tự việc, chín ca test; lát 8 dùng lại `ChenLo`. §10: K5, K9 ghi nguyên nhân thật, thêm nợ K10. Hợp đồng liên module, schema, công thức không đổi |
| v0.14 | 31/12/2026 | `N331`, `W33-2`, sau code và số đo của lát 5c: áp `D-745`, `D-746`. §5.6: B1, B2 theo code (tham số tuỳ chọn, `SuppressFlow` làm log của tác vụ mất trace), cách tắt B2. §9.1: hàng 5b, 5c, 8; kết quả đo từng bậc; ca (viii) tách hai ca; một khẳng định log phải đổi vì B1 đổi nghĩa trường. §10: K5, K9, K4 theo số đo mới, K3 thêm số cache lạnh, thêm K11 (cạn pool). §11: luật loại đợt đo, hai lần đo còn nợ. Hợp đồng liên module, schema, công thức không đổi |
| v0.15 | 31/12/2026 | `N332`, `W33-2`, sau lát 6, trước code lát 7a: áp `D-747`…`D-750`. §5.5, §6.3: lệch số lượng theo cả hai chiều, không đọc được phiếu trả hoặc đơn ⇒ `0005`; bốn trường của `OrderRefundReportDto` cho phép trống; mọi lời gọi `GetRefundsAsync` qua một UoW `RepeatableRead` lồng, vì các UoW giữ khoá phải ở `READ COMMITTED`. §5.6: bộ so kênh không so `UnclassifiedTaxSkuCount`. §6.1: tên lớp `ChannelHubChannelDirectory`. §9.1: 5b, 5c đóng; 6 xong; 7a sửa cổng trước; 7b thêm ca. §10 K8: bốn ca, hai lối ra. Đóng `AQ9`. Hợp đồng đổi khi chưa có bên gọi ngoài test; schema không đổi |
| v0.16 | 31/12/2026 | `N332`, `W33-2`, sau code lát 7a. §9.1: 7a xong; 7b nhận log và metric cho đơn huỷ/hoàn thiếu dòng lịch sử (TC-16); `HieuSuatKenh` hết hành vi tạm. §5.5: `0001` áp cho mọi ô, ghi theo code. §10: thêm nợ K12 (mã kênh lạ, chủ Sales), K13 (DI của Web). §13: mở rồi đóng `AQ10` theo `D-751` (DEC tạm chốt, chờ người duyệt trước release); áp ở §5.6, §9.1 lát 7b, §11. Hợp đồng, schema, công thức không đổi |
| v0.17 | 31/12/2026 | `N333`, `W33-2`, sau nửa đầu lát 7b (testplan §23.5). §5.5: tính thử gặp `BusinessException` thì giữ ngày đó cho khung ba pha ném đúng ngày, lỗi khác vẫn ném ngay; lỗi lúc lập tập không đổi. §9.1: trạng thái 7b, hai ca test. Sửa phần nhắc `D-751` còn thiếu ở đầu tệp và dòng v0.16. Hợp đồng, schema, công thức không đổi |
| v0.18 | 31/12/2026 | `N333`, `W33-2`, sau code nửa sau lát 7b. §5.6: loại lệch và cách so từng cột của bộ so kênh, so phí ship qua đơn, ô doanh thu cũ để trống cột phí; chấp nhận L3 so cả ngày ở giữa khoảng của lượt làn, kèm điều kiện xét lại. §9.1: 7b xong, ghi các ca còn nợ; `HieuSuatKenh` hết hành vi tạm ở đối chiếu. Hợp đồng, schema, công thức không đổi |
| v0.19 | 31/12/2026 | `N334`, `W33-2`, sau code lát 8, trước `qa`. Áp `D-752`: biên ngưỡng (§5.4), bộ so chỉ so `MovementClass` khi `DaysOfInventory` tính lại trống (§5.6). §5.3: vòng quay chờ ảnh tồn xong đêm nay. §5.4: nghĩa của "thiếu dòng", nguồn của "ngày vừa ghi", số dư khi thiếu ảnh ở một đầu kỳ. §5.6: dòng thừa là lệch. §9.1 lát 8: ca test thêm, một chỗ code phải sửa. Hợp đồng, schema không đổi |
| v0.20 | 31/12/2026 | `N334`, `W33-2`, sau code và ca unit lát 8, khớp SRS v0.25. Áp `D-753`, mở rồi đóng `AQ11` (§13): giá trị đầu kỳ khi ảnh tồn bắt đầu giữa kỳ (§5.4). §9.1 lát 8: trạng thái, ca `D-753` ⑥; bỏ việc sửa `NgayTonVuaGhiAsync` vì đã làm ở `617aaae6`. Hợp đồng, schema không đổi |
| v0.21 | 31/12/2026 | `N335`, `W33-2`, sau lần đo NFR-013 của lát 8 (không đạt, 163,9–192,5 s). Thêm §5.7: nguyên nhân theo code và số đo, sáu phương án, khuyến nghị A rồi C; mở `AQ12`. §9.1: trạng thái lát 8, hai lát đề xuất 8b, 8c. §10: K5, K11 theo số mới, tắt công tắc không chữa được thời gian chốt kỳ. §11: kết quả lần đo lát 8, cỡ dữ liệu bán dùng để đo. Thiết kế đang chạy, hợp đồng, schema không đổi |
| v0.22 | 31/12/2026 | `N335`, `W33-2`: áp `D-754`, `D-755`, ghi `D-756` chờ người. §5.7: 8b thêm ba chỗ đọc; 8c không so lại dưới khoá mà trả `409`, chỉ đóng dòng lệch đã mở trước vòng so, điều kiện `EXPLAIN` tính tổng năm bảng; thêm hệ quả của biên 15 phút. §9.1: lát 8 đóng, NFR-013 là nợ chặn phát hành; thứ tự 8b → 9a → 9b → 9c → 10 → 8c. §10 K5, K11; §13 `AQ12` còn (4). Hợp đồng liên module, schema không đổi |
| v0.23 | 01/01/2027 | `N336`, `W33-2`, sau code và test lát 9a, khớp SRS v0.26. **Lát 8b đóng** theo số đo ở testplan §28: NFR-013 vẫn không đạt (80,5 s có dữ liệu bán, 34,2 s không có), câu dấu vân 1,39 s ⇒ số đo không cho bỏ `8c`; điều kiện (1), (3) của §5.7.4 đạt, còn chờ người (`D-756`). Sửa số ở §5.7, §9.1, §10 K5 và phần công tắc, §11, §13. **Lát 9a** theo `D-757`…`D-759`: §6.4 thêm hai route hàng chậm và thứ tự dòng trống, `HasOpenMismatch`, `BatBuocCoGiaVon`, không lọc danh mục; §8 hai quyền đã khai; §9.1 trạng thái và cỡ thật; §9.2 F1, F2; §10 K1. Schema, hợp đồng liên module, cách làm `8c` không đổi |
| v0.24 | 01/01/2027 | `N337`, `W33-2`, sau code và test lát 9b, khớp SRS v0.27. Áp `D-760`, `D-761`: §6.4 thêm bốn hàng của API kênh (sáu route, `/trend` không cờ, số gộp, `ReadModelBeforeChannelReport`). §9.1: **lát 9b đóng** (cả bộ integration 1438/1438), còn 9c → 10 → 8c; §5.7.5 theo đó. §9.2 F3, F4: gọi route nào, cờ của biểu đồ lấy từ `/summary`. Schema, hợp đồng liên module không đổi |
| v0.25 | 01/01/2027 | `N338`, `W33-2`, **trước** code lát 9c, khớp SRS v0.28. Áp `D-762` (gồm `REP-003-Q36`): §6.4 hợp đồng `aging`, khối "Tuổi tồn" (ca biên, hai cờ, cách tìm `TuNgay`, ba câu đọc). `arch` thêm bốn điểm sau khi thử `EXPLAIN` và đọc code: cách viết câu lấy ngày sớm nhất, hỏi lại cả tenant khi cặp mẫu thiếu ngày, lô của câu (c) phải lọc theo kho, bỏ dòng không có nhập. §9.1 lát 9c: chín ca, bốn đối chứng âm, thêm ca (x). §9.2 F2b. §11 cách đo và ngưỡng. Công thức (`D-725`), schema, hợp đồng liên module không đổi |
| v0.26 | 01/01/2027 | `N338`, `W33-2`, sau code (`c4ba083f`), ca test (`910d5df9`) và số đo lát 9c, khớp SRS v0.29. **Lát 9c chưa đóng:** `GET aging` không lọc 29,5–35,3 s ở 50.000 cặp × 365 ngày. Áp `D-763` (TẠM CHỐT, **chưa code**): §6.4 bước 2 còn hai câu đọc, một câu `GROUP BY` năm nhóm, bỏ vòng lô; thêm chữ ký `TinhTuoiTon` theo code. §9.1: trạng thái 9c, việc còn lại, ca (xi), (xii), đối chứng âm làm lại. §11: số đo, tiêu chí đóng Đ1–Đ3. §13: mở `AQ13` (ngưỡng 1 s, chờ người). Công thức, API, schema, hợp đồng liên module không đổi |
| v0.27 | 01/01/2027 | `N339`, `W33-2`, sau khi gộp câu đọc (`f4ff996e`), ca (xi), (xii) (`74267d29`) và đo lại lát 9c. Áp `D-764` (TẠM CHỐT). §6.4 bước 2 theo code, thêm `EXPLAIN` câu (b). §9.1: 9c đóng khi cả bộ integration xanh; đối chứng âm làm lại xong, NC-414 đổi đột biến. §10: thêm K14. §11: số đo Đ1–Đ3 (lớn nhất 21,2 giây, máy dev đang bận, chưa có số đo lúc máy rảnh), luật xử lý các đợt máy bận, `GET aging` vào lần đo trước release. §13: số mới ở `AQ13`, vẫn mở. Công thức, API, schema, hợp đồng liên module không đổi |
| v0.28 | 01/01/2027 | `N339`, `W33-2`, khớp SRS v0.31. **Lát 9c đóng trên nhánh**: cả bộ integration 1461/1461, đủ điều kiện `D-764` (6); còn 10 → 8c (§5.7.5, §9.1). Nợ release và `AQ13` giữ nguyên. Sửa theo docreview vòng 13 (#1, #2, #3, #5, #6): §11, K14 thêm ca đo Đ4 trước release; K14 nói rõ mốc của "gấp đôi"; §6.4 cách lùi `f4ff996e`. Ngưỡng, công thức, API, schema, hợp đồng liên module không đổi |
| v0.29 | 01/01/2027 | `N340`, `W33-2`, sau code lát 10 (`52852a41`, `535763d1`, `4f006180`), khớp SRS v0.32. Áp `D-765`, `D-766` (TẠM CHỐT). §3.1: bỏ khoá `report:export:…`. §6.1, §6.4: drift theo code (sửa chỗ ghi sai "hôm nay không so được": chỉ đúng với ba phép chiếu `REP-003`), quyền và hợp đồng xuất tệp. §6.3: phác thảo `IWarehouseNameLookup`, **chưa thi công**, nợ trước release (K15). §8, §11: job chỉ đếm, `reason=retention_dry_run`. §9.1: lát 10 code xong, **chưa đóng**. §9.2: F1, F4. Cập nhật số dòng ở §6.4, §9.1. Công thức, schema không đổi; hợp đồng liên module đang chạy không đổi |
| v0.30 | 02/01/2027 | `N341`, `W33-2`, **trước** code lát 11. Áp `D-767` (TẠM CHỐT), ghi `AQ14` (§13). §6.3: chốt `IWarehouseNameLookup` hai method, chỗ đặt, đăng ký, data filter. §6.4: route `warehouses`, hai cột "Mã kho", "Tên kho", lúc tra tên kho khi xuất tệp. §9.1: tệp chạm và ca của lát 11; `arch` thêm ca (v)–(vii), nêu các ca có sẵn phải sửa mà `D-767` chưa kể. §9.2: khối "Kho trên màn" cho F1, F2, F2b. §10 K15. 0 migration, 0 quyền mới, 0 mã lỗi; công thức không đổi |
| v0.31 | 02/01/2027 | `N341`, `W33-2`, trước code lát 11, sửa theo docreview vòng 14 (#1, #2, #7), khớp SRS v0.33. §6.4, §9.1 ca (v): dòng "Tổng" của tệp tồn kho đủ số ô như tiêu đề, kiểm trên `TepTonKho.Dung`, thêm một đối chứng âm. §6.3: cấm lấy tên kho từ `RptDimStores`. Hợp đồng, schema không đổi |
| v0.32 | 02/01/2027 | `N341`, `W33-2`, sau khi đóng lát 10 (integration 1493/1493 tại `ac98ff89`) và lát 11 (`eb735709`, integration 1501/1501), khớp SRS v0.34. §5.7.5, §9.1: trạng thái hai lát, **chỉ còn 8c**. §6.1, §6.3, §6.4, §13, K15: lát 11 đã code, nợ tên kho đã trả. Ghi theo code: `TepTonKho.Dung` nhận thêm bảng tra và cờ `kyCoSo` (§6.4); lát 11 sửa thêm tệp kênh và app service kênh theo docreview vòng 14 #6 (§9.1). Cập nhật số dòng ở §6.4. Thiết kế, hợp đồng, schema không đổi |
| v0.33 | 02/01/2027 | `N341`, `W33-2`, **trước** code lát 8c. Áp `D-768`, `D-769` (TẠM CHỐT), ghi `AQ15`, `AQ16`, `AQ17`. §5.7.4 bổ sung theo code: khoảng ngày của dấu vân, so trong giao dịch nào, cách và chi phí so lại một ngày, số phận B1 và các trường log, chữ ký tách "so" và "ghi", bảng ca cũ được đổi. §9.1: hàng 8c, tệp dự kiến chạm, hai commit. §10 K11. Bất biến của `D-755` (1) thu hẹp theo `D-769`; hợp đồng liên module, schema, API không đổi |
| v0.34 | 02/01/2027 | `N342`, `W33-2`, **trước** code lát 8c, sửa theo docreview vòng 15 (#1–#7, và phần arch của #13–#15). §5.7.4: so lại thì mỗi đoạn ngày liền nhau một bộ so mới; `SoLech > 0` ở bất kỳ ngày nào ⇒ `0014`, không chỉ đếm dòng mở (chỉ chặt thêm); định nghĩa `RecomparedDays`, thứ tự câu log; `ChonDongDong` giữ chữ ký; khẳng định mới của hai ca log; bốn ca (C)–(F) kèm đối chứng âm; sửa ước lượng so lại xấu nhất. §9.1: hàng 8c, tệp chạm. §10, §11: phần "sau `8c`". §6.4, §9.1 lát 9c (viii), §9.2 F2b: ba chỗ làm rõ theo code. Áp `D-770` (TẠM CHỐT), ghi `AQ18` ở §13: vế `:683` của ca `B1_DurationMs_…` so với `BalanceMs`. Hợp đồng liên module, schema, API, mã lỗi không đổi |
| v0.35 | 02/01/2027 | `N342`, `W33-2`, **sau** khi code lát 8c, ghi theo code. §5.7.4: `KiemConNguyenAsync` trả `Task<TimeSpan>`, là thời gian đọc dấu vân dưới khoá, cho `LockedFingerprintMs`. §9.1, tệp chạm của lát 8c: constructor `DoiChieuBaoCaoService` nhận thêm `IStockLedgerReportReader` và `IAsyncQueryableExecuter` ngoài `ICongDauVan`; ghi rõ `DoiChieuDem.cs` gọi `ThoiGianSoTon.Cong`. Hợp đồng liên module, schema, API, mã lỗi không đổi |

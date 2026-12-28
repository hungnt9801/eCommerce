# `REP-003` — Kiến trúc liên module: tồn kho luân chuyển + hiệu suất kênh (`WP-33`)

> **v0.2**, 28/12/2026, vai **ARCH**, phiên **N322**, chuỗi `gd3-3`, hàng `W33-1`, nhánh `feat/gd3-wp33-bao-cao-ton-kenh`.
> Thiết kế kỹ thuật của [`rep-003`](./rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) (gọi là **SRS**, v0.9) và phần sửa lượt chạy kẹt mà `D-719` giao cho `WP-33`. Không code, không sinh migration, không sửa SRS.
>
> **Quyết định nền:** `D-572`…`D-580`, `D-683`, `D-692`, `D-695`, `D-696`, `D-712`, `D-719`, `D-720`, `D-721`, `D-722`…`D-727`. SRS v0.9 **chưa** áp `D-720`…`D-726`: chỗ nào khác nhau thì tệp này theo dòng `D-xx`, danh sách sửa ở §12.
> **Chữ ký:** `REP-003` đỏ cứng ⇒ G2 của tệp này là chữ ký **người**, DEC không tạm duyệt. Sáu câu mở của v0.1 đã có tạm chốt, xem §13; người ký lại cùng phần chênh SRS.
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
Reporting.EntityFrameworkCore ──► Reporting.Domain         cài ICongKyChot, IKhoaBaoCao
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
| `report:aggregate:{tenant}:{projection}` | **Mới** — `ReportingLockKeys.Aggregate`. L1, L2 giữ suốt ba pha; `GET drift` thử 2 s | SRS §8.2 bảo dùng chung `report:tong-hop`; xem dưới |

Vì sao không dùng chung `report:tong-hop`: L1 có thể chạy hàng chục phút (§5.3). Trong lúc đó lượt `REP-002` và L2 sẽ bỏ nhịp, số kênh trễ quá 15 phút và `POST /aggregate` trả `409`. Khoá chung cũng không nói được **lượt nào** còn sống, mà `D-719` (2) cần đúng điều đó. Hai làn ghi hai bảng khác nhau; cùng bảng thì khoá ô ở §3.2 lo.

Hai khoá SRS dự kiến **bỏ**: `report:turnover:…` (khoá theo phép chiếu đã đủ) và `report:channel:…` (chỉ cần khi có consumer ETO, chưa làm). `report:export:…` giữ như SRS. `XC-003` §5 thêm bốn dòng `report:*` đang dùng thật.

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
| `resume` khi lượt `Rebuild` **khác** cùng phép chiếu đang `Queued`/`Running` | Kiểm trước bằng câu đọc như `:116-119`, rồi `SaveChangesAsync` ngay trong method và bắt `23505`. Cả hai ⇒ **`eCommerce:Lock:0001`** (`409`), kèm `runId` của lượt đang chạy. Hôm nay lỗi này lọt ra thành `403 eCommerce:Db:0001` |
| Hai `POST /rebuild` cùng lúc | Cùng cách bắt `23505`; bên thua đọc lại lượt kia và trả `AlreadyRequested = true` như luật sẵn có |

Dùng lại hàm `LaTrungDuyNhat` (`ReportAdminAppService.cs:538-549`). 0 mã lỗi mới, 0 endpoint mới.

### 4.4 Khung ba pha dùng chung

Tách ba pha của `ReportRebuildWorker.cs:114-189` thành `KhungLuotChay`; rebuild, L1 và L2 cùng dùng:

```csharp
public interface IBoGhiO                       // một cài đặt cho mỗi RepProjection; Transient, một thể hiện cho MỘT lượt
{
    RepProjection Projection { get; }
    Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct);   // bước (4)–(6)
}
```

`BanHang`, `TonKho` bọc `ChayKhoangAsync`, `ChupTonKhoAsync` không đổi hành vi; hai hàm đó tự xin khoá 3201/3202 của mình, khung chỉ thêm bước (0) và (7). Ngày của rebuild là khoảng liền; ngày của L1/L2 là tập cho trước. Bộ ghi không có cho một phép chiếu ⇒ ném.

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
- **R9:** `ReportRebuildWorker.cs:191-200` đặt gauge từ `RptWatermarks` cho **mọi** phép chiếu. Phép chiếu `REP-003` phải bỏ nhánh này, nếu không một lượt rebuild sẽ ghi đè gauge của làn bằng mốc của `REP-002`.
- **R10:** `ClosePeriodAsync` đếm dòng mở không lọc phép chiếu (`:277-278`). Khi công tắc §10 tắt thì chỉ đếm `Projection < 2`.

### 5.2 Mốc của làn — bảng `RptLaneMarks`

Mỗi (tenant, phép chiếu) một dòng: `ReadThroughUtc` (giờ **bắt đầu** của nhịp thành công gần nhất, lấy trước khi đọc nguồn) và `LastSuccessAtUtc` (giờ **kết thúc** của nhịp đó). Nhịp rỗng cũng cập nhật. Dòng tạo ở UoW riêng lúc nhịp đầu tiên bắt đầu, hai mốc trống.

Cần bảng này vì hai việc, thiếu một là sai im lặng:

1. **Cửa sổ đọc lại phải dài ra khi job nghỉ lâu.** Cửa sổ cố định 3 ngày thì Host dừng 4 ngày là mất sự kiện của ngày thứ nhất. Cửa sổ = `[min(bây giờ − LookbackNgay, ReadThroughUtc − 15 phút), bây giờ]`; vẫn là cửa sổ chồng của `D-577` (2). Chưa có mốc ⇒ 30 ngày gần nhất (`KhoangTongHop.SoNgayLanDau`), cũ hơn thì rebuild.
2. **Gauge sống qua khởi động lại Host** (SRS §13). Cuối mỗi nhịp, trong `finally`: đọc một câu cho mọi tenant, `reporting_watermark_lag_seconds{projection}` = `bây giờ − min(LastSuccessAtUtc ?? CreationTime)`.

Không dùng lại `RptWatermarks`: cột `Nguon` ở đó là nguồn chứng từ và lộ ra API (`DoanhThuInput.nguon`), thêm giá trị là mở bộ lọc doanh thu cho giá trị vô nghĩa.

### 5.3 L1 — `TonKhoNgay`

**Worker mới** `ReportInventoryDailyWorker`, nhịp 5 phút, chỉ có việc khi giờ Việt Nam trong `[1, 5)` và làn chưa thành công trong ngày hôm đó. Mỗi tenant: `TonKhoNgay` → `VongQuay` → kênh (chỉ khi L2 tắt) → L3. Danh sách tenant và cách cô lập lỗi theo khuôn `ReportingAggregationWorker.cs:59-70`.

**Tập ngày** (hàm thuần `TapNgayTonKho`):

```text
từ  = min(ngày kinh doanh sớm nhất của bút toán có CreationTime trong cửa sổ, ngày ảnh lớn nhất + 1)
từ  = max(từ, ngày ảnh nhỏ nhất)          chưa có ảnh nào ⇒ hôm nay − 30
đến = hôm qua
bỏ các ngày thuộc kỳ DaChot                một log Information gộp
```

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
- Giá trị tồn: `ICostPriceLookup.GetApprovedCostManyAsync` theo SKU phân biệt tại ngày D.
- Xoá bằng `DeleteDirectAsync` (một câu `DELETE`), không nạp 50.000 dòng về rồi xoá.

**Số dư đầu — chỗ tốn nhất.** Đo trên bảng tạm 5 triệu dòng (908 MB, `work_mem` 4 MB, một luồng, 25.000 cặp kho–SKU):

| Câu | Thời gian |
|---|---|
| Gộp số dư **và** phát sinh trong một câu, nhóm theo biểu thức ngày | 33,7 s — vượt NFR-005, bộ lập kế hoạch đoán sai số nhóm |
| Số dư trước đầu ngày D, nhóm theo (kho, SKU, loại) | 9,1 s |
| Phát sinh của một ngày (57.600 dòng), có index `(TenantId, OccurredAtUtc)` | 0,3 s |
| Tìm bút toán theo `CreationTime` 3 ngày, có index | 0,1 s |

Vì vậy:

1. Hai câu tách riêng, hai index mới (§7.2). Không gộp vào một câu.
2. Quét số dư **một lần cho cả lượt**. Ngày sau dùng số cuối ngày trước mà chính lượt đó vừa tính từ sổ cái, giữ trong bộ ghi.
3. Trước khi dùng số giữ trong bộ nhớ, **sau khi có khoá ô**, hỏi lại: có bút toán nào `CreationTime ≥ (lúc quét − 5 phút)` mà `OccurredAtUtc` < đầu ngày D không? Có ⇒ quét lại số dư. Nhờ vậy số ghi xuống vẫn là số đã kiểm dưới khoá (`D-579` (2), TC-47 (iv)).

**Ngưỡng:** suy tuyến tính thì câu số dư chạm 30 s ở khoảng 15 triệu bút toán; Npgsql cũng tự huỷ lệnh sau 30 s, tức là L1 dừng hẳn chứ không chậm dần. Cổng đọc ghi log `Information` với `DurationMs` và số dòng nhóm; quá **10 s** ⇒ `Warning`. Cách đo thêm: `SELECT count(*) FROM "InvStockLedger"` trước mỗi release. Vượt 10 s ở production thì mở việc: bảng số dư theo tháng do `Inventory` sở hữu, giữ nguyên hợp đồng §6.2. `WP-33` không dựng trước.

### 5.4 `VongQuay`

Chạy sau `TonKhoNgay`. Kỳ: tuần (thứ Hai tới Chủ nhật), tháng, quý dương lịch. Chỉ tính kỳ **đã kết thúc** (`PeriodEnd ≤ hôm qua`, `D-723` (4)).

- **Ô = một `PeriodEnd`** (`D-723` (2)). UoW của ngày D: khoá 3204 với D, cổng `0011` cho D, `DELETE … WHERE PeriodEnd = D`, rồi ghi mọi kỳ kết thúc ở D (nhiều nhất ba: tuần, tháng, quý). Trong một ô, `PeriodStart` phân biệt loại kỳ.
- **Vì sao không theo `PeriodStart`:** ô `01/10` gồm cả tháng 10 lẫn quý 4, nên ghi quý 4 sẽ xoá dòng tháng 10 đã chốt.
- **Cổng kỳ chốt** (`D-723` (1)): chỉ xét `PeriodEnd`. Ngày đầu hay giữa kỳ đã chốt thì vẫn ghi, vì snapshot và fact của ngày đó không đổi nữa. Lượt tự động bỏ ô có `PeriodEnd` thuộc kỳ `DaChot` và log một dòng; rebuild thì gặp `0011` như mọi phép chiếu.
- **Ô phải tính lại** = `PeriodEnd` của: kỳ kết thúc trong cửa sổ đọc lại (§5.2) mà thiếu dòng; kỳ có ngày `TonKhoNgay` vừa ghi nằm trong `[PeriodStart − 1, PeriodEnd]`; kỳ có ô `RptAggDailySales` với `AggregatedAtUtc` trong cửa sổ (giá vốn bán đổi).
- **Tập dòng của một kỳ** = mọi (kho, SKU) có ít nhất một snapshot trong `[PeriodStart, PeriodEnd]`. Bộ ghi và bộ so (§5.6) dùng chung một hàm lập tập này; hai cách tính khác nhau thì kỳ kẹt `0014`.
- **Số dư hai đầu:** chép dòng snapshot của `PeriodStart − 1` và `PeriodEnd`. Thiếu snapshot `PeriodStart − 1` thì lấy `OpeningQty` của ngày đầu tiên có snapshot trong kỳ, giá trị `NULL`. Số lượng **và** giá trị đầu kỳ luôn cùng một dòng, kể cả dòng đã chốt; vì vậy tồn đầu kỳ ở đây có thể khác `OpeningQty` của bảng ngày (`D-722` (3)).
- **`CogsAmount`:** `GROUP BY WarehouseId, Sku, Quantity, CostUnitAmount` + đếm trên fact, rồi `TinhLaiGop.GiaVon` (khuôn `REP-002-arch` §6.4).
- **Fact trống kho** (`D-724`): trong kỳ, SKU có ít nhất một dòng fact trống `WarehouseId` ⇒ **mọi** dòng kho của SKU đó `CostMissing = true`, năm số `CogsAmount`, `OpeningValueAmount`, `ClosingValueAmount`, `TurnoverRatio`, `DaysOfInventory` cùng `NULL`. Số lượng vẫn đủ. `MovementClass`: có tồn mà không xuất bán ⇒ `Dead`, còn lại ⇒ `Unclassified`. Lý do thiếu lộ ra ở DTO (§6.4), không thêm cột.
- `TinhVongQuay` là hàm thuần theo SRS §5.2, `D-576`; ngưỡng đọc từ Setting `Reporting.MovementClassThresholds`.

### 5.5 L2 — `HieuSuatKenh`

Chạy trong `ReportingAggregationWorker`, cho từng tenant, **sau** khi UoW của lượt `REP-002` đã đóng (kể cả khi lượt đó lỗi hoặc bỏ nhịp: fact đã commit vẫn đúng), ở scope DI riêng. Không khai Setting nhịp thứ hai.

**Tập ngày đích** (hợp của năm phần, tất cả chỉ lấy ngày mở):

| # | Nhặt gì | Ngày đích |
|---|---|---|
| a | Ô `RptAggDailySales` nguồn `DonHang` có `AggregatedAtUtc` trong cửa sổ | Ngày của ô |
| b | Ngày có `RevenueOrderCount > 0` trong bảng `REP-003` mà **không còn** ô `DonHang` | Ngày đó (`D-720` (3)) |
| c | Đơn tạo, huỷ, hoàn, tiền hoàn có `CreationTime` trong cửa sổ | `NgayDemSuKien.Tinh` dưới đây |
| d | Đơn có trục đối soát đổi trong cửa sổ (`OrdStatusHistory`, trục `Reconciliation`) | Ngày fact của đơn: cờ `CodUnreconciled` đổi mà fact không đổi |
| e | Kỳ có `ClosedAtUtc` hoặc `ReopenedAtUtc` trong cửa sổ | Mọi ngày gốc và ngày dời của sự kiện đếm có ngày gốc thuộc kỳ đó mà hai ngày khác nhau (`D-577` (6)) |

Phần (e) làm cho việc mở lại rồi chốt lại kỳ tự đúng, không cần runbook liệt kê ngày. Chưa có nhịp L2 nào giữa hai lần thì chốt kỳ thấy lệch và ném `0014`.

```csharp
public static class NgayDemSuKien   // hàm thuần, D-577 (3)(4); dùng cả lúc lập tập ngày lẫn lúc tính ô
{
    // null ⇒ sự kiện đã thuộc ảnh chốt, bỏ. Ngày trả về cũng DaChot ⇒ bên ghi gặp cổng 0011.
    public static DateOnly? Tinh(DateOnly ngayGoc, DateTime mocHeThongUtc, IReadOnlyList<KyDaChot> kyChot, int gioLech);
}
```

**Tính ô ngày D:**

- **Nhóm tiền:** fact `DonHang` của D, gộp theo `DocumentId`; tra `Order` theo lô ≤ 1000 để lấy kênh, shop, chiết khấu chứng từ, phí ship thu, phí sàn, phí ship trả. Tiền hàng, thuế, số lượng, giá vốn lấy từ fact. Không gọi `XepNgayGhiNhan`, không đọc cờ `Reporting:DonHangTheoMocGiao` (`D-720` (1)(6)). Đơn có fact mà cổng Sales không trả ⇒ ném `DongMoCoi` (`0005`), không bỏ qua.
- **Nhóm đếm:** sự kiện có `OccurredAtUtc` **hoặc** `CreationTime` trong ngày D, rồi lọc bằng `NgayDemSuKien`.
- **LG1, LG2:** thêm hai hàm vào `TinhLaiGop`: giá vốn trống ⇒ cả hai trống; phí trống ⇒ không trừ, và đếm vào `ShippingFeeMissingCount`/`ChannelFeeMissingCount` (`D-692`). `LaiGop` sẵn có không dùng được vì nó trả trống khi phí trống (`TinhLaiGop.cs`, hàm `LaiGop`).
- `CodUnreconciled` (`D-726`): `true` khi nhóm tiền của ô có đơn với `CodAmount` khác `0` **hoặc trống**, và `ReconciliationStatus` là `AwaitingReconcile` hoặc `Mismatched`. Hôm nay gần như ô nào có doanh thu đơn hàng cũng bật cờ.
- `SettlementPending` theo `Channel.Type` qua `IChannelDirectory`; kênh không có trong danh mục ⇒ ném `NguonKhongHopLe` (`0001`), không đoán.
- Đơn khác VND: xử lý như `REP-002` đang làm (không quy đổi, không tách dòng) để hai báo cáo bằng nhau, kèm `Warning`.

**Ánh xạ huỷ, hoàn** (nợ `D-573` (3); theo `OrderStateMachine.TinhTrangThaiSuyRa`):

| Loại | Dòng `OrdStatusHistory` được nhận |
|---|---|
| Huỷ | Trục `Closure` vào `ReturnStatus.Cancelled` (5), hoặc trục `Fulfillment` vào 14, 15, 16 |
| Hoàn | Trục `Fulfillment` vào `Returned` (8), hoặc trục `Closure` vào `ReturnStatus.Returned` (4). `PartiallyReturned` không tính |

"Dòng đầu tiên" chọn theo `(CreationTime, Id)`, không theo `OccurredAtUtc`: dòng ghi sau mà mang giờ sớm hơn sẽ đổi ngày của sự kiện đã đếm và ô cũ không ai tính lại.

**`RefundAmount`:** Σ `OrdRefunds.Amount` có `Status = Succeeded`, ngày gốc = ngày của `OccurredAtUtc`, mốc hệ thống = `CreationTime`. Lần hoàn qua cổng trả kết quả muộn không đổi mốc nào của chính nó, nên phần (c) nhặt thêm phiếu có dòng `OrdReturnHistory` trục tiền hoàn trong cửa sổ.

**Công tắc L2:** Setting `Reporting.KenhTrongNgay` (`true`/`false`, theo tenant, mặc định `true`). Tắt, hoặc nhịp job ≥ 15 phút ⇒ làn chạy trong L1, DTO trả `IsIntraday = false`, giao diện ghi T+1.

### 5.6 L3 — đối chiếu

- **Tách lõi:** chuyển `DoiChieuKhoangAsync`, `DoiChieuMotNgayAsync`, `SoMotNgayAsync`, `LuuDoiChieuAsync`, `GhiNhanDaDong` từ `ReportAdminAppService` sang `DoiChieuBaoCaoService` (dịch vụ miền, không `[Authorize]`), hành vi không đổi. Worker không được gọi app service có `[Authorize]`.
- **Bộ so** `IBoSoO`, một cài đặt cho mỗi phép chiếu, giữ trạng thái trong một lượt đối chiếu để chỉ quét số dư đầu **một** lần cho cả khoảng.

| Phép chiếu | So gì | Loại lệch, `FactKey` | Ngày không so được |
|---|---|---|---|
| `TonKhoNgay` | Tính lại từ sổ cái: `ClosingOnHand`, `ClosingReserved`, `ClosingAvailable`; số dòng. **Không** so giá trị tồn: giá vốn duyệt muộn không được chặn chốt kỳ (`D-717`) | `SoDong`; `SoLuong`, `{kho:N}:{sku}:{cột}` (dài nhất 114 ký tự, cột cho 128) | Hôm nay |
| `HieuSuatKenh` | Tính lại cả ô, **trừ `CodUnreconciled`**: cờ là nhãn, COD thường đối soát sau khi chốt kỳ (`D-726` (2)); và Σ kênh so với `RptAggDailySales` nguồn `DonHang`: doanh thu, số đơn, hai phí, hai số đếm | `SoChungTu`, `DoanhThu`, `GiaTri`; `{kênh}:{shop}:{cột}` hoặc `agg:{cột}` | Không có |
| `VongQuay` | Mọi kỳ có `PeriodEnd` = ngày đó. (kho, SKU) thuộc tập dòng của kỳ (§5.4) mà **không có dòng vòng quay** ⇒ lệch `SoDong` (`D-723` (3)); dòng đang có thì tính lại và so. Ngày không phải cuối kỳ nào ⇒ khớp | `SoDong`, `{T\|H\|Q}` (tuần, tháng, quý): mỗi kỳ một dòng, số nguồn = số cặp phải có, số read-model = số cặp trong đó đã có dòng; `SoLuong`, `GiaTri`, `{T\|H\|Q}:{kho:N}:{sku}:{cột}` (tên cột tối đa 28 ký tự) | Hôm nay |

- **Thiếu dòng vòng quay chặn chốt kỳ** (`0014`). Job đêm hỏng đúng hôm kỳ kết thúc thì chốt kỳ báo lệch thay vì mất dòng mãi mãi. Gỡ bằng rebuild `VongQuay` cho khoảng chứa `PeriodEnd`, rồi chốt lại.
- Tiền tố loại kỳ trong `FactKey` là bắt buộc: ba kỳ cùng `PeriodEnd` có cùng `FactDate`, thiếu nó thì dòng lệch của quý bị coi là trùng dòng của tháng.

- **Nhịp đêm:** các ngày ba làn vừa ghi trong 24 giờ, `LookbackNgay` ngày gần nhất tới hôm qua, và với ngày bị bỏ vì kỳ chốt: ngày sớm nhất bị chạm cùng ngày cuối của mỗi kỳ chốt. Mỗi (phép chiếu, ngày) một UoW, giữ khoá 3203, một dòng `RepRunLog` `Reconcile`.
- **Trần ghi:** một ngày lệch tối đa ghi **200** dòng mới mỗi loại, kèm `Warning` với tổng thật. Trần đặt ở chỗ **chèn**; danh sách lệch đưa vào `ChonDongDong` vẫn đủ, nếu cắt ở đó thì dòng còn lệch bị đóng nhầm.
- **Chốt kỳ:** danh sách mặc định (R4) thêm ba phép chiếu, mỗi phép chiếu vào cùng lát với bộ so của nó. Hệ quả: kỳ mở chưa có số `REP-003` thì **không chốt được** (`0014`) tới khi rebuild (§7.3).
- Chốt kỳ ghi `Information` với `DurationMs` tính từ lúc có khoá 3201 (NFR-013).

---

## 6. Hợp đồng

### 6.1 Danh sách

| Hợp đồng | Chủ → bên gọi | Loại | Phá vỡ? |
|---|---|---|---|
| `IStockLedgerReportReader` + 2 DTO | Inventory → Reporting (`TonKhoNgay`, bộ so, drift) | mới | không |
| `IOrderReportReader` + 4 DTO | Sales → Reporting (`HieuSuatKenh`, bộ so, drift) | mới | không |
| `IChannelDirectory` + 2 DTO | ChannelHub → Reporting (`SettlementPending`; tên shop lúc đọc) | mới | không |
| `IUnclassifiedTaxSkuLookup` | Reporting khai, `src/eCommerce.Application` cài | mới | không |
| `ICostPriceLookup` | Pricing → Reporting | dùng nguyên | không |
| `IInventoryTurnoverReportAppService`, `IChannelPerformanceReportAppService` | Reporting → Web Admin | mới, theo SRS §6.1 | không |
| `IReportAdminAppService.GetDriftAsync` | Reporting → vận hành | thêm method | không |
| Enum `RepProjection`, `RepMismatchKind` trong OpenAPI | Reporting → Web Admin | thêm giá trị cuối dải | không |

Ba cổng đọc theo khuôn `IDeliveredShipmentReader`: không `IApplicationService`, không `[Authorize]`, tenant từ data filter, không nhận `TenantId`; đầu vào sai ném `ArgumentException` trước mọi truy vấn; lớp cài đặt mang tên interface bỏ chữ `I` để ABP tự đăng ký, có test resolve từ Host thật (`D-688`).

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

    /// Lần hoàn tiền Succeeded có OccurredAtUtc hoặc RecordedAtUtc trong khoảng, hoặc phiếu có trục tiền hoàn đổi trong khoảng.
    Task<IReadOnlyList<OrderRefundReportDto>> GetRefundsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// Đơn có dòng lịch sử trục Reconciliation với CreationTime trong khoảng.
    Task<IReadOnlyList<Guid>> GetReconciliationChangedOrderIdsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// Đơn tạo trong khoảng, đang ở trạng thái huỷ/hoàn mà không có dòng lịch sử tương ứng: chỉ để log + metric.
    Task<int> CountEndedWithoutHistoryAsync(DateTime createdFromUtc, DateTime createdToUtc, CancellationToken ct = default);
}
// OrderReportDto       { OrderId, ChannelCode, ChannelShopId?, Currency, DiscountTotal, ShippingTotal, ChannelFeeAmount?, ShippingFeeActual?,
//                        CodAmount?, ReconciliationStatus }
// OrderCountEventDto   { OrderId, ChannelCode, ChannelShopId?, OrderCountKind Kind, OccurredAtUtc, RecordedAtUtc }
// OrderRefundReportDto { RefundId, OrderId, ChannelCode, ChannelShopId?, Amount, Currency, OccurredAtUtc, RecordedAtUtc }
// enum OrderCountKind  { Created = 0, Cancelled = 1, Returned = 2 }
```

Cổng trả **mốc thô**, không trả `BusinessDate`: ngày phụ thuộc kỳ chốt, là luật của Reporting.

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
    Task<IReadOnlySet<string>> GetUnclassifiedAsync(IReadOnlyCollection<string> skus, DateOnly at, CancellationToken ct = default);
}
```

`IChannelDirectory` không trả token hay trạng thái kết nối của shop.

### 6.4 API

Route, quyền, DTO và luật gộp `NULL` theo SRS §6.1, §6.2. Phần chốt thêm:

| Điểm | Chốt |
|---|---|
| Controller | Hai controller mới `InventoryTurnoverReportsController`, `ChannelPerformanceReportsController`; `GET drift` thêm vào `ReportsController` ⇒ ca ghim 11 `GET` (`RepBatBienTests.cs:227`) và ca ghim route của `Wp08BaoCaoTests` đổi thành 12 |
| Quyền | `[Authorize]` ở class **và** method của **app service**, không chỉ controller: ABP tự sinh thêm route cho mọi app service của assembly (`eCommerceHttpApiHostModule.cs:632-646`) |
| Đọc nhiều câu | Một UoW chỉ đọc `RepeatableRead`, khuôn `DocChungAnhAsync` (`ReportAppService.cs:373-380`) |
| `daily-snapshots` | Bắt buộc có `Sku`, hoặc khoảng đúng một ngày; thiếu cả hai ⇒ `0002`. Không cho quét cả bảng ngày |
| Thiếu kho (`D-724` (3)) | DTO vòng quay (cả bản không có giá vốn) thêm `FactLinesWithoutWarehouse int`: số dòng fact trống kho của SKU trong kỳ, đếm lúc đọc cho các SKU của trang, đi index `(TenantId, Sku)` sẵn có; 0 cột mới. Lớn hơn `0` ⇒ nhãn **"chưa biết đơn xuất từ kho nào"**, thay cho nhãn "chưa có giá vốn" và "chưa phân loại — thiếu giá vốn". Tệp xuất dùng cùng nhãn |
| Kỳ chưa kết thúc (`D-723` (4)) | `200`, danh sách rỗng; FE ghi "kỳ chưa kết thúc, có số từ ngày …" (`PeriodEnd` + 1), không hiện `0` |
| `aging` (`D-725`) | Hàm thuần `TinhTuoiTon` theo (kho, SKU): lấy `ClosingOnHand` của ngày xem, trừ dần từ ngày nhập gần nhất trở về trước bằng `ReceiptQty + TransferInQty + ReturnQty` của bảng ngày. Năm nhóm của SRS cộng nhóm thứ sáu **"không rõ tuổi"** (`UnknownAgeQty`) cho phần còn dư khi hết lịch sử; không dồn vào `> 180`. Tổng sáu nhóm = `ClosingOnHand`. Chỉ số lượng, tính lúc đọc, 0 cột. Tuổi tính theo **kho đó**: chuyển kho hay khách trả thì tính lại từ đầu, FE ghi câu này |
| `drift` | Tối đa 31 ngày; thử khoá `Aggregate` 2 s, bận ⇒ `Lock:0001`; chạy đúng `IBoSoO` của L3; không ghi gì |
| Tệp XLSX | Tự ghi bằng `System.IO.Compression.ZipArchive`: một sheet, chuỗi nằm trong ô, không công thức, không định dạng ngoài số. 0 gói mới (`Directory.Packages.props` chưa có gói Excel nào). Lớp `XlsxDonGian` không biết gì về báo cáo |
| Mã lỗi mới | 0 |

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
- Bốn index trên bảng của Inventory và Sales là index thường, khoá ghi bảng suốt lúc tạo. Đo số dòng trước; `InvStockLedger` hoặc `OrdOrders` trên 1 triệu dòng thì `be` dùng `IsCreatedConcurrently()` cho riêng index đó.

**Lùi:** không chạy `Down` sau khi đã có dữ liệu: thu hẹp CHECK sẽ vỡ vì đã có dòng mang giá trị mới, và `DROP` bảng có dữ liệu là việc của người. Lùi bằng công tắc §10; bảng và index để nguyên. Chưa merge thì `migrations remove`.

### 7.3 Triển khai

1. `DbMigrator` bản mới (schema + bốn quyền cho role `admin`), lúc ít giao dịch.
2. Triển khai **mọi** phiên bản Host. Trước khi bản cuối cùng lên, không gọi `POST /rebuild` với `projection` 2, 3, 4: worker bản cũ coi mọi giá trị khác `TonKho` là `BanHang` (`ReportRebuildWorker.cs:137-139`) và sẽ rebuild nhầm doanh thu.
3. Rebuild cho **mọi khoảng còn mở**, theo thứ tự: `BanHang` (nếu cần) → `TonKhoNgay` → `HieuSuatKenh` → `VongQuay`. Hai phép chiếu tồn kho và vòng quay chỉ tới **hôm qua** (R5). Chưa xong thì kỳ đó không chốt được (`0014`).
4. Trước mỗi lần chốt kỳ: đủ các bước của `REP-002-arch` §7.4, thêm rebuild `TonKhoNgay` **rồi `VongQuay`** cho kỳ nếu sau 05:00 hôm đó còn bút toán lùi ngày, hoặc nếu đêm sau ngày cuối kỳ job không chạy.
5. Trước release: `tools/data-migration/backfill-inventory.ps1` chế độ mặc định (chỉ đọc) phải 0 lệch (`D-721` (5)); đo NFR-013 bằng tay.

Backfill SQL: không có. Contract: không có.

---

## 8. Phân quyền & cấu hình

- Bốn quyền con của `Reports.Default`: `InventoryTurnover`, `ChannelPerformance`, `DriftInspect`, `Export`; khai ở `eCommerceConsts` và `eCommercePermissionDefinitionProvider` (khuôn `:218-223`), cấp cho role `admin` tenant qua `DbMigrator`. Số giá vốn dùng lại `Reports.GrossMargin`.
- Setting mới trong `ReportingSettingDefinitionProvider`, dấu ngăn là `.` như as-built, mọi giá trị đọc qua hàm có mặc định:

| Setting | Mặc định | Phạm vi | Sai giá trị |
|---|---|---|---|
| `Reporting.MovementClassThresholds` | `30,90,180` | tenant | Ba số nguyên dương tăng dần, sai ⇒ mặc định + `Warning` |
| `Reporting.DetailRetentionMonths` | `0` | tenant | Âm hoặc không đọc được ⇒ **ném** (`D-182`) |
| `Reporting.KenhTrongNgay` | `true` | tenant | Mặc định |

- `Reporting:PhuongPhapGiaVon` (SRS §9) thuộc Pricing; Reporting không đọc.

---

## 9. Lát thi công

Mỗi lát dừng ở điểm xanh: build, `test/eCommerce.Tests`, cổng nhẹ. Lát có migration chạy thêm toàn bộ `test/eCommerce.IntegrationTests`. Lát đổi DTO chạy `pnpm gen:api` và `tools/kiem-openapi-drift.ps1`. Cỡ là ước lượng code + test, trừ migration và tệp OpenAPI; `WP-32` vượt ước lượng 1,4–3 lần nên lát nào quá 600 thì cắt tiếp theo dấu "/" trong cột nội dung.

### 9.1 `W33-2` — BE

| Lát | Nội dung | Test bắt buộc | ~Dòng | Chặn bởi |
|---|---|---|---|---|
| **1a** Khung lượt chạy | `KhungLuotChay`, `IBoGhiO` cho `BanHang`/`TonKho`, `IKhoaBaoCao`; hành vi không đổi | Mọi ca rebuild as-built xanh, không sửa khẳng định | 450 | — |
| **1b** Lượt chết + chủ cũ (`D-719`) | Migration 1, §4.1–§4.3 | TC-48 đủ tám vế, vế (vii) thêm bản **có `resume` xen giữa**; TC-07 (b)(c); `resume` khi có lượt khác ⇒ `409 Lock:0001`. Đối chứng âm: bỏ `AttemptNo` ⇒ bản có `resume` đỏ; bỏ khoá 3205 ⇒ ca xen giữa lúc kiểm và lúc ghi đỏ | 550 | 1a |
| **2** Schema + phép chiếu | Migration 2, bốn entity, enum, R1–R7 (chưa thêm vào danh sách R4), R9; công tắc §10 | TC-46 (iv)(v), TC-39 (ii)(iii), tên index đích danh, TC-20, TC-44 phần quét | 550 | 1b |
| **3** Cổng Inventory | `StockMovementEffect`, `IStockLedgerReportReader` | `D-721` ⑥ (i)(iii); resolve từ Host; hai câu SQL đi đúng index (`EXPLAIN`) | 400 | — |
| **4a** Tính tồn ngày | `TinhTonNgay`, `TapNgayTonKho`, bộ ghi, rebuild | TC-04, 05, 09, 13 (phần tồn), 27, 37; `D-721` ⑥ (ii)(v); quét số dư đúng **một** lần cho lượt ba ngày; có bút toán lùi chen giữa ⇒ quét lại; `D-722` ⑥ phần `OpeningQty` | 550 | 2, 3 |
| **4b** Làn L1 | `RptLaneMarks`, `ReportInventoryDailyWorker`, gauge | `D-721` ⑥ (iv); Host nghỉ 5 ngày ⇒ không mất bút toán của ngày đầu; TC-06, TC-22 (ii) | 450 | 4a |
| **5** Đối chiếu | Tách `DoiChieuBaoCaoService` / bộ so `TonKhoNgay`, R4, R10, L3, trần 200, `DurationMs` | TC-08 đủ (projection `TonKhoNgay`), TC-46 (ii)(iii), 100 % ca đối chiếu của `WP-32` xanh; ngày lệch 500 SKU ⇒ 200 dòng, lần sau dòng còn lệch không bị đóng; `D-722` ⑥ phần dòng lệch ở kỳ chốt và chốt tháng kế thành công | 600 | 4b |
| **6** Cổng Sales, ChannelHub, thuế | §6.3 | Ánh xạ huỷ/hoàn đủ hàng; dòng thứ hai mang giờ sớm hơn không đổi "dòng đầu"; resolve từ Host | 550 | — |
| **7a** Tính ô kênh | `NgayDemSuKien`, LG1/LG2, bộ ghi, rebuild | TC-15, 16, 17, 18, 31, 32, 33, 38, 43, 49; TC-41 (i)(ii); `D-720` ⑥ (iii); `D-726` ⑥ bảng ca `CodAmount` × trạng thái đối soát | 600 | 2, 6 |
| **7b** Làn L2 + bộ so kênh | §5.5 tập ngày, công tắc, R4 thêm `HieuSuatKenh` | TC-30, 41 (iii)(iv), 42, 45, 47; `D-720` ⑥ (i)(ii); mở lại rồi chốt lại kỳ (`D-577` (6)); đơn đối soát COD sau 10 ngày ⇒ cờ của ô cũ về `false`; đơn `Matched` **sau** khi chốt kỳ ⇒ 0 dòng lệch (`D-726` ⑥) | 600 | 5, 7a |
| **8** Vòng quay | `KyVongQuay`, `TinhVongQuay`, bộ ghi, bộ so, R4 thêm `VongQuay` | TC-13 (phần vòng quay), 25, 28; `D-723` ⑥ (i)–(iv); `D-724` ⑥ (kho A bán 3, online 5 trống kho ⇒ cả hai dòng kho `CostMissing`); tháng và quý cùng `PeriodEnd` cùng lệch ⇒ hai dòng lệch. Đối chứng âm: xoá theo `PeriodStart` ⇒ `D-723` ⑥ (i) đỏ | 550 | 4b, 5 |
| **9a** API tồn kho | App service, controller, hai quyền, bốn cờ đọc, `FactLinesWithoutWarehouse`; **không** có `aging` | TC-01, 02, 03, 12, 14, 19, 20, 40, 44; `D-724` ⑥ phần nhãn; kỳ đang chạy ⇒ rỗng | 550 | 8 |
| **9b** API kênh | App service, controller, luật gộp | TC-39 (i)(v), 43 (vi), 44 | 500 | 7b |
| **9c** Tuổi tồn | `TinhTuoiTon`, `GET aging` | `D-725` ⑥: tồn 10, nhập 4 cách 5 ngày, 3 cách 40 ngày ⇒ 4/3/0/0/0, không rõ 3; tổng sáu nhóm = `ClosingOnHand` | 200 | 9a, **chữ ký người cho `D-725`** |
| **10** Xuất tệp / drift / dọn dữ liệu | `XlsxDonGian`, hai `POST export`, `GET drift`, job dọn (mặc định tắt) | TC-24, 26, 34, 36, 39 (iv) | 600 | 9a, 9b |

Người không ký `D-725` thì bỏ hẳn 9c và F2b (endpoint `aging` không được tạo); không lát nào khác phụ thuộc hai lát đó.

1a, 3, 6 độc lập nhau. `D-719` (5): `W33-2` không đóng khi 1b chưa xong. Hỏng giữa chừng thì dừng được sau 1b, 5, 7b, 8, 10: mỗi điểm đó số nào đã hiện thì đã có đối chiếu.

TC-10, 11, 23, 35 chạy lại ở lát 10. TC-21 làm ở lát 7b cùng TC-47. TC-29 thuộc Pricing (`WP-17`), chạy lại.

### 9.2 `W33-3` — FE

| Lát | Nội dung |
|---|---|
| **F1** | `report/turnover`: bảng vòng quay, lọc kỳ/kho/phân loại; gọi `/cost` **chỉ** khi có `Reports.GrossMargin`; nhãn T+1, banner thiếu ngày; nhãn "chưa biết đơn xuất từ kho nào" (`D-724`) và "kỳ chưa kết thúc" (`D-723`) |
| **F2** | Cùng trang: tồn theo ngày của một SKU, hàng chậm/chết kèm số SKU `Unclassified` |
| **F2b** | Tuổi tồn: năm nhóm + "không rõ tuổi" + câu giải thích tính theo từng kho. Chỉ làm khi có 9c |
| **F3** | `report/channel`: bảng ngày × kênh × shop, so sánh kỳ; hai cột phí cạnh nhau; nhãn `D-573`, `D-574`, `D-692` |
| **F4** | Xu hướng (nét đứt cho hôm nay khi `isIntraday`), nút xuất tệp, hai mục menu trong `apps/admin-web/lib/menu.ts` với đúng quyền hẹp |

Kiểu lấy từ `schema.d.ts`, không khai tay. `null` ⇒ `—`, không bao giờ `0`. Ảnh so sánh che ngày hiện tại (`D-386`). Mỗi lát ≤ 600 dòng.

### 9.3 Tệp dự kiến chạm

| Nơi | Mới | Sửa |
|---|---|---|
| `Reporting.Domain` | `VanHanh/IKhoaBaoCao.cs`; `BaoCao/`: `TinhTonNgay`, `TapNgayTonKho`, `TinhVongQuay`, `KyVongQuay`, `TinhTuoiTon`, `NgayDemSuKien`; `BangTongHop/`: bốn entity; `Nguon/IUnclassifiedTaxSkuLookup.cs` | `RepRunLog`, `RepEnums`, `ReportingLockKeys`, `ReportingOptions`, `ReportingSettingDefinitionProvider`, `TinhLaiGop` |
| `Reporting.EntityFrameworkCore` | `KhoaBaoCao.cs`, thân khoá dùng chung | `CongKyChot.cs`, `ReportingDbContextModelCreatingExtensions.cs` |
| `Reporting.Application` | `KhungLuotChay`, `DonLuotChet`, `BoGhi/*`, `BoSo/*`, `DoiChieuBaoCaoService`, `LanHieuSuatKenh`, `ReportInventoryDailyWorker`, hai app service, `XlsxDonGian` | `ReportRebuildWorker`, `ReportingAggregationWorker`, `ReportAdminAppService`, `ReportingApplicationModule`, tệp `.csproj` |
| `Reporting.Application.Contracts` | Hai interface + DTO | `IReportAdminAppService`, `ReportingAdminDtos` |
| Inventory, Sales, ChannelHub | Cổng đọc ở Contracts, lớp cài ở Application; `StockMovementEffect` ở `Inventory.Domain` | Hai tệp `*DbContextModelCreatingExtensions` (index) |
| `src/` | Lớp cài cổng thuế; hai controller; hai migration | `eCommerceConsts`, `eCommercePermissionDefinitionProvider`, `eCommerceDbContext`, `ReportsController` |
| `test/` | Tệp ca theo lát | `RepBatBienTests` (TC02, TC13, TC15, TC16, TC20, TC32), `Wp08BaoCaoTests`, `BatBienPhanQuyenTests`, `RangBuocChuaAnhXa.txt` |
| `apps/admin-web`, `packages/api-client` | Hai trang + component | `lib/menu.ts`, `lib/report.ts`, `schema.d.ts` (sinh) |

`TC16` (mọi lệnh xoá nằm trong một tệp và lọc theo ngày) phải mở danh sách tệp cho ba bộ ghi, giữ điều kiện lọc theo `BusinessDate ==`, riêng bộ ghi `VongQuay` là `PeriodEnd ==`. Lọc theo `PeriodStart ==` phải làm ca này đỏ (`D-723` (2)).

---

## 10. Rủi ro & đường lùi

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| K1 | **SKU nào có bán online trong kỳ cũng không có vòng quay**, kể cả phần bán tại quầy, vì mọi fact `DonHang` đang trống kho (§1.1). Danh sách hàng chậm chỉ còn hàng chết. Số không sai, nhưng báo cáo gần như chưa dùng được | `D-724`: `CostMissing` + nhãn thiếu kho. Hết khi đơn có kho (`D-727`, người chọn WP), rồi rebuild `BanHang` → `VongQuay`; không sửa code |
| K2 | Một SKU có sổ cái cộng ra âm làm dừng ảnh tồn của cả tenant, mỗi đêm | Đúng `D-721` (4)(β). Log nêu đích danh kho và SKU; gauge báo sau 28 giờ |
| K3 | Câu số dư đầu chạm 30 s ở khoảng 15 triệu bút toán | §5.3: log thời gian, `Warning` ở 10 s |
| K4 | Bút toán lùi 300 ngày ⇒ L1 ghi lại 300 ngày. Chưa đo tốc độ ghi 50.000 dòng/ngày; ước 10–20 s/ngày | Chỉ chạy đêm, không giữ khoá của `REP-002`. `qa` đo cùng NFR-002 |
| K5 | Chốt kỳ 31 ngày: một lần quét số dư (khoảng 9 s ở 5 triệu dòng) + 31 lần so ngày, sát ngưỡng 30 s của NFR-013 | Quét một lần cho cả khoảng; đo tay trước release; vượt thì so tổng theo kho trước, lệch mới xuống SKU |
| K6 | Hai cột lãi gộp cao hơn thật vì đơn chưa có số phí (`REP-002-arch` K7) | `D-692`: hai số đếm + nhãn |
| K7 | Nhóm tiền kênh bằng 0 ở production khi cờ mốc giao bật mà chưa có vận đơn thật | Theo đúng `REP-002`, cùng điều kiện bật cờ (`D-700`) |

**Công tắc:** `Reporting:BaoCaoTonKhoKenh` trong `ReportingOptions`, mặc định `true`. Đặt `false` và khởi động lại Host:

- L1, L2, L3 của `REP-003` không chạy; rebuild phép chiếu 2, 3, 4 ⇒ `0013`.
- Đối chiếu mặc định và phép đếm lúc chốt kỳ chỉ còn `BanHang`, `TonKho`: chốt kỳ trở lại đúng như trước `WP-33`.
- Dữ liệu để nguyên; API vẫn đọc được số cũ, FE thấy gauge và `LastAggregatedAtUtc` cũ.
- Bước dọn lượt chết §4 **không** theo công tắc này.

**Lùi về bản code trước `WP-33`:** đặt công tắc `false` trước, rồi kiểm hai điều bằng câu đọc: không còn lượt `Queued`/`Running` có `Projection ≥ 2`, và không còn dòng lệch mở có `Projection ≥ 2`. Điều thứ nhất sai thì worker cũ rebuild nhầm doanh thu; điều thứ hai sai thì bản cũ ném `0014` mãi vì nó đếm mọi dòng mở mà không biết đóng dòng của phép chiếu lạ. Xử lý hai loại dòng này khi còn ở bản mới (chờ lượt xong; rebuild rồi đối chiếu). Còn dòng của kỳ đã chốt thì dừng, hỏi người.

---

## 11. Đo & quan sát

| Đo gì | Ở đâu | Ngưỡng |
|---|---|---|
| Câu số dư đầu | Log `DurationMs`, số nhóm | 10 s `Warning`; 30 s là hỏng |
| Một ngày 100.000 bút toán × 50.000 SKU | Integration, lát 4a | < 5 phút (NFR-002) |
| Giữ khoá lúc chốt kỳ | Log `DurationMs` | 30 s (NFR-013) |
| Độ trễ làn | `reporting_watermark_lag_seconds` | Kênh 900 s, tồn kho 100.800 s |
| Hết hạn chờ khoá | `lock_timeout_total{module=reporting}` | Có là xem |

0 tên metric mới.

---

## 12. docDeviation — SRS `rep-003` v0.9 cần `ba` sửa

Trước lượt ký phần chênh. Không mục nào đổi công thức tiền đã ký.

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

---

## 13. Câu hỏi đã đóng

DEC tạm chốt cả sáu ngày 28/12/2026; người ký lại cùng phần chênh SRS, trước code `W33-2`. Không còn câu nào chặn lát thi công, trừ 9c và F2b chờ chữ ký `D-725`.

| # | Câu hỏi | Chốt | Áp ở |
|---|---|---|---|
| **AQ1** | Bút toán lùi vào kỳ đã chốt: nối tồn đầu ngày mở thế nào? | `D-722`: theo sổ cái, ô kỳ chốt đứng yên, chỗ hở là dòng lệch mở | §5.3, §5.4, §5.6 |
| **AQ2** | Cổng kỳ chốt của dòng vòng quay khi kỳ dài hơn kỳ chốt | `D-723`: xét `PeriodEnd`; ô, khoá, lệnh xoá theo `PeriodEnd`; thiếu dòng là lệch | §3.2, §5.1, §5.4, §5.6, §9.3 |
| **AQ3** | Kỳ đang chạy có dòng vòng quay không? | `D-723` (4): không | §5.1, §5.4, §6.4 |
| **AQ4** | Fact không có kho | `D-724`: mọi dòng kho của SKU là `CostMissing`, nhãn thiếu kho. Đường ghi kho của đơn: `D-727`, chờ người chọn WP | §5.4, §6.4, §10 K1 |
| **AQ5** | Công thức tuổi tồn | `D-725`: phân cho lần nhập gần nhất trước, nhóm "không rõ tuổi" | §6.4, §9.1 lát 9c, F2b |
| **AQ6** | `CodUnreconciled` bật khi nào? | `D-726`: `CodAmount` khác `0` hoặc trống, và chưa đối soát xong; bộ so không so | §5.5, §5.6 |

---

## 14. Tự kiểm

- Mỗi hợp đồng mới có bên gọi thật (§6.1); mỗi bảng có module chủ và đường lùi (§7).
- Chiều phụ thuộc: không module nguồn nào tham chiếu Reporting; Reporting không tham chiếu app (§2).
- Đã đọc code thật cho mọi `file:dòng`; ba chỗ là suy luận và ghi rõ: hành vi khi Redis lỗi (V17), tốc độ ghi 50.000 dòng (K4), ngưỡng 15 triệu bút toán (K3, suy từ số đo 5 triệu).
- Không endpoint hay trường NCC nào được giả định.

## 15. Lịch sử

| Phiên bản | Ngày | Thay đổi |
|---|---|---|
| v0.1 | 28/12/2026 | Bản đầu (`N322`, `W33-1`): khoá và lượt chết (`D-719`), nguồn nhóm tiền (`D-720`), cộng dồn sổ cái (`D-721`), hai migration, 14 lát BE, 4 lát FE, 18 docDeviation, 6 câu mở |
| v0.2 | 28/12/2026 | Áp `D-722`…`D-727` (`N322`): ô `VongQuay` theo `PeriodEnd`; thiếu dòng vòng quay là lệch; nhãn thiếu kho; tuổi tồn tách thành lát 9c, F2b; bộ so bỏ `CodUnreconciled`; thêm V19–V25; đóng AQ1–AQ6. Schema không đổi so với v0.1 |

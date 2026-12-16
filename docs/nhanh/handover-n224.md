# Handover N224 — WP-31 / hàng `W31-2` (chuỗi `gd3-2`) — F3 BE lát `2b` (Customers additive + cổng A1–A3 + CR POS)

> Phiên `N224` · chuỗi `gd3-2` · WP-31 · hàng `W31-2` (`loai=code`, `F3 BE`; vai ORCH · be · qa · decider) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12/12/2026.
> Hàng `W31-2` **chưa xong**: lát `2b` xong (4 commit, chia `2b-1…2b-4`); còn lát `2c` (app service, controller, worker, ETO, metric, `gen:api`) ⇒ `PH dodang`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** · `dotnet test test/eCommerce.Tests` **3012/3012** · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS · `__EFMigrationsHistory` mới nhất `20261212003706_Added_Loyalty_Points` · postgres + redis healthy | — |
| `2b-1` Customers additive (`be`+`qa`) | `ICustomerLedger` +`DaoBanHangCoKetQuaAsync`/`GhiNhanTraHangCoKetQuaAsync` (trả `KetQuaDaoSoKhach?`), 2 method `bool` cũ gọi method mới; `CustomerDtoTuEntity.Chep` gán `Points` + 10 trường WP-07 (một hàm, `SaoChep` bị gỡ). Unit **3012 → 3030** (+18), 7 negative control đỏ→xanh | `620216f` |
| `2b-2` cổng A1 (`be`+`qa`) | `ILoyaltyEarnGateway` (A1) + `LoyaltyEarnGateway` + `LoyaltyUowLockHolder` (khoá giữ tới hết UoW, nhả đúng 1 lần ở `OnCompleted`/`Failed`/`Disposed`) + `LoyaltyAccountResolver` (tạo lười trong UoW `requiresNew`, bắt `23505`); `AbpDbConcurrencyException ⇒ 0005` (`D-498`); Host `[DependsOn]` + `ProjectReference`. Unit **3030 → 3118**, integration +7 (Testcontainers PG17 + Redis7). 15 negative control | `1860f03` |
| `DEFECT-1` (do `qa` bắt) | khách được đọc **trước** khoá `Redeem` ⇒ lượt tiêu thứ 2 hợp lệ vẫn `0005` (`ConcurrencyStamp` cũ). `be` dời khoá `Redeem` lên đầu `GhiNhanAsync`; `qa` thêm 3 ca + NC-13/INC-4. **Thứ tự khoá thực tế = `Redeem → Account`** (arch ghi ngược — §5 #2) | `1860f03` |
| `decider` `D-499` | Q1: rule hiệu lực chọn theo **ngày kinh doanh VN (UTC+7)**, khung `[From, To)` (`D-47`, `D-177 ③`); Q2: mọi `BalanceAfter` của một lời gọi sổ khách = cùng `Customer.Points` đọc lại (số dư sau chứng từ, không số dư chạy). `check-agent-artifact.ps1 -Kind decision -Id D-499` exit 0 | `1860f03` |
| `2b-3` cổng A2 (huỷ) + A3 (đảo điểm trả) (`be`+`qa`) | `HuyDiemHoaDonBanLeAsync`, `GhiNhanDaoDiemTraHangBanLeAsync` (9 tham số, `D-491`), `E_còn = E − Σ|Reversal RetailReturn|` (`D-495`). Unit **3118 → 3183** (+65), integration +8 (15/15). 8 negative control (3 đột biến đầu không đỏ ⇒ `qa` thêm ca rồi mới đỏ) | `6d0a636` |
| `2b-4` CR POS (`be`+`qa`) | `Pos` gọi cổng A1/A2/A3 thay `ICustomerLedger`; `RetailBill.GanDiemTich`, `RetailReturn.GanDiemThuHoi`; hàm thuần `TinhDiemTraHang` (`T`/`V`/`V_trước` theo dòng, chụp trước/sau `foreach`); log `[LOY-D491]` bỏ qua `PointsEarned`/`PointsReversed` của client; 0 lời gọi `ICustomerLedger` trong `modules/**` ngoài Customers/Loyalty. Unit **3183 → 3226** (+43), integration +12 (`PostgreSqlLoyaltyPosCrTests`). 10 negative control (3 đột biến đầu không đỏ ⇒ thêm ca) | `f415e1d` |
| Khởi động Host thật (DI) | `be` dựng dự án tạm `artifacts/di-probe-n224` (đã xoá) chạy đúng chuỗi `Program.cs` của Host trên DB dev 5433 + Redis 6380: resolve được `ILoyaltyEarnGateway`, `LoyaltyAccountResolver`, `LoyaltyUowLockHolder`, `RetailBillAppService`, `RetailReturnAppService`. **0** đổi DB dev, tiến trình đã dừng | — |

**Số đo cuối (ORCH tự chạy lại sau `2b-4`):** `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** (bằng baseline, **0 warning mới**) · unit **3226/3226** (baseline 3012, **+214**) · integration đầy đủ `dotnet test test/eCommerce.IntegrationTests` **411/411** (12 phút 12 giây; baseline 384 + 27) · `hooks.test.mjs` 49/49 (đo ở mở phiên; `.claude/**` không đổi) · `kiem-link-tai-lieu.ps1` PASS (qa đã chạy ở từng lát). Migration **không** đổi (không `migrations add`, không áp DB).

**Chưa chạy `kiem-tat-ca.ps1` (G3 đầy đủ) ở phiên này** — chỉ chạy từng phần (build, unit, integration). Hai ca đỏ `B2`/`Y1` của `test-cong-kiem` có từ `N210` (xem `handover-n223.md` §1) nên G3 đầy đủ vẫn sẽ `exit 1` vì lý do đó; G3 chính thức thuộc `dong-wp` (`W31-5`, Linux).

Tệp đổi: `modules/Loyalty/**` (Application + Contracts) · `modules/Customers/**` (4 tệp, additive) · `modules/Pos/**` (Application + Domain + csproj + `TinhDiemTraHang.cs`) · `src/eCommerce.HttpApi.Host/**` (csproj + `[DependsOn]`) · `test/**` (qa) · `docs/tests/LOY-001-testplan.md` (mới, tạo ở `2b-1`) · `docs/nhanh/decisions.md` (`D-499`) · `docs/agents/hang-doi-xem-lai.md` · tệp này. **0** đổi schema/migration/OpenAPI/DTO công khai.

## 2. Chưa xong / cắt giữa

Hàng `W31-2` còn **lát `2c`** (arch §7), cắt ở **điểm xanh** (build + unit + integration xanh, cây sạch, không có stash):

- `ILoyaltyAppService` (+ `GET adjustments`) + `LoyaltyController` v1 (`/api/v1/loyalty`); permission `Loyalty.*` (`eCommerceConsts.Permissions`) + provider; Setting (`Loyalty:AdjustApprovalThreshold`, …); seed `Loyalty:SeedRule:*` (`D-492`); `IIdempotencyGuard` (ngoại lệ B2 có chủ `D-490`: **chỉ** namespace `eCommerce.Messaging.Idempotency`); `LoyaltyExpiryWorker` (TẮT); **`IOrderExistenceProbe` + hiện thực chỉ đọc ở `Sales.Application` + `LoyaltyOrphanRedemptionWorker`** (`D-490`); 7 metric (`eCommerceMetricNames`); ETO (`INotificationEvent`, `onUnitOfWorkComplete + useOutbox`); `pnpm gen:api` (không đổi `schema.d.ts` ngoài phần Loyalty); ma trận 200/401/403; test ranh giới 2 ngoại lệ; `TC-15…18, 20, 22…25, 28, 34…42, 50`.
- ORCH chạy **`tools/route-check.ps1`** ở `2c` (nợ `N222` §5 #3: `CustomerReturnGateway`/`PosStockGateway` có thể lộ route; route-check cũng chứng minh không có route `loyalty-earn-gateway`). Phiên này **không** chạy vì script tự khởi động Host và đụng cờ đổi mật khẩu `admin` ở DB dev.
- **CR POS đã vào nhánh cùng migration** (đúng `D-168` (6)/`D-489` (2)(b)); vẫn **không** FF vào `tich-hop/gd3-2` cho tới `W31-5`.

## 3. Migration đã áp

Không có migration mới ở phiên này. DB dev giữ `20261212003706_Added_Loyalty_Points` (áp ở `N223`, dump `artifacts/pg-dump/N223-W31-2.dump` 197.121 byte). Không `pg_dump` mới (không chạm DB dev).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-499` | `TẠM CHỐT (DEC)` | Rule chọn theo ngày kinh doanh VN (UTC+7), khung `[EffectiveFrom, EffectiveTo)`, một hàm dùng cho A1/B1/`redeem`/worker; mọi `BalanceAfter` của một lời gọi sổ khách = cùng `Points` đọc lại. `reviewBefore = rev lát W31-2b · merge main`; tin cậy VỪA. Việc kèm: `ba` làm rõ SRS §3 dòng ~239 + `BR-007` và arch §3.1 A1 + §5.1 (§5 #1) |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **BA đồng bộ SRS + arch as-built — chặn mở `W31-4`** (gộp §5.1 của `N223`): thêm (a) `D-499` (ngày VN `[From, To)`; `BalanceAfter` chung); (b) **thứ tự khoá `Redeem → Account`** (arch §3.1/§5.1 ghi `Account → Redeem`; đảo sau `DEFECT-1`; A2/A3 cũng `Redeem` trước khi đọc khách; A3 thêm `Reverse`); (c) A2/A3 **không** ném `0009` và không tạo account (đường sửa sai) — `be` chọn trong phạm vi hợp đồng, **chưa có tài liệu nói**; (d) `KetQuaHuyDiemBanLe.DiemDaDao` = điểm **tích** thực đã đảo (≥ 0, độ lớn `Reversal`), không phải số ròng của sổ khách; (e) `Reversal` A2 = −(`DiemDaDao` ròng + đã tiêu); (f) A3 không có tham số thời gian ⇒ `OccurredAtUtc` của `Reversal` = `DateTime.UtcNow` (A2 dùng `input.OccurredAtUtc ?? UtcNow`) — **cân nhắc `IClock`** khi sửa ctor ở `2c`. Và tồn đọng `N223` §5.1 (SRS `RowVersion`/`VoidReason`/`0015` ở `T<0`). `arch` sửa `-arch.md`, `ba` sửa SRS.
2. **Câu chữ ↔ code (đã sửa chú thích):** `XungDot` chỉ bọc `AbpDbConcurrencyException ⇒ 0005`; `23505` của unique sổ cái nổi lên **thô** (rollback cả UoW). Huỷ/trả lần 2 chỉ khoá bằng unique DB; huỷ lần 2 hoá đơn **không có** lô tiêu không có guard máy trạng thái (an toàn nhờ `RetailBill.Huy()` trả `false` lần 2 ở Pos). `rev` quyết có cần bọc `23505 ⇒ 0005` có mã không.
3. **Test reflection `IRemoteService` (arch §3.1) chỉ quét `Loyalty.Application` + `Pos.Application`**: `PosStockGateway` và `CustomerReturnGateway` nằm ở `Inventory.Application` (ngoài assembly quét) ⇒ nợ #3 của `N222` vẫn **chưa đo**; `2c` chạy `route-check`.
4. **Hoãn có lý do (testplan §12.2):** HTTP `/api/v1/pos/*` với Inventory thật (đã có `Wp06PosApiHopDongTests` + probe WP-06); `TC-49` (10.000 bút toán) thuộc `2c`/`W31-4`; `TC-16` (2 process Redis) chưa có — `W31-4`. Testplan còn "chưa phủ": `BR-002, 008 (bên gọi), 012, 013, 022, 023, 024`.
5. **`be` chọn `Interlocked` + 3 đường nhả khoá; khách đọc sớm bị track** ⇒ đua cùng khách ⇒ `AbpDbConcurrencyException ⇒ 0005` (thử lại được, không lệch số). `Timings.*Ttl` không dùng được (ABP `TryAcquireAsync` chỉ nhận thời hạn chờ).
6. `GanDiemTich`/`GanDiemThuHoi` dùng chung `Pos:0015` cho âm lẫn gọi sai thứ tự; `GanDiemTich` gắn `0` hai lần không ném (vô hại); `PosApplicationModule.cs:15` còn chú thích cũ nhắc `ICustomerLedger`. Ctor `RetailBillAppService` thêm `IRepository<RetailReturn,Guid>` (ai dựng bằng `new` phải thêm).
7. **Huỷ-sau-trả vẫn đảo `tienHang` toàn phần ở sổ khách** (`AccumulatedAmount` kẹp 0) — nợ có chủ `Pos` (arch §3.1 A2, `D-491` (3)), test cố ý không khẳng định.
8. **`rev` phải soát:** `PostgreSqlSchemaTests.F1 121→126` (từ `N223`); 8 + 10 + 7 + 12 + … đột biến **làm thủ công** (script `negative-control.ps1` từ chối tệp chưa commit, exit 3) — đã có SHA256 trước = sau và mở log đỏ; `D-499` `reviewBefore`.
9. **Còn nguyên:** nợ `N222` §5 #2 (POS hoàn tiền theo `UnitPrice` trước chiết khấu), #4 (điểm chặn release), nợ `N220` §5/`N221` §5 (#6–#9), `B2`/`Y1` của `test-cong-kiem` (chủ `ops`/người, từ `N210`).
10. `git push` luôn `git push origin feat/gd3-wp31-diem-thuong` (upstream là `tich-hop/gd3-2`). Tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked, không `git add`.
11. Hàng rào agent: cảnh báo "thiếu khối JSON cuối" ở `be`/`qa` là **dương tính giả** (mọi báo cáo đều có khối JSON — cùng mẫu `N221`–`N223`); không có ghi ngoài vùng.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Xoá tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 2 | Câu cũ `N220` §5, `N217`/`N218` (PR nháp `tich-hop/gd3-2` → `main`) | như `N220` | — | như `N220` |
| 3 | `.claude/scopes.json` cho `be` ghi `test/**`? (`N223` §5 #3) | **Giữ nguyên scopes**; quy trình `be` → `qa` chạy ổn 4 lát liền | dùng `qa` viết test sau mỗi lát | người quyết |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W31-2` (xong lát `2b`) → mở lại `W31-2` làm lát `2c`.**

- `PH next` trả `W31-2` (đang `dodang`); `PH start -Id W31-2` rồi làm **đúng lát `2c`** (§2). `2c` rất lớn (> 600 dòng) ⇒ chia nhỏ **ít nhất 3 lượt `be`** (ví dụ: ① permission + Setting + seed + app service đọc/`preview`; ② `redeem`/`void`/`adjust`/`approve` + `IIdempotencyGuard` + controller; ③ worker + `IOrderExistenceProbe` + metric + ETO), `qa` sau **mỗi** lượt (tuần tự; `be` không ghi `test/**`). Memory: gọi vai song song làm hook báo ghi ngoài vùng giả.
- Đầu phiên: baseline (build 0 error / 8 warning, unit **3226**, `hooks` 49/49), kiểm `__EFMigrationsHistory`; **không** `migrations add` (`2c` không đổi schema; nếu cần cột ⇒ dừng báo).
- Trước `W31-4`: `ba` + `arch` đồng bộ as-built (§5.1); sau đó DOCREV kiểm nhanh.

```text
Trạng thái phiên: DỞ DANG W31-2 (xong lát 2b) → mở lại W31-2 làm lát 2c.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `620216f` (2b-1) · `1860f03` (2b-2 + `D-499`) · `6d0a636` (2b-3) · `f415e1d` (2b-4) đã push; commit đóng phiên + push — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-2` **không** phải hàng `dong-wp` ⇒ không đẩy.
- **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `be` | 5 (2b-1, 2b-2 + 1 `SendMessage` sửa `DEFECT-1`, 2b-3, 2b-4) | 0 ghi ngoài vùng; lát 2b-4 kiểm DI bằng dự án tạm (đã xoá) |
| `qa` | 4 (+ 3 `SendMessage`) | 0 ghi ngoài vùng; 3 + 3 đột biến đầu không đỏ ⇒ thêm ca rồi mới đỏ (đúng quy trình) |
| `decider` | 1 | `D-499` |
| ORCH | — | `PH`, baseline, tự đo lại build/unit/integration, commit/push, handover |

Số lần chặn dừng: 0. Cảnh báo "thiếu JSON": dương tính giả (§5.11). Ngoài vùng lọt: 0. Hạn mức `/usage`: chưa đo.

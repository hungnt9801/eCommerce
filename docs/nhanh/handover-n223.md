# Handover N223 — WP-31 / hàng `W31-2` (chuỗi `gd3-2`) — F3 BE lát `2a` (khung module + domain + EF + migration `Added_Loyalty_Points`)

> Phiên `N223` · chuỗi `gd3-2` · WP-31 · hàng `W31-2` (`loai=code`, `F3 BE`; vai ORCH · arch · be · qa · decider) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12/12/2026.
> Hàng `W31-2` **chưa xong**: arch §7 chia BE thành `2a/2b/2c`; phiên này làm **`2a`** (bảng phiên chỉ có một hàng `W31-2`, không tự thêm hàng ⇒ `PH dodang`).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** (Sales `MarketplaceIntakeAppService`, có sẵn) · `dotnet test test/eCommerce.Tests` **2906/2906** · `hooks.test.mjs` **49/49** · `docker compose ps` postgres + redis healthy | — |
| `arch` sửa chữ theo `D-495` (4) | 4 mục P2 #1 (`RetailReturnIds`), P3 #2/#3/#4; ORCH soát `git diff -U0`: 10 hunk, đều thuộc 4 mục · `kiem-link-tai-lieu.ps1` PASS | `ccb80ee` |
| `be` lát 2a-1 — khung module `modules/Loyalty/*` (4 project, `*Module`, vào `eCommerce.slnx`, 0 gói NuGet mới), entity + máy trạng thái (`Account`, `Redemption`, `Adjustment`, lô, sổ), hàm thuần (`Floor2`, FIFO, giảm lô `D-167` (3), thu hồi `D-165`), `LoyaltyErrorCodes`/`LockKeys`/`Consts` | build 0 error, 8 warning (không đổi) | `a16ec44` |
| `qa` áp test (vì `be` **không** có vùng ghi `test/**` — hàng rào báo "ghi ngoài vùng" đúng: ORCH chép bản nháp sang `artifacts/agents/n223-be-test-nhap/`, `git restore`/xoá, rồi `qa` áp) | unit **2906 → 3000** (73 ca `be` + 21 ca `qa`), 0 fail | `a16ec44` |
| `decider` `D-497` (`ReferenceType` = chuỗi 8 giá trị theo arch §3.2; bỏ `RequestedAtUtc`) · `D-498` (token đồng thời 3 aggregate = `ConcurrencyStamp` ABP, **không** `RowVersion`; `LoyCreditLots` giữ `xmin`) | `check-agent-artifact.ps1 -Kind decision` exit 0 cho từng `-Id` | `0106fe7` |
| `be` lát 2a-2 — `ConfigureLoyalty` + 7 `DbSet` + nối `eCommerceDbContext`, migration EF sinh `20261212003706_Added_Loyalty_Points` (7 `CreateTable`, 0 `ALTER` bảng module khác; SQL thô: `btree_gist`, `EXCLUDE` `EX_LoyProgramRules_Tenant_Window`, hàm + trigger append-only `LoyLedgerEntries`) | `migrations has-pending-model-changes` sạch · `migrations script` 0 lần `RowVersion` · 5 unique `NULLS NOT DISTINCT` thật (không cần SQL thô) — `be` kiểm trên DB tạm rồi drop | `0106fe7` |
| `qa` lát 2a-2 — 12 ca unit hợp đồng mô hình + 28 ca integration `PostgreSqlLoyaltySchemaTests` (Testcontainers) + sinh lại `Assets/schema.sql` | unit **3012/3012** · integration **384/384** (356 + 28) · `PostgreSqlSchemaTests.F1` đổi `121 → 126` (+5 NND, tăng có chủ đích) · `RangBuocChuaAnhXa.txt` +19 dòng có lý do | `0106fe7` |
| Áp migration lên DB dev | `pg_dump` trước: `artifacts/pg-dump/N223-W31-2.dump` **197.121 byte** · `dotnet run --project src/eCommerce.DbMigrator --no-build` (môi trường Production) ⇒ `__EFMigrationsHistory` mới nhất `20261212003706_Added_Loyalty_Points`, **7** bảng `Loy*` | — |
| **G3** `kiem-tat-ca.ps1` (theo `D-438`) | cờ đổi mật khẩu **trước**: `ADMIN|true` (`kiem-db.ps1` exit 0) → `Dat-CoBuocDoiMatKhau -Bat $true` ⇒ `true`. Bước [1]–[14] **xanh** (build 0 lỗi, unit 3012, integration **384/384** 10 phút 42 giây, `gen:api` không đổi `schema.d.ts`, `kiem-db` 25/25). Bước [15] `test-cong-kiem` **74/76** ⇒ `kiem-tat-ca.ps1` **exit 1**. Sau G3: `kiem-db.ps1` **exit 0** (25/25) | — |

**2 ca đỏ của bước [15] có từ trước, không do phiên này gây ra** (`handover-n210.md` §5 đã ghi đúng "74/76 (`kiem-ngan-sach-bundle` B2, `nen-tang` Y1)"; phiên này **0** tệp `tools/` đổi): `B2` (tệp `tools/ngan-sach-bundle-baseline.ps1` ở working copy là CRLF, ca tiêm khối `…\n` không khớp) và `Y1` (3 launcher gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` — memory `ui-chain-clean-worktree-gate`). **Không nới cổng**; G3 chính thức của hàng thuộc `dong-wp` (G6 Linux, `W31-5`). Handover này **không** ghi "G3 exit 0".

Số đo cuối: `dotnet build` 0 error / 8 warning (bằng baseline, **0 warning mới**) · unit **3012** (baseline 2906, **+106**) · integration **384** · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS.

Tệp đổi: `modules/Loyalty/**` (mới, 4 project) · `src/eCommerce.EntityFrameworkCore/**` (DbContext, module, csproj, migration + snapshot) · `eCommerce.slnx` · `test/eCommerce.Tests/**` · `test/eCommerce.IntegrationTests/**` · `docs/features/loyalty/LOY-001-arch.md` · `docs/nhanh/decisions.md` · `docs/agents/hang-doi-xem-lai.md` · `agents/state/phien-gd3-2.json` · `docs/agents/bang-phien-gd3-2.md` · tệp này. **0** thay đổi POS/Customers/Sales.

## 2. Chưa xong / cắt giữa

Hàng `W31-2` còn **hai lát** (theo `LOY-001-arch.md` §7), cắt ở **điểm xanh** (build + unit + schema xanh, migration đã áp):

- **`2b`**: `Loyalty.Application(.Contracts)` — `ILoyaltyEarnGateway` A1–A3 + hiện thực (`ITransientDependency` + `[RemoteService(IsEnabled = false)]`), khoá xuyên UoW; `ICustomerLedger` thêm 2 method `…CoKetQuaAsync` + `CustomerDtoTuEntity.Tu` gán `Points` (§3.3 mục B); **CR POS** (`D-168`/`D-491`: 3 đường, `RetailBill.GanDiemTich`/`RetailReturn.GanDiemThuHoi`, hàm `T`/`V`/`V_trước` theo dòng, bỏ qua + log `PointsEarned`/`PointsReversed` của client); test reflection `IRemoteService`; `TC-12/13/26/27/48/52/53` + 4 ca `D-491` ⑥. **CR POS phải vào cùng lần FF với migration** (`D-168` (6), `D-489` (2)(b)) — migration đã có trên nhánh, nên `2b` **không** được tách khỏi lần đẩy vào `tich-hop/gd3-2`. Điểm xanh: build + unit + **khởi động Host thật** (DI).
- **`2c`**: `ILoyaltyAppService` + controller v1, permission/Setting/seed `Loyalty:SeedRule:*` (`D-492`), `IIdempotencyGuard`, worker hết hạn (TẮT), **`IOrderExistenceProbe` + `LoyaltyOrphanRedemptionWorker`** (`D-490`), 7 metric, ETO, `pnpm gen:api`, ma trận 200/401/403.

Không có tệp dở trên cây làm việc; không có stash.

## 3. Migration đã áp

| Migration | Áp ở đâu | Trước khi áp |
|---|---|---|
| `20261212003706_Added_Loyalty_Points` | DB dev `ecommerce` (cổng 5433), bằng `DbMigrator` | `artifacts/pg-dump/N223-W31-2.dump` — **197.121 byte** (Git Bash, `pg_dump -Fc`); đường lùi: `Down` (drop trigger + hàm + 7 bảng; giữ `btree_gist` vì `Tax` dùng chung), `be` đã chạy `Down` sạch trên DB tạm `loy_scratch_n223b` (đã drop) |

Lưu ý: `DbMigrator` chạy ở môi trường **Production** ⇒ bật cờ buộc đổi mật khẩu của `admin@abp.io` (đã `true` từ trước, `D-431`/`D-438`); sau G3 để `true`.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-497` | `TẠM CHỐT (DEC)` | `ReferenceType` = chuỗi `varchar(64)`, 8 giá trị theo arch §3.2 (`Order`, `RetailBill`, `RetailBillVoid`, `OrderReturn`, `RetailReturn`, `Redemption`, `CreditLot`, `Adjustment`); `ReferenceId` qua một hàm `IdOf` (`"D"`); bỏ `RequestedAtUtc` (= `CreationTime`) |
| `D-498` | `TẠM CHỐT (DEC)` | Token đồng thời của `LoyAccounts`/`LoyRedemptions`/`LoyAdjustmentRequests` = `ConcurrencyStamp` ABP (`D-32`), bỏ `RowVersion` (khuôn Promotions sinh cột `bytea` luôn NULL = token giả); `LoyCreditLots` giữ `xmin`; cấm `ExecuteUpdate`/SQL thô `UPDATE` trên 3 bảng; bắt `AbpDbConcurrencyException` ⇒ `Loyalty:0005` ở lát app |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **BA đồng bộ SRS + arch as-built — chặn mở `W31-4`** (gộp với S6 của `N222` §5.1, `D-494` (3)): SRS §5.2 hàng 1/4/7 còn ghi `RowVersion` (`D-498`) · thêm `LoyRedemptions.VoidReason varchar(512)` (có trong entity, không có trong SRS) · `CreatedAtUtc` = `CreationTime` (`D-497`) · bảng ánh xạ nguồn → `ReferenceType` · `TC-25` đổi sang `ConcurrencyStamp` · SRS §6.2 `0015` tự mâu thuẫn ở `T < 0` ("T<0 ⇒ ném" vs "E≤0 ∨ T≤0 ⇒ no-op"): code + `TC31/TC31c` giữ `E≤0 ⇒ 0; T<0 ⇒ ném 0015; T=0 ⇒ 0; rồi V_trước<0 ∨ V<V_trước ∨ V>T ⇒ ném` — **chủ SRS chốt câu chữ**. Arch §4: dòng 50/211/215/218 bỏ `RowVersion`; `AreNullsDistinct(false)` thực tế là annotation chuỗi `Npgsql:NullsDistinct` (project module không tham chiếu Npgsql). `arch` sửa tệp `-arch.md`, `ba` sửa SRS (`ba` bị `deny` tệp `*-arch.md`). Sau đó DOCREV kiểm nhanh.
2. **`rev` phải kiểm migration** (D-497 Q2 chưa có cổng máy): `LoyAdjustmentRequests` không có cột `RequestedAtUtc`/`CreatedAtUtc`, 3 bảng không có `RowVersion` (đã có ca unit `LoyaltyModelContractTests`).
3. **Trigger append-only chặn `UPDATE`/`DELETE` theo dòng, chưa chặn `TRUNCATE`** (`qa` ghi nhận) — `rev` quyết có cần `BEFORE TRUNCATE` không.
4. **`qa` đã sửa `PostgreSqlSchemaTests.F1` `121 → 126`** (+5 NND của Loyalty): `rev` soát đó là tăng có chủ đích, không phải nới.
5. **`AbpDbConcurrencyException` ⇒ `0005`** chưa làm (chưa có app service) — **`2b` bắt buộc** (ABP bọc `DbUpdateConcurrencyException`, bắt loại ABP). `ViPhamRangBuocDb` chưa ánh xạ 19 ràng buộc `Loy*` (ghi trong `RangBuocChuaAnhXa.txt`) — `2b` xem `UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType`/`UX_LoyRedemptions_*` có cần mã riêng không.
6. **Test của vai `be`**: `.claude/scopes.json` không cho `be` ghi `test/**` (tiền lệ `N217`: "không được ghi `test/**` nên `qa` áp test") dù `feature-pipeline` §2 ghi "BE: code + test đơn vị". Cách làm đã chạy ở phiên này: `be` code → `qa` áp/viết test ngay sau (tuần tự). Không sửa `.claude/**` (việc của người).
7. **Còn nguyên:** nợ `N222` §5 #2 (POS hoàn tiền theo `UnitPrice` trước chiết khấu), #3 (`CustomerReturnGateway`/`PosStockGateway` có thể lộ route — ORCH chạy `route-check` ở `2b`), #4 (điểm chặn release), nợ `N220` §5/`N221` §5 (#6–#9). `B2`/`Y1` của `test-cong-kiem` (xem §1) — chủ `ops`/người, nợ có từ `N210`.
8. `git push` luôn `git push origin feat/gd3-wp31-diem-thuong` (upstream của nhánh là `tich-hop/gd3-2`). Tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked, không `git add`.
9. Hàng rào agent: nhiều cảnh báo "thiếu khối JSON cuối" là **dương tính giả** (cả `be`, `qa`, `arch`, `decider` đều có khối JSON — cùng mẫu `N221`/`N222`); 1 cảnh báo **ghi ngoài vùng thật** (`be` ghi `test/**`) đã xử lý đúng quy trình (§1).

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Xoá tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 2 | Câu cũ `N220` §5, `N217`/`N218` (PR nháp `tich-hop/gd3-2` → `main`) | như `N220` | — | như `N220` |
| 3 | Sửa `.claude/scopes.json` cho `be` ghi `test/**` (hoặc sửa `feature-pipeline` §2 cho khớp "qa viết test")? | **Giữ nguyên scopes**, ghi rõ `qa` viết test ở `feature-pipeline` | dùng `qa` áp test | người quyết (việc ngoài `.claude/**` của agent) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W31-2` (xong lát `2a`) → mở lại `W31-2` làm lát `2b`.**

- `PH next` trả `W31-2` (đang `dodang`); `PH start -Id W31-2` rồi làm **đúng lát `2b`** (§2). `be` rồi `qa`, tuần tự; `be` không ghi `test/**`.
- Đầu phiên: baseline (build 0 error / 8 warning, unit **3012**, `hooks` 49/49), kiểm `__EFMigrationsHistory` có `Added_Loyalty_Points`; **không** `migrations add` thêm (`2b` không đổi schema).
- Trước `W31-4`: `ba` + `arch` đồng bộ as-built (§5.1).

```text
Trạng thái phiên: DỞ DANG W31-2 (xong lát 2a) → mở lại W31-2 làm lát 2b.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `ccb80ee` (arch) · `a16ec44` (2a-1) · `0106fe7` (2a-2) đã push; commit đóng phiên + push — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-2` **không** phải hàng `dong-wp` ⇒ không đẩy.
- **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `arch` | 1 | sửa chữ 4 mục; 0 ghi ngoài vùng |
| `be` | 2 (lát 2a-1; lát 2a-2 + 1 `SendMessage` áp `D-498`) | 1 ghi **ngoài vùng** (`test/**`) — đã xử lý (§1) |
| `qa` | 2 (1 + 1 `SendMessage`) | 0 ghi ngoài vùng |
| `decider` | 2 | `D-497`, `D-498` |
| ORCH | — | `PH`, `pg_dump`, `DbMigrator`, G3, handover |

Số lần chặn dừng: 0. Cảnh báo "thiếu JSON": dương tính giả (§5.9). Ngoài vùng lọt: 0 (1 đã phát hiện và xử lý). Hạn mức `/usage`: chưa đo.

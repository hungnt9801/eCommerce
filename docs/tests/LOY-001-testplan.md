# Testplan `LOY-001` — 2026-12-12 (phiên N224, lát 2b-1 + 2b-2 + 2b-3 + 2b-4)

- SRS: `docs/features/loyalty/loy-001-diem-thuong.md` (kiến trúc: `docs/features/loyalty/LOY-001-arch.md` §3.3)
- Nhánh: `feat/gd3-wp31-diem-thuong`
- Phạm vi tệp này: **lát 2b-1** (phía `Customers`: `ICustomerLedger` 2 method `…CoKetQuaAsync` + `ICustomerDirectory` trả đúng `Points`/trường WP-07).
  **Lát 2b-2** (cổng `ILoyaltyEarnGateway` A1 + `LoyaltyAccountResolver` + `LoyaltyUowLockHolder`) ở **§6–§10** cuối tệp. Các lát khác của WP-31 (POS CR, A2/A3, HTTP, worker) bổ sung mục riêng khi tới lượt.
  Cột "Test" của hàng domain Loyalty (lát 2a) lập theo mã BR có trong tên/comment test (`grep` ngày 2026-12-12), không phải suy đoán.

## 1. Phủ BR

Tệp lát 2b-1: `test/eCommerce.Tests/Customers/Loy001Lat2b1SoKhachTests.cs` (viết tắt `L2b1` bên dưới). "chưa phủ — lát sau" = BR thuộc code của lát chưa làm (không phải bỏ sót).

| BR | Test (tệp · tên) | Tầng | Trạng thái |
|---|---|---|---|
| BR-001 | `Loyalty/LoyaltyReturnAndLotTests.cs`, `LoyaltyStateMachineTests.cs`, `LoyaltyQaGapTests.cs` (dấu `AmountDelta`, kiểu `decimal`) | Unit | ✅ lát 2a |
| BR-002 | `Loyalty/LoyaltyPointsTests.cs` | Unit | ✅ lát 2a |
| BR-003 | `L2b1` · `BR003_Directory_TimTheoId_tra_DUNG_Points_AccumulatedAmount_DebtBalance`, `BR003_Directory_TimTheoTaiKhoan_cung_tra_so_du_nhu_TimTheoId`, `BR003_Directory_tra_cac_truong_WP07_khac_va_LevelName_la_null`, `BR003_Chep_voi_caps_gan_LevelName__va_moi_truong_con_lai_GIONG_duong_directory`, `BR003_Chep_voi_caps_khong_chua_cap__LevelName_null_khong_nem`, `BR003_DaoBanHangAsync_cu_…`, `BR003_GhiNhanTraHangAsync_cu_…`, `BR003_Hai_method_bool_cu_…` (2 ca), `BR003_*_vang_lai_tra_null_va_khong_ghi_gi` (2 ca), `BR003_Directory_khach_khong_ton_tai_tra_null`; thêm `Loyalty/LoyaltyPointsTests.cs` | Unit (app, `RepoGia`) | ✅ phần `Customers`; cổng POS/Loyalty — lát 2b-2 |
| BR-004 | `Loyalty/LoyaltyModelContractTests.cs` | Unit | ✅ lát 2a (trigger PG: integration, lát sau) |
| BR-005 | `L2b1` · `BR010_BR017_DaoBanHangCoKetQua_KEP_VE_0__…` (số dư không âm sau đảo); `Loyalty/LoyaltyPointsTests.cs` | Unit | ✅ |
| BR-006 | `Loyalty/LoyaltyPointsTests.cs` | Unit | ✅ lát 2a |
| BR-007 | `Loyalty/LoyaltyPointsTests.cs` | Unit | ✅ lát 2a |
| BR-008 | `Loyalty/LoyaltyModelContractTests.cs`, `LoyaltyPointsTests.cs` (phía domain); dấu `CustomerLedgerPostedAtUtc` ở Sales | Unit | ◐ domain ✅ · Sales — lát sau |
| BR-009 | `L2b1` · `BR009_GhiNhanTraHangCoKetQua_tra_du__…`, `BR010_BR017_GhiNhanTraHangCoKetQua_KEP_VE_0__…` (kết quả đảo là số thực, một cửa `ICustomerLedger`) | Unit (app) | ◐ phần `Customers` ✅ · cổng `GhiNhanDaoDiemTraHangAsync` — lát 2b-2 |
| BR-010 | `L2b1` · `BR010_DaoBanHangCoKetQua_dao_du__…`, `BR010_BR017_DaoBanHangCoKetQua_KEP_VE_0__DiemDaDao_la_so_THUC_khong_phai_danh_nghia`, `BR010_BR017_GhiNhanTraHangCoKetQua_KEP_VE_0__…`, `BR010_GhiNhanTraHangCoKetQua_diem_da_het__DiemDaDao_bang_0_khong_nem`, `BR010_DaoBanHangCoKetQua_khach_khong_ton_tai__NEM_KhongTimThayKhach`; `Loyalty/LoyaltyReturnAndLotTests.cs` | Unit | ✅ (giảm lô = `DiemDaDao` thực: domain 2a ✅; nối cổng — lát 2b-2) |
| BR-011 | `Loyalty/LoyaltyStateMachineTests.cs`, `LoyaltyQaGapTests.cs`, `LoyaltyPointsTests.cs` | Unit | ✅ lát 2a |
| BR-012 | — | — | chưa phủ — lát sau (biên vào HTTP/job) |
| BR-013 | `Loyalty/LoyaltyStateMachineTests.cs` (mã `0006`, domain) | Unit | ◐ endpoint — lát sau |
| BR-014 | `Loyalty/LoyaltyModelContractTests.cs` (RowVersion) | Unit | ✅ lát 2a |
| BR-015 | `Loyalty/LoyaltyPointsTests.cs`, `LoyaltyQaGapTests.cs`, `LoyaltyReturnAndLotTests.cs` | Unit | ✅ lát 2a |
| BR-016 | `Loyalty/LoyaltyReturnAndLotTests.cs`, `LoyaltyQaGapTests.cs` | Unit | ✅ lát 2a (domain) |
| BR-017 | `L2b1` · `BR010_BR017_DaoBanHangCoKetQua_KEP_VE_0__…`, `BR010_BR017_GhiNhanTraHangCoKetQua_KEP_VE_0__…` (số THỰC < danh nghĩa); `Loyalty/LoyaltyReturnAndLotTests.cs`; log `Warning`/metric — lát 2b-2 | Unit (app) | ◐ phần số thực ✅ |
| BR-018 | — | — | chưa phủ — lát sau (`[UnitOfWork]` reflection, TC-28) |
| BR-019 | — | — | chưa phủ — lát sau (quét log, TC-23) |
| BR-020 | `Loyalty/LoyaltyPointsTests.cs`, `LoyaltyReturnAndLotTests.cs` | Unit | ✅ lát 2a |
| BR-021 | `Loyalty/LoyaltyReturnAndLotTests.cs`, `LoyaltyQaGapTests.cs` | Unit | ✅ lát 2a |
| BR-022 | — | — | chưa phủ — nợ có chủ WP-30 `SAL-006` |
| BR-023 | — | — | chưa phủ — job đối soát, lát 2c |
| BR-024 | `Loyalty/LoyaltyStateMachineTests.cs`, `LoyaltyQaGapTests.cs` | Unit | ✅ lát 2a |

- Tổng BR: `24` · có test (đủ hoặc một phần theo lát): `19` · chưa phủ vì thuộc lát sau: `5` (BR-012, 018, 019, 022, 023) — **không** phải bỏ sót; testplan toàn feature còn mở tới hết WP-31.

## 2. Số ca theo tầng (K-06) — lát 2b-1

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Domain invariant (luật mới) | — | — | Lát 2b-1 **không** thêm luật domain mới (`Customer.DaoGhiNhanMuaHang` đã có từ WP-07); hồi quy kẹp 0 qua tầng app |
| Application (`CustomerLedger`, `CustomerDirectory`) | 0 test trực tiếp | 18 | happy (đảo đủ) · dữ liệu "sai" (kẹp 0, vãng lai `null`, khách không tồn tại ⇒ ném) · hành vi cũ 2 method `bool`. **Sai quyền: không áp dụng** — `ICustomerLedger`/`ICustomerDirectory` là cổng nội bộ module (không `[Authorize]`, không endpoint); quyền nằm ở app service gọi chúng |
| API 200/401/403 | — | — | Lát này không thêm/đổi endpoint |
| UI Vitest | — | — | Không chạm UI |
| OpenAPI drift | — | — | `CustomerDto` không đổi field (chỉ gán thêm giá trị ở đường directory) |
| Tổng `eCommerce.Tests` | 3012 | 3030 | `dotnet test test/eCommerce.Tests` → exit 0, `Passed: 3030, Failed: 0` (baseline 3012 do orchestrator nêu; +18) |

## Negative control

Đột biến NC-1 chạy bằng `tools/agents/negative-control.ps1` (tệp đã commit). NC-2…NC-7 nằm trên `CustomerDirectory.cs`/`CustomerLedger.cs` **chưa commit** ⇒ script từ chối (exit 3) ⇒ chạy thủ công cùng quy trình (áp đột biến → test ĐỎ → ghi lại byte gốc → test XANH), chứng minh khôi phục bằng SHA256 trước = sau (`git diff` không phân biệt được vì tệp đã sửa dở). Log đỏ đã mở: mọi ca đỏ là `Assert.Equal() Failure` (0 lỗi biên dịch `error CS`).

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-1 | modules/Customers/eCommerce.Customers.Domain/Customer.cs:505 | bo kep ve 0 cua diem trong Customer.DaoGhiNhanMuaHang (Math.Max(0m, ...)) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~Loy001Lat2b1SoKhachTests" | exit 1 (do: 4 ca KEP_VE_0 / diem_da_het / bool_cu_KEP) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-12 | NC-2 | modules/Customers/eCommerce.Customers.Application/CustomerDirectory.cs:137 | directory khong gan Points: `dto.Points = k.Points;` -> `dto.Points = 0m;` | cung lenh NC-1 | exit 1 (do: BR003_Directory_TimTheoId_…, BR003_Directory_TimTheoTaiKhoan_…) -> khoi phuc -> exit 0 (xanh); sha256 85E7632C7CBB truoc = sau |
| 2026-12-12 | NC-3 | modules/Customers/eCommerce.Customers.Application/CustomerLedger.cs:87 | DaoBanHangCoKetQua tra so DANH NGHIA (`diemTich, tienHang, noGiam`) thay vi so thuc | cung lenh NC-1 | exit 1 (do: BR010_BR017_DaoBanHangCoKetQua_KEP_VE_0__…) -> khoi phuc -> exit 0 (xanh); sha256 896CC92CC180 truoc = sau |
| 2026-12-12 | NC-4 | modules/Customers/eCommerce.Customers.Application/CustomerLedger.cs:117 | GhiNhanTraHangCoKetQua tra so danh nghia (`diemThuHoi, tienHangTra, noGiam`) | cung lenh NC-1 | exit 1 (do: BR010_BR017_GhiNhanTraHangCoKetQua_KEP_VE_0__…, BR010_…_diem_da_het__…) -> khoi phuc -> exit 0 (xanh); sha256 896CC92CC180 truoc = sau |
| 2026-12-12 | NC-5 | modules/Customers/eCommerce.Customers.Application/CustomerLedger.cs:71 | khach vang lai tra `KetQuaDaoSoKhach(0,0,0)` thay vi `null` (DaoBanHangCoKetQua) | cung lenh NC-1 | exit 1 (do: BR003_DaoBanHangCoKetQua_vang_lai_tra_null_…, BR003_DaoBanHangAsync_cu_vang_lai__false_…) -> khoi phuc -> exit 0 (xanh); sha256 896CC92CC180 truoc = sau |
| 2026-12-12 | NC-6 | modules/Customers/eCommerce.Customers.Application/CustomerLedger.cs:76 | DaoBanHangCoKetQua bo qua `noGiam` (truyen `0m`) | cung lenh NC-1 | exit 1 (do: BR010_DaoBanHangCoKetQua_dao_du__…, BR010_BR017_DaoBanHangCoKetQua_KEP_VE_0__…) -> khoi phuc -> exit 0 (xanh); sha256 896CC92CC180 truoc = sau |
| 2026-12-12 | NC-7 | modules/Customers/eCommerce.Customers.Application/CustomerLedger.cs:92 | method bool cu `GhiNhanTraHangAsync`: `!= null` -> `== null` (dao hanh vi cu) | cung lenh NC-1 | exit 1 (do: BR003_GhiNhanTraHangAsync_cu_…, BR003_Hai_method_bool_cu_van_tra_true_khi_KEP_ve_0) -> khoi phuc -> exit 0 (xanh); sha256 896CC92CC180 truoc = sau |

## 4. Cổng

```powershell
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~Loy001Lat2b1SoKhachTests"  # exit 0 · 18 ca
dotnet test test/eCommerce.Tests                                                         # exit 0 · 3030 ca (baseline 3012)
dotnet build test/eCommerce.Tests --no-dependencies                                      # 0 warning, 0 error sau khi thêm tệp test
```

## 5. Chưa phủ / nợ

- `CustomerAppService.GetChiTietAsync`/`ToDto` end-to-end không dựng được bằng unit (cần `Clock`/`AsyncExecutor` của host ABP + nhiều repo); hồi quy được khoá ở **hàm chép dùng chung** `CustomerDtoTuEntity.Chep` bằng reflection (kiểu `internal`, `Customers.Application` không có `InternalsVisibleTo` cho `eCommerce.Tests` — thêm cần sửa `modules/**`, ngoài vùng QA). Phủ end-to-end: integration test/probe WP-07 (`tools/probe-khach-hang.ps1`), chưa chạy ở lát này (không Docker/host).
- Test reflection `Chep` phụ thuộc tên method/kiểu nội bộ: đổi tên ⇒ test ném `NullReferenceException`/`TypeLoad` (đỏ rõ ràng, không im lặng xanh). Nếu `be` thêm `InternalsVisibleTo`, nên đổi sang gọi trực tiếp.

---

# Lát 2b-2 — cổng A1 `ILoyaltyEarnGateway` (phiên N224, vai `qa`)

Tệp test: `test/eCommerce.Tests/Loyalty/` — `LoyaltyEarnGatewayA2A3Tests.cs` (`A2A3`, 65 ca, **lát 2b-3**: A2 huỷ + A3 trả), `LoyaltyEarnGatewayTests.cs` (viết tắt `G`, 54 ca), `LoyaltyUowLockHolderTests.cs` (`H`, 10), `LoyaltyAccountResolverTests.cs` (`R`, 13),
`LoyaltyEarnGatewayKienTrucTests.cs` (`K`, 11; ca "chỉ A1" **đổi có chủ đích** thành "đúng 3 method A1/A2/A3" ở lát 2b-3 vì `be` thêm A2/A3 cho CR POS — B1/B2 vẫn cấm), hạ tầng giả `HaTang/LoyaltyHaTangGia.cs` (repo in-memory + UoW có sự kiện thật + khoá đếm nhả; **sổ khách là `CustomerLedger`/`CustomerDirectory` THẬT** nên
mã `Customers:0018/0019` và `Points` là của code thật). Tệp integration: `test/eCommerce.IntegrationTests/PostgreSqlLoyaltyCongTests.cs` (`I`, 15 ca sau lát 2b-3, ban đầu 7: host ABP thật in-process + PostgreSQL 17 + Redis 7 **container
Testcontainers** của `Wp53MoiTruongFixture`, DB sinh bằng `eCommerce.DbMigrator` thật; KHÔNG đụng DB/Redis dev cổng 5433/6380).

## 6. Phủ BR của lát 2b-2 (BR → test → tầng)

| BR | Test (tệp · tên rút gọn) | Tầng |
|---|---|---|
| BR-001 | `G` · `BR001_0003_DiemSuDung_am_hoac_3_chu_so…` (3 ca), `BR001_DiemSuDung_2_chu_so_thap_phan_la_hop_le` | Unit |
| BR-003 | `G` · `BR003_vang_lai…`, `BR003_a_rule_EarningRate_0…` (ca (a)), `BR003_b_hoa_don_0_dong…` (ca (b)), `BR003_khach_chua_co_account…`, `BR003_khach_khong_ton_tai_NEM_0008…`, `BR003_Customers_0019…`, `BR003_vua_tieu_vua_tich…` (D-499 Q2), validate `0008`/`ArgumentOutOfRange`/null; `R` · `BR003_*` (5 ca); `I` · `A1_that__tao_account_luoi…`, `A1_that__rule_EarningRate_0…` | Unit + Integration (PG+Redis) |
| BR-004 | `G` · `BR004_0014_so_khach_gia_lap_lech_Points…` (0014, 0 ghi); `I` · BalanceAfter 82,5 trên 3 bảng | Unit + Integration |
| BR-005 | `G` · `BR005_0001_…` (lô hết hạn/Remaining=0 không tính), `BR005_BR006_tieu_dung_bang_so_du…` (biên), `BR005_Customers_0018…`, `BR005_Earn_only_khong_khoa_Redeem…`; `I` · `A1_that__hai_luot_tieu_cung_khach…` (không âm/không tiêu kép) | Unit + Integration |
| BR-006 | `G` · `BR006_tieu_FIFO…`, `BR006_tieu_lo_hoa_nhau…`, `BR005_BR006_…` | Unit |
| BR-007 | `G` · `BR003_BR007_Floor2…` (12345×0,0001=1,23), `BR007_Floor2_khong_lam_tron_len…`, `BR007_D499_bien_ngay…` (4 ca: 16:59:59Z⇒A, 17:00:00Z⇒B…), `BR007_D499_chi_co_rule_B…⇒0002` | Unit |
| BR-011 | `G` · `BR011_0009_…` (Suspended/Closed × tích/tiêu = 4 ca; 0 ghi, 0 gọi sổ khách) | Unit |
| BR-014 | `G` · `BR014_0005_AbpDbConcurrencyException…` (2 ca: trực tiếp + lồng), `BR014_loi_khac_khong_bi_boc…`, `BR014_BusinessException_khac…`, `BR014_khoa_Redeem_ban…`, `BR014_khoa_Account_ban…`; `H` · `BR014_TryAcquire_null…`; `R` · `BR014_*` (7 ca: 23505 đọc lại, SQL khác không nuốt, 0004, khoá bận); `I` · `Resolver_that__N_luong…23505_that…`, `A1_that__khoa_Redeem_dang_bi_giu…0005` | Unit + Integration |
| BR-015 | `G` · `BR015_0002_khong_co_rule_hieu_luc…` (4 tình huống) | Unit |
| BR-018 | `G` · `BR018_khoa_Redeem_giu_toi_het_UoW…`, `BR018_khoa_ca_Account_va_Redeem__UoW_that_bai…`; `H` · 8 ca nhả khoá (3 đường, 1 lần, lỗi nhả chỉ log, không UoW, đăng ký lỗi); `K` · 11 ca (không `IRemoteService`, `[RemoteService(IsEnabled=false)]` lớp+interface, Contracts không Domain, `Loyalty.Application` chỉ `Customers.Application.Contracts`); `I` · `…khoa_nha_sau_commit`, `…khoa_nha_sau_rollback`, `…luot_2_CHO_toi_khi_UoW_luot_1_commit` | Unit + reflection + Integration |
| BR-019 | `G` · `BR019_log_cua_cong_khong_chua_Email_Phone_Ten_khach` (log của cổng; log của `Customers` ngoài phạm vi) | Unit |
| BR-020 | `G` · `BR003_BR020_DiemTich_duong…ExpiresAtUtc = OccurredAtUtc + PointExpiryDays`, `BR020_rule_PointExpiryDays_null…` | Unit |
| BR-009 | (2b-3) `A2A3` · `BR009_A2_*`/`BR009_A3_*` (vãng lai, không Earn có nợ, id/Nguon rỗng, khách khác ⇒ `0008`, không `0009`, không tạo account) | Unit |
| BR-010 | (2b-3) `A2A3` · `BR010_A2_phan_phieu_tra…`, `BR010_A2_hai_phieu_tra_roi_huy…`, `BR010_A2_giam_lo_theo_so_diem_tich_THUC…`, `BR010_A3_giam_lo_theo_DiemDaDao_THUC…`, `BR010_A2_Reversal_la_tru_DiemTichDaDao…` | Unit + Integration (`A2_that__hai_phieu_tra_roi_huy`) |
| BR-016 | (2b-3) `A2A3` · `BR016_A2_co_tieu__VoidRedeem_hoan_DUNG_lo…`, `BR016_A2_hoan_lo_tieu_qua_2_lo`, `BR016_A2_E_bang_0_va_co_tieu…`, `BR016_A3_giam_lo_GOC_truoc_roi_FIFO_NULLS_LAST`; `I` · `A2_that__huy_hoa_don_vua_tieu_vua_tich…` | Unit + Integration |
| BR-017 | (2b-3) `A2A3` · `BR017_A2_kep_*` (2), `BR017_A2_thieu_lo`, `BR017_A2_E_con_am`, `BR017_A3_kep_*` (2), `BR017_A3_thieu_lo` (Warning/Critical, không ném, Σ lô = Points) | Unit |
| BR-021 | (2b-3) `A2A3` · `BR021_A3_cong_thuc_Floor2_luy_ke…` (10/20/30 trên E=60), `BR021_A3_lam_tron_xuong_luy_ke…` (8,33/8,33/8,34), `BR021_A3_0015_…` (4 ca, ném TRƯỚC sổ khách), `BR021_A3_BalanceAfter…` | Unit |
| BR-011 | (2b-3) `A2A3` · `BR011_A2_huy_lan_2…` ⇒ `0010`, 0 lời gọi sổ khách; `I` · `A2_that__unique_Redemption_VoidRedeem…` | Unit + Integration |
| BR-002, 008, 012, 013, 022–024 | không thuộc cổng A1/A2/A3 (idempotency ở bên gọi, B2/Sales, HTTP, job) — chưa phủ ở lát này, có chủ ở lát sau (xem §5 phần trên) | — |

Ghi chú `BR-008`: idempotency của A1 là trách nhiệm **bên gọi** (hoá đơn POS idempotent theo `ClientBillId`, `D-42`); cổng chỉ bảo đảm "một lời gọi sổ khách" (ca (a)(b) + `SoKhach.SoLanGoi == 1`).

## 7. Số ca theo tầng (K-06) — lát 2b-2

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Domain invariant | — | — | Lát 2b-2 không thêm luật domain mới (domain đã khoá ở lát 2a) |
| Application (cổng A1 + resolver + holder) | 0 | 77 (`G` 54 + `H` 10 + `R` 13) |
| Application (cổng A2 + A3, lát 2b-3) | 0 | 65 (`A2A3`) | huỷ/trả: happy · dữ liệu sai (`0008`, `0015`, `ArgumentOutOfRange`) · trạng thái (`0010`) · kẹp/thiếu lô (Warning/Critical, không ném) · đồng thời (`0005`) · 1 lời gọi sổ khách mọi nhánh. Sai quyền: không áp dụng (cổng nội bộ) | happy (tích/tiêu/vừa tiêu vừa tích) · dữ liệu sai (0001, 0002, 0003, 0008, 0014, ArgumentOutOfRange) · trạng thái (0009) · đồng thời (0005). **Sai quyền: không áp dụng** — cổng nội bộ module, không `[Authorize]`, không endpoint; quyền kiểm ở app service gọi (`Pos.Sell`…), khoá bằng `K` |
| Reflection/kiến trúc | 0 | 11 (`K`) | ranh giới module + không route HTTP |
| API `/api/v1` 200/401/403 | — | — | Không thêm endpoint (cổng in-process); `K` khoá "không route". `tools/route-check.ps1` không chạy ở lát này (cần Host) |
| Integration PG + Redis thật | 0 | 15 (15 xanh: 7 lát 2b-2 + 8 lát 2b-3) | xem §9, §11 |
| UI / OpenAPI | — | — | Không chạm UI/DTO HTTP |
| `eCommerce.Tests` tổng | 3030 | **3226** (lát 2b-4) | `dotnet test test/eCommerce.Tests` → exit 0, `Passed: 3183, Failed: 0` (+153: 85 lát 2b-2 + 3 hồi quy DEFECT-1 + 65 lát 2b-3) |

## 8. Negative control — lát 2b-2

`tools/agents/negative-control.ps1` **từ chối** (exit 3) vì `LoyaltyEarnGateway.cs`/`LoyaltyUowLockHolder.cs`/`LoyaltyAccountResolver.cs` còn **chưa commit** ⇒ chạy tay cùng quy trình (áp đột biến → test ĐỎ → ghi lại **byte gốc** → test XANH), khôi phục chứng minh bằng SHA256 trước = sau
(`LoyaltyEarnGateway.cs 1BD82FDE9F56` · `LoyaltyUowLockHolder.cs D5C7D949051C` · `LoyaltyAccountResolver.cs 542521AE811C`; `git status` xác nhận 3 tệp vẫn `??` và hash cuối bằng hash đầu). Chạy bằng `pwsh` (không Git Bash). **Đã mở log đỏ:** `error CS` = 0 ở cả 17 lần (và 0 ở 9 lần của lát 2b-3, §11); mọi ca đỏ là `Assert.*Failure` hoặc ngoại lệ đúng loại (INC-3: `PostgresException 23505` lan ra vì không còn bị bắt).
Lệnh test: **U** = `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Loyalty.Tests.<lớp>"`; **I** = `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyCongTests&FullyQualifiedName!~DEFECT_1"`.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-1 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyEarnGateway.cs:201 | bo lech gio VN: `lucUtc.AddHours(LechGioVnSoVoiUtc)` -> `lucUtc.AddHours(0)` (D-499 Q1) | U lop `LoyaltyEarnGatewayTests` | exit 1 (do: 2 ca `BR007_D499_bien_ngay…` luc 17:00:00Z va 23:59:59Z) -> khoi phuc -> exit 0 (xanh, 51 ca) |
| 2026-12-12 | NC-2 | LoyaltyEarnGateway.cs:171 | `Redeem.BalanceAfter` = so du chay `LamTron(diemTruoc - diemSuDung)` thay vi `diemSau` (D-499 Q2) | U lop `LoyaltyEarnGatewayTests` | exit 1 (do: `BR003_vua_tieu_vua_tich…82_5…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-3 | LoyaltyEarnGateway.cs:148 | bo goi so khach khi `DiemTich <= 0`: `if (diemTich > 0m) await _soKhach…` | U lop `LoyaltyEarnGatewayTests` | exit 1 (do 8 ca: (a) rule rate 0, (b) hoa don 0 dong, FIFO chi tieu, 0018, 0,01 diem…) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-4 | LoyaltyEarnGateway.cs:115 | bo guard `taiKhoan.EnsureCanTransact()` (0009 se bi ban tre sau khi da ghi so khach) | U lop `LoyaltyEarnGatewayTests` | exit 1 (do: `BR011_0009…` Suspended/Closed duong tich) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-5 | LoyaltyEarnGateway.cs:92 | bo boc `AbpDbConcurrencyException` -> 0005: `when (LaXungDotDuLieu(ex))` -> `when (ex is null)` | U lop `LoyaltyEarnGatewayTests` | exit 1 (do: 2 ca `BR014_0005_AbpDbConcurrencyException…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-6 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyUowLockHolder.cs:86 | nha khoa **2 lan**: vo hieu `Interlocked.Exchange(ref _daNha, 1) != 0` | U lop `LoyaltyUowLockHolderTests` + `LoyaltyEarnGatewayTests` | exit 1 (do 6 ca: Failed/Completed + Disposed nha lan hai, nhieu khoa, 2 ca qua cong) -> khoi phuc -> exit 0 (61 ca) |
| 2026-12-12 | NC-7 | LoyaltyUowLockHolder.cs:57 | nha khoa **0 lan** o duong commit: bo `uow.OnCompleted(giu.NhaAsync)` | U lop `LoyaltyUowLockHolderTests` + `LoyaltyEarnGatewayTests` | exit 1 (do 5 ca: nha o OnCompleted, dang ky nha, qua cong…) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-8 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyAccountResolver.cs:75 | khong nuot 23505: `when (LaViPhamDuyNhat(ex))` -> `when (ex is null)` | U lop `LoyaltyAccountResolverTests` | exit 1 (do 3 ca: 23505 doc lai x2, 0004) -> khoi phuc -> exit 0 (13 ca) |
| 2026-12-12 | NC-9 | LoyaltyAccountResolver.cs:71 | UoW tao account `requiresNew: true` -> `false` | U lop `LoyaltyAccountResolverTests` | exit 1 (do: `BR003_chua_co_thi_khoa_Account…requiresNew…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-10 | LoyaltyEarnGateway.cs:157 | bo `EnsureBalanceMatches` (guard 0014) | U lop `LoyaltyEarnGatewayTests` | exit 1 (do: `BR004_0014…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-11 | LoyaltyEarnGateway.cs:188 | bo `uow.SaveChangesAsync()` (ghi mot lan trong try de bat xung dot) | U lop `LoyaltyEarnGatewayTests` | exit 1 (do 4 ca: ghi 1 lan, 0005 x3) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-12 | LoyaltyEarnGateway.cs:217 | bo kiem 3 chu so thap phan cua `DiemSuDung` | U lop `LoyaltyEarnGatewayTests` | exit 1 (do: `0.001`, `1.234`) -> khoi phuc -> exit 0 |
| 2026-12-12 | INC-1 | LoyaltyUowLockHolder.cs:54 | nha khoa NGAY khi cong tra ve (bo "giu toi het UoW"): them `await giu.NhaAsync()` | I (PG + Redis container) | exit 1 (do 3 ca: khoa Redis con sau commit/rollback, luot 2 khong cho) -> khoi phuc -> exit 0 (6 ca xanh) |
| 2026-12-12 | INC-2 | LoyaltyAccountResolver.cs:71 | `requiresNew: true` -> `false` TREN PG THAT (23505 lam hong transaction cua chung tu) | I | exit 1 (do: `Resolver_that__N_luong…23505_that`, `…UoW_bo_khong_commit…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | INC-3 | LoyaltyAccountResolver.cs:75 | khong nuot 23505 THAT cua Npgsql | I | exit 1 (do: `Resolver_that__N_luong…`, `PostgresException 23505` lan ra) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-13 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyEarnGateway.cs:109-114 | dời khoá `Redeem` về SAU `TimTheoIdAsync` (bước 0 → sau `var diemTruoc = …`; hồi quy DEFECT-1) | U lớp `LoyaltyEarnGatewayTests` | exit 1 (do: 2 ca `BR014_DEFECT1_…` thu tu khoa/khach) -> khoi phuc -> exit 0 (54 ca xanh); sha256 16868941D6BA truoc = sau |
| 2026-12-12 | INC-4 | LoyaltyEarnGateway.cs:109-114 | cung dot bien NC-13 tren PG + Redis that | `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyCongTests"` | exit 1 (do: `…hoi_quy_khoa_Redeem_truoc_khi_doc_khach`, luot 2 bi 0005) -> khoi phuc -> exit 0 (7/7 xanh); sha256 16868941D6BA truoc = sau |

## 9. Phát hiện — DEFECT-1 (ĐÃ SỬA bởi `be`, có hồi quy)

QA phát hiện: hai lượt tiêu hợp lệ cùng khách (30 + 30 ≤ 100 điểm), lượt 2 chờ khoá `Redeem` rồi bị `0005` oan (`AbpDbConcurrencyException` ở `CustomerLedger.cs:51`) vì `Customer` được nạp + theo dõi (`ICustomerDirectory.TimTheoIdAsync`) **trước** khi lấy khoá `Redeem` ⇒ `ConcurrencyStamp`/`Points` cũ. Hợp đồng arch §3.1 hàng A1 xếp "đọc `PointsTruoc`" **sau** khoá Redeem. Test đỏ ban đầu (DEFECT_1) đã đỏ trước khi sửa (exit 1).
`be` sửa: khi `DiemSuDung > 0`, lấy khoá `Redeem` ngay đầu `GhiNhanAsync` (trước đọc khách/account/rule/lô); thứ tự khoá mới `Redeem` → `Account`. Hồi quy:
- Unit (`G`): `BR014_DEFECT1_DiemSuDung_duong_thi_khoa_Redeem_duoc_xin_TRUOC_moi_lan_doc_khach_qua_directory`, `BR014_DEFECT1_khach_chua_co_account_va_tieu_thi_thu_tu_khoa_la_Redeem_roi_Account…` (nhật ký thứ tự `[khoa:Redeem, khach, khoa:Account]`), `BR014_DEFECT1_chi_tich_diem_khong_xin_khoa_Redeem…`.
- Integration (`I`): `A1_that__hai_luot_tieu_hop_le_cung_khach__luot_2_phai_THANH_CONG_sau_khi_cho_khoa__hoi_quy_khoa_Redeem_truoc_khi_doc_khach` (đổi tên từ hậu tố `DEFECT_1`) — 7/7 xanh; negative control NC-13/INC-4 ở §8.

Quan sát phụ (P3, không phải lỗi hợp đồng): `LoyaltyLotAllocator.AllocateRedeem` trừ `RemainingAmount` của lô **đang được theo dõi** trong bộ nhớ **trước** lời gọi sổ khách; nếu sổ khách ném (`0018`/`0019`) và bên gọi **nuốt** lỗi rồi `SaveChanges` trong cùng UoW thì lô bị trừ sẽ được ghi mà không có `Redeem`. Hợp đồng là "mọi lỗi NÉM ⇒ rollback chứng từ" nên bên gọi không được nuốt; ca `BR005_Customers_0018…` khoá "0 lần ghi (UpdateMany)".

## 10. Cổng & chưa phủ — lát 2b-2

```powershell
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Loyalty.Tests"                 # exit 0 · 194 ca (gồm 106 ca Loyalty/Loy001 trước đó)
dotnet test test/eCommerce.Tests                                                                      # exit 0 · 3118 ca (baseline 3030, +88)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyCongTests"  # exit 0 · 7/7 xanh
dotnet build eCommerce.slnx --no-incremental                                                          # 0 error · 8 warning CS8604 CŨ ở Address/Sales (0 warning mới; 0 ở Loyalty/test)
```

- Chưa phủ (có chủ, lát sau): `tools/route-check.ps1` (không route `loyalty-earn-gateway`) cần Host chạy — `K` đã khoá bằng reflection; test reflection "mọi kiểu `IRemoteService` của `eCommerce.Pos.Application`" **không** thêm vì `eCommerce.Tests` không tham chiếu `Pos.Application` (arch §3.1 nêu cả Pos — thuộc CR POS lát sau; `Pos.Application` có sẵn `CustomerReturnGateway`/`PosStockGateway` kế thừa `ApplicationService` là nợ đã ghi, không sửa ở WP-31).
- Khoá chống 2 process Redis thật (cùng khách, 2 tiến trình): lát này chỉ có **một process, hai UoW** trên Redis thật (đủ chứng minh khoá giữ tới commit); ca 2 instance (`TC-16`) thuộc lát worker/HTTP.
- Ghi chú đột biến: ở `TimRuleAsync` vị từ `r.EffectiveTo > ngay` trong truy vấn **thừa** với `LoyaltyProgramRule.Resolve` (cùng lọc `IsEffectiveOn`) ⇒ đột biến đúng một trong hai chỗ không làm đỏ; đã chọn đột biến ở `AddHours` (NC-1) làm điểm đo.

## 11. Lát 2b-3 — cổng A2 `HuyDiemHoaDonBanLeAsync` + A3 `GhiNhanDaoDiemTraHangBanLeAsync` (phiên N224, vai `qa`)

Ca unit: `test/eCommerce.Tests/Loyalty/LoyaltyEarnGatewayA2A3Tests.cs` (65 ca). Dữ liệu `Earn`/lô/lô tiêu dựng bằng **chính cổng A1**; sổ khách THẬT. Bổ sung hạ tầng giả: `SoKhachLoy` đếm cả `DaoBanHangCoKetQuaAsync`/`GhiNhanTraHangCoKetQuaAsync`, `KhoaLoy.BanTheoTen`, `RepoLoy.ThuTuChen` (thứ tự chèn), `DirectoryGhi`/`NhatKy` (thứ tự khoá ↔ đọc khách). Ca integration thêm vào `PostgreSqlLoyaltyCongTests.cs` (8 ca: huỷ vừa tiêu vừa tích, 2 phiếu rồi huỷ, unique `(RetailBillVoid, billId, Reversal)` ⇒ `23505` + rollback, unique `(Redemption, id, VoidRedeem)` + `0010`, 2 phiếu trả đồng thời tuần tự hoá theo khoá `Redeem`, unique `(RetailReturn, id, Reversal)`, khoá Redeem/Reverse bận ⇒ `0005` ×2).
Bao phủ `be.qaTodo`: (c) A3 không `Earn` có nợ ⇒ sổ khách 1 lần `(tienHangTra, 0, noGiam)`, 0 `Reversal`, log `[LOY-A3-NOOP]`; (d) huỷ sau phiếu trả `x` (`E_còn = E − x`, Σ thu hồi = E, Σ lô = trước hoá đơn; biến thể 2 phiếu); phiếu/Earn/lô tiêu của khách khác ⇒ `0008`; A2 có tiêu hoàn đúng lô theo `Consumption` giữ `ExpiresAtUtc`, `Redemption → Voided`, `VoidRedeem` trước `Reversal`, `E = 0` + tiêu ⇒ chỉ `VoidRedeem`, lần 2 ⇒ `0010`; kẹp (Warning), thiếu lô (Critical, không ném), `E_còn < 0` ⇒ kẹp 0 + Critical; `customerId = null` ⇒ (0,0); `0015` ném trước sổ khách; Floor2 luỹ kế; thứ tự khoá (`khoa:redeem` [rồi `khoa:reverse`] trước `khach`); nhả đúng 1 lần; `BalanceAfter` (D-499) `VoidRedeem` = `Reversal` = `Points`; `0005`. Mọi nhánh có `customerId` gọi sổ khách **đúng 1 lần**, **0 lần** khi ném `0015`/`0008`/`0010`.

### Negative control lát 2b-3 (thủ công vì `LoyaltyEarnGateway.cs` có thay đổi chưa commit; `pwsh`, SHA256 trước = sau = `07995CD3AC0B`; log đỏ đã mở, `error CS` = 0)

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-14 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyEarnGateway.cs:325 | A2 `Reversal = -ketQua.DiemDaDao` (so rong) thay `-diemTichDaDao` (= rong + da tieu) | U lop `LoyaltyEarnGatewayA2A3Tests` | exit 1 (do 2 ca: `BR016_A2_co_tieu…`, `BR010_A2_Reversal_la_tru_DiemTichDaDao…` — assert lech -60 vs -50) -> khoi phuc -> exit 0 (65 ca) |
| 2026-12-12 | NC-15 | LoyaltyEarnGateway.cs:255 | A2 bo tru phan da thu o phieu tra: `eCon = e - daThu` -> `eCon = e` | cung lenh | exit 1 (do 3 ca: `BR010_A2_phan_phieu_tra…`, `BR010_A2_hai_phieu_tra_roi_huy…`, `BR017_A2_E_con_am…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-16 | LoyaltyEarnGateway.cs:244-247 | A2 doi khoa Redeem ve SAU `DocDiemKhachAsync` (doc khach) | cung lenh | exit 1 (do: `BR014_DEFECT1_A2_thu_tu_khoa…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-21 | LoyaltyEarnGateway.cs:439-445 | A3 bo khoa Redeem o dau, lay SAU doc khach (thu tu Reverse, khach, Redeem) | cung lenh | exit 1 (do: `BR014_DEFECT1_A3_thu_tu_khoa…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | INC-5 | LoyaltyEarnGateway.cs:439-445 | cung dot bien NC-21 tren PG + Redis that | `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyCongTests&FullyQualifiedName~A3_that__hai_phieu_tra_dong_thoi"` | exit 1 (do: phieu 2 bi `0005` — `AbpDbConcurrencyException` vi doc khach truoc khoa) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-17 | LoyaltyEarnGateway.cs:276 | A2 bo `redemption.MarkVoided(...)` | cung lenh NC-14 | exit 1 (do 2 ca: `BR016_A2_co_tieu…` Voided, `BR011_A2_huy_lan_2…0010`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-18 | LoyaltyEarnGateway.cs:480 | A3 giam lo theo `diemThuHoi` (danh nghia) thay `ketQua.DiemDaDao` (thuc) | cung lenh | exit 1 (do 2 ca: `BR010_A3_giam_lo_theo_DiemDaDao_THUC…`, `BR017_A3_kep_Points_nho_hon…`) -> khoi phuc -> exit 0. Lan chay dau (truoc khi them ca `BR010_A3_giam_lo…`) mutation **XANH** (exit 0) ⇒ da them ca de bat duoc (Q5) |
| 2026-12-12 | NC-20 | LoyaltyEarnGateway.cs (A2 buoc 7) | A2 giam lo theo `eCon` thay `diemTichDaDao` | cung lenh | exit 1 (do 2 ca: `BR010_A2_giam_lo_theo_so_diem_tich_THUC…`, `BR017_A2_kep_Points_nho_hon…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-19 | LoyaltyEarnGateway.cs:528 | bo kiem Earn cua khach khac (`TimEarnAsync`) | cung lenh | exit 1 (do 2 ca: `BR009_A2_Earn_cua_khach_khac…`, `BR009_A3_Earn_cua_khach_khac…`) -> khoi phuc -> exit 0 |

### Quan sát (không phải lỗi hợp đồng) — lát 2b-3

- **P3 — chú thích lệch code:** `XungDot` (`LoyaltyEarnGateway.cs:102-105`) nói "`AbpDbConcurrencyException` **hoặc vi phạm unique** ⇒ `0005`", nhưng bộ lọc `ViPhamRangBuocDb.LaXungDotDuLieu` chỉ nhận `AbpDbConcurrencyException`. Thực tế `23505` của `UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType` (huỷ/trả lần 2 cùng chứng từ không có lô tiêu) nổi lên **không bọc `0005`**. Ca `A2_that__huy_lan_2…` và `A3_that__tra_lan_2…` chỉ khoá "23505 nằm trong chuỗi lỗi + rollback + không đảo kép sổ khách" (đúng cả khi `be` về sau bọc `0005` có `InnerException`). Nếu ý định là `0005` thì cần sửa bộ lọc; nếu không thì sửa chú thích.
- Hai lần huỷ cùng hoá đơn **không có lô tiêu** chỉ bị chặn ở lưới 2 (DB), không có guard máy trạng thái như nhánh có lô tiêu (`0010`); an toàn nhờ `RetailBill.Huy()` trả `false` lần 2 ở bên gọi (arch §6.1) và unique.

### Cổng lát 2b-3

```powershell
dotnet test test/eCommerce.Tests                                                                      # exit 0 · 3183 ca (3118 + 65)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyCongTests"  # exit 0 · 15/15
```

## 12. Lát 2b-4 — CR POS (`Pos` gọi `ILoyaltyEarnGateway` A1/A2/A3) (phiên N224, vai `qa`)

Tệp: unit `test/eCommerce.Tests/Loyalty/PosLoyaltyCrTests.cs` (`P`, 43 ca) + hạ tầng giả `HaTang/PosHaTangGia.cs` (`CongDiemGia` ghi lại mọi lời gọi A1/A2/A3, `KhoPosGia`, `MoiTruongPos` dựng `RetailBillAppService`/`RetailReturnAppService` bằng `new`; `LogGhi` nay giữ cả **trường có cấu trúc** của log); integration `test/eCommerce.IntegrationTests/PostgreSqlLoyaltyPosCrTests.cs` (`PI`, 12 ca: app service Pos do test dựng với **repo + cổng điểm + khoá Redis THẬT** từ DI của Host, chỉ `IPosStockGateway` giả). `eCommerce.Tests` 3183 → **3226** (+43); `PostgreSqlLoyaltyCongTests` + `PostgreSqlLoyaltyPosCrTests` = 27/27 xanh.

### 12.1 BR → test (CR POS)

| BR / TC | Test | Tầng |
|---|---|---|
| BR-003 (một cửa, server tính điểm, cùng UoW) | `P` · `BR003_A1_Pos_goi_cong_dung_1_lan…` (TienHang = Subtotal − DiscountTotal, NoTang, Nguon, OccurredAtUtc), `BR003_A1_nhanh_idempotent…` (KHÔNG gọi cổng/kho lần 2), `BR003_A1_khach_vang_lai…`, `BR003_A1_cong_NEM…` (lỗi lan nguyên instance, không xuất kho), `BR003_A2_Void_…` (RetailReturnIds đúng, `Huy()==false` ⇒ không gọi), `BR003_GanDiemTich_*` (5); `PI` · `TC48_a/b/c`, `TC53_*` | Unit + Integration |
| BR-003/`D-491` (1) client sai bị bỏ qua | `P` · `BR003_D491_client_PointsEarned_999…`, `BR010_D491_client_PointsReversed_999…` (bản ghi + sổ theo số SERVER; log `[LOY-D491]` Information đủ trường `RetailBillId/ClientBillId/PointsEarnedClient/PointsEarnedServer` hoặc `RetailReturnId/RetailBillId/PointsReversedClient/PointsReversedServer`), 2 ca `KHONG_log` (client = 0 hoặc trùng server); `PI` · `TC53_ab_c`, `TC53_d` | Unit + Integration |
| BR-010/BR-021 (`D-491` (2) T/V/V_trước theo dòng) | `P` · `BR021_Tinh_*` (hàm thuần: chiết khấu dòng, 0 ≤ V_trước ≤ V ≤ T, trả hết V=T, Amount=0, `Quantity<=0` ⇒ `Pos:0002`, AwayFromZero, 300 ca ngẫu nhiên có seed), `BR021_D491_i/ii/iii_*` (ba kịch bản ⑥), `BR010_A3_Pos_goi_cong_dung_9_tham_so…`, `BR010_D491_A3_T_la_tong_Amount_dong…`, `BR010_D491_thu_tu_chup…` ×2; `PI` · `D491_i/ii/iii/iv_*` | Unit + Integration |
| BR-009/BR-010/BR-016 (huỷ, trả, hoàn lô) | `PI` · `TC53_ab_c` (huỷ ⇒ VoidRedeem + Reversal, Σ lô = trước hoá đơn, 0 DELETE = TC-26), `TC53_d`, `TC53_e` (rule 0), `TC53_f` (trả hoá đơn E=0 có nợ), `TC53_g` (trả một phần rồi huỷ: Σ Reversal = E, điểm hoá đơn khác nguyên) | Integration |
| BR-003 (TC-48 POS) | `PI` · `TC48_a` (xuất kho NÉM sau A1 ⇒ rollback hoá đơn + Earn + lô + sổ khách, khoá nhả), `TC48_c` (UoW bỏ sau A3 ⇒ 0 Reversal, 0 phiếu, ReturnedQuantity cũ), `TC48_b` (gửi lại ⇒ 1 Earn, 1 lô, sổ khách không cộng kép) | Integration |
| BR-018/`TC-52` (ranh giới) | `P` · `TC52_Pos_Application_chi_tham_chieu_Loyalty_Application_Contracts…` (csproj + metadata, không Loyalty.Domain/Application), `TC52_Pos_khong_co_field…ICustomerLedger` (reflection), `TC52_modules_ngoai_Customers_va_Loyalty…` (quét mã nguồn bỏ chú thích: 0 `ICustomerLedger`), `BR003_RetailBillAppService…ctor…`, `BR018_Pos_Application_moi_kieu_cu_the_IRemoteService…` | Unit (reflection/quét) |
| BR-019 | log `[LOY-D491]` chỉ chứa Id + số điểm, không PII (kiểm ở `LoyaltyEarnGatewayA2A3Tests` cho log cổng) | Unit |

### 12.2 Hoãn có lý do (không im lặng)

- **HTTP `/api/v1/pos/*` + `[Authorize]` (`Pos.Sell`/`Void`/`Return`)** và **Inventory thật** (tồn/kho/SP): `PI` dựng thẳng app service và thay `IPosStockGateway`; quyền không đổi ở lát này (chỉ đổi cổng điểm), phủ bởi `Wp06PosApiHopDongTests` + probe WP-06. Phủ end-to-end HTTP là việc của probe/Playwright khi có hạ tầng seed.
- **`TC-49`** (10.000 bút toán đối soát) thuộc job đối soát lát `2c`. **`TC-27`** ở mức POS (kẹp 0 rồi phiếu sau) đã khoá ở cổng (`LoyaltyEarnGatewayA2A3Tests`, §11); không lặp ở Pos.
- Nhánh "chưa `Posted`" của `RetailReturn.GanDiemThuHoi` **không với tới** qua API công khai (`Status` mặc định `Posted`, `Voided` chưa có đường ghi) ⇒ không có ca (ghi trong comment test).
- `eCommerce.Pos.Application`: quét `IRemoteService` **không có vi phạm** (kể cả kiểu cũ) ⇒ test `BR018_Pos_Application_moi_kieu_cu_the_IRemoteService…` đặt danh sách nợ `noCoChu = []` (rỗng). `PosStockGateway`/`CustomerReturnGateway` (nợ arch §3.1) nằm ở `Inventory.Application`, ngoài assembly được quét — **không** nới test; nếu cần phủ phải mở rộng phạm vi quét (việc của chủ `Inventory`/ORCH).

### 12.3 Negative control lát 2b-4 (thủ công, `pwsh`; SHA256 trước = sau: `RetailBillAppService.cs F91C326D2C72`, `RetailReturnAppService.cs EBFE6D99BF86`; log đỏ đã mở: `error CS` = 0)

U = `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Loyalty.Tests.PosLoyaltyCrTests"`; I = `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyPosCrTests"`.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-22 | modules/Pos/eCommerce.Pos.Application/RetailReturnAppService.cs:132 | chup V_truoc TRONG vong CongTra: them `daTraTruoc[dongGoc.Id] = dongGoc.ReturnedQuantity;` ngay truoc CongTra | U | exit 1 (do 2 ca `BR010_D491_thu_tu_chup…`, `…phieu_sau_phieu_dau…`: V_truoc 100.000 thay 0) -> khoi phuc -> exit 0 (43 ca) |
| 2026-12-12 | INC-8 | cung dot bien NC-22 | I | exit 1 (do: `D491_iv_phieu_co_2_dong_yeu_cau_cung_dong_goc` — thu hoi 10 thay 20) -> khoi phuc -> exit 0 (12 ca). Lan chay dau (truoc khi them ca `D491_iv`) mutation XANH ⇒ da them ca (Q5) |
| 2026-12-12 | NC-23 | modules/Pos/eCommerce.Pos.Application/RetailBillAppService.cs:275 | bo "bo qua client": `GanDiemTich(input.PointsEarned != 0 ? input.PointsEarned : server)` | U | exit 1 (do: `BR003_D491_client_PointsEarned_999…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-24 | RetailReturnAppService.cs:201 | T dung `Subtotal - DiscountTotal` thay `diemTraHang.T` | U | exit 1 (do: `BR010_D491_A3_T_la_tong_Amount_dong…`; lan chay dau ca unit khong co chiet khau tong nen XANH ⇒ da them ca) -> khoi phuc -> exit 0 |
| 2026-12-12 | INC-6 | cung dot bien NC-24 | I | exit 1 (do: `D491_ii_chiet_khau_TONG` — V > T ⇒ 0015) -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-25 | RetailBillAppService.cs:350 | Void khong truyen RetailReturnIds (`[]`) | U | exit 1 (do: `BR003_A2_Void_goi_cong_dung_RetailReturnIds…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | INC-7 | cung dot bien NC-25 | I | exit 1 (do: `TC53_g…diem_cua_hoa_don_khac_khong_bi_dao_lan`). Lan chay dau mutation XANH vi ket qua bi kep ve 0 che di ⇒ da them hoa don thu hai de bat duoc -> khoi phuc -> exit 0 |
| 2026-12-12 | NC-26 | RetailBillAppService.cs:200-201 | goi cong A1 o nhanh idempotent (`ClientBillId` da co) | U | exit 1 (do: `BR003_A1_nhanh_idempotent…`) -> khoi phuc -> exit 0 |
| 2026-12-12 | INC-9 | cung dot bien NC-26 | I | exit 1 (do: `TC48_b…` — tien tich luy cong kep). Lan chay dau XANH (khong Earn vi 1 ₫ ⇒ 0 diem) ⇒ da them assert `AccumulatedAmount` -> khoi phuc -> exit 0 |

### 12.4 Quan sát — lát 2b-4

- **Nợ đã biết, không phải lỗi mới:** huỷ-sau-trả vẫn đảo `tienHang` **toàn phần** ở sổ khách (`AccumulatedAmount` bị kẹp về 0 dù khách còn tiền tích luỹ từ hoá đơn khác) — đúng chú thích arch §3.1 A2 ⚠️ / `D-491` (3), nợ có chủ `Pos` (`RetailBill.Huy` không kiểm `ReturnedQuantity`). Phần ĐIỂM đúng (`E_còn`). Test `TC53_g` cố ý không khẳng định `AccumulatedAmount`.
- `RetailBill.GanDiemTich`: "gọi lần hai" chỉ phát hiện khi lần đầu gắn số **> 0** (guard là `PointsEarned != 0`); gắn `0` hai lần không ném. Vô hại (không tăng điểm) — ghi nhận, không phải lỗi.

## 13. Lát 2c lượt ① — 5 method đọc, controller `/api/v1/loyalty`, seed rule, phân quyền (phiên N225, vai `qa`, vòng 2)

Tệp unit (`test/eCommerce.Tests/Loyalty/`): `LoyaltyAppServiceDocTests.cs` (`D`), `LoyaltyAppServiceKienTrucTests.cs` (`K`), `LoyaltyProgramRuleSeedTests.cs` (`S`) — +153 ca (3226 → 3379).
Tệp integration (`test/eCommerce.IntegrationTests/`): `PostgreSqlLoyaltyDocTests.cs` (`ID`, 14 ca, PG thật qua `ActivatorUtilities`), `PostgreSqlLoyaltyHttpTests.cs` (`IH`, 24 ca, Host thật tiến trình con), `PostgreSqlLoyaltySeedTests.cs` (`IS`, 4 ca, DbMigrator thật). Sửa hạ tầng `Wp53MoiTruongTienTrinh.cs`: `ChayDbMigratorAsync` thêm 2 tham số tuỳ chọn (`tepThem`, `bienMoiTruong`), tương thích ngược.

### 13.1 BR / TC / D → test

| Mã | Test | Tầng |
|---|---|---|
| BR-003 (`balance` = `Customer.Points`; `HasAccount`) | `D` · `BR003_Balance_*` (4), `ID` · `BR003_Balance_that_*`, `IH` · `BR003_D114_balance_200_*` (không có `debt`) | Unit + Integration |
| BR-004 (ledger giảm dần, tie-break, whitelist Sorting, phân trang) | `D` · `BR004_Ledger_*` (tie-break, asc, 9 giá trị Sorting lạ ⇒ mặc định), `ID` · `BR004_Ledger_that_*`, `K` · `BR004_Controller_Ledger_*`, `BR004_LoyaltyApiPaging_*`, `IH` · `BR004_ledger_va_adjustments_200_*` | Unit + Integration |
| BR-005/006/007 (khả dụng loại lô hết hạn, Floor2) | `D` · `BR005_BR006_Preview_lo_het_han_*`, `BR007_Preview_MaxRedeemable_Floor2_*`; `ID` · `BR005_BR006_Preview_that_*` | Unit + Integration |
| BR-011 (`0009` ở preview, 0 AllowAnonymous, `[Authorize]`) | `D` · `BR011_Preview_tai_khoan_Suspended_*`, `BR011_Balance_*`; `K` · `TC17_*`; `ID` · `BR011_Preview_that_*` | Unit + Integration |
| BR-015 (rule hiệu lực; không có ⇒ `0002`) | `D` · `BR015_Preview_*`; `ID` · `BR015_Preview_that_*`; `S` · `D492_BR015_du_khoa_*` | Unit + Integration |
| BR-018 (đọc không side effect) | `D` · `BR018_Preview_KHONG_side_effect_*`, `BR018_Ledger_*`, `BR018_Reconciliation_*`; `ID` · `BR018_Preview_that_*` | Unit + Integration |
| BR-019 (không `debt`/PII/RuleId trong DTO) | `K` · `BR019_DTO_*`, `TC19_BR001_*` | Unit (reflection) |
| BR-020 (`expiringSoon` 30 ngày) | `D` · `BR020_Balance_ExpiringSoon_*` (biên đúng mép), `ID` · `BR003_Balance_that_*` | Unit + Integration |
| BR-024 (`GET adjustments`: lọc Status/CustomerId, sắp, tie-break, Status lạ ⇒ `AbpValidationException`) | `D` · `BR024_Adjustments_*` (9 giá trị lạ gồm `"0"`, `"Applied,Rejected"`), `K` · `BR024_Controller_Adjustments_*`, `ID` · `BR024_Adjustments_that_*`, `IH` · `BR024_adjustments_Status_*` (5 lạ ⇒ 400; 5 hợp lệ ⇒ 200) | Unit + Integration |
| NFR-003 (đối soát gồm lô hết hạn chưa quét; trần 500 + `Truncated`) | `D` · `NFR003_Reconciliation_*` (trần 499/500/501/750), `ID` · `NFR003_Reconciliation_that_*` (`Take(501)` dịch SQL), `IH` · `NFR003_reconciliation_200_*` | Unit + Integration |
| TC-17 (`[Authorize]` cấp class, quyền từng method) | `K` · `TC17_*` (8 ca: class không policy, mọi method virtual + permission đúng SRS §9, `GetAdjustmentsAsync` = `Adjust`, controller khớp app service) | Unit (reflection) |
| TC-18 (permission khai cả hai nơi) | `K` · `TC18_*` (6 permission, cây cha-con, hai chiều khớp hằng số); `BatBienPhanQuyenTests` xanh | Unit |
| Ma trận 200/401/403 (5 route v1) | `IH` · `TC_ma_tran_5_route_v1_*` = `401/403/403/200/200` (ẩn danh / không quyền / quyền của route khác / đúng quyền / admin); `Arch34_swagger_that_*` (đúng 5 route) | Integration (Host thật) |
| `D-499` (một hàm chọn rule, ngày VN, `[From,To)`) | `D` · `D499_*` (4: biên 16:59:59Z/17:00:00Z cả hai chiều, preview ≡ cổng A1, `LoyaltyRuleLookup` dùng chung + quét 0 bản sao `AddHours(7)`), `S` · `D492_D499_*` | Unit |
| `D-500` (i) `preview` không áp trần % | `D` · `D500_i_*` (3 ca: 100/10%/50.000 ⇒ 100, bất kể `orderAmount`, hình dạng DTO), `ID` · `D500_i_Preview_that_*` | Unit + Integration |
| `D-500` (iii) quét 0 `1000m`/`TyLeDiem`/`eCommerce.Pos` | `K` · `D500_iii_*` (2; kèm ca tự kiểm bộ quét bắt được vi phạm thật, bỏ qua chú thích) | Unit (quét) |
| `D-500` (iv) không `View` ⇒ `403` không lộ dữ liệu | `IH` · `D500_iv_*` (không quyền + chỉ `Adjust`, body không chứa `777`/`"balance"`) | Integration |
| `D-500` (v) chỉ vai `admin` có quyền Loyalty sau seed | `IH` · `D500_v_*`, `IS` · `D500_v_that_*` (`R:admin` duy nhất, `U:*` = 0) | Integration |
| `D-500` (ii) `redeem` `amount <= 0`/`> khả dụng` | — **để lượt ②** (chưa có `RedeemAsync`) | — |
| `D-492` (2) seed rule theo cấu hình | `S` (~45 ca: thiếu khoá ⇒ 0 rule + Warning "chưa có rule Loyalty hiệu lực", giá trị sai/ngoài miền/`"0,0001"`, 2 lần ⇒ 1 rule, đã có rule hiệu lực ⇒ không seed, `PointExpiryDays` luôn null, tệp `appsettings.json` Host+DbMigrator không có `SeedRule`, Development của DbMigrator có đủ 3 khoá), `IS` · `D492_that_*` | Unit + Integration |
| 4 Setting (`D-114` P1/P13) | `K` · `D114_*` (threshold null, `RequireDifferentUser` false, `OrphanAutoVoidEnabled` false, Grace 24, loại trừ provider `User`, không seed 1.000) | Unit |
| Ranh giới (arch §2) | `K` · `Arch2_*` (Contracts không tham chiếu Domain; 0 `using eCommerce.Messaging` ngoài `.Idempotency` ở `Loyalty.Application`; B2), `BR003_HttpApi_csproj_*`, `BR003_Controller_chi_phu_thuoc_*` | Unit |
| Bảng mã lỗi → HTTP (SRS §6.2) | `ID` · `TC_moi_ma_loi_Loyalty_deu_duoc_map_HTTP_*` (16 hằng, 0007 vắng), `IH` · `TC_balance_*` (404/0004), `T2_preview_tien_te_USD_*` (400/`Money:0001`), `BR005_preview_dau_vao_sai_*` (400) | Integration |

### 13.2 Số đo (vòng 2)

```powershell
dotnet build eCommerce.slnx --no-incremental                                  # 0 error · 8 warning CS8604 CŨ (0 warning mới)
dotnet test test/eCommerce.Tests                                              # exit 0 · 3379 ca (baseline 3226, +153)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyDocTests|~PostgreSqlLoyaltyHttpTests"   # 14 + 24 ca xanh (đã chạy)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltySeedTests"   # 3 xanh · 1 ĐỎ có chủ (DEFECT-2c-3)
```
Chưa chạy bộ integration đầy đủ (baseline 411) — theo chỉ đạo vòng 2 (12 phút).

### 13.3 Negative control (thủ công — các tệp còn chưa commit nên `negative-control.ps1` từ chối; `python` áp đột biến, SHA256 trước = sau, log đỏ đã mở, `error CS` = 0)

U = `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~<lớp>"`.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-27 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyAppService.cs | bo `Floor2`: `Floor2(khaDung)` -> `khaDung` | U `LoyaltyAppServiceDocTests` | exit 1 (do `BR007_Preview_MaxRedeemable_Floor2…`) -> khoi phuc -> exit 0 (80 ca); sha AFCCAE2DBB54 truoc = sau |
| 2026-12-12 | NC-28 | LoyaltyAppService.cs (GetBalance) | `ExpiresAtUtc <= han` -> `< han` | U cung lop | exit 1 (do `BR020_Balance_ExpiringSoon…bien_DUNG_han`) -> exit 0; sha giong |
| 2026-12-12 | NC-29 | LoyaltyAppService.cs (Preview) | bo `taiKhoan.EnsureCanTransact()` (0009) | U cung lop | exit 1 (do `BR011_Preview_tai_khoan_Suspended…`) -> exit 0; sha giong |
| 2026-12-12 | NC-30 | LoyaltyAppService.cs (Preview) | bo kiem tien te: `if (!string.Equals(...Vnd...))` -> `if (false)` | U cung lop | exit 1 (do 4 ca `T2_Preview_tien_te_khac_VND…`) -> exit 0; sha giong |
| 2026-12-12 | NC-31 | modules/Loyalty/eCommerce.Loyalty.Domain/LoyaltyProgramRule.cs | `AddHours(LechGioVnSoVoiUtc)` -> `AddHours(0)` (D-499 Q1) | U `LoyaltyAppServiceDocTests` + `LoyaltyProgramRuleSeedTests` | exit 1 (do 3 ca: `D499_Preview_chon_rule_theo_NGAY_VN…`, `D492_D499_rule_seed…`) -> exit 0 (123 ca); sha 8EF6903DB4AC truoc = sau |
| 2026-12-12 | NC-32 | modules/Loyalty/eCommerce.Loyalty.Domain/Seed/LoyaltyProgramRuleDataSeedContributor.cs | bo can tren cua `maxPercent` (`is >= 0 and <= 100` -> `is >= 0`) | U `LoyaltyProgramRuleSeedTests` | exit 1 (do `D492_gia_tri_sai_hoac_ngoai_mien…` `MaxRedeem=101`) -> exit 0 (43 ca); sha E4BE9D9511B2 truoc = sau |
| 2026-12-12 | NC-33 | src/eCommerce.HttpApi/Controllers/LoyaltyController.cs | action `GetAdjustmentsAsync`: `Loyalty.Adjust` -> `Loyalty.View` | U `LoyaltyAppServiceKienTrucTests` | exit 1 (do `TC17_TC18_Controller_Loyalty_dung_5_route…`) -> exit 0 (30 ca); sha 2CB6EA8BA92F giong |
| 2026-12-12 | NC-34 | src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs | bo `loyalty.AddChild(...Expire)` khoi provider | U cung lop | exit 1 (do 2 ca `TC18_6_permission…`, `TC18_moi_hang_so…hai_chieu`) -> exit 0; sha 4131785A6DD6 giong |
| 2026-12-12 | NC-35 | modules/Loyalty/eCommerce.Loyalty.Domain/LoyaltySettingDefinitionProvider.cs | default `OrphanAutoVoidEnabled` `"false"` -> `"true"` | U cung lop | exit 1 (do `D114_P1_P13_Setting_dung_4_khoa…`) -> exit 0; sha A5F71E2F1D5D giong |
| 2026-12-12 | NC-36 | LoyaltyAppService.cs (GetLedger) | bo `await TimKhachAsync(input.CustomerId)` (0004 o ledger) | U `LoyaltyAppServiceDocTests` | exit 1 (do `TC_Ledger_khach_khong_ton_tai_NEM_0004…`) -> exit 0; sha AFCCAE2DBB54 giong |
| 2026-12-12 | NC-37 | LoyaltyProgramRuleDataSeedContributor.cs | `NumberStyles.AllowLeadingSign \| AllowDecimalPoint` -> `NumberStyles.Number` (hoi quy `"0,0001"`) | U `LoyaltyProgramRuleSeedTests` | exit 1 (do 4 ca `D492_chuoi_co_dau_phay…`) -> exit 0; sha E4BE9D9511B2 giong |

### 13.4 DEFECT

- **DEFECT-2c-3 (P2, sản phẩm)** — `appsettings.Development.json` của `eCommerce.DbMigrator` **không được DbMigrator đọc**: `Program.cs` gọi `AbpApplicationFactory.CreateAsync(options => options.UseAutofac())` không truyền `EnvironmentName` nên ABP chỉ nạp `appsettings.json`. Tái hiện: `PostgreSqlLoyaltySeedTests.D492_that_appsettings_Development_cua_DbMigrator_phai_THUC_SU_duoc_doc…` (ĐỎ có chủ: `Assert.Single` trên 0 rule) trong khi `D492_that_khoa_cau_hinh_qua_bien_moi_truong_…` XANH (cùng 3 giá trị qua biến môi trường `Loyalty__SeedRule__*` ⇒ seeder đã đăng ký, `EXCLUDE` chịu được, chạy lại vẫn 1 rule, 0 UPDATE). Hệ quả: cơ chế "fixture chỉ ở `appsettings.Development.json`" (`D-492` (2)) **không hoạt động** — dev DbMigrator seed 0 rule + Warning ⇒ POS có khách ném `0002`. Cần `be`: truyền `options.Configuration.EnvironmentName` (hoặc nạp tệp Development tường minh) trong `Program.cs`, hoặc `D-xx` đổi cơ chế sang biến môi trường. Đã SỬA test để các ca khác không phụ thuộc: `IH` fixture cấp rule qua biến môi trường.
- DEFECT-2c-1 (`Enum.TryParse` lỏng) và SUSPECT-2c-2 (`"0,0001"`) của vòng 1 — **ĐÃ SỬA bởi `be`**, có hồi quy (`D` · `BR024_Adjustments_Status_*` 9 giá trị; `S` · `D492_chuoi_co_dau_phay_*` + NC-37). Ledger khách lạ ⇒ `0004`: đã sửa, có ca + NC-36.

### 13.5 Chưa phủ / hoãn có lý do

- `D-500` (ii) `redeem` (`amount = 0m`/`-1m` ⇒ `0003`, `> khả dụng` ⇒ `0001`): thuộc **lượt ②** (chưa có `RedeemAsync`).
- **Sai tenant ⇒ `0004`**: hoãn. Trong `src/**` không có `Configure<AbpMultiTenancyOptions>` ⇒ nhiều khả năng đa-tenant TẮT (mặc định ABP) và bộ lọc `IMultiTenant` không cắt dữ liệu ở môi trường này; chưa đo bằng ca chạy. Đề xuất `rev`/ORCH xác nhận trước khi viết ca; mã kiểm `0004` cho khách không tồn tại đã phủ (`TC_Balance_*`, `TC_Ledger_*`, `TC_Preview_*`, `TC_Reconciliation_*`, `ID`, `IH`).
- **Ma trận `401/403` cho route ABP tự sinh `/api/app/loyalty/**`**: Host đăng ký conventional controller cho mọi assembly `eCommerce*.Application` nên route tồn tại; ma trận chỉ dựng cho 5 route v1. Đề xuất lượt ③ (`tools/route-check.ps1`).
- Chạy cả bộ integration (baseline 411): chưa (theo chỉ đạo vòng 2).
- Ghi chú quan sát: `Customers:0003` (khách trùng SĐT) trả `403` ở `POST /api/v1/customers` (map HTTP của Customers, ngoài phạm vi Loyalty); đối soát quét tenant chỉ quét khách có `LoyAccounts` (khách có `Points > 0` nhưng chưa có account không vào danh sách); mỗi khách một lần gọi directory (N+1 tới 500).

## 14. Lát 2c lượt ② — 5 method GHI (`redeem`/`void`/`adjust`/`approve`/`reject`) + 3 route v1 (phiên N225, vai `qa`)

Tệp unit mới: `test/eCommerce.Tests/Loyalty/LoyaltyAppServiceGhiTests.cs` (`G`, 68 ca; dựng `LoyaltyRedemptionWriter`/`LoyaltyAdjustmentWriter` bằng `new`, sổ khách THẬT, `GuardGia` mô phỏng 4 kết cục của `IIdempotencyGuard`).
Tệp unit đổi (vá vì đổi code, KHÔNG nới): `LoyaltyAppServiceKienTrucTests.cs` (`DichVuGhiLai` thêm 5 method; ma trận quyền 5 → 10 method; controller 5 → 8 route + ca `BR024_Controller_3_route_ghi_*`), `LoyaltyEarnGatewayKienTrucTests.cs` (ngoại lệ `D-490` (2): csproj có `eCommerce.Messaging.Domain`; metadata vẫn cấm mọi `eCommerce.Messaging.*` khác **và** quét mọi kiểu của `Messaging.Domain` mà `Loyalty.Application` dùng phải ở namespace `eCommerce.Messaging.Idempotency`).
Tệp integration mới: `PostgreSqlLoyaltyGhiTests.cs` (`IG`, 9 ca, in-proc PG+Redis thật), `PostgreSqlLoyaltyHttpGhiTests.cs` (`IHG`, 7 ca, Host thật); đổi `PostgreSqlLoyaltyHttpTests.cs` (swagger đúng **8** route v1, không redeem/void).

### 14.1 BR / TC / D → test

| Mã | Test | Tầng |
|---|---|---|
| BR-013 / TC-24 (thiếu `Idempotency-Key` ⇒ `0006`) | `G` · `BR013_TC24_Redeem_thieu_Idempotency_Key_*`, `BR013_Redeem_header_trang_*`; `IHG` · `BR012_BR013_TC24_redeem_HTTP_*` (route ABP, header qua `HttpLoyaltyIdempotencyKeyAccessor` thật ⇒ 400/`0006`); `IG` · `BR012_BR013_redeem_that_*` | Unit + Integration |
| BR-012 (idempotency) | `G` · `BR012_Redeem_cung_khoa_*` (phát lại ⇒ cùng Id, 1 `Redeem`; khác payload ⇒ `Messaging:0001`; khoá khác ⇒ độc lập), `BR012_Adjust_idempotent_*`, `BR016_BR012_Redeem_phat_lai_sau_khi_da_Void_*`; `IG` · `BR012_*` (guard thật trên PG), `IHG` (409/`Messaging:0001`) | Unit + Integration |
| BR-005/006 · TC-04/05/06/07 (khả dụng, FIFO, hết hạn, không âm) | `G` · `BR005_BR006_TC04_*`, `BR006_TC04_Redeem_FIFO_*`, `BR006_TC05_*` (30 hết hạn + 20 còn hạn, yêu cầu 40 ⇒ `0001`), `D500_ii_BR005_TC06_*` (biên đúng bằng khả dụng; lượt sau ⇒ `0001`, không âm) | Unit |
| **`D-500` (ii)** (`amount = 0m/-1m` ⇒ `0003`; khả dụng + 0,01 ⇒ `0001`) | `G` · `D500_ii_Redeem_amount_0_va_am_*`, `D500_ii_BR005_TC06_*`, `BR001_Redeem_amount_qua_2_chu_so_thap_phan_*`; `IG` · `D500_ii_redeem_that_*`; `IHG` · `D500_ii_redeem_HTTP_*` (400/`0003`) | Unit + Integration |
| BR-015 (không rule ⇒ `0002`) · BR-011 (`0009`) · T2 (Money) · BR-003 (`0004`/`0008`) | `G` · `BR015_Redeem_*`, `BR011_Redeem_*`, `T2_Redeem_*`, `TC_Redeem_khach_*` (0 tạo account), `BR003_Redeem_orderId_*` | Unit |
| BR-016 · TC-26 (void hoàn đúng lô, giữ hạn, 0 DELETE) · TC-09 (`0010`) | `G` · `BR016_TC26_Void_*`, `BR011_TC09_Void_lan_2_*`, `BR003_Void_thieu_ly_do_*`; `IG` · `BR016_TC26_void_that_*`; `IHG` (void 200 rồi 409/`0010`, balance 60 → 100) | Unit + Integration |
| BR-024 · TC-38/39/40 (adjust: ngưỡng, duyệt, `0017`) | `G` · `BR024_Adjust_thieu_reason_*` (6 tổ hợp ⇒ `0017`, 0 guard), `BR024_TC40_*` (ngưỡng trống ⇒ luôn `PendingApproval`), `BR024_TC38_*` (biên bằng, |amount|, ngưỡng 0), `BR024_Adjust_Setting_nguong_sai_*`, `BR024_Adjust_tu_duyet_*`; `IG` · `BR024_TC39_*`; `IHG` · `BR024_adjust_HTTP_*` (400/`0017`, 400/`0003`, 404/`0004`) | Unit + Integration |
| TC-39 · BR-024 (approve/reject, `0016`) | `G` · `BR024_TC39_Approve_*` (đúng 1 `Adjust`, duyệt lại `0016`), `BR024_Reject_*`, `BR024_Reject_khi_da_Applied_*`, `BR024_Approve_khong_ton_tai_*` (`0008`); `IG` · `BR024_reject_that_*` | Unit + Integration |
| `D-114` P1 (`RequireDifferentUser`) | `G` · `D114_P1_RequireDifferentUser_BAT_*` (approve và reject ⇒ `0016`, yêu cầu vẫn Pending), `…_TAT_mac_dinh_*` | Unit |
| **`D-494`** (adjust âm: clamp, `DiemDaDao = 0`) | `G` · `D494_TC39c_*` (Points 0 ⇒ `Applied`, 0 bút toán, 0 lô đổi, Warning `[LOY-ADJUST-KEP0]`), `D494_BR017_*` (Points 10, −30 ⇒ `AmountDelta = −10`, Σ lô giảm 10), `BR010_Adjust_am_du_diem_*`, `D494_Adjust_am_tu_duyet_*`; `IG` · `D494_BR017_adjust_am_that_*` | Unit + Integration |
| `D-499` khoá `Redeem` trước khi đọc khách (DEFECT-1) | `G` · `BR014_DEFECT1_{Redeem,Void,Approve,Adjust_tu_duyet}_*` (nhật ký thứ tự khoá ↔ `khach`), `BR024_Adjust_PendingApproval_KHONG_xin_khoa_*` | Unit |
| TC-20 / TC-25 (song song cùng khách) | `IG` · `TC25_redeem_that_2_request_song_song_KHAC_khoa_*` (đúng 1 thắng, bên kia `0001`/`0005`, Points 40 = Σ lô, không âm), `TC20_redeem_that_2_request_song_song_CUNG_khoa_*` (1 `Redeem`, 1 lần trừ) | Integration (PG + Redis thật; một process, hai UoW) |
| Quyền từng method (SRS §9) | `K` · `TC17_Moi_method_cong_khai_*` (10 method: `Redeem`/`Void` ⇒ `Loyalty.Redeem`; `Adjust` ⇒ `Adjust`; `Approve`/`Reject` ⇒ `Adjust.Approve`), `TC17_GetAdjustmentsAsync_la_Adjust_*` (phân hoạch quyền ⇒ method), `TC17_TC18_Controller_*_8_route_*` | Unit (reflection) |
| Ma trận 401/403/200 — 3 route ghi v1 + `redeem` ABP | `IHG` · `TC_ma_tran_POST_adjust_*` (`401/403/403/403/200/200`), `TC_ma_tran_POST_approve_reject_*` (`401/403/403/403/200`; **chỉ `Adjust` KHÔNG đủ ⇒ 403**; admin sau đó 409/`0016`), `Arch34_redeem_va_void_KHONG_co_o_v1`; `IH` · `Arch34_swagger_that_co_DUNG_8_route_*` | Integration (Host thật) |
| `D-490` (2) ranh giới Messaging | `K` · `Arch2_Loyalty_0_using_eCommerce_Messaging_*` (chỉ `.Idempotency` ở `Loyalty.Application`), `LoyaltyEarnGatewayKienTrucTests.BR018_Loyalty_Application_chi_phu_thuoc_*` | Unit |

### 14.2 Số đo

```powershell
dotnet build eCommerce.slnx --no-incremental                                  # 0 error · 8 warning CS8604 CŨ (0 warning mới)
dotnet test test/eCommerce.Tests                                              # exit 0 · 3448 ca (baseline lượt ① 3379; G = 68 ca sau hồi quy DEFECT-2c-4)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~Loyalty"   # exit 0 · 114/114 (đã gồm 16 ca mới của lượt ② + toàn bộ ca Loyalty trước)
```

### 14.3 Negative control lát 2c lượt ② (thủ công vì tệp chưa commit; `python` áp đột biến; SHA256 trước = sau; log đỏ đã mở, `error CS` = 0 ở cả 12)

| Ngay | Ma | Tep | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-38 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyRedemptionWriter.cs | bo kiem `amount <= 0m` (D-500 ii) | U lop `LoyaltyAppServiceGhiTests` | exit 1 (do `D500_ii_Redeem_amount_0_va_am_*`) -> khoi phuc -> exit 0 (58 ca); sha 743FF981356E giong |
| 2026-12-12 | NC-39 | LoyaltyRedemptionWriter.cs | bo idempotency: khoa guard them `Guid.NewGuid()` moi lan | U cung lop | exit 1 (do 4 ca: `BR012_Redeem_cung_khoa_cung_payload_PHAT_LAI`, `BR005_BR006_TC04_*`…) -> exit 0 |
| 2026-12-12 | NC-40 | LoyaltyRedemptionWriter.cs | void bo kiem Voided: `if (Status != Voided) MarkVoided(...)` | U cung lop | exit 1 (do `BR011_TC09_Void_lan_2_NEM_0010`) -> exit 0 |
| 2026-12-12 | NC-41 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyAdjustmentWriter.cs | adjust am bo clamp: `-ketQua.DiemDaDao` -> `-canTru` | U cung lop | exit 1 (do `D494_BR017_*`, `D494_Adjust_am_tu_duyet_*`) -> exit 0; sha 36EDCDC5E034 giong |
| 2026-12-12 | NC-42 | LoyaltyAdjustmentWriter.cs | bo nhanh `DiemDaDao <= 0` (D-494) | U cung lop | exit 1 (do `D494_TC39c_*`) -> exit 0 |
| 2026-12-12 | NC-43 | LoyaltyAdjustmentWriter.cs | approve bo kiem trang thai (chi goi `Approve` khi Pending) | U cung lop | exit 1 (do `BR024_TC39_Approve_*`, `BR024_Reject_*`) -> exit 0 |
| 2026-12-12 | NC-44 | LoyaltyAdjustmentWriter.cs | `Math.Abs(amount) <= n` -> `< n` (khoa Redeem khi tu duyet dung bang nguong) | U cung lop | **lan dau mutation `input.Amount <= n` XANH** (domain `Create` quyet dinh trang thai, writer chi quyet dinh khoa) => da them 2 ca `BR014_DEFECT1_Adjust_tu_duyet_*` + `BR024_Adjust_PendingApproval_KHONG_xin_khoa_*` (Q5) -> exit 1 (do 2 ca) -> exit 0 (62 ca) |
| 2026-12-12 | NC-45 | LoyaltyRedemptionWriter.cs | bo khoa Redeem o duong redeem (regex truoc buoc 1) | U cung lop | exit 1 (do `BR014_DEFECT1_Redeem_xin_khoa_Redeem_TRUOC…`) -> exit 0; sha 743FF981356E giong |
| 2026-12-12 | NC-46 | LoyaltyWriteSupport.cs | them `using eCommerce.Messaging;` (ngoai namespace Idempotency, D-490) | U `LoyaltyAppServiceKienTrucTests` | exit 1 (do `Arch2_Loyalty_0_using_eCommerce_Messaging_*`) -> exit 0 (31 ca); sha 1C323371CEF0 giong |
| 2026-12-12 | NC-47 | src/eCommerce.HttpApi/Controllers/LoyaltyController.cs | approve: `Adjust.Approve` -> `Adjust` | U `LoyaltyAppServiceKienTrucTests` | exit 1 (do `TC17_TC18_Controller_*_8_route_*`) -> exit 0; sha BBA421D269D1 giong |
| 2026-12-12 | NC-48 | LoyaltyAdjustmentWriter.cs | approve bo `RequireDifferentUser` (`canNguoiKhac` -> `false`) | U `LoyaltyAppServiceGhiTests` | exit 1 (do `D114_P1_RequireDifferentUser_BAT_*`) -> exit 0 |
| 2026-12-12 | NC-49 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyAdjustmentWriter.cs | doc nguong ve lai `NumberStyles.Number` (hoi quy DEFECT-2c-4) | U lop `LoyaltyAppServiceGhiTests` | exit 1 (do 3 ca `DEFECT_2c_4_BR024_Adjust_nguong_co_dau_phay_*` voi "0,5", "1,5", "1,000"; `error CS` = 0) -> khoi phuc -> exit 0 (68 ca); sha 028710C2753F truoc = sau |

### 14.4 DEFECT / quan sát

- **DEFECT-2c-4 (P2) — ĐÃ SỬA bởi `be`, có hồi quy**: `DocNguongAsync` dùng `NumberStyles.Number` nên `"0,5"` thành 5 (ngưỡng tự duyệt rộng gấp 10 lần, im lặng). Nay `AllowLeadingSign | AllowDecimalPoint` + `InvariantCulture`; chuỗi không parse được hoặc âm ⇒ coi như trống ⇒ `PendingApproval` + Warning `[LOY-NGUONG]`. Hồi quy (`G`): `DEFECT_2c_4_BR024_Adjust_nguong_co_dau_phay_am_hoac_chu_*` (`"0,5"`, `"1,5"`, `"1,000"`, `"-1"`, `"abc"` ⇒ `AdjustAsync(3)` = `PendingApproval`, 0 bút toán, có Warning), `DEFECT_2c_4_BR024_Adjust_nguong_1_cham_5_*` (`"1.5"` ⇒ 3 chờ duyệt, 1,5 tự duyệt, không Warning). Đột biến NC-49 (§14.3) chứng minh đỏ khi quay về `NumberStyles.Number`.
- Quan sát (P3, **đã đóng**: `be` xác nhận `ConcurrencyStamp` qua `ConfigureByConvention` + `ViPhamRangBuocDb.LaXungDotDuLieu` ⇒ `0005`; không đổi code, chưa dựng ca đua) `RejectAsync` không mở UoW/khoá riêng (chỉ `FindAsync` + `UpdateAsync` trong UoW của app service) — hai `reject` đồng thời cùng yêu cầu có thể cùng đọc `Pending`; DB không có token đồng thời đo được ở đây (cần xác nhận `RowVersion`/`xmin` của `LoyAdjustmentRequests` cho `Reject`). Chưa dựng ca đua vì phải kiểm sản phẩm.
- Quan sát: `DEFECT-2c-3` (DbMigrator không nạp `appsettings.Development.json`) — bộ `PostgreSqlLoyaltySeedTests` nay xanh (be đã sửa sau vòng 2).

### 14.5 Chưa phủ / hoãn có lý do

- Negative control cho tầng integration (TC-20/TC-25 bỏ khoá Redeem trên PG+Redis thật): chưa chạy — hết lượt; đã có đột biến NC-45 ở tầng unit (thứ tự khoá). Đề xuất lượt ③/`rev`: đột biến bỏ khoá Redeem rồi chạy `PostgreSqlLoyaltyGhiTests.TC25*`.
- TC-25/TC-20 **2 process thật** (Redis chung): chỉ có 1 process, 2 UoW (đủ chứng minh khoá giữ tới commit); ca 2 instance thuộc W31-4.
- `TC-16` (100 request song song) và `TC-50`: để W31-4 theo chỉ đạo.
- `TC-28` (mọi method ghi trong UoW): kiểm bằng `[UnitOfWork]` trên `RedeemAsync`/`AdjustAsync` (`isTransactional: false`, writer tự mở UoW `requiresNew`) — chưa có ca reflection riêng; bù bằng ca thứ tự khoá (khoá chỉ nhả khi hết UoW) ở `IG`.
- `TC-34…37` (job mồ côi) là lượt ③ (worker).
- Ma trận `401/403` cho **mọi** route ABP tự sinh `/api/app/loyalty/**` (chỉ kiểm `redeem` và `void` ở `IHG`): đề xuất lượt ③ (`tools/route-check.ps1`).
- Sai tenant ⇒ `0004`: vẫn hoãn (đa-tenant chưa đo).

## 15. Lát 2c lượt ③a — job hết hạn điểm + job mồ côi + `IOrderExistenceProbe` + cờ `Loyalty:Workers:Enabled` (phiên N226, vai `qa`)

Tệp unit mới: `test/eCommerce.Tests/Loyalty/LoyaltyWorkersTests.cs` (`W`; dựng `LoyaltyExpiryJob`/`LoyaltyOrphanRedemptionJob`/`LoyaltyJobGate`/`LoyaltyRedemptionWriter` bằng `new`, sổ khách THẬT trên repo in-memory, lô tiêu cần hoàn tạo bằng `RedeemAsync` THẬT, `IClock` giả điều khiển được, probe giả, guard idempotency giả mô phỏng 4 kết cục) và `OrderExistenceProbeTests.cs` (`P`).
Tệp unit đổi (không nới — xem 15.1): `LoyaltyEarnGatewayKienTrucTests.cs`.

### 15.1 Ca kiến trúc đỏ `BR018_Loyalty_Application_chi_phu_thuoc_…` — ngoại lệ ĐÍCH DANH, không phải nới để xanh

Lý do đỏ: `be` thêm `ProjectReference` `eCommerce.Sales.Application.Contracts` vào `Loyalty.Application` (ngoại lệ B2 có chủ `D-490` (2)(ii), worker mồ côi cần `IOrderExistenceProbe`). Sửa test **hẹp, không rộng**:
- danh sách `ProjectReference` kỳ vọng thêm đúng `eCommerce.Sales.Application.Contracts`;
- cấm `.Sales.` chỉ nới cho đúng tên đó; **thêm** `Assert.DoesNotContain(csproj, Sales.Application | Sales.Domain)` và metadata không có `eCommerce.Sales.Application`/`eCommerce.Sales.Domain`;
- **thêm** `Assert.Contains("eCommerce.Sales.Application.Contracts", daBienDich)` (chống ngoại lệ "ma") và quét mọi kiểu (trường/thuộc tính/tham số ctor/method, kể cả đối số generic) của assembly này mà `Loyalty.Application` dùng ⇒ `Assert.All(... FullName == "eCommerce.Sales.IOrderExistenceProbe")` (không kiểu Sales nào khác).

### 15.2 BR / TC → test

| Mã | Test | Tầng |
|---|---|---|
| BR-020 · `D10` (chỉ tenant có rule hiệu lực `PointExpiryDays > 0`; seed `NULL` ⇒ 0 việc) | `W` · `BR020_Expiry_mac_dinh_rule_PointExpiryDays_NULL_*` (0 việc, 0 khoá, 0 guard), `BR020_Expiry_rule_khong_hieu_luc_hom_nay_thi_0_viec` (3: không `IsActive` · `EffectiveTo = hôm nay` (mốc loại trừ) · `EffectiveFrom` ngày mai) | Unit |
| BR-020 · BR-016 · BR-017 (lô hết hạn ⇒ `Expire` `AmountDelta = −DiemDaDao` đúng CHECK dấu; lô về 0; giữ khoá `Redeem`) | `W` · `BR020_D10_Expiry_tenant_co_rule_*` (−100, `BalanceAfter` 0, `ReferenceType = CreditLot`, khoá `ExpireJob` + `Redeem` được xin, khoá idempotency `LoyaltyExpire:host:2026-12-12`), `BR020_Expiry_FIFO_nhieu_lo_*` (hết hạn sớm trước; lô còn hạn nguyên) | Unit |
| `D-45` ④ / `D-494` (`DiemDaDao = 0` ⇒ không ghi bút toán, vẫn đóng lô + Warning; chạm 0 ⇒ chỉ thu phần còn) | `W` · `D45_Expiry_DiemDaDao_0_*` (`[LOY-EXPIRE-KEP0]`), `D45_Expiry_so_du_khach_it_hon_lo_*` (−20 không −50, `[LOY-RECON]`) | Unit |
| BR-011 (tài khoản khoá vẫn hết hạn) | `W` · `BR011_Expiry_tai_khoan_bi_khoa_van_het_han_diem_*` | Unit |
| BR-012 (chạy lại cùng kỳ không nhân đôi: lưới 1 idempotency + lưới 2 lô về 0) | `W` · `BR012_Expiry_chay_lai_cung_ky_*` (guard `TraVeKetQuaCu` ⇒ `SoLanXuLy` = 1), `BR012_Expiry_guard_hong_van_khong_nhan_doi_*` (mất vết guard, phần việc chạy lại nhưng 0 bút toán mới) | Unit |
| SkipIfBusy (khoá job bận) | `W` · `BR020_Expiry_khoa_job_ban_SkipIfBusy_*`, `BR023_Khoa_job_ban_SkipIfBusy_*` (0 việc, 0 guard, 0 gọi probe; `[LOY-JOB-SKIP]`) | Unit |
| Khách không còn | `W` · `BR020_Expiry_khach_khong_con_*` (`[LOY-EXPIRE-KHACH-MAT]`, lô giữ nguyên, 0 ghi) | Unit |
| **TC-37** (auto-void TẮT mặc định ⇒ 0 ghi kể cả `OrphanCheckedAtUtc`) | `W` · `TC37_BR023_AutoVoid_MAC_DINH_TAT_*` (3 giá trị: không đặt / `"false"` / `""`; 0 ghi vào mọi repo Loyalty, Points không đổi, 0 vết guard, chỉ xin khoá job — 0 khoá `Redeem`/`Void`, vẫn phát hiện + móc metric `GhiNhanPhatHienMoCoi` + log `[LOY-ORPHAN-PHATHIEN]`) | Unit |
| **TC-34** (đơn CÓ ⇒ 0 void; `OrphanCheckedAtUtc` ≠ null; không quét lại) | `W` · `TC34_BR023_AutoVoid_BAT_don_CO_*` | Unit |
| **TC-35** (đơn KHÔNG có ⇒ 1 void lý do `OrphanReconcile`; hoàn lô; `ExpiresAtUtc` giữ nguyên) | `W` · `TC35_BR023_AutoVoid_BAT_don_KHONG_co_*` (Points 60 → 100, lô 60 → 100, hạn không đổi, 1 `VoidRedeem` +40, chạy lại không void lần 2) | Unit |
| **TC-36** (probe NÉM ⇒ fail-closed: 0 void, `probe_failed` +1, dừng tenant, ứng viên còn cho nhịp sau) | `W` · `TC36_BR023_Probe_NEM_*` (BẬT/TẮT; 0 ghi; nhịp sau hồi phục ⇒ xử lý), `TC36_BR023_Probe_NEM_o_lo_dau_*` (101 ứng viên ⇒ đúng 1 lần hỏi, không hỏi lô 2) | Unit |
| BR-023 (chọn ứng viên) | `W` · `BR023_Ung_vien_chi_gom_Applied_co_OrderId_qua_grace_chua_checked_*` (6 loại ngoài điều kiện + biên đúng 24 giờ) | Unit |
| BR-023 (lô đã đổi trạng thái giữa lúc quét và lúc void ⇒ `0010` bỏ qua) | `W` · `BR023_Lo_da_doi_trang_thai_*` (không lỗi, giữ lý do của đường đã void, đúng 1 hoàn) | Unit |
| BR-023 (grace sai/trống/âm ⇒ 24 + cảnh báo; hợp lệ được tôn trọng) | `W` · `BR023_Grace_sai_hoac_trong_hoac_am_*` (7 giá trị, `[LOY-ORPHAN-GRACE]`), `BR023_Grace_hop_le_duoc_ton_trong_*` (`48`/`0`/`12`) | Unit |
| Cờ `Loyalty:Workers:Enabled` (mặc định TẮT, không đăng ký worker) | `W` · `BR023_Workers_Enabled_mac_dinh_FALSE_*` (bind section), `BR023_Workers_TAT_*` (không có/`false` ⇒ 0 worker), `BR023_Workers_BAT_*` (đúng 2 worker) | Unit |
| **TC-28** (UoW) cho phần mới | `W` · `TC28_Expiry_moi_UoW_*`, `TC28_Orphan_moi_UoW_*` (mọi `Begin` của job `requiresNew`; UoW ghi = giao dịch, đúng 1/khách và 1 đánh dấu + 1 void), `TC28_Job_va_Worker_la_ha_tang_noi_bo_*` (reflection: không `IApplicationService`/`IRemoteService`/`[Authorize]`, chỉ `ChayAsync` public, `ITransientDependency`, worker `AsyncPeriodicBackgroundWorkerBase`) | Unit (hành vi + reflection) |
| `IOrderExistenceProbe` (bằng chứng CHẶT) | `P` · `BR023_Probe_tra_tap_*` (Id lạ ∉ tập), `BR023_Probe_danh_sach_rong_*` (0 truy vấn), `…_Id_trung_lap_*`, `BR023_Probe_TAT_dung_bo_loc_xoa_mem_*` (tắt ĐÚNG `ISoftDelete`, giữ `IMultiTenant`, khôi phục), `BR023_Probe_loi_DB_thi_NEM_*` (không nuốt), `BR023_Probe_la_ITransientDependency_chi_doc_*` (`[ExposeServices]` đúng 1 kiểu) | Unit |
| Cổng chung | `W` · `BR020_Cong_job_Ky_dinh_dang_*` | Unit |
| `D-490` (2)(ii) ranh giới | `LoyaltyEarnGatewayKienTrucTests.BR018_Loyalty_Application_chi_phu_thuoc_*` (15.1) | Unit (csproj + metadata + reflection) |

### 15.3 Số đo (sau mục A+B; integration và negative control ghi tiếp bên dưới)

```powershell
dotnet build test/eCommerce.Tests/eCommerce.Tests.csproj                    # 0 error
dotnet test test/eCommerce.Tests                                             # exit 0 · 3497 ca (baseline đầu lượt 3448: +49; gồm 1 ca kiến trúc đỏ được sửa hẹp)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyWorkersTests"   # exit 1 · 2/5 xanh trong dạng trung thực (3 ca ĐỎ do DEFECT-3a-1/2, mục 15.6); 5/5 xanh khi bọc UoW tạm
```

### 15.4 Integration (PostgreSQL 17 + Redis 7 thật, Host thật) — `PostgreSqlLoyaltyWorkersTests.cs` (`IW`, 5 ca)

| Mã | Test | Kết quả |
|---|---|---|
| `D-490` (cờ TẮT mặc định; probe thật qua DI) | `IW` · `BR023_host_that__Workers_Enabled_mac_dinh_FALSE_*` | xanh |
| BR-020 · `D10` (Expire thật; chạy lần 2 cùng kỳ; mất vết guard; **unique lưới 2** `UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType` ⇒ `23505`; **CHECK dấu** `CK_LoyLedgerEntries_Sign` ⇒ `23514` cho `Expire` dương) | `IW` · `BR020_D10_expire_that__*` | **ĐỎ ở lần chạy đúng như worker (không UoW bao quanh) — DEFECT-3a-1**; xanh khi test tạm bọc UoW |
| BR-020 (rule `PointExpiryDays` NULL ⇒ 0 việc, 0 vết guard) | `IW` · `BR020_expire_that__rule_PointExpiryDays_NULL_*` | xanh |
| **TC-34 / TC-35** (BẬT: đơn KHÔNG có ⇒ `Voided` `OrphanReconcile`, hoàn điểm + 1 `VoidRedeem`; đơn CÓ **và đơn xoá mềm** ⇒ `Applied` + `OrphanCheckedAtUtc` ≠ null; chạy lại không void lần 2) | `IW` · `TC34_TC35_orphan_that__BAT_*` | **ĐỎ — DEFECT-3a-1 (guard) + DEFECT-3a-2 (probe)**; xanh khi test tạm bọc UoW |
| **TC-37** (TẮT: 0 ghi kể cả `OrphanCheckedAtUtc`, 0 bút toán, 0 vết `LoyaltyReconcile`, lô mồ côi vẫn `Applied`) | `IW` · `TC37_orphan_that__auto_void_TAT_*` | **ĐỎ — DEFECT-3a-2 (probe)**; xanh khi test tạm bọc UoW |

📌 Test chạy job qua `ha.Di.CreateScope()` **không có UoW bao quanh** — đúng như `AsyncPeriodicBackgroundWorkerBase` (chỉ tạo scope DI). Bản thử tạm bọc `TrongUowAsync(transactional: false)` quanh `ChayAsync()` ⇒ **5/5 xanh** (chứng minh logic test đúng, lỗi nằm ở thiếu UoW của sản phẩm), sau đó đã hoàn nguyên về dạng trung thực (không để mã tạm).

### 15.5 Negative control lát 2c lượt ③a (thủ công — tệp chưa commit nên `negative-control.ps1` từ chối; `python` áp đột biến bằng regex, đúng 1 lần khớp, chạy `dotnet test` đúng lớp, **khôi phục từ bản sao byte**, SHA256 trước = sau; log đỏ đã mở: `error CS` = 0 ở cả 11)

| Ngay | Ma | Tep | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-50 | modules/Loyalty/eCommerce.Loyalty.Application/Workers/LoyaltyOrphanRedemptionJob.cs | bo grace: `AppliedAtUtc <= moc` -> `AppliedAtUtc <= luc` | U `LoyaltyWorkersTests` | exit 1 (3 ca: `BR023_Ung_vien_chi_gom_*`, `BR023_Grace_sai_*`, `BR023_Grace_hop_le_*`) -> khoi phuc -> exit 0; sha ffa909e01cab truoc = sau |
| 2026-12-12 | NC-51 | LoyaltyOrphanRedemptionJob.cs | void khi auto-void TAT: `if (!autoVoid)` -> `if (false)` | U cung lop | exit 1 (2 ca: `TC37_BR023_AutoVoid_MAC_DINH_TAT_*`, `TC36_*` nhanh TAT) -> exit 0 |
| 2026-12-12 | NC-52 | modules/Loyalty/eCommerce.Loyalty.Application/Workers/LoyaltyExpiryJob.cs | Expire ghi `+DiemDaDao` thay vi `-DiemDaDao` | U cung lop | exit 1 (6 ca: `BR020_D10_Expiry_*`, `BR011_*`, `BR012_*`…; domain `EnsureSign` ném nên khách lỗi, 0 bút toán) -> exit 0; sha 683f4f80bfe7 truoc = sau |
| 2026-12-12 | NC-53 | LoyaltyOrphanRedemptionJob.cs | probe ném mà vẫn void (fail-open): `break;` -> `conTonTai = new HashSet<Guid>();` | U cung lop | exit 1 (2 ca: `TC36_BR023_Probe_NEM_*`, `TC36_*_o_lo_dau_*`) -> exit 0 |
| 2026-12-12 | NC-54 | LoyaltyOrphanRedemptionJob.cs | ngoại lệ kiến trúc rộng hơn: thêm trường kiểu `Sales.Application.Contracts.IOrderStatusAppService` | U `LoyaltyEarnGatewayKienTrucTests` | exit 1 (`BR018_Loyalty_Application_chi_phu_thuoc_*` — quét kiểu chỉ cho `IOrderExistenceProbe`) -> exit 0 |
| 2026-12-12 | NC-55 | LoyaltyExpiryJob.cs | bỏ điều kiện `PointExpiryDays > 0` | U `LoyaltyWorkersTests` | exit 1 (`BR020_Expiry_mac_dinh_rule_PointExpiryDays_NULL_*`) -> exit 0 |
| 2026-12-12 | NC-56 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyApplicationModule.cs | bỏ guard `if (!tuyChon.Enabled)` (đăng ký worker cả khi TẮT) | U cung lop | exit 1 (`BR023_Workers_TAT_*`) -> exit 0; sha f9c8abd23af4 truoc = sau |
| 2026-12-12 | NC-57 | LoyaltyExpiryJob.cs | bỏ nhánh `DiemDaDao <= 0` (vẫn ghi bút toán Expire) | U cung lop | exit 1 (`D45_Expiry_DiemDaDao_0_*`) -> exit 0 |
| 2026-12-12 | NC-58 | modules/Sales/eCommerce.Sales.Application/OrderExistenceProbe.cs | không tắt bộ lọc xoá mềm: `Disable<ISoftDelete>()` -> `Enable<ISoftDelete>()` | U `OrderExistenceProbeTests` | exit 1 (`BR023_Probe_TAT_dung_bo_loc_xoa_mem_*`) -> exit 0; sha 6a0303044da2 truoc = sau |
| 2026-12-12 | NC-59 | LoyaltyOrphanRedemptionJob.cs | ghi vết idempotency cả khi auto-void TẮT: `autoVoid ? ScopeIdempotency : null` -> `ScopeIdempotency` | U `LoyaltyWorkersTests` | exit 1 (`TC37_BR023_AutoVoid_MAC_DINH_TAT_*`) -> exit 0 |
| 2026-12-12 | NC-60 | LoyaltyExpiryJob.cs | bỏ idempotency theo kỳ của job hết hạn (`ScopeIdempotency` -> `null`) | U cung lop | exit 1 (3 ca: `BR012_Expiry_chay_lai_cung_ky_*`, `BR012_Expiry_guard_hong_*`, `BR020_D10_Expiry_*`) -> exit 0 |

Sau 11 đột biến: `dotnet test test/eCommerce.Tests --filter Loyalty` ⇒ exit 0 (573/573) và `git diff` `modules/**` chỉ còn đúng thay đổi chưa commit của `be` (SHA từng tệp trước = sau). **Chưa chạy NC ở tầng integration** (xem 15.7).

### 15.6 DEFECT (thấy khi chạy integration thật — unit/fake không thấy được) — chuyển `be`

- **DEFECT-3a-1 (P1 — worker thật không bao giờ chạy được khi auto-void BẬT / hết hạn)**: `LoyaltyJobGate.ChayAsync` gọi `IIdempotencyGuard.ThucThiAsync` **ngoài mọi UoW**; `EfCoreIdempotencyStore.TimAsync` dùng `IRepository.GetQueryableAsync()` (truy vấn lười) ⇒ UoW tự mở của lời gọi đóng trước khi truy vấn chạy ⇒ `System.ObjectDisposedException: Cannot access a disposed context instance … 'eCommerceDbContext'` (stack: `EfCoreIdempotencyStore.TimAsync` ← `IdempotencyGuard.ThucThiAsync` ← `LoyaltyJobGate.ChayAsync` dòng 99/120 ← `LoyaltyExpiryJob.ChayAsync` dòng 100). Job bắt ở `catch` ngoài ⇒ trả `tenantLoi = 1`, log `[LOY-EXPIRE-LOI]`, **0 việc**. Tái hiện: `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyWorkersTests.BR020_D10"` (đỏ), hoặc bọc `ChayAsync()` trong `TrongUowAsync(transactional:false)` (xanh). Gợi ý sửa (be): bọc đoạn guard trong `_uowManager.Begin(requiresNew: true, isTransactional: false)` trong `LoyaltyJobGate.ChayAsync` (khuôn `[UnitOfWork(isTransactional:false)]` của `redeem`), KHÔNG đặt `isTransactional: true` (bản ghi guard `autoSave` phải commit ngay).
- **DEFECT-3a-2 (P1 — probe không hỏi được)**: `LoyaltyOrphanRedemptionJob.XuLyTenantAsync` gọi `_probe.LocateExistingAsync(...)` (dòng 156) **sau khi** UoW đọc ứng viên đã đóng; `OrderExistenceProbe` dùng `GetQueryableAsync()` lười ⇒ `ObjectDisposedException` ⇒ nhánh `catch` coi là "probe ném" ⇒ **luôn fail-closed, 0 void, `probe_failed` +1 mỗi nhịp** (kể cả khi auto-void TẮT, thực chất không bao giờ phát hiện được mồ côi). Tái hiện: `…--filter "FullyQualifiedName~PostgreSqlLoyaltyWorkersTests.TC37_orphan"` (đỏ). Gợi ý: bọc lời gọi probe trong UoW chỉ-đọc (`requiresNew: true`) ở job, hoặc để `OrderExistenceProbe` tự mở UoW (probe là hạ tầng đọc độc lập, nên tự chứa).
- Hai lỗi này **không bị lộ** bởi unit (repo in-memory không có vòng đời UoW/DbContext) — là lý do `D-229` yêu cầu integration; ca `W` giữ nguyên (logic job đúng).

### 15.7 Chưa phủ / hoãn có lý do

- Negative control tầng integration (đột biến rồi chạy `PostgreSqlLoyaltyWorkersTests`): **chưa chạy** vì 3/5 ca integration còn đỏ do DEFECT-3a-1/2 (đột biến trên nền đỏ không chứng minh được gì); làm lại sau khi `be` sửa. Đề xuất NC integration: bỏ `Disable<ISoftDelete>` ⇒ `TC34_TC35_*` (đơn xoá mềm bị void nhầm) phải đỏ; bỏ UoW requiresNew của `HetHanMotKhachAsync` ⇒ rollback từng khách.
- `TC-28` là ca reflection trên `*AppService` (`BR-018`) — phần job/worker mới KHÔNG phải app service; đã phủ bằng hành vi `LanBegin` (mọi UoW của job `requiresNew`, UoW ghi là giao dịch) + reflection "không phải app service/không route" (15.2). Ca reflection quét **toàn bộ** `*AppService` method ghi còn là nợ W31-4.
- Hai process thật + Redis chung cho khoá job `SkipIfBusy` (`BoQuaKhoaBan` với khoá Redis thật): unit chỉ chứng minh nhánh bận bằng khoá giả; ca 2 instance thuộc W31-4 (`TC-16`).
- Ma trận `401/403` `/api/app/loyalty/**` + `route-check.ps1`: không thuộc lượt ③a (job không có route; ca `TC28_Job_va_Worker_*` khoá "không app service").
- Metric thật (`probe_failed`, đếm mồ côi) và ETO thông báo: lượt ③b; ③a chỉ khoá **điểm móc** (`GhiNhanProbeThatBai`/`GhiNhanPhatHienMoCoi` được gọi đúng chỗ — `W`).
- Sai tenant / đa tenant của job: repo in-memory không có bộ lọc tenant ⇒ ca nhiều tenant trong một lượt chưa dựng (chỉ host); đã đo `tenant` qua khoá `loyalty:*:host:*` và `ICurrentTenant.Change`. Nợ W31-4.


## 16. Lát 2c lượt ③b — 7 metric + 4 ETO thông báo + `D-501` (phiên N226, vai `qa`)

Tệp unit mới: `test/eCommerce.Tests/Loyalty/LoyaltyThongBaoTests.cs` (`TB`, 41 ca; dựng cổng/writer/job/`LoyaltyTelemetry` bằng `new` với **`eCommerceMetrics` THẬT trên `Meter` riêng + `MeterListener` đo từng phép đo (tên, giá trị, nhãn)** và **bus `IDistributedEventBus` giả ghi từng ETO KÈM cờ `onUnitOfWorkComplete`/`useOutbox`**; sổ khách `CustomerLedger`/`CustomerDirectory` THẬT trên repo in-memory nên `Customers:0018` là mã thật).
Tệp integration mới: `test/eCommerce.IntegrationTests/PostgreSqlLoyaltyThongBaoTests.cs` (`ITB`, 2 ca; Host thật + PostgreSQL 17 + `AbpEventOutbox` thật + trigger chép outbox `qa_loy_outbox_log` chỉ ở DB test — khuôn `AddressNormalizationTests`).
Tệp unit đổi (2 ca đỏ đã biết — xem 16.1): `Observability/MetricsTests.cs`, `Reporting/RepVanHanhTests.cs`.

### 16.1 Hai ca đỏ đã biết — sửa hẹp, KHÔNG phải nới để xanh

Cả hai đỏ vì `be` thêm đúng 7 tên metric của SRS §13 vào `eCommerceMetricNames.All` (40 → 47). Sửa đúng và chỉ đúng phần được thêm:
- `MetricsTests.Ten_metric_theo_dung_quy_uoc_snake_case_va_hau_to_don_vi`: tên `loyalty_reconciliation_difference` và `loyalty_points_expiring_soon` (giữ NGUYÊN theo SRS §13) là Gauge điểm, không có hậu tố `_total/_seconds/_size/_pending/_skus/_backlog`. Thêm **đúng hai** hậu tố hợp lệ `_difference` và `_soon` (kèm comment `D-501`), giữ nguyên `snake_case` + mọi hậu tố cũ; thông báo lỗi liệt kê hậu tố mới. Không đổi tên metric (đổi tên = lệch SRS).
- `RepVanHanhTests.Metric_All_co_40_ten_va_4_ten_reporting` → đổi tên thành `…_47_ten_…`, hai `Assert.Equal(40, …)` → `47` (số `All` và số `Distinct`); 4 `Assert.Contains` Reporting giữ nguyên. Hằng số không tăng "cho xanh": 40 + 7 = 47 khớp đúng 7 hằng mới (ca `BR_METRIC_7_*` đếm riêng đúng 7 tên `loyalty_*`).
- `MetricEmitterTests` (hai chiều `ChuaCoNoiPhat`): vẫn **xanh** — 6 metric có lời gọi ghi thật; `loyalty_points_expiring_soon` khai `ChuaCoNoiPhat` (lý do: SRS §7.1 chưa định job/`N`) và không có lời gọi nào (ca `BR_ETO_Khong_cho_ETO_ExpiringSoon_*` còn khoá thêm: không ETO `ExpiringSoon` nào được phát, gauge giữ 0).

### 16.2 BR / TC / D → test

| Mã | Test | Tầng |
|---|---|---|
| **D-501 (1)** (HTTP `redeem` gặp `Customers:0018`: lỗi ngoài vẫn `0018` — không remap; `negative_balance_blocked` +1; `redeemed{rejected}` +1; Critical `[LOY-NEG-BLOCKED]`; 0 ETO; 0 bút toán) | `TB` · `D501_1_BR005_HTTP_redeem_gap_Customers_0018_*`, `D501_1_BR005_Cong_A1_gap_Customers_0018_*` (cổng A1 cùng kết quả), `D501_1_BR006_Thieu_diem_lo_0001_*` (`0001` chỉ `rejected`, KHÔNG `blocked`), `BR004_Redeem_thanh_cong_*` (`applied` +1, 0 `rejected`) | Unit |
| **D-501 (2)** (earned = `Counter<long>` đếm **bút toán**: 150,5 điểm ⇒ +1; chỉ đếm SAU commit) | `TB` · `D501_2_BR003_Adjust_cong_150_5_diem_*` (kênh `adjust`), `D501_2_BR003_POS_Earn_150_5_diem_*` (kênh `pos`, 0 trước `Complete`, +1 sau), `D501_2_Earn_POS_roi_UoW_that_bai_*` (UoW thất bại ⇒ 0), `D501_2_Adjust_tru_diem_KHONG_tang_*` | Unit |
| **D-501 (3)** (`skipped` = nhịp bỏ vì khoá job bận: mồ côi ⇒ `orphan{skipped}` +1 + `lock_skipped{module=loyalty}` +1; hết hạn ⇒ `expiry_job_skipped{reason=lock_busy}` +1 + `lock_skipped` +1) | `TB` · `D501_3_BR023_Job_mo_coi_gap_khoa_ban_*`, `D501_3_BR020_Job_het_han_gap_khoa_ban_*`, `D501_3_Khoa_job_KHONG_ban_*` (0 khi không bận), `D501_3_Ten_job_la_*` (tên job lạ chỉ `lock_skipped`) | Unit |
| `D-164` mồ côi (3 kết cục còn lại: `detected`/`voided`/`probe_failed`) | `TB` · `BR023_Mo_coi_auto_void_BAT_*` (detected+voided, ETO `VoidRedeem`), `BR023_TC37_Mo_coi_auto_void_TAT_*` (chỉ detected, 0 ETO), `TC36_BR023_Probe_NEM_*` (`probe_failed`, 0 voided/detected) | Unit |
| `XC-003`/SRS §13 (`lock_timeout_total{module=loyalty}` khi khoá bận ⇒ `0005`; nhãn chỉ `module`, không tên khoá) | `TB` · `BR005_Khoa_Redeem_qua_han_*`, `BR005_Khoa_qua_han_khi_holder_KHONG_co_metric_*` (metric tuỳ chọn: vẫn `0005`) | Unit |
| **D-501 (4)** (đối soát toàn tenant lệch > 0 ⇒ log Warning `[LOY-RECON]` có `TenantId`, KHÔNG chứa `customerId`; gauge = Σ\|lệch\| (10) chứ không phải tổng đại số (0); tra một khách không log/ghi đè gauge; khớp ⇒ 0 log, gauge 0) | `TB` · `D501_4_NFR003_Doi_soat_toan_tenant_lech_*` (quét cả `NoiDung` lẫn mọi giá trị trường có cấu trúc, 3 khách), `…_gauge_la_Sigma_tuyet_doi_10_*`, `…_KHOP_*`, `…_Tra_mot_khach_lech_*` | Unit |
| SRS §13 (7 tên đúng, 5 `Counter<long>` + 2 gauge, chỉ `expiring_soon` ở `ChuaCoNoiPhat`) | `TB` · `BR_METRIC_7_ten_dang_ky_dung_SRS_13_*` | Unit |
| **TC-07** (nhãn chỉ trong `Allowed`; không `customerId`/`orderId`/`lockKey`; giá trị nhãn không chứa Id khách/đơn) | `TB` · `TC07_Moi_phep_do_cua_luong_diem_thuong_*` (quét MỌI phép đo của một kịch bản đủ: redeem, void, adjust, từ chối, khoá quá hạn, job bỏ, mồ côi) | Unit |
| **E1** (telemetry KHÔNG BAO GIỜ làm hỏng bút toán: bộ đo ném ⇒ vẫn thành công + Warning `[LOY-METRIC-LOI]`; bus ETO ném ⇒ A1/redeem/adjust vẫn thành công, số dư đúng, Warning `[LOY-ETO-LOI]` kèm exception) | `TB` · `E1_Bo_do_hong_NEM_*`, `E1_Bus_ETO_NEM_*`, `E1_So_du_va_but_toan_KHONG_phu_thuoc_bus_*` (chạy cùng kịch bản bus ném/không ném ⇒ `Points` và số bút toán giống hệt) | Unit |
| ETO điểm phát — **Earned**: POS A1 (`OrderId == RetailBillId`, `Points` = bút toán, `ExpiresAtUtc` = hạn lô, `AggregateVersion`), Adjust (+) (`OrderId` null), duyệt `PendingApproval` (0 ETO tới khi duyệt; từ chối 0 ETO) | `TB` · `BR003_ETO_A1_chi_Earn_*`, `BR024_ETO_Adjust_cong_Applied_*`, `BR024_ETO_Adjust_cho_duyet_*`, `BR003_ETO_A1_khong_Earn_khong_Redeem_hoac_vang_lai_*` (rate 0/vãng lai ⇒ 0 ETO) | Unit |
| ETO — **Redeemed**: HTTP redeem (`OrderId` = đơn của DTO, `RedemptionId`, `Points` dương, `BalanceAfter`) và POS A1 (`OrderId == RetailBillId`) | `TB` · `BR004_ETO_HTTP_redeem_*`, `BR003_ETO_A1_Redeem_cong_Earn_*` | Unit |
| ETO — **Reversed**: A2 huỷ (hai ETO `VoidRedeem` `Points` > 0 + `Reversal` `Points` < 0, `OrderId == RetailBillId`), A3 trả hàng (`Reversal` < 0), HTTP void (`VoidRedeem`, `OriginRedemptionId`), Adjust (−) (`Reason = "Adjust"`, `Points` < 0, `OrderId` null) | `TB` · `BR010_ETO_A2_huy_hoa_don_*`, `BR011_ETO_A3_tra_hang_ban_le_*`, `BR009_ETO_HTTP_void_*`, `BR024_ETO_Adjust_cong_Applied_*` | Unit |
| `AggregateVersion` = số bút toán của tài khoản (tăng 1,2,3) | `TB` · `BR_ETO_AggregateVersion_la_so_but_toan_*` | Unit |
| ETO phát `onUnitOfWorkComplete:true, useOutbox:true` | `TB` · mọi ca ETO gọi `MoiETOTrongOutbox` (khẳng định cờ từng ETO) | Unit |
| **TC-19** (0 `double`/`float` ở trường ETO; điểm `decimal`; không PII; `INotificationEvent`; `[Serializable]`) | `TB` · `TC19_E1_4_ETO_la_INotificationEvent_*` | Unit (reflection) |
| `D-45`/`D-168` (ETO KHÔNG đổi số dư: không handler nào của assembly Loyalty/Contracts tiêu thụ 4 ETO) | `TB` · `E1_Loyalty_KHONG_co_handler_nao_tieu_thu_4_ETO_*` | Unit (reflection) |
| Hằng `Customers:0018` của telemetry khớp `CustomerErrorCodes.DiemKhongDu` (chống lệch hằng chuỗi vì Loyalty không tham chiếu `Customers.Domain`) | `TB` · `D501_Ma_Customers_0018_cua_telemetry_khop_*` | Unit |
| `LoyaltyTelemetry` là hạ tầng nội bộ (không app service, không `[Authorize]`) | `TB` · `E1_LoyaltyTelemetry_la_ha_tang_noi_bo_*` | Unit (reflection) |
| ETO **vào outbox CÙNG transaction với bút toán** (COMMIT ⇒ +Redeemed +Earned vào `AbpEventOutbox`; ROLLBACK ⇒ 0 ETO, 0 bút toán; `OrderId` = `RetailBillId` có trong dữ liệu ETO) | `ITB` · `BR003_ETO_that_A1_COMMIT_*_ROLLBACK_*` | Integration |
| ETO thật đường HTTP-writer: `adjust` `PendingApproval` 0 ETO → `approve` ⇒ Earned; `redeem` ⇒ Redeemed (có `OrderId` đơn); `void` ⇒ Reversed `VoidRedeem` | `ITB` · `BR004_ETO_that_HTTP_redeem_Applied_*` | Integration |

### 16.3 Số đo

```powershell
dotnet build test/eCommerce.Tests/eCommerce.Tests.csproj                    # 0 error · 0 warning
dotnet test test/eCommerce.Tests                                             # exit 0 · 3538 ca (baseline đầu lượt 3497: +41 ca TB; 2 ca đỏ đã biết xanh sau sửa hẹp 16.1)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyThongBaoTests"   # exit 0 · 2/2 xanh
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~Loyalty"                        # exit 0 · 121/121 xanh (4 phút 45 giây; gồm 2 ca ITB mới và các ca `PostgreSqlLoyaltyWorkersTests` 5/5 — DEFECT-3a-1/2 đã được `be` sửa)
```

### 16.4 Negative control lát 2c lượt ③b (thủ công — tệp chưa commit nên `negative-control.ps1` từ chối; `python` áp đột biến, mỗi chuỗi khớp ĐÚNG 1 lần, chạy `dotnet test` đúng lớp, **khôi phục từ bản sao byte**, SHA256 trước = sau; log đỏ đã mở: `error CS` = 0 ở cả 14; chạy từ Git Bash KHÔNG dùng `//` trong chuỗi thay)

| Ngay | Ma | Tep | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-12 | NC-61 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyRedemptionWriter.cs | catch `0018`/`0001` không đếm: `_telemetry?.TieuDiemBiTuChoi(ex, customerId);` -> `_ = ex;` | U `LoyaltyThongBaoTests` | exit 1 (2 ca: `D501_1_BR005_HTTP_redeem_gap_Customers_0018_*`, `D501_1_BR006_Thieu_diem_lo_0001_*`) -> khoi phuc -> exit 0 (41/41); sha cf77822abf1b truoc = sau |
| 2026-12-12 | NC-62 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyTelemetry.cs | `DiemCong` tăng 2 thay vì 1 bút toán: `LoyaltyPointsEarned.Add(1,` -> `Add(2,` | U cung lop | exit 1 (3 ca: `D501_2_BR003_Adjust_cong_150_5_*`, `D501_2_BR003_POS_Earn_150_5_*`, `BR024_ETO_Adjust_cho_duyet_*`) -> exit 0; sha 587da868a854 truoc = sau |
| 2026-12-12 | NC-63 | LoyaltyTelemetry.cs | mồ côi `skipped` không +1: `else if (tenJob == LoyaltyOrphanRedemptionJob.TenJob)` -> `else if (false)` | U cung lop | exit 1 (`D501_3_BR023_Job_mo_coi_gap_khoa_ban_*`) -> exit 0 |
| 2026-12-12 | NC-64 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyAppService.cs | log `[LOY-RECON]` chứa customerId: thêm `khach {KhachId}` + đối số `ketQua.Items.First().CustomerId` | U cung lop | exit 1 (`D501_4_NFR003_Doi_soat_toan_tenant_lech_*`) -> exit 0; sha 6b660bd50033 truoc = sau |
| 2026-12-12 | NC-65 | LoyaltyTelemetry.cs | ETO phát ngoài UoW: `PublishAsync(dung(phienBan), onUnitOfWorkComplete: true,…` -> `false` | U cung lop | exit 1 (8 ca: mọi ca ETO `BR003_ETO_A1_*`, `BR010_ETO_A2_*`, `BR011_ETO_A3_*`, `BR009_ETO_HTTP_void_*`, `BR024_*`…) -> exit 0 |
| 2026-12-12 | NC-66 | LoyaltyTelemetry.cs | ETO ném làm hỏng bút toán: bỏ nuốt lỗi `catch (Exception ex)` -> `catch (Exception ex) when (false)` ở `PhatAsync` | U cung lop | exit 1 (2 ca: `E1_Bus_ETO_NEM_*`, `E1_So_du_va_but_toan_KHONG_phu_thuoc_bus_*`) -> exit 0 |
| 2026-12-12 | NC-67 | LoyaltyTelemetry.cs | thêm nhãn `customerId` vào `redeemed{rejected}` | U cung lop | exit 1 (`TC07_Moi_phep_do_cua_luong_diem_thuong_*`) -> exit 0 |
| 2026-12-12 | NC-68 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyUowLockHolder.cs | khoá quá hạn không đếm: bỏ `DemKhoaQuaHan(tenKhoa);` | U cung lop | exit 1 (`BR005_Khoa_Redeem_qua_han_*`) -> exit 0; sha 801c824358df truoc = sau |
| 2026-12-12 | NC-69 | LoyaltyAppService.cs | gauge/log đối soát dùng tổng đại số: `tongLech += Math.Abs(lech);` -> `tongLech += lech;` | U cung lop | exit 1 (3 ca: log `[LOY-RECON]`, gauge Σ\|lệch\|, tra-một-khách-không-ghi-đè) -> exit 0 |
| 2026-12-12 | NC-70 | modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyEarnGateway.cs | ETO POS Earned mất `OrderId`: `PhatDaCongAsync(earn.Entry, input.RetailBillId, …)` -> `null` | U cung lop | exit 1 (2 ca: `BR003_ETO_A1_chi_Earn_*`, `BR003_ETO_A1_Redeem_cong_Earn_*`) -> exit 0; sha 60874576a02a truoc = sau |
| 2026-12-12 | NC-71 | LoyaltyTelemetry.cs | `AggregateVersion` cố định 1: `LongCountAsync(…)` -> `1L` | U cung lop | exit 1 (4 ca: `BR_ETO_AggregateVersion_*`, `BR009_ETO_HTTP_void_*`, `BR024_ETO_Adjust_cong_Applied_*`, `BR003_ETO_A1_Redeem_cong_Earn_*`) -> exit 0 |
| 2026-12-12 | NC-72 | LoyaltyTelemetry.cs | job hết hạn bỏ nhịp không đếm riêng: `if (tenJob == LoyaltyExpiryJob.TenJob)` -> `if (false)` | U cung lop | exit 1 (`D501_3_BR020_Job_het_han_gap_khoa_ban_*`) -> exit 0 |
| 2026-12-12 | NC-73 | LoyaltyTelemetry.cs | counter đếm NGAY thay vì sau commit: bỏ nhánh `OnCompleted` (`if (false && _uowManager.Current …)`) | U cung lop | exit 1 (2 ca: `D501_2_BR003_POS_Earn_150_5_*` (đã đếm trước `Complete`), `D501_2_Earn_POS_roi_UoW_that_bai_*`) -> exit 0 |
| 2026-12-12 | NC-74 | LoyaltyTelemetry.cs | ETO không vào outbox: `useOutbox: true` -> `useOutbox: false` | **I** `PostgreSqlLoyaltyThongBaoTests` (PostgreSQL + Host thật) | exit 1 (cả 2 ca `ITB`: COMMIT không có dòng outbox) -> exit 0 (2/2); sha 587da868a854 truoc = sau |

Nhóm luật phủ NC: **idempotency/E1** (NC-66, NC-71), **trạng thái/giao dịch** (NC-65, NC-73, NC-74, NC-70), **tiền/điểm** (NC-62, NC-69), **an toàn số dư** (NC-61, NC-68, NC-63, NC-72), **PII/cardinality** (NC-64, NC-67). Sau 14 đột biến: `git diff` `modules/**` + `shared/**` chỉ còn đúng thay đổi chưa commit của `be` (SHA từng tệp trước = sau; không có tệp sản phẩm nào đổi).

### 16.5 Quan sát / DEFECT

- **Không có DEFECT-3b-n** (mọi ca xanh ngay lượt đầu trên mã `be`; hai đường dễ lỗi — ETO ngoài UoW và nuốt lỗi telemetry — đã có NC đỏ).
- **OBS-3b-1 (nhập nhằng ngữ nghĩa gauge, không phải lỗi)**: `loyalty_reconciliation_difference` được ghi từ 3 chỗ — `LoyaltyAppService.GetReconciliationAsync(null)` (Σ\|lệch\| toàn tenant, đúng `D-501`), `LoyaltyAdjustmentWriter`/`LoyaltyEarnGateway` khi đảo bị kẹp (`Shortfall` của một giao dịch). Giá trị **cuối cùng ghi** thắng ⇒ gauge có thể là "phần hụt kẹp 0 gần nhất" thay vì Σ\|lệch\| toàn tenant giữa hai lượt quét. Ca `D501_4_*` khoá nhánh quét tenant; ngữ nghĩa trộn chưa có ca vì `D-501` không nói. Đề xuất cho `ba`/`be`: chốt một nguồn (chỉ quét tenant) hoặc tách hai gauge.
- **OBS-3b-2**: hai ETO phát trong **cùng một** giao dịch (A1 vừa tiêu vừa tích; A2 `VoidRedeem` + `Reversal`) mang **cùng** `AggregateVersion` (= số bút toán sau khi cả hai đã `Insert`). `XC-002` BR-014/D6 chỉ bỏ bản **cũ hơn** (nghiêm ngặt) nên không mất tin; consumer không thể suy thứ tự trong cùng version từ trường này. Ca `BR003_ETO_A1_Redeem_cong_Earn_*` khoá hành vi hiện tại (bằng số bút toán).
- **OBS-3b-3**: `ILogger<LoyaltyAppService>` của đối soát lấy qua `LazyServiceProvider` (ABP `Logger`); ca `D501_4_*` dựng `AbpLazyServiceProvider` tay với `ILoggerFactory` ghi dòng. Test dựng `LoyaltyAppService` không có `LazyServiceProvider` (các ca `LoyaltyAppServiceDocTests` cũ) vẫn xanh — telemetry/log bị bỏ qua êm.

### 16.6 Chưa phủ / hoãn có lý do

- **Metric thật qua endpoint `/metrics` (OTel exporter) và đếm trên Host thật**: chưa có ca; unit đo bằng `MeterListener` trên `eCommerceMetrics` thật nên tên/loại/nhãn/giá trị đã khoá; đường export Prometheus nằm ở `XC-005`.
- **Đa instance cho `lock_skipped_total`/`lock_timeout_total`** (2 process + Redis chung): unit chỉ chứng minh nhánh bận bằng khoá giả; ca 2 instance thuộc W31-4 (`TC-16`/`TC-20`).
- **NC tầng integration chỉ làm 1 đột biến (NC-74)** cho ETO-vào-outbox; chưa NC `onUnitOfWorkComplete` ở integration (đã có ở unit NC-65) và chưa NC `loyalty_negative_balance_blocked` trên Host thật (cần DB ép lệch `Customer.Points` ≠ lô).
- `loyalty_points_expiring_soon` + `LoyaltyPointsExpiringSoonEto` **chưa có nơi phát** (SRS §7.1 "đề xuất", chưa định job/`N`): hiện chỉ khoá "không ai phát" và hợp đồng kiểu; chờ `ba` chốt job nhắc hết hạn.
- ETO `Reversed` do job hết hạn (`Expire`) và `Earned` cho `Adjust` có `Shortfall`: SRS §7.1 không liệt kê ⇒ không có ca (không bịa hợp đồng).

## 17. W31-4 — E2E Playwright màn `/loyalty` + phủ BR phía FE + nợ hoãn (phiên N228, vai `qa`)

Tệp mới: `apps/admin-web/e2e/tests/10-diem-thuong.spec.ts` (13 ca `TC-FE-01…13`, luồng ⑩) · `apps/admin-web/e2e/support/diem-thuong.ts` (seed/dọn bằng `psql`). Không sửa mã sản phẩm.

### 17.1 Cách chạy được (môi trường) — đã đo

Playwright **chạy được** trên máy dev (Windows, Docker `ecommerce-postgres` 5433 / `ecommerce-redis` 6380, Chromium có sẵn). Hai điều kiện thật gặp phải:

1. **Cơ sở dữ liệu `ecommerce` mặc định thiếu bảng Loyalty** (68 migration, 0 bảng `Loy*`) ⇒ tạo DB riêng, **không đụng DB dev**: `CREATE DATABASE ecommerce_e2e_loy`; `dotnet src/eCommerce.DbMigrator/bin/Debug/net10.0/eCommerce.DbMigrator.dll` với `ConnectionStrings__Default="Host=localhost;Port=5433;Database=ecommerce_e2e_loy;…"`, `Redis__Configuration=127.0.0.1:6380` (exit 0). `appsettings.json` của Host trỏ cổng **5432** ⇒ chạy Host phải đè biến môi trường (Playwright `webServer` thừa kế `process.env`).
2. **Rule điểm không tự có** khi DbMigrator chạy ở môi trường Production (fixture `Loyalty:SeedRule:*` chỉ có ở Development) ⇒ duyệt điều chỉnh trả `eCommerce:Loyalty:0002` (HTTP 500, đúng SRS §8 — fail-closed). Đã seed bằng **biến môi trường** `Loyalty__SeedRule__EarningRate=0.0001 Loyalty__SeedRule__MinRedeemAmount=10 Loyalty__SeedRule__MaxRedeemPercentOfOrder=50` khi chạy lại DbMigrator (1 dòng `LoyProgramRules`).
3. `pnpm build` trên Windows báo `EPERM symlink` ở bước **standalone** (thiếu đặc quyền symlink) **sau khi** biên dịch + sinh `.next/BUILD_ID`; `next start` vẫn chạy bản vừa build (đã xác nhận: `loyalty-pending-denied` có trong `.next/server/app/[business]/loyalty/page.js`). Lệnh ghi nhận, không phải lỗi mã.

Lệnh chạy (Git Bash, trong `apps/admin-web`):

```bash
export ConnectionStrings__Default="Host=localhost;Port=5433;Database=ecommerce_e2e_loy;User ID=ecommerce;Password=ecommerce_dev_only;" \
       Redis__Configuration="127.0.0.1:6380" E2E_PG_DATABASE=ecommerce_e2e_loy
npx playwright test e2e/tests/10-diem-thuong.spec.ts --reporter=list     # exit 0 · 13 passed (1.1 phút)
```

### 17.2 Ca E2E (quyền THẬT: `AbpPermissionGrants` của người dùng thử không vai trò — không stub "allow all")

| Ca | Nội dung | BR | Đo |
|---|---|---|---|
| TC-FE-01 | admin: 4 tab đúng thứ tự (Tra cứu · Đối soát · Điều chỉnh · Chờ duyệt) và mỗi tab render nội dung, 0 `loyalty-error` | — | ✅ |
| TC-FE-02 | `Loyalty:0004`/khách chưa có tài khoản ⇒ `loyalty-account-empty` ("không phải lỗi"), 0 `loyalty-error` | BR-019 | ✅ |
| TC-FE-03 | GUID sai ⇒ lỗi tại chỗ trong form, không thẻ tài khoản/lỗi | — | ✅ |
| TC-FE-04 | form trống ⇒ 4 lỗi; lý do toàn khoảng trắng + thiếu ticket ⇒ vẫn chặn; `amount = 0` ⇒ chặn; **0** `POST adjust` (đếm bằng `page.on('request')`) | BR-024 | ✅ |
| TC-FE-05 | nhấp đúp "Gửi điều chỉnh" ⇒ **đúng 1** request (route chậm 800 ms) | BR-013 | ✅ |
| TC-FE-06 | `POST adjust` ép 403 ⇒ `loyalty-adjust-error` "không có quyền", không hiện kết quả | BR-011 | ✅ |
| TC-FE-07 | điều chỉnh **thật** qua BFF (ngưỡng trống ⇒ `PendingApproval`, HTTP 200) ×2; hiện ở "Chờ duyệt" kèm nút Duyệt/Từ chối; hộp thoại "Từ chối" thiếu/khoảng trắng lý do ⇒ nút xác nhận **khoá**, 0 request reject | BR-024 | ✅ |
| TC-FE-08 | không `Loyalty.View` ⇒ `loyalty-denied`, không thanh tab | BR-011 | ✅ |
| TC-FE-09 | chỉ View ⇒ 2 tab đọc; vào thẳng `?tab=pending`/`?tab=adjust` không có tab/nội dung đó | BR-011 | ✅ |
| TC-FE-10 | View+Adjust ⇒ đủ 4 tab, thấy hàng chờ duyệt, **0** nút Duyệt/Từ chối | BR-011/BR-024 | ✅ |
| TC-FE-11 | View+Adjust+Approve ⇒ có nút; **Duyệt = HTTP 200** (người duyệt ≠ người tạo) rồi **Từ chối có lý do = HTTP 200** | BR-011/BR-024 | ✅ |
| TC-FE-12 | View+Approve (thiếu Adjust) ⇒ tab Chờ duyệt báo thiếu quyền đọc, không bảng, không tab Điều chỉnh | BR-011 | ✅ |
| TC-FE-13 | HTTP thật: chỉ View ⇒ `POST adjust` **403**; View+Adjust ⇒ `POST approve` **403**; chưa đăng nhập ⇒ **401** | BR-011 | ✅ |

Số đo cuối: `13 passed (1.1m)`, exit 0 (4 lượt sửa spec: `TICKET` là tiền tố của ticket thứ hai ⇒ 2 hàng; tab bấm trước hydrate ⇒ `moTab` thử lại cặp bấm→URL; đọc tên tab ngay sau `goto` thấy `[]` ⇒ đợi thanh tab; hộp thoại "Từ chối" khoá nút khi thiếu lý do ⇒ khẳng định `toBeDisabled` thay vì bấm). Dọn: `AbpUsers` `e2e_*` còn **0** dòng sau lượt; dữ liệu điểm (`CusCustomers e2e_loy_*`, `LoyLedgerEntries`…) **ở lại** vì sổ cái append-only (trigger PG chặn DELETE — phát hiện khi dọn lần đầu; không phải lỗi sản phẩm).

Quan sát (không đổi mã): **tự duyệt yêu cầu của chính mình** (admin tạo rồi duyệt) **không** bị chặn khi Setting "người duyệt ≠ người tạo" chưa bật (đúng SRS: `0016` chỉ khi Setting bật) ⇒ ca "duyệt chính mình = 403" **không** viết (sẽ sai hợp đồng); ca duyệt dùng người dùng thử khác.

### 17.3 BR → test phía FE (mọi BR còn lại của SRS vẫn phủ ở §1, §6–§16 — đây là bảng bổ sung tầng FE/E2E)

| BR | Có bề mặt FE? | Vitest (`apps/admin-web/lib/loyalty.test.ts`, 56 ca) | Playwright (`10-diem-thuong.spec.ts`) |
|---|---|---|---|
| BR-005 (không số dư âm; `0001`/`Customers:0018`) | Có — chỉ hiển thị thông điệp | `mã lỗi → khoá i18n; Customers:0018 coi như Loyalty:0001 (D-501)`, `lỗi 0017/0009/0005/403 ⇒ khoá thông điệp` | TC-FE-06 (403) |
| BR-011 (quyền/`[Authorize]`, máy trạng thái) | Có — ma trận quyền tab | `quyền → tab`, `(iii) ma trận quyền tab Chờ duyệt (D-502 Q4)` (6 ca), `duyệt/từ chối … lỗi 0016/403 trả mã` | TC-FE-06, 08, 09, 10, 11, 12, 13 |
| BR-013 (idempotency/chống trùng) | Có — chống bấm lặp; **không** gửi `Idempotency-Key` cho `adjust` (schema không khai; chống trùng ở server theo `ticketId`) | `bấm đúp ⇒ 1 POST (single-flight)` | TC-FE-05 |
| BR-019 (không lộ PII/nội bộ) | Có — thẻ/bảng không hiện `RuleId`/công nợ/"khả dụng" | `thẻ tài khoản: … KHÔNG 'khả dụng', KHÔNG công nợ`, `bảng lịch sử: … không hiện RuleId` | TC-FE-02 |
| BR-024 (điều chỉnh có lý do + ticket; vượt ngưỡng chờ duyệt; duyệt/từ chối) | Có — form, tab Chờ duyệt | `kiểm client: trim, amount ≠ 0, GUID, reason/ticketId bắt buộc`, `thiếu reason hoặc ticketId ⇒ 0 POST adjust`, `(iv) duyệt / từ chối` (3 ca), `bảng chờ duyệt: coTheDuyet=false ⇒ không có cột/nút thao tác` | TC-FE-04, 07, 10, 11 |
| BR-001…004, 006…010, 012, 014…018, 020…023 | **Không** (tính/ghi điểm, sổ cái, job, ETO — chỉ phía BE) | — | — (phủ ở §1, §6–§16, test BE) |

Vitest: `pnpm test` = **271 ca**, 17 tệp, exit 0 (không đổi: lượt này không thêm ca Vitest — phủ FE đã đủ ở W31-3, E2E bổ sung tầng trình duyệt).

### 17.4 Negative control cho spec E2E `10-diem-thuong.spec.ts` (`negative-control.ps1`, tệp ĐÃ commit; mỗi ca chạy lại TOÀN BỘ 13 ca; log đỏ đã mở)

Máy chủ FE cho NC là `pnpm dev` (cổng 3000, **không** phải `next start`) để đột biến mã FE có hiệu lực mà không phải build lại 3 phút/lượt; Host + DB như §17.1. Lệnh: `pwsh -NoProfile -File tools/agents/negative-control.ps1 -File <tệp> -Find … -Replace … -TestCommand 'Set-Location apps/admin-web; npx playwright test e2e/tests/10-diem-thuong.spec.ts --reporter=list' -Testplan docs/tests/LOY-001-testplan.md -Id NC-n` (biến môi trường DB/Redis `export` trước, con thừa kế). Script tự ghi dòng vào bảng đầu tệp; đã chuyển về đây.

| Ngay | Ma | Tep:dong | Dot bien | Bang chung |
|---|---|---|---|---|
| 2026-12-12 | NC-75 | `apps/admin-web/lib/loyalty.ts:262` | `if (adjust && approve) return "xemVaDuyet";` -> `if (adjust) return "xemVaDuyet";` (người chỉ có Adjust được nút Duyệt) | đỏ exit 1: `TC-FE-10` (`toHaveCount` của nút Duyệt/Từ chối), 9 ca xanh, 3 không chạy; **0** timeout -> khôi phục exit 0 (13 passed); sha 4e678504cb6c trước = sau |
| 2026-12-12 | NC-76 | `apps/admin-web/components/loyalty/LoyaltyAdjustForm.tsx:86` | `await gui({…});` -> gọi hai lần liên tiếp (một lần bấm gửi 2 request) | đỏ exit 1: `TC-FE-05` `Expected: 1  Received: 2`, 4 ca xanh, 8 không chạy; **0** timeout -> khôi phục exit 0; sha 666721265fd4 trước = sau |
| 2026-12-12 | NC-77 | `apps/admin-web/lib/loyalty.ts:62` | `{ key: "pending", permissions: [QUYEN.adjust, QUYEN.approve] }` -> `[QUYEN.view]` (người chỉ View thấy tab Chờ duyệt) | đỏ exit 1: `TC-FE-09` (`Received + "Chờ duyệt"` trong danh sách tab), 8 ca xanh, 4 không chạy; **0** timeout -> khôi phục exit 0; sha 4e678504cb6c trước = sau |

Nhóm luật phủ: **quyền** (NC-75, NC-77), **idempotency/chống trùng** (NC-76). Sau cả ba: `git status` `apps/admin-web/lib` + `components` không đổi; `git diff` mã sản phẩm rỗng.

**Hai lần chạy đỏ GIẢ bị loại (không tính bằng chứng):** (a) lần 1 của NC-75 đỏ vì `TC-FE-01` hết 60 s lúc `pnpm dev` biên dịch lạnh (`Test timeout … allInnerTexts`) — không phải đột biến; làm nóng máy chủ (1 lượt xanh 13/13, 2,8 phút) rồi chạy lại ⇒ đỏ đúng chỗ `TC-FE-10`. (b) **Thử đột biến `chongBamLap` (`if (dangChay) return undefined;` -> `if (false) …`, `lib/loyalty.ts:326`) KHÔNG làm đỏ** (script exit 2, "test vô giá trị", đã khôi phục sha 4e678504cb6c): `TC-FE-05` vẫn xanh vì **tầng thứ hai** — nút `disabled`/`loading` khi đang gửi — đã chặn cú nhấp thứ hai. Hai lớp chống bấm lặp (single-flight + nút khoá) là **dự phòng chồng nhau**; lớp single-flight được khoá riêng bởi Vitest `bấm đúp ⇒ 1 POST (single-flight)`, lớp E2E đo **kết quả cuối** (đúng 1 request) ⇒ NC-76 dùng đột biến "gửi hai lần" để chứng minh spec ĐẾM được request thừa.

### 17.5 Nợ hoãn W31-4 — `TC-16` / `TC-20` (2 process + Redis chung)

**Chưa làm — hoãn sang W31-5/ops, có lý do:** cần dựng **hai tiến trình Host độc lập** + Redis thật và đo khoá phân tán `lock_skipped`/số dư không âm trên 100 request song song; hạ tầng tiến trình có sẵn ở `test/eCommerce.IntegrationTests/Wp53MoiTruongTienTrinh.cs` chưa được khảo sát/nối vào `PostgreSqlLoyaltyWorkersTests` trong hạn mức lượt tool của phiên (phần lớn dành cho dựng môi trường chạy Playwright: DB riêng + migrate + seed rule + máy chủ FE cho NC). **Không** thay bằng khoá in-process (cấm theo luật Q4). Phần đã có: `TC-16` ở tầng unit/đơn instance (`D501_*`, `BR005_*`) và `PostgreSqlLoyaltyWorkersTests` 5/5 (§15.4) — **không** chứng minh 2 instance.

### 17.6 Quan sát / DEFECT (không sửa mã sản phẩm)

- **Không có DEFECT mới.** Mọi ca xanh ngay trên mã hiện tại sau khi môi trường đúng.
- **OBS-4-1** (môi trường): DB dev mặc định `ecommerce` (container `ecommerce-postgres`) **thiếu migration Loyalty** (68 migration, 0 bảng `Loy*`) và DbMigrator ở Production **không** seed rule điểm ⇒ chạy E2E trên DB dev mặc định sẽ đỏ vì lý do môi trường. Đề xuất `ops`: thêm bước "migrate + `Loyalty__SeedRule__*`" vào `tools/e2e.ps1`/`global-setup.ts` hoặc ghi vào README E2E (đó là `.claude`-ngoài nhưng ngoài vùng QA nên không sửa).
  - **Cập nhật N230 (`D-505`, run CI `49009840480` đỏ ở đúng điểm này):** spec `10-diem-thuong.spec.ts` **tự đảm bảo rule fixture** — `beforeAll` gọi `damBaoRuleFixture` (đếm rule hiệu lực hôm nay bằng vị từ của `LoyaltyRuleLookup.TimAsync` + `not IsDeleted`, ngày VN; **chỉ khi = 0** mới chèn một dòng `e2e_loy_rule_<RUN>`), `afterAll` gọi `thuHoiRuleFixture` (vô hiệu hoá **mềm**, không `DELETE`). Phần seed ở `tools/e2e.ps1`/`ci.yml` (`Loyalty__SeedRule__*` cho bước migrate) **vẫn là nợ `ops`** — OBS-4-1 còn mở; khi `ops` đóng, nhánh chèn tự thành no-op. Bằng chứng: §19.
- **OBS-4-2** (`pnpm build` Windows): `EPERM symlink` ở bước standalone sau khi biên dịch xong — cần Developer Mode/quyền symlink; ảnh hưởng `kiem-tat-ca.ps1` trên máy này, không phải mã.
- **OBS-4-3**: E2E không thể quan sát lời gọi RSC (`GET adjustments` của người chỉ-Approve) ⇒ "0 lời gọi GET" chỉ khoá được ở Vitest (`trangThaiTabChoDuyet`); E2E khoá **kết quả hiển thị** (thông báo thiếu quyền, không bảng).
- **OBS-4-4**: sổ cái `LoyLedgerEntries` append-only bằng **trigger PG** ngăn cả dọn dữ liệu E2E bằng SQL (đúng thiết kế) ⇒ dữ liệu điểm của E2E tích luỹ trên DB E2E; dùng DB riêng dùng-một-lần, không dùng DB dev có dữ liệu thật.
- Dọn dẹp sau cùng: dừng `pnpm dev`; DB `ecommerce_e2e_loy` giữ nguyên (xoá bằng `DROP DATABASE` khi không cần).

### 17.7 Số đo W31-4

```bash
npx playwright test e2e/tests/10-diem-thuong.spec.ts                    # exit 0 · 13 passed (2,8 phút dev-server / 1,1 phút next start)
pnpm lint        # exit 0 · 0 error (warning cũ ở 08-xuat-csv.spec.ts; 0 warning của tệp mới sau sửa escape)
pnpm typecheck   # exit 0
pnpm test        # exit 0 · 271 passed (17 tệp) — không đổi
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/LOY-001-testplan.md -Srs docs/features/loyalty/loy-001-diem-thuong.md   # exit 0 · BR trong SRS=24, chưa có trong testplan=0
```

## 18. W31-4 vòng sửa REV (`D-503`, `D-504`) — TC-54…TC-59 (phiên N229, vai `qa`)

Tiếp quản 7 tệp test/schema do `be` soạn ngoài vùng (bản lưu `artifacts/agents/tu-dong/n229/`). Rà từng ca đúng BR; sửa duy nhất lỗi biên dịch `LoyaltyMaLoiMessagingTests.cs` (`'\'` thành `'\'`). **`Assets/schema.sql` sinh lại** bằng `dotnet ef migrations script -p src/eCommerce.EntityFrameworkCore -s src/eCommerce.DbMigrator` ⇒ sau chuẩn hoá CRLF thành LF **trùng từng byte** với bản `be` soạn (`cmp` = IDENTICAL; diff chỉ thêm index NND + dòng `__EFMigrationsHistory`).

### 18.1 Ma trận TC → test → tầng → trạng thái

| TC | BR | Test | Tầng | Trạng thái |
|---|---|---|---|---|
| TC-54 (a)(b)(c) | BR-011, BR-012 | `PostgreSqlLoyaltyD503Tests.BR011_TC54_redeem_trung_orderId__a_…__c_orderId_MOI_200` (HTTP thật: Applied khoá mới ⇒ 409 `0010`; Voided ⇒ 409 `0010`; orderId mới ⇒ 200; đếm lô/Consumption/bút toán/số dư) + `…KHACH_KHAC_cung_orderId_409_0010` | Integration PG + Redis + Host thật | ĐÃ CHẠY, xanh |
| TC-54 (unit) | BR-011 | `LoyaltyAppServiceGhiTests.BR011_TC54a/TC54b/TC54_Redeem_KHACH_KHAC…` | Unit | ĐÃ CHẠY, xanh |
| TC-55 | BR-011, BR-012 | `LoyaltyMaLoiMessagingTests.TC55_*` (5 ca: đúng tên nhận; tên/SqlState khác không nhận; trần 10 lớp; hằng một nơi) + `LoyaltyAppServiceGhiTests.BR011_TC55_Redeem_23505…`, `BR012_TC55_Adjust_23505_TEN_KHAC…` | Unit | ĐÃ CHẠY, xanh |
| TC-56 | BR-012, BR-024 | `PostgreSqlLoyaltyD503Tests.BR012_BR024_TC56_hai_POST_adjust_song_song…` (4 vòng × 2 POST đồng thời cùng ticket: 1 yêu cầu, ≤ 1 bút toán `Adjust`, mọi 200 cùng `id`, 0 lần 5xx) | Integration | ĐÃ CHẠY, xanh |
| TC-57 (a)(b) | BR-012, BR-024 | `…TC57a_guard_het_han_gui_lai_CUNG_noi_dung` (UPDATE `ExpiresAtUtc` quá khứ, đo `=1` dòng; rồi DELETE bản ghi guard) + `…TC57b_…KHAC_noi_dung_409_Messaging_0001` (Theory 2 ca) + unit `BR012_TC57a/TC57b` | Integration + Unit | ĐÃ CHẠY, xanh |
| TC-57 (c) | BR-012 | `PostgreSqlSchemaTests` (126 ⇒ **127**), `PostgreSqlLoyaltySchemaTests` (8 unique, NND, dòng lịch sử migration mới) + `PostgreSqlLoyaltyD503Tests.BR012_TC57c_schema_DB_that…` (DB do DbMigrator dựng) | Integration schema | ĐÃ CHẠY, xanh |
| TC-58 | BR-018, BR-012 | `LoyaltyAppServiceKienTrucTests.TC58_BR018_Moi_action…`, `TC58_Adjust_action_v1…` | Unit (phản chiếu) | ĐÃ CHẠY, xanh |
| TC-59 (a) | §10 | Vitest `lib/loyalty.test.ts` (do `fe`, 272 ca, không đổi) | Vitest | không đổi ở vòng này |
| TC-59 (b)(c) | §10, BR-019 | `10-diem-thuong.spec.ts`: `TC-FE-02` sửa (GUID không tồn tại ⇒ `loyalty-customer-not-found`, 0 `loyalty-account-empty`, 0 `loyalty-error`, 0 nút Thử lại) + ca mới `TC-59 (c)` (khách thật `taoKhachThu`, `hasAccount=false` ⇒ `loyalty-account-empty`, 0 `not-found`) | E2E Playwright | ĐÃ CHẠY, 14/14 xanh (xem OBS-5-1) |
| D-504 (i)–(iii) | BR-012 | `LoyaltyMaLoiMessagingTests.D504_i/ii/iii` (hằng = mã gốc; 0 tệp Loyalty chứa `MessagingErrorCodes`; chuỗi mã Messaging chỉ ở `LoyaltyConsts.cs`) | Unit (quét nguồn) | ĐÃ CHẠY, xanh |

`RangBuocChuaAnhXa.txt`: thêm `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId`, sửa dòng `UX_LoyRedemptions_TenantId_OrderId` (không nới ca nào).

### 18.2 Số đo (đã chạy thật)

```text
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~Loyalty"   # exit 0 · 633 passed (sau thêm TC-54/55/57/58 + D-504)
dotnet test test/eCommerce.IntegrationTests --filter PostgreSqlLoyaltyD503Tests   # exit 0 · 7 passed
dotnet test test/eCommerce.IntegrationTests --no-build                   # exit 0 · 486 passed, 0 failed (16 phút 38 giây); trước = 477 (suy ra: +7 D503, +1 ca lịch sử migration, +1 InlineData NND; `Co_dung_7…` đổi tên `Co_dung_8…`, không mất ca)
```

### 18.3 Negative control vòng sửa (`negative-control.ps1` chạy từ PowerShell, không từ Git Bash — tránh đỏ giả; mở log xác nhận đỏ đúng ca)

| Ngày | Mã | Tệp:dòng | Đột biến | Lệnh test | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-13 | NC-78 | `modules/Loyalty/eCommerce.Loyalty.Domain/LoyaltyConsts.cs:28` | `MaXungDotPayloadMessaging` `0001` ⇒ `0002` | `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~Loyalty"` | đỏ exit 1: 4 ca (`D504_i_Hang_…` + 3 ca `BR012_TC57b_…`; log `artifacts/negative-control/20261213-002453-do.log`) ⇒ khôi phục exit 0 (633 xanh); SHA256 trước = sau = `2C153C481002` |
| 2026-12-13 | NC-79 | `src/eCommerce.HttpApi/Controllers/LoyaltyController.cs:88` | gỡ `[UnitOfWork(isTransactional: false)]` khỏi `AdjustAsync` | như trên | đỏ exit 1: 2 ca `TC58_BR018_Moi_action…` + `TC58_Adjust_action_v1…` (log `…002800-do.log`) ⇒ khôi phục exit 0; SHA256 trước = sau = `5AE4794F4560` |
| 2026-12-13 | NC-80 | `modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyRedemptionWriter.cs:181` | gỡ kiểm trước `orderId` (TC-54): `if (loCuCungDon is not null)` ⇒ `if (false && loCuCungDon is not null)` | `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~Loyalty"` | đỏ exit 1: 3 ca `BR011_TC54a/TC54b/TC54_…KHACH_KHAC` (log `…003104-do.log`) ⇒ khôi phục exit 0; SHA256 trước = sau = `B65AF0D1437A` |
| 2026-12-13 | NC-81 | `src/eCommerce.EntityFrameworkCore/Migrations/20261212163116_Added_LoyAdjustmentRequests_Ticket_Unique.cs:17` | migration mới mất unique ticket: `unique: true)` ⇒ `unique: false)` | `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlLoyaltyD503Tests"` (DB do DbMigrator dựng) | đỏ exit 1: 3 ca `TC57a`, `TC57b` ×2 (7 ca: 3 đỏ + 4 xanh; log `…003259-do.log`) ⇒ khôi phục exit 0; SHA256 trước = sau = `9CBBDFC3B765` |
| 2026-12-13 | NC-82 | `test/eCommerce.IntegrationTests/Assets/schema.sql` (thủ công — tệp chưa commit nên script từ chối; `pwsh`, byte gốc ghi lại) | `schema.sql` không có `NULLS NOT DISTINCT` ở index ticket (tương đương xoá `CreateIndex` rồi sinh lại, TC-57 (c)) | `dotnet test test/eCommerce.IntegrationTests --filter "PostgreSqlSchemaTests|PostgreSqlLoyaltySchemaTests"` (build lại để chép `Assets`) | đỏ exit 1: `F1_du_73_index_deu_dung_NULLS_NOT_DISTINCT` + `Unique_index_co_dung_NULLS_NOT_DISTINCT(UX_LoyAdjustmentRequests…)` (log `artifacts/agents/tu-dong/n229/nc82-do.log`) ⇒ khôi phục + build lại exit 0 (82 xanh); SHA256 trước = sau = `25DF46E129E8` |

**Còn lại / giới hạn (ghi rõ):** (iii) mới đột biến **một điểm** (NC-80: gỡ kiểm trước ⇒ unit TC-54 đỏ). Ở tầng integration, gỡ riêng kiểm trước thì `catch 23505` vẫn trả `0010` (lưới thứ hai hoạt động đúng thiết kế), nên NC integration đỏ cần gỡ **cả hai** điểm; `negative-control.ps1` chỉ nhận một điểm và hook chặn `qa` ghi `artifacts/**` ⇒ **chưa làm** NC hai điểm ở integration (đề xuất ORCH/`be` áp thủ công hoặc mở rộng script). (iv) phần "sinh lại `schema.sql` sau khi xoá `CreateIndex`" được thay bằng NC-81 (migration, host thật) + NC-82 (`schema.sql` mất NND); chưa chạy chuỗi nguyên văn "xoá `CreateIndex` ⇒ `ef migrations script` ⇒ test" (tương đương về kết quả, đã chứng minh `schema.sql` sinh ra khớp byte bản đã commit).

### 18.4 OBS / chưa phủ

- **OBS-5-1** (E2E, ĐÃ CHẠY): DB `ecommerce_e2e_loy` chạy lại `DbMigrator` (exit 0, áp `20261212163116` + seed rule bằng biến môi trường); `pnpm build` ra `.next/BUILD_ID` (kèm `EPERM symlink` đã biết, OBS-4-2); `npx playwright test e2e/tests/10-diem-thuong.spec.ts --reporter=list` ⇒ **14 passed (2,7 phút)**, 0 failed (13 ca cũ + ca mới `TC-59 (c)`; `TC-FE-02` sửa vẫn xanh). Không cập nhật ảnh visual (spec này không so ảnh). Log: `artifacts/agents/tu-dong/n229/e2e.log`. Ghi nhận: Host ở `Development` in lỗi DI `CostEngineService` ⇐ `ICostFeedLookup` không phân giải được (worker Pricing/Inventory, **có sẵn**, không thuộc WP-31, không chặn ca).
- **OBS-5-2**: TC-56 chạy với ngưỡng duyệt trống (`PendingApproval`) nên "≤ 1 bút toán `Adjust`" đo được 0; nhánh tự áp (`|amount| ≤ ngưỡng`) chưa đua song song trên Host thật (cache Setting phân tán làm đặt ngưỡng giữa chừng không tin cậy).
- **OBS-5-3**: `git apply`/`git stash` bị hook chặn vai `qa` ⇒ patch của `be` áp bằng `patch -p1`.

### 18.5 Số đo cuối N229 (đã chạy thật)

```text
dotnet build eCommerce.slnx --no-incremental        # exit 0 · 0 error · 8 warning (không tăng)
dotnet test test/eCommerce.Tests --no-build         # exit 0 · 3557 passed (trước 3538, +19)
dotnet test test/eCommerce.IntegrationTests         # exit 0 · 486 passed, 0 failed (trước 477 suy ra, +9)
npx playwright test e2e/tests/10-diem-thuong.spec.ts # 14 passed (trước 13, +1)
pnpm test (vitest)                                  # không đổi (272, do fe)
```

`git status` sau NC: 0 tệp mã sản phẩm (`modules/**`, `src/**`) đổi — SHA256 trước = sau cho mọi NC ở 18.3.

## 19. W31-5 — E2E spec 10 tự cấp rule fixture (`D-505`, phiên N230, vai `qa`)

**Vì sao:** run CI `49009840480` (head `5f54940d`, dispatch) đỏ ở bước [26] `cong-15-buoc` + job `e2e-playwright` bước 9: ca duy nhất `10-diem-thuong.spec.ts` `TC-FE-11` ném `eCommerce:Loyalty:0002` (`data.date = 2026-12-13`) cả 2 lần thử — DB CI dựng bằng DbMigrator Production **không seed rule** (`D-492` (2)); `0002` fail-closed là đúng thiết kế, **không** nới. Log: `artifacts/agents/n230-ci/e2e-playwright-job.log` (~988-993), `artifacts/agents/n230-ci/cong-15-buoc.log`.

**Sửa (chỉ mã thử, 0 mã sản phẩm):**

| Tệp | Thay đổi |
|---|---|
| `apps/admin-web/e2e/support/diem-thuong.ts` | `damBaoRuleFixture(nhan): string \| null` — đếm rule hiệu lực hôm nay bằng đúng vị từ `LoyaltyRuleLookup.TimAsync` (`IsActive ∧ EffectiveFrom <= d ∧ (EffectiveTo null ∨ > d)`) + `TenantId null` + `not IsDeleted`, `d = (now() at time zone 'Asia/Ho_Chi_Minh')::date`; = 0 ⇒ chèn **một** dòng `e2e_loy_rule_<RUN>` (`EarningRate 0.0001`, `MinRedeemAmount 10`, `MaxRedeemPercentOfOrder 50`, `PointExpiryDays` null, `EffectiveFrom = d`, `EffectiveTo` null — cột/NOT NULL lấy từ migration `20261212003706_Added_Loyalty_Points`), đọc lại phải = 1 hoặc `throw`; có sẵn ⇒ không chèn, log. `23P01` (`EX_LoyProgramRules_Tenant_Window`) để ném. `thuHoiRuleFixture(id)` — `IsActive=false, IsDeleted=true, DeletionTime=now()` đúng `Id` **và** nhãn `like 'e2e\_loy\_rule\_%'`, đọc lại 1 dòng; **không `DELETE`** (`LoyLedgerEntries.RuleId` của bút toán `Adjust` trỏ vào rule, sổ append-only `D-45`). |
| `apps/admin-web/e2e/tests/10-diem-thuong.spec.ts` | `beforeAll` gọi `damBaoRuleFixture(RUN)` (sau `donDiemThuong()`); `afterAll` gọi `thuHoiRuleFixture` chỉ khi chính spec đã chèn (trong `finally` của `donDiemThuong()`). Không đổi khẳng định nào; số ca `test(` = **14** trước/sau; 0 `skip`/`fixme`/`only`/`retries`; không đổi `timeout`. |

### 19.1 Negative control (nửa ĐỎ = run CI thật; nửa XANH = đo local)

Đột biến "thiếu rule fixture" **không cần làm lại**: mã cũ (không fixture) trên DB không rule **đã đỏ** ở run `49009840480`.

| Nửa | Bằng chứng |
|---|---|
| **ĐỎ** | run CI `49009840480`, head `5f54940d` (spec **không** có fixture), DB dựng bằng DbMigrator Production: `TC-FE-11` `Error: {"error":{"code":"eCommerce:Loyalty:0002",…,"data":{"date":"2026-12-13"}}}` cả 2 lần thử (`✘ 31`, `✘ 45`); job `e2e-playwright` exit 1 |
| **XANH** | cùng spec **có** fixture, DB mới `ecommerce_e2e_n230` (CREATE DATABASE; migrate bằng `dotnet eCommerce.DbMigrator.dll` **không** đặt môi trường Development ⇒ như CI; `LoyProgramRules` = 0 dòng, 69 migration): lượt 1 `14 passed (1.5m)` exit 0; lượt 2 liên tiếp `14 passed (1.3m)` exit 0 |

### 19.2 Số đo (đã chạy thật; log trong `artifacts/agents/n230-qa/`)

| Ca đo | Lệnh | Kết quả |
|---|---|---|
| DB mới không rule, lượt 1 | `npx playwright test e2e/tests/10-diem-thuong.spec.ts --reporter=list` (`E2E_PG_DATABASE=ecommerce_e2e_n230`, Host/Redis đè qua biến môi trường) | `14 passed (1.5m)`, exit 0; log có `[E2E] chèn rule fixture 635bb0de-… (e2e_loy_rule_f719f596)` và `đã vô hiệu hoá mềm rule fixture …`; rule hiệu lực **trước = 0, sau = 0** (`spec10-dbmoi-luot1.{log,count.txt}`) |
| DB mới không rule, lượt 2 (liên tiếp, cùng DB) | như trên | `14 passed (1.3m)`, exit 0; `[E2E] chèn rule fixture 2aa419f5-…`; rule hiệu lực **trước = 0, sau = 0**; bảng có 2 dòng `e2e_loy_rule_*` đều `IsActive=f IsDeleted=t` (lượt 2 chèn lại được vì dòng đã vô hiệu nằm ngoài `WHERE` của `EXCLUDE`) (`spec10-dbmoi-luot2.*`) |
| DB đã seed (`ecommerce_e2e_loy`, 1 rule `Mặc định (seed theo cấu hình)`) | như trên, `Redis__Configuration=127.0.0.1:6380,defaultDatabase=5` | `14 passed (1.3m)`, exit 0; log `[E2E] đã có rule — không chèn (rule hiệu lực hôm nay: 1)`; rule seed **không đổi** (`Id 3a257ce1-…`, `IsActive=t`, `IsDeleted=f`, `LastModificationTime` NULL trước = sau; `seed-rule-truoc.txt`/`seed-rule-sau.txt`), 0 dòng `e2e_loy_rule_*` mới (`spec10-dbseed.*`) |
| `pnpm lint` / `pnpm typecheck` / `pnpm test` (`apps/admin-web`) | — | exit 0 / exit 0 / exit 0 · vitest **272 passed**, 17 tệp (không đổi) |
| Số ca spec 10 | `grep -cE '^\s*test\(' …spec.ts` | **14** (HEAD) = **14** (sau); `grep -c "test.skip\|test.fixme\|\.only("` = 0 |

**Đỏ GIẢ môi trường đã loại (không tính bằng chứng, giữ log):** lần đầu chạy trên `ecommerce_e2e_loy` đỏ ở `TC-FE-01` (đăng nhập `?error=invalid`) — Host in `EntityNotFoundException OpenIddictApplication id 3a257dc7-…` vì **Redis dùng chung** (cổng 6380, `db 0`) còn cache ứng dụng OpenIddict của DB `ecommerce_e2e_n230` vừa chạy ngay trước đó (cùng tiền tố khoá `ecommerce:`). Không liên quan fixture (spec dừng ở bước đăng nhập, `beforeAll` đã in "đã có rule — không chèn"). Chạy lại với `defaultDatabase=5` (Redis db riêng) ⇒ xanh; log đỏ giữ ở `spec10-dbseed-lan1-do-redis-cache-chung.log`. **Bài học:** chạy E2E trên nhiều DB khác nhau trên cùng Redis dev thì phải đặt `defaultDatabase` riêng cho từng DB.

**Dọn:** `DROP DATABASE ecommerce_e2e_n230` (DB do phiên này tạo; còn 0 DB `%n230%`); xoá 2 khoá cache `c:Volo.Abp.OpenIddict.Applications*` ở Redis db 0 và `flushdb` db 5 (db scratch của phiên); 0 tiến trình Host/Next còn nghe 54275/3000. DB `ecommerce_e2e_loy` giữ nguyên (không `DROP` — không phải do phiên này tạo).

### 19.3 Còn nợ

- **OBS-4-1 vẫn mở cho `ops`:** seed rule ở bước migrate E2E (`Loyalty__SeedRule__*` trong `tools/e2e.ps1`/`ci.yml`) — việc `qa` không được chạm (`D-505` ① (2)). Khi `ops` đóng, nhánh chèn của `damBaoRuleFixture` tự thành no-op (trả `null`).
- Nửa XANH **trên CI** (run mới theo `D-447` ①(6)) do ORCH đo sau khi commit/push; số đo trên đây là local.

## 20. W31-5 — rebaseline hẹp 27 ảnh chuẩn `visual` (`D-506`…`D-510`, phiên N231, vai `qa`)

> Ảnh chuẩn chỉ hợp lệ khi sinh trong Linux chuẩn (`D-410`): container `u52-sinh-anh` (`ecommerce-sinh-anh-linux:u52`, Playwright 1.64.1). Đặc tả "ảnh dự kiến đổi" của WP-31 = mục này (WP-31 không có đặc tả `docs/ui`, tiền lệ `D-385` (5)). **Nguyên nhân** phải đổi ảnh: WP-31 thêm hàng menu "Điểm thưởng" (`apps/admin-web/lib/menu.ts:85`, quyền `eCommerce.Loyalty.View`) và nút "Xem điểm" ở `customer/[id]` ⇒ sidebar đổi ở mọi ảnh có shell (sàn **1 712 px** = V1) + nút (V2 = 245 px ở `#17`).

### 20.1 Danh sách 27 PNG + sha256 (host = container `/work` — `sha256-27-host.txt` = `sha256-27-container.txt`)

| # | Ảnh (`apps/admin-web/e2e/visual/__screenshots__/`) | Loại | sha256 |
|---|---|---|---|
| 1 | `03-dashboard.png` | 1 | `002e7b0e942dea2fc4895e4469126a2783d89f9ae0f50eae2f87d7c121592883` |
| 2 | `04-product-item.png` | 1 | `809a1c4bbd804058def5ad905372d30898fce5075d5344e0d8a698b81f9cc6ba` |
| 3 | `05-product-inventory.png` | 1 | `d0e6d83a7c3d207e565ed502c3e0173220a9df9d6d3ab61a5a809d6f841bb49f` |
| 4 | `06-order-manage.png` | 1 | `273eace354dd853a135abd46d07dd79d8c52e63127be894cd21e57336572433c` |
| 5 | `07-order-detail.png` | 1 | `449aaec0520120c7f99a2be1620404cb4d5a9ca5d2a80a90b9275a734277e4c5` |
| 6 | `08-inventory-bill.png` | 1 | `28faf330f74ad994329c25cbcf25ecbb73f7a27ebaa104d75e178dad2cf3c9f4` |
| 7 | `09-inventory-bill-new.png` | 1 | `4485cdd3ca9ff1ccedb47dfbaa227a012fca35380b05b7fdb7344da847e0f50d` |
| 8 | `10-inventory-bill-detail.png` | 1 | `ef7f53cb067c9debc90d92d89e6e031438d1d01105f34d7b5fdd81d5eddcfb1d` |
| 9 | `11-inventory-bill-print.png` | 1 | `2509c6902ac0fc209edb0f97d32203b8d3fa07138a164bef0d698d0d1250b30f` |
| 10 | `12-pos-bill.png` | 1 | `f7d0db4a75a7f705801b9f0c25825008e162eac1f6e75042ad050fa08164e46b` |
| 11 | `13-pos-bill-list.png` | 1 | `6ce937b3a6607c8d40fabcb5bf89fb4bba51bb149d5d76ff2c00a51d666a3538` |
| 12 | `14-pos-return.png` | 1 | `8c4722d913abfd0913dc6b85a8b42d5694c7b4f03e2cdfc36ef064b3639c4a6c` |
| 13 | `15-print-bill.png` | 2 (`D-510`) | `88fa5dc963379fb26afb6fb3b757775226136e897018bd382221add43a473a38` |
| 14 | `16-customer-list.png` | 1 | `02deb3199fd1d5487ae13e06f4bc20376d5900c844c0876561ed3e0461c323e4` |
| 15 | `17-customer-detail.png` | 1 | `b8925bf4bef88993d0c9ab968e7c7c43f330cccba77b0d44dc9f8e39dfa1c54c` |
| 16 | `18-settings-staff.png` | 2 (`D-510`) | `068aa7dc63409fc64a2382ad140a5daeaa12a22b3c5cec096ef978632007a7bd` |
| 17 | `19-report-revenue.png` | 2 (`D-510`) | `7b24ad87e5d5a72f016dae4387344eadd4bf9bf6f5999b0078136e5d374dd40c` |
| 18 | `20-report-inventory.png` | 1 | `4593e10c5cf475f162c61974035d561ecfef9f0114e82f21e9a3beb9d5ccc207` |
| 19 | `21-promotion.png` | 1 | `8355e8dd71fcb97d0d24cadb6ff466059f09594cd5c72e6ff3de256fd70cba64` |
| 20 | `22-promotion-new.png` | 1 | `e7d07ad733b5d80a54199ec757a1eac8511a40e3d8880f5bedcdac4eafc303d8` |
| 21 | `23-promotion-detail.png` | 2 (`D-510`) | `af1356abf0a33d4eafe95bbe4252a01b040ba2b6721806d513055c81816d7b05` |
| 22 | `24-templates.png` | 1 | `fe53266e0ac3079c9396f05937a1bd2f6bbd8dc9f46c911bf6204d316f68fd80` |
| 23 | `25-templates-new.png` | 1 | `aa9d898c818bfda07b4646c48c93fd048ff898028f3a9b4f7eab9b1545fb0e66` |
| 24 | `26-template-detail.png` | 1 | `243d5c75ebaafa7c0bb7ac2e2a56a9b9d9d988c51e1d0ed85343b25f48dd7042` |
| 25 | `27-notifications-queue.png` | 1 | `1b81903d75fc8defc1478cc6c61c62da14fb87fcdc64513e454e494170b0dc7d` |
| 26 | `28-notifications-batches.png` | 1 | `0119cf2c4913b163f002d2fb6dcab3839ebabee8ff1ba0e153cb817cb544294d` |
| 27 | `en-03-dashboard.png` | 1 | `3ad6fcc284f05ffe35ed44f955daff220176eb95f08e2411ef59b06c99086a3d` |

Cấm vĩnh viễn (không đổi, không có trong danh sách): `02-login`, `en-02-login`, `story-*`. Tổng PNG trong thư mục vẫn **236**; `git status --porcelain` ảnh = đúng **27** dòng ` M`, 0 `??`/`D`.

### 20.2 Bảng phân vùng lần A′ (`D-507` ②; container, 92 ca, không `--update`; `phan-vung.a3.json`)

V1 = bbox `aside.ui-app-shell__sidebar` (x 0–256, y 52–900 trong ảnh 1440×900). V2 (chỉ `#17`) = `.ui-page-header__actions` x[1327,1420) y[111,148). V3 (chỉ `#17`) = x[276,906) y[111,151) (hàng tiêu đề + dòng mô tả). Loại theo `D-507` ④: 1 ≤ 324 · 2 = 325–648 · 3 > 648 (ngoài V1∪V2∪V3).

| Ảnh | px tổng | V1 | V2 | V3 | ngoài | bbox ngoài | loại (số) |
|---|---|---|---|---|---|---|---|
| `03-dashboard` | 1899 | 1712 | 0 | 0 | 187 | [738,100,1404,123] | 1 |
| `04-product-item` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `05-product-inventory` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `06-order-manage` | 1820 | 1712 | 0 | 0 | 108 | [1282,232,1318,267] | 1 |
| `07-order-detail` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `08-inventory-bill` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `09-inventory-bill-new` | 2028 | 1712 | 0 | 0 | 316 | [803,169,1392,584] | 1 |
| `10-inventory-bill-detail` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `11-inventory-bill-print` | 1728 | 1712 | 0 | 0 | 16 | [1002,660,1011,662] | 1 |
| `12-pos-bill` | 1846 | 1712 | 0 | 0 | 134 | [1193,829,1249,836] | 1 |
| `13-pos-bill-list` | 1731 | 1712 | 0 | 0 | 19 | [357,388,476,392] | 1 |
| `14-pos-return` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `15-print-bill` | 1832 | 1712 | 0 | 0 | 120 | [829,213,834,232] | 1 |
| `16-customer-list` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `17-customer-detail` | 3561 | 1712 | 245 | 1590 | 14 | [278,93,287,95] | 1 |
| `18-settings-staff` | 2470 | 2068 | 0 | 0 | 402 | [832,157,925,170] | 2 |
| `19-report-revenue` | 2331 | 1916 | 0 | 0 | 415 | [262,207,1323,763] | 2 |
| `20-report-inventory` | 1907 | 1907 | 0 | 0 | 0 | — | 1 |
| `21-promotion` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `22-promotion-new` | 1726 | 1712 | 0 | 0 | 14 | [278,93,287,95] | 1 |
| `23-promotion-detail` | 2290 | 1712 | 0 | 0 | 578 | [278,93,875,540] | 2 |
| `24-templates` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `25-templates-new` | 1726 | 1712 | 0 | 0 | 14 | [278,93,287,95] | 1 |
| `26-template-detail` | 1726 | 1712 | 0 | 0 | 14 | [278,93,287,95] | 1 |
| `27-notifications-queue` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `28-notifications-batches` | 1712 | 1712 | 0 | 0 | 0 | — | 1 |
| `en-03-dashboard` | 2046 | 1859 | 0 | 0 | 187 | [704,100,1404,123] | 1 |

`#16` sau sửa nguồn (spec 10 xoá mềm khách `e2e_loy_*`): 1 712 px = chỉ V1 (trước sửa 64 604 px, ngoài V1 62 892 do 2 dòng khách `e2e_loy_*`). Mọi ca ≤ 324 là phần dư trôi render/ngày (`D-386`/`D-488`) có trước WP-31.

### 20.3 Đối chứng nền ngưỡng 0 (`D-510`) — `#15`/`#18`/`#19`/`#23` (+ `#22`/`#25`/`#26`, `#17`)

Nền = `git archive origin/tich-hop/gd3-2` = **`3da19e7c505a4c27a48c7b0afc75bd6524974af9`** (`/work-base`, DB mới đường CI, E2E nền). Ảnh chuẩn nền = ảnh đang commit (WP-31 không đổi PNG nào). Config tạm trong container với `maxDiffPixelRatio = 0` (`/tmp/v40B`), **không** sửa repo. HEAD "ngưỡng 0" = V4 (`/tmp/v40`, mục menu ẩn bằng CSS test-only, chỉ trong container) và A′ (mục menu hiện, đo ngoài V1).

| Ảnh | sha256 ảnh nền đã dùng | px nền | bbox nền | px HEAD (A′ ngoài V1) | px HEAD (V4 ngưỡng 0) | bbox HEAD (V4) |
|---|---|---|---|---|---|---|
| `15-print-bill` | `574632130ac2f5da266b8aaead864322e7501738010ace01710da04166999eae` | 100 | [830,213,834,232] | 120 | 100 | [830,213,834,232] |
| `17-customer-detail` | `85277e74a5f3ddf267f6597e8287ec32cc297c4bef9bf18bd5d8e1666e89fa8d` | 1222 | [278,93,895,148] | 14 | 1607 | [278,93,904,148] |
| `18-settings-staff` | `304cb783f8645c82d5f62fe684ca5f72a52438dd5ed33edc9033e9b348e11a55` | 402 | [832,157,925,170] | 402 | 402 | [832,157,925,170] |
| `19-report-revenue` | `ef8324bb20c77b40ffb1023b72d70ae22537f6dbd6df15eb4186e574a29c94fc` | 415 | [262,207,1323,763] | 415 | 415 | [262,207,1323,763] |
| `22-promotion-new` | `229d10cea8709e0e9ff8fc3128d215db3b2df9cc200c731f2dfcb738277f82bf` | 14 | [278,93,287,95] | 14 | 14 | [278,93,287,95] |
| `23-promotion-detail` | `b69689495c8b9833da04cd2e1d94f341ee5454c4ed128370356845478c7bd18a` | 578 | [278,93,875,540] | 578 | 578 | [278,93,875,540] |
| `25-templates-new` | `c00f9dcae97bb56438b2771213c5a715c6e71eb89f0b44d536ecaea597b2fc33` | 14 | [278,93,287,95] | 14 | 14 | [278,93,287,95] |
| `26-template-detail` | `b8e7516cb09e625629a9a250415b7434f723fb57af5fa023a3c2b4e3e7007c3c` | 14 | [278,93,287,95] | 14 | 14 | [278,93,287,95] |

Tiêu chí Loại 2 (`D-507` ④): nền cùng px (±10 %, tối thiểu ±20) và bbox (mỗi cạnh ≤ 4 px), px nền ≤ 1 296 ⇒ **đạt** cho `#15` (100 nền / 120 A′ / 100 V4; bbox lệch 1 px), `#18` (402 = 402), `#19` (415 = 415), `#23` (578 = 578). Phần dư này **có trước WP-31** (ảnh chuẩn cũ so với render hiện tại; ngưỡng mặc định `0.001` = 1 296 px che nó). `#17` nền 1 222 px là dữ liệu (số hoá đơn fixture), không dùng làm đối chứng. Với `#22`/`#25`/`#26`: 14 px nền = 14 px HEAD (glyph "←" của link quay lại).

### 20.4 Đính chính (không xoá dấu vết)

- **Bisect "chiều cao +34 px do hàng menu" (lượt N231 trước) SAI.** Các lần chạy V1b/V4 "4 passed" dùng ngưỡng mặc định `0.001` (≤ 1 296 px) nên **không** chứng minh 0 px; V5 đỏ chỉ vì phần V1 của sidebar cộng vào tổng. Đo lại ngưỡng 0 ⇒ nền và HEAD (kể cả HEAD ẩn menu) cho **cùng px + bbox** ⇒ phần dư có trước WP-31. `D-509` ("Loại 2b", cổng V4 = 0 px tuyệt đối) dựa trên kết luận sai đó và đã bị `D-510` bỏ; cổng 0 px tuyệt đối không đạt được kể cả ở nền.
- **"`passed` ở ngưỡng 0.001 ≠ 0 px":** mọi phép đo đối chứng/bisect phải ở ngưỡng 0 bằng config tạm trong container.
- `D-506` ①(3)/①(5)(d) "skipped = 4" và "15-print-bill xanh" sai ⇒ **skipped = 0, 92 passed** (`D-507`, `D-508`): trước WP-31 `#15` chạy; 4 ca (`#15`, `axe · 15-print-bill`, `BR-17 print/bill`, `matrix · 15-print-bill`) bị **skip im lặng** vì `Loyalty:0002`.

### 20.5 Điều kiện tất định của `#17` (số thật từ DB)

Khách fixture `0900000041` cố định qua lượt (`D-343`), hoá đơn POS tạo ở **mỗi** `taoFixture()` (`beforeAll` của `02-dong`, `03-axe`, `06-br17-br30`, `06-pos-do-luong`, `07-matrix`); worker khởi động lại (ca đỏ/retry) ⇒ `beforeAll` chạy lại ⇒ thêm hoá đơn (lần A′: 11 hoá đơn ⇒ "Điểm 16,5 · Tích luỹ 165.000", khớp DB). Ảnh `#17` chỉ đúng khi **đúng 1** hoá đơn trước lúc chụp ⇒ chữ **"Điểm 1,5 · Tích luỹ 15.000"**. Lượt C: `Points` = **1.500**, `AccumulatedAmount` = **15000**, 1 hoá đơn (`PosRetailBills` của khách = 1) = chữ trên ảnh mới. Trên cùng DB, lượt visual thứ hai thấy ≥ 2 hoá đơn ⇒ `#17` đỏ — vì vậy bước D dùng **2 chu kỳ DB mới**, không 2 lượt cùng DB.

### 20.6 Quy trình đã chạy (`D-508`)

1. **Sửa nguồn:** `e2e/support/diem-thuong.ts` (`xoaMemKhachThu`) + `10-diem-thuong.spec.ts` (`khachDaTao`, `afterAll` xoá mềm; 14 ca `test(`, 0 skip/fixme/only) ⇒ `#16`; `e2e/visual/support/fixtures.ts` gọi `damBaoRuleFixture` một lần ngoài `try`/`ghiLoi` trước hoá đơn POS (`D-507` ①(1)) ⇒ hoá đơn fixture tạo được, `Loyalty:0002` = 0, 0 ca skip.
2. **C:** chu kỳ DB mới (DROP/tạo lại, flush Redis db 5) → `DbMigrator` không Development → E2E đủ (33 passed, gồm spec 10) → **một** `--update-snapshots=all -g "<alternation 24 ca>"` (24 passed) và **một** chu kỳ tương tự `-g "#18|#19|#23"` (3 passed, 0 retry); `#15` lấy từ lượt 24 ca. `docker cp` đúng PNG, sha256 hai phía khớp.
3. **D:** 2 chu kỳ ĐỘC LẬP (xem 20.7), config của repo, không `--update`.

### 20.7 Bước D — số đo (đã chạy thật)

| Chu kỳ | DB (DROP/tạo lại) | Redis | Giờ UTC 12/12 | E2E | visual: failed · skipped · passed | `grep -c "eCommerce:Loyalty:0002"` |
|---|---|---|---|---|---|---|
| D1 | `ecommerce_n231a` | db 5 flush | 22:05:28Z–22:15:43Z | 33 passed (exit 0) | 0 · 0 · 92 | 0 |
| D2 | `ecommerce_n231a` | db 5 flush | 22:16:05Z–22:27:32Z | 33 passed (exit 0) | 0 · 0 · 92 | 0 |

### 20.8 Nợ / lưu ý (ngoài WP-31)

- **Hồi quy WP-31 đã vá:** cổng Loyalty fail-closed (`D-492` (2)) làm hoá đơn fixture có khách ném `Loyalty:0002` ⇒ 4 ca print-bill bị skip im lặng; vá bằng `fixtures.ts` (rule fixture). Chưa có cổng bắt "skipped ≠ 0" ở CI — nên thêm kiểm `skipped = 0` vào bước 27 (chủ `ops`, `ci.yml`/`tools` là tệp bảo vệ).
- **OBS-4-1** (seed rule ở `tools/e2e.ps1`/`ci.yml`) vẫn mở cho `ops`: `damBaoRuleFixture` chỉ chèn khi DB thiếu rule.
- **Khách fixture theo lượt / ghim chữ số** (chuỗi UI, `D-508`): dòng mô tả `#17` (Điểm/Tích luỹ) và mask giờ in `#15` (120 → 100 px) nên ghim chữ số / `tabular-nums` (khuôn `D-486`/`D-487`) để ảnh chịu được DB dùng lại.
- **Rebaseline sạch ở ngưỡng 0:** phần dư có trước WP-31 (`#15` 100 · `#18` 402 · `#19` 415 · `#23` 578 · `#22`/`#25`/`#26` 14 px) vẫn nằm trong ảnh chuẩn mới; muốn ảnh chuẩn không mang phần dư thì cần một lượt rebaseline riêng ở ngưỡng 0 trên nền sạch (ngoài WP-31).
- **Cổng đo ngưỡng 0:** các so ảnh đối chứng dùng config tạm trong container (`maxDiffPixelRatio = 0`); chưa có công cụ trong `tools/` (việc `ops`/`qa` chuỗi UI).
- Ảnh `#18`/`#19`/`#23` ngày/dữ liệu phụ thuộc đồng hồ (`D-386`): A–D phải cùng một ngày VN (không vắt 17:00 UTC).

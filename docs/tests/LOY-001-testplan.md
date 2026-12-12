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

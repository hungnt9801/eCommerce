# Testplan `LOY-001` — 2026-12-12 (phiên N224, lát 2b-1)

- SRS: `docs/features/loyalty/loy-001-diem-thuong.md` (kiến trúc: `docs/features/loyalty/LOY-001-arch.md` §3.3)
- Nhánh: `feat/gd3-wp31-diem-thuong`
- Phạm vi tệp này: **lát 2b-1** (phía `Customers`: `ICustomerLedger` 2 method `…CoKetQuaAsync` + `ICustomerDirectory` trả đúng `Points`/trường WP-07).
  Các lát khác của WP-31 (cổng `ILoyaltyEarnGateway` 2b-2, POS CR, integration PG/Redis) bổ sung mục riêng khi tới lượt.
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

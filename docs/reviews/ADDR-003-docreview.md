# Doc review — ADDR-003 Chuẩn hoá địa chỉ khách hàng: convert 3 cấp ↔ 2 cấp, xử lý ca sáp nhập tỉnh

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md` tại `f79e369` (nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`) + `docs/features/cross-cutting/XC-005-observability-log-metric.md` (phần đổi) |
| Ngày · vòng | 11/12/2026 · lượt kiểm nhanh N217 (đồng bộ as-built `D-464…D-483`, `W19-2` S1–S7 + `W19-3`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | **Lượt này:** mọi dòng +/− của `git diff --word-diff 4d701fc HEAD` trên SRS (27 hunk: :91-95, :175-182, :391, :421, :438-540, :543-608, :615-630, :733-806, :815-841, :862-925, :987-991, :1058, :1093, :1113-1140) và XC-005 (:227-233). Không đọc lại phần không đổi |
| Máy | `pwsh -File tools/agents/check-feature-doc.ps1 -Path <SRS> -WP14` ⇒ `KET QUA: DAT` (16/16 heading, 17/17 BR có test, mục đối chiếu Nhanh ở dòng 1196), exit 0 |

Kết quả lượt này: **0 P1, 0 P2, 28 P3** (6 mới + 22 chép từ lượt trước). Verdict `DOC-OK`.

- Đóng 5 P3 của lượt trước: #6 (tập gốc hàng đợi), #12 (NFR-08 "assembly `AddressHub`"), #15 (`ChannelAppService.cs:27`), #21 (fixture TC-17), #24 (`GetAddressReviewQueueInput`).
- Phần đổi khớp code và khớp `ADDR-003-arch` về **hành vi** ở mọi điểm đã đo. Chỗ lệch duy nhất SRS ↔ arch là **số dòng**: arch đúng, SRS còn số dòng trước lát `D-483` (#1–#3).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | (a) `0308`/`0103` (`D-474`): §1 E5, §3.1 hàng 5/9, §6.2 `ConfirmAsync`, §6.3 dòng `0308`, §10.1 nút Xác nhận, §12 "Hai CSKH", TC-23: cùng luật "đọc trước thấy đã kết thúc ⇒ `0103`, thua đua unique ⇒ `0308`". (b) Ô số nhà (`D-469`/`D-483`): §1 E8, §3.1 hàng 5, §6.1 `AddressReviewDto`, §6.2, §10.1, §12, TC-53/TC-56: cùng thứ tự `dto.StreetLine ?? chuỗi (SourceLedgerId ?? Id) ?? SoNhaDuong`, cùng hàm. (c) Resolver nhiều nhóm (`D-464`): §3.1 hàng 2/3 ↔ §12 hai hàng mới ↔ TC-52: khớp, trừ #4. (d) `0006` → `400`: §6.3 + §12 đều đã sửa (`D-481`). (e) Bề mặt v1: §6.2 hàng "Bề mặt HTTP" ↔ §6.3 bảng 8 route ↔ §9 ↔ §10.1/§10.3 ↔ TC-20/TC-55: đúng 8 route, không `normalize` | 1 P3 (#4) |
| D2 chéo tài liệu / code / D-xx | graph: `codegraph_explore "AddressNormalizationContracts.cs ConfirmAddressReviewDto ReviewWardDto AddressReviewDto ImportUnitMappingsDto NormalizeAddressDto"` ⇒ `ConfirmAddressReviewDto` :256-260, `ReviewWardDto` :371, `ContentBase64` `[DisableAuditing]` :288-290, `AddressReviewDto` :210-250 có `TrangThaiDiaChiNguon`/`CanNhapSoNhaDuong`, interface 9 method :135-155. graph: `codegraph_explore "AddressNormalizationController ThieuSoNhaKhiChuanHoaTaiCho GanKetQuaHaiCapAsync XaChonDuoc DungDtoAsync"` ⇒ `ThieuSoNhaKhiChuanHoaTaiCho` :196-197, guard `0105` ở `GanKetQuaHaiCapAsync` :217-221, `DungDtoAsync` :484-486 gọi **cùng** hàm với khoá chuỗi `SourceLedgerId ?? Id` như `ConfirmAsync` :179-184 ⇒ khẳng định "true ⇔ `0105`" đúng. graph: `codegraph_explore "UnitMappingResolver PhanGiai ViTriNhomDuocChon ChonDichAsync DungTuSoAsync"` ⇒ thứ tự nhóm, lùi ⇒ `NoMapping` (:62-64), `ToLevel != Xa` ⇒ `NoMapping` (:139), guard `0312` dùng cùng `ViTriNhomDuocChon` (`AddressReviewService.cs:318-324`). `Read` controller :17-169: 8 action, quyền mỗi action = quyền method app service, `pageSize` ngoài 1…200 ⇒ 50 (:166). `Read` `eCommerceHttpApiHostModule.cs:319-373, 501-503`: map `0006`/`0105` `400`, dải `03xx` đúng cột HTTP §6.3, `Messaging:0003` `400`. `Grep`: quyền `eCommerceConsts.cs:450/455/458/461`, provider :189-196 (`Normalization.*` không gán side ⇒ `Both`). `Read` `AddressRenormalizeJob.cs:340-389, 505-531`: `MappingImportId` = `phanGiai.MappingImportId` (`D-476`), `KetQuaKhac` vế (3) :520 (`D-477`). Đọc `D-466`, `D-476`, `D-481`, `D-482`, `D-483` (900 ký tự đầu) | 3 P3 (#1–#3, số dòng) + 1 P3 (#6) |
| D3 cơ chế thực thi | TC-55 reflection 8 action + `openapi.v1.json` 0 `normalize`; TC-56 có negative control `D483-NC-1…3` (`docs/tests/ADDR-003-testplan.md:84-86`, exit 1 → 0); TC-23 ép đua tất định. TC-52 (5) còn assert "hoặc" | 1 P3 (#5) |
| D4 SQL chạy được | Phần đổi **không** có khối `sql`. Câu SQL trong fixture C# TC-17 (§14.2) đã có test thật chạy (`PostgreSqlAddressNormalizationSchemaTests.cs:328`) — không chạy lại bằng psql | chưa chạy (không có khối `sql` mới) |
| D5 test/probe/tệp có thật | `Grep` `test/**`: `TC17_bon_bang_co_DUNG_5_unique…` (:328) ✅, `D482_controller_co_dung_8_action…` (`AddressNormalizationV1SurfaceTests.cs:45`) ✅, 5 test `D483_BR001_*` (`test/eCommerce.IntegrationTests/AddressReviewTests.cs:958-1054`) ✅, `D483_BR001_DTO_…` (unit :91) ✅, `BR001_D469_…` (unit `AddressReviewTests.cs:69`) ✅, `BR006_D464_*` (`AddressNormalizerTests.cs:239-285`) ✅, `TC48_*_D465_*` (`AddressNormalizationGuardTests.cs:139,144`) ✅. `git cat-file`: 17 commit ở "Trạng thái triển khai" đều có thật, thông điệp khớp lát. FE: `apps/admin-web/lib/address.ts:182-216` (`hienOSoNha`, `thieuSoNha`, `thanXacNhan`) khớp §10.1; `lib/menu.ts:138` quyền `Mapping.View` khớp ghi chú. XC-005: 4 hằng `eCommerceMetrics.cs:53/56/59/65`, `AddressCatalogCache.cs:92,96`, `AddressRenormalizeJob.cs:387` ✅; bảng XC-005 đếm được **40** dòng metric = `RepVanHanhTests.cs:592` `Assert.Equal(40, …All.Count)` ✅ | 3 P3 (#1–#3) |
| D6 nhãn tin cậy | Mọi nhãn ✅ mới có `file:dòng`, đã mở/đếm ở D2/D5; số đo "Trạng thái triển khai" (2900/350/25, 2904, 221) không đo lại — lấy từ commit/handover, ghi nguồn | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #4/#5 chống trùng: v1 `confirm`/`reject` (unique khoá quyết định), `import-unit-mappings` (`SourceHash` + unique partial) có ghi index. #3 guard sai: `0105` "trước mọi ghi", `0312` "0 dòng ledger". Mục đối chiếu Nhanh có 5 hàng mới `D-464…D-482` + Q29 → `D-483`. Không đổi Mermaid | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §6.1 khung C# (:500, :507) | Chú thích dòng cũ trước lát `D-483`: `ConfirmAddressReviewDto // :244-248` (thật :256-260), `ReviewWardDto // :359` (thật :371); arch §3.1 ghi đúng ⇒ SRS ↔ arch lệch số dòng | Sửa thành `:256-260`, `:371` |
| 2 | P3 | §1 E8 (:93) + mục đối chiếu hàng `D-467…D-473` | `AddressDirectory.cs:212-213` là `switch`; guard `0105` thật ở :217-221 (gọi `ThieuSoNhaKhiChuanHoaTaiCho` :196-197) | Đổi thành `:196-197, 217-221` như arch §5.1 bước 8 |
| 3 | P3 | Mục đối chiếu hàng `D-464…D-466`, `D-467…D-473`, `D-474…D-475`; §10.1 cột trái | Số dòng `AddressNormalizationContracts.cs` cũ: `:315-356` (thật `GetAddressMappingsDto` :327-339), `:244-248` (nay nằm trong `AddressReviewDto`), `:275-278` (`ContentBase64` thật :288-290), `:210-238` (DTO thật :210-250) | Cập nhật theo arch §3.1 |
| 4 | P3 | §3.1 hàng 3, định nghĩa `NoMapping` (b) | "phải lùi về nhóm rộng hơn ⇒ … `NoMapping`" đọc như vô điều kiện; code chỉ đổi thành `NoMapping` khi nhóm rộng hơn **đủ điều kiện tự động** (`UnitMappingResolver.cs:62-64`), nhóm đó ≥ 2 dòng/`Partial`/đích đóng thì giữ `ReasonCode` của nó. Arch §5.1 bước 7 và §12 có "dù nhóm đó đủ điều kiện", hàng 3 không có | Thêm "(chỉ khi nhóm đó đủ điều kiện tự động; khác ⇒ `ReasonCode` theo ưu tiên trên nhóm đó)" |
| 5 | P3 | §14.1 TC-52 kỳ vọng (5) | "`0312` (hoặc `0103` nếu job đã mở review mới)" — assert hai mã, đúng kiểu `D-474` đã cấm ở TC-23; ca test tự quyết job có chạy hay không | Tách hai ca tất định: không chạy job ⇒ `0312`; chạy job ⇒ `0103` |
| 6 | P3 | "Trạng thái triển khai" hàng `W19-3` ↔ §9/§10.3 | Ghi nhận menu "Nạp file ánh xạ" gắn `Addresses.Mapping.View` trong khi §9 giao `ImportUnitMappingsAsync` cho `UnitMapping.Import`; không có Q/nợ có chủ, §10.3 không nói quyền hiện menu. API vẫn chặn đúng ⇒ chỉ ảnh hưởng UX | Thêm dòng §15.1 (hoặc nợ `fe` `W19-4`) chốt quyền hiện menu |
| 7 | P3 | §3.1 hàng 7 vế (1) (180) | *(lượt trước #1, còn)* Vế (1) chưa có `ResultAddressId ?? SourceEntityId` | Chép công thức arch §5.5 |
| 8 | P3 | §5.2 `InputHash` ↔ Q21 | *(lượt trước #2, còn)* SHA-256 không muối, giữ vĩnh viễn | Ghi vào Q21 |
| 9 | P3 | §3.1 hàng 7 ↔ Q23 | *(lượt trước #3, còn)* Hàng 7 không trỏ Q23 | Thêm "giới hạn: Q23" |
| 10 | P3 | Mục đối chiếu hàng `D-101` | *(lượt trước #4, còn)* "`freeText` duy nhất chứa PII" | Thêm "(thay bởi `D-105`)" |
| 11 | P3 | §3.1 hàng 7 cột Guard | *(lượt trước #5, còn)* "resolver thấy 1 dòng ⇒ tự động tới C" | "lượt chuẩn hoá mới ⇒ tự động; địa chỉ đã `DaChuanHoa` ⇒ review" |
| 12 | P3 | §10.2 nhãn trạng thái | *(lượt trước #7, còn)* "đang chờ xác nhận" sau khi review kết thúc | Nhãn theo review `Pending` |
| 13 | P3 | §3.1 hàng 4 | *(lượt trước #8, còn)* "suy lại từ input" | "NÉM mã của lượt kiểm hiện tại" |
| 14 | P3 | §3.1 hàng 7 vế (1) ↔ Q23 | *(lượt trước #9, còn một phần)* `DaXacMinh` ở vế (1) | Mở rộng Q23 hoặc ghi lý do |
| 15 | P3 | §0 Phạm vi | *(lượt trước #10, còn)* "✅ Value object `Address`" | "entity `Address` + ledger" |
| 16 | P3 | §15.2 F5; §15.3 giả định 2 | *(lượt trước #11, còn)* `DatasetVersionId` NOT NULL | `SchemaVersion` |
| 17 | P3 | §14.2 fixture TC-03 | *(lượt trước #13, còn)* `Assert.NotEqual("79", …)` | `Assert.Equal` |
| 18 | P3 | §14.2 fixture TC-09 | *(lượt trước #14, còn)* `.Value with { LegacyDistrictCode… }` | Viết lại theo `D-96` (6) |
| 19 | P3 | §15.2 F4 | *(lượt trước #16, còn)* `Order.cs:10-52` không tồn tại | `modules/Sales/eCommerce.Sales.Domain/Order.cs:11` |
| 20 | P3 | §14.3 DoD | *(lượt trước #17, còn)* NFR-01/06/09 không có TC | Ghi 🔶, giao `qa` `W19-4` |
| 21 | P3 | §8.2 #5 | *(lượt trước #18, còn)* "ghim id lô một lần" | "đọc nhóm `IsActive` trong một truy vấn" |
| 22 | P3 | Mục đối chiếu hàng `D-96` | *(lượt trước #19, còn)* "TC-09 sửa theo" | Sửa fixture hoặc ghi "chỉ §14.1" |
| 23 | P3 | §15.2 F7 | *(lượt trước #20, còn)* `eCommerceHttpApiHostModule.cs:127`, `eCommerceConsts.cs:104` | Cập nhật (map ADDR-003 nay ở :361-372) |
| 24 | P3 | §13 NFR-06; §1 | *(lượt trước #22, còn)* "100 % / đúng một bản ghi" | Nêu hai ngoại lệ |
| 25 | P3 | §3.1 sơ đồ + bảng | *(lượt trước #23, còn)* Thiếu hàng "nguồn có mã v1 ⇒ v2" | Thêm hàng |
| 26 | P3 | §3.1 hàng 2/5; §12 ↔ §7.1 | *(lượt trước #25, còn)* Quan hệ hai ETO | Chép câu arch §3.5 |
| 27 | P3 | §6.3 thông điệp `0001` | *(lượt trước #26, còn một phần)* `{dataset}` | `{schemaVersion}` |
| 28 | P3 | Header (11) | *(lượt trước #27, còn một phần)* Header vẫn `v0.1 — 13/10/2026` | Cập nhật header |

## Không kiểm được

- Lượt này chỉ kiểm các dòng đổi trong `4d701fc..HEAD`; 22 P3 cũ chép nguyên, không dò lại nội dung.
- Không chạy `check:mermaid` (diff không đổi khối Mermaid) và `kiem-link-tai-lieu.ps1` — ORCH chạy trước commit.
- Không đo lại số ca (2900/350/25, 2904, 221/221) ở "Trạng thái triển khai"; không mở `docs/nhanh/handover-n216.md` (chỉ xác nhận tệp có thật).
- Không mở `AddressNormalizationLedgerEntry.GhiSoatLai` để xác nhận vế "rỗng ⇒ L" của `D-476` (chỉ thấy lời gọi truyền cả `lo.ImportId` và `phanGiai.MappingImportId`, `AddressRenormalizeJob.cs:376,381`).
- Route `/api/app/...` thật (path hay query cho `reviewLedgerId`) chưa in bằng `tools/route-check.ps1`.

## Vòng trước (lượt kiểm nhanh thứ hai N213, 11/12/2026)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở đã chép lên bảng "Phát hiện". -->

Lượt trước: 0 P1, 0 P2, 27 P3 (`DOC-OK`). Bảng lịch sử các lượt N212/N213 trước đó nằm ở các commit trước của tệp này.

| # lượt trước | Trạng thái | Mức lúc đó |
|---|---|---|
| 1, 2, 3, 4, 5 | còn (chép lên #7–#11) | P3 |
| 6 | **đã đóng** (§6.2 `GetReviewQueueAsync`: `Pending` = dòng `NeedsReview` mới nhất chưa kết thúc; điều kiện `TrangThai` chỉ áp cho `Pending`) | P3 |
| 7, 8 | còn (chép lên #12, #13) | P3 |
| 9 | còn một phần (chép lên #14) | P3 |
| 10, 11 | còn (chép lên #15, #16) | P3 |
| 12 | **đã đóng** (§1 NFR-08, §13 NFR-08, §5 ràng buộc kế thừa: "4 assembly `eCommerce.Address.*`", `D-466`) | P3 |
| 13, 14 | còn (chép lên #17, #18) | P3 |
| 15 | **đã đóng** (§6.2 hàng `[Authorize]` viết lại, trỏ `AddressNormalizationAppService.cs:27`) | P3 |
| 16, 17, 18, 19, 20 | còn (chép lên #19–#23) | P3 |
| 21 | **đã đóng** (fixture TC-17 viết lại: 5 unique + 1 FK, trỏ test thật :327-341) | P3 |
| 22, 23 | còn (chép lên #24, #25) | P3 |
| 24 | **đã đóng** (§6.2 `GetAddressReviewQueueInput : PagedAndSortedResultRequestDto` + 5 trường lọc) | P3 |
| 25 | còn (chép lên #26) | P3 |
| 26, 27 | còn một phần (chép lên #27, #28) | P3 |

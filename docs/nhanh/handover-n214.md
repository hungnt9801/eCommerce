# Handover N214 — WP-19 / hàng `W19-2` (chuỗi `gd3-2`) — XONG lát S1–S3 của `ADDR-003`, còn S4–S7

> Phiên `N214` · chuỗi `gd3-2` · WP-19 · hàng `W19-2` (`loai=code`, bước `F3 BE`) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596`) · ngày 11/12/2026. Cắt ở điểm xanh sau lát `S3`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | build **0 error**, 9 warning · unit **2719/2719** · hook **49/49** · link PASS · probe cổng tài liệu WP-19 exit 0 | — |
| `S1` domain thuần + Contracts | enum, 4 entity, resolver một bước, chuẩn hoá đầu vào, gợi ý theo tên, mã `03xx`, DTO, ETO · unit 2778/2778 | `ad2ddcd` |
| `S2` EF + migration | 4 bảng, 5 unique `NULLS NOT DISTINCT`, 20 CHECK, 1 FK · unit 2783/2783 · integration 237/237 | `63fc840` |
| `S3` nạp file ánh xạ | `UnitMappingImporter`, 3 method app service, 2 permission, kiểm đích theo `D-95` ⑥(5) · unit **2834/2834** · integration **255/255** | `ea7ec07` |
| Quyết định trước `S4` | `D-464`…`D-466` | `a114947` |

Số đo cuối đo tại cây của `ea7ec07`: `dotnet build eCommerce.slnx --no-incremental` (0 error, 9 warning) ·
`dotnet test test/eCommerce.Tests --no-build` · `dotnet test test/eCommerce.IntegrationTests --no-build`.

**Negative control** (đột biến đỏ → khôi phục xanh; log ở `artifacts/negative-control/`, `qa` chép vào testplan ở `W19-4`):

| Mã | Đột biến |
|---|---|
| `NC-ADDR003-S1` | `UnitMappingResolver.cs:62` `i > 0` → `i > 99` |
| `NC-ADDR003-S2` | migration dòng 232: bỏ `NULLS NOT DISTINCT` của `UX_AddrUnitMappingImports_Tenant_SourceHash_Applied` |
| `NC-ADDR003-S3` | `UnitMappingImporter.cs:153` bỏ guard đích đã đóng (đỏ đúng ca `0006`) |

**Chưa chạy:** `pwsh -File tools/kiem-tat-ca.ps1` (cổng G3, ~25 phút trên worktree sạch). Chạy khi xong `S7`, trước khi đánh `W19-2` là xong.

## 2. Chưa xong / cắt giữa

Không có tệp dở, không stash, không phần đỏ. Còn lại của `W19-2` theo arch §7.1:

| Lát | Nội dung | Kèm theo |
|---|---|---|
| `S4` | chuẩn hoá + guard + ledger + ETO | `D-455` (tham chiếu `Messaging.Domain`, chỉ namespace `Idempotency`) · `D-464` · `D-465` |
| `S5` | hàng đợi xác nhận, `ConfirmAsync`/`RejectAsync` | guard Q19 gọi **cùng** hàm chọn nhóm của resolver (`D-464`) |
| `S6` | job soát lại + `ToThreeLevelAsync` | `D-457`, `D-460` |
| `S7` | map HTTP mã `03xx`, `route-check`, ma trận 200/401/403, `pnpm gen:api` | — |

## 3. Migration đã áp

`20261211032958_Add_Addr003_ChuanHoaDiaChi` — expand-only, đã áp DB dev bằng `DbMigrator` (66 → 67 dòng lịch sử; 144 → 148 bảng).
Dump trước khi áp: `artifacts/pg-dump/N214-W19-2.dump` (**4 006 581** byte). `Down` = `DropTable` 4 bảng mới.

## 4. Quyết định mới

Cả ba **TẠM CHỐT (DEC)**; `check-agent-artifact.ps1 -Kind decision` DAT (159 dòng). **0** `D-xx` người chốt.

| D-xx | Nội dung ngắn |
|---|---|
| `D-464` | tra nhóm xã → huyện → tỉnh; lùi về cấp rộng không tự động; đích duy nhất cấp tỉnh ⇒ `NoMapping`. Kèm danh sách lệch câu chữ (a)–(g) |
| `D-465` | ứng viên theo tên: `MappingKind`/`LegalBasis` = `null` (đổi kiểu DTO thành `string?` ở `S4`) |
| `D-466` | TC-19 miễn đúng 4 ngưỡng `double` có sẵn của `ADDR-001`/`002` |

## 5. Nợ / rủi ro

1. **Sửa tài liệu** (chủ `ba`, trước `dong-wp`): danh sách (a)–(g) trong `D-464` + nội dung `D-464`…`D-466`, qua DOCREV kiểm nhanh rồi `decider`
   gia hạn `D-463`. Thêm một ý ngoài danh sách: lô `RejectedInvalidFile` nay cũng dùng cho `0311`/`0001`/`0006` (SRS §5.2).
   Phiên này **không** sửa SRS/arch.
2. `0306`/`0307` hiện trả HTTP 403 — map 400/409 nằm ở `S7`. `Sorting` của hai `GET` bị bỏ qua. `AddressNormalizationAppService` chưa khai
   `IAddressNormalizationAppService` (mới 3/8 method).
3. `ADDR-003` chưa có mục "Trạng thái triển khai" ở cuối SRS (chủ `be`, cùng lượt sửa tài liệu ở nợ 1).
4. Chưa test nào cho việc phát `AddressUnitMappingsImportedEto` (làm ở `S6`).
5. Nạp lại đúng file của lô đã `Applied` trả lô cũ, **không** kiểm lại đích kể cả khi đích đã đóng sau đó (đúng BR-10; soát lại là việc của `S6`).
6. `UnitMappingImporter` kiểm **mọi** dòng có đích trong file, kể cả nhóm không đổi ⇒ một đích đã đóng chặn cả file.
7. Nợ còn từ `N213` §5: 27 P3 của SRS · PII `freeText` chặn release · nguồn file ĐVHC production (`D-93`) · `docs/tests/WEB-001-testplan.md`
   `TC-23` Linux · `docs/ops/UI-52-deploy.md` §5.1 · worktree cũ `D:/Projects/Tools/eCommerce-g6-n124`.

**Chờ người** (không chặn; phiên này **không** sinh câu mới, hai câu dưới còn từ `N211`):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy trên nhánh tích hợp? | **Có** — cầu dao CI của M3 | chạy tiếp `W19-2` | tự mở PR nháp trên GitHub |
| 2 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? | **Có** | không cần ở phiên này | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.**

- Hàng `W19-2`, lát `S4` (arch §7.1), áp `D-464`/`D-465`; **không** migration mới.
- Điều kiện vào: `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-19` exit 0.
- Xong `S7` ⇒ chạy `kiem-tat-ca.ps1` trên worktree sạch rồi mới `done`.

```text
Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-chuan-hoa-dia-chi`: đã push (nguồn sự thật `git log -1`).
- `tich-hop/gd3-2`: không đổi (`1bd9596`) — chỉ đẩy vào ở `dong-wp`.
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt gọi | Ghi chú |
|---|---:|---|
| `be` | 4 | `S1` · `S2` · `S3` · vá kiểm đích đóng |
| `qa` | 4 | test `S1` · `S2` · `S3` · seed danh mục + ca đích đóng |
| `decider` | 1 | `D-464`…`D-466` |

Hook báo "thiếu khối JSON cuối" cho `be` (lát `S2`) dù báo cáo ORCH nhận được có khối JSON (giới hạn đã ghi ở `.claude/scopes.json`).
Ghi ngoài vùng: 0. Hạn mức: chưa đo.

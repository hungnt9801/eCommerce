# Handover N215 — WP-19 / hàng `W19-2` (chuỗi `gd3-2`) — XONG lát S4–S5 của `ADDR-003`, còn S6–S7 + G3

> Phiên `N215` · chuỗi `gd3-2` · WP-19 · hàng `W19-2` (`loai=code`, bước `F3 BE`) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596`) · ngày 11/12/2026. Cắt ở điểm xanh sau lát `S5`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | build **0 error**, 9 warning · unit **2834/2834** · hook **49/49** · link PASS · probe cổng tài liệu WP-19 exit 0 | — |
| `S4` chuẩn hoá | `AddressNormalizer`, `NormalizeAsync` + idempotency guard + ledger + chuỗi tự do + ETO · unit **2879/2879** · integration **278/278** | `fae9821` |
| Quyết định trước `S5` | `D-467`…`D-473` | `7c2a011` |
| `S5` review | hàng đợi, ứng viên, `ConfirmAsync`, `RejectAsync`, vá `D-467`/`D-469`/`D-471`/`D-472`/`D-473`/`D-474`/`D-475` · unit **2884/2884** · integration **304/304** | `27aed05` |
| Quyết định trong `S5` | `D-474`, `D-475` | `852c43b` |

Số đo cuối đo tại cây của `27aed05`: `dotnet build eCommerce.slnx --no-incremental` (0 error, **8** warning) ·
`dotnet test test/eCommerce.Tests --no-build` · `dotnet test test/eCommerce.IntegrationTests --no-build`.

**Negative control** (đột biến đỏ → khôi phục xanh; log ở `artifacts/negative-control/`, đã mở log đỏ — đỏ do test hỏng, không phải lỗi biên dịch;
`qa` chép vào testplan ở `W19-4`):

| Mã | Đột biến | Đỏ |
|---|---|---|
| `NC-1`, `NC-2` của `S4` (do `qa` chạy) | khoá sổ cái thêm Guid · dòng `NeedsReview` ghi `MappingImportId = null` | 4 · 6 ca |
| `NC-ADDR003-S4a` | `AddressNormalizer.cs` bỏ `BatBuocTuDong()` | 17 ca |
| `NC-ADDR003-S4b` | `AddressNormalizer.cs` bỏ tra khoá sổ cái trước | 1 ca |
| `NC-ADDR003-S4c` | `AddressNormalizer.cs` không nhận diện vi phạm unique | 4 ca |
| `NC-ADDR003-S5a` | bỏ `DisableAuditing` của `ConfirmAddressReviewDto.StreetLine` (`D-467`) | 1 ca |
| `NC-ADDR003-S5b` | vô hiệu guard số nhà (`D-469`) | 1 ca |
| `NC-ADDR003-S5c` | đọc danh mục theo tenant (`D-472`) | 1 ca |
| `NC-ADDR003-S5d` | bỏ tra dòng quyết định (`D-473`) | 3 ca |
| `NC-ADDR003-S5e` | quyết lại tuần tự trả `0308` (`D-474`) | 2 ca |
| `NC-ADDR003-S5f` | dòng quyết định `MappingImportId = null` | 4 ca |

**Chưa chạy:** `pwsh -File tools/kiem-tat-ca.ps1` (cổng G3, ~25 phút trên worktree sạch). Chạy khi xong `S7`, trước khi đánh `W19-2` là xong.

## 2. Chưa xong / cắt giữa

Không có tệp dở, không stash, không phần đỏ. Còn lại của `W19-2` theo arch §7.1:

| Lát | Nội dung | Kèm theo |
|---|---|---|
| `S6` | job soát lại + handler ETO + worker lưới quét + job A4 (tắt) + `ToThreeLevelAsync` | `D-457`, `D-460`; xem nợ 2 và 3 ở §5 |
| `S7` | map HTTP mã `03xx`, `route-check`, ma trận 200/401/403, `pnpm gen:api` | `schema.d.ts` đang lệch 4 endpoint review + trường `streetLine` |

## 3. Migration đã áp

Không có. `S4`/`S5` không đổi schema; migration duy nhất của hàng là `20261211032958_Add_Addr003_ChuanHoaDiaChi` (`N214`).

## 4. Quyết định mới

Cả chín **TẠM CHỐT (DEC)**; `check-agent-artifact.ps1 -Kind decision -Id <từng D-xx>` DAT 9/9. **0** `D-xx` người chốt.

| D-xx | Nội dung ngắn |
|---|---|
| `D-467` | `[DisableAuditing]` cấp thuộc tính cho `rawText`/`streetLine` |
| `D-468` | bảng idempotency lưu snapshot địa chỉ: chấp nhận; `XoaHetHanAsync` không có bên gọi |
| `D-469` | nguồn thô thiếu số nhà ⇒ `0105`; `ConfirmAddressReviewDto.StreetLine?` |
| `D-470` | `Legacy*Code` luôn là mã v1; đầu vào 2 cấp qua HTTP hoãn |
| `D-471` | class `[Authorize]` trần + permission từng method |
| `D-472` | đọc danh mục ĐVHC ở host cho mọi tenant |
| `D-473` | gọi lại sau khi review đã quyết ⇒ trả trạng thái hiện hành |
| `D-474` | quyết lại tuần tự ⇒ `0103`; thua đua unique ⇒ `0308` (theo `D-96` (2)) |
| `D-475` | `ImportUnitMappingsAsync` `virtual` để có audit; phần còn lại của hệ thống là nợ chặn release |

## 5. Nợ / rủi ro

1. **Sửa tài liệu** (chủ `ba`/`arch`, trước `dong-wp`): danh sách (a)–(g) trong `D-464` + câu chữ của `D-465`…`D-475` (SRS §1, §3.1 hàng 8/9,
   §6.1–§6.3, §9, §10.1, §12, TC-23; ARCH §3.1, §3.2, §5.1, §5.3) + mục "Trạng thái triển khai" cuối SRS (`be`), rồi DOCREV kiểm nhanh và
   `decider` gia hạn `D-463`. Lệch thêm từ code, chưa có `D-xx`: bộ lọc `Address.TrangThai` của hàng đợi chỉ áp cho `Pending`; bảng
   idempotency tên thật là `MsgIdempotencyRecords`; đường xác nhận, nguồn thô đã bị xoá chuỗi và thiếu `streetLine` ⇒ `0105`.
2. **`S6` — khoá của job A4:** `AddressNormalizer` luôn dùng khoá server theo nội dung và **bỏ qua** `AddressInput.IdempotencyKey`; job A4 cần
   `Address:Batch:{batchId}:{addressId}` ⇒ `S6` phải thêm đường truyền khoá. `ToThreeLevelAsync` hiện ném `NotSupportedException`.
3. **`S6` — test còn nợ:** `TC-43` vế "job tự mở review" (nay mới dựng trạng thái tương đương bằng factory) · `TC-36` vế `ToThreeLevelAsync` ·
   `TC-08` vế "A4 không chọn" · phát `AddressUnitMappingsImportedEto`.
4. **Audit toàn hệ thống** (`D-475`, chặn release GĐ3): `src/` không gọi `app.UseAuditing()` ⇒ chỉ method `virtual` có dòng audit. Chủ: `arch`
   chọn cơ chế, `be` làm, `qa` đếm `AbpAuditLogActions`.
5. **Khoá idempotency hết hạn không bao giờ bị dọn** (`D-468`, chủ `XC-002` be/ops, trước release).
6. `BR-07` còn thiếu vế metric (SRS/arch không đặt tên metric). Đường `NeedsReview` ghi `SourceEntityId` = id địa chỉ thô vừa tạo, không phải id
   bên gọi gửi (`D-96` (1)) — rà lại khi có bên gọi kiểu đơn hàng.
7. Đầu vào 2 cấp qua HTTP: thêm `int? FromSchemaVersion` khi có bên gọi thật (`D-470`).
8. Nợ còn từ `N214` §5 mục 2 (map HTTP mã `03xx`), 5, 6, 7.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy trên nhánh tích hợp? | **Có** — cầu dao CI của M3 | chạy tiếp `W19-2` | tự mở PR nháp trên GitHub |
| 2 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? | **Có** | không cần ở phiên này | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |
| 3 | PII địa chỉ nằm ở 5 nơi ngoài bảng xoá được (kiểm kê ở `D-468` (3)) — chấp nhận cho release không? | **Rà trước release**, gộp vào Q21 của SRS | đã chặn audit `rawText`/`streetLine` (`D-467`) | trả lời sau `/chay-phien-code chuoi=gd3-2`; không gấp |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.**

- Hàng `W19-2`, lát `S6` (arch §7.1 + §5.5), rồi `S7`; **không** migration mới.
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
| `be` | 3 | `S4` · `S5` · vá `D-474`/`D-475` |
| `qa` | 2 | test `S4` · `S5` |
| `decider` | 2 | `D-467`…`D-473` · `D-474`, `D-475` |

Hook báo "thiếu khối JSON cuối" cho `decider` và `be` (mỗi vai 1 lần) dù báo cáo ORCH nhận được có khối JSON (giới hạn đã ghi ở
`.claude/scopes.json`). Lượt `be` làm `S4` không dùng công cụ đồ thị (tự khai). Ghi ngoài vùng: 0. Hạn mức: chưa đo.

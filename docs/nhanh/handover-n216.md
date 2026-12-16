# Handover N216 — WP-19 / hàng `W19-2` (chuỗi `gd3-2`) — XONG `S6`–`S7` của `ADDR-003`, cổng G3 xanh

> Phiên `N216` · chuỗi `gd3-2` · WP-19 · hàng `W19-2` (`loai=code`, bước `F3 BE`) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596`) · ngày 11/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | build **0 error**, 8 warning · unit **2884/2884** · hook **49/49** · link PASS · probe cổng tài liệu WP-19 exit 0 | — |
| `S6` job soát lại + 2→3 | `AddressRenormalizeJob`, handler ETO, worker lưới quét + job A4 (mặc định tắt), `ToThreeLevelAsync`, 3 setting, metric `address_renormalize_required_total` · unit **2895** · integration **336** | `6533306` |
| `S7` biên HTTP | map HTTP mã `03xx` + `Messaging:0003`; controller `/api/v1/address-normalization` (8 route); `GetReviewWardsAsync`; `schema.d.ts` + `openapi.v1.json` (82 → 90 path, chỉ thêm) | `080e7cb` `f2af2cb` `256ad96` |
| Negative control `S6` | `NC-1`…`NC-17` đỏ → khôi phục xanh (`qa`, `negative-control.ps1`; bằng chứng `docs/tests/ADDR-003-testplan.md`) | — |
| Negative control `S7` | `S7-NC-1`…`S7-NC-12` đỏ → khôi phục xanh; `S7-NC-7` chỉ đỏ ở unit (HTTP tương đương vì app service giữ quyền riêng) | — |
| **Cổng G3** | `pwsh -File tools/kiem-tat-ca.ps1` **exit 0** trên worktree sạch tại `256ad96` (đã dọn): unit **2900/2900** · integration **350/350** · DB **25/25** · test cổng **76/76**; bước ngân sách bundle bị bỏ qua trên Windows (`D-335`) | — |
| `D-438` quanh cổng | `kiem-db.ps1` trước exit 0 → bật cờ đổi mật khẩu của admin → cổng exit 0 → `kiem-db.ps1` sau exit 0 (cờ để `true`) | — |

## 2. Chưa xong / cắt giữa

Hàng `W19-2` xong. Không có tệp dở, không stash, không phần đỏ.

## 3. Migration đã áp

Không có. `S6`/`S7` không đổi schema.

## 4. Quyết định mới

Cả bảy **TẠM CHỐT (DEC)**; `check-agent-artifact.ps1 -Kind decision` DAT. **0** `D-xx` người chốt.

| D-xx | Nội dung ngắn |
|---|---|
| `D-476` | dòng soát lại ghi `MappingImportId` = lô của dòng ánh xạ sinh ứng viên (ca thường = lô đang soát) |
| `D-477` | review đang chờ chỉ bị thay khi tập ứng viên đổi hoặc ứng viên đến từ lô khác |
| `D-478` | `ToThreeLevelAsync`: chỉ bộ đủ 3 mã; `AddressId` trả về luôn là id được hỏi |
| `D-479` | metric ghim 39 → 40 là cập nhật hợp lệ; `ba` thêm dòng `XC-005` |
| `D-480` | `eCommerce:Messaging:0003` → HTTP 400 |
| `D-481` | `eCommerce:Address:0006` giữ 400; `ba` sửa SRS đang ghi 422 |
| `D-482` | mở `/api/v1/address-normalization` (không có `normalize`) + op `review-wards` |

## 5. Nợ / rủi ro

1. **Sửa tài liệu `ADDR-003`** (trước `dong-wp`, chủ `ba` + `arch`; **nên làm trước `W19-3`** để `fe` đọc đúng):
   - nợ của `N215` §5 mục 1: danh sách (a)–(g) trong `D-464` + `D-465`…`D-475`;
   - `D-476`/`D-477` (SRS §3.1 hàng 7, TC-38/41/44), `D-478` (A3, §6.1, TC-09; arch §5.2), `D-480`/`D-481` (SRS §6.3, §12),
     `D-482` (SRS §6.2/§6.3/§10.1, arch §3.2/§7.2; kiểu trả thật của `review-wards` là `ReviewWardDto[]`, không phải `AdministrativeUnitDto[]`);
   - arch §3.2 route `candidates` bên `/api/app` có tham số trên path; arch §3.3 `Normalization.*` side `Both`;
   - mục "Trạng thái triển khai" cuối SRS **chưa có `S6`/`S7`** (bản `be` viết bị hàng rào chặn vì chèn dòng phía trên heading, ORCH đã khôi phục tệp);
   - rồi DOCREV kiểm nhanh, `decider` gia hạn `D-463`.
2. **`XC-005` §5.1** thiếu 4 dòng metric (`D-479`: 1 của `ADDR-003`, 3 `address_catalog_*` của WP-18). **Bảng `XC-002` §6** lệch số mã so với `MessagingErrorCodes.cs` (`D-480`, sau WP-19). Chủ: `ba`.
3. **Trước khi bật cờ job A4** (`qa` quan sát khi đọc code, chưa có test): job chọn cả địa chỉ thô đã có dòng `Normalized` nhưng vẫn `ChuaChuanHoa`. A4 và bước tìm địa chỉ đọc toàn bộ id, chưa phân trang; thời gian handler với lô lớn chưa đo (`qa` `W19-4`).
4. `docs/tests/ADDR-003-testplan.md` mới phủ `S6`/`S7` (BR **7/17**; `check-agent-artifact -Kind testplan -Srs` chưa đạt) — `W19-4` lập bảng đủ.
5. **`pnpm build` chưa xác nhận được trên Windows** (`EPERM` symlink standalone, `D-335`) — cần CI Linux.
6. Integration toàn bộ nay ~**11 phút**, vượt trần 600 giây của một lệnh shell ⇒ vai phải chạy nền hoặc chia hai nửa không giao nhau.
7. Còn nguyên nợ `N215` §5 mục 4 (audit toàn hệ thống, `D-475`, chặn release), 5 (khoá idempotency hết hạn), 6 (`BR-07` vế metric đã có tên ở `S6`, vế ghi `SourceEntityId` còn), 7.
8. Thư mục `D:/Projects/Tools/eCommerce-g6-n124` là worktree cũ của phiên trước, phiên này không đụng.

**Chờ người** (không chặn việc đang làm; chuyển nguyên từ `N215`):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy trên nhánh tích hợp? | **Có** — cầu dao CI của M3, và là chỗ xác nhận `pnpm build` | xong `W19-2` | tự mở PR nháp trên GitHub |
| 2 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? | **Có** | không cần ở phiên này | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |
| 3 | PII địa chỉ nằm ở 5 nơi ngoài bảng xoá được (`D-468` (3)) — chấp nhận cho release không? | **Rà trước release**, gộp vào Q21 của SRS | đã chặn audit `rawText`/`streetLine` (`D-467`) | trả lời sau `/chay-phien-code chuoi=gd3-2`; không gấp |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.**

- Hàng `W19-3` (`F3 FE`): màn hình theo arch §7.2, gọi **`/api/v1/address-normalization/*`** (`D-482`), type từ `schema.d.ts`; ô chọn xã cho ứng viên cấp tỉnh lấy từ `review-wards`.
- Trước khi giao `fe`: `ba`/`arch` trả nợ tài liệu §5 mục 1 (ít nhất phần `D-482` và `D-478`).
- `fe` nhớ: khi job soát lại bật, review cũ bị thay sau lô mới ⇒ `confirm` có thể trả `0103` — tải lại hàng đợi.

```text
Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-chuan-hoa-dia-chi`: đã push (nguồn sự thật `git log -1`).
- `tich-hop/gd3-2`: không đổi (`1bd9596`) — chỉ đẩy vào ở `dong-wp`.
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt gọi (kể cả gọi tiếp) | Ghi chú |
|---|---:|---|
| `be` | 6 | `S6` · khôi phục mục trạng thái · `D-478` · `S7` · `D-480` · `D-482` |
| `qa` | 4 | test + negative control `S6` và `S7` |
| `fe` | 2 | sinh lại `schema.d.ts` / `openapi.v1.json` |
| `decider` | 4 | `D-476`…`D-482` |

Ghi ngoài vùng: **2** cảnh báo, cùng một tệp SRS do `be` — cả hai lần đã `git restore`, không lọt vào commit. Cảnh báo "thiếu khối JSON cuối" lặp lại
dù báo cáo ORCH nhận được có khối JSON (giới hạn đã ghi ở `.claude/scopes.json`). `qa` không dùng công cụ đồ thị (tự khai). Hạn mức: chưa đo.

# Handover N217 — WP-19 / hàng `W19-3` (chuỗi `gd3-2`) — XONG màn FE của `ADDR-003`, cổng G3 xanh

> Phiên `N217` · chuỗi `gd3-2` · WP-19 · hàng `W19-3` (`loai=code`, bước `F3 FE`) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596`) · ngày 11/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | build **0 error**, 8 warning · unit **2900/2900** · hook **49/49** · link PASS · probe cổng tài liệu WP-19 exit 0 · FE lint 0, typecheck 0, test **202/202** | — |
| Trả nợ tài liệu trước khi dựng màn | SRS + arch `ADDR-003` đồng bộ `D-464`…`D-483`; `XC-005` §5.1 đủ 40 metric; DOCREV hai tệp **DOC-OK** (0 P1, 0 P2; SRS 28 P3, arch 2 P3) | `49ca9d3` `5a5b260` `f79e369` `a86267a` |
| BE theo `D-483` | `AddressReviewDto.TrangThaiDiaChiNguon` + `CanNhapSoNhaDuong`; hàm dùng chung với guard `0105`; 0 migration | `4a616d4` |
| Test `D-483` + negative control | unit **2900 → 2904** · `AddressNormalizationTests` **95 → 101** · `D483-NC-1…3` đỏ → xanh | `78f2e3f` |
| Màn FE | `/{business}/address/review` (SRS §10.1) · `/{business}/address/mapping` (§10.3); `openapi.v1.json` + `schema.d.ts` thêm đúng 9 dòng; test **202 → 221** · i18n vi = en = 1845 khoá | `c74bc5e` |
| Negative control FE | `FE-NC-1` (bắt buộc số nhà), `FE-NC-2` (gửi `streetLine` khi ô ẩn) đỏ → xanh (`docs/tests/ADDR-003-testplan.md`) | `68595b5` |
| **Cổng G3** | `pwsh -File tools/kiem-tat-ca.ps1` **exit 0** trên worktree sạch tại `c74bc5e` (đã dọn): unit **2904/2904** · integration **356/356** · DB **25/25** · test cổng **76/76**; ngân sách bundle bị bỏ qua trên Windows (`D-335`); `kiem-db.ps1` trước/sau exit 0 | — |

Sau `c74bc5e` chỉ có commit tài liệu và testplan (không đổi mã).

## 2. Chưa xong / cắt giữa

Hàng `W19-3` xong. Không có tệp dở, không stash, không phần đỏ.

## 3. Migration đã áp

Không có. Phiên này không đổi schema.

## 4. Quyết định mới

Cả hai **TẠM CHỐT (DEC)**; `check-agent-artifact.ps1 -Kind decision` exit 0. **0** `D-xx` người chốt.

| D-xx | Nội dung ngắn |
|---|---|
| `D-483` | `AddressReviewDto` thêm trạng thái địa chỉ nguồn + cờ bắt buộc số nhà (đóng `ADDR-003-Q29`) |
| `D-484` | gia hạn tạm duyệt `D-463` sang bản SRS + arch `f79e369`; dòng 3 biên bản tạm duyệt đợt A đã cập nhật |

## 5. Nợ / rủi ro

1. **`pnpm build` đỏ trên Windows** (`EPERM` symlink standalone, `D-335`): compile, kiểm kiểu và sinh trang qua. Chủ: CI Linux (`W19-5`).
2. **Hai màn chưa mở thử trên trình duyệt với Host thật, chưa chạy Playwright.** Chủ: `qa` (`W19-4`).
3. **Ảnh visual có thể lệch** vì menu thêm nhóm "Địa chỉ" (2 mục). Ảnh chỉ đo được trên Linux. Chủ: `W19-5` (G6).
4. Menu "Nạp file ánh xạ" gắn quyền `Addresses.Mapping.View`: người chỉ có `UnitMapping.Import` phải vào bằng URL (DOCREV P3). Chủ: `fe`/`ba`.
5. **Diff FE ~2.500 dòng**, vượt mức ~600 dòng một PR; chuỗi không mở PR mỗi phiên, `rev` (`W19-4`) nên chia lượt đọc.
6. **`kiem-openapi-drift.ps1` không chạy được trên máy này**: Windows đang giữ dải cổng 54205–54304, script ghim cứng 54275. `fe` sinh spec qua cổng 5275; nửa rẻ của kiểm drift trong cổng G3 xanh. Chủ: `ops` (thêm tham số cổng) hoặc khởi động lại máy.
7. `docs/tests/ADDR-003-testplan.md` còn thiếu `BR-02/03/05/08/15` (`check-agent-artifact -Kind testplan` chưa đạt) — `W19-4`.
8. `XC-005` còn ghi `ChuaCoNoiPhat` cho các metric `promotion_voucher_*` dù code đã có điểm phát. Chủ: `ba`.
9. 28 P3 SRS + 2 P3 arch: sửa hoặc ghi nợ có chủ trước `dong-wp` (điều kiện của `D-484`).
10. Còn nguyên nợ `N216` §5: `XC-002` §6 lệch mã lỗi; điều kiện trước khi bật cờ job A4; audit toàn hệ thống (`D-475`, chặn release).
11. `D:/Projects/Tools/eCommerce-g6-n124` là worktree cũ của phiên trước, phiên này không đụng.

**Chờ người** (không chặn việc đang làm; chuyển nguyên từ `N216`):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy trên nhánh tích hợp? | **Có** — cầu dao CI của M3, và là chỗ xác nhận `pnpm build` | xong `W19-3` | tự mở PR nháp trên GitHub |
| 2 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? | **Có** — phiên `W19-5` nhiều khả năng cần (nợ §5 mục 3) | không cần ở phiên này | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |
| 3 | PII địa chỉ nằm ở 5 nơi ngoài bảng xoá được (`D-468` (3)) — chấp nhận cho release không? | **Rà trước release**, gộp vào Q21 của SRS | đã chặn audit `rawText`/`streetLine` | trả lời sau `/chay-phien-code chuoi=gd3-2`; không gấp |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.**

- Hàng `W19-4`: `qa` lập bảng phủ đủ 17 BR + negative control, probe HTTP thật và mở hai màn bằng Playwright; sau đó `rev` review `git diff tich-hop/gd3-2...HEAD`, chia lượt (BE / FE) vì diff lớn.
- Integration toàn bộ mất ~18 phút trong cổng: vai chạy theo `--filter` hoặc chạy nền.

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
| `ba` | 3 | lượt đầu chạm trần 80 turn, gọi tiếp để lấy báo cáo |
| `be` | 1 | `D-483`; không được ghi `test/**` nên `qa` áp test |
| `qa` | 1 | test + negative control `D-483` |
| `fe` | 1 | hai màn + sinh lại hợp đồng |
| `arch` | 1 | đồng bộ `ADDR-003-arch.md` |
| `docrev` | 1 | hai tệp `DOC-OK` |
| `decider` | 2 | `D-483`, `D-484` |

Ghi ngoài vùng: **1** cảnh báo (`be` sinh `openapi.v1.json` + `schema.d.ts`), đã `git restore`, `fe` sinh lại đúng vùng. Cảnh báo "thiếu khối JSON cuối"
lặp lại dù báo cáo ORCH nhận được có khối JSON. Hạn mức: chưa đo.

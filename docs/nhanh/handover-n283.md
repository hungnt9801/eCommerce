# Handover N283 — chuỗi `gd3-3` / hàng `T-n` — XONG: nhận biên bản ký 5 mã, ghi `D-596`…`D-621`, WP-29 chuyển sang chuỗi sau, thêm hàng `W32-n`

> Phiên `N283` · chuỗi `gd3-3` · hàng `T-n` (loại `nguoi`, ORCH + `decider`) · nhánh `tich-hop/gd3-3` · ngày 22/12/2026.
> Thuần tài liệu: 0 `.cs`, 0 migration, 0 sửa `.github/**`. Nhánh WP của hàng `T-n` chính là nhánh tích hợp.

## 1. Đã xong — việc + số đo

Phiên thuần tài liệu nên build và test .NET **bỏ qua có lý do** ("WP thuần tài liệu", không đổi `.cs`).

| Lệnh | Exit | Số đo |
|---|---|---|
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối, 0 lỗi |
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên và sau khi sửa) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | DẠT (230 dòng DEC; `-Id D-620` cũng DẠT) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | xem §7 | ghi ở commit đóng |

Việc đã làm:

| Việc | Kết quả |
|---|---|
| Nhận biên bản `docs/bien-ban-duyet-gd3-3-2026-12-22.md` | Tệp tồn tại; 5 mã `SHP-003`, `SAL-006`, `REP-002`, `REP-003`, `ACC-001` ghi "Đã duyệt" (NTH, 22/12/2026); `REC-003` **chưa ký** |
| `decider` ghi câu trả lời thành `D-xx` người chốt | 25 dòng `D-596`…`D-620` (bảng ánh xạ ở §4) |
| `W29-n` | `PH blocked` — chưa có file bảng kê COD thật (R3-4); WP-29 sang chuỗi sau (`D-620`) |
| Hàng mới `W32-n` (người ký lại `SHP-002`) | Thêm vào registry + bảng; `W32-2` phụ thuộc thêm `W32-n`; nội dung `W32-1` bổ sung việc BA sửa `SHP-002` (`D-610`) |
| `T-n` | `PH done` với bằng chứng là biên bản + dải `D-596`…`D-620` |

## 2. Chưa xong / cắt giữa

Không có việc dở. Việc đã được giao cho các hàng sau (đã ghi vào `D-xx`):

- `W28-1`: BA sửa guard §3.2 #1 + `BR-007` + thêm 1 ca `TC-43` của `SHP-003` (`D-599`, K4 = (b)).
- `W30-1`: CR hẹp của `SAL-003` (miễn trục Reconciliation khỏi guard `Order.cs:612`; nhãn `Delivered` + `ReturnRejected` ⇒ "Thành công") (`D-609`).
- `W32-1`: BA sửa `SHP-002` (cột `ShpShipments.ProviderDeliveredAtUtc` + cổng đọc, `D-567` (5)) + DOCREV; sau đó **người ký lại** ở `W32-n` trước `W32-2` (`D-610`).
- `W33-1`: sửa P2 vòng 7 của `REP-003` (`RepRunLog` "chạy tiếp") (`D-611`).
- `W34-1`: sửa P2 vòng 3 của `ACC-001` (mã lỗi E5 `409`) (`D-612`); K6 có thể buộc BA sửa `LOY-001` (`D-616`) ⇒ người ký lại phần sửa.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`).

## 4. Quyết định mới

Toàn bộ là **người chốt** (`ĐÃ CHỐT (người, biên bản gd3-3 22/12/2026)`); không có `D-xx` TẠM CHỐT của DEC.

| Câu | D-xx |
|---|---|
| `SHP-003` K1 … K13 | `D-596` … `D-608` (K4 = `D-599`, K6 = `D-601`) |
| `SAL-006` Q17 | `D-609` |
| `REP-002` X1 | `D-610` |
| `REP-003` Q7 + `ACC-001` K5 (một dòng chung) | `D-611` |
| `ACC-001` K1, K2, K3, K4, K6, K7, K8, K9 | `D-612` … `D-619` |
| `W29-n` (`REC-003` không ký, WP-29 sang chuỗi sau) | `D-620` |
| Đóng chuỗi sớm ở WP-34: `G3-n` phụ thuộc `W34-5`, hàng WP-29 chuyển khỏi bảng (người trả lời "làm theo khuyến nghị") | `D-621` |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | ~~`G3-n` phụ thuộc `W29-5`~~ — **đã xử lý cùng phiên (`D-621`, người chọn cách (i))**: `G3-n` phụ thuộc `W34-5`; `W29-n`, `W29-1`…`W29-5` chuyển khỏi bảng `gd3-3` (nội dung giữ ở `docs/agents/bang-phien-gd3-3.md` §4). Chuỗi đóng ở WP-34 | xong |
| 2 | Điều kiện còn giữ trước **release**: kế toán duyệt lô M4 `D-562`…`D-590`; `Q1`–`Q4`, `Q9` của `SHP-003` chờ nhà cung cấp (R3-1, R3-2, R3-4); số hiệu tài khoản Nợ/Có (`ACC-001` K2), 1 file mẫu nhập của phần mềm kế toán (K3), biên bản nhập thử thật (K7). API production cấm | người + kế toán |
| 3 | `D-601` (K6 = (c)): `decider` hiểu là cấu hình tenant (Setting); nếu muốn hệ thống tự đếm số người giữ quyền duyệt thì là đổi thiết kế ⇒ hỏi lại `decider` ở `W28-1` | `W28-1` |
| 4 | `D-609`: biên bản không nêu phải ký lại `SAL-003`; ghi là CR hẹp nằm trong chữ ký. DOCREV thấy CR vượt hai điểm đã nêu ⇒ chuyển người | `W30-1` |
| 5 | `D-616`: `LOY-001` đã duyệt ngày 16/12/2026 (biên bản `gd3-2`); nếu K6 buộc sửa `LOY-001` thì phải thêm bước người ký lại trước khi code `W34-2` | `W34-1` |
| 6 | PR gộp `tich-hop/gd3-3` → `main` còn đỏ ở các WP chưa xong — có chủ đích (`D-591` (5)) | người · `G3-n` |

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | ~~Chuỗi `gd3-3` đóng thế nào khi WP-29 sang chuỗi sau?~~ | **Đã trả lời: cách (i)** — `D-621` | Đã sửa registry + bảng (xem nợ #1) |
| 2 | Bao giờ có file bảng kê COD thật GHN/GHTK (đã che dữ liệu cá nhân) cho `REC-003`? | Cung cấp vào thư mục ngoài repo + đường dẫn khi có; mở chuỗi sau cho WP-29 lúc đó | Không có việc cho máy; hàng đã nằm ở `bang-phien-gd3-3.md` §4 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `T-n` → mở `W28-1` (WP-28 `SHP-003`, F0–F2b).**

- `PH next` trả `W28-1`. Điều kiện vào: `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` exit 0.
- Ở `W28-1` BA sửa guard §3.2 #1 + `BR-007` + `TC-43` (`D-599`) rồi DOCREV.
- Thứ tự còn lại: WP-30 → WP-32 (có `W32-n` chờ người) → WP-33 → WP-34, rồi `G3-n` (người). WP-29 đã rời chuỗi (`D-621`).

Khối câu mở phiên (đúng một):

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`tich-hop/gd3-3`; mã cuối: xem `git log -1` (commit đóng `N283`). Chưa push ở thời điểm viết; không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `decider` | 1 | ghi `D-596`…`D-620`, kiểm `check-agent-artifact` DẠT |
| `ba` · `docrev` · `arch` · `be` · `fe` · `qa` · `rev` · `ops` | 0 | không thuộc hàng |

Cảnh báo ghi ngoài vùng: 0. Hạn mức `/usage`: chưa đo.

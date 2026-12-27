# Handover N317 — chuỗi `gd3-3` / hàng `W32-3` — `WP-32` FE: màn lãi gộp (`D-716`)

> Phiên `N317` · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 28/12/2026. Hàng đóng theo `D-716`: **chưa có G6**, run CI của phiên **đỏ** ở bước 27 (so ảnh).

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`e9a288b7`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6546/6546 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-32` | exit 0 |
| `pnpm lint` · `pnpm typecheck` · `pnpm test` (`apps/admin-web`) | exit 0 (1 warning cũ) · exit 0 · 579/579 |

Commit `bc322504`:

- Vùng lãi gộp trên màn Báo cáo doanh thu (`REP-002` §10, `REP-002-arch` §9.2), chỉ tải khi có `eCommerce.Reports.GrossMargin`, loading và lỗi riêng.
- Tổng kỳ, bảng theo ngày/tháng, cầu nối, bảng SKU có lọc và phân trang, các cờ dữ liệu, nhãn thiếu phí, CSV lãi gộp (bỏ cột lãi gộp khi thiếu giá vốn).
- Vùng doanh thu thêm dòng độ tươi (`asOfUtc`), cảnh báo số cũ theo `isStale`, nhãn *tạm tính*; bỏ câu định nghĩa tiền do FE tự viết.
- Sửa hai chuỗi cũ đã sai: nhịp "mỗi 15 phút" (vi, en) và "documents created after 17:00 UTC" (en).
- Không đổi `schema.d.ts`, không đổi backend.

Số đo sau cùng:

| Phép | Cục bộ (Windows) | CI run `52169248518` (`bc322504`, `-DayDu`, Linux, DB sạch) |
|---|---|---|
| Build .NET | không đo lại (0 tệp `.cs` đổi) | 0 error, 7 warning |
| Unit | — | 6546/6546 |
| Integration | — | 1260/1260, 0 skip |
| Bất biến DB | không chạy | 25/25 |
| Vitest | 603/603 (thêm 24) | 603/603 |
| `lint` · `typecheck` · `check:i18n` · `gen:api` | đạt · đạt · đạt · không đổi schema | đạt |
| `pnpm build` | exit 1, `EPERM symlink` (`D-335`) | đạt |
| E2E | — | 173/173 · Playwright 8/8 (`TC-23` đạt) |
| Bước 27 (so ảnh) | — | **đỏ**: 93 đạt, 1 trượt (`#19 report/revenue`, 129075 pixel, tỉ lệ 0,10) |
| Exit | — | **1** |

`kiem-tat-ca.ps1` cục bộ **chưa chạy**: DB dev làm bước 14 đỏ (nợ cũ, handover N316). Diff của `bc322504` khoảng 920 dòng (test 321, i18n khoảng 110), vượt mức ~600.

Đối chứng âm trên bản đã commit (`tools/agents/negative-control.ps1`, đỏ → khôi phục xanh, log đỏ đều là ca test trượt):

| Mã | Đột biến | Ca trượt |
|---|---|---|
| `NC-FE-1` | luôn dựng vùng lãi gộp dù không có quyền | 1 |
| `NC-FE-2` | `daTongHop = false` vẫn dựng số | 1 |
| `NC-FE-3` | tỷ lệ `null` hiện thành số | 1 |
| `NC-FE-4` | CSV giữ cột lãi gộp khi thiếu giá vốn | 1 |
| `NC-FE-5` | luôn hiện cảnh báo thiếu phí | 2 |

## 2. Chưa xong / cắt giữa

Không có gì đang dở trong `W32-3`. `WP-32` còn `W32-4` (QA, REV), `W32-5` (đóng WP, G6).

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `TẠM CHỐT (DEC)` | `D-716` đóng `W32-3` bằng bước 1–15 của run CI `52169248518`; việc sửa ảnh `#19` kéo từ `W32-5` về `W32-4`; commit sau `bc322504` chỉ chạm `docs/**` và `agents/state/**` |

## 5. Nợ / rủi ro

### Chờ người

Phiên này không thêm câu mới. Sáu câu của [handover N316](handover-n316.md) §5 còn nguyên:

| # | Câu | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | Ký lại `REP-002` v0.22 và `REP-001` v0.9 ([gói ký](../inbox/REP-002-cho-nguoi-ky.md)) | Ký bằng một biên bản bổ sung | release, merge `main` |
| 2 | Hai `Warning` mỗi lượt cho mỗi tenant: số đơn bằng 0 thì có cho bỏ dòng log không? | Cho bỏ | bật cờ ở production |
| 3 | `D-703`: kiểm điều kiện bật cờ ở đâu? | Ở môi trường bật cờ, production kiểm lại ngay sau khi bật | bật cờ ở production |
| 4 | `D-698` (kế toán): mốc ghi doanh thu cho đơn không có vận đơn | chưa có | bật cờ, release |
| 5 | `D-702`: số WP và thứ tự của WP nối "đơn → vận đơn" | đặt ngay sau `WP-32`…`WP-34` | bật cờ ở production |
| 6 | Production phải đặt `Reporting__DonHangTheoMocGiao=false` **trước** khi triển khai Host | Ghi vào tài liệu triển khai và người đặt biến | triển khai |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Ảnh `#19`, làm một commit riêng theo `D-716` (4): mở expected, actual, diff trong container Linux (`D-405`) và ghi chỗ khác vào testplan **trước**; mask `[data-testid="report-freshness"]`; khẳng định cảnh báo số cũ vắng mặt trước khi chụp; chỉ sinh lại `19-report-revenue.png`. Nguyên nhân đỏ mới là **nghi do màn đổi**, chưa ai mở ảnh | `qa` · `W32-4` |
| 2 | Chưa ai xem vùng lãi gộp trên trình duyệt với Host thật; kiểm cả khi có và không có quyền (`D-716` (5)) | `qa` · `W32-4` |
| 3 | Đọc diff `bc322504` theo ít nhất hai lát | `rev` · `W32-4` |
| 4 | `REP-002-arch` §9.2 dòng "Test" ghi phần ảnh làm ở `W32-4`; SRS `REP-002` §10 và "Trạng thái triển khai" còn ghi lãi gộp ⬜ | `ba` · `W32-4` |
| 5 | Test mới chạy `environment: node` (không DOM) nên không phủ thao tác bấm; nằm ở `apps/admin-web/lib/` vì vai `fe` không ghi được `test/**` | `qa` · `W32-4` |
| 6 | SRS §10 ghi hướng dẫn chạy tổng hợp "nếu có quyền"; khối *chưa tổng hợp* cũ của vùng doanh thu hiện cho mọi người | `ba` · khi tiện |
| 7 | Vùng lãi gộp chỉ hiện khi `/revenue` tải được (độ tươi và định nghĩa tiền lấy từ đó) | `rev` · `W32-4` |
| 8 | `TC-23` đạt ở run này nhưng chưa có nguyên nhân: nợ của `D-715` ①(4) giữ nguyên | `qa` · `W32-4` |
| 9 | Nợ số 3, 4, 5, 7, 8, 9, 10, 11 của [handover N316](handover-n316.md) §5 | như cũ |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-32 → mở lại WP-32, hàng `W32-4` (QA, REV).**

- Testplan `REP-002`, E2E, probe HTTP thật, rồi `rev`; ảnh `#19` theo nợ 1.
- `W32-5` dispatch `-DayDu` chỉ sau khi nợ 1 xong (`D-716` (7)).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đã đẩy lên `origin` (SHA: `git log -1`). Code ở `bc322504`; sau đó chỉ có `docs/**` và `agents/state/**`. Chưa đưa vào `tich-hop/gd3-3`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `fe` | 2 | một lượt gọi + một lượt gọi tiếp |
| `decider` | 1 | `D-716` |

Không có cảnh báo ghi ngoài vùng trong phiên. Hạn mức `/usage`: chưa đo.

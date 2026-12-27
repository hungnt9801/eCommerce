# Handover N316 — chuỗi `gd3-3` / hàng `W32-2` — `WP-32` BE xong (`D-711`…`D-714`, lát `2e`)

> Phiên `N316` · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 28/12/2026. Hàng đóng theo `D-715`: **chưa có G6**, run CI của phiên **đỏ** ở bước 26.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`c4979d80`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6463/6463 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-32` | exit 0 |

Việc:

| Commit | Nội dung |
|---|---|
| `46f9387d` | Tài liệu cho `D-711`, `D-712`, `D-713`; docreview vòng 13 `DOC-OK` |
| `1274be22` | Lượt tự động luôn gồm ngày của mốc; mốc chỉ tiến khi khoảng phủ ngày đó; chặn chốt kỳ có ngày cuối từ hôm nay trở đi (`Reports:0002`) |
| `7d64970c` | Lát `2e`: `GET /api/v1/reports/gross-margin`, `GET /api/v1/reports/data-quality`, quyền `eCommerce.Reports.GrossMargin`, mã `Reports:0018`, hai trường log còn thiếu |
| `957f3d94` | `openapi.v1.json`, `schema.d.ts` sinh lại (133 → 135 path) |
| `2ef13fa4` | [`REP-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.22, [`REP-002-arch`](../features/reporting/REP-002-arch.md) v0.10 theo `D-714`; [docreview vòng 14](../reviews/REP-002-docreview.md) `DOC-OK` (P1 0 · P2 0 · P3 4) |

Ca đỏ trước khi sửa `D-711`/`D-712`: unit 19, integration 6.

Số đo cuối (ORCH đọc từ log):

| Phép | Cục bộ (`957f3d94`, không `-DayDu`) | CI run `52163337618` (`2ef13fa4`, `-DayDu`, DB sạch) |
|---|---|---|
| Build | 0 error, 7 warning | 0 error, 7 warning |
| Unit | 6546/6546 | 6546/6546 |
| Integration | 1260/1260, 0 skip | 1260/1260, 0 skip |
| Vitest | 579/579 | 579/579 |
| Bất biến DB (bước 14) | **đỏ** 24/25 (nợ DB dev) | 25/25 |
| Bước 15 (test cho cổng) | không chạy | đạt |
| Bước 16–25 | không thuộc cổng này | đạt |
| Bước 26 (E2E Playwright) | — | **đỏ**: 54 ca đạt, `TC-23` lượt 2 trượt |
| Bước 27 (so ảnh) | — | **chưa chạy** |
| Exit | 1 | 1 |

Đối chứng âm trên bản đã commit (`tools/agents/negative-control.ps1`, đỏ → khôi phục xanh, log đỏ đều là test trượt):

| Mã | Đột biến |
|---|---|
| `NC-711-1` | khoảng tự động bỏ ngày của mốc |
| `NC-711-2` | luật liền mốc trở về `mốc + 1` |
| `NC-712-1` | bỏ lời gọi chặn chốt kỳ chưa kết thúc |
| `NC-712-2` | lấy ngày UTC thay ngày Việt Nam |
| `NC-2e-1` | lọc giá vốn theo SKU trước khi tính tổng kỳ |
| `NC-2e-2` | làm tròn giá vốn ở tổng |
| `NC-2e-3` | phí trống coi là `0` |
| `NC-2e-4` | bỏ quyền `GrossMargin` ở controller |
| `NC-2e-5` | bỏ quyền `GrossMargin` ở app service |

`npm --prefix tools run check:mermaid`: 215 khối, 0 lỗi.

## 2. Chưa xong / cắt giữa

Không có gì đang dở trong `W32-2`. `WP-32` còn `W32-3` (FE), `W32-4` (QA, REV), `W32-5` (đóng WP, G6).

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `TẠM CHỐT (DEC)` | `D-713` chốt kỳ khi mốc còn chậm: chỉ runbook; `POST /aggregate` chỉ có `denNgay` giữ nguyên hành vi |
| `TẠM CHỐT (DEC)` | `D-714` lãi gộp lọc SKU: tổng kỳ tính trên mọi SKU; cầu nối khớp 0 đồng; nhận `TuNgay`, `DenNgay`, `DaTongHop` |
| `TẠM CHỐT (DEC)` | `D-715` đóng `W32-2` bằng bước 1–15 của run CI `52163337618`, không chạy lại |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | Ký lại `REP-002` v0.22 và `REP-001` v0.9: `D-711`, `D-712`, `D-714` đổi chữ đã ký. `W32-n` đã ✅ nên chưa hàng nào nhận việc này. Gói ở [`REP-002-cho-nguoi-ky.md`](../inbox/REP-002-cho-nguoi-ky.md) | Ký bằng một biên bản bổ sung | release, merge `main` |
| 2 | Hai `Warning` mỗi lượt cho mỗi tenant: số đơn bằng 0 thì có cho bỏ dòng log không? | Cho bỏ | bật cờ ở production |
| 3 | `D-703`: kiểm điều kiện bật cờ ở đâu? | Ở môi trường bật cờ; production kiểm lại ngay sau khi bật | bật cờ ở production |
| 4 | `D-698` (kế toán): mốc ghi doanh thu cho đơn không có vận đơn | chưa có | bật cờ, release |
| 5 | `D-702`: số WP và thứ tự của WP nối "đơn → vận đơn" | đặt ngay sau `WP-32`…`WP-34` | bật cờ ở production |
| 6 | Production phải đặt `Reporting__DonHangTheoMocGiao=false` **trước** khi triển khai Host | Ghi vào tài liệu triển khai (`ops`) và người đặt biến | triển khai |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `TC-23` lượt 2 treo đọc 1/71 phản hồi trên CI: tái hiện hoặc chỉ ra nguyên nhân rồi mới sửa, giữ các điều cấm của `D-649`; không tìm ra thì gọi `decider` trước khi dispatch G6 (`D-715`) | `qa` · đầu `W32-4` |
| 2 | Bước 27 (so ảnh) chưa đo; ảnh `19-report-revenue` có thể đỏ vì câu `DinhNghiaTien` đổi | `qa` · `W32-5` |
| 3 | `D-713`: xét lại việc chặn bằng code khi chốt kỳ (mốc trống và mốc chậm) | `arch` · trước khi bật cờ |
| 4 | Docreview vòng 14, 4 `P3`: nhãn "(kế hoạch)", số dòng trích lệch, đầu vào `GetDataQualityAsync`, tài liệu triển khai | `ba` · `W32-4` |
| 5 | [`REP-001-deploy.md`](../ops/REP-001-deploy.md) còn bảo đặt `Reporting:NhipJobPhut`, khoá không còn được đọc | `ops` · `W32-5` |
| 6 | Màn: nhãn "tổng của mọi SKU" khi lọc SKU; `daTongHop = false` thì không hiện `0` (API vẫn trả `0` cho giá vốn, lãi gộp); `asOfUtc`/`isStale`; kiểm `reports.revenue.moneyDefinitionNote` | `fe` · `W32-3` |
| 7 | `Subtotal` hoá đơn quầy làm tròn ở tổng, báo cáo cộng dòng đã làm tròn: có thể lệch 0,01 (hành vi từ `WP-08`, `D-714`) | `ba` Sales · khi tiện |
| 8 | Chưa có testplan `REP-002`; `W32-2` chưa qua `rev`; `TC-94 (b)` cặp gọi tay mới phủ ở hàm thuần | `qa`, `rev` · `W32-4` |
| 9 | Lint: `apps/admin-web/e2e/tests/08-xuat-csv.spec.ts:3` còn một biến không dùng (1 warning) | `qa` · `W32-4` |
| 10 | DB dev: hai khách xoá mềm `e2e_loy_*` làm bước 14 cục bộ đỏ | người · khi cần cổng cục bộ xanh |
| 11 | Nợ `N315` còn nguyên: số 4, 5, 9, 10 của [handover N315](handover-n315.md) §5 | như cũ |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-32 → mở lại WP-32, hàng `W32-3` (FE).**

- Màn Web Admin theo `REP-002` §10 và `REP-002-arch` §9.2, kiểu lấy từ `schema.d.ts`.
- `TC-23` đỏ lại ở `W32-3` thì gọi `decider`; lập luận của `D-715` không áp sang hàng đó.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đã đẩy lên `origin` (SHA: `git log -1`). Sau `2ef13fa4` chỉ có `docs/**` và `agents/state/**` (`D-715`). Chưa đưa vào `tich-hop/gd3-3`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `arch` | 4 | một lượt gọi + ba lượt gọi tiếp |
| `be` | 3 | |
| `qa` | 3 | |
| `decider` | 3 | |
| `ba` | 2 | |
| `docrev` | 2 | |
| `fe` | 1 | chỉ sinh hợp đồng |

Cảnh báo của hàng rào: `ba` khai hai tệp trong một khoá `doc` (báo giả); `be` thiếu khối JSON ở lượt gọi tiếp. Không có cảnh báo ghi ngoài vùng. Hạn mức `/usage`: chưa đo.

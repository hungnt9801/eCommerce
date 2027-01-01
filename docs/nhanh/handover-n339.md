# Handover N339 — chuỗi `gd3-3` / hàng `W33-2` — lát `9c` **đóng trên nhánh**, trả nợ ca lát `7b`

> Phiên `N339` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 01/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`398ddfb4`): build 0 error 7 warning · unit 7295/7295 · hook test 49/49 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0.

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau code `f4ff996e`) | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests --no-build` | 7295/7295 |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, sau TC-56 xi, xii) | **1461/1461**, 0 skip, 36 phút 38 giây (+2) |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, sau ca nợ `7b`, `8dc7426f`) | **1474/1474**, 0 skip, 38 phút 2 giây (+13) |
| `tools/agents/negative-control.ps1`, lô `NC-397`…`406`, `414`, `415`, `420`…`422` | **15/15** đỏ rồi xanh |
| `tools/agents/negative-control.ps1`, lô `NC-423`…`430` | 7/8; `NC-428` không đỏ ⇒ làm ca mạnh hơn rồi chạy lại: đỏ rồi xanh |
| `GET aging` không lọc, đo lại trên `f4ff996e` (Đ1–Đ3) | mọi lượt dưới 30 s, lớn nhất **21,2 s**, máy dev đang bận; chưa có số lúc máy rảnh |
| `check-agent-artifact.ps1`: `decision` · `testplan` · `docreview` | đạt |
| `tools/kiem-tat-ca.ps1` (cổng nhẹ, cuối phiên) | **exit 1 ở bước 14** (bất biến DB dev, 24/25): `CusCustomers` còn hai khách xoá mềm. Bước 1–13 chạy qua (gồm build, unit 7295/7295, integration, mermaid, FE typecheck/test/lint/Storybook/i18n/bundle, `gen:api` không đổi). Các bước sau 14 **không chạy** |

- **Lát `9c` đóng** ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1): hai câu đọc thay cho vòng lô (`f4ff996e`), không đổi công thức, 0 migration. Đóng trên nhánh, **không** phải đạt cho release.
- **Nợ ca lát `7b` đã trả phần chính**: `TC-58` (iii), `TC-50` (i), `TC-47` (i)(ii)(iv), `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv), `IsIntraday`, `LatestRunStatus` ([testplan](../tests/REP-003-testplan.md) §33). Không ca nào đỏ vì code lệch SRS.
- Tài liệu: `rep-003` v0.31, `REP-003-arch` v0.28, [docreview](../reviews/REP-003-docreview.md) vòng 13 `DOC-OK` (0 P1, 1 P2 đã vá, 8 P3).

## 2. Chưa xong / cắt giữa

- `W33-2` còn: lát `10` (xuất tệp, `GET drift`, job dọn) → lát `8c` (`D-756` chờ người).
- Nợ ca còn lại ([testplan](../tests/REP-003-testplan.md) §33.4): `TC-47` (ii) mức log và `LockKey`, vế (iii); đột biến riêng cho `TC-42` (vi) và vế "lượt không `0011`" của `TC-41` (iii).
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có. Không chạm DB dev (đo tốc độ trên container tạm).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-764` | TẠM CHỐT (DEC) | Số đo `GET aging` lúc máy bận đủ cho điều kiện thời gian của lát `9c`; từ nay đợt tải ngoài trên 20 % tính hết hoặc loại hết |

Đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `REP-003-AQ13`: màn tuổi tồn không lọc phải dưới mấy giây? Ngưỡng 1 s không đạt (181 ngày khi ấm 3,2–3,7 s) | **Mức riêng cho màn này, ví dụ 5 s** (vẫn có lượt quá 5 s, xem `rep-003` §15.4 #18). Phương án kia: giữ 1 s, thêm index một phần (cần migration, chưa đo) | đóng `9c` theo `D-764`; chặn release |
| 2 | `D-756`: giữ ngưỡng 30 s của chốt kỳ hay nới? | **Nới lên 120 s** và bỏ `8c`. Không trả lời thì 30 s vẫn hiệu lực và `8c` được làm sau lát `10` | làm `9c` |
| 3 | `D-764`, `D-762`, `D-763`, `D-760`, `D-761`, `D-757`…`D-759`, `D-754`, `D-755`, `D-752`, `D-753`, `D-740`…`D-751` | **Chấp nhận** | đã code |
| 4 | Ký các dòng chờ ký ở `rep-003` §15.4 (gồm #18) | **Ký** | chặn merge `main`, không chặn code trên nhánh |
| 5 | Lọc báo cáo tồn theo danh mục (`REP-003-Q35`) | **Hoãn** khỏi `WP-33` | đã làm không có bộ lọc |
| 6 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? | **Cho xoá**, sau `pg_dump` | chưa đụng |
| 7 | Hook `guard-write-scope` chặn vai ghi `artifacts/<phiên>/` | **Sửa** (chỉ người sửa `.claude/**`) | `qa` dùng vùng `tools/probe-*.ps1` rồi xoá |
| 8 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`) | **Đưa ra** | không chặn |
| 9 | `D-745` (7) cần máy đo giống production; lần đo trước release gồm cả Đ4 | Cấp **trước** release | đo trên máy dev |
| 10 | `pnpm build` cục bộ đỏ vì Windows không cho tạo symlink | **Bật Developer Mode** | không đụng FE phiên này |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Lượt dữ liệu đầu tiên của tiến trình chậm bất thường (54,5 s trước đây, 18,8 s và 21,2 s lần này) chưa rõ nguyên nhân; Đ4 (365 ngày) chưa đo | `qa` · trước release |
| 2 | `ReportInventoryDailyWorker.cs` chỉ xếp theo `BusinessDate`, tenant trống có thể quét cả bảng (`arch` suy ra, chưa chạy worker) | `arch` · trước khi đóng `W33-2` |
| 3 | Màn tuổi tồn để "—" không lý do khi ảnh hôm qua chưa ghi xong (docreview #9) | `ba`, `fe` · F2b |
| 4 | Docreview vòng 13 còn P3 #7, #8, #9 | `arch`, `ba` · trước khi trình ký |
| 5 | Chưa chạy `DbMigrator` trên DB dev nên role `admin` chưa có quyền mới của lát `9a` | `be` · trước khi thử `F1` |
| 6 | `kiem-tat-ca.ps1` đỏ ở bước 14 do dữ liệu thử trên DB dev (câu chờ người #6); phiên này không ghi DB dev. Cần dọn rồi chạy lại để có cổng xanh | người cho phép → `ops` · trước khi đóng `W33-2` |
| 7 | Nợ 7, 8, 9, 10 của [handover N337](handover-n337.md) §5, chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Làm lát `10` theo `REP-003-arch` §9.1: `XlsxDonGian`, hai `POST export`, `GET drift` (tách "so" khỏi "ghi dòng lệch"), job dọn mặc định tắt; quyền `DriftInspect`, `Export`. Ước 600 dòng ⇒ một phiên riêng.
- Đổi DTO thì sinh `packages/api-client` bằng vai `fe`; `be` không có quyền ghi ở đó.
- Bộ chạy cắt phiên ở 6 giờ, mà cả bộ integration gần 40 phút: chạy tách rời sớm.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt gọi (kể cả gọi tiếp) | Ghi chú |
|---|---|---|
| `be` | 1 | gộp câu đọc `D-763` |
| `qa` | 5 | TC-56 (xi)(xii), đo lại, ca nợ `7b`, testplan |
| `decider` | 1 | `D-764` |
| `arch` | 2 | v0.27, v0.28 |
| `ba` | 2 | v0.30, v0.31 |
| `docrev` | 1 | vòng 13 |

Không có cảnh báo ghi ngoài vùng hay thiếu khối JSON trong phiên này (các cảnh báo hiện ra đầu phiên là của `N338`). Một lần hook chặn ORCH sửa testplan, đã giao `qa`. Hạn mức `/usage`: chưa đo.

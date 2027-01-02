# Handover N342 — chuỗi `gd3-3` / hàng `W33-2` — lát `8c` đã code và test; chưa đo lại NFR-013

> Phiên `N342` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 02/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`bdbece7d`): build 0 error 7 warning · unit 7320/7320 · hook test 49/49 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0.

| Lệnh (đo tại `b15e97ed`, sau đó không đổi mã) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 7343/7343, 0 skip (+23 ròng: bỏ 9 ca theo `D-768` (6), thêm 32) |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, trong `kiem-tat-ca.ps1`) | 1519/1519 (+18), 0 skip, 1518 giây |
| `tools/agents/negative-control.ps1`, `NC-486`…`NC-510` | 25/25 đỏ rồi xanh |
| `pwsh -File tools/kiem-tat-ca.ps1` (bản nhẹ) | **Chưa xanh**: bước 1–13 xanh, bước 14 đỏ (24/25 bất biến DB), các bước sau chưa chạy. Bộ bọc không ghi được exit code của cả cổng |
| `pwsh -File tools/kiem-db.ps1` (chạy riêng) | **exit 1**: `CusCustomers` `xoaMem=2` (hai khách thử `e2e_loy_*` trên DB dev, như N341) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` · hook test · `check-agent-artifact.ps1 -Kind decision` | PASS · 49/49 · đạt |

Không chạy: đo lại NFR-013, `kiem-openapi-drift.ps1` (không đổi DTO hay controller; bước 13 xanh), `pnpm build`.

- Lát `8c` (`D-755`, `D-768`…`D-770`): phần so đưa ra trước khoá 3201, dưới khoá chỉ xác nhận dấu vân và hỏi sổ cái. Commit `69f1e439` (không đổi hành vi), `b15e97ed` (đổi thứ tự chốt kỳ, gỡ B1 quét trước và B2). 0 migration, 0 đổi API.
- `docrev` vòng 15 tìm ra 1 P1 trong thiết kế trước khi code (hai đoạn ngày rời nhau sẽ ném `IndexOutOfRangeException` lúc chốt kỳ); vòng 16 `DOC-OK`.
- Tài liệu: [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.37, [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.35, [testplan](../tests/REP-003-testplan.md) §36, [docreview](../reviews/REP-003-docreview.md) vòng 16.

## 2. Chưa xong / cắt giữa

- `W33-2`: **chưa đo lại NFR-013 sau `8c`** (`D-745` (6), `REP-003-arch` §5.7.4). Đây là việc còn lại của vai.
- Đóng hàng còn cần cổng nhẹ exit 0, đang kẹt ở câu chờ người #6.
- Không có tệp sửa dở, không tạo stash. Script đối chứng âm tạm đã xoá.

## 3. Migration đã áp

Không có. Không chạm DB dev.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-770` | TẠM CHỐT (DEC) | `REP-003-AQ18`: đổi tên một ca unit của lát `8c`, giữ độ chặt của ba khẳng định |

Đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 6 | Cho xoá hai khách thử `e2e_loy_*` đã xoá mềm trên DB dev? | **Cho xoá**, sau `pg_dump`. Câu này chặn đóng `W33-2` | chưa đụng |
| 1 | `D-756`: giữ ngưỡng 30 s của chốt kỳ hay nới? | **Chờ số đo `8c`**: đạt 30 s thì giữ ngưỡng và giữ `8c`; không đạt mới xét nới | đã code `8c` |
| 2 | `REP-003-AQ13`: màn tuổi tồn không lọc phải dưới mấy giây? | **Mức riêng, ví dụ 5 s** | chặn release |
| 3 | `D-765`…`D-770` và các dòng tạm chốt còn lại nêu ở [handover N339](handover-n339.md) §5 #3 | **Chấp nhận** | đã code |
| 4 | Ký các dòng chờ ký ở `rep-003` §15.4 | **Ký** | chặn merge `main`, không chặn code trên nhánh |
| 5 | Lọc báo cáo tồn theo danh mục (`REP-003-Q35`) | **Hoãn** khỏi `WP-33` | không có bộ lọc |
| 7 | Hook `guard-write-scope` chặn vai ghi `artifacts/<phiên>/` | **Sửa** (chỉ người sửa `.claude/**`) | `qa` dùng vùng `tools/probe-*.ps1`, ORCH xoá sau khi chạy |
| 8 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký | **Đưa ra** | không chặn |
| 9 | `D-745` (7) cần máy đo giống production | Cấp **trước** release | đo trên máy dev |
| 10 | `pnpm build` cục bộ đỏ vì Windows không cho tạo symlink | **Bật Developer Mode** | không viết màn phiên này |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Đo lại NFR-013 sau `8c` | `qa` · phiên sau |
| 2 | Chưa có `rev` cho code lát `10`, `11`, `8c` | `rev` · `W33-4` |
| 3 | `qa` đổi hàm hạ tầng `NgayMoi()` của integration (bỏ qua ngày cuối kỳ vòng quay), không đổi khẳng định; testplan §36 | `rev` xem lại · `W33-4` |
| 4 | Người bấm chốt kỳ vẫn chờ cả lượt so; chưa kiểm hạn chờ của trình duyệt và BFF | `fe`, `qa` · `W33-3` |
| 5 | Khi một loại lệch vượt 200 dòng thì số "tổng thật" trong log chốt kỳ là cận trên; `ghiRunLog` của `DoiChieuKhoangAsync` nay luôn `true` | `rev` xem · `W33-4` |
| 6 | Đầu tệp `REP-003-arch` còn dẫn SRS v0.34 | `arch` · lần sửa kế |
| 7 | Nợ còn lại của [handover N341](handover-n341.md) §5 từ #3 tới #10 | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- `qa` đo lại NFR-013 trên mã `b15e97ed`, cùng bộ dữ liệu và cách đo testplan §26, §28 (`D-745` (6)); `arch` ghi `REP-003-arch` §11, `ba` ghi SRS §13.
- Đo xong mà chỉ còn câu #6 thì đánh dấu hàng bằng `phien.ps1 blocked`, **không** `dodang`, để bộ chạy không lặp.
- Người đã cho xoá (#6): `pg_dump` → xoá → `pwsh -File tools/kiem-tat-ca.ps1` exit 0 → `done`.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `docrev` | 2 | vòng 15 `DOC-CHANGES`, vòng 16 `DOC-OK` |
| `arch` | 3 | sửa theo docreview; `D-770`; khớp as-built |
| `ba` | 3 | SRS v0.35, v0.36, v0.37 |
| `decider` | 1 | `D-770` |
| `be` | 2 | hai commit của `8c` (Opus) |
| `qa` | 2 | test + testplan; chốt số đo |

Một cảnh báo ghi ngoài vùng (`ba` bị báo ghi tệp arch): **giả**, do ORCH gọi `ba` và `arch` song song; thay đổi là của `arch`, đã kiểm diff, không `restore`. Hạn mức `/usage`: chưa đo.

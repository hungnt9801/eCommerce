# Handover N330 — chuỗi `gd3-3` / hàng `W33-2` — lát `5c` làm được một nửa: `NFR-002` đạt, `NFR-013` chưa đạt

> Phiên `N330` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 30/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: build 0 error 7 warning · unit 6802/6802 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo cuối phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 6815/6815 (trước phiên 6802) |
| `dotnet test test/eCommerce.IntegrationTests` | 1347/1347, 0 skip, 27 phút, không chia shard (phiên trước 1338) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` | PASS · 215 khối, 0 lỗi |
| `check-agent-artifact.ps1 -Kind testplan -Srs` · `-Kind decision` · `check-feature-doc.ps1 …rep-003… -WP14` | đạt · đạt · đạt, 16/16 mục, 14/14 `BR` |
| `pwsh -File tools/kiem-tat-ca.ps1` | **không chạy trong phiên này** |

- **Đo tách phần** (`b61664b4`, [`REP-003-testplan`](../tests/REP-003-testplan.md) §13): giả thuyết change tracker của `NFR-002` **bị bác**. Thời gian nằm ở ABP khử trùng sự kiện entity theo `O(n²)` trong `uow.CompleteAsync()`.
- **`D-744`** và [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.13 (`e46da259`).
- **Code** (0 migration, 0 đổi hợp đồng liên module):
  - `d11f8143` `TinhTonNgay` một vòng;
  - `6d10c74f` đọc giá vốn không theo dõi (`Pricing`);
  - `26c57ffa` ánh xạ sổ cái sang mảng cấp sẵn;
  - `dcfb731f` cổng chèn lô `ICongGhiAnhTon` và cổng đọc ảnh tồn `ICongDocAnhTon` không qua EF.
- **Ca test:** `qa` viết ca (i)–(vii), 23/23 đột biến đỏ rồi xanh trên bản chép. ORCH chạy `NC-113`…`NC-115` sau commit: đỏ bằng `[FAIL]`, 0 `error CS`, rồi xanh.
- **Đo sau bậc A** (testplan §15):

| Đích | Trước | Sau | Ngưỡng |
|---|---|---|---|
| `NFR-002`, bộ 5 triệu, ghi mới / thay ô | 316,9 / 315,0 s | **21,7 / 23,7 s** | < 300 s: **đạt** |
| `NFR-002`, tenant không lịch sử | 289,0 / 287,7 s | 3,2 / 3,3 s | **đạt** |
| `NFR-013`, chốt kỳ 31 ngày, ba lượt | 72,3 s (lớn nhất) | **36,2** / 22,4 / 22,9 s | < 30 s: **không đạt** |

- **Tài liệu:** [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.21 (`53ebb3b7`). **v0.16…v0.21 chưa qua `docrev`.**

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`…`5a`; `5b`, `5c` **chưa đóng**; còn `6`, `7a`, `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- `5c` còn bậc B: `B1` (quét số dư đầu trước khoá 3201), rồi `B2` (đọc trước một ngày). Ca (viii), (ix) đi cùng.
- `7b`, `8` chờ `5c` đạt. `6`, `7a` không chờ.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Mã | Chốt | Loại |
|---|---|---|
| [`D-744`](decisions.md) | Sửa đường ghi theo nguyên nhân đã đo (cổng chèn lô, chấp nhận bỏ sự kiện entity cho `RptInventoryDailySnapshot`); tối ưu chốt kỳ theo bậc A rồi B1, B2; không nới ngưỡng | **TẠM CHỐT (DEC)**, duyệt trước release |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-744`: chèn lô không qua ABP, không phát sự kiện entity cho ảnh tồn ngày? | **Chấp nhận** | đã code, có ca test |
| 2 | `D-743`: sửa hiệu năng ở lát `5c`, giữ ngưỡng 30 s và 300 s? | **Chấp nhận** | đang làm |
| 3 | `D-742`: một dòng log lỗi gộp thay cho log từng dòng lệch? | **Chấp nhận** | đã code |
| 4 | `D-741`: công tắc tắt thì từ chối đối chiếu tay ba báo cáo mới? | **Chấp nhận** | đã code |
| 5 | `D-740`: job đêm chạy quá 05:00 khi đã bắt đầu trong khung? Giá: DB chịu tải ban ngày, chốt kỳ có thể nhận `409` | **Chấp nhận** | đã code |
| 6 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | chưa đụng |
| 7 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |
| 8 | Hook `guard-write-scope` chặn ghi vào thư mục tạm vì `os.tmpdir()` trả tên rút gọn (`TRANHU~1`). Sửa hook? | **Sửa** (chỉ người sửa `.claude/**`) | `qa` chạy lệnh inline |

Các câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md).

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `NFR-013` chưa đạt. Ước `B1` một mình đưa lượt lạnh còn khoảng 32,2 s (suy ra, chưa đo). Lượt 1 hơn lượt 2 khoảng 13,7 s, nằm ngoài bốn phần log, **chưa tách được** | `be`, `qa` · lát `5c` |
| 2 | Câu số dư đầu khi rebuild mất 17,7–20,1 s (quá ngưỡng `Warning` 10 s) nhưng cùng câu đó khi chốt kỳ chỉ 3,3–3,6 s; chưa `EXPLAIN` | `be` · lát `5c` |
| 3 | `TongHopBaoCaoService.cs:518` và `:729` còn `InsertManyAsync`, cùng nguy cơ `O(n²)` (`D-744`); đo sau khi `5c` đóng | `qa` · `W33-2`, trước release |
| 4 | `D-744` đòi mỗi việc một commit; cổng chèn lô và `A3`, `A4` phần `So()` chung `dcfb731f` vì dùng chung tệp test | ghi nhận |
| 5 | Số đo hiệu năng: `fsync` tắt, workstation GC, không phải Host thật, một máy 4 nhân, một tenant | `qa` · trước release |
| 6 | Log `Error` ở đường HTTP không có `CorrelationId` (`UseCorrelationId()` không mở scope log) | `be`, `ops` · trước release |
| 7 | Kỳ chốt chưa từng so `TonKhoNgay` có thể làm L3 báo lệch cả ngày; cần vào runbook | `ops`, `ba` · trước release |
| 8 | Tenant đã có sổ cái mà chưa rebuild `TonKhoNgay` thì không chốt được kỳ (`0014`); runbook cần bước rebuild | `ops`, `ba` · trước release |
| 9 | TC-47 (ii) chưa chạy trên PostgreSQL thật; chưa có ca hai lượt đối chiếu đua nhau, hai Host + Redis thật, hết hạn khoá PostgreSQL thật, lượt xong đúng 05:00:00 | `qa` · `W33-4` |
| 10 | Host chưa bật JSON console và `IncludeScopes`; `XC-005` §15.2 F1 ghi đã xong là sai | `ops`, `ba` · trước release |
| 11 | Worker module khác chưa mở scope log; `RepRunLogs.CorrelationId` không chỗ nào gán | `be`, `decider` · trước lát `9a` |
| 12 | SRS `rep-003` §8.2 #3 thiếu vế "chưa xong ngày nào ⇒ `Failed`" | `ba` · lần sửa SRS kế |
| 13 | Làn L2: log `Information` cho sự kiện thuộc ảnh chốt có thể lặp mỗi 5 phút; lát `7b` xem lại "ngày làn vừa ghi" | `arch` · lát `7b` |
| 14 | Bộ ghi `HieuSuatKenh` và `VongQuay` phải tự gọi `GiuOAsync`; phép chiếu mới đăng ký `IBoSoO` và `IPhanDoiChieuDem`; lát `8` dùng lại `ChenLo` | `be` · lát `7a`, `8` |
| 15 | Nợ cổng cục bộ: `Y1`, `B2`; `build-storybook` từng sập libuv | người · khi cần cổng cục bộ xanh |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát `5c`, bậc B: **trước hết đo tách 13,7 s của lượt lạnh** (testplan §15), rồi `B1` theo [`REP-003-arch`](../features/reporting/REP-003-arch.md) §5.6, đo lại; chưa đạt thì `B2`, việc nào không giảm số thì bỏ.
- Vẫn không đạt sau `B1`, `B2` ⇒ `arch` nêu phương án, gọi lại `decider` kèm bảng số (`D-743` (8)); làm tiếp `6`, `7a`. Không nới ngưỡng.
- Đã có ca đo tạm ở `%TEMP%\n330\` (`ZzTam*.cs`), chạy khoảng 10 phút gồm cả gieo dữ liệu.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `qa` | 3 | đo tách phần · ca test và NC · đo lại |
| `decider` | 1 | `D-744` |
| `arch` | 1 | v0.13 |
| `be` | 1 | không ghi `test/**`, để patch cho `qa` |
| `ba` | 1 | v0.21 |

`qa`: `git apply` bị `guard-shell` chặn (vai không ghi git), vai chép nội dung patch bằng Edit trong `test/**`. Hạn mức `/usage`: chưa đo.

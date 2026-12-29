# Handover N324 — chuỗi `gd3-3` / hàng `W33-2` — xong lát `1a`, `1b`

> Phiên `N324` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 29/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên lấy từ `N323` (từ đó tới đầu `N324` chỉ đổi tài liệu): build 0 error 7 warning, unit 6557/6557, hook 49/49.

| Lệnh (đo trên mã lát `1b`, commit `9cff6294`) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error (bước 2 của cổng); 7 warning (`be`, `qa` đo) |
| `dotnet test test/eCommerce.Tests` | 6578/6578 |
| `test/eCommerce.IntegrationTests` (cả bộ, ba shard) | 1291/1291, 0 skip |
| `pwsh -File tools/kiem-tat-ca.ps1` | **exit 1**: dừng đỏ ở bước 14 `kiem-db` 24/25 (nợ cũ, §5); bước 1–13 đạt |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (bước 15, chạy riêng) | 84/86: đỏ `Y1` (3 launcher ngoài git) và một ca tiêm khối vào `ngan-sach-bundle-baseline.ps1`; phiên này không đổi `tools/` |
| `npm --prefix tools run check:mermaid` | 215 khối, 0 lỗi |

- Câu trả lời của người: `D-735` (`rep-001` v0.8 đã ký), `D-736` (WP nối đơn → vận đơn là `WP-55`, đầu chuỗi sau `gd3-3`); thêm dòng `WP-55` vào `07`.
- **Lát `1a`** (`e343988f`): `KhungLuotChay`, `IBoGhiO` cho `BanHang`/`TonKho`, `IKhoaBaoCao`. Mã sản phẩm +379 dòng, test +356. Lát này chỉ đo build, unit (6566) và integration `Reporting` (117/117); cổng chạy gộp với `1b`.
- **Lát `1b`** (`9cff6294`, `D-719`): cột `AttemptNo`, `DonLuotChet`, khoá dòng lượt 3205, `resume`/`rebuild` đồng thời không ra `500`. Mã sản phẩm +361 dòng (trừ migration), test +1056.
- Không đổi DTO hay controller; bước 13 của cổng: `schema.d.ts` không đổi.
- **Đối chứng âm, cả sáu đỏ bằng `[FAIL]` rồi xanh** (`tools/agents/negative-control.ps1`, log `artifacts/negative-control/`):

| Mã | Đột biến | Ca đỏ |
|---|---|---|
| `NC-1` | worker chạy lại từ `FromDate` thay vì sau checkpoint | `Worker_rebuild_chay_tiep_tu_ngay_sau_checkpoint` |
| `NC-2` | khung lấy bộ ghi đầu tiên, lờ phép chiếu | 2 ca `KhungLuotChayTests` |
| `NC-3` | khoá ô đổi sang khoá chia sẻ | `Khoa_o_cho_dung_o_va_nha_khi_commit` |
| `NC-1b-1` | bỏ so `AttemptNo` | 2 ca unit |
| `NC-1b-2` | bỏ khoá dòng lượt 3205 | 2 ca integration |
| `NC-1b-3` | worker bỏ bước dọn lượt chết | 6 ca `TC48_` |

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong 2 lát, còn `2`, `3`, `4a`, `4b`, `5`, `6`, `7a`, `7b`, `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- Dừng sau `1b` vì đây là điểm dừng được (§9.1) và máy thiếu RAM: hệ thống hai lần dừng lệnh nền. Một lần cắt giữa đối chứng âm `NC-2` và để sót đột biến trong `KhungLuotChay.cs`; đã `git restore` đúng tệp rồi chạy lại.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

`20261229011604_Wp33_LuotChay_AttemptNo` — thêm `RepRunLogs.AttemptNo integer NOT NULL DEFAULT 0`. Đã áp lên DB dev bằng `DbMigrator` (exit 0).
Bản sao lưu trước khi áp: `artifacts/pg-dump/N324-W33-2.dump`, 197.121 byte, `pg_restore -l` đọc được.

## 4. Quyết định mới

| Loại | Dòng | Nội dung |
|---|---|---|
| `ĐÃ CHỐT (người)` | `D-735` | ký `rep-001` v0.8; `D-705` ra khỏi hàng đợi |
| `ĐÃ CHỐT (người)` | `D-736` | WP nối đơn → vận đơn là `WP-55`, đầu chuỗi kế tiếp |
| `TẠM CHỐT (DEC)` | `D-737` | pha 1 bỏ nhịp vì khoá bận thì tăng thêm `lock_skipped_total`; làm ở lát `4b` |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | Cho xoá hai khách thử `e2e_loy_*` (xoá mềm 23/12) trên DB dev? Chúng làm `kiem-db` đỏ nên cổng cục bộ không lên được exit 0 (nợ từ `N315`) | **Cho xoá** hai dòng đó, sau khi `pg_dump` | chạy riêng các bước sau `kiem-db` |
| 2 | `D-712` (không chốt kỳ chưa kết thúc) còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |

Các câu chờ cũ (`D-698`, `D-703`) vẫn ở [hàng đợi](../agents/hang-doi-xem-lai.md).

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Lệch tài liệu, chưa sửa: `REP-003-arch` §4.4 (khung xin thêm khoá và đọc kỳ chốt vì chữ ký `IBoGhiO` cần `kyChot`); SRS §14.1 TC-07 (e) (rào bằng khoá `SHARE` thay `TaskCompletionSource`) | `arch`, `ba` rồi `docrev` · trước khi đóng `W33-2` |
| 2 | TC-48 (v)(vi) và ca 3205 bận mới đo bằng làn dựng trong test; phải chạy lại trên làn thật và làn phải gọi `DonCuaLanAsync` trước pha 1 | `be`, `qa` · lát `4b`, `7b` |
| 3 | `D-737`: metric ở pha 1 và ca đỏ | `arch`, `be`, `qa` · lát `4b` |
| 4 | Chưa giao lát nào: worker rebuild bỏ lượt vì khoá Redis bận chỉ log, không metric (`XC-003` BR-010); SRS §13 đòi `lock_timeout_total{module=reporting}` mà module chưa phát | `arch` giao lát · `W33-2` |
| 5 | Chưa có ca: worker đọc lại dòng lượt dưới khoá Redis | `qa` · `W33-4` |
| 6 | Log lỗi pha 2 của `KhungLuotChay` in mốc ngày ở chỗ "Done/Total" (có từ trước) | `be` · lát `4b` |
| 7 | SRS `rep-003` chưa có mục "Trạng thái triển khai"; header `rep-001` còn ghi "chưa ký" | `ba` · trước khi đóng `W33-2` |
| 8 | NFR-013 chưa đo (`D-732`) | `be`, `qa` · lát `5` |
| 9 | Nợ cổng cục bộ: `Y1`, ca tiêm khối `ngan-sach-bundle-baseline.ps1` | người · khi cần cổng cục bộ xanh |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát kế: `2` (schema + phép chiếu, migration 2: `pg_dump` trước khi áp). Lát `3` (cổng Inventory) độc lập, không migration.
- Trước khi giao vai: đóng bớt trình duyệt hoặc chạy `dotnet build-server shutdown` để có RAM cho cổng.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | test để patch nháp ở scratchpad (vai không ghi được `test/**`) |
| `qa` | 2 | lượt `1a` không gọi `codegraph_explore` trước khi dò code (tự khai) |
| `decider` | 2 | `D-735`…`D-737` |

Một cảnh báo hàng rào: `decider` (lượt `D-735`) dừng lần cuối mà câu trả lời chót không có khối JSON; khối đó đã có ở báo cáo bàn giao. Hạn mức `/usage`: chưa đo.

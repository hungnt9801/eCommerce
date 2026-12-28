# Handover N320 — chuỗi `gd3-3` / hàng `W32-5` — đóng `WP-32` (`REP-002`)

> Phiên `N320` · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 28/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`a482991e`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6557/6557 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-32` | exit 0 |

**G6** theo `D-447`: dùng run CI [`52299901305`](https://github.com/hungnt9801/eCommerce/actions/runs/52299901305) (`workflow_dispatch`, Linux, attempt 1, head `98aadbe9`), dispatch ở hàng `W32-4`. Không dispatch thêm. `N320` đối chiếu lại bằng `Evidence.json`, `gate.log` và `gh run view`.

| Điều kiện | Số đo |
|---|---|
| `cong-15-buoc` | `verdict=Passed`, 27/27 bước, ngân sách bundle và hiệu năng DataTable đều chạy và đạt |
| Unit · integration | 6557/6557 · 1264/1264, 0 skip |
| Bất biến DB · test cổng · E2E HTTP | 25/25 · 92/92 · 173/173 |
| Playwright · `TC-23` · so ảnh | 53 đạt · hai lượt đều đạt · 94/94 |
| `openapi-drift` · `e2e-playwright` | success · success |
| Commit sau head | chỉ `docs/**`, `agents/state/**` (`D-447` (5)) |

Tài liệu của hàng này:

- [`REP-002-deploy`](../ops/REP-002-deploy.md) (mới): biến môi trường, hai migration, đường lùi.
- [`REP-002-arch`](../features/reporting/REP-002-arch.md) v0.12: xử lý rebuild không về `status = 2`; sửa đường lùi chung.
- [`REP-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.24: chỉ đổi nhãn trạng thái; bảng TC đếm lại 71 ✅ · 6 🔶 · 23 ⬜.
- [`REP-001-deploy`](../ops/REP-001-deploy.md): bỏ hướng dẫn đặt khoá `Reporting:NhipJobPhut` không còn được đọc.
- [`docreview` vòng 16](../reviews/REP-002-docreview.md): `DOC-OK`, P1 0, P2 2, P3 7. Hai P2 đã sửa; sau khi sửa không chạy `docrev` lại, ORCH chỉ đọc diff.

`check-agent-artifact.ps1`: testplan exit 0 (18 BR, thiếu 0) · review exit 0 (`PASS`, P1 = 0) · decision `D-719` exit 0.

**Phát hiện đáng chú ý:** đường lùi chung cũ (triển khai lại bản trước rồi rebuild) chỉ đúng khi cờ mốc giao chưa từng bật. Đã từng bật thì rebuild của bản trước vấp `23505` hoặc xoá mất dòng doanh thu. Thủ tục mới ở `REP-002-deploy` §4.1, §4.2 — **suy từ code, chưa chạy lùi thật**.

## 2. Chưa xong / cắt giữa

Không có gì đang dở. `WP-32` đã đóng.

`git stash` còn mục `W32-4 qa anh 19 do dang - restart 28/12`: nội dung đã nằm trong `afa6684e`, bỏ được.

## 3. Migration đã áp

Không có migration mới trong phiên. DB nháp `ecommerce_w32l3_n318` và `ecommerce_n318_anh` còn trên PostgreSQL dev.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `TẠM CHỐT (DEC)` | `D-719`: lượt rebuild kẹt ở `status = 1` (có từ `WP-26`) ghi nợ cho `WP-33`, chặn release |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | Ký lại `REP-002` (nội dung đổi ở v0.21–v0.23) và `REP-001` v0.9, có điểm kế toán của `D-717` ([gói ký](../inbox/REP-002-cho-nguoi-ky.md)) | Ký bằng một biên bản bổ sung | release, merge `main` |
| 2 | Production bắt buộc tắt cờ mốc giao thì **không chốt được kỳ nào**, kể cả kỳ chỉ có bán lẻ (`Reports:0021`, `D-705`). Giữ nguyên? | Giữ; chưa chốt kỳ trên production tới khi bật được cờ (câu 5, 6) | chốt kỳ đầu tiên |
| 3 | Production phải đặt `Reporting__DonHangTheoMocGiao=false` **trước** khi triển khai Host | Ghi vào biến môi trường ngay khi chuẩn bị triển khai | triển khai |
| 4 | Hai `Warning` mỗi lượt cho mỗi tenant: số đơn bằng 0 thì có cho bỏ dòng log không? | Cho bỏ | bật cờ ở production |
| 5 | `D-698` (kế toán): mốc ghi doanh thu cho đơn không có vận đơn | chưa có | bật cờ, release |
| 6 | `D-702`: số WP và thứ tự của WP nối "đơn → vận đơn" | đặt ngay sau `WP-32`…`WP-34` | bật cờ ở production |
| 7 | `D-703`: kiểm điều kiện bật cờ ở đâu? | Ở môi trường bật cờ, production kiểm lại ngay sau khi bật | bật cờ ở production |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `D-719`: lượt rebuild kẹt ở `Running` không có API gỡ; không dừng hay triển khai lại Host khi còn lượt `status = 1` | `WP-33` (`W33-1`, `W33-2`) · release |
| 2 | Đường lùi `REP-002-deploy` §4 chưa diễn tập; lời nhắc về lượt `status = 1` mới ở §7, chưa có ở §3 | `ops` · trước release |
| 3 | Docreview vòng 16 còn P3 #3 (câu về 26 đơn thiếu fact: 24 đơn đã rõ do lỗi `mốc + 1` của bản cũ), #4 (dấu hiệu quên đặt cờ), #5 (ghi mã commit "bản trước" `2d064d97`), #7, #9 | `ops`, `ba` · #3–#5 trước khi bật cờ |
| 4 | SRS `REP-002` thiếu CHECK `CK_RptFactSalesLines_GiaVon_KhongAm` (§5.2.2, §11); §7.2 hàng nguồn đơn hàng chưa nhắc điều kiện vận đơn | `ba` · gói ký ở câu 1 |
| 5 | `TC-34`/`NFR-010`: test chỉ quét assembly Domain, không bắt `double?` | `qa` · trước release |
| 6 | Review vòng 2 còn 11 P3 (`#4`, `#11` đã đóng), trong đó #13 (ca Host + PostgreSQL "giao hôm trước, đối soát hôm sau") và #7 (CSV lãi gộp không mang cảnh báo) | `qa` · trước khi bật cờ; `fe` · trước khi kế toán dùng tệp |
| 7 | Màn doanh thu ở trạng thái chưa tổng hợp chưa ai xem trên trình duyệt; ca chưa phủ ở testplan §5 | `qa` · trước release |
| 8 | Nợ số 3, 7, 10, 11 của [handover N316](handover-n316.md) §5 | như cũ |
| 9 | `kiem-tat-ca.ps1` cục bộ không chạy: DB dev làm bước 14 đỏ (nợ cũ) | như cũ |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `WP-32` → mở `WP-33` (`W33-1`, thiết kế `REP-003`).**

- Cắt nhánh WP-33 từ `origin/tich-hop/gd3-3`.
- `W33-1` nhận thêm `D-719`: `arch` thiết kế cách kết thúc lượt chết, `ba` thêm ca vào `rep-001` §3.1 và `rep-003` §12.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đẩy lên `origin` và đưa fast-forward vào `tich-hop/gd3-3` (SHA: `git log -1 origin/tich-hop/gd3-3`). Không PR, không merge `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `arch` | 4 | vượt trần 2 vòng; mỗi lượt một việc khác nhau (runbook, đường lùi, P2 #1, `D-719`), không lặp lại cùng lỗi |
| `ops` | 4 | như trên (tài liệu triển khai, 5 chỗ §4.1, P2, `D-719`) |
| `ba` | 1 | nhãn SRS |
| `docrev` | 1 | vòng 16 |
| `decider` | 1 | `D-719` |

Không có cảnh báo ghi ngoài vùng ngày 28/12 (UTC). Hạn mức `/usage`: chưa đo.

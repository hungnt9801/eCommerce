# Handover N319 — chuỗi `gd3-3` / hàng `W32-4` — `WP-32`: QA và review `REP-002` (`D-717`, `D-718`)

> Phiên `N319` (nối `N318`) · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 28/12/2026. `N318` bị cắt do máy tắt khi `qa` đang làm ảnh `#19`,
> nên không có handover; tệp này ghi cả hai phiên. Sau khi khởi động lại, đồng hồ máy lùi khoảng một giờ: giờ commit không tăng đều.

## 1. Đã xong — việc + số đo

Baseline đầu phiên `N319` (`b1248ca2`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6557/6557 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-32` | exit 0 |

Việc của `N318` (commit `45fdf23f` … `b1248ca2`):

- Testplan [`REP-002`](../tests/REP-002-testplan.md), thêm ca test, probe HTTP và kiểm màn trên Host thật (§4a, §4b).
- Review ba lát ([a](../reviews/REP-002-a-review.md), [b](../reviews/REP-002-b-review.md), [c](../reviews/REP-002-c-review.md)): `CHANGES`, 0 P1.
- Sửa các P2: bao đóng ngày không lan ngược; API lãi gộp đọc trên một ảnh dữ liệu (`b5abffda`); khoảng chưa tổng hợp không hiện `0` (`6a44893b`).
- `D-717` cho giá vốn duyệt muộn; `REP-002-arch` v0.11, SRS v0.23, DOCREV vòng 15 `DOC-OK`.

Việc của `N319`:

- Ảnh `#19` theo `D-716` và `D-718` (`afa6684e`). Đối chứng tắt cờ: ô *Đơn hàng* `0` → `45.000` → `0`.
- Review vòng 2, [`REP-002-review.md`](../reviews/REP-002-review.md): `VERDICT: PASS`, P1 0 · P2 0 · P3 13.

Cổng:

| Cổng / lệnh | Kết quả |
|---|---|
| `check-agent-artifact.ps1 -Kind testplan` (G4) | exit 0 · 18 BR, thiếu 0 |
| `check-agent-artifact.ps1 -Kind review` (G5) | exit 0 · `PASS`, P1 = 0 |
| `pnpm lint` · `pnpm typecheck` · `pnpm test` (cục bộ) | exit 0 (0 error) · exit 0 · 605/605 |

G3 và phần còn lại đo ở run CI [`52299901305`](https://github.com/hungnt9801/eCommerce/actions/runs/52299901305) (head `98aadbe9`, `workflow_dispatch`, Linux, DB sạch): **ba job đều đạt**.

| Phép | Số đo |
|---|---|
| Cổng đầy đủ | 27/27 bước đạt |
| Build .NET | 0 error, 7 warning |
| Unit | 6557/6557 |
| Integration | 1264/1264 (638 + 606 + 20), 0 skip |
| Bất biến DB | 25/25 |
| Vitest | 605/605 |
| E2E HTTP · Playwright | 173/173 · 53 đạt, `TC-23` hai lượt đều đạt |
| So ảnh | 94/94 |

`kiem-tat-ca.ps1` cục bộ **không chạy**: DB dev làm bước 14 đỏ (nợ cũ, handover N316).

Đối chứng âm mới (`NC-N318-1`…`6`, `NC-N319-1`): đỏ → khôi phục xanh, ghi ở testplan.

## 2. Chưa xong / cắt giữa

Không có gì đang dở trong `W32-4`. `WP-32` còn hàng `W32-5` (đóng WP, G6).

`git stash` còn một mục `W32-4 qa anh 19 do dang - restart 28/12`: nội dung đã nằm trong `afa6684e`, bỏ được.

## 3. Migration đã áp

Không có migration mới trong phiên. DB nháp `ecommerce_w32l3_n318` và `ecommerce_n318_anh` còn trên PostgreSQL dev.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `TẠM CHỐT (DEC)` | `D-717` (`N318`): giá vốn duyệt muộn không chặn chốt kỳ, không thêm code; runbook bắt rebuild `DoanhThu` và xem số dòng thiếu giá vốn trước khi chốt |
| `TẠM CHỐT (DEC)` | `D-718` (`N319`): ảnh `#19` che cả hàng giá trị, thêm khẳng định bốn ô là số, đối chứng tắt cờ trước khi sinh ảnh; xem lại trước `W32-5` |

## 5. Nợ / rủi ro

### Chờ người

Phiên này không thêm câu mới.

| # | Câu | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | Ký lại `REP-002` v0.23 và `REP-001` v0.9, có điểm kế toán của `D-717` ([gói ký](../inbox/REP-002-cho-nguoi-ky.md), phần bổ sung 28/12) | Ký bằng một biên bản bổ sung | release, merge `main` |
| 2 | Hai `Warning` mỗi lượt cho mỗi tenant: số đơn bằng 0 thì có cho bỏ dòng log không? | Cho bỏ | bật cờ ở production |
| 3 | `D-703`: kiểm điều kiện bật cờ ở đâu? | Ở môi trường bật cờ, production kiểm lại ngay sau khi bật | bật cờ ở production |
| 4 | `D-698` (kế toán): mốc ghi doanh thu cho đơn không có vận đơn | chưa có | bật cờ, release |
| 5 | `D-702`: số WP và thứ tự của WP nối "đơn → vận đơn" | đặt ngay sau `WP-32`…`WP-34` | bật cờ ở production |
| 6 | Production phải đặt `Reporting__DonHangTheoMocGiao=false` **trước** khi triển khai Host | Ghi vào tài liệu triển khai và người đặt biến | triển khai |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Review P3 #13: chưa có ca Host + PostgreSQL cho chuỗi "giao hôm trước, đối soát hôm sau" | `qa` · trước khi bật cờ ở production |
| 2 | Review P3 #11: runbook `REP-002-arch` §7.4 chưa nói làm gì khi rebuild ở `status` 3 hoặc 4 | `arch` · `W32-5` |
| 3 | Review P3 #4: SRS `REP-002` còn ghi `⬜` cho phần đã có code | `ba` · `W32-5` |
| 4 | Review P3 #7: CSV lãi gộp không mang cảnh báo thiếu phí, *tạm tính* | `fe` · trước khi kế toán dùng tệp |
| 5 | Chín mục P3 còn lại ở [báo cáo review](../reviews/REP-002-review.md) | như ghi ở báo cáo |
| 6 | Màn doanh thu ở trạng thái chưa tổng hợp (sau `6a44893b`) mới có ca render, chưa ai xem trên trình duyệt | `qa` · trước release |
| 7 | Ca chưa phủ ở testplan §5 (`TC-31`, `TC-19`/`26`/`27`, NFR) | `qa` · trước release |
| 8 | [`REP-001-deploy.md`](../ops/REP-001-deploy.md) còn bảo đặt `Reporting:NhipJobPhut`, khoá không còn được đọc (handover N316 §5 #5) | `ops` · `W32-5` |
| 9 | Nợ số 3, 7, 10, 11 của [handover N316](handover-n316.md) §5; số 4 (P3 docreview vòng 14) chưa kiểm đã xử hết hay chưa | như cũ |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W32-4` → mở `W32-5` (đóng `WP-32`, G6).**

- G6 theo `D-716` (7). Run `52299901305` đã đạt 27/27 trên `98aadbe9`; sau head đó chỉ có `docs/**` và `agents/state/**`. `W32-5` tự kiểm run này có đáp ứng `D-447` không.
- `docs/ops/<MÃ>-deploy.md` phải có đường lùi và yêu cầu đặt `Reporting__DonHangTheoMocGiao=false` ở production.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đã đẩy lên `origin` (SHA: `git log -1`). Chưa đưa vào `tich-hop/gd3-3`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt (`N319`) | Ghi chú |
|---|---|---|
| `qa` | 2 | lượt 1 dừng đúng luật `D-716` (4)(a); lượt 2 làm theo `D-718` |
| `decider` | 1 | `D-718` |
| `rev` | 1 | vòng 2 |

Không có cảnh báo ghi ngoài vùng trong `N319`. Hạn mức `/usage`: chưa đo.

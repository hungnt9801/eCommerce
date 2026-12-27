# Handover N315 — chuỗi `gd3-3` / hàng `W32-2` — `WP-32` BE, xong lát `2d2b`, `2g`

> Phiên `N315` · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 27/12/2026. Phiên kế làm `D-711`, `D-712` **trước** lát `2e`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`358cc48e`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6392/6392 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-32` | exit 0 |

Code:

| Lát | Commit | Nội dung |
|---|---|---|
| `2d2b` | `a68a277e` | cờ `Reporting:DonHangTheoMocGiao` (mặc định bật), nguồn đơn theo mốc giao, hai `Warning`, cổng chốt kỳ `Reports:0021`, câu `DinhNghiaTien` theo cờ |
| `2g` | `4218e79e`, `b27fcc39` | Setting `Reporting.NhipJobPhut`, `Reporting.StaleSeconds`; `asOfUtc`, `isStale`; job lặp host rồi từng tenant; mốc trống không lùi về ngày cũ (`D-709`); `openapi.v1.json`, `schema.d.ts` sinh lại |

Số đo sau từng lát (ORCH chạy lại):

| Sau lát | Build | Unit | Integration (lọc `Report`, `Wp08`, `Wp26`, `Wp32`) |
|---|---|---|---|
| `2d2b` | 0 error, 7 warning | 6426/6426 | 119/119 |
| `2g` | 0 error, 7 warning | 6463/6463 | 132/132 |

Vai báo, ORCH không chạy lại: `tools/probe-bao-cao-wp08.ps1` exit 0 (`qa`, sau `2d2b`); `tools/kiem-openapi-drift.ps1` exit 0, `pnpm typecheck` 0, `pnpm test` 579/579 (`fe`, sau `2g`).

Cổng `pwsh -File tools/kiem-tat-ca.ps1` (không `-DayDu`), chạy trên `b27fcc39` trong lúc tài liệu đang được sửa: build đạt, unit 6463/6463, integration 1248/1248 (ba shard 638 + 590 + 20, 0 skip), các bước FE đạt, `schema.d.ts` khớp. **Dừng đỏ ở kiểm DB, 24/25** (nợ cũ: hai khách `e2e_loy_*` xoá mềm ngày 23/12). Bước cuối (test cho các cổng) không chạy. Exit code không ghi lại được: tiến trình tách rời kết thúc mà không viết tệp đánh dấu. Log: `artifacts/agents/n315/kiem-tat-ca.log`. `npm --prefix tools run check:mermaid`: 215 khối, 0 lỗi.

Đối chứng âm trên bản đã commit (`tools/agents/negative-control.ps1`, đỏ → khôi phục xanh, log đỏ đều là test trượt):

| Mã | Đột biến |
|---|---|
| `NC-2d2b-1` | bỏ cổng `0021` |
| `NC-2d2b-2` | câu `DinhNghiaTien` bỏ qua cờ |
| `NC-2d2b-3` | chỉ log khi số đơn > 0 |
| `NC-2d2b-4` | đối chiếu đơn không vận đơn không lùi về ngày tạo |
| `NC-2d2b-5` | đơn mầm lọc đơn huỷ |
| `NC-2d2b-6` | ứng viên bỏ đơn đang có fact ở ô |
| `NC-2d2b-7` | chỉ đọc một trang vận đơn |
| `NC-2d2b-8` | bỏ đường đơn mầm |
| `NC-2d2b-9` | mặc định cờ thành tắt |
| `NC-2g-1` | job không đổi sang tenant |
| `NC-2g-2` | liệt kê tenant bỏ nguồn đơn hàng |
| `NC-2g-3` | nuốt lỗi của một tenant |
| `NC-2g-4` | mốc trống nhận ngày cũ |
| `NC-2g-5` | `asOfUtc` lấy nguồn mới nhất |
| `NC-2g-6` | `isStale` sai ở biên 900 giây |

Tài liệu: [`REP-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.20, [`REP-002-arch`](../features/reporting/REP-002-arch.md) v0.8; [docreview vòng 12](../reviews/REP-002-docreview.md) `DOC-OK` (P1 0 · P2 1 · P3 7), `P2` đã sửa sau đó, chưa qua docreview lại.

## 2. Chưa xong / cắt giữa

`W32-2` dở dang ở điểm xanh, không migration nào đang dở. Còn: `D-711` + `D-712` (mới, code chưa làm) → `2e`.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `TẠM CHỐT (DEC)` | `D-710` nguồn chưa có mốc mà đã chốt kỳ: giữ `Reports:0011`, ghi runbook |
| `TẠM CHỐT (DEC)` | `D-711` lượt tự động luôn gồm ngày của mốc (sửa lỗi thiếu doanh thu khi job nghỉ từ 3 ngày) |
| `TẠM CHỐT (DEC)` | `D-712` chặn chốt kỳ có ngày cuối từ hôm nay trở đi, mã `Reports:0002` |

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | Hai `Warning` mỗi lượt: số đơn bằng 0 thì có cho bỏ dòng log không? Từ `2g` là hai dòng cho **mỗi tenant** mỗi 5 phút | Cho bỏ | bật cờ ở production |
| 2 | `D-703`: điều kiện bật cờ đòi đơn thật "vào ô doanh thu đúng ngày giao" trong khi cờ đang tắt. Kiểm ở đâu? | Kiểm ở môi trường bật cờ; production kiểm lại ngay sau khi bật | bật cờ ở production |
| 3 | `D-698` (kế toán): mốc ghi doanh thu cho đơn không có vận đơn | chưa có | bật cờ, release |
| 4 | `D-702`: số WP và thứ tự của WP nối "đơn → vận đơn" | đặt ngay sau `WP-32`…`WP-34` | bật cờ ở production |
| 5 | Production phải đặt `Reporting__DonHangTheoMocGiao=false` **trước** khi triển khai Host. Code mặc định bật; trong repo chưa cấu hình nào đặt tắt | Ghi vào tài liệu triển khai (`ops`) và người đặt biến ở production | triển khai |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `D-711`, `D-712`: sửa tài liệu rồi code (§6) | phiên kế |
| 2 | Docreview vòng 12 `P3`: §5.7/§5.4 của arch còn tả code cũ; SRS §4.2 thiếu câu `0021`, §11 "không cần khởi động lại", TC-43, §13 tên trường log | `arch`, `ba` · cùng lượt `D-711` |
| 3 | [`REP-001-deploy.md`](../ops/REP-001-deploy.md) còn bảo đặt khoá `Reporting:NhipJobPhut`, khoá này không còn được đọc | `ops` · `W32-5` |
| 4 | Chưa kiểm: rebuild một khoảng liền tới hôm nay khi giữa chừng còn kỳ đang chốt (runbook §7.4) | `qa` · `W32-4` |
| 5 | Ca nên thêm: tenant chỉ bán lẻ có `asOfUtc`; biên 1440/1441 của `NhipJobPhut`; `catch` ngoài cùng của vòng tenant | `qa` · `W32-4` |
| 6 | Câu `DinhNghiaTien` đổi: ảnh gốc `19-report-revenue` có thể đỏ (cổng không `-DayDu` không so ảnh) | `qa` · `W32-5` |
| 7 | `reports.revenue.moneyDefinitionNote` chưa kiểm có nói ngược câu mới; màn chưa hiện `asOfUtc`/`isStale` | `fe` · `W32-3` |
| 8 | Chưa có testplan `REP-002`; `W32-2` chưa qua `rev` | `qa`, `rev` · `W32-4` |
| 9 | Probe `WP-08` chạy hai lượt đã ghi dữ liệu vào DB dev (kho `WP08-584444`, `WP08-640041`), Host chạy với cờ bật | người · biết khi đọc số trên DB dev |
| 10 | Probe `WP-08` trượt 13 phép dò chữ Việt khi console chuyển hướng dùng code page cũ; đặt UTF-8 thì exit 0 | `ops` · khi tiện |
| 11 | `kiem-db` 24/25 (hai khách `e2e_loy_*`); `Y1` đỏ vì script launcher ngoài git | người · khi cần cổng cục bộ xanh |
| 12 | Nợ `N314` còn nguyên: số 4, 9, 10, 11, 12 của [handover N314](handover-n314.md) §5 | như cũ |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-32 → mở lại WP-32, hàng `W32-2`: `D-711` + `D-712`, rồi lát `2e`.**

- `D-711`, `D-712` (đọc nguyên dòng trong [`decisions.md`](decisions.md)): `arch` sửa `REP-002-arch` §5.3, §7.4 và `REP-001-arch`; `ba` sửa `rep-002` §4.2, TC-88, TC-94 và `rep-001`; `qa` viết ca đỏ trên code hiện tại; `be` sửa.
- Sau đó `2e` (API đọc + quyền, khoảng 24 ca test; đổi DTO ⇒ `fe` chạy `gen:api`, rồi `tools/kiem-openapi-drift.ps1`). Dành trọn phần còn lại của phiên.
- Cổng đầy đủ mất khoảng 30 phút: chạy bằng tiến trình tách rời (lệnh tiền cảnh bị cắt ở 10 phút).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đã đẩy lên `origin` (SHA: `git log -1`). Chưa đưa vào `tich-hop/gd3-3`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | lát `2d2b` (Opus), `2g` |
| `qa` | 2 | |
| `arch` | 2 | |
| `decider` | 2 | |
| `fe` | 1 | |
| `ba` | 1 | |
| `docrev` | 1 | |

Hai cảnh báo trong `artifacts/agents/canh-bao.jsonl`: `be` sửa SRS ngoài vùng (đã khôi phục tệp, `ba` viết lại phần đó); `qa` ghi câu chữ vào khoá `artifact` (lát không viết testplan). Hạn mức `/usage`: chưa đo.

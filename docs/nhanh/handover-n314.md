# Handover N314 — chuỗi `gd3-3` / hàng `W32-2` — `WP-32` BE, xong lát `2c2`, `2d1`, `2d2a`

> Phiên `N314` · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` · 27/12/2026. Bản này ghi luôn phần của `N313`: phiên đó bị bộ chạy cắt ở mốc 6 giờ, không có handover.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`86b86578`, đã có `2b2` và `2c` của `N313`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6281/6281 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Code:

| Lát | Commit | Nội dung |
|---|---|---|
| `2b2` (`N313`) | `c7424fb4` | đối chiếu đóng dòng lệch, đếm trước khi chốt kỳ; `schema.d.ts` sinh lại |
| `2c` (`N313`) | `86b86578` | cột giá vốn, cột phí trên read-model |
| `2c2` | `6c8d56a8` | đọc lại 3 ngày (`Reporting.LookbackNgay`), ghi mốc theo khoảng liền, xoá theo cả nguồn, ô giống hệt không ghi lại |
| `2d1` | `9324e55e` | hàm thuần `XepNgayGhiNhan`, bao đóng ô `BaoDongNgay`, `BoNapDon`; chưa nối |
| `2d2a` | `a95052f1` | nối bao đóng ô vào job, rebuild, đối chiếu; đơn vẫn theo ngày tạo; nhánh `D-707` |

Số đo sau từng lát (ORCH chạy):

| Sau lát | Build | Unit | Ghi chú |
|---|---|---|---|
| `2c2` | 0 error, 7 warning | 6342/6342 | `qa`: integration lọc `Report` 49/49; 10 ca mới đỏ trên code cũ |
| `2d1` | 0 error, 7 warning | 6380/6380 | chưa nối đường chạy |
| `2d2a` | 0 error, 7 warning | 6392/6392 | `qa`: integration lọc `Report` 57/57 |

Cổng đầy đủ trên `a95052f1` (`pwsh -File tools/kiem-tat-ca.ps1`, không vai nào chạy kèm): **exit 1**, đỏ ở bước 14 `kiem-db` 24/25 (nợ cũ, §5 #7: `CusCustomers` `xoaMem=2`). Trước bước đó: build đạt, unit 6392/6392, integration 1212/1212 (0 skip), mermaid, cổng tài liệu, FE (typecheck, Vitest, lint, tương phản, Storybook, i18n, bundle) và `gen:api` không đổi đều qua.

`pwsh -File tools/kiem-openapi-drift.ps1` chạy riêng: exit 0, drift 0. `test-cong-kiem.ps1` không chạy: phiên không sửa `tools/`.

Đối chứng âm trên bản đã commit (`tools/agents/negative-control.ps1`, đột biến đỏ → khôi phục xanh):

| Mã | Đột biến |
|---|---|
| `NC-2c2-1` | xoá ô không lọc nguồn |
| `NC-2c2-2` | bỏ khoảng đọc lại |
| `NC-2c2-3` | ngày bắt buộc đầu tiên bị coi là ngày đọc lại |
| `NC-2c2-4` | khoảng hở vẫn tiến mốc |
| `NC-2c2-5` | so ô không làm tròn |
| `NC-2d1-1` | đảo điều kiện kỳ chốt khi xếp ngày |
| `NC-2d1-2` | bỏ cổng `0011` trong bao đóng |
| `NC-2d1-3` | không lan theo ngày của fact cũ |
| `NC-2d1-4` | chọn vận đơn theo mốc giao thay mốc xác nhận |
| `NC-2d2a-1` | bỏ lan bao đóng ở đường ghi |
| `NC-2d2a-2` | ngày lan thêm tính cả `BanLe` |
| `NC-2d2a-3` | đối chiếu không dùng luật `D-707` |

`N313` đã chạy `NC-2b2-1`…`4` và `NC-2c-1`…`4` theo nhật ký của nó (`artifacts/agents/tu-dong/20261227-075653-W32-2.json`); phiên này không chạy lại.

Tài liệu:

| Việc | Kết quả |
|---|---|
| [`REP-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.18 | [`DOC-OK`](../reviews/REP-002-docreview.md) vòng 11 (P1 0 · P2 1 · P3 3) |
| `REP-002` v0.19 · [`REP-002-arch`](../features/reporting/REP-002-arch.md) v0.7 | đóng `P2` bằng `D-707`, `P3` bằng `D-708`; **chưa** qua DOCREV lại |
| `REP-002-arch` §9.1 | tách `2d2` thành `2d2a` (xong) và `2d2b` |

## 2. Chưa xong / cắt giữa

`W32-2` **dở dang** ở điểm xanh, không cắt giữa migration. Còn theo [`REP-002-arch`](../features/reporting/REP-002-arch.md) §9.1: `2d2b` → `2e` → `2g`.

## 3. Migration đã áp

`20261227025615_Wp32_BaoCao_LaiGop` (lát `2c`, `N313`), đã áp lên DB dev. Dump trước khi áp: `artifacts/pg-dump/N313-W32-2.dump` (4.273.265 byte). Phiên `N314` không thêm migration.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `TẠM CHỐT (DEC)` | `D-706` câu `DinhNghiaTien` theo cờ (phần câu chữ đã được `D-708` thay) |
| `TẠM CHỐT (DEC)` | `D-707` cờ tắt: đơn tạo trong kỳ đã chốt mà fact ở ngày mở thì giữ nguyên ngày, không ném `0011` |
| `TẠM CHỐT (DEC)` | `D-708` thêm câu "kỳ đã chốt giữ nguyên số và cách tính" vào cả hai trạng thái cờ |
| `TẠM CHỐT (DEC)` | `D-709` mốc trống chỉ tiến khi khoảng kết thúc từ `hôm nay − 30` trở đi (làm ở lát `2g`) |

Câu "số đếm 0 có log không" không thêm dòng: chữ người đã ký là "Mỗi lượt log" (`D-697`, `D-698`) nên vẫn log.

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | Hai `Warning` mỗi lượt: số đơn bằng 0 thì có cho bỏ dòng log không? | Cho bỏ: job chạy mỗi 15 phút, khoảng 192 dòng mỗi tenant mỗi ngày | bật cờ ở production |
| 2 | `D-703`: điều kiện bật cờ đòi đơn thật "vào ô doanh thu đúng ngày giao" trong khi cờ đang tắt. Kiểm bước đó ở đâu? | Kiểm ở môi trường bật cờ; production chỉ cần đơn đi tới `Delivered` đã đối soát, rồi kiểm lại ngay sau khi bật | bật cờ ở production |
| 3 | `D-698` (kế toán): mốc ghi doanh thu cho đơn không có vận đơn | chưa có | bật cờ, release |
| 4 | `D-702`: số WP và thứ tự của WP nối "đơn → vận đơn" | đặt ngay sau `WP-32`…`WP-34`, viết SRS trước | bật cờ ở production |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Câu `DinhNghiaTien` dài thêm (`D-708`) có thể làm đỏ ảnh gốc `19-report-revenue` | `qa` · lát `2d2b`, `W32-5` |
| 2 | `reports.revenue.moneyDefinitionNote` (`vi.json`, `en.json`) in ngay dưới câu trên, chưa kiểm có nói ngược không | `fe` · `W32-3` |
| 3 | Chưa có testplan của `REP-002` trong `docs/tests/`: bằng chứng đối chứng âm mới nằm ở handover và `artifacts/negative-control/` | `qa` · `W32-4` |
| 4 | Từ `2d2a`, lượt tính một ngày gỡ cả dòng fact của đơn huỷ đang nằm ở ô mở khác ngày tạo (đúng §5.4, khác `2c2`) | `rev` · `W32-4` |
| 5 | `REP-002-arch` §12 V24 còn ghi "Còn mở phần SRS" trong khi `ba` đã chép | `arch` · lượt tài liệu kế |
| 6 | `PRC-001-arch.md` dòng 144–145 còn một câu sai cùng loại với câu "ABP tự đăng ký" đã sửa | `arch` · lượt tài liệu kế |
| 7 | `kiem-db` 24/25: 2 khách `e2e_loy_*` xoá mềm trong DB dev (từ `N299`) | người · khi cần cổng cục bộ xanh |
| 8 | `Y1` đỏ vì script launcher ngoài git | người hoặc `ops` |
| 9 | `TC51` (p95 sinh OTP) từng đỏ khi máy bận | theo dõi; không nới ngưỡng |
| 10 | Job `ReportRebuildWorker` giữ khoá ghi `DonHang` suốt lượt nhiều ngày | `W32-5` ghi runbook |
| 11 | Ảnh tồn của job và rebuild `TonKho` cùng ngày chỉ giữ khoá shared, có thể ném `23505` (chưa đo) | `qa` · `W32-4` |
| 12 | `docs/tests/SHP-003-testplan.md` dòng 29 còn tên ca cũ | `qa` · `W32-4` |
| 13 | `stash@{0}` (phần dở `2c2` của `N313`) đã áp và commit ở `6c8d56a8`, vẫn còn trong danh sách stash | người · xoá khi tiện |
| 14 | Chỉ mục `gitnexus` chậm; các vai dùng `codegraph` thay | người · khi tiện chạy lại |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-32 → mở lại WP-32, hàng `W32-2`, từ lát `2d2b`.**

- Lát `2d2b` ([`REP-002-arch`](../features/reporting/REP-002-arch.md) §9.1): cờ `Reporting:DonHangTheoMocGiao`, nguồn theo mốc giao, hai `Warning`, `Reports:0021` (`D-705`), câu theo cờ (`D-708`), probe `tools/probe-bao-cao-wp08.ps1`; TC-42, TC-83, TC-97…TC-99. Ghim cờ `false` cho ca của `2d2a` và TC-82, 88, 89. Ước lượng khoảng 900 dòng cả test: nên dành trọn đầu phiên.
- Sau đó `2e` (API đọc + quyền, đổi DTO ⇒ `pnpm gen:api` và `tools/kiem-openapi-drift.ps1`), rồi `2g` (kèm `D-709`, TC-94 (d)).
- `be` không ghi được `test/**`: `be` để bản nháp ngoài repo, `qa` phản biện rồi áp.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đã đẩy lên `origin` (SHA: `git log -1`). Chưa đưa vào `tich-hop/gd3-3`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `qa` | 3 | |
| `be` | 2 | |
| `decider` | 2 | |
| `arch` | 2 | |
| `ba` | 2 | |
| `docrev` | 1 | |

Cả 12 lượt trả khối JSON; 0 cảnh báo ghi ngoài vùng (`artifacts/agents/canh-bao.jsonl`). Một lệnh đối chứng âm bị cắt ở 10 phút; `git diff modules/` sau đó trống, các ca còn lại chạy thành lệnh ngắn hơn. Hạn mức `/usage`: chưa đo.

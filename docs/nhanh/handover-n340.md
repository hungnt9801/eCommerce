# Handover N340 — chuỗi `gd3-3` / hàng `W33-2` — lát `10` có code và ca, **chưa đóng**

> Phiên `N340` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 01–02/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`3ca86b7e`): build 0 error 7 warning · unit 7295/7295 · hook test 49/49 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0.

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (tại `e93ae9f8`) | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests --no-build` (tại `e93ae9f8`) | 7306/7306 (+11) |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, tại `4f006180`) | **1488/1489**, 41 phút 54 giây. Ca đỏ là lỗi của ca `TC34` (độ lệch giờ tính từ giờ chạy, ra ngoài `[-12, 14]` sau 22 giờ VN), đã sửa ở `f5c37173` |
| Lọc `TC34` + `TC36` sau khi sửa, gồm bốn ca drift mới | 13/13 |
| `tools/agents/negative-control.ps1`, `NC-431`…`468` | **38/38** đỏ rồi xanh; `NC-443` chạy lại vì đột biến đầu không bỏ ý nào của nhãn |
| `tools/kiem-openapi-drift.ps1` · `pnpm typecheck` · `pnpm lint` | exit 0 (150 path) · exit 0 · exit 0 |
| `node --test .claude/hooks/test/hooks.test.mjs` · `check:mermaid` | 49/49 · 215 khối, 0 lỗi |

Không chạy: `kiem-tat-ca.ps1` (không đủ giờ; còn đỏ bước 14 do dữ liệu thử trên DB dev, câu chờ người #6), `pnpm test`, `pnpm build`.

Lát `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1):

- `GET drift` (chỉ đọc, 0 ghi) và job dọn — `52852a41`.
- Hai `POST export` XLSX, quyền `Export` và `DriftInspect` — `535763d1`.
- Job dọn **chỉ đếm, không có đường xoá thật** (`D-765`). Route xuất đòi thêm quyền xem đúng báo cáo (`D-766`).
- Hợp đồng `packages/api-client` — `4f006180`. 0 migration.
- Tài liệu: `rep-003` v0.32, `REP-003-arch` v0.29, [testplan](../tests/REP-003-testplan.md) §34.

## 2. Chưa xong / cắt giữa

- **Lát `10` chưa đóng:** cần một lượt cả bộ integration xanh. Bốn ca drift mới và ca `TC34` đã sửa chưa nằm trong lượt cả bộ.
- `W33-2` còn: đóng lát `10` → lát `11` (`D-767`: tên kho và danh sách kho) → lát `8c` (`D-756` chờ người).
- Không có tệp sửa dở, không tạo stash. Script đối chứng âm tạm đã xoá.

## 3. Migration đã áp

Không có. Không chạm DB dev.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-765` | TẠM CHỐT (DEC) | Job dọn trong WP-33 chỉ đếm; không xoá, kể cả ngày thuộc kỳ đã chốt |
| `D-766` | TẠM CHỐT (DEC) | Route xuất đòi `Reports.Default` + quyền xem + `Reports.Export`; tên kho ghi nợ trước release; bỏ khoá `report:export:*` của `REP-003` |
| `D-767` | TẠM CHỐT (DEC) | Lát `11` mới: cổng đọc kho và `GET inventory-turnover/warehouses`, dùng cho ô lọc, cột kho và tệp xuất |

Cả ba đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-756`: giữ ngưỡng 30 s của chốt kỳ hay nới? | **Nới lên 120 s** và bỏ `8c`. Không trả lời thì 30 s vẫn hiệu lực và `8c` được làm | làm lát `10` |
| 2 | `REP-003-AQ13`: màn tuổi tồn không lọc phải dưới mấy giây? | **Mức riêng, ví dụ 5 s** | chặn release |
| 3 | `D-765`…`D-767`, và các dòng tạm chốt còn lại nêu ở [handover N339](handover-n339.md) §5 #3 | **Chấp nhận** | đã code `D-765`, `D-766` |
| 4 | Ký các dòng chờ ký ở `rep-003` §15.4 (thêm #19, #20, #21) | **Ký** | chặn merge `main`, không chặn code trên nhánh |
| 5 | Lọc báo cáo tồn theo danh mục (`REP-003-Q35`) | **Hoãn** khỏi `WP-33` | đã làm không có bộ lọc |
| 6 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? | **Cho xoá**, sau `pg_dump` | chưa đụng |
| 7 | Hook `guard-write-scope` chặn vai ghi `artifacts/<phiên>/` | **Sửa** (chỉ người sửa `.claude/**`) | `qa` dùng vùng `tools/probe-*.ps1` rồi xoá |
| 8 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký | **Đưa ra** | không chặn |
| 9 | `D-745` (7) cần máy đo giống production | Cấp **trước** release | đo trên máy dev |
| 10 | `pnpm build` cục bộ đỏ vì Windows không cho tạo symlink | **Bật Developer Mode** | không viết màn phiên này |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Chạy cả bộ integration để đóng lát `10` | `qa` / ORCH · đầu phiên sau |
| 2 | NFR-006 (xuất 12 tháng × 20 kênh dưới 60 s) chưa đo; chưa mở tệp xuất bằng Excel thật | `qa` · trước release |
| 3 | `rep-003` v0.32 và `REP-003-arch` v0.29 chưa qua `docrev`; chưa có `rev` cho code lát `10` | `docrev`, `rev` · trước khi đóng `W33-2` hoặc ở `W33-4` |
| 4 | `REP-003-arch` §6.3, §6.4, §9.2, §13 chưa cập nhật theo `D-767` | `arch` · đầu lát `11` |
| 5 | Tệp tồn kho ghi kho bằng GUID (K15) | lát `11` · trước release |
| 6 | `TC53` đỏ khi chạy lọc nhóm `TC*`, xanh khi chạy cả bộ: `NgayMoi()` đếm theo số ca đã chạy nên ngày có thể rơi vào Chủ nhật | `qa` · khi chạm lớp này |
| 7 | `TC-35` vế `ACC-001` chưa kiểm được (chưa có `modules/AccountingHub`); `TC-11` mới quét assembly `Domain` | `qa` · khi có module |
| 8 | Chưa chạy `DbMigrator` trên DB dev nên role `admin` chưa có quyền mới (lát `9a`, `DriftInspect`, `Export`) | `be` · trước khi thử `F1` |
| 9 | Job dọn muốn xoá thật phải mở việc riêng, đủ bốn điều kiện ở `D-765` | ngoài `WP-33` |
| 10 | Nợ 1, 2, 3, 4 của [handover N339](handover-n339.md) §5 và nợ ca ở testplan §33.4, chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Chạy cả bộ `dotnet test test/eCommerce.IntegrationTests` sớm, tách rời (khoảng 42 phút). Xanh thì đóng lát `10`.
- Rồi lát `11` theo `D-767`: `arch` → `ba` → `be` → `qa`. Ca `TC44_controller_dung_6_route__khong_route_nao_khac` sẽ đỏ, đúng như dự kiến: sửa thành 7 route.
- Sau đó lát `8c` nếu `D-756` chưa được trả lời.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `be` | 3 | drift + job dọn; xuất tệp + `D-765`; quyền `D-766` |
| `qa` | 5 | ghim route; ca lát `10`; bốn ca drift; sửa `TC34`; testplan |
| `decider` | 3 | `D-765`, `D-766`, `D-767` |
| `fe` | 1 | sinh `api-client` |
| `ba` | 2 | `rep-003` v0.32, số đo |
| `arch` | 2 | `REP-003-arch` v0.29, §9.1 |

`artifacts/agents/canh-bao.jsonl` không có dòng nào trong khung giờ phiên này. Hạn mức `/usage`: chưa đo.

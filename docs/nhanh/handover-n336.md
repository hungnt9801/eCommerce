# Handover N336 — chuỗi `gd3-3` / hàng `W33-2` — lát `8b` và `9a` đóng, `NFR-013` vẫn không đạt

> Phiên `N336` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 01/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`4718b773`): build 0 error 7 warning · unit 7183/7183 · hook test 49/49 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0.

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau ca `9a`) | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | **7199/7199** (+16) |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, `5fa0484e`) | **1416/1416**, 0 skip, 38 phút 31 giây (+20) |
| `tools/kiem-openapi-drift.ps1` (sau khi sinh lại) | 0 lệch, 140 path (trước 135) |
| `pnpm typecheck` (`apps/admin-web`) | exit 0 |
| `npm --prefix tools run check:mermaid` | 215 khối, 0 lỗi |
| `NFR-013`, có dữ liệu bán ([testplan](../tests/REP-003-testplan.md) §28) | **không đạt**: 73,6–80,5 s, ngưỡng 30 s (trước `8b`: 163,9–192,5 s) |
| `NFR-013`, không có dữ liệu bán | 26,3–34,2 s; hai lượt trên 30 s đo lúc tải ngoài 32–34 % |
| `EXPLAIN` câu dấu vân, tổng năm bảng, cả quý | 1,29 và 1,39 s (điều kiện ≤ 10 s) |
| Đối chứng âm `NC-360`…`NC-373` | 14/14 đỏ rồi xanh (testplan §29) |
| `tools/kiem-tat-ca.ps1` · `pnpm lint`, `test`, `build` | **không chạy** |

- **Lát `8b` đóng:** đo lại xong, entity theo dõi lúc so từ 620.435 còn 1. Số đo không cho bỏ lát `8c`.
- **Lát `9a` đóng** (`4a71a4cb`, ca `5fa0484e`): năm route `GET /api/v1/reports/inventory-turnover…`, hai quyền mới, 0 migration. Mã khoảng 700 dòng, vượt ước lượng 550.
- Tài liệu: `rep-003` v0.26, [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.23.

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**. Còn lại theo thứ tự: `9b` → `9c` → `10` → `8c`.
- Ca còn nợ của lát `7b` ([testplan](../tests/REP-003-testplan.md) §24.5): `TC-58` (iii), `TC-50` (i), `TC-47`, `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv) phần kênh. Phải trả trước khi đóng `W33-2`.
- Phần xuất tệp của `TC-12`, phần nhãn và nút của `TC-40`, `D-724` ⑥: thuộc lát `10` và `F1`.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-757` | TẠM CHỐT (DEC) | Hàng chậm: hàng không bán xếp đầu; thêm route `slow-moving/cost` cho bản có giá trị tồn |
| `D-758` | TẠM CHỐT (DEC) | `HasOpenMismatch` của báo cáo tồn xét cả ảnh tồn ngày `PeriodStart − 1`, không xét làn kênh |
| `D-759` | TẠM CHỐT (DEC) | Hoãn lọc theo danh mục; `BatBuocCoGiaVon` xét cả kỳ, không theo bộ lọc |

Cả ba đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-756`: giữ ngưỡng 30 s của chốt kỳ hay nới? | **Nới lên 120 s** và bỏ `8c` (con số do ORCH đề xuất sau số đo 80,5 s; DEC khuyến nghị nới, số 180 s của DEC viết trước khi đo `8b`). Đo lại trên máy giống production. Không trả lời thì 30 s vẫn hiệu lực và `8c` được làm | đo `8b`, làm `9a` |
| 2 | `D-757`, `D-758`, `D-759`, và `D-754`, `D-755` | **Chấp nhận** | đã code `8b`, `9a` |
| 3 | `D-752`, `D-753`, `D-740`…`D-751` | **Chấp nhận** | đã code |
| 4 | Ký các dòng chờ ký ở `rep-003` §15.4, gồm #12…#15 | **Ký** sau khi `docrev` đã qua | không chặn code trên nhánh; chặn merge `main` |
| 5 | Lọc báo cáo tồn theo danh mục làm lúc nào (`REP-003-Q35`)? | **Hoãn** khỏi `WP-33` | đã làm không có bộ lọc |
| 6 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | chưa đụng |
| 7 | Hook `guard-write-scope` chặn ghi thư mục tạm khi đường dẫn viết bằng tên dài | **Sửa** (chỉ người sửa `.claude/**`) | vai dùng tên rút gọn |
| 8 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`) | **Đưa ra** | không chặn |
| 9 | `D-745` (7) cần máy đo giống production | Cấp **trước** release | đo trên máy dev |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Chưa chạy `DbMigrator` trên DB dev nên role `admin` chưa có hai quyền mới | `be` · trước khi thử `F1` |
| 2 | `kiem-tat-ca.ps1`, `pnpm lint`/`test`/`build` chưa chạy dù `schema.d.ts` đã đổi | `ORCH` · trước khi đóng `W33-2` |
| 3 | `BatBuocCoGiaVon = true` gần như luôn nhận `0018` ở tenant bán online, tới khi `WP-55` ghi kho lên đơn | `ba`, `fe` · khi làm `F1` |
| 4 | API `9a` không trả số tổng theo kho; FE không được tự cộng một trang rồi coi là tổng | `arch`, `fe` · trước `F1` |
| 5 | `8c` chưa có ca riêng ở `rep-003` §14.1 (hiện trỏ `D-755` ⑥) | `ba` · khi bắt đầu `8c` |
| 6 | `NC-358` chỉ đột biến câu đọc fact ở `NapUngVienAsync`; `NapNgayCuAsync` chưa có đối chứng âm riêng | `qa` · trước khi đóng `W33-2` |
| 7 | `rep-003` v0.16…v0.26 và `REP-003-arch` v0.13…v0.23 chưa qua `docrev` | `docrev` · trước khi trình ký |
| 8 | Bộ B của `NFR-013` chưa đo được trên máy rảnh cả ba lượt; chỉ cần nếu số này quyết định việc gì | `qa` · tuỳ câu trả lời 1 |
| 9 | Nợ 5, 6, 8, 9, 10 của [handover N335](handover-n335.md) §5, chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Làm `9b` (API kênh): `REP-003-arch` §9.1 hàng `9b`; `HasOpenMismatch` chỉ xét `HieuSuatKenh`. Sau đó `9c`.
- Đổi DTO thì chạy `tools/kiem-openapi-drift.ps1` hai lần (lần đầu sinh lại, lần hai phải xanh).
- Gọi vai ghi tệp lần lượt, không song song.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `qa` | 2 | đo `NFR-013`; ca và đối chứng âm `9a` |
| `be` | 2 | code `9a`; sửa theo `D-757`…`D-759` |
| `decider` | 1 | `D-757`…`D-759` |
| `ba` | 2 | `rep-003` v0.26; một lượt sửa hẹp |
| `arch` | 2 | v0.23; một lượt sửa hẹp |

Hạn mức `/usage`: chưa đo.

Cảnh báo ghi ngoài vùng trong phiên: **2, đều giả**. Lượt sửa hẹp của `ba` và `arch` bị gọi song song nên hook gán tệp của vai này cho vai kia. Đã soát diff: mỗi tệp chỉ có đúng phần giao cho vai của nó; không `git restore`.

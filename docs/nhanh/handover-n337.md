# Handover N337 — chuỗi `gd3-3` / hàng `W33-2` — lát `9b` (API hiệu suất kênh) đóng

> Phiên `N337` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 01/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`26534a1d`): build 0 error 7 warning · unit 7199/7199 · hook test 49/49 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0. Integration không chạy lại ở baseline (code như phiên trước).

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (cuối phiên) | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | **7235/7235** (+36) |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, `a086425d`) | **1438/1438**, 0 skip, 1 giờ 5 phút (+22 ca; phiên trước 38 phút) |
| `tools/kiem-openapi-drift.ps1` (sau khi sinh lại) | 0 lệch, 146 path (trước 140) |
| `pnpm typecheck` · `pnpm lint` (`apps/admin-web`) | exit 0 · 0 error, 22 warning |
| `pnpm test` | lượt 1: 604/605 (chạy cùng lúc với integration, tên ca đỏ không ghi lại); lượt 2: **605/605** |
| `pnpm build` | **exit 1**: biên dịch và sinh trang xong, đỏ ở bước chép `standalone` (`EPERM: symlink`, Windows) |
| `check:mermaid` | 215 khối, 0 lỗi |
| Đối chứng âm `NC-374`…`NC-394` | 21/21 đỏ rồi xanh ([testplan](../tests/REP-003-testplan.md) §30); ORCH chạy lại một đột biến: đỏ 1/36 rồi xanh |
| `check-agent-artifact.ps1 -Kind testplan` · `-Kind decision` | exit 0 · exit 0 |
| `tools/kiem-tat-ca.ps1` | **không chạy** |

- **Lát `9b` đóng** (`fff04038`, ca `a086425d`): sáu route `GET /api/v1/reports/channel-performance…`, 0 migration, 0 mã lỗi mới, 0 gói mới.
- Mã trong `modules` và `src`: 827 dòng thêm, vượt ước lượng 500 và mức ~600 dòng mỗi PR.
- Tài liệu: `rep-003` v0.27, [`REP-003-arch`](../features/reporting/REP-003-arch.md) v0.24.

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**. Còn lại theo thứ tự: `9c` → `10` → `8c`.
- Ca còn nợ của lát `7b` ([testplan](../tests/REP-003-testplan.md) §24.5): `TC-58` (iii), `TC-50` (i), `TC-47`, `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv) phần kênh. Phải trả trước khi đóng `W33-2`.
- Phần xuất tệp của `TC-12`, `TC-39`, `TC-59`, phần nhãn và nút của `TC-40`, `D-724` ⑥: thuộc lát `10` và `F1`.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-760` | TẠM CHỐT (DEC) | API kênh giữ sáu route (thêm `summary/margin`, `trend/margin`), trang có cờ đọc, `trend` là danh sách trần |
| `D-761` | TẠM CHỐT (DEC) | `ReadModelBeforeChannelReport` xét cả kỳ chốt và ngày có đơn; tổng kỳ thiếu ngày vẫn trả số kèm cờ |

Cả hai đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md).

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-756`: giữ ngưỡng 30 s của chốt kỳ hay nới? | **Nới lên 120 s** và bỏ `8c` (số đo lớn nhất 80,5 s). Đo lại trên máy giống production. Không trả lời thì 30 s vẫn hiệu lực và `8c` được làm | làm `9b` |
| 2 | `D-760`, `D-761`, và `D-757`…`D-759`, `D-754`, `D-755` | **Chấp nhận** | đã code |
| 3 | `D-752`, `D-753`, `D-740`…`D-751` | **Chấp nhận** | đã code |
| 4 | Ký các dòng chờ ký ở `rep-003` §15.4, gồm #12…#17 | **Ký** sau khi `docrev` đã qua | không chặn code trên nhánh; chặn merge `main` |
| 5 | Lọc báo cáo tồn theo danh mục làm lúc nào (`REP-003-Q35`)? | **Hoãn** khỏi `WP-33` | đã làm không có bộ lọc |
| 6 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | chưa đụng |
| 7 | Hook `guard-write-scope` chặn ghi thư mục tạm | **Sửa** (chỉ người sửa `.claude/**`) | `qa` đặt script tạm trong vùng `tools/probe-*.ps1` rồi xoá |
| 8 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`) | **Đưa ra** | không chặn |
| 9 | `D-745` (7) cần máy đo giống production | Cấp **trước** release | đo trên máy dev |
| 10 | `pnpm build` cục bộ đỏ vì Windows không cho tạo symlink | **Bật Developer Mode** trên máy dev | đã có `typecheck` xanh và bước biên dịch xong |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Chưa chạy `DbMigrator` trên DB dev nên role `admin` chưa có quyền mới của lát `9a` | `be` · trước khi thử `F1` |
| 2 | `kiem-tat-ca.ps1` chưa chạy, `pnpm build` chưa xanh, dù `schema.d.ts` đã đổi | `ORCH` · trước khi đóng `W33-2` |
| 3 | `IsIntraday = false` và `LatestRunStatus` bỏ qua lượt đối chiếu chưa có ca riêng | `qa` · trước khi đóng `W33-2` |
| 4 | Một ca `pnpm test` đỏ một lượt rồi xanh, chưa biết tên | `qa` · khi chạy cổng đầy đủ |
| 5 | Integration cả bộ tăng từ 38 phút lên 1 giờ 5 phút, chưa tìm nguyên nhân | `qa` · trước khi đóng `W33-2` |
| 6 | `rep-003` v0.16…v0.27 và `REP-003-arch` v0.13…v0.24 chưa qua `docrev` | `docrev` · trước khi trình ký |
| 7 | `BatBuocCoGiaVon = true` gần như luôn nhận `0018` ở tenant bán online, tới khi `WP-55` ghi kho lên đơn | `ba`, `fe` · khi làm `F1` |
| 8 | API `9a` không trả số tổng theo kho; FE không được tự cộng một trang rồi coi là tổng | `arch`, `fe` · trước `F1` |
| 9 | `8c` chưa có ca riêng ở `rep-003` §14.1 | `ba` · khi bắt đầu `8c` |
| 10 | Nợ 6, 8, 9 của [handover N336](handover-n336.md) §5, chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Làm `9c` (tuổi tồn: `TinhTuoiTon`, `GET aging`): `REP-003-arch` §9.1 hàng `9c`, §6.4 hàng `aging`. Sau đó `10`.
- Đổi DTO thì chạy `tools/kiem-openapi-drift.ps1` hai lần.
- Cả bộ integration hơn một giờ: chạy tách rời bằng Git Bash (`C:\Program Files\Git\bin\bash.exe`, không phải `bash.exe` của WSL), ghi exit ra tệp rồi chờ.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | code `9b`; sửa theo `D-761` |
| `decider` | 1 | `D-760`, `D-761` |
| `qa` | 1 | ca và đối chứng âm `9b`, khoảng 2 giờ |
| `ba` | 2 | `rep-003` v0.27; ghi số integration |
| `arch` | 2 | v0.24; ghi số integration |

Hạn mức `/usage`: chưa đo. Cảnh báo ghi ngoài vùng trong phiên: 0.

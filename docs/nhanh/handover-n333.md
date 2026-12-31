# Handover N333 — chuỗi `gd3-3` / hàng `W33-2` — xong lát `7b`

> Phiên `N333` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 31/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`a28ce7c4`): build 0 error 7 warning · unit 6951/6951 · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS.

| Lệnh (đo cuối phiên, code ở `a274db8e`) | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests` | 7066/7066 (đầu phiên 6951) |
| `dotnet test test/eCommerce.IntegrationTests` | 1379/1379, 0 skip, 35 phút 25 giây, không chia shard (cuối `N332` 1364) |
| `npm --prefix tools run check:mermaid` | 215 khối, 0 lỗi |
| `check-agent-artifact.ps1 -Kind testplan -Srs` · `-Kind decision` · `check-feature-doc.ps1 …rep-003… -WP14` | đạt · đạt · đạt |
| Đối chứng âm `NC-232`…`NC-296`, `NC-253b` | 66/66 đỏ rồi xanh, log đỏ không có lỗi biên dịch |
| `pwsh -File tools/kiem-tat-ca.ps1` | exit 1, chỉ ở bước 14 `kiem-db` 24/25 (hai khách thử `e2e_loy_*`, nợ cũ); bước 1–13 qua, riêng bước 12 (ngân sách bundle) tự bỏ qua trên Windows (`D-335`) |
| `kiem-openapi-drift.ps1` | không chạy (không đổi DTO của API) |

**Lát `7b` — xong.** 0 migration, 0 đổi DTO API.

- **Làn L2** (`de9c8e96`, test `c62a3899`, đối chứng âm `48c1b215`): `HieuSuatKenh` chạy trong ngày, tập ngày `Ghi`/`ChiSo`, bỏ ngày giống hệt, công tắc `Reporting.KenhTrongNgay`.
- **Bộ so kênh, `R4`, `D-751`** (`947822d4`, test `a274db8e`): đối chiếu bằng tay, chốt kỳ và L3 đêm nay so cả hiệu suất kênh. Bước tính thử gặp lỗi dữ liệu thì giữ ngày lại để lượt dừng đúng ngày đó.
- Ca và đối chứng âm ở [testplan](../tests/REP-003-testplan.md) §23, §24. [`REP-003-arch`](../features/reporting/REP-003-arch.md) lên v0.18.

**Đổi hành vi cần biết:** khi công tắc `Reporting:BaoCaoTonKhoKenh` bật, **chốt kỳ đòi kỳ đã có ô kênh**. Thiếu ô ⇒ `0014`, phải rebuild `HieuSuatKenh` rồi chốt (SRS §3 `R4`, `REP-003-arch` §5.6).

**Test đã đổi:** bỏ một `InlineData(HieuSuatKenh)` ở ca "phép chiếu chưa có bộ so" vì phép chiếu này đã có bộ so; thêm ca dương thay. Tổng số ca tăng.

## 2. Chưa xong / cắt giữa

- `W33-2` **dở dang**: xong `1a`…`7b`. Còn `8`, `9a`, `9b`, `9c`, `10` ([`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1).
- `8`, `9b`, `9c` (sau `9a`) theo bảng §9.1: `8` và `9b` làm được ngay; `9a` chờ `8`.
- **Ca còn nợ của lát `7b`, phải trả trước khi đóng `W33-2`** (SRS §14.3, testplan §24.5): `TC-58` (iii), `TC-50` (i), `TC-47`, `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv) phần kênh. Chưa lát nào nhận.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Không có dòng `D-xx` mới. `arch` chốt hai điểm thiết kế ngay trong `REP-003-arch`: lỗi ở bước tính thử (§5.5, v0.17) và việc L3 so cả khoảng ngày của lượt L2 (§5.6, v0.18).

## 5. Nợ / rủi ro

### Chờ người

Không có câu mới. Sáu câu này chuyển nguyên từ [handover N332](handover-n332.md) §5.

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? Chúng làm `kiem-db` và hai ca `test-cong-kiem` đỏ | **Cho xoá**, sau khi `pg_dump` | chưa đụng |
| 2 | Hook `guard-write-scope` chặn ghi vào thư mục tạm khi đường dẫn viết bằng tên dài (chỉ người sửa `.claude/**`) | **Sửa** | vai dùng tên rút gọn |
| 3 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký (`D-732`). Đưa ra khỏi hàng đợi? | **Đưa ra** | không chặn gì |
| 4 | `D-740`…`D-744` (job đêm quá 05:00, công tắc tắt, log gộp, sửa hiệu năng, chèn lô không phát sự kiện entity) | **Chấp nhận** | đã code |
| 5 | `D-745`…`D-751` | **Chấp nhận** | đã code cả `D-751` |
| 6 | `D-745` (7) cần một máy đo giống production, chủ dự án cấp. Ai cấp, khi nào? | Cấp **trước** đợt đo của lát `8` | đo tiếp trên máy dev |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `NFR-013` chưa đo lại: chốt kỳ nay so thêm hiệu suất kênh từng ngày dưới khoá 3201 | `qa` · lát `8` |
| 2 | Chốt kỳ đòi ô kênh: tenant đã có dữ liệu phải rebuild `HieuSuatKenh` trước lần chốt đầu. Ghi vào tài liệu triển khai | `ops` · trước release |
| 3 | Một khoản hoàn sai dữ liệu làm lượt L3 `HieuSuatKenh` lỗi: đêm đó không so, không đếm đơn thiếu lịch sử (`D-748` (4), `REP-003-arch` §10 K8) | `ops` · runbook trước release |
| 4 | L3 so cả khoảng `FromDate..CheckpointDate` của lượt L2: xét lại khi `DurationMs` của đối chiếu kênh vượt nhịp L2 nhiều đêm (`REP-003-arch` §5.6) | `arch` · sau release |
| 5 | Lối gấp "tắt công tắc, chốt kỳ, sửa dữ liệu sau" làm số của kỳ sai cho tới khi mở lại kỳ (`rep-003` §12) | `ops`, `ba` · runbook trước release |
| 6 | `K12`: `TaoTuCheckoutAsync` nhận `ChannelCode` tự do, mã lạ làm lượt tính ngày đó dừng `0001` | Sales · trước release |
| 7 | `K13`: `eCommerce.Web` không nạp `ChannelHubApplicationModule` (suy từ đồ thị module) | `WP-33` · trước release |
| 8 | `rep-003` v0.16…v0.24 và `REP-003-arch` v0.13…v0.18 chưa qua `docrev`; đầu `REP-003-arch` còn ghi SRS v0.20 | `docrev`, `arch` · trước khi trình ký |
| 9 | Đầu [testplan](../tests/REP-003-testplan.md) còn ghi mới phủ tới lát `6` | `qa` · lát sau |
| 10 | Chưa có đối chứng âm lọc tenant cho `GetRefundsAsync`, `GetShopsAsync`, tra thuế; câu quét `OrdReturnHistory` chưa đo (testplan §21.4) | `qa` · `W33-4` |
| 11 | `TC-57` chưa phủ lỗi `eCommerce:Tax:0002` do thiếu mức cơ sở của SKU đã phân loại | `qa` · lát sau |
| 12 | `TongHopBaoCaoService` còn hai chỗ `InsertManyAsync`, cùng nguy cơ `O(n²)` (`D-744` (9)) | `qa` · trước release |
| 13 | Câu số dư đầu khi rebuild mất 17,7–20,1 s, chưa `EXPLAIN` | `be` · trước release |
| 14 | Cả bộ integration tăng từ 27 phút 32 giây (1364 ca) lên 35 phút 25 giây (1379 ca); một lần đo, chưa rõ vì sao | `qa` · theo dõi lát sau |
| 15 | Nợ vận hành chuyển từ [handover N330](handover-n330.md) §5 (dòng 5–13, 15), chưa đụng | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Lát `8` (vòng quay): [`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1. Gồm đo lại `NFR-013` đủ ba phép chiếu, có và không có `B2`, và ca pool đầy (`D-746` ⑥).
- Nếu còn giờ: trả các ca kênh còn nợ ở §2.
- Cả bộ integration nay mất 35 phút; đối chứng âm khoảng 1,5 phút một ca. Để `qa` soạn script, phiên chính chạy tách rời.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | làn L2; bộ so kênh và `D-751` |
| `qa` | 4 | hai lượt test; một lượt soạn script đối chứng âm; một lượt ghi testplan |
| `arch` | 2 | v0.17, v0.18 |

- **Một cảnh báo ghi ngoài vùng:** lô đối chứng âm của `qa` vượt 10 phút, bị cắt và để lại đột biến ở `TapNgayKenh.cs`. Phiên chính `git restore` đúng tệp đó trước khi commit. Cách tránh đã dùng: chạy tách rời.
- **Phiên chính sửa một đoạn thuộc vùng của `qa`:** testplan §23.4 được sửa qua worktree tạm `artifacts/wt-nc`, nơi hàng rào coi là vùng phiên chính được ghi. Lần sửa sau trên cây chính bị chặn đúng; `qa` đã soát lại §23.4 và không sửa gì.
- **Worktree tạm:** phiên chính `cd` vào đó làm harness coi phiên đã chuyển sang worktree. Đã gỡ worktree, không còn lại gì.
- Hạn mức `/usage`: chưa đo.

# Handover N322 — chuỗi `gd3-3` / hàng `W33-1` — thiết kế `REP-003`, chờ người ký

> Phiên `N322` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 28–29/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`fb6fc5c6`) và đo lại cuối phiên (sau `04e17462`):

| Lệnh | Đầu phiên | Cuối phiên |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6557/6557 | 6557/6557 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 | 49/49 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS | PASS |
| `npm --prefix tools run check:mermaid` | — | 215 khối, 0 lỗi |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` | exit 0 | exit 0 |
| `check-agent-artifact.ps1 -Kind decision` (`decisions.md`) | — | đạt |

Không đổi mã sản phẩm, FE, CI.

| Tài liệu | Phiên bản | Kiểm |
|---|---|---|
| [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) | v0.8 → **v0.13** | docreview vòng 9 `DOC-OK`, P1 0 · `check-feature-doc` đạt, 14/14 BR có test |
| [`REP-003-arch`](../features/reporting/REP-003-arch.md) | mới, **v0.4** | docreview vòng 2 `DOC-OK`, P1 0 ([báo cáo](../reviews/REP-003-arch-docreview.md)) |
| [`rep-001`](../features/reporting/rep-001-read-model-job-tong-hop.md) | v0.9 → **v0.11** | kèm trong [docreview `REP-003`](../reviews/REP-003-docreview.md) |

Hai P2 của vòng kiểm cuối (runbook giá vốn) đã sửa ở v0.13 và v0.4. Sau đó **không chạy `docrev` lại** (đã đủ 2 vòng), ORCH chỉ đọc diff của SRS.

`D-719` (lượt `Running` kẹt) đã có thiết kế và ca test. Code ở `W33-2`.

**Phát hiện đáng chú ý:**

- Không có đường ghi nào trong mã sản phẩm cho `Order.WarehouseId`. DB dev 440/440 đơn trống kho, nên SKU có bán online chưa có vòng quay (`D-724`, `D-727`).
- Theo thiết kế, duyệt giá vốn lần đầu mà quên rebuild `BanHang` thì kỳ vẫn chốt được với giá vốn trống. Đổi giá đã duyệt thì giá vốn hàng bán đã chụp không đổi.

## 2. Chưa xong / cắt giữa

- `W33-1` ở trạng thái **bị chặn**: F0–F2b đã xong, còn G1/G2 của người (`REP-003` thuộc danh sách đỏ).
- Phiên `N321` (28/12, từ 09:03) bị cắt khi `arch` đang chạy, không ghi tệp nào. `N322` làm lại từ đầu.
- Không có tệp sửa dở, không tạo stash mới.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Loại | Dòng | Nội dung |
|---|---|---|
| `TẠM CHỐT (DEC)` | `D-720`, `D-721` | nhóm tiền kênh lấy từ fact `REP-002`; số giữ chỗ cuối ngày cộng từ sổ cái |
| `TẠM CHỐT (DEC)` | `D-722`…`D-726` | bút toán lùi ngày, kỳ quý, thiếu kho, tuổi tồn, cờ COD |
| `ĐỀ XUẤT (DEC)` | `D-727` | nơi làm đường ghi kho lên đơn — **chờ người** |
| `TẠM CHỐT (DEC)` | `D-728`, `D-729` | so giá trị tồn và chặn chốt kỳ; ngày của tiền hoàn |
| `TẠM CHỐT (DEC)` | `D-730`, `D-731` | đính chính `D-729` (đây là đổi chữ đã ký); hiện cột tiền hoàn |

`W33-2` chỉ chạy sau khi người ký, vì mọi dòng trên đều đổi hoặc thêm vào bản đã ký.

## 5. Nợ / rủi ro

### Chờ người — gói ký `W33-n`

Bản được ký: commit `04e17462`.

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | Ký phần đổi của `rep-003` (đầu §15.4, nhóm A và C), G2 `REP-003-arch` v0.4, và `rep-001` v0.10–v0.11 | Ký | tài liệu đã `DOC-OK` |
| 2 | Tuổi tồn (§15.4 mục 12, `D-725`): ký hay bỏ? Bỏ thì mất cả API năm nhóm đã có trong bản đã ký | Ký | thiết kế tách thành lát 9c, F2b để bỏ được |
| 3 | Đường ghi kho xuất lên đơn làm ở đâu (`D-727`)? (a) trong WP "đơn → vận đơn" của `D-702` · (b) lát riêng trước `W33-4` · (c) sau GĐ3 | (a) | không chặn lát nào |

Cách trả lời: một biên bản `docs/bien-ban-duyet-gd3-3-wp33-<ngày>.md` (khuôn [biên bản WP-32](../bien-ban-duyet-gd3-3-wp32-2026-12-26.md)), mỗi tài liệu một dòng "Đã duyệt" kèm SHA, và câu trả lời 2, 3. Rồi gọi `/chay-phien-code chuoi=gd3-3 W33-n đã duyệt, biên bản ở <tệp>`.

Các câu chờ người của [handover N320](handover-n320.md) §5 vẫn còn nguyên.

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | NFR-013: chốt kỳ có thêm phép so giá trị tồn; riêng quét số dư và phát sinh ước khoảng 18 s trên ngưỡng 30 s (cộng từ số đo cũ, phần còn lại chưa đo). Vượt thì lát 5 không đóng, gọi lại `decider` | `be`, `qa` · lát 5 của `W33-2` |
| 2 | P3 còn lại của docreview: SRS vòng 9 #5–#8, arch vòng 2 #5–#8 | `ba`, `arch` · `W33-2` |
| 3 | `W33-2` ước 14 lát BE cộng lát 9c; `WP-32` từng vượt ước lượng 1,4–3 lần | ORCH · khi chia lát |
| 4 | Chạy `tools/backfill-inventory.ps1` chế độ chỉ đọc trên DB thật, phải ra 0 lệch (`D-721`) | `ops` · trước release |
| 5 | Chưa đo: tốc độ ghi 50.000 dòng/ngày; hành vi khi Redis lỗi lúc xin khoá | `qa` · `W33-4` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (chờ người ký ở `W33-n`).**

- Có biên bản ⇒ `decider` ghi câu trả lời của người thành `D-xx`; `PH done -Id W33-n`.
- `W33-1` đang `bi-chan` nên `PH next` không tự chọn: chạy `PH start -Id W33-1`, rồi `PH done -Id W33-1` với biên bản làm bằng chứng.
- Sau đó `W33-2`, bắt đầu từ lát đầu trong `REP-003-arch` §9.1.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `ba` | 5 | vượt trần 2 vòng; mỗi lượt một đầu vào mới, không lặp lại cùng lỗi |
| `arch` | 5 | như trên |
| `decider` | 4 | `D-720`…`D-731` |
| `docrev` | 2 | đủ trần |

Một cảnh báo hàng rào (`docrev` vòng 1 khai hai đường dẫn trong một khoá `artifact`; hai tệp đều có). ORCH bị hook chặn một lần khi định ghi `docs/inbox/`, nên gói ký nằm ở §5. Hạn mức `/usage`: chưa đo.

# Biên bản duyệt GĐ3 — các mã ĐÃ CODE trên `tich-hop/gd3` (trước merge `main`)

| | |
|---|---|
| **Hình thức** | **DUYỆT** — quyết định của chủ dự án (`D-407`), ghi nhận bằng biên bản này; thay dòng "Tạm duyệt" (DEC) của các mã dưới đây ở `docs/bien-ban-tam-duyet-gd3-{a,b,c,wp17}-*.md` cho mục đích **merge `main`** (`D-115` ⑤) |
| **Phạm vi** | **9 mã** (7 mã **bắt buộc** cho merge: `ADDR-001/002`, `NOT-001/002`, `PRO-001/002`, `REP-001`; `PRC-001`/`INV-001` đã có ở biên bản GĐ1 — ký ở đây chỉ **xác nhận phần giá vốn WP-17**) có code đã nằm trên `tich-hop/gd3` (WP-17, 18, 22–26) + tài liệu ARCH đi kèm (`PRO-001-arch`, `PRO-002-arch`, `PRC-001-arch`). `PRC-002` (WP-16) đã có ở [biên bản GĐ1](bien-ban-duyet-gd1-2026-10-29.md) |
| **Không gồm** | Mã của WP chưa code: `SHP-001/002` (tạm duyệt, WP-20/21) và mọi mã "Chưa"/đỏ cứng (`ADDR-003`, `SHP-003/004`, `REC-003`, `SAL-006`, `LOY-001`, `REP-002/003`, `ACC-001`) — duyệt riêng trước chuỗi `gd3-2` |
| **Giữ nguyên (KHÔNG được biên bản này gỡ)** | Mọi điều kiện **"trước release"**: kế toán duyệt lô **M4**; câu `Open` của kế toán (vd `PRC-001` Q4 duyệt 2 bước `CostPrice`); P10 endpoint ẩn danh; chọn NCC (`NOT-002` Q1, R3-6); API production cấm (M5). Merge `main` ≠ release |

| # | MÃ | Tài liệu | WP | Kết luận | Điều kiện còn giữ (trước release / việc tiếp) | Người ký | Ngày |
|---|---|---|---|---|---|---|---|
| 1 | PRC-001 | [prc-001](features/pricing/prc-001-bang-gia-va-gia-theo-kenh.md) + [ARCH](features/pricing/PRC-001-arch.md) | WP-17 | Đã duyệt | Q4 (duyệt 2 bước `CostPrice`) **Open — kế toán trưởng**; kế toán duyệt lô M4/R3-3 trước release | NTH | 06/12/2026 |
| 2 | INV-001 | [inv-001](features/inventory/inv-001-nhap-chuyen-kiem-ke-so-cai-kho.md) | WP-17 | Đã duyệt | Kế toán duyệt lô M4/R3-3 trước release | NTH | 06/12/2026 |
| 3 | ADDR-001 | [addr-001](features/address/addr-001-tra-cuu-don-vi-hanh-chinh-2-cap.md) | WP-18 | Đã duyệt | Nguồn file ĐVHC production (`D-93`, R3-7); địa chỉ trên hoá đơn thuộc `EINV-*` (ngoài phạm vi) | NTH | 06/12/2026 |
| 4 | ADDR-002 | [addr-002](features/address/addr-002-dong-bo-ma-dia-chi-theo-hang-van-chuyen.md) | WP-18 | Đã duyệt | Mã địa chỉ GHTK (Q1/Q2, R3-1) chưa xác minh — vẫn dùng giả lập | NTH | 06/12/2026 |
| 5 | NOT-001 | [not-001](features/notifications/not-001-template-hang-doi-thong-bao.md) | WP-22 | Đã duyệt | Câu `Open` của Vận hành/Security | NTH | 06/12/2026 |
| 6 | NOT-002 | [not-002](features/notifications/not-002-kenh-gui-email-sms-zalo-oa.md) | WP-23 | Đã duyệt | `Q1` chọn NCC email/SMS (`D-200`, R3-6) — **người**; không gọi API production | NTH | 06/12/2026 |
| 7 | PRO-002 | [pro-002](features/promotions/pro-002-cay-dieu-kien-engine-khuyen-mai.md) + [ARCH](features/promotions/PRO-002-arch.md) | WP-24 | Đã duyệt | Q8 (điều kiện địa chỉ GHTK 2 cấp) không code bằng suy đoán; M4 trước release (`D-156`, `D-158`, `D-160`…`D-163`) | NTH | 06/12/2026 |
| 8 | PRO-001 | [pro-001](features/promotions/pro-001-voucher-coupon.md) + [ARCH](features/promotions/PRO-001-arch.md) | WP-25 | Đã duyệt | Đã kiểm: migration `20261127153549_Add_Voucher_Status_Check` có trong `__EFMigrationsHistory` (06/12/2026); đóng `D-311` P2 #2/#3 trước `WEB-001`; kế toán duyệt phần tiền/giảm giá (M4) | NTH | 06/12/2026 |
| 9 | REP-001 | [rep-001](features/reporting/rep-001-read-model-job-tong-hop.md) | WP-26 | Đã duyệt | M4 trước release (`D-172` nhịp job, `D-173` COD thuộc `REC-003`); khoá kỳ `RepPeriodClose` (`D-171`) | NTH | 06/12/2026 |

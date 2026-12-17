# Biên bản đóng chuỗi gd3-2 — GĐ3 đợt 1 (WP-53, WP-19, WP-31, WP-20, WP-21)

- Ngày: 17/12/2026 · Căn cứ: `D-424`, `D-407`, `D-422`, `D-496`, `D-555`, `D-560`
- Biên bản duyệt mã: [bien-ban-duyet-gd3-2-2026-12-16](bien-ban-duyet-gd3-2-2026-12-16.md) (ADDR-003, LOY-001, SHP-001, SHP-002, WEB-001 — NTH)

## 1. Kết quả

| Mục | Bằng chứng |
|---|---|
| WP đã code + đóng | WP-53 (đổi mật khẩu lần đầu), WP-19 `ADDR-003`, WP-31 `LOY-001`, WP-20 `SHP-001`, WP-21 `SHP-002`; hàng vá `W19-v`, `W19-p`, `W20-p`, `W52-y9` |
| G6 CI Linux từng WP | WP-53 `48679069386` · WP-19 `48878064178`, `49562925324` · WP-20 `49154655699`, `49619804834` · WP-21 `49420760023` · Y9 `49687716058` — đều 27/27 |
| PR gộp #29 | `cong-15-buoc` (bước [6] chế độ PR gộp đạt mọi WP), `docker-build`, `openapi-drift`, `e2e-playwright` xanh; `cong-tai-lieu` (không bắt buộc) đỏ theo thiết kế `D-422`; **không dùng quyền admin** |
| Merge | merge commit `a60b4c28` |
| CI đầu trên main | run `49795102428`: attempt 1 đỏ ở bước 6c cài Chromium (hạ tầng runner, không có lỗi mã); attempt 2 cùng commit xanh; `docker-build` `49795102435` xanh |

## 2. Quyết định người trong chuỗi

P13 điểm thưởng (`W31-0n`, giá trị mẫu thận trọng) · chưa có sandbox GHN, code với giả lập (`W20-0n`) · đặc tả `WEB-001` (`W53-0n`) · `D-511` chọn (a′) · P10 để sang `gd3-3` · xác nhận `D-468` (`D-555`) · trần CI `cong-15-buoc` 30 → 45 phút (`D-554`).

## 3. Chuyển sang chuỗi gd3-3

- P10: endpoint webhook ẩn danh `SHP-002` (khi có payload + chữ ký thật của hãng).
- 6 mã đỏ cứng cần người + kế toán ký: `SHP-003`, `REC-003`, `SAL-006`, `REP-002`, `REP-003`, `ACC-001`; `SHP-004` chờ GHTK (R3-1).
- WP hạ tầng: `cong-15-buoc` đã tới 83 % trần 45 phút — giảm thời gian integration mà không nới kiểm; ổn định bước cài Chromium và `next/font` trên CI; nâng action Node 20 lên bản mới.
- Danh sách WP của chế độ PR gộp chỉ lấy WP có hàng `dong-wp` xong (khe `D-422`, `D-496`).

## 4. Điều kiện trước release (giữ nguyên)

Kế toán duyệt M4 (`LOY-001`) và cờ `IsConfirmedByCarrier` (`D-550`); PII `freeText` (R3-5) và `D-468`; nguồn ĐVHC production (R3-7); sandbox GHN, cấm API production (R3-2, M5); P4 ghi nhận doanh thu; `D-430` hết hạn khi bật PKCE; hàng đợi xem lại các quyết định TẠM CHỐT.

## 5. Kết luận

Chuỗi `gd3-2` đóng. Merge `main` ≠ release.

Người duyệt: NTH — 17/12/2026
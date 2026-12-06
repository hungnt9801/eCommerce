# Biên bản duyệt CI Linux — chuỗi ui-2 (WP-52)

- Ngày: 06/12/2026 · Nhánh: feat/ui-wp52-ci-linux · PR #24 → tich-hop/ui
- Căn cứ: `D-404`, `D-407`, `D-410`, `D-415`, `D-416`, `D-419`, `D-420`, `D-421`

## 1. Bản vá CI
Bước 11b của job `cong-15-buoc` được áp bằng tay trong một commit riêng `96fc399` (không gộp việc khác). Agent không sửa workflow.

## 2. Bằng chứng (CI là thẩm quyền theo `D-410`)
| Mục | Số đo |
|---|---|
| Run | `47546869970`, head `e520810`, `ubuntu-latest`, attempt 1 |
| `kiem-tat-ca.ps1 -DayDu` | 27/27 bước exit 0, 685 s, Evidence `Passed` |
| Bước 16 DataTable (`D-415`) | 2 story, mỗi story 3/3 lượt đạt |
| Bước 26 E2E | 8/8 |
| Bước 27 so ảnh + axe | 92 passed, 27/27 ảnh khớp, 27 axe |

## 3. Nợ ghi nhận
Job `e2e-playwright` đỏ attempt 1 (403 `Inventory:0003` ở bước setup tạo kho), xanh attempt 2 (8/8, cùng head). Đây là flake hạ tầng, không thuộc `-DayDu` (`D-421`). Nếu tái diễn ở PR vào main: chạy lại job, không bỏ qua cổng.

## 4. Kết luận
CI Linux xanh; required check của main đã được người xác nhận, không đổi branch protection. `U52-n1` đạt.

Người duyệt: NTH — 06/12/2026

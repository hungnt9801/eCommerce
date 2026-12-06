# Biên bản đóng chuỗi ui-2 (WP-52) — CI Linux + merge main

- Ngày: 06/12/2026 · Căn cứ: `D-404`, `D-407`, `D-415`, `D-416`, `D-419`–`D-423`

## 1. Kết quả
| Mục | Bằng chứng |
|---|---|
| CI Linux (U52-n1) | [biên bản CI](bien-ban-duyet-ui-2-ci-2026-12-06.md), run `47546869970` -DayDu 27/27 |
| Duyệt GĐ3 9 mã | [biên bản GĐ3](bien-ban-duyet-gd3-2026-12-03.md), NTH 06/12/2026 |
| MergeMain từng WP | 20/20 exit 0 (WP 16–18, 22–26, 41–52) |
| PR gộp #25 | run `47625517242`: `cong-15-buoc` 27/27 (bước [6] chế độ PR gộp, `D-422`), `docker-build`, `e2e-playwright` 8/8, `openapi-drift` xanh; chỉ `cong-tai-lieu` (không bắt buộc) đỏ theo thiết kế; **không dùng quyền admin** |
| Merge | merge commit `81672b6` |
| CI đầu trên main | run `47630492364` push: 3/3 job xanh (`cong-15-buoc` 15m26s, `e2e-playwright`, `openapi-drift`) |

## 2. Nợ chuyển tiếp
- Biên độ bundle mỏng (~4,7 KB dưới 204 800 B, route inventory/bill).
- Cảnh báo Node 20 bị khai tử của action `checkout`/`setup-dotnet`/`setup-node`/`upload-artifact` v4 — người nâng ở `ci.yml`.
- 10 cảnh báo CS8604 (Address, Sales) — xác nhận là cảnh báo cũ, dọn ở chuỗi sau.
- Workflow `cong-tai-lieu` đỏ trên PR gộp — cân nhắc dùng chung chế độ PR gộp của `D-422`.
- Stash `do-dang-truoc-U44-v` chứa `D-356` trùng số — đánh số lại khi lấy ra.

## 3. Kết luận
Chuỗi `ui-2` đóng. Merge `main` ≠ release: mọi điều kiện "trước release" của biên bản GĐ3 giữ nguyên.
Chuỗi kế tiếp (`gd3-2`) lấy nhánh gốc từ `main`.

Người duyệt: NTH — 06/12/2026
# Review N196 — U52-b6 (#20 mask value-row)

- Nhánh `feat/ui-wp52-ci-linux` · head `f84411a` · cây làm việc **chưa commit** (3 tệp trong phạm vi + tệp này).
- Phạm vi đã review: `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` (+4/−1) ·
  `apps/admin-web/e2e/visual/__screenshots__/20-report-inventory.png` (1 PNG, 99 718 → 99 716 B) ·
  `docs/ops/UI-52-deploy.md` (+4). Tổng **9 dòng text + 1 PNG**, **0 tệp ngoài phạm vi**.
- Bỏ qua theo giao: `tools/kiem-tat-ca.ps1` (instrumentation tạm), `agents/state/**`, `docs/agents/**`, `docs/nhanh/**`, `artifacts/**`.
- Bằng chứng đã đọc: CI `47539633054` bước 27 `1 failed · 91 passed` (chỉ #20, **1740 px**, 2 khối y=265..292:
  expected 15 px vs actual 46 px do bbox span rộng theo số chữ số); container `u52-sinh-anh` route **92/92** (lượt 1),
  story **390/390**; ảnh baseline mới; `StatCard.tsx:204-228`, `StatCard.css:19-32`, `tokens.css:132-133`;
  quyết định `D-416`, `D-418`, `D-419`.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | N/A domain; chỉ đổi mask ảnh + 4 dòng ghi chú ops. BR-04/05/08 (danh sách **236** ảnh) không chạm; không bỏ ca. |
| B. Tiền, tồn kho, dữ liệu | N/A — 0 `.cs`, 0 migration, không đổi sản phẩm. |
| C. Bảo mật & multi-tenant | N/A — không đổi quyền/tenant/secret. |
| D. Test & vận hành | `maxDiffPixelRatio 0.001` giữ nguyên (`playwright.visual.config.ts:52`); chỉ **1 PNG M**, tổng vẫn **236**; không `--update` ngoài #20; không đổi `ci.yml`. |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P3 | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts:224-229` | Chú thích gán `D-419 (N196)` nhưng `D-419` chốt ở N195 và phần ①(b)(2) chỉ liệt kê mask `thead` cho #20; mask `__value-row` + lệch 1740 px (lớp B) chưa có dòng quyết định riêng ⇒ khó truy vết theo `D-419` ⑥(8). | `docs/nhanh/decisions.md:447`; diff spec. | Thêm một dòng vào `D-419` (hoặc `D-420`) ghi lớp B + lý do tái sinh #20 trước merge; REV không sửa `docs/nhanh`. |
| 2 | P3 | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts:229` | Mask trọn hàng value cũng che `Skeleton` (cao 24 px, `StatCard.tsx:209-213`) trong khi hàng đã tải cao 28 px (`--leading-loose`) ⇒ nếu lượt chụp rơi vào trạng thái loading, dải mask đổi chiều cao. | `StatCard.css:19-32`, `tokens.css:132-133`; harness `manhinh.ts:110-131` chờ `networkidle` + `document.fonts.ready` nên rủi ro thấp. | Ghi nợ vào testplan nếu cần; không chặn merge. |

## Trả lời câu hỏi bắt buộc

1. **Bất biến dữ liệu: CÓ.** `.ui-stat-card__value-row` là `<span display:flex>` block-level trong `__body` (`display:block`)
   ⇒ bề rộng = bề rộng nội dung card (cố định ở viewport 1440), chiều cao = line box 28 px; **không** phụ thuộc số chữ số.
   Chỉ che vùng dữ liệu (`__value`/`__unit`/skeleton); **không** che nhãn (`__label` là sibling) hay khung `ui-card`.
   Ảnh baseline mới: 4 dải tím cùng bề rộng/chiều cao, nhãn 4 card + viền card vẫn hiển thị để so.
2. **KHÔNG** nới ngưỡng/BR-04/05/08, **KHÔNG** bỏ ca, **KHÔNG** `--update` ngoài 1 ảnh — `git status`: đúng **1 PNG M**,
   236 PNG, ngưỡng `0.001` không đổi, không chạm `ci.yml`.
3. Rủi ro còn lại: (a) chiều cao `tbody`/danh sách "sắp hết" vẫn là hàm của số dòng dữ liệu — mask tô theo bbox nên
   khi fixture trôi dải tím đổi cao (tiền lệ `D-396`); (b) ngày chụp đã mask; (c) xanh cuối phải là **một lượt CI
   bước 27 mới** (container 92/92 chỉ là bằng chứng phụ, `D-418`); (d) `#19` vẫn dùng `.ui-stat-card__value` hẹp —
   cùng rủi ro tiềm ẩn, ngoài diff N196.
4. **KHÔNG** thay đổi sản phẩm/migration/gói/`ci.yml` — `git status` chỉ 3 tệp phạm vi (+ tệp review này): 0 `.cs`,
   0 migration, 0 `package.json`/lock, 0 workflow.

graph: codegraph_explore "StatCard ui-stat-card__value-row StatCard.tsx StatCard.css" -> `__value-row` là `<span display:flex>` block-level trong `__body` (display:block), chứa `__value` + `__unit`; bề rộng theo card, không theo chữ số.

## Kết luận

VERDICT: PASS

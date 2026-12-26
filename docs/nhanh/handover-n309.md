# Handover N309 — chuỗi `gd3-3` / hàng `W30-4b` — tối ưu bảng 1000 dòng (`D-660`)

> Phiên `N309` · WP-30 · nhánh `feat/gd3-wp30-rma` · ngày 26/12/2026. Mã đo: `b7d9eaa0`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, `4802fada`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6186/6186 |
| `packages/ui`: `pnpm test` · `typecheck` · `lint` | 897/897 · 0 · 0 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |

Thay đổi:

- `ds` (`1b4ba89b`): mỗi dòng của thân bảng ảo hoá được memo, cuộn chỉ dựng dòng mới vào cửa sổ. `Checkbox` thêm prop `formControl` (mặc định `true`); ô chọn dòng của `DataTable` dùng `false` nên không còn dựng `<input>` ẩn. Đặc tả [`docs/ui/04-primitive.md`](../ui/04-primitive.md) đã thêm prop.
- `qa`: [testplan](../tests/W30-4b-testplan.md), 6 ca mới, 106 phép kiểm hành vi trên trình duyệt thật (0 trượt).
- `rev`: [review](../reviews/W30-4b-review.md) `VERDICT: PASS`, P1 = 0, P2 = 0, P3 = 2.

Đo lại:

| Lệnh | Kết quả |
|---|---|
| CI Linux, run `51900227206` (`kiem-tat-ca.ps1 -DayDu`, SHA `b7d9eaa0`) | 3/3 job xanh · **27/27 bước** · build 0 error 7 warning · unit 6186 · integration 1143/1143 · DB 25/25 · test cổng 91/91 · e2e 173/173 · Vitest `admin-web` 579/579 · so ảnh 94 passed (không đổi ảnh chuẩn) |
| `packages/ui`: `pnpm test` · `typecheck` · `lint` (cục bộ) | 910/910 (+13) · 0 · 0 |
| `vitest.qa.config.ts` | 35/35 (+6) |
| Negative control | `qa` 7/7 đỏ rồi xanh; ORCH tự chạy lại 2 (`NC-orch-a`, `NC-orch-b`), đỏ rồi xanh |
| `check-agent-artifact.ps1 -Kind review` · `-Kind decision` | exit 0 · exit 0 |

**Số lượt vượt 25 ms ở bước 16, story `templates-crud`** (lượt vượt / 3):

| Run | Mã | Vượt | max từng lượt (ms) |
|---|---|---|---|
| `51831902888` | trước sửa | 1 | 27,5 · 21,7 · 22,0 |
| `51872943751` | trước sửa | 1 | 30,3 · 19,9 · 20,0 |
| `51900227206` | **sau sửa** | **0** | 23,9 · 19,2 · 19,0 |

Trước đó, [`handover-n295.md`](handover-n295.md) §1 ghi 13/42 lượt vượt trong 14 run. p95 của story này giảm từ 18,0 còn 17,1–17,4.

**Giới hạn của số đo:** sau sửa mới có **một** run (3 lượt). Với tỉ lệ cũ khoảng 1/3, ba lượt liền không vượt vẫn có thể là ngẫu nhiên. Chưa được kết luận là hết flake.

Đo trên máy dev (`ds`, `artifacts/agents/n309-ds/`, không commit): giả lập CPU chậm 2x, khung > 25 ms giảm từ 190/2139 (8,9%) còn 62/2564 (2,4%), JS mỗi khung cuộn giảm 21–25%. Ở tốc độ thật, số lượt vượt không đổi (7/22 trước, 7/22 sau).

## 2. Chưa xong / cắt giữa

Không. Hàng `W30-4b` xong.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Không có `D-xx` mới. Phiên này thực thi `D-660`; ngưỡng và luật `D-415` không đổi.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **P2, có sẵn** — thân bảng ảo hoá trắng: chunk ảo hoá đã nạp mà mount thêm bảng ≥ 200 dòng thì 0 dòng tới lần render sau. Tái hiện trên Storybook ở cả trước và sau sửa; trong app mới suy từ mã (`/report/revenue`, `/notifications/templates`). Hai ca test hiện có gọi `rerender` nên không bắt được | người · trước release |
| 2 | P3, có sẵn — bảng có `maxHeight`, ô chọn đang focus, nhảy `scrollTop` xa thì vị trí cuộn bị kéo về cuối. `admin-web` chưa truyền `maxHeight` | khi có màn dùng `maxHeight` |
| 3 | Bước 16: mới một run sau sửa. `W30-5` thêm mẫu. Nếu còn vượt: phần JS lớn nhất còn lại là tính năng `highlight` của Storybook (đo cục bộ 2x, 10 lượt: lượt đạt 3 → 6 khi tắt). Tắt nó là đổi môi trường đo, phải xét theo `D-418` | `ops` · khi còn vượt |
| 4 | P3 — chú thích `formControl` trong `Checkbox.tsx` ghi "never takes part in a `<form>`" nhưng ô vẫn nghe `reset`; kiểu vẫn cho `name` đi cùng `false` | `ds` · lần sửa `Checkbox` kế |
| 5 | Nhánh `formControl={false}` dùng API `unstable_*` của Radix (gói `radix-ui` 1.8.1) | `ds` · khi nâng Radix |
| 6 | Diff của hàng khoảng 710 dòng, quá mức ~600 (phần lớn là test) | ghi nhận |
| 7 | `check-agent-artifact.ps1 -Kind testplan` exit 1 với testplan này: việc không có SRS, script không đọc được `## §1.` của `05-bang-loc.md`. Không phải cổng của hàng | ghi nhận |
| 8 | `pnpm build` trong `apps/admin-web` trên Windows exit 1 (`EPERM` symlink); CI Linux đạt | ghi nhận |
| 9 | Nợ [`handover-n308.md`](handover-n308.md) §5 (DB dev đỏ `kiem-db` ①c; bộ nợ `N307`) còn nguyên | như đã ghi |

**Chờ người** (không câu nào chặn `W30-5`):

| Câu | Khuyến nghị |
|---|---|
| Lỗi thân bảng trắng (§5 #1): có mở hàng sửa trong chuỗi không? Agent không tự thêm việc ngoài lộ trình | **Mở một hàng nhỏ trước release** (sửa trong `DataTableVirtual.tsx`, kèm test không dùng `rerender`) |
| Các câu còn treo ở [`handover-n308.md`](handover-n308.md) §5 (DB dev, `D-681`, `AQ13`, thuế `OrderReturnedEto`, `D-669`) | như đã ghi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-30 / `W30-4b` → mở `W30-5` (`dong-wp`) của chuỗi `gd3-3`.**

- `W30-5`: `ops` + G6 `kiem-tat-ca.ps1 -DayDu` trên CI, FF vào `tich-hop/gd3-3`, `07` §13. Nợ [`handover-n307.md`](handover-n307.md) §5 #2, #6. Đọc lại số bước 16 của run đó (§5 #3).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đẩy lên `origin` (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt |
|---|---|
| `ds` · `qa` · `rev` · `ux` | 1 · 1 · 1 · 1 |

`qa` bị hook chặn ghi vào `artifacts/` và đặt script tạm ở `packages/ui/test/n309-qa/`; ORCH đã chuyển sang `artifacts/agents/n309-qa/` trước khi commit. `qa` cũng tự ghi 2 tệp log vào `artifacts/agents/n309-qa/` bằng shell (thư mục bị `.gitignore`).

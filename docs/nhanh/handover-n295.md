# Handover N295 — chuỗi `gd3-3` / hàng `W28-5` — XONG: G6 đạt, WP-28 đã vào `tich-hop/gd3-3`

> Phiên `N295` · chuỗi `gd3-3` · WP-28 · hàng `W28-5` (loại `dong-wp`, vai `qa` · `rev` · `ops` + ORCH) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.
> 0 tệp mã sản phẩm, 0 migration, 0 sửa `.github/**` và `tools/**`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, `718ce17c` là commit mở phiên):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5629/5629 (đo lại lúc đóng: 5629/5629) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 (đo lại: 49/49) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |

Không đo lại build lúc đóng: 0 tệp `.cs` đổi trong phiên.

| Việc (theo `D-649`) | Kết quả |
|---|---|
| `qa` tái hiện | phản hồi có header, không kết thúc body ⇒ "Test timeout of 120000ms exceeded.", không có "Tearing down", dòng `TC-23 lượt 1` vẫn in |
| `qa` sửa spec `TC-23` (`83649d10`) | đọc phản hồi có hạn 15 s; hết hạn thì ca đỏ và nêu phương thức, mã HTTP, loại, `pathname`; in số phản hồi không đọc được body |
| `qa` bằng chứng cục bộ | negative control phản hồi treo đỏ; `NC-15` đỏ rồi xanh; `tools/e2e.ps1` exit 0; 20/20 lượt `luot-1` xanh; `pnpm lint` 0 error; `pnpm typecheck` exit 0 |
| `rev` | `VERDICT: PASS`, P1 = 0, P2 = 0, 4 P3 ([review](../reviews/WEB-001-review.md)) |
| ORCH kiểm lại | `pnpm lint`, `pnpm typecheck` exit 0 |
| **G6** — run `51352179098`, head `e5231740`, attempt 1 | **ĐẠT**: `cong-15-buoc`, `e2e-playwright`, `openapi-drift` success; `Evidence.json` `Passed`, 27/27 bước, 1649,2 s |
| Số đo G6 | unit 5629 · integration 948, 0 đỏ · bất biến DB 25/25 · test cổng 91/91 · E2E 167/167 · so ảnh 92 passed · `TC-23` lượt 1 và lượt 2 passed |
| Sau head đo G6 | chỉ `docs/**`, `agents/state/**`; link trên worktree sạch PASS 661/661 tệp; mermaid 215 khối, 0 lỗi |
| `ops` | [tài liệu triển khai](../ops/SHP-003-deploy.md) điền G6, head, phạm vi |
| Đưa vào tích hợp | fast-forward `tich-hop/gd3-3` `15434a72` → `be1aba48`, rồi commit đóng phiên này |

Lệnh `gh workflow run` đầu tiên bị từ chối `HTTP 422` (thiếu input `lyDo`), không tạo run. Đúng **một** run được tạo.

**Bốn run của `W28-5`** (`D-649` ⑥):

| Run | Head | Kết quả |
|---|---|---|
| `51314158871` | `e9642ebc` | đỏ ở cổng tham chiếu tài liệu (`D-647`) |
| `51322264339` | `9b85b1ab` | đỏ ở bước 16 (`D-648`) |
| `51334345157` | `85542336` | đỏ ở bước 26, `TC-23` hết 120 s (`D-649`) |
| `51352179098` | `e5231740` | **xanh** |

Bước 16 ở run xanh: `patterns-datatable` 3/3; `templates-crud` **2/3** (lượt 1 max 28,70 ms). Cộng với số của [`handover-n294.md`](handover-n294.md) §1: 13/42 lượt vượt 25 ms trong 14 run.

Bằng chứng (không commit): `artifacts/agents/n295-ci/`, `artifacts/agents/n295-qa/`.

## 2. Chưa xong / cắt giữa

Không. `W28-5` xong, WP-28 đóng trên nhánh tích hợp. **Chưa** phát hành được và **chưa** vào `main`.

## 3. Migration đã áp

Không có (không `pg_dump`). `Added_ShippingHub_Cod` vẫn chưa áp trên DB dev; CI chỉ áp trên DB trống.

## 4. Quyết định mới

Không có `D-xx` mới. Phiên này thực thi `D-649`.

## 5. Nợ / rủi ro

**Chặn phát hành, giữ nguyên:** `D-638`, `D-640`, `D-641`, `D-642`, `IdempotencyGuard` không gán tenant, và các mục ở [tài liệu triển khai](../ops/SHP-003-deploy.md) §2.

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **P2** flake bước 16: còn một lượt vượt ngay trong run xanh; cổng có thể đỏ lại ở bất kỳ run nào | `ops` · chờ hướng của người |
| 2 | **P2** chỗ treo `TC-23` trên CI **chưa biết nguyên nhân**. Bản sửa không hết treo, chỉ làm ca đỏ sau 15 s kèm `pathname` | `qa` · lần treo kế |
| 3 | **P3** (rev #10, lỗ có từ trước) `TC-23` không quét body của phản hồi không đọc được; một lượt chẩn đoán thấy 4 phản hồi RSC trong số đó | `qa` · ghi vào testplan `WEB-001` §6 |
| 4 | **P3** (rev #11–#13) testplan `WEB-001` và SRS `WEB-001` §14.1 chưa cập nhật số đo Linux của run này | `qa` · trước merge `main` |
| 5 | **P2** run nightly `main` `51188189258` đỏ ở probe dọn sàn C10/C13/C14; ngoài WP-28 | `ops` |
| 6 | P3 `test-cong-kiem.ps1` đỏ `B2`, `Y1` trên máy dev Windows; phần in mới của `kiem-hieu-nang-datatable.ps1` chưa có ca tự kiểm | `ops` |
| 7 | Chưa có PR nháp `tich-hop/gd3-3` → `main`, nên đẩy vào nhánh tích hợp không tự chạy CI | người (mở khi muốn) |
| 8 | Nợ của [`handover-n293.md`](handover-n293.md) §5 dòng 2–4 và 7 | như đã ghi |

**Chờ người (gom một lần, không chặn hàng kế):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Bước 16 còn đỏ được bất cứ lúc nào (13/42 lượt vượt 25 ms). Hướng xử lý: tối ưu bảng, đổi runner, hay đổi luật `D-415`? | **Tối ưu bảng**: mở một việc riêng đo khung > 25 ms ở story `templates-crud`; giữ nguyên ngưỡng và luật | giữ ngưỡng và luật; đóng WP-28 bằng run xanh | dán sau `/chay-phien-code chuoi=gd3-3`: "bước 16: tối ưu bảng" (hoặc "runner khác", "đổi D-415: …") |
| 2 | 8 câu ở [`handover-n292.md`](handover-n292.md) §5 (ký `D-638`, `D-640`–`D-642`; CR `D-643`; sửa chữ SRS; …) | như bảng đó | code đúng SRS, cấm bật adapter thật | như bảng đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `WP-28` → mở `WP-30` (hàng `W30-1`).**

- Nhánh `feat/gd3-wp30-rma` cắt từ `origin/tich-hop/gd3-3`.
- Hàng loại `code`: điều kiện vào là `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` exit 0.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp28-cod` và `tich-hop/gd3-3` đã push `origin`, cùng một head sau commit đóng phiên (xem `git log -1`). Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `qa` | 1 | spec `TC-23` + testplan |
| `rev` | 1 | review |
| `ops` | 1 | một tệp `docs/ops/`; hook chặn một lệnh `git merge-base`, vai bỏ lệnh đó |
| `be` · `fe` · `arch` · `decider` · `docrev` · `ba` | 0 | |

0 cảnh báo ghi ngoài vùng trong phiên.

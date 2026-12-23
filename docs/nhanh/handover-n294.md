# Handover N294 — chuỗi `gd3-3` / hàng `W28-5` — DỞ DANG: bước 16 đạt, **G6 chưa có** (bước 26, `TC-23` hết 120 s)

> Phiên `N294` · chuỗi `gd3-3` · WP-28 · hàng `W28-5` (loại `dong-wp`, vai `ops` + ORCH) · nhánh `feat/gd3-wp28-cod` · ngày 23/12/2026.
> 0 tệp mã sản phẩm, 0 migration, 0 sửa `.github/**`, **chưa** đẩy vào `tich-hop/gd3-3`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, `71f74ac5`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5629/5629 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |

Không đo lại build/test lúc đóng: 0 tệp `.cs` đổi trong phiên.

| Việc | Kết quả |
|---|---|
| `ops` theo `D-648`: `tools/kiem-hieu-nang-datatable.ps1` (commit `7a365944`) | in tình trạng máy trước và sau khi đo; dừng `VBCSCompiler` còn sót; ngưỡng, số lượt, luật 2/3 không đổi |
| Ca bước 16 `P1`–`P10` | không ca nào đỏ |
| `tools/test-cong-kiem.ps1 -ChiKiemMoc` (cây chính) | exit 1 · **83/85**; đỏ `B2` (ngân sách bundle, khối tiêm không khớp) và `Y1` (2 launcher cục bộ); cả hai ngoài tệp đã sửa |
| Cùng lệnh trên worktree sạch, chưa build | 76/85; 7 ca đỏ thêm vì môi trường (chưa build, worktree detached) |
| Link trên worktree sạch của head dispatch `85542336` | PASS · 660/660 tệp `.md` |
| `gh workflow run ci.yml` (một lần) | run `51334345157` |

**Run `51334345157` (head `85542336`):** `openapi-drift` và `e2e-playwright` xanh; `cong-15-buoc` **đỏ ở bước [26]**, bước 27 chưa chạy.

- Bước 16 **đạt**: `patterns-datatable` 3/3; `templates-crud` 2/3 (lượt 2 max 30,90 ms).
- Máy lúc đo: AMD EPYC 9V74, 4 nhân, tải 1/5/15 phút 2,78/4,14/3,24; 2 container (`ecommerce-postgres`, `ecommerce-redis`).
- Bước 26: `e2e/host-log/tc-23-token-khong-lo.spec.ts` lượt 1 "Test timeout of 120000ms exceeded" (43/43 ca chromium trước đó xanh).

**Đọc log `TC-23` (`D-649` ②, để phiên sau không lần lại):** treo **trong thân test, trước lúc đọc log Host**, không phải lúc dọn dẹp.

- Thông điệp không có `Tearing down` (Playwright ghi chữ đó khi hết giờ ở fixture).
- Log Host lúc đọc có 177 bản ghi; các lượt 1 xanh chỉ 125–139, tức nó được đọc muộn hơn nhiều.
- Dòng `console.log` cuối test vẫn in vì hết giờ không dừng thân test ⇒ **không** chứng minh mọi assert xong trước hạn.
- Chỗ chờ khớp cả ba: `await nhin.xong()` (đọc body phản hồi, không có hạn riêng). Suy ra bằng loại trừ, **chưa tái hiện**.

**Số bước 16, story `templates-crud`** (lượt vượt 25 ms / 3; ORCH đọc `gate.log` hoặc log job của từng run):

| Run (ngày, nhánh) | Vượt |
|---|---|
| `49795102428` · `49933423271` · `50091355327` · `50163518895` · `50391479749` · `50537215517` (16–19/12) | 0 cả sáu |
| `50678578009` (20/12, `main`) · `50696665063` · `50706216466` | 1 mỗi run |
| `50794599081` (21/12, đỏ) | 2 |
| `50812891231` · `50874449884` · `50929646877` (`main`) | 0 |
| `50835901680` · `50870627276` · `51188189258` (`main`) · `51314158871` | 1 mỗi run |
| `51322264339` (23/12, đỏ) | 2 |
| `51334345157` (23/12, sau sửa `ops`) | 1 |

- Cộng từ `50678578009`: **12/39 lượt** trong 13 run.
- Run `main` (không chia shard WP-54) cũng vượt ⇒ shard không phải điều kiện cần.
- `main` cùng SHA `558d44d8`, image `20261214.36.1`, cho cả 0 lẫn 1 lượt vượt ⇒ không do mã WP-28. Nguyên nhân **chưa biết**.

Bằng chứng CI tải vào `artifacts/agents/n294-ci/` (không commit).

## 2. Chưa xong / cắt giữa

Hàng `W28-5` còn: sửa chỗ treo `TC-23` → G6 xanh trọn → FF `tich-hop/gd3-3` → điền kết quả G6 vào [tài liệu triển khai](../ops/SHP-003-deploy.md). WP-28 **chưa đóng**.

## 3. Migration đã áp

Không có (không `pg_dump`). `Added_ShippingHub_Cod` vẫn chưa áp trên DB dev.

## 4. Quyết định mới

| `D-xx` | Loại | Nội dung |
|---|---|---|
| `D-649` | `TẠM CHỐT (DEC)` | Đóng N294 `dodang`; N295 `qa` tái hiện rồi sửa `TC-23`, đúng **một** dispatch cuối; đỏ nữa không do mã WP-28 ⇒ `PH blocked` |

`check-agent-artifact.ps1 -Kind decision -Id D-649` đạt. Ở [hàng đợi xem lại](../agents/hang-doi-xem-lai.md). ORCH sửa hai con số đếm trong dòng này (10/36 → 12/39, một → hai run đỏ); kết luận không đổi.

## 5. Nợ / rủi ro

**Chặn phát hành, giữ nguyên:** `D-638`, `D-640`, `D-641`, `D-642`, `IdempotencyGuard` không gán tenant.

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **P2** flake bước 16: còn một lượt 30,90 ms **sau khi** đã dừng `VBCSCompiler` | `ops` · còn mở kể cả khi G6 xanh |
| 2 | **P2** `TC-23` treo (mục §1) | `qa` · N295 (`D-649`) |
| 3 | **P2** run nightly `main` `51188189258` đỏ ở probe dọn sàn C10/C13/C14; ngoài WP-28 | `ops` |
| 4 | P3 `test-cong-kiem.ps1` đỏ `B2`, `Y1` trên máy dev Windows (nguyên nhân `B2` chưa kiểm) | `ops` · ngoài WP-28 |
| 5 | P3 phần in và dọn mới của `kiem-hieu-nang-datatable.ps1` chưa có ca tự kiểm (`D-648` cấm sửa tệp ca trong lát đó) | `ops` · lần chạm kế |
| 6 | Tài liệu triển khai §1 còn ghi head `e9642ebc`, dòng G6 còn "chưa có" | `ops` · khi điền G6 |
| 7 | Nợ của [`handover-n293.md`](handover-n293.md) §5 dòng 2–4 và 7 | như đã ghi |

**Chờ người (gom một lần, không chặn phần `qa` của N295):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Bước 16 còn đỏ được bất cứ lúc nào (12/39 lượt vượt 25 ms). Hướng xử lý: tối ưu bảng, đổi runner, hay đổi luật `D-415`? | **Tối ưu bảng**: mở một việc riêng đo khung > 25 ms ở story `templates-crud`; giữ nguyên ngưỡng và luật | giữ ngưỡng; thêm in tình trạng máy để có số | dán sau `/chay-phien-code chuoi=gd3-3`: "bước 16: tối ưu bảng" (hoặc "runner khác", "đổi D-415: …") |
| 2 | 8 câu ở [`handover-n292.md`](handover-n292.md) §5 (ký `D-638`, `D-640`–`D-642`; CR `D-643`; sửa chữ SRS; …) | như bảng đó | code đúng SRS, cấm bật adapter thật | như bảng đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-28` → mở lại `W28-5`.**

Làm theo `D-649` (đọc trọn dòng, có danh sách điều cấm):

1. `qa` tái hiện: một phản hồi có header nhưng không kết thúc body ⇒ phải ra "Test timeout of 120000ms exceeded." **không** kèm `Tearing down`, và dòng `TC-23 lượt 1: log Host …` vẫn in. Không ra ⇒ không sửa, không dispatch, `PH dodang` + `decider`.
2. `qa` sửa một tệp mã `apps/admin-web/e2e/host-log/tc-23-token-khong-lo.spec.ts` + testplan `WEB-001`: `nhin.xong()` có hạn 15 s, hết hạn thì ca **đỏ** và nêu đúng `pathname`.
3. Trước dispatch: negative control đỏ; `NC-15` đỏ rồi xanh; `pwsh -File tools/e2e.ps1`, `pnpm lint`, `pnpm typecheck` exit 0; `rev` đọc diff.
4. Dispatch **một** lần. Xanh ⇒ FF. Đỏ do mã WP-28 ⇒ sửa, `PH dodang`. Đỏ vì lý do khác ⇒ `PH blocked`, trình người bảng các run.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`, đã push `origin`; head đo của run `85542336`, commit đóng phiên xem `git log -1`. **Không** FF `tich-hop/gd3-3`, không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `ops` | 1 | một tệp `tools/` |
| `decider` | 1 | `D-649` |
| `be` · `fe` · `qa` · `rev` · `arch` · `docrev` · `ba` | 0 | |

0 cảnh báo ghi ngoài vùng trong phiên.

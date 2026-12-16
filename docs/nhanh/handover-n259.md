# Handover N259 — WP-21 / hàng `W21-5` (chuỗi `gd3-2`) — F6 OPS + G6 **XANH** — hàng `W21-5` XONG; chuỗi chỉ còn hàng 👤 `G2-n`

> Phiên `N259` · chuỗi `gd3-2` · WP-21 · hàng `W21-5` (`loai=dong-wp`, bước `F6-G6`, mã `SHP-002`, vai ORCH · `ops`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 15/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH đo): `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, **8 warning** = baseline) · `dotnet test test/eCommerce.Tests --no-build` **5154** (0 fail) · `kiem-link-tai-lieu.ps1` PASS (0 tham chiếu chết) · `hooks.test.mjs` **49/49** · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| Điều kiện vào | `git diff -U0 f002ebd1..3ceaa047 -- .github/workflows/ci.yml` = đúng **một** dòng −/+ `timeout-minutes: 30 → 45` (job `cong-15-buoc`, `D-554` ⑥) ⇒ `PH start W21-5` (hàng đã ở `chua`) |
| **G6 — `ci.yml` dispatch (`D-447`)** | `gh workflow run ci.yml --ref feat/gd3-wp21-webhook-van-don -f lyDo=…` (workflow đòi input `lyDo`, BR-015; lần gọi đầu thiếu `lyDo` bị 422, chưa tạo run) ⇒ run **`49420760023`**, attempt 1, head **`3ceaa047`**. `openapi-drift` success (3 phút 5 s) · `e2e-playwright` success (5 phút 38 s, 8/8 luồng) · `cong-15-buoc` success **37 phút 20 s** (23:35:00Z → 00:12:20Z) |
| `Evidence.json` / `gate.log` (`artifacts/n259/ci-49420760023/`, không commit) | `verdict` **`Passed`** · `soBuocDat` **27** (tối thiểu 12) · 27/27 dòng "XONG" · unit **5154**/0 fail · integration **815**/0 fail/0 skip (13 phút 54 s) · mermaid 215 khối 0 lỗi · DB bất biến **25/25** · test cổng **76/76** · E2E **167/167** · so ảnh **27/27** + 27 ca axe · probe địa chỉ 17/17, khách hàng 26/26, thanh toán 30/30, đơn sàn 49/49 · `schema.d.ts` khớp `openapi.v1.json` (không đổi) · lint FE 0 error/1 warning cũ · typecheck 0 · ngân sách bundle đạt 9 route · 131 quyền. `pnpm build` thật qua ở CI Linux (bước 7 job `e2e-playwright`) — đóng nợ "build Linux" của N256/N258 |
| Cảnh báo cũ trong gate.log | probe `P15` "CHƯA CHẠY 1 ca" (0 lần 409; D-215) — không tính DAT/HỎNG, có từ trước |
| `ops` — `docs/ops/SHP-002-deploy.md` | Điền dòng G6 xanh §5 (run, head, thời lượng từng job, số đo) · bỏ `pnpm build` khỏi "chưa chạy" · §1.2 #3 và #9 · dòng quy ước trần CI ghi **83 %**. `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215 khối 0 lỗi |
| Phạm vi G6 | G6 xanh cho **head `3ceaa047`**; commit đóng phiên N259 chỉ gồm tài liệu (`SHP-002-deploy.md`, handover, `07` §13, bảng, state), không chạm code/CI ⇒ không mượn cho head khác nào ngoài đó |

## 2. Chưa xong / cắt giữa

Không còn dở trong hàng `W21-5`. Còn lại của WP-21: hàng 👤 `G2-n` (người duyệt P10 + biên bản + merge `main`). Cây sạch sau commit đóng phiên; tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

## 3. Migration đã áp

Không có (0 migration, 0 `pg_dump`). Migration gần nhất vẫn `20261214091433_Added_ShippingHub_DiscrepancyChecks` (N252).

## 4. Quyết định mới

Không có `D-xx` mới. `D-554` vẫn `ĐỀ XUẤT (DEC)` (người đã làm phần nâng `ci.yml:60` bằng commit `3ceaa047`; không ghi đè dòng). Số đo cho quy ước `D-554` ⑦: **83 % trần 45 phút**.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Trần CI 45 phút chỉ còn ~1–2 WP** (37 phút 20 s; mỗi WP thêm ~200 s integration) — đo và giảm thời gian integration (854,9 s) **mà không nới kiểm** (cô lập DB, song song) hoặc nâng trần lần nữa | `ops` · trước G6 của WP kế |
| 2 | `docs/ops/SHP-001-deploy.md` §2/§4 lỗi thời ("worker không có cờ"; cờ `D-534` nay tắt cả `ShipmentSubmitRetryWorker`) | `ops` · lượt sửa kế hoặc khi đóng chuỗi |
| 3 | Điều kiện release (`D-550`): kế toán duyệt `IsConfirmedByCarrier = true` từng mã Delivered/Returned; kế toán duyệt lô M4 | người/kế toán · trước release |
| 4 | TC-27 (DB cô lập) · TC-40 mức container Redis (`D-549`) · Playwright riêng cho panel vận đơn | `qa` · trước release |
| 5 | B1 job nhặt lại chặn đầu hàng (`D-552`) | `be` · WP đăng ký verifier thật / mở controller webhook |
| 6 | P10 controller webhook `[AllowAnonymous]` + P4 ghi nhận doanh thu — chờ người; thời gian nhả khoá Redis `ReconcileRun` chưa đo; 401/403 runtime và "worker chạy thật trên Host" chưa đo | người · `be`/`qa` |
| 7 | Kế thừa N257 #4–#8 (P3 lát E, P3 a–d, hook JSON dương tính giả — 2 cảnh báo mới của `ops` trong `canh-bao.jsonl`, đều là dương tính giả "thiếu khối JSON" dù có khối; `flushall` Redis ở `MoiTruong`; `kiem-tat-ca` bước 14 68/70; hàng đợi xem lại ~435 quyết định) | như cũ |

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Hàng `G2-n`: duyệt P10 (rate limit + endpoint webhook ẩn danh `SHP-002`) hoặc để sang `gd3-3`; ký biên bản tạm duyệt → duyệt cho mã đã code; merge `main` theo khuôn `D-407`/`D-422` (một PR `tich-hop/gd3-2` → `main`, không admin); ký biên bản đóng chuỗi | Để P10 sang `gd3-3` (chưa có verifier thật của hãng; mặc định cờ `Workers:Enabled` tắt, đảo ngược được) | `tich-hop/gd3-2` đã nhận fast-forward G6 xanh; không mở PR, không merge `main` | người tự mở PR nháp `tich-hop/gd3-2` → `main` / dán quyết định sau `/chay-phien-code chuoi=gd3-2` |
| 2 | Trần CI `cong-15-buoc` đã ở 83 % (37 phút 20 s / 45): nâng 45 → 60 (sửa một dòng `ci.yml:60`, tệp bảo vệ) hay mở WP hạ tầng giảm thời gian integration trước WP kế? Không chặn gì hôm nay | Mở WP hạ tầng đo/giảm integration **và** nâng trần lên 60 khi WP kế chạm 80 % lần nữa | ghi nợ #1; không sửa `ci.yml` | dán lựa chọn sau `/chay-phien-code chuoi=gd3-2` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W21-5` — chuỗi `gd3-2` chỉ còn việc của người (hàng 👤 `G2-n`).** Bộ chạy tự động không còn hàng cho agent: `PH next` sẽ báo "chỉ còn việc của người". Việc kế tiếp thuộc người: (1) quyết P10 / ký biên bản; (2) mở PR nháp `tich-hop/gd3-2` → `main` (CI chạy nhờ PR nháp); (3) trả lời bảng §5.

- Baseline mang theo: build 0 error/8 warning · unit **5154** · integration `ShippingHub`+`PostgreSqlSchema` **381** (toàn bộ 815) · FE `pnpm test` **341** · hooks 49/49 · G6 CI Linux xanh 27/27 ở head `3ceaa047`. Số ca chỉ tăng.

```text
Trạng thái phiên: XONG W21-5 → chỉ còn hàng người G2-n (chuỗi gd3-2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · code cuối `132fa27e`; head G6 = `3ceaa047` (đã ở `origin`); commit đóng phiên `N259` chỉ gồm tài liệu. Đã đẩy fast-forward `origin/tich-hop/gd3-2` (từ `dfd6f08b`) lên đúng commit đóng phiên (SHA ở câu trả lời cuối). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N259) | Ghi chú |
|---|---|---|
| `ops` | 1 | điền G6 xanh vào `SHP-002-deploy.md`; hook JSON dương tính giả 1 lần (khối JSON có đủ) |
| ORCH | — | `PH`, baseline, dispatch CI (kèm `lyDo`), chờ run ~37 phút, tải artifact + đọc `Evidence.json`/`gate.log`, `07` §13, handover |
| Khác (`ba` `arch` `be` `fe` `qa` `rev` `docrev` `decider` …) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0. Hạn mức `/usage`: chưa đo.

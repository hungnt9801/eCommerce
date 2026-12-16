# Handover N258 — WP-21 / hàng `W21-5` (chuỗi `gd3-2`) — F6 OPS: doc triển khai xong, **G6 CHƯA CÓ** (CI hủy do trần 30 phút) — hàng `W21-5` BỊ CHẶN chờ người

> Phiên `N258` · chuỗi `gd3-2` · WP-21 · hàng `W21-5` (`loai=dong-wp`, bước `F6-G6`, mã `SHP-002`, vai ORCH · `ops` · `decider`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 15/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH đo): `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, **8 warning** = baseline) · `dotnet test test/eCommerce.Tests --no-build` **5154** (0 fail) · `kiem-link-tai-lieu.ps1` PASS (0 tham chiếu chết) · `hooks.test.mjs` **49/49** · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| `ops` — `docs/ops/SHP-002-deploy.md` (mới, ~245 dòng) | Đủ khuôn `SHP-001-deploy.md`: §1 phạm vi (135 tệp, +54.863/−396, 51 commit; 2 migration expand-only) + §1.1 7 điểm chặn release + §1.2 9 nợ · §2 cờ `ShippingHub:Workers:Enabled` (mặc định tắt, `D-534`; đọc một lần lúc khởi động ⇒ đổi phải restart Host), 10 Setting mới, mã lỗi `0201`–`0210`, 7 metric, log tag · §3 thứ tự (DbMigrator trước host, `pg_dump` trước) · §4 đường lùi 8 hàng · §5 cổng · §6 khi hỏng. `kiem-link-tai-lieu.ps1` PASS |
| ORCH đối chiếu code | Câu của `ops` "cờ D-534 tắt luôn `ShipmentSubmitRetryWorker` của SHP-001 ⇒ `SHP-001-deploy.md` §2/§4 ("worker không có cờ") **lỗi thời**" đúng: `ShippingHubApplicationModule.cs:71-83` — cờ tắt ⇒ return trước khi đăng ký cả 3 worker. `ops` không sửa `SHP-001-deploy.md` (ngoài phạm vi) ⇒ **nợ** §5 #3 |
| **G6 — `ci.yml` dispatch (`D-447`)** | `gh workflow run ci.yml --ref feat/gd3-wp21-webhook-van-don` ⇒ run **`49406993916`**, attempt 1, head `f002ebd1`. `openapi-drift` + `e2e-playwright` **success**; job `cong-15-buoc` **`cancelled`** (22:18:10Z → 22:48:15Z): chạm `timeout-minutes: 30` (`ci.yml:60`) **giữa bước 27/27** (so ảnh). Bước 12 "mã thoát 99 / thiếu dòng kết luận" là hệ quả của hủy. **= KHÔNG KẾT LUẬN: không xanh, không đỏ sản phẩm** |
| Số đo bước 1–26 của run (chỉ tham khảo cho `f002ebd1`, không mượn sang head khác) | build 57 s · unit **5154**/0 fail 19,4 s · integration **815**/0 fail/0 skip **813,2 s** · bước 15 test cổng 181 s · DB bất biến 4,8 s · E2E 8/8 125,9 s; bước 1–26 đều "✅ XONG" trong `gate.log` (`artifacts/n258/ci-49406993916/`, không commit) |
| So WP-20 (run `49154655699`, G6 xanh, 27/27) | bước 10 mất 24 phút, cổng 1426,4 s, integration 576 ca/608 s, so ảnh 262,7 s, cả job 27,6 phút. WP-21: integration +239 ca/+205 s ⇒ ước ≈ 33 phút > trần 30 |
| `decider` `D-554` (`ĐỀ XUẤT (DEC)`, `CHUYEN_NGUOI`) | `ci.yml` là tệp bảo vệ ⇒ người đổi. Đề xuất (A): người sửa đúng **một dòng** `.github/workflows/ci.yml:60` `timeout-minutes` của job `cong-15-buoc` **30 → 45**, commit riêng trên nhánh WP (`workflow_dispatch --ref` chạy `ci.yml` của chính nhánh); sau đó ORCH dispatch **một** lượt mới trên head mới. Loại (B) `ops` tự sửa; không có (C) hợp lệ (dispatch lại cùng head, G6 trong container, ghép lượt, nới/bỏ bước đều bị cấm). `check-agent-artifact -Kind decision -Id D-554` DAT |

**Không làm (đúng luật):** không dispatch/rerun lần hai trên `f002ebd1` (`D-447` ①(6)) · không sửa `ci.yml` · **không** push fast-forward `tich-hop/gd3-2` (G6 chưa xanh) · không ghi "G6 xanh" ở bất kỳ đâu.

## 2. Chưa xong / cắt giữa

Hàng `W21-5` **chưa đạt DoD**: thiếu G6 xanh và thiếu FF `tich-hop/gd3-2`. Việc còn lại: (1) người nâng `ci.yml:60`; (2) ORCH dispatch **một** lượt mới trên head mới; (3) xanh ⇒ cập nhật dòng G6 trong `SHP-002-deploy.md` §5 + `07` §13, `PH done`, rồi `git push origin feat/gd3-wp21-webhook-van-don:tich-hop/gd3-2` (chỉ fast-forward). Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

## 3. Migration đã áp

Không có (0 migration, 0 `pg_dump`). Migration gần nhất vẫn `20261214091433_Added_ShippingHub_DiscrepancyChecks` (N252).

## 4. Quyết định mới

`D-554` — `ĐỀ XUẤT (DEC)`, chờ người (đã vào `docs/agents/hang-doi-xem-lai.md`): run `49406993916` = "không kết luận"; đề xuất nâng trần `cong-15-buoc` 30→45; không FF `tich-hop/gd3-2` khi chưa có G6. Kiểm cho lượt sau (`D-554` ⑥): `git diff -U0 f002ebd1..<head mới> -- .github/workflows/ci.yml` phải khác **đúng một** dòng −/+ `timeout-minutes` của `cong-15-buoc`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **G6 `SHP-002` chưa có** — chờ nâng `timeout-minutes` (`D-554`). Trần 45 phút chỉ đủ ~3 WP có thêm ~200 s integration | người · trước dispatch G6 kế |
| 2 | Đo và giảm thời gian integration test (813 s) **mà không nới kiểm** (cô lập DB, song song) — việc hạ tầng, > 5 tệp | `ops` · WP hạ tầng sau |
| 3 | `docs/ops/SHP-001-deploy.md` §2/§4 lỗi thời (câu "worker không có cờ"; cờ `D-534` nay tắt cả `ShipmentSubmitRetryWorker`) | `ops` · lượt sửa kế (hoặc khi đóng chuỗi) |
| 4 | Điều kiện release mới (`D-550`): kế toán duyệt `IsConfirmedByCarrier = true` từng mã Delivered/Returned | người/kế toán · trước release |
| 5 | TC-27 (DB cô lập) · TC-40 mức container Redis (`D-549`) | `qa` · trước release |
| 6 | B1 job nhặt lại chặn đầu hàng (`D-552`) | `be` · WP đăng ký verifier thật / mở controller webhook |
| 7 | P10 controller webhook `[AllowAnonymous]` + P4 ghi nhận doanh thu — chờ người; thời gian nhả khoá Redis `ReconcileRun` chưa đo; 401/403 runtime và "worker chạy thật trên Host" chưa đo | người · `be`/`qa` |
| 8 | Kế thừa N257 #4–#8 (P3 lát E, P3 a–d, Playwright, hook JSON dương tính giả — vẫn cảnh báo ở `ops`, `decider`; `flushall` Redis ở `MoiTruong`; `kiem-tat-ca` bước 14 68/70; hàng đợi xem lại ~430+ quyết định) | như cũ |

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Nâng `timeout-minutes` của job `cong-15-buoc` ở `.github/workflows/ci.yml:60` từ 30 lên 45 (tệp bảo vệ) — người tự sửa, hoặc cho `ops` làm bằng lời | **Có, 30→45** (ước tính cần ~33–34 phút; đảo ngược một dòng) | doc `SHP-002-deploy.md` + handover + `D-554` đã xong; `W21-5` `PH blocked` | dán "nâng ci.yml:60 → 45 (hoặc: cho ops làm)" sau `/chay-phien-code chuoi=gd3-2` ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: CHẶN NGOÀI W21-5 — chờ người nâng `ci.yml:60` (`D-554`).** Nếu người đã nâng (commit `ci.yml` trên nhánh WP, diff đúng một dòng): `PH release -Id W21-5 -Reason "ci.yml:60 da nang (D-554)"` (đưa hàng từ `bi-chan` về `chua`; `PH next` bỏ qua hàng `bi-chan`) rồi `PH start -Id W21-5`, dispatch **một** lượt `ci.yml --ref feat/gd3-wp21-webhook-van-don` trên head mới, đợi < 10 phút mỗi lệnh chờ, đọc `Evidence.json`/`gate.log` (27/27 bước), điền dòng G6, `PH done`, FF `tich-hop/gd3-2`. Nếu người **chưa** trả lời: không dispatch, không sửa `ci.yml`, báo lại bảng chờ người.

- Baseline mang theo: build 0 error/8 warning · unit **5154** · integration `ShippingHub`+`PostgreSqlSchema` **381** (toàn bộ 815) · FE `pnpm test` **341** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 1–13 xanh, bước 14 68/70. Số ca chỉ tăng.

```text
Trạng thái phiên: CHẶN NGOÀI W21-5 — chờ người (D-554).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · code cuối vẫn `132fa27e`/`f002ebd1` (đã đẩy `origin`); commit đóng phiên `N258` chỉ gồm tài liệu (`SHP-002-deploy.md`, `D-554`, handover, `07` §13, bảng, state). **Chưa** đẩy `tich-hop/gd3-2` (`dfd6f08b`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N258) | Ghi chú |
|---|---|---|
| `ops` | 1 (+1 tiếp tục) | viết `SHP-002-deploy.md`; lần tiếp tục điền dòng G6 thật (ORCH bị hook chặn sửa `docs/ops/**` ⇒ giao lại đúng vai); hook JSON dương tính giả 1 lần |
| `decider` | 1 | `D-554` `CHUYEN_NGUOI` |
| ORCH | — | `PH`, baseline, dispatch CI, tải artifact + đọc log, đối chiếu code cờ worker, handover |
| Khác (`ba` `arch` `be` `fe` `qa` `rev` `docrev` …) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0. Hạn mức `/usage`: chưa đo.

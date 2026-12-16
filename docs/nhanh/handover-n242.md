# Handover N242 — WP-20 / hàng `W20-2` (chuỗi `gd3-2`) — XONG `F3 BE`: lát `W20-2h` xanh

> Phiên `N242` · chuỗi `gd3-2` · WP-20 · hàng `W20-2` (`loai=code`, bước `F3 BE`, vai ORCH · be · ba · arch · qa) · nhánh `feat/gd3-wp20-ghn` · ngày 13/12/2026.
> Làm lát `W20-2h` (worker thử lại + `Submitting` mồ côi + gauge + integration PostgreSQL + ma trận HTTP). Không có migration, không có `D-xx` mới.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH tự chạy, nhánh `7b2ef2e1`): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 · `dotnet build eCommerce.slnx --no-incremental` → 0 error · 8 warning (CS8604 có sẵn) · `dotnet test test/eCommerce.Tests` → 4269 ca, 0 fail · `node --test .claude/hooks/test/hooks.test.mjs` → 49/49 · `kiem-link-tai-lieu.ps1` → PASS.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau `be`, sau `qa`, trong `kiem-tat-ca`) | 0 | 0 error · **8 warning** (bằng baseline, 0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **4295** ca (+26 so với 4269), 0 fail, 0 skip |
| `dotnet test test/eCommerce.IntegrationTests` (trong `kiem-tat-ca`, Docker thật) | 0 | **568** ca xanh (558 → 568, +10), 22 phút 33 giây |
| `negative-control` NC-73…NC-88 (đợt 1) + NC-89…NC-94, NC-96…NC-98 (đợt 2) | 0 | đỏ → khôi phục xanh; `qa` mở log đỏ: 0 `error CS`; NC-95 không dùng được (xem §5 #6) |
| `kiem-tat-ca.ps1` (cổng nhẹ, ORCH, nền, log `artifacts/agents/n242/kiem-tat-ca.out.log`) | **1** | bước 1–14 **xanh** (build · unit 4295 · integration 568 · mermaid · cổng tài liệu · FE · `gen:api` không đổi · bất biến DB 25/25); bước [15] `test-cong-kiem` **74/76** — hai ca đỏ `B2` + `Y1` **có từ `N210`** (§5 #4); 0 tệp `tools/` đổi ở phiên này |
| `check-feature-doc.ps1 -WP14` shp-001 v0.5.17 (`ba`) | 0 | 16/16 mục, 27/27 BR có test |
| `kiem-link-tai-lieu.ps1` · `check:mermaid` | 0 | PASS 0 tham chiếu chết · 0 lỗi |

Việc làm (commit trên nhánh `feat/gd3-wp20-ghn`):
- **`be`** (`cefa9c17`, `1f761fba`): `ShipmentSubmitPipeline` (Pha 2 / gọi hãng bọc `IIdempotencyGuard` / Pha 3 dùng chung HTTP + job) · `ShipmentSubmitRetryJob` (khoá tenant SkipIfBusy, vị từ `ShipmentAttempts.JobDuocNhat`, trần 100 vận đơn/tenant/nhịp, `Submitting` mồ côi: có lookup ⇒ tra rồi Pha 3, không lookup ⇒ log `[SHP-SUBMITTING-MO-COI]` + metric `not_configured`, không gọi lại hãng) · `ShipmentSubmitRetryWorker` (`RunOnStart = true` theo luật `CHN-002`/`S10`) · đăng ký ở `ShippingHubApplicationModule` · gauge `shipping_shipments_pending_submit` (metric thứ 4 của `D-523` (11)). 0 migration, 0 gói mới.
- **`qa` đợt 1** (`d22c344f`): `ShippingHubLat2hTests` 26 ca (TC-73 a/b/c, TC-80, job, mồ côi, gauge, worker) + chỉnh 2 test hợp đồng theo gauge mới (`MetricsTests` hậu tố `_submit`; `RepVanHanhTests` 50 → 51).
- **`qa` đợt 2** (`74b243d2`): `ShippingHubLat2hHostTests` (TC-05 1000 lời gọi ⇒ 1 vận đơn, TC-09 0 `idle in transaction` trong lúc hãng trễ, TC-80 điểm phát sau commit Pha 3) · `ShippingHubLat2hHttpTests` (ma trận 11 route × 5 chủ thể, `401/403/403/X/X`) · 4 ca `TenantId` khác NULL ở `PostgreSqlShippingHubSchemaTests` (TC-32, TC-49, TC-69).
- **`ba`/`arch`** (`cd28c30f`, `927af75a`): `SHP-001-arch` §5.4/§6/§7 as-built · `XC-005` §5.1 gauge (số `All` = 51) · `shp-001` v0.5.16 → **v0.5.17**.

## 2. Chưa xong / cắt giữa

Hàng `W20-2` (F3 BE) **xong**. Không có tệp dở, không có stash. Nợ test chuyển sang `W20-4` (G4) — xem §5.

## 3. Migration đã áp

Không có. `pg_dump` không cần. Integration chạy bằng Testcontainers PostgreSQL 17 + Redis 7 riêng, không đụng DB dev.

## 4. Quyết định mới

Không có `D-xx` mới (`grep N242 docs/nhanh/decisions.md` = 0). Hai việc giải quyết trong phiên **không** cần `D-xx`:
- `RunOnStart = true` ở worker: áp đúng luật có sẵn (`BackgroundWorkerCoCheTests`), không nới test.
- Hai test hợp đồng metric (hậu tố `_submit`, 50 → 51) là cập nhật hợp lệ vì thêm đúng một metric đã được `D-523` (11) cho phép (khuôn `D-283`).
- `D-511` vẫn **ĐỀ XUẤT — chờ người**.

## 5. Nợ / rủi ro

1. **`D-511`** (xem Chờ người) — hỏi **trước `W20-5`**. Chủ: người.
2. **Nợ test của `2h`** (testplan mục "ĐỢT 2"): TC-73 trên dữ liệu thật (cách ly tenant A/B, `UPDATE … WHERE Status = @expected` 0 dòng ⇒ `0105`, job hai tiến trình); ca HTTP **2xx** của POST tạo/huỷ, `estimate-order-fee`, `estimate-cart-fee`, `rates/import` với dữ liệu hợp lệ (cần fixture seed đơn Sales cho Host tiến trình con); TC-55…58 nửa provider, TC-60. Chủ: `qa`, đo ở G4 của `W20-4`.
3. **Mốc tuổi `Submitting`** chưa có cột riêng: dùng `max(CreatedAtUtc, OccurredAtUtc` attempt cuối`)`; chính xác cần migration expand-only (lát khác). Chủ: `arch`/`be`.
4. **`test-cong-kiem` bước [15] 74/76 (`B2`, `Y1`)** — nợ có từ `N210` (`handover-n223.md` §1; memory `ui-chain-clean-worktree-gate`). **Không nới cổng**; handover này **không** ghi "`kiem-tat-ca` exit 0". G3 chính thức thuộc `dong-wp` (Linux). Chủ: `ops`/người.
5. **Hai lớp quyền che nhau** (NC-95 không phát hiện được): `ShipmentController` và `ShipmentAppService` cùng có `[Authorize(Cancel)]`; gỡ một lớp không đỏ ở HTTP. Phải khoá từng lớp bằng reflection (đã có ở `ShippingHubLat2f2Tests`). Chủ: `qa`.
6. **`check-agent-artifact.ps1 -Kind testplan`** còn báo 3 BR (`BR-SHP-001-001`, `-007`, `-020`) chưa gắn mã trong testplan; chỉ đo ở G4 của `W20-4`. Chủ: `qa`.
7. **`D-526` nợ có chủ** (công thức tra bảng giá nội bộ + biểu phí GHN thật, R3-2) · **`reason` huỷ gửi nguyên văn cho GHN** chưa xác minh · **`shp-004-adapter-ghtk.md:295`** còn `/api/app/shipping/...` (chủ: `ba` khi tới SHP-004).
8. **`XC-005` §5.1 thiếu 7 dòng `loyalty_*`** (`All` = 51, bảng = 44) — nợ tài liệu của LOY-001, chưa đối chiếu nơi phát. Chủ: `ba` (lượt riêng trong WP-20).
9. **`RunOnStart = true`** nghĩa là job chạy ngay khi khởi động; hãng thật chỉ bị gọi khi `EnableLiveCalls = true` (mặc định `false` ⇒ mô phỏng). Chưa khởi động Host thật để kiểm DI worker ngoài ma trận HTTP integration.
10. **Chặn release (từ N234/N235):** `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`) ⇒ đơn thật ném `0107`; sandbox GHN/OTP do người; API production cấm.
11. **Vai ghi ngoài vùng / thiếu khối JSON (đã xử lý):** `be` sửa `XC-005` ngoài vùng ⇒ ORCH lưu diff `artifacts/agents/n242/xc005-be-ngoai-vung.diff`, `git restore`, `ba` ghi lại đúng nội dung. `ba` bị chặn ghi `SHP-001-arch.md` (đúng luật) ⇒ giao `arch`. Cảnh báo "thiếu khối JSON cuối": `ba`, `arch`, `qa` ×2 — đều có báo cáo ở kênh hand-back.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); ba vị từ ở một chỗ `ShipmentAttempts.cs`; test khoá hành vi (b) (`TC73_D511_b_*` đổi khi chuyển (a′)) | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W20-2` → mở `W20-3`.**

- Hàng kế: **`W20-3`** (`F3 FE`, `D-424`): màn Web Admin theo SRS (contract-first `schema.d.ts`, 108 path đã có 6 route `shipping`); WP không có FE thì `done` kèm lý do từ SRS. Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0.
- Gọi vai **tuần tự**; `fe` không sửa `test/**`/`e2e`, không thêm endpoint.

```text
Trạng thái phiên: XONG W20-2 → mở W20-3.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N242: `cefa9c17` (be 2h), `cd28c30f` (arch + XC-005), `d22c344f`/`1f761fba` (qa đợt 1 + RunOnStart), `74b243d2` (qa đợt 2), `927af75a` (shp-001 v0.5.17), cùng commit đóng phiên (handover + bảng + `07`; nguồn sự thật `git log -1`).
- Đẩy `origin/feat/gd3-wp20-ghn` ở cuối phiên. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `be` | 2 | 38 lượt (2h) + 1 việc nhỏ (`RunOnStart`); 1 lần ghi ngoài vùng (`XC-005`) đã hoàn tác |
| `ba` | 2 | `XC-005` + `shp-001` v0.5.17; bị hook chặn ghi `SHP-001-arch.md` |
| `arch` | 1 | `SHP-001-arch` §5.4/§6/§7 |
| `qa` | 3 | đợt 1 (52 lượt) + lật `RunOnStart` + đợt 2 (57 lượt) |
| `decider` · `docrev` · `fe` | 0 | không có `D-xx` mới; không đổi route nên không `gen:api` |

`artifacts/agents/canh-bao.jsonl`: xem §5.11. Hạn mức `/usage`: chưa đo.

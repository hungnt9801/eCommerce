# Handover N240 — WP-20 / hàng `W20-2` (chuỗi `gd3-2`) — DỞ DANG: lát `W20-2f-2` xong và xanh; còn `W20-2g`, `W20-2h`

> Phiên `N240` · chuỗi `gd3-2` · WP-20 · hàng `W20-2` (`loai=code`, bước `F3 BE`, vai ORCH · decider · ba · arch · be · fe · qa) · nhánh `feat/gd3-wp20-ghn` · ngày 13/12/2026.
> Cắt phiên ở **điểm xanh** sau `2f-2` (controller + map HTTP + route `api/v1` + `gen:api` + test). Lý do cắt: ngữ cảnh ORCH đã dài sau 10 lượt vai; `2g` (ước tính phí + metric) là lát mới, nên mở phiên sạch.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH tự chạy, nhánh `0def6c3c`): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 · `dotnet build eCommerce.slnx --no-incremental` → 0 error · 8 warning (CS8604, có sẵn) · `dotnet test test/eCommerce.Tests` → 4158 ca, 0 fail · `node --test .claude/hooks/test/hooks.test.mjs` → 49/49 · `kiem-link-tai-lieu.ps1` → PASS.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau `be` lần 1, và cuối phiên) | 0 | 0 error · **8 warning** (bằng baseline, 0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` (cuối phiên) | 0 | **4186** ca (+28 so với 4158), 0 fail, 0 skip |
| `dotnet test test/eCommerce.IntegrationTests --filter ShippingHubLat2f2HostTests` (Docker thật: PostgreSQL 17 + Redis 7) | 0 | 18 ca xanh (mới) |
| `negative-control` NC-54…NC-60 (`qa`, script) + NC-61 (`qa`, thủ công vì script từ chối tệp chưa commit) | 0 ×8 | đỏ → khôi phục xanh; mở log đỏ: 0 `error CS`; `git status modules src` sạch sau cùng |
| `pnpm spec:snapshot` + `pnpm gen:api` (`be` chạy Host thật cổng 54275, DB dev; không migrate, không gọi GHN) | 0 | 103/103 path `/api/v1`; thêm 5 path `/api/v1/shipping/**` + 7 schema; `canCancel` có, `sorting` không có; `+537`/`+296` dòng, 0 xoá |
| `kiem-openapi-drift.ps1` (`be`) · `pnpm gen:api` lại (`fe`, `cmp` trước/sau) · `pnpm typecheck` apps/admin-web | 0 ×3 | drift 0 · schema.d.ts không đổi · tsc 0 lỗi |
| `check-feature-doc.ps1 -WP14` shp-001 v0.5.15 · shp-002 v0.4.1 · shp-003 v0.5.1 (`ba`) | 0 | ĐẠT — 16/16 mục, 27/27 BR có test (shp-001) |
| `kiem-link-tai-lieu.ps1` · `check:mermaid` (`arch`) | 0 | PASS 0 tham chiếu chết (600 tệp) · 215 khối, 0 lỗi |

Việc làm (commit trên nhánh `feat/gd3-wp20-ghn`):
- **`be`** (`ed794be2`): `ShipmentController` ở `src/eCommerce.HttpApi/Controllers/` (5 action, `[Authorize]` cấp class + quyền từng action, `[UnitOfWork(isTransactional: false)]` ở Create/Cancel, `CancelShipmentRequest{Reason}` `[Required][StringLength(500)]`); `ProjectReference` HttpApi → `ShippingHub.Application.Contracts`; map HTTP 13 mã `0101…0113` ở Host (`eCommerceHttpApiHostModule.cs` ~537-552: 400/409/502).
- **`D-525`** (`60ad9809`): route đổi `api/app/shipping` → **`api/v1/shipping`** (SRS/arch ghi `api/app` trái `D-13`/`D-14`; `snapshot.mjs` chỉ giữ `/api/v1` ⇒ `gen:api` sẽ không thấy endpoint). Snapshot + `schema.d.ts` sinh từ Host thật.
- **`D-524`** (`0fb606b2`): `0103` không dựng `LocalizationResource`; TC-70 kiểm mã + HTTP 400 + `WithData("reason"/"provider")`; chuỗi D-519 là văn bản gốc cho khoá i18n FE.
- **Test** (`qa`, `f5279050`, `cd81665a`): `ShippingHubLat2f2Tests` 25 ca (UoW/quyền controller, TC-70 đường tạo + huỷ, TC-72, TC-74 b–c, TC-75, TC-77 a–c, map Host đọc từ `AbpExceptionHttpStatusCodeOptions`, probe DI) + `ShippingHubLat2f2HostTests` 18 ca integration + `HttpApiRouteV1KienTrucTests` 3 ca (mọi controller `eCommerce.HttpApi` có `[Route]` bắt đầu `api/v1`, khoá `D-13`).
- **Tài liệu:** `shp-001` v0.5.14 (D-524) → v0.5.15 (D-525) · `shp-002` v0.4.1 · `shp-003` v0.5.1 · `SHP-001-arch` vòng 5–6 (as-built `2f-2`, nợ DI, số dòng Host) · `SHP-001-testplan` mục `W20-2f-2`.
- **Đo thứ tự DI:** kết luận **đúng thứ tự** (`AddHttpClient<GhnCarrierProvider>("ghn")` của Host đứng sau `AddTransient` của module). Có **bằng chứng chạy** (probe `qa` dựng `ServiceCollection`/Host: descriptor cuối là typed-client factory của Host; `GetRequiredService<GhnCarrierProvider>` nhận `HttpClient` thật; NC-58 bỏ `AddHttpClient` ⇒ đỏ). Nợ DI của `N239` **đã trả**.

## 2. Chưa xong / cắt giữa

Hàng `W20-2` **chưa xong**. Không có tệp dở, không có stash. Còn:
- **`W20-2g`**: ước tính phí đơn/giỏ (`EstimateOrderFeeAsync`, gọi `EnsureTuongThich` ở nhánh estimate, `FailureReason = 0101`) + cache + carriers/rates + 3 metric counter (điều kiện D-523 (11): tên + `All` + instrument + `XC-005` §5.1 cùng commit, xong **trước `dong-wp`**). Kèm các TC dở: **TC-70 đường ước tính phí** (cần `0103` mang `reason` ở đường này — `be` kiểm, thiếu thì thêm 1 dòng), **TC-74 (d)**.
- **`W20-2h`**: `ShipmentSubmitRetryWorker` (TC-73) + `Submitting` mồ côi + gauge `shipping_shipments_pending_submit` + integration PostgreSQL (TC-79 b, TC-09, TC-80).
- Ca HTTP end-to-end 200/401/403 của 5 route (K-06): quyền mới kiểm bằng reflection + app service thật gọi thẳng, chưa qua interceptor `Authorize` — `qa` đề xuất làm cùng `2h` (fixture Host tiến trình con có user/token).

## 3. Migration đã áp

Không có. `N240` không sinh/áp migration (`pg_dump` không cần). `be` khởi động Host trên DB dev chỉ để lấy swagger (không migrate).

## 4. Quyết định mới

Cả hai `TẠM CHỐT (DEC, uỷ quyền)`, ghi `decisions.md` + `hang-doi-xem-lai.md`:
- **`D-524`** — chọn (b): server không bản địa hoá mã `0103`; TC-70 viết lại; FE map thông điệp (`apps/admin-web/messages/{vi,en}.json`). `reviewBefore`: `2f-2` · WP FE màn vận đơn · release.
- **`D-525`** — route `api/v1/shipping` (theo `D-13`/`D-14`/`D-262`); không nới `snapshot.mjs`. `reviewBefore`: `W20-3` · trước PR `tich-hop/gd3` → `main`.
- `D-511` vẫn **ĐỀ XUẤT — chờ người**. Không có dòng nào do người chốt trong phiên.

## 5. Nợ / rủi ro

1. **`D-511`** (xem Chờ người) — hỏi **trước `W20-5`**. Chủ: người.
2. **Metric chưa có** (D-523 (11)): 3 counter ở `2g`, gauge ở `2h`; **chặn `dong-wp`** nếu thiếu. Chủ: `be` `2g/2h`.
3. **`shp-004-adapter-ghtk.md:295`** vẫn ghi `/api/app/shipping/...` và số dòng cũ `SHP-001 §6.2 (:581–582)` — `ba` sửa khi tới lượt SHP-004 (ngoài phạm vi `D-525` của phiên này). Chủ: `ba`.
4. **`reason` huỷ gửi nguyên văn cho GHN** — chưa xác minh GHN có nhận/hiển thị (R3-2); SRS §15.2 F14. Chủ: `ba`/người.
5. **Vai ghi ngoài vùng bị hook hoàn tác (đã xử lý, ghi để biết):** `be` sửa `SHP-001-arch.md` (làm lại bằng `arch`) và `openapi.v1.json`/`schema.d.ts` (copy qua `fe` từ `artifacts/agents/n240/`, `gen:api` lại không đổi). Lần sau dặn `be` chạy `spec:snapshot` xong thì **dừng**, giao `fe` commit hai tệp đó.
6. **`check-agent-artifact.ps1 -Kind testplan` còn ĐỎ** (7 BR chưa test: 001, 003, 007, 018, 019, 020, 025 — thuộc `2g/2h`; G4 chỉ đo cuối `W20-4`). `negative-control.ps1 -Testplan` chèn sai chỗ với testplan chia lát (chép tay) và từ chối tệp chưa commit ⇒ NC-61 thủ công. Chủ: `ops` (không chặn).
7. **Khoá lease 30 s** chưa đo bằng `redis-cli` (D-523 (10)); TC-79b cần integration `2h`.
8. **Chặn release (từ N234/N235):** `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`) ⇒ đơn thật ném `0107`; sandbox GHN/OTP do người; API production cấm.
9. **`D-520`…`D-525` là quyết định tạm của DEC** — trong hàng đợi xem lại; không có dòng nào chạm tiền/tồn kho/hợp đồng liên module đã có bên tiêu thụ.
10. Cảnh báo "thiếu khối JSON cuối" (`canh-bao.jsonl`): `be` ×2, `qa` ×2, `arch` ×1, `fe` ×1 — đều có khối ở kênh hand-back; "ghi ngoài vùng" ×2 (mục 5) đã hoàn nguyên.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); ba vị từ ở một chỗ `ShipmentAttempts.cs` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W20-2` → mở lại `W20-2` (lát `W20-2g`).**

- Lát kế: **`W20-2g`** — đọc `SHP-001-arch` §7 hàng `2g` + shp-001 (ước tính phí, carriers/rates, metric) ⇒ `be` (≤ 40–45 lượt) ⇒ ORCH build ⇒ commit ⇒ `qa` (TC-70 đường ước tính, TC-74d, metric + NC) ⇒ ORCH đo lại ⇒ commit + push. Sau đó `2h`. Không cần `decider`/`ba` trừ khi `be` trả `docDeviation`.
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 (chạy lại ở đầu phiên).
- Giữ cách dặn "làm gọn" cho `be`/`qa` và gọi vai **tuần tự**; `be` không ghi `docs/features/**`, `packages/api-client/**`.

```text
Trạng thái phiên: DỞ DANG W20-2 → mở lại W20-2 (lát W20-2g).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N240: `ed794be2` (controller + map HTTP), `0fb606b2` (D-524, shp-001 v0.5.14), `f5279050` (43 test + NC-54..60), `0cf125d1` (D-525 docs), `60ad9809` (route + snapshot + gen:api), `cd81665a` (test route + kiến trúc + NC-61), cùng commit đóng phiên (handover + bảng + `07`; nguồn sự thật `git log -1`).
- Đã push `origin/feat/gd3-wp20-ghn` tới `f5279050`; các commit sau và commit đóng phiên đẩy cùng lúc ở cuối phiên. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `decider` | 2 | `D-524`; `D-525` |
| `ba` | 2 | `shp-001` v0.5.14; v0.5.15 + shp-002/003 |
| `arch` | 2 | đồng bộ `2f-2` + D-524; D-525 |
| `be` | 2 | 37 lượt (controller + map Host); 14 lượt (route + snapshot) — 2 lần ghi ngoài vùng bị hoàn nguyên |
| `fe` | 1 | 5 lượt (copy snapshot + typecheck) |
| `qa` | 2 | 44 lượt (43 ca + NC-54..60); 15 lượt (route + NC-61) |
| `docrev` | 0 | tài liệu chỉ đồng bộ theo as-built + D-xx; `check-feature-doc` ĐẠT |

`artifacts/agents/canh-bao.jsonl`: xem mục 5.10. Hạn mức `/usage`: chưa đo.

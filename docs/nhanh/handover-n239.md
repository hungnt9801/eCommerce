# Handover N239 — WP-20 / hàng `W20-2` (chuỗi `gd3-2`) — DỞ DANG: lát `W20-2f-1` xong và xanh; còn `W20-2f-2`, `2g`, `2h`

> Phiên `N239` · chuỗi `gd3-2` · WP-20 · hàng `W20-2` (`loai=code`, bước `F3 BE`, vai ORCH · decider · ba · be · qa · arch) · nhánh `feat/gd3-wp20-ghn` · ngày 13/12/2026.
> Cắt phiên ở **điểm xanh** giữa `2f-1` (app service + hợp đồng + ETO + permission) và `2f-2` (controller + map HTTP + đo DI Host). Lý do cắt: ngữ cảnh ORCH đã dài sau 6 lượt vai; `2f-2` cần khởi động Host thật nên nên mở phiên sạch.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH tự chạy, nhánh `bee23dd9`): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 · `dotnet build eCommerce.slnx --no-incremental` → 0 error · 8 warning (CS8604, có sẵn) · `dotnet test test/eCommerce.Tests` → 4119 ca, 0 fail · `node --test .claude/hooks/test/hooks.test.mjs` → 49/49 · `kiem-link-tai-lieu.ps1` → PASS.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau `be` lần 1, lần 2, sau `qa`) | 0 | 0 error · **8 warning** (bằng baseline, 0 warning mới) |
| `dotnet test test/eCommerce.Tests` — sau `be` lần 1 | 1 | 4117 xanh · 2 đỏ **có chủ ý** (B2 Messaging; B2_5 allowlist) — `qa` sửa |
| `dotnet test test/eCommerce.Tests --no-build` (cuối phiên) | 0 | **4158** ca (+39 so với 4119), 0 fail, 0 skip |
| `tools/agents/negative-control.ps1` NC-46…NC-53 (do `qa` chạy) | 0 ×8 | đỏ → khôi phục xanh (log đỏ: 0 `error CS`); `git status modules src` sạch sau cùng |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối, 0 lỗi |
| `check-agent-artifact.ps1 -Kind decision` (D-520…D-523, và cả tệp) | 0 | ĐẠT |
| `check-feature-doc.ps1 -WP14` (`shp-001` v0.5.13) | 0 | ĐẠT — 16/16 mục, 27/27 BR có test |

Việc làm (commit trên nhánh, đã push `origin/feat/gd3-wp20-ghn` tới `3411380f`):
- **`W20-2f-1`** — `be` dựng (`2cfc0a2f`, áp D-521/522/523 ở `6813f20f`): `ShippingHub.Application.Contracts` (`IShipmentAppService` — Create/Cancel/Get/GetList/GetCreateAttempts, `ShipmentDto` có `CanCancel` (D-520), `ShipmentCreateAttemptDto.ProviderTrackingCode`, `GetShipmentsInput : PagedResultRequestDto`, 3 ETO `INotificationEvent`), `ShippingHub.Application/Shipments` (`ShipmentAppService`, `ShipmentRequestBuilder`, `ShipmentEtoFactory`, `ShipmentDtoMapper`, `ShippingHubViPhamRangBuoc`), `Domain/Carriers/CarrierAddressModels.cs` (`TuongThich`/`EnsureTuongThich`), 8 hằng permission `eCommerce.Shipping.*` + `AddPermission`. `ProjectReference` Messaging.Domain (D-515 (1)) — nợ 2e đã trả; XML doc `CarrierRejected` + chú thích module (D-519) đã sửa.
- **Test** (`qa`, `3411380f`): `ShippingHubLat2f1Tests` 39 ca (TuongThich, CanCancel/D-520, factory ETO ~4800 tổ hợp, ETO cột nguồn (đúng 1 ngoại lệ `FailureKind`), TC-08, D-511 grep, 0 Setting TTL khoá) + sửa 2 ca B2 (không xoá) + `NC-46…NC-53`.
- **Tài liệu:** `shp-001` v0.5.11 → v0.5.13 (D-520 `CanCancel` + TC-71; D-521/522/523 + TC-72…TC-80; Q25 đóng), `shp-002` §6.1 một dòng, `SHP-001-arch` đồng bộ 8 chỗ (§3.5/§3.6/§3.7/§5.1–5.4/§6/§7, đánh dấu `2f-1` ✅), `SHP-001-testplan` mục `W20-2f-1`.
- **Đo khoá phân tán (nợ `2f`):** ABP 10.7 `IAbpDistributedLock.TryAcquireAsync` chỉ nhận thời gian chờ; Host dùng Medallion Redis, lease mặc định 30 s tự gia hạn, nhả khi dispose ⇒ **không** thêm Setting `ShipmentCreateLockTtlSeconds` (D-523 (10)); chưa đo bằng `redis-cli`.

## 2. Chưa xong / cắt giữa

Hàng `W20-2` **chưa xong**. Không có tệp dở, không có stash. Còn (theo `SHP-001-arch` §7, đã cập nhật):
- **`W20-2f-2`**: `ShipmentController` (`[UnitOfWork(isTransactional: false)]` ở action `Create`/`Cancel`) + **test đồng bộ UoW controller↔app service** + map HTTP mã `eCommerce:Shipping:*` (`eCommerceHttpApiHostModule.cs:510-533`) + resource thông điệp (`0103` = `Hãng vận chuyển từ chối yêu cầu: {reason}.`, TC-70) + **đo thứ tự DI** `AddTransient<GhnCarrierProvider>` (module) vs `AddHttpClient<GhnCarrierProvider>("ghn")` (Host) bằng khởi động Host thật + 4 TC dở (TC-72, TC-74 b–d, TC-75, TC-77 a–c) + `pnpm gen:api`/`schema.d.ts` (có `canCancel`, bỏ `sorting` — có chủ đích).
- **`W20-2g`**: ước tính phí đơn/giỏ (gọi `EnsureTuongThich` ở nhánh estimate, `FailureReason = 0101`) + cache + carriers/rates + 3 metric counter (điều kiện D-523 (11): tên + `All` + instrument + `XC-005` §5.1 cùng commit, xong **trước `dong-wp`**).
- **`W20-2h`**: `ShipmentSubmitRetryWorker` (note = null, directory `null` ⇒ giữ `SubmitFailed`, TC-73) + `Submitting` mồ côi + gauge `shipping_shipments_pending_submit` + integration PostgreSQL + TC-80.

## 3. Migration đã áp

Không có. `N239` không sinh/áp migration (D-522 (3) chọn bỏ `Reason` khỏi ETO thay vì thêm cột; `pg_dump` không cần).

## 4. Quyết định mới

Tất cả `TẠM CHỐT (DEC, uỷ quyền)`, ghi `decisions.md` + `hang-doi-xem-lai.md`:
- **`D-520`** — `ShipmentDto.CanCancel` (tên tiếng Anh theo D-09, không `CoTheHuy`) = `Shipment.CoTheHuy()` ở một hàm map; true cả với `Draft`; server vẫn gác `0105`; không gộp permission. `reviewBefore`: `W20-3` · `dong-wp` · WP-21.
- **`D-521`** — (1) `BuildAsync` chữ ký as-built: cân/COD/ToAddress chỉ từ `Shipment`, job `Note = null`; (6) `TuongThich` AddressModel DB vs options, lệch ⇒ `0101`; (7) mô phỏng vẫn đòi `FromAddress` đủ.
- **`D-522`** — (2) `AggregateVersion = "{SubmitAttemptCount}:{(int)Status}"` chỉ để truy vết; (3) bỏ `Reason` khỏi `ShipmentCancelledEto`, `CancelledAtUtc` = `attempt.OccurredAtUtc`, `FailureKind` là ngoại lệ có tên duy nhất; (5) huỷ `Draft` 0 ETO, 0 attempt.
- **`D-523`** — (8) `ShipmentDto` không có `CorrelationId`; (10) không Setting TTL khoá; (11) hoãn metric sang 2g/2h; (12) `GetShipmentsInput` bỏ `Sorting`.
- Tiền lệ (không dòng mới): huỷ không xác nhận ⇒ giữ `Created`, 0 ghi, NÉM mã (D-130 (5)); allowlist `CarrierAddressMappingContractDto` (D-515 (1)).
- `D-511` vẫn **ĐỀ XUẤT — chờ người**. Không có dòng nào do người chốt trong phiên.

## 5. Nợ / rủi ro

1. **`D-511`** (xem Chờ người) — hỏi **trước `W20-5`**. Chủ: người.
2. **Thứ tự DI chưa đo (rủi ro thật)** — làm ở `2f-2` bằng Host thật. Chủ: `be`/`qa` `2f-2`.
3. **Thông điệp `0103` + map HTTP `eCommerce:Shipping:*` chưa có** (resource chưa tồn tại trong repo; `WithData("reason", …)`/`("provider", …)` đã gắn sẵn). Chủ: `be` `2f-2`.
4. **Metric chưa có** (D-523 (11)): 3 counter ở `2g`, gauge ở `2h`; **chặn `dong-wp`** nếu thiếu. Chủ: `be` `2g/2h`; ORCH ghi vào hàng `2g/2h` của bảng.
5. **`reason` huỷ gửi nguyên văn cho GHN** qua `CarrierCancelRequest` — chưa xác minh GHN có nhận/hiển thị (R3-2); SRS §15.2 F14. Chủ: `ba`/người (R3-2).
6. **`gen:api`:** snapshot `packages/api-client/openapi.v1.json` hiện **0** chữ "Shipment" (endpoint chưa vào snapshot); làm mới cần Host chạy (`spec:snapshot`). Chủ: `be` `2f-2` (ngay sau controller).
7. **Chưa kiểm sau lát:** khoá lease 30 s chưa đo bằng `redis-cli`; `GetListAsync` phân trang ổn định (TC-79b) cần integration PostgreSQL (`2h`); `check-agent-artifact.ps1 -Kind testplan` còn **ĐỎ** (8 BR chưa test: 001, 003, 007, 018, 019, 020, 025, 027 — giảm từ 14; thuộc `2f-2/2g/2h`), G4 chỉ đo cuối `W20-4`.
8. **`negative-control.ps1 -Testplan` chèn dòng vào mục NC đầu tiên của testplan (lát `W20-2a`)** — với testplan chia lát phải chép tay (`qa` đã làm). Nên sửa script (vùng `ops`). Chủ: `ops` (không chặn).
9. **Tham chiếu dòng Host cũ lệch** ở arch §1.1/§3.1/§3.7 — sửa khi `2f-2` chạm Host. `docreview` P3 từ N237 chưa sửa; `sal-002` còn 2 lỗi `check-feature-doc` có từ trước.
10. **Chặn release (từ N234/N235):** `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`) ⇒ đơn thật ném `0107`; sandbox GHN/OTP do người; API production cấm; R6 cần `D-xx` riêng.
11. **`D-520`…`D-523` là quyết định tạm của DEC** — nằm trong hàng đợi xem lại; không có dòng nào chạm tiền/tồn kho/hợp đồng liên module đã có bên tiêu thụ.
12. Cảnh báo "thiếu khối JSON cuối" (`canh-bao.jsonl`): `decider` ×2, `ba` ×2, `arch` ×1 — đều có khối JSON ở kênh hand-back, `ngoaiVung` = 0.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); ba vị từ ở một chỗ `ShipmentAttempts.cs` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W20-2` → mở lại `W20-2` (lát `W20-2f-2`).**

- Lát kế: **`W20-2f-2`** (xem §2) — thứ tự: `be` controller + map HTTP + resource `0103` → ORCH build → commit → khởi động Host đo thứ tự DI + `pnpm gen:api` → `qa` test đồng bộ UoW + endpoint 200/401/403 + TC-70/72/74b–d/75/77 + NC → ORCH đo lại → commit + push. Không cần `decider`/`ba` trừ khi `be` trả `docDeviation`. Sau đó `2g` → `2h`.
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 (chạy lại ở đầu phiên).
- Giữ cách dặn "làm gọn" cho `be`/`qa` (≤ 40–45 lượt) và gọi vai **tuần tự**.

```text
Trạng thái phiên: DỞ DANG W20-2 → mở lại W20-2 (lát W20-2f-2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N239: `a915d86a` (docs D-520), `2cfc0a2f` (2f-1 nguồn), `d5cdc14b` (D-521..523), `6813f20f` (áp D-521..523), `886d2ba3` (shp-001 v0.5.13), `3411380f` (test + NC), cùng commit đóng phiên (arch + handover + bảng + `07`; nguồn sự thật `git log -1`).
- Đã push `origin/feat/gd3-wp20-ghn` (tới `3411380f`; commit đóng phiên push cùng lúc). **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `decider` | 2 | `D-520`; `D-521…D-523` (12 mục) |
| `ba` | 2 | `shp-001` v0.5.12 (D-520); v0.5.13 (D-521…523) |
| `be` | 2 | 51 lượt công cụ (2f-1); 22 lượt (áp D-521…523) |
| `qa` | 1 | 36 lượt; 39 ca + NC-46…NC-53 |
| `arch` | 1 | đồng bộ 8 chỗ `SHP-001-arch` |
| `docrev` | 0 | tài liệu chỉ đồng bộ theo as-built + D-xx; `check-feature-doc` ĐẠT |

`artifacts/agents/canh-bao.jsonl`: chỉ cảnh báo "thiếu khối JSON cuối" (mục 5.12); `ngoaiVung` = 0. Hạn mức `/usage`: chưa đo.

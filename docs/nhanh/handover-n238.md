# Handover N238 — WP-20 / hàng `W20-2` (chuỗi `gd3-2`) — DỞ DANG: lát `W20-2e` xong và xanh; còn `W20-2f…2h`

> Phiên `N238` · chuỗi `gd3-2` · WP-20 · hàng `W20-2` (`loai=code`, bước `F3 BE`, vai ORCH · be · qa · ba · arch · decider) · nhánh `feat/gd3-wp20-ghn` · ngày 13/12/2026.
> Cắt phiên ở **điểm xanh** giữa `2e` và `2f` (lát `2f` lớn ~600 dòng, chạm UoW/khoá/ETO/permission — không mở dở).

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH tự chạy, nhánh `1159663a`): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 · `dotnet build eCommerce.slnx --no-incremental` → 0 error · 8 warning (CS8604, có sẵn) · `dotnet test test/eCommerce.Tests` → 3894 ca, 0 fail · `node --test .claude/hooks/test/hooks.test.mjs` → 49/49 · `kiem-link-tai-lieu.ps1` → PASS.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau `be`, sau `qa`) | 0 | 0 error · **8 warning** (bằng baseline, 0 warning mới) |
| `dotnet test test/eCommerce.Tests` (cuối phiên) | 0 | **4119** ca (+225 so với 3894), 0 fail, 0 skip |
| `tools/agents/negative-control.ps1` NC-34…NC-45 (do `qa` chạy) | 0 ×12 | đỏ → khôi phục xanh (log đỏ: 0 `error CS`); `git status modules src` sạch sau cùng |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối, 0 lỗi |
| `check-agent-artifact.ps1 -Kind decision -Id D-519 -Path docs/nhanh/decisions.md` | 0 | ĐẠT |
| `check-feature-doc.ps1` (`shp-001-…` v0.5.11) | 0 | ĐẠT — 16/16 mục, 27/27 BR có test |

Việc làm:
- **`W20-2e`** — `be` dựng, ORCH build + commit `2e365ec3`; `qa` viết 225 test + NC, ORCH đo lại, commit `31f9759e` (đã push `origin/feat/gd3-wp20-ghn`).
  - `ShippingHub.Domain/Carriers/`: `IShippingCarrierProvider`, `IShippingCarrierProviderFactory` (+ `TryGetLookup`), `IShippingCarrierLookup`, `CarrierLookupResult`, `CarrierAddress`, `CarrierShipmentItem`, `CarrierFeeResult`, `CarrierCreateShipmentRequest`, `CarrierCancelRequest/Result`, `CarrierFailureMessageMasker` (bất biến D-129 ở ctor); `ShippingHubSettingDefinitionProvider` (8 Setting) + `ShippingHubSettingNames` (Domain.Shared).
  - `ShippingHub.Application`: `ShippingHubOptions`, `ShippingCarrierProviderFactory` + `ShippingCarrierProviderRegistration`, `Ghn/GhnPayloadMapper`, `Ghn/GhnCarrierProvider` (mô phỏng tất định khi `EnableLiveCalls=false`; đường thật qua typed `HttpClient` `ghn`, retry vòng tay chỉ `Transient`, 0 gói NuGet mới), `ShippingHubApplicationModule`.
  - Host: `Configure<ShippingHubOptions>("ShippingHub")` + `AddHttpClient<GhnCarrierProvider>("ghn")`; `appsettings.json` mục `ShippingHub:Providers:ghn` toàn khoá rỗng, `Enabled=false`, `EnableLiveCalls=false`.
  - Test: `CarrierRecordsTests` · `ShippingCarrierProviderFactoryTests` · `GhnCarrierProviderTests` · `GhnMapperMaskerTests` · `ShippingHubOptionsSettingsDiTests` · `ShippingHubCarrierKienTrucTests` (225 ca). Binder cấu hình **giữ** `OrdinalIgnoreCase` của `Providers` (nghi vấn của `be` không xảy ra).
- **Tài liệu:** `shp-001` v0.5.10 → v0.5.11 (S19 khung typed `HttpClient`, S20 `CarrierLookupResult`, S21 ánh xạ HTTP GHN, S22 `D-519`; TC-70 thêm; Q23 đóng, Q24 hoãn); `SHP-001-arch` §3.4/§3.5/§3.7/§7/§9.1 (S19–S22)/§9.3/§10; `docs/tests/SHP-001-testplan.md` mục `W20-2e` + NC-34…NC-45; `07` §13 một dòng.

## 2. Chưa xong / cắt giữa

Hàng `W20-2` **chưa xong**: còn `W20-2f…2h` (~1550 dòng theo `SHP-001-arch` §7). Không có tệp dở, không có stash. Cây sạch sau commit đóng phiên (ngoài `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked có từ trước — không đụng).

## 3. Migration đã áp

Không có. `N238` không sinh/áp migration (migration `Added_ShippingHub_CarriersAndShipments` đã áp ở `N236`, `pg_dump` `artifacts/pg-dump/N236-W20-2.dump` 197121 B).

## 4. Quyết định mới

- **`D-519`** (`TẠM CHỐT (DEC, uỷ quyền)`, ghi `decisions.md` + `hang-doi-xem-lai.md`; `reviewBefore` = `W20-2f` (Q23) · `dong-wp` WP-20 · khi adapter đầu tiên cài `IShippingCarrierLookup` / thiết kế A2 (Q24) · release): (Q23) `0103` giữ giá trị/tên/HTTP 400, nghĩa mở rộng = "hãng từ chối yêu cầu" (tính phí/tạo/huỷ), thông điệp `Hãng vận chuyển từ chối yêu cầu: {reason}.`; (Q24) **không** sửa `CarrierLookupResult` hôm nay — khi có adapter cài lookup, bắt buộc một hàm thuần phân loại `Found=true` khuôn S11/D-517, không nhét vào ctor.
- `D-511` vẫn **ĐỀ XUẤT — chờ người**. Không có dòng nào do người chốt trong phiên.

## 5. Nợ / rủi ro

1. **`D-511`** (xem Chờ người) — hỏi **trước `W20-5`**.
2. **Thứ tự DI chưa đo (rủi ro thật):** `AddHttpClient<GhnCarrierProvider>("ghn")` của Host có đè/bị đè bởi `AddTransient<GhnCarrierProvider>` của module không? Nếu module thắng, adapter nhận `HttpClient` trần (đường mô phỏng không lộ). **`2f` đo bằng probe khởi động Host thật.** Chủ: `be`/`qa` `2f`.
3. **Ca `B2_ShippingHub_Application_CHUA_tham_chieu_Messaging_*` (mới, NC-44):** `2f` thêm `ProjectReference` Messaging (ngoại lệ `D-515`) ⇒ **sửa** ca này cùng PR (đổi sang kiểm namespace Idempotency), không xoá. Chủ: `be`/`qa` `2f`.
4. **`ShipmentDto` có lộ `CoTheHuy`?** (`SHP-001-Q-N237-BA2`, khuyến nghị (a) additive) — chưa qua `decider`; đưa vào lượt `decider` đầu `W20-2f`. Chủ: ORCH.
5. **19 ràng buộc `Shp*` chưa ánh xạ mã lỗi DB** (`RangBuocChuaAnhXa.txt`) — `2f` duyệt từng dòng (nhất là `UX_ShpShipments_…_ClientOrderCode`, `…_OrderId_Generation`). Chủ: `be` `2f`.
6. **TC-70 (thông điệp `0103` không còn "tạo vận đơn") + XML doc `ShippingHubErrorCodes.cs:18` + chú thích sai `ShippingHubApplicationModule.cs:42` (còn nhắc `IHttpClientFactory`)** — làm ở `2f` (D-519). Chủ: `be`/`qa` `2f`.
7. **Giả định GHN chưa kiểm (R3-2):** tên trường/header/path trong `GhnPayloadMapper`, dấu hiệu báo trùng `client_order_code` (message chứa `exist/duplicate/tồn tại`), `401/403 ⇒ Configuration` — tất cả fixture tự viết. Trần 100 s mặc định của `HttpClient` khi `CallTimeoutSeconds > 100` chưa có ca test.
8. **Tham chiếu dòng Host cũ lệch** ở arch §1.1/§3.1/§3.7 (số mới: `:103`, `:249`, `:520-535`, `:548-578`) — sửa khi `2f` chạm Host.
9. **docreview P3 từ N237 chưa sửa** (xem `handover-n237.md` §5.7) và `sal-002` còn 2 lỗi `check-feature-doc` có từ trước. `check-agent-artifact.ps1 -Kind testplan` còn **ĐỎ** (14 BR chưa test: 001, 002, 003, 005, 006, 007, 010, 016, 017, 018, 019, 020, 025, 027 — thuộc `2f`/`2g`); G4 chỉ đo cuối `W20-4`.
10. **Chặn release (từ N234/N235):** `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`) ⇒ đơn thật ném `0107`; sandbox GHN/OTP do người; API production cấm; R6 cần `D-xx` riêng; TTL khoá ABP 10.7 chưa đo (`2f`).
11. Cảnh báo "thiếu khối JSON cuối" trong `canh-bao.jsonl` (`ba`, `arch`): đều có khối JSON ở kênh hand-back, `ngoaiVung` = 0. `qa` làm gọn 225 ca trong 37 lượt (không chạm trần) — giữ cách dặn "làm gọn" cho các lát sau.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); ba vị từ ở một chỗ `ShipmentAttempts.cs` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W20-2` → mở lại `W20-2` (lát `W20-2f`).**

- Lát kế theo `SHP-001-arch` §7: **`W20-2f`** — `ShipmentAppService` tạo/huỷ/đọc + `ShipmentRequestBuilder` + khoá + guard (`IdempotencyOutcome`) + ETO outbox + `ShipmentController` (`[UnitOfWork(isTransactional: false)]`) + test đồng bộ UoW controller↔app service + test ETO marker/ánh xạ trường→cột + 8 permission + map HTTP mã lỗi + test. **Nên cắt `2f` làm 2 nửa** (2f-1: app service + builder + ETO; 2f-2: controller + permission + map HTTP) vì ~600 dòng. Lượt `decider` đầu lát: `BA2` (`CoTheHuy` trong `ShipmentDto`) + `D-511` nếu người đã trả lời. Sau đó `2g` → `2h`. Mỗi lát: `be` code → ORCH build → commit nguồn → `qa` test + NC → ORCH đo lại → commit + push. Không cần `pg_dump`/migration mới (trừ khi `2f` phát hiện thiếu cột — dừng, báo).
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 (chạy lại ở đầu phiên).

```text
Trạng thái phiên: DỞ DANG W20-2 → mở lại W20-2 (lát W20-2f).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N238: `2e365ec3` (2e nguồn), `31f9759e` (2e test + testplan), cùng commit đóng phiên (tài liệu SRS/arch + `D-519` + handover + bảng; nguồn sự thật `git log -1`).
- Đã push `origin/feat/gd3-wp20-ghn`. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `be` | 1 (2e) | 36 lượt công cụ; trả 3 `docDeviation` + 5 câu mở, đã áp vào tài liệu |
| `qa` | 1 (2e) | 37 lượt; 225 ca, NC-34…NC-45 tự chạy script |
| `ba` | 2 (gồm 1 `SendMessage` áp `D-519`) | SRS v0.5.10 → v0.5.11; không sửa `*-arch.md` (đúng thiết kế hook) |
| `arch` | 1 | áp S19–S22 + §3.4 vào `SHP-001-arch.md` |
| `decider` | 1 | `D-519` (Q23 (a), Q24 (c)) |
| `docrev` | 0 | tài liệu chỉ đồng bộ theo as-built + `D-519`; `check-feature-doc` ĐẠT |

`artifacts/agents/canh-bao.jsonl`: cảnh báo "thiếu khối JSON cuối" (kênh hand-back, mục 5.11); `ngoaiVung` = 0. Hạn mức `/usage`: chưa đo.

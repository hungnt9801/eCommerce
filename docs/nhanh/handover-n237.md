# Handover N237 — WP-20 / hàng `W20-2` (chuỗi `gd3-2`) — DỞ DANG: lát `W20-2c` + `W20-2d` xong và xanh; còn `W20-2e…2h`

> Phiên `N237` · chuỗi `gd3-2` · WP-20 · hàng `W20-2` (`loai=code`, bước `F3 BE`, vai ORCH · be · qa · ba · arch · docrev · decider) · nhánh `feat/gd3-wp20-ghn` · ngày 13/12/2026.
> Phiên `N236` (cắt ngang, **không có handover riêng**) đã làm `W20-2c-1` (khung 5 project) + `W20-2c-2` (migration); `N237` đối soát rồi hoàn tất `2c` và làm `2d`. Cắt phiên ở **điểm xanh** giữa hai lát.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH tự chạy, nhánh `77b00af8`): `dotnet build eCommerce.slnx --no-incremental` → 0 error · 8 warning (CS8604, có sẵn) · `dotnet test test/eCommerce.Tests` → 3626 ca, 0 fail · `node --test .claude/hooks/test/hooks.test.mjs` → 49/49 · `kiem-link-tai-lieu.ps1` → PASS.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau 2c-3, sau 2c test, sau 2d, sau 2d test) | 0 | 0 error · **8 warning** (bằng baseline, 0 warning mới) |
| `dotnet test test/eCommerce.Tests` sau 2c (test) | 0 | **3700** ca (+74), 0 fail, 0 skip |
| `dotnet test test/eCommerce.Tests` sau 2d (test, cuối phiên) | 0 | **3894** ca (+194 → tổng +268 so với 3626), 0 fail, 0 skip |
| `dotnet test test/eCommerce.IntegrationTests --filter PostgreSqlShippingHub` (qa chạy, Docker thật) | 0 | 54 ca xanh (1 phút 43 giây); filter gồm `PostgreSqlSchemaTests` → 103 xanh, đếm index NND **127 → 135** |
| `tools/agents/negative-control.ps1` NC-9…NC-18 (2c) | 0 ×10 | đỏ → khôi phục xanh (log đỏ: 0 `error CS`) |
| `tools/agents/negative-control.ps1` NC-19…NC-33 (2d) | 0 ×15 | đỏ → khôi phục xanh (log đỏ: 0 `error CS`; NC-21 chỉ test duyệt 2160 tổ hợp bắt được) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass (đầu phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết (sau mỗi lần sửa tài liệu) |
| `npm --prefix tools run check:mermaid` (arch sửa) | 0 | 215 khối, 0 lỗi |
| `check-agent-artifact.ps1 -Kind decision -Id D-518` | 0 | ĐẠT |
| `check-agent-artifact.ps1 -Kind docreview` (`SHP-001-n237-docreview.md`) | 0 | `DOC-OK`, 0 P1, 2 P2 (đã sửa, xem dưới), 4 P3 |

Việc làm (mỗi lát = `be` code → ORCH build + commit nguồn → `qa` test + NC → ORCH đo lại → commit + push):
- **`W20-2c`** — `N236`: khung 5 project `ShippingHub.*` + `eCommerce.slnx` + entity + EF config + migration `Added_ShippingHub_CarriersAndShipments` (EF sinh) + seed `ghn` (`ShippingCarrierDataSeedContributor`, `IsEnabled=false`). `N237`: Host `[DependsOn] ShippingHubApplicationModule` (`e747616f`); test `ShippingHubModelTests` (43, index 8+6+3 tên đích danh, FK Restrict, CHECK, `StatusSource` NOT NULL, B1/B7), `ShippingHubEnumTests` (7), `ShippingHubModuleKienTrucTests` (18, B2 đọc IL, B3, B7), `DbSetRegistrationTests` +6, Integration `PostgreSqlShippingHubSchemaTests` (51) + `PostgreSqlShippingHubSeedTests` (3, DbMigrator thật), `PostgreSqlSchemaTests` 127→135, `schema.sql` sinh lại (+155 dòng). Commit `e747616f`, `f395d252`.
- **`W20-2d`** — hàm thuần `ShippingHub.Domain`: `ShipmentCodes.TaoClientOrderCode`, `ShipmentAttempts` (theo (b) của `D-511`), `ShipmentFailureMapper` (toàn phần, S17), `ShipmentStateMachine` (6 cạnh, NÉM `0105`), `Shipment.Apply*` + `CoTheHuy()`, `ShippingMoney.ToVndMinorUnits`, `ShipmentWeight.Tinh`, `ShippingHubLockKeys`, `FeeEstimateCacheKey`, + dựng sẵn `CarrierCreateShipmentResult`, `CarrierFeeRequest` (**`2e` dùng lại, không dựng lại**). 194 test (`ShippingHubHamThuanTests` 62, `ShipmentFailureMapperTests` 56 gồm duyệt 2160 tổ hợp, `ShipmentAttemptsTests` 36, `ShipmentStateMachineTests` 40). Commit `12b69dd2`, `b986d4de` (áp D-518), `51877fed`.
- **Tài liệu:** `shp-001` v0.5.9 (Q1–Q4 + S18 + 2 P2 docreview), `SHP-001-arch` (§3.3, §3.5, §5.2, §7, §9.1 S18), `addr-002`/`sal-002` đổi "⬜ kế hoạch" → "✅ đã dựng" cho `2a`/`2b`; `docs/tests/SHP-001-testplan.md` mục `W20-2c` + `W20-2d` + NC-9…NC-33. Commit `98b9bb94`, `5f1552b7`.

## 2. Chưa xong / cắt giữa

Hàng `W20-2` **chưa xong**: còn `W20-2e…2h` (~2050 dòng theo `SHP-001-arch` §7). Không có tệp dở, không có stash. Cây sạch sau commit (ngoài `agents/state/**` + bảng do `PH` sửa và `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked có từ trước — không đụng).

## 3. Migration đã áp

`Added_ShippingHub_CarriersAndShipments` (do EF sinh, expand-only, 5 bảng `Shp*` mới, 0 đụng bảng có dữ liệu) — **áp ở `N236`** trên DB dev bằng `dotnet run --project src/eCommerce.DbMigrator`, `pg_dump` trước khi áp: `artifacts/pg-dump/N236-W20-2.dump` = **197121 B** (ghi trong commit `77b00af8`; thư mục `artifacts/` không vào git). `N237` **không** áp thêm migration. Integration test dựng DB riêng bằng Testcontainers và chạy lại DbMigrator thật: xanh (5 bảng, 17 index, seed `ghn` tắt).

## 4. Quyết định mới

- **`D-518`** (`TẠM CHỐT (DEC, uỷ quyền)`, ghi `decisions.md` + `hang-doi-xem-lai.md`; `reviewBefore` = release / `dong-wp` WP-20 / WP-21 / khi `SHP-004` khai mã `04xx`): gộp 4 câu lát `2d` — (Q1) mã lỗi hợp lệ = tập `const string` của `ShippingHubErrorCodes`, ngoài tập (kể cả `0999`) ⇒ `0103`; (Q2) `ShipmentWeight`: `null`/`0` ⇒ Σ, âm ⇒ `0110`, SKU 0 g ok khi tổng > 0; (Q3) `Shipment.CoTheHuy()` fail-closed; (Q4 = SRS-delta S18) `Rejected` không bao giờ mang mã, `Business`/`Configuration` kèm mã ⇒ `TransientFailure` + `0103`, không `Generation + 1` (bảo vệ `D-109` (4)).
- `D-511` vẫn **ĐỀ XUẤT — chờ người**; code theo (b), đổi sang (a′) = sửa một vị từ + một vế ở `ShipmentAttempts.cs` + đảo hai nhóm test `D511_b_*`.
- Không có dòng nào do người chốt trong phiên.

## 5. Nợ / rủi ro

1. **`D-511`** (xem Chờ người) — hỏi **trước `W20-5`**.
2. **`ShipmentDto` có lộ `CoTheHuy`?** (câu mở `SHP-001-Q-N237-BA2` của `ba`; khuyến nghị (a) thêm `bool CoTheHuy` additive) — chưa qua `decider`; đưa vào lượt `decider` đầu `W20-2f`. Chủ: ORCH.
3. **19 ràng buộc `Shp*` chưa ánh xạ mã lỗi DB** (11 CHECK + 8 unique) khai ở `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt`; `W20-2f` phải duyệt từng dòng, nhất là `UX_ShpShipments_…_ClientOrderCode` và `…_OrderId_Generation` (đua tạo vận đơn). Chủ: `be` `2f`.
4. **`EnableLiveCalls=false`** chưa kiểm được (`ShippingHubOptions` là lát `2e`); `2e` thêm test + chú thích B2 "ngoại lệ có chủ — `D-515`" khi thêm `ProjectReference` Messaging vào `ShippingHub.Application.csproj`; NC B2 mức IL (cần đột biến csproj + .cs) làm ở `2e`.
5. **NC chưa chạy bằng script cho CHECK/NND trên PostgreSQL thật** (test đọc `schema.sql` chưa commit lúc đó ⇒ script từ chối): chỉ có bằng chứng gián tiếp (test chạy migration thật + NC-10/13/14 ở tầng model). Có thể bổ sung ở `2h` (integration).
6. **`check-agent-artifact.ps1 -Kind testplan` vẫn ĐỎ** (16/27 BR chưa có test — thuộc `2e…2h`); G4 chỉ đo cuối `W20-4`. `LastProviderEventAtUtc`/`PendingConfirmStatus` test đặt bằng reflection (SHP-002 chưa có phương thức công khai).
7. **docreview P3 chưa sửa** (tuỳ chọn, `ba`): §6.3 :701 + §12 :981 thiếu ca `0110` âm/mọi SKU 0 g; TC-63 dùng `0402` làm dữ liệu mẫu, Q21 nhắc `0401`; A4/§3.1/§6.3 :696/§12 :1006 còn "huỷ trước khi lấy hàng" (lỏng hơn `CoTheHuy()`); BR-023 thiếu vế `Quantity ≤ 0` ⇒ `ArgumentOutOfRange`. `sal-002` còn 2 lỗi `check-feature-doc` **có từ trước** (5/23 BR chưa test, thiếu mục đối chiếu Nhanh).
8. **Chặn release (từ N234/N235):** `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`) ⇒ mọi đơn thật ném `0107`; sandbox GHN/OTP do người; API production cấm; R6 (GHN chống trùng) cần `D-xx` riêng trước release; TTL khoá ABP 10.7 + gói retry chưa đo (`W20-2f`).
9. **Hook chưa chặn ghi qua `Bash`** (từ N235 mục 5.5) — việc của chủ `.claude/**` (người); không sửa ở phiên này. `ba` bị hook chặn sửa `*-arch.md` đúng như thiết kế ⇒ ORCH giao `arch` áp (làm ở phiên này); lần sau gọi `arch` thẳng cho tệp arch.
10. Cảnh báo "thiếu khối JSON cuối" trong `canh-bao.jsonl` của `be`/`qa`/`ba`…: mọi báo cáo đều có khối JSON ở kênh hand-back; `ngoaiVung` = 0. **Hạn chế vận hành:** `qa` hai lần chạm trần 60 lượt khi viết một lát lớn — chia lát `qa` ≤ ~200 test hoặc nhắc "làm gọn" trong prompt; `SendMessage` bảo tiếp tục thì ra được báo cáo.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); ba vị từ ở một chỗ `ShipmentAttempts.cs` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W20-2` → mở lại `W20-2` (lát `W20-2e`).**

- Lát kế theo `SHP-001-arch` §7: **`W20-2e`** — cổng adapter + factory (`TryGetLookup`) + `GhnCarrierProvider` (mô phỏng + đường thật sau `GhnPayloadMapper`, HTTP giả) + `ShippingHubOptions` (`FromAddress.SchemaVersion`) + Setting provider + test (~500 dòng). **Dùng lại** `CarrierCreateShipmentResult`/`CarrierFeeRequest` đã ở `ShippingHub.Domain/Carriers`. Sau đó `2f` (`ShipmentAppService` + controller + khoá + ETO + 8 permission; `decider` đầu lát cho `BA2` + `D-511` nếu người đã trả lời) → `2g` → `2h`. Mỗi lát: `be` code → ORCH build → commit nguồn → `qa` test + NC → ORCH đo lại → commit + push. Không cần `pg_dump`/migration mới (migration đã áp ở N236).
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 (chạy lại ở đầu phiên).

```text
Trạng thái phiên: DỞ DANG W20-2 → mở lại W20-2 (lát W20-2e).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N237: `e747616f` (2c-3 host), `f395d252` (2c test), `12b69dd2` + `b986d4de` (2d nguồn), `51877fed` (2d test), `98b9bb94` (D-518 + tài liệu), `5f1552b7` (sửa P2), cùng commit đóng phiên (nguồn sự thật `git log -1`).
- Đã push `origin/feat/gd3-wp20-ghn`. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `be` | 2 (2c-3; 2d + 1 lượt sửa Q1–Q4 qua `SendMessage`) | 2c-3: 10 lượt công cụ; 2d: 25 |
| `qa` | 2 (2c: chạm trần 60 lượt, `SendMessage` tiếp ⇒ xong; 2d: 27 lượt) | NC-9…NC-33 tự chạy script; testplan ghi bằng Write/Edit |
| `ba` | 1 | bị hook chặn `SHP-001-arch.md` (đúng thiết kế) ⇒ 5 chỗ sửa giao `arch` |
| `arch` | 1 | áp A–E vào `SHP-001-arch.md` |
| `decider` | 2 | lượt chuẩn bị (`TAM_CHOT`, 4 câu) + lượt ghi `D-518` |
| `docrev` | 1 | kiểm nhanh `D-513` (1): `DOC-OK` 0 P1 / 2 P2 (đã sửa) / 4 P3 |

`artifacts/agents/canh-bao.jsonl`: cảnh báo "thiếu khối JSON cuối" (kênh hand-back, mục 5.10); `ngoaiVung` = 0. Hạn mức `/usage`: chưa đo.

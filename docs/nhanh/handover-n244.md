# Handover N244 — WP-20 / hàng `W20-4` (chuỗi `gd3-2`) — XONG `F4 QA` + `F5 REV` (`VERDICT: PASS`, P1 = 0)

> Phiên `N244` · chuỗi `gd3-2` · WP-20 · hàng `W20-4` (`loai=code`, bước `F4-F5`, vai ORCH · qa · rev · decider · ba · arch · be) · nhánh `feat/gd3-wp20-ghn` · ngày 14/12/2026.
> Chạm `.cs` (sửa 3 tệp sản phẩm theo `D-532`), 0 migration, 0 gói mới, `schema.d.ts` không đổi.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (HEAD `47d03ae6`): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 · `hooks.test.mjs` 49/49 · `kiem-link-tai-lieu.ps1` PASS · `dotnet build eCommerce.slnx --no-incremental` 0 error / 8 warning · `dotnet test test/eCommerce.Tests` 4295 pass.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (cuối phiên, sau `be` + `qa`) | 0 | 0 error · **8 warning (bằng baseline)** · 1 m 44 s |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **4318** pass, 0 fail (4295 → 4312 sau `qa` vòng 1 → 4318 sau `qa` vòng 2) |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ShippingHub` | 0 | **90**/90 (4 m 36 s; trước vòng sửa 82) |
| `pnpm test` (`apps/admin-web`) | 0 | 18 file · **293** ca (272 → 293; `qa` vòng 1) |
| `pnpm lint` | 0 | 0 error · 1 warning cũ (`e2e/tests/08-xuat-csv.spec.ts`); warning mới của `qa` (BOM ở dòng 93) đã sửa ở vòng 2 của `qa` |
| `pnpm typecheck` | 0 | `tsc --noEmit` sạch |
| `check-agent-artifact.ps1 -Kind testplan … -Srs shp-001…` | 0 | ĐẠT — 27/27 BR có test |
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/SHP-001-review.md` | 0 | ĐẠT — `verdict=PASS · P1=0` (0 P2 · 7 P3) |
| `check-feature-doc.ps1 -WP14` shp-001 v0.5.20 (`ba`) | 0 | 16/16 mục · 27/27 BR · TC §14.3: 95 (93 phải pass, 2 hoãn) |
| `negative-control.ps1` NC-118 (ORCH tự chạy, script chính thức) | 0 | đột biến mất tên khoá ở thông điệp `0101` ⇒ đỏ 1/75 (`TC92a…`, 0 `error CS`) ⇒ khôi phục xanh |
| `kiem-link-tai-lieu.ps1` | 0 | PASS 0 tham chiếu chết |

**KHÔNG chạy lại ở phiên này:** `kiem-tat-ca.ps1` (đầy đủ hoặc `-DayDu`) — thuộc `W20-5` (G6); toàn bộ `test/eCommerce.IntegrationTests` (chỉ lọc `ShippingHub`); `pnpm build`/`gen:api`/`check:i18n` (FE không đổi so với N243 ở phần sản phẩm).

Việc làm (nhánh `feat/gd3-wp20-ghn`):
- **`qa` vòng 1** (`8addd351`): 3 BR thiếu mã (`BR-SHP-001-001/-007/-020`) thực ra chưa có test thật ⇒ viết `ShippingHubW204BrTests.cs` (15 ca) + `ShippingCarrierSeedConfigKeyTests.cs` (2 ca, `D-531` ⑥(d)) + Vitest `shp001-w20-3.test.ts` (21 ca, `D-531` ⑥(a)(b)(c) + `docCsvBangGia`); `NC-99…NC-111` đỏ→xanh. Đo lại `AddressNormalizationTests.TC08_BR007` chạy riêng: 2/2 xanh (11 s).
- **`rev` vòng 1** (`6f94ff4f`): `CHANGES`, 0 P1, 3 P2 → `decider` ra **`D-532`**.
- **`ba` + `arch`** (`0216d713`): `shp-001` v0.5.20 (TC-15 viết lại, TC-85…TC-94 mới), `SHP-001-arch` vòng 8 (§5.2 + §6).
- **`be`** (`6dcc1b68`): `CancelShipmentAsync` dưới khoá `ShipmentCreate` + đọc lại + nhánh lệch; `ShippingHubProviderOptions.AllowSimulation` + 3 nhánh `GhnCarrierProvider`; `appsettings.Development.json`.
- **`qa` vòng 2** (`6dcc1b68`, `c7c395df`): fixture `AllowSimulation = true` tường minh, 8 ca integration mới (`ShippingHubD532HostTests.cs`), 6 ca unit mới; `NC-112…NC-117`.
- **`rev` vòng 2**: `PASS`.

## 2. Chưa xong / cắt giữa

Hàng `W20-4` **xong**. Không có tệp dở, không có stash. Tệp untracked `docs/ops/UI-52-deploy.md.n218-khong-dung` có từ trước phiên, không đụng.

## 3. Migration đã áp

Không có. `pg_dump` không cần.

## 4. Quyết định mới

- **`D-532`** (TẠM CHỐT, DEC, `reviewBefore` = `rev` vòng 2 cho #3/#4 — **đã qua**; release cho #1 và runbook #4; `WP-21` cho ràng buộc khoá #3): #1 (b) nợ có chủ, Pha 1 giữ `estimatedShippingFee = null`; #3 huỷ dưới khoá + đọc lại + `carrierCancelled`; #4 `AllowSimulation`. Hàng đợi `docs/agents/hang-doi-xem-lai.md` đã có dòng.
- `D-531` (TẠM CHỐT, `reviewBefore = W20-4`): `rev` vòng 2 không phản đối; vẫn ở hàng đợi xem lại của người.
- `D-511` vẫn **ĐỀ XUẤT — chờ người**.

## 5. Nợ / rủi ro

1. **`rev` PASS nhưng KHÔNG đọc hết** (ghi đúng trong `docs/reviews/SHP-001-review.md`): thân `ShipmentFeeEstimator`, `ShippingCatalogService`, `ShipmentEtoFactory`, `CarrierAddressCodeDirectory`; FE `shipping/*` (trang), `messages/*.json`, `lib/shipping-catalog.ts`; thân các ca `ShippingHubD532HostTests.cs`, `shp001-w20-3.test.ts`, test host `Lat2f2`/`Lat2h`. Diff WP ≈ 42,5k dòng / 174 tệp — một lượt `rev` không phủ hết. Không phần nào trong số đó chạm luồng tiền/quyền/idempotency đã review, nhưng **không** coi là đã review. Chủ: người/`rev` ở PR cuối chuỗi.
2. **Hai P3 mới do `rev` vòng 2 (không chặn):** #8 Pha 0 không kiểm cờ mô phỏng/live ⇒ hãng bật mà chưa bật cờ thì mỗi lần tạo sinh một vận đơn `SubmitFailed`/`0101`; #9 FE chưa đọc `data.carrierCancelled` (người dùng chỉ thấy `0105` chung); #10 `TC-90` chưa assert dòng log `Error` cố định (logger lười của `ApplicationService`). Cộng P3 cũ #2 (so `!=` decimal ở `ShipmentAppService.cs:191`, `ShipmentSubmitRetryJob.cs:417`), #5, #6, #7.
3. **#1 E8/ADR-04 là nợ có chủ** (`D-532` ①, SRS Q29): metric `shipping_fee_discrepancy_total` và badge E8 chỉ chạy với `Shipment` có ước tính gieo sẵn; tạo mới từ đầu luôn `null`. Mở lại khi có snapshot phí đã hiển thị (WEB-003/SAL-002) hoặc luồng admin ước tính trước.
4. **e2e/visual tab Vận đơn: hoãn có chủ** (thiếu fixture đơn có snapshot giao hàng — `IOrderShippingDirectory.Delivery = null` ⇒ đơn thật ném `0107`; ảnh visual phải sinh trên Linux). Phủ thay thế: Vitest `D-531` ⑥ + `ShippingHubLat2f2HostTests` + `ShippingHubD532HostTests`. Chủ: `ops` ở `W20-5` / sau khi `WEB-003` có snapshot.
5. **Playwright `reuseExistingServer: true`**: Host chạy từ binary cũ sẽ không có `AllowSimulation` ⇒ khởi động lại Host trước khi chạy e2e vận chuyển.
6. **Integration đầy đủ chưa đo lại** sau `D-532` (chỉ lọc `ShippingHub` 90/90). Ca flaky `AddressNormalizationTests.TC08_BR007` (N243 §5 #1) vẫn chưa chứng minh nguyên nhân; chạy riêng xanh 2/2. Đo ở G6 `W20-5` (trên Linux/CI nếu được).
7. **Negative control NC-112…NC-117 do `qa` chạy tay** (giao thức sha256: sao byte gốc → đột biến → test → khôi phục → so sha256) vì `negative-control.ps1` trả exit 3 với tệp chưa commit của `be`. ORCH đã chạy lại bằng script chính thức một ca (NC-118, cùng tính chất #4); có thể chạy lại cả sáu bằng script giờ mã đã commit.
8. **Vai ghi ngoài vùng:** `be` ghi 4 tệp test (`test/**` thuộc `qa`) ⇒ ORCH `git restore`, giữ diff ở `artifacts/agents/n244-be-fixture.diff`, `qa` áp lại. `ba` bị chặn ghi `SHP-001-arch.md` ⇒ để đoạn ở một tệp tạm trong `docs/inbox/`, `arch` chép, ORCH xoá tệp tạm. Hook báo "thiếu khối JSON cuối" với `ba`, `rev`, `be` dù báo cáo có khối JSON (`artifacts/agents/canh-bao.jsonl`).
9. **`kiem-tat-ca` 68/70 (`B2`, `Y1`) nợ từ `N210`; `pnpm build` Windows EPERM symlink (`D-335`)** — không đổi, không nới cổng.
10. **Nợ cũ giữ nguyên:** `D-526` · `reason` huỷ gửi GHN chưa xác minh (R3-2) · sandbox GHN/OTP do người · `XC-005` §5.1 thiếu 7 dòng `loyalty_*` · định dạng CSV bảng giá do FE tự chọn (N243 §5 #6).

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code đang theo (b); test khoá hành vi (b) | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** (hàng kế) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W20-4` → mở `W20-5`.**

- Hàng kế: **`W20-5`** (`dong-wp`): F6 `ops` + G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (không chạy song song build/test khác) · tệp deploy của `SHP-001` (khuôn `docs/ops/<MÃ>-deploy.md`) có đường lùi · `07` §13 một dòng · xanh ⇒ push fast-forward `feat/gd3-wp20-ghn:tich-hop/gd3-2`. Trên Windows `-DayDu` đỏ tất yếu ở so ảnh (`dong-wp-g6-chi-linux`) ⇒ cân nhắc dispatch `ci.yml` trên nhánh WP.
- Hỏi người `D-511` **trước** `W20-5`.
- Nhắc `ops`: deploy doc ghi `AllowSimulation` (mặc định `false`; chỉ `appsettings.Development.json` bật) — production/staging **không** bật; thiếu cờ ⇒ `0101`.

```text
Trạng thái phiên: XONG W20-4 → mở W20-5.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N244: `8addd351` (F4 `qa`), `6f94ff4f` (`rev` v1 + `D-532`), `0216d713` (SRS v0.5.20 + arch), `6dcc1b68` (code + test `D-532`), `c7c395df` (NC-118), cùng commit đóng phiên (handover + review + bảng + `07`; nguồn sự thật `git log -1`).
- Đẩy `origin/feat/gd3-wp20-ghn`. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `qa` | 3 | vòng 1 (F4), nhắc sửa BOM, vòng 2 (`D-532`) |
| `rev` | 2 vòng | vòng 1 chạm trần 30 lượt giữa chừng rồi tiếp bằng `SendMessage`; vòng 2 PASS |
| `decider` | 1 | `D-532` |
| `ba` | 2 | v0.5.20 + sửa tham chiếu inbox |
| `arch` | 1 | vòng 8 §5.2 + §6 |
| `be` | 1 | ghi 4 tệp ngoài vùng ⇒ ORCH khôi phục |
| `fe` · `ops` · `docrev` | 0 | — |

`artifacts/agents/canh-bao.jsonl`: xem §5 #8 (hai chỗ ghi ngoài vùng, đã khôi phục/chuyển vai; 0 tệp lọt vào commit sai vùng). Hạn mức `/usage`: chưa đo.

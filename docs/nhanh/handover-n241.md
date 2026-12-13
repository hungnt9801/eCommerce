# Handover N241 — WP-20 / hàng `W20-2` (chuỗi `gd3-2`) — DỞ DANG: lát `W20-2g` xong và xanh; còn `W20-2h`

> Phiên `N241` · chuỗi `gd3-2` · WP-20 · hàng `W20-2` (`loai=code`, bước `F3 BE`, vai ORCH · decider · be · ba · arch · qa · fe) · nhánh `feat/gd3-wp20-ghn` · ngày 13/12/2026.
> Cắt phiên ở **điểm xanh** sau `2g` (ước tính phí đơn/giỏ + carriers/rates + 3 metric + 6 route + NC + `gen:api`). Lý do cắt: ngữ cảnh ORCH đã dài sau 9 lượt vai; `2h` (worker + gauge + integration PostgreSQL) là lát mới, nên mở phiên sạch.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH tự chạy, nhánh `b6f52c01`): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 · `dotnet build eCommerce.slnx --no-incremental` → 0 error · 8 warning (CS8604, có sẵn) · `dotnet test test/eCommerce.Tests` → 4186 ca, 0 fail · `node --test .claude/hooks/test/hooks.test.mjs` → 49/49 · `kiem-link-tai-lieu.ps1` → PASS.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (sau `be`, sau `qa`, và trong `kiem-tat-ca`) | 0 | 0 error · **8 warning** (bằng baseline, 0 warning mới) · kiểm mốc build "đã vào" 149 tệp |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **4269** ca (+83 so với 4186), 0 fail, 0 skip |
| `dotnet test test/eCommerce.IntegrationTests` (trong `kiem-tat-ca`, Docker thật) | 0 | **558** ca xanh, 18 phút 53 giây |
| `negative-control` NC-62…NC-72 (`qa`, script, 11 lượt) | 0 ×11 | đỏ → khôi phục xanh (65/65); `qa` mở log đỏ: 0 `error CS`; `git status modules src shared` sạch sau mỗi lượt |
| `pnpm spec:snapshot` + `pnpm gen:api` (`fe`, Host thật cổng 54275, DB dev; không migrate, không gọi GHN) | 0 | 103 → **108** path `/api/v1`; thêm 5 path `/api/v1/shipping/**` (6 route) + 13 schema; so khoá JSON: 0 khoá xoá/đổi; `schema.d.ts` +348/−0; `gen:api` lần hai không đổi |
| `kiem-openapi-drift.ps1` · `pnpm typecheck` (`fe`) | 0 ×2 | drift 0 · tsc 0 lỗi |
| `kiem-tat-ca.ps1` (cổng nhẹ, ORCH, nền, log `artifacts/agents/n241/kiem-tat-ca.out.log`) | **1** | bước 1–14 **xanh** (build · mốc · unit 4269 · integration 558 · mermaid · cổng tài liệu · FE · `gen:api` không đổi · bất biến DB 25/25); bước [15] `test-cong-kiem` **74/76** — hai ca đỏ `B2` + `Y1` **có từ `N210`** (xem §5 #5); 0 tệp `tools/` đổi ở phiên này |
| `check-feature-doc.ps1 -WP14` shp-001 v0.5.16 (`ba`) | 0 | 16/16 mục, 27/27 BR có test |
| `kiem-link-tai-lieu.ps1` (`ba`/`arch`/ORCH) · `check:mermaid` (`arch`) | 0 | PASS 0 tham chiếu chết · 0 lỗi |

Việc làm (commit trên nhánh `feat/gd3-wp20-ghn`):
- **`be`** (`4bfc68ab`): `ShipmentFeeEstimator` (ước tính đơn/giỏ: cache → provider, hãng lỗi ⇒ DTO `FailureReason` không ném, không cache) · `ShippingCatalogService` (carriers Get/Upsert có audit, bảng giá Get/Import idempotent `Import:{t}:{sha256}`) · `ShpCarrier.Reconfigure` · `ShipmentRequestBuilder.BuildFeeRequestAsync` · 6 method ở `IShipmentAppService` + DTO · 6 route ở `ShipmentController` (`api/v1/shipping`) · 3 counter metric (`shipping_carrier_call_failed_total`, `shipping_shipment_duplicate_ignored_total`, `shipping_fee_discrepancy_total`) + nhãn `reason` đóng 4 giá trị + điểm phát `invalid_address`. 0 migration, 0 gói mới.
- **`qa`** (`ac9e6c0b`, `75ee2777`): `ShippingHubLat2gTests` **65 ca** (TC-01a, TC-70 đường ước tính, TC-74c–d, TC-80 phần đơn vị, TC-81…TC-84, nhập bảng giá) + sửa 2 test cũ theo hợp đồng mới (`TC08_f` 5 → 11 action, `RepVanHanhTests` 47 → 50 tên metric) + testplan mục `W20-2g` + NC-62…NC-72.
- **`ba`/`arch`** (`591a0187`): `shp-001` v0.5.15 → **v0.5.16** · `SHP-001-arch` vòng 7 · `XC-005` §5.1 thêm 3 metric.
- **`fe`** (`0a15ea07`): `openapi.v1.json` + `schema.d.ts` sinh từ Host thật.

## 2. Chưa xong / cắt giữa

Hàng `W20-2` **chưa xong**. Không có tệp dở, không có stash. Còn:
- **`W20-2h`**: `ShipmentSubmitRetryWorker` (TC-73) + `Submitting` mồ côi + gauge `shipping_shipments_pending_submit` (metric thứ 4 của D-523 (11), **chặn `dong-wp`** nếu thiếu) + integration PostgreSQL (TC-79 b, TC-09, TC-80 điểm phát `DuplicateIgnored`/`FeeDiscrepancy` sau commit Pha 3).
- Ca HTTP end-to-end 200/401/403 của **11** route (K-06): quyền mới kiểm bằng reflection + app service gọi thẳng — làm cùng `2h` (fixture Host tiến trình con có user/token).
- TC-55/56/57/58 (nửa provider)/60 với `ShipmentFeeEstimator` thật (TTL biên, khoá cache theo tenant, tạo không đọc cache, GHN 503) chưa có ca; `qa` ghi trong testplan.
- `TC-01b` (tra bảng giá nội bộ) **hoãn có chủ đích** theo `D-526`.

## 3. Migration đã áp

Không có. `N241` không sinh/áp migration (`pg_dump` không cần). `fe` khởi động Host trên DB dev chỉ để lấy swagger (không migrate) và đã tắt đúng tiến trình của mình.

## 4. Quyết định mới

Tất cả `TẠM CHỐT (DEC, uỷ quyền)`, ghi `decisions.md` + `hang-doi-xem-lai.md` (`check-agent-artifact -Kind decision` DAT cho cả 5):
- **`D-526`** — hoãn tra `ShpShippingRates` ở ước tính (SRS không có công thức; tự đặt = bịa số tiền hiện cho khách); mở lại khi `ba` chốt công thức + có biểu phí GHN thật (R3-2). `reviewBefore`: release.
- **`D-527`** — TC-70 đường ước tính kiểm DTO (`FailureReason`, `FailureMessage` đã che), không kiểm ngoại lệ; tạo/huỷ giữ `D-524`. Thay một phần `D-524`. `reviewBefore`: `W20-2g`; release.
- **`D-528`** — 7 ca "hãng chưa sẵn sàng" ⇒ `200` + `FailureReason 0101`; lỗi dữ liệu đơn/địa chỉ vẫn NÉM; COD null ⇒ ước tính không COD. `reviewBefore`: release.
- **`D-529`** — nhãn `reason` là tập đóng `{transient, business, not_configured, invalid_address}`; `timeout` hoãn. `reviewBefore`: `dong-wp` WP-20.
- **`D-530`** — audit cấu hình hãng đủ cho WP-20 (ABP AuditLog + comment "trước → sau" + log `[SHP-AUDIT]`, method không `Get` đều `virtual`). `reviewBefore`: release.
- `D-511` vẫn **ĐỀ XUẤT — chờ người**. Không có dòng nào do người chốt trong phiên.

## 5. Nợ / rủi ro

1. **`D-511`** (xem Chờ người) — hỏi **trước `W20-5`**. Chủ: người.
2. **Gauge `shipping_shipments_pending_submit`** chưa có (D-523 (11)) — `2h`; **chặn `dong-wp`**. Chủ: `be` `2h`.
3. **`D-526` nợ có chủ:** công thức tra bảng giá nội bộ + biểu phí GHN thật (R3-2). Chủ: `ba`/người, trước khi muốn ước tính "0 lời gọi hãng".
4. **Số dòng cũ trong `D-526`/`D-528`/`D-530`** (vd `ShipmentFeeEstimator.cs:146-189` thực tế `:172-216`) — dòng `D-xx` TẠM CHỐT, không sửa tay; SRS/arch đã dùng số dòng đúng. Chủ: DEC khi xem lại.
5. **`test-cong-kiem` bước [15] 74/76 (`B2`, `Y1`)** — nợ có từ `N210` (`handover-n223.md` §1): `B2` ghi baseline CRLF làm ca tiêm khối không khớp; `Y1` do 3 launcher gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` (memory `ui-chain-clean-worktree-gate`). **Không nới cổng**; handover này **không** ghi "`kiem-tat-ca` exit 0". G3 chính thức thuộc `dong-wp` (Linux). Chủ: `ops`/người.
6. **`shp-004-adapter-ghtk.md:295`** vẫn ghi `/api/app/shipping/...` (nợ N240 #3). Chủ: `ba` khi tới SHP-004.
7. **`reason` huỷ gửi nguyên văn cho GHN** chưa xác minh (R3-2; SRS §15.2 F14). Chủ: `ba`/người.
8. **`check-agent-artifact.ps1 -Kind testplan`** còn báo thiếu BR của lát khác (001, 003, 007, 020); G4 chỉ đo cuối `W20-4`. `negative-control.ps1 -Testplan` không dùng được với testplan chia lát ⇒ `qa` điền bảng NC thủ công. Chủ: `ops` (không chặn).
9. **Khoá lease 30 s** chưa đo bằng `redis-cli` (D-523 (10)); TC-79b cần integration `2h`.
10. **Chặn release (từ N234/N235):** `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`) ⇒ đơn thật ném `0107`; sandbox GHN/OTP do người; API production cấm.
11. **`D-520`…`D-530` là quyết định tạm của DEC** — trong hàng đợi xem lại; không dòng nào chạm tiền thật/tồn kho/hợp đồng liên module đã có bên tiêu thụ.
12. **Vai ghi ngoài vùng (đã xử lý):** `be` ghi `ShippingHubLat2gTests.cs` ngoài vùng ⇒ ORCH dời ra `artifacts/agents/n241/ShippingHubLat2gTests.cs.be-ngoai-vung`, `qa` viết lại bản chính thức. Cảnh báo "thiếu khối JSON cuối" (`canh-bao.jsonl`): `decider`, `arch`, `qa`, `fe` — đều có báo cáo ở kênh hand-back. Lần sau dặn `be` chạy `spec:snapshot` xong thì **dừng** (đã giao `fe` ở phiên này, không lặp lỗi N240).

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); ba vị từ ở một chỗ `ShipmentAttempts.cs` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W20-2` → mở lại `W20-2` (lát `W20-2h`).**

- Lát kế: **`W20-2h`** — đọc `SHP-001-arch` §7 hàng `2h` + shp-001 TC-73/TC-79/TC-80/TC-09 ⇒ `be` (≤ 40–45 lượt: `ShipmentSubmitRetryWorker`, `Submitting` mồ côi, gauge) ⇒ ORCH build ⇒ commit ⇒ `qa` (unit + integration PostgreSQL + HTTP 200/401/403 + NC) ⇒ `fe` chỉ nếu đổi route (không dự kiến) ⇒ ORCH đo lại ⇒ commit + push. Sau `2h`: hàng `W20-2` có thể `done` nếu DoD G3 đủ (gauge có), rồi `W20-3`.
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 (chạy lại ở đầu phiên).
- Giữ cách dặn "làm gọn", gọi vai **tuần tự**; `be` không ghi `docs/features/**`, `packages/api-client/**`, `test/**`. `kiem-tat-ca.ps1` đầy đủ mất ~35 phút (integration 19 phút) — chạy nền, log ra tệp.

```text
Trạng thái phiên: DỞ DANG W20-2 → mở lại W20-2 (lát W20-2h).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N241: `4bfc68ab` (2g nguồn), `ac9e6c0b` (65 ca test + 2 test hợp đồng), `591a0187` (D-526…D-530 + tài liệu), `75ee2777` (NC-62…72), `0a15ea07` (openapi + schema), cùng commit đóng phiên (handover + bảng + `07`; nguồn sự thật `git log -1`).
- Đẩy `origin/feat/gd3-wp20-ghn` ở cuối phiên. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `be` | 3 (1 + 2 lần tiếp) | 42 lượt (2g) + 2 việc nhỏ; 1 lần ghi ngoài vùng (test) đã dời |
| `decider` | 1 | `D-526`…`D-530` (28 lượt) |
| `ba` | 1 | shp-001 v0.5.16 + XC-005; bị hook chặn ghi `SHP-001-arch.md` (đúng luật) ⇒ giao `arch` |
| `arch` | 1 | `SHP-001-arch` vòng 7 |
| `qa` | 2 | đợt 1: 53 lượt (65 ca + 2 test cũ); đợt 2: 18 lượt (NC-62…72) |
| `fe` | 1 | 15 lượt (`spec:snapshot` + `gen:api`) |
| `docrev` | 0 | tài liệu chỉ đồng bộ theo as-built + D-xx; `check-feature-doc` ĐẠT |

`artifacts/agents/canh-bao.jsonl`: xem mục 5.12. Hạn mức `/usage`: chưa đo.

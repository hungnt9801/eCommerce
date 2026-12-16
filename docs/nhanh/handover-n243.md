# Handover N243 — WP-20 / hàng `W20-3` (chuỗi `gd3-2`) — XONG `F3 FE`: tab Vận đơn + màn Hãng + màn Bảng giá + mã tra cứu

> Phiên `N243` · chuỗi `gd3-2` · WP-20 · hàng `W20-3` (`loai=code`, bước `F3 FE`, vai ORCH · fe · ba · decider) · nhánh `feat/gd3-wp20-ghn` · ngày 13/12/2026.
> Chỉ đổi `apps/admin-web` + tài liệu. 0 tệp `.cs`, 0 migration, 0 gói mới, `schema.d.ts` không đổi.

## 1. Đã xong — việc + số đo

Baseline đầu phiên: HEAD không có thay đổi BE so với N242 (`git diff c54dda86 HEAD -- modules src test` rỗng) ⇒ dùng số của N242 (build 0 error · 8 warning, 4295 ca, integration 568). `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 (điều kiện vào). ORCH không chạy riêng baseline 6 lệnh đầu phiên; các số đo bên dưới lấy lại ở cuối phiên.

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `pnpm lint` (`apps/admin-web`, sau mỗi lượt `fe`) | 0 | 0 error · 1 warning có sẵn (`e2e/tests/08-xuat-csv.spec.ts`, không thuộc diff) |
| `pnpm typecheck` | 0 | `tsc --noEmit` sạch |
| `pnpm test` | 0 | 17 file · **272** ca pass (không đổi — `fe` không sửa test) |
| `pnpm check:i18n` | 0 | vi 2142 khoá = en 2142 khoá |
| `pnpm gen:api` + `git status packages/api-client` | 0 | 108/108 path, `schema.d.ts` **không đổi** |
| `kiem-tat-ca.ps1` (đầy đủ, nền) bước 1–3 | 0 | build 0 error · unit **4295** pass, 0 fail |
| `kiem-tat-ca.ps1` bước 4 integration | **1** | **567/568**: 1 ca đỏ `AddressNormalizationTests.TC08_BR007_job_lo_A4_…` (16 s); suite 43 m 33 s (lần N242: 22 m 33 s) — xem §5 #1 |
| `dotnet test test/eCommerce.IntegrationTests --filter AddressNormalizationTests.TC08_BR007` (chạy riêng) | 0 | 2/2 pass (42 s) |
| `kiem-tat-ca.ps1 -BoQuaIntegration` (nền, lượt 2; log `artifacts/agents/n243/kiem-tat-ca-nhanh2.out.log`) | **1** | bước 1–13 **xanh**: build 166 s · unit 4295 · mermaid · cổng tài liệu · FE typecheck+Vitest 272 · lint · contrast · Storybook · i18n · gen:api không đổi · bất biến DB; bundle `BỎ QUA ĐỎ` (Windows, `D-335`); bước 14 `test-cong-kiem` **68/70** (`B2`, `Y1` — nợ N210) |
| `check-feature-doc.ps1 -WP14` shp-001 v0.5.19 (`ba`) | 0 | 16/16 mục, 27/27 BR có test |
| `kiem-link-tai-lieu.ps1` | 0 | PASS 0 tham chiếu chết (603 tệp `.md`, 1639 link) |
| `check-agent-artifact.ps1 -Kind decision -Id D-531` (`decider`) | 0 | ĐẠT |
| Host thật `GET /api/v1/shipping/carriers` (401) và `/api/v1/no-such-route` (404) | — | cả hai có `X-Correlation-Id` (32 hex); Host đã dừng, cổng 54275 đóng |

`pnpm build` ở `apps/admin-web`: **exit 1** trên Windows ở bước `Collecting build traces` (EPERM tạo symlink `.next/standalone`; `Compiled successfully`, lint/type pass, 4/4 trang tĩnh) — môi trường, `D-335`/`D-410`; chỉ G6 trên Linux/CI xác nhận.

Việc làm (nhánh `feat/gd3-wp20-ghn`):
- **`fe` lượt 1** (`591a6b7e`): tab `?tab=shipment` ở chi tiết đơn (`components/shipping/OrderShipmentPanel|ShipmentActions|ShipmentAttempts`, `lib/shipping.ts`): mã vận đơn/hãng/trạng thái/phí/COD/cân nặng; phí thật vs ước tính + badge E8; COD chỉ đọc + chú thích OTP (ADR-07); nút Tạo vận đơn (spinner, single-flight); Huỷ vận đơn (hộp thoại, `reason` bắt buộc, theo `canCancel` D-520, quyền Cancel riêng); timeline "Lịch sử gọi hãng" chỉ đọc (`DuplicateIgnored` khác màu); map mã `0101`–`0113` vi/en.
- **`fe` lượt 2** (`2227e4c5`): `/{business}/shipping/carriers` (bảng + form sửa hãng, không token/secret — BR-015), `/{business}/shipping/rates` (bảng + nhập CSV → `rows`, cảnh báo vàng ADR-04), nhóm menu "Vận chuyển" (`lib/menu.ts`; `lib/menu.test.ts` 6 ca vẫn xanh).
- **`ba`** (`fd595673`, `7f9cb624`): `shp-001` v0.5.17 → v0.5.18 → **v0.5.19** — §10 đồng bộ as-built, §15.1 Q27/Q28, mục "Trạng thái triển khai" mới.
- **`decider`**: `D-531` (TẠM CHỐT) — Q27 (a) giữ cột "Khối cấu hình" suy từ quy ước, `CarrierDto` không thêm `ConfigKey`; Q28 (a) BFF chuyển tiếp `X-Correlation-Id`.
- **`fe` lượt 3** (`9d566f12`): `lib/correlation.ts`, `components/shipping/MaTraCuu.tsx`, BFF `route.ts`, `ApiError.correlationId`; "Mã tra cứu: {id}" ở khối lỗi 3 màn vận chuyển.

## 2. Chưa xong / cắt giữa

Hàng `W20-3` (F3 FE) **xong**. Không có tệp dở, không có stash. Tệp untracked `docs/ops/UI-52-deploy.md.n218-khong-dung` có từ trước phiên, không đụng.

## 3. Migration đã áp

Không có. `pg_dump` không cần.

## 4. Quyết định mới

- **`D-531`** (TẠM CHỐT, DEC, `reviewBefore = W20-4`): Q27 (a) + Q28 (a), cách lùi ghi trong dòng. Hàng đợi `docs/agents/hang-doi-xem-lai.md` đã có dòng.
- `D-511` vẫn **ĐỀ XUẤT — chờ người** (xem Chờ người).

## 5. Nợ / rủi ro

1. **Integration 567/568 ở lượt đầy đủ** — ca `AddressNormalizationTests.TC08_BR007_job_lo_A4_chi_chon_dia_chi_tho_chua_co_review_va_mac_dinh_tat` đỏ lúc suite chạy 43 phút (gần gấp đôi N242), xanh 2/2 khi chạy riêng. Diff BE từ N242 rỗng ⇒ nghi flaky do tải máy (Docker, container `u52-sinh-anh` đang chạy). **Chưa chứng minh** nguyên nhân; không nới test. Handover này **không** ghi "`kiem-tat-ca` exit 0". Chủ: `qa` (đo lại ở G4 `W20-4`; nếu tái diễn trên Linux ⇒ điều tra).
2. **Test FE mới chưa có** (luật `fe` không sửa `*.test.*`/`e2e`): Vitest cho `lib/correlation.ts` (`chonHeaderPhanHoi`/`docCorrelationId`: hợp lệ, sai ký tự, > 64, thiếu header, `Set-Cookie` không lọt), `taoApiError` (có/không header), `khoiCauHinhHang(' GHN ')`, `docCsvBangGia`; ca xUnit `ConfigKey == ProviderCode` cho hãng seed; e2e + dữ liệu đơn có/không vận đơn + quyền `Shipping.*`; ảnh visual chi tiết đơn đổi (thêm tab); negative control đỏ→xanh cho (a) và (d) của `D-531` ⑥. Chủ: `qa` ở `W20-4`. Lưu ý: `KetQuaVanDon`/`KetQuaCatalog` loại `loi` có thêm trường bắt buộc `correlationId: string | null`.
3. **Diff vượt ~600 dòng** (21 tệp, +2223/−6 gồm cả tài liệu; riêng `apps/admin-web` ≈ 1900 dòng, ~320 dòng là khoá i18n): toàn tệp mới gắn liền, không cắt được ở điểm xanh khác; chia 3 commit FE. `rev` ở `W20-4` cần đọc theo từng commit.
4. **`CorrelationId` chưa đo phản hồi lỗi có thân JSON** (cần token); mới đo 401 + 404 có header. Nếu Host không trả header ở phản hồi nghiệp vụ thì dòng mã tra cứu không hiện ⇒ ghi nợ `be`.
5. **Hoãn có chủ (SRS "Trạng thái triển khai")**: chưa dùng `estimate-order-fee` ở bước tạo vận đơn, tạo không có hộp thoại xác nhận; vận đơn cũ (generation thấp) chỉ hiện tổng số; "Checkout — bước vận chuyển" thuộc `WEB-003`; `schema.d.ts` không khai `Idempotency-Key` cho 4 route ghi ⇒ FE không gửi, dựa server.
6. **Định dạng CSV nhập bảng giá do FE tự chọn** (SRS §10 v0.5.18 đã ghi, nhãn tin cậy FE) — chưa có xác nhận của người/hãng; không hỗ trợ dấu phẩy trong ngoặc kép.
7. **`test-cong-kiem` 68/70 (`B2` của `kiem-ngan-sach-bundle.ps1`, `Y1` của `nen-tang.ps1`)** — đúng hai ca nợ từ `N210` (`handover-n223.md` §1); `tools/` không đổi ở phiên này; không nới cổng. Chủ: `ops`/người.
8. **Nợ cũ giữ nguyên:** `D-526` · `reason` huỷ gửi GHN chưa xác minh · `IOrderShippingDirectory.Delivery = null` ⇒ đơn thật ném `0107` (chặn release) · sandbox GHN/OTP do người; `XC-005` §5.1 thiếu 7 dòng `loyalty_*`; `check-agent-artifact -Kind testplan` còn 3 BR chưa gắn mã (`BR-SHP-001-001/-007/-020`).
9. **Vai:** cả `fe`, `ba` ×2 đều bị hook báo "thiếu khối JSON cuối" dù báo cáo hand-back có khối JSON (ghi ở `artifacts/agents/canh-bao.jsonl`); không có tệp ghi ngoài vùng (`git status` sau mỗi vai).

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code đang theo (b); test khoá hành vi (b) | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W20-3` → mở `W20-4`.**

- Hàng kế: **`W20-4`** (`F4 QA` → `F5 REV`): `qa` phủ mọi `BR-` + negative control đỏ→xanh (gồm các test nợ ở §5 #2 và `D-531` ⑥), `check-agent-artifact.ps1 -Kind testplan` exit 0; rồi `rev` `VERDICT: PASS`, P1 = 0. Đo lại integration `TC08_BR007` (§5 #1).
- Gọi vai **tuần tự**; `qa` không sửa code sản phẩm; `D-531` `reviewBefore = W20-4`.

```text
Trạng thái phiên: XONG W20-3 → mở W20-4.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · commit phiên N243: `591a6b7e`, `2227e4c5`, `9d566f12` (FE), `fd595673`, `7f9cb624` (SRS), cùng commit đóng phiên (handover + bảng + `07`; nguồn sự thật `git log -1`).
- Đẩy `origin/feat/gd3-wp20-ghn`. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `fe` | 3 | lượt 1 (tab Vận đơn), 2 (hãng + bảng giá + menu), 3 (`CorrelationId`); lượt 3 tự bật Host thật rồi dừng đúng tiến trình |
| `ba` | 2 | v0.5.18, v0.5.19 |
| `decider` | 1 | `D-531` |
| `arch` · `qa` · `rev` · `docrev` | 0 | `qa`/`rev` ở `W20-4` |

`artifacts/agents/canh-bao.jsonl`: xem §5 #9. Hạn mức `/usage`: chưa đo.

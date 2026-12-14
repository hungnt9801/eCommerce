# Handover N256 — WP-21 / hàng `W21-3` (chuỗi `gd3-2`) — F3 FE `SHP-002` (`D-537`) XONG — hàng `W21-3` ĐẠT DoD

> Phiên `N256` · chuỗi `gd3-2` · WP-21 · hàng `W21-3` (`loai=code`, bước `F3 FE`, mã `SHP-002`, vai ORCH · `fe` · `ba`) · nhánh `feat/gd3-wp21-webhook-van-don` · ngày 15/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (ORCH đo): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-21` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0 (0 error, 8 warning cũ) · `dotnet test test/eCommerce.Tests --no-build` **5108** pass · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` 49/49 · FE `pnpm test` 293 ca (18 tệp) · docker postgres 5433 + redis 6380 healthy.

Phạm vi: **không** phải "WP không có FE" — SRS §10 + `D-537` chốt FE tối thiểu trên panel có sẵn. Nợ UI còn lại (nút "Đối soát ngay", hộp "Sửa trạng thái", danh sách lọc `StatusSource`, màn lệch, màn ánh xạ mã, liệt kê `Unmatched`) = nợ có chủ `WEB-001`, không mở WP.

| Việc | Kết quả / số đo |
|---|---|
| `fe` (i) nhãn nguồn | `OrderShipmentPanel.tsx` thêm dòng "Nguồn trạng thái" (`data-testid="shipment-status-source"`): `Webhook` "Hãng báo" · `Reconciliation` "Đã đối soát" · `Manual` "Sửa tay" · `Pull` "Tra hãng" · `Command` "Lệnh hệ thống (chưa có tin hãng)"; giá trị lạ/thiếu ⇒ "Nguồn không xác định". i18n `vi`/`en` cùng 2167 khoá (`pnpm check:i18n` OK) |
| `fe` (ii) timeline | `ShipmentEvents.tsx` (mới): `GET /api/v1/shipping/shipments/{id}/events?MaxResultCount=100` qua `apiGet` phía server (token không ra client); primitive `Timeline` sẵn có (không sửa `packages/ui`); mới nhất trước; 0 nút sửa/xoá; `PendingConfirmation` vàng "chờ đối soát xác nhận", `IgnoredStale` xanh dương "Tin cũ — bỏ qua", `Rejected` đỏ kèm `failureCode`; chưa có mã hãng ⇒ không gọi; lỗi tải ⇒ `ShipmentEventsError` (Alert + `MaTraCuu` + link thử lại), panel không sập |
| `fe` (iii) badge | giữ nguồn `status`; `ShipmentDto` không thêm trường (`D-520` (ii)) |
| Tệp đổi | `OrderShipmentPanel.tsx` +32 · `lib/shipping.ts` +3 · `messages/vi.json` +33/−1 · `messages/en.json` +33/−1 · mới `ShipmentEvents.tsx` (103) · `lib/shipping-events.ts` (85) · `lib/shipping-events.test.ts` (255, 33 ca) — tổng < 600 dòng, 0 tệp ngoài vùng `fe` |
| `ba` | SRS `shp-002` v0.4.16 → **v0.4.17**: §10 ⬜ → ✅ (`48a648a0`) + giới hạn kiểm (test chỉ phủ hàm thuần), §15.2 F6, dòng đối chiếu `D-536`/`D-537`, §15.4. 0 đổi BR (14) / test case (53) |
| ORCH chạy lại (không tin số vai) | `pnpm lint` exit 0 (1 warning cũ `e2e/tests/08-xuat-csv.spec.ts`) · `pnpm typecheck` exit 0 · `pnpm test` exit 0, **293 → 326** (19 tệp) · `pnpm gen:api` (chạy ở **gốc repo**) exit 0, 115/115 path, `git status -- packages/` rỗng ⇒ `schema.d.ts` không đổi · **`pnpm build` exit 1** chỉ do EPERM symlink `.next/standalone` (D-335/D-361; `✓ Compiled successfully` + `✓ Generating static pages (4/4)` đã qua; 8 dòng EPERM, không lỗi khác) · `kiem-tat-ca.ps1 -BoQuaIntegration` bước 12 (gen:api không đổi) + 13 (DB 25/25) xanh, bước 14 **68/70** (đúng baseline B2/Y1 từ N210; script exit 1 vì bước 14, không do phiên này) · `kiem-link-tai-lieu.ps1` PASS 0 tham chiếu chết |

Commit đã đẩy `origin`: `48a648a0` (FE). Commit đóng phiên chứa SRS v0.4.17, `07` §13, handover, bảng chuỗi.

**Chưa chạy trong phiên này:** BE không đổi nên không chạy lại integration (360 từ N255) · `pnpm build` thật trên Linux (chỉ CI ở `W21-5`) · Playwright / render component (nợ `qa`) · negative control cho `lib/shipping-events.test.ts` (thuộc F4, `W21-4`).

## 2. Chưa xong / cắt giữa

Hàng `W21-3` **đạt DoD** (F3 FE theo `D-537`). Cây sạch sau commit đóng phiên; không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

## 3. Migration đã áp

Không có (hàng FE, 0 migration, 0 `pg_dump`). Migration gần nhất vẫn `20261214091433_Added_ShippingHub_DiscrepancyChecks` (N252).

## 4. Quyết định mới

Không có `D-xx` mới (làm đúng `D-537`; `docDeviation` = null).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Test FE mới chỉ phủ **hàm thuần** (vitest `environment: node`, không DOM): chưa test render `ShipmentEvents`/panel (3 trạng thái, màu `PendingConfirmation`/`IgnoredStale`, "chưa có mã hãng ⇒ không gọi") và chưa có Playwright; `fe` không ghi được `apps/admin-web/test/**`, `e2e/**` | `qa` · `W21-4` |
| 2 | Negative control cho `shipping-events.test.ts` (đột biến map nhãn/màu ⇒ đỏ → khôi phục xanh) chưa chạy | `qa` · `W21-4` |
| 3 | `pnpm build` trên Windows luôn EPERM (D-335/D-361) ⇒ cổng build FE chỉ đo thật ở CI Linux (`W21-5` dispatch `ci.yml` trên nhánh WP) | `ops` · `W21-5` |
| 4 | Bảng "Trạng thái triển khai" cuối SRS chưa có hàng `W21-3` (bảng ghi "Vai `be` ghi") | `be`/người · thấp |
| 5 | Nợ UI `WEB-001` (D-537): nút "Đối soát ngay", hộp "Sửa trạng thái", danh sách lọc `StatusSource` + đếm "tổng nào", màn lệch, màn ánh xạ mã, `Unmatched` | người/`WEB-001` · không mở WP |
| 6 | Hook "thiếu khối JSON" vẫn dương tính giả (`fe`, `ba` — khối có ở cuối): nợ N253 #6; sửa `.claude/**` ngoài vùng vai | người/`ops` |
| 7 | Kế thừa N255 #1–#7: 4 khe test BE (NC Q14, NC `shipmentId`, `NotEligible` muộn đường tay, TC-27/TC-20/TC-40 hai process), `flushall` Redis ở `MoiTruong`, `rev` review diff F3 BE, `kiem-tat-ca` bước 14 68/70, hàng đợi xem lại (~429) | như cũ |

**Chờ người:** không có câu mới.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG W21-3 → hàng kế W21-4 (qa · rev, F4 → F5).** `PH next` trả hàng kế của chuỗi `gd3-2`.

- `W21-4` = F4 QA: 4 khe BE (N255 mục 2) + test render FE/Playwright cho panel (nợ #1–#2 trên) + `negative-control.ps1` cho `lib/shipping-events.test.ts`; rồi F5 `rev` review diff WP-21 (BE + FE), `VERDICT: PASS`, P1 = 0. Gọi `qa`/`rev` lần lượt, không song song; `rev` dễ chạm trần lượt khi diff gộp — chia theo lát.
- Rồi `W21-5` (ops/`dong-wp`): `kiem-tat-ca -DayDu`, tài liệu triển khai SHP-002 có đường lùi, `07` §13, push `tich-hop/gd3-2`; đo `pnpm build` thật trên CI Linux.
- Baseline mang theo: build BE 0 error/8 warning · unit BE **5108** · integration `ShippingHub`+`PostgreSqlSchema` **360** · FE `pnpm test` **326** · hooks 49/49 · `kiem-tat-ca -BoQuaIntegration` bước 1–13 xanh (build FE EPERM theo D-361), bước 14 68/70. Số ca chỉ tăng.

```text
Trạng thái phiên: XONG W21-3 → hàng kế W21-4.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp21-webhook-van-don` · commit code của `N256` = `48a648a0` (**đã đẩy `origin`**); commit đóng phiên xem câu trả lời cuối.
- Hàng `code` **không** đẩy nhánh tích hợp (chỉ `dong-wp`). **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N256) | Ghi chú |
|---|---|---|
| `fe` | 1 | 24 tool_use; chỉ ghi `apps/admin-web/**` (0 chạm `test/`, `e2e/`, `packages/ui`); hook "thiếu khối JSON" dương tính giả (nợ #6) |
| `ba` | 1 | SRS v0.4.17, chỉ `docs/features/shipping/shp-002-…md`; hook JSON dương tính giả |
| ORCH | — | `PH`, baseline, chạy lại lint/typecheck/test/build/gen:api/kiem-tat-ca/link, commit điểm xanh ×1, push, handover |
| Khác (`be` `qa` `rev` `ops` `arch` `docrev` `decider` `a11y` `ux` `ds`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0. Hạn mức `/usage`: chưa đo.

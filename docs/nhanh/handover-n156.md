# Handover phiên N156 — `U47-3` (WP-47, chuỗi `ui-1`): U2 DỰNG 6 màn kho sang pattern + `next-intl`; code + FE gate xanh, `kiem-tat-ca` đỏ bước 14 do cờ bảo mật ADMIN có sẵn trên DB dev (không do U47-3)

- **Hàng:** `U47-3` (loai `ui`, bước **U2 dựng**, vai `fe`) · **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N156`.
- **Nguồn:** `docs/ui/07-shell-thi-diem.md` §1.2–§1.4 (BR-11/12/13/14/15/20/21), §3.9 hàng 1–6, §4.6, §5.2, §7.2 · `D-366`, `D-367` (N156) · `D-329`, `D-347`, `D-361`, `D-363`, `D-365` · `.claude/skills/ui-pipeline/SKILL.md` §2.
- **Tiền đề:** `U47-2` (`N155`) xong, tip `a95f18c`; phiên này chỉ U2 của WP-47 (6 màn kho), không làm lại shell.

## 1. Đã xong

### 1.1 Baseline mở phiên (N156, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git status --short` · `git branch --show-current` | — | sạch · `feat/ui-wp47-thi-diem`, tip `55a9af0` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **running/healthy** |
| `pnpm --filter @ecommerce/ui test` | 0 | **91 tệp / 803 ca** |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **6 tệp / 60 ca** |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-47` | 0 | **XANH** (`07`: "Không có tài liệu feature") |

### 1.2 Chuyển 6 màn kho (4 batch `fe`, mỗi batch commit tại điểm xanh)
| Batch | Màn / tệp | Commit |
|---|---|---|
| A | `inventory/bill` (list): `PageHeader`+`PageTabs`+`FilterBar` (savedFilters `nh:filters:v2:<business>:inventory-bill`)+`DataTable` (`nh:cols:v1:…`)+`BulkActionBar`+`ExportButton`+`Pagination`; `BillTable` thành wrapper mỏng; `SavedFilters` chỉ còn helper v1→v2; `data-testid="bill-list"` | `4da327c` |
| B | `inventory/bill/new`: `DetailLayout`+`FormField`+`MoneyInput`/`QuantityInput`+`EditableGrid`+`EmptyState`/`ErrorState`/`Alert`; `ProductPicker` ruột `Combobox` (A-12); `data-testid="bill-form"` | `ae4a392` |
| C | `inventory/bill/[id]`: `Breadcrumb`+`PageHeader`+`DetailLayout`+`DescriptionList`+`DataTable` (balances)+`BillActions`+`Badge`+`Alert`; `BalancesTable` → wrapper `DataTable` (giữ API, 13/12 cột + tooltip); `BillActions` giữ API/mã lỗi; `data-testid="bill-detail"` | `44716e9` |
| D | `product/inventory` (`PageHeader`+`FilterBar`+`BalancesTable`+`Pagination`, `stock-balances`) · `report/inventory` (`StatCard`×4+`DataTable`×2+`ExportButton`+`FilterBar`, `daCoDuLieu=false`⇒"—") · `bill/print` (giữ `div.nh-card`/`Table` tĩnh, `bill-print`, 0 px in) | `2f94b5e` |
| docs | `D-366` (giữ `FormField`, 0 gói mới) + `D-367` (ProductPicker→Combobox, QA sửa E2E ở U47-4) | `69fdc6b` |

- **i18n:** chuỗi mọi màn qua `next-intl`; namespace con dưới `common` (`inventoryBill`, `inventoryBillNew`, `inventoryBillDetail`, `stockBalances`, `billActions`); `vi` giữ nguyên văn (0 pixel); parity **vi 509 = en 509**.
- **BR-11 (scoped):** 5 tệp thân màn thí điểm `nh-table` = **0**; chỉ `inventory/bill/print/page.tsx` = **1** (bản in tĩnh). (Toàn repo còn `nh-table` ở màn **ngoài phạm vi** — `product/item`, `promotion`, `report/revenue`, `notification/*` — thuộc WP-48/49; lệnh kiểm BR-11 trong `07` đang quá rộng, `ux` vá cùng đợt doc-only.)
- **Đo được:** `data-testid` mới có đủ 5: `bill-list`, `bill-form`, `bill-detail`, `bill-print`, `stock-balances`; 0 đổi API/`schema.d.ts`; giữ URL/tham số/href; 0 sửa `e2e/**`/`test/**`; `packages/ui/**` 0 đổi.

### 1.3 Cổng FE đóng phiên (ORCH tự đo lại)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` (gốc, mọi gói) | 0 | 0 error / **10 warning** (có sẵn, không tăng) |
| `pnpm --filter @ecommerce/ui typecheck` | 0 | `tsc --noEmit` |
| `pnpm --filter @ecommerce/admin-web typecheck` | 0 | `tsc --noEmit` |
| `pnpm --filter @ecommerce/ui test` | 0 | **91 tệp / 803 ca** (không giảm) |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **6 tệp / 60 ca** (không giảm) |
| `pnpm --filter @ecommerce/admin-web run check:i18n` | 0 | **vi 509 = en 509** (6 namespace) |
| `node packages/ui/scripts/check-contrast.mjs` | 0 | tối **28/28** AA · sáng **14/14** AA (4 WARN: E2–E5 nợ thiết kế) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | `Storybook build completed successfully` |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 82/82 path, **0 drift** |
| `pnpm --filter @ecommerce/admin-web build` (`next build`) | 1 | compile + lint + page data + static gen **qua**; đỏ ở copy `.next/standalone` do **EPERM symlink** — `D-335` (Windows), **không do mã**; CI Linux fail-closed |

### 1.4 `pwsh -File tools/kiem-tat-ca.ps1` — **ĐỎ ở bước 14** (không do U47-3)
| Bước | Kết quả |
|---|---|
| 1 Dọn tiến trình | XONG |
| 2 Build + kiểm mốc | `dotnet build exit=0 · 0 lỗi` (187 s) · 134 tệp mốc đổi |
| 3 Unit test | **2691/2691** pass |
| 4 Integration test | **171/171** pass |
| 5 Tài liệu mermaid | XONG |
| 6 Cổng tài liệu WP-47 | **XANH (exit 0)** — "không có mã tài liệu" |
| 7 FE typecheck + unit | typecheck 0 lỗi · **60/60** |
| 8 FE lint | 0 error / 10 warning |
| 9 Tương phản | tối 28/28 · sáng 14/14 |
| 10 Storybook | XONG |
| 11 i18n | vi 509 = en 509 |
| 12 Ngân sách bundle | **BỎ QUA** (Windows `D-335` EPERM `.next/standalone`; CI Linux đo) |
| 13 gen:api | 0 drift |
| **14 Bất biến DB** | **24/25 ĐẠT · 1 HỎNG**: `[bảo mật] ADMIN.ShouldChangePasswordOnNextLogin :: admin\|false` ⇒ `kiem-db.ps1` exit ≠ 0 ⇒ script **throw**, **dừng ở bước 14**, bước 15 chưa chạy |

> **Nguyên nhân HỎNG:** cờ bảo mật của tài khoản `admin` trên **DB dev** đang `false` (một probe phiên trước tắt để đăng nhập rồi **quên bật lại** — đúng ghi chú của chính `kiem-db.ps1`). U47-3 là **FE-only, 0 `.cs`, 0 ghi DB** ⇒ **không gây ra**. Sửa bằng `UPDATE "AbpUsers" SET "ShouldChangePasswordOnNextLogin"=true WHERE lower("UserName")='admin'` trên DB dev rồi chạy lại — **bị chặn bởi classifier auto-mode** (sửa dữ liệu DB), nên phiên này **không** sửa (xem §5 Chờ người #1).

## 2. Chưa xong / cắt giữa

**Không có tệp dở.** U47-3 **đã xong phần dựng** (6 màn + i18n + testid + D-366/D-367), mọi cổng FE xanh; **chỉ còn đóng DoD U2** phụ thuộc bước 14/15 của `kiem-tat-ca` — đỏ vì dữ liệu DB dev (mục §1.4), không phải mã. Hàng `U47-3` giữ 🔁 (`dodang`) tới khi bật lại cờ rồi chạy lại cổng.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 đổi schema DB. Không cần `pg_dump` (`K-01`). (Sao lưu 1 dòng `admin` phục vụ đối chiếu: `artifacts/pg-dump/N156-admin-flag-before.txt`; **không** sửa DB.)

## 4. Quyết định mới

- **`D-366`** (TẠM CHỐT DEC, M2): `inventory/bill/new` giữ `FormField` thay `Form`+`FormItem` của `07 §3.9`; app **0 gói mới** (không thêm `react-hook-form`); `ux` sửa §3.9 hàng 2 cùng đợt doc-only trước `U47-4`.
- **`D-367`** (TẠM CHỐT DEC, M2): theo A-12 (`ProductPicker` ruột `Combobox`); `qa` cập nhật đúng 2 dòng selector `03-nhap-kho.spec.ts:38-39` ở `U47-4`; `ux` thêm ngoại lệ hẹp BR-12 + ghi chú §4.6; `e2e/support` bất biến, 8 luồng vẫn xanh.
- Cả hai chờ người duyệt lại trước release (`docs/agents/hang-doi-xem-lai.md`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | **`ADMIN.ShouldChangePasswordOnNextLogin=false` trên DB dev** ⇒ `kiem-tat-ca` dừng bước 14 | người / ops | Bật lại `true` rồi chạy lại cổng; **agent bị chặn** sửa DB |
| 2 | `ux` vá tài liệu `07`: §3.9 hàng 2 (`D-366`), BR-12 + §4.6 (`D-367`), + 2 P2 doc-only (lệnh BR-11 quá rộng; BR-12 `BASE`) | `ux` | Trước `U47-4`, cùng nhánh |
| 3 | `qa` cập nhật E2E ở `U47-4`: `03-nhap-kho.spec.ts:38-39` (`D-367`) + mask `main .nh-card`→`.ui-card` của `02-dong.spec.ts` ca `#10` (visual re-baseline §7.2) | `qa` | 8 luồng vẫn xanh; không bỏ selector §4.6 |
| 4 | `D-366`/`D-367` còn TẠM CHỐT | người | duyệt lô trước release |
| 5 | `next build` EPERM `.next/standalone` (`D-335`) | người/CI | CI Linux fail-closed; không nới cấu hình |
| 6 | a11y: `ProductPicker`/`Combobox` cần axe + bàn phím ở `U47-4` (A-12) | `a11y` | — |

**Chờ người** (gom một lần; kế thừa N150–N155 + 1 câu mới):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Bật lại `ADMIN.ShouldChangePasswordOnNextLogin=true` trên DB dev** rồi chạy lại `kiem-tat-ca` để đóng `U47-3`? | **Có** (khôi phục bất biến bảo mật; agent bị chặn sửa DB nên cần người/ops) | Code + mọi cổng FE đã xanh; chỉ còn bước 14/15 | Dán lệnh `UPDATE … SET …=true` + `pwsh -File tools/kiem-tat-ca.ps1`; hoặc cho phép ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | Duyệt `D-365` + `D-366` + `D-367` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 4 | `pnpm build` EPERM Windows (`D-335`) — chấp nhận chờ CI Linux? | **Chấp nhận** | Không lách cấu hình | Dán ở phiên kế |
| 5 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `U47-3` (WP-47) → mở lại `U47-3` (WP-47).**

- Người/ops bật lại `ADMIN.ShouldChangePasswordOnNextLogin=true` trên DB dev ⇒ chạy lại `pwsh -File tools/kiem-tat-ca.ps1`; xanh bước 14+15 ⇒ `PH done -Id U47-3`.
- Nếu chưa bật được: `PH dodang` tiếp; phần còn lại (bước 14/15) không phải mã U47-3.
- Sau khi `U47-3` đóng ⇒ `U47-4` (qa · a11y · rev · ux): gồm sửa E2E `D-367`, mask visual, `ux` vá `07`, đánh giá thí điểm §8.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp47-thi-diem` — tip `2f94b5e` (sau commit handover sẽ tăng). Commit phiên: `4da327c` (A) · `ae4a392` (B) · `44716e9` (C) · `69fdc6b` (D-366/D-367) · `2f94b5e` (D).
- **Đã push** `origin/feat/ui-wp47-thi-diem`. **Không** FF `tich-hop/ui` (chỉ `U47-5` khi G6 xanh); **không** mở PR; **không** merge `main`.
- Diff phiên (mã): 12 tệp màn/component + `messages/{vi,en}.json` (+2 tệp wrapper mới `StockBalancesView.tsx`, `InventoryReportView.tsx`); `packages/ui` 0 đổi.

---

**Hàng rào agent** (phiên `N156`): `fe` 5 lượt (A 2 lượt 86 tool; B 71 tool; C 2 lượt 76 tool; D 2 lượt 86 tool — dừng ở trần 60 turn, tiếp bằng `SendMessage`) · `decider` 1 lượt (31 tool). Cảnh báo hook "thiếu khối JSON cuối" cho `fe` ×3 và `decider` ×1 là **dương tính giả** (JSON nằm trong handback). Cảnh báo ngoài vùng ghi: **0**.

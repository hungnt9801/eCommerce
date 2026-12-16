# Handover N227 — WP-31 / hàng `W31-3` (chuỗi `gd3-2`) — F3 FE màn Web Admin "Điểm thưởng" (`LOY-001`) — XONG

> Phiên `N227` · chuỗi `gd3-2` · WP-31 · hàng `W31-3` (`loai=code`, `F3 FE`; vai ORCH · fe · decider) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12/12/2026.
> Hàng `W31-3` **xong**: bề mặt 2 SRS §10 (tra cứu · đối soát · điều chỉnh · chờ duyệt) chỉ dùng 8 route `/api/v1/loyalty/*`. `kiem-tat-ca.ps1` exit 0 trên worktree sạch. Kế: `W31-4` (QA + REV) — **nhưng `ba` phải đồng bộ SRS as-built trước (§5 #1)**.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** · unit **3538** · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS | — |
| Lượt 1 (`fe`) | `lib/loyalty.ts` (kiểu DTO từ `schema.d.ts`, hàm thuần, `khoaLoi`: `Customers:0018` coi như `Loyalty:0001` theo `D-501`) · `lib/loyalty-server.ts` (3 route đọc qua `apiGet`) · route `app/[business]/loyalty` + `loading.tsx` · `components/loyalty/*` · mục menu "Điểm thưởng" (`Loyalty.View`) · tab **Tra cứu** (thẻ tài khoản, bảng lịch sử phân trang, trạng thái rỗng `0004` không phải lỗi, không hiện `debt`/chữ "khả dụng") + tab **Đối soát** (chỉ đọc). Vitest 225 → 247 (+22 ca), i18n 1921 = 1921 | `2f713e4a` |
| `D-502` (`decider`) | 5 câu mở của `fe`: **không dựng** tab "Lô sắp hết hạn"/"Lô tiêu mồ côi" (không có route v1), **bỏ** nút "tạo ticket", giữ ô GUID, ma trận quyền tab Chờ duyệt (4 ca), `truncated` ⇒ cấm trạng thái "khớp". `check-agent-artifact.ps1 -Kind decision -Id D-502` exit 0 | `58984491` |
| Lượt 2 (`fe`) | tab **Điều chỉnh** (`POST adjust`: `reason` + `ticketId` bắt buộc, single-flight + nút disabled) · tab **Chờ duyệt** (`GET adjustments` lọc mặc định `PendingApproval`, Duyệt/Từ chối qua hộp xác nhận, `reason` từ chối bắt buộc) · đối soát `trangThaiDoiSoat` (`lech`/`khongKetLuan`/`khop`, bắt cả ca các dòng bù trừ về 0) · liên kết "Xem điểm" ở `customer/[id]` (cần `Loyalty.View`). `lib/loyalty-client.ts` mới. Vitest 247 → **271** (+24), i18n 1978 = 1978 | `58984491` |

**Số đo cuối (ORCH tự chạy lại, không tin số vai báo):**
- Trong `apps/admin-web`: `pnpm lint` exit 0 (0 error / 1 warning có sẵn ở `e2e/tests/08-xuat-csv.spec.ts`) · `pnpm typecheck` exit 0 · `pnpm test` **271/271** (17 tệp) · `check:i18n` vi **1978** = en **1978**.
- `pnpm gen:api` (chạy ở **gốc repo**; `pnpm gen:api` trong `apps/admin-web` không có script) exit 0 — 98/98 path, `git status packages/api-client` rỗng ⇒ **`schema.d.ts` không đổi**.
- `dotnet test test/eCommerce.Tests` **3538/3538** (không đổi — phiên này 0 tệp C#).
- **`pwsh -File tools/kiem-tat-ca.ps1` exit 0 — 15/15 bước**, trên **worktree sạch** tại `58984491` (công thức memory `ui-chain-clean-worktree-gate`): build 0 error · unit 3538 · **integration 477/477** (14 phút 42 giây; baseline `N226` 477) · FE typecheck + Vitest 37,3 s · lint · tương phản token · Storybook build · i18n 1978 · `gen:api` không đổi. Bundle bỏ qua trên Windows (`D-335`).
- `pnpm build` trong `apps/admin-web`: **exit 1 do `EPERM: symlink` ở bước "Collecting build traces" (`output: "standalone"`, Windows)** — nợ môi trường đã biết (`handover-n100`); compile, type-check, static pages 4/4 qua; `.next/app-path-routes-manifest.json` có `/[business]/loyalty`. Cần exit 0 thật trên Linux/CI (nợ G6).
- **Negative control chính thức (`negative-control.ps1`, sau commit, `vitest run lib/loyalty.test.ts`)** — 5 đột biến **đỏ → khôi phục xanh**:
  `N227-NC-A` `loyalty.ts:184` bỏ nhánh `truncated` (⇒ luôn "khớp") · `NC-B` `:309` `kiemLyDoTuChoi` không trim/rỗng · `NC-C` `:326` tắt single-flight (`chongBamLap`) · `NC-D` `:264` người chỉ có `Approve` được xem danh sách · `NC-E` `:296` bỏ kiểm GUID. Log: `artifacts/negative-control/20261212-183715-xanh.log` … `20261212-183958-xanh.log`.

Diff phiên (FE): tracked **+601/−151** + tệp mới ≈ 793 dòng (`LoyaltyAdjustForm`, `LoyaltyPendingTable`, `LoyaltyTabs`, `loyalty-client`) + lượt 1 — **vượt ~600 dòng**: phần lớn là `messages/vi.json` + `en.json` (+153 mỗi tệp, chèn văn bản) và `lib/loyalty.test.ts`; cắt thành 2 commit ở điểm xanh. **0 tệp C#, 0 migration.**

## 2. Chưa xong / cắt giữa

Không có việc dở của `W31-3`. Còn ngoài hàng này (có chủ, §5): đồng bộ SRS/arch as-built (`ba`/`arch`), E2E Playwright cho màn mới (`qa` ở `W31-4`), bộ chọn khách (combobox) — nợ `fe`.

## 3. Migration đã áp

Không có. DB dev giữ `20261212003706_Added_Loyalty_Points`. Không `migrations add`, không `pg_dump` mới (0 tệp BE).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-502` | `TẠM CHỐT (DEC)` | FE `LOY-001`: không dựng 2 tab không có route v1; bỏ nút "tạo ticket"; giữ ô GUID (+ liên kết "Xem điểm", combobox là nợ `fe`); tab Chờ duyệt: không quyền ⇒ ẩn · `Adjust` ⇒ danh sách · + `Approve` ⇒ nút Duyệt/Từ chối · chỉ `Approve` ⇒ thông báo thiếu quyền đọc, 0 lời gọi GET; `reason` từ chối bắt buộc chỉ trong body; `truncated` ⇒ cấm trạng thái "khớp". `reviewBefore` = `W31-4` (ba đồng bộ SRS as-built + rev) · `G2-n` |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **`ba`/`arch` đồng bộ as-built — chặn mở `W31-4`** (gộp `N226` §5 #2 (a)–(i) với `D-502`): SRS §10 hạ hai dòng "Lô sắp hết hạn" + "Lô tiêu mồ côi" và bỏ "+ nút tạo ticket" thành "chưa có ở v1 (`D-502`)"; arch §7 dòng `W31-3` (:327) bỏ chữ "lô sắp hết hạn"; ghi chú SRS §6.1/§9: v1 `GET adjustments` cần `Loyalty.Adjust` (người chỉ có `Approve` không đọc được danh sách — **cố ý**, mở rộng quyền là việc người); mục "Trạng thái triển khai" thêm hàng FE `W31-3`. Sau đó `check-feature-doc.ps1 -WP14` exit 0 + DOCREV kiểm nhanh.
2. **`schema.d.ts` không khai header `Idempotency-Key` cho `POST adjust/approve/reject`** ⇒ FE không gửi; chống trùng ở client là single-flight + disabled, ở server theo `ticketId`. `rev` xem lại cặp này (cùng họ `N226` §5 #6).
3. **Test FE không có jsdom/RTL:** hành vi bấm đúp/`reason` rỗng kiểm ở tầng hàm gửi (`guiDieuChinhCoKiem`, `guiTuChoiCoKiem`, `chongBamLap`) với `fetch` giả; không mô phỏng click DOM. E2E màn mới (Playwright, `e2e/**` cấm `fe` ghi) là việc `qa` ở `W31-4`; `rev` kiểm thủ công đường 403 UI.
4. **`pnpm build` Windows EPERM** (§1) — chỉ lấy được exit 0 trên Linux/CI (cùng nợ `dong-wp` G6 / memory `dong-wp-g6-chi-linux`).
5. **`reconciliation` toàn tenant có `truncated`** (trần BE 500 khách): UI chỉ cảnh báo + cấm "khớp"; chưa phân trang (đổi hợp đồng v1 = việc BE sau).
6. Khoá i18n `common.loyalty.comingSoon` (lượt 1) không còn dùng — dọn ở lượt FE kế (sửa cả hai tệp messages).
7. **🚨 Còn nguyên từ `N226` §5 #1:** gateway kho POS/trả hàng mở route không `[Authorize]` — pre-existing, ngoài WP-31, **chặn release**, cần người giao hàng sửa.
8. **Còn nguyên:** `N226` §5 #3–#9 (trần % redeem chặn release; OBS của `qa`; job tắt mặc định; idempotency `redeem`/`adjust`; `B2`/`Y1` chỉ lộ trên checkout chính; `D:\scratch-n225` + tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked — người xoá).
9. Hàng rào agent: cảnh báo "thiếu khối JSON cuối" cho `fe` (`canh-bao.jsonl`, 11:35Z) là **dương tính giả** — báo cáo lượt 1 có khối JSON (cùng mẫu `N221`–`N226`).

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Gateway kho POS/trả hàng không `[Authorize]` (`N226` §5 #1) — giao hàng sửa cho chủ Inventory/POS? | **Giao** một hàng nhỏ trước release; chặn release | không đụng Inventory | dán sau `/chay-phien-code chuoi=gd3-2` ở phiên kế |
| 2 | Xoá `D:\scratch-n225` và `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 3 | Người chỉ có `Loyalty.Adjust.Approve` (không `Adjust`) hiện không đọc được danh sách chờ duyệt (`D-502` Q4) — mở `GET adjustments` cho cả `Approve`? | **Giữ nguyên** (mở rộng quyền server là việc người; admin tenant mặc định có cả hai) | FE hiện thông báo thiếu quyền đọc | `decider` nếu vai nghiệp vụ đòi |
| 4 | Câu cũ `N220`/`N224`/`N225` (PR nháp `tich-hop/gd3-2` → `main`; `.claude/scopes.json` cho `be` ghi `test/**`?) | như `N224` | — | như `N224` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W31-3` → mở `W31-4` (F4 QA → F5 REV) — SAU khi `ba`/`arch` đồng bộ as-built (§5 #1) + DOCREV kiểm nhanh.**

- `PH next` trả `W31-4`; `PH start -Id W31-4`. Đầu phiên: baseline (build 0 error / 8 warning, unit **3538**, `hooks` 49/49, vitest **271**, i18n 1978).
- Trước `qa`: gọi `ba` (SRS §10/§6.1/§9/Trạng thái triển khai) + `arch` (§7 :327) theo §5 #1, rồi `docrev`; `qa` phủ 24 BR + E2E màn `/loyalty` (4 tab, ma trận quyền); `rev` kiểm cả diff FE (2 commit, ~1 400 dòng cả messages).
- Không `migrations add`; không đổi `schema.d.ts`.

```text
Trạng thái phiên: XONG W31-3 → mở W31-4 (F4 QA → F5 REV, sau đồng bộ SRS as-built).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `2f713e4a` (lượt 1) · `58984491` (lượt 2 + `D-502`) đã push; commit đóng phiên (handover + bảng + `07`) — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-3` **không** phải hàng `dong-wp` ⇒ không đẩy. **Không** mở PR, **không** merge `main`.
- Worktree gate `eCommerce-n227` + nhánh `gate/wp31-n227` **đã dọn**; `tools/node_modules` còn nguyên.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `fe` | 1 lượt + 1 `SendMessage` (lượt 2) | 0 ghi ngoài vùng (ORCH đối `git status` với `scopes.json` sau mỗi lượt); `fe` lỡ `git checkout` trên messages — hook chặn, đã khôi phục bằng `git show HEAD:` |
| `decider` | 1 | `D-502` (5 câu, TẠM CHỐT) |
| ORCH | — | `PH`, baseline, tự đo lại lint/typecheck/test/i18n/`gen:api` sau mỗi lượt, 5 negative control chính thức, cổng nhẹ trên worktree sạch, commit/push, handover |

Số lần chặn dừng: 0 (cảnh báo "thiếu JSON": dương tính giả). Ngoài vùng lọt: 0. Hạn mức `/usage`: chưa đo.

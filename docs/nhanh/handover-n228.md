# Handover N228 — WP-31 / hàng `W31-4` (chuỗi `gd3-2`) — F4 QA xong, F5 REV `CHANGES` — DỞ DANG (vòng sửa `D-503`)

> Phiên `N228` · chuỗi `gd3-2` · WP-31 · hàng `W31-4` (`loai=code`, `F4–F5`; vai ORCH · ba · arch · docrev · qa · rev · decider) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12/12/2026.
> `F4` xong (G4 xanh). `F5`: `rev` 2 lượt ⇒ **`VERDICT: CHANGES`, P1 = 0, P2 = 3, P3 = 4** ⇒ G5 **chưa** đạt. `decider` chốt hướng sửa (`D-503`). Vòng sửa (`be` có migration) chưa làm — cắt ở điểm xanh vì context lớn và phải `pg_dump`/migrate.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0, **0 error / 8 warning** · `dotnet test test/eCommerce.Tests` **3538/3538** · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS | — |
| Đồng bộ as-built (`ba` 2 vòng + `arch`) | SRS `loy-001-diem-thuong.md` (v0.11: §0.2, §1, §3, §5.3, §6.1/§6.2, §7.0/§7.1/§7.3, §9, §10, §11, §12, §13, Trạng thái triển khai) + `LOY-001-arch.md` (§7 `W31-3`, §8.2 #7). Theo code: khoá `void`/`reverse` là `loyalty:void:{t}:{c}:{id}`; `void` **không** qua `IIdempotencyGuard` (lần 2 ⇒ `0010`) | `9706e3d0` |
| `docrev` vòng 8 | `DOC-OK` · 0 P1 · 1 P2 (đã sửa: §7.0 còn "kế hoạch GĐ4") · P3 #2/#4/#5/#6/#8 đã sửa. ORCH chạy lại: `check-feature-doc.ps1 -WP14` exit 0 (16/16 mục, 24/24 BR có test) · `check-agent-artifact -Kind docreview` exit 0 · `kiem-link` PASS · `check:mermaid` 215 khối 0 lỗi | `9706e3d0` |
| F4 `qa` | E2E Playwright `apps/admin-web/e2e/tests/10-diem-thuong.spec.ts` + `e2e/support/diem-thuong.ts`: **13 ca exit 0** (quyền THẬT qua `AbpPermissionGrants`, DB riêng `ecommerce_e2e_loy`); testplan §17 (phủ BR phía FE, 5 BR có bề mặt FE); NC-75/76/77 đỏ→xanh (SHA256 trước = sau); 6 probe HTTP thật (200/200/200/403/403/401) | `ebc2f299` |
| G4 (ORCH tự chạy lại) | `check-agent-artifact -Kind testplan … -Srs …` exit 0 (BR SRS = 24, chưa có = 0) · `pnpm lint` exit 0 (0 error) · `pnpm typecheck` exit 0 · `pnpm test` **271/271** (không đổi) · 0 tệp mã sản phẩm đổi | `ebc2f299` |
| F5 `rev` (2 lượt) | `docs/reviews/LOY-001-review.md`: **CHANGES**, P1 = 0 — xem §2. `check-agent-artifact -Kind review` exit 0 (DAT) | commit đóng phiên |
| `decider` | `D-503` (Q1–Q4) — §4 | commit đóng phiên |

## 2. Chưa xong / cắt giữa — VÒNG SỬA REV (làm theo `D-503`, thứ tự này)

Không có tệp dở trên cây (mọi thứ đã commit). Việc còn lại của `W31-4`:

1. **`ba`** (sửa tài liệu trước, cùng nhánh): SRS `loy-001-diem-thuong.md` §6.2 (`0010` thêm ca redeem trùng `orderId`; `0004` trên route đọc/điều chỉnh = khách không tồn tại/sai tenant, khách có thật chưa có tài khoản ⇒ `balance` 200 `hasAccount=false`), §7.3 (unique ticket không hạn), §12 (2 dòng), §5/§11 (index + migration), §10 (trạng thái "không tìm thấy khách"), §14 (TC cho Q1/Q2/Q3). Rồi `docrev` kiểm nhanh.
2. **`be`** (sau `pg_dump`):
   - **P2 #1** `src/eCommerce.HttpApi/Controllers/LoyaltyController.cs:83-86` `AdjustAsync`: `[UnitOfWork(isTransactional: false)]` (+ rà 7 action còn lại có app service `isTransactional:false`); sửa chú thích `LoyaltyAppService.cs:331`; test kiến trúc trong `test/eCommerce.Tests/Loyalty/LoyaltyAppServiceKienTrucTests.cs`.
   - **P2 #2** unique `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` `NULLS NOT DISTINCT` bằng **migration MỚI do EF sinh** (không sửa `20261212003706_Added_Loyalty_Points`); `psql` SELECT đếm nhóm trùng (kỳ vọng 0) + `pg_dump` trước khi áp DB dev; `LoyaltyAdjustmentWriter.cs:130-136` bắt `23505` theo tên index ⇒ cùng nội dung trả yêu cầu cũ, khác ⇒ `Messaging:0001`; `PostgreSqlSchemaTests` 126 → 127; thêm tên index vào `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt`.
   - **P2 #3** `LoyaltyRedemptionWriter.cs` `RedeemTrongGiaoDichAsync`: sau khi giành khoá `Redeem` kiểm `OrderId` đã có lô tiêu (mọi trạng thái) ⇒ ném `eCommerce:Loyalty:0010`; thêm `catch` `23505` theo tên `UX_LoyRedemptions_TenantId_OrderId` đặt trước `LaXungDotDuLieu`; không redeem lại đơn đã void; sửa dòng tương ứng ở `RangBuocChuaAnhXa.txt`.
3. **`fe`** (P3 #7): `apps/admin-web/lib/loyalty.ts:207-218` tách `0004` khỏi trạng thái rỗng thành "không tìm thấy khách" (tông cảnh báo, không nút Thử lại) · `components/loyalty/LoyaltyAccountCard.tsx:87` · `messages/vi.json:391` + `en.json:391` (`L0004`) · `lib/loyalty.test.ts:142`. `schema.d.ts` không đổi; i18n vi = en.
4. **`qa`**: ca hồi quy — PG integration redeem trùng `orderId` (`Applied` ⇒ 409 `0010`; `Voided` ⇒ 409 `0010`; `orderId` mới ⇒ 200); unit nhận diện `23505` theo tên index; **2 `POST /api/v1/loyalty/adjust` song song cùng ticket** ⇒ 1 yêu cầu, ≤ 1 bút toán, 0 lần 500; guard hết hạn + gửi lại cùng ticket; sửa `TC-FE-02` + thêm ca khách thật chưa có tài khoản (`hasAccount=false`) ở E2E; NC: gỡ thuộc tính UoW / gỡ kiểm trước + `catch` / gỡ unique ⇒ đỏ→xanh (`negative-control.ps1` từ Git Bash: coi chừng đỏ giả — mở log).
5. **`rev` vòng 2** chỉ kiểm diff sửa + ca hồi quy ⇒ cần `VERDICT: PASS`, P1 = 0 (G5). Dặn `rev` ghi báo cáo sớm (memory: chạm trần lượt).
6. Rồi `PH done -Id W31-4`; `W31-5` (`dong-wp`/OPS, G6) là hàng kế.

## 3. Migration đã áp

Không có trong phiên này. DB dev giữ `20261212003706_Added_Loyalty_Points`. DB riêng `ecommerce_e2e_loy` (container `ecommerce-postgres` cổng 5433) do `qa` tạo cho E2E — có dữ liệu điểm E2E (sổ cái append-only bằng trigger PG, không dọn bằng SQL được) ⇒ **dùng một lần**, người `DROP DATABASE ecommerce_e2e_loy` khi không cần. Không `pg_dump` mới (0 migration áp).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-503` | `TẠM CHỐT (DEC)` · `reviewBefore` = release (sau `rev` vòng 2 `W31-4`) | Q1: `orderId` đã có lô tiêu (mọi trạng thái) ⇒ `Loyalty:0010` 409, không redeem lại đơn đã void, giữ `UX_LoyRedemptions_TenantId_OrderId`, 0 migration, 0 mã lỗi mới (theo `D-164` (2)). Q2: thêm unique ticket `NULLS NOT DISTINCT` bằng migration MỚI trong WP-31 (không sửa migration đã đẩy origin/áp DB dev); fail-closed khi có trùng. Q3: `[UnitOfWork(isTransactional:false)]` trên action controller + test kiến trúc + ca song song route v1; guard tự mở UoW **không** làm ở WP-31. Q4: BE giữ nguyên; FE `0004` = "không tìm thấy khách" (cảnh báo), `hasAccount=false` = rỗng bình thường. `check-agent-artifact -Kind decision -Id D-503` exit 0 |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **G5 chưa đạt** — vòng sửa §2 là việc chặn merge `W31-4`/`W31-5`. P3 còn mở (không chặn): #4 log ghi nguyên văn `lyDo` (có thể PII; `LoyaltyRedemptionWriter.cs:334-336`, `LoyaltyAdjustmentWriter.cs:316-318`); #5 A2/A3 dùng `DateTime.UtcNow` thay `IClock` (`LoyaltyEarnGateway.cs:266,480`); #6 N+1 đối soát toàn tenant (`LoyaltyAppService.cs:273-275`).
2. **Hoãn có lý do — `TC-16`/`TC-20`** (2 process + Redis chung cho khoá `SkipIfBusy`): chưa làm (hạ tầng `Wp53MoiTruongTienTrinh.cs` chưa khảo sát); không thay bằng khoá in-process. Chuyển `W31-5`/`ops` hoặc vòng sửa nếu còn hạn mức.
3. **OBS của `qa`:** `OBS-4-1` chạy E2E trên DB dev mặc định đỏ vì thiếu migration Loyalty + thiếu rule seed ⇒ `ops` thêm bước migrate + seed rule vào `tools/e2e.ps1`/`global-setup.ts`; `OBS-4-3` E2E không quan sát được lời gọi RSC `GET adjustments` của người chỉ-Approve (khoá bằng Vitest); `OBS-4-4` sổ cái append-only cản dọn dữ liệu E2E; Setting "người duyệt ≠ người tạo" đang tắt (đúng SRS) nên không có ca "tự duyệt = 403".
4. **Còn nguyên từ `N227`:** `pnpm build` Windows `EPERM symlink` (chỉ lấy exit 0 thật trên Linux/CI — `dong-wp` G6, memory `dong-wp-g6-chi-linux`); khoá i18n `common.loyalty.comingSoon` không dùng (dọn ở lượt `fe` kế); `schema.d.ts` không khai `Idempotency-Key` cho `POST adjust/approve/reject` (`rev` xác nhận **không chặn**: adjust chống trùng bằng `ticketId`, approve/reject bằng máy trạng thái).
5. **Comment lỗi thời trong code** (giao `be` ở vòng sửa): `LoyaltyDtos.cs:150` còn "nút tạo ticket" (trái `D-502`); `LoyaltyRedemptionWriter.cs:250` còn route `redemptions/{id}/void`; i18n FE `L0003` còn "vượt mức tối đa của đơn" trong khi trần % chưa áp (`D-500`). Header `LOY-001-arch.md` (dòng 4/144/262/375) còn dẫn SRS `v0.10` (SRS nay `v0.11`) — `arch` đồng bộ.
6. **🚨 Còn nguyên:** gateway kho POS/trả hàng mở route không `[Authorize]` (`N226` §5 #1, ngoài WP-31, **chặn release**); trần % redeem chưa áp (`D-500`, **chặn release**); `N226` §5 #3–#9.
7. Hàng rào agent: cảnh báo "thiếu khối JSON cuối" cho `fe`(11:35Z lượt trước), `ba`, `arch`, `rev`, `decider` là **dương tính giả** (mọi báo cáo đều có khối JSON — cùng mẫu `N221`–`N227`).

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Gateway kho POS/trả hàng không `[Authorize]` (`N226` §5 #1) — giao hàng sửa cho chủ Inventory/POS? | **Giao** một hàng nhỏ trước release; chặn release | không đụng Inventory | dán sau `/chay-phien-code chuoi=gd3-2` ở phiên kế |
| 2 | Xoá `D:\scratch-n225`, `docs/ops/UI-52-deploy.md.n218-khong-dung`, DB `ecommerce_e2e_loy` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 3 | Người chỉ có `Loyalty.Adjust.Approve` không đọc được danh sách chờ duyệt (`D-502` Q4) — mở rộng quyền? | **Giữ nguyên** (rev xác nhận cố ý) | FE hiện thông báo thiếu quyền đọc | `decider` nếu vai nghiệp vụ đòi |
| 4 | Câu cũ `N220`/`N224`/`N225` (PR nháp `tich-hop/gd3-2` → `main`; `.claude/scopes.json` cho `be` ghi `test/**`?) | như `N224` | — | như `N224` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W31-4` → mở lại `W31-4` (vòng sửa REV theo `D-503`, rồi `rev` vòng 2).**

- `PH next` trả `W31-4` (🟨); `PH start -Id W31-4`. Baseline: build 0 error / 8 warning, unit **3538**, `hooks` 49/49, vitest **271**, i18n 1978.
- Thứ tự §2: `ba` → `docrev` nhanh → `be` (**`pg_dump` trước migrate**, migration do EF sinh, một chủ) → `fe` → `qa` → `rev` vòng 2. Mỗi vai gọi **tuần tự** (memory `vai-ghi-tep-goi-tuan-tu`), `rev` ghi báo cáo sớm (memory `rev-cham-tran-luot-diff-lon`).
- Không đổi `schema.d.ts` (`pnpm gen:api` ở gốc repo, `git status packages/api-client` rỗng); không sửa migration `20261212003706_Added_Loyalty_Points`.

```text
Trạng thái phiên: DỞ DANG W31-4 → mở lại W31-4 (vòng sửa REV theo D-503: ba → be (migration + pg_dump) → fe → qa → rev vòng 2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `9706e3d0` (đồng bộ SRS/arch + DOCREV) · `ebc2f299` (F4 QA) đã push; commit đóng phiên (review + `D-503` + handover + bảng + `07`) — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-4` không phải hàng `dong-wp` ⇒ không đẩy. **Không** mở PR, **không** merge `main`.
- Tiến trình `pnpm dev`/`next start` do `qa` mở đã dừng (đã kiểm: không còn).

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `ba` | 1 + 1 `SendMessage` (vòng 2) | Bị hook chặn ghi `LOY-001-arch.md` (đúng `scopes.json`) ⇒ giao `arch` áp 2 hunk; 0 ghi ngoài vùng |
| `arch` | 1 | 2 hunk, 0 ngoài vùng |
| `docrev` | 1 | vòng 8 `DOC-OK` |
| `qa` | 1 | Hệ thống từ chối tạo `tools/probe-loy-e2e.ps1` (2 lần) — không ảnh hưởng; script NC tự chèn dòng vào bảng NC đầu testplan, `qa` đã xoá và ghi lại ở §17.4 |
| `rev` | 1 + 1 `SendMessage` | 2 lượt; ghi báo cáo bằng `Write` (không có `Edit`) |
| `decider` | 1 | `D-503` (4 câu, TẠM CHỐT) |
| ORCH | — | `PH`, baseline, tự chạy lại kiểm tài liệu + lint/typecheck/vitest + `check-agent-artifact`, commit/push, đối `git status` với `scopes.json` sau mỗi vai |

Số lần chặn dừng: 0 (cảnh báo "thiếu JSON": dương tính giả). Ngoài vùng lọt: 0. Hạn mức `/usage`: chưa đo.

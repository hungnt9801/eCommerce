# Handover N229 — WP-31 / hàng `W31-4` (chuỗi `gd3-2`) — vòng sửa REV xong, `rev` vòng 2 `PASS` — XONG `W31-4`

> Phiên `N229` · chuỗi `gd3-2` · WP-31 · hàng `W31-4` (`loai=code`, `F4–F5`; vai ORCH · ba · arch · docrev · decider · be · fe · qa · rev) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12–13/12/2026.
> Mở lại hàng dở của `N228`: làm hết vòng sửa theo `D-503` + `D-504`. **G4 xanh, G5 đạt (`VERDICT: PASS`, P1 = 0, P2 = 0, P3 = 4).**

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `dotnet build eCommerce.slnx --no-incremental` exit 0, **0 error / 8 warning** · `dotnet test test/eCommerce.Tests` **3538/3538** · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS | — |
| `ba` + `arch` (tài liệu trước code) | SRS `loy-001-diem-thuong.md` **v0.12** (§5.2, §6.1, §6.2, §7.3, §10, §11, §12, §14: +TC-54…TC-59 ⇒ 59 TC, §15.4) + `LOY-001-arch.md` (§1.2, §3.4, §3.6, **§3.8 mới**, §4/§4.1: migration thứ hai + sinh lại `schema.sql`, §8/§9) | `d452a05d` |
| `decider` | `D-504` (đóng `LOY-001-AQ9`): hằng `LoyaltyConsts.MaXungDotPayloadMessaging` + 3 ca khoá giá trị; `check-agent-artifact -Kind decision -Id D-504` exit 0 | `d452a05d` |
| `docrev` | vòng 9 `DOC-CHANGES` (P1 0 · P2 3 · P3 8) ⇒ `ba`/`arch` sửa ⇒ vòng 10 **`DOC-OK`** (P1 0 · P2 0 · P3 1). ORCH chạy lại: `check-agent-artifact -Kind docreview` exit 0 · `check-feature-doc.ps1 -Path … -WP14` exit 0 (24/24 BR có test) · `kiem-link` PASS | `d452a05d` |
| `be` (sau `pg_dump`) | P2#1 `[UnitOfWork(isTransactional:false)]` trên `LoyaltyController.AdjustAsync` · P2#3 `redeem` trùng `orderId` (mọi trạng thái) ⇒ `Loyalty:0010` + bắt `23505` theo tên index (`LoyaltyViPhamRangBuoc.LaTrungTheoTen`, reflection, 0 Npgsql) · P2#2 unique `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` NND bằng **migration MỚI** `20261212163116_Added_LoyAdjustmentRequests_Ticket_Unique` (Up chỉ `CreateIndex`, Down chỉ `DropIndex`; migration cũ không đổi) · khác nội dung ⇒ `eCommerce:Messaging:0001` (D-504). ORCH chạy lại: `dotnet build eCommerce.slnx --no-incremental` exit 0, **0 error / 8 warning** (= baseline), unit 3538 | `2aac521c` |
| `fe` (P3 #7) | `0004` = "không tìm thấy khách" (`Alert` cảnh báo, testid `loyalty-customer-not-found`, không nút Thử lại); `hasAccount=false` = rỗng. ORCH chạy lại: `pnpm lint` exit 0 (0 error) · `pnpm typecheck` exit 0 · `pnpm test` **272/272** (+1) · `check:i18n` vi = en = **1977** (bỏ `comingSoon`) · `gen:api` không đổi `schema.d.ts` | `85f702c0` |
| `qa` (G4) | unit **3557** (+19) · integration **486/486** (477 + 9; ORCH chạy lại riêng nhóm Loyalty/Schema: **89/89**) · Playwright `10-diem-thuong.spec.ts` **14/14** (13 + TC-59c) · NC-78…82 đỏ→xanh (SHA256 trước = sau) · testplan §18 · `check-agent-artifact -Kind testplan … -Srs …` exit 0 (24/24 BR) | `32828da9` |
| `rev` vòng 2 (G5) | `docs/reviews/LOY-001-review.md`: **`VERDICT: PASS`, P1 = 0, P2 = 0, P3 = 4** — đóng #1/#2/#3/#7; `check-agent-artifact -Kind review` exit 0 (ORCH chạy lại) | commit đóng phiên |

## 2. Chưa xong / cắt giữa

Không có tệp dở trên cây. `W31-4` đạt DoD (G4 + G5). **Chưa chạy `kiem-tat-ca.ps1` trong phiên này** (theo tiền lệ `N228`: hàng `F4–F5` chỉ G4/G5; cổng đầy đủ nằm ở `W31-5` — `-DayDu`, chỉ lấy được trên Linux/CI, memory `dong-wp-g6-chi-linux`; nếu muốn đo sớm: worktree sạch + `gen:api` trước cổng, memory `ui-chain-clean-worktree-gate`).

## 3. Migration đã áp

| Migration | DB | Trước khi áp |
|---|---|---|
| `20261212163116_Added_LoyAdjustmentRequests_Ticket_Unique` (EF sinh, expand-only) | DB dev `ecommerce` (cổng 5433) + `ecommerce_e2e_loy` (do `qa`) bằng `dotnet run --project src/eCommerce.DbMigrator` exit 0 | `pg_dump` **`artifacts/pg-dump/N229-W31-4.dump` = 4 047 200 byte** (gitignored) · `SELECT` nhóm trùng `(TenantId, CustomerId, TicketId)` = **0**, bảng `LoyAdjustmentRequests` = 0 dòng · sau áp: `indisunique = t`, `indnullsnotdistinct = t` |

`test/eCommerce.IntegrationTests/Assets/schema.sql` sinh lại bằng `dotnet ef migrations script` (+8 dòng); `PostgreSqlSchemaTests` 126 → **127**. Đường lùi: arch §4.1 (chưa merge `main`: `migrations remove`; sau merge: migration mới `DropIndex` + gỡ `catch 23505` + test 127 → 126).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-504` | `TẠM CHỐT (DEC)` · `reviewBefore` = sprint review (trước PR xếp chồng `gd3-2`) | Đóng `LOY-001-AQ9`: nhánh `adjust` trùng ticket khác nội dung ném `eCommerce:Messaging:0001` bằng hằng `LoyaltyConsts.MaXungDotPayloadMessaging` (không nới B2 của `D-490` (2), không chạm Messaging); 3 ca khoá: (i) bằng `MessagingErrorCodes.PayloadConflict` (ii) `modules/Loyalty` 0 token `MessagingErrorCodes` (iii) chuỗi `"eCommerce:Messaging:` chỉ ở `LoyaltyConsts.cs`. `check-agent-artifact -Kind decision -Id D-504` exit 0 |

`D-503` (từ `N228`) đã áp xong, vẫn `TẠM CHỐT` — `reviewBefore` = release. Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **P3 của `rev` vòng 2 (không chặn):** (a) `LoyaltyAdjustmentWriter.cs:231-234` yêu cầu cũ bị xoá mềm ⇒ trả `0005` "thử lại" nhưng thử lại không bao giờ được (unique không lọc `IsDeleted`; hôm nay chưa có đường xoá); (b) lưới `23505` của `redeem` chưa có ca chạy trên PG thật + chưa có NC hai điểm (`negative-control.ps1` chỉ một điểm; hook chặn `qa` ghi `artifacts/**`) — tạm phủ bằng NC-80 tầng unit; nhánh tự áp chưa đua song song trên Host thật (OBS-5-2); (c) SRS v0.12 dòng ~523/667/668 còn "kế hoạch / hôm nay thiếu" dù code xong ⇒ **`ba` sửa khi đóng WP** (`W31-5` hoặc lượt `ba` kế); (d) P3 #4/#5/#6 vòng 1 vẫn mở (log `lyDo` có thể PII; `DateTime.UtcNow` thay `IClock` ở `LoyaltyEarnGateway`; N+1 đối soát toàn tenant).
2. **`D-503` ⑥ (vii)** còn ghi NC "gỡ `HasIndex`" (không đỏ được) — SRS TC-57 + arch §4.1 đã ghi NC đúng (xoá `CreateIndex` / `schema.sql`); `docrev` xếp P3. Đính chính bằng một dòng `D-xx` của `decider` nếu cần, **không** sửa dòng `D-503`.
3. **Hoãn có lý do — `TC-16`/`TC-20`** (2 process + Redis chung cho khoá `SkipIfBusy`): chưa làm; không thay bằng khoá in-process. Chuyển `W31-5`/`ops`.
4. **OBS còn từ `qa`:** `OBS-4-1` E2E trên DB dev mặc định đỏ vì thiếu migration Loyalty + rule seed ⇒ `ops` thêm bước migrate + seed vào `tools/e2e.ps1`/`global-setup.ts`; `OBS-4-3`/`OBS-4-4` như `N228`; `OBS-5-2` (TC-56 chạy với ngưỡng duyệt trống ⇒ `PendingApproval`, đo "≤ 1 bút toán" = 0); lỗi DI `CostEngineService ⇐ ICostFeedLookup` khi Host chạy Development (có sẵn, ngoài WP-31).
5. **Còn nguyên:** `pnpm build` Windows `EPERM symlink` (chỉ lấy exit 0 thật trên Linux/CI — `W31-5`/G6); `schema.d.ts` không khai `Idempotency-Key` cho `POST adjust/approve/reject` (`rev` đã xác nhận không chặn); header trần % redeem chưa áp (`D-500`, **chặn release**).
6. **🚨 Còn nguyên:** gateway kho POS/trả hàng mở route không `[Authorize]` (`N226` §5 #1, ngoài WP-31, **chặn release**); `N226` §5 #3–#9.
7. **Hàng rào agent:** `be` **ghi ngoài vùng** 7 tệp `test/**` (brief của ORCH yêu cầu cả test; hook chỉ chặn công cụ Edit, không chặn ghi bằng shell). ORCH đã `git restore` + xoá tệp mới theo `feature-pipeline` §5.2, lưu bản vá ở `artifacts/agents/tu-dong/n229/` cho `qa` tiếp quản (`qa` áp lại đúng vùng, sinh lại `schema.sql` và sửa lỗi biên dịch `'\'`→`'\\'`) ⇒ **0 tệp ngoài vùng còn trong commit**. Bài học: brief `be` không được yêu cầu test/`schema.sql` — giao cho `qa`; cảnh báo "thiếu khối JSON cuối" cho `ba`/`docrev`/`decider`/`fe`/`qa`/`rev` là dương tính giả (mọi báo cáo đều có khối JSON — mẫu `N221`–`N228`).
8. `qa` chạm trần 60 lượt trước khi báo cáo (lần đầu) — `SendMessage` bảo ghi testplan sớm rồi báo cáo; làm đủ. Phiên qua nửa đêm (12→13/12) nhưng spec `10-diem-thuong` không so ảnh nên không dính baseline ảnh ngày-phụ thuộc.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Gateway kho POS/trả hàng không `[Authorize]` (`N226` §5 #1) — giao hàng sửa cho chủ Inventory/POS? | **Giao** một hàng nhỏ trước release; chặn release | không đụng Inventory | dán sau `/chay-phien-code chuoi=gd3-2` ở phiên kế |
| 2 | Xoá `D:\scratch-n225`, `docs/ops/UI-52-deploy.md.n218-khong-dung`, DB `ecommerce_e2e_loy`, `artifacts/pg-dump/N229-W31-4.dump` khi không cần | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 3 | `.claude/scopes.json`: cho `be` ghi `test/**`? hay giữ `qa` độc quyền + brief `be` không nhắc test | **Giữ** (hook đã chặn đúng; sửa brief) | — | như `N224` |
| 4 | Câu cũ `N220`/`N224`/`N225` (PR nháp `tich-hop/gd3-2` → `main`) | như `N224` | — | như `N224` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W31-4` → mở `W31-5` (`dong-wp`/OPS, G6).**

- `PH next` trả `W31-5`; `PH start -Id W31-5`. Baseline: build 0 error / 8 warning, unit **3557**, integration **486**, vitest **272**, i18n 1977, `hooks` 49/49.
- `W31-5`: F6 `ops` + G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (không chạy song song build/test khác), tài liệu deploy của LOY-001 (theo khung `docs/ops/<MÃ>-deploy.md`) có đường lùi **cho cả hai migration**, `07` §13; `pnpm build` chỉ có exit 0 thật trên Linux/CI (dispatch `ci.yml` trên nhánh WP). Xanh ⇒ `git push origin feat/gd3-wp31-diem-thuong:tich-hop/gd3-2` (chỉ fast-forward). Mang theo nợ §5 #1 (c) cho `ba` và §5 #4 (`OBS-4-1`) cho `ops`.

```text
Trạng thái phiên: XONG W31-4 → mở W31-5 (dong-wp / OPS, G6: kiem-tat-ca -DayDu, deploy doc 2 migration, đẩy tich-hop/gd3-2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `d452a05d` (docs v0.12 + arch + `D-504` + DOCREV vòng 10) · `2aac521c` (BE + migration mới) · `85f702c0` (FE `0004`) · `32828da9` (QA) đã push; commit đóng phiên (review vòng 2 + handover + bảng + `07`) — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-4` không phải hàng `dong-wp` ⇒ không đẩy. **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `ba` | 1 + 1 `SendMessage` | SRS v0.12; bị hook chặn `Grep`/`Read` code 2 lần (đã dùng `codegraph_explore`); 0 ngoài vùng |
| `arch` | 1 + 2 `SendMessage` | `AQ9` mở → đóng theo `D-504`; 0 ngoài vùng |
| `decider` | 1 | `D-504` |
| `docrev` | 1 + 1 `SendMessage` | vòng 9 `DOC-CHANGES` → vòng 10 `DOC-OK` |
| `be` | 1 | **1 lần ghi ngoài vùng (7 tệp `test/**`)** — đã hoàn nguyên, `qa` tiếp quản |
| `fe` | 1 | 0 ngoài vùng |
| `qa` | 1 + 1 `SendMessage` | trần 60 lượt lần đầu; 0 ngoài vùng ở lượt hoàn thiện |
| `rev` | 1 | vòng 2 `PASS`, ghi báo cáo sớm |
| ORCH | — | `PH`, baseline, `pg_dump`, tự chạy lại kiểm tài liệu/build/unit/vitest/integration (nhóm)/`check-agent-artifact`, commit/push, đối `git status` với `scopes.json` sau mỗi vai |

Số lần chặn dừng: 0 (cảnh báo "thiếu JSON": dương tính giả). Ngoài vùng lọt: **1** (`be`, đã xử lý như trên). Hạn mức `/usage`: chưa đo.

# Doc review — WEB-001 UI admin: khung, đăng nhập, menu, phân quyền (delta v1.14 → v1.15, E2E Host thật + `D-444`/`D-445`/`D-446` — WP-53 `W53-4`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` (v1.15 chưa commit) — so với `HEAD` (v1.14, commit `269ed79`) bằng `git diff --` (21 thêm, 10 bớt) |
| Ngày · vòng | 11/12/2026 · vòng 7, kiểm nhanh trên delta (vòng 6: DOC-OK, 0 P1 · 0 P2 · 6 P3 #38–#43; vòng 5/4/3/2: DOC-OK; vòng 1: DOC-CHANGES) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ `git diff` của tài liệu (10 hunk: dòng 327, 564–566, 582, 682, 855–856, 986, 1009, 1026, 3808, 3928–3935) bằng `git diff -U1` + `--word-diff`; đọc thêm đuôi hàng `TC-23` (dòng 855, đoạn script `e2e`), hàng `TC-24` (c) dòng 856, §15.4 #7 "Còn lại" dòng 1009, header dòng 11. Code/tài liệu đối chiếu: `apps/admin-web/e2e/tests/09-doi-mat-khau-lan-dau.spec.ts` 1–30, 146–240 + tên mọi `test(`/`describe` (`:107`–`:343`); `apps/admin-web/e2e/host-log/` (3 tệp); `apps/admin-web/e2e/support/bff-rieng.ts` (có); `apps/admin-web/playwright.host-log.config.ts` (dòng `LUOT`, `:114`, `:141`); `apps/admin-web/playwright.config.ts:25`; `apps/admin-web/package.json:13`; `docs/nhanh/decisions.md` dòng 472–474 (`D-444`–`D-446`); `docs/tests/WEB-001-testplan.md` (heading, dòng 48, 62, 121–142, 158, 178) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 ("KET QUA: DAT": 16/16 heading, 32/32 BR có test, mục đối chiếu Nhanh dòng 3799, §15 còn 10 dòng `Open`) · `kiem-link-tai-lieu.ps1` → exit 0 ("PASS - 0 tham chieu chet", 553 tệp, 3513 đường dẫn backtick) · `check:mermaid`: delta không có khối Mermaid mới — không chạy lại |

Trọng tâm vòng 7 (theo ORCH): phần sửa v1.15 khớp spec E2E, host-log, `package.json`, `D-444`/`D-445`/`D-446` không.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | "Linux chưa đo — `D-446`" nhất quán ở §6.2 (327), §10.4.1 (564–566), §10.4.2 (582), §10.4.3 (682), `TC-23` (855), §15.4 #7 (1009), đối chiếu Nhanh (3808), §100.6. `TC-24` (c) "về `/login?error=pwchange-expired` … **0** dòng log `0020`" ↔ §6.2 "không có token ⇒ `/login?error=pwchange-expired`" ↔ `D-443`: khớp. Khẳng định "đích điều hướng, không mã `302`" ở `TC-24`/`TC-25` (c) ↔ testplan dòng 158: khớp. Header dòng 11 vẫn `v1.14` trong khi §15.5 có hàng v1.15 | 1 phát hiện (#44) |
| D2 chéo tài liệu / code / D-xx | `TC-24` trỏ spec `:146-195` = đúng khối `describe("TC-24 …")` `:146`–`:195`; (a) proxy `sua-token` `:165-173`, (b2) `grantTaiHost` thu hồi token `:175-183`, khẳng định `400 invalid_grant` `Invalid authenticator code!`, **1** lời gọi, **1** dòng `0020 status=400` `:147-162` — khớp văn; (c) `:185-194` 0 lời gọi, 0 dòng `0020` — khớp. `TC-25` (c) "1 dòng `0020 source=action-no-token`, không chứa mật khẩu" ↔ spec `:226-236` khớp. `TC-23`: `playwright.host-log.config.ts:114` `testDir: "./e2e/host-log"` ✅, `:141` `projects: luot-${LUOT}`, lượt chọn qua `--project` (chú thích `:14`, `:28`) ✅; `package.json:13` = `playwright test && … --project=luot-1 && … --project=luot-2` ✅ đúng văn. `D-446` ①(3) "không `dong-wp` kế tiếp, không merge `main` khi chưa có số Linux" ↔ văn `TC-23` "trước `dong-wp` kế tiếp và merge `main`" khớp. `D-445` ③ (dòng as-built ở §15, văn BR-001 giữ, không chặn WP-53/`W53-5`/PR gộp, chặn release) ↔ F12 §15.2 khớp. `D-444` ↔ §100.6 khớp. Cột "Loại" `TC-25`/`TC-27` chưa theo E2E | 1 phát hiện (#45) |
| D3 cơ chế thực thi | F12 là nợ có chủ (`D-445`: `arch` → `be` → `qa` `TC-01`/`TC-03`), không phải BR mới; `D-446` có điều kiện cứng đọc log CI, cấm `test.skip`/`continue-on-error` — đủ cơ chế | 0 phát hiện |
| D4 SQL / lệnh chạy được | Delta không có khối `sql`/`powershell`/`bash` mới; lệnh trong văn (`--project=luot-1`/`luot-2`) đối chiếu với `package.json:13` | 0 phát hiện — không có khối sql |
| D5 test/probe/tệp có thật | `apps/admin-web/e2e/tests/09-doi-mat-khau-lan-dau.spec.ts` ✅ (359 dòng) · `apps/admin-web/e2e/host-log/tc-23-token-khong-lo.spec.ts` ✅ · `apps/admin-web/e2e/support/bff-rieng.ts` ✅ · `apps/admin-web/playwright.host-log.config.ts` ✅ · `docs/tests/WEB-001-testplan.md` §2–§5 ✅ (§3 dòng 121, §4 dòng 151, §5 dòng 160) · `docs/reviews/WEB-001-review.md` ✅ (kiem-link PASS) | 0 phát hiện |
| D6 nhãn tin cậy | ✅ "đã đo với Host thật (N208, Windows)" có nguồn số: testplan dòng 62 (`luot-1` 1 passed, `luot-2` 1 passed), §3 dòng 121–142, NC-5…NC-15 (dòng 77, 93). 🔶 Linux giữ đúng (testplan dòng 142, 178). DOCREV **không** chạy lại Playwright/Host (ngoài quyền) — nhãn ✅ dựa trên testplan + review PASS, không phải đo của DOCREV | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Mục đối chiếu dòng 3808 cập nhật `D-424` ② (b) theo N208; delta không thêm Mermaid/HTML; không tiền/số lượng/endpoint NCC | 0 phát hiện |

Truy vấn đồ thị vòng 7 (bắt buộc cho kết luận về code thật):

- `graph: mcp__codegraph__codegraph_explore "FallbackPolicy RequireAuthenticatedUser AddAuthorization AuthorizationOptions"` →
  "Not in the index: `FallbackPolicy`, `RequireAuthenticatedUser`, `AddAuthorization`, `AuthorizationOptions`" (0 ký hiệu); xác nhận lại bằng
  `grep -rn 'FallbackPolicy\|RequireAuthenticatedUser' src modules --include=*.cs` → 0 dòng. Khớp F12 (§15.2) và `D-445`.
- Spec E2E và cấu hình Playwright là TS ngoài ký hiệu nghiệp vụ — đối chiếu bằng `Read` (spec 1–30, 146–240) và `grep -n` tên `test(`/`describe`/`LUOT`.

## Phát hiện

Vòng 7: **0 P1 · 0 P2 · 8 P3** — #44, #45 mới; #38, #39 (phần §100.4), #40–#43 còn từ vòng 6 (vùng không thuộc delta v1.15). #39 phần §15.4 #7 **đã đóng**.

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 44 | P3 | Header dòng 11 ("`v1.14 — 11/12/2026` — đồng bộ §10.4/§6.3 …") | Lệch §15.5 dòng 1026 đã có hàng `v1.15` (N208) — người duyệt đọc header tưởng bản v1.14 | Đổi ô "Phiên bản / ngày" thành `v1.15 — 11/12/2026` + một câu tóm tắt (giữ `Draft`) |
| 45 | P3 | §14.1 hàng `TC-25` (cột Loại "**Integration** (BFF + Host thật)"), `TC-27` ("**Integration**") | v1.15 đổi `TC-24` sang "**E2E** … `:146-195`; (b1) Unit Vitest" nhưng `TC-25` (a)(c), `TC-26`, `TC-27` cũng chạy E2E ở `09-doi-mat-khau-lan-dau.spec.ts:197-238`, `:240-310`, `:311-340`; `TC-25` (b)(d) phủ bằng Vitest (testplan dòng 48 "`PC`") — cột Loại không còn chỉ đúng nơi đặt ca | Ghi cột Loại theo as-built như `TC-24`: `TC-25` "E2E (a)(c) `:197-238` + Unit Vitest (b)(d)"; `TC-26` thêm `:240-310`; `TC-27` "E2E `:311-340`" |
| 38 | P3 | §10.4.2 ("kể cả provider đang tắt mức đó … nợ Q23") · §15.1 Q23 | Còn từ vòng 6 — trái `DemLoiGhiLog.cs` `DaTat` trả sớm; delta v1.15 không chạm | Như vòng 6 |
| 39 | P3 | §100.4 dòng 3884 ("⛔ Code BFF **vẫn dừng**…"), dòng 3890 ("`TC-21`/`TC-22`: chờ QA") | Còn một phần: §15.4 #7 "Còn lại" đã sửa thành "lượt Linux (`D-446`)" (đóng), nhưng §100.4 vẫn ⛔ dù §100.5/§100.6 ghi đã xong | Thêm dòng "đã giải ở §100.5" dưới ⛔; `TC-21`/`TC-22` ghi trạng thái thật |
| 40 | P3 | §10.4.3 ("`password-change.test.ts:299`") | Còn từ vòng 6 — trỏ sai ca | Như vòng 6 (`:308-314` + `:256-268`) |
| 41 | P3 | §6.3 hàng `0022`, §10.4.3, §10.4.5 hàng `missing`, §6.2/§10.4.1 `actions.ts:15-54` | Còn từ vòng 6 — lệch một dòng (delta v1.15 giữ `actions.ts:15-54` ở §6.2 dòng 327) | Như vòng 6 (`:34-35`, `:34`, `:15-55`) |
| 42 | P3 | §6.2 dòng 326 (`login/page.tsx:17-36`, `auth.ts:57-64`) · §10.4.3 (`auth.ts:39`) · đối chiếu `D-12` | Còn từ vòng 6 — số dòng thân cũ | Như vòng 6 |
| 43 | P3 | §1 BR-008 (a) ("đi qua `requestToken` sẵn có") | Còn từ vòng 6 — trái as-built `passwordGrant` | Như vòng 6 |

## Không kiểm được

- DOCREV không chạy Playwright/Host/Next (ngoài quyền vai): nhãn ✅ "đã đo Host thật N208 Windows" xác nhận theo testplan + spec, **không** đo lại.
- `TC-23` Linux: chưa có số đo ở đâu — đúng như tài liệu ghi (`D-446`).
- Đuôi hàng `TC-23` (dòng 855) chỉ đọc đoạn script `e2e` và đoạn chữ thay đổi theo `--word-diff`; phần "dừng cây tiến trình Windows", "(b)(ii) chép mẫu dấu vết hai lời gọi `/connect/token`" chưa đối chiếu từng chữ với `global-setup.ts`/`global-teardown.ts`.
- Dòng ngoài các hunk và ngoài các đoạn đọc thêm ở mục "Đã đọc": không đọc lại vòng này.

## Vòng trước (chỉ vòng 6)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Vòng 6 (11/12/2026, delta v1.13 → v1.14): DOC-OK — 0 P1 · 0 P2 · 6 P3 (#38–#43). Vòng 5: DOC-OK (#29–#37 đóng ở vòng 6).

| # vòng 6 | Trạng thái | Mức lúc đó | Vấn đề vòng 6 (tóm tắt) | Bằng chứng (vòng 7) |
|---|---|---|---|---|
| 38 | còn | P3 | §10.4.2/Q23 "kể cả provider đang tắt" trái `DaTat` | Delta v1.15 không chạm §10.4.2 đoạn này / §15.1 — chép lên bảng Phát hiện |
| 39 | còn (một phần) | P3 | §15.4 #7 "Còn lại" + §100.4 ⛔ lỗi thời | §15.4 #7 dòng 1009 nay "Còn lại: lượt Linux (`D-446`)" — đóng; §100.4 dòng 3884, 3890 còn — chép lên bảng |
| 40 | còn | P3 | `password-change.test.ts:299` sai ca | Không trong delta |
| 41 | còn | P3 | `actions.ts` lệch một dòng | Dòng 327 vẫn `actions.ts:15-54` |
| 42 | còn | P3 | Số dòng `login/page.tsx`/`auth.ts` cũ | Dòng 326 không đổi |
| 43 | còn | P3 | BR-008 "đi qua `requestToken`" | Không trong delta |

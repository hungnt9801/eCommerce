# Handover N261 — WP-19 / hàng `W19-p5` (chuỗi `gd3-2`) — F6 OPS + G6 — hàng `W19-p5` XONG; kế tiếp `W20-p`

> Phiên `N261` · chuỗi `gd3-2` · WP-19 · hàng `W19-p5` (`loai=dong-wp`, bước `F6-G6`, mã `ADDR-003`, vai `ops` · ORCH) · nhánh `feat/gd3-wp19-va-p2` (cắt từ đỉnh `origin/tich-hop/gd3-2` = `c5efc277`) · ngày 15/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (từ handover N260): build 0 error/8 warning · unit **5174** · integration `~Address` **182** · hooks 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| G6 lượt 1 | `gh workflow run ci.yml --ref feat/gd3-wp19-va-p2` ⇒ run **`49543420954`**, head `82c6771e`, attempt 1: `openapi-drift` + `e2e-playwright` success, `cong-15-buoc` **ĐỎ** ở bước 10 (integration 818/821; unit 5174 pass). **Không phải G6.** Không dispatch lại cùng head (`D-447` ①(6)) |
| Chẩn đoán (ORCH, tái hiện cục bộ) | (1) `PostgreSqlShippingHubShp002SchemaTests.TC41_migration_SHP002_khong_ALTER…` (`Expected 2, Actual 3`) + `W212d0_migration_chi_3_ADD_CONSTRAINT…` (`Assert.Single` thấy 2): **tất định**, do migration `20261215115820_…` của W19-p nối vào cuối `Assets/schema.sql`, còn 2 helper `TachMigrationShp002`/`TachMigrationDiscrepancyChecks` trả `sau` đến **hết tệp**. (2) `ShippingHubWebhookB1HostTests.TC07…` (`Assert.Contains(eventId, Raw)`): **ngẫu nhiên**, không liên quan W19-p — masker che đoạn số dài trong GUID event id (`EVT-7818b4df***4141f86…`); tệp không đổi từ N250 |
| Quyết định | `decider` ⇒ **`D-558`** (TẠM CHỐT): phương án (A) — `qa` sửa đúng 2 tệp test; giữ nguyên mọi số kỳ vọng và assert; không sửa masker; nợ quy trình "hàng có migration ⇒ chạy **cả bộ** integration" |
| `qa` (D-558) | `PostgreSqlShippingHubShp002SchemaTests.cs`: hàm chung `CatSchemaSql(sql, maDau, maCuoi)` cắt theo mã migration, thiếu mốc ⇒ `Assert.True` đỏ (fail-closed) · `ShippingHubWebhookB1HostTests.cs`: `MaDuyNhatKhongChuSo()` chỉ cho TC07. `git diff -- modules src` rỗng. Testplan `ADDR-003-testplan.md` (mục N261, 4 NC) + 1 dòng ở `SHP-002-testplan.md` |
| `ba` + `arch` | Đóng P3 #2 của `ADDR-003-w19p-review.md`: SRS `addr-003` §5.2/TC-02/đối chiếu D-556 + dòng D-557; `ADDR-003-arch.md` §4.3 — hết chữ "⬜ kế hoạch W19-p"/"hiện chưa kiểm", số dòng dẫn code cập nhật |
| `ops` | `docs/ops/ADDR-003-deploy.md` viết lại theo N260: migration thứ 2 (2 CHECK, `Down` 2 `DropCheckConstraint`), nợ #1/#2 đóng, Ledger 9 CHECK / tổng 22, truy vấn kiểm DB, đường lùi, bảng số đo, dòng G6 lượt 1 đỏ + lượt 2 xanh |
| Đo lại (ORCH, từng lệnh chạy một mình) | `dotnet build eCommerce.slnx --no-incremental` exit 0 · 0 error · **8 warning** (= baseline, 0 mới) · `dotnet test test/eCommerce.Tests --no-build` **5174** pass/0 fail · **cả bộ** `dotnet test test/eCommerce.IntegrationTests --no-build` **821** pass/0 fail/0 skip (**27 phút 41 giây** cục bộ) · TC07 ×20: **20/20 pass** · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215 khối 0 lỗi · `check-agent-artifact.ps1 -Kind decision -Id D-558 -Path docs/nhanh/decisions.md` DAT |
| Negative control | `qa`: NC-a (thủ công: nối migration giả ⇒ vẫn **xanh**), NC-b/NC-c (đột biến khối W21-2b/W21-2d0 ⇒ **đỏ** → xanh), NC-d (tắt masker ⇒ TC07 **đỏ** → xanh), đã mở log đỏ: đỏ vì assert. ORCH chạy lại NC-d bằng `negative-control.ps1` sau commit (`N261-NC-d-orch`): đột biến exit 1 → khôi phục exit 0; `Assert.DoesNotContain() Failure`; `git diff -- modules src` rỗng sau đó |
| **G6 lượt 2 — XANH** | run **`49562925324`**, head `2650937128c88986f6eb7a64d76cb1d5a20ccefd` (`26509371`), `workflow_dispatch`, **attempt 1**: `cong-15-buoc` + `openapi-drift` + `e2e-playwright` **success**; `Evidence.json` `verdict = Passed`, `runAttempt = 1`, **27/27** bước (tối thiểu 12); unit 5174 · integration **821**/0 (12 phút 49 giây trên CI) · E2E 167/167 · DB bất biến 25/25 · test cổng 76/76 · probe số địa chỉ 17/17 · so ảnh 27/27 + 27 ca axe · bundle `D-361` và perf chạy và đạt. Bằng chứng: `artifacts/agents/n261-ci2/` (gitignore) |

## 2. Chưa xong / cắt giữa

Không còn dở trong hàng `W19-p5`. Cây sạch sau commit đóng phiên; tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên ngoài mọi commit. Việc sau G6 xanh: đẩy fast-forward `feat/gd3-wp19-va-p2` → `tich-hop/gd3-2` (xem §7 — SHA ở câu trả lời cuối).

## 3. Migration đã áp

Không có migration mới ở N261 (không `pg_dump`, không chạm DB dev). Migration của N260 `20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks` đã áp ở N260.

**Sửa số đo của N260 §3:** bản dump `artifacts/pg-dump/N260-W19-p.dump` đo lại bằng `stat` = **4 125 071 byte**; số "197 121 byte" trong handover N260 là cột nhóm của `ls -la`, không phải kích thước (handover N260 đã commit, không sửa tại chỗ).

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-558` | TẠM CHỐT (DEC, `D-114`) | G6 lượt 1 đỏ do 3 ca integration; sửa 2 tệp test (cắt `schema.sql` theo mã migration + event id không chữ số), 0 mã sản phẩm, một dispatch mới; nợ quy trình chạy cả bộ integration khi hàng có migration |

`check-agent-artifact.ps1 -Kind decision` cho `D-558`: DAT; đã vào `docs/agents/hang-doi-xem-lai.md` (xem lại trước `G2-n`). Không có quyết định chờ người.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Quy trình (D-558 ④)**: hàng sinh migration hoặc đổi `Assets/schema.sql` ⇒ `qa` phải chạy **cả bộ** integration, không chỉ `~<Module>`. Áp ngay từ `W20-p`. Ghi luật vào `.claude/skills/chay-phien-code/SKILL.md` — tệp bảo vệ, cần người duyệt | ORCH · `G2-n` (người duyệt) |
| 2 | Chạy cả bộ integration cục bộ mất **27 phút 41 giây** (CI 12 phút 49 giây) — chiếm gần hết một phiên nếu làm bằng tay; cân nhắc để CI một lượt làm bước kiểm này thay vì cục bộ | `ops` · trước `W20-p5` |
| 3 | Từ N260 §5, còn nguyên: #1 P3 bộ dò BR-08 chưa phủ `DbSet`/`this._soCai` (`qa`) · #3 P3 chú thích `CoMaThieuPhienBan` nói "dùng chung hai vế" nhưng chỉ gọi cho `From*` (`be`, lượt sửa kế) · #4 nợ gốc `ADDR-003-review.md` (#12 chặn release, #13, P3 còn lại) · #5 hook báo "thiếu khối JSON" dương tính giả cho `ba`, `arch` (`ops`) · #6 N259 §5 (trần CI 83 % của 45 phút, #2–#7) |
| 4 | Gap của arch: `ADDR-003-arch.md` §1.1/§4.2 còn số dòng dẫn code từ N213/N217, `D-556` ④ còn nhánh "chưa áp ở đâu ⇒ `migrations remove`" (migration đã commit) | `arch` · trước merge `main` (không chặn) |
| 5 | Chưa đối chiếu DB dev với số CHECK 9 / tổng 22 ghi ở `ADDR-003-deploy.md` (chép từ handover N260 + `D-556`) | `ops` · trước release |
| 6 | Cuối CI lượt 2 mất ~35 phút cho `cong-15-buoc` (trần 45 phút) — theo dõi (N259 #1) | `ops` |

**Chờ người:** không có câu mới ở hàng này. Câu của N259 (hàng 👤 `G2-n`, trần CI) giữ nguyên; thêm vào bảng duyệt ở `G2-n`: nợ #1 ở trên (tệp bảo vệ `chay-phien-code/SKILL.md`).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W19-p5` → mở `W20-p`** (code, nhánh `feat/gd3-wp20-va-d511`, mã `SHP-001`, `be · qa · rev` theo `D-555` ③: `D-511` (a') — hàm thuần `ShippingHub.Domain` "có ≥ 1 attempt và mọi attempt `Rejected`"; job 3.2 #5 không nhặt `SubmitFailed` khi dừng; 3.2 #1 cho `Generation + 1`; đổi test đang khoá (b) sang (a') + negative control; BA cập nhật SRS `shp-001` + DOCREV kiểm nhanh; rev PASS P1=0). Rồi `W20-p5`, `G2-n` (👤).

- `W20-p` có thể sinh migration ⇒ áp luật nợ #1: `qa` chạy **cả bộ** integration trước khi coi là xanh.
- G6 của hàng `dong-wp`: **CI Linux một lượt** (`D-447`), không `-DayDu` trên Windows; trần `cong-15-buoc` 45 phút.
- Baseline mang theo: build 0 error/8 warning · unit **5174** · integration **821** (cả bộ) · hooks 49/49. Số ca chỉ tăng.

```text
Trạng thái phiên: XONG W19-p5 → mở W20-p (chuỗi gd3-2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-va-p2` · code/test cuối `e7b24772`, head của G6 `26509371` (đã push `origin/feat/gd3-wp19-va-p2`); commit đóng phiên `N261` chỉ gồm tài liệu/bảng (`docs/**`, `agents/state/**`) — theo `D-447` ⑤ được chạm sau `headSha`. Sau đó đẩy **fast-forward** vào `origin/tich-hop/gd3-2` (không force, không merge `main`, không mở PR).

## Hàng rào agent

| Vai | Lượt gọi (phiên N261) | Ghi chú |
|---|---|---|
| `ops` | 1 + 2 lượt tiếp qua `SendMessage` | deploy doc ×3 lần sửa; ORCH bị `guard-write-scope.mjs --orch` chặn tự sửa tệp vai — đúng thiết kế |
| `ba` | 1 | P3 #2 SRS |
| `arch` | 1 | P3 #2 arch |
| `decider` | 1 | `D-558` |
| `qa` | 1 | 2 tệp test + 4 NC + testplan |
| `rev` | 0 | thay đổi chỉ ở test + tài liệu, 0 mã sản phẩm; REV PASS của N260 (`ADDR-003-w19p-review.md`) vẫn áp cho mã |
| ORCH | — | `PH`, dispatch ×2 (lượt 1 đỏ, lượt 2 xanh), tái hiện lỗi, đo lại build/unit/cả bộ integration/TC07 ×20/hooks/link/mermaid, NC-d chạy lại, commit + push, handover |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (`git diff --name-only 82c6771e..HEAD` chỉ `docs/**`, `test/**`, `agents/state/**`). Cảnh báo hook mới: 1 (dương tính giả "thiếu khối JSON" của `ba`, đã biết ở nợ #3/#5). Hạn mức `/usage`: chưa đo.

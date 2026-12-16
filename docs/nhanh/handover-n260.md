# Handover N260 — WP-19 / hàng `W19-p` (chuỗi `gd3-2`) — vá P2 #1/#2 của `ADDR-003-review.md` — hàng `W19-p` XONG; kế tiếp `W19-p5`

> Phiên `N260` · chuỗi `gd3-2` · WP-19 · hàng `W19-p` (`loai=code`, bước `Vá P2`, mã `ADDR-003`, vai `be` · `qa` · `rev`) · nhánh `feat/gd3-wp19-va-p2` (cắt từ đỉnh `origin/tich-hop/gd3-2` = `c5efc277`) · ngày 15/12/2026.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (từ handover N259, cùng đỉnh nhánh): build 0 error/8 warning · unit **5154** · hooks 49/49 · docker postgres 5433 + redis 6380 healthy.

| Việc | Kết quả / số đo |
|---|---|
| Quyết cách làm P2 #1 | `decider` ⇒ **`D-556`** (TẠM CHỐT): migration **mới** expand-only, không sửa tại chỗ (đã có 5 migration nối sau `Add_Addr003`, DB dev đã áp). Vế `To*` chỉ có `ToProvinceCode` + `ToWardCode` (bảng không có `ToDistrictCode`) — khác đề nghị gốc của review |
| Quyết ca `GhiDauVaoSai` | `decider` ⇒ **`D-557`** (TẠM CHỐT): guard NÉM ở mọi factory qua `TuDauVao`, `GhiDauVaoSai` không đổi (lọc mã rác trước guard) |
| Tài liệu (`ba` + `arch`) | SRS `addr-003` §5.2 (2 dòng CHECK), §8.1 #2, TC-02, TC-38, mục Đối chiếu · `ADDR-003-arch.md` §4.3. `ba` bị `scopes.json` chặn ghi tệp `*-arch.md` ⇒ để đoạn nguyên văn ở `docs/inbox/`, ORCH gọi `arch` áp, rồi xoá tệp inbox |
| `be` | `AddressDbContextModelCreatingExtensions.cs` +2 `HasCheckConstraint` · migration **`20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks`** (EF sinh; `Up` 2 `AddCheckConstraint`, `Down` 2 `DropCheckConstraint`; Snapshot đổi đúng 2 dòng) · `AddressNormalizationLedgerEntry.CoMaThieuPhienBan` + guard trong `TuDauVao` (vế `From*`; vế `To*` dựa CHECK DB — `To*Code` luôn null lúc `TuDauVao` chạy) |
| `qa` | +8 ca `BR002_D556_*`/`BR002_D557_*` · +12 ca `BR008_*` (`AddressNormalizationLedgerAppendOnlyScanTests`: quét `modules/**`+`src/**` tìm `UpdateAsync`/`DeleteAsync`/`HardDeleteAsync` trên repo ledger, có đối chứng dương + 7 ca bắt + 4 ca không báo nhầm) · 6 `InlineData` mới ở `PostgreSqlAddressNormalizationSchemaTests` · `schema.sql` nối đúng 2 `ADD CONSTRAINT` + dòng history (sinh bằng `dotnet ef migrations script`) · `RangBuocChuaAnhXa.txt` +2 dòng có lý do · testplan: BR-02/BR-08/BR-13 (đóng #18), mục W19-p, 4 NC |
| Đo lại (ORCH) | `dotnet build eCommerce.slnx --no-incremental` exit 0, 0 error, **8 warning** (= baseline; 0 mới) · `dotnet test test/eCommerce.Tests --no-build` **5174** pass / 0 fail / 0 skip (**+20**) · integration `FullyQualifiedName~Address` **182** pass / 0 fail (QA đo, Testcontainers `postgres:17-alpine` riêng) · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215 khối 0 lỗi |
| Negative control | W19p-NC-1 (tắt vị từ), NC-2 (`_soCai.DeleteAsync` giả), NC-3 (gỡ CHECK `To*` khỏi model), NC-4 (DB thật thiếu CHECK `From*`) đều **exit 1 → khôi phục → exit 0**, đỏ vì assert (đã mở log). ORCH chạy lại NC-1 bằng `negative-control.ps1` (`W19p-NC-1b`, sau commit): exit 1 → exit 0, log `artifacts/negative-control/20261215-193252-*.log`; `git diff -- modules` rỗng sau đó |
| `rev` | `docs/reviews/ADDR-003-w19p-review.md` **VERDICT PASS — P1=0, P2=0, P3=3**; đóng nợ #1 (P2) và #18 (P3) của `ADDR-003-review.md`; #2 hạ P3 theo đúng tiêu chí nợ gốc. `check-agent-artifact.ps1 -Kind review` exit 0 |

## 2. Chưa xong / cắt giữa

Không còn dở trong hàng `W19-p`. Cây sạch sau commit đóng phiên; tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên ngoài mọi commit. G6 (CI Linux một lượt, `D-447`) + fast-forward vào `tich-hop/gd3-2` thuộc hàng **`W19-p5`** — chưa làm.

## 3. Migration đã áp

`20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks` (2 CHECK ở `AddrNormalizationLedger`) áp lên DB dev `ecommerce` (5433) bằng `dotnet run --project src/eCommerce.DbMigrator`, **sau** `pg_dump`: `artifacts/pg-dump/N260-W19-p.dump` (**197 121 byte**, gitignore). Trước khi áp: ledger 0 dòng, 0 dòng vi phạm (decider kiểm bằng `BEGIN…ROLLBACK`). Sau khi áp: `pg_constraint` có cả 2 CHECK; `__EFMigrationsHistory` mới nhất = migration này. Đường lùi: `Down()` (2 `DropCheckConstraint`), không đổi dữ liệu.

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-556` | TẠM CHỐT (DEC, `D-114`) | Migration mới expand-only cho 2 CHECK "có mã ⇒ có phiên bản"; không sửa migration cũ |
| `D-557` | TẠM CHỐT (DEC, `D-114`) | Guard `TuDauVao` NÉM ở mọi factory qua nó; `GhiDauVaoSai` không đổi |

`check-agent-artifact.ps1 -Kind decision` cho từng mã: DAT. Cả hai đã vào `docs/agents/hang-doi-xem-lai.md`. Không có quyết định chờ người.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | P3 #1 (rev): bộ dò BR-08 nói phủ `DbSet` nhưng không phủ (khai báo thật `DbSet<Address.AddressNormalizationLedgerEntry>` có tiền tố; `this._soCai`, `IRepository<…>?` lọt) — hôm nay 0 vi phạm. Mở rộng regex + ca đối chiếu, hoặc chặn ở `SaveChanges`/trigger | `qa` · trước merge `main` (không chặn) |
| 2 | P3 #2 (rev): arch `:243-244, 248` và SRS `:410-411, 1228` còn chữ "⬜ kế hoạch W19-p"/"hiện chưa kiểm", số dòng dẫn code cũ; SRS TC-02 chưa có câu D-557 "guard áp mọi factory qua `TuDauVao`, kể cả `GhiDauVaoSai`" (arch đã có) | `ba` (+`arch`) · trước `W19-p5` |
| 3 | P3 #3 (rev): chú thích `CoMaThieuPhienBan` nói "dùng chung hai vế" nhưng chỉ gọi cho `From*` | `be` · lượt sửa kế |
| 4 | Còn nguyên từ `ADDR-003-review.md`: #12 (`D-468`, người đã xác nhận ở `D-555` ③, chặn release tới R3-5/Q21), #13 (lưới quét soát lại), P3 #3–#11, #14–#17; P3 #6 (CHECK chiều ngược) cố ý **không** gộp | như `ADDR-003-review.md` |
| 5 | Hook báo "thiếu khối JSON" dương tính giả cho `ba` và `arch` (cả hai có khối JSON) — kế thừa N257 #7 | `ops` |
| 6 | Kế thừa N259 §5 (#1 trần CI 83 %, #2–#7) | như cũ |

**Chờ người:** không có câu mới ở hàng này. Câu của N259 (hàng 👤 `G2-n`, trần CI) giữ nguyên; `D-555` đã trả lời phần P10/`D-511`/`D-468`.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W19-p` → mở `W19-p5`** (dong-wp, nhánh `feat/gd3-wp19-va-p2`). Rồi theo `D-555`: `W20-p`, `W20-p5`, `G2-n` (👤).

- Làm gọn P3 #2 của rev (`ba`) trước G6 nếu muốn tài liệu không còn chữ "kế hoạch".
- `W19-p5`: `ops` + ORCH — G6 bằng CI Linux một lượt (`D-447`), **không** chạy `-DayDu` trên Windows (xem `dong-wp-g6-chi-linux`); trần `cong-15-buoc` đã 83 % của 45 phút (N259 #1) — theo dõi.
- Baseline mang theo: build 0 error/8 warning · unit **5174** · integration `~Address` **182** · hooks 49/49. Số ca chỉ tăng.

```text
Trạng thái phiên: XONG W19-p → mở W19-p5 (chuỗi gd3-2).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-va-p2` · code cuối `afdd702e` (đã push `origin/feat/gd3-wp19-va-p2`); commit đóng phiên `N260` chỉ gồm tài liệu/bảng (SHA ở câu trả lời cuối). **Chưa** đẩy vào `tich-hop/gd3-2` (việc của `W19-p5` sau G6 xanh). Không mở PR, không merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N260) | Ghi chú |
|---|---|---|
| `decider` | 2 | `D-556`, `D-557` |
| `ba` | 1 | bị `scopes.json` chặn tệp `*-arch.md` (đúng thiết kế) ⇒ inbox → `arch` |
| `arch` | 1 | áp §4.3; không xoá được inbox (shell vai chỉ đọc) ⇒ ORCH xoá |
| `be` | 1 | |
| `qa` | 1 | NC thủ công vì tệp chưa commit (script exit 3) — ORCH chạy lại NC-1 bằng script sau commit |
| `rev` | 1 | PASS |
| ORCH | — | `PH`, quyết cách làm, `pg_dump` + DbMigrator, đo lại build/test/hooks/link/mermaid, NC-1b, handover |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0. Cảnh báo hook mới: 2 (dương tính giả "thiếu khối JSON" của `ba`, `arch`). Hạn mức `/usage`: chưa đo.

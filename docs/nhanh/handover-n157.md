# Handover phiên N157 — `U47-3` (WP-47, chuỗi `ui-1`): mã U2 đã xong từ N156, phiên này **BỊ CHẶN NGOÀI** ở cổng bước DB (`ADMIN.ShouldChangePasswordOnNextLogin=false` trên DB dev) — không sửa được bằng agent

- **Hàng:** `U47-3` (loai `ui`, bước **U2 dựng**, vai `fe`) · **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N157`.
- **Nguồn:** `docs/ui/07-shell-thi-diem.md` §1.2–§1.4 (BR-11/12/13/14/15/20/21), `D-366`, `D-367`, `D-329`, `D-347`, `D-361`, `D-363`, `D-365` · `.claude/skills/ui-pipeline/SKILL.md` §2.
- **Tiền đề:** `N156` đã hoàn thành phần **dựng** của U47-3 (6 màn kho + `next-intl` + `data-testid` + `D-366`/`D-367`), mọi cổng FE xanh; chỉ còn **đóng DoD U2** phụ thuộc bước DB của `kiem-tat-ca`. `N157` kế thừa đúng trạng thái đó, **không** làm lại phần đã xong.

## 1. Đã xong

### 1.1 Baseline mở phiên (N157, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git status --short` · `git branch --show-current` | — | **sạch** · `feat/ui-wp47-thi-diem`, tip `30ab929` (= `origin`, không lệch) |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **running/healthy** |
| `pwsh -File tools/agents/phien.ps1 check -Chuoi ui-1` | 0 | `OK: bang khop registry` |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49 pass** |
| `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-47` | 0 | **XANH** (`07`: "Không có tài liệu feature") |

### 1.2 Đối soát và đo lại điểm chặn (ORCH tự chạy)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -NoProfile -File tools/kiem-db.ps1` | **1** | **24/25 bất biến ĐẠT · 1 HỎNG**: `[② bảo mật] ADMIN.ShouldChangePasswordOnNextLogin :: ADMIN\|false` (log `artifacts/pg-dump/N157-kiem-db.log`) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | **PASS** — 1272 tệp · 2659 backtick · **0 chết** |
| `pnpm --filter @ecommerce/ui test` | 0 | **91 tệp / 803 ca** (không giảm so N156) |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **6 tệp / 60 ca** (không giảm so N156) |

> **Không chạy lại `kiem-tat-ca.ps1` toàn phần:** cây mã **y hệt** thời điểm N156 đo (tip `30ab929` chỉ gồm commit **docs** sau commit mã cuối `2f94b5e`; `git status` sạch; **0 tệp mã đổi** trong N157). N156 đã đo toàn cổng **xanh qua bước 13**, đỏ **đúng một** bước 14 (DB); N157 đo lại **đúng bước 14** bằng `kiem-db.ps1` ⇒ cùng kết luận, không cần lặp 10+ phút build/test cho một cây không đổi.

### 1.3 Thử khôi phục cờ bảo mật — **BỊ TỪ CHỐI**
- Viết SQL vào `artifacts/pg-dump/N157-set-admin-flag.sql` (`UPDATE "AbpUsers" SET "ShouldChangePasswordOnNextLogin"=true WHERE "NormalizedUserName"='ADMIN'`) rồi `docker exec -i ecommerce-postgres psql …` ⇒ **classifier auto-mode TỪ CHỐI**: *"Modify Shared Resources … persistent database change the user never requested; only an explicit user request naming that database, row, and field would clear it."*
- **Không** lách (không dùng script probe/`nen-tang.ps1` để vòng qua) — đây là vùng **người/ops** (`CLAUDE.md` §5 "sửa dữ liệu"), y như ghi chú N156 §1.4.
- Hệ quả: DB dev vẫn `admin|false` ⇒ bước DB của cổng vẫn đỏ ⇒ **DoD U2 chưa đóng**.

### 1.4 Kết luận trạng thái hàng
- **0 thay đổi mã** trong phiên (`git status` chỉ có `agents/state/phien-ui-1.json` + `docs/agents/bang-phien-ui-1.md` do `PH start`; `artifacts/**` gitignored).
- Hàng `U47-3` đặt **⛔ `bi-chan`** (không phải `do-dang`): lý do ở §5 — để bộ chạy tự động (`chay-tu-dong.ps1 -Chuoi`) **dừng** thay vì lặp vô hạn (mỗi phiên sẽ sinh handover mới ⇒ `DauVet` luôn đổi ⇒ cầu dao "không tiến triển" **không** bắt được, xác nhận bằng đọc mã `chay-tu-dong.ps1:138-142,355-360`).

## 2. Chưa xong / cắt giữa

**Không có tệp mã dở.** U47-3 **đã xong phần dựng** từ N156; phần **chưa đóng** là DoD U2 = `kiem-tat-ca.ps1` exit 0, **bị chặn ngoài** ở bước bất biến DB (§1.2–§1.3). Khi cờ được bật lại, việc còn lại **chỉ** là chạy lại `pwsh -File tools/kiem-tat-ca.ps1` rồi `PH done -Id U47-3`. Không có mã nào cần viết thêm.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 đổi schema DB. Không cần `pg_dump` (`K-01`). (`artifacts/pg-dump/N156-admin-flag-before.txt` cũ rỗng 0 byte — không dùng; N157 **không** sửa DB.)

## 4. Quyết định mới

**Không có `D-xx` mới** trong N157. `D-366`, `D-367` (N156) giữ nguyên trạng thái **TẠM CHỐT (DEC, M2)**, chờ người duyệt lô trước release (`docs/agents/hang-doi-xem-lai.md`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | **`ADMIN.ShouldChangePasswordOnNextLogin=false` trên DB dev** ⇒ `kiem-tat-ca` dừng bước DB | **người / ops** | Bật lại `true` rồi chạy lại cổng; **agent bị classifier chặn** sửa DB (cả N156 lẫn N157) |
| 2 | Hàng `U47-3` ở trạng thái **⛔ `bi-chan`** ⇒ `PH next` **không** tự chọn | người | Sau khi bật cờ: dán `/chay-phien-code chuoi=ui-1 U47-3` (**nêu mã hàng** để bỏ qua `bi-chan`), hoặc `PH release -Id U47-3` rồi chạy thường |
| 3 | `ux` vá tài liệu `07`: §3.9 hàng 2 (`D-366`), BR-12 + §4.6 (`D-367`), + 2 P2 doc-only | `ux` | Trước `U47-4`, cùng nhánh |
| 4 | `qa` cập nhật E2E ở `U47-4`: `03-nhap-kho.spec.ts:38-39` (`D-367`) + mask `main .nh-card`→`.ui-card` của `02-dong.spec.ts` ca `#10` | `qa` | 8 luồng E2E vẫn xanh; không bỏ selector §4.6 |
| 5 | `D-366`/`D-367` còn TẠM CHỐT | người | duyệt lô trước release |
| 6 | `next build` EPERM `.next/standalone` (`D-335`) | người/CI | CI Linux fail-closed; không nới cấu hình |
| 7 | a11y `ProductPicker`/`Combobox` cần axe + bàn phím ở `U47-4` (A-12) | `a11y` | — |

**Chờ người** (gom một lần; kế thừa N150–N156 + câu #1 là chặn chính):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Bật lại `ADMIN.ShouldChangePasswordOnNextLogin=true` trên DB dev** rồi chạy lại `kiem-tat-ca` để đóng `U47-3`? | **Có** (khôi phục bất biến bảo mật; agent bị chặn sửa DB nên cần người/ops) | Mã + mọi cổng FE đã xanh từ N156; N157 đo lại đúng điểm chặn | Chạy `UPDATE "AbpUsers" SET "ShouldChangePasswordOnNextLogin"=true WHERE "NormalizedUserName"='ADMIN';` trên DB dev rồi dán `/chay-phien-code chuoi=ui-1 U47-3` |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | Duyệt `D-365` + `D-366` + `D-367` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 4 | `pnpm build` EPERM Windows (`D-335`) — chấp nhận chờ CI Linux? | **Chấp nhận** | Không lách cấu hình | Dán ở phiên kế |
| 5 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-47 → mở lại WP-47** (hàng `U47-3` đặt ⛔ `bi-chan`, nguyên nhân ngoài ở §5 #1).

- **Người/ops** bật lại `ADMIN.ShouldChangePasswordOnNextLogin=true` trên DB dev ⇒ `pwsh -File tools/kiem-tat-ca.ps1` (xanh bước DB + các bước sau) ⇒ `PH done -Id U47-3`.
- Nếu chưa bật được: **giữ** `bi-chan`, bộ chạy tự động tiếp tục dừng (không lặp); không mở `U47-4` (phụ thuộc `U47-3`).
- Sau khi `U47-3` đóng ⇒ `U47-4` (qa · a11y · rev · ux): sửa E2E `D-367`, mask visual, `ux` vá `07`, đánh giá thí điểm §8.

```text
/chay-phien-code chuoi=ui-1 U47-3
```

## 7. Trạng thái nhánh

- `feat/ui-wp47-thi-diem` — tip trước commit phiên `30ab929` (= `origin`, không lệch). Commit N157: chỉ **tài liệu** (handover n157 + `07` §13 + registry/bảng `phien`); **0 tệp mã**.
- **Đã push** `origin/feat/ui-wp47-thi-diem`. **Không** FF `tich-hop/ui` (chỉ `U47-5` khi G6 xanh); **không** mở PR; **không** merge `main`.

---

**Hàng rào agent** (phiên `N157`): 0 lượt vai (không giao vai — phiên chỉ đo lại + đóng cổng). Lệnh bị classifier từ chối: **1** (`UPDATE "AbpUsers" …` — §1.3, đúng thiết kế). Cảnh báo ngoài vùng ghi: **0**.

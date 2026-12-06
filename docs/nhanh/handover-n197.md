# Handover N197 — WP-52 / hàng `U52-4` (chuỗi `ui-2`) — XONG: G6 XANH TRÊN CI LINUX, `-DayDu` 27/27 (685 s)

> Phiên `N197` · chuỗi `ui-2` · WP-52 · hàng `U52-4` (`dong-wp`, `ops · ORCH`) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `d96c23a` (mã `e520810`) · ngày 06/12/2026.
> Kết quả: **G6 XANH** theo `D-410` ①(3) + `D-417` — job `cong-15-buoc` attempt 1 của CI run
> `47546869970` (head `e520810`) chạy `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` **27/27 bước, 685 s**;
> `D-421`; **0** mã sản phẩm · **0** ảnh · **0** DB · **0** migration · **0** gói · **0** `ci.yml`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline host | build **0 error / 9 warning** (122 s) · unit **2691/2691** (16 s) · link **PASS** (538 tệp · 1 559 link · 3 414 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi** · postgres + redis up | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` |
| **G6 — phép thử thẩm quyền (CI Linux)** | Run **`47546869970`**, head **`e520810`**, ref `refs/pull/24/merge`, runner **Linux `ubuntu-latest`**, .NET `10.0.404`, Node `v24.22.3`. Job **`cong-15-buoc` attempt 1** chạy `-DayDu`: **27/27 bước ĐẠT, 685 s** (`TONG SO BUOC DAT: 27`). | `gh run view 47546869970`; `artifacts/agents/n196-ci/final/{Evidence.json,gate.log}` |
| Số đo gate | unit **2691/2691** · integration **171/171** · mermaid **214/0** · bất biến DB **25/25** · test cổng **73/73** · E2E **167/167** · probe địa chỉ **17/17** · khách hàng **26/26** · thanh toán **30/30** · đơn sàn **49/49** · bước 16 **2 story × 3/3** (`D-415`) · bước 26 Playwright **8/8** · bước 27 visual **92 passed (4,2 m)** + **27/27 ảnh chuẩn khớp** + **27 ca axe** | `Evidence.json` (`verdict: Passed`, `soBuocDat: 27`, `runAttempt: 1`) + `gate.log` |
| Job CI riêng | `cong-15-buoc` **success** · `openapi-drift` **success** · `e2e-playwright` **failure attempt 1** (SETUP `POST /api/app/warehouse` → 403 `eCommerce:Inventory:0003`, 5 luồng đỏ) → **success attempt 2** (8/8, 42,0 s, cùng head). Trạng thái cuối run: **3/3 job success** | REST API `attempts/1|2/jobs` |
| F6 OPS | `docs/ops/UI-52-deploy.md` thêm **§15** (N197: môi trường, 3 job, số đo `-DayDu`, kết luận trung thực, **xác nhận đường lùi §6**) — vai `ops`; **không** đổi §0–§14 | `docs/ops/UI-52-deploy.md:678-762` |
| Đường lùi | Ảnh: `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` trả **tập 236 ảnh** (bộ Windows mốc trước chuỗi) · `git revert e520810` cho `D-420` (mask + 1 PNG) · `-CheDo Don` + `docker rmi ecommerce-sinh-anh-linux:u52` · DB fixture drop được · **0** DB · **0** migration · **0** gói | Deploy §6 + §15.5 |
| Quyết định | **`D-421`** (DEC, M2, TẠM CHỐT): run `47546869970` là **một** lượt `-DayDu` trọn 27/27 ⇒ G6 xanh, được đóng `U52-4` + FF `tich-hop/ui`; job `e2e-playwright` đỏ attempt 1 là **nợ flake hạ tầng có chủ**, không thuộc `-DayDu`/không phải ghép lượt `D-418`; checker `-Kind decision -Id D-421` **DAT** | `docs/nhanh/decisions.md:449`; `docs/agents/hang-doi-xem-lai.md:16` |
| `07` §13 | Thêm **một dòng** N197 có số đo | `docs/nhanh/07-ke-hoach-trien-khai.md` (dòng cuối bảng §13) |
| Phạm vi git | **0** dòng mã sản phẩm · **0** PNG · **0** migration · **0** gói/lock/`schema.d.ts` · **0** `ci.yml`/branch protection | `git diff --stat d96c23a..HEAD` |

## 2. Chưa xong / cắt giữa

- **`U52-4` không còn việc dở.** Sau khi đóng hàng, chuỗi `ui-2` chỉ còn **2 hàng người**: `U52-n1` (áp bản vá CI step `11b` + required check + một PR chạy thử) và `U52-n2` (ký biên bản GĐ3 + mở/merge PR `tich-hop/ui` → `main`).
- **Nợ flake có chủ** (không chặn đóng hàng theo `D-421`): job `e2e-playwright` **riêng** đỏ attempt 1 với SETUP `POST /api/app/warehouse` → 403 `eCommerce:Inventory:0003` (`MaKhoDaTonTai`); chạy lại attempt 2 xanh 8/8 trên cùng head. Nguyên nhân gốc **chưa chẩn đoán** — chủ: `ops`/`rev` khi có phiên; `D-421` đặt `reviewBefore = release`.
- Nợ có sẵn từ N196 (không đổi): `#7 order/manage/[id]` flaky nhẹ (mép mask `main h1`/bề rộng số đơn) và `#19 report/revenue` còn dùng mask hẹp `main .ui-stat-card__value` — cùng cơ chế lớp B, sửa khi CI tương lai đỏ cùng dấu hiệu.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`, 0 đổi schema. Không chạm DB dev/production (chỉ đọc bằng chứng CI đã có).

## 4. Quyết định mới

- **`D-421`** (DEC, M2, TẠM CHỐT): run `47546869970` (head `e520810`) là **một** lượt `-DayDu` trọn **27/27 exit 0** trên `ubuntu-latest` (`Evidence.json` `Passed`/`27`/`runAttempt=1`; bước 16 đạt `D-415`; bước 26 E2E 8/8; bước 27 `92 passed (4.2m)`/27 ảnh/27 axe) ⇒ **G6 XANH**, được đóng `U52-4` và `git push origin feat/ui-wp52-ci-linux:tich-hop/ui` **chỉ fast-forward**; job `e2e-playwright` đỏ attempt 1 rồi xanh attempt 2 là **job riêng**, **nợ flake hạ tầng có chủ** (`ops`/`rev`), không thuộc `-DayDu`, không phải ghép lượt `D-418` ①(d), không chặn đóng hàng; giữ cấm nới ngưỡng/`ci.yml`/branch protection/merge `main`/`--update`; FF bị từ chối ⇒ dừng, không force/merge. `reviewBefore = release`.

## 5. Nợ / rủi ro

1. **Flake `e2e-playwright` attempt 1** — 403 `Inventory:0003` ở SETUP (trùng mã kho). Chủ: `ops`/`rev`; `D-421` `reviewBefore = release`. Không phải lỗi sản phẩm đã chứng minh (mã nghiệp vụ trùng mã kho), nhưng **chưa** chẩn đoán nguyên nhân lần đỏ đầu.
2. **`#7` flaky** (mép mask `main h1`/số đơn) — chủ `qa` khi có DB tất định; không nới ngưỡng.
3. **`#19` mask hẹp** `.ui-stat-card__value` — nếu CI tương lai đỏ cùng dấu hiệu ⇒ áp `__value-row` + tái sinh hẹp 1 PNG (tiền lệ `D-420`).
4. **Flake hạ tầng runner** (probe `[21] Don san`/`[22] Outbox` từng đỏ ở các run trước) — theo dõi `ops`; không phải sản phẩm.
5. **Hai hàng người** `U52-n1`/`U52-n2` vẫn chờ; không có việc agent nào được làm thay.

**Chờ người:** không có câu hỏi mới cho phiên này; chỉ còn `U52-n1`/`U52-n2` theo kế hoạch chuỗi.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U52-4` → mở `U52-n1` (việc người).**

- `PH next` của chuỗi `ui-2` sẽ trả exit 3: chỉ còn `U52-n1`/`U52-n2` là hàng `nguoi`. Bộ chạy tự động **dừng trước hàng người** và báo; không tự làm thay.
- Nếu người đã làm `U52-n1` (áp bản vá `ci.yml` step `11b` + required check + PR thử xanh) và ghi biên bản ⇒ phiên kế đánh dấu `PH done -Id U52-n1 -Evidence "<biên bản>: duyệt"` rồi mới xét `U52-n2`.
- Giữ nguyên: không nới `0.001`/BR-04/05/08, không `--update` toàn bộ, không sửa `ci.yml`/branch protection, không merge `main`.

```text
Trạng thái phiên: XONG U52-4 → mở U52-n1 (việc người)
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `d96c23a` (mã code `e520810`).
- Commit phiên: **`faeab1e`** (`docs(ui): N197 - WP-52 U52-4 F6 G6 CI 27/27 + D-421`) + commit handover/registry ngay sau (xem `git log -1`).
- Push `origin/feat/ui-wp52-ci-linux`; sau đó **fast-forward** `tich-hop/ui` (từ `f486072`) lên đỉnh nhánh WP khi lệnh push thành công — đúng `D-421`.
- **Không** mở/merge PR trong phiên; PR #24 (`feat/ui-wp52-ci-linux` → `tich-hop/ui`) vẫn mở (PR thử CI, người quản lý).
- **Đường lùi nhánh**: nếu phải trả `tich-hop/ui` về trước FF ⇒ **người** dùng `--force-with-lease` (agent không force); lùi nội dung F6 = `git revert faeab1e` + commit handover tương ứng; **0** mã · **0** ảnh · **0** DB · **0** migration.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, xác minh CI bằng REST API, `07` §13, handover, registry, commit/push/FF |
| `ops` | 1 | 1 | ghi `docs/ops/UI-52-deploy.md` §15; dừng ở trần **30 turn** trước khi trả khối JSON — ORCH đọc lại tệp và xác minh từng số với `Evidence.json`/`gate.log` |
| `decider` | 1 | 1 | `D-421`; lượt đầu dừng ở trần **40 turn** chưa ghi; gửi tiếp (SendMessage) và hoàn tất, checker `-Kind decision -Id D-421` **DAT** |
| ngoài vùng | — | 0 | `git status` chỉ có tệp thuộc vùng `ops`/`decider`/ORCH; không có cảnh báo ghi ngoài vùng cho 2 vai trên |

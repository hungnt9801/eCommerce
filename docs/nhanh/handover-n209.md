# Handover N209 — WP-53 / hàng `W53-5` (chuỗi `gd3-2`) — DỞ DANG: G6 chưa đạt (CI Linux đỏ đúng ca `S8-P10`)

> Phiên `N209` · chuỗi `gd3-2` · WP-53 · hàng `W53-5` (`loai=dong-wp`, bước `F6-G6`) · nhánh `feat/gd3-wp53-doi-mat-khau` ·
> đỉnh trước phiên `5744bea` · ngày 11/12/2026. **0** tệp mã, test hay công cụ đổi trong phiên (chỉ tài liệu + registry) ·
> **0** migration · **chưa** fast-forward `tich-hop/gd3-2`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline | build **0 error**, 9 warning · unit **2719/2719** · link PASS · hook **49/49** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` |
| `ops` — F6 | `docs/ops/WEB-001-deploy.md` (thứ tự triển khai, đường lùi, cookie `Secure`, bốn bước `D-431`, số đo cổng) | commit `723bfe9` + commit đóng phiên |
| `D-431` (1) và (3) | cờ trước `ADMIN\|true`, bật cờ exit 0; `kiem-db.ps1` sau cổng exit 0 | `artifacts/agents/tu-dong/n209-db-truoc.log`, `n209-db-sau.log` |
| G6 trên Windows (**tham khảo**, không thẩm quyền — `D-410`) | worktree sạch tại `723bfe9`: `kiem-tat-ca.ps1 -DayDu` **exit 1**; bước 1–25 xanh (unit 2719 · integration 195 · Vitest 202 · E2E 8 luồng + 19 + `TC-23` 1 + 1); bước 26 so ảnh **29 đỏ / 63 đạt** (ảnh chuẩn Linux + DB sạch) | `artifacts/agents/tu-dong/n209-g6.log` |
| G6 trên CI Linux (`D-447`) | run **`48660648816`** (`workflow_dispatch`, head **`bdbd909`**, attempt 1): `openapi-drift` ✅ · `e2e-playwright` ✅ · `cong-15-buoc` ❌ ở **bước 17** `kiem-e2e.ps1`, đúng một ca `S8-P10` (`PaymentStatus = 0`); bước 1–16 xanh (unit 2719 · integration 195 · bundle 9 route đạt · hiệu năng DataTable 2/2 story 3/3) | `artifacts/agents/n209-ci/` |

Đo lại lúc đóng: hook **49/49**, link PASS. Build và unit không đo lại ở máy dev vì không tệp mã nào đổi; số đo của head `bdbd909` là của run CI trên.

## 2. Chưa xong / cắt giữa

- `W53-5` còn: sửa phép đo `S8-P10` (`D-448`) → một lượt CI trọn xanh → FF `tich-hop/gd3-2`.
- Bước **18 trở đi** của cổng **chưa chạy** trên Linux ở head này ⇒ chưa biết so ảnh trên Linux; `TC-23` trong `cong-15-buoc` chưa đo
  (`D-446`). Job `e2e-playwright` xanh không thay số đo đó.
- Không có stash, không có phần đỏ chưa commit.

## 3. Migration đã áp

**Không có.**

## 4. Quyết định mới

Cả hai **TẠM CHỐT (DEC)**, có dòng trong `docs/agents/hang-doi-xem-lai.md`.

- `D-447` — G6 của `W53-5` lấy bằng **một** lượt `ci.yml` (`workflow_dispatch`) trên nhánh WP; thay vế "trên Windows" của `D-446` ①(1).
- `D-448` — run `48660648816` ghi đỏ; `N210` sửa `tools/kiem-e2e.ps1` theo hạn của `XC-002` (7 s = relay outbox + inbox), có
  negative control, rồi dispatch đúng một lần trên head mới. Không chạy lại head `bdbd909`.
- **0** `D-xx` người chốt.

## 5. Nợ / rủi ro

1. **`S8-P10` đỏ trên Linux** — chủ `ops` (`N210`). Giả thuyết "hạn ~3 s ngắn hơn hai nhịp 2 s" **chưa chứng minh**; chưa loại trừ hẳn việc
   bọc log của WP-53 gây trễ. `D-448` yêu cầu bước chẩn đoán để phân biệt.
2. `docs/ops/WEB-001-deploy.md` §5.2 còn ghi số đo `TC-23` Linux lấy ở lần CI đầu của PR nháp, lệch `D-447` ①(4). Chủ `ops` (`N210`).
3. `main` cũng có lượt đỏ gần đây không do WP-53: run `48347315338` (push 09/12) đỏ ở so ảnh; run `48217480440` (lịch 09/12) đỏ ở probe đơn
   sàn; lượt lịch 10/12 xanh. Lượt CI của `N210` có thể đỏ ở bước sau 17. Chủ ORCH → `decider`.
4. Nợ từ `N208` §5 giữ nguyên (diff vượt trần, `D-444`, `D-445`, P3 của DOCREV/REV, `tools/e2e.ps1` in "8/8", `pnpm build` đỏ trên Windows,
   worktree cũ `eCommerce-g6-n124`).
5. Chưa có máy chặn hai vế fast-forward của `D-447` ①(5) (chỉ `docs/**`, `agents/state/**`, `artifacts/agents/**` sau head đã đo). Chủ `ops`.

**Chờ người:** không có câu chặn. Nên xem `D-447`, `D-448`. Sau khi `W53-5` đóng: mở PR nháp `tich-hop/gd3-2` → `main` (`D-424` ⑤).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-53 → mở lại `W53-5`.**

- `ops`: sửa `tools/kiem-e2e.ps1` đúng `D-448` (hằng 7 s dùng chung `S8-P10`/`S8-P14`, chờ theo đồng hồ, in thời gian thật, chẩn đoán); một commit riêng.
- ORCH: negative control (`'2'` → `'9'` đỏ → xanh), một lượt `kiem-e2e.ps1` máy dev, push, dispatch `ci.yml` **một lần** (`D-447` ①(2)–(5)).
  Không chạy `-DayDu` trên Windows (mất ~35 phút, đỏ tất yếu ở so ảnh).

```text
Trạng thái phiên: DỞ DANG WP-53 → mở lại W53-5.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/gd3-wp53-doi-mat-khau`; head đã đo CI `bdbd909`; commit đóng phiên nằm ngay trên đó (chỉ `docs/**`, `agents/state/**`).
- **Không** mở PR, **không** FF `tich-hop/gd3-2`, không dispatch lại.

**Hàng rào agent**

| Vai | Lượt | Ghi chú |
|---|---:|---|
| `ops` | 2 | tài liệu triển khai; điền số đo cổng |
| `decider` | 2 | `D-447`, `D-448` |

Ghi ngoài vùng: **0**; không có cảnh báo mới trong `artifacts/agents/canh-bao.jsonl`. Hạn mức: chưa đo.

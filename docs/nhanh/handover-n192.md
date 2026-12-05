# Handover N192 — WP-52 / hàng `U52-4` (chuỗi `ui-2`) — DỞ DANG (G6 chưa xanh)

> Phiên `N192` · chuỗi `ui-2` · WP-52 · hàng `U52-4` (`dong-wp`: F6 OPS + G6) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `030d683` · ngày 05/12/2026.
> Kết quả: **F6 XONG** (deploy doc §12 + `07` §13 + đường lùi). **G6 CHƯA XANH**: container `u52-sinh-anh`
> bước **1–15 XANH**, bước **16 ĐỎ** do max spike trên Docker Desktop (máy host bận) ⇒ **`PH blocked`**,
> **chưa** fast-forward `tich-hop/ui`. Số thẩm quyền là **CI Linux `U52-n1`** (`D-410` ①(2)).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline phiên (host) | build **0 error / 9 warning** (146 s) · unit **2691/2691** (12 s) · link **PASS** (523 tệp · 1 558 link · 3 370 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` |
| **F6 `ops`** — deploy doc | `docs/ops/UI-52-deploy.md` **§12 (N192)**: môi trường đo, điều kiện `.next` build ngay trước cổng (`D-361` ①(5)), bảng số đo bước 1–16, kết luận trung thực, đường lùi §12.6 (ảnh · image/container · DB fixture · revert commit). `07` §13 **một dòng**. Không đổi ngưỡng, không sửa `ci.yml`, không đụng mã sản phẩm | `docs/ops/UI-52-deploy.md` §12; `docs/nhanh/07-ke-hoach-trien-khai.md` §13 |
| **G6 lượt 1** | Dừng **bước 12 `exit 2`**: `.next` cũ hơn mã nguồn vừa đồng bộ (`mtime(BUILD_ID) < mtime` app/components/lib + `packages/ui/src` + `pnpm-lock.yaml`) — đúng `D-361` ①(5). Chạy lại `pnpm build` trong container: **exit 0**, `BUILD_ID` `04:44Z` | `/work/.logs/n192-g6.log` (lượt 1, 04:39–04:43) |
| **G6 lượt 2 — bước 1–15 XANH** | dọn · build **0 lỗi** (169,5 s) · unit **2691/2691** (10,6 s) · integration **171/171** (22,8 s) · mermaid **214/0** · cổng tài liệu WP-52 **XANH** · typecheck **0 lỗi** · lint **0 error / 1 warning** · contrast tối **28/28** · storybook (20,3 s) · i18n **1661 = 1661** · bundle **9/9 < 204 800 B** (max `inventory/bill` **200 007 B**) · gen:api **0 diff** · DB **25/25** · test-cổng **63/63** (344,4 s) | `/work/.logs/n192-g6.log` (lượt 2, 04:45:30–04:55:49) |
| **G6 bước 16 — ĐỎ** | `patterns-datatable--rows-1000` median **16,70** · **max 32,90** · p95 17,20 (122 frame) · `templates-crud-danhsach--rows-1000` median 16,70 · max 21,40 · p95 18,70 (122 frame) ⇒ **exit 1**. Đo lặp 4 lượt perf riêng: median chủ yếu **16,70**, max spike **27,70–219,20 ms** khi host bận | `tools/kiem-hieu-nang-datatable.ps1`; `/work/.logs/n192-g6.log`; bảng §12.4 |
| Phạm vi git | **0 `.cs` · 0 migration · 0 gói · 0 lock · 0 `ci.yml` · 0 `schema.d.ts` · 0 ảnh baseline đổi**; chỉ `docs/ops/UI-52-deploy.md`, `docs/nhanh/07-ke-hoach-trien-khai.md`, handover, state | `git diff --stat` |

## 2. Chưa xong / cắt giữa

- **G6 `-DayDu` chưa có lượt `exit 0`.** Bước 1–15 xanh; **bước 16 đỏ** do **max spike** trên Docker Desktop
  (máy host đang chạy nhiều trình duyệt; 4 vCPU chia sẻ; RAM trống ~2 GB). Đây **chưa** phải kết luận về sản
  phẩm: `D-410` ①(2) quy ước số container Docker Desktop **không thẩm quyền** cho hiệu năng; **số thẩm quyền là
  CI Linux `ubuntu-latest` máy rảnh ở `U52-n1` (2 lượt)**.
- **E2E + visual không chạy trong lượt cổng N192** (cổng dừng ở bước 16). Ở **cùng mã code** (`dc90bb4`),
  N191 đã đo E2E **8/8 × 2 lượt** (DB sạch) và visual route **92/92** + **236/236 PNG byte-identical**;
  N192 **không** tuyên bố lại các số đó là của mình.
- **Không** còn việc sản phẩm của `U52-4`: chỉ còn **G6 xanh** (trên CI Linux hoặc container khi máy rảnh)
  rồi **fast-forward** `tich-hop/ui` (`M3`, `D-410` ⑥(5)).

## 3. Migration đã áp

**Không có.** 0 `.cs`, 0 migration. DB `ecommerce_u52_n192` (tạo mới, **144 bảng**, **66** migration sau
`DbMigrator`) và Redis **db10** (đo `DBSIZE = 0` trước lượt) chỉ là **fixture** của lượt đo, **không** dữ liệu
thật; không `DROP DATABASE`, không `FLUSHALL`, không đụng DB dev/production.

## 4. Quyết định mới

- **0 `D-xx` mới** trong phiên. Áp `D-410` (G6 chỉ Linux; perf Docker Desktop không thẩm quyền; không FF khi
  G6 chưa xanh), `D-414` (BR-08 median ≤ 16,7 + max ≤ 25; không nới ngưỡng), `D-413` (route 0 ảnh đổi).
- `check-agent-artifact -Kind decision` không có dòng mới cần kiểm trong phiên này.

## 5. Nợ / rủi ro

1. **Max ≤ 25 nhạy nhiễu máy** (rev **N191-P2-1**, không chặn): một spike scheduler/GC làm đỏ dù median đúng.
   **Không nới ngưỡng**; quy ước **CI Linux máy rảnh** là thẩm quyền (`D-410` ①(2)); chủ `U52-n1`/CI.
2. **Container Docker Desktop** không kết luận được perf khi host bận — ghi trung thực, **không** coi là xanh.
   Muốn có lượt container xanh trọn: chạy lại khi máy rảnh (đóng trình duyệt/tác vụ nặng) hoặc dùng CI.
3. **E2E/visual** của mã cuối đã đo ở N191 (8/8 ×2 · 92/92); CI `U52-n1` sẽ chạy lại — không cần chạy tay thêm
   trừ khi muốn xác nhận trong container.
4. **Y1 local** (host): 2 launcher gitignored làm `test-cong-kiem` 63/64; **container `N192` test-cổng 63/63** —
   không phải nợ sản phẩm (`D-339`).
5. **`U52-n1`** (người: CI Linux + required check) và **`U52-n2`** (ký GĐ3 + PR gộp `tich-hop/ui → main`,
   `D-407`) vẫn mở. Không có câu hỏi mới cần người trả lời trong phiên này.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-52 (hàng `U52-4`) → mở lại `U52-4` khi G6 có lượt xanh; trước đó người chạy `U52-n1`.**

- Ưu tiên **`U52-n1`** (CI Linux `ubuntu-latest`, 2 lượt) — số **thẩm quyền** cho bundle + perf + visual.
  Bundle đã **9/9 < 204 800 B** trong container (max **200 007 B**); perf median **16,70** nhưng max spike khi
  máy bận ⇒ CI máy rảnh mới kết luận.
- Nếu chạy lại container: đóng bớt tác vụ nặng trên host, giữ DB sạch + Redis trống (dùng DB/db mới), và
  **build `.next` NGAY trước cổng** (`D-361` ①(5)) — nếu không cổng dừng ở bước 12 `exit 2`.
- **G6 xanh** ⇒ `git push origin feat/ui-wp52-ci-linux:tich-hop/ui` (chỉ fast-forward; bị từ chối ⇒ `PH dodang`,
  không force/merge). **G6 chưa xanh** ⇒ giữ `PH blocked`, **không** FF (`D-410` ⑥(5)).
- **Không** nới `16,7`/`25`/`204 800`; **không** bỏ/tắt bước; **không** sửa `ci.yml`/branch protection.

```text
Đọc `docs/nhanh/README.md`, `docs/nhanh/decisions.md`, `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-52
và handover `docs/nhanh/handover-n192.md`. Chạy baseline 6 lệnh ở `docs/nhanh/08-session-protocol.md` §4, ghi số.
Phiên N192 **dừng giữa** WP-52 (hàng `U52-4`): làm tiếp **đúng phần còn lại** ghi ở handover §2 — chạy G6
`-DayDu` trong Linux khi máy rảnh/CI, **không** làm lại phần đã xong, **không** mở rộng phạm vi. G6 xanh mới
fast-forward `tich-hop/ui`; chưa xanh thì giữ `PH blocked`. Kết thúc bằng đo lại + cập nhật handover.
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `030d683`; **3 tệp tài liệu** của `N192`
  (`docs/ops/UI-52-deploy.md` §12 · `docs/nhanh/07-ke-hoach-trien-khai.md` §13 · `docs/nhanh/handover-n192.md`).
  Commit SHA N192: **sẽ điền sau commit** (khuôn N191 dí SHA bằng commit riêng).
- Đã **push** nhánh WP: **có** (sau commit).
- **Chưa** đưa vào `tich-hop/ui` (G6 chưa xanh — `D-410` ⑥(5)); **chưa** có PR (PR gộp mở ở `U52-n2`, `D-407`).
- **Đường lùi**: `git revert` các commit docs N192; **0** DB · **0** migration · **0** gói · **0** ảnh baseline đổi.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline host, F6 deploy doc + `07` §13, chạy G6 container 2 lượt + 4 lượt perf, commit/push, handover |
| `ops` | 0 | 0 | không có thay đổi `tools/**`/`ci.yml` trong phiên; tài liệu `docs/ops` do ORCH viết (ngoài `/doc-gate`) |

Không có subagent nào bị chặn vùng ghi; `git status` chỉ có tệp tài liệu của ORCH + state registry.

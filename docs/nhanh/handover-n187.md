# Handover N187 — WP-52 / hàng `U52-b1` (chuỗi `ui-2`, U1 thiết kế) — XONG

> Phiên `N187` · chuỗi `ui-2` · WP-52 · hàng `U52-b1` (`arch · ux · docrev · decider`) · nhánh `feat/ui-wp52-ci-linux`
> (đỉnh trước phiên `06b401f`) · ngày 04/12/2026.
> Kết quả: **phân tích nợ bundle + đặc tả `docs/ui/12-bundle.md` + `D-412`**; `DOCREV DOC-OK` **P1=P2=P3=0**.
> **0 dòng mã sản phẩm, 0 migration, 0 gói, 0 đổi `schema.d.ts`/`ci.yml`.** Danh sách ảnh dự kiến đổi = **RỖNG**.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline phiên (WP thuần tài liệu — 0 tệp code) | link **PASS** — 518 tệp `.md`, 1553 link, 3316 backtick, 0 chết · mermaid **214 khối/0 lỗi** · hooks **49/49** · build/test **bỏ qua có lý do** "WP thuần tài liệu" | `pwsh -File tools/kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` · `node --test .claude/hooks/test/hooks.test.mjs` |
| Điều kiện vào | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` **exit 0** (07 ghi "Không có tài liệu feature") | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` |
| `arch` — phân tích gốc | `docs/inbox/UI-52-bundle-analysis.md` (**277 dòng**, 8 mục): hai barrel `@ecommerce/ui` = **186 528 B / 58,8 %** First Load 9 route; `index.ts` **582 dòng** + mỗi component import CSS ⇒ module không dùng vẫn vào graph; `radix-ui` index meta `import * as` (21 tệp) kéo toàn bộ Radix. Cập nhật `docs/ui/01-kien-truc-ui.md` **§8.1 (+21 dòng)** — luật B1–B5. | số CI run `47340026603` + `.next` cục bộ + `artifacts/agents/n187-bundle-modules.json` (179 module, gitignored) |
| `decider` — `D-412` | Chốt `AQ1`–`AQ3`: **không** thêm analyzer/devDependency; eager hotkey/trigger/`Kbd` + lazy `Dialog`+body; lazy `ColumnChooser` có điều kiện 0 lệch ảnh; nếu U52-b3 vẫn >200 KiB ⇒ dừng, `U52-4 = PH blocked`, trình người ngoại lệ có thời hạn; luật B1–B5 ràng buộc từ U52-b2 | `docs/nhanh/decisions.md` dòng `D-412` · checker **DAT** exit 0 |
| `ux` — đặc tả | `docs/ui/12-bundle.md` (**451 dòng**, khung 7 mục + truy vết/rủi ro; **12 BR** `BR-01…BR-12`, mỗi BR có **Kiểm**); §7 ảnh dự kiến đổi **`[]`**. Đồng bộ `docs/ui/07-shell-thi-diem.md` §3.4 (+7/−2, không đổi BR-05/BR-16/BR-18); `docs/ui/README.md` +2 hàng (11, 12). | `git diff --stat`; link/mermaid PASS |
| `docrev` — kiểm | Vòng 1 **DOC-CHANGES** (1 P1 / 2 P2 / 8 P3): P1 = barrel lọt qua `apps/admin-web/lib/format.ts` + `lib/theme.ts` (36 tệp dùng `@/lib/format`, 7/9 route); P2 = entry kebab-case vs thư mục PascalCase, `packages/api-client/schema.d.ts` sai đường dẫn. Vòng 2 sau khi `ux` sửa: **`VERDICT: DOC-OK` — P1=0, P2=0, P3=0**. Biên bản: `docs/reviews/UI-52-bundle-docreview.md`. | `check-agent-artifact.ps1 -Kind docreview` **DAT** exit 0 |
| Số CI Linux thẩm quyền | 9 route **317 494–322 489 B** > 204 800 B: product/item 317494 · inventory/bill 322489 · order/manage 319382 · customer/list 317936 · pos/bill/list 319993 · promotion 319591 · notifications/queue 321385 · notifications/batches 320905 · notifications/templates 319916 | `D-411` ② · `artifacts/ci/47340026603/.../gate.log:83-91` |
| Ước lượng sau tối ưu | **7/9 route dự kiến < 200 KiB**; `notifications/queue` ~200,4 KiB, `inventory/bill` ~202,6 KiB (khoảng bất đối xứng ≈ −5/+8 KiB). Số thật đo ở U52-b2/U52-b3, **không** thay bằng ước tính. | `docs/ui/12-bundle.md` §3.6 |
| Phạm vi | **0 `.cs` · 0 mã FE · 0 `package.json`/`pnpm-lock.yaml`/`ci.yml` · 0 migration · 0 `schema.d.ts` · 0 PNG** | `git status --porcelain`; `git diff --stat` (chỉ docs/state) |

## 2. Chưa xong / cắt giữa

- **Không có** việc dở của `U52-b1`; không có tệp mã sửa dở.
- Hàng `U52-4` vẫn giữ trạng thái từ N186 (G6 chưa xanh ⇒ `PH blocked`, chưa FF `tich-hop/ui`); **không thuộc phạm vi N187** — chuỗi đi tiếp `U52-b2` theo `D-411` ③.
- `AQ3` **không** phải câu mở của U52-b1: là **điều kiện chuyển người** ở U52-b3 nếu sau mọi đòn đảo ngược được vẫn > 200 KiB (`D-412` ①(4), BR-11).

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`, không chạm DB/Redis. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-412`** — **TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2, phiên N187)**:
  ① **Không** thêm `@next/bundle-analyzer` hay dev-dependency nào (số CI + manifest + bản đồ 179 module đã đủ; thêm sau này phải có `D-xx` mới).
  ② `AQ1` — eager listener `Ctrl/Cmd+K` + trigger Topbar + `Kbd`; **lazy** `Dialog`+body `cmdk`; hotkey phản hồi ngay; ca a11y/focus/hotkey/ảnh đỏ ⇒ trả `Dialog` eager.
  ③ `AQ2` — **chỉ thử** lazy `ColumnChooser` ở U52-b2 sau khi (A)+(B) xanh; ảnh Linux **92/92 không `--update`** + `git status __screenshots__/` rỗng thì giữ; 1 px lệch ⇒ bỏ đòn lazy, giữ entry con (+2,75 KB), không hỏi lại.
  ④ `AQ3` — nếu U52-b3 vẫn > 200 KiB: **dừng**, `U52-4 = PH blocked`, trình người chọn **ngoại lệ có thời hạn** (mở merge `main`, chặn release); **không** đổi shell/BR-07/BR-18, không nâng ngưỡng, không re-baseline.
  ⑤ Luật `B1–B5` của `01` §8.1 ràng buộc từ U52-b2; chỉ đổi đường import + điểm nạp, không đổi `data-testid`/URL/hành vi/API/DB.
  ⑥ Đỏ khi vi phạm: còn `from "@ecommerce/ui"` trong `apps/admin-web` (mốc N187: **96** dòng) hoặc `from "radix-ui"` trong `packages/ui/src` (**21** tệp); đổi `sideEffects`; thêm gói/analyzer; nới `NguongByte`/`NganSachByte`/`maxDiffPixelRatio`; `--update` ảnh; tuyên bố đạt 200 KiB khi chưa có số U52-b3; agent sửa `ci.yml`/branch protection/merge `main`.
  - `④ Lùi:` revert commit U52-b2/U52-b3 theo hàng, hoặc `git checkout <commit trước U52-b2> -- packages/ui/package.json packages/ui/src apps/admin-web`; tắt từng đòn (bỏ `dynamic()`, bỏ entry con, trả `radix-ui/<primitive>` → `radix-ui`); baseline ảnh không đổi nên không sinh lại; 0 DB/0 migration/0 gói.
  - `⑤ Xem lại trước:` U52-b2 (đo lại) · U52-b3 (Linux + ảnh) · U52-4/G6 · merge `main` (người) · release (ngoại lệ AQ3 nếu có).
  - Checker: `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-412` → **DAT** exit 0. Hàng đợi: `docs/agents/hang-doi-xem-lai.md` dòng `D-412`.

## 5. Nợ / rủi ro

1. **Ước tính chưa phải số đo:** 7/9 route dự kiến đạt; `notifications/queue` (~200,4 KiB) và `inventory/bill` (~202,6 KiB) sát/trên ngưỡng. Chủ: `ds`/`fe` (U52-b2) đo lại, `qa`/`rev` (U52-b3) xác nhận Linux.
2. **Nợ bundle vẫn chặn merge** (từ N186): 9/9 route > 200 KiB. Chủ: WP-52 (U52-b2/b3). `U52-4` chỉ FF `tich-hop/ui` khi G6 xanh (`M3`, `D-410` ⑥(5)).
3. **p95 DataTable** vẫn "chưa kết luận" trên CI Linux (`D-410` ①(2)); nếu U52-b3 đỏ ⇒ sửa trong U52-b2 (`D-411` ④), không đổi 16,7 ms.
4. **`ColumnChooser` lazy có điều kiện ảnh** — rủi ro R6/R7 của đặc tả; 1 px lệch ⇒ bỏ đòn lazy, không `--update`.
5. **Testplan dùng nhãn `BUNDLE-BR-xx`** để không trùng dải `BR-01…BR-15` của `UI-52-testplan.md` (U52-3); QA phải ghi bảng byte 9 route dưới nhãn đó.
6. **Môi trường còn chạy** (từ N186): container `u52-sinh-anh`, image 5,1 GB, DB `ecommerce_u52_n185/n186` — dọn khi đóng chuỗi.
7. **Không có câu chờ người ngay bây giờ.** `AQ3` chỉ thành câu hỏi nếu U52-b3 vẫn vượt ngưỡng.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG hàng `U52-b1` → mở hàng `U52-b2`** (chuỗi `ui-2`, WP-52, bước U2 dựng).

- Đọc `docs/ui/12-bundle.md` + `docs/inbox/UI-52-bundle-analysis.md` + `D-412`; làm đúng phạm vi `U52-b2` (`ds · fe`): thêm `exports` con cho `packages/ui`, cấm barrel trong `apps/admin-web`, đổi Radix sang subpath, lazy `Dialog`/`ColumnChooser`/`Timeline`/`Select` theo điều kiện; **không** đổi `data-testid`/URL/hành vi/API/DB.
- Đo trong **container Linux** bằng `tools/kiem-ngan-sach-bundle.ps1`; 9/9 route mục tiêu < 204800 B; ảnh Linux **92/92** không `--update`, `git status __screenshots__/` rỗng.
- Nếu sau mọi đòn vẫn > 200 KiB ⇒ dừng, ghi số thật, `PH blocked`, trình người ngoại lệ có thời hạn (`D-412` ①(4)).

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `06b401f`. Commit đóng phiên N187 (đặc tả + phân tích + `D-412` + docreview + handover + state) nằm **trên** `06b401f` — SHA thực: `git log -1`.
- **Đã push** nhánh WP (SHA thực: `git log -1`). **Chưa** đưa vào `tich-hop/ui` (G6 chưa xanh). **Chưa** có PR (PR gộp mở ở `U52-n2` theo `D-407`).

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `arch` | 1 (chạm trần 30 lượt, resume 1) | 0 | 62 tool-use; ghi `docs/inbox/UI-52-bundle-analysis.md` + `docs/ui/01-kien-truc-ui.md` §8.1; 0 tệp ngoài vùng |
| `decider` | 1 | 0 | `D-412`; checker DAT; 2 tệp đúng vùng (`decisions.md`, `hang-doi-xem-lai.md`) |
| `ux` | 1 + 1 resume (sửa DOCREV vòng 1) | 0 | `docs/ui/12-bundle.md` (451 dòng, 12 BR), `07-shell-thi-diem.md` §3.4, `README.md` +2 hàng; 0 tệp ngoài vùng |
| `docrev` | 2 (vòng 1 DOC-CHANGES, vòng 2 DOC-OK) | 0 | 2 cảnh báo hook "thiếu khoá JSON `doc`" ở vòng 1 (hand-back vẫn đủ nội dung; vòng 2 có `doc`); biên bản `UI-52-bundle-docreview.md` |
| **ORCH** | — | **0** | baseline, chạy lại toàn bộ checker/probe/link/mermaid, handover, commit/push |

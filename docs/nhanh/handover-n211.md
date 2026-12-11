# Handover N211 — WP-53 / hàng `W53-5` (chuỗi `gd3-2`) — XONG: G6 đạt trên CI Linux, đóng WP-53

> Phiên `N211` · chuỗi `gd3-2` · WP-53 · hàng `W53-5` (`loai=dong-wp`, bước `F6-G6`) · nhánh `feat/gd3-wp53-doi-mat-khau` ·
> đỉnh trước phiên `212d402` · ngày 11/12/2026. **0** mã sản phẩm · 1 tệp test + 1 ảnh chuẩn · **0** migration.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline | build **0 error**, 9 warning · unit **2719/2719** · link PASS · hook **49/49** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` |
| Tái hiện ảnh `#20` trong container chuẩn | đỏ **1357 px**, trùng đúng CI run `48666447484`; vùng khác chỉ ở nhóm phải hàng lọc (x1070–1342, y160–195) | `artifacts/agents/n211-ve/` |
| Đối chứng nhân quả (chỉ DB thử `ecommerce_u52`) | ngày ảnh tồn `2026-12-05` xanh (mask ngày 83 px) · `2026-12-11` đỏ 1357 px (mask 76 px, nút `Xem` lệch 7 px) | `artifacts/agents/n211-ve/doi-chung-ngay.log` |
| Sửa test-only (`D-450`) | `tabular-nums` cho `main form b` + `toHaveCount(1)` ở ca `#20`; sinh lại đúng 1 PNG; 4 mask giữ nguyên | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`, commit `74245c8` |
| Tiêu chí xanh/đỏ (`D-451`) | 3 ngày `2026-12-11` · `2026-12-25` · `2027-02-28` đều passed · đối chứng âm (bỏ `style`, `2026-12-11`) đỏ **1746 px** → khôi phục xanh | `artifacts/agents/n211-ve/qa2/` |
| FE | `typecheck` exit 0 · `lint` exit 0 (0 error, 1 warning có sẵn ở `e2e/tests/08-xuat-csv.spec.ts:3`) | `pnpm --filter @ecommerce/admin-web typecheck` / `lint` |
| **G6** trên CI Linux (`D-447` ①(2), dispatch **một** lần) | run **`48679069386`**, head **`69fafde`**, attempt 1: `openapi-drift` ✅ · `e2e-playwright` ✅ · `cong-15-buoc` ✅ · `Evidence.json` `verdict = Passed`, **27/27** bước, không bước bỏ qua | `artifacts/agents/n211-ci/` |
| Số đo trong lượt G6 | unit 2719/2719 · integration 195/195 · cổng kiểm 76/76 · E2E HTML 167/167 · 8/8 luồng · so ảnh 92 đạt (27/27 ảnh + 27 axe) · `S8-P10` 3,3 s, `S8-P14` 3,8 s (hạn 7 s) · `TC-23` `luot-1` 1 + `luot-2` 1 passed | `gate.log`, `e2e.log`, `e2e-playwright-run.log` |
| Tài liệu triển khai | `docs/ops/WEB-001-deploy.md`: G6 đạt, sửa §5.2/§6 theo `D-447`, thêm §4.3 đường lùi commit test-only | vai `ops` |

`TC-23` Linux đã có số đo cho đúng head `69fafde` (`D-446` ①(2)(3)): mã đẩy vào `tich-hop/gd3-2` trùng head này, các commit sau chỉ
chạm `docs/**`, `agents/state/**` (`D-447` ①(5)).

**Nguyên nhân ảnh `#20`:** dòng "Ngày chụp:" canh phải, bề rộng theo glyph của ngày (chữ số không đều). Ảnh chuẩn chụp ngày 05–06/12,
sang ngày có nhiều chữ số 1 thì hẹp đi 7 px và đẩy cả nhóm nút. Không phải hồi quy WP-53. Giả thuyết "tồn đang tạm giữ" của `D-449` bị
đo bác.

## 2. Chưa xong / cắt giữa

Không có. Không stash, không phần đỏ.

## 3. Migration đã áp

**Không có** (DB dev `ecommerce` không bị chạm; chỉ DB thử vứt đi `ecommerce_u52`). Redis dev đã `FLUSHALL` một lần theo
`docs/ops/UI-52-deploy.md` §3.

## 4. Quyết định mới

- `D-450` — **TẠM CHỐT (DEC)**: sửa ảnh `#20` bằng chữ số đều bề rộng, không ép `width`, không mask thêm.
- `D-451` — **TẠM CHỐT (DEC)**: đổi ngày đối chứng âm sang `2026-12-11`, cho phép `--update-snapshots=all` kèm `-g` đúng một ca.
- `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` đạt (159 dòng).
- **0** `D-xx` người chốt.

## 5. Nợ / rủi ro

1. `docs/tests/WEB-001-testplan.md` còn hai chỗ ghi `TC-23` Linux "chưa đo" (dòng 142, 178) — chủ `qa`, hạn **trước merge `main`**
   (`D-447` ①(4)); số đo: run `48679069386`, `luot-1` 1 + `luot-2` 1 passed.
2. Ảnh route vẫn phụ thuộc ngày và dữ liệu DB (`U42-4` / `U51-4`): ca khác có chữ ngày không đều bề rộng có thể đỏ khi sang ngày — chủ WP UI sau.
3. `docs/ops/UI-52-deploy.md` §5.1 chưa ghi rằng `--update-snapshots` mặc định không ghi đè khi lệch còn dưới ngưỡng — chủ `ops`.
4. `PR` nháp `tich-hop/gd3-2` → `main` (cầu dao CI, `D-424` ⑤) là việc người; sau `W53-5` là hạn của việc này.
5. `D-447`…`D-451` ghi "xem lại trước: FF `W53-5`" (và `dong-wp` WP-19): FF đã làm theo M3 khi G6 xanh, người **chưa** xem các dòng này.
6. Nợ của `N210` §5 mục 2–4 còn nguyên (`test-cong-kiem` trên máy dev, `XC-002` dòng 93, nợ `N209`).

**Chờ người** (không chặn):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy trên nhánh tích hợp (`bang-phien-gd3-2.md` mục 2)? | **Có** — cầu dao CI của M3 | chuỗi chạy tiếp `W19-0` | tự mở PR nháp trên GitHub |
| 2 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? (sửa `ci.yml` là việc người) | **Có** — phiên này mất gần một vòng dựng container chỉ để lấy ảnh diff | tái hiện bằng container | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-53 → mở WP-19.**

- Hàng `W19-0` (cổng tài liệu `ADDR-003`): `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-2 next`.
- Nhánh WP-19 cắt từ đỉnh `origin/tich-hop/gd3-2` (đã chứa WP-53).

```text
Trạng thái phiên: XONG WP-53 → mở WP-19.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp53-doi-mat-khau`: head đã đo CI `69fafde`; các commit sau chỉ chạm `docs/**`, `agents/state/**`. Đã push.
- `tich-hop/gd3-2`: fast-forward tới đỉnh nhánh WP (nguồn sự thật `git log -1 origin/tich-hop/gd3-2`).
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt | Ghi chú |
|---|---:|---|
| `ops` | 3 | tái hiện `#20`, đối chứng ngày, tài liệu triển khai; một lượt bị hook báo thiếu khối JSON cuối |
| `decider` | 2 | `D-450`, `D-451` |
| `qa` | 2 | lượt đầu dừng đúng luật khi đối chứng âm không đỏ, lượt hai đạt |

Tệp theo dõi bởi git bị ghi ngoài vùng: **0**. `ops` và `qa` có ghi tệp phụ/log vào `artifacts/agents/n211-ve/` (gitignored) bằng shell,
ngoài vùng của vai. Hạn mức: chưa đo.

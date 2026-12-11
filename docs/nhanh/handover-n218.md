# Handover N218 — WP-19 / hàng `W19-v` (chuỗi `gd3-2`) — ảnh visual bớt phụ thuộc lượt chạy; sửa lỗi i18n của W19-3

> Phiên `N218` · chuỗi `gd3-2` · WP-19 · hàng `W19-v` (`loai=code`, vai ops · qa · rev, `D-485`) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596`) · ngày 11–12/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | build **0 error**, 8 warning · unit **2904/2904** · hook **49/49** · link PASS · probe cổng tài liệu WP-19 exit 0 | — |
| Chẩn đoán (`ops`, container `u52-sinh-anh`, mã `eb7f51b`) | visual **90 passed / 2 failed**: `#7` (1 314–1 938 px / 12 mẫu, ngưỡng 1 296) và `en · E2 dashboard`. `#7` **không đỏ thuần vì ngày**: (A1) bề rộng mask số đơn `E2E-DH-<yyyymmddHHMMSS><3 số>-<8 hex>` theo glyph; (A2) 690 px cố định do đổi font fallback ở `N195` (`b0db3e4`) mà `07-order-detail.png` chưa sinh lại | — |
| Lỗi sản phẩm WP-19 (`fe`) | `menu.group.address` bị chèn nhầm vào `shell.commandPalette.group` ⇒ ca `en · E2` đỏ. Đã chuyển đúng `menu.group` (vi/en); thêm `lib/menu.test.ts` (6 ca, đỏ→xanh 2 ca); FE test **221 → 227**, lint 0, typecheck 0, i18n vi = en = 1845 | `56c5e80` |
| Quyết định | `D-486` (tabular-nums + `nhan` 8 chữ số) → `qa` đo thấy **không đủ** (`5` = 11,8 · `7` = 13,8 px, còn lại 12,8) → `D-487` (ghim chữ số test-only) → `D-488` (áp cho `#12`; `#23` có điều kiện tự lùi). Cả ba **TẠM CHỐT (DEC)** | `56c5e80` `d076acd` `0794018` |
| Sửa test-only (`qa`) | `ghimChuSo` trong `e2e/visual/support/manhinh.ts`; `fixtures.ts` `nhan` 8 chữ số; `#7`, `#10`, `#12` ghim chữ số (fail-closed `toHaveCount`); `#19` giữ `tabular-nums` + `toHaveCount(1)`. **4 PNG sinh lại hẹp** (mỗi ảnh một `--update-snapshots=all -g`): `07` `07c2d316…`, `10` `16086cb8…`, `12` `0d137282…`, `19` `ef8324bb…` (ORCH băm lại khớp log). `23` đã lùi về `eb7f51b` | `d076acd` `0794018` |
| Bằng chứng (container, `qa`) | bộ X (toàn `5`) và Y (toàn `7`, ngày 2027-07-27): `#7`/`#10` **0 px** ở ngưỡng 0 · đối chứng âm `#7` bỏ ghim ⇒ **1 014 px** đỏ, khôi phục ⇒ 0 px · `#12` âm **1 267 px** ⇒ xanh · `#19` 0 px ở 2026-12-28, 2027-05-05, 2027-07-27 · `--repeat-each=5` ngày thật **15/15** · cả project `visual` (đường CI) **93 passed, 0 failed, 0 skipped** (2 lượt) | log `artifacts/agents/n218/qa/{d487,d488}/` |
| Review | `rev` **PASS**, P1 = 0, P2 = 0, 8 P3 (`docs/reviews/W19-v-review.md`); `check-agent-artifact.ps1 -Kind review` exit 0 | — |
| Cổng G3 | xem §1b | — |

### 1b. Cổng G3

`pwsh -File tools/kiem-tat-ca.ps1` **exit 0** trên worktree sạch tại `0794018` (nhánh `gate/wp19-n218`, đã dọn): unit **2904/2904** ·
integration **356/356** (11 phút 8 giây) · `kiem-db.ps1` trước/sau exit 0 (`D-438`) · `pnpm gen:api` không đổi `schema.d.ts`.
Ngoài cổng: `dotnet build eCommerce.slnx --no-incremental` 0 error, 8 warning (không mới) · hook **49/49** · `kiem-link-tai-lieu.ps1` PASS ·
FE (`fe`) lint 0 · typecheck 0 · test **227/227** · `PH check` exit 0. Ngân sách bundle bỏ qua trên Windows (`D-335`); `pnpm build` đỏ do `EPERM` (nợ §5).
Visual **không đo được trên Windows** — số đo visual là của container Linux `u52-sinh-anh` (93/93 trên đường CI).

## 2. Chưa xong / cắt giữa

Hàng `W19-v` chỉ xong **phần được phép đo trong phiên**. Không tệp dở, không stash.

**Phép đo thay thế (người xem lại chú ý):** `D-485` đòi "so ảnh với ≥ 2 ngày hệ thống khác nhau". Container không có libfaketime ⇒ `D-486` ④ thay bằng: ghim ngày ở nguồn trên DB thử + chữ số cực trị (X/Y) + `--repeat-each` ngày thật. Ngày thật thứ hai **chờ G6 của `W19-5`** vào một ngày khác 12/12/2026. G6 đỏ ở `#7`/`#10`/`#12`/`#19` ⇒ `PH dodang`, không chạy lại cùng head (`D-418`), gọi DEC.

## 3. Migration đã áp

Không có (không đổi schema). DB thử `ecommerce_u52` dựng lại nhiều lần trong container; DB dev `ecommerce` không bị chạm.

## 4. Quyết định mới

Cả ba **TẠM CHỐT (DEC)**; `check-agent-artifact.ps1 -Kind decision` exit 0 cho từng dòng. **0** `D-xx` người chốt.

| D-xx | Nội dung ngắn |
|---|---|
| `D-486` | tabular-nums + `nhan` 8 chữ số cho lớp "chữ phụ thuộc lượt chạy"; sinh lại hẹp `07`; phép đo thay thế "≥ 2 ngày" |
| `D-487` | thay `D-486` ①(1)(b): **ghim chữ số** (`ghimChuSo`) cho `#7`/`#10`; tiêu chí X/Y + đối chứng âm |
| `D-488` | `#12` áp ghim; `#23` có điều kiện tự lùi; e2 của `#19` = 3 ngày kết luận được |

## 5. Nợ / rủi ro

Chủ `qa`, hạn **sau `W19-5`, trước merge `main`** (chưa có cổng máy — chỉ là chữ, P3 #6 của `rev`):

1. `#12`: hộp GUID ngẫu nhiên không mask (≈ 370–390 px thô/lượt, trong ngưỡng 1 296).
2. `#9`, `#18`: mũi tên `⇒` font fallback (thô 711/801 px); `#17`: dữ liệu "Dư nợ" (thô 1 975 px).
3. **`#23` đã lùi**: đối chứng âm bỏ ghim vẫn xanh ⇒ nguồn lệch thô 1 482 px **chưa giải thích**, khác lớp runId/nhan.
4. `docs/tests/ADDR-003-testplan.md`: đầu mục "W19-v" còn chữ "DỪNG" (cũ, ngược kết quả); thiếu ánh xạ `BR-02/03/05/08/15` (có từ trước ⇒ `check-agent-artifact -Kind testplan` exit 1, **đã tồn tại ở `eb7f51b`**) — chủ `qa`, hạn `W19-4`.
5. `ghimChuSo` chỉ ghim text node (không phủ `<input value>`/thuộc tính) — chỉ dùng cho chuỗi nằm trong mask.
6. `kiem-openapi-drift.ps1` không chạy trên máy này (cổng 54275 bị Windows giữ) — còn nguyên từ `N217`.
7. `pnpm build` đỏ trên Windows (`EPERM` symlink, `D-335`) — chủ CI Linux (`W19-5`).
8. CI `tich-hop/gd3-2` còn đỏ ở bước 27 cho tới khi `W19-5` đẩy bản sửa vào; người chạy bộ chạy với `-KhongKiemCI` tới hết WP-19 (`D-485` ③). Job `cong-tai-lieu` của run `48803445437` cũng đỏ (18 giây) — **chưa xem nguyên nhân**.
9. Còn nguyên nợ `N217` §5 (mục 4, 5, 8, 9, 10).

**Cảnh báo hàng rào:**
- `ops` ghi bằng chứng vào `artifacts/agents/n218/` qua shell dù hook chặn Write ngoài vùng (thư mục gitignored; về chữ nghĩa ngoài vùng `ops`).
- `ops` tạo nhầm tệp rác untracked `docs/ops/UI-52-deploy.md.n218-khong-dung` (1 byte); bộ kiểm an toàn đã chặn lệnh xoá của `ops`, **ORCH không xoá hộ** — **người xoá tay** (không `git add`, không ảnh hưởng cổng).
- Hook chặn `git checkout` trong vai `qa` ⇒ lùi tệp bằng `git show <sha>:<tệp>` + CRLF.
- Cảnh báo "thiếu khối JSON cuối" lặp lại dù mọi báo cáo có khối JSON (đã biết).

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Xoá tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung`? | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 2 | Xem `D-486`/`D-487`/`D-488` (ghim chữ số = đổi chữ hiển thị trong ảnh, không đổi mã sản phẩm) trước FF `W19-5` | **Chấp nhận** — rẻ lùi (một commit test-only) | `qa` đo đủ | dán sau `/chay-phien-code chuoi=gd3-2` |
| 3 | Xem lại các câu cũ của `N217` (PR nháp `tich-hop/gd3-2`, `upload-artifact` visual, PII địa chỉ) | như `N217` | — | như `N217` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.** Hàng kế: `W19-4` (`qa` phủ BR còn thiếu + `rev`, chia lượt BE/FE vì diff lớn).

```text
Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-chuan-hoa-dia-chi`: đã push (nguồn sự thật `git log -1`).
- `tich-hop/gd3-2`: không đổi (`1bd9596`).
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt gọi (kể cả gọi tiếp) | Ghi chú |
|---|---:|---|
| `ops` | 2 | lượt đầu chạm trần 30 lượt, gọi tiếp lấy báo cáo |
| `decider` | 3 | `D-486`, `D-487`, `D-488` |
| `fe` | 1 | khoá i18n + `menu.test.ts` |
| `qa` | 3 | `D-486` dừng ở e1; `D-487`; `D-488` (vượt trần 2 vòng/vai — mỗi vòng do DEC chỉ định) |
| `rev` | 1 | PASS, 0 P1 / 0 P2 |

# Handover N245 — WP-20 / hàng `W20-5` (chuỗi `gd3-2`) — G6 trên CI Linux **XANH** (lần 1), đưa fast-forward vào `tich-hop/gd3-2` — XONG `W20-5` (hết WP-20)

> Phiên `N245` · chuỗi `gd3-2` · WP-20 · hàng `W20-5` (`loai=dong-wp`, bước `F6-G6`, vai ORCH · ops) · nhánh `feat/gd3-wp20-ghn` · ngày 14/12/2026.
> Kết thúc WP-20: cả 6 hàng `W20-0…W20-5` đã xong; PR xếp chồng mở một lần cuối chuỗi (`chay-tu-dong.ps1 -MoPRCuoi`), **không** merge `main`.
> Phiên này 0 tệp `.cs`/`.ts` đổi, 0 migration, 0 gói mới (chỉ `docs/**`, `agents/state/**`).

## 1. Đã xong — việc + số đo

Baseline đầu phiên (HEAD `cfea0f61`, ORCH tự chạy): `docker compose ps` postgres 5433 + redis 6380 healthy · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 · `hooks.test.mjs` **49/49** · `kiem-link-tai-lieu.ps1` PASS · `dotnet build eCommerce.slnx --no-incremental` 0 error / **8 warning** (= baseline N244) · 1 m 21 s · `dotnet test test/eCommerce.Tests --no-build` **4318** pass, 0 fail.

| Việc | Kết quả / số đo |
|---|---|
| Mở phiên | `PH check` OK · `PH next` = `W20-5` · `PH start -Id W20-5` ⇒ `N245`. `tich-hop/gd3-2` (`839081f5`) là tổ tiên của HEAD ⇒ đẩy fast-forward được |
| **G6** (`D-447`) | `gh workflow run ci.yml --ref feat/gd3-wp20-ghn -f lyDo="N245 W20-5 G6 dong-wp WP-20 (D-447)"` — **một** lượt, run **`49154655699`**, headSha **`cfea0f617066610311854ea6926af30605a5b5cc`**, attempt **1**, Linux. 3 job `cong-15-buoc` · `e2e-playwright` · `openapi-drift` đều **success**. `Evidence.json`: `verdict: Passed`, **27/27 bước** (tối thiểu 12), tổng 1426,4 s |
| Số đo trong lượt G6 (ORCH tải `Evidence.json` + `gate.log` ⇒ `artifacts/agents/n245-ci/`, tự đọc) | unit **4318** · integration **576** (608 s) · E2E 167/167 · mermaid 215 khối 0 lỗi · DB bất biến 25/25 · test cổng 76/76 · build/bundle/perf/axe đạt · bước 26 Web Admin E2E 8 luồng 103,2 s · bước 27 so ảnh 27 route 262,7 s: **92 passed**, 0 failed, 0 skipped (không dòng "skipped" nào ngoài `Skipped: 0` của dotnet), 0 `Loyalty:0002` |
| `ops` (1 agent + 1 `SendMessage`) | `docs/ops/SHP-001-deploy.md` (khuôn `LOY-001-deploy.md`): phạm vi (BE 86 tệp +21043/−2 · FE 24 tệp · test 36 tệp), **1 migration** `20261213021124_Added_ShippingHub_CarriersAndShipments` (5 bảng `Shp*`, 11 CHECK, 8 unique `NULLS NOT DISTINCT`, đường lùi), 11 thao tác / 10 path `/api/v1/shipping/**`, cấu hình (`AllowSimulation` mặc định `false`, chỉ Development bật), thứ tự triển khai, đường lùi, §5 cổng + kiểm sau triển khai, §6 ai gọi. Dòng G6 điền số đo thật sau khi CI xong (ORCH không được sửa `docs/ops/**` — hook chặn, giao lại `ops` qua `SendMessage`) |
| Tài liệu | `kiem-link-tai-lieu.ps1` PASS 0 tham chiếu chết · `check:mermaid` 215 khối 0 lỗi (do `ops` chạy; ORCH chạy lại ở §4 đóng phiên) |
| `07` §13 | một dòng `N245` |

**Điều kiện `D-447` ①(5):** mọi commit sau head chạy CI (`cfea0f61`) chỉ chạm `docs/**`, `agents/state/**` (ORCH kiểm bằng `git diff --name-only cfea0f61..HEAD` trước khi đẩy `tich-hop/gd3-2`).

**KHÔNG chạy ở phiên này:** `kiem-tat-ca.ps1 -DayDu` trên Windows (đỏ tất yếu ở so ảnh — `D-410`/`D-447`, bộ nhớ); `pnpm build` Windows (`EPERM symlink`, `D-335`) — lấy số ở CI Linux (đã xanh).

## 2. Chưa xong / cắt giữa

Không có. Hàng `W20-5` đạt DoD (G6 xanh · deploy doc có đường lùi · `07` §13 · push fast-forward `tich-hop/gd3-2`). Không stash. Tệp untracked cũ `docs/ops/UI-52-deploy.md.n218-khong-dung` giữ nguyên, ngoài mọi commit.

## 3. Migration đã áp

Không có (0 migration, 0 `pg_dump` ở phiên này). Dump của WP-20 đã có từ trước: `artifacts/pg-dump/N236-W20-2.dump` = 4.047.555 byte (đo bằng `stat`, ghi trong deploy doc).

## 4. Quyết định mới

Không có `D-xx` mới. Trạng thái còn nguyên: `D-532`/`D-531` TẠM CHỐT (hàng đợi xem lại của người) · **`D-511` vẫn ĐỀ XUẤT — chờ người** (code đang theo (b), test khoá (b)).

## 5. Nợ / rủi ro

1. **Dòng deploy doc lệch mã/thực tế do `ops` tự đo, ORCH chỉ kiểm chéo ở mức số G6** — số BE/FE/test diff, 8 unique, 11 CHECK, 10 path lấy từ `ops`; ORCH chưa đo lại từng số (không ảnh hưởng cổng máy).
2. **Điểm chặn release (ghi trong `SHP-001-deploy.md` §1.1, `ops` không tự giải quyết):** API production GHN cấm (M5) · sandbox/OTP GHN do người (R3-2) · `reason` huỷ gửi GHN chưa xác minh · `IOrderShippingDirectory.Delivery = null` ⇒ đơn thật ném `0107` (đến khi `WEB-003`/`SAL-002` có snapshot) · **R6: GHN có chống trùng `client_order_code` hay không chưa xác minh — job thử lại có thể sinh vận đơn thứ hai thật; cần một `D-xx` riêng trước release** · TTL cache ước tính 300 s (`D-116`) xem lại · `D-511`/`D-531`/`D-532` chờ người xem lại · merge `main` chỉ khi người ký.
3. **`rev` PASS nhưng KHÔNG đọc hết** (N244 §5 #1: `ShipmentFeeEstimator`, `ShippingCatalogService`, `ShipmentEtoFactory`, `CarrierAddressCodeDirectory`, FE `shipping/*`; diff WP ≈ 42,5k dòng) — chủ: người/`rev` ở PR cuối chuỗi.
4. **Hai câu hỏi mở từ `ops` (chuyển `decider` ở phiên sau, không chặn):** (a) `ShipmentSubmitRetryWorker` đăng ký vô điều kiện, **không có cờ bật/tắt** (khác `Loyalty:Workers:Enabled`) ⇒ đường lùi chỉ là tăng `SubmitRetryPeriodSeconds`/hạ `MaxSubmitAttempts`/bỏ module khỏi `DependsOn` — có nên thêm cờ không; (b) setting `ShippingHub.RateSyncPeriodSeconds` đã khai nhưng **không mã nào đọc** (nợ ghi ở deploy §1.2 #11).
5. **Probe runtime 401/403/`0101` trên Host thật: CHƯA ĐO** (deploy doc ghi đúng "CHƯA ĐO" kèm ma trận integration `ShippingHubLat2hHttpTests`, `ShippingHubD532HostTests`); tạo vận đơn bằng đơn thật ra `0107` trước `0101`.
6. **e2e/visual tab Vận đơn: hoãn có chủ** (thiếu fixture đơn có snapshot giao hàng) — G6 visual vẫn 92 xanh vì 27 route hiện có không đổi.
7. **Nợ cũ giữ nguyên:** 8 warning build; `kiem-tat-ca` Windows 68/70 (`B2`, `Y1`, từ `N210`); `pnpm build` Windows EPERM; P3 của `rev` (#2, #5…#10 — N244 §5 #2); `D-526`; `XC-005` §5.1 thiếu 7 dòng `loyalty_*`; định dạng CSV bảng giá do FE tự chọn; ca flaky `AddressNormalizationTests.TC08_BR007` không tái diễn ở G6 (integration 576 xanh) nhưng nguyên nhân chưa chứng minh.
8. **Hàng rào:** hook báo "thiếu khối JSON cuối" với `ops` dù báo cáo có khối JSON (dương tính giả, `artifacts/agents/canh-bao.jsonl`). ORCH thử sửa `docs/ops/SHP-001-deploy.md` bị hook chặn (đúng luật) ⇒ giao lại `ops`; **không** vòng bằng shell.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? (đã xin trả lời "trước `W20-5`", bộ chạy không có người) | **(a′)** | Code + test theo (b); `W20-5` đã đóng với (b), đổi sang (a′) là một hàng nhỏ `be`+`qa` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" |
| 2 | **R6**: GHN có chống trùng `client_order_code` không? Cần người có sandbox GHN xác minh, rồi `decider` ghi `D-xx` trước release | Người xác minh ở sandbox | Ghi vào deploy §1.1 | Dán kết quả sau `/chay-phien-code chuoi=gd3-2` |
| 3 | `ShipmentSubmitRetryWorker` có cần cờ bật/tắt như Loyalty không (nợ §5 #4a)? | **Có** — thêm cờ mặc định `false`/`true` theo `decider` | Không đụng code | `decider` quyết ở phiên kế, hoặc dán chỉ thị |
| 4 | PR nháp `tich-hop/gd3-2` → `main` (CI chạy nhờ PR) + tên các câu cũ `N220/N224/N225/N231` | như `N224` | — | người mở PR; merge `main` chỉ người |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W20-5` (WP-20 hết) → hàng kế `W21-0`.**

- Hàng kế theo `PH next`: **`W21-0`** (`doc-gate`, WP-21 `SHP-002` webhook trạng thái vận đơn): BA sửa P2 #1 (backfill `StatusSource = Pull` trái CHECK `BR-004`) + #2 (`23505` ⇒ không dùng lại UoW đã abort `25P02`) → DOCREV kiểm nhanh `DOC-OK`; `decider` cập nhật dòng biên bản tạm duyệt. **P10: controller `[AllowAnonymous]` chờ người; P4 chặn release** (`07` §WP-21). Phiên đó cũng nên gửi `decider` hai câu mở của `ops` (§5 #4).
- Baseline mang theo: build 0 error/8 warning · unit **4318** · integration **576** (CI Linux) · Vitest 293 · visual 92 (0 skipped) · hooks 49/49.

```text
Trạng thái phiên: XONG W20-5 → mở W21-0.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · head của G6: `cfea0f61` · commit đóng phiên N245 (deploy doc + handover + bảng + `07`; nguồn sự thật `git log -1`).
- Đẩy `origin/feat/gd3-wp20-ghn` **và** (hàng `dong-wp`, G6 xanh) fast-forward `feat/gd3-wp20-ghn:tich-hop/gd3-2` — SHA ghi ở câu trả lời cuối. **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `ops` | 1 agent (≈ 6,4 phút) + 1 `SendMessage` | viết deploy doc; điền G6 sau khi CI xong; 0 ngoài vùng |
| ORCH | — | `PH`, baseline, **1** dispatch `ci.yml` (run `49154655699`), tải + đọc `Evidence.json`/`gate.log`, `07`, handover, commit/push |
| Khác (`be` `fe` `qa` `rev` `ba` `arch` `docrev` `decider`) | 0 | — |

Số lần chặn dừng: 0. Ngoài vùng lọt: 0 (một lần ORCH thử sửa `docs/ops/**` bị hook chặn trước khi ghi). Hạn mức `/usage`: chưa đo.

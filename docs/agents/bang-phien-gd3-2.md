# Bảng phiên chạy — chuỗi WP code GĐ3 số 2 (`gd3-2`)

> Đợt 1 của các WP còn lại theo [07 §WP-15+](../nhanh/07-ke-hoach-trien-khai.md) (`D-424`): WP-53 (đổi mật khẩu lần đầu) → WP-19 `ADDR-003` →
> WP-31 `LOY-001` → WP-20 `SHP-001` → WP-21 `SHP-002`. Mã đỏ cứng (`SHP-003`, `REC-003`, `SAL-006`, `REP-002`, `REP-003`, `ACC-001`) và
> `SHP-004` để chuỗi `gd3-3`. Khuôn chạy: [chay-tu-dong-code.md](chay-tu-dong-code.md) (`D-216`, nhánh xếp chồng).
> Nguồn sự thật: `agents/state/phien-gd3-2.json`; bảng §3 **sinh bằng script** (`phien.ps1 -Chuoi gd3-2 sync`), không sửa tay.

## 0. Chạy tự động

```powershell
pwsh -File tools/agents/chay-tu-dong.ps1 -Chuoi gd3-2 -ChiTiet
```

Dừng khi: hết việc · tới hàng 👤 chưa xong · CI trên `tich-hop/gd3-2` đỏ · 2 phiên liền không tiến triển · tệp phanh `artifacts/agents/tu-dong/DUNG`.

## 1. Việc của chủ dự án

1. Tạo nhánh tích hợp từ `main`: `git fetch origin; git push origin origin/main:refs/heads/tich-hop/gd3-2`.
2. Sau hàng `dong-wp` đầu tiên (`W53-5`): mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy (cầu dao CI).
3. Hàng 👤 làm trước được (bộ chạy không phải chờ): `W31-0n` (P13), `W20-0n` (sandbox GHN) — xong thì
   `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-2 done -Id <hàng> -Evidence "<quyết định>"`.
4. Hàng `W53-0n`: đọc đặc tả đăng nhập BA vừa bổ sung, duyệt rồi `done` như trên.

## 2. Luật của chuỗi

Như chuỗi 1: tuần tự tuyệt đối, một chủ migration, `pg_dump` trước mọi lần áp, đỏ ⇒ không commit phần đỏ, cấm `--force`/`rebase`/`reset --hard`,
không gọi API production (thanh toán, HĐĐT, SMS, hãng vận chuyển), không mở endpoint ẩn danh khi chưa có người duyệt P10.

## 3. Bảng

<!-- BANG-PHIEN:BAT-DAU -->
| # | Đợt | Nội dung | Vai | Phụ thuộc | Prompt để dán | Phiên | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|---|---|---|---|---|---|
| `W53-0` | WP-53 | Cổng tài liệu `D-424` ②: BA tìm tài liệu đang sở hữu màn đăng nhập, bổ sung đặc tả (a) seed **Development** không bật `ShouldChangePasswordOnNextLogin` cho tài khoản dev, production giữ hành vi ABP; (b) màn đổi mật khẩu lần đầu dùng `changePasswordToken` (luồng, lỗi, chính sách mật khẩu, không lộ token ra log/URL) + TC → DOCREV `DOC-OK` | ba · docrev | — | `/chay-phien-code chuoi=gd3-2 W53-0` | N200, N201 | ✅ Hoàn thành | DOCREV vong 2 DOC-OK (0 P1/0 P2/10 P3), check-agent-artifact docreview exit 0, check-feature-doc DAT 16/16 muc 32/32 BR, kiem-link PASS, mermaid 215/0, probe-cong-tai-lieu -CheDo Code -WP WP-53 XANH; D-426..D-432 TAM CHOT · `docs/nhanh/handover-n201.md` |
| `W53-0n` | WP-53 | **Người duyệt** đặc tả đăng nhập của `W53-0` (xác thực thuộc danh sách đỏ — decider không tạm duyệt) | người | W53-0 | — (việc của người) | — | ✅ Hoàn thành | Nguoi duyet WEB-001 v1.10 §10.4/§11 (D-426..D-432, chap nhan ngoai le tam D-430 cam production), 10/12/2026 |
| `W53-1` | WP-53 | F0–F2b: đọc SRS theo mục, ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (seed chỉ Development; token không vào log/URL) | ORCH · arch · docrev · decider | W53-0n | `/chay-phien-code chuoi=gd3-2 W53-1` | N202, N203 | ✅ Hoàn thành | F0-F2b: DOCREV vong 3 DOC-OK (0 P1/2 P2/4 P3) docreview exit 0, check-feature-doc DAT 32/32 BR, unit 2691/2691, kiem-link PASS, probe -CheDo Code -WP WP-53 exit 0, ARCH bo qua (0 schema/contract, D-428); D-433..D-435 TAM CHOT; v1.11 chua nguoi duyet; P2 #20/#21 xu o W53-2; kiem-tat-ca do buoc 14 (co ADMIN DB dev) · `docs/nhanh/handover-n203.md` |
| `W53-2` | WP-53 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W53-1 | `/chay-phien-code chuoi=gd3-2 W53-2` | N204, N205, N206 | ✅ Hoàn thành | G3 worktree sach 8f9610c: kiem-tat-ca exit 0 (unit 2719/2719, IT 195/195, cong 76/76), kiem-db 25/25, build 9 warning; negative control NC-1/1b/2/3 do->xanh; D-441 D-442; SHA 77d3320 1ec903f 726859b 380ea2d 8f9610c · `docs/nhanh/handover-n206.md` |
| `W53-3` | WP-53 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W53-2 | `/chay-phien-code chuoi=gd3-2 W53-3` | N207 | ✅ Hoàn thành | FE 202/202; kiem-tat-ca exit 0 15/15 (unit 2719, integration 195, cong 76/76) worktree sach 269ed79; kiem-db 25/25; negative control 4/4; WEB-001 v1.14 DOC-OK; D-443; SHA ec7531e · `docs/nhanh/handover-n207.md` |
| `W53-4` | WP-53 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W53-3 | `/chay-phien-code chuoi=gd3-2 W53-4` | N208 | ✅ Hoàn thành | G4 testplan 32/32 BR exit 0; G5 review PASS P1=0; worktree sach fbc2da2: kiem-tat-ca exit 0 15/15 (unit 2719, integration 195, cong 76/76), kiem-db 25/25; e2e.ps1 exit 0 (19+1+1); WEB-001 v1.15 DOC-OK; D-444 D-445 D-446; SHA ea4a1ec ac6f244 fbc2da2 · `docs/nhanh/handover-n208.md` |
| `W53-5` | WP-53 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` ⇒ đẩy fast-forward vào `tich-hop/gd3-2`; `07` §13 | ops · ORCH | W53-4 | `/chay-phien-code chuoi=gd3-2 W53-5` | N209, N210, N211 | ✅ Hoàn thành | G6 CI run 48679069386 head 69fafde attempt 1: 3 job success, Evidence.json Passed 27/27; unit 2719/2719, integration 195/195, E2E 167/167, visual 92; D-447 D-450 D-451; FF tich-hop/gd3-2 = 526176f · `docs/nhanh/handover-n211.md` |
| `W19-0` | WP-19 | Cổng tài liệu `07` WP-19 (`D-107` ②): BA sửa P2 #1 (`NeedsReview`/`MappingSuperseded` chép `InputSnapshot` + `From*Code` từ dòng ledger gốc, thêm vế TC-38) + #2 (TC-36) → DOCREV `DOC-OK` → decider tạm duyệt (M2, dòng `D-xx` + biên bản tạm duyệt); PII `freeText` (R3-5) **ngoài** WP | ba · docrev · decider | W53-5 | `/chay-phien-code chuoi=gd3-2 W19-0` | N212 | ✅ Hoàn thành | DOCREV DOC-OK 0 P1 0 P2 (check-agent-artifact docreview exit 0); kiem-link PASS; probe-cong-tai-lieu -CheDo Code -WP WP-19 exit 0; D-452 D-453 D-454; SHA 88567e1 · `docs/nhanh/handover-n212.md` |
| `W19-1` | WP-19 | F0–F2b: đọc SRS theo mục, ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (trừ PII `freeText`; `ADDR-003` Q2/D-93 nguồn file ĐVHC production chờ người) | ORCH · arch · docrev · decider | W19-0 | `/chay-phien-code chuoi=gd3-2 W19-1` | N213 | ✅ Hoàn thành | arch + SRS DOC-OK 0 P1 0 P2; D-455..D-463; kiem-tat-ca.ps1 exit 0 (worktree sach 4f1c31f): unit 2719/2719, integration 195/195, DB 25/25, cong 76/76; probe Code WP-19 exit 0; SHA 4f1c31f · `docs/nhanh/handover-n213.md` |
| `W19-2` | WP-19 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W19-1 | `/chay-phien-code chuoi=gd3-2 W19-2` | N214, N215, N216 | ✅ Hoàn thành | kiem-tat-ca.ps1 exit 0 tai 256ad96 (worktree sach): unit 2900/2900, integration 350/350, DB 25/25, test cong 76/76; build 0 error 8 warning; negative control 17+12 do->xanh; D-476..D-482 · `docs/nhanh/handover-n216.md` |
| `W19-3` | WP-19 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W19-2 | `/chay-phien-code chuoi=gd3-2 W19-3` | N217 | ✅ Hoàn thành | kiem-tat-ca.ps1 exit 0 tai c74bc5e: unit 2904/2904, integration 356/356, FE vitest 221/221, DB 25/25, test cong 76/76; negative control D483-NC-1..3 + FE-NC-1..2 do-xanh; pnpm build do tren Windows (D-335); D-483, D-484 (DEC); SHA 68595b5 · `docs/nhanh/handover-n217.md` |
| `W19-v` | WP-19 | ops · qa · rev theo `D-485`: CI `tich-hop/gd3-2` run 48803445437 đỏ bước 27 ảnh `#7 order/manage/[id]` — tái hiện + diff trong container chuẩn; sửa theo khuôn `D-450` (chữ số đều bề rộng); rà mọi route trong 27 ảnh có chữ ngày/giờ, chạy so ảnh với ≥ 2 ngày hệ thống khác nhau đều xanh; sinh lại hẹp đúng ảnh đổi; không nới 0.001, không mask thêm, không `--update` toàn bộ, không sửa `ci.yml`; rev PASS P1=0 | ops · qa · rev | W19-3 | `/chay-phien-code chuoi=gd3-2 W19-v` | — | ⬜ Chưa bắt đầu | D-485 |
| `W19-4` | WP-19 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W19-v | `/chay-phien-code chuoi=gd3-2 W19-4` | — | ⬜ Chưa bắt đầu | D-424 |
| `W19-5` | WP-19 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` ⇒ đẩy fast-forward vào `tich-hop/gd3-2`; `07` §13 | ops · ORCH | W19-4 | `/chay-phien-code chuoi=gd3-2 W19-5` | — | ⬜ Chưa bắt đầu | D-424 |
| `W31-0n` | WP-31 | **Người duyệt P13** (hồ sơ uỷ quyền): giá trị mẫu thận trọng — đổi trả 7 ngày; một tỉ lệ điểm chung; không hiện nợ điểm cho khách; điểm không hết hạn; cấu hình theo tenant; `reviewBefore = release` (`LOY-001-Q3/Q4/Q5`) | người | — | — (việc của người) | — | ✅ Hoàn thành | Nguoi duyet P13 gia tri mau than trong (doi tra 7 ngay, 1 ti le diem, khong hien no diem, diem khong het han, theo tenant), 12/12/2026 |
| `W31-0` | WP-31 | Cổng tài liệu `07` WP-31: BA sửa P1 chéo POS + 2 P2 của DOCREV vòng 3 (`doc-gate-2026-11-24.md`) + P2 §11 (unique `(TenantId, RetailBillId)`/`(TenantId, OrderId)`, `NULLS NOT DISTINCT`) → DOCREV `DOC-OK` → decider tạm duyệt (M2) **trước** `migrations add` bảng `Loy*` | ba · docrev · decider | W19-5, W31-0n | `/chay-phien-code chuoi=gd3-2 W31-0` | — | ⬜ Chưa bắt đầu | D-424 |
| `W31-1` | WP-31 | F0–F2b: đọc SRS theo mục, ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (P13 đã duyệt; ngưỡng P1 trống = luôn cần duyệt) | ORCH · arch · docrev · decider | W31-0 | `/chay-phien-code chuoi=gd3-2 W31-1` | — | ⬜ Chưa bắt đầu | D-424 |
| `W31-2` | WP-31 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W31-1 | `/chay-phien-code chuoi=gd3-2 W31-2` | — | ⬜ Chưa bắt đầu | D-424 |
| `W31-3` | WP-31 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W31-2 | `/chay-phien-code chuoi=gd3-2 W31-3` | — | ⬜ Chưa bắt đầu | D-424 |
| `W31-4` | WP-31 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W31-3 | `/chay-phien-code chuoi=gd3-2 W31-4` | — | ⬜ Chưa bắt đầu | D-424 |
| `W31-5` | WP-31 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` ⇒ đẩy fast-forward vào `tich-hop/gd3-2`; `07` §13 | ops · ORCH | W31-4 | `/chay-phien-code chuoi=gd3-2 W31-5` | — | ⬜ Chưa bắt đầu | D-424 |
| `W20-0` | WP-20 | Cổng tài liệu `D-141` dòng `SHP-001`: BA sửa P2 #45 (khoá cache có phân cách) + #47 (một `IShipmentAppService`) + áp `D-129`/`D-130`/`D-131` vào §6.1/§7.3/§3.2/§4.1/§4.2/§12/§14, cùng nhánh sửa `SHP-004` P2 #1 → DOCREV kiểm nhanh `DOC-OK` | ba · docrev · decider | W31-5 | `/chay-phien-code chuoi=gd3-2 W20-0` | — | ⬜ Chưa bắt đầu | D-424 |
| `W20-0n` | WP-20 | **Người** (R3-2): cấp tài khoản sandbox GHN + SĐT nhận OTP dưới dạng secret **ngoài repo**, hoặc ghi "chưa có sandbox ⇒ code với `fake`/hợp đồng, phần gọi sandbox để sau"; API production **cấm** (M5) | người | — | — (việc của người) | — | ✅ Hoàn thành | Chua co sandbox GHN: code voi fake/hop dong, sandbox de sau; production cam |
| `W20-1` | WP-20 | F0–F2b: đọc SRS theo mục, ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (module `ShippingHub` mới; production cấm; không có sandbox ⇒ chỉ `fake`) | ORCH · arch · docrev · decider | W20-0, W20-0n | `/chay-phien-code chuoi=gd3-2 W20-1` | — | ⬜ Chưa bắt đầu | D-424 |
| `W20-2` | WP-20 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W20-1 | `/chay-phien-code chuoi=gd3-2 W20-2` | — | ⬜ Chưa bắt đầu | D-424 |
| `W20-3` | WP-20 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W20-2 | `/chay-phien-code chuoi=gd3-2 W20-3` | — | ⬜ Chưa bắt đầu | D-424 |
| `W20-4` | WP-20 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W20-3 | `/chay-phien-code chuoi=gd3-2 W20-4` | — | ⬜ Chưa bắt đầu | D-424 |
| `W20-5` | WP-20 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` ⇒ đẩy fast-forward vào `tich-hop/gd3-2`; `07` §13 | ops · ORCH | W20-4 | `/chay-phien-code chuoi=gd3-2 W20-5` | — | ⬜ Chưa bắt đầu | D-424 |
| `W21-0` | WP-21 | Cổng tài liệu `D-141` dòng `SHP-002`: BA sửa P2 #1 (backfill `StatusSource = Pull` trái CHECK BR-004) + #2 (`23505` ⇒ không dùng lại UoW đã abort `25P02`) → DOCREV kiểm nhanh `DOC-OK` | ba · docrev · decider | W20-5 | `/chay-phien-code chuoi=gd3-2 W21-0` | — | ⬜ Chưa bắt đầu | D-424 |
| `W21-1` | WP-21 | F0–F2b: đọc SRS theo mục, ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (**không** mở controller `[AllowAnonymous]` tới khi người duyệt P10; P4 chặn release) | ORCH · arch · docrev · decider | W21-0 | `/chay-phien-code chuoi=gd3-2 W21-1` | — | ⬜ Chưa bắt đầu | D-424 |
| `W21-2` | WP-21 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W21-1 | `/chay-phien-code chuoi=gd3-2 W21-2` | — | ⬜ Chưa bắt đầu | D-424 |
| `W21-3` | WP-21 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W21-2 | `/chay-phien-code chuoi=gd3-2 W21-3` | — | ⬜ Chưa bắt đầu | D-424 |
| `W21-4` | WP-21 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W21-3 | `/chay-phien-code chuoi=gd3-2 W21-4` | — | ⬜ Chưa bắt đầu | D-424 |
| `W21-5` | WP-21 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` ⇒ đẩy fast-forward vào `tich-hop/gd3-2`; `07` §13 | ops · ORCH | W21-4 | `/chay-phien-code chuoi=gd3-2 W21-5` | — | ⬜ Chưa bắt đầu | D-424 |
| `G2-n` | WP-21 | **Người**: duyệt P10 (rate limit + endpoint webhook ẩn danh `SHP-002`) hoặc để sang `gd3-3`; ký biên bản tạm duyệt → biên bản duyệt cho mã đã code; merge `main` theo khuôn `D-407`/`D-422` (một PR `tich-hop/gd3-2` → `main`, không admin); ký biên bản đóng chuỗi `gd3-2` | người | W21-5 | — (việc của người) | — | 👤 Chờ người | D-424 |
<!-- BANG-PHIEN:KET-THUC -->

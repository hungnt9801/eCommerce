# Bảng phiên chạy — chuỗi WP code GĐ3 số 3 (`gd3-3`)

> `D-561`: tài liệu 6 mã **đỏ cứng** (`SHP-003`, `SAL-006`, `REP-002`, `REP-003`, `ACC-001`, `REC-003`) → **người + kế toán ký một lần** (`T-n`);
> trong lúc chờ ký, WP-54 hạ tầng CI chạy; sau đó code WP-28 → 30 → 32 → 33 → 34 → 29. `SHP-004` (chờ GHTK) và P10 `SHP-002` sang chuỗi sau.
> Khuôn chạy: [chay-tu-dong-code.md](chay-tu-dong-code.md). Nguồn sự thật: `agents/state/phien-gd3-3.json`; bảng §3 sinh bằng `phien.ps1 -Chuoi gd3-3 sync`.

## 0. Chạy tự động

```powershell
pwsh -File tools/agents/chay-tu-dong.ps1 -Chuoi gd3-3 -ChiTiet -KhongKiemCI
```

`-KhongKiemCI` vì PR gộp đỏ ở bước [6] cho tới khi người ký (`D-496`); mỗi `dong-wp` có code vẫn chạy G6 trên CI Linux.

## 1. Việc của chủ dự án

1. Tạo nhánh tích hợp từ `main` **sau** khi PR mở chuỗi đã merge.
2. Hàng `T-n`: đọc bản tóm tắt 6 mã, trả lời câu hỏi kế toán + Q17 + câu DEC `REC-003`, ký biên bản.
3. Hàng `W54-n`: áp bản vá `ci.yml` (một commit riêng).
4. Hàng `W29-n`: file bảng kê COD thật (R3-4) — làm trước được.
5. Chỉ sửa sổ phiên khi bộ chạy **đã in `KET THUC`**.

## 2. Luật của chuỗi

Như chuỗi 2: tuần tự, một chủ migration, `pg_dump` trước mọi lần áp, cấm `--force`/`rebase`/`reset --hard`, không gọi API production,
không code mã đỏ cứng khi chưa có chữ ký người + kế toán, không nới test/ngưỡng.

## 3. Bảng

<!-- BANG-PHIEN:BAT-DAU -->
| # | Đợt | Nội dung | Vai | Phụ thuộc | Prompt để dán | Phiên | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|---|---|---|---|---|---|
| `T-28` | WP-28 | Cổng tài liệu `SHP-003` (COD thu hộ / đổi COD, `07` WP-28): BA sửa 2 P2 của DOCREV gần nhất; soạn **bảng câu hỏi kế toán** (ngưỡng/trần COD, "người duyệt ≠ người yêu cầu") với giá trị đề xuất + lý do → DOCREV `DOC-OK` (0 P1, 0 P2); KHÔNG tạm duyệt (đỏ cứng §2.1, chờ người + kế toán ký ở `T-n`) | ba · docrev · decider | — | `/chay-phien-code chuoi=gd3-3 T-28` | N266, N267 | ✅ Hoàn thành | check-feature-doc -WP14 exit 0 (16/16, 23/23 BR, TC-01..68); docreview DOC-OK P1=0 P2=0 (check-agent-artifact exit 0); decision exit 0; link PASS; mermaid 215/0; SQL 5.2 chay that BEGIN..ROLLBACK PG17.12; D-563, D-564; SHP-003 v0.11; khong tam duyet (do cung) · `docs/nhanh/handover-n267.md` |
| `T-30` | WP-30 | Cổng tài liệu `SAL-006` (RMA đơn giao vận, `07` WP-30): BA sửa 2 P2 (+ P3 rẻ); soạn câu **Q17** (đổi nghĩa `SAL-003`) dạng chọn-một có khuyến nghị; nêu `D-136`/`D-138` cần M4 → DOCREV `DOC-OK`; không tạm duyệt (đỏ cứng) | ba · docrev · decider | T-28 | `/chay-phien-code chuoi=gd3-3 T-30` | N268 | ✅ Hoàn thành | SAL-006 v1.8: DOCREV vong 4 DOC-OK 0 P1 0 P2 5 P3; check-feature-doc -WP14 exit 0; check-agent-artifact docreview exit 0 + decision exit 0 (200 dong); kiem-link PASS; mermaid 215/0; D-565; khong tam duyet (do cung) · `docs/nhanh/handover-n268.md` |
| `T-32` | WP-32 | Cổng tài liệu `REP-002` (doanh thu + lãi gộp, `07` WP-32): BA đối chiếu với code đã có của WP-17 (giá vốn, `D-177` ⑦/`D-186` ⑦) và WP-26; sửa P3 rẻ → DOCREV `DOC-OK`; không tạm duyệt (đỏ cứng) | ba · docrev · decider | T-30 | `/chay-phien-code chuoi=gd3-3 T-32` | N269, N270 | ✅ Hoàn thành | check-feature-doc DAT 16/16 18/18 BR; docreview vong 8 DOC-OK P1=0 P2=1 (check-agent-artifact exit 0); decision check DAT; kiem-link PASS; mermaid 215/0; hooks 49/49; D-571; commit 5e81829a (v0.11); khong tam duyet (ma do) · `docs/nhanh/handover-n270.md` |
| `T-33` | WP-33 | Cổng tài liệu `REP-003` (tồn kho + hiệu suất kênh, `07` WP-33): BA khẳng định "thiếu giá vốn ⇒ `NULL` + `CostMissing`, cấm `0`"; sửa P3 rẻ; câu `REP-003-Q7` cho kế toán → DOCREV `DOC-OK`; không tạm duyệt (đỏ cứng) | ba · docrev · decider | T-32 | `/chay-phien-code chuoi=gd3-3 T-33` | N271, N272 | ✅ Hoàn thành | REP-003 v0.8: DOCREV vong 7 DOC-OK (0 P1, 1 P2, 5 P3), vong 6 DOC-OK; check-feature-doc DAT 16/16 14/14 BR; check-agent-artifact docreview+decision DAT (D-580); kiem-link PASS; check:mermaid 215 khoi 0 loi; hooks 49/49; khong tam duyet (ma do) · `docs/nhanh/handover-n272.md` |
| `T-34` | WP-34 | Cổng tài liệu `ACC-001` (xuất liệu kế toán, `07` WP-34): BA soạn **bảng câu hỏi R3-3** cho kế toán (chế độ tài khoản, ánh xạ Nợ/Có, file mẫu Bravo/MISA, hạn lưu trữ luật định) có đề xuất; xác nhận chỉ tiêu thụ `IReportFactReader` (`D-183`); `Q12` không chặn xuất file → DOCREV `DOC-OK`; không tạm duyệt (đỏ cứng) | ba · docrev · decider | T-33 | `/chay-phien-code chuoi=gd3-3 T-34` | N273, N274 | ✅ Hoàn thành | ACC-001 v0.10: DOCREV vong 3 DOC-OK P1=0 P2=2 (check-agent-artifact docreview exit 0); check-feature-doc DAT 16/16 18/18 BR; decision check DAT (D-581..D-589); kiem-link PASS; mermaid 215/0; hooks 49/49; commit 634fc9ed; khong tam duyet (ma do) · `docs/nhanh/handover-n274.md` |
| `T-29` | WP-29 | Cổng tài liệu `REC-003` (đối soát COD, `07` WP-29): `decider` ra **một câu DEC chọn-một** cho P2 #1 (trình người ở `T-n`); BA nêu rõ cần file bảng kê thật R3-4 trước WP code; `D-124`/`D-125` M4 → DOCREV `DOC-OK`; không tạm duyệt (đỏ cứng) | ba · docrev · decider | T-34 | `/chay-phien-code chuoi=gd3-3 T-29` | N275 | ✅ Hoàn thành | check-feature-doc DAT 16/16 BR; check-agent-artifact docreview DAT verdict=DOC-OK P1=0 P2=0 (vong 4); decision DAT (D-590); kiem-link PASS; check:mermaid 215 khoi 0 loi; REC-003 v0.8 khong tam duyet (ma do cung) · `docs/nhanh/handover-n275.md` |
| `T-5` | WP-28 | Đóng nhánh tài liệu: chỉ `docs/**` + `agents/state/**` (kiểm `git diff --name-only`); `kiem-link-tai-lieu.ps1` PASS, `npm --prefix tools run check:mermaid` PASS, `check-feature-doc.ps1` cho 6 mã ⇒ đẩy fast-forward vào `tich-hop/gd3-3` (không có code ⇒ không dispatch G6, `D-561` ③) | ops · ORCH | T-29 | `/chay-phien-code chuoi=gd3-3 T-5` | N276 | ✅ Hoàn thành | git diff origin/tich-hop/gd3-3...HEAD: 28 tep, 0 ngoai docs/+agents/state/; check-feature-doc DAT 6/6 (SHP-003 23/23, SAL-006 23/23, REP-002 18/18, REP-003 14/14, ACC-001 18/18, REC-003 16/16 BR); check-agent-artifact docreview DAT 6/6 DOC-OK 0 P1; kiem-link PASS 1717 link 0 chet; check:mermaid 215 khoi 0 loi; hooks 49/49; push ff 558d44d8..8cc9fcf1 vao tich-hop/gd3-3; khong code nen khong G6 (D-561) · `docs/nhanh/handover-n276.md` |
| `T-n` | WP-28 | **Người + kế toán** (chủ dự án, R3-3): đọc bản tóm tắt 6 mã; trả lời bảng câu hỏi kế toán (`SHP-003`, `ACC-001` R3-3, `REP-003-Q7`), Q17 (`SAL-006`), câu DEC `REC-003` P2 #1; ký `docs/bien-ban-duyet-gd3-3-<ngày>.md` (cột `MÃ` · `Kết luận` · `Người ký`); ORCH ghi các câu trả lời thành dòng `D-xx` | người + kế toán | T-5 | — (việc của người) | — | 👤 Chờ người | D-561 |
| `W54-1` | WP-54 | ops · arch · qa theo `D-561` ④: đo thời gian từng bước `cong-15-buoc` (integration 855 s là lớn nhất) từ 3 run gần nhất; thiết kế giảm thời gian **không nới kiểm** (chạy integration song song theo nhóm với DB/schema cô lập, dùng lại build, cache trình duyệt Playwright); ổn định bước cài Chromium và `next/font` (font tự host hoặc cache); sửa khe `D-422`/`D-496`: danh sách WP chế độ PR gộp chỉ lấy WP có hàng `dong-wp` xong; decider chốt `D-xx` | ops · arch · qa | T-5 | `/chay-phien-code chuoi=gd3-3 W54-1` | — | ⬜ Chưa bắt đầu | D-561 |
| `W54-2` | WP-54 | ops · qa: thi công trong `tools/**` + cấu hình test (không sửa `ci.yml` — soạn bản vá cho người); số ca chỉ tăng; mỗi thay đổi có negative control (gây đỏ có chủ đích ⇒ vẫn đỏ); đo lại cục bộ trong container chuẩn | ops · qa | W54-1 | `/chay-phien-code chuoi=gd3-3 W54-2` | — | ⬜ Chưa bắt đầu | D-561 |
| `W54-n` | WP-54 | **Người** áp bản vá `ci.yml` của `W54-2` (cache Chromium/font, action phiên bản Node 24, chia job nếu có) trong **một commit riêng** trên nhánh WP; xác nhận diff đúng bản vá | người | W54-2 | — (việc của người) | — | 👤 Chờ người | D-561 |
| `W54-4` | WP-54 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W54-n | `/chay-phien-code chuoi=gd3-3 W54-4` | — | ⬜ Chưa bắt đầu | D-561 |
| `W54-5` | WP-54 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` (CI Linux, `D-447`) ⇒ đẩy fast-forward vào `tich-hop/gd3-3`; `07` §13; ghi thời gian `cong-15-buoc` trước/sau (mục tiêu ≤ 60 % trần) | ops · ORCH | W54-4 | `/chay-phien-code chuoi=gd3-3 W54-5` | — | ⬜ Chưa bắt đầu | D-561 |
| `W28-1` | WP-28 | F0–F2b: đọc SRS theo mục (chỉ sau biên bản người ký), ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (đỏ cứng — chỉ code theo biên bản người + kế toán ký; ngưỡng/trần từ câu trả lời kế toán) | ORCH · arch · docrev · decider | W54-5, T-n | `/chay-phien-code chuoi=gd3-3 W28-1` | — | ⬜ Chưa bắt đầu | D-561 |
| `W28-2` | WP-28 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W28-1 | `/chay-phien-code chuoi=gd3-3 W28-2` | — | ⬜ Chưa bắt đầu | D-561 |
| `W28-3` | WP-28 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W28-2 | `/chay-phien-code chuoi=gd3-3 W28-3` | — | ⬜ Chưa bắt đầu | D-561 |
| `W28-4` | WP-28 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W28-3 | `/chay-phien-code chuoi=gd3-3 W28-4` | — | ⬜ Chưa bắt đầu | D-561 |
| `W28-5` | WP-28 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` (CI Linux, `D-447`) ⇒ đẩy fast-forward vào `tich-hop/gd3-3`; `07` §13 | ops · ORCH | W28-4 | `/chay-phien-code chuoi=gd3-3 W28-5` | — | ⬜ Chưa bắt đầu | D-561 |
| `W30-1` | WP-30 | F0–F2b: đọc SRS theo mục (chỉ sau biên bản người ký), ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (Q17 theo câu trả lời người; `D-136`/`D-138` M4) | ORCH · arch · docrev · decider | W28-5 | `/chay-phien-code chuoi=gd3-3 W30-1` | — | ⬜ Chưa bắt đầu | D-561 |
| `W30-2` | WP-30 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W30-1 | `/chay-phien-code chuoi=gd3-3 W30-2` | — | ⬜ Chưa bắt đầu | D-561 |
| `W30-3` | WP-30 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W30-2 | `/chay-phien-code chuoi=gd3-3 W30-3` | — | ⬜ Chưa bắt đầu | D-561 |
| `W30-4` | WP-30 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W30-3 | `/chay-phien-code chuoi=gd3-3 W30-4` | — | ⬜ Chưa bắt đầu | D-561 |
| `W30-5` | WP-30 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` (CI Linux, `D-447`) ⇒ đẩy fast-forward vào `tich-hop/gd3-3`; `07` §13 | ops · ORCH | W30-4 | `/chay-phien-code chuoi=gd3-3 W30-5` | — | ⬜ Chưa bắt đầu | D-561 |
| `W32-1` | WP-32 | F0–F2b: đọc SRS theo mục (chỉ sau biên bản người ký), ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (sau WP-17, WP-26; tiền qua `Money`) | ORCH · arch · docrev · decider | W30-5 | `/chay-phien-code chuoi=gd3-3 W32-1` | — | ⬜ Chưa bắt đầu | D-561 |
| `W32-2` | WP-32 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W32-1 | `/chay-phien-code chuoi=gd3-3 W32-2` | — | ⬜ Chưa bắt đầu | D-561 |
| `W32-3` | WP-32 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W32-2 | `/chay-phien-code chuoi=gd3-3 W32-3` | — | ⬜ Chưa bắt đầu | D-561 |
| `W32-4` | WP-32 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W32-3 | `/chay-phien-code chuoi=gd3-3 W32-4` | — | ⬜ Chưa bắt đầu | D-561 |
| `W32-5` | WP-32 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` (CI Linux, `D-447`) ⇒ đẩy fast-forward vào `tich-hop/gd3-3`; `07` §13 | ops · ORCH | W32-4 | `/chay-phien-code chuoi=gd3-3 W32-5` | — | ⬜ Chưa bắt đầu | D-561 |
| `W33-1` | WP-33 | F0–F2b: đọc SRS theo mục (chỉ sau biên bản người ký), ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (thiếu giá vốn ⇒ NULL + CostMissing, cấm 0) | ORCH · arch · docrev · decider | W32-5 | `/chay-phien-code chuoi=gd3-3 W33-1` | — | ⬜ Chưa bắt đầu | D-561 |
| `W33-2` | WP-33 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W33-1 | `/chay-phien-code chuoi=gd3-3 W33-2` | — | ⬜ Chưa bắt đầu | D-561 |
| `W33-3` | WP-33 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W33-2 | `/chay-phien-code chuoi=gd3-3 W33-3` | — | ⬜ Chưa bắt đầu | D-561 |
| `W33-4` | WP-33 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W33-3 | `/chay-phien-code chuoi=gd3-3 W33-4` | — | ⬜ Chưa bắt đầu | D-561 |
| `W33-5` | WP-33 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` (CI Linux, `D-447`) ⇒ đẩy fast-forward vào `tich-hop/gd3-3`; `07` §13 | ops · ORCH | W33-4 | `/chay-phien-code chuoi=gd3-3 W33-5` | — | ⬜ Chưa bắt đầu | D-561 |
| `W34-1` | WP-34 | F0–F2b: đọc SRS theo mục (chỉ sau biên bản người ký), ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (R3-3 đã trả lời ở T-n; chỉ tiêu thụ `IReportFactReader`; lưu file production R3-8 trước release) | ORCH · arch · docrev · decider | W33-5 | `/chay-phien-code chuoi=gd3-3 W34-1` | — | ⬜ Chưa bắt đầu | D-561 |
| `W34-2` | WP-34 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W34-1 | `/chay-phien-code chuoi=gd3-3 W34-2` | — | ⬜ Chưa bắt đầu | D-561 |
| `W34-3` | WP-34 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W34-2 | `/chay-phien-code chuoi=gd3-3 W34-3` | — | ⬜ Chưa bắt đầu | D-561 |
| `W34-4` | WP-34 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W34-3 | `/chay-phien-code chuoi=gd3-3 W34-4` | — | ⬜ Chưa bắt đầu | D-561 |
| `W34-5` | WP-34 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` (CI Linux, `D-447`) ⇒ đẩy fast-forward vào `tich-hop/gd3-3`; `07` §13 | ops · ORCH | W34-4 | `/chay-phien-code chuoi=gd3-3 W34-5` | — | ⬜ Chưa bắt đầu | D-561 |
| `W29-n` | WP-29 | **Người** (R3-4): cung cấp file bảng kê COD thật GHN/GHTK (đã che dữ liệu cá nhân) vào thư mục ngoài repo + đường dẫn; hoặc ghi "chưa có ⇒ dừng WP-29, sang chuỗi sau" | người | — | — (việc của người) | — | 👤 Chờ người | D-561 |
| `W29-1` | WP-29 | F0–F2b: đọc SRS theo mục (chỉ sau biên bản người ký), ARCH khi chạm ≥ 2 module / schema / contract; G1/G2 theo M2 (file bảng kê thật R3-4; cấm gọi API production) | ORCH · arch · docrev · decider | W34-5, W29-n | `/chay-phien-code chuoi=gd3-3 W29-1` | — | ⬜ Chưa bắt đầu | D-561 |
| `W29-2` | WP-29 | F3 BE: domain + app service + endpoint + migration (expand-only, pg_dump trước khi áp) + test đơn vị | be | W29-1 | `/chay-phien-code chuoi=gd3-3 W29-2` | — | ⬜ Chưa bắt đầu | D-561 |
| `W29-3` | WP-29 | F3 FE: màn Web Admin theo SRS (contract-first `schema.d.ts`); WP không có FE ⇒ done kèm lý do | fe | W29-2 | `/chay-phien-code chuoi=gd3-3 W29-3` | — | ⬜ Chưa bắt đầu | D-561 |
| `W29-4` | WP-29 | F4 QA (mọi BR- có test + negative control đỏ→xanh) → F5 REV (`VERDICT: PASS`, P1 = 0) | qa · rev | W29-3 | `/chay-phien-code chuoi=gd3-3 W29-4` | — | ⬜ Chưa bắt đầu | D-561 |
| `W29-5` | WP-29 | F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` (CI Linux, `D-447`) ⇒ đẩy fast-forward vào `tich-hop/gd3-3`; `07` §13 | ops · ORCH | W29-4 | `/chay-phien-code chuoi=gd3-3 W29-5` | — | ⬜ Chưa bắt đầu | D-561 |
| `G3-n` | WP-29 | **Người**: kiểm PR `tich-hop/gd3-3` → `main` (bước [6] chế độ PR gộp đạt mọi WP, 4 job kỹ thuật xanh); merge bằng merge commit, không admin (`D-407`/`D-422`); theo dõi CI đầu trên `main`; ký biên bản đóng chuỗi `gd3-3` | người | W29-5 | — (việc của người) | — | 👤 Chờ người | D-561 |
<!-- BANG-PHIEN:KET-THUC -->

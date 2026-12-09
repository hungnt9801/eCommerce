# Handover N201 — WP-53 / hàng `W53-0` (chuỗi `gd3-2`) — XONG: cổng tài liệu `WEB-001` đạt `DOC-OK` (vòng 2)

> Phiên `N201` (tiếp phiên `N200` bị cắt ngang — `N200` không có handover) · chuỗi `gd3-2` · WP-53 · hàng `W53-0`
> (`loai=doc-gate`, `D-424` ②) · nhánh `feat/gd3-wp53-doi-mat-khau` · đỉnh trước phiên `963ae2c` (= `origin/main`) · ngày 10/12/2026.
> Kết quả: tài liệu sở hữu màn đăng nhập là `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` (v1.10);
> đã bổ sung đặc tả (a) seed Development gỡ cờ `ShouldChangePasswordOnNextLogin` (`D-426`, `D-427`) và (b) màn đổi mật khẩu
> lần đầu dùng `changePasswordToken` (`D-428`…`D-430`, `D-432`). DOCREV vòng 1 `DOC-CHANGES` (0 P1 · 6 P2) → BA sửa → vòng 2 **`DOC-OK`** (0 P1 · 0 P2 · 10 P3).
> **0** `.cs` · **0** migration · **0** gói · **0** `ci.yml`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline (WP thuần tài liệu — build/test bỏ qua có lý do "WP thuần tài liệu") | link **PASS** (546 tệp · 1 579 link · 3 449 backtick) · mermaid **215 khối / 0 lỗi** · hooks **49/49** · `check-feature-doc` **DAT** (16/16 mục, 32/32 BR có test) | `kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` · `node --test .claude/hooks/test/hooks.test.mjs` |
| `ba` (N200 + N201) | Thêm đặc tả (a)+(b) vào `WEB-001`; sau vòng 1 sửa đủ **6 P2** (Q12 đóng; Q15/Q16/Q17 thêm; điểm xoá cookie một nghĩa ở 8 chỗ; `TC-21` chỉ kiểm qua DB vì DbMigrator không có logging provider; bảng nơi xoá cookie; BR-020/NFR-015/`TC-23` phủ log Host + mật khẩu mới, phép đo ở §15.4 #7); sau `D-431`/`D-432` sửa §11, §10.4.x, §3 #3a, §6.3, §12, `TC-25` (thêm ca con (d)), §15.5 v1.10. Số TC giữ **32** | `check-feature-doc.ps1 -WP14` exit **0** |
| `docrev` vòng 1 | `DOC-CHANGES` · P1=0 · P2=6 · P3=8 | `check-agent-artifact.ps1 -Kind docreview` exit **0** |
| `docrev` vòng 2 | **`DOC-OK`** · P1=0 · P2=0 · P3=10 (5 còn từ vòng 1, 5 mới #15–#19); cả 6 P2 vòng 1 đóng | `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/WEB-001-docreview.md` exit **0** |
| `decider` | `D-431` (Q15), `D-432` (Q17) TẠM CHỐT — cùng `D-426`…`D-430` ghi ở N200 | `check-agent-artifact.ps1 -Kind decision` exit **0** |
| Cổng DoD hàng | link **PASS** (0 tham chiếu chết) · mermaid **215/0** · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-53` **XANH exit 0** ("WP-53 không có mã tài liệu feature" theo `07`) | các lệnh trên |
| Sửa của ORCH | `decisions.md` dòng `D-431` trỏ docs/ops/WEB-001-deploy.md (tệp OPS tạo ở `dong-wp`, chưa có) làm link đỏ ⇒ bỏ dấu backtick, thêm "(chưa có — OPS tạo ở dong-wp)". Chỉ chữ, không đổi nội dung quyết định | `kiem-link-tai-lieu.ps1` FAIL 3 → PASS |

## 2. Chưa xong / cắt giữa

- **`W53-0` đã hết việc agent.** Hàng kế **`W53-0n`** (👤 **người duyệt** đặc tả đăng nhập — xác thực thuộc danh sách đỏ, decider **không** tạm duyệt). Bộ chạy tự động dừng trước hàng này; `W53-1`… phụ thuộc `W53-0n`.
- **P3 không chặn (để nguyên cho người duyệt, `reviewBefore = W53-1`):** #10 `TC-24` (b) không tái hiện được qua Host · #11 §4.1 gắn §10.4 vào luồng PKCE · #12 mã `eCommerce:Web:0001/0002` trùng nghĩa `WEB-002` · #13 banner "`src/eCommerce.Web` chưa có" lỗi thời · #14 chưa nói token đi từ `authorize` về server action `login` bằng kênh nào · #15 §11 trỏ `nen-tang.ps1:461-468` nhưng `Dat-CoBuocDoiMatKhau` định nghĩa ở `:356` · #16 bước (1) `D-431` "ghi giá trị cờ trước khi bật" chưa có lệnh đọc · #17 câu "`TC-24` c phát hiện" ở §10.4.3 sai (ca bắt là Vitest middleware `D-429` ⑥) · #18 BR-020 "mọi mức log" ≠ NFR-015/§15.4 #7 (từ `Information`) · #19 middleware xoá cookie ở mọi `GET /login` kể cả prefetch `next/link` (chưa đo).
- **Việc chưa chạy (cố ý):** các lệnh §11 (DbMigrator Development, `Dat-CoBuocDoiMatKhau`, `kiem-tat-ca -DayDu`, `kiem-db`) ghi DB dev / cổng đầy đủ — thuộc `W53-2`/`dong-wp`. Hành vi runtime ở §15.4 #7/#9 (log Host có lộ `ChangePasswordToken`/`NewPassword` không; Host có vô hiệu token sau khi dùng không) **chưa đo** — BE đo trước khi code BFF.
- **Chưa làm do bảng không cho sửa tay:** `D-431` giao ORCH ghi chú bước 1 + 3 (bật lại cờ trước G6, chạy lại `kiem-db.ps1` sau G6) vào các hàng `dong-wp` còn lại của `bang-phien-gd3-2.md`. Bảng được sinh từ registry bằng `PH`, không có lệnh sửa `noiDung` ⇒ **không** sửa tay (sẽ lệch `PH check`). Ghi tại đây: **mọi hàng `dong-wp` của chuỗi `gd3-2` phải làm theo `D-431` ①–④.**

## 3. Migration đã áp

**Không có.** WP thuần tài liệu ở hàng này; không chạm DB; không `pg_dump`.

## 4. Quyết định mới

Đều **TẠM CHỐT (DEC, uỷ quyền hồ sơ §1/§4a.2)**; `reviewBefore` ở từng dòng; đã có dòng trong `docs/agents/hang-doi-xem-lai.md`:

- `D-426` (Q10) seed Development **gỡ** cờ idempotent chỉ `admin@abp.io` · `D-427` (Q12) `ASPNETCORE_ENVIRONMENT=Development` bằng biến môi trường phạm vi một tiến trình, **không** `launchSettings.json` · `D-428` (Q14) dùng lại `POST /connect/token` grant `password` kèm token, Host 0 mã mới · `D-429` (Q11/Q16) cookie JWE riêng bằng `AUTH_SECRET` sẵn có, xoá sau mọi phản hồi của lời gọi đổi · `D-430` (Q13) ngoại lệ **tạm có hạn** BR-008 cho grant `password` ở `lib/auth.ts`, **cấm production**, hết hạn khi bật PKCE / trước release (`TC-28a`/`TC-28b`) — *N200*.
- `D-431` (Q15) giữ nhóm ② `kiem-db` nguyên; `dong-wp` bật lại cờ trước G6 và chạy lại `kiem-db.ps1` sau G6 (phương án b bị loại vì đảo `D-56` ⑦) · `D-432` (Q17) màn đổi mật khẩu có trạng thái "Lỗi kết thúc" cho `0021`/`0023` (0 ô mật khẩu, 1 liên kết `/login`) — *N201*.
- **0 `D-xx` người chốt** trong phiên.

## 5. Nợ / rủi ro

1. **P3 #10–#19** (§2) — chủ `ba`/`be` ở `W53-1`; người duyệt nên đọc trước khi ký.
2. **Phép đo log Host (§15.4 #7)** — nếu Host ghi nguyên văn `ChangePasswordToken`/`NewPassword` ⇒ dừng code BFF, DEC chọn cấu hình log (khuyến nghị `OpenIddict.Server` = `Warning`); chạm log vận hành ⇒ chuyển người. Chủ `be`.
3. **Host không vô hiệu `changePasswordToken` sau khi dùng** (đo ở N200, `D-429` ghi) — chủ `be`/người duyệt.
4. **Ngoại lệ BR-008 (`D-430`)** hết hạn trước release; chủ người (xếp WP PKCE).
5. **Chưa có máy chặn** việc đưa bước bật cờ vào `tools/*.ps1` (`D-431`): nợ `qa`/`ops` — ca `test-cong-kiem` khẳng định `kiem-tat-ca.ps1`/`kiem-db.ps1` không gọi `Dat-CoBuocDoiMatKhau -Bat $true`; ngoài WP-53.
6. **Hook cảnh báo "thiếu khối JSON cuối" cho `decider`** ở N201 (2 lần) — hand-back thực tế **có** JSON; do kênh hand-back, không phải ghi ngoài vùng.
7. `D-431` trỏ docs/ops/WEB-001-deploy.md chưa tồn tại — OPS tạo ở `dong-wp`; khi tạo, đổi lại thành đường dẫn có backtick.

**Chờ người:** bảng ở câu trả lời cuối — duyệt `WEB-001` (hàng `W53-0n`).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W53-0` → mở `W53-0n` (hàng người — bộ chạy tự động dừng trước hàng này).**

- `PH next` của chuỗi `gd3-2` sẽ trả `W53-0n`. Việc người: đọc `docs/reviews/WEB-001-docreview.md` + `WEB-001` (v1.10), duyệt hoặc trả lại; có biên bản ⇒ dán "W53-0 đã duyệt, biên bản ở <tệp>" sau lệnh mở phiên để agent `PH done -Id W53-0n`.
- Sau đó `W53-1` (F0–F2b) chạy tiếp theo `/chay-phien-code`.
- Giữ cấm: không merge `main`; không sửa `tools/*.ps1`/`ci.yml` cho `D-431`; không đổi dòng `ĐÃ CHỐT`.

```text
Trạng thái phiên: XONG W53-0 → mở W53-0n (hàng người).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/gd3-wp53-doi-mat-khau`; đỉnh trước phiên `963ae2c` (= `origin/main`); `origin/tich-hop/gd3-2` là tổ tiên của HEAD.
- Thay đổi phiên (chưa commit lúc viết handover): `docs/features/web/web-001-…md`, `docs/reviews/WEB-001-docreview.md`, `docs/nhanh/decisions.md`, `docs/agents/hang-doi-xem-lai.md`, registry + bảng, handover này, `07` §13. Commit + push nhánh WP ngay sau; **không** mở PR, **không** FF `tich-hop/gd3-2` (hàng `doc-gate`, không phải `dong-wp`).

**Hàng rào agent**

| Vai | Lượt (N201) | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, `PH start`, kiểm máy từng vòng, sửa link `D-431`, đóng hàng |
| `docrev` | 2 | 0 | vòng 1 `DOC-CHANGES` → vòng 2 `DOC-OK` |
| `ba` | 2 | 0 | sửa 6 P2; áp `D-431`/`D-432` |
| `decider` | 2 | 0 | `D-431`, `D-432`; 2 cảnh báo hook "thiếu JSON" (hand-back có JSON) |

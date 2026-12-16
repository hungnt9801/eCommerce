# Handover N203 — WP-53 / hàng `W53-1` (chuỗi `gd3-2`) — XONG: F0–F2b, `WEB-001` v1.11 `DOC-OK`, không cần ARCH

> Phiên `N203` (tiếp phiên `N202` bị cắt ngang vì hết hạn mức 5 giờ — `N202` không có handover) · chuỗi `gd3-2` · WP-53 ·
> hàng `W53-1` (`loai=code`, bước `F0–F2b`) · nhánh `feat/gd3-wp53-doi-mat-khau` · đỉnh trước phiên `bf36d47` · ngày 10/12/2026.
> **0** `.cs` · **0** `.ts` · **0** migration · **0** gói · **0** `ci.yml` · **không** đổi DB.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline | build **0 error**, 9 warning (phiên này không đổi tệp `.cs`) · unit **2691/2691** · link PASS · mermaid **215/0** · hook **49/49** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `kiem-link-tai-lieu.ps1` · `check:mermaid` · `node --test .claude/hooks/test/hooks.test.mjs` |
| F1 `ba` (lượt 1) | Làm nốt phần `N202` bỏ dở: sửa P3 #10, #11, #13–#17 của vòng 2; #12/#18/#19 thành `WEB-001-Q18…Q20` | `check-feature-doc.ps1 -WP14` exit 0 |
| `decider` | `D-433` (mã lỗi `0001/0002` ⇒ `0030/0031`), `D-434` (đo log Host thêm lượt `Trace`), `D-435` (cấm `next/link`/`prefetch(` ở màn đổi mật khẩu) | `check-agent-artifact.ps1 -Kind decision` exit 0 |
| F1 `ba` (lượt 2) | Áp `D-433…D-435` vào `WEB-001`, đóng Q18–Q20; số BR và số TC (32) giữ nguyên | `check-feature-doc.ps1 -WP14` exit **0** (16/16 mục, 32/32 BR có test) |
| F1b `docrev` vòng 3 | **`DOC-OK`** · P1=0 · **P2=2** · P3=4; 10 P3 của vòng 2 đóng hết | `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/WEB-001-docreview.md` exit **0** |
| F2 / F2b ARCH | **Bỏ qua có lý do:** WP-53 chạm seed `src/eCommerce.DbMigrator` + `apps/admin-web`; **0** schema, **0** hợp đồng (Host 0 mã mới — `D-428`; `WEB-001` §5.1 không sở hữu bảng) | quy tắc `feature-pipeline` §2 |
| Điều kiện vào code | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-53` **XANH exit 0** | lệnh trên |
| Cổng nhẹ `kiem-tat-ca.ps1` (ngoài DoD của hàng) | **ĐỎ exit 1 ở bước 14** (bất biến DB 24/25). Qua trước đó: build · unit 2691/2691 · integration **171/171** · mermaid · FE typecheck/test/lint/contrast/Storybook/i18n · `gen:api` không đổi. Bước 12 (bundle) **bỏ qua** do EPERM Windows (`D-335`). Các bước sau 14 **chưa chạy** | log `artifacts/agents/tu-dong/n203-gate2.log` |

**Hai điều đo được ở cổng, không do thay đổi của phiên:**
- Lượt 1 đỏ ở bước 13 là **đỏ giả**: `schema.d.ts` trên đĩa là CRLF (checkout, `core.autocrlf=true`), `gen:api` ghi LF, cổng so từng byte;
  nội dung trùng `HEAD` (blob `1e2bca26…`). Lượt 2 qua bước này. Đã `git restore` tệp.
- Bước 14: `ADMIN.ShouldChangePasswordOnNextLogin = false` trên DB dev. Phiên **không** sửa dữ liệu. Chưa biết lệnh nào đã tắt cờ.

## 2. Chưa xong / cắt giữa

- `W53-1` hết việc. Hàng kế **`W53-2`** (F3 BE).
- **Bắt buộc làm ở `W53-2`, trước phép đo `WEB-001` §15.4 #7** (hai P2 của DOCREV vòng 3 — để lại vì hết trần 2 lượt `ba`):
  - **#20:** lệnh lượt 2 của `D-434` không đè được khoá cụ thể hơn `Default` (`appsettings.Development.json` `"Volo.Abp": "Information"` thắng
    `Default=Trace`) ⇒ phải đè **mọi** khoá `Logging:LogLevel:*` có trong `appsettings*.json`; câu `D-434` ①(2) cũng sai, cần `decider` ghi dòng `D-xx` bổ sung.
  - **#21:** `TC-23` (b) chưa có cách chạy (Playwright bật Host từ DLL không tham số, `reuseExistingServer: true`, stdout `pipe`; cấm sửa `tools/*.ps1`)
    ⇒ chọn config Playwright riêng hoặc chuyển tầng Integration.
- P3 #22–#25 (`docs/reviews/WEB-001-docreview.md`): không chặn; `ba` gộp vào lượt sửa #20/#21.

## 3. Migration đã áp

**Không có.** Không chạm DB; không `pg_dump`.

## 4. Quyết định mới

Đều **TẠM CHỐT (DEC)**, có dòng trong `docs/agents/hang-doi-xem-lai.md`:

- `D-433` — mã lỗi của `WEB-001`: `0001 ⇒ 0030`, `0002 ⇒ 0031` (tránh trùng `WEB-002`).
- `D-434` — giữ nguyên văn BR-020, đo log Host thêm một lượt ở mức `Trace` (câu lệnh cần sửa theo P2 #20).
- `D-435` — middleware vẫn xoá cookie token vô điều kiện; màn đổi mật khẩu không dùng `next/link`/`prefetch(`.
- **0** `D-xx` người chốt.

**Người duyệt cần biết:** người đã duyệt `WEB-001` **v1.10** (`W53-0n`). Phần v1.11 **chưa** được người duyệt, gồm: `D-433` (đổi mã lỗi),
`D-434`, `D-435`, và một lựa chọn thiết kế `ba` tự đặt **không qua DEC** — kênh đưa `changePasswordToken` từ `authorize` về server action
`login` bằng lớp lỗi kế thừa `CredentialsSignin` (§10.4.3, chưa chạy thử). Code đi tiếp trên nhánh; `main` chỉ người.

## 5. Nợ / rủi ro

1. P2 #20/#21 (§2) — chủ `ba`/`decider` ở `W53-2`.
2. **G3 của `W53-2`/`W53-3` sẽ đỏ ở bước 14** khi cờ `ADMIN` còn `false`; sau khi áp seed `D-426` thì DB dev Development **luôn** `false`.
   `D-431` mới nói cho `dong-wp` ⇒ `W53-2` gọi `decider` trước khi chạy G3 (khuyến nghị: dùng đúng ba bước `D-431` ①(1)–(3) cho G3). Chủ ORCH.
3. Cổng bước 13 đỏ giả khi checkout CRLF (§1) — chủ `ops`, ngoài WP-53 (`tools/*.ps1` WP-53 không sửa).
4. Phép đo log Host (§15.4 #7) chưa chạy; Host không vô hiệu `changePasswordToken` sau khi dùng (đo ở `N200`) — chủ `be`.
5. Ngoại lệ BR-008 (`D-430`) hết hạn trước release — chủ người (xếp WP PKCE).
6. `D-431`: mọi hàng `dong-wp` của chuỗi `gd3-2` phải làm đúng bốn bước (bảng phiên không cho ghi tay).

**Chờ người:** không có câu chặn. Việc nên xem: phần v1.11 chưa duyệt (§4).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W53-1` → mở `W53-2` (F3 BE).**

- Đọc §2 và §5 mục 2: sửa #20/#21 (`ba` + `decider`) rồi mới đo §15.4 #7; quyết cách chạy G3 với cờ `ADMIN`.
- `be`: seed `src/eCommerce.DbMigrator/IdentityDataSeedContributor.cs` theo `D-426`/`D-427` + test `TC-21`/`TC-22`; không migration.
- Giữ cấm: không merge `main`; không sửa `tools/*.ps1`/`ci.yml`; không đổi dòng `ĐÃ CHỐT`.

```text
Trạng thái phiên: XONG W53-1 → mở W53-2.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/gd3-wp53-doi-mat-khau`; đỉnh trước phiên `bf36d47`.
- Commit + push nhánh WP ngay sau handover; **không** mở PR, **không** FF `tich-hop/gd3-2` (không phải hàng `dong-wp`).

**Hàng rào agent**

| Vai | Lượt (N203) | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, `PH start`, kiểm máy, đóng hàng |
| `ba` | 2 | 0 | P3 vòng 2; áp `D-433…D-435` |
| `decider` | 1 | 0 | ba câu Q18–Q20 |
| `docrev` | 1 | 0 | vòng 3 `DOC-OK` |

Cảnh báo ghi ngoài vùng mới trong phiên: **0** (`artifacts/agents/canh-bao.jsonl`). Hạn mức: chưa đo.

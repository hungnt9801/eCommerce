# Handover N207 — WP-53 / hàng `W53-3` (chuỗi `gd3-2`) — XONG: F3 FE (màn đổi mật khẩu lần đầu), G3 xanh

> Phiên `N207` · chuỗi `gd3-2` · WP-53 · hàng `W53-3` (`loai=code`, bước `F3 FE`) · nhánh `feat/gd3-wp53-doi-mat-khau` ·
> đỉnh trước phiên `bf70cf0` · ngày 11/12/2026. **0** `.cs` · **0** migration · **0** endpoint mới · **0** gói npm mới · **0** `ci.yml`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline | build **0 error**, 9 warning · unit **2719/2719** · FE **175/175**, lint 0, typecheck 0 · link PASS · hook **49/49** · probe cổng tài liệu exit 0 | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pnpm lint\|typecheck\|test` · `node --test .claude/hooks/test/hooks.test.mjs` |
| `fe` — F3 | `ec7531e`: trang `/login/change-password`, cookie JWE giữ token (`D-429`), ánh xạ lỗi 5 nhánh (`D-440`), "Lỗi kết thúc" (`D-432`), middleware xoá cookie ở `GET /login`, bỏ vế "(hoặc tài khoản buộc đổi…)" khỏi `auth.error.invalid` | `apps/admin-web/lib/password-change.ts`, `apps/admin-web/app/login/change-password/actions.ts` |
| `ba` + `docrev` | `269ed79`: `WEB-001` **v1.14** khớp code; DOCREV vòng 6 **`DOC-OK`** (0 P1 · 0 P2 · 6 P3); P2 #29/#30 của vòng 5 **đã đóng** | `docs/reviews/WEB-001-docreview.md` |
| **G3** — FE | `pnpm test` **202/202** (175 → 202) · lint 0 · typecheck 0 · `check:i18n` 0 · `gen:api` không đổi `schema.d.ts` | cây chính, rồi trong cổng |
| **G3** — cổng | worktree sạch tại `269ed79`: `kiem-tat-ca.ps1` **exit 0** (**15/15** bước: unit **2719/2719**, integration **195/195**, cổng **76/76**) · `kiem-db.ps1` **exit 0** (**25/25**) | log `artifacts/agents/tu-dong/n207-wt.log` |
| **G3** — `pnpm build` | ⚠️ **exit 1** trên máy dev Windows: biên dịch + sinh trang xong, hỏng ở bước chép `output: "standalone"` (`EPERM symlink`, nợ `D-335`). Bỏ dòng `output` **trong worktree tạm** ⇒ **exit 0** | như trên (`febuild-nostandalone=0`) |
| Ba bước `D-438` | giá trị trước `ADMIN\|true` (kiem-db exit 0) → `Dat-CoBuocDoiMatKhau -Bat $true` exit 0 → G3 exit 0 → `kiem-db` exit 0. Cờ **để `true`** | `n207-db-truoc.log` |

**Negative control** (đỏ do test trượt → khôi phục → xanh; `W53-4` chép vào testplan — chưa có):

| Mã | Đột biến | Đỏ ở |
|---|---|---|
| NC-1 | `password-change.ts`: bỏ vế `EXPIRED_DESCRIPTIONS.includes(...)` | 3 ca bảng `D-440` #2 |
| NC-2 | `actions.ts`: bỏ dòng `console.warn` của `D-443` | 2 ca "không có cookie / cookie rác" |
| NC-3 | `middleware.ts`: xoá cookie ở `POST` thay vì `GET` | 2 ca middleware |
| NC-4 | `password-change.ts`: bỏ kiểm `exp` | `TC-24` (b1) |

**TC đã có ca Vitest** (`lib/password-change.test.ts`, `lib/password-change-guards.test.ts`): `TC-24` (b1), `TC-25` (b)(c)(d), `TC-28a` (N = 1),
`TC-28b`, helper `D-429` ⑥ / `D-435`. **Một phần:** `TC-07`, `TC-24` (a)(b2)(c), `TC-25` (a), `TC-27`.

## 2. Chưa xong / cắt giữa

- `W53-3` hết việc. Hàng kế **`W53-4`** (F4 QA → F5 REV).
- **Chưa kiểm với Host thật:** `fe` đã đi luồng bằng `next start` + Chromium + token server **giả** (script tạm, không trong repo); ORCH không
  chạy lại phép thử đó. Test tích hợp Host thật, E2E, `TC-23` (kèm log Host), `TC-26` và testplan thuộc `W53-4`.

## 3. Migration đã áp

**Không có.** Không đổi schema. Cờ buộc đổi mật khẩu của `admin` trên DB dev vẫn `true` (§1, `D-438`).

## 4. Quyết định mới

- `D-443` — **TẠM CHỐT (DEC)**: server action ghi log `eCommerce:Web:0020 source=action-no-token` khi thiếu token; `GET` trang không log
  (đóng `WEB-001-Q24`). Có dòng trong `docs/agents/hang-doi-xem-lai.md`.
- **0** `D-xx` người chốt.

## 5. Nợ / rủi ro

1. **Diff code 798 dòng thêm** (13 tệp, kể cả ~360 dòng test), vượt mức ~600 của G3. Chủ `rev` ở `W53-4`.
2. Trang đổi mật khẩu **không** redirect khi request có header `next-action` hoặc `multipart/form-data` (Next render lại trang sau khi server
   action xoá cookie, nếu redirect thì mất màn "Lỗi kết thúc"). Giả header chỉ hiện được form rỗng, gửi lên vẫn ra `0020`. `rev` xem lại.
3. Cookie `Secure` ở production: chạy `next start` qua HTTP không phải `localhost` thì trình duyệt bỏ cookie, không đổi được mật khẩu (§15.4 #10).
4. `pnpm build` đỏ trên Windows và bước 12 (ngân sách bundle) bị bỏ qua vì `D-335`. Chủ `ops`.
5. DOCREV vòng 6 còn **P3 #38–#43** (câu trạng thái và số dòng cũ trong `WEB-001`; Q23 có vẻ đã được code giải quyết). Chủ `ba` / `decider`.
6. `docs/ui/03-i18n.md:153` và `:310` còn trích chuỗi `auth.error.invalid` cũ. Chủ `ux`.
7. Nhãn ca ở `password-change.test.ts:259` ghi `TC-24` nhưng phủ `TC-25` (c). Chủ `qa`/`fe`.
8. `D-431`: hàng `dong-wp` (`W53-5`) vẫn phải làm đúng bốn bước.
9. Checkout chính không đo được G3 xanh trên Windows (CRLF, 3 launcher gitignored) — như `N206` §5 mục 1.

**Chờ người:** không có câu chặn. Việc nên xem: `D-443`; phần `WEB-001` v1.11–v1.14 chưa được người duyệt (người duyệt v1.10).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W53-3` → mở `W53-4` (F4 QA → F5 REV).**

- `qa`: testplan `WEB-001` (chép bảng negative control §1), test tích hợp Host thật + E2E cho `TC-07`, `TC-24`…`TC-27`, `TC-23` (cấu hình riêng
  `apps/admin-web/playwright.host-log.config.ts`).
- `rev`: soi §5 mục 1–3.
- Cổng đo trên worktree sạch, kèm ba bước `D-438`.

```text
Trạng thái phiên: XONG W53-3 → mở W53-4.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/gd3-wp53-doi-mat-khau`; đỉnh code `ec7531e`, tài liệu `269ed79` (đã push); commit đóng phiên nằm ngay trên đó.
- **Không** mở PR, **không** FF `tich-hop/gd3-2` (không phải hàng `dong-wp`).

**Hàng rào agent**

| Vai | Lượt | Ghi chú |
|---|---:|---|
| `fe` | 3 | màn đổi mật khẩu; chuỗi `auth.error.invalid`; log `D-443` |
| `ba` | 2 | `WEB-001` v1.14 |
| `docrev` | 1 | vòng 6 |
| `decider` | 1 | `D-443` |

Ghi ngoài vùng: **0**. Hai cảnh báo "thiếu khối JSON" (`ba`, `docrev`) dù báo cáo bàn giao của cả hai có khối. Hạn mức: chưa đo.

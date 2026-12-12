/**
 * Dữ liệu thử của luồng ⑩ **Điểm thưởng** (`LOY-001` / `W31-4`) — chuẩn bị bằng `psql`, dọn bằng `psql`.
 *
 * - Khách hàng thử: **một dòng `CusCustomers`** mang tên `e2e_loy_<nhãn>` (không có API tạo khách dùng được ở E2E).
 *   Điểm thưởng **không** được seed bằng SQL: tài khoản điểm + yêu cầu điều chỉnh sinh ra qua **API thật** (`POST adjust`).
 * - Người dùng thử: nhân từ `admin` (`tai-khoan-thu.ts`, mang tiền tố `e2e_pw_loy…`, **không vai trò nào**) rồi cấp **đúng**
 *   các quyền `eCommerce.Loyalty.*` mong muốn bằng `AbpPermissionGrants` (ProviderName `U`) — để đo ma trận quyền thật
 *   (không stub "allow all").
 */
import crypto from "node:crypto";
import { psql } from "./psql";
import { ngauNhien, taoTaiKhoanThu, xoaTaiKhoanThu, type TaiKhoanThu } from "./tai-khoan-thu";

export const QUYEN_LOY = {
  view: "eCommerce.Loyalty.View",
  adjust: "eCommerce.Loyalty.Adjust",
  approve: "eCommerce.Loyalty.Adjust.Approve",
} as const;

export const NHAN_NGUOI_DUNG = "loy";

/** Tạo khách thử; trả `id`. Đọc lại để đo (INSERT 0 dòng không báo lỗi). */
export function taoKhachThu(nhan: string): string {
  const id = crypto.randomUUID();
  psql(`
insert into "CusCustomers" ("Id","Name","Status","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted",
  "AccumulatedAmount","DebtBalance","DebtLimit","Points","Type")
values ('${id}', 'e2e_loy_${nhan.replace(/[^a-z0-9_]/g, "")}', 0, '{}', 'e2e', now(), false, 0, 0, 0, 0, 0);
`);
  const dem = psql(`select count(*) from "CusCustomers" where "Id" = '${id}';`).split(/\r?\n/)[0]?.trim();
  if (dem !== "1") throw new Error(`Không tạo được khách thử ${id}.`);
  return id;
}

/** Tạo người dùng thử với đúng tập quyền Loyalty. `quyen` rỗng ⇒ không quyền nào. */
export function taoNguoiDungThu(nhan: string, quyen: readonly string[]): TaiKhoanThu {
  const tk = taoTaiKhoanThu({ nhan: `${NHAN_NGUOI_DUNG}${nhan}`, buocDoi: false });
  const ten = tk.email.split("@")[0];
  for (const q of quyen) {
    psql(`
insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
select gen_random_uuid(), null, '${q}', 'U', u."Id"::text from "AbpUsers" u where u."UserName" = '${ten}';
`);
  }
  const dem = psql(
    `select count(*) from "AbpPermissionGrants" g join "AbpUsers" u on g."ProviderKey" = u."Id"::text
     where g."ProviderName" = 'U' and u."UserName" = '${ten}';`,
  )
    .split(/\r?\n/)[0]
    ?.trim();
  if (Number(dem) !== quyen.length) throw new Error(`Cấp ${quyen.length} quyền cho ${tk.email} nhưng đọc lại ${dem}.`);
  return tk;
}

/**
 * Dọn người dùng thử + quyền của họ. 🔒 **KHÔNG** xoá khách/tài khoản điểm/bút toán/yêu cầu: `LoyLedgerEntries` là sổ cái
 * append-only (trigger DB chặn DELETE/UPDATE — `D-45`), nên dữ liệu điểm của lượt E2E ở lại (khách mang tên `e2e_loy_*`,
 * ticket duy nhất theo `RUN` ⇒ chạy lại không đụng nhau). Chỉ chạy trên DB dev/CI.
 */
export function donDiemThuong(): void {
  psql(`
delete from "AbpPermissionGrants" where "ProviderName" = 'U' and "ProviderKey" in
  (select "Id"::text from "AbpUsers" where "UserName" like 'e2e\\_pw\\_${NHAN_NGUOI_DUNG}%');
`);
  xoaTaiKhoanThu(NHAN_NGUOI_DUNG);
}

export { ngauNhien };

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

/**
 * Tạo khách thử; trả `id`. Đọc lại để đo (INSERT 0 dòng không báo lỗi). Người gọi **phải** giữ `id` và truyền cho
 * `xoaMemKhachThu` ở `afterAll` (`D-506` ①(2)): dòng `e2e_loy_*` còn lại làm đổi ảnh chuẩn `#16 customer/list` (cổng `visual`
 * chạy sau E2E trên cùng DB — tab "Tất cả"/"Khách lẻ" đếm khách, bảng có dòng, phân trang `1–2 / 2`).
 */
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

/** Ngày kinh doanh VN (UTC+7) — khớp `LoyaltyProgramRule.BusinessDateVn`; **không** dùng `current_date` (giờ UTC của server). */
const NGAY_VN = `(now() at time zone 'Asia/Ho_Chi_Minh')::date`;

/** Số rule **hiệu lực hôm nay** của host — đúng vị từ `LoyaltyRuleLookup.TimAsync` + bộ lọc xoá mềm ABP (`D-505`). */
function demRuleHieuLuc(): number {
  const dem = psql(
    `select count(*) from "LoyProgramRules"
     where "TenantId" is null and "IsActive" and not "IsDeleted"
       and "EffectiveFrom" <= ${NGAY_VN} and ("EffectiveTo" is null or "EffectiveTo" > ${NGAY_VN});`,
  )
    .split(/\r?\n/)[0]
    ?.trim();
  return Number(dem);
}

/**
 * Đảm bảo có **đúng một** rule điểm hiệu lực hôm nay cho spec (`D-505`, `OBS-4-1`). DB dựng bằng `DbMigrator` ở Production **không**
 * seed rule (`D-492` (2)) ⇒ duyệt điều chỉnh dương ném `eCommerce:Loyalty:0002` (fail-closed — đúng thiết kế, **không** nới).
 *
 * - Đã có rule hiệu lực (DB dev/QA đã seed) ⇒ **không** chèn, trả `null`.
 * - Thiếu ⇒ chèn MỘT dòng mang nhãn `e2e_loy_rule_<nhãn>` (giá trị = fixture `DbMigrator/appsettings.Development.json`: `0,0001` ·
 *   `10` · `50%`; không hết hạn điểm; `EffectiveTo` null), đọc lại phải đúng 1 rule hiệu lực, trả `Id` để `thuHoiRuleFixture`.
 * - Rule tương lai chồng khung ⇒ PostgreSQL ném `23P01` (`EX_LoyProgramRules_Tenant_Window`): **để ném**, không nuốt, không đổi khung.
 */
export function damBaoRuleFixture(nhan: string): string | null {
  const truoc = demRuleHieuLuc();
  if (truoc > 0) {
    console.log(`[E2E] đã có rule — không chèn (rule hiệu lực hôm nay: ${truoc}).`);
    return null;
  }
  const id = crypto.randomUUID();
  psql(`
insert into "LoyProgramRules" ("Id","TenantId","Name","EarningRate","MinRedeemAmount","MaxRedeemPercentOfOrder","PointExpiryDays",
  "EffectiveFrom","EffectiveTo","IsActive","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('${id}', null, 'e2e_loy_rule_${nhan.replace(/[^a-z0-9_]/g, "")}', 0.0001, 10, 50, null,
  ${NGAY_VN}, null, true, '{}', 'e2e', now(), false);
`);
  const sau = demRuleHieuLuc();
  if (sau !== 1) throw new Error(`Chèn rule fixture ${id} nhưng đọc lại ${sau} rule hiệu lực (kỳ vọng 1).`);
  console.log(`[E2E] chèn rule fixture ${id} (e2e_loy_rule_${nhan}) — DB không có rule hiệu lực (D-505).`);
  return id;
}

/**
 * Thu hồi rule fixture của chính spec: **vô hiệu hoá MỀM** (`IsActive=false, IsDeleted=true`), **KHÔNG `DELETE`** — bút toán
 * `Adjust` của `TC-FE-11` ghi `LoyLedgerEntries.RuleId` = id rule (sổ append-only, cột không FK) ⇒ xoá cứng để `RuleId` treo.
 * Chỉ đụng đúng `Id` đó **và** nhãn `e2e_loy_rule_%`.
 */
export function thuHoiRuleFixture(id: string): void {
  if (!/^[0-9a-f-]{36}$/i.test(id)) throw new Error(`Id rule fixture không hợp lệ: ${id}`);
  psql(`
update "LoyProgramRules" set "IsActive" = false, "IsDeleted" = true, "DeletionTime" = now()
where "Id" = '${id}' and "Name" like 'e2e\\_loy\\_rule\\_%';
`);
  const dem = psql(
    `select count(*) from "LoyProgramRules" where "Id" = '${id}' and "IsDeleted" and not "IsActive";`,
  )
    .split(/\r?\n/)[0]
    ?.trim();
  if (dem !== "1") throw new Error(`Không vô hiệu hoá được rule fixture ${id} (đọc lại ${dem} dòng).`);
  console.log(`[E2E] đã vô hiệu hoá mềm rule fixture ${id}.`);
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
 * **Xoá MỀM đúng các khách thử mà spec đã tạo** (`D-506` ①(2)) — `IsDeleted=true, DeletionTime=now()`; bộ lọc xoá mềm của ABP
 * ẩn chúng khỏi danh sách/đếm khách (ảnh `#16` trở về trạng thái DB trống).
 *
 * 🔒 **KHÔNG `DELETE`**: `LoyAccounts`/`LoyLedgerEntries` (sổ cái append-only, `D-45`) tham chiếu `CustomerId` của khách vừa điều chỉnh.
 * 🔒 Chỉ đụng đúng các `Id` truyền vào **và** nhãn `e2e_loy_%` — khách thật/khách của spec khác không bị chạm.
 * 🔒 Đọc lại: số dòng đã xoá mềm phải **bằng** số `Id` (duy nhất) truyền vào, khác ⇒ `throw` (UPDATE 0 dòng không tự báo lỗi).
 */
export function xoaMemKhachThu(ids: readonly string[]): void {
  const duyNhat = [...new Set(ids)];
  if (duyNhat.length === 0) return;
  for (const id of duyNhat) {
    if (!/^[0-9a-f-]{36}$/i.test(id)) throw new Error(`Id khách thử không hợp lệ: ${id}`);
  }
  const ds = duyNhat.map((id) => `'${id}'`).join(",");
  psql(`
update "CusCustomers" set "IsDeleted" = true, "DeletionTime" = now()
where "Id" in (${ds}) and "Name" like 'e2e\\_loy\\_%' and not "IsDeleted";
`);
  const dem = psql(
    `select count(*) from "CusCustomers" where "Id" in (${ds}) and "Name" like 'e2e\\_loy\\_%' and "IsDeleted";`,
  )
    .split(/\r?\n/)[0]
    ?.trim();
  if (Number(dem) !== duyNhat.length) {
    throw new Error(`Xoá mềm ${duyNhat.length} khách thử nhưng đọc lại ${dem} dòng đã xoá mềm.`);
  }
  console.log(`[E2E] đã xoá mềm ${duyNhat.length} khách thử (e2e_loy_*).`);
}

/**
 * Dọn người dùng thử + quyền của họ. 🔒 **KHÔNG** xoá tài khoản điểm/bút toán/yêu cầu: `LoyLedgerEntries` là sổ cái
 * append-only (trigger DB chặn DELETE/UPDATE — `D-45`), nên dữ liệu điểm của lượt E2E ở lại (ticket duy nhất theo `RUN` ⇒ chạy
 * lại không đụng nhau). Khách `e2e_loy_*` do spec tạo **không** xoá ở đây mà **xoá MỀM** bằng `xoaMemKhachThu` (`D-506` ①(2); hàng
 * `CusCustomers` ở lại để `CustomerId` trong sổ không treo, nhưng hết hiện ở danh sách khách). Chỉ chạy trên DB dev/CI.
 */
export function donDiemThuong(): void {
  psql(`
delete from "AbpPermissionGrants" where "ProviderName" = 'U' and "ProviderKey" in
  (select "Id"::text from "AbpUsers" where "UserName" like 'e2e\\_pw\\_${NHAN_NGUOI_DUNG}%');
`);
  xoaTaiKhoanThu(NHAN_NGUOI_DUNG);
}

export { ngauNhien };

/**
 * Tài khoản thử **riêng** của các ca đổi mật khẩu lần đầu (`WEB-001` §14.1 `TC-07`, `TC-23`…`TC-27`).
 *
 * Chuẩn bị hoàn toàn bằng `psql` (lựa chọn (ii) của hàng `TC-23`, `D-437` ①(5)): **không** cần token `admin`,
 * **không** đụng mật khẩu hay cờ buộc đổi của `admin` (`D-426` ②, `D-431`).
 *
 * Dòng user được nhân từ dòng `ADMIN` (đủ mọi cột bắt buộc của ABP), rồi thay danh tính, cờ và `PasswordHash`.
 * `PasswordHash` tự băm theo định dạng V3 của ASP.NET Identity ⇒ mỗi lượt chạy có mật khẩu đánh dấu riêng.
 * Tài khoản **không** có vai trò nào. Mọi tài khoản mang tiền tố `e2e_pw_` và bị xoá thật ở cuối lượt.
 */
import crypto from "node:crypto";
import { psql } from "./psql";

const TIEN_TO = "e2e_pw_";

export type TaiKhoanThu = { email: string; matKhau: string };

/** Chuỗi ngẫu nhiên chỉ gồm `[a-z0-9]` — an toàn để ghép vào SQL và tìm trong log. */
export function ngauNhien(soByte = 6): string {
  return crypto.randomBytes(soByte).toString("hex");
}

/** `0x01 | prf=HMACSHA512 | số vòng | độ dài salt | salt | subkey` — `PasswordHasher` V3 của Identity. */
export function bamMatKhauIdentity(matKhau: string): string {
  const salt = crypto.randomBytes(16);
  const soVong = 100_000;
  const khoaCon = crypto.pbkdf2Sync(matKhau, salt, soVong, 32, "sha512");
  const dau = Buffer.alloc(13);
  dau[0] = 0x01;
  dau.writeUInt32BE(2, 1);
  dau.writeUInt32BE(soVong, 5);
  dau.writeUInt32BE(salt.length, 9);
  return Buffer.concat([dau, salt, khoaCon]).toString("base64");
}

function kiemTen(ten: string): void {
  if (!/^e2e_pw_[a-z0-9_]+$/.test(ten)) throw new Error(`Tên tài khoản thử không hợp lệ: ${ten}`);
}

function emailCua(ten: string): string {
  return `${ten}@thu.invalid`;
}

/** Tạo tài khoản thử mới với mật khẩu đã biết và cờ buộc đổi = `buocDoi`. */
export function taoTaiKhoanThu(opts: { nhan: string; buocDoi?: boolean; matKhau?: string }): TaiKhoanThu {
  const ten = `${TIEN_TO}${opts.nhan}_${ngauNhien()}`;
  kiemTen(ten);
  const email = emailCua(ten);
  const matKhau = opts.matKhau ?? `HienTai${ngauNhien()}Aa1!`;
  const co = opts.buocDoi ?? true;

  psql(`
insert into "AbpUsers"
select (jsonb_populate_record(null::"AbpUsers", to_jsonb(u) || jsonb_build_object(
          'Id', gen_random_uuid(),
          'UserName', '${ten}', 'NormalizedUserName', '${ten.toUpperCase()}',
          'Email', '${email}', 'NormalizedEmail', '${email.toUpperCase()}',
          'PasswordHash', '${bamMatKhauIdentity(matKhau)}',
          'SecurityStamp', upper(replace(gen_random_uuid()::text, '-', '')),
          'ConcurrencyStamp', replace(gen_random_uuid()::text, '-', ''),
          'ShouldChangePasswordOnNextLogin', ${co},
          'AccessFailedCount', 0, 'LockoutEnd', null, 'IsActive', true))).*
from "AbpUsers" u
where u."NormalizedUserName" = 'ADMIN';
`);

  // Đọc lại: không có dòng ADMIN để nhân thì INSERT chèn 0 dòng mà không báo lỗi.
  if (coBuocDoi(email) !== co) {
    throw new Error(`Không tạo được tài khoản thử ${email} với cờ buộc đổi = ${co}.`);
  }

  return { email, matKhau };
}

/** Giá trị cờ `ShouldChangePasswordOnNextLogin`; `null` khi không có tài khoản. */
export function coBuocDoi(email: string): boolean | null {
  kiemTen(email.split("@")[0]);
  const ra = psql(
    `select "ShouldChangePasswordOnNextLogin" from "AbpUsers" where "NormalizedEmail" = '${email.toUpperCase()}';`,
  ).trim();
  return ra === "t" ? true : ra === "f" ? false : null;
}

export function datCoBuocDoi(email: string, bat: boolean): void {
  kiemTen(email.split("@")[0]);
  psql(
    `update "AbpUsers" set "ShouldChangePasswordOnNextLogin" = ${bat} where "NormalizedEmail" = '${email.toUpperCase()}';`,
  );
  if (coBuocDoi(email) !== bat) throw new Error(`Không đặt được cờ buộc đổi cho ${email}.`);
}

/** Xoá thật mọi tài khoản thử mang tiền tố `e2e_pw_<nhan>` kèm token OpenIddict đã cấp cho chúng. */
export function xoaTaiKhoanThu(nhan = ""): void {
  kiemTen(`${TIEN_TO}${nhan || "x"}`);
  const loc = `"UserName" like '${(TIEN_TO + nhan).replaceAll("_", "\\_")}%'`;
  psql(`
delete from "OpenIddictTokens" where "Subject" in (select "Id"::text from "AbpUsers" where ${loc});
delete from "OpenIddictAuthorizations" where "Subject" in (select "Id"::text from "AbpUsers" where ${loc});
delete from "AbpUsers" where ${loc};
`);
}

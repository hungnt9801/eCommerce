/**
 * `TC-23` — chuẩn bị **mỗi lượt** (`D-437` ①(5)).
 *
 * Lựa chọn **(ii)** của §14.1: tài khoản thử dựng hoàn toàn bằng `psql` (`support/tai-khoan-thu.ts`) ⇒ không
 * cần token `admin`, không tắt cờ của `admin`. Mỗi lượt một tài khoản mới, mật khẩu hiện tại và mật khẩu mới
 * là chuỗi đánh dấu riêng (thuần ASCII), ghi ra `e2e/.run/host-log/` cho spec đọc.
 */
import fs from "node:fs";
import path from "node:path";
import { choApi } from "../support/api";
import { ngauNhien, taoTaiKhoanThu, xoaTaiKhoanThu } from "../support/tai-khoan-thu";

export default async function globalSetup(): Promise<void> {
  const luot = process.env.TC23_LUOT;
  const thuMuc = path.dirname(process.env.TC23_HOST_LOG ?? "");
  if (!luot || thuMuc === ".") throw new Error("TC-23: thiếu TC23_LUOT/TC23_HOST_LOG (chạy bằng cấu hình host-log).");

  await choApi();

  xoaTaiKhoanThu("tc23");
  const tk = taoTaiKhoanThu({ nhan: `tc23_l${luot}` });
  const matKhauMoi = `MatKhauMoiL${luot}${ngauNhien(8)}Bb2!`;
  fs.writeFileSync(
    path.join(thuMuc, `tai-khoan-luot-${luot}.json`),
    `${JSON.stringify({ ...tk, matKhauMoi }, null, 2)}\n`,
  );
}

/**
 * `TC-23` — dọn sau mỗi lượt (kể cả khi lượt đỏ): xoá tài khoản thử và tệp chứa mật khẩu của nó.
 * Giữ lại log Host/log Next để đọc khi đỏ. Không đụng tài khoản `admin`.
 */
import fs from "node:fs";
import path from "node:path";
import { xoaTaiKhoanThu } from "../support/tai-khoan-thu";

export default async function globalTeardown(): Promise<void> {
  xoaTaiKhoanThu("tc23");
  const thuMuc = path.dirname(process.env.TC23_HOST_LOG ?? "");
  if (thuMuc !== ".") fs.rmSync(path.join(thuMuc, `tai-khoan-luot-${process.env.TC23_LUOT}.json`), { force: true });
}

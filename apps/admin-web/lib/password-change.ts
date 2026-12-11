/**
 * Đổi mật khẩu lần đầu ở BFF (`WEB-001` §10.4, `D-429`, `D-440`) — phần logic không phụ thuộc Next.
 * Chỉ chạy phía server: token đổi mật khẩu chỉ sống trong cookie JWE bên dưới (BR-WEB-001-020).
 */
import { decode, encode } from "next-auth/jwt";
import { AUTH_SECRET } from "./config";

/** Cũng là `salt` của JWE — khác tên cookie phiên Auth.js nên hai cookie không giải mã lẫn nhau. */
export const PWCHANGE_COOKIE = "ecommerce.pwchange";
export const PWCHANGE_PATH = "/login/change-password";
export const PWCHANGE_EXPIRED_URL = "/login?error=pwchange-expired";
/** `D-429`: hạn token của Host chưa đo ⇒ 600 s. */
export const PWCHANGE_TTL_SECONDS = 600;

export function passwordChangeCookieOptions(maxAge: number = PWCHANGE_TTL_SECONDS) {
  return {
    httpOnly: true,
    sameSite: "strict" as const,
    path: PWCHANGE_PATH,
    secure: process.env.NODE_ENV === "production",
    maxAge,
  };
}

export type HeldPasswordChange = { token: string; username: string };

export function sealPasswordChange({ token, username }: HeldPasswordChange): Promise<string> {
  return encode({
    token: { cpt: token, username },
    secret: AUTH_SECRET,
    salt: PWCHANGE_COOKIE,
    maxAge: PWCHANGE_TTL_SECONDS,
  });
}

/** Thiếu, sai khoá/salt, bị sửa hoặc quá `exp` ⇒ `null` (coi như không có token). */
export async function openPasswordChange(value: string | undefined): Promise<HeldPasswordChange | null> {
  if (!value) return null;
  try {
    const payload = await decode({ token: value, secret: AUTH_SECRET, salt: PWCHANGE_COOKIE });
    // `decode` nới 15 s dung sai đồng hồ; cùng một tiến trình cấp và đọc nên so `exp` đúng mốc.
    if (!payload || typeof payload.exp !== "number" || payload.exp * 1000 <= Date.now()) return null;
    const { cpt, username } = payload as { cpt?: unknown; username?: unknown };
    return typeof cpt === "string" && cpt && typeof username === "string" && username
      ? { token: cpt, username }
      : null;
  } catch {
    return null;
  }
}

export type ChangeOutcome =
  | { kind: "changed" }
  | { kind: "expired" }
  | { kind: "policy"; reason: string }
  | { kind: "unavailable" };

/** Tập đóng `D-440` #2 — chỉ chuỗi đo được trên Host thật, cấm thêm chuỗi đoán. */
const EXPIRED_DESCRIPTIONS: readonly string[] = [
  "Invalid authenticator code!", // `WEB-001` §100.2: token sai/cũ/đã dùng
  "Invalid username or password!", // `WEB-001` §100.2: mật khẩu hiện tại sai
  "ShouldChangePasswordOnNextLogin", // `WEB-001` §100.2: thiếu mật khẩu mới
];

/**
 * Ánh xạ phản hồi lời gọi đổi theo bảng `D-440` (§10.4.2 (c)). Phản hồi `200` không được đọc body
 * (token trả kèm bị bỏ). Log chỉ gồm mã, HTTP status và `error` — không body, không mô tả.
 */
export async function sendPasswordChange(send: () => Promise<Response>): Promise<ChangeOutcome> {
  let status = 0;
  let error = "-";
  try {
    const res = await send();
    status = res.status;
    if (status === 200) return { kind: "changed" };

    const body = (await res.json()) as { error?: unknown; error_description?: unknown };
    if (typeof body.error === "string" && /^[a-z_]{1,64}$/.test(body.error)) error = body.error;

    if (status === 400 && error === "invalid_grant") {
      const reason = typeof body.error_description === "string" ? body.error_description : "";
      if (!reason.trim() || EXPIRED_DESCRIPTIONS.includes(reason.trim())) {
        console.warn(`eCommerce:Web:0020 status=${status}`);
        return { kind: "expired" };
      }
      return { kind: "policy", reason };
    }
  } catch {
    // Mạng, hết giờ, body không đọc được ⇒ rơi xuống 0023; không log đối tượng lỗi.
  }
  console.error(`eCommerce:Web:0023 status=${status} error=${error}`);
  return { kind: "unavailable" };
}

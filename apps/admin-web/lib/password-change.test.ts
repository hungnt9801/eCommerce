/**
 * Đổi mật khẩu lần đầu (`WEB-001` §10.4): helper cookie (`D-429` ⑥), middleware (`D-435`), ánh xạ
 * `D-440` qua server action thật với `fetch` giả, kênh lỗi của `authorize`, màn "Lỗi kết thúc"
 * (`D-432`). Host thật + trình duyệt thật thuộc bộ test của QA.
 */
import * as React from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { NextRequest } from "next/server";
import { NextIntlClientProvider } from "next-intl";
import { decode } from "next-auth/jwt";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { changePasswordAction } from "@/app/login/change-password/actions";
import ChangePasswordPage from "@/app/login/change-password/page";
import { ChangePasswordForm, type ChangePasswordState } from "@/components/login/ChangePasswordForm";
import messages from "@/messages/vi.json";
import { middleware } from "@/middleware";
import { PasswordChangeContactAdmin, PasswordChangeRequired } from "./auth";
import { AUTH_SECRET } from "./config";
import {
  PWCHANGE_COOKIE,
  openPasswordChange,
  passwordChangeCookieOptions,
  sealPasswordChange,
} from "./password-change";

// Vitest biên dịch JSX theo runtime classic (như bộ ui49) ⇒ cần `React` toàn cục.
(globalThis as { React?: unknown }).React = React;

type Authorize = (c: Record<string, string>) => Promise<unknown>;
const gia = vi.hoisted(() => ({
  authorize: undefined as unknown,
  jar: new Map<string, string>(),
  set: [] as { name: string; value: string; options: Record<string, unknown> }[],
  headers: new Headers(),
  state: undefined as unknown,
}));

vi.mock("next-auth", () => ({
  default: (config: { providers: { authorize: unknown }[] }) => {
    gia.authorize = config.providers[0].authorize;
    return {};
  },
  CredentialsSignin: class extends Error {
    code = "credentials";
  },
}));
vi.mock("next-auth/providers/credentials", () => ({ default: (o: unknown) => o }));
vi.mock("next/headers", () => ({
  cookies: async () => ({
    get: (name: string) => (gia.jar.has(name) ? { value: gia.jar.get(name) } : undefined),
    set: (name: string, value: string, options: Record<string, unknown>) => {
      gia.set.push({ name, value, options });
      gia.jar.set(name, value);
    },
  }),
  headers: async () => gia.headers,
}));
vi.mock("next/navigation", () => ({
  redirect: (url: string) => {
    throw new Error(`redirect:${url}`);
  },
}));
vi.mock("next-intl/server", () => ({ getTranslations: async () => (key: string) => key }));
vi.mock("react", async (goc) => {
  const react = await goc<typeof import("react")>();
  return {
    ...react,
    useActionState: (action: unknown, initial: unknown) => [gia.state ?? initial, action, false],
  };
});

const TOKEN = "CfDJ8-token-doi-mat-khau";
const CU = "MatKhauCu-1!";
const MOI = "MatKhauMoi-2!";
const fetchGia = vi.fn<(url: string, init: RequestInit) => Promise<Response>>();
const log: string[] = [];

const traLoi = (status: number, body: unknown) =>
  new Response(typeof body === "string" ? body : JSON.stringify(body), { status });
const tuChoi = (extra: Record<string, unknown>) => traLoi(400, { error: "invalid_grant", ...extra });
const form = (confirm = MOI, current = CU) => {
  const f = new FormData();
  f.set("currentPassword", current);
  f.set("newPassword", MOI);
  f.set("confirmPassword", confirm);
  return f;
};
const giuToken = async () =>
  gia.jar.set(PWCHANGE_COOKIE, await sealPasswordChange({ token: TOKEN, username: "a@b.vn" }));
const doi = (f = form()) => changePasswordAction({}, f);
const daXoaCookie = () => {
  expect(gia.set.at(-1)).toMatchObject({
    name: PWCHANGE_COOKIE,
    value: "",
    options: { path: "/login/change-password", maxAge: 0 },
  });
};

beforeEach(() => {
  gia.jar.clear();
  gia.set.length = 0;
  gia.headers = new Headers();
  gia.state = undefined;
  log.length = 0;
  for (const muc of ["log", "warn", "error"] as const) {
    vi.spyOn(console, muc).mockImplementation((...a) => void log.push(a.map(String).join(" ")));
  }
  fetchGia.mockReset();
  vi.stubGlobal("fetch", fetchGia);
});
afterEach(() => {
  vi.useRealTimers();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  vi.unstubAllEnvs();
  // Không ca nào được để token hay mật khẩu ra log BFF.
  expect(log.join("\n")).not.toMatch(new RegExp(`${TOKEN}|${CU}|${MOI}`));
});

describe("D-429 ⑥ — cookie giữ token", () => {
  it("thuộc tính: HttpOnly, SameSite=Strict, Path riêng, Max-Age <= 600, Secure ở production", () => {
    expect(passwordChangeCookieOptions()).toMatchObject({
      httpOnly: true,
      sameSite: "strict",
      path: "/login/change-password",
      secure: false,
    });
    expect(passwordChangeCookieOptions().maxAge).toBeLessThanOrEqual(600);
    vi.stubEnv("NODE_ENV", "production");
    expect(passwordChangeCookieOptions().secure).toBe(true);
  });

  it("giá trị mã hoá; salt khác không giải mã được; sửa 1 ký tự ⇒ không có token", async () => {
    const jwe = await sealPasswordChange({ token: TOKEN, username: "a@b.vn" });
    expect(jwe).not.toContain(TOKEN);
    expect(jwe).not.toContain("a@b.vn");
    expect(await openPasswordChange(jwe)).toEqual({ token: TOKEN, username: "a@b.vn" });
    await expect(
      decode({ token: jwe, secret: AUTH_SECRET, salt: "authjs.session-token" }),
    ).rejects.toThrow();

    const phan = jwe.split(".");
    phan[3] = (phan[3][0] === "A" ? "B" : "A") + phan[3].slice(1);
    expect(await openPasswordChange(phan.join("."))).toBeNull();
  });

  it("TC-24 (b1) — quá exp ⇒ không có token, kể cả trong 15 s dung sai của decode", async () => {
    vi.useFakeTimers({ toFake: ["Date"] });
    const jwe = await sealPasswordChange({ token: TOKEN, username: "a@b.vn" });
    vi.setSystemTime(Date.now() + 601_000);
    expect(await openPasswordChange(jwe)).toBeNull();
  });
});

describe("D-429 ① (a) + D-435 — middleware xoá cookie khi mở /login", () => {
  const goi = (path: string, init: { method?: string; headers?: Record<string, string> } = {}) =>
    middleware(new NextRequest(`http://localhost:3000${path}`, init)).headers.get("set-cookie") ?? "";

  it("GET /login ⇒ Set-Cookie xoá đúng Path, kể cả request prefetch", () => {
    const prefetch = { "next-router-prefetch": "1", purpose: "prefetch" };
    for (const sc of [goi("/login"), goi("/login", { headers: prefetch })]) {
      expect(sc).toContain(`${PWCHANGE_COOKIE}=;`);
      expect(sc).toContain("Path=/login/change-password");
      expect(sc).toContain("Max-Age=0");
    }
  });

  it("POST /login và màn đổi mật khẩu không bị xoá", () => {
    expect(goi("/login", { method: "POST" })).toBe("");
    expect(goi("/login/change-password")).toBe("");
  });
});

describe("authorize — kênh đưa token về server action (§10.4.3, TC-27 b)", () => {
  const dangNhap = () => (gia.authorize as Authorize)({ username: "a@b.vn", password: CU });

  it("buộc đổi ⇒ lỗi riêng giữ token ở trường private", async () => {
    fetchGia.mockResolvedValue(
      tuChoi({ error_description: "ShouldChangePasswordOnNextLogin", changePasswordToken: TOKEN }),
    );
    const loi = (await dangNhap().catch((e: unknown) => e)) as PasswordChangeRequired;
    expect(loi).toBeInstanceOf(PasswordChangeRequired);
    expect(loi.held).toEqual({ token: TOKEN, username: "a@b.vn" });
    expect(loi.code).toBe("credentials");
    expect(`${loi.message}${loi.stack}${JSON.stringify(loi)}${String(loi.cause)}`).not.toContain(TOKEN);
  });

  it("buộc đổi mà thiếu token ⇒ 0024 (BR-011); sai mật khẩu ⇒ null", async () => {
    fetchGia.mockResolvedValueOnce(tuChoi({ error_description: "ShouldChangePasswordOnNextLogin" }));
    await expect(dangNhap()).rejects.toBeInstanceOf(PasswordChangeContactAdmin);
    fetchGia.mockResolvedValueOnce(tuChoi({ error_description: "Invalid username or password!" }));
    await expect(dangNhap()).resolves.toBeNull();
  });
});

describe("D-440 — server action đổi mật khẩu (TC-24, TC-25, BR-021, BR-022)", () => {
  it("#1 200 ⇒ /login?notice, bỏ token trả kèm, gửi đúng tham số", async () => {
    await giuToken();
    fetchGia.mockResolvedValue(traLoi(200, { access_token: "x", refresh_token: "y" }));
    await expect(doi()).rejects.toThrow("redirect:/login?notice=password-changed");
    expect(Object.fromEntries(fetchGia.mock.calls[0][1].body as URLSearchParams)).toMatchObject({
      username: "a@b.vn",
      password: CU,
      ChangePasswordToken: TOKEN,
      NewPassword: MOI,
    });
    expect(gia.set).toHaveLength(1);
    daXoaCookie();
  });

  it.each([
    "Invalid authenticator code!",
    " Invalid username or password! ",
    "ShouldChangePasswordOnNextLogin",
    "",
    undefined,
  ])("#2/#4 mô tả %j ⇒ 0020, xoá cookie", async (error_description) => {
    await giuToken();
    fetchGia.mockResolvedValue(tuChoi({ error_description }));
    await expect(doi()).rejects.toThrow("redirect:/login?error=pwchange-expired");
    daXoaCookie();
  });

  it("#3 mô tả khác ⇒ 0021 kèm nguyên chuỗi, xoá cookie", async () => {
    await giuToken();
    const lyDo = "Passwords must be at least 6 characters., Passwords must have one digit.";
    fetchGia.mockResolvedValue(tuChoi({ error_description: lyDo }));
    await expect(doi()).resolves.toEqual({ error: "policy", reason: lyDo, final: true });
    daXoaCookie();
  });

  it.each([
    ["5xx", () => Promise.resolve(traLoi(503, { error: "server_error", error_description: MOI }))],
    ["invalid_client", () => Promise.resolve(traLoi(401, { error: "invalid_client" }))],
    ["body hỏng", () => Promise.resolve(traLoi(400, `<html>${TOKEN}`))],
    ["lỗi mạng", () => Promise.reject(new Error(`ECONNREFUSED ${TOKEN}`))],
  ])("#5 %s ⇒ 0023, xoá cookie, log chỉ mã + status + error", async (_ten, phanHoi) => {
    await giuToken();
    fetchGia.mockImplementation(phanHoi);
    await expect(doi()).resolves.toEqual({ error: "unavailable", final: true });
    daXoaCookie();
    expect(log).toHaveLength(1);
    expect(log[0]).toMatch(/^eCommerce:Web:0023 status=\d+ error=[a-z_-]+$/);
  });

  it("TC-25 (b) xác nhận lệch ⇒ 0022, 0 lời gọi Host, cookie còn", async () => {
    await giuToken();
    await expect(doi(form("khac"))).resolves.toEqual({ error: "mismatch" });
    await expect(doi(form(MOI, ""))).resolves.toEqual({ error: "missing" });
    expect(fetchGia).not.toHaveBeenCalled();
    expect(gia.set).toHaveLength(0);
  });

  it.each([
    ["không có cookie", undefined],
    ["cookie rác", "cookie-rac.khong-phai.jwe"],
  ])("TC-24 / TC-25 (c) %s ⇒ 1 dòng 0020 hằng (D-443), 0 lời gọi Host", async (_ten, cookie) => {
    if (cookie) gia.jar.set(PWCHANGE_COOKIE, cookie);
    await expect(doi()).rejects.toThrow("redirect:/login?error=pwchange-expired");
    // So nguyên mảng đối số: không đối số nào ngoài chuỗi hằng ⇒ không lọt mật khẩu (BR-020).
    expect(vi.mocked(console.warn).mock.calls).toEqual([["eCommerce:Web:0020 source=action-no-token"]]);
    expect(console.error).not.toHaveBeenCalled();
    expect(console.log).not.toHaveBeenCalled();
    expect(fetchGia).not.toHaveBeenCalled();
    daXoaCookie();
  });
});

describe("màn đổi mật khẩu — trạng thái (§10.4.5)", () => {
  const ve = (state?: ChangePasswordState) => {
    gia.state = state;
    return renderToStaticMarkup(
      createElement(
        NextIntlClientProvider,
        {
          locale: "vi",
          messages,
          timeZone: "Asia/Ho_Chi_Minh",
          children: createElement(ChangePasswordForm, { action: async () => ({}) }),
        },
      ),
    );
  };

  it("sẵn sàng: 3 ô password trống, đúng autoComplete", () => {
    const html = ve();
    expect(html.match(/type="password"/g)).toHaveLength(3);
    expect(html.match(/new-password/g)).toHaveLength(2);
    expect(html).toContain("current-password");
    expect(html).not.toContain("value=");
  });

  it("0022 giữ form; lỗi kết thúc gỡ form, còn 1 liên kết /login và lý do đã thoát HTML", () => {
    expect(ve({ error: "mismatch" })).toContain("<form");
    const html = ve({ error: "policy", reason: "<b>ly do</b>", final: true });
    expect(html).not.toContain("<form");
    expect(html).not.toContain("<input");
    expect(html).not.toContain("<button");
    expect(html.match(/href="/g)).toHaveLength(1);
    expect(html).toContain('href="/login"');
    expect(html).toContain("&lt;b&gt;ly do&lt;/b&gt;");
    expect(html).toContain(messages.auth.changePassword.notChanged);
    expect(html).toContain('role="alert"');
  });

  it("TC-24 (c) — GET không token ⇒ redirect; lượt render sau server action thì không", async () => {
    await expect(ChangePasswordPage()).rejects.toThrow("redirect:/login?error=pwchange-expired");
    gia.headers = new Headers({ "next-action": "abc" });
    await expect(ChangePasswordPage()).resolves.toBeTruthy();
    expect(gia.set).toHaveLength(0);
    expect(console.warn).not.toHaveBeenCalled(); // `D-443`: GET trang không log
  });
});

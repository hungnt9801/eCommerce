/**
 * `WEB-001` `TC-23` — `changePasswordToken` và mật khẩu không lộ ra URL, HTML/RSC, web storage,
 * `document.cookie`, log BFF, log Host (`BR-WEB-001-020`, `NFR-WEB-001-015`; `D-434`, `D-436`, `D-437`, `D-439`).
 *
 * Chạy hai lượt bằng `playwright.host-log.config.ts`: lượt 1 = cấu hình log của repo (vế a), lượt 2 = mọi mức
 * log của Host đè về `Trace` (vế b). Host và Next là tiến trình mới của đúng lượt đó, log ghi ra tệp.
 */
import fs from "node:fs";
import path from "node:path";
import { decode } from "next-auth/jwt";
import { expect, test, type Page, type Request, type Response } from "@playwright/test";
import { BUSINESS, WEB } from "../support/env";

const COOKIE_TOKEN = "ecommerce.pwchange";
const DISPATCHER = "OpenIddict.Server.OpenIddictServerDispatcher";
/** Hạn chờ đọc xong body của mọi phản hồi đã thấy, bằng `expect.timeout` của cấu hình (`D-649` ①(3)(a)). */
const HAN_DOC_MS = 15_000;
/** Mạng "lặng": không còn request dở và không có sự kiện mới trong khoảng này (bằng `networkidle`). */
const LANG_MS = 500;
/** Mã màu ANSI (log Next có màu). */
const ANSI = new RegExp(`${String.fromCharCode(27)}\\[[0-9;]*m`, "g");

function batBuocEnv(ten: string): string {
  const v = process.env[ten];
  if (!v) throw new Error(`TC-23: thiếu biến ${ten} (chạy bằng playwright.host-log.config.ts).`);
  return v;
}

const LUOT = batBuocEnv("TC23_LUOT");

/** Giá trị Next đang dùng: biến môi trường, rồi các tệp `.env*` theo thứ tự ưu tiên của `next start`. */
function bienCuaNext(ten: string, macDinh: string): string {
  if (process.env[ten]) return process.env[ten];
  for (const tep of [".env.production.local", ".env.local", ".env.production", ".env"]) {
    const duong = path.join(__dirname, "..", "..", tep);
    if (!fs.existsSync(duong)) continue;
    const m = new RegExp(`^\\s*${ten}\\s*=\\s*(.*)$`, "m").exec(fs.readFileSync(duong, "utf8"));
    if (m) return m[1].trim().replace(/^(['"])(.*)\1$/, "$2");
  }
  return macDinh;
}

/** Đưa mọi cách mã hoá thường gặp (ANSI, `\uXXXX` của JSON, `%XX`, entity HTML) về ký tự gốc. */
function chuanHoa(s: string): string {
  const kyTu = (hex: string) => String.fromCharCode(parseInt(hex, 16));
  return s
    .replace(ANSI, "")
    .replace(/\\u([0-9a-fA-F]{4})/g, (_, h: string) => kyTu(h))
    .replace(/&#x([0-9a-fA-F]+);/g, (_, h: string) => kyTu(h))
    .replace(/&#(\d+);/g, (_, d: string) => String.fromCharCode(Number(d)))
    .replace(/%([0-9a-fA-F]{2})/g, (_, h: string) => kyTu(h));
}

type BanGhi = { muc: string; category: string; eventId: number; noiDung: string };

/** Console logger của .NET: dòng đầu `muc: category[id]`, các dòng thụt lề kế tiếp là thông điệp. */
function gomBanGhi(log: string): BanGhi[] {
  const ra: BanGhi[] = [];
  let dangGom: BanGhi | null = null;
  for (const dong of log.replace(ANSI, "").split(/\r?\n/)) {
    const dau = /^(trce|dbug|info|warn|fail|crit): (.+?)\[(\d+)\]/.exec(dong);
    if (dau) {
      dangGom = { muc: dau[1], category: dau[2], eventId: Number(dau[3]), noiDung: "" };
      ra.push(dangGom);
    } else if (dangGom && /^\s/.test(dong)) {
      dangGom.noiDung += `${dong}\n`;
    } else {
      dangGom = null;
    }
  }
  return ra;
}

const docTep = (p: string) => (fs.existsSync(p) ? fs.readFileSync(p, "utf8") : "");
const banGhiHost = () => gomBanGhi(docTep(batBuocEnv("TC23_HOST_LOG")));
const cuaDispatcher = (id: number) =>
  banGhiHost().filter((b) => b.category === DISPATCHER && b.eventId === id);

/** Khoá mức log tính **độc lập** từ `appsettings*.json` trong `HOST_BIN` (không dùng hàm của cấu hình chạy). */
function khoaMucLog(): string[] {
  const khoa = new Set<string>(["--logging:loglevel:default"]);
  for (const tep of ["appsettings.json", "appsettings.Development.json"]) {
    const goc = JSON.parse(
      fs.readFileSync(path.join(batBuocEnv("TC23_HOST_BIN"), tep), "utf8").replace(/^\uFEFF/, ""),
    ) as { Logging?: Record<string, Record<string, unknown>> };
    for (const [ten, giaTri] of Object.entries(goc.Logging ?? {})) {
      const laLogLevel = ten.toLowerCase() === "loglevel";
      const muc = (laLogLevel ? giaTri : (giaTri.LogLevel ?? {})) as Record<string, unknown>;
      const tienTo = laLogLevel ? "Logging:LogLevel" : `Logging:${ten}:LogLevel`;
      for (const cat of Object.keys(muc).filter((c) => !c.startsWith("//"))) {
        khoa.add(`--${tienTo}:${cat}`.toLowerCase());
      }
    }
  }
  return [...khoa];
}

/** Chỉ `pathname`; URL `data:`/`blob:` mang nội dung trong chính đường dẫn ⇒ chỉ in giao thức. */
function duongAnToan(url: string): string {
  const u = new URL(url);
  return u.protocol === "http:" || u.protocol === "https:" ? u.pathname : u.protocol;
}

/** Một dòng nhận dạng phản hồi: không kèm query, header, body (`D-649` ①(3)(a)). */
function moTaPhanHoi(res: Response, ketThuc: string | undefined): string {
  return (
    `${res.request().method()} ${res.status()} ${res.request().resourceType()} ${duongAnToan(res.url())} ` +
    `(requestfinished/requestfailed: ${ketThuc ?? "chưa thấy"})`
  );
}

/** Mọi thứ trình duyệt nhìn thấy được trong suốt luồng. */
async function theoDoi(page: Page) {
  const url: string[] = [];
  const trang: string[] = [];
  const dangDoc: { res: Response; xongDoc: boolean; viec: Promise<void> }[] = [];
  const ketThuc = new WeakMap<Request, "requestfinished" | "requestfailed">();
  const khongDocDuoc = { tong: 0, chuyenHuong: 0 };
  const demKhongDocDuoc = () => `${khongDocDuoc.tong} (trong đó 3xx=${khongDocDuoc.chuyenHuong})`;

  const dangBay = new Set<Request>();
  let lanCuoi = Date.now();
  const xongRequest = (r: Request, cach: "requestfinished" | "requestfailed") => {
    ketThuc.set(r, cach);
    dangBay.delete(r);
    lanCuoi = Date.now();
  };

  page.on("request", (r) => {
    dangBay.add(r);
    lanCuoi = Date.now();
    url.push(r.url());
  });
  page.on("framenavigated", (f) => url.push(f.url()));
  page.on("requestfinished", (r) => xongRequest(r, "requestfinished"));
  page.on("requestfailed", (r) => xongRequest(r, "requestfailed"));
  page.on("response", (res) => {
    const muc = { res, xongDoc: false, viec: Promise.resolve() };
    muc.viec = (async () => {
      const h = await res.allHeaders();
      url.push(h.location ?? "", h["x-action-redirect"] ?? "");
      // HTML, payload RSC, JSON; phản hồi redirect không có body.
      trang.push(
        await res.text().catch(() => {
          khongDocDuoc.tong += 1;
          if (res.status() >= 300 && res.status() < 400) khongDocDuoc.chuyenHuong += 1;
          return "";
        }),
      );
      muc.xongDoc = true;
    })();
    dangDoc.push(muc);
  });

  return {
    url,
    trang,
    demKhongDocDuoc,
    /**
     * Gọi trước khi `goto` rời tài liệu đang mở. Rời trang khi còn request dở (thường là prefetch của
     * `next/link`) thì Chromium có thể không phát `requestfinished`/`requestfailed` nữa và `text()` treo mãi
     * (`D-715` ①(4)). Chờ mạng lặng rồi đọc trọn mọi phản hồi; không lặng trong `HAN_DOC_MS` thì ca **đỏ**.
     */
    async docXongTruocKhiRoiTrang(): Promise<void> {
      const han = Date.now() + HAN_DOC_MS;
      while (dangBay.size > 0 || Date.now() - lanCuoi < LANG_MS) {
        if (Date.now() > han) {
          throw new Error(
            `TC-23: sau ${HAN_DOC_MS / 1000} s mạng chưa lặng trước khi rời trang, còn ${dangBay.size} request:\n` +
              [...dangBay].map((r) => `- ${r.method()} ${r.resourceType()} ${duongAnToan(r.url())}`).join("\n"),
          );
        }
        await page.waitForTimeout(50);
      }
      await this.xong();
    },
    /**
     * Chờ đọc xong body của mọi phản hồi đã thấy. `Response.text()` chờ phản hồi kết thúc và không có hạn
     * riêng ⇒ hết `HAN_DOC_MS` thì ca **đỏ** và nêu phản hồi còn treo: body chưa đọc là phần chưa được quét.
     */
    async xong(): Promise<void> {
      let henGio: NodeJS.Timeout | undefined;
      const kip = await Promise.race([
        Promise.all(dangDoc.map((m) => m.viec)).then(() => true),
        new Promise<boolean>((ok) => {
          henGio = setTimeout(() => ok(false), HAN_DOC_MS);
        }),
      ]).finally(() => clearTimeout(henGio));
      if (kip) return;

      const treo = dangDoc.filter((m) => !m.xongDoc);
      throw new Error(
        `TC-23: sau ${HAN_DOC_MS / 1000} s còn ${treo.length}/${dangDoc.length} phản hồi chưa đọc xong ` +
          `(không đọc được body: ${demKhongDocDuoc()}):\n` +
          treo.map((m) => `- ${moTaPhanHoi(m.res, ketThuc.get(m.res.request()))}`).join("\n"),
      );
    },
    /** Chụp DOM + storage + `document.cookie` của trang đang mở. */
    async chup(): Promise<void> {
      url.push(page.url());
      trang.push(await page.content());
      trang.push(
        await page.evaluate(() =>
          JSON.stringify({
            local: { ...window.localStorage },
            session: { ...window.sessionStorage },
            cookie: document.cookie,
          }),
        ),
      );
    },
  };
}

test(`TC-23 lượt ${LUOT} — token và mật khẩu không lộ ra URL/HTML/storage/log BFF/log Host`, async ({ page }) => {
  const thuMuc = path.dirname(batBuocEnv("TC23_HOST_LOG"));
  const tk = JSON.parse(fs.readFileSync(path.join(thuMuc, `tai-khoan-luot-${LUOT}.json`), "utf8")) as {
    email: string;
    matKhau: string;
    matKhauMoi: string;
  };
  const nhin = await theoDoi(page);

  const dangNhap = async (matKhau: string) => {
    await nhin.docXongTruocKhiRoiTrang();
    await page.goto("/login");
    await page.locator('input[name="username"]').fill(tk.email);
    await page.locator('input[name="password"]').fill(matKhau);
    await page.getByRole("button", { name: "Đăng nhập" }).click();
  };
  const dienVaGui = async (moi: string, xacNhan: string) => {
    await page.locator('input[name="currentPassword"]').fill(tk.matKhau);
    await page.locator('input[name="newPassword"]').fill(moi);
    await page.locator('input[name="confirmPassword"]').fill(xacNhan);
    await page.getByRole("button", { name: "Đổi mật khẩu" }).click();
  };

  // ── Đi hết luồng §10.4.2 ──────────────────────────────────────────────────────────────────────
  await dangNhap(tk.matKhau);
  await expect(page).toHaveURL(`${WEB}/login/change-password`);
  await nhin.chup();

  const giu = (await page.context().cookies()).filter((c) => c.name === COOKIE_TOKEN);
  expect(giu).toHaveLength(1);
  expect(giu[0].httpOnly).toBe(true);
  const payload = await decode({
    token: giu[0].value,
    secret: bienCuaNext("AUTH_SECRET", "dev-only-auth-secret-doi-o-production"),
    salt: COOKIE_TOKEN,
  });
  const token = String(payload?.cpt ?? "");
  // Đoạn chữ-số dài của token: không đổi qua mọi cách mã hoá URL/JSON/HTML.
  const manhToken = token.split(/[^A-Za-z0-9]+/).filter((m) => m.length >= 12);
  expect(manhToken.length, "token đã biết").toBeGreaterThan(0);

  await dienVaGui(tk.matKhauMoi, `${tk.matKhauMoi}x`);
  await expect(page.getByText("Mật khẩu xác nhận không khớp.")).toBeVisible();
  await nhin.chup();

  await dienVaGui(tk.matKhauMoi, tk.matKhauMoi);
  await expect(page).toHaveURL(`${WEB}/login?notice=password-changed`);
  await nhin.chup();

  await dangNhap(tk.matKhauMoi);
  await expect(page).toHaveURL(`${WEB}/${BUSINESS}`);
  await nhin.chup();
  await nhin.xong();

  // Host ghi log bất đồng bộ: chờ phản hồi token của lời gọi đổi và của lần đăng nhập lại.
  await expect
    .poll(() => cuaDispatcher(6142).filter((b) => b.noiDung.includes('"access_token"')).length)
    .toBeGreaterThanOrEqual(2);

  const logHost = docTep(batBuocEnv("TC23_HOST_LOG"));
  const logNext = docTep(batBuocEnv("TC23_NEXT_LOG"));
  const banGhi = banGhiHost();

  // ── Đúng tiến trình của lượt, log không rỗng ──────────────────────────────────────────────────
  expect(logHost.length).toBeGreaterThan(0);
  expect(logNext).toContain("next start");
  const yeuCau = cuaDispatcher(6075).map((b) => b.noiDung);
  const goiDangNhap = yeuCau.filter((n) => n.includes(tk.email) && !n.includes('"ChangePasswordToken"'));
  const goiDoi = yeuCau.filter((n) => n.includes(tk.email) && n.includes('"ChangePasswordToken"'));
  expect(goiDoi, "đúng một lời gọi đổi").toHaveLength(1);
  expect(goiDangNhap.length, "đăng nhập buộc đổi + đăng nhập lại").toBe(2);

  // ── 0 lộ ─────────────────────────────────────────────────────────────────────────────────────
  const noi: Record<string, string> = {
    URL: nhin.url.join("\n"),
    "HTML/RSC/storage/document.cookie": nhin.trang.join("\n"),
    "log BFF": logNext,
    "log Host": logHost,
  };
  const biMat: [string, string][] = [
    ...manhToken.map((m, i): [string, string] => [`token (đoạn ${i + 1})`, m]),
    ["mật khẩu mới", tk.matKhauMoi.replace(/!$/, "")],
    ["mật khẩu hiện tại", tk.matKhau.replace(/!$/, "")],
  ];
  // Không dùng `toContain` trên cả log: khi đỏ chỉ in nơi lộ, không in giá trị bí mật lẫn toàn bộ log.
  const lo: string[] = [];
  for (const [noiDo, chuoi] of Object.entries(noi)) {
    const sach = chuanHoa(chuoi);
    for (const [ten, giaTri] of biMat) {
      if (chuoi.includes(giaTri) || sach.includes(giaTri)) lo.push(`${ten} lộ ở ${noiDo}`);
    }
  }
  expect(lo).toEqual([]);

  // ── Đối chứng giữ log (`D-439` ①(3)) ─────────────────────────────────────────────────────────
  expect(goiDoi[0]).toMatch(/"ChangePasswordToken"\s*:\s*"\[DA-CHE\]"/);
  expect(
    cuaDispatcher(6142).filter((b) => /"changePasswordToken"\s*:\s*"\[DA-CHE\]"/.test(b.noiDung)).length,
    "dòng 6142 mang dấu che",
  ).toBeGreaterThanOrEqual(1);

  // ── Theo lượt (`D-436` ①(3)) ─────────────────────────────────────────────────────────────────
  const thamSo = (JSON.parse(docTep(batBuocEnv("TC23_HOST_ARGS"))) as { luot: number; args: string[] }).args;
  const soChiTiet = banGhi.filter((b) => b.muc === "trce" || b.muc === "dbug").length;
  if (LUOT === "1") {
    expect(thamSo).toEqual([]);
  } else {
    const daDe = new Set(thamSo.map((t) => t.toLowerCase().replace(/=trace$/, "")));
    expect(thamSo.every((t) => t.endsWith("=Trace"))).toBe(true);
    expect(khoaMucLog().filter((k) => !daDe.has(k))).toEqual([]);
    expect(soChiTiet, "đối chứng dương: Host thật sự chạy ở mức Trace").toBeGreaterThan(0);
  }

  const tang2 = banGhi.filter((b) => b.noiDung.includes("[CHE-TOAN-BO]")).length;
  console.log(
    `TC-23 lượt ${LUOT}: log Host ${logHost.length} ký tự, ${banGhi.length} bản ghi, trce/dbug=${soChiTiet}, ` +
      `6075=${yeuCau.length}, 6142=${cuaDispatcher(6142).length}, tầng 2=${tang2}, tham số=${thamSo.length}; ` +
      `log BFF ${logNext.length} ký tự; URL=${nhin.url.filter(Boolean).length}, đoạn token=${manhToken.length}, ` +
      `không đọc được body=${nhin.demKhongDocDuoc()}.`,
  );
});

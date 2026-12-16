import fs from "node:fs";
import path from "node:path";
import { defineConfig, devices } from "@playwright/test";
import { API, WEB } from "./e2e/support/env";

/**
 * **`WEB-001` `TC-23` — cấu hình riêng để quét log Host + log BFF** (`D-436`, `D-437`).
 *
 * Hai lượt, mỗi lượt một lần gọi `playwright test` (script `e2e` của `package.json` nối cả hai):
 *
 * - `--project=luot-1`: Host **không** nhận tham số log ⇒ nạp đúng `appsettings*.json` trong `HOST_BIN`.
 * - `--project=luot-2`: mọi khoá `Logging:…LogLevel:«cat»` của hai tệp đó (+ `Default`) bị đè thành `Trace`.
 *
 * Chọn lượt bằng `--project` thay vì `TC23_LUOT=1 playwright test` vì `pnpm` trên Windows chạy script qua
 * `cmd` (không hiểu dạng gán biến đứng đầu). Tệp này tự đặt `TC23_*` vào `process.env` để `globalSetup` và
 * worker kế thừa.
 *
 * Host và Next đều là **tiến trình mới** (`reuseExistingServer: false`): cổng 54275/3000 đang bận ⇒ đỏ.
 * Tắt server đang chạy tay trước, hoặc chạy qua `tools/e2e.ps1`. `retries: 0`: chạy lại trên cùng Host
 * sẽ sai tiền điều kiện (mật khẩu đã bị lượt trước đổi).
 *
 * Next: `next-auth` 5.0.0-beta.32 / `@auth/core` 0.41.3 chỉ bật debug qua `debug: true` trong mã
 * (`lib/init.js` mặc định `false`, không đọc biến môi trường) ⇒ vế "bật debug BFF" **không áp dụng**.
 */
const HOST_BIN = path.join(__dirname, "..", "..", "src", "eCommerce.HttpApi.Host", "bin", "Debug", "net10.0");
const THU_MUC_LOG = path.join(__dirname, "e2e", ".run", "host-log");

/** Lượt đang chạy: lấy từ `--project=luot-N` (tiến trình chính) hoặc `TC23_LUOT` (worker kế thừa). */
function chonLuot(): "1" | "2" {
  const tuDongLenh = new Set<string>();
  process.argv.forEach((thamSo, i) => {
    const ten = thamSo === "--project" ? process.argv[i + 1] : /^--project=(.*)$/.exec(thamSo)?.[1];
    const luot = ten === undefined ? undefined : /^luot-([12])$/.exec(ten)?.[1];
    if (luot) tuDongLenh.add(luot);
  });

  const tuMoiTruong = process.env.TC23_LUOT;
  const [tuProject] = tuDongLenh;
  const luot = tuProject ?? tuMoiTruong;

  if (
    tuDongLenh.size > 1 ||
    (tuProject && tuMoiTruong && tuProject !== tuMoiTruong) ||
    (luot !== "1" && luot !== "2")
  ) {
    throw new Error(
      "TC-23: mỗi lần chạy đúng MỘT lượt — dùng --project=luot-1 hoặc --project=luot-2 " +
        `(đang có --project=[${[...tuDongLenh].join(", ")}], TC23_LUOT=${tuMoiTruong ?? "(trống)"}).`,
    );
  }

  return luot;
}

/** Giá trị của khoá cấu hình .NET (không phân biệt hoa thường). */
function layMuc(doiTuong: unknown, ten: string): unknown {
  if (typeof doiTuong !== "object" || doiTuong === null) return undefined;
  return Object.entries(doiTuong).find(([k]) => k.toLowerCase() === ten.toLowerCase())?.[1];
}

/** Tham số lượt 2: tính từ `appsettings*.json` **trong `HOST_BIN`** lúc chạy, không ghi cứng category. */
function thamSoTrace(): string[] {
  const khoa = new Map<string, string>();
  const them = (k: string) => khoa.set(k.toLowerCase(), k);
  const themCategory = (tienTo: string, logLevel: unknown) => {
    if (typeof logLevel !== "object" || logLevel === null) return;
    // Khoá bắt đầu bằng "//" là chú thích trong appsettings, không phải category.
    Object.keys(logLevel)
      .filter((cat) => !cat.startsWith("//"))
      .forEach((cat) => them(`${tienTo}:${cat}`));
  };

  them("Logging:LogLevel:Default");

  for (const tep of ["appsettings.json", "appsettings.Development.json"]) {
    const noiDung = fs.readFileSync(path.join(HOST_BIN, tep), "utf8").replace(/^\uFEFF/, "");
    const logging = layMuc(JSON.parse(noiDung), "Logging");
    if (typeof logging !== "object" || logging === null) continue;

    for (const [ten, giaTri] of Object.entries(logging)) {
      if (ten.toLowerCase() === "loglevel") themCategory("Logging:LogLevel", giaTri);
      else themCategory(`Logging:${ten}:LogLevel`, layMuc(giaTri, "LogLevel"));
    }
  }

  return [...khoa.values()].map((k) => {
    // Tham số đi qua shell (cmd / sh) trong dấu nháy kép ⇒ chỉ nhận ký tự an toàn.
    if (!/^[A-Za-z0-9_.:*+-]+$/.test(k)) {
      throw new Error(`TC-23: khoá log có ký tự không đưa được vào dòng lệnh: ${k}`);
    }
    return `--${k}=Trace`;
  });
}

const LUOT = chonLuot();
const TEP_LOG_HOST = path.join(THU_MUC_LOG, `host-luot-${LUOT}.log`);
const TEP_LOG_NEXT = path.join(THU_MUC_LOG, `next-luot-${LUOT}.log`);
const TEP_THAM_SO = path.join(THU_MUC_LOG, `host-args-luot-${LUOT}.json`);
const THAM_SO_HOST = LUOT === "2" ? thamSoTrace() : [];

// Thư mục phải có trước khi shell mở tệp để chuyển hướng stdout.
fs.mkdirSync(THU_MUC_LOG, { recursive: true });
fs.writeFileSync(TEP_THAM_SO, `${JSON.stringify({ luot: Number(LUOT), args: THAM_SO_HOST }, null, 2)}\n`);

Object.assign(process.env, {
  TC23_LUOT: LUOT,
  TC23_HOST_BIN: HOST_BIN,
  TC23_HOST_LOG: TEP_LOG_HOST,
  TC23_HOST_ARGS: TEP_THAM_SO,
  TC23_NEXT_LOG: TEP_LOG_NEXT,
});

export default defineConfig({
  testDir: "./e2e/host-log",
  globalSetup: "./e2e/host-log/global-setup.ts",
  globalTeardown: "./e2e/host-log/global-teardown.ts",
  outputDir: path.join(THU_MUC_LOG, `test-results-luot-${LUOT}`),

  workers: 1,
  fullyParallel: false,
  retries: 0,
  forbidOnly: !!process.env.CI,

  timeout: 120_000,
  expect: { timeout: 15_000 },

  // Không dùng reporter `html` (sẽ đè báo cáo của lượt E2E chính).
  reporter: [["list"]],

  use: {
    baseURL: WEB,
    locale: "vi-VN",
    timezoneId: "Asia/Ho_Chi_Minh",
    // Trace/ảnh chụp giữ lại mật khẩu đã gõ trên đĩa ⇒ tắt cho bộ này.
    trace: "off",
    screenshot: "off",
    video: "off",
  },

  // Chỉ khai project của lượt đang chạy ⇒ không thể chạy hai lượt trên cùng một Host.
  projects: [{ name: `luot-${LUOT}`, use: { ...devices["Desktop Chrome"] } }],

  webServer: [
    {
      // stdout + stderr ra tệp (cú pháp chuyển hướng giống nhau ở cmd và sh).
      command: [
        "dotnet eCommerce.HttpApi.Host.dll",
        ...THAM_SO_HOST.map((thamSo) => `"${thamSo}"`),
        `> "${TEP_LOG_HOST}" 2>&1`,
      ].join(" "),
      cwd: HOST_BIN,
      url: `${API}/health-status`,
      reuseExistingServer: false,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: "Development",
        ASPNETCORE_URLS: API,
        AuthServer__Authority: API,
      },
    },
    {
      command: `pnpm start > "${TEP_LOG_NEXT}" 2>&1`,
      cwd: __dirname,
      url: `${WEB}/login`,
      reuseExistingServer: false,
      timeout: 120_000,
    },
  ],
});

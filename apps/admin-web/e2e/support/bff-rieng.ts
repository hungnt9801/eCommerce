/**
 * Một **BFF riêng** (`next start` từ bản build hiện tại, cổng ngẫu nhiên) có `AUTH_ISSUER` trỏ vào một proxy
 * đứng trước **Host thật**. Nhờ vậy các ca `WEB-001` §14.1 đo được đúng đường BFF ↔ Host:
 *
 * - đếm và đọc lời gọi `/connect/token` (khẳng định "0 lời gọi Host", "đúng 1 request", chuỗi lỗi Host trả);
 * - giả lập phản hồi mà Host thật không tự sinh được theo yêu cầu (thiếu token, token bị sửa, trả chậm);
 * - đọc log BFF (`eCommerce:Web:0020`/`0024`).
 *
 * Mặc định proxy chỉ chuyển tiếp nguyên văn. Chỉ lời gọi token đi qua proxy; trình duyệt không gọi proxy.
 */
import { spawn, execFileSync, type ChildProcess } from "node:child_process";
import http from "node:http";
import type { AddressInfo } from "node:net";
import net from "node:net";
import path from "node:path";
import { API } from "./env";

export type CheDoProxy =
  /** Chuyển tiếp nguyên văn. */
  | "thang"
  /** Gỡ `changePasswordToken` khỏi phản hồi của Host. */
  | "bo-token"
  /** Đổi 1 ký tự của `changePasswordToken` Host trả (BFF vẫn bọc nó trong JWE hợp lệ). */
  | "sua-token"
  /** Giữ lời gọi đổi mật khẩu `TRE_MS` trước khi chuyển tiếp. */
  | "tre";

export const TRE_MS = 1500;

export type LoiGoiToken = {
  params: URLSearchParams;
  /** Là lời gọi đổi mật khẩu (có tham số `ChangePasswordToken`). */
  doiMatKhau: boolean;
  status: number;
  /** Body **Host** trả (trước khi proxy sửa). */
  body: Record<string, unknown>;
};

export type BffRieng = {
  url: string;
  loiGoi: LoiGoiToken[];
  cheDo(che: CheDoProxy): void;
  lamSach(): void;
  log(): string;
  dong(): Promise<void>;
};

function congTrong(): Promise<number> {
  return new Promise((resolve, reject) => {
    const s = net.createServer();
    s.on("error", reject);
    s.listen(0, () => {
      const { port } = s.address() as AddressInfo;
      s.close(() => resolve(port));
    });
  });
}

function suaMotKyTu(token: string): string {
  const i = Math.floor(token.length / 2);
  return token.slice(0, i) + (token[i] === "A" ? "B" : "A") + token.slice(i + 1);
}

export async function moBffRieng(): Promise<BffRieng> {
  let che: CheDoProxy = "thang";
  const loiGoi: LoiGoiToken[] = [];

  const proxy = http.createServer((req, res) => {
    const manh: Buffer[] = [];
    req.on("data", (d: Buffer) => manh.push(d));
    req.on("end", () => {
      void (async () => {
        const than = Buffer.concat(manh).toString("utf8");
        const params = new URLSearchParams(than);
        const doiMatKhau = params.has("ChangePasswordToken");
        if (che === "tre" && doiMatKhau) await new Promise((r) => setTimeout(r, TRE_MS));

        const goc = await fetch(`${API}${req.url ?? ""}`, {
          method: req.method,
          headers: { "Content-Type": req.headers["content-type"] ?? "application/x-www-form-urlencoded" },
          body: req.method === "GET" || req.method === "HEAD" ? undefined : than,
        });
        const chuoi = await goc.text();
        let body: Record<string, unknown> = {};
        try {
          body = JSON.parse(chuoi) as Record<string, unknown>;
        } catch {
          // Body không phải JSON: chuyển tiếp nguyên văn.
        }
        loiGoi.push({ params, doiMatKhau, status: goc.status, body });

        let traVe = chuoi;
        if (typeof body.changePasswordToken === "string" && (che === "bo-token" || che === "sua-token")) {
          const sua = { ...body };
          if (che === "bo-token") delete sua.changePasswordToken;
          else sua.changePasswordToken = suaMotKyTu(body.changePasswordToken);
          traVe = JSON.stringify(sua);
        }
        res.writeHead(goc.status, { "Content-Type": goc.headers.get("content-type") ?? "application/json" });
        res.end(traVe);
      })().catch(() => {
        res.writeHead(502);
        res.end();
      });
    });
  });
  await new Promise<void>((resolve) => proxy.listen(0, "127.0.0.1", () => resolve()));
  const urlProxy = `http://127.0.0.1:${(proxy.address() as AddressInfo).port}`;

  const cong = await congTrong();
  const url = `http://localhost:${cong}`;
  const goc = path.join(__dirname, "..", "..");
  let nhatKy = "";
  const next: ChildProcess = spawn(
    process.execPath,
    [require.resolve("next/dist/bin/next"), "start", "-p", String(cong)],
    { cwd: goc, env: { ...process.env, NODE_ENV: "production", AUTH_ISSUER: urlProxy } },
  );
  next.stdout?.on("data", (d: Buffer) => (nhatKy += d.toString("utf8")));
  next.stderr?.on("data", (d: Buffer) => (nhatKy += d.toString("utf8")));

  const dong = async () => {
    if (next.pid !== undefined && next.exitCode === null) {
      if (process.platform === "win32") {
        try {
          execFileSync("taskkill", ["/pid", String(next.pid), "/T", "/F"], { stdio: "ignore" });
        } catch {
          // Tiến trình đã thoát giữa hai lệnh.
        }
      } else {
        next.kill("SIGKILL");
      }
    }
    proxy.closeAllConnections();
    await new Promise<void>((resolve) => proxy.close(() => resolve()));
  };

  const hetHan = Date.now() + 90_000;
  for (;;) {
    if (next.exitCode !== null || Date.now() > hetHan) {
      await dong();
      throw new Error(`BFF riêng không lên (cần \`pnpm build\`). Log:\n${nhatKy.slice(-2000)}`);
    }
    try {
      const res = await fetch(`${url}/login`, { signal: AbortSignal.timeout(3000) });
      if (res.ok) break;
    } catch {
      // Chưa nghe cổng.
    }
    await new Promise((r) => setTimeout(r, 500));
  }

  return {
    url,
    loiGoi,
    cheDo: (c) => {
      che = c;
    },
    lamSach: () => {
      che = "thang";
      loiGoi.length = 0;
      nhatKy = "";
    },
    log: () => nhatKy,
    dong,
  };
}

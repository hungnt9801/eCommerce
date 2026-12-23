/**
 * **API giả + BFF riêng cho đường tiền COD** (`SHP-003` §10, `W28-4`) — cùng khuôn `bff-rieng.ts`.
 *
 * Một `next start` ở cổng ngẫu nhiên trỏ `API_BASE_URL`/`AUTH_ISSUER` vào một máy chủ giả: trang đơn và BFF là mã
 * thật, chỉ API phía sau là giả. Không có adapter COD mô phỏng ở Host (`D-630`) nên Host thật chỉ trả được `0101`;
 * máy chủ giả cho phép dựng từng trạng thái yêu cầu, làm chậm và **đếm** mọi lời gọi ghi.
 * Không cần Host, DB hay Redis.
 *
 * `COD_E2E_DEV=1` ⇒ `next dev` (dịch thẳng từ mã nguồn) — dùng cho negative control, khỏi build lại mỗi đột biến.
 */
import { spawn, execFileSync, type ChildProcess } from "node:child_process";
import http from "node:http";
import type { AddressInfo } from "node:net";
import net from "node:net";
import path from "node:path";

export const BUSINESS_GIA = "230222";
export const ID_DON = "aaaaaaaa-0000-0000-0000-000000000001";
export const ID_VAN_DON = "bbbbbbbb-0000-0000-0000-000000000002";
export const ID_YEU_CAU = "cccccccc-0000-0000-0000-000000000003";

export type LoiGoiGhi = { path: string; body: Record<string, unknown> | null };
export type PhanHoiGia = { status?: number; body: unknown; treMs?: number };

export type YeuCauGia = Record<string, unknown> & { id: string; status: number };

export type ApiGiaCod = {
  /** URL của BFF (trình duyệt mở địa chỉ này). */
  url: string;
  /** Mọi lời gọi ghi (POST) tới API, theo thứ tự đến — ghi trước khi trả lời. */
  ghi: LoiGoiGhi[];
  /** Yêu cầu đang mở của vận đơn (`ShipmentCodDto.openAdjustment`). */
  datYeuCauMo(yc: YeuCauGia | null): void;
  /** Cách trả lời lời gọi ghi. */
  traLoi(xuLy: (goi: LoiGoiGhi) => PhanHoiGia): void;
  lamSach(): void;
  log(): string;
  dong(): Promise<void>;
};

export function yeuCauGia(status: number, them: Record<string, unknown> = {}): YeuCauGia {
  return {
    id: ID_YEU_CAU,
    shipmentId: ID_VAN_DON,
    status,
    attemptNo: 1,
    oldCodAmount: 250000,
    newCodAmount: 300000,
    currency: "VND",
    reason: "Khách thêm một món vào đơn",
    requestedBy: "dddddddd-0000-0000-0000-000000000004",
    requestedAtUtc: "2026-12-23T03:00:00Z",
    requiresOtp: true,
    otpAttemptCount: 0,
    otpExpiresAtUtc: new Date(Date.now() + 5 * 60_000).toISOString(),
    ...them,
  };
}

export function loiApi(status: number, code: string, data?: Record<string, string>): PhanHoiGia {
  return { status, body: { error: { code, message: code, data } } };
}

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

const don = {
  id: ID_DON,
  number: "DH-COD-E2E",
  fulfillmentStatus: 3,
  statusLabel: "Chờ thu gom",
  isCancelled: false,
  canCancel: false,
  allowedTransitions: [],
  lines: [],
  grandTotal: 250000,
  codAmount: 250000,
};

const vanDon = {
  id: ID_VAN_DON,
  orderId: ID_DON,
  status: 0,
  generation: 1,
  providerCode: "ghn",
  providerTrackingCode: "GHN-COD-E2E",
  codAmount: 250000,
  codCurrency: "VND",
  createdAtUtc: "2026-12-23T02:00:00Z",
  canCancel: false,
};

export async function moApiGiaCod(): Promise<ApiGiaCod> {
  const ghi: LoiGoiGhi[] = [];
  let yeuCauMo: YeuCauGia | null = null;
  let xuLy: (goi: LoiGoiGhi) => PhanHoiGia = () => loiApi(500, "eCommerce:E2E:ChuaDatPhanHoi");

  function doc(url: URL): { status: number; body: unknown } {
    const p = url.pathname;
    if (p === "/api/v1/system/permissions") {
      return { status: 200, body: { granted: (url.searchParams.get("names") ?? "").split(",").filter(Boolean) } };
    }
    if (p === `/api/v1/orders/${ID_DON}`) return { status: 200, body: don };
    if (p === `/api/v1/orders/${ID_DON}/history`) return { status: 200, body: { items: [] } };
    if (p === "/api/v1/shipping/shipments") return { status: 200, body: { items: [vanDon], totalCount: 1 } };
    if (p === `/api/v1/shipping/shipments/${ID_VAN_DON}/cod`) {
      return {
        status: 200,
        body: {
          shipmentId: ID_VAN_DON,
          codAmount: 250000,
          codCurrency: "VND",
          collectionStatus: 0,
          openAdjustment: yeuCauMo,
        },
      };
    }
    if (p === `/api/v1/shipping/shipments/${ID_VAN_DON}/cod-adjustments`) {
      return { status: 200, body: { items: yeuCauMo ? [yeuCauMo] : [], totalCount: yeuCauMo ? 1 : 0 } };
    }
    if (p.startsWith("/api/v1/shipping/")) return { status: 200, body: { items: [], totalCount: 0 } };
    return { status: 404, body: { error: { code: "eCommerce:E2E:KhongCo", message: p } } };
  }

  const api = http.createServer((req, res) => {
    const manh: Buffer[] = [];
    req.on("data", (d: Buffer) => manh.push(d));
    req.on("end", () => {
      void (async () => {
        const url = new URL(req.url ?? "/", "http://api-gia");
        const than = Buffer.concat(manh).toString("utf8");
        let tra: PhanHoiGia;
        if (url.pathname === "/connect/token") {
          tra = { body: { access_token: "e2e", refresh_token: "e2e", expires_in: 3600, token_type: "Bearer" } };
        } else if (req.method === "POST") {
          const goi: LoiGoiGhi = { path: url.pathname, body: than ? (JSON.parse(than) as Record<string, unknown>) : null };
          ghi.push(goi);
          tra = xuLy(goi);
        } else {
          tra = doc(url);
        }
        if (tra.treMs) await new Promise((r) => setTimeout(r, tra.treMs));
        res.writeHead(tra.status ?? 200, { "Content-Type": "application/json" });
        res.end(JSON.stringify(tra.body));
      })().catch(() => {
        res.writeHead(502);
        res.end();
      });
    });
  });
  await new Promise<void>((resolve) => api.listen(0, "127.0.0.1", () => resolve()));
  const urlApi = `http://127.0.0.1:${(api.address() as AddressInfo).port}`;

  const cong = await congTrong();
  const url = `http://localhost:${cong}`;
  const goc = path.join(__dirname, "..", "..");
  const dev = process.env.COD_E2E_DEV === "1";
  let nhatKy = "";
  const next: ChildProcess = spawn(
    process.execPath,
    [require.resolve("next/dist/bin/next"), dev ? "dev" : "start", "-p", String(cong)],
    { cwd: goc, env: { ...process.env, NODE_ENV: dev ? "development" : "production", API_BASE_URL: urlApi, AUTH_ISSUER: urlApi } },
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
    api.closeAllConnections();
    await new Promise<void>((resolve) => api.close(() => resolve()));
  };

  const hetHan = Date.now() + 150_000;
  for (;;) {
    if (next.exitCode !== null || Date.now() > hetHan) {
      await dong();
      throw new Error(`BFF COD không lên (cần \`pnpm build\`). Log:\n${nhatKy.slice(-2000)}`);
    }
    try {
      const res = await fetch(`${url}/login`, { signal: AbortSignal.timeout(60_000) });
      if (res.ok) break;
    } catch {
      // Chưa nghe cổng.
    }
    await new Promise((r) => setTimeout(r, 500));
  }

  return {
    url,
    ghi,
    datYeuCauMo: (yc) => {
      yeuCauMo = yc;
    },
    traLoi: (f) => {
      xuLy = f;
    },
    lamSach: () => {
      ghi.length = 0;
      yeuCauMo = null;
      xuLy = () => loiApi(500, "eCommerce:E2E:ChuaDatPhanHoi");
    },
    log: () => nhatKy,
    dong,
  };
}

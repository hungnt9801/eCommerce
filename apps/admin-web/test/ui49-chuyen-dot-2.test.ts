/**
 * **QA cho `UI-49` (WP-49, chuỗi `ui-1`)** — `U49-4`, nhánh `feat/ui-wp49-chuyen-dot-2`, phiên `N169`.
 *
 * Phủ phần **kiểm được bằng Vitest** của đợt 2 (`docs/ui/09-chuyen-dot-2.md` §1.4 BR-01…BR-30):
 * - **BR-01** — đúng 8 route + 4 component + 12 wrapper + 5 `loading.tsx` (§1.2), 0 route bị xoá.
 * - **BR-02 / BR-13 / BR-23** — 0 hex/rgb trong 12 tệp phạm vi; 0 import `recharts|chart.js|echarts|d3-|bwip|qrcode`;
 *   `package.json` 0 gói chart/mã vạch; `Chart` ánh xạ tone sang token.
 * - **BR-03** — giữ URL/tham số/API/`pageSize` của 8 route.
 * - **BR-04** — đủ 7 `data-testid` mới; giữ `data-testid="bill-print"`, `input[name=username|password]`.
 * - **BR-05** — page server không render trực tiếp `DataTable/Pagination/ExportButton/StatCard`;
 *   `Chart`/`PrintPreview`/`PrintTemplate` 0 `"use client"`; 12 wrapper đều client.
 * - **BR-08 / BR-09** — `OrderActions` 2 lời gọi `v1/orders/${orderId}/(transitions|cancel)`, 0 hex,
 *   `aria-expanded`/`aria-controls`; `OrderStatusBadge` 0 hex, tone → `ui-badge--*`.
 * - **BR-12** — `ExportCsvButton` còn export, `buildCsv` BOM + `;` + CRLF, call site giữ.
 * - **BR-14 / BR-15** — `Chart` phân giải `{id}-summary` theo `id` → `data-testid` → `"chart"`;
 *   nhánh empty không `role=alert` (ca id cụ thể đã có ở `packages/ui/src/patterns/Chart/Chart.test.tsx`).
 * - **BR-17** — `PrintPreview`/`PrintTemplate` 0 `useEffect`/`window`/`canvas` (in không phụ thuộc JS).
 * - **BR-18** — 0 gói mã vạch/QR; `PrintTemplate` có khe `barcodeSlot`/`qrSlot`; 2 route in không truyền.
 * - **BR-19** — `/login` giữ server action `login`, 2 nhánh redirect, 0 hex; form có `role=alert`.
 * - **BR-22** — i18n `vi` = `en`, khoá ASCII, 6 namespace; 0 chuỗi Việt ngoài comment (trừ 2 fallback lỗi cũ).
 * - **BR-24** — dashboard sentinel `null` ⇒ `ErrorState`; empty (`—`) ≠ error; `0` vẫn render `0`.
 * - **BR-29** — `schema.d.ts` còn `pageSize`; `/orders` giữ `pageSize=20`.
 *
 * 🔑 Hai kiểu test:
 * ① **Hành vi** — gọi thẳng async RSC `DashboardPage` với `@/lib/api` giả (giống `ui48-customer-staff.test.ts`),
 *    rồi duyệt cây element để khẳng định nhánh `ErrorState` vs dữ liệu và giá trị `—`/`0`.
 * ② **Tĩnh** — đọc mã nguồn cho các ràng buộc cấu trúc (danh sách tệp, token, selector, i18n).
 *
 * ⚠️ Ảnh/axe/E2E/no-JS/bundle/màn hẹp là **lượt 2 (`qa-2`)** — testplan §1 ghi 🟡, không bịa số ở đây.
 */
import { existsSync, readFileSync, readdirSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, describe, expect, it, vi } from "vitest";

// 📌 Vitest/esbuild biên dịch JSX của page Next theo runtime **classic**; `React` phải có trước khi
//    import động các server component (cùng kỹ thuật `ui48-customer-staff.test.ts`).
(globalThis as { React?: unknown }).React = ReactRuntime;

// 📌 Nạp nguội `@ecommerce/ui` trên Windows có thể vượt 30s khi chạy song song — đặt cho **thời gian
//    nạp module**, không phải nới ngưỡng hành vi sản phẩm.
vi.setConfig({ testTimeout: 90_000 });

const here = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(here, "../../..");

const apiMock = vi.hoisted(() => {
  const apiGetSafe = vi.fn();
  class ApiError extends Error {
    constructor(
      public readonly status: number,
      message: string,
      public readonly code: string | null = null,
    ) {
      super(message);
    }
  }
  return { apiGetSafe, ApiError };
});

vi.mock("@/lib/api", () => ({
  apiGet: vi.fn(),
  apiGetSafe: apiMock.apiGetSafe,
  ApiError: apiMock.ApiError,
}));

function boDich(ns?: string) {
  const fn = ((key: string, vars?: Record<string, unknown>) =>
    vars ? `${ns ?? ""}.${key}:${JSON.stringify(vars)}` : `${ns ?? ""}.${key}`) as ((
    key: string,
    vars?: Record<string, unknown>,
  ) => string) & { rich?: (key: string) => string };
  fn.rich = (key: string) => `${ns ?? ""}.${key}`;
  return fn;
}

vi.mock("next-intl/server", () => ({
  getTranslations: async (ns?: string) => boDich(ns),
  getLocale: async () => "vi",
}));

vi.mock("next-intl", () => ({
  useTranslations: (ns?: string) => boDich(ns),
}));

vi.mock("next/link", async () => {
  const react = await import("react");
  return {
    default: ({ href, children, ...rest }: { href?: unknown; children?: unknown }) =>
      react.createElement(
        "a",
        { href: typeof href === "string" ? href : "#", ...rest },
        children as never,
      ),
  };
});

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push() {}, replace() {}, refresh() {}, back() {}, prefetch() {} }),
  usePathname: () => "/",
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect() {},
  notFound() {},
}));

// ── Danh sách phạm vi §1.2 (đường dẫn tương đối từ gốc repo) ────────────────────────────────
const ROUTES = [
  "apps/admin-web/app/[business]/order/manage/page.tsx",
  "apps/admin-web/app/[business]/order/manage/[id]/page.tsx",
  "apps/admin-web/app/[business]/product/item/page.tsx",
  "apps/admin-web/app/[business]/report/revenue/page.tsx",
  "apps/admin-web/app/[business]/print/bill/[id]/page.tsx",
  "apps/admin-web/app/[business]/inventory/bill/print/page.tsx",
  "apps/admin-web/app/login/page.tsx",
  "apps/admin-web/app/[business]/page.tsx",
] as const;

const COMPONENTS = [
  "apps/admin-web/components/order/OrderActions.tsx",
  "apps/admin-web/components/order/OrderStatusBadge.tsx",
  "apps/admin-web/components/report/ExportCsvButton.tsx",
  "apps/admin-web/components/report/StackedBarChart.tsx",
] as const;

const WRAPPERS = [
  "apps/admin-web/components/order/OrderFilterForm.tsx",
  "apps/admin-web/components/order/OrderListTable.tsx",
  "apps/admin-web/components/order/OrderLinesTable.tsx",
  "apps/admin-web/components/product/ProductFilterForm.tsx",
  "apps/admin-web/components/product/ProductListTable.tsx",
  "apps/admin-web/components/report/RevenueFilterForm.tsx",
  "apps/admin-web/components/report/RevenueTable.tsx",
  "apps/admin-web/components/report/RevenueExport.tsx",
  "apps/admin-web/components/report/RevenueStats.tsx",
  "apps/admin-web/components/dashboard/DashboardStats.tsx",
  "apps/admin-web/components/login/LoginForm.tsx",
  "apps/admin-web/components/print/PrintToolbar.tsx",
] as const;

const LOADINGS = [
  "apps/admin-web/app/[business]/order/manage/loading.tsx",
  "apps/admin-web/app/[business]/order/manage/[id]/loading.tsx",
  "apps/admin-web/app/[business]/product/item/loading.tsx",
  "apps/admin-web/app/[business]/report/revenue/loading.tsx",
  "apps/admin-web/app/[business]/loading.tsx",
] as const;

const SCOPE_FILES = [...ROUTES, ...COMPONENTS] as const;

const CHART_DIRS = [
  "packages/ui/src/patterns/Chart",
  "packages/ui/src/patterns/PrintPreview",
  "packages/ui/src/patterns/PrintTemplate",
] as const;

function doc(rel: string): string {
  return readFileSync(path.join(repoRoot, rel), "utf8");
}

function tonTai(rel: string): boolean {
  return existsSync(path.join(repoRoot, rel));
}

/** Bỏ comment để không đỏ oan vì hex/rgb/chuỗi trong ghi chú. */
function boComment(src: string): string {
  return src.replace(/\/\*[\s\S]*?\*\//g, "").replace(/^\s*\/\/.*$/gm, "");
}

function lietKeTep(dirRel: string): string[] {
  const out: string[] = [];
  const goc = path.join(repoRoot, dirRel);
  for (const ent of readdirSync(goc, { withFileTypes: true })) {
    const rel = `${dirRel}/${ent.name}`;
    if (ent.isDirectory()) out.push(...lietKeTep(rel));
    else out.push(rel);
  }
  return out;
}

// ── Duyệt cây element React (không render component con) ─────────────────────────────────────
type El = { type?: unknown; props?: Record<string, unknown> & { children?: unknown } };

function duyet(node: unknown, tham: (el: El) => void): void {
  if (node === null || node === undefined) return;
  if (Array.isArray(node)) {
    for (const con of node) duyet(con, tham);
    return;
  }
  if (typeof node !== "object") return;
  const el = node as El;
  if (!("type" in el) || !el.props) return;
  tham(el);
  duyet(el.props.children, tham);
}

function tenLoai(el: El): string {
  const t = el.type as { displayName?: string; name?: string; render?: { name?: string } } | string;
  if (typeof t === "string") return t;
  return (t?.displayName ?? t?.name ?? t?.render?.name ?? "").replace(/\d+$/, "");
}

function coTrongCay(node: unknown, ten: string): boolean {
  let thay = false;
  duyet(node, (el) => {
    if (tenLoai(el) === ten) thay = true;
  });
  return thay;
}

function timTheoLoai(node: unknown, ten: string): El[] {
  const ds: El[] = [];
  duyet(node, (el) => {
    if (tenLoai(el) === ten) ds.push(el);
  });
  return ds;
}

beforeEach(() => {
  apiMock.apiGetSafe.mockReset();
});

// ─────────────────────────────────────── BR-01 ─────────────────────────────────────────────
describe("BR-01 — đúng 8 route + 4 component + 12 wrapper + 5 loading (§1.2)", () => {
  it("8 route tồn tại (0 route bị xoá)", () => {
    for (const f of ROUTES) expect(tonTai(f), `thiếu route ${f}`).toBe(true);
  });

  it("4 component nghiệp vụ tồn tại", () => {
    for (const f of COMPONENTS) expect(tonTai(f), `thiếu component ${f}`).toBe(true);
  });

  it("12 wrapper + 5 loading.tsx tồn tại", () => {
    for (const f of WRAPPERS) expect(tonTai(f), `thiếu wrapper ${f}`).toBe(true);
    for (const f of LOADINGS) expect(tonTai(f), `thiếu loading ${f}`).toBe(true);
  });
});

// ─────────────────────────── BR-02 / BR-13 / BR-23 — token, 0 gói ───────────────────────────
describe("BR-02 / BR-13 / BR-23 — 0 hex/rgb, 0 gói chart/mã vạch", () => {
  it("12 tệp phạm vi 0 hex/rgb (sau bỏ comment)", () => {
    for (const f of SCOPE_FILES) {
      const src = boComment(doc(f));
      const hex = src.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [];
      const rgb = src.match(/rgba?\(/g) ?? [];
      expect(hex, `${f} có hex: ${hex.join(", ")}`).toEqual([]);
      expect(rgb, `${f} có rgb/rgba`).toEqual([]);
    }
  });

  it("Chart/PrintPreview/PrintTemplate 0 hex/rgb (kể cả CSS)", () => {
    for (const dir of CHART_DIRS) {
      for (const f of lietKeTep(dir)) {
        const src = doc(f);
        expect(src.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [], `${f} có hex`).toEqual([]);
        expect(src.match(/rgba?\(/g) ?? [], `${f} có rgb/rgba`).toEqual([]);
      }
    }
  });

  it("0 import thư viện chart/mã vạch trong packages/ui/src + app", () => {
    const cam = /recharts|chart\.js|echarts|from\s+"d3-|bwip|qrcode/i;
    for (const f of lietKeTep("packages/ui/src")) {
      if (!/\.(ts|tsx)$/.test(f)) continue;
      expect(cam.test(doc(f)), `${f} import thư viện bị cấm`).toBe(false);
    }
    const adminPkg = doc("apps/admin-web/package.json");
    const uiPkg = doc("packages/ui/package.json");
    expect(cam.test(adminPkg)).toBe(false);
    expect(cam.test(uiPkg)).toBe(false);
  });

  it("Chart ánh xạ tone sang token (BR-13), không dùng thư viện", () => {
    const css = doc("packages/ui/src/patterns/Chart/Chart.css");
    const mong: Array<[string, string]> = [
      ["primary", "--action-primary"],
      ["secondary", "--link-text"],
      ["tertiary", "--text-muted-strong"],
      ["success", "--success"],
      ["warning", "--warning-on-soft"],
      ["danger", "--danger"],
      ["info", "--info-on-soft"],
    ];
    for (const [tone, token] of mong) {
      const khoi = new RegExp(`\\.ui-chart__tone--${tone}\\s*\\{[^}]*\\}`).exec(css);
      expect(khoi, `thiếu tone ${tone}`).not.toBeNull();
      expect(khoi?.[0]).toContain(`var(${token})`);
    }
    const src = doc("packages/ui/src/patterns/Chart/Chart.tsx");
    expect(src).toContain("yFromZero = true");
    expect(doc("packages/ui/src/patterns/Chart/chart-types.ts")).toContain("DEFAULT_CHART_WIDTH = 720");
    expect(doc("packages/ui/src/patterns/Chart/chart-types.ts")).toContain("DEFAULT_CHART_HEIGHT = 220");
  });
});

// ─────────────────────────────────────── BR-03 ─────────────────────────────────────────────
describe("BR-03 — giữ URL/tham số/API/pageSize của 8 route", () => {
  it("order/manage: PAGE_SIZE=20 + 8 tham số + 2 endpoint", () => {
    const src = doc("apps/admin-web/app/[business]/order/manage/page.tsx");
    expect(src).toContain("const PAGE_SIZE = 20;");
    expect(src).toContain("/api/v1/orders?");
    expect(src).toContain("/api/v1/orders/tabs?");
    for (const tham of ["tab", "q", "type", "source", "warehouseId", "from", "to", "page"]) {
      expect(src, `thiếu tham số ${tham}`).toContain(`"${tham}"`);
    }
  });

  it("order/manage/[id]: ?tab= + detail + history maxResultCount=50", () => {
    const src = doc("apps/admin-web/app/[business]/order/manage/[id]/page.tsx");
    expect(src).toContain("/api/v1/orders/${id}");
    expect(src).toContain("/api/v1/orders/${id}/history?maxResultCount=50");
    expect(src).toContain("?tab=${key}");
    for (const tab of ["info", "lines", "history"]) expect(src).toContain(`"${tab}"`);
  });

  it("product/item: q,status,page + pageSize=20 + endpoint", () => {
    const src = doc("apps/admin-web/app/[business]/product/item/page.tsx");
    expect(src).toContain("const pageSize = 20;");
    expect(src).toContain("/api/v1/products?");
    for (const tham of ["q", "status", "page"]) expect(src).toContain(`"${tham}"`);
  });

  it("report/revenue: tu,den,nguon,theoThang + 2 endpoint", () => {
    const src = doc("apps/admin-web/app/[business]/report/revenue/page.tsx");
    expect(src).toContain("/api/v1/reports/revenue?");
    expect(src).toContain("/api/v1/reports/orders/summary?");
    for (const tham of ["tu", "den", "nguon", "theoThang"]) {
      expect(src, `thiếu tham số ${tham}`).toContain(`"${tham}"`);
    }
  });

  it("2 route in giữ endpoint + giới hạn ids", () => {
    const bill = doc("apps/admin-web/app/[business]/print/bill/[id]/page.tsx");
    expect(bill).toContain("/api/v1/pos/bills/${id}");
    expect(bill).toContain('apiGetSafe<WarehouseDto[]>("/api/app/warehouse"');
    const kho = doc("apps/admin-web/app/[business]/inventory/bill/print/page.tsx");
    expect(kho).toContain("const TOI_DA_PHIEU = 20;");
    expect(kho).toContain("/api/v1/stock/bills/${id}");
    expect(kho).toContain("/api/v1/stock/bills/${id}/lines");
    expect(kho).toContain('"/api/app/warehouse"');
  });

  it("login giữ next + dashboard giữ 2 lời gọi read-model", () => {
    const login = doc("apps/admin-web/app/login/page.tsx");
    expect(login).toContain('formData.get("next")');
    const dash = doc("apps/admin-web/app/[business]/page.tsx");
    expect(dash).toContain('"/api/v1/reports/dashboard"');
    expect(dash).toContain("/api/v1/reports/revenue?");
  });
});

// ─────────────────────────────────────── BR-04 ─────────────────────────────────────────────
describe("BR-04 — giữ selector + 7 data-testid mới", () => {
  it("đủ 7 data-testid mới trên 8 route/form", () => {
    const tatCa = [...ROUTES, ...WRAPPERS].map(doc).join("\n");
    for (const id of [
      "order-list",
      "order-detail",
      "product-list",
      "report-revenue",
      "print-bill",
      "dashboard",
      "login-form",
    ]) {
      expect(tatCa, `thiếu data-testid="${id}"`).toContain(`data-testid="${id}"`);
    }
  });

  it("giữ bill-print + input name=username|password", () => {
    const kho = doc("apps/admin-web/app/[business]/inventory/bill/print/page.tsx");
    expect(kho).toContain('data-testid="bill-print"');
    const form = doc("apps/admin-web/components/login/LoginForm.tsx");
    expect(form).toContain('name="username"');
    expect(form).toContain('name="password"');
    expect(form).toContain('name="next"');
  });
});

// ─────────────────────────────────────── BR-05 ─────────────────────────────────────────────
describe("BR-05 — ranh giới RSC/client", () => {
  it("Chart/PrintPreview/PrintTemplate là server component", () => {
    for (const dir of CHART_DIRS) {
      for (const f of lietKeTep(dir)) {
        expect(doc(f).includes('"use client"'), `${f} có "use client"`).toBe(false);
      }
    }
  });

  it("page server không render trực tiếp DataTable/Pagination/ExportButton/StatCard", () => {
    const cam = /<DataTable|<Pagination|<ExportButton|<StatCard/;
    for (const f of [
      "apps/admin-web/app/[business]/order/manage/page.tsx",
      "apps/admin-web/app/[business]/order/manage/[id]/page.tsx",
      "apps/admin-web/app/[business]/product/item/page.tsx",
      "apps/admin-web/app/[business]/report/revenue/page.tsx",
      "apps/admin-web/app/[business]/page.tsx",
    ]) {
      expect(cam.test(doc(f)), `${f} render pattern có hàm trực tiếp`).toBe(false);
    }
  });

  it("12 wrapper đều có \"use client\"", () => {
    for (const f of WRAPPERS) {
      expect(doc(f).trimStart().startsWith('"use client"'), `${f} thiếu "use client"`).toBe(true);
    }
  });
});

// ─────────────────────────────────── BR-08 / BR-09 ─────────────────────────────────────────
describe("BR-08 — OrderActions giữ 2 lời gọi + 0 hex + disclosure", () => {
  it("đúng 2 endpoint transitions|cancel, 0 hex, aria-expanded/aria-controls", () => {
    const src = doc("apps/admin-web/components/order/OrderActions.tsx");
    const goi = src.match(/v1\/orders\/\$\{orderId\}\/(transitions|cancel)/g) ?? [];
    expect(goi).toHaveLength(2);
    expect(src.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [], "OrderActions còn hex").toEqual([]);
    expect(src).toContain("aria-expanded={hienHuy}");
    expect(src).toContain('aria-controls="order-cancel-panel"');
    expect(src).toContain("<Alert");
    expect(src).toContain("<Card");
    expect(src).toContain("<FormField");
  });
});

describe("BR-09 — OrderStatusBadge dùng Badge token", () => {
  it("0 hex + gọi Badge; mỗi tone ra đúng ui-badge--*", async () => {
    const src = doc("apps/admin-web/components/order/OrderStatusBadge.tsx");
    expect(src.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [], "OrderStatusBadge còn hex").toEqual([]);
    expect(src).toContain("Badge");

    const { OrderStatusBadge } = await import("@/components/order/OrderStatusBadge");
    const truongHop: Array<[number | null, boolean, string]> = [
      [5, false, "ui-badge--success"],
      [7, false, "ui-badge--warning"],
      [6, false, "ui-badge--danger"],
      [3, false, "ui-badge--info"],
      [1, false, "ui-badge--neutral"],
      [null, true, "ui-badge--danger"],
    ];
    for (const [status, huy, lop] of truongHop) {
      const html = renderToStaticMarkup(
        createElement(OrderStatusBadge, { label: "Nhãn", status, isCancelled: huy }),
      );
      expect(html, `status=${status} phải ra ${lop}`).toContain(lop);
    }
  });
});

// ─────────────────────────────────────── BR-12 ─────────────────────────────────────────────
describe("BR-12 — ExportCsvButton adapter giữ CSV BOM + ; + CRLF", () => {
  it("còn export function + props + call site report/revenue", () => {
    const src = doc("apps/admin-web/components/report/ExportCsvButton.tsx");
    expect(src).toContain("export function ExportCsvButton");
    for (const prop of ["fileName", "headers", "rows", "label"]) {
      expect(src).toContain(prop);
    }
    expect(src).toContain("buildCsv(headers, rows)");
    const page = doc("apps/admin-web/app/[business]/report/revenue/page.tsx");
    expect(page).toContain('csvFileName("doanh-thu", ky)');
    expect(page).toContain("<RevenueExport");
  });

  it("buildCsv bắt đầu BOM, dùng dấu ; và CRLF", async () => {
    const { buildCsv } = await import("@/lib/report");
    const csv = buildCsv(["A", "B"], [["1", "2"]]);
    expect(csv.startsWith("﻿")).toBe(true);
    expect(csv).toContain("A;B");
    expect(csv).toContain("\r\n");
  });
});

// ─────────────────────────────────── BR-14 / BR-15 ─────────────────────────────────────────
describe("BR-14 / BR-15 — Chart id + bảng thay thế + empty ≠ lỗi", () => {
  it("Chart phân giải id theo D-382 và gắn aria-describedby", () => {
    const src = doc("packages/ui/src/patterns/Chart/Chart.tsx");
    expect(src).toContain("resolveChartId(id, dataTestId)");
    expect(src).toContain("aria-describedby={summaryId}");
    expect(src).toContain("<details");
    expect(src).toContain("<ChartTable");
    const types = doc("packages/ui/src/patterns/Chart/chart-types.ts");
    expect(types).toContain('if (id !== undefined && id.length > 0) return id;');
    expect(types).toContain('if (dataTestId !== undefined && dataTestId.length > 0) return dataTestId;');
    expect(types).toContain('return "chart";');
    // Ca cụ thể (chart-summary / x-summary / doanhThu-summary) đã có ở gói UI:
    const testUi = doc("packages/ui/src/patterns/Chart/Chart.test.tsx");
    for (const ca of ['"chart-summary"', '"x-summary"', '"doanhThu-summary"']) {
      expect(testUi, `packages/ui test thiếu ${ca}`).toContain(ca);
    }
  });

  it("empty dùng labels.empty, không role=alert; loading aria-busy", () => {
    const src = doc("packages/ui/src/patterns/Chart/Chart.tsx");
    const khoiEmpty = src.slice(src.indexOf("if (data.length === 0)"), src.indexOf("const rowTotals"));
    expect(khoiEmpty).toContain("labels.empty");
    expect(khoiEmpty).not.toContain('role="alert"');
    const khoiLoading = src.slice(src.indexOf("if (loading)"), src.indexOf("if (data.length === 0)"));
    expect(khoiLoading).toContain('aria-busy="true"');
  });
});

// ─────────────────────────────────────── BR-17 ─────────────────────────────────────────────
describe("BR-17 — in không phụ thuộc JS (pattern server, 0 browser API)", () => {
  it("PrintPreview/PrintTemplate/Chart 0 useEffect/window/document/canvas", () => {
    for (const dir of CHART_DIRS) {
      for (const f of lietKeTep(dir)) {
        if (!/\.(ts|tsx)$/.test(f) || /\.test\.tsx?$/.test(f) || /\.stories\.tsx?$/.test(f)) continue;
        const src = boComment(doc(f));
        for (const cam of ["useEffect", "window.", "document.", "canvas"]) {
          expect(src.includes(cam), `${f} chứa ${cam}`).toBe(false);
        }
        expect(src.includes('"use client"'), `${f} có "use client"`).toBe(false);
      }
    }
  });
});

// ─────────────────────────────────────── BR-18 ─────────────────────────────────────────────
describe("BR-18 — khe barcode/QR, chưa dựng (D-376)", () => {
  it("PrintTemplate có barcodeSlot/qrSlot; route in không truyền; 0 gói", () => {
    const src = doc("packages/ui/src/patterns/PrintTemplate/PrintTemplate.tsx");
    expect(src).toContain("barcodeSlot?: ReactNode");
    expect(src).toContain("qrSlot?: ReactNode");
    for (const f of [
      "apps/admin-web/app/[business]/print/bill/[id]/page.tsx",
      "apps/admin-web/app/[business]/inventory/bill/print/page.tsx",
    ]) {
      const route = doc(f);
      expect(route.includes("barcodeSlot"), `${f} đang truyền barcodeSlot`).toBe(false);
      expect(route.includes("qrSlot"), `${f} đang truyền qrSlot`).toBe(false);
    }
    const pkgs = doc("apps/admin-web/package.json") + doc("packages/ui/package.json");
    expect(/bwip|qrcode|qr-code/i.test(pkgs)).toBe(false);
  });
});

// ─────────────────────────────────────── BR-19 ─────────────────────────────────────────────
describe("BR-19 — /login giữ server action + 2 nhánh redirect + Alert", () => {
  it("server action, redirect missing/invalid, 0 hex", () => {
    const src = doc("apps/admin-web/app/login/page.tsx");
    expect(src).toContain('"use server"');
    expect(src).toContain("async function login(formData: FormData)");
    expect(src).toContain("redirect(`/login?error=missing`)");
    expect(src).toContain("redirect(`/login?error=invalid&next=${encodeURIComponent(next)}`)");
    expect(src).toContain("action={login}");
    expect(src.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [], "login còn hex").toEqual([]);
  });

  it("form giữ name/type/autoComplete/required/defaultValue; lỗi ra role=alert", async () => {
    const formSrc = doc("apps/admin-web/components/login/LoginForm.tsx");
    expect(formSrc).toContain('type="email"');
    expect(formSrc).toContain('type="password"');
    expect(formSrc).toContain('autoComplete="username"');
    expect(formSrc).toContain('autoComplete="current-password"');
    expect(formSrc).toContain('defaultValue="admin@abp.io"');
    expect(formSrc).toContain("required");
    expect(formSrc).toContain('<Alert tone="danger">');

    const { LoginForm } = await import("@/components/login/LoginForm");
    const html = renderToStaticMarkup(
      createElement(LoginForm, {
        action: async () => {},
        next: "/demo",
        error: "missing",
      }),
    );
    expect(html).toContain('role="alert"');
  });
});

// ─────────────────────────────────────── BR-22 ─────────────────────────────────────────────
describe("BR-22 — i18n: vi = en, khoá ASCII, 0 chuỗi Việt ngoài comment", () => {
  it("vi và en cùng tập khoá, đúng 6 namespace, khoá ASCII", () => {
    const vi = JSON.parse(doc("apps/admin-web/messages/vi.json")) as Record<string, unknown>;
    const en = JSON.parse(doc("apps/admin-web/messages/en.json")) as Record<string, unknown>;
    const flatten = (node: Record<string, unknown>, prefix = ""): string[] =>
      Object.entries(node).flatMap(([k, v]) => {
        const full = prefix ? `${prefix}.${k}` : k;
        return v !== null && typeof v === "object" && !Array.isArray(v)
          ? flatten(v as Record<string, unknown>, full)
          : [full];
      });
    const kv = flatten(vi).sort();
    const ke = flatten(en).sort();
    expect(kv).toEqual(ke);
    expect(new Set(kv.map((k) => k.split(".")[0]))).toEqual(
      new Set(["common", "shell", "menu", "auth", "dashboard", "format"]),
    );
    for (const key of kv) expect(key, `khoá không ASCII: ${key}`).toMatch(/^[a-z][a-zA-Z0-9.]*$/);
  });

  it("không còn chuỗi Việt ngoài comment (trừ 2 fallback lỗi cũ có chủ)", () => {
    const viet = /[À-ỹ]/;
    // Nợ BR-22 (pre-existing từ N5/N6, ngoài delta U49-2): 2 câu fallback mã lỗi hiển thị trong
    // ErrorState. Ghi ở testplan §5, chủ `fe`; QA không sửa mã sản phẩm.
    const choPhep = new Set(["không gọi được API"]);
    const batThuong: string[] = [];
    for (const f of SCOPE_FILES) {
      const src = boComment(doc(f));
      for (const m of src.matchAll(/(['"`])((?:\\.|(?!\1)[\s\S])*?)\1/g)) {
        const noiDung = m[2];
        if (viet.test(noiDung) && !choPhep.has(noiDung.trim())) {
          batThuong.push(`${f}: ${noiDung.slice(0, 60)}`);
        }
      }
    }
    expect(batThuong).toEqual([]);
  });
});

// ─────────────────────────────────────── BR-24 ─────────────────────────────────────────────
describe("BR-24 / D-381 — dashboard: null sentinel ⇒ ErrorState; empty ≠ error; 0 vẫn là 0", () => {
  async function goiDashboard() {
    const { default: DashboardPage } = await import("@/app/[business]/page");
    return DashboardPage({ params: Promise.resolve({ business: "demo" }) });
  }

  function datTheoPath(kpi: unknown, doanhThu: unknown): void {
    apiMock.apiGetSafe.mockImplementation(async (duong: string) => {
      if (String(duong) === "/api/v1/reports/dashboard") return kpi;
      if (String(duong).startsWith("/api/v1/reports/revenue?")) return doanhThu;
      return null;
    });
  }

  it("kpi = null ⇒ ErrorState, không render DashboardStats", async () => {
    datTheoPath(null, { daTongHop: true, diem: [] });
    const cay = await goiDashboard();
    expect(coTrongCay(cay, "ErrorState")).toBe(true);
    expect(coTrongCay(cay, "DashboardStats")).toBe(false);
  });

  it("doanhThu 7 ngày = null ⇒ ErrorState (vô điều kiện)", async () => {
    datTheoPath({ ngayTongHopMoiNhat: "2026-12-01" }, null);
    const cay = await goiDashboard();
    expect(coTrongCay(cay, "ErrorState")).toBe(true);
  });

  it("empty (chưa tổng hợp) KHÔNG phải lỗi: — + 'chưa tổng hợp'", async () => {
    datTheoPath(
      {
        ngayTongHopMoiNhat: null,
        ngayTonKhoMoiNhat: null,
        doanhThuHomNay: 0,
        soHoaDonBanLeHomNay: 0,
        soDonHangHomNay: 0,
        tongKhaDung: 0,
      },
      { daTongHop: false, diem: [] },
    );
    const cay = await goiDashboard();
    expect(coTrongCay(cay, "ErrorState")).toBe(false);
    const stats = timTheoLoai(cay, "DashboardStats");
    expect(stats).toHaveLength(1);
    const items = (stats[0].props?.items ?? []) as Array<{ value: string }>;
    // Mock `next-intl` trả khoá; `common.notAvailable` chính là "—" trong `vi.json`.
    expect(items.map((i) => i.value)).toEqual([
      "common.notAvailable",
      "common.notAvailable",
      "common.notAvailable",
      "common.notAvailable",
    ]);
  });

  it("0 là giá trị hợp lệ: doanh thu 0 / COD 0 vẫn render 0", async () => {
    datTheoPath(
      {
        ngayTongHopMoiNhat: "2026-12-01",
        ngayTonKhoMoiNhat: "2026-12-01",
        doanhThuHomNay: 0,
        soHoaDonBanLeHomNay: 0,
        soDonHangHomNay: 0,
        tongKhaDung: 0,
      },
      { daTongHop: true, diem: [], tongSoChungTu: 0, tongDoanhThu: 0 },
    );
    const cay = await goiDashboard();
    expect(coTrongCay(cay, "ErrorState")).toBe(false);
    const stats = timTheoLoai(cay, "DashboardStats");
    const items = (stats[0].props?.items ?? []) as Array<{ value: string }>;
    expect(items.every((i) => i.value === "0"), `giá trị: ${items.map((i) => i.value).join(", ")}`).toBe(true);
  });
});

// ─────────────────────────────────────── BR-29 ─────────────────────────────────────────────
describe("BR-29 — không đổi nghiệp vụ/API", () => {
  it("schema.d.ts còn pageSize (không đổi DTO) + orders giữ pageSize=20", () => {
    const schema = doc("packages/api-client/src/schema.d.ts");
    expect(schema).toContain("pageSize?: number;");
    const src = doc("apps/admin-web/app/[business]/order/manage/page.tsx");
    expect(src).toContain("pageSize: PAGE_SIZE");
    expect(src).toContain("pageSize={PAGE_SIZE}");
  });
});

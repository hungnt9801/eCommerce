/**
 * **QA cho `UI-48` (WP-48, chuỗi `ui-1`)** — `U48-4`, nhánh `feat/ui-wp48-chuyen-dot-1`.
 *
 * Phủ phần **chưa có bằng chứng máy** của đợt 1 (§1.4 `docs/ui/08-chuyen-dot-1.md`):
 * - **BR-01** — đúng 11 route + 5 component + 8 wrapper + 3 `loading.tsx` (§1.2).
 * - **BR-02** — 0 import trực tiếp `radix-ui`/`cmdk`/`sonner`; 0 gói mới (`react-hook-form`).
 * - **BR-03** — `customer/list` giữ `pageSize=30`, `skipCount`/`maxResultCount`, tham số URL.
 * - **BR-17 + `D-372`** — sentinel `null` của 5 nguồn bắt buộc ⇒ `ErrorState` + "Thử lại";
 *   dữ liệu rỗng ⇒ KHÔNG `ErrorState`; `cuaToi = null` **hợp lệ**.
 * - **BR-18 / BR-20** — mọi checkbox ma trận quyền là primitive `Checkbox` có `aria-label` không rỗng;
 *   0 `<input type="checkbox">` tự viết.
 * - **BR-21** — 0 `FormItem`/`useForm`/`react-hook-form` trong 16 tệp phạm vi.
 * - **BR-23** — 0 hex/rgb trong 16 tệp `.tsx`.
 * - **BR-24** — `null`/`undefined` ⇒ `—`, `0` vẫn render `0` (điểm 0, dư nợ 0).
 *
 * 🔑 Hai kiểu test:
 * ① **Hành vi** — gọi thẳng async RSC page (server component là hàm async) với `@/lib/api` giả
 *    trả `null`/dữ liệu theo path, rồi duyệt **cây element** để khẳng định nhánh `ErrorState` vs
 *    nhánh dữ liệu. Nhánh render `null` **không** dựng N+1 request.
 * ② **Tĩnh** — đọc mã nguồn cho các ràng buộc cấu trúc (đúng danh sách tệp, 0 token cấm).
 *
 * ⚠️ RSC thật fetch server-side nên **không** mock HTTP 500 ở E2E; giới hạn này ghi ở testplan §5.
 * Negative control (xem testplan): bỏ `aria-label` trong `PermissionMatrix` ⇒ ca render đỏ;
 * đổi `loi` của `settings/staff` thành `false` ⇒ ca sentinel đỏ.
 */
import { existsSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, describe, expect, it, vi } from "vitest";

// 📌 Vitest/esbuild biên dịch JSX của page Next theo runtime **classic** (Next giữ `jsx: preserve`),
// nên `React` phải có mặt như biến toàn cục trước khi import động các server component.
(globalThis as { React?: unknown }).React = ReactRuntime;

// 📌 Import động RSC lần đầu phải transform cả `@ecommerce/ui`. Trên Windows, chạy song song 8 tệp
//    làm bước transform nguội vượt 30s ⇒ đặt 90s cho **thời gian nạp module**, không phải nới ngưỡng
//    hành vi (không có test nào chờ sự kiện/timeout của sản phẩm).
vi.setConfig({ testTimeout: 90_000 });

const here = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(here, "../../..");
const webRoot = path.join(repoRoot, "apps/admin-web");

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
  apiGetSafe: apiMock.apiGetSafe,
  ApiError: apiMock.ApiError,
}));

vi.mock("next-intl/server", () => ({
  getTranslations: async (ns?: string) => (key: string, vars?: Record<string, unknown>) =>
    vars ? `${ns ?? ""}.${key}:${JSON.stringify(vars)}` : `${ns ?? ""}.${key}`,
}));

vi.mock("next-intl", () => ({
  useTranslations: (ns?: string) => (key: string, vars?: Record<string, unknown>) =>
    vars ? `${ns ?? ""}.${key}:${JSON.stringify(vars)}` : `${ns ?? ""}.${key}`,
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
  useRouter: () => ({
    push() {},
    replace() {},
    refresh() {},
    back() {},
    prefetch() {},
  }),
  usePathname: () => "/",
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect() {},
  notFound() {},
}));

const ROUTES = [
  "notifications/templates/page.tsx",
  "notifications/templates/new/page.tsx",
  "notifications/templates/[id]/page.tsx",
  "notifications/queue/page.tsx",
  "notifications/batches/page.tsx",
  "promotion/page.tsx",
  "promotion/new/page.tsx",
  "promotion/[id]/page.tsx",
  "customer/list/page.tsx",
  "customer/[id]/page.tsx",
  "settings/staff/page.tsx",
] as const;

const COMPONENTS = [
  "promotion/TreeBuilder.tsx",
  "customer/CareForm.tsx",
  "customer/SegmentForm.tsx",
  "settings/PermissionMatrix.tsx",
  "settings/ScopeSelect.tsx",
] as const;

const WRAPPERS = [
  "promotion/PromotionFilterForm.tsx",
  "promotion/PromotionListTable.tsx",
  "customer/CustomerFilterForm.tsx",
  "customer/CustomerListTable.tsx",
  "customer/CustomerTabTables.tsx",
  "settings/StaffListTable.tsx",
  "notifications/QueueFilterForm.tsx",
  "notifications/QueuePager.tsx",
] as const;

const LOADINGS = [
  "customer/list/loading.tsx",
  "customer/[id]/loading.tsx",
  "settings/staff/loading.tsx",
] as const;

const SCOPE_FILES = [
  ...ROUTES.map((f) => `apps/admin-web/app/[business]/${f}`),
  ...COMPONENTS.map((f) => `apps/admin-web/components/${f}`),
  ...WRAPPERS.map((f) => `apps/admin-web/components/${f}`),
  ...LOADINGS.map((f) => `apps/admin-web/app/[business]/${f}`),
] as const;

function doc(rel: string): string {
  return readFileSync(path.join(repoRoot, rel), "utf8");
}

/** Bỏ comment để không đỏ oan vì hex/rgb trong ghi chú. */
function boComment(src: string): string {
  return src.replace(/\/\*[\s\S]*?\*\//g, "").replace(/^\s*\/\/.*$/gm, "");
}

/** Duyệt cây element React (không render component con). */
type El = { type?: unknown; props?: { children?: unknown } };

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
  // Vite/esbuild đổi tên binding trùng (`ErrorState` → `ErrorState2`) ⇒ chuẩn hoá hậu tố số.
  return (t?.displayName ?? t?.name ?? t?.render?.name ?? "").replace(/\d+$/, "");
}

function coTrongCay(node: unknown, ten: string): boolean {
  let thay = false;
  duyet(node, (el) => {
    if (tenLoai(el) === ten) thay = true;
  });
  return thay;
}

const TRANSLATE = (ns?: string) => (key: string, vars?: Record<string, unknown>) =>
  vars ? `${ns ?? ""}.${key}:${JSON.stringify(vars)}` : `${ns ?? ""}.${key}`;

beforeEach(() => {
  apiMock.apiGetSafe.mockReset();
});

describe("BR-01 — đúng 11 route + 5 component + 8 wrapper + 3 loading (§1.2)", () => {
  it("11 route tồn tại", () => {
    for (const f of ROUTES) {
      const full = path.join(webRoot, "app/[business]", f);
      expect(existsSync(full), `thiếu route ${f}`).toBe(true);
    }
  });

  it("5 component phụ tồn tại", () => {
    for (const f of COMPONENTS) {
      const full = path.join(webRoot, "components", f);
      expect(existsSync(full), `thiếu component ${f}`).toBe(true);
    }
  });

  it("8 wrapper client + 3 loading.tsx tồn tại", () => {
    for (const f of WRAPPERS) {
      expect(existsSync(path.join(webRoot, "components", f)), `thiếu wrapper ${f}`).toBe(true);
    }
    for (const f of LOADINGS) {
      expect(existsSync(path.join(webRoot, "app/[business]", f)), `thiếu loading ${f}`).toBe(true);
    }
  });
});

describe("BR-02 — ranh giới tầng: 0 import trực tiếp + 0 gói mới", () => {
  it("16 tệp phạm vi không import radix-ui/cmdk/sonner trực tiếp", () => {
    const CAM = ["from \"radix-ui\"", "from \"@radix-ui", "from \"cmdk\"", "from \"sonner\""];
    for (const f of SCOPE_FILES) {
      const src = doc(f);
      for (const token of CAM) {
        expect(src.includes(token), `${f} import trực tiếp ${token}`).toBe(false);
      }
    }
  });

  it("package.json không thêm react-hook-form / jsdom / @testing-library", () => {
    const pkg = JSON.parse(doc("apps/admin-web/package.json")) as {
      dependencies?: Record<string, string>;
      devDependencies?: Record<string, string>;
    };
    const goi = Object.keys({ ...pkg.dependencies, ...pkg.devDependencies });
    for (const cam of ["react-hook-form", "jsdom", "@testing-library/react"]) {
      expect(goi, `gói mới bị cấm: ${cam}`).not.toContain(cam);
    }
  });
});

describe("BR-03 — customer/list giữ URL/tham số/API/pageSize=30", () => {
  it("giữ pageSize=30 + skipCount/maxResultCount + tham số q,tab,type,levelId,conNo,page", () => {
    const src = doc("apps/admin-web/app/[business]/customer/list/page.tsx");
    expect(src).toContain("const PAGE_SIZE = 30;");
    expect(src).toContain('qs.set("skipCount"');
    expect(src).toContain('qs.set("maxResultCount"');
    for (const tham of ["q", "tab", "type", "levelId", "conNo", "page"]) {
      expect(src, `thiếu tham số ${tham}`).toContain(`"${tham}"`);
    }
    expect(src).toContain("`/api/v1/customers?${qsTab.toString()}`");
  });
});

describe("BR-21 — FormField là chuẩn form; 0 FormItem/useForm/react-hook-form", () => {
  it("16 tệp phạm vi không chứa FormItem/useForm/react-hook-form", () => {
    for (const f of SCOPE_FILES) {
      const src = doc(f);
      for (const token of ["FormItem", "useForm", "react-hook-form"]) {
        expect(src.includes(token), `${f} chứa ${token}`).toBe(false);
      }
    }
  });
});

describe("BR-23 — chỉ token: 0 hex/rgb trong 16 tệp phạm vi", () => {
  it("không có mã màu thô (bỏ comment)", () => {
    for (const f of SCOPE_FILES) {
      const src = boComment(doc(f));
      const hex = src.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [];
      const rgb = src.match(/rgba?\(/g) ?? [];
      expect(hex, `${f} có hex: ${hex.join(", ")}`).toEqual([]);
      expect(rgb, `${f} có rgb/rgba`).toEqual([]);
    }
  });
});

describe("BR-18 + BR-20 — checkbox ma trận quyền có tên truy cập", () => {
  it("không còn <input type=\"checkbox\"> tự viết trong PermissionMatrix", () => {
    const src = doc("apps/admin-web/components/settings/PermissionMatrix.tsx");
    expect(/<input\b/.test(src), "PermissionMatrix còn <input> tự viết").toBe(false);
    expect(/\btype\s*=\s*["']checkbox["']/.test(src)).toBe(false);
  });

  it("mọi <Checkbox> có aria-label lấy từ matrix.cell(permission, role)", () => {
    const src = doc("apps/admin-web/components/settings/PermissionMatrix.tsx");
    const khoi = src.split("<Checkbox").slice(1);
    expect(khoi.length, "không tìm thấy <Checkbox> nào").toBeGreaterThan(0);
    for (const doan of khoi) {
      const than = doan.split("/>")[0] ?? doan;
      expect(than).toContain('aria-label={t("matrix.cell"');
      expect(than).toContain("matrix.cell");
      expect(than).toContain("permission:");
      expect(than).toContain("role:");
    }
  });

  it("render thật: mỗi checkbox có aria-label không rỗng (2 quyền × 2 vai trò = 4)", async () => {
    const { PermissionMatrix } = await import("@/components/settings/PermissionMatrix");
    const html = renderToStaticMarkup(
      createElement(PermissionMatrix, {
        matrix: {
          roles: ["Admin", "Staff"],
          groups: [
            {
              name: "Khách hàng",
              permissions: [
                { name: "Customer.View", displayName: "Xem khách" },
                { name: "Customer.Edit", displayName: "Sửa khách" },
              ],
            },
          ],
          grantedByRole: { Admin: ["Customer.View"], Staff: [] },
        },
      } as never),
    );

    const hopLe = [...html.matchAll(/<(?:button|span)[^>]*role="checkbox"[^>]*>/g)].map((m) => m[0]);
    // Radix Checkbox render `button role="checkbox"` — đếm đủ 2×2 ô.
    const nut = [...html.matchAll(/<button[^>]*role="checkbox"[^>]*>/g)].map((m) => m[0]);
    expect(nut.length, `số checkbox render = ${nut.length}; mã chứa role="checkbox": ${hopLe.length}`).toBe(4);
    for (const tag of nut) {
      const nhan = /aria-label="([^"]*)"/.exec(tag);
      expect(nhan, `checkbox thiếu aria-label: ${tag}`).not.toBeNull();
      expect((nhan?.[1] ?? "").trim().length, `aria-label rỗng: ${tag}`).toBeGreaterThan(0);
    }
  });
});

describe("BR-15 / BR-16 / BR-19 — form dùng FormField + Alert (role=alert/status), giữ endpoint", () => {
  it("CareForm: POST /customers/{id}/care + Alert danger/success (A-10)", () => {
    const src = doc("apps/admin-web/components/customer/CareForm.tsx");
    expect(src).toContain("/api/proxy/v1/customers/${customerId}/care");
    expect(src).toContain("FormField");
    expect(src).toContain('<Alert tone="danger">');
    expect(src).toContain('<Alert tone="success">');
  });

  it("SegmentForm: PUT /customers/{id}/segment + Alert danger/success (A-10)", () => {
    const src = doc("apps/admin-web/components/customer/SegmentForm.tsx");
    expect(src).toContain("/api/proxy/v1/customers/${khach.id}/segment");
    expect(src).toContain("FormField");
    expect(src).toContain('<Alert tone="danger">');
    expect(src).toContain('<Alert tone="success">');
  });

  it("ScopeSelect: PUT /settings/data-scopes + Alert danger (A-10)", () => {
    const src = doc("apps/admin-web/components/settings/ScopeSelect.tsx");
    expect(src).toContain('"/api/proxy/v1/settings/data-scopes"');
    expect(src).toContain("FormField");
    expect(src).toContain('<Alert tone="danger">');
  });
});

describe("BR-24 — null/undefined ⇒ —; 0 vẫn render 0", () => {
  it("helper định dạng: null/undefined ⇒ —, 0 ⇒ 0", async () => {
    const { amount, int, money, qty } = await import("@/lib/format");
    expect(amount(null)).toBe("—");
    expect(amount(undefined)).toBe("—");
    expect(money(null)).toBe("—");
    expect(int(undefined)).toBe("—");
    expect(qty(null)).toBe("—");
    // 0 là giá trị HỢP LỆ — điểm 0, dư nợ 0, đã dùng 0.
    expect(amount(0)).toBe("0");
    expect(money(0)).toBe("0");
    expect(int(0)).toBe("0");
    expect(qty(0)).toBe("0");
  });

  it("customer/list render 0 badge là 0 (không phải rỗng)", () => {
    const src = doc("apps/admin-web/app/[business]/customer/list/page.tsx");
    expect(src).toContain("count: tab.count ?? 0");
    expect(src).toContain("`0` vẫn hiện badge xám");
  });
});

describe("BR-17 + D-372 — settings/staff: null là lỗi, rỗng là empty", () => {
  async function goiTrangStaff(): Promise<unknown> {
    const { default: StaffSettingsPage } = await import(
      "@/app/[business]/settings/staff/page"
    );
    return StaffSettingsPage({ params: Promise.resolve({ business: "demo" }) });
  }

  function datTheoPath(map: Record<string, unknown>): void {
    apiMock.apiGetSafe.mockImplementation(async (duong: string) => map[duong]);
  }

  it("6 lời gọi apiGetSafe đúng endpoint (không đổi API — BR-03)", async () => {
    datTheoPath({});
    await goiTrangStaff();
    const paths = apiMock.apiGetSafe.mock.calls.map((c) => String(c[0]));
    expect(paths).toHaveLength(6);
    expect(paths).toEqual(
      expect.arrayContaining([
        "/api/v1/settings/staff",
        "/api/v1/settings/stores",
        "/api/v1/settings/departments",
        "/api/v1/settings/data-scopes",
        "/api/v1/settings/permissions",
        "/api/v1/settings/data-scopes/me",
      ]),
    );
  });

  it("nguồn bắt buộc null ⇒ ErrorState + Thử lại, KHÔNG render bảng/form dữ liệu", async () => {
    datTheoPath({
      "/api/v1/settings/staff": null,
      "/api/v1/settings/stores": [],
      "/api/v1/settings/departments": [],
      "/api/v1/settings/data-scopes": [],
      "/api/v1/settings/permissions": { groups: [], roles: [], grantedByRole: {} },
      "/api/v1/settings/data-scopes/me": null,
    });
    const cay = await goiTrangStaff();
    expect(coTrongCay(cay, "ErrorState")).toBe(true);
    expect(coTrongCay(cay, "StaffForm")).toBe(false);
    expect(coTrongCay(cay, "PermissionMatrix")).toBe(false);
  });

  it("nguồn rỗng (không null) ⇒ KHÔNG ErrorState; vẫn render form + ma trận", async () => {
    datTheoPath({
      "/api/v1/settings/staff": [],
      "/api/v1/settings/stores": [],
      "/api/v1/settings/departments": [],
      "/api/v1/settings/data-scopes": [],
      "/api/v1/settings/permissions": { groups: [], roles: [], grantedByRole: {} },
      "/api/v1/settings/data-scopes/me": null,
    });
    const cay = await goiTrangStaff();
    expect(coTrongCay(cay, "ErrorState")).toBe(false);
    expect(coTrongCay(cay, "StaffForm")).toBe(true);
    expect(coTrongCay(cay, "PermissionMatrix")).toBe(true);
  });

  it("cuaToi = null một mình KHÔNG phải lỗi (null hợp lệ)", async () => {
    datTheoPath({
      "/api/v1/settings/staff": [],
      "/api/v1/settings/stores": [],
      "/api/v1/settings/departments": [],
      "/api/v1/settings/data-scopes": [],
      "/api/v1/settings/permissions": { groups: [], roles: [], grantedByRole: {} },
      "/api/v1/settings/data-scopes/me": null,
    });
    const cay = await goiTrangStaff();
    expect(coTrongCay(cay, "ErrorState")).toBe(false);
  });
});

describe("D-372 — customer/list: null ⇒ ErrorState, rỗng ⇒ bảng", () => {
  async function goiTrangLista(page = 1): Promise<unknown> {
    const { default: CustomerListPage } = await import(
      "@/app/[business]/customer/list/page"
    );
    return CustomerListPage({
      params: Promise.resolve({ business: "demo" }),
      searchParams: Promise.resolve(page === 1 ? {} : { page: String(page) }),
    });
  }

  it("customers null ⇒ ErrorState, không render CustomerListTable", async () => {
    apiMock.apiGetSafe.mockImplementation(async (duong: string) => {
      if (duong.startsWith("/api/v1/customers?")) return null;
      if (duong === "/api/v1/customers/tabs") return { total: 0, tabs: [] };
      if (duong === "/api/v1/customer-levels") return [];
      return null;
    });
    const cay = await goiTrangLista();
    expect(coTrongCay(cay, "ErrorState")).toBe(true);
    expect(coTrongCay(cay, "CustomerListTable")).toBe(false);
  });

  it("rỗng (0 hồ sơ) ⇒ KHÔNG ErrorState; render bảng + gọi maxResultCount=30", async () => {
    apiMock.apiGetSafe.mockImplementation(async (duong: string) => {
      if (duong.startsWith("/api/v1/customers?")) return { items: [], totalCount: 0 };
      if (duong === "/api/v1/customers/tabs") return { total: 0, tabs: [] };
      if (duong === "/api/v1/customer-levels") return [];
      return null;
    });
    const cay = await goiTrangLista(2);
    expect(coTrongCay(cay, "ErrorState")).toBe(false);
    expect(coTrongCay(cay, "CustomerListTable")).toBe(true);
    const path = apiMock.apiGetSafe.mock.calls
      .map((c) => String(c[0]))
      .find((p) => p.startsWith("/api/v1/customers?"));
    expect(path).toBeDefined();
    expect(path).toContain("maxResultCount=30");
    expect(path).toContain("skipCount=30");
    expect(path).toContain("tab=all");
  });
});

describe("D-372 — customer/[id]: null ⇒ ErrorState, không dựng bảng", () => {
  it("khách null ⇒ ErrorState + chỉ 1 lời gọi (không tải tab)", async () => {
    apiMock.apiGetSafe.mockResolvedValue(null);
    const { default: CustomerDetailPage } = await import(
      "@/app/[business]/customer/[id]/page"
    );
    const cay = await CustomerDetailPage({
      params: Promise.resolve({ business: "demo", id: "khach-1" }),
      searchParams: Promise.resolve({}),
    });
    expect(coTrongCay(cay, "ErrorState")).toBe(true);
    expect(coTrongCay(cay, "CustomerOrdersTable")).toBe(false);
    expect(apiMock.apiGetSafe).toHaveBeenCalledTimes(1);
    expect(String(apiMock.apiGetSafe.mock.calls[0][0])).toBe("/api/v1/customers/khach-1");
  });
});

// Giữ tham chiếu tới helper dịch để tránh cảnh báo unused nếu mocks đổi.
void TRANSLATE;

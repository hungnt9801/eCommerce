/**
 * **QA cho `UI-50` (WP-50, chuỗi `ui-1`)** — `U50-4`, nhánh `feat/ui-wp50-pos`, phiên `N174`, lượt 1/2.
 *
 * Phủ phần **kiểm được bằng Vitest/node** của POS (`docs/ui/10-pos.md` §1.4 BR-01…BR-24):
 * - **BR-01/BR-02** — đúng 3 route + 3 component + 7 tệp `components/pos/terminal/*` + mẫu `Templates/POS`;
 *   `terminal/` **không** có tệp lạ; `PosTerminal` chỉ ghép 7 khối + **≤ 160 dòng** (`D-394`; 149 đo 03/12/2026).
 * - **BR-03/BR-04** — giữ endpoint/query/`PAGE_SIZE=30`/`pageSize=8`/`maxResultCount=20|6`, giữ `data-pos-*`,
 *   `data-testid="pos-cash-session"` (selector E2E của khối ca) và các chuỗi E2E trong `messages/vi.json`.
 * - **BR-05/BR-06** — F1–F10, `Ctrl+Enter`/`Ctrl+Shift+Enter`, guard `!altKey && !metaKey`, chống bấm lặp.
 * - **BR-07/BR-08** — 3 chế độ `scan/search/quantity`, quét trùng cộng SL.
 * - **BR-09/BR-10/BR-14** — IndexedDB `posBills` sắp theo `taoLuc`, mở tab không chờ IDB, outbox idempotent.
 * - **BR-11/BR-22** — wrapper `calc(100dvh - 52px - 2*var(--space-5))`, grid 1 cột ở 1024 (đo thật ở lượt 2).
 * - **BR-12/BR-13** — `tinhTam` 2 nhánh thừa/nợ, CK dòng ⇔ CK tổng loại trừ.
 * - **BR-15/BR-16/BR-17/BR-18** — `Tabs` ngữ nghĩa + `TabsContent forceMount hidden`, `EditableGrid` có nhãn,
 *   `AlertDialog` thay `window.prompt`, ma trận phím (static; bấm thật ở lượt 2/Playwright + `packages/ui`).
 * - **BR-19/BR-20/BR-24** — i18n `common.pos.*` `vi=en`, 0 hex/rgb, 0 gói/import lạ.
 * - **BR-21/BR-23** — ba trạng thái; danh sách ảnh §7 khớp 3 route + 4 story (so ảnh ở lượt 2).
 *
 * ⚠️ Lượt 1 **không** chạy visual/Playwright/E2E/build. Ảnh, axe, màn hẹp, p95 BR-10 là **lượt 2**.
 * Testplan ghi 🟡 cho các mục chỉ có bằng chứng tĩnh đó — không bịa số đo.
 */
import { existsSync, readFileSync, readdirSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it, vi } from "vitest";

// 📌 JSX của page/component Next được esbuild biên dịch runtime **classic** — `React` phải có trước import động.
(globalThis as { React?: unknown }).React = ReactRuntime;

// 📌 Nạp nguội `@ecommerce/ui` trên Windows có thể vượt 30s — chỉ nới thời gian nạp module.
vi.setConfig({ testTimeout: 90_000 });

const here = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(here, "../../..");

vi.mock("next-intl", () => {
  function boDich(ns?: string) {
    const fn = ((key: string) =>
      `${ns ?? ""}.${key}`) as ((key: string) => string) & { rich?: (key: string) => string };
    fn.rich = (key: string) => `${ns ?? ""}.${key}`;
    return fn;
  }
  return { useTranslations: (ns?: string) => boDich(ns), getTranslations: async (ns?: string) => boDich(ns) };
});

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push() {}, replace() {}, refresh() {}, back() {}, prefetch() {} }),
  usePathname: () => "/",
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect() {},
  notFound() {},
}));

vi.mock("next/link", async () => {
  const react = await import("react");
  return {
    default: ({ href, children, ...rest }: { href?: unknown; children?: unknown }) =>
      react.createElement("a", { href: typeof href === "string" ? href : "#", ...rest }, children as never),
  };
});

// ── Danh sách phạm vi §1.2 (đường dẫn tương đối từ gốc repo) ────────────────────────────────
const ROUTES = [
  "apps/admin-web/app/[business]/pos/bill/page.tsx",
  "apps/admin-web/app/[business]/pos/bill/list/page.tsx",
  "apps/admin-web/app/[business]/pos/return/page.tsx",
] as const;

const COMPONENTS = [
  "apps/admin-web/components/pos/PosTerminal.tsx",
  "apps/admin-web/components/pos/ReturnForm.tsx",
  "apps/admin-web/components/pos/VoidBillButton.tsx",
] as const;

const TERMINAL_DIR = "apps/admin-web/components/pos/terminal";

const TERMINAL = [
  `${TERMINAL_DIR}/usePosTabs.ts`,
  `${TERMINAL_DIR}/PosHeader.tsx`,
  `${TERMINAL_DIR}/CashSessionBar.tsx`,
  `${TERMINAL_DIR}/InvoiceTabs.tsx`,
  `${TERMINAL_DIR}/ProductSearchPanel.tsx`,
  `${TERMINAL_DIR}/CartPanel.tsx`,
  `${TERMINAL_DIR}/PaymentPanel.tsx`,
] as const;

const TEMPLATE = [
  "packages/ui/stories/Templates/POS.stories.tsx",
  "packages/ui/src/templates/POS.test.tsx",
] as const;

const SCOPE = [...ROUTES, ...COMPONENTS] as const;
const POS_ALL = [...SCOPE, ...TERMINAL] as const;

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

// ═════════════════════════════════════════ BR-01 / BR-02 ═════════════════════════════════════
describe("BR-01 — đúng 3 route + 3 component + 7 tệp terminal + Templates/POS", () => {
  it("3 route, 3 component nghiệp vụ và 7 tệp terminal tồn tại", () => {
    for (const f of ROUTES) expect(tonTai(f), `thiếu route ${f}`).toBe(true);
    for (const f of COMPONENTS) expect(tonTai(f), `thiếu component ${f}`).toBe(true);
    for (const f of TERMINAL) expect(tonTai(f), `thiếu tệp terminal ${f}`).toBe(true);
  });

  it("terminal/ đúng 7 tệp — không có tệp lạ (thay `comm -23` offline)", () => {
    const thucTe = readdirSync(path.join(repoRoot, TERMINAL_DIR)).sort();
    expect(thucTe).toEqual(TERMINAL.map((f) => path.basename(f)).sort());
  });

  it("Templates/POS (story + test) tồn tại; PosTerminal import đủ 7 khối", () => {
    for (const f of TEMPLATE) expect(tonTai(f), `thiếu mẫu trang ${f}`).toBe(true);
    const src = doc("apps/admin-web/components/pos/PosTerminal.tsx");
    for (const f of TERMINAL) {
      const mod = `./terminal/${path.basename(f).replace(/\.(tsx?|ts)$/, "")}`;
      expect(src, `PosTerminal thiếu import ${mod}`).toContain(mod);
    }
  });
});

describe("BR-02 — tách cơ học: 7 khối, PosTerminal không định nghĩa lại", () => {
  it("PosTerminal chỉ ghép khối; `Row` ở lại PaymentPanel (không tạo TotalsRow)", () => {
    const src = doc("apps/admin-web/components/pos/PosTerminal.tsx");
    // Không định nghĩa lại `Row` / panel con trong root (giữ 7 tệp đúng danh sách).
    expect(src).not.toContain("function Row(");
    expect(src).not.toContain("function InvoiceTabs(");
    expect(src).not.toContain("function PaymentPanel(");
    expect(tonTai(`${TERMINAL_DIR}/TotalsRow.tsx`)).toBe(false);
    const payment = doc(`${TERMINAL_DIR}/PaymentPanel.tsx`);
    expect(payment).toContain("function Row(");
  });

  it("D-394: PosTerminal ≤ 160 dòng (đo 149 ngày 03/12/2026; ≤120 là mốc lịch sử U50-2) + đúng 1 effect keydown", () => {
    const src = doc(COMPONENTS[0]);
    const soDong = src.endsWith("\n") ? src.split("\n").length - 1 : src.split("\n").length;
    // 📌 D-394 (N174): nới BR-02 từ ≤120 lên ≤160 — U50-2 đã tách xuống ≤120, nhưng BR-06 buộc
    //    "đúng một effect keydown" và BR-11 buộc wrapper nằm ngay trong tệp này ⇒ đo 149 ngày 03/12/2026.
    expect(soDong, `PosTerminal.tsx = ${soDong} dòng > 160 (D-394)`).toBeLessThanOrEqual(160);
    expect(soDong).toBeGreaterThan(0);
    // 7 tệp terminal/* vẫn đúng danh sách; effect keydown toàn cục đúng MỘT (không thêm hook/tệp thứ 8).
    for (const f of TERMINAL) expect(tonTai(f), `thiếu tệp terminal ${f}`).toBe(true);
    const soEffect = POS_ALL.map(doc).join("\n").match(/window\.addEventListener\("keydown"/g) ?? [];
    expect(soEffect).toHaveLength(1);
    expect(src).toContain('window.addEventListener("keydown", xuLy)');
  });
});

// ═══════════════════════════════════════ BR-03 / BR-04 ═══════════════════════════════════════
describe("BR-03 — giữ URL/query/API/pageSize", () => {
  it("pos/bill giữ warehouseId + 2 lời gọi server (kho, ca hiện tại)", () => {
    const src = doc(ROUTES[0]);
    expect(src).toContain('"/api/app/warehouse"');
    expect(src).toContain("/api/v1/pos/sessions/current?warehouseId=");
    expect(src).toContain('sp.warehouseId');
  });

  it("pos/bill/list giữ PAGE_SIZE=30, skipCount/maxResultCount, 5 tham số lọc", () => {
    const src = doc(ROUTES[1]);
    expect(src).toContain("const PAGE_SIZE = 30;");
    expect(src).toContain('qs.set("skipCount"');
    expect(src).toContain('qs.set("maxResultCount"');
    expect(src).toContain("`/api/v1/pos/bills?${qs.toString()}`");
    for (const tham of ["q", "warehouseId", "status", "from", "to", "page"]) {
      expect(src, `thiếu tham số ${tham}`).toContain(`mot("${tham}")`);
    }
    // nút huỷ + in vẫn gọi endpoint cũ (adapter cùng tệp VoidBillButton).
    const table = doc(COMPONENTS[2]);
    expect(table).toContain("`/api/proxy/v1/pos/bills/${billId}/void`");
    expect(table).toContain("pageSizeOptions={[pageSize]}");
  });

  it("pos/return giữ maxResultCount=20 + 3 lời gọi (tìm, mở, trả)", () => {
    const src = doc(COMPONENTS[1]);
    expect(src).toContain("maxResultCount=20");
    expect(src).toContain("`/api/proxy/v1/pos/bills?q=${encodeURIComponent(tuKhoa.trim())}&maxResultCount=20`");
    expect(src).toContain("`/api/proxy/v1/pos/bills/${id}`");
    expect(src).toContain('"/api/proxy/v1/pos/returns"');
  });

  it("tìm/quét pageSize=8 + lookup barcode; khách maxResultCount=6; mở/kết ca", () => {
    const search = doc(`${TERMINAL_DIR}/ProductSearchPanel.tsx`);
    expect(search).toContain("`/api/proxy/v1/products?q=${encodeURIComponent(tu)}&pageSize=8`");
    expect(search).toContain("/api/proxy/v1/products/lookup?barcode=");
    const payment = doc(`${TERMINAL_DIR}/PaymentPanel.tsx`);
    expect(payment).toContain("maxResultCount=6");
    const cash = doc(`${TERMINAL_DIR}/CashSessionBar.tsx`);
    expect(cash).toContain('"/api/proxy/v1/pos/sessions/open"');
    expect(cash).toContain("`/api/proxy/v1/pos/sessions/${session.id}/close`");
  });

  it("thanhPayload không gửi tổng tiền; POST mang Idempotency-Key = clientBillId", async () => {
    const { thanhPayload } = await import("../lib/pos");
    const payload = thanhPayload(
      {
        clientBillId: "11111111-1111-4111-8111-111111111111",
        lines: [{ sku: "SP", quantity: 2, unitPrice: 15000, discountAmount: 0, productName: "Bánh" }],
        discountAmount: 0,
        pointsUsed: 0,
        customerGivenAmount: 0,
        payments: [{ method: 1, amount: 30000 }],
        trangThai: "draft",
      } as never,
      "kho-1",
      "ca-1",
    ) as unknown as Record<string, unknown>;
    expect(payload).not.toHaveProperty("totalPayment");
    expect(payload).not.toHaveProperty("paidAmount");
    expect(payload).not.toHaveProperty("debtAmount");
    const tabs = doc(`${TERMINAL_DIR}/usePosTabs.ts`);
    expect(tabs).toContain('"Idempotency-Key": tab.clientBillId');
    expect(tabs).toContain('"Idempotency-Key": item.clientBillId');
  });
});

describe("BR-04 — giữ selector E2E + chuỗi E2E", () => {
  it("đủ 5 `data-pos-*` + `pos-cash-session` trong components/pos", () => {
    const all = POS_ALL.map(doc).join("\n");
    for (const sel of [
      "data-pos-dong",
      "data-pos-tab",
      "data-pos-tab-active",
      "data-pos-tab-moi",
      "data-pos-dong-bo",
      'data-testid="pos-cash-session"',
    ]) {
      expect(all, `mất selector ${sel}`).toContain(sel);
    }
  });

  it("chuỗi E2E giữ nguyên vă trong `messages/vi.json` dưới `common.pos.*`", () => {
    const vi = JSON.parse(doc("apps/admin-web/messages/vi.json")) as Record<string, unknown>;
    const pos = vi.common as Record<string, unknown>;
    const p = pos.pos as Record<string, unknown>;
    expect(p.title).toBe("Bán lẻ tại quầy");
    expect((p.session as Record<string, unknown>).open).toBe("Mở ca");
    expect(p.save).toBe("Lưu (F9)");
    expect(String((p.tabs as Record<string, unknown>).new)).toContain("+ HĐ mới");
    expect(String(p.counter)).toContain("Quầy:");
    expect(String((p.search as Record<string, unknown>).placeholder)).toContain(
      "Quét mã vạch hoặc gõ tên/mã/SKU",
    );
    expect(String((p.cart as Record<string, unknown>).empty)).toContain("Chưa có món nào");
  });
});

// ═══════════════════════════════════════ BR-05 / BR-06 ═══════════════════════════════════════
describe("BR-05 — F1/F3/F4/F6/F8/F9/F10 đúng Nhanh", () => {
  it("switch keydown map đủ 7 phím + preventDefault", () => {
    const src = doc(COMPONENTS[0]);
    for (const k of ["F1", "F3", "F4", "F6", "F8", "F9", "F10"]) {
      expect(src, `thiếu phím ${k}`).toContain(`case "${k}"`);
    }
    expect(src).toContain("e.preventDefault()");
    expect(src).toContain("themTab()");
    expect(src).toContain("oTim.current?.focus()");
    expect(src).toContain("oKhach.current?.focus()");
    expect(src).toContain("oChietKhau.current?.focus()");
    expect(src).toContain("oTienMat.current?.focus()");
    expect(src).toContain("void luu(e.key === \"F10\")");
  });
});

describe("BR-06 — phạm vi phím tắt + chống bấm lặp (A-15, D-391)", () => {
  it("Ctrl+Enter/Ctrl+Shift+Enter đúng guard `ctrlKey && !altKey && !metaKey`", () => {
    const src = doc(COMPONENTS[0]);
    expect(src).toContain('e.key === "Enter" && e.ctrlKey && !e.altKey && !e.metaKey');
    expect(src).toContain("void luu(e.shiftKey)");
    expect(src).toContain("if (e.ctrlKey || e.altKey || e.metaKey) return;");
    expect(src).toContain("e.target.isContentEditable");
  });

  it("F9/F10 khi tab `saving` bỏ qua; hook giữ single-flight theo clientBillId", () => {
    const root = doc(COMPONENTS[0]);
    // 2 chỗ: nhánh Ctrl+Enter và nhánh F9/F10.
    expect(root.match(/tab\?\.trangThai === "saving"/g)).toHaveLength(2);
    const tabs = doc(`${TERMINAL_DIR}/usePosTabs.ts`);
    expect(tabs).toContain('if (tab.trangThai === "saving" || dangLuu.current.has(tab.clientBillId)) return;');
    expect(tabs).toContain("const dangLuu = useRef<Set<string>>(new Set());");
  });
});

// ═══════════════════════════════════════ BR-07 / BR-08 ═══════════════════════════════════════
describe("BR-07 — quét mã 3 chế độ (D-387)", () => {
  it("3 chế độ scan/search/quantity + ToggleGroup + aria-label; không đổi pageSize", () => {
    const src = doc(`${TERMINAL_DIR}/ProductSearchPanel.tsx`);
    expect(src).toContain('type CheDoTim = "scan" | "search" | "quantity";');
    expect(src).toContain("useState<CheDoTim>(\"scan\")");
    expect(src).toContain("<ToggleGroup");
    expect(src).toContain('aria-label={t("search.mode")}');
    for (const mode of ['value="scan"', 'value="search"', 'value="quantity"']) {
      expect(src).toContain(mode);
    }
    // Chế độ `quantity` dùng ô SL; chế độ search bỏ nhánh barcode.
    expect(src).toContain('cheDo === "quantity"');
    expect(src).toContain('cheDo !== "search"');
  });
});

describe("BR-08 — quét trùng ⇒ SL + 1", () => {
  it("themDong cộng quantity khi trùng sku; Enter chọn kết quả đang chọn/đầu", () => {
    const src = doc(`${TERMINAL_DIR}/ProductSearchPanel.tsx`);
    expect(src).toContain("t0.lines.findIndex((d) => d.sku === sp.sku)");
    expect(src).toContain("{ ...d, quantity: d.quantity + sl }");
    expect(src).toContain("ketQuaTim[chiSoChon] ?? ketQuaTim[0]");
  });
});

// ═══════════════════════════════════════ BR-09 / BR-10 / BR-14 ═══════════════════════════════
describe("BR-09 — đa tab + F5 không mất hoá đơn", () => {
  it("IndexedDB `posBills`/`posOutbox`; khôi phục sắp theo `taoLuc`; đóng tab cuối tạo tab mới", () => {
    const lib = doc("apps/admin-web/lib/pos.ts");
    expect(lib).toContain('const STORE_TABS = "posBills";');
    expect(lib).toContain('const STORE_OUTBOX = "posOutbox";');
    const tabs = doc(`${TERMINAL_DIR}/usePosTabs.ts`);
    expect(tabs).toContain('.sort((a, b) => (a.taoLuc ?? "").localeCompare(b.taoLuc ?? ""))');
    expect(tabs).toContain("if (moi.length === 0) {");
    expect(tabs).toContain("const thay = tabMoi();");
    // IndexedDB lỗi ⇒ loiHeThong, không sập màn (finally tắt đang tải).
    expect(tabs).toContain("setLoiHeThong(e instanceof Error ? e.message : msgIdbUnavailable)");
    expect(tabs).toContain("finally {");
    expect(tabs).toContain("setDangTai(false);");
  });
});

describe("BR-10 — mở tab < 100 ms (static; p95 đo ở lượt 2)", () => {
  it("themTab setState trước rồi `luuTab` bất đồng bộ + focus ô tìm", () => {
    const src = doc(`${TERMINAL_DIR}/usePosTabs.ts`);
    const iSet = src.indexOf("setTabs((cu) => [...cu, moi])");
    const iLuu = src.indexOf("void luuTab(moi)");
    expect(iSet).toBeGreaterThan(-1);
    expect(iLuu).toBeGreaterThan(iSet);
    expect(src.slice(iLuu, iLuu + 60)).toContain("onTabCreated?.()");
  });
});

describe("BR-14 — offline outbox idempotent", () => {
  it("mất mạng/5xx ⇒ dayVaoOutbox; gửi lại đúng Idempotency-Key; 0026 ⇒ xoá outbox", () => {
    const lib = doc("apps/admin-web/lib/pos.ts");
    expect(lib).toContain("export const dayVaoOutbox");
    expect(lib).toContain("export const xoaOutbox");
    const tabs = doc(`${TERMINAL_DIR}/usePosTabs.ts`);
    expect(tabs).toContain("await dayVaoOutbox(item)");
    expect(tabs).toContain("if (res.status >= 500) {");
    expect(tabs).toContain('failure.code === "eCommerce:Pos:0026"');
    expect(tabs).toContain("await xoaOutbox(item.clientBillId)");
    expect(tabs).toContain("t(\"offline.saved\")");
  });
});

// ═══════════════════════════════════════ BR-11 / BR-22 ═══════════════════════════════════════
describe("BR-11 — lấp đầy vùng nội dung shell (D-388)", () => {
  it("wrapper đúng công thức + cột giỏ cuộn trong; giữ shell (0 layout riêng)", () => {
    const src = doc(COMPONENTS[0]);
    expect(src).toContain('"calc(100dvh - 52px - 2*var(--space-5))"');
    expect(src).toContain("xl:overflow-hidden");
    expect(src).toContain("min-h-0");
    expect(src).toContain("overflow-auto");
    expect(tonTai("apps/admin-web/app/[business]/pos/layout.tsx")).toBe(false);
  });

  it("giỏ rộng 340px; cột trái trước rail trong DOM (màn hẹp 1 cột)", () => {
    const src = doc(COMPONENTS[0]);
    expect(src).toContain("xl:grid-cols-[minmax(0,1fr)_340px]");
    expect(src).toContain("grid-cols-1");
    const iMain = src.indexOf("<ProductSearchPanel");
    const iRail = src.indexOf("<PaymentPanel");
    expect(iMain).toBeGreaterThan(-1);
    expect(iRail).toBeGreaterThan(iMain);
  });

  it("ShellChrome chỉ bật fillViewport cho /{business}/pos/bill — không pos/bill/list (D-395)", () => {
    const shell = doc("apps/admin-web/components/shell/ShellChrome.tsx");
    expect(shell).toContain("const fillViewport = pathname === `/${business}/pos/bill`;");
    expect(shell).toContain("fillViewport={fillViewport}");
    // AppShell mặc định `false` (ca chi tiết đã ở gói ui) — ở đây khoá hợp đồng call site/default.
    const appShell = doc("packages/ui/src/patterns/AppShell/AppShell.tsx");
    expect(appShell).toContain("fillViewport = false");
    expect(appShell).toContain('fillViewport && "ui-app-shell--fill"');
  });
});

describe("BR-22 — màn hẹp 1024 không vỡ (static; đo ở lượt 2)", () => {
  it("grid POS chuyển 1 cột ở 1024, không Drawer <1024 (D-371)", () => {
    const src = doc(COMPONENTS[0]);
    expect(src).toContain("grid-cols-1");
    // 1024 < `xl` (1280) ⇒ vẫn 1 cột; 2 cột chỉ từ xl (D-395).
    expect(src).toContain("xl:grid-cols-[minmax(0,1fr)_340px]");
    expect(src).not.toContain("lg:grid-cols-[minmax(0,1fr)_340px]");
    // <1024 không dựng Drawer: không import/không dùng Drawer trong phạm vi POS.
    const all = POS_ALL.map(doc).join("\n");
    expect(all).not.toContain("Drawer");
    // Template POS có biến thể Narrow (1024) — kiểm export story.
    expect(doc(TEMPLATE[0])).toContain("export const Narrow");
  });
});

// ═══════════════════════════════════════ BR-12 / BR-13 ═══════════════════════════════════════
describe("BR-12 — đa phương thức + thiếu tiền ghi công nợ", () => {
  it("tinhTam: tiền thừa và còn nợ loại trừ nhau; conNo ⇒ ô hạn thanh toán", async () => {
    const { tinhTam } = await import("../lib/pos");
    const base = {
      clientBillId: "b",
      lines: [{ sku: "SP", quantity: 1, unitPrice: 30000, discountAmount: 0 }],
      discountAmount: 0,
      pointsUsed: 0,
      customerGivenAmount: 0,
      trangThai: "draft",
    } as never;
    const thua = tinhTam({ ...(base as object), payments: [{ method: 1, amount: 500000 }] } as never);
    expect(thua.tienThua).toBe(470000);
    expect(thua.conNo).toBe(0);
    const no = tinhTam({ ...(base as object), payments: [{ method: 1, amount: 10000 }] } as never);
    expect(no.tienThua).toBe(0);
    expect(no.conNo).toBe(20000);

    const payment = doc(`${TERMINAL_DIR}/PaymentPanel.tsx`);
    expect(payment).toContain("const conNo = tong.conNo > 0;");
    expect(payment).toContain('<FormField label={t("totals.dueDate")}>');
    expect(payment).toContain("payments: [...t0.payments, { method, amount }]");
  });
});

describe("BR-13 — chiết khấu chỉ 1 trong 2", () => {
  it("CK dòng ⇒ khoá CK tổng; CK tổng ⇒ khoá CK dòng; có giải thích", () => {
    const payment = doc(`${TERMINAL_DIR}/PaymentPanel.tsx`);
    expect(payment).toContain("const coCkDong = tab.lines.some((d) => d.discountAmount > 0);");
    expect(payment).toContain("disabled={coCkDong}");
    expect(payment).toContain('t("discount.lineLocked")');
    const cart = doc(`${TERMINAL_DIR}/CartPanel.tsx`);
    expect(cart).toContain("const coCkBill = tab.discountAmount > 0;");
    expect(cart).toContain("readOnly: coCkBill");
    expect(cart).toContain('t("discount.billLocked")');
  });
});

// ═══════════════════════════════════════ BR-15 / BR-16 ═══════════════════════════════════════
describe("BR-15 — tab hoá đơn ngữ nghĩa `tab` (A-02, D-389)", () => {
  it("Tabs/TabsList/TabsTrigger + TabsContent forceMount hidden; 0 `role=tab` tự khai", () => {
    const src = doc(`${TERMINAL_DIR}/InvoiceTabs.tsx`);
    for (const prim of ["<Tabs", "<TabsList", "<TabsTrigger"]) expect(src).toContain(prim);
    expect(src).toContain("forceMount");
    expect(src).toContain('className="hidden"');
    // data-pos-tab + data-pos-tab-active trên trigger.
    const trigger = src.slice(src.indexOf("<TabsTrigger"), src.indexOf("</TabsTrigger>"));
    expect(trigger).toContain("data-pos-tab={i}");
    expect(trigger).toContain('data-pos-tab-active={dangChon ? "1" : "0"}');
    // Không tự khai role="tab" (Radix giữ).
    expect(POS_ALL.map(doc).join("\n")).not.toContain('role="tab"');
  });

  it("SSR: mọi trigger `aria-controls` trỏ tới panel có thật; đúng 1 tab active", async () => {
    const { InvoiceTabs } = await import("@/components/pos/terminal/InvoiceTabs");
    const tabs = [
      { clientBillId: "a", trangThai: "draft" },
      { clientBillId: "b", trangThai: "offline" },
      { clientBillId: "c", trangThai: "error" },
    ];
    const html = renderToStaticMarkup(
      createElement(InvoiceTabs, {
        tabs: tabs as never,
        activeId: "a",
        onSelect() {},
        onClose() {},
        onNew() {},
      }),
    );
    const triggers = Array.from(html.matchAll(/<button[^>]*role="tab"[^>]*>/g), (m) => m[0]);
    expect(triggers).toHaveLength(3);
    expect(triggers.filter((t) => t.includes('data-pos-tab-active="1"'))).toHaveLength(1);
    for (const t of triggers) {
      const id = /aria-controls="([^"]+)"/.exec(t)?.[1];
      expect(id, `trigger thiếu aria-controls: ${t}`).toBeTruthy();
      expect(html, `aria-controls=${id} không có đích`).toContain(`id="${id}"`);
    }
  });
});

describe("BR-16 — ô giỏ có nhãn (A-05)", () => {
  it("EditableGrid nhãn cell/rowLabel, kiểu cột, enterCreatesRow=false, minRows=0, rowProps", () => {
    const src = doc(`${TERMINAL_DIR}/CartPanel.tsx`);
    expect(src).toContain('cell: (columnLabel, rowLabel) => tg("cell"');
    expect(src).toContain("rowLabel={(d) => d.productName ?? d.sku}");
    expect(src).toContain('type: "quantity"');
    expect(src).toContain('type: "money"');
    expect(src).toContain("enterCreatesRow={false}");
    expect(src).toContain("minRows={0}");
    expect(src).toContain('rowProps={(d) => ({ "data-pos-dong": d.sku })}');
    // Giỏ rỗng do app render (pattern không có emptyMessage).
    expect(src).toContain("tab.lines.length === 0");
    expect(src).toContain('t("cart.empty")');
    // Pattern đặt nhãn từ labels.cell + không đặt rowProps lên tfoot.
    const grid = doc("packages/ui/src/patterns/EditableGrid/EditableGrid.tsx");
    expect(grid).toContain("aria-label={labels.cell(columnLabel(column), rowLabel)}");
    expect(grid).toContain("rowProps?.(row, rowNumber) ?? {}");
    expect(grid).toContain("never the `<tfoot>` row");
  });
});

// ═══════════════════════════════════════ BR-17 / BR-18 ═══════════════════════════════════════
describe("BR-17 — nhãn thanh toán + huỷ bằng dialog (A-03/A-07)", () => {
  it("0 window.prompt; AlertDialog + Textarea lý do + role=alert + single-flight", () => {
    const all = POS_ALL.map(doc).join("\n");
    expect(all).not.toContain("window.prompt");
    const src = doc(COMPONENTS[2]);
    expect(src).toContain("<AlertDialog");
    expect(src).toContain("<Textarea");
    expect(src).toContain('aria-label={t("void.reason")}');
    expect(src).toContain('role="alert"');
    expect(src).toContain("if (dangGui) return;");
    expect(src).toContain("if (daHuy || caDaKet) {");
    // Nhãn chương trình cho phương thức/số tiền/tổng.
    const payment = doc(`${TERMINAL_DIR}/PaymentPanel.tsx`);
    expect(payment).toContain('aria-label={t("payment.method", { n: i + 1 })}');
    expect(payment).toContain('aria-label={t("payment.amount", { n: i + 1 })}');
    expect(payment).toContain('htmlFor="pos-chiet-khau-tong"');
  });
});

describe("BR-18 — Esc/Tab/mũi tên/focus (ma trận §4.1)", () => {
  it("EditableGrid Enter/ArrowUp/ArrowDown/Escape + không dùng role=grid; Tabs Radix giữ phím", () => {
    const grid = doc("packages/ui/src/patterns/EditableGrid/EditableGrid.tsx");
    for (const k of ['event.key === "Enter"', 'event.key === "ArrowDown"', 'event.key === "ArrowUp"', 'event.key === "Escape"']) {
      expect(grid).toContain(k);
    }
    expect(boComment(grid)).not.toContain('role="grid"');
    // Đã có ca bấm phím thật ở gói UI (không lặp): EditableGrid.test.tsx.
    const gridTest = doc("packages/ui/src/patterns/EditableGrid/EditableGrid.test.tsx");
    expect(gridTest).toContain('await user.keyboard("{Enter}")');
    expect(gridTest).toContain('await user.keyboard("{ArrowDown}")');
    expect(gridTest).toContain('await user.keyboard("{Escape}")');
    // Tabs dùng Radix ⇒ ←/→/Home/End do primitive lo.
    const tabs = doc("packages/ui/src/primitives/Tabs/Tabs.tsx");
    expect(tabs).toContain("RadixTabs");
    expect(tabs).toContain("activationMode");
  });
});

// ═══════════════════════════════════════ BR-19 / BR-20 ═══════════════════════════════════════
describe("BR-19 — i18n `common.pos.*`, vi = en", () => {
  function flatten(node: Record<string, unknown>, prefix = ""): string[] {
    return Object.entries(node).flatMap(([k, v]) => {
      const full = prefix ? `${prefix}.${k}` : k;
      return v !== null && typeof v === "object" && !Array.isArray(v)
        ? flatten(v as Record<string, unknown>, full)
        : [full];
    });
  }

  it("vi = en (cùng tập khoá), đúng 6 namespace, đủ `common.pos.*`", () => {
    const vi = JSON.parse(doc("apps/admin-web/messages/vi.json")) as Record<string, unknown>;
    const en = JSON.parse(doc("apps/admin-web/messages/en.json")) as Record<string, unknown>;
    const kv = flatten(vi).sort();
    const ke = flatten(en).sort();
    expect(kv).toEqual(ke);
    expect(new Set(kv.map((k) => k.split(".")[0]))).toEqual(
      new Set(["common", "shell", "menu", "auth", "dashboard", "format"]),
    );
    const pos = kv.filter((k) => k.startsWith("common.pos."));
    expect(pos.length).toBeGreaterThan(150);
    for (const key of [
      "common.pos.title",
      "common.pos.tabs.new",
      "common.pos.search.mode",
      "common.pos.save",
      "common.pos.cart.grid.cell",
      "common.pos.void.reason",
    ]) {
      expect(pos, `thiếu khoá ${key}`).toContain(key);
    }
  });

  it("3 route + 3 component + 7 khối lấy chuỗi qua `common.pos.*` (D-394)", () => {
    for (const f of ROUTES) {
      expect(doc(f), `${f} thiếu getTranslations("common.pos")`).toContain('getTranslations("common.pos")');
    }
    for (const f of [COMPONENTS[0], COMPONENTS[1], COMPONENTS[2], ...TERMINAL]) {
      expect(doc(f), `${f} thiếu useTranslations common.pos`).toMatch(/useTranslations\("common\.pos/);
    }
  });

  it("0 ký tự Việt ngoài comment trong 3 route + 3 component (D-394 — không ngoại lệ)", () => {
    const viet = /[À-ÖØ-öø-ỹ]/;
    const batThuong: string[] = [];
    for (const f of SCOPE) {
      const src = boComment(doc(f));
      src.split(/\r?\n/).forEach((line, i) => {
        if (viet.test(line)) batThuong.push(`${f}:${i + 1}: ${line.trim().slice(0, 80)}`);
      });
    }
    expect(batThuong).toEqual([]);
  });

  it("D-394: `noWarehouse.*` + `list.networkError` có ở CẢ vi và en; title vi giữ nguyên vă", () => {
    const vi = JSON.parse(doc("apps/admin-web/messages/vi.json")) as Record<string, unknown>;
    const en = JSON.parse(doc("apps/admin-web/messages/en.json")) as Record<string, unknown>;
    const lay = (o: Record<string, unknown>, p: string): unknown =>
      p
        .split(".")
        .reduce<unknown>(
          (a, k) => (a && typeof a === "object" ? (a as Record<string, unknown>)[k] : undefined),
          o,
        );
    expect(lay(vi, "common.pos.title")).toBe("Bán lẻ tại quầy");
    expect(lay(en, "common.pos.title")).not.toBe(lay(vi, "common.pos.title"));
    for (const key of [
      "common.pos.noWarehouse.title",
      "common.pos.noWarehouse.hint",
      "common.pos.noWarehouse.inventoryLink",
      "common.pos.list.networkError",
    ]) {
      expect(lay(vi, key), `vi thiếu ${key}`).toBeTruthy();
      expect(lay(en, key), `en thiếu ${key}`).toBeTruthy();
    }
  });
});

describe("BR-20 — token, 0 hex/rgb", () => {
  it("6 tệp phạm vi + 7 tệp terminal: 0 hex/rgb (sau bỏ comment)", () => {
    for (const f of POS_ALL) {
      const src = boComment(doc(f));
      const hex = src.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [];
      const rgb = src.match(/rgba?\(/g) ?? [];
      expect(hex, `${f} có hex: ${hex.join(", ")}`).toEqual([]);
      expect(rgb, `${f} có rgb/rgba`).toEqual([]);
    }
  });
});

// ═══════════════════════════════════════ BR-21 / BR-23 ═══════════════════════════════════════
describe("BR-21 — ba trạng thái (X3)", () => {
  it("pos/bill: chưa kho / chưa mở ca / giỏ rỗng / lỗi tab + lỗi hệ thống", () => {
    expect(doc(ROUTES[0])).toContain('t("noWarehouse.title")');
    expect(doc(ROUTES[0])).toContain('t("noWarehouse.hint")');
    const cash = doc(`${TERMINAL_DIR}/CashSessionBar.tsx`);
    expect(cash).toContain("!session");
    expect(cash).toContain('t.rich("session.needTitle"');
    const cart = doc(`${TERMINAL_DIR}/CartPanel.tsx`);
    expect(cart).toContain("tab.lines.length === 0");
    const payment = doc(`${TERMINAL_DIR}/PaymentPanel.tsx`);
    expect(payment).toContain("tab.loi &&");
    expect(payment).toContain('<Alert tone="danger" role="alert">');
    expect(doc(`${TERMINAL_DIR}/PosHeader.tsx`)).toContain("<Alert tone=\"danger\">{loiHeThong}</Alert>");
    // Chưa khôi phục xong ⇒ khối "Đang mở quầy…" (dangTai của hook).
    expect(doc(COMPONENTS[0])).toContain('t("loading")');
  });

  it("pos/bill/list: rỗng (EmptyState) khác lỗi (ErrorState); pos/return: notFound/success", () => {
    const list = doc(ROUTES[1]);
    expect(list).toContain("<EmptyState");
    expect(list).toContain("<ErrorState");
    expect(list).toContain("trang.items.length === 0");
    const form = doc(COMPONENTS[1]);
    expect(form).toContain('{khongThay && <Alert tone="info">');
    expect(form).toContain('<Alert tone="success" role="status">');
    expect(form).toContain('<Alert tone="danger" role="alert">');
  });
});

describe("BR-23 — ảnh dự kiến đổi đúng §7 (so ảnh ở lượt 2)", () => {
  it("§7.1 đúng 3 slug route; §7.2 đúng 4 story; story có Default/Loading/Empty/Error/Narrow", () => {
    const spec = doc("docs/ui/10-pos.md");
    const s71 = spec.slice(spec.indexOf("### 7.1"), spec.indexOf("### 7.2"));
    for (const slug of ["12-pos-bill.png", "13-pos-bill-list.png", "14-pos-return.png"]) {
      expect(s71, `thiếu slug ${slug}`).toContain(slug);
    }
    // `15-print-bill.png` chỉ xuất hiện ở dòng "0 px" của §7.1 — không phải ảnh được đổi.
    expect(s71).toContain("**0 px (không được đổi):**");
    const s72 = spec.slice(spec.indexOf("### 7.2"), spec.indexOf("### 7.3"));
    for (const id of [
      "templates-pos--default",
      "templates-pos--loading",
      "templates-pos--empty",
      "templates-pos--error",
    ]) {
      expect(s72, `thiếu story ${id}`).toContain(id);
    }
    const stories = doc(TEMPLATE[0]);
    for (const name of ["Default", "Loading", "Empty", "Error", "Narrow"]) {
      expect(stories, `story thiếu export ${name}`).toContain(`export const ${name}`);
    }
  });
});

// ═══════════════════════════════════════════ BR-24 ═════════════════════════════════════════
describe("BR-24 — 0 gói mới + không import lạ", () => {
  it("import trong phạm vi POS chỉ từ node/react/next/@ecommerce/ui/@/./", () => {
    const choPhep = new Set([
      "react",
      "react-dom/server",
      "next-intl",
      "next-intl/server",
      "next/link",
      "next/navigation",
      "@ecommerce/ui",
      "@ecommerce/api-client/schema",
    ]);
    for (const f of POS_ALL) {
      const src = doc(f);
      for (const m of src.matchAll(/from\s+"([^"]+)"/g)) {
        const spec = m[1];
        if (spec.startsWith(".") || spec.startsWith("@/")) continue;
        // D-412 ①(5): app dùng entry con của CÙNG gói @ecommerce/ui (<pkg>/primitives|patterns|lib/...).
        // Vẫn là "0 gói mới" — không mở cho gói khác (@ecommerce/ui-other/x vẫn đỏ).
        if (spec === "@ecommerce/ui" || spec.startsWith("@ecommerce/ui/")) continue;
        expect(choPhep.has(spec), `${f} import lạ: ${spec}`).toBe(true);
      }
    }
  });

  it("package.json 2 gói không có thư viện POS mới (chart/mã vạch/QR/lockfile)", () => {
    const cam = /recharts|chart\.js|echarts|d3-|bwip|qrcode|qr-code|jsbarcode|quagga|axios/i;
    const admin = doc("apps/admin-web/package.json");
    const ui = doc("packages/ui/package.json");
    expect(cam.test(admin), "admin-web có gói bị cấm").toBe(false);
    expect(cam.test(ui), "packages/ui có gói bị cấm").toBe(false);
    const lock = doc("pnpm-lock.yaml");
    expect(/bwip-js|qrcode|jsbarcode/i.test(lock), "lockfile có gói mã vạch/QR").toBe(false);
    // DTO không đổi: `schema.d.ts` còn `pageSize`.
    expect(doc("packages/api-client/src/schema.d.ts")).toContain("pageSize?: number;");
  });
});

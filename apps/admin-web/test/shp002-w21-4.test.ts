/**
 * **QA cho `SHP-002` FE (`W21-4`, N257, chuỗi `gd3-2`)** — phủ phần RENDER của `D-537` (SRS §10) mà `lib/shipping-events.test.ts`
 * (hàm thuần, vai `fe`) không phủ được: khối "Nguồn trạng thái" + timeline "Sự kiện từ hãng" trên `OrderShipmentPanel`.
 *
 * 🔑 Không thêm gói: `renderToStaticMarkup` của `react-dom/server` (sẵn có) + mock `next-intl` trả KHOÁ (cùng khuôn
 * `test/ui49-chuyen-dot-2.test.ts`) ⇒ khẳng định theo khoá i18n, không theo chữ. Vitest `environment: node` (không DOM) là đủ
 * vì ca nào cũng chỉ đọc chuỗi HTML tĩnh; KHÔNG phủ tương tác (bấm) — panel chỉ-đọc, nút tạo/huỷ thuộc `SHP-001`.
 *
 * Mã BR/TC (SRS `shp-002` §14.1): **BR-005** (sổ `ShipmentEvent` append-only ⇒ UI không có nút sửa/xoá) · **BR-004** (nguồn
 * trạng thái hiển thị đúng `Reconciliation` ≠ `Webhook`) · **D-537 (i)/(ii)/(iii)** (nhãn nguồn, timeline, badge giữ nguồn
 * `status`) · **BR-011** (lỗi tải sự kiện ⇒ panel không sập; chưa có mã hãng ⇒ KHÔNG gọi API).
 * Negative control: xem `docs/tests/SHP-002-testplan.md` "Lát W21-4" (NC-68…).
 */
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, describe, expect, it, vi } from "vitest";

// Vitest/esbuild biên dịch JSX của component Next theo runtime classic ⇒ `React` phải có ở phạm vi toàn cục.
(globalThis as { React?: unknown }).React = ReactRuntime;
// Nạp động lần đầu transform cả `@ecommerce/ui` (Windows nguội > 30 s) — thời gian NẠP module, không nới ngưỡng hành vi.
vi.setConfig({ testTimeout: 90_000 });

const apiMock = vi.hoisted(() => {
  class ApiError extends Error {
    constructor(
      public readonly status: number,
      message: string,
      public readonly code: string | null = null,
      public readonly correlationId: string | null = null,
    ) {
      super(message);
    }
  }
  return { apiGet: vi.fn(), getGrantedPermissions: vi.fn(), ApiError };
});

vi.mock("@/lib/api", () => ({
  apiGet: apiMock.apiGet,
  getGrantedPermissions: apiMock.getGrantedPermissions,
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
vi.mock("next-intl", () => ({ useTranslations: (ns?: string) => boDich(ns) }));
vi.mock("next/link", async () => {
  const react = await import("react");
  return {
    default: ({ href, children, ...rest }: { href?: unknown; children?: unknown }) =>
      react.createElement("a", { href: typeof href === "string" ? href : "#", ...rest }, children as never),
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

const QUYEN_XEM = "eCommerce.Shipping.Shipments.View";
const ID_VAN_DON = "11111111-1111-1111-1111-111111111111";
const ORDER_ID = "22222222-2222-2222-2222-222222222222";

type SuKien = {
  id: string;
  status: number;
  mappedStatus?: number | null;
  providerStatusCode?: string | null;
  providerOccurredAtUtc?: string | null;
  receivedAtUtc?: string | null;
  failureCode?: string | null;
};

async function renderEvents(items: SuKien[], coMaHang = true): Promise<string> {
  const { ShipmentEvents } = await import("@/components/shipping/ShipmentEvents");
  return renderToStaticMarkup(createElement(ShipmentEvents, { items: items as never, coMaHang }));
}

/** Tách từng `<li>` của timeline để khẳng định THEO DÒNG (không khớp nhầm giữa các dòng). */
function cacDong(html: string): string[] {
  return html.split("<li ").slice(1);
}

function dongCoKhoa(html: string, khoa: string): string {
  const d = cacDong(html).find((x) => x.includes(`data-testid="shipment-event-${khoa}"`));
  if (!d) throw new Error(`không có dòng sự kiện ${khoa}`);
  return d;
}

const SK: Record<string, SuKien> = {
  applied: { id: "e1", status: 1, mappedStatus: 2, providerStatusCode: "3", providerOccurredAtUtc: "2026-12-01T01:00:00Z" },
  ignoredStale: { id: "e2", status: 3, mappedStatus: 1, providerStatusCode: "2", providerOccurredAtUtc: "2026-12-02T01:00:00Z" },
  pending: { id: "e3", status: 6, mappedStatus: 7, providerStatusCode: "5", providerOccurredAtUtc: "2026-12-03T01:00:00Z" },
  rejected: {
    id: "e4",
    status: 4,
    providerStatusCode: "9",
    providerOccurredAtUtc: "2026-12-04T01:00:00Z",
    failureCode: "eCommerce:Shipping:0210",
  },
};

describe("ShipmentEvents — render timeline sự kiện (D-537 (ii), BR-005)", () => {
  it("mới nhất trước: 4 sự kiện theo mốc giờ hãng ⇒ rejected, pending, ignoredStale, applied", async () => {
    // đảo thứ tự đầu vào để chứng minh component tự sắp (không tin thứ tự server)
    const html = await renderEvents([SK.applied!, SK.pending!, SK.rejected!, SK.ignoredStale!]);
    const thuTu = cacDong(html).map((d) => /shipment-event-(\w+)"/.exec(d)?.[1]);
    expect(thuTu).toEqual(["rejected", "pendingConfirmation", "ignoredStale", "applied"]);
  });

  it("PendingConfirmation = tone warning, IgnoredStale = tone info, Rejected = danger, Applied = success (KHÁC nhau)", async () => {
    const html = await renderEvents([SK.applied!, SK.ignoredStale!, SK.pending!, SK.rejected!]);
    expect(dongCoKhoa(html, "pendingConfirmation")).toContain('data-tone="warning"');
    expect(dongCoKhoa(html, "ignoredStale")).toContain('data-tone="info"');
    expect(dongCoKhoa(html, "rejected")).toContain('data-tone="danger"');
    expect(dongCoKhoa(html, "applied")).toContain('data-tone="success"');
  });

  it("ghi chú đúng dòng: pending-note chỉ ở PendingConfirmation, stale-note chỉ ở IgnoredStale", async () => {
    const html = await renderEvents([SK.applied!, SK.ignoredStale!, SK.pending!, SK.rejected!]);
    expect(dongCoKhoa(html, "pendingConfirmation")).toContain('data-testid="shipment-event-pending-note"');
    expect(dongCoKhoa(html, "pendingConfirmation")).not.toContain("shipment-event-stale-note");
    expect(dongCoKhoa(html, "ignoredStale")).toContain('data-testid="shipment-event-stale-note"');
    expect(dongCoKhoa(html, "ignoredStale")).not.toContain("shipment-event-pending-note");
    for (const khoa of ["applied", "rejected"]) {
      const d = dongCoKhoa(html, khoa);
      expect(d, khoa).not.toContain("shipment-event-pending-note");
      expect(d, khoa).not.toContain("shipment-event-stale-note");
    }
  });

  it("PendingConfirmation có trạng thái đích ⇒ tiêu đề nêu trạng thái; thiếu ⇒ khoá NoStatus", async () => {
    const co = await renderEvents([SK.pending!]);
    expect(co).toContain("common.shipping.events.kind.pendingConfirmation:");
    expect(co).toContain("common.shipping.status.7");
    expect(co).not.toContain("pendingConfirmationNoStatus");
    const thieu = await renderEvents([{ ...SK.pending!, mappedStatus: null }]);
    expect(thieu).toContain("common.shipping.events.kind.pendingConfirmationNoStatus");
  });

  it("Rejected hiện mã lỗi; sự kiện khác KHÔNG có ô mã lỗi", async () => {
    const html = await renderEvents([SK.applied!, SK.rejected!]);
    expect(dongCoKhoa(html, "rejected")).toContain('data-testid="shipment-event-failure-code"');
    expect(dongCoKhoa(html, "rejected")).toContain("eCommerce:Shipping:0210");
    expect(dongCoKhoa(html, "applied")).not.toContain("shipment-event-failure-code");
  });

  it("BR-005 chỉ đọc: 0 nút / form / input (không sửa, không xoá sổ sự kiện); có dòng 'chỉ đọc'", async () => {
    const html = await renderEvents([SK.applied!, SK.ignoredStale!, SK.pending!, SK.rejected!]);
    expect(html).not.toMatch(/<button/i);
    expect(html).not.toMatch(/<form/i);
    expect(html).not.toMatch(/<input/i);
    expect(html).toContain("common.shipping.events.readonly");
  });

  it("rỗng: có mã hãng ⇒ khoá empty; chưa có mã hãng ⇒ khoá noTracking; cả hai KHÔNG dựng danh sách và KHÔNG là lỗi", async () => {
    const coMa = await renderEvents([], true);
    expect(coMa).toContain("common.shipping.events.empty");
    expect(coMa).not.toContain("noTracking");
    const chuaCoMa = await renderEvents([], false);
    expect(chuaCoMa).toContain("common.shipping.events.noTracking");
    for (const h of [coMa, chuaCoMa]) {
      expect(h).not.toContain("<ol");
      expect(h).not.toContain('role="alert"');
    }
  });

  it("giá trị status lạ ⇒ khoá unknown, tone info, không ném lỗi", async () => {
    const html = await renderEvents([{ id: "x", status: 99, receivedAtUtc: "2026-12-01T00:00:00Z" }]);
    expect(dongCoKhoa(html, "unknown")).toContain('data-tone="info"');
  });
});

describe("ShipmentEventsError — lỗi riêng timeline (BR-011)", () => {
  it("Alert danger role=alert + link thử lại đúng href + mã tra cứu chỉ khi có", async () => {
    const { ShipmentEventsError } = await import("@/components/shipping/ShipmentEvents");
    const co = renderToStaticMarkup(
      createElement(ShipmentEventsError, { detail: "HTTP 500", correlationId: "abc123", retryHref: "/vi/order/manage/1" }),
    );
    expect(co).toContain('role="alert"');
    expect(co).toContain('data-testid="shipment-events-error"');
    expect(co).toContain('href="/vi/order/manage/1"');
    expect(co).toContain('data-testid="shipment-events-retry"');
    expect(co).toContain("abc123");
    expect(co).toContain('data-testid="shipment-events-error-correlation"');
    const khong = renderToStaticMarkup(
      createElement(ShipmentEventsError, { detail: "HTTP 500", retryHref: "/vi/order/manage/1" }),
    );
    expect(khong).not.toContain("shipment-events-error-correlation");
  });
});

// ─────────────────────────────── OrderShipmentPanel (async RSC) ───────────────────────────────
function vanDon(over: Record<string, unknown> = {}) {
  return {
    id: ID_VAN_DON,
    generation: 1,
    status: 2,
    statusSource: 1,
    providerCode: "GHN",
    providerTrackingCode: "GHN-TRACK-1",
    codAmount: 0,
    ...over,
  };
}

/** `apiGet` giả theo đường dẫn: danh sách vận đơn / lịch sử gọi hãng / sự kiện. */
function dungApi(opts: { vandon?: unknown[]; suKien?: unknown[] | Error }) {
  apiMock.apiGet.mockImplementation(async (path: string) => {
    if (path.includes("/events")) {
      if (opts.suKien instanceof Error) throw opts.suKien;
      return { items: opts.suKien ?? [], totalCount: (opts.suKien as unknown[] | undefined)?.length ?? 0 };
    }
    if (path.includes("/create-attempts")) return { items: [], totalCount: 0 };
    return { items: opts.vandon ?? [], totalCount: (opts.vandon ?? []).length };
  });
}

async function renderPanel(): Promise<string> {
  const { OrderShipmentPanel } = await import("@/components/shipping/OrderShipmentPanel");
  const el = await OrderShipmentPanel({ orderId: ORDER_ID, retryHref: "/vi/order/manage/1" });
  return renderToStaticMarkup(el);
}

const duongDanSuKien = () =>
  apiMock.apiGet.mock.calls.map((c) => c[0] as string).filter((p) => p.includes("/events"));

describe("OrderShipmentPanel — nhãn nguồn + timeline (D-537)", () => {
  beforeEach(() => {
    apiMock.apiGet.mockReset();
    apiMock.getGrantedPermissions.mockReset();
    apiMock.getGrantedPermissions.mockResolvedValue(new Set([QUYEN_XEM]));
  });

  it("BR-004 / D-537 (i): nhãn nguồn theo statusSource — Reconciliation ≠ Webhook; thiếu/lạ ⇒ unknown; badge giữ nguồn `status`", async () => {
    for (const [nguon, khoa] of [
      [0, "webhook"],
      [1, "reconciliation"],
      [2, "manual"],
      [3, "pull"],
      [4, "command"],
      [77, "unknown"],
      [undefined, "unknown"],
    ] as const) {
      dungApi({ vandon: [vanDon({ statusSource: nguon, status: 2 })], suKien: [] });
      const html = await renderPanel();
      const m = /data-testid="shipment-status-source">([^<]*)</.exec(html);
      expect(m?.[1], `statusSource=${String(nguon)}`).toBe(`common.shipping.source.${khoa}`);
      // D-537 (iii): badge trạng thái vẫn là `status` (InTransit = 2), không bị nguồn thay đổi
      expect(html).toMatch(/data-testid="shipment-status"[^>]*>common\.shipping\.status\.2</);
    }
  });

  it("có mã hãng ⇒ gọi ĐÚNG 1 lần /events?MaxResultCount=100 của vận đơn hiện hành và dựng timeline", async () => {
    dungApi({ vandon: [vanDon()], suKien: [SK.applied, SK.pending] });
    const html = await renderPanel();
    expect(duongDanSuKien()).toEqual([`/api/v1/shipping/shipments/${ID_VAN_DON}/events?MaxResultCount=100`]);
    expect(html).toContain('data-testid="shipment-events"');
    expect(html).toContain('data-testid="shipment-event-applied"');
    expect(html).toContain('data-testid="shipment-event-pendingConfirmation"');
  });

  it("D-537: CHƯA có mã hãng (Draft) ⇒ KHÔNG gọi /events, hiện khoá noTracking (không phải lỗi)", async () => {
    dungApi({ vandon: [vanDon({ status: 10, providerTrackingCode: null })], suKien: [] });
    const html = await renderPanel();
    expect(duongDanSuKien()).toEqual([]);
    expect(html).toContain("common.shipping.events.noTracking");
    expect(html).not.toContain("shipment-events-error");
  });

  it("mã hãng chuỗi rỗng cũng KHÔNG gọi /events", async () => {
    dungApi({ vandon: [vanDon({ providerTrackingCode: "" })], suKien: [] });
    await renderPanel();
    expect(duongDanSuKien()).toEqual([]);
  });

  it("BR-011: /events lỗi ⇒ chỉ khối sự kiện hiện lỗi (kèm mã tra cứu), khối vận đơn + nguồn trạng thái VẪN còn", async () => {
    dungApi({
      vandon: [vanDon()],
      suKien: new apiMock.ApiError(500, "boom", "eCommerce:Shipping:0900", "corr-77"),
    });
    const html = await renderPanel();
    expect(html).toContain('data-testid="shipment-events-error"');
    expect(html).toContain('data-testid="shipment-events-retry"');
    expect(html).toContain("corr-77");
    expect(html).not.toContain('data-testid="shipment-events"');
    // panel không sập
    expect(html).toContain('data-testid="shipment-panel"');
    expect(html).toContain('data-testid="shipment-status-source"');
    expect(html).not.toContain('data-testid="shipment-error"');
  });

  it("thiếu quyền View ⇒ chỉ thông báo, 0 lời gọi API (không rò sự kiện)", async () => {
    apiMock.getGrantedPermissions.mockResolvedValue(new Set<string>());
    dungApi({ vandon: [vanDon()], suKien: [SK.applied] });
    const html = await renderPanel();
    expect(html).toContain('data-testid="shipment-view-denied"');
    expect(apiMock.apiGet).not.toHaveBeenCalled();
    expect(html).not.toContain("shipment-events");
  });
});

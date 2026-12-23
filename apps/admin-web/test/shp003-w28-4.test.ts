/**
 * `SHP-003` · `W28-4` — `D-644` ⑥: ô COD của khối vận đơn (`shp-001` §10, `ADR-07`) chỉ đọc và chú thích chỉ sang
 * khối "Tiền thu hộ" bằng đúng tên khối, ở cả hai ngôn ngữ. Render `OrderShipmentPanel` với tệp message thật.
 */
import * as ReactRuntime from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it, vi } from "vitest";

import en from "../messages/en.json";
import viMessages from "../messages/vi.json";

(globalThis as { React?: unknown }).React = ReactRuntime;
// Nạp động lần đầu transform cả `@ecommerce/ui` (Windows nguội > 30 s) — thời gian NẠP module, không nới ngưỡng hành vi.
vi.setConfig({ testTimeout: 90_000 });

const ngonNgu = vi.hoisted(() => ({ locale: "vi", messages: {} as Record<string, unknown> }));

vi.mock("next-intl", async () => {
  const that = await vi.importActual<typeof import("next-intl")>("next-intl");
  return {
    ...that,
    useTranslations: (namespace?: string) =>
      that.createTranslator({ locale: ngonNgu.locale, messages: ngonNgu.messages, namespace } as never),
  };
});
vi.mock("next-intl/server", async () => {
  const that = await vi.importActual<typeof import("next-intl")>("next-intl");
  return {
    getTranslations: async (namespace?: string) =>
      that.createTranslator({ locale: ngonNgu.locale, messages: ngonNgu.messages, namespace } as never),
  };
});
vi.mock("@/lib/api", () => ({
  ApiError: class extends Error {},
  getGrantedPermissions: async (names: string[]) => new Set(names),
  apiGet: async (path: string) =>
    path.startsWith("/api/v1/shipping/shipments?")
      ? {
          items: [
            {
              id: "11111111-1111-1111-1111-111111111111",
              status: 0,
              generation: 1,
              providerCode: "ghn",
              providerTrackingCode: "GHN123",
              codAmount: 250000,
              codCurrency: "VND",
              createdAtUtc: "2026-12-23T02:00:00Z",
            },
          ],
        }
      : { items: [] },
}));
vi.mock("@/components/shipping/CodPanel", () => ({
  CodPanel: () => null,
  CodPanelSkeleton: () => null,
}));
vi.mock("next/navigation", () => ({ useRouter: () => ({ push() {}, refresh() {} }) }));
vi.mock("next/link", async () => {
  const react = await import("react");
  return {
    default: ({ href, children, ...rest }: { href?: string; children?: unknown }) =>
      react.createElement("a", { href, ...rest }, children as never),
  };
});

const giaiMa = (s: string) => s.replace(/&quot;/g, '"').replace(/&#x27;/g, "'").replace(/&amp;/g, "&");

async function oCod(locale: "vi" | "en"): Promise<{ o: string; chuThich: string }> {
  ngonNgu.locale = locale;
  ngonNgu.messages = locale === "vi" ? viMessages : en;
  const { OrderShipmentPanel } = await import("../components/shipping/OrderShipmentPanel");
  const html = renderToStaticMarkup(await OrderShipmentPanel({ orderId: "don-1", retryHref: "/x" }) as never);

  const viTri = html.indexOf('data-testid="shipment-cod"');
  expect(viTri).toBeGreaterThan(0);
  const o = html.slice(html.lastIndexOf("<dd", viTri), html.indexOf("</dd>", viTri));
  const chuThich = /data-testid="shipment-cod-note"[^>]*>([^<]*)</.exec(o)?.[1] ?? "";
  return { o, chuThich: giaiMa(chuThich) };
}

describe("D-644 — chú thích ô COD của khối vận đơn (shp-001 §10)", () => {
  it.each([
    ["vi", viMessages, /liên hệ vận hành/i],
    ["en", en, /contact operations/i],
  ] as const)("%s: chỉ sang đúng tên khối Tiền thu hộ, không còn lời bảo gọi vận hành", async (locale, m, cuKy) => {
    const { chuThich } = await oCod(locale);
    expect(chuThich).toBe(m.common.shipping.codNote);
    expect(chuThich).toContain(`"${m.common.cod.title}"`);
    expect(chuThich).not.toMatch(cuKy);
  });

  it("ô COD chỉ đọc: có số tiền, không có ô nhập hay nút (ADR-07)", async () => {
    const { o } = await oCod("vi");
    expect(o).toContain("250.000");
    expect(o).not.toMatch(/<(input|button|select|textarea)\b/);
  });
});

/**
 * `REP-002` §10 / arch §9.2 (`W32-3`): vùng lãi gộp của màn Báo cáo doanh thu.
 *
 * 📌 `environment: node` (không DOM): render bằng `renderToStaticMarkup`, không phủ thao tác bấm.
 * Mọi ngày trong test là cố định (`HOM_NAY`), không đọc đồng hồ.
 */
import * as ReactRuntime from "react";
import { createElement, type ReactElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, describe, expect, it, vi } from "vitest";

import en from "../messages/en.json";
import viMessages from "../messages/vi.json";
import {
  CO_LAI_GOP,
  grossMarginCsv,
  grossMarginQuery,
  QUYEN_LAI_GOP,
  type GrossMarginPointDto,
  type GrossMarginReportDto,
} from "./report";

(globalThis as { React?: unknown }).React = ReactRuntime;
vi.setConfig({ testTimeout: 90_000 });

const api = vi.hoisted(() => ({
  apiGet: vi.fn(),
  apiGetSafe: vi.fn(),
  getGrantedPermissions: vi.fn(),
  ApiError: class extends Error {
    constructor(
      public readonly status: number,
      message: string,
      public readonly code: string | null = null,
    ) {
      super(message);
    }
  },
}));

function boDich(ns = "") {
  const dich = (khoa: string, thamSo: Record<string, unknown> = {}): string => {
    const giaTri = `${ns}.${khoa}`
      .split(".")
      .reduce<unknown>((nut, k) => (nut as Record<string, unknown> | undefined)?.[k], viMessages);
    if (typeof giaTri !== "string") throw new Error(`thiếu khoá ${ns}.${khoa}`);
    return giaTri.replace(/\{(\w+)\}/g, (_, k: string) => String(thamSo[k]));
  };
  return Object.assign(dich, { rich: dich });
}

vi.mock("@/lib/api", () => api);
vi.mock("next-intl/server", () => ({ getTranslations: async (ns?: string) => boDich(ns) }));
vi.mock("next-intl", () => ({ useTranslations: (ns?: string) => boDich(ns) }));
vi.mock("next/navigation", () => ({ useRouter: () => ({ push() {}, refresh() {} }) }));
vi.mock("next/link", async () => {
  const React = await import("react");
  return {
    default: ({ href, children }: { href: string; children?: unknown }) =>
      React.createElement("a", { href }, children as never),
  };
});

const HOM_NAY = "2026-03-15";
const GM = viMessages.common.reports.revenue.grossMargin;

const DIEM: GrossMarginPointDto = {
  nhan: "2026-03-14",
  tuNgay: "2026-03-14",
  denNgay: "2026-03-14",
  revenueNet: 900000,
  documentDiscountTotal: 10000,
  costAmount: 500000,
  channelFeeAmount: 20000,
  shippingFeeActualAmount: 15000,
  grossProfitAmount: 365000,
  grossMarginPercent: 0.4056,
};

function bc(them: Partial<GrossMarginReportDto> = {}): GrossMarginReportDto {
  return {
    ...DIEM,
    daTongHop: true,
    orderDocumentCount: 8,
    shippingFeeMissingCount: 0,
    channelFeeMissingCount: 0,
    diem: [DIEM],
    hangSku: [{ sku: "SKU-A", quantity: 2, lineAmountTotal: 910000, costAmount: 500000, lineGrossMarginAmount: 410000 }],
    tongSoSku: 7,
    cauNoi: {
      tongLineGrossMarginAmount: 410000,
      documentDiscountTotal: 10000,
      channelFeeAmount: 20000,
      shippingFeeActualAmount: 15000,
      grossProfitAmount: 365000,
    },
    ...them,
  };
}

const TRONG: Partial<GrossMarginReportDto> = {
  costAmount: null,
  grossProfitAmount: null,
  grossMarginPercent: null,
  cauNoi: undefined,
};

async function dung(sku = "", trang = 1): Promise<string> {
  const { GrossMarginSection } = await import("@/components/report/GrossMarginSection");
  return renderToStaticMarkup(
    await GrossMarginSection({
      ky: { tu: "2026-03-14", den: HOM_NAY },
      sku,
      trang,
      homNay: HOM_NAY,
      basePath: "/shop/report/revenue",
      params: { tu: "2026-03-14", den: HOM_NAY, sku },
    }),
  );
}

async function dungVoi(data: GrossMarginReportDto, sku = ""): Promise<string> {
  api.apiGet.mockResolvedValue(data);
  return dung(sku);
}

/** Giá trị các ô KPI theo nhãn. */
function kpi(html: string, nhan: string): string | undefined {
  const sau = html.split(`ui-stat-card__label">${nhan}<`)[1];
  return sau?.match(/ui-stat-card__value[^>]*>(?:<[^>]+>)*([^<]*)</)?.[1];
}

beforeEach(() => {
  vi.clearAllMocks();
});

describe("quyền `Reports.GrossMargin` (D-568)", () => {
  async function trang(coQuyen: boolean, revenueLoi = false) {
    api.getGrantedPermissions.mockResolvedValue(new Set(coQuyen ? [QUYEN_LAI_GOP] : []));
    api.apiGet.mockImplementation(async () => {
      if (revenueLoi) throw new api.ApiError(500, "hỏng");
      return { daTongHop: true, diem: [], dinhNghiaTien: "Câu của server" };
    });
    api.apiGetSafe.mockImplementation(async (_: string, fallback: unknown) => fallback);
    const { default: Page } = await import("@/app/[business]/report/revenue/page");
    return Page({
      params: Promise.resolve({ business: "shop" }),
      searchParams: Promise.resolve({ tu: "2026-03-14", den: HOM_NAY }),
    });
  }

  function coPhanTu(node: unknown, ten: string): boolean {
    if (Array.isArray(node)) return node.some((con) => coPhanTu(con, ten));
    const el = node as ReactElement<{ children?: unknown }> | null;
    if (!el || typeof el !== "object" || !el.props) return false;
    if (typeof el.type === "function" && el.type.name === ten) return true;
    return coPhanTu(el.props.children, ten);
  }

  it("có quyền ⇒ dựng vùng lãi gộp", async () => {
    expect(coPhanTu(await trang(true), "GrossMarginSection")).toBe(true);
  });

  it("không quyền ⇒ không dựng, không gọi gross-margin, vùng doanh thu vẫn có", async () => {
    const cay = await trang(false);
    expect(coPhanTu(cay, "GrossMarginSection")).toBe(false);
    expect(coPhanTu(cay, "RevenueStats")).toBe(true);
    expect(api.apiGet.mock.calls.flat().join()).not.toContain("gross-margin");
  });

  it("gross-margin hỏng ⇒ ErrorState trong vùng, có Thử lại, không ném", async () => {
    api.apiGet.mockRejectedValue(new api.ApiError(403, "cấm", "eCommerce:X:1"));
    const html = await dung("", 2);
    expect(html).toContain(GM.loadErrorTitle);
    expect(html).toContain("403 · eCommerce:X:1");
    expect(html).toContain("skuPage=2");
  });
});

describe("năm cờ (`REP-002` §10)", () => {
  it.each([...CO_LAI_GOP, "orderLevelFeesNotAllocated" as const])("cờ %s ⇒ đúng một nhãn của nó", async (co) => {
    const html = await dungVoi(bc({ diem: [], hangSku: [], [co]: true }));
    for (const khac of [...CO_LAI_GOP, "orderLevelFeesNotAllocated" as const]) {
      expect(html.includes(GM.flags[khac]), khac).toBe(khac === co);
    }
  });

  it("không cờ nào ⇒ không nhãn nào; điểm mang cờ thì cột ghi chú hiện nhãn", async () => {
    const sach = await dungVoi(bc());
    for (const nhan of Object.values(GM.flags)) expect(sach).not.toContain(nhan);

    const html = await dungVoi(bc({ diem: [{ ...DIEM, costMissing: true }] }));
    expect(html).toContain(GM.flags.costMissing);
  });

  it("kỳ đã chốt trước WP-32 (TC-79): lãi gộp `—`, không PRC-001, không gợi ý tổng hợp lại theo cờ kỳ mở", async () => {
    const chot = { ...TRONG, readModelBeforeGrossMargin: true };
    const html = await dungVoi(bc({ ...chot, diem: [{ ...DIEM, ...chot }] }));
    expect(kpi(html, GM.column.grossProfit)).toBe("—");
    expect(kpi(html, GM.column.cost)).toBe("—");
    expect(html).toContain(GM.flags.readModelBeforeGrossMargin);
    expect(html).not.toContain("PRC-001");
    expect(html).not.toContain(GM.flags.feesNotAggregated);
    expect(html).not.toContain("aggregate");
  });
});

describe("`null` và chưa tổng hợp không thành 0", () => {
  it("số `null` ⇒ `—` ở KPI và cầu nối; phí `0` thật vẫn là `0`", async () => {
    const html = await dungVoi(bc({ ...TRONG, channelFeeAmount: null, shippingFeeActualAmount: 0 }));
    for (const nhan of [GM.column.cost, GM.column.grossProfit, GM.column.percent, GM.column.channelFee]) {
      expect(kpi(html, nhan), nhan).toBe("—");
    }
    expect(kpi(html, GM.column.shippingFee)).toBe("0");
    const cauNoi = html.split("gross-margin-bridge")[1].split("</dl>")[0];
    expect(cauNoi.match(/>—</g)).toHaveLength(5);
  });

  it("có số ⇒ hiện số server theo vi-VN, tỷ lệ là phần trăm", async () => {
    const html = await dungVoi(bc());
    expect(kpi(html, GM.column.grossProfit)).toBe("365.000");
    expect(kpi(html, GM.column.percent)).toBe("40,56%");
  });

  it("`daTongHop = false` ⇒ *chưa tổng hợp*, không ô số, không bảng, dù API trả 0", async () => {
    const html = await dungVoi(bc({ daTongHop: false, costAmount: 0, grossProfitAmount: 0, revenueNet: 0 }));
    expect(html).toContain(GM.notAggregatedTitle);
    expect(html).not.toContain("ui-stat-card");
    expect(html).not.toContain("<table");
  });
});

describe("nhãn thiếu phí (TC-91 ⑦)", () => {
  it("số đếm > 0 ⇒ hiện n/m đơn, số đơn sàn và lời cảnh báo", async () => {
    const html = await dungVoi(bc({ shippingFeeMissingCount: 3, channelFeeMissingCount: 2 }));
    expect(html).toContain("3/8 đơn chưa có số phí ship");
    expect(html).toContain("2 đơn sàn chưa có số phí sàn");
    expect(html).toContain(GM.missingFeeHint);
  });

  it.each([0, null])("số đếm = %s ⇒ không hiện", async (n) => {
    const html = await dungVoi(bc({ shippingFeeMissingCount: n, channelFeeMissingCount: n }));
    expect(html).not.toContain("chưa có số phí");
    expect(html).not.toContain(GM.missingFeeHint);
  });
});

describe("hàng SKU", () => {
  it("nhãn lãi gộp dòng, `đang hiện n / tổng`, cột lãi gộp `—`", async () => {
    const html = await dungVoi(bc());
    expect(html).toContain(GM.skuNote);
    expect(html).toContain("đang hiện 1 / 7 SKU");
    expect(html).not.toContain(GM.flags.orderLevelFeesNotAllocated);
  });

  it("lọc SKU ⇒ gửi `sku`, có nhãn tổng của mọi SKU, lãi gộp kỳ và cầu nối trống", async () => {
    const html = await dungVoi(
      bc({ grossProfitAmount: null, grossMarginPercent: null, cauNoi: undefined, orderLevelFeesNotAllocated: true }),
      "SKU-A",
    );
    expect(api.apiGet).toHaveBeenCalledWith(expect.stringContaining("sku=SKU-A"));
    expect(html).toContain("tổng của mọi SKU trong kỳ, không riêng SKU đang lọc");
    expect(kpi(html, GM.column.grossProfit)).toBe("—");
    expect(kpi(html, GM.column.cost)).toBe("500.000");
  });

  it("phân trang: trang 2 bỏ 20 dòng; nhiều hơn một trang mới có thanh phân trang", async () => {
    expect(grossMarginQuery({ tu: "2026-03-14", nguon: 0 }, "", 2)).toBe(
      "tuNgay=2026-03-14&nguon=0&skipCount=20&maxResultCount=20",
    );
    expect(await dungVoi(bc({ tongSoSku: 21 }))).toContain("ui-pagination");
    expect(await dungVoi(bc({ tongSoSku: 20 }))).not.toContain("ui-pagination");
  });
});

describe("nhãn tạm tính, độ tươi, CSV", () => {
  it("chỉ điểm chứa hôm nay mang *tạm tính*", async () => {
    const homNay = { ...DIEM, nhan: HOM_NAY, tuNgay: HOM_NAY, denNgay: HOM_NAY };
    const html = await dungVoi(bc({ diem: [DIEM, homNay] }));
    expect(html).toContain(`${HOM_NAY} (tạm tính)`);
    expect(html).not.toContain("2026-03-14 (tạm tính)");
  });

  it("cảnh báo *số cũ* chỉ theo `isStale`; `asOfUtc` quy UTC+7", async () => {
    const { RevenueFreshness } = await import("@/components/report/RevenueFreshness");
    const ve = (isStale: boolean | null) =>
      renderToStaticMarkup(
        createElement(RevenueFreshness, {
          data: { ngayTongHopMoiNhat: "2026-03-15", asOfUtc: "2026-03-14T18:05:00Z", isStale },
        }),
      );
    expect(ve(true)).toContain("Số cũ");
    expect(ve(true)).toContain("15/03/2026 01:05");
    expect(ve(false)).not.toContain("Số cũ");
    expect(ve(null)).not.toContain("Số cũ");
    expect(renderToStaticMarkup(createElement(RevenueFreshness, { data: null }))).toBe("");
  });

  const TIEU_DE = ["kỳ", "thuần", "ck", "vốn", "sàn", "ship", "lãi", "tỷ lệ"];

  it("CSV đủ cột, `null` thành ô trống", () => {
    const { headers, rows } = grossMarginCsv({ diem: [{ ...DIEM, channelFeeAmount: null }] }, TIEU_DE);
    expect(headers).toEqual(TIEU_DE);
    expect(rows[0]).toEqual(["2026-03-14", "900000", "10000", "500000", "", "15000", "365000", "0.4056"]);
  });

  it("TC-17: thiếu giá vốn ⇒ CSV không có cột lãi gộp và tỷ lệ", () => {
    const thieu = { ...DIEM, costAmount: null, grossProfitAmount: null, grossMarginPercent: null };
    const { headers, rows } = grossMarginCsv({ costMissing: true, diem: [thieu] }, TIEU_DE);
    expect(headers).not.toContain("lãi");
    expect(headers).not.toContain("tỷ lệ");
    expect(rows[0]).toHaveLength(6);
    expect(rows[0]).not.toContain("0");
  });

  it("vi và en cùng bộ khoá của vùng lãi gộp", () => {
    const khoa = (o: object, p = ""): string[] =>
      Object.entries(o).flatMap(([k, v]) => (typeof v === "string" ? [`${p}${k}`] : khoa(v, `${p}${k}.`)));
    expect(khoa(en.common.reports.revenue.grossMargin)).toEqual(khoa(GM));
  });
});

/**
 * `REP-002` §10 / BR-REP-002-013: khoảng chưa tổng hợp không được hiện `0` ở vùng doanh thu.
 *
 * 📌 `environment: node`: render cả trang bằng `renderToStaticMarkup`. CSV đọc từ prop `rows` của nút xuất.
 */
import * as ReactRuntime from "react";
import { type ReactElement, type ReactNode } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it, vi } from "vitest";

import viMessages from "../messages/vi.json";
import type { BaoCaoDoanhThuDto } from "./report";

(globalThis as { React?: unknown }).React = ReactRuntime;
vi.setConfig({ testTimeout: 90_000 });

const api = vi.hoisted(() => ({
  apiGet: vi.fn(),
  apiGetSafe: vi.fn(),
  getGrantedPermissions: vi.fn(),
  ApiError: class extends Error {},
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

const COMMON = viMessages.common;

/** Server thật (`TaoDiem`) luôn trả đủ mọi ngày của khoảng, ngày không có ô mang giá trị `0`. */
function doanhThu(daTongHop: boolean): BaoCaoDoanhThuDto {
  const so = { doanhThuBanLe: 0, doanhThuDonHang: 0, tongDoanhThu: 0, tienVat: 0, soChungTu: 0 };
  return {
    tuNgay: "2026-09-01",
    denNgay: "2026-09-30",
    tongDoanhThu: 0,
    doanhThuBanLe: 0,
    doanhThuDonHang: 0,
    tongTienVat: 0,
    tongSoChungTu: 0,
    daTongHop,
    dinhNghiaTien: "Câu của server",
    diem: Array.from({ length: 30 }, (_, i) => ({ nhan: `2026-09-${String(i + 1).padStart(2, "0")}`, ...so })),
  };
}

/** Prop của phần tử đầu tiên có component tên `ten` trong cây server trả về. */
function propCua(node: ReactNode, ten: string): Record<string, unknown> | undefined {
  if (Array.isArray(node)) {
    for (const con of node) {
      const thay = propCua(con as ReactNode, ten);
      if (thay) return thay;
    }
    return undefined;
  }
  const el = node as ReactElement<Record<string, unknown>> | null;
  if (!el || typeof el !== "object" || !el.props) return undefined;
  if (typeof el.type === "function" && el.type.name === ten) return el.props;
  return propCua(el.props.actions as ReactNode, ten) ?? propCua(el.props.children as ReactNode, ten);
}

async function dungTrang(daTongHop: boolean) {
  api.getGrantedPermissions.mockResolvedValue(new Set());
  api.apiGet.mockResolvedValue(doanhThu(daTongHop));
  // Đơn hàng đọc dữ liệu sống, cho số khác 0 để mọi `0` đứng riêng trên trang đều là của doanh thu.
  api.apiGetSafe.mockResolvedValue({
    tongDon: 5,
    soDonHuy: 1,
    giaTriDon: 700000,
    theoTrangThai: [{ trangThai: "Mới", soDon: 5, giaTriDon: 700000 }],
  });
  const { default: Page } = await import("@/app/[business]/report/revenue/page");
  const cay = await Page({
    params: Promise.resolve({ business: "shop" }),
    searchParams: Promise.resolve({ tu: "2026-09-01", den: "2026-09-30" }),
  });
  const html = renderToStaticMarkup(cay);
  // Bỏ cụm "0 đồng" trong câu giải thích *không phải 0 đồng* trước khi tìm số `0` đứng riêng.
  const chu = html.replace(/<[^>]*>/g, " ").replaceAll("&quot;0 đồng&quot;", "");
  return {
    html,
    soKhong: chu.match(/(?<![\d.,-])0(?!\d|[.,]\d)/g) ?? [],
    csv: propCua(cay, "RevenueExport")?.rows as string[][],
  };
}

describe("vùng doanh thu khi khoảng chưa tổng hợp (BR-REP-002-013)", () => {
  it("`daTongHop = false` kèm các điểm `0` ⇒ không số `0`, không bảng, không cột, CSV không dòng", async () => {
    const { html, soKhong, csv } = await dungTrang(false);

    expect.soft(csv).toEqual([]);
    expect.soft(soKhong).toEqual([]);
    expect.soft(html).not.toContain('id="revenue-table"');
    expect.soft(html).not.toContain("2026-09-15");
    expect.soft(html).toContain(COMMON.reports.revenue.notAggregatedTitle);
    expect.soft(html).toContain(COMMON.chart.empty);
    expect.soft(html).toContain("700.000");
  });

  it("đã tổng hợp mà doanh thu bằng 0 ⇒ `0` thật vẫn hiện ở bảng và CSV", async () => {
    const { html, soKhong, csv } = await dungTrang(true);

    expect(csv).toHaveLength(30);
    expect(csv[0]).toEqual(["2026-09-01", "0", "0", "0", "0", "0"]);
    expect(soKhong.length).toBeGreaterThan(0);
    expect(html).toContain('id="revenue-table"');
    expect(html).toContain("2026-09-15");
    expect(html).not.toContain(COMMON.reports.revenue.notAggregatedTitle);
  });
});

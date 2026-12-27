"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { Input } from "@ecommerce/ui/primitives/Input";
import { DataTable, type DataTableColumn } from "@ecommerce/ui/patterns/DataTable";
import { StatCard } from "@ecommerce/ui/patterns/StatCard";

import { AddressPager } from "@/components/address/AddressPager";
import { ExportCsvButton } from "@/components/report/ExportCsvButton";
import { statCardLabels } from "@/components/report/RevenueStats";
import { tableLabels } from "@/components/report/RevenueTable";
import { amount, int, qty } from "@/lib/format";
import {
  chuaNgay,
  coDangBat,
  grossMarginCsv,
  SKU_PAGE_SIZE,
  tyLePhanTram,
  type CoLaiGop,
  type GrossMarginPointDto,
  type GrossMarginReportDto,
  type GrossMarginSkuDto,
} from "@/lib/report";

const TONE_CO: Record<CoLaiGop, "info" | "warning"> = {
  readModelBeforeGrossMargin: "info",
  feesNotAggregated: "warning",
  costMissing: "warning",
  settlementPending: "info",
};

/**
 * **Vùng lãi gộp** (`REP-002` §10). Mọi số do server tính; `null` hiện `—`, không bao giờ `0`.
 * `daTongHop = false` ⇒ không dựng số nào, vì API vẫn trả `0` cho giá vốn và lãi gộp.
 */
export function GrossMarginView({
  data,
  sku,
  trang,
  homNay,
  basePath,
  params,
  fileName,
}: {
  data: GrossMarginReportDto;
  sku: string;
  trang: number;
  homNay: string;
  basePath: string;
  params: Record<string, string>;
  fileName: string;
}) {
  const tc = useTranslations("common");
  const t = useTranslations("common.reports.revenue.grossMargin");

  if (data.daTongHop !== true) {
    return (
      <div data-testid="report-gross-margin">
        <Alert tone="info" title={t("notAggregatedTitle")}>
          {t("notAggregatedBody")}
        </Alert>
      </div>
    );
  }

  const diem = data.diem ?? [];
  const hang = data.hangSku ?? [];
  const thieuShip = data.shippingFeeMissingCount ?? 0;
  const thieuSan = data.channelFeeMissingCount ?? 0;

  const tongKy = [
    ["revenueNet", amount(data.revenueNet)],
    ["discount", amount(data.documentDiscountTotal)],
    ["cost", amount(data.costAmount)],
    ["channelFee", amount(data.channelFeeAmount)],
    ["shippingFee", amount(data.shippingFeeActualAmount)],
    ["grossProfit", amount(data.grossProfitAmount)],
    ["percent", tyLePhanTram(data.grossMarginPercent)],
  ] as const;

  const cauNoi = [
    ["lineMarginTotal", data.cauNoi?.tongLineGrossMarginAmount],
    ["discount", data.cauNoi?.documentDiscountTotal],
    ["channelFee", data.cauNoi?.channelFeeAmount],
    ["shippingFee", data.cauNoi?.shippingFeeActualAmount],
    ["grossProfit", data.cauNoi?.grossProfitAmount],
  ] as const;

  const so = <Row,>(
    key: Parameters<typeof t>[0],
    cell: (row: Row) => string,
  ): DataTableColumn<Row> => ({ key, header: t(key), numeric: true, cell });

  const cotDiem: DataTableColumn<GrossMarginPointDto>[] = [
    {
      key: "period",
      header: t("column.period"),
      cell: (d) =>
        chuaNgay(d, homNay) ? `${d.nhan ?? ""} (${tc("reports.revenue.provisional")})` : (d.nhan ?? ""),
      rowHeader: true,
      width: 140,
    },
    so("column.revenueNet", (d) => amount(d.revenueNet)),
    so("column.discount", (d) => amount(d.documentDiscountTotal)),
    so("column.cost", (d) => amount(d.costAmount)),
    so("column.channelFee", (d) => amount(d.channelFeeAmount)),
    so("column.shippingFee", (d) => amount(d.shippingFeeActualAmount)),
    so("column.grossProfit", (d) => amount(d.grossProfitAmount)),
    so("column.percent", (d) => tyLePhanTram(d.grossMarginPercent)),
    {
      key: "notes",
      header: t("column.notes"),
      cell: (d) => coDangBat(d).map((co) => t(`flags.${co}`)).join(" · "),
    },
  ];

  const cotSku: DataTableColumn<GrossMarginSkuDto>[] = [
    { key: "sku", header: t("column.sku"), cell: (s) => s.sku ?? "", rowHeader: true },
    so("column.quantity", (s) => qty(s.quantity)),
    so("column.lineAmount", (s) => amount(s.lineAmountTotal)),
    so("column.cost", (s) => amount(s.costAmount)),
    so("column.lineMargin", (s) => amount(s.lineGrossMarginAmount)),
    so("column.grossProfit", (s) => amount(s.grossProfitAmount)),
    { key: "notes", header: t("column.notes"), cell: (s) => (s.costMissing ? t("flags.costMissing") : "") },
  ];

  const csv = grossMarginCsv(data, [
    t("column.period"),
    t("column.revenueNet"),
    t("column.discount"),
    t("column.cost"),
    t("column.channelFee"),
    t("column.shippingFee"),
    t("column.grossProfit"),
    t("column.percent"),
  ]);

  return (
    <section data-testid="report-gross-margin" className="space-y-3">
      <div className="flex items-center justify-between">
        <h2 className="text-[15px] font-semibold">{t("title")}</h2>
        <ExportCsvButton fileName={fileName} headers={csv.headers} rows={csv.rows} label={t("export")} />
      </div>

      {coDangBat(data).map((co) => (
        <Alert key={co} tone={TONE_CO[co]}>
          {t(`flags.${co}`)}
        </Alert>
      ))}

      {data.orderLevelFeesNotAllocated ? <Alert tone="info">{t("flags.orderLevelFeesNotAllocated")}</Alert> : null}

      {thieuShip > 0 || thieuSan > 0 ? (
        <Alert tone="warning">
          {thieuShip > 0 ? (
            <div>{t("missingShippingFee", { count: int(thieuShip), total: int(data.orderDocumentCount) })}</div>
          ) : null}
          {thieuSan > 0 ? <div>{t("missingChannelFee", { count: int(thieuSan) })}</div> : null}
          <div>{t("missingFeeHint")}</div>
        </Alert>
      ) : null}

      <div className="grid grid-cols-4 gap-3">
        {tongKy.map(([khoa, giaTri]) => (
          <StatCard key={khoa} size="md" label={t(`column.${khoa}`)} value={giaTri} labels={statCardLabels(tc)} />
        ))}
      </div>

      <DataTable<GrossMarginPointDto>
        rows={diem}
        columns={cotDiem}
        rowKey={(d) => d.tuNgay ?? d.nhan ?? ""}
        labels={tableLabels(tc, t("pointsCaption"), t("pointsEmpty"))}
      />

      <Card>
        <h3 className="text-[13px] font-semibold mb-2">{t("bridgeTitle")}</h3>
        <DescriptionList data-testid="gross-margin-bridge">
          {cauNoi.map(([khoa, giaTri]) => (
            <DescriptionItem key={khoa} term={t(`column.${khoa}`)} numeric>
              {amount(giaTri)}
            </DescriptionItem>
          ))}
        </DescriptionList>
      </Card>

      <div className="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h3 className="text-[13px] font-semibold">{t("skuTitle")}</h3>
          <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("skuNote")}
          </div>
          <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("skuShowing", { shown: int(hang.length), total: int(data.tongSoSku) })}
          </div>
        </div>
        <form className="flex items-end gap-2" action={basePath} method="get">
          {Object.entries(params)
            .filter(([khoa, giaTri]) => khoa !== "sku" && giaTri)
            .map(([khoa, giaTri]) => (
              <input key={khoa} type="hidden" name={khoa} value={giaTri} />
            ))}
          <Input key={sku} name="sku" defaultValue={sku} aria-label={t("skuFilter")} placeholder={t("skuFilter")} />
          <Button type="submit" variant="secondary">
            {t("skuApply")}
          </Button>
          {sku ? (
            <Button asChild variant="secondary">
              <Link href={`${basePath}?${new URLSearchParams({ ...params, sku: "" }).toString()}`}>
                {t("skuClear")}
              </Link>
            </Button>
          ) : null}
        </form>
      </div>

      <DataTable<GrossMarginSkuDto>
        rows={hang}
        columns={cotSku}
        rowKey={(s) => s.sku ?? ""}
        labels={tableLabels(tc, t("skuCaption"), t("skuEmpty"))}
      />
      <AddressPager
        basePath={basePath}
        params={params}
        pageParam="skuPage"
        page={trang}
        total={data.tongSoSku ?? 0}
        pageSize={SKU_PAGE_SIZE}
      />
    </section>
  );
}

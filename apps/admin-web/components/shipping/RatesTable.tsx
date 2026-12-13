"use client";

import { useTranslations } from "next-intl";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { DataTable, type DataTableColumn } from "@ecommerce/ui/patterns/DataTable";

import { dateOnly, int, money } from "@/lib/format";
import type { ShippingRateDto } from "@/lib/shipping-catalog";
import { useNhanBang } from "./catalogShared";

/**
 * **Bảng giá ước tính** (chỉ đọc — `D-526`). ⚠️ Chỉ để TẠM TÍNH (ADR-04): cảnh báo vàng nằm ở trang, không ở bảng.
 * Tiền hiển thị đúng số server trả (`money` = `vi-VN`, không tự làm tròn/tính lại — F5); mã tiền tệ ở cột riêng.
 */
export function RatesTable({ items, filtered }: { items: ShippingRateDto[]; filtered: boolean }) {
  const t = useTranslations("common.shippingCatalog.rates");
  const dash = useTranslations("common")("notAvailable");
  const labels = useNhanBang(t("caption"), t("empty.title"), t("empty.filtered"), t("loadError"));

  const columns: DataTableColumn<ShippingRateDto>[] = [
    {
      key: "service",
      header: t("service"),
      width: 170,
      rowHeader: true,
      cell: (r) => (
        <span>
          <span className="font-mono">{r.providerCode ?? dash}</span> · <span className="font-mono">{r.providerServiceId ?? dash}</span>
        </span>
      ),
    },
    { key: "from", header: t("fromProvince"), width: 100, cell: (r) => r.fromProvinceCode || dash },
    { key: "to", header: t("toProvince"), width: 100, cell: (r) => r.toProvinceCode || t("allProvinces") },
    {
      key: "weight",
      header: t("weight"),
      width: 140,
      numeric: true,
      cell: (r) => `${int(r.weightFromGrams ?? 0)} – ${r.weightToGrams == null ? t("noUpperLimit") : int(r.weightToGrams)}`,
    },
    { key: "baseFee", header: t("baseFee"), width: 110, numeric: true, cell: (r) => money(r.baseFee) },
    { key: "currency", header: t("currency"), width: 70, cell: (r) => r.baseFeeCurrency || dash },
    {
      key: "extra",
      header: t("extraFeePerKg"),
      width: 110,
      numeric: true,
      cell: (r) => (r.extraFeePerKg == null ? dash : money(r.extraFeePerKg)),
    },
    {
      key: "effective",
      header: t("effective"),
      width: 190,
      cell: (r) => `${dateOnly(r.effectiveFrom)} – ${r.effectiveTo ? dateOnly(r.effectiveTo) : t("openEnded")}`,
    },
    {
      key: "source",
      header: t("source"),
      width: 130,
      cell: (r) => (
        <Badge tone={r.source === 1 ? "info" : "neutral"}>{t(`sources.${r.source ?? 0}`)}</Badge>
      ),
    },
  ];

  return (
    <DataTable<ShippingRateDto>
      rows={items}
      columns={columns}
      rowKey={(r) => r.id ?? ""}
      labels={labels}
      loading={false}
      emptyVariant={filtered ? "emptyFiltered" : "empty"}
      data-testid="rates-table"
    />
  );
}

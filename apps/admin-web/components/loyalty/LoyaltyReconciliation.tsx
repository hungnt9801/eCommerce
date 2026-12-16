"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DataTable, type DataTableColumn } from "@ecommerce/ui/patterns/DataTable";

import {
  coLech,
  trangThaiDoiSoat,
  dinhDangDiemCoDau,
  dinhDangSoDiem,
  type LoyaltyReconciliationDto,
  type LoyaltyReconciliationItemDto,
} from "@/lib/loyalty";
import { useLoyaltyTableLabels } from "@/components/loyalty/useLoyaltyTableLabels";

/**
 * **Tab Đối soát** (SRS §10) — `pointsFromDirectory`, `pointsFromLots`, `difference`.
 *
 * 🚨 **Chỉ đọc**: KHÔNG có nút/ô sửa số dư (SRS: "không cho sửa tay số dư từ màn hình này").
 * `difference != 0` ⇒ **ô đỏ** + chữ cảnh báo (không dùng màu làm tín hiệu duy nhất). Nút "tạo ticket" của SRS không
 * có route v1 backing ⇒ không dựng (ghi `gaps`). `truncated` ⇒ báo kết quả bị cắt bớt.
 */
export function LoyaltyReconciliation({
  business,
  data,
}: {
  business: string;
  data: LoyaltyReconciliationDto;
}) {
  const t = useTranslations("common.loyalty.reconciliation");
  const labels = useLoyaltyTableLabels("reconciliation");

  const trangThai = trangThaiDoiSoat(data);
  const lech = trangThai === "lech";
  const items = data.items ?? [];

  const columns: DataTableColumn<LoyaltyReconciliationItemDto>[] = [
    {
      key: "customer",
      header: t("customer"),
      rowHeader: true,
      cell: (row) =>
        row.customerId ? (
          <Link
            href={`/${business}/loyalty?tab=lookup&customerId=${encodeURIComponent(row.customerId)}`}
            className="font-mono text-[11px] underline"
            aria-label={`${t("viewCustomer")} ${row.customerId.slice(0, 8)}`}
          >
            {row.customerId}
          </Link>
        ) : (
          "—"
        ),
    },
    {
      key: "fromDirectory",
      header: t("fromDirectory"),
      numeric: true,
      width: 160,
      cell: (row) => <span className="tabular">{dinhDangSoDiem(row.pointsFromDirectory)}</span>,
    },
    {
      key: "fromLots",
      header: t("fromLots"),
      numeric: true,
      width: 140,
      cell: (row) => <span className="tabular">{dinhDangSoDiem(row.pointsFromLots)}</span>,
    },
    {
      key: "difference",
      header: t("difference"),
      numeric: true,
      width: 120,
      cell: (row) => (
        <span
          className="tabular font-medium"
          style={coLech(row.difference) ? { color: "var(--danger-on-soft)" } : undefined}
        >
          {dinhDangDiemCoDau(row.difference)}
        </span>
      ),
    },
  ];

  return (
    <div className="space-y-3" data-testid="loyalty-reconciliation">
      <div className="grid gap-3 sm:grid-cols-3">
        <Cell label={t("fromDirectory")} value={dinhDangSoDiem(data.pointsFromDirectory)} testId="loyalty-recon-directory" />
        <Cell label={t("fromLots")} value={dinhDangSoDiem(data.pointsFromLots)} testId="loyalty-recon-lots" />
        <Cell
          label={t("difference")}
          value={dinhDangDiemCoDau(data.difference)}
          testId="loyalty-recon-difference"
          loi={lech}
          note={trangThai === "lech" ? t("mismatch") : trangThai === "khop" ? t("matched") : t("inconclusive")}
        />
      </div>

      {data.customerId == null ? (
        <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("customersChecked", { count: dinhDangSoDiem(data.customersChecked ?? 0) })}
        </p>
      ) : null}

      {data.truncated ? <Alert tone="warning">{t("truncated")}</Alert> : null}

      {data.customerId == null ? (
        <section className="space-y-2">
          <h2 className="text-[13px] font-semibold">{t("itemsTitle")}</h2>
          <DataTable<LoyaltyReconciliationItemDto>
            rows={items}
            columns={columns}
            rowKey={(row) => row.customerId ?? ""}
            labels={labels}
            loading={false}
            emptyVariant="empty"
          />
        </section>
      ) : null}
    </div>
  );
}

function Cell({
  label,
  value,
  testId,
  loi = false,
  note,
}: {
  label: string;
  value: string;
  testId: string;
  loi?: boolean;
  note?: string;
}) {
  return (
    <Card
      as="section"
      data-testid={testId}
      data-state={loi ? "mismatch" : undefined}
      style={loi ? { background: "var(--danger-soft)", borderColor: "var(--danger-on-soft)" } : undefined}
    >
      <div className="text-[11px]" style={{ color: loi ? "var(--danger-on-soft)" : "var(--text-muted-strong)" }}>
        {label}
      </div>
      <div
        className="tabular mt-1 text-[22px] font-semibold leading-none"
        style={loi ? { color: "var(--danger-on-soft)" } : undefined}
      >
        {value}
      </div>
      {note ? (
        <div
          className="mt-1 text-[11px]"
          role={loi ? "alert" : undefined}
          style={{ color: loi ? "var(--danger-on-soft)" : "var(--text-muted-strong)" }}
        >
          {note}
        </div>
      ) : null}
    </Card>
  );
}

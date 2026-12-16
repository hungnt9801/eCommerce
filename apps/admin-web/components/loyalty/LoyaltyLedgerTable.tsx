"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { DataTable, type DataTableColumn } from "@ecommerce/ui/patterns/DataTable";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

import { dateTime } from "@/lib/format";
import {
  dinhDangDiemCoDau,
  dinhDangSoDiem,
  hrefThamChieu,
  huongBienDong,
  khoaEntryType,
  rutGonMa,
  type LoyaltyLedgerEntryDto,
} from "@/lib/loyalty";
import { useLoyaltyTableLabels } from "@/components/loyalty/useLoyaltyTableLabels";

/**
 * **Bảng lịch sử điểm** (SRS §10) — `occurredAtUtc`, `entryType` (nhãn tiếng Việt), `amountDelta` **có dấu +/−**,
 * `balanceAfter`, `referenceId`. Sắp **giảm dần** theo thời điểm (mặc định BE, đã sắp sẵn).
 *
 * 🚨 **KHÔNG** hiện `RuleId`/`accountId` (DTO cũng không dùng cho cột). Dấu +/− luôn có chữ, không chỉ màu.
 * `referenceId` là **liên kết tới đơn** khi `referenceType = Order` (`hrefThamChieu`); loại khác hiện mã rút gọn.
 * Ba trạng thái: rỗng (`ledger.empty`) ≠ lỗi (`LoyaltyLoadError`); tải = `loading.tsx` của route.
 */
export function LoyaltyLedgerTable({
  business,
  customerId,
  rows,
  page,
  total,
  pageSize,
}: {
  business: string;
  customerId: string;
  rows: LoyaltyLedgerEntryDto[];
  page: number;
  total: number;
  pageSize: number;
}) {
  const router = useRouter();
  const t = useTranslations("common.loyalty");
  const te = useTranslations("common.loyalty.entryType");
  const tp = useTranslations("common.inventoryBill.pagination");
  const labels = useLoyaltyTableLabels("ledger");

  const paginationLabels: PaginationLabels = {
    range: (from, to, all) => tp("range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) =>
      tp("pageOf", { page: String(current), pageCount: String(pageCount) }),
    pageSize: tp("pageSize"),
    prev: tp("prev"),
    next: tp("next"),
  };

  function hrefTrang(nextPage: number): string {
    const q = new URLSearchParams({ tab: "lookup", customerId, page: String(nextPage) });
    return `/${business}/loyalty?${q.toString()}`;
  }

  const columns: DataTableColumn<LoyaltyLedgerEntryDto>[] = [
    {
      key: "time",
      header: t("ledger.columns.time"),
      width: 150,
      cell: (row) => <span className="tabular">{dateTime(row.occurredAtUtc)}</span>,
    },
    {
      key: "type",
      header: t("ledger.columns.type"),
      width: 160,
      cell: (row) => {
        const khoa = khoaEntryType(row.entryType);
        return khoa ? te(khoa) : (row.entryType ?? "—");
      },
    },
    {
      key: "delta",
      header: t("ledger.columns.delta"),
      width: 120,
      numeric: true,
      cell: (row) => {
        const huong = huongBienDong(row.amountDelta);
        return (
          <span
            className="tabular font-medium"
            data-testid="loyalty-delta"
            style={{
              color:
                huong === "tang"
                  ? "var(--success-on-soft)"
                  : huong === "giam"
                    ? "var(--danger-on-soft)"
                    : undefined,
            }}
          >
            {dinhDangDiemCoDau(row.amountDelta)}
          </span>
        );
      },
    },
    {
      key: "balanceAfter",
      header: t("ledger.columns.balanceAfter"),
      width: 120,
      numeric: true,
      cell: (row) => <span className="tabular">{dinhDangSoDiem(row.balanceAfter)}</span>,
    },
    {
      key: "reference",
      header: t("ledger.columns.reference"),
      width: 150,
      cell: (row) => {
        const href = hrefThamChieu(business, row.referenceType, row.referenceId);
        const ma = rutGonMa(row.referenceId);
        return href ? (
          <Link
            href={href}
            className="font-mono text-[11px] underline"
            aria-label={t("ledger.referenceOrder", { id: ma })}
          >
            {ma}
          </Link>
        ) : (
          <span className="font-mono text-[11px]">{ma}</span>
        );
      },
    },
    {
      key: "note",
      header: t("ledger.columns.note"),
      cell: (row) => row.note || <span style={{ color: "var(--text-muted-strong)" }}>—</span>,
    },
  ];

  return (
    <section className="space-y-2" data-testid="loyalty-ledger">
      <h2 className="text-[13px] font-semibold">
        {t("ledger.title")}{" "}
        <span className="font-normal" style={{ color: "var(--text-muted-strong)" }}>
          · {t("ledger.total", { total: dinhDangSoDiem(total) })}
        </span>
      </h2>

      <DataTable<LoyaltyLedgerEntryDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id ?? `${row.occurredAtUtc}-${row.referenceId}`}
        labels={labels}
        loading={false}
        emptyVariant="empty"
      />

      {total > pageSize ? (
        <Pagination
          page={page}
          total={total}
          pageSize={pageSize}
          pageSizeOptions={[pageSize]}
          onPageChange={(nextPage) => router.push(hrefTrang(nextPage))}
          labels={paginationLabels}
        />
      ) : null}
    </section>
  );
}

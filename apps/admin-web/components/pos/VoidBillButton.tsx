"use client";

import { useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { AlertDialog } from "@ecommerce/ui/primitives/AlertDialog";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";

import { docLoiApi } from "@/lib/api-error";
import { dateTime, money } from "@/lib/format";
import { BILL_STATUS_LABEL, paymentIcon, type RetailBillDto } from "@/lib/pos";

/**
 * **Nút HUỶ hoá đơn** (đảo tồn + đảo tiền) — `WP-06`, quyền `eCommerce.Pos.Void`.
 *
 * 🚨 **KHÔNG ẩn nút khi ca đã kết rồi để server báo lỗi** — ngược với quy tắc "không hiện nút rồi báo lỗi"
 * (`04 §6.4`): hoá đơn của ca đã kết thì nút **không render** (`cashSessionClosed` do API trả).
 * 📌 Lý do thứ hai: huỷ là thao tác **đảo doanh thu** ⇒ luôn hỏi lý do (audit + đối chiếu két).
 *
 * 🔒 `UI-50` (`BR-17`, A-07): thay hộp thoại prompt của trình duyệt bằng `AlertDialog` + `Textarea`
 *    (focus trap + `Esc` + trả focus do Radix), giữ POST `{ reason }` tới `/api/proxy/v1/pos/bills/{id}/void`,
 *    `router.refresh()` khi thành công và single-flight `dangGui`.
 */
export function VoidBillButton({
  billId,
  billNumber,
  daHuy,
  caDaKet,
}: {
  billId: string;
  billNumber: string;
  daHuy: boolean;
  caDaKet: boolean;
}) {
  const router = useRouter();
  const t = useTranslations("common.pos");
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [lyDo, setLyDo] = useState("");

  if (daHuy || caDaKet) {
    return (
      <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
        {t("void.locked")}
      </span>
    );
  }

  async function huy() {
    if (dangGui) return;

    const lyDoSach = lyDo.trim();

    if (lyDoSach.length === 0) {
      setLoi(t("void.reasonNeeded"));
      return;
    }

    setDangGui(true);
    setLoi(null);

    try {
      const res = await fetch(`/api/proxy/v1/pos/bills/${billId}/void`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ reason: lyDoSach }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(failure.code ? `${failure.code} — ${failure.message}` : failure.message);
        return;
      }

      setLyDo("");
      router.refresh();
    } catch {
      setLoi(t("void.networkError"));
    } finally {
      setDangGui(false);
    }
  }

  return (
    <span className="inline-flex flex-col items-start">
      <AlertDialog
        title={t("void.title", { number: billNumber })}
        description={t("void.description")}
        labels={{ confirm: t("void.confirm"), cancel: t("void.dismiss") }}
        onConfirm={() => void huy()}
        onOpenAutoFocus={(event) => {
          event.preventDefault();
          textareaRef.current?.focus();
        }}
        trigger={
          <Button type="button" variant="ghost" size="sm" disabled={dangGui}>
            {dangGui ? t("void.done") : t("list.void")}
          </Button>
        }
      >
        <Textarea
          ref={textareaRef}
          rows={3}
          aria-label={t("void.reason")}
          value={lyDo}
          invalid={Boolean(loi)}
          onChange={(event) => setLyDo(event.target.value)}
        />
      </AlertDialog>

      {loi ? (
        <span role="alert" className="text-[11px]" style={{ color: "var(--danger)" }}>
          {loi}
        </span>
      ) : null}
    </span>
  );
}

export type PosBillListFilters = {
  q: string;
  warehouseId: string;
  status: string;
  from: string;
  to: string;
  page: number;
};

export type PosBillWarehouse = { id: string; code: string; name: string };

/**
 * **Bảng DS hoá đơn bán lẻ + phân trang** — `DataTable` + `Pagination` (`UI-50` §3.3).
 *
 * ℹ️ Adapter client mỏng đặt **cùng tệp** với `VoidBillButton` để giữ đúng phạm vi 4 tệp của đợt này;
 *    server page truyền dữ liệu đã tải (serializable) xuống. Đề xuất tách ra
 *    `components/pos/PosBillListTable.tsx` ở đợt sau (ORCH quyết).
 *
 * 🔒 D5/D6: giữ `PAGE_SIZE=30`, tham số `q,warehouseId,status,from,to,page`, link in tab mới và nút huỷ;
 *    chỉ đổi lớp trình bày. 0 hex/rgb — chỉ token.
 */
export function PosBillListTable({
  business,
  rows,
  warehouses,
  filters,
  page,
  total,
  pageSize,
}: {
  business: string;
  rows: RetailBillDto[];
  warehouses: PosBillWarehouse[];
  filters: PosBillListFilters;
  page: number;
  total: number;
  pageSize: number;
}) {
  const router = useRouter();
  const t = useTranslations("common.pos");
  const tc = useTranslations("common.dataTable");

  const khoTheoId = new Map(warehouses.map((kho) => [kho.id, kho]));
  const appliedCount = [filters.q, filters.warehouseId, filters.status].filter(Boolean).length;

  const hrefFor = (nextPage: number): string => {
    const q = new URLSearchParams();
    if (filters.q) q.set("q", filters.q);
    if (filters.warehouseId) q.set("warehouseId", filters.warehouseId);
    if (filters.status) q.set("status", filters.status);
    if (filters.from) q.set("from", filters.from);
    if (filters.to) q.set("to", filters.to);
    q.set("page", String(nextPage));
    return `/${business}/pos/bill/list?${q.toString()}`;
  };

  const dataTableLabels: DataTableLabels = {
    caption: t("list.title"),
    loading: tc("loading"),
    empty: t("list.empty"),
    emptyFiltered: t("list.empty"),
    error: t("list.tableError"),
    retry: tc("retry"),
    selectRow: (rowName) => tc("selectRow", { rowName }),
    selectAllPage: tc("selectAllPage"),
    selectAllMatching: (count) => tc("selectAllMatching", { count: String(count) }),
    clearSelection: tc("clearSelection"),
    sortAsc: (column) => tc("sortAsc", { column }),
    sortDesc: (column) => tc("sortDesc", { column }),
    sortNone: (column) => tc("sortNone", { column }),
    groupCount: (count) => tc("groupCount", { count: String(count) }),
    totalRow: tc("totalRow"),
    clearFilters: tc("clearFilters"),
  };

  const paginationLabels: PaginationLabels = {
    range: (from, to, all) =>
      t("list.range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) =>
      t("list.page", { page: String(current), total: String(pageCount) }),
    pageSize: t("list.pageSize"),
    prev: t("list.prev"),
    next: t("list.next"),
  };

  const statusLabel = (status: string | null | undefined): string => {
    if (status === "Completed") return t("status.completed");
    if (status === "Voided") return t("status.voided");
    return status ? (BILL_STATUS_LABEL[status] ?? status) : "";
  };

  const columns: DataTableColumn<RetailBillDto>[] = [
    {
      key: "number",
      header: t("list.columns.number"),
      width: 130,
      rowHeader: true,
      cell: (row) => <code>{row.number}</code>,
    },
    {
      key: "time",
      header: t("list.columns.time"),
      width: 150,
      cell: (row) => (
        <span className="tabular" style={{ color: "var(--text-muted)" }}>
          {dateTime(row.creationTime)}
        </span>
      ),
    },
    {
      key: "warehouse",
      header: t("list.columns.warehouse"),
      width: 150,
      cell: (row) => {
        const kho = khoTheoId.get(row.warehouseId ?? "");
        return (
          <span className="text-[13px]" title={kho?.name}>
            {kho ? kho.code : (row.warehouseId ?? "").slice(0, 8)}
          </span>
        );
      },
    },
    {
      key: "products",
      header: t("list.columns.products"),
      width: 260,
      cell: (row) => {
        const lines = row.lines ?? [];
        if (lines.length === 0) return "—";
        const text = lines
          .slice(0, 2)
          .map((d) => `${d.productName ?? d.sku} ×${d.quantity}`)
          .join(" · ");
        return text + (lines.length > 2 ? "…" : "");
      },
    },
    {
      key: "subtotal",
      header: t("list.columns.subtotal"),
      numeric: true,
      width: 120,
      cell: (row) => money(row.subtotal),
    },
    {
      key: "discount",
      header: t("list.columns.discount"),
      numeric: true,
      width: 110,
      cell: (row) => (
        <span style={{ color: "var(--danger)" }}>
          {money((row.lineDiscountTotal ?? 0) + (row.discountTotal ?? 0))}
        </span>
      ),
    },
    {
      key: "total",
      header: t("list.columns.total"),
      numeric: true,
      width: 130,
      cell: (row) => <span className="font-medium">{money(row.totalPayment)}</span>,
    },
    {
      key: "paid",
      header: t("list.columns.paid"),
      numeric: true,
      width: 120,
      cell: (row) => money(row.paidAmount),
    },
    {
      key: "debt",
      header: t("list.columns.debt"),
      numeric: true,
      width: 110,
      cell: (row) => (
        <span style={{ color: Number(row.debtAmount ?? 0) > 0 ? "var(--danger)" : "inherit" }}>
          {money(row.debtAmount)}
        </span>
      ),
    },
    {
      key: "payment",
      header: t("list.columns.payment"),
      width: 100,
      cell: (row) => (
        <span className="inline-flex gap-1">
          {(row.paymentMethods ?? []).map((m) => (
            <span key={m} title={m}>
              {paymentIcon(m)}
            </span>
          ))}
        </span>
      ),
    },
    {
      key: "status",
      header: t("list.columns.status"),
      width: 150,
      cell: (row) => (
        <span className="inline-flex flex-col gap-0.5">
          <Badge tone={row.status === "Voided" ? "danger" : "success"} size="sm">
            {statusLabel(row.status)}
          </Badge>
          {row.voidReason ? (
            <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
              {row.voidReason}
            </span>
          ) : null}
        </span>
      ),
    },
    {
      key: "actions",
      header: t("list.columns.actions"),
      width: 120,
      hideable: false,
      cell: (row) => (
        <span className="inline-flex items-center gap-2">
          <Link className="underline" href={`/${business}/print/bill/${row.id}`} target="_blank">
            {t("list.print")}
          </Link>
          <VoidBillButton
            billId={row.id ?? ""}
            billNumber={row.number ?? ""}
            daHuy={row.status === "Voided"}
            caDaKet={row.cashSessionClosed ?? false}
          />
        </span>
      ),
    },
  ];

  return (
    <div className="space-y-2">
      <DataTable<RetailBillDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id ?? row.number ?? ""}
        labels={dataTableLabels}
        emptyVariant={appliedCount > 0 ? "emptyFiltered" : "empty"}
        onClearFilters={() => router.push(`/${business}/pos/bill/list`)}
        caption={t("list.title")}
      />

      <Pagination
        page={page}
        total={total}
        pageSize={pageSize}
        pageSizeOptions={[pageSize]}
        onPageChange={(nextPage) => router.push(hrefFor(nextPage))}
        labels={paginationLabels}
      />
    </div>
  );
}

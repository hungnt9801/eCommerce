"use client";

import Link from "next/link";
import { useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Dialog } from "@ecommerce/ui/primitives/Dialog";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

import { dateTime } from "@/lib/format";
import {
  chongBamLap,
  dinhDangDiemCoDau,
  dinhDangSoDiem,
  huongBienDong,
  khoaLoiGhi,
  khoaTrangThaiYeuCau,
  kiemLyDoTuChoi,
  rutGonMa,
  toneTrangThaiYeuCau,
  type LoyaltyAdjustmentRequestDto,
} from "@/lib/loyalty";
import { guiDuyet, guiTuChoiCoKiem, type FetchFn, type KetQuaGhiCoKiem } from "@/lib/loyalty-client";

type QuyetDinh = { loai: "duyet" | "tuChoi"; yeuCau: LoyaltyAdjustmentRequestDto };

/**
 * **DANH SÁCH YÊU CẦU ĐIỀU CHỈNH + DUYỆT/TỪ CHỐI** (SRS §10 "Tab yêu cầu chờ duyệt", `D-502` Q4).
 *
 * - `coTheDuyet` (có `Loyalty.Adjust.Approve`) ⇒ hiện nút Duyệt/Từ chối trên dòng `PendingApproval`. Chỉ là UX — server
 *   vẫn kiểm quyền (`403`) và luật "người duyệt khác người tạo" (**FE không tự kiểm**).
 * - Mỗi quyết định qua hộp thoại xác nhận; gửi qua single-flight + nút `disabled` (F7). Hộp không đóng khi lỗi.
 * - **Từ chối**: `reason` bắt buộc — rỗng/khoảng trắng ⇒ nút gửi vô hiệu, **0 request**; `reason` chỉ đi vào body
 *   (`RejectAdjustmentDto`), không hiển thị lại từ API.
 * - Lỗi `0016/0017/403` hiện thông điệp qua `khoaLoiGhi`; thành công ⇒ `router.refresh()`.
 */
export function LoyaltyPendingTable({
  business,
  rows,
  page,
  total,
  pageSize,
  status,
  coTheDuyet,
  fetchFn,
}: {
  business: string;
  rows: LoyaltyAdjustmentRequestDto[];
  page: number;
  total: number;
  pageSize: number;
  status: string;
  coTheDuyet: boolean;
  /** Chỉ để test. */
  fetchFn?: FetchFn;
}) {
  const router = useRouter();
  const t = useTranslations("common.loyalty");
  const tc = useTranslations("common.dataTable");
  const tp = useTranslations("common.inventoryBill.pagination");

  const [quyetDinh, setQuyetDinh] = useState<QuyetDinh | null>(null);
  const [lyDo, setLyDo] = useState("");
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [xong, setXong] = useState<string | null>(null);

  const lyDoHopLe = kiemLyDoTuChoi(lyDo);
  const khongGui = dangGui || (quyetDinh?.loai === "tuChoi" && lyDoHopLe === null);

  const thucHien = async (qd: QuyetDinh, ly: string | null) => {
    setDangGui(true);
    setLoi(null);
    try {
      const kq: KetQuaGhiCoKiem =
        qd.loai === "duyet"
          ? await guiDuyet(qd.yeuCau.id ?? "", fetchFn)
          : await guiTuChoiCoKiem(qd.yeuCau.id ?? "", ly ?? "", fetchFn);
      if (kq.kieu === "khongHopLe") return; // lý do rỗng — 0 request (nút gửi đã vô hiệu)
      if (kq.kieu === "ok") {
        setXong(qd.loai === "duyet" ? t("pending.approveDone") : t("pending.rejectDone"));
        setQuyetDinh(null);
        setLyDo("");
        router.refresh();
        return;
      }
      const khoa = khoaLoiGhi(kq.maLoi, kq.status);
      setLoi(khoa ? t(`errors.${khoa}`) : kq.thongDiep || t("errors.generic"));
    } finally {
      setDangGui(false);
    }
  };
  const moiNhat = useRef(thucHien);
  moiNhat.current = thucHien;
  const [gui] = useState(() =>
    chongBamLap((qd: QuyetDinh, ly: string | null) => moiNhat.current(qd, ly)),
  );

  function xacNhan() {
    if (!quyetDinh) return;
    if (quyetDinh.loai === "tuChoi" && lyDoHopLe === null) return; // 0 request khi lý do rỗng
    void gui(quyetDinh, lyDoHopLe);
  }

  function mo(loai: QuyetDinh["loai"], yeuCau: LoyaltyAdjustmentRequestDto) {
    setLoi(null);
    setXong(null);
    setLyDo("");
    setQuyetDinh({ loai, yeuCau });
  }

  const labels: DataTableLabels = {
    caption: t("pending.caption"),
    loading: tc("loading"),
    empty: t("pending.empty"),
    emptyFiltered: t("pending.empty"),
    error: t("pending.error"),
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
    range: (from, to, all) => tp("range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) => tp("pageOf", { page: String(current), pageCount: String(pageCount) }),
    pageSize: tp("pageSize"),
    prev: tp("prev"),
    next: tp("next"),
  };

  function hrefTrang(nextPage: number): string {
    const q = new URLSearchParams({ tab: "pending", status, page: String(nextPage) });
    return `/${business}/loyalty?${q.toString()}`;
  }

  const columns: DataTableColumn<LoyaltyAdjustmentRequestDto>[] = [
    {
      key: "time",
      header: t("pending.columns.time"),
      width: 150,
      cell: (row) => <span className="tabular">{dateTime(row.createdAtUtc)}</span>,
    },
    {
      key: "customer",
      header: t("pending.columns.customer"),
      width: 120,
      cell: (row) =>
        row.customerId ? (
          <Link
            href={`/${business}/loyalty?tab=lookup&customerId=${encodeURIComponent(row.customerId)}`}
            className="font-mono text-[11px] underline"
          >
            {rutGonMa(row.customerId)}
          </Link>
        ) : (
          "—"
        ),
    },
    {
      key: "amount",
      header: t("pending.columns.amount"),
      width: 110,
      numeric: true,
      cell: (row) => {
        const huong = huongBienDong(row.amount);
        return (
          <span
            className="tabular font-medium"
            style={{
              color:
                huong === "tang" ? "var(--success-on-soft)" : huong === "giam" ? "var(--danger-on-soft)" : undefined,
            }}
          >
            {dinhDangDiemCoDau(row.amount)}
          </span>
        );
      },
    },
    { key: "reason", header: t("pending.columns.reason"), cell: (row) => row.reason || "—" },
    {
      key: "ticket",
      header: t("pending.columns.ticket"),
      width: 130,
      cell: (row) => <span className="font-mono text-[11px]">{row.ticketId || "—"}</span>,
    },
    {
      key: "status",
      header: t("pending.columns.status"),
      width: 130,
      cell: (row) => {
        const khoa = khoaTrangThaiYeuCau(row.status);
        return (
          <Badge tone={toneTrangThaiYeuCau(row.status)}>
            {khoa ? t(`pending.statuses.${khoa}`) : (row.status ?? "—")}
          </Badge>
        );
      },
    },
  ];

  if (coTheDuyet) {
    columns.push({
      key: "actions",
      header: t("pending.columns.actions"),
      width: 190,
      hideable: false,
      cell: (row) =>
        row.status === "PendingApproval" ? (
          <span className="flex gap-1.5">
            <Button type="button" size="sm" variant="primary" disabled={dangGui} onClick={() => mo("duyet", row)}>
              {t("pending.approve")}
            </Button>
            <Button type="button" size="sm" variant="danger" disabled={dangGui} onClick={() => mo("tuChoi", row)}>
              {t("pending.reject")}
            </Button>
          </span>
        ) : null,
    });
  }

  const dangDuyet = quyetDinh?.loai === "duyet";

  return (
    <section className="space-y-2" data-testid="loyalty-pending">
      <h2 className="text-[13px] font-semibold">
        {t("pending.title")}{" "}
        <span className="font-normal" style={{ color: "var(--text-muted-strong)" }}>
          · {t("pending.total", { total: dinhDangSoDiem(total) })}
        </span>
      </h2>

      {xong ? (
        <Alert tone="success" data-testid="loyalty-pending-done">
          {xong}
        </Alert>
      ) : null}

      <DataTable<LoyaltyAdjustmentRequestDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id ?? ""}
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

      <Dialog
        open={quyetDinh !== null}
        onOpenChange={(open) => {
          if (!open && !dangGui) setQuyetDinh(null);
        }}
        title={dangDuyet ? t("pending.approveTitle") : t("pending.rejectTitle")}
        description={
          dangDuyet
            ? t("pending.approveDescription", { amount: dinhDangDiemCoDau(quyetDinh?.yeuCau.amount) })
            : t("pending.rejectDescription")
        }
        labels={{ close: t("pending.cancel") }}
        size="sm"
        dismissible={!dangGui}
        footer={
          <>
            <Button type="button" variant="secondary" disabled={dangGui} onClick={() => setQuyetDinh(null)}>
              {t("pending.cancel")}
            </Button>
            <Button
              type="button"
              variant={dangDuyet ? "primary" : "danger"}
              disabled={khongGui}
              loading={dangGui}
              labels={{ loading: t("pending.working") }}
              onClick={xacNhan}
              data-testid="loyalty-decision-confirm"
            >
              {dangDuyet ? t("pending.approveConfirm") : t("pending.rejectConfirm")}
            </Button>
          </>
        }
      >
        <div className="space-y-2">
          {dangDuyet ? null : (
            <FormField label={t("pending.rejectReason")} required hint={t("pending.rejectReasonHint")} htmlFor="loy-reject-reason">
              <Textarea id="loy-reject-reason" rows={3} value={lyDo} onChange={(e) => setLyDo(e.target.value)} />
            </FormField>
          )}
          {loi ? (
            <Alert tone="danger" data-testid="loyalty-decision-error">
              {loi}
            </Alert>
          ) : null}
        </div>
      </Dialog>
    </section>
  );
}

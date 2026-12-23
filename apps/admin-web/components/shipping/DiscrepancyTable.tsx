"use client";

import { useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Dialog } from "@ecommerce/ui/primitives/Dialog";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";
import { DataTable, type DataTableColumn } from "@ecommerce/ui/patterns/DataTable";

import { guiXuLyLech, nhanVanDon, tienCod, type DiscrepancyDto, type LoiCod, type VanDonTraCuu } from "@/lib/cod";
import { dateTime } from "@/lib/format";
import { useNhanBang } from "./catalogShared";
import { KhoiLoiCod } from "./CodActions";
import { useNhipRefresh } from "./ShipmentActions";

const MO_TA = { color: "var(--text-muted)" };

/**
 * **Bảng lệch tiền COD** (`SHP-003` §10; dữ liệu `DiscrepancyDto` của `SHP-002`). Server đã sắp mới nhất trước.
 * Badge đỏ cho `AmountMismatch`. "Đã xử lý" (`.Discrepancies.Resolve`) chỉ đóng dòng lệch — không đổi tiền/yêu cầu.
 */
export function DiscrepancyTable({
  items,
  canResolve,
  vanDon,
  business,
}: {
  items: DiscrepancyDto[];
  canResolve: boolean;
  /** Vận đơn tra được (`D-643` (2)); thiếu ⇒ hiện 8 ký tự đầu. */
  vanDon: VanDonTraCuu;
  business: string;
}) {
  const t = useTranslations("common.cod");
  const tc = useTranslations("common");
  const dash = tc("notAvailable");
  const router = useRouter();
  const nhipRefresh = useNhipRefresh();
  const labels = useNhanBang(t("discrepancy.title"), t("discrepancy.empty"), t("discrepancy.empty"), t("discrepancy.loadError"));

  const [muc, setMuc] = useState<DiscrepancyDto | null>(null);
  const [ghiChu, setGhiChu] = useState("");
  const [daCham, setDaCham] = useState(false);
  const [dangGoi, setDangGoi] = useState(false);
  const [loi, setLoi] = useState<LoiCod | null>(null);
  const dangChay = useRef(false);

  function dong() {
    if (dangChay.current) return;
    setMuc(null);
    setGhiChu("");
    setDaCham(false);
    setLoi(null);
  }

  async function xuLy() {
    setDaCham(true);
    if (!muc?.id || !ghiChu.trim() || dangChay.current) return;
    dangChay.current = true;
    setDangGoi(true);
    setLoi(null);
    try {
      const kq = await guiXuLyLech(muc.id, ghiChu);
      if (kq.kieu === "loi") {
        setLoi(kq);
        return;
      }
      setMuc(null);
      setGhiChu("");
      setDaCham(false);
      router.refresh();
      nhipRefresh();
    } finally {
      dangChay.current = false;
      setDangGoi(false);
    }
  }

  const columns: DataTableColumn<DiscrepancyDto>[] = [
    {
      key: "detected",
      header: t("discrepancy.detectedAt"),
      width: 170,
      rowHeader: true,
      cell: (r) => (
        <div className="tabular">
          <div>{dateTime(r.detectedAtUtc)}</div>
          <div className="text-[11px]" style={MO_TA}>
            {t("discrepancy.lastSeen", { time: dateTime(r.lastSeenAtUtc) })}
          </div>
        </div>
      ),
    },
    {
      key: "kind",
      header: t("discrepancy.kind"),
      width: 210,
      cell: (r) => (
        <Badge tone={r.kind === 3 ? "danger" : "warning"} data-testid={`discrepancy-kind-${r.kind ?? 0}`}>
          {t(`discrepancy.kinds.${r.kind === 6 || r.kind === 7 || r.kind === 3 ? r.kind : "other"}`)}
        </Badge>
      ),
    },
    {
      key: "expected",
      header: t("discrepancy.expected"),
      width: 130,
      numeric: true,
      cell: (r) => tienCod(r.expectedAmount, r.currency, dash),
    },
    {
      key: "actual",
      header: t("discrepancy.actual"),
      width: 130,
      numeric: true,
      cell: (r) => tienCod(r.actualAmount, r.actualCurrency ?? r.currency, dash),
    },
    {
      key: "shipment",
      header: t("discrepancy.shipment"),
      width: 170,
      cell: (r) => {
        const { text, href } = nhanVanDon(r.shipmentId, vanDon, business, dash);
        const ma = <code title={r.shipmentId}>{text}</code>;
        return href ? (
          <Link href={href} data-testid="discrepancy-order-link">
            {ma}
          </Link>
        ) : (
          ma
        );
      },
    },
    {
      key: "resolution",
      header: t("discrepancy.resolution"),
      width: 220,
      cell: (r) =>
        r.resolvedAtUtc ? (
          <div className="text-[11px]">
            <div className="tabular">{t("discrepancy.resolvedAt", { time: dateTime(r.resolvedAtUtc) })}</div>
            <div>{r.resolutionNote}</div>
          </div>
        ) : canResolve ? (
          <Button type="button" variant="secondary" onClick={() => setMuc(r)} data-testid="discrepancy-resolve">
            {t("discrepancy.resolve")}
          </Button>
        ) : (
          t("discrepancy.open")
        ),
    },
  ];

  return (
    <>
      <DataTable<DiscrepancyDto>
        rows={items}
        columns={columns}
        rowKey={(r) => r.id ?? ""}
        labels={labels}
        loading={false}
        emptyVariant="empty"
        data-testid="discrepancy-table"
      />
      <Dialog
        open={muc !== null}
        onOpenChange={(mo) => !mo && dong()}
        dismissible={!dangGoi}
        title={t("discrepancy.resolveTitle")}
        description={t("discrepancy.resolveDescription")}
        labels={{ close: t("close") }}
        size="sm"
        data-testid="discrepancy-dialog"
        footer={
          <>
            <Button type="button" variant="secondary" disabled={dangGoi} onClick={dong}>
              {t("close")}
            </Button>
            <Button
              type="button"
              variant="primary"
              disabled={dangGoi}
              loading={dangGoi}
              labels={{ loading: t("sending") }}
              onClick={xuLy}
              data-testid="discrepancy-resolve-submit"
            >
              {t("discrepancy.resolve")}
            </Button>
          </>
        }
      >
        <div className="space-y-2">
          <FormField
            label={t("discrepancy.note")}
            htmlFor="discrepancy-note"
            error={daCham && !ghiChu.trim() ? t("discrepancy.noteRequired") : undefined}
          >
            <Textarea
              id="discrepancy-note"
              value={ghiChu}
              onChange={(e) => setGhiChu(e.target.value)}
              invalid={daCham && !ghiChu.trim()}
              maxLength={2048}
              disabled={dangGoi}
              data-testid="discrepancy-note"
            />
          </FormField>
          {loi ? <KhoiLoiCod t={t} loi={loi} /> : null}
        </div>
      </Dialog>
    </>
  );
}

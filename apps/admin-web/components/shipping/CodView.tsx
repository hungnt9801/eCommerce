"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { DataTable, type DataTableColumn } from "@ecommerce/ui/patterns/DataTable";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";

import { TONE_COD, TONE_SO_COD, tienCod, type CodAdjustmentDto, type CodDto, type QuyenCod } from "@/lib/cod";
import { dateTime, int } from "@/lib/format";
import { useNhanBang } from "./catalogShared";
import { CodActions } from "./CodActions";
import { MaTraCuu } from "./MaTraCuu";

const MO_TA = { color: "var(--text-muted)" };

export type LoiTai = { text: string; code: string | null; correlationId: string | null };

/**
 * **Khối "Tiền thu hộ"** của vận đơn (`SHP-003` §10): số tiền hiện hành + đã/chưa xác nhận với hãng, sổ COD, yêu cầu
 * đang mở, và **timeline chỉ đọc** mọi yêu cầu đổi (append-only ⇒ không có nút sửa/xoá trong bảng).
 */
export function CodView({
  shipmentId,
  cod,
  items,
  total,
  historyError,
  coMaHang,
  quyen,
  retryHref,
}: {
  shipmentId: string;
  cod: CodDto;
  items: CodAdjustmentDto[];
  total: number;
  historyError: LoiTai | null;
  coMaHang: boolean;
  quyen: QuyenCod;
  retryHref: string;
}) {
  const t = useTranslations("common.cod");
  const tc = useTranslations("common");
  const dash = tc("notAvailable");
  const labels = useNhanBang(t("history.title"), t("history.empty"), t("history.empty"), t("history.error"));
  const open = cod.openAdjustment?.id ? cod.openAdjustment : null;
  const nguoi = (id: string | null | undefined) => (id ? id.slice(0, 8) : dash);
  const doi = (a: CodAdjustmentDto) =>
    t("fromTo", { from: tienCod(a.oldCodAmount, a.currency, dash), to: tienCod(a.newCodAmount, a.currency, dash) });
  const huyHieu = (a: CodAdjustmentDto) => (
    <Badge tone={TONE_COD[a.status ?? 0] ?? "neutral"} data-testid={`cod-status-${a.status ?? 0}`}>
      {t(`status.${a.status ?? 0}`)}
    </Badge>
  );

  const columns: DataTableColumn<CodAdjustmentDto>[] = [
    {
      key: "attempt",
      header: t("history.time"),
      width: 150,
      rowHeader: true,
      cell: (a) => (
        <span className="tabular">
          #{int(a.attemptNo ?? 0)} · {dateTime(a.requestedAtUtc)}
        </span>
      ),
    },
    { key: "amount", header: t("history.amount"), width: 220, numeric: true, cell: doi },
    { key: "status", header: t("history.status"), width: 160, cell: huyHieu },
    {
      key: "reason",
      header: t("history.reason"),
      width: 260,
      cell: (a) => (
        <div>
          <div>{a.reason ?? dash}</div>
          {a.failureCode || a.failureReason ? (
            <div className="text-[11px]" style={MO_TA}>
              <code>{a.failureCode}</code> {a.failureReason}
            </div>
          ) : null}
        </div>
      ),
    },
    {
      key: "people",
      header: t("history.people"),
      width: 170,
      cell: (a) => (
        <div className="text-[11px]">
          <div>{t("history.requestedBy", { user: nguoi(a.requestedBy) })}</div>
          {a.approvedBy ? <div>{t("history.approvedBy", { user: nguoi(a.approvedBy) })}</div> : null}
          {a.closedBy ? <div>{t("history.closedBy", { user: nguoi(a.closedBy) })}</div> : null}
          {a.confirmedAtUtc ? <div className="tabular">{t("history.confirmedAt", { time: dateTime(a.confirmedAtUtc) })}</div> : null}
        </div>
      ),
    },
  ];

  const daXacNhan = Boolean(cod.codLastConfirmedAtUtc);
  const soCod = cod.collectionStatus;

  return (
    <Card className="space-y-3" data-testid="cod-panel">
      <h2 className="text-[13px] font-semibold">{t("title")}</h2>
      <DescriptionList columns={2}>
        <DescriptionItem term={t("fields.amount")} numeric>
          <span data-testid="cod-amount">{tienCod(cod.codAmount, cod.codCurrency, dash)}</span>
        </DescriptionItem>
        <DescriptionItem term={t("fields.confirmation")}>
          <Badge tone={daXacNhan ? "success" : "warning"} data-testid="cod-confirmation">
            {daXacNhan ? t("confirmed") : t("unconfirmed")}
          </Badge>
          {daXacNhan ? (
            <div className="tabular text-[11px]" data-testid="cod-confirmed-at">
              {t("confirmedAt", { time: dateTime(cod.codLastConfirmedAtUtc) })}
            </div>
          ) : null}
        </DescriptionItem>
        <DescriptionItem term={t("fields.collection")}>
          {soCod === undefined || soCod === null ? (
            <span data-testid="cod-collection-none">{t("collection.none")}</span>
          ) : (
            <Badge tone={TONE_SO_COD[soCod] ?? "neutral"} data-testid="cod-collection">
              {t(`collection.${soCod}`)}
            </Badge>
          )}
          {cod.collectedAtUtc ? <div className="tabular text-[11px]">{dateTime(cod.collectedAtUtc)}</div> : null}
          <div className="text-[11px]" style={MO_TA}>
            {t("collection.note")}
          </div>
        </DescriptionItem>
      </DescriptionList>

      {open ? (
        <div className="space-y-1 border-t pt-3" style={{ borderColor: "var(--border)" }} data-testid="cod-open">
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-[13px] font-semibold">{t("openRequest")}</span>
            {huyHieu(open)}
          </div>
          <div className="tabular">{doi(open)}</div>
          <div>{t("approve.reason", { reason: open.reason ?? dash })}</div>
          {open.requiresOtp && (open.otpAttemptCount ?? 0) > 0 ? (
            <div className="text-[11px]" style={MO_TA}>
              {t("otp.attempts", { n: int(open.otpAttemptCount ?? 0) })}
            </div>
          ) : null}
          {open.status === 6 ? (
            <div className="text-[11px]" style={MO_TA} data-testid="cod-unknown-note">
              {t("unknownNote")}
            </div>
          ) : null}
        </div>
      ) : null}

      <CodActions
        shipmentId={shipmentId}
        codAmount={cod.codAmount}
        currency={cod.codCurrency}
        open={open}
        coMaHang={coMaHang}
        quyen={quyen}
      />

      <div className="space-y-2 border-t pt-3" style={{ borderColor: "var(--border)" }} data-testid="cod-history">
        <h3 className="text-[13px] font-semibold">{t("history.title")}</h3>
        {historyError ? (
          <div className="space-y-2" data-testid="cod-history-error">
            <ErrorState title={t("history.error")} description={historyError.text} code={historyError.code ?? undefined} />
            <MaTraCuu
              label={historyError.correlationId ? t("errors.correlation", { id: historyError.correlationId }) : null}
              testId="cod-history-error-correlation"
            />
            <Button asChild variant="secondary">
              <Link href={retryHref}>{tc("retry")}</Link>
            </Button>
          </div>
        ) : items.length === 0 ? (
          <p className="text-[12px]" style={MO_TA} data-testid="cod-history-empty">
            {t("history.empty")}
          </p>
        ) : (
          <>
            <DataTable<CodAdjustmentDto>
              rows={[...items].sort((a, b) => (b.attemptNo ?? 0) - (a.attemptNo ?? 0))}
              columns={columns}
              rowKey={(a) => a.id ?? ""}
              labels={labels}
              loading={false}
              emptyVariant="empty"
              data-testid="cod-history-table"
            />
            {total > items.length ? (
              <p className="text-[11px]" style={MO_TA}>
                {t("history.truncated", { shown: int(items.length), total: int(total) })}
              </p>
            ) : null}
          </>
        )}
      </div>
    </Card>
  );
}

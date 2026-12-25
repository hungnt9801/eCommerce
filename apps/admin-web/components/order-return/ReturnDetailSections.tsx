import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import {
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableHeader,
  TableRow,
} from "@ecommerce/ui/primitives/Table";

import { dateTime, int } from "@/lib/format";
import {
  DISPOSITIONS,
  REFUND_ATTEMPT_STATUSES,
  REFUND_METHODS,
  enumLabel,
  isLegacyAmount,
  isMissingProviderRefundId,
  isPartiallyRefunded,
  returnMoney,
  returnTone,
  type OrderReturnDto,
} from "@/lib/order-return";

/** Dòng trả. Thuế `null` (phiếu cũ sai tiền) hiện gạch, không hiện 0. */
export function ReturnLines({ phieu }: { phieu: OrderReturnDto }) {
  const t = useTranslations("common.orderReturns");
  const dash = useTranslations("common")("notAvailable");
  const lines = phieu.lines ?? [];

  return (
    <Card as="section" className="space-y-2" data-testid="return-lines">
      <h2 className="font-semibold">{t("detail.lines")}</h2>
      {lines.length === 0 ? (
        <p>{t("detail.linesEmpty")}</p>
      ) : (
        <TableContainer>
          <Table aria-label={t("detail.lines")}>
            <TableHeader>
              <TableRow>
                <TableHead>{t("fields.sku")}</TableHead>
                <TableHead numeric>{t("fields.quantity")}</TableHead>
                <TableHead numeric>{t("fields.orderQuantity")}</TableHead>
                <TableHead numeric>{t("fields.receivedQuantity")}</TableHead>
                <TableHead>{t("fields.disposition")}</TableHead>
                <TableHead numeric>{t("fields.lineRefund")}</TableHead>
                <TableHead numeric>{t("fields.lineTax")}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {lines.map((line) => (
                <TableRow key={line.id}>
                  <TableCell>
                    <code>{line.sku ?? dash}</code>
                  </TableCell>
                  <TableCell numeric>{int(line.quantity)}</TableCell>
                  <TableCell numeric>{int(line.orderLineQuantity)}</TableCell>
                  <TableCell numeric>{int(line.receivedQuantity)}</TableCell>
                  <TableCell>{enumLabel(t, "disposition", DISPOSITIONS, line.disposition, dash)}</TableCell>
                  <TableCell numeric>{returnMoney(line.refundAmount, phieu.refundCurrency)}</TableCell>
                  <TableCell numeric>{returnMoney(line.taxAmount, phieu.refundCurrency)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Card>
  );
}

/** Tổng tiền lấy nguyên từ DTO, không tính lại từ đơn. */
export function ReturnMoneySummary({ phieu }: { phieu: OrderReturnDto }) {
  const t = useTranslations("common.orderReturns");
  const dash = useTranslations("common")("notAvailable");
  const legacy = isLegacyAmount(phieu);

  return (
    <Card as="section" className="space-y-2" data-testid="return-money">
      <h2 className="font-semibold">{t("detail.money")}</h2>
      <DescriptionList columns={1}>
        <DescriptionItem term={t("fields.proposed")} numeric>
          {returnMoney(phieu.refundProposedAmount, phieu.refundCurrency)}
        </DescriptionItem>
        <DescriptionItem term={t("fields.tax")} numeric>
          {legacy ? dash : returnMoney(phieu.taxRefundedAmount, phieu.refundCurrency)}
        </DescriptionItem>
        <DescriptionItem term={t("fields.refunded")} numeric>
          {returnMoney(phieu.refundedAmount, phieu.refundCurrency)}
        </DescriptionItem>
        <DescriptionItem term={t("fields.refundMethod")}>
          {enumLabel(t, "method", REFUND_METHODS, phieu.refundMethod, dash)}
        </DescriptionItem>
      </DescriptionList>
      {isPartiallyRefunded(phieu) ? (
        <p className="text-[12px]" data-testid="return-partial">
          {t("detail.partiallyRefunded")}
        </p>
      ) : null}
      {legacy ? (
        <Alert tone="warning" data-testid="return-legacy">
          {t("detail.legacyAmount")}
        </Alert>
      ) : null}
    </Card>
  );
}

/** Các lần hoàn tiền (`refunds[]`), theo thứ tự server trả. */
export function ReturnRefunds({ phieu }: { phieu: OrderReturnDto }) {
  const t = useTranslations("common.orderReturns");
  const dash = useTranslations("common")("notAvailable");
  const refunds = phieu.refunds ?? [];

  return (
    <Card as="section" className="space-y-2" data-testid="return-refunds">
      <h2 className="font-semibold">{t("detail.refunds")}</h2>
      {refunds.length === 0 ? (
        <p data-testid="return-refunds-empty">{t("detail.refundsEmpty")}</p>
      ) : (
        <TableContainer>
          <Table aria-label={t("detail.refunds")}>
            <TableHeader>
              <TableRow>
                <TableHead numeric>{t("fields.attempt")}</TableHead>
                <TableHead>{t("fields.time")}</TableHead>
                <TableHead>{t("fields.refundMethod")}</TableHead>
                <TableHead numeric>{t("fields.amount")}</TableHead>
                <TableHead>{t("fields.result")}</TableHead>
                <TableHead>{t("fields.providerRefundId")}</TableHead>
                <TableHead>{t("fields.evidence")}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {refunds.map((refund) => (
                <TableRow key={refund.id}>
                  <TableCell numeric>{int(refund.attemptNo)}</TableCell>
                  <TableCell>{dateTime(refund.occurredAtUtc)}</TableCell>
                  <TableCell>
                    {enumLabel(t, "method", REFUND_METHODS, refund.method, dash)}
                    {refund.providerCode ? ` · ${refund.providerCode}` : ""}
                  </TableCell>
                  <TableCell numeric>{returnMoney(refund.amount, refund.currency)}</TableCell>
                  <TableCell>
                    <Badge tone={returnTone(refund.status)} size="sm">
                      {enumLabel(t, "attemptStatus", REFUND_ATTEMPT_STATUSES, refund.status, dash)}
                    </Badge>
                    {refund.failureCode ? <code className="ml-1 text-[11px]">{refund.failureCode}</code> : null}
                  </TableCell>
                  <TableCell>
                    {isMissingProviderRefundId(refund) ? t("detail.noProviderRefundId") : refund.providerRefundId || dash}
                  </TableCell>
                  <TableCell>{refund.evidenceReference || dash}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Card>
  );
}

import Link from "next/link";
import { useTranslations } from "next-intl";
import {
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableHeader,
  TableRow,
} from "@ecommerce/ui/primitives/Table";

import { dateOnly } from "@/lib/format";
import {
  RETURN_AXES,
  returnMoney,
  returnOrderLabel,
  returnReasonText,
  type OrderReturnDto,
} from "@/lib/order-return";
import { ReturnBadge } from "./ReturnBadges";

/**
 * Bảng phiếu trả: ba cột trạng thái riêng, tiền theo từng phiếu, không có dòng tổng.
 * `compact` (khối ở chi tiết đơn) bỏ cột đơn gốc và kênh vì đã biết từ trang đơn.
 */
export function ReturnListTable({
  business,
  rows,
  compact = false,
}: {
  business: string;
  rows: OrderReturnDto[];
  compact?: boolean;
}) {
  const t = useTranslations("common.orderReturns");
  const dash = useTranslations("common")("notAvailable");
  const link = { color: "var(--link-text)" };

  return (
    <TableContainer>
      <Table aria-label={t("list.title")} data-testid="return-table">
        <TableHeader>
          <TableRow>
            <TableHead>{t("fields.returnNumber")}</TableHead>
            <TableHead>{t("fields.createdAt")}</TableHead>
            {compact ? null : (
              <>
                <TableHead>{t("fields.order")}</TableHead>
                <TableHead>{t("fields.channel")}</TableHead>
              </>
            )}
            {RETURN_AXES.map((axis) => (
              <TableHead key={axis}>{t(`axis.${axis}`)}</TableHead>
            ))}
            <TableHead numeric>{t("fields.proposed")}</TableHead>
            <TableHead numeric>{t("fields.refunded")}</TableHead>
            <TableHead>{t("fields.reason")}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {rows.map((row) => (
            <TableRow key={row.id}>
              <TableCell>
                <Link href={`/${business}/order/returns/${row.id}`} className="font-semibold" style={link}>
                  {row.returnNumber ?? dash}
                </Link>
              </TableCell>
              <TableCell>{dateOnly(row.creationTime)}</TableCell>
              {compact ? null : (
                <>
                  <TableCell>
                    {row.orderId ? (
                      <Link href={`/${business}/order/manage/${row.orderId}`} style={link}>
                        {returnOrderLabel(row)}
                      </Link>
                    ) : (
                      dash
                    )}
                  </TableCell>
                  <TableCell>{row.channelCode || dash}</TableCell>
                </>
              )}
              {RETURN_AXES.map((axis) => (
                <TableCell key={axis}>
                  <ReturnBadge axis={axis} value={row[axis]} />
                </TableCell>
              ))}
              <TableCell numeric>{returnMoney(row.refundProposedAmount, row.refundCurrency)}</TableCell>
              <TableCell numeric>{returnMoney(row.refundedAmount, row.refundCurrency)}</TableCell>
              <TableCell>{row.reasonCode ? returnReasonText(t, row.reasonCode) : dash}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}

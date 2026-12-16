import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";

import {
  dinhDangSoDiem,
  hienSapHetHan,
  khoaTrangThaiTaiKhoan,
  toneTrangThaiTaiKhoan,
  type LoyaltyBalanceDto,
} from "@/lib/loyalty";

/**
 * **Thẻ tài khoản điểm của một khách** (SRS §10 "Tra cứu tài khoản").
 *
 * 🚨 Chỉ hiện **điểm tích luỹ** (`balance` = `Customer.Points`), `status`, `expiringSoon`.
 * - **KHÔNG** hiện `debt`/công nợ tiền (`D-114` P13) — DTO cũng không có trường đó.
 * - **KHÔNG** gọi `balance` là "số dư khả dụng" (số dùng được = `preview.maxRedeemable`) — nhãn là "Điểm tích luỹ"
 *   kèm chú thích.
 * - `expiringSoon` chỉ hiện khi `> 0` **và** có `N` ngày (`hienSapHetHan`); nhãn "sắp hết hạn trong N ngày".
 * - `hasAccount = false` ⇒ trạng thái **rỗng bình thường** (không phải lỗi, không tông đỏ).
 */
export async function LoyaltyAccountCard({
  business,
  balance,
}: {
  business: string;
  balance: LoyaltyBalanceDto;
}) {
  const t = await getTranslations("common.loyalty.account");
  const tl = await getTranslations("common.loyalty.lookup");

  if (balance.hasAccount === false) {
    return await LoyaltyAccountEmpty();
  }

  const sap = hienSapHetHan(balance);
  const khoaTrangThai = khoaTrangThaiTaiKhoan(balance.status);

  return (
    <Card as="section" data-testid="loyalty-account">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="text-[13px] font-semibold">{t("title")}</h2>
          <div className="mt-2 flex items-baseline gap-2">
            <span
              className="tabular text-[28px] font-semibold leading-none"
              data-testid="loyalty-balance"
            >
              {dinhDangSoDiem(balance.balance)}
            </span>
            <span className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("balance")}
            </span>
          </div>
          <p className="mt-1 text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("balanceNote")}
          </p>
        </div>

        <div className="flex flex-col items-end gap-1">
          <div className="flex items-center gap-1.5 text-[12px]">
            <span style={{ color: "var(--text-muted-strong)" }}>{t("status")}</span>
            <Badge tone={toneTrangThaiTaiKhoan(balance.status)} data-testid="loyalty-status">
              {khoaTrangThai ? t(`statuses.${khoaTrangThai}`) : (balance.status ?? "—")}
            </Badge>
          </div>
          {sap ? (
            <Badge tone="warning" data-testid="loyalty-expiring">
              {t("expiringSoon", { points: dinhDangSoDiem(sap.diem), days: String(sap.ngay) })}
            </Badge>
          ) : null}
          {balance.customerId ? (
            <Button asChild variant="ghost" size="sm">
              <Link href={`/${business}/customer/${balance.customerId}`}>{tl("customerLink")}</Link>
            </Button>
          ) : null}
        </div>
      </div>
    </Card>
  );
}

/** Khách chưa có tài khoản điểm (`hasAccount=false`, `200`) — rỗng bình thường, không phải lỗi. */
export async function LoyaltyAccountEmpty() {
  const t = await getTranslations("common.loyalty.account");

  return (
    <Card as="section" data-testid="loyalty-account-empty">
      <EmptyState title={t("emptyTitle")} description={t("emptyDescription")} size="sm" />
    </Card>
  );
}

/**
 * **Không tìm thấy khách** (`Loyalty:0004`, `D-503` Q4) — mã sai hoặc khách không thuộc cửa hàng hiện tại.
 * **Khác** rỗng (`LoyaltyAccountEmpty`) và **khác** lỗi tải: tông cảnh báo, **không** nút "Thử lại" (thử lại không đổi kết quả).
 */
export async function LoyaltyCustomerNotFound() {
  const t = await getTranslations("common.loyalty");

  return (
    <Alert tone="warning" data-testid="loyalty-customer-not-found">
      {t("errors.L0004")}
    </Alert>
  );
}

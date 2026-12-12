"use client";

import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";

import { khoaLoi } from "@/lib/loyalty";

/**
 * **Khối lỗi tải dữ liệu điểm thưởng** (F3/F6) — thông điệp + mã lỗi + nút "Thử lại" (`router.refresh()`).
 * Mã lỗi `eCommerce:Loyalty:00xx` có thông điệp riêng; `Customers:0018` coi như `0001` (`D-501`); mã lạ ⇒ thông
 * điệp chung + mã. **Không** dùng cho trạng thái rỗng (khách chưa có tài khoản điểm là bình thường, không phải lỗi).
 */
export function LoyaltyLoadError({
  title,
  maLoi,
}: {
  title: string;
  maLoi: string | null;
}) {
  const router = useRouter();
  const t = useTranslations("common.loyalty");
  const khoa = khoaLoi(maLoi);

  return (
    <ErrorState
      data-testid="loyalty-error"
      title={title}
      description={khoa ? t(`errors.${khoa}`) : t("errors.generic")}
      code={maLoi ?? undefined}
      onRetry={() => router.refresh()}
      retryLabel={t("retry")}
    />
  );
}

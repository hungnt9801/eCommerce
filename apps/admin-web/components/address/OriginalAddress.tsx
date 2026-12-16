"use client";

import { useTranslations } from "next-intl";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";

import { type AddressReviewDto, chuoiTuDo, tenVaMa } from "@/lib/address";

/** Cột trái: địa chỉ GỐC 3 cấp + chuỗi phố. Chỉ đọc. */
export function OriginalAddress({ review }: { review: AddressReviewDto }) {
  const t = useTranslations("common.addressReview.original");
  const tc = useTranslations("common");
  const s = review.inputSnapshot;
  const dash = tc("notAvailable");
  const trangThai = chuoiTuDo(review);

  return (
    <section data-testid="address-original" className="space-y-2">
      <h2 className="text-[13px] font-semibold">{t("title")}</h2>
      <DescriptionList>
        <DescriptionItem term={t("province")}>
          {tenVaMa(s?.legacyProvinceName, s?.legacyProvinceCode) ?? dash}
        </DescriptionItem>
        <DescriptionItem term={t("district")}>
          {tenVaMa(s?.legacyDistrictName, s?.legacyDistrictCode) ?? dash}
        </DescriptionItem>
        <DescriptionItem term={t("ward")}>{tenVaMa(s?.legacyWardName, s?.legacyWardCode) ?? dash}</DescriptionItem>
        {trangThai === "co" ? (
          <>
            <DescriptionItem term={t("streetLine")}>{review.streetLine || dash}</DescriptionItem>
            <DescriptionItem term={t("rawText")}>{review.rawText || dash}</DescriptionItem>
          </>
        ) : (
          <DescriptionItem term={t("freeText")}>
            {trangThai === "daXoa" ? t("freeTextDeleted") : t("freeTextNone")}
          </DescriptionItem>
        )}
      </DescriptionList>
    </section>
  );
}

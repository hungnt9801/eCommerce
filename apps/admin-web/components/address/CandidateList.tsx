"use client";

import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Radio, RadioGroup } from "@ecommerce/ui/primitives/Radio";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";

import { type AddressCandidateDto, LOAI_ANH_XA, coAnhXaMotPhan, khoaUngVien, laCapTinh, tenVaMa } from "@/lib/address";

const MUTED = { color: "var(--text-muted-strong)" };

/** Cột phải: ứng viên 2 cấp. Không chọn sẵn; rỗng ⇒ chỉ còn đường Từ chối (`D-106` Q12). */
export function CandidateList({
  candidates,
  selectedKey,
  onSelect,
  readOnly = false,
}: {
  candidates: AddressCandidateDto[];
  selectedKey: string | null;
  onSelect: (key: string) => void;
  readOnly?: boolean;
}) {
  const t = useTranslations("common.addressReview.candidates");
  const tc = useTranslations("common");
  const dash = tc("notAvailable");

  if (candidates.length === 0) {
    return <EmptyState size="sm" title={t("emptyTitle")} description={t("emptyHint")} />;
  }

  const nhanLoai = (kind: string | null | undefined): string => {
    if (!kind) return t("noMapping");
    return (LOAI_ANH_XA as readonly string[]).includes(kind) ? t(`kind.${kind}`) : kind;
  };

  return (
    <div className="space-y-2">
      {coAnhXaMotPhan(candidates) ? (
        <Alert tone="danger" title={t("partialTitle")}>
          {t("partialWarning")}
        </Alert>
      ) : null}

      <RadioGroup
        aria-label={t("title")}
        value={selectedKey ?? ""}
        onValueChange={onSelect}
        disabled={readOnly}
      >
        {candidates.map((u, index) => {
          const key = khoaUngVien(u);
          const id = `candidate-${index}`;
          return (
            <div key={key} className="ui-card flex items-start gap-2 p-2 text-[12px]" data-testid="address-candidate">
              <Radio value={key} id={id} aria-labelledby={`${id}-name`} />
              <div id={`${id}-name`} className="space-y-0.5">
                <div className="font-medium">
                  {laCapTinh(u)
                    ? (tenVaMa(u.provinceName, u.provinceCode) ?? dash)
                    : `${tenVaMa(u.wardName, u.wardCode) ?? dash}, ${tenVaMa(u.provinceName, u.provinceCode) ?? dash}`}
                </div>
                {laCapTinh(u) ? <div>{t("provinceLevel")}</div> : null}
                <div
                  style={{ color: u.mappingKind === "Partial" ? "var(--danger-on-soft)" : "var(--text-muted-strong)" }}
                >
                  {nhanLoai(u.mappingKind)}
                </div>
                {u.coverageNote ? (
                  <div>
                    <span style={MUTED}>{t("coverageNote")}: </span>
                    {u.coverageNote}
                  </div>
                ) : null}
                <div>
                  <span style={MUTED}>{t("legalBasis")}: </span>
                  {u.mappingKind ? u.legalBasis || dash : dash}
                </div>
              </div>
            </div>
          );
        })}
      </RadioGroup>
    </div>
  );
}

"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { money } from "@/lib/format";
import type { CashSessionDto } from "@/lib/pos";

/** Đầu trang POS: quầy + ca + đồng bộ + mở/kết ca + 2 link + 2 dải thông báo. Thuần, 0 state. */
export function PosHeader({
  business,
  warehouseName,
  session,
  outboxCount,
  onSync,
  onToggleCashBar,
  thongBao,
  loiHeThong,
}: {
  business: string;
  warehouseName: string;
  session: CashSessionDto | null;
  outboxCount: number;
  onSync: () => void | Promise<void>;
  onToggleCashBar: () => void;
  thongBao: string | null;
  loiHeThong: string | null;
}) {
  const t = useTranslations("common.pos");

  return (
    <>
      {/* ── ĐẦU TRANG: quầy + ca + đồng bộ ─────────────────────────────────────────────────────── */}
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-[20px] font-semibold">{t("title")}</h1>

        <span className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
          {t.rich("counter", {
            warehouse: warehouseName,
            b: (chunks) => <b>{chunks}</b>,
          })}
          {session ? (
            <>
              {" · "}
              {t.rich("session.line", {
                number: session.number ?? "",
                openingCash: money(session.openingCash),
                billCount: session.billCount ?? 0,
                b: (chunks) => <b>{chunks}</b>,
              })}
            </>
          ) : (
            <>
              {" · "}
              <Badge tone="warning" size="sm">
                {t("session.none")}
              </Badge>
            </>
          )}
        </span>

        <div className="ml-auto flex items-center gap-2">
          {outboxCount > 0 && (
            <Button type="button" variant="secondary" onClick={() => void onSync()} data-pos-dong-bo="1">
              {t("sync", { count: outboxCount })}
            </Button>
          )}

          <Button type="button" variant="secondary" onClick={onToggleCashBar}>
            {session ? t("session.close") : t("session.open")}
          </Button>

          <Button asChild variant="secondary">
            <Link href={`/${business}/pos/bill/list`}>{t("link.list")}</Link>
          </Button>
          <Button asChild variant="secondary">
            <Link href={`/${business}/pos/return`}>{t("link.return")}</Link>
          </Button>
        </div>
      </div>

      {thongBao && <Alert tone="info">{thongBao}</Alert>}

      {loiHeThong && <Alert tone="danger">{loiHeThong}</Alert>}
    </>
  );
}

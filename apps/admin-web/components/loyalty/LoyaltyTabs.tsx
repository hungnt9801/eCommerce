import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";

import {
  LOC_TRANG_THAI_YEU_CAU,
  LOYALTY_PAGE_SIZE,
  chuanHoaLocTrangThai,
  laGuid,
  trangThaiTabChoDuyet,
} from "@/lib/loyalty";
import { taiDieuChinh, taiDoiSoat, taiLichSu, taiSoDu } from "@/lib/loyalty-server";
import { LoyaltyAccountCard, LoyaltyCustomerNotFound } from "@/components/loyalty/LoyaltyAccountCard";
import { LoyaltyAdjustForm } from "@/components/loyalty/LoyaltyAdjustForm";
import { LoyaltyLedgerTable } from "@/components/loyalty/LoyaltyLedgerTable";
import { LoyaltyLoadError } from "@/components/loyalty/LoyaltyLoadError";
import { LoyaltyLookupForm } from "@/components/loyalty/LoyaltyLookupForm";
import { LoyaltyPendingTable } from "@/components/loyalty/LoyaltyPendingTable";
import { LoyaltyReconciliation } from "@/components/loyalty/LoyaltyReconciliation";

/**
 * **Nội dung từng tab của màn Điểm thưởng** (server component) — tách khỏi `page.tsx` để test được từng tab.
 * Quyền chỉ quyết **hiển thị** (UX); server vẫn kiểm từng route (F9).
 */

export async function TabTraCuu({
  business,
  customerId,
  page,
}: {
  business: string;
  customerId: string;
  page: number;
}) {
  const t = await getTranslations("common.loyalty");
  const hopLe = laGuid(customerId);

  const form = (
    <LoyaltyLookupForm
      action={`/${business}/loyalty`}
      tab="lookup"
      customerId={customerId}
      invalid={customerId !== "" && !hopLe}
      label={t("lookup.customerLabel")}
      submitLabel={t("lookup.submit")}
      resetHref={`/${business}/loyalty?tab=lookup`}
    />
  );

  // GUID sai định dạng ⇒ lỗi tại chỗ (trong form), **0** lời gọi API.
  if (!hopLe) {
    return (
      <div className="space-y-3">
        {form}
        {customerId === "" ? (
          <EmptyState title={t("lookup.intro")} size="sm" data-testid="loyalty-lookup-intro" />
        ) : null}
      </div>
    );
  }

  const [soDu, lichSu] = await Promise.all([taiSoDu(customerId), taiLichSu(customerId, page)]);

  return (
    <div className="space-y-3">
      {form}

      {soDu.kieu === "ok" ? (
        <LoyaltyAccountCard business={business} balance={soDu.duLieu} />
      ) : soDu.kieu === "khongTimThayKhach" ? (
        <LoyaltyCustomerNotFound />
      ) : (
        <LoyaltyLoadError title={t("account.loadError")} maLoi={soDu.maLoi} />
      )}

      {lichSu.kieu === "ok" ? (
        <LoyaltyLedgerTable
          business={business}
          customerId={customerId}
          rows={lichSu.duLieu.items}
          page={page}
          total={lichSu.duLieu.total}
          pageSize={LOYALTY_PAGE_SIZE}
        />
      ) : lichSu.kieu === "khongTimThayKhach" ? null : (
        <LoyaltyLoadError title={t("ledger.error")} maLoi={lichSu.maLoi} />
      )}
    </div>
  );
}

export async function TabDoiSoat({ business, customerId }: { business: string; customerId: string }) {
  const t = await getTranslations("common.loyalty");
  const coLoc = customerId !== "";
  const hopLe = !coLoc || laGuid(customerId);

  const form = (
    <LoyaltyLookupForm
      action={`/${business}/loyalty`}
      tab="reconciliation"
      customerId={customerId}
      invalid={!hopLe}
      label={t("reconciliation.filterLabel")}
      submitLabel={t("reconciliation.submit")}
      resetHref={`/${business}/loyalty?tab=reconciliation`}
      resetLabel={t("reconciliation.reset")}
    />
  );

  if (!hopLe) return <div className="space-y-3">{form}</div>;

  const ketQua = await taiDoiSoat(coLoc ? customerId : undefined);

  return (
    <div className="space-y-3">
      <p className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("reconciliation.intro")}
      </p>
      {form}
      {ketQua.kieu === "ok" ? (
        <LoyaltyReconciliation business={business} data={ketQua.duLieu} />
      ) : ketQua.kieu === "khongTimThayKhach" ? (
        <LoyaltyCustomerNotFound />
      ) : (
        <LoyaltyLoadError title={t("reconciliation.error")} maLoi={ketQua.maLoi} />
      )}
    </div>
  );
}

/** Tab **Điều chỉnh** — chỉ render khi trang đã xác nhận có `Loyalty.Adjust`. */
export function TabDieuChinh({ customerId }: { customerId: string }) {
  return <LoyaltyAdjustForm initialCustomerId={laGuid(customerId) ? customerId : ""} />;
}

/**
 * Tab **Chờ duyệt** — ma trận quyền 4 ca (`D-502` Q4): không quyền ⇒ ẩn tab (trang không render tab này);
 * `Adjust` ⇒ danh sách; `Adjust`+`Approve` ⇒ danh sách + nút Duyệt/Từ chối; chỉ `Approve` ⇒ thông báo thiếu quyền
 * đọc và **0** lời gọi `GET adjustments`.
 */
export async function TabChoDuyet({
  business,
  granted,
  status,
  page,
}: {
  business: string;
  granted: ReadonlySet<string>;
  status: string;
  page: number;
}) {
  const t = await getTranslations("common.loyalty");
  const quyen = trangThaiTabChoDuyet(granted);

  if (quyen === "an") return null;

  if (quyen === "thieuQuyenDoc") {
    return (
      <Alert tone="warning" data-testid="loyalty-pending-denied">
        {t("pending.missingReadPermission")}
      </Alert>
    );
  }

  const loc = chuanHoaLocTrangThai(status);
  const ketQua = await taiDieuChinh(loc, page);

  return (
    <div className="space-y-3">
      <Card as="section">
        <form className="flex flex-wrap items-end gap-2" action={`/${business}/loyalty`} method="get">
          <input type="hidden" name="tab" value="pending" />
          <label className="block">
            <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("pending.filterStatus")}
            </span>
            <select className="ui-input mt-0.5 w-[180px]" name="status" defaultValue={loc}>
              <option value="all">{t("pending.filterAll")}</option>
              {LOC_TRANG_THAI_YEU_CAU.map((khoa) => (
                <option key={khoa} value={khoa}>
                  {t(`pending.statuses.${khoa}`)}
                </option>
              ))}
            </select>
          </label>
          <Button type="submit" variant="primary">
            {t("pending.filterSubmit")}
          </Button>
          {loc !== "PendingApproval" ? (
            <Button asChild variant="ghost">
              <Link href={`/${business}/loyalty?tab=pending`}>{t("lookup.reset")}</Link>
            </Button>
          ) : null}
        </form>
      </Card>

      {ketQua.kieu === "ok" ? (
        <LoyaltyPendingTable
          business={business}
          rows={ketQua.duLieu.items}
          page={page}
          total={ketQua.duLieu.total}
          pageSize={LOYALTY_PAGE_SIZE}
          status={loc}
          coTheDuyet={quyen === "xemVaDuyet"}
        />
      ) : (
        <LoyaltyLoadError
          title={t("pending.error")}
          maLoi={ketQua.kieu === "loi" ? ketQua.maLoi : null}
        />
      )}
    </div>
  );
}

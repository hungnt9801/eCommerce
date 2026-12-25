import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";

import { RETURN_AXES, RETURN_AXIS_VALUES, type ReturnListFilter } from "@/lib/order-return";

/** Bộ lọc GET: ba trục trạng thái + khoảng ngày tạo; `orderId` (nếu vào từ một đơn) được giữ lại. */
export function ReturnFilterForm({ action, filter }: { action: string; filter: ReturnListFilter }) {
  const t = useTranslations("common.orderReturns");

  return (
    <Card as="section">
      {/* `key`: ô không điều khiển phải dựng lại khi URL đổi (ví dụ bấm "Xoá lọc"). */}
      <form
        key={JSON.stringify(filter)}
        className="flex flex-wrap items-end gap-2"
        action={action}
        method="get"
        data-testid="return-filter"
      >
        {filter.orderId ? <input type="hidden" name="orderId" value={filter.orderId} /> : null}

        {RETURN_AXES.map((axis) => (
          <FormField key={axis} label={t(`axis.${axis}`)} htmlFor={`return-filter-${axis}`}>
            <select id={`return-filter-${axis}`} className="ui-input w-[180px]" name={axis} defaultValue={filter[axis]}>
              <option value="">{t("filters.all")}</option>
              {RETURN_AXIS_VALUES[axis].map((value) => (
                <option key={value} value={value}>
                  {t(`${axis}.${value}`)}
                </option>
              ))}
            </select>
          </FormField>
        ))}

        {(["from", "to"] as const).map((name) => (
          <FormField key={name} label={t(`filters.${name}`)} htmlFor={`return-filter-${name}`}>
            <Input id={`return-filter-${name}`} type="date" name={name} defaultValue={filter[name]} className="w-[150px]" />
          </FormField>
        ))}

        <Button type="submit" variant="primary">
          {t("filters.submit")}
        </Button>
        <Button asChild variant="ghost">
          <Link href={action}>{t("filters.reset")}</Link>
        </Button>
      </form>
    </Card>
  );
}

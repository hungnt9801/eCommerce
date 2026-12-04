"use client";

import { useEffect } from "react";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";

/**
 * Toolbar của 2 route in (`UI-49` §3.7/§3.8, BR-16/BR-25) — wrapper `"use client"`
 * đặt trong `actions` của `PrintPreview`; `PrintPreview.css` ẩn `.ui-print-preview__toolbar`
 * khi in nên toolbar không lọt vào giấy.
 *
 * 🔒 Giữ hành vi cũ của `components/inventory/PrintButton.tsx:11-14`: tự bật hộp thoại in
 *    **một lần** sau 400 ms (chờ font/bảng layout), cleanup timer khi unmount.
 * 🔒 Nhãn qua `next-intl` (`common.print.print`), không hardcode chuỗi "In".
 * 🔒 `window.print()` chỉ nằm ở client component; nội dung in vẫn server-render (BR-17).
 */
export function PrintToolbar() {
  const t = useTranslations("common");

  useEffect(() => {
    const hen = setTimeout(() => window.print(), 400);
    return () => clearTimeout(hen);
  }, []);

  return (
    <Button type="button" variant="primary" onClick={() => window.print()}>
      {t("print.print")}
    </Button>
  );
}

export default PrintToolbar;

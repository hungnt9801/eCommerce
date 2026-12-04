"use client";

import { useTransition } from "react";
import { Button } from "@ecommerce/ui/primitives/Button";
import { type Density } from "@ecommerce/ui/lib/theme";
import { setDensityAction } from "@/lib/theme-actions";

const NHAN_MAT_DO: Record<Density, string> = {
  comfortable: "Comfortable",
  compact: "Compact",
};

/**
 * Công tắc mật độ + theme trên topbar.
 *
 * - **Mật độ** chạy thật: nút gọi Server Action ghi cookie `nh-density` rồi
 *   `revalidatePath` ⇒ `<html data-density>` đổi (token `--row-h`/`--control-h`).
 * - **Theme** hiển thị nhưng **disabled** — `DARK_THEME_ENABLED=false` tới WP-51
 *   (`D-344` P2-#1, BR-17). Không đặt thuộc tính theme tối ở bất kỳ đâu.
 */
export function ThemeDensityControls({ density }: { density: Density }) {
  const [pending, startTransition] = useTransition();

  function chonMatDo(next: Density) {
    if (next === density) return;
    startTransition(() => {
      void setDensityAction(next);
    });
  }

  return (
    <div className="flex items-center gap-4">
      <div role="group" aria-label="Mật độ hiển thị" className="flex items-center gap-1">
        <span className="text-[11px] opacity-70">Mật độ</span>
        {(Object.keys(NHAN_MAT_DO) as Density[]).map((m) => (
          <Button
            key={m}
            type="button"
            variant="ghost"
            aria-pressed={density === m}
            disabled={pending}
            onClick={() => chonMatDo(m)}
            className={`text-[11px] px-2 py-1 rounded border ${
              density === m
                ? "border-white/60 bg-white/15 font-semibold"
                : "border-white/30 hover:bg-white/10"
            }`}
          >
            {NHAN_MAT_DO[m]}
          </Button>
        ))}
      </div>

      <div
        role="group"
        aria-label="Giao diện sáng/tối"
        aria-disabled="true"
        title="Áp dụng từ WP-51"
        className="flex items-center gap-1"
      >
        <span className="text-[11px] opacity-70">Giao diện</span>
        <Button
          type="button"
          variant="ghost"
          aria-pressed={true}
          disabled
          className="text-[11px] px-2 py-1 rounded border border-white/60 bg-white/15 font-semibold opacity-50 cursor-not-allowed"
        >
          Sáng
        </Button>
        <Button
          type="button"
          variant="ghost"
          aria-pressed={false}
          disabled
          className="text-[11px] px-2 py-1 rounded border border-white/20 opacity-50 cursor-not-allowed"
        >
          Tối
        </Button>
      </div>
    </div>
  );
}

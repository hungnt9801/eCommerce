"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { useTranslations } from "next-intl";
import { Card } from "@ecommerce/ui/primitives/Card";
import { tinhTam, type CashSessionDto } from "@/lib/pos";
import { CartPanel } from "./terminal/CartPanel";
import { CashSessionBar } from "./terminal/CashSessionBar";
import { InvoiceTabs } from "./terminal/InvoiceTabs";
import { PaymentPanel } from "./terminal/PaymentPanel";
import { PosHeader } from "./terminal/PosHeader";
import { ProductSearchPanel } from "./terminal/ProductSearchPanel";
import { usePosTabs } from "./terminal/usePosTabs";

/**
 * 🧾 **MÀN POS BÁN LẺ** — root ghép 7 khối; hook `usePosTabs` giữ state IndexedDB.
 * Ba yêu cầu không được bỏ: F5 **KHÔNG** mất tab · phím tắt F1/F3/F4/F6/F8/F9/F10 đúng Nhanh ·
 * rớt mạng vẫn lưu **outbox** và đồng bộ lại (idempotent theo `clientBillId`).
 *
 * BR-11 (`D-388`): POS lấp đầy vùng nội dung của shell — wrapper cao
 * `calc(100dvh - 52px - 2*var(--space-5))`, cột giỏ `overflow:auto` + `min-height:0`.
 */
export function PosTerminal({
  business,
  warehouseId,
  warehouseName,
  sessionBanDau,
}: {
  business: string;
  warehouseId: string;
  warehouseName: string;
  sessionBanDau: CashSessionDto | null;
}) {
  const t = useTranslations("common.pos");
  const [session, setSession] = useState<CashSessionDto | null>(sessionBanDau);
  const [moKetCa, setMoKetCa] = useState(false);

  const oTim = useRef<HTMLInputElement | null>(null);
  const oKhach = useRef<HTMLInputElement | null>(null);
  const oChietKhau = useRef<HTMLInputElement | null>(null);
  const oTienMat = useRef<HTMLInputElement | null>(null);
  const onTabCreated = useCallback(() => oTim.current?.focus(), []);

  const {
    tabs, activeId, setActiveId, outbox, thongBao, loiHeThong,
    setThongBao, setLoiHeThong, dangTai, capNhat, themTab, dongTab, luu, dongBo,
  } = usePosTabs({ business, warehouseId, sessionId: session?.id ?? null, onTabCreated });

  const tab = tabs.find((t2) => t2.clientBillId === activeId) ?? null;
  const tong = tab ? tinhTam(tab) : null;

  // ── PHÍM TẮT (F1…F10 + Ctrl+Enter) ─────────────────────────────────────────────────────────────
  useEffect(() => {
    function xuLy(e: KeyboardEvent) {
      // Không chiếm phím khi đang soạn trong vùng contenteditable.
      if (e.target instanceof HTMLElement && e.target.isContentEditable) return;

      // 📌 Ngoại lệ duy nhất của Ctrl (`D-391`): Ctrl+Enter = lưu (F9), Ctrl+Shift+Enter = lưu + in (F10).
      if (e.key === "Enter" && e.ctrlKey && !e.altKey && !e.metaKey) {
        e.preventDefault();
        if (tab?.trangThai === "saving") return;
        void luu(e.shiftKey);
        return;
      }

      // Mọi tổ hợp Ctrl/Alt/Meta khác bị bỏ qua (BR-06).
      if (e.ctrlKey || e.altKey || e.metaKey) return;

      switch (e.key) {
        case "F1": e.preventDefault(); themTab(); break;
        case "F3": e.preventDefault(); oTim.current?.focus(); break;
        case "F4": e.preventDefault(); oKhach.current?.focus(); break;
        case "F6": e.preventDefault(); oChietKhau.current?.focus(); break;
        case "F8": e.preventDefault(); oTienMat.current?.focus(); break;
        case "F9":
        case "F10":
          e.preventDefault();
          // Single-flight: tab đang lưu ⇒ không phát POST thứ hai (BR-06).
          if (tab?.trangThai === "saving") return;
          void luu(e.key === "F10");
          break;
        default: break;
      }
    }

    window.addEventListener("keydown", xuLy);
    return () => window.removeEventListener("keydown", xuLy);
  }, [luu, themTab, tab]);

  return (
    <div
      className="flex flex-col gap-3 overflow-auto xl:overflow-hidden"
      style={{ height: "calc(100dvh - 52px - 2*var(--space-5))" }}
    >
      <PosHeader
        business={business}
        warehouseName={warehouseName}
        session={session}
        outboxCount={outbox.length}
        onSync={dongBo}
        onToggleCashBar={() => setMoKetCa((x) => !x)}
        thongBao={thongBao}
        loiHeThong={loiHeThong}
      />

      <CashSessionBar
        session={session}
        moKetCa={moKetCa}
        warehouseId={warehouseId}
        onSessionChange={setSession}
        onDismiss={() => setMoKetCa(false)}
        onNotice={setThongBao}
        onError={setLoiHeThong}
      />

      <InvoiceTabs tabs={tabs} activeId={activeId} onSelect={setActiveId} onClose={dongTab} onNew={themTab} />

      {dangTai ? (
        <Card padding="none" aria-busy="true" className="p-6! shadow-none! text-[13px]">
          {t("loading")}
        </Card>
      ) : !tab || !tong ? (
        <Card padding="none" className="p-6! shadow-none! text-[13px]">
          {t.rich("tabs.empty", { b: (chunks) => <b>{chunks}</b> })}
        </Card>
      ) : (
        <div className="grid min-h-0 flex-1 grid-cols-1 gap-3 overflow-auto xl:grid-cols-[minmax(0,1fr)_340px] xl:overflow-hidden">
          {/* ── CỘT TRÁI: tìm sản phẩm + dòng hàng (main trước rail để xuống dòng đúng thứ tự) ─── */}
          <div className="flex min-h-0 flex-col gap-3">
            <ProductSearchPanel tab={tab} capNhat={capNhat} inputRef={oTim} />
            <div className="min-h-0 flex-1 overflow-auto">
              <CartPanel tab={tab} capNhat={capNhat} />
            </div>
          </div>

          {/* ── CỘT PHẢI: khách hàng + tiền + thanh toán ────────────────────────────────────────── */}
          <div className="min-h-0 space-y-3 overflow-auto">
            <PaymentPanel
              tab={tab}
              tong={tong}
              capNhat={capNhat}
              refs={{ oKhach, oChietKhau, oTienMat }}
              onSave={luu}
            />
          </div>
        </div>
      )}
    </div>
  );
}

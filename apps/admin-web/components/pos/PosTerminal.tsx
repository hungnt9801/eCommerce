"use client";

import { useCallback, useEffect, useRef, useState } from "react";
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
  const [session, setSession] = useState<CashSessionDto | null>(sessionBanDau);
  const [moKetCa, setMoKetCa] = useState(false);

  const oTim = useRef<HTMLInputElement | null>(null);
  const oKhach = useRef<HTMLInputElement | null>(null);
  const oChietKhau = useRef<HTMLInputElement | null>(null);
  const oTienMat = useRef<HTMLInputElement | null>(null);
  const onTabCreated = useCallback(() => oTim.current?.focus(), []);

  const {
    tabs, activeId, setActiveId, outbox, thongBao, loiHeThong,
    setThongBao, setLoiHeThong, capNhat, themTab, dongTab, luu, dongBo,
  } = usePosTabs({ business, warehouseId, sessionId: session?.id ?? null, onTabCreated });

  const tab = tabs.find((t) => t.clientBillId === activeId) ?? null;
  const tong = tab ? tinhTam(tab) : null;

  // ── PHÍM TẮT (F1…F10) ─────────────────────────────────────────────────────────────────────────
  useEffect(() => {
    function xuLy(e: KeyboardEvent) {
      switch (e.key) {
        case "F1": e.preventDefault(); themTab(); break;
        case "F3": e.preventDefault(); oTim.current?.focus(); break;
        case "F4": e.preventDefault(); oKhach.current?.focus(); break;
        case "F6": e.preventDefault(); oChietKhau.current?.focus(); break;
        case "F8": e.preventDefault(); oTienMat.current?.focus(); break;
        case "F9": e.preventDefault(); void luu(false); break;
        case "F10": e.preventDefault(); void luu(true); break;
        default: break;
      }
    }

    window.addEventListener("keydown", xuLy);
    return () => window.removeEventListener("keydown", xuLy);
  }, [luu, themTab]);

  return (
    <div className="space-y-3">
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

      {!tab || !tong ? (
        <div className="nh-card p-6 text-[13px]">Chưa có tab hoá đơn — bấm <b>F1</b> để mở.</div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-[1fr_340px] gap-3">
          {/* ── CỘT TRÁI: tìm sản phẩm + dòng hàng ─────────────────────────────────────────────── */}
          <div className="space-y-3">
            <ProductSearchPanel tab={tab} capNhat={capNhat} inputRef={oTim} />
            <CartPanel tab={tab} capNhat={capNhat} />
          </div>

          {/* ── CỘT PHẢI: khách hàng + tiền + thanh toán ────────────────────────────────────────── */}
          <div className="space-y-3">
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

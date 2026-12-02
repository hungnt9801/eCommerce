"use client";

import Link from "next/link";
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
  return (
    <>
      {/* ── ĐẦU TRANG: quầy + ca + đồng bộ ─────────────────────────────────────────────────────── */}
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-[20px] font-semibold">Bán lẻ tại quầy</h1>

        <span className="text-[12px]" style={{ color: "var(--text-muted)" }}>
          Quầy: <b>{warehouseName}</b>
          {session ? (
            <>
              {" · "}Ca <b>{session.number}</b> · mở {money(session.openingCash)} đ · {session.billCount ?? 0} hoá đơn
            </>
          ) : (
            " · CHƯA MỞ CA"
          )}
        </span>

        <div className="ml-auto flex items-center gap-2">
          {outboxCount > 0 && (
            <button type="button" className="nh-btn" onClick={() => void onSync()} data-pos-dong-bo="1">
              Đồng bộ {outboxCount} hoá đơn chờ
            </button>
          )}

          <button type="button" className="nh-btn" onClick={onToggleCashBar}>
            {session ? "Kết ca" : "Mở ca"}
          </button>

          <Link className="nh-btn" href={`/${business}/pos/bill/list`}>
            DS hoá đơn
          </Link>
          <Link className="nh-btn" href={`/${business}/pos/return`}>
            Trả hàng
          </Link>
        </div>
      </div>

      {thongBao && (
        <div className="nh-card p-2 text-[12px]" style={{ background: "#eff6ff", color: "#1e40af" }}>
          {thongBao}
        </div>
      )}

      {loiHeThong && (
        <div className="nh-card p-2 text-[12px]" style={{ background: "#fef2f2", color: "var(--danger)" }}>
          {loiHeThong}
        </div>
      )}
    </>
  );
}

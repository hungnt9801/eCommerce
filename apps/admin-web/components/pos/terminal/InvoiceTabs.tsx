"use client";

import type { TabHoaDon } from "@/lib/pos";

/** Dải tab hoá đơn + nút `+ HĐ mới` — giữ `data-pos-tab`, `data-pos-tab-active`, `data-pos-tab-moi`. */
export function InvoiceTabs({
  tabs,
  activeId,
  onSelect,
  onClose,
  onNew,
}: {
  tabs: TabHoaDon[];
  activeId: string | null;
  onSelect: (clientBillId: string) => void;
  onClose: (clientBillId: string) => void;
  onNew: () => void;
}) {
  return (
    <div className="flex items-center gap-1 flex-wrap border-b" style={{ borderColor: "var(--border)" }}>
      {tabs.map((t, i) => {
        const dangChon = t.clientBillId === activeId;

        return (
          <div
            key={t.clientBillId}
            data-pos-tab={i}
            data-pos-tab-active={dangChon ? "1" : "0"}
            className="flex items-center gap-1 px-2 h-[34px] text-[12px] cursor-pointer"
            style={{
              background: dangChon ? "var(--bg-surface)" : "transparent",
              borderBottom: dangChon ? "2px solid var(--primary)" : "2px solid transparent",
              marginBottom: -1,
            }}
            onClick={() => onSelect(t.clientBillId)}
          >
            <span style={{ fontWeight: dangChon ? 600 : 400 }}>
              HĐ {i + 1}
              {t.trangThai === "offline" ? " ⏳" : ""}
              {t.trangThai === "error" ? " ⚠" : ""}
            </span>
            <button
              type="button"
              aria-label="Đóng tab"
              onClick={(e) => {
                e.stopPropagation();
                onClose(t.clientBillId);
              }}
              style={{ color: "var(--text-muted)" }}
            >
              ×
            </button>
          </div>
        );
      })}

      <button type="button" className="px-2 h-[34px] text-[12px]" onClick={onNew} title="F1" data-pos-tab-moi="1">
        + HĐ mới (F1)
      </button>
    </div>
  );
}

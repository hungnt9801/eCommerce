"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState } from "react";
import { useTranslations } from "next-intl";
import { CaretDoubleLeft, CaretDoubleRight } from "@phosphor-icons/react";
import type { MenuGroupDef } from "@/lib/menu";
import { APP_NAME } from "@/lib/public-config";

export function Sidebar({ business, menu }: { business: string; menu: MenuGroupDef[] }) {
  const [collapsed, setCollapsed] = useState(false);
  const pathname = usePathname();
  const tShell = useTranslations("shell");
  const tMenu = useTranslations("menu");

  return (
    <aside
      className="flex flex-col border-r shrink-0 transition-[width] duration-150"
      style={{
        width: collapsed ? 64 : 256,
        background: "var(--sidebar-bg)",
        borderColor: "var(--border)",
      }}
    >
      <div className="h-[52px] flex items-center justify-between px-4 border-b" style={{ borderColor: "var(--border)" }}>
        {!collapsed && (
          <span className="font-semibold tracking-tight" style={{ color: "var(--sidebar-text)" }}>
            {APP_NAME}
          </span>
        )}
        <button
          type="button"
          onClick={() => setCollapsed((v) => !v)}
          className="p-1 rounded hover:bg-black/5"
          aria-label={collapsed ? tShell("expandMenu") : tShell("collapseMenu")}
        >
          {collapsed ? <CaretDoubleRight size={16} /> : <CaretDoubleLeft size={16} />}
        </button>
      </div>

      <nav className="flex-1 overflow-y-auto py-2">
        {menu.map((group) => (
          <div key={group.groupKey} className="mb-3">
            {!collapsed && (
              <div className="px-4 py-1 text-[11px] font-semibold uppercase tracking-wide" style={{ color: "var(--text-muted)" }}>
                {tMenu(`group.${group.groupKey}`)}
              </div>
            )}
            <ul>
              {group.items.map((item) => {
                const href = `/${business}/${item.href}`.replace(/\/+$/, "");
                const active = pathname === href || (item.href && pathname.startsWith(`${href}/`));
                const label = tMenu(`item.${item.labelKey}`);
                const note = item.noteKey ? tMenu(`note.${item.noteKey}`) : undefined;

                if (!item.enabled) {
                  return (
                    <li key={item.labelKey}>
                      <span
                        className="flex items-center justify-between mx-2 px-2 py-1.5 rounded text-[13px] cursor-not-allowed"
                        style={{ color: "var(--text-muted)" }}
                        title={note}
                      >
                        <span>{collapsed ? label.slice(0, 2) : label}</span>
                        {!collapsed && note && (
                          <span className="text-[10px] px-1.5 py-0.5 rounded bg-black/5">{note}</span>
                        )}
                      </span>
                    </li>
                  );
                }

                return (
                  <li key={item.labelKey}>
                    <Link
                      href={href}
                      className="flex items-center mx-2 px-2 py-1.5 rounded text-[13px]"
                      style={{
                        background: active ? "#e8f1ff" : "transparent",
                        color: active ? "var(--primary)" : "var(--sidebar-text)",
                        fontWeight: active ? 600 : 400,
                        borderLeft: active ? "3px solid var(--primary)" : "3px solid transparent",
                      }}
                      title={collapsed ? label : undefined}
                    >
                      {collapsed ? label.slice(0, 2) : label}
                    </Link>
                  </li>
                );
              })}
            </ul>
          </div>
        ))}
      </nav>

      {!collapsed && (
        <div className="px-4 py-3 text-[11px]" style={{ color: "var(--text-muted)" }}>
          {tShell("footer")}
        </div>
      )}
    </aside>
  );
}

"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { useState, useTransition } from "react";
import { AppShell } from "@ecommerce/ui/patterns/AppShell";
import { BusinessSwitcher } from "@ecommerce/ui/patterns/BusinessSwitcher";
import { Button } from "@ecommerce/ui/primitives/Button";
import { CommandPalette } from "@ecommerce/ui/patterns/CommandPalette";
import { Sidebar } from "@ecommerce/ui/patterns/Sidebar";
import { Topbar } from "@ecommerce/ui/patterns/Topbar";
import { UserMenu } from "@ecommerce/ui/patterns/UserMenu";
import { type Density } from "@ecommerce/ui/lib/theme";

import type { MenuGroupDef } from "@/lib/menu";
import { APP_NAME } from "@/lib/public-config";
import { signOutAction } from "@/lib/auth-actions";
import { setDensityAction } from "@/lib/theme-actions";
import { SHELL_ICONS } from "./icons";

/**
 * Nối khung shell mới (`@ecommerce/ui`) vào app — Batch D1 của `UI-47`
 * (`docs/ui/07-shell-thi-diem.md` §3.1–§3.6, §6; ranh giới `01` §15.1–§15.3).
 *
 * 🔒 Gói chỉ **trình bày**; app ở đây cấp dữ liệu (`MENU` đã lọc quyền), định
 *    tuyến (`next/link`, `usePathname`, `useRouter`) và slot server action
 *    (`signOutAction`, `setDensityAction`). Không gọi API, không đọc token.
 * 🔒 Giữ nguyên URL/tham số/`data-testid`/hành vi (D5/D6): href/active tính y
 *    như `Sidebar` cũ; dashboard (`href: ""`) chỉ active khi pathname trùng.
 * 🔒 Theme tối vẫn TẮT app-wide (`D-344`) — `UserMenu` nhận `theme="light"` +
 *    `themeEnabled={false}`; mật độ chạy thật qua cookie `nh-density`.
 */

const DASHBOARD_HREF = "";

function toInitials(name?: string): string {
  if (!name) return "?";
  const parts = name.trim().split(/\s+/).filter(Boolean);
  const first = parts[0]?.[0] ?? "";
  const last = parts.length > 1 ? (parts[parts.length - 1]?.[0] ?? "") : "";
  return `${first}${last}`.toUpperCase() || "?";
}

export function ShellChrome({
  business,
  businessName,
  userName,
  density,
  menu,
  children,
}: {
  business: string;
  businessName: string;
  userName?: string;
  density: Density;
  /** `MENU` đã lọc quyền + ẩn nhóm rỗng ở server (`app/[business]/layout.tsx`). */
  menu: MenuGroupDef[];
  children: React.ReactNode;
}) {
  const pathname = usePathname();
  const router = useRouter();
  const tShell = useTranslations("shell");
  const tMenu = useTranslations("menu");
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [, startTransition] = useTransition();

  const hrefOf = (itemHref: string) =>
    `/${business}/${itemHref}`.replace(/\/+$/, "");

  const isItemActive = (itemHref: string, href: string) =>
    pathname === href ||
    (itemHref !== DASHBOARD_HREF && pathname.startsWith(`${href}/`));

  // Chỉ POS terminal (`/{business}/pos/bill`) lấp đầy khung nhìn; route khác
  // (kể cả `/pos/bill/list`) giữ cuộn trang như cũ (UI-50, BR-11).
  const fillViewport = pathname === `/${business}/pos/bill`;

  const groups = menu.map((group) => ({
    id: group.groupKey,
    label: tMenu(`group.${group.groupKey}`),
    items: group.items.map((item) => {
      const href = hrefOf(item.href);
      return {
        id: item.labelKey,
        label: tMenu(`item.${item.labelKey}`),
        href,
        icon: SHELL_ICONS[item.labelKey],
        active: isItemActive(item.href, href),
        disabled: !item.enabled,
        note: item.noteKey ? tMenu(`note.${item.noteKey}`) : undefined,
      };
    }),
  }));

  // CommandPalette v1: chỉ "Điều hướng" = mục menu **enabled** (đã lọc quyền).
  // Không tìm dữ liệu/gọi API (`07` §3.4, §6.8).
  const navigationItems = menu
    .flatMap((group) => group.items)
    .filter((item) => item.enabled);
  const hrefById = new Map(
    navigationItems.map((item) => [item.labelKey, hrefOf(item.href)]),
  );
  const paletteGroups =
    navigationItems.length > 0
      ? [
          {
            id: "navigation",
            heading: tShell("commandPalette.group.navigation"),
            items: navigationItems.map((item) => ({
              id: item.labelKey,
              label: tMenu(`item.${item.labelKey}`),
              icon: SHELL_ICONS[item.labelKey],
            })),
          },
        ]
      : [];

  return (
    <>
      <AppShell
        fillViewport={fillViewport}
        asideLabel={tShell("sidebar.nav")}
        skipLink={{ label: tShell("skipToContent") }}
        topbar={
          <Topbar
            brand={APP_NAME}
            businessSwitcher={
              <BusinessSwitcher
                businesses={[{ id: business, name: businessName }]}
                currentId={business}
                onSwitch={() => {}}
                labels={{
                  label: tShell("businessLabel"),
                  aria: tShell("businessSwitcher.aria"),
                }}
              />
            }
            search={{
              label: tShell("search.placeholder"),
              onOpen: () => setPaletteOpen(true),
            }}
            userMenu={
              <UserMenu
                name={userName}
                avatarText={toInitials(userName)}
                density={density}
                onDensityChange={(next) => {
                  if (next === density) return;
                  startTransition(() => {
                    void setDensityAction(next);
                  });
                }}
                theme="light"
                themeEnabled={false}
                logoutSlot={
                  <form action={signOutAction}>
                    <Button
                      type="submit"
                      role="menuitem"
                      variant="ghost"
                      size="sm"
                      className="ui-dropdown__item"
                    >
                      {tShell("logout")}
                    </Button>
                  </form>
                }
                labels={{
                  aria: tShell("userMenu.aria"),
                  density: tShell("userMenu.density"),
                  theme: tShell("userMenu.theme"),
                  themeDisabled: tShell("userMenu.themeDisabled"),
                  language: tShell("userMenu.language"),
                  comfortable: tShell("density.comfortable"),
                  compact: tShell("density.compact"),
                  light: tShell("theme.light"),
                  dark: tShell("theme.dark"),
                }}
              />
            }
          />
        }
        sidebar={
          <Sidebar
            groups={groups}
            collapsedStorageKey={`nh:shell:collapsed:v1:${business}`}
            renderLink={(_item, props) => <Link {...props} />}
            labels={{
              expand: tShell("expandMenu"),
              collapse: tShell("collapseMenu"),
              nav: tShell("sidebar.nav"),
              empty: tShell("sidebar.empty"),
            }}
          />
        }
      >
        {children}
      </AppShell>

      <CommandPalette
        open={paletteOpen}
        onOpenChange={setPaletteOpen}
        groups={paletteGroups}
        onSelect={(id) => {
          const href = hrefById.get(id);
          if (href) router.push(href);
        }}
        labels={{
          title: tShell("commandPalette.title"),
          placeholder: tShell("search.placeholder"),
          empty: tShell("commandPalette.empty"),
          close: tShell("commandPalette.close"),
          hint: tShell("commandPalette.hint"),
        }}
      />
    </>
  );
}

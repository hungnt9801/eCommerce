"use client";

import type { ReactNode } from "react";

import type { Density, Theme } from "../../lib/theme";
import { Button } from "../../primitives/Button/Button";
import { DropdownMenu, type MenuItem } from "../../primitives/DropdownMenu/DropdownMenu";
import "./UserMenu.css";

/**
 * UserMenu (`UI-47`, `07` §3.5, BR-06). The content that needs a real control
 * lives in the menu: density (works), theme (disabled until `WP-51`, `D-344`),
 * an optional language slot (only when the app passes it, §1.5 Q1) and the
 * logout slot (the app renders the server-action `<form>`).
 *
 * Closed menu occupies **zero** pixels: trigger + Radix portal only mount the
 * content on open.
 */

export interface UserMenuLabels {
  /** Accessible name of the trigger button (e.g. “Menu người dùng”). */
  aria: string;
  /** Group heading for density. */
  density: string;
  /** Group heading for theme. */
  theme: string;
  /** Note shown when `themeEnabled` is false (e.g. “Áp dụng từ WP-51”). */
  themeDisabled: string;
  /** Label used above the language slot, when supplied. */
  language: string;
  comfortable: string;
  compact: string;
  light: string;
  dark: string;
}

export interface UserMenuProps {
  /** Display name shown next to the avatar. */
  name?: string;
  /** Initials inside the avatar; falls back to “?”. */
  avatarText?: string;
  density: Density;
  onDensityChange: (density: Density) => void;
  theme: Theme;
  /** When false the theme group is disabled with the `themeDisabled` note. */
  themeEnabled: boolean;
  onThemeChange?: (theme: Theme) => void;
  /**
   * Optional language control — **not** rendered unless the app passes it. An
   * interactive slot must expose a menu-compatible role (e.g. `menuitem`).
   */
  languageSlot?: ReactNode;
  /**
   * Required logout node — the app renders its `<form>` server action. Its
   * submit control must carry `role="menuitem"` so the menu's
   * `aria-required-children` contract holds (`07` §3.5, axe).
   */
  logoutSlot: ReactNode;
  labels: UserMenuLabels;
  className?: string;
}

function CaretIcon() {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 12 12"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M3 4.5L6 7.5L9 4.5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export function UserMenu({
  name,
  avatarText,
  density,
  onDensityChange,
  theme,
  themeEnabled,
  onThemeChange,
  languageSlot,
  logoutSlot,
  labels,
  className,
}: UserMenuProps) {
  const items: MenuItem[] = [];

  if (languageSlot) {
    items.push({ type: "label", label: labels.language });
    items.push({ type: "custom", key: "language", node: languageSlot });
  }

  items.push({
    type: "radio-group",
    label: labels.density,
    value: density,
    onValueChange: (value) => onDensityChange(value as Density),
    items: [
      { value: "comfortable", label: labels.comfortable },
      { value: "compact", label: labels.compact },
    ],
  });

  items.push({
    type: "radio-group",
    label: labels.theme,
    value: theme,
    disabled: !themeEnabled,
    onValueChange: (value) => {
      if (themeEnabled) onThemeChange?.(value as Theme);
    },
    items: [
      { value: "light", label: labels.light },
      { value: "dark", label: labels.dark },
    ],
  });

  if (!themeEnabled) {
    items.push({
      type: "custom",
      key: "theme-disabled",
      node: <p className="ui-user-menu__note">{labels.themeDisabled}</p>,
    });
  }

  items.push({ type: "separator" });
  items.push({ type: "custom", key: "logout", node: logoutSlot });

  return (
    <div className={className}>
      <DropdownMenu
        aria-label={labels.aria}
        items={items}
        trigger={
          <Button
            variant="ghost"
            size="sm"
            className="ui-user-menu__trigger ui-btn"
            /*
              WCAG 2.5.3: the visible text is the user's name, so the
              accessible name must contain it. `labels.aria` alone (“Menu
              người dùng”) does not.
            */
            aria-label={name ? `${labels.aria}: ${name}` : labels.aria}
          >
            {/*
              Initials are rendered as generated content (`data-initials`), not
              a text node: a text node would concatenate with the user name in
              the trigger's visible text ("NANguyễn Văn A") and break WCAG 2.5.3
              even when the accessible name contains the name.
            */}
            <span
              className="ui-user-menu__avatar"
              aria-hidden="true"
              data-initials={avatarText ?? "?"}
            />
            {name ? <span className="ui-user-menu__name">{name}</span> : null}
            <span className="ui-user-menu__caret" aria-hidden="true">
              <CaretIcon />
            </span>
          </Button>
        }
      />
    </div>
  );
}

"use client";

import type { ReactNode } from "react";

import { cn } from "../../lib/cn";
import { Button } from "../../primitives/Button/Button";
import { DropdownMenu, type MenuItem } from "../../primitives/DropdownMenu/DropdownMenu";
import "./BusinessSwitcher.css";

/**
 * BusinessSwitcher (`UI-47`, `07` §3.3, BR-04). The app supplies the business
 * list, the current id and the switch handler.
 *
 * - One business ⇒ a static label + name, **no** menu button (avoids a menu with
 *   a single row / saves the left-region pixels).
 * - Several businesses ⇒ a ghost `Button` opening a `DropdownMenu` radio group;
 *   the current row is `menuitemradio` + `aria-checked` (Radix-owned, never
 *   re-implemented) and selecting another calls `onSwitch(id)`.
 */

export interface BusinessSwitcherBusiness {
  id: string;
  name: string;
}

export interface BusinessSwitcherLabels {
  /** Static heading, e.g. “Doanh nghiệp”. */
  label: string;
  /** Accessible name of the menu (when several businesses). */
  aria: string;
  /** Optional accessible suffix for the current row. */
  current?: string;
}

export interface BusinessSwitcherProps {
  businesses: BusinessSwitcherBusiness[];
  currentId: string;
  onSwitch: (id: string) => void;
  labels: BusinessSwitcherLabels;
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

function BusinessName({ children }: { children: ReactNode }) {
  return <span className="ui-business-switcher__name">{children}</span>;
}

export function BusinessSwitcher({
  businesses,
  currentId,
  onSwitch,
  labels,
  className,
}: BusinessSwitcherProps) {
  const single = businesses.length === 1;

  if (single) {
    const only = businesses[0];
    return (
      <div
        className={cn("ui-business-switcher", "ui-business-switcher--static", className)}
      >
        <span className="ui-business-switcher__label">{labels.label}</span>
        <BusinessName>{only.name}</BusinessName>
      </div>
    );
  }

  const current = businesses.find((business) => business.id === currentId);

  const items: MenuItem[] = [
    {
      type: "radio-group",
      label: labels.label,
      value: currentId,
      onValueChange: (value) => {
        if (value !== currentId) onSwitch(value);
      },
      items: businesses.map((business) => ({
        value: business.id,
        label: business.name,
      })),
    },
  ];

  return (
    <div className={cn("ui-business-switcher", className)}>
      <DropdownMenu
        aria-label={labels.aria}
        items={items}
        trigger={
          <Button
            variant="ghost"
            size="sm"
            className="ui-business-switcher__trigger ui-btn"
          >
            <span className="ui-business-switcher__label">{labels.label}</span>
            <BusinessName>{current?.name ?? businesses[0]?.name}</BusinessName>
            <span className="ui-business-switcher__caret" aria-hidden="true">
              <CaretIcon />
            </span>
          </Button>
        }
      />
    </div>
  );
}

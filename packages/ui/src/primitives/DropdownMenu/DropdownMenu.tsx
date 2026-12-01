"use client";

import {
  Fragment,
  forwardRef,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { DropdownMenu as RadixDropdownMenu } from "radix-ui";

import { cn } from "../../lib/cn";
import { Separator } from "../Separator/Separator";
import "./DropdownMenu.css";

interface BaseMenuItem {
  label: ReactNode;
  icon?: ReactNode;
  onSelect?: (event: Event) => void;
  disabled?: boolean;
}

/** A regular action row. */
export interface DropdownMenuActionItem extends BaseMenuItem {
  type?: "item";
  /** Render the label in the destructive colour (`--action-danger`). */
  destructive?: boolean;
}

/** A toggle row backed by Radix `CheckboxItem`. */
export interface DropdownMenuCheckboxItem extends BaseMenuItem {
  type: "checkbox";
  checked?: boolean;
  onCheckedChange?: (checked: boolean) => void;
}

/** One option inside a `radio-group` row. */
export interface DropdownMenuRadioItemOption {
  value: string;
  label: ReactNode;
  icon?: ReactNode;
  disabled?: boolean;
}

/**
 * A single-choice group backed by Radix `RadioGroup`/`RadioItem`, rendered as
 * `role="menuitemradio"` with `aria-checked` — never `menuitemcheckbox`
 * (`01` §15.2). Additive to the flat model: existing rows are untouched.
 */
export interface DropdownMenuRadioGroupItem {
  type: "radio-group";
  /** Optional group heading rendered as a non-interactive label. */
  label?: ReactNode;
  /** `value` of the currently selected option. */
  value: string;
  onValueChange: (value: string) => void;
  items: DropdownMenuRadioItemOption[];
  disabled?: boolean;
}

/** A non-interactive group label (12px / 600, `--text-muted-strong`). */
export interface DropdownMenuLabelItem {
  type: "label";
  label: ReactNode;
}

/** A 1px hairline rendered with the shared `Separator` primitive. */
export interface DropdownMenuSeparatorItem {
  type: "separator";
}

/**
 * Arbitrary node rendered verbatim inside the menu surface — no role is added, so
 * it can host a server-action `<form>` (logout) or a language slot. Because the
 * menu keeps `role="menu"`, any **interactive** child must expose a role the menu
 * allows (e.g. `role="menuitem"` on the logout submit button), otherwise the
 * `aria-required-children` contract breaks (axe).
 */
export interface DropdownMenuCustomItem {
  type: "custom";
  /** Stable React key when the node is part of a list. */
  key?: string;
  node: ReactNode;
}

export type MenuItem =
  | DropdownMenuActionItem
  | DropdownMenuCheckboxItem
  | DropdownMenuRadioGroupItem
  | DropdownMenuLabelItem
  | DropdownMenuSeparatorItem
  | DropdownMenuCustomItem;

export interface DropdownMenuProps
  extends Omit<ComponentPropsWithoutRef<typeof RadixDropdownMenu.Content>, "children"> {
  /** Element that opens the menu (usually a `Button`). */
  trigger: ReactNode;
  /** Flat menu model — the primitive never fetches or owns data. */
  items: MenuItem[];
  /** Keep the menu open after an item is selected (default true). */
  closeOnSelect?: boolean;
}

function CheckIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M3.5 8.5L6.5 11.5L12.5 4.5"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function ItemIcon({ children }: { children: ReactNode }) {
  return (
    <span className="ui-dropdown__icon" aria-hidden="true">
      {children}
    </span>
  );
}

function renderMenuItem(item: MenuItem, key: number, closeOnSelect: boolean) {
  if (item.type === "custom") {
    return <Fragment key={item.key ?? key}>{item.node}</Fragment>;
  }

  if (item.type === "separator") {
    return <Separator key={key} decorative className="ui-dropdown__separator" />;
  }

  if (item.type === "label") {
    return (
      <RadixDropdownMenu.Label key={key} className="ui-dropdown__label">
        {item.label}
      </RadixDropdownMenu.Label>
    );
  }

  if (item.type === "checkbox") {
    return (
      <RadixDropdownMenu.CheckboxItem
        key={key}
        className="ui-dropdown__item ui-dropdown__item--checkbox"
        checked={item.checked}
        disabled={item.disabled}
        onCheckedChange={item.onCheckedChange}
        onSelect={(event) => {
          if (!closeOnSelect) event.preventDefault();
          item.onSelect?.(event);
        }}
      >
        <span className="ui-dropdown__icon" aria-hidden="true">
          <RadixDropdownMenu.ItemIndicator>
            <CheckIcon />
          </RadixDropdownMenu.ItemIndicator>
        </span>
        {item.icon ? <ItemIcon>{item.icon}</ItemIcon> : null}
        <span className="ui-dropdown__label-text">{item.label}</span>
      </RadixDropdownMenu.CheckboxItem>
    );
  }

  if (item.type === "radio-group") {
    return (
      <RadixDropdownMenu.Group key={key}>
        {item.label ? (
          <RadixDropdownMenu.Label className="ui-dropdown__label">
            {item.label}
          </RadixDropdownMenu.Label>
        ) : null}
        <RadixDropdownMenu.RadioGroup
          value={item.value}
          onValueChange={item.onValueChange}
        >
          {item.items.map((option) => (
            <RadixDropdownMenu.RadioItem
              key={option.value}
              value={option.value}
              disabled={item.disabled || option.disabled}
              className="ui-dropdown__item ui-dropdown__item--radio"
              onSelect={(event) => {
                if (!closeOnSelect) event.preventDefault();
              }}
            >
              <span className="ui-dropdown__icon" aria-hidden="true">
                <RadixDropdownMenu.ItemIndicator>
                  <CheckIcon />
                </RadixDropdownMenu.ItemIndicator>
              </span>
              {option.icon ? <ItemIcon>{option.icon}</ItemIcon> : null}
              <span className="ui-dropdown__label-text">{option.label}</span>
            </RadixDropdownMenu.RadioItem>
          ))}
        </RadixDropdownMenu.RadioGroup>
      </RadixDropdownMenu.Group>
    );
  }

  return (
    <RadixDropdownMenu.Item
      key={key}
      className={cn(
        "ui-dropdown__item",
        item.destructive && "ui-dropdown__item--danger"
      )}
      disabled={item.disabled}
      onSelect={(event) => {
        if (!closeOnSelect) event.preventDefault();
        item.onSelect?.(event);
      }}
    >
      {item.icon ? <ItemIcon>{item.icon}</ItemIcon> : null}
      <span className="ui-dropdown__label-text">{item.label}</span>
    </RadixDropdownMenu.Item>
  );
}

/**
 * DropdownMenu on Radix. Radix owns the menu roles, roving arrow focus with
 * wrap, `Home`/`End`, typeahead, `Enter`/`Space` activation, submenu arrows,
 * `Esc` + focus return and outside-click dismissal (§3.3.3/BR-08). Items are a
 * plain `items` model; `closeOnSelect={false}` keeps the menu open.
 */
export const DropdownMenu = forwardRef<HTMLDivElement, DropdownMenuProps>(
  function DropdownMenu(
    {
      trigger,
      items,
      closeOnSelect = true,
      className,
      side = "bottom",
      align = "start",
      sideOffset = 4,
      ...rest
    },
    ref
  ) {
    return (
      <RadixDropdownMenu.Root>
        <RadixDropdownMenu.Trigger asChild>{trigger}</RadixDropdownMenu.Trigger>
        <RadixDropdownMenu.Portal>
          <RadixDropdownMenu.Content
            ref={ref}
            side={side}
            align={align}
            sideOffset={sideOffset}
            className={cn("ui-dropdown", className)}
            {...rest}
          >
            {items.map((item, index) =>
              renderMenuItem(item, index, closeOnSelect)
            )}
          </RadixDropdownMenu.Content>
        </RadixDropdownMenu.Portal>
      </RadixDropdownMenu.Root>
    );
  }
);

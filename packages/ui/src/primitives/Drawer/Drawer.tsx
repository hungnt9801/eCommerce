"use client";

import {
  forwardRef,
  type ComponentPropsWithoutRef,
  type CSSProperties,
  type ReactNode,
} from "react";
import { Dialog as RadixDialog } from "radix-ui";

import { cn } from "../../lib/cn";
import { IconButton } from "../IconButton/IconButton";
import "./Drawer.css";

export type DrawerSide = "right" | "left";

export interface DrawerProps
  extends Omit<
    ComponentPropsWithoutRef<typeof RadixDialog.Content>,
    "children" | "title" | "style"
  > {
  /** Controlled open state (Radix). */
  open?: boolean;
  /** Uncontrolled initial open state (Radix). */
  defaultOpen?: boolean;
  /** Open state change callback (Radix). */
  onOpenChange?: (open: boolean) => void;
  /** Optional trigger element rendered with `asChild`. */
  trigger?: ReactNode;
  /** Sheet heading — **required** (wires `aria-labelledby`, BR-24). */
  title: ReactNode;
  /** Optional supporting text (wires `aria-describedby`). */
  description?: ReactNode;
  /** Reusable close-button label — **required** (BR-24/D-353). */
  labels: { close: string };
  /** Edge the sheet slides from (default `right`). */
  side?: DrawerSide;
  /** Sheet width in pixels (default 400). */
  width?: number;
  /** Allow `Esc` and overlay-click to close (default true). */
  dismissible?: boolean;
  /** Optional footer slot. */
  footer?: ReactNode;
  /** Body content (scrolls inside the sheet). */
  children?: ReactNode;
  /** Extra inline styles; the `width` prop always wins. */
  style?: CSSProperties;
}

function CloseIcon() {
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
        d="M4 4L12 12M12 4L4 12"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

/**
 * Drawer — a side sheet built on Radix Dialog (no `vaul`, §3.3.6/§6.3).
 * Radix owns the focus trap, body scroll lock, `Esc` and focus return (BR-09).
 * `title` and `labels.close` are required at the type level (BR-24). Dragging
 * to dismiss is intentionally not supported.
 */
export const Drawer = forwardRef<HTMLDivElement, DrawerProps>(function Drawer(
  {
    open,
    defaultOpen,
    onOpenChange,
    trigger,
    title,
    description,
    labels,
    side = "right",
    width = 400,
    dismissible = true,
    footer,
    children,
    className,
    style,
    onEscapeKeyDown,
    onPointerDownOutside,
    onInteractOutside,
    ...rest
  },
  ref
) {
  const handleEscape: typeof onEscapeKeyDown = dismissible
    ? onEscapeKeyDown
    : (event) => {
        onEscapeKeyDown?.(event);
        event.preventDefault();
      };

  const handlePointerOutside: typeof onPointerDownOutside = dismissible
    ? onPointerDownOutside
    : (event) => {
        onPointerDownOutside?.(event);
        event.preventDefault();
      };

  const handleInteractOutside: typeof onInteractOutside = dismissible
    ? onInteractOutside
    : (event) => {
        onInteractOutside?.(event);
        event.preventDefault();
      };

  return (
    <RadixDialog.Root
      open={open}
      defaultOpen={defaultOpen}
      onOpenChange={onOpenChange}
    >
      {trigger ? (
        <RadixDialog.Trigger asChild>{trigger}</RadixDialog.Trigger>
      ) : null}
      <RadixDialog.Portal>
        <RadixDialog.Overlay className="ui-drawer__overlay" />
        <RadixDialog.Content
          ref={ref}
          className={cn("ui-drawer", `ui-drawer--${side}`, className)}
          style={{ ...style, width }}
          onEscapeKeyDown={handleEscape}
          onPointerDownOutside={handlePointerOutside}
          onInteractOutside={handleInteractOutside}
          {...rest}
        >
          <div className="ui-drawer__header">
            <div className="ui-drawer__heading">
              <RadixDialog.Title className="ui-drawer__title">
                {title}
              </RadixDialog.Title>
              {description != null ? (
                <RadixDialog.Description className="ui-drawer__description">
                  {description}
                </RadixDialog.Description>
              ) : null}
            </div>
            <RadixDialog.Close asChild>
              <IconButton
                aria-label={labels.close}
                variant="ghost"
                size="sm"
                className="ui-drawer__close"
              >
                <CloseIcon />
              </IconButton>
            </RadixDialog.Close>
          </div>
          {children != null ? (
            <div className="ui-drawer__body">{children}</div>
          ) : null}
          {footer != null ? (
            <div className="ui-drawer__footer">{footer}</div>
          ) : null}
        </RadixDialog.Content>
      </RadixDialog.Portal>
    </RadixDialog.Root>
  );
});

"use client";

import {
  forwardRef,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { Dialog as RadixDialog } from "radix-ui";

import { cn } from "../../lib/cn";
import { IconButton } from "../IconButton/IconButton";
import "./Dialog.css";

export type DialogSize = "sm" | "md" | "lg";

export interface DialogProps
  extends Omit<
    ComponentPropsWithoutRef<typeof RadixDialog.Content>,
    "children" | "title"
  > {
  /** Controlled open state (Radix). */
  open?: boolean;
  /** Uncontrolled initial open state (Radix). */
  defaultOpen?: boolean;
  /** Open state change callback (Radix). */
  onOpenChange?: (open: boolean) => void;
  /** Optional trigger element rendered with `asChild`. */
  trigger?: ReactNode;
  /** Dialog heading — **required** (wires `aria-labelledby`, BR-24). */
  title: ReactNode;
  /** Optional supporting text (wires `aria-describedby`). */
  description?: ReactNode;
  /** Reusable close-button label — **required** (BR-24/D-353). */
  labels: { close: string };
  /** Content width: sm 400 / md 520 / lg 720 (default md). */
  size?: DialogSize;
  /** Allow `Esc` and overlay-click to close (default true). */
  dismissible?: boolean;
  /** Optional footer slot, rendered inside `DialogFooter`. */
  footer?: ReactNode;
  /** Body content. */
  children?: ReactNode;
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

export const DialogHeader = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<"div">
>(function DialogHeader({ className, ...rest }, ref) {
  return (
    <div ref={ref} className={cn("ui-dialog__header", className)} {...rest} />
  );
});

export type DialogTitleProps = ComponentPropsWithoutRef<typeof RadixDialog.Title>;

export const DialogTitle = forwardRef<HTMLHeadingElement, DialogTitleProps>(
  function DialogTitle({ className, ...rest }, ref) {
    return (
      <RadixDialog.Title
        ref={ref}
        className={cn("ui-dialog__title", className)}
        {...rest}
      />
    );
  }
);

export type DialogDescriptionProps = ComponentPropsWithoutRef<
  typeof RadixDialog.Description
>;

export const DialogDescription = forwardRef<
  HTMLParagraphElement,
  DialogDescriptionProps
>(function DialogDescription({ className, ...rest }, ref) {
  return (
    <RadixDialog.Description
      ref={ref}
      className={cn("ui-dialog__description", className)}
      {...rest}
    />
  );
});

export const DialogFooter = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<"div">
>(function DialogFooter({ className, ...rest }, ref) {
  return (
    <div ref={ref} className={cn("ui-dialog__footer", className)} {...rest} />
  );
});

/**
 * Dialog on Radix. Radix owns the focus trap, body scroll lock, focus return
 * and the `role="dialog"`/`aria-modal` wiring (BR-09). `title` and
 * `labels.close` are required at the type level (BR-24). When `dismissible` is
 * false `Esc` and overlay clicks are suppressed; the corner close button stays.
 */
export const Dialog = forwardRef<HTMLDivElement, DialogProps>(function Dialog(
  {
    open,
    defaultOpen,
    onOpenChange,
    trigger,
    title,
    description,
    labels,
    size = "md",
    dismissible = true,
    footer,
    children,
    className,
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
      {trigger ? <RadixDialog.Trigger asChild>{trigger}</RadixDialog.Trigger> : null}
      <RadixDialog.Portal>
        <RadixDialog.Overlay className="ui-dialog__overlay" />
        <RadixDialog.Content
          ref={ref}
          className={cn("ui-dialog", `ui-dialog--${size}`, className)}
          onEscapeKeyDown={handleEscape}
          onPointerDownOutside={handlePointerOutside}
          onInteractOutside={handleInteractOutside}
          {...rest}
        >
          <DialogHeader>
            <div className="ui-dialog__heading">
              <DialogTitle>{title}</DialogTitle>
              {description != null ? (
                <DialogDescription>{description}</DialogDescription>
              ) : null}
            </div>
            <RadixDialog.Close asChild>
              <IconButton
                aria-label={labels.close}
                variant="ghost"
                size="sm"
                className="ui-dialog__close"
              >
                <CloseIcon />
              </IconButton>
            </RadixDialog.Close>
          </DialogHeader>
          {children != null ? (
            <div className="ui-dialog__body">{children}</div>
          ) : null}
          {footer != null ? <DialogFooter>{footer}</DialogFooter> : null}
        </RadixDialog.Content>
      </RadixDialog.Portal>
    </RadixDialog.Root>
  );
});

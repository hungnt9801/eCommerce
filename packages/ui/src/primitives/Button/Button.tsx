"use client";

import {
  forwardRef,
  type ButtonHTMLAttributes,
  type ElementType,
  type ReactNode,
} from "react";
import * as Slot from "radix-ui/slot";
import { cva, type VariantProps } from "class-variance-authority";

import { cn } from "../../lib/cn";
import "./Button.css";

/**
 * Button variants — colors and sizes read semantic tokens only (BR-02/BR-03).
 *
 * `md` height follows `--control-h` (36 comfortable / 32 compact); `sm` (32)
 * and `xs` (30) are literal component sizes from the spec. Never hardcode 36.
 */
const buttonVariants = cva("ui-btn", {
  variants: {
    variant: {
      primary: "ui-btn--primary",
      secondary: "ui-btn--secondary",
      outline: "ui-btn--outline",
      ghost: "ui-btn--ghost",
      danger: "ui-btn--danger",
      link: "ui-btn--link",
    },
    size: {
      md: "ui-btn--md",
      sm: "ui-btn--sm",
      xs: "ui-btn--xs",
    },
  },
  defaultVariants: {
    variant: "secondary",
    size: "md",
  },
});

export interface ButtonProps
  extends ButtonHTMLAttributes<HTMLButtonElement>,
    VariantProps<typeof buttonVariants> {
  /** While true the button is disabled, `aria-busy`, and ignores activation. */
  loading?: boolean;
  /** Reusable label set; `loading` replaces `children` while loading. */
  labels?: { loading?: ReactNode };
  /** Leading icon slot (decorative, 16px box — BR-26 i). */
  iconStart?: ReactNode;
  /** Trailing icon slot (decorative, 16px box — BR-26 i). */
  iconEnd?: ReactNode;
  /** Render the single child instead of a native `<button>` (e.g. a link). */
  asChild?: boolean;
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(function Button(
  {
    className,
    variant,
    size,
    loading = false,
    labels,
    iconStart,
    iconEnd,
    asChild = false,
    disabled,
    onClick,
    children,
    type,
    ...rest
  },
  ref
) {
  const Comp = (asChild ? Slot.Slot : "button") as ElementType;
  const isDisabled = Boolean(disabled) || loading;

  const handleClick: ButtonHTMLAttributes<HTMLButtonElement>["onClick"] = (event) => {
    if (isDisabled) {
      event.preventDefault();
      return;
    }
    onClick?.(event);
  };

  const content =
    loading && !asChild ? (
      <>
        <span className="ui-btn__spinner" aria-hidden="true" />
        {labels?.loading ?? children}
      </>
    ) : (
      children
    );

  // `asChild` hands exactly one child to `Slot`; icon slots therefore only
  // apply to the native-button path (BR-26 i).
  const inner = asChild ? (
    content
  ) : (
    <>
      {iconStart ? (
        <span className="ui-btn__icon" aria-hidden="true">
          {iconStart}
        </span>
      ) : null}
      {content}
      {iconEnd ? (
        <span className="ui-btn__icon" aria-hidden="true">
          {iconEnd}
        </span>
      ) : null}
    </>
  );

  return (
    <Comp
      ref={ref}
      type={asChild ? undefined : type ?? "button"}
      className={cn(buttonVariants({ variant, size }), className)}
      disabled={asChild ? undefined : isDisabled}
      aria-disabled={asChild && isDisabled ? true : undefined}
      aria-busy={loading || undefined}
      onClick={handleClick}
      {...rest}
    >
      {inner}
    </Comp>
  );
});

export { buttonVariants };

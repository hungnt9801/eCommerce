"use client";

import { forwardRef, type ButtonHTMLAttributes } from "react";
import { cva, type VariantProps } from "class-variance-authority";

import { cn } from "../../lib/cn";
import "./IconButton.css";

/**
 * Square icon-only button. `aria-label` is required at the type level so an
 * unlabeled control cannot be rendered (BR-24). Variant defaults to `ghost`.
 */
const iconButtonVariants = cva("ui-icon-btn", {
  variants: {
    variant: {
      primary: "ui-icon-btn--primary",
      secondary: "ui-icon-btn--secondary",
      outline: "ui-icon-btn--outline",
      ghost: "ui-icon-btn--ghost",
      danger: "ui-icon-btn--danger",
    },
    size: {
      md: "ui-icon-btn--md",
      sm: "ui-icon-btn--sm",
      xs: "ui-icon-btn--xs",
    },
  },
  defaultVariants: {
    variant: "ghost",
    size: "md",
  },
});

export interface IconButtonProps
  extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, "aria-label">,
    VariantProps<typeof iconButtonVariants> {
  /** Required accessible name. */
  "aria-label": string;
}

export const IconButton = forwardRef<HTMLButtonElement, IconButtonProps>(
  function IconButton({ className, variant, size, type, ...rest }, ref) {
    return (
      <button
        ref={ref}
        type={type ?? "button"}
        className={cn(iconButtonVariants({ variant, size }), className)}
        {...rest}
      />
    );
  }
);

export { iconButtonVariants };

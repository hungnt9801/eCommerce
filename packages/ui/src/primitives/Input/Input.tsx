import { forwardRef, type InputHTMLAttributes } from "react";

import { cn } from "../../lib/cn";
import "./Input.css";

export interface InputProps
  extends Omit<InputHTMLAttributes<HTMLInputElement>, "size"> {
  /** Marks the field as invalid: `aria-invalid` + `--danger` border. */
  invalid?: boolean;
  /** Single control height = `--control-h` (36 comfortable / 32 compact). */
  size?: "md";
}

export const Input = forwardRef<HTMLInputElement, InputProps>(function Input(
  { className, invalid = false, size = "md", ...rest },
  ref
) {
  return (
    <input
      {...rest}
      ref={ref}
      data-size={size}
      className={cn("ui-input", invalid && "ui-input--invalid", className)}
      aria-invalid={invalid ? true : rest["aria-invalid"]}
    />
  );
});

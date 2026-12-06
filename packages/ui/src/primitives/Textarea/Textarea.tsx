import { forwardRef, type CSSProperties, type TextareaHTMLAttributes } from "react";

import { cn } from "../../lib/cn";
import "./Textarea.css";

export interface TextareaProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  /** Marks the field as invalid: `aria-invalid` + `--danger` border. */
  invalid?: boolean;
  /** Visible row count; drives the minimum height (default 3). */
  rows?: number;
}

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaProps>(
  function Textarea({ className, invalid = false, rows = 3, style, ...rest }, ref) {
    return (
      <textarea
        {...rest}
        ref={ref}
        rows={rows}
        style={{ ...style, "--ui-textarea-rows": rows } as CSSProperties}
        className={cn("ui-textarea", invalid && "ui-textarea--invalid", className)}
        aria-invalid={invalid ? true : rest["aria-invalid"]}
      />
    );
  }
);

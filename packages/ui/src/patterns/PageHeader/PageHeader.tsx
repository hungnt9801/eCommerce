import {
  forwardRef,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import {
  Breadcrumb,
  type BreadcrumbEntry,
} from "../../primitives/Breadcrumb/Breadcrumb";
import "./PageHeader.css";

/**
 * Page header pattern (`UI-45`, BR-13). Breadcrumb (optional) → one `<h1>` with
 * an optional description and the right-hand actions (a single primary action
 * plus secondary ones, supplied by the app).
 */

export interface PageHeaderLabels {
  /** Accessible name of the breadcrumb `<nav>` — **required**. */
  breadcrumb: string;
  /** Text of the optional back link. */
  back: string;
}

export interface PageHeaderProps
  extends Omit<HTMLAttributes<HTMLElement>, "title"> {
  title: ReactNode;
  description?: ReactNode;
  breadcrumb?: BreadcrumbEntry[];
  actions?: ReactNode;
  /** Renders a back link above the title. */
  backHref?: string;
  labels: PageHeaderLabels;
}

export const PageHeader = forwardRef<HTMLElement, PageHeaderProps>(
  function PageHeader(
    {
      title,
      description,
      breadcrumb,
      actions,
      backHref,
      labels,
      className,
      ...rest
    },
    ref
  ) {
    return (
      <header
        {...rest}
        ref={ref}
        className={cn("ui-page-header", className)}
      >
        {breadcrumb && breadcrumb.length > 0 ? (
          <Breadcrumb aria-label={labels.breadcrumb} items={breadcrumb} />
        ) : null}

        {backHref ? (
          <a className="ui-page-header__back" href={backHref}>
            {labels.back}
          </a>
        ) : null}

        <div className="ui-page-header__row">
          <div className="ui-page-header__main">
            <h1 className="ui-page-header__title">{title}</h1>
            {description != null ? (
              <p className="ui-page-header__description">{description}</p>
            ) : null}
          </div>
          {actions != null ? (
            <div className="ui-page-header__actions">{actions}</div>
          ) : null}
        </div>
      </header>
    );
  }
);

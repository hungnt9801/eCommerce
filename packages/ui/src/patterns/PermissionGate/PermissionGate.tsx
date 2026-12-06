import type { ReactNode } from "react";

/**
 * `Can` — presentational permission gate (`UI-47`, `07` §3.7, BR-09; F9).
 *
 * Pure and server-safe: no hook, no state, no data access. Rendering is only a
 * UX affordance — the server **still** enforces the permission on every route
 * and action. When `granted` is missing or does not contain `permission` the
 * gate fails closed (`fallback`, else `null`).
 */
export interface CanProps {
  /** Permission code, e.g. `"Promotions.Manage"`. */
  permission: string;
  /** Granted permissions from the app (a `Set` from `getGrantedPermissions` or an array). */
  granted: ReadonlySet<string> | string[];
  /** Rendered when the permission is absent; defaults to `null`. */
  fallback?: ReactNode;
  children?: ReactNode;
}

function isGranted(
  granted: CanProps["granted"],
  permission: string
): boolean {
  if (!granted) return false;
  return Array.isArray(granted)
    ? granted.includes(permission)
    : granted.has(permission);
}

export function Can({
  permission,
  granted,
  fallback = null,
  children,
}: CanProps) {
  return <>{isGranted(granted, permission) ? children : fallback}</>;
}

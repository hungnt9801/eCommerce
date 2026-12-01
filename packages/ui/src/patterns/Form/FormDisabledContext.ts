"use client";

import { createContext, useContext } from "react";

/** `true` while the surrounding `Form` is disabled; field wrappers forward it. */
export const FormDisabledContext = createContext(false);

/** Reads the disabled state of the nearest `Form` (defaults to `false`). */
export function useFormDisabled(): boolean {
  return useContext(FormDisabledContext);
}

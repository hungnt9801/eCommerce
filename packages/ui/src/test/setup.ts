import { cleanup } from "@testing-library/react";
import { toHaveNoViolations } from "jest-axe";
import { afterEach, beforeAll, expect } from "vitest";

// `jest-axe` không kèm type; matcher `toHaveNoViolations` được khai báo ở
// `matchers.d.ts` (augment `vitest`) để tsc hiểu `expect(...).toHaveNoViolations()`.
expect.extend(toHaveNoViolations);

/**
 * jsdom shims that Radix overlays (Popper / DismissableLayer / FocusScope) call
 * on mount. Added for the `U44-3` overlay primitives; harmless for the rest.
 * - `ResizeObserver` — used by `@radix-ui/react-popper`.
 * - pointer capture + `scrollIntoView` — used by Radix menu/select items.
 */
beforeAll(() => {
  if (typeof globalThis.ResizeObserver === "undefined") {
    globalThis.ResizeObserver = class {
      observe() {}
      unobserve() {}
      disconnect() {}
    } as unknown as typeof ResizeObserver;
  }
  if (!Element.prototype.hasPointerCapture) {
    Element.prototype.hasPointerCapture = () => false;
  }
  if (!Element.prototype.setPointerCapture) {
    Element.prototype.setPointerCapture = () => {};
  }
  if (!Element.prototype.releasePointerCapture) {
    Element.prototype.releasePointerCapture = () => {};
  }
  if (!Element.prototype.scrollIntoView) {
    Element.prototype.scrollIntoView = () => {};
  }
});

afterEach(() => {
  cleanup();
  document.documentElement.removeAttribute("data-theme");
});

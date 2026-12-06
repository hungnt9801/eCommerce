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
  // `sonner` (Toast) and reduced-motion readers call `matchMedia`; jsdom omits it.
  if (typeof window.matchMedia !== "function") {
    window.matchMedia = ((query: string) => ({
      matches: false,
      media: query,
      onchange: null,
      addEventListener: () => {},
      removeEventListener: () => {},
      addListener: () => {},
      removeListener: () => {},
      dispatchEvent: () => false,
    })) as unknown as typeof window.matchMedia;
  }
  // `sonner` schedules dismissal on `requestAnimationFrame`.
  if (typeof globalThis.requestAnimationFrame === "undefined") {
    globalThis.requestAnimationFrame = ((callback: FrameRequestCallback) =>
      setTimeout(() => callback(Date.now()), 0)) as unknown as typeof requestAnimationFrame;
    globalThis.cancelAnimationFrame = ((handle: number) =>
      clearTimeout(handle)) as unknown as typeof cancelAnimationFrame;
  }
});

afterEach(() => {
  cleanup();
  document.documentElement.removeAttribute("data-theme");
});

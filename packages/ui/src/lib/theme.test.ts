import { describe, expect, it } from "vitest";
import { DARK_THEME_ENABLED, resolveDensity, resolveTheme } from "./theme";

/**
 * `D-344` P2-#1 + `D-345` + BR-17: cờ tối TẮT mặc định ⇒ app luôn `light`
 * dù cookie `nh-theme=dark`. Mật độ là thật.
 */
describe("resolveTheme (cờ tối mặc định TẮT)", () => {
  it("hằng DARK_THEME_ENABLED = false", () => {
    expect(DARK_THEME_ENABLED).toBe(false);
  });

  it("cookie 'dark' vẫn resolve 'light' khi cờ tắt", () => {
    expect(resolveTheme("dark")).toBe("light");
  });

  it("cookie 'light' ⇒ 'light'", () => {
    expect(resolveTheme("light")).toBe("light");
  });

  it("không có cookie ⇒ 'light'", () => {
    expect(resolveTheme(undefined)).toBe("light");
    expect(resolveTheme(null)).toBe("light");
  });

  it("khi cờ tắt, 'dark' và giá trị lạ đều thành 'light'", () => {
    expect(resolveTheme("weird")).toBe("light");
    expect(resolveTheme("", false)).toBe("light");
  });

  it("ánh xạ đúng khi cờ bật (đường lùi WP-51)", () => {
    expect(resolveTheme("dark", true)).toBe("dark");
    expect(resolveTheme("light", true)).toBe("light");
    expect(resolveTheme(undefined, true)).toBe("light");
  });
});

describe("resolveDensity", () => {
  it("'compact' ⇒ 'compact'", () => {
    expect(resolveDensity("compact")).toBe("compact");
  });

  it("'comfortable' ⇒ 'comfortable'", () => {
    expect(resolveDensity("comfortable")).toBe("comfortable");
  });

  it("không có cookie / giá trị lạ ⇒ 'comfortable'", () => {
    expect(resolveDensity(undefined)).toBe("comfortable");
    expect(resolveDensity(null)).toBe("comfortable");
    expect(resolveDensity("weird")).toBe("comfortable");
  });
});

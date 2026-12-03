import { describe, expect, it } from "vitest";
import { DARK_THEME_ENABLED, resolveDensity, resolveTheme } from "./theme";

/**
 * `D-344` P2-#1 + `D-345` + BR-17: cờ tối BẬT từ WP-51 (U51-3) ⇒ cookie
 * `nh-theme=dark` cho `dark`; cookie khác/không có vẫn `light`. Mật độ là thật.
 */
describe("resolveTheme (cờ tối BẬT từ WP-51)", () => {
  it("hằng DARK_THEME_ENABLED = true", () => {
    expect(DARK_THEME_ENABLED).toBe(true);
  });

  it("cookie 'dark' ⇒ 'dark'", () => {
    expect(resolveTheme("dark")).toBe("dark");
  });

  it("cookie 'light' ⇒ 'light'", () => {
    expect(resolveTheme("light")).toBe("light");
  });

  it("không có cookie ⇒ 'light'", () => {
    expect(resolveTheme(undefined)).toBe("light");
    expect(resolveTheme(null)).toBe("light");
  });

  it("giá trị lạ ⇒ 'light'; tắt cờ thì 'dark' vẫn thành 'light'", () => {
    expect(resolveTheme("weird")).toBe("light");
    expect(resolveTheme("dark", false)).toBe("light");
  });

  it("ánh xạ đúng khi cờ bật", () => {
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

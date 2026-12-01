import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { UserMenu, type UserMenuLabels, type UserMenuProps } from "./UserMenu";

const labels: UserMenuLabels = {
  aria: "Menu người dùng",
  density: "Mật độ",
  theme: "Giao diện",
  themeDisabled: "Áp dụng từ WP-51",
  language: "Ngôn ngữ",
  comfortable: "Comfortable",
  compact: "Compact",
  light: "Sáng",
  dark: "Tối",
};

// WCAG 2.5.3: the trigger's visible text is the user's name, so the accessible
// name must contain it (label composed from `labels.aria` + `name`).
const triggerName = `${labels.aria}: Nguyễn Văn A`;

function renderMenu(overrides: Partial<UserMenuProps> = {}) {
  return render(
    <UserMenu
      name="Nguyễn Văn A"
      avatarText="NA"
      density="comfortable"
      onDensityChange={() => {}}
      theme="light"
      themeEnabled={false}
      logoutSlot={
        <form action={() => {}}>
          <button type="submit" role="menuitem">Đăng xuất</button>
        </form>
      }
      labels={labels}
      {...overrides}
    />
  );
}

describe("UserMenu", () => {
  it("trigger shows initials (fallback ?) and opens a menu (aria-expanded)", async () => {
    const user = userEvent.setup();
    const { unmount } = renderMenu({ avatarText: undefined });

    const trigger = screen.getByRole("button", { name: triggerName });
    expect(trigger.getAttribute("aria-haspopup")).toBe("menu");
    expect(trigger.getAttribute("aria-expanded")).toBe("false");
    // Initials are generated content (`data-initials`), not a text node — see
    // the avatar fix for WCAG 2.5.3; the fallback glyph is “?”.
    const avatar = trigger.querySelector(".ui-user-menu__avatar");
    expect(avatar?.getAttribute("data-initials")).toBe("?");
    expect(avatar?.getAttribute("aria-hidden")).toBe("true");
    expect(trigger.textContent).toContain("Nguyễn Văn A");
    // Label-in-name invariant: all visible text (the user name) must appear in
    // the accessible name, and the initials must not leak into visible text.
    const visible = (trigger.textContent ?? "").replace(/\s/g, "");
    const name = (trigger.getAttribute("aria-label") ?? "").replace(/\s/g, "");
    expect(visible).toBe("NguyễnVănA");
    expect(name).toContain(visible);

    await user.click(trigger);
    expect(trigger.getAttribute("aria-expanded")).toBe("true");
    expect(await screen.findByRole("menu")).toBeTruthy();

    unmount();
  });

  it("falls back to the plain label as accessible name when no name is given", () => {
    renderMenu({ name: undefined });

    const trigger = screen.getByRole("button", { name: labels.aria });
    expect(trigger.getAttribute("aria-label")).toBe(labels.aria);
  });

  it("closed menu occupies no menu pixels", () => {
    renderMenu();
    expect(screen.queryByRole("menu")).toBeNull();
    expect(screen.queryAllByRole("menuitemradio")).toHaveLength(0);
  });

  it("renders density (checked) and theme (disabled) groups plus logout; no language by default", async () => {
    const user = userEvent.setup();
    renderMenu();

    await user.click(screen.getByRole("button", { name: triggerName }));
    await screen.findByRole("menu");

    expect(screen.getByText(labels.density)).toBeTruthy();
    expect(screen.getByText(labels.theme)).toBeTruthy();

    expect(
      screen.getByRole("menuitemradio", { name: "Comfortable" }).getAttribute(
        "aria-checked"
      )
    ).toBe("true");
    expect(
      screen.getByRole("menuitemradio", { name: "Compact" }).getAttribute(
        "aria-checked"
      )
    ).toBe("false");

    // theme disabled while themeEnabled=false, with the note rendered.
    for (const name of ["Sáng", "Tối"]) {
      expect(
        screen.getByRole("menuitemradio", { name }).getAttribute("aria-disabled")
      ).toBe("true");
    }
    expect(screen.getByText(labels.themeDisabled)).toBeTruthy();

    // logout slot is present; language slot is not rendered by default.
    expect(screen.getByRole("menuitem", { name: "Đăng xuất" })).toBeTruthy();
    expect(screen.queryByText(labels.language)).toBeNull();
  });

  it("choosing a density calls onDensityChange and closes the menu", async () => {
    const user = userEvent.setup();
    const onDensityChange = vi.fn();
    renderMenu({ onDensityChange });

    await user.click(screen.getByRole("button", { name: triggerName }));
    await screen.findByRole("menu");

    await user.click(screen.getByRole("menuitemradio", { name: "Compact" }));

    await waitFor(() => expect(onDensityChange).toHaveBeenCalledWith("compact"));
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
  });

  it("theme clicks do nothing while disabled", async () => {
    const user = userEvent.setup();
    const onThemeChange = vi.fn();
    renderMenu({ themeEnabled: false, onThemeChange });

    await user.click(screen.getByRole("button", { name: triggerName }));
    await screen.findByRole("menu");

    await user.click(screen.getByRole("menuitemradio", { name: "Tối" }));
    expect(onThemeChange).not.toHaveBeenCalled();
    // Disabled items do not close the menu.
    expect(screen.getByRole("menu")).toBeTruthy();
  });

  it("when enabled, choosing a theme calls onThemeChange", async () => {
    const user = userEvent.setup();
    const onThemeChange = vi.fn();
    renderMenu({ themeEnabled: true, onThemeChange });

    await user.click(screen.getByRole("button", { name: triggerName }));
    await screen.findByRole("menu");

    await user.click(screen.getByRole("menuitemradio", { name: "Tối" }));

    await waitFor(() => expect(onThemeChange).toHaveBeenCalledWith("dark"));
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
  });

  it("renders the language slot (with its heading) only when supplied", async () => {
    const user = userEvent.setup();
    renderMenu({ languageSlot: <span>VI / EN</span> });

    await user.click(screen.getByRole("button", { name: triggerName }));
    await screen.findByRole("menu");

    expect(screen.getByText(labels.language)).toBeTruthy();
    expect(screen.getByText("VI / EN")).toBeTruthy();
  });

  it("has no axe violations in the light and dark themes (open menu)", async () => {
    for (const theme of ["light", "dark"] as const) {
      document.documentElement.setAttribute("data-theme", theme);
      const user = userEvent.setup();
      const view = render(
        <div data-theme={theme}>
          <UserMenu
            name="Nguyễn Văn A"
            avatarText="NA"
            density="comfortable"
            onDensityChange={() => {}}
            theme="light"
            themeEnabled={false}
            logoutSlot={
              <form action={() => {}}>
                <button type="submit" role="menuitem">Đăng xuất</button>
              </form>
            }
            labels={labels}
          />
        </div>
      );

      await user.click(screen.getByRole("button", { name: triggerName }));
      const menu = await screen.findByRole("menu");
      expect(await axe(menu)).toHaveNoViolations();
      view.unmount();
    }
  });
});

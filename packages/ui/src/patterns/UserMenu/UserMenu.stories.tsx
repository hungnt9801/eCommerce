import { useState, type CSSProperties, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { userEvent, within } from "storybook/test";

import type { Density, Theme } from "../../lib/theme";
import { UserMenu, type UserMenuLabels } from "./UserMenu";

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

const strip: CSSProperties = {
  display: "flex",
  alignItems: "center",
  justifyContent: "flex-end",
  padding: "var(--space-2) var(--space-4)",
  background: "var(--surface-topbar)",
  color: "var(--topbar-text)",
  fontFamily: "var(--font)",
};

function OnTopbar({
  theme,
  density,
  children,
}: {
  theme?: "light" | "dark";
  density?: "comfortable" | "compact";
  children: ReactNode;
}) {
  return (
    <div data-theme={theme} data-density={density} style={strip}>
      {children}
    </div>
  );
}

function Demo({
  themeEnabled = false,
  languageSlot,
}: {
  themeEnabled?: boolean;
  languageSlot?: ReactNode;
}) {
  const [density, setDensity] = useState<Density>("comfortable");
  const [theme, setTheme] = useState<Theme>("light");

  return (
    <UserMenu
      name="Nguyễn Văn A"
      avatarText="NA"
      density={density}
      onDensityChange={setDensity}
      theme={theme}
      themeEnabled={themeEnabled}
      onThemeChange={themeEnabled ? setTheme : undefined}
      languageSlot={languageSlot}
      logoutSlot={
        <form action={() => {}}>
          <button type="submit" role="menuitem" className="ui-dropdown__item">
            Đăng xuất
          </button>
        </form>
      }
      labels={labels}
    />
  );
}

async function openMenu(canvasElement: HTMLElement) {
  const canvas = within(canvasElement);
  await userEvent.click(canvas.getByRole("button", { name: labels.aria }));
}

const meta = {
  title: "Patterns/UserMenu",
  component: UserMenu,
  parameters: { layout: "fullscreen" },
  args: {
    name: "Nguyễn Văn A",
    avatarText: "NA",
    density: "comfortable",
    onDensityChange: () => {},
    theme: "light",
    themeEnabled: false,
    logoutSlot: (
      <form action={() => {}}>
        <button type="submit" role="menuitem" className="ui-dropdown__item">
          Đăng xuất
        </button>
      </form>
    ),
    labels,
  },
} satisfies Meta<typeof UserMenu>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Mở — theme disabled",
  play: async ({ canvasElement }) => {
    await openMenu(canvasElement);
  },
  render: () => (
    <OnTopbar>
      <Demo themeEnabled={false} />
    </OnTopbar>
  ),
};

export const ThemeEnabled: Story = {
  name: "Mở — theme bật",
  play: async ({ canvasElement }) => {
    await openMenu(canvasElement);
  },
  render: () => (
    <OnTopbar>
      <Demo themeEnabled />
    </OnTopbar>
  ),
};

export const WithLanguageSlot: Story = {
  name: "Mở — có languageSlot",
  play: async ({ canvasElement }) => {
    await openMenu(canvasElement);
  },
  render: () => (
    <OnTopbar>
      <Demo
        languageSlot={
          <div role="menuitem" className="ui-dropdown__item">Tiếng Việt / English</div>
        }
      />
    </OnTopbar>
  ),
};

export const Dark: Story = {
  name: "Tối",
  render: () => (
    <OnTopbar theme="dark">
      <Demo />
    </OnTopbar>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => (
    <OnTopbar density="compact">
      <Demo />
    </OnTopbar>
  ),
};

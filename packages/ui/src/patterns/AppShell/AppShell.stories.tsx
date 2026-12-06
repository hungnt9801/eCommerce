import type { CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { AppShell } from "./AppShell";

const meta = {
  title: "Patterns/AppShell",
  component: AppShell,
  parameters: { layout: "fullscreen" },
  args: {
    topbar: null,
    sidebar: null,
    children: null,
    skipLink: { label: "Bỏ qua tới nội dung" },
    asideLabel: "Điều hướng",
  },
} satisfies Meta<typeof AppShell>;

export default meta;

type Story = StoryObj<typeof meta>;

const topbarStyle: CSSProperties = {
  display: "flex",
  alignItems: "center",
  height: "52px",
  padding: "0 var(--space-4)",
  background: "var(--surface-topbar)",
  color: "var(--topbar-text)",
  fontFamily: "var(--font)",
};

const brandStyle: CSSProperties = {
  fontSize: "var(--font-size-base)",
  fontWeight: "var(--fw-semibold)",
};

const navStyle: CSSProperties = {
  display: "flex",
  flexDirection: "column",
  gap: "var(--space-1)",
  width: "256px",
  padding: "var(--space-2)",
  fontFamily: "var(--font)",
  fontSize: "var(--font-size-base)",
};

const linkStyle: CSSProperties = {
  padding: "var(--space-2) var(--space-3)",
  color: "var(--sidebar-text)",
  textDecoration: "none",
  borderRadius: "var(--radius-sm)",
};

const mainStyle: CSSProperties = {
  fontFamily: "var(--font)",
  color: "var(--text)",
};

const titleStyle: CSSProperties = {
  margin: "0 0 var(--space-2)",
  fontSize: "var(--font-size-lg)",
  fontWeight: "var(--fw-semibold)",
};

const textStyle: CSSProperties = {
  margin: 0,
  fontSize: "var(--font-size-base)",
};

function DemoShell({ fillViewport }: { fillViewport?: boolean }) {
  return (
    <AppShell
      fillViewport={fillViewport}
      skipLink={{ label: "Bỏ qua tới nội dung" }}
      asideLabel="Điều hướng"
      topbar={
        <header style={topbarStyle}>
          <span style={brandStyle}>ECOMMERCE</span>
        </header>
      }
      sidebar={
        <nav aria-label="Điều hướng chính" style={navStyle}>
          <a href="#main" style={linkStyle}>
            Tổng quan
          </a>
          <a href="#main" style={linkStyle}>
            Hàng hoá
          </a>
        </nav>
      }
    >
      <div style={mainStyle}>
        <h1 style={titleStyle}>Khung ứng dụng</h1>
        <p style={textStyle}>Vùng nội dung dưới topbar, cạnh sidebar.</p>
      </div>
    </AppShell>
  );
}

export const Default: Story = {
  name: "Sáng",
  render: () => <DemoShell />,
};

export const Dark: Story = {
  name: "Tối",
  render: () => (
    <div data-theme="dark">
      <DemoShell />
    </div>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => (
    <div data-density="compact">
      <DemoShell />
    </div>
  ),
};

/** Skip link in its focused state — the only moment it occupies pixels. */
export const SkipLinkFocused: Story = {
  name: "Skip-link đang focus",
  play: async ({ canvasElement }) => {
    const link =
      canvasElement.querySelector<HTMLAnchorElement>(".ui-app-shell__skip-link");
    link?.focus();
  },
  render: () => <DemoShell />,
};

/**
 * `fillViewport` clamps the shell to one viewport (`100dvh`) so the main
 * region scrolls instead of the page (UI-50, BR-11). No baseline image —
 * this variant only documents the opt-in state.
 */
export const FillViewport: Story = {
  name: "Lấp đầy khung nhìn",
  args: { fillViewport: true },
  render: (args) => <DemoShell fillViewport={args.fillViewport} />,
};

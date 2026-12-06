import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Can } from "./PermissionGate";

const meta = {
  title: "Patterns/PermissionGate",
  component: Can,
  parameters: { layout: "centered" },
  args: { permission: "Promotions.Manage", granted: [] },
} satisfies Meta<typeof Can>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  fontFamily: "var(--font)",
  fontSize: "var(--font-size-base)",
  color: "var(--text)",
  background: "var(--surface-app)",
};

const box: CSSProperties = {
  padding: "var(--space-3)",
  border: "1px solid var(--border)",
  borderRadius: "var(--radius-sm)",
};

const granted = new Set(["Promotions.Manage"]);

function AllowedChild() {
  return (
    <button type="button" style={box}>
      Tạo khuyến mãi
    </button>
  );
}

function DeniedFallback(): ReactNode {
  return (
    <p style={{ ...box, color: "var(--text-muted-strong)" }}>
      Cần quyền Promotions.Manage để tạo.
    </p>
  );
}

export const Allowed: Story = {
  name: "Allowed",
  render: () => (
    <div style={panel}>
      <Can permission="Promotions.Manage" granted={granted}>
        <AllowedChild />
      </Can>
    </div>
  ),
};

export const Denied: Story = {
  name: "Denied",
  render: () => (
    <div style={panel}>
      <Can permission="Promotions.Manage" granted={[]}>
        <AllowedChild />
      </Can>
    </div>
  ),
};

export const DeniedWithFallback: Story = {
  name: "DeniedWithFallback",
  render: () => (
    <div style={panel}>
      <Can
        permission="Promotions.Manage"
        granted={[]}
        fallback={<DeniedFallback />}
      >
        <AllowedChild />
      </Can>
    </div>
  ),
};

export const Dark: Story = {
  name: "Tối",
  render: () => (
    <div data-theme="dark" style={panel}>
      <Can
        permission="Promotions.Manage"
        granted={[]}
        fallback={<DeniedFallback />}
      >
        <AllowedChild />
      </Can>
    </div>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => (
    <div data-density="compact" style={panel}>
      <Can permission="Promotions.Manage" granted={granted}>
        <AllowedChild />
      </Can>
    </div>
  ),
};

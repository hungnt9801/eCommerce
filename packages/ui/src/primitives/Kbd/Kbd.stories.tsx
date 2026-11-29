import type { CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Kbd } from "./Kbd";

const meta = {
  title: "Primitives/Kbd",
  component: Kbd,
  parameters: { layout: "centered" },
  args: { keys: ["Ctrl", "K"] },
} satisfies Meta<typeof Kbd>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  display: "flex",
  flexWrap: "wrap",
  alignItems: "center",
  gap: "var(--space-3)",
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
  fontSize: "var(--font-size-base)",
};

const caption: CSSProperties = {
  width: "100%",
  fontSize: "var(--font-size-sm)",
  fontWeight: "var(--fw-semibold)",
  margin: "0 0 var(--space-1)",
};

function Sample() {
  return (
    <>
      <p style={caption}>Phím tắt POS</p>
      <span>
        Thanh toán <Kbd keys={["F9"]} />
      </span>
      <span>
        Tìm nhanh <Kbd keys={["Ctrl", "K"]} />
      </span>
      <span>
        Lưu <Kbd keys={["Ctrl", "S"]} />
      </span>
      <span>
        Tạo mới <Kbd>F2</Kbd>
      </span>
      <span>
        Đóng <Kbd keys={["Esc"]} />
      </span>
    </>
  );
}

export const Default: Story = {};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <section data-theme="light" style={{ marginBottom: "var(--space-4)" }}>
        <p style={caption}>Sáng — comfortable</p>
        <Sample />
      </section>
      <section data-theme="dark" style={{ marginBottom: "var(--space-4)" }}>
        <p style={caption}>Tối — comfortable</p>
        <Sample />
      </section>
      <section data-density="compact">
        <p style={caption}>Sáng — compact</p>
        <Sample />
      </section>
    </div>
  ),
};

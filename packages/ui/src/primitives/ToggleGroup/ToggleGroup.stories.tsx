import type { CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { ToggleGroup, ToggleGroupItem } from "./ToggleGroup";

const meta = {
  title: "Primitives/ToggleGroup",
  component: ToggleGroup,
  parameters: { layout: "centered" },
  args: { type: "single", "aria-label": "Nhóm chọn" },
} satisfies Meta<typeof ToggleGroup>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  display: "flex",
  flexDirection: "column",
  gap: "var(--space-4)",
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const caption: CSSProperties = {
  fontSize: "var(--font-size-sm)",
  fontWeight: "var(--fw-semibold)",
  margin: "0 0 var(--space-2)",
};

function Sample() {
  return (
    <>
      <div>
        <p style={caption}>Một lựa chọn</p>
        <ToggleGroup type="single" defaultValue="nhap" aria-label="Chế độ nhập kho">
          <ToggleGroupItem value="nhap">Nhập</ToggleGroupItem>
          <ToggleGroupItem value="xuat">Xuất</ToggleGroupItem>
          <ToggleGroupItem value="kiem">Kiểm</ToggleGroupItem>
        </ToggleGroup>
      </div>
      <div>
        <p style={caption}>Nhiều lựa chọn</p>
        <ToggleGroup
          type="multiple"
          defaultValue={["7", "30"]}
          aria-label="Khoảng thời gian"
        >
          <ToggleGroupItem value="7">7 ngày</ToggleGroupItem>
          <ToggleGroupItem value="30">30 ngày</ToggleGroupItem>
          <ToggleGroupItem value="90">90 ngày</ToggleGroupItem>
        </ToggleGroup>
      </div>
      <div>
        <p style={caption}>Cỡ nhỏ (32px)</p>
        <ToggleGroup
          type="single"
          defaultValue="grid"
          size="sm"
          aria-label="Kiểu hiển thị"
        >
          <ToggleGroupItem value="grid">Lưới</ToggleGroupItem>
          <ToggleGroupItem value="list">Danh sách</ToggleGroupItem>
        </ToggleGroup>
      </div>
    </>
  );
}

export const Default: Story = {
  render: () => (
    <div style={panel}>
      <Sample />
    </div>
  ),
};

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

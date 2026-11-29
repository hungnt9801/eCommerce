import type { CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { DescriptionItem, DescriptionList } from "./DescriptionList";

const meta = {
  title: "Primitives/DescriptionList",
  component: DescriptionList,
  parameters: { layout: "centered" },
} satisfies Meta<typeof DescriptionList>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  width: 720,
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const caption: CSSProperties = {
  fontSize: "var(--font-size-sm)",
  fontWeight: "var(--fw-semibold)",
  margin: "0 0 var(--space-3)",
};

function Sample() {
  return (
    <>
      <p style={caption}>Hai cột</p>
      <DescriptionList columns={2}>
        <DescriptionItem term="Mã đơn">DH-2026-0012</DescriptionItem>
        <DescriptionItem term="Khách hàng">Nguyễn Văn An</DescriptionItem>
        <DescriptionItem term="Số điện thoại">0901234567</DescriptionItem>
        <DescriptionItem term="Ngày tạo">30/11/2026</DescriptionItem>
      </DescriptionList>
      <p style={{ ...caption, marginTop: "var(--space-4)" }}>Ba cột — số liệu</p>
      <DescriptionList columns={3}>
        <DescriptionItem term="Tạm tính" numeric>
          1,250,000
        </DescriptionItem>
        <DescriptionItem term="Giảm giá" numeric>
          50,000
        </DescriptionItem>
        <DescriptionItem term="Thành tiền" numeric>
          1,200,000
        </DescriptionItem>
      </DescriptionList>
      <p style={{ ...caption, marginTop: "var(--space-4)" }}>Một cột</p>
      <DescriptionList>
        <DescriptionItem term="Ghi chú">Giao giờ hành chính</DescriptionItem>
        <DescriptionItem term="Chi nhánh">Kho Hà Nội</DescriptionItem>
      </DescriptionList>
    </>
  );
}

export const Default: Story = {
  args: { columns: 2 },
  render: (args) => (
    <div style={panel}>
      <DescriptionList {...args}>
        <DescriptionItem term="Mã đơn">DH-2026-0012</DescriptionItem>
        <DescriptionItem term="Khách hàng">Nguyễn Văn An</DescriptionItem>
      </DescriptionList>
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

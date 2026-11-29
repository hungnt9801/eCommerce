import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectLabel,
  SelectTrigger,
  SelectValue,
} from "./Select";

const meta = {
  title: "Primitives/Select",
  component: Select,
  parameters: { layout: "centered" },
  args: { defaultValue: "draft" },
  argTypes: {
    disabled: { control: "boolean" },
  },
} satisfies Meta<typeof Select>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const field: CSSProperties = { width: 260, marginBottom: "var(--space-3)" };

const caption: CSSProperties = {
  fontSize: "var(--font-size-xs)",
  color: "var(--text-muted)",
  marginBottom: "var(--space-1)",
};

function StateBlock({
  title,
  theme,
  density,
  children,
}: {
  title: string;
  theme?: "light" | "dark";
  density?: "comfortable" | "compact";
  children: ReactNode;
}) {
  return (
    <section
      data-theme={theme}
      data-density={density}
      style={{
        background: "var(--surface-app)",
        borderRadius: "var(--radius)",
        padding: "var(--space-4)",
        marginBottom: "var(--space-4)",
      }}
    >
      <div
        style={{
          fontSize: "var(--font-size-sm)",
          fontWeight: "var(--fw-semibold)",
          marginBottom: "var(--space-3)",
        }}
      >
        {title}
      </div>
      {children}
    </section>
  );
}

function Sample({ defaultValue = "draft" }: { defaultValue?: string }) {
  return (
    <>
      <div style={caption}>Chọn một giá trị</div>
      <div style={field}>
        <Select defaultValue={defaultValue}>
          <SelectTrigger aria-label="Trạng thái đơn">
            <SelectValue placeholder="Chọn trạng thái" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="draft">Nháp</SelectItem>
            <SelectItem value="confirmed">Đã xác nhận</SelectItem>
            <SelectItem value="cancelled">Đã huỷ</SelectItem>
          </SelectContent>
        </Select>
      </div>

      <div style={caption}>Có nhóm</div>
      <div style={field}>
        <Select>
          <SelectTrigger aria-label="Kênh bán">
            <SelectValue placeholder="Chọn kênh bán" />
          </SelectTrigger>
          <SelectContent>
            <SelectGroup>
              <SelectLabel>Trực tiếp</SelectLabel>
              <SelectItem value="shop">Cửa hàng</SelectItem>
              <SelectItem value="web">Website</SelectItem>
            </SelectGroup>
            <SelectGroup>
              <SelectLabel>Sàn</SelectLabel>
              <SelectItem value="shopee">Shopee</SelectItem>
              <SelectItem value="lazada">Lazada</SelectItem>
            </SelectGroup>
          </SelectContent>
        </Select>
      </div>

      <div style={caption}>Đang khoá</div>
      <div style={field}>
        <Select disabled defaultValue="draft">
          <SelectTrigger aria-label="Trạng thái đơn (khoá)">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="draft">Nháp</SelectItem>
          </SelectContent>
        </Select>
      </div>
    </>
  );
}

export const Default: Story = {
  render: (args) => (
    <div style={field}>
      <Select {...args}>
        <SelectTrigger aria-label="Trạng thái đơn">
          <SelectValue placeholder="Chọn trạng thái" />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value="draft">Nháp</SelectItem>
          <SelectItem value="confirmed">Đã xác nhận</SelectItem>
          <SelectItem value="cancelled">Đã huỷ</SelectItem>
        </SelectContent>
      </Select>
    </div>
  ),
};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <Sample />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <Sample />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Sample />
      </StateBlock>
    </div>
  ),
};

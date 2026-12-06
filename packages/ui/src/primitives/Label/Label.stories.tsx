import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Input } from "../Input/Input";
import { FormField, Label } from "./Label";

const meta = {
  title: "Primitives/FormField",
  component: FormField,
  parameters: { layout: "centered" },
  args: {
    label: "Tên sản phẩm",
    hint: "Tối đa 120 ký tự.",
    children: <Input defaultValue="Áo sơ mi nam" />,
  },
} satisfies Meta<typeof FormField>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const stack: CSSProperties = {
  display: "flex",
  flexDirection: "column",
  gap: "var(--space-4)",
  maxWidth: 420,
};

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

function Sample({ idPrefix }: { idPrefix: string }) {
  return (
    <div style={stack}>
      <div>
        <div style={caption}>Có gợi ý</div>
        <FormField label="Tên sản phẩm" hint="Tối đa 120 ký tự.">
          <Input defaultValue="Áo sơ mi nam" />
        </FormField>
      </div>
      <div>
        <div style={caption}>Bắt buộc + lỗi</div>
        <FormField label="Mã SKU" required error="Bắt buộc nhập mã SKU.">
          <Input />
        </FormField>
      </div>
      <div>
        <div style={caption}>Label liên kết</div>
        <Label htmlFor={`${idPrefix}-code`} required>
          Mã vạch
        </Label>
        <Input id={`${idPrefix}-code`} placeholder="Quét mã vạch…" />
      </div>
    </div>
  );
}

export const Default: Story = {};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <Sample idPrefix="light" />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <Sample idPrefix="dark" />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Sample idPrefix="compact" />
      </StateBlock>
    </div>
  ),
};

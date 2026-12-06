import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Tabs, TabsContent, TabsList, TabsTrigger } from "./Tabs";

const meta = {
  title: "Primitives/Tabs",
  component: Tabs,
  parameters: { layout: "centered" },
  args: { defaultValue: "all" },
  argTypes: {
    activationMode: { control: "radio", options: ["automatic", "manual"] },
  },
} satisfies Meta<typeof Tabs>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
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

const body: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface)",
  borderRadius: "var(--radius)",
};

function Sample({ defaultValue = "all" }: { defaultValue?: string }) {
  return (
    <Tabs defaultValue={defaultValue}>
      <TabsList aria-label="Lọc đơn hàng">
        <TabsTrigger value="all" count={128}>
          Tất cả
        </TabsTrigger>
        <TabsTrigger value="pending" count={3}>
          Chờ duyệt
        </TabsTrigger>
        <TabsTrigger value="done">Hoàn tất</TabsTrigger>
        <TabsTrigger value="cancelled" disabled>
          Đã huỷ
        </TabsTrigger>
      </TabsList>
      <TabsContent value="all">
        <div style={body}>Danh sách tất cả đơn hàng.</div>
      </TabsContent>
      <TabsContent value="pending">
        <div style={body}>Đơn đang chờ duyệt.</div>
      </TabsContent>
      <TabsContent value="done">
        <div style={body}>Đơn đã hoàn tất.</div>
      </TabsContent>
      <TabsContent value="cancelled">
        <div style={body}>Đơn đã huỷ.</div>
      </TabsContent>
    </Tabs>
  );
}

export const Default: Story = {
  render: (args) => (
    <div style={{ width: 480 }}>
      <Tabs {...args}>
        <TabsList aria-label="Lọc đơn hàng">
          <TabsTrigger value="all" count={128}>
            Tất cả
          </TabsTrigger>
          <TabsTrigger value="pending" count={3}>
            Chờ duyệt
          </TabsTrigger>
          <TabsTrigger value="done">Hoàn tất</TabsTrigger>
        </TabsList>
        <TabsContent value="all">
          <div style={body}>Danh sách tất cả đơn hàng.</div>
        </TabsContent>
        <TabsContent value="pending">
          <div style={body}>Đơn đang chờ duyệt.</div>
        </TabsContent>
        <TabsContent value="done">
          <div style={body}>Đơn đã hoàn tất.</div>
        </TabsContent>
      </Tabs>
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

import type { ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { DetailLayout } from "./DetailLayout";
import { Button } from "../../primitives/Button/Button";
import { Card, CardHeader, CardTitle } from "../../primitives/Card/Card";
import {
  DescriptionItem,
  DescriptionList,
} from "../../primitives/DescriptionList/DescriptionList";

function Section({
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
        color: "var(--text)",
        padding: "var(--space-6)",
        marginBottom: "var(--space-4)",
      }}
    >
      <div
        style={{
          fontFamily: "var(--font)",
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

function DemoLayout() {
  return (
    <DetailLayout
      main={
        <Card>
          <CardHeader>
            <CardTitle>Thông tin đơn hàng</CardTitle>
          </CardHeader>
          <DescriptionList columns={2}>
            <DescriptionItem term="Mã đơn">DH-2026-0001</DescriptionItem>
            <DescriptionItem term="Khách hàng">Nguyễn Văn A</DescriptionItem>
            <DescriptionItem term="Tổng tiền" numeric>
              1.470.000
            </DescriptionItem>
            <DescriptionItem term="Thanh toán">Chuyển khoản</DescriptionItem>
          </DescriptionList>
        </Card>
      }
      rail={
        <Card>
          <CardHeader>
            <CardTitle>Hành động</CardTitle>
          </CardHeader>
          <Button variant="primary">Duyệt đơn</Button>
        </Card>
      }
    />
  );
}

const meta = {
  title: "Patterns/DetailLayout",
  component: DetailLayout,
  parameters: { layout: "fullscreen" },
  args: {
    main: <div />,
    rail: <div />,
  },
} satisfies Meta<typeof DetailLayout>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <DemoLayout />,
};

export const Narrow: Story = {
  name: "Narrow",
  render: () => (
    <div style={{ maxWidth: 1024 }}>
      <DemoLayout />
    </div>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <DemoLayout />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <DemoLayout />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <DemoLayout />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <DemoLayout />
      </Section>
    </>
  ),
};

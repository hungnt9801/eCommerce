import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Card,
  CardActions,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from "./Card";
import { Button } from "../Button/Button";
import { Badge } from "../Badge/Badge";

const meta = {
  title: "Primitives/Card",
  component: Card,
  parameters: { layout: "padded" },
  args: { padding: "md" },
  argTypes: {
    padding: { control: "select", options: ["md", "none"] },
  },
} satisfies Meta<typeof Card>;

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

function SampleCard({ padding = "md" }: { padding?: "md" | "none" }) {
  return (
    <div style={{ maxWidth: "420px" }}>
      <Card padding={padding}>
        <CardHeader>
          <div>
            <CardTitle as="h3">Thông tin cửa hàng</CardTitle>
            <CardDescription>Cập nhật lần cuối hôm nay</CardDescription>
          </div>
          <CardActions>
            <Button variant="ghost" size="sm">
              Sửa
            </Button>
          </CardActions>
        </CardHeader>
        <CardContent>
          <p>
            <Badge tone="success" dot>
              Đang hoạt động
            </Badge>
          </p>
          <p>Địa chỉ: 12 Nguyễn Huệ, Quận 1, TP. Hồ Chí Minh</p>
        </CardContent>
        <CardFooter>
          <Button variant="secondary" size="sm">
            Huỷ
          </Button>
          <Button variant="primary" size="sm">
            Lưu
          </Button>
        </CardFooter>
      </Card>
    </div>
  );
}

export const Default: Story = {
  render: (args) => (
    <div style={panel}>
      <SampleCard padding={args.padding} />
    </div>
  ),
};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <SampleCard />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <SampleCard />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <SampleCard />
      </StateBlock>
      <StateBlock title="Không padding" theme="light">
        <SampleCard padding="none" />
      </StateBlock>
    </div>
  ),
};

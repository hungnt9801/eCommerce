import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Breadcrumb,
  BreadcrumbCurrent,
  BreadcrumbItem,
  BreadcrumbLink,
} from "./Breadcrumb";

const ITEMS = [
  { label: "Trang chủ", href: "/" },
  { label: "Hàng hoá", href: "/hang-hoa" },
  { label: "Danh mục", href: "/hang-hoa/danh-muc" },
  { label: "Áo thun cotton", href: "/hang-hoa/sp-0001" },
  { label: "Sửa sản phẩm" },
];

const meta = {
  title: "Primitives/Breadcrumb",
  component: Breadcrumb,
  parameters: { layout: "padded" },
  args: { "aria-label": "Đường dẫn", items: ITEMS },
} satisfies Meta<typeof Breadcrumb>;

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

function Sample() {
  return (
    <div style={{ display: "grid", gap: "var(--space-4)" }}>
      <Breadcrumb aria-label="Đường dẫn" items={ITEMS} />
      <Breadcrumb aria-label="Đường dẫn rút gọn" items={ITEMS} maxItems={3} />
      <Breadcrumb aria-label="Đường dẫn tự ghép">
        <BreadcrumbItem>
          <BreadcrumbLink href="/">Trang chủ</BreadcrumbLink>
        </BreadcrumbItem>
        <li className="ui-breadcrumb__sep" aria-hidden="true">
          /
        </li>
        <BreadcrumbItem>
          <BreadcrumbLink href="/hang-hoa">Hàng hoá</BreadcrumbLink>
        </BreadcrumbItem>
        <li className="ui-breadcrumb__sep" aria-hidden="true">
          /
        </li>
        <BreadcrumbItem>
          <BreadcrumbCurrent>Chi tiết</BreadcrumbCurrent>
        </BreadcrumbItem>
      </Breadcrumb>
    </div>
  );
}

export const Default: Story = {
  render: () => (
    <div style={panel}>
      <Breadcrumb aria-label="Đường dẫn" items={ITEMS} />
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

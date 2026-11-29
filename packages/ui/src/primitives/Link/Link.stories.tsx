import type { AnchorHTMLAttributes, CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Link } from "./Link";

const meta = {
  title: "Primitives/Link",
  component: Link,
  parameters: { layout: "centered" },
  args: { href: "/don-hang/DH-1042", children: "DH-1042" },
} satisfies Meta<typeof Link>;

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
  fontSize: "var(--font-size-base)",
};

const caption: CSSProperties = {
  fontSize: "var(--font-size-sm)",
  fontWeight: "var(--fw-semibold)",
  marginBottom: "var(--space-2)",
};

/** Stand-in for `next/link` to show the `asChild` merge. */
function NextLinkStub({
  children,
  ...props
}: AnchorHTMLAttributes<HTMLAnchorElement>) {
  return (
    <a {...props} data-next-link="true">
      {children}
    </a>
  );
}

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
    <div style={panel}>
      <div>
        <p style={caption}>Trong câu</p>
        <p>
          Xem chi tiết đơn <Link href="/don-hang/DH-1042">DH-1042</Link> tại đây.
        </p>
      </div>
      <div>
        <p style={caption}>Mở tab mới (external)</p>
        <Link
          href="https://vi.wikipedia.org"
          external
          labels={{ external: "mở trong tab mới" }}
        >
          Trang tham khảo
        </Link>
      </div>
      <div>
        <p style={caption}>asChild — next/link</p>
        <Link href="/don-hang" asChild>
          <NextLinkStub>Danh sách đơn hàng</NextLinkStub>
        </Link>
      </div>
    </div>
  );
}

export const Default: Story = {};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div>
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

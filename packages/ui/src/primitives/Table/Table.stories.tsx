import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Table,
  TableBody,
  TableCaption,
  TableCell,
  TableContainer,
  TableFooter,
  TableHead,
  TableHeader,
  TableRow,
} from "./Table";

const meta = {
  title: "Primitives/Table",
  component: Table,
  parameters: { layout: "padded" },
  args: {
    stickyHeader: false,
    interactive: false,
  },
  argTypes: {
    stickyHeader: { control: "boolean" },
    interactive: { control: "boolean" },
    density: { control: "select", options: [undefined, "comfortable", "compact"] },
  },
} satisfies Meta<typeof Table>;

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

const ROWS = [
  { code: "SP-0001", name: "Áo thun cotton", qty: 42, price: 150000, selected: true },
  { code: "SP-0002", name: "Quần jean", qty: 12, price: 320000, selected: false },
  { code: "SP-0003", name: "Giày thể thao", qty: 5, price: 640000, selected: false },
] as const;

function SampleTable({
  interactive = false,
  stickyHeader = false,
}: {
  interactive?: boolean;
  stickyHeader?: boolean;
}) {
  return (
    <TableContainer>
      <Table interactive={interactive} stickyHeader={stickyHeader}>
        <TableCaption>Danh sách hàng hoá mẫu</TableCaption>
        <TableHeader>
          <TableRow>
            <TableHead sort="asc">Mã</TableHead>
            <TableHead>Tên hàng</TableHead>
            <TableHead numeric sort="none">
              Số lượng
            </TableHead>
            <TableHead numeric>Đơn giá</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {ROWS.map((row) => (
            <TableRow
              key={row.code}
              selected={row.selected}
              interactive={interactive}
              onActivate={() => undefined}
            >
              <TableCell>{row.code}</TableCell>
              <TableCell>{row.name}</TableCell>
              <TableCell numeric>{row.qty}</TableCell>
              <TableCell numeric>{row.price.toLocaleString("vi-VN")}</TableCell>
            </TableRow>
          ))}
        </TableBody>
        <TableFooter>
          <TableRow>
            <TableCell>Tổng</TableCell>
            <TableCell>3 mặt hàng</TableCell>
            <TableCell numeric>59</TableCell>
            <TableCell numeric>1.110.000</TableCell>
          </TableRow>
        </TableFooter>
      </Table>
    </TableContainer>
  );
}

export const Default: Story = {
  render: (args) => (
    <div style={panel}>
      <SampleTable interactive={args.interactive} stickyHeader={args.stickyHeader} />
    </div>
  ),
};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <SampleTable interactive />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <SampleTable interactive />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <SampleTable />
      </StateBlock>
    </div>
  ),
};

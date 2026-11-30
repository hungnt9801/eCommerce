import { useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Pagination, type PaginationLabels } from "./Pagination";

const labels: PaginationLabels = {
  range: (from, to, total) =>
    total === 0 ? `0 / ${total}` : `${from}–${to} / ${total}`,
  pageOf: (page, pageCount) => `Trang ${page}/${pageCount}`,
  pageSize: "Số dòng",
  prev: "Trước",
  next: "Sau",
};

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

function InteractivePagination({
  total = 158,
  initialPage = 1,
}: {
  total?: number;
  initialPage?: number;
}) {
  const [page, setPage] = useState(initialPage);
  const [pageSize, setPageSize] = useState(20);

  return (
    <div style={{ background: "var(--surface-card)", padding: "var(--space-3)" }}>
      <Pagination
        page={page}
        pageSize={pageSize}
        total={total}
        labels={labels}
        onPageChange={setPage}
        onPageSizeChange={(size) => {
          setPageSize(size);
          setPage(1);
        }}
      />
    </div>
  );
}

const meta = {
  title: "Patterns/Pagination",
  component: Pagination,
  parameters: { layout: "fullscreen" },
  args: {
    page: 1,
    total: 158,
    labels,
  },
} satisfies Meta<typeof Pagination>;

export default meta;

type Story = StoryObj<typeof meta>;

export const MacDinh: Story = {
  name: "Mặc định (sáng)",
  render: () => <InteractivePagination />,
};

export const Toi: Story = {
  name: "Tối",
  globals: { theme: "Tối" },
  render: () => (
    <Section title="Theme tối" theme="dark">
      <InteractivePagination />
    </Section>
  ),
};

export const Compact: Story = {
  name: "Compact",
  globals: { density: "compact" },
  render: () => (
    <Section title="Mật độ compact" density="compact">
      <InteractivePagination />
    </Section>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — trang đầu" theme="light">
        <InteractivePagination />
      </Section>
      <Section title="Sáng — trang cuối" theme="light">
        <InteractivePagination initialPage={8} />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <InteractivePagination />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <InteractivePagination />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <InteractivePagination />
      </Section>
    </>
  ),
};

export const Empty: Story = {
  name: "Không có kết quả",
  render: () => (
    <div style={{ background: "var(--surface-card)", padding: "var(--space-3)" }}>
      <Pagination page={1} total={0} labels={labels} />
    </div>
  ),
};

export const Disabled: Story = {
  name: "Đang tải",
  render: () => (
    <div style={{ background: "var(--surface-card)", padding: "var(--space-3)" }}>
      <Pagination page={2} total={158} labels={labels} disabled />
    </div>
  ),
};

export const PageSize50: Story = {
  name: "Cỡ trang 50",
  render: () => (
    <div style={{ background: "var(--surface-card)", padding: "var(--space-3)" }}>
      <Pagination page={3} total={158} pageSize={50} labels={labels} />
    </div>
  ),
};

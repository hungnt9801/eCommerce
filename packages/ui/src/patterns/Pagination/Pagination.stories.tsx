import { useState } from "react";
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

export const Default: Story = {
  name: "Default",
  render: () => <InteractivePagination />,
};

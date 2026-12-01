import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../../primitives/Button/Button";
import { EmptyState } from "./EmptyState";

function BoxIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M4 8L12 4L20 8V16L12 20L4 16V8Z"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinejoin="round"
      />
      <path d="M4 8L12 12L20 8M12 12V20" stroke="currentColor" strokeWidth="1.5" />
    </svg>
  );
}

const meta = {
  title: "Patterns/EmptyState",
  component: EmptyState,
  parameters: { layout: "centered" },
  args: {
    title: "Chưa có dữ liệu",
    description: "Dữ liệu sẽ hiện ở đây sau khi bạn tạo bản ghi đầu tiên.",
  },
} satisfies Meta<typeof EmptyState>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const WithAction: Story = {
  args: {
    title: "Chưa có sản phẩm",
    description: "Tạo sản phẩm đầu tiên để bắt đầu bán hàng.",
    icon: <BoxIcon />,
    action: (
      <Button type="button" variant="primary">
        Tạo sản phẩm
      </Button>
    ),
  },
};

export const Compact: Story = {
  name: "Compact",
  args: {
    title: "Không có kết quả khớp bộ lọc",
    description: "Thử bỏ bớt điều kiện lọc.",
    size: "sm",
  },
};

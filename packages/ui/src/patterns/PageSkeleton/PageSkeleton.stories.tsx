import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { PageSkeleton } from "./PageSkeleton";

const meta = {
  title: "Patterns/PageSkeleton",
  component: PageSkeleton,
  parameters: { layout: "padded" },
  args: {
    variant: "list",
    label: "Đang tải…",
  },
} satisfies Meta<typeof PageSkeleton>;

export default meta;

type Story = StoryObj<typeof meta>;

export const List: Story = {
  args: { variant: "list", label: "Đang tải danh sách đơn hàng…" },
};

export const Detail: Story = {
  args: { variant: "detail", label: "Đang tải chi tiết đơn hàng…" },
};

export const Form: Story = {
  args: { variant: "form", label: "Đang tải biểu mẫu…" },
};

export const Dashboard: Story = {
  args: { variant: "dashboard", label: "Đang tải bảng điều khiển…" },
};

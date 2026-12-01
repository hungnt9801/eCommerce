import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { ErrorState } from "./ErrorState";

const meta = {
  title: "Patterns/ErrorState",
  component: ErrorState,
  parameters: { layout: "centered" },
  args: {
    title: "Không tải được dữ liệu",
    description: "Vui lòng thử lại sau ít phút.",
  },
} satisfies Meta<typeof ErrorState>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const WithCode: Story = {
  args: {
    title: "Có lỗi xảy ra",
    description: "Không lưu được phiếu xuất kho.",
    code: "eCommerce:Inventory:4091",
    details: ["Phiếu đã bị khoá bởi người khác.", "Tải lại trang để xem bản mới nhất."],
    onRetry: () => undefined,
    retryLabel: "Thử lại",
  },
};

export const Retrying: Story = {
  args: {
    title: "Không tải được dữ liệu",
    description: "Đang kết nối lại máy chủ.",
    code: "eCommerce:Gateway:504",
    onRetry: () => undefined,
    retryLabel: "Thử lại",
    retrying: true,
    retryingLabel: "Đang thử lại…",
  },
};

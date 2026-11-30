import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { PageHeader, type PageHeaderLabels } from "./PageHeader";
import { Button } from "../../primitives/Button/Button";

const labels: PageHeaderLabels = {
  breadcrumb: "Đường dẫn",
  back: "Quay lại",
};

function DefaultHeader() {
  return (
    <PageHeader
      labels={labels}
      breadcrumb={[
        { label: "Trang chủ", href: "/" },
        { label: "Hàng hoá", href: "/products" },
        { label: "Danh sách sản phẩm" },
      ]}
      title="Danh sách sản phẩm"
      description="Quản lý toàn bộ hàng hoá, tồn kho và giá bán trên mọi kênh."
      actions={
        <>
          <Button variant="secondary">Nhập Excel</Button>
          <Button variant="primary">Thêm sản phẩm</Button>
        </>
      }
    />
  );
}

const meta = {
  title: "Patterns/PageHeader",
  component: PageHeader,
  parameters: { layout: "fullscreen" },
  args: { labels, title: "Danh sách sản phẩm" },
} satisfies Meta<typeof PageHeader>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <DefaultHeader />,
};

import { useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../../primitives/Button/Button";
import { ConfirmDialog } from "./ConfirmDialog";

const labels = { confirm: "Xoá sản phẩm", cancel: "Huỷ" };

const meta = {
  title: "Patterns/ConfirmDialog",
  component: ConfirmDialog,
  parameters: { layout: "centered" },
  args: {
    title: "Xoá sản phẩm?",
    description: "Sản phẩm sẽ bị xoá khỏi danh sách và không thể khôi phục.",
    labels,
  },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

function Demo() {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button variant="danger" onClick={() => setOpen(true)}>
        Xoá sản phẩm
      </Button>
      <ConfirmDialog
        open={open}
        onOpenChange={setOpen}
        title="Xoá sản phẩm?"
        description="Sản phẩm sẽ bị xoá khỏi danh sách và không thể khôi phục."
        labels={labels}
        onConfirm={() => setOpen(false)}
      />
    </>
  );
}

function RequireTypedDemo() {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button variant="danger" onClick={() => setOpen(true)}>
        Xoá danh mục
      </Button>
      <ConfirmDialog
        open={open}
        onOpenChange={setOpen}
        title="Xoá danh mục?"
        description="Toàn bộ sản phẩm trong danh mục sẽ mất liên kết danh mục."
        requireTypedText="XOA DANH MUC"
        labels={{
          ...labels,
          typeToConfirm: (text) => `Gõ “${text}” để xác nhận`,
          confirmMismatch: "Chưa khớp",
        }}
        onConfirm={() => setOpen(false)}
      />
    </>
  );
}

function PendingDemo() {
  const [open, setOpen] = useState(true);
  return (
    <ConfirmDialog
      open={open}
      onOpenChange={setOpen}
      title="Xoá sản phẩm?"
      description="Đang gửi yêu cầu xoá tới máy chủ."
      pending
      labels={labels}
    />
  );
}

function ErrorDemo() {
  const [open, setOpen] = useState(false);
  const [error, setError] = useState<ReactNode>(null);

  const change = (next: boolean) => {
    if (!next) setError(null);
    setOpen(next);
  };

  return (
    <>
      <Button variant="danger" onClick={() => setOpen(true)}>
        Xoá sản phẩm
      </Button>
      <ConfirmDialog
        open={open}
        onOpenChange={change}
        title="Xoá sản phẩm?"
        description="Sản phẩm sẽ bị xoá khỏi danh sách và không thể khôi phục."
        labels={labels}
        error={error}
        onConfirm={() => {
          setError(
            "Không xoá được sản phẩm: đang có phiếu nhập kho tham chiếu."
          );
          return Promise.reject();
        }}
      />
    </>
  );
}

export const Default: Story = {
  render: () => <Demo />,
};

export const RequireTyped: Story = {
  render: () => <RequireTypedDemo />,
};

export const Pending: Story = {
  render: () => <PendingDemo />,
};

export const Error: Story = {
  render: () => <ErrorDemo />,
};

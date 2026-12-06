import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../primitives/Button/Button";
import { Dialog } from "../primitives/Dialog/Dialog";
import { Input } from "../primitives/Input/Input";
import { FormField, Label } from "../primitives/Label/Label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../primitives/Select/Select";
import "./showcase.css";

/**
 * Story "Mẫu màn" (S6 — BR-27): hộp thoại dùng primitive `Dialog` (Radix giữ
 * focus trap/Esc/trả focus) — không tự dựng markup hộp thoại giả. Mở sẵn bằng
 * `defaultOpen` để chụp ảnh thẩm mỹ.
 */

function HopThoaiPage() {
  return (
    <main className="showcase-page">
      <header className="showcase-page__header">
        <h1 className="showcase-page__title">Hộp thoại</h1>
        <p className="showcase-page__subtitle">Tạo nhanh phiếu nhập kho</p>
      </header>

      <p className="showcase-page__subtitle">
        Mẫu màn chỉ minh hoạ hộp thoại; các thao tác khác thuộc màn nghiệp vụ.
      </p>

      <Dialog
        defaultOpen
        title="Tạo phiếu nhập kho"
        description="Nhập thông tin tối thiểu để tạo phiếu; hàng hoá bổ sung sau."
        labels={{ close: "Đóng" }}
        footer={
          <>
            <Button variant="secondary">Huỷ</Button>
            <Button variant="primary">Lưu</Button>
          </>
        }
      >
        <div className="showcase-dialog-fields">
          <FormField label="Mã phiếu" required>
            <Input defaultValue="PN-2026-0117" />
          </FormField>

          <div className="showcase-field">
            <Label htmlFor="hop-thoai-doi-tac">Đối tác</Label>
            <Select defaultValue="an-phat">
              <SelectTrigger id="hop-thoai-doi-tac">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="an-phat">Công ty TNHH An Phát</SelectItem>
                <SelectItem value="minh-long">Công ty CP Minh Long</SelectItem>
                <SelectItem value="hoa-sen">Hợp tác xã Hoa Sen</SelectItem>
              </SelectContent>
            </Select>
          </div>
        </div>
      </Dialog>
    </main>
  );
}

const meta = {
  title: "Showcase/HopThoai",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <HopThoaiPage />,
};

export const Dark: Story = {
  render: () => (
    <div data-theme="dark">
      <HopThoaiPage />
    </div>
  ),
};

export const Compact: Story = {
  render: () => (
    <div data-density="compact">
      <HopThoaiPage />
    </div>
  ),
};

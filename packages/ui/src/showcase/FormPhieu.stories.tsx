import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../primitives/Button/Button";
import { Input } from "../primitives/Input/Input";
import { FormField, Label } from "../primitives/Label/Label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../primitives/Select/Select";
import { Separator } from "../primitives/Separator/Separator";
import { Textarea } from "../primitives/Textarea/Textarea";
import "./showcase.css";

/**
 * Story "Mẫu màn" (S6 — BR-27): form phiếu ghép **chỉ** primitive + token.
 * Chữ và dữ liệu giả nằm trong story, không thêm vào `src/primitives`.
 */

function FormPhieuPage() {
  return (
    <main className="showcase-page">
      <header className="showcase-page__header">
        <h1 className="showcase-page__title">Phiếu nhập kho</h1>
        <p className="showcase-page__subtitle">Nhập hàng từ nhà cung cấp</p>
      </header>

      <form
        className="showcase-card"
        onSubmit={(event) => event.preventDefault()}
      >
        <h2 className="showcase-card__title">Thông tin phiếu</h2>

        <div className="showcase-form">
          <FormField label="Mã phiếu" required>
            <Input defaultValue="PN-2026-0117" />
          </FormField>

          <FormField label="Ngày nhập" required>
            <Input defaultValue="24/11/2026" inputMode="numeric" />
          </FormField>

          <div className="showcase-form__wide">
            <div className="showcase-field">
              <Label htmlFor="phieu-doi-tac">Đối tác</Label>
              <Select defaultValue="an-phat">
                <SelectTrigger id="phieu-doi-tac">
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

          <div className="showcase-form__wide">
            <FormField label="Ghi chú" hint="Ghi chú nội bộ, không in trên phiếu.">
              <Textarea rows={3} placeholder="Ghi chú cho phiếu nhập…" />
            </FormField>
          </div>
        </div>

        <Separator />

        <div className="showcase-form__actions">
          <Button variant="secondary">Huỷ</Button>
          <Button variant="primary" type="submit">
            Lưu phiếu
          </Button>
        </div>
      </form>
    </main>
  );
}

const meta = {
  title: "Showcase/FormPhieu",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <FormPhieuPage />,
};

export const Dark: Story = {
  render: () => (
    <div data-theme="dark">
      <FormPhieuPage />
    </div>
  ),
};

export const Compact: Story = {
  render: () => (
    <div data-density="compact">
      <FormPhieuPage />
    </div>
  ),
};

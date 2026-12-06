import type { CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Accordion, AccordionItem } from "./Accordion";
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "./Collapsible";

const meta = {
  title: "Primitives/Accordion",
  component: Accordion,
  parameters: { layout: "centered" },
  args: { type: "single", collapsible: true },
} satisfies Meta<typeof Accordion>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  width: 480,
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const caption: CSSProperties = {
  fontSize: "var(--font-size-sm)",
  fontWeight: "var(--fw-semibold)",
  margin: "0 0 var(--space-2)",
};

function Sample() {
  return (
    <>
      <p style={caption}>Thông tin sản phẩm</p>
      <Accordion type="single" collapsible defaultValue="general">
        <AccordionItem value="general" title="Thông tin chung">
          <p style={{ margin: 0 }}>
            Tên, mã sản phẩm, đơn vị tính và nhóm hàng hiển thị ở đây.
          </p>
        </AccordionItem>
        <AccordionItem value="price" title="Giá bán" headingAs="h4">
          <p style={{ margin: 0 }}>Giá bán lẻ, giá sỉ và khoảng giá.</p>
        </AccordionItem>
        <AccordionItem value="shipping" title="Giao vận">
          <p style={{ margin: 0 }}>Khối lượng, kích thước và đơn vị vận chuyển.</p>
        </AccordionItem>
      </Accordion>
      <p style={{ ...caption, marginTop: "var(--space-4)" }}>Nhiều mục mở</p>
      <Accordion type="multiple" defaultValue={["a", "b"]}>
        <AccordionItem value="a" title="Kho hàng">
          <p style={{ margin: 0 }}>Tồn kho theo chi nhánh.</p>
        </AccordionItem>
        <AccordionItem value="b" title="Mô tả">
          <p style={{ margin: 0 }}>Nội dung mô tả dài hơn.</p>
        </AccordionItem>
      </Accordion>
      <p style={{ ...caption, marginTop: "var(--space-4)" }}>Collapsible</p>
      <Collapsible>
        <CollapsibleTrigger>Xem thêm chi tiết</CollapsibleTrigger>
        <CollapsibleContent>
          <p style={{ margin: 0 }}>Khối nội dung có thể mở/gập độc lập.</p>
        </CollapsibleContent>
      </Collapsible>
    </>
  );
}

export const Default: Story = {
  render: () => (
    <div style={panel}>
      <Sample />
    </div>
  ),
};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <section data-theme="light" style={{ marginBottom: "var(--space-6)" }}>
        <p style={caption}>Sáng — comfortable</p>
        <Sample />
      </section>
      <section data-theme="dark" style={{ marginBottom: "var(--space-6)" }}>
        <p style={caption}>Tối — comfortable</p>
        <Sample />
      </section>
      <section data-density="compact">
        <p style={caption}>Sáng — compact</p>
        <Sample />
      </section>
    </div>
  ),
};

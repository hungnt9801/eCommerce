import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useEffect, useRef, useState, type ReactNode } from "react";

import {
  ImageGallery,
  type GalleryImage,
  type ImageGalleryLabels,
  type ImageGalleryProps,
} from "./ImageGallery";

const LABELS: ImageGalleryLabels = {
  empty: "Chưa có ảnh",
  add: "Thêm ảnh",
  cover: "Ảnh đại diện",
  setCover: "Đặt làm ảnh đại diện",
  moveLeft: (n) => `Chuyển ảnh ${n} sang trái`,
  moveRight: (n) => `Chuyển ảnh ${n} sang phải`,
  remove: (n) => `Xoá ảnh ${n}`,
  alt: "Mô tả ảnh",
  removeTitle: "Xoá ảnh",
  removeDescription: "Ảnh này sẽ bị xoá khỏi danh sách.",
  confirm: "Xác nhận",
  cancel: "Huỷ",
  close: "Đóng",
};

const SWATCH =
  "data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='320' height='320'%3E%3Crect width='320' height='320' fill='lightgray'/%3E%3C/svg%3E";

const IMAGES: GalleryImage[] = [
  { id: "g1", src: SWATCH, alt: "Áo thun mặt trước", isCover: true },
  { id: "g2", src: SWATCH, alt: "Áo thun mặt sau" },
  { id: "g3", src: SWATCH, alt: "Cận chất liệu" },
];

function Harness({
  initial,
  onAdd,
  ...rest
}: { initial: GalleryImage[]; onAdd?: () => void } & Partial<
  Omit<ImageGalleryProps, "images" | "onChange" | "labels">
>) {
  const [images, setImages] = useState<GalleryImage[]>(initial);
  return (
    <div style={{ width: 640 }}>
      <ImageGallery
        labels={LABELS}
        {...rest}
        images={images}
        onChange={setImages}
        onAdd={onAdd ?? (() => undefined)}
      />
    </div>
  );
}

/** Story-only helper: open the first preview dialog once on mount. */
function AutoOpenPreview({ children }: { children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    ref.current
      ?.querySelector<HTMLButtonElement>("button.ui-image-gallery__preview")
      ?.click();
  }, []);
  return <div ref={ref}>{children}</div>;
}

const meta = {
  title: "Patterns/ImageGallery",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <Harness initial={IMAGES} />,
};

export const Reorder: Story = {
  render: () => <Harness initial={IMAGES} />,
};

export const Empty: Story = {
  render: () => <Harness initial={[]} />,
};

export const Preview: Story = {
  render: () => (
    <AutoOpenPreview>
      <Harness initial={IMAGES} />
    </AutoOpenPreview>
  ),
};

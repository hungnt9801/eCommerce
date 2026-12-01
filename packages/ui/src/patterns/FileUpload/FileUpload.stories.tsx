import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import {
  FileUpload,
  type FileUploadLabels,
  type FileUploadProps,
  type UploadFile,
} from "./FileUpload";

const LABELS: FileUploadLabels = {
  dropzone: "Kéo tệp vào đây hoặc bấm để chọn",
  browse: "Chọn tệp",
  hint: (max) => `Tối đa ${max}`,
  remove: (name) => `Xoá ${name}`,
  retry: (name) => `Thử lại ${name}`,
  wrongType: (name) => `Định dạng tệp không hỗ trợ: ${name}`,
  tooLarge: (name, max) => `Tệp vượt quá ${max}: ${name}`,
  tooMany: (max) => `Chỉ chọn tối đa ${max} tệp`,
  uploading: "Đang tải lên…",
  failed: "Tải lên thất bại",
  selected: "Đã chọn",
  done: "Xong",
};

function Harness({
  initial,
  width,
  ...rest
}: { initial: UploadFile[]; width?: number } & Partial<
  Omit<FileUploadProps, "value" | "onChange" | "labels">
>) {
  const [files, setFiles] = useState<UploadFile[]>(initial);
  return (
    <div style={{ width: width ?? (rest.multiple ? 560 : 420) }}>
      <FileUpload
        labels={LABELS}
        {...rest}
        value={files}
        onChange={setFiles}
      />
    </div>
  );
}

const META_IMAGE = {
  id: "f1",
  name: "ao-thun-nam.png",
  size: 245_760,
  type: "image/png",
  status: "done" as const,
};

const meta = {
  title: "Patterns/FileUpload",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <Harness initial={[META_IMAGE]} />,
};

export const Multiple: Story = {
  render: () => (
    <Harness
      multiple
      maxFiles={5}
      initial={[
        META_IMAGE,
        {
          id: "f2",
          name: "chung-tu.pdf",
          size: 734_003,
          type: "application/pdf",
          status: "idle",
        },
        {
          id: "f3",
          name: "logo-cu.webp",
          size: 98_304,
          type: "image/webp",
          status: "uploading",
          progress: 62,
        },
      ]}
    />
  ),
};

export const Progress: Story = {
  render: () => (
    <Harness
      initial={[
        {
          id: "f4",
          name: "bien-ban.pdf",
          size: 1_048_576,
          type: "application/pdf",
          status: "uploading",
          progress: 35,
        },
      ]}
    />
  ),
};

export const Error: Story = {
  render: () => (
    <Harness
      multiple
      maxFiles={5}
      initial={[
        {
          id: "f5",
          name: "anh-qua-lon.png",
          size: 8_388_608,
          type: "image/png",
          status: "error",
          error: "Tệp vượt quá 5 MB: anh-qua-lon.png",
        },
        {
          id: "f6",
          name: "tai-lieu.docx",
          size: 40_960,
          type: "application/msword",
          status: "error",
          error: "Định dạng tệp không hỗ trợ: tai-lieu.docx",
        },
      ]}
    />
  ),
};

export const Compact: Story = {
  render: () => <Harness initial={[]} width={300} />,
};

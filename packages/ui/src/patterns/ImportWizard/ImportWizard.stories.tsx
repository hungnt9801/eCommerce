import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { useState } from "react";

import type { FileUploadLabels } from "../FileUpload/FileUpload";
import {
  ImportWizard,
  type ImportResult,
  type ImportRow,
  type ImportRowResult,
  type ImportTargetField,
  type ImportWizardLabels,
  type ParsedFile,
} from "./ImportWizard";

const FILE_LABELS: FileUploadLabels = {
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

const LABELS: ImportWizardLabels = {
  steps: ["Chọn tệp", "Ghép cột", "Xem trước", "Xác nhận", "Kết quả"],
  next: "Tiếp",
  back: "Quay lại",
  cancel: "Huỷ",
  commit: "Hoàn tất",
  downloadTemplate: "Tải tệp mẫu",
  autoMap: "Tự động ghép",
  targetField: "Trường đích",
  sourceColumn: "Cột trong tệp",
  requiredUnmapped: "Còn trường bắt buộc chưa ghép",
  validSummary: (ok, err) => `${ok} dòng hợp lệ · ${err} dòng lỗi`,
  rowError: (row, field, message) => `Dòng ${row} · ${field} · ${message}`,
  downloadErrors: "Tải danh sách lỗi",
  allOrNothing: (count) => `Có ${count} dòng lỗi — chưa ghi dòng nào.`,
  resultOk: (count) => `${count} thành công`,
  resultSkipped: (count) => `${count} bỏ qua`,
  resultFailed: (count) => `${count} lỗi`,
  restart: "Làm lại",
  close: "Đóng",
  selectColumn: "Chọn cột",
  stepsAriaLabel: "Các bước nhập tệp",
  stepStatus: {
    statusComplete: "Đã xong",
    statusCurrent: "Đang làm",
    statusUpcoming: "Chưa tới",
    statusError: "Có lỗi",
  },
  parsing: "Đang đọc tệp…",
  validating: "Đang kiểm tra dữ liệu…",
  committing: "Đang ghi dữ liệu…",
  rowStatus: { valid: "Hợp lệ", invalid: "Lỗi" },
  rowColumn: "Dòng",
  statusColumn: "Trạng thái",
  stepOf: (index, total) => `Bước ${index}/${total}`,
};

const COLUMNS = ["Mã đơn", "Số tiền", "Ngày"];
const ROWS: ImportRow[] = [
  { "Mã đơn": "COD-001", "Số tiền": "150000", "Ngày": "20/11/2026" },
  { "Mã đơn": "COD-002", "Số tiền": "-1", "Ngày": "21/11/2026" },
  { "Mã đơn": "COD-003", "Số tiền": "99000", "Ngày": "22/11/2026" },
  { "Mã đơn": "COD-004", "Số tiền": "120000", "Ngày": "" },
];

const TARGET_FIELDS: ImportTargetField[] = [
  { key: "code", label: "Mã đơn", required: true },
  { key: "amount", label: "Số tiền", required: true, type: "money" },
  { key: "date", label: "Ngày", type: "date" },
];

const SUGGESTED: Record<string, string> = {
  code: "Mã đơn",
  amount: "Số tiền",
  date: "Ngày",
};

async function parseFile(): Promise<ParsedFile> {
  return { columns: COLUMNS, rows: ROWS };
}

async function validateRows(): Promise<ImportRowResult[]> {
  return ROWS.map((row, index) => {
    const invalid = index === 1 || index === 3;
    return {
      row: index + 1,
      status: invalid ? "error" : "valid",
      values: {
        code: row["Mã đơn"],
        amount: row["Số tiền"],
        date: row["Ngày"],
      },
      errors: invalid
        ? [
            {
              field: index === 1 ? "amount" : "date",
              message:
                index === 1 ? "Số tiền không hợp lệ" : "Thiếu ngày đối soát",
            },
          ]
        : undefined,
    } satisfies ImportRowResult;
  });
}

async function commit(): Promise<ImportResult> {
  return {
    ok: 2,
    skipped: 1,
    failed: 1,
    errors: [
      { row: 2, field: "amount", message: "Số tiền không hợp lệ" },
      { row: 4, field: "date", message: "Thiếu ngày đối soát" },
    ],
  };
}

function Harness({ allOrNothing = true }: { allOrNothing?: boolean }) {
  const [file, setFile] = useState<File | null>(null);

  return (
    <div style={{ width: 900 }}>
      <ImportWizard
        file={file}
        onFileChange={setFile}
        parseFile={parseFile}
        targetFields={TARGET_FIELDS}
        suggestMapping={() => SUGGESTED}
        validateRows={validateRows}
        onCommit={commit}
        downloadTemplate={() => undefined}
        downloadErrors={() => undefined}
        allOrNothing={allOrNothing}
        fileLabels={FILE_LABELS}
        labels={LABELS}
        onClose={() => undefined}
        accept=".csv,.xlsx"
      />
    </div>
  );
}

/** Drives a story to `target` (0 upload … 4 result) with the fake callbacks. */
async function driveTo(canvasElement: HTMLElement, target: number) {
  const canvas = within(canvasElement);
  const next = () =>
    canvas.getByRole("button", { name: LABELS.next }) as HTMLButtonElement;

  await userEvent.upload(
    canvas.getByTestId("ui-file-upload-input"),
    new File(["ma-don,so-tien\n"], "doi-soat-cod.csv", { type: "text/csv" })
  );
  await waitFor(() => expect(next().disabled).toBe(false));
  if (target <= 0) return;

  await userEvent.click(next());
  await userEvent.click(
    await canvas.findByRole("button", { name: LABELS.autoMap })
  );
  await waitFor(() => expect(next().disabled).toBe(false));
  if (target <= 1) return;

  await userEvent.click(next());
  await waitFor(() =>
    expect(canvas.getByText(/\d+ dòng hợp lệ/)).toBeTruthy()
  );
  if (target <= 2) return;

  await userEvent.click(next());
  if (target <= 3) return;

  await userEvent.click(
    canvas.getByRole("button", { name: LABELS.commit })
  );
  await waitFor(() =>
    expect(canvas.getByText(LABELS.resultOk(2))).toBeTruthy()
  );
}

const meta = {
  title: "Patterns/ImportWizard",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Upload: Story = {
  render: () => <Harness />,
};

export const MapColumns: Story = {
  render: () => <Harness />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 1);
  },
};

export const PreviewErrors: Story = {
  render: () => <Harness />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 2);
  },
};

export const Confirm: Story = {
  render: () => <Harness allOrNothing={false} />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 3);
  },
};

export const Result: Story = {
  render: () => <Harness allOrNothing={false} />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 4);
  },
};

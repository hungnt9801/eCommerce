import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { useState } from "react";

import {
  ImportWizard,
  PageHeader,
  type FileUploadLabels,
  type ImportResult,
  type ImportRow,
  type ImportRowResult,
  type ImportTargetField,
  type ImportWizardLabels,
  type PageHeaderLabels,
  type ParsedFile,
} from "../../src/index";

/**
 * **Template `Templates/NhapExcel`** (§3.6.4, BR-23). `PageHeader` +
 * `ImportWizard` 5 bước; `parseFile`/`validateRows`/`onCommit` là dữ liệu giả
 * tất định — **không** gọi API, không đọc tệp thật. Lỗi theo dòng, all-or-nothing
 * mặc định; kết quả tách 3 loại (thành công / bỏ qua / lỗi).
 */

const HEADER_LABELS: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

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
  { "Mã đơn": "COD-002", "Số tiền": "-15000", "Ngày": "21/11/2026" },
  { "Mã đơn": "COD-003", "Số tiền": "abc", "Ngày": "22/11/2026" },
  { "Mã đơn": "COD-004", "Số tiền": "120000", "Ngày": "" },
  { "Mã đơn": "COD-005", "Số tiền": "99000", "Ngày": "24/11/2026" },
];

const ROW_ERRORS: Record<number, { field: string; message: string }[]> = {
  2: [{ field: "amount", message: "Số tiền phải lớn hơn 0" }],
  3: [{ field: "amount", message: "Số tiền không phải số" }],
  4: [{ field: "date", message: "Thiếu ngày đối soát" }],
};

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
    const errors = ROW_ERRORS[index + 1];
    return {
      row: index + 1,
      status: errors ? "error" : "valid",
      values: {
        code: row["Mã đơn"],
        amount: row["Số tiền"],
        date: row["Ngày"],
      },
      errors,
    } satisfies ImportRowResult;
  });
}

async function commit(): Promise<ImportResult> {
  return {
    ok: 2,
    skipped: 1,
    failed: 2,
    errors: [
      { row: 2, field: "amount", message: "Số tiền phải lớn hơn 0" },
      { row: 3, field: "amount", message: "Số tiền không phải số" },
    ],
  };
}

interface HarnessProps {
  allOrNothing?: boolean;
}

function NhapExcelHarness({ allOrNothing = true }: HarnessProps) {
  const [file, setFile] = useState<File | null>(null);

  return (
    <main
      style={{
        display: "grid",
        gap: "var(--space-4)",
        padding: "var(--space-6)",
      }}
    >
      <PageHeader
        labels={HEADER_LABELS}
        breadcrumb={[
          { label: "Tổng quan", href: "/" },
          { label: "Đối soát", href: "/reconciliation" },
          { label: "Nhập từ tệp" },
        ]}
        title="Nhập đối soát COD từ tệp"
        description="Tải tệp Excel/CSV, ghép cột rồi kiểm tra từng dòng trước khi ghi."
      />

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
    </main>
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
  await waitFor(() => expect(canvas.getByText(/\d+ dòng hợp lệ/)).toBeTruthy());
  if (target <= 2) return;

  await userEvent.click(next());
  if (target <= 3) return;

  await userEvent.click(canvas.getByRole("button", { name: LABELS.commit }));
  await waitFor(() => expect(canvas.getByText(LABELS.resultOk(2))).toBeTruthy());
}

const meta = {
  title: "Templates/NhapExcel",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Upload: Story = {
  render: () => <NhapExcelHarness />,
};

export const MapColumns: Story = {
  render: () => <NhapExcelHarness />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 1);
  },
};

export const PreviewErrors: Story = {
  render: () => <NhapExcelHarness allOrNothing />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 2);
  },
};

export const Result: Story = {
  render: () => <NhapExcelHarness allOrNothing={false} />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 4);
  },
};

export const AllOrNothing: Story = {
  render: () => <NhapExcelHarness allOrNothing />,
  play: async ({ canvasElement }) => {
    await driveTo(canvasElement, 3);
  },
};

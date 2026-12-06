import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

import type { FileUploadLabels } from "../FileUpload/FileUpload";
import {
  ImportWizard,
  type ImportCommit,
  type ImportParseFile,
  type ImportResult,
  type ImportRow,
  type ImportRowResult,
  type ImportTargetField,
  type ImportValidateRows,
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

const COLUMNS = ["order_code", "amount", "date"];
const ROWS: ImportRow[] = [
  { order_code: "COD-001", amount: "150000", date: "20/11/2026" },
  { order_code: "COD-002", amount: "-1", date: "21/11/2026" },
  { order_code: "COD-003", amount: "99000", date: "22/11/2026" },
  { order_code: "COD-004", amount: "120000", date: "" },
];

const TARGET_FIELDS: ImportTargetField[] = [
  { key: "code", label: "Mã đơn", required: true },
  { key: "amount", label: "Số tiền", required: true, type: "money" },
  { key: "date", label: "Ngày", type: "date" },
];

const SUGGESTED: Record<string, string> = {
  code: "order_code",
  amount: "amount",
  date: "date",
};

const defaultParse: ImportParseFile = async (): Promise<ParsedFile> => ({
  columns: COLUMNS,
  rows: ROWS,
});

const defaultValidate: ImportValidateRows = async (): Promise<
  ImportRowResult[]
> =>
  ROWS.map((row, index) => {
    const invalid = index === 1 || index === 3;
    return {
      row: index + 1,
      status: invalid ? "error" : "valid",
      values: {
        code: row.order_code,
        amount: row.amount,
        date: row.date,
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
    };
  });

const COMMIT_RESULT: ImportResult = {
  ok: 2,
  skipped: 1,
  failed: 1,
  errors: [
    { row: 2, field: "amount", message: "Số tiền không hợp lệ" },
    { row: 4, field: "date", message: "Thiếu ngày đối soát" },
  ],
};

const defaultCommit: ImportCommit = async (): Promise<ImportResult> =>
  COMMIT_RESULT;

interface HarnessProps {
  allOrNothing?: boolean;
  parseFile?: ImportParseFile;
  suggestMapping?: (columns: string[]) => Record<string, string>;
  validateRows?: ImportValidateRows;
  onCommit?: ImportCommit;
  onClose?: () => void;
}

function Harness({
  allOrNothing = true,
  parseFile,
  suggestMapping,
  validateRows,
  onCommit,
  onClose,
}: HarnessProps) {
  const [file, setFile] = useState<File | null>(null);

  return (
    <ImportWizard
      file={file}
      onFileChange={setFile}
      parseFile={parseFile ?? defaultParse}
      targetFields={TARGET_FIELDS}
      suggestMapping={suggestMapping ?? (() => SUGGESTED)}
      validateRows={validateRows ?? defaultValidate}
      onCommit={onCommit ?? defaultCommit}
      downloadTemplate={() => undefined}
      downloadErrors={() => undefined}
      allOrNothing={allOrNothing}
      fileLabels={FILE_LABELS}
      labels={LABELS}
      onClose={onClose ?? (() => undefined)}
      accept=".csv,.xlsx"
    />
  );
}

function nextButton(): HTMLButtonElement {
  return screen.getByRole("button", { name: LABELS.next }) as HTMLButtonElement;
}

async function pickFile(user: ReturnType<typeof userEvent.setup>) {
  await user.upload(
    screen.getByTestId("ui-file-upload-input"),
    new File(["ma,so-tien\n"], "doi-soat-cod.csv", { type: "text/csv" })
  );
  await waitFor(() => expect(nextButton().disabled).toBe(false));
}

async function goToMap(user: ReturnType<typeof userEvent.setup>) {
  await pickFile(user);
  await user.click(nextButton());
  await waitFor(() =>
    expect(
      screen.getByRole("button", { name: LABELS.autoMap })
    ).toBeTruthy()
  );
}

async function mapColumns(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByRole("button", { name: LABELS.autoMap }));
  await waitFor(() => expect(nextButton().disabled).toBe(false));
}

async function goToPreview(user: ReturnType<typeof userEvent.setup>) {
  await goToMap(user);
  await mapColumns(user);
  await user.click(nextButton());
  await waitFor(() =>
    expect(screen.getByText(/\d+ dòng hợp lệ/)).toBeTruthy()
  );
}

async function goToConfirm(user: ReturnType<typeof userEvent.setup>) {
  await goToPreview(user);
  await waitFor(() => expect(nextButton().disabled).toBe(false));
  await user.click(nextButton());
  await waitFor(() =>
    expect(
      screen.getByRole("button", { name: LABELS.commit })
    ).toBeTruthy()
  );
}

describe("ImportWizard", () => {
  it("keeps the file and mapping when going back", async () => {
    const user = userEvent.setup();
    const parseFile = vi.fn(defaultParse);
    render(<Harness parseFile={parseFile} />);

    await goToPreview(user);
    expect(screen.getByText("2 dòng hợp lệ · 2 dòng lỗi")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: LABELS.back }));
    // Mapping is kept: Tiếp is enabled without pressing Tự động ghép again.
    expect(nextButton().disabled).toBe(false);

    await user.click(screen.getByRole("button", { name: LABELS.back }));
    expect(screen.getByText("doi-soat-cod.csv")).toBeTruthy();
    expect(parseFile).toHaveBeenCalledTimes(1);
  });

  it("lists every row error and blocks Tiếp under all-or-nothing", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    await goToPreview(user);

    expect(screen.getByText("2 dòng hợp lệ · 2 dòng lỗi")).toBeTruthy();
    expect(
      screen.getByText("Dòng 2 · amount · Số tiền không hợp lệ")
    ).toBeTruthy();
    expect(
      screen.getByText("Dòng 4 · date · Thiếu ngày đối soát")
    ).toBeTruthy();
    expect(
      screen.getByText("Có 2 dòng lỗi — chưa ghi dòng nào.")
    ).toBeTruthy();
    expect(nextButton().disabled).toBe(true);
    expect(nextButton().getAttribute("aria-describedby")).toBeTruthy();
  });

  it("commits once on a double click and splits success / skipped / failed", async () => {
    const user = userEvent.setup();
    let resolveCommit: ((result: ImportResult) => void) | undefined;
    const onCommit = vi.fn(
      () =>
        new Promise<ImportResult>((resolve) => {
          resolveCommit = resolve;
        })
    );
    const onClose = vi.fn();
    render(<Harness allOrNothing={false} onCommit={onCommit} onClose={onClose} />);

    await goToConfirm(user);

    const commit = screen.getByRole("button", {
      name: LABELS.commit,
    }) as HTMLButtonElement;
    await user.click(commit);
    await user.click(commit);

    expect(onCommit).toHaveBeenCalledTimes(1);
    resolveCommit?.(COMMIT_RESULT);

    await waitFor(() =>
      expect(screen.getByText("2 thành công")).toBeTruthy()
    );
    expect(screen.getByText("1 bỏ qua")).toBeTruthy();
    expect(screen.getByText("1 lỗi")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: LABELS.close }));
    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it("shows the parse failure and keeps Tiếp disabled", async () => {
    const user = userEvent.setup();
    const parseFile: ImportParseFile = async () => {
      throw new Error("Tệp không đọc được");
    };
    render(<Harness parseFile={parseFile} />);

    await user.upload(
      screen.getByTestId("ui-file-upload-input"),
      new File(["x"], "hong.csv", { type: "text/csv" })
    );

    expect(await screen.findByText("Tệp không đọc được")).toBeTruthy();
    expect(nextButton().disabled).toBe(true);
  });

  it("blocks Tiếp with a reason while required fields are unmapped", async () => {
    const user = userEvent.setup();
    render(<Harness suggestMapping={() => ({ code: "order_code" })} />);

    await goToMap(user);

    expect(screen.getByText(LABELS.requiredUnmapped)).toBeTruthy();
    expect(nextButton().disabled).toBe(true);
  });

  it("calls onClose from the ghost cancel action", async () => {
    const user = userEvent.setup();
    const onClose = vi.fn();
    render(<Harness onClose={onClose} />);

    await user.click(screen.getByRole("button", { name: LABELS.cancel }));
    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it("requires parseFile, validateRows, onCommit and labels at the type level", () => {
    // @ts-expect-error — ImportWizard.parseFile is required (BR-37)
    const noParse = <ImportWizard labels={LABELS} fileLabels={FILE_LABELS} targetFields={TARGET_FIELDS} validateRows={defaultValidate} onCommit={defaultCommit} />;
    // @ts-expect-error — ImportWizard.validateRows is required (BR-37)
    const noValidate = <ImportWizard labels={LABELS} fileLabels={FILE_LABELS} targetFields={TARGET_FIELDS} parseFile={defaultParse} onCommit={defaultCommit} />;
    // @ts-expect-error — ImportWizard.onCommit is required (BR-37)
    const noCommit = <ImportWizard labels={LABELS} fileLabels={FILE_LABELS} targetFields={TARGET_FIELDS} parseFile={defaultParse} validateRows={defaultValidate} />;
    // @ts-expect-error — ImportWizard.labels is required (BR-37)
    const noLabels = <ImportWizard fileLabels={FILE_LABELS} targetFields={TARGET_FIELDS} parseFile={defaultParse} validateRows={defaultValidate} onCommit={defaultCommit} />;
    expect(noParse).toBeTruthy();
    expect(noValidate).toBeTruthy();
    expect(noCommit).toBeTruthy();
    expect(noLabels).toBeTruthy();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const user = userEvent.setup();
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(<Harness />);
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const dark = render(<Harness />);
    await goToPreview(user);
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});

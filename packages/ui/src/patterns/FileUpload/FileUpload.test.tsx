import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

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
  initial = [],
  onChange,
  ...rest
}: { initial?: UploadFile[]; onChange?: (files: UploadFile[]) => void } & Partial<
  Omit<FileUploadProps, "value" | "onChange" | "labels">
>) {
  const [files, setFiles] = useState<UploadFile[]>(initial);
  return (
    <FileUpload
      labels={LABELS}
      {...rest}
      value={files}
      onChange={(next) => {
        setFiles(next);
        onChange?.(next);
      }}
    />
  );
}

function fileInput(): HTMLInputElement {
  return screen.getByTestId("ui-file-upload-input") as HTMLInputElement;
}

function lastFiles(onChange: (files: UploadFile[]) => void): UploadFile[] {
  const calls = (onChange as unknown as { mock: { calls: [UploadFile[]][] } })
    .mock.calls;
  const last = calls[calls.length - 1];
  return last ? last[0] : [];
}

describe("FileUpload", () => {
  it("selects a file without uploading when no uploader is provided", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(<Harness onChange={onChange} />);

    const file = new File(["1234567890"], "ao-thun.png", {
      type: "image/png",
    });
    await user.upload(fileInput(), file);

    const files = lastFiles(onChange);
    expect(files).toHaveLength(1);
    expect(files[0]).toMatchObject({
      name: "ao-thun.png",
      size: 10,
      type: "image/png",
      status: "idle",
    });
    expect(screen.getByText(LABELS.selected as string)).toBeTruthy();
  });

  it("rejects a wrong file type per file and keeps the valid file", () => {
    const onChange = vi.fn();
    render(
      <Harness
        accept="image/png"
        multiple
        maxFiles={5}
        onChange={onChange}
      />
    );

    const bad = new File(["x"], "chung-tu.pdf", { type: "application/pdf" });
    const good = new File(["y"], "anh.png", { type: "image/png" });
    // `user.upload` filters against the `accept` attribute, so dispatch the
    // change directly to exercise the component's own per-file validation.
    fireEvent.change(fileInput(), { target: { files: [bad, good] } });

    const files = lastFiles(onChange);
    expect(files).toHaveLength(2);
    expect(files.find((file) => file.name === "anh.png")?.status).toBe("idle");
    const rejected = files.find((file) => file.name === "chung-tu.pdf");
    expect(rejected?.status).toBe("error");
    expect(rejected?.error).toBe(LABELS.wrongType("chung-tu.pdf"));
  });

  it("rejects a file that exceeds maxSizeBytes", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(<Harness maxSizeBytes={5} onChange={onChange} />);

    const tooBig = new File(["1234567890"], "lon.png", { type: "image/png" });
    await user.upload(fileInput(), tooBig);

    const [entry] = lastFiles(onChange);
    expect(entry?.status).toBe("error");
    expect(entry?.error).toBe(LABELS.tooLarge("lon.png", "5 B"));
  });

  it("rejects files beyond maxFiles without dropping the accepted one", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(<Harness multiple maxFiles={1} onChange={onChange} />);

    const first = new File(["a"], "mot.png", { type: "image/png" });
    const second = new File(["b"], "hai.png", { type: "image/png" });
    await user.upload(fileInput(), [first, second]);

    const files = lastFiles(onChange);
    expect(files.find((file) => file.name === "mot.png")?.status).toBe("idle");
    expect(files.find((file) => file.name === "hai.png")?.error).toBe(
      LABELS.tooMany(1)
    );
  });

  it("uploads with progress and marks the file done", async () => {
    let progress: ((percent: number) => void) | undefined;
    let resolveUpload: ((value: UploadFile) => void) | undefined;
    const upload = vi.fn(
      (_file: File, context: { onProgress: (percent: number) => void }) => {
        progress = context.onProgress;
        return new Promise<UploadFile>((resolve) => {
          resolveUpload = resolve;
        });
      }
    );
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(<Harness upload={upload} onChange={onChange} />);

    const file = new File(["1234567890"], "tai-len.png", {
      type: "image/png",
    });
    await user.upload(fileInput(), file);

    await waitFor(() =>
      expect(
        lastFiles(onChange).find((entry) => entry.status === "uploading")
      ).toBeTruthy()
    );

    act(() => progress?.(42));
    await waitFor(() =>
      expect(
        lastFiles(onChange).find((entry) => entry.progress === 42)
      ).toBeTruthy()
    );

    act(() =>
      resolveUpload?.({
        id: "server",
        name: "tai-len.png",
        size: 10,
        type: "image/png",
        status: "done",
        url: "https://example.test/tai-len.png",
      })
    );

    await waitFor(() =>
      expect(lastFiles(onChange)[0]?.status).toBe("done")
    );
    expect(screen.getByText(LABELS.done as string)).toBeTruthy();
  });

  it("shows the failure and retries the file", async () => {
    const upload = vi
      .fn()
      .mockRejectedValueOnce(new Error("network"))
      .mockResolvedValueOnce({
        id: "server",
        name: "thu-lai.png",
        size: 10,
        type: "image/png",
        status: "done",
      });
    const user = userEvent.setup();
    render(<Harness upload={upload} />);

    const file = new File(["1234567890"], "thu-lai.png", {
      type: "image/png",
    });
    await user.upload(fileInput(), file);

    expect(await screen.findByText(LABELS.failed)).toBeTruthy();
    const retry = screen.getByRole("button", {
      name: LABELS.retry("thu-lai.png"),
    });
    await user.click(retry);

    await waitFor(() => expect(upload).toHaveBeenCalledTimes(2));
    expect(await screen.findByText(LABELS.done as string)).toBeTruthy();
  });

  it("removes the focused file row with Delete", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(
      <Harness
        initial={[
          {
            id: "f1",
            name: "xoa-toi.png",
            size: 10,
            type: "image/png",
            status: "idle",
          },
        ]}
        onChange={onChange}
      />
    );

    const remove = screen.getByRole("button", {
      name: LABELS.remove("xoa-toi.png"),
    });
    remove.focus();
    await user.keyboard("{Delete}");

    expect(lastFiles(onChange)).toHaveLength(0);
  });

  it("opens the picker from the browse control and exposes a polite live region", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    const input = fileInput();
    const click = vi.spyOn(input, "click");
    await user.click(screen.getByRole("button", { name: LABELS.browse }));
    expect(click).toHaveBeenCalled();

    const live = screen.getByRole("status");
    expect(live.getAttribute("aria-live")).toBe("polite");
  });

  it("marks the dropzone disabled and ignores a drop when disabled", () => {
    const onChange = vi.fn();
    render(<Harness disabled onChange={onChange} />);

    expect(fileInput().disabled).toBe(true);
    const dropzone = screen
      .getByText(LABELS.dropzone)
      .closest("label") as HTMLLabelElement;
    fireEvent.drop(dropzone, {
      dataTransfer: {
        files: [new File(["a"], "a.png", { type: "image/png" })],
      },
    });
    expect(onChange).not.toHaveBeenCalled();
  });

  it("requires labels at the type level", () => {
    // @ts-expect-error — FileUpload.labels is required (BR-37)
    const missingLabels = <FileUpload value={[]} onChange={() => undefined} />;
    expect(missingLabels).toBeTruthy();
  });

  it("has no axe violations in the light and dark themes", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(
      <Harness
        initial={[
          {
            id: "f1",
            name: "anh.png",
            size: 10,
            type: "image/png",
            status: "error",
            error: LABELS.wrongType("anh.png"),
          },
        ]}
      />
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const dark = render(<Harness />);
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});

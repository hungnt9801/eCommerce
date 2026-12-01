import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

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

const IMAGES: GalleryImage[] = [
  { id: "g1", src: "https://example.test/1.png", alt: "Một", isCover: true },
  { id: "g2", src: "https://example.test/2.png", alt: "Hai" },
  { id: "g3", src: "https://example.test/3.png", alt: "Ba" },
];

function Harness({
  initial = IMAGES,
  onChange,
  ...rest
}: { initial?: GalleryImage[]; onChange?: (images: GalleryImage[]) => void } & Partial<
  Omit<ImageGalleryProps, "images" | "onChange" | "labels">
>) {
  const [images, setImages] = useState<GalleryImage[]>(initial);
  return (
    <ImageGallery
      labels={LABELS}
      {...rest}
      images={images}
      onChange={(next) => {
        setImages(next);
        onChange?.(next);
      }}
    />
  );
}

function altValues(): string[] {
  return screen
    .getAllByRole("textbox")
    .map((input) => (input as HTMLInputElement).value);
}

describe("ImageGallery", () => {
  it("renders images in order with index and cover badges", () => {
    render(<Harness />);

    expect(screen.getAllByRole("listitem")).toHaveLength(3);
    expect(screen.getByText("1")).toBeTruthy();
    expect(screen.getByText(LABELS.cover)).toBeTruthy();
    expect(altValues()).toEqual(["Một", "Hai", "Ba"]);
  });

  it("reorders with Alt+ArrowRight and keeps focus on the moved image's button", async () => {
    const onChange = vi.fn();
    render(<Harness onChange={onChange} />);

    const moveRight = screen.getByRole("button", {
      name: LABELS.moveRight(1),
    });
    moveRight.focus();
    fireEvent.keyDown(moveRight, { key: "ArrowRight", altKey: true });

    await waitFor(() => expect(altValues()).toEqual(["Hai", "Một", "Ba"]));
    const moved = screen.getByRole("button", { name: LABELS.moveRight(2) });
    await waitFor(() => expect(document.activeElement).toBe(moved));
  });

  it("disables moving left on the first image and right on the last", () => {
    render(<Harness initial={IMAGES.slice(0, 2)} />);

    expect(
      (screen.getByRole("button", {
        name: LABELS.moveLeft(1),
      }) as HTMLButtonElement).disabled
    ).toBe(true);
    expect(
      (screen.getByRole("button", {
        name: LABELS.moveRight(2),
      }) as HTMLButtonElement).disabled
    ).toBe(true);
  });

  it("sets the cover through onSetCover", async () => {
    const onSetCover = vi.fn();
    const user = userEvent.setup();
    render(<Harness onSetCover={onSetCover} />);

    const buttons = screen.getAllByRole("button", {
      name: LABELS.setCover,
    });
    await user.click(buttons[0] as HTMLElement);

    expect(onSetCover).toHaveBeenCalledWith("g2");
  });

  it("asks for confirmation before removing and calls onRemove", async () => {
    const onRemove = vi.fn();
    const user = userEvent.setup();
    render(<Harness onRemove={onRemove} />);

    await user.click(
      screen.getByRole("button", { name: LABELS.remove(2) })
    );
    const dialog = await screen.findByRole("alertdialog");
    expect(screen.getByText(LABELS.removeDescription)).toBeTruthy();
    await user.click(
      screen.getByRole("button", { name: LABELS.confirm, hidden: false })
    );

    expect(onRemove).toHaveBeenCalledWith("g2");
    expect(dialog).toBeTruthy();
  });

  it("edits the alt text through onChange", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(<Harness onChange={onChange} />);

    const first = screen.getAllByRole("textbox")[0] as HTMLInputElement;
    await user.clear(first);
    await user.type(first, "Mặt trước");

    const calls = onChange.mock.calls as unknown as [GalleryImage[]][];
    const last = calls[calls.length - 1]?.[0] ?? [];
    expect(last.find((image) => image.id === "g1")?.alt).toBe("Mặt trước");
  });

  it("opens the preview dialog and closes it with Escape", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    await user.click(screen.getByRole("button", { name: `${LABELS.alt} 1` }));
    const dialog = await screen.findByRole("dialog");
    expect(
      screen.getByRole("img", { name: "Một" }).getAttribute("src")
    ).toBe("https://example.test/1.png");

    await user.keyboard("{Escape}");
    await waitFor(() => expect(dialog.isConnected).toBe(false));
  });

  it("renders the empty state with the add action", async () => {
    const onAdd = vi.fn();
    const user = userEvent.setup();
    render(<Harness initial={[]} onAdd={onAdd} />);

    expect(screen.getByText(LABELS.empty)).toBeTruthy();
    await user.click(screen.getByRole("button", { name: LABELS.add }));
    expect(onAdd).toHaveBeenCalled();
  });

  it("hides write actions in readOnly but keeps the preview", () => {
    render(<Harness readOnly />);

    expect(
      screen.queryByRole("button", { name: LABELS.moveRight(1) })
    ).toBeNull();
    expect(
      screen.queryByRole("button", { name: LABELS.remove(1) })
    ).toBeNull();
    expect(screen.queryAllByRole("textbox")).toHaveLength(0);
    expect(
      screen.getByRole("button", { name: `${LABELS.alt} 1` })
    ).toBeTruthy();
  });

  it("requires labels and the image alt at the type level", () => {
    // @ts-expect-error — ImageGallery.labels is required (BR-37)
    const missingLabels = <ImageGallery images={[]} onChange={() => undefined} />;
    // @ts-expect-error — GalleryImage.alt is required
    const missingAlt = <ImageGallery images={[{ id: "a", src: "x" }]} onChange={() => undefined} labels={LABELS} />;
    expect([missingLabels, missingAlt]).toHaveLength(2);
  });

  it("has no axe violations in the light and dark themes", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(<Harness />);
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const dark = render(<Harness />);
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});

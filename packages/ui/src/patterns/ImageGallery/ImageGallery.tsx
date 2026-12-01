"use client";

import {
  forwardRef,
  useEffect,
  useId,
  useRef,
  useState,
  type HTMLAttributes,
  type KeyboardEvent,
} from "react";

import { cn } from "../../lib/cn";
import { Badge } from "../../primitives/Badge/Badge";
import { Button } from "../../primitives/Button/Button";
import { Dialog } from "../../primitives/Dialog/Dialog";
import { IconButton } from "../../primitives/IconButton/IconButton";
import { Input } from "../../primitives/Input/Input";
import { Label } from "../../primitives/Label/Label";
import { ConfirmDialog } from "../ConfirmDialog/ConfirmDialog";
import { EmptyState } from "../EmptyState/EmptyState";
import "./ImageGallery.css";

/** One image in the ordered gallery. `alt` is required at the type level. */
export interface GalleryImage {
  id: string;
  src: string;
  alt: string;
  isCover?: boolean;
}

/** Required display strings (`D-353`); the package holds no wording. */
export interface ImageGalleryLabels {
  empty: string;
  add: string;
  cover: string;
  setCover: string;
  moveLeft: (position: number) => string;
  moveRight: (position: number) => string;
  remove: (position: number) => string;
  alt: string;
  removeTitle: string;
  removeDescription: string;
  confirm: string;
  cancel: string;
  /** Close button of the preview dialog. */
  close: string;
}

export interface ImageGalleryProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange"> {
  /** Ordered images; index 0 is what the grid shows first. */
  images: GalleryImage[];
  /** Emitted on reorder, alt edit, cover and remove (fallback paths). */
  onChange: (images: GalleryImage[]) => void;
  /** Optional override for the cover change; otherwise `onChange` is used. */
  onSetCover?: (id: string) => void;
  /** Optional override for removal; otherwise `onChange` is used. */
  onRemove?: (id: string) => void;
  /** Required labels (`D-353`). */
  labels: ImageGalleryLabels;
  /** Hides every write action but keeps the preview. */
  readOnly?: boolean;
  /** Shows the `alt` text field per image (default true). */
  editableAlt?: boolean;
  /** Maximum number of images; the add action hides at the cap. */
  maxImages?: number;
  /** Called by the add button; the app opens `FileUpload` or a picker. */
  onAdd?: () => void;
}

type MoveDirection = "left" | "right";

function ChevronLeftIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M10 3L5 8L10 13"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function ChevronRightIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M6 3L11 8L6 13"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function TrashIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M3 4.5H13M6.5 2.5H9.5M5 4.5L5.5 13H10.5L11 4.5M6.75 6.5V11M9.25 6.5V11"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function CoverIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M8 2.5L9.6 6L13.5 6.4L10.6 8.9L11.5 12.8L8 10.8L4.5 12.8L5.4 8.9L2.5 6.4L6.4 6L8 2.5Z"
        stroke="currentColor"
        strokeWidth="1.2"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function ImageIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true" focusable="false">
      <rect
        x="3"
        y="4"
        width="18"
        height="16"
        rx="2"
        stroke="currentColor"
        strokeWidth="1.4"
      />
      <circle cx="8.5" cy="9.5" r="1.5" fill="currentColor" />
      <path
        d="M4 17L9 12L13 16L16 13L20 17"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function moveItem(
  images: GalleryImage[],
  from: number,
  to: number
): GalleryImage[] | null {
  const next = [...images];
  const moved = next[from];
  const displaced = next[to];
  if (!moved || !displaced) return null;
  next[from] = displaced;
  next[to] = moved;
  return next;
}

/**
 * Ordered image grid with cover, reorder and preview (06 §3.5.2/§6.4). Reorder
 * is keyboard-driven (`Alt+ArrowLeft/Right`) with focus kept on the moved
 * image; the mouse reorder buttons are the visible equivalent. Removal asks for
 * confirmation. The package never uploads, deletes server files or drags.
 */
export const ImageGallery = forwardRef<HTMLDivElement, ImageGalleryProps>(
  function ImageGallery(
    {
      images,
      onChange,
      onSetCover,
      onRemove,
      labels,
      readOnly = false,
      editableAlt = true,
      maxImages,
      onAdd,
      className,
      ...rest
    },
    ref
  ) {
    const baseId = useId();
    const [previewId, setPreviewId] = useState<string | null>(null);
    const [confirmId, setConfirmId] = useState<string | null>(null);
    const actionRefs = useRef<Map<string, HTMLButtonElement | null>>(
      new Map()
    );
    const pendingFocusRef = useRef<{
      id: string;
      dir: MoveDirection;
    } | null>(null);

    const preview = images.find((image) => image.id === previewId) ?? null;
    const confirmImage =
      images.find((image) => image.id === confirmId) ?? null;

    // Keep focus on the moved image's same-direction button, falling back to
    // the opposite button when the item reached an edge (one is disabled).
    useEffect(() => {
      const pending = pendingFocusRef.current;
      if (!pending) return;
      pendingFocusRef.current = null;
      const direct = actionRefs.current.get(`${pending.id}:${pending.dir}`);
      if (direct && !direct.disabled) {
        direct.focus();
        return;
      }
      const opposite = pending.dir === "right" ? "left" : "right";
      actionRefs.current.get(`${pending.id}:${opposite}`)?.focus();
    }, [images]);

    const move = (from: number, to: number, dir: MoveDirection) => {
      if (readOnly) return;
      const moved = images[from];
      if (!moved) return;
      const next = moveItem(images, from, to);
      if (!next) return;
      pendingFocusRef.current = { id: moved.id, dir };
      onChange(next);
    };

    const handleKeyDown = (
      event: KeyboardEvent<HTMLButtonElement>,
      index: number
    ) => {
      if (readOnly || !event.altKey) return;
      if (event.key === "ArrowLeft" && index > 0) {
        event.preventDefault();
        move(index, index - 1, "left");
      } else if (event.key === "ArrowRight" && index < images.length - 1) {
        event.preventDefault();
        move(index, index + 1, "right");
      }
    };

    const setCover = (id: string) => {
      if (readOnly) return;
      if (onSetCover) {
        onSetCover(id);
        return;
      }
      onChange(
        images.map((image) => ({ ...image, isCover: image.id === id }))
      );
    };

    const updateAlt = (id: string, alt: string) => {
      onChange(
        images.map((image) => (image.id === id ? { ...image, alt } : image))
      );
    };

    const remove = (id: string) => {
      if (readOnly) return;
      if (onRemove) {
        onRemove(id);
        return;
      }
      onChange(images.filter((image) => image.id !== id));
    };

    const atCap = maxImages !== undefined && images.length >= maxImages;
    const canAdd = !readOnly && Boolean(onAdd) && !atCap;

    if (images.length === 0) {
      return (
        <div ref={ref} className={cn("ui-image-gallery", className)} {...rest}>
          <EmptyState
            title={labels.empty}
            icon={<ImageIcon />}
            action={
              canAdd ? (
                <Button variant="secondary" onClick={onAdd}>
                  {labels.add}
                </Button>
              ) : undefined
            }
          />
        </div>
      );
    }

    return (
      <div ref={ref} className={cn("ui-image-gallery", className)} {...rest}>
        <ul className="ui-image-gallery__grid">
          {images.map((image, index) => {
            const isFirst = index === 0;
            const isLast = index === images.length - 1;
            const position = index + 1;
            const altId = `${baseId}-alt-${image.id}`;
            return (
              <li key={image.id} className="ui-image-gallery__item">
                <div className="ui-image-gallery__media">
                  <button
                    type="button"
                    className="ui-image-gallery__preview"
                    aria-label={`${labels.alt} ${position}`}
                    onClick={() => setPreviewId(image.id)}
                    onKeyDown={(event) => handleKeyDown(event, index)}
                  >
                    <img
                      src={image.src}
                      alt=""
                      className="ui-image-gallery__thumb"
                    />
                  </button>
                  <div className="ui-image-gallery__badges">
                    <Badge tone="neutral" size="sm">
                      {position}
                    </Badge>
                    {image.isCover ? (
                      <Badge tone="primary" size="sm">
                        {labels.cover}
                      </Badge>
                    ) : null}
                  </div>
                </div>

                {!readOnly ? (
                  <div className="ui-image-gallery__actions">
                    <IconButton
                      ref={(node) => {
                        actionRefs.current.set(`${image.id}:left`, node);
                      }}
                      aria-label={labels.moveLeft(position)}
                      variant="ghost"
                      size="sm"
                      disabled={isFirst}
                      onClick={() => move(index, index - 1, "left")}
                      onKeyDown={(event) => handleKeyDown(event, index)}
                    >
                      <ChevronLeftIcon />
                    </IconButton>
                    <IconButton
                      ref={(node) => {
                        actionRefs.current.set(`${image.id}:right`, node);
                      }}
                      aria-label={labels.moveRight(position)}
                      variant="ghost"
                      size="sm"
                      disabled={isLast}
                      onClick={() => move(index, index + 1, "right")}
                      onKeyDown={(event) => handleKeyDown(event, index)}
                    >
                      <ChevronRightIcon />
                    </IconButton>
                    {!image.isCover ? (
                      <IconButton
                        aria-label={labels.setCover}
                        variant="ghost"
                        size="sm"
                        onClick={() => setCover(image.id)}
                      >
                        <CoverIcon />
                      </IconButton>
                    ) : null}
                    <IconButton
                      aria-label={labels.remove(position)}
                      variant="ghost"
                      size="sm"
                      onClick={() => setConfirmId(image.id)}
                    >
                      <TrashIcon />
                    </IconButton>
                  </div>
                ) : null}

                {editableAlt && !readOnly ? (
                  <div className="ui-image-gallery__alt">
                    <Label htmlFor={altId}>{labels.alt}</Label>
                    <Input
                      id={altId}
                      value={image.alt}
                      onChange={(event) =>
                        updateAlt(image.id, event.target.value)
                      }
                    />
                  </div>
                ) : null}
              </li>
            );
          })}
        </ul>

        {canAdd ? (
          <div className="ui-image-gallery__add">
            <Button variant="secondary" onClick={onAdd}>
              {labels.add}
            </Button>
          </div>
        ) : null}

        <Dialog
          open={preview !== null}
          onOpenChange={(open) => {
            if (!open) setPreviewId(null);
          }}
          title={preview?.alt || labels.alt}
          labels={{ close: labels.close }}
          size="lg"
        >
          {preview ? (
            <img
              src={preview.src}
              alt={preview.alt}
              className="ui-image-gallery__preview-img"
            />
          ) : null}
        </Dialog>

        <ConfirmDialog
          open={confirmImage !== null}
          onOpenChange={(open) => {
            if (!open) setConfirmId(null);
          }}
          title={labels.removeTitle}
          description={labels.removeDescription}
          labels={{ confirm: labels.confirm, cancel: labels.cancel }}
          onConfirm={() => {
            if (confirmImage) remove(confirmImage.id);
          }}
        />
      </div>
    );
  }
);

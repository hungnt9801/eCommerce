import { forwardRef, type ComponentPropsWithoutRef } from "react";
import { Avatar as RadixAvatar } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Avatar.css";

type AvatarRootProps = ComponentPropsWithoutRef<typeof RadixAvatar.Root>;

interface AvatarBaseProps extends Omit<AvatarRootProps, "children"> {
  /** One or two characters shown when the image is missing or fails. */
  fallback: string;
  /** Visual size: sm 24 / md 32 / lg 40. */
  size?: "sm" | "md" | "lg";
}

/**
 * Avatar on Radix. `alt` is required at the type level whenever an image `src`
 * is supplied, so an image avatar cannot ship without a text alternative. The
 * fallback is the initials (typically two characters) for screen-reader-free
 * decoration when the name is already printed next to it.
 */
export type AvatarProps = AvatarBaseProps &
  ({ src: string; alt: string } | { src?: never; alt?: never });

export const Avatar = forwardRef<HTMLSpanElement, AvatarProps>(function Avatar(
  props,
  ref
) {
  const { className, src, alt, fallback, size = "md", ...rest } = props;

  return (
    <RadixAvatar.Root
      ref={ref}
      className={cn("ui-avatar", `ui-avatar--${size}`, className)}
      {...rest}
    >
      {src ? (
        <RadixAvatar.Image className="ui-avatar__image" src={src} alt={alt} />
      ) : null}
      <RadixAvatar.Fallback className="ui-avatar__fallback">
        {fallback}
      </RadixAvatar.Fallback>
    </RadixAvatar.Root>
  );
});

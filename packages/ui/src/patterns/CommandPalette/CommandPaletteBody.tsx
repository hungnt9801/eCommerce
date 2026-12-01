"use client";

import { useEffect, useRef } from "react";
import { Command } from "cmdk";

import { Kbd } from "../../primitives/Kbd/Kbd";
import type {
  CommandPaletteGroup,
  CommandPaletteLabels,
} from "./CommandPalette";

/**
 * Code-split body of `CommandPalette` (`07` §3.4). Loaded through
 * `React.lazy` from the eager shell; never re-exported from `src/index.ts`
 * (a static re-export would pull `cmdk` back into the barrel chunk, BR-16).
 */

export interface CommandPaletteBodyProps {
  groups: CommandPaletteGroup[];
  labels: CommandPaletteLabels;
  /** `onSelect` + close, wrapped by the eager shell. */
  onSelect: (id: string) => void;
}

export default function CommandPaletteBody({
  groups,
  labels,
  onSelect,
}: CommandPaletteBodyProps) {
  const inputRef = useRef<HTMLInputElement | null>(null);

  // Focus imperatively instead of the `autoFocus` attribute: the attribute is
  // an accessibility lint error and cannot be opted out of at the type level
  // (same precedent as `BarcodeInput`). `07` §3.4 requires the input focused
  // when the palette opens.
  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  return (
    <>
      <Command
        className="ui-command-palette__command"
        label={labels.title}
        shouldFilter
        vimBindings={false}
      >
        <Command.Input
          ref={inputRef}
          className="ui-command-palette__input"
          placeholder={labels.placeholder}
        />
        <Command.List
          className="ui-command-palette__list"
          label={labels.title}
        >
          {groups.map((group) => {
            const groupLabel =
              labels.groupIds?.[group.heading] ?? group.heading;

            return (
              <Command.Group
                key={group.id}
                className="ui-command-palette__group"
              >
                <div
                  className="ui-command-palette__group-inner"
                  role="group"
                  aria-label={groupLabel}
                >
                  <div
                    className="ui-command-palette__group-heading"
                    aria-hidden="true"
                  >
                    {group.heading}
                  </div>
                  {group.items.map((item) => (
                    <Command.Item
                      key={item.id}
                      className="ui-command-palette__item"
                      value={`${item.id} ${item.label} ${item.keywords ?? ""}`.trim()}
                      disabled={item.disabled}
                      onSelect={() => onSelect(item.id)}
                    >
                      {item.icon ? (
                        <span
                          className="ui-command-palette__item-icon"
                          aria-hidden="true"
                        >
                          {item.icon}
                        </span>
                      ) : null}
                      <span className="ui-command-palette__item-label">
                        {item.label}
                      </span>
                    </Command.Item>
                  ))}
                </div>
              </Command.Group>
            );
          })}
          <Command.Empty className="ui-command-palette__empty">
            {labels.empty}
          </Command.Empty>
        </Command.List>
      </Command>
      {labels.hint ? (
        <div className="ui-command-palette__footer">
          <span className="ui-command-palette__hint">{labels.hint}</span>
          <span className="ui-command-palette__keys">
            <Kbd>↑</Kbd>
            <Kbd>↓</Kbd>
            <Kbd>Enter</Kbd>
            <Kbd>Esc</Kbd>
          </span>
        </div>
      ) : null}
    </>
  );
}

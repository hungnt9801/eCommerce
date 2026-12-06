"use client";

import {
  forwardRef,
  useMemo,
  useState,
  type ForwardedRef,
} from "react";

import { cn } from "../../lib/cn";
import { Button } from "../../primitives/Button/Button";
import { Input } from "../../primitives/Input/Input";
import { Popover } from "../../primitives/Popover/Popover";
import {
  TreeView,
  type TreeNode,
  type TreeViewLabels,
  type TreeViewProps,
} from "./TreeView";
import "./TreeView.css";

/**
 * `TreeSelect` (`UI-45`, BR-22/§3.14): a `TreeView` inside a `Popover`, never a
 * flat `Combobox` (a tree is not a listbox). The trigger summarises the value
 * through `labels.summary(n)` past `summaryLimit`, otherwise the placeholders
 * are joined; with nothing selected it shows `labels.placeholder`.
 *
 * The footer is `labels.clear` / `labels.confirm`: the draft selection is
 * applied on confirm. `Esc` and outside clicks close the popover and Radix
 * returns focus to the trigger. `modal` stays `false` by default so `Tab`
 * leaves the popover as §4.1 requires; set `modal` to trap focus instead.
 * Data still arrives via `nodes`/`loadChildren`; the pattern never fetches.
 */

export interface TreeSelectLabels extends TreeViewLabels {
  placeholder: string;
  summary: (count: number) => string;
  clear: string;
  confirm: string;
  search: string;
}

export interface TreeSelectProps
  extends Omit<
    TreeViewProps,
    "labels" | "selected" | "onSelectionChange" | "ariaLabel"
  > {
  /** Applied selection. */
  value: string[];
  onChange: (ids: string[]) => void;
  /** Above this count the trigger shows `labels.summary(n)`. */
  summaryLimit?: number;
  searchable?: boolean;
  /** Passed to the popover; defaults to `false` so `Tab` can leave (§4.1). */
  modal?: boolean;
  /** Accessible name for the tree and the popover dialog. */
  ariaLabel?: string;
  labels: TreeSelectLabels;
}

function filterTree(nodes: TreeNode[], query: string): TreeNode[] {
  const needle = query.trim().toLowerCase();
  if (!needle) return nodes;
  const out: TreeNode[] = [];
  for (const node of nodes) {
    if (node.label.toLowerCase().includes(needle)) {
      out.push(node);
      continue;
    }
    const children = node.children ? filterTree(node.children, query) : [];
    if (children.length > 0) out.push({ ...node, children });
  }
  return out;
}

function collectExpandable(nodes: TreeNode[], out: string[] = []): string[] {
  for (const node of nodes) {
    if ((node.children?.length ?? 0) > 0 || node.hasChildren) {
      out.push(node.id);
    }
    if (node.children) collectExpandable(node.children, out);
  }
  return out;
}

function collectLabels(nodes: TreeNode[], map = new Map<string, string>()) {
  for (const node of nodes) {
    map.set(node.id, node.label);
    if (node.children) collectLabels(node.children, map);
  }
  return map;
}

export const TreeSelect = forwardRef<HTMLDivElement, TreeSelectProps>(
  function TreeSelect(
    {
      nodes,
      value,
      onChange,
      summaryLimit = 2,
      searchable = false,
      modal = false,
      selectionMode = "single",
      checkable = false,
      loadChildren,
      loading = false,
      error = false,
      onRetry,
      defaultExpanded,
      onExpandedChange,
      expanded,
      ariaLabel,
      labels,
      className,
      ...rest
    },
    ref: ForwardedRef<HTMLDivElement>
  ) {
    const [open, setOpen] = useState(false);
    const [draft, setDraft] = useState<string[]>(value);
    const [query, setQuery] = useState("");

    const labelById = useMemo(() => collectLabels(nodes), [nodes]);
    const filtered = useMemo(() => filterTree(nodes, query), [nodes, query]);
    const filteredExpandable = useMemo(
      () => collectExpandable(filtered),
      [filtered]
    );

    const summaryText =
      value.length === 0
        ? labels.placeholder
        : value.length > summaryLimit
          ? labels.summary(value.length)
          : value.map((id) => labelById.get(id) ?? id).join(", ");

    const handleOpenChange = (next: boolean) => {
      setOpen(next);
      if (next) setDraft(value);
      else setQuery("");
    };

    const handleClear = () => {
      setDraft([]);
      onChange([]);
    };

    const handleConfirm = () => {
      onChange(draft);
      setOpen(false);
    };

    return (
      <div ref={ref} className={cn("ui-tree-select", className)} {...rest}>
        <Popover
          open={open}
          onOpenChange={handleOpenChange}
          modal={modal}
          aria-label={ariaLabel ?? labels.placeholder}
          trigger={
            <Button
              type="button"
              variant="secondary"
              className="ui-tree-select__trigger"
              data-placeholder={value.length === 0 ? "true" : undefined}
              aria-haspopup="dialog"
              iconEnd={<ChevronDownIcon />}
            >
              <span className="ui-tree-select__trigger-text">
                {summaryText}
              </span>
            </Button>
          }
        >
          <div className="ui-tree-select__panel">
            {searchable ? (
              <Input
                type="search"
                className="ui-tree-select__search"
                aria-label={labels.search}
                placeholder={labels.search}
                value={query}
                onChange={(event) => setQuery(event.target.value)}
              />
            ) : null}
            <div className="ui-tree-select__body">
              <TreeView
                key={query}
                nodes={filtered}
                selectionMode={selectionMode}
                checkable={checkable}
                selected={draft}
                onSelectionChange={setDraft}
                expanded={query ? undefined : expanded}
                defaultExpanded={
                  query ? filteredExpandable : defaultExpanded
                }
                onExpandedChange={onExpandedChange}
                loadChildren={loadChildren}
                loading={loading}
                error={error}
                onRetry={onRetry}
                ariaLabel={ariaLabel ?? labels.placeholder}
                labels={labels}
              />
            </div>
            <div className="ui-tree-select__footer">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={handleClear}
              >
                {labels.clear}
              </Button>
              <Button
                type="button"
                variant="primary"
                size="sm"
                onClick={handleConfirm}
              >
                {labels.confirm}
              </Button>
            </div>
          </div>
        </Popover>
      </div>
    );
  }
);

function ChevronDownIcon() {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 12 12"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M2.5 4.5 6 8l3.5-3.5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

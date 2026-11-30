"use client";

import {
  forwardRef,
  useEffect,
  useMemo,
  useRef,
  useState,
  type HTMLAttributes,
  type KeyboardEvent,
  type MouseEvent,
} from "react";

import { cn } from "../../lib/cn";
import { Button } from "../../primitives/Button/Button";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import { Spinner } from "../../primitives/Spinner/Spinner";
import "./TreeView.css";

/**
 * `TreeView` (`UI-45`, BR-22). An ARIA tree (`role="tree"` / `role="treeitem"`)
 * with `aria-level`, `aria-expanded`, and either `aria-selected` (single /
 * multiple) or `aria-checked` (`checkable`) — never both.
 *
 * Keyboard follows the §4.1 matrix: ArrowUp/Down walk the visible rows,
 * ArrowRight expands or enters a child, ArrowLeft collapses or returns to the
 * parent, Home/End jump, `*` opens siblings, typing runs typeahead, Enter/Space
 * select and Ctrl+Space removes a selection in multiple mode.
 *
 * Data comes from props only: `nodes` and an async `loadChildren`; the pattern
 * never fetches. Collapsed rows are not tabbable (roving `tabIndex`). The
 * trigger/fetch/URL/selection persistence belongs to the app.
 */

export interface TreeNode {
  id: string;
  label: string;
  children?: TreeNode[];
  disabled?: boolean;
  /** Async hint: children arrive through `loadChildren`, not `children`. */
  hasChildren?: boolean;
}

export type TreeSelectionMode = "none" | "single" | "multiple";

export interface TreeViewLabels {
  expand: (name: string) => string;
  collapse: (name: string) => string;
  loading: string;
  empty: string;
  error: string;
  retry: string;
}

export interface TreeViewProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange" | "defaultValue"> {
  nodes: TreeNode[];
  selectionMode?: TreeSelectionMode;
  /** Controlled selected ids. */
  selected?: string[];
  onSelectionChange?: (ids: string[]) => void;
  /** Controlled expanded ids. */
  expanded?: string[];
  /** Uncontrolled initial expanded ids; defaults to every root with children. */
  defaultExpanded?: string[];
  onExpandedChange?: (ids: string[]) => void;
  /** `aria-checked` rows with a visual checkbox instead of `aria-selected`. */
  checkable?: boolean;
  loadChildren?: (id: string) => Promise<TreeNode[]>;
  loading?: boolean;
  error?: boolean;
  onRetry?: () => void;
  /** Accessible name of the `role="tree"` element. */
  ariaLabel?: string;
  labels: TreeViewLabels;
}

interface FlatNode {
  node: TreeNode;
  level: number;
  parentId?: string;
}

function childrenOf(
  node: TreeNode,
  loaded: Record<string, TreeNode[]>
): TreeNode[] {
  return node.children ?? loaded[node.id] ?? [];
}

function hasChildrenOf(
  node: TreeNode,
  loaded: Record<string, TreeNode[]>
): boolean {
  return childrenOf(node, loaded).length > 0 || node.hasChildren === true;
}

function defaultExpandedIds(nodes: TreeNode[]): string[] {
  return nodes
    .filter((node) => hasChildrenOf(node, {}))
    .map((node) => node.id);
}

function collectNodes(
  nodes: TreeNode[],
  loaded: Record<string, TreeNode[]>,
  map: Map<string, TreeNode> = new Map()
): Map<string, TreeNode> {
  for (const node of nodes) {
    map.set(node.id, node);
    const children = childrenOf(node, loaded);
    if (children.length > 0) collectNodes(children, loaded, map);
  }
  return map;
}

function isPrintableKey(event: KeyboardEvent<HTMLLIElement>): boolean {
  return (
    event.key.length === 1 &&
    !event.ctrlKey &&
    !event.metaKey &&
    !event.altKey
  );
}

export const TreeView = forwardRef<HTMLDivElement, TreeViewProps>(
  function TreeView(
    {
      nodes,
      selectionMode = "single",
      selected,
      onSelectionChange,
      expanded,
      defaultExpanded,
      onExpandedChange,
      checkable = false,
      loadChildren,
      loading = false,
      error = false,
      onRetry,
      ariaLabel,
      labels,
      className,
      ...rest
    },
    ref
  ) {
    const selectionControlled = selected !== undefined;
    const [internalSelected, setInternalSelected] = useState<string[]>([]);
    const selectedIds = selected ?? internalSelected;

    const expansionControlled = expanded !== undefined;
    const [internalExpanded, setInternalExpanded] = useState<string[]>(() =>
      defaultExpanded ?? defaultExpandedIds(nodes)
    );
    const expandedIds = expanded ?? internalExpanded;
    const expandedSet = useMemo(() => new Set(expandedIds), [expandedIds]);
    const selectedSet = useMemo(() => new Set(selectedIds), [selectedIds]);

    const [loadedChildren, setLoadedChildren] = useState<
      Record<string, TreeNode[]>
    >({});
    const [loadingIds, setLoadingIds] = useState<string[]>([]);
    const requestedRef = useRef(new Set<string>());

    const [focusedId, setFocusedId] = useState<string | undefined>(undefined);
    const itemRefs = useRef(new Map<string, HTMLLIElement>());
    const pendingFocusRef = useRef<string | null>(null);
    const [focusTick, setFocusTick] = useState(0);
    const typeaheadBufferRef = useRef("");
    const typeaheadTimerRef = useRef<number | undefined>(undefined);

    const effectiveMode: TreeSelectionMode = checkable
      ? "multiple"
      : selectionMode;

    const flat = useMemo(() => {
      const out: FlatNode[] = [];
      const walk = (list: TreeNode[], level: number, parentId?: string) => {
        for (const node of list) {
          out.push({ node, level, parentId });
          if (expandedSet.has(node.id)) {
            const children = childrenOf(node, loadedChildren);
            if (children.length > 0) walk(children, level + 1, node.id);
          }
        }
      };
      walk(nodes, 1);
      return out;
    }, [nodes, expandedSet, loadedChildren]);

    const indexById = useMemo(() => {
      const map = new Map<string, number>();
      flat.forEach((item, index) => map.set(item.node.id, index));
      return map;
    }, [flat]);

    const allNodes = useMemo(
      () => collectNodes(nodes, loadedChildren),
      [nodes, loadedChildren]
    );

    const activeId =
      focusedId && indexById.has(focusedId)
        ? focusedId
        : flat[0]?.node.id;

    // Load children for any expanded async node (mount or new expansion).
    useEffect(() => {
      if (!loadChildren) return;
      const missing = expandedIds.filter((id) => {
        const node = allNodes.get(id);
        if (!node) return false;
        if (!hasChildrenOf(node, loadedChildren)) return false;
        if (childrenOf(node, loadedChildren).length > 0) return false;
        if (loadedChildren[id] !== undefined) return false;
        return !requestedRef.current.has(id);
      });
      if (missing.length === 0) return;

      missing.forEach((id) => requestedRef.current.add(id));
      setLoadingIds((prev) => [...prev, ...missing.filter((id) => !prev.includes(id))]);
      missing.forEach((id) => {
        loadChildren(id)
          .then((children) => {
            setLoadedChildren((prev) => ({ ...prev, [id]: children }));
          })
          .catch(() => {
            requestedRef.current.delete(id);
          })
          .finally(() => {
            setLoadingIds((prev) => prev.filter((item) => item !== id));
          });
      });
    }, [expandedIds, allNodes, loadedChildren, loadChildren]);

    useEffect(() => {
      const id = pendingFocusRef.current;
      if (!id) return;
      const element = itemRefs.current.get(id);
      if (element) {
        element.focus();
        pendingFocusRef.current = null;
      }
    }, [focusTick, expandedIds, loadedChildren]);

    const requestFocus = (id: string | undefined) => {
      if (!id) return;
      setFocusedId(id);
      pendingFocusRef.current = id;
      setFocusTick((tick) => tick + 1);
    };

    const emitSelection = (ids: string[]) => {
      if (!selectionControlled) setInternalSelected(ids);
      onSelectionChange?.(ids);
    };

    const emitExpanded = (ids: string[]) => {
      if (!expansionControlled) setInternalExpanded(ids);
      onExpandedChange?.(ids);
    };

    const expandNode = (node: TreeNode) => {
      if (hasChildrenOf(node, loadedChildren) && !expandedSet.has(node.id)) {
        emitExpanded([...expandedIds, node.id]);
      }
    };

    const collapseNode = (node: TreeNode) => {
      if (expandedSet.has(node.id)) {
        emitExpanded(expandedIds.filter((id) => id !== node.id));
      }
    };

    const selectNode = (node: TreeNode) => {
      if (node.disabled || effectiveMode === "none") return;
      if (effectiveMode === "single") {
        if (!selectedSet.has(node.id)) emitSelection([node.id]);
        return;
      }
      if (selectedSet.has(node.id)) {
        emitSelection(selectedIds.filter((id) => id !== node.id));
      } else {
        emitSelection([...selectedIds, node.id]);
      }
    };

    const unselectNode = (node: TreeNode) => {
      if (effectiveMode !== "multiple" || !selectedSet.has(node.id)) return;
      emitSelection(selectedIds.filter((id) => id !== node.id));
    };

    const typeahead = (item: FlatNode, key: string) => {
      const buffer = typeaheadBufferRef.current + key.toLowerCase();
      typeaheadBufferRef.current = buffer;
      if (typeaheadTimerRef.current) {
        window.clearTimeout(typeaheadTimerRef.current);
      }
      typeaheadTimerRef.current = window.setTimeout(() => {
        typeaheadBufferRef.current = "";
      }, 500);

      const start = indexById.get(item.node.id) ?? 0;
      const order = [
        ...flat.slice(start + 1),
        ...flat.slice(0, start + 1),
      ];
      const match = order.find((entry) =>
        entry.node.label.toLowerCase().startsWith(buffer)
      );
      if (match) requestFocus(match.node.id);
    };

    const handleKeyDown = (
      event: KeyboardEvent<HTMLLIElement>,
      item: FlatNode
    ) => {
      if (event.target !== event.currentTarget) return;
      const node = item.node;
      const index = indexById.get(node.id) ?? 0;
      const expandable = hasChildrenOf(node, loadedChildren);

      switch (event.key) {
        case "ArrowDown":
          event.preventDefault();
          requestFocus(flat[index + 1]?.node.id);
          return;
        case "ArrowUp":
          event.preventDefault();
          requestFocus(flat[index - 1]?.node.id);
          return;
        case "ArrowRight": {
          event.preventDefault();
          if (expandable && !expandedSet.has(node.id)) {
            expandNode(node);
          } else if (expandedSet.has(node.id)) {
            const next = flat[index + 1];
            if (next && next.parentId === node.id) requestFocus(next.node.id);
          }
          return;
        }
        case "ArrowLeft": {
          event.preventDefault();
          if (expandable && expandedSet.has(node.id)) {
            collapseNode(node);
          } else if (item.parentId) {
            requestFocus(item.parentId);
          }
          return;
        }
        case "Home":
          event.preventDefault();
          requestFocus(flat[0]?.node.id);
          return;
        case "End":
          event.preventDefault();
          requestFocus(flat[flat.length - 1]?.node.id);
          return;
        case "*": {
          event.preventDefault();
          const parent = item.parentId
            ? allNodes.get(item.parentId)
            : undefined;
          const siblings = parent
            ? childrenOf(parent, loadedChildren)
            : nodes;
          const open = siblings
            .filter((sibling) => hasChildrenOf(sibling, loadedChildren))
            .map((sibling) => sibling.id);
          emitExpanded(
            Array.from(new Set([...expandedIds, ...open]))
          );
          return;
        }
        case "Enter":
        case " ":
          event.preventDefault();
          if (event.ctrlKey || event.metaKey) unselectNode(node);
          else selectNode(node);
          return;
        default:
          if (isPrintableKey(event)) {
            event.preventDefault();
            typeahead(item, event.key);
          }
      }
    };

    const handleClick = (
      event: MouseEvent<HTMLLIElement>,
      node: TreeNode
    ) => {
      const target = event.target as HTMLElement;
      if (target.closest('[role="treeitem"]') !== event.currentTarget) return;
      event.currentTarget.focus();
      setFocusedId(node.id);
      if (target.closest("[data-tree-expand]")) {
        if (node.disabled) return;
        if (expandedSet.has(node.id)) collapseNode(node);
        else expandNode(node);
        return;
      }
      selectNode(node);
    };

    const renderNodes = (
      list: TreeNode[],
      level: number,
      parentId?: string
    ) => (
      <ul
        role={level === 1 ? "tree" : "group"}
        aria-label={level === 1 ? ariaLabel : undefined}
        className={level === 1 ? "ui-tree" : "ui-tree__group"}
      >
        {list.map((node) => {
          const expandable = hasChildrenOf(node, loadedChildren);
          const open = expandedSet.has(node.id);
          const children = childrenOf(node, loadedChildren);
          const checked = selectedSet.has(node.id);
          const isLoadingChildren = loadingIds.includes(node.id);
          const selectable = effectiveMode !== "none";
          return (
            <li
              key={node.id}
              ref={(element) => {
                if (element) itemRefs.current.set(node.id, element);
                else itemRefs.current.delete(node.id);
              }}
              role="treeitem"
              aria-level={level}
              aria-expanded={expandable ? open : undefined}
              aria-selected={
                checkable || !selectable ? undefined : checked
              }
              aria-checked={checkable ? checked : undefined}
              aria-disabled={node.disabled || undefined}
              aria-busy={isLoadingChildren || undefined}
              tabIndex={node.id === activeId ? 0 : -1}
              className={cn(
                "ui-tree__item",
                checked && "ui-tree__item--selected",
                node.disabled && "ui-tree__item--disabled"
              )}
              onClick={(event) => handleClick(event, node)}
              onKeyDown={(event) => handleKeyDown(event, {
                node,
                level,
                parentId,
              })}
            >
              <div
                className="ui-tree__row"
                style={{
                  paddingInlineStart: `calc(var(--space-4) * ${level - 1})`,
                }}
              >
                {expandable ? (
                  <span className="ui-tree__chevron" data-tree-expand="">
                    {isLoadingChildren ? (
                      <Spinner size="sm" decorative />
                    ) : (
                      <ChevronIcon expanded={open} />
                    )}
                  </span>
                ) : (
                  <span className="ui-tree__chevron ui-tree__chevron--empty" />
                )}
                {checkable ? (
                  <span
                    className="ui-tree__box"
                    data-checked={checked ? "true" : "false"}
                    aria-hidden="true"
                  >
                    {checked ? <CheckIcon /> : null}
                  </span>
                ) : null}
                <span className="ui-tree__label">{node.label}</span>
              </div>
              {open && children.length > 0
                ? renderNodes(children, level + 1, node.id)
                : null}
            </li>
          );
        })}
      </ul>
    );

    return (
      <div
        ref={ref}
        className={cn("ui-tree-view", className)}
        aria-busy={loading ? true : undefined}
        {...rest}
      >
        {loading ? (
          <>
            <span className="ui-tree-view__status" role="status">
              {labels.loading}
            </span>
            <div className="ui-tree-view__skeleton" aria-hidden="true">
              {Array.from({ length: 3 }, (_, index) => (
                <Skeleton key={index} height={12} width="70%" />
              ))}
            </div>
          </>
        ) : error ? (
          <div className="ui-tree-view__error" role="alert">
            <p className="ui-tree-view__error-text">{labels.error}</p>
            {onRetry ? (
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={onRetry}
              >
                {labels.retry}
              </Button>
            ) : null}
          </div>
        ) : nodes.length === 0 ? (
          <p className="ui-tree-view__empty">{labels.empty}</p>
        ) : (
          renderNodes(nodes, 1)
        )}
      </div>
    );
  }
);

function ChevronIcon({ expanded }: { expanded: boolean }) {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 12 12"
      fill="none"
      aria-hidden="true"
      focusable="false"
      className={cn(
        "ui-tree__chevron-icon",
        expanded && "ui-tree__chevron-icon--open"
      )}
    >
      <path
        d="M4.5 2.5 8 6l-3.5 3.5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function CheckIcon() {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M3.5 8.5 6.5 11.5 12.5 4.5"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

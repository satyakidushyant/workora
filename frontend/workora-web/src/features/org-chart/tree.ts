/** A node's id: a number for people, a uuid for departments (FR-AC.17). */
export type NodeId = number | string;

/** A node of a forest: its id and its parent's (null at the top). */
export interface TreeNode {
  id: NodeId;
  parentId: NodeId | null;
}

/** Children of each node in the given order, and the nodes at the top. */
export function forest<T extends TreeNode>(nodes: T[]) {
  const children = new Map<NodeId, T[]>();
  const roots: T[] = [];
  for (const n of nodes) {
    if (n.parentId === null) roots.push(n);
    else children.set(n.parentId, [...(children.get(n.parentId) ?? []), n]);
  }
  return { roots, children };
}

/** The ids above a node, nearest first. */
export function ancestors(id: NodeId, parentOf: Map<NodeId, NodeId | null>): NodeId[] {
  const out: NodeId[] = [];
  const seen = new Set<NodeId>([id]);
  let current = parentOf.get(id) ?? null;
  while (current !== null && !seen.has(current)) {
    out.push(current);
    seen.add(current);
    current = parentOf.get(current) ?? null;
  }
  return out;
}

/** Ids whose text matches every word of the query (case-insensitive), and the ids to open so they show. */
export function search<T extends TreeNode>(nodes: T[], query: string, text: (n: T) => string) {
  const words = query.trim().toLowerCase().split(/\s+/).filter(Boolean);
  const matches = new Set<NodeId>();
  const open = new Set<NodeId>();
  if (words.length === 0) return { matches, open };
  const parentOf = new Map<NodeId, NodeId | null>(nodes.map((n) => [n.id, n.parentId]));
  for (const n of nodes) {
    const haystack = text(n).toLowerCase();
    if (words.every((w) => haystack.includes(w))) {
      matches.add(n.id);
      for (const a of ancestors(n.id, parentOf)) open.add(a);
    }
  }
  return { matches, open };
}

/** The ids to open at first: every node above the given level that has children. */
export function openToLevel<T extends TreeNode & { level: number }>(nodes: T[], level: number) {
  const parents = new Set(nodes.map((n) => n.parentId).filter((p): p is NodeId => p !== null));
  return new Set(nodes.filter((n) => n.level < level && parents.has(n.id)).map((n) => n.id));
}

/** Two letters for an avatar. */
export const initials = (name: string) =>
  name.split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w[0]?.toUpperCase() ?? '').join('') || '?';

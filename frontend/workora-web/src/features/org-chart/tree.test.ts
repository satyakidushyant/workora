import { describe, expect, it } from 'vitest';
import { ancestors, forest, initials, openToLevel, search } from './tree';

const nodes = [
  { id: '1', parentId: null, level: 0, name: 'Mona Rao' },
  { id: '2', parentId: '1', level: 1, name: 'Asha Kumar' },
  { id: '3', parentId: '2', level: 2, name: 'Ravi Shah' },
  { id: '4', parentId: '2', level: 2, name: 'Hana Ali' },
  { id: '5', parentId: null, level: 0, name: 'Solo Person' },
];

describe('org chart tree', () => {
  it('groups children under their parent and finds the top', () => {
    const { roots, children } = forest(nodes);
    expect(roots.map((n) => n.id)).toEqual(['1', '5']);
    expect(children.get('2')?.map((n) => n.id)).toEqual(['3', '4']);
    expect(children.get('3')).toBeUndefined();
  });

  it('walks up to the top and stops on a loop', () => {
    const parentOf = new Map(nodes.map((n) => [n.id, n.parentId]));
    expect(ancestors('3', parentOf)).toEqual(['2', '1']);
    expect(ancestors('1', parentOf)).toEqual([]);
    expect(ancestors('1', new Map([['1', '2'], ['2', '1']]))).toEqual(['2']);
  });

  it('finds every word and opens the way to each match', () => {
    const r = search(nodes, ' ravi  SHAH ', (n) => n.name);
    expect([...r.matches]).toEqual(['3']);
    expect([...r.open].sort()).toEqual(['1', '2']);
    expect(search(nodes, '', (n) => n.name).matches.size).toBe(0);
    expect(search(nodes, 'a', (n) => n.name).matches.size).toBe(4);
  });

  it('opens nodes with children above a level and makes initials', () => {
    expect([...openToLevel(nodes, 1)]).toEqual(['1']);
    expect([...openToLevel(nodes, 2)].sort()).toEqual(['1', '2']);
    expect(initials('asha kumar rao')).toBe('AK');
    expect(initials('  ')).toBe('?');
  });
});

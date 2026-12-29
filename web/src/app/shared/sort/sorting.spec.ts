import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SortHeader } from './sort-header';
import { Columns, Sorting, sortRows } from './sorting';

interface Row {
  name: string;
  size: number | null;
}

const COLUMNS = { name: (r) => r.name, size: (r) => r.size } satisfies Columns<Row>;
const rows: Row[] = [
  { name: 'b', size: 2 },
  { name: 'C', size: null },
  { name: 'a10', size: 9 },
  { name: 'a9', size: -1 },
];
const names = (key: 'name' | 'size', descending: boolean) =>
  sortRows(rows, COLUMNS, { key, descending }).map((row) => row.name);

it('sorts words without looking at capitals, and numbers inside words by size', () => {
  expect(names('name', false)).toEqual(['a9', 'a10', 'b', 'C']);
});

it('keeps rows without a value last in both directions', () => {
  expect(names('size', true)).toEqual(['a10', 'b', 'a9', 'C']);
  expect(names('size', false)).toEqual(['a9', 'b', 'a10', 'C']);
});

it('leaves the rows and their order alone when nothing is chosen', () => {
  const copy = sortRows(rows, COLUMNS, null);
  expect(copy).toEqual(rows);
  expect(copy).not.toBe(rows);
});

@Component({
  imports: [SortHeader],
  template: `<table>
    <tr>
      <th twSort="size" [sorting]="sorting">Size</th>
      <th twSort="name" [sorting]="sorting" text>Name</th>
    </tr>
  </table>`,
})
class Host {
  readonly sorting = new Sorting();
}

it('sorts, turns around and goes back to the original order on repeated clicks', async () => {
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const heads: HTMLElement[] = [...fixture.nativeElement.querySelectorAll('th')];
  const click = async (head: HTMLElement) => {
    head.querySelector('button')!.click();
    await fixture.whenStable();
    return heads.map((h) => h.getAttribute('aria-sort'));
  };
  expect(await click(heads[0]!)).toEqual(['descending', null]);
  expect(await click(heads[0]!)).toEqual(['ascending', null]);
  expect(await click(heads[0]!)).toEqual([null, null]);
  expect(await click(heads[1]!)).toEqual([null, 'ascending']);
});

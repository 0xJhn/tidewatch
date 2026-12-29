import { TestBed } from '@angular/core/testing';
import { aTheme } from '../../../testing/fakes';
import { ThemeTable } from './theme-table';

describe('ThemeTable', () => {
  function setup() {
    const fixture = TestBed.createComponent(ThemeTable);
    fixture.componentRef.setInput('themes', [
      aTheme(),
      aTheme({ slug: 'nft', name: 'NFT & art', stage: 'Quiet', growth: null }),
    ]);
    fixture.componentRef.setInput('selected', 'nft');
    fixture.detectChanges();
    const rows = [...(fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')];
    return { fixture, rows };
  }

  it('shows themes in the order given, with their numbers and reason', () => {
    const { rows } = setup();
    expect(rows.map((row) => row.getAttribute('data-key'))).toEqual(['ai', 'nft']);
    const text = rows[0]!.textContent;
    ['AI agents', 'Heating', '3.0x', '$150K', '$200K', '31%', '14 of 20 coins rising'].forEach(
      (part) => expect(text).toContain(part),
    );
  });

  it('says when a theme is too new to compare', () =>
    expect(setup().rows[1]!.textContent).toContain('too new'));

  it('picks once, by row or by its button, and marks the open one', () => {
    const { fixture, rows } = setup();
    const picked: string[] = [];
    fixture.componentInstance.picked.subscribe((slug) => picked.push(slug));
    rows[0]!.querySelector<HTMLElement>('button')!.click();
    (rows[0] as HTMLElement).click();
    expect(picked).toEqual(['ai', 'ai']);
    expect(rows[1]!.querySelector('button')!.getAttribute('aria-expanded')).toBe('true');
  });
});

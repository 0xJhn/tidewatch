import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Drawer } from './drawer';

@Component({
  imports: [Drawer],
  template: `<tw-drawer label="Test"><a href="#out" target="_blank">Out</a></tw-drawer>`,
})
class Host {}

async function setup() {
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const sheet: HTMLDialogElement = fixture.nativeElement.querySelector('dialog');
  let closed = 0;
  sheet.close = () => void closed++;
  const click = (target: Element) => {
    const event = new MouseEvent('click', { bubbles: true, cancelable: true });
    // Looks at the event after the sheet had its turn, then keeps the test browser from following the link.
    let wasCancelled = false;
    const look = () => {
      wasCancelled = event.defaultPrevented;
      event.preventDefault();
    };
    fixture.nativeElement.addEventListener('click', look, { once: true });
    target.dispatchEvent(event);
    return wasCancelled;
  };
  return { sheet, click, closed: () => closed };
}

it('lets links inside the sheet work', async () => {
  const { sheet, click, closed } = await setup();
  expect(click(sheet.querySelector('a')!)).toBe(false);
  expect(closed()).toBe(0);
});

it('closes when you click next to the sheet', async () => {
  const { sheet, click, closed } = await setup();
  click(sheet);
  expect(closed()).toBe(1);
});

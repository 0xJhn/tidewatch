import { Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'tw-pager',
  template: `
    @if (total() > take()) {
      <span class="muted num">{{ skip() + 1 }} to {{ end() }} of {{ total() }}</span>
      <button
        type="button"
        class="btn"
        [disabled]="skip() === 0"
        (click)="moved.emit(skip() - take())"
      >
        Previous
      </button>
      <button
        type="button"
        class="btn"
        [disabled]="end() >= total()"
        (click)="moved.emit(skip() + take())"
      >
        Next
      </button>
    }
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: var(--gap-2);
      padding: var(--gap-3) var(--edge);
    }
    span {
      margin-right: var(--gap-2);
    }
  `,
})
export class Pager {
  readonly skip = input.required<number>();
  readonly take = input.required<number>();
  readonly total = input.required<number>();
  readonly moved = output<number>();
  protected readonly end = computed(() => Math.min(this.skip() + this.take(), this.total()));
}

import { Component, ElementRef, afterNextRender, input, output, viewChild } from '@angular/core';

/** A side sheet on the native dialog, which brings focus trapping and Escape for free. */
@Component({
  selector: 'tw-drawer',
  template: `
    <dialog
      #sheet
      [attr.aria-label]="label()"
      (close)="closed.emit()"
      (click)="closeOutside($event)"
    >
      <div class="body">
        <button type="button" class="btn btn-bare close" aria-label="Close" (click)="sheet.close()">
          ✕
        </button>
        <ng-content />
      </div>
    </dialog>
  `,
  styles: `
    dialog {
      width: min(560px, 100vw);
      max-width: none;
      height: 100dvh;
      max-height: none;
      margin: 0 0 0 auto;
      padding: 0;
      border: 0;
      border-left: 1px solid var(--line-strong);
      background: var(--deep);
      color: var(--ink);
    }
    dialog[open] {
      animation: arrive 260ms var(--ease-water);
    }
    dialog::backdrop {
      background: rgb(0 4 6 / 65%);
    }
    .body {
      position: relative;
      min-height: 100%;
      padding: var(--gap-5) 0;
    }
    .close {
      position: absolute;
      top: var(--gap-4);
      right: var(--gap-3);
      z-index: 1;
    }
    @keyframes arrive {
      from {
        transform: translateX(40px);
        opacity: 0;
      }
    }
  `,
})
export class Drawer {
  readonly label = input.required<string>();
  readonly closed = output<void>();
  private readonly sheet = viewChild.required<ElementRef<HTMLDialogElement>>('sheet');

  constructor() {
    afterNextRender(() => this.sheet().nativeElement.showModal?.());
  }

  /** Returns nothing on purpose: Angular cancels a click whose handler returns false, which kills links. */
  protected closeOutside(event: Event): void {
    const sheet = this.sheet().nativeElement;
    if (event.target === sheet) {
      sheet.close();
    }
  }
}

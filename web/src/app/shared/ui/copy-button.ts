import { Component, input, signal } from '@angular/core';
import { Observable, firstValueFrom, isObservable } from 'rxjs';

/** Copies text, which may still have to be fetched, and says whether that worked. */
@Component({
  selector: 'tw-copy-button',
  template: `
    <button type="button" class="btn" [disabled]="state() === 'busy'" (click)="copy()">
      <span aria-live="polite">{{ words[state()] || label() }}</span>
    </button>
  `,
})
export class CopyButton {
  readonly label = input.required<string>();
  readonly text = input.required<() => string | Observable<string>>();
  protected readonly state = signal<'idle' | 'busy' | 'done' | 'failed'>('idle');
  protected readonly words = {
    idle: '',
    busy: 'Collecting',
    done: 'Copied',
    failed: "Couldn't copy",
  };

  protected async copy(): Promise<void> {
    this.state.set('busy');
    try {
      const text = this.text()();
      await navigator.clipboard.writeText(isObservable(text) ? await firstValueFrom(text) : text);
      this.state.set('done');
    } catch {
      this.state.set('failed');
    }
    setTimeout(() => this.state.set('idle'), 2000);
  }
}

import { Injectable, signal } from '@angular/core';

/** Notices from the browser itself, for when TideWatch is not the tab in front. Off until asked for. */
@Injectable({ providedIn: 'root' })
export class DesktopNotice {
  private readonly current = signal(
    'Notification' in globalThis ? Notification.permission : 'denied',
  );
  readonly permission = this.current.asReadonly();

  async ask(): Promise<void> {
    this.current.set(await Notification.requestPermission());
  }

  show(title: string, body: string): void {
    if (this.permission() === 'granted' && document.hidden) new Notification(title, { body });
  }
}

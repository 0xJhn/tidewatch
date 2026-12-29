import { Component, inject } from '@angular/core';
import { map } from 'rxjs';
import { AlertStore } from '../../core/alerts/alert-store';
import { FlowApi } from '../../core/api/flow-api';
import { CopyButton } from '../../shared/ui/copy-button';
import { briefWords } from '../../shared/words/words';
import { AlertTable } from './alert-table';
import { NarrativeTable } from './narrative-table';
import { SetupTable } from './setup-table';
import { Tape } from './tape';
import { WordWaves } from './word-waves';

/** One look at what is going on: where the money goes, who is buying what, and who is leaving. */
@Component({
  selector: 'tw-desk-page',
  imports: [AlertTable, CopyButton, NarrativeTable, SetupTable, Tape, WordWaves],
  template: `
    <div class="page">
      <div class="page-head">
        <div>
          <h1>Desk</h1>
          <p>
            What proven traders and well-known names are doing right now. Copy it for Claude to have
            it put into words.
          </p>
        </div>
        <tw-copy-button label="Copy for Claude" [text]="brief" />
      </div>
      <div class="desk">
        <div>
          <tw-narrative-table />
          <tw-setup-table />
          <tw-alert-table />
          <tw-word-waves />
        </div>
        <tw-tape />
      </div>
    </div>
  `,
  styles: `
    .desk {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 380px;
      align-items: start;
      border-top: 1px solid var(--line);
    }
    .desk > div {
      display: grid;
      gap: var(--gap-5);
      min-width: 0;
      padding-top: var(--gap-4);
    }
    @media (max-width: 1200px) {
      .desk {
        grid-template-columns: minmax(0, 1fr);
      }
    }
  `,
})
export class DeskPage {
  private readonly api = inject(FlowApi);
  protected readonly brief = () => this.api.brief().pipe(map(briefWords));

  constructor() {
    inject(AlertStore).markSeen();
  }
}

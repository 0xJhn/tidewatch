import { Component } from '@angular/core';
import { CopyButton } from '../../shared/ui/copy-button';

/** How to connect GMGN. There is deliberately no field for the key: a web page is no place for it. */
@Component({
  selector: 'tw-key-guide',
  imports: [CopyButton],
  template: `
    <section aria-labelledby="key-guide">
      <h2 id="key-guide">Connect GMGN</h2>
      <p>Desk, Coins, Traders, Calls and Watchlist need a free GMGN key. It takes two minutes.</p>
      <ol>
        <li>
          Open a terminal in the TideWatch folder and run
          <span class="command">
            <code>{{ command }}</code>
            <tw-copy-button label="Copy" [text]="copy" />
          </span>
        </li>
        <li>Follow the link it shows, create the key on gmgn.ai and paste it into the terminal.</li>
        <li>Restart TideWatch.</li>
      </ol>
      <p class="muted">
        The key can only read. It is stored in your own user account, never in the project, and this
        page never sees it. Don't send it to anyone, and don't paste it into a chat.
      </p>
    </section>
  `,
  styles: `
    section {
      display: grid;
      gap: var(--gap-3);
      margin: var(--gap-5) var(--edge) 0;
      padding: var(--gap-4) var(--gap-5);
      border: 1px solid var(--line-strong);
      border-radius: var(--radius);
      background: var(--deep);
    }
    ol {
      display: grid;
      gap: var(--gap-2);
      padding-left: 1.4em;
      list-style: decimal;
    }
    .command {
      display: flex;
      align-items: center;
      gap: var(--gap-3);
      margin-top: var(--gap-1);
    }
    code {
      padding: 6px var(--gap-3);
      background: var(--abyss);
      font-family: var(--font-num);
      font-size: var(--text-sm);
    }
    p {
      max-width: 75ch;
    }
  `,
})
export class KeyGuide {
  protected readonly command = 'node tools/gmgn-key.mjs';
  protected readonly copy = () => this.command;
}

import { Component, input } from '@angular/core';

/** The sceptical wave. It looks ahead when live and over its shoulder when rewound. */
@Component({
  selector: 'tw-logo',
  template: `
    <svg viewBox="0 0 64 64" fill="currentColor" aria-hidden="true">
      <path
        fill-rule="evenodd"
        d="M1 58C7 54 9.500 47 10.500 38 12.500 18 24 5 40.500 5 53.500 5 62.500 14 63 29.500 59.500 24.500 55.500 22.300 50.500 22.300 53.500 26 55 30.500 55 35.500 55 42.500 51.500 48 46.500 51 52.500 51.500 58 50 63 46.500V54C63 56.500 61.500 58 59 58ZM22 26.500A15 15 0 1 0 47.600 31.500Z"
      />
      <path
        class="pupil"
        [class.back]="lookingBack()"
        d="M33.400 27.500 46.100 30A6.600 6.600 0 1 1 33.400 27.500Z"
      />
    </svg>
  `,
  styles: `
    :host {
      display: block;
      width: 1em;
      height: 1em;
    }
    svg {
      display: block;
      width: 100%;
      height: 100%;
    }
    .pupil {
      transition: transform 500ms var(--ease-water);
    }
    .back {
      transform: translate(-9.5px, -1.9px);
    }
  `,
})
export class Logo {
  readonly lookingBack = input(false);
}

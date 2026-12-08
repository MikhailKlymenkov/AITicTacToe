import { Component, input } from '@angular/core';
import { PlayerSymbol } from '../../models/game.models';

@Component({
  selector: 'app-symbol-icon',
  template: `
    @if (symbol() === 'X') {
      <svg class="x" viewBox="0 0 24 24" aria-hidden="true"><path d="M5.5 5.5l13 13M18.5 5.5l-13 13" /></svg>
    } @else {
      <svg class="o" viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="7" /></svg>
    }
  `,
  styles: `
    :host { display: inline-flex; width: 100%; height: 100%; }
    svg { width: 100%; height: 100%; fill: none; stroke-width: 2.6; stroke-linecap: round; }
    .x { stroke: var(--x-color); }
    .o { stroke: var(--o-color); }
  `,
})
export class SymbolIcon {
  readonly symbol = input.required<PlayerSymbol>();
}

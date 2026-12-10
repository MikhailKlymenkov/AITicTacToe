import { Component, inject } from '@angular/core';
import { PlayerKind } from '../../models/game.models';
import { GameStore } from '../../services/game-store';

let nextId = 0;

/** Chooses who moves first (and so plays X) in the next game. */
@Component({
  selector: 'app-first-player-picker',
  template: `
    <span class="label" [id]="labelId">First move (plays X)</span>
    <div class="group" role="radiogroup" [attr.aria-labelledby]="labelId">
      @for (option of options; track option.value) {
        <button
          type="button" role="radio"
          [class.selected]="store.firstPlayer() === option.value"
          [attr.aria-checked]="store.firstPlayer() === option.value"
          (click)="store.firstPlayer.set(option.value)"
        >{{ option.label }}</button>
      }
    </div>
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: 10px; }

    .label { font-size: 0.85rem; opacity: 0.85; }

    .group {
      display: flex; padding: 4px; gap: 4px; border-radius: 12px; background: rgb(0 0 0 / 0.22);

      button {
        flex: 1; padding: 8px 6px; border: 0; border-radius: 9px; color: inherit;
        background: transparent; font: inherit; font-size: 0.9rem; cursor: pointer;
        transition: background-color 0.15s;

        &:hover { background: rgb(255 255 255 / 0.1); }
        &.selected { background: #fff; color: #14532d; font-weight: 700; }
        &:focus-visible { outline: 3px solid #fff; outline-offset: 2px; }
      }
    }
  `,
})
export class FirstPlayerPicker {
  protected readonly store = inject(GameStore);
  protected readonly labelId = `first-player-label-${nextId++}`;

  protected readonly options: { value: PlayerKind; label: string }[] = [
    { value: 'Ai', label: 'AI' },
    { value: 'Human', label: 'You' },
  ];
}

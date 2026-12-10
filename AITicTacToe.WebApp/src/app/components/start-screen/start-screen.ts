import { Component, inject } from '@angular/core';
import { BOARD_SIZE, WIN_LENGTH } from '../../models/game.models';
import { GameStore } from '../../services/game-store';
import { FirstPlayerPicker } from '../first-player-picker/first-player-picker';

/** Shown until the first game is started: choose who moves first, then start. */
@Component({
  selector: 'app-start-screen',
  imports: [FirstPlayerPicker],
  template: `
    <h2>New game</h2>
    <p class="rules">
      You against the AI on an {{ boardSize }}×{{ boardSize }} board. Get {{ winLength }} in a row
      — across, down or diagonally — to win.
    </p>

    <app-first-player-picker />

    <button type="button" class="primary" [disabled]="store.busy()" (click)="store.newGame()">
      {{ store.busy() ? 'Starting…' : 'Start' }}
    </button>

    @if (store.error(); as message) {
      <p class="error" role="alert">{{ message }}</p>
    }
  `,
  styles: `
    :host {
      display: flex; flex-direction: column; gap: 16px; width: 100%; max-width: 380px; padding: 24px;
      border-radius: 18px; background: rgb(8 44 26 / 0.55);
      box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.12); backdrop-filter: blur(6px);
    }

    h2 { margin: 0; font-size: 1.4rem; }
    .rules { margin: 0; line-height: 1.45; opacity: 0.9; }

    .error {
      margin: 0; padding: 8px 12px; border-radius: 10px;
      background: rgb(127 29 29 / 0.85); font-size: 0.9rem;
    }
  `,
})
export class StartScreen {
  protected readonly store = inject(GameStore);
  protected readonly boardSize = BOARD_SIZE;
  protected readonly winLength = WIN_LENGTH;
}

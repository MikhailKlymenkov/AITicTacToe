import { Component, input } from '@angular/core';
import { Player } from '../../models/game.models';
import { SymbolIcon } from '../symbol-icon/symbol-icon';

@Component({
  selector: 'app-player-card',
  imports: [SymbolIcon],
  template: `
    <div class="card" [class.active]="active()">
      <span class="icon"><app-symbol-icon [symbol]="player().symbol" /></span>
      <span class="info">
        <strong>{{ player().name }}</strong>
        <small>{{ player().kind === 'Ai' ? 'Computer' : 'Human' }}</small>
      </span>
      @if (thinking()) {
        <span class="spinner" role="status" aria-label="Thinking"></span>
      } @else if (active()) {
        <span class="turn">Turn</span>
      }
    </div>
  `,
  styles: `
    .card {
      display: flex; align-items: center; gap: 12px; padding: 10px 12px;
      border-radius: 14px; background: rgb(255 255 255 / 0.08);
      border: 2px solid transparent; transition: background-color 0.15s, border-color 0.15s;
    }
    .card.active { background: rgb(255 255 255 / 0.18); border-color: var(--accent); }
    .icon { width: 40px; height: 40px; padding: 7px; border-radius: 10px; background: #fff; flex: none; }
    .info { display: flex; flex-direction: column; flex: 1; min-width: 0; }
    small { opacity: 0.75; }
    .turn {
      padding: 2px 10px; border-radius: 999px; font-size: 0.75rem; font-weight: 700;
      color: #3b2f00; background: var(--accent);
    }
    .spinner {
      width: 20px; height: 20px; margin-right: 4px; flex: none; border-radius: 50%;
      border: 3px solid rgb(255 255 255 / 0.25); border-top-color: var(--accent);
      /* Fades in only after 300 ms, so a quick answer does not make it flash. */
      opacity: 0;
      animation: spin 0.8s linear infinite, appear 0.15s ease-out 0.3s forwards;
    }
    @keyframes spin { to { transform: rotate(360deg); } }
    @keyframes appear { to { opacity: 1; } }
    @media (prefers-reduced-motion: reduce) { .spinner { animation-duration: 2.4s; } }
  `,
})
export class PlayerCard {
  readonly player = input.required<Player>();
  readonly active = input(false);
  /** Shows a spinner instead of the turn badge while this player is working on a move. */
  readonly thinking = input(false);
}

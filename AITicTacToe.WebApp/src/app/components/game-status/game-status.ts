import { Component, computed, inject } from '@angular/core';
import { WIN_LENGTH } from '../../models/game.models';
import { GameStore } from '../../services/game-store';

@Component({
  selector: 'app-game-status',
  templateUrl: './game-status.html',
  styleUrl: './game-status.scss',
})
export class GameStatus {
  protected readonly store = inject(GameStore);

  protected readonly headline = computed(() => {
    const game = this.store.game();
    if (!game) return 'No game in progress';
    if (this.store.expired()) return 'This game has expired';
    switch (game.status) {
      case 'XWon':
      case 'OWon': {
        const symbol = game.status === 'XWon' ? 'X' : 'O';
        const winner = game.players.find((p) => p.symbol === symbol);
        return winner?.kind === 'Human' ? `You win! (${symbol})` : `The AI wins (${symbol})`;
      }
      case 'Draw': return "It's a draw";
      case 'Aborted': return 'Game over: the AI could not make a move';
      default:
        return this.store.currentPlayer()?.kind === 'Human'
          ? `Your turn (${game.currentPlayer})`
          : `AI's turn (${game.currentPlayer})`;
    }
  });

  /** Explains a draw, which can come before the board is full. */
  protected readonly drawDetail = computed(() =>
    this.store.game()?.status === 'Draw' && !this.store.expired()
      ? `Neither player can get ${WIN_LENGTH} in a row any more.`
      : null,
  );

  /** Explains why the game cannot go on; shown with a button to start a new one. */
  protected readonly gameOverDetail = computed(() => {
    if (this.store.expired()) return 'The server removes games after a long time without a move.';
    switch (this.store.game()?.aiFailure) {
      case 'NoMove': return 'The AI engine returned no move.';
      case 'InvalidMove': return 'The AI engine chose an invalid cell.';
      case 'Error': return 'The AI engine failed.';
      default: return null;
    }
  });
}

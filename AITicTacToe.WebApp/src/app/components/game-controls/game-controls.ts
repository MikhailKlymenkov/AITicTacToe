import { Component, inject } from '@angular/core';
import { PlayerKind } from '../../models/game.models';
import { GameStore } from '../../services/game-store';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';

@Component({
  selector: 'app-game-controls',
  imports: [ConfirmDialog],
  templateUrl: './game-controls.html',
  styleUrl: './game-controls.scss',
})
export class GameControls {
  protected readonly store = inject(GameStore);

  protected readonly firstPlayerOptions: { value: PlayerKind; label: string }[] = [
    { value: 'Ai', label: 'AI' },
    { value: 'Human', label: 'You' },
  ];
}

using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Contracts;

/// <param name="FirstPlayer">Who moves first in the new round; that player plays X.</param>
public sealed record RestartGameRequest(PlayerKind FirstPlayer = PlayerKind.Ai);

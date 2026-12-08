using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Contracts;

/// <param name="FirstPlayer">Who moves first; that player plays X.</param>
public sealed record CreateGameRequest(PlayerKind FirstPlayer = PlayerKind.Ai);

using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Contracts;

public sealed record PlayerDto(PlayerSymbol Symbol, string Name, PlayerKind Kind);

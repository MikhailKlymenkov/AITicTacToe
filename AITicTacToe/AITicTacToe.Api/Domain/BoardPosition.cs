namespace AITicTacToe.Api.Domain;

/// <summary>A cell of the board, counted from 0 at the top left.</summary>
public readonly record struct BoardPosition(int Row, int Column);

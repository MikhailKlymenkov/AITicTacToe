namespace AITicTacToe.Api.Services;

/// <summary>Requests that the AI takes its turn in a game, outside the current HTTP request.</summary>
public interface IAiTurnScheduler
{
    void Schedule(Guid gameId);
}

using AITicTacToe.Api.Contracts;
using AITicTacToe.Api.Domain;
using AITicTacToe.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AITicTacToe.Api.Controllers;

[ApiController]
[Route("api/games")]
public class GamesController(IGameService games) : ControllerBase
{
    [HttpPost]
    public ActionResult<GameDto> Create(CreateGameRequest? request)
    {
        request ??= new CreateGameRequest();
        var game = games.CreateGame(request.FirstPlayer);
        return CreatedAtAction(nameof(Get), new { id = game.Id }, GameDto.From(game));
    }

    [HttpGet("{id:guid}")]
    public ActionResult<GameDto> Get(Guid id)
    {
        var game = games.GetGame(id);
        return game is null ? NotFound() : GameDto.From(game);
    }

    [HttpPost("{id:guid}/moves")]
    public ActionResult<GameDto> MakeMove(Guid id, MakeMoveRequest request)
    {
        var result = games.MakeMove(id, request.Row, request.Column);
        return result.Error switch
        {
            MoveError.None => GameDto.From(result.Game!),
            MoveError.GameNotFound => NotFound(),
            MoveError.OutOfBounds => Problem("The cell is outside the board.", statusCode: StatusCodes.Status400BadRequest),
            MoveError.CellOccupied => Problem("The cell is already occupied.", statusCode: StatusCodes.Status409Conflict),
            MoveError.NotYourTurn => Problem("It is not your turn.", statusCode: StatusCodes.Status409Conflict),
            MoveError.GameFinished => Problem("The game is already finished.", statusCode: StatusCodes.Status409Conflict),
            _ => Problem()
        };
    }
}

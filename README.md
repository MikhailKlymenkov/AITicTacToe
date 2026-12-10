# AITicTacToe

## Structure

- `AITicTacToe/AITicTacToe.Api` — ASP.NET Core Web API (.NET 10); hosts games and runs AI turns in the background
- `AITicTacToe/AITicTacToe.Domain` — game state and rules (no dependencies)
- `AITicTacToe/AITicTacToe.AiEngine` — the AI Engine (`IAiEngine` and its implementation); depends only on the domain
- `AITicTacToe/AITicTacToe.Domain.Tests` — unit tests for the game rules (xUnit v3)
- `AITicTacToe/AITicTacToe.Api.Tests` — unit tests for the game service, with scripted AI moves (xUnit v3)
- `AITicTacToe.WebApp` — Angular frontend (needs Node.js 22.22+, 24.15+ or 26+)

## Rules

8×8 board, Human vs AI. Whoever moves first plays X. Five or more in a row — horizontally, vertically or
diagonally — wins. The game is a draw as soon as neither player can get five in a row any more, which
includes a full board.

The AI is currently a temporary stub (`AITicTacToe.AiEngine/CenterSeekingAiEngine.cs`) that takes the free cell closest to
the centre; the real AI Engine replaces it through `IAiEngine`.

## Running (development)

```bash
# 1. Backend — http://localhost:5231
cd AITicTacToe/AITicTacToe.Api
dotnet run --launch-profile http

# 2. Frontend — http://localhost:4200 (proxies /api to the backend)
cd AITicTacToe.WebApp
npm start
```

## Tests

```bash
# Backend unit tests
cd AITicTacToe
dotnet test --solution AITicTacToe.slnx

# Frontend tests
cd AITicTacToe.WebApp
npm test
```

## Configuration

Games are kept in memory. A game with no move for `Games:IdleTimeout` (default 24 hours) is removed,
and an open tab showing it is told the game has expired. See `appsettings.json`.

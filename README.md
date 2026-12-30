# AITicTacToe

Tic Tac Toe on an 8×8 board, five in a row to win, played in the browser against an AI.
The AI is a convolutional neural network trained by self-play with deep Q-learning (DQN) in C# with [TorchSharp](https://github.com/dotnet/TorchSharp);
training and play both run locally on the CPU. An Angular frontend talks to an ASP.NET Core backend, which runs the
AI's moves in the background and pushes them to the browser over SignalR.

## Structure

- `AITicTacToe/AITicTacToe.Api` — ASP.NET Core Web API (.NET 10); hosts games and runs AI turns in the background
- `AITicTacToe/AITicTacToe.Domain` — game state and rules (no dependencies)
- `AITicTacToe/AITicTacToe.AiEngine` — the AI Engine: `IAiEngine`, the CNN Q-network and `DqnAiEngine`
  (TorchSharp); depends only on the domain
- `AITicTacToe/AITicTacToe.Training` — console app that trains the model by self-play (DQN)
- `AITicTacToe/models` — trained models, created by the training app and not kept in git; the API plays `tictactoe-dqn.dat`
- `AITicTacToe/AITicTacToe.Domain.Tests` — unit tests for the game rules (xUnit v3)
- `AITicTacToe/AITicTacToe.Api.Tests` — unit tests for the game service, with scripted AI moves (xUnit v3)
- `AITicTacToe.WebApp` — Angular frontend (needs Node.js 22.22+, 24.15+ or 26+)

## Rules

Whoever moves first plays X. Five or more in a row — horizontally, vertically or diagonally — wins. The game is a
draw as soon as neither player can get five in a row any more, which includes a full board.

## AI Engine

- **Input** — the board seen by the player to move, as three 8×8 planes: own marks, opponent's marks, empty cells.
  One network therefore plays both X and O.
- **Network** — a CNN (five 3×3 convolutions, 32 channels) with a fully connected head that outputs one Q-value per
  cell, from -1 (sure loss) to +1 (sure win).
- **Move choice** — the empty cell with the highest Q-value; occupied cells are never chosen. The backend still
  validates and applies the move like a human's.

### Training

Only the .NET 10 SDK is needed; no GPU, Python or cloud service. The first build downloads TorchSharp with the CPU
build of libtorch.

Run the training from its project folder: the default paths (`../models/...`) are relative to the current folder,
and that is where the API looks for the model. Use `-c Release`; a Debug build trains noticeably slower.

```bash
cd AITicTacToe/AITicTacToe.Training

# Full run with the settings from trainingsettings.json: 30,000 games
dotnet run -c Release

# Quick try: 3,000 games; already beats the benchmark opponents most of the time
dotnet run -c Release -- --Episodes 3000 --EpsilonDecayEpisodes 2000
```

Any setting in `trainingsettings.json` can be overridden on the command line like this; each one is explained in
`TrainingOptions.cs`. Both runs save to `../models/tictactoe-dqn.dat`, replacing the previous model. **Restart the
API** afterwards; it loads the model only at startup.

**Reading the output.** Every 250 games a progress line shows the exploration rate (`epsilon`), the replay buffer
size, the loss, the average game length and how the self-play games ended. Every 2,000 games the model plays 100
games against a random opponent and 100 against a one-move-lookahead ("tactical") one, with no random moves, as in
the app. These win rates are the measure of progress. A good run quickly wins nearly all of them: in the reference
run it beat the tactical opponent 95% of the time after 2,000 games, and 100% at the end. The loss does not have to
fall steadily: in DQN the targets move as the model learns, so it can rise while the model gets better.

**Continuing a run.** Start from a saved model with a low exploration rate, so it doesn't begin with fully random
games again, and save to a new file to keep the old one:

```bash
dotnet run -c Release -- --InitialModel ../models/tictactoe-dqn.dat --EpsilonStart 0.2 --ModelPath ../models/tictactoe-dqn-2.dat
```

**Saved files.** Every 2,000 games (`CheckpointInterval`) a checkpoint is saved to `models/checkpoints/`. The final
model is saved at the end, and also when you stop with Ctrl+C: the current game is finished first, and a second
Ctrl+C kills the process without saving.

### Model selection

The API loads the model from `AiEngine:ModelPath` (`appsettings.json`, default `../models/tictactoe-dqn.dat`,
relative to the API project folder) once at startup; restart the API to pick up a newly trained model. To play a
checkpoint, point the setting at it:

```bash
cd AITicTacToe/AITicTacToe.Api
dotnet run --launch-profile http -- --AiEngine:ModelPath=../models/checkpoints/<file>
```

Models are not kept in git, so a fresh clone has none until you run the training. Without a model file the API
logs a warning and the AI plays with an untrained network, which makes legal but poor moves. A file that is not a
model of this network (for example, one saved before the network was changed) stops the API at startup.

`dotnet publish` copies the local `models/tictactoe-dqn.dat` into the published app, and in Production
(`appsettings.Production.json`) the API reads it from there. Publishing without a trained model gives a warning.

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

- **Backend address (frontend)** — in development the frontend calls its own origin and the dev server proxies
  `/api` and `/hubs` to the backend. A production build (`ng build`) calls the backend at the address in
  `src/environments/environment.production.ts`.
- **`Cors:AllowedOrigins` (backend)** — the origins of a frontend hosted elsewhere, e.g. set
  `Cors__AllowedOrigins__0=https://<frontend-host>` as an environment variable. Empty by default, which is all
  development needs.
- **`GET /api/health` (backend)** — answers `Healthy` once the AI model is loaded. The start screen asks it as soon
  as it opens and enables Start when it answers, offering to try again if it doesn't.

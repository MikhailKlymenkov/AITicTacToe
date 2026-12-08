# AITicTacToe

## Structure

- `AITicTacToe/AITicTacToe.Api` — ASP.NET Core Web API (.NET 10)
- `AITicTacToe.WebApp` — Angular frontend (needs Node.js 22.22+, 24.15+ or 26+)

## Running (development)

```bash
# 1. Backend — http://localhost:5231
cd AITicTacToe/AITicTacToe.Api
dotnet run --launch-profile http

# 2. Frontend — http://localhost:4200 (proxies /api to the backend)
cd AITicTacToe.WebApp
npm start
```

# Testing plan

## Current state

| Check | State |
|---|---|
| `python tools/content.py check` | Exists and runs |
| `dotnet test tests/EchoesNorth.Tests` | Exists. Covers missions, dialogue, language and saves outside Unity. |
| Everything that needs Unity | Planned. There is no game to test yet. |

Record real results only. A test that was not run is written as "not run".

## Kinds of test

| Kind | Tool | When |
|---|---|---|
| Content data | `tools/content.py` | Before every commit that touches `content/` |
| Core rules | .NET test project | Every change |
| Scenes and flow | Unity Test Framework, Play Mode | Every milestone |
| Manual playthrough | Checklist below | Every build given to anyone |
| Performance | Unity Profiler on the development laptop | From the prototype on |
| Multiplayer | 2, 4 and 10 clients, with added delay and lost packets | Phase 4 |
| Language | Native readers | Before text is marked reviewed |
| History | Historian and community readers | Per chapter |

## Shared tests for every mission

1. It can be finished by one player from start to results.
2. Each objective completes once and only once.
3. Quitting and loading in the middle returns to a sensible point.
4. All text appears in Sinhala, Tamil and English with nothing cut off.
5. It can be played with keyboard and mouse, and with a gamepad.
6. Subtitles, captions and scene skip work.
7. Content warnings appear where needed.
8. Archive entries show labels and working sources.
9. It meets the performance targets in the architecture.
10. From Phase 4: it can be finished with 2, 4 and 10 players, and a player can leave and return.

Each mission's own tests are in the [mission document](04-campaign-missions.md).

## Prototype acceptance

- Starts on a clean Windows computer without Unity installed
- New game, play, finish, save, quit, continue
- A damaged save shows a clear message and does not crash
- A native reader confirms the Sinhala and Tamil sample text
- Three people who did not build it can finish it without help

## Result template

| Date | Build | Test | Result | Tester | Notes |
|---|---|---|---|---|---|
| 29 December 2026 | No build | Core rules, 20 tests | 20 passed | Claude | .NET 10, outside Unity |

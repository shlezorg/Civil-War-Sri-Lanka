# Testing plan

## Current state

| Check | State |
|---|---|
| `python tools/content.py check` | Exists and runs |
| `dotnet test tests/EchoesNorth.Tests` | Exists. Covers missions, dialogue, language and saves outside Unity. |
| Unity play tests in `game/Assets/Tests` | Exist. Fourteen tests play both scenes and the opening film. The menu keyboard test needs a focused window, so it is skipped in the editor's batch mode and runs in the Windows build. |
| Multiplayer, performance and language review | Planned |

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
| 29 December 2026 | Prototype test build | Unity play tests, 6 tests | 6 passed | Claude | Windows player on the development laptop |
| 29 December 2026 | First Windows build, 105 MB | Starts without errors in the log | Passed | Claude | 20 seconds, without a window |
| 29 December 2026 | First Windows build | Manual playthrough | Played | Project owner | "Totally good", but wanted more detail |
| 29 December 2026 | First Windows build | Gamepad | Not run | | |
| 29 December 2026 | Detailed scene, test build | Unity play tests, 6 tests | 6 passed | Claude | Windows player on the development laptop |
| 29 December 2026 | Second Windows build, 217 MB | Starts without errors in the log | Passed | Claude | 25 seconds, without a window |
| 29 December 2026 | Second Windows build | Manual playthrough, gamepad, frame rate | Not run | | |
| 29 December 2026 | Mission 1 and sound | Core rules and text, 22 tests | 22 passed | Claude | One test checks that no real person is named |
| 29 December 2026 | Mission 1 and sound, test build | Unity play tests, 10 tests | 10 passed | Claude | Windows player on the development laptop. The gamepad was simulated, and only for the first part of Mission 1. |
| 29 December 2026 | Mission 1 and sound | Loudness of the camp inside the game, in the Unity editor | Passed | Claude | Clearly above silence, and silent at volume 0 |
| 29 December 2026 | Third Windows build, 285 MB | Sound sent to Windows, first try | Failed | Claude | Windows could not open the Bluetooth headphones, so Unity ran without sound |
| 29 December 2026 | Third Windows build, 285 MB | Sound sent to Windows, second try | Passed | Claude | Same build, after the headphones worked again. Measured, not listened to. |
| 29 December 2026 | Third Windows build, 285 MB | Manual playthrough, real gamepad, frame rate | Not run | | |
| 29 December 2026 | Fourth Windows build, lamps and dawn sky corrected | Sound sent to Windows | Passed | Claude | The 4 Mission 1 tests passed in the editor just before this build |
| 29 December 2026 | Opening film and Sinhala voices | Core rules and text, 24 tests | 24 passed | Claude | One test checks that every Mission 1, trial scene and menu text has Sinhala |
| 29 December 2026 | Opening film and Sinhala voices, test build | Unity play tests, 14 tests | 14 passed | Claude | Windows player on the development laptop. After that, 14 voice lines were made again. |
| 29 December 2026 | All 59 voice lines | Heard by a Sinhala speech recogniser and compared with the text | Mostly understood | Claude | 18 unclear lines were made again and 14 became clearer. Radio call signs, some names and a last word "සර්" are still often misheard. No person has judged the voices. |
| 29 December 2026 | Fifth Windows build, 293 MB, with film and voices | Starts, and sound is sent to Windows | Passed | Claude | At the menu only, for 20 seconds. The film and the voice clips passed their editor tests just before this build. |
| 30 December 2026 | Mission 2 and deeper voices | Core rules and text, 27 tests | 27 passed | Claude | One test checks that every line spoken in Tamil has Tamil words |
| 30 December 2026 | All 111 voice lines | Pitch of the men | 97 to 129 Hz | Claude | Middle pitch of each man. Before, two of them were at 168 and 174 Hz. |
| 30 December 2026 | The 99 Sinhala lines | Best of several takes, heard by a Sinhala speech recogniser | Mostly understood | Claude | 92 lines have less than 20% of their letters wrong. Some of the other 7 are numbers or the word "සර්". Tamil lines were not checked. No person has judged the voices. |
| 30 December 2026 | Mission 2 and deeper voices, in the Unity editor | Unity play tests, 18 tests | 15 passed, 2 failed, 1 skipped | Claude | Both failures were in the tests themselves. The skipped one needs the Windows player. |
| 30 December 2026 | Sample of seven lines by the men | Heard by the project owner | "Thats good" | Project owner | The other lines, the narrator and the Tamil lines were not in the sample |
| 30 December 2026 | Mission 2, test build | Unity play tests, 18 tests | 17 passed, 1 failed | Claude | Windows player on the development laptop. The menu keyboard test failed. |
| 30 December 2026 | Same code, second test build | The 8 menu and trial scene tests | 8 passed | Claude | The menu keyboard test passed. The first failure was probably the test window losing focus. This was not proven. |
| 30 December 2026 | Sixth Windows build, 351 MB, with Mission 2 | Starts, and sound is sent to Windows | Passed | Claude | At the menu only. The first start took most of 15 seconds before a sound came. |
| 30 December 2026 | The 37 Sinhala lines of Mission 3 | Best of several takes, heard by a Sinhala speech recogniser | Mostly understood | Claude | About 5% of the letters wrong on average, and at most 19% in one line. The 15 Tamil lines were not checked. No person has judged them. |
| 30 December 2026 | Mission 3, in the Unity editor | Played from start to results by a test, with pictures | Passed | Claude | Earlier runs found the sick man walking back and forth, Arul stuck behind the table, and answers too long for their buttons. All were corrected. |
| 30 December 2026 | Missions 1 to 3, test build | Unity play tests, 22 tests | 22 passed | Claude | Windows player on the development laptop |
| 30 December 2026 | Seventh Windows build, 364 MB, with Mission 3 | Starts, and sound is sent to Windows | Passed | Claude | At the menu only |

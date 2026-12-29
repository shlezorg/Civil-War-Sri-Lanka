# Roadmap

Time estimates assume one student working about 12 hours a week. They are rough guesses, and will be corrected after the prototype shows our real speed.

| Milestone | Finished when | Estimate |
|---|---|---|
| **M1 Planning** | Architecture approved, documents reviewed | Approved 29 December 2026. Outside review still to do. |
| **M2a Text test** | Sinhala and Tamil show correctly in a Unity build and a native reader confirms both | 1 week |
| **M2b Prototype** | Menu, one scene, one character, dialogue, three objectives, results, save and load, in a Windows build that passes its tests | 6 to 8 weeks |
| **M3 Core systems** | Every offline system in the architecture works, and a new mission can be added using data and a scene | 4 to 5 months |
| **M4a Two players** | Two computers finish the prototype mission together | 2 months |
| **M4b Up to ten** | Lobby, chat, mute, report and reconnect work, measured at 2, 4 and 10 players | 3 months |
| **M5a Vertical slice** | Mission 3 at close to final quality, with professional translation and outside review | 3 to 4 months |
| **M5b Chapter 1** | Missions 1 to 6 playable | 5 to 6 months |
| **M5c Chapters 2 to 5** | Missions 7 to 30 playable | 18 to 24 months alone, less with a team |
| **M6 Polish** | Final art, sound, voices and cinematics | 8 to 12 months, overlapping M5 |
| **M7 Release preparation** | Functional, performance, network, language and history reviews passed | 3 to 4 months |

**That adds up to roughly four to five years alone.** A full campaign at professional quality normally needs a team. The practical goals for a student are:

1. **The prototype**, in about two months.
2. **The vertical slice**, which can attract artists, translators, historians and funding.
3. **Chapter 1 as a complete release.** Later chapters can follow.

## Phase 2 step by step

1. Free space on drive C, then install Unity Hub and Unity 6.7 LTS.
2. Create the project in `game/` and commit the empty project.
3. Run the Sinhala and Tamil text test. Stop here if it fails.
4. Write `Core`: mission state, commands and events, with tests.
5. Build a grey-box checkpoint scene with movement and camera.
6. Add dialogue and subtitles from the JSON files.
7. Add the three objectives and the results screen.
8. Add saving and loading, including a damaged-file test.
9. Add the main menu, pause menu and language setting.
10. Build for Windows, run the test list and ask three people to play.

## Work that can run alongside

- Ask the veteran for consent, using the form in `private/`.
- Find a historian, a Sinhala translator and a Tamil translator.
- Read sources in full, starting with Chapter 1.
- Find documents about "Nero", or leave the entry pending.

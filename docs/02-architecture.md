# Technical architecture

Version 0.1. Approved by the owner on 29 December 2026.

## The development computer

Inspected on 29 December 2026.

| Part | Found | Meaning |
|---|---|---|
| Laptop | ASUS TUF Gaming FX505DU | |
| Processor | AMD Ryzen 7 3750H, 4 cores | Fine for Unity. Long compiles in Unreal. |
| Graphics | NVIDIA GTX 1660 Ti, 6 GB | Good for our target. Below Epic's recommended 8 GB. |
| Memory | 16 GB | Workable for Unity. Half of Epic's recommended 32 GB. |
| Drive C (SSD) | 31 GB free of 237 GB | Too little. Aim for 60 GB free before installing. |
| Drive D (hard disk) | 192 GB free | Good for archives and backups, slow for an engine |
| Installed | Git 2.56, Git LFS 3.8, VS Code, GitHub Desktop, Python 3.13, Node 22 | |
| Not found | Unity, Unreal, Blender, Visual Studio, .NET SDK | |

The project folder and the GitHub repository were both empty.

## Recommended stack

| Need | Choice |
|---|---|
| Engine | Unity 6.7 LTS |
| Language | C# |
| Rendering | Universal Render Pipeline (URP) |
| Interface and subtitles | UI Toolkit with the Advanced Text Generator |
| Input | Unity Input System |
| Camera and cinematics | Cinemachine and Timeline |
| Multiplayer (Phase 4) | Netcode for GameObjects, with Unity's session, lobby and relay services |
| Saves | Versioned JSON files on the player's computer |
| Backend | None until Phase 4 shows we need one |
| Reading JSON | Newtonsoft.Json, through Unity's package |
| 3D modelling | Blender |
| Target | Windows PC, 1080p at 60 frames per second on this laptop |

The comparison and reasons are in [decision 0001](decisions/0001-engine.md).

## Structure

Dependencies point downwards only.

```
EchoesNorth.UI          Menus, subtitles, archive screens
EchoesNorth.Net         Lobby, sync, chat               (Phase 4)
EchoesNorth.Gameplay    Movement, interaction, cameras, audio
EchoesNorth.Content     Reads and checks the JSON data
EchoesNorth.Core        Mission, dialogue and save rules in plain C#
```

`Core` does not use Unity classes. Its rules can be tested in seconds without opening a scene, and the same rules can run on a host or server later.

## Main systems

| System | Responsibility |
|---|---|
| MissionRunner | Loads a mission, tracks objectives, decides completion |
| DialogueRunner | Plays lines and choices by key |
| LocalizationService | Turns a key and language into text, and falls back to English visibly |
| SaveService | Writes, reads, checks and upgrades saves |
| CampaignProgress | Unlocked missions and remembered choices |
| ArchiveService | Historical entries with labels and sources |
| InteractionSystem | What the player can use right now |
| AudioService | Music, ambience, voices and captions |
| SettingsService | Language, controls, accessibility, graphics |
| SessionService | Lobby, joining, reconnecting (Phase 4) |

## One rule that makes multiplayer possible

Gameplay never changes mission state directly. It sends a **command**, such as "complete objective o02". One **authority** checks the command, changes the state and announces an **event**. The interface and scene react to events.

```
player action -> command -> authority checks -> state changes -> event -> UI and scene
```

In single player, the authority is on the same computer. In multiplayer, it is the host. Mission rules stay the same.

## Data flow

`content/` holds the master files. An editor script will copy them into the Unity project and refuse to build if `tools/content.py check` fails. Text is referred to by key, for example `m03.d01`, and never written in code.

Each Sinhala and Tamil entry has a status: `untranslated`, `machine_draft_unreviewed`, `translated` or `reviewed`. A release build accepts only `reviewed`.

### Sinhala and Tamil text

Both scripts combine and reorder letters. Standard TextMesh Pro has no complex-script shaping, so it cannot be relied on for them. Unity's newer text generator does have shaping and is the default for UI Toolkit in recent versions. The Unity documentation we found does not name Sinhala or Tamil, so **this is unproven**. It is the first thing the prototype tests. If it fails, we compare a third-party text package with moving to Godot or Unreal before building anything else.

## Saves

- One JSON file per profile slot with a version number, date, progress, choices and settings
- Written to a temporary file first, then swapped, with one backup kept
- Older versions are upgraded step by step. A damaged file is reported and the backup is offered.
- In co-op, the host's campaign progresses. Guests receive credit for completed missions.

## Multiplayer plan (Phase 4)

| Topic | Plan |
|---|---|
| Model | One player hosts. Others join by code or matchmaking through a relay, so nobody opens router ports. |
| Validation | The host checks objectives, choices and items. A host could still cheat, which is acceptable for a co-op story. |
| Movement | Each player's own computer controls their movement, with limits checked by the host |
| Reconnecting | A player keeps their place for a few minutes and receives the full state on return |
| Host leaves | The mission saves at the last checkpoint. Moving the host is not in the first version. |
| Text chat | Length limit, rate limit, mute, block and report |
| Reports | Need a small backend and someone to read them. Decide before any public test. |
| Growth | 2 players, then 4, then 10, with measurements at each step |

We found no published player limit for the networking package, so ten players is a goal to be measured.

## Performance targets

| Measure | Target on this laptop |
|---|---|
| Frame time | 16.6 ms at 1080p, medium settings |
| Memory in play | Under 4 GB |
| Mission load | Under 20 seconds from the SSD |
| Crowd | 60 people in Mission 13, more in Mission 29 using simplified models |

These are goals. Nothing has been measured.

## Security and privacy

- No keys or passwords in the repository. Use `.env` locally and the service dashboard for real values.
- Chat, names and save files are treated as untrusted input.
- Collect as little player data as possible. The first version collects none.

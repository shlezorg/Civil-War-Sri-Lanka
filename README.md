# Echoes of the North

A story-driven 3D historical drama set in Sri Lanka between 1983 and 2009, for 1 to 10 players. It is about people, memory and consequences. It is not a combat simulator.

**Status: early development. The first versions of Mission 1 and Mission 2 and one trial scene can be played, with Sinhala voices, Sinhala text and small English subtitles. The Sinhala is a draft that no reader has reviewed. The other 28 campaign missions are not built yet.** See [STATUS.md](STATUS.md) for what is done and what is not.

## Documents

| Document | Purpose |
|---|---|
| [Project specification](docs/00-project-specification.md) | The rules every other document must follow |
| [Game Design Document](docs/01-game-design-document.md) | How the game plays |
| [Architecture](docs/02-architecture.md) | Engine choice, code structure, saves, networking |
| [Character bible](docs/03-character-bible.md) | Generated from `content/characters.json` |
| [30 missions](docs/04-campaign-missions.md) | Generated from `content/missions/` |
| [Source register](docs/05-source-register.md) | Generated from `content/sources.json` |
| [Asset register](docs/06-asset-register.md) | Generated from the mission files |
| [Roadmap](docs/07-roadmap.md) | Milestones and time estimates |
| [Risk register](docs/08-risk-register.md) | What could go wrong and what we do about it |
| [Testing plan](docs/09-testing.md) | How each milestone is checked |
| [Third-party material](THIRD_PARTY.md) | What we use from others, and the licences |
| [Setup](docs/10-setup.md) | Preparing a computer, dependencies and configuration |

## Folders

```
content/         Missions, characters, sources and translations (the master data)
docs/            Planning documents
docs/decisions/  Important technical decisions and their reasons
tools/           Scripts that check content and build documents
game/            Unity project with the playable missions
tests/           Automated tests that run without Unity
server/          Reserved for a later server
assets-source/   Editable art and audio originals (Git LFS)
private/         Personal details awaiting consent, ignored by Git
```

## Running the tests

You need the .NET 10 SDK.

```
dotnet test tests/EchoesNorth.Tests
```

## Checking the content

You need Python 3 and nothing else.

```
python tools/content.py check
python tools/content.py build
```

`check` looks for mistakes, such as a mission outside its chapter's dates or a real person given an invented line. `build` does the same and then rewrites the generated documents.

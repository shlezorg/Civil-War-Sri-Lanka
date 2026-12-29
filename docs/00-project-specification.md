# Project specification

This is the authoritative summary of the project owner's requirements. If another document disagrees with this one, this one wins. Changes need the owner's approval and a note in `docs/decisions/`.

## Fixed requirements

| No. | Requirement | Where it is handled |
|---|---|---|
| R1 | Title: Echoes of the North. Historical 3D story-driven military drama. | [Design](01-game-design-document.md) |
| R2 | Sri Lanka, 1983 to 2009, in five named chapters | [Missions](04-campaign-missions.md) |
| R3 | Exactly 30 missions, each fully specified | [Missions](04-campaign-missions.md), checked by `tools/content.py` |
| R4 | Only Sri Lankan Army characters are playable, and they are fictional | [Characters](03-character-bible.md), checked by the tool |
| R5 | 1 to 10 players. Single player is proved first. | [Architecture](02-architecture.md), [Roadmap](07-roadmap.md) |
| R6 | Text chat is required. Voice chat is optional and late. | [Architecture](02-architecture.md) |
| R7 | Sinhala, Tamil and English, with professional translation | [Architecture](02-architecture.md) |
| R8 | Facts, disputes, fiction and interpretation are clearly separated | [Missions](04-campaign-missions.md), [Sources](05-source-register.md) |
| R9 | No operational instructions, recreated real attacks or graphic violence | [Design](01-game-design-document.md) |
| R10 | Civilian experience and humanitarian consequences are included | Every mission has a section on this |
| R11 | Real figures have no invented private scenes, thoughts or quotations | [Characters](03-character-bible.md), dialogue checked by the tool |
| R12 | "Nero" stays exactly as written, pending verification | [Characters](03-character-bible.md), checked by the tool |
| R13 | The living veteran is honoured as living, and only with his consent | `private/`, [Characters](03-character-bible.md) |
| R14 | Dialogue lives in data files, not in code | `content/localization/` |
| R15 | No secrets in source code | `.gitignore`, [Setup](10-setup.md) |
| R16 | No feature or test result is claimed unless it is real | [STATUS.md](../STATUS.md) |

## Order of authority

1. This specification
2. `content/` data files
3. Documents generated from that data
4. All other documents

## Checklist for every new feature

- Which requirement does it serve?
- Does it keep the timeline and character bible intact?
- Does it work for one player?
- Is all its text localised?
- Is there a test, and has it been run?

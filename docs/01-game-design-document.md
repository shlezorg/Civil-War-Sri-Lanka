# Game Design Document

Version 0.1, 29 December 2026. First draft for review.

## The idea

You live through 26 years of war as ordinary soldiers of the Sri Lankan Army, alongside the civilians they meet. A ledger begins in Mission 1 with thirteen names. By Mission 30 it holds names from every side.

**Theme:** who gets remembered, and who writes the names down.

**Tone:** quiet, human and serious, with humour between friends.

**Audience:** older teenagers and adults in Sri Lanka, the diaspora and elsewhere. A formal age rating comes later.

## Design pillars

1. **People before battles.** Every mission centres on a person who needs something.
2. **Nobody is a symbol.** Communities, armies and parties are made of individuals who disagree.
3. **Honest history.** The game says what is known, what is disputed and what is made up.
4. **Small actions matter.** The player cannot change history. They can change what happens to one family, letter or list.

## What the player does

| Action | Example |
|---|---|
| Move and explore | Search an empty town with its doors open |
| Talk and interpret | Translate between a soldier and a teacher |
| Help | Carry water, support an injured person, share out supplies |
| Coordinate | Work a radio, keep a roster, guide a convoy |
| Observe and record | Compare testimonies, keep a log, fill the ledger |
| Decide | Choose what a report includes |

### No shooting

**This is a proposal that needs the owner's approval.** Soldiers carry period equipment, but the player never aims or fires at a person. Danger is shown through sheltering, protecting others and dealing with what follows.

Reasons:

- It fits the requirement for a historical drama with no attack recreations or combat training.
- It avoids turning real communities into targets, which matters because survivors on all sides are alive.
- It removes weapons, combat AI and hit detection from the project. That saves a lot of work for one developer.

The alternative is limited stylised combat. It would need its own design, more animation and network work, and a much harder review with communities and publishers.

## Shape of a mission

1. A letter, report or voice sets the date and place.
2. Arrival, with time to look around and talk.
3. Four or so objectives, often in any order.
4. A moment of pressure.
5. A quiet closing scene.
6. Results: people helped, names recorded and an archive entry unlocked. No score and no kill count.

Missions should last 15 to 30 minutes, which makes about 8 to 15 hours in total.

## Core systems

**Composure.** The screen edges and sound tighten when a character is under stress. Staying near others and completing small tasks brings calm. There is no health bar.

**Choices and memory.** Some choices are saved and return later. Examples are the reply to Sunil (Missions 5 and 10), the report (12, 18 and 19), Yogarani's house (16 and 21) and Dilhani's log (29 and 30). History itself never changes.

**The ledger.** It is the player's record of names and the final screen of the game.

**Historical archive.** It is unlocked by playing and also open from the main menu. Every entry shows its label (fact, disputed, interpretation or fiction) and its sources.

**Failure.** Missing a goal changes the scene and does not restart the mission, except where the player leaves the area.

## Campaign

| Chapter | Years | Missions | Movement of the story |
|---|---|---|---|
| 1. The Beginning | 1983–1987 | 1–6 | Recruits learn what they are part of |
| 2. Three Flags | 1987–1990 | 7–12 | Other armies come and go, and violence reaches home |
| 3. Years of Division | 1990–2001 | 13–20 | Loss becomes ordinary |
| 4. The Fragile Peace | 2002–2006 | 21–25 | Doors reopen, then close |
| 5. The Last Chapter | 2006–2009 | 26–30 | The end, and what is left |

Full detail is in the [mission document](04-campaign-missions.md).

## Playing together

- One to ten players share a mission. Everyone sees the same objectives.
- Each mission has a lead. Other players choose a named Army character present in that mission or a section member they can name. This keeps the story consistent when ten people play.
- Work is divided by role, and no role requires a second player when someone plays alone.
- Important choices use a vote. The host breaks a tie.
- Sensitive scenes turn off emotes and move chat to a corner of the screen.
- Players can mute, block and report. Chat carries a clear code of conduct, because this subject will attract abuse.

## Interface

- Main menu: Continue, New Game, Play Together, Archive, Settings, Credits, Quit
- In play: objective, subtitle, interaction prompt and nothing else by default
- Pause menu, mission results, character profiles, lobby and settings
- Sinhala, Tamil and English can be changed at any time

## Accessibility

- Subtitle size, background and speaker names
- Captions for important sounds, and visual versions of audio cues
- Remappable controls, keyboard and gamepad, hold or toggle
- Colour is never the only signal
- Camera shake and flashes can be turned off
- Timing assist, puzzle skip and scene skip
- Content warnings before difficult missions, with a written summary for anyone who skips

## Look and sound

Stylised realism: believable proportions, simplified surfaces and strong light. It suits a small team, runs on modest computers and ages slowly. Reference work must be specific to each year and place.

Music is sparse and original. Mission 29 has none.

## Sensitive content rules

- No gore, no slurs, no real attack from the attacker's viewpoint
- No instruction that would work in reality for weapons, explosives, mines or tactics
- No real private person is shown as a character without consent. Victims in well-documented cases may be named respectfully in the archive, after survivor-centred review.
- Real political and military figures appear only through public, documented moments
- Disputed events show the competing accounts together
- Before release, each chapter is reviewed by a historian and by Sinhalese, Tamil and Muslim readers. Missions 13, 19 and 29 also need survivor-centred review.

## First playable prototype

The prototype uses a small original scene set at the Mission 3 checkpoint, with Nimal as the character. It has movement, camera, one conversation with subtitles in three languages, three objectives, a completion screen and saving. It uses simple blocks instead of finished art and says so on screen.

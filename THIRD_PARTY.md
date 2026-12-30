# Third-party material

"Free to download" does not mean "free to use". Nothing from another repository enters the game unless its licence allows it and it is listed here.

| Item | Used for | Source | Licence | Added |
|---|---|---|---|---|
| Noto Sans | English text | [google/fonts](https://github.com/google/fonts/tree/main/ofl/notosans) | SIL OFL 1.1 | 29 December 2026 |
| Noto Sans Sinhala | Sinhala text | [google/fonts](https://github.com/google/fonts/tree/main/ofl/notosanssinhala) | SIL OFL 1.1 | 29 December 2026 |
| Noto Sans Tamil | Tamil text | [google/fonts](https://github.com/google/fonts/tree/main/ofl/notosanstamil) | SIL OFL 1.1 | 29 December 2026 |
| Microsoft Rocketbox: ten people and twenty animations | Everyone in the prototype | [microsoft/Microsoft-Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox) | MIT | 29 December 2026 |
| Ground067, Asphalt026C, CorrugatedSteel005, Planks012, Wood049, Fabric030, ThatchedRoof001A, Concrete034 | Earth, road, roofs, wood, cloth and plaster | [ambientCG](https://ambientcg.com) | CC0 | 29 December 2026 |
| Kloofendal 48d Partly Cloudy (Pure Sky) | Sky | [Poly Haven](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky) | CC0 | 29 December 2026 |
| Kenney Impact Sounds, RPG Audio and Interface Sounds: 28 of the sounds | Footsteps, wood, metal, cloth, books and buttons | [kenney.nl](https://kenney.nl/assets), downloaded from the copy at [ETdoFresh/kenney.nl](https://github.com/ETdoFresh/kenney.nl) | CC0 | 29 December 2026 |
| SinhalaVITS-TTS voices M1 and F1, by Dialog Axiata PLC and the Dialog-UoM Research Lab | Making the spoken Sinhala lines | [huggingface.co/dialoglk](https://huggingface.co/dialoglk) | MPL-2.0 | 29 December 2026 |
| Indic-TTS Tamil voices, by AI4Bharat | Making the spoken Tamil lines | [AI4Bharat/Indic-TTS](https://github.com/AI4Bharat/Indic-TTS) | MIT | 29 December 2026 |

The voice models are not in this repository or in the game. Only the spoken lines that `assets-source/make_voices.py` made with them are. Each character has a voice of its own, made by changing the pitch, pace, depth and roughness of one of these voices. The people who lent their voices to the models are not actors in this game, and no real person of the story is imitated. One article calls the release non-commercial, while the pages of the models state MPL-2.0. Ask Dialog before the game is sold.

The Rocketbox licence is in `game/Assets/Art/Licences/`. We changed this material:

- The clothes, skin, eyes and hair were repainted by `assets-source/repaint_people.py`. Camouflage, flags, names and badges were removed.
- The drinking tube of the soldier's water pack was removed, and the pack was made flatter and plain.
- Legs hidden under a saree or sarong were left out.
- The sky was turned, and its sun was made less bright, by `assets-source/soften_sky.py`. The night and dawn skies of Mission 1 are our own work, made by `assets-source/make_night_sky.py`.

The sarees, sarong, bus, buildings, barrier, palms, luggage and ground are our own work, and so are the houses, shops, school, railway, trees and smoke of Mission 2, and the table, boxes and wide lagoon of Mission 3. They are made by code in `game/Assets/Editor/` and `assets-source/make_cloth.py`.

Water, wind, birds, crows, insects, frogs, engines, the generator, radio noise, the pencil, the sea, fire, the distant crowd and knocking are our own work. The crowd has no words. `assets-source/make_sounds.py` calculates them, and no recording is used. The Kenney licence texts are beside the sounds in `game/Assets/Audio/Kenney/`, and some files were renamed.

The font licences are beside the fonts in `game/Assets/Fonts/`. The fonts themselves are unmodified, but the files were renamed.

The starting project and render settings come from Unity's own Universal 3D template and are used under the Unity terms.

Newtonsoft.Json and xUnit are downloaded by the test project and are not stored in this repository. Newtonsoft.Json will also ship in the game through Unity's own package.

## Rules

- Accept: CC0, MIT, BSD, Apache 2.0, SIL OFL, and CC BY with credit
- Ask first: GPL, LGPL and CC BY-SA, because they can put conditions on our own work
- Refuse: no licence stated, non-commercial, no-derivatives, or taken from another game

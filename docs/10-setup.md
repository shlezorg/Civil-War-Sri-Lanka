# Setup

## Now, for planning work

- Git with Git LFS (already installed on the development laptop)
- Python 3 (already installed)

Run `python tools/content.py check` in the project folder. It only reads files.

## Before Phase 2

Wait until the architecture is approved.

1. **Free about 60 GB on drive C.** Windows Settings, System, Storage shows what uses the space. Decide yourself what to remove. The 60 GB is our estimate with working room, not an official figure.
2. **Install Unity Hub** from [unity.com/download](https://unity.com/download) and sign in with your own Unity account. Check that you qualify for the Personal plan.
3. **In Unity Hub, install Unity 6.7 LTS** with Windows Build Support (IL2CPP). Leave out Android, iOS and Web.
4. **Install the .NET SDK** and, in VS Code, the Unity extension.
5. **Create the project** with the Universal 3D template. The exact steps for placing it in `game/` will be given at that point.

Check the [Unity 6.7 system requirements](https://docs.unity.com/en-us/engine/6000.7/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements) first.

Blender is needed only when we start making models.

## Dependencies

| Dependency | Needed from | Why |
|---|---|---|
| Python 3 | Now | Content checker, standard library only |
| Git LFS | Phase 2 | Large art and audio files |
| Unity 6.7 LTS | Phase 2 | Engine |
| Input System, Cinemachine, Timeline, Test Framework | Phase 2 | Controls, camera, scenes, tests |
| Netcode for GameObjects and multiplayer services | Phase 4 | Co-op |

Add a package only when a feature needs it, and add it to this table in the same commit.

## Configuration and secrets

Nothing needs a key today. From Phase 4, copy `.env.example` to `.env` and fill it in on your own computer. Git ignores `.env`. If a key is ever committed, cancel it at the provider first, because deleting the file does not remove it from Git history.

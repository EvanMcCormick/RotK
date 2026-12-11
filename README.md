# Rewards of the Kingdom

*A Bible-based game for the whole family*, for 2–6 players aged 8 and up.

Rev. David A. Wagner of Fountain Family Games in Windsor, Ontario created *Rewards of the Kingdom* in the 1980s. Players receive the Gospel on the Gospel Road, walk the Path of Life, and gather stars and crowns. Along the way they face Temptation Sidetracks and Paths of Sin, until the Rapture card ends the game. The original was hand-drawn on drafting film and refined through eight blueprint revisions. This project brings it to PC and mobile with the family's blessing.

## Repository layout

| Folder | Contents |
|---|---|
| `engine/` | The rules engine, in plain C# (netstandard2.1), with xUnit tests. Building it copies the DLL and the data into Unity. |
| `game/` | The Unity 6 (URP) project: presentation, UI and platform builds. |
| `data/` | The board map and card data as JSON. This is the single source of truth for the game's content. |
| `tools/` | Python scripts for board and card images. |
| `docs/` | The design, plans, numbered rules (`docs/rules/RULES.md`) and review material. |
| `Reference Material/` | Scans and photos of the original board, rules and cards. |

## Getting started

New to the project? **[CONTRIBUTING.md](CONTRIBUTING.md)** walks through everything step by step: prerequisites, cloning with Git LFS, installing Unity 6000.7.0f1, building the engine, opening the project, and connecting Claude to Unity and Blender.

## Running the tests

```powershell
dotnet test engine/RotK.sln
```

## Opening the Unity project

Build the engine first; the build copies `RotK.Engine.dll` and the `data/` JSON into `game/Assets/_Project/`. Those copies are generated, so they aren't committed.

```powershell
dotnet build engine/RotK.sln
```

Then open `game/` with Unity 6000.7.0f1 and play `Assets/_Project/Scenes/Main.unity`. The scene holds only a camera, a light and the `App` object; everything else (board, tokens, interface) is built from code in `Assets/_Project/Scripts/`. The menu item **RotK > Rebuild Main Scene** regenerates it.

## Building the players

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -quit -projectPath game -executeMethod RotKBuild.BuildWindows -logFile build.log
```

Use the path where Unity Hub installed 6000.7.0f1 (the default is shown). Close the editor first, since Unity opens a project in only one editor at a time. This writes `dist/windows/RotK.exe`. `RotKBuild.BuildAndroid` (with `-buildTarget Android`) writes `dist/RotK-Christmas.apk`. `dist/` isn't committed.

To check a build without the editor, run it with `-rotk-shots <folder>`. It saves screenshots of the menus and of a pass-and-play game between autopiloted players, then quits.

## Scripture read-aloud

`tools/tts/generate_scripture.ps1` writes one clip per Scripture card to `game/Assets/_Project/Resources/Audio/Scripture/` (`S001.wav` …) with the offline Windows voice "Microsoft Richard". Re-run it after editing `data/cards/scripture.json`. A recorded narrator can replace any clip by saving a file with the same name.

## 3D models

`art/blender/pieces.blend` holds the pawn and the die. They're exported as FBX to `game/Assets/_Project/Resources/Models/`.

## Status

The Christmas 2026 prototype is playable on Windows. It has pass-and-play for 2–6 players, computer players (normal and easy), the original board photo and the handwritten card scans. See `docs/plans/2026-12-10-christmas-prototype.md`. The rules that the original material leaves unclear use temporary answers drawn from the KJV, listed in `docs/rules/RULES.md` (G1–G13) and `docs/family/README-family.txt`.

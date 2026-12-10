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

## Running the tests

```powershell
dotnet test engine/RotK.sln
```

## Opening the Unity project

Build the engine first; the build copies `RotK.Engine.dll` and the `data/` JSON into `game/Assets/_Project/`. Those copies are generated, so they aren't committed.

```powershell
dotnet build engine/RotK.sln
```

Then open `game/` with Unity 6000.7.0f1.

## Status

The Christmas 2026 prototype is in progress: local pass-and-play and play against bots. See `docs/plans/2026-12-10-christmas-prototype.md`.

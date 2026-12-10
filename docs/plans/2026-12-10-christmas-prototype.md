# Christmas Prototype Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task by task.

**Goal:** By December 23, 2026, have a playable local prototype of *Rewards of the Kingdom* for the Wagner family at Christmas. It supports pass-and-play and solo against bots, runs on Windows (and Android if time allows), and uses David's real board photo and his handwritten card scans.

**Architecture:** This follows the approved design in `docs/plans/2026-12-10-rotk-unity-design.md`.
- A plain C# rules engine (`engine/`, netstandard2.1) is developed test-first with `dotnet test`. It runs every rule, using seeded randomness, and its build copies the DLL into Unity.
- The game data (`data/board.json` and `data/cards/*.json`) is JSON that people can review. The same build step copies it into Unity's `Resources`.
- The Unity 6 URP project (`game/`) only plays back engine events: the board photo on a 3D table, tokens moving between the mapped space coordinates, and card scans shown as card faces.

**Tech stack:**
- Unity 6000.7.0f1 with URP 17.7 and uGUI
- .NET 10 SDK, with xUnit for tests
- Newtonsoft.Json 13 (the NuGet package in the engine, and `com.unity.nuget.newtonsoft-json` in Unity)
- Python 3.13 with OpenCV 5 and Pillow, for the image tools
- Blender 5.2 through the Blender MCP tools
- GitHub Actions

**Out of scope for Christmas:** online play, the premium board redraw, typeset cards, text-to-speech, store builds, the tutorial and macOS or iOS builds.

---

## Schedule

| Days | Phase | Outcome |
|---|---|---|
| Dec 10–11 | A: Foundation | Godot removed, Unity and engine projects building, CI running |
| Dec 11–14 | B: Data | `RULES.md`, rectified board image, `board.json`, card data and scans |
| Dec 13–18 | C: Engine | Full rules engine, bots, and a 10,000-game simulation passing |
| Dec 17–21 | D: Unity | Playable pass-and-play and solo games |
| Dec 19–21 | E: 3D | Tokens, die and table from Blender |
| Dec 21–23 | F: Ship | Windows build, Android APK, family-style playtest, fixes |
| Dec 24 | Buffer | |

Phases overlap on purpose. Engine work starts as soon as the first board spaces are mapped.

## Conventions

- **Branch:** `proto/christmas`, created from `design/unity-reimagining`.
- **Commits:** small and frequent, using gitmoji like the existing history. Each ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Python** scripts live in `tools/`, take paths as arguments, and run with `python -I`.
- **Rule IDs:** every rule in `docs/rules/RULES.md` has an ID such as `R8.1`. Engine tests cite it in their name or a comment, for example `R8_1_LandingOnSidetrackEntranceStartsDetour`.
- **Gaps:** a gap or interpretation (`G#`) is never silently "fixed". If Derek answers issue #2, update `RULES.md` first, then the tests, then the code.

---

# Phase A: Foundation

### Task A1: Branch and remove Godot

**Files:**
- Delete: `project.godot`, `icon.svg`, `Rewards of the Kingdom.csproj`, `Rewards of the Kingdom.sln`, `Scenes/`, `Scripts/`, `start-godot-mcp.cmd`, `.vscode/mcp.json`, `tools/rcedit-x64.exe`, `Assets/images/`, every `*.import` file
- Move: `Assets/music/ROTK1.mp3` and `Assets/music/ROTK2.mp3` to `music/` for now. They go into Unity in Task A4.
- Modify: `README.md`

**Step 1:** Create the branch: `git checkout design/unity-reimagining && git checkout -b proto/christmas`

**Step 2:** Delete the files:
```bash
git rm -r -q project.godot icon.svg "Rewards of the Kingdom.csproj" "Rewards of the Kingdom.sln" Scenes Scripts start-godot-mcp.cmd .vscode/mcp.json tools/rcedit-x64.exe Assets/images
git ls-files '*.import' -z | xargs -0 git rm -q
mkdir -p music && git mv Assets/music/ROTK1.mp3 music/ && git mv Assets/music/ROTK2.mp3 music/
```

**Step 3:** Check that nothing Godot-related is left. `git ls-files | grep -Ei 'godot|\.import$|\.tscn|\.uid$'` should print nothing.

**Step 4:** Replace `README.md` with: the game's name, one paragraph about David and Fountain Family Games, the layout (`engine/`, `game/`, `data/`, `tools/`, `docs/`, `Reference Material/`), and how to run the tests (`dotnet test engine/RotK.sln`).

**Step 5:** Commit: `🔥 Remove Godot project`

### Task A2: Git LFS and ignores

**Files:**
- Modify: `.gitattributes`, `.gitignore`

**Step 1:** Replace `.gitattributes` with the following. Files already in history stay as they are; we don't rewrite history.
```
* text=auto
*.cs text eol=lf
*.json text eol=lf
*.md text eol=lf
*.unity text eol=lf merge=unityyamlmerge
*.prefab text eol=lf merge=unityyamlmerge
*.asset text eol=lf merge=unityyamlmerge
*.meta text eol=lf
*.png filter=lfs diff=lfs merge=lfs -text
*.jpg filter=lfs diff=lfs merge=lfs -text
*.psd filter=lfs diff=lfs merge=lfs -text
*.tga filter=lfs diff=lfs merge=lfs -text
*.exr filter=lfs diff=lfs merge=lfs -text
*.fbx filter=lfs diff=lfs merge=lfs -text
*.glb filter=lfs diff=lfs merge=lfs -text
*.blend filter=lfs diff=lfs merge=lfs -text
*.mp3 filter=lfs diff=lfs merge=lfs -text
*.wav filter=lfs diff=lfs merge=lfs -text
*.ogg filter=lfs diff=lfs merge=lfs -text
*.apk filter=lfs diff=lfs merge=lfs -text
```
Leave `Reference Material/**` out of LFS. Those files are already committed as regular files, so leaving them alone avoids churn.

**Step 2:** Add this to `.gitattributes`: `"Reference Material/**" -filter -diff -merge`

**Step 3:** Replace `.gitignore` with:
```
# Unity
/game/[Ll]ibrary/
/game/[Tt]emp/
/game/[Oo]bj/
/game/[Bb]uild/
/game/[Bb]uilds/
/game/[Ll]ogs/
/game/[Uu]ser[Ss]ettings/
/game/*.csproj
/game/*.sln
/game/*.slnx
/game/.vs/
/game/.idea/
*.pidb.meta
*.pdb.meta
*.mdb.meta
# .NET
bin/
obj/
*.user
# Python
__pycache__/
.pytest_cache/
# OS
Thumbs.db
.DS_Store
# Build output
/dist/
```

**Step 4:** Run `git lfs install --local`.

**Step 5:** Commit: `🔧 Configure Git LFS and Unity/.NET ignores`

### Task A3: Create the Unity project

**Files:**
- Create: `game/`, generated from the URP blank template

**Step 1:** Create the project. Run this in PowerShell; it takes about 2–5 minutes, so run it in the background.
```powershell
$ed = "D:\Unity Hub\editor\6000.7.0f1\Editor"
& "$ed\Unity.exe" -batchmode -quit -createProject "D:\Github\RotK\game" `
  -cloneFromTemplate "$ed\Data\Resources\PackageManager\ProjectTemplates\com.unity.template.urp-blank-17.3.2.tgz" `
  -logFile "$env:TEMP\rotk-unity-create.log"
```

**Step 2:** Check the result. `game/ProjectSettings/ProjectVersion.txt` should contain `m_EditorVersion: 6000.7.0f1`, and `game/Packages/manifest.json` should list `com.unity.render-pipelines.universal`.

**Step 3:** Set the project identity in `ProjectSettings` through a batch-mode method. Because the method runs in Task A4, add the settings to the bootstrap script there instead:
- company name: `Fountain Family Games`
- product name: `Rewards of the Kingdom`
- application identifier: `com.fountainfamilygames.rewardsofthekingdom`

**Step 4:** Commit `game/Assets`, `game/Packages` and `game/ProjectSettings`: `🎉 Create Unity 6 URP project`

### Task A4: Bootstrap packages, settings and folders

**Files:**
- Create: `game/Assets/_Project/Editor/Bootstrap.cs`
- Create folders: `game/Assets/_Project/{Scripts,Scenes,Art/Board,Art/Cards,Art/Models,Audio/Music,Resources/Data,Plugins/RotK.Engine}`
- Move: `music/*.mp3` to `game/Assets/_Project/Audio/Music/`

**Step 1:** Write `Bootstrap.cs`:
```csharp
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

public static class Bootstrap
{
    static AddAndRemoveRequest _request;

    // Run with: Unity.exe -batchmode -projectPath game -executeMethod Bootstrap.Run -logFile <log>
    // Leave out -quit: the method exits the editor itself when the package request finishes.
    public static void Run()
    {
        PlayerSettings.companyName = "Fountain Family Games";
        PlayerSettings.productName = "Rewards of the Kingdom";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.fountainfamilygames.rewardsofthekingdom");
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.fountainfamilygames.rewardsofthekingdom");
        AssetDatabase.SaveAssets();

        _request = Client.AddAndRemove(new[] { "com.unity.nuget.newtonsoft-json", "com.unity.test-framework" }, null);
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (!_request.IsCompleted) return;
        EditorApplication.update -= Poll;
        if (_request.Status == StatusCode.Success)
        {
            Debug.Log("[Bootstrap] Packages added.");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError("[Bootstrap] " + _request.Error.message);
            EditorApplication.Exit(1);
        }
    }
}
#endif
```

**Step 2:** Run it:
```powershell
& "D:\Unity Hub\editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\Github\RotK\game" -executeMethod Bootstrap.Run -logFile "$env:TEMP\rotk-bootstrap.log"; $LASTEXITCODE
```
It should print `0`, and `manifest.json` should now contain `com.unity.nuget.newtonsoft-json`.

**Step 3:** Create the folders, each with a `.gitkeep`. Move the music with `git mv`.

**Step 4:** Check that the project compiles:
```powershell
& "D:\Unity Hub\editor\6000.7.0f1\Editor\Unity.exe" -batchmode -quit -projectPath "D:\Github\RotK\game" -logFile "$env:TEMP\rotk-compile.log"; $LASTEXITCODE
```
It should print `0`, and `Select-String "error CS" $env:TEMP\rotk-compile.log` should find nothing.

**Step 5:** Commit: `🔧 Bootstrap Unity packages, identity and folders`

### Task A5: Engine solution and CI

**Files:**
- Create: `engine/RotK.sln`, `engine/src/RotK.Engine/RotK.Engine.csproj`, `engine/src/RotK.Engine/Polyfills/IsExternalInit.cs`
- Create: `engine/tests/RotK.Engine.Tests/RotK.Engine.Tests.csproj`, `engine/tests/RotK.Engine.Tests/SmokeTests.cs`, `engine/tests/RotK.Engine.Tests/RepoPaths.cs`
- Create: `.github/workflows/engine-tests.yml`

**Step 1:** Scaffold the solution:
```bash
dotnet new sln -n RotK -o engine --format sln
dotnet new classlib -n RotK.Engine -o engine/src/RotK.Engine -f netstandard2.1
dotnet new xunit -n RotK.Engine.Tests -o engine/tests/RotK.Engine.Tests
dotnet sln engine/RotK.sln add engine/src/RotK.Engine engine/tests/RotK.Engine.Tests
dotnet add engine/tests/RotK.Engine.Tests reference engine/src/RotK.Engine
dotnet add engine/src/RotK.Engine package Newtonsoft.Json --version 13.0.3
rm engine/src/RotK.Engine/Class1.cs engine/tests/RotK.Engine.Tests/UnitTest1.cs
```

**Step 2:** Replace `RotK.Engine.csproj` with the following. The build copies the DLL and the data into Unity. Newtonsoft is not copied, because Unity supplies its own.
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>enable</Nullable>
    <RootNamespace>RotK.Engine</RootNamespace>
    <GenerateDocumentationFile>false</GenerateDocumentationFile>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>
  <PropertyGroup>
    <UnityProject>$(MSBuildThisFileDirectory)../../../game/Assets/_Project/</UnityProject>
  </PropertyGroup>
  <ItemGroup>
    <GameData Include="$(MSBuildThisFileDirectory)../../../data/**/*.json" />
  </ItemGroup>
  <Target Name="CopyToUnity" AfterTargets="Build" Condition="Exists('$(UnityProject)')">
    <Copy SourceFiles="$(TargetPath)" DestinationFolder="$(UnityProject)Plugins/RotK.Engine/" SkipUnchangedFiles="true" />
    <Copy SourceFiles="@(GameData)" DestinationFolder="$(UnityProject)Resources/Data/%(RecursiveDir)" SkipUnchangedFiles="true" />
  </Target>
</Project>
```

**Step 3:** Write `Polyfills/IsExternalInit.cs`, which lets records compile on netstandard2.1:
```csharp
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
```

**Step 4:** Write `RepoPaths.cs` in the test project:
```csharp
using System.IO;

namespace RotK.Engine.Tests
{
    public static class RepoPaths
    {
        public static string Root
        {
            get
            {
                var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
                while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "data")))
                    dir = dir.Parent;
                return dir?.FullName ?? throw new DirectoryNotFoundException("Could not find repo root (folder containing data/).");
            }
        }

        public static string Data(params string[] parts) => Path.Combine(Root, Path.Combine("data", Path.Combine(parts)));
    }
}
```
Then create `data/.gitkeep` so the root can be found before any data exists.

**Step 5:** Write `SmokeTests.cs`, which should fail to compile until Step 6:
```csharp
using Xunit;

namespace RotK.Engine.Tests
{
    public class SmokeTests
    {
        [Fact]
        public void EngineAssemblyHasVersion() => Assert.Equal("RotK.Engine", typeof(RotK.Engine.EngineInfo).Assembly.GetName().Name);
    }
}
```

**Step 6:** Write `engine/src/RotK.Engine/EngineInfo.cs`:
```csharp
namespace RotK.Engine
{
    public static class EngineInfo
    {
        public const string RulesVersion = "original-1980s+interpretations-2026-12";
    }
}
```

**Step 7:** Run `dotnet test engine/RotK.sln`. It should report `Passed! - Failed: 0, Passed: 1`, and `game/Assets/_Project/Plugins/RotK.Engine/RotK.Engine.dll` should exist.

**Step 8:** Write `.github/workflows/engine-tests.yml`:
```yaml
name: engine-tests
on:
  push:
    paths: ["engine/**", "data/**", ".github/workflows/engine-tests.yml"]
  pull_request:
jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
        with:
          lfs: false
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: "10.0.x"
      - run: dotnet test engine/RotK.sln --configuration Release
```

**Step 9:** Open Unity in batch mode again to check that it imports the DLL cleanly, using the command from Task A4 Step 4. Exit code should be `0`.

**Step 10:** Commit: `✅ Add rules engine solution, Unity copy step and CI`

---

# Phase B: Data

### Task B1: Write `docs/rules/RULES.md`

**Files:**
- Create: `docs/rules/RULES.md`

**Step 1:** Write the file with the content below. It's built from the rules typescript (pages 1–5 and 7), the Word file, the board and the cards. Status tags:
- **[O]** original rule
- **[I]** our interpretation, pending Derek
- **[D]** digital adaptation

```markdown
# Rewards of the Kingdom: Rules Reference (Digital Edition)

Sources: the original rules typescript (pages 1–5 and 7; page 6 is missing), the board and the cards.
Tags: [O] original, [I] interpretation pending confirmation (see Gaps), [D] digital adaptation.

## R1 Components and setup
- R1.1 [O] 2–6 players, one token each, one six-sided die.
- R1.2 [O] Shuffle the Activity deck with the Rapture card mixed in. Shuffle the Fruit and Scripture decks. Place all three face down.
- R1.3 [O] Star points come in 5, 10, 25 and 50 denominations. [D] Shown as a running star total per player.
- R1.4 [O] There are five crowns: Righteousness, Life, Glory, Incorruption and Rejoicing. [I] Names to be confirmed from the crown cards. Each player can receive each crown once.

## R2 Turn order and turns
- R2.1 [O] Each player rolls the die. The highest roll goes first, and play continues clockwise. [I] Tied highest rollers roll again.
- R2.2 [O] On their turn, a player rolls the die, moves forward that many spaces, and resolves the space they land on.

## R3 Gospel Road and the Crown of Righteousness
- R3.1 [O] All tokens start at GOSPEL ROAD.
- R3.2 [O] The Crown of Righteousness is received at the entrance to the PATH OF LIFE.
- R3.3 [O] No stars can be gained before a player holds the Crown of Righteousness.
- R3.4 [I] Before Righteousness, a player does not collect Fruit, Scripture or keepable Activity cards. Movement effects on drawn Activity cards still apply.

## R4 Stars
- R4.1 [O] A player who lands directly on a bonus-point (star) corner gains the stars printed there.
- R4.2 [O] Activity cards that show a star value give those stars when drawn, subject to R3.3.
- R4.3 [O] Stars, once gained, are never lost.
- R4.4 [O] Crown cards carry a star value, which counts toward the final score.

## R5 Crowns
- R5.1 [O] Passing over a crown space gains that crown. Landing on it exactly is not required.
- R5.2 [D] Crowns are awarded automatically, so a crown can never be "missed".

## R6 Activity cards
- R6.1 [O] Landing on an Activity space draws an Activity card. Follow its directions.
- R6.2 [O] If a card applies to all players, each player in clockwise order resolves it, including whatever space they land on. [D] The order starts with the player to the drawer's left and ends with the drawer.
- R6.3 [O] Keepable cards, such as Instant Means of Escape, go into the player's hand.
- R6.4 [O] The Rapture card ends the game at once (see R11).

## R7 Scripture cards
- R7.1 [O] Landing on a Scripture space draws a Scripture card. It is read aloud, then added to the hand.
- R7.2 [O] A player holding 3 Scripture cards may hand them in to cancel a Temptation Sidetrack or Path of Sin trip, unless an Activity card directs otherwise. The cards go to the bottom of the deck.
- R7.3 [O] After cancelling, the player stays where they are and continues on their next normal turn.

## R8 Temptation Sidetracks
- R8.1 [O] Landing directly on a Temptation Sidetrack means going to the end of the sidetrack and coming back to where you strayed, unless one of these applies:
  - (b) the player hands in 3 Scripture cards
  - (c) the player lands on an Instant Escape space
  - (d) the player plays an Instant Means of Escape Activity card
  - (e) the player plays an appropriate Fruit of the Spirit card
- R8.2 [I] Passing over a sidetrack entrance has no effect.
- R8.3 [I] Later rolls move the token along the sidetrack lane to its end, back along it to the entrance, then on along the main path. Overflow from a roll carries over.
- R8.4 [I] Landing on an Instant Escape space in the lane returns the token to the entrance at once.

## R9 Paths of Sin (partly missing: G1)
- R9.1 [O] Landing directly on a Path of Sin means going to the end of it and coming back to where you strayed.
- R9.2 [I] Escapes: (b) hand in 3 Scripture cards (R7.2 already names Paths of Sin), (c) land on an Instant Escape space, (d) play an Instant Means of Escape card. A Fruit card does **not** cancel a Path of Sin: fruit resists temptation, but once in sin only God's Word restores (Psalm 119:11; 1 John 1:9). Lane movement follows R8.3–R8.4.

## R10 Fruit of the Spirit (missing: G2)
- R10.1 [I] Landing on a Fruit space draws a Fruit card, which goes into the hand.
- R10.2 [O] Each Fruit card names an Activity card it cancels (for example, Love cancels Hate). [I] When the drawer reveals that Activity card, they may play the matching Fruit card to cancel all its effects. The Fruit card then goes to the bottom of the deck.
- R10.3 [I] The "appropriate" fruit for any Temptation Sidetrack (R8.1e) is **Temperance** (self-control; Galatians 5:23, 1 Corinthians 9:25).
- R10.4 [I] Each other fruit cancels the Activity cards that show its opposing work of the flesh (Galatians 5:19–21), following the Love/Hate pattern on the cards.

## R11 Rapture
- R11.1 [O] When the Rapture card is drawn, the game ends at once.
- R11.2 [O] Players on a Path of Sin lose: they cannot win and score 0.
- R11.3 [O] Players on a Temptation Sidetrack lose every crown except Righteousness and keep their stars. They get no card bonus.

## R12 The end of the Path of Life
- R12.1 [O] The final spaces, in order: Promoted to Glory, the Graveyard picture, the extra space, the Gates of the Heavenly City, Heaven.
- R12.2 [O] Once Promoted to Glory, a player is unaffected by any Activity card that would move them back. [I] This applies to every player who reaches the space, not only the first (G7).
- R12.3 [O] A player must enter Heaven with an exact roll. [I] If the roll is too high, the token does not move.
- R12.4 [O] When the first player enters Heaven, the die is rolled: odd gives 5 more minutes of play, even gives 10. [D] This is a real on-screen countdown.
- R12.5 [I] Players in Heaven take no further turns.

## R13 End of the game
- R13.1 [O] The game ends at the first of these: the Rapture card is drawn, every player is in Heaven, or the R12.4 timer runs out.

## R14 Scoring
- R14.1 [O] Score = stars + the star values of held crowns.
- R14.2 [O] +5 for each Scripture or Fruit card held at the end. [I] 5, not 15 (G3).
- R14.3 [O] +150 for holding all the Fruit of the Spirit. [I] That means one card of each of the 9 fruits (Galatians 5:22–23).
- R14.4 [O] Ties are settled by a die roll, and the highest roll wins. [D] Tied players roll automatically.

## Digital adaptations
- D1 The app acts as Steward: it does all the bookkeeping, refereeing and scoring.
- D2 Crowns are awarded automatically.
- D3 Star totals are shown as numbers instead of star cards.
- D4 Scripture is "read aloud" by showing the card. Text-to-speech comes after the prototype.

## Gaps (questions for Derek and David: GitHub issue #2)
The interpretations for G1 and G2 are drafted from Scripture and Pentecostal Assemblies of Canada (PAOC) teaching, as Derek suggested. They stand until David or the family confirm or correct them.
- G1 How do you escape a Path of Sin? Are there penalties beyond R9.1?
- G2 How are Fruit of the Spirit cards played (page 6 is missing)?
- G3 Is the card bonus 5 points or 15?
- G4 Do Activity cards drawn before Righteousness still move tokens (R3.4)?
- G5 What happens on an overshoot into Heaven (R12.3)?
- G6 How does movement on a sidetrack or Path of Sin lane work (R8.3)?
- G7 Does Promoted to Glory apply to the first player only, or to everyone?
```

**Step 2:** Add G4–G7 as a comment on issue #2. This needs the user's approval before posting.

**Step 3:** Commit: `📝 Add numbered rules reference with gaps and interpretations`

### Task B2: Get a high-resolution board image

**Files:**
- Create: `tools/requirements.txt`, `tools/board/stitch.py`, `tools/board/rectify.py`
- Output: `data/board/board_rectified.jpg` (via LFS)

**Step 1, user action:** Ask Evan whether the full-resolution originals of the `PXL_20250426_*` photos are in Google Photos. If they are, put them in a new folder outside the repo, for example `D:\RotK-originals\`, and use them as the input for Steps 3–4.

**Step 2:** Write `tools/requirements.txt`:
```
opencv-python>=4.10
pillow>=10
numpy>=1.26
pytest>=8
```

**Step 3:** Write `tools/board/stitch.py`. It stitches the close-up photos of the flat board into one mosaic using OpenCV's SCANS mode:
```python
"""Stitch overlapping close-up photos of the flat board into one mosaic.
Usage: python -I tools/board/stitch.py OUT.jpg IMG1.jpg IMG2.jpg ...
"""
import sys
import cv2

def main(out_path: str, paths: list[str]) -> int:
    images = [cv2.imread(p) for p in paths]
    missing = [p for p, im in zip(paths, images) if im is None]
    if missing:
        print("Could not read:", *missing, sep="\n  ")
        return 2
    stitcher = cv2.Stitcher_create(cv2.Stitcher_SCANS)
    status, pano = stitcher.stitch(images)
    if status != cv2.Stitcher_OK:
        print(f"Stitch failed with status {status}")
        return 1
    cv2.imwrite(out_path, pano, [cv2.IMWRITE_JPEG_QUALITY, 95])
    print(f"Wrote {out_path} {pano.shape[1]}x{pano.shape[0]}")
    return 0

if __name__ == "__main__":
    sys.exit(main(sys.argv[1], sys.argv[2:]))
```
Try it on overlapping groups of photos that show the board face-on, skipping the box, rules and token photos. If stitching fails, fall back to the single full-board photo `PXL_20250426_224540841.jpg`. The fallback is acceptable for the prototype but blurry; record that in `data/board/README.md`.

**Step 4:** Write `tools/board/rectify.py`. It takes four corner points (top-left, top-right, bottom-right, bottom-left) of the playing area, inside the card bar and outside the margin text, and warps the photo flat:
```python
"""Warp a board photo so the playing area is a flat rectangle.
Usage: python -I tools/board/rectify.py IN.jpg OUT.jpg "x,y x,y x,y x,y" [width]
Corner order: top-left, top-right, bottom-right, bottom-left (pixels in IN.jpg).
"""
import sys
import cv2
import numpy as np

def rectify(img, corners, width):
    tl, tr, br, bl = corners
    aspect = (np.linalg.norm(bl - tl) + np.linalg.norm(br - tr)) / (np.linalg.norm(tr - tl) + np.linalg.norm(br - bl))
    height = int(round(width * aspect))
    dst = np.array([[0, 0], [width - 1, 0], [width - 1, height - 1], [0, height - 1]], dtype=np.float32)
    m = cv2.getPerspectiveTransform(corners.astype(np.float32), dst)
    return cv2.warpPerspective(img, m, (width, height), flags=cv2.INTER_LANCZOS4)

def parse_corners(text):
    pts = [tuple(float(v) for v in p.split(",")) for p in text.split()]
    if len(pts) != 4:
        raise SystemExit("Need exactly 4 corner points")
    return np.array(pts, dtype=np.float32)

if __name__ == "__main__":
    src, out, corners = sys.argv[1], sys.argv[2], parse_corners(sys.argv[3])
    width = int(sys.argv[4]) if len(sys.argv) > 4 else 4096
    img = cv2.imread(src)
    if img is None:
        raise SystemExit(f"Could not read {src}")
    flat = rectify(img, corners, width)
    cv2.imwrite(out, flat, [cv2.IMWRITE_JPEG_QUALITY, 95])
    print(f"Wrote {out} {flat.shape[1]}x{flat.shape[0]}")
```

**Step 5:** Find the four corners by viewing the source image. Use zoomed crops if needed. Run the script, view `data/board/board_rectified.jpg`, and check that the borders are straight and nothing is cut off.

**Step 6:** Write `data/board/README.md` recording the source images, the corner points and the resolution.

**Step 7:** Commit: `🍱 Add rectified board image and board image tools`

### Task B3: Board models and loader (test-first)

**Files:**
- Create: `engine/src/RotK.Engine/Board/BoardDefinition.cs`, `engine/src/RotK.Engine/Board/BoardLoader.cs`
- Test: `engine/tests/RotK.Engine.Tests/Board/BoardLoaderTests.cs`, `engine/tests/RotK.Engine.Tests/Board/TestBoards.cs`

**The board JSON format.** Coordinates are normalised to `board_rectified.jpg`, with 0,0 at the top-left. `next` holds the main-path successor. Only a sidetrack or Path of Sin entrance has `lane`, which lists the lane's spaces in order away from the entrance.
```json
{
  "version": 1,
  "meta": {
    "image": "board/board_rectified.jpg",
    "expectedCounts": { "Total": 155, "Crown": 5, "Activity": 27, "Fruit": 18, "Scripture": 9, "InstantEscape": 11, "BonusPoints": 7, "Extra": 10 },
    "countNotes": []
  },
  "spaces": [
    { "id": "M001", "type": "Start", "label": "Gospel Road", "x": 0.08, "y": 0.92, "next": ["M002"] },
    { "id": "M014", "type": "Crown", "crown": "Righteousness", "x": 0.2, "y": 0.5, "next": ["M015"] },
    { "id": "M030", "type": "TemptationSidetrack", "x": 0.4, "y": 0.4, "next": ["M031"], "lane": ["T01-1", "T01-2", "T01-3"] },
    { "id": "T01-1", "type": "SidetrackLane", "x": 0.41, "y": 0.35, "next": [] },
    { "id": "T01-2", "type": "InstantEscape", "x": 0.42, "y": 0.31, "next": [] },
    { "id": "M090", "type": "BonusPoints", "stars": 100, "label": "Brought people to Christ", "x": 0.5, "y": 0.5, "next": ["M091"] }
  ]
}
```
Space IDs: `M###` for the main path in order, `T##-#` for sidetrack lanes and `S##-#` for Path of Sin lanes.

**Step 1:** Write the failing tests in `BoardLoaderTests.cs`:
```csharp
using RotK.Engine.Board;
using Xunit;

namespace RotK.Engine.Tests.Board
{
    public class BoardLoaderTests
    {
        [Fact]
        public void LoadsSpacesWithTypesAndLinks()
        {
            var board = BoardLoader.FromJson(TestBoards.MinimalJson);
            Assert.Equal(SpaceType.Start, board.Spaces[0].Type);
            Assert.Equal(new[] { "M002" }, board.Spaces[0].Next);
            Assert.Equal(CrownType.Righteousness, board.Get("M002").Crown);
        }

        [Fact]
        public void LoadsLaneOnSidetrackEntrance()
        {
            var board = BoardLoader.FromJson(TestBoards.MinimalJson);
            Assert.Equal(new[] { "T01-1", "T01-2" }, board.Get("M004").Lane);
        }

        [Fact]
        public void UnknownPropertyIsAnError()
        {
            var json = TestBoards.MinimalJson.Replace("\"label\"", "\"lable\"");
            Assert.ThrowsAny<Newtonsoft.Json.JsonException>(() => BoardLoader.FromJson(json));
        }
    }
}
```
In `TestBoards.cs`, define a minimal valid board: Start, then Crown (Righteousness), then Activity, then a TemptationSidetrack entrance with two lane spaces (one of them InstantEscape), then BonusPoints (stars 25), then PromotedToGlory, then Picture, then Blank, then Gates, then Heaven. Give it `expectedCounts` that match itself, so later tasks can reuse it.
```csharp
namespace RotK.Engine.Tests.Board
{
    public static class TestBoards
    {
        public const string MinimalJson = @"{
  ""version"": 1,
  ""meta"": { ""image"": ""x.jpg"", ""expectedCounts"": { ""Total"": 12, ""Crown"": 1, ""Activity"": 1, ""InstantEscape"": 1, ""BonusPoints"": 1, ""Extra"": 1 }, ""countNotes"": [] },
  ""spaces"": [
    { ""id"": ""M001"", ""type"": ""Start"", ""label"": ""Gospel Road"", ""x"": 0.1, ""y"": 0.9, ""next"": [""M002""] },
    { ""id"": ""M002"", ""type"": ""Crown"", ""crown"": ""Righteousness"", ""x"": 0.2, ""y"": 0.9, ""next"": [""M003""] },
    { ""id"": ""M003"", ""type"": ""Activity"", ""x"": 0.3, ""y"": 0.9, ""next"": [""M004""] },
    { ""id"": ""M004"", ""type"": ""TemptationSidetrack"", ""x"": 0.4, ""y"": 0.9, ""next"": [""M005""], ""lane"": [""T01-1"", ""T01-2""] },
    { ""id"": ""T01-1"", ""type"": ""SidetrackLane"", ""x"": 0.4, ""y"": 0.8, ""next"": [] },
    { ""id"": ""T01-2"", ""type"": ""InstantEscape"", ""x"": 0.4, ""y"": 0.7, ""next"": [] },
    { ""id"": ""M005"", ""type"": ""BonusPoints"", ""stars"": 25, ""x"": 0.5, ""y"": 0.9, ""next"": [""M006""] },
    { ""id"": ""M006"", ""type"": ""PromotedToGlory"", ""x"": 0.6, ""y"": 0.9, ""next"": [""M007""] },
    { ""id"": ""M007"", ""type"": ""Picture"", ""label"": ""Graveyard"", ""x"": 0.7, ""y"": 0.9, ""next"": [""M008""] },
    { ""id"": ""M008"", ""type"": ""Blank"", ""x"": 0.8, ""y"": 0.9, ""next"": [""M009""] },
    { ""id"": ""M009"", ""type"": ""Gates"", ""x"": 0.85, ""y"": 0.9, ""next"": [""M010""] },
    { ""id"": ""M010"", ""type"": ""Heaven"", ""x"": 0.9, ""y"": 0.9, ""next"": [] }
  ]
}";
    }
}
```

**Step 2:** Run `dotnet test engine/RotK.sln`. It should fail to compile because `BoardLoader` doesn't exist.

**Step 3:** Write `BoardDefinition.cs`:
```csharp
using System.Collections.Generic;
using System.Linq;

namespace RotK.Engine.Board
{
    public enum SpaceType
    {
        Start, Path, Activity, Fruit, Scripture, Crown, InstantEscape, BonusPoints,
        TemptationSidetrack, PathOfSin, SidetrackLane, SinLane,
        Verse, Picture, Blank, EnterPathOfLife, PromotedToGlory, Gates, Heaven
    }

    public enum CrownType { Righteousness, Life, Glory, Incorruption, Rejoicing }

    public sealed class SpaceDefinition
    {
        public string Id { get; set; } = "";
        public SpaceType Type { get; set; }
        public string? Label { get; set; }
        public string? Color { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Rot { get; set; }
        public List<string> Next { get; set; } = new List<string>();
        public List<string>? Lane { get; set; }
        public CrownType? Crown { get; set; }
        public int? Stars { get; set; }
    }

    public sealed class BoardMeta
    {
        public string? Image { get; set; }
        public Dictionary<string, int> ExpectedCounts { get; set; } = new Dictionary<string, int>();
        public List<string> CountNotes { get; set; } = new List<string>();
    }

    public sealed class BoardDefinition
    {
        public int Version { get; set; }
        public BoardMeta Meta { get; set; } = new BoardMeta();
        public List<SpaceDefinition> Spaces { get; set; } = new List<SpaceDefinition>();

        Dictionary<string, SpaceDefinition>? _byId;

        public SpaceDefinition Get(string id)
        {
            _byId ??= Spaces.GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First());
            return _byId.TryGetValue(id, out var s) ? s : throw new KeyNotFoundException($"No space '{id}'.");
        }

        public bool Contains(string id) { try { Get(id); return true; } catch (KeyNotFoundException) { return false; } }

        public SpaceDefinition StartSpace => Spaces.First(s => s.Type == SpaceType.Start);
    }
}
```

**Step 4:** Write `BoardLoader.cs`:
```csharp
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace RotK.Engine.Board
{
    public static class BoardLoader
    {
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter() },
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        public static BoardDefinition FromJson(string json) =>
            JsonConvert.DeserializeObject<BoardDefinition>(json, Settings)
            ?? throw new InvalidDataException("Board JSON was empty.");
    }
}
```
`CamelCasePropertyNamesContractResolver` would also camel-case dictionary keys when serialising. That doesn't matter here because we only read; note it if serialisation is added later.

**Step 5:** Run `dotnet test engine/RotK.sln`. All tests should pass.

**Step 6:** Commit: `✨ Add board definition and JSON loader`

### Task B4: Board validator (test-first)

**Files:**
- Create: `engine/src/RotK.Engine/Board/BoardValidator.cs`
- Test: `engine/tests/RotK.Engine.Tests/Board/BoardValidatorTests.cs`

**Step 1:** Write the failing tests, one per check. Each takes `TestBoards.MinimalJson`, breaks one thing with `Replace(...)` or by editing the loaded object, and asserts that `BoardValidator.Validate(board)` returns an issue whose `Message` contains the stated text:

| Test | Breakage | Expected message contains |
|---|---|---|
| `ValidBoardHasNoIssues` | none | (empty list) |
| `DuplicateIds` | add a copy of M003 | `duplicate id` |
| `DanglingNext` | M003's `next` set to `M999` | `unknown space 'M999'` |
| `NeedsExactlyOneStartAndHeaven` | remove Start | `exactly one Start` |
| `NonTerminalWithoutNext` | M005's `next` emptied | `has no next` |
| `LaneOnlyOnEntrances` | give M003 a lane | `lane only allowed` |
| `EntranceNeedsLane` | M004's `lane` set to null | `needs a lane` |
| `LaneSpaceTypeMustMatchEntrance` | T01-1 type set to SinLane | `lane space type` |
| `CrownSpaceNeedsCrown` | M002's crown set to null | `needs a crown` |
| `DuplicateCrown` | a second Righteousness crown space | `crown Righteousness appears` |
| `BonusNeedsStars` | M005's stars set to null | `needs stars` |
| `CoordinatesInRange` | x = 1.5 | `outside 0..1` |
| `HeavenReachable` | M006's `next` set to M001 | `Heaven is not reachable` |

**Step 2:** Run them. They should fail because `BoardValidator` doesn't exist.

**Step 3:** Write `BoardValidator.cs`:
```csharp
using System.Collections.Generic;
using System.Linq;

namespace RotK.Engine.Board
{
    public sealed class BoardIssue
    {
        public BoardIssue(string spaceId, string message) { SpaceId = spaceId; Message = message; }
        public string SpaceId { get; }
        public string Message { get; }
        public override string ToString() => $"{SpaceId}: {Message}";
    }

    public static class BoardValidator
    {
        static readonly SpaceType[] Entrances = { SpaceType.TemptationSidetrack, SpaceType.PathOfSin };

        public static IReadOnlyList<BoardIssue> Validate(BoardDefinition board)
        {
            var issues = new List<BoardIssue>();
            void Add(string id, string msg) => issues.Add(new BoardIssue(id, msg));

            foreach (var dup in board.Spaces.GroupBy(s => s.Id).Where(g => g.Count() > 1))
                Add(dup.Key, "duplicate id");

            var ids = new HashSet<string>(board.Spaces.Select(s => s.Id));
            if (board.Spaces.Count(s => s.Type == SpaceType.Start) != 1) Add("-", "board needs exactly one Start");
            if (board.Spaces.Count(s => s.Type == SpaceType.Heaven) != 1) Add("-", "board needs exactly one Heaven");

            var laneMembers = new HashSet<string>(board.Spaces.Where(s => s.Lane != null).SelectMany(s => s.Lane!));

            foreach (var s in board.Spaces)
            {
                foreach (var n in s.Next.Concat(s.Lane ?? new List<string>()))
                    if (!ids.Contains(n)) Add(s.Id, $"links to unknown space '{n}'");

                bool isLaneSpace = laneMembers.Contains(s.Id);
                if (s.Type != SpaceType.Heaven && !isLaneSpace && s.Next.Count == 0) Add(s.Id, "has no next");

                bool isEntrance = Entrances.Contains(s.Type);
                if (s.Lane != null && !isEntrance) Add(s.Id, "lane only allowed on TemptationSidetrack or PathOfSin");
                if (isEntrance && (s.Lane == null || s.Lane.Count == 0)) Add(s.Id, "entrance needs a lane");
                if (isEntrance && s.Lane != null)
                {
                    var want = s.Type == SpaceType.TemptationSidetrack ? SpaceType.SidetrackLane : SpaceType.SinLane;
                    foreach (var laneId in s.Lane.Where(ids.Contains))
                    {
                        var t = board.Get(laneId).Type;
                        if (t != want && t != SpaceType.InstantEscape) Add(laneId, $"lane space type {t} does not match {s.Type}");
                    }
                }

                if (s.Type == SpaceType.Crown && s.Crown == null) Add(s.Id, "Crown space needs a crown");
                if (s.Type == SpaceType.BonusPoints && (s.Stars == null || s.Stars <= 0)) Add(s.Id, "BonusPoints space needs stars");
                if (s.X < 0 || s.X > 1 || s.Y < 0 || s.Y > 1) Add(s.Id, "coordinates outside 0..1");
            }

            foreach (var g in board.Spaces.Where(s => s.Crown != null).GroupBy(s => s.Crown!.Value).Where(g => g.Count() > 1))
                Add(g.First().Id, $"crown {g.Key} appears {g.Count()} times");

            if (issues.Count == 0 && !HeavenReachable(board)) Add("-", "Heaven is not reachable from Start");
            return issues;
        }

        static bool HeavenReachable(BoardDefinition board)
        {
            var seen = new HashSet<string>();
            var cur = board.StartSpace;
            while (cur.Type != SpaceType.Heaven)
            {
                if (!seen.Add(cur.Id) || cur.Next.Count == 0) return false;
                cur = board.Get(cur.Next[0]);
            }
            return true;
        }

        /// <summary>Counts spaces in the categories used by the board's margin statistics.</summary>
        public static IReadOnlyDictionary<string, int> CountByCategory(BoardDefinition board)
        {
            int C(params SpaceType[] t) => board.Spaces.Count(s => t.Contains(s.Type));
            return new Dictionary<string, int>
            {
                ["Total"] = board.Spaces.Count,
                ["Crown"] = C(SpaceType.Crown),
                ["Activity"] = C(SpaceType.Activity),
                ["Fruit"] = C(SpaceType.Fruit),
                ["Scripture"] = C(SpaceType.Scripture),
                ["InstantEscape"] = C(SpaceType.InstantEscape),
                ["BonusPoints"] = C(SpaceType.BonusPoints),
                ["Extra"] = C(SpaceType.Verse, SpaceType.Blank),
            };
        }

        /// <summary>Lists categories whose count differs from meta.expectedCounts and that no countNotes entry explains.</summary>
        public static IReadOnlyList<string> UnexplainedCountMismatches(BoardDefinition board)
        {
            var actual = CountByCategory(board);
            return board.Meta.ExpectedCounts
                .Where(kv => !actual.TryGetValue(kv.Key, out var a) || a != kv.Value)
                .Where(kv => !board.Meta.CountNotes.Any(n => n.StartsWith(kv.Key + ":")))
                .Select(kv => $"{kv.Key}: expected {kv.Value}, found {(actual.TryGetValue(kv.Key, out var a) ? a : 0)}")
                .ToList();
        }
    }
}
```

**Step 4:** Run the tests. They should all pass. Add two tests for `UnexplainedCountMismatches`: a mismatch with no note is reported, and a mismatch with a note starting `Activity:` is not.

**Step 5:** Commit: `✨ Add board validator with margin-statistics check`

### Task B5: Overlay renderer

**Files:**
- Create: `tools/board/overlay.py`
- Test: `tools/board/test_overlay.py`

**Step 1:** Write the failing test in `test_overlay.py`:
```python
import json
from pathlib import Path
from PIL import Image
from overlay import render

def test_draws_marker_at_space(tmp_path: Path):
    img = tmp_path / "b.png"
    Image.new("RGB", (200, 100), "white").save(img)
    board = {"version": 1, "meta": {}, "spaces": [
        {"id": "M001", "type": "Start", "x": 0.25, "y": 0.5, "next": ["M002"]},
        {"id": "M002", "type": "Heaven", "x": 0.75, "y": 0.5, "next": []}]}
    bj = tmp_path / "board.json"
    bj.write_text(json.dumps(board))
    out = tmp_path / "o.png"
    render(bj, img, out)
    px = Image.open(out).convert("RGB").getpixel((50, 50))
    assert px != (255, 255, 255)
```

**Step 2:** Run `cd tools/board && python -m pytest -q`. It should fail with `ModuleNotFoundError: overlay`.

**Step 3:** Write `overlay.py`. It draws a filled circle per space, coloured by type, with the id beside it, and arrows for `next` and `lane` links:
```python
"""Draw board.json spaces over the rectified board image for human review.
Usage: python -I tools/board/overlay.py data/board.json data/board/board_rectified.jpg docs/review/board_overlay.png
"""
import json
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

COLORS = {
    "Start": "white", "Path": "gray", "Activity": "deepskyblue", "Fruit": "red", "Scripture": "pink",
    "Crown": "gold", "InstantEscape": "lime", "BonusPoints": "yellow", "TemptationSidetrack": "violet",
    "PathOfSin": "black", "SidetrackLane": "plum", "SinLane": "dimgray", "Verse": "tan", "Picture": "brown",
    "Blank": "lightgray", "EnterPathOfLife": "orange", "PromotedToGlory": "cyan", "Gates": "silver", "Heaven": "white",
}

def render(board_path, image_path, out_path):
    board = json.loads(Path(board_path).read_text(encoding="utf8"))
    img = Image.open(image_path).convert("RGB")
    w, h = img.size
    r = max(4, w // 300)
    draw = ImageDraw.Draw(img)
    font = ImageFont.load_default(size=max(10, w // 160))
    pos = {s["id"]: (s["x"] * w, s["y"] * h) for s in board["spaces"]}
    for s in board["spaces"]:
        for n in s.get("next", []) + (s.get("lane") or []):
            if n in pos:
                draw.line([pos[s["id"]], pos[n]], fill="magenta", width=max(1, r // 3))
    for s in board["spaces"]:
        x, y = pos[s["id"]]
        draw.ellipse([x - r, y - r, x + r, y + r], fill=COLORS.get(s["type"], "red"), outline="black", width=2)
        draw.text((x + r + 2, y - r), s["id"], fill="black", font=font, stroke_width=2, stroke_fill="white")
    Path(out_path).parent.mkdir(parents=True, exist_ok=True)
    img.save(out_path)

if __name__ == "__main__":
    render(*sys.argv[1:4])
```

**Step 4:** Run the test again. It should pass.

**Step 5:** Commit: `🔧 Add board overlay renderer for review`

### Task B6: Map the board into `data/board.json`

**Files:**
- Create: `data/board.json`
- Test: `engine/tests/RotK.Engine.Tests/Board/RealBoardTests.cs`

**Step 1:** Write the failing test:
```csharp
using System.IO;
using RotK.Engine.Board;
using Xunit;

namespace RotK.Engine.Tests.Board
{
    public class RealBoardTests
    {
        static BoardDefinition Load() => BoardLoader.FromJson(File.ReadAllText(RepoPaths.Data("board.json")));

        [Fact] public void RealBoardIsStructurallyValid() => Assert.Empty(BoardValidator.Validate(Load()));
        [Fact] public void RealBoardMatchesMarginStatisticsOrExplainsWhy() => Assert.Empty(BoardValidator.UnexplainedCountMismatches(Load()));
    }
}
```

**Step 2:** Map the board in chunks of about 20 spaces, walking the main path from GOSPEL ROAD. For each chunk:
1. Make zoomed crops of `board_rectified.jpg` along the stretch, and read the labels from the matching close-up photos.
2. Add the spaces with their id, type, label, colour (sampled hex), x, y and next. Add lanes as you meet each entrance.
3. Run `overlay.py` and look at `docs/review/board_overlay.png` zoomed to that stretch. Fix any marker that isn't centred on its space.
4. Commit: `🍱 Map board spaces M001–M020` (and so on for each chunk).

**Step 3:** When the path reaches Heaven, run `dotnet test`. Fix structural issues. For each count mismatch, recount from the photos; if it's real, add a `countNotes` entry such as `"Activity: 26 found; margin says 27 — board revised after stats were written (photo PXL_..._230018593)"`.

**Step 4:** Send `docs/review/board_overlay.png` to Evan with SendUserFile to review. **Checkpoint:** wait for approval before Phase D uses the coordinates. Engine work in Phase C can go on in the meantime.

**Step 5:** Commit: `✅ Complete board map; validator and statistics pass`

### Task B7: Card page export and card data

**Files:**
- Create: `tools/cards/export_pages.py`
- Output: `game/Assets/_Project/Art/Cards/Original/{activity,scripture,fruit,crown}/<deck>_<page:000>.png`
- Create: `data/cards/activity.json`, `data/cards/scripture.json`, `data/cards/fruit.json`, `data/cards/crowns.json`
- Create: `docs/review/cards.xlsx`, generated from the JSON

**Step 1:** Write `export_pages.py`. It renders every PDF page at 160 dpi to a PNG about 1000px wide. The `fitz` module is installed here; `pymupdf` isn't importable under that name.
```python
"""Export each card PDF page to PNG.
Usage: python -I tools/cards/export_pages.py "<pdf>" <deck> <out_dir>
"""
import sys
from pathlib import Path
import fitz  # PyMuPDF

def export(pdf, deck, out_dir):
    out = Path(out_dir)
    out.mkdir(parents=True, exist_ok=True)
    doc = fitz.open(pdf)
    for i, page in enumerate(doc):
        page.get_pixmap(dpi=160).save(out / f"{deck}_{i + 1:03d}.png")
    print(f"{deck}: {doc.page_count} pages -> {out}")

if __name__ == "__main__":
    export(*sys.argv[1:4])
```
Run it for Activity, Scripture (`Scripture Cards 1 to 72.pdf`), Fruit and `original crown cards.pdf`. Star cards are skipped (D3).

**Step 2:** Transcribe in batches of about 10 pages. View each PNG, then record it in the matching JSON file.
- **Activity cards** (`activity.json`), one entry per distinct card:
  ```json
  { "id": "A002", "image": "activity/activity_003.png", "number": 2, "title": "Witness",
    "text": "Your life is an example to others so that they find Christ as Saviour.",
    "instruction": "Person on your left may draw a Fruit of the Spirit Card.",
    "stars": 10, "keep": false, "cancelledBy": null,
    "effects": [ { "type": "DrawFruit", "who": "Left" } ] }
  ```
  Pages that are card backs, or duplicates, are noted in the file's top-level `"skippedPages"` list with a reason.
- **Scripture cards** (`scripture.json`): `id`, `image`, `number`, `heading`, `text`, `reference`. Check the text against the KJV.
- **Fruit cards** (`fruit.json`): `id`, `image`, `fruit` (Love, Joy, Peace, Longsuffering, Gentleness, Goodness, Faith, Meekness or Temperance), `text` and `cancels`. For example, the Love card (`1A`) cancels the activity card titled `Hate`.
- **Crown cards** (`crowns.json`): one entry per crown type with `crown`, `stars`, `verse`, `reference` and `image`. Check whether the five names match `CrownType`; if not, fix the enum and `RULES.md` R1.4.

**The effect vocabulary.** Add a new effect type only when a card needs it, and record every type in `docs/rules/RULES.md` under a new heading, "Card effect types". Expected types:
- `Move {spaces}` (negative means back)
- `MoveAll {spaces}`
- `MoveTo {spaceId}`
- `LoseTurns {turns}`
- `ExtraTurn`
- `DrawFruit {who}` and `DrawScripture {who}`, where `who` is Self, Left, Right or All
- `InstantEscape` (implies `keep: true`)
- `Rapture`

Anything the vocabulary can't express goes into `"todo"` on the card, and the engine treats the card as stars-only until it's resolved.

**Step 3:** Write `engine/tests/RotK.Engine.Tests/Cards/RealCardTests.cs`. The tests assert that the three files load (after Task C1) and that:
- the count of activity cards plus the Rapture card equals 79, or a `countNotes` entry in `activity.json` explains the difference
- there are 73 Scripture cards and 54 Fruit cards
- there are 5 crown types
- every `cancels` and `cancelledBy` refers to a card that exists
- every image file exists under `game/Assets/_Project/Art/Cards/Original/`

**Step 4:** Generate `docs/review/cards.xlsx` from the JSON, using the xlsx skill, with one sheet per deck and the image path as a column. Send it to Evan to review.

**Step 5:** Commit after each batch: `🍱 Transcribe activity cards 1–10`, and so on.

---

# Phase C: Rules engine (test-first, every test cites a rule ID)

The public API is listed first. Each task after that is a cycle: write the listed tests, run them and watch them fail, implement, run them and watch them pass, commit.

### Task C1: Core types, deterministic RNG and card loading

**Files:**
- Create: `engine/src/RotK.Engine/Rng.cs`, `Cards/CardModels.cs`, `Cards/CardLoader.cs`, `GameState.cs`, `Commands.cs`, `Events.cs`, `Game.cs`
- Test: `RngTests.cs`, `Cards/CardLoaderTests.cs`

`Rng.cs` implements SplitMix64. Its state is serialisable, so a host takeover can continue the same random sequence later.
```csharp
namespace RotK.Engine
{
    public sealed class Rng
    {
        public ulong State { get; set; }
        public Rng(ulong seed) { State = seed; }
        public ulong NextUInt64()
        {
            ulong z = (State += 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
        /// <summary>Uniform integer in [minInclusive, maxExclusive).</summary>
        public int Next(int minInclusive, int maxExclusive)
        {
            ulong range = (ulong)(maxExclusive - minInclusive);
            ulong limit = ulong.MaxValue - ulong.MaxValue % range;
            ulong v;
            do { v = NextUInt64(); } while (v >= limit);
            return minInclusive + (int)(v % range);
        }
        public int RollDie() => Next(1, 7);
        public void Shuffle<T>(System.Collections.Generic.IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = Next(0, i + 1); (list[i], list[j]) = (list[j], list[i]); }
        }
    }
}
```

Tests:
- `SameSeedSameSequence`
- `DieIsAlways1To6AndHitsAllFaces` (over 6,000 rolls)
- `ShuffleIsPermutation`
- `CardLoader` loads a minimal inline fixture for each deck. Unknown effect types and unknown properties throw.

**`Commands.cs`.** Every command carries `PlayerIndex`:
- `StartGame(Seed, Players[])`, where each player is a name plus an `IsBot` flag
- `RollDie`
- `ChooseEscape(EscapeOption)`, where `EscapeOption` is `ScriptureTrio`, `InstantEscapeCard` or `Fruit(cardId)`
- `DeclineEscape`
- `PlayFruitCancel(cardId)`
- `DeclineFruitCancel`
- `TimeUp`

**`Events.cs`** is a set of immutable records:
- `TurnOrderRolled(rolls, order)`
- `TurnStarted(player)`
- `DieRolled(player, value)`
- `TokenMoved(player, path[])`
- `CrownAwarded(player, crown)`
- `StarsAwarded(player, amount, reason)`
- `CardDrawn(player, deck, cardId)`
- `CardKept`
- `CardReturned`
- `CardCancelled(player, activityId, fruitId)`
- `DetourStarted(player, kind, entranceId)`
- `DetourEnded(player, how)`
- `DecisionRequired(player, decision)`
- `TurnSkipped(player, remaining)`
- `PromotedToGlory(player)`
- `EnteredHeaven(player)`
- `EndTimerStarted(minutes, dieValue)`
- `RaptureDrawn`
- `GameEnded(reason, scores[], winner, tieRolls?)`

**`Game.cs`** exposes:
```csharp
public sealed class Game
{
    public Game(BoardDefinition board, CardSet cards);
    public GameState State { get; }
    /// <summary>Validates and applies a command. Returns the events it produced, in order.
    /// Throws InvalidCommandException (with a reason) if the command is not legal now.</summary>
    public IReadOnlyList<GameEvent> Apply(Command command);
    /// <summary>Commands the given player may send right now (used by UI and bots).</summary>
    public IReadOnlyList<Command> LegalCommands(int playerIndex);
}
```
`GameState` must be plain, serialisable data: players, decks, the RNG state, the phase, any pending decision, and the end timer. Add a test that a state written to JSON and read back gives an identical state (this is needed later for host takeover).

### Task C2: Start, turn order and basic movement

Tests:
- `R2_1_HighestRollStartsClockwise`
- `R2_1_TiedHighestRollersReroll`
- `R3_1_AllTokensStartOnGospelRoad`
- `R2_2_RollMovesForwardThatManySpaces` (use a seed chosen by a helper that searches seeds for a wanted roll; the helper lives in tests as `Seeds.ForFirstRoll(int value)`)
- `R2_2_WrongPlayerCannotRoll`
- `TurnPassesClockwise`

### Task C3: Crowns and stars

Tests:
- `R5_1_PassingOverCrownAwardsIt`
- `R5_1_LandingOnCrownAwardsIt`
- `R3_3_NoStarsBeforeRighteousness`
- `R4_1_LandingOnBonusCornerAwardsStars`
- `R4_1_PassingBonusCornerAwardsNothing`
- `R4_2_ActivityCardStarsAwarded`
- `R4_3_StarsNeverDecrease` (a property test over simulated games, added in C9)

### Task C4: Activity cards and effects

Tests:
- one test per effect type in `activity.json`
- `R6_2_MoveAllResolvesClockwiseFromLeftEndingWithDrawer`
- `R6_2_MoveAllPlayersResolveTheirLandingSpace`
- `R6_3_KeepableCardGoesToHand`
- `R3_4_KeepableNotKeptBeforeRighteousness`
- `DeckReshufflesDiscardWhenEmpty` (an [I] rule: the discard pile is shuffled into a new deck. Add it to RULES.md as R6.5.)

### Task C5: Scripture and Fruit draws, Fruit cancels

Tests:
- `R7_1_ScriptureSpaceAddsCardToHand`
- `R10_1_FruitSpaceAddsCardToHand`
- `R10_2_DrawerHoldingMatchingFruitIsOfferedCancel`
- `R10_2_CancelVoidsAllEffectsAndReturnsFruitToBottom`
- `R10_2_DeclineAppliesCard`

### Task C6: Sidetracks, Paths of Sin and escapes

Tests:
- `R8_1_LandingOnEntranceOffersOnlyAvailableEscapes`
- `R8_1_NoEscapesStartsDetourImmediately`
- `R7_2_ScriptureTrioCancelsAndReturnsThreeToBottom`
- `R7_3_AfterCancelPlayerStaysUntilNextTurn`
- `R8_1d_InstantEscapeCardCancels`
- `R8_1e_FruitCancelsSidetrack`
- `R8_2_PassingEntranceHasNoEffect`
- `R8_3_LaneMovementOutAndBackWithOverflow`
- `R8_4_LandingOnInstantEscapeSpaceReturnsToEntrance`
- `R9_2_PathOfSinUsesSameEscapes`

### Task C7: End of path, Heaven, timer and game end

Tests:
- `R12_2_PromotedPlayerIgnoresBackwardCards`
- `R12_3_ExactRollRequiredForHeaven`
- `R12_3_OvershootDoesNotMove`
- `R12_4_FirstIntoHeavenStartsTimer_OddFiveEvenTen`
- `R12_5_PlayersInHeavenAreSkipped`
- `R13_1_AllInHeavenEndsGame`
- `R13_1_TimeUpEndsGame`
- `R13_1_TimeUpBeforeTimerStartedIsInvalid`

### Task C8: Rapture and scoring

Tests:
- `R11_1_RaptureEndsImmediately`
- `R11_2_PlayerOnPathOfSinLoses`
- `R11_3_PlayerOnSidetrackKeepsOnlyRighteousnessAndNoCardBonus`
- `R14_1_ScoreIsStarsPlusCrownValues`
- `R14_2_FivePerScriptureOrFruitHeld`
- `R14_3_AllNineFruitsGives150`
- `R14_4_TieDecidedByDieRoll`

### Task C9: Bots and simulation

**Files:**
- Create: `engine/src/RotK.Engine/Bots/IBot.cs`, `Bots/EasyBot.cs`, `Bots/NormalBot.cs`
- Test: `Bots/BotTests.cs`, `SimulationTests.cs`

`IBot.Choose(Game game, int playerIndex) : Command` always returns one of `game.LegalCommands(playerIndex)`.
- **NormalBot** priorities:
  1. Escape a Path of Sin with the Scripture trio first.
  2. Escape a Temptation Sidetrack with an Instant Escape card, then a Fruit card, then the trio.
  3. Always cancel Activity cards that cost moves or turns with a Fruit card.
  4. Otherwise decline the cancel.
- **EasyBot** picks uniformly from the legal commands.

Simulation test: run 10,000 games with seeds 1–10,000 and 2–6 NormalBot and EasyBot players. For every game, assert that:
- it ends within 2,000 commands
- no command throws
- star totals never go down (R4.3)
- every card is accounted for: deck + hands + discard equals the original count
- every token is on a valid space

Also print the average number of turns per game. Mark the test `[Trait("Category","Simulation")]` so it can be skipped locally with `--filter Category!=Simulation`; CI runs it.

### Task C10: Replay test

Record one 4-player seeded game as `engine/tests/RotK.Engine.Tests/Fixtures/replay-seed-42.json`, holding the commands and the final state hash. The test replays the commands and asserts the same hash. Regenerate the fixture only when a rule changes on purpose, and say so in the commit message.

---

# Phase D: Unity prototype

The Unity code lives in `game/Assets/_Project/Scripts/`, with an assembly definition `RotK.Game.asmdef` that references `RotK.Engine.dll` and Newtonsoft. To verify each task, build the engine (`dotnet build engine/RotK.sln -c Release`), open the editor or run the batch-mode compile from Task A4 Step 4, and play the scene. Use the Unity MCP tools (`Unity_RunCommand`, `Unity_Camera_Capture`, `Unity_GetConsoleLogs`) to take screenshots and check the console for errors. Commit after each task.

### Task D1: Data loading and game session
- `GameData.cs`: loads `Resources/Data/board.json` and `Resources/Data/cards/*.json` as TextAssets into `BoardDefinition` and `CardSet`. Write an EditMode test (`game/Assets/_Project/Tests/EditMode/GameDataTests.cs`) checking that both load and that `BoardValidator.Validate` finds no issues.
- `GameSession.cs` (plain C#): holds the `Game` and turns `Apply` results into a queue of events. This is the seam where online play attaches in M4.

### Task D2: Board and camera
- `Board.unity` scene:
  - a table (temporary cube)
  - a board quad with `board_rectified.jpg` on a URP Lit material, sized to the image aspect ratio and 0.6 m wide
  - lighting: one warm directional light and a soft ambient light
- `BoardMapper.cs`: `Vector3 WorldPos(string spaceId)` turns the normalised `(x, y)` into the quad's local space.
- `CameraRig.cs`: an orbit around the board, with zoom on scroll or pinch, pan on right-drag or two-finger drag, and a "Follow current token" toggle.
- Verify: a debug gizmo draws a dot on every space. Compare it with the overlay and check that every dot sits on its space.

### Task D3: Tokens and movement playback
- `TokenView.cs`: a temporary cone in the player's colour. `IEnumerator MoveAlong(string[] path)` hops one space at a time, about 0.18 s per hop, with a small arc.
- Up to 6 tokens can share a space; spread them in a small ring.
- `EventPlayer.cs`: works through the session's event queue, running one animation per event: `TokenMoved` moves a token, `CrownAwarded` plays a toast and chime, `StarsAwarded` floats "+N ★", and so on.

### Task D4: Turn UI and dice
- HUD (uGUI):
  - a current-player banner
  - a Roll button, enabled only when `RollDie` is legal for a human player
  - a die result display (a 2D face, replaced by the 3D die in Phase E)
  - a players panel showing name, colour, stars, crowns as icons, hand counts and status (Sidetrack, Path of Sin, Promoted, In Heaven)
  - an end-timer countdown once it starts, which sends `TimeUp` at zero

### Task D5: Cards and decisions
- `CardPopup`: on `CardDrawn`, shows the card's scan image (`Art/Cards/Original/...` loaded via an `Addressables`-free `Resources` subfolder, or a sprite atlas referenced by a `CardArtLibrary` ScriptableObject built by an editor script) with a Continue button. Scripture cards show "Read aloud" as a heading so the family reads the card out together, as the rules intend.
- `HandPanel`: shows the current human player's cards as thumbnails. Tapping one opens it large.
- `DecisionPopup`: on `DecisionRequired`, shows one button per legal option ("Hand in 3 Scripture cards", "Use Instant Escape", "Play Love (Fruit)", "Go down the sidetrack") and sends the matching command.

### Task D6: Setup, pass-and-play, bots and end screen
- `MainMenu.unity`: the title over a photo of the board, with New Game and Quit buttons and the music playing.
- Setup screen: 2–6 seats, each with a name, a colour (yellow, green, blue, red, orange or purple) and Human, Bot (Normal) or Bot (Easy). Start launches `Board.unity`.
- Pass-and-play: when a human's turn starts, show "Pass to {name}" and wait for a tap before showing their hand.
- `BotDriver.cs`: when the current player is a bot, waits 0.8 s, calls `bot.Choose`, and submits the command.
- `EndScreen`: the reason the game ended, a score table broken down into stars, crowns, card bonus and fruit bonus, the winner, and Play Again.

### Task D7: Pause, settings and saving
- A pause menu with Resume, Music volume, Return to Menu and Quit.
- Autosave: after each turn, write `GameState` as JSON to `Application.persistentDataPath/autosave.json`. On launch, offer "Continue game".

---

# Phase E: 3D assets (Blender MCP)

**Prerequisite:** Evan opens Blender 5.2 with the MCP add-on connected. Check it with `get_objects_summary`. Build each asset in a fresh `.blend` saved under `art/blender/` (via LFS), export it as GLB to `game/Assets/_Project/Art/Models/`, and capture a render for review with `render_thumbnail_to_path`.

### Task E1: Tokens
Cone pawns modelled on the photos of the original tokens: a tapered cone with a rounded top, 2.4 cm tall, with a bevel. Make one mesh with six glossy plastic materials. Keep it under 2,000 triangles.

### Task E2: Die
A rounded cube with inset pips, 1.6 cm, ivory. Make sure the pip layout is correct (opposite faces add up to 7). In Unity, `DieView` shows a short tumble and then snaps to the face for the rolled value. The engine decides the value; the physics is only for show.

### Task E3: Table and card decks
A wooden table top with a large plane and a wood material. Stacked decks of card backs sit in the card bar positions on the board image. Draw animation: the top card lifts and flips into the popup.

Commit each asset: `🍱 Add token models`, and so on.

---

# Phase F: Ship the prototype

### Task F1: Windows build
`BuildScript.cs` adds a `BuildWindows()` editor method that builds `MainMenu` and `Board` to `dist/windows/RotK.exe`. Run:
```powershell
& "D:\Unity Hub\editor\6000.7.0f1\Editor\Unity.exe" -batchmode -quit -projectPath "D:\Github\RotK\game" -executeMethod BuildScript.BuildWindows -logFile "$env:TEMP\rotk-build-win.log"; $LASTEXITCODE
```
It should print `0` and produce the `.exe`. Zip it as `dist/RotK-Christmas-Windows.zip`. Don't commit `dist/`.

### Task F2: Android APK (if time allows)
Check whether the Android Build Support module is installed in Unity Hub; if not, ask Evan to add it. `BuildScript.BuildAndroid()` targets ARM64, with a minimum API level of 26, landscape orientation, and debug signing, which is fine for sideloading. Output: `dist/RotK-Christmas.apk`.

### Task F3: Playtest and fixes
1. Play three complete games against bots: 2, 4 and 6 players, ending by Rapture, by timer and by all players reaching Heaven.
2. Play one pass-and-play game, with Evan if possible.
3. Log every bug as a GitHub issue. This needs Evan's approval before posting; alternatively keep a checklist in `docs/review/playtest-2026-12.md`.
4. Fix the blockers. Re-run `dotnet test`, including the simulation.

### Task F4: Family handoff
- Write `dist/README-family.txt`: how to install, a short "how to play" based on RULES.md, and a note on which rules are our best guesses (G1–G7).
- Add a "Dedicated to Rev. David A. Wagner" line on the title screen and in the credits.
- Send the zip and APK to Evan with SendUserFile.

---

## Done when

- `dotnet test engine/RotK.sln` is green, including the 10,000-game simulation.
- Evan has approved the board overlay.
- The card data has been reviewed.
- A full game can be played from menu to end screen on Windows: pass-and-play with 2 humans, and solo against 5 bots.
- Escape, cancel and Rapture choices all work through the UI.
- The Windows zip (and the APK, if built) has been delivered to Evan.

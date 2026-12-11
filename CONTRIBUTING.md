# Setting up Rewards of the Kingdom for development

This guide takes a new programmer from an empty machine to running the game in the Unity editor, running the tests, and (optionally) working with Claude through the Unity and Blender connections. Follow the steps in order; each one says how to check that it worked.

Commands are for **PowerShell on Windows**, which is what the project is developed on. macOS works for everything except the Scripture voice script (step 8), with the same tools and versions.

---

## 1. Get access

- You need a GitHub account. The repository is **github.com/EvanMcCormick/RotK**.
- To push changes, Evan has to add you as a collaborator. Accept the invitation from the email GitHub sends, or from github.com/notifications.

## 2. Install the prerequisites

| Tool | Version | Needed for | Where to get it |
|---|---|---|---|
| Git | 2.40 or later | Everything | git-scm.com |
| Git LFS | 3.x | Images, models, audio (372 files) | git-lfs.com (included with Git for Windows) |
| Unity Hub | Latest | Installing and opening Unity | unity.com/download |
| Unity Editor | **6000.7.0f1** exactly | The game | Through Unity Hub (step 4) |
| .NET SDK | **10.0** | Building and testing the rules engine | dotnet.microsoft.com/download |
| A C# editor | Any | Writing code | Visual Studio 2022+ with the "Game development with Unity" workload, JetBrains Rider, or VS Code with the C# Dev Kit and Unity extensions |
| Python | 3.11 or later | *Optional:* the board and card tools in `tools/` | python.org |
| Blender | 5.2 (5.1 or later) | *Optional:* editing the pawns and the die | blender.org |
| Claude Code | Latest | *Optional:* working with Claude (step 7) | claude.com/claude-code |

Check the command-line tools in a new PowerShell window:

```powershell
git --version
```

```powershell
git lfs version
```

```powershell
dotnet --list-sdks
```

The last command should list a `10.0.x` SDK.

You also need a free Unity account (Unity Personal is fine) to sign in to Unity Hub.

## 3. Clone the repository

Turn on Git LFS once per machine, then clone:

```powershell
git lfs install
```

```powershell
git clone https://github.com/EvanMcCormick/RotK.git
```

```powershell
cd RotK
```

```powershell
git lfs pull
```

The download is roughly 350 MB, most of it scans and photos of the original game in `Reference Material/`.

**Check:** open `data/board/board_rectified.jpg`. It should be a photo of the board. If it's a tiny text file starting with `version https://git-lfs`, LFS didn't run: repeat `git lfs install` and `git lfs pull`.

**Recommended:** let Git merge Unity's scene and asset files with Unity's own merge tool. `.gitattributes` already asks for it; this tells Git where the tool is. Adjust the path if Unity Hub installs editors somewhere else (Evan's are in `D:\Unity Hub\editor\`):

```powershell
git config merge.unityyamlmerge.name "Unity SmartMerge"
```

```powershell
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -h -p --force %O %B %A %A"
```

```powershell
git config merge.unityyamlmerge.recursive binary
```

## 4. Install Unity 6000.7.0f1

1. Open Unity Hub and sign in.
2. Go to **Installs → Install Editor** and choose **6000.7.0f1**. If it isn't listed, open the Unity download archive (unity.com/releases/editor/archive), find 6000.7.0f1 and click **Install** there; it opens in Unity Hub.
3. When Unity Hub asks for modules, tick:
   - **Android Build Support**, with **OpenJDK** and **Android SDK & NDK Tools** under it, for the Android build.
   - **Windows Build Support (Mono)** if you're on a Mac. On Windows it's already included.
   - Your C# editor, if Unity Hub offers it and you don't have it yet.

   iOS builds need a Mac with Xcode. They aren't set up yet.

You can add modules later from **Installs → ⚙ (next to 6000.7.0f1) → Add modules**.

## 5. Build the rules engine

The rules live in a plain C# library in `engine/`, separate from Unity. Building it also copies `RotK.Engine.dll` and the JSON in `data/` into the Unity project. Those copies aren't committed, so **Unity shows compile errors until you've done this once**.

From the repository folder:

```powershell
dotnet build engine/RotK.sln
```

```powershell
dotnet test engine/RotK.sln
```

**Check:** the test run ends with `Passed!` and about 111 tests, and these folders now exist:

- `game/Assets/_Project/Plugins/RotK.Engine/`
- `game/Assets/_Project/Resources/Data/`

Run `dotnet build engine/RotK.sln` again whenever you pull changes to `engine/` or `data/`, or change them yourself.

## 6. Open the project in Unity

1. In Unity Hub, choose **Projects → Add → Add project from disk**.
2. Go into the `RotK` folder and select the **`game`** folder, then click **Select Folder**. Selecting `RotK` itself gives "Please add a valid project".
3. Open **game** from the list. If Unity Hub asks which editor to use, pick 6000.7.0f1.

   The first open imports everything and takes several minutes.
4. In the **Project** window, open `Assets/_Project/Scenes/Main.unity` and press **Play**.

**Check:** the title screen appears over the board, and the **Console** window (Window → General → Console) shows no red errors.

Things to know about the Unity project:

- **The scene is built from code.** `Main.unity` holds only a camera, a light and the `App` object. The board, tokens, cards and menus are created by the scripts in `Assets/_Project/Scripts/`. Don't hand-edit the scene; **RotK → Rebuild Main Scene** regenerates it.
- **Play mode starts without reloading scripts** (Project Settings → Editor → Enter Play Mode Settings), so Play starts in about a second. The catch is that `static` fields keep their values between Play sessions. Any class with a mutable `static` field must reset it in a method marked `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, and carry `[NoAutoStaticsCleanup]`. `Sfx.cs` and `GameData.cs` show the pattern.
- **Packages install themselves** from `game/Packages/manifest.json`, including Unity's AI Assistant package, which provides the Unity connection for Claude (step 7).

## 7. Optional: work with Claude in Unity and Blender

The project was built with Claude Code driving the Unity editor and Blender through MCP servers. You don't need this to work on the game, but it's how most of the work so far was done.

### Claude Code

Install Claude Code, either the Claude desktop app (Code tab) or the command-line tool, and open the `RotK` folder in it.

The `.claude/` folder in the repository is ignored by Git. Your own Claude permission settings stay on your machine.

### Unity connection

The `com.unity.ai.assistant` package is already in the project. It runs a bridge inside the editor and installs a relay program to `%USERPROFILE%\.unity\relay\`.

1. With the project open, go to **Edit → Project Settings → AI → Unity MCP Server**. **Unity Bridge** should say **Running**. If it says **Stopped**, click **Start**.
2. Connect Claude Code to the relay, either way:
   - In the same settings page, expand **Integrations**, choose **Claude Code**, and click **Configure**.
   - Or run this once in PowerShell:

     ```powershell
     claude mcp add --scope user unity-mcp -- "$env:USERPROFILE\.unity\relay\relay_win.exe" --mcp
     ```

     On a Mac, the relay is `~/.unity/relay/relay_mac_arm64.app/Contents/MacOS/relay_mac_arm64` (Apple silicon) or `relay_mac_x64` (Intel).
3. Start a Claude session in the `RotK` folder and ask it to read the Unity console. The first time it connects, Unity shows the connection under **Pending Connections** on that settings page. Click **Allow**.

If you have more than one Unity editor open, the relay connects to the first one it finds. Add `--project-path "<path to RotK>\game"` after `--mcp` to pin it to this project.

Unity marks this MCP server as deprecated in favour of its new Unity CLI, but it works with 6000.7.

### Blender connection

1. Install Blender Lab's **MCP** add-on in Blender 5.2 by following the add-on steps at blender.org/lab/mcp-server, then enable it in **Edit → Preferences → Add-ons**. It comes from the Blender Lab extensions repository, not the default one.
2. Connect Claude to it. In the Claude desktop app, install the **Blender MCP** extension from Settings → Extensions. For other clients, follow the Blender Lab page.
3. Keep Blender open with the add-on's server running while Claude works. The pieces are in `art/blender/pieces.blend` and are exported as FBX to `game/Assets/_Project/Resources/Models/`.

### ComfyUI

ComfyUI is only used for art experiments and isn't needed to build or run the game. If you set it up, it serves on `http://127.0.0.1:8188` by default.

## 8. Optional: the Python and voice tools

The scripts in `tools/` rebuild the board image, the board overlay and the card review sheet. You only need them when changing those.

```powershell
python -m pip install -r tools/requirements.txt
```

Each script's first lines give its usage. Run the board tool tests with:

```powershell
python -m pytest tools/board
```

`tools/tts/generate_scripture.ps1` regenerates the Scripture read-aloud clips with the Windows voice "Microsoft Richard". It runs on Windows only. See the README.

---

## Day-to-day workflow

- **Branch:** for now everyone works on `main`. Run `git pull` before you start, commit small, and push when a change works. Say in the chat or the commit message what you changed.
- **Commit messages:** a Gitmoji and a short summary, for example `🐛 Show the rolled number on the 3D die` or `✨ Credits screen`. Add a line or two of explanation when the reason isn't obvious.
- **Changing the rules engine:** write or update a test in `engine/tests/` first, then change `engine/src/`.
  1. Run `dotnet test engine/RotK.sln`.
  2. Run `dotnet build engine/RotK.sln` to copy the new DLL into Unity.
  3. Switch back to Unity, which reloads it.
- **Changing the board or cards:** edit the JSON in `data/`, then run `dotnet build engine/RotK.sln`. The tests check the board against the margin statistics printed on the original board.
- **Rules:** every rule is numbered in `docs/rules/RULES.md`, and code and tests refer to those numbers. Rules marked **[I]** are temporary answers until the Wagner family confirms them (GitHub issue #2).
- **Automatic checks:** GitHub Actions runs the engine tests on every pull request, and on pushes that change `engine/` or `data/`.
- **Never commit:** `dist/` (built games), or `game/Library`, `game/Temp`, `game/Logs` and `game/UserSettings` (Unity caches). `.gitignore` already excludes them.

## Building the game

See **Building the players** in `README.md`. Close the Unity editor first if you build from the command line, because Unity allows only one copy of the editor to open a project at a time. Or run **RotKBuild.BuildWindows** / **BuildAndroid** from inside the open editor.

## Troubleshooting

| Problem | Fix |
|---|---|
| Unity shows errors about `RotK.Engine` or missing types | Run `dotnet build engine/RotK.sln` (step 5). |
| Images are pink or missing, or a `.png` is a small text file | Run `git lfs install` then `git lfs pull`. |
| Unity Hub: "Please add a valid project" | Select the `game` folder, not `RotK`. |
| Unity Hub can't find 6000.7.0f1 | Install it from the Unity download archive (step 4). |
| A command-line build says another Unity instance is running | Close the Unity editor, or build from inside it. |
| Claude can't connect to Unity | Check **Unity Bridge** is **Running**, approve the pending connection, and check the relay path. If more than one editor is open, add `--project-path`. |
| Something behaves differently on the second Play | A `static` field isn't being reset (see step 6). |
| `dotnet test` can't find an SDK | Install the .NET 10 SDK and open a new terminal. |

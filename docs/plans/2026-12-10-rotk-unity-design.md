# Rewards of the Kingdom: Unity Design

**Date:** 2026-12-10
**Status:** Approved design, not yet implemented

## Summary

*Rewards of the Kingdom* is a Bible-based family board game for 2–6 players, created in the 1980s by Rev. David A. Wagner (Fountain Family Games). We are rebuilding it as a digital game in Unity, sold commercially on PC, iOS and Android, with online cross-play.

The earlier Godot attempt (a main menu and music) is discarded. Nothing is ported.

## Decisions

| Topic | Decision |
|---|---|
| Rights | Derek Wagner, David's son, has given full blessing. The original board, rules, card text, name and branding may be used in full. A written confirmation is recommended for store and publisher reviews. |
| Platforms | Windows, macOS, iOS and Android from day one, with online cross-play. |
| Rules | A faithful representation of the original. Only changes that digital play requires are made, and each is documented. |
| Art | The original board redrawn as a premium edition that faithfully replicates it. The stained-glass images in `Assets/images` were experiments and are not the direction. |
| Business model | Pay once, with everything included. No ads and no in-app purchases at launch. |
| Launch modes | Online private games (join code), bots (fill seats or solo), and pass-and-play. |
| Not at launch | Public matchmaking, asynchronous play. |
| Online architecture | One player's device hosts, using Unity Gaming Services (Multiplayer Sessions: Lobby and Relay). Includes host takeover. |
| Team and pace | Evan and Claude, as a side project. |
| Voice | AI text-to-speech for Scripture read-aloud, recorded ahead of time. It can be swapped for a narrator later. |

## 1. Architecture

There is one Unity 6 project (6000.7.0f1, Universal Render Pipeline) for all platforms, with a lighter graphics profile on mobile. There are four layers, and each depends only on the one below it.

1. **Rules engine.** Plain C# with no Unity dependency.
   - Holds the full game state: positions, hands, decks, stars, crowns, turn order and the end-game clock.
   - Players send commands such as `RollDie`, `PlayScriptureEscape` or `PlayFruit`. The engine checks each command, applies it, and returns events such as `Moved`, `CardDrawn` or `CrownAwarded`.
   - It acts as the Steward.
   - Random numbers come from a recorded seed, so games can be replayed exactly.
2. **Game data.**
   - `board.json` holds the board's spaces (155 per the margin statistics), their links and the sidetrack and Path of Sin branches.
   - `cards.json` holds the 410 cards.
   - Card effects are written as data (for example `{"type": "AllPlayersMove", "spaces": -3}`), so fixing a transcription never needs a code change.
3. **Session layer.** One interface covers both local and online games.
   - **Local** (pass-and-play, solo with bots): the engine runs on the device.
   - **Online:** the engine runs on the host. Other players join with a code, and commands and events travel over Relay.
   - Bots plug in at this layer and send the same commands humans do.
4. **Presentation.** The 3D table, board, tokens, cards, user interface, audio and text-to-speech. It only plays back engine events and never decides a rule.

**Services:**
- Unity Authentication, with anonymous sign-in at first.
- Store purchase checks for Steam, the App Store and Google Play.
- There is no backend server or database of our own.

## 2. Content and Rules Data

**Rules: `RULES.md`.**
- Every original rule, numbered (R-xx), so code and tests can refer to it.
- **Gaps** are marked open until Derek answers ([EvanMcCormick/RotK#2](https://github.com/EvanMcCormick/RotK/issues/2)):
  - Page 6 of the rules is missing: the rest of PATHS OF SIN and all of FRUIT OF THE SPIRIT CARDS.
  - The bonus per Scripture or Fruit card held is 5 points in the Winning rules but 15 points in the Rapture rule.
- **Digital adaptations**, kept to a minimum:
  - The app acts as Steward.
  - The 5- or 10-minute clock that starts when the first player reaches Heaven runs as a real on-screen timer.
  - The order in which all players resolve an all-players card is defined exactly.

**Board: `board.json`.**
- I map each space from the 44 photos and the blank blueprint. For each space it records:
  - type and original colour
  - its place in the path order and its links
  - for branches, the space it leaves from and where it returns to
  - any printed text
- It is checked against the statistics printed in the board margin: 155 spaces in total, with 5 crown, 27 activity, 18 fruit, 9 scripture, 11 instant escape, 7 bonus-point and 10 extra (printed scripture or blank). The board went through eight blueprint revisions, so any mismatch is documented rather than forced to fit.
- Evan signs it off against an overlay drawn on the photos.

**Cards: `cards.json` and a review sheet, `cards.xlsx`.**
- Transcribed from the scans:
  - **Activity cards:** title, text, star value, effect, and whether the card is kept
  - **Scripture cards:** heading, KJV verse and reference
  - **Fruit of the Spirit cards:** fruit, text, and what it cancels
  - **Crown cards:** name, star value and verse
  - **The Rapture card**
- KJV verses are checked against public-domain text.
- Anything unreadable is flagged, not guessed.
- Counts must match the board margin: 30 crown, 78 activity, 54 fruit, 73 scripture, 175 star point and 1 Rapture, 410 in total.

**Order of work:** rules, then board, then cards. The engine starts once the rules and board exist. Cards are added as they are transcribed.

## 3. Art and Audio

- **Board artwork, drawn from data.** A script draws the spaces and paths from `board.json`: the original layout, colours and arrows with clean lettering. It outputs an SVG master and 8K (PC) or 4K (mobile) textures.
- **Illustrated panels** (Graveyard, Heavenly City, Crucifixion scene, corner art). Each is redrawn in ComfyUI on the RTX 5070 Ti, starting from a crop of the original photo and keeping its composition (ControlNet with img2img). Evan approves each panel. Any panel can be replaced by an illustrator later.
- **3D, made in Blender 5.2** and exported to Unity as FBX/GLB:
  - the folding board with a linen finish and card-bar trays
  - six cone tokens, the die and the card decks
  - the table and room
  - low-detail versions for mobile
- **Cards.** Templates re-typeset each card while keeping its original structure: the star with the point value in the upper right, a heading, then the text. Each card type keeps its colour and shape. Text is laid out at runtime from `cards.json`. An "Original Cards" view of the handwritten scans may come after launch.
- **Audio:**
  - The Scripture and crown verses are recorded ahead of time with a high-quality text-to-speech voice.
  - The music is ROTK1 and ROTK2, once confirmed they can be shipped commercially.
  - Sound effects for dice, cards, token steps and crowns.
- **Disclosure.** `CREDITS.md` tracks AI-generated art and voice for the stores' disclosure requirements.

## 4. Gameplay, Online Flow, Bots and Failures

**A turn:**
1. Roll the die.
2. The token steps space by space, and crowns passed over are collected automatically.
3. The space resolves:
   - Drawn cards are revealed to everyone.
   - Scripture is read aloud. Players can skip the reading.
   - All-players cards resolve clockwise, one player at a time.
4. Only legal escapes are offered: 3 Scripture cards, an Instant Escape card, or a Fruit card. Online, each offer has a countdown.

**Screen layout:**
- A side panel shows each player's stars, crowns and hand size.
- On phones the layout is portrait-friendly, with the hand at the bottom and the board zoomable.
- An interactive tutorial walks a new player along the Gospel Road.

**Online flow:**
1. The host picks Host Game and sets 2–6 seats, with bots in any of them.
2. The host gets a 6-letter join code.
3. Friends join from any platform.
4. Each player sees only their own hand.

**Bots:**
- **Easy** uses escape cards at random.
- **Normal** saves Scripture cards for Paths of Sin, plays Fruit cards on costly activity cards, and keeps cards for the end-game bonus.

**Failures:**
- **A player drops out.** The seat waits 60 seconds, then a bot takes over. The player can rejoin and take the seat back.
- **The host drops out or their phone is backgrounded.**
  1. The game pauses and everyone sees "Host reconnecting…".
  2. After about 20 seconds, the next player in seat order becomes host. They rebuild the game from their own copy of the state and open a new Relay connection, and the others rejoin automatically.
  3. If no one can take over, the game is saved locally so it can be resumed.
  - The host could in theory see hidden deck order. We accept this for private games.
- **Commands are numbered,** so a duplicate or out-of-order command is never applied twice.
- **Each client checks its state** against the host's with a fingerprint after each turn. If they differ, the client downloads a fresh copy and the mismatch is logged.
- **Local games** autosave every turn.

## 5. Testing

- **Unit tests:** at least one for every numbered rule (R-xx) and every card effect. They run on every commit.
- **Replay tests:** seeded games, recorded once, must replay identically.
- **Simulation:** 10,000 headless bot games per run. They check for:
  - games that never end
  - impossible states, such as negative stars or a duplicate card
  - game length against the original's 45–55 minute average
- **Network tests:** Unity Multiplayer Play Mode with 2–4 players, forced host drop-outs and added lag.
- **Device checks:** a phone, a tablet and a PC in one online game before each milestone.

## Milestones

| # | Milestone | Done when | Length |
|---|---|---|---|
| M0 | Setup | Unity 6 project in this repo, Godot files removed, ComfyUI installed, decision on repo visibility | 1–2 wks |
| M1 | Rules and board data | `RULES.md` and `board.json` approved, overlay checked against the photos | 3 wks |
| M2 | Engine | Engine and bots pass all tests and the 10,000-game simulation | 3–4 wks |
| M3 | Playable locally | Pass-and-play and solo with bots, using placeholder art | 2–3 wks |
| M4 | Online | Join codes, cross-play and host takeover working on PC and phone | 3 wks |
| M5 | Art and audio | Board, panels, 3D pieces, card templates, text-to-speech and music | 6–8 wks, partly alongside M2–M4 |
| M6 | Launch | Tutorial, polish, purchase checks, age ratings, AI disclosure, store submissions | 4–6 wks |

Card transcription runs alongside M1–M4. Target: a playable online build in about 3 months, and store launch in about 6–9 months.

## Open Items

- Derek's answers on the missing rules ([EvanMcCormick/RotK#2](https://github.com/EvanMcCormick/RotK/issues/2)).
- Written rights confirmation from the Wagner family.
- Whether ROTK1 and ROTK2 can be shipped commercially.
- Whether the public repo should be made private, or the reference material moved out of it, before launch.

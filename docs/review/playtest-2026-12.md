# Playtest notes: Christmas 2026 prototype

These playtests ran on 2026-12-10 in the Unity editor (6000.7.0f1) at 20× speed. "People" seats were played by the test autopilot, which presses the first option on every prompt, including the "Pass the device to …" screen. The rules engine's own tests (111, including a 10,000-game simulation) are run separately with `dotnet test engine/RotK.sln`.

## Results

| Round | Players | People | Ending | Turns | Errors |
|---|---|---|---|---|---|
| 1 | 2 | 2 | Rapture | 18 | 0 |
| 1 | 4 | 1 | Time up | 131 | 0 |
| 1 | 6 | 0 | Time up | 228 | 0 |
| 2 | 2 | 2 | All in Heaven | 75 | 0 |
| 2 | 4 | 1 | Time up | 116 | 0 |
| 2 | 6 | 0 | Rapture | 183 | 0 |
| 3 | 2 | 2 | Rapture | 39 | 0 |
| 3 | 4 | 1 | All in Heaven | 144 | 0 |
| 3 | 6 | 0 | Rapture | 47 | 0 |

Every player count reached a proper ending, and all three endings came up: the Rapture card, the clock running out after the first player reached Heaven, and every player in Heaven.

Separate builds and runs also covered:
- the escape and Fruit choices
- reading a card from the hand
- pause, then save and return to the menu, then Continue
- Scripture read-aloud (26 readings in one game)
- phone and tablet screen shapes

## Bugs found and fixed

| Bug | Fix |
|---|---|
| The 3D die always landed the same way up, whatever was rolled (the 2D die was right). The model was imported without Read/Write, so the face map couldn't be read. | Read/Write on `die.fbx`. Checked: six faces, opposite faces add up to 7. |
| A card still flying off its deck when a game ended stayed hanging over the board. | Decks remove their in-flight card when the game ends. |
| In the editor, static state carried over from one Play session to the next (Play mode starts without a domain reload). | Each class resets its statics at the start of Play. |
| Three-digit star totals overlapped the word "stars"; Bible references wrapped mid-name. | Layout fixes. |

## Still to check by hand

- [ ] A real pass-and-play game with family members, to check pacing, the read-aloud volume and whether the prompts are clear.
- [ ] The Android APK on a phone and a tablet: touch controls, text size, performance.
- [ ] Listen to a few Scripture readings and decide whether the voice is good enough for Christmas.
- [ ] How long a real game takes. David's notes give 45–55 minutes; the simulation averages about 99 turns.
- [ ] The rules marked [I] in `docs/rules/RULES.md` (G1–G13), once David or the family answer issue #2.

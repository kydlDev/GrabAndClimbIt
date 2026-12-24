# Changelog

## 1.0.1

### New
- **Play it in your language:** every text, the settings page included, can be translated. Copy `config/GrabAndClimbIt/translation/English.json` to `German.json`, `French.json` and so on and translate the right-hand side of each line.

### Changed
- Needs KydlCore 1.3.0 or newer. It now does the start-up, the F6 page and the settings for every KydlDev mod; nothing changes while you play.
- README: shorter.

### Testing
- Unit tests: 109 (3 of them check a rule with random values, FsCheck)
- Integration tests: 84
- Coverage of the testable code: 100%. Mutation testing (Stryker): 90.3% of the changes to the code are noticed by the tests, in every file at least 85%
- Benchmarks: 4, all inside their time limits
- TestLab tests: 44 in the suite, run 3 times in a row in the game on this build, all passed
- Visual tests: 1 (the F6 pages)

## 1.0.0
- First version (project created 2026-12-06).
- Ledge climbing: walk forward and jump at a ledge 1.8 m to about 3 m high and the character grabs the edge with both palms and pulls up onto it, with its own animation.
- Higher ledges up to 3.8 m: press Jump again in the air at the wall and the hands grab the edge from where you are in the jump.
- Works on rocks and hills: sloped tops and slanted faces are measured correctly; a walkable slope is never climbed.
- Weapons and tools are put away for the climb and drawn again on top; no climbing while encumbered.
- Client-only: join any server with it; other players need nothing.
- Settings in the KY hub (F6): Enable Mod, debug log.
- The climbing animation was checked from eight sides and the front on every frame: no crossing legs, no backward knees, feet stay flat on the ledge.
- Tested in game with the full TestLab suite (41 tests with real key presses, 3 green full runs in a row of this build).
- Unit tests: 95
- Integration tests: 75
- TestLab tests: 41
- Visual tests: 0 (the mod has no icons or viewer of its own)

# Changelog

## 1.0.1

### Changed
- The code that starts the mod, adds its F6 page and reads the settings of older versions comes from KydlCore 1.3.0 instead of an own copy. Nothing changes while you play.
- Needs KydlCore 1.3.0 or newer. KydlCore writes `config/GrabAndClimbIt/translation/English.json` when the game starts; copy it to `German.json`, `French.json` and so on to translate the mod.
- The settings page (F6) shows every section name, setting name, description and the tab title in your language too.
- Internal clean-up: no code-analysis suppressions are left.

### Testing
- Unit tests: 95
- Integration tests: 84
- Mutation score: 83.9%
- TestLab: the whole suite passed in each of 3 runs on the release DLL
- Visual tests: 1 (F6 pictures, reviewed)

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

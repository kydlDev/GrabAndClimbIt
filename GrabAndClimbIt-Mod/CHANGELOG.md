# Changelog

## 1.0.0
- First version (project created 2026-12-06).
- Ledge climbing: walk forward and jump at a ledge 1.8 m to about 3 m high and the character grabs the edge with both palms and pulls up onto it, with its own animation.
- Higher ledges up to 3.8 m: press Jump again in the air at the wall and the hands grab the edge from where you are in the jump.
- Works on rocks and hills: sloped tops and slanted faces are measured correctly; a walkable slope is never climbed.
- Weapons and tools are put away for the climb and drawn again on top; no climbing while encumbered.
- Client-only: join any server with it; other players need nothing.
- Settings in the KY hub (F6): Enable Mod, debug log.
- Tested in game with the full TestLab suite (36 tests with real key presses, run full2 2026-12-07: all green).
- Unit tests: 83
- Integration tests: 49
- TestLab tests: 36
- Visual tests: 0 (the mod has no icons or viewer of its own)

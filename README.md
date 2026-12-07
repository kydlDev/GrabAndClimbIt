# GrabAndClimbIt

Ledge climbing for Valheim: walk toward a ledge and press Jump, and your character grabs the edge with both palms and pulls up onto it, with its own grab-and-pull-up animation. Client-only.

## Features
- **Walk + Jump at a ledge climbs it.** Ledges whose top is 1.8 m to about 3 m above the ground (what a normal jump brings your hands to), within about 0.8 m in front of you, flat enough to stand on and with room for your character.
- **Higher ledges, up to 3.8 m:** jump at the wall and press Jump again in the air - the hands grab the edge from wherever you are in the jump.
- **Works on everything solid:** your buildings, rocks, cliffs, trees and ships.
- **Hands on the edge:** both palms are placed on the real edge for every ledge height, and the climb ends standing on the top.
- **Hands free for the climb:** whatever is in your hands is put away when the climb starts and taken back into your hands on top.
- **Plays fair:** no climbing while encumbered, swimming, attacking, dodging, sitting or already climbing; standing still and pressing Jump is the normal jump. Lower tops are left to the normal jump, higher walls cannot be grabbed.
- **Client-only:** join any server, modded or not; nobody else has to install it.

## How to use
- Requires **KydlCore** (installed automatically by the mod manager).
- Walk toward the ledge and press **Jump** while you are still moving forward.
- Turn the mod on or off at any time in the **KY hub (F6)** -> GrabAndClimbIt -> Settings.

## Configuration
`BepInEx/config/com.kydldev.GrabAndClimbIt.cfg` (or the KY hub, F6, or a configuration manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |

Edits to the file are picked up while the game runs.

## Multiplayer
Client-only: only the player who climbs needs the mod. Other players do not see the climbing animation; they see your character move up onto the ledge through the game's normal movement updates. If several players have it, keep the versions the same.

## Bug reports
Turn on `[DebugLog] Enable`, climb (or try to) once more, and attach `BepInEx/LogOutput.log` with a short note on where you climbed (what kind of wall or rock, how high). Lines starting with "ledge climb" say why a jump stayed a normal jump.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev

## License

MIT, see [LICENSE](LICENSE). You are free to use and modify this mod. If you redistribute it or a modified version, keep the copyright notice and credit **kydl-dev** as the original author.

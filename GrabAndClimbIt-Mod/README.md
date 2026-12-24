# GrabAndClimbIt

Walk toward a ledge, press Jump, and your character grabs the edge with both palms and pulls up onto it, with its own animation.

## How to climb
- **From the ground:** walk forward and jump at a ledge between 1.8 m and about 3 m high.
- **Higher, up to 3.8 m:** jump at the wall and press Jump again in the air.
- It works on buildings, rocks, cliffs, trees and ships, if the top is flat enough and has room for you.
- Whatever is in your hands is put away for the climb and drawn again on top.
- No climbing while encumbered, swimming, attacking, dodging or sitting. Standing still and pressing Jump is the normal jump, and so is a lower ledge.

## Settings
Press **F6** and pick GrabAndClimbIt, or edit `BepInEx/config/com.kydldev.GrabAndClimbIt.cfg`.

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Switches the mod on and off while playing |
| DebugLog / Enable | false | Detailed log lines for bug reports |

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Only the player who climbs needs it, together with KydlCore, on any server. Others see you move up onto the ledge, without the climbing animation. If several players have it, keep the same version.

## Bug reports
Turn on `[DebugLog] Enable`, try the climb again and attach `BepInEx/LogOutput.log`. Lines that start with "ledge climb" say why a jump stayed a normal jump.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev

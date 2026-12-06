# GrabAndClimbIt - test coverage (spec 12)

Every requirement, and where it is tested. **Automated** = covered by an automated test that ran green; **Manual** = needs a person
(`GrabAndClimbIt-Manual` suite or the release checklist); **Gap** = not covered yet. Never mark an untested behaviour as covered.
Update this file with every feature and every new test.

| Feature / requirement | Unit | Integration | TestLab | Manual | Status |
|---|---|---|---|---|---|
| Loads with its exact KydlCore, no errors | - | ManifestTests, ArchitectureRulesTests | startup-clean | - | Automated |
| KY hub page (F6): registered, tabs, opens / closes | - | - | hub-page | hub-look (theme, real keys) | Automated + Manual |
| Feature switches live (Enable Mod / Enable), no stale tabs | KydlCore.Core FeatureRegistry | - | feature-toggle | - | Automated |
| Player config layout (Enable Mod, DebugLog, ranges) | - | SettingsTests | (configOverrides) | - | Automated |
| Harmony patch targets still exist in the game | - | PatchTargetsTests | - | - | Automated |
| Settings tab stays in F6 while Enable Mod is off (switch back on) | - | - | feature-toggle (settingsTab) | - | Gap (suite not run yet) |
| Ledge rules: walk + jump, height 1.0-2.2 m, wall distance, top slope, headroom, encumbered, busy (D-004/005/006/008) | LedgeRulesTests | - | - | - | Unit green; game Gap |
| Climb path: parse GrabClimbPath.json, scale to the ledge, clamp | ClimbPathTests | - | - | - | Unit green; game Gap |
| Climb in game: probe real geometry, player ends on the top, no vanilla jump (2 m stone wall) | LedgeRulesTests, ClimbPathTests | - | climb-wall | TESTLOG T-004-1 | Gap (suite written, not run) |
| Standing jump stays vanilla in front of a wall | LedgeRulesTests | - | climb-standing | - | Gap (suite written, not run) |
| Climb check catches a missing climb (negative) | - | - | climb-negative (expectFailure) | - | Gap (suite written, not run) |
| Palm IK on the edge (D-014) | GripWindowTests | - | climb-wall (palmsOk) | TESTLOG T-004-1 | Gap (suite written, not run) |
| Weapons put away and drawn again (D-008), animation looks right, camera | - | - | - | TESTLOG T-004-1 | Manual, Gap |
| Persistence (relog) | | | | | Gap |
| Multiplayer (virtual player `peerJoin`) | | | | real 2-player smoke test | Gap |
| KY-Items contributions | | | | | Gap |

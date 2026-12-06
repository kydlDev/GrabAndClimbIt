The mod seems to do nothing, what do I check?

Check that KydlCore is installed (GrabAndClimbIt needs it), that Enable Mod is on in the KY hub (F6) and that you are walking forward when you press Jump in front of a ledge between about 1 m and 2.2 m high. If it still does not climb, turn on the debug log, try again and look in BepInEx/LogOutput.log for lines starting with "ledge climb": they say why a jump stayed a normal jump.

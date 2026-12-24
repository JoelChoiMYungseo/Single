# Magnetic READY_REPORT

2.1.0-bot-qa source/input tests/official Luau PASS. Unity not started; coordinator slot required.

Run from C:/Users/USER/Single after slot authorization.

```powershell
GorillaTagPort/Tools/MagneticBot/build_bot.ps1 -Action PrepareOnly
GorillaTagPort/Tools/MagneticBot/build_bot.ps1 -Action BuildAndExport
GorillaTagPort/Tools/MagneticBot/build_bot.ps1 -Action InspectBuildReport
```

Actual one-human full course/replay and bot/human replacement tests are Tests/Magnetic/test_bot.py. Existing 2.0.0 ZIP remains the prior verified release. New checker requires Unity Resources CWD as before. SDK/Export/new ZIP/Quest are pending.

Final instruction override is owned by MagneticBotBuilder.ApplyInstructions and runs after both art application calls. Entry is SOLO + BOT OR TWO PLAYERS, actual start circle, 1.5s bot join, human role swapping and human replaces bot. CompanionStatus characterSize=.42. Checker requires all four companion renderer markers hidden initially, collider-free, built-in font and PracticeCompanionDepthFont. Input tests4 passed after text update. Native SDK/bundle proof remains pending slot.

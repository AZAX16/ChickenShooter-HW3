# HW3 verification

The selected checkout contained the authored v4.2 scenes and all four music tracks. The four supplied v4.3 ZIPs were integrity-tested and compared with the local project. Twenty-eight revised PNGs were installed under their existing GUIDs, and all stage WAVs match the v4.3 package byte for byte. The source follows v4.3 campaign and HUD architecture. The campaign and GameManager wiring were serialized in place after the Editor startup failure. Existing scene and wave assets were preserved.

| Check | Status | Evidence |
| --- | --- | --- |
| Authored asset inventory | Passed, static | Four enabled scenes with MainMenu first, unchanged scene GUIDs, three ordered Level Data assets containing 5/7/10 waves, all authored external GUIDs resolved, matching v4.3 art and audio, and serialized Input Actions. See `.hw3-local/evidence/authored-static.txt`. |
| C# API compilation | Passed, standalone compiler | Roslyn from Unity 6000.6.3f1 compiled the runtime, Editor and both test assemblies using the cached Unity project references. See `.hw3-local/evidence/roslyn/compile.log` in the handoff workspace. |
| Unity 6000.6.3f1 validation | Passed on the Linux desktop Editor | `Logs/Editor.log` records structural checks passing for all four scenes both before and during the build. Earlier restricted-session attempts had stopped during Licensing and Package Manager startup. |
| Unity Test Runner, Edit Mode | 30 passed | Unity 6000.6.3f1 on Linux, including the temporary fourth-stage and wave-11 campaign test. |
| Unity Test Runner, Play Mode | 5 passed | Authored scenes tested in Unity 6000.6.3f1 on Linux with isolated checkpoints. |
| Windows x86_64 Mono build | Passed | `Logs/Editor.log` reports `Build Finished, Result: Success`. The x64 PE headers, Mono and Unity runtimes, and serialized MainMenu/Level1/Level2/Level3 order were checked. Build warnings for stripped URP shader variants are recorded in the evidence. |
| Native Windows player smoke test | Not run | The Linux desktop built the Windows target. The owner has yet to launch the extracted build on native Windows. |
| Linux x86-64 player build and launch | Passed | The published project built and ran under Unity 6000.6.3f1 with OpenGL on an isolated X11 display. |
| Gameplay and Inspector captures | Captured on Linux | The report includes the main menu, three stages, three bosses, victory, and the Campaign, GameManager and Stage Director Inspector wiring. |

The original Windows output is preserved in `Builds/Windows/`. The draft includes the executable, data folder, Mono runtime and required libraries. The Unity-generated `BackUpThisFolder_ButDontShipItWithYourGame` directory stays with the local build evidence. The build report, file checksums and verified log summary are in `.hw3-local/evidence/desktop-build/`.

## Linux verification

The test XML and Editor logs are in the local `.hw3-local/linux-qa/run.BxidxN/` evidence folder. Edit Mode verified a temporary campaign with wave 11 and a fourth stage with ID 42. Play Mode verified checkpoint restore, pause and resume, loot before autosave, the rooster warning, the scheduled flank, and the save rewrite on death. In the standalone Linux player, New Game wrote Stage 1/Wave 1 and a cleared wave with loot wrote Stage 1/Wave 2. Continue after a process relaunch preserved all five counters. Both later-stage loss paths resumed Stage 2/Wave 1 with three lives. Right mouse cleared an ordinary formation, and the three recorded stage music outputs matched their assigned source tracks. All three bosses were reached, and a bomb reduced their health bars by 18.0%, 18.5%, and 18.2%. The first two wins advanced the stage with score carryover. Final victory deleted the save, returned to MainMenu and disabled Continue. Later stages and bosses used isolated checkpoint fixtures. The native Windows smoke test below is separate.

## Windows smoke test from a newly extracted folder

Use a separate Windows account or test VM. For the configured company/product names, the player writes `%USERPROFILE%\AppData\LocalLow\P-yawn\Chicken Shooter\savegame.json`. Extracting into a different directory shares the same Windows user save path.

- Launch `ChickenShooter.exe`. Confirm MainMenu starts, Continue is unavailable with a missing or malformed test checkpoint, and New Game starts Stage 1 / Round 1. Check Options and both audio sliders.
- Check 16:10 and 16:9 readability, WASD and the arrows, mouse takeover and clamps, Space and left-click, X and right-click, and Esc pause/resume. Verify no clicks on pause buttons leak into combat.
- Verify 2D hit feedback, temporary invulnerability, and loss of one power tier. Confirm sustained fire, projectiles shooting eggs, and pool reuse in Editor. Test gifts through tier six, the rooster interruption and coordinated dive, the flank warnings and side entry, the asteroid rounds, and late-wave health.
- Confirm Earth/grid/Giant Chicken, Jupiter/belt/V/Mecha-Chicken, and galaxy/compact cyber flock/Emperor are clear in play on the migrated version. Check the three tracks, boss health bar, volleys, sweep, enrage and adds. Verify the bomb clears chickens, eggs and adds and deals 18% of maximum boss HP, rounded up.
- Clear a round and collect the final loot before advancing. Check the saved stage ID, round, score, lives, missiles, power and food. Exit the process, relaunch and Continue. Check the new round and all restored counters.
- Die after advancing to a later stage. Inspect the JSON immediately, before pressing a button. It must contain the same stage, round 1, and three lives. Choose Main Menu and Continue. Repeat the death and choose Retry directly. Confirm final victory clears the save and disables Continue upon return to MainMenu.
- Capture each stage, relevant Inspector views and the extracted Windows player running. Add the captures and actual results to the Persian report.

## Submission handoff

The course-supplied `.gitignore` from `HW3.zip` is installed byte for byte. The accompanying PDF is identical to the six-page brief used by this report. GitHub confirms the repository is public and the authored source is on `main`. The submission ZIP includes the verified repository URL in `Repository.txt`, the complete Windows player and the Persian report. Archive integrity and extraction were checked. Both Unity Test Runner suites passed. Native Windows smoke testing remains pending. The handoff stays local until the student submits it. [Public GitHub repository](https://github.com/AZAX16/ChickenShooter-HW3)

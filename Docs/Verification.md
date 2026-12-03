# HW3 verification

The selected checkout contained the authored v4.2 scenes and all four music tracks. The four supplied v4.3 ZIPs were integrity-tested and compared with the local project. Twenty-eight revised PNGs were installed under their existing GUIDs, and all stage WAVs match the v4.3 package byte for byte. The source follows v4.3 campaign and HUD architecture. The campaign and GameManager wiring were serialized in place after the Editor startup failure. Existing scene and wave assets were preserved.

| Check | Status | Evidence |
| --- | --- | --- |
| Authored asset inventory | Passed, static | Four enabled scenes with MainMenu first, unchanged scene GUIDs, three ordered Level Data assets containing 5/7/10 waves, all authored external GUIDs resolved, matching v4.3 art and audio, and serialized Input Actions. See `.hw3-local/evidence/authored-static.txt`. |
| C# API compilation | Passed, standalone compiler | Roslyn from Unity 6000.6.3f1 compiled the runtime, Editor and both test assemblies using the cached Unity project references. See `.hw3-local/evidence/roslyn/compile.log` in the handoff workspace. |
| Unity 6000.6.3f1 validation | Passed on the Linux desktop Editor | `Logs/Editor.log` records structural checks passing for all four scenes both before and during the build. Earlier restricted-session attempts had stopped during Licensing and Package Manager startup. |
| Unity Test Runner, Edit Mode | Not run | The owner confirmed the suite has not run on the desktop. The temporary campaign test is part of this suite. |
| Unity Test Runner, Play Mode | Not run | The owner confirmed the suite has not run on the desktop. |
| Windows x86_64 Mono build | Passed | `Logs/Editor.log` reports `Build Finished, Result: Success`. The x64 PE headers, Mono and Unity runtimes, and serialized MainMenu/Level1/Level2/Level3 order were checked. Build warnings for stripped URP shader variants are recorded in the evidence. |
| Native Windows player smoke test | Not run | The Linux desktop built the Windows target. The owner has yet to launch the extracted build on native Windows. |
| Gameplay and Inspector captures | Not available | The report uses diagrams and labeled v4.3 source-art samples. |

The original Windows output is preserved in `Builds/Windows/`. The draft includes the executable, data folder, Mono runtime and required libraries. The Unity-generated `BackUpThisFolder_ButDontShipItWithYourGame` directory stays with the local build evidence. The build report, file checksums and verified log summary are in `.hw3-local/evidence/desktop-build/`.

## Remaining Unity Test Runner checks

On the licensed desktop, run Edit Mode and Play Mode in Unity Test Runner and save the XML and Editor logs. The Edit Mode suite includes a temporary campaign with wave 11 and a fourth stage with ID 42 to check ordered progression and checkpoint validation. Batch commands are in the project README.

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

The course-supplied `.gitignore` from `HW3.zip` is installed byte for byte. The accompanying PDF is identical to the six-page brief used by this report. The owner approved a new public GitHub repository for grading. The GitHub connector can read repositories, and the shell could not connect to GitHub to create one. The draft includes the Windows player and report. The named final ZIP needs the public repository URL in a plain-text file and the completed report. Run `unzip -t`, extract to an empty folder, open the PDF, check the URL and launch the extracted EXE on native Windows. The handoff stays local until the student submits it.

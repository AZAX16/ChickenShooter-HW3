# Acceptance checklist

| Item | Check in the authored project or built player |
| --- | --- |
| Scene structure | MainMenu, Level1, Level2, Level3 in scene list. Verify components and non-null serialized references before Play. Only one persistent GameManager after a level transition. |
| Campaign | Complete all 5, 7, and 10 rounds. Verify 1–2 asteroid rounds per sector, distinct entry paths, ship containment, final wave boss and transition banner. |
| Input | Mouse, WASD and arrows clamp at 16:10 and 16:9. Keyboard takes over until fresh pointer movement. LMB/Space fires held; RMB/X uses one bomb per press. Esc pauses/resumes. No stray shots or bombs when clicking Pause. Resume and pause menu controls never repeat a save or restart. |
| Combat | One hit removes one life and downgrades power to a floor of one. Overlapping hazard hits do not bypass the temporary protection. Lasers kill eggs. Food threshold refills one bomb. Confirm 1/2/3-projectile patterns, and bomb clears chicken, egg and boss adds, but only the configured fraction of boss health. |
| Bosses | All three bosses arrive, alternate volley and sweep, enter rage below 30% health, and summon adds. Complete all three distinct encounters; check for fair reaction time. |
| Save | New Game creates Level 1 / Round 1. Close during a later round, reopen the standalone build and Continue. Check all stats. On death in Level 2/3, exit immediately to main menu and Continue: same stage, Round 1, three lives. Also check direct Retry. Corrupt the *test* save and confirm Continue is disabled safely. |
| Presentation | Verify stage music, SFX sliders, theme changes, parallax, particle effects, visible laser bloom and boss HP; check window resize and high DPI. |
| Victory | Last boss shows Victory, clears save, and disables Continue upon return to menu. |
| Standalone | Build with Windows x86_64 Mono, launch on Windows, and verify input/audio plus a full process close/relaunch. Archive the complete build folder. |

## Gameplay acceptance (Windows smoke test pending)
1. Inspect `Level1` → `Stage Systems` → `Stage Director` → `Between Waves` and verify the default is 5 seconds. Open the first assigned Wave Data asset and verify Health = 3. Inspect MainMenu's Canvas and Options button callbacks before Play.
2. At base power, hit a first-wave chicken once without using a bomb: it survives. Finish it after three laser hits.
3. Kill the final chicken while far from its drop. Verify the timed loot phase begins, hostile eggs disappear, and drops stop before leaving the screen. Pause during that phase; the countdown should stand still and resume when unpaused. Collect the last drop and check the next-round JSON marker and food count.
4. Clear the last regular wave before a boss; its loot phase must finish before the boss appears. Defeat a boss and collect its loot before the next scene opens. Confirm the in-game HUD and new checkpoint include the collection.
5. Collect five power gifts from base power and inspect stages 4–6 firing four, five and seven shots respectively. Verify the pips follow the saved level and damage reduces it by one. Collect another gift at six and confirm it stays capped.
6. Test authored Main Menu, Options/Back navigation and proper mouse/keyboard focus, then playtest UI readability and soundtrack at your preferred resolution.

## Submission differences

- **PDF page 4, direct conflict.** Gift upgrades reach power level 6 by owner decision. The brief caps them at level 3.
- **PDF page 5, strict-reading risk.** Ordinary formations enter from above. The telegraphed flank squads enter from the sides.
- **PDF pages 3 and 6, missing or unverified.** Validation and the Windows build passed. Both Unity test suites passed on Linux. Native Windows smoke testing is pending. The official course ignore file is installed and the source is available in the public repository. See [verification](Verification.md) for the local status and steps.

## V4.2 tactics
- Wave 2: interrupt the marked Rooster during the crow countdown; a synchronized dive must not occur. Retry without interrupting, verify the group dives and survivors return.
- Wave 4: clear the front group quickly. The edge warning must appear before attackers, the wave should not end early, and the left squad should enter from offscreen.
- Stage 3 wave 10: verify two side warnings, center pressure, and the late chicken health curve. Compare with Stage 1.
- Kill the final enemy in a flank wave and collect its drops. Confirm hazards no longer spawn and the next checkpoint includes the pickups. Confirm that the Rooster, warnings, audio and both tactic settings can be inspected before Play.

# Chicken Shooter v4.3 | Stage art and campaign architecture

## Existing v4.2 project
1. Exit Play Mode. Back up your project and extract the **v4.3 patch** into your existing Unity project root. Merge `Assets` and `Docs`, keeping existing `Authored` files and `.meta` sidecars.
2. Let Unity recompile. Run **Chicken Shooter → 07 - Apply Campaign and Stage Art Update**, then **02 - Validate Authored Project**.
3. Open the existing stages and verify the new art. Do not regenerate scenes. The upgrade migrates the existing ordered Level Data references into one Campaign asset and refreshes the changed sprite imports. It does not rewrite the wave assets, saves, weapon assets, scenes, or the HUD layout.

For a fresh install, extract both full archives to the same folder, open Unity 6000.6.3f1 and run **01 - Author Project Assets and Scenes**, then **02**. Fresh authoring already creates the Campaign asset.

## Inspector
- **GameManager prefab → Campaign Definition** points to `Authored/Data/Campaign.asset`. Its list is the play order. Each Level Data asset supplies a stable positive stage ID, the scene name, the editable wave array, music and boss reference.
- To author another stage, create/duplicate a scene and Level Data asset, assign a unique stage ID and scene name, wire the stage director and its prefabs, add it to the Campaign, then use **08 - Sync Build Scene List From Campaign**. Changing only the number of waves in an existing level updates save validation automatically; old out-of-range saves are not resumed. Existing v4.2 saves for the unchanged campaign keep the same JSON fields and stage IDs.
- **Shooter HUD** keeps its existing Inspector display references. It now receives C# events for stats, rounds, stage state, tactical readings and save errors.
- The stage planet and parallax sprites, enemy flights, and bosses remain normal SpriteRenderer and prefab references. See `Docs/StageArtPreview.png` for a contact sheet of the actual source assets, not a Unity screenshot.

## Remaining HW3 differences
- **Confirmed:** Gifts still upgrade through tier 6, while the PDF caps gift upgrades at 3. This was left unchanged on request.
- **Strict-reading risk:** Regular formations still enter from the top, but the added flank squads still enter from the left/right edges. A strict all-enemies-from-the-top interpretation would flag those squads. Their behavior was left unchanged.
- **Submission work, not design conflicts:** The course-provided Git ignore file is in place. Unity validation and the Windows x86_64 build passed on the Linux desktop Editor. The Unity project is published on the public `main` branch. Unity Test Runner passed 30 Edit Mode and 5 Play Mode tests on Linux. Native Windows playtesting remains pending. [Public GitHub repository](https://github.com/AZAX16/ChickenShooter-HW3).

The shipped campaign remains 5/7/10 rounds with the same HP, patterns, six tiers, input, loot and boss fights.

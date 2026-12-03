# Chicken Shooter v4.2 | Flock tactics

## Existing v4.1 project

Close Play Mode and back up the project. If you have the **update ZIP**, extract it into the existing game project root, merging `Assets` and `Docs`. Keep your existing `Authored` files and `.meta` files. Let Unity compile, run **Chicken Shooter → 06 - Add Flock Tactics**, then **02 - Validate Authored Project**.

Step 06 adds the authored Rooster prefab and its animation/audio, assigns tactics to existing Wave Data assets, and adds warning labels to the existing HUD. It preserves scene layouts, input wiring, save files, committed custom tactics settings on rerun, and the loot timer. The first application raises under-tuned ordinary chicken HP to the new presets without lowering existing higher values.

## Fresh install

Extract both full ZIPs into the same parent folder and open the merged project in Unity 6000.6.3f1. Run **01 - Author Project Assets and Scenes**, then **02 - Validate Authored Project**. There is no need to run 06 on a freshly authored v4.2 project.

## In the Inspector

- **Wave Data → Rooster Call:** prefab, HP, delay, windup, dive speed and lane spread. Remove the optional Rooster reference to disable it for a wave. Kill the marked Rooster during the windup to prevent the dive; otherwise, the settled flock dives across several lanes and regroups from above.
- **Wave Data → Flank Squad:** left/right/both, squad count, delay, warning time, and movement speeds. **Flank Center Divers** controls how many already-settled center birds dive when the side squad enters. Killing the front group early brings forward the warning, not the flank itself.
- **Wave Data → Health:** ordinary chicken defaults stay 3–4 in Stage 1, rise to 5–8 in Stage 2, and 7–11 in Stage 3. These are individual laser hits at base damage. Rooster HP is separate.
- **Stage Canvas → Shooter HUD:** both edge warnings and the crow countdown share actual authored Inspector references. **Prefab → Rooster:** marker and animated sprites are editable. **Stage Feedback:** the crow clip is a serialized asset.
- **Stage Systems → Stage Director → Between Waves:** untouched. The safe loot countdown still begins after the last scheduled attack or enemy group, and still saves collected loot into the next-round checkpoint.

Stage 1 wave 2 introduces the Rooster. Stage 1 wave 4 introduces a left flank. Late waves combine tactics; Stage 3 wave 10 includes a Rooster and both sides.

The source and archives were checked statically. The authored-scene tests are supplied but have not been run in Unity here.

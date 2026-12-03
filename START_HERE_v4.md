# Chicken Shooter v4.1: pixel-art overhaul and loot window

## If v4 is already running and you only need the input fix

Merge this release's `Assets/ChickenShooter/` into your existing project, keeping `Authored/` and existing `.meta` files. **Do not replace your existing `ProjectSettings.asset`.** In Unity, run **Chicken Shooter → 05 - Repair New Input System**. It updates the existing Player Settings and only the input components in authored scenes. It does not rebuild the menus or levels, replace authored data, or change saved games. Restart Unity if the Editor logs that the backend changed, then run **02 - Validate Authored Project**.

If you downloaded the two ZIPs, extract both to the same parent folder first.

## Keep the project you already have

1. Exit Play Mode and back up your working Unity project.
2. Merge this ZIP's `ChickenShooter/Assets/ChickenShooter/` contents into your existing `Assets/ChickenShooter/` folder. Replace same-name files, but **do not delete the existing folder**. Keep your existing `Authored/` and `.meta` files. On Linux, from your current project's root:

   ```bash
   cp -a /path/to/extracted/ChickenShooter/Assets/ChickenShooter/. Assets/ChickenShooter/
   ```

3. After Unity compiles, run **Chicken Shooter → 04 - Apply Arcade and Loot Update**. It replaces the Main Menu and Stage Canvas layouts, updates prefab artwork and animation and wave health, and wires the six weapon assets into each stage. It does not rebuild the three levels or touch saves. Back up first if you've customized the old menu or HUD.
4. Run **02 - Validate Authored Project**. Open `MainMenu` and press Play.

For a new project, keep the included `ProjectSettings/ProjectSettings.asset` (New Input System is already selected), open with Unity 6000.6.3f1 and use **01 - Author Project Assets and Scenes**, then **02**. A fresh author does not need step 04.

## In the Inspector

- In the authored `Level1/2/3` scene, select **Stage Systems → Stage Director → Between Waves** for the loot countdown (5 seconds), minimum pause between rounds, rest height, and fall speeds.
- In `Authored/Data`, select the assigned Wave Data asset and edit **Health**. Default ordinary chickens take **3–6 hits from single lasers**, depending on stage and wave. The migration raises lower old values without lowering a wave you already tuned. Asteroid HP and boss HP values are unchanged.
- Under **Stage Systems → Stage Director → Weapons**, choose one of the six assigned Weapon Data assets to edit projectile, damage, fire interval, speed, offsets and angles. Existing tiers 1–3 are reused. Tiers 4–6 add four-shot Crossfire, a five-shot Wide Fan and seven-shot Overdrive.
- Open **Stage Canvas** for all editable edge HUD objects, the weapon pips, the boss/loot bar and the simplified pause/game-over panels. On **Shooter HUD** you can tune the pip, life, boss and loot colors.
- Select **Main Menu Canvas** for editable title, button layout, hero Sprite, Options panel, and footer. Button callbacks and audio references are serialized. Audio sliders are under **Options**.
- On enemy prefabs, the **Actor** lists the sprite animation frames and frame duration. On **Shooter Input**, gameplay Input Actions are assigned references. The author/migration tool writes ordinary scene/prefab assets in Edit Mode; nothing builds this layout during Play.

The last enemy no longer discards live pickups. Hazards are cleared, the countdown is visible, and remaining drops stay on screen until picked up or the timer expires. An empty arena gets only a short pause. Loot collected in that window is committed when the next playable round opens.

See `Docs/Credits.md` for released asset sources and `Docs/MenuLayoutPreview.png` for a mock-up of the title layout (not a Unity screenshot). Unity compilation, migration, and playtesting have not been run on the cloud host; see the [acceptance checklist](Docs/Acceptance.md).

# Chicken Shooter | Orbital Defense

Chicken Shooter v4.3 is a Unity 2D, 22-round vertical arcade shooter for GD HW3. This checkout includes the four authored scenes, prefabs, Input Actions and data assets. See [verification](Docs/Verification.md) for the current handoff status.

## First open

1. Open this project in **Unity 6000.6.3f1 (45d8eee7de74)** with **Windows Build Support (Mono)** installed. Let Unity resolve and import the pinned packages.
2. Open `Assets/ChickenShooter/Authored/Scenes/MainMenu.unity`. Play from this scene. The existing authored assets are already in place.
3. Run **Chicken Shooter → 02 - Validate Authored Project**. Check Project Settings → Player → Active Input Handling for **Input System Package (New)** and inspect **Stage Systems** in a gameplay scene.
4. Move with the mouse, WASD or arrows. Left click or Space fires. Right click or X uses a bomb. Esc pauses and resumes.
5. Run Edit Mode and Play Mode in Unity Test Runner, then **Chicken Shooter → 03 - Build Windows x86_64**. Keep the entire `Builds/Windows/` directory.

## How this is wired

- The **GameManager** prefab is present in all four scenes. The first instance survives scene loading; duplicates are discarded. Its `Campaign.asset` defines stage order and links to the assets that provide stable stage IDs and scene names. The manager owns player stats and the JSON checkpoint. Each **StageDirector** controls only its own scene.
- **ShooterInput** owns the Gameplay action map references. The scene's **InputSystemUIInputModule** owns its UI references. The director reads input in Update and advances Rigidbody2D movement and simulation in FixedUpdate.
- **LevelDataSO** owns scene name, stage appearance and music, boss prefab and ordered **WaveDataSO** assets. **WeaponDataSO** separates firing patterns from game-state logic. The assets are meant to be edited in the Inspector.
- **ActorPool** owns reusable laser, egg, asteroid, pickup, and enemy prefab instances. **BossBrain** has arrival, volley, sweep and health-triggered rage states. Each boss prefab sets its own pace and attack scale.
- **ShooterHud** observes state changes via C# events, with the live boss bar refreshed after simulation steps. The pause menu cannot restart or manually save a wave.
- Saves record the *next playable round at its start*, not mid-wave positions. At death the save is immediately replaced with wave 1 of the current stage and three lives. To prevent farming, failed-stage gains roll back to the stage-entry snapshot. A successful stage transition preserves accumulated stats. Victory removes the save.

## Batch automation on a licensed host

Set `UNITY` to the Unity Editor executable. Review the Editor output if any command returns nonzero.

```bash
mkdir -p Logs/HW3
"$UNITY" -batchmode -nographics -projectPath "$PWD" \
  -executeMethod ChickenShooter.Editor.ProjectChecks.Validate -quit -logFile Logs/HW3/inspect.log
"$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults Logs/HW3/EditMode.xml -logFile Logs/HW3/EditMode.log
"$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults Logs/HW3/PlayMode.xml -logFile Logs/HW3/PlayMode.log
"$UNITY" -batchmode -nographics -projectPath "$PWD" -buildTarget Win64 \
  -executeMethod ChickenShooter.Editor.ProjectChecks.BuildWindows -quit -logFile Logs/HW3/Windows.log
```

Unity's [CLI syntax](https://docs.unity.com/en-us/engine/6000.6/manual/unity-editor/command-line-arguments/run-unity) and [activation requirements](https://docs.unity.com/en-us/engine/6000.6/manual/get-started/install-and-upgrade/licenses-and-activation/managing-your-unity-license) apply. For C# and art provenance, see [Credits](Docs/Credits.md).

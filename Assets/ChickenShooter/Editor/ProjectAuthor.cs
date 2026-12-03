using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ChickenShooter.Editor
{
    /// <summary>Explicit edit-time tool. It serializes normal Unity assets; no runtime scene generation.</summary>
    public static class ProjectAuthor
    {
        const string Root = "Assets/ChickenShooter";
        const string Out = Root + "/Authored";
        static readonly Color Ink = new(.035f, .075f, .13f, .97f);
        static readonly Color Cyan = new(.43f, .92f, .98f);
        static readonly Color Orange = new(1f, .62f, .37f);
        static readonly Color White = new(.89f, .95f, 1f);
        static readonly Color Muted = new(.53f, .68f, .79f);
        static Material spriteMaterial, laserMaterial, particleMaterial;
        static VolumeProfile vision;
        static Font font, titleFont;
        static GameObject managerPrefab, shipPrefab;
        static InputActionAsset controls;
        static Dictionary<string, InputActionReference> actionRefs;
        static LevelDataSO[] campaign;
        static readonly int[] StarterRoundCounts = { 5, 7, 10 };
        static WeaponDataSO[] weapons;
        static Actor laser, egg, asteroid, food, gift, roosterPrefab;
        static Actor[] chickens, bosses;
        static Actor[] allPrefabs;
        const string ControlLegend = "MOUSE / WASD / ARROWS  MOVE     LMB / SPACE  FIRE     RMB / X  BOMB     ESC  PAUSE";
        static readonly string[] stageNames = { "EARTH ORBIT", "JOVIAN BELT", "DEEP GALAXY" };

        [MenuItem("Chicken Shooter/01 - Author Project Assets and Scenes")]
        public static void Author()
        {
            if (Directory.Exists(Out))
                throw new InvalidOperationException("Authored content already exists. This tool never overwrites it.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var folder in new[] { "Scenes", "Prefabs", "Data", "Inputs", "Rendering" }) Directory.CreateDirectory(Out + "/" + folder);
            AssetDatabase.Refresh();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/PressStart2P.ttf");
            ConfigureProject();
            ConfigureRendering();
            ConfigureSprites();
            ConfigureAudio();
            CreateInputs();
            CreatePrefabs();
            CreateData();
            CreateManager();
            var scenes = new[] { CreateMenu(), CreateStage(0), CreateStage(1), CreateStage(2) };
            EditorBuildSettings.scenes = scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(scenes[0]);
            Debug.Log("Chicken Shooter authored four scenes. Review the hierarchy and run Chicken Shooter > 02 - Validate Authored Project.");
        }

        static void ConfigureProject()
        {
            PlayerSettings.companyName = "P-yawn";
            PlayerSettings.productName = "Chicken Shooter";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            ProjectInputBackend.Enforce();
        }

        static void ConfigureRendering()
        {
            // Forward URP renderer renders an orthographic 2D scene and supports the HDR bloom volume.
            const string rendererPath = Out + "/Rendering/ArcadeRenderer.asset";
            var pipeline = UniversalRenderPipelineAsset.Create();
            var pipelineObject = new SerializedObject(pipeline);
            var renderer = pipelineObject.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
            if (!renderer) throw new InvalidOperationException("URP could not create its default renderer.");
            AssetDatabase.CreateAsset(renderer, rendererPath);
            var rendererObject = new SerializedObject(renderer);
            var post = rendererObject.FindProperty("m_PostProcessData");
            if (post != null && !post.objectReferenceValue)
                post.objectReferenceValue = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            rendererObject.ApplyModifiedPropertiesWithoutUndo();
            pipeline.supportsHDR = true;
            AssetDatabase.CreateAsset(pipeline, Out + "/Rendering/ArcadeURP.asset");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;

            var shader = Shader.Find("ChickenShooter/Arcade Sprite");
            if (!shader) throw new InvalidOperationException("Arcade sprite shader failed to import.");
            spriteMaterial = new Material(shader);
            laserMaterial = new Material(shader);
            laserMaterial.SetFloat("_Brightness", 3.7f);
            AssetDatabase.CreateAsset(spriteMaterial, Out + "/Rendering/Sprites.asset");
            AssetDatabase.CreateAsset(laserMaterial, Out + "/Rendering/LaserGlow.asset");
            var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            particleMaterial = particleShader ? new Material(particleShader) : new Material(shader);
            particleMaterial.SetFloat("_Surface", 1);
            particleMaterial.SetFloat("_ZWrite", 0);
            particleMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            particleMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particleMaterial.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(particleMaterial, Out + "/Rendering/Particles.asset");
            vision = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(vision, Out + "/Rendering/Bloom.asset");
            var bloom = vision.Add<Bloom>();
            bloom.threshold.Override(.9f);
            bloom.intensity.Override(.62f);
            bloom.scatter.Override(.66f);
            AssetDatabase.AddObjectToAsset(bloom, vision);
            EditorUtility.SetDirty(vision);
        }

        static void ConfigureSprites(string onlyPrefix = null)
        {
            foreach (var file in Directory.GetFiles(Root + "/Artwork", "*.png"))
            {
                if (onlyPrefix != null && !Path.GetFileName(file).StartsWith(onlyPrefix, StringComparison.Ordinal)) continue;
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = Path.GetFileName(path).StartsWith("Stars", StringComparison.Ordinal) ? (512f / 12f) : 64;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        internal static void ImportRevisedStageArt()
        {
            foreach (var group in new[] { "Planet1","Planet2","Stars2_1","Chicken2","Chicken3","Boss1","Boss2","Boss3" })
                ConfigureSprites(group);
        }

        static void ConfigureAudio()
        {
            foreach (var name in new[] { "Track0", "Track1", "Track2", "Track3", "BossTrack" })
            {
                string path = Root + "/Audio/" + name + ".wav";
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (!importer) throw new InvalidOperationException("Missing soundtrack file: " + path);
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .8f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        static void CreateInputs()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var game = new InputActionMap("Gameplay");
            var move = game.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            game.AddAction("Fire", InputActionType.Button, "<Keyboard>/space");
            game.AddAction("Bomb", InputActionType.Button, "<Keyboard>/x");
            game.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            AddMouseActions(game);
            asset.AddActionMap(game);
            var ui = new InputActionMap("UI");
            ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            ui.AddAction("Scroll", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            var navigate = ui.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
            navigate.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            ui.AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
            ui.AddAction("Cancel", InputActionType.Button, "<Keyboard>/backspace");
            asset.AddActionMap(ui);
            string path = Out + "/Inputs/ShooterControls.inputactions";
            File.WriteAllText(path, asset.ToJson());
            Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            LoadActionReferences(path);
        }

        static void LoadActionReferences(string path)
        {
            controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            if (!controls) throw new InvalidOperationException("Input System did not import ShooterControls.");
            actionRefs = new();
            foreach (var map in controls.actionMaps)
            foreach (var action in map.actions)
            {
                var referencePath = Out + "/Inputs/" + map.name + "_" + action.name + ".asset";
                var reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(referencePath);
                if (!reference)
                {
                    reference = InputActionReference.Create(action);
                    AssetDatabase.CreateAsset(reference, referencePath);
                }
                else if (reference.action?.id != action.id)
                {
                    reference.Set(action);
                    EditorUtility.SetDirty(reference);
                }
                actionRefs[map.name + "/" + action.name] = reference;
            }
        }

        static void AddMouseActions(InputActionMap map)
        {
            if (map.FindAction("PointerPosition") == null)
                map.AddAction("PointerPosition", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            if (map.FindAction("PointerFire") == null)
                map.AddAction("PointerFire", InputActionType.Button, "<Mouse>/leftButton");
            if (map.FindAction("PointerBomb") == null)
                map.AddAction("PointerBomb", InputActionType.Button, "<Mouse>/rightButton");
        }

        static void WireMouse(ShooterInput input) => Set(input,
            ("pointerPosition", actionRefs["Gameplay/PointerPosition"]),
            ("pointerFire", actionRefs["Gameplay/PointerFire"]),
            ("pointerBomb", actionRefs["Gameplay/PointerBomb"]));

        [MenuItem("Chicken Shooter/04 - Apply Arcade and Loot Update")]
        public static void UpgradeAuthoredProject()
        {
            if (!Directory.Exists(Out + "/Scenes"))
                throw new InvalidOperationException("No authored scenes yet. Run 01 - Author Project Assets and Scenes instead.");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating the authored scenes.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ProjectInputBackend.Enforce();
            LoadOrUpgradeAuthoredInputs();
            ConfigureSprites();
            ConfigureAudio();
            titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/PressStart2P.ttf");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UpdateFlightPrefabs();
            roosterPrefab = EnsureRoosterPrefab();
            TuneChickenWaves();
            var laserObject = AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/Prefabs/Laser.prefab");
            var basicLaser = laserObject ? laserObject.GetComponent<Actor>() : null;
            if (!basicLaser) throw new InvalidOperationException("Missing authored Laser prefab.");
            weapons = AuthorWeaponTiers(basicLaser);
            foreach (string sceneName in new[] { "MainMenu", "Level1", "Level2", "Level3" })
            {
                string scenePath = Out + "/Scenes/" + sceneName + ".unity";
                var scene = SceneManager.GetSceneByPath(scenePath);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    if (sceneName == "MainMenu") ReplaceMenuCanvas(scene);
                    else ReplaceStageCanvas(scene);
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        foreach (var input in root.GetComponentsInChildren<ShooterInput>(true)) WireGameplay(input);
                        foreach (var events in root.GetComponentsInChildren<EventSystem>(true)) WireUiInput(events);
                        foreach (var feedback in root.GetComponentsInChildren<StageFeedback>(true))
                            Set(feedback, ("bossMusic",Clip("BossTrack")), ("roosterCall",Clip("RoosterCall")));
                        foreach (var actorPool in root.GetComponentsInChildren<ActorPool>(true)) RegisterRooster(actorPool);
                        foreach (var label in root.GetComponentsInChildren<Text>(true))
                        {
                            if (sceneName == "MainMenu" && label.name == "Controls") label.text = ControlLegend;

                            if (sceneName != "MainMenu" && titleFont &&
                                (label.fontStyle == FontStyle.Bold || (label.font && label.font.name.IndexOf("kenvector", StringComparison.OrdinalIgnoreCase) >= 0)))
                            { label.font = titleFont; label.fontStyle = FontStyle.Normal; }
                        }
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                        throw new IOException("Could not update " + scenePath);
                }
                finally { if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene, true); }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Arcade art, mouse input, chicken HP and loot update applied. Run 02 - Validate Authored Project.");
        }

        [MenuItem("Chicken Shooter/05 - Repair New Input System")]
        public static void RepairInputOnly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before repairing input.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ProjectInputBackend.Enforce();

            if (!Directory.Exists(Out + "/Scenes"))
            {
                Debug.Log("New Input System is selected. Run 01 - Author Project Assets and Scenes for a fresh project.");
                return;
            }

            LoadOrUpgradeAuthoredInputs();
            foreach (var name in new[] { "MainMenu", "Level1", "Level2", "Level3" })
            {
                string path = Out + "/Scenes/" + name + ".unity";
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var roots = scene.GetRootGameObjects();
                    var events = roots.SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).ToArray();
                    if (events.Length != 1)
                        throw new InvalidOperationException(name + " must have exactly one EventSystem.");
                    WireUiInput(events[0]);
                    foreach (var input in roots.SelectMany(root => root.GetComponentsInChildren<ShooterInput>(true)))
                        WireGameplay(input);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
                }
                finally { if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene,true); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("New Input System repair complete. Existing layout, levels, and tuning were kept. Restart Unity if the backend changed, then run 02.");
        }

        static void LoadOrUpgradeAuthoredInputs()
        {
            const string path = Out + "/Inputs/ShooterControls.inputactions";
            var edited = InputActionAsset.FromJson(File.ReadAllText(path));
            var map = edited.FindActionMap("Gameplay", true);
            int previousCount = map.actions.Count;
            AddMouseActions(map);
            if (map.actions.Count != previousCount)
            {
                File.WriteAllText(path, edited.ToJson());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            Object.DestroyImmediate(edited);
            LoadActionReferences(path);
        }

        static void WireGameplay(ShooterInput input)
        {
            Set(input, ("move",actionRefs["Gameplay/Move"]), ("fire",actionRefs["Gameplay/Fire"]),
                ("bomb",actionRefs["Gameplay/Bomb"]), ("pause",actionRefs["Gameplay/Pause"]));
            WireMouse(input);
        }

        [MenuItem("Chicken Shooter/06 - Add Flock Tactics")]
        public static void UpgradeFlockTactics()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before applying flock tactics.");
            if (!Directory.Exists(Out + "/Scenes"))
                throw new InvalidOperationException("Fresh project: run 01 - Author Project Assets and Scenes instead.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ConfigureSprites("Rooster");
            roosterPrefab = EnsureRoosterPrefab();
            TuneChickenWaves();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/PressStart2P.ttf");
            for (int stage = 1; stage <= 3; stage++)
            {
                var path = Out + "/Scenes/Level" + stage + ".unity";
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        foreach (var pool in root.GetComponentsInChildren<ActorPool>(true)) RegisterRooster(pool);
                        foreach (var hud in root.GetComponentsInChildren<ShooterHud>(true)) WireFlankWarnings(hud);
                        foreach (var feedback in root.GetComponentsInChildren<StageFeedback>(true))
                            Set(feedback,("roosterCall",Clip("RoosterCall")));
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not update " + path);
                }
                finally { if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene,true); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Flock tactics are wired into existing levels. Menus, input and loot timing were preserved.");
        }

        static Actor EnsureRoosterPrefab()
        {
            const string path = Out + "/Prefabs/Rooster.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing.GetComponent<Actor>();
            if (!spriteMaterial)
                spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Rendering/Sprites.asset");
            return MakeActor("Rooster",ActorRole.Chicken,Vector2.one*.95f,Vector2.one*.65f);
        }

        static void RegisterRooster(ActorPool pool)
        {
            var targets = new SerializedObject(pool);
            var prefabs = targets.FindProperty("registeredPrefabs");
            for (int i = 0; i < prefabs.arraySize; i++)
                if (prefabs.GetArrayElementAtIndex(i).objectReferenceValue == roosterPrefab) return;
            int index = prefabs.arraySize;
            prefabs.arraySize = index + 1;
            prefabs.GetArrayElementAtIndex(index).objectReferenceValue = roosterPrefab;
            targets.ApplyModifiedPropertiesWithoutUndo();
        }

        static void TuneChickenWaves()
        {
            for (int stage = 1; stage <= 3; stage++)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDataSO>(Out + "/Data/Level" + stage + ".asset");
                if (!level) throw new InvalidOperationException("Missing authored level " + stage);
                for (int i = 0; i < level.rounds.Length; i++)
                {
                    var wave = level.rounds[i];
                    if (!wave) continue;
                    ApplyTacticsPreset(wave,stage,i+1);
                    EditorUtility.SetDirty(wave);
                }
            }
        }

        static void ApplyTacticsPreset(WaveDataSO wave,int stage,int round)
        {
            if (wave.kind != RoundKind.Chickens || wave.TacticsPresetApplied) return;
            wave.health = Mathf.Max(wave.health,WaveTuning.ChickenHealth(stage,round));
            if (WaveTuning.DefaultRooster(stage,round))
            {
                wave.roosterPrefab = roosterPrefab;
                wave.roosterHealth = 3 + stage * 2;
                wave.roosterWindup = 2.1f - (stage - 1) * .21f;
                wave.roosterDiveSpeed = 4.6f + (stage - 1) * .7f;
            }
            wave.flankSides = WaveTuning.DefaultFlanks(stage,round);
            wave.flankCountPerSide = stage == 3 ? 3 : 2;
            wave.flankCenterDivers = stage == 1 ? 1 : 2;
            wave.flankSweepSpeed = 3.8f + stage * .5f;
            wave.flankDiveSpeed = 4.35f + stage * .4f;
            wave.flankTelegraph = 1.6f - stage * .14f;
            wave.MarkTacticsPresetApplied();
        }

        static void ReplaceMenuCanvas(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var view = roots.SelectMany(g => g.GetComponentsInChildren<MainMenuView>(true)).Single();
            var music = view.GetComponent<AudioSource>();
            if (!music) throw new InvalidOperationException("The MainMenu audio source is missing.");
            var old = roots.SingleOrDefault(g => g.name == "Main Menu Canvas");
            var focus = AuthorMenuCanvas(view, music, out var next);
            SceneManager.MoveGameObjectToScene(next.gameObject, scene);
            var events = roots.SelectMany(g => g.GetComponentsInChildren<EventSystem>(true)).SingleOrDefault();
            if (events) { events.firstSelectedGameObject = focus.gameObject; EditorUtility.SetDirty(events); }
            if (old) Object.DestroyImmediate(old);
        }

        static void ReplaceStageCanvas(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var director = roots.SelectMany(g => g.GetComponentsInChildren<StageDirector>(true)).Single();
            var old = roots.SelectMany(g => g.GetComponentsInChildren<ShooterHud>(true)).SingleOrDefault();
            var props = new SerializedObject(director);
            var level = (LevelDataSO)props.FindProperty("level").objectReferenceValue;
            var hud = StageUI(level);
            SceneManager.MoveGameObjectToScene(hud.gameObject, scene);
            Set(director,("hud",hud),("weapons",weapons));
            if (old) Object.DestroyImmediate(old.gameObject);
        }

        static void UpdateFlightPrefabs()
        {
            foreach (string kind in new[] { "Chicken", "Boss" })
            for (int i = 1; i <= 3; i++)
            {
                string name = kind + i;
                string path = Out + "/Prefabs/" + name + ".prefab";
                var content = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    WireFlight(content.GetComponent<Actor>(), name);
                    PrefabUtility.SaveAsPrefabAsset(content, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(content); }
            }
        }

        static void WireFlight(Actor actor, string assetName)
        {
            var frames = Enumerable.Range(1,4).Select(i => Sprite(assetName + "_" + i)).ToArray();
            Set(actor, ("flightFrames", frames), ("flightFrameSeconds", assetName.StartsWith("Boss", StringComparison.Ordinal) ? .14f : .09f));
        }

        static void CreatePrefabs()
        {
            laser = MakeActor("Laser", ActorRole.Laser, new Vector2(.36f,.45f), new Vector2(.10f,.38f), laserMaterial);
            egg = MakeActor("Egg", ActorRole.Egg, new Vector2(.33f,.39f), new Vector2(.24f,.31f));
            food = MakeActor("Food", ActorRole.Food, Vector2.one * .48f, Vector2.one * .33f);
            gift = MakeActor("Gift", ActorRole.Gift, Vector2.one * .51f, Vector2.one * .35f);
            asteroid = MakeActor("Asteroid", ActorRole.Asteroid, Vector2.one * 1.02f, Vector2.one * .73f);
            chickens = Enumerable.Range(1,3).Select(i => MakeActor("Chicken" + i, ActorRole.Chicken, Vector2.one * .81f, Vector2.one * .62f)).ToArray();
            bosses = Enumerable.Range(1,3).Select(i => MakeActor("Boss" + i, ActorRole.Boss, Vector2.one * (1.75f + i * .27f),
                Vector2.one * (1.37f + i * .24f), null, i)).ToArray();
            roosterPrefab = EnsureRoosterPrefab();
            allPrefabs = new[] { laser, egg, food, gift, asteroid, roosterPrefab }.Concat(chickens).Concat(bosses).ToArray();

            var root = new GameObject("PlayerShip");
            var renderer = Draw(root, "Ship", 10);
            var body = Body(root, new Vector2(.57f,.62f));
            var ship = root.AddComponent<PlayerShip>();
            Set(ship, ("body",body), ("view",renderer));
            Particle(root.transform, "Thruster particles", new Color(.43f,.92f,1f), 14, true, new Vector3(0,-.29f,0));
            shipPrefab = SavePrefab(root, "PlayerShip");
        }

        static Actor MakeActor(string name, ActorRole role, Vector2 displaySize, Vector2 hitSize, Material material = null, int phaseScale = 1)
        {
            var root = new GameObject(name);
            var view = Draw(root, name, role == ActorRole.Laser ? 13 : role == ActorRole.Egg ? 12 : 9, material);
            view.drawMode = SpriteDrawMode.Sliced;
            view.size = displaySize;
            var body = Body(root, hitSize);
            var actor = root.AddComponent<Actor>();
            Set(actor, ("role",(int)role), ("body",body), ("spriteRenderer",view));
            if (role == ActorRole.Chicken || role == ActorRole.Boss) WireFlight(actor, name);
            if (name == "Rooster")
            {
                var markerObject = new GameObject("Crow Windup Marker");
                markerObject.transform.SetParent(root.transform,false);
                markerObject.transform.localPosition = new Vector3(0,.65f,0);
                markerObject.transform.localScale = new Vector3(.42f,.42f,1f);
                var marker = Draw(markerObject,"Dot",19);
                marker.color = new Color(1f,.67f,.28f);
                marker.enabled = false;
                Set(actor, ("callMarker",marker));
            }
            if (role == ActorRole.Boss)
            {
                var brain = root.AddComponent<BossBrain>();
                Set(brain, ("patternScale", phaseScale), ("volleyInterval",1.08f - phaseScale * .1f),
                    ("sweepInterval",.84f - phaseScale * .08f), ("rageInterval",.56f - phaseScale * .06f));
            }
            return SavePrefab(root, name).GetComponent<Actor>();
        }

        static Rigidbody2D Body(GameObject root, Vector2 size)
        {
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            body.gravityScale = 0;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;
            return body;
        }

        static WeaponDataSO[] AuthorWeaponTiers(Actor projectile)
        {
            var names = new[] { "Single", "Parallel", "Spread", "Crossfire", "Wide Fan", "Overdrive" };
            var offsets = new[] { .20f,.22f,.17f,.15f,.12f,.10f };
            var delays = new[] { .19f,.205f,.22f,.205f,.195f,.175f };
            var angles = new[]
            {
                new[] { 0f }, new[] { 0f, 0f }, new[] { 13f, 0f, -13f },
                new[] { 12f, 0f, 0f, -12f }, new[] { 23f, 10f, 0f, -10f, -23f },
                new[] { 24f, 14f, 4f, 0f, -4f, -14f, -24f }
            };
            var result = new WeaponDataSO[PlayerStats.MaxPower];
            for (int i = 0; i < result.Length; i++)
            {
                string path = Out + "/Data/Weapon_" + names[i] + ".asset";
                var saved = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
                if (saved) { result[i] = saved; continue; }
                var w = ScriptableObject.CreateInstance<WeaponDataSO>();
                w.displayName = names[i];
                w.shotPrefab = projectile; w.icon = Sprite("Laser");
                w.speed = 14f + Mathf.Max(0, i - 2) * 1.1f;
                w.interval = delays[i];
                w.angles = angles[i];
                var middle = (w.angles.Length - 1) * .5f;
                w.offsets = Enumerable.Range(0, w.angles.Length)
                    .Select(n => new Vector2((n - middle) * offsets[i], .35f)).ToArray();
                AssetDatabase.CreateAsset(w, path);
                result[i] = w;
            }
            return result;
        }

        static void CreateData()
        {
            weapons = AuthorWeaponTiers(laser);
            campaign = new LevelDataSO[3];
            for (int s = 0; s < 3; s++)
            {
                int stage = s + 1, count = StarterRoundCounts[s];
                var level = ScriptableObject.CreateInstance<LevelDataSO>();
                level.stageNumber = stage; level.sceneName = "Level" + stage; level.theme = stageNames[s];
                level.skyColor = new[] { new Color(.025f,.050f,.101f), new Color(.086f,.038f,.074f), new Color(.055f,.023f,.106f) }[s];
                level.music = Clip("Track" + stage);
                level.bossPrefab = bosses[s];
                level.bossHealth = new[] { 105, 195, 300 }[s];
                level.rounds = new WaveDataSO[count];
                for (int i = 0; i < count; i++)
                {
                    var wave = ScriptableObject.CreateInstance<WaveDataSO>();
                    bool rock = i == 2 || (stage >= 2 && i == 5);
                    wave.kind = rock ? RoundKind.Asteroids : RoundKind.Chickens;
                    wave.actorPrefab = rock ? asteroid : chickens[s];
                    wave.count = rock ? 8 + stage * 3 + i : 9 + stage * 2 + i % 4;
                    wave.moveSpeed = rock ? 1.5f + stage * .44f : 2.75f + stage * .4f + i * .045f;
                    wave.fireInterval = Mathf.Max(.76f, 2.85f - s * .49f - i * .072f);
                    wave.health = rock ? 2 + stage : WaveTuning.ChickenHealth(stage, i + 1);
                    wave.formation = (Formation)s;
                    float side = i % 2 == 0 ? 1 : -1;
                    wave.waypoints = new[] { new Vector2(side * (s+1) * .6f, 6.1f),
                        new Vector2(-side * (1.7f + s * .65f), 1.3f + i % 3 * .4f) };
                    wave.diverFraction = .12f + s * .11f;
                    ApplyTacticsPreset(wave, stage, i + 1);
                    AssetDatabase.CreateAsset(wave, Out + $"/Data/L{stage}_Wave{i+1:00}.asset");
                    level.rounds[i] = wave;
                }
                AssetDatabase.CreateAsset(level, Out + $"/Data/Level{stage}.asset");
                campaign[s] = level;
            }
        }

        static void CreateManager()
        {
            var root = new GameObject("GameManager");
            var manager = root.AddComponent<GameManager>();
            Set(manager, ("campaignDefinition", CampaignProject.Ensure(campaign)));
            managerPrefab = SavePrefab(root, "GameManager");
        }

        static string CreateMenu()
        {
            ResetScene();
            PrefabUtility.InstantiatePrefab(managerPrefab);
            WorldCamera(new Color(.018f,.026f,.066f));
            Backdrop(0);
            var viewRoot = new GameObject("Menu Systems");
            var music = viewRoot.AddComponent<AudioSource>();
            music.clip = Clip("Track0"); music.loop = true; music.playOnAwake = true; music.volume = .45f;
            var view = viewRoot.AddComponent<MainMenuView>();
            var start = AuthorMenuCanvas(view, music, out _);
            UiEvents(start.gameObject);
            return SaveScene("MainMenu");
        }

        static Button AuthorMenuCanvas(MainMenuView view, AudioSource audio, out RectTransform canvas)
        {
            var coral = new Color(1f,.58f,.44f);
            var amber = new Color(1f,.72f,.34f);
            canvas = Canvas("Main Menu Canvas");
            Image(canvas,"Stage Wash",0,0,1,1,new Color(.014f,.021f,.052f,.41f));
            var illustration = Image(canvas,"Ship and Chicken Wing",.46f,.17f,.985f,.91f,Color.white);
            illustration.sprite = Sprite("MenuHero");
            illustration.preserveAspect = true;

            var mast = Label(canvas,"Arcade Tag","A R C A D E",.075f,.82f,.43f,.875f,18,coral);
            mast.alignment = TextAnchor.MiddleLeft;
            Image(canvas,"Title Rule",.075f,.802f,.145f,.806f,coral);
            var title = Label(canvas,"Title","CHICKEN\nSHOOTER",.074f,.57f,.47f,.787f,52,new Color(.995f,.95f,.84f),true);
            title.alignment = TextAnchor.MiddleLeft;
            var subtitle = Label(canvas,"Subtitle","Clear the flock. Collect the drops.",.076f,.50f,.47f,.57f,24,Muted);
            subtitle.alignment = TextAnchor.MiddleLeft;

            var actions = Rect(canvas,"Main Actions",.075f,.155f,.378f,.48f);
            var start = ArcadeButton(actions,"New Game","NEW GAME",.74f,.98f, view.NewGame, coral, true);
            var cont = ArcadeButton(actions,"Continue","CONTINUE",.49f,.70f,view.Continue,coral);
            var options = ArcadeButton(actions,"Options","OPTIONS",.24f,.45f,view.OpenOptions,coral);
            ArcadeButton(actions,"Quit","QUIT",0,.20f,view.Quit,Muted);

            var audioOptions = Panel(canvas,"Audio Options",new Vector2(.069f,.177f),new Vector2(.43f,.504f));
            var audioTitle = Label(audioOptions,"Options Heading","AUDIO OPTIONS",.08f,.71f,.92f,.94f,23,White,true);
            audioTitle.alignment = TextAnchor.MiddleLeft;
            var musicSlider = Slider(audioOptions,"MUSIC",.55f,view.Music,.1f);
            var sfxSlider = Slider(audioOptions,"EFFECTS",.36f,view.Effects,.1f);
            var back = ArcadeButton(audioOptions,"Back","BACK",.07f,.26f,view.CloseOptions,coral);
            audioOptions.gameObject.SetActive(false);

            Image(canvas,"Footer Rule",.075f,.11f,.925f,.114f,new Color(.29f,.37f,.51f,.65f));
            var controls = Label(canvas,"Controls",ControlLegend,.075f,.042f,.925f,.104f,17,Muted);
            controls.alignment = TextAnchor.MiddleLeft;
            var status = Label(canvas,"Save Notice","",.075f,.007f,.95f,.046f,15,amber);
            status.alignment = TextAnchor.MiddleLeft;
            Set(view,("continueButton",cont),("music",musicSlider),("effects",sfxSlider),("audioSource",audio),
                ("status",status),("mainActions",actions.gameObject),("optionsActions",audioOptions.gameObject),
                ("optionsButton",options),("optionsBack",back));
            return start;
        }

        static Button ArcadeButton(Transform root,string name,string label,float bottom,float top,
            UnityAction method,Color accent,bool primary=false)
        {
            var button = Button(root,name,label,0,bottom,1,top,method,primary);
            var bg = (Image)button.targetGraphic;
            bg.color = primary ? new Color(.26f,.105f,.13f,.92f) : new Color(.06f,.04f,.09f,.72f);
            Image(button.transform,"Focus Rail",0,.08f,.014f,.92f,accent);
            var type = button.GetComponentInChildren<Text>();
            type.alignment = TextAnchor.MiddleLeft;
            type.rectTransform.anchorMin = new Vector2(.086f,.06f);
            type.rectTransform.anchorMax = new Vector2(.94f,.94f);
            type.fontSize = 19;
            type.resizeTextMaxSize = 19;
            if (primary) type.color = accent;
            return button;
        }

        static string CreateStage(int index)
        {
            ResetScene();
            var level = campaign[index];
            PrefabUtility.InstantiatePrefab(managerPrefab);
            Camera camera = WorldCamera(level.skyColor);
            Backdrop(index + 1);
            var ship = ((GameObject)PrefabUtility.InstantiatePrefab(shipPrefab)).GetComponent<PlayerShip>();
            ship.transform.position = new Vector3(0,-3.5f,0);
            var systems = new GameObject("Stage Systems");
            var director = systems.AddComponent<StageDirector>();
            var input = systems.AddComponent<ShooterInput>();
            WireGameplay(input);

            var pooled = new GameObject("Pooled Actors").transform;
            var pool = systems.AddComponent<ActorPool>();
            Set(pool, ("poolRoot",pooled), ("registeredPrefabs",allPrefabs));
            var feedback = Feedback(camera.transform);
            var hud = StageUI(level);
            Set(director, ("level",level), ("pool",pool), ("ship",ship), ("input",input), ("worldCamera",camera),
                ("weapons",weapons), ("eggPrefab",egg), ("foodPrefab",food), ("giftPrefab",gift), ("hud",hud), ("feedback",feedback));
            UiEvents(null);
            return SaveScene(level.sceneName);
        }

        static ShooterHud StageUI(LevelDataSO level)
        {
            if (!level) throw new InvalidOperationException("The stage HUD requires its Level Data.");
            var canvas = Canvas("Stage Canvas");
            var hud = canvas.gameObject.AddComponent<ShooterHud>();
            var edge = new Color(.029f,.026f,.059f,.86f);
            var shade = new Color(.18f,.145f,.23f);
            var coral = new Color(1f,.64f,.45f);

            var header = Image(canvas, "Top HUD", .018f,.937f,.982f,.99f,edge).rectTransform;
            var round = Label(header,"Stage / Round","STAGE 1  /  WAVE 01", .018f,.07f,.35f,.93f,15,White,true);
            round.alignment = TextAnchor.MiddleLeft;
            var score = Label(header,"Score","0000000",.32f,.07f,.68f,.93f,22,White,true);
            var theme = Label(header,"Sector",level.theme,.675f,.06f,.925f,.94f,15,Muted);
            theme.alignment = TextAnchor.MiddleRight;
            ArcadeButton(Rect(header,"Pause Slot",.944f,.04f,.993f,.96f),"Pause","II",0,1,hud.Pause,coral);
            Image(header,"Divider",0,0,1,.035f,shade);

            var bottom = Image(canvas,"Bottom HUD",.018f,.01f,.982f,.065f,edge).rectTransform;
            Image(bottom,"Divider",0,.965f,1,1,shade);
            var hearts = new Image[3];
            for (int i = 0;i < hearts.Length;i++)
            {
                hearts[i] = Image(bottom,"Life " + (i+1),.018f+.035f*i,.17f,.049f+.035f*i,.83f,coral);
                hearts[i].sprite = Sprite("Heart"); hearts[i].preserveAspect = true;
            }
            var stock = Label(bottom,"Bombs","BOMBS 02",.132f,.14f,.285f,.86f,20,White);
            stock.alignment = TextAnchor.MiddleLeft;
            var power = Label(bottom,"Weapon Level","POWER 1/6",.30f,.14f,.448f,.86f,19,coral);
            power.alignment = TextAnchor.MiddleLeft;
            var pips = new Image[PlayerStats.MaxPower];
            for (int i = 0;i < pips.Length;i++)
                pips[i] = Image(bottom,"Power " + (i+1),.449f+.026f*i,.29f,.468f+.026f*i,.71f,i==0 ? coral : shade);
            var foodLabel = Label(bottom,"Food Label","RATIONS",.69f,.13f,.785f,.87f,19,Muted);
            foodLabel.alignment = TextAnchor.MiddleLeft;
            Image(bottom,"Food Track",.79f,.36f,.98f,.64f,shade);
            var foodFill = Fill(bottom,"Food Fill",.79f,.36f,.98f,.64f,coral);

            var bossPanel = Image(canvas,"Boss and Loot Countdown",.31f,.884f,.69f,.928f,edge).rectTransform;
            var bossLabel = Label(bossPanel,"Phase","",.025f,.29f,.975f,.96f,16,White);
            Image(bossPanel,"Timer Track",.02f,.08f,.98f,.24f,shade);
            var bossHealth = Fill(bossPanel,"Timer Fill",.02f,.08f,.98f,.24f,new Color(1f,.32f,.48f));
            var bannerPanel = Image(canvas,"Wave Notice",.34f,.79f,.66f,.85f,edge).rectTransform;
            var banner = Label(bannerPanel,"Banner","",.03f,.08f,.97f,.94f,20,coral,true);

            var pause = Overlay(canvas,"Pause Menu","PAUSED","");
            ArcadeButton(Rect(pause,"Pause Actions",.20f,.15f,.80f,.55f),"Resume","RESUME",.54f,.98f,hud.Resume,coral,true);
            ArcadeButton(Rect(pause,"Exit Actions",.20f,.15f,.80f,.55f),"Main Menu","MAIN MENU",.06f,.48f,hud.MainMenu,Muted);
            var loss = Overlay(canvas,"Game Over","GAME OVER","");
            ArcadeButton(Rect(loss,"Retry Actions",.20f,.15f,.80f,.55f),"Retry","RETRY",.54f,.98f,hud.Retry,coral,true);
            ArcadeButton(Rect(loss,"Exit Actions",.20f,.15f,.80f,.55f),"Main Menu","MAIN MENU",.06f,.48f,hud.MainMenu,Muted);
            var win = Overlay(canvas,"Victory","ALL CLEAR","");
            ArcadeButton(Rect(win,"Victory Actions",.20f,.19f,.80f,.49f),"Main Menu","MAIN MENU",.10f,.85f,hud.MainMenu,coral,true);

            var notification = Label(canvas,"Checkpoint Warning","",.07f,.075f,.93f,.126f,15,Orange);
            Set(hud,("levelRound",round),("score",score),("hearts",hearts),("stock",stock),("food",foodFill),
                ("powerText",power),("powerPips",pips),("bossPanel",bossPanel.gameObject),("bossLabel",bossLabel),("bossHealth",bossHealth),
                ("pausePanel",pause.gameObject),("lossPanel",loss.gameObject),("victoryPanel",win.gameObject),
                ("bannerPanel",bannerPanel.gameObject),("banner",banner),("notification",notification));
            foreach (var panel in new[] {bossPanel,pause,loss,win,bannerPanel}) panel.gameObject.SetActive(false);
            WireFlankWarnings(hud);
            return hud;
        }

        static void WireFlankWarnings(ShooterHud hud)
        {
            var parent = hud.transform;
            var left = parent.Find("Left Flank Warning");
            var right = parent.Find("Right Flank Warning");
            if (!left) left = FlankBadge(parent,"Left Flank Warning","FLANK >",.024f,.19f);
            if (!right) right = FlankBadge(parent,"Right Flank Warning","< FLANK",.81f,.976f);
            Set(hud,("flankLeft",left.gameObject),("flankRight",right.gameObject));
        }

        static Transform FlankBadge(Transform parent,string name,string message,float xMin,float xMax)
        {
            var badge = Image(parent,name,xMin,.595f,xMax,.65f,new Color(.14f,.047f,.065f,.94f));
            Label(badge.transform,"Direction",message,.02f,.06f,.98f,.94f,15,new Color(1f,.65f,.35f),true);
            badge.gameObject.SetActive(false);
            return badge.transform;
        }

        static StageFeedback Feedback(Transform camera)
        {
            var go = new GameObject("Audio, Effects & Screen Shake");
            var music = go.AddComponent<AudioSource>();
            music.loop = true; music.playOnAwake = false;
            var effects = go.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            var result = go.AddComponent<StageFeedback>();
            var feathers = new ParticleSystem[6]; var eggs = new ParticleSystem[4];
            for (int i = 0; i < feathers.Length; i++)
                feathers[i] = Particle(go.transform, "Feather burst " + (i+1), new Color(1,.89f,.68f), 17);
            for (int i = 0; i < eggs.Length; i++)
                eggs[i] = Particle(go.transform, "Egg shell burst " + (i+1), new Color(1,.69f,.49f), 11);
            var shock = Particle(go.transform, "Shockwave ring", new Color(.32f,.89f,1f), 48);
            var shockMain = shock.main;
            shockMain.startSpeed = 6.2f;
            shockMain.startLifetime = .55f;
            var size = shock.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            Set(result, ("music",music),("bossMusic",Clip("BossTrack")),("roosterCall",Clip("RoosterCall")),("effects",effects),("shot",Clip("Shot")),("pickup",Clip("Pickup")),
                ("cluck",Clip("Cluck")),("impact",Clip("Impact")),("bomb",Clip("Bomb")),("feathers",feathers),
                ("eggs",eggs),("shockwave",shock),("cameraTransform",camera));
            return result;
        }

        static ParticleSystem Particle(Transform parent, string name, Color color, int count, bool trail = false, Vector3 offset = default)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = offset;
            var p = g.AddComponent<ParticleSystem>();
            var main = p.main;
            main.loop = trail; main.playOnAwake = trail; main.duration = .65f;
            main.startLifetime = trail ? .33f : .48f;
            main.startSpeed = trail ? 1.3f : 2.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(.027f,.095f);
            main.startColor = color;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = p.shape;
            shape.shapeType = trail ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Circle;
            shape.radius = .13f;
            shape.rotation = trail ? new Vector3(90,0,0) : Vector3.zero;
            var e = p.emission;
            e.rateOverTime = trail ? count : 0;
            if (!trail) e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var psr = p.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = particleMaterial;
            psr.sortingOrder = 15;
            return p;
        }

        static Camera WorldCamera(Color clear)
        {
            var g = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            g.tag = "MainCamera";
            g.transform.position = new Vector3(0,0,-10);
            var camera = g.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = clear;
            camera.allowHDR = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volume = new GameObject("Bloom Volume").AddComponent<Volume>();
            volume.isGlobal = true; volume.sharedProfile = vision;
            return camera;
        }

        static void Backdrop(int stage)
        {
            var sky = new GameObject("Parallax Starfield");
            for (int i = 0; i < 2; i++)
            {
                var layer = new GameObject(i == 0 ? "Distant Stars" : "Near Stars");
                layer.transform.SetParent(sky.transform,false);
                var tile1 = new GameObject("Tile A");
                var tile2 = new GameObject("Tile B");
                tile1.transform.SetParent(layer.transform,false); tile2.transform.SetParent(layer.transform,false);
                tile2.transform.localPosition = Vector3.up * 12;
                // Wide enough for ultrawide using extra horizontal scale only.
                tile1.transform.localScale = tile2.transform.localScale = new Vector3(1.45f,1,1);
                Draw(tile1,$"Stars{stage}_{i}",-18+i);
                Draw(tile2,$"Stars{stage}_{i}",-18+i);
                var scroll = layer.AddComponent<ParallaxStarfield>();
                Set(scroll,("first",tile1.transform),("second",tile2.transform),("unitsPerSecond",i == 0 ? .11f : .39f));
            }
            var planet = new GameObject("Sector Backdrop");
            planet.transform.SetParent(sky.transform,false);
            planet.transform.position = new Vector3(stage == 2 ? -4.6f : 4.6f, 2.35f, 0);
            planet.transform.localScale = Vector3.one * 2.55f;
            var renderer = Draw(planet,"Planet" + stage,-12);
            renderer.color = new Color(1,1,1,.75f);
        }

        static RectTransform Canvas(string name)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            obj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,800);
            scaler.matchWidthOrHeight = .5f;
            return obj.GetComponent<RectTransform>();
        }

        static void UiEvents(GameObject first)
        {
            var root = new GameObject("EventSystem", typeof(EventSystem));
            var events = root.GetComponent<EventSystem>();
            events.firstSelectedGameObject = first;
            WireUiInput(events);
        }

        static void WireUiInput(EventSystem events)
        {
            var root = events.gameObject;
            foreach (var legacy in root.GetComponents<StandaloneInputModule>())
                Object.DestroyImmediate(legacy);
            var module = root.GetComponent<InputSystemUIInputModule>() ?? root.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = controls;
            module.point = actionRefs["UI/Point"];
            module.leftClick = actionRefs["UI/Click"];
            module.scrollWheel = actionRefs["UI/Scroll"];
            module.move = actionRefs["UI/Navigate"];
            module.submit = actionRefs["UI/Submit"];
            module.cancel = actionRefs["UI/Cancel"];
            EditorUtility.SetDirty(module);
        }

        static RectTransform Rect(Transform parent, string name, float l, float b, float r, float t)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent,false); rt.anchorMin = new Vector2(l,b); rt.anchorMax = new Vector2(r,t);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
        static Image Image(Transform parent,string name,float l,float b,float r,float t, Color color)
        {
            var im = Rect(parent,name,l,b,r,t).gameObject.AddComponent<Image>();
            im.color = color;
            im.raycastTarget = false;
            return im;
        }
        static Image Fill(Transform parent,string name,float l,float b,float r,float t, Color color)
        {
            var im = Image(parent,name,l,b,r,t,color);
            im.sprite = Sprite("Bar");
            im.type = UnityEngine.UI.Image.Type.Filled;
            im.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            return im;
        }
        static RectTransform Panel(Transform parent,string name,Vector2 min,Vector2 max)
        {
            var panel = Image(parent,name,min.x,min.y,max.x,max.y,Ink);
            Image(panel.transform,"Top Accent",0,.978f,1,1,new Color(Cyan.r,Cyan.g,Cyan.b,.65f));
            return panel.rectTransform;
        }
        static RectTransform Overlay(Transform parent,string name,string heading,string detail)
        {
            var p = Panel(parent,name,new Vector2(.22f,.23f),new Vector2(.78f,.77f));
            p.GetComponent<Image>().raycastTarget = true;
            Label(p,"Header", heading,.03f,.59f,.97f,.90f,44,Cyan,true);
            Label(p,"Notice", detail,.04f,.44f,.96f,.61f,19,Muted);
            return p;
        }
        static Text Label(Transform parent,string name,string value,float l,float b,float r,float t,int size,Color color,bool bold=false)
        {
            var txt = Rect(parent,name,l,b,r,t).gameObject.AddComponent<Text>();
            txt.font = bold && titleFont ? titleFont : font; txt.text = value; txt.fontSize = size; txt.alignment = TextAnchor.MiddleCenter;
            txt.fontStyle = bold && !titleFont ? FontStyle.Bold : FontStyle.Normal;
            txt.color = color; txt.raycastTarget = false;
            txt.resizeTextForBestFit = true; txt.resizeTextMinSize = 9; txt.resizeTextMaxSize = size;
            return txt;
        }
        static Button Button(Transform parent,string name,string label,float l,float b,float r,float t,UnityAction method,bool primary=false)
        {
            var im = Image(parent,name,l,b,r,t, primary ? new Color(.13f,.32f,.42f) : new Color(.09f,.17f,.25f));
            im.raycastTarget = true;
            var button = im.gameObject.AddComponent<Button>();
            button.targetGraphic = im;
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(.68f,1,1);
            colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.48f,.79f,.89f);
            colors.disabledColor = new Color(.3f,.35f,.4f,.66f);
            button.colors = colors;
            Label(im.transform,"Text",label,.03f,.04f,.97f,.96f,24,White,true);
            UnityEventTools.AddPersistentListener(button.onClick,method);
            return button;
        }

        static Slider Slider(Transform parent,string label,float y,UnityAction<float> method,float height=.052f)
        {
            Label(parent,label,label,.10f,y,.38f,y+height,14,Muted,true);
            var rt = Rect(parent,label + " Slider",.42f,y,.84f,y+height);
            var slider = rt.gameObject.AddComponent<Slider>();
            Image(rt,"Track",0,.37f,1,.63f,new Color(.18f,.25f,.32f));
            var fill = Rect(rt,"Fill Area",.015f,.39f,.985f,.61f);
            var fillImage = Image(fill,"Level",0,0,1,1,Cyan);
            var handleArea = Rect(rt,"Handle Area",.025f,.12f,.975f,.88f);
            var handle = Image(handleArea,"Grip",0,0,0,1,White);
            handle.rectTransform.sizeDelta = new Vector2(16,0);
            handle.raycastTarget = true;
            slider.fillRect = fillImage.rectTransform; slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = .5f;
            UnityEventTools.AddPersistentListener(slider.onValueChanged,method);
            return slider;
        }

        static SpriteRenderer Draw(GameObject g,string name,int order,Material mat=null)
        {
            var view = g.AddComponent<SpriteRenderer>();
            view.sprite = Sprite(name); view.sortingOrder = order;
            view.sharedMaterial = mat ? mat : spriteMaterial;
            return view;
        }

        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Artwork/" + name + ".png")
            ?? throw new InvalidOperationException("Missing sprite " + name);

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + name + ".wav")
            ?? throw new InvalidOperationException("Missing audio " + name);

        static void Set(Object target,params (string,object)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (key,value) in fields)
            {
                var p = so.FindProperty(key) ?? throw new InvalidOperationException("Unknown property: " + key);
                switch(value)
                {
                    case Object[] objects:
                        p.arraySize = objects.Length;
                        for(int i=0;i<objects.Length;i++) p.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
                        break;
                    case Object o: p.objectReferenceValue = o; break;
                    case float f: p.floatValue = f; break;
                    case int n: p.intValue = n; break;
                    default: throw new InvalidOperationException("Unsupported value for " + key);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ResetScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        static GameObject SavePrefab(GameObject source,string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(source,Out + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(source);
            return prefab;
        }
        static string SaveScene(string name)
        {
            var path = Out + "/Scenes/" + name + ".unity";
            if(!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),path))
                throw new IOException("Could not save " + path);
            return path;
        }
    }
}

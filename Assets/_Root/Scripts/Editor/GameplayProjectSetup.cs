using System;
using System.Collections.Generic;
using System.IO;
using MergeBlast;
using LeTai.Asset.TranslucentImage;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MergeBlast.Editor
{
    public static class GameplayProjectSetup
    {
        public const string Root = "Assets/_Root";
        public const string SettingsPath = Root + "/Settings";
        public const string ScenePath = Root + "/Scenes/Gameplay.unity";
        private const string Prefabs = Root + "/Prefabs/Gameplay";
        private const string Art = Root + "/Art/Placeholders";

        [MenuItem("Tools/Merge Blast/Create Gameplay Scene", false, 10)]
        public static void CreateGameplayScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(SettingsPath + "/BallTiers");
            EnsureFolder(Prefabs);
            EnsureFolder(Art);
            EnsureFolder(Root + "/Scenes");

            var circle = CreateSprite("Ball", Shape.Circle);
            var generatorSprite = CreateSprite("Generator", Shape.Generator);
            var cannonSprite = CreateSprite("Cannon", Shape.Cannon);
            var projectileSprite = CreateSprite("Projectile", Shape.Projectile);
            var square = CreateSprite("Square", Shape.Square);

            string[] colors = { "54CF94", "52A7FF", "BB83FF", "FFAC53", "FF657D", "FFE27C", "56D7D4", "A8DF61", "8B91FF", "CF66E8", "FFEAC2" };
            var tiers = new List<BallTierSettings>();
            for (int i = 0; i < 11; i++)
            {
                int nominal = 1 << (i + 1);
                int index = i;
                tiers.Add(EnsureAsset<BallTierSettings>(SettingsPath + "/BallTiers/Ball_" + nominal + ".asset", tier =>
                {
                    tier.Nominal = nominal;
                    tier.Sprite = circle;
                    ColorUtility.TryParseHtmlString("#" + colors[index], out var tint);
                    tier.Tint = tint;
                    tier.CollisionRadius = Mathf.Min(1.08f, 0.2925f + 0.07875f * (index + 1));
                    tier.MergeRadius = tier.CollisionRadius;
                    tier.VisualDiameter = tier.CollisionRadius * 2f;
                    tier.KillReward = Mathf.CeilToInt(nominal / 4f);
                }));
            }
            var recipes = EnsureAsset<MergeRecipeSettings>(SettingsPath + "/MergeRecipes.asset", value =>
            {
                for (int i = 0; i < tiers.Count - 1; i++) value.Recipes.Add(new MergeRecipeSettings.Recipe { Ingredient = tiers[i], Result = tiers[i + 1] });
            });
            var cannon = EnsureAsset<CannonSettings>(SettingsPath + "/CannonSettings.asset", value => { value.Sprite = cannonSprite; });
            var projectile = EnsureAsset<ProjectileSettings>(SettingsPath + "/ProjectileSettings.asset", value => { value.Sprite = projectileSprite; });
            var feedbackSettings = EnsureAsset<FeedbackSettings>(SettingsPath + "/FeedbackSettings.asset", value => { });
            var levels = EnsureAsset<LevelsSettings>(SettingsPath + "/LevelsSettings.asset", value =>
            {
                var backgrounds = LoadStageSprites("Stage_Backgrounds_Independent.png");
                var grounds = LoadStageSprites("Stage_Grounds_Independent.png");
                for (int i = 0; i < backgrounds.Count; i++)
                    value.Levels.Add(new LevelsSettings.Level { Name = "Level_" + (i + 1).ToString("00"), Background = backgrounds[i], Ground = i < grounds.Count ? grounds[i] : null });
            });
            var battle = EnsureAsset<BattleSettings>(SettingsPath + "/BattleSettings.asset", value =>
            {
                value.Levels = levels;
                value.BallTiers = tiers;
                value.MergeRecipes = recipes;
                value.SpawnTier = tiers[2];
                value.GeneratorSprite = generatorSprite;
                value.Waves = new List<BattleSettings.GeneratorWave>
                {
                    new BattleSettings.GeneratorWave { Time = 0f, Health = 100, PositionFromTop = new Vector2(-3.0375f, 2.025f), Velocity = new Vector2(2f, -7.2f) },
                    new BattleSettings.GeneratorWave { Time = 12f, Health = 120, PositionFromTop = new Vector2(3.0375f, 2.025f), Velocity = new Vector2(-2f, -7.2f) },
                    new BattleSettings.GeneratorWave { Time = 27f, Health = 140, PositionFromTop = new Vector2(-3.0375f, 2.025f), Velocity = new Vector2(2f, -7.2f) }
                };
                value.InitialBalls = new List<BattleSettings.InitialBall>
                {
                    new BattleSettings.InitialBall { Tier = tiers[2], PositionFromTop = new Vector2(1.575f, 2.7f), Direction = new Vector2(1f, -0.2f) },
                    new BattleSettings.InitialBall { Tier = tiers[2], PositionFromTop = new Vector2(3.375f, 2.7f), Direction = new Vector2(-1f, -0.2f) }
                };
            });
            if (battle.Levels == null)
            {
                battle.Levels = levels;
                EditorUtility.SetDirty(battle);
            }

            var ballPrefab = EnsureBallPrefab();
            var shotPrefab = EnsureProjectilePrefab();
            var cannonPrefab = EnsureCannonPrefab();

            // A fresh scene is generated only on explicit menu invocation; configs and prefabs are preserved.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // A Single scene switch unloads unused assets, including previously loaded prefab components.
            battle = AssetDatabase.LoadAssetAtPath<BattleSettings>(SettingsPath + "/BattleSettings.asset");
            cannon = AssetDatabase.LoadAssetAtPath<CannonSettings>(SettingsPath + "/CannonSettings.asset");
            projectile = AssetDatabase.LoadAssetAtPath<ProjectileSettings>(SettingsPath + "/ProjectileSettings.asset");
            feedbackSettings = AssetDatabase.LoadAssetAtPath<FeedbackSettings>(SettingsPath + "/FeedbackSettings.asset");
            ballPrefab = LoadPrefab<BallView>(Prefabs + "/Ball.prefab");
            shotPrefab = LoadPrefab<ProjectileView>(Prefabs + "/Projectile.prefab");
            cannonPrefab = LoadPrefab<CannonView>(Prefabs + "/Cannon.prefab");
            square = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Square.png");
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = battle.Height * 0.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = battle.BackgroundColor;
            camera.transform.position = new Vector3(0f, battle.Height * 0.5f, -10f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            var game = new GameObject("Battle");
            var controller = game.AddComponent<BattleController>();
            var background = Child("Level Background", game.transform).AddComponent<LevelBackgroundView>();
            var backgroundRenderer = Child("Background", background.transform).AddComponent<SpriteRenderer>();
            SetObject(background, "body", backgroundRenderer);
            SetObject(background, "viewCamera", camera);
            backgroundRenderer.sortingOrder = -100;
            background.transform.position = new Vector3(0f, battle.Height * 0.5f, 1f);
            var balls = Child("Balls (pooled)", game.transform);
            var shots = Child("Projectiles (pooled)", game.transform);
            var cannonObject = (GameObject)PrefabUtility.InstantiatePrefab(cannonPrefab.gameObject);
            var cannonInstance = cannonObject.GetComponent<CannonView>();
            cannonInstance.transform.SetParent(game.transform);
            cannonInstance.transform.position = new Vector3(0f, cannon.CenterY, 0f);
            cannonInstance.Configure(cannon);
            var fxObject = Child("Feedback (optional prefabs)", game.transform);
            var audio = fxObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            var feedback = fxObject.AddComponent<BattleFeedback>();
            SetObject(feedback, "audioSource", audio);
            var groundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Ground.prefab");
            var groundObject = groundPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(groundPrefab) : Child("Ground_0", game.transform);
            groundObject.transform.SetParent(game.transform, true);
            var ground = groundObject.GetComponent<SpriteRenderer>();
            if (ground == null) ground = groundObject.AddComponent<SpriteRenderer>();
            ground.drawMode = SpriteDrawMode.Sliced;
            ground.sortingOrder = 0;
            if (groundPrefab == null)
            {
                ground.size = new Vector2(battle.Width, 2f);
                ground.transform.position = new Vector3(0f, battle.FloorY - 1f, 0f);
            }
            SetObject(background, "ground", ground);
            background.Configure(battle.Levels);
            cannonInstance.transform.position = new Vector3(0f, ground.bounds.max.y + cannon.HitRadius, 0f);
            SetupCameraRig(camera, feedback);
            SetupBackgroundBlur(camera, backgroundRenderer);

            SetObject(controller, "battleSettings", battle);
            SetObject(controller, "cannonSettings", cannon);
            SetObject(controller, "projectileSettings", projectile);
            SetObject(controller, "feedbackSettings", feedbackSettings);
            SetObject(controller, "battleCamera", camera);
            SetObject(controller, "backgroundView", background);
            SetObject(controller, "cannonView", cannonInstance);
            SetObject(controller, "ballPrefab", ballPrefab);
            SetObject(controller, "projectilePrefab", shotPrefab);
            SetObject(controller, "ballsRoot", balls.transform);
            SetObject(controller, "projectilesRoot", shots.transform);
            SetObject(controller, "feedback", feedback);
            var overlay = new GameObject("Prototype Overlay - replace with final UI").AddComponent<PrototypeOverlay>();
            SetObject(overlay, "battle", controller);

            EditorSceneManager.SaveScene(scene, ScenePath);
            // The old template scene may have been removed by the user. Preserve all valid build scenes.
            var buildScenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var existing in EditorBuildSettings.scenes)
                if (existing.path != ScenePath && File.Exists(existing.path)) buildScenes.Add(existing);
            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            Selection.activeObject = controller;
            Debug.Log("MERGE_BLAST_SETUP_OK: Gameplay scene and editable settings are ready.");
        }

        private static void SetupCameraRig(Camera camera, BattleFeedback feedback)
        {
            var root = new GameObject("Camera Root");
            root.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            var shake = Child("Shake Root", root.transform);
            camera.transform.SetParent(shake.transform, true);
            var rig = root.AddComponent<GameplayCameraRig>();
            var settings = EnsureAsset<GameplayCameraSettings>(SettingsPath + "/GameplayCameraSettings.asset", value => { });
            SetObject(rig, "settings", settings);
            SetObject(rig, "gameplayCamera", camera);
            SetObject(rig, "shakeRoot", shake.transform);
            SetObject(rig, "feedback", feedback);
            rig.Refresh();
        }

        private static void SetupBackgroundBlur(Camera camera, SpriteRenderer background)
        {
            int layer = LayerMask.NameToLayer("LevelBackground");
            if (layer < 0) throw new InvalidOperationException("Add the LevelBackground layer before building the scene.");
            background.gameObject.layer = layer;
            camera.clearFlags = CameraClearFlags.Depth;
            camera.cullingMask &= ~(1 << layer);
            var capture = Child("Background Camera", camera.transform).AddComponent<Camera>();
            capture.cullingMask = 1 << layer;
            capture.clearFlags = CameraClearFlags.SolidColor;
            capture.useOcclusionCulling = false;
            var source = capture.gameObject.AddComponent<TranslucentImageSource>();
            source.BlurConfig = AssetDatabase.LoadAssetAtPath<ScalableBlurConfig>(SettingsPath + "/BackgroundBlurConfig.asset");
            source.Downsample = 1;
            source.SkipCulling = true;
            source.MaxUpdateRate = 60f;

            var canvasObject = new GameObject("Background Blur", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(camera.transform, false);
            canvasObject.transform.localPosition = Vector3.forward;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            canvas.overrideSorting = true;
            canvas.sortingOrder = -90;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
            var imageObject = new GameObject("Blurred Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            imageObject.transform.SetParent(canvasObject.transform, false);
            var image = imageObject.GetComponent<RawImage>();
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            var blur = camera.gameObject.AddComponent<LevelBackgroundBlur>();
            SetObject(blur, "gameplayCamera", camera);
            SetObject(blur, "backgroundCamera", capture);
            SetObject(blur, "blurImage", image);
            SetObject(blur, "blurSource", source);
            SetObject(blur, "background", background);
            blur.Refresh();
        }

        private static List<Sprite> LoadStageSprites(string fileName)
        {
            var result = new List<Sprite>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Root + "/Sprites/Levels/" + fileName))
                if (asset is Sprite sprite) result.Add(sprite);
            result.Sort((a, b) => StringComparer.Ordinal.Compare(a.name, b.name));
            return result;
        }

        private static BallView EnsureBallPrefab()
        {
            string path = Prefabs + "/Ball.prefab";
            var existing = LoadPrefab<BallView>(path);
            if (existing != null)
            {
                var text = existing.GetComponentInChildren<TextMeshPro>();
                if (text != null && text.fontSharedMaterial == null)
                {
                    text.fontSharedMaterial = EnsureLabelMaterial(text.font);
                    PrefabUtility.SavePrefabAsset(existing.gameObject);
                }
                return existing;
            }
            var root = new GameObject("Ball");
            var view = root.AddComponent<BallView>();
            var body = Child("Sprite", root.transform).AddComponent<SpriteRenderer>();
            body.sortingOrder = 10;
            var label = Child("HP", root.transform).AddComponent<TextMeshPro>();
            label.font = TMP_Settings.defaultFontAsset;
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            label.fontSharedMaterial = EnsureLabelMaterial(label.font);
            label.GetComponent<MeshRenderer>().sortingOrder = 12;
            label.transform.localPosition = new Vector3(0f, 0.015f, -0.05f);
            var ring = Child("Generator timer", root.transform).AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = false;
            ring.startWidth = ring.endWidth = 0.045f;
            ring.numCapVertices = 3;
            ring.sortingOrder = 13;
            ring.sharedMaterial = EnsureRingMaterial();
            ring.startColor = ring.endColor = new Color(1f, 0.83f, 0.58f);
            ring.positionCount = 0;
            SetObject(view, "body", body);
            SetObject(view, "healthLabel", label);
            SetObject(view, "spawnProgress", ring);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return LoadPrefab<BallView>(path);
        }

        private static ProjectileView EnsureProjectilePrefab()
        {
            string path = Prefabs + "/Projectile.prefab";
            var existing = LoadPrefab<ProjectileView>(path);
            if (existing != null) return existing;
            var root = new GameObject("Projectile");
            var view = root.AddComponent<ProjectileView>();
            var body = root.AddComponent<SpriteRenderer>();
            body.sortingOrder = 5;
            SetObject(view, "body", body);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return LoadPrefab<ProjectileView>(path);
        }

        private static CannonView EnsureCannonPrefab()
        {
            string path = Prefabs + "/Cannon.prefab";
            var existing = LoadPrefab<CannonView>(path);
            if (existing != null) return existing;
            var root = new GameObject("Cannon");
            var view = root.AddComponent<CannonView>();
            var body = Child("Sprite (recoil)", root.transform).AddComponent<SpriteRenderer>();
            body.sortingOrder = 20;
            SetObject(view, "body", body);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return LoadPrefab<CannonView>(path);
        }

        private static T LoadPrefab<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<T>() : null;
        }

        private static Material EnsureLabelMaterial(TMP_FontAsset font)
        {
            string path = Art + "/BallHealth.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null || font == null) return material;
            material = new Material(font.material);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.12f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(25, 30, 48, 255));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material EnsureRingMaterial()
        {
            string path = Art + "/Timer.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private enum Shape { Circle, Generator, Cannon, Projectile, Square }

        private static Sprite CreateSprite(string name, Shape shape)
        {
            string path = Art + "/" + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) / size * 2f - 1f;
                float py = (y + 0.5f) / size * 2f - 1f;
                float radius = Mathf.Sqrt(px * px + py * py);
                bool filled;
                if (shape == Shape.Square) filled = true;
                else if (shape == Shape.Cannon)
                    filled = (Mathf.Abs(px) < 0.23f && py > -0.1f && py < 0.98f)
                        || (Mathf.Abs(px) < 0.92f && py > -0.55f && py < 0.15f)
                        || new Vector2(px - 0.62f, py + 0.58f).sqrMagnitude < 0.105f
                        || new Vector2(px + 0.62f, py + 0.58f).sqrMagnitude < 0.105f;
                else if (shape == Shape.Projectile) filled = Mathf.Abs(px) < 0.8f && Mathf.Abs(py) < 0.96f;
                else if (shape == Shape.Generator)
                {
                    float angle = Mathf.Atan2(py, px);
                    float edge = 0.84f + 0.15f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle * 12f)), 2f);
                    filled = radius < edge;
                }
                else filled = radius < 0.98f;
                if (!filled) continue;
                float shade = shape == Shape.Circle || shape == Shape.Generator ? Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(1f - radius * 0.3f + py * 0.15f)) : 1f;
                if (shape == Shape.Cannon) shade = py < -0.4f ? 0.35f : py > 0.15f ? 0.95f : 0.65f;
                byte channel = (byte)(shade * 255f);
                pixels[y * size + x] = new Color32(channel, channel, channel, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = size;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static T EnsureAsset<T>(string path, Action<T> initialize) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            initialize(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static GameObject Child(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        private static void SetObject(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}

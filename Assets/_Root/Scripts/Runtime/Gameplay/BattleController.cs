using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    [DisallowMultipleComponent]
    public sealed class BattleController : MonoBehaviour
    {
        [Header("ScriptableObject settings")]
        [SerializeField] private BattleSettings battleSettings;
        [SerializeField] private CannonSettings cannonSettings;
        [SerializeField] private ProjectileSettings projectileSettings;
        [SerializeField] private FeedbackSettings feedbackSettings;
        [Header("Scene references")]
        [SerializeField] private Camera battleCamera;
        [SerializeField] private LevelBackgroundView backgroundView;
        [SerializeField] private CannonView cannonView;
        [SerializeField] private BallView ballPrefab;
        [SerializeField] private ProjectileView projectilePrefab;
        [SerializeField] private Transform ballsRoot;
        [SerializeField] private Transform projectilesRoot;
        [SerializeField] private BattleFeedback feedback;
        [SerializeField] private bool autoStart = true;
        [Header("Current level")]
        [Min(1)]
        [SerializeField] private int levelNumber = 1;

        public event Action<BattleResult> BattleCompleted;
        public event Action<BattleStatus> BattleStatusChanged;
        public BattleSimulation Simulation { get; private set; }
        public BattleSettings Settings => battleSettings;
        public Camera BattleCamera => battleCamera;
        public int LevelNumber => levelNumber;
        public bool IsDebugMenuOpen => debugOverlay != null && debugOverlay.IsOpen;
        public int DisplayedThemeNumber => backgroundView != null ? backgroundView.DisplayedThemeNumber : 0;
        public int BallThemeNumber
        {
            get
            {
                var themes = battleSettings.BallThemes;
                if (themes == null) return 0;
                int number = previewBallThemeNumber > 0 ? previewBallThemeNumber : themes.DefaultThemeNumber;
                return themes.GetThemeIndex(number) + 1;
            }
        }
        public BallThemesSettings.Theme CurrentBallTheme => battleSettings.BallThemes != null ? battleSettings.BallThemes.GetTheme(BallThemeNumber) : null;
        public CannonSkinsSettings CannonSkins => cannonSettings.Skins;
        public ProjectileSkinsSettings ProjectileSkins => projectileSettings.Skins;
        public int CannonSkinNumber => CannonSkins != null ? CannonSkins.GetSkinIndex(cannonView != null && cannonView.HasSkinOverride ? cannonView.SkinLevel : upgradeCannonSkin > 0 ? upgradeCannonSkin : cannonSettings.DefaultSkinNumber) + 1 : 0;
        public int ProjectileSkinNumber => ProjectileSkins != null ? ProjectileSkins.GetSkinIndex(previewProjectileSkinNumber > 0 ? previewProjectileSkinNumber : upgradeProjectileSkin > 0 ? upgradeProjectileSkin : projectileSettings.DefaultSkinNumber) + 1 : 0;
        public CannonSkinsSettings.Skin CurrentCannonSkin => CannonSkins != null ? CannonSkins.GetSkin(CannonSkinNumber) : null;
        public ProjectileSkinsSettings.Skin CurrentProjectileSkin => ProjectileSkins != null ? ProjectileSkins.GetSkin(ProjectileSkinNumber) : null;
        public Rect PlayfieldScreenRect => battleCamera != null ? battleCamera.pixelRect : default;

        private readonly Dictionary<int, BallView> ballViews = new Dictionary<int, BallView>(32);
        private readonly Dictionary<int, ProjectileView> projectileViews = new Dictionary<int, ProjectileView>(128);
        private readonly CannonInput input = new CannonInput();
        private ComponentPool<BallView> ballPool;
        private ComponentPool<ProjectileView> projectilePool;
        private float accumulator;
        private GameplayDebugOverlay debugOverlay;
        private int previewBallThemeNumber;
        private int previewProjectileSkinNumber;
        private int upgradeCannonSkin;
        private int upgradeProjectileSkin;

        public void SetUpgradeSkins(int cannonSkin, int projectileSkin)
        {
            upgradeCannonSkin = cannonSkin;
            upgradeProjectileSkin = projectileSkin;
        }

        public void PlayEvolutionFeedback()
        {
            if (feedbackSettings != null && feedback != null && cannonView != null)
                feedback.Play(feedbackSettings.Evolution, cannonView.transform.position);
        }

        private void Awake()
        {
            if (battleSettings == null || cannonSettings == null || projectileSettings == null
                || battleCamera == null || cannonView == null || ballPrefab == null || projectilePrefab == null
                || ballsRoot == null || projectilesRoot == null || feedback == null)
            {
                Debug.LogError("BattleController: assign settings, camera, views, and object roots in the Inspector.", this);
                enabled = false;
                return;
            }
            string error = battleSettings.GetValidationError(cannonSettings, projectileSettings);
            if (error != null)
            {
                Debug.LogError("Battle settings: " + error, battleSettings);
                enabled = false;
                return;
            }
            if (Application.isMobilePlatform)
                Application.targetFrameRate = Mathf.Max(1, battleSettings.MobileTargetFrameRate);
            ballPool = new ComponentPool<BallView>(ballPrefab, ballsRoot, battleSettings.SpawnObjectLimit + 3);
            projectilePool = new ComponentPool<ProjectileView>(projectilePrefab, projectilesRoot, projectileSettings.PrewarmCount);
            cannonView.Configure(cannonSettings);
            feedback.Configure(feedbackSettings);
            Simulation = new BattleSimulation(battleSettings, cannonSettings, projectileSettings);
            Simulation.BallSpawned += OnBallSpawned;
            Simulation.BallRemoved += OnBallRemoved;
            Simulation.BallHit += OnBallHit;
            Simulation.BallMerged += OnBallMerged;
            Simulation.ProjectileSpawned += OnProjectileSpawned;
            Simulation.ProjectileRemoved += OnProjectileRemoved;
            Simulation.CannonFired += OnCannonFired;
            Simulation.StatusChanged += OnStatusChanged;
            Simulation.Completed += OnCompleted;
            ConfigureBackground();
            ApplySceneLayout();
            debugOverlay = GameplayDebugOverlay.Create(this);
        }

        private void Start()
        {
            if (autoStart && Simulation != null) StartBattle();
        }

        public void StartBattle()
        {
            if (Simulation == null) return;
            accumulator = 0f;
            ApplySceneLayout();
            input.Reset();
            if (backgroundView != null) backgroundView.ShowLevel(levelNumber);
            Simulation.Start(levelNumber);
        }

        public void StartLevel(int number)
        {
            levelNumber = Mathf.Max(1, number);
            StartBattle();
        }

        public void RestartBattle() => StartBattle();
        public void PreviousTheme() => ChangeTheme(-1);
        public void NextTheme() => ChangeTheme(1);
        public void PreviousBallTheme() => ChangeBallTheme(-1);
        public void NextBallTheme() => ChangeBallTheme(1);
        public void PreviousCannonSkin() => SetPreviewCannonSkin(CannonSkinNumber - 1);
        public void NextCannonSkin() => SetPreviewCannonSkin(CannonSkinNumber + 1);
        public void PreviousProjectileSkin() => SetPreviewProjectileSkin(ProjectileSkinNumber - 1);
        public void NextProjectileSkin() => SetPreviewProjectileSkin(ProjectileSkinNumber + 1);

        public void SetPreviewCannonSkin(int number)
        {
            int count = CannonSkins != null && CannonSkins.Skins != null ? CannonSkins.Skins.Count : 0;
            if (count > 0 && cannonView != null) cannonView.SetSkinLevel(((number - 1) % count + count) % count + 1);
        }

        public void SetPreviewProjectileSkin(int number)
        {
            int count = ProjectileSkins != null && ProjectileSkins.Skins != null ? ProjectileSkins.Skins.Count : 0;
            if (count > 0) previewProjectileSkinNumber = ((number - 1) % count + count) % count + 1;
        }

        private void ChangeBallTheme(int direction)
        {
            var themes = battleSettings.BallThemes;
            int count = themes != null && themes.Themes != null ? themes.Themes.Count : 0;
            if (count == 0) return;
            int index = Mathf.Max(0, BallThemeNumber - 1);
            previewBallThemeNumber = (index + direction % count + count) % count + 1;
        }

        private void ChangeTheme(int direction)
        {
            var levels = battleSettings.Levels;
            int count = levels != null && levels.Levels != null ? levels.Levels.Count : 0;
            if (count == 0 || backgroundView == null) return;
            int index = Mathf.Max(0, DisplayedThemeNumber - 1);
            int next = (index + direction % count + count) % count;
            backgroundView.PreviewTheme(next + 1);
        }
        public void PauseBattle() => Simulation?.Pause();
        public void ResumeBattle() => Simulation?.Resume();

        // Future upgrade UI can apply calculated values without changing shared SO assets.
        public void SetCombatStats(float fireInterval, float damage) => Simulation?.SetCombatStats(fireInterval, damage);

        private void Update()
        {
            if (Simulation == null) return;
            ApplySceneLayout();
            Simulation.SetMuzzleTransform(cannonView.MuzzleScale, cannonView.MuzzleOffset);
            if (backgroundView != null) backgroundView.ShowLevel(levelNumber);
            if (Simulation.Status == BattleStatus.Playing)
            {
                if (IsDebugMenuOpen) input.Reset();
                else input.Read(Simulation, PlayfieldScreenRect, battleSettings, cannonSettings);
                accumulator += Mathf.Min(Time.deltaTime, 0.25f);
                while (accumulator >= battleSettings.StepDuration && Simulation.Status == BattleStatus.Playing)
                {
                    Simulation.Step(battleSettings.StepDuration);
                    accumulator -= battleSettings.StepDuration;
                }
            }
            else
            {
                accumulator = 0f;
                input.Reset();
            }
            float dt = Simulation.Status == BattleStatus.Paused ? 0f : Time.deltaTime;
            feedback.Tick(dt);
        }

        private void LateUpdate()
        {
            if (Simulation == null) return;
            float alpha = Simulation.Status == BattleStatus.Playing ? Mathf.Clamp01(accumulator / battleSettings.StepDuration) : 1f;
            var ballTheme = CurrentBallTheme;
            var projectileSkin = CurrentProjectileSkin;
            foreach (var ball in Simulation.Balls)
                if (ballViews.TryGetValue(ball.Id, out var view)) view.Render(ball, battleSettings, alpha, ballTheme);
            foreach (var shot in Simulation.Projectiles)
                if (projectileViews.TryGetValue(shot.Id, out var view)) view.Render(shot, alpha, projectileSkin);
            cannonView.SetSkin(CurrentCannonSkin);
            cannonView.Render(Mathf.Lerp(Simulation.PreviousCannonX, Simulation.CannonX, alpha));
        }

        private void OnBallSpawned(BallState ball)
        {
            var view = ballPool.Get();
            view.Configure(ball, battleSettings, CurrentBallTheme);
            ballViews.Add(ball.Id, view);
            if (feedbackSettings != null) feedback.Play(feedbackSettings.Spawn, ball.Position);
        }

        private void OnBallRemoved(BallState ball, BallRemoval reason)
        {
            if (ballViews.TryGetValue(ball.Id, out var view))
            {
                ballPool.Release(view);
                ballViews.Remove(ball.Id);
            }
            if (reason == BallRemoval.Destroyed && feedbackSettings != null)
                feedback.Play(ball.IsGenerator ? feedbackSettings.GeneratorDestroyed : feedbackSettings.BallDestroyed, ball.Position);
        }

        private void OnBallHit(BallState ball, float damage)
        {
            if (ballViews.TryGetValue(ball.Id, out var view))
            {
                view.Flash(feedbackSettings != null ? feedbackSettings.HitFlashDuration : 0f,
                    feedbackSettings != null ? feedbackSettings.HitFlashColor : Color.white,
                    feedbackSettings != null ? feedbackSettings.HitFlashStrength : 0f);
                view.ShowDamage(damage, ball.Position);
            }
            if (feedbackSettings != null) feedback.Play(feedbackSettings.Hit, ball.Position);
        }

        private void OnBallMerged(BallState ball)
        {
            if (feedbackSettings != null) feedback.Play(feedbackSettings.Merge, ball.Position);
            if (feedbackSettings != null && feedbackSettings.MergeTextPrefab != null)
                feedbackSettings.MergeTextPrefab.Spawn(new Vector3(ball.Position.x, ball.Position.y, -0.15f), "Merge");
        }

        private void OnProjectileSpawned(ProjectileState shot)
        {
            var view = projectilePool.Get();
            view.Configure(projectileSettings, CurrentProjectileSkin);
            view.Render(shot, 1f, CurrentProjectileSkin);
            projectileViews.Add(shot.Id, view);
        }

        private void OnProjectileRemoved(ProjectileState shot)
        {
            if (!projectileViews.TryGetValue(shot.Id, out var view)) return;
            projectilePool.Release(view);
            projectileViews.Remove(shot.Id);
        }

        private void OnCannonFired()
        {
            cannonView.Fire();
            if (feedbackSettings != null) feedback.Play(feedbackSettings.Shot, new Vector2(Simulation.CannonX, Simulation.CannonY));
        }

        private void OnStatusChanged(BattleStatus status)
        {
            if (status == BattleStatus.Ready)
            {
                foreach (var view in ballViews.Values) ballPool.Release(view);
                foreach (var view in projectileViews.Values) projectilePool.Release(view);
                ballViews.Clear();
                projectileViews.Clear();
                feedback.Clear();
                cannonView.ResetView();
            }
            BattleStatusChanged?.Invoke(status);
        }

        private void OnCompleted(BattleResult result)
        {
            if (feedbackSettings != null) feedback.Play(result.Won ? feedbackSettings.Victory : feedbackSettings.Defeat, new Vector2(Simulation.CannonX, Simulation.CannonY));
            BattleCompleted?.Invoke(result);
        }

        private void ConfigureBackground()
        {
            if (battleSettings.Levels == null) return;
            if (backgroundView == null) backgroundView = GetComponentInChildren<LevelBackgroundView>(true);
            if (backgroundView == null)
            {
                // Compatibility with scenes created before the background was authored in the scene.
                var backgroundObject = new GameObject("Level Background");
                backgroundObject.transform.SetParent(transform, false);
                backgroundView = backgroundObject.AddComponent<LevelBackgroundView>();
            }
            backgroundView.Configure(battleSettings.Levels);
            backgroundView.ShowLevel(levelNumber);
        }

        private void ApplySceneLayout()
        {
            var ground = backgroundView != null ? backgroundView.Ground : null;
            float floorY = ground != null ? ground.bounds.max.y : battleSettings.FloorY;
            Simulation.SetSceneLayout(cannonView.transform.position.y, floorY);
            var extents = cannonView.GetHorizontalExtents();
            float left = -battleSettings.Width * 0.5f;
            float right = battleSettings.Width * 0.5f;
            if (battleCamera != null && battleCamera.pixelWidth > 0 && battleCamera.pixelHeight > 0)
            {
                float depth = Vector3.Dot(cannonView.transform.position - battleCamera.transform.position, battleCamera.transform.forward);
                left = battleCamera.ViewportToWorldPoint(new Vector3(0f, 0.5f, depth)).x;
                right = battleCamera.ViewportToWorldPoint(new Vector3(1f, 0.5f, depth)).x;
            }
            Simulation.SetMovementBounds(Mathf.Min(left, right), Mathf.Max(left, right), extents.x, extents.y);
        }

        private void OnApplicationFocus(bool focus) => input.Reset();

        private void OnDisable()
        {
            input.Reset();
            if (Simulation != null && Simulation.Status == BattleStatus.Playing) Simulation.Pause();
        }
    }
}

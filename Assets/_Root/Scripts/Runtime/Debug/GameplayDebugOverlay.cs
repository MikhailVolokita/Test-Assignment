using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MergeBlast
{
    public sealed class GameplayDebugOverlay : MonoBehaviour
    {
        public bool IsOpen => panel != null;
        public bool IsFpsVisible => fpsMonitor != null && fpsMonitor.activeSelf;
        public TMP_FontAsset DebugFont => debugFont != null ? debugFont : TMP_Settings.defaultFontAsset;
        private BattleController battle;
        private DebugOverlaySettings settings;
        private RectTransform safeRoot;
        private GameplayDebugPanel panel;
        private GameObject blocker;
        private bool resumeBattle;
        private GameObject ownedEventSystem;
        private Rect lastScreenRect;
        private Canvas overlayCanvas;
        private TMP_FontAsset debugFont;
        private GameObject fpsMonitor;

        public static GameplayDebugOverlay Create(BattleController battle)
        {
            var settings = battle.Settings.DebugOverlay;
            if (settings == null || !settings.Enabled) return null;
            var buttonPrefab = Resources.Load<GameObject>("Debug/DebugButton");
            if (buttonPrefab == null)
            {
                Debug.LogError("Debug overlay: Resources/Debug/DebugButton prefab is missing.");
                return null;
            }
            var root = new GameObject("Debug Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(battle.transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = settings.SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = settings.ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            var overlay = root.AddComponent<GameplayDebugOverlay>();
            overlay.battle = battle;
            overlay.settings = settings;
            overlay.overlayCanvas = canvas;
            if (settings.SourceFont != null) overlay.debugFont = TMP_FontAsset.CreateFontAsset(settings.SourceFont);
            overlay.EnsureEventSystem();
            var safe = new GameObject("Playfield Safe Area", typeof(RectTransform));
            safe.transform.SetParent(root.transform, false);
            overlay.safeRoot = safe.GetComponent<RectTransform>();
            overlay.FitSafeArea();
            var button = Instantiate(buttonPrefab, overlay.safeRoot).GetComponent<GameplayDebugButton>();
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, settings.ButtonHeight);
            rect.anchoredPosition = settings.ButtonOffset;
            button.Configure(overlay);
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.font = overlay.DebugFont;
            overlay.SetFpsVisible(settings.ShowFpsOnStart);
            return overlay;
        }

        public void SetFpsVisible(bool visible)
        {
            if (visible && fpsMonitor == null)
            {
                var prefab = Resources.Load<GameObject>("Debug/FPSMonitor");
                if (prefab == null) { Debug.LogError("Debug overlay: Resources/Debug/FPSMonitor prefab is missing."); return; }
                // Graphy owns its Canvas and stays alive while the debug panel is closed.
                fpsMonitor = Instantiate(prefab);
                fpsMonitor.name = "FPS Monitor";
            }
            if (fpsMonitor != null) fpsMonitor.SetActive(visible);
        }

        public void TogglePanel()
        {
            if (IsOpen) ClosePanel();
            else OpenPanel();
        }

        public void OpenPanel()
        {
            if (panel != null) return;
            var prefab = Resources.Load<GameObject>("Windows/DebugPanel");
            if (prefab == null)
            {
                Debug.LogError("Debug overlay: Resources/Windows/DebugPanel prefab is missing.");
                return;
            }
            blocker = new GameObject("Block game input", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            blocker.transform.SetParent(safeRoot, false);
            var rect = (RectTransform)blocker.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            panel = Instantiate(prefab, safeRoot).GetComponent<GameplayDebugPanel>();
            panel.Configure(this, battle);
            panel.transform.SetAsLastSibling();
            resumeBattle = settings.PauseBattleWhileOpen && battle.Simulation.Status == BattleStatus.Playing;
            if (resumeBattle) battle.PauseBattle();
        }

        public void ClosePanel()
        {
            if (panel == null) return;
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            panel = null;
            if (blocker != null)
            {
                blocker.SetActive(false);
                Destroy(blocker);
                blocker = null;
            }
            if (resumeBattle && battle != null && battle.Simulation.Status == BattleStatus.Paused) battle.ResumeBattle();
            resumeBattle = false;
        }

        private void Update()
        {
            if (safeRoot == null || battle == null) return;
            if (lastScreenRect != battle.PlayfieldScreenRect) FitSafeArea();
            overlayCanvas.sortingOrder = settings.SortingOrder;
        }

        private void FitSafeArea()
        {
            if (Screen.width < 1 || Screen.height < 1) return;
            lastScreenRect = battle.PlayfieldScreenRect;
            safeRoot.anchorMin = new Vector2(lastScreenRect.xMin / Screen.width, lastScreenRect.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(lastScreenRect.xMax / Screen.width, lastScreenRect.yMax / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            ownedEventSystem = new GameObject("Debug EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            ownedEventSystem.AddComponent<InputSystemUIInputModule>();
#else
            ownedEventSystem.AddComponent<StandaloneInputModule>();
#endif
        }

        private void OnDestroy()
        {
            if (fpsMonitor != null) Destroy(fpsMonitor);
            if (ownedEventSystem != null) Destroy(ownedEventSystem);
            if (debugFont != null)
            {
                foreach (var atlas in debugFont.atlasTextures) if (atlas != null) Destroy(atlas);
                Destroy(debugFont.material);
                Destroy(debugFont);
            }
        }
    }
}

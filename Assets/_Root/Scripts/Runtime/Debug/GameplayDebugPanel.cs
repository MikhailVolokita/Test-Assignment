using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MergeBlast
{
    // The panel, header and scroll area come from overcore's Debug Panel prefab.
    public sealed class GameplayDebugPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform tabsHeader;
        [SerializeField] private RectTransform content;
        [SerializeField] private DebugActionButton actionButtonPrefab;
        private BattleController battle;
        private DebugToggleView cannonInvincible;
        private DebugToggleView showFps;
        private GameplayDebugOverlay overlay;
        private DebugActionButton currentTheme;
        private DebugActionButton previous;
        private DebugActionButton next;
        private int lastIndex = -1;
        private int lastCount = -1;
        private string lastName;
        private TMP_FontAsset font;
        private DebugActionButton currentBallTheme;
        private DebugActionButton previousBallTheme;
        private DebugActionButton nextBallTheme;
        private int lastBallIndex = -1;
        private int lastBallCount = -1;
        private string lastBallName;
        private DebugActionButton currentCannonSkin;
        private DebugActionButton previousCannonSkin;
        private DebugActionButton nextCannonSkin;
        private DebugActionButton currentProjectileSkin;
        private DebugActionButton previousProjectileSkin;
        private DebugActionButton nextProjectileSkin;
        private int lastCannonIndex = -1;
        private int lastCannonCount = -1;
        private string lastCannonName;
        private int lastProjectileIndex = -1;
        private int lastProjectileCount = -1;
        private string lastProjectileName;

        public void Configure(GameplayDebugOverlay owner, BattleController controller)
        {
            battle = controller;
            overlay = owner;
            font = owner.DebugFont;
            CreateButton(tabsHeader, "DEBUG", null);
            CreateButton(tabsHeader, "ЗАКРЫТЬ", owner.ClosePanel);
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 30, 30);
            layout.spacing = 24f;
            cannonInvincible = CreateToggle("CANNON INVINCIBLE", battle.Settings.CannonInvincible, value => battle.Settings.CannonInvincible = value);
            showFps = CreateToggle("SHOW FPS", owner.IsFpsVisible, owner.SetFpsVisible);
            var session = battle.GetComponent<GameSession>();
            if (session != null) CreateButton(content, "+1000 COINS", session.AddDebugCoins);
            currentTheme = CreateButton(content, "", null);
            previous = CreateButton(content, "ПРЕДЫДУЩИЙ ФОН", battle.PreviousTheme);
            next = CreateButton(content, "СЛЕДУЮЩИЙ ФОН", battle.NextTheme);
            currentBallTheme = CreateButton(content, "", null);
            previousBallTheme = CreateButton(content, "ПРЕДЫДУЩИЙ НАБОР ШАРОВ", battle.PreviousBallTheme);
            nextBallTheme = CreateButton(content, "СЛЕДУЮЩИЙ НАБОР ШАРОВ", battle.NextBallTheme);
            currentCannonSkin = CreateButton(content, "", null);
            previousCannonSkin = CreateButton(content, "PREVIOUS CANNON SKIN", battle.PreviousCannonSkin);
            nextCannonSkin = CreateButton(content, "NEXT CANNON SKIN", battle.NextCannonSkin);
            currentProjectileSkin = CreateButton(content, "", null);
            previousProjectileSkin = CreateButton(content, "PREVIOUS PROJECTILE SKIN", battle.PreviousProjectileSkin);
            nextProjectileSkin = CreateButton(content, "NEXT PROJECTILE SKIN", battle.NextProjectileSkin);
            var scroll = content.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.scrollSensitivity = 60f;
            Refresh();
        }

        private DebugActionButton CreateButton(Transform parent, string label, System.Action action)
        {
            var item = Instantiate(actionButtonPrefab, parent);
            foreach (var labelView in item.GetComponentsInChildren<TMP_Text>(true)) labelView.font = font;
            item.Configure(label, action);
            return item;
        }

        private void Update() => Refresh();

        private DebugToggleView CreateToggle(string label, bool value, UnityEngine.Events.UnityAction<bool> onChanged)
        {
            var prefab = Resources.Load<DebugToggleView>("Debug/DebugToggle");
            if (prefab == null) { Debug.LogError("Debug panel: Resources/Debug/DebugToggle prefab is missing."); return null; }
            var view = Instantiate(prefab, content);
            view.name = label;
            view.Configure(label, value, onChanged, font);
            return view;
        }

        private void Refresh()
        {
            if (battle == null || currentTheme == null) return;
            if (cannonInvincible != null) cannonInvincible.SetIsOnWithoutNotify(battle.Settings.CannonInvincible);
            if (showFps != null) showFps.SetIsOnWithoutNotify(overlay.IsFpsVisible);
            RefreshBackground();
            RefreshBallTheme();
            RefreshCannonSkin();
            RefreshProjectileSkin();
        }

        private void RefreshBackground()
        {
            var levels = battle.Settings.Levels;
            int count = levels != null && levels.Levels != null ? levels.Levels.Count : 0;
            int index = battle.DisplayedThemeNumber;
            var entry = count > 0 ? levels.GetLevel(index) : null;
            string name = entry != null ? entry.Name : null;
            if (index == lastIndex && count == lastCount && name == lastName) return;
            lastIndex = index;
            lastCount = count;
            lastName = name;
            currentTheme.SetLabel(count > 0 ? $"ФОН {index} / {count}\n{name}" : "ФОНЫ НЕ НАСТРОЕНЫ");
            previous.SetInteractable(count > 1);
            next.SetInteractable(count > 1);
        }

        private void RefreshBallTheme()
        {
            var themes = battle.Settings.BallThemes;
            int count = themes != null && themes.Themes != null ? themes.Themes.Count : 0;
            int index = battle.BallThemeNumber;
            var theme = count > 0 ? themes.GetTheme(index) : null;
            string name = theme != null ? theme.Name : null;
            if (index == lastBallIndex && count == lastBallCount && name == lastBallName) return;
            lastBallIndex = index;
            lastBallCount = count;
            lastBallName = name;
            currentBallTheme.SetLabel(count > 0 ? $"ШАРЫ {index} / {count}\n{name}" : "НАБОРЫ ШАРОВ НЕ НАСТРОЕНЫ");
            previousBallTheme.SetInteractable(count > 1);
            nextBallTheme.SetInteractable(count > 1);
        }

        private void RefreshCannonSkin()
        {
            var skins = battle.CannonSkins;
            int count = skins != null && skins.Skins != null ? skins.Skins.Count : 0;
            int number = battle.CannonSkinNumber;
            var skin = count > 0 ? skins.GetSkin(number) : null;
            string name = skin != null ? skin.Name : null;
            if (number == lastCannonIndex && count == lastCannonCount && name == lastCannonName) return;
            lastCannonIndex = number;
            lastCannonCount = count;
            lastCannonName = name;
            currentCannonSkin.SetLabel(count > 0 ? $"CANNON SKIN {number} / {count}\n{name}" : "NO CANNON SKINS");
            previousCannonSkin.SetInteractable(count > 1);
            nextCannonSkin.SetInteractable(count > 1);
        }

        private void RefreshProjectileSkin()
        {
            var skins = battle.ProjectileSkins;
            int count = skins != null && skins.Skins != null ? skins.Skins.Count : 0;
            int number = battle.ProjectileSkinNumber;
            var skin = count > 0 ? skins.GetSkin(number) : null;
            string name = skin != null ? skin.Name : null;
            if (number == lastProjectileIndex && count == lastProjectileCount && name == lastProjectileName) return;
            lastProjectileIndex = number;
            lastProjectileCount = count;
            lastProjectileName = name;
            currentProjectileSkin.SetLabel(count > 0 ? $"PROJECTILE SKIN {number} / {count}\n{name}" : "NO PROJECTILE SKINS");
            previousProjectileSkin.SetInteractable(count > 1);
            nextProjectileSkin.SetInteractable(count > 1);
        }
    }
}

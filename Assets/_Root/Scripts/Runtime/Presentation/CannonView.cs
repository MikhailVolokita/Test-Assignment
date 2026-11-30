using DG.Tweening;
using UnityEngine;

namespace MergeBlast
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class CannonView : MonoBehaviour
    {
        [SerializeField] private CannonSettings settings;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer baseView;
        [SerializeField] private SpriteRenderer leftWheel;
        [SerializeField] private SpriteRenderer rightWheel;
        [SerializeField] private bool overrideSkin;
        [SerializeField, Min(1)] private int skinNumber = 1;
        private Tween recoil;
        private Vector3 barrelRestPosition;
        private CannonSkinsSettings.Skin gameSkin;
        private bool hasGameSkin;

        public bool HasSkinOverride => overrideSkin;
        public int SkinCount => settings != null && settings.Skins != null && settings.Skins.Skins != null ? Mathf.Max(1, settings.Skins.Skins.Count) : 1;
        public int SkinLevel => Mathf.Clamp(overrideSkin ? skinNumber : settings != null ? settings.DefaultSkinNumber : 1, 1, SkinCount);
        public string SkinName => settings != null && settings.Skins != null ? settings.Skins.GetSkin(SkinLevel)?.Name : "Default";
        public Vector2 MuzzleScale
        {
            get
            {
                var scale = visualRoot != null ? visualRoot.lossyScale : transform.lossyScale;
                return new Vector2(scale.x, scale.y);
            }
        }
        public Vector2 MuzzleOffset => visualRoot != null ? (Vector2)(visualRoot.position - transform.position) : Vector2.zero;

        public Vector2 GetHorizontalExtents()
        {
            Bounds bounds = default;
            bool found = false;
            IncludeBounds(leftWheel, ref bounds, ref found);
            IncludeBounds(rightWheel, ref bounds, ref found);
            if (!found) IncludeBounds(body, ref bounds, ref found);
            if (!found) return Vector2.one * (settings != null ? settings.HitRadius : 0f);
            float center = transform.position.x;
            return new Vector2(Mathf.Max(0f, center - bounds.min.x), Mathf.Max(0f, bounds.max.x - center));
        }

        private static void IncludeBounds(SpriteRenderer renderer, ref Bounds bounds, ref bool found)
        {
            if (renderer == null || !renderer.enabled || renderer.sprite == null) return;
            if (found) bounds.Encapsulate(renderer.bounds);
            else { bounds = renderer.bounds; found = true; }
        }

        private void OnEnable()
        {
            if (body != null) barrelRestPosition = body.transform.localPosition;
            RefreshAppearance();
        }

        private void OnValidate() => skinNumber = Mathf.Clamp(skinNumber, 1, SkinCount);
        private void Update() => RefreshAppearance();

        public void Configure(CannonSettings value)
        {
            settings = value;
            if (body != null) barrelRestPosition = body.transform.localPosition;
            hasGameSkin = false;
            RefreshAppearance();
        }

        public void SetSkin(CannonSkinsSettings.Skin skin)
        {
            gameSkin = skin;
            hasGameSkin = true;
            RefreshAppearance();
        }

        public void RefreshAppearance()
        {
            if (settings == null || body == null) return;
            var skin = !overrideSkin && hasGameSkin ? gameSkin : settings.Skins != null ? settings.Skins.GetSkin(SkinLevel) : null;
            ApplySkin(skin);
        }

        public void SetSkinLevel(int level)
        {
            skinNumber = Mathf.Clamp(level, 1, SkinCount);
            overrideSkin = true;
            RefreshAppearance();
        }

        [ContextMenu("Previous Skin")]
        public void PreviousSkin() => SetSkinLevel((SkinLevel + SkinCount - 2) % SkinCount + 1);

        [ContextMenu("Next Skin")]
        public void NextSkin() => SetSkinLevel(SkinLevel % SkinCount + 1);

        [ContextMenu("Use Default Skin")]
        public void UseDefaultSkin()
        {
            overrideSkin = false;
            hasGameSkin = false;
            gameSkin = null;
            RefreshAppearance();
        }

        private void ApplySkin(CannonSkinsSettings.Skin skin)
        {
            if (skin == null)
            {
                SetSprite(settings.Sprite);
                body.enabled = settings.Sprite != null;
                body.color = settings.Tint;
                MoveBarrelRest(Vector3.zero);
                if (baseView != null) baseView.enabled = false;
                if (leftWheel != null) leftWheel.enabled = false;
                if (rightWheel != null) rightWheel.enabled = false;
                return;
            }
            EnsureParts();
            var size = settings.VisualSize;
            FitPart(body, skin.Barrel != null ? skin.Barrel : settings.Sprite, Vector2.Scale(size, settings.BarrelSize), skin.Tint);
            MoveBarrelRest(Vector2.Scale(size, settings.BarrelOffset));
            FitPart(baseView, skin.Base, Vector2.Scale(size, settings.BaseSize), skin.Tint);
            if (baseView != null) baseView.transform.localPosition = Vector2.Scale(size, settings.BaseOffset);
            float wheelDiameter = Mathf.Min(size.x, size.y) * settings.WheelSize;
            FitPart(leftWheel, skin.Wheel, Vector2.one * wheelDiameter, skin.Tint);
            FitPart(rightWheel, skin.Wheel, Vector2.one * wheelDiameter, skin.Tint);
            var wheelOffset = Vector2.Scale(size, settings.WheelOffset);
            if (leftWheel != null) leftWheel.transform.localPosition = new Vector3(-wheelOffset.x, wheelOffset.y, 0f);
            if (rightWheel != null) rightWheel.transform.localPosition = wheelOffset;
        }

        private void MoveBarrelRest(Vector3 position)
        {
            if (barrelRestPosition == position) return;
            body.transform.localPosition += position - barrelRestPosition;
            barrelRestPosition = position;
        }

        private void EnsureParts()
        {
            // Compatibility for older scene instances. The authored prefab already has every part.
            // Never create scene objects from editor preview callbacks.
            if (!Application.IsPlaying(gameObject)) return;
            if (visualRoot == null)
            {
                visualRoot = new GameObject("Visual").transform;
                visualRoot.SetParent(transform, false);
                body.transform.SetParent(visualRoot, false);
            }
            if (baseView == null) baseView = CreatePart("Base", 1);
            if (leftWheel == null) leftWheel = CreatePart("Wheel Left", 2);
            if (rightWheel == null) rightWheel = CreatePart("Wheel Right", 2);
        }

        private SpriteRenderer CreatePart(string name, int order)
        {
            var part = new GameObject(name);
            part.layer = body.gameObject.layer;
            part.transform.SetParent(visualRoot != null ? visualRoot : transform, false);
            var renderer = part.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + order;
            return renderer;
        }

        private static void FitPart(SpriteRenderer renderer, Sprite sprite, Vector2 box, Color tint)
        {
            if (renderer == null) return;
            if (renderer.sprite != sprite) renderer.sprite = sprite;
            renderer.enabled = sprite != null;
            renderer.color = tint;
            if (sprite == null) return;
            var bounds = sprite.bounds.size;
            float scale = Mathf.Min(box.x / Mathf.Max(0.001f, bounds.x), box.y / Mathf.Max(0.001f, bounds.y));
            renderer.transform.localScale = Vector3.one * scale;
        }

        public void SetSprite(Sprite sprite)
        {
            body.sprite = sprite;
            var size = sprite != null ? sprite.bounds.size : Vector3.one;
            body.transform.localScale = new Vector3(settings.VisualSize.x / Mathf.Max(0.001f, size.x), settings.VisualSize.y / Mathf.Max(0.001f, size.y), 1f);
        }

        public void Render(float x)
        {
            var position = transform.position;
            position.x = x;
            transform.position = position;
        }

        public void Fire()
        {
            if (body == null || settings == null || !Application.IsPlaying(gameObject)) return;
            recoil?.Kill();
            body.transform.localPosition = barrelRestPosition;
            recoil = body.transform.DOLocalMoveY(barrelRestPosition.y - settings.RecoilDistance, settings.RecoilDuration * 0.5f)
                .SetLoops(2, LoopType.Yoyo).SetEase(Ease.OutQuad).SetLink(gameObject);
        }

        public void ResetView()
        {
            recoil?.Kill();
            body.transform.localPosition = barrelRestPosition;
            Render(0f);
        }

        private void OnDisable() => recoil?.Kill();
    }
}

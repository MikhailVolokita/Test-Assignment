using UnityEngine;

namespace MergeBlast
{
    public sealed class ProjectileView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        private ProjectileSettings settings;

        public void Configure(ProjectileSettings value, ProjectileSkinsSettings.Skin skin = null)
        {
            settings = value;
            SetSkin(skin ?? (settings.Skins != null ? settings.Skins.GetSkin(settings.DefaultSkinNumber) : null));
        }

        public void SetSkin(ProjectileSkinsSettings.Skin skin)
        {
            if (skin == null && settings.Skins != null) skin = settings.Skins.GetSkin(settings.DefaultSkinNumber);
            var sprite = skin != null && skin.Sprite != null ? skin.Sprite : settings.Sprite;
            if (body.sprite != sprite) body.sprite = sprite;
            body.color = skin != null && skin.Sprite != null ? skin.Tint : settings.Tint;
            var size = sprite != null ? sprite.bounds.size : Vector3.one;
            float scale = Mathf.Min(settings.VisualSize.x / Mathf.Max(0.001f, size.x), settings.VisualSize.y / Mathf.Max(0.001f, size.y));
            transform.localScale = Vector3.one * scale;
        }

        public void Render(ProjectileState shot, float alpha, ProjectileSkinsSettings.Skin skin = null)
        {
            SetSkin(skin);
            transform.position = Vector2.Lerp(shot.PreviousPosition, shot.Position, alpha);
        }
    }
}

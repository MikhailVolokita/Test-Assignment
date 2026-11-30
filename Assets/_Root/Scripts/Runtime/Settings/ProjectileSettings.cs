using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Projectile", fileName = "ProjectileSettings")]
    public sealed class ProjectileSettings : ScriptableObject
    {
        public Sprite Sprite;
        public Color Tint = new Color(1f, 0.9f, 0.55f);
        public Vector2 VisualSize = new Vector2(0.075f, 0.29f);
        public ProjectileSkinsSettings Skins;
        [Min(1)] public int DefaultSkinNumber = 1;
        [Min(0.1f)] public float Speed = 14.625f;
        [Min(0f)] public float HitPadding = 0.045f;
        [Min(0)] public int PrewarmCount = 64;
    }
}

using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Cannon", fileName = "CannonSettings")]
    public sealed class CannonSettings : ScriptableObject
    {
        public Sprite Sprite;
        public Color Tint = Color.white;
        public Vector2 VisualSize = new Vector2(0.95f, 0.8f);
        [Header("Visual skins")]
        public CannonSkinsSettings Skins;
        [Min(1)] public int DefaultSkinNumber = 1;
        [Tooltip("Part sizes and offsets are relative to Visual Size. They do not change the hitbox or muzzle positions.")]
        public Vector2 BarrelSize = new Vector2(0.7f, 0.7f);
        public Vector2 BarrelOffset = new Vector2(0f, 0.1f);
        public Vector2 BaseSize = new Vector2(0.85f, 0.48f);
        public Vector2 BaseOffset = new Vector2(0f, -0.18f);
        public float WheelSize = 0.35f;
        public Vector2 WheelOffset = new Vector2(0.3f, -0.28f);
        [Header("Combat and control")]
        [Min(0.05f)] public float FireInterval = 0.105f;
        [Min(0.01f)] public float Damage = 1f;
        [Min(0f)] public float DragSensitivity = 1.15f;
        [Min(0f)] public float FollowSharpness = 23f;
        [Min(0.01f)] public float HitRadius = 0.27f;
        [Tooltip("Fallback height for standalone simulation. In gameplay the cannon's scene Transform Y takes precedence.")]
        public float CenterY = 1.35f;
        [Header("Movement bounds")]
        [Tooltip("Extra world-space gap between the left camera edge and the outer wheel edge. Zero keeps the wheel against the edge.")]
        [Min(0f)] public float LeftMovementOffset;
        [Tooltip("Extra world-space gap between the right camera edge and the outer wheel edge. Zero keeps the wheel against the edge.")]
        [Min(0f)] public float RightMovementOffset;
        public Vector2[] MuzzleOffsets = { new Vector2(0f, 0.3375f) };
        [Min(0f)] public float RecoilDistance = 0.045f;
        [Min(0.01f)] public float RecoilDuration = 0.07f;
    }
}

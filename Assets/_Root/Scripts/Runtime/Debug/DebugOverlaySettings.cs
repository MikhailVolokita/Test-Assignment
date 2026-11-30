using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Debug Overlay", fileName = "DebugOverlaySettings")]
    public sealed class DebugOverlaySettings : ScriptableObject
    {
        public bool Enabled = true;
        public bool PauseBattleWhileOpen = true;
        [Tooltip("Show Graphy FPS statistics when the session starts. Debug toggling affects the current session only.")]
        public bool ShowFpsOnStart;
        public Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        [Range(0f, 1f)] public float ButtonHeight = 0.75f;
        public Vector2 ButtonOffset = new Vector2(-8f, 0f);
        [Range(30000, 32767)] public int SortingOrder = 32760;
        [Tooltip("Source font for runtime debug labels, including Cyrillic theme names.")]
        public Font SourceFont;
    }
}

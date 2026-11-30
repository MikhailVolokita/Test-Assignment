using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Gameplay Camera", fileName = "GameplayCameraSettings")]
    public sealed class GameplayCameraSettings : ScriptableObject
    {
        [Header("Projection")]
        [Min(0.1f)] public float OrthographicSize = 8f;
        public bool FitAspectRatio;
        public Vector2 AspectRatio = new Vector2(9f, 16f);
        public bool UseSafeArea;
        [Min(0.01f)] public float NearClipPlane = 0.1f;
        [Min(1f)] public float FarClipPlane = 100f;
        public Color BackgroundColor = new Color(0.075f, 0.12f, 0.2f);
        [Header("Shake")]
        public bool ShakeEnabled = true;
        [Min(0f)] public float ShakeMultiplier = 1f;

        public Rect GetViewport(int width, int height, Rect safeArea)
        {
            if (width <= 0 || height <= 0) return new Rect(0f, 0f, 1f, 1f);
            var area = UseSafeArea && safeArea.width > 0f && safeArea.height > 0f ? safeArea : new Rect(0f, 0f, width, height);
            if (FitAspectRatio && AspectRatio.x > 0f && AspectRatio.y > 0f)
            {
                float aspect = AspectRatio.x / AspectRatio.y;
                float fitWidth = Mathf.Min(area.width, area.height * aspect);
                float fitHeight = fitWidth / aspect;
                area = new Rect(area.x + (area.width - fitWidth) * 0.5f, area.y + (area.height - fitHeight) * 0.5f, fitWidth, fitHeight);
            }
            return new Rect(area.x / width, area.y / height, area.width / width, area.height / height);
        }
    }
}

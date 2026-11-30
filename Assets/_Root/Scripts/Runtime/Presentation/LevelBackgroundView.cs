using UnityEngine;

namespace MergeBlast
{
    [ExecuteAlways]
    [DefaultExecutionOrder(750)]
    [DisallowMultipleComponent]
    public sealed class LevelBackgroundView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private LevelsSettings levels;
        [SerializeField] private SpriteRenderer ground;
        [SerializeField, Min(1)] private int currentLevelNumber = 1;
        private int previewThemeNumber;
        public SpriteRenderer Ground => ground;
        public int DisplayedThemeNumber
        {
            get
            {
                if (levels == null) return 0;
                int number = previewThemeNumber > 0 ? previewThemeNumber : levels.OverrideBackground ? levels.DebugLevelNumber : currentLevelNumber;
                return levels.GetLevelIndex(number) + 1;
            }
        }
        private void OnEnable() => Refresh();

        private void OnValidate()
        {
            currentLevelNumber = Mathf.Max(1, currentLevelNumber);
        }

        public void Configure(LevelsSettings levelSettings)
        {
            levels = levelSettings;
            Refresh();
        }

        public void ShowLevel(int levelNumber)
        {
            currentLevelNumber = Mathf.Max(1, levelNumber);
            Refresh();
        }

        private void LateUpdate() => Refresh();

        public void PreviewTheme(int themeNumber)
        {
            previewThemeNumber = Mathf.Max(1, themeNumber);
            Refresh();
        }

        private void Refresh()
        {
            if (body == null) body = GetComponent<SpriteRenderer>();
            if (body == null) return;
            var level = levels != null ? levels.GetLevel(DisplayedThemeNumber) : null;
            // Ground placement belongs to the scene; the separate background visual covers the camera.
            ApplySprite(body, level != null ? level.Background : null);
            ApplySprite(ground, level != null ? level.Ground : null);
            FitBackground();
        }

        private void FitBackground()
        {
            if (viewCamera == null || body.sprite == null || !viewCamera.orthographic) return;
            float distance = Vector3.Dot(body.transform.position - viewCamera.transform.position, viewCamera.transform.forward);
            distance = Mathf.Max(viewCamera.nearClipPlane + 0.01f, distance);
            var center = viewCamera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, distance));
            body.transform.SetPositionAndRotation(center, viewCamera.transform.rotation);
            var size = body.sprite.bounds.size;
            float height = viewCamera.orthographicSize * 2f;
            float scale = Mathf.Max(height * viewCamera.aspect / Mathf.Max(0.001f, size.x), height / Mathf.Max(0.001f, size.y));
            body.transform.localScale = Vector3.one;
            var inheritedScale = body.transform.lossyScale;
            body.transform.localScale = new Vector3(scale / Mathf.Max(0.001f, Mathf.Abs(inheritedScale.x)), scale / Mathf.Max(0.001f, Mathf.Abs(inheritedScale.y)), 1f);
            body.transform.position -= body.transform.TransformVector(body.sprite.bounds.center);
        }

        private static void ApplySprite(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer == null) return;
            if (renderer.sprite != sprite) renderer.sprite = sprite;
            renderer.enabled = sprite != null;
        }
    }
}

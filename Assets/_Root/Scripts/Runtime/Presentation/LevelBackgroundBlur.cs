using LeTai.Asset.TranslucentImage;
using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    [ExecuteAlways]
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class LevelBackgroundBlur : MonoBehaviour
    {
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Camera backgroundCamera;
        [SerializeField] private RawImage blurImage;
        [SerializeField] private TranslucentImageSource blurSource;
        [SerializeField] private SpriteRenderer background;
        private TranslucentImageSource connectedSource;

        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (gameplayCamera == null || backgroundCamera == null || blurImage == null) return;
            if (connectedSource != blurSource)
            {
                DisconnectSource();
                connectedSource = blurSource;
                if (connectedSource != null) connectedSource.blurredScreenChanged += RefreshTexture;
            }
            // Only the capture camera and blur presentation follow the viewport.
            // The authored background and ground transforms are never touched.
            backgroundCamera.rect = gameplayCamera.rect;
            backgroundCamera.orthographic = gameplayCamera.orthographic;
            backgroundCamera.orthographicSize = gameplayCamera.orthographicSize;
            backgroundCamera.aspect = gameplayCamera.aspect;
            backgroundCamera.nearClipPlane = gameplayCamera.nearClipPlane;
            backgroundCamera.farClipPlane = gameplayCamera.farClipPlane;
            backgroundCamera.backgroundColor = gameplayCamera.backgroundColor;
            backgroundCamera.depth = gameplayCamera.depth - 1f;

            if (blurImage.canvas == null) return;
            var canvasRect = (RectTransform)blurImage.canvas.transform;
            if (background != null)
            {
                float distance = Vector3.Dot(background.transform.position - gameplayCamera.transform.position, gameplayCamera.transform.forward);
                canvasRect.localPosition = Vector3.forward * Mathf.Max(gameplayCamera.nearClipPlane + 0.01f, distance - 0.01f);
            }
            float height = gameplayCamera.orthographicSize * 2f;
            canvasRect.sizeDelta = new Vector2(height * gameplayCamera.aspect, height);
            RefreshTexture();
        }

        private void RefreshTexture()
        {
            if (blurImage == null) return;
            blurImage.texture = blurSource != null ? blurSource.BlurredScreen : null;
            blurImage.enabled = blurSource != null && blurSource.isActiveAndEnabled && blurSource.BlurConfig != null && blurImage.texture != null;
        }

        private void DisconnectSource()
        {
            if (connectedSource != null) connectedSource.blurredScreenChanged -= RefreshTexture;
            connectedSource = null;
        }

        private void OnDisable()
        {
            DisconnectSource();
            if (blurImage != null) blurImage.enabled = false;
        }
    }
}

using UnityEngine;

namespace MergeBlast
{
    [ExecuteAlways]
    [DefaultExecutionOrder(500)]
    [DisallowMultipleComponent]
    public sealed class GameplayCameraRig : MonoBehaviour
    {
        [SerializeField] private GameplayCameraSettings settings;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Transform shakeRoot;
        [SerializeField] private BattleFeedback feedback;
        public Camera Camera => gameplayCamera;

        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (settings == null || gameplayCamera == null) return;
            gameplayCamera.orthographic = true;
            gameplayCamera.orthographicSize = Mathf.Max(0.1f, settings.OrthographicSize);
            gameplayCamera.nearClipPlane = Mathf.Max(0.01f, settings.NearClipPlane);
            gameplayCamera.farClipPlane = Mathf.Max(gameplayCamera.nearClipPlane + 0.01f, settings.FarClipPlane);
            gameplayCamera.backgroundColor = settings.BackgroundColor;
            if (Screen.width > 0 && Screen.height > 0)
            {
                var viewport = settings.GetViewport(Screen.width, Screen.height, Screen.safeArea);
                gameplayCamera.rect = viewport;
                gameplayCamera.aspect = viewport.width * Screen.width / (viewport.height * Screen.height);
            }
            // Camera Root and the Camera's own transform belong to the scene/user.
            // Only this dedicated intermediate transform receives a transient shake offset.
            if (shakeRoot != null)
            {
                var offset = Application.IsPlaying(gameObject) && settings.ShakeEnabled && feedback != null
                    ? feedback.CameraOffset * settings.ShakeMultiplier : Vector2.zero;
                shakeRoot.localPosition = new Vector3(offset.x, offset.y, 0f);
            }
        }

        private void OnDisable()
        {
            if (shakeRoot != null) shakeRoot.localPosition = Vector3.zero;
        }
    }
}

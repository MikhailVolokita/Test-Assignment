using UnityEngine;

namespace MergeBlast
{
    public sealed class WindowFactory : MonoBehaviour
    {
        [SerializeField] private Transform windowRoot;

        public T GetOrCreate<T>(string resourceName) where T : MonoBehaviour
        {
            var root = windowRoot != null ? windowRoot : transform;
            foreach (var existing in root.GetComponentsInChildren<T>(true))
                if (existing.name == resourceName) return existing;
            var prefab = Resources.Load<GameObject>("Windows/" + resourceName);
            if (prefab == null) throw new System.InvalidOperationException("Missing window: Resources/Windows/" + resourceName);
            var instance = Instantiate(prefab, root, false);
            instance.name = resourceName;
            var window = instance.GetComponent<T>();
            if (window != null) return window;
            Destroy(instance);
            throw new System.InvalidOperationException("Window has no " + typeof(T).Name + ": " + resourceName);
        }
    }
}

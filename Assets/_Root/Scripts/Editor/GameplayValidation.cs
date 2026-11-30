using UnityEditor;
using UnityEngine;

namespace MergeBlast.Editor
{
    public static class GameplayValidation
    {
        [MenuItem("Tools/Merge Blast/Validate Gameplay", false, 20)]
        public static void Validate()
        {
            var battle = AssetDatabase.LoadAssetAtPath<BattleSettings>(GameplayProjectSetup.SettingsPath + "/BattleSettings.asset");
            var cannon = AssetDatabase.LoadAssetAtPath<CannonSettings>(GameplayProjectSetup.SettingsPath + "/CannonSettings.asset");
            var projectile = AssetDatabase.LoadAssetAtPath<ProjectileSettings>(GameplayProjectSetup.SettingsPath + "/ProjectileSettings.asset");
            if (battle == null) throw new System.InvalidOperationException("Create the Gameplay Scene first.");
            string error = battle.GetValidationError(cannon, projectile);
            if (error != null) throw new System.InvalidOperationException(error);
            Debug.Log(BattleSimulationChecks.Run());
        }

        [MenuItem("Tools/Merge Blast/Slow Motion (Play Mode)", false, 30)]
        public static void ToggleSlowMotion()
        {
            if (!EditorApplication.isPlaying) return;
            Time.timeScale = Time.timeScale < 0.99f ? 1f : 0.1f;
            Debug.Log("Merge Blast playtest time scale: " + Time.timeScale);
        }

        [MenuItem("Tools/Merge Blast/Slow Motion (Play Mode)", true)]
        private static bool CanSlowMotion() => EditorApplication.isPlaying;
    }
}

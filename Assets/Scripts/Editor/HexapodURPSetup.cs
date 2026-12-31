#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HexapodRobot.Editor
{
    /// <summary>
    /// Automatically creates and assigns a Universal Render Pipeline (URP) asset
    /// if the project is still on the deprecated Built-in Render Pipeline.
    /// </summary>
    [InitializeOnLoad]
    public static class HexapodURPSetup
    {
        private const string SettingsDir = "Assets/Settings";
        private const string RendererPath = "Assets/Settings/HexapodURPRenderer.asset";
        private const string PipelinePath = "Assets/Settings/HexapodURPAsset.asset";

        static HexapodURPSetup()
        {
            EditorApplication.delayCall += EnsureURPConfigured;
        }

        [MenuItem("Hexapod/Configure URP Pipeline")]
        public static void EnsureURPConfigured()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
                return;

            if (!Directory.Exists(SettingsDir))
                Directory.CreateDirectory(SettingsDir);

            UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (urpAsset == null)
            {
                UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, RendererPath);
                }

                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, PipelinePath);
                AssetDatabase.SaveAssets();
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;

            AssetDatabase.SaveAssets();
            Debug.Log("[Hexapod] Configured Universal Render Pipeline (URP) as the active render pipeline.");
        }
    }
}
#endif

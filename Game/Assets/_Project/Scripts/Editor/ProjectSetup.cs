using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cinema.Editor
{
    /// <summary>Batch: tools/unity.ps1 -Method Cinema.Editor.ProjectSetup.Run</summary>
    public static class ProjectSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string RendererPath = SettingsFolder + "/CinemaRenderer.asset";
        private const string PipelinePath = SettingsFolder + "/CinemaPipeline.asset";
        private const int InputSystemOnly = 1;

        public static void Run()
        {
            Directory.CreateDirectory(SettingsFolder);
            UniversalRenderPipelineAsset pipeline = LoadOrCreatePipeline();
            pipeline.shadowDistance = 25;
            pipeline.shadowCascadeCount = 4;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            AssignPipelineToEveryQualityLevel(pipeline);

            PlayerSettings.companyName = "Cinema Simulator";
            PlayerSettings.productName = "Cinema Simulator";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            UseInputSystemOnly();

            AssetDatabase.SaveAssets();
            Debug.Log("[Cinema] Project settings applied.");
        }

        private static UniversalRenderPipelineAsset LoadOrCreatePipeline()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (existing != null)
                return existing;

            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);
            ResourceReloader.TryReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
            UniversalRenderPipelineAsset pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            return pipeline;
        }

        private static void AssignPipelineToEveryQualityLevel(RenderPipelineAsset pipeline)
        {
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        private static void UseInputSystemOnly()
        {
            Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("activeInputHandler").intValue = InputSystemOnly;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

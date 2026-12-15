using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Cinema.Editor
{
    /// <summary>Project-level settings the greybox needs: layers, NavMesh agent size and the scene list.</summary>
    internal static class GreyboxProject
    {
        public const string ScenePath = "Assets/_Project/Scenes/Cinema.unity";
        private const float AgentRadius = 0.3f;
        private const float AgentHeight = 1.8f;
        private const float AgentClimb = 0.4f;

        public static void Apply()
        {
            EnsureLayers();
            EnsureAgentSettings();
            EnsureRenderer();
            // 24 skinned customers: skin on the GPU, four bones per vertex.
            PlayerSettings.gpuSkinning = true;
            QualitySettings.skinWeights = SkinWeights.FourBones;
            AssetDatabase.SaveAssets();
        }

        public static void RegisterScene()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Forward+ so no light drops out per object, and shadows for additional lights (only the flashlight casts them).</summary>
        private static void EnsureRenderer()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/_Project/Settings/CinemaRenderer.asset");
            renderer.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(renderer);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/_Project/Settings/CinemaPipeline.asset");
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            so.FindProperty("m_AnyShadowsSupported").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        private static void EnsureLayers()
        {
            Object manager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var so = new SerializedObject(manager);
            SerializedProperty layers = so.FindProperty("layers");
            SetLayer(layers, 8, "Tool");
            SetLayer(layers, 9, "Customer");
            SetLayer(layers, 10, "Player");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(index);
            if (slot.stringValue != name) slot.stringValue = name;
        }

        private static void EnsureAgentSettings()
        {
            Object areas = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0];
            var so = new SerializedObject(areas);
            SerializedProperty agent = so.FindProperty("m_Settings").GetArrayElementAtIndex(0);
            agent.FindPropertyRelative("agentRadius").floatValue = AgentRadius;
            agent.FindPropertyRelative("agentHeight").floatValue = AgentHeight;
            agent.FindPropertyRelative("agentClimb").floatValue = AgentClimb;
            so.ApplyModifiedPropertiesWithoutUndo();
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            Debug.Log($"[Cinema] NavMesh agent radius {settings.agentRadius} height {settings.agentHeight} climb {settings.agentClimb}");
        }
    }
}

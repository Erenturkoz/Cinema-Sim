using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Cinema.Editor
{
    /// <summary>Materials and the animator controller made from the delivered models. Safe to run twice; assets keep their GUIDs.</summary>
    public static class CinemaModelAssets
    {
        private const string MaterialFolder = "Assets/_Project/Materials";
        public const string ControllerPath = VisualImporter.Root + "/Customer/CustomerAnimator.controller";
        public static readonly string[] Looks = { "A", "B", "C", "D", "E" };

        /// <summary>One shared material for every prop.</summary>
        public static Material Props() => TextureMaterial("M_CinemaProps", VisualImporter.Root + "/Props/CinemaProps.png");

        /// <summary>One material per customer look, never an instance per customer.</summary>
        public static Material[] CustomerLooks() =>
            Looks.Select(l => TextureMaterial("M_Customer_" + l, $"{VisualImporter.Root}/Customer/Customer_{l}.png")).ToArray();

        private static Material TextureMaterial(string name, string texturePath)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) return null;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                System.IO.Directory.CreateDirectory(MaterialFolder);
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.2f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// One state per clip, named like the clip. The game code cross-fades between them (CustomerVisual),
        /// so there are no transitions to keep in step. A missing clip plays Idle instead.
        /// </summary>
        public static AnimatorController Controller()
        {
            string fbx = VisualImporter.Root + "/Customer/Customer.fbx";
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            if (clips.Length == 0) return null;

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState old in machine.states.ToArray()) machine.RemoveState(old.state);

            AnimationClip idle = clips.FirstOrDefault(c => c.name == "Idle");
            foreach (string name in VisualImporter.CustomerClips)
            {
                AnimationClip clip = clips.FirstOrDefault(c => c.name == name) ?? idle;
                if (clip == null) continue;
                AnimatorState state = machine.AddState(name);
                state.motion = clip;
                state.writeDefaultValues = true;
                if (name == "Idle") machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}

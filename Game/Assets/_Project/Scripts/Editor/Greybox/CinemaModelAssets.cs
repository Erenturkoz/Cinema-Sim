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
        public static readonly string[] Looks = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J" };

        /// <summary>One shared material for every prop.</summary>
        public static Material Props() => TextureMaterial("M_CinemaProps", VisualImporter.Root + "/Props/CinemaProps.png");

        public static Material Poster(string film) => TextureMaterial("M_Poster_" + film,
            VisualImporter.Root + "/Props/Poster_" + film + ".png");

        public static Material Sign()
        {
            Material material = TextureMaterial("M_CinemaSign", VisualImporter.Root + "/Props/CinemaProps.png");
            if (material == null) return null;
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", material.GetTexture("_BaseMap"));
            material.SetColor("_EmissionColor", Color.white * .8f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>One material per customer look, never an instance per customer.</summary>
        public static Material[] CustomerLooks() =>
            Looks.Select(l => TextureMaterial("M_Customer_" + l, $"{VisualImporter.Root}/Customer/Customer_{l}.png")).ToArray();

        /// <summary>The thin hall wall lights glow: the shared palette texture is also the emission map, white times 1.5.</summary>
        public static Material WallLight()
        {
            Material material = TextureMaterial("M_HallWallLight", VisualImporter.Root + "/Props/CinemaProps.png");
            if (material == null) return null;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(VisualImporter.Root + "/Props/CinemaProps.png");
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", texture);
            material.SetColor("_EmissionColor", Color.white * 1.5f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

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
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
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
        public static AnimatorController Controller(string[] stateNames = null, string controllerPath = ControllerPath, string modelName = "Customer")
        {
            string fbx = VisualImporter.ProjectPath(VisualImporter.Find(modelName));
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            if (clips.Length == 0) return null;

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState old in machine.states.ToArray()) machine.RemoveState(old.state);

            AnimationClip idle = clips.FirstOrDefault(c => c.name == "Idle");
            foreach (string name in stateNames ?? VisualImporter.CustomerClips)
            {
                AnimationClip clip = clips.FirstOrDefault(c => c.name == name) ?? idle;
                if (clip == null) continue;
                AnimatorState state = machine.AddState(name);
                state.motion = clip;
                state.writeDefaultValues = false;
                if (name == "Idle" || name == "Empty") machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}

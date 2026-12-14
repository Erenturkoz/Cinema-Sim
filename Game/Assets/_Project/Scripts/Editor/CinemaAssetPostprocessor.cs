using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Cinema.Editor
{
    /// <summary>
    /// Import rules for everything under Art/CinemaAssets (from the Blender session's CinemaAssetPostprocessor, plus textures
    /// and skinning settings). The customer is Humanoid with an explicit bone map: Unity's auto-mapping skips Chest and Shoulders.
    /// </summary>
    public class CinemaAssetPostprocessor : AssetPostprocessor
    {
        private static readonly string[] Looping = { "Idle", "Walk", "SitIdle", "Eat", "PhoneSit", "Angry", "Sneak" };

        private static readonly string[] Bones =
        {
            "Hips", "Spine", "Chest", "Neck", "Head",
            "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
            "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
            "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes"
        };

        public override uint GetVersion() => 2;      // bump to reimport everything when a rule above changes

        private bool InScope => assetPath.Contains("/CinemaAssets/");
        private string FileName => System.IO.Path.GetFileNameWithoutExtension(assetPath);
        private bool IsHumanoid => VisualImporter.Find(FileName)?.Humanoid == true;

        private void OnPreprocessModel()
        {
            if (!InScope) return;
            var m = (ModelImporter)assetImporter;
            m.globalScale = 1f;
            m.useFileScale = true;
            m.importCameras = m.importLights = false;
            m.importBlendShapes = false;
            m.importVisibility = false;
            m.importConstraints = false;
            m.isReadable = FileName == "FilmSurface";       // the orientation test reads the two triangles of the film surface
            m.generateSecondaryUV = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importAnimation = IsHumanoid;
            m.animationType = IsHumanoid ? ModelImporterAnimationType.Human : ModelImporterAnimationType.None;
            // Four bones per vertex is plenty for a low-poly body and keeps 24 skinned customers cheap on the GPU.
            m.skinWeights = ModelImporterSkinWeights.Custom;
            m.maxBonesPerVertex = 4;
            m.minBoneWeight = 0.01f;
            if (!IsHumanoid) return;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            // The hand slots must stay in the hierarchy, so the skeleton is never optimised away.
            m.optimizeGameObjects = false;
            HumanDescription d = m.humanDescription;
            d.human = Bones.Select(b => new HumanBone
            {
                humanName = b, boneName = b, limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
            d.skeleton = new SkeletonBone[0];                   // rebuilt from the FBX on every import
            m.humanDescription = d;
        }

        private void OnPreprocessAnimation()
        {
            if (!InScope || !IsHumanoid) return;
            var m = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = m.defaultClipAnimations;
            foreach (ModelImporterClipAnimation c in clips)
            {
                c.name = c.takeName.Split('|').Last();          // "Customer|Idle" -> "Idle"
                c.loopTime = Looping.Contains(c.name);
                // In-place clips: the game code moves the character.
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
            }
            m.clipAnimations = clips;
        }

        private void OnPreprocessTexture()
        {
            if (!InScope) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.alphaSource = TextureImporterAlphaSource.None;
            t.mipmapEnabled = true;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = 1024;
            t.npotScale = TextureImporterNPOTScale.None;
            // Palette textures are tiny; uncompressed keeps the flat colours exact.
            t.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}

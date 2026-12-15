using System.Linq;
using Cinema.Editor;
using Cinema.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cinema.Tests.EditMode
{
    public class FoyerAssetTests
    {
        [Test]
        public void PaletteMaterials_UseWholeRenewedTexture_NoPixelSizeOrColorLookup()
        {
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(VisualImporter.Root + "/Props/CinemaProps.png");
            Assert.IsNotNull(palette);
            foreach (Material mat in new[] { CinemaModelAssets.Props(), CinemaModelAssets.Sign(), CinemaModelAssets.WallLight() })
            {
                Assert.AreSame(palette, mat.GetTexture("_BaseMap"));
                Assert.AreEqual(Vector2.one, mat.GetTextureScale("_BaseMap"));
                Assert.AreEqual(Vector2.zero, mat.GetTextureOffset("_BaseMap"));
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(palette));
            Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.GreaterOrEqual(importer.maxTextureSize, Mathf.Max(palette.width, palette.height));
        }

        [Test]
        public void ArmsScreenshot_UsesActualPlayerCamera_75Degrees_FullHd_AndItsRenderer()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Cinema.unity", OpenSceneMode.Single);
            var player = Object.FindFirstObjectByType<PlayerController>();
            Camera expected = player.GetComponentInChildren<Camera>();
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            Camera camera = ScreenshotTool.DeliveryPlayerCamera();
            Assert.AreSame(expected, camera);
            Assert.AreEqual(75, camera.fieldOfView);
            Assert.AreEqual(.05f, camera.nearClipPlane, .001f);
            Assert.AreEqual(0, camera.cullingMask & (1 << GameLayers.PlayerArmsIndex));
            var rig = player.GetComponent<PlayerArmsCamera>();
            Assert.IsNotNull(rig);
            Assert.AreEqual(1 << GameLayers.PlayerArmsIndex, rig.ArmsCamera.cullingMask);
            CollectionAssert.AreEquivalent(cameras, Object.FindObjectsByType<Camera>(FindObjectsSortMode.None));
            Assert.IsNotNull(player.GetComponent<PlayerArms>().Animator);
            Assert.AreEqual(new Vector2Int(1920, 1080), ScreenshotTool.DeliveryResolution);
            System.Action capture = ScreenshotTool.CaptureDelivery;
            Assert.IsNotNull(capture);
        }

        [Test]
        public void DoorLining_CoversBareThickness_MatchesFrameWood_WithoutCollisionOrNarrowOpening()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Cinema.unity", OpenSceneMode.Single);
            Transform lining = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(t => t.name == "DoorLining");
            Assert.IsEmpty(lining.GetComponentsInChildren<Collider>());
            var parts = lining.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(3, parts.Length);
            var frame = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Single(t => t.name == "DoorFrame" && t.parent.name == "Visual");
            foreach (var part in parts)
            {
                Assert.AreSame(frame.GetComponentInChildren<Renderer>().sharedMaterial, part.sharedMaterial);
                Assert.IsTrue(part.gameObject.isStatic);
                Assert.AreEqual(LayerMask.NameToLayer("Ignore Raycast"), part.gameObject.layer);
                Assert.AreEqual(1, part.GetComponent<MeshFilter>().sharedMesh.uv.Distinct().Count(), "sampled frame wood UV");
                Assert.GreaterOrEqual(part.bounds.size.z, .299f, "covers the complete .30 m wall thickness");
            }
            var left = parts.Single(r => r.name == "LeftJamb");
            var right = parts.Single(r => r.name == "RightJamb");
            Assert.GreaterOrEqual(right.bounds.min.x - left.bounds.max.x, 1.15f);
        }

        [Test]
        public void Renderer_RemovesLegacyArmsPass_AndMakesLayerAvailableForOverlayDepth()
        {
            var asset = AssetDatabase.LoadAssetAtPath<Object>("Assets/_Project/Settings/CinemaRenderer.asset");
            var data = new SerializedObject(asset);
            var features = data.FindProperty("m_RendererFeatures");
            Assert.AreEqual(features.arraySize, data.FindProperty("m_RendererFeatureMap").arraySize);
            Assert.IsFalse(AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset)).Any(o => o.name == "PlayerArms"),
                "legacy renderer feature subasset is removed too");
            for (int i = 0; i < features.arraySize; i++)
            {
                var feature = features.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsTrue(feature == null || feature.name != "PlayerArms");
            }
            Assert.AreNotEqual(0, data.FindProperty("m_OpaqueLayerMask").intValue & (1 << GameLayers.PlayerArmsIndex));
            Assert.AreNotEqual(0, data.FindProperty("m_TransparentLayerMask").intValue & (1 << GameLayers.PlayerArmsIndex));
        }

        [Test]
        public void CaptureSkin_SameEditorFrame_DifferentClipsProduceDifferentBakedGeometry()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Cinema.unity", OpenSceneMode.Single);
            var animator = Object.FindFirstObjectByType<PlayerArms>().Animator;
            var skin = animator.GetComponentInChildren<SkinnedMeshRenderer>();
            Vector3[] previous = null;
            foreach (string clip in new[] { "HoldFlashlight", "HoldMop", "HoldRepairKit", "HoldBucket", "Repair" })
            {
                animator.Rebind();
                animator.Play(clip, 0, .35f);
                animator.Update(0);
                using (ScreenshotTool.BakeArmsForCapture(animator))
                {
                    Assert.IsFalse(skin.enabled);
                    var baked = animator.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "BakedArmsPose");
                    Vector3[] vertices = baked.sharedMesh.vertices;
                    if (previous != null)
                        Assert.Greater(vertices.Zip(previous, Vector3.Distance).Max(), .02f, clip + " must not reuse the prior pose");
                    previous = vertices;
                }
                Assert.IsTrue(skin.enabled);
                Assert.IsFalse(animator.GetComponentsInChildren<MeshFilter>().Any(f => f.name == "BakedArmsPose"));
            }
        }
    }
}

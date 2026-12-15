using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class ArmsRenderingTests : PlayTestBase
    {
        /// <summary>The arms camera copies its base camera's target; let go of the texture before freeing it.</summary>
        private static void Detach(RenderTexture texture)
        {
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (camera.targetTexture == texture) camera.targetTexture = null;
        }

        [UnityTest]
        public IEnumerator DroppingBetweenRenders_RestoresWorldRendererVisibility()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            var mop = Tool(ToolType.Mop);
            Assert.IsTrue(hand.TryTake(mop));
            foreach (var renderer in mop.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = true;
            mop.ReturnHome();
            Assert.IsTrue(mop.GetComponentsInChildren<Renderer>(true).All(r => !r.forceRenderingOff));
            Assert.AreEqual(GameLayers.ToolIndex, mop.gameObject.layer);
        }

        [UnityTest]
        public IEnumerator OverlayClearsDepth_FollowsViewChanges_AndOnlyItCanSeeArms()
        {
            yield return LoadCinema();
            var rig = Object.FindFirstObjectByType<PlayerArmsCamera>();
            Assert.IsNotNull(rig);
            var view = rig.WorldCamera;
            var overlay = rig.ArmsCamera;
            var data = overlay.GetUniversalAdditionalCameraData();
            Assert.AreEqual(CameraRenderType.Overlay, data.renderType);
            Assert.IsTrue(data.clearDepth);
            Assert.AreEqual(1 << GameLayers.PlayerArmsIndex, overlay.cullingMask);
            Assert.AreEqual(0, view.cullingMask & overlay.cullingMask);
            CollectionAssert.Contains(view.GetUniversalAdditionalCameraData().cameraStack, overlay);
            Assert.AreEqual(1, view.transform.root.GetComponentsInChildren<AudioListener>().Length);
            Assert.IsNull(overlay.GetComponent<AudioListener>());
            view.fieldOfView = 61;
            view.nearClipPlane = .08f;
            view.transform.SetPositionAndRotation(new Vector3(8, 1.8f, 10), Quaternion.Euler(12, 100, 0));
            rig.Synchronize();
            Assert.AreEqual(view.fieldOfView, overlay.fieldOfView);
            Assert.AreEqual(view.nearClipPlane, overlay.nearClipPlane);
            Assert.Less(Vector3.Distance(view.transform.position, overlay.transform.position), .0001f);
            Assert.Less(Quaternion.Angle(view.transform.rotation, overlay.transform.rotation), .0001f);

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Debug.Log("[Cinema] Camera render visibility assertions need a graphics device; structural overlay assertions completed.");
                yield break;
            }
            var skin = view.GetComponentInParent<PlayerArms>().Animator.GetComponentInChildren<SkinnedMeshRenderer>();
            var observed = new List<bool>();
            var texture = new RenderTexture(256, 144, 24);
            var other = new GameObject("OtherArmsTestCamera").AddComponent<Camera>();
            other.CopyFrom(view);
            other.cullingMask |= 1 << GameLayers.PlayerArmsIndex;
            void Observe(ScriptableRenderContext context, Camera camera)
            {
                if (camera == view || camera == overlay || camera == other)
                    observed.Add(skin.forceRenderingOff == (camera != overlay));
            }
            RenderPipelineManager.beginCameraRendering += Observe;
            try
            {
                RenderPipeline.SubmitRenderRequest(view, new RenderPipeline.StandardRequest { destination = texture });
                RenderPipeline.SubmitRenderRequest(other, new RenderPipeline.StandardRequest { destination = texture });
                Assert.GreaterOrEqual(observed.Count, 3, "base, overlay, other cameras actually rendered");
                Assert.IsTrue(observed.All(v => v), "BeforeCamera only exposes arms to their overlay");
                Assert.IsTrue(skin.forceRenderingOff, "AfterCamera hides arms again");
            }
            finally
            {
                RenderPipelineManager.beginCameraRendering -= Observe;
                texture.Release();
                Object.Destroy(texture);
                Object.Destroy(other.gameObject);
            }
        }

        private static Vector3[] Bake(SkinnedMeshRenderer skin)
        {
            var mesh = new Mesh();
            try
            {
                skin.BakeMesh(mesh);
                return mesh.vertices.Select(skin.transform.TransformPoint).ToArray();
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [UnityTest]
        public IEnumerator OverlayDepth_ArmsCoverNearWorld_ButNearHeldSurfaceOccludesFarHeldSurface()
        {
            yield return LoadCinema();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Depth pixel regression requires a graphics device; run this class with graphics enabled.");
                yield break;
            }
            var rig = Object.FindFirstObjectByType<PlayerArmsCamera>();
            var camera = rig.WorldCamera;
            camera.transform.SetPositionAndRotation(new Vector3(24, 2, 12), Quaternion.identity);
            rig.Synchronize();
            var ui = GameObject.Find("UI");
            if (ui != null) ui.SetActive(false);
            var spawned = new List<GameObject>();
            var materials = new List<Material>();
            var target = new RenderTexture(128, 128, 24);
            var readback = new Texture2D(128, 128, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                void Block(float distance, Color color, int layer)
                {
                    var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    spawned.Add(block);
                    block.layer = layer;
                    block.transform.position = camera.transform.position + Vector3.forward * distance;
                    block.transform.localScale = Vector3.one * .12f;
                    var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    materials.Add(material);
                    material.SetColor("_BaseColor", color);
                    block.GetComponent<Renderer>().sharedMaterial = material;
                }
                Block(.4f, Color.blue, 0); // world depth must not cut through held geometry
                Block(.7f, Color.green, GameLayers.PlayerArmsIndex);
                Block(.9f, Color.red, GameLayers.PlayerArmsIndex); // far side/fill must not overpaint the front wall
                RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                readback.Apply();
                Color center = readback.GetPixel(64, 64);
                Assert.Greater(center.g, .6f);
                Assert.Less(center.r, .2f, "normal hand/item depth hides the farther red surface");
                Assert.Less(center.b, .2f, "overlay clears the nearer blue world depth");
            }
            finally
            {
                RenderTexture.active = previous;
                foreach (var go in spawned) Object.DestroyImmediate(go);
                foreach (var material in materials) Object.DestroyImmediate(material);
                Detach(target);
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(readback);
                if (ui != null) ui.SetActive(true);
            }
        }

        // Track a rigid patch in the middle of each palm, excluding wrist, finger blends and thumb.
        private static int[] PalmPatch(SkinnedMeshRenderer skin, Vector3[] vertices, string side)
        {
            var hand = skin.bones.Single(b => b.name == side + "Hand");
            var finger = skin.bones.Single(b => b.name == side + "Fingers1");
            var thumb = skin.bones.Single(b => b.name == side + "Thumb");
            Vector3 axis = (finger.position - hand.position).normalized;
            var patch = Enumerable.Range(0, vertices.Length).Where(i =>
            {
                Vector3 v = vertices[i] - hand.position;
                float along = Vector3.Dot(v, axis);
                return along > .02f && along < .06f && (v - axis * along).magnitude < .045f &&
                    Vector3.Distance(vertices[i], thumb.position) > .04f;
            }).ToArray();
            Assert.GreaterOrEqual(patch.Length, 4, side + " palm patch is not empty");
            return patch;
        }

        [UnityTest]
        public IEnumerator EveryClip_BakeMeshMovesWithBothHands_InRealPlayerLoop()
        {
            yield return LoadCinema();
            var arms = Object.FindFirstObjectByType<PlayerArms>();
            var animator = arms.Animator;
            // Isolate clip evaluation from interaction selection, while retaining real PlayMode Animator/skinning frames.
            arms.enabled = false;
            var skin = animator.GetComponentInChildren<SkinnedMeshRenderer>();
            bool originalRecalculation = skin.forceMatrixRecalculationPerRender;
            skin.forceMatrixRecalculationPerRender = false; // diagnose the original delivery's setting, not just the mitigation
            animator.Play("Empty", 0, .18f);
            animator.Update(0);
            animator.speed = 0;
            yield return null; yield return null;
            Vector3[] baseline = Bake(skin);
            string[] sides = { "Left", "Right" };
            int[][] patches = sides.Select(s => PalmPatch(skin, baseline, s)).ToArray();
            Transform[] hands = sides.Select(s => skin.bones.Single(b => b.name == s + "Hand")).ToArray();
            Vector3[][] handLocal = patches.Select((p, h) => p.Select(i => hands[h].InverseTransformPoint(baseline[i])).ToArray()).ToArray();
            string[] clips = { "Empty", "HoldFlashlight", "HoldMop", "HoldRepairKit", "HoldBucket", "PourBucket", "MopUse", "Repair", "GiveBucket", "Interact" };
            try
            {
                foreach (string clip in clips)
                {
                    Vector3[] first = null;
                    Vector3[] firstWrists = null;
                    foreach (float time in new[] { .18f, .58f })
                    {
                        animator.Play(clip, 0, time);
                        animator.Update(0);
                        yield return null; yield return null;
                        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(clip), clip);
                        Vector3[] vertices = Bake(skin);
                        for (int h = 0; h < 2; h++)
                        for (int j = 0; j < patches[h].Length; j++)
                            Assert.Less(Vector3.Distance(vertices[patches[h][j]], hands[h].TransformPoint(handLocal[h][j])), .004f,
                                $"{clip}/{sides[h]}: baked skin must follow bones, not stay in the flashlight pose");
                        if (clip != "Empty")
                            Assert.Greater(vertices.Zip(baseline, Vector3.Distance).Max(), .02f, clip + " differs from Empty mesh");
                        if (first != null && hands.Zip(firstWrists, (h, p) => Vector3.Distance(h.position, p)).Max() > .001f)
                            Assert.Greater(vertices.Zip(first, Vector3.Distance).Max(), .0001f, clip + " animates across real frames");
                        first = vertices;
                        firstWrists = hands.Select(h => h.position).ToArray();
                    }
                    Debug.Log("[Cinema] Runtime BakeMesh follows both hands: " + clip);
                }
            }
            finally { skin.forceMatrixRecalculationPerRender = originalRecalculation; animator.speed = 1; arms.enabled = true; }
        }

        [UnityTest]
        public IEnumerator RuntimeGpuVsBakeMesh_ClassifiesCaptureOnlyOrRuntimeStaleness()
        {
            yield return LoadCinema();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Runtime GPU/CPU pose classification requires graphics; CPU BakeMesh and grip tests still run without graphics.");
                yield break;
            }
            var arms = Object.FindFirstObjectByType<PlayerArms>();
            var rig = arms.GetComponent<PlayerArmsCamera>();
            var camera = rig.WorldCamera;
            var skin = arms.Animator.GetComponentInChildren<SkinnedMeshRenderer>();
            bool originalRecalculation = skin.forceMatrixRecalculationPerRender;
            var originalMaterials = skin.sharedMaterials;
            var white = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            white.SetColor("_BaseColor", Color.white);
            var target = new RenderTexture(320, 180, 24);
            var readback = new Texture2D(320, 180, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var ui = GameObject.Find("UI");
            if (ui != null) ui.SetActive(false);
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = 75;
            camera.aspect = 16f / 9;
            arms.enabled = false;
            skin.sharedMaterial = white;
            bool runtimeWasStale = false;
            Color32[] Render()
            {
                rig.Synchronize();
                RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
                readback.Apply();
                return readback.GetPixels32();
            }
            float Difference(Color32[] a, Color32[] b)
            {
                int foreground = 0, mismatch = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    if (Mathf.Max(a[i].r, b[i].r) < 32) continue;
                    foreground++;
                    if (Mathf.Abs(a[i].r - b[i].r) > 40) mismatch++;
                }
                return foreground == 0 ? 0 : (float)mismatch / foreground;
            }
            try
            {
                foreach (string clip in new[] { "Empty", "HoldFlashlight", "HoldMop", "HoldRepairKit", "HoldBucket", "PourBucket", "MopUse", "Repair", "GiveBucket", "Interact" })
                {
                    skin.forceMatrixRecalculationPerRender = false;
                    arms.Animator.Play(clip, 0, .35f);
                    arms.Animator.Update(0);
                    arms.Animator.speed = 0;
                    yield return null; yield return null; // original runtime gets real frame changes, unlike the old batch capture
                    Color32[] legacyGpu = Render();
                    var mesh = new Mesh();
                    var copy = new GameObject("CpuPoseReference");
                    Color32[] cpu;
                    try
                    {
                        skin.BakeMesh(mesh);
                        copy.transform.SetParent(skin.transform, false);
                        copy.layer = GameLayers.PlayerArmsIndex;
                        copy.AddComponent<MeshFilter>().sharedMesh = mesh;
                        copy.AddComponent<MeshRenderer>().sharedMaterial = white;
                        skin.enabled = false;
                        cpu = Render();
                        if (clip != "Empty") Assert.Greater(cpu.Count(p => p.r > 128), 100, clip + " reference has visible posed arms");
                    }
                    finally
                    {
                        skin.enabled = true;
                        Object.DestroyImmediate(copy);
                        Object.DestroyImmediate(mesh);
                    }
                    float legacyError = Difference(legacyGpu, cpu);
                    runtimeWasStale |= legacyError > .08f;
                    skin.forceMatrixRecalculationPerRender = true;
                    float fixedError = Difference(Render(), cpu);
                    Debug.Log($"[Cinema] {clip} runtime GPU vs BakeMesh silhouette: original={legacyError:F4}, recalculated={fixedError:F4}");
                    Assert.LessOrEqual(fixedError, .08f, clip + ": runtime skin must match actual CPU-baked pose");
                }
                Debug.Log(runtimeWasStale
                    ? "[Cinema] Arms diagnosis (b): original runtime GPU skin was also stale; recalculation matches BakeMesh."
                    : "[Cinema] Arms diagnosis (a): original runtime GPU matches BakeMesh across real frames; staleness was confined to the old same-frame editor capture.");
            }
            finally
            {
                skin.forceMatrixRecalculationPerRender = originalRecalculation;
                skin.sharedMaterials = originalMaterials;
                arms.Animator.speed = 1;
                arms.enabled = true;
                RenderTexture.active = previous;
                Detach(target);
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(readback);
                Object.DestroyImmediate(white);
                if (ui != null) ui.SetActive(true);
            }
        }

        [UnityTest]
        public IEnumerator HoldClips_BakedHandVerticesContactActualToolSurfaces()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            var arms = hand.GetComponent<PlayerArms>();
            var skin = arms.Animator.GetComponentInChildren<SkinnedMeshRenderer>();
            foreach (var type in new[] { ToolType.Flashlight, ToolType.Mop, ToolType.RepairKit, ToolType.Bucket })
            {
                if (type == ToolType.Bucket) Object.FindFirstObjectByType<BucketStack>().Interact(Object.FindFirstObjectByType<Interactor>());
                else Assert.IsTrue(hand.TryTake(Tool(type)));
                yield return WaitUntil(() => arms.Playing == "Hold" + type, 1, "hold " + type);
                yield return new WaitForSeconds(CinemaGame.Instance.Config.ArmsBlendSeconds + .1f);
                var probes = new List<MeshCollider>();
                try
                {
                    foreach (var filter in hand.Current.transform.Find("Visual").GetComponentsInChildren<MeshFilter>())
                    {
                        var probe = filter.gameObject.AddComponent<MeshCollider>();
                        probe.sharedMesh = filter.sharedMesh;
                        probes.Add(probe);
                    }
                    Physics.SyncTransforms();
                    Vector3[] vertices = Bake(skin);
                    foreach (string side in type == ToolType.Mop || type == ToolType.Bucket ? new[] { "Left", "Right" } : new[] { "Right" })
                    {
                        Transform palm = skin.bones.Single(b => b.name == side + "Hand");
                        var fingers = skin.bones.Single(b => b.name == side + "Fingers1");
                        Vector3 direction = (fingers.position - palm.position).normalized;
                        var distances = vertices.Where(v => Vector3.Distance(v, palm.position) < .20f &&
                                Vector3.Dot(v - palm.position, direction) > .005f)
                            .Select(v => SurfaceDistance(v, probes)).OrderBy(d => d).ToArray();
                        Assert.GreaterOrEqual(distances.Length, 8);
                        Assert.Less(distances.Take(8).Average(), .035f, type + "/" + side + " actual mesh contact within 3.5 cm");
                        Assert.Less(distances[7], .045f, "contact uses multiple baked hand vertices");
                        Debug.Log($"[Cinema] {type}/{side} baked hand surface contact: {distances.Take(8).Average():F4} m");
                    }
                    if (type == ToolType.Flashlight)
                    {
                        Light beam = hand.Current.GetComponentInChildren<Light>();
                        Assert.AreEqual(0, beam.gameObject.layer, "world camera still sees flashlight light");
                        Assert.AreEqual(CinemaGame.Instance.Config.FlashlightMeters, beam.range);
                        Assert.AreEqual(2 * CinemaGame.Instance.Config.FlashlightHalfAngle, beam.spotAngle);
                    }
                }
                finally
                {
                    foreach (var probe in probes) Object.DestroyImmediate(probe);
                    if (hand.Current != null) hand.Current.ReturnHome();
                }
                yield return null;
            }
        }

        private static float SurfaceDistance(Vector3 point, List<MeshCollider> surfaces)
        {
            float nearest = float.PositiveInfinity;
            foreach (var surface in surfaces)
            foreach (var direction in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back,
                (surface.bounds.center - point).normalized })
                if (direction.sqrMagnitude > .1f && surface.Raycast(new Ray(point - direction * .24f, direction), out var hit, .48f))
                    nearest = Mathf.Min(nearest, Vector3.Distance(point, hit.point));
            return nearest;
        }
    }
}

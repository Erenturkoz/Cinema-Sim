using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.Animations;
using Cinema.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cinema.Tests.EditMode
{
    public class VisualImporterTests
    {
        private GameObject made;
        private string tempFolder;

        private const string Scratch = VisualImporter.Root + "/_ImportTest";

        [TearDown]
        public void Cleanup()
        {
            AssetDatabase.DeleteAsset(Scratch);
            if (made != null) Object.DestroyImmediate(made);
            if (tempFolder != null && Directory.Exists(tempFolder)) Directory.Delete(tempFolder, true);
        }

        /// <summary>A cube-shaped stand-in: pivot at the base centre of a box of the given size, or shifted.</summary>
        private GameObject Box(Vector3 size, float lift = 0)
        {
            made = new GameObject("Model");
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.transform.SetParent(made.transform, false);
            cube.transform.localScale = size;
            cube.transform.localPosition = new Vector3(0, size.y * 0.5f - lift, 0);
            return made;
        }

        // ---- re-import behaviour, on real delivered files in a scratch folder ----------------------------

        private static string RealFile(string name) =>
            Path.Combine(Application.dataPath, "_Project/Art/CinemaAssets/Props", name + ".fbx");

        private string NewSource(string deliveredName, string fileName = null)
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "cinema-import-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempFolder);
            File.Copy(RealFile(deliveredName), Path.Combine(tempFolder, (fileName ?? deliveredName) + ".fbx"));
            return tempFolder;
        }

        private static string ScratchSeat => VisualImporter.ProjectPath(VisualImporter.Find("Seat"), Scratch);

        [TestCase(false)]
        [TestCase(true)]
        public void ExceptionAfterCopy_RollsBackDelivery(bool update)
        {
            string source = NewSource("Seat");
            byte[] original = null;
            string guid = null;
            if (update)
            {
                VisualImporter.ImportFolder(source, Scratch);
                original = File.ReadAllBytes(ScratchSeat);
                guid = AssetDatabase.AssetPathToGUID(ScratchSeat);
                File.Copy(RealFile("TicketDesk"), Path.Combine(source, "Seat.fbx"), true);
            }
            byte[] delivery = File.ReadAllBytes(Path.Combine(source, "Seat.fbx"));
            bool copied = false;
            var report = VisualImporter.ImportFolder(source, Scratch, importAsset: path =>
            {
                CollectionAssert.AreEqual(delivery, File.ReadAllBytes(path), "exception occurs after copy");
                copied = true;
                throw new System.InvalidOperationException("injected import failure");
            });
            Assert.IsTrue(copied);
            StringAssert.StartsWith("failed: Seat", report.Single());
            StringAssert.Contains("injected import failure", report.Single());
            if (update)
            {
                CollectionAssert.AreEqual(original, File.ReadAllBytes(ScratchSeat));
                Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(ScratchSeat));
                StringAssert.Contains("previous version restored", report.Single());
            }
            else
            {
                Assert.IsFalse(File.Exists(ScratchSeat));
                StringAssert.Contains("first delivery removed", report.Single());
            }
        }

        /// <summary>A table where "Seat" has no size, so any base-centred model passes: TicketDesk.fbx then counts as a valid update.</summary>
        private static AssetSpec[] RelaxedSeatTable() => new[]
        {
            new AssetSpec { Name = "Seat", Folder = "Props", Kind = AssetKind.Model, Pivot = PivotRule.BaseCenter, Replaces = "test", Delivered = true }
        };

        [Test]
        public void FailedUpdate_KeepsOldModel_AndReportsFailureAgainNextRun()
        {
            string source = NewSource("Seat");
            var first = VisualImporter.ImportFolder(source, Scratch);
            Assert.AreEqual(1, first.Count);
            StringAssert.StartsWith("imported: Seat", first[0]);
            byte[] original = File.ReadAllBytes(ScratchSeat);
            string guid = AssetDatabase.AssetPathToGUID(ScratchSeat);

            File.Copy(RealFile("TicketDesk"), Path.Combine(source, "Seat.fbx"), true);   // a desk is far too big for a seat
            foreach (string run in new[] { "second", "third" })
            {
                var report = VisualImporter.ImportFolder(source, Scratch);
                Assert.AreEqual(1, report.Count, run);
                StringAssert.StartsWith("failed: Seat", report[0], run);
                StringAssert.Contains("previous version restored", report[0], run);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(ScratchSeat), run + ": the old file is back");
                Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(ScratchSeat), run + ": GUID kept");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(ScratchSeat);
                Assert.IsNotNull(model);
                Assert.IsEmpty(VisualImporter.Validate(model, "Seat"), run + ": the running game still has a valid model");
            }
        }

        [Test]
        public void FailedFirstDelivery_IsNotUsed()
        {
            string source = NewSource("TicketDesk", "Seat");
            var report = VisualImporter.ImportFolder(source, Scratch);
            StringAssert.StartsWith("failed: Seat", report.Single());
            Assert.IsFalse(File.Exists(ScratchSeat));
            Assert.IsNull(GreyboxModels.Load(VisualImporter.Find("Seat"), Scratch));
        }

        [Test]
        public void UnchangedButInvalidModel_IsReportedFailed()
        {
            string source = NewSource("TicketDesk", "Seat");
            StringAssert.StartsWith("imported", VisualImporter.ImportFolder(source, Scratch, RelaxedSeatTable()).Single());
            var report = VisualImporter.ImportFolder(source, Scratch);             // the real table: a 3.3 m "seat"
            StringAssert.StartsWith("failed: Seat", report.Single());
            Assert.IsNull(GreyboxModels.Load(VisualImporter.Find("Seat"), Scratch), "the game keeps the box");
        }

        [Test]
        public void ValidUpdate_KeepsGuidAndMeta()
        {
            string source = NewSource("Seat");
            StringAssert.StartsWith("imported", VisualImporter.ImportFolder(source, Scratch, RelaxedSeatTable()).Single());
            string guid = AssetDatabase.AssetPathToGUID(ScratchSeat);
            byte[] before = File.ReadAllBytes(ScratchSeat);

            File.Copy(RealFile("TicketDesk"), Path.Combine(source, "Seat.fbx"), true);
            var report = VisualImporter.ImportFolder(source, Scratch, RelaxedSeatTable());
            StringAssert.StartsWith("imported: Seat (updated)", report.Single());
            CollectionAssert.AreNotEqual(before, File.ReadAllBytes(ScratchSeat));
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(ScratchSeat), "GUID kept on update");
            Assert.IsTrue(File.Exists(ScratchSeat + ".meta"));
            StringAssert.StartsWith("unchanged: Seat", VisualImporter.ImportFolder(source, Scratch, RelaxedSeatTable()).Single());
        }

        private static AssetSpec CustomerWithExtraClip(string clip)
        {
            AssetSpec real = VisualImporter.Find("Customer");
            return new AssetSpec
            {
                Name = real.Name, Folder = real.Folder, Kind = real.Kind, Size = real.Size, Pivot = real.Pivot, Replaces = real.Replaces,
                Delivered = true, Humanoid = true, HandSlots = real.HandSlots,
                Clips = VisualImporter.CustomerClips.Append(clip).ToArray()
            };
        }

        [Test]
        public void MissingClip_IsBlocking_AndNamesTheClip()
        {
            AssetSpec spec = CustomerWithExtraClip("Dance");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(VisualImporter.ProjectPath(spec));
            var warnings = new List<string>();
            Assert.IsTrue(VisualImporter.Validate(model, spec, warnings).Any(p => p.Contains("Dance")));
            Assert.IsNull(GreyboxModels.Load(spec));

            if (!AssetDatabase.IsValidFolder(Scratch)) AssetDatabase.CreateFolder(VisualImporter.Root, "_ImportTest");
            AnimatorController controller = CinemaModelAssets.Controller(spec.Clips, Scratch + "/Test.controller");
            AnimatorState dance = controller.layers[0].stateMachine.states.Select(s => s.state).Single(s => s.name == "Dance");
            AnimatorState idle = controller.layers[0].stateMachine.states.Select(s => s.state).Single(s => s.name == "Idle");
            Assert.AreSame(idle.motion, dance.motion, "Idle plays in place of the missing clip");
        }

        [Test]
        public void MissingHandSlot_StaysABlockingError()
        {
            AssetSpec spec = CustomerWithExtraClip("Dance");
            spec.HandSlots = new[] { "LeftHandSlot", "RightHandSlot", "TailSlot" };
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(VisualImporter.ProjectPath(spec));
            var problems = VisualImporter.Validate(model, spec);
            Assert.IsTrue(problems.Any(p => p.Contains("TailSlot")), string.Join("|", problems));
            Assert.IsNull(GreyboxModels.Load(spec), "a blocking error keeps the box");
        }

        [Test]
        public void KnownButMissingModel_KeepsTheBox()
        {
            AssetSpec mop = VisualImporter.Find("Mop");
            Assert.IsNotNull(mop, "Mop is in the table");
            Assert.IsTrue(mop.Delivered);
            made = new GameObject("Root");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(made.transform, false);
            GameObject.CreatePrimitive(PrimitiveType.Cube).transform.SetParent(visual.transform, false);
            var missing = new AssetSpec { Name = "Absent", Folder = "Props", Kind = AssetKind.Model };
            Assert.IsNull(GreyboxModels.Load(missing, Scratch));
            Assert.AreEqual(1, visual.transform.childCount);
            Assert.AreEqual("Cube", visual.transform.GetChild(0).name);
        }

        [Test]
        public void ScreenCurtains_IsGone()
        {
            Assert.IsNull(VisualImporter.Find("ScreenCurtains"));
            Assert.IsFalse(File.Exists("Assets/_Project/Art/CinemaAssets/Props/ScreenCurtains.fbx"));
        }

        [Test]
        public void Validate_AcceptsExpectedSize()
        {
            Assert.IsEmpty(VisualImporter.Validate(Box(new Vector3(0.81f, 0.90f, 0.64f)), "Seat"));
        }

        [Test]
        public void Validate_Reports_WrongScale()
        {
            // Seat expected 0.81 x 0.64 x 0.90: this one is twice as tall.
            var problems = VisualImporter.Validate(Box(new Vector3(0.81f, 1.80f, 0.64f)), "Seat");
            Assert.IsTrue(problems.Any(p => p.Contains("wrong scale") && p.Contains("height")), string.Join("|", problems));
        }

        [Test]
        public void Validate_Reports_PivotNotAtBase()
        {
            var problems = VisualImporter.Validate(Box(new Vector3(0.81f, 0.90f, 0.64f), lift: -0.45f), "Seat");
            Assert.IsTrue(problems.Any(p => p.Contains("pivot")), string.Join("|", problems));
        }

        [Test]
        public void UnknownName_IsReportedNotImported()
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "cinema-import-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempFolder);
            File.WriteAllText(Path.Combine(tempFolder, "Banana.fbx"), "not a model");
            var report = VisualImporter.ImportFolder(tempFolder);
            Assert.AreEqual(1, report.Count);
            StringAssert.StartsWith("unknown", report[0]);
            Assert.IsFalse(File.Exists("Assets/_Project/Art/CinemaAssets/Props/Banana.fbx"));
            Assert.IsEmpty(VisualImporter.Validate(Box(Vector3.one), "Banana").Where(p => !p.Contains("unknown")));
            Assert.IsNotEmpty(VisualImporter.Validate(Box(Vector3.one), "Banana"));
        }

        [Test]
        public void MissingModel_KeepsGreybox()
        {
            made = new GameObject("Root");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(made.transform, false);
            var greybox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            greybox.name = "Greybox";
            greybox.transform.SetParent(visual.transform, false);

            Assert.IsFalse(GreyboxModels.Swap(visual.transform, "NoSuchModel"));
            Assert.AreEqual(1, visual.transform.childCount);
            Assert.AreEqual("Greybox", visual.transform.GetChild(0).name);
        }

        [Test]
        public void ModelSwap_KeepsColliderAndScripts()
        {
            var root = new GameObject("Root");
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.45f, 0);
            collider.size = new Vector3(0.8f, 0.9f, 0.64f);
            root.AddComponent<Cinema.Game.Seat>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            GameObject.CreatePrimitive(PrimitiveType.Cube).transform.SetParent(visual.transform, false);

            GameObject model = Box(new Vector3(0.81f, 0.9f, 0.64f));
            model.transform.SetParent(null);
            Assert.IsTrue(GreyboxModels.Swap(visual.transform, model));

            Assert.AreSame(collider, root.GetComponent<BoxCollider>());
            Assert.AreEqual(new Vector3(0.8f, 0.9f, 0.64f), collider.size);
            Assert.IsNotNull(root.GetComponent<Cinema.Game.Seat>());
            Assert.AreEqual(1, visual.transform.childCount);
            Assert.IsNull(visual.GetComponentInChildren<Collider>(), "models bring no colliders");
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Customer_IsValidHumanWithAllClipsAndSlots()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/CinemaAssets/Customer/Customer.fbx");
            Assert.IsNotNull(model, "Customer.fbx is not imported");
            var warnings = new List<string>();
            Assert.IsEmpty(VisualImporter.Validate(model, "Customer", warnings));
            Assert.IsEmpty(warnings, "all 18 clips are delivered");
            Assert.AreEqual(18, VisualImporter.CustomerClips.Length);
            foreach (string name in VisualImporter.CustomerBodies)
            {
                var skin = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == name);
                foreach (string shape in VisualImporter.CustomerShapes)
                    Assert.GreaterOrEqual(skin.sharedMesh.GetBlendShapeIndex(shape), 0, name + "/" + shape);
            }
        }

        [Test]
        public void MissingBody_AndMissingShape_AreNamedBlockingErrors()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(VisualImporter.ProjectPath(VisualImporter.Find("Customer")));
            made = Object.Instantiate(model);
            var skin = made.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Customer_Bob");
            Object.DestroyImmediate(skin.gameObject);
            Assert.IsTrue(VisualImporter.Validate(made, "Customer").Any(p => p.Contains("Customer_Bob")));
            skin = made.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Customer_Elder");
            var mesh = Object.Instantiate(skin.sharedMesh);
            try
            {
                mesh.ClearBlendShapes();
                skin.sharedMesh = mesh;
                var errors = VisualImporter.Validate(made, "Customer");
                Assert.IsTrue(errors.Any(p => p.Contains("Customer_Elder") && p.Contains("Happy")));
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void DeliveredModels_PassValidation()
        {
            foreach (AssetSpec spec in VisualImporter.Table.Where(s => s.Kind == AssetKind.Model && s.Delivered))
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(VisualImporter.ProjectPath(spec));
                Assert.IsNotNull(model, spec.Name + " is not imported");
                Assert.IsEmpty(VisualImporter.Validate(model, spec.Name), spec.Name);
            }
        }

        [Test]
        public void Table_HasUniqueNamesAndEveryDeliveredFileExists()
        {
            Assert.AreEqual(VisualImporter.Table.Count, VisualImporter.Table.Select(s => s.Name).Distinct().Count());
            foreach (AssetSpec spec in VisualImporter.Table.Where(s => s.Delivered))
                Assert.IsTrue(File.Exists(VisualImporter.ProjectPath(spec)), spec.Name);
        }
    }
}

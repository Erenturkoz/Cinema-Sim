using System;
using System.Collections;
using System.Linq;
using System.IO;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Cinema.Tests.PlayMode
{
    public abstract class PlayTestBase : InputTestFixture
    {
        protected Keyboard keyboard;
        protected Mouse mouse;
        private string previousSaveFolder;
        private bool previousMenuEnabled;
        private string testSaveFolder;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            previousSaveFolder = CinemaGame.SaveFolderOverride;
            previousMenuEnabled = CinemaGame.MenuEnabled;
            testSaveFolder = Path.Combine(Path.GetTempPath(), "CinemaPlayTest-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(testSaveFolder);
            CinemaGame.SaveFolderOverride = testSaveFolder;
            CinemaGame.MenuEnabled = false;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public override void TearDown()
        {
            try
            {
                if (Directory.Exists(testSaveFolder)) Directory.Delete(testSaveFolder, true);
            }
            finally
            {
                CinemaGame.SaveFolderOverride = previousSaveFolder;
                CinemaGame.MenuEnabled = previousMenuEnabled;
                base.TearDown();
            }
        }

        [UnityTearDown]
        public IEnumerator UnloadTestCinema()
        {
            var scene = SceneManager.GetSceneByName("Cinema");
            if (!scene.IsValid() || !scene.isLoaded) yield break;
            var empty = SceneManager.CreateScene("CareerTestCleanup-" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            var unload = SceneManager.UnloadSceneAsync(scene);
            float end = Time.realtimeSinceStartup + 20f;
            while (unload != null && !unload.isDone)
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Scene did not unload in 20 s");
                yield return null;
            }
        }

        // The override remains unchanged across the reload.
        protected static IEnumerator ReloadCinema() => LoadCinema();

        protected static IEnumerator LoadCinema()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Cinema", LoadSceneMode.Single);
            Assert.IsNotNull(load, "Scene 'Cinema' is not in the build list. Run GreyboxBuilder.Build.");
            float end = Time.realtimeSinceStartup + 20f;
            while (!load.isDone)
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Scene did not load in 20 s");
                yield return null;
            }
            yield return null;
            yield return null;
        }

        protected static IEnumerator WaitUntil(Func<bool> condition, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out after {seconds} s waiting for: {what}");
                yield return null;
            }
        }

        protected static HeldTool Tool(ToolType type) => HeldTool.All.First(t => t.Type == type);

        protected static float PathLength(Vector3 from, Vector3 to, out NavMeshPathStatus status)
        {
            Assert.IsTrue(NavMesh.SamplePosition(from, out NavMeshHit a, 1f, NavMesh.AllAreas), $"Start {from} is off the NavMesh");
            Assert.IsTrue(NavMesh.SamplePosition(to, out NavMeshHit b, 1f, NavMesh.AllAreas), $"End {to} is off the NavMesh");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            status = path.status;
            float length = 0;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return length;
        }

    }
}

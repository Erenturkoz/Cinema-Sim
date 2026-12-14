using System.Collections;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class FilmScreenTests : PlayTestBase
    {
        [UnityTest]
        public IEnumerator Film_Rotates_Animates_BlacksOut_AndReturnsToIdle()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            var screen = Object.FindFirstObjectByType<FilmScreen>();
            var surface = screen.transform.Find("Visual/Surface").GetComponent<Renderer>();
            var texture = (Texture2D)surface.material.GetTexture("_BaseMap");
            Assert.IsNotNull(texture);
            for (int session = 0; session < 3; session++)
            {
                FilmSession.Instance.Door.Interact(null);
                Assert.IsTrue(game.Flow.TryStartFilm());
                Assert.AreEqual(session, screen.FilmIndex);
                var before = texture.GetPixels32();
                yield return new WaitForSeconds(.2f);
                CollectionAssert.AreNotEqual(before, texture.GetPixels32());
                screen.SetBroken(true);
                foreach (var pixel in texture.GetPixels32()) Assert.AreEqual((Color32)Color.black, pixel);
                Assert.IsFalse(screen.GetComponentInChildren<Light>().enabled);
                screen.SetBroken(false);
                game.Flow.Tick(game.Config.FilmSeconds);
                Assert.AreEqual(new Color(.12f, .12f, .14f), surface.material.GetColor("_EmissionColor"));
                game.Flow.Tick(game.Config.CleanupSeconds);
            }
        }
    }
}

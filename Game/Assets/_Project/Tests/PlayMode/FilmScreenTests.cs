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
        public IEnumerator TopLeftPixel_MapsToAudienceTopLeft_ForBaseAndEmission()
        {
            yield return LoadCinema();
            var screen = Object.FindFirstObjectByType<FilmScreen>();
            var surface = screen.transform.Find("Visual/Surface").GetComponent<Renderer>();
            var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
            // Trace texture pixel (0,95), through material ST and triangle UVs, to world space.
            foreach (string map in new[] { "_BaseMap", "_EmissionMap" })
            {
                Vector2 pixel = new Vector2(.5f / 192, 95.5f / 96);
                Vector2 scale = surface.material.GetTextureScale(map);
                Vector2 offset = surface.material.GetTextureOffset(map);
                Vector2 uv = new Vector2((pixel.x - offset.x) / scale.x, (pixel.y - offset.y) / scale.y);
                bool found = false;
                var vertices = mesh.vertices; var uvs = mesh.uv; var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    Vector3 normal = surface.transform.TransformDirection(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]));
                    if (Vector3.Dot(normal, -screen.transform.forward) <= 0) continue;
                    Vector2 e = uvs[b] - uvs[a], f = uvs[c] - uvs[a], p = uv - uvs[a];
                    float det = e.x * f.y - e.y * f.x;
                    if (Mathf.Abs(det) < .00001f) continue;
                    float s = (p.x * f.y - p.y * f.x) / det, t = (e.x * p.y - e.y * p.x) / det;
                    if (s < 0 || t < 0 || s + t > 1) continue;
                    Vector3 world = surface.transform.TransformPoint(vertices[a] + s * (vertices[b] - vertices[a]) + t * (vertices[c] - vertices[a]));
                    Assert.Less(world.x, surface.bounds.center.x - surface.bounds.extents.x * .9f, map + " audience left");
                    Assert.Greater(world.y, surface.bounds.center.y + surface.bounds.extents.y * .9f, map + " audience top");
                    found = true; break;
                }
                Assert.IsTrue(found, map + " has a front-facing triangle containing the pixel");
            }
        }

        [UnityTest]
        public IEnumerator ScreenGlow_ReachesFrontRows_ChangesSlowly_LeavesPhoneVisible()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            var screen = Object.FindFirstObjectByType<FilmScreen>();
            var glow = screen.GetComponentInChildren<Light>();
            FilmSession.Instance.Door.Interact(null);
            Assert.IsTrue(game.Flow.TryStartFilm());
            var before = glow.color;
            foreach (var seat in game.Spawner.Layout.ActiveSeats)
            {
                if (seat.Row != 0) continue;
                float d = Vector3.Distance(glow.transform.position, seat.SitPoint.position + Vector3.up);
                Assert.Less(d, glow.range * .75f, "front row inside useful light radius");
                Assert.Greater(glow.intensity / (d * d), .01f, "visible front-row contribution");
            }
            Assert.Less(glow.intensity / 100f, game.Config.PhoneLightIntensity / .25f, "nearby phone remains distinct");
            game.Flow.Tick(3);
            yield return new WaitForSeconds(.1f);
            Assert.AreNotEqual(before, glow.color);
            Assert.IsFalse(FilmSession.Instance.Lights.On);
        }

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

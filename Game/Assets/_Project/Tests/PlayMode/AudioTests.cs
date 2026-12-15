using System;
using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Projector = Cinema.Game.Projector;

namespace Cinema.Tests.PlayMode
{
    public class AudioTests : PlayTestBase
    {
        private static AudioSource Playing(Sfx kind) => AudioHub.Instance.GetComponentsInChildren<AudioSource>()
            .FirstOrDefault(s => s.clip == AudioHub.Instance.Clip(kind) && s.isPlaying);

        private static float ListenerLevel(AudioSource source)
        {
            var listener = UnityEngine.Object.FindFirstObjectByType<AudioListener>();
            float distance = Vector3.Distance(listener.transform.position, source.transform.position);
            return source.volume * (1 - Mathf.InverseLerp(source.minDistance, source.maxDistance, distance));
        }

        [UnityTest]
        public IEnumerator PourAndOverflow_StartFromMachine_StopAtFullAndOnRelease()
        {
            yield return LoadCinema();
            var who = UnityEngine.Object.FindFirstObjectByType<Interactor>();
            UnityEngine.Object.FindFirstObjectByType<BucketStack>().Interact(who);
            var bucket = who.Hand.Current.GetComponent<Bucket>();
            var machine = FilmSession.Instance.Machine;
            machine.HoldUse(who, .1f);
            var loop = Playing(Sfx.PopcornPour);
            Assert.IsNotNull(loop); Assert.IsTrue(loop.loop);
            yield return null; yield return null;
            Assert.IsTrue(loop == null || !loop.isPlaying, "release stops the real source");
            machine.HoldUse(who, .1f);
            Assert.IsNotNull(Playing(Sfx.PopcornPour));
            machine.HoldUse(who, CinemaGame.Instance.Config.PopcornFillSeconds);
            Assert.IsTrue(bucket.Fill.IsFull);
            Assert.IsNull(Playing(Sfx.PopcornPour), "full bucket while held");
            machine.HoldUse(who, CinemaGame.Instance.Config.PopcornFillSeconds);
            Assert.IsNotNull(Playing(Sfx.Overflow));
            Assert.IsNull(Playing(Sfx.PopcornPour), "overflow while held");
            machine.HoldUse(who, .1f);
            Assert.IsNull(Playing(Sfx.PopcornPour));
        }

        [UnityTest]
        public IEnumerator Mop_StartsFromHoldUse_StopsOnReleaseAndCompletion()
        {
            yield return LoadCinema();
            var who = UnityEngine.Object.FindFirstObjectByType<Interactor>();
            Assert.IsTrue(who.Hand.TryTake(Tool(ToolType.Mop)));
            var dirt = Dirt.Spawn(new Vector3(24, 0, 20));
            dirt.HoldUse(who, .1f);
            var source = Playing(Sfx.Mop);
            Assert.IsNotNull(source);
            yield return null; yield return null;
            Assert.IsTrue(source == null || !source.isPlaying);
            dirt.HoldUse(who, .1f);
            Assert.IsNotNull(Playing(Sfx.Mop));
            dirt.HoldUse(who, CinemaGame.Instance.Config.DirtCleanSeconds);
            Assert.IsNull(Playing(Sfx.Mop));
        }

        [UnityTest]
        public IEnumerator DoorPrintCashAndRepair_StartFromTheirActions()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            FilmSession.Instance.Door.Interact(null);
            Assert.IsNotNull(Playing(Sfx.DoorOpen));
            var desk = game.Spawner.Desk;
            yield return WaitUntil(() => game.Spawner.TicketQueue.FrontReady && game.Spawner.TicketQueue.Front.Seat != null, 35, "ticket customer ready");
            var customer = game.Spawner.TicketQueue.Front;
            Assert.AreEqual(Cinema.Core.TicketSaleResult.Sold, desk.TrySell(customer.Seat));
            Assert.IsNotNull(Playing(Sfx.TicketPrint));
            yield return WaitUntil(() => customer.HasTicket, 5, "cash after print");
            Assert.IsNotNull(Playing(Sfx.Cash));
            var projector = UnityEngine.Object.FindFirstObjectByType<Projector>();
            Assert.IsTrue(projector.TryStart()); projector.Break();
            var who = UnityEngine.Object.FindFirstObjectByType<Interactor>();
            Assert.IsTrue(who.Hand.TryTake(Tool(ToolType.RepairKit)));
            game.Config.RepairNeedleSpeed = 0;
            projector.Interact(who);
            var panel = UnityEngine.Object.FindFirstObjectByType<RepairPanel>();
            Assert.IsTrue(panel.IsOpen);
            yield return null; yield return null;
            Press(keyboard.eKey);
            yield return null; yield return null;
            Release(keyboard.eKey);
            Assert.IsNotNull(Playing(Sfx.RepairMiss), "needle outside green");
            yield return null; yield return null;
            game.Config.RepairGreenMin = 0;
            game.Config.RepairGreenMax = 1;
            Press(keyboard.eKey);
            yield return null; yield return null;
            Release(keyboard.eKey);
            Assert.IsNotNull(Playing(Sfx.RepairHit), "needle inside green");
        }

        [UnityTest]
        public IEnumerator HallAndProjector_RoomLevelsEase_AndFoyerIsFaint()
        {
            yield return LoadCinema();
            FilmSession.Instance.Door.Interact(null);
            var projector = UnityEngine.Object.FindFirstObjectByType<Projector>();
            Assert.IsTrue(projector.TryStart()); projector.Break();
            var boo = Playing(Sfx.Boo);
            Assert.IsNotNull(boo);
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            player.TeleportTo(new Vector3(24, 0, 26), 0);
            yield return new WaitForSeconds(2);
            float hall = boo.volume;
            float hallLevel = ListenerLevel(boo);
            Assert.AreEqual(3, boo.minDistance);
            Assert.AreEqual(30, boo.maxDistance);
            player.TeleportTo(new Vector3(30, 0, 15), 0);
            yield return null;
            Assert.Greater(boo.volume, hall * .25f, "room change eases rather than snaps");
            yield return new WaitForSeconds(2);
            Assert.LessOrEqual(boo.volume, hall * .25f);
            Assert.LessOrEqual(ListenerLevel(boo), hallLevel * .25f, "distance and room combined");
            projector.Repair();
            var hum = Playing(Sfx.ProjectorHum);
            Assert.IsNotNull(hum);
            player.TeleportTo(new Vector3(13, 0, 22), 0);
            yield return new WaitForSeconds(2);
            float room = hum.volume;
            player.TeleportTo(new Vector3(18, 0, 22), 0);
            yield return new WaitForSeconds(2);
            Assert.LessOrEqual(hum.volume, room * .25f);
        }

        [UnityTest]
        public IEnumerator VolumeSlider_UpdatesListener_AndPersistsAcrossSceneReload()
        {
            float previous = PlayerPrefs.GetFloat(AudioHub.VolumePref, .8f);
            bool hadPref = PlayerPrefs.HasKey(AudioHub.VolumePref);
            yield return LoadCinema();
            CinemaGame.Instance.SetPaused(true);
            var root = UnityEngine.Object.FindFirstObjectByType<PausePanel>().GetComponent<UIDocument>().rootVisualElement;
            var view = UnityEngine.Object.FindFirstObjectByType<PausePanel>().View;
            view.DragVolumeToRatio(.32f);
            Assert.AreEqual("32", root.Q<Label>("v-volume").text);
            Assert.AreEqual(root.Q("slider-hit").GetClasses(), root.Q("volume-hit").GetClasses());
            Assert.IsFalse(root.Q("volume-hit").focusable);
            Assert.IsFalse(root.Q("slider-hit").focusable);
            Assert.AreEqual(.32f, AudioListener.volume, .001f);
            Assert.AreEqual(Loc.T("pause.volume"), root.Q<Label>("l-volume").text);
            CinemaGame.Instance.SetPaused(false);
            Assert.IsNull(root.focusController.focusedElement);
            yield return LoadCinema();
            Assert.AreEqual(.32f, AudioHub.Instance.Volume, .001f);
            AudioHub.Instance.SetVolume(previous);
            if (!hadPref) PlayerPrefs.DeleteKey(AudioHub.VolumePref);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator BothSliders_ReleaseFocusWhenPauseCloses()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            var root = UnityEngine.Object.FindFirstObjectByType<PausePanel>().GetComponent<UIDocument>().rootVisualElement;
            foreach (string name in new[] { "slider-hit", "volume-hit" })
            {
                game.SetPaused(true);
                var hit = root.Q(name);
                // Force a focus owner to exercise the close path even if focusability changes later.
                hit.focusable = true;
                hit.Focus();
                yield return null;
                Assert.AreSame(hit, root.focusController.focusedElement);
                game.SetPaused(false);
                yield return null;
                Assert.IsNull(root.focusController.focusedElement, name);
                hit.focusable = false;
            }
        }

        [UnityTest]
        public IEnumerator EverySfx_HasClip()
        {
            yield return LoadCinema();
            var hub = CinemaGame.Instance.GetComponent<AudioHub>();
            Assert.IsNotNull(hub);
            foreach (Sfx sfx in Enum.GetValues(typeof(Sfx)))
            {
                var clip = hub.Clip(sfx);
                Assert.IsNotNull(clip, sfx.ToString());
                Assert.AreEqual(sfx.ToString(), clip.name);
                Assert.AreEqual(1, clip.channels);
                Assert.AreEqual(44100, clip.frequency);
                Assert.IsTrue(clip.preloadAudioData, sfx + " preloads before its first action");
            }
        }

        [UnityTest]
        public IEnumerator ActiveProblem_HasSpatialLoop_StopsWhenSolved()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            FilmSession.Instance.Door.Interact(null);
            var projector = UnityEngine.Object.FindFirstObjectByType<Projector>();
            Assert.IsTrue(projector.TryStart());
            projector.Break();
            var hub = game.GetComponent<AudioHub>();
            Assert.AreEqual(1, hub.ActiveLoops(Sfx.Boo));
            var boo = Playing(Sfx.Boo);
            Assert.IsNotNull(boo);
            foreach (var source in hub.GetComponentsInChildren<AudioSource>())
                if (source.loop) Assert.AreEqual(1, source.spatialBlend);
            projector.Repair();
            Assert.IsTrue(boo == null || !boo.isPlaying);
            Assert.AreEqual(0, hub.ActiveLoops(Sfx.Boo));
            Assert.AreEqual(1, hub.ActiveLoops(Sfx.ProjectorHum));
        }

        [UnityTest]
        public IEnumerator Pause_SilencesLoops_AndResumes_UIIgnoresPause()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            var hub = game.GetComponent<AudioHub>();
            var loop = hub.Loop(Sfx.PhoneChatter, game.transform);
            game.SetPaused(true);
            Assert.IsTrue(AudioListener.pause);
            hub.PlayUI(Sfx.RepairHit);
            Assert.IsTrue(Array.Exists(hub.GetComponentsInChildren<AudioSource>(), s => s.ignoreListenerPause));
            game.SetPaused(false);
            Assert.IsFalse(AudioListener.pause);
            Assert.AreEqual(1, hub.ActiveLoops(Sfx.PhoneChatter));
            loop.Stop(); loop.Stop();
            Assert.AreEqual(0, hub.ActiveLoops(Sfx.PhoneChatter));
        }
    }
}

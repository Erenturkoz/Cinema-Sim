using System;
using System.Collections;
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
        [UnityTest]
        public IEnumerator VolumeSlider_UpdatesListener_AndPersistsAcrossSceneReload()
        {
            float previous = PlayerPrefs.GetFloat(AudioHub.VolumePref, .8f);
            bool hadPref = PlayerPrefs.HasKey(AudioHub.VolumePref);
            yield return LoadCinema();
            CinemaGame.Instance.SetPaused(true);
            var root = UnityEngine.Object.FindFirstObjectByType<PausePanel>().GetComponent<UIDocument>().rootVisualElement;
            root.Q<Slider>("volume").value = .32f;
            Assert.AreEqual(.32f, AudioListener.volume, .001f);
            Assert.AreEqual(Loc.T("pause.volume"), root.Q<Label>("l-volume").text);
            CinemaGame.Instance.SetPaused(false);
            yield return LoadCinema();
            Assert.AreEqual(.32f, AudioHub.Instance.Volume, .001f);
            AudioHub.Instance.SetVolume(previous);
            if (!hadPref) PlayerPrefs.DeleteKey(AudioHub.VolumePref);
            PlayerPrefs.Save();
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
            foreach (var source in hub.GetComponentsInChildren<AudioSource>())
                if (source.loop) Assert.AreEqual(1, source.spatialBlend);
            projector.Repair();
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

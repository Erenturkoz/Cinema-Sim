using System.Collections.Generic;
using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public enum Sfx
    {
        TicketPrint, Cash, PopcornPour, Overflow, DoorOpen, ProjectorHum,
        ProjectorBreak, Boo, PhoneChatter, Grumble, Mop, RepairHit, RepairMiss, Applause
    }

    /// <summary>Owns every source. Clips are serialized in Sfx order by the scene builder.</summary>
    [DisallowMultipleComponent]
    public class AudioHub : MonoBehaviour
    {
        public const string VolumePref = "master-volume";
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private Bounds projectionBounds;
        private AudioListener listener;
        private AudioSource[] shots;
        private int next;
        private CinemaGame game;
        private readonly List<LoopHandle> loops = new List<LoopHandle>();
        public static AudioHub Instance { get; private set; }
        public float Volume { get; private set; }

        public sealed class LoopHandle
        {
            internal AudioSource Source;
            internal Transform Follow;
            internal Sfx Kind;
            internal AudioHub Owner;
            public void Stop()
            {
                if (Owner == null) return;
                Owner.loops.Remove(this);
                if (Source != null) { Source.Stop(); Object.Destroy(Source.gameObject); }
                Owner = null;
                Source = null;
            }
        }

        private void Awake()
        {
            Instance = this;
            game = GetComponent<CinemaGame>();
            shots = new AudioSource[game.Config.AudioOneShotPool];
            for (int i = 0; i < shots.Length; i++) shots[i] = MakeSource("OneShot");
            SetVolume(PlayerPrefs.GetFloat(VolumePref, game.Config.MasterVolume));
            AudioListener.pause = game.Paused;
            game.PauseChanged += Pause;
        }

        private AudioSource MakeSource(string label)
        {
            var node = new GameObject(label);
            node.transform.SetParent(transform, false);
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = game.Config.AudioMinDistance;
            source.maxDistance = game.Config.AudioMaxDistance;
            source.dopplerLevel = 0;
            return source;
        }

        public AudioClip Clip(Sfx kind) => clips != null && (int)kind < clips.Length ? clips[(int)kind] : null;
        public void Play(Sfx kind, Vector3 position) => OneShot(kind, position, false);
        public void PlayUI(Sfx kind) => OneShot(kind, Vector3.zero, true);
        private void OneShot(Sfx kind, Vector3 position, bool ui)
        {
            var clip = Clip(kind);
            if (clip == null) return;
            var source = shots[next];
            next = (next + 1) % shots.Length;
            source.Stop();
            source.transform.position = position;
            source.spatialBlend = ui ? 0 : 1;
            source.ignoreListenerPause = ui;
            source.clip = clip;
            source.volume = RoomLevel(source);
            source.Play();
        }

        public LoopHandle Loop(Sfx kind, Transform at)
        {
            if (at == null || Clip(kind) == null) return null;
            var source = MakeSource(kind.ToString());
            source.loop = true;
            source.clip = Clip(kind);
            source.transform.position = at.position;
            var handle = new LoopHandle { Owner = this, Source = source, Follow = at, Kind = kind };
            loops.Add(handle);
            source.volume = RoomLevel(source);
            source.Play();
            return handle;
        }

        public int ActiveLoops(Sfx kind)
        {
            int count = 0;
            foreach (var loop in loops) if (loop.Kind == kind && loop.Source != null && loop.Source.isPlaying) count++;
            return count;
        }

        private void LateUpdate()
        {
            for (int i = loops.Count - 1; i >= 0; i--)
            {
                var loop = loops[i];
                if (loop.Follow == null || !loop.Follow.gameObject.activeInHierarchy) loop.Stop();
                else loop.Source.transform.position = loop.Follow.position;
            }
            float ease = 1 - Mathf.Exp(-Time.deltaTime / Mathf.Max(.001f, game.Config.AudioRoomEaseSeconds));
            foreach (var source in shots) source.volume = Mathf.Lerp(source.volume, RoomLevel(source), ease);
            foreach (var loop in loops) loop.Source.volume = Mathf.Lerp(loop.Source.volume, RoomLevel(loop.Source), ease);
        }

        private int Room(Vector3 position)
        {
            if (FilmSession.Instance != null && FilmSession.Instance.HallBounds.Contains(position)) return 1;
            return projectionBounds.Contains(position) ? 2 : 0;
        }

        private float RoomLevel(AudioSource source)
        {
            if (source.spatialBlend == 0) return 1;
            if (listener == null) listener = FindFirstObjectByType<AudioListener>();
            if (listener == null) return 1;
            // Unity applies the configured linear distance rolloff; volume adds only room attenuation.
            return FilmPresentation.AudioLevel(0, Room(source.transform.position) != Room(listener.transform.position), game.Config);
        }

        public void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat(VolumePref, Volume);
        }
        private void Pause(bool paused) => AudioListener.pause = paused;
        private void OnDestroy()
        {
            if (game != null) game.PauseChanged -= Pause;
            while (loops.Count > 0) loops[loops.Count - 1].Stop();
            if (Instance == this) { Instance = null; AudioListener.pause = false; AudioListener.volume = 1; }
        }
    }
}

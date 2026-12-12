using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Walogamejam.Enemies;
using Walogamejam.UI;

namespace Walogamejam.Audio
{
    /// <summary>
    /// Plays SoundLibrary sounds and music on this peer only (local, never networked). Created automatically at
    /// startup and kept across scenes. Gameplay calls <see cref="Play(SoundId, Vector3)"/> from code that already
    /// runs on every peer (ClientsAndHost RPCs, NetworkVariable changes), so every player hears the event.
    /// Empty slots, a missing library or a missing manager are silent, never errors.
    /// Music follows the game state: menu, match, boss wave, defeat; tracks cross-fade.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const int PoolSize = 24;

        static AudioManager instance;

        SoundLibrary library;
        readonly List<AudioSource> pool = new();
        readonly Dictionary<SoundId, float> lastPlayed = new();
        int nextSource;

        AudioSource musicA, musicB;
        MusicId currentMusic = MusicId.None;
        float currentMusicVolume, fadeOutFrom;

        // Wave events (WaveDirector state seen on this peer)
        WaveDirector seenDirector;
        WavePhase seenPhase;
        int seenWave = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            for (int i = 0; i < PoolSize; i++)
            {
                var source = new GameObject("Sfx " + i).AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                pool.Add(source);
            }
            musicA = MakeMusicSource();
            musicB = MakeMusicSource();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        AudioSource MakeMusicSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }

        /// <summary>Plays the sound at a world position (3D if the slot is spatial).</summary>
        public static void Play(SoundId id, Vector3 position) => instance?.PlayInternal(id, position, true);

        /// <summary>Plays the sound without position (UI, own events): same loudness everywhere.</summary>
        public static void Play2D(SoundId id) => instance?.PlayInternal(id, default, false);

        void PlayInternal(SoundId id, Vector3 position, bool positioned)
        {
            if (library == null) return;
            var sound = library.Get(id);
            if (sound == null || sound.clips == null || sound.clips.Length == 0) return;
            var clip = sound.clips[Random.Range(0, sound.clips.Length)];
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out var last) && now - last < sound.minInterval) return;
            lastPlayed[id] = now;

            var source = NextSource();
            bool spatial = positioned && sound.spatial;
            source.transform.position = position;
            source.spatialBlend = spatial ? 1f : 0f;
            source.minDistance = sound.minDistance;
            source.maxDistance = Mathf.Max(sound.minDistance + .1f, sound.maxDistance);
            source.pitch = Random.Range(Mathf.Min(sound.pitch.x, sound.pitch.y), Mathf.Max(sound.pitch.x, sound.pitch.y));
            if (source.pitch <= 0f) source.pitch = 1f;
            source.volume = sound.volume * GameSettings.SfxVolume;
            source.clip = clip;
            source.Play();
        }

        // Round robin, preferring an idle source; the oldest one is cut when all are busy.
        AudioSource NextSource()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                var source = pool[(nextSource + i) % pool.Count];
                if (!source.isPlaying)
                {
                    nextSource = (nextSource + i + 1) % pool.Count;
                    return source;
                }
            }
            var cut = pool[nextSource];
            nextSource = (nextSource + 1) % pool.Count;
            return cut;
        }

        void Update()
        {
            WatchWaves();
            UpdateMusic();
        }

        void WatchWaves()
        {
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned)
            {
                seenDirector = null;
                return;
            }
            if (director != seenDirector)
            {
                seenDirector = director;
                seenPhase = director.Phase;
                seenWave = director.Wave;
                return;
            }
            var phase = director.Phase;
            if (phase == seenPhase && director.Wave == seenWave) return;
            if (phase == WavePhase.Active && (seenPhase != WavePhase.Active || director.Wave != seenWave))
                Play2D(director.IsBossWave ? SoundId.BossIntro : SoundId.WaveStart);
            else if (phase == WavePhase.Preparation && seenPhase == WavePhase.Active)
                Play2D(SoundId.WaveEnd);
            seenPhase = phase;
            seenWave = director.Wave;
        }

        MusicId WantedMusic()
        {
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned)
                return SceneManager.GetActiveScene().name == "MainMenu" ? MusicId.MainMenu : MusicId.None;
            if (director.Phase == WavePhase.Defeat) return MusicId.Defeat;
            if (director.IsBossWave && director.Phase == WavePhase.Active) return MusicId.BossWave;
            return MusicId.Match;
        }

        // musicA is the current track (fading in), musicB the previous one (fading out).
        void UpdateMusic()
        {
            var wanted = WantedMusic();
            float fade = library != null ? library.musicFadeSeconds : 1f;
            if (wanted != currentMusic)
            {
                var track = library != null && wanted != MusicId.None ? library.Get(wanted) : null;
                (musicA, musicB) = (musicB, musicA);
                fadeOutFrom = musicB.volume;
                musicA.Stop();
                musicA.clip = track != null ? track.clip : null;
                musicA.volume = 0f;
                currentMusicVolume = track != null ? track.volume : 0f;
                if (musicA.clip != null) musicA.Play();
                currentMusic = wanted;
            }
            float step = fade > 0f ? Time.unscaledDeltaTime / fade : 1f;
            float target = currentMusicVolume * GameSettings.MusicVolume;
            musicA.volume = Mathf.MoveTowards(musicA.volume, target, step * Mathf.Max(target, .01f));
            if (musicB.isPlaying)
            {
                musicB.volume = Mathf.MoveTowards(musicB.volume, 0f, step * Mathf.Max(fadeOutFrom, .01f));
                if (musicB.volume <= 0f) musicB.Stop();
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Walogamejam.Audio
{
    /// <summary>
    /// The one sound catalogue (Assets/_Game/Audio/Resources/SoundLibrary.asset). One slot per SoundId and MusicId;
    /// empty slots are silent. How to add sounds: Context/AUDIO.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Walogamejam/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        public const string ResourcePath = "SoundLibrary";

        [Serializable]
        public sealed class Sound
        {
            [HideInInspector] public string name; // Inspector label, kept equal to id
            public SoundId id;
            [Tooltip("One is picked at random each time. Empty: silent.")]
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Random pitch between x and y (1 = unchanged).")]
            public Vector2 pitch = new(.95f, 1.05f);
            [Tooltip("On: heard at the event's position, quieter with distance. Off: same loudness everywhere (UI, wave, own events).")]
            public bool spatial = true;
            [Tooltip("Spatial only: full volume up to this distance (metres)…")]
            [Min(0f)] public float minDistance = 3f;
            [Tooltip("…and silent from this distance on.")]
            [Min(1f)] public float maxDistance = 40f;
            [Tooltip("The same sound does not start again sooner than this (seconds); stops 20 coins from playing at once.")]
            [Min(0f)] public float minInterval = .04f;
        }

        [Serializable]
        public sealed class Music
        {
            [HideInInspector] public string name;
            public MusicId id;
            [Tooltip("Single track, loops. Ignored when Clips has a track.")]
            public AudioClip clip;
            [Tooltip("Playlist: played in this order, then again from the first; tracks cross-fade. Used instead of Clip when not empty.")]
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = .6f;
            [Tooltip("Playlist only: seconds of silence at the end of the tracks (MP3 encoder padding, fade-out tail). " +
                     "The cross-fade to the next track starts this much earlier so no gap is heard.")]
            [Min(0f)] public float endSilence;

            /// <summary>The tracks to play: Clips without empty entries, or Clip alone when Clips is empty.</summary>
            public AudioClip[] GetClips()
            {
                var list = new List<AudioClip>();
                if (clips != null) foreach (var c in clips) if (c != null) list.Add(c);
                if (list.Count == 0 && clip != null) list.Add(clip);
                return list.ToArray();
            }

            public bool HasAnyClip()
            {
                if (clip != null) return true;
                if (clips != null) foreach (var c in clips) if (c != null) return true;
                return false;
            }
        }

        [Tooltip("Seconds a music track takes to fade out/in when the state changes.")]
        [Min(0f)] public float musicFadeSeconds = 1.5f;
        public List<Sound> sounds = new();
        public List<Music> music = new();

        Dictionary<SoundId, Sound> soundById;
        Dictionary<MusicId, Music> musicById;

        public Sound Get(SoundId id)
        {
            if (soundById == null)
            {
                soundById = new Dictionary<SoundId, Sound>();
                foreach (var s in sounds) if (s != null) soundById[s.id] = s;
            }
            return soundById.TryGetValue(id, out var sound) ? sound : null;
        }

        public Music Get(MusicId id)
        {
            if (musicById == null)
            {
                musicById = new Dictionary<MusicId, Music>();
                foreach (var m in music) if (m != null) musicById[m.id] = m;
            }
            return musicById.TryGetValue(id, out var track) ? track : null;
        }

        void OnEnable() { soundById = null; musicById = null; }

        // Keeps exactly one slot per enum value (missing ones added with defaults, enum order), labels them.
        void OnValidate()
        {
            soundById = null;
            musicById = null;
            var oldSounds = new Dictionary<SoundId, Sound>();
            foreach (var s in sounds) if (s != null && !oldSounds.ContainsKey(s.id)) oldSounds[s.id] = s;
            sounds.Clear();
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                if (!oldSounds.TryGetValue(id, out var s)) s = Default(id);
                s.name = id.ToString();
                sounds.Add(s);
            }
            var oldMusic = new Dictionary<MusicId, Music>();
            foreach (var m in music) if (m != null && !oldMusic.ContainsKey(m.id)) oldMusic[m.id] = m;
            music.Clear();
            foreach (MusicId id in Enum.GetValues(typeof(MusicId)))
            {
                if (id == MusicId.None) continue;
                if (!oldMusic.TryGetValue(id, out var m)) m = new Music { id = id };
                m.name = id.ToString();
                music.Add(m);
            }
        }

        static Sound Default(SoundId id)
        {
            var s = new Sound { id = id };
            switch (id)
            {
                case SoundId.UiClick:
                case SoundId.LevelUp:
                case SoundId.ShopBuy:
                case SoundId.SlotSpin:
                case SoundId.SlotStop:
                case SoundId.SlotTake:
                case SoundId.SlotReroll:
                case SoundId.WaveStart:
                case SoundId.WaveEnd:
                case SoundId.BossIntro:
                    s.spatial = false;
                    s.pitch = Vector2.one;
                    break;
                case SoundId.GoldPickup:
                case SoundId.XpPickup:
                    s.volume = .6f;
                    s.minInterval = .06f;
                    s.maxDistance = 20f;
                    break;
            }
            if (id == SoundId.BossDeath || id == SoundId.BossWarning || id == SoundId.GrimoireStarImpact) s.maxDistance = 60f;
            return s;
        }
    }
}

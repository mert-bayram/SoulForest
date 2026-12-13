using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Walogamejam.Audio;

namespace Walogamejam.Tests
{
    // Every SoundId slot has a clip, menu/match music has tracks, and the clips use the import settings in Context/AUDIO.md. Edit Mode, no scene.
    public sealed class AudioTests
    {
        static SoundLibrary Library()
        {
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>("Assets/_Game/Audio/Resources/SoundLibrary.asset");
            Assert.IsNotNull(lib, "SoundLibrary.asset missing");
            return lib;
        }

        [Test]
        public void EverySoundSlotHasClips()
        {
            var lib = Library();
            var empty = new List<string>();
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                var s = lib.Get(id);
                if (s == null || s.clips == null || s.clips.Length == 0 || Array.Exists(s.clips, c => c == null)) empty.Add(id.ToString());
                else Assert.That(s.volume, Is.InRange(.05f, 1f), id.ToString());
            }
            Assert.IsEmpty(empty, "Slots without a clip: " + string.Join(", ", empty));
        }

        // MainMenu and Match must play; BossWave and Defeat may stay empty (empty BossWave keeps the Match playlist going).
        [Test]
        public void MenuAndMatchMusicHaveTracksAndAllMusicStreams()
        {
            var lib = Library();
            Assert.IsTrue(lib.Get(MusicId.MainMenu)?.HasAnyClip() == true, "MainMenu has no track");
            Assert.IsTrue(lib.Get(MusicId.Match)?.HasAnyClip() == true, "Match has no track");
            foreach (var m in lib.music)
                foreach (var clip in m.GetClips())
                {
                    var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                    Assert.AreEqual(AudioClipLoadType.Streaming, imp.defaultSampleSettings.loadType, clip.name + " should stream");
                }
        }

        [Test]
        public void MusicGetClipsPrefersPlaylist()
        {
            var a = AudioClip.Create("a", 10, 1, 44100, false);
            var b = AudioClip.Create("b", 10, 1, 44100, false);
            var m = new SoundLibrary.Music();
            Assert.IsFalse(m.HasAnyClip());
            Assert.AreEqual(0, m.GetClips().Length);
            m.clip = a;
            Assert.AreEqual(new[] { a }, m.GetClips());
            m.clips = new[] { b, null, a };
            Assert.AreEqual(new[] { b, a }, m.GetClips());
            UnityEngine.Object.DestroyImmediate(a);
            UnityEngine.Object.DestroyImmediate(b);
        }

        [Test]
        public void SoundClipsDecompressOnLoadAndSpatialOnesAreMono()
        {
            var lib = Library();
            foreach (var s in lib.sounds)
                foreach (var clip in s.clips)
                {
                    var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                    Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, imp.defaultSampleSettings.loadType, clip.name);
                    if (s.spatial) Assert.IsTrue(imp.forceToMono, clip.name + " is 3D and should be mono");
                }
        }
    }
}

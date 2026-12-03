using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    internal static class GameplayAudio
    {
        private static readonly Dictionary<string, AudioClip> Clips = new();

        internal static AudioClip Load(string name)
        {
            if (!Clips.TryGetValue(name, out var clip) || clip == null)
                Clips[name] = clip = Resources.Load<AudioClip>("GameplayAudio/" + name);
            return clip;
        }

        internal static void Play(string name, float volume = .7f, float pitch = 1f)
        {
            var clip = Load(name);
            if (clip == null) return;
            var sound = new GameObject("Sonido: " + name);
            var source = sound.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.volume = volume;
            source.pitch = Mathf.Clamp(pitch, .1f, 3f);
            source.clip = clip;
            source.Play();
            Object.Destroy(sound, clip.length / source.pitch + .1f);
        }
    }
}

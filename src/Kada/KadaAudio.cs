using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // Own clips on plain AudioSources: never through Audio.Manager, so nothing here is heard by the AI director.
    internal static class KadaAudio
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static UnityEngine.Audio.AudioMixerGroup mixer;
        static bool mixerKnown;

        static AudioClip Clip(string name)
        {
            AudioClip c;
            if (clips.TryGetValue(name, out c)) return c;
            try { c = Wav(name, File.ReadAllBytes(KadaMod.File(name + ".wav"))); }
            catch (Exception e) { Log.Warning("[HB.KADA] sound " + name + " " + e.Message); c = null; }
            return clips[name] = c;
        }

        // PCM16 WAV.
        static AudioClip Wav(string name, byte[] b)
        {
            int channels = 0, rate = 0, at = 12;
            while (at + 8 <= b.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(b, at, 4);
                int size = BitConverter.ToInt32(b, at + 4);
                if (id == "fmt ")
                {
                    channels = BitConverter.ToInt16(b, at + 10);
                    rate = BitConverter.ToInt32(b, at + 12);
                    if (BitConverter.ToInt16(b, at + 8) != 1 || BitConverter.ToInt16(b, at + 22) != 16) throw new InvalidDataException("not PCM16");
                }
                else if (id == "data")
                {
                    var s = new float[Math.Min(size, b.Length - at - 8) / 2];
                    for (int i = 0; i < s.Length; i++) s[i] = BitConverter.ToInt16(b, at + 8 + 2 * i) / 32768f;
                    var clip = AudioClip.Create(name, s.Length / channels, channels, rate, false);
                    clip.SetData(s, 0);
                    return clip;
                }
                at += 8 + size + (size & 1);
            }
            throw new InvalidDataException("no data chunk");
        }

        static AudioSource Source(string name, GameObject on, float volume, float range)
        {
            if (GameManager.IsDedicatedServer) return null;
            var clip = Clip(name);
            if (clip == null) return null;
            if (!mixerKnown)
            {
                mixerKnown = true;
                var prefab = DataLoader.LoadAsset<GameObject>("@:Sounds/Prefabs/AudioSource_Impact.prefab");
                var sample = prefab != null ? prefab.GetComponentInChildren<AudioSource>(true) : null;
                if (sample != null) mixer = sample.outputAudioMixerGroup;
            }
            var s = on.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.outputAudioMixerGroup = mixer;
            s.clip = clip;
            s.volume = volume;
            s.spatialBlend = range > 0 ? 1 : 0;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1;
            s.maxDistance = Math.Max(1.1f, range);
            s.dopplerLevel = 0;
            return s;
        }

        static void At(string name, Vector3 world, float volume, float range)
        {
            if (GameManager.IsDedicatedServer) return;
            var go = new GameObject("hbKadaSound");
            go.transform.position = world - Origin.position;
            var s = Source(name, go, volume, range);
            if (s != null) s.Play();
            UnityEngine.Object.Destroy(go, 2f);
        }

        internal static AudioSource Attach(string name, Transform to, float volume, float range)
        {
            var s = Source(name, to.gameObject, volume, range);
            if (s != null) s.Play();
            return s;
        }

        static string Any(string set) { return set + UnityEngine.Random.Range(1, 4); }

        internal static void Snap(Vector3 world) { At("HB_Snap", world, .4f, 14); }
        internal static void Bird(Vector3 world) { At(Any("HB_Bird_"), world, .8f, 40); }
        internal static void Crack() { At("HB_KRRK", Vector3.zero, 1, 0); }

        internal static void Block(string surface, Vector3 world)
        {
            if (surface == "metal") At(Any("HB_Metal_"), world, .7f, 35);
            else if (surface == "wood") At(Any("HB_Wood_"), world, .7f, 30);
            else At(Any("HB_Wood_"), world, .2f, 15);   // no ground recording yet: a faint knock
        }
    }
}

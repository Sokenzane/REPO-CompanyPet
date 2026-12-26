using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace CompanyPet
{
    internal enum Cue { Step, Pant, Whine, Happy, Bark, Yelp, Crunch, Snap, Dig, Latch, Cash, Refuse, Whistle, Down, Growl }

    /// <summary>
    /// Metal, paper and coins are CC0 recordings, mixed by tools/sound/make.py. The voice of the dog and the whistle
    /// are computed by the same script: short, round and quiet.
    /// </summary>
    internal static class Sfx
    {
        internal const int Count = 15;
        static readonly AudioClip[] clips = new AudioClip[Count];
        static readonly AudioSource[] voices = new AudioSource[8];
        // With the game's sliders at their default 75% (6 dB less in all), each sound is 1.4 dB below its 1.1.1 level.
        static readonly float[] gains = { .18f, .39f, .46f, .85f, .65f, .98f, .78f, .65f, .65f, .65f, .71f, .46f, .58f, .78f, .64f };
        /// <summary>The same sound again sooner than this is a repeat, not a second event.</summary>
        const float Repeat = .06f;
        static readonly float[] playedAt = new float[Count];
        static int next;

        // Some of the gains above would have to pass 1 without it.
        const float Boost = 1.3f;

        /// <summary>Louder samples. Peaks above 0.7 are rounded off instead of clipped.</summary>
        static float[] Loud(float[] samples, float boost)
        {
            var louder = new float[samples.Length];
            for (int i = 0; i < louder.Length; i++)
            {
                float x = samples[i] * boost, size = System.Math.Abs(x);
                louder[i] = size <= .7f ? x : System.Math.Sign(x) * (.7f + .3f * (float)System.Math.Tanh((size - .7f) / .3f));
            }
            return louder;
        }

        static AudioClip Clip(Cue cue)
        {
            int id = (int)cue;
            if (clips[id]) return clips[id];
            using (var r = new BinaryReader(new GZipStream(Model.Stream("sound_" + cue.ToString().ToLowerInvariant() + ".bin.gz"), CompressionMode.Decompress)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMS1") throw new InvalidDataException("sound " + cue);
                int rate = r.ReadInt32();
                var s = new float[r.ReadInt32()];
                short v = 0;
                for (int i = 0; i < s.Length; i++) s[i] = (v = unchecked((short)(v + r.ReadInt16()))) / 32768f;
                var clip = AudioClip.Create("CompanyPet." + cue, s.Length, 1, rate, false);
                clip.SetData(Loud(s, Boost), 0);
                clip.hideFlags = HideFlags.HideAndDontSave;
                return clips[id] = clip;
            }
        }

        /// <summary>The smaller the dog, the higher its voice.</summary>
        internal static float Pitch(Cue cue, Age age)
        {
            bool voice = cue == Cue.Pant || cue == Cue.Whine || cue == Cue.Happy || cue == Cue.Bark || cue == Cue.Yelp || cue == Cue.Growl;
            if (cue == Cue.Step) return age == Age.Baby ? 1.25f : age == Age.Adult ? .75f : 1;
            return !voice ? 1 : age == Age.Baby ? 1.3f : age == Age.Adult ? .78f : 1;
        }

        internal static void Play(Cue cue, Vector3 at, float gain = 1, float pitch = 1)
        {
            if (ModConfig.Volume.Value <= 0 || (int)cue >= Count) return;
            float now = Time.unscaledTime;
            if (playedAt[(int)cue] > 0 && now - playedAt[(int)cue] < Repeat)
            {
                Plugin.Log.LogWarning($"The sound {cue} was asked for twice in {(now - playedAt[(int)cue]) * 1000:0} ms: played once.");
                return;
            }
            playedAt[(int)cue] = now;
            int i = next++ % voices.Length;
            if (!voices[i])
            {
                var s = new GameObject("Company Pet sound") { hideFlags = HideFlags.DontSave }.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.dopplerLevel = 0;
                s.spatialBlend = 1;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f;
                voices[i] = s;
            }
            var voice = voices[i];
            if (AudioManager.instance && AudioManager.instance.SoundMasterGroup) voice.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup; // follows the game's volume
            voice.transform.position = at;
            voice.maxDistance = cue == Cue.Yelp || cue == Cue.Whistle || cue == Cue.Down ? 32 : cue == Cue.Bark || cue == Cue.Growl ? 22 : 13;
            voice.volume = gains[(int)cue] * gain * ModConfig.Volume.Value;
            voice.pitch = pitch * UnityEngine.Random.Range(.95f, 1.06f);
            voice.clip = Clip(cue);
            voice.Play();
        }
    }
}

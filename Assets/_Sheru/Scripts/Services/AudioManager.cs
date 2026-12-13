using UnityEngine;

namespace Sheru
{
    /// <summary>
    /// Music + SFX. Drop your own files into Assets/Resources/audio/ named:
    ///   music, jump, coin, crash, record   (any format Unity imports: .mp3 / .ogg / .wav)
    ///   optional: slide, doublejump, click, whoosh
    /// Anything missing is synthesised at startup, so the game always has sound.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        AudioSource _music, _sfx, _coinSrc;
        AudioClip _jump, _doubleJump, _coin, _crash, _record, _slide, _click, _whoosh;
        float _coinPitch = 1f;
        float _lastCoinTime;

        const int Rate = 22050;

        public void Build()
        {
            I = this;
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.volume = 0.45f;
            _sfx = gameObject.AddComponent<AudioSource>();
            _coinSrc = gameObject.AddComponent<AudioSource>();
            _coinSrc.volume = 0.55f;

            _music.clip = Load("music") ?? SynthMusic();
            _jump = Load("jump") ?? Synth(0.18f, (t, k) => Sq(Mathf.Lerp(330, 880, k) * t) * Env(k, 0.01f, 0.9f) * 0.35f);
            _doubleJump = Load("doublejump") ?? Synth(0.22f, (t, k) => Sq(Mathf.Lerp(520, 1320, k) * t) * Env(k, 0.01f, 0.9f) * 0.3f);
            _coin = Load("coin") ?? Synth(0.16f, (t, k) => Sine((k < 0.3f ? 988 : 1319) * t) * Env(k, 0.005f, 0.8f) * 0.5f);
            _crash = Load("crash") ?? Synth(0.6f, (t, k) => (Noise() * 0.8f + Sine(Mathf.Lerp(120, 40, k) * t)) * Env(k, 0.002f, 1f) * 0.6f);
            _record = Load("record") ?? Synth(1.0f, (t, k) =>
            {
                float[] notes = { 523, 659, 784, 1047 };
                int i = Mathf.Min(3, (int)(k * 5));
                return Sq(notes[i] * t) * 0.22f * Env(Mathf.Repeat(k * 5, 1), 0.01f, 0.9f) * (k < 0.8f ? 1 : (1 - k) * 5);
            });
            _slide = Load("slide") ?? Synth(0.3f, (t, k) => Noise() * Env(k, 0.05f, 1f) * 0.25f);
            _click = Load("click") ?? Synth(0.05f, (t, k) => Sine(1200 * t) * (1 - k) * 0.3f);
            _whoosh = Load("whoosh") ?? Synth(0.25f, (t, k) => Noise() * Mathf.Sin(k * Mathf.PI) * 0.2f);

            Apply();
            _music.Play();
        }

        static AudioClip Load(string name) => Resources.Load<AudioClip>("audio/" + name);

        public void Apply()
        {
            var d = SaveSystem.Data;
            _music.mute = !d.musicOn;
            _sfx.mute = _coinSrc.mute = !d.sfxOn;
        }

        public void SetMusicPitch(float p) => _music.pitch = p;
        public void Jump() => _sfx.PlayOneShot(_jump, 0.8f);
        public void DoubleJump() => _sfx.PlayOneShot(_doubleJump, 0.8f);
        public void Crash() => _sfx.PlayOneShot(_crash, 1f);
        public void Record() => _sfx.PlayOneShot(_record, 1f);
        public void Slide() => _sfx.PlayOneShot(_slide, 0.7f);
        public void Click() => _sfx.PlayOneShot(_click, 0.6f);
        public void Whoosh() => _sfx.PlayOneShot(_whoosh, 0.5f);

        /// <summary>Coin pitch climbs while you keep collecting quickly (very satisfying).</summary>
        public void Coin()
        {
            _coinPitch = Time.time - _lastCoinTime < 0.4f ? Mathf.Min(_coinPitch + 0.04f, 1.6f) : 1f;
            _lastCoinTime = Time.time;
            _coinSrc.pitch = _coinPitch;
            _coinSrc.PlayOneShot(_coin);
        }

        // ================================================================ tiny synth
        delegate float Wave(float t, float k);
        static readonly System.Random Rng = new System.Random(3);
        static float Sine(float x) => Mathf.Sin(x * 2 * Mathf.PI);
        static float Sq(float x) => Mathf.Repeat(x, 1f) < 0.5f ? 1f : -1f;
        static float Saw(float x) => Mathf.Repeat(x, 1f) * 2f - 1f;
        static float Noise() => (float)Rng.NextDouble() * 2f - 1f;
        static float Env(float k, float attack, float decayTo) =>
            k < attack ? k / attack : Mathf.Pow(1f - (k - attack) / (1f - attack), 2f) * decayTo + 0f;

        static AudioClip Synth(float seconds, Wave w)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(w(i / (float)Rate, i / (float)n), -1f, 1f);
            var clip = AudioClip.Create("synth", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// 8-bar desi-flavoured loop at 120 BPM: dhol-style kick/snare, bass and a phrygian-dominant melody.
        /// </summary>
        static AudioClip SynthMusic()
        {
            const float bpm = 120f;
            float beat = 60f / bpm;
            int bars = 8;
            float seconds = bars * 4 * beat;
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            // D phrygian dominant: D Eb F# G A Bb C
            float[] scale = { 293.66f, 311.13f, 369.99f, 392.00f, 440.00f, 466.16f, 523.25f, 587.33f };
            int[] melody = { 0, 2, 3, 4, 3, 2, 1, 0, 4, 5, 4, 3, 2, 3, 1, 0, 0, 2, 3, 4, 6, 5, 4, 3, 4, 3, 2, 1, 2, 1, 0, 0 };
            int[] bassLine = { 0, 0, 3, 4 };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float beatPos = t / beat;
                int beatIdx = (int)beatPos;
                float inBeat = beatPos - beatIdx;
                float s = 0f;

                // dhol: kick on 1 & 3 (+ syncopation), "tak" on 2 & 4
                float half = Mathf.Repeat(beatPos * 2f, 1f);
                int halfIdx = (int)(beatPos * 2f) % 8;
                if (halfIdx == 0 || halfIdx == 3 || halfIdx == 4)
                    s += Sine(Mathf.Lerp(110f, 45f, half) * half * beat * 0.5f) * Mathf.Exp(-half * 9f) * 0.55f;
                if (beatIdx % 2 == 1)
                    s += Noise() * Mathf.Exp(-inBeat * 18f) * 0.22f;
                // hi-hat on 8ths
                s += Noise() * Mathf.Exp(-half * 40f) * 0.05f;

                // bass
                int bar = (int)(beatPos / 4f) % 4;
                float bf = scale[bassLine[bar]] / 4f;
                s += Saw(bf * t) * 0.12f * (0.6f + 0.4f * Mathf.Exp(-half * 4f));

                // melody (8th notes), with a little vibrato
                int step = (int)(beatPos * 2f) % melody.Length;
                float mf = scale[melody[step]];
                float vib = 1f + Mathf.Sin(t * 2 * Mathf.PI * 5.5f) * 0.006f;
                s += (Sq(mf * vib * t) * 0.35f + Sine(mf * 2f * t) * 0.2f) * 0.18f * Mathf.Exp(-half * 2.5f);

                data[i] = Mathf.Clamp(s, -1f, 1f) * 0.8f;
            }
            var clip = AudioClip.Create("music_synth", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

#nullable enable
using System.Collections;
using UnityEngine;

namespace RotK.Game
{
    /// <summary>Small synthesized sound effects, the music playlist (ROTK1, ROTK2) and the Scripture read-aloud voice.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Sfx
    {
        public static AudioClip Dice = null!, Step = null!, Chime = null!, Flip = null!, Click = null!;
        static AudioSource _fx = null!;
        static AudioSource _music = null!;
        static AudioSource _voice = null!;
        static MonoBehaviour _host = null!;
        static Coroutine? _duck;

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("musicVolume", 0.5f);
            set { PlayerPrefs.SetFloat("musicVolume", Mathf.Clamp01(value)); if (_music != null) _music.volume = Mathf.Clamp01(value); }
        }

        public static float EffectsVolume
        {
            get => PlayerPrefs.GetFloat("fxVolume", 0.8f);
            set => PlayerPrefs.SetFloat("fxVolume", Mathf.Clamp01(value));
        }

        /// <summary>Volume of the Scripture read-aloud voice; 0 turns reading off.</summary>
        public static float VoiceVolume
        {
            get => PlayerPrefs.GetFloat("voiceVolume", 1f);
            set { PlayerPrefs.SetFloat("voiceVolume", Mathf.Clamp01(value)); if (_voice != null) _voice.volume = Mathf.Clamp01(value); }
        }

        /// <summary>
        /// Reads a Scripture card aloud (Resources/Audio/Scripture/&lt;id&gt;), ducking the music meanwhile.
        /// Returns the clip's length in seconds, or 0 when reading is off or there is no clip.
        /// </summary>
        public static float Speak(string cardId)
        {
            if (_voice == null || VoiceVolume <= 0.001f) return 0f;
            var clip = Resources.Load<AudioClip>("Audio/Scripture/" + cardId);
            if (clip == null) return 0f;
            _voice.Stop();
            _voice.clip = clip;
            _voice.volume = VoiceVolume;
            _voice.Play();
            Debug.Log($"[RotK] Reading {cardId} aloud ({clip.length:0.0} s)");
            if (_duck != null) _host.StopCoroutine(_duck);
            _duck = _host.StartCoroutine(Duck());
            return clip.length;
        }

        public static void StopVoice()
        {
            if (_voice != null) _voice.Stop();
        }

        static IEnumerator Duck()
        {
            _music.volume = MusicVolume * 0.3f;
            while (_voice.isPlaying) yield return null;
            _music.volume = MusicVolume;
            _duck = null;
        }

        public static void Init(MonoBehaviour host)
        {
            _host = host;
            _fx = host.gameObject.AddComponent<AudioSource>();
            _voice = host.gameObject.AddComponent<AudioSource>();
            _music = host.gameObject.AddComponent<AudioSource>();
            _music.volume = MusicVolume;
            const int rate = 44100;
            Dice = Make("dice", rate, 0.45f, (t, i) =>
            {
                // A few clacks of filtered noise.
                float env = 0;
                foreach (var hit in new[] { 0f, 0.09f, 0.17f, 0.26f, 0.31f })
                    if (t >= hit) env += Mathf.Exp(-(t - hit) * 70f) * (1f - hit);
                return (Random(i) * 2f - 1f) * env * 0.5f;
            });
            Step = Make("step", rate, 0.06f, (t, i) => Mathf.Sin(t * 2f * Mathf.PI * 900f) * Mathf.Exp(-t * 90f) * 0.25f);
            Chime = Make("chime", rate, 1.6f, (t, i) =>
            {
                float s = 0;
                foreach (var f in new[] { 784f, 988f, 1175f, 1568f })
                    s += Mathf.Sin(t * 2f * Mathf.PI * f) * Mathf.Exp(-t * (2.2f + f / 800f));
                return s * 0.16f * Mathf.Min(1f, t * 200f);
            });
            Flip = Make("flip", rate, 0.22f, (t, i) => (Random(i) * 2f - 1f) * Mathf.Sin(t / 0.22f * Mathf.PI) * 0.18f);
            Click = Make("click", rate, 0.04f, (t, i) => Mathf.Sin(t * 2f * Mathf.PI * 1400f) * Mathf.Exp(-t * 140f) * 0.2f);
            host.StartCoroutine(MusicLoop());
        }

        static uint _seed = 12345;

        // Play mode starts without a domain reload in this project, so statics are reset here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Dice = Step = Chime = Flip = Click = null!;
            _fx = _music = _voice = null!;
            _host = null!;
            _duck = null;
            _seed = 12345;
        }

        static float Random(int i)
        {
            _seed = _seed * 1664525u + 1013904223u;
            return (_seed >> 8) / 16777216f;
        }

        static AudioClip Make(string name, int rate, float seconds, System.Func<float, int, float> f)
        {
            int n = (int)(rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = f(i / (float)rate, i);
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (_fx != null && clip != null) _fx.PlayOneShot(clip, volume * EffectsVolume);
        }

        static IEnumerator MusicLoop()
        {
            var tracks = new[] { Resources.Load<AudioClip>("Audio/Music/ROTK1"), Resources.Load<AudioClip>("Audio/Music/ROTK2") };
            int i = 0;
            while (true)
            {
                var clip = tracks[i++ % tracks.Length];
                if (clip == null) yield break;
                _music.clip = clip;
                _music.Play();
                yield return new WaitForSecondsRealtime(clip.length + 2f);
            }
        }
    }
}

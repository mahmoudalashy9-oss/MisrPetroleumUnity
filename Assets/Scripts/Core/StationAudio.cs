using UnityEngine;
using MisrPetroleum.Core;

namespace MisrPetroleum.Core
{
    /// <summary>
    /// مولد أصوات إجرائي (Procedural SFX) بدون الحاجة لملفات صوت خارجية:
    /// صوت تموين، كاشير، رفض وقود غلط، ترقية، وضغط أزرار.
    /// </summary>
    public class StationAudio : MonoBehaviour
    {
        public static StationAudio Instance { get; private set; }
        private AudioSource _sfx;

        private AudioClip _clickClip;
        private AudioClip _cashClip;
        private AudioClip _errorClip;
        private AudioClip _fuelClip;
        private AudioClip _unlockClip;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;

            _clickClip  = CreateTone(620f, 0.06f, 0.16f, false);
            _cashClip   = CreateChime(880f, 1320f, 0.24f, 0.28f);
            _errorClip  = CreateTone(185f, 0.22f, 0.26f, true);
            _fuelClip   = CreateNoiseBurst(0.28f, 0.14f);
            _unlockClip = CreateChime(523.25f, 1046.5f, 0.36f, 0.26f);
        }

        public void PlayClick()  => Play(_clickClip);
        public void PlayCash()   => Play(_cashClip);
        public void PlayError()  => Play(_errorClip);
        public void PlayFuel()   => Play(_fuelClip);
        public void PlayUnlock() => Play(_unlockClip);

        private void Play(AudioClip clip)
        {
            if (clip == null || _sfx == null) return;
            if (GameManager.Instance != null && GameManager.Instance.Data.Muted) return;
            _sfx.PlayOneShot(clip);
        }

        private static AudioClip CreateTone(float freq, float duration, float amp, bool saw)
        {
            int sr = 22050;
            int len = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = 1f - (float)i / len;
                float phase = t * freq * Mathf.PI * 2f;
                float val = saw ? (Mathf.Repeat(t * freq, 1f) * 2f - 1f) : Mathf.Sin(phase);
                data[i] = val * env * amp;
            }
            var clip = AudioClip.Create("Tone", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChime(float f1, float f2, float duration, float amp)
        {
            int sr = 22050;
            int len = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 6.5f);
                float f = i < len * 0.4f ? f1 : f2;
                data[i] = Mathf.Sin(t * f * Mathf.PI * 2f) * env * amp;
            }
            var clip = AudioClip.Create("Chime", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurst(float duration, float amp)
        {
            int sr = 22050;
            int len = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float env = Mathf.Sin(((float)i / len) * Mathf.PI);
                data[i] = (Random.value * 2f - 1f) * env * amp * 0.45f;
            }
            var clip = AudioClip.Create("Noise", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

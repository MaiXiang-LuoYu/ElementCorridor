// ============================================================
// SfxManager.cs —— 音效管理器，对应 HTML 版 WebAudio 合成 Sfx
// 运行时代码生成 AudioClip（正弦/方波/锯齿/三角 + 噪声），
// 无需外部音频文件；可后续替换为真实音频。
// ============================================================
using UnityEngine;

namespace ElementCorridor
{
    public enum WaveType { Sine, Square, Saw, Triangle }

    public class SfxManager : MonoBehaviour
    {
        public static SfxManager I;
        [Range(0f, 1f)] public float volume = 0.7f;
        public bool muted;

        float Gain => muted ? 0f : Mathf.Clamp01(volume);

        void Awake()
        {
            I = this;
        }

        // ===== 单音 =====
        public void Tone(float freq, float dur, WaveType type = WaveType.Sine,
                         float vol = 0.25f, float slideTo = 0f)
        {
            const int sr = 44100;
            int n = Mathf.Max(1, (int)(sr * dur));
            var clip = AudioClip.Create("tone", n, 1, sr, false);
            float[] data = new float[n];
            double phase = 0;
            double ratio = slideTo != 0 ? Mathf.Max(30f, slideTo) / freq : 1.0;
            float envDecay = Mathf.Log(0.0001f / Mathf.Max(0.0002f, vol)); // 指数衰减到 0.0001

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float f = slideTo != 0 ? freq * Mathf.Pow((float)ratio, t / dur) : freq;
                phase += 2.0 * Mathf.PI * f / sr;
                float w = Wave(phase, type);
                float env = vol * Mathf.Exp(envDecay * t / dur);
                data[i] = w * env * Gain;
            }
            clip.SetData(data, 0);
            Play(clip);
        }

        // ===== 噪声 =====
        public void Noise(float dur, float vol = 0.2f)
        {
            const int sr = 44100;
            int n = Mathf.Max(1, (int)(sr * dur));
            var clip = AudioClip.Create("noise", n, 1, sr, false);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float fade = 1f - (float)i / n;
                data[i] = (Random.value * 2f - 1f) * fade * vol * Gain;
            }
            clip.SetData(data, 0);
            Play(clip);
        }

        static float Wave(double phase, WaveType type)
        {
            double p = phase % (2.0 * Mathf.PI);
            switch (type)
            {
                case WaveType.Sine: return Mathf.Sin((float)phase);
                case WaveType.Square: return p < Mathf.PI ? 1f : -1f;
                case WaveType.Saw: return (float)(2.0 * (p / (2.0 * Mathf.PI) - 0.5));
                case WaveType.Triangle:
                    float x = (float)(2.0 * (p / (2.0 * Mathf.PI)));
                    return 1f - 4f * Mathf.Abs(x - 0.5f);
                default: return 0f;
            }
        }

        void Play(AudioClip clip)
        {
            var src = new GameObject("sfx");
            src.transform.SetParent(transform);
            var a = src.AddComponent<AudioSource>();
            a.clip = clip;
            a.volume = 1f;
            a.Play();
            Destroy(src, clip.length + 0.1f);
        }

        // ===== 语义音效（对应 HTML Sfx）=====
        public void Hit() { Tone(220, 0.08f, WaveType.Square, 0.18f, 100); Noise(0.06f, 0.15f); }

        public void Mark(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: Tone(420, 0.12f, WaveType.Sine, 0.18f, 480); Tone(620, 0.16f, WaveType.Sine, 0.14f, 680); break;
                case ElementType.Ice: Tone(520, 0.12f, WaveType.Sine, 0.18f, 460); Tone(340, 0.16f, WaveType.Sine, 0.14f, 300); break;
                case ElementType.Poison: Tone(300, 0.12f, WaveType.Sine, 0.18f, 340); Tone(380, 0.16f, WaveType.Sine, 0.14f, 420); break;
                case ElementType.Thunder: Tone(660, 0.12f, WaveType.Sine, 0.18f, 720); Tone(900, 0.16f, WaveType.Sine, 0.14f, 960); break;
                case ElementType.Wind: Tone(520, 0.12f, WaveType.Sine, 0.18f, 600); Tone(760, 0.16f, WaveType.Sine, 0.14f, 820); break;
                case ElementType.Light: Tone(700, 0.12f, WaveType.Sine, 0.18f, 760); Tone(900, 0.16f, WaveType.Sine, 0.14f, 960); break;
            }
        }

        public void Reaction(string name)
        {
            if (name == "过载") { Tone(180, 0.3f, WaveType.Saw, 0.28f, 60); Noise(0.3f, 0.28f); }
            else if (name == "超导") { Tone(500, 0.25f, WaveType.Triangle, 0.22f, 200); Noise(0.2f, 0.18f); }
            else if (name == "电解") { Tone(280, 0.28f, WaveType.Saw, 0.24f, 140); }
            else { Tone(440, 0.22f, WaveType.Triangle, 0.22f, 600); Tone(660, 0.2f, WaveType.Sine, 0.15f, 760); }
        }

        public void EnemyHit() { Tone(160, 0.14f, WaveType.Saw, 0.22f, 120); Noise(0.1f, 0.18f); }
        public void Heal() { Tone(520, 0.18f, WaveType.Sine, 0.2f, 640); Tone(780, 0.22f, WaveType.Sine, 0.15f, 860); }
        public void Shield() { Tone(600, 0.15f, WaveType.Triangle, 0.18f, 680); }
        public void Card() { Tone(880, 0.08f, WaveType.Sine, 0.16f, 960); }
        AudioClip _clickClip;
        AudioSource _uiSource;
        int _lastClickFrame = -1;

        public void Click()
        {
            // Controls and their actions can both request feedback in the same frame.
            if (muted || volume <= 0f || _lastClickFrame == Time.frameCount) return;
            _lastClickFrame = Time.frameCount;
            if (_clickClip == null)
            {
                const int sr = 44100;
                const float duration = 0.055f;
                var samples = new float[(int)(sr * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sr;
                    float phase = 2f * Mathf.PI * (470f * t - 650f * t * t);
                    float attack = Mathf.Clamp01(t / 0.004f);
                    float release = Mathf.Clamp01((duration - t) / 0.008f);
                    samples[i] = (Mathf.Sin(phase) + 0.12f * Mathf.Sin(phase * 2f))
                        * attack * release * Mathf.Exp(-70f * t) * 0.075f;
                }
                _clickClip = AudioClip.Create("ui_soft_click", samples.Length, 1, sr, false);
                _clickClip.SetData(samples, 0);
            }
            if (_uiSource == null)
            {
                _uiSource = gameObject.AddComponent<AudioSource>();
                _uiSource.playOnAwake = false;
                _uiSource.spatialBlend = 0f;
                _uiSource.ignoreListenerPause = true;
            }
            _uiSource.PlayOneShot(_clickClip, Gain);
        }

        void OnDestroy()
        {
            if (_clickClip != null) Destroy(_clickClip);
            if (I == this) I = null;
        }
        public void Buy() { Tone(523, 0.08f, WaveType.Sine, 0.18f, 659); Tone(784, 0.12f, WaveType.Sine, 0.16f, 988); }
        public void Charge() { Tone(140, 0.5f, WaveType.Saw, 0.2f, 80); Noise(0.4f, 0.15f); }

        public void Win()
        {
            float[] notes = { 523, 659, 784, 1046 };
            for (int i = 0; i < notes.Length; i++)
            {
                int idx = i;
                Delay(() => Tone(notes[idx], 0.4f, WaveType.Sine, 0.2f), idx * 0.16f);
            }
        }

        public void Lose()
        {
            float[] notes = { 392, 330, 262, 196 };
            for (int i = 0; i < notes.Length; i++)
            {
                int idx = i;
                Delay(() => Tone(notes[idx], 0.4f, WaveType.Sine, 0.18f), idx * 0.18f);
            }
        }

        System.Collections.IEnumerator DelayRoutine(System.Action a, float t)
        {
            yield return new WaitForSeconds(t);
            a();
        }

        void Delay(System.Action a, float t)
        {
            StartCoroutine(DelayRoutine(a, t));
        }
    }
}

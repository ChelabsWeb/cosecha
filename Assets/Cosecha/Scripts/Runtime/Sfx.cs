// Sonido sintetizado (mismos tonos que el prototipo web): clips generados al arrancar, sin archivos.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class Sfx : MonoBehaviour
    {
        public bool muted;
        const int SR = 44100;
        AudioSource one, vac;
        AudioLowPassFilter vacLp;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        float vacGain;

        enum Wave { Sine, Triangle, Square, Saw }

        void Awake()
        {
            one = gameObject.AddComponent<AudioSource>(); one.playOnAwake = false; one.spatialBlend = 0;
            var vgo = new GameObject("Aspiradora"); vgo.transform.SetParent(transform, false);
            vac = vgo.AddComponent<AudioSource>(); vac.loop = true; vac.playOnAwake = false; vac.volume = 0; vac.clip = Noise(2f, "vacloop");
            vacLp = vgo.AddComponent<AudioLowPassFilter>(); vacLp.cutoffFrequency = 600; vacLp.lowpassResonanceQ = 1.4f;
            vac.Play();
        }

        AudioClip Tone(float f, float dur, Wave w, float vol, float slideTo = 0)
        {
            string key = $"t{f:0}_{dur:0.00}_{w}_{vol:0.000}_{slideTo:0}";
            if (cache.TryGetValue(key, out var c)) return c;
            int n = Mathf.CeilToInt(dur * SR); var data = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, k = t / dur;
                float freq = slideTo > 0 ? Mathf.Lerp(f, slideTo, k) : f;
                ph += freq / SR; float x = (float)(ph - System.Math.Floor(ph));
                float s = w == Wave.Sine ? Mathf.Sin(x * Mathf.PI * 2) : w == Wave.Triangle ? 1 - 4 * Mathf.Abs(x - 0.5f) : w == Wave.Square ? (x < 0.5f ? 1 : -1) * 0.6f : (2 * x - 1) * 0.7f;
                float env = Mathf.Min(1, t / 0.005f) * Mathf.Exp(-k * 5f);
                data[i] = s * env * vol;
            }
            c = AudioClip.Create(key, n, 1, SR, false); c.SetData(data, 0); cache[key] = c; return c;
        }

        AudioClip Hiss(float cutoff, float dur, float vol)
        {
            string key = $"h{cutoff:0}_{dur:0.00}_{vol:0.00}";
            if (cache.TryGetValue(key, out var c)) return c;
            int n = Mathf.CeilToInt(dur * SR); var data = new float[n];
            float a = Mathf.Clamp01(2 * Mathf.PI * cutoff / SR), y = 0;
            var rnd = new System.Random(n);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; y += a * ((float)rnd.NextDouble() * 2 - 1 - y);
                data[i] = y * vol * Mathf.Min(1, t / 0.004f) * Mathf.Exp(-t / dur * 4) * 2.5f;
            }
            c = AudioClip.Create(key, n, 1, SR, false); c.SetData(data, 0); cache[key] = c; return c;
        }

        // aire que sube y baja (pico: en qué parte de la duración está lo más fuerte): soplidos, pitadas, latigazos
        AudioClip Aire(float cutoff, float dur, float vol, float pico)
        {
            string key = $"a{cutoff:0}_{dur:0.00}_{vol:0.000}_{pico:0.00}";
            if (cache.TryGetValue(key, out var c)) return c;
            int n = Mathf.CeilToInt(dur * SR); var data = new float[n];
            float a = Mathf.Clamp01(2 * Mathf.PI * cutoff / SR), y = 0;
            var rnd = new System.Random(n + 3);
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n; y += a * ((float)rnd.NextDouble() * 2 - 1 - y);
                float env = k < pico ? Mathf.SmoothStep(0, 1, k / pico) : Mathf.SmoothStep(1, 0, (k - pico) / (1 - pico));
                data[i] = y * vol * env * 2.5f;
            }
            c = AudioClip.Create(key, n, 1, SR, false); c.SetData(data, 0); cache[key] = c; return c;
        }

        AudioClip Noise(float dur, string key)
        {
            int n = Mathf.CeilToInt(dur * SR); var data = new float[n]; var rnd = new System.Random(7); float y = 0;
            for (int i = 0; i < n; i++) { y = y * 0.6f + ((float)rnd.NextDouble() * 2 - 1) * 0.4f; data[i] = y; }
            // empalme sin clic
            for (int i = 0; i < 2000; i++) { float k = i / 2000f; data[n - 1 - i] = data[n - 1 - i] * k + data[i] * (1 - k); }
            var c = AudioClip.Create(key, n, 1, SR, false); c.SetData(data, 0); return c;
        }

        void Play(AudioClip c, float delay = 0)
        {
            if (muted || !c) return;
            if (delay <= 0) one.PlayOneShot(c);
            else StartCoroutine(Later(c, delay));
        }
        System.Collections.IEnumerator Later(AudioClip c, float d) { yield return new WaitForSeconds(d); if (!muted) one.PlayOneShot(c); }

        public void Cash(int i) { float f = 520 * Mathf.Pow(2, Mathf.Min(i, 24) / 12f); Play(Tone(f, 0.12f, Wave.Triangle, 0.12f)); Play(Tone(f * 2, 0.08f, Wave.Sine, 0.04f)); }
        // Raza nueva: el arpegio de la compra, más largo y con la octava arriba sostenida.
        public void NuevaRaza() { int[] st = { 0, 4, 7, 12, 16, 19 }; for (int i = 0; i < st.Length; i++) Play(Tone(392 * Mathf.Pow(2, st[i] / 12f), i == st.Length - 1 ? 0.6f : 0.18f, Wave.Triangle, 0.14f), i * 0.075f); }
        public void Buy() { int[] st = { 0, 4, 7, 12 }; for (int i = 0; i < 4; i++) Play(Tone(440 * Mathf.Pow(2, st[i] / 12f), 0.16f, Wave.Triangle, 0.13f), i * 0.055f); }
        // timba
        public void DadoTick(float k) => Play(Tone(1500 + k * 900, 0.025f, Wave.Square, 0.045f, 900));
        public void DadoCae(Jugada j)
        {
            Play(Tone(180, 0.09f, Wave.Triangle, 0.2f, 90));
            switch (j)
            {
                case Jugada.Pifia: { int[] st = { 0, -3, -6, -10 }; for (int i = 0; i < 4; i++) Play(Tone(330 * Mathf.Pow(2, st[i] / 12f), 0.2f, Wave.Triangle, 0.12f), 0.1f + i * 0.12f); break; }
                case Jugada.Pierde: Play(Tone(260, 0.22f, Wave.Triangle, 0.1f, 200), 0.1f); break;
                case Jugada.Empata: Play(Tone(440, 0.14f, Wave.Triangle, 0.1f), 0.1f); break;
                case Jugada.Gana: case Jugada.Grande: { int[] st = { 0, 4, 7, 12 }; for (int i = 0; i < 4; i++) Play(Tone(523 * Mathf.Pow(2, st[i] / 12f), 0.16f, Wave.Triangle, 0.13f), 0.1f + i * 0.055f); break; }
                default: NuevaRaza(); Gold(); break;
            }
        }

        // fumar
        // fumar: llevar la mano, encendedor, la brasa que agarra, pitada, largar el humo, anillos y tirar la colilla
        public void Llevar() => Play(Aire(1300, 0.22f, 0.045f, 0.4f));
        public void Encendedor() { Play(Hiss(5200, 0.06f, 0.16f)); Play(Tone(2600, 0.02f, Wave.Square, 0.035f, 1500)); Play(Aire(520, 0.45f, 0.06f, 0.12f), 0.04f); }
        public void Prender() { float[] d = { 0f, 0.06f, 0.13f, 0.19f, 0.27f }; foreach (var x in d) Play(Hiss(6500, 0.018f, 0.13f), x); Play(Aire(900, 0.4f, 0.04f, 0.3f)); }
        public void Pitada() { Play(Aire(1100, 0.68f, 0.07f, 0.8f)); float[] d = { 0.18f, 0.31f, 0.43f, 0.52f, 0.6f }; foreach (var x in d) Play(Hiss(7000, 0.014f, 0.1f), x); }
        public void Largar() => Play(Aire(620, 0.9f, 0.08f, 0.18f));
        public void Anillo() => Play(Aire(800, 0.16f, 0.05f, 0.25f));
        public void Tirar() => Play(Aire(2600, 0.16f, 0.06f, 0.35f));
        public void Tos(float fuerza = 1f)
        {
            int n = fuerza > 0.7f ? 4 : 2;
            for (int i = 0; i < n; i++)
            {
                float d = i * 0.24f + Random.Range(0f, 0.05f);
                Play(Hiss(1100 + i * 80, 0.13f, 0.26f * fuerza), d);
                Play(Tone(150 + Random.Range(-15f, 15f), 0.11f, Wave.Triangle, 0.14f * fuerza, 95), d);
            }
        }
        public void Thud() => Play(Tone(150, 0.18f, Wave.Sine, 0.25f, 70));
        public void Gold() { int[] st = { 0, 7, 12, 19 }; for (int i = 0; i < 4; i++) { Play(Tone(880 * Mathf.Pow(2, st[i] / 12f), 0.22f, Wave.Triangle, 0.1f), i * 0.045f); Play(Tone(1760 * Mathf.Pow(2, st[i] / 12f), 0.12f, Wave.Sine, 0.03f), i * 0.045f); } }
        public void Snip() { Play(Hiss(5200, 0.05f, 0.28f)); Play(Tone(1900, 0.04f, Wave.Square, 0.035f, 900)); }
        public void Justo() { Play(Tone(1320, 0.14f, Wave.Triangle, 0.1f)); Play(Tone(1320 * Mathf.Pow(2, 7 / 12f), 0.14f, Wave.Triangle, 0.1f), 0.06f); }
        public void Pop() { Play(Tone(320, 0.09f, Wave.Sine, 0.22f, 120)); Play(Hiss(1800, 0.06f, 0.12f)); }
        public void Shot() => Play(Tone(260, 0.07f, Wave.Triangle, 0.12f, 520));
        public void Gulp(float fill) => Play(Tone(300 + fill * 500, 0.06f, Wave.Sine, 0.12f, 200 + fill * 300));

        // la voz del Gordo: un "bla" grave por sílaba
        static readonly float[] VoicePitch = { 112, 122, 134, 146, 158, 172 };
        public float voz = 1f;   // el pegue de Dame Más Gasolina le sube la voz al Gordo
        public void Voice(int i)
        {
            float f = VoicePitch[Mathf.Clamp(i, 0, VoicePitch.Length - 1)] * voz;
            Play(Tone(f, 0.085f, Wave.Triangle, 0.16f, f * 0.82f));
            Play(Tone(f * 2.02f, 0.06f, Wave.Sine, 0.05f, f * 1.7f));
        }

        public void SetVacuum(bool on, float prog)
        {
            float target = on && !muted ? 0.35f : 0f;
            vacGain = Mathf.MoveTowards(vacGain, target, Time.unscaledDeltaTime * 4f);
            vac.volume = vacGain;
            vacLp.cutoffFrequency = Mathf.Lerp(vacLp.cutoffFrequency, prog > 0 ? 700 + prog * 900 : 600, 0.15f);
        }
    }
}

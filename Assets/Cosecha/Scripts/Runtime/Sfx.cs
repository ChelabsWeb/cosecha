// Sonido sintetizado (mismos tonos que el prototipo web): clips generados al arrancar, sin archivos.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Sfx : MonoBehaviour
    {
        public bool muted;
        // Línea hud: el volumen de los efectos (Opciones → Sonido). Cada fuente multiplica su ganancia por esto.
        static float Vol => Ajustes.Vol(Opciones.Actual.volEfectos);
        const int SR = 44100;
        AudioSource one, vac, agua, zumbido;
        float dronGain;
        AudioLowPassFilter vacLp;
        float aguaGain;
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
            var ago = new GameObject("Manguera"); ago.transform.SetParent(transform, false);
            agua = ago.AddComponent<AudioSource>(); agua.loop = true; agua.playOnAwake = false; agua.volume = 0; agua.clip = Noise(2f, "agualoop");
            var alp = ago.AddComponent<AudioLowPassFilter>(); alp.cutoffFrequency = 2600; alp.lowpassResonanceQ = 0.8f;
            ago.AddComponent<AudioHighPassFilter>().cutoffFrequency = 900;
            agua.Play();
            var dgo = new GameObject("Dron"); dgo.transform.SetParent(transform, false);
            zumbido = dgo.AddComponent<AudioSource>(); zumbido.loop = true; zumbido.playOnAwake = false; zumbido.volume = 0; zumbido.clip = Zumbido();
            dgo.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2200;
            zumbido.Play();
            var mgo = new GameObject("Montacargas"); mgo.transform.SetParent(transform, false);
            motor = mgo.AddComponent<AudioSource>(); motor.loop = true; motor.playOnAwake = false; motor.volume = 0; motor.clip = Noise(2f, "motorloop");
            motorLp = mgo.AddComponent<AudioLowPassFilter>(); motorLp.cutoffFrequency = 260; motorLp.lowpassResonanceQ = 2.2f;
            motor.Play();
        }

        // El montacargas (Cueva.cs): un rumor grave que sube con la velocidad, el arranque con cadena y la llegada.
        AudioSource motor; AudioLowPassFilter motorLp; float motorGain;
        public void SetMontacargas(float v)
        {
            float target = muted ? 0f : 0.32f * Mathf.Clamp01(v / Cueva.Vmax + (v > 0.05f ? 0.25f : 0));
            motorGain = Mathf.MoveTowards(motorGain, target, Time.unscaledDeltaTime * 0.9f);
            motor.volume = motorGain * Vol;
            motorLp.cutoffFrequency = 220 + 380 * Mathf.Clamp01(v / Cueva.Vmax);
            motor.pitch = 0.7f + 0.25f * Mathf.Clamp01(v / Cueva.Vmax);
        }
        public void MontacargasArranca()
        {
            Play(Tone(95, 0.22f, Wave.Square, 0.08f, 70));
            for (int i = 0; i < 6; i++) Play(Tone(1900 + 140 * (i % 3), 0.025f, Wave.Square, 0.03f, 1200), 0.05f + i * 0.06f);
            Play(Hiss(1200, 0.3f, 0.06f), 0.04f);
        }
        public void MontacargasLlega() { Play(Tone(110, 0.2f, Wave.Sine, 0.3f, 60)); Play(Hiss(900, 0.12f, 0.1f)); Campanita(); }
        // Una gota con eco: el plic y dos rebotes más bajos y lejanos.
        public void Gota(float vol)
        {
            float f = Random.Range(1500f, 2300f);
            for (int i = 0; i < 3; i++) PlayVol(Tone(f, 0.07f, Wave.Sine, 0.09f, f * 0.55f), vol * (i == 0 ? 1f : 0.35f / i), i * 0.23f);
        }

        // El zumbido del dron: dos sierras casi iguales que baten y la octava. Un segundo justo, así el loop no tiene costura.
        AudioClip Zumbido()
        {
            var data = new float[SR];
            var rnd = new System.Random(5); float y = 0;
            for (int i = 0; i < SR; i++)
            {
                float t = i / (float)SR;
                float s1 = 2 * (t * 168 % 1) - 1, s2 = 2 * (t * 171 % 1) - 1, s3 = Mathf.Sin(2 * Mathf.PI * 336 * t);
                y += 0.08f * ((float)rnd.NextDouble() * 2 - 1 - y);
                data[i] = (0.32f * s1 + 0.28f * s2 + 0.18f * s3 + 0.6f * y) * (0.85f + 0.15f * Mathf.Sin(2 * Mathf.PI * 6 * t));
            }
            var c = AudioClip.Create("zumbido", SR, 1, SR, false); c.SetData(data, 0); return c;
        }

        // dist < 0: no hay dron (o estás en la casa). Suena más cerca más fuerte, y más agudo cuando lleva algo.
        public void SetDron(float dist, bool cargado)
        {
            float target = dist < 0 || muted ? 0f : 0.13f * Mathf.Clamp01(1 - dist / 26f);
            dronGain = Mathf.MoveTowards(dronGain, target, Time.unscaledDeltaTime * 0.6f);
            zumbido.volume = dronGain * Vol;
            zumbido.pitch = Mathf.MoveTowards(zumbido.pitch, cargado ? 1.12f : 1f, Time.unscaledDeltaTime * 0.5f);
        }

        // caño de vacío: el chupón de la boca, el golpe del bulto al llegar a la tolva y el clac de la garra del dron
        public void Chupon(float fuerza) { Play(Aire(520, 0.24f, 0.08f + 0.04f * fuerza, 0.12f)); Play(Tone(150, 0.12f, Wave.Sine, 0.16f + 0.06f * fuerza, 60)); }
        public void CanoLlega(float dist) { float v = Mathf.Clamp01(1 - dist / 30f); PlayVol(Tone(110, 0.14f, Wave.Sine, 0.2f, 70), v); PlayVol(Aire(700, 0.2f, 0.06f, 0.2f), v); }
        public void Enganche(float dist) { float v = Mathf.Clamp01(1 - dist / 25f); PlayVol(Tone(1500, 0.03f, Wave.Square, 0.04f, 900), v); PlayVol(Tone(900, 0.04f, Wave.Triangle, 0.07f, 600), v, 0.05f); }

        // el chorro de la manguera (siseo agudo) mientras regás
        public void SetAgua(bool on)
        {
            aguaGain = Mathf.MoveTowards(aguaGain, on && !muted ? 0.3f : 0f, Time.unscaledDeltaTime * 5f);
            agua.volume = aguaGain * Vol;
            agua.pitch = 1f + 0.04f * Mathf.Sin(Time.time * 7f);
        }

        // sacar o guardar la manguera
        public void Cambio() => Play(Tone(520, 0.05f, Wave.Triangle, 0.08f, 380));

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
            one.volume = Vol;
            if (delay <= 0) one.PlayOneShot(c);
            else StartCoroutine(Later(c, delay));
        }
        System.Collections.IEnumerator Later(AudioClip c, float d, float vol = 1) { yield return new WaitForSeconds(d); one.volume = Vol; if (!muted) one.PlayOneShot(c, vol); }
        void PlayVol(AudioClip c, float vol, float delay = 0)
        {
            if (muted || !c || vol <= 0.01f) return;
            one.volume = Vol;
            if (delay <= 0) one.PlayOneShot(c, vol);
            else StartCoroutine(Later(c, delay, vol));
        }

        // ---------- cotorras y gomera (Cotorras.cs) ----------
        // El grito de la cotorra: un chillido áspero que cae (cuadrada + sierra, con un temblor rápido que lo raspa).
        AudioClip Grito(int v)
        {
            string key = "grito" + v;
            if (cache.TryGetValue(key, out var c)) return c;
            var rnd = new System.Random(77 + v * 13);
            float dur = 0.1f + 0.06f * (float)rnd.NextDouble();
            float f0 = 1900 + 800 * (float)rnd.NextDouble(), f1 = f0 * (0.68f + 0.22f * (float)rnd.NextDouble());
            int n = Mathf.CeilToInt(dur * SR); var data = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, k = t / dur;
                float f = Mathf.Lerp(f0, f1, k * k) * (1 + 0.05f * Mathf.Sin(2 * Mathf.PI * 41 * t));
                ph += f / SR; float x = (float)(ph - System.Math.Floor(ph));
                float s = (x < 0.5f ? 0.5f : -0.5f) + (2 * x - 1) * 0.45f;
                float am = 0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * 97 * t);
                float env = Mathf.Min(1, t / 0.008f) * Mathf.Pow(1 - k, 0.6f);
                data[i] = s * am * env * 0.11f;
            }
            c = AudioClip.Create(key, n, 1, SR, false); c.SetData(data, 0); cache[key] = c; return c;
        }

        // n gritos de la bandada, desparramados en un rato (vol: 1 al lado tuyo, 0 lejos)
        public void Cotorras(float vol, int n)
        {
            for (int i = 0; i < n; i++) PlayVol(Grito(Random.Range(0, 5)), vol * Random.Range(0.6f, 1f), i == 0 ? 0 : Random.Range(0.05f, 0.9f));
        }
        public void Picotazo(float vol) { PlayVol(Hiss(4200, 0.018f, 0.12f), vol); PlayVol(Tone(1300, 0.02f, Wave.Square, 0.03f, 800), vol); }
        public void Estirar() => Play(Tone(150, 0.4f, Wave.Saw, 0.035f, 260));
        public void Gomera(float tension) { Play(Tone(240 + 120 * tension, 0.12f, Wave.Triangle, 0.14f, 110)); Play(Aire(2600, 0.2f, 0.05f + 0.05f * tension, 0.12f)); }
        public void Piedra(float vol) { PlayVol(Tone(170, 0.07f, Wave.Sine, 0.16f, 80), vol); PlayVol(Hiss(1400, 0.05f, 0.1f), vol); }
        public void Pedrada() { Play(Tone(760, 0.05f, Wave.Triangle, 0.12f, 420)); PlayVol(Grito(5), 1f, 0.02f); PlayVol(Grito(6), 0.8f, 0.14f); }
        public void Pluma() { Play(Tone(1320, 0.14f, Wave.Sine, 0.08f)); Play(Tone(1760, 0.2f, Wave.Sine, 0.07f), 0.07f); Play(Aire(3000, 0.25f, 0.03f, 0.3f)); }

        public void Cash(int i) { float f = 520 * Mathf.Pow(2, Mathf.Min(i, 24) / 12f); Play(Tone(f, 0.12f, Wave.Triangle, 0.12f)); Play(Tone(f * 2, 0.08f, Wave.Sine, 0.04f)); }
        // Raza nueva: el arpegio de la compra, más largo y con la octava arriba sostenida.
        public void NuevaRaza() { int[] st = { 0, 4, 7, 12, 16, 19 }; for (int i = 0; i < st.Length; i++) Play(Tone(392 * Mathf.Pow(2, st[i] / 12f), i == st.Length - 1 ? 0.6f : 0.18f, Wave.Triangle, 0.14f), i * 0.075f); }
        public void Buy() { int[] st = { 0, 4, 7, 12 }; for (int i = 0; i < 4; i++) Play(Tone(440 * Mathf.Pow(2, st[i] / 12f), 0.16f, Wave.Triangle, 0.13f), i * 0.055f); }
        // timba
        // Cartas: un roce de papel por carta, un poco corridas si salen varias juntas.
        // Fichas de cerámica que caen en una pila: un clac seco y agudo por ficha (hasta cinco), apenas desparejos.
        public void Ficha(int n) { n = Mathf.Clamp(n, 1, 5); for (int i = 0; i < n; i++) { float f = 2300 + 260 * ((i * 7) % 5); Play(Tone(f, 0.03f, Wave.Triangle, 0.07f, f * 0.7f), i * 0.045f); Play(Hiss(6200, 0.012f, 0.06f), i * 0.045f); } }
        public void Carta(int n) { for (int i = 0; i < n; i++) Play(Hiss(3600 + 400 * i, 0.045f, 0.13f), i * 0.09f); }
        // Fin de la mano de blackjack según cuánto paga (2,5 blackjack · 2 gana · 1 empate · 0 pierde).
        public void BjFin(float paga)
        {
            if (paga >= 2.5f) Gold();
            else if (paga >= 2f) Buy();
            else if (paga >= 1f) Play(Tone(520, 0.14f, Wave.Triangle, 0.1f));
            else Thud();
        }
        public void DadoTick(float k) => Play(Tone(1500 + k * 900, 0.025f, Wave.Square, 0.045f, 900));
        // El d20 de la casa pega en el paño (k: 1 el primer bote, más bajo los siguientes) y la puerta de la casa.
        public void DadoBote(float k) { Play(Tone(640 + 380 * k, 0.035f, Wave.Triangle, 0.05f + 0.07f * k, 420)); Play(Hiss(2600, 0.025f, 0.05f + 0.06f * k)); }
        public void Puerta() { Play(Tone(210, 0.38f, Wave.Triangle, 0.07f, 150)); Play(Tone(330, 0.22f, Wave.Sine, 0.04f, 260), 0.08f); Play(Tone(95, 0.12f, Wave.Sine, 0.22f, 60), 0.34f); }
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
        // salto de valla: resorte que sube y aire; al caer, golpe de tierra
        public void Resorte() { Play(Tone(180, 0.32f, Wave.Triangle, 0.16f, 720)); Play(Tone(360, 0.2f, Wave.Sine, 0.06f, 1100), 0.03f); Play(Aire(1600, 0.4f, 0.05f, 0.3f), 0.05f); }
        // Chef Churri: el tiro (aire que corta) y la red cuando entra; el ladrillo cuando pega afuera.
        public void Patada() { Play(Tone(105, 0.1f, Wave.Sine, 0.3f, 55)); Play(Hiss(1500, 0.05f, 0.14f)); }
        public void Raqueta() { Play(Tone(820, 0.05f, Wave.Triangle, 0.12f, 420)); Play(Hiss(3400, 0.05f, 0.12f)); }
        public void Swish() { Play(Aire(2600, 0.28f, 0.07f, 0.2f)); Play(Tone(700, 0.18f, Wave.Sine, 0.04f, 1300)); }
        public void Red() { Play(Aire(5200, 0.22f, 0.09f, 0.05f)); Play(Tone(1320, 0.12f, Wave.Sine, 0.05f, 1500), 0.02f); }
        public void Ladrillo() { Play(Tone(140, 0.2f, Wave.Square, 0.1f, 90)); Play(Hiss(700, 0.12f, 0.14f)); }
        public void Caida() { Play(Tone(120, 0.16f, Wave.Sine, 0.28f, 60)); Play(Hiss(900, 0.09f, 0.1f)); }
        // la deuda y los encargos (tanda 5)
        public void Campanita() { Play(Tone(1568, 0.5f, Wave.Sine, 0.09f)); Play(Tone(2093, 0.45f, Wave.Sine, 0.06f), 0.12f); }
        public void EncargoBien() { int[] st = { 0, 4, 7, 12, 16 }; for (int i = 0; i < st.Length; i++) Play(Tone(523 * Mathf.Pow(2, st[i] / 12f), i == st.Length - 1 ? 0.35f : 0.12f, Wave.Triangle, 0.12f), i * 0.06f); Play(Aire(6000, 0.2f, 0.05f, 0.04f), 0.25f); }
        public void EncargoMal() { Play(Tone(330, 0.22f, Wave.Triangle, 0.11f, 300)); Play(Tone(247, 0.4f, Wave.Triangle, 0.11f, 220), 0.2f); }
        public void Meta() { int[] st = { 0, 7, 12, 16, 19, 24 }; for (int i = 0; i < st.Length; i++) Play(Tone(349 * Mathf.Pow(2, st[i] / 12f), i == st.Length - 1 ? 0.9f : 0.16f, Wave.Triangle, 0.14f), i * 0.09f); Campanita(); }   // una meta de cogollos (Metas.cs)
        public void Sello() { Play(Tone(120, 0.16f, Wave.Sine, 0.28f, 60)); Play(Aire(1800, 0.08f, 0.08f, 0.01f)); Buy(); }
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
            vac.volume = vacGain * Vol;
            vacLp.cutoffFrequency = Mathf.Lerp(vacLp.cutoffFrequency, prog > 0 ? 700 + prog * 900 : 600, 0.15f);
        }
    }
}

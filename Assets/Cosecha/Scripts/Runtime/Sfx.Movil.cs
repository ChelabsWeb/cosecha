// Línea movil: los sonidos de la bici y del cuatriciclo (Vehiculos.cs). Mismo sintetizador que el resto: sin archivos.
// El rodar y el motor son bucles que se apagan solos si el juego deja de avisar (pausa, menú), como el montacargas.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Sfx
    {
        AudioSource goma, motorV; AudioLowPassFilter gomaLp, motorVLp;
        float gomaGain, motorVGain, rodarK, rodarMetros, ticEn;
        int rodarFrame = -10; Vehiculo rodarV;

        // Cada cuadro que vas arriba: qué vehículo, qué tan a fondo (0..1) y los metros andados (para el tic de la rueda libre).
        public void SetRodar(Vehiculo v, float k, float metros)
        {
            if (v != rodarV) ticEn = metros;
            rodarV = v; rodarK = Mathf.Clamp01(k); rodarMetros = metros; rodarFrame = Time.frameCount;
        }

        void ArmarRodar()
        {
            var g = new GameObject("Rodar"); g.transform.SetParent(transform, false);
            goma = g.AddComponent<AudioSource>(); goma.loop = true; goma.playOnAwake = false; goma.volume = 0; goma.clip = Noise(2f, "gomaloop");
            gomaLp = g.AddComponent<AudioLowPassFilter>(); gomaLp.cutoffFrequency = 700; gomaLp.lowpassResonanceQ = 0.9f;
            g.AddComponent<AudioHighPassFilter>().cutoffFrequency = 260;
            goma.Play();
            var m = new GameObject("MotorCuatri"); m.transform.SetParent(transform, false);
            motorV = m.AddComponent<AudioSource>(); motorV.loop = true; motorV.playOnAwake = false; motorV.volume = 0; motorV.clip = MotorLoop();
            motorVLp = m.AddComponent<AudioLowPassFilter>(); motorVLp.cutoffFrequency = 900; motorVLp.lowpassResonanceQ = 1.2f;
            motorV.Play();
        }

        // Un motor chico de cuatro tiempos: diente de sierra grave con su octava y un temblor parejo. Un segundo justo,
        // con frecuencias enteras, para que empalme sin clic.
        AudioClip MotorLoop()
        {
            int n = SR; var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float x = t * 46f; x -= Mathf.Floor(x);
                float s = (2 * x - 1) * 0.55f + Mathf.Sin(2 * Mathf.PI * 92f * t) * 0.3f + (x < 0.18f ? 0.35f : -0.08f);
                data[i] = s * (0.78f + 0.22f * Mathf.Sin(2 * Mathf.PI * 23f * t)) * 0.5f;
            }
            var c = AudioClip.Create("motorcuatri", n, 1, SR, false); c.SetData(data, 0); return c;
        }

        void LateUpdate()
        {
            MarTick();   // Sfx.Mar.cs
            if (!goma) { if (rodarFrame < 0) return; ArmarRodar(); }
            bool vivo = !muted && Time.frameCount - rodarFrame <= 1 && rodarV != Vehiculo.Ninguno;
            float dt = Time.unscaledDeltaTime, k = rodarK;
            gomaGain = Mathf.MoveTowards(gomaGain, vivo ? (rodarV == Vehiculo.Bici ? 0.11f : 0.07f) * k : 0, dt * 0.7f);
            goma.volume = gomaGain * Vol; goma.pitch = 0.7f + 0.6f * k; gomaLp.cutoffFrequency = 500 + 2400 * k;
            motorVGain = Mathf.MoveTowards(motorVGain, vivo && rodarV == Vehiculo.Cuatri ? 0.07f + 0.13f * k : 0, dt * 0.9f);
            motorV.volume = motorVGain * Vol; motorV.pitch = 0.72f + 0.9f * k; motorVLp.cutoffFrequency = 700 + 1500 * k;
            // la rueda libre de la bici: un tic cada tanto, más seguido cuanto más rápido
            if (vivo && rodarV == Vehiculo.Bici && rodarMetros - ticEn >= TicCada)
            {
                ticEn = rodarMetros;
                PlayVol(Tone(2600, 0.014f, Wave.Square, 0.05f, 1700), 0.35f + 0.4f * k);
            }
        }
        const float TicCada = 0.55f;   // metros entre un tic y el siguiente

        public void Subir(Vehiculo v)
        {
            if (v == Vehiculo.Bici) { Play(Tone(420, 0.06f, Wave.Triangle, 0.1f, 260)); Play(Hiss(2400, 0.05f, 0.1f), 0.05f); Play(Tone(2100, 0.25f, Wave.Sine, 0.05f), 0.12f); }
            else { Play(Tone(52, 0.5f, Wave.Saw, 0.16f, 120)); for (int i = 0; i < 5; i++) Play(Tone(180, 0.035f, Wave.Square, 0.05f, 90), i * 0.055f); Play(Hiss(900, 0.3f, 0.06f), 0.22f); }
        }
        public void Bajar(Vehiculo v)
        {
            if (v == Vehiculo.Bici) { Play(Tone(300, 0.07f, Wave.Triangle, 0.1f, 180)); Play(Hiss(1800, 0.06f, 0.09f), 0.04f); }
            else { Play(Tone(110, 0.4f, Wave.Saw, 0.12f, 40)); Play(Hiss(700, 0.2f, 0.06f), 0.1f); }
        }
        // Con Espacio: el timbre de la bici (ring ring) o la bocina del cuatri.
        public void Bocina(Vehiculo v)
        {
            if (v == Vehiculo.Bici)
                for (int i = 0; i < 2; i++) { Play(Tone(2350, 0.28f, Wave.Sine, 0.1f), i * 0.16f); Play(Tone(3120, 0.2f, Wave.Sine, 0.05f), i * 0.16f); Play(Hiss(7000, 0.012f, 0.08f), i * 0.16f); }
            else
                for (int i = 0; i < 2; i++) { Play(Tone(392, 0.17f, Wave.Square, 0.09f, 392), i * 0.21f); Play(Tone(494, 0.17f, Wave.Square, 0.07f, 494), i * 0.21f); }
        }
        // La caja del acoplado: el quejido del gato al subir y las tablas (k = 1), o solo el golpe de la carga que cae (menos).
        public void Volcar(float k)
        {
            Play(Aire(700, 0.35f, 0.09f * k, 0.25f)); Play(Tone(96, 0.12f, Wave.Triangle, 0.14f, 60), 0.04f);
            if (k >= 1) { Play(Tone(150, 0.5f, Wave.Saw, 0.05f, 240)); Play(Hiss(1500, 0.05f, 0.08f), 0.42f); }
        }
        public void Traer() { Play(Aire(1800, 0.3f, 0.07f, 0.3f)); Play(Tone(660, 0.1f, Wave.Triangle, 0.09f, 880), 0.18f); }
    }
}

// Línea mascota: la voz de Pistaccio (Pistaccio.cs). Mismo sintetizador que el resto: sin archivos. No habla con
// palabras: son pitidos cortos, uno por sílaba. El volumen lo pone la distancia (Pistaccio.Volumen).
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Sfx
    {
        static readonly float[] PistaNotas = { 620, 700, 780, 880, 990 };
        static readonly float[] PistaSube = { 660, 784, 880, 1047, 1175, 1319 };
        public const int PistaSilabas = 5;

        // El saludo: una sílaba cada vez que abre la boca (Pistaccio.Silabas). Recién despierto, primero bosteza.
        public void PistaHabla(float vol, bool bostezo)
        {
            float t0 = 0;
            if (bostezo) { PlayVol(Tone(520, 0.4f, Wave.Sine, 0.12f, 300), vol); t0 = 0.3f; }
            for (int i = 0; i < PistaSilabas; i++)
            {
                float f = PistaNotas[Random.Range(0, PistaNotas.Length)];
                PlayVol(Tone(f, 0.08f, Wave.Triangle, 0.1f, f * (i == PistaSilabas - 1 ? 1.25f : 0.9f)), vol, t0 + (i + 0.5f) / Pistaccio.Silabas);
            }
        }

        // El festejo: una escalerita que sube, más larga cuanto más grande la carga, y un brillo al final.
        public void PistaContento(float vol, float fuerza)
        {
            int n = Mathf.Clamp(3 + Mathf.RoundToInt(3 * Mathf.Clamp01(fuerza)), 3, PistaSube.Length);
            for (int i = 0; i < n; i++) PlayVol(Tone(PistaSube[i], 0.09f, Wave.Triangle, 0.1f, PistaSube[i] * 1.12f), vol, i * 0.085f);
            PlayVol(Tone(PistaSube[n - 1] * 2, 0.3f, Wave.Sine, 0.05f), vol, n * 0.085f);
        }

        // Masticando: un crujido sordo por mordida, cada una más bajita que la anterior.
        public void PistaMastica(float vol, float dura)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(dura * 3.4f), 2, 7);
            for (int i = 0; i < n; i++)
            {
                float v = vol * (1f - 0.1f * i), t = (i + 0.9f) / 3.4f;
                PlayVol(Hiss(1500 + 250 * (i % 2), 0.05f, 0.07f), v, t);
                PlayVol(Tone(190 - 12 * i, 0.07f, Wave.Triangle, 0.1f, 120), v, t);
            }
        }

        // El susto: un chillido que sube de golpe.
        public void PistaSusto(float vol)
        {
            PlayVol(Tone(480, 0.13f, Wave.Sine, 0.16f, 1500), vol);
            PlayVol(Tone(1500, 0.22f, Wave.Triangle, 0.08f, 1100), vol, 0.11f);
            PlayVol(Hiss(3000, 0.08f, 0.06f), vol);
        }

        // Dormido: un ronquido bajito y el aire que suelta después.
        public void PistaRonca(float vol)
        {
            PlayVol(Tone(150, 0.7f, Wave.Sine, 0.1f, 105), vol * 0.7f);
            PlayVol(Aire(1400, 0.9f, 0.035f, 0.45f), vol * 0.7f, 1.0f);
        }
    }
}

// Línea cueva (vuelta 2): los ruidos del adorno de abajo (murciélagos). La gota ya estaba en Sfx.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Sfx
    {
        static readonly float[] chillidos = { 5200, 5900, 6600, 7400 };

        // n murciélagos que se largan: chillidos finitos y cortos, desparramados, y el aleteo de fondo.
        public void Murcielagos(float vol, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float f = chillidos[Random.Range(0, chillidos.Length)], cuando = i * 0.11f + Random.Range(0f, 0.08f);
                PlayVol(Tone(f, 0.045f, Wave.Sine, 0.05f, f * 0.72f), vol * Random.Range(0.55f, 1f), cuando);
                PlayVol(Tone(f * 0.9f, 0.035f, Wave.Sine, 0.04f, f * 0.6f), vol * 0.6f, cuando + 0.07f);
            }
            for (int i = 0; i < 5 + n; i++) PlayVol(Hiss(1500, 0.05f, 0.07f), vol * Random.Range(0.4f, 0.9f), i * 0.09f + Random.Range(0f, 0.05f));
        }
    }
}

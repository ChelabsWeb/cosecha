// Los sonidos de la corrida (Game.Billetazo.cs), sintetizados como el resto: los billetes, el cachetazo, los pasos pesados, el
// bufido, el agarrón y un tambor que se apura cuanto más cerca lo tenés.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Sfx
    {
        public void FajoSaca() { Play(Aire(2400, 0.2f, 0.05f, 0.4f)); for (int i = 0; i < 5; i++) Play(Hiss(4200 + 300 * i, 0.03f, 0.1f), 0.08f + i * 0.035f); }
        public void Revolea() { Play(Aire(1500, 0.22f, 0.1f, 0.35f)); }
        public void Billetes(float vol) { for (int i = 0; i < 9; i++) PlayVol(Hiss(3000 + 500 * (i % 4), 0.05f, 0.13f), vol * (1 - i * 0.08f), i * 0.05f); }
        public void Cachetazo() { Play(Hiss(2600, 0.09f, 0.5f)); Play(Tone(210, 0.12f, Wave.Triangle, 0.3f, 85)); Play(Tone(95, 0.2f, Wave.Sine, 0.3f, 48), 0.02f); }
        public void Grunido(float vol) { PlayVol(Tone(86, 0.55f, Wave.Saw, 0.2f, 128), vol); PlayVol(Tone(61, 0.6f, Wave.Square, 0.1f, 92), vol, 0.05f); }
        public void Esfuerzo(float vol) { PlayVol(Tone(150, 0.2f, Wave.Triangle, 0.2f, 230), vol); PlayVol(Aire(900, 0.25f, 0.08f, 0.3f), vol); }
        public void Panzazo(float vol) { Esfuerzo(vol); PlayVol(Tone(78, 0.3f, Wave.Sine, 0.42f, 40), vol, 0.42f); PlayVol(Aire(700, 0.45f, 0.12f, 0.4f), vol, 0.45f); for (int i = 0; i < 4; i++) PlayVol(Tone(900 + 230 * i, 0.05f, Wave.Triangle, 0.07f, 500), vol, 0.46f + i * 0.07f); }
        public void Pisoton(float vol) { PlayVol(Tone(70, 0.3f, Wave.Sine, 0.5f, 34), vol); PlayVol(Hiss(600, 0.16f, 0.2f), vol); }
        public void PasoGordo(float vol) { PlayVol(Tone(82, 0.13f, Wave.Sine, 0.4f, 44), vol); PlayVol(Hiss(900, 0.05f, 0.1f), vol * 0.7f); }
        public void Bufido(float vol) { PlayVol(Aire(760, 0.34f, 0.16f, 0.25f), vol); PlayVol(Aire(1300, 0.26f, 0.07f, 0.7f), vol, 0.38f); }
        public void TeVio() { Play(Tone(392, 0.09f, Wave.Square, 0.08f)); Play(Tone(587, 0.24f, Wave.Square, 0.08f), 0.09f); }
        public void Agarron() { Play(Hiss(1500, 0.12f, 0.35f)); Play(Tone(130, 0.22f, Wave.Triangle, 0.32f, 60)); Play(Aire(1100, 0.3f, 0.09f, 0.2f), 0.05f); }

        float tamborT; int tamborN;
        // k: 0 callado; 1 pisándote los talones. El tambor va de uno a tres golpes por segundo.
        public void SetCorrida(float k, float dt)
        {
            if (k <= 0) { tamborT = 0; tamborN = 0; return; }
            if ((tamborT -= dt) > 0) return;
            tamborT = Mathf.Lerp(0.5f, 0.21f, k); bool fuerte = tamborN++ % 4 == 0;
            PlayVol(Tone(fuerte ? 72 : 98, 0.16f, Wave.Sine, fuerte ? 0.34f : 0.2f, fuerte ? 42 : 60), 0.35f + 0.5f * k);
            if (!fuerte && tamborN % 2 == 0) PlayVol(Hiss(2200, 0.03f, 0.05f), k);
        }
    }
}

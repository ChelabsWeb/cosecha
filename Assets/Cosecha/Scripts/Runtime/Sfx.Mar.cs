// Los sonidos de la isla: el mar (más fuerte cerca de la orilla, con olas que van y vienen), el motorcito del bote y el golpe
// contra el muelle. Mismo sintetizador que el resto: sin archivos.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Sfx
    {
        AudioSource mar, ola, fuera; AudioLowPassFilter marLp, olaLp, fueraLp;
        float marGain, boteK, boteGain; int boteFrame = -10;

        public void SetBote(float k) { boteK = k; boteFrame = Time.frameCount; }

        AudioSource Bucle(string nombre, AudioClip c, float corte, float agudos, out AudioLowPassFilter lp)
        {
            var go = new GameObject(nombre); go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>(); a.loop = true; a.playOnAwake = false; a.volume = 0; a.clip = c;
            lp = go.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = corte;
            if (agudos > 0) go.AddComponent<AudioHighPassFilter>().cutoffFrequency = agudos;
            a.Play(); return a;
        }

        // Un fuera de borda viejo: golpes sueltos y graves, no un zumbido.
        AudioClip FueraDeBorda()
        {
            int n = SR; var data = new float[n]; var rnd = new System.Random(5); float y = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, x = t * 16f; x -= Mathf.Floor(x);
                y += 0.09f * ((float)rnd.NextDouble() * 2 - 1 - y);
                data[i] = (Mathf.Sin(2 * Mathf.PI * 64f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * 128f * t) * 0.25f + y * 2.2f) * Mathf.Exp(-x * 4.2f) * 0.55f;
            }
            var c = AudioClip.Create("fueradeborda", n, 1, SR, false); c.SetData(data, 0); return c;
        }

        // Cuánto se oye el mar en ese punto (0..1): pleno en la orilla, un rumor en el medio del campo.
        public static float Rumor(float tierra) => 0.10f + 0.90f * (1 - Paisaje.Escalon(0f, 34f, tierra));

        void MarTick()
        {
            var g = Game.I; if (!g || !g.player) return;
            if (!mar)
            {
                mar = Bucle("Mar", Noise(3f, "marloop"), 520, 0, out marLp);
                ola = Bucle("Ola", Noise(2.3f, "olaloop"), 2400, 420, out olaLp);
                fuera = Bucle("FueraDeBorda", FueraDeBorda(), 900, 0, out fueraLp);
            }
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime; var p = g.player.transform.position;
            float quiere = muted || g.EnCasa || g.EnCueva || g.Montado ? 0 : Rumor(Isla.Tierra(p.x, p.z));
            marGain = Mathf.MoveTowards(marGain, quiere, dt * 0.6f);
            float va = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.75f + Mathf.Sin(t * 0.19f) * 1.7f), 2.4f);
            mar.volume = marGain * (0.10f + 0.05f * va) * Vol; ola.volume = marGain * marGain * 0.085f * va * Vol; olaLp.cutoffFrequency = 900 + 2600 * va;
            bool vivo = !muted && Time.frameCount - boteFrame <= 1;
            boteGain = Mathf.MoveTowards(boteGain, vivo && boteK > 0 ? 0.10f + 0.16f * boteK : 0, dt * 0.5f);
            fuera.volume = boteGain * Vol; fuera.pitch = 0.65f + 0.95f * boteK; fueraLp.cutoffFrequency = 420 + 1100 * boteK;
        }

        public void TocaMuelle() { Play(Tone(88, 0.22f, Wave.Triangle, 0.3f, 52)); Play(Hiss(700, 0.22f, 0.14f), 0.02f); Play(Tone(230, 0.3f, Wave.Saw, 0.035f, 170), 0.16f); Play(Aire(1100, 0.8f, 0.09f, 0.3f), 0.1f); }
    }
}

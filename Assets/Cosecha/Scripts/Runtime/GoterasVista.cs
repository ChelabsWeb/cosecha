// Línea cueva (vuelta 2): las gotas que caen del techo a los charcos (Goteras.cs). Una bolita por gotera, que solo
// se dibuja mientras cae; al pegar salpica y suena, más fuerte cuanto más cerca estás.
using UnityEngine;

namespace Cosecha
{
    public sealed class GoterasVista : MonoBehaviour
    {
        public Vector3[] techo, piso;        // de dónde se suelta cada gota y dónde pega
        public Transform[] gotas;            // la bolita de cada una
        Gotera[] g;
        public int Cantidad => techo != null ? techo.Length : 0;
        public int Cayeron { get; private set; }

        void Armar()
        {
            g = new Gotera[Cantidad];
            for (int i = 0; i < g.Length; i++)
            {
                g[i] = new Gotera(techo[i].y - piso[i].y, Random.value);
                if (gotas != null && i < gotas.Length && gotas[i]) gotas[i].gameObject.SetActive(false);
            }
        }

        public void Tick(float dt, Vector3 oyente, Sfx sfx, Fx fx)
        {
            if (Cantidad == 0) return;
            if (g == null || g.Length != Cantidad) Armar();
            for (int i = 0; i < g.Length; i++)
            {
                float lejos = Vector3.Distance(oyente, piso[i]);
                var gota = gotas != null && i < gotas.Length ? gotas[i] : null;
                if (lejos > Goteras.Despierta) { if (gota && gota.gameObject.activeSelf) gota.gameObject.SetActive(false); continue; }
                bool pego = g[i].Tick(dt, Random.value);
                if (gota)
                {
                    if (gota.gameObject.activeSelf != g[i].EnElAire) gota.gameObject.SetActive(g[i].EnElAire);
                    if (g[i].EnElAire) gota.position = techo[i] + Vector3.down * g[i].Caida;
                }
                if (!pego) continue;
                Cayeron++;
                fx?.Salpicar(piso[i] + Vector3.up * 0.03f, 3);
                sfx?.Gota(Goteras.Volumen(lejos));
            }
        }
    }
}

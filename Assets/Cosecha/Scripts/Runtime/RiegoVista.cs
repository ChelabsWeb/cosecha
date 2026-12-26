// Lo que se ve del riego (Riego.cs): la canilla con la manguera colgada, y cuatro aspersores en cada corral.
// La manguera colgada se apaga al comprarla (pasa a tu mano); cada aspersor aparece con un saltito al comprarlo
// y de ahí en más gira a los golpecitos tirando agua sobre el corral.
using UnityEngine;

namespace Cosecha
{
    public sealed class RiegoVista : MonoBehaviour
    {
        public Transform canilla;               // raíz de Canilla.fbx
        public GameObject rollo, pistola;       // la manguera colgada: se apaga al comprarla
        public Transform[] aspersores;          // uno por corral: la raíz de sus Riego.AspersoresPorCorral, apagada hasta comprarlos
        public Transform[] cabezas, bocas;      // la cabeza que gira y la punta del pico, de a AspersoresPorCorral por corral
        public float escala = 1f;               // la del aspersor en la escena (el saltito escala sobre esta)

        public const float Lejos = 50f;         // más allá de esto del jugador no tira agua (son 24 y casi no se ve)
        float[] pop, giro, golpe;

        public Vector3 CanillaPos => canilla ? canilla.position : new Vector3(Riego.Canilla.x, 0, Riego.Canilla.y);

        void Arrancar()
        {
            int n = aspersores?.Length ?? 0;
            if (pop != null && pop.Length == n) return;
            int m = n * Riego.AspersoresPorCorral;
            pop = new float[n]; giro = new float[m]; golpe = new float[m];
            for (int c = 0; c < n; c++) pop[c] = 1;
            for (int k = 0; k < m; k++) giro[k] = k * 67f;
        }

        public void Sync(GameState s, bool anim)
        {
            Arrancar();
            bool tiene = Riego.Tiene(s);
            if (rollo) rollo.SetActive(!tiene);
            if (pistola) pistola.SetActive(!tiene);
            for (int c = 0; c < aspersores.Length; c++)
            {
                var a = aspersores[c]; if (!a) continue;
                bool on = Riego.ConAspersor(s, c);
                if (on && !a.gameObject.activeSelf) pop[c] = anim ? 0 : 1;
                a.gameObject.SetActive(on);
                a.localScale = Vector3.one * (escala * Pop(pop[c]));
            }
        }

        public Vector3 AspersorPos(int c) => aspersores != null && c < aspersores.Length && aspersores[c] ? aspersores[c].position
            : new Vector3(Corrales.CentroDe(c).x, 0, Corrales.CentroDe(c).y);

        // un saltito con rebote al aparecer
        static float Pop(float t)
        {
            if (t >= 1) return 1;
            float s = Mathf.Sin(t * Mathf.PI * 2.4f) * (1 - t) * 0.35f;
            return Mathf.Max(0.001f, Mathf.SmoothStep(0, 1, t * 1.6f) + s);
        }

        public void Tick(float dt, Fx fx, Vector3 jugador)
        {
            if (aspersores == null) return;
            Arrancar();
            for (int c = 0; c < aspersores.Length; c++)
            {
                var a = aspersores[c]; if (!a || !a.gameObject.activeSelf) continue;
                if (pop[c] < 1) { pop[c] = Mathf.Min(1, pop[c] + dt * 1.6f); a.localScale = Vector3.one * (escala * Pop(pop[c])); }
                if ((a.position - jugador).sqrMagnitude > Lejos * Lejos) continue;
                for (int k = c * Riego.AspersoresPorCorral; k < (c + 1) * Riego.AspersoresPorCorral; k++)
                {
                    // de impacto: avanza a los golpecitos (unos 7 por segundo) y el pico se sacude con cada uno
                    golpe[k] -= dt;
                    if (golpe[k] <= 0) { golpe[k] = 0.14f + Random.value * 0.03f; giro[k] += 9f; }
                    var cab = cabezas != null && k < cabezas.Length ? cabezas[k] : null;
                    if (cab) cab.localRotation = Quaternion.Euler(0, giro[k] + Mathf.Max(0, golpe[k] - 0.1f) * 60f, 0);
                    var boca = bocas != null && k < bocas.Length ? bocas[k] : null;
                    if (!fx || !boca || !cab || pop[c] < 1) continue;
                    Vector3 d = boca.position - cab.position; d.y = 0;
                    if (d.sqrMagnitude > 1e-6f && Random.value < dt * 60f) fx.Rociar(boca.position, d.normalized, 2);
                }
            }
        }
    }
}

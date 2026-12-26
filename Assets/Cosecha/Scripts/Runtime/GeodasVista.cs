// Línea cueva (enjambre, 25/12): las geodas en la escena. La cuenta está en Geodas.cs; acá cada hueco de la pared
// muestra la piedra entera o, partida, sus dos mitades en el piso.
using UnityEngine;

namespace Cosecha
{
    public sealed class GeodasVista : MonoBehaviour
    {
        [Tooltip("Por hueco: la piedra entera en la pared y las dos mitades en el piso.")]
        public Transform[] enteras, abiertas;
        float[] sacudon;
        Vector3[] escala;

        public int Huecos => enteras != null ? Mathf.Min(enteras.Length, Geodas.Max) : 0;

        void Awake()
        {
            sacudon = new float[Huecos]; escala = new Vector3[Huecos];
            for (int i = 0; i < Huecos; i++) escala[i] = enteras[i] ? enteras[i].localScale : Vector3.one;
        }

        public void Sync(GameState s)
        {
            for (int i = 0; i < Huecos; i++)
            {
                bool rota = Geodas.Rota(s, i);
                if (enteras[i] && enteras[i].gameObject.activeSelf == rota) enteras[i].gameObject.SetActive(!rota);
                if (abiertas != null && i < abiertas.Length && abiertas[i] && abiertas[i].gameObject.activeSelf != rota) abiertas[i].gameObject.SetActive(rota);
            }
        }

        public Vector3 Pos(int i) => i >= 0 && i < Huecos && enteras[i] ? enteras[i].position : transform.position;
        public Vector3 PosRota(int i) => abiertas != null && i >= 0 && i < abiertas.Length && abiertas[i] ? abiertas[i].position : Pos(i);

        // La entera más cercana que tengas a tiro, o -1.
        public int Cerca(GameState s, Vector3 ojos, float alcance)
        {
            int mejor = -1; float d2 = alcance * alcance;
            for (int i = 0; i < Huecos; i++)
            {
                if (!enteras[i] || Geodas.Rota(s, i)) continue;
                float d = (enteras[i].position - ojos).sqrMagnitude;
                if (d < d2) { d2 = d; mejor = i; }
            }
            return mejor;
        }

        public void Golpe(int i) { if (sacudon != null && i >= 0 && i < Huecos) sacudon[i] = 1f; }

        void Update()
        {
            if (sacudon == null) return;
            for (int i = 0; i < Huecos; i++)
            {
                if (sacudon[i] <= 0 || !enteras[i]) continue;
                sacudon[i] = Mathf.Max(0, sacudon[i] - Time.deltaTime * 4f);
                float k = 1f + 0.16f * sacudon[i] * Mathf.Sin(sacudon[i] * 22f);
                enteras[i].localScale = escala[i] * k;
            }
        }
    }
}

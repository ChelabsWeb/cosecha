// La tolva del fondo en la escena: prende la rota o la arreglada según la partida (Tolvas.cs).
// Al arreglarla, la arreglada aparece con un rebote corto.
using UnityEngine;

namespace Cosecha
{
    public sealed class TolvaFondo : MonoBehaviour
    {
        public GameObject rota, arreglada;
        public Transform boca;
        float pop = -1;
        Vector3 escala = Vector3.one;

        public Vector3 Boca => boca ? boca.position : transform.position + Vector3.up * 1.4f;

        void Awake() { if (arreglada) escala = arreglada.transform.localScale; }

        public void Sync(GameState s, bool animar)
        {
            bool ok = Tolvas.Arreglada(s);
            if (rota) rota.SetActive(!ok);
            if (arreglada) { arreglada.SetActive(ok); arreglada.transform.localScale = escala; }
            pop = ok && animar ? 0 : -1;
        }

        void Update()
        {
            if (pop < 0 || !arreglada) return;
            pop += Time.deltaTime;
            const float dur = 0.45f;
            float t = Mathf.Clamp01(pop / dur);
            // sale apretada y se estira de más antes de asentarse
            float k = 1 + 0.22f * Mathf.Sin(t * Mathf.PI * 2.2f) * (1 - t);
            arreglada.transform.localScale = new Vector3(escala.x * (2 - k), escala.y * k, escala.z * (2 - k));
            if (t >= 1) { arreglada.transform.localScale = escala; pop = -1; }
        }
    }
}

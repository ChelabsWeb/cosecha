// El hallazgo en la escena (ROADMAP §6c): el copo o la barra Dubai entre las plantas.
// Entra con un salto, gira despacio y brilla para que se vea entre el verde; los últimos 15 s se derrite.
using UnityEngine;

namespace Cosecha
{
    public sealed class HallazgoVista : MonoBehaviour
    {
        public GameObject copoPrefab, barraPrefab;
        public float escalaCopo = 1.15f, escalaBarra = 1.6f;

        Transform copo, barra, actual;
        Vector3 pos, escala0, escCopo, escBarra; Quaternion rot0, rotCopo, rotBarra; float edad, giro;
        public Vector3 Posicion => pos;
        public bool Visible => actual && actual.gameObject.activeSelf;

        void Awake()
        {
            copo = Crear(copoPrefab, "Copo", escalaCopo);
            barra = Crear(barraPrefab, "Barra", escalaBarra);
            escCopo = copo.localScale; escBarra = barra.localScale;
            rotCopo = copo.localRotation; rotBarra = barra.localRotation;   // los FBX pueden traer giro de base: se compone, no se pisa
        }

        Transform Crear(GameObject pf, string nombre, float esc)
        {
            GameObject go;
            if (pf) go = Instantiate(pf, transform);
            else { go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.transform.SetParent(transform); go.transform.localScale = Vector3.one * 0.3f; Destroy(go.GetComponent<Collider>()); }
            go.name = nombre;
            go.transform.localScale *= esc;
            go.SetActive(false);
            return go.transform;
        }

        public void Mostrar(Hallazgo h, Vector3 donde)
        {
            Ocultar();
            actual = h == Hallazgo.Barra ? barra : h == Hallazgo.Copo ? copo : null;
            if (!actual) return;
            pos = donde; edad = 0; giro = Random.Range(0f, 360f);
            escala0 = h == Hallazgo.Barra ? escBarra : escCopo;
            rot0 = h == Hallazgo.Barra ? rotBarra : rotCopo;
            actual.gameObject.SetActive(true);
            Tick(0, 0, null);
        }

        public void Ocultar()
        {
            if (copo) copo.gameObject.SetActive(false);
            if (barra) barra.gameObject.SetActive(false);
            actual = null;
        }

        // derretido: 0 entero, 1 charco. fx: brillitos para que se encuentre.
        public void Tick(float dt, float derretido, Fx fx)
        {
            if (!Visible) return;
            edad += dt; giro += dt * 40f;
            // entrada: sube con un rebote corto (0,45 s)
            float e = Mathf.Clamp01(edad / 0.45f);
            float pop = e >= 1 ? 1 : 1 + 0.25f * Mathf.Sin(e * Mathf.PI) - (1 - e) * (1 - e);
            float d = derretido;
            var s = escala0 * Mathf.Max(0.001f, pop);
            s.y *= 1 - 0.7f * d;                     // se aplasta
            s.x *= 1 + 0.35f * d; s.z *= 1 + 0.35f * d;
            if (d > 0.85f) s *= Mathf.InverseLerp(1f, 0.85f, d);
            bool esBarra = actual == barra;
            float flota = d > 0 ? 0 : 0.03f + 0.025f * Mathf.Sin(edad * 2.2f);
            actual.SetPositionAndRotation(pos + Vector3.up * flota,
                Quaternion.Euler(0, giro, 0) * (esBarra ? Quaternion.Euler(-18f, 0, 0) : Quaternion.identity) * rot0);
            actual.localScale = s;
            if (fx && d < 0.5f) fx.Sparkle(pos + Vector3.up * (esBarra ? 0.15f : 0.3f), dt);
        }
    }
}

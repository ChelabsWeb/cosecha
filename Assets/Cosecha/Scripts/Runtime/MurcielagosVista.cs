// Línea cueva (vuelta 2): los murciélagos de abajo (Murcielagos.cs). Cada uno es una malla que cambia entre tres
// poses de ala mientras vuela y una cuarta, plegado, cuando cuelga. Las arma SceneBuilder.Decorado.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed class MurcielagosVista : MonoBehaviour
    {
        public Transform[] bichos;
        public Vector3[] percha, centro;     // de dónde cuelga cada uno y alrededor de dónde da vueltas
        public float[] radio;
        public Mesh[] alas;                  // arriba, al medio, abajo
        public Mesh colgado;
        Murcielago[] m; MeshFilter[] mf; float reloj;
        public int Cantidad => bichos != null ? bichos.Length : 0;
        public int Volando { get; private set; }

        void Armar()
        {
            m = new Murcielago[Cantidad]; mf = new MeshFilter[Cantidad];
            for (int i = 0; i < m.Length; i++)
            {
                // la fase sale del lugar: cada uno da su vuelta, siempre la misma
                float fase = (percha[i].x * 12.9898f + percha[i].z * 78.233f + i * 1.7f) % 6.2832f;
                m[i] = new Murcielago(percha[i], centro[i], radio[i], fase, (i % 6) * 0.13f);
                mf[i] = bichos[i] ? bichos[i].GetComponent<MeshFilter>() : null;
            }
        }

        public void Espantar() { if (m == null && Cantidad > 0) Armar(); if (m != null) foreach (var b in m) b.Espantar(); }

        // jugador: dónde estás parado. carro: por dónde anda la vagoneta (si hayCarro).
        public void Tick(float dt, Vector3 jugador, bool hayCarro, Vector3 carro, Sfx sfx)
        {
            if (Cantidad == 0) return;
            if (m == null || m.Length != Cantidad) Armar();
            reloj += dt;
            int salieron = 0, volando = 0; float cerca = float.MaxValue;
            for (int i = 0; i < m.Length; i++)
            {
                var b = m[i];
                // lejos y colgado: ni se mira (los de la otra galería)
                if (b.Estado == Bicho.Colgado && Mathf.Abs(b.percha.y - jugador.y) > 30f) continue;
                bool susto = Murcielagos.Asusta(b.percha, jugador) || (hayCarro && Murcielagos.Asusta(b.percha, carro));
                if (b.Tick(dt, susto)) { salieron++; cerca = Mathf.Min(cerca, Vector3.Distance(jugador, b.percha)); }
                var t = bichos[i];
                if (!t) continue;
                bool cuelga = b.Estado == Bicho.Colgado || (b.Estado == Bicho.Saliendo && b.Pos == b.percha);
                if (cuelga)
                {
                    if (mf[i] && mf[i].sharedMesh != colgado) { mf[i].sharedMesh = colgado; t.SetPositionAndRotation(b.percha, Quaternion.Euler(0, b.fase * Mathf.Rad2Deg, 0)); }
                    continue;
                }
                volando++;
                var rumbo = b.Rumbo; rumbo.y *= 0.5f;
                if (rumbo.sqrMagnitude < 1e-6f) rumbo = Vector3.forward;
                t.SetPositionAndRotation(b.Pos, Quaternion.Slerp(t.rotation, Quaternion.LookRotation(rumbo, Vector3.up), Mathf.Clamp01(dt * 10f)));
                if (mf[i] && alas != null && alas.Length > 0)
                {
                    int pose = Mathf.Clamp(Mathf.RoundToInt(Mathf.PingPong(reloj * 22f + b.fase * 3f, alas.Length - 1)), 0, alas.Length - 1);
                    if (mf[i].sharedMesh != alas[pose]) mf[i].sharedMesh = alas[pose];
                }
            }
            Volando = volando;
            if (salieron > 0) sfx?.Murcielagos(Murcielagos.Volumen(cerca), Mathf.Min(salieron, 4));
        }
    }
}

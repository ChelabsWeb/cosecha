// Lo que se ve del caño de vacío (Cano.cs): una boca con embudo al lado de cada corral abierto, el caño que sube por su
// poste y cruza al medio del camino, el tronco colgado de los arcos y la bajada con la campana de goma sobre la tolva del club.
// Cuando le entra un tiro, el pistaccio de la boca lo traga y un bulto viaja por adentro del caño hasta la tolva, que lo acusa.
// Se arma en tiempo de juego con los modelos de cano_dron.py; el caño es una malla hecha acá (Tubo.Malla).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class CanoVista : MonoBehaviour
    {
        public GameObject bocaPrefab, arcoPrefab, picoPrefab;
        public Material material;                 // M_Cano: el galvanizado (el caño de acá y el bulto)
        public GameObject bultoMolde;             // una esfera apagada: de ahí salen los bultos
        public float escala = 1f;
        public GameObject pistaMolde;             // un pistaccio chico apagado, con su repisa (SceneBuilder.Pistaccio.cs)

        sealed class Boca { public Transform t, salida; public PistaccioVista pista; public float pop = 1; }
        sealed class Bulto { public Transform t; public List<Vector3> ruta; public float s, largo, k; public int n, boca; }

        Boca[] bocas;
        readonly Vector3[] bocaPos = new Vector3[Razas.Count], salidaPos = new Vector3[Razas.Count];
        readonly List<Vector3>[] rutas = new List<Vector3>[Razas.Count];
        readonly List<Bulto> bultos = new List<Bulto>();
        readonly Stack<Transform> libres = new Stack<Transform>();
        readonly List<GameObject> armado = new List<GameObject>();   // tubos y arcos del último armado
        Transform pico;
        int hecho = -1;                            // máscara de bocas con la que se armó el caño
        Vector3 tolva;
        readonly float[] ultimoTiro = new float[Razas.Count];

        public IReadOnlyList<Vector3> Bocas { get { Armar(); return bocaPos; } }
        public Vector3 PicoPos => pico ? pico.position + Vector3.down * 0.43f * escala : tolva + Vector3.up * 0.5f;
        public PistaccioVista Pista(int c) => bocas != null && c >= 0 && c < bocas.Length ? bocas[c].pista : null;
        public int Viajando => bultos.Count;
        public Vector3 BultoPos => bultos.Count > 0 && bultos[0].t ? bultos[0].t.position : Vector3.zero;

        void Awake() { Armar(); }

        // Las seis bocas, apagadas: la boca de cada corral queda donde dice Cano.Lugar, de frente al club.
        void Armar()
        {
            if (bocas != null) return;
            bocas = new Boca[Razas.Count];
            for (int c = 0; c < bocas.Length; c++)
            {
                var l = Cano.Lugar(c);
                var b = new Boca();
                var root = new GameObject("Boca" + c).transform;
                root.SetParent(transform, false);
                root.position = new Vector3(l.x, GroundShape.Height(l.x, l.y), l.y);
                b.t = root;
                if (bocaPrefab)
                {
                    var m = Instantiate(bocaPrefab, root);
                    m.transform.localPosition = Vector3.zero; m.transform.localScale = Vector3.one * escala;
                    var frente = PlantField.FindDeep(m.transform, "Frente");
                    var f = Cano.Frente(c); var quiero = new Vector3(f.x, 0, f.y);
                    if (frente)
                    {
                        Vector3 d = frente.position - root.position; d.y = 0;
                        if (d.sqrMagnitude > 1e-6f) m.transform.RotateAround(root.position, Vector3.up, Vector3.SignedAngle(d, quiero, Vector3.up));
                    }
                    b.salida = PlantField.FindDeep(m.transform, "Salida");
                    var boca = PlantField.FindDeep(m.transform, "Boca");
                    var emb = PlantField.FindDeep(m.transform, "Embudo");
                    // en vez del embudo, un pistaccio chico en su repisa: le tirás en la boca y el caño chupa por abajo
                    if (pistaMolde)
                    {
                        if (emb) emb.gameObject.SetActive(false);
                        var frenteQ = Quaternion.LookRotation(quiero, Vector3.up);
                        var go = Instantiate(pistaMolde, root); go.name = "Pistaccio" + c; go.SetActive(true);
                        go.transform.SetPositionAndRotation(root.position + (Vector3.up * Pistaccio.RepisaCano - quiero * Pistaccio.Retira * Pistaccio.EscalaCano) * escala, frenteQ);
                        b.pista = go.GetComponent<PistaccioVista>(); b.pista.Armar();   // ahora: con el saltito de aparecer la escala no sirve para medir
                    }
                    bocaPos[c] = boca ? boca.position : root.position + Vector3.up * 1.36f * escala;
                    salidaPos[c] = b.salida ? b.salida.position : bocaPos[c] + new Vector3(0, 1.94f, 0.6f) * escala;
                    var col = root.gameObject.AddComponent<BoxCollider>();
                    Vector3 atras = -quiero * 0.35f * escala;
                    col.center = root.InverseTransformVector(atras) + Vector3.up * 0.75f * escala;
                    col.size = new Vector3(0.75f, 1.5f, 0.75f) * escala;
                    foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                else { bocaPos[c] = root.position + Vector3.up * 1.36f; salidaPos[c] = bocaPos[c] + new Vector3(0, 1.94f, 0.6f); }
                root.gameObject.SetActive(false);
                bocas[c] = b;
            }
        }

        // se guarda al armar: mientras la boca hace el saltito de aparecer, su escala no sirve para medir
        Vector3 Salida(int c) => salidaPos[c];

        // Prende las bocas de los corrales abiertos y arma el caño hasta la más lejana (si cambió algo).
        public void Sync(GameState s, bool anim, Vector3 tolvaClub)
        {
            Armar();
            tolva = tolvaClub;
            int mask = 0;
            for (int c = 0; c < bocas.Length; c++)
            {
                bool on = Cano.Abierta(s, c);
                if (on) mask |= 1 << c;
                var b = bocas[c]; if (!b.t) continue;
                if (on && !b.t.gameObject.activeSelf) b.pop = anim ? 0 : 1;
                b.t.gameObject.SetActive(on);
                b.t.localScale = Vector3.one * Pop(b.pop);
            }
            if (mask == hecho) return;
            hecho = mask;
            foreach (var g in armado) if (g) Destroy(g);
            armado.Clear();
            if (mask == 0) { if (pico) pico.gameObject.SetActive(false); return; }

            // el tronco llega hasta el ramal más lejano
            float zPunta = float.MinValue;
            for (int c = 0; c < bocas.Length; c++) if ((mask & (1 << c)) != 0) zPunta = Mathf.Max(zPunta, Salida(c).z);
            var tronco = Tubo.Redondear(Cano.Tronco(zPunta + 0.25f, tolva), Cano.Codo);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            Tubo.Malla(tronco, Cano.Radio * escala, 14, v, n, tri, true, false);
            Cuplas(tronco, v, n, tri);
            for (int c = 0; c < bocas.Length; c++)
            {
                if ((mask & (1 << c)) == 0) continue;
                var ramal = Tubo.Redondear(Cano.Ramal(Salida(c)), Cano.Codo);
                Tubo.Malla(ramal, Cano.Radio * escala, 14, v, n, tri);
                rutas[c] = Tubo.Redondear(Cano.Ruta(Salida(c) + Vector3.down * 2.3f * escala, tolva), Cano.Codo);
            }
            armado.Add(MallaObj("Caño", v, n, tri));

            foreach (var a in Cano.Arcos(zPunta, tolva))
            {
                if (!arcoPrefab) break;
                var go = Instantiate(arcoPrefab, transform);
                go.name = "Arco";
                go.transform.position = new Vector3(a.x, GroundShape.Height(a.x, a.y), a.y);
                go.transform.rotation = Quaternion.Euler(0, a.z, 0);
                go.transform.localScale = new Vector3(escala * Cano.EstiraArco, escala, escala);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                // los postes no se atraviesan
                foreach (float sx in new[] { -1.65f, 1.65f })
                {
                    var col = go.AddComponent<BoxCollider>();
                    col.center = new Vector3(sx, 1.9f, 0); col.size = new Vector3(0.2f, 3.8f, 0.2f);
                }
                armado.Add(go);
            }
            if (!pico && picoPrefab) { pico = Instantiate(picoPrefab, transform).transform; pico.name = "CanoPico"; pico.localScale = Vector3.one * escala; }
            if (pico) { pico.gameObject.SetActive(true); pico.position = tronco[tronco.Count - 1]; pico.rotation = Quaternion.identity; }
        }

        // anillos más gruesos cada tanto: las uniones de los tramos de caño
        void Cuplas(List<Vector3> p, List<Vector3> v, List<Vector3> n, List<int> tri)
        {
            float largo = Tubo.Largo(p);
            for (float s = 1.2f; s < largo - 0.8f; s += 2.6f)
            {
                var c = Tubo.En(p, s, out var d);
                Tubo.Malla(new List<Vector3> { c - d * 0.045f, c + d * 0.045f }, Cano.Radio * 1.28f * escala, 14, v, n, tri, true, true);
            }
        }

        GameObject MallaObj(string nombre, List<Vector3> v, List<Vector3> n, List<int> tri)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            var m = new Mesh { name = nombre, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            // pasar a local (el contenedor está en el origen, pero por las dudas)
            for (int i = 0; i < v.Count; i++) v[i] = go.transform.InverseTransformPoint(v[i]);
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0);
            // color de vértice: el galvanizado, un poco más oscuro abajo (el shader multiplica)
            var col = new List<Color>(v.Count);
            for (int i = 0; i < v.Count; i++) { float k = 0.8f + 0.2f * Mathf.Clamp01(n[i].y * 0.5f + 0.5f); col.Add(new Color(0.8f * k, 0.82f * k, 0.85f * k, 1)); }
            m.SetColors(col);
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        // Un tiro entró por la boca del corral c: sale un bulto (al pistaccio lo hace tragar Game) por el caño.
        public void Chupar(int c, int n)
        {
            if (bocas == null || c < 0 || c >= bocas.Length) return;
            if (rutas[c] == null) return;
            // los tiros seguidos viajan en el mismo bulto, que engorda
            if (Time.time - ultimoTiro[c] < Cano.Pegados)
                for (int i = bultos.Count - 1; i >= 0; i--)
                    if (bultos[i].boca == c && bultos[i].s < 1.2f) { bultos[i].n += n; ultimoTiro[c] = Time.time; return; }
            ultimoTiro[c] = Time.time;
            var t = libres.Count > 0 ? libres.Pop() : NuevoBulto();
            if (!t) return;
            t.gameObject.SetActive(true);
            bultos.Add(new Bulto { t = t, ruta = rutas[c], s = 0, largo = Tubo.Largo(rutas[c]), n = n, boca = c });
        }

        Transform NuevoBulto()
        {
            if (!bultoMolde) return null;
            var g = Instantiate(bultoMolde, transform); g.name = "Bulto";
            if (material) g.GetComponent<Renderer>().sharedMaterial = material;
            return g.transform;
        }

        // Avanza los bultos; al llegar a la punta, avisa con cuántos cogollos llegó (la tolva del club se aplasta).
        public void Tick(float dt, Fx fx, Action<int> llega)
        {
            if (bocas == null) return;
            for (int c = 0; c < bocas.Length; c++)
            {
                var b = bocas[c];
                if (b.t && b.pop < 1 && b.t.gameObject.activeSelf) { b.pop = Mathf.Min(1, b.pop + dt * 1.6f); b.t.localScale = Vector3.one * Pop(b.pop); }
            }
            for (int i = bultos.Count - 1; i >= 0; i--)
            {
                var u = bultos[i];
                u.s += Cano.Velocidad * dt;
                u.k = Mathf.Min(1, u.k + dt * 8);
                if (u.s >= u.largo)
                {
                    llega?.Invoke(u.n);
                    if (fx) fx.Burst(PicoPos, 4 + Mathf.Min(u.n, 8), Fx.LeafColors, 2f);
                    u.t.gameObject.SetActive(false); libres.Push(u.t); bultos.RemoveAt(i);
                    continue;
                }
                var p = Tubo.En(u.ruta, u.s, out var d);
                float g = Mathf.Lerp(2.1f, 3.2f, Mathf.Clamp01(Mathf.Log(u.n + 1, 10) / 2.5f));     // un fardo hincha más
                float r = Cano.Radio * escala * g * u.k;
                // late un poco al viajar, como algo que traga el caño
                float late = 1f + 0.08f * Mathf.Sin(u.s * 9f);
                u.t.SetPositionAndRotation(p, Quaternion.LookRotation(d.sqrMagnitude > 1e-6f ? d : Vector3.forward));
                u.t.localScale = new Vector3(r * 2 * late, r * 2 * late, r * 3.6f / late);
            }
        }

        public void Vaciar()
        {
            foreach (var u in bultos) if (u.t) { u.t.gameObject.SetActive(false); libres.Push(u.t); }
            bultos.Clear();
        }

        // un saltito con rebote al aparecer (como los aspersores)
        static float Pop(float t)
        {
            if (t >= 1) return 1;
            float s = Mathf.Sin(t * Mathf.PI * 2.4f) * (1 - t) * 0.35f;
            return Mathf.Max(0.001f, Mathf.SmoothStep(0, 1, t * 1.6f) + s);
        }
    }
}

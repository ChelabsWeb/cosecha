// La plata que le tirás al Gordo, en el aire y en el piso (Billetazo.cs): el fajo que vuela, los billetes que saltan cuando le
// pega, el que le queda pegado en la cara y los que caen lejos, que se pueden juntar. Lo mueve Game.Billetazo.cs.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class BilletesVista : MonoBehaviour
    {
        public GameObject fajoPrefab, billetePrefab;
        public const float Escala = 1.25f;              // los sueltos, un poco más grandes: de pie se ven desde arriba
        const float Dura = 7f, Apaga = 0.6f;

        sealed class Papel { public Transform t; public Vector3 v; public Vector3 meta; public float edad, fase, giro, muere, alto0; public bool junta, piso, junto; public Vector3 desde; }
        readonly List<Papel> papeles = new List<Papel>(); readonly Stack<Transform> libres = new Stack<Transform>();
        Transform fajo; Vector3 fajoP, fajoV; float fajoT = -1; Vector3 fajoGiro;
        Transform pegado;

        Transform Nuevo()
        {
            if (libres.Count > 0) { var x = libres.Pop(); x.SetParent(transform, false); x.gameObject.SetActive(true); return x; }
            var t = Instantiate(billetePrefab, transform).transform; t.name = "Billete";
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        // ---------- el fajo ----------
        public bool Volando => fajoT >= 0;
        public Vector3 FajoPos => fajoP;
        public void Tirar(Vector3 desde, Vector3 vel)
        {
            if (!fajo) { fajo = Instantiate(fajoPrefab, transform).transform; fajo.name = "Fajo en el aire"; }
            fajo.gameObject.SetActive(true); fajoP = desde; fajoV = vel; fajoT = 0; fajoGiro = new Vector3(-520f, 60f, 200f);
            fajo.SetPositionAndRotation(desde, Quaternion.LookRotation(vel) * Quaternion.Euler(20, 90, 0)); fajo.localScale = Vector3.one * 1.15f;
        }
        // Avanza el fajo y dice de dónde venía. false: se acabó el vuelo.
        public bool Volar(float dt, out Vector3 antes)
        {
            antes = fajoP; if (fajoT < 0) return false;
            fajoT += dt; fajoV += Vector3.down * (Billetazo.Gravedad * dt); fajoP += fajoV * dt;
            fajo.position = fajoP; fajo.Rotate(fajoGiro * dt, Space.Self);
            return fajoT < Billetazo.Dura && fajoP.y > GroundShape.Height(fajoP.x, fajoP.z);
        }
        public void Parar() { fajoT = -1; if (fajo) fajo.gameObject.SetActive(false); }

        // ---------- los sueltos ----------
        // Le pegó: el fajo se abre y los billetes saltan para todos lados.
        public void Explotar(Vector3 en, Vector3 hacia, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = new Papel { t = Nuevo(), edad = 0, fase = Random.value * 6.28f, giro = Random.Range(-260f, 260f), muere = Random.Range(2.6f, 4.6f) };
                p.t.localScale = Vector3.one * Random.Range(0.95f, 1.2f);
                p.t.SetPositionAndRotation(en + Random.insideUnitSphere * 0.1f, Random.rotation);
                p.v = hacia.normalized * Random.Range(0.6f, 2.6f) + Random.insideUnitSphere * 2.4f + Vector3.up * Random.Range(0.8f, 3f);
                papeles.Add(p);
            }
        }

        // Los que se pueden juntar: van por un arco hasta su lugar y ahí se quedan.
        public void Sembrar(Vector3 desde, IReadOnlyList<Vector2> donde)
        {
            foreach (var q in donde)
            {
                var p = new Papel { t = Nuevo(), junta = true, desde = desde, meta = new Vector3(q.x, GroundShape.Height(q.x, q.y) + 0.09f, q.y), fase = Random.value * 6.28f, giro = Random.Range(0f, 360f), muere = 999f };
                p.t.localScale = Vector3.one * Escala * 1.5f; papeles.Add(p);
            }
        }

        public int Quedan { get { int n = 0; foreach (var p in papeles) if (p.junta && !p.junto) n++; return n; } }
        // Se van solos: el Gordo ya volvió.
        public void Vencer(float en) { foreach (var p in papeles) if (p.junta && !p.junto) p.muere = Mathf.Min(p.muere, p.edad + en); }

        // Los que tenés al lado, ya en el piso. Devuelve cuántos y dónde estaba el último.
        public int Juntar(Vector3 yo, float radio, out Vector3 donde)
        {
            int n = 0; donde = yo;
            foreach (var p in papeles)
            {
                if (!p.junta || p.junto || p.edad < 0.9f) continue;
                Vector3 d = p.t.position - yo; d.y = 0; if (d.sqrMagnitude > radio * radio) continue;
                p.junto = true; p.desde = p.t.position; p.edad = 0; n++; donde = p.t.position;
            }
            return n;
        }

        // El que le queda pegado en la cara, tapándole un ojo.
        public void Pegar(Transform cabeza, Vector3 pos, Quaternion rot)
        {
            Despegar(Vector3.zero);
            pegado = Nuevo(); pegado.SetParent(cabeza, true); pegado.SetPositionAndRotation(pos, rot);
            var e = pegado.parent.lossyScale; pegado.localScale = new Vector3(1.5f / e.x, 1.5f / e.y, 1.5f / e.z);
        }
        public void Despegar(Vector3 vel)
        {
            if (!pegado) return;
            var p = new Papel { t = pegado, v = vel + Vector3.up * 1.2f, fase = 1f, giro = 180f, muere = 3f };
            pegado.SetParent(transform, true); pegado.localScale = Vector3.one * 1.5f; papeles.Add(p); pegado = null;
        }

        public void Vaciar() { Parar(); Despegar(Vector3.zero); foreach (var p in papeles) Guardar(p.t); papeles.Clear(); }
        void Guardar(Transform t) { t.gameObject.SetActive(false); libres.Push(t); }

        // yo: a dónde van los que juntaste.
        public void Tick(float dt, Vector3 yo, Fx fx)
        {
            for (int i = papeles.Count - 1; i >= 0; i--)
            {
                var p = papeles[i]; p.edad += dt;
                if (p.junto)
                {
                    float k = p.edad / 0.22f; p.t.position = Vector3.Lerp(p.desde, yo, k * k); p.t.Rotate(0, 900 * dt, 0);
                    if (k >= 1) { Guardar(p.t); papeles.RemoveAt(i); }
                    continue;
                }
                if (p.junta)
                {
                    float k = Mathf.Clamp01(p.edad / 1.1f), s = 1 - (1 - k) * (1 - k);
                    if (k < 1)
                    {
                        var q = Vector3.Lerp(p.desde, p.meta, s) + Vector3.up * (1.3f * 4 * k * (1 - k)); float w = (1 - k) * Mathf.Sin(p.edad * 9f + p.fase);
                        p.t.SetPositionAndRotation(q + new Vector3(w * 0.15f, 0, 0), Quaternion.Euler(50f * w, p.giro + 420f * (1 - k), 35f * w));
                    }
                    else
                    {
                        // en el piso se mece apenas, inclinado hacia vos para que se lea desde lejos
                        float b = Mathf.Sin(Time.time * 2.6f + p.fase); Vector3 d = yo - p.meta; d.y = 0;
                        var plano = Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? -d : Vector3.forward);
                        p.t.SetPositionAndRotation(p.meta + Vector3.up * (0.07f + 0.03f * b), plano * Quaternion.Euler(-38f + 5f * b, 0, 7f * b));
                        if (fx) fx.Sparkle(p.t.position + Vector3.up * 0.1f, dt * 0.35f);
                    }
                }
                else if (!p.piso)
                {
                    // cae como cae un papel: frena enseguida y se hamaca
                    p.v = Vector3.Lerp(p.v, new Vector3(0.9f * Mathf.Sin(p.edad * 3.4f + p.fase), -1.05f, 0.7f * Mathf.Cos(p.edad * 2.7f + p.fase)), 1 - Mathf.Exp(-2.6f * dt));
                    var q = p.t.position + p.v * dt; float s = GroundShape.Height(q.x, q.z) + 0.02f;
                    if (q.y <= s) { q.y = s; p.piso = true; p.t.rotation = Quaternion.Euler(0, p.giro, 0); }
                    else p.t.Rotate(new Vector3(140f * Mathf.Sin(p.edad * 4f + p.fase), p.giro, 90f * Mathf.Cos(p.edad * 3f)) * dt, Space.Self);
                    p.t.position = q;
                }
                if (p.edad > p.muere)
                {
                    float k = (p.edad - p.muere) / Apaga;
                    if (k >= 1) { Guardar(p.t); papeles.RemoveAt(i); }
                    else p.t.localScale *= Mathf.Max(0.01f, 1 - dt / Apaga * 2.2f);
                }
            }
        }
    }
}

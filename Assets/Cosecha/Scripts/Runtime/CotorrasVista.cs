// Lo que se ve de las cotorras (Cotorras.cs): la bandada que llega volando, se posa arriba de las plantas y las picotea,
// las piedras de la gomera y las plumas que caen. Cuándo llegan y cuándo se van lo decide el reloj (BandadaReloj, en Game);
// acá se mueven, se corren de planta si pasás cerca y avisan al juego cuando una piedra pega o cae cerca.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class CotorrasVista : MonoBehaviour
    {
        public GameObject cotorraPrefab, plumaPrefab;
        public GameObject piedraMolde;                 // una piedra apagada: de ahí salen las que tirás
        public float escala = 1.45f, escalaPluma = 3.2f;

        enum Estado { Lejos, Vuela, Posada, Huye, Golpeada }

        sealed class Ave
        {
            public Transform t, cabeza, alaI, alaD;
            public Quaternion cabezaRest, alaIRest, alaDRest;     // relativas al contenedor
            public float ladoI = 1, ladoD = -1;                    // de qué lado quedó cada ala
            public Estado estado;
            public Vector3 pos, desde, hacia; public float vT, vDur, arco;
            public Plant planta;
            public float pico, fase, susto, grito, yaw, inclina, cabeceo, mira, golpe, giro;
        }

        sealed class Piedra { public Transform t; public Vector3 p, v; public float edad; public bool auto; public AutoGomera.Roce roce; }
        sealed class Pluma { public Transform t; public Vector3 p; public float edad, giro, fase, caida; public bool enPiso; }

        Ave[] aves;
        readonly List<Piedra> piedras = new List<Piedra>();
        readonly Stack<Transform> piedrasLibres = new Stack<Transform>();
        readonly List<Pluma> plumas = new List<Pluma>();
        readonly List<Vector2> cand = new List<Vector2>();
        readonly List<bool> libres = new List<bool>();
        readonly List<Plant> candP = new List<Plant>();
        int corral = -1;
        public int Corral => corral;   // el que están atacando, o -1
        float sinComida;
        Vector3 monte = new Vector3(-0.6f, 0, 1f).normalized;   // de dónde vienen: del monte, del otro lado de los corrales

        public bool Alguna { get { if (aves == null) return false; foreach (var a in aves) if (a.estado != Estado.Lejos) return true; return false; } }
        public int Posadas { get { int n = 0; if (aves != null) foreach (var a in aves) if (a.estado == Estado.Posada) n++; return n; } }
        public int PlumasEnElPiso => plumas.Count;
        public Vector3 Centro
        {
            get
            {
                Vector3 s = Vector3.zero; int n = 0;
                if (aves != null) foreach (var a in aves) if (a.estado != Estado.Lejos) { s += a.pos; n++; }
                return n > 0 ? s / n : transform.position;
            }
        }
        // Una cotorra posada, para la gomera automática: dónde tiene el cuerpo.
        public bool Blanco(out Vector3 p)
        {
            p = default;
            if (aves == null) return false;
            foreach (var a in aves) if (a.estado == Estado.Posada) { p = Pecho(a); return true; }
            return false;
        }
        public Vector3 PosDe(int i) => aves != null && i < aves.Length ? aves[i].pos : Vector3.zero;
        public Vector3 PlumaPos => plumas.Count > 0 && plumas[0].t ? plumas[0].t.position : Vector3.zero;
        public bool PlumaEnPiso => plumas.Count > 0 && plumas[0].enPiso;

        void Armar()
        {
            if (aves != null) return;
            aves = new Ave[Cotorras.Bandada];
            for (int i = 0; i < aves.Length; i++)
            {
                var c = new GameObject("Cotorra" + i).transform;
                c.SetParent(transform, false);
                var a = new Ave { t = c };
                if (cotorraPrefab)
                {
                    var m = Instantiate(cotorraPrefab, c);
                    m.transform.localPosition = Vector3.zero;
                    // que el pico mire a +Z del contenedor, venga como venga el FBX
                    var pico = PlantField.FindDeep(m.transform, "Pico");
                    if (pico)
                    {
                        Vector3 f = c.InverseTransformPoint(pico.position); f.y = 0;
                        if (f.sqrMagnitude > 1e-6f) m.transform.localRotation = Quaternion.FromToRotation(f.normalized, Vector3.forward) * m.transform.localRotation;
                    }
                    a.cabeza = PlantField.FindDeep(m.transform, "Cabeza");
                    a.alaI = PlantField.FindDeep(m.transform, "AlaI");
                    a.alaD = PlantField.FindDeep(m.transform, "AlaD");
                    if (a.cabeza) a.cabezaRest = Quaternion.Inverse(c.rotation) * a.cabeza.rotation;
                    if (a.alaI) { a.alaIRest = Quaternion.Inverse(c.rotation) * a.alaI.rotation; a.ladoI = Mathf.Sign(c.InverseTransformPoint(a.alaI.position).x); }
                    if (a.alaD) { a.alaDRest = Quaternion.Inverse(c.rotation) * a.alaD.rotation; a.ladoD = Mathf.Sign(c.InverseTransformPoint(a.alaD.position).x); }
                    foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                c.localScale = Vector3.one * escala;
                c.gameObject.SetActive(false);
                a.fase = Random.value * 10;
                aves[i] = a;
            }
        }

        // ---------- la bandada ----------
        public void Llegan(int c, Game g)
        {
            Armar();
            corral = c; sinComida = 0;
            var cc = Corrales.CentroDe(c);
            var centro = new Vector3(cc.x, 0, cc.y);
            var dir = Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * monte;
            for (int i = 0; i < aves.Length; i++)
            {
                var a = aves[i];
                a.estado = Estado.Vuela; a.t.gameObject.SetActive(true);
                a.desde = centro + Quaternion.Euler(0, Random.Range(-14f, 14f), 0) * dir * Random.Range(28f, 36f) + Vector3.up * Random.Range(11f, 16f);
                a.pos = a.desde; a.pico = 0; a.susto = 0; a.golpe = 0; a.grito = Random.Range(0.2f, 1.5f);
                a.planta = Elegir(g, a, centro, i);
                a.hacia = Posadero(a);
                a.vT = 0; a.vDur = Cotorras.Vuelo + Random.Range(-0.35f, 0.35f); a.arco = 3f;
            }
            g.sfx?.Cotorras(Vol(g, centro) * 0.7f, 4);
        }

        public void SeVan(Game g)
        {
            if (aves == null) return;
            var pj = g.player.transform.position;
            foreach (var a in aves)
            {
                if (a.estado == Estado.Lejos || a.estado == Estado.Huye) continue;
                Vector3 lejos = a.pos - pj; lejos.y = 0;
                lejos = lejos.sqrMagnitude > 0.01f ? lejos.normalized : monte;
                lejos = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * lejos;
                Volar(a, a.pos + lejos * Random.Range(30f, 40f) + Vector3.up * Random.Range(12f, 18f), Cotorras.Vuelo + Random.Range(0f, 0.8f), 1.5f);
                a.estado = a.golpe > 0 ? Estado.Golpeada : Estado.Huye;
                a.planta = null;
            }
            corral = -1;
            g.sfx?.Cotorras(Vol(g, Centro), 6);
        }

        public void Vaciar()
        {
            if (aves != null) foreach (var a in aves) { a.estado = Estado.Lejos; a.planta = null; a.t.gameObject.SetActive(false); }
            foreach (var p in piedras) { p.t.gameObject.SetActive(false); piedrasLibres.Push(p.t); }
            piedras.Clear();
            foreach (var p in plumas) if (p.t) Destroy(p.t.gameObject);
            plumas.Clear();
            corral = -1;
        }

        // Devuelve true si la bandada se quedó sin nada que comer (el juego la manda de vuelta).
        public bool Tick(float dt, Game g, BandadaReloj b)
        {
            PiedrasTick(dt, g);
            PlumasTick(dt, g);
            if (aves == null) return false;
            var pj = g.player.transform.position; var pj2 = new Vector2(pj.x, pj.z);
            bool alguienCome = false, posadas = false;
            for (int i = 0; i < aves.Length; i++)
            {
                var a = aves[i];
                if (a.estado == Estado.Lejos) continue;
                a.fase += dt; a.susto -= dt; a.grito -= dt;
                switch (a.estado)
                {
                    case Estado.Vuela:
                        if (a.planta != null && a.planta.g < 1) { a.planta = Elegir(g, a, pj, i); if (a.planta != null) Volar(a, Posadero(a), 0.7f, 0.5f); }
                        if (a.planta != null) a.hacia = Posadero(a);
                        if (Avanzar(a, dt)) { a.estado = Estado.Posada; a.pico = 0; a.cabeceo = 0; }
                        Alas(a, a.vT / a.vDur > 0.8f ? 40 : 75, 14, 50);
                        break;
                    case Estado.Posada:
                        posadas = true;
                        if (a.planta == null || a.planta.g < 1 || !a.planta.root.gameObject.activeInHierarchy)
                        {
                            a.planta = Elegir(g, a, pj, i);
                            if (a.planta != null) Saltar(a);
                            else { Quieta(a, dt); break; }
                            break;
                        }
                        a.pos = Posadero(a);
                        a.t.position = a.pos;
                        if (a.susto <= 0 && Cotorras.Asusta(new Vector2(a.pos.x, a.pos.z), pj2))
                        {
                            // pasaste cerca: se corre a la planta más lejos tuya y empieza de nuevo
                            var otra = Elegir(g, a, pj, i, lejosDe: true);
                            a.susto = 1.2f;
                            if (otra != null && otra != a.planta) { a.planta = otra; Saltar(a); if (a.grito <= 0) { g.sfx?.Cotorras(Vol(g, a.pos), 1); a.grito = 0.6f; } break; }
                        }
                        if (b.Comen)
                        {
                            alguienCome = true;
                            a.pico += dt;
                            a.planta.tug = Mathf.Max(a.planta.tug, 0.18f);
                            a.planta.sx = a.pos.x + Random.Range(-1f, 1f); a.planta.sz = a.pos.z + Random.Range(-1f, 1f);
                            if (Random.value < dt * 1.6f) g.fx?.Burst(a.planta.Top, 2, Fx.LeafColors, 1.2f);
                            if (Random.value < dt * 2.2f) g.sfx?.Picotazo(Vol(g, a.pos));
                            if (a.pico >= Cotorras.Picoteo) Comer(a, g, pj, i);
                        }
                        if (a.grito <= 0) { if (Random.value < 0.35f) g.sfx?.Cotorras(Vol(g, a.pos) * 0.6f, 1); a.grito = Random.Range(2f, 5f); }
                        Quieta(a, dt);
                        break;
                    case Estado.Golpeada:
                        // da una vuelta en el aire, sacude las alas y se va con las demás
                        a.golpe -= dt;
                        a.giro += dt * 900;
                        if (Avanzar(a, dt)) Apagar(a);
                        Alas(a, 80, 20, 70);
                        if (a.golpe <= 0) a.estado = Estado.Huye;
                        break;
                    default:   // Huye
                        if (Avanzar(a, dt)) Apagar(a);
                        Alas(a, 75, 15, 55);
                        break;
                }
                Orientar(a, dt);
            }
            // nadie posado con planta: si dura, se van
            if (b.Comen && posadas && !alguienCome) sinComida += dt; else sinComida = 0;
            return sinComida > 2.5f;
        }

        void Apagar(Ave a) { a.estado = Estado.Lejos; a.t.gameObject.SetActive(false); a.planta = null; a.giro = 0; }

        void Comer(Ave a, Game g, Vector3 pj, int i)
        {
            var p = a.planta;
            if (p.gold) g.fx?.Burst(p.Top, 10, p.arco ? Fx.ArcoColors : Fx.GoldColors, 2.5f);
            g.fx?.Burst(p.Top, 10, Fx.LeafColors, 2.6f);
            p.g = 0; p.gold = false; p.arco = false; p.pop = 0.3f;
            g.S.comidas++;
            g.sfx?.Picotazo(Vol(g, a.pos) * 1.4f);
            a.pico = 0;
            a.planta = Elegir(g, a, pj, i);
            if (a.planta != null) Saltar(a);
        }

        // La planta madura y libre del corral que le toca: al llegar, una distinta para cada una; si se corre, la más lejos tuya.
        Plant Elegir(Game g, Ave yo, Vector3 pj, int idx, bool lejosDe = false)
        {
            if (corral < 0) return null;
            cand.Clear(); libres.Clear(); candP.Clear();
            foreach (var p in g.field.plants)
            {
                if (p.raza != corral || p.g < 1 || p.res != null) continue;
                bool ocupada = false;
                foreach (var o in aves) if (o != yo && o.estado != Estado.Lejos && o.planta == p) ocupada = true;
                candP.Add(p); cand.Add(new Vector2(p.x, p.z)); libres.Add(!ocupada);
            }
            if (candP.Count == 0) return null;
            int k;
            if (lejosDe) k = Cotorras.ElegirPlanta(cand, libres, new Vector2(pj.x, pj.z));
            else
            {
                // al azar entre las libres (cada una arranca por una distinta)
                int n = 0; foreach (var l in libres) if (l) n++;
                if (n == 0) return null;
                int pick = Random.Range(0, n); k = -1;
                for (int i = 0; i < libres.Count; i++) if (libres[i] && pick-- == 0) { k = i; break; }
            }
            return k >= 0 ? candP[k] : null;
        }

        Vector3 Posadero(Ave a) => a.planta != null ? a.planta.Top + Vector3.up * 0.04f : a.pos;

        void Volar(Ave a, Vector3 hacia, float dur, float arco)
        {
            a.desde = a.pos; a.hacia = hacia; a.vT = 0; a.vDur = Mathf.Max(0.2f, dur); a.arco = arco;
        }

        void Saltar(Ave a)
        {
            a.estado = Estado.Vuela; a.pico = 0;
            Volar(a, Posadero(a), 0.55f + 0.08f * Vector3.Distance(a.pos, Posadero(a)), 0.6f);
        }

        // Avanza por un arco de desde a hacia; true al llegar.
        bool Avanzar(Ave a, float dt)
        {
            a.vT += dt;
            float k = Mathf.Clamp01(a.vT / a.vDur), e = Mathf.SmoothStep(0, 1, k);
            Vector3 p = Vector3.LerpUnclamped(a.desde, a.hacia, e) + Vector3.up * (a.arco * 4 * k * (1 - k));
            Vector3 d = p - a.pos; d.y = 0;
            if (d.sqrMagnitude > 1e-6f) a.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            a.inclina = Mathf.Lerp(a.inclina, Mathf.Clamp((p.y - a.pos.y) / Mathf.Max(dt, 1e-4f) * -2.5f, -25, 25), 1 - Mathf.Exp(-8 * dt));
            a.pos = p; a.t.position = p;
            return k >= 1;
        }

        void Quieta(Ave a, float dt)
        {
            a.inclina = Mathf.Lerp(a.inclina, 0, 1 - Mathf.Exp(-10 * dt));
            Alas(a, 0, 0, 0);
            if (a.pico > 0 && a.planta != null)
            {
                // picotea: cabezazos cortos hacia el cogollo
                a.cabeceo = 42 * Mathf.Pow(Mathf.Abs(Mathf.Sin(a.fase * 7.5f)), 3);
                a.mira = 0;
            }
            else
            {
                a.cabeceo = Mathf.Lerp(a.cabeceo, 0, 1 - Mathf.Exp(-10 * dt));
                a.mira = 35 * Mathf.Sin(a.fase * 0.9f) * Mathf.Sin(a.fase * 0.37f);
            }
        }

        void Alas(Ave a, float abiertas, float hz, float amplitud)
        {
            float flap = amplitud * Mathf.Sin(a.fase * hz * Mathf.PI * 2);
            if (a.alaI) a.alaI.rotation = a.t.rotation * Quaternion.AngleAxis(a.ladoI * flap, Vector3.forward) * Quaternion.AngleAxis(-a.ladoI * abiertas, Vector3.up) * a.alaIRest;
            if (a.alaD) a.alaD.rotation = a.t.rotation * Quaternion.AngleAxis(a.ladoD * flap, Vector3.forward) * Quaternion.AngleAxis(-a.ladoD * abiertas, Vector3.up) * a.alaDRest;
        }

        void Orientar(Ave a, float dt)
        {
            a.t.rotation = Quaternion.Euler(a.inclina, a.yaw, 0) * Quaternion.AngleAxis(a.giro, Vector3.forward);
            if (a.cabeza) a.cabeza.rotation = a.t.rotation * Quaternion.AngleAxis(a.cabeceo, Vector3.right) * Quaternion.AngleAxis(a.mira, Vector3.up) * a.cabezaRest;
            // las alas se acomodan después de girar el cuerpo
            if (a.estado == Estado.Posada) Alas(a, 0, 0, 0);
        }

        static float Vol(Game g, Vector3 p) => Mathf.Clamp01(1.15f - Vector3.Distance(g.player.transform.position, p) / 32f);

        // ---------- piedras ----------
        // auto: la tiró la gomera automática, que espanta también al pasar cerca (AutoGomera.Roce)
        public void Tirar(Vector3 desde, Vector3 vel, bool auto = false)
        {
            Transform t = piedrasLibres.Count > 0 ? piedrasLibres.Pop() : null;
            if (!t)
            {
                var go = piedraMolde ? Instantiate(piedraMolde, transform) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                if (!piedraMolde) { Destroy(go.GetComponent<Collider>()); go.transform.localScale = Vector3.one * 0.045f; }
                go.name = "Piedra"; t = go.transform;
            }
            t.gameObject.SetActive(true); t.position = desde;
            piedras.Add(new Piedra { t = t, p = desde, v = vel, auto = auto });
        }

        void PiedrasTick(float dt, Game g)
        {
            for (int i = piedras.Count - 1; i >= 0; i--)
            {
                var s = piedras[i];
                s.edad += dt;
                var antes = Gomera.Paso(ref s.p, ref s.v, dt);
                s.t.position = s.p;
                s.t.rotation *= Quaternion.Euler(720 * dt, 310 * dt, 0);
                bool fin = s.edad > Gomera.VidaPiedra;
                // ¿le pegó a una?
                int pego = -1;
                if (aves != null)
                    for (int k = 0; k < aves.Length && pego < 0; k++)
                    {
                        var a = aves[k];
                        if (Tirable(a) && Gomera.Pega(antes, s.p, Pecho(a), Cotorras.Golpe * escala)) pego = k;
                    }
                if (pego >= 0)
                {
                    var a = aves[pego];
                    a.golpe = 0.6f; a.giro = 0;
                    g.fx?.Burst(a.pos + Vector3.up * 0.15f, 14, Fx.LeafColors, 2.8f);
                    g.Pedrada(a.pos + Vector3.up * 0.2f, true);
                    fin = true;
                }
                else
                {
                    // ¿cayó o pegó contra algo?
                    Vector3 donde = s.p; bool choca = false;
                    if (Physics.Linecast(antes, s.p, out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<PlayerController>()) { donde = hit.point; choca = true; }
                    else if (s.p.y < GroundShape.Height(s.p.x, s.p.z)) { donde = new Vector3(s.p.x, GroundShape.Height(s.p.x, s.p.z), s.p.z); choca = true; }
                    bool susto = false;
                    if (choca)
                    {
                        float cerca = MasCerca(donde);
                        huboChoque = true; choqueCon = hit.collider; choqueEn = donde; choqueCerca = cerca;
                        g.fx?.Burst(donde + Vector3.up * 0.05f, 6, Fx.DustColors, 1.6f);
                        g.sfx?.Piedra(Vol(g, donde));
                        susto = cerca >= 0 && cerca < Cotorras.SustoPiedra;   // cayó al lado de una
                        fin = true;
                    }
                    // la de la torreta espanta también al pasar cerca, cuando ya se ve que no le pegó a ninguna
                    if (s.auto && s.roce.Paso(RozaAlguna(antes, s.p), fin)) susto = true;
                    if (susto) g.Pedrada(donde, false);
                }
                if (fin) { s.t.gameObject.SetActive(false); piedrasLibres.Push(s.t); piedras.RemoveAt(i); }
            }
        }

        // Para las pruebas: contra qué dio la última piedra que no le pegó a ninguna, y a cuánto de la más cercana.
        bool huboChoque; Collider choqueCon; Vector3 choqueEn; float choqueCerca;
        public string UltimoChoque => !huboChoque ? "nada" :
            $"{(choqueCon ? choqueCon.name + " de " + choqueCon.transform.root.name : "el piso")} en {choqueEn}, a {choqueCerca:0.0} m de la cotorra más cercana";

        // A las posadas y a las que vuelan se les puede pegar. El golpe y el roce se miden al pecho; el susto de la
        // piedra que cae al lado, a los pies.
        static bool Tirable(Ave a) => a.estado == Estado.Posada || a.estado == Estado.Vuela;
        Vector3 Pecho(Ave a) => a.pos + Vector3.up * 0.15f * escala;

        // A cuánto de la cotorra más cercana (de sus pies) queda el punto; -1 si no hay ninguna.
        float MasCerca(Vector3 p)
        {
            float d = float.MaxValue;
            if (aves != null)
                foreach (var a in aves)
                    if (Tirable(a)) d = Mathf.Min(d, Vector3.Distance(a.pos, p));
            return d == float.MaxValue ? -1 : d;
        }

        bool RozaAlguna(Vector3 antes, Vector3 ahora)
        {
            if (aves == null) return false;
            foreach (var a in aves)
                if (Tirable(a) && AutoGomera.Roza(antes, ahora, Pecho(a))) return true;
            return false;
        }

        // ---------- plumas ----------
        public void SoltarPluma(Vector3 donde)
        {
            if (!plumaPrefab) return;
            donde = Bloqueos.AlCerco(donde, 0.5f);   // la de una cotorra golpeada afuera del borde cae adentro
            var go = Instantiate(plumaPrefab, transform);
            go.name = "Pluma";
            go.transform.position = donde; go.transform.localScale = Vector3.one * escalaPluma;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            plumas.Add(new Pluma { t = go.transform, p = donde, fase = Random.value * 6, giro = Random.Range(0f, 360f) });
        }

        void PlumasTick(float dt, Game g)
        {
            var pj = g.player.transform.position;
            for (int i = plumas.Count - 1; i >= 0; i--)
            {
                var f = plumas[i];
                f.edad += dt; f.fase += dt;
                float piso = GroundShape.Height(f.p.x, f.p.z);
                if (!f.enPiso)
                {
                    // baja hamacándose, como las plumas de verdad
                    f.caida = Mathf.MoveTowards(f.caida, 1.1f, dt * 3);
                    f.p += new Vector3(Mathf.Cos(f.fase * 3.1f) * 1.2f, -f.caida, Mathf.Sin(f.fase * 2.3f) * 0.5f) * dt;
                    if (f.p.y <= piso + 0.35f) { f.enPiso = true; f.p.y = piso + 0.35f; }
                    f.t.rotation = Quaternion.Euler(Mathf.Sin(f.fase * 3.1f) * 35, f.giro + f.fase * 40, Mathf.Cos(f.fase * 2.3f) * 20);
                }
                else
                {
                    // en el piso flota un poquito, gira y brilla cada tanto, para que se vea entre el pasto
                    if (Mathf.Repeat(f.fase, 0.9f) < dt) g.fx?.Burst(f.t.position, 3, Fx.CoinColors, 0.8f);
                    f.t.rotation = Quaternion.Euler(Mathf.Sin(f.fase * 1.7f) * 12, f.giro + f.fase * 50, 8);
                }
                float y = f.enPiso ? piso + 0.35f + 0.06f * Mathf.Sin(f.fase * 2.2f) : f.p.y;
                f.t.position = new Vector3(f.p.x, y, f.p.z);
                float quedan = Cotorras.PlumaDura - f.edad;
                f.t.localScale = Vector3.one * escalaPluma * Mathf.Clamp01(quedan / 2f);
                bool levanta = !g.Abajo && new Vector2(pj.x - f.p.x, pj.z - f.p.z).sqrMagnitude < Cotorras.AlcancePluma * Cotorras.AlcancePluma && Mathf.Abs(pj.y + 1f - y) < 2.5f;
                if (levanta) g.LevantarPluma(f.t.position);
                if (levanta || quedan <= 0) { Destroy(f.t.gameObject); plumas.RemoveAt(i); }
            }
        }
    }
}

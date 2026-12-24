// La mesa de blackjack en 3D (ROADMAP §8.11): las cartas salen del zapato de a una, vuelan a su lugar y se dan vuelta;
// las fichas son tu plata a la vista (pilas a tu izquierda), van al círculo cuando apostás, y el Gordo se las lleva a su
// bandeja o te paga al lado de la apuesta. Todo sale del estado de Blackjack (Game.Bj): cada cuadro se calcula qué tiene
// que haber en cada lugar y las piezas que sobran o faltan viajan de un lado a otro. Las medidas, de MesaBJ.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class BlackjackVista : MonoBehaviour
    {
        [Header("Lugares (de Casa.fbx)")]
        public Transform mesa;                 // centro del borde recto a la altura del paño; forward hacia el Gordo
        public Transform silla, crupier, zapato, descarte;
        [Header("Materiales")]
        public Material matCartas, matFichas;

        public const float Salida = 0.2f;          // segundos entre carta y carta que sale del zapato
        public const float CobroDemora = 1.6f;     // con el resultado a la vista, después de esto las fichas vuelven a tu lado

        public event System.Action CartaSale;      // para el sonido
        public event System.Action<int> FichasCaen;

        // ---------- una pieza que vuela de un lugar a otro ----------
        sealed class Pieza
        {
            public Transform t;
            Vector3 desde, hasta; Quaternion rDesde, rHasta;
            float t0, dur, alto; bool volando, arranco;
            public bool Volando => volando;
            public Vector3 Hasta => hasta;
            public bool Esperando(float ahora) => volando && ahora < t0;

            public void Poner(Vector3 p, Quaternion r) { hasta = p; rHasta = r; volando = false; t.SetPositionAndRotation(p, r); }

            public void Ir(Vector3 p, Quaternion r, float ahora, float demora, float duracion, float altura)
            {
                if ((p - hasta).sqrMagnitude < 1e-8f && Quaternion.Angle(r, rHasta) < 0.5f) return;
                desde = t.position; rDesde = t.rotation; hasta = p; rHasta = r;
                t0 = ahora + demora; dur = Mathf.Max(0.01f, duracion); alto = altura; volando = true; arranco = false;
            }

            // 1: arrancó en este cuadro · 2: llegó en este cuadro · 0: nada
            public int Tick(float ahora)
            {
                if (!volando || ahora < t0) return 0;
                int ev = arranco ? 0 : 1; arranco = true;
                float u = Mathf.Clamp01((ahora - t0) / dur);
                float e = 1 - (1 - u) * (1 - u) * (1 - u);
                var p = Vector3.LerpUnclamped(desde, hasta, e) + Vector3.up * (alto * 4 * u * (1 - u));
                t.SetPositionAndRotation(p, Quaternion.Slerp(rDesde, rHasta, e));
                if (u >= 1) { volando = false; return 2; }
                return ev;
            }
        }

        sealed class CartaV { public readonly Pieza p = new Pieza(); public MeshFilter mf; public int id; public bool tira; public float sale; }
        sealed class FichaV { public readonly Pieza p = new Pieza(); public MeshFilter mf; public int valor, pila = -1, id; public bool muere; public float escala = 1, escalaMeta = 1, demora; }

        enum Tipo { Banca, Armada, Apuesta, Doble, Premio, Seguro, PremioSeguro, Rack }
        sealed class Pila
        {
            public Tipo tipo; public int mano; public Vector2 pos;
            public readonly int[] deseo = new int[Fichas.Valores.Length], usado = new int[Fichas.Valores.Length];
            public readonly List<FichaV> fichas = new List<FichaV>();
        }

        readonly Dictionary<int, CartaV> cartas = new Dictionary<int, CartaV>();
        readonly List<CartaV> poolCartas = new List<CartaV>();
        readonly List<int> fuera = new List<int>();
        readonly List<FichaV> fichas = new List<FichaV>();
        readonly List<FichaV> poolFichas = new List<FichaV>();
        readonly List<Pila> pilas = new List<Pila>();
        readonly List<FichaV>[] sueltas = new List<FichaV>[Fichas.Valores.Length];
        readonly HashSet<int> vivas = new HashSet<int>();
        static readonly System.Comparison<FichaV> PorValor = (a, b) => a.valor != b.valor ? b.valor.CompareTo(a.valor) : a.id.CompareTo(b.id);
        Mesh[] mallasCarta;     // [palo * 13 + valor - 1]
        Mesh[] mallasFicha;
        float proximaSalida;
        int fichaSerie, rondaCartas = -1;
        Game g;

        // lo que se vio de la ronda: el resultado se muestra cuando las cartas quedaron quietas
        int rondaVista = -1; bool finVisto; float finT, seguroT = -1;

        public bool Ocupada { get { foreach (var c in cartas.Values) if (c.p.Volando) return true; return false; } }
        // de la ronda que está en juego: recién repartida, la vista todavía no la vio y no vale lo de la anterior
        bool RondaAlDia => g && rondaVista == g.Bj.Rondas;
        public bool ResultadoALaVista => finVisto && RondaAlDia;
        public bool Cobrado => finVisto && finT >= CobroDemora && RondaAlDia;

        void Awake()
        {
            for (int i = 0; i < sueltas.Length; i++) sueltas[i] = new List<FichaV>();
            mallasCarta = new Mesh[52];
            for (int p = 0; p < 4; p++)
                for (int v = 1; v <= 13; v++) mallasCarta[p * 13 + v - 1] = MallaCarta(MesaBJ.Cara(v, p), MesaBJ.Dorso);
            mallasFicha = new Mesh[Fichas.Valores.Length];
            for (int f = 0; f < mallasFicha.Length; f++) mallasFicha[f] = MallaFicha(f);
            pilas.Clear();
            for (int f = 0; f < Fichas.Valores.Length; f++) pilas.Add(new Pila { tipo = Tipo.Banca, pos = MesaBJ.Banca(f) });
            pilas.Add(new Pila { tipo = Tipo.Armada, pos = MesaBJ.Apuesta(0, 1) });
            for (int i = 0; i < Blackjack.MaxManos; i++)
            {
                pilas.Add(new Pila { tipo = Tipo.Apuesta, mano = i });
                pilas.Add(new Pila { tipo = Tipo.Doble, mano = i });
                pilas.Add(new Pila { tipo = Tipo.Premio, mano = i });
            }
            pilas.Add(new Pila { tipo = Tipo.Seguro, pos = MesaBJ.Seguro });
            pilas.Add(new Pila { tipo = Tipo.PremioSeguro, pos = MesaBJ.Seguro + new Vector2(MesaBJ.AlLado, 0) });
            for (int f = 0; f < Fichas.Valores.Length; f++) pilas.Add(new Pila { tipo = Tipo.Rack, pos = MesaBJ.Rack(f) });
        }

        Pila PilaDe(Tipo t, int mano = 0)
        {
            foreach (var p in pilas) if (p.tipo == t && p.mano == mano) return p;
            return null;
        }

        // ---------- mallas ----------
        static Mesh MallaCarta(Rect cara, Rect dorso)
        {
            float w = MesaBJ.CartaAncho / 2, l = MesaBJ.CartaLargo / 2, r = MesaBJ.CartaRadio, h = MesaBJ.CartaGrosor / 2;
            const int seg = 4;
            var borde = new List<Vector2>();
            Vector2[] centros = { new Vector2(w - r, l - r), new Vector2(-w + r, l - r), new Vector2(-w + r, -l + r), new Vector2(w - r, -l + r) };
            for (int c = 0; c < 4; c++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (c * 90 + 90f * i / seg) * Mathf.Deg2Rad;
                    borde.Add(centros[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            int n = borde.Count;
            var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>();
            Vector2 UvDe(Rect q, Vector2 p, bool espejo) => new Vector2(q.x + ((espejo ? -p.x : p.x) / (2 * w) + 0.5f) * q.width, q.y + (p.y / (2 * l) + 0.5f) * q.height);
            // arriba la cara del número; abajo el dorso (espejado: se ve cuando la carta está dada vuelta)
            for (int lado = 0; lado < 2; lado++)
            {
                float y = lado == 0 ? h : -h; var nn = lado == 0 ? Vector3.up : Vector3.down;
                var q = lado == 0 ? cara : dorso;
                int c0 = V.Count;
                V.Add(new Vector3(0, y, 0)); N.Add(nn); U.Add(UvDe(q, Vector2.zero, lado == 1));
                foreach (var p in borde) { V.Add(new Vector3(p.x, y, p.y)); N.Add(nn); U.Add(UvDe(q, p, lado == 1)); }
                for (int i = 0; i < n; i++)
                {
                    int a = c0 + 1 + i, b = c0 + 1 + (i + 1) % n;
                    if (lado == 0) { T.Add(c0); T.Add(b); T.Add(a); } else { T.Add(c0); T.Add(a); T.Add(b); }
                }
            }
            // el canto, color papel
            var uvCanto = new Vector2(cara.x + cara.width * 0.02f, cara.y + cara.height * 0.5f);
            for (int i = 0; i < n; i++)
            {
                var p0 = borde[i]; var p1 = borde[(i + 1) % n];
                var nn = new Vector3(p0.x + p1.x, 0, p0.y + p1.y).normalized;
                int k = V.Count;
                V.Add(new Vector3(p0.x, h, p0.y)); V.Add(new Vector3(p1.x, h, p1.y)); V.Add(new Vector3(p1.x, -h, p1.y)); V.Add(new Vector3(p0.x, -h, p0.y));
                for (int j = 0; j < 4; j++) { N.Add(nn); U.Add(uvCanto); }
                T.Add(k); T.Add(k + 1); T.Add(k + 2); T.Add(k); T.Add(k + 2); T.Add(k + 3);
            }
            return Armar("Carta", V, N, U, T);
        }

        static Mesh MallaFicha(int f)
        {
            float R = MesaBJ.FichaRadio, h = MesaBJ.FichaAlto / 2;
            const int seg = 28;
            var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>();
            for (int lado = 0; lado < 2; lado++)
            {
                float y = lado == 0 ? h : -h; var nn = lado == 0 ? Vector3.up : Vector3.down;
                int c0 = V.Count;
                V.Add(new Vector3(0, y, 0)); N.Add(nn); U.Add(MesaBJ.FichaCara(f, 0, 0));
                for (int i = 0; i < seg; i++)
                {
                    float a = 2 * Mathf.PI * i / seg, cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                    V.Add(new Vector3(R * cx, y, R * cz)); N.Add(nn); U.Add(MesaBJ.FichaCara(f, lado == 0 ? cx : -cx, cz));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = c0 + 1 + i, b = c0 + 1 + (i + 1) % seg;
                    if (lado == 0) { T.Add(c0); T.Add(b); T.Add(a); } else { T.Add(c0); T.Add(a); T.Add(b); }
                }
            }
            int s0 = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                V.Add(d * R + Vector3.down * h); N.Add(d); U.Add(MesaBJ.FichaCanto(f, i / (float)seg, 0));
                V.Add(d * R + Vector3.up * h); N.Add(d); U.Add(MesaBJ.FichaCanto(f, i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int b0 = s0 + 2 * i, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                T.Add(t0); T.Add(t1); T.Add(b1); T.Add(t0); T.Add(b1); T.Add(b0);
            }
            return Armar("Ficha" + f, V, N, U, T);
        }

        static Mesh Armar(string nombre, List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T)
        {
            var m = new Mesh { name = nombre };
            m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0);
            var col = new Color[V.Count]; for (int i = 0; i < col.Length; i++) col[i] = Color.white;
            m.colors = col;
            m.RecalculateBounds();
            return m;
        }

        // ---------- en el mundo ----------
        public Vector3 Mundo(Vector2 p, float alto = 0) => mesa.TransformPoint(new Vector3(p.x, alto, p.y));
        Quaternion Plano(float yaw, bool bocaAbajo) => mesa.rotation * Quaternion.Euler(0, yaw, bocaAbajo ? 180 : 0);
        static float Giro(int id, float grados) => (((id * 7919) % 1000) / 1000f - 0.5f) * 2 * grados;
        static Vector2 Jitter(int id) => new Vector2(Giro(id, 0.0016f), Giro(id * 3 + 1, 0.0016f));

        // Para las etiquetas de la interfaz: arriba de cada mano, de las cartas del Gordo y de cada apuesta.
        public Vector3 PosMano(int i, int n, int cartas) => Mundo(MesaBJ.EnMano(i, n, Mathf.Max(0, cartas - 1)) + new Vector2(0, MesaBJ.CartaLargo * 0.5f + 0.012f), 0.01f);
        public Vector3 PosGordo => Mundo(new Vector2(0, MesaBJ.GordoZ + MesaBJ.CartaLargo * 0.5f + 0.02f), 0.01f);
        public Vector3 PosApuesta(int i, int n) => Mundo(MesaBJ.Apuesta(i, n), 0.02f);

        // ---------- cada cuadro ----------
        void LateUpdate()
        {
            if (!g) { g = Game.I; if (!g || !mesa) return; }
            float ahora = Time.time, dt = Time.deltaTime;
            var b = g.Bj;
            Cartas(b, ahora);
            if (b.Rondas != rondaVista) { rondaVista = b.Rondas; finVisto = false; finT = 0; seguroT = -1; }
            if (b.Fase == FaseBJ.Fin && !Ocupada && !finVisto) finVisto = true;
            if (finVisto) finT += dt;
            if (b.Seguro > 0 && seguroT < 0) seguroT = 0;
            if (seguroT >= 0) seguroT += dt;
            Fichero(b, ahora);
            int caen = 0;
            for (int i = fichas.Count - 1; i >= 0; i--)
            {
                var f = fichas[i];
                if (f.p.Tick(ahora) == 2) { if (f.muere) f.escalaMeta = 0; else caen++; }
                f.escala = Mathf.MoveTowards(f.escala, f.escalaMeta, dt * 7f);
                f.p.t.localScale = Vector3.one * f.escala;
                if (f.muere && !f.p.Volando && f.escala <= 0.001f) { f.p.t.gameObject.SetActive(false); f.pila = -1; fichas.RemoveAt(i); poolFichas.Add(f); }
            }
            if (caen > 0) FichasCaen?.Invoke(caen);
        }

        // ---------- cartas: una por cada Carta.Id en juego ----------
        void Cartas(Blackjack b, float ahora)
        {
            // ronda nueva: primero las de la mano anterior se van al descarte, después sale lo nuevo
            if (b.Rondas != rondaCartas) { rondaCartas = b.Rondas; if (cartas.Count > 0) proximaSalida = Mathf.Max(proximaSalida, ahora + 0.45f); }
            vivas.Clear();
            int n = b.Manos.Count;
            // en el orden en que salieron del zapato: vos, Gordo, vos, Gordo, y después lo que se pide
            for (int k = 0; k < b.Gordo.Count; k++)
            {
                var c = b.Gordo[k];
                Llevar(CartaDe(c, ahora), Mundo(MesaBJ.EnGordo(k, b.Gordo.Count), 0.0007f + k * 0.0014f), Plano(Giro(c.Id, 2.5f), k == 1 && b.Tapada), ahora);
            }
            for (int i = 0; i < n; i++)
            {
                var m = b.Manos[i];
                for (int k = 0; k < m.Cartas.Count; k++)
                {
                    var c = m.Cartas[k];
                    float yaw = m.Doblada && k == m.Cartas.Count - 1 ? 90 : Giro(c.Id, 3f);   // la del doble va atravesada
                    Llevar(CartaDe(c, ahora), Mundo(MesaBJ.EnMano(i, n, k), 0.0007f + k * 0.0014f), Plano(yaw, false), ahora);
                }
            }
            fuera.Clear();
            foreach (var kv in cartas)
            {
                var v = kv.Value;
                if (!vivas.Contains(kv.Key) && !v.tira)
                {
                    v.tira = true;
                    var d = descarte ? descarte.position : Mundo(new Vector2(-0.7f, -0.22f), 0.05f);
                    var rd = (descarte ? descarte.rotation : mesa.rotation) * Quaternion.Euler(0, Giro(kv.Key, 10f), 180);
                    v.p.Ir(d + Vector3.up * (0.0015f * (kv.Key % 12)), rd, ahora, 0.04f * (kv.Key % 5), 0.4f, 0.07f);
                }
                int ev = v.p.Tick(ahora);
                if (ev == 1 && !v.tira) CartaSale?.Invoke();
                if (v.tira && !v.p.Volando) fuera.Add(kv.Key);
            }
            foreach (var id in fuera) { var v = cartas[id]; v.p.t.gameObject.SetActive(false); cartas.Remove(id); poolCartas.Add(v); }
        }

        CartaV CartaDe(Carta c, float ahora)
        {
            vivas.Add(c.Id);
            if (cartas.TryGetValue(c.Id, out var v)) return v;
            if (poolCartas.Count > 0) { v = poolCartas[poolCartas.Count - 1]; poolCartas.RemoveAt(poolCartas.Count - 1); }
            else
            {
                v = new CartaV();
                var go = new GameObject("Carta");
                go.transform.SetParent(transform, false);
                v.mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = matCartas;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                v.p.t = go.transform;
            }
            v.id = c.Id; v.tira = false;
            v.mf.sharedMesh = mallasCarta[c.Palo * 13 + c.Valor - 1];
            v.p.t.gameObject.SetActive(true);
            v.p.Poner(zapato ? zapato.position : Mundo(new Vector2(0.62f, -0.2f), 0.07f), Plano(-80, true));
            // sale cuando le toca: una atrás de otra
            v.sale = Mathf.Max(ahora, proximaSalida);
            proximaSalida = v.sale + Salida;
            cartas[c.Id] = v;
            return v;
        }

        void Llevar(CartaV v, Vector3 pos, Quaternion rot, float ahora)
        {
            bool lejos = (pos - v.p.Hasta).sqrMagnitude > 0.0004f;
            v.p.Ir(pos, rot, ahora, Mathf.Max(0, v.sale - ahora), lejos ? 0.34f : 0.26f, lejos ? 0.05f : 0.035f);
        }

        // ---------- fichas ----------
        void Fichero(Blackjack b, float ahora)
        {
            foreach (var p in pilas) { System.Array.Clear(p.deseo, 0, p.deseo.Length); System.Array.Clear(p.usado, 0, p.usado.Length); p.fichas.Clear(); }
            var S = g.S;
            int n = Mathf.Max(1, b.Manos.Count);
            bool fin = b.Fase == FaseBJ.Fin && finVisto;
            bool cobrado = fin && finT >= CobroDemora;
            bool pierde = fin && !cobrado;                 // lo que sobra en la mesa se lo lleva el Gordo
            bool enMesa = b.Manos.Count > 0 && (b.EnMano || (b.Fase == FaseBJ.Fin && !cobrado));
            // tu plata a la vista: lo que volvió de la mano todavía no llegó a tu lado hasta que el Gordo cobra
            float banca = S.money - (b.Fase == FaseBJ.Fin && !cobrado ? b.Pago : 0) - (enMesa ? 0 : g.BjArmada);
            // sentado (o con una mano en juego) tus fichas están en la mesa; parado, en el bolsillo
            int nF = Fichas.Valores.Length;
            if (g.BjOpen || enMesa)
            {
                var bd = Fichas.Desglose(Mathf.Max(0, banca));
                for (int f = 0; f < nF; f++) pilas[f].deseo[f] = Mathf.Min(bd[f], MesaBJ.TopeBanca);
            }
            for (int f = 0; f < nF; f++) pilas[pilas.Count - nF + f].deseo[f] = MesaBJ.RackPila;

            if (enMesa)
            {
                for (int i = 0; i < b.Manos.Count; i++)
                {
                    var m = b.Manos[i];
                    float apuesta = m.Doblada ? m.Apuesta / 2 : m.Apuesta;
                    var ap = PilaDe(Tipo.Apuesta, i); ap.pos = MesaBJ.Apuesta(i, n);
                    var db = PilaDe(Tipo.Doble, i); db.pos = MesaBJ.Doble(i, n);
                    var pr = PilaDe(Tipo.Premio, i); pr.pos = MesaBJ.Premio(i, n);
                    if (!fin) { Desear(ap, apuesta); if (m.Doblada) Desear(db, apuesta); continue; }
                    switch (m.Resultado)
                    {
                        case ResultadoBJ.Blackjack: case ResultadoBJ.Gana: case ResultadoBJ.GordoSePasa: case ResultadoBJ.Empata:
                            Desear(ap, apuesta); if (m.Doblada) Desear(db, apuesta);
                            Desear(pr, m.Pago - m.Apuesta);
                            break;
                        case ResultadoBJ.Rendido:
                            Desear(ap, m.Pago);
                            break;
                    }
                }
                if (b.Seguro > 0)
                {
                    bool gano = b.PagoSeguro > 0;
                    if (gano) { Desear(PilaDe(Tipo.Seguro), b.Seguro); Desear(PilaDe(Tipo.PremioSeguro), b.PagoSeguro - b.Seguro); }
                    else if (seguroT < 0.9f) Desear(PilaDe(Tipo.Seguro), b.Seguro);   // se ve un rato y el Gordo se lo lleva
                }
            }
            else Desear(PilaDe(Tipo.Armada), g.BjArmada);

            // 1) lo que ya está donde tiene que estar se queda; lo demás queda suelto
            for (int d = 0; d < sueltas.Length; d++) sueltas[d].Clear();
            foreach (var f in fichas)
            {
                if (f.muere) continue;
                var p = f.pila >= 0 ? pilas[f.pila] : null;
                if (p != null && p.usado[f.valor] < p.deseo[f.valor]) { p.usado[f.valor]++; p.fichas.Add(f); }
                else sueltas[f.valor].Add(f);
            }
            // 2) lo que falta se completa con las sueltas del mismo valor; si no hay, sale de tu pila o de la bandeja
            int kRack = 0, kPago = 0, kOtra = 0;
            for (int pi = 0; pi < pilas.Count; pi++)
            {
                var p = pilas[pi];
                for (int d = 0; d < sueltas.Length; d++)
                    while (p.usado[d] < p.deseo[d])
                    {
                        FichaV f; var s = sueltas[d];
                        bool deLaBandeja = p.tipo == Tipo.Premio || p.tipo == Tipo.PremioSeguro || (pierde && p.tipo != Tipo.Banca);
                        if (s.Count > 0) { f = s[s.Count - 1]; s.RemoveAt(s.Count - 1); f.demora = (deLaBandeja ? 0.45f + 0.04f * kPago++ : 0.03f * kOtra++); }
                        else if (p.tipo == Tipo.Banca || p.tipo == Tipo.Rack)
                        {
                            f = Nueva(d, Mundo(p.pos + Jitter(fichaSerie + 1), MesaBJ.FichaAlto * (p.usado[d] + 0.5f)));
                            f.escala = 0; f.demora = 0;
                        }
                        else if (deLaBandeja) { f = Nueva(d, Mundo(MesaBJ.Rack(d), MesaBJ.FichaAlto * (MesaBJ.RackPila + 0.5f))); f.demora = 0.45f + 0.04f * kPago++; }
                        else { f = Nueva(d, Mundo(MesaBJ.Banca(d), MesaBJ.FichaAlto * (pilas[d].deseo[d] + 0.5f))); f.demora = 0.03f * kOtra++; }
                        f.pila = pi; p.usado[d]++; p.fichas.Add(f);
                    }
            }
            // 3) las que sobran: de tu pila se esfuman (cambio), de la mesa van a la bandeja si las perdiste o a tu lado si no
            for (int d = 0; d < sueltas.Length; d++)
                foreach (var f in sueltas[d])
                {
                    var tipo = f.pila >= 0 ? pilas[f.pila].tipo : Tipo.Banca;
                    f.pila = -1; f.muere = true;
                    if (tipo == Tipo.Banca || tipo == Tipo.Rack) { f.escalaMeta = 0; continue; }
                    bool alRack = pierde || (tipo == Tipo.Seguro && b.PagoSeguro <= 0);
                    var meta = alRack ? Mundo(MesaBJ.Rack(d), MesaBJ.FichaAlto * (MesaBJ.RackPila + 0.5f))
                                      : Mundo(MesaBJ.Banca(d), MesaBJ.FichaAlto * (pilas[d].deseo[d] + 0.5f));
                    f.p.Ir(meta, Plano(Giro(f.id, 180), false), ahora, alRack ? 0.035f * kRack++ : 0.03f * kOtra++, 0.36f, 0.06f);
                }
            // 4) cada pila, de la más grande abajo a la más chica arriba
            foreach (var p in pilas)
            {
                if (p.fichas.Count == 0) continue;
                p.fichas.Sort(PorValor);
                for (int s = 0; s < p.fichas.Count; s++)
                {
                    var f = p.fichas[s];
                    var meta = Mundo(p.pos + Jitter(f.id), MesaBJ.FichaAlto * (s + 0.5f));
                    bool lejos = (meta - f.p.t.position).sqrMagnitude > 0.0025f;
                    f.p.Ir(meta, Plano(Giro(f.id, 180), false), ahora, f.demora, lejos ? 0.36f : 0.12f, lejos ? 0.06f : 0f);
                    f.demora = 0;
                    if (!f.muere) f.escalaMeta = 1;
                }
            }
        }

        void Desear(Pila p, float monto)
        {
            if (p == null || monto <= 0.001f) return;
            var d = Fichas.Desglose(monto);
            for (int i = 0; i < d.Length; i++) p.deseo[i] += d[i];
        }

        FichaV Nueva(int valor, Vector3 donde)
        {
            FichaV f;
            if (poolFichas.Count > 0) { f = poolFichas[poolFichas.Count - 1]; poolFichas.RemoveAt(poolFichas.Count - 1); }
            else
            {
                f = new FichaV();
                var go = new GameObject("Ficha");
                go.transform.SetParent(transform, false);
                f.mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = matFichas;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                f.p.t = go.transform;
            }
            f.valor = valor; f.id = ++fichaSerie; f.muere = false; f.escala = 1; f.escalaMeta = 1; f.pila = -1;
            f.mf.sharedMesh = mallasFicha[valor];
            f.p.t.gameObject.SetActive(true);
            f.p.Poner(donde, Plano(Giro(f.id, 180), false));
            f.p.t.localScale = Vector3.one;
            fichas.Add(f);
            return f;
        }

        // Al reiniciar la partida: la mesa vacía.
        public void Vaciar()
        {
            foreach (var v in cartas.Values) { v.p.t.gameObject.SetActive(false); poolCartas.Add(v); }
            cartas.Clear();
            foreach (var f in fichas) { f.p.t.gameObject.SetActive(false); f.pila = -1; poolFichas.Add(f); }
            fichas.Clear();
            rondaVista = -1; finVisto = false; proximaSalida = 0;
        }
    }
}
